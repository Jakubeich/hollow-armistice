using System.Text.Json;
using System.Text.Json.Nodes;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

/// <summary>Operations with phases: wings of air phases, places of targets and conditions that start, stop and turn back a phase.</summary>
public class OperationTests
{
    static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
    static (WorldSim w, Country c) New(string tag = "CZE", string start = "1937") { var w = W.New(start, tag); w.CheckBalance = false; return (w, w.Tag(tag)!); }
    static Operation Plan(params Phase[] p) => new() { Id = -1, Name = "Zkouška", Phases = [.. p] };
    static Operation Save(WorldSim w, Country c, Operation o) { var r = w.Do(c.Tag, "operation", ("action", "save"), ("id", -1), ("data", JsonSerializer.Serialize(o, Fields))); Assert.True(r.Ok, r.Reason.Key); return w.S.Operations[^1]; }
    static CommandResult Approve(WorldSim w, Country c, Operation o) => w.Do(c.Tag, "operation", ("action", "approve"), ("id", o.Id));
    static Operation Run(WorldSim w, Country c, Operation o) { o = Save(w, c, o); var r = Approve(w, c, o); Assert.True(r.Ok, r.Reason.Key); return o; }
    static void Hours(WorldSim w, int n) { for (int i = 0; i < n; i++) w.Step(); }
    static int[] Fighters(WorldSim w, Country c, int n = 4) { var l = w.S.Wings.Where(a => a.Country == c.Id && a.Type == Good.Fighters).Take(n).ToList(); foreach (var a in l) { a.Planes = a.Ready = a.Crews = a.Max = 50; a.Mission = AirMission.Rest; w.Stock(a.Base, Good.Fuel) = 50_000_000; } return [.. l.Select(a => a.Id)]; }
    static Phase Air(int[] wings, PlaceKind place, int[] targets, int days = 2) => new() { Kind = "air", Units = wings, Place = place, Targets = targets, Start = [new() { Op = "hold_days", Value = days }] };
    static Phase Hold(WorldSim w, Country c, int days = 30) { var l = w.S.Divisions.Where(d => d.Country == c.Id && d.Mode == DivMode.Hold && d.Sector >= 0).Take(3).ToList(); foreach (var d in l) Fit(d, 100, 100); return new() { Kind = "hold", Units = [.. l.Select(d => d.Id)], Targets = [l[0].Sector], Start = [new() { Op = "hold_days", Value = days }] }; }
    static void Fit(Division d, int cohesion, int supply) { d.Cohesion = cohesion * 1000; d.Supply = supply * 10; }
    static void Fit(WorldSim w, Phase p, int cohesion, int supply) { foreach (int id in p.Units) Fit(w.DivById[id], cohesion, supply); }
    /// <summary>The world changes cohesion and supply by itself, so the wanted state is set before every hour.</summary>
    static void Keep(WorldSim w, Phase p, int cohesion, int supply, int hours) { for (int i = 0; i < hours; i++) { Fit(w, p, cohesion, supply); w.Step(); } }

