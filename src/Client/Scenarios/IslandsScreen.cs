using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.Map;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Islands;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client.Scenarios;

public partial class IslandsScreen : ShortScreen
{
    public IslandsSim S = null!; double _sub; public double SubHour => Paused ? 0 : _sub;
    protected override List<TrainingLogEntry> Entries => S.S.Log; protected override string Prefix => "isl"; protected override bool Won => S.S.Success == true; protected override double SpeedFactor => 0.8;
    public IslandsScreen(IslandsSim s) { S = s; Sim = s; } public IslandsScreen() { }
    protected override object[] BriefArgs(int line) => line switch { 1 => [S.Def.BaseStock / Math.Max(1, S.Def.BaseUse)], 2 => [S.Def.Ships.Length, S.Def.ShipCapacity, S.Def.DurationDays, S.Def.GoalPackages], 3 => [S.Def.PortDaily], _ => [] };
    protected override Control NewGame() => new IslandsScreen(new IslandsSim(S.Def));
    public static void Start() => ShortGames.Start("islands");
    protected override MapCanvas CreateMap() { var m = new IslandsMap { Host = this }; m.Clicked = (p, _) => Select(m.Pick(p)); m.RightClicked = p => { var k = m.Pick(p); if (k.StartsWith("route:")) Compose(k[6..]); else Select(k); }; return m; }
    protected override Control CreateTimeline() => new IslandsTimeline { Host = this };
    protected override void BuildTools()
    {
        void B(string icon, string key, Action a) => Tools.AddChild(Ui.IconButton(icon, T(key), a)); B("menu", "menu.game", GameMenu); B("flag", "isl.tool_goals", () => Select("goals:")); B("ship", "isl.tool_depart", () => Compose("")); B("anchor", "isl.tool_ships", () => Select("home:")); B("depot", "isl.tool_island", () => Select("island:")); B("plane", "isl.tool_air", () => Select("air:")); B("compare", "isl.tool_compare", Compare); B("history", "lhota.tool_log", () => Select("log:")); B("book", "menu.encyclopedia", Encyclopedia.Open);
    }
    public override void _Process(double dt) { base._Process(dt); if (!Paused) { _sub = Math.Min(0.99, _sub + dt * HoursPerSecond[Speed] * SpeedFactor); if (Speed <= 3) Map.QueueRedraw(); } }
    protected override void AfterStep() { _sub = 0; base.AfterStep(); }
    public override void SaveTo(string slot, bool auto = false) => Save(slot, auto, "islands", S.S);
    public string RouteName(string id) => T("isl.route." + id);

