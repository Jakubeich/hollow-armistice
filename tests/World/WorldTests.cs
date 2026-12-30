using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.AI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

/// <summary>Shared content and fresh copies of the two starting worlds.</summary>
public static class W
{
    public static readonly WorldContent Content = WorldLoader.Load(T.Data);
    static readonly Dictionary<string, byte[]> starts = [];
    public static WorldSim New(string scenario = "1937", string human = "", string mode = "historical")
    {
        byte[] b; lock (starts) if (!starts.TryGetValue(scenario, out b!)) starts[scenario] = b = Json.Bytes(WorldFactory.Create(Content, scenario, new GameSettings { AiMode = "historical", Seed = 1937 }).S);
        var w = new WorldSim(Content, System.Text.Json.JsonSerializer.Deserialize<WorldState>(b, Json.State)!); w.S.Settings.AiMode = mode; if (human != "") w.Tag(human)!.HumanControlled = true; return w;
    }
    public static void Days(this WorldSim w, int n) { for (int i = 0; i < n * 24; i++) w.Step(); }
    public static CommandResult Do(this WorldSim w, string tag, string type, params (string, object)[] args) => w.Submit(new Command(type, args.Select(a => (a.Item1, Text(a.Item2))).ToArray()) { Country = tag, Player = "script" });
    static string Text(object o) => o switch { bool b => b ? "1" : "0", int[] l => string.Join(",", l), _ => o.ToString()! };
    /// <summary>The longest route by land between two own regions of a state.</summary>
    public static (int[] path, int from, int to) Route(this WorldSim w, Country c, Good g)
    {
        int[] best = []; foreach (int to in w.RegionsOf[c.Id]) { var t = w.Logistics.Routes(to, c.Id); foreach (int from in w.RegionsOf[c.Id]) if (from != to && t.Cost[from] < int.MaxValue) { var p = w.Logistics.PathFrom(t, from); if (p.Length > best.Length && p.All(n => n < w.R)) best = p; } w.Logistics.Release(t); }
        return (best, best[0], best[^1]);
    }
    public static void Healthy(this WorldSim w)
    {
        Assert.Null(w.BalanceError()); Assert.Null(w.PeopleError()); Assert.DoesNotContain(w.S.Stock, x => x < 0);
        foreach (var d in w.S.Divisions) { Assert.True(d.Sector >= -1 && d.Sector < w.Map.SectorCount); Assert.InRange(d.Cohesion, 0, 100000); Assert.True(d.Men >= 0); }
        foreach (var c in w.S.Countries) foreach (var i in c.Ind) Assert.InRange(i.Value, 0, 1000);
    }
}

public class ProductionTests
{
    [Fact(DisplayName = "T03 line 40 × 0,75 × 0,8 with unit cost 10 makes 12 pieces in five days")]
    public void Reference_line()
    {
        long progress = 0, done = 0; bool started = false; for (int day = 0; day < 5; day++) done += ProductionMath.Advance(ref progress, ref started, ProductionMath.DailyWork(40, 750, 800, 1000), 10_000, n => n); Assert.Equal(12, done); Assert.Equal(0, progress);
    }
    [Fact(DisplayName = "T03 no energy means no work, no material means no stored work")]
    public void Outage_and_material()
    {
        Assert.Equal(0, ProductionMath.DailyWork(40, 750, 800, 0)); long progress = 0; bool started = false; long done = ProductionMath.Advance(ref progress, ref started, 100_000, 10_000, n => Math.Min(n, 0)); Assert.Equal(0, done); Assert.Equal(0, progress);
        progress = 0; started = false; int stock = 3; done = 0; for (int i = 0; i < 4; i++) done += ProductionMath.Advance(ref progress, ref started, 24_000, 10_000, n => { long k = Math.Min(n, stock); stock -= (int)k; return k; }); Assert.Equal(3, done);
    }
    [Fact(DisplayName = "T03 a new product costs experience, a related one less")]
    public void Retooling() { Assert.Equal(850, ProductionMath.Retool(1000, true)); Assert.Equal(ProductionMath.StartExperience, ProductionMath.Retool(1000, false)); }
}