    [Fact(DisplayName = "An air phase sends real wings over the chosen place and lasts until they have flown there long enough")]
    public void Wings_fly()
    {
        var (w, c) = New(); int praha = Array.FindIndex(w.Map.Regions, r => r.Cs == "Praha"); Assert.True(praha >= 0); var ids = Fighters(w, c); Assert.Equal(4, ids.Length);
        var o = Run(w, c, Plan(Air(ids, PlaceKind.Region, [praha]))); Hours(w, 2); Assert.Equal(OpState.Running, o.State);
        foreach (int id in ids) { var a = w.WingById[id]; Assert.Equal(AirMission.Superiority, a.Mission); Assert.Equal(w.Map.AirHub(praha), a.Target); Assert.False(a.SeaTarget); Assert.Equal(w.Map.AirZoneOf[praha], w.Map.AirZoneOf[a.Target]); }
        Hours(w, 30); Assert.Equal(OpState.Running, o.State); Assert.True(w.WingById[ids[0]].LastSorties > 0 || w.WingById[ids[0]].Limit == "air.weather"); Hours(w, 26); Assert.Equal(OpState.Done, o.State); Assert.True(o.Phases[0].Flown >= 48); Assert.Equal(AirMission.Superiority, w.WingById[ids[0]].Mission);
    }
    [Fact(DisplayName = "A region, a sector and a sea with the same number are three different places")]
    public void Places()
    {
        var (w, c) = New(); int praha = Array.FindIndex(w.Map.Regions, r => r.Cs == "Praha"), sector = w.Map.Regions[praha].Center; var a = w.WingById[Fighters(w, c, 1)[0]]; Assert.NotEqual(praha, w.Map.SectorRegion[praha]); int[] u = [a.Id];
        foreach (var p in new[] { Air(u, PlaceKind.Region, [praha]), Air(u, PlaceKind.Auto, [praha]), Air(u, PlaceKind.Sector, [sector]) }) { Assert.Equal((w.Map.AirHub(praha), false, ""), (w.Ops.Sortie(p, a).target, w.Ops.Sortie(p, a).sea, w.Ops.Sortie(p, a).why)); Assert.Equal(praha, w.Ops.RegionAt(p, p.Targets[0])); Assert.Equal(praha, w.Map.SectorRegion[w.Ops.SectorAt(p, p.Targets[0])]); }
        // conditions look at the same place: bad ground in Prague, good ground in the region that the number would name as a sector
        int wrong = w.Map.SectorRegion[praha]; w.S.Regions[praha].AirSide = c.Id; w.S.Regions[praha].AirCover = 800; w.S.Regions[wrong].AirSide = -1; var air = Air(u, PlaceKind.Region, [praha]); var k = new Condition { Op = "air_cover", Value = 50 }; air.Start.Add(k); Assert.Equal((true, 80), w.Ops.Test(new Operation { Country = c.Id, Phases = [air] }, air, k));
        // wrong numbers and wrong kinds of place are refused before approval
        string Why(Phase p) => Approve(w, c, Save(w, c, Plan(p))).Reason.Key; Assert.Equal("op.bad_target", Why(Air(u, PlaceKind.Region, [w.R]))); Assert.Equal("op.bad_target", Why(Air(u, PlaceKind.Sea, [w.Map.Seas.Length]))); Assert.Equal("op.no_target", Why(Air(u, PlaceKind.Region, []))); var hold = Hold(w, c); hold.Place = PlaceKind.Region; Assert.Equal("op.bad_target", Why(hold));
        var sea = Air(u, PlaceKind.Sea, [0]); sea.Abort.Add(new() { Op = "control" }); Assert.NotEqual("", Why(sea));
    }
    [Fact(DisplayName = "An operation over a sea sends naval aircraft to patrol it")]
    public void Sea()
    {
        var (w, c) = New("UKG"); var a = w.S.Wings.First(x => x.Country == c.Id && x.Type == Good.NavalPlanes); a.Planes = a.Ready = a.Crews = 50; w.Stock(a.Base, Good.Fuel) = 50_000_000; int z = Enumerable.Range(0, w.Map.Seas.Length).OrderBy(s => w.Map.DistRegionSea(a.Base, s)).First();
        Run(w, c, Plan(Air([a.Id], PlaceKind.Sea, [z]))); Hours(w, 2); Assert.Equal((AirMission.NavalPatrol, z, true), (a.Mission, a.Target, a.SeaTarget));
    }
    [Fact(DisplayName = "An air phase without usable wings is refused with the reason, and without fuel it never succeeds")]
    public void No_wings()
    {
        var (w, c) = New(); int home = c.Capital; string Why(int[] u, int region) => Approve(w, c, Save(w, c, Plan(Air(u, PlaceKind.Region, [region])))).Reason.Key; var ids = Fighters(w, c, 1); var a = w.WingById[ids[0]];
        Assert.Equal("op.no_wings", Why([], home)); Assert.Equal("op.no_wings", Why([w.S.Divisions.First(d => d.Country == c.Id).Id], home)); Assert.Equal("op.no_wings", Why([w.S.Wings.First(x => x.Country != c.Id).Id], home)); Assert.Equal("air.range", Why(ids, w.Tag("USA")!.Capital));
        var o = Run(w, c, Plan(Air(ids, PlaceKind.Region, [home], 1))); Assert.Equal("op.wing_busy", Why(ids, home));
        void Dry(int hours) { for (int i = 0; i < hours; i++) { foreach (int r in w.RegionsOf[c.Id]) w.Stock(r, Good.Fuel) = 0; w.Step(); } }
        Dry(24 * 4); Assert.Equal(OpState.Running, o.State); Assert.Equal("op.air_blocked", o.Blocked.Key); Assert.Equal("@air.fuel", o.Blocked.Args[1]); Assert.True(o.Phases[0].Flown < 24); Dry(24 * 13); Assert.Equal(OpState.Failed, o.State); Assert.Contains(o.Log, l => l.Text.Key == "op.air_blocked"); Assert.Equal(AirMission.Rest, a.Mission);
    }
    [Fact(DisplayName = "Wings of a cancelled operation rest, a wing that was given another mission keeps it")]
    public void Cancel()
    {
        var (w, c) = New(); var ids = Fighters(w, c, 2); var o = Run(w, c, Plan(Air(ids, PlaceKind.Region, [c.Capital]))); Hours(w, 2); var b = w.WingById[ids[1]]; b.Mission = AirMission.Training;
        Assert.True(w.Do(c.Tag, "operation", ("action", "cancel"), ("id", o.Id)).Ok); Assert.Equal(AirMission.Rest, w.WingById[ids[0]].Mission); Assert.Equal(AirMission.Training, b.Mission);
    }