    protected override Inspection ViewOf(string key)
    {
        string id = key[(key.IndexOf(':') + 1)..]; return key.Split(':')[0] switch
        {
            "convoy" => Convoy(int.Parse(id)), "route" => Route(id), "home" => Home(), "island" => Island(), "air" => Air(), "raider" => Raider(), "storm" => StormView(), "log" => new() { Key = key, Title = T("lhota.tool_log"), Icon = "history", State = () => LogList() }, _ => Goals(),
        };
    }
    Inspection Goals() => new()
    {
        Key = "goals:", Title = T("isl.tool_goals"), Icon = "flag", State = () => Ui.V(Ui.Meter(T("isl.goal_packages"), S.S.Delivered, S.Def.GoalPackages, null, $"{S.S.Delivered}/{S.Def.GoalPackages}"), Ui.Row(T("isl.goal_ships", S.Def.GoalShips), $"{S.Returned} · {T("isl.alive", S.Alive)}", S.Alive >= S.Def.GoalShips ? Ui.Good : Ui.Bad), Ui.Row(T("isl.goal_base"), T(S.S.BaseOperating ? "isl.base_ok" : "isl.base_off"), S.S.BaseOperating ? Ui.Good : Ui.Bad), Ui.Row(T("isl.time_left"), T("isl.hours", S.EndHour - S.Hour)), Ui.Line(), Ui.L(T("isl.lesson"), 13, Ui.Soft, true)),
        Causes = () => { var v = Ui.V(); foreach (var d in S.S.Days) v.AddChild(Ui.L(T("isl.day_row", d.Day, d.Unloaded, d.Waiting, d.AtSea, d.BaseStock), 13, d.Waiting > 1 ? Ui.Gold : null, true)); if (S.S.Days.Count == 0) v.AddChild(Ui.L(T("ui.nothing_yet"), 13, Ui.Soft)); return v; },
        Options = () => Ui.V(Ui.B(T("isl.tool_depart"), () => Compose(""), "", "ship", true), Ui.B(T("isl.tool_compare"), Compare, "", "compare")), History = () => LogList(l => l.Level >= 2), Related = () => Related(("anchor", T("isl.tool_ships"), "home:"), ("depot", T("isl.tool_island"), "island:"), ("plane", T("isl.tool_air"), "air:"))
    };
    Control ShipRow(IslandShip x) { string st = x.Place switch { ShipPlace.Home => x.ReadyAt > S.Hour ? T("isl.ship_refit", x.ReadyAt - S.Hour) : T("isl.ship_ready"), ShipPlace.Port => S.S.Queue.IndexOf(x.Id) is var i && i < 0 ? T("isl.ship_empty") : i == 0 ? T("isl.ship_unloading", x.Cargo) : T("isl.ship_queue", i + 1), ShipPlace.Sea => T("isl.ship_sea"), _ => T("isl.ship_sunk") }; var c = Ui.Card(Ui.V(Ui.H(Ui.Icon("ship", 18, x.Place == ShipPlace.Sunk ? Ui.Bad : Ui.Accent), Ui.L(x.Name, 14, null, false, true).Expand(), Ui.L(st, 13, x.Place == ShipPlace.Sunk ? Ui.Bad : Ui.Soft)), Ui.Meter(T("isl.hull"), x.Hull, 100, x.Hull < 50 ? Ui.Bad : null, $"{x.Hull} %")), Ui.Plate, 6); return c; }
    Inspection Home() => new()
    {
        Key = "home:", Title = T("isl.home"), Icon = "anchor", State = () => { var v = Ui.V(Ui.Row(T("isl.free_escorts"), $"{S.S.FreeEscorts}/{S.Def.Escorts}"), Ui.H2(T("isl.ships"))); foreach (var x in S.S.Ships) v.AddChild(ShipRow(x)); return v; }, Causes = () => Ui.L(T("isl.home_why", S.Def.RefitHours, S.Def.ShipCapacity), 14, null, true),
        Options = () => { var v = Ui.V(Ui.B(T("isl.tool_depart"), () => Compose(""), "", "ship", true)); foreach (var p in S.S.Plans.OrderBy(p => p.Hour)) v.AddChild(Ui.Card(Ui.H(Ui.L(T("isl.plan_row", S.Clock.At(p.Hour).ToString("d. M. HH:00"), string.Join(", ", p.Ships.Select(i => S.S.Ships[i].Name)), "@isl.route." + p.Route, p.Escorts), 13, null, true), Ui.IconButton("close", T("isl.plan_cancel"), () => Do(new Command("CancelPlan", ("id", $"{p.Id}"))), 14)))); v.AddChild(Ui.Check(T("isl.auto_return"), S.S.AutoReturn, on => Do(new Command("AutoReturn", ("on", on ? "1" : "0"))))); return v; }, History = () => LogList(l => l.Focus == "home"), Related = () => Related(S.S.Convoys.Select(k => ("ship", T("isl.convoy_n", k.Id), "convoy:" + k.Id)).ToArray())
    };
    Inspection Island() => new()
    {
        Key = "island:", Title = T("isl.island"), Icon = "depot", State = () => { var v = Ui.V(Ui.Meter(T("isl.goal_packages"), S.S.Delivered, S.Def.GoalPackages, null, $"{S.S.Delivered}/{S.Def.GoalPackages}"), Ui.Row(T("isl.base_stock"), S.S.BaseStock.ToString(), S.S.BaseStock <= 1 ? Ui.Bad : null), Ui.Row(T("isl.base_use"), T("isl.per_day", S.Def.BaseUse)), Ui.Row(T("isl.goal_base"), T(S.S.BaseOperating ? "isl.base_ok" : "isl.base_off"), S.S.BaseOperating ? Ui.Good : Ui.Bad), Ui.Line(), Ui.H2(T("isl.quay")), Ui.Row(T("isl.quay_limit"), T("isl.per_day", S.Def.PortDaily)), Ui.Row(T("isl.quay_wait"), T("isl.hours", S.QueueHours), S.QueueHours > 24 ? Ui.Bad : null)); int n = 0; foreach (int i in S.S.Queue) v.AddChild(Ui.L($"{++n}. {S.S.Ships[i].Name} – {S.S.Ships[i].Cargo}", 13)); return v; },
        Causes = () => Ui.V(Ui.L(T("isl.quay_why", S.Def.PortDaily, S.Def.ShipCapacity, 24 * S.Def.ShipCapacity / S.Def.PortDaily, 24 * S.Def.ShipCapacity * 5 / S.Def.PortDaily), 14, null, true), Ui.L(T("isl.base_why", S.Def.BaseGraceDays), 14, null, true)), History = () => LogList(l => l.Focus == "island"), Related = () => Related(S.S.Convoys.Where(k => k.InPort).Select(k => ("ship", T("isl.convoy_n", k.Id), "convoy:" + k.Id)).Append(("ship", T("isl.tool_ships"), "home:")).ToArray())
    };
    Inspection Convoy(int id)
    {
        var k = S.S.Convoys.Find(x => x.Id == id); if (k == null) return new() { Key = "convoy:" + id, Title = T("isl.convoy_n", id), Icon = "ship", State = () => Ui.L(T("isl.convoy_gone"), 14, null, true) }; var ships = S.Of(k).ToList();
        return new()
        {
            Key = "convoy:" + id, Title = T("isl.convoy_n", id), Icon = "ship", State = () => { var v = Ui.V(Ui.Row(T("isl.route"), RouteName(k.Route)), Ui.Row(T("isl.direction"), T(k.InPort ? "isl.dir_port" : k.Back ? "isl.dir_home" : "isl.dir_out")), Ui.Row(T("isl.escorts"), k.Escorts.ToString()), k.InPort ? null : Ui.Row(T("isl.eta"), T("isl.eta_v", S.Eta(k), S.Clock.At(S.Hour + S.Eta(k)).ToString("d. M. HH:00")))); foreach (var x in ships) v.AddChild(ShipRow(x)); return v; },
            Causes = () => { var v = Ui.V(Ui.Row(T("isl.route_hours"), T("isl.hours", S.Def.Route(k.Route).Hours)), S.StormSlow(k.Route) > 0 ? Ui.Row(T("isl.storm"), $"−{S.StormSlow(k.Route) / 10} %", Ui.Bad) : null, k.HoldUntil > S.Hour ? Ui.Row(T("isl.holding"), T("isl.hours", k.HoldUntil - S.Hour), Ui.Gold) : null, ships.Any(x => x.Hull < 50) ? Ui.Row(T("isl.weak_hull"), "−15 %", Ui.Bad) : null); foreach (var r in S.S.Reports.Where(r => r.Route == k.Route).TakeLast(3)) v.AddChild(Report(r)); return v; },
            Options = () => { var v = Ui.V(Ui.H2(T("isl.change_route"))); if (!k.InPort) foreach (var r in S.Def.Routes) v.AddChild(Ui.B(RouteName(r.Id), () => Do(new Command("Reroute", ("convoy", $"{id}"), ("route", r.Id))), T("isl.reroute_tip", S.Def.RerouteHours), "", r.Id == k.Route, r.Id != k.Route)); v.AddChild(Ui.H2(T("isl.escorts"))); var row = Ui.H(); for (int e = 0; e <= S.Def.Escorts; e++) { int n = e; row.AddChild(Ui.B(e.ToString(), () => Do(new Command("Escort", ("convoy", $"{id}"), ("escorts", $"{n}"))), T("isl.escort_tip"), "", e == k.Escorts, e == k.Escorts || e - k.Escorts <= S.S.FreeEscorts)); } v.AddChild(row); if (!k.InPort) { v.AddChild(Ui.B(T("isl.hold", 12), () => Do(new Command("Hold", ("convoy", $"{id}"), ("hours", "12"))), T("isl.hold_tip"), "pause")); if (k.HoldUntil > S.Hour) v.AddChild(Ui.B(T("isl.hold_end"), () => Do(new Command("Hold", ("convoy", $"{id}"), ("hours", "0"))), "", "play")); if (!k.Back) v.AddChild(Ui.B(T("isl.turn_back"), () => Do(new Command("Return", ("convoy", $"{id}"))), "", "exile")); } else { v.AddChild(Ui.B(T("isl.send_empty"), () => Do(new Command("Return", ("convoy", $"{id}"))), "", "ship", false, ships.Any(x => x.Cargo == 0))); v.AddChild(Ui.B(T("isl.send_all"), () => Do(new Command("Return", ("convoy", $"{id}"), ("all", "1"))), T("isl.send_all_tip"), "exile")); } return v; },
            History = () => LogList(l => l.Focus == "convoy:" + id), Related = () => Related(("map", RouteName(k.Route), "route:" + k.Route), ("depot", T("isl.island"), "island:"), ("plane", T("isl.tool_air"), "air:"))
        };
    }
    Inspection Route(string id)
    {
        var r = S.Def.Route(id); return new()
        {
            Key = "route:" + id, Title = RouteName(id), Icon = "map", State = () => Ui.V(Ui.Row(T("isl.route_hours"), T("isl.hours", r.Hours)), Ui.Row(T("isl.route_now"), T("isl.hours", S.EtaNew(id, S.Hour)), S.EtaNew(id, S.Hour) > r.Hours ? Ui.Bad : null), Ui.Meter(T("isl.fog"), r.Fog, 1000, null, $"{r.Fog / 10} %", T("isl.fog_tip")), S.Forecast && S.Def.Storm.Slow.TryGetValue(id, out int slow) ? Ui.Row(T("isl.storm_expected"), $"−{slow / 10} %", Ui.Bad) : null, S.S.KnownHour >= 0 && S.S.KnownRoute == id ? Ui.L(T("isl.raider_here", S.Hour - S.S.KnownHour), 14, Ui.Bad, true) : null, Ui.Line(), Ui.L(T("isl.route." + id + ".d"), 14, null, true)),
            Causes = () => { var v = Ui.V(); foreach (var q in S.S.Reports.Where(q => q.Route == id).Reverse()) v.AddChild(Report(q)); if (v.GetChildCount() == 0) v.AddChild(Ui.L(T("isl.no_contact"), 13, Ui.Soft)); return v; }, Options = () => Ui.V(Ui.B(T("isl.tool_depart"), () => Compose(id), "", "ship", true), Ui.B(T("isl.recon_here"), () => Do(new Command("Air", ("mission", "recon"), ("route", id))), "", "eye"), Ui.B(T("isl.cover_here"), () => Do(new Command("Air", ("mission", "cover"), ("route", id))), "", "plane")), Related = () => Related(S.S.Convoys.Where(k => k.Route == id).Select(k => ("ship", T("isl.convoy_n", k.Id), "convoy:" + k.Id)).ToArray())
        };
    }
    Inspection Air() => new()
    {
        Key = "air:", Title = T("isl.tool_air"), Icon = "plane", State = () => Ui.V(Ui.Row(T("isl.air_mission"), T("isl.air." + S.S.AirMission)), Ui.Row(T("isl.route"), RouteName(S.S.AirRoute)), Ui.Meter(T("isl.air_crews"), S.S.AirCrews, 100, S.S.AirCrews <= 20 ? Ui.Bad : null, $"{S.S.AirCrews} %"), Ui.Row(T("isl.daylight"), T(S.Daylight ? "ui.yes" : "ui.no"))), Causes = () => Ui.L(T("isl.air_why"), 14, null, true),
        Options = () => { var v = Ui.V(); foreach (var m in new[] { "recon", "cover" }) { v.AddChild(Ui.H2(T("isl.air." + m))); foreach (var r in S.Def.Routes) v.AddChild(Ui.B(RouteName(r.Id), () => Do(new Command("Air", ("mission", m), ("route", r.Id))), "", m == "recon" ? "eye" : "plane", S.S.AirMission == m && S.S.AirRoute == r.Id)); } v.AddChild(Ui.B(T("isl.air.rest"), () => Do(new Command("Air", ("mission", "rest"), ("route", S.S.AirRoute))), "", "clock", S.S.AirMission == "rest")); return v; }, History = () => LogList(l => l.Focus == "raider"), Related = () => Related(("target", T("isl.raider"), "raider:"))
    };
    Inspection Raider() => new()
    {
        Key = "raider:", Title = T("isl.raider"), Icon = "target", State = () => S.S.KnownHour < 0 ? Ui.L(T("isl.raider_unknown"), 14, null, true) : Ui.V(Ui.Row(T("isl.raider_last"), RouteName(S.S.KnownRoute)), Ui.Row(T("isl.raider_age"), T("isl.hours", S.Hour - S.S.KnownHour), S.Hour - S.S.KnownHour > 24 ? Ui.Gold : null), Ui.L(T("isl.raider_note"), 13, Ui.Soft, true)),
        Causes = () => { var v = Ui.V(Ui.L(T("isl.raider_why"), 14, null, true)); foreach (var r in S.S.Reports.AsEnumerable().Reverse()) v.AddChild(Report(r)); return v; }, Options = () => Ui.V(Ui.B(T("isl.tool_air"), () => Select("air:"), "", "plane")), History = () => LogList(l => l.Focus == "raider")
    };
    Inspection StormView() => new() { Key = "storm:", Title = T("isl.storm"), Icon = "cloud", State = () => { if (!S.Forecast) return Ui.L(T("isl.storm_none"), 14, null, true); var d = S.Def.Storm; var v = Ui.V(Ui.Row(T("isl.storm_from"), S.Clock.At(d.FromHour).ToString("d. M. HH:00")), Ui.Row(T("isl.storm_to"), S.Clock.At(d.FromHour + d.Hours).ToString("d. M. HH:00"))); foreach (var (k, s) in d.Slow) v.AddChild(Ui.Row(RouteName(k), $"−{s / 10} %", s > 500 ? Ui.Bad : null)); return v; }, Causes = () => Ui.L(T("isl.storm_why"), 14, null, true) };
    Control Report(IslandReport r)
    {
        var v = Ui.V(Ui.L($"{S.Clock.At(r.Hour):d. M. HH}:00  {RouteName(r.Route)}", 14, null, false, true), Ui.L(r.Sunk >= 0 ? T("isl.rep_sunk", S.S.Ships[r.Sunk].Name) : r.Damaged >= 0 ? T("isl.rep_damaged", S.S.Ships[r.Damaged].Name) : T("isl.rep_none"), 13, r.Sunk >= 0 ? Ui.Bad : null, true)); foreach (var c in r.Causes.Take(3)) v.AddChild(Ui.L("• " + App.T(c), 13, Ui.Soft, true)); return Ui.Card(v, null, 6);
    }

