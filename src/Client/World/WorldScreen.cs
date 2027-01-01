using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>The campaign table: atlas in the middle, state overview on top, books on the left, context panel on the right, timeline below.</summary>
public partial class WorldScreen : GameScreen
{
    public WorldSim W = null!; public int Me; public Country C => W.S.Countries[Me];
    public WorldMap M => (WorldMap)Map;
    /// <summary>Where orders go: straight to the simulation, or to the host of a shared game.</summary>
    public Func<Command, CommandResult> Sink = null!; public bool Observer;
    readonly List<MapMode> _modes = MapMode.All(); 
    readonly Dictionary<string, Button> _modeButtons = []; long _logSeen, _dayPainted = -1, _versionPainted = -1, _autosaved; readonly HashSet<int> _shown = []; readonly Dictionary<int, HashSet<int>> _groups = []; long _seq;
    protected override int SideWidth => 400;

    public WorldScreen(WorldSim sim, int me) { W = sim; Sim = sim; Me = me; Tx.W = sim; Sink = App.I.Net is { } net ? c => net.Send(c, W) : c => { if (W.Complete()) AfterStep(); return W.Submit(c); }; _seq = sim.S.LastSequence.GetValueOrDefault("host"); _logSeen = sim.Hour; _autosaved = sim.Day; }
    public WorldScreen() { }

    protected override MapCanvas CreateMap()
    {
        var sea = new ColorRect { Color = Ui.Water, MouseFilter = MouseFilterEnum.Ignore }; sea.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(sea);
        var m = new WorldMap { W = W, Me = Me, Mode = _modes[0], ChosenWings = Wings };
        m.Clicked = (p, shift) => ClickMap(m.PickAt(p), shift);
        m.DoubleClicked = p => { if (m.PickAt(p) is { Kind: "unit" } u && W.DivById[u.Id].Country == Me) { foreach (var d in W.S.Divisions) if (d.Country == Me && d.Army >= 0 && d.Army == W.DivById[u.Id].Army && d.Mode != DivMode.Training) m.Units.Add(d.Id); Reselect(); } };
        m.RightClicked = RightClick; m.RightDragged = Pen;
        m.BoxSelected = (r, shift) => { if (!shift) m.Units.Clear(); foreach (int id in m.UnitsIn(r)) m.Units.Add(id); if (m.Units.Count > 0) { Wings.Clear(); Ships.Clear(); Reselect(); } };
        m.Hint = HintText; return m;
    }
    void ClickMap(Pick p, bool shift)
    {
        if (_pickTarget != null && (SectorOf(p), p.Kind == "sea" ? p.Id : -1) is var (ps, pz) && (ps >= 0 || pz >= 0)) { _pickTarget(ps, pz); return; }
        if (BookOpen && SectorOf(p) is var bs and >= 0 && BookClick(bs)) return;
        if (ToolClick(p)) return;
        if (p.Kind == "unit" && W.DivById.TryGetValue(p.Id, out var d))
        {
            var ids = M.GroupAt(p.Id); if (d.Country == Me) { if (!shift) M.Units.Clear(); if (shift && ids.All(M.Units.Contains)) foreach (int i in ids) M.Units.Remove(i); else foreach (int i in ids) M.Units.Add(i); Select(M.Units.Count == 0 ? Pick.None : M.Units.Count == 1 ? new("unit", M.Units.First()) : new("units", M.Units.Min())); return; }
            Select(ids.Count == 1 ? p : new("stack", p.Id)); return;
        }
        if (p.Kind == "wing" && W.WingById.TryGetValue(p.Id, out var w) && w.Country == Me) { SelectBase(w.Base); return; } if (p.Kind == "force" && W.ForceById.TryGetValue(p.Id, out var f) && f.Country == Me) { SelectForce(f); return; } if (p.Kind == "plan") return;
        if (!shift) { M.Units.Clear(); Wings.Clear(); Ships.Clear(); } if (M.Mode.Air && p.Kind == "sector" && W.S.Regions[W.Map.SectorRegion[p.Id]] is { } at && at.Admin == Me && at.B[(int)Bld.Airfield] > 0) { SelectBase(at.Id); return; } if (M.Mode.Air && p.Kind == "sector") p = new("region", W.Map.SectorRegion[p.Id]); Select(p);
    }
    string _lastPick = "";
    public void Select(Pick p)
    {
        if (p.Kind != "" && BookOpen && Size.X < _bookWidth + SideWidth + 860) CloseBook(); if (p.Kind is "unit" or "units" or "army") { Wings.Clear(); Ships.Clear(); } if (p.Kind is "army" or "units" or "fleet" or "airbase") ClearSide(); M.Sel = p; App.I.Audio?.Play("select"); bool Troops(string k) => k is "unit" or "units" or "army" or "wing" or "airbase" or "force" or "fleet" or "plan"; if (Troops(p.Kind) || Troops(_lastPick)) _forcesShown = _generalsShown = _opsShown = "?"; _lastPick = p.Kind; SyncArmy(); MarkDirty(); if (p.Kind == "") ClearSide(); else if (InspectionOf(p) is { } i) Inspect(i); M.QueueRedraw(); if (M.Mode.Id == "relations") M.Repaint();
    }
    protected override void OnSideClosed() { M.Sel = Pick.None; M.Units.Clear(); Wings.Clear(); Ships.Clear(); M.Army = -1; StopTools(); _generalsShown = _forcesShown = "?"; Guard(); BuildOps(); BuildGenerals(); M.QueueRedraw(); }