public class LogisticsTests
{
    [Fact(DisplayName = "T02 the last train is never given to two shipments")]
    public void Last_train()
    {
        var w = W.New(); var c = w.Tag("CZE")!; var (path, from, _) = w.Route(c, Good.Food); foreach (int r in w.RegionsOf[c.Id]) w.Stock(r, Good.Trains) = 0; w.Stock(c.Capital, Good.Trains) = 1000; c.TrainsBusy = 0; w.Stock(from, Good.Food) = 100_000;
        var a = w.Logistics.Send(c, Good.Food, 20_000, path, Cat.Food); Assert.NotNull(a); Assert.Equal(1, a!.Trains); Assert.Equal(1, c.TrainsBusy); var b = w.Logistics.Send(c, Good.Food, 20_000, path, Cat.Food); Assert.True(b == null || b.Trains == 0 && b.Amount * w.Rules.Goods[0].Weight <= w.Val("train_capacity") * 1000L / 3); Assert.True(c.TrainsBusy <= w.Logistics.TrainsOwned(c.Id));
    }
    [Fact(DisplayName = "T02 a cut railway holds the shipment, which later arrives whole")]
    public void Cut_route()
    {
        var w = W.New(); w.CheckBalance = false; var c = w.Tag("CZE")!; var (path, from, to) = w.Route(c, Good.Food); w.Stock(from, Good.Food) += 50_000; var s = w.Logistics.Send(c, Good.Food, 5_000, path, Cat.Food)!; Assert.NotNull(s); int next = path[2]; w.S.Regions[next].Dmg[(int)Bld.Railway] = 1000; w.S.Regions[next].Dmg[(int)Bld.Road] = 1000; int b = w.S.Regions[next].B[(int)Bld.Railway];
        for (int h = 0; h < 24 * 4; h++) { w.S.Regions[next].Dmg[(int)Bld.Railway] = 1000; w.S.Regions[next].Dmg[(int)Bld.Road] = 1000; w.Step(); } var x = w.S.Shipments.Find(q => q.Id == s.Id); Assert.True(x == null || x.State != ShipState.Moving || !x.Path.SequenceEqual(path) || x.Delay > 0, "shipment must wait, turn back or take a detour"); long before = x?.Amount ?? 5_000; Assert.Equal(5_000, before); w.S.Regions[next].Dmg[(int)Bld.Railway] = 0; w.S.Regions[next].Dmg[(int)Bld.Road] = 0; w.Days(20); Assert.DoesNotContain(w.S.Shipments, q => q.Id == s.Id); _ = b; _ = to;
    }
    [Fact(DisplayName = "M3 stopping imports reaches production, stocks and the readiness of divisions")]
    public void Import_chain()
    {
        // two copies of the same world: one keeps its trade, the other loses every import of raw materials and makes nothing at home
        WorldSim Run(bool trade)
        {
            var w = W.New(); w.CheckBalance = false; var c = w.Tag("CZE")!; c.HumanControlled = true; foreach (int r in w.RegionsOf[c.Id]) { foreach (var g in new[] { Good.Steel, Good.Iron, Good.Oil, Good.Fuel, Good.Copper }) w.Stock(r, g) = Math.Min(w.Stock(r, g), 400); w.S.Regions[r].B[(int)Bld.Mine] = 0; w.S.Regions[r].Deposit = new long[8]; w.Stock(r, Good.Munitions) = 60_000; w.Stock(r, Good.SmallArms) = 0; }
            foreach (var t in w.S.Treaties) if (t.Active && t.Kind == TreatyKind.Trade && t.B == c.Id) t.Active = false; if (trade) foreach (var g in new[] { Good.Steel, Good.Fuel, Good.Copper, Good.Coal }) { var t = w.Diplomacy.Sign(TreatyKind.Trade, w.Tag("POL")!.Id, c.Id, 365); t.Good = g; t.Daily = 12_000; t.Price = 1; foreach (int r in w.RegionsOf[w.Tag("POL")!.Id]) w.Stock(r, g) += 400_000; }
            foreach (var l in w.S.Lines) if (l.Country == c.Id && l.Plant == Bld.ArmsFactory) l.Product = w.Rules.ProductIndex["small_arms"]; foreach (var d in w.S.Divisions) if (d.Country == c.Id) d.Eq[0] = d.Eq[0] / 2; w.Days(75); return w;
        }
        var a = Run(true); var b = Run(false); int id = a.Tag("CZE")!.Id; long Made(WorldSim w) => w.S.Countries[id].Produced[(int)Good.SmallArms]; long Imports(WorldSim w) => w.S.Countries[id].Imported[(int)Good.Steel]; int Ready(WorldSim w) => (int)w.S.Divisions.Where(d => d.Country == id).Average(w.Land.StateOf); long Held(WorldSim w) => w.S.Divisions.Where(d => d.Country == id).Sum(d => d.Eq[0]) + w.National(id, Good.SmallArms) / 1000;
        Assert.True(Imports(a) > 100_000 && Imports(b) == 0, $"imports {Imports(a)} / {Imports(b)}"); Assert.True(Made(a) > Made(b) * 3 / 2, $"arms made {Made(a)} / {Made(b)}"); Assert.True(Held(a) > Held(b), $"arms held {Held(a)} / {Held(b)}"); Assert.True(Ready(a) > Ready(b), $"readiness {Ready(a)} / {Ready(b)} | {Detail(a)} | {Detail(b)}"); string Detail(WorldSim w) { var l = w.S.Divisions.Where(d => d.Country == id).ToList(); return $"{l.Count} state {l.Average(w.Land.StateOf):0} coh {l.Average(d => d.Cohesion):0} sup {l.Average(d => d.Supply):0} tr {l.Average(d => d.Training):0} men {l.Average(d => d.Men):0} arms {l.Sum(d => d.Eq[0])} cond {l.Average(d => d.Condition):0} rec {w.S.Countries[id].Recruits}"; };
    }
}

