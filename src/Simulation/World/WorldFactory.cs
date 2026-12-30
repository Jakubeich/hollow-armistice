using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Navy;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>
/// Builds the first hour of a campaign from the map, the rules and the start data. Authored figures give totals of a state;
/// the factory spreads them to regions by population, industry, coast, deposits and hostile borders. Everything is deterministic.
/// </summary>
public static class WorldFactory
{
    const int G = WorldRules.G;
    public static WorldSim Create(WorldContent content, string scenario, GameSettings? settings = null)
    {
        if (!content.Scenarios.TryGetValue(scenario, out var def)) throw new ArgumentException("unknown scenario " + scenario); settings ??= new(); settings.Scenario = scenario; return new Builder(content, def, settings).Build();
    }

    sealed class Builder(WorldContent C, ScenarioDef D, GameSettings settings)
    {
        readonly MapDef Map = C.Map; readonly WorldRules Rules = C.Rules; readonly WorldState S = new(); readonly Dictionary<string, short> id = []; Country[] cs = []; int R; bool late; WorldSim w = null!;
        MapDef.RegionDef[] Reg => Map.Regions; string AreaOf(int r) => Map.Areas[Reg[r].Area].id; string Origin(int r) => Map.Areas[Reg[r].Area].own37;
        double[] dev = [], fac = [], popM = [];
        /// <summary>Highest averages: gives units one by one to the place with the biggest weight per unit already given.</summary>
        static int[] Spread(int n, double[] weight, int[]? cap = null)
        {
            var got = new int[weight.Length]; if (weight.Length == 0) return got; for (int k = 0; k < n; k++) { int b = -1; double bv = 0; for (int i = 0; i < weight.Length; i++) { if (cap != null && got[i] >= cap[i]) continue; double v = weight[i] / (got[i] + 1); if (v > bv + 1e-12) { bv = v; b = i; } } if (b < 0) break; got[b]++; } return got;
        }

        public WorldSim Build()
        {
            R = Reg.Length; late = D.OwnerField == "41"; var start = DateTime.ParseExact(D.Start, "yyyy-MM-dd", null); S.Settings = settings; S.Clock = new GameClock(start); S.Rng = new RngSet(settings.Seed); S.EdgeDamage = new int[Map.Edges.Length]; S.Load = Enumerable.Range(0, WorldSim.LoadDays).Select(_ => new int[Map.Edges.Length]).ToArray(); S.Stock = new long[R * G]; S.Seas = Map.Seas.Select(_ => new SeaState()).ToArray();
            for (short i = 0; i < D.Countries.Length; i++) id[D.Countries[i].Tag] = i; cs = D.Countries.Select((x, i) => NewCountry(x, (short)i)).ToArray(); S.Countries = cs;
            Regions(); Industry(); Services(); Capitals(); Power(); Farms(); foreach (var c in cs) { Politics(c, D.Countries[c.Id]); Techs(c, D.Countries[c.Id]); Patterns(c, D.Countries[c.Id]); }
            Diplomacy(); w = new WorldSim(C, S); foreach (var r in S.Relations) w.Diplomacy.Recalc(r); foreach (var a in cs) for (int g = (int)Good.SmallArms; g < G; g++) a.Quality[g] = w.Economy.TechQuality(a, (Good)g);
            Wars(); Lines(); Troops(); Air(); Navy(); People(); Armies(); w.Rebuild(); foreach (var r in S.Relations) w.Diplomacy.Recalc(r); Stocks(); Goals();
            foreach (var c in cs) if (D.Countries[c.Id].Dormant) { c.Capital = c.HomeCapital = Math.Max(0, CityRegion(D.Countries[c.Id].Capital)); c.Alive = c.Exile = c.Collapsed = false; c.Host = -1; c.Treasury = 0; }
            S.InitialPeople = S.Regions.Sum(r => r.Civilians) + cs.Sum(c => c.Recruits + c.Active + c.Reserves); S.Globals["end"] = S.Clock.HourOf(DateTime.ParseExact(D.End, "yyyy-MM-dd", null)); S.LostPeople = new long[2]; w.Rebuild(); foreach (var c in cs) w.War.Power(c.Id); return w;
        }