    // ----------------------------------------------------------------- sending ships
    public void Compose(string route)
    {
        Pause(); if (route == "") route = "direct"; var picked = S.S.Ships.Where(x => x.Place == ShipPlace.Home && x.ReadyAt <= S.Hour).Take(3).Select(x => x.Id).ToHashSet(); int esc = Math.Min(1, S.S.FreeEscorts), delay = 0; var root = Ui.V();
        void Fill()
        {
            Ui.Clear(root); var ships = Ui.V(Ui.H2(T("isl.ships"))); foreach (var x in S.S.Ships.Where(x => x.Place != ShipPlace.Sunk)) { long wait = x.Place == ShipPlace.Home ? Math.Max(0, x.ReadyAt - S.Hour) : -1; ships.AddChild(Ui.Check($"{x.Name} – " + (wait < 0 ? T("isl.ship_away") : wait == 0 ? T("isl.ship_ready") : T("isl.ship_refit", wait)), picked.Contains(x.Id), on => { if (on) picked.Add(x.Id); else picked.Remove(x.Id); Fill(); })); }
            var lanes = Ui.V(Ui.H2(T("isl.route"))); foreach (var r in S.Def.Routes) lanes.AddChild(Ui.B($"{RouteName(r.Id)} – {T("isl.hours", S.EtaNew(r.Id, S.Hour + delay))}", () => { route = r.Id; Fill(); }, T("isl.route." + r.Id + ".d"), "", r.Id == route));
            var opts = Ui.V(Ui.H2(T("isl.escorts")), Ui.Choice(Enumerable.Range(0, S.Def.Escorts + 1).Select(i => i.ToString()), esc, i => { esc = i; Fill(); }), Ui.L(T("isl.free_escorts") + $": {S.S.FreeEscorts}", 13, Ui.Soft), Ui.H2(T("isl.when")), Ui.Choice(new[] { 0, 12, 24, 36, 48, 72 }.Select(h => h == 0 ? T("isl.now") : T("isl.in_hours", h)), Array.IndexOf([0, 12, 24, 36, 48, 72], delay), i => { delay = new[] { 0, 12, 24, 36, 48, 72 }[i]; Fill(); }));
            root.AddChild(Ui.H(Ui.Card(ships).Expand(), Ui.Card(lanes).Expand(), Ui.Card(opts))); int eta = S.EtaNew(route, S.Hour + delay), load = picked.Count * S.Def.ShipCapacity; int quay = load * 24 / S.Def.PortDaily;
            root.AddChild(Ui.L(T("isl.sum", picked.Count, load, S.Clock.At(S.Hour + delay + eta).ToString("d. M. HH:00"), quay), 15, null, true, true)); if (picked.Count > 2) root.AddChild(Ui.L(T("isl.warn_queue", quay - 24 * S.Def.ShipCapacity / S.Def.PortDaily), 13, Ui.Bad, true)); if (esc == 0) root.AddChild(Ui.L(T("isl.warn_escort"), 13, Ui.Bad, true)); if (eta > S.Def.Route(route).Hours) root.AddChild(Ui.L(T("isl.warn_storm", eta - S.Def.Route(route).Hours), 13, Ui.Bad, true));
        }
        Fill(); App.I.Dialog(T("isl.tool_depart"), root, new(860, 0), (T("ui.cancel"), null, false), (T("isl.depart"), () => Do(Order(picked, route, esc, delay)), true));
    }
    Command Order(IEnumerable<int> ships, string route, int esc, int delay) => new("Depart", ("ships", string.Join(",", ships.Order())), ("route", route), ("escorts", $"{esc}"), ("hour", $"{S.Hour + delay}"));

