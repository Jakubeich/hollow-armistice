using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>What is selected on the map or opened from a list.</summary>
public readonly record struct Pick(string Kind, int Id)
{
    public static readonly Pick None = new("", -1);
    public string Key => Kind + ":" + Id;
}

/// <summary>The atlas: three meshes on the graphics card, colours in small textures; names, units and arrows are drawn above them.</summary>
public partial class WorldMap : MapCanvas
{
    public const int Tw = 128, Th = 64;
    public WorldSim W = null!; public int Me; public MapMode Mode = null!; public Pick Sel = Pick.None; public HashSet<int> Units = [];
    public MapMesh Mesh = null!; public int Hover = -1; public bool ShowUnits = true, ShowNames = true, Neutral;
    ShaderMaterial _land = null!, _lines = null!, _glow = null!; readonly Node2D[] _copies = new Node2D[3]; readonly List<Node2D> _far = [], _near = [];
    readonly byte[] _a = new byte[Tw * Th * 4], _b = new byte[Tw * Th * 4], _t = new byte[Tw * Th * 4]; ImageTexture _pal = null!, _hat = null!, _table = null!, _war = null!;
    public ImageTexture Pal => _pal; public ImageTexture Hat => _hat;
    long _version = -1; Dictionary<int, (Vector2 at, float wide)> _countryLabels = [];
    MapDef M => W.Map;

    public override void _Ready()
    {
        base._Ready();
        Mesh = MapMesh.Get(Path.Combine(App.I.Data.Root, "map"), M.SectorCount, M.Seas.Length);
        Bounds = new(0, 4, M.Width, M.Height - 12); WrapX = true; MinZoom = 3.6f; MaxZoom = 260;
        ShaderMaterial Mat(string f) => new() { Shader = GD.Load<Shader>("res://shaders/" + f + ".gdshader") };
        _land = Mat("land"); _lines = Mat("lines"); _glow = Mat("lines"); _glow.SetShaderParameter("glow", 1f);
        _pal = Tex(_a); _hat = Tex(_b); _table = Tex(_t); _war = ImageTexture.CreateFromImage(Image.CreateEmpty(256, 256, false, Image.Format.R8));
        _land.SetShaderParameter("pal", _pal); _land.SetShaderParameter("pal2", _hat); _land.SetShaderParameter("relief", GD.Load<Texture2D>("res://assets/map/height.png")); _land.SetShaderParameter("world", new Vector2(M.Width, M.Height));
        foreach (var m in new[] { _lines, _glow }) { m.SetShaderParameter("table", _table); m.SetShaderParameter("pal", _pal); m.SetShaderParameter("war", _war); m.SetShaderParameter("sectors", M.SectorCount); m.SetShaderParameter("seas", M.Seas.Length); }
        for (int i = 0; i < 3; i++)
        {
            var n = _copies[i] = new Node2D { Position = new((i - 1) * M.Width, 0) }; World.AddChild(n);
            foreach (var t in Mesh.FillTiles) n.AddChild(new MeshInstance2D { Mesh = t, Material = _land });
            foreach (var m in new[] { _glow, _lines }) { var far = new MeshInstance2D { Mesh = Mesh.LinesFar, Material = m }; n.AddChild(far); _far.Add(far); var near = new Node2D(); n.AddChild(near); _near.Add(near); foreach (var t in Mesh.LineTiles) near.AddChild(new MeshInstance2D { Mesh = t, Material = m }); }
        }
        AddChild(Models);
        Repaint();
    }
    /// <summary>Soldiers, vehicles, ships and aircraft standing on the map between the land and the counters.</summary>
    public readonly Figures Models = new();
    static ImageTexture Tex(byte[] d) => ImageTexture.CreateFromImage(Image.CreateFromData(Tw, Th, false, Image.Format.Rgba8, d));

