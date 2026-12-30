using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.AI;

[Flags] public enum Delegated { None = 0, Production = 1, Trade = 2, Construction = 4, Research = 8, Armies = 16, Air = 32, Navy = 64, Politics = 128, Recruitment = 256, Diplomacy = 512 }

/// <summary>
/// Planner of states without a player and of offices the player has delegated. Monthly it chooses a national goal, weekly industry,
/// research and recruitment, daily the deployment, every six hours the attacks. It knows foreign troops only through <see cref="Country.Contacts"/>.
/// </summary>
public sealed partial class AiSystem(WorldSim w)
{
    const int G = WorldRules.G; WorldState S => w.S; MapDef Map => w.Map;
    /// <summary>Difficulty changes only the quality of decisions: caution in attack and share of forces used, never goods or combat values.</summary>
    int Caution => S.Settings.Difficulty switch { "very_easy" => 450, "easy" => 200, "hard" => -100, "very_hard" => -200, _ => 0 };
    bool Does(Country c, Delegated d) => !c.HumanControlled || (c.Delegation & (int)d) != 0;
    /// <summary>Limits a player sets for delegated offices: 0 construction crews, 1 imports, 2 people in uniform, 3 reserve of influence (0-100), 4 attacking divisions, 5 changes of production.</summary>
    static int Limit(Country c, int i) => c.HumanControlled ? c.DelegationLimits[i] : i == 3 ? 0 : 1000;
    void Note(Country c, string key, params object[] args) { c.Plan.Log.Add(new LogEntry { Hour = w.Hour, Country = c.Id, Kind = "ai", Text = new(key, args) }); if (c.Plan.Log.Count > 40) c.Plan.Log.RemoveAt(0); }
    /// <summary>What a delegated office did is reported to the player.</summary>
    void Report(Country c, string key, params object[] args) { if (c.HumanControlled) Note(c, key, args); }

    public void Daily(Country c)
    {
        bool week = w.Day % 7 == c.Id % 7, month = w.Day % 30 == c.Id % 30; if (!c.HumanControlled && (month || c.Plan.Reviewed == 0)) Strategy(c);
        if (c.Exile) { if (Does(c, Delegated.Armies)) Deploy(c); return; }
        if (w.AnyWar(c.Id) && Does(c, Delegated.Construction)) Evacuate(c);
        if (week)
        {
            if (Does(c, Delegated.Production)) Production(c); if (Does(c, Delegated.Construction)) Build(c); if (Does(c, Delegated.Recruitment)) Recruit(c); if (Does(c, Delegated.Politics)) Government(c); if (Does(c, Delegated.Armies)) Commanders(c);
            if (!c.HumanControlled) Staff(c);
        }
        if (Does(c, Delegated.Research) && c.Research.Count < w.Research.Slots(c)) Research(c); if (month && Does(c, Delegated.Diplomacy)) Foreign(c); if (month && !c.HumanControlled) Budget(c);
        if (month) { Shipyards(c); Bureau(c); w.Officers.Honour(c); } Strikes(c); Deploy(c); Plans(c); if (Does(c, Delegated.Air)) AirForce(c); if (w.Day % 3 == c.Id % 3 && Does(c, Delegated.Navy)) Fleet(c); if (week && Does(c, Delegated.Armies)) { Overseas(c); Airdrop(c); }
    }

