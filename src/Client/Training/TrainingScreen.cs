using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client.Training;

public partial class TrainingScreen : GameScreen
{
    public TrainingSim S = null!;
    readonly bool _tutorial, _phaseTwo; Tutorial? _tut; int _logSeen, _daySeen; bool _resultShown; double _sub;
    public string Selected => M.Selected; public bool TabIsCauses => Current != null && CurrentTab == "causes";
    public double SubHour => Paused ? 0 : _sub;
    TrainingMap M => (TrainingMap)Map;
    protected override double SpeedFactor => 0.6;

    public TrainingScreen(TrainingSim sim, bool tutorial) { S = sim; Sim = sim; _tutorial = tutorial; _phaseTwo = sim.S.LastDay > sim.Def.DurationDays; _logSeen = sim.S.Log.Count; _daySeen = sim.S.Days.Count; }
    public TrainingScreen() { }

    protected override MapCanvas CreateMap()
    {
        var m = new TrainingMap { Host = this };
        m.Clicked = (p, shift) =>
        {
            var hit = m.Pick(p);
            if (hit != null && hit.StartsWith("unit:") && S.Unit(hit[5..])!.Side == "player") { if (!shift) m.Units.Clear(); if (!m.Units.Add(hit[5..]) && shift) m.Units.Remove(hit[5..]); }
            else if (!shift) m.Units.Clear();
            Select(hit ?? "");
        };
        m.RightClicked = p => { var h = m.Pick(p); if (h?.StartsWith("node:") == true && m.Units.Count > 0) OrderMenu(h[5..], p); else if (h != null) Select(h); };
        m.BoxSelected = (r, shift) => { if (!shift) m.Units.Clear(); foreach (var u in S.S.Units) if (u.Side == "player" && !u.Destroyed && r.HasPoint(m.UnitPos(u))) m.Units.Add(u.Id); if (m.Units.Count > 0) Select("unit:" + m.Units.Order().First()); };
        return m;
    }
    public bool Sees(TrainingUnit u) => S.Living("player").Any(o => o.Node == u.Node || S.Neighbours(o.Node).Any(n => n.to == u.Node)) || u.Edge != null && S.Living("player").Any(o => o.Node == S.Def.PhaseTwo!.Footpaths.Find(p => p.Id == u.Edge)!.To || o.Node == S.Def.PhaseTwo!.Footpaths.Find(p => p.Id == u.Edge)!.From);

    void OrderMenu(string node, Vector2 at)
    {
        var pm = new PopupMenu(); AddChild(pm);
        pm.AddIconItem(Icons.Get("flag", 18), App.T("order.move_to", S.Node(node).Name), 0); pm.AddIconItem(Icons.Get("shield", 18), App.T("order.hold"), 1); pm.AddIconItem(Icons.Get("ally", 18), App.T("order.reserve"), 2); pm.AddIconItem(Icons.Get("exile", 18), App.T("order.retreat"), 3);
        pm.IdPressed += id => { foreach (var u in M.Units.Order().ToList()) Do(new Command("OrderUnit", ("unit", u), ("order", id switch { 0 => "move", 1 => "hold", 2 => "reserve", _ => "retreat" }), ("target", node))); };
        pm.PopupHide += () => pm.QueueFree();
        pm.Position = (Vector2I)((at + Map.GlobalPosition) * GetWindow().ContentScaleFactor) + GetWindow().Position; pm.Popup();
    }

    public void Do(Command c) { var r = S.Submit(c); App.I.Toast(r); if (r.Ok) App.I.Audio?.Play(c.Type == "StartProject" ? "build" : "order"); MarkDirty(); Map.QueueRedraw(); }
    public void Select(string key) { M.Selected = key; App.I.Audio?.Play("select"); if (key == "") ClearSide(); else Inspect(InspectionOf(key)); Map.QueueRedraw(); }

