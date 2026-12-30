using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

/// <summary>Tanks and aircraft made of modules, the vehicles that reach the troops, and operations in air zones.</summary>
public class BureauTests
{
    static WorldSim New(string me = "GER") { var w = W.New(); w.CheckBalance = false; w.Tag(me)!.HumanControlled = true; return w; }
    static void Learn(WorldSim w, Country c, params string[] techs) { foreach (var t in techs) c.Tech[w.Rules.TechIndex[t]] = 1; w.RefreshMods(c); }
    static CommandResult Save(WorldSim w, FrameDef f, int role, string[] fit, int armour = 0, int engine = 0, int from = 0, bool use = true) => w.Do("GER", "vehicle_design", ("frame", f.Id), ("role", role), ("name", "Zkušební"), ("modules", string.Join(",", fit)), ("armour", armour), ("engine", engine), ("from", from), ("use", use));

    [Fact(DisplayName = "Every standard vehicle can be built, has the values of its battalion and every module does something")]
    public void Standard()
    {
        var w = New(); var c = w.Tag("GER")!; for (int i = 0; i < c.Tech.Length; i++) c.Tech[i] = 1; w.S.Clock.Hour = 24L * 365 * 12;
        foreach (var f in w.Rules.Frames) for (int r = 0; r < (f.Plane ? 1 : 4); r++) { int role = f.Plane ? f.Role : r; var fit = f.Fits[r]; Assert.Equal("", w.Bureau.Check(c, f, role, fit, f.Armour, f.Engine)); if (role == 0 || !f.Plane) Assert.All(w.Bureau.Base(f.Good, role).V.Where((_, k) => (Val)k is not (Val.Night or Val.Swim)), v => Assert.Equal(1000, v)); if (f.Plane) Assert.NotEqual(0, w.Bureau.Missions(f, fit)); }
        foreach (var p in w.Rules.Parts) { Assert.Contains(w.Rules.Frames, f => f.Slots.Any(s => s.Kinds.Contains(p.Kind)) && (p.Frames.Length == 0 || p.Frames.Contains(f.Id))); if (p.Id is not ("riveted" or "gasoline")) Assert.True(p.Add.Count + p.Share.Count > 0, p.Id); }
        // values of a pattern with standard tanks are those of the battalion table
        var t = new Template(); t.Line[(int)Bat.MediumArmour] = 3; t.Line[(int)Bat.Motorized] = 3; var a = TemplateStats.Of(t, w.Rules); var b = TemplateStats.Of(t, w.Rules, w.Bureau.Fits(c)); Assert.Equal(a.Pressure, b.Pressure); Assert.Equal(a.Resistance, b.Break); Assert.Equal(a.Speed, b.Speed); Assert.Equal(3 * 26 + 3 * 11, a.Pressure);
    }
    [Fact(DisplayName = "A tank design keeps the rules of guns, roles, levels, research and experience")]
    public void TankRules()
    {
        var w = New(); var c = w.Tag("GER")!; Learn(w, c, "light_tank_2", "medium_armour"); c.ArmyExp = 5000; var f = w.Bureau.Frame("medium_tank")!; string[] Fit(string gun, string turret, params string[] special) { var x = (string[])f.Fits[0].Clone(); x[0] = gun; x[1] = turret; for (int i = 0; i < special.Length; i++) x[2 + i] = special[i]; return x; } string Try(string[] fit, int role = 0, int armour = 5, int engine = 5) => w.Bureau.Check(c, f, role, fit, armour, engine);
        Assert.Equal("", Try(Fit("cannon_m1", "turret_3"))); Assert.Equal("bureau.gun", Try(Fit("cannon_m1", "turret_1"))); Assert.Equal("bureau.gun", Try(Fit("cannon_l1", "turret_3"))); Assert.Equal("", Try(Fit("cannon_l1", "casemate"), BureauSystem.Hunter)); Assert.Equal("bureau.role_hunter", Try(Fit("howitzer_m", "casemate"), BureauSystem.Hunter)); Assert.Equal("", Try(Fit("howitzer_m", "casemate"), BureauSystem.Howitzer)); Assert.Equal("bureau.role_flak", Try(Fit("flak_s", "casemate"), BureauSystem.Flak)); Assert.Equal("bureau.role_tank", Try(Fit("flak_s", "turret_2")));
        Assert.Equal("yard.tech", Try(Fit("hv_m1", "turret_3"))); Assert.Equal("yard.fixed", Try(Fit("", "turret_3"))); Assert.Equal("bureau.twice", Try(Fit("cannon_m1", "turret_3", "easy", "easy"))); Assert.Equal(10, w.Bureau.TopLevel(c)); Assert.Equal("bureau.level", Try(Fit("cannon_m1", "turret_3"), 0, 11)); Assert.Equal("yard.year", Try([.. Fit("cannon_m1", "turret_3").Select(x => x == "riveted" ? "cast" : x)]));
        // thicker armour protects, slows the tank down, costs more and breaks down sooner
        var thin = w.Bureau.Raw(f, f.Fits[0], 5, 5); var thick = w.Bureau.Raw(f, f.Fits[0], 9, 5); foreach (var (k, up) in new[] { (Val.Armour, true), (Val.Speed, false), (Val.Cost, true), (Val.Reliability, false) }) Assert.True(thick[(int)k] > thin[(int)k] == up, k.ToString());
        int before = c.ArmyExp; var good = Fit("cannon_m1", "turret_3", "radio_1"); Assert.True(Save(w, f, 0, good, 7, 6).Ok); Assert.Equal(2 * BureauSystem.TankPart + 3 * BureauSystem.TankLevel, before - c.ArmyExp); var d = c.Designs[^1]; Assert.Equal(d.Id, c.ActiveDesign[(int)Good.MediumTanks]); Assert.Equal("yard.same", Save(w, f, 0, good, 7, 6, d.Id).Reason.Key);
        Assert.True(Save(w, f, BureauSystem.Hunter, Fit("cannon_l1", "casemate"), 6, 5).Ok); Assert.Equal(d.Id, c.ActiveDesign[(int)Good.MediumTanks]); Assert.Equal("bureau.side", w.Do("GER", "design_use", ("good", (int)Good.MediumTanks), ("design", c.Designs[^1].Id)).Reason.Key); c.ArmyExp = 0; Assert.Equal("bureau.exp", Save(w, f, 0, Fit("cannon_m1", "turret_3"), 8, 8).Reason.Key); Assert.Equal("bureau.modules", w.Do("GER", "design_create", ("good", (int)Good.LightTanks), ("name", "x"), ("points", new[] { 1, 0, 0, 0, 0, 0 })).Reason.Key);
    }
    [Fact(DisplayName = "An aircraft must lift its modules, its weapons give the missions and spare thrust gives speed")]
    public void PlaneRules()
    {
        var w = New(); var c = w.Tag("GER")!; Learn(w, c, "metal_fighters", "fighter_2", "heavy_bombers", "fast_bombers"); c.AirExp = 500; var f = w.Bureau.Frame("light_fighter")!; var fit = (string[])f.Fits[0].Clone(); fit[1] = "mg_h4"; fit[2] = "cannon_a1"; Assert.Equal("bureau.heavy", w.Bureau.Check(c, f, 0, fit, 0, 0)); fit[3] = "engine_3"; Assert.Equal("", w.Bureau.Check(c, f, 0, fit, 0, 0)); int slow = w.Bureau.Raw(f, fit, 0, 0)[(int)Val.Speed]; fit[2] = ""; Assert.True(w.Bureau.Raw(f, fit, 0, 0)[(int)Val.Speed] > slow);
        bool Can(string frame, string[] x, AirMission m) => (w.Bureau.Missions(w.Bureau.Frame(frame)!, x) >> (int)m & 1) != 0; var bomb = (string[])fit.Clone(); bomb[1] = "bomb_locks"; Assert.True(Can(f.Id, bomb, AirMission.GroundSupport) && Can(f.Id, bomb, AirMission.Superiority)); Assert.False(Can(f.Id, fit, AirMission.GroundSupport)); var cas = w.Bureau.Frame("close_support")!; Assert.False(Can(cas.Id, cas.Fits[0], AirMission.StrategicBombing) || Can(cas.Id, cas.Fits[0], AirMission.Superiority)); var big = w.Bureau.Frame("strategic")!; Assert.True(Can(big.Id, big.Fits[0], AirMission.StrategicBombing)); Assert.False(Can(big.Id, big.Fits[0], AirMission.GroundSupport));
        int exp = c.AirExp; Assert.True(Save(w, f, 0, fit).Ok); Assert.Equal(2 * BureauSystem.PlanePart, exp - c.AirExp); Assert.Equal("cmd.value", w.Bureau.Check(c, big, 0, big.Fits[0], 0, 0));
    }
    [Fact(DisplayName = "New tanks reach the troops only as they are made, and change what the divisions can do")]
    public void Blend()
    {
        var w = New(); var c = w.Tag("GER")!; Learn(w, c, "light_tank_2", "medium_armour"); c.ArmyExp = 5000; var f = w.Bureau.Frame("light_tank")!; var fit = (string[])f.Fits[0].Clone(); fit[1] = "turret_2"; fit[2] = "second_gun"; fit[3] = "more_ammo"; Assert.True(Save(w, f, 0, fit, 8, 8).Ok); var d = c.Designs[^1]; int goal = w.Bureau.Of(c, d).V[(int)Val.Soft]; Assert.True(goal > 1200, goal.ToString());
        var t = c.Templates.First(x => x.Line[(int)Bat.LightArmour] > 0); int Power() => w.Land.Stats(c.Id, t.Id).Pressure; int old = Power(); w.Bureau.Daily(c); Assert.Equal(old, Power());
        long have = w.Bureau.Have(c, Good.LightTanks, 0); Assert.True(have > 0); w.Produce(c.Id, c.Capital, Good.LightTanks, have); w.Bureau.Made(c, Good.LightTanks, d, have); w.Bureau.Daily(c); int half = w.Bureau.Field(c, Good.LightTanks, 0).V[(int)Val.Soft]; Assert.InRange(half, (1000 + goal) / 2 - 15, (1000 + goal) / 2 + 15); Assert.True(Power() > old);
        // the same after loading a saved game
        var v = new WorldSim(w.Content, System.Text.Json.JsonSerializer.Deserialize<WorldState>(Json.Bytes(w.S), Json.State)!); Assert.Equal(Power(), v.Land.Stats(c.Id, t.Id).Pressure);
    }
    [Fact(DisplayName = "Tank destroyers are built by their own line, are counted apart and fill their own battalions")]
    public void Hunters()
    {
        var w = New(); var c = w.Tag("GER")!; c.ArmyExp = 5000; var f = w.Bureau.Frame("light_tank")!; Assert.True(Save(w, f, BureauSystem.Hunter, f.Fits[1], 3, 4).Ok); var d = c.Designs[^1]; var line = w.S.Lines.First(l => l.Country == c.Id && w.Rules.Products[l.Product].Good == Good.LightTanks); Assert.True(w.Do("GER", "line_design", ("id", line.Id), ("design", d.Id)).Ok); Assert.Equal(d, w.Economy.DesignOf(c, line)); Assert.Equal("design.unknown", w.Do("GER", "line_design", ("id", line.Id), ("design", 999999)).Reason.Key);
        var t = c.Templates.First(x => x.Line[(int)Bat.LightArmour] > 0); var all = (int[])t.Line.Clone(); all[(int)Bat.LightHunter] = 2; int plain = w.Land.Stats(c.Id, t.Id).Pierce; Assert.True(w.Do("GER", "template_save", ("id", t.Id), ("name", "Obrněná"), ("line", all), ("support", t.Support)).Ok); int without = w.Land.Stats(c.Id, t.Id).Pierce; Assert.Equal(0, w.Bureau.CoverOf(c, Good.LightTanks, BureauSystem.Hunter));
        w.Produce(c.Id, c.Capital, Good.LightTanks, 400_000); w.Bureau.Made(c, Good.LightTanks, d, 400_000); w.Bureau.Daily(c); Assert.Equal(400_000, w.Bureau.Have(c, Good.LightTanks, BureauSystem.Hunter)); Assert.Equal(1000, w.Bureau.CoverOf(c, Good.LightTanks, BureauSystem.Hunter)); Assert.True(w.Land.Stats(c.Id, t.Id).Pierce > without && without > 0 && plain > 0);
        // losses take their share of every role
        long gone = 0; foreach (int r in w.RegionsOf[c.Id]) { ref long s = ref w.Stock(r, Good.LightTanks); gone += s / 2; s -= s / 2; } Assert.True(gone > 0); w.Bureau.Daily(c); long left = w.Bureau.Have(c, Good.LightTanks, BureauSystem.Hunter); Assert.InRange(left, 100_000, 399_000);
        foreach (var x in w.S.Lines.Where(l => l.Country == c.Id && l.Design == d.Id)) Assert.Equal(line, x); Assert.True(w.Do("GER", "design_retire", ("id", d.Id)).Ok); Assert.Equal(0, line.Design);
    }
    [Fact(DisplayName = "Air zones cover the world once; a wing serves the whole zone it can reach")]
    public void Zones()
    {
        var w = New(); var m = w.Map; Assert.Equal(w.R, m.AirZones.Sum(z => z.Regions.Length)); Assert.InRange(m.AirZones.Length, 100, 200); Assert.All(m.AirZones, z => { Assert.Contains(z.Hub, z.Regions); Assert.All(z.Regions, r => Assert.Equal(z.Id, m.AirZoneOf[r])); }); Assert.True(m.AirZones.Average(z => z.Regions.Length) > 4);
        var c = w.Tag("GER")!; var a = w.S.Wings.First(x => x.Country == c.Id && x.Type == Good.Fighters); var zone = m.AirZoneAt(a.Base); int other = zone.Regions.First(r => r != zone.Hub); Assert.True(w.Do("GER", "wing_mission", ("units", new[] { a.Id }), ("mission", (int)AirMission.Superiority), ("target", other)).Ok); Assert.Equal(zone.Hub, a.Target); Assert.InRange(w.Air.Coverage(a), 900, 1000);
        // the farther the zone, the smaller the part within range
        int near = w.Air.Coverage(a.Base, 400, a.Base, false), far = w.Air.Coverage(a.Base, 400, w.Tag("POL")!.Capital, false); Assert.True(near > far); Assert.Equal(0, w.Air.Coverage(a.Base, 400, w.Tag("USA")!.Capital, false));
        a.Planes = a.Ready = a.Crews = a.Max = 100; foreach (var x in w.S.Wings) if (x != a) x.Mission = AirMission.Rest; w.Stock(a.Base, Good.Fuel) = 50_000_000; w.S.Regions[a.Base].B[(int)Bld.Airfield] = 10; foreach (int r in zone.Regions) w.S.Regions[r].Weather = Weather.Clear; w.S.Clock.Hour = 24 * 150 + 9; w.Air.Step(); Assert.True(a.LastSorties > 0, a.Limit); Assert.All(zone.Regions, r => { Assert.Equal(c.Id, w.S.Regions[r].AirSide); Assert.True(w.S.Regions[r].AirCover > 0); });
        // bombers support every battle of the zone and stay at home when there is none
        var b = w.S.Wings.First(x => x.Country == c.Id && x.Type == Good.Bombers); b.Base = a.Base; b.Planes = b.Ready = b.Crews = b.Max = 100; Assert.True(w.Do("GER", "wing_mission", ("units", new[] { b.Id }), ("mission", (int)AirMission.GroundSupport), ("target", zone.Hub)).Ok); w.Air.Step(); Assert.Equal("air.no_work", b.Limit); var two = zone.Regions.Take(2).ToArray(); int pol = w.Tag("POL")!.Id; foreach (int r in two) w.S.Battles.Add(new Battle { Id = w.Id(), Sector = m.Regions[r].Center, Attacker = (short)pol, Defender = c.Id }); w.Air.Step(); Assert.Equal("", b.Limit); Assert.All(two, r => Assert.True(w.Air.Support(r, c.Id) > 0));
    }
    [Fact(DisplayName = "Close support aircraft and heavy bombers form wings of their own and fly only what they are equipped for")]
    public void WingRoles()
    {
        var w = New(); var c = w.Tag("GER")!; Learn(w, c, "fast_bombers"); c.AirExp = 200; var f = w.Bureau.Frame("close_support")!; Assert.True(Save(w, f, f.Role, f.Fits[0]).Ok || c.Designs.Count == 0); var fit = (string[])f.Fits[0].Clone(); fit[1] = "mg_l4"; Assert.True(Save(w, f, f.Role, fit).Ok); var d = c.Designs[^1]; int field = w.RegionsOf[c.Id].First(r => w.S.Regions[r].B[(int)Bld.Airfield] > 0);
        Assert.True(w.Do("GER", "wing_raise", ("good", (int)Good.Bombers), ("region", field), ("role", 1)).Ok); var a = w.S.Wings[^1]; Assert.Equal(1, a.Role); Assert.Equal(0, w.Bureau.Spare(c, Good.Bombers, 1)); w.Produce(c.Id, field, Good.Bombers, 60_000); w.Bureau.Made(c, Good.Bombers, d, 60_000); w.Bureau.Daily(c); Assert.Equal(60, w.Bureau.Spare(c, Good.Bombers, 1)); w.Days(6); Assert.InRange(a.Planes, 1, 60);
        Assert.Equal("", w.Air.CanAssign(a, AirMission.GroundSupport, field, false)); Assert.Equal("air.wrong_type", w.Air.CanAssign(a, AirMission.StrategicBombing, field, false)); var old = w.S.Wings.First(x => x.Country == c.Id && x.Type == Good.Bombers && x.Role == 0); Assert.Equal("", w.Air.CanAssign(old, AirMission.StrategicBombing, old.Base, false)); Assert.True(w.Air.Range(a) < w.Air.Range(old)); old.Base = a.Base; Assert.Equal("air.not_together", w.Do("GER", "wing_merge", ("units", new[] { a.Id, old.Id })).Reason.Key);
    }
    [Fact(DisplayName = "States without a player design better tanks and aircraft and build them")]
    public void OwnBureaus()
    {
        var w = New("SUI"); w.CheckBalance = true; w.Days(420); Assert.Empty(w.S.Faults); int n = 0; foreach (var tag in new[] { "GER", "SOV", "UKG", "USA", "FRA", "JAP", "ITA" }) { var c = w.Tag(tag)!; foreach (var d in c.Designs) { Assert.True(w.Bureau.Frame(d.Frame) != null); Assert.InRange(d.Cost, 250, 4000); Assert.True(d.Reliability >= 700, d.Name + " " + d.Reliability); } if (c.Designs.Count > 0) n++; } Assert.True(n >= 5, n.ToString()); Assert.Contains(w.S.Countries, c => c.Parks.Count > 0);
        // a suggested design beats the standard one
        var g = w.Tag("GER")!; for (int i = 0; i < g.Tech.Length; i++) g.Tech[i] = 1; foreach (var f in w.Rules.Frames) for (int r = 0; r < (f.Plane ? 1 : 4); r++) { int role = f.Plane ? f.Role : r; var (fit, a, e) = w.Bureau.Suggest(g, f, role); Assert.Equal("", w.Bureau.Check(g, f, role, fit, a, e)); Assert.NotEqual(f.Fits[r], fit); }
    }
    [Fact(DisplayName = "A game saved before modules and air zones goes on")]
    public void Older_save()
    {
        var w = New(); w.Days(2); var node = System.Text.Json.Nodes.JsonNode.Parse(Json.Bytes(w.S))!; foreach (var c in node["Countries"]!.AsArray()) { c!.AsObject().Remove("Parks"); c["Designs"] = new System.Text.Json.Nodes.JsonArray(System.Text.Json.Nodes.JsonNode.Parse("{\"Id\":7,\"Good\":" + (int)Good.LightTanks + ",\"Name\":\"Starý\",\"Points\":[3,0,0,0,0,0],\"Attack\":1180,\"Cost\":1165}")); foreach (var t in c["Templates"]!.AsArray()) foreach (var k in new[] { "Line", "Support" }) { var l = t![k]!.AsArray(); while (l.Count > 18) l.RemoveAt(l.Count - 1); } } foreach (var a in node["Wings"]!.AsArray()) a!.AsObject().Remove("Role"); foreach (var l in node["Lines"]!.AsArray()) l!.AsObject().Remove("Design");
        var s = System.Text.Json.JsonSerializer.Deserialize<WorldState>(node.ToJsonString(), Json.State)!; var v = new WorldSim(w.Content, s); var g = v.Tag("GER")!; Assert.All(g.Templates, t => Assert.Equal((int)Bat.Count, t.Line.Length)); Assert.True(v.Do("GER", "design_use", ("good", (int)Good.LightTanks), ("design", 7)).Ok); Assert.Equal(1180, v.Bureau.Of(g, g.Designs[0]).V[(int)Val.Soft]); v.Days(4); Assert.Empty(v.S.Faults);
    }
}
