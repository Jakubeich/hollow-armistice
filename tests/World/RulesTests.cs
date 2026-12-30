using HollowArmistice.Content;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

/// <summary>Rules of the campaign that decide long wars: encirclement, distance from the bases, crowded ports and lost contacts.</summary>
public class CampaignRuleTests
{
    static WorldSim War(string a, string b) { var w = W.New(); w.CheckBalance = false; w.War.Declare(w.Tag(a)!, w.Tag(b)!, "test", []); return w; }

    [Fact(DisplayName = "An attack weakens with the distance from bases, a region held for months becomes a base")]
    public void Stretch()
    {
        var w = War("GER", "SOV"); int ger = w.Tag("GER")!.Id; var sov = w.Tag("SOV")!; int far = sov.Capital, near = w.RegionsOf[ger].First(); Assert.Equal(0, w.Land.Stretch(ger, near)); int weak = w.Land.Stretch(ger, far); Assert.InRange(weak, 200, w.Val("stretch_max"));
        int step = w.Map.Regions[far].Neighbours[0]; w.S.Regions[step].Admin = (short)ger; w.S.Regions[step].AdminSince = w.Hour; w.Rebuild(); Assert.Equal(weak, w.Land.Stretch(ger, far)); w.S.Regions[step].AdminSince = w.Hour - 24L * w.Val("base_days") - 24; Assert.True(w.Land.Stretch(ger, far) < weak / 2);
    }
    [Fact(DisplayName = "Encircled divisions of the AI strike together at the weakest way out")]
    public void Breakout()
    {
        var w = War("GER", "FRA"); int ger = w.Tag("GER")!.Id, fra = w.Tag("FRA")!.Id; var cap = w.Map.Regions[w.S.Countries[fra].Capital]; var home = w.RegionsOf[ger].OrderBy(r => w.Map.DistRegions(r, cap.Id)).First();
        // a German corps deep inside France, holding one sector of its own in a French region
        int center = w.Map.Regions[home].Center; int pocket = Enumerable.Range(0, w.Map.SectorCount).Where(x => w.S.Control[x] == fra && w.Map.Links[x].Length > 1 && w.Map.Links[x].All(l => l.Strait < 0 && w.S.Control[l.To] == fra)).OrderBy(x => w.Map.Dist(x, center)).First(); foreach (var d in w.DivsAt[pocket].ToArray()) w.Land.Remove(d); foreach (var l in w.Map.Links[pocket]) foreach (var d in w.DivsAt[l.To].ToArray()) w.Land.Remove(d);
        w.Land.SetControl(pocket, (short)ger); var troops = w.S.Divisions.Where(d => d.Country == ger && d.Mode == DivMode.Hold).Take(6).ToList(); foreach (var d in troops) { w.MoveDivision(d, pocket); d.Isolated = 8; d.Path = []; }
        w.Ai.Tactical(w.S.Countries[ger]); Assert.True(troops.Count(d => d.Mode is DivMode.Attack || d.Path.Length > 0) >= 4, string.Join(" ", troops.Select(d => d.Mode)));
    }
    [Fact(DisplayName = "Distant regions order goods for the voyage as well, small ones a useful lot")]
    public void Distant_orders()
    {
        var w = W.New(); w.Days(1); var c = w.Tag("UKG")!; int days = Math.Clamp(c.ReserveDays / 2, 6, 30); var l = w.Logistics.Demands(c).Where(d => d.Good == Good.Consumer).ToList(); var far = l.OrderByDescending(d => w.Map.DistRegions(d.Region, c.Capital)).First(); var home = l.First(d => d.Region == c.Capital);
        Assert.Equal(w.Economy.Use[c.Capital * WorldRules.G + (int)Good.Consumer] * (days / 2), home.Target); Assert.True(far.Target >= Math.Max(150, w.Economy.Use[far.Region * WorldRules.G + (int)Good.Consumer] * days)); Assert.All(l, d => Assert.True(d.Target >= 150));
    }
    [Fact(DisplayName = "A computer government keeps the promised share for civilians until it is counted")]
    public void Promised_share()
    {
        var w = W.New(); var c = w.Tag("FRA")!; var p = new Promise { Id = w.Id(), Country = c.Id, Party = "people", Kind = "civil_share", Amount = 480, Created = w.Hour, Deadline = w.Hour + 24 * 90, State = PromiseState.Agreed, Reward = 35, Penalty = 55 }; w.S.Promises.Add(p); c.CivilShare = 480; w.Days(40); Assert.Equal(PromiseState.Fulfilled, p.State);
    }
    [Fact(DisplayName = "T06 a crowded port accepts only what it can unload")]
    public void Crowded_port()
    {
        var w = W.New(); w.CheckBalance = false; var c = w.Tag("UKG")!; c.HumanControlled = true; int to = c.Capital; var tree = w.Logistics.Routes(to, c.Id); int from = w.RegionsOf[c.Id].First(r => tree.Cost[r] < int.MaxValue && w.Logistics.PathFrom(tree, r).Any(n => n >= w.R)); var path = w.Logistics.PathFrom(tree, from); int at = Array.FindIndex(path, n => n >= w.R); int port = path[at - 1];
        w.Stock(from, Good.Food) += 50_000_000; long sent = 0; for (int i = 0; i < 400; i++) { var s = w.Logistics.Send(c, Good.Food, 100_000, path, Cat.Food); if (s == null) break; sent += s.Amount; } var edge = w.Map.Edges.First(e => e.Kind == Simulation.Geography.EdgeKind.Port && e.A == port); long cap = w.Logistics.Capacity(edge); Assert.True(sent > 0); Assert.All(w.S.Load, day => Assert.True(day[edge.Id] <= cap, $"{day[edge.Id]} > {cap}"));
    }
    [Fact(DisplayName = "T06 a contact that nobody sees any more fades and disappears")]
    public void Lost_contact()
    {
        var w = W.New(); var c = w.Tag("CZE")!; int uk = w.Tag("AUS")!.Id; var hidden = w.S.Divisions.First(d => d.Country == uk); c.Contacts.Add(new Contact { Div = hidden.Id, Country = (short)uk, Sector = hidden.Sector, Hour = w.Hour, Confidence = 900, Strength = 100 });
        w.Days(1); var x = c.Contacts.Find(k => k.Div == hidden.Id); Assert.True(x == null || x.Confidence < 900); w.Days(10); Assert.DoesNotContain(c.Contacts, k => k.Div == hidden.Id);
    }
}

