using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.LandCombat;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>Divisions: daily supply, reinforcement, movement, hourly battles, retreat and capture.</summary>
public sealed class LandSystem(WorldSim w)
{
    const int G = WorldRules.G; public const int MaxCohesion = 100000; const int RetreatAt = 20000;
    WorldState S => w.S; MapDef Map => w.Map;
    /// <summary>What troops want from regional stocks: country → (region*G+good → amount).</summary>
    public SortedDictionary<int, SortedDictionary<int, long>> Requests => S.Requests;
    readonly Dictionary<(int, int), TemplateStats> stats = [];
    public void ClearCache() { stats.Clear(); fits.Clear(); w.DivCount = new int[w.N]; foreach (var d in S.Divisions) w.DivCount[d.Country]++; }
    public TemplateStats Stats(Division d) => Stats(d.Country, d.Template);
    public TemplateStats Stats(int c, int template) { if (stats.TryGetValue((c, template), out var s)) return s; var t = w.TemplateIndex[c].TryGetValue(template, out var x) ? x : S.Countries[c].Templates[0]; if (!fits.TryGetValue(c, out var f)) fits[c] = f = w.Bureau.Fits(S.Countries[c]); return stats[(c, template)] = TemplateStats.Of(t, w.Rules, f); }
    readonly Dictionary<int, int[][]> fits = [];
    /// <summary>Values of the vehicles moved; patterns of the country are counted again when needed.</summary>
    public void StatsChanged(int c) { fits.Remove(c); foreach (var k in stats.Keys.Where(k => k.Item1 == c).ToList()) stats.Remove(k); }
    public void TemplateChanged(int c) { foreach (var k in stats.Keys.Where(k => k.Item1 == c).ToList()) stats.Remove(k); w.TemplateIndex[c] = S.Countries[c].Templates.ToDictionary(t => t.Id); }

    public int EquipmentRatio(Division d) { var s = Stats(d); long have = 0, need = 0; for (int i = 0; i < 8; i++) { if (s.Eq[i] == 0) continue; int p = w.Rules.Goods[(int)Good.SmallArms + i].Price; need += (long)s.Eq[i] * p; have += (long)Math.Min(d.Eq[i], s.Eq[i]) * p; } return need == 0 ? 1000 : (int)(have * 1000 / need); }
    public int StateOf(Division d) => Math.Min((int)Math.Min(1000, d.Men * 1000 / Math.Max(1, Stats(d).Men)), EquipmentRatio(d) * (500 + d.Condition / 2) / 1000);
    public Fix Effect(Division d) => CombatMath.Effectiveness(Fix.Permille(StateOf(d)), Fix.Ratio(d.Cohesion, MaxCohesion), Fix.Permille(d.Supply), Fix.Permille(d.Fatigue));
    /// <summary>One number that lets the player and the AI compare divisions: thousandths of a fresh standard infantry division.</summary>
    public int Strength(Division d) { var s = Stats(d); return (int)((s.Pressure + s.Resistance) * Effect(d).Raw * (800 + d.Exp * 4 / 10) / 1000 / 240000); }
    public int Readiness(Division d) => (StateOf(d) * 4 + d.Cohesion / 100 * 3 + d.Supply * 2 + d.Training) / 10;