        // ---------------------------------------------------------------- land and states
        Country NewCountry(CountryStart x, short i) => new() { Id = i, Tag = x.Tag, Alive = true, Quality = Enumerable.Repeat(1000, G).ToArray(), ActiveDesign = new int[G], Tech = new byte[Rules.Techs.Length], Ind = Enumerable.Range(0, (int)Ind.Count).Select(_ => new Indicator()).ToArray(), Laws = Enumerable.Range(0, (int)LawKind.Count).Select(_ => new Law()).ToArray(), Difficulty = settings.Difficulty };
        void Regions()
        {
            var ctl = D.Control.Select(x => x.Split('>')).ToDictionary(x => x[0], x => x[1]); S.Owner = new short[Map.SectorCount]; S.Control = new short[Map.SectorCount]; S.Regions = new RegionState[R]; dev = new double[R]; fac = new double[R]; popM = new double[R];
            for (int r = 0; r < R; r++)
            {
                var a = Map.Areas[Reg[r].Area]; short own = id[late ? a.own41 : a.own37], adm = id[ctl.GetValueOrDefault(a.id) ?? (late ? a.ctl41 : a.ctl37)]; foreach (int s in Reg[r].Sectors) { S.Owner[s] = own; S.Control[s] = adm; }
                popM[r] = Math.Max(0.0005, Reg[r].Pop / 1000.0); dev[r] = Math.Clamp(Reg[r].Industry / popM[r], a.ind / 220.0, 1.0); fac[r] = Reg[r].Industry * (0.35 + 0.65 * dev[r]) * 1.5 * (late ? 1.12 : 1);
                S.Regions[r] = new RegionState { Id = r, Owner = own, Admin = adm, Development = (int)(dev[r] * 1000), Loyalty = own == adm ? 700 : 220, Resistance = own == adm ? 0 : 220, AdminSince = -24 * 300, Forecast = 0 };
            }
        }
        Dictionary<string, List<int>> origin = [];
        void Industry()
        {
            for (int r = 0; r < R; r++) { if (!origin.TryGetValue(Origin(r), out var l)) origin[Origin(r)] = l = []; l.Add(r); }
            foreach (var (tag, rs) in origin)
            {
                var q = rs.ToArray(); double sum = q.Sum(r => fac[r]), pop = q.Sum(r => popM[r]); int total = Math.Max(pop > 0.8 ? 2 : pop > 0.2 ? 1 : 0, (int)Math.Round(sum)); var slots = Spread(total, q.Select(r => fac[r] + 1e-4 * popM[r]).ToArray(), q.Select(_ => 90).ToArray());
                string law = "economy_civilian"; short adm = S.Regions[q[0]].Admin; if (tag != "" && id.TryGetValue(tag, out short own) && S.Regions.Any(x => x.Admin == own)) adm = own; law = D.Countries[adm].Laws.FirstOrDefault(l => l.StartsWith("economy_")) ?? law;
                double[] mix = law switch { "economy_war" or "economy_total" => [.34, .17, .23, .08, .11, .07], "economy_partial" => [.44, .16, .18, .07, .08, .07], "economy_early" => [.52, .15, .14, .06, .06, .07], _ => [.59, .15, .10, .06, .04, .06] };
                if (C.Economy.Mix.TryGetValue(tag, out var mm)) foreach (var (k, v) in mm) mix[(int)Enum.Parse<Bld>(k)] *= v; if (total < 8) { mix[3] *= .5; mix[4] *= .3; } double ms = mix.Sum(); int cn(int b) => (int)Math.Round(total * mix[b] / ms); int[] left = (int[])slots.Clone();
                foreach (int b in new[] { 5, 4, 3, 2, 1 })
                {
                    var wt = q.Select((r, i) => b == 5 ? Reg[r].PortZone >= 0 ? Reg[r].PortLevel * (left[i] + .2) : 0 : b is 3 or 4 ? Math.Pow(left[i], 1.3) : left[i]).ToArray(); int n = b == 1 && total >= 2 ? Math.Max(1, cn(b)) : cn(b); if (total < 4 && b > 2) n = 0; var got = Spread(n, wt, left.Select(x => b == 1 || total < 6 ? x : (x + 1) * 2 / 3).ToArray()); for (int i = 0; i < q.Length; i++) { S.Regions[q[i]].B[b] += got[i]; left[i] -= got[i]; }
                }
                for (int i = 0; i < q.Length; i++) S.Regions[q[i]].B[(int)Bld.CivilFactory] += left[i];
                double Res(int r, string k) => Reg[r].Resources.GetValueOrDefault(k);
                var st = Spread((int)Math.Round(C.Economy.Steel.GetValueOrDefault(tag) * (late ? 1.15 : 1)), q.Select(r => Res(r, "steel") * 3 + Res(r, "iron") * .3 + Res(r, "coal") * .3 + fac[r] * .4 + .01).ToArray(), q.Select(_ => 22).ToArray()); var rf = Spread(C.Economy.Refinery.GetValueOrDefault(tag), q.Select(r => Res(r, "oil") * 1.5 + (Reg[r].PortZone >= 0 ? .5 + fac[r] * .5 : fac[r] * .1)).ToArray(), q.Select(_ => 14).ToArray());
                var lab = Spread(C.Economy.Labs.GetValueOrDefault(tag), q.Select(r => fac[r] + popM[r] * dev[r] * .5 + (Reg[r].Cities.Any(c => c.Capital) ? 2 : 0)).ToArray(), q.Select(_ => 8).ToArray());
                for (int i = 0; i < q.Length; i++)
                {
                    var x = S.Regions[q[i]]; x.B[(int)Bld.Steelworks] = st[i]; x.B[(int)Bld.Refinery] = rf[i]; x.B[(int)Bld.Research] = lab[i]; int mine = 0; for (int d = 0; d < 8; d++) { var g = EconomySystem.DepositGoods[d]; if (g == Good.Steel) continue; double v = Res(q[i], g.ToString().ToLowerInvariant()); if (v <= 0) continue; x.Deposit[d] = (long)(v * 1000 * (g switch { Good.Copper => .28, Good.Rubber => .22, Good.Aluminium => .5, Good.Timber => .7, Good.Coal => 1.1, _ => 1 })); if (g is not (Good.Timber or Good.Rubber)) mine = Math.Max(mine, 1 + (int)(x.Deposit[d] / 6000)); } x.B[(int)Bld.Mine] = mine;
                    x.Hydro = Math.Clamp(C.Economy.Hydro.GetValueOrDefault(tag, 60) + (C.Economy.Hydro.ContainsKey(tag) ? (Reg[q[i]].Rough - 25) * 4 : 0), 0, 1000);
                }
            }
        }
        void Services()
        {
            for (int r = 0; r < R; r++)
            {
                var x = S.Regions[r]; var b = x.B; double p = popM[r], d = dev[r]; int infra = Reg[r].Infra; void Set(Bld k, double v) => b[(int)k] = Math.Clamp((int)Math.Round(v), 0, Rules.Buildings[(int)k].Max);
                Set(Bld.Railway, infra * .95 - (d < .12 ? 1 : 0)); Set(Bld.Road, infra * .9); Set(Bld.Warehouse, 1 + infra / 3.0); Set(Bld.LogisticsHub, fac[r] > 6 ? 2 : fac[r] > 1.5 || Reg[r].Cities.Any(c => c.Capital) ? 1 : 0); Set(Bld.Bridge, 1 + infra / 4.0); if (Reg[r].PortZone >= 0) Set(Bld.Port, Reg[r].PortLevel * (.8 + d * .9) + (fac[r] > 5 ? 1 : 0)); if (Reg[r].PortZone >= 0 && b[(int)Bld.Port] == 0) b[(int)Bld.Port] = 1;
                Set(Bld.Hospital, p * (.1 + .35 * d) + (d > .3 ? .4 : 0)); Set(Bld.University, p * d / 2.6); Set(Bld.Agriculture, d * 4); Set(Bld.Barracks, .4 + Math.Min(3, p / 4)); Set(Bld.ArmyBase, p > 2.5 ? 1 : 0); Set(Bld.Airfield, d > .12 && p > .4 || Reg[r].Cities.Any(c => c.Capital) ? 1 : 0);
                if (C.Economy.Forts.TryGetValue(AreaOf(r), out int f)) { b[(int)Bld.Fort] = f; if (Reg[r].PortZone >= 0 && f > 1) b[(int)Bld.CoastalFort] = Math.Min(8, f); } foreach (var c in Reg[r].Cities) if (C.Economy.CityForts.TryGetValue(c.En, out f)) { b[(int)Bld.Fort] = Math.Max(b[(int)Bld.Fort], f); if (Reg[r].PortZone >= 0) b[(int)Bld.CoastalFort] = Math.Max(b[(int)Bld.CoastalFort], f); }
            }
            foreach (var (tag, names) in C.Economy.Bases) foreach (var (n, i) in names.Select((n, i) => (n, i))) { int r = CityRegion(n); if (r >= 0) { S.Regions[r].B[(int)Bld.NavalBase] = Math.Max(S.Regions[r].B[(int)Bld.NavalBase], i < 2 ? 4 : 2); S.Regions[r].B[(int)Bld.AntiAirDefence] = Math.Max(1, S.Regions[r].B[(int)Bld.AntiAirDefence]); } }
        }
        int CityRegion(string n) { for (int r = 0; r < R; r++) foreach (var c in Reg[r].Cities) if (c.En == n) return r; return -1; }
        /// <summary>Real capital of a state even when it lives in exile.</summary>
        int HomeOf(string tag)
        {
            var best = -1; long bp = -1; for (int r = 0; r < R; r++) if (Origin(r) == tag) foreach (var c in Reg[r].Cities) { long v = c.Pop + (c.Capital ? 100000 : 0) + (tag == "CHI" && c.En == "Nanking" ? 900000 : 0); if (tag is "FRA" or "UKG" or "ITA" or "POR" or "BEL" or "NED" or "JAP" or "USA" or "DEN" or "SPA" or "SUI" or "YUG" or "SOV" or "SAF" && c.En is not ("Paris" or "London" or "Rome" or "Lisbon" or "Brussels" or "Amsterdam" or "Tokyo" or "Washington" or "København" or "Madrid" or "Bern" or "Belgrade" or "Moscow" or "Pretoria")) v /= 1000; if (v > bp) { bp = v; best = r; } } return best;
        }
        void Capitals()
        {
            foreach (var c in cs)
            {
                var x = D.Countries[c.Id]; int home = HomeOf(x.Tag); int cap = x.Capital != "" ? CityRegion(x.Capital) : -1; if (cap >= 0 && S.Regions[cap].Admin != c.Id) { int own = S.Regions.Where(r => r.Admin == c.Id).OrderByDescending(r => r.Civilians + popM[r.Id] * 1000).Select(r => r.Id).FirstOrDefault(-1); cap = own; }
                if (home < 0 || !late && cap >= 0 && x.Tag != "SPA") home = cap; if (late && cap >= 0 && x.Tag is not ("FRA" or "BEL" or "NED" or "GRE" or "CHI" or "SPN" or "POL" or "CZE" or "NOR" or "YUG" or "LUX")) home = cap; if (x.Tag == "SPN" && late) home = cap; if (cap < 0) cap = home; c.Capital = cap; c.HomeCapital = home;
                bool land = S.Regions.Any(r => r.Admin == c.Id); c.Exile = !land; c.Collapsed = c.Exile || home != cap && S.Regions[home].Admin != c.Id; c.Host = x.Host != "" ? id[x.Host] : (short)-1; if (x.Overlord != "") { c.Overlord = id[x.Overlord]; c.Status = x.Status; }
                if (land) { var b = S.Regions[cap].B; b[(int)Bld.AntiAirDefence] = Math.Max(b[(int)Bld.AntiAirDefence], dev[cap] > .5 ? 3 : 1); b[(int)Bld.TrainingCentre] = Math.Max(1, (int)(dev[cap] * 3)); b[(int)Bld.ArmyBase] = Math.Max(1, b[(int)Bld.ArmyBase]); b[(int)Bld.Airfield] = Math.Max(1, b[(int)Bld.Airfield]); }
                if (x.Tag == "UKG" && late) foreach (var r in S.Regions) if (AreaOf(r.Id) == "GREATBRITAIN") { r.B[(int)Bld.Radar] = Reg[r.Id].PortZone >= 0 ? 3 : 1; r.B[(int)Bld.AntiAirDefence] = Math.Max(3, r.B[(int)Bld.AntiAirDefence]); } if (x.Tag == "GER" && late) foreach (var r in S.Regions) if (AreaOf(r.Id) == "GERMANY") { r.B[(int)Bld.Radar] = 1; r.B[(int)Bld.AntiAirDefence] = Math.Max(2, r.B[(int)Bld.AntiAirDefence]); }
            }
        }
        void Power()
        {
            // each connected part of a state gets enough electricity for its people and plants with a small reserve
            var comp = new int[R]; Array.Fill(comp, -1); int n = 0; for (int s = 0; s < R; s++) if (comp[s] < 0) { var st = new Stack<int>(); st.Push(s); comp[s] = n; while (st.Count > 0) { int r = st.Pop(); foreach (int q in Reg[r].Neighbours) if (comp[q] < 0 && S.Regions[q].Admin == S.Regions[r].Admin) { comp[q] = n; st.Push(q); } } n++; }
            foreach (var g in Enumerable.Range(0, R).GroupBy(r => comp[r])) { var q = g.ToArray(); var need = q.Select(r => { double v = EconomySystem.HomeEnergy((long)(popM[r] * 1e6), S.Regions[r].Development); for (int b = 0; b < (int)Bld.Count; b++) v += S.Regions[r].B[b] * Rules.Buildings[b].Energy * 1000.0; return v; }).ToArray(); int lv = (int)Math.Ceiling(need.Sum() * 1.12 / 30000); if (need.Sum() < 9000) lv = need.Sum() > 1500 ? 1 : 0; var got = Spread(lv, q.Select((r, i) => need[i] + Reg[r].Resources.GetValueOrDefault("coal") * 4000).ToArray(), q.Select(_ => 24).ToArray()); for (int i = 0; i < q.Length; i++) S.Regions[q[i]].B[(int)Bld.PowerPlant] = got[i]; }
        }
        void Farms()
        {
            double Land(int r) { double v = 0; foreach (int s in Reg[r].Sectors) v += Map.SectorKm2[s] * (Map.SectorTerrain[s] switch { Terrain.Plains => 1, Terrain.Urban => .9, Terrain.Forest => .55, Terrain.Hills => .5, Terrain.Jungle => .35, Terrain.Marsh => .4, Terrain.Mountains => .15, Terrain.Pass => .1, Terrain.Desert => .05, _ => .03 }) * (Math.Abs(Map.SLat[s]) > 62 ? .25 : 1); return v; }
            var land = Enumerable.Range(0, R).Select(Land).ToArray(); double avg = land.Sum() / popM.Sum(); var f = new double[R]; double need = 0, make = 0; for (int r = 0; r < R; r++) { f[r] = Math.Clamp(.5 + .5 * Math.Sqrt(land[r] / popM[r] / avg), .5, 2.5); if (dev[r] < .25) f[r] = Math.Clamp(f[r], 1.03, 1.35); need += popM[r]; make += popM[r] * f[r]; }
            double k = 1.12 * need / make; for (int r = 0; r < R; r++) S.Regions[r].Farm = (long)(popM[r] * 1000 * f[r] * (dev[r] < .25 ? Math.Max(1, k) : k) * Rules.Balance["farm_base"] / 1080);
            // the national balance follows the table of food producers and importers, the split between regions follows the land
            foreach (var g in Enumerable.Range(0, R).GroupBy(r => S.Regions[r].Owner)) if (g.Key >= 0 && C.Economy.Food.TryGetValue(S.Countries[g.Key].Tag, out int share)) { double have = g.Sum(r => S.Regions[r].Farm), want = g.Sum(r => popM[r]) * share * 1.05; if (have > 0) foreach (int r in g) S.Regions[r].Farm = (long)(S.Regions[r].Farm * want / have); }
        }