    /// <summary>Fills the colour tables from the current map mode. Called when the state or the mode changes.</summary>
    public void Repaint()
    {
        if (Mode == null || _pal == null) return; int n = M.SectorCount; Mode.Prepare(this);
        void Put(byte[] d, int i, Color c) { d[i * 4] = (byte)c.R8; d[i * 4 + 1] = (byte)c.G8; d[i * 4 + 2] = (byte)c.B8; d[i * 4 + 3] = (byte)c.A8; }
        for (int s = 0; s < n; s++) { var (c, h) = Mode.Land(this, s); int own = W.S.Control[s], r = M.SectorRegion[s]; if (Guarded.TryGetValue(r, out var gc)) h = gc; Put(_a, s, c); Put(_b, s, h); if (Mode.Air) r = M.AirHub(r); /* the air map draws borders of air zones */ _t[s * 4] = (byte)(own + 1); _t[s * 4 + 1] = (byte)(r >> 8); _t[s * 4 + 2] = (byte)r; _t[s * 4 + 3] = 255; }
        for (int z = 0; z < M.Seas.Length; z++) { var (c, h) = Mode.Water(this, z); if (Guarded.TryGetValue(n + z, out var gc)) h = gc; Put(_a, n + z, c); Put(_b, n + z, h); }
        _pal.Update(Image.CreateFromData(Tw, Th, false, Image.Format.Rgba8, _a)); _hat.Update(Image.CreateFromData(Tw, Th, false, Image.Format.Rgba8, _b)); _table.Update(Image.CreateFromData(Tw, Th, false, Image.Format.Rgba8, _t));
        if (_version != W.MapVersion)
        {
            _version = W.MapVersion; var d = new byte[256 * 256]; for (int i = 0; i < W.N; i++) for (int j = 0; j < W.N; j++) if (W.WarM[i * W.N + j]) d[(j + 1) * 256 + i + 1] = 255;
            _war.Update(Image.CreateFromData(256, 256, false, Image.Format.R8, d)); PlaceCountryNames();
        }
        _land.SetShaderParameter("shade", Mode.Relief); _glow.SetShaderParameter("power", Mode.Colourful ? 1f : 0.3f); _lines.SetShaderParameter("sea_lines", Mode.SeaLines ? 1f : 0f); BuildGroups(); QueueRedraw();
    }
    public void SetMode(MapMode m) { Mode = m; Repaint(); }

    /// <summary>The name lies on the largest connected block of a state's sectors.</summary>
    void PlaceCountryNames()
    {
        _countryLabels = []; var done = new bool[M.SectorCount]; var best = new Dictionary<int, long>(); var q = new Queue<int>();
        for (int s0 = 0; s0 < M.SectorCount; s0++)
        {
            int c = W.S.Control[s0]; if (done[s0] || c < 0) continue; done[s0] = true; q.Enqueue(s0); long km = 0; double sx = 0, sy = 0; float x0 = 1e9f, x1 = -1e9f; var list = new List<int>();
            while (q.TryDequeue(out int s)) { list.Add(s); long k = M.SectorKm2[s] + 1; km += k; sx += M.SX[s] * (double)k; sy += M.SY[s] * (double)k; x0 = Math.Min(x0, M.SX[s]); x1 = Math.Max(x1, M.SX[s]); foreach (var l in M.Links[s]) if (!done[l.To] && W.S.Control[l.To] == c && Math.Abs(M.SX[l.To] - M.SX[s]) < 90) { done[l.To] = true; q.Enqueue(l.To); } }
            if (km <= best.GetValueOrDefault(c)) continue; best[c] = km; var mid = new Vector2((float)(sx / km), (float)(sy / km)); var near = list.MinBy(s => (M.SX[s] - mid.X) * (M.SX[s] - mid.X) + (M.SY[s] - mid.Y) * (M.SY[s] - mid.Y)); if (Mesh.At(mid) is var a && (a < 0 || a >= M.SectorCount || W.S.Control[a] != c)) mid = new(M.SX[near], M.SY[near]);
            float area = MathF.Sqrt(list.Sum(s => Mesh.Box[s].Area) * 0.55f); _countryLabels[c] = (mid, Math.Max(area, (x1 - x0) * 0.62f));
        }
    }

