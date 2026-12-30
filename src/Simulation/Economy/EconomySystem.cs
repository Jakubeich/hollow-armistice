using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Economy;

/// <summary>Daily economy of one state: labour, energy, extraction, farming, processing, lines, consumption, construction and budget.</summary>
public sealed class EconomySystem(WorldSim w)
{
    const int G = WorldRules.G;
    WorldState S => w.S; WorldRules Rules => w.Rules;
    public static readonly Good[] DepositGoods = [Good.Coal, Good.Iron, Good.Oil, Good.Aluminium, Good.Copper, Good.Rubber, Good.Timber, Good.Steel];
    /// <summary>Daily use of a good in a region, used as the base of stock targets by the logistics system.</summary>
    public long[] Use { get => S.Use; set => S.Use = value; }
    public void Want(int r, Good g, long v) { if (v > 0) Use[r * G + (int)g] += v; }

    /// <summary>Registers a daily use so that logistics keeps a stock of the good in the region.</summary>
    public void Request(int r, Good g, long v) { if (Use.Length > 0) Want(r, g, v); }

    public void Daily(Country c)
    {
        if (Use.Length == 0) Use = new long[w.R * G];
        var regs = w.RegionsOf[c.Id]; foreach (int r in regs) Array.Clear(Use, r * G, G);
        c.Day = new Budget();
        Construction(c);
        foreach (int r in regs) Labour(c, S.Regions[r]);
        Energy(c, regs);
        foreach (int r in regs) { Extract(c, S.Regions[r]); Process(c, S.Regions[r]); }
        Lines(c);
        foreach (int r in regs) Live(c, S.Regions[r]);
        Money(c, regs);
        if (w.Now.Day == 1) Monthly(c);
    }
    public void ExileDaily(Country c)
    {
        c.Day = new Budget(); if (Use.Length == 0) Use = new long[w.R * G];
        c.Day.Aid = c.Host >= 0 ? 300 : 0; c.Treasury += c.Day.Aid; c.Day.Army = Math.Min(c.Treasury, c.Active * w.Val("soldier_wage_per_10000") / 10000); c.Treasury -= c.Day.Army;
        if (w.Now.Day == 1) Monthly(c);
    }

    // ---------------------------------------------------------------- labour and population
    public long Jobs(RegionState r) { long j = 0; for (int b = 0; b < r.B.Length; b++) j += (long)r.B[b] * Rules.Buildings[b].Workers * 1000; return j; }
    void Labour(Country c, RegionState r)
    {
        // births and natural deaths, carried remainder
        long civ = r.Civilians; r.BirthRest += civ * (r.Food >= 850 ? 28 : r.Food >= 600 ? 5 : -20); long born = r.BirthRest / 1_000_000; r.BirthRest -= born * 1_000_000; if (born > 0) { r.Dependents += born; S.Births += born; } else if (born < 0) { long d = Math.Min(-born, r.Dependents); r.Dependents -= d; S.NaturalDeaths += d; }
        long grow = Math.Min(born > 0 ? born * 55 / 100 : 0, r.Dependents); r.Dependents -= grow; r.IdleBasic += grow;
        // refugees settle slowly
        long settle = Math.Min(r.Refugees, r.Refugees / 180 + 1); if (r.Refugees > 0 && !w.AnyWar(c.Id)) { r.Refugees -= settle; r.Dependents += settle * 55 / 100; r.IdleBasic += settle - settle * 55 / 100; }
        long work = r.Workforce; long farm = work * (680 - 560 * Math.Min(1000, r.Development) / 1000) / 1000; long jobs = Jobs(r) + farm + work * (40 + 210 * r.Development / 1000) / 1000;
        long wantSkilled = Math.Min(jobs / 3, r.Skilled + r.IdleSkilled), wantBasic = Math.Min(Math.Max(0, jobs - wantSkilled), r.Basic + r.IdleBasic);
        long step = work / 25 + 1, dS = Math.Clamp(wantSkilled - r.Skilled, -Math.Min(step, r.Skilled), Math.Min(step, r.IdleSkilled)), dB = Math.Clamp(wantBasic - r.Basic, -Math.Min(step, r.Basic), Math.Min(step, r.IdleBasic));
        r.Skilled += dS; r.IdleSkilled -= dS; r.Basic += dB; r.IdleBasic -= dB;
        long edu = Math.Min(r.IdleBasic, (r.B[(int)Bld.University] * 60L + r.Workforce / 60000) * (1000 + w.M(c.Id, Mod.Research)) / 1000); if ((r.Skilled + r.IdleSkilled) * 3 < work) { r.IdleBasic -= edu; r.IdleSkilled += edu; }
        long emp = r.Basic + r.Skilled; int fill = jobs <= 0 ? 1000 : (int)Math.Min(1000, emp * 1000 / jobs); long needS = Jobs(r) / 3; int skill = needS <= 0 ? 1000 : (int)Math.Min(1000, (r.Skilled + r.IdleSkilled / 2) * 1000 / Math.Max(1, needS));
        int calm = 1000 - r.Unrest / 3 - r.Resistance / 2; r.Labour = Math.Max(50, (fill * 7 + Math.Min(fill, skill) * 3) / 10 * calm / 1000);
    }