    // ------------------------------------------------------------- orders
    public CommandResult Do(string type, params (string, object)[] args) => Do(new Command(type, args.Select(a => (a.Item1, a.Item2 switch { int[] v => string.Join(",", v), IEnumerable<int> v => string.Join(",", v), bool b => b ? "1" : "0", var o => o.ToString() ?? "" })).ToArray()));
    public CommandResult Do(Command c)
    {
        if (Observer) { App.I.Toast(App.T("err.observer"), true); return CommandResult.Fail("err.observer"); }
        c.Country = C.Tag; c.Player = App.I.Net?.PlayerId ?? "host"; c.Sequence = ++_seq; var r = Sink(c);
        if (!r.Ok) App.I.Toast(Tx.T(r.Reason), true); else { if (r.Reason.Key is not ("ok" or "army.created" or "design.created" or "plan.added" or "re.added" or "army.hired" or "army.joined")) App.I.Toast(Tx.T(r.Reason)); App.I.Audio?.Play(c.Type is "build" or "repair" ? "build" : c.Type is "offer" or "act" or "declare_war" ? "diplomacy" : "order"); }
        MarkDirty(); BookDirty = true; _dayPainted = -1; return r;
    }
    void OrderMenu(Pick p, Vector2 at)
    {
        var pm = new PopupMenu(); AddChild(pm); var acts = new List<Action>(); void Add(string icon, string text, Action a, bool on = true) { pm.AddIconItem(Icons.Get(icon, 18), text, acts.Count); pm.SetItemDisabled(acts.Count, !on); acts.Add(a); }
        int sector = p.Kind switch { "sector" => p.Id, "unit" => W.DivById[p.Id].Sector, "contact" => C.Contacts.Find(x => x.Div == p.Id)?.Sector ?? -1, "battle" => W.S.Battles.Find(b => b.Id == p.Id)?.Sector ?? -1, _ => -1 }; int region = sector >= 0 ? W.Map.SectorRegion[sector] : -1; var u = M.Units.Where(W.DivById.ContainsKey).ToArray(); int sea = p.Kind == "sea" ? p.Id : -1;
        if (sector >= 0 && u.Length > 0)
        {
            bool foe = W.AtWar(Me, W.S.Control[sector]); Add(foe ? "sword" : "flag", App.T(foe ? "cmd.attack" : "cmd.move", Tx.Sector(sector), Eta(u, sector)), () => Do("move", ("units", u), ("sector", sector), ("attack", foe)));
            if (!foe) Add("train", App.T("cmd.rail", Tx.Sector(sector)), () => Do("move", ("units", u), ("sector", sector), ("rail", true), ("fallback", true)));
            if (W.Map.Coastal(sector)) { if (W.Map.Regions[region].PortSector == sector && !foe) Add("ship", App.T("cmd.sail", Tx.Region(region)), () => Do("embark", ("units", u), ("region", region))); if (foe) Add("anchor", App.T("cmd.land", Tx.Sector(sector)), () => Do("embark", ("units", u), ("sector", sector))); }
            Add("shield", App.T("cmd.stop"), () => Do("stop", ("units", u))); Add("target", App.T("cmd.plan_op"), () => PlanOperation(u, sector));
        }
        if (M.Sel.Kind == "force" && W.ForceById.TryGetValue(M.Sel.Id, out var f) && f.Country == Me)
        {
            if (sea >= 0) foreach (var m in new[] { NavalMission.Patrol, NavalMission.Escort, NavalMission.Blockade, NavalMission.Raid, NavalMission.SupportLanding, NavalMission.Recon }) Add("ship", App.T("navm." + m) + " – " + Tx.Sea(sea), () => Do("force_mission", ("id", f.Id), ("mission", (int)m), ("zone", sea)));
            Add("anchor", App.T("navm.Port"), () => Do("force_mission", ("id", f.Id), ("mission", (int)NavalMission.Port)));
        }
        if (M.Sel.Kind == "wing" && W.WingById.TryGetValue(M.Sel.Id, out var w) && w.Country == Me)
        {
            foreach (AirMission m in Enum.GetValues<AirMission>()) { if (m is AirMission.Rest or AirMission.Training or AirMission.Transfer) continue; int t = sea >= 0 ? sea : region; if (t < 0) break; if (W.Air.CanAssign(w, m, t, sea >= 0) == "") Add("plane", App.T("airm." + m) + " – " + (sea >= 0 ? Tx.Sea(sea) : Tx.Region(region)), () => Do("wing_mission", ("units", new[] { w.Id }), ("mission", (int)m), ("target", t), ("sea", sea >= 0))); }
            if (region >= 0 && W.S.Regions[region].B[(int)Bld.Airfield] > 0) Add("plane", App.T("cmd.rebase", Tx.Region(region)), () => Do("wing_transfer", ("units", new[] { w.Id }), ("region", region)));
        }
        if (region >= 0) { int adm = W.S.Regions[region].Admin; Add("info", App.T("cmd.region", Tx.Region(region)), () => Select(new("region", region))); if (adm >= 0) Add("gov", Tx.Name(adm), () => Select(new("country", adm))); if (adm == Me) Add("hammer", App.T("cmd.build_here"), () => { Focus = region; OpenBook("build"); }); }
        if (sea >= 0) Add("info", Tx.Sea(sea), () => Select(p));
        if (acts.Count == 0) { pm.QueueFree(); return; }
        pm.IdPressed += id => acts[(int)id](); pm.PopupHide += () => pm.QueueFree(); pm.Position = (Vector2I)((at + Map.GlobalPosition) * GetWindow().ContentScaleFactor) + GetWindow().Position; pm.Popup();
    }
    string Eta(int[] units, int sector) { var d = W.DivById[units[0]]; var path = W.Land.FindPath(d.Country, d.Sector, sector, W.AtWar(Me, W.S.Control[sector])); return path.Length == 0 ? "?" : App.T("ui.hours", W.Land.HoursTo(d, path)); }