public class FoundingTests
{
    [Fact(DisplayName = "T07 a separate peace of one member does not cancel the final settlement of the war")]
    public void Separate_peace()
    {
        var w = W.New(); var ger = w.Tag("GER")!; var pol = w.Tag("POL")!; var lit = w.Tag("LIT")!; var war = w.War.Declare(ger, pol, "test", []); if (!w.AtWar(ger.Id, lit.Id)) w.War.Enter(war, false, lit.Id, "alliance"); w.RefreshDiplomacy();
        w.S.Peace.Add(new PeaceDeal { Id = w.Id(), War = war.Id, Hour = w.Hour, Partial = true, Terms = [new PeaceTerm { Kind = "white" }] }); foreach (short m in war.D.Members.ToArray()) w.War.Capitulate(w.S.Countries[m], false); w.Days(4); Assert.True(war.End >= 0); Assert.DoesNotContain(war.Result, new[] { "settle", "conference" }); Assert.True(w.S.Peace.Count(p => p.War == war.Id) >= 2);
    }
    [Fact(DisplayName = "T07 the break-up of Czechoslovakia founds the Slovak State and sends the government into exile")]
    public void Breakup()
    {
        var w = W.New(); w.CheckBalance = false; var slo = w.Tag("SLO")!; var cze = w.Tag("CZE")!; Assert.False(slo.Alive); Assert.Empty(w.RegionsOf[slo.Id]); cze.Flags["munich"] = w.Hour; foreach (int r in w.Events.Regions("CZ_SUDETEN").Concat(w.Events.Regions("CZ_TESIN"))) w.War.Transfer(r, w.Tag("GER")!.Id, true); foreach (int r in w.Events.Regions("SK_SOUTH")) w.War.Transfer(r, w.Tag("HUN")!.Id, true); w.RefreshRegions();
        w.S.Clock.Hour = w.S.Clock.HourOf(new DateTime(1939, 3, 14)); w.Days(4); Assert.True(slo.Alive); Assert.Equal(w.Events.Regions("SK_NORTH").Order(), w.RegionsOf[slo.Id].Order()); Assert.True(cze.Exile); Assert.Equal(w.Tag("UKG")!.Id, cze.Host); Assert.Equal(w.Tag("GER")!.Id, slo.Overlord); Assert.NotEmpty(slo.Goals); Assert.True(w.DivCount[slo.Id] > 0); Assert.Contains(w.S.Log, l => l.Text.Key == "log.founded");
    }
    [Theory(DisplayName = "Every state that an event may found is prepared in the campaign"), InlineData("1937"), InlineData("1941")]
    public void Prepared(string scenario)
    {
        var w = W.New(scenario); foreach (var e in W.Content.EventById.Values) if (e.Tags.Length == 0 || e.Tags.Any(t => w.Tag(t) != null)) foreach (var x in e.Options.SelectMany(o => o.Effects)) if (x.StartsWith("release ")) Assert.True(w.Tag(x.Split(' ')[1]) != null, e.Id + ": " + x);
    }
}

