using System.Text.Json.Serialization;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Simulation.Islands;

public sealed class SeaRoute { public string Id = ""; public int Hours, Fog; public int[][] Points = []; }
public sealed class StormDef { public int FromHour, Hours, ForecastHour, Damage; public SortedDictionary<string, int> Slow = []; }
public sealed class RaiderDef { public string Route = ""; public int Position, ReplanHours, TransitHours, Sight, Chance, RestHours; }
public sealed class IslandsDef
{
    public string Title = "", StartDate = ""; public int DurationDays, GoalPackages, GoalShips, ShipCapacity, PortDaily, Escorts, BaseUse, BaseStock, BaseGraceDays, RefitHours, RerouteHours;
    public string[] Ships = []; public List<SeaRoute> Routes = []; public StormDef Storm = new(); public RaiderDef Raider = new();
    public SeaRoute Route(string id) => Routes.Find(r => r.Id == id)!;
}

public enum ShipPlace { Home, Sea, Port, Sunk }
public sealed class IslandShip { public int Id; public string Name = ""; public int Hull = 100, Cargo, Trips; public ShipPlace Place; public long ReadyAt; public int Convoy = -1; }
public sealed class IslandConvoy
{
    public int Id; public string Route = ""; public bool Back; public long Progress; public int Escorts; public long HoldUntil, DepartHour, ArrivedHour = -1; public bool InPort;
}
public sealed class IslandPlan { public int Id; public long Hour; public string Route = ""; public int[] Ships = []; public int Escorts; }
public sealed class IslandReport { public long Hour; public string Route = ""; public int Escorts, Planes, Sunk = -1, Damaged = -1, RaiderDamage; public List<Msg> Causes = []; }
/// <summary>The raider knows only what it has seen itself.</summary>
public sealed class RaiderState { public string Route = "", Next = ""; public int Position, Direction = 1, Hull = 100; public long ArriveAt = -1, RestUntil = -1, PlannedAt = -1; public SortedDictionary<string, long> SeenAt = []; public SortedDictionary<string, long> PlanesAt = []; public Msg Reason = new("isl.ai.patrol"); }
public sealed class IslandDay { public int Day, Unloaded, Waiting, AtSea, BaseStock; }
public sealed class IslandsState
{
    public GameClock Clock = new(); public RngSet Rng = new(1941); public int NextId = 1; public List<IslandShip> Ships = []; public List<IslandConvoy> Convoys = []; public List<IslandPlan> Plans = []; public List<int> Queue = [];
    public int PortWork, Delivered, BaseStock, BaseDry, BaseDown, FreeEscorts; public bool BaseOperating = true, AutoReturn = true; public string AirMission = "recon", AirRoute = "direct"; public int AirCrews = 100;
    public RaiderState Raider = new(); public string KnownRoute = ""; public int KnownPosition; public long KnownHour = -1;
    public List<IslandReport> Reports = []; public List<IslandDay> Days = []; public int UnloadedToday; public List<TrainingLogEntry> Log = []; public List<Command> Applied = []; public long LastSequence; public bool Finished; public bool? Success;
}

