using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Unit counters, battles, air wings, fleets and planned operations. Foreign troops come only from the reports the state really has.</summary>
public partial class WorldMap
{
    sealed class Group { public Vector2 At; public int Country, Count, Sector; public long Strength, Best; public int Cohesion, Supply; public bool Foreign, Old; public int Confidence = 1000; public string Type = "inf"; public List<int> Ids = []; public bool Moving; }
    List<Group> _groups = []; int _groupZoom = -99;
    public bool ShowAir, ShowNavy = true;
    /// <summary>Counters merge in cells that double with every step of the zoom.</summary>
    int ZoomStep() => Zoom >= 34 ? 100 : (int)MathF.Floor(MathF.Log2(Zoom));
    public static string TypeOf(Template? t)
    {
        if (t == null) return "inf"; int Of(Bat b) => t.Line[(int)b]; for (int i = 0; i < t.Line.Length; i++) if (t.Line[i] > 0 && Simulation.Military.TemplateStats.GroupOf((Bat)i) == 2) return "tank"; if (Of(Bat.Motorized) + Of(Bat.Mechanized) >= 3) return "truck"; if (Of(Bat.Mountain) >= 3) return "mountain"; if (Of(Bat.Cavalry) >= 3) return "cavalry"; if (Of(Bat.Marine) >= 3) return "anchor"; if (Of(Bat.Airborne) >= 3) return "plane"; return Of(Bat.Garrison) >= 3 ? "fort" : "inf";
    }
    public Template? TemplateOf(Division d) => W.S.Countries[d.Country].Templates.Find(t => t.Id == d.Template);

    void BuildGroups()
    {
        _groupZoom = ZoomStep(); var g = new Dictionary<(int, int, int), Group>(); float cell = _groupZoom >= 100 ? 0 : 58f / MathF.Pow(2, _groupZoom); bool sectors = _groupZoom >= 100;
        (int, int) Cell(int s) => sectors ? (s, 0) : ((int)(M.SX[s] / cell), (int)(M.SY[s] / cell));
        if (!Neutral || true)
        {
            foreach (var d in W.S.Divisions)
            {
                if (d.Sector < 0 || Me >= 0 && !W.Intel.Sees(Me, d)) continue; var (a, b) = Cell(d.Sector); var k = (a, b, (int)d.Country); if (!g.TryGetValue(k, out var x)) g[k] = x = new Group { Country = d.Country, At = SectorPos(d.Sector), Sector = d.Sector };
                long str = W.Land.Strength(d); x.Count++; x.Strength += str; x.Cohesion += d.Cohesion / 100; x.Supply += d.Supply; x.Ids.Add(d.Id); if (d.Path.Length > 0) x.Moving = true; if (str > x.Best) { x.Best = str; x.At = SectorPos(d.Sector); x.Sector = d.Sector; x.Type = TypeOf(TemplateOf(d)); }
            }
            if (Me >= 0) foreach (var q in W.S.Countries[Me].Contacts)
                {
                    if (q.Sector < 0 || W.Allied(Me, q.Country)) continue; var (a, b) = Cell(q.Sector); var k = (a, b, 1000 + q.Country); if (!g.TryGetValue(k, out var x)) g[k] = x = new Group { Country = q.Country, At = SectorPos(q.Sector), Sector = q.Sector, Foreign = true, Confidence = 0 };
                    x.Count++; x.Strength += q.Strength; if (q.Strength > x.Best) { x.Best = q.Strength; x.At = SectorPos(q.Sector); x.Sector = q.Sector; } x.Confidence = Math.Max(x.Confidence, q.Confidence); x.Old = W.Hour - q.Hour > 48; x.Ids.Add(q.Div);
                }
        }
        _groups = g.Values.OrderBy(x => x.Strength).ToList();
        // several states in one place: put the counters side by side
        foreach (var same in _groups.GroupBy(x => x.At).Where(x => x.Count() > 1)) { int i = 0; foreach (var x in same) x.At += new Vector2(0, (i++ - (same.Count() - 1) / 2f) * 0.0001f) ; }
    }
    public IEnumerable<int> UnitsIn(Rect2 screen) => _groups.Where(g => !g.Foreign && g.Country == Me).SelectMany(g => g.Ids).Where(id => W.DivById.TryGetValue(id, out var d) && d.Sector >= 0 && screen.HasPoint(ToScreen(SectorPos(d.Sector))));
    public List<int> GroupAt(int first) => _groups.Find(g => !g.Foreign && g.Ids.Contains(first))?.Ids ?? [first];
    public Color Side(int c) => c == Me ? new("9CCB7E") : Me >= 0 && W.AtWar(Me, c) ? Ui.Red : Me >= 0 && W.Allied(Me, c) ? new("7FB2E6") : new("B9B09A");
    static readonly Color Face = new("26231E"), FaceDim = new(0.15f, 0.14f, 0.12f, 0.72f);