    /// <summary>Electricity used by households and services; it grows faster than development.</summary>
    public static long HomeEnergy(long people, int dev) => people / 1000 * (1000 + 9L * dev + 18L * dev * dev / 1000) / 1000;
    // ---------------------------------------------------------------- energy: one balance per connected part of the territory
    readonly Dictionary<int, int> comp = [];
    void Energy(Country c, List<int> regs)
    {
        comp.Clear(); int nc = 0; var stack = new Stack<int>(); var need = new List<long>(); var make = new List<long>();
        foreach (int s in regs)
        {
            if (comp.ContainsKey(s)) continue; int id = nc++; stack.Push(s); comp[s] = id; need.Add(0); make.Add(0);
            while (stack.Count > 0) { int r = stack.Pop(); foreach (int q in w.Map.Regions[r].Neighbours) if (S.Regions[q].Admin == c.Id && comp.TryAdd(q, id)) stack.Push(q); }
        }
        int mod = 1000 + w.M(c.Id, Mod.Energy);
        foreach (int i in regs)
        {
            var r = S.Regions[i]; int k = comp[i]; long n = HomeEnergy(r.Civilians, r.Development); for (int b = 0; b < r.B.Length; b++) n += r.Eff((Bld)b) * (long)Rules.Buildings[b].Energy; need[k] += n;
            long cap = r.Eff(Bld.PowerPlant) * 30L * mod / 1000; if (cap <= 0) continue; long hydro = cap * r.Hydro / 1000, thermal = cap - hydro; long coal = thermal / 70; Want(i, Good.Coal, coal);
            long got = w.Consume(c.Id, i, Good.Coal, coal);
            // stations without coal burn oil, then wood, at a worse rate
            if (got < coal) { long miss = coal - got; long oil = w.Consume(c.Id, i, Good.Oil, Math.Min(miss * 7 / 10, w.Stock(i, Good.Oil) / 4)); got += oil * 10 / 7; miss = coal - got; if (miss > 0) got += w.Consume(c.Id, i, Good.Timber, Math.Min(miss * 2, w.Stock(i, Good.Timber) / 5)) / 2; }
            make[k] += hydro + (coal > 0 ? thermal * Math.Min(coal, got) / coal : 0);
        }
        foreach (int i in regs) { int k = comp[i]; int e = need[k] <= 0 ? 1000 : (int)Math.Min(1000, make[k] * 1000 / need[k]); var r = S.Regions[i]; e = Math.Max(150, e); r.Energy = (r.Energy * 2 + e) / 3; }
    }