/// <summary>Fourteen days of supplying an island: slow crossings, one quay with a daily limit, a forecast storm and a raider that hunts by its own sightings.</summary>
public sealed class IslandsSim : IScenarioSim
{
    public readonly IslandsDef Def; public IslandsState S;
    public string Kind => "islands"; public GameClock Clock => S.Clock; public bool Finished => S.Finished; public object StateObject => S;
    public IslandsSim(IslandsDef d) : this(d, new IslandsState { Clock = new(DateTime.ParseExact(d.StartDate, "yyyy-MM-dd", null)), BaseStock = d.BaseStock, FreeEscorts = d.Escorts })
    {
        for (int i = 0; i < d.Ships.Length; i++) S.Ships.Add(new() { Id = i, Name = d.Ships[i], Cargo = d.ShipCapacity }); S.Raider.Route = d.Raider.Route; S.Raider.Position = d.Raider.Position; Log(1, new("isl.log.start"), "island");
    }
    public IslandsSim(IslandsDef d, IslandsState s) { Def = d; S = s; }
    public long Hour => S.Clock.Hour; public int Day => (int)(Hour / 24) + 1; public long EndHour => Def.DurationDays * 24L;
    void Log(int level, Msg m, string focus = "") => S.Log.Add(new() { Hour = Hour, Level = level, Text = m, Focus = focus });
    public IEnumerable<IslandShip> Of(IslandConvoy c) => S.Ships.Where(x => x.Convoy == c.Id && x.Place != ShipPlace.Sunk);
    public bool Storm(string route, long hour) => hour >= Def.Storm.FromHour && hour < Def.Storm.FromHour + Def.Storm.Hours && Def.Storm.Slow.ContainsKey(route);
    public int StormSlow(string route) => Storm(route, Hour) ? Def.Storm.Slow[route] : 0;
    public bool Forecast => Hour >= Def.Storm.ForecastHour && Hour < Def.Storm.FromHour + Def.Storm.Hours;
    [JsonIgnore] public bool Daylight => GameClock.IsDay(S.Clock.Now, 58, 0);
    public int Returned => S.Ships.Count(x => x.Place == ShipPlace.Home); public int Alive => S.Ships.Count(x => x.Place != ShipPlace.Sunk);
    /// <summary>Hours until the last package now at the quay is on land.</summary>
    public int QueueHours => (S.Ships.Where(x => x.Place == ShipPlace.Port).Sum(x => x.Cargo) * 24 - S.PortWork + Def.PortDaily - 1) / Def.PortDaily;
    public long Total(IslandConvoy c) => Def.Route(c.Route).Hours * 1000L;
    /// <summary>Remaining hours of the crossing with the storm that is forecast.</summary>
    public int Eta(IslandConvoy c) { long p = c.Progress, t = Math.Max(Hour, c.HoldUntil), h = t; while (p < Total(c) && h - t < 400) { p += 1000 - (Storm(c.Route, h) ? Def.Storm.Slow[c.Route] : 0); h++; } return (int)(h - Hour); }
    public int EtaNew(string route, long depart) { long p = 0, h = depart, total = Def.Route(route).Hours * 1000L; while (p < total && h - depart < 400) { p += 1000 - (Storm(route, h) ? Def.Storm.Slow[route] : 0); h++; } return (int)(h - depart); }