    protected override void BuildTools()
    {
        Tools.AddChild(Ui.IconButton("menu", App.T("menu.game"), GameMenu));
        Tools.AddChild(Ui.IconButton("flag", App.T("lhota.tool_goals"), () => Inspect(Goals())));
        Tools.AddChild(Ui.IconButton("depot", App.T("lhota.tool_depot"), () => Select("node:brod")));
        Tools.AddChild(Ui.IconButton("bridge", App.T("lhota.tool_bridge"), () => Select("conn:bridge")));
        Tools.AddChild(Ui.IconButton("hammer", App.T("lhota.tool_build"), () => { Select("node:pila"); }));
        Tools.AddChild(Ui.IconButton("compare", App.T("lhota.tool_compare"), Compare));
        Tools.AddChild(Ui.IconButton("history", App.T("lhota.tool_log"), () => Inspect(LogView())));
        Tools.AddChild(Ui.IconButton("target", App.T("ui.center"), () => { Map.FlyTo(new(52, 30), 11); }));
        Tools.AddChild(Ui.IconButton("book", App.T("menu.encyclopedia"), Encyclopedia.Open));
    }
    protected override Control CreateTimeline() => new DayTimeline { Host = this };

    public override void _Ready()
    {
        base._Ready();
        if (S.S.Clock.Hour == 0) Callable.From(Briefing).CallDeferred();
        if (_tutorial) { _tut = new Tutorial(this); AddChild(_tut); }
    }

    void Briefing() => App.I.Dialog(App.T("lhota.title"), Ui.V(
        Ui.L(App.T("lhota.briefing", S.Def.DurationDays, S.Def.Objectives.MinimumTownShipments), 18, Ui.Text, true, false, true), Ui.Gap(), Ui.L(App.T("lhota.briefing_flood", string.Join(", ", S.Def.Connections.Find(c => c.Id == "bridge")?.CapacityByDay ?? [])), 14, null, true), Ui.L(App.T("lhota.briefing_detour", S.Def.Construction.DetourCost, S.Def.Construction.DailyWork, S.Def.Connections.Find(c => c.Id == "detour_a")?.Capacity ?? 0), 14, null, true), Ui.L(App.T("lhota.briefing_goal", S.Def.Nodes.Find(n => n.Id == "hradek")!.DailyDemand, S.Def.Nodes.Find(n => n.Id == "sedlo")!.DailyDemand, S.Def.Nodes.Find(n => n.Id == "sedlo")!.LocalReserve), 14, null, true)),
        new(620, 330), (App.T("ui.understood"), null, true));

    public override void _Process(double dt) { base._Process(dt); if (!Paused) { _sub = Math.Min(0.99, _sub + dt * HoursPerSecond[Speed] * SpeedFactor); if (Speed <= 3) Map.QueueRedraw(); } }
    protected override void AfterStep()
    {
        _sub = 0;
        foreach (var l in S.S.Log.Skip(_logSeen)) if (l.Level >= 3) { App.I.Audio?.Play("critical"); if (App.I.Settings.AutoPause.Contains("critical")) Pause(); }
        _logSeen = S.S.Log.Count;
        if (S.S.Days.Count > _daySeen) { _daySeen = S.S.Days.Count; if (_tut != null) Pause(); }
        if (S.S.PhaseTwo && S.S.Clock.Hour == 121) Pause();
        if (S.Finished && !_resultShown) { _resultShown = true; Pause(); Callable.From(Result).CallDeferred(); }
    }

    protected override void OnRefresh()
    {
        Ui.Clear(Alerts);
        foreach (var l in S.S.Log.Where(l => l.Level >= Math.Max(1, App.I.Settings.MinAlertLevel) && S.S.Clock.Hour - l.Hour < 30).TakeLast(4).Reverse())
            Alerts.AddChild(AlertCard(l.Level, $"{S.Clock.At(l.Hour):d. M. HH}:00  {App.T(l.Text)}", () => { if (S.Def.Nodes.Any(n => n.Id == l.Focus)) { var n = S.Node(l.Focus); Map.FlyTo(new(n.X, n.Y)); Select("node:" + l.Focus); } else if (l.Focus != "") Select("conn:" + l.Focus); }));
        if (Current != null && Current.Key.Contains(':')) Current = InspectionOf(Current.Key);
    }