    // ------------------------------------------------------------- frame
    protected override Control CreateTimeline() => new WorldTimeline { Host = this };
    public override void _Ready()
    {
        base._Ready();
        BuildFrame(); BuildBook(); BuildLegend();
        BottomExtra.AddChild(Ui.IconButton("clock", App.T("world.today"), () => { ((WorldTimeline)TimelineHost).Shift = 0; TimelineHost.QueueRedraw(); }, 18));
        GoHome(); M.Zoom = M.TargetZoom = StartZoom(); M.Clamp(); Callable.From(AfterOpen).CallDeferred();
    }
    float StartZoom() { var regs = W.RegionsOf[Me]; if (regs.Count == 0) return 14; float x0 = regs.Min(r => W.Map.Regions[r].X), x1 = regs.Max(r => W.Map.Regions[r].X); return Mathf.Clamp(900 / Math.Max(12, x1 - x0), 7, 26); }
    public void GoHome() { if (C.Capital >= 0) M.FlyTo(M.RegionPos(C.Exile ? C.HomeCapital : C.Capital)); }
    public void SetMode(string id) { M.SetMode(_modes.First(m => m.Id == id)); BuildLegend(); App.I.Audio?.Play("click"); }
    void BuildLegend()
    {
        Ui.Clear(_legendBody); var body = Ui.V(); body.AddThemeConstantOverride("separation", 2); foreach (var (c, t) in M.Mode.Legend(M)) body.AddChild(Ui.H(new ColorRect { Color = c, CustomMinimumSize = new(16, 11), SizeFlagsVertical = SizeFlags.ShrinkCenter }, Ui.L(t, 12))); var head = Ui.L(App.T("mode." + M.Mode.Id), 13, Ui.Gold, false, true); _legendBody.AddChild(head); _legendBody.AddChild(body); if (M.Mode.Extra(M, () => M.Repaint()) is { } x) _legendBody.AddChild(x);
        foreach (var (k, b) in _modeButtons) b.Metal(k == M.Mode.Id ? "copper" : "", 2, 2); Callable.From(Arrange).CallDeferred();
    }
    string HintText(int l)
    {
        if (l < W.Map.SectorCount) { int r = W.Map.SectorRegion[l]; return Tx.Sector(l) + " · " + Tx.Region(r) + "\n" + M.Mode.Tip(M, l); }
        int z = l - W.Map.SectorCount; var s = W.S.Seas[z]; return Tx.Sea(z) + "\n" + (s.Control < 0 ? App.T("lg.sea_none") : App.T("lg.sea_control", Tx.Name(s.Control), Tx.Pm(s.ControlShare))) + "\n" + App.T("lg.storm", Tx.Pm(s.Storm));
    }
    public override void _Process(double dt)
    {
        SyncNet(); Surroundings(dt); base._Process(dt); TickBook(dt); Ambience();
    }
    void Ambience()
    {
        if (App.I.Audio is not { } a) return; float near = Mathf.Clamp((M.Zoom - 10) / 40, 0, 1); int s = M.Mesh.At(M.Center); bool sea = s >= W.Map.SectorCount; var r = !sea && s >= 0 ? W.S.Regions[W.Map.SectorRegion[s]] : null;
        a.Ambience("sea", sea ? 0.25f + near * 0.5f : 0); a.Ambience("wind", 0.12f + (1 - near) * 0.12f); a.Ambience("rain", r != null && r.Weather is Weather.Rain or Weather.HeavyRain or Weather.Thunder or Weather.Flood ? near * 0.7f : 0); a.Ambience("rail", r != null && r.B[(int)Bld.Railway] >= 4 ? near * 0.3f : 0); a.Ambience("harbour", r != null && r.B[(int)Bld.Port] >= 3 ? near * 0.3f : 0);
        float battle = 0, planes = 0; if (near > 0.05f) { foreach (var b in W.S.Battles) if ((M.SectorPos(b.Sector) - M.Center).Length() * M.Zoom < 500) { battle = near * 0.7f; break; } if (r != null && r.AirCover > 120) planes = near * 0.35f; } a.Ambience("battle", battle); a.Ambience("planes", planes);
    }