    // ----------------------------------------------------------------- commands
    public CommandResult Submit(Command c)
    {
        if (S.Finished) return CommandResult.Fail("lhota.err.finished"); string e = Run(c); if (e != "") return CommandResult.Fail(e); c.ExecuteAtHour = Hour; c.Sequence = ++S.LastSequence; S.Applied.Add(c); return CommandResult.Success();
    }
    string Run(Command c)
    {
        switch (c.Type)
        {
            case "Depart": { var ids = c.Ints("ships"); long at = c.Long("hour", Hour); if (at > Hour) { var bad = Check(ids, c.Str("route"), c.Int("escorts"), true); if (bad != "") return bad; if (at >= EndHour) return "isl.err.late"; S.Plans.Add(new() { Id = S.NextId++, Hour = at, Route = c.Str("route"), Ships = ids, Escorts = c.Int("escorts") }); return ""; } var e = Check(ids, c.Str("route"), c.Int("escorts"), false); if (e != "") return e; Depart(ids, c.Str("route"), c.Int("escorts")); return ""; }
            case "CancelPlan": return S.Plans.RemoveAll(p => p.Id == c.Int("id")) > 0 ? "" : "isl.err.none";
            case "Reroute": { var k = Convoy(c); if (k == null || k.InPort) return "isl.err.none"; if (!Def.Routes.Any(r => r.Id == c.Str("route"))) return "isl.err.route"; if (k.Route == c.Str("route")) return "isl.err.same"; long total = Total(k); k.Progress = k.Progress * Def.Route(c.Str("route")).Hours / Def.Route(k.Route).Hours; _ = total; k.Route = c.Str("route"); k.HoldUntil = Math.Max(k.HoldUntil, Hour + (k.Progress == 0 ? 0 : Def.RerouteHours)); Log(1, new("isl.log.reroute", "@isl.route." + k.Route, Eta(k)), "convoy:" + k.Id); return ""; }
            case "Hold": { var k = Convoy(c); if (k == null || k.InPort) return "isl.err.none"; int h = c.Int("hours", 12); if (h is < 0 or > 72) return "isl.err.value"; k.HoldUntil = Hour + h; return ""; }
            case "Escort": { var k = Convoy(c); if (k == null) return "isl.err.none"; int want = c.Int("escorts"); if (want < 0 || want > Def.Escorts) return "isl.err.value"; if (want - k.Escorts > S.FreeEscorts) return "isl.err.escorts"; if (want > k.Escorts && !k.InPort) k.HoldUntil = Math.Max(k.HoldUntil, Hour + 6); S.FreeEscorts -= want - k.Escorts; k.Escorts = want; return ""; }
            case "Return": { var k = Convoy(c); if (k == null) return "isl.err.none"; if (!k.InPort) { if (k.Back) return "isl.err.same"; k.Progress = Total(k) - k.Progress; k.Back = true; return ""; } return SendBack(k, c.Bool("all")) ? "" : "isl.err.not_empty"; }
            case "AutoReturn": S.AutoReturn = c.Bool("on"); return "";
            case "Air": { if (c.Str("mission") is not ("recon" or "cover" or "rest")) return "isl.err.value"; if (!Def.Routes.Any(r => r.Id == c.Str("route"))) return "isl.err.route"; S.AirMission = c.Str("mission"); S.AirRoute = c.Str("route"); return ""; }
        }
        return "cmd.unknown";
    }
    IslandConvoy? Convoy(Command c) => S.Convoys.Find(k => k.Id == c.Int("convoy", -1));
    string Check(int[] ids, string route, int escorts, bool later)
    {
        if (!Def.Routes.Any(r => r.Id == route)) return "isl.err.route"; if (ids.Length == 0 || ids.Distinct().Count() != ids.Length || ids.Any(i => i < 0 || i >= S.Ships.Count || S.Ships[i].Place == ShipPlace.Sunk)) return "isl.err.ships"; if (escorts < 0 || escorts > Def.Escorts) return "isl.err.value";
        if (later) return ""; if (escorts > S.FreeEscorts) return "isl.err.escorts"; if (ids.Any(i => S.Ships[i].Place != ShipPlace.Home || S.Ships[i].ReadyAt > Hour)) return "isl.err.not_ready"; return "";
    }
    void Depart(int[] ids, string route, int escorts)
    {
        var k = new IslandConvoy { Id = S.NextId++, Route = route, Escorts = escorts, DepartHour = Hour }; S.FreeEscorts -= escorts; S.Convoys.Add(k); foreach (int i in ids) { var x = S.Ships[i]; x.Place = ShipPlace.Sea; x.Convoy = k.Id; } foreach (var p in S.Plans) p.Ships = p.Ships.Where(i => !ids.Contains(i) || p.Hour > Hour + 48).ToArray(); S.Plans.RemoveAll(p => p.Ships.Length == 0);
        Log(1, new("isl.log.depart", ids.Length, "@isl.route." + route, escorts), "convoy:" + k.Id);
    }
    /// <summary>Sends unloaded ships home; the others stay at the quay unless everything is recalled.</summary>
    bool SendBack(IslandConvoy k, bool all)
    {
        var go = Of(k).Where(x => all || x.Cargo == 0).ToList(); if (go.Count == 0) return false; var stay = Of(k).Except(go).ToList();
        if (stay.Count > 0) { var rest = new IslandConvoy { Id = S.NextId++, Route = k.Route, InPort = true, Progress = k.Progress, ArrivedHour = k.ArrivedHour, DepartHour = k.DepartHour }; S.Convoys.Add(rest); foreach (var x in stay) x.Convoy = rest.Id; }
        foreach (var x in go) { x.Place = ShipPlace.Sea; S.Queue.Remove(x.Id); } k.InPort = false; k.Back = true; k.Progress = 0; k.HoldUntil = Hour; Log(0, new("isl.log.back", go.Count, "@isl.route." + k.Route), "convoy:" + k.Id); return true;
    }