    // ------------------------------------------------------------- inspections
    Inspection InspectionOf(string key)
    {
        var (kind, id) = (key.Split(':')[0], key.Split(':')[1]);
        return kind switch { "node" => NodeView(id), "conn" => ConnView(id), "unit" => UnitView(id), _ => Goals() };
    }
    TrainingDay? Last => S.S.Days.LastOrDefault();

    Control PriorityButtons()
    {
        Control One(string id) => Ui.B(App.T("lhota.first", S.Node(id).Name), () => Do(new Command("SetPriority", ("first", id))), App.T("lhota.first_tip"), id == "hradek" ? "town" : "fort", S.S.First == id);
        return Ui.V(Ui.H2(App.T("lhota.who_first")), Ui.L(App.T("lhota.who_first_note", TrainingSim.DispatchHour), 13, Ui.Soft, true), One("hradek"), One("sedlo"));
    }
    Control BuildButtons()
    {
        var v = Ui.V(Ui.H2(App.T("lhota.crew")));
        if (S.S.Project is { } p) { v.AddChild(Ui.Meter(App.T("project." + p.Id), p.Work, p.Cost, Ui.Gold, $"{p.Work}/{p.Cost}")); v.AddChild(Ui.B(App.T("lhota.cancel_build"), () => Do(new Command("CancelProject")), "", "close")); return v; }
        foreach (var id in new[] { "detour", "infirmary" })
        {
            bool done = S.S.Completed.Contains(id), wait = S.S.WaitingForMorning.Contains(id); int cost = id == "detour" ? S.Def.Construction.DetourCost : S.Def.Construction.InfirmaryCost;
            int days = (cost + S.Def.Construction.DailyWork - 1) / S.Def.Construction.DailyWork; int ready = S.Day + days + (S.Clock.HourOfDay > TrainingSim.ConstructionHour ? 1 : 0);
            v.AddChild(Ui.B(done ? App.T("lhota.built", "@project." + id) : wait ? App.T("lhota.built_wait", "@project." + id) : App.T("lhota.build", "@project." + id, cost, ready), () => Do(new Command("StartProject", ("project", id))), App.T("lhota.tip_" + id), id == "detour" ? "rail" : "cross", false, !done && !wait));
        }
        return v;
    }
    Control CompareButton() => Ui.B(App.T("lhota.tool_compare"), Compare, "", "compare");

    Inspection NodeView(string id)
    {
        var n = S.Node(id); var s = S.S; var d = Last;
        return new()
        {
            Key = "node:" + id, Title = n.Name, Icon = id switch { "brod" => "depot", "hradek" => "town", "sedlo" => "fort", "stran" => "flag", "pila" => "mine", _ => "rail" },
            State = () =>
            {
                var v = Ui.V(Ui.Row(App.T("lhota.control"), App.T("side." + S.Owner(id))), Ui.Row(App.T("lhota.terrain"), App.T("terrain." + n.Terrain)));
                if (id == "brod") { v.AddChild(Ui.Meter(App.T("lhota.stock"), s.Stock, 60 + s.Arrived, null, s.Stock.ToString())); v.AddChild(Ui.Row(App.T("lhota.on_the_way"), s.InTransit.Sum(x => x.Quantity).ToString())); }
                if (id == "hradek") { v.AddChild(Ui.Meter(App.T("lhota.promise"), s.Delivered[id], S.Def.Objectives.MinimumTownShipments, null, $"{s.Delivered[id]}/{S.Def.Objectives.MinimumTownShipments}")); v.AddChild(Ui.Row(App.T("lhota.demand"), n.DailyDemand.ToString())); if (d != null) v.AddChild(Ui.Row(App.T("lhota.yesterday"), $"{d.TownDelivered}/{n.DailyDemand}", d.TownDelivered < n.DailyDemand ? Ui.Bad : null)); }
                if (id == "sedlo")
                {
                    if (!s.PhaseTwo) v.AddChild(Ui.Row(App.T("lhota.demand"), n.DailyDemand.ToString()));
                    v.AddChild(Ui.Meter(App.T("lhota.reserve"), s.Reserve, Math.Max(6, s.StockpileTarget), Ui.Gold, s.Reserve.ToString()));
                    if (d != null) v.AddChild(Ui.Meter(App.T("lhota.coverage"), d.Coverage.ToDouble(), 1, d.Coverage < Fix.FromDecimal(0.8m) ? Ui.Bad : Ui.Good, $"{(d.Coverage * 100).Round()} %", App.T("lhota.coverage_tip")));
                }
                foreach (var u in s.Units.Where(u => !u.Destroyed && u.Node == id && u.Edge == null && (u.Side == "player" || Sees(u)))) v.AddChild(Ui.B($"{Name(u)} – {App.T("unit.cohesion")} {u.Cohesion.Round()}", () => Select("unit:" + u.Id), "", "soldier"));
                v.AddChild(Ui.Gap()); if (s.Days.Count > 0) v.AddChild(DayTable()); return v;
            },
            Causes = () => Causes(id), Options = () => Options(id), History = () => LogList(l => l.Focus == id),
        };
    }
    string Name(TrainingUnit u) => App.En ? u.NameEn : u.Name;

