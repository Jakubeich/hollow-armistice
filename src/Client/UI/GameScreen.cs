using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Client;

/// <summary>What the context panel shows about the selected thing. Every builder reads live simulation state.</summary>
public sealed class Inspection
{
    public string Key = "", Title = "", Icon = "info"; public Texture2D? Picture;
    public Func<Control>? State, Causes, Options, History, Related;
}

/// <summary>Frame of every playable screen: the map fills it, numbers and tools lie top left, the clock top right, windows open on the left, the timeline folds out below.</summary>
public abstract partial class GameScreen : Control
{
    public static readonly double[] HoursPerSecond = [0, 2, 6, 18, 60, 100000];
    public IScenarioSim Sim = null!;
    /// <summary>The custom scenario this game was started from, or null.</summary>
    public Content.CustomScenario? Custom;
    public bool Paused = true; public int Speed = 2;
    public MapCanvas Map = null!;
    protected HBoxContainer Tools = null!, Stats = null!, Crest = null!; protected HFlowContainer Alerts = null!; protected PanelContainer TopLeft = null!, ClockBox = null!; protected PanelContainer Side = null!, Side2 = null!; protected PanelContainer Bottom = null!; protected HBoxContainer BottomExtra = null!;
    protected Control TimelineHost = null!;
    Label _date = null!; Button _pause = null!; readonly List<Button> _speedButtons = []; protected HBoxContainer ClockTools = null!;
    double _budget, _refresh; bool _dirty = true;
    protected Inspection? Current; readonly Stack<Inspection> _back = new(); string _tab = "state"; Inspection? _pinned;
    protected virtual double SpeedFactor => 1;
    protected virtual int SideWidth => 400;
    /// <summary>Left edge of the free part of the map, right of the open windows.</summary>
    public float LeftEdge { get; protected set; }
    /// <summary>Lower edge of the bar with numbers and tools.</summary>
    public float TopEdge { get; private set; } = 74;
    public float BottomEdge => Bottom.Visible ? 84 : 0;
    public bool TimelineShown { get => Bottom.Visible; set { Bottom.Visible = value; Arrange(); } }

    protected abstract MapCanvas CreateMap();
    protected abstract Control CreateTimeline();
    protected abstract void BuildTools();
    /// <summary>Called after simulated hours; return false to stop time (auto pause).</summary>
    protected virtual void AfterStep() { }
    protected abstract void OnRefresh();
    public abstract void SaveTo(string slot, bool auto = false);