public class PeopleTests
{
    [Fact(DisplayName = "T04 drafting takes workers from jobs and keeps the balance of people")]
    public void Draft()
    {
        var w = W.New(); var c = w.Tag("CZE")!; Assert.Null(w.PeopleError()); foreach (int r in w.RegionsOf[c.Id]) { var x = w.S.Regions[r]; x.Basic += x.IdleBasic; x.IdleBasic = 0; } long skilled = w.RegionsOf[c.Id].Sum(r => w.S.Regions[r].Skilled), basic = w.RegionsOf[c.Id].Sum(r => w.S.Regions[r].Basic), rec = c.Recruits;
        long got = w.Politics.Draft(c, 300_000); Assert.True(got > 100_000); Assert.Equal(rec + got, c.Recruits); long s2 = w.RegionsOf[c.Id].Sum(r => w.S.Regions[r].Skilled), b2 = w.RegionsOf[c.Id].Sum(r => w.S.Regions[r].Basic); Assert.Equal(got, skilled - s2 + basic - b2 + 0); Assert.Null(w.PeopleError());
    }
    [Fact(DisplayName = "T04 wounded come back and nobody is counted twice")]
    public void Wounded()
    {
        var w = W.New(); var c = w.Tag("CZE")!; var d = w.S.Divisions.First(x => x.Country == c.Id); w.Land.Casualties(c, d, 5_000, w.Tag("GER")); Assert.True(c.Wounded > 0 && c.Dead > 0 && c.Prisoners > 0); Assert.Null(w.PeopleError()); long wounded = c.Wounded; w.Days(30); Assert.True(c.Wounded < wounded); Assert.Null(w.PeopleError());
    }
    [Fact(DisplayName = "Fewer workers lower the staffing of factories")]
    public void Staffing()
    {
        var a = W.New(human: "CZE"); var b = W.New(human: "CZE"); int id = a.Tag("CZE")!.Id; foreach (int r in b.RegionsOf[id]) { var x = b.S.Regions[r]; foreach (var y in new[] { 0 }) { long s = x.Skilled * 95 / 100, k = x.Basic * 95 / 100; x.Skilled -= s; x.Basic -= k; long i = x.IdleBasic + x.IdleSkilled; x.IdleBasic = x.IdleSkilled = 0; x.Dependents += s + k + i; } }
        a.Days(3); b.Days(3); Assert.True(a.RegionsOf[id].Average(r => a.S.Regions[r].Labour) > b.RegionsOf[id].Average(r => b.S.Regions[r].Labour) + 100, string.Join(" ", a.RegionsOf[id].Select(r => a.S.Regions[r].Labour + "/" + b.S.Regions[r].Labour + ":" + b.S.Regions[r].Workforce)));
    }
}