    public override void _Process(double dt)
    {
        base._Process(dt); if (Mode == null) return;
        World.Position = Size / 2 - Center * Zoom; World.Scale = new(Zoom, Zoom); float half = Size.X / 2 / Zoom;
        _copies[0].Visible = Center.X - half < 2; _copies[2].Visible = Center.X + half > M.Width - 2;
        bool detail = Zoom > 8; foreach (var n in _far) n.Visible = !detail; foreach (var n in _near) n.Visible = detail;
        foreach (var m in new[] { _land, _lines, _glow }) m.SetShaderParameter("zoom", Zoom);
        var p = Pointer; int h = new Rect2(Vector2.Zero, Size).HasPoint(p) && GetViewport().GuiGetHoveredControl() == this ? Mesh.At(ToWorld(p)) : -1;
        if (h != Hover) { Hover = h; _land.SetShaderParameter("hover", h); }
        _land.SetShaderParameter("sel", Sel.Kind == "sector" ? Sel.Id : Sel.Kind == "sea" ? M.SectorCount + Sel.Id : -1);
        if (_groupZoom != ZoomStep()) BuildGroups();
        // arrows of running plans move about twelve times a second
        if (Moving_ && !App.I.Settings.ReducedMotion && (_beat += dt) > 0.08) { _beat = 0; QueueRedraw(); }
    }
    double _beat;
    /// <summary>Writes the explanation of the place under the cursor.</summary>
    public Func<int, string>? Hint;
    public override string _GetTooltip(Vector2 at) => Hover < 0 || Hint == null || Cursor != null ? "" : Hint(Hover);

    // ------------------------------------------------------------- picking
    public Pick PickAt(Vector2 screen)
    {
        if (ShowUnits)
        {
            foreach (var (r, p) in _hot.AsEnumerable().Reverse()) if (r.HasPoint(screen)) return p;
        }
        int s = Mesh.At(ToWorld(screen)); return s < 0 ? Pick.None : s < M.SectorCount ? new("sector", s) : new("sea", s - M.SectorCount);
    }
    public Vector2 SectorPos(int s) => new(M.SX[s], M.SY[s]);
    public Vector2 RegionPos(int r) => new(M.Regions[r].X, M.Regions[r].Y);
    public Vector2 SeaPos(int z) => new(M.Seas[z].X, M.Seas[z].Y);
    public Vector2 NodePos(int n) => n < W.R ? RegionPos(n) : SeaPos(n - W.R);
    public bool Visible_(Vector2 s, float pad = 40) => s.X > -pad && s.Y > -pad && s.X < Size.X + pad && s.Y < Size.Y + pad;