    /// <summary>All ready ships at once, or two groups a day apart, on any lane. Both are run on copies for seven days.</summary>
    void Compare()
    {
        Pause(); string[] lane = ["direct", "direct"]; int[] split = [0, 1]; var cols = Ui.H(); var ready = S.S.Ships.Where(x => x.Place == ShipPlace.Home && x.ReadyAt <= S.Hour).Select(x => x.Id).ToList();
        void Fill()
        {
            Ui.Clear(cols); for (int i = 0; i < 2; i++)
            {
                int n = i; var cmds = new List<Command>(); int half = (ready.Count + 1) / 2; if (ready.Count > 0) { if (split[n] == 0) cmds.Add(Order(ready, lane[n], Math.Min(2, S.S.FreeEscorts), 0)); else { cmds.Add(Order(ready.Take(half), lane[n], Math.Min(1, S.S.FreeEscorts), 0)); if (ready.Count > half) cmds.Add(Order(ready.Skip(half), lane[n], Math.Min(1, Math.Max(0, S.S.FreeEscorts - 1)), 24)); } }
                var p = S.Preview(7, [.. cmds]); int waiting = p.S.Days.Skip(S.S.Days.Count).Sum(d => d.Waiting); var v = Ui.V(Ui.H2(T("compare.plan", n == 0 ? "A" : "B")), Ui.Choice(S.Def.Routes.Select(r => RouteName(r.Id)), S.Def.Routes.FindIndex(r => r.Id == lane[n]), x => { lane[n] = S.Def.Routes[x].Id; Fill(); }), Ui.Choice([T("isl.together"), T("isl.in_two")], split[n], x => { split[n] = x; Fill(); }), Ui.Line(), Ui.Row(T("isl.goal_packages"), $"{p.S.Delivered}/{S.Def.GoalPackages}"), Ui.Row(T("isl.ship_days_waiting"), waiting.ToString(), waiting > 4 ? Ui.Bad : null), Ui.Row(T("isl.back_home"), p.Returned.ToString()), Ui.Row(T("isl.base_stock"), p.S.BaseStock.ToString()));
                foreach (var d in p.S.Days.Skip(S.S.Days.Count)) v.AddChild(Ui.L(T("isl.day_row", d.Day, d.Unloaded, d.Waiting, d.AtSea, d.BaseStock), 12, d.Waiting > 1 ? Ui.Gold : null, true)); v.AddChild(Ui.B(T("compare.use"), () => { foreach (var c in cmds) Do(new Command { Type = c.Type, Payload = c.Payload }); App.I.CloseTopDialog(); }, "", "check", false, cmds.Count > 0)); cols.AddChild(Ui.Card(v).Expand());
            }
        }
        Fill(); App.I.Dialog(T("compare.title"), Ui.Scroll(Ui.V(Ui.L(T("isl.compare_note"), 14, Ui.Soft, true), cols)), new(900, 580), (T("ui.close"), null, true));
    }
    protected override Control ResultBody()
    {
        var v = Ui.V(Ui.L(T(Won ? "isl.result_ok" : "isl.result_bad"), 18, Won ? Ui.Good : Ui.Bad, true, true), Ui.Row(T("isl.goal_packages"), $"{S.S.Delivered}/{S.Def.GoalPackages}", S.S.Delivered >= S.Def.GoalPackages ? Ui.Good : Ui.Bad), Ui.Row(T("isl.goal_ships", S.Def.GoalShips), S.Returned.ToString(), S.Returned >= S.Def.GoalShips ? Ui.Good : Ui.Bad), Ui.Row(T("isl.goal_base"), T(S.S.BaseOperating ? "isl.base_ok" : "isl.base_off"), S.S.BaseOperating ? Ui.Good : Ui.Bad), Ui.Row(T("isl.ship_days_waiting"), S.S.Days.Sum(d => d.Waiting).ToString()), Ui.L(T("isl.lesson"), 14, Ui.Soft, true)); foreach (var r in S.S.Reports) v.AddChild(Report(r)); return v;
    }
}