    Control Causes(string id)
    {
        var v = Ui.V(); var s = S.S; int cap = S.Today.BridgeCapacity; int total = S.CapacityOn("bridge", S.Day) + Math.Min(S.CapacityOn("detour_a", S.Day), S.CapacityOn("detour_b", S.Day));
        int need = S.DemandsInOrder().Sum(d => d.Quantity);
        v.AddChild(Ui.L(App.T(total < need ? "lhota.cause_bottleneck" : "lhota.cause_enough", total, need), 15, total < need ? Ui.Bad : Ui.Good, true, true));
        v.AddChild(Ui.Row(App.T("lhota.cause_bridge"), cap.ToString())); v.AddChild(Ui.Row(App.T("lhota.cause_detour"), Math.Min(S.CapacityOn("detour_a", S.Day), S.CapacityOn("detour_b", S.Day)).ToString()));
        int left = total, i = 1; v.AddChild(Ui.H2(App.T("lhota.order_of_service")));
        foreach (var d in S.DemandsInOrder()) { int q = Math.Min(left, d.Quantity); left -= q; string who = d.For switch { "town" => S.Node("hradek").Name, "garrison" => S.Node("sedlo").Name, "reserve" => App.T("lhota.reserve"), var u => Name(S.Unit(u)!) }; v.AddChild(Ui.Row($"{i++}. {who}", App.T("lhota.gets", q, d.Quantity), q < d.Quantity ? Ui.Bad : null)); }
        if (Last is { } y && (id is "sedlo" or "brod" or "lhota")) v.AddChild(Ui.Card(Ui.L(App.T("lhota.yesterday_text", y.MilitaryDelivered, y.MilitaryDemand, y.ReserveUsed, Math.Max(0, y.TotalCapacity - y.UsedCapacity), y.TownDelivered), 14, null, true)));
        if (s.PhaseTwo && id is "sedlo" or "stran") v.AddChild(Ui.Card(Ui.L(App.T("lhota.scouts", S.VisibleTo("player", "stran").Count), 14, null, true)));
        return v;
    }
    Control Options(string id)
    {
        var v = Ui.V(PriorityButtons(), Ui.Line(), BuildButtons(), Ui.Line(), CompareButton());
        if (S.S.PhaseTwo) v.AddChild(Ui.V(Ui.H2(App.T("lhota.stockpile")), Ui.L(App.T("lhota.stockpile_note"), 13, Ui.Soft, true), Ui.H(Ui.B("−3", () => Do(new Command("SetStockpile", ("amount", (S.S.StockpileTarget - 3).ToString())))), Ui.L(S.S.StockpileTarget.ToString(), 16, null, false, true), Ui.B("+3", () => Do(new Command("SetStockpile", ("amount", (S.S.StockpileTarget + 3).ToString())))))));
        return v;
    }
    Inspection ConnView(string id)
    {
        var c = S.Connections().FirstOrDefault(x => x.Id == id) ?? S.Connections().First(); var f = App.T("conn." + id);
        return new()
        {
            Key = "conn:" + id, Title = f, Icon = id == "bridge" ? "bridge" : "rail",
            State = () =>
            {
                int cap = S.CapacityOn(id, S.Day), used = S.S.InTransit.Where(x => x.Path.Contains(id)).Sum(x => x.Quantity);
                var v = Ui.V(Ui.Row(App.T("lhota.route"), $"{S.Node(c.From).Name} – {S.Node(c.To).Name}"), Ui.Meter(App.T("lhota.load"), used, cap, used >= cap ? Ui.Bad : Ui.Good, $"{used}/{cap}"));
                if (c.CapacityByDay != null) { v.AddChild(Ui.H2(App.T("lhota.by_day"))); for (int d = 1; d <= S.S.LastDay; d++) v.AddChild(Ui.Row(App.T("lhota.day_n", d), (d <= c.CapacityByDay.Length ? c.CapacityByDay[d - 1] : S.Def.PhaseTwo!.BridgeCapacity).ToString(), d == S.Day ? Ui.Accent : d < S.Day ? new Color(Ui.Text, 0.4f) : null)); }
                if (c.Requires != null) v.AddChild(Ui.Row(App.T("lhota.needs"), App.T("project." + c.Requires), S.S.Completed.Contains(c.Requires) ? Ui.Good : Ui.Bad));
                return v;
            },
            Causes = () => Causes("lhota"), Options = () => Options("lhota"),
        };
    }
    Inspection UnitView(string id)
    {
        var u = S.Unit(id)!; bool own = u.Side == "player";
        return new()
        {
            Key = "unit:" + id, Title = Name(u), Icon = "soldier",
            State = () => own ? Ui.V(Ui.Row(App.T("unit.status"), App.T(u.Status)), Ui.Row(App.T("unit.place"), S.Node(u.Node).Name), S.Eta(u) is { } eta ? Ui.Row(App.T("unit.eta"), App.T("unit.eta_h", eta.Round())) : null,
                Ui.Meter(App.T("unit.men"), u.Men, u.MaxMen, null, $"{u.Men}/{u.MaxMen}"), Ui.Meter(App.T("unit.cohesion"), u.Cohesion.ToDouble(), 100, u.Cohesion < 40 ? Ui.Bad : Ui.Good, "", App.T("unit.cohesion_tip")), Ui.Meter(App.T("unit.supply"), u.Supply.ToDouble(), 1, u.Supply < Fix.One ? Ui.Bad : Ui.Good, $"{(u.Supply * 100).Round()} %"), Ui.Meter(App.T("unit.fatigue"), u.Fatigue.ToDouble(), 1, Ui.Gold, $"{(u.Fatigue * 100).Round()} %"),
                Ui.Row(App.T("unit.losses"), App.T("unit.losses_v", u.Wounded, u.Missing, u.Dead)))
                : Ui.V(Ui.Row(App.T("unit.type"), App.T("unit.type." + u.Type)), Ui.Row(App.T("unit.place"), S.Node(u.Node).Name), Ui.L(App.T("unit.enemy_estimate", u.Cohesion < 35 ? "@unit.weak" : u.Cohesion < 70 ? "@unit.worn" : "@unit.fresh"), 14, null, true)),
            Causes = own ? () =>
            {
                var e = TrainingSim.Eff(u);
                return Ui.V(Ui.L(App.T("unit.eff", (e * 100).Round()), 15, null, true, true), Ui.L(App.T("unit.eff_formula"), 13, Ui.Soft, true),
                    Ui.Row(App.T("unit.eff_state"), $"{Fix.Min(Fix.Ratio(u.Men, u.MaxMen), u.EquipmentState):0.000}"[..5]), Ui.Row(App.T("unit.cohesion"), (0.4 + 0.6 * u.Cohesion.ToDouble() / 100).ToString("0.00")), Ui.Row(App.T("unit.supply"), (0.5 + 0.5 * u.Supply.ToDouble()).ToString("0.00")), Ui.Row(App.T("unit.fatigue"), (1 - 0.4 * u.Fatigue.ToDouble()).ToString("0.00")),
                    Ui.Row(App.T("unit.pressure"), TrainingSim.Pressure(u).ToString("0.0")), Ui.Row(App.T("unit.resistance"), TrainingSim.Resistance(u).ToString("0.0")), Battles(u.Id));
            } : null,
            Options = own ? () =>
            {
                var v = Ui.V(Ui.L(App.T("unit.order_hint"), 13, Ui.Soft, true));
                Command O(string o, string t = "") => new("OrderUnit", ("unit", id), ("order", o), ("target", t));
                foreach (var n in S.Def.Nodes) if (n.Id != u.Node && S.March(u.Node, n.Id, "player") is { } p) { var h = Fix.Zero; foreach (var x in p) h += S.EdgeHours(x.edge); v.AddChild(Ui.B(App.T(S.Owner(n.Id) == "player" ? "order.move_h" : "order.attack_h", n.Name, h.Round()), () => Do(O("move", n.Id)), "", S.Owner(n.Id) == "player" ? "flag" : "sword")); }
                v.AddChild(Ui.B(App.T("order.hold"), () => Do(O("hold")), "", "shield")); v.AddChild(Ui.B(App.T("order.reserve"), () => Do(O("reserve")), App.T("order.reserve_tip"), "ally")); v.AddChild(Ui.B(App.T("order.retreat"), () => Do(O("retreat")), "", "exile")); return v;
            } : null,
            History = () => LogList(l => l.Text.Args.Contains(u.Name)),
        };
    }
    Control Battles(string? unit = null)
    {
        var v = Ui.V();
        foreach (var b in S.S.Battles.Where(b => unit == null || b.Units.Contains(unit)).Reverse<TrainingBattle>())
        {
            var c = Ui.V(Ui.L(App.T("lhota.battle_title", S.Node(b.Node).Name, $"{S.Clock.At(b.Start):d. M. HH}:00"), 15, Ui.Accent, true, true), Ui.L(b.End == null ? App.T("lhota.battle_running", b.Hours) : App.T("lhota.battle_done", b.Hours, "@side." + b.Winner), 13, null, true));
            foreach (var u in b.Units.Select(x => S.Unit(x)!)) c.AddChild(Ui.Row(Name(u), App.T("unit.losses_men", b.StartMen[u.Id] - u.Men)));
            foreach (var m in b.Causes) c.AddChild(Ui.L("• " + App.T(m), 13, null, true));
            v.AddChild(Ui.Card(c));
        }
        return v;
    }
    Inspection Goals() => new()
    {
        Key = "goals:", Title = App.T("lhota.title"), Icon = "flag",
        State = () =>
        {
            var o = S.Def.Objectives; int d = S.S.Delivered["hradek"];
            var v = Ui.V(Ui.Meter(App.T("lhota.promise"), Math.Min(d, o.MinimumTownShipments), o.MinimumTownShipments, null, $"{d}/{o.MinimumTownShipments}"), Ui.Row(App.T("lhota.goal_garrison"), App.T(S.S.MilitaryReady ? "ui.yes" : "ui.no"), S.S.MilitaryReady ? Ui.Good : Ui.Bad), Ui.Meter(App.T("lhota.trust"), S.S.Trust, 100, null, S.S.Trust.ToString()));
            foreach (var c in S.S.Changes) v.AddChild(Ui.L($"{(c.New > c.Old ? "+" : "")}{(c.New - c.Old).Round()}  {App.T(c.Cause)}", 13, c.New > c.Old ? Ui.Good : Ui.Bad, true));
            if (S.S.PhaseTwo) { v.AddChild(Ui.L(App.T("lhota.goal_hold"), 14, null, true, true)); v.AddChild(Battles()); }
            v.AddChild(DayTable()); return v;
        },
        Options = () => Options("lhota"),
    };
    Inspection LogView() => new() { Key = "log:", Title = App.T("lhota.tool_log"), Icon = "history", State = () => LogList(_ => true) };
    Control LogList(Func<TrainingLogEntry, bool> f) { var v = Ui.V(); foreach (var l in S.S.Log.Where(f).Reverse()) v.AddChild(Ui.L($"{S.Clock.At(l.Hour):d. M. HH}:00  {App.T(l.Text)}", 13, l.Level >= 3 ? Ui.Bad : null, true)); if (v.GetChildCount() == 0) v.AddChild(Ui.L(App.T("ui.nothing_yet"), 13, Ui.Soft)); return v; }