        // ---------------------------------------------------------------- government
        void Politics(Country c, CountryStart x)
        {
            c.Gov = Enum.Parse<GovType>(x.Gov); c.Ruling = Enum.Parse<Bloc>(x.Bloc); c.Parties = (int[])x.Parties.Clone(); void I(Ind i, int v) { c.Ind[(int)i].Value = v; } I(Ind.Trust, x.Trust); I(Ind.Stability, x.Stability); I(Ind.WarSupport, x.WarSupport); I(Ind.Mobilisation, Math.Min(900, 250 + x.WarSupport / 2)); I(Ind.Weariness, x.Weariness); I(Ind.Corruption, x.Corruption); I(Ind.Reputation, x.Reputation); I(Ind.Cohesion, 560); I(Ind.Influence, 300); I(Ind.Reliability, 500);
            if (x.Election != "") { c.NextElection = S.Clock.HourOf(DateTime.ParseExact(x.Election, "yyyy-MM-dd", null)); c.ElectionYears = x.ElectionYears; } double d = c.Capital >= 0 ? dev[c.Capital] : .5; bool grim = c.Gov is GovType.Fascist or GovType.Communist; string[] std = ["conscription_limited", "economy_civilian", "trade_export", "workhours_standard", "taxes_normal", "spending_balanced", "rationing_none", d > .35 ? "education_public" : "education_basic", "researchpolicy_mixed", grim ? "industry_directed" : "industry_private", d > .6 ? "health_insurance" : "health_minimal", grim ? "localgov_central" : "localgov_mixed", "occupation_civil"];
            foreach (var l in std.Concat(x.Laws)) { int i = Rules.LawIndex[l]; c.Laws[(int)Rules.Laws[i].Kind].Current = i; }
            var rng = new Rng(StableHash.Of("people" + c.Tag + D.Id)); var pool = C.Names[C.ByTag[c.Tag].Names]; var used = new HashSet<string>(); string Name() { for (int k = 0; k < 40; k++) { var n = pool.First[rng.Next(pool.First.Length)] + " " + pool.Last[rng.Next(pool.Last.Length)]; if (used.Add(n)) return n; } return pool.Last[0]; }
            foreach (var post in HollowArmistice.Simulation.Politics.PoliticsSystem.Posts)
            {
                var p = x.People.FirstOrDefault(q => q.Post == post); if (p == null && post == "head" && x.People.Any(q => q.Post == "pm")) continue; if (post == "navy" && !x.Tag.Contains("SUI") && x.DD + x.CL + x.SS + x.BB == 0) continue; string trait = p?.Trait ?? ""; if (p == null) { string[] fit = post switch { "finance" => ["financier", "frugal"], "industry" => ["industrialist", "organiser"], "foreign" => ["diplomat", "cautious"], "interior" => ["policeman", "reformer"], "agriculture" => ["agrarian", "reformer"], "transport" => ["organiser", "industrialist"], "research" => ["scientist", "reformer"], "defence" => ["organiser", "drillmaster"], "staff" => ["strategist", "fortifier"], "army" => ["drillmaster", "strategist"], "air" => ["air_advocate", "organiser"], "navy" => ["sea_lord", "organiser"], _ => ["cautious", "organiser"] }; trait = rng.Next(3) == 0 ? "" : fit[rng.Next(fit.Length)]; }
                var b = p != null && p.Bloc != "" ? Enum.Parse<Bloc>(p.Bloc) : c.Ruling; c.Cabinet.Add(new Minister { Id = S.NextId++, Post = post, Name = p?.Name ?? Name(), Fictional = p == null, Trait = trait, Bloc = b, Skill = p != null ? 520 + (int)(StableHash.Of(p.Name) % 200) : rng.Range(420, 600), Influence = post is "head" or "pm" ? 700 : rng.Range(250, 600), Loyalty = (b == c.Ruling ? 720 : 580) + rng.Range(-40, 60), Experience = rng.Range(100, 500) });
            }
            // generals: ratings are the author's game estimate, spread by a stable hash of the name
            int want = Math.Max(2, (x.Divisions + x.Motorized + x.Armoured + x.Cavalry + x.Mountain + x.Marines) / 9 + 2); var names = x.Generals.Select(q => q.Name).ToList(); int real = names.Count; while (names.Count < want) names.Add(Name()); if (x.DD + x.CA + x.CL + x.BB + x.SS > 5) names.Add("@admiral"); 
            for (int k = 0; k < names.Count; k++) { bool sea = names[k] == "@admiral"; string nm = sea ? Name() : names[k]; var h = new Rng(StableHash.Of(nm + "|" + c.Tag)); int Roll() => Math.Clamp(1 + h.Next(5) + (k < real ? h.Next(4) : h.Next(2)), 1, 9); c.Commanders.Add(new Commander { Id = S.NextId++, Name = nm, Fictional = sea || k >= real, Rank = k < real ? 2 : 1, Organisation = Roll(), Coordination = Roll(), Defence = Roll(), Mobile = Roll(), Logistics = Roll(), Planning = Roll(), Experience = h.Next(400), Specialty = (Terrain)h.Next(10), Branch = sea ? "sea" : "land", Natures = sea || k >= real ? Natures.Draw(c.Tag, sea ? "sea" : "land", h) : x.Generals[k].Natures.Length > 0 ? [.. x.Generals[k].Natures] : null }); }
        }
        void Techs(Country c, CountryStart x)
        {
            bool Know(string t) => c.Tech[Rules.TechIndex[t]] == 1; for (int pass = 0; pass < 4; pass++) for (int i = 0; i < Rules.Techs.Length; i++) { var t = Rules.Techs[i]; if (c.Tech[i] == 1 || t.Branch is "doctrine" or "special") continue; if (t.Id is "synthetic_fuel" or "synthetic_fuel_2" or "carrier_aviation" or "marines" or "airborne" or "radio_ranging" or "medium_armour" or "heavy_armour" && !x.Techs.Contains(t.Id)) continue; if ((t.Year < x.TechYear || t.Year == x.TechYear && StableHash.Of(c.Tag + t.Id) % 2 == 0) && t.Requires.All(Know)) c.Tech[i] = 1; }
            var extra = new List<string>(x.Techs); void E(params string[] l) => extra.AddRange(l); if (x.Tag == "GER") { E("synthetic_fuel", "combined_arms", "motorisation", "field_radio"); if (late) E("synthetic_fuel_2", "synthetic_rubber", "medium_armour", "airborne", "motor_columns", "army_networks", "corps_system", "staff_work", "training_reform", "modern_guns", "long_subs", "machine_tools"); } if (x.Tag == "UKG") { E("carrier_aviation", "naval_aviation", "radio_ranging", "marines"); if (late) E("warning_chain", "convoy_system", "sonar", "cipher_machines", "signals_intercept", "airborne", "medium_armour"); } if (x.Tag is "USA" or "JAP") E("naval_aviation", "carrier_aviation", "marines"); if (x.Tag == "FRA" && !late) E("naval_aviation", "carrier_aviation", "marines"); if (x.Tag is "ITA" or "SPN") E("marines"); if (x.Tag == "SOV") { E("combined_arms"); if (late) E("medium_armour", "airborne", "heavy_armour", "winter_warfare", "deep_operations"); } if (late && x.Tag is "USA" or "FRA" or "CZE" or "ITA" && late) E("medium_armour"); if (x.Tag == "FIN" && late) E("winter_warfare"); if (x.Motorized + x.Armoured > 0) E("motorisation");
            foreach (var t in extra) if (Rules.TechIndex.TryGetValue(t, out int i)) Grant(c, i); if (Know("combined_arms")) c.Doctrine = "combined_arms";
        }
        void Grant(Country c, int i) { if (c.Tech[i] == 1) return; c.Tech[i] = 1; foreach (var q in Rules.Techs[i].Requires) Grant(c, Rules.TechIndex[q]); }
        readonly Dictionary<(int, string), int> tpl = [];
        void Patterns(Country c, CountryStart x)
        {
            void T(string key, (Bat, int)[] line, (Bat, int)[] sup) { var t = new Template { Id = S.NextId++, Name = "@tpl." + key }; foreach (var (b, n) in line) t.Line[(int)b] = n; foreach (var (b, n) in sup) t.Support[(int)b] = n; c.Templates.Add(t); tpl[(c.Id, key)] = t.Id; } bool rich = x.Quality >= 480, med = Has(c, "medium_armour");
            /* poorly equipped armies: small divisions with hardly any guns */ bool poor = x.Quality < 380; T("infantry", poor ? [(Bat.Infantry, 6)] : [(Bat.Infantry, 9), (Bat.Artillery, 1)], rich ? [(Bat.Artillery, 1), (Bat.Engineer, 1), (Bat.Recon, 1), (Bat.Signals, 1)] : x.Quality >= 380 ? [(Bat.Artillery, 1), (Bat.Engineer, 1)] : []); T("garrison", [(Bat.Garrison, 5)], []); T("cavalry", [(Bat.Cavalry, 7)], [(Bat.Artillery, 1), (Bat.Recon, 1)]);
            if (Has(c, "motorisation")) T("motorized", [(Bat.Motorized, 7)], [(Bat.Artillery, 1), (Bat.Engineer, 1), (Bat.Logistics, 1), (Bat.AntiAir, 1)]); if (x.Armoured > 0 || Has(c, "motorisation")) T("armoured", med ? [(Bat.LightArmour, 2), (Bat.MediumArmour, 2), (Bat.Motorized, 4)] : [(Bat.LightArmour, 5), (Bat.Motorized, 3)], [(Bat.Artillery, 1), (Bat.Engineer, 1), (Bat.Logistics, 1), (Bat.Recon, 1)]); T("mountain", [(Bat.Mountain, 7)], [(Bat.Artillery, 1), (Bat.Engineer, 1)]); if (Has(c, "marines")) T("marine", [(Bat.Marine, 7)], [(Bat.Artillery, 1), (Bat.Engineer, 1)]);
        }
        bool Has(Country c, string t) => c.Tech[Rules.TechIndex[t]] == 1;