/// <summary>Sea chart with three lanes, the quay queue, forecast storm and the last known place of the raider.</summary>
public partial class IslandsMap : MapCanvas
{
    public IslandsScreen Host = null!; IslandsSim S => Host.S;
    public override void _Ready() { base._Ready(); Bounds = new(-6, -8, 190, 104); MinZoom = 5; MaxZoom = 40; Zoom = TargetZoom = 8.6f; Center = new(78, 44); World.AddChild(new Chart()); AddChild(Models); Models.ShowBehindParent = false; }
    public override void _Process(double dt) { base._Process(dt); World.Position = Size / 2 - Center * Zoom; World.Scale = new(Zoom, Zoom); }
    partial class Chart : Node2D
    {
        static Vector2[] Blob(Vector2 c, float rx, float ry, float ph, float wob = 0.16f) => Enumerable.Range(0, 72).Select(k => { float a = k / 72f * MathF.Tau; float q = 1 + wob * MathF.Sin(a * 3 + ph) + wob * 0.6f * MathF.Sin(a * 7 + ph * 2); return c + new Vector2(MathF.Cos(a) * rx * q, MathF.Sin(a) * ry * q); }).ToArray();
        public override void _Draw()
        {
            DrawRect(new(-80, -80, 320, 260), new Color("1F374C")); for (int i = -8; i < 24; i++) { DrawLine(new(i * 12, -80), new(i * 12, 180), new Color("9FC0D6", 0.08f), -1); DrawLine(new(-80, i * 12), new(240, i * 12), new Color("9FC0D6", 0.08f), -1); }
            void Land(Vector2 c, float rx, float ry, float ph) { for (int k = 5; k > 0; k--) DrawColoredPolygon(Blob(c, rx + k * 1.6f, ry + k * 1.6f, ph), new Color("4E86A6", 0.16f)); var p = Blob(c, rx, ry, ph); DrawColoredPolygon(p, new Color("66693F")); DrawPolyline([.. p, p[0]], new Color("0E0D0A"), 0.34f, true); for (int k = 1; k < 4; k++) { var q = Blob(c, rx * (1 - k * 0.24f), ry * (1 - k * 0.24f), ph + k * 0.2f); DrawColoredPolygon(q, new Color("9A8356", 0.22f)); DrawPolyline([.. q, q[0]], new Color("2E2616", 0.5f), -1); } }
            Land(new(-4, 62), 17, 44, 0.6f); Land(new(121, 31), 9, 8, 1.7f); Land(new(108, 47), 2.4f, 1.6f, 0.3f); Land(new(74, 27), 2.2f, 1.4f, 2.1f); Land(new(58, 66), 1.8f, 1.2f, 0.9f);
            var rng = new Random(8); for (int i = 0; i < 130; i++) { var p = new Vector2(rng.NextSingle() * 110 + 16, rng.NextSingle() * 96 - 6); DrawArc(p, 0.9f, MathF.PI * 1.15f, MathF.PI * 1.85f, 6, new Color("9FC0D6", 0.2f), 0.12f); }
        }
    }
    static Vector2 V(int[] p) => new(p[0], p[1]);
    public Vector2 At(string route, float t) { var p = S.Def.Route(route).Points.Select(V).ToArray(); float total = 0; for (int i = 1; i < p.Length; i++) total += p[i].DistanceTo(p[i - 1]); float d = Math.Clamp(t, 0, 1) * total; for (int i = 1; i < p.Length; i++) { float l = p[i].DistanceTo(p[i - 1]); if (d <= l) return p[i - 1].Lerp(p[i], l <= 0 ? 0 : d / l); d -= l; } return p[^1]; }
    Vector2 PosOf(IslandConvoy k) { if (k.InPort) return new Vector2(110, 38) + new Vector2(0, S.S.Convoys.Where(q => q.InPort).ToList().IndexOf(k) * 4); float t = (float)((k.Progress + (k.HoldUntil > S.Hour ? 0 : Host.SubHour * 1000)) / (double)S.Total(k)); return At(k.Route, k.Back ? 1 - t : t); }
    Vector2 Home => ToScreen(new(13, 60)); Vector2 Isl => ToScreen(new(120, 31));
    void Text(Vector2 p, string t, int size, Color c, bool bold = false) { var f = bold ? Ui.Bold : Ui.Body; int fs = Ui.Fs(size); float w = f.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X; DrawStringOutline(f, p - new Vector2(w / 2, 0), t, HorizontalAlignment.Left, -1, fs, 5, new Color(0.04f, 0.035f, 0.03f, 0.85f)); DrawString(f, p - new Vector2(w / 2, 0), t, HorizontalAlignment.Left, -1, fs, c); }
    void Tag(Vector2 p, string t, Color c) { int fs = Ui.Fs(12); float w = Ui.Bold.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X + 12; var r = new Rect2(p.X - w / 2, p.Y - fs * 0.85f, w, fs * 1.45f); DrawRect(r, Ui.Plate); DrawRect(r, c, false, 1.5f); Text(new(p.X, p.Y + fs * 0.24f), t, 12, c, true); }
    void Place(Vector2 p, string icon, string key, string name, string sub, Color c) { if (Host.Selected == key) DrawCircle(p, 27, new Color(Ui.Gold, 0.55f)); DrawArc(p, 25, 0, MathF.Tau, 40, c, 3, true); DrawTextureRect(Art.Of(icon == "anchor" ? Simulation.Rules.Bld.Port : Simulation.Rules.Bld.NavalBase, 76), new(p - new Vector2(38, 38), new(76, 76)), false); Text(p + new Vector2(0, 40), name, 16, Ui.Text, true); Text(p + new Vector2(0, 57), sub, 13, Ui.Gold); }
    public override void _Draw()
    {
        var s = S.S; Models.Clear(); foreach (var r in S.Def.Routes)
        {
            var pts = r.Points.Select(p => ToScreen(V(p))).ToArray(); bool sel = Host.Selected == "route:" + r.Id; int slow = S.StormSlow(r.Id); if (sel) DrawPolyline(pts, new Color(Ui.Gold, 0.55f), 11, true); for (int i = 1; i < pts.Length; i++) DrawDashedLine(pts[i - 1], pts[i], slow > 300 ? Ui.Bad : new Color(Ui.Text, 0.65f), 2, 8); if (r.Fog >= 500) for (int i = 0; i < 7; i++) DrawCircle(ToScreen(At(r.Id, 0.2f + i * 0.1f) + new Vector2(0, i % 2 * 3 - 1.5f)), 34 * Zoom / 10, new Color("AEBcc4", 0.15f));
            Tag(ToScreen(At(r.Id, r.Id == "direct" ? 0.36f : 0.5f)) + new Vector2(0, -20), $"{Host.RouteName(r.Id)}  {S.EtaNew(r.Id, S.Hour)} h", slow > 0 ? Ui.Bad : Ui.Text);
        }
        if (S.Forecast) { bool on = S.Hour >= S.Def.Storm.FromHour; var c = ToScreen(new(66, 60)); float rad = 17 * Zoom; DrawCircle(c, rad, new Color("0B141E", on ? 0.55f : 0.25f)); DrawArc(c, rad, 0, MathF.Tau, 64, on ? Ui.Bad : new Color(Ui.Text, 0.5f), 2, true); if (on) for (int i = 0; i < 40; i++) { float a = i * 2.4f, q = rad * MathF.Sqrt((i + 0.5f) / 40); var p = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * q; DrawLine(p, p + new Vector2(-4, 11), new Color(Ui.Text, 0.45f), 1.4f, true); } Tag(c + new Vector2(rad * 0.55f, rad * 0.62f), on ? App.T("isl.storm") : App.T("isl.storm_from_short", S.Clock.At(S.Def.Storm.FromHour).ToString("d. M. HH:00")), on ? Ui.Bad : Ui.Text); }
        if (s.AirMission != "rest") { var p = ToScreen(At(s.AirRoute, s.AirMission == "cover" ? 0.62f : 0.7f)); float a = (float)((S.Hour + Host.SubHour) * 0.5); var o = p + new Vector2(MathF.Cos(a) * 46, MathF.Sin(a) * 20); if (S.Daylight) { DrawArc(p, 46, 0, MathF.Tau, 40, new Color(Ui.Accent, 0.35f), 1.5f, true); Models.Add("air_naval", o, 34, new(-MathF.Sin(a), MathF.Cos(a) * 0.43f), Ui.Accent, Pose.Fly, 1, 1, 26); } }
        if (s.KnownHour >= 0) { var p = ToScreen(At(s.KnownRoute, s.KnownPosition / 1000f)); long age = S.Hour - s.KnownHour; float al = Math.Clamp(1 - age / 96f, 0.25f, 1); DrawArc(p, 18 + Math.Min(60, age) * 0.6f, 0, MathF.Tau, 40, new Color(Ui.Bad, al), 2, true); Models.Add("ship_HeavyCruiser", p + new Vector2(0, 8), 38, ToScreen(At(s.KnownRoute, s.KnownPosition / 1000f - 0.02f)) - ToScreen(At(s.KnownRoute, s.KnownPosition / 1000f + 0.02f)), Ui.Bad, Pose.March, al); Tag(p + new Vector2(0, 30), App.T("isl.raider_tag", age), Ui.Bad); }
        Place(Home, "anchor", "home:", App.T("isl.home"), App.T("isl.map_home", s.Ships.Count(x => x.Place == ShipPlace.Home), s.FreeEscorts), Ui.Accent); Place(Isl, "depot", "island:", App.T("isl.island"), App.T("isl.map_island", s.Delivered, S.Def.GoalPackages, s.BaseStock), s.BaseOperating ? Ui.Accent : Ui.Bad); if (s.Queue.Count > 0) Tag(Isl + new Vector2(0, -34), App.T("isl.map_queue", s.Queue.Count, S.QueueHours), s.Queue.Count > 2 ? Ui.Bad : Ui.Text);
        foreach (var k in s.Convoys) { var p = ToScreen(PosOf(k)); int n = S.Of(k).Count(); if (Host.Selected == "convoy:" + k.Id) DrawCircle(p, 24, new Color(Ui.Gold, 0.55f)); float here = S.Total(k) == 0 ? 0 : (float)(k.Progress / (double)S.Total(k)); if (k.Back) here = 1 - here; var way = k.InPort ? new Vector2(1, 0.3f) : (ToScreen(At(k.Route, here + 0.02f)) - ToScreen(At(k.Route, here - 0.02f))) * (k.Back ? -1 : 1); if (way.LengthSquared() < 0.01f) way = new(1, 0.3f); Models.Add("ship_Transport", p + new Vector2(0, 7), 32, way, k.Back ? Ui.Soft : Ui.Accent, Pose.March, 1, k.Id); if (k.Escorts > 0) Models.Add("ship_Destroyer", p + new Vector2(16, 24), 22, way, Ui.Accent, Pose.March, 1, k.Id + 5); Tag(p + new Vector2(0, -27), k.Escorts > 0 ? $"{n} + {k.Escorts}" : $"{n}", Ui.Text); if (k.HoldUntil > S.Hour) DrawTextureRect(Icons.Get("pause", 14, Ui.Bad), new(p + new Vector2(13, 5), new(14, 14)), false); }
        if (!S.Daylight) DrawRect(new(Vector2.Zero, Size), new Color(0.01f, 0.02f, 0.06f, 0.34f)); Models.Stage();
    }
    readonly HollowArmistice.Client.Map.Figures Models = new();
    public string Pick(Vector2 m)
    {
        foreach (var k in S.S.Convoys) if (ToScreen(PosOf(k)).DistanceTo(m) < 22) return "convoy:" + k.Id; if (Home.DistanceTo(m) < 30) return "home:"; if (Isl.DistanceTo(m) < 30) return "island:"; if (S.S.KnownHour >= 0 && ToScreen(At(S.S.KnownRoute, S.S.KnownPosition / 1000f)).DistanceTo(m) < 20) return "raider:";
        foreach (var r in S.Def.Routes) for (int i = 1; i < r.Points.Length; i++) if (Geometry2D.GetClosestPointToSegment(m, ToScreen(V(r.Points[i - 1])), ToScreen(V(r.Points[i]))).DistanceTo(m) < 14) return "route:" + r.Id; if (S.Forecast && ToScreen(new(66, 60)).DistanceTo(m) < 17 * Zoom) return "storm:"; return "";
    }
}