    // ---------------------------------------------------------------- supply
    readonly Queue<(int s, int hop)> bfs = new(); int[] seen = []; int stamp;
    /// <summary>Region whose depots feed a sector, and the number of sectors the last kilometres lead through.</summary>
    public int SupplyRegion(int country, int sector, out int hops)
    {
        hops = 0; if (sector < 0) return -1; int r0 = Map.SectorRegion[sector]; if (w.Pass(country, S.Regions[r0].Admin) && w.Pass(country, S.Control[Map.Regions[r0].Center])) { hops = 0; return r0; }
        if (seen.Length == 0) seen = new int[Map.SectorCount]; stamp++; bfs.Clear(); bfs.Enqueue((sector, 0)); seen[sector] = stamp;
        int beach = -1; while (bfs.Count > 0)
        {
            var (s, h) = bfs.Dequeue(); if (beach < 0 && h <= 4 && Map.SectorZones[s].Length > 0) foreach (int z in Map.SectorZones[s]) if (w.Logistics.SeaOpen(z, country) && S.Seas[z].Storm < 700) { beach = s; hops = h + 5; } int r = Map.SectorRegion[s]; if (w.Pass(country, S.Regions[r].Admin)) { hops = h; return r; } if (h >= 9) continue;
            foreach (var l in Map.Links[s]) if (seen[l.To] != stamp && l.Strait < 0 && w.Pass(country, S.Control[l.To])) { seen[l.To] = stamp; bfs.Enqueue((l.To, h + 1)); }
        }
        // supplies over an open beach from the nearest own port, slower than any road
        if (beach >= 0) { int best = -1, bd = 2500; foreach (int r in w.RegionsOf[country]) if (Map.Regions[r].PortZone >= 0 && S.Regions[r].Eff(Bld.Port) >= 500) { int d = Map.Dist(beach, Map.Regions[r].PortSector); if (d < bd) { bd = d; best = r; } } if (best >= 0) return best; }
        hops = 0; return -1;
    }
    public void DailySupply(Country c)
    {
        var req = Requests[c.Id] = []; int n = 0; int use = 1000 + w.M(c.Id, Mod.SupplyUse); int days = w.Val("store_days");
        for (int i = 0; i < S.Divisions.Count; i++)
        {
            var d = S.Divisions[i]; if (d.Country != c.Id) continue; n++; var st = Stats(d); bool fought = w.Hour - d.LastFight < 24, moving = d.Path.Length > 0; int region = SupplyRegion(c.Id, d.Sector, out int hops); int wx = d.Sector >= 0 ? S.Regions[Map.SectorRegion[d.Sector]].Weather is World.Weather.Snow or World.Weather.Frost ? 1150 : 1000 : 1000;
            var boss = Commander(d); int thrift = 1000 - (boss?.Logistics ?? 0) * 12 - (Talents.Has(boss, "quarter") ? 100 : 0) - (Natures.Has(boss, "academy") ? 50 : 0) - (Talents.Has(Marshal(d), "m_supply") ? 80 : 0) - (Runs(ArmyOf(d), "supplies") ? 450 : 0) + OfficerSystem.Effect(d, OfficerSystem.Service); // a careful quartermaster saves supplies
            // use up the day's needs
            int cover = 0, weight = 0;
            for (int k = 0; k < 4; k++)
            {
                long need = k switch { 0 => st.Supply[0] * d.Men / Math.Max(1, st.Men) * wx / 1000, 1 => fought ? st.MunFight : st.Supply[1] / 4, 2 => st.Supply[2] * (moving ? 1000 : fought ? 700 : 80) / 1000 * (1000 + w.M(c.Id, Mod.Fuel)) / 1000, _ => st.Supply[3] * (moving || fought ? 1000 : 400) / 1000 } * use / 1000 * thrift / 1000; if (need <= 0) continue;
                long got = Math.Min(need, d.Store[k]); d.Store[k] -= got; w.UseUp(c.Id, StoreGoods[k], got); int wgt = k == 0 ? 4 : k == 1 ? 3 : k == 2 ? st.Mobile ? 4 : 1 : 1; cover += (int)(got * 1000 / need) * wgt; weight += wgt;
            }
            int today = weight == 0 ? 1000 : cover / weight; d.Supply = (d.Supply + today * 2) / 3; int cond = d.Store[3] > 0 || st.Supply[3] == 0 ? 6 : -8000 / st.Reliability; d.Condition = Math.Clamp(d.Condition + cond, 300, 1000);
            // refill from the depot
            if (region >= 0)
            {
                d.Isolated = 0; int haul = Math.Max(250, 1000 - 90 * hops) * w.Weather.Ground(region) / 1000; bool own = S.Regions[region].Admin == c.Id;
                for (int k = 0; k < 4; k++) { long perDay = k == 1 ? Math.Max(st.Supply[1] / 4, fought ? st.MunFight : st.MunFight / 3) : st.Supply[k]; long cap = perDay * days, want = cap - d.Store[k]; if (want <= 0) continue; long now = Math.Min(want, perDay * 3 * haul / 1000); long got = Take(region, StoreGoods[k], now, own ? 0 : w.Economy.Use.Length == 0 ? 0 : w.Economy.Use[region * G + (int)StoreGoods[k]] * 3); d.Store[k] += got; Ask(req, region, StoreGoods[k], perDay * 5 + want); }
                Reinforce(c, d, st, region, req); if (own && Clothes(c, region, d.Men * (fought ? 12 : 4) / 1000) < 300 && S.Regions[region].Temp < 0) d.Morale = Math.Max(300, d.Morale - 6);
            }
            else if (d.Sector >= 0 && d.Mode is not (DivMode.Embark or DivMode.Sail or DivMode.Training)) { d.Isolated++; if (d.Isolated == 3) w.Log("army", 2, new("log.isolated", d.Name, "#s" + d.Sector), c.Id, d.Sector, d.Id); if (d.Isolated > 25 && d.Supply < 120 && w.Hour - d.LastFight < 240) { Surrender(d, Around(d)); i--; n--; continue; } }
            // hunger and climate wear the troops down
            if (d.Supply < 500 && d.Sector >= 0) { int att = (500 - d.Supply) / 25 + w.Rules.Terrains[(int)Map.SectorTerrain[d.Sector]].Attrition / 2; int cold = S.Regions[Map.SectorRegion[d.Sector]].Temp < -10 ? Math.Max(0, 12 - w.M(c.Id, Mod.WinterFight) / 30) : 0; Casualties(c, d, d.Men * (att + cold) / 20000, null); d.Cohesion = Math.Max(5000, d.Cohesion - (500 - d.Supply) * 10); d.Morale = Math.Max(100, d.Morale - 5); } else d.Morale = Math.Min(900, d.Morale + 3);
            d.Fatigue = Math.Clamp(d.Fatigue + (fought ? 60 : moving ? 25 : -80), 0, 1000); if (!fought && !moving && d.Entrench < 1000) d.Entrench = Math.Min(1000, d.Entrench + (Talents.Has(boss, "ambusher") ? 90 : 60) + w.M(c.Id, Mod.Entrench) / 5);
            if (d.Mode == DivMode.Training) Train(c, d, st); else if (!fought && d.Training < 700) d.Training += 2;
        }
        w.DivCount[c.Id] = n; foreach (var a in S.Wings) if (a.Country == c.Id) { long cap = 60L * a.Planes; Ask(req, a.Base, Good.Fuel, Math.Max(300, cap * 6 / 10)); if (a.Planes < a.Max) Ask(req, a.Base, a.Type, (a.Max - a.Planes) * 1000L); }
        foreach (var f in S.Forces) if (f.Country == c.Id && f.Port >= 0 && f.Fuel < 1000) Ask(req, f.Port, Good.Fuel, w.Navy.FuelNeed(f) * 2);
    }
    public static readonly Good[] StoreGoods = [Good.Food, Good.Munitions, Good.Fuel, Good.SpareParts];
    static void Ask(SortedDictionary<int, long> q, int region, Good g, long v) { if (v <= 0 || region < 0) return; int k = region * G + (int)g; q.TryGetValue(k, out long o); q[k] = o + v; }
    long Take(int region, Good g, long want, long keep) { ref long s = ref w.Stock(region, g); long v = Math.Min(want, Math.Max(0, s - keep)); if (v <= 0) return 0; s -= v; return v; }
    void Reinforce(Country c, Division d, TemplateStats st, int region, SortedDictionary<int, long> req)
    {
        bool busy = w.Hour - d.LastFight < 12;
        for (int k = 0; k < 8; k++)
        {
            int miss = st.Eq[k] - d.Eq[k]; var g = (Good)((int)Good.SmallArms + k); if (miss > 0) { Ask(req, region, g, miss * 1000L); if (busy) continue; long got = Take(region, g, Math.Max(1, Math.Min(miss, st.Eq[k] / (d.Mode == DivMode.Training ? 8 : 12) + 1)) * 1000L, 0); d.Eq[k] += (int)(got / 1000); w.Stock(region, g) += got % 1000; }
            else if (miss < 0) { d.Eq[k] += miss; w.Stock(region, g) += -miss * 1000L; }
        }
        long men = st.Men - d.Men; if (men > 0 && !busy && d.Mode != DivMode.Training) { long add = Math.Min(Math.Min(men, st.Men / 40 + 1), c.Recruits); if (add > 0) { int skill = (int)((d.Exp * d.Men) / (d.Men + add)); d.Exp = skill; d.Men += add; c.Recruits -= add; c.Active += add; } } else if (men < 0) { d.Men += men; c.Active += men; c.Recruits -= men; }
    }
    /// <summary>Uniforms and kit wear out; the result is the share of the daily need that was covered.</summary>
    int Clothes(Country c, int region, long milli) { if (milli <= 0) return 1000; w.Economy.Request(region, Good.Uniforms, milli); return (int)(w.Consume(c.Id, region, Good.Uniforms, milli) * 1000 / milli); }
    void Train(Country c, Division d, TemplateStats st)
    {
        int eq = EquipmentRatio(d); if (d.Men < st.Men) { long add = Math.Min(st.Men - d.Men, Math.Min(c.Recruits, st.Men / 6 + 1)); d.Men += add; c.Recruits -= add; c.Active += add; }
        int reg = Map.SectorRegion[d.Sector]; int speed = 1000 + w.M(c.Id, Mod.Training) + 60 * S.Regions[reg].B[(int)Bld.Barracks] + 120 * S.Regions[reg].B[(int)Bld.TrainingCentre]; int cloth = Clothes(c, reg, d.Men * 6 / 100); if (cloth < 500) speed = speed * 7 / 10; if (d.Men * 2 >= st.Men && eq >= 250) d.Progress += speed; d.Training = Math.Min(800, d.Progress / Math.Max(1, st.TrainDays));
        d.Note = eq < 700 ? "train.equipment" : d.Men * 10 < st.Men * 9 ? "train.men" : ""; if (d.Progress >= st.TrainDays * 1000 && eq >= 700 && d.Men * 10 >= st.Men * 8) Deploy(d);
    }
    public void Deploy(Division d) { d.Mode = DivMode.Hold; d.Progress = 0; d.Note = ""; d.Cohesion = MaxCohesion * (300 + d.Training / 2) / 1000; d.Exp = Math.Max(d.Exp, d.Training / 6); w.Log("army", 1, new("log.trained", d.Name, "#s" + d.Sector), d.Country, d.Sector, d.Id); }
    public Division? Raise(Country c, int template, int region, string name)
    {
        var st = Stats(c.Id, template); if (S.Regions[region].Admin != c.Id) return null; if (SpecialOver(c, c.Templates.Find(t => t.Id == template))) return null; long men = Math.Min(c.Recruits, st.Men / 3); if (men < st.Men / 6) return null; c.Recruits -= men; c.Active += men;
        var d = new Division { Id = w.Id(), Country = c.Id, Name = name, Template = template, Sector = -1, Men = men, Mode = DivMode.Training, Cohesion = 30000, Training = 100, Exp = 50, Supply = 1000 }; S.Divisions.Add(d); w.DivById[d.Id] = d; w.MoveDivision(d, Map.Regions[region].Center); w.DivCount[c.Id]++; return d;
    }
    // ---------------------------------------------------------------- mountain troops, marines and paratroops
    public const int SpecialFloor = 24, SpecialShare = 50;
    public static int SpecialOf(Template t) => t.Line[(int)Bat.Mountain] + t.Line[(int)Bat.Marine] + t.Line[(int)Bat.Airborne];
    /// <summary>Special battalions in the army and the highest number allowed: a twentieth of the other battalions, at least twenty-four.</summary>
    public (int have, int max) Special(Country c)
    {
        int have = 0, other = 0; foreach (var d in S.Divisions) if (d.Country == c.Id && w.TemplateIndex[c.Id].TryGetValue(d.Template, out var t)) { int k = SpecialOf(t); have += k; other += t.Line.Sum() - k; } return (have, Math.Max(SpecialFloor, other * SpecialShare / 1000));
    }
    /// <summary>True when one more division of this pattern would break the limit.</summary>
    public bool SpecialOver(Country c, Template? t) { int k = t == null ? 0 : SpecialOf(t); if (k == 0) return false; var (have, max) = Special(c); return have + k > max; }
    /// <summary>Soldiers go home, equipment to the depot of the region.</summary>
    public void Disband(Division d) { var c = S.Countries[d.Country]; int region = SupplyRegion(d.Country, d.Sector, out _); if (region < 0) region = c.Capital; for (int k = 0; k < 8; k++) w.Stock(region, (Good)((int)Good.SmallArms + k)) += d.Eq[k] * 1000L; for (int k = 0; k < 4; k++) w.Stock(region, StoreGoods[k]) += d.Store[k]; c.Active -= d.Men; c.Recruits += d.Men; Remove(d); }
    public void Remove(Division d) { if (d.Sector >= 0) w.DivsAt[d.Sector].Remove(d); w.DivById.Remove(d.Id); S.Divisions.Remove(d); w.DivCount[d.Country]--; foreach (var b in S.Battles) { b.Att.Remove(d.Id); b.Def.Remove(d.Id); } }