    // ---------------------------------------------------------------- raw materials and food
    void Extract(Country c, RegionState r)
    {
        int infra = 700 + 30 * Math.Min(10, r.Eff(Bld.Railway) / 1000); int occ = OccupationYield(c, r); long common = Math.Min(r.Labour, r.Energy + 200) > 1000 ? 1000 : Math.Min(r.Labour, r.Energy + 200);
        for (int d = 0; d < 8; d++)
        {
            long dep = r.Deposit[d]; if (dep <= 0) continue; var g = DepositGoods[d]; long full = dep; if (g is not (Good.Timber or Good.Rubber)) { long needLv = 1 + dep / 6000; full = dep * Math.Min(1500, r.Eff(Bld.Mine) / needLv) / 1000; }
            // pits slow down when the national depots are full
            full = full * Glut(c, g, 150, 1_000_000) / 1000;
            w.Produce(c.Id, r.Id, g, full * common / 1000 * infra / 1000 * (1000 + w.M(c.Id, Mod.Extraction)) / 1000 * occ / 1000);
        }
        int wx = r.Weather switch { World.Weather.Flood => 500, World.Weather.Frost => 950, World.Weather.Heat => 900, _ => 1000 };
        w.Produce(c.Id, r.Id, Good.Food, r.Farm * (500 + r.Labour / 2) / 1000 * wx / 1000 * (1000 + 30 * r.B[(int)Bld.Agriculture] + w.M(c.Id, Mod.Farming)) / 1000 * (1000 + occ) / 2000);
    }
    /// <summary>Works slow down when the national depots hold far more than the state uses; permille of the normal pace.</summary>
    public int Glut(Country c, Good g, int days, long floor) { long limit = c.Need[(int)g] * days + floor, have = Stockpile(c, g); return have <= limit ? 1000 : 1000 - (int)Math.Min(850, (have - limit) * 1000 / Math.Max(1, limit)); }
    long Stockpile(Country c, Good g) => w.Memo(2, c.Id, (int)g, () => w.National(c.Id, g));
    public int OccupationYield(Country c, RegionState r) => r.Owner == c.Id || w.Allied(r.Owner, c.Id) && w.S.Countries[r.Owner].Overlord == c.Id ? 1000 : Math.Clamp(550 + w.M(c.Id, Mod.Occupation) + r.Loyalty / 4 - r.Resistance / 2, 100, 1000);

    void Process(Country c, RegionState r)
    {
        int eff = Math.Min(r.Labour, r.Energy), occ = OccupationYield(c, r), pm = 1000 + w.M(c.Id, Mod.Production);
        long steel = r.Eff(Bld.Steelworks) * 2L * eff / 1000 * pm / 1000 * occ / 1000 * Glut(c, Good.Steel, 120, 800_000) / 1000;
        if (steel > 0)
        {
            Want(r.Id, Good.Iron, steel); Want(r.Id, Good.Coal, steel * 6 / 10); long can = Math.Min(steel, Math.Min(w.Stock(r.Id, Good.Iron), w.Stock(r.Id, Good.Coal) * 10 / 6)); if (can > 0) { w.Consume(c.Id, r.Id, Good.Iron, can); w.Consume(c.Id, r.Id, Good.Coal, can * 6 / 10); w.Produce(c.Id, r.Id, Good.Steel, can); }
        }
        long cap = r.Eff(Bld.Refinery) * 4L * eff / 1000 * pm / 1000 * Glut(c, Good.Fuel, 0, FuelReserve(c)) / 1000;
        if (cap > 0)
        {
            Want(r.Id, Good.Oil, cap); long got = w.Consume(c.Id, r.Id, Good.Oil, cap); w.Produce(c.Id, r.Id, Good.Fuel, got); long rest = cap - got; int syn = w.M(c.Id, Mod.SynthFuel);
            if (rest > 0 && syn > 0) { long f = Math.Min(rest, cap * syn / 1000); Want(r.Id, Good.Coal, f * 2); long coal = w.Consume(c.Id, r.Id, Good.Coal, f * 2); w.Produce(c.Id, r.Id, Good.Fuel, coal / 2); }
            int sr = w.M(c.Id, Mod.SynthRubber); if (sr > 0) { long f = cap * sr / 4000; Want(r.Id, Good.Coal, f); long coal = w.Consume(c.Id, r.Id, Good.Coal, f); w.Produce(c.Id, r.Id, Good.Rubber, coal); }
        }
    }