        // ---------------------------------------------------------------- foreign relations
        void Diplomacy()
        {
            var rel = new Dictionary<(int, int), Relation>(); Relation Rel(int a, int b) { var k = (Math.Min(a, b), Math.Max(a, b)); if (!rel.TryGetValue(k, out var r)) { rel[k] = r = new Relation { A = (short)k.Item1, B = (short)k.Item2 }; } return r; } foreach (var x in D.Relations) Rel(id[x.A], id[x.B]).Base = x.Value; string[] great = ["GER", "FRA", "UKG", "ITA", "SOV", "USA", "JAP", "CHI"];
            foreach (var g in great) if (id.TryGetValue(g, out short a)) foreach (var c in cs) if (c.Id != a) Rel(a, c.Id); for (int r = 0; r < R; r++) foreach (int q in Reg[r].Neighbours) if (S.Regions[r].Admin != S.Regions[q].Admin) Rel(S.Regions[r].Admin, S.Regions[q].Admin); foreach (var c in cs) if (c.Overlord >= 0) { var x = Rel(c.Id, c.Overlord); if (x.Base == 0) x.Base = 250; }
            S.Relations = rel.OrderBy(x => x.Key).Select(x => x.Value).ToList(); foreach (var t in D.Treaties) { var q = new Treaty { Id = S.NextId++, Kind = Enum.Parse<TreatyKind>(t.Kind), A = id[t.A], B = id[t.B], From = 0, Until = t.Days * 24L }; if (t.Good != "") { q.Good = Enum.Parse<Good>(t.Good); q.Daily = t.Daily * 1000L; } else if (q.Kind == TreatyKind.MilitaryAid) { q.Good = Good.SmallArms; q.Daily = 4000; } if (q.Kind == TreatyKind.EconomicAid) q.Price = 1500; S.Treaties.Add(q); }
            foreach (var a in D.Alliances) S.Alliances.Add(new Alliance { Id = S.NextId++, Name = "@alliance." + a.Id, Leader = id[a.Leader], Members = a.Members.Select(m => id[m]).Order().ToList(), Purpose = a.Purpose, Council = a.Council }); foreach (var x in D.Claims) cs[id[x[..3]]].Flags["claim." + x[4..]] = 0;
        }
        void Wars()
        {
            foreach (var x in D.Wars)
            {
                var a = x.Attackers.Where(id.ContainsKey).Select(t => id[t]).ToList(); var d = x.Defenders.Where(id.ContainsKey).Select(t => id[t]).ToList(); var war = new War { Id = S.NextId++, Name = "@war." + x.Id, Cause = x.Cause, Attacker = a[0], Defender = d[0], A = new() { Members = a }, D = new() { Members = d }, Start = -24 * (x.Id switch { "scw" => 348, "ww2" => 608, "sino" => 1393, _ => 0 }) };
                if (x.Goals.Contains("annex")) { war.Goals.Add(new WarGoal { By = a[0], Against = d[0], Kind = "annex" }); war.Goals.Add(new WarGoal { By = d[0], Against = a[0], Kind = "annex" }); } else foreach (int m in a) foreach (int e in d) { var held = S.Regions.Where(r => r.Owner == e && r.Admin == m).Select(r => r.Id).ToArray(); if (held.Length > 0) war.Goals.Add(new WarGoal { By = (short)m, Against = (short)e, Regions = held }); }
                S.Wars.Add(war); foreach (var m in a.Concat(d)) { var c = cs[m]; c.Ind[(int)Ind.Weariness].Value = x.Id switch { "scw" => 220, "sino" when c.Tag is "CHI" or "PRC" => 330, "sino" => 200, _ => 160 }; c.WarWill = c.Collapsed ? 700 : 760; if (c.Mobilised == 0 && !c.Exile) c.Mobilised = 500; }
            }
            w.RefreshDiplomacy();
        }