    // ------------------------------------------------------------- time
    /// <summary>The finished game that is being played again, or null.</summary>
    public WorldState? Recorded; bool _ended;
    void ReplayEnd()
    {
        if (Recorded == null || _ended || W.Hour < Recorded.Clock.Hour) return; _ended = true; Paused = true; W.FinishTape(); UpdateClock(); bool same = Replay.Fingerprint(W.S) == Replay.Fingerprint(Recorded);
        App.I.Dialog(App.T("replay.title"), Ui.L(App.T(same ? "replay.same" : "replay.differs"), 15, same ? null : Ui.Bad, true), new(460, 0), (App.T("ui.close"), null, true));
    }
    public override void StepHours(int n) { if (App.I.Net is { IsHost: false } || _ended) return; for (int i = 0; i < n; i++) { W.Step(); AfterStep(); if (Paused && n > 1 && Decision()) break; } MarkDirty(); UpdateClock(); }
    protected override void RunTime(double dt) { if (App.I.Net is { IsHost: false }) return; base.RunTime(dt); }
    // In a shared game the host's lobby holds the pause and the speed; the buttons only ask for a change.
    public override void TogglePause() { if (App.I.Net is { } n) n.Pause(!Paused); else if (!_ended) base.TogglePause(); }
    public override void Pause() { if (App.I.Net == null) base.Pause(); }
    public override void SetSpeed(int s) { if (App.I.Net is { } n) { n.Speed(s); if (Paused) n.Pause(false); } else if (!_ended) base.SetSpeed(s); }
    int _chatSeen = -1; string _netShown = ""; Label? _netLine;
    void SyncNet()
    {
        if (App.I.Net is GuestGame { Client.Link: Session.Net.LinkState.Refused } lost) { var why = Tx.T(lost.Client.Refusal ?? new("net.lost")); App.I.Show(new MainMenu()); App.I.Dialog(App.T("menu.multiplayer"), Ui.L(why, 15, null, true), new(460, 0), (App.T("ui.close"), null, true)); return; }
        if (App.I.Net is not { Lobby: { } l } n) return; if (Paused != l.Paused || Speed != l.Speed) { Paused = l.Paused; Speed = l.Speed; UpdateClock(); } if (_chatSeen < 0 || _chatSeen > l.Chat.Count) _chatSeen = l.Chat.Count;
        for (; _chatSeen < l.Chat.Count; _chatSeen++) { var c = l.Chat[_chatSeen]; App.I.Toast(c.Notice != null ? Tx.T(c.Notice) : c.Name + ": " + c.Text); App.I.Audio?.Play("click"); }
        string line = string.Join("  ·  ", l.Seats.Select(s => (s.Connected ? "● " : "○ ") + s.Name + (s.Country != "" ? " (" + Tx.Name(s.Country) + ")" : ""))) + (l.Paused ? "  ·  " + App.T("net.paused_by", l.Of(l.PausedBy)?.Name ?? "") : "") + (n.Status != "" ? "  ·  " + n.Status : ""); if (line == _netShown) return; _netShown = line;
        if (_netLine == null) { _netLine = Ui.L("", 12, Ui.Text); var card = Ui.Card(_netLine, new Color(Ui.Plate, 0.94f), 5); AddChild(card); card.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop); card.GrowHorizontal = GrowDirection.Both; card.OffsetTop = 78; card.MouseDefaultCursorShape = CursorShape.PointingHand; card.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) LobbyScreen.Players(); }; } _netLine.Text = line;
    }
    /// <summary>A new view from the host replaces the state under the open screen.</summary>
    public void Receive(WorldState s)
    {
        W.S = s; W.Rebuild(); M.Units.RemoveWhere(id => !W.DivById.ContainsKey(id)); Wings.RemoveWhere(id => !W.WingById.ContainsKey(id)); Ships.RemoveWhere(id => !W.ForceById.ContainsKey(id)); if (M.Sel.Kind == "unit" && !W.DivById.ContainsKey(M.Sel.Id)) ClearSide(); AfterStep(); MarkDirty(); UpdateClock(); M.QueueRedraw();
    }
    double _listen;
    /// <summary>Quiet sounds of the place in the middle of the view: weather, sea, railway, harbour, planes and fighting. The closer the view, the louder.</summary>
    void Surroundings(double dt)
    {
        if (App.I.Audio is not { } a || (_listen -= dt) > 0) return; _listen = 0.6; a.SetMood(W.AnyWar(Me) ? "war" : "game"); float near = Mathf.Clamp((M.Zoom - 9) / 30, 0, 1); var p = M.PickAt(M.Size / 2); int s = SectorOf(p); float sea = 0, wind = 0.1f, rain = 0, rail = 0, port = 0, planes = 0, fight = 0;
        if (p.Kind == "sea") { sea = 0.7f; wind = W.S.Seas[p.Id].Storm / 1000f; }
        else if (s >= 0)
        {
            int r = W.Map.SectorRegion[s]; var x = W.S.Regions[r]; rain = x.Weather is Weather.Rain or Weather.HeavyRain or Weather.Thunder or Weather.Flood ? 0.7f : 0; wind = x.Weather is Weather.SeaStorm or Weather.HeavyRain or Weather.Thunder or Weather.Snow ? 0.8f : 0.15f; rail = x.B[(int)Bld.Railway] > 0 ? 0.35f : 0; port = x.B[(int)Bld.Port] > 0 ? 0.4f : 0; planes = W.S.Wings.Any(w => w.Base == r && w.Country == Me) ? 0.35f : 0;
            var at = M.RegionPos(r); if (W.S.Battles.Any(b => M.RegionPos(W.Map.SectorRegion[b.Sector]).DistanceSquaredTo(at) < 30)) fight = 0.9f;
        }
        foreach (var (n, v) in new[] { ("sea", sea), ("wind", wind), ("rain", rain), ("rail", rail), ("harbour", port), ("planes", planes), ("battle", fight) }) a.Ambience(n, v * near);
    }
    bool Decision() => W.S.Events.Any(e => e.Country == Me && !_shown.Contains(e.Id));
    protected override void AfterStep()
    {
        if (Diagnostics.StopOnFault && W.Hour % 24 == 0 && !Diagnostics.Verify(W, out string fault)) { Pause(); App.I.Toast(App.T("diag.stopped", fault), true); }
        var pause = App.I.Settings.AutoPause; for (int i = W.S.Log.Count - 1; i >= 0; i--)
        {
            var l = W.S.Log[i]; if (l.Hour < _logSeen) break; if (l.Country != Me && l.Other != Me) { if (l.Level >= 4 && l.Hour >= _logSeen) App.I.Audio?.Play("alert"); continue; }
            if (l.Level >= 3) App.I.Audio?.Play(l.Kind is "diplomacy" ? "diplomacy" : l.Level >= 4 ? "critical" : "alert"); bool stop = l.Level >= 4 && pause.Contains("critical") || l.Kind == "war" && l.Level >= 3 && pause.Contains("war") || l.Kind == "battle" && pause.Contains("battle_end") || l.Kind == "research" && pause.Contains("research") || l.Kind == "build" && pause.Contains("build") || l.Kind == "offer" && pause.Contains("offer");
            if (l.Kind == "research") App.I.Audio?.Play("research"); if (l.Kind == "build") App.I.Audio?.Play("build"); if (stop && App.I.Net == null) Pause();
        }
        ReplayEnd(); _logSeen = W.Hour; if (pause.Contains("decision") && App.I.Net == null && Decision()) Pause();
        if (Recorded == null && App.I.Net is not { IsHost: false } && App.I.Settings.AutosaveDays > 0 && W.Day - _autosaved >= App.I.Settings.AutosaveDays) { _autosaved = W.Day; SaveTo("", true); }
        App.I.Net?.AfterHour(W);
    }
    public override void SaveTo(string slot, bool auto = false)
    {
        if (W.Complete()) AfterStep(); if (Recorded != null) { App.I.Toast(App.T("replay.no_save"), true); return; }
        var h = new SaveHeader { GameVersion = App.Version, Kind = "world", Scenario = W.S.Settings.Scenario, Title = slot, Country = C.Tag, GameDate = W.Now.ToString("yyyy-MM-dd HH:00"), ContentHash = W.Content.Fingerprint, Mods = App.I.Settings.ActiveMods, Seats = App.I.Net is HostGame hg ? hg.Host.SaveSeats() : "" }; if (App.I.Net is { IsHost: false }) { App.I.Toast(App.T("net.host_saves"), true); return; }
        try { if (auto) App.I.Saves.AutoSaveBeside(h, W.S, why => Callable.From(() => App.I.Toast(App.T("save.failed", why), true)).CallDeferred()); else App.I.Saves.Save(slot, h, W.S); } catch (Exception e) when (e is SaveProblem or System.IO.IOException) { App.I.Toast(App.T("save.failed", e.Message), true); }
    }

    // ------------------------------------------------------------- refresh
    protected override void OnRefresh()
    {
        if (_dayPainted != W.Hour / 6 || _versionPainted != W.MapVersion) { _dayPainted = W.Hour / 6; _versionPainted = W.MapVersion; M.Repaint(); }
        BuildTop(); BuildAlerts(); BookDirty = true; ShowDecisions();
    }
    public string IndTip(Ind i) { var x = C.Ind[(int)i]; var (t, parts) = W.Politics.Expected(C, i); var s = $"{App.T("ind." + i)}: {Tx.Pm(x.Value)}\n{App.T("tip.target", Tx.Pm(t))}\n" + string.Join("\n", parts.Take(12).Select(p => "  " + Tx.T(p))); var last = x.Log.TakeLast(5).Reverse().ToList(); if (last.Count > 0) s += "\n" + App.T("tip.recent") + "\n" + string.Join("\n", last.Select(l => $"  {(l.Delta > 0 ? "+" : "")}{l.Delta / 10.0:0.#}  {Tx.T(l.Cause)} ({Tx.Date(l.Hour)})")); return s; }
    /// <summary>Last full month: 0 made, 1 used, 2 imported, 3 exported, 4 lost.</summary>
    public long FlowOf(Good g, int kind) => C.Flow[kind * WorldRules.G + (int)g];
    public string GoodTip(Good g) { long st = W.National(Me, g), need = C.Need[(int)g]; return $"{Tx.Good(g)}\n{App.T("tip.stock", Tx.Milli(st))}\n{App.T("tip.need", Tx.Milli(need))}\n{App.T("tip.cover", need > 0 ? Tx.N(st / need) : "∞")}\n" + App.T("tip.flow", Tx.Milli(FlowOf(g, 0)), Tx.Milli(FlowOf(g, 2)), Tx.Milli(FlowOf(g, 3))); }

    // ------------------------------------------------------------- notices
    sealed record Notice(int Level, string Text, Action Go, string Key);
    List<Notice> _notices = []; int _alertAt; readonly HashSet<string> _dismissed = [];
    void BuildAlerts()
    {
        var l = new List<Notice>(); void N(int lv, string key, string text, Action go) => l.Add(new(lv, text, go, key));
        foreach (var e in W.S.Events) if (e.Country == Me) N(4, "ev" + e.Id, App.T("nt.event", EventTitle(e)), () => ShowEvent(e));
        foreach (var o in W.S.Offers) if (o.To == Me && o.State == OfferState.Open) N(4, "of" + o.Id, App.T("nt.offer", Tx.Name(o.From), App.T("offer." + o.Kind)), () => ShowOffer(o));
        int prom = W.S.Promises.Count(p => p.Country == Me && p.State == PromiseState.Proposed); if (prom > 0) N(1, "prom" + W.Now.Month / 3, App.T("nt.promises", prom), () => OpenBook("goals", "promises"));
        foreach (var p in W.S.Promises) if (p.Country == Me && p.State == PromiseState.Agreed && p.Deadline - W.Hour < 24 * 14 && p.Done < p.Amount && p.Kind is "deliver" or "build" && p.State == PromiseState.Agreed && p.Country == Me) N(2, "pd" + p.Id, App.T("nt.promise_due", PromiseText(p), Tx.Days(p.Deadline - W.Hour)), () => OpenBook("goals", "promises"));
        foreach (var w in W.S.Wars) if (w.End < 0 && (w.A.Members.Contains((short)Me) || w.D.Members.Contains((short)Me))) N(3, "war" + w.Id, Tx.Stored(w.Name), () => Select(new("war", w.Id)));
        if (C.CrisisDays > 0) N(3, "crisis", App.T("nt.crisis"), () => OpenBook("gov", "politics"));
        if (C.Research.Count < W.Research.Slots(C) && (C.Delegation & 8) == 0) N(1, "research", App.T("nt.research"), () => OpenBook("research"));
        var sh = W.Logistics.Shortages.GetValueOrDefault(Me); if (sh != null) foreach (var g in sh.Where(x => x.Good <= Good.Munitions && x.Good is not (Good.Trains or Good.Uniforms)).GroupBy(x => x.Good).OrderByDescending(x => x.Sum(y => y.Missing)).Take(3)) { var worst = g.MaxBy(x => x.Missing)!; if (g.Sum(x => x.Missing) < 500) continue; N(g.Key is Good.Food or Good.Munitions ? 3 : 2, "sh" + g.Key, App.T("nt.shortage", Tx.Good(g.Key), g.Select(x => x.Region).Distinct().Count(), Tx.Region(worst.Region), worst.Why == "" ? "" : App.T(worst.Why)), () => { M.FlyTo(M.RegionPos(worst.Region), Math.Max(M.Zoom, 20)); Select(new("region", worst.Region)); }); }
        int blocked = W.S.Lines.Count(x => x.Country == Me && x.Blocked != ""); if (blocked > 2) N(2, "lines", App.T("nt.lines", blocked), () => OpenBook("production"));
        int hungry = W.S.Divisions.Count(d => d.Country == Me && d.Supply < 500 && d.Mode != DivMode.Training); if (hungry > 0) N(3, "supply", App.T("nt.unsupplied", hungry), () => { SetMode("supply"); var d = W.S.Divisions.Where(x => x.Country == Me && x.Supply < 500 && x.Sector >= 0).MinBy(x => x.Supply); if (d != null) { M.FlyTo(M.SectorPos(d.Sector), 30); Select(new("unit", d.Id)); } });
        foreach (var b in W.S.Battles) if (b.Defender == Me || b.Attacker == Me) { N(2, "b" + b.Id, App.T("nt.battle", Tx.Sector(b.Sector)), () => { M.FlyTo(M.SectorPos(b.Sector), 34); Select(new("battle", b.Id)); }); if (l.Count > 14) break; }
        foreach (var x in W.S.Log.AsEnumerable().Reverse().TakeWhile(x => W.Hour - x.Hour < 72).Where(x => (x.Country == Me || x.Other == Me || x.Level >= 4) && x.Level >= 2 && x.Kind is not ("battle" or "command")).Take(6)) N(Math.Min(3, x.Level), "log" + x.Hour + x.Text.Key + x.Place, Tx.T(x.Text) + (x.Count > 1 ? $" (×{x.Count})" : ""), () => GoLog(x));
        int min = App.I.Settings.MinAlertLevel; _notices = l.Where(x => x.Level >= min && !_dismissed.Contains(x.Key)).OrderByDescending(x => x.Level).ToList(); 
        int room = Math.Max(3, (int)(Alerts.Size.X / 39) * 2), more = _notices.Count - room; string sig = room + string.Join("|", _notices.Take(room).Select(n => n.Key + n.Level + n.Text)); if (sig == _alertsShown) return; _alertsShown = sig; Ui.Clear(Alerts);
        foreach (var n in _notices.Take(more > 0 ? room - 1 : room)) Alerts.AddChild(AlertCard(n.Level, n.Text, n.Go, SignOf(n.Key), n.Level >= 4 ? null : () => { _dismissed.Add(n.Key); MarkDirty(); }));
        if (more > 0) { var b = Ui.B("+" + (more + 1), () => OpenBook("eco", "history"), App.T("nt.more", more + 1) + "\n" + string.Join("\n", _notices.Skip(room - 1).Take(12).Select(n => "• " + n.Text))); b.Metal("", 3, 3); b.CustomMinimumSize = new(36, 34); Alerts.AddChild(b); }
    }
    static string SignOf(string key) => key switch { "crisis" => "crowd", "research" => "flask", "lines" => "factory", "supply" => "truck", _ when key.StartsWith("war") => "sword", _ when key.StartsWith("ev") => "mail", _ when key.StartsWith("of") => "diplo", _ when key.StartsWith("prom") || key.StartsWith("pd") => "promise", _ when key.StartsWith("sh") => "depot", _ when key.StartsWith("b") => "target", _ => "" };
    void NextAlert() { if (_notices.Count == 0) { App.I.Toast(App.T("nt.none")); return; } _notices[_alertAt++ % _notices.Count].Go(); }
    public void GoLog(LogEntry x)
    {
        if (x.Kind is "war" && x.Ref >= 0) { Select(new("war", x.Ref)); return; } if (x.Kind is "battle" && W.S.Reports.Concat(W.S.Battles).Any(b => b.Id == x.Ref)) { Select(new("battle", x.Ref)); }
        if (x.Place >= 0) { var a = x.Text.Args.FirstOrDefault(s => s.StartsWith('#')) ?? "#r"; if (a[1] == 'z' && x.Place < W.Map.Seas.Length) M.FlyTo(M.SeaPos(x.Place), Math.Max(M.Zoom, 12)); else if (a[1] == 's' && x.Place < W.Map.SectorCount) { M.FlyTo(M.SectorPos(x.Place), Math.Max(M.Zoom, 24)); Select(new("sector", x.Place)); } else if (x.Place < W.R) { M.FlyTo(M.RegionPos(x.Place), Math.Max(M.Zoom, 18)); Select(new("region", x.Place)); } return; }
        if (x.Other >= 0 && x.Other != Me) Select(new("country", x.Other)); else if (x.Country >= 0 && x.Country != Me) Select(new("country", x.Country)); else OpenBook("eco", "history");
    }

    // ------------------------------------------------------------- keys
    protected override bool OnEscape() { if (_draw != null || _touch != Touch.None || _rail || _assist) { StopTools(); return true; } if (_fly != "") { _fly = ""; BuildOps(); return true; } if (_pickTarget != null) { _pickTarget = null; BuildPlanner(); return true; } if (_plan != null) { ClosePlanner(); return true; } if (BookOpen) { CloseBook(); return true; } return false; }
    protected override bool OnKey(InputEventKey k)
    {
        var s = App.I.Settings; if (OrderKey(k)) return true; if (k.Keycode == s.KeyFor("search")) { Search(); return true; } if (k.Keycode == s.KeyFor("next_alert")) { NextAlert(); return true; } if (k.Keycode == s.KeyFor("capital")) { GoHome(); return true; } if (k.Keycode == s.KeyFor("pin_tip")) { PinTip(); return true; } if (k.Keycode == s.KeyFor("diagnostics")) { Diagnostics.Open(this); return true; }
        if (!k.CtrlPressed && !k.MetaPressed && !k.AltPressed) foreach (var (id, _, key) in Windows) if (key.StartsWith('+') == k.ShiftPressed && k.Keycode == s.KeyFor(key.TrimStart('+'))) { OpenBook(id); return true; }
        int n = (int)(k.Keycode - Key.Key0); if (n is >= 1 and <= 9 && (k.CtrlPressed || k.MetaPressed)) { if (k.ShiftPressed || M.Units.Count > 0 && !_groups.ContainsKey(n)) { _groups[n] = [.. M.Units]; App.I.Toast(App.T("world.group_saved", n, M.Units.Count)); } else if (_groups.TryGetValue(n, out var g)) { M.Units = [.. g.Where(W.DivById.ContainsKey)]; if (M.Units.Count > 0) { Reselect(); if (Time.GetTicksMsec() - _groupAt < 500) M.FlyTo(M.SectorPos(Math.Max(0, W.DivById[M.Units.First()].Sector))); _groupAt = Time.GetTicksMsec(); } } return true; }
        return false;
    }
    ulong _groupAt;
    /// <summary>Keeps the explanation under the cursor on the screen until it is closed.</summary>
    void PinTip()
    {
        string t = App.I.Tips.Shown;
        if (t == "") { App.I.Toast(App.T("tip.none"), true); return; } PanelContainer card = null!; card = Ui.Card(Ui.V(Ui.H(Ui.Icon("pin", 16), Ui.Spacer(), Ui.IconButton("close", App.T("ui.close"), () => card.QueueFree(), 14)), TipLayer.Rich(t)), Ui.Win, 12); card.ZIndex = 30; AddChild(card); card.Position = GetLocalMousePosition() + new Vector2(12, 8);
        bool drag = false; card.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) drag = b.Pressed; if (e is InputEventMouseMotion m && drag) card.Position += m.Relative; };
    }
    void Search()
    {
        var box = new LineEdit { PlaceholderText = App.T("world.search_hint") }; var list = Ui.V(); void Run(string q)
        {
            Ui.Clear(list); q = q.Trim(); if (q.Length < 2) return; int n = 0; bool Hit(string s) => s.Contains(q, StringComparison.CurrentCultureIgnoreCase) || App.Plain(s).Contains(App.Plain(q), StringComparison.OrdinalIgnoreCase);
            void Add(string icon, string text, Action go) { if (n++ > 40) return; var b = Ui.B(text, () => { App.I.CloseTopDialog(); go(); }, "", icon); b.Alignment = HorizontalAlignment.Left; list.AddChild(b); }
            foreach (var c in W.S.Countries) if (c.Alive && Hit(Tx.Name(c.Id))) Add("flag", Tx.Name(c.Id), () => { if (c.Capital >= 0) M.FlyTo(M.RegionPos(c.Capital), 12); Select(new("country", c.Id)); });
            foreach (var r in W.Map.Regions) if (Hit(App.En ? r.En : r.Cs)) Add("map", Tx.Region(r.Id) + " – " + Tx.Name(W.S.Regions[r.Id].Admin), () => { M.FlyTo(M.RegionPos(r.Id), 22); Select(new("region", r.Id)); });
            foreach (var r in W.Map.Regions) foreach (var t in r.Cities) if (Hit(App.En ? t.En : t.Cs)) Add("town", (App.En ? t.En : t.Cs) + " – " + Tx.Region(r.Id), () => { M.FlyTo(new(t.X, t.Y), 34); Select(new("sector", t.Sector)); });
            foreach (var d in W.S.Divisions) if (d.Country == Me && Hit(Tx.Stored(d.Name))) Add("soldier", Tx.Stored(d.Name) + " – " + Tx.Sector(d.Sector), () => { if (d.Sector >= 0) M.FlyTo(M.SectorPos(d.Sector), 34); M.Units = [d.Id]; Select(new("unit", d.Id)); });
            foreach (var a in C.Armies) if (Hit(Tx.Stored(a.Name))) Add("star", Tx.Stored(a.Name), () => SelectArmy(a)); foreach (var f in W.S.Forces) if (f.Country == Me && Hit(Tx.Stored(f.Name))) Add("ship", Tx.Stored(f.Name), () => { M.FlyTo(f.Zone >= 0 ? M.SeaPos(f.Zone) : M.RegionPos(Math.Max(0, f.Port)), 14); SelectForce(f); }); foreach (var z in W.Map.Seas) if (Hit(App.En ? z.En : z.Cs)) Add("anchor", Tx.Sea(z.Id), () => { M.FlyTo(M.SeaPos(z.Id), 10); Select(new("sea", z.Id)); });
            if (n == 0) list.AddChild(Ui.L(App.T("world.search_none"), 14, Ui.Soft));
        }
        box.TextChanged += Run; App.I.Dialog(App.T("key.search"), Ui.V(box, Ui.Scroll(list)), new(560, 520)); box.CallDeferred(Control.MethodName.GrabFocus);
    }
    protected override void Leave() { App.I.Net?.Close(); App.I.Net = null; base.Leave(); }
}