    /// <summary>Fuel the state wants in depots: a season of war for its army, fleet and air force.</summary>
    public long FuelReserve(Country c) => w.Memo(3, c.Id, 0, () => { long v = 1_000_000; foreach (var d in S.Divisions) if (d.Country == c.Id) v += w.Land.Stats(d).Supply[2] * 120; foreach (var a in S.Wings) if (a.Country == c.Id) v += a.Planes * 4000L; foreach (var f in S.Forces) if (f.Country == c.Id) v += w.Navy.FuelNeed(f) * 20; return v; });
    // ---------------------------------------------------------------- production lines
    void Lines(Country c)
    {
        for (int i = 0; i < S.Lines.Count; i++) { var l = S.Lines[i]; if (l.Country == c.Id) RunLine(c, l); }
    }
    public long LineWork(Country c, Line l, out int factories)
    {
        var r = S.Regions[l.Region]; int lv = r.Eff(l.Plant); factories = r.B[(int)l.Plant]; l.Staff = r.Labour; l.Power = r.Energy; bool civil = l.Plant is Bld.CivilFactory or Bld.Engineering;
        long work = ProductionMath.DailyWork(Rules.Balance.BaseWork * (long)lv / 1000, l.Experience, r.Labour, r.Energy); int m = 1000 + w.M(c.Id, Mod.Production) + (civil ? 0 : w.M(c.Id, Mod.ArmsOutput)) - c.I(Ind.Corruption) / 8; return work * m / 1000 * OccupationYield(c, r) / 1000;
    }
    void RunLine(Country c, Line l)
    {
        var p = Rules.Products[l.Product]; var r = S.Regions[l.Region]; if (r.Admin != c.Id) { l.Blocked = "line.lost"; return; }
        long work = LineWork(c, l, out int fac); l.LastOutput = 0; if (fac <= 0 || work <= 0) { l.Blocked = "line.no_plant"; return; }
        var (gs, am) = Rules.ProductInputs[l.Product]; int costMod = p.Good < Good.SmallArms || p.Good >= Good.Count || p.Good == Good.Trains ? p.Ship is { } sc ? w.Yards.Cost(c, sc, c.ActiveShip[(int)sc]) : 1000 : DesignCost(c, l); long cost = p.Work * 1000L * costMod / 1000;
        long expect = work / Math.Max(1, cost) + 1; for (int k = 0; k < gs.Length; k++) Want(l.Region, (Good)gs[k], Math.Max(work * am[k] / Math.Max(1, cost), p.Ship != null ? am[k] / 20 : 0)); _ = expect;
        l.Blocked = ""; if (p.Ship == null && p.Good < Good.SmallArms && p.Good != Good.Munitions) { int gl = Glut(c, p.Good, 90, 300_000); if (gl < 1000) { work = work * gl / 1000; if (gl < 500) l.Blocked = "line.glut"; } }
        // money limits arms orders of a bankrupt treasury
        if (p.Ship != null)
        {
            // ships draw their materials step by step, so that a hull does not swallow a year of steel at once
            long left = cost - l.Work, step = Math.Min(work, left); long share = step; foreach (int k in Enumerable.Range(0, gs.Length)) { long need = am[k] * (long)costMod / 1000 * step / cost + 1; long have = w.Stock(l.Region, (Good)gs[k]); if (have < need) { share = Math.Min(share, step * have / need); l.Blocked = "@good." + (Good)gs[k]; } }
            if (share > 0) { for (int k = 0; k < gs.Length; k++) w.Consume(c.Id, l.Region, (Good)gs[k], am[k] * (long)costMod / 1000 * share / cost + (share == step ? 1 : 0)); l.Work += share; }
            if (l.Work >= cost) { l.Work = 0; l.Done++; l.LastOutput = 1000; w.Navy.Launch(c, p.Ship.Value, l.Region); }
        }
        else
        {
            bool st = l.Started; long pr = l.Work; long made = ProductionMath.Advance(ref pr, ref st, work, cost, n =>
            {
                long can = n; for (int k = 0; k < gs.Length; k++) { long need = am[k] * (long)costMod / 1000; if (need <= 0) continue; long q = w.Stock(l.Region, (Good)gs[k]) / need; if (q < can) { can = q; l.Blocked = "@good." + (Good)gs[k]; } }
                if (can > 0) for (int k = 0; k < gs.Length; k++) w.Consume(c.Id, l.Region, (Good)gs[k], am[k] * (long)costMod / 1000 * can); return can;
            });
            l.Work = pr; l.Started = st; l.Done += made; l.LastOutput = made * 1000; if (made > 0) { w.Produce(c.Id, l.Region, p.Good, made * 1000); if (p.Good >= Good.SmallArms) { BlendQuality(c, p.Good, made * 1000); if (Military.BureauSystem.Modular(p.Good)) w.Bureau.Made(c, p.Good, DesignOf(c, l), made * 1000); } }
        }
        if (l.Blocked == "") l.Experience = ProductionMath.Learn(l.Experience, Math.Min(r.Labour, r.Energy));
        long value = work * w.Val("arms_wage") / 2000; if (l.Plant is not (Bld.CivilFactory or Bld.Engineering)) c.Day.Production += value;
    }
    /// <summary>Points one piece of the line costs with the design in use.</summary>
    public long UnitCost(Country c, Line l) { var p = Rules.Products[l.Product]; return p.Work * (long)(p.Ship is { } s ? w.Yards.Cost(c, s, c.ActiveShip[(int)s]) : p.Good < Good.SmallArms || p.Good >= Good.Count || p.Good == Good.Trains ? 1000 : DesignCost(c, l)); }
    /// <summary>Design a line builds: its own, or the one in use for the goods.</summary>
    public Design? DesignOf(Country c, Line l) { var g = Rules.Products[l.Product].Good; return l.Design != 0 && c.Designs.Find(d => d.Id == l.Design) is { } d && d.Good == g ? d : Active(c, g); }
    public int DesignCost(Country c, Line l) => w.Bureau.Cost(c, Rules.Products[l.Product].Good, DesignOf(c, l));
    public static Design? Active(Country c, Good g) { int id = g < Good.SmallArms || (int)g >= c.ActiveDesign.Length ? 0 : c.ActiveDesign[(int)g]; return id == 0 ? null : c.Designs.Find(d => d.Id == id); }
    /// <summary>New equipment changes the average quality of the national park only in proportion to its share.</summary>
    public void BlendQuality(Country c, Good g, long made)
    {
        long have = w.National(c.Id, g) + HeldByUnits(c, g); int q = ProducedQuality(c, g); c.Quality[(int)g] = have <= made ? q : (int)((c.Quality[(int)g] * (have - made) + q * made) / have);
    }
    public long HeldByUnits(Country c, Good g)
    {
        return w.Memo(4, c.Id, (int)g, () => { long t = 0; if (g <= Good.HeavyTanks) { foreach (var d in S.Divisions) if (d.Country == c.Id) t += d.Eq[(int)g - (int)Good.SmallArms] * 1000L; } else foreach (var a in S.Wings) if (a.Country == c.Id && a.Type == g) t += a.Planes * 1000L;
        return t; });
    }
    public void ClearCache() => S.MemoDay = -1;
    public int TechQuality(Country c, Good g) { int q = 1000; for (int i = 0; i < c.Tech.Length; i++) if (c.Tech[i] == 1 && Rules.Techs[i].Quality > 0 && Rules.Techs[i].QualityOf == g.ToString()) q += Rules.Techs[i].Quality; return q; }
    public int ProducedQuality(Country c, Good g) { int q = TechQuality(c, g); var d = Military.BureauSystem.Modular(g) ? null : Active(c, g); return d == null ? q : q * ((d.Attack + d.Protection + d.Mobility) / 3) / 1000; }