        // ---------------------------------------------------------------- lines, troops, wings, ships
        void Lines()
        {
            foreach (var c in cs)
            {
                var rs = S.Regions.Where(r => r.Admin == c.Id).OrderByDescending(r => r.B[..6].Sum()).ThenBy(r => r.Id).ToList(); var turn = new int[6]; bool fleet = D.Countries[c.Id].DD + D.Countries[c.Id].CL > 12, tanks = D.Countries[c.Id].Armoured > 0;
                foreach (var r in rs) for (int b = 0; b < 6; b++)
                    {
                        if (r.B[b] == 0) continue; int k = turn[b]++; string p = b switch { 0 => (k % 6) switch { 1 => "materials", 4 => "uniforms", _ => "consumer" }, 1 => (k % 5) switch { 1 => "spares", 4 => "trains", _ => "components" }, 2 => (k % 6) switch { 0 => "munitions", 1 => "small_arms", 2 => "artillery", 3 => "munitions", 4 => "support", _ => "anti_air" }, 3 => k % 3 == 1 && tanks ? Has(c, "medium_armour") ? "medium_tanks" : "light_tanks" : "trucks", 4 => (k % 4) switch { 0 => "fighters", 1 => "bombers", 2 when fleet && Has(c, "naval_aviation") => "naval_planes", 2 => "fighters", _ => "recon_planes" }, _ => fleet ? (k % 4) switch { 0 => "destroyer", 1 => "merchant", 2 => c.Tag is "GER" or "ITA" or "USA" or "SOV" ? "submarine" : "escort", _ => "merchant" } : "merchant" };
                        var l = w.Economy.AddLine(c, r.Id, (Bld)b, Rules.ProductIndex[p]); l.Experience = 650 + (int)(dev[r.Id] * 250); l.Priority = 1;
                    }
            }
        }
        List<int> Front(Country c, out double[] weight)
        {
            var land = new HashSet<int>(); var st = new Stack<int>(); int s0 = Reg[c.Capital].Center; if (S.Control[s0] == c.Id) { st.Push(s0); land.Add(s0); } while (st.Count > 0) { int s = st.Pop(); foreach (var l in Map.Links[s]) if (l.Strait < 0 && S.Control[l.To] == c.Id && land.Add(l.To)) st.Push(l.To); }
            var list = new List<int>(); var wt = new List<double>(); foreach (int s in land.Order())
            {
                double v = 0; foreach (var l in Map.Links[s]) { int o = S.Control[l.To]; if (o < 0 || o == c.Id || w.Allied(o, c.Id)) continue; double h = w.AtWar(o, c.Id) ? 60 : w.Opinion(o, c.Id) switch { < -300 => 9, < -100 => 4, < 60 => 1.2, _ => .3 }; h *= Math.Min(3, .4 + D.Countries[o].Divisions / 25.0); v = Math.Max(v, h); } int r = Map.SectorRegion[s]; if (Reg[r].Center == s) v += .5 + popM[r] * .12 + (r == c.Capital ? 2 : 0); if (Reg[r].PortSector == s) v += .3; if (v > 0) { v *= Map.SectorTerrain[s] switch { Terrain.Mountains or Terrain.Desert or Terrain.Jungle or Terrain.Tundra => .5, _ => 1 }; list.Add(s); wt.Add(v); }
            }
            weight = [.. wt]; return list;
        }
        void Troops()
        {
            foreach (var c in cs)
            {
                var x = D.Countries[c.Id]; int num = 1; var order = new List<string>(); void Add(string k, int n) { for (int i = 0; i < n; i++) order.Add(k); } if (x.Armoured > 0) Add("armoured", x.Armoured); Add("motorized", x.Motorized); Add("infantry", x.Divisions); Add("mountain", x.Mountain); Add("cavalry", x.Cavalry); if (x.Marines > 0) Add("marine", x.Marines); int field = order.Count;
                // named areas first, then hostile borders
                var spots = new List<int>(); foreach (var d in x.Deploy) { var q = d.Split(':'); int n = int.Parse(q[1]); var rs = Enumerable.Range(0, R).Where(r => AreaOf(r) == q[0] && (S.Regions[r].Admin == c.Id || w.Pass(c.Id, S.Regions[r].Admin))).ToList(); if (rs.Count == 0) continue; var sec = rs.SelectMany(r => Reg[r].Sectors).Where(s => S.Control[s] == c.Id || w.Pass(c.Id, S.Control[s])).ToList(); var wt = sec.Select(s => { double v = Reg[Map.SectorRegion[s]].Center == s ? 1.2 : .15; foreach (var l in Map.Links[s]) { int o = S.Control[l.To]; if (o == c.Id || w.Allied(o, c.Id)) continue; v = Math.Max(v, w.AtWar(o, c.Id) ? 9 : w.Opinion(o, c.Id) < -100 ? 4 : .5); } if (Map.SectorTerrain[s] is Terrain.Desert or Terrain.Mountains or Terrain.Tundra) v *= .5; return v; }).ToArray(); var got = Spread(n, wt); for (int i = 0; i < sec.Count; i++) for (int k = 0; k < got[i]; k++) spots.Add(sec[i]); }
                int[] take = Enumerable.Range(0, spots.Count).OrderBy(i => StableHash.Of(c.Tag + i)).ToArray(); int si = 0; int rest = Math.Max(0, field - spots.Count); var pos = new List<int>(); foreach (int i in take) pos.Add(spots[i]); if (c.Exile) { int host = c.Host >= 0 ? cs[c.Host].Capital : c.Capital; while (pos.Count < field + x.Garrisons) pos.Add(Reg[host].Center); } else { var f = Front(c, out var wt); var got = Spread(rest, wt); for (int i = 0; i < f.Count; i++) for (int k = 0; k < got[i]; k++) pos.Add(f[i]); }
                while (pos.Count < field) pos.Add(Reg[c.Capital].Center); foreach (var k in order) Place(c, x, k, pos[si++], num++);
                // garrisons keep cities, colonies and occupied land
                var gr = S.Regions.Where(r => r.Admin == c.Id).Select(r => r.Id).ToArray(); var gg = Spread(x.Garrisons, gr.Select(r => (S.Regions[r].Owner != c.Id ? 6 : 1) * (.3 + Math.Sqrt(popM[r])) * (Map.DistRegions(r, c.Capital) > 3000 ? 1.5 : 1)).ToArray()); int gn = 1; for (int i = 0; i < gr.Length; i++) for (int k = 0; k < gg[i]; k++) Place(c, x, "garrison", Reg[gr[i]].Center, gn++); if (gr.Length == 0) for (int k = 0; k < x.Garrisons; k++) Place(c, x, "garrison", pos.Count > 0 ? pos[0] : Reg[c.Capital].Center, gn++); c.NextLocalId = num + 1; c.Reserves = x.Reserves * 1000L; c.Recruits = Math.Max(2000, c.Active / 30);
            }
        }
        void Place(Country c, CountryStart x, string kind, int sector, int n)
        {
            if (!tpl.TryGetValue((c.Id, kind), out int t)) { kind = "infantry"; t = tpl[(c.Id, kind)]; } var st = TemplateStats.Of(c.Templates.First(q => q.Id == t), Rules); int fill = Math.Clamp(620 + x.Quality * 55 / 100, 600, 1000), exp = Math.Clamp((x.Quality - 250) * 6 / 10, 40, 500);
            var d = new Division { Id = S.NextId++, Country = c.Id, Name = $"@div.{kind}|{n}", Template = t, Sector = sector, Men = st.Men * (850L + fill / 8) / 1000, Exp = exp, Training = Math.Clamp(300 + x.Quality * 6 / 10, 350, 800), Morale = Math.Clamp(450 + x.WarSupport / 3, 450, 800), Entrench = 300 }; for (int i = 0; i < 8; i++) d.Eq[i] = st.Eq[i] * fill / 1000; d.Store = [st.Supply[0] * 5, Math.Max(st.Supply[1] / 4, st.MunFight / 3) * 5, st.Supply[2] * 5, st.Supply[3] * 5]; S.Divisions.Add(d); c.Active += d.Men;
        }
        void Air()
        {
            foreach (var c in cs)
            {
                var x = D.Countries[c.Id]; var kinds = new[] { (Good.Fighters, x.Fighters), (Good.Bombers, x.Bombers), (Good.ReconPlanes, x.Recon), (Good.NavalPlanes, x.NavalPlanes), (Good.TransportPlanes, x.Transports) }; int planes = kinds.Sum(k => k.Item2); if (planes == 0) continue; int home = c.Exile ? c.Host : c.Id; var rs = S.Regions.Where(r => r.Admin == home && (!c.Exile || AreaOf(r.Id) == "GREATBRITAIN" || home != id["UKG"])).Select(r => r.Id).ToArray(); if (rs.Length == 0) continue;
                double W(int r) { double v = .3 + fac[r] * .3 + (r == c.Capital ? 2 : 0); foreach (int q in Reg[r].Neighbours) { int o = S.Regions[q].Admin; if (o >= 0 && o != home && !w.Allied(o, home)) v += w.AtWar(o, home) ? 5 : w.Opinion(o, home) < -100 ? 2 : .3; } if (w.AnyWar(home) && Map.DistRegions(r, c.Exile ? cs[home].Capital : c.Capital) < 900) v += 1.5; return v; }
                var wt = rs.Select(W).ToArray(); if (!c.Exile) { int need = Math.Max(0, planes * 13 / 10 / 200 + 1 - rs.Sum(r => S.Regions[r].B[(int)Bld.Airfield])) + planes / 500; var add = Spread(need, wt, rs.Select(_ => 7).ToArray()); for (int i = 0; i < rs.Length; i++) S.Regions[rs[i]].B[(int)Bld.Airfield] = Math.Min(9, S.Regions[rs[i]].B[(int)Bld.Airfield] + add[i]); }
                var cap = rs.Select(r => S.Regions[r].B[(int)Bld.Airfield] * 2).ToArray(); int wings = kinds.Sum(k => (k.Item2 + 99) / 100); var at = Spread(wings, wt.Select((v, i) => cap[i] > 0 ? v : 0).ToArray(), cap); var bases = new List<int>(); for (int round = 0; bases.Count < wings; round++) { bool any = false; for (int i = 0; i < rs.Length; i++) if (at[i] > round) { bases.Add(rs[i]); any = true; } if (!any) break; } if (bases.Count == 0) bases.Add(rs[Array.IndexOf(cap, cap.Max())]); int bi = 0, n = 1;
                foreach (var (g, total) in kinds) for (int left = total; left > 0; left -= 100)
                    {
                        int p = Math.Min(100, left); int region = bases[bi++ % bases.Count]; if (g == Good.NavalPlanes) region = rs.Where(r => Reg[r].PortZone >= 0 && S.Regions[r].B[(int)Bld.Airfield] > 0).OrderByDescending(r => S.Regions[r].B[(int)Bld.NavalBase] * 3 + S.Regions[r].B[(int)Bld.Airfield] - S.Wings.Count(q => q.Base == r) * 2).ThenBy(r => r).FirstOrDefault(region); S.Wings.Add(new AirWing { Id = S.NextId++, Country = c.Id, Name = $"@wing.{g}|{n++}", Type = g, Planes = p, Max = 100, Ready = p * 7 / 10, Crews = p, Exp = Math.Clamp((x.Quality - 200) * 7 / 10, 80, 550), Base = region });
                    }
            }
        }
        void Navy()
        {
            foreach (var c in cs)
            {
                var x = D.Countries[c.Id]; c.Merchants = x.Merchants; int[] count = [x.DD, x.Escorts, x.CL, x.CA, x.BB, x.CV, x.SS]; if (count.Sum() == 0) continue; c.NavalExp = Math.Min(60, 12 + count.Sum() / 3); int host = c.Exile ? c.Host : c.Id; var ports = (C.Economy.Bases.GetValueOrDefault(c.Tag) ?? []).Select(CityRegion).Where(r => r >= 0 && S.Regions[r].Admin == c.Id && Reg[r].PortZone >= 0).Distinct().ToList(); if (ports.Count == 0) ports = S.Regions.Where(r => (r.Admin == c.Id || c.Exile && r.Admin == host && AreaOf(r.Id) == "GREATBRITAIN") && Reg[r.Id].PortZone >= 0).OrderByDescending(r => r.B[(int)Bld.Port] * 4 + r.B[(int)Bld.Shipyard]).ThenBy(r => r.Id).Take(3).Select(r => r.Id).ToList(); if (ports.Count == 0) continue; foreach (int p in ports.Take(2)) if (S.Regions[p].Admin == c.Id) S.Regions[p].B[(int)Bld.NavalBase] = Math.Max(2, S.Regions[p].B[(int)Bld.NavalBase]);
                int big = count[4] + count[5], n = 0; int main = Math.Clamp((big + 2) / 3 + (count[2] + count[3]) / 8, 1, Math.Max(1, Math.Min(12, ports.Count * 2))); var groups = new List<TaskForce>(); TaskForce Force(string kind, int port) { var f = new TaskForce { Id = S.NextId++, Country = c.Id, Name = $"@fleet.{kind}|{++n}", Port = port }; S.Forces.Add(f); return f; } for (int i = 0; i < main && count[0] + count[2] + count[3] + big > 0; i++) groups.Add(Force("main", ports[i % ports.Count]));
                int sub = (count[6] + 9) / 10; var subs = Enumerable.Range(0, sub).Select(i => Force("sub", ports[(i * 2 + 1) % ports.Count])).ToList(); int esc = Math.Max(count[1] > 0 ? 1 : 0, (count[1] + count[0] / 3 + 7) / 10); var escs = Enumerable.Range(0, esc).Select(i => Force("escort", ports[i % ports.Count])).ToList(); var used = new HashSet<string>(); int uk = 1;
                void Make(ShipClass cls, int k, TaskForce f) { string pre = $"{c.Tag}/{cls}"; string? nm = null; if (cls != ShipClass.Submarine) { foreach (var q in C.Fleet.GetValueOrDefault(pre) ?? []) if (!used.Contains(q)) { nm = q; break; } nm ??= (C.Fleet.GetValueOrDefault(c.Tag) ?? []).FirstOrDefault(q => !used.Contains(q)); } nm ??= $"@ship.{cls}|{uk++}"; used.Add(nm); S.Ships.Add(new Ship { Id = S.NextId++, Country = c.Id, Name = nm, Class = cls, Year = Math.Min(S.Clock.Start.Year, 1922 + k % 14), Exp = Math.Clamp(x.Quality / 2, 100, 400), Crew = Rules.Ships[(int)cls].Crew * (cls is ShipClass.Destroyer or ShipClass.Escort or ShipClass.Submarine ? 1 : 1), Force = f.Id, Port = f.Port }); c.Active += Rules.Ships[(int)cls].Crew; }
                if (groups.Count > 0) { for (int i = 0; i < count[4]; i++) Make(ShipClass.Battleship, i, groups[i % groups.Count]); for (int i = 0; i < count[5]; i++) Make(ShipClass.Carrier, i, groups[(i + count[4]) % groups.Count]); for (int i = 0; i < count[3]; i++) Make(ShipClass.HeavyCruiser, i, groups[i % groups.Count]); for (int i = 0; i < count[2]; i++) Make(ShipClass.LightCruiser, i, groups[(i + 1) % groups.Count]); } for (int i = 0; i < count[0]; i++) Make(ShipClass.Destroyer, i, escs.Count > 0 && i % 3 == 0 ? escs[i % escs.Count] : groups[i % groups.Count]); for (int i = 0; i < count[1]; i++) Make(ShipClass.Escort, i, escs.Count > 0 ? escs[i % escs.Count] : groups[i % groups.Count]); for (int i = 0; i < count[6]; i++) Make(ShipClass.Submarine, i, subs[i % subs.Count]); S.Forces.RemoveAll(f => f.Country == c.Id && !S.Ships.Any(s => s.Force == f.Id));
            }
        }
        /// <summary>Every inhabitant goes to exactly one account; people in uniform are taken out of the regions they come from.</summary>
        void People()
        {
            foreach (var r in S.Regions) { long pop = Reg[r.Id].Pop * 1000L; long work = pop * 45 / 100, skill = work * (60 + 260L * r.Development / 1000) / 1000, idle = 80 - 20 * Math.Min(1000, r.Development) / 1000; r.Dependents = pop - work; r.IdleSkilled = skill * idle / 1000; r.Skilled = skill - r.IdleSkilled; long basic = work - skill; r.IdleBasic = basic * idle / 1000; r.Basic = basic - r.IdleBasic; }
            foreach (var c in cs) { long men = c.Active + c.Reserves + c.Recruits; var rs = S.Regions.Where(r => r.Owner == c.Id && r.Basic > 1000).ToList(); long tot = rs.Sum(r => r.Basic / 1000); if (tot == 0) continue; foreach (var r in rs) { long v = Math.Min(r.Basic * 6 / 10, men * (r.Basic / 1000) / tot); r.Basic -= v; } }
        }
        void Armies()
        {
            foreach (var c in cs)
            {
                c.AirExp = Math.Min(60, 12 + S.Wings.Where(a => a.Country == c.Id).Sum(a => a.Planes) / 60); c.ArmyExp = Math.Min(600, 200 + S.Divisions.Count(d => d.Country == c.Id) * 5);
                var ds = S.Divisions.Where(d => d.Country == c.Id && !d.Name.StartsWith("@div.garrison")).OrderBy(d => Map.SectorRegion[d.Sector]).ThenBy(d => d.Id).ToList(); if (ds.Count == 0) continue; int n = Math.Clamp((ds.Count + 11) / 12, 1, 40); var gen = c.Commanders.Where(g => g.Branch == "land").OrderByDescending(g => g.Rank).ThenByDescending(g => g.Organisation + g.Planning + g.Mobile + g.Defence).ThenBy(g => g.Id).ToList(); for (int i = 0; i < n; i++) { var a = new Army { Id = S.NextId++, Name = $"@army.n|{i + 1}", Commander = i < gen.Count ? gen[i].Id : -1, Colour = new[] { "#00675F", "#A53D23", "#2F5D8A", "#8A6D1F", "#6B3F7A", "#3F7A4C", "#8A2F55", "#4C4C4C" }[i % 8] }; c.Armies.Add(a); for (int k = i * ds.Count / n; k < (i + 1) * ds.Count / n; k++) ds[k].Army = a.Id; }
                var ad = c.Commanders.FirstOrDefault(g => g.Branch == "sea"); var main = S.Forces.FirstOrDefault(f => f.Country == c.Id); if (main == null) continue; Fleet? fl = null; int k2 = 0; foreach (var f in S.Forces.Where(f => f.Country == c.Id)) { if (fl == null || k2 % 10 == 0) { fl = new Fleet { Id = S.NextId++, Name = $"@fleet.n|{k2 / 10 + 1}", Commander = k2 == 0 && ad != null ? ad.Id : -1 }; c.Fleets.Add(fl); } f.Fleet = fl.Id; k2++; }
            }
        }