    // ----------------------------------------------------------------- one hour
    public void Step()
    {
        if (S.Finished) return; S.Clock.Hour++;
        foreach (var p in S.Plans.Where(p => p.Hour <= Hour).ToList()) { string e = Check(p.Ships, p.Route, p.Escorts, false); if (e == "") { S.Plans.Remove(p); Depart(p.Ships, p.Route, p.Escorts); } else if (Hour - p.Hour >= 24) { S.Plans.Remove(p); Log(2, new("isl.log.plan_dropped", "@" + e), "home"); } else if (Hour == p.Hour) Log(1, new("isl.log.plan_waits", "@" + e), "home"); }
        if (Hour == Def.Storm.ForecastHour) Log(2, new("isl.log.forecast", S.Clock.At(Def.Storm.FromHour).ToString("d. M. HH:00"), S.Clock.At(Def.Storm.FromHour + Def.Storm.Hours).ToString("d. M. HH:00")), "storm"); if (Hour == Def.Storm.FromHour) Log(3, new("isl.log.storm"), "storm"); if (Hour == Def.Storm.FromHour + Def.Storm.Hours) Log(1, new("isl.log.storm_over"), "storm");
        Sail(); Quay(); Air(); Raider(); if (S.Clock.HourOfDay == 6) Base(); if (S.Clock.HourOfDay == 0) { S.Days.Add(new() { Day = (int)(Hour / 24), Unloaded = S.UnloadedToday, Waiting = S.Ships.Count(x => x.Place == ShipPlace.Port && x.Cargo > 0), AtSea = S.Ships.Count(x => x.Place == ShipPlace.Sea), BaseStock = S.BaseStock }); S.UnloadedToday = 0; }
        S.Convoys.RemoveAll(k => !Of(k).Any() && Free(k)); if (Hour >= EndHour || S.Delivered >= Def.GoalPackages && S.Ships.All(x => x.Place is ShipPlace.Home or ShipPlace.Sunk) || Alive < Def.GoalShips) End();
    }
    bool Free(IslandConvoy k) { S.FreeEscorts += k.Escorts; k.Escorts = 0; return true; }
    void Sail()
    {
        foreach (var k in S.Convoys.Where(k => !k.InPort).ToList())
        {
            int slow = StormSlow(k.Route); if (slow > 0) foreach (var x in Of(k).ToList()) if (S.Rng.Weather.Next(1000) < Def.Storm.Damage * slow / 650) { x.Hull -= 6; if (x.Hull <= 0) Sink(x, new("isl.log.foundered", x.Name)); }
            if (Hour <= k.HoldUntil) continue; int weak = Of(k).Any() ? Of(k).Min(x => x.Hull) : 100; k.Progress += (1000 - slow) * (weak < 50 ? 850 : 1000) / 1000; if (k.Progress < Total(k)) continue;
            if (k.Back) { foreach (var x in Of(k).ToList()) { x.Place = ShipPlace.Home; x.Convoy = -1; x.Trips++; x.ReadyAt = Hour + Def.RefitHours + (100 - x.Hull) / 5; x.Cargo = Def.ShipCapacity; x.Hull = Math.Min(100, x.Hull + 40); } Log(1, new("isl.log.home", "@isl.route." + k.Route), "home"); }
            else { k.InPort = true; k.ArrivedHour = Hour; k.Progress = 0; foreach (var x in Of(k)) { x.Place = ShipPlace.Port; S.Queue.Add(x.Id); } Log(S.Queue.Count > 2 ? 2 : 1, new(S.Queue.Count > 2 ? "isl.log.arrived_queue" : "isl.log.arrived", Of(k).Count(), QueueHours), "island"); }
        }
    }
    void Quay()
    {
        if (S.Queue.Count == 0) { S.PortWork = 0; return; } S.PortWork += Def.PortDaily;
        while (S.PortWork >= 24 && S.Queue.Count > 0) { S.PortWork -= 24; var x = S.Ships[S.Queue[0]]; x.Cargo--; S.Delivered++; S.UnloadedToday++; S.BaseStock++; if (x.Cargo > 0) continue; S.Queue.RemoveAt(0); if (S.AutoReturn) { var k = S.Convoys.Find(q => q.Id == x.Convoy)!; if (Of(k).All(q => q.Cargo == 0)) SendBack(k, false); } }
        if (S.Delivered >= Def.GoalPackages && !S.Log.Any(l => l.Text.Key == "isl.log.goal")) Log(4, new("isl.log.goal", S.Delivered), "island");
    }
    void Base()
    {
        if (S.BaseStock >= Def.BaseUse) { S.BaseStock -= Def.BaseUse; S.BaseDry = 0; if (!S.BaseOperating) { S.BaseOperating = true; Log(2, new("isl.log.base_up"), "island"); } }
        else { S.BaseDry++; Log(3, new("isl.log.base_dry", S.BaseDry), "island"); if (S.BaseDry >= Def.BaseGraceDays && S.BaseOperating) { S.BaseOperating = false; Log(4, new("isl.log.base_down"), "island"); } }
        if (!S.BaseOperating) S.BaseDown++;
    }
    public int Planes(string route) => S.AirMission == "cover" && S.AirRoute == route && Daylight && StormSlow(route) < 300 && S.BaseOperating && S.AirCrews > 20 ? 1 : 0;
    void Air()
    {
        bool fly = Daylight && S.BaseOperating && StormSlow(S.AirRoute) < 300; if (S.AirMission == "rest" || !fly) { S.AirCrews = Math.Min(100, S.AirCrews + (S.AirMission == "rest" ? 3 : 2)); return; }
        if (S.AirCrews <= 20) return; S.AirCrews -= 3; if (Hour % 6 != 0) return; var r = S.Raider; if (r.Route == S.AirRoute && r.ArriveAt < 0) r.PlanesAt[r.Route] = Hour;
        int p = (S.AirMission == "recon" ? 800 : 450) * (1000 - Def.Route(S.AirRoute).Fog / 2) / 1000; if (r.Route == S.AirRoute && r.ArriveAt < 0 && S.Rng.Misc.Next(1000) < p) Spot("isl.log.spotted");
    }
    void Spot(string key) { bool fresh = S.KnownHour < 0 || S.KnownRoute != S.Raider.Route || Hour - S.KnownHour > 12; S.KnownRoute = S.Raider.Route; S.KnownPosition = S.Raider.Position; S.KnownHour = Hour; if (fresh) Log(3, new(key, "@isl.route." + S.KnownRoute), "raider"); }
    int PositionOf(IslandConvoy k) { int p = (int)(k.Progress * 1000 / Total(k)); return k.Back ? 1000 - p : p; }
    public int Position(IslandConvoy k) => PositionOf(k);