public class BattleTests
{
    static WorldSim War() { var w = W.New("1937"); var a = w.Tag("GER")!; var b = w.Tag("CZE")!; a.HumanControlled = b.HumanControlled = true; w.War.Declare(a, b, "test", []); return w; }
    [Fact(DisplayName = "T05 the order of units in the data does not change the result")]
    public void Order_of_units()
    {
        string Fight(bool reversed)
        {
            var w = War(); int g = w.Tag("GER")!.Id, c = w.Tag("CZE")!.Id; if (reversed) { w.S.Divisions.Reverse(); w.Rebuild(); } int target = -1; foreach (var d in w.S.Divisions.OrderBy(d => d.Id)) if (d.Country == c && d.Sector >= 0 && w.Map.Links[d.Sector].Any(l => w.S.Control[l.To] == g && w.DivsAt[l.To].Any(x => x.Country == g))) { target = d.Sector; break; }
            Assert.True(target >= 0); foreach (var l in w.Map.Links[target]) foreach (var d in w.DivsAt[l.To].Where(d => d.Country == g).OrderBy(d => reversed ? -d.Id : d.Id).ToArray()) w.Land.Order(d, target, false, true); for (int h = 0; h < 72; h++) w.Step();
            return string.Join(";", w.S.Divisions.OrderBy(d => d.Id).Where(d => d.LastFight > 0).Select(d => $"{d.Id}:{d.Men}:{d.Cohesion}:{d.Sector}"));
        }
        var x = Fight(false); Assert.NotEqual("", x); Assert.Equal(x, Fight(true));
    }
}

public class AirAndSeaTests
{
    [Fact(DisplayName = "T06 no fuel, a broken runway and a short range stop aircraft with a stated reason")]
    public void Air_limits()
    {
        var w = W.New(); w.CheckBalance = false; var c = w.Tag("GER")!; c.HumanControlled = true; var a = w.S.Wings.First(x => x.Country == c.Id && x.Type == Good.Fighters); int near = a.Base; Assert.NotEqual("", w.Air.CanAssign(a, AirMission.Superiority, w.Tag("USA")!.Capital, false)); Assert.Equal("", w.Do("GER", "wing_mission", ("units", new[] { a.Id }), ("mission", (int)AirMission.Superiority), ("target", near)).Ok ? "" : "refused");
        long n = a.LastSorties; w.Days(1); Assert.True(a.LastSorties > 0); _ = n; w.S.Regions[a.Base].Dmg[(int)Bld.Airfield] = 1000; Assert.Equal(0, w.Air.Runway(a.Base)); for (int h = 0; h < 12; h++) { w.S.Regions[a.Base].Dmg[(int)Bld.Airfield] = 1000; w.Step(); } Assert.Equal(0, a.LastSorties); Assert.NotEqual("", a.Limit); w.S.Regions[a.Base].Dmg[(int)Bld.Airfield] = 0;
        for (int h = 0; h < 12; h++) { foreach (int r in w.RegionsOf[c.Id]) w.Stock(r, Good.Fuel) = 0; w.Step(); } Assert.Equal(0, a.LastSorties); Assert.NotEqual("", a.Limit);
    }
    [Fact(DisplayName = "T06 a hostile sea closes the route and convoys look for another one")]
    public void Sea_route()
    {
        var w = W.New("1941"); int uk = w.Tag("UKG")!.Id, ger = w.Tag("GER")!.Id; Assert.True(w.AtWar(uk, ger)); var usa = w.Tag("USA")!; int home = w.Tag("UKG")!.Capital; var t = w.Logistics.Routes(home, uk, usa.Id); int from = w.RegionsOf[usa.Id].Where(r => t.Cost[r] < int.MaxValue).OrderBy(r => t.Cost[r]).First(); var p = w.Logistics.PathFrom(t, from); var seas = p.Where(n => n >= w.R).Select(n => n - w.R).ToArray(); Assert.NotEmpty(seas); int z = seas[seas.Length / 2]; int cost = t.Cost[from]; w.Logistics.Release(t);
        w.S.Seas[z].Control = (short)ger; w.S.Seas[z].ControlShare = 1000; Assert.False(w.Logistics.SeaOpen(z, uk)); t = w.Logistics.Routes(home, uk, usa.Id); var q = w.Logistics.PathFrom(t, from); Assert.DoesNotContain(z + w.R, q); Assert.True(q.Length == 0 || t.Cost[from] >= cost); w.Logistics.Release(t);
    }
}