public class ModTests
{
    static string Fresh() { var d = Path.Combine(Path.GetTempPath(), "kh-mods-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
    static List<ModInfo> Bundled() => ModCatalog.Scan(Path.Combine(T.RepoRoot, "mods"));

    [Fact(DisplayName = "15.4 both bundled packages are valid and change the scenario")]
    public void Samples()
    {
        var all = Bundled(); Assert.True(all.Count >= 2); Assert.All(all, m => Assert.Equal("", m.Problem)); Assert.Equal("", ModCatalog.Validate(T.Data.Root, all, "0.9.0", false)); var data = new DataFiles(T.Data.Root) { ModDirs = all.Select(m => m.Dir).ToList() }; var d = TrainingLoader.Load(data); Assert.Equal(6, d.Construction.DetourCost); Assert.Equal(4, TrainingLoader.Load(T.Data).Construction.DetourCost);
    }
    [Fact(DisplayName = "15.4 a broken package is refused with the name of the file and the field")]
    public void Broken()
    {
        string root = Fresh(); try
        {
            string dir = Path.Combine(root, "rozbity"); Directory.CreateDirectory(Path.Combine(dir, "data", "scenarios")); File.WriteAllText(Path.Combine(dir, "mod.json"), "{\"name\":\"Rozbitý\",\"version\":\"1.0.0\",\"game_version\":\"*\"}"); File.WriteAllText(Path.Combine(dir, "data", "scenarios", "lhota.patch.json"), "{\"construction\":{\"detour_cost\":-4}}");
            string e = ModCatalog.Validate(T.Data.Root, ModCatalog.Scan(root), "0.9.0", false); Assert.Contains("lhota", e); Assert.Contains("detour_cost", e, StringComparison.OrdinalIgnoreCase);
            File.WriteAllText(Path.Combine(dir, "data", "scenarios", "lhota.patch.json"), "{ not json"); Assert.NotEqual("", ModCatalog.Validate(T.Data.Root, ModCatalog.Scan(root), "0.9.0", false));
        }
        finally { Directory.Delete(root, true); }
    }
    [Fact(DisplayName = "15.4 a package for another version of the game is not accepted")]
    public void Version() { Assert.True(ModCatalog.Fits("*", "0.9.0")); Assert.True(ModCatalog.Fits(">=0.8.0", "0.9.0")); Assert.False(ModCatalog.Fits(">=2.0.0", "0.9.0")); }
    [Fact(DisplayName = "Custom scenario: saved, listed again and refused with a wrong value")]
    public void Custom()
    {
        string own = Fresh(); try
        {
            var s = new CustomScenario { Id = "zkouska", Kind = "islands", Name = "Zkouška" }; s.Patch["port_daily"] = 12; ScenarioList.Save(T.Data, own, s); var problems = new List<string>(); var l = ScenarioList.All(T.Data, own, problems); Assert.Empty(problems); Assert.Contains(l, x => x.Id == "zkouska");
            s.Patch["port_daily"] = -3; Assert.Throws<ContentException>(() => ScenarioList.Save(T.Data, own, s));
        }
        finally { Directory.Delete(own, true); }
    }
}

/// <summary>Food: nobody at peace starves because of the starting data, and contracts are signed only where goods can travel.</summary>
public class FoodTests
{
    static long Days(WorldSim w, string tag) { var c = w.Tag(tag)!; return w.National(c.Id, Good.Food) / Math.Max(1, c.Need[(int)Good.Food]); }

    [Fact(DisplayName = "T04 an idle player and the food exporters keep enough food for two months without any order")]
    public void Stable_start()
    {
        var w = W.New(); foreach (var t in new[] { "CZE", "POL", "ROM" }) w.Tag(t)!.HumanControlled = true; w.Days(60);
        foreach (var t in new[] { "CZE", "POL", "ROM", "HUN", "DEN", "GER", "FRA", "UKG", "USA" }) Assert.True(Days(w, t) >= 12, $"{t}: {Days(w, t)} days");
    }
    [Fact(DisplayName = "T04 Switzerland enclosed by the Axis buys food from a neighbour, not across a closed front")]
    public void Reachable_sellers()
    {
        // Which sellers can be reached depends on transit treaties, so the rule itself is checked: on the day of signing the way was open.
        var w = W.New("1941"); var sui = w.Tag("SUI")!; var seen = new HashSet<int>(); int closed = 0; w.CheckBalance = false; foreach (int r in w.RegionsOf[sui.Id]) w.S.Stock[r * WorldSim.G + (int)Good.Food] /= 4; // with full stores it would not have to buy
        bool Open(int seller) { var t = w.Logistics.Routes(sui.Capital, seller, sui.Id); bool ok = t.Cost[w.S.Countries[seller].Capital] < int.MaxValue; w.Logistics.Release(t); return ok; }
        for (int d = 0; d < 60; d++)
        {
            var before = Enumerable.Range(0, w.N).Select(i => i != sui.Id && w.S.Countries[i].Alive && !w.S.Countries[i].Exile && Open(i)).ToArray(); if (!before[w.Tag("UKG")!.Id]) closed++; w.Days(1);
            foreach (var t in w.S.Treaties.Where(t => t.Kind == TreatyKind.Trade && t.B == sui.Id && t.From > 0 && seen.Add(t.Id))) Assert.True(before[t.A] || Open(t.A), w.S.Countries[t.A].Tag);
        }
        Assert.NotEmpty(seen); Assert.True(closed > 0); var food = w.S.Treaties.Where(t => t.Kind == TreatyKind.Trade && t.B == sui.Id && t.Good == Good.Food).ToList(); Assert.NotEmpty(food); Assert.True(food.Sum(t => t.Delivered) > 0); Assert.True(Days(w, "SUI") >= 3, $"{Days(w, "SUI")} days");
    }
}

public class GoalChoiceTests
{
    [Fact(DisplayName = "Three goals count in the evaluation; the choice belongs to the first week")]
    public void Choice()
    {
        var w = W.New("1937", "CZE"); var c = w.Tag("CZE")!; Assert.All(w.S.Countries.Where(x => x.Alive && x.Goals.Count > 0), x => Assert.Equal(Math.Min(3, x.Goals.Count), x.Goals.Count(g => !g.Aside)));
        int n = 0; Command K(string ids) => new Command("goals", ("ids", ids)) { Country = "CZE", Player = "host", Sequence = ++n }; Assert.False(w.Submit(K("0,1")).Ok); Assert.False(w.Submit(K("0,1,99")).Ok); Assert.True(w.Submit(K("0,3,4")).Ok); w.Step();
        Assert.Equal(new[] { false, true, true, false, false }, c.Goals.Select(g => g.Aside)); Assert.Equal((c.Goals[0].Progress + c.Goals[3].Progress + c.Goals[4].Progress) / 3 / 10, w.Score.Of(c).Goals); w.Days(8); Assert.False(w.Submit(K("0,1,2")).Ok);
    }
}

public class DecisionTests
{
    [Fact(DisplayName = "Events name existing cities and a storm at sea reaches the ports")]
    public void Cities()
    {
        var w = W.New("1937"); var names = w.Map.Regions.SelectMany(r => r.Cities).Select(c => c.En.Replace(' ', '_')).ToHashSet(); foreach (var q in W.Content.Events.SelectMany(e => e.When).SelectMany(x => x.Split(" | ")).Select(x => x.TrimStart('!')).Where(x => x.StartsWith("holds "))) Assert.Contains(q[6..], names);
        var chi = w.Tag("CHI")!; Assert.True(w.Events.All(["holds Nanking"], chi)); Assert.False(w.Events.All(["holds Nanking"], w.Tag("JAP")!)); foreach (var z in w.S.Seas) z.Weather = Weather.Clear; Assert.False(w.Events.All(["weather SeaStorm"], chi)); foreach (var z in w.S.Seas) z.Weather = Weather.SeaStorm; Assert.True(w.Events.All(["weather SeaStorm"], chi));
    }
    [Fact(DisplayName = "A government that decided to hold the line attacks only to retake its own regions")]
    public void Line()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(20); var jap = w.Tag("JAP")!; var chi = w.Tag("CHI")!; jap.Flags["line.CHI"] = jap.Flags["line.PRC"] = w.Hour; chi.Flags["line.JAP"] = w.Hour; w.Days(5);
        int before = w.S.Regions.Count(r => r.Admin == jap.Id && r.Owner == chi.Id); var log = new List<string>(); int retaken = 0;
        var seen = new HashSet<int>(w.S.Battles.Select(b => b.Id)); var own = new bool[w.R];
        for (int h = 0; h < 60 * 24; h++)
        {
            // an attack ordered in an own region may still run when the region changes hands on the same day; short battles end before midnight
            if (h % 24 == 0) own = w.S.Regions.Select(r => r.Admin == jap.Id).ToArray(); w.Step(); foreach (var b in w.S.Battles.Where(b => b.Attacker == jap.Id && b.Defender == chi.Id && seen.Add(b.Id))) { int r = w.Map.SectorRegion[b.Sector]; if (own[r] || w.S.Regions[r].Admin == jap.Id) retaken++; else log.Add($"{w.Now:MM-dd} {w.Map.Regions[r].En}"); }
        }
        Assert.True(log.Count == 0, string.Join(", ", log)); Assert.True(retaken > 0);
        Assert.InRange(w.S.Regions.Count(r => r.Admin == jap.Id && r.Owner == chi.Id), before - 2, before + 2);
    }
    [Theory(DisplayName = "Exhausted opponents settle for a draw only when no strong third state fights the same enemy")]
    [InlineData(true)]
    [InlineData(false)]
    public void Draw(bool helped)
    {
        var w = W.New("1941"); w.CheckBalance = false; var jap = w.Tag("JAP")!; var chi = w.Tag("CHI")!; var usa = w.Tag("USA")!; if (helped) w.War.Declare(usa, jap, "test", []);
        w.S.Wars.Single(x => x.End < 0 && x.Attacker == jap.Id && x.Defender == chi.Id).Start = w.Hour - 24 * 2800; // the phase in which a draw is possible at all
        bool peace = false; for (int d = 0; d < 45 && !peace; d++) { jap.WarWill = chi.WarWill = 60; usa.WarWill = 900; w.Days(1); peace = !w.AtWar(jap.Id, chi.Id); }
        Assert.Equal(!helped, peace);
    }
    [Fact(DisplayName = "The final review skips states that never existed in the campaign")]
    public void Review()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.S.Globals["end"] = w.Hour; w.Days(2); Assert.NotEqual("", w.S.Outcome); Assert.Contains("GER", w.S.Final.Keys); Assert.Contains("POL", w.S.Final.Keys); foreach (var t in new[] { "EST", "LAT", "LIT", "KOR" }) Assert.DoesNotContain(t, w.S.Final.Keys);
    }
}