    void DrawMarkers()
    {
        float k = (float)App.I.Settings.MarkerScale; var stack = new Dictionary<Vector2I, int>();
        // paths of selected units
        foreach (int id in Units) if (W.DivById.TryGetValue(id, out var d) && d.Sector >= 0)
            { if (d.Path.Length > 0) Route([SectorPos(d.Sector), .. d.Path.Select(SectorPos)], d.Mode == DivMode.Attack ? Ui.Red : Ui.Accent, 2.5f); var p = ToScreen(SectorPos(d.Sector)); DrawArc(p, 17 * k, 0, MathF.Tau, 28, Ui.Gold, 2.5f, true); }
        bool war = Me >= 0 && W.AnyWar(Me); float minZoom = Mode.Military ? 3.6f : 6.5f;
        if (Zoom >= minZoom) foreach (var g in _groups)
            {
                var p = ToScreen(g.At); if (!Visible_(p)) continue; var cell = new Vector2I((int)(p.X / 20), (int)(p.Y / 14)); int n = stack.GetValueOrDefault(cell); stack[cell] = n + 1; p.Y -= n * 21 * k;
                Counter(p, g, k);
            }
        foreach (var b in W.S.Battles)
        {
            var p = ToScreen(SectorPos(b.Sector)); if (!Visible_(p)) continue; bool mine = Me >= 0 && (W.Allied(Me, b.Attacker) || W.Allied(Me, b.Defender)); if (Zoom < 6 && !mine) continue; float r = (mine ? 14 : 8) * k; int share = b.Curve.Count > 0 ? b.Curve[^1] : 500; int ours = W.Allied(Me, b.Attacker) ? share : 1000 - share; var bub = !mine ? new Color("6F6A5E") : ours > 560 ? new("3C9A4C") : ours < 440 ? new("C23B2A") : new("C9962E"); p.Y -= mine ? 18 * k : 0; if (mine) DrawColoredPolygon([p + new Vector2(-5, r - 3), p + new Vector2(5, r - 3), p + new Vector2(0, r + 9 * k)], Ui.Shade); DrawCircle(p, r + 2, Ui.Shade); DrawCircle(p, r, bub); DrawArc(p, r - 1.5f, MathF.PI, MathF.Tau, 20, new Color(1, 1, 1, 0.3f), 1.5f, true);
            if (mine) Number(new(p.X - r, p.Y + 5 * k), (ours / 10).ToString(), r * 2, (int)(13 * k), Colors.White); else { float s = r * 1.3f; DrawTextureRect(Icons.Get("sword", 24, Ui.Text), new(p.X - s / 2, p.Y - s / 2, s, s), false); } _hot.Add((new(p.X - r, p.Y - r, r * 2, r * 2), new("battle", b.Id)));
        }
        if (ShowNavy || Mode.Naval) DrawFleets(k);
        if (ShowAir || Mode.Air) DrawWings(k);
    }
    void Counter(Vector2 p, Group g, float k)
    {
        float w = 46 * k, h = 20 * k; var r = new Rect2(p.X - w / 2, p.Y - h / 2, w, h); var side = Side(g.Country); bool faint = g.Foreign && (g.Old || g.Confidence < 400), sel = !g.Foreign && g.Ids.Any(Units.Contains);
        if (g.Count > 1) DrawRect(new(r.Position + new Vector2(2.5f, -2.5f) * k, r.Size), new Color(Ui.Shade, 0.9f)); DrawRect(r.Grow(sel ? 2.2f : 1.4f), sel ? Ui.Gold : new Color(Ui.Shade, faint ? 0.6f : 1)); DrawRect(r, faint ? FaceDim : Face); DrawRect(new(r.Position, new(w, 1.2f * k)), new Color(side, faint ? 0.5f : 1));
        DrawTextureRect(Tx.Flag(g.Country), new(r.Position.X + 1.5f * k, r.Position.Y + 3.2f * k, 14 * k, 10 * k), false, new Color(1, 1, 1, faint ? 0.6f : 1)); float s = 13 * k; DrawTextureRect(Icons.Get(g.Foreign && g.Confidence < 600 ? "help" : g.Type, 16, new("EDE6D2")), new(r.Position.X + 17 * k, r.Position.Y + 1.8f * k, s, s), false);
        Number(new(r.Position.X + 30 * k, r.Position.Y + 13 * k), g.Count.ToString(), 15 * k, (int)(12 * k), side);
        if (!g.Foreign) { float c = g.Cohesion / (float)g.Count / 1000f, q = g.Supply / (float)g.Count / 1000f, bw = w - 3 * k; DrawRect(new(r.Position.X + 1.5f * k, r.End.Y - 5f * k, bw, 4.2f * k), Ui.Shade); DrawRect(new(r.Position.X + 1.5f * k, r.End.Y - 4.8f * k, bw * Math.Min(1, c), 1.7f * k), new("5FC46A")); DrawRect(new(r.Position.X + 1.5f * k, r.End.Y - 2.6f * k, bw * Math.Min(1, q), 1.7f * k), new("E08A34")); if (g.Moving) DrawColoredPolygon([new(r.End.X + 2, p.Y - 5 * k), new(r.End.X + 8 * k, p.Y), new(r.End.X + 2, p.Y + 5 * k)], side); }
        else if (faint) { DrawDashedLine(r.Position, new(r.End.X, r.Position.Y), side, 1.5f, 4); DrawDashedLine(new(r.Position.X, r.End.Y), r.End, side, 1.5f, 4); }
        _hot.Add((r, g.Foreign ? new("contact", g.Ids[0]) : new("unit", g.Ids[0]))); _taken.Add(r);
    }
    void Number(Vector2 at, string t, float room, int size, Color c) => Print(at + new Vector2(Math.Max(0, (room - Wide(t, size, 2)) / 2), 0), t, size, 2, c);
    void DrawFleets(float k)
    {
        var by = new Dictionary<(int, bool, int), (int n, int ships, int id)>();
        foreach (var f in W.S.Forces)
        {
            if (Me >= 0 && !W.Intel.Sees(Me, f)) continue; if (f.Port >= 0 && Zoom < 9) continue; if (f.Zone < 0 && f.Port < 0) continue; var key = (f.Port >= 0 ? f.Port : f.Zone, f.Port >= 0, (int)f.Country); var v = by.GetValueOrDefault(key); int ships = W.Navy.Ships(f).Count; by[key] = (v.n + 1, v.ships + ships, v.n == 0 ? f.Id : v.id);
        }
        var slot = new Dictionary<(int, bool), int>();
        foreach (var ((at, port, c), v) in by)
        {
            int n = slot.GetValueOrDefault((at, port)); slot[(at, port)] = n + 1; var p = ToScreen(port ? SectorPos(Math.Max(0, M.Regions[at].PortSector)) : SeaPos(at)); if (!Visible_(p)) continue; p += port ? new Vector2(14, 14 + n * 17) * k : new Vector2(0, 16 + n * 20) * k; float w = 34 * k, h = 17 * k; var r = new Rect2(p.X - w / 2, p.Y - h / 2, w, h);
            DrawRect(r.Grow(1.3f), Sel.Kind == "force" && Sel.Id == v.id ? Ui.Gold : Ui.Shade); DrawRect(r, port ? Face : new("22384E")); DrawRect(new(r.Position, new(5 * k, h)), Tx.Colour(c)); DrawTextureRect(Icons.Get(port ? "anchor" : "ship", 14, new("EDE6D2")), new(r.Position.X + 7 * k, r.Position.Y + 2 * k, 12 * k, 12 * k), false); Number(new(r.Position.X + 19 * k, r.Position.Y + 12.5f * k), v.ships.ToString(), 14 * k, (int)(11 * k), Side(c));
            _hot.Add((r, new("force", v.id))); _taken.Add(r);
        }
        foreach (var f in W.S.Forces) if (f.Country == Me && Sel.Kind == "force" && Sel.Id == f.Id && f.Path.Length > 0) Route([f.Zone >= 0 ? SeaPos(f.Zone) : RegionPos(f.Port), .. f.Path.Where(z => z >= 0 && z < M.Seas.Length).Select(SeaPos)], Ui.Accent);
        foreach (var t in W.S.Convoys) if (t.Country == Me || Me < 0 || W.Allied(Me, t.Country)) { if (t.Path.Length == 0) continue; Route(t.Path.Skip(Math.Max(0, t.Step)).Select(NodePos).ToList(), new Color("8FC0EA"), 2, true, true); int node = t.Path[Math.Clamp(t.Step, 0, t.Path.Length - 1)]; var p = ToScreen(NodePos(node)); DrawCircle(p, 9.5f * k, Ui.Shade); DrawCircle(p, 8 * k, new("22384E")); DrawTextureRect(Icons.Get("ship", 14, Ui.Text), new(p.X - 6 * k, p.Y - 6 * k, 12 * k, 12 * k), false); _hot.Add((new(p.X - 9 * k, p.Y - 9 * k, 18 * k, 18 * k), new("convoy", t.Id))); }
    }
    /// <summary>Wings chosen by the player; the map shows how far they fly and where.</summary>
    public HashSet<int> ChosenWings = [];
    (float Y, float Lat)[]? _lats;
    float LatAt(float y)
    {
        _lats ??= [.. Enumerable.Range(0, M.SectorCount).Select(s => (M.SY[s], M.SLat[s])).OrderBy(p => p.Item1)]; int a = 0, b = _lats.Length - 1; if (y <= _lats[0].Y) return Math.Min(88, _lats[0].Lat + (_lats[0].Y - y)); if (y >= _lats[b].Y) return _lats[b].Lat; while (b - a > 1) { int m = (a + b) / 2; if (_lats[m].Y <= y) a = m; else b = m; }
        float d = _lats[b].Y - _lats[a].Y; return d < 0.0001f ? _lats[a].Lat : Mathf.Lerp(_lats[a].Lat, _lats[b].Lat, (y - _lats[a].Y) / d);
    }
    /// <summary>Points of the map at the same distance from a region; the map is flat, so far from the equator the circle becomes an oval.</summary>
    public Vector2[] RangeLine(int region, int km)
    {
        var c = RegionPos(region); double la = M.Regions[region].Lat; const int N = 72; var line = new Vector2[N + 1]; for (int i = 0; i <= N; i++) { var e = Vector2.Right.Rotated(Mathf.Tau * i / N); float lo = 0, hi = Bounds.Size.X / 2; if (e.Y < -0.001f) hi = Math.Min(hi, c.Y / -e.Y); for (int k = 0; k < 18; k++) { float m = (lo + hi) / 2; if (Simulation.Geography.MapDef.DistXY(c.X, la, c.X + e.X * m, LatAt(c.Y + e.Y * m)) < km) lo = m; else hi = m; } line[i] = c + e * lo; } return line;
    }
    readonly Dictionary<(int, int), Vector2[]> _ranges = [];
    void Reach()
    {
        foreach (var g in W.S.Wings.Where(a => ChosenWings.Contains(a.Id)).Select(a => (a.Base, Km: W.Air.Range(a))).Distinct()) { if (!_ranges.TryGetValue(g, out var l)) { if (_ranges.Count > 40) _ranges.Clear(); _ranges[g] = l = RangeLine(g.Base, g.Km); } for (int i = 1; i < l.Length; i += 2) Route([l[i - 1], l[i]], new("F2D05A"), 2.2f, false); }
    }
    /// <summary>Broad green ray from the airfield to the target of a chosen wing.</summary>
    void Beam(Vector2 from, Vector2 to)
    {
        var d = to - from; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); var a = ToScreen(from); var b = a + d * Zoom; if ((b - a).Length() < 8) return; var e = (b - a).Normalized(); var n = new Vector2(-e.Y, e.X); DrawColoredPolygon([a + n * 3, b + n * 8, b - n * 8, a - n * 3], new(0.42f, 0.85f, 0.42f, 0.55f)); DrawPolyline([a + n * 3, b + n * 8, b - n * 8, a - n * 3, a + n * 3], new(0.75f, 1, 0.7f, 0.8f), 1.2f, true);
    }
    void DrawWings(float k)
    {
        Reach(); foreach (var g in W.S.Wings.Where(a => Me < 0 || a.Country == Me || W.Allied(Me, a.Country)).GroupBy(a => (a.Base, a.Country)))
        {
            var p0 = RegionPos(g.Key.Base); foreach (var t in g.Where(a => a.Target >= 0 && a.Mission is not (AirMission.Rest or AirMission.Training)).GroupBy(a => (a.Target, a.SeaTarget))) if (t.Any(a => ChosenWings.Contains(a.Id))) Beam(p0, t.Key.SeaTarget ? SeaPos(t.Key.Target) : RegionPos(t.Key.Target)); else Route([p0, t.Key.SeaTarget ? SeaPos(t.Key.Target) : RegionPos(t.Key.Target)], new Color(Side(g.Key.Country), 0.55f), 1.6f, true, true);
            var p = ToScreen(p0) + new Vector2(-22, -14) * k; if (!Visible_(p)) continue; int planes = g.Sum(a => a.Planes); float w = 40 * k, h = 16 * k; var r = new Rect2(p.X - w / 2, p.Y - h / 2, w, h); DrawRect(r.Grow(1.3f), Ui.Shade); DrawRect(r, new("2B3440")); DrawRect(new(r.Position, new(4 * k, h)), Tx.Colour(g.Key.Country)); DrawTextureRect(Icons.Get("plane", 14, Side(g.Key.Country)), new(r.Position.X + 5 * k, r.Position.Y + 2 * k, 12 * k, 12 * k), false); Number(new(r.Position.X + 17 * k, r.Position.Y + 12 * k), planes.ToString(), 22 * k, (int)(11 * k), Side(g.Key.Country));
            _hot.Add((r, new("wing", g.First().Id)));
        }
    }
    /// <summary>Plan that is being edited and has not been saved yet.</summary>
    public Operation? Draft;
    void DrawOperations()
    {
        if (Me < 0) return; foreach (var o in Draft == null ? W.S.Operations : [.. W.S.Operations.Where(x => x.Id != Draft.Id), Draft]) if ((o.Country == Me || o == Draft) && o.State < OpState.Done) for (int i = 0; i < o.Phases.Count; i++)
                {
                    var p = o.Phases[i]; if (p.Targets.Length == 0) continue; Vector2 At(Phase x, int t) => x.Kind == "air" ? RegionPos(t) : SectorPos(t); var from = i == 0 || o.Phases[i - 1].Targets.Length == 0 ? p.Units.Select(u => W.DivById.GetValueOrDefault(u)).FirstOrDefault(d => d != null && d.Sector >= 0) is { } u0 ? SectorPos(u0.Sector) : At(p, p.Targets[0]) : At(o.Phases[i - 1], o.Phases[i - 1].Targets[0]);
                    var col = i == o.Current && o.State == OpState.Running ? Ui.Red : new Color(Ui.Accent, 0.8f); bool draft = o.State == OpState.Draft; foreach (int t in p.Targets) BigArrow(from, At(p, t), draft ? Ui.Gold : i == o.Current && o.State == OpState.Running ? new("D2321E") : new("B0452E"), i == o.Current || draft); var q = ToScreen(At(p, p.Targets[0])); DrawCircle(q, 10.5f, Ui.Shade); DrawCircle(q, 9, col); Number(q + new Vector2(-8, 5), (i + 1).ToString(), 16, 13, Colors.White); _hot.Add((new(q.X - 9, q.Y - 9, 18, 18), new("op", o.Id)));
                }
    }
}