public class DiplomacyTests
{
    [Fact(DisplayName = "T07 a reward for a commitment is paid once, a second breach asks for a deposit")]
    public void Commitments()
    {
        var w = W.New(human: "CZE"); var c = w.Tag("CZE")!; w.S.Promises.Clear(); w.Promises.Quarterly(c); var p = w.S.Promises.First(x => x.Country == c.Id && x.Kind == "deliver"); Assert.True(w.Do("CZE", "promise", ("id", p.Id), ("action", "agree")).Ok); int trust = c.I(Ind.Trust); var s = new Shipment { Promise = p.Id, Amount = p.Amount, Country = c.Id }; w.Promises.OnDelivered(s); Assert.Equal(PromiseState.Fulfilled, p.State); int after = c.I(Ind.Trust); Assert.True(after > trust); w.Promises.OnDelivered(s); Assert.Equal(after, c.I(Ind.Trust));
        var q = w.S.Promises.First(x => x.Country == c.Id && x.State == PromiseState.Proposed); for (int i = 0; i < 2; i++) w.S.Promises.Add(new Promise { Id = w.Id(), Country = c.Id, Party = "people", PartyRef = -1, Kind = "civil_share", State = PromiseState.Broken, Deadline = w.Hour - 24, Amount = 1 }); Assert.Equal(2, w.Promises.BreachesLastYear(c.Id, "people", -1)); w.S.Promises.RemoveAll(x => x.State == PromiseState.Proposed); w.Promises.Quarterly(c); Assert.All(w.S.Promises.Where(x => x.Country == c.Id && x.State == PromiseState.Proposed && x.Party == "people"), x => Assert.True(x.Deposit > 0)); _ = q;
    }
    [Fact(DisplayName = "T07 a guarantee brings one state in once and chains end")]
    public void Guarantee()
    {
        var w = W.New(); var ger = w.Tag("GER")!; var pol = w.Tag("POL")!; var tur = w.Tag("TUR")!; tur.HumanControlled = false; w.Diplomacy.Sign(TreatyKind.Guarantee, tur.Id, pol.Id, 900); w.Diplomacy.Remember(tur.Id, pol.Id, "test", 900, 0); var war = w.War.Declare(ger, pol, "test", []); Assert.Equal(war.Called.Count, war.Called.Distinct().Count()); Assert.Contains(war.Called, k => k.StartsWith('t')); int n = war.Called.Count; w.Days(3); Assert.Equal(war.Called.Count, war.Called.Distinct().Count()); Assert.True(war.Called.Count - n < 40);
    }
    [Fact(DisplayName = "T07 an alliance member can leave and the pact stops binding it")]
    public void Leaving()
    {
        var w = W.New(); var a = w.Diplomacy.Found(w.Tag("ROM")!, "Test", "defence"); w.Diplomacy.Join(a, w.Tag("YUG")!.Id); w.RefreshDiplomacy(); Assert.True(w.Allied(w.Tag("ROM")!.Id, w.Tag("YUG")!.Id)); Assert.True(w.Do("YUG", "alliance", ("action", "leave")).Ok); w.RefreshDiplomacy(); Assert.DoesNotContain(w.Tag("YUG")!.Id, a.Members); Assert.False(w.Allied(w.Tag("ROM")!.Id, w.Tag("YUG")!.Id));
    }
    [Fact(DisplayName = "T07 capitulation, exile, return and a peace that really changes the map")]
    public void Exile_and_peace()
    {
        var w = W.New(); var ger = w.Tag("GER")!; var pol = w.Tag("POL")!; var fra = w.Tag("FRA")!; var war = w.War.Declare(ger, pol, "test", []); if (!w.AtWar(fra.Id, ger.Id)) w.War.Enter(war, false, fra.Id, "alliance"); w.RefreshDiplomacy(); int warsaw = pol.Capital;
        w.War.Capitulate(pol, true); w.RefreshRegions(); Assert.True(pol.Exile); Assert.Equal(GovType.Exile, pol.Gov); Assert.Empty(w.RegionsOf[pol.Id]); Assert.Equal(pol.Id, w.S.Regions[warsaw].Owner); Assert.NotEqual(pol.Id, w.S.Regions[warsaw].Admin); Assert.Null(w.PeopleError()); Assert.Null(w.BalanceError());
        var deal = new PeaceDeal { Id = w.Id(), War = war.Id, Hour = w.Hour, Terms = [new PeaceTerm { Kind = "restore", To = pol.Id, From = fra.Id, Regions = [.. w.S.Regions.Where(r => r.Owner == pol.Id).Select(r => r.Id)], Days = 730 }] }; Assert.Equal("", w.War.Check(deal.Terms)); war.End = w.Hour; w.War.Execute(deal, war); Assert.False(pol.Exile); Assert.True(pol.Alive); Assert.Equal(pol.Id, w.S.Regions[warsaw].Admin); w.Days(10); w.Healthy();
    }
    [Fact(DisplayName = "T07 impossible peace packages are refused before anybody signs")]
    public void Peace_check()
    {
        var w = W.New(); short g = w.Tag("GER")!.Id, p = w.Tag("POL")!.Id; int r = w.RegionsOf[p][0]; Assert.Equal("peace.double", w.War.Check([new() { Kind = "cede", From = p, To = g, Regions = [r] }, new() { Kind = "return", To = p, Regions = [r] }])); Assert.Equal("peace.not_owner", w.War.Check([new() { Kind = "cede", From = g, To = p, Regions = [r] }])); Assert.Equal("peace.empty", w.War.Check([]));
    }
    [Fact(DisplayName = "T07 a refused trade offer comes back as a counter-offer or a reasoned no")]
    public void Counter_offer()
    {
        var w = W.New(human: "CZE"); var r = w.Do("CZE", "offer", ("kind", "trade"), ("to", "POL"), ("good", (int)Good.Coal), ("daily", 5000), ("price", 1), ("days", 365), ("arg", 1)); Assert.True(r.Ok, r.Reason?.Key); w.Days(6); var o = w.S.Offers.First(x => x.From == w.Tag("CZE")!.Id && x.To == w.Tag("POL")!.Id); Assert.NotEqual(OfferState.Open, o.State); Assert.NotEmpty(o.Reasons); if (o.State == OfferState.Countered) Assert.Contains(w.S.Offers, x => x.Id == o.Counter && x.Price > o.Price);
    }
}