    /// <summary>Splits losses into dead, wounded and missing; the missing become prisoners when an enemy is given.</summary>
    public void Casualties(Country c, Division d, long men, Country? enemy)
    {
        men = Math.Min(Math.Min(men, d.Men), c.Active); if (men <= 0) return; d.Men -= men; c.Active -= men; long wound = men * w.Val("casualty_wounded") / 1000, miss = enemy != null ? men * w.Val("casualty_missing") / 1000 : 0; c.Wounded += wound; c.Prisoners += miss; c.Dead += men - wound - miss;
    }

    public Country? Around(Division d) { if (d.Sector >= 0) foreach (var l in Map.Links[d.Sector]) { int o = S.Control[l.To]; if (w.AtWar(d.Country, o)) return S.Countries[o]; } return null; }
    public void Surrender(Division d, Country? to)
    {
        var c = S.Countries[d.Country]; long men = Math.Min(c.Active, d.Men); d.Men = 0; c.Active -= men; c.Prisoners += men; int region = d.Sector >= 0 ? Map.SectorRegion[d.Sector] : -1;
        for (int k = 0; k < 8; k++) { long v = d.Eq[k] * 1000L; long take = to != null && region >= 0 && S.Regions[region].Admin == to.Id ? d.Eq[k] * 3 / 10 * 1000L : 0; if (take > 0) { w.Stock(region, (Good)((int)Good.SmallArms + k)) += take; to!.Captured[(int)Good.SmallArms + k] += take; } w.Lose(c.Id, (Good)((int)Good.SmallArms + k), v - take); d.Eq[k] = 0; }
        for (int k = 0; k < 4; k++) { w.Lose(c.Id, StoreGoods[k], d.Store[k]); d.Store[k] = 0; }
        w.Log("army", 3, new("log.surrendered", d.Name, "#s" + d.Sector, men), c.Id, d.Sector, -1, to?.Id ?? -1); w.War.AddLoss(c.Id, to?.Id ?? -1, men); w.Shift(c, Ind.Weariness, 6, new("cause.surrender")); Remove(d);
    }

    // ---------------------------------------------------------------- movement
    int[] cost = [], prev = [], mark = []; int pathStamp; readonly PriorityQueue<int, long> open = new();
    /// <summary>Quickest march route. offensive: also through land held by enemies. Returns the sectors after the start.</summary>
    public int[] FindPath(int country, int from, int to, bool offensive, int maxCost = int.MaxValue)
    {
        if (from == to || from < 0 || to < 0) return []; if (cost.Length == 0) { cost = new int[Map.SectorCount]; prev = new int[Map.SectorCount]; mark = new int[Map.SectorCount]; }
        pathStamp++; open.Clear(); cost[from] = 0; mark[from] = pathStamp; prev[from] = -1; open.Enqueue(from, from);
        while (open.TryDequeue(out int s, out long pr))
        {
            if (s == to) break; int cs = (int)(pr >> 14); if (cs > cost[s]) continue; if (cs > maxCost) return [];
            foreach (var l in Map.Links[s])
            {
                int o = S.Control[l.To]; bool ok = w.Pass(country, o), foe = !ok && w.AtWar(country, o); if (!ok && !(foe && offensive)) continue; if (l.Strait >= 0 && !w.Logistics.SeaOpen(l.Strait, country)) continue;
                int k = l.Km * 1000 / Math.Max(200, w.Rules.Terrains[(int)Map.SectorTerrain[l.To]].Speed) + (l.River ? 8 : 0) + (l.Strait >= 0 ? 60 : 0); if (foe) k = k * 3 / 2; int nc = cs + k; if (mark[l.To] == pathStamp && cost[l.To] <= nc) continue; mark[l.To] = pathStamp; cost[l.To] = nc; prev[l.To] = s; open.Enqueue(l.To, ((long)nc << 14) + l.To);
            }
        }
        if (mark[to] != pathStamp) return []; var path = new List<int>(); for (int s = to; s != from; s = prev[s]) { path.Add(s); if (path.Count > 3000) return []; } path.Reverse(); return [.. path];
    }
    /// <summary>March costs from a sector outward over passable land; used by the staff AI. Unreached = int.MaxValue.</summary>
    public int[] Reach(int country, int from, int[] buffer) { Array.Fill(buffer, int.MaxValue); open.Clear(); buffer[from] = 0; open.Enqueue(from, from); while (open.TryDequeue(out int s, out long pr)) { int cs = (int)(pr >> 14); if (cs > buffer[s]) continue; foreach (var l in Map.Links[s]) { if (!w.Pass(country, S.Control[l.To]) || l.Strait >= 0 && !w.Logistics.SeaOpen(l.Strait, country)) continue; int nc = cs + l.Km * 1000 / Math.Max(200, w.Rules.Terrains[(int)Map.SectorTerrain[l.To]].Speed); if (nc < buffer[l.To]) { buffer[l.To] = nc; open.Enqueue(l.To, ((long)nc << 14) + l.To); } } } return buffer; }