/// <summary>Fourteen days: unloading, waiting ships, storm forecast and planned departures.</summary>
public partial class IslandsTimeline : Control
{
    public IslandsScreen Host = null!;
    public override void _Draw()
    {
        var s = Host.S; int n = s.Def.DurationDays; float w = Size.X / n, h = Size.Y; int fs = Ui.Fs(11); for (int d = 1; d <= n; d++)
        {
            var r = new Rect2((d - 1) * w + 1, 0, w - 2, h - 4); bool past = d <= s.S.Days.Count; DrawRect(r, d == s.Day && !s.Finished ? Ui.Lit : past ? Ui.Deep : Ui.Plate); if (s.Hour >= s.Def.Storm.ForecastHour && (d - 1) * 24 < s.Def.Storm.FromHour + s.Def.Storm.Hours && d * 24 > s.Def.Storm.FromHour) DrawRect(new(r.Position.X, h - 12, r.Size.X, 8), new Color(Ui.Bad, 0.55f)); DrawRect(r, new Color(Ui.Text, 0.3f), false, 1);
            DrawString(Ui.Bold, new(r.Position.X + 6, fs + 4), s.Clock.At((d - 1) * 24).ToString("d. M."), HorizontalAlignment.Left, w - 8, fs, Ui.Text); if (past) { var q = s.S.Days[d - 1]; DrawString(Ui.Body, new(r.Position.X + 6, fs * 2 + 8), App.T("isl.tl_unloaded", q.Unloaded), HorizontalAlignment.Left, w - 8, fs, Ui.Soft); if (q.Waiting > 0) DrawString(Ui.Body, new(r.Position.X + 6, fs * 3 + 11), App.T("isl.tl_waiting", q.Waiting), HorizontalAlignment.Left, w - 8, fs, q.Waiting > 1 ? Ui.Bad : Ui.Soft); }
        }
        foreach (var p in s.S.Plans) { float x = p.Hour / 24f * w; DrawLine(new(x, 0), new(x, h), Ui.Accent, 2); DrawTextureRect(Icons.Get("ship", 14, Ui.Accent), new(x + 2, h - 30, 14, 14), false); } float now = (s.Hour + (float)Host.SubHour) / 24f * w; DrawLine(new(now, 0), new(now, h), Ui.Red, 2);
    }
}