public class InformationTests
{
    [Fact(DisplayName = "T08 hidden enemy units moved without observation do not change decisions")]
    public void Hidden_units()
    {
        WorldSim Make(bool moved)
        {
            var w = W.New(); foreach (var c in w.S.Countries) c.Contacts.Clear(); if (moved) { var l = w.S.Divisions.Where(d => d.Country == w.Tag("SOV")!.Id && d.Sector >= 0).OrderBy(d => d.Id).Take(12).ToList(); int far = w.Map.Regions[w.RegionsOf[w.Tag("SOV")!.Id].OrderBy(r => w.Map.DistRegions(r, w.Tag("BRA")!.Capital)).Last()].Center; foreach (var d in l) w.MoveDivision(d, far); } return w;
        }
        var a = Make(false); var b = Make(true); string Decide(WorldSim w, string tag) { var c = w.Tag(tag)!; w.Ai.Daily(c); w.Ai.Tactical(c); return Json.Hash(new { c.Plan.Goal, c.Research, Divs = w.S.Divisions.Where(d => d.Country == c.Id).OrderBy(d => d.Id).Select(d => (d.Id, d.Sector, d.Path.Length > 0 ? d.Path[^1] : -1)).Select(x => $"{x.Id}:{x.Sector}:{x.Item3}").ToArray() }); }
        foreach (var tag in new[] { "POL", "ROM", "JAP", "GER" }) Assert.Equal(Decide(a, tag), Decide(b, tag));
    }
}