    [Fact(DisplayName = "Ready troops do not retreat; they do when cohesion falls below the limit")]
    public void Retreat()
    {
        foreach (string cmp in new[] { "", "<" })
        {
            var (w, c) = New(); var p = Hold(w, c); p.Retreat.Add(new() { Op = "cohesion", Value = 30, Cmp = cmp }); var o = Run(w, c, Plan(p)); p = o.Phases[0]; Keep(w, p, 100, 100, 24); Assert.Equal(OpState.Running, o.State); Keep(w, p, 30, 100, 3); Assert.Equal(OpState.Running, o.State);
            Keep(w, p, 29, 100, 2); Assert.Equal(OpState.Failed, o.State); Assert.Contains(o.Log, l => l.Text.Key == "op.retreated"); var n = o.Log.First(l => l.Text.Key == "op.back_cohesion").Text; Assert.Equal("30 @opc.lt", n.Args[1] + " " + n.Args[2]); Assert.True(int.Parse(n.Args[0]) < 30);
        }
    }
    [Fact(DisplayName = "Retreat when cohesion falls below 30 % or supply stays below 50 % for six hours; a better hour starts the count again")]
    public void Lasting()
    {
        var (w, c) = New(); var p = Hold(w, c); p.Retreat = [new() { Op = "cohesion", Cmp = "<", Value = 30 }, new() { Op = "supply", Cmp = "<", Value = 50, Hours = 6 }]; var o = Run(w, c, Plan(p)); p = o.Phases[0]; var k = p.Retreat[1];
        Keep(w, p, 90, 90, 2); Assert.Equal(-1, k.Since); Keep(w, p, 90, 40, 5); Assert.True(k.Since >= 0); Assert.Equal(OpState.Running, o.State); Keep(w, p, 90, 90, 1); Assert.Equal(-1, k.Since);
        Keep(w, p, 90, 40, 6); Assert.Equal(OpState.Running, o.State); Keep(w, p, 90, 40, 1); Assert.Equal(OpState.Failed, o.State); Assert.Contains(o.Log, l => l.Text.Key == "op.back_supply");
        // the same for a start, and the player is told how long is still missing; a pause does not count
        (w, c) = New(); p = Hold(w, c); p.Start.Add(new() { Op = "supply", Value = 70, Hours = 12 }); o = Run(w, c, Plan(p)); p = o.Phases[0]; Keep(w, p, 90, 90, 5); Assert.Equal(OpState.Waiting, o.State); Assert.Equal("op.wait_hours @condn.supply 4 12", o.Blocked.Key + " " + string.Join(" ", o.Blocked.Args));
        w.Do(c.Tag, "operation", ("action", "pause"), ("id", o.Id)); Keep(w, p, 90, 90, 20); Assert.Equal(OpState.Paused, o.State); w.Do(c.Tag, "operation", ("action", "pause"), ("id", o.Id)); Keep(w, p, 90, 90, 12); Assert.Equal(0, p.State); Keep(w, p, 90, 90, 1); Assert.Equal(1, p.State);
    }
    [Theory(DisplayName = "Every comparison works on both sides of its limit")]
    [InlineData(">=", false, true, true)]
    [InlineData(">", false, false, true)]
    [InlineData("<=", true, true, false)]
    [InlineData("<", true, false, false)]
    [InlineData("=", false, true, false)]
    public void Comparisons(string cmp, bool under, bool same, bool over)
    {
        var (w, c) = New(); var p = Hold(w, c); var o = Plan(p); o.Country = c.Id; var k = new Condition { Op = "cohesion", Value = 50, Cmp = cmp }; p.Abort.Add(k); foreach (var (v, want) in new[] { (49, under), (50, same), (51, over) }) { Fit(w, p, v, 100); Assert.Equal((want, v), w.Ops.Test(o, p, k)); }
    }
    [Fact(DisplayName = "Without a chosen comparison a start wants enough and an end wants too little; time, losses and enemies the other way round")]
    public void Usual()
    {
        foreach (string op in new[] { "cohesion", "supply", "state", "weather", "air_cover", "sea_control", "stock_fuel", "stock_munitions" }) { Assert.Equal(">=", OperationSystem.Usual(op, true)); Assert.Equal("<", OperationSystem.Usual(op, false)); }
        foreach (string op in new[] { "days", "losses", "hold_days" }) Assert.Equal(">=", OperationSystem.Usual(op, false)); Assert.Equal("<=", OperationSystem.Usual("enemy_max", true)); Assert.Equal(">", OperationSystem.Usual("enemy_max", false));
    }
    [Fact(DisplayName = "No usual end condition stops a healthy phase at once, and those that always would are refused")]
    public void Ends()
    {
        foreach (string op in OperationSystem.ConditionOps) foreach (bool retreat in new[] { false, true })
            {
                var (w, c) = New(); var p = Hold(w, c); var k = new Condition { Op = op, Value = op switch { "losses" => 25, "days" or "hold_days" => 5, "air_cover" => -10, "enemy_max" => 3, "sea_control" => 0, "stock_fuel" or "stock_munitions" => 0, _ => 30 }, Arg = op == "after" ? "1938-01-01" : "", Cmp = op is "control" or "daylight" ? "!=" : "" }; if (op == "weather") k.Value = 1; (retreat ? p.Retreat : p.Abort).Add(k);
                var o = Save(w, c, Plan(p)); var r = Approve(w, c, o); if (OperationSystem.StartOnly(op)) { Assert.Equal("op.condition_end", r.Reason.Key); continue; }
                Assert.True(r.Ok, op + " " + r.Reason.Key); Keep(w, o.Phases[0], 100, 100, op == "daylight" ? 0 : 6); Assert.True(op == "daylight" || o.State == OpState.Running, op + " " + o.State);
            }
        // holding for a number of days may end a phase, but only after those days
        var (x, e) = New(); var q = Hold(x, e); q.Abort.Add(new() { Op = "hold_days", Value = 2 }); var z = Run(x, e, Plan(q)); Keep(x, z.Phases[0], 100, 100, 40); Assert.Equal(OpState.Running, z.State); Keep(x, z.Phases[0], 100, 100, 12); Assert.Equal(OpState.Failed, z.State);
    }
    [Fact(DisplayName = "Losses count the men of the whole operation, not one phase against all of them")]
    public void Losses()
    {
        var (w, c) = New(); var l = w.S.Divisions.Where(d => d.Country == c.Id && d.Mode == DivMode.Hold && d.Sector >= 0).Take(4).ToList(); Phase P(int i) => new() { Kind = "hold", Units = [l[i].Id, l[i + 1].Id], Targets = [l[i].Sector], Start = [new() { Op = "hold_days", Value = 9 }], Abort = [new() { Op = "losses", Value = 25 }] };
        var o = Run(w, c, Plan(P(0), P(2))); Hours(w, 6); Assert.Equal(OpState.Running, o.State); foreach (var d in l) d.Men = d.Men * 7 / 10; Hours(w, 1); Assert.Equal(OpState.Failed, o.State);
    }
    [Fact(DisplayName = "Wrong comparisons, times and dates are refused")]
    public void Refused()
    {
        var (w, c) = New(); string Why(Condition k, bool start = true) { var p = Hold(w, c); (start ? p.Start : p.Retreat).Add(k); return Approve(w, c, Save(w, c, Plan(p))).Reason.Key; }
        Assert.Equal("op.condition", Why(new() { Op = "supply", Cmp = "??" })); Assert.Equal("op.condition", Why(new() { Op = "daylight", Cmp = "<" })); Assert.Equal("op.condition", Why(new() { Op = "supply", Hours = -1 })); Assert.Equal("op.condition", Why(new() { Op = "supply", Hours = 999 })); Assert.Equal("op.condition_date", Why(new() { Op = "after", Arg = "zítra" }));
        var air = Air(Fighters(w, c, 1), PlaceKind.Region, [c.Capital]); air.Retreat.Add(new() { Op = "cohesion", Value = 30 }); Assert.Equal("op.condition_units", Approve(w, c, Save(w, c, Plan(air))).Reason.Key);
    }