    /// <summary>Metres per hour of an ordinary march on a link.</summary>
    public int SpeedOn(Division d, int to, bool river) { var st = Stats(d); var c = d.Country; int r = Map.SectorRegion[to]; int road = 700 + Math.Min(8, S.Regions[r].Eff(Bld.Road) / 1000) * 50; long v = st.Speed * 1000L / 3 * w.Rules.Terrains[(int)Map.SectorTerrain[to]].Speed / 1000 * road / 1000 * w.Weather.Ground(r) / 1000 * (1000 + w.M(c, Mod.Speed)) / 1000 * (1000 - d.Fatigue / 3) / 1000; if (st.Alpine && Map.SectorTerrain[to] is Terrain.Mountains or Terrain.Hills) v = v * 5 / 4; if (st.Supply[2] > 0 && st.Mobile) v = v * (400 + 600 * Math.Min(1000, d.Store[2] * 1000 / Math.Max(1, st.Supply[2])) / 1000) / 1000; if (d.Supply < 500) v = v * (500 + d.Supply) / 1000; if (river) v = v * (8 + Math.Min(2, st.Engineers)) / 10; return (int)Math.Max(80, v); }
    public int HoursTo(Division d, int[] path) { long h = Math.Max(0, -d.Progress) / 1500; int at = d.Sector; foreach (int s in path) { var l = LinkTo(at, s); h += (l.Km * 1000L + SpeedOn(d, s, l.River) - 1) / SpeedOn(d, s, l.River); at = s; } return (int)h; }
    public Link LinkTo(int a, int b) { if (a >= 0) foreach (var l in Map.Links[a]) if (l.To == b) return l; return new(b, 40, false, -1); }
    /// <summary>Free transport capacity on the way decides whether troops can travel by rail.</summary>
    public string Order(Division d, int target, bool rail, bool offensive)
    {
        if (d.Mode is DivMode.Embark or DivMode.Sail) return "order.at_sea"; if (d.Mode == DivMode.Training) return "order.training"; if (target == d.Sector) { Stop(d); return ""; }
        var p = FindPath(d.Country, d.Sector, target, offensive); if (p.Length == 0) return "order.no_path"; if (d.Mode == DivMode.Attack) LeaveBattle(d); d.Path = p; d.Progress = Math.Min(0, d.Progress); d.Target = -1; d.Assist = false; d.Mode = DivMode.March; if (!(offensive && p.Length == 1 && Runs(ArmyOf(d), "probe"))) d.Entrench = 0; d.Note = "";
        if (rail)
        {
            var regs = new List<int> { Map.SectorRegion[d.Sector] }; foreach (int s in p) { int r = Map.SectorRegion[s]; if (r != regs[^1]) regs.Add(r); } if (regs.Any(r => !w.Pass(d.Country, S.Regions[r].Admin) || S.Regions[r].Eff(Bld.Railway) < 500)) return "order.no_rail"; int weight = Stats(d).Weight * 1000; int h = 6;
            for (int i = 0; i + 1 < regs.Count; i++) { int e = w.Logistics.EdgeBetween(regs[i], regs[i + 1]); if (e < 0) return "order.no_rail"; h += Map.Edges[e].Km / 22; if (w.Logistics.Capacity(Map.Edges[e]) - w.Logistics.LoadOn(e, w.Day + h / 24) < weight) return "order.rail_full"; }
            h = 6; for (int i = 0; i + 1 < regs.Count; i++) { int e = w.Logistics.EdgeBetween(regs[i], regs[i + 1]); h += Map.Edges[e].Km / 22; S.Load[(w.Day + Math.Min(WorldSim.LoadDays - 2, h / 24)) % WorldSim.LoadDays][e] += weight; } d.Mode = DivMode.Rail; d.BusyUntil = w.Hour + 6;
        }
        return "";
    }
    public void Stop(Division d) { if (d.Mode == DivMode.Attack) LeaveBattle(d); if (d.Mode is DivMode.Embark or DivMode.Sail or DivMode.Training) return; d.Path = []; d.Mode = DivMode.Hold; d.Target = -1; d.Progress = 0; d.Assist = false; }
    void LeaveBattle(Division d) { if (w.BattleAt.TryGetValue(d.Target, out var b)) b.Att.Remove(d.Id); d.Mode = DivMode.Hold; d.Target = -1; }

    public void Step()
    {
        for (int i = 0; i < S.Divisions.Count; i++)
        {
            var d = S.Divisions[i]; if (d.Mode is DivMode.Hold or DivMode.Attack) { if (d.Progress < 0) d.Progress = Math.Min(0, d.Progress + 1500); if (w.Hour - d.LastFight >= CombatMath.HoursBeforeRecovery && d.Cohesion < MaxCohesion && d.Supply > 300) Recover(d); continue; }
            if (d.Mode is DivMode.March or DivMode.Rail or DivMode.Retreat) March(d);
        }
        if (S.Battles.Count > 0) Battles();
    }
    void Recover(Division d) { int cap = d.Drill ? 20000 : d.Supply < 600 ? 60000 : MaxCohesion; if (d.Cohesion >= cap) return; int v = 2000 * d.Supply / 1000 * (1000 + w.M(d.Country, Mod.Recovery)) / 1000 * (600 + d.Training / 2) / 1000 * (w.Hour - d.LastFight < 240 ? w.Val("recovery_pace") : 1000) / 1000 * ((Talents.Has(Marshal(d), "m_reserve") ? 1100 : 1000) + (Natures.Has(Commander(d), "whampoa") ? 60 : 0) + OfficerSystem.Effect(d, OfficerSystem.Courage)) / 1000; d.Cohesion = Math.Min(cap, d.Cohesion + Math.Max(60, v)); }
    void March(Division d)
    {
        if (d.Path.Length == 0) { d.Mode = DivMode.Hold; return; } if (d.BusyUntil > w.Hour) return; if (d.Progress < 0) { d.Progress = Math.Min(0, d.Progress + 1500); if (d.Mode != DivMode.Retreat) return; d.Progress = 0; } int next = d.Path[0]; int o = S.Control[next]; bool pass = w.Pass(d.Country, o), foe = w.AtWar(d.Country, o);
        bool hostile = false; var there = w.DivsAt[next]; for (int k = 0; k < there.Count; k++) if (w.AtWar(d.Country, there[k].Country) && there[k].Mode is not (DivMode.Retreat or DivMode.Embark)) { hostile = true; break; }
        if (!pass && !foe) { d.Path = []; d.Mode = DivMode.Hold; d.Note = "order.border"; return; }
        if (hostile) { if (d.Mode == DivMode.Retreat || d.Mode == DivMode.Rail) { Stop(d); return; } if (d.Cohesion < 35000) { Stop(d); d.Note = "order.exhausted"; return; } Engage(d, next); return; }
        var l = LinkTo(d.Sector, next); if (l.Strait >= 0 && !w.Logistics.SeaOpen(l.Strait, d.Country)) { Stop(d); d.Note = "order.strait"; return; }
        int v = d.Mode == DivMode.Rail && !foe ? 22000 : SpeedOn(d, next, l.River); bool fast = Stats(d).Mobile; if (foe) v = v * w.Val(fast ? "advance_speed_mobile" : "advance_speed") / 1000; if (d.Mode == DivMode.Retreat) v = v * 5 / 4; d.Need = l.Km * 1000; d.Progress += v; if (d.Progress < d.Need) return;
        d.Progress -= d.Need; if (d.Progress > v) d.Progress = v; w.MoveDivision(d, next); d.Entrench = 0; d.Path = d.Path[1..]; if (foe) { if (w.Officers.Prize(next) is { Length: > 0 } prize) w.Officers.Note(d, prize, next); Capture(next, d.Country); d.Progress = -1500 * w.Val(fast ? "consolidate_hours_mobile" : "consolidate_hours"); } if (d.Path.Length == 0) { d.Mode = DivMode.Hold; d.Progress = Math.Min(0, d.Progress); }
    }
    public void Engage(Division d, int sector)
    {
        d.Mode = DivMode.Attack; d.Target = sector; if (!Runs(ArmyOf(d), "probe")) d.Entrench = 0; if (!w.BattleAt.TryGetValue(sector, out var b)) { b = new Battle { Id = w.Id(), Sector = sector, Start = w.Hour, Attacker = d.Country, Defender = S.Control[sector], Weather = S.Regions[Map.SectorRegion[sector]].Weather, Operation = d.Operation }; foreach (var x in w.DivsAt[sector]) if (w.AtWar(d.Country, x.Country)) { b.Defender = x.Country; break; } S.Battles.Add(b); w.BattleAt[sector] = b; w.Log("battle", 2, new("log.battle_start", "#s" + sector, "$" + S.Countries[b.Attacker].Tag, "$" + S.Countries[b.Defender].Tag), b.Defender, sector, b.Id, b.Attacker); }
        if (!b.Att.Contains(d.Id)) { b.Att.Add(d.Id); b.Att.Sort(); if (b.Hours > 0) d.BusyUntil = w.Hour + CombatMath.ReliefHours; }
    }
    /// <summary>Joins a battle from a neighbouring sector without advancing into it afterwards.</summary>
    public string Support(Division d, int sector)
    {
        if (d.Mode is DivMode.Embark or DivMode.Sail) return "order.at_sea"; if (d.Mode == DivMode.Training) return "order.training"; if (d.Sector < 0 || !Map.Links[d.Sector].Any(l => l.To == sector && l.Strait < 0)) return "order.not_next"; if (!w.AtWar(d.Country, S.Control[sector])) return "order.no_enemy"; if (!w.DivsAt[sector].Any(x => w.AtWar(d.Country, x.Country) && x.Mode is not (DivMode.Retreat or DivMode.Embark))) return "order.no_battle"; if (d.Cohesion < 35000) return "order.exhausted";
        if (d.Mode == DivMode.Attack) LeaveBattle(d); d.Path = []; d.Progress = 0; Engage(d, sector); d.Assist = true; return "";
    }
    /// <summary>Adds a further goal behind the way the division already marches.</summary>
    public string Append(Division d, int target, bool offensive) { if (d.Path.Length == 0 || d.Mode is not (DivMode.March or DivMode.Attack)) return Order(d, target, false, offensive); var p = FindPath(d.Country, d.Path[^1], target, offensive); if (p.Length == 0) return "order.no_path"; d.Path = [.. d.Path, .. p]; return ""; }
    /// <summary>Fills the strongest divisions of one pattern in one place from the weakest ones; emptied divisions disappear.</summary>
    public int Consolidate(List<Division> all)
    {
        int gone = 0; foreach (var g in all.Where(d => d.Sector >= 0 && d.Mode == DivMode.Hold).GroupBy(d => (d.Sector, d.Template)).OrderBy(g => g.Key.Sector).ThenBy(g => g.Key.Template))
        {
            var l = g.OrderByDescending(StateOf).ThenBy(d => d.Id).ToList(); var st = Stats(l[0]); while (l.Count > 1 && l.Sum(d => d.Men) <= (l.Count - 1) * (long)st.Men * 21 / 20)
            {
                var x = l[^1]; l.RemoveAt(l.Count - 1); foreach (var d in l) { long men = Math.Min(x.Men, Math.Max(0, st.Men - d.Men)); if (men > 0) { d.Exp = (int)((d.Exp * d.Men + x.Exp * men) / (d.Men + men)); d.Men += men; x.Men -= men; } for (int k = 0; k < 8; k++) { int n = Math.Min(x.Eq[k], Math.Max(0, st.Eq[k] - d.Eq[k])); d.Eq[k] += n; x.Eq[k] -= n; } } Disband(x); gone++;
            }
        }
        return gone;
    }
    /// <summary>Military control follows the troops; land of a living ally returns to him.</summary>
    public void Capture(int sector, int country)
    {
        int own = S.Owner[sector]; var oc = own >= 0 ? S.Countries[own] : null; short to = (short)country; if (oc != null && own != country && !w.AtWar(country, own) && (oc.Alive || oc.Exile) && w.War.SameSide(country, own)) to = (short)own; else if (S.Countries[country].Overlord >= 0 && S.Countries[country].Status == "puppet") to = (short)country;
        SetControl(sector, to);
    }
    public void SetControl(int sector, short to) { if (S.Control[sector] == to) return; S.Control[sector] = to; w.ControlChanged = true; w.MapVersion++; }