/// <summary>Whole world in the corner with the visible part framed. Click moves the camera.</summary>
public partial class MiniMap : Control
{
    public WorldMap Host = null!; ShaderMaterial _m = null!; Vector2 _c; float _z; MeshInstance2D _mi = null!;
    public override void _Ready()
    {
        ClipContents = true; _m = new() { Shader = GD.Load<Shader>("res://shaders/land.gdshader") }; _m.SetShaderParameter("pal", Host.Pal); _m.SetShaderParameter("pal2", Host.Hat); _m.SetShaderParameter("relief", GD.Load<Texture2D>("res://assets/map/height.png")); _m.SetShaderParameter("shade", 0.0f); _m.SetShaderParameter("contours", 0f); _m.SetShaderParameter("zoom", 0.6f);
        _mi = new MeshInstance2D { Mesh = Host.Mesh.Fill, Material = _m, ShowBehindParent = true }; AddChild(_mi);
    }
    float K => Size.X / Host.W.Map.Width;
    public override void _Process(double dt) { _mi.Scale = new(K, K); if (_c != Host.Center || _z != Host.Zoom) { _c = Host.Center; _z = Host.Zoom; QueueRedraw(); } }
    public override void _Draw() { var h = Host.Size / Host.Zoom * K; var c = Host.Center * K; foreach (float dx in new[] { 0, -Size.X, Size.X }) DrawRect(new(c - h / 2 + new Vector2(dx, 0), h), Ui.Red, false, 1.5f); DrawRect(new(Vector2.Zero, Size), Ui.Text, false, 1.5f); }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) Host.FlyTo(b.Position / K); else if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } m) { Host.Center = m.Position / K; Host.Clamp(); } }
}