    // ---------------------------------------------------------------- national goal
    void Strategy(Country c)
    {
        var p = c.Plan; bool war = w.AnyWar(c.Id); int home = w.War.HomeShare(c); bool grim = c.Gov is GovType.Fascist or GovType.Military or GovType.Communist; int claims = c.Flags.Keys.Count(k => k.StartsWith("claim."));
        var s = new SortedDictionary<string, int> { ["develop"] = 440 - (int)c.Threat / 5 + (war ? -300 : 0), ["arm"] = 120 + (int)c.Threat * 2 / 5 + (grim ? 160 : 0) + claims * 60 + (war ? 150 : 0), ["defend"] = (war ? 520 : 60) + (int)c.Threat / 3 + (900 - home), ["attack"] = war ? 380 + (grim ? 150 : 40) + (int)Math.Clamp((Ratio(c) - 1000) / 5, -300, 350) : grim ? claims * 90 : 0, ["rebuild"] = war ? 0 : c.I(Ind.Weariness) / 2 + Damage(c) };
        var best = s.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).First(); int now = s.GetValueOrDefault(p.Goal); p.Reviewed = w.Hour + 1; if (best.Key != p.Goal && best.Value * 100 > now * 115) { p.Goal = best.Key; p.Since = w.Hour; Note(c, "ai.goal", "@ai.g_" + best.Key, best.Value, now); } p.Score = s[p.Goal]; p.Reason = string.Join(", ", s.Select(x => $"{x.Key} {x.Value}"));
    }
    int Damage(Country c) { long d = 0, n = 1; foreach (int r in w.RegionsOf[c.Id]) for (int b = 0; b < (int)Bld.Count; b++) if (S.Regions[r].B[b] > 0) { d += S.Regions[r].Dmg[b]; n++; } return (int)(d / n); }
    /// <summary>Own side against all enemies, permille.</summary>
    public int Ratio(Country c) { long me = 1, foe = 1; for (int i = 0; i < w.N; i++) if (w.AtWar(c.Id, i)) foe += w.War.Power(i); else if (i == c.Id || w.War.SameSide(c.Id, i)) me += w.War.Power(i); return (int)Math.Min(9000, me * 1000 / foe); }
    bool Arming(Country c) => c.Plan.Goal is "arm" or "defend" or "attack";

    // ---------------------------------------------------------------- industry
    public long EquipmentNeed(Country c, Good g)
    {
        // full tables of all divisions with a reserve, minus what units and depots already have
        int k = (int)g - (int)Good.SmallArms; long want = 0, have = w.National(c.Id, g) / 1000; if (g <= Good.HeavyTanks) foreach (var d in S.Divisions) { if (d.Country != c.Id) continue; int e = w.Land.Stats(d).Eq[k]; want += e; have += Math.Min(e, d.Eq[k]); } else foreach (var a in S.Wings) if (a.Country == c.Id && a.Type == g) { want += a.Max; have += a.Planes; } int reserve = w.AnyWar(c.Id) ? 35 : Arming(c) ? 25 : 8; long miss = want - have; return miss > 0 ? miss + want * reserve / 100 : (miss + want * reserve / 100) / 3;
    }
    void Production(Country c)
    {
        var lines = new List<Line>(); foreach (var l in S.Lines) if (l.Country == c.Id && S.Regions[l.Region].Admin == c.Id && S.Regions[l.Region].B[(int)l.Plant] > 0) lines.Add(l); if (lines.Count == 0) return;
        foreach (var plant in new[] { Bld.CivilFactory, Bld.Engineering, Bld.ArmsFactory, Bld.VehiclePlant, Bld.AircraftPlant, Bld.Shipyard })
        {
            var ls = lines.Where(l => l.Plant == plant).ToList(); if (ls.Count == 0) continue; var want = new SortedDictionary<int, long>(); for (int i = 0; i < w.Rules.Products.Length; i++) { var p = w.Rules.Products[i]; if (p.Plant != plant || !w.HasTech(c, p.Tech)) continue; long n = Wanted(c, p); if (n > 0) want[i] = n; } if (want.Count == 0) continue;
            // rolling stock never takes more than a third of the engineering works
            foreach (int i in want.Keys.Where(i => w.Rules.Products[i].Good == Good.Trains).ToList()) { long rest = want.Values.Sum() - want[i]; if (rest > 0) want[i] = Math.Min(want[i], rest / 2); }
            long sum = want.Values.Sum(); int total = ls.Sum(l => S.Regions[l.Region].B[(int)plant]); var have = new SortedDictionary<int, long>(); foreach (var l in ls) have[l.Product] = have.GetValueOrDefault(l.Product) + S.Regions[l.Region].B[(int)plant] * 1000L;
            int recent = c.HumanControlled ? lines.Count(l => w.Hour - l.SinceHour < 24 * 45 && l.SinceHour > 0) : 0; for (int moves = 1 + ls.Count / 5; moves > 0; moves--)
            {
                int to = -1; long gap = 0; foreach (var (p, n) in want) { long goal = total * 1000L * n / sum, miss = goal - have.GetValueOrDefault(p); if (miss > gap) { gap = miss; to = p; } } if (to < 0 || c.HumanControlled && recent * 1000 >= lines.Count * Limit(c, 5)) break; Line? pick = null; long over = 0; foreach (var l in ls) { if (l.Product == to || w.Hour - l.SinceHour < 24 * 45 && want.ContainsKey(l.Product)) continue; long lv = S.Regions[l.Region].B[(int)plant] * 1000L; long goal = total * 1000L * want.GetValueOrDefault(l.Product) / sum, extra = have[l.Product] - goal; if (extra < lv * 6 / 10 || gap < lv * 4 / 10 && want.ContainsKey(l.Product)) continue; if (w.Rules.Products[l.Product].Ship != null && l.Work > w.Rules.Products[l.Product].Work * 300L) continue; long sc = extra * 1000 - l.Experience; if (sc > over) { over = sc; pick = l; } } if (pick == null) break; long pl = S.Regions[pick.Region].B[(int)plant] * 1000L; have[pick.Product] -= pl; have[to] = have.GetValueOrDefault(to) + pl; w.Commands.SetProduct(c, pick, to); recent++; Report(c, "ai.product", $"#r{pick.Region}", "@prod." + w.Rules.Products[to].Id);
            }
        }
    }
    /// <summary>Weight of a product in work units: what is missing for about ninety days.</summary>
    long Wanted(Country c, ProductDef p)
    {
        long Cover(Good g, int days, long extra) { long use = c.Need[(int)g] + extra; long need = use * days - Math.Max(0, w.National(c.Id, g) - use * 12); return Math.Max(use * 8, need) / 1000 * p.Work / days * 90; }
        if (p.Ship is { } sh) { bool coast = w.RegionsOf[c.Id].Any(r => Map.Regions[r].PortZone >= 0); if (!coast) return 0; long miss = w.Logistics.MissingMerchants.GetValueOrDefault(c.Id); bool war = w.AnyWar(c.Id); int mine = 0; foreach (var s in S.Ships) if (s.Country == c.Id && s.Class == sh) mine++; bool big = c.Plan.Goal != "develop" && w.War.Power(c.Id) > 6000; long lossy = c.MerchantsLost * 3; return sh switch { ShipClass.Transport => 200 + miss * 90 + lossy * 20 + (c.Merchants < 20 ? 500 : 0), ShipClass.Escort => war ? 400 + lossy * 15 : 120, ShipClass.Destroyer => big ? 350 : 120, ShipClass.Submarine => big ? war ? 700 : 250 : 40, ShipClass.LightCruiser => big ? 220 : 10, ShipClass.HeavyCruiser => big ? 90 : 0, ShipClass.Battleship => big && !war && mine < 8 ? 140 : 0, ShipClass.Carrier => big && mine < 12 ? 180 : 0, _ => 0 }; }
        switch (p.Good)
        {
            case Good.Consumer: case Good.Uniforms: case Good.SpareParts: return Cover(p.Good, 60, p.Good == Good.Uniforms ? 40 : 0);
            case Good.Materials: { long q = 3000; foreach (var x in S.Projects) if (x.Country == c.Id) q += w.Economy.ProjectWant(x, 0); q -= w.National(c.Id, Good.Materials) / 2; return Math.Max(200, q / 1000 * p.Work * 2); }
            case Good.Components: { long q = c.Need[(int)Good.Components] * 60; foreach (var x in S.Projects) if (x.Country == c.Id) q += w.Economy.ProjectWant(x, 2) * 2; q -= w.National(c.Id, Good.Components); return Math.Max(c.Need[(int)Good.Components] * 10 / 1000 * p.Work, q / 1000 * p.Work) + 100; }
            case Good.Trains: { long own = w.Logistics.TrainsOwned(c.Id), goal = 10 + w.RegionsOf[c.Id].Count * 3 + c.TrainsBusy * 13 / 10; return goal > own ? (goal - own) * p.Work / 3 : 40; }
            case Good.Munitions: { long q = 0; int n = 0; foreach (var d in S.Divisions) if (d.Country == c.Id) { q += w.Land.Stats(d).MunFight; n++; } bool war = w.AnyWar(c.Id); long goal = q * (war ? 40 : Arming(c) ? 22 : 10), have = w.National(c.Id, Good.Munitions); q = goal - have; int urgent = war && goal > 0 ? (int)Math.Clamp(5 - have * 8 / goal, 1, 5) : 1; return Math.Max(n * 6, q / 1000 * p.Work * urgent); }
        }
        if (p.Good is >= Good.Fighters and <= Good.ReconPlanes) { long miss = EquipmentNeed(c, p.Good); int wings = 0; foreach (var a in S.Wings) if (a.Country == c.Id && a.Type == p.Good) wings++; int b = p.Good switch { Good.Fighters => 40, Good.Bombers => 22, Good.NavalPlanes => c.Merchants > 60 ? 10 : 0, Good.TransportPlanes => 4, _ => 4 }; return Math.Max(b * p.Work * (Arming(c) ? 2 : 1), miss * p.Work); }
        long m = EquipmentNeed(c, p.Good); if (p.Good is Good.LightTanks or Good.MediumTanks or Good.HeavyTanks && m <= 0) return Arming(c) ? 30 * p.Work / 10 : 0; return Math.Max(4L * p.Work, m * p.Work);
    }

    // ---------------------------------------------------------------- construction
    void Build(Country c)
    {
        int crews = (w.Economy.CrewsOf(c) * Limit(c, 0) + 999) / 1000, run = 0; if (crews == 0) return; foreach (var p in S.Projects) if (p.Country == c.Id) run++; var regs = w.RegionsOf[c.Id]; if (regs.Count == 0) return;
        foreach (int i in regs) { if (run >= crews * 2) return; var r = S.Regions[i]; for (int b = 0; b < (int)Bld.Count; b++) if (r.B[b] > 0 && r.Dmg[b] > 350 && !w.BattleAt.Keys.Any(s => Map.SectorRegion[s] == i) && w.Economy.Start(c, i, (Bld)b, true, out _) != null) { run++; Report(c, "ai.repair", "@bld." + (Bld)b, $"#r{i}"); break; } }
        if (run > crews) return; bool war = w.AnyWar(c.Id); var opt = new List<(long score, int region, Bld b)>(); long Site(int i, bool city = true) { var r = S.Regions[i]; long idle = (r.IdleBasic + r.IdleSkilled) * 1000 / Math.Max(1, r.Workforce); return (city ? r.Development / 2 : 200) + idle + r.Labour / 4 + r.B[(int)Bld.Railway] * 25 - r.Unrest / 2 - (war && Border(c, i) ? 500 : 0) - (r.Owner != c.Id ? 400 : 0); }
        void Best(Bld b, long weight, Func<int, long> site) { if (weight <= 0) return; int best = -1; long bs = 0; foreach (int i in regs) { if (S.Regions[i].B[(int)b] >= w.Rules.Buildings[(int)b].Max) continue; long v = site(i); if (v > bs) { bs = v; best = i; } } if (best >= 0) opt.Add((weight * 1000 + bs, best, b)); }
        long pop = 1, en = 0, gd = 0; foreach (int i in regs) { var r = S.Regions[i]; long v = r.Civilians / 1000; pop += v; en += v * r.Energy; gd += v * r.Goods; } int energy = (int)(en / pop), goods = (int)(gd / pop); bool arm = Arming(c); var sh = w.Logistics.Shortages.GetValueOrDefault(c.Id);
        Best(Bld.PowerPlant, energy < 960 ? 300 + (960 - energy) : 40, i => 1300 - S.Regions[i].Energy + S.Regions[i].Hydro / 2 + Site(i) / 4); Best(Bld.CivilFactory, goods < 850 ? 160 + (850 - goods) / 2 : c.Plan.Goal is "develop" or "rebuild" ? 230 : 110, i => Site(i)); Best(Bld.Engineering, Short(Good.Components) ? 330 : 130, i => Site(i)); Best(Bld.ArmsFactory, arm ? 330 : 60, i => Site(i)); Best(Bld.VehiclePlant, arm ? 210 : 40, i => Site(i)); Best(Bld.AircraftPlant, arm ? 230 : 40, i => Site(i));
        long steelUse = c.Need[(int)Good.Steel], steelMade = 0; foreach (int i in regs) steelMade += S.Regions[i].Eff(Bld.Steelworks) * 2L; bool ore = w.National(c.Id, Good.Iron) > c.Need[(int)Good.Iron] * 10; Best(Bld.Steelworks, Short(Good.Steel) && ore ? 340 : 70, i => Site(i) + S.Regions[i].Deposit[0] / 40 + S.Regions[i].Deposit[1] / 20); _ = steelUse; _ = steelMade; Best(Bld.Mine, Short(Good.Iron) || Short(Good.Coal) || Short(Good.Copper) || Short(Good.Aluminium) || Short(Good.Oil) ? 350 : 80, i => { long v = 0; var r = S.Regions[i]; for (int d = 0; d < 8; d++) { var g = EconomySystem.DepositGoods[d]; if (g is Good.Timber or Good.Rubber || r.Deposit[d] <= 0) continue; long lv = 1 + r.Deposit[d] / 6000; if (r.B[(int)Bld.Mine] < lv * 3 / 2) v += r.Deposit[d] / 10 / lv * (Short(g) ? 3 : 1); } return v; });
        Best(Bld.Refinery, Short(Good.Fuel) && w.National(c.Id, Good.Oil) > c.Need[(int)Good.Oil] * 15 ? 330 : 30, i => Site(i) + S.Regions[i].Deposit[2] / 20); Best(Bld.Agriculture, Short(Good.Food) ? 360 : 60, i => S.Regions[i].Farm / 20); if (sh != null) { var cap = sh.Where(x => x.Why == "short.capacity").GroupBy(x => x.Region).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault(); if (cap != null) { int i = cap.Key; if (S.Regions[i].Admin == c.Id) { bool sea = Map.Regions[i].PortZone >= 0 && S.Regions[i].B[(int)Bld.Port] < 3; opt.Add((320_000 + cap.Count() * 4000, i, sea ? Bld.Port : S.Regions[i].B[(int)Bld.Railway] < 10 ? Bld.Railway : Bld.LogisticsHub)); } } }
        Best(Bld.Railway, 90, i => (S.Regions[i].B[(int)Bld.Railway] < 4 ? 300 : 0) + S.Regions[i].Civilians / 20000); Best(Bld.Hospital, 100, i => S.Regions[i].Health < 750 ? S.Regions[i].Civilians / 20000 : 0); Best(Bld.University, 60, i => S.Regions[i].B[(int)Bld.University] < 3 ? S.Regions[i].Development : 0); Best(Bld.Research, 90 + S.Regions[c.Capital].Development / 10, i => S.Regions[i].B[(int)Bld.Research] < 5 ? Site(i) : 0);
        if (arm || c.Threat > 250) { Best(Bld.Fort, (c.Plan.Goal == "defend" ? 260 : 90) + c.Threat / 5, i => Border(c, i) && S.Regions[i].B[(int)Bld.Fort] < 4 ? 500 + Foe(c, i) : 0); Best(Bld.Airfield, 120, i => Border(c, i) && S.Regions[i].B[(int)Bld.Airfield] < 3 ? 400 : 0); Best(Bld.AntiAirDefence, war ? 170 : 60, i => S.Regions[i].B[..10].Sum() * 10 - S.Regions[i].B[(int)Bld.AntiAirDefence] * 60); }
        if (c.Merchants > 40) Best(Bld.Shipyard, c.MerchantsLost > 5 || w.Logistics.MissingMerchants.GetValueOrDefault(c.Id) > 5 ? 300 : 90, i => Map.Regions[i].PortZone >= 0 ? Site(i) : 0);
        // the treasury limits peace-time plans
        if (c.Treasury < c.LastMonth.Taxes / 4 && !war) crews = Math.Max(1, crews / 2); foreach (var (score, region, b) in opt.OrderByDescending(x => x.score + StableHash.Of(x.b + ":" + w.Day / 7 + c.Tag) % 90 * 1000).ThenBy(x => x.region).ThenBy(x => x.b)) { if (run > crews) break; var p = w.Economy.Start(c, region, b, false, out _); if (p != null) { run++; Report(c, "ai.build", "@bld." + b, $"#r{region}"); if (crews > run * 2) p.Crews = 2; } }
        bool Short(Good g) { long use = c.Need[(int)g]; return use > 30 && w.National(c.Id, g) < use * 9; }
    }
    bool Border(Country c, int region) { foreach (int q in Map.Regions[region].Neighbours) { int a = S.Regions[q].Admin; if (a >= 0 && a != c.Id && !w.Allied(a, c.Id)) return true; } return false; }
    long Foe(Country c, int region) { long v = 0; foreach (int q in Map.Regions[region].Neighbours) { int a = S.Regions[q].Admin; if (a >= 0 && a != c.Id && !w.Allied(a, c.Id)) v = Math.Max(v, w.AtWar(a, c.Id) ? 900 : Math.Max(0, 300 - w.Opinion(a, c.Id)) * Math.Min(3000, w.War.Power(a) * 1000 / (w.War.Power(c.Id) + 1)) / 1000); } return v; }

    /// <summary>Works in the path of the enemy are dismantled and moved inland while trains can still leave.</summary>
    void Evacuate(Country c)
    {
        if (w.RegionsOf[c.Id].Count < 15 || w.War.HomeShare(c) > 980) return; int best = -1; long bs = 0; foreach (int r in w.RegionsOf[c.Id]) { if (S.Regions[r].Owner != c.Id || !EconomySystem.Movable.Any(b => S.Regions[r].B[(int)b] > 0)) continue; long v = 0; foreach (int s in Map.Regions[r].Sectors) foreach (var l in Map.Links[s]) if (w.AtWar(c.Id, S.Control[l.To])) v += 50 + foeAtRegion(l.To); if (v > bs) { bs = v; best = r; } }
        if (best < 0) return; foreach (var b in EconomySystem.Movable) if (S.Regions[best].B[(int)b] > 0 && w.Economy.Evacuate(c, best, b) == "") { Report(c, "ai.evacuate", "@bld." + b, $"#r{best}"); return; }
        long foeAtRegion(int s) { long f = 0; foreach (var x in c.Contacts) if (x.Sector == s && x.Hour > w.Hour - 120) f += x.Strength; return f; }
    }

    // ---------------------------------------------------------------- research
    void Research(Country c)
    {
        bool sea = c.Merchants > 40, arm = Arming(c); int now = w.Now.Year * 12 + w.Now.Month; int best = -1; long bs = 0;
        for (int i = 0; i < w.Rules.Techs.Length; i++)
        {
            if (c.Tech[i] == 1) continue; var t = w.Rules.Techs[i]; int early = t.Year * 12 - now; if (early > 14 || w.Research.CanStart(c, i) != "") continue; int v = t.Branch switch { "industry" => 130, "construction" => 85, "energy" => t.Id.StartsWith("synthetic") ? w.National(c.Id, Good.Oil) < c.Need[(int)Good.Oil] * 20 ? 120 : 15 : 95, "agriculture" => 80, "transport" => 90, "logistics" => arm ? 95 : 50, "medicine" => 75, "communication" => 70, "electronics" => 65, "land" => arm ? 125 : 70, "armour" => arm && w.War.Power(c.Id) > 5000 ? 100 : 15, "aviation" => arm ? 105 : 45, "naval" => sea ? arm ? 85 : 45 : 0, "recon" => 50, "organisation" => 80, "doctrine" => arm ? 90 : 40, "special" => c.I(Ind.Stability) > 300 && w.War.Power(c.Id) > 15000 ? 40 : 5, _ => 40 };
            long s = v * 1000L / (100 + Math.Max(0, early) * 8) * 100 / (60 + t.Cost) + StableHash.Of(t.Id + c.Tag) % 60; if (s > bs) { bs = s; best = i; }
        }
        if (best >= 0) { c.Research.Add(new ResearchJob { Tech = best, Started = w.Hour }); Report(c, "ai.research", "@tech." + w.Rules.Techs[best].Id); }
    }

    // ---------------------------------------------------------------- recruitment and patterns
    void Recruit(Country c)
    {
        if (c.Templates.Count == 0) return; if (RaisePara(c)) return; ImproveTemplates(c); int have = 0, training = 0; foreach (var d in S.Divisions) if (d.Country == c.Id) { have++; if (d.Mode == DivMode.Training) training++; } bool war = w.AnyWar(c.Id); var t = Pattern(c, have); var st = w.Land.Stats(c.Id, t.Id); long people = w.Politics.DraftLimit(c), max = people * Math.Min(war ? 750 : 550, Limit(c, 2)) / 1000 / Math.Max(4000, st.Men); long arms = 0; foreach (int r in w.RegionsOf[c.Id]) arms += S.Regions[r].B[(int)Bld.ArmsFactory]; long made = 6 + arms * (war ? 7 : Arming(c) ? 5 : 3); /* a populous state without an arms industry fights with the rifles it has or is given */ if (war && made * 3 < max) made = Math.Max(made, Math.Min(170, have + w.National(c.Id, Good.SmallArms) / 1000 / Math.Max(1, st.Eq[0] * 2))); max = Math.Min(max, made); /* a war of choice abroad is fought with a part of the reserves */ if (c.Flags.ContainsKey("limited_war") && w.War.HomeShare(c) > 900) max = max * 45 / 100; if (c.LastMonth.Taxes > 0 && c.LastMonth.Army * 100 > c.LastMonth.Taxes * (war ? 95 : Arming(c) ? 50 : 28)) return;
        if (c.Mobilised < 1000 && war) c.Mobilised = 1000; else if (!war) c.Mobilised = c.Threat > 600 && Arming(c) ? 500 : 0; int room = (int)Math.Min(max - have, (war ? 3 + arms / 6 + max / (have * 5 < max * 3 ? 4 : have * 5 < max * 4 ? 7 : 14) : Arming(c) ? 1 + arms / 8 + max / 25 : 1 + arms / 30) - training); if (room <= 0) return;
        long guns = w.National(c.Id, Good.SmallArms) / 1000; int region = c.Capital; int bs = -1; foreach (int r in w.RegionsOf[c.Id]) { var x = S.Regions[r]; if (x.Owner != c.Id || war && Border(c, r) && w.RegionsOf[c.Id].Count > 3) continue; int v = x.B[(int)Bld.Barracks] * 3 + x.B[(int)Bld.TrainingCentre] * 6 + (r == c.Capital ? 2 : 0) + (int)(x.Civilians / 2_000_000); if (v > bs && Map.DistRegions(r, c.Capital) < 2500) { bs = v; region = r; } }
        for (int i = 0; i < room; i++) { if (guns < st.Eq[0] * 7 / 10) break; if (w.Land.Raise(c, t.Id, region, w.Commands.DivisionName(c, t)) == null) { long need = st.Men / 2; if (w.Politics.InUniform(c) + need < people) w.Politics.Draft(c, need); break; } Report(c, "ai.raise", t.Name, $"#r{region}"); guns -= st.Eq[0]; }
    }
    Template Pattern(Country c, int have) { int fast = 0; foreach (var d in S.Divisions) if (d.Country == c.Id && w.Land.Stats(d).Mobile) fast++; Template inf = c.Templates[0], mob = inf; foreach (var t in c.Templates) { if (t.Retired) continue; if (w.Land.Stats(c.Id, t.Id).Mobile) mob = t; } long tanks = (w.National(c.Id, Good.LightTanks) + w.National(c.Id, Good.MediumTanks)) / 1000; return mob != inf && fast * 7 < have && tanks > w.Land.Stats(c.Id, mob.Id).Eq[5] + w.Land.Stats(c.Id, mob.Id).Eq[6] ? mob : inf; }
    /// <summary>Artillery, support companies and newer armour are added when the industry really supplies them.</summary>
    void ImproveTemplates(Country c)
    {
        if (w.Day % 28 != c.Id % 28) return; var t = c.Templates[0]; bool Rich(Good g, int per) => EquipmentNeed(c, g) < 0 && w.National(c.Id, g) / 1000 > (long)w.DivCount[c.Id] * per; bool changed = false; if (Rich(Good.Support, 4)) { foreach (var b in new[] { Bat.Engineer, Bat.Signals, Bat.Medical }) if (t.Support[(int)b] == 0 && t.Support.Sum() < 4) { t.Support[(int)b] = 1; changed = true; break; } } if (!changed && t.Line[(int)Bat.Artillery] < 4 && t.Line.Sum() < TemplateStats.MaxLine && Rich(Good.Artillery, 8)) { t.Line[(int)Bat.Artillery]++; changed = true; } if (!changed && t.Support[(int)Bat.AntiAir] == 0 && t.Support.Sum() < 5 && Rich(Good.AntiAir, 6)) { t.Support[(int)Bat.AntiAir] = 1; changed = true; }
        foreach (var m in c.Templates) if (!changed && m.Line[(int)Bat.LightArmour] > 0 && w.HasTech(c, "medium_armour") && w.National(c.Id, Good.MediumTanks) / 1000 > 30) { m.Line[(int)Bat.LightArmour]--; m.Line[(int)Bat.MediumArmour]++; changed = true; }
        // tank destroyers join the armoured divisions when the factories have made enough of them
        foreach (var m in c.Templates) { if (changed || m.Retired) break; int used = 0; foreach (var d in S.Divisions) if (d.Country == c.Id && d.Template == m.Id) used++; foreach (var (tank, hunter, good) in new[] { (Bat.MediumArmour, Bat.MediumHunter, Good.MediumTanks), (Bat.LightArmour, Bat.LightHunter, Good.LightTanks) }) if (m.Line[(int)tank] > 0 && m.Line[(int)hunter] == 0 && used > 0 && w.Bureau.Have(c, good, BureauSystem.Hunter) / 1000 >= used * 12 + 12) { var line = (int[])m.Line.Clone(); line[(int)hunter]++; if (line.Sum() > TemplateStats.MaxLine || TemplateStats.Regiments(line) > 5) continue; m.Line = line; changed = true; break; } } if (changed) { w.Land.TemplateChanged(c.Id); Note(c, "ai.template"); }
    }
    void Commanders(Country c)
    {
        // every forty divisions form an army; the best free general gets the biggest one
        if (c.HumanControlled) return; int n = Math.Max(1, (w.DivCount[c.Id] + 11) / 12); int armies = c.Armies.Count(a => !a.Group); while (armies < Math.Min(n, 40)) c.Armies.Add(new Army { Id = w.Id(), Name = $"@army.n|{++armies}" }); var ids = c.Armies.Where(a => !a.Group).Select(a => a.Id).ToArray(); var line = c.Armies.Where(a => !a.Group && StrikeOf(a) == null).Select(a => a.Id).ToArray(); if (line.Length == 0) line = ids; var size = ids.ToDictionary(i => i, _ => 0); foreach (var d in S.Divisions) if (d.Country == c.Id && d.Army >= 0 && size.ContainsKey(d.Army)) size[d.Army]++; foreach (var d in S.Divisions) if (d.Country == c.Id && (d.Army < 0 || !size.ContainsKey(d.Army))) { int k = line.MinBy(i => size[i] * 100 + Array.IndexOf(ids, i)); d.Army = k; size[k]++; }
        var used = c.Armies.Select(a => a.Commander).ToHashSet(); foreach (var a in c.Armies) if (a.Commander < 0 && !a.Group) { var g = c.Commanders.Where(x => x.Branch == "land" && !used.Contains(x.Id)).OrderByDescending(x => x.Organisation + x.Planning + x.Mobile + x.Defence).ThenBy(x => x.Id).FirstOrDefault(); if (g == null) break; a.Commander = g.Id; used.Add(g.Id); }
    }

    // ---------------------------------------------------------------- government
    void Government(Country c)
    {
        bool war = w.AnyWar(c.Id); foreach (var post in Politics.PoliticsSystem.Posts) { if (post == "head" || c.I(Ind.Influence) < 180 + Limit(c, 3) * 10) break; if (c.Cabinet.Any(m => m.Post == post)) continue; var l = w.Politics.Candidates(c, post); int b = 0; for (int i = 1; i < l.Count; i++) if (l[i].Skill + l[i].Loyalty / 3 > l[b].Skill + l[b].Loyalty / 3) b = i; w.Politics.Appoint(c, post, b); Report(c, "ai.appoint", "@post." + post); break; }
        if (c.I(Ind.Influence) < 220 + Limit(c, 3) * 10) return; int trust = c.I(Ind.Trust); bool arm = Arming(c); string? Up(LawKind k, int max) { var cur = w.Rules.Laws[c.Laws[(int)k].Current].Level; var l = w.Rules.LawsByKind[(int)k]; return cur < max && cur + 1 < l.Length ? l[cur + 1].Id : null; } string? Down(LawKind k, int min) { var cur = w.Rules.Laws[c.Laws[(int)k].Current].Level; return cur > min && cur > 0 ? w.Rules.LawsByKind[(int)k][cur - 1].Id : null; }
        long room = w.Politics.DraftLimit(c) - w.Politics.InUniform(c); long need = 0; foreach (var d in S.Divisions) if (d.Country == c.Id) need += w.Land.Stats(d).Men - d.Men; int short_ = w.Logistics.Shortages.TryGetValue(c.Id, out var sh) ? sh.Count(x => x.Good is Good.Food or Good.Consumer) : 0; var wish = new List<string?>();
        if (trust < 380) { wish.Add(Up(LawKind.Health, 2)); wish.Add(Down(LawKind.WorkHours, 1)); wish.Add(war ? null : Down(LawKind.Taxes, 1)); if (!war) wish.Add(Down(LawKind.Conscription, 1)); } if (arm && (room < 40000 || need > room)) wish.Add(Up(LawKind.Conscription, war ? 4 : 2)); if (arm) { wish.Add(Up(LawKind.Economy, war ? 4 : c.Plan.Goal == "arm" ? 3 : 2)); wish.Add(Up(LawKind.Industry, 2)); wish.Add(Up(LawKind.ResearchPolicy, 2)); } if (war) { wish.Add(Up(LawKind.Taxes, 3)); wish.Add(Up(LawKind.WorkHours, 2)); if (short_ > 6) wish.Add(Up(LawKind.Rationing, 2)); } else { wish.Add(Down(LawKind.Rationing, 0)); if (!arm) { wish.Add(Down(LawKind.Economy, 0)); wish.Add(Up(LawKind.Education, 2)); wish.Add(Up(LawKind.Health, 2)); if (c.Mobilised == 0 && c.Threat < 150) wish.Add(Down(LawKind.Conscription, 1)); } } if (w.RegionsOf[c.Id].Any(r => S.Regions[r].Resistance > 450)) wish.Add(Down(LawKind.Occupation, 0));
        foreach (var id in wish) if (id != null && w.Politics.CanPass(c, w.Rules.Laws[w.Rules.LawIndex[id]]) == "") { w.Politics.Pass(c, id); Report(c, "ai.law", "@law." + id); return; }
    }
    void Budget(Country c)
    {
        long inc = Math.Max(1, c.LastMonth.Taxes), out_ = c.LastMonth.Spending; bool war = w.AnyWar(c.Id); int bal = (int)Math.Clamp((inc - out_) * 1000 / inc, -3000, 1000); int trust = c.I(Ind.Trust); if (bal < -100 && !war || bal < -400) { c.TaxRate = Math.Min(war ? 850 : 700, c.TaxRate + 40); if (trust > 450) c.SocialRate = Math.Max(300, c.SocialRate - 30); if (bal < -500) c.ResearchRate = Math.Max(250, c.ResearchRate - 50); } else if (bal > 150 && c.Debt < inc * 12) { if (trust < 500) { c.TaxRate = Math.Max(350, c.TaxRate - 30); c.SocialRate = Math.Min(800, c.SocialRate + 40); } else c.ResearchRate = Math.Min(900, c.ResearchRate + 40); } c.Priority = war ? [0, 3, 2, 1, 4, 5, 6] : [0, 1, 2, 3, 4, 5, 6]; c.CivilShare = war ? c.WarWill < 400 ? 250 : 150 : 300; c.CivilShare = Math.Max(c.CivilShare, w.Promises.SharePromised(c));
    }

    // ---------------------------------------------------------------- foreign policy
    void Foreign(Country c)
    {
        var dip = w.Diplomacy; int budget = c.I(Ind.Influence) < Limit(c, 3) * 10 ? 0 : 2; bool war = w.AnyWar(c.Id); Country? danger = null; long worst = 250; Country? friend = null; long best = 150;
        for (int i = 0; i < w.N; i++) { var o = S.Countries[i]; if (o == c || !o.Alive || o.Exile || w.AtWar(c.Id, i)) continue; int op = w.Opinion(c.Id, i); bool near = Near(c, o); long pw = Math.Min(4000, w.War.Power(i) * 1000 / (w.War.Power(c.Id) + 1)); if (near && op < 100 && !w.Allied(c.Id, i)) { long d = pw * (300 - op) / 1000; if (d > worst) { worst = d; danger = o; } } if (op > 100) { long f = op + pw / 10; if (f > best && !w.Allied(c.Id, i)) { best = f; friend = o; } } }
        if (danger != null && !war && budget > 0) { var o = dip.Make("nonaggression", c.Id, danger.Id); o.Days = 1825; if (dip.Invalid(o) == "" && w.Opinion(c.Id, danger.Id) > -600) { dip.Send(o); Report(c, "ai.offer", "@offer.nonaggression", "$" + danger.Tag); budget--; } else if (budget > 0 && c.I(Ind.Influence) > 250) { dip.Act(c, danger, "improve"); budget--; } }
        if (danger != null && c.Overlord < 0 && dip.AllianceOf(c.Id) == null && S.Settings.AiMode == "open") { var a = S.Alliances.Where(x => x.Active && x.Members.All(m => w.Opinion(c.Id, m) > -50) && !x.Members.Contains(danger.Id)).OrderByDescending(x => x.Members.Sum(m => w.War.Power(m))).ThenBy(x => x.Id).FirstOrDefault(); if (a != null) { var o = dip.Make("join", c.Id, a.Leader); if (dip.Invalid(o) == "") { dip.Send(o); budget--; } } }
        if (friend != null && budget > 0 && c.I(Ind.Influence) > 300) { dip.Act(c, friend, "improve"); Report(c, "ai.improve", "$" + friend.Tag); budget--; }
        // help to allies who fight while the state itself is safe
        if (!war && budget > 0 && w.War.Power(c.Id) > 4000) foreach (var o in S.Countries) if (o.Alive && !o.Exile && w.AnyWar(o.Id) && w.Opinion(c.Id, o.Id) > 250 && !dip.Has(c.Id, o.Id, TreatyKind.MilitaryAid) && w.National(c.Id, Good.Munitions) > c.Need[(int)Good.Munitions] * 60 + 30000) { var f = dip.Make("milaid", c.Id, o.Id); f.Good = Good.Munitions; f.Daily = 800; f.Days = 180; if (dip.Invalid(f) == "") dip.Send(f); break; }
        if (war && c.WarWill < 260 && !c.HumanControlled) for (int i = 0; i < w.N; i++) if (w.AtWar(c.Id, i) && w.War.HomeShare(c) > 300) { var x = dip.CommonWar(c.Id, i); if (x == null || w.War.Total(x) || w.War.Speaker(x, i) != i || w.War.Speaker(x, c.Id) != c.Id || w.War.Helped(c.Id, i)) continue; var o = dip.Make("ceasefire", c.Id, i); if (dip.Invalid(o) == "") { dip.Send(o); break; } }
        if (S.Settings.AiMode == "open" && !war && !c.HumanControlled && c.Overlord < 0) Aggression(c);
    }
    bool Near(Country a, Country b) { foreach (int r in w.RegionsOf[a.Id]) foreach (int q in Map.Regions[r].Neighbours) if (S.Regions[q].Admin == b.Id) return true; return false; }
    /// <summary>In the open mode only governments inclined to force consider war, and only when the balance including protectors allows it.</summary>
    void Aggression(Country c)
    {
        if (c.Gov is not (GovType.Fascist or GovType.Military or GovType.Communist) || w.DivCount[c.Id] < 12 || w.Hour < 24 * 120 || c.Plan.Goal is not ("arm" or "attack")) return; Country? pick = null; long bs = 1700 + Caution; foreach (var o in S.Countries) { if (o == c || !o.Alive || o.Exile || w.Allied(c.Id, o.Id) || !Near(c, o) || !w.War.CanDeclare(c, o, out _)) continue; int op = w.Opinion(c.Id, o.Id); bool claim = c.Flags.ContainsKey("claim." + o.Tag); if (op > (claim ? 200 : -150)) continue; long foes = w.War.Power(o.Id); for (int i = 0; i < w.N; i++) if (i != c.Id && i != o.Id && S.Countries[i].Alive && (w.Allied(i, o.Id) || w.Diplomacy.Find(i, o.Id, TreatyKind.Guarantee) != null)) foes += w.War.Power(i) * 7 / 10; long r = w.War.Power(c.Id) * 1000 / (foes + 1) + (claim ? 400 : 0); if (r > bs) { bs = r; pick = o; } }
        if (pick == null || S.Rng.Ai.Next(100) >= 35) return; if (!c.Flags.ContainsKey("ultimatum." + pick.Tag)) { var land = w.RegionsOf[pick.Id].Where(r => S.Regions[r].Owner == pick.Id && r != pick.Capital && Map.Regions[r].Neighbours.Any(q => S.Regions[q].Admin == c.Id)).OrderByDescending(r => w.Diplomacy.RegionValue(c.Id, r)).ThenBy(r => r).Take(2).ToArray(); if (land.Length > 0) { var o = w.Diplomacy.Make("ultimatum", c.Id, pick.Id); o.Regions = land; o.Expires = w.Hour + 24 * 10; if (w.Diplomacy.Invalid(o) == "") { w.Diplomacy.Send(o); return; } } } w.War.Declare(c, pick, "ai", [new WarGoal { By = c.Id, Against = pick.Id, Kind = bs > 4000 ? "annex" : "regions", Regions = w.RegionsOf[pick.Id].Where(r => Map.Regions[r].Neighbours.Any(q => S.Regions[q].Admin == c.Id)).Take(4).ToArray() }]);
    }
}