public class SaveTests
{
    [Fact(DisplayName = "T09 save during transport, voting and an operation, 90 more days equal an uninterrupted run")]
    public void Save_and_continue()
    {
        var a = W.New("1937"); var al = a.Diplomacy.Found(a.Tag("ROM")!, "Test", "defence"); a.Diplomacy.Join(al, a.Tag("YUG")!.Id); a.RefreshDiplomacy(); a.Diplomacy.StartVote(al, a.Tag("ROM")!, "admit", a.Tag("CZE")!.Id); a.War.Declare(a.Tag("JAP")!, a.Tag("CHI")!, "test", []); a.Days(8); Assert.NotEmpty(a.S.Shipments); Assert.True(a.S.Battles.Count > 0 || a.S.Reports.Count > 0);
        var dir = Path.Combine(Path.GetTempPath(), "kh-test-" + Guid.NewGuid().ToString("N")); try
        {
            var sys = new SaveSystem(dir); var path = sys.Save("t09", new SaveHeader { Kind = "world" }, a.S); var (h, s) = sys.Load<WorldState>("t09"); Assert.Equal("world", h.Kind); var b = new WorldSim(W.Content, s); Assert.Equal(Json.Hash(a.S), Json.Hash(b.S)); a.Days(90); b.Days(90); Assert.Equal(Json.Hash(a.S), Json.Hash(b.S)); a.Healthy();
            var raw = File.ReadAllBytes(path); raw[raw.Length / 2] ^= 0x55; File.WriteAllBytes(path, raw); Assert.ThrowsAny<Exception>(() => sys.Load<WorldState>("t09"));
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact(DisplayName = "T09 an automatic save written beside the running game holds the state of its hour, a failure is reported")]
    public void Autosave_beside()
    {
        var w = W.New("1937"); w.Days(1); var dir = Path.Combine(Path.GetTempPath(), "kh-test-" + Guid.NewGuid().ToString("N")); string bad = "";
        try
        {
            var sys = new SaveSystem(dir); var hashes = new List<string>(); for (int i = 0; i < 4; i++) { hashes.Add(Json.Hash(w.S)); sys.AutoSaveBeside(new SaveHeader { Kind = "world", Title = i.ToString() }, w.S, e => bad = e); w.Step(); w.Step(); }
            var list = sys.List(); Assert.Equal("", bad); Assert.Equal(3, list.Count); Assert.All(list, e => Assert.Null(e.Problem)); foreach (var e in list) { var (h, s) = sys.Load<WorldState>(e.Slot); Assert.Equal(hashes[int.Parse(h.Title)], Json.Hash(s)); } Assert.Equal(["1", "2", "3"], list.Select(e => e.Header!.Title).Order());
            string file = Path.Combine(dir, "blocked"); File.WriteAllText(file, ""); var broken = new SaveSystem(file); broken.AutoSaveBeside(new SaveHeader { Kind = "world" }, w.S, e => bad = e); broken.Finish(); Assert.NotEqual("", bad);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact(DisplayName = "The seven-day comparison never touches the live game")]
    public void Preview()
    {
        var w = W.New(human: "CZE"); w.Days(2); var h = Json.Hash(w.S); var c = PlanPreview.Copy(w); var r = PlanPreview.Run(c, w.Tag("CZE")!.Id, [new Command("civil_share", ("value", "600"))], 168); Assert.Empty(r.Refused); Assert.Equal(h, Json.Hash(w.S)); Assert.Equal(w.Hour + 168, c.Hour);
    }
    [Fact(DisplayName = "Two identical runs give the same state")]
    public void Determinism() { var a = W.New("1941"); var b = W.New("1941"); a.Days(20); b.Days(20); Assert.Equal(Json.Hash(a.S), Json.Hash(b.S)); }
}

public class ScenarioTests
{
    [Theory(DisplayName = "T11 every playable state has a government, a place, an economy, a goal and orders to give"), InlineData("1937"), InlineData("1941")]
    public void States(string scenario)
    {
        var w = W.New(scenario); var live = w.S.Countries.Where(c => c.Alive).ToList(); Assert.True(live.Count >= 60, $"{live.Count} governments"); Assert.True(w.R >= 600 && w.Map.SectorCount >= 4800 && w.Map.Seas.Length >= 120); foreach (var c in live)
        {
            Assert.True(c.Cabinet.Any(m => m.Post == "head") || c.Cabinet.Count > 0, c.Tag + " has no cabinet"); Assert.True(c.Goals.Count > 0, c.Tag + " has no goal"); Assert.True(c.Treasury >= 0, c.Tag + " starts bankrupt"); if (c.Exile) { Assert.True(c.Host >= 0, c.Tag + " has no host"); continue; } Assert.True(w.RegionsOf[c.Id].Count > 0, c.Tag + " has no land"); Assert.Equal(c.Id, w.S.Regions[c.Capital].Admin); c.HumanControlled = true;
            Assert.True(w.Do(c.Tag, "budget", ("item", "tax"), ("value", 520)).Ok, c.Tag); int t = Enumerable.Range(0, w.Rules.Techs.Length).FirstOrDefault(i => w.Research.CanStart(c, i) == "", -1); Assert.True(t >= 0, c.Tag + " cannot research anything");
        }
        w.Days(2); w.Healthy();
    }
    [Fact(DisplayName = "Delegated offices respect their limits")]
    public void Delegation()
    {
        var w = W.New(human: "GER"); var c = w.Tag("GER")!; Assert.True(w.Do("GER", "delegate", ("mask", (int)(Delegated.Construction | Delegated.Production | Delegated.Recruitment)), ("limits", new[] { 200, 100, 50, 50, 200, 200 })).Ok); int divs = w.DivCount[c.Id]; w.Days(45); int crews = w.S.Projects.Where(p => p.Country == c.Id).Sum(p => p.Crews); Assert.True(w.S.Projects.Count(p => p.Country == c.Id) > 0); Assert.True(w.S.Projects.Count(p => p.Country == c.Id && !p.Repair) <= w.Economy.CrewsOf(c) * 2 / 5 + 2); Assert.True(w.DivCount[c.Id] <= divs + 1); _ = crews; Assert.NotEmpty(c.Plan.Log);
    }
    [Fact(DisplayName = "M3 the world runs 60 days without errors")]
    public void Runs() { var w = W.New("1937", mode: "open"); w.Days(60); w.Healthy(); }
}

public class ReplayTests
{
    [Fact(DisplayName = "15.1 recorded commands at the same hours give the same world")]
    public void ReplayGivesTheSameWorld()
    {
        var w = WorldFactory.Create(W.Content, "1937", new GameSettings { Seed = 77 }); var c = w.Tag("CZE")!; w.SetHuman(c, true, "hard"); void Do(string type, params (string, string)[] a) => w.Submit(new Command(type, a) { Country = "CZE", Player = "host", Sequence = w.S.LastSequence.GetValueOrDefault("host") + 1 });
        for (int h = 0; h < 13; h++) w.Step(); Do("budget", ("item", "tax"), ("value", "610")); Do("budget", ("item", "nonsense"), ("value", "1")); var line = w.S.Lines.First(l => l.Country == c.Id); Do("line_priority", ("id", line.Id.ToString()), ("value", "3"));
        for (int h = 0; h < 200; h++) w.Step(); w.Submit(new Command("budget", ("item", "tax"), ("value", "580")) { Country = "CZE", ExecuteAtHour = w.Hour + 50 }); int cap = c.Capital; Do("build", ("region", cap.ToString()), ("building", "Railway")); w.SetHuman(c, false); for (int h = 0; h < 48; h++) w.Step(); w.SetHuman(c, true);
        for (int h = 0; h < 30 * 24; h++) w.Step(); Do("budget", ("item", "tax"), ("value", "555")); Assert.Equal(555, c.TaxRate); Assert.True(w.S.History.Count >= 6);
        var saved = Json.Clone(w.S); Assert.True(Replay.Verify(W.Content, saved)); saved.History.RemoveAll(k => k.Type == "budget"); Assert.False(Replay.Verify(W.Content, saved));
    }
}