    // ---------------------------------------------------------------- civil consumption
    void Live(Country c, RegionState r)
    {
        long civ = r.Civilians; long food = civ * w.Val("food_per_million") / 1_000_000; Want(r.Id, Good.Food, food); int ration = 1000 - Math.Max(0, -w.M(c.Id, Mod.ConsumerNeed)) / 4;
        long eat = food * ration / 1000; long got = w.Consume(c.Id, r.Id, Good.Food, eat); int cover = food == 0 ? 1000 : (int)(got * 1000 / Math.Max(1, food)); r.Food = (r.Food * 4 + cover) / 5;
        long goods = civ * (w.Val("consumer_base") + (long)w.Val("consumer_dev") * r.Development / 1000) / 1_000_000 * Math.Max(300, 1000 + w.M(c.Id, Mod.ConsumerNeed)) / 1000; Want(r.Id, Good.Consumer, goods); got = w.Consume(c.Id, r.Id, Good.Consumer, goods); cover = goods == 0 ? 1000 : (int)(got * 1000 / goods); r.Goods = (r.Goods * 9 + cover) / 10;
        int beds = (int)Math.Min(1000, r.B[(int)Bld.Hospital] * 1_000_000L * 400 / Math.Max(1, civ) + 350 + r.Development / 3); r.Health = Math.Clamp((r.Health * 9 + Math.Min(1000, beds + w.M(c.Id, Mod.Medical) / 4 + c.SocialRate / 5 - 100)) / 10, 0, 1000);
        // infrastructure upkeep and automatic repair of ordinary wear
        long spares = 0; for (int b = 0; b < r.B.Length; b++) spares += r.B[b]; spares = spares * 3; Want(r.Id, Good.SpareParts, spares); long sp = w.Consume(c.Id, r.Id, Good.SpareParts, spares); int fix = spares == 0 ? 1000 : (int)(sp * 1000 / spares);
        for (int b = 0; b < r.B.Length; b++) if (r.Dmg[b] > 0 && r.B[b] > 0) r.Dmg[b] = Math.Max(0, r.Dmg[b] - (2 + fix / 250) * (1000 + w.M(c.Id, Mod.Repair)) / 1000);
    }