    static Control Grid(int cols, IEnumerable<(string t, Color? c, bool bold)> cells) { var g = new GridContainer { Columns = cols }; g.AddThemeConstantOverride("h_separation", 12); foreach (var (t, c, b) in cells) g.AddChild(Ui.L(t, 13, c, false, b)); return g; }
    Control DayTable() => DayTable(S);
    static Control DayTable(TrainingSim s)
    {
        var cells = new[] { "lhota.col_day", "lhota.col_town", "lhota.col_garrison", "lhota.col_reserve", "lhota.col_cover", "lhota.col_stock" }.Select(k => (App.T(k), (Color?)Ui.Accent, true)).ToList();
        foreach (var d in s.S.Days) cells.AddRange([(d.Day.ToString(), null, false), (d.TownDelivered.ToString(), d.TownDelivered < d.TownDemand ? Ui.Bad : null, false), (d.MilitaryDelivered.ToString(), null, false), (d.ReserveAfter.ToString(), null, false), ($"{(d.Coverage * 100).Round()} %", d.Coverage < Fix.FromDecimal(0.8m) ? Ui.Bad : null, false), (d.StockAfter.ToString(), null, false)]);
        return Grid(6, cells);
    }

    // ------------------------------------------------------------- comparing two plans
    void Compare()
    {
        Pause();
        int[] first = [0, 1], build = [0, 1];
        var cols = Ui.H(); var root = Ui.V(Ui.L(App.T("compare.note"), 14, Ui.Soft, true), cols);
        void Fill()
        {
            Ui.Clear(cols);
            for (int i = 0; i < 2; i++)
            {
                int n = i; var cmds = new List<Command> { new("SetPriority", ("first", first[n] == 0 ? "hradek" : "sedlo")) };
                bool can = S.S.Project == null && !S.S.Completed.Contains("detour") && !S.S.WaitingForMorning.Contains("detour");
                if (build[n] == 1 && can) cmds.Add(new("StartProject", ("project", "detour")));
                var p = S.Preview(7, [.. cmds]);
                var v = Ui.V(Ui.H2(App.T("compare.plan", n == 0 ? "A" : "B")), Ui.Choice([App.T("lhota.first", "Hrádek"), App.T("lhota.first", "Sedlo")], first[n], x => { first[n] = x; Fill(); }), can ? Ui.Choice([App.T("compare.no_build"), App.T("compare.build")], build[n], x => { build[n] = x; Fill(); }) : null, Ui.Line(), DayTable(p),
                    Ui.Row(App.T("lhota.promise"), $"{p.S.Delivered["hradek"]}/{S.Def.Objectives.MinimumTownShipments}", p.S.TownPromiseKept ? Ui.Good : Ui.Bad), Ui.Row(App.T("lhota.goal_garrison"), App.T(p.S.MilitaryReady ? "ui.yes" : "ui.no"), p.S.MilitaryReady ? Ui.Good : Ui.Bad), Ui.Row(App.T("lhota.trust"), p.S.Trust.ToString()),
                    Ui.B(App.T("compare.use"), () => { foreach (var c in cmds) Do(new Command { Type = c.Type, Payload = c.Payload }); App.I.CloseTopDialog(); }, "", "check"));
                cols.AddChild(Ui.Card(v).Expand());
            }
        }
        Fill(); App.I.Dialog(App.T("compare.title"), Ui.Scroll(root), new(880, 560), (App.T("ui.close"), null, true));
    }

