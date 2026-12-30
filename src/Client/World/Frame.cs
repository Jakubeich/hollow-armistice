using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Button whose explanation is written only when somebody asks for it.</summary>
public partial class TipButton : Button { public Func<string>? Tip; public override string _GetTooltip(Vector2 at) => Tip?.Invoke() ?? TooltipText; }

/// <summary>Bars around the map: numbers and windows top left, forces on the right, commanders below, map modes bottom right.</summary>
public partial class WorldScreen
{
    sealed class Cell { public TipButton B = null!; public Label L = null!; public TextureRect I = null!; public Func<(string text, Color? col)> Read = null!; }
    readonly List<Cell> _cells = []; readonly Dictionary<string, Button> _windowButtons = [];
    PanelContainer _modeBar = null!, _legend = null!, _outliner = null!; VBoxContainer _legendBody = null!, _forces = null!; HBoxContainer _generals = null!; MiniMap _mini = null!; string _forcesShown = "", _generalsShown = "", _alertsShown = ""; bool _miniOn, _legendOn = true;
    /// <summary>Windows in the order of the buttons, with the icon and the key.</summary>
    public static readonly (string id, string icon, string key)[] Windows = [("gov", "gov", "win_gov"), ("goals", "promise", "+win_gov"), ("intel", "eye", "+win_diplo"), ("research", "flask", "+cam_up"), ("diplo", "diplo", "win_diplo"), ("trade", "trade", "win_trade"), ("build", "hammer", "win_build"), ("production", "factory", "win_production"), ("recruit", "soldier", "win_recruit"), ("log", "truck", "win_log"), ("army", "star", "win_army"), ("eco", "coins", "+win_trade")];
    public static string KeyText(string k) { bool shift = k.StartsWith('+'); return (shift ? "Shift+" : "") + OS.GetKeycodeString(App.I.Settings.KeyFor(shift ? k[1..] : k)); }