        // ---------------------------------------------------------------- stocks, trade and money from a trial run
        public double[] Flow = [];
        void Stocks()
        {
            // three trial days with full warehouses show what the economy of every state really uses and makes
            var t = w.Clone(true); t.CheckBalance = false; for (int i = 0; i < t.S.Stock.Length; i++) t.S.Stock[i] = 50_000_000; foreach (var r in t.S.Regions) { r.Labour = r.Energy = 1000; } var tax = new long[cs.Length]; for (int d = 0; d < 3; d++) { foreach (var c in t.S.Countries) { Array.Clear(c.Produced); Array.Clear(c.Consumed); } foreach (var c in t.S.Countries) { t.RefreshMods(c); if (!c.Exile) t.Economy.Daily(c); } } var use = t.Economy.Use; var need = new long[cs.Length, G]; for (int r = 0; r < R; r++) for (int g = 0; g < G; g++) need[S.Regions[r].Admin, g] += use[r * G + g];
            for (int r = 0; r < R; r++) { S.Regions[r].Labour = t.S.Regions[r].Labour; S.Regions[r].Energy = Math.Min(1000, t.S.Regions[r].Energy); S.Regions[r].Health = t.S.Regions[r].Health; }
            for (int r = 0; r < R; r++) for (int g = 0; g < G; g++) { long days = (Good)g switch { Good.Food => 26, Good.Consumer => 18, Good.Coal => 28, _ => 34 }; S.Stock[r * G + g] = use[r * G + g] * days; }
            var div = new long[cs.Length]; var men = new long[cs.Length]; var eq = new long[cs.Length, 8]; foreach (var d in S.Divisions) { div[d.Country]++; for (int k = 0; k < 8; k++) eq[d.Country, k] += d.Eq[k]; } var fuel = new long[cs.Length]; var mun = new long[cs.Length]; foreach (var d in S.Divisions) { var st = w.Land.Stats(d); fuel[d.Country] += st.Supply[2]; mun[d.Country] += st.MunFight; }
            foreach (var a in S.Wings) fuel[a.Country] += 60L * a.Planes / 2; foreach (var f in S.Forces) fuel[f.Country] += w.Navy.FuelNeed(f) / 12;
            foreach (var c in cs)
            {
                if (c.Exile) { c.Treasury = 4000; continue; } var x = D.Countries[c.Id]; var rs = S.Regions.Where(r => r.Admin == c.Id).Select(r => r.Id).ToArray(); var wt = rs.Select(r => (r == c.Capital ? 4.0 : 0) + S.Regions[r].B[(int)Bld.Warehouse] * .3 + S.Regions[r].B[(int)Bld.LogisticsHub] + S.Regions[r].B[(int)Bld.ArmyBase]).ToArray(); double ws = wt.Sum(); void Put(Good g, long total, int unit = 1) { long left = total / unit * unit; for (int i = 0; i < rs.Length; i++) { long v = (long)(total * wt[i] / ws) / unit * unit; v = Math.Min(v, left); S.Stock[rs[i] * G + (int)g] += v; left -= v; } S.Stock[c.Capital * G + (int)g] += left; }
                Put(Good.Munitions, mun[c.Id] * (w.AnyWar(c.Id) ? 45 : late ? 22 : 14) + 3000); Put(Good.Fuel, fuel[c.Id] * (c.Tag switch { "JAP" => 160, "USA" or "SOV" or "UKG" => 90, _ => 55 }) + 2000); Put(Good.SpareParts, div[c.Id] * 1500 + need[c.Id, (int)Good.SpareParts] * 15); for (int k = 0; k < 8; k++) if (eq[c.Id, k] > 0) Put((Good)((int)Good.SmallArms + k), eq[c.Id, k] * (120 + x.Reserves / (late ? 8 : 20)) * 1000 / 1000, 1000); long pop = rs.Sum(r => S.Regions[r].Civilians / 1000 * (150 + S.Regions[r].Development)) / 1000000; Put(Good.Trains, Math.Max(3, pop * 3 / 2 + rs.Length / 2) * 1000, 1000); Put(Good.Components, need[c.Id, (int)Good.Components] * 10 + 1500); Put(Good.Materials, 4000 + pop * 300); foreach (var (g, n) in new[] { (Good.Fighters, x.Fighters), (Good.Bombers, x.Bombers) }) if (n > 0) Put(g, n / 14 * 1000L, 1000);
                var m = t.S.Countries[c.Id].Day; c.Treasury = x.Treasury >= 0 ? x.Treasury : m.Taxes * 45 + 2000; c.Debt = x.Debt >= 0 ? x.Debt : m.Taxes * 365 * (x.Tag switch { "UKG" or "FRA" => 900, "USA" => 450, "GER" => 350, "SOV" => 50, "ITA" or "JAP" => 700, _ => 300 }) / 1000; c.LastMonth.Taxes = m.Taxes * 30; for (int g = 0; g < G; g++) c.Need[g] = need[c.Id, g];
            }
            // trade that existed before the start: importers buy from the best placed exporters
            var net = new long[cs.Length, G]; foreach (var c in t.S.Countries) for (int g = 0; g < G; g++) net[c.Id, g] = c.Produced[g] - need[c.Id, g]; 
            foreach (var g in HollowArmistice.Simulation.Diplomacy.DiplomacySystem.Tradable)
            {
                if (g is Good.Munitions) continue; foreach (var b in cs.Where(c => !c.Exile && net[c.Id, (int)g] < 0).OrderBy(c => net[c.Id, (int)g]).ThenBy(c => c.Id)) { long miss = -net[b.Id, (int)g] * 95 / 100; for (int k = 0; k < 5 && miss >= 5; k++) { int best = -1; long bs = long.MinValue; foreach (var s in cs) { long f = net[s.Id, (int)g]; if (s == b || s.Exile || f < 60 || w.AtWar(s.Id, b.Id)) continue; if (!Reachable(b, s)) continue; long sc = w.Opinion(s.Id, b.Id) + Math.Min(300, f * 100 / Math.Max(1, miss)) - Map.DistRegions(b.Capital, s.Capital) / 10 + (s.Overlord == b.Id || b.Overlord == s.Id ? 400 : 0); if (sc > bs) { bs = sc; best = s.Id; } } if (best < 0) break; long q = Math.Min(miss, net[best, (int)g] * 9 / 10); if (q < 5) { net[best, (int)g] = 0; continue; } net[best, (int)g] -= q; net[b.Id, (int)g] += q; miss -= q; S.Treaties.Add(new Treaty { Id = S.NextId++, Kind = TreatyKind.Trade, A = (short)best, B = b.Id, Until = 24 * (300 + (int)(StableHash.Of(b.Tag + g + k) % 400)), Good = g, Daily = q, Price = Rules.Goods[(int)g].Price }); } }
            }
            for (int i = 0; i < S.Stock.Length; i++) S.Ledger.Initial[i % G] += S.Stock[i]; foreach (var d in S.Divisions) { for (int k = 0; k < 8; k++) S.Ledger.Initial[(int)Good.SmallArms + k] += d.Eq[k] * 1000L; S.Ledger.Initial[(int)Good.Food] += d.Store[0]; S.Ledger.Initial[(int)Good.Munitions] += d.Store[1]; S.Ledger.Initial[(int)Good.Fuel] += d.Store[2]; S.Ledger.Initial[(int)Good.SpareParts] += d.Store[3]; } foreach (var a in S.Wings) S.Ledger.Initial[(int)a.Type] += a.Planes * 1000L;
        }
        readonly Dictionary<int, int[]> trees = [];
        bool Reachable(Country b, Country s) { if (!trees.TryGetValue(b.Id, out var cost)) { var t = w.Logistics.Routes(b.Capital, b.Id); trees[b.Id] = cost = (int[])t.Cost.Clone(); w.Logistics.Release(t); } if (cost[s.Capital] < int.MaxValue) return true; var u = w.Logistics.Routes(b.Capital, s.Id, b.Id); bool ok = u.Cost[s.Capital] < int.MaxValue; w.Logistics.Release(u); return ok; }
        void Goals()
        {
            foreach (var c in cs) if (!D.Countries[c.Id].Dormant) w.Score.Assign(c);
            w.Score.Review();
        }
    }
}
