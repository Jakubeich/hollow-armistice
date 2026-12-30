using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Choice of the campaign on one sheet: start dates, eight leaders worth playing, flags of every state, papers about the chosen one. A state may also be picked straight on the map.</summary>
public partial class NewGame : Control
{
    string _scenario = "1937", _difficulty = "normal", _ai = "historical", _seed = "1937", _part = "all", _find = ""; bool _fog = true, _onMap; WorldSim? _w; int _sel = -1; WorldMap? _map; Label _wait = null!; Win _win = null!; PanelContainer _strip = null!; Task? _load; string? _error; readonly Dictionary<string, WorldSim> _made = [];
    VBoxContainer _top = null!, _foot = null!; HFlowContainer _flags = null!; Label _count = null!;
    public static readonly string[] Difficulties = ["very_easy", "easy", "normal", "hard", "very_hard"]; static readonly string[] Parts = ["all", "europe", "near_east", "africa", "asia", "oceania", "north_america", "south_america"];
    public string Scenario => _scenario; public WorldMap? Map => _map; public int Chosen => _sel; public bool Ready_ => _w != null && _map != null;

    public override void _Ready()
    {
        var bg = new MenuPicture(); bg.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(bg);
        _win = new Win(App.T("ng.choose"), () => App.I.Show(new MainMenu()), true, 12); AddChild(_win); _win.Body.AddThemeConstantOverride("separation", 7); _win.Body.AddChild(_top = Ui.V()); _win.Body.AddChild(_foot = Ui.V().Expand(true)); _strip = new PanelContainer { Visible = false }; _strip.AddThemeStyleboxOverride("panel", Skin.Window(10)); AddChild(_strip);
        _wait = Ui.L(App.T("ng.loading"), 22, Ui.Text, false, false, true); _wait.SetAnchorsAndOffsetsPreset(LayoutPreset.Center); _wait.GrowHorizontal = GrowDirection.Both; AddChild(_wait); Resized += Arrange; Arrange(); BuildTop(); Prepare();
    }
    void Arrange()
    {
        float w = Math.Min(Size.X, 1240 * Math.Max(1, (float)App.I.Settings.TextScale * 0.95f)), h = Math.Min(Size.Y, 940); _win.Position = new((Size.X - w) / 2, (Size.Y - h) / 2); _win.CustomMinimumSize = new(w, h); _win.Size = new(w, h);
        _strip.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom); _strip.GrowHorizontal = GrowDirection.Both; _strip.GrowVertical = GrowDirection.Begin; _strip.OffsetBottom = -14;
    }
    void Prepare()
    {
        _w = null; _wait.Visible = true; if (_map != null) { _map.QueueFree(); _map = null; } _foot.Visible = false; if (_made.TryGetValue(_scenario, out var w)) { _w = w; return; } var id = _scenario; WorldContent c; try { c = App.I.World; } catch (ContentException e) { _error = e.Message; return; }
        _load = Task.Run(() => { try { var x = WorldFactory.Create(c, id, new GameSettings { Scenario = id }); lock (_made) _made[id] = x; } catch (Exception e) { _error = e.Message; } });
    }
    public override void _Process(double dt)
    {
        if (_error != null) { _wait.Text = _error; _error = null; return; } if (_w == null) { lock (_made) if (_made.TryGetValue(_scenario, out var w)) _w = w; if (_w == null) return; } if (_map != null) return;
        Tx.W = _w; _wait.Visible = false; _map = new WorldMap { W = _w, Me = -1, Neutral = true, ShowUnits = false, ShowNavy = false, Mode = MapMode.All()[0], Visible = _onMap }; _map.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(_map); MoveChild(_map, 1); _map.Clicked = (p, _) => { int s = _map.PickAt(p) is { Kind: "sector" } k ? k.Id : -1; if (s >= 0) Pick_(_w.S.Regions[_w.Map.SectorRegion[s]].Admin); }; _map.Zoom = _map.TargetZoom = 9; var first = _w.Content.Scenarios[_scenario].Recommended.FirstOrDefault() ?? "UKG"; BuildTop(); Pick_(_w.Tag(first)?.Id ?? 0);
    }
    public void Pick_(int c)
    {
        if (_w == null || _map == null || c < 0 || !_w.S.Countries[c].Alive) return; bool first = _sel < 0; _sel = c; _map.Sel = new("country", c); _map.Me = -1; var x = _w.S.Countries[c]; int cap = x.Exile ? x.HomeCapital : x.Capital; if (cap >= 0) _map.FlyTo(_map.RegionPos(cap)); BuildTop(); BuildFoot(); BuildStrip(); _map.Repaint(); if (!first) App.I.Audio?.Play("select");
    }
    /// <summary>Hides the sheet and leaves the map with a strip at the bottom, or brings the sheet back.</summary>
    public void OnMap(bool on) { _onMap = on; _win.Visible = !on; _strip.Visible = on; if (_map != null) _map.Visible = on; BuildStrip(); }

    static Control Column(string face, Control inner) => face == "paper" ? Ui.Sheet(Ui.Scroll(inner), 14).Expand(true) : Ui.Card(inner, Ui.Deep, 10).Expand(true);
    string PartOf(Country c)
    {
        int cap = c.HomeCapital >= 0 ? c.HomeCapital : c.Capital; if (cap < 0) return "all"; var r = _w!.Map.Regions[cap]; double lon = r.X + _w.Map.LonCut, lat = r.Lat; while (lon > 180) lon -= 360; while (lon < -180) lon += 360;
        return lon < -30 ? lat > 13 ? "north_america" : "south_america" : lon > 110 && lat < -10 ? "oceania" : lon > 63 ? "asia" : lat > 35 && !(lon > 29 && lat < 42) ? "europe" : lon < 34 && lat < 35 ? "africa" : lat < 12 ? "africa" : "near_east";
    }
    void BuildTop()
    {
        bool low = Size.Y < 800; int face = low ? 58 : 104; Ui.Clear(_top); _top.AddThemeConstantOverride("separation", 7);
        // start dates
        var dates = Ui.H(); foreach (var id in _w?.Content.Scenarios.Keys.Order(StringComparer.Ordinal).ToArray() ?? WorldLoader.ScenarioIds) { var s = id; bool on = id == _scenario; var b = Ui.B(App.T("scen.w" + id), () => { if (_scenario == s) return; _scenario = s; _sel = -1; BuildTop(); Prepare(); }, App.T("scen.w" + id + ".s"), on ? "check" : ""); b.Metal(on ? "copper" : "", 14, low ? 4 : 8); b.AddThemeFontOverride("font", Ui.Title); b.AddThemeFontSizeOverride("font_size", Ui.Fs(16)); dates.AddChild(b.Expand()); } _top.AddChild(dates); if (_w == null) return;
        // leaders
        var rec = _w.Content.Scenarios[_scenario].Recommended.Select(t => _w.Tag(t)).Where(c => c is { Alive: true }).Take(8).ToList(); var faces = Ui.H(); faces.AddThemeConstantOverride("separation", 5); foreach (var c in rec)
        {
            int id = c!.Id; string head = c.Cabinet.Find(m => m.Post == "head")?.Name ?? ""; var name = Ui.L(Tx.Name(id), 12, null, false, true); name.HorizontalAlignment = HorizontalAlignment.Center; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; var pic = Ui.Img(Art.Portrait(head, "", face), face); pic.CustomMinimumSize = new(0, face); var flag = Ui.Img(Tx.Flag(id), 30); flag.CustomMinimumSize = new(0, low ? 20 : 30); var v = Ui.V(pic, flag, name); v.AddThemeConstantOverride("separation", 3); faces.AddChild(Ui.CardButton(v, () => Pick_(id), Tx.Name(id) + (head == "" ? "" : "\n" + head), id == _sel, null, 5).Expand());
        }
        _top.AddChild(faces);
        // parts of the world and every flag
        var parts = Ui.H(); parts.AddThemeConstantOverride("separation", 2); foreach (var p in Parts) { var q = p; var b = Ui.B(App.T("ng.part_" + p), () => { _part = q; BuildTop(); }); b.Metal(_part == p ? "copper" : "", 6, 3); b.AddThemeFontSizeOverride("font_size", Ui.Fs(12)); b.ClipText = true; b.TooltipText = App.T("ng.part_" + p); parts.AddChild(b.Expand()); } var box = new LineEdit { PlaceholderText = App.T("ng.search"), ClearButtonEnabled = true, Text = _find, CustomMinimumSize = new(170, 0) }; box.TextChanged += t => { _find = t; FillFlags(); }; parts.AddChild(box); _top.AddChild(parts);
        _flags = new HFlowContainer().Expand(); _flags.AddThemeConstantOverride("h_separation", 3); _flags.AddThemeConstantOverride("v_separation", 3); var sc = Ui.Scroll(_flags); sc.CustomMinimumSize = new(0, low ? 58 : 92); sc.SizeFlagsVertical = SizeFlags.ShrinkBegin; _top.AddChild(Ui.Card(sc, Ui.Deep, 5)); FillFlags();
    }
    void FillFlags()
    {
        Ui.Clear(_flags); foreach (var c in _w!.S.Countries.Where(c => c.Alive && (_part == "all" || PartOf(c) == _part) && (_find == "" || App.Plain(Tx.Name(c.Id)).Contains(App.Plain(_find), StringComparison.OrdinalIgnoreCase))).OrderBy(c => Tx.Name(c.Id), Words.Order)) { int id = c.Id; var i = Ui.Img(Tx.Flag(id), 36); i.CustomMinimumSize = new(36, 24); _flags.AddChild(Ui.CardButton(i, () => Pick_(id), Tx.Name(id) + (c.Exile ? " (" + App.T("status.exile") + ")" : ""), id == _sel, null, 3)); }
    }
    void BuildFoot()
    {
        if (_w == null) return; Ui.Clear(_foot); _foot.Visible = true; var c = _w.S.Countries[_sel]; var d = Tx.Def(_sel); var cols = Ui.H().Expand(true); cols.AddThemeConstantOverride("separation", 8); _foot.AddChild(cols);
        // typed facts
        var v = Ui.V(); v.AddThemeConstantOverride("separation", 3); void Title_(VBoxContainer b, string t) { var l = Ui.Typed(t, 16); l.HorizontalAlignment = HorizontalAlignment.Center; b.AddChild(l); } void Part_(VBoxContainer b, string k) { b.AddChild(Ui.Gap(3)); var l = Ui.Typed(App.T(k).ToUpper(), 12, false, new("6B2A1C")); b.AddChild(l); b.AddChild(new ColorRect { Color = new("2C231888"), CustomMinimumSize = new(0, 1) }); } void F(string k, string t) => v.AddChild(Ui.TypedRow(App.T(k), t)); Title_(v, (App.En ? d.EnFormal : d.CsFormal) is { Length: > 0 } fn ? fn : Tx.Name(_sel));
        Part_(v, "ng.government"); v.AddChild(Ui.Typed($"{App.T("gov." + c.Gov)}, {Tx.Party(c, c.Ruling)}", 13, true)); foreach (var m in c.Cabinet.Where(m => m.Post is "head" or "pm" or "foreign" && !m.Fictional)) F("post." + m.Post, m.Name); F("ind.Trust", Tx.Pm(c.I(Ind.Trust))); F("ind.Stability", Tx.Pm(c.I(Ind.Stability))); if (c.Overlord >= 0) F("in.overlord", Tx.Name(c.Overlord));
        var regs = _w.RegionsOf[_sel]; long B(Bld b) => regs.Sum(r => (long)_w.S.Regions[r].B[(int)b]); Part_(v, "ng.economy"); F("col.people", Tx.People(regs.Sum(r => _w.S.Regions[r].Civilians))); F("ng.regions", regs.Count.ToString()); F("ng.factories", Tx.N(B(Bld.CivilFactory) + B(Bld.ArmsFactory) + B(Bld.Engineering) + B(Bld.VehiclePlant) + B(Bld.AircraftPlant) + B(Bld.Shipyard))); F("ng.steel", Tx.N(B(Bld.Steelworks)));
        Part_(v, "ng.forces"); F("ng.divisions", _w.S.Divisions.Count(x => x.Country == _sel).ToString()); F("ng.planes", Tx.N(_w.S.Wings.Where(a => a.Country == _sel).Sum(a => a.Planes))); foreach (var g in _w.S.Ships.Where(s => s.Country == _sel).GroupBy(s => s.Class).OrderBy(g => g.Key)) F("ship." + g.Key, g.Count().ToString()); cols.AddChild(Column("paper", v));
        // choice and rules of the game
        string hint = _w.Content.Scenarios[_scenario].Countries.FirstOrDefault(x => x.Tag == c.Tag)?.DifficultyHint ?? "normal"; bool low = Size.Y < 800; var flag = Ui.Img(Tx.Flag(_sel), 90); flag.CustomMinimumSize = new(0, low ? 44 : 84); var nm = Ui.H1(Tx.Name(_sel)); nm.HorizontalAlignment = HorizontalAlignment.Center; nm.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var m2 = Ui.V(flag, nm); Control Line_(string k, Control x) => Ui.H(Ui.L(App.T(k), 12, Ui.Soft).Min(92), x.Expand()); m2.AddChild(Line_("ng.difficulty", Ui.Choice(Difficulties.Select(x => App.T("diff." + x) + (x == hint ? " ★" : "")), Array.IndexOf(Difficulties, _difficulty), i => _difficulty = Difficulties[i]).Tip(App.T("ng.difficulty_tip", App.T("diff." + hint))))); m2.AddChild(Line_("ng.ai", Ui.Choice([App.T("ng.historical"), App.T("ng.open")], _ai == "open" ? 1 : 0, i => _ai = i == 1 ? "open" : "historical").Tip(App.T("ng.ai_tip")))); var seed = new LineEdit { Text = _seed, MaxLength = 9 }; seed.TextChanged += t => _seed = t; m2.AddChild(Line_("ng.seed", seed)); m2.AddChild(Ui.Check(App.T("ng.fog"), _fog, on => _fog = on));
        var mid = Ui.V(Ui.Scroll(m2), Ui.H(Ui.B(App.T("menu.to_main"), () => App.I.Show(new MainMenu()), "", "left").Expand(), Ui.B(App.T("ng.on_map"), () => OnMap(true), "", "map").Expand()), Big()).Expand(true); cols.AddChild(Column("dark", mid));
        // typed history
        var h = Ui.V(); h.AddThemeConstantOverride("separation", 4); Title_(h, App.T("ng.history")); h.AddChild(Ui.Typed(App.T("scen.w" + _scenario + ".d"), 13, true)); void Li(string k, IEnumerable<string> l, Color? col = null) { var a = l.ToList(); if (a.Count == 0) return; Part_(h, k); foreach (var s in a) h.AddChild(Ui.Typed("– " + s, 12, true, col)); } Li("ng.strengths", App.En ? d.StrengthsEn : d.StrengthsCs); Li("ng.problems", App.En ? d.ProblemsEn : d.ProblemsCs, new("7A2418"));
        var al = _w.Diplomacy.AllianceOf(_sel); var tr = _w.S.Treaties.Where(t => t.Active && (t.A == _sel || t.B == _sel) && t.Kind is TreatyKind.Guarantee or TreatyKind.NonAggression or TreatyKind.Alliance or TreatyKind.MilitaryAccess).DistinctBy(t => (t.Kind, t.A == _sel ? t.B : t.A)).Take(8).Select(t => App.T("treaty." + t.Kind) + " – " + Tx.Name(t.A == _sel ? t.B : t.A)); Li("ng.allies", al == null ? tr : tr.Prepend(Tx.Stored(al.Name) + ": " + string.Join(", ", al.Members.Where(m => m != _sel).Select(m => Tx.Name(m))))); Li("page.goals", c.Goals.Select(g => App.T("goal." + g.Id))); h.AddChild(Ui.Gap(4)); h.AddChild(Ui.Typed(App.T("ng.sources"), 11, true, Ui.PenSoft)); cols.AddChild(Column("paper", h));
    }
    Button Big() { var b = Ui.B(App.T("ng.start", Tx.Name(_sel)), Start, "", "play", true); b.CustomMinimumSize = new(0, 42); b.AddThemeFontSizeOverride("font_size", Ui.Fs(15)); b.ClipText = true; b.TooltipText = App.T("ng.start", Tx.Name(_sel)); return b; }
    void BuildStrip()
    {
        Ui.Clear(_strip); if (!_onMap || _w == null || _sel < 0) return; var c = _w.S.Countries[_sel]; var f = Ui.Img(Tx.Flag(_sel), 60); f.CustomMinimumSize = new(66, 44); _strip.AddChild(Ui.H(f, Ui.V(Ui.H1(Tx.Name(_sel)), Ui.L($"{App.T("gov." + c.Gov)}, {Tx.Party(c, c.Ruling)}", 12, Ui.Soft)).Min(240), Ui.B(App.T("ng.choose"), () => OnMap(false), "", "left"), Big()));
    }
    void Start()
    {
        if (_w == null) return; var tag = _w.S.Countries[_sel].Tag; var g = new GameSettings { Scenario = _scenario, Difficulty = _difficulty, AiMode = _ai, Fog = _fog, Seed = ulong.TryParse(_seed, out var s) ? s : Simulation.Core.StableHash.Of(_seed), Mods = [.. App.I.Settings.ActiveMods] };
        try { var w = WorldFactory.Create(App.I.World, _scenario, g); var c = w.Tag(tag)!; w.SetHuman(c, true, _difficulty); App.I.Show(new WorldScreen(w, c.Id)); } catch (Exception e) when (e is ContentException or InvalidOperationException) { App.I.Toast(e.Message, true); }
    }
}