    /// <summary>Observe, compare the lanes by own sightings, move, attack, withdraw when damaged.</summary>
    void Raider()
    {
        var r = S.Raider; var d = Def.Raider; if (r.Hull <= 0) return;
        if (r.ArriveAt >= 0) { if (Hour < r.ArriveAt) return; r.Route = r.Next; r.ArriveAt = -1; r.Position = 300 + S.Rng.Ai.Next(400); }
        if (Hour < r.RestUntil) { if (Hour % 12 == 0) r.Hull = Math.Min(100, r.Hull + 2); return; }
        if (Hour - r.PlannedAt >= d.ReplanHours) Plan(); if (r.ArriveAt >= 0) return;
        r.Position += r.Direction * 22; if (r.Position is < 180 or > 860) { r.Direction = -r.Direction; r.Position = Math.Clamp(r.Position, 180, 860); }
        var near = S.Convoys.Where(k => !k.InPort && k.Route == r.Route && Math.Abs(PositionOf(k) - r.Position) < d.Sight && Hour > k.HoldUntil - 6 && Of(k).Any()).OrderBy(k => Math.Abs(PositionOf(k) - r.Position)).ThenBy(k => k.Id).FirstOrDefault(); if (near == null) return;
        int see = d.Chance * (1000 - Def.Route(r.Route).Fog / 2) / 1000 * (Daylight ? 1000 : 600) / 1000 * (850 + 75 * Of(near).Count()) / 1000 * (1000 - StormSlow(r.Route) / 2) / 1000; if (S.Rng.Ai.Next(1000) >= see) return; r.SeenAt[r.Route] = Hour; Fight(near);
    }
    void Plan()
    {
        var r = S.Raider; r.PlannedAt = Hour; string best = r.Route; int top = int.MinValue; foreach (var q in Def.Routes) { long seen = r.SeenAt.TryGetValue(q.Id, out long h) ? Math.Max(0, 600 - (Hour - h) * 5) : 0; long planes = r.PlanesAt.TryGetValue(q.Id, out long a) ? Math.Max(0, 350 - (Hour - a) * 8) : 0; long unseen = r.SeenAt.ContainsKey(q.Id) || q.Id == r.Route ? 0 : Math.Min(260, 120); int v = (int)(300 + seen + unseen - planes) - q.Fog / 5 - (Storm(q.Id, Hour + 6) ? 300 : 0) + S.Rng.Ai.Next(200) + (q.Id == r.Route ? 90 : 0); if (v > top) { top = v; best = q.Id; } }
        r.Reason = best == r.Route ? new("isl.ai.patrol") : r.SeenAt.ContainsKey(best) ? new("isl.ai.seen") : new("isl.ai.search"); if (best != r.Route) { r.Next = best; r.ArriveAt = Hour + Def.Raider.TransitHours; }
    }
    void Fight(IslandConvoy k)
    {
        var r = S.Raider; int air = Planes(k.Route); var ships = Of(k).ToList(); var rep = new IslandReport { Hour = Hour, Route = k.Route, Escorts = k.Escorts, Planes = air }; int sink = Math.Clamp(620 - 240 * k.Escorts - 170 * air - (100 - r.Hull) * 3, 30, 800), roll = S.Rng.Combat.Next(1000); var hit = ships[S.Rng.Combat.Next(ships.Count)];
        rep.RaiderDamage = S.Rng.Combat.Range(2, 8) + k.Escorts * S.Rng.Combat.Range(8, 16) + air * S.Rng.Combat.Range(8, 18); r.Hull = Math.Max(0, r.Hull - rep.RaiderDamage);
        if (k.Escorts == 0) rep.Causes.Add(new("isl.why.no_escort")); else rep.Causes.Add(new("isl.why.escort", k.Escorts)); if (air > 0) rep.Causes.Add(new("isl.why.planes")); else rep.Causes.Add(new(Daylight ? "isl.why.no_planes" : "isl.why.night")); rep.Causes.Add(new(Def.Route(k.Route).Fog >= 500 ? "isl.why.fog" : "isl.why.clear")); if (ships.Count > 2) rep.Causes.Insert(1, new("isl.why.size", ships.Count));
        if (roll < sink) { rep.Sunk = hit.Id; Sink(hit, new("isl.log.sunk", hit.Name, "@isl.route." + k.Route)); } else if (roll < sink + 260) { rep.Damaged = hit.Id; hit.Hull = Math.Max(10, hit.Hull - S.Rng.Combat.Range(25, 45)); Log(3, new("isl.log.damaged", hit.Name), "convoy:" + k.Id); } else Log(2, new("isl.log.repelled", "@isl.route." + k.Route), "convoy:" + k.Id);
        S.Reports.Add(rep); Spot("isl.log.contact"); r.RestUntil = Hour + Def.Raider.RestHours + (r.Hull < 45 ? 60 : 0); r.Reason = new(r.Hull < 45 ? "isl.ai.repair" : "isl.ai.breaks_off"); if (r.Hull <= 0) Log(4, new("isl.log.raider_sunk"), "raider");
    }
    void Sink(IslandShip x, Msg m) { x.Place = ShipPlace.Sunk; x.Hull = 0; x.Cargo = 0; x.Convoy = -1; S.Queue.Remove(x.Id); Log(4, m, "home"); }
    void End()
    {
        S.Finished = true; S.Success = S.Delivered >= Def.GoalPackages && Returned >= Def.GoalShips && S.BaseOperating; Log(4, new(S.Success == true ? "isl.log.win" : "isl.log.lose", S.Delivered, Returned), "island");
    }
    public IslandsSim Clone() => new(Def, Json.Clone(S));
    /// <summary>Runs a copy, so that two plans can be compared without touching the game. The copy leaves the raider out: its real place and plans are secret.</summary>
    public IslandsSim Preview(int days, params Command[] cmds) { var c = Clone(); c.S.Raider.Hull = 0; c.S.Rng = new(7); foreach (var x in cmds) c.Submit(new Command { Type = x.Type, Payload = new(x.Payload) }); for (int i = 0; i < days * 24 && !c.Finished; i++) c.Step(); return c; }
}