    // ------------------------------------------------------------- end
    void Result()
    {
        var s = S.S; bool ok = s.Success == true; App.I.Audio?.Play(ok ? "success" : "critical");
        var v = Ui.V(Ui.L(App.T(ok ? "lhota.result_ok" : "lhota.result_bad"), 18, ok ? Ui.Good : Ui.Bad, true, true), Ui.L(App.T(s.TownPromiseKept ? "lhota.promise_kept" : "lhota.promise_broken", s.PhaseTwo ? s.Days.Take(5).Sum(d => d.TownDelivered) : s.Delivered["hradek"], S.Def.Objectives.MinimumTownShipments), 14, null, true));
        var bad = s.Days.Take(5).Where(d => d.Coverage < Fix.FromDecimal(0.8m)).ToList();
        v.AddChild(Ui.L(bad.Count == 0 ? App.T("lhota.result_garrison_ok") : App.T("lhota.result_garrison_bad", string.Join(", ", bad.Select(d => $"{d.Day} ({(d.Coverage * 100).Round()} %)"))), 14, null, true));
        v.AddChild(Ui.Row(App.T("lhota.trust"), s.Trust.ToString())); v.AddChild(DayTable()); if (s.PhaseTwo) v.AddChild(Battles());
        var buttons = new List<(string, Action?, bool)> { (App.T("lhota.again"), () => App.I.Show(new TrainingScreen(new TrainingSim(S.Def, _phaseTwo), false) { Custom = Custom }), !ok) };
        if (!s.PhaseTwo && S.Def.PhaseTwo != null) buttons.Add((App.T("lhota.continue_war"), ContinueWar, ok));
        buttons.Add((App.T("menu.to_main"), Leave, false));
        App.I.Dialog(App.T("lhota.result"), Ui.Scroll(v), new(640, 480), [.. buttons]);
    }
    /// <summary>Days 6-10 continue from the real outcome of the first five.</summary>
    void ContinueWar()
    {
        var c = S.Clone(); c.S.Finished = false; c.S.LastDay = S.Def.PhaseTwo!.LastDay; c.S.Success = null; c.Resume();
        App.I.Show(new TrainingScreen(c, false) { Custom = Custom });
    }