    // ------------------------------------------------------------- overlay
    readonly List<Rect2> _taken = []; readonly List<(Rect2, Pick)> _hot = [];
    bool Free(Rect2 r) { foreach (var t in _taken) if (t.Intersects(r)) return false; _taken.Add(r); return true; }
    // The engine remembers only 128 shaped texts, a full map has more of them and would shape every name again in each frame.
    readonly Dictionary<(string, int, byte), TextLine> _set = [];
    TextLine Set(string t, int size, byte font) { if (_set.TryGetValue((t, size, font), out var l)) return l; if (_set.Count > 6000) _set.Clear(); l = new TextLine(); l.AddString(t, font == 1 ? Ui.Title : font == 2 ? Ui.Bold : Ui.Body, size); return _set[(t, size, font)] = l; }
    float Wide(string t, int size, byte font = 0) => Set(t, size, font).GetSize().X;
    void Print(Vector2 at, string t, int size, byte font, Color c, int halo = 0, Color? edge = null) { var l = Set(t, size, font); var p = new Vector2(at.X, at.Y - l.GetLineAscent()); if (halo > 0) l.DrawOutline(GetCanvasItem(), p, halo, edge ?? new Color(Ui.Shade, 0.85f)); if (_queue != null) _queue.Add((l, p, c)); else l.Draw(GetCanvasItem(), p, c); }
    /// <summary>Names never overlap, so all outlines go first and all letters after them; the renderer then joins them into a few batches.</summary>
    List<(TextLine, Vector2, Color)>? _queue; readonly List<(TextLine, Vector2, Color)> _letters = []; ImageTexture? _dot;
    ImageTexture Dot() { if (_dot != null) return _dot; var img = new Image(); img.LoadSvgFromString($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"28\" height=\"28\"><circle cx=\"14\" cy=\"14\" r=\"12.8\" fill=\"#{Ui.Text.ToHtml(false)}\"/><circle cx=\"14\" cy=\"14\" r=\"6.4\" fill=\"#{Ui.Win.ToHtml(false)}\"/></svg>", 1); return _dot = ImageTexture.CreateFromImage(img); }
    public void Text(Vector2 at, string t, int size, Color c, bool serif = false, float halo = 3, bool centre = true) { byte f = serif ? (byte)1 : (byte)0; if (centre) at.X -= Wide(t, size, f) / 2; Print(at, t, size, f, c, (int)(halo * 2)); }
    /// <summary>Time spent on plans, counters, names and the rest of the overlay; read by the stress test.</summary>
    public readonly long[] DrawTicks = new long[4]; public int Draws;
    public override void _Draw()
    {
        if (Mode == null) return; _taken.Clear(); _hot.Clear(); Models.Clear();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); void Lap(int k) { long t = System.Diagnostics.Stopwatch.GetTimestamp(); DrawTicks[k] += t - t0; t0 = t; }
        Tracking = Tool != null || Cursor != null; Mode.Under(this); DrawOperations(); DrawPlans(); Lap(0);
        if (ShowUnits) DrawMarkers(); Models.Stage(); Lap(1);
        if (ShowNames) DrawNames(); Lap(2);
        Mode.Over(this); DrawScaleBar(); DrawSelectionBox(); DrawCursor(); Lap(3); Draws++;
    }
    void DrawNames()
    {
        bool en = App.En; int fs = Ui.Fs(13);
        _letters.Clear(); var dots = new List<(Vector2 at, string name)>(); _queue = _letters;
        foreach (var (c, (at, wide)) in _countryLabels.OrderByDescending(x => x.Value.wide))
        {
            var p = ToScreen(at); if (!Visible_(p, 300)) continue; var t = Tx.Name(c).ToUpper(); float px = wide * Zoom; int size = (int)Math.Clamp(px / (t.Length * 0.78f), 0, 44); if (size < 9 || Zoom > 60) continue; if (px > Size.X * 1.6f) continue;
            float w = Wide(t, size, 1), gap = Math.Clamp((px * 0.72f - w) / t.Length, 0, size * 0.7f); w += gap * (t.Length - 1); if (!Free(new(p.X - w / 2, p.Y - size * 0.7f, w, size))) continue;
            float x = p.X - w / 2; bool dark = Mode.Colourful || Mode.Id is "physical" or "relations"; var col = dark ? new Color(0.05f, 0.045f, 0.04f, 0.88f) : new Color(Ui.Text, 0.78f); foreach (var ch in t) { var s = ch.ToString(); var q = new Vector2(x, p.Y + size * 0.35f); Print(q, s, size, 1, col, Math.Max(3, size / 7), dark ? new Color(Ui.Paper.Lightened(0.4f), 0.5f) : new Color(Ui.Shade, 0.6f)); x += Wide(s, size, 1) + gap; }
        }
        if (Zoom > 9)
        {
            int min = Zoom > 45 ? 0 : Zoom > 28 ? 60_000 : Zoom > 16 ? 300_000 : 1_000_000;
            foreach (var c in Cities()) if (c.Pop >= min || c.Capital && Zoom > 11)
                {
                    var p = ToScreen(new(c.X, c.Y)); if (!Visible_(p)) continue; var n = en ? c.En : c.Cs; float w = Wide(n, fs); float lift = 0; bool room = false; foreach (float dy in new[] { 0f, fs * 1.05f, -fs * 1.05f, fs * 1.8f }) if (Free(new(p.X + 6, p.Y - fs * 0.6f + dy, w + 4, fs * 1.05f))) { room = true; lift = dy; break; } if (!room) continue;
                    if (c.Capital) { DrawRect(new(p.X - 4.5f, p.Y - 4.5f, 9, 9), Ui.Shade); DrawRect(new(p.X - 3.5f, p.Y - 3.5f, 7, 7), Ui.Gold); DrawRect(new(p.X - 1.5f, p.Y - 1.5f, 3, 3), Ui.Shade); } else { DrawTextureRect(Dot(), new(p.X - 3.5f, p.Y - 3.5f, 7, 7), false); }
                    dots.Add((p + new Vector2(0, lift), n));
                }
            foreach (var (p, n) in dots) Text(p + new Vector2(8, fs * 0.35f), n, fs, Ui.Text, false, 2, false);
        }
        if (Mode.Air) { if (Zoom > 6) foreach (var z in M.AirZones) { var p = ToScreen(new(z.X, z.Y)); if (!Visible_(p, 80)) continue; var n = en ? z.En : z.Cs; int s = Ui.Fs(Zoom > 16 ? 15 : 12); float w = Wide(n, s, 1); foreach (float dy in new[] { 0f, s * 1.3f, -s * 1.3f }) if (Free(new(p.X - w / 2, p.Y - s * 0.8f + dy, w, s))) { Text(p + new Vector2(0, s * 0.3f + dy), n, s, new Color(Ui.Gold, 0.85f), true, 1.5f); break; } } }
        else if (Zoom > 30) foreach (var r in M.Regions) { var b = RegionMid(r.Id); var p = ToScreen(b); if (!Visible_(p, 80)) continue; var n = Tx.Region(r.Id); if (dots.Any(d => d.name == n)) continue; int s = Ui.Fs(12); float w = Wide(n, s, 1); if (Free(new(p.X - w / 2, p.Y - s * 0.8f, w, s))) Text(p + new Vector2(0, s * 0.3f), n, s, new Color(Ui.Text, 0.62f), true, 1.5f); }
        if (Zoom > (Mode.SeaLines ? 5 : 9)) foreach (var z in M.Seas) { var p = ToScreen(new(z.X, z.Y)); if (!Visible_(p, 80)) continue; var n = Tx.Sea(z.Id); int s = Ui.Fs(Zoom > 16 ? 14 : 12); float w = Wide(n, s, 1); if (Free(new(p.X - w / 2, p.Y - s * 0.8f, w, s))) Text(p + new Vector2(0, s * 0.3f), n, s, new Color(0.56f, 0.7f, 0.82f, 0.75f), true, 0); }
        _queue = null; foreach (var (l, at, c) in _letters) l.Draw(GetCanvasItem(), at, c);
    }
    MapDef.City[]? _cities; MapDef.City[] Cities() => _cities ??= M.Regions.SelectMany(r => r.Cities).OrderByDescending(c => c.Capital).ThenByDescending(c => c.Pop).ToArray();
    Vector2[]? _mid; Vector2 RegionMid(int r) { _mid ??= M.Regions.Select(x => { double k = 0, a = 0, b = 0; foreach (int s in x.Sectors) { double m = M.SectorKm2[s] + 1; k += m; a += M.SX[s] * m; b += M.SY[s] * m; } var v = new Vector2((float)(a / k), (float)(b / k)); return x.Sectors.Any(s => Math.Abs(M.SX[s] - v.X) > 40) ? new Vector2(x.X, x.Y) : v; }).ToArray(); return _mid[r]; }
    void DrawScaleBar()
    {
        double kmPerPx = 111.2 * Math.Cos(M.LatOf(Center.Y) * Math.PI / 180) / Zoom; if (kmPerPx <= 0) return; double want = kmPerPx * 120; double p = Math.Pow(10, Math.Floor(Math.Log10(want))); double km = want / p >= 5 ? 5 * p : want / p >= 2 ? 2 * p : p; float w = (float)(km / kmPerPx); var a = new Vector2(Size.X - RightPad - w - 16, Size.Y - BottomPad - 12);
        DrawLine(a, a + new Vector2(w, 0), Ui.Text, 2); DrawLine(a, a + new Vector2(0, -6), Ui.Text, 2); DrawLine(a + new Vector2(w, 0), a + new Vector2(w, -6), Ui.Text, 2); Text(a + new Vector2(w / 2, -5), $"{Tx.N((long)km)} km", Ui.Fs(11), Ui.Text, false, 2);
    }
    public float RightPad, BottomPad;
    /// <summary>Broad arrow of a planned attack: tapering body with slanted stripes and a dark edge.</summary>
    public void BigArrow(Vector2 from, Vector2 to, Color c, bool bright)
    {
        var d = to - from; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); var a = ToScreen(from); var b = a + d * Zoom; float len = (b - a).Length(); if (len < 12 || !Visible_(a, 600) && !Visible_(b, 600)) return; var e = (b - a) / len; var n = new Vector2(-e.Y, e.X); float w = Math.Clamp(len * 0.09f, 5, 15), head = Math.Min(len * 0.45f, w * 2.4f); a += e * Math.Min(len * 0.12f, 10); var neck = b - e * head;
        // the body bends a little, so arrows from one place do not lie on each other
        Vector2 Mid(float t) => a.Lerp(neck, t) + n * MathF.Sin(t * MathF.PI) * len * 0.05f; const int N = 14; var body = new List<Vector2>(); for (int i = 0; i <= N; i++) body.Add(Mid(i / (float)N) + n * w * (0.45f + 0.35f * i / N)); body.Add(neck + n * w * 1.55f); body.Add(b); body.Add(neck - n * w * 1.55f); for (int i = N; i >= 0; i--) body.Add(Mid(i / (float)N) - n * w * (0.45f + 0.35f * i / N)); var pts = body.ToArray();
        if (Geometry2D.TriangulatePolygon(pts).Length > 0) DrawColoredPolygon(pts, new Color(c, bright ? 0.82f : 0.5f)); int k = (int)(len / 13); for (int i = 1; i < k; i++) { float t = i / (float)k; var m = Mid(t); float h = w * (0.45f + 0.35f * t) * 0.92f; DrawLine(m - n * h - e * 4, m + n * h + e * 4, new Color(1, 0.92f, 0.8f, bright ? 0.32f : 0.18f), 3, true); } DrawPolyline([.. pts, pts[0]], new Color(Ui.Shade, 0.85f), 1.6f, true);
    }
    public void Route(IReadOnlyList<Vector2> pts, Color c, float width = 2.5f, bool arrow = true, bool dashed = false)
    {
        if (pts.Count < 2) return; var s = new Vector2[pts.Count]; s[0] = ToScreen(pts[0]); for (int i = 1; i < s.Length; i++) { var d = pts[i] - pts[i - 1]; d.X -= Bounds.Size.X * MathF.Round(d.X / Bounds.Size.X); s[i] = s[i - 1] + d * Zoom; }
        if (dashed) for (int i = 1; i < s.Length; i++) DrawDashedLine(s[i - 1], s[i], c, width, 7); else DrawPolyline(s, c, width, true);
        if (arrow) { var e = s[^1]; var d = (e - s[^2]).Normalized(); if (d.LengthSquared() > 0.5f) DrawColoredPolygon([e + d * 5, e - d * 8 + new Vector2(-d.Y, d.X) * 6, e - d * 8 - new Vector2(-d.Y, d.X) * 6], c); }
    }
}