    public override void _Ready()
    {
        Map = CreateMap(); Map.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(Map);
        PanelContainer Host() { var p = new PanelContainer { Visible = false }; p.AddThemeStyleboxOverride("panel", Skin.None); AddChild(p); return p; }
        Side = Host(); Side2 = Host();
        Bottom = new PanelContainer(); Bottom.AddThemeStyleboxOverride("panel", Skin.Strip(6)); AddChild(Bottom); Bottom.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide); Bottom.OffsetTop = -84;
        TimelineHost = CreateTimeline().Expand(true); BottomExtra = Ui.H(); Bottom.AddChild(Ui.H(TimelineHost, BottomExtra));
        // numbers and tools
        TopLeft = new PanelContainer(); TopLeft.AddThemeStyleboxOverride("panel", Skin.Strip(4)); AddChild(TopLeft); Crest = Ui.H(); Stats = Ui.H(); Stats.AddThemeConstantOverride("separation", 2); Tools = Ui.H(); Tools.AddThemeConstantOverride("separation", 2); var rows = Ui.V(Stats, Tools); rows.AddThemeConstantOverride("separation", 3); var top = Ui.H(Crest, rows); top.AddThemeConstantOverride("separation", 4); TopLeft.AddChild(top);
        Alerts = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore }; Alerts.AddThemeConstantOverride("h_separation", 3); Alerts.AddThemeConstantOverride("v_separation", 3); AddChild(Alerts);
        // clock
        ClockBox = new PanelContainer(); ClockBox.AddThemeStyleboxOverride("panel", Skin.Strip(4)); AddChild(ClockBox); _date = Ui.L("", 14, Ui.Text, false, true); _date.HorizontalAlignment = HorizontalAlignment.Center; _date.MouseFilter = MouseFilterEnum.Stop; _date.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) TogglePause(); };
        var plate = new PanelContainer { CustomMinimumSize = new(188, 28) }; plate.AddThemeStyleboxOverride("panel", Skin.Slot(4)); plate.AddChild(_date); _pause = Ui.IconButton("play", App.T("ui.pause_tip"), TogglePause, 18); _pause.CustomMinimumSize = new(30, 28);
        var bars = Ui.H(); bars.AddThemeConstantOverride("separation", 1); for (int i = 1; i <= 5; i++) { int n = i; var b = new Button { TooltipText = App.T("ui.speed_tip", n), CustomMinimumSize = new(17, 24) }; b.Pressed += () => { App.I.Audio?.Play("click"); SetSpeed(n); }; _speedButtons.Add(b); bars.AddChild(b); }
        Button Small(string icon, string tip, Action a) { var b = Ui.IconButton(icon, tip, a, 13); b.CustomMinimumSize = new(24, 24); return b; }
        Button Step(string t, string tip, int hours) { var b = Ui.B(t, () => StepHours(hours), tip); b.Metal("", 4, 1); b.AddThemeFontSizeOverride("font_size", Ui.Fs(11)); b.CustomMinimumSize = new(32, 24); return b; }
        ClockTools = Ui.H(); ClockTools.AddThemeConstantOverride("separation", 2); var r1 = Ui.H(plate.Expand(), _pause); r1.AddThemeConstantOverride("separation", 3); var r2 = Ui.H(Small("minus", App.T("ui.slower"), () => SetSpeed(Math.Max(1, Speed - 1))), bars, Small("plus", App.T("ui.faster"), () => SetSpeed(Math.Min(5, Speed + 1))), Step("+1 h", App.T("ui.step_hour_tip"), 1), Step("+1 d", App.T("ui.step_day_tip"), 24), Ui.Spacer(), ClockTools); r2.AddThemeConstantOverride("separation", 2); ClockBox.AddChild(Ui.V(r1, r2));
        TopLeft.MinimumSizeChanged += Arrange; ClockBox.MinimumSizeChanged += Arrange; Resized += Arrange;
        BuildTools(); Stats.Visible = Stats.GetChildCount() > 0; UpdateClock(); MarkDirty(); Arrange();
    }
    /// <summary>Places the frame for the current size of the window. Nothing here depends on the state of the game.</summary>
    protected virtual void Arrange()
    {
        if (ClockBox == null || !IsInsideTree()) return; var tl = TopLeft.GetCombinedMinimumSize(); var ck = ClockBox.GetCombinedMinimumSize(); TopLeft.Position = Vector2.Zero; TopLeft.Size = tl; ClockBox.Size = ck; ClockBox.Position = new(Size.X - ck.X, 0); TopEdge = Math.Max(tl.Y, ck.Y);
        float room = Size.X - tl.X - ck.X - 16; bool beside = room > 150; Alerts.Position = beside ? new(tl.X + 8, 6) : new(Size.X - 300, TopEdge + 6); Alerts.Size = new(beside ? room : 292, 34);
        float top = TopEdge + 2, h = Size.Y - top - BottomEdge, w = Math.Min(SideWidth, Size.X); LeftEdge = LeftStart; foreach (var p in new[] { Side, Side2 }) if (p.Visible) { p.Position = new(LeftEdge, top); p.CustomMinimumSize = new(w, 0); p.Size = new(w, h); LeftEdge += w; } OnArrange();
    }
    /// <summary>Own parts of a screen are placed after the frame.</summary>
    protected virtual void OnArrange() { }
    /// <summary>Lays a note of the tutorial above the timeline, in the middle of the free part of the map.</summary>
    public void Dock(Control note, float above = 10) { var m = note.GetCombinedMinimumSize(); float x = LeftEdge + 8, free = Size.X - x - 8; if (free < m.X) { x = 0; free = Size.X; } note.Size = m; note.Position = new(x + Math.Max(0, (free - m.X) / 2), Size.Y - BottomEdge - above - m.Y); }
    /// <summary>Where the windows on the left may begin; the campaign keeps its management window before them.</summary>
    protected virtual float LeftStart => 0;

    /// <summary>Milliseconds of a frame the simulation may use. A late frame takes some away, frames in time slowly give it back; so the picture stays near 60 frames per second on any computer.</summary>
    double _share = 8; bool _sideDue, _ran;
    public void MarkDirty() => _dirty = true;
    public virtual void TogglePause() { if (Sim.Finished) return; Paused = !Paused; _budget = 0; UpdateClock(); }
    public virtual void Pause() { Paused = true; UpdateClock(); }
    public virtual void SetSpeed(int s) { Speed = s; if (!Sim.Finished) Paused = false; UpdateClock(); }
    public virtual void StepHours(int n) { for (int i = 0; i < n && !Sim.Finished; i++) { Sim.Step(); AfterStep(); } MarkDirty(); UpdateClock(); }

    protected virtual void UpdateClock()
    {
        var d = Sim.Clock.Now;
        _date.Text = $"{d.Hour:00}:00,  " + (App.En ? d.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : $"{d.Day}. {App.T("month." + d.Month)} {d.Year}"); _date.TooltipText = App.T("weekday." + (int)d.DayOfWeek) + "\n" + App.T("ui.pause_tip");
        _pause.Icon = Icons.Get(Paused ? "play" : "pause", 18, Paused ? Ui.Bad : Ui.Good); Ui.Tint(_date, Paused ? new("F0A090") : Ui.Text);
        for (int i = 0; i < 5; i++) { bool on = Speed >= i + 1; _speedButtons[i].Metal(on ? Paused ? "copper" : "green" : "", 2, 2); }
    }

    /// <summary>Speed only decides how many fixed steps run per second; results never depend on it.</summary>
    bool _drew;
    protected virtual void RunTime(double dt)
    {
        _budget = Math.Min(_budget + dt * HoursPerSecond[Speed] * SpeedFactor, 4000);
        ulong t0 = Time.GetTicksUsec(); bool any = false;
        // a slow picture after new panels says nothing about the calculation, only the others may slow it down
        if (_ran && !_drew) _share = dt > 0.0175 ? Math.Max(4, _share * 0.9) : Math.Min(14, _share + 0.05);
        // a frame that also rebuilds panels leaves them the time; shared games send whole hours only
        double limit = (_sideDue ? 3 : _share) * 1000; bool parts = App.I.Net == null;
        while (_budget >= 1 && !Paused && !Sim.Finished && Time.GetTicksUsec() - t0 < limit)
        {
            if (parts) { bool done = false; while (!done && Time.GetTicksUsec() - t0 < limit) done = Sim.Advance(); if (!done) break; } else Sim.Step();
            _budget -= 1; any = true; AfterStep(); if (parts && RefreshDue(dt)) break; // panels, events and offers only ever show complete hours
        }
        _ran = _budget >= 1;
        if (Speed == 5) _budget = Math.Min(_budget, 1);
        if (any) { MarkDirty(); UpdateClock(); Map.QueueRedraw(); }
    }

    bool RefreshDue(double dt) => _dirty && _refresh + dt > (Paused ? 0.03 : 0.35) && !Input.IsMouseButtonPressed(MouseButton.Left);
    public override void _Process(double dt)
    {
        if (!Paused && (!App.I.DialogOpen || App.I.Net != null)) RunTime(dt); else { if (Sim.Complete()) { AfterStep(); MarkDirty(); UpdateClock(); } _ran = false; }
        _refresh += dt; _drew = false;
        if (RefreshDue(0) && !Sim.Partial) { _drew = true; _dirty = false; _refresh = 0; OnRefresh(); _sideDue = true; Map.QueueRedraw(); TimelineHost.QueueRedraw(); }
        else if (_sideDue && !Input.IsMouseButtonPressed(MouseButton.Left)) { _drew = true; _sideDue = false; RebuildSide(); } // one frame later, so that a refresh never fills a single frame; never in the middle of a click
    }

    // ------------------------------------------------------------- context panel
    public void Inspect(Inspection? i, bool push = true)
    {
        if (i == null) { CloseSide(); return; }
        if (push && Current != null && Current.Key != i.Key) _back.Push(Current);
        if (Current?.Key != i.Key) _tab = _tab is "causes" or "options" ? _tab : "state";
        Current = i; Side.Visible = true; Arrange(); RebuildSide();
    }
    public void CloseSide() { if (_back.Count > 0) { Current = _back.Pop(); RebuildSide(); } else { Current = null; Side.Visible = false; Arrange(); OnSideClosed(); } }
    protected virtual void OnSideClosed() { }
    public void ClearSide() { _back.Clear(); Current = null; Side.Visible = false; Arrange(); }

    protected string CurrentTab = "";
    /// <summary>Draws the panel again at once, without waiting for the next refresh.</summary>
    protected void RefreshSide() { if (IsInsideTree()) RebuildSide(); }
    void RebuildSide()
    {
        if (Current != null) BuildSide(Side, Current, false);
        if (_pinned != null) BuildSide(Side2, _pinned, true);
    }
    readonly Dictionary<PanelContainer, double> _scrollPos = [];
    void BuildSide(PanelContainer host, Inspection ins, bool pinned)
    {
        double scroll = host.GetMeta("scroll", 0.0).AsDouble();
        if (host.FindChild("body", true, false) is ScrollContainer old) scroll = old.ScrollVertical;
        if (host.GetMeta("key", "").AsString() != ins.Key + _tab) scroll = 0;
        Ui.Clear(host); host.SetMeta("key", ins.Key + _tab);
        var tabs = new (string key, Func<Control>? f)[] { ("state", ins.State), ("causes", ins.Causes), ("options", ins.Options), ("history", ins.History), ("related", ins.Related) }.Where(t => t.f != null).ToList();
        int tab = Math.Max(0, tabs.FindIndex(t => t.key == _tab)); if (!pinned) CurrentTab = tabs[tab].key;
        var bar = Ui.H(); bar.AddThemeConstantOverride("separation", 2);
        for (int i = 0; i < tabs.Count; i++)
        {
            int n = i; var b = Ui.B(App.T("tab." + tabs[i].key), () => { _tab = tabs[n].key; RebuildSide(); }); b.AddThemeFontSizeOverride("font_size", Ui.Fs(12)); b.Metal(i == tab ? "copper" : "", 7, 3); bar.AddChild(b);
        }
        var win = new Win(ins.Title, () => { if (pinned) { _pinned = null; Side2.Visible = false; Arrange(); } else CloseSide(); }); win.Lead(ins.Picture != null ? Ui.Img(ins.Picture, 36) : Ui.Icon(ins.Icon, 22));
        if (!pinned) win.Tool(Ui.IconButton("pin", App.T("ui.pin_panel"), () => { _pinned = _pinned?.Key == ins.Key ? null : ins; Side2.Visible = _pinned != null; Arrange(); RebuildSide(); }, 14));
        var body = Ui.Scroll(tabs[tab].f!()); body.Name = "body"; if (tabs.Count > 1) win.Body.AddChild(bar); else bar.QueueFree(); win.Body.AddChild(body); host.AddChild(win); body.Owner = null;
        if (scroll > 0) Callable.From(() => { if (IsInstanceValid(body)) body.ScrollVertical = (int)scroll; }).CallDeferred();
    }

    // ------------------------------------------------------------- shortcuts
    public override void _Input(InputEvent e)
    {
        // before the focused control, so that space never presses the last clicked button
        if (e is not InputEventKey { Pressed: true } k || App.I.Typing || App.I.DialogOpen) return;
        var s = App.I.Settings; bool done = true;
        if (k.Keycode == Key.Escape) { if (OnEscape()) { } else if (Current != null) CloseSide(); else GameMenu(); }
        else if (k.Echo) return;
        else if (k.Keycode == s.KeyFor("pause")) TogglePause();
        else if (k.Keycode == s.KeyFor("step_hour")) StepHours(1);
        else if (k.Keycode == s.KeyFor("step_day")) StepHours(24);
        else if (k.Keycode == s.KeyFor("quick_save")) { SaveTo("quick"); App.I.Toast(App.T("ui.saved")); }
        else if (k.Keycode == s.KeyFor("quick_load")) SaveDialogs.Load("quick");
        else if (k.Keycode == s.KeyFor("encyclopedia")) Encyclopedia.Open();
        else
        {
            done = false;
            for (int i = 1; i <= 5; i++) if (k.Keycode == s.KeyFor("speed" + i) && !k.CtrlPressed && !k.MetaPressed) { SetSpeed(i); done = true; }
            if (!done) done = OnKey(k);
        }
        if (done) (GetViewport() ?? App.I.GetViewport()).SetInputAsHandled();
    }
    /// <summary>Closes the topmost own window; the game menu opens only when nothing is open.</summary>
    protected virtual bool OnEscape() => false;
    protected virtual bool OnKey(InputEventKey k) => false;

    public void GameMenu()
    {
        Pause();
        Control d = null!;
        void Go(Action a) { App.I.CloseTopDialog(); a(); }
        d = App.I.Dialog(App.T("menu.game"), Ui.V(
            Ui.B(App.T("menu.resume"), () => Go(() => { }), "", "play", true), Ui.B(App.T("menu.save"), () => Go(() => SaveDialogs.SaveAs(this)), "", "save"), Ui.B(App.T("menu.load"), () => Go(SaveDialogs.OpenList), "", "depot"),
            Ui.B(App.T("menu.settings"), () => Go(SettingsScreen.Open), "", "gear"), Ui.B(App.T("menu.encyclopedia"), () => Go(Encyclopedia.Open), "", "book"), Ui.B(App.T("menu.to_main"), () => Go(Leave), "", "exile")), new(360, 0));
    }
    protected virtual void Leave() => App.I.Show(new MainMenu());

    /// <summary>Square sign of a notice. The text is in the explanation, a click leads to the place, the right button puts it away.</summary>
    protected Control AlertCard(int level, string text, Action? go, string icon = "", Action? dismiss = null)
    {
        var b = new Button { TooltipText = App.T("alert." + level) + "\n" + text + (dismiss != null ? "\n" + App.T("nt.dismiss") : ""), CustomMinimumSize = new(36, 34), IconAlignment = HorizontalAlignment.Center, Icon = Icons.Get(icon != "" ? icon : level switch { 0 or 1 => "info", 2 => "warn", 3 => "warn", _ => "mail" }, 22, level >= 3 ? new("FFD9C8") : level == 2 ? Ui.Gold : null) }; b.Metal(level >= 3 ? "red" : level == 2 ? "copper" : "", 3, 3);
        b.Pressed += () => { App.I.Audio?.Play("click"); go?.Invoke(); }; if (dismiss != null) b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) dismiss(); }; return b;
    }
}