    // ---------------------------------------------------------------- construction
    public int CrewsOf(Country c) { int f = 0; foreach (int r in w.RegionsOf[c.Id]) f += S.Regions[r].B[(int)Bld.CivilFactory]; return Math.Clamp(1 + f / 8, 1, 30); }
    public static readonly Good[] BuildGoods = [Good.Materials, Good.Steel, Good.Components];
    void Construction(Country c)
    {
        int crews = CrewsOf(c); int speed = 1000 + w.M(c.Id, Mod.Construction);
        for (int pass = 0; pass < 2 && crews > 0; pass++)
            for (int i = 0; i < S.Projects.Count && crews > 0; i++)
            {
                var p = S.Projects[i]; if (p.Country != c.Id || p.Paused || (pass == 0) != p.Repair) continue; var r = S.Regions[p.Region]; p.Blocked = "";
                if (r.Admin != c.Id) { p.Blocked = "build.lost"; continue; }
                int use = Math.Min(crews, p.Crews); crews -= use; long work = (long)use * w.Val("crew_work") * speed / 1000 * Math.Max(300, Math.Min(r.Labour, 1000)) / 1000; if (r.Weather is World.Weather.Frost or World.Weather.Snow or World.Weather.Flood) work = work * 7 / 10;
                // materials must be on the site in proportion to the work done
                long goal = Math.Min(p.Need, p.Work + work); for (int g = 0; g < 3; g++) { long want = p.Total[g] * goal / Math.Max(1, p.Need) - p.Paid[g]; if (want > 0) { ref long st = ref w.Stock(p.Region, BuildGoods[g]); long t = Math.Min(st, want); st -= t; p.Paid[g] += t; } if (p.Total[g] > 0) { long can = p.Paid[g] * p.Need / p.Total[g]; if (can < goal) { goal = Math.Max(p.Work, can); p.Blocked = "@good." + BuildGoods[g]; } } }
                c.Day.Building += use * w.Val("crew_wage") * 3L; p.Work = (int)goal; if (p.Work >= p.Need) { Finish(c, p); S.Projects.RemoveAt(i--); }
            }
    }
    public long ProjectWant(Project p, int g) => Math.Max(0, p.Total[g] - p.Paid[g]);
    void Finish(Country c, Project p)
    {
        for (int g = 0; g < 3; g++) { w.UseUp(c.Id, BuildGoods[g], p.Paid[g]); }
        var r = S.Regions[p.Region]; int b = (int)p.Building; if (p.Repair) r.Dmg[b] = 0; else { r.Dmg[b] = r.Dmg[b] * r.B[b] / (r.B[b] + 1); r.B[b]++; AfterBuild(c, p.Region, p.Building); }
        w.Log("build", 1, new(p.Repair ? "log.repaired" : "log.built", "@bld." + p.Building, "#r" + p.Region), c.Id, p.Region); w.Promises.OnBuilt(c, p);
    }
    public void AfterBuild(Country c, int region, Bld b)
    {
        if (b is not (Bld.CivilFactory or Bld.Engineering or Bld.ArmsFactory or Bld.VehiclePlant or Bld.AircraftPlant or Bld.Shipyard)) return; if (S.Lines.Any(l => l.Region == region && l.Plant == b)) return; AddLine(c, region, b, DefaultProduct(c, b));
    }
    public int DefaultProduct(Country c, Bld b) => Rules.ProductIndex[b switch { Bld.CivilFactory => "consumer", Bld.Engineering => "components", Bld.ArmsFactory => "small_arms", Bld.VehiclePlant => "trucks", Bld.AircraftPlant => "fighters", _ => "merchant" }];
    public Line AddLine(Country c, int region, Bld b, int product) { var l = new Line { Id = w.Id(), Country = c.Id, Region = region, Plant = b, Product = product, SinceHour = w.Hour }; S.Lines.Add(l); return l; }
    /// <summary>Returns unused material to the regional stock; spent work is lost.</summary>
    public void Cancel(Project p)
    {
        for (int g = 0; g < 3; g++) { long used = p.Total[g] * p.Work / Math.Max(1, p.Need), back = Math.Max(0, p.Paid[g] - used); w.Stock(p.Region, BuildGoods[g]) += back; w.UseUp(p.Country, BuildGoods[g], p.Paid[g] - back); }
        S.Projects.Remove(p);
    }
    public static readonly Bld[] Movable = [Bld.ArmsFactory, Bld.VehiclePlant, Bld.AircraftPlant, Bld.Engineering, Bld.CivilFactory];
    /// <summary>
    /// Dismantles one level of a factory and sends it inland by rail. It arrives in ruins and has to be repaired before it works.
    /// A state can move one level per started forty regions a day, and only from a region that still has a working railway.
    /// </summary>
    public string Evacuate(Country c, int region, Bld b)
    {
        var r = S.Regions[region]; if (r.Admin != c.Id) return "build.not_yours"; if (!Movable.Contains(b) || r.B[(int)b] == 0) return "evac.nothing"; if (r.Eff(Bld.Railway) < 500) return "evac.rail"; long today = c.Flags.GetValueOrDefault("evac_day"), done = today / 100 == w.Day ? today % 100 : 0; if (done >= 1 + w.RegionsOf[c.Id].Count / 40) return "evac.today";
        int best = -1; long bs = long.MinValue; foreach (int q in w.RegionsOf[c.Id]) { var x = S.Regions[q]; if (q == region || x.Owner != c.Id || x.B[(int)b] >= Rules.Buildings[(int)b].Max || x.B[(int)Bld.Railway] == 0) continue; int near = 9999; foreach (int e in w.Map.Regions[q].Neighbours) if (S.Regions[e].Admin >= 0 && w.AtWar(c.Id, S.Regions[e].Admin)) near = 0; if (near == 0) continue; long dist = w.Map.DistRegions(region, q); if (dist < 400) continue; long v = x.Workforce / 5000 + x.Labour / 4 - x.B[..10].Sum() * 15 - Math.Abs(dist - 1300) / 3; if (v > bs) { bs = v; best = q; } }
        if (best < 0) return "evac.nowhere"; c.Flags["evac_day"] = w.Day * 100 + done + 1; var t = S.Regions[best]; int i = (int)b; r.B[i]--; if (r.B[i] == 0) { r.Dmg[i] = 0; S.Lines.RemoveAll(l => l.Region == region && l.Plant == b); } t.Dmg[i] = (t.Dmg[i] * t.B[i] + 900) / (t.B[i] + 1); t.B[i]++; AfterBuild(c, best, b); w.Log("economy", 2, new("log.evacuated", "@bld." + b, "#r" + region, "#r" + best), c.Id, best); return "";
    }
    public Project? Start(Country c, int region, Bld b, bool repair, out string why)
    {
        var d = Rules.Buildings[(int)b]; var r = S.Regions[region]; why = ""; int pending = S.Projects.Count(p => p.Region == region && p.Building == b && !p.Repair);
        if (r.Admin != c.Id) why = "build.not_yours"; else if (repair ? r.Dmg[(int)b] <= 0 : r.B[(int)b] + pending >= d.Max) why = repair ? "build.no_damage" : "build.max"; else if (b is Bld.Port or Bld.Shipyard or Bld.NavalBase or Bld.CoastalFort && w.Map.Regions[region].PortZone < 0) why = "build.no_coast"; else if (repair && S.Projects.Any(p => p.Region == region && p.Building == b && p.Repair)) why = "build.already";
        if (why != "") return null; int f = repair ? Math.Max(50, r.Dmg[(int)b] * r.B[(int)b] / 2) : 1000; int need = d.Work * f / 1000;
        if (d.Group == "industry") need = need * (1000 + 8 * Math.Min(60, r.B[..10].Sum())) / 1000;
        var p2 = new Project { Id = w.Id(), Country = c.Id, Region = region, Building = b, Need = need, Repair = repair, Started = w.Hour, Total = [d.Materials * 1000L * f / 1000, d.Steel * 1000L * f / 1000, d.Components * 1000L * f / 1000], Priority = 1 }; S.Projects.Add(p2); return p2;
    }