    // ---------------------------------------------------------------- battles
    sealed class SideCalc { public List<Division> Active = []; public Fix Pressure, Resistance; public int Armour, Pierce; public Fix Loss; }
    readonly List<(Division d, long eff)> pick = [];
    void Battles()
    {
        // both sides of every battle are computed from the same state and applied together
        CountArmies(); var calc = new List<(Battle b, SideCalc a, SideCalc d)>();
        for (int i = 0; i < S.Battles.Count; i++) { var b = S.Battles[i]; Collect(b); if (b.Att.Count == 0 || b.Def.Count == 0) { Finish(b); S.Battles.RemoveAt(i--); continue; } if (b.AttTactic == "" || ++b.TacticAt >= Tactics.Hours) Tactics.Choose(b, Traits(b, true), Traits(b, false), S.Rng.Combat); calc.Add((b, Side(b, true), Side(b, false))); }
        // sectors of the campaign are some hundred kilometres wide, so a battle lasts days: the hourly loss of the training rules is scaled down
        int pace = w.Val("battle_pace"); foreach (var (b, a, d) in calc) { a.Pressure = new Fix(a.Pressure.Raw * Tactics.Damage(b, true) / 1000); d.Pressure = new Fix(d.Pressure.Raw * Tactics.Damage(b, false) / 1000); a.Loss = new Fix(CombatMath.CohesionLoss(d.Pressure, a.Resistance).Raw * pace / 1000); d.Loss = new Fix(CombatMath.CohesionLoss(a.Pressure, d.Resistance).Raw * pace / 1000); }
        foreach (var (b, a, d) in calc) { Apply(b, a, d, true); Apply(b, d, a, false); b.Hours++; if (b.Hours % 6 == 0) b.Curve.Add(Avg(a.Active) * 1000 + Avg(d.Active)); }
        foreach (var (b, a, d) in calc) Decide(b);
    }
    /// <summary>What the troops of one side allow: the best commander, scouting and the shares of fast, armoured, artillery and special battalions.</summary>
    public SideTraits Traits(Battle b, bool att)
    {
        var s = new SideTraits { Preferred = S.Countries[att ? b.Attacker : b.Defender].Tactic, General = "", Ground = Map.SectorTerrain[b.Sector] }; int n = 0, fast = 0, arm = 0, special = 0; long guns = 0, all = 0; Commander? lead = null;
        foreach (int id in att ? b.Att : b.Def) { if (!w.DivById.TryGetValue(id, out var d)) continue; var st = Stats(d); n++; s.Recon = Math.Max(s.Recon, st.Recon * (1000 + OfficerSystem.Effect(d, OfficerSystem.Scouting)) / 1000); if (st.Mobile) fast++; if (st.Armour > 0 && st.ArmourPressure > 0) arm++; if (st.Special) special++; guns += st.ArtPressure; all += st.Pressure; if (Commander(d) is { } m && (lead == null || PlanSystem.LevelOf(m) > PlanSystem.LevelOf(lead))) lead = m; if (att && LinkTo(d.Sector, b.Sector).River) s.River = true; }
        if (lead != null) { s.Level = PlanSystem.LevelOf(lead); s.General = lead.Tactic; if (Talents.Has(lead, "trickster")) s.Recon += 10; } n = Math.Max(1, n); s.Speed = fast * 1000 / n; s.Armour = arm * 1000 / n; s.Special = special * 1000 / n; s.Guns = (int)(guns * 1000 / Math.Max(1, all)); return s;
    }
    static int Avg(List<Division> l) => l.Count == 0 ? 0 : (int)(l.Sum(x => (long)x.Cohesion) / l.Count / 1000);
    void Collect(Battle b)
    {
        b.Att.RemoveAll(id => !w.DivById.TryGetValue(id, out var d) || d.Mode != DivMode.Attack || d.Target != b.Sector); b.Def.Clear(); if (b.Att.Count == 0) return; int side = w.DivById[b.Att[0]].Country;
        foreach (var x in w.DivsAt[b.Sector]) if (w.AtWar(side, x.Country) && x.Mode is not (DivMode.Retreat or DivMode.Embark or DivMode.Sail)) b.Def.Add(x.Id);
        long am = 0, dm = 0; foreach (int id in b.Att) am += w.DivById[id].Men; foreach (int id in b.Def) dm += w.DivById[id].Men; b.AttMen = Math.Max(b.AttMen, am); b.DefMen = Math.Max(b.DefMen, dm); if (b.Att.Count > b.AttPeak) { b.AttPeak = b.Att.Count; b.AttNames = b.Att.Select(i => w.DivById[i].Name).Take(12).ToArray(); } if (b.Def.Count > b.DefPeak) { b.DefPeak = b.Def.Count; b.DefNames = b.Def.Select(i => w.DivById[i].Name).Take(12).ToArray(); }
    }
    static void Factor(Battle b, string k, long v) { b.Factors.TryGetValue(k, out long o); b.Factors[k] = o + v; }
    /// <summary>Who fights and who waits: the order and the room of <see cref="Side"/>, for the battle window. Width is counted in the units of division templates.</summary>
    public (List<Division> Fighting, List<Division> Reserve, int Used, int Room) Lines(Battle b, bool att)
    {
        var fight = new List<Division>(); var wait = new List<Division>(); var dirs = b.Att.Select(i => w.DivById.GetValueOrDefault(i)).Where(d => d != null).Select(d => d!.Sector).Distinct().Count(); int room = CombatMath.Width(w.Rules.Terrains[(int)Map.SectorTerrain[b.Sector]].Width, Math.Max(0, dirs - 1)) * RoomScale / 3 * Tactics.Room(b) / 1000, used = 0;
        foreach (var d in (att ? b.Att : b.Def).Select(i => w.DivById.GetValueOrDefault(i)).Where(d => d != null).Select(d => d!).OrderByDescending(d => d.Cohesion).ThenBy(d => d.Id)) { if (used >= room || d.BusyUntil > w.Hour && b.Hours > 0) { wait.Add(d); continue; } fight.Add(d); used += Math.Max(4, Stats(d).Width); } return (fight, wait, used, room);
    }
    /// <summary>Thirds of the width of battalions for one point of combat width: five usual infantry divisions of 21 fill a front of 100.</summary>
    const int RoomScale = 70;
    /// <summary>Most army experience a state keeps, in tenths.</summary>
    public const int ExpCap = 5000;
    /// <summary>Army experience for a template: 5 for every changed battalion and 10 for every support company against the nearest own template. A copy or a new name is free.</summary>
    public static int TemplatePrice(Country c, int[] line, int[] support)
    {
        static int Diff(int[] a, int[] b) { int more = 0, less = 0; for (int i = 0; i < a.Length; i++) { int d = b[i] - a[i]; if (d > 0) more += d; else less -= d; } return Math.Max(more, less); }
        int best = 5 * line.Sum() + 10 * support.Sum(); foreach (var t in c.Templates) best = Math.Min(best, 5 * Diff(t.Line, line) + 10 * Diff(t.Support, support)); return best;
    }
    /// <summary>Weight of anti-aircraft fire against aircraft over a battle; loss of attack under an enemy sky, permille.</summary>
    public const int FlakGuard = 25, SkyLoss = 120;
    SideCalc Side(Battle b, bool att)
    {
        var ids = att ? b.Att : b.Def; var ter = Map.SectorTerrain[b.Sector]; int region = Map.SectorRegion[b.Sector]; var rs = S.Regions[region]; var td = w.Rules.Terrains[(int)ter]; var dirs = new HashSet<int>(); foreach (int id in b.Att) dirs.Add(w.DivById[id].Sector); int width = CombatMath.Width(td.Width, dirs.Count - 1);
        pick.Clear(); foreach (int id in ids) { var d = w.DivById[id]; pick.Add((d, d.Cohesion)); } pick.Sort((x, y) => y.eff != x.eff ? y.eff.CompareTo(x.eff) : x.d.Id.CompareTo(y.d.Id)); var r = new SideCalc(); long pr = 0, rr = 0, ar = 0, pc = 0; bool day = GameClock.IsDay(w.Now, (int)Map.SLat[b.Sector], (int)(Map.SX[b.Sector] + Map.LonCut));
        int fort = 0; if (!att) { fort = rs.Eff(Bld.Fort) * 60 / 1000 * (1000 + w.M(b.Defender, Mod.FortBonus)) / 1000; fort = Math.Min(900, fort); if (w.DivById[b.Att[0]].Expedition >= 0) fort += rs.Eff(Bld.CoastalFort) * 70 / 1000; }
        int mine = att ? b.Attacker : b.Defender, flak = 0, foes = 0; foreach (int id in att ? b.Def : b.Att) if (w.DivById.TryGetValue(id, out var x)) { flak += Stats(x).Flak; foes++; } int shield = 0; foreach (int id in ids) shield += Stats(w.DivById[id]).Flak;
        // anti-aircraft guns of the enemy weaken the aircraft above him, own guns weaken an enemy who rules the sky
        int air = w.Air.Support(region, mine) * 1000 / (1000 + flak * FlakGuard / Math.Max(1, foes)), sky = rs.AirSide >= 0 && w.AtWar(mine, rs.AirSide) ? Math.Min(1000, rs.AirCover) * SkyLoss / 1000 * 1000 / (1000 + shield * FlakGuard / Math.Max(1, ids.Count)) : 0;
        int reach = -1, who = -1; int Far(int c) { if (who != c) { who = c; reach = Stretch(c, region); } return reach; }
        int room = width * RoomScale / 3 * Tactics.Room(b) / 1000, used = 0; for (int i = 0; i < pick.Count && used < room; i++)
        {
            var d = pick[i].d; if (d.BusyUntil > w.Hour && b.Hours > 0) continue; r.Active.Add(d); var st = Stats(d); used += Math.Max(4, st.Width); int c = d.Country; var cmd = Commander(d); long e = Effect(d).Raw;
            int quality = Quality(c, st); int exp = 800 + d.Exp * 5 / 10; long p = (long)st.Pressure * (1000 + st.Terrain[(int)ter]) / 1000 * 1000 + (long)st.ArtPressure * w.M(c, Mod.ArtilleryPower) + (long)st.ArmourPressure * w.M(c, Mod.ArmourPower); long q = (long)(att ? st.Break : st.Resistance) * 1000;
            p = p * e / Fix.Scale * exp / 1000 * quality / 1000 * (1000 + w.M(c, Mod.LandPressure)) / 1000; q = q * e / Fix.Scale * exp / 1000 * (500 + quality / 2) / 1000 * (1000 + w.M(c, Mod.LandResistance)) / 1000;
            int plan = Math.Min(350, d.Plan) + Lead(d, cmd, att, ter, st, rs.Eff(Bld.Fort) >= 500, att && LinkTo(d.Sector, b.Sector).River, S.Owner[b.Sector] == d.Country); if (d.Deeds != null) { if (att) p = p * (1000 + OfficerSystem.Effect(d, OfficerSystem.Assault)) / 1000; else q = q * (1000 + OfficerSystem.Effect(d, OfficerSystem.Defence)) / 1000; } p = p * (1000 + plan) / 1000; q = q * (1000 + plan / 2) / 1000;
            if (att) { if (S.Owner[b.Sector] != c) { int far = Far(c); p = p * (1000 - far) / 1000; if (far > 60) Factor(b, "stretch", 2); } var l = LinkTo(d.Sector, b.Sector); int night = day ? 1000 : 850; int wx = rs.Weather switch { World.Weather.Clear or World.Weather.Overcast => 1000, World.Weather.Snow or World.Weather.Frost => 850 + Math.Min(120, w.M(c, Mod.WinterFight) / 3), World.Weather.Mud => 820, World.Weather.HeavyRain or World.Weather.Thunder => 860, World.Weather.Flood => 700, _ => 930 }; p = p * night / 1000 * wx / 1000; if (l.River) { p = p * Math.Min(1000, 720 + st.Engineers * 90 + st.Swim / 5 + (Runs(ArmyOf(d), "bridges") ? 180 : 0)) / 1000; Factor(b, "river", 1); } if (l.Strait >= 0 || d.Expedition >= 0) { p = p * Math.Min(1000, 450 + w.M(c, Mod.Landing) + (st.Landing ? 250 : 0)) / 1000; Factor(b, "landing", 2); } if (wx < 900) Factor(b, "weather", 1); if (!day) Factor(b, "night", 1); }
            else q = q * (1000 + d.Entrench * w.Val("entrench_bonus") / 1000) / 1000; if (!att && S.Owner[b.Sector] == c) q = q * w.Val("homeland_bonus") / 1000;
            p = p * (1000 + air) / 1000 * (1000 - sky) / 1000; q = q * (1000 - sky / 2) / 1000; if (d.Supply < 600) Factor(b, att ? "att_supply" : "def_supply", 2); if (d.Isolated > 2) Factor(b, "isolated", 2); if (exp > 1000) Factor(b, att ? "att_exp" : "def_exp", 1); pr += p; rr += q; ar += (long)st.Armour * st.Resistance; pc += (long)st.Pierce * st.Pressure;
        }
        if (used > room) { pr = pr * room / used; rr = rr * room / used; } // more troops than the ground can hold
        if (!att) { long cover = td.Cover + fort; rr = rr * cover / 1000; if (td.Cover > 1000) Factor(b, "terrain", 1); if (fort > 60) Factor(b, "fort", 2); } if (air > 60) Factor(b, att ? "att_air" : "def_air", 2); if (sky > 40) Factor(b, att ? "att_sky" : "def_sky", 1);
        r.Pressure = new Fix(pr * 1000); r.Resistance = new Fix(rr * 1000); r.Armour = r.Active.Count == 0 ? 0 : (int)(ar / Math.Max(1, r.Active.Sum(d => (long)Stats(d).Resistance))); r.Pierce = r.Active.Count == 0 ? 0 : (int)(pc / Math.Max(1, r.Active.Sum(d => (long)Stats(d).Pressure))); return r;
    }
    /// <summary>Weakening of an attack far from the bases, permille. A base is an own or allied region of its owner, or a region held for months; a captured port serves sooner.</summary>
    public int Stretch(int c, int region)
    {
        long old = w.Hour - 24L * w.Val("base_days"), port = w.Hour - 24L * w.Val("base_port_days"); int free = w.Val("stretch_free"), best = int.MaxValue;
        for (int r = 0; r < w.R; r++) { var x = S.Regions[r]; if (!w.Pass(c, x.Admin) || x.Owner != x.Admin && x.AdminSince > (Map.Regions[r].PortZone >= 0 && x.Eff(Bld.Port) >= 500 ? port : old)) continue; int d = Map.DistRegions(r, region); if (d < best) { best = d; if (best <= free) return 0; } }
        return best == int.MaxValue ? 0 : Math.Min(w.Val("stretch_max"), (best - free) * w.Val("stretch_per_100") / 100);
    }
    int Quality(int c, TemplateStats st) { var q = S.Countries[c].Quality; long a = 0, n = 0; for (int i = 0; i < 8; i++) if (st.Eq[i] > 0) { int p = st.Eq[i] * w.Rules.Goods[(int)Good.SmallArms + i].Price; a += (long)q[(int)Good.SmallArms + i] * p; n += p; } return n == 0 ? 1000 : (int)(a / n); }
    public Commander? Commander(Division d) { if (d.Army < 0) return null; var c = S.Countries[d.Country]; Army? a = null; foreach (var x in c.Armies) if (x.Id == d.Army) { a = x; break; } if (a == null || a.Commander < 0) return null; foreach (var x in c.Commanders) if (x.Id == a.Commander) return x; return null; }
    /// <summary>Whether a special order of the army is in force.</summary>
    public bool Runs(Army? a, string ability) => a != null && a.Ability == ability && a.AbilityUntil > w.Hour;
    /// <summary>Field marshal over the army of the division.</summary>
    public Commander? Marshal(Division d) { if (ArmyOf(d) is not { Parent: >= 0 } a || Find(d.Country, a.Parent) is not { Commander: >= 0 } g) return null; foreach (var m in S.Countries[d.Country].Commanders) if (m.Id == g.Commander) return m; return null; }
    public Army? ArmyOf(Division d) => Find(d.Country, d.Army);
    Army? Find(int c, int id) { if (id >= 0) foreach (var x in S.Countries[c].Armies) if (x.Id == id) return x; return null; }
    readonly Dictionary<int, int> sizes = [];
    void CountArmies() { sizes.Clear(); foreach (var d in S.Divisions) if (d.Army >= 0) sizes[d.Army] = sizes.GetValueOrDefault(d.Army) + 1; }
    public const int ArmyLimit = 24, AreaLimit = 72, GroupLimit = 5;
    public static int LimitOf(Army a) => a.Plans.Count > 0 && a.Plans.All(p => p.Kind == PlanKind.Area) ? AreaLimit : ArmyLimit;
    /// <summary>Bonus of the general and, by half, of the field marshal above him. A general with too many divisions leads each of them worse.</summary>
    int Lead(Division d, Commander? cmd, bool att, Terrain ter, TemplateStats st, bool fort, bool river, bool home)
    {
        int Own(Commander m, bool att, Terrain ter) { bool knows = m.Specialty == ter || m.Skilled.Contains((int)ter); return (att ? m.Mobile * 12 + m.Planning * 8 : m.Defence * 18) + (knows ? 60 : 0) + Talents.Battle(m, st, att, fort, river, knows) + Natures.Battle(m, st, att, ter, home); }
        var a = ArmyOf(d); if (a == null) return 0; int v = cmd == null ? 0 : Own(cmd, att, ter); int n = sizes.GetValueOrDefault(a.Id), max = LimitOf(a); if (n > max) v = v * max / n; if (a.Parent >= 0 && Find(d.Country, a.Parent) is { Group: true, Commander: >= 0 } g) foreach (var m in S.Countries[d.Country].Commanders) if (m.Id == g.Commander) { v += Own(m, att, ter) / 2; break; }
        if (a.AbilityUntil > w.Hour) v += a.Ability switch { "force" when att => 200, "stand" when !att => 200, "probe" when att => -250, "siege" when att && fort => 300, _ => 0 }; return v;
    }
    void Apply(Battle b, SideCalc me, SideCalc foe, bool att)
    {
        int breaks = foe.Pierce >= me.Armour || me.Armour < 10 ? 1000 : Math.Max(550, 1000 - (me.Armour - foe.Pierce) * 8); if (breaks < 950) Factor(b, att ? "att_armour" : "def_armour", 2); var enemy = S.Countries[att ? b.Defender : b.Attacker];
        foreach (var d in me.Active)
        {
            var c = S.Countries[d.Country]; long raw = me.Loss.Raw * breaks / 1000 * Math.Max(500, 1000 - w.M(d.Country, Mod.Cohesion)) / 1000; var army = ArmyOf(d); bool grit = Runs(army, att ? "force" : "stand"); if (!grit) d.Cohesion = Math.Max(0, d.Cohesion - (int)(raw / 1000)); d.LastFight = w.Hour; d.Plan = Math.Max(0, d.Plan - 5);
            long loss = (long)((Int128)d.Men * raw * 20 / 10000 + d.RestMen); if (grit) { loss *= 2; if (w.Hour % 24 == 0 && d == me.Active[0]) w.Shift(c, Ind.WarSupport, -1, new("cause.last_man")); } long men = loss / Fix.Scale; d.RestMen = loss % Fix.Scale; Casualties(c, d, men, att ? null : enemy); if (att) b.AttLoss += men; else b.DefLoss += men; w.War.AddLoss(d.Country, enemy.Id, men);
            int total = 0; for (int k = 0; k < 5; k++) total += d.Eq[k]; /* unreliable tanks are lost sooner */ total += (d.Eq[5] + d.Eq[6] + d.Eq[7]) * 1000 / Stats(d).Reliability; d.RestEq += total * raw * 15 / 10000 / 1000; while (d.RestEq >= 1000) { d.RestEq -= 1000; int best = 0; for (int k = 1; k < 8; k++) if (d.Eq[k] > d.Eq[best]) best = k; int hit = (int)((b.Hours * 7 + d.Id) % 8); if (d.Eq[hit] > 0) best = hit; if (d.Eq[best] <= 0) break; d.Eq[best]--; w.Lose(d.Country, (Good)((int)Good.SmallArms + best), 1000); if (att) b.AttEq++; else b.DefEq++; }
            if (w.Hour % 6 == 0) { d.Exp = Math.Min(1000, d.Exp + 1); d.OfficerExp = Math.Min(OfficerSystem.ExpTop, d.OfficerExp + 1); } if (w.Hour % 24 == 0) { c.LandExp++; c.ArmyExp = Math.Min(ExpCap, c.ArmyExp + 2); }
        }
        foreach (int id in att ? b.Att : b.Def) w.DivById[id].LastFight = w.Hour;
    }
    void Decide(Battle b)
    {
        foreach (int id in b.Def.ToArray()) { if (!w.DivById.TryGetValue(id, out var d)) continue; if (d.Cohesion < (Runs(ArmyOf(d), "stand") ? 6000 : RetreatAt)) { if (!Retreat(d) && d.Cohesion < 5000) Surrender(d, S.Countries[b.Attacker]); } }
        foreach (int id in b.Att.ToArray()) if (w.DivById.TryGetValue(id, out var d) && d.Cohesion < RetreatAt + 5000 && !Runs(ArmyOf(d), "force")) { d.Mode = DivMode.Hold; d.Path = []; d.Target = -1; d.Note = "order.exhausted"; if (d.Expedition >= 0) w.Navy.LandingFailed(d); }
        if (w.Hour % 6 == 0) { var r = S.Regions[Map.SectorRegion[b.Sector]]; int k = (int)Bld.Road; r.Dmg[k] = Math.Min(800, r.Dmg[k] + w.Val("damage_combat") / 2); k = (int)Bld.Railway; r.Dmg[k] = Math.Min(800, r.Dmg[k] + w.Val("damage_combat") / 2); int any = (int)((b.Id + w.Hour / 6) % (int)Bld.Research); r.Dmg[any] = Math.Min(800, r.Dmg[any] + w.Val("damage_combat")); if (r.B[(int)Bld.Fort] > 0) r.Dmg[(int)Bld.Fort] = Math.Min(900, r.Dmg[(int)Bld.Fort] + (b.Att.Any(i => w.DivById.TryGetValue(i, out var x) && Runs(ArmyOf(x), "siege")) ? 40 : 8)); long flee = Math.Min(r.Dependents / 4000, 3000); if (flee > 0) { r.Dependents -= flee; r.Refugees += flee; long dead = flee / 40; r.Refugees -= dead; if (r.Admin >= 0) S.Countries[r.Admin].CivilDead += dead; else S.Countries[b.Defender].CivilDead += dead; } }
    }
    public bool Retreat(Division d)
    {
        int best = -1; long bs = long.MinValue; foreach (var l in Map.Links[d.Sector]) { if (!w.Pass(d.Country, S.Control[l.To]) || l.Strait >= 0 && !w.Logistics.SeaOpen(l.Strait, d.Country)) continue; bool enemy = false; foreach (var x in w.DivsAt[l.To]) if (w.AtWar(d.Country, x.Country)) { enemy = true; break; } if (enemy || w.BattleAt.ContainsKey(l.To)) continue; int friends = 0; foreach (var q in Map.Links[l.To]) if (w.Pass(d.Country, S.Control[q.To])) friends++; int adm = S.Regions[Map.SectorRegion[l.To]].Admin; long s = friends * 100 / Math.Max(1, Map.Links[l.To].Length) * 10 + (w.Pass(d.Country, adm) ? 300 : 0) - l.Km; if (s > bs) { bs = s; best = l.To; } }
        if (best < 0) return false; d.Path = [best]; d.Progress = 0; d.Mode = DivMode.Retreat; d.Entrench = 0; d.Target = -1; return true;
    }
    void Finish(Battle b)
    {
        w.BattleAt.Remove(b.Sector); b.End = w.Hour; bool won = b.Def.Count == 0 && b.Att.Count > 0; b.Winner = won ? "attacker" : "defender"; w.Officers.Battle(b, won);
        if (won) foreach (int id in b.Att) { var d = w.DivById[id]; if (d.Assist) { d.Assist = false; d.Mode = DivMode.Hold; d.Target = -1; d.Path = []; d.Progress = 0; continue; } d.Mode = DivMode.March; d.Target = -1; if (d.Path.Length == 0 || d.Path[0] != b.Sector) d.Path = [b.Sector]; d.Progress = Math.Max(d.Progress, LinkTo(d.Sector, b.Sector).Km * 400); if (d.Expedition >= 0) w.Navy.LandingWon(d, b.Sector); } b.NewControl = won ? b.Attacker : (short)-1;
        var f = b.Factors.ToDictionary(x => x.Key, x => x.Value); f["numbers_" + (b.AttMen >= b.DefMen ? "att" : "def")] = (long)Math.Abs(b.AttMen - b.DefMen) * 3 * Math.Max(1, b.Hours) / Math.Max(1, Math.Max(b.AttMen, b.DefMen)) + 1; bool Helps(string k) => won ? !(k is "terrain" or "fort" or "river" or "landing" or "weather" or "night" or "att_supply" or "def_air" or "def_exp" or "def_armour" or "numbers_def" or "stretch") : !(k is "att_exp" or "att_air" or "att_armour" or "def_supply" or "isolated" or "numbers_att");
        b.Causes = [.. f.Where(x => x.Value > 0).OrderByDescending(x => Helps(x.Key) ? 1 : 0).ThenByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).Take(3).Select(x => x.Key)];
        foreach (int id in b.Att.Concat(b.Def)) if (w.DivById.TryGetValue(id, out var d) && Commander(d) is { } cm) { cm.Experience += 4 * Natures.Learning(cm) / 1000 + (w.Hour * 7 % 1000 < 4 * Natures.Learning(cm) % 1000 ? 1 : 0); int t = (int)Map.SectorTerrain[b.Sector]; if (++cm.Fought[t] == 60 && cm.Specialty != (Terrain)t && !cm.Skilled.Contains(t)) cm.Skilled.Add(t); }
        if (b.Hours >= 3) { S.Reports.Add(b); if (S.Reports.Count > 1500) { var small = S.Reports.Take(900).OrderBy(x => x.AttLoss + x.DefLoss).ThenBy(x => x.Id).Take(300).Select(x => x.Id).ToHashSet(); S.Reports.RemoveAll(x => small.Contains(x.Id)); } w.Log("battle", 2, new(won ? "log.battle_won" : "log.battle_held", "#s" + b.Sector, "$" + S.Countries[b.Attacker].Tag, "$" + S.Countries[b.Defender].Tag, b.AttLoss, b.DefLoss), b.Defender, b.Sector, b.Id, b.Attacker); }
    }
}
