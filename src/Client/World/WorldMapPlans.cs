using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Battle plans on the map: hatched lines in the colour of the army with its name on them, broad arrows of attacks, guarded regions, landings and drops.</summary>
public partial class WorldMap
{
    /// <summary>Army whose plans are drawn in full, the others only faintly. Plans shown while something is being drawn.</summary>
    public int Army = -1; public PlanKind? Tool; public List<int> Stroke = []; public int StrokeFrom = -1; public Func<(string title, string text, bool bad)?>? Cursor;
    readonly Dictionary<int, (long sig, List<Vector2[]> lines)> _lineCache = [];
    /// <summary>Regions, and zones counted from the number of sectors, hatched as places the chosen troops look after.</summary>
    public Dictionary<int, Color> Guarded = [];
    public bool Moving_ { get; private set; }

    /// <summary>Puts scattered places in one row and rounds the corners. The world is a cylinder, steps go the shorter way.</summary>
    List<Vector2[]> Smooth(List<Vector2> pts, float jump)
    {
        var res = new List<Vector2[]>(); if (pts.Count == 0) return res; Vector2 Step(Vector2 a, Vector2 b) { var d = b - a; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); return d; }
        // an end of the line, then always the nearest place left
        var left = new List<Vector2>(pts); var far = left[0]; for (int k = 0; k < 2; k++) { var f = far; far = left.MaxBy(x => Step(f, x).LengthSquared()); } var row = new List<Vector2> { far }; left.Remove(far); var rows = new List<List<Vector2>> { row };
        while (left.Count > 0) { var at = row[^1]; int b = 0; float bd = float.MaxValue; for (int i = 0; i < left.Count; i++) { float d = Step(at, left[i]).LengthSquared(); if (d < bd) { bd = d; b = i; } } if (bd > jump * jump) { row = []; rows.Add(row); row.Add(left[b]); } else row.Add(at + Step(at, left[b])); left.RemoveAt(b); }
        rows.RemoveAll(r => r.Count == 1 && rows.Any(o => o.Count > 2 && o.Any(q => Step(q, r[0]).Length() < 7))); // a place beside the line belongs to it
        foreach (var r in rows)
        {
            if (r.Count == 1) { res.Add([r[0] + new Vector2(-0.35f, 0), r[0] + new Vector2(0.35f, 0)]); continue; } var l = r;
            for (int n = 0; n < 2; n++) { var q = new List<Vector2> { l[0] }; for (int i = 1; i + 1 < l.Count; i++) q.Add((l[i - 1] + l[i] * 2 + l[i + 1]) / 4); q.Add(l[^1]); l = q; }
            for (int n = 0; n < 2; n++) { var q = new List<Vector2> { l[0] }; for (int i = 0; i + 1 < l.Count; i++) { q.Add(l[i].Lerp(l[i + 1], 0.25f)); q.Add(l[i].Lerp(l[i + 1], 0.75f)); } q.Add(l[^1]); l = q; } res.Add([.. l]);
        }
        return res;
    }
    bool Ours(int s) => W.Pass(Me, W.S.Control[s]);
    /// <summary>Course of the line of an order in map units.</summary>
    List<Vector2[]> Course(BattlePlan p)
    {
        long sig = W.MapVersion * 31 + p.Line.Length; foreach (int s in p.Line) sig = sig * 31 + s; if (_lineCache.TryGetValue(p.Id, out var c) && c.sig == sig && p.Id > 0) return c.lines; if (_lineCache.Count > 300) _lineCache.Clear();
        var l = Smooth([.. p.Line.Select(s => p.Kind == PlanKind.Front ? Border(s, p.Against) : SectorPos(s))], 9); _lineCache[p.Id] = (sig, l); return l;
    }
    /// <summary>Place just behind the border of an own sector.</summary>
    Vector2 Border(int s, int against)
    {
        var a = SectorPos(s); var sum = Vector2.Zero; int n = 0; foreach (var l in M.Links[s]) if (l.Strait < 0 && !Ours(l.To) && (against < 0 || W.S.Control[l.To] == against)) { var d = SectorPos(l.To) - a; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); sum += d; n++; } return n == 0 ? a : a + sum / n * 0.36f;
    }
    Vector2[] Px(Vector2[] w) { var s = new Vector2[w.Length]; if (w.Length == 0) return s; s[0] = ToScreen(w[0]); for (int i = 1; i < w.Length; i++) s[i] = s[i - 1] + (w[i] - w[i - 1]) * Zoom; return s; }
    static float Length_(Vector2[] p) { float k = 0; for (int i = 1; i < p.Length; i++) k += (p[i] - p[i - 1]).Length(); return k; }
    static (Vector2 at, Vector2 dir) Along(Vector2[] p, float want) { for (int i = 1; i < p.Length; i++) { var d = p[i] - p[i - 1]; float k = d.Length(); if (k <= 0) continue; if (want <= k) return (p[i - 1] + d * (want / k), d / k); want -= k; } return (p[^1], p.Length > 1 ? (p[^1] - p[^2]).Normalized() : Vector2.Right); }

    /// <summary>Hatched band of a line. Teeth point to the enemy side of a fallback line.</summary>
    void Band(Vector2[] s, Color c, float w, float a, bool goal, bool teeth, string text)
    {
        float len = Length_(s); if (len < 6 || !s.Any(q => Visible_(q, 200))) return; DrawPolyline(s, new Color(Ui.Shade, 0.75f * a), w + 3, true); DrawPolyline(s, new Color(c, (goal ? 0.55f : 0.85f) * a), w, true);
        var hatch = new List<Vector2>(); for (float k = 5; k < len; k += goal ? 9 : 7) { var (at, d) = Along(s, k); var n = new Vector2(-d.Y, d.X); hatch.Add(at - n * w * 0.46f - d * w * 0.3f); hatch.Add(at + n * w * 0.46f + d * w * 0.3f); } if (hatch.Count > 1) DrawMultiline([.. hatch], new Color(1, 1, 1, 0.3f * a), goal ? 1.6f : 2.2f);
        if (teeth) for (float k = 10; k < len; k += 18) { var (at, d) = Along(s, k); var n = new Vector2(-d.Y, d.X); DrawColoredPolygon([at + n * w * 0.5f - d * 5, at + n * (w * 0.5f + 7), at + n * w * 0.5f + d * 5], new Color(c, 0.8f * a)); }
        if (text == "") return; int size = Ui.Fs(12); float tw = Wide(text, size, 2); if (len < tw * 0.8f) return; var (m, dir) = Along(s, len / 2); Tilted(m, dir, text, size, new Color(Ui.Text, a), w);
    }
    /// <summary>Text lying along a line, never upside down.</summary>
    void Tilted(Vector2 at, Vector2 dir, string text, int size, Color c, float above = 0) { float ang = dir.Angle(); if (MathF.Abs(ang) > MathF.PI / 2) ang += MathF.PI; DrawSetTransform(at, ang); float tw = Wide(text, size, 2); Print(new(-tw / 2, above > 14 || above == 0 ? size * 0.36f : -above / 2 - 4), text, size, 2, c, 5); DrawSetTransform(Vector2.Zero); }

    /// <summary>Broad arrow with a hatched body that grows out of the whole width of a line. While the plan runs, light stripes move forward.</summary>
    void WideArrow(Vector2 a, Vector2 b, float half, Color c, float alpha, bool running, string text, int id)
    {
        float len = (b - a).Length(); if (len < 16 || !Visible_(a, 500) && !Visible_(b, 500) && !Visible_((a + b) / 2, 500)) return; var e = (b - a) / len; var n = new Vector2(-e.Y, e.X); half = Math.Clamp(half, 8, Math.Min(70, len * 0.42f)); float neck = half * 0.62f, head = Math.Min(len * 0.42f, half * 1.5f); var q = b - e * head; const int N = 10; var pts = new List<Vector2>(); float Wd(float t) => half * 0.95f + (neck - half * 0.95f) * MathF.Sin(t * MathF.PI / 2);
        for (int i = 0; i <= N; i++) pts.Add(a.Lerp(q, i / (float)N) + n * Wd(i / (float)N)); pts.Add(q + n * half * 1.25f); pts.Add(b); pts.Add(q - n * half * 1.25f); for (int i = N; i >= 0; i--) pts.Add(a.Lerp(q, i / (float)N) - n * Wd(i / (float)N)); var body = pts.ToArray();
        DrawColoredPolygon(body, new Color(c, 0.55f * alpha)); float blen = (q - a).Length(), shift = running ? (float)(Time.GetTicksMsec() / 40.0 % 22) : 0; var stripes = new List<Vector2>(); for (float k = shift; k < blen; k += 22) { float w = Wd(k / blen) * 0.94f; var m = a + e * k; stripes.Add(m - n * w - e * 5); stripes.Add(m + e * 5); stripes.Add(m + e * 5); stripes.Add(m + n * w - e * 5); } if (stripes.Count > 1) DrawMultiline([.. stripes], new Color(1, 1, 1, (running ? 0.45f : 0.2f) * alpha), running ? 4 : 5);
        DrawPolyline([.. body, body[0]], new Color(Ui.Shade, 0.9f * alpha), 2.2f, true); DrawPolyline([.. body.Take(N + 4)], new Color(c.Lightened(0.35f), 0.7f * alpha), 1, true); if (running) Moving_ = true;
        if (text != "" && blen > Wide(text, Ui.Fs(12), 2) + 8 && neck > 9) Tilted(a.Lerp(q, 0.5f), e, text, Ui.Fs(12), new Color(1, 1, 1, alpha)); else if (Zoom > 7) Caption(a.Lerp(b, 0.5f) + new Vector2(0, half + 16), text, alpha); if (id > 0) { var mid = a.Lerp(b, 0.55f); _hot.Add((new(mid - new Vector2(neck, neck), new(neck * 2, neck * 2)), new("plan", id))); }
    }
    /// <summary>Name of an operation under its arrow.</summary>
    void Caption(Vector2 at, string text, float alpha) { if (text == "" || !Visible_(at, 60)) return; int s = Ui.Fs(12); Print(new(at.X - Wide(text, s, 2) / 2, at.Y), text, s, 2, new Color(1, 1, 1, alpha), 5); }
    void Curved(IReadOnlyList<Vector2> world, Color c, float alpha, string icon, int id, bool running)
    {
        var s = Px([.. world]); float len = Length_(s); if (len < 10 || !s.Any(q => Visible_(q, 100))) return; float shift = running ? (float)(Time.GetTicksMsec() / 45.0 % 20) : 0; if (running) Moving_ = true; for (float k = shift; k + 11 < len; k += 20) { var a = Along(s, k).at; var b = Along(s, k + 11).at; DrawLine(a, b, new Color(Ui.Shade, 0.8f * alpha), 7, true); DrawLine(a, b, new Color(c, alpha), 4.5f, true); }
        var (e, d) = Along(s, len); var n = new Vector2(-d.Y, d.X); DrawColoredPolygon([e + d * 9, e - d * 12 + n * 11, e - d * 7, e - d * 12 - n * 11], new Color(c, alpha)); DrawPolyline([e + d * 9, e - d * 12 + n * 11, e - d * 7, e - d * 12 - n * 11, e + d * 9], new Color(Ui.Shade, alpha), 1.5f, true); var m = Along(s, len / 2).at; Knob(m, icon, c, alpha, id);
    }
    void Knob(Vector2 p, string icon, Color c, float alpha, int id) { DrawCircle(p, 13, new Color(Ui.Shade, alpha)); DrawCircle(p, 11.5f, new Color(c.Darkened(0.25f), alpha)); DrawTextureRect(Icons.Get(icon, 18, Ui.Text), new(p - new Vector2(9, 9), new(18, 18)), false, new Color(1, 1, 1, alpha)); if (id > 0) _hot.Add((new(p - new Vector2(13, 13), new(26, 26)), new("plan", id))); }

    void DrawPlans()
    {
        Moving_ = false; if (Me < 0) return; var units = new Dictionary<int, int>(); bool any = false; var arms = W.S.Countries[Me].Armies; foreach (var a in arms) if (a.Plans.Count > 0) any = true; if (any) { foreach (var d in W.S.Divisions) if (d.Order >= 0 && d.Country == Me) units[d.Order] = units.GetValueOrDefault(d.Order) + 1; foreach (var a in arms) if (a.Id != Army) foreach (var p in a.Plans) DrawPlan(a, p, units.GetValueOrDefault(p.Id), Army < 0 ? 0.8f : 0.42f); if (arms.Find(a => a.Id == Army) is { } on) foreach (var p in on.Plans) DrawPlan(on, p, units.GetValueOrDefault(p.Id), 1); }
        if (Tool is { } k) DrawStroke(k, new(arms.Find(a => a.Id == Army)?.Colour ?? "#C8A469"));
    }
    void DrawPlan(Army a, BattlePlan p, int n, float alpha)
    {
        var c = Vivid(new(a.Colour)); bool run = a.Running || p.Running; float w = Math.Clamp(Zoom * 0.42f, 7, 15); string name = Tx.Stored(a.Name), who = Zoom > 9 ? App.T("plan.on_line", n, name) : "";
        switch (p.Kind)
        {
            case PlanKind.Front: foreach (var l in Course(p)) { var s = Px(l); Band(s, c, w, alpha, false, false, who); Hot(s, p.Id, w); who = ""; } break;
            case PlanKind.Fallback: foreach (var l in Course(p)) { var s = Px(l); Band(s, c.Lerp(new("5E86B8"), 0.45f), w * 0.8f, alpha, p.Running, true, who); Hot(s, p.Id, w); who = ""; } break;
            case PlanKind.Offensive:
                {
                    var goal = Course(p); var up = a.Plans.Find(x => x.Id == p.From); if (up == null || goal.Count == 0) break; var main = goal.MaxBy(x => x.Length)!; foreach (var l in goal) { var s = Px(l); Band(s, c, w * 0.7f, alpha, true, false, ""); Hot(s, p.Id, w); }
                    var from = Course(up); if (from.Count == 0) break; var g = Along(Px(main), Length_(Px(main)) / 2).at; (Vector2 at, Vector2 dir, float d, float room) best = (g, default, float.MaxValue, 0); foreach (var l in from) { var s = Px(l); float len = Length_(s); for (int i = 1; i < 12; i++) { var (q, dir) = Along(s, len * i / 12f); float d = q.DistanceSquaredTo(g) * (1 + 0.03f * Math.Abs(i - 6)); if (d < best.d) best = (q, dir, d, len); } }
                    WideArrow(best.at, g, Math.Min(best.room, Length_(Px(main))) * 0.2f, c, alpha, run, Tx.Stored(p.Title is { Length: > 0 } t ? t : a.Name), p.Id); break;
                }
            case PlanKind.Spearhead: { var s = Px(Smooth([.. p.Line.Select(SectorPos)], 40).FirstOrDefault() ?? []); if (p.Line.Length > 1) s = Px(Ordered(p.Line)); if (s.Length < 2) break; float len = Length_(s); if (len < 14) break; DrawPolyline(s, new Color(Ui.Shade, 0.85f * alpha), w + 3, true); DrawPolyline(s, new Color(c, 0.8f * alpha), w, true); if (run) Moving_ = true; for (float k = run ? (float)(Time.GetTicksMsec() / 40.0 % 20) : 6; k < len - 14; k += 20) { var (m, d) = Along(s, k); var t = new Vector2(-d.Y, d.X); DrawPolyline([m - d * 4 + t * w * 0.4f, m + d * 3, m - d * 4 - t * w * 0.4f], new Color(1, 1, 1, (run ? 0.75f : 0.4f) * alpha), 2, true); } var (e, dd) = Along(s, len); var nn = new Vector2(-dd.Y, dd.X); DrawColoredPolygon([e + dd * w * 1.6f, e - dd * w * 0.6f + nn * w * 1.4f, e - dd * w * 0.6f - nn * w * 1.4f], new Color(c, alpha)); DrawPolyline([e + dd * w * 1.6f, e - dd * w * 0.6f + nn * w * 1.4f, e - dd * w * 0.6f - nn * w * 1.4f, e + dd * w * 1.6f], new Color(Ui.Shade, alpha), 1.6f, true); Hot(s, p.Id, w); if (Zoom > 7) Caption(Along(s, len / 2).at + new Vector2(0, w + 16), Tx.Stored(p.Title ?? ""), alpha); break; }
            case PlanKind.Invasion: { int port = p.From, t = p.Line[0]; var path = M.SectorZones[t].Length > 0 && M.Regions[port].PortZone >= 0 ? W.Navy.SeaPath(Me, M.Regions[port].PortZone, M.SectorZones[t][0]) : []; Curved(Ordered_([SectorPos(M.Regions[port].PortSector), .. path.Select(SeaPos), SectorPos(t)]), c, alpha, "invasion", p.Id, run); Count_(ToScreen(SectorPos(t)) + new Vector2(0, -16), n, p.Ready, alpha); if (Zoom > 7) Caption(ToScreen(SectorPos(t)) + new Vector2(0, 24), Tx.Stored(p.Title ?? ""), alpha); break; }
            case PlanKind.Paradrop: { var x = RegionPos(p.From); var y = SectorPos(p.Line[0]); var d = y - x; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); var up = new Vector2(d.Y, -d.X) * 0.16f; Curved([.. Enumerable.Range(0, 17).Select(i => x + d * (i / 16f) + up * MathF.Sin(i / 16f * MathF.PI))], c, alpha, "paradrop", p.Id, run); Count_(ToScreen(y) + new Vector2(0, -16), n, p.Ready, alpha); if (Zoom > 7) Caption(ToScreen(y) + new Vector2(0, 24), Tx.Stored(p.Title ?? ""), alpha); break; }
            case PlanKind.Area: foreach (int r in p.Regions) { var q = ToScreen(RegionPos(r)) + new Vector2(0, 26); if (Zoom > 7 && Visible_(q)) Knob(q, "area", c, alpha, p.Id); } break;
        }
    }
    void Count_(Vector2 p, int n, int ready, float alpha) { if (!Visible_(p)) return; string t = $"{n}  ·  {ready / 10} %"; int s = Ui.Fs(12); float w = Wide(t, s, 2) + 12; DrawRect(new(p.X - w / 2, p.Y - s, w, s + 6), new Color(Ui.Win, 0.92f * alpha)); DrawRect(new(p.X - w / 2, p.Y - s, w, s + 6), new Color(Ui.Accent, alpha), false, 1); Print(new(p.X - w / 2 + 6, p.Y), t, s, 2, new Color(ready >= 1000 ? Ui.Good : Ui.Gold, alpha)); }
    Vector2[] Ordered(IEnumerable<int> sectors) => Ordered_(sectors.Select(SectorPos));
    /// <summary>Points in the given order, joined the shorter way around the globe and rounded.</summary>
    Vector2[] Ordered_(IEnumerable<Vector2> pts) { var l = pts.ToList(); for (int i = 1; i < l.Count; i++) { var d = l[i] - l[i - 1]; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); l[i] = l[i - 1] + d; } for (int n = 0; n < 2 && l.Count > 2; n++) { var q = new List<Vector2> { l[0] }; for (int i = 0; i + 1 < l.Count; i++) { q.Add(l[i].Lerp(l[i + 1], 0.25f)); q.Add(l[i].Lerp(l[i + 1], 0.75f)); } q.Add(l[^1]); l = q; } return [.. l]; }
    void Hot(Vector2[] s, int id, float w) { float len = Length_(s); for (float k = 0; k < len; k += 16) { var at = Along(s, k).at; if (Visible_(at)) _hot.Add((new(at - new Vector2(w * 0.7f, w * 0.7f), new(w * 1.4f, w * 1.4f)), new("plan", id))); } }
    /// <summary>Dark colours of armies are lifted, otherwise their lines would be lost on the map.</summary>
    public static Color Vivid(Color c) { c.ToHsv(out float h, out float s, out float v); return Color.FromHsv(h, Math.Min(1, s * 1.05f), Math.Max(0.72f, v)); }

    /// <summary>Line under the pen, before the button is released.</summary>
    void DrawStroke(PlanKind k, Color c)
    {
        c = Vivid(c); if (StrokeFrom >= 0 && k is PlanKind.Invasion or PlanKind.Paradrop && StrokeFrom >= 0) { var a = ToScreen(k == PlanKind.Invasion ? SectorPos(M.Regions[StrokeFrom].PortSector) : RegionPos(StrokeFrom)); var b = Pointer; DrawDashedLine(a, b, Ui.Shade, 6, 14); DrawDashedLine(a, b, c, 3.5f, 14); Knob(a, k == PlanKind.Invasion ? "anchor" : "plane", c, 1, -1); }
        if (Stroke.Count > 0) { if (k == PlanKind.Spearhead) { var s = Px(Ordered(Stroke)); if (s.Length > 1) { DrawPolyline(s, Ui.Shade, 12, true); DrawPolyline(s, c, 9, true); } } else foreach (var l in Smooth([.. Stroke.Distinct().Select(s => k == PlanKind.Front && Ours(s) ? Border(s, -1) : SectorPos(s))], 9)) Band(Px(l), c, 11, 0.9f, k == PlanKind.Offensive, k == PlanKind.Fallback, ""); foreach (int s in Stroke.Distinct()) DrawCircle(ToScreen(SectorPos(s)), 3, Ui.Gold); }
    }
    /// <summary>Explanation that goes with the pointer while an order is being drawn.</summary>
    void DrawCursor()
    {
        if (Cursor?.Invoke() is not { } t) return; int s = Ui.Fs(13); var lines = t.text.Split('\n'); float w = Math.Max(Wide(t.title, s, 2), lines.Max(l => Wide(l, s))) + 20, h = (lines.Length + 1) * (s + 5) + 12; var p = Pointer + new Vector2(20, 18); p.X = Math.Min(p.X, Size.X - w - 4); p.Y = Math.Min(p.Y, Size.Y - h - 4);
        DrawRect(new(p, new(w, h)), new Color("0E0E0D", 0.95f)); DrawRect(new(p, new(w, h)), t.bad ? Ui.Bad : new("5C5445"), false, 1); Print(p + new Vector2(10, s + 5), t.title, s, 2, Ui.Gold); for (int i = 0; i < lines.Length; i++) Print(p + new Vector2(10, s + 5 + (i + 1) * (s + 5)), lines[i], s, 0, t.bad && i == lines.Length - 1 ? Ui.Bad : i > 0 ? Ui.Good : Ui.Text);
    }
}