    public override void SaveTo(string slot, bool auto = false)
    {
        var h = SaveDialogs.Header("training", "lhota", App.T("lhota.title"), "", S.Clock.Now, this);
        if (auto) App.I.Saves.AutoSave(h, S.S); else App.I.Saves.Save(slot, h, S.S);
    }
}

/// <summary>Days as columns: bridge capacity, deliveries and construction, read from the simulation.</summary>
public partial class DayTimeline : Control
{
    public TrainingScreen Host = null!;
    public override void _Draw()
    {
        var s = Host.S; int days = s.S.LastDay; float w = Size.X / days, h = Size.Y; int fs = Ui.Fs(12);
        for (int d = 1; d <= days; d++)
        {
            float x = (d - 1) * w; var r = new Rect2(x + 2, 0, w - 4, h - 4); bool past = d <= s.S.Days.Count;
            DrawRect(r, d == s.Day && !s.Finished ? Ui.Lit : past ? Ui.Deep : Ui.Plate); DrawRect(r, new Color(Ui.Text, 0.3f), false, 1);
            int cap = d == s.Day ? s.S.Today.BridgeCapacity : past ? s.S.Days[d - 1].BridgeCapacity : d <= 5 ? s.Def.Connections[0].CapacityByDay![d - 1] : 10;
            DrawString(Ui.Bold, new(x + 8, fs + 4), App.T("lhota.day_n", d), HorizontalAlignment.Left, w - 10, fs, Ui.Text);
            DrawString(Ui.Body, new(x + 8, fs * 2 + 8), App.T("lhota.tl_bridge", cap), HorizontalAlignment.Left, w - 10, fs, cap < 10 ? Ui.Bad : Ui.Soft);
            if (past) { var q = s.S.Days[d - 1]; DrawString(Ui.Body, new(x + 8, fs * 3 + 12), $"H {q.TownDelivered}  S {q.MilitaryDelivered}", HorizontalAlignment.Left, w - 10, fs, Ui.Text); DrawRect(new(x + 6, h - 12, (w - 12) * (float)q.Coverage.ToDouble(), 5), q.Coverage < Fix.FromDecimal(0.8m) ? Ui.Bad : Ui.Good); }
        }
        float now = Math.Min(Size.X, (s.S.Clock.Hour + (float)Host.SubHour) / 24f * w); DrawLine(new(now, 0), new(now, h), Ui.Red, 2);
    }
}