public class HourTests
{
    [Fact(DisplayName = "An hour computed in parts gives the same world as a whole hour, orders included")]
    public void Parts()
    {
        var a = W.New("1941"); var b = W.New("1941"); foreach (var w in new[] { a, b }) w.SetHuman(w.Tag("CZE")!, true); int parts = 0, orders = 0;
        for (int h = 0; h < 24 * 12; h++)
        {
            a.Step(); bool order = h % 31 == 7; // the second world gets the order in the middle of an hour, which has to be finished first
            if (order) { b.Advance(); b.Advance(); } else while (!b.Advance()) parts++;
            foreach (var w in order ? new[] { a, b } : []) { var r = w.Submit(new Command { Type = "budget", Player = "p", Country = "CZE", Payload = { ["item"] = "tax", ["value"] = (400 + h).ToString() } }); if (r.Ok) orders++; }
            Assert.Equal(a.Hour, b.Hour);
        }
        Assert.True(parts > 24 * 12 * 5, parts.ToString()); Assert.True(orders > 0 && orders % 2 == 0, orders.ToString()); Assert.Equal(Json.Hash(a.S), Json.Hash(b.S));
        b.Advance(); var copy = b.Clone(); a.Step(); Assert.Equal(a.Hour, copy.Hour); Assert.Equal(Json.Hash(a.S), Json.Hash(copy.S)); // a copy is made of a complete hour
    }
}
public class ReliabilityTests
{
    [Fact(DisplayName = "11.8 many small promises do not add up to a perfect name and old ones fade")]
    public void Kept()
    {
        var w = W.New("1937"); var c = w.Tag("CZE")!; c.Ind[(int)Ind.Reliability].Value = 500; w.KeptWord(c, 20, new("x")); Assert.Equal(520, c.I(Ind.Reliability)); c.Ind[(int)Ind.Reliability].Value = 900; w.KeptWord(c, 20, new("x")); Assert.Equal(904, c.I(Ind.Reliability));
        c.Ind[(int)Ind.Reliability].Value = 200; w.KeptWord(c, 20, new("x")); Assert.Equal(220, c.I(Ind.Reliability));
        int Faded(int from) { var v = W.New("1937"); var x = v.Tag("CZE")!; x.Ind[(int)Ind.Reliability].Value = from; v.Days(31); return x.Ind[(int)Ind.Reliability].Log.Where(l => l.Cause.Key == "cause.forgotten").Sum(l => l.Delta); }
        Assert.Equal(-3, Faded(900)); Assert.Equal(2, Faded(200));
    }
}
/// <summary>The order after a complete defeat of the Axis and of Japan.</summary>
public class BridgeheadTests
{
    [Theory(DisplayName = "T08 the general staff reinforces a small bridgehead only as long as it can feed the troops there")]
    [InlineData(2, true)]
    [InlineData(20, false)]
    public void Room(int divisions, bool more)
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var usa = w.Tag("USA")!; w.War.Declare(usa, w.Tag("JAP")!, "test", []); w.RefreshDiplomacy(); int port = w.Map.Regions.First(r => r.Cs == "Keidžó").PortSector;
        foreach (var d in w.DivsAt[port].ToList()) w.Land.Remove(d); w.Land.SetControl(port, usa.Id); var units = w.S.Divisions.Where(d => d.Country == usa.Id && d.Sector >= 0 && d.Mode == DivMode.Hold).Take(divisions).ToList(); foreach (var d in units) w.MoveDivision(d, port);
        int next = w.Map.Links[port].First(l => l.Strait < 0 && w.S.Control[l.To] == w.TagId["JAP"]).To; foreach (var d in w.S.Divisions.Where(d => d.Country == w.TagId["JAP"] && d.Sector >= 0 && d.Mode == DivMode.Hold).ToList()) w.MoveDivision(d, next);
        bool sent = false; for (int h = 0; h < 24 * 14 && !sent; h++) { foreach (var d in units) if (d.Sector == port) { d.Cohesion = 100000; if (!more) { d.Supply = 30; Array.Clear(d.Store); } } w.Step(); sent = w.S.Operations.Any(o => o.Country == usa.Id && o.Phases[^1].Kind == "landing" && o.Phases[^1].Targets.Contains(port)); }
        Assert.True(units.Count(d => d.Sector == port) >= units.Count / 2, "the bridgehead fell");
        Assert.Equal(more, sent);
    }
}
public class SettlementTests
{
    static int Own(WorldSim w, string tag, string area) => w.Events.Regions(area).Count(r => w.S.Regions[r].Owner == w.TagId[tag] && w.S.Regions[r].Admin == w.TagId[tag]);
    static void Defeat(WorldSim w, params string[] tags) { foreach (var t in tags) { var c = w.Tag(t)!; if (c.Alive && !c.Exile) w.War.Capitulate(c, false); } }