    protected override void BuildTools()
    {
        foreach (var (id, icon, key) in Windows) { var b = Ui.IconButton(icon, App.T("book." + id) + "  [" + KeyText(key) + "]\n" + App.T("book." + id + ".d"), () => OpenBook(id), 24); b.CustomMinimumSize = new(40, 34); _windowButtons[id] = b; Tools.AddChild(b); }
        var f = new TipButton { CustomMinimumSize = new(84, 0), SizeFlagsVertical = SizeFlags.Fill, Tip = () => Tx.Name(Me) + "\n" + Tx.T(C.Exile ? "status.exile" : "status." + C.Status) + "\n" + App.T("gov." + C.Gov) }; f.Bare(Skin.Slot(4), Skin.PlateLit(4)); var pic = Ui.Img(Tx.Flag(Me), 76); pic.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 4); pic.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize; pic.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered; pic.MouseFilter = MouseFilterEnum.Ignore; f.AddChild(pic); f.Pressed += () => OpenBook("gov"); Crest.AddChild(f);
        void Add(Texture2D icon, Func<(string, Color?)> read, Func<string> tip, Action go)
        {
            var b = new TipButton { Tip = tip, FocusMode = FocusModeEnum.None, CustomMinimumSize = new(71, 27) }; b.Bare(Skin.Slot(2), Skin.PlateLit(2)); var i = new TextureRect { Texture = icon, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new(20, 20), MouseFilter = MouseFilterEnum.Ignore }; var l = Ui.L("", 12, null, false, true); l.MouseFilter = MouseFilterEnum.Ignore; var h = Ui.H(i, l); h.AddThemeConstantOverride("separation", 3); h.MouseFilter = MouseFilterEnum.Ignore; h.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 3); b.AddChild(h); b.Pressed += () => { App.I.Audio?.Play("click"); go(); }; Stats.AddChild(b); _cells.Add(new() { B = b, L = l, I = i, Read = read });
        }
        void Index(string icon, Ind i) => Add(Icons.Get(icon, 20), () => (i == Ind.Influence ? (C.I(i) / 10).ToString() : Tx.Pm(C.I(i)), i == Ind.Influence ? Ui.Gold : Tx.IndColour(i, C.I(i))), () => IndTip(i), () => OpenBook("gov", "politics"));
        void Goods(Good g) => Add(Art.Of(g, 20), () => { long need = C.Need[(int)g]; return (Tx.Short(W.National(Me, g) / 1000), need > 0 && W.National(Me, g) / need < 7 ? Ui.Bad : null); }, () => GoodTip(g), () => OpenBook("log", "stocks"));
        int Works(params Bld[] b) => W.RegionsOf[Me].Sum(r => b.Sum(x => (int)W.S.Regions[r].B[(int)x]));
        Index("star", Ind.Influence); Index("podium", Ind.Stability); Index("sword", Ind.WarSupport); Index("crowd", Ind.Trust); Add(Icons.Get("people", 20), () => (Tx.Short(C.Recruits), C.Recruits < 1000 ? Ui.Bad : null), () => App.T("top.recruits", Tx.People(C.Recruits), Tx.People(C.Active), Tx.People(C.Reserves)), () => OpenBook("recruit", "mobilisation"));
        Add(Art.Of(Bld.CivilFactory, 20), () => (Works(Bld.CivilFactory) + "/" + Works(Bld.ArmsFactory, Bld.VehiclePlant, Bld.AircraftPlant), null), () => App.T("top.factories", Works(Bld.CivilFactory), Works(Bld.ArmsFactory), Works(Bld.VehiclePlant), Works(Bld.AircraftPlant), Works(Bld.Shipyard)), () => OpenBook("production"));
        Add(Icons.Get("coins", 20), () => (Tx.Short(C.Treasury / 1000), C.Treasury < 0 || C.Debt > C.LastMonth.Taxes * 24 && C.LastMonth.Taxes > 0 ? Ui.Bad : null), () => App.T("top.money", Tx.Milli(C.Treasury), Tx.Milli(C.Debt), Tx.Signed(C.Month.Income - C.Month.Spending)), () => OpenBook("eco", "budget"));
        Goods(Good.Fuel); Goods(Good.Food); Goods(Good.Munitions); Goods(Good.Steel); Add(Icons.Get("soldier", 20), () => (W.S.Divisions.Count(d => d.Country == Me).ToString(), null), () => App.T("top.divisions", W.S.Divisions.Count(d => d.Country == Me)), () => OpenBook("army", "command")); Add(Icons.Get("target", 20), () => { int t = W.Score.Of(C).Total; return (t + " %", t >= 70 ? Ui.Good : null); }, () => { var sc = W.Score.Of(C); return App.T("sc.total") + "\n" + App.T("top.score", sc.Goals, sc.Services, sc.Reliability, sc.Administration, sc.Total); }, () => OpenBook("goals", "goals")); Goods(Good.Consumer);
        Button Small(string icon, string tip, Action a) { var b = Ui.IconButton(icon, tip, a, 13); b.CustomMinimumSize = new(24, 24); ClockTools.AddChild(b); return b; }
        Small("search", App.T("key.search") + "  [" + KeyText("search") + "]", Search); Small("history", App.T("world.timeline"), () => TimelineShown = !TimelineShown); if (App.I.Net != null) Small("ally", App.T("net.players"), LobbyScreen.Players); Small("help", App.T("menu.encyclopedia"), Encyclopedia.Open); Small("menu", App.T("menu.game"), GameMenu);
    }

    void BuildFrame()
    {
        TimelineShown = false;
        // map modes: two rows of small buttons, the legend above them
        var grid = new GridContainer { Columns = 10 }; grid.AddThemeConstantOverride("h_separation", 1); grid.AddThemeConstantOverride("v_separation", 1); foreach (var m in _modes) { var b = Ui.IconButton(m.Icon, App.T("mode." + m.Id) + "\n" + App.T("mode." + m.Id + ".d"), () => SetMode(m.Id), 16); _modeButtons[m.Id] = b; b.CustomMinimumSize = new(28, 26); grid.AddChild(b); }
        Button Side_(string icon, string tip, Action a) { var b = Ui.IconButton(icon, tip, a, 14); b.CustomMinimumSize = new(26, 26); return b; } var extra = Ui.V(Side_("globe", App.T("world.minimap"), () => { _miniOn = !_miniOn; Arrange(); }), Side_("layers", App.T("world.legend"), () => { _legendOn = !_legendOn; BuildLegend(); })); extra.AddThemeConstantOverride("separation", 1); var home = Ui.V(Side_("target", App.T("key.capital") + "  [" + KeyText("capital") + "]", GoHome), Side_("mail", App.T("key.next_alert") + "  [" + KeyText("next_alert") + "]", NextAlert)); home.AddThemeConstantOverride("separation", 1);
        _modeBar = new PanelContainer(); _modeBar.AddThemeStyleboxOverride("panel", Skin.Strip(3)); var mb = Ui.H(home, grid, extra); mb.AddThemeConstantOverride("separation", 4); _modeBar.AddChild(mb); AddChild(_modeBar);
        _legendBody = Ui.V(); _legendBody.AddThemeConstantOverride("separation", 2); _legend = new PanelContainer(); _legend.AddThemeStyleboxOverride("panel", Skin.Strip(6)); _legend.AddChild(_legendBody); AddChild(_legend); _legendBody.MinimumSizeChanged += () => Callable.From(Arrange).CallDeferred();
        _mini = new MiniMap { Host = M, Visible = false }; AddChild(_mini);
        _forces = Ui.V(); _forces.AddThemeConstantOverride("separation", 2); _outliner = new PanelContainer(); _outliner.AddThemeStyleboxOverride("panel", Skin.None); _outliner.AddChild(_forces); AddChild(_outliner); _generals = Ui.H(); _generals.AddThemeConstantOverride("separation", 3); AddChild(_generals);
        _ops = new PanelContainer { Visible = false }; _ops.AddThemeStyleboxOverride("panel", Skin.Strip(5)); _ops.MinimumSizeChanged += () => Callable.From(Arrange).CallDeferred(); AddChild(_ops);
        foreach (var x in new Control[] { Bottom, Side, Side2, TopLeft, ClockBox, Alerts }) x.MoveToFront();
    }
    protected override float LeftStart => _bookWidth = BookOpen ? Math.Min(Math.Max(WidthOf(_pageId), _book.GetCombinedMinimumSize().X), Size.X) : 0;
    protected override void Arrange()
    {
        // as many numbers as fit beside the clock, and still some room for the signs of notices
        if (_cells.Count > 0 && ClockBox != null) { float room = Size.X - ClockBox.GetCombinedMinimumSize().X - 100, use = Tools.GetCombinedMinimumSize().X; foreach (var b in _windowButtons.Values) b.CustomMinimumSize = new(room < 520 ? 34 : 40, 34); float free = Math.Max(room - (room > 760 ? 160 : 0), 420); int n = (int)(free / 73); for (int i = 0; i < _cells.Count; i++) _cells[i].B.Visible = i < n; }
        base.Arrange();
    }
    protected override void OnArrange()
    {
        if (_modeBar == null) return; Alerts.Visible = Alerts.Position.Y < 20 || LeftEdge < Size.X - 304; float bottom = Size.Y - BottomEdge, right = Size.X;
        if (_book != null && BookOpen) { _book.Position = new(0, TopEdge + 2); _book.Size = new(_bookWidth, bottom - TopEdge - 2); }
        var mb = _modeBar.GetCombinedMinimumSize(); _modeBar.Size = mb; _modeBar.Position = new(right - mb.X, bottom - mb.Y); float y = _modeBar.Position.Y - 3; bool free = right - LeftEdge > mb.X + 4; _modeBar.Visible = free;
        if (_miniOn && free && Size.Y > 560) { float h = mb.X * 0.47f; _mini.Visible = true; _mini.Size = new(mb.X, h); _mini.Position = new(right - mb.X, y - h); y -= h + 3; } else _mini.Visible = false;
        var lg = _legend.GetCombinedMinimumSize(); _legend.Size = lg; _legend.Visible = free && _legendOn && y - lg.Y > TopEdge + 8; _legend.Position = new(right - lg.X, y - lg.Y); if (_legend.Visible) y -= lg.Y + 3;
        float roomy = right - LeftEdge; _outliner.Visible = roomy > 620; float top = TopEdge + 6 + (Alerts.Position.Y > 20 && Alerts.GetChildCount() > 0 ? 80 : 0); _outliner.Position = new(right - 190, top); _outliner.Size = new(190, 0); int rows = Math.Max(0, (int)((y - top) / 30)); if (rows != _forceRows) { _forceRows = rows; _forcesShown = ""; }
        float x0 = LeftEdge + 6, x1 = right - (free ? mb.X : 0) - 8; int cards = (int)((x1 - x0) / 63); if (cards != _generalRoom) { _generalRoom = cards; _generalsShown = ""; BuildGenerals(); } var gs = _generals.GetCombinedMinimumSize(); _generals.Visible = cards >= 2; _generals.Size = gs; _generals.Position = new(Math.Clamp(Size.X / 2 - gs.X / 2, x0, Math.Max(x0, x1 - gs.X)), bottom - gs.Y - 2);
        if (_slim != right - x0 < 548) { _slim = !_slim; _opsShown = "?"; Callable.From(BuildOps).CallDeferred(); }
        var os = _ops.GetCombinedMinimumSize(); _ops.Visible = _opsShown != "" && _ops.GetChildCount() > 0 && (os.X <= right - x0 || _opsShown == "?"); _ops.Size = os; _ops.Position = new(Math.Clamp(Size.X / 2 - os.X / 2, x0, Math.Max(x0, right - os.X - 4)), (_generals.Visible ? _generals.Position.Y : _modeBar.Position.Y) - os.Y - 3);
        M.RightPad = free ? mb.X : 0; M.BottomPad = BottomEdge;
    }
    int _forceRows = -1, _generalRoom = -1; readonly List<(Button b, MeterBar bar, Label n)> _forceSeen = []; Action[] _forceGo = [];

    void BuildTop()
    {
        foreach (var c in _cells) { var (t, col) = c.Read(); if (c.L.Text != t) c.L.Text = t; Ui.Tint(c.L, col ?? Ui.Text); }
        foreach (var (id, b) in _windowButtons) { string k = BookOpen && _bookId == id ? "copper" : ""; if (b.GetMeta("k", "-").AsString() != k) { b.SetMeta("k", k); b.Metal(k, 3, 3); } }
        BuildForces(); BuildGenerals(); BuildOps(); Guard();
    }

    /// <summary>List of own forces on the right: armies, task forces, wings. A click selects them on the map.</summary>
    void BuildForces()
    {
        var l = new List<(string key, string icon, Color col, string name, string n, int bar, bool on, string tip, Action go)>(); var divs = W.S.Divisions.Where(d => d.Country == Me && d.Sector >= 0).ToList();
        foreach (var a in C.Armies) { var u = divs.Where(d => d.Army == a.Id).ToList(); if (u.Count == 0) continue; var x = a; l.Add(("a", "soldier", new(a.Colour), Tx.Stored(a.Name), u.Count.ToString(), (int)u.Average(d => W.Land.Readiness(d)), u.Any(d => M.Units.Contains(d.Id)), Tx.Stored(a.Name) + "\n" + T("unit.commander") + ": " + Tx.Commander(C, a.Commander) + "\n" + T("ar.divisions") + ": " + u.Count + "\n" + T("unit.supply") + ": " + Tx.Pm((int)u.Average(d => d.Supply)), () => SelectArmy(x))); }
        var free = divs.Where(d => d.Army < 0 && d.Mode != DivMode.Training).ToList(); if (free.Count > 0) l.Add(("a", "soldier", Ui.Soft, T("cmd.no_army"), free.Count.ToString(), (int)free.Average(d => W.Land.Readiness(d)), free.Any(d => M.Units.Contains(d.Id)), T("cmd.no_army") + "\n" + T("ar.note"), () => { M.Units = [.. free.Select(d => d.Id)]; M.FlyTo(M.SectorPos(free[0].Sector), Math.Max(M.Zoom, 18)); Select(new("units", M.Units.Min())); }));
        foreach (var f in W.S.Forces.Where(f => f.Country == Me)) { var x = f; l.Add(("f", "ship", new("7DB0DC"), Tx.Stored(f.Name), W.Navy.Ships(f).Count.ToString(), f.Fuel, Ships.Contains(f.Id) || M.Sel.Kind == "force" && M.Sel.Id == f.Id, Tx.Stored(f.Name) + "\n" + T("navm." + f.Mission) + (f.Note != "" ? "\n✕ " + T(f.Note) : ""), () => { SetMode("naval"); FlyToPick(new("force", x.Id)); SelectFleet(x.Fleet, x.Id); })); }
        foreach (var w in W.S.Wings.Where(w => w.Country == Me)) { var x = w; l.Add(("w", "plane", new("A9C39A"), Tx.Stored(w.Name), w.Planes.ToString(), 1000 * w.Ready / Math.Max(1, w.Planes), Wings.Contains(w.Id), Tx.Stored(w.Name) + "\n" + T("airm." + w.Mission) + (w.Limit != "" ? "\n✕ " + T(w.Limit) : ""), () => { SetMode("air"); FlyToPick(new("wing", x.Id)); SelectBase(x.Base, x.Id); })); }
        int max = Math.Max(0, _forceRows); var seen = l.Take(l.Count > max ? max - 1 : max).ToList(); string sig = _forceRows + "|" + l.Count + "|" + string.Join(";", seen.Select(x => x.key + x.name + x.on));
        _forceGo = [.. seen.Select(x => x.go)]; void Fill(int i) { var x = seen[i]; var (b, bar, n) = _forceSeen[i]; var c = Tx.Level(x.bar + 150); if (c == Ui.Good) c = Ui.Bar; if (n.Text != x.n) n.Text = x.n; if (bar.Bar != c || (int)(bar.Value * 50) != x.bar / 20) { bar.Bar = c; bar.Value = x.bar / 1000.0; bar.QueueRedraw(); } if (b.TooltipText != x.tip) b.TooltipText = x.tip; }
        if (sig == _forcesShown) { for (int i = 0; i < _forceSeen.Count; i++) Fill(i); return; } // the same rows: only numbers change, the layout stays
        _forcesShown = sig; Ui.Clear(_forces); _forceSeen.Clear(); foreach (var x in seen)
        {
            int at = _forceSeen.Count; var num = Ui.L(x.n, 13, Ui.Gold, false, true);
            var nm = Ui.L(x.name, 12); nm.ClipText = true; nm.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; nm.Expand(); var bar = new MeterBar { Value = x.bar / 1000.0, Bar = Tx.Level(x.bar + 150) == Ui.Good ? Ui.Bar : Tx.Level(x.bar + 150), CustomMinimumSize = new(20, 4) }.Expand(); var row = Ui.H(new ColorRect { Color = x.col, CustomMinimumSize = new(4, 20) }, Ui.Icon(x.icon, 16), Ui.V(nm, bar).Expand(), num); row.AddThemeConstantOverride("separation", 5); ((VBoxContainer)row.GetChild(2)).AddThemeConstantOverride("separation", 0); var b = Ui.CardButton(row, () => { if (at < _forceGo.Length) _forceGo[at](); }, x.tip, x.on, Skin.Strip(3), 3); b.CustomMinimumSize = new(190, 28); b.FocusMode = FocusModeEnum.None; _forces.AddChild(b); _forceSeen.Add((b, bar, num));
        }
        if (l.Count > max && max > 0) { var b = Ui.B(T("ui.and_more", l.Count - max + 1), () => OpenBook("army")); b.Metal("", 4, 2); _forces.AddChild(b); }
    }
}
