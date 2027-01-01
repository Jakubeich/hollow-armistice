using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client.Training;

/// <summary>Drawn atlas plate of the six places around Lhota. Positions and loads come from the running simulation.</summary>
public partial class TrainingMap : MapCanvas
{
    public TrainingScreen Host = null!;
    TrainingSim Sim => Host.S;
    public string Selected = ""; public HashSet<string> Units = [];
    static readonly Vector2[] River = [new(34, -14), new(30, -4), new(34, 6), new(31, 16), new(27, 25), new(30, 34), new(27, 44), new(31, 54), new(28, 74)];
    /// <summary>Detour goes upstream and crosses by the old weir near Pila.</summary>
    public override void _Ready()
    {
        base._Ready();
        Bounds = new(-14, -14, 130, 88); MinZoom = 6; MaxZoom = 60; Zoom = TargetZoom = 11; Center = new(52, 30);
        World.AddChild(new Relief()); AddChild(Models); Models.ShowBehindParent = false;
    }
    public override void _Process(double dt) { base._Process(dt); World.Position = Size / 2 - Center * Zoom; World.Scale = new(Zoom, Zoom); }

    partial class Relief : Node2D
    {
        static float H(float x, float y)
        {
            float G(float cx, float cy, float s, float a) => a * MathF.Exp(-((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (2 * s * s));
            return G(82, 4, 9, 7) + G(86, 27, 9, 8) + G(97, 12, 12, 6) + G(62, -4, 10, 4) + G(12, 56, 14, 3.2f) + G(18, -4, 12, 3) + G(56, 62, 14, 3) + G(108, 46, 14, 6) + G(74, 14, 5, -3.5f) + 0.25f * MathF.Sin(x * 0.35f) * MathF.Cos(y * 0.41f);
        }
        public override void _Draw()
        {
            DrawRect(new(-120, -100, 340, 260), new Color("5F6843"));
            const float st = 1f;
            for (float y = -26; y < 86; y += st) for (float x = -40; x < 142; x += st)
                {
                    float h = H(x, y), dx = H(x + 1, y) - h, dy = H(x, y + 1) - h;
                    float shade = Math.Clamp((dx + dy) * 0.22f, -0.16f, 0.34f);
                    DrawRect(new(x, y, st + 0.02f, st + 0.02f), new Color("5F6843").Lerp(new Color("8C7650"), Math.Clamp(h / 9f, 0, 0.85f))); if (Math.Abs(shade) > 0.01f) DrawRect(new(x, y, st + 0.02f, st + 0.02f), shade > 0 ? new Color(0.07f, 0.06f, 0.03f, shade) : new Color(1, 0.96f, 0.82f, -shade));
                }
            var thin = new List<Vector2>(); var thick = new List<Vector2>();
            for (int l = 1; l < 26; l++)
            {
                float lv = l * 0.5f; var o = l % 4 == 0 ? thick : thin;
                for (float y = -26; y < 86; y += st) for (float x = -40; x < 142; x += st)
                    {
                        float a = H(x, y) - lv, b = H(x + st, y) - lv, c = H(x + st, y + st) - lv, d = H(x, y + st) - lv;
                        var p = new List<Vector2>(4);
                        if (a * b < 0) p.Add(new(x + st * a / (a - b), y)); if (b * c < 0) p.Add(new(x + st, y + st * b / (b - c)));
                        if (c * d < 0) p.Add(new(x + st * d / (d - c), y + st)); if (d * a < 0) p.Add(new(x, y + st * a / (a - d)));
                        if (p.Count >= 2) { o.Add(p[0]); o.Add(p[1]); }
                    }
            }
            DrawMultiline([.. thin], new Color("2E2616", 0.26f), -1); DrawMultiline([.. thick], new Color("2E2616", 0.5f), -1);
            var rng = new Random(4);
            var trees = new List<Vector2>(); for (int i = 0; i < 420; i++)
            {
                float x = rng.NextSingle() * 130 - 14, y = rng.NextSingle() * 88 - 14;
                bool forest = (x < 26 && y < 10) || (x is > 50 and < 66 && y < 8) || (x > 78 && y > 32) || (x < 22 && y > 44) || (x is > 38 and < 62 && y > 50);
                if (!forest) continue;
                trees.Add(new(x, y));
            }
            Trees(this, trees, 2.4f);
        }
    }

    Vector2 P(string id) { var n = Sim.Node(id); return ToScreen(new(n.X, n.Y)); }

    public override void _Draw()
    {
        var s = Sim.S; int day = Sim.Day; float z = Zoom / 11f; Models.Clear();
        // river, wider while the flood lasts
        bool flood = !s.PhaseTwo && day >= 3; bool rising = !s.PhaseTwo && day == 2;
        var curve = Smooth(River).Select(ToScreen).ToArray();
        DrawPolyline(curve, Ui.Water.Darkened(0.25f), (flood ? 30 : rising ? 22 : 15) * z + 3, true); DrawPolyline(curve, Ui.Water, (flood ? 30 : rising ? 22 : 15) * z, true);
        for (int i = 6; i < curve.Length - 3; i += 7) DrawLine(curve[i] + new Vector2(-4, 0) * z, curve[i] + new Vector2(5, 2) * z, new Color(Ui.Text, 0.25f), 1);
        DrawString(Ui.Title, ToScreen(new(25.6f, 52)), App.T("lhota.river"), HorizontalAlignment.Left, -1, Ui.Fs(13), new Color("C9DCEA"));
        if (s.PhaseTwo) foreach (var f in Sim.Def.PhaseTwo!.Footpaths) DrawDashedLine(P(f.From), P(f.To), new Color(Ui.Text, 0.55f), 1.5f, 6);

        // bridge symbol where the line crosses the river
        var br = ToScreen(new(28.4f, 30)); float bw = 78 * z; if (flood) DrawArc(br, bw * 0.42f, 0, MathF.Tau, 40, Ui.Bad, 3, true); DrawTextureRect(Art.Of(Bld.Bridge, 76), new(br - new Vector2(bw, bw) / 2, new(bw, bw)), false);
        foreach (var c in Sim.Connections())
        {
            int cap = Sim.CapacityOn(c.Id, day); bool planned = c.Requires != null && !s.Completed.Contains(c.Requires); bool sel = Selected == "conn:" + c.Id;
            Vector2 a = P(c.From), b = P(c.To); if (c.Id == "town_road") { a += new Vector2(-9, 9) * z; b += new Vector2(-9, 9) * z; }
            if (planned && s.Project?.Id != "detour" && !s.WaitingForMorning.Contains("detour") && !sel) { DrawDashedLine(a, b, new Color(Ui.Text, 0.35f), 2, 5); }
            else
            {
                int used = s.InTransit.Where(x => x.Path.Contains(c.Id)).Sum(x => x.Quantity); var col = planned ? Ui.Gold : cap == 0 ? Ui.Bad : used >= cap && used > 0 ? Ui.Bad : Ui.Text;
                if (sel) DrawLine(a, b, new Color(Ui.Gold, 0.6f), 13, true);
                Track(a, b, col, planned);
                if (!planned && Zoom > 7) Tag(a.Lerp(b, c.Id == "town_road" ? 0.66f : 0.5f) + new Vector2(0, c.Id == "bridge" ? -46 * z : -16), $"{used}/{cap}", used >= cap && used > 0 ? Ui.Bad : Ui.Text);
                if (planned && s.Project != null) Tag((a + b) / 2 + new Vector2(0, -16), $"{s.Project.Work}/{s.Project.Cost}", Ui.Gold);
            }
        }
        foreach (var sh in s.InTransit)
        {
            if (sh.Path.Length == 0) continue;
            float t = Math.Clamp((s.Clock.Hour - sh.DepartHour + (float)Host.SubHour) / (sh.ArriveHour - sh.DepartHour), 0, 0.999f) * sh.Path.Length; int leg = (int)t;
            var c = Sim.Connections().First(x => x.Id == sh.Path[leg]); var p = P(c.From).Lerp(P(c.To), t - leg);
            Models.Add("train", p + new Vector2(0, 14), 30, P(c.To) - P(c.From), sh.For == "town" ? Ui.Accent : Ui.Red, Pose.March); Tag(p + new Vector2(0, -26), sh.Quantity.ToString(), sh.For == "town" ? Ui.Accent : Ui.Red);
        }
        foreach (var n in Sim.Def.Nodes) Node(n);
        foreach (var u in s.Units) if (!u.Destroyed) Unit(u);
        Models.Stage(); DrawSelectionBox();
    }
    readonly Figures Models = new();

    /// <summary>Modelled firs, the nearer ones in front.</summary>
    public static void Trees(Node2D on, IEnumerable<Vector2> at, float h) { var t = Renders.Full("events/pine.webp"); on.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps; float w = h * t.GetWidth() / t.GetHeight(); foreach (var p in at.OrderBy(p => p.Y)) on.DrawTextureRect(t, new(p.X - w / 2, p.Y - h * 0.93f, w, h), false); }
    static List<Vector2> Smooth(Vector2[] p)
    {
        var r = new List<Vector2>();
        for (int i = 0; i < p.Length - 1; i++) for (int k = 0; k < 8; k++) r.Add(p[i].CubicInterpolate(p[i + 1], p[Math.Max(0, i - 1)], p[Math.Min(p.Length - 1, i + 2)], k / 8f));
        return r;
    }
    void Track(Vector2 a, Vector2 b, Color c, bool dashed)
    {
        if (dashed) { DrawDashedLine(a, b, c, 4, 9); return; }
        DrawLine(a, b, c, 5, true); DrawLine(a, b, Ui.Win, 2, true);
        var d = (b - a).Normalized(); var n = new Vector2(-d.Y, d.X) * 5; for (float t = 12; t < a.DistanceTo(b); t += 12) DrawLine(a + d * t - n, a + d * t + n, c, 1.5f);
    }
    void Text(Vector2 p, string t, int size, Color c, bool bold = false) { var f = bold ? Ui.Bold : Ui.Body; int fs = Ui.Fs(size); float w = f.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X; DrawStringOutline(f, p - new Vector2(w / 2, 0), t, HorizontalAlignment.Left, -1, fs, 5, new Color(0.04f, 0.035f, 0.03f, 0.85f)); DrawString(f, p - new Vector2(w / 2, 0), t, HorizontalAlignment.Left, -1, fs, c); }
    void Tag(Vector2 p, string t, Color c) { int fs = Ui.Fs(13); float w = Ui.Bold.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X + 12; var r = new Rect2(p.X - w / 2, p.Y - fs * 0.85f, w, fs * 1.4f); DrawRect(r, Ui.Plate); DrawRect(r, c, false, 1.5f); Text(new(p.X, p.Y + fs * 0.22f), t, 13, c, true); }

    void Node(TrainingNodeDef n)
    {
        var s = Sim.S; var p = P(n.Id); bool own = Sim.Owner(n.Id) == "player"; var col = own ? Ui.Accent : Ui.Bad; float r = 19 * (float)App.I.Settings.MarkerScale;
        if (Selected == "node:" + n.Id) DrawCircle(p, r + 6, new Color(Ui.Gold, 0.55f));
        var place = Art.Of(n.Id switch { "brod" => Bld.Warehouse, "hradek" => Bld.TrainingCentre, "sedlo" => Bld.Fort, "stran" => Bld.ArmyBase, _ => Bld.Railway }, 76); if (n.Id == "pila") place = Art.Of(Good.Timber, 76); if (n.Id == "hradek") place = Renders.Get("buildings/Town.webp", 76); float w = 76 * (float)App.I.Settings.MarkerScale; DrawArc(p, r + 4, 0, MathF.Tau, 40, col, 3, true); DrawTextureRect(place, new(p - new Vector2(w, w) / 2, new(w, w)), false);
        Text(p + new Vector2(0, r + 20), n.Name, 17, Ui.Text, true);
        string sub = n.Id switch
        {
            "brod" => App.T("lhota.map_stock", s.Stock), "hradek" => App.T("lhota.map_town", s.Delivered["hradek"], Sim.Def.Objectives.MinimumTownShipments), "sedlo" => own ? App.T("lhota.map_reserve", s.Reserve) : App.T("side.enemy"), _ => ""
        };
        if (sub != "") Text(p + new Vector2(0, r + 37), sub, 13, Ui.Gold);
    }

    public Vector2 UnitPos(TrainingUnit u)
    {
        var same = Sim.S.Units.Where(o => !o.Destroyed && o.Node == u.Node && o.Edge == u.Edge && o.Side == u.Side).ToList(); int i = same.IndexOf(u);
        var p = P(u.Node) + new Vector2((i - (same.Count - 1) / 2f) * 48, -44);
        if (u.Edge != null) { var e = Sim.Def.PhaseTwo!.Footpaths.Find(x => x.Id == u.Edge)!; var t = P(e.From == u.Node ? e.To : e.From); float f = Math.Min(0.8f, (float)(u.Progress / Sim.EdgeHours(e)).ToDouble()); p = P(u.Node).Lerp(t, f) + new Vector2((i - (same.Count - 1) / 2f) * 48, -20); }
        return p;
    }
    void Unit(TrainingUnit u)
    {
        if (u.Side == "enemy" && !Host.Sees(u)) return;
        var p = UnitPos(u); var col = u.Side == "player" ? Ui.Accent : Ui.Bad; var r = new Rect2(p - new Vector2(21, 14), new(42, 28));
        var way = u.Target != null ? P(u.Target) - p : u.Edge != null ? new Vector2(1, 0.2f) : new Vector2(u.Side == "player" ? 0.6f : -0.6f, 0.7f); Models.Add("infantry", p + new Vector2(0, -15), 46, way, col, u.Active ? Pose.Fight : u.Edge != null || u.Target != null ? Pose.March : Pose.Stand, 1, (int)(Simulation.Core.StableHash.Of(u.Id) % 7));
        if (Units.Contains(u.Id)) DrawRect(r.Grow(4), Ui.Gold);
        DrawRect(r, Ui.Plate); DrawRect(r, col, false, 2.5f);
        if (u.Type == "recon") DrawLine(r.Position + new Vector2(0, 28), r.Position + new Vector2(42, 0), col, 1.5f, true); else { DrawLine(r.Position, r.End, col, 1.5f, true); DrawLine(r.Position + new Vector2(0, 28), r.Position + new Vector2(42, 0), col, 1.5f, true); }
        DrawRect(new(r.Position.X, r.End.Y + 2, 42, 5), new Color(Ui.Text, 0.25f)); DrawRect(new(r.Position.X, r.End.Y + 2, 42 * (float)(u.Cohesion / 100).ToDouble(), 5), u.Cohesion < 40 ? Ui.Bad : Ui.Good);
        if (u.Active) DrawTextureRect(Icons.Get("sword", 16, Ui.Bad), new(p + new Vector2(14, -26), new(16, 16)), false);
        else if (u.Stance == UnitStance.Reserve) Text(p + new Vector2(0, -18), "R", 13, col, true);
        if (u.Target != null && u.Side == "player") { var t = P(u.Target); DrawDashedLine(p, t, new Color(Ui.Red, 0.8f), 2, 7); DrawArc(t, 26, 0, MathF.Tau, 24, Ui.Red, 2, true); }
    }

    public string? Pick(Vector2 m)
    {
        foreach (var u in Sim.S.Units) if (!u.Destroyed && (u.Side == "player" || Host.Sees(u)) && new Rect2(UnitPos(u) - new Vector2(23, 16), new(46, 36)).HasPoint(m)) return "unit:" + u.Id;
        foreach (var n in Sim.Def.Nodes) if (P(n.Id).DistanceTo(m) < 26) return "node:" + n.Id;
        foreach (var c in Sim.Connections()) if (Geometry2D.GetClosestPointToSegment(m, P(c.From), P(c.To)).DistanceTo(m) < 11) return "conn:" + c.Id;
        return null;
    }
}