    [Fact(DisplayName = "T07 the defeat of the Axis restores Austria, Czechoslovakia, Yugoslavia, Poland and one France")]
    public void Europe()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.S.Fired["hun_award2"] = 0; /* the award of 1940 has already happened */ w.Days(1); var ww2 = w.S.Wars.First(x => x.Name.Contains("ww2")); foreach (var t in new[] { "HUN", "ROM", "BUL", "SLO", "CRO" }) if (!ww2.A.Members.Contains(w.Tag(t)!.Id)) w.War.Enter(ww2, true, w.Tag(t)!.Id, "alliance"); w.RefreshDiplomacy(); Defeat(w, "GER", "ITA", "HUN", "ROM", "BUL", "SLO", "CRO", "FIN"); w.Days(5); var war = w.S.Wars.First(x => x.Name.Contains("ww2")); Assert.Equal("settled", war.Result);
        foreach (var t in new[] { "AUT", "CZE", "YUG", "FRA", "POL", "GRE", "ALB", "NOR", "BEL", "NED" }) Assert.True(w.Tag(t)!.Alive && !w.Tag(t)!.Exile, t); foreach (var t in new[] { "VIC", "SLO", "CRO" }) Assert.False(w.Tag(t)!.Alive, t);
        Assert.Equal(6, Own(w, "AUT", "AUSTRIA")); Assert.Equal(2, Own(w, "CZE", "CZ_SUDETEN")); Assert.Equal(3, Own(w, "CZE", "SK_NORTH")); Assert.Equal(1, Own(w, "CZE", "SK_SOUTH")); Assert.Equal(3, Own(w, "YUG", "Y_CROATIA")); Assert.Equal(13, Own(w, "FRA", "F_OCC")); Assert.Equal(8, Own(w, "FRA", "ALGERIA"));
        Assert.Equal(3, Own(w, "POL", "P_WARTHE")); Assert.Equal(1, Own(w, "POL", "DANZIG")); Assert.Equal(1, Own(w, "POL", "G_SILESIA")); Assert.Equal(2, Own(w, "ROM", "R_NTRANS")); Assert.Equal(1, Own(w, "BUL", "R_SDOBRUJA")); /* fifteen regions of the core; Königsberg and Memel go to the USSR only when it is among the winners */ Assert.Equal(17, w.S.Regions.Count(r => r.Owner == w.TagId["GER"]));
        Assert.Equal(1, Own(w, "SOV", "P_VILNIUS")); Assert.False(w.Diplomacy.Has(w.TagId["GER"], w.TagId["JAP"], TreatyKind.Guarantee)); w.Days(20);
    }
    [Theory(DisplayName = "T07 the borders of Poland and the Baltic states depend on who liberated the east")]
    [InlineData("SOV")]
    [InlineData("USA")]
    public void East(string holder)
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var ww2 = w.S.Wars.First(x => x.Name.Contains("ww2")); foreach (var t in new[] { "SOV", "USA" }) w.War.Enter(ww2, false, w.Tag(t)!.Id, "alliance"); w.RefreshDiplomacy(); short by = w.Tag(holder)!.Id;
        foreach (var area in new[] { "P_BIALYSTOK", "P_VILNIUS", "P_WBELARUS", "P_WUKRAINE", "ESTONIA", "LATVIA", "LITHUANIA" }) foreach (int r in w.Events.Regions(area)) { w.War.ChangeAdmin(w.S.Regions[r], by, false); foreach (int s in w.Map.Regions[r].Sectors) w.Land.SetControl(s, by); }
        Defeat(w, [.. ww2.A.Members.Select(m => w.S.Countries[m].Tag)]); w.Days(5); Assert.Equal("settled", ww2.Result); bool east = holder == "SOV"; string baltic = east ? "SOV" : "LIT";
        Assert.Equal(4, Own(w, east ? "SOV" : "POL", "P_WUKRAINE")); Assert.Equal(1, Own(w, east ? "POL" : "GER", "G_SILESIA")); Assert.Equal(2, Own(w, east ? "POL" : "GER", "G_POMERANIA")); Assert.Equal(1, Own(w, baltic, "LITHUANIA")); Assert.Equal(1, Own(w, baltic, "L_MEMEL"));
        foreach (var t in new[] { "EST", "LAT", "LIT" }) Assert.Equal(!east, w.Tag(t)!.Alive); Assert.Equal(east ? 1 : 0, w.S.Regions.Count(x => w.Map.Regions[x.Id].Cs == "Královec" && x.Owner == w.TagId["SOV"])); w.Days(30);
    }
    [Theory(DisplayName = "T07 Germany is divided only when the USSR and the western powers each hold a considerable part of it")]
    [InlineData(6, true)]
    [InlineData(2, false)]
    [InlineData(15, false)]
    public void TwoGermanies(int eastern, bool divided)
    {
        var w = W.New("1941"); w.Days(1); var ww2 = w.S.Wars.First(x => x.Name.Contains("ww2")); foreach (var t in new[] { "SOV", "USA" }) w.War.Enter(ww2, false, w.Tag(t)!.Id, "alliance"); w.RefreshDiplomacy(); var land = w.Events.Regions("GERMANY").OrderByDescending(r => w.Map.Regions[r].X).ToArray(); Assert.Equal(15, land.Length);
        for (int i = 0; i < land.Length; i++) { short by = w.Tag(i < eastern ? "SOV" : "USA")!.Id; w.War.ChangeAdmin(w.S.Regions[land[i]], by, false); foreach (int s in w.Map.Regions[land[i]].Sectors) w.Land.SetControl(s, by); }
        Defeat(w, [.. ww2.A.Members.Select(m => w.S.Countries[m].Tag)]); w.Days(5); Assert.Equal("settled", ww2.Result); var ger = w.Tag("GER")!; var gdr = w.Tag("GDR")!; Assert.True(ger.Alive); Assert.Equal(divided, gdr.Alive);
        if (!divided) { Assert.True(w.War.Unborn(gdr.Id)); Assert.Equal(15, Own(w, "GER", "GERMANY")); Assert.DoesNotContain(w.S.Log, l => l.Text.Key == "log.divided"); return; }
        int e = Own(w, "GDR", "GERMANY"); Assert.InRange(e, 3, 9); Assert.Equal(15, e + Own(w, "GER", "GERMANY")); Assert.Equal(w.TagId["SOV"], (int)gdr.Overlord); Assert.Equal(w.TagId["USA"], (int)ger.Overlord); Assert.Equal(GovType.Communist, gdr.Gov); Assert.NotEqual(GovType.Communist, ger.Gov); Assert.Single(w.S.Log, l => l.Text.Key == "log.divided");
        foreach (var c in new[] { ger, gdr }) { Assert.Equal(c.Id, w.S.Regions[c.Capital].Owner); Assert.Equal(c.Id, w.S.Regions[c.HomeCapital].Owner); Assert.NotEmpty(c.Goals); }
        w.Days(40); Assert.True(gdr.Alive); Assert.True(gdr.LastMonth.Taxes > 0, $"taxes {gdr.Month.Taxes} {gdr.LastMonth.Taxes}"); Assert.True(w.S.Fired.ContainsKey("ger_two"), $"{w.Now:d} war {w.AnyWar(ger.Id)} exile {ger.Exile} with {string.Join(",", w.S.Countries.Where(c => w.AtWar(c.Id, ger.Id)).Select(c => c.Tag))}"); Assert.Null(w.BalanceError()); Assert.Null(w.PeopleError());
        // unification: the offer accepted by the government in the west
        w.SetHuman(ger, true); w.Events.Fire(w.Content.EventById["ger_unity"], ger, w.TagId["SOV"]); var ev = w.S.Events.First(x => x.Event == "ger_unity" && x.Country == ger.Id); Assert.Equal("", w.Events.Answer(ev.Id, 0)); Assert.False(gdr.Alive); Assert.Equal(15, Own(w, "GER", "GERMANY")); Assert.Equal(-1, (int)ger.Overlord); w.Days(5); Assert.Null(w.BalanceError()); Assert.Null(w.PeopleError());
    }
    [Fact(DisplayName = "T07 a player can sign the draft of the conference as it stands, land of an outsider cannot be given away")]
    public void Conference()
    {
        var w = W.New("1941"); w.Days(1); var ww2 = w.S.Wars.First(x => x.Name.Contains("ww2")); var usa = w.Tag("USA")!; w.SetHuman(usa, true); foreach (var t in new[] { "SOV", "USA" }) w.War.Enter(ww2, false, w.Tag(t)!.Id, "alliance"); w.RefreshDiplomacy();
        foreach (int g in w.Events.Regions("GERMANY")) { w.War.ChangeAdmin(w.S.Regions[g], usa.Id, false); foreach (int q in w.Map.Regions[g].Sectors) w.Land.SetControl(q, usa.Id); } // only a strong member of the winning side leads the conference
        Defeat(w, [.. ww2.A.Members.Select(m => w.S.Countries[m].Tag)]); w.Days(5); Assert.Equal("conference", ww2.Result); var draft = w.War.Draft(ww2);
        CommandResult Sign(List<PeaceTerm> terms) => w.Submit(new Command { Type = "conference", Player = "p", Country = "USA", Payload = { ["war"] = ww2.Id.ToString(), ["terms"] = System.Text.Json.JsonSerializer.Serialize(terms, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }) } });
        int sweden = w.S.Countries[w.TagId["SWE"]].Capital; Assert.Equal("peace.not_held", Sign([new PeaceTerm { Kind = "cede", From = w.TagId["SWE"], To = usa.Id, Regions = [sweden] }]).Reason.Key); Assert.Equal("conference", ww2.Result);
        var r = Sign(draft); Assert.True(r.Ok, r.Reason.Key); Assert.Equal("settled", ww2.Result); Assert.True(w.Tag("AUT")!.Alive); Assert.Equal(w.TagId["SWE"], (int)w.S.Regions[sweden].Owner); w.Days(5); Assert.Null(w.BalanceError());
    }
    [Fact(DisplayName = "T07 the last ally of a defeated state signs only for itself")]
    public void LastAlly()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var war = w.S.Wars.First(x => x.Name.Contains("ww2")); foreach (var t in war.A.Members.Select(m => w.S.Countries[m].Tag).Where(t => t != "ITA").ToArray()) w.War.Capitulate(w.Tag(t)!, false); Assert.Equal([w.TagId["ITA"]], war.A.Members);
        var o = w.Diplomacy.Make("peace", w.TagId["UKG"], w.TagId["ITA"]); o.War = war.Id; o.Terms = [new PeaceTerm { Kind = "white" }]; w.War.SignOffer(o); Assert.True(war.End < 0); Assert.DoesNotContain(w.TagId["ITA"], war.A.Members); Assert.Contains(w.TagId["UKG"], war.D.Members); Assert.True(w.Tag("GER")!.Collapsed);
        w.Days(5); Assert.Equal("settled", war.Result); Assert.True(w.Tag("AUT")!.Alive); Assert.True(w.Tag("ALB")!.Alive); Assert.True(w.Tag("ITA")!.Alive); Assert.Equal(1, Own(w, "ITA", "I_ISTRIA")); Assert.Equal("supervised", w.Tag("GER")!.Status); w.Days(20);
    }
    [Fact(DisplayName = "T07 repeated ceasefires between governments lead to peace")]
    public void SecondCeasefire()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var war = w.S.Wars.First(x => x.Name.Contains("ww2")); w.War.Capitulate(w.Tag("GER")!, false); war.Start -= 24 * 2200; w.War.Ceasefire(war, 60); w.Days(20); Assert.True(war.End < 0); w.War.Ceasefire(war, 60); w.Days(50); Assert.True(war.End >= 0, string.Join(",", war.A.Members.Select(m => w.S.Countries[m].Tag))); Assert.Equal("settled", war.Result);
    }
    [Fact(DisplayName = "T07 two exhausted sides end the war together by a compromise")]
    public void ExhaustedSides()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var war = w.S.Wars.First(x => x.Name.Contains("ww2")); war.Start -= 24 * 2200; w.War.Ceasefire(war, 60); w.War.Ceasefire(war, 60); w.Days(20); Assert.Equal("peace", war.Result);
        Assert.Equal(3, Own(w, "GER", "P_WARTHE")); Assert.True(w.Tag("POL")!.Alive && !w.Tag("POL")!.Exile); Assert.True(Own(w, "POL", "P_GENGOV") > 0); // occupied war goals stay, the capital goes home
        foreach (var t in new[] { "NOR", "BEL", "NED", "FRA" }) Assert.True(w.Tag(t)!.Alive && !w.Tag(t)!.Exile, t); foreach (var r in w.S.Regions) if (r.Admin >= 0 && r.Admin != r.Owner) Assert.True(w.AtWar(r.Admin, r.Owner) || w.S.Wars.Any(x => x.End < 0), $"{r.Id}"); w.Days(20);
    }
    [Fact(DisplayName = "T07 a side that is clearly winning refuses a ceasefire")]
    public void WinnerRefuses()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var war = w.S.Wars.First(x => x.Name.Contains("ww2")); war.Start -= 24 * 2200; var ger = w.Tag("GER")!; var ukg = w.Tag("UKG")!; int Score() => w.Diplomacy.Evaluate(w.Diplomacy.Make("ceasefire", ger.Id, ukg.Id)); int before = Score();
        for (int i = w.S.Divisions.Count - 1; i >= 0; i--) if ((w.S.Divisions[i].Country == ger.Id || w.S.Divisions[i].Country == w.Tag("ITA")!.Id)) w.Land.Surrender(w.S.Divisions[i], ukg); w.Days(2); Assert.True(w.Ai.Ratio(ukg) > 1500, w.Ai.Ratio(ukg).ToString()); int after = Score(); Assert.True(after < before - 60, $"{before} {after}");
    }
    [Fact(DisplayName = "T07 a war without a decision ends after nine years")]
    public void Deadlock()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); var war = w.S.Wars.First(x => x.Name.Contains("ww2")); war.Start -= 24 * 2500; w.Days(20); Assert.True(war.End < 0); war.Start -= 24 * 400; w.Days(20); Assert.Equal("peace", war.Result);
    }
    [Fact(DisplayName = "T07 the defeat of Japan ends its client states and founds Korea")]
    public void Asia()
    {
        var w = W.New("1941"); w.CheckBalance = false; w.Days(1); Defeat(w, "JAP", "MAN", "RNG", "MEN"); w.Days(5); foreach (var t in new[] { "MAN", "RNG", "MEN" }) Assert.False(w.Tag(t)!.Alive, t);
        Assert.Equal(11, Own(w, "CHI", "MANCHURIA")); Assert.Equal(2, Own(w, "CHI", "C_JIANGNAN")); Assert.Equal(1, Own(w, "CHI", "TAIWAN")); Assert.True(w.Tag("KOR")!.Alive); Assert.Equal(4, Own(w, "KOR", "KOREA")); Assert.NotEmpty(w.Tag("KOR")!.Goals); Assert.Equal(10, Own(w, "JAP", "JAPAN")); w.Days(20);
    }
}