    // ---------------------------------------------------------------- budget
    public static int DevFactor(int dev) => 70 + (int)(450L * dev / 1000 + 480L * dev / 1000 * dev / 1000);
    void Money(Country c, List<int> regs)
    {
        long tax = 0, admin = 0, social = 0; foreach (int i in regs) { var r = S.Regions[i]; int f = DevFactor(r.Development); long em = r.Basic + r.Skilled; tax += em * w.Val("tax_per_million_workers") / 1000 * f / 1000 * (400 + r.Goods * 3 / 10 + r.Labour * 3 / 10) / 1000 * OccupationYield(c, r) / 1000 / 1000; admin += r.Civilians * w.Val("admin_per_million") / 1_000_000 * (200 + 8 * f / 10); social += r.Civilians * w.Val("social_per_million") / 1_000_000 * (100 + 9 * f / 10); }
        admin /= 1000; social /= 1000; var b = c.Day; int rate = 400 + c.TaxRate * 12 / 10;
        b.Taxes = tax * rate / 1000 * (1000 + w.M(c.Id, Mod.TaxIncome) - c.I(Ind.Corruption) / 3) / 1000; b.Admin = admin * Math.Max(300, 1000 + w.M(c.Id, Mod.AdminCost)) / 1000; b.Social = social * c.SocialRate / 500;
        b.Army = ArmyCost(c, regs); b.Research = w.Research.Capacity(c) * w.Val("research_cost") / 1000 * c.ResearchRate / 500; b.Interest = c.Debt * w.Val("interest_permille_year") / 365000;
        long delta = b.Taxes - b.Admin - b.Social - b.Army - b.Research - b.Interest - b.Building - b.Production; c.Treasury += delta;
        if (c.Treasury < 0) { long loan = -c.Treasury + b.Taxes * 5; c.Debt += loan; c.Treasury += loan; } else if (c.Treasury > b.Taxes * 120 && c.Debt > 0) { long pay = Math.Min(c.Debt, c.Treasury / 40); c.Debt -= pay; c.Treasury -= pay; }
        // no government can owe more than eight years of income; creditors write the rest off at a political price
        long limit = Math.Max(1, b.Taxes) * 365 * 8; if (c.Debt > limit) { c.Debt = limit * 7 / 10; w.Shift(c, Ind.Reputation, -60, new("cause.default")); w.Shift(c, Ind.Stability, -80, new("cause.default")); w.Log("budget", 3, new("log.default", "$" + c.Tag), c.Id); }
        void Add(Budget m) { m.Taxes += b.Taxes; m.Army += b.Army; m.Building += b.Building; m.Research += b.Research; m.Admin += b.Admin; m.Social += b.Social; m.Interest += b.Interest; m.Production += b.Production; m.Other += b.Other; } Add(c.Month);
    }
    /// <summary>Pay and upkeep follow the price level of the state: a conscript costs far less in a poor country than in a rich one.</summary>
    public long ArmyCost(Country c, List<int> regs)
    {
        long pop = 0, d = 0; foreach (int i in regs) { long v = S.Regions[i].Civilians / 1000; pop += v; d += v * S.Regions[i].Development; } long price = 220 + 780 * (pop > 0 ? d / pop : 300) / 1000;
        return (c.Active * w.Val("soldier_wage_per_10000") / 10000 * c.UpkeepRate / 1000 + w.DivCount.ElementAtOrDefault(c.Id) * (long)w.Val("equipment_upkeep_per_division")) * price / 1000;
    }
    void Monthly(Country c)
    {
        int f = 0; foreach (var a in new[] { c.Produced, c.Consumed, c.Imported, c.Exported, c.Lost }) foreach (long v in a) { c.Flow[f] = v - c.FlowMark[f]; c.FlowMark[f++] = v; }
        c.LastMonth = c.Month; c.Month = new Budget(); long pop = 0, ind = 0; foreach (int i in w.RegionsOf[c.Id]) { var r = S.Regions[i]; pop += r.Civilians; for (int b = 0; b <= (int)Bld.Refinery; b++) ind += r.B[b]; }
        c.Stats.Add(new MonthStat { Month = w.Now.Year * 12 + w.Now.Month - 1, Population = pop, Industry = ind, Treasury = c.Treasury, Debt = c.Debt, Divisions = w.DivCount.ElementAtOrDefault(c.Id), Men = c.Active, Dead = c.Dead + c.CivilDead, Trust = c.I(Ind.Trust), Stability = c.I(Ind.Stability), Regions = w.RegionsOf[c.Id].Count, Steel = c.Flow[(int)Good.Steel], Food = c.Flow[(int)Good.Food] }); if (c.Stats.Count > 200) c.Stats.RemoveAt(0);
    }
    public void Pay(Country from, Country to, long amount) { from.Treasury -= amount; from.Day.Trade -= amount; to.Treasury += amount; to.Day.Trade += amount; from.Month.Trade -= amount; to.Month.Trade += amount; }
}