    [Fact(DisplayName = "An operation goes on the same after saving, loading and replaying")]
    public void Saved()
    {
        var w = W.New("1937", "CZE"); var c = w.Tag("CZE")!; var ids = Fighters(w, c, 0).Concat(w.S.Wings.Where(a => a.Country == c.Id && a.Type == Good.Fighters).Take(3).Select(a => a.Id)).ToArray(); var p = Hold(w, c, 4); var air = Air(ids, PlaceKind.Region, [c.Capital], 1); p.Start.Add(new() { Op = "supply", Value = 10, Hours = 5 }); p.Retreat.Add(new() { Op = "supply", Value = 5, Hours = 6 });
        var o = Run(w, c, Plan(air, p)); Hours(w, 27); Assert.True(o.Phases[0].Flown > 0); var copy = new WorldSim(W.Content, Json.Clone(w.S)); Hours(w, 120); Hours(copy, 120); Assert.Equal(Json.Hash(w.S), Json.Hash(copy.S)); Assert.Equal(OpState.Done, copy.S.Operations.First(x => x.Id == o.Id).State);
    }
    [Fact(DisplayName = "A player in a shared game sees the places, wings and lasting conditions of the own operation, others see nothing")]
    public void Shared()
    {
        var (w, c) = New(); var p = Hold(w, c); p.Retreat.Add(new() { Op = "supply", Cmp = "<", Value = 50, Hours = 6 }); var ids = Fighters(w, c, 2); var air = Air(ids, PlaceKind.Region, [c.Capital]); var o = Run(w, c, Plan(p, air)); Keep(w, o.Phases[0], 100, 40, 3); Assert.True(o.Phases[0].Retreat[0].Since >= 0);
        var v = Session.Net.ViewSender.Apply(null, new Session.Net.ViewSender().Changes(PlayerView.For(w, c.Id))); Assert.Equal(JsonSerializer.Serialize(o, Json.State), JsonSerializer.Serialize(Assert.Single(v.Operations), Json.State));
        var guest = new WorldSim(W.Content, v) { CheckBalance = false }; var q = guest.S.Operations[0]; Assert.Equal("", guest.Ops.Validate(q)); Assert.Equal(w.Ops.Sortie(o.Phases[1], w.WingById[ids[0]]), guest.Ops.Sortie(q.Phases[1], guest.WingById[ids[0]])); Assert.Empty(PlayerView.For(w, w.Tag("GER")!.Id).Operations);
    }
    [Fact(DisplayName = "A saved operation from an older version opens; its air target is a region and its retreat no longer starts at once")]
    public void Older()
    {
        var (w, c) = New(); var ids = Fighters(w, c, 1); var p = Hold(w, c); p.Retreat.Add(new() { Op = "cohesion", Value = 70 }); Save(w, c, Plan(Air(ids, PlaceKind.Auto, [c.Capital], 1), p)); var node = JsonNode.Parse(Json.Bytes(w.S))!;
        foreach (var q in node["Operations"]![0]!["Phases"]!.AsArray()) { q!.AsObject().Remove("Place"); q.AsObject().Remove("Flown"); foreach (string l in new[] { "Start", "Abort", "Retreat" }) foreach (var k in q[l]!.AsArray()) foreach (string f in new[] { "Cmp", "Hours", "Since" }) k!.AsObject().Remove(f); }
        w = new WorldSim(W.Content, node.Deserialize<WorldState>(Json.State)!) { CheckBalance = false }; c = w.Tag("CZE")!; var o = w.S.Operations[0]; Assert.True(Approve(w, c, o).Ok); Hours(w, 2); Assert.Equal(w.Map.AirHub(c.Capital), w.WingById[ids[0]].Target); for (int i = 0; i < 40; i++) { Fit(w, o.Phases[1], 100, 100); w.Step(); } Assert.Equal(1, o.Current); Assert.Equal(OpState.Running, o.State);
    }
}
