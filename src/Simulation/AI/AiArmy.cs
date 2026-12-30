using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.AI;

/// <summary>Deployment along the borders, attacks from local superiority, transfers overseas and landings.</summary>
public sealed partial class AiSystem
{
    int[] compId = []; int compCount; readonly Queue<int> flood = new(); readonly List<int> front = []; readonly List<long> weight = []; readonly Dictionary<int, int> frontIdx = []; readonly List<Division> mine = [];
    /// <summary>Divisions the staff may command: all of an AI state, or only delegated armies of a player.</summary>
    bool Commands(Country c, Division d) { if (d.Country != c.Id || d.Sector < 0 || d.Operation >= 0 || d.Mode is DivMode.Training or DivMode.Embark or DivMode.Sail) return false; if (!c.HumanControlled) return !Apart(c, d); if (d.Manual || d.Order >= 0) return false; if (d.Army >= 0) foreach (var a in c.Armies) if (a.Id == d.Army) { if (a.Delegated) return true; break; } return (c.Delegation & (int)Delegated.Armies) != 0; }
    int OrderOf(Country c, Division d) { if (d.Army >= 0 && c.HumanControlled) foreach (var a in c.Armies) if (a.Id == d.Army) return a.Order; return 0; }

    /// <summary>Connected parts of land the army may use; troops of different parts need ships to meet.</summary>
    void Components(int c)
    {
        if (compId.Length == 0) compId = new int[Map.SectorCount]; Array.Fill(compId, -1); compCount = 0; for (int s = 0; s < compId.Length; s++)
        {
            if (compId[s] >= 0 || !w.Pass(c, S.Control[s])) continue; int id = compCount++; compId[s] = id; flood.Enqueue(s); while (flood.Count > 0) { int x = flood.Dequeue(); foreach (var l in Map.Links[x]) if (compId[l.To] < 0 && w.Pass(c, S.Control[l.To]) && (l.Strait < 0 || w.Logistics.SeaOpen(l.Strait, c))) { compId[l.To] = id; flood.Enqueue(l.To); } }
        }
    }
    readonly Dictionary<int, int> foeAt = [];
    void ReadContacts(Country c) { foeAt.Clear(); foreach (var x in c.Contacts) if (x.Hour > w.Hour - 24 * 5) foeAt[x.Sector] = foeAt.GetValueOrDefault(x.Sector) + x.Strength; }
    void Fronts(Country c, bool war)
    {
        front.Clear(); weight.Clear(); frontIdx.Clear(); int me = c.Id;
        for (int s = 0; s < Map.SectorCount; s++)
        {
            int o = S.Control[s]; if (o < 0 || o != me && !(war && w.Pass(me, o))) continue; long v = 0; foreach (var l in Map.Links[s])
            {
                int q = S.Control[l.To]; if (q < 0 || q == o || q == me) continue; if (w.AtWar(me, q)) v += 90 + foeAt.GetValueOrDefault(l.To) * 3; else if (o == me && c.Flags.Count > 0 && !w.Allied(me, q) && c.Flags.ContainsKey("prepare." + S.Countries[q].Tag)) v += 160; /* a campaign ordered in advance gathers troops there during a war; a front in contact with the enemy still weighs more */ else if (!war && !w.Pass(me, q) && o == me) { int op = w.Opinion(me, q); long pw = Math.Min(3000, w.War.Power(q) * 1000 / (w.War.Power(me) + 1)); v += 2 + pw * Math.Max(0, 250 - op) / 40000 + (c.Flags.ContainsKey("claim." + S.Countries[q].Tag) ? 40 : 0); }
                else if (war && o == me && !w.Pass(me, q) && !w.Allied(me, q)) { int op = w.Opinion(me, q); if (op < -100) v += Math.Min(30, w.War.Power(q) * 12 / (w.War.Power(me) + 1) + 1); }
            }
            if (v <= 0) continue; if (o != me) v = v * 6 / 10; if (Map.SectorTerrain[s] is Geography.Terrain.Mountains) v = v * 6 / 10; frontIdx[s] = front.Count; front.Add(s); weight.Add(v);
        }
        // coasts open to an enemy fleet need a thin guard
        if (war && w.DivCount[me] > 8) foreach (int r in w.RegionsOf[me]) { var d = Map.Regions[r]; if (d.PortZone < 0 || !frontIdx.TryAdd(d.PortSector, front.Count)) continue; var z = S.Seas[d.PortZone]; if (z.Control >= 0 && w.AtWar(me, z.Control) && z.ControlShare > 500 || r == c.Capital) { front.Add(d.PortSector); weight.Add(60); } else frontIdx.Remove(d.PortSector); }
        int axis = c.Plan.Goal == "attack" && war ? Axis(c) : -1; if (axis >= 0) for (int i = 0; i < front.Count; i++) if (Map.Dist(front[i], axis) < 220) weight[i] = weight[i] * 9 / 4;
    }
    long TopFoe(Country c) { long top = 1; for (int e = 0; e < w.N; e++) if (w.AtWar(c.Id, e)) top = Math.Max(top, w.War.Power(e)); return top; }
    /// <summary>The place of the main effort: own front sector nearest to the capital of the strongest reachable enemy.</summary>
    int Axis(Country c)
    {
        long best = long.MaxValue, top = TopFoe(c); int at = -1; for (int e = 0; e < w.N; e++) { if (!w.AtWar(c.Id, e) || S.Countries[e].Exile || !S.Countries[e].Alive) continue; int cap = Map.Regions[S.Countries[e].Capital].Center; for (int i = 0; i < front.Count; i++) { if (weight[i] < 90) continue; long d = Map.Dist(front[i], cap) * (2500 - 1500 * w.War.Power(e) / top) / 1000 + foeAt.GetValueOrDefault(front[i]) / 10 + (Map.SectorTerrain[front[i]] is Geography.Terrain.Mountains ? 250 : 0); if (d < best) { best = d; at = front[i]; } } } return at;
    }
    void Deploy(Country c)
    {
        mine.Clear(); foreach (var d in S.Divisions) if (Commands(c, d) && d.Isolated == 0) mine.Add(d); if (mine.Count == 0) return; bool war = w.AnyWar(c.Id); if (!war && w.Day % 5 != c.Id % 5) return; ReadContacts(c); Fronts(c, war); if (front.Count == 0) return; Components(c.Id);
        var count = new int[front.Count]; var goal = new long[front.Count]; long cap = Math.Max(3, mine.Count / (war ? 4 : 10)); int moved = 0;
        for (int comp = 0; comp < compCount; comp++)
        {
            long sum = 0; int n = 0; for (int i = 0; i < front.Count; i++) if (compId[front[i]] == comp) { sum += weight[i]; n++; count[i] = 0; } if (n == 0) continue; var free = new List<Division>(); int total = 0;
            foreach (var d in mine) { if (compId[d.Sector] != comp) continue; total++; if (d.Mode is DivMode.Attack or DivMode.Retreat) { if (frontIdx.TryGetValue(d.Sector, out int k)) count[k]++; continue; } int at = d.Path.Length > 0 ? d.Path[^1] : d.Sector; if (frontIdx.TryGetValue(at, out int f)) { count[f]++; if (d.Path.Length == 0) free.Add(d); } else if (d.Path.Length == 0 && (d.Cohesion > 60000 || !war)) free.Add(d); }
            if (total == 0) continue; for (int i = 0; i < front.Count; i++) goal[i] = compId[front[i]] == comp ? total * 1000L * weight[i] / Math.Max(1, sum) : 0;
            // divisions off the front first, then those from the most overcrowded places
            free.Sort((a, b) => { long x = Over(a), y = Over(b); return x != y ? y.CompareTo(x) : a.Id.CompareTo(b.Id); }); long Over(Division d) => frontIdx.TryGetValue(d.Sector, out int f) ? count[f] * 1000L - goal[f] : 1_000_000;
            foreach (var d in free)
            {
                if (moved >= cap) return; int from = frontIdx.TryGetValue(d.Sector, out int fi) ? fi : -1; long over = from < 0 ? 5000 : count[from] * 1000L - goal[from]; if (over < 700) continue; int best = -1; long bs = 0; for (int i = 0; i < front.Count; i++) { if (compId[front[i]] != comp || i == from) continue; long miss = goal[i] - count[i] * 1000L; if (miss < (from < 0 ? -400 : 400)) continue; long s = (miss + 1500) * 1000 / (150 + Map.Dist(d.Sector, front[i])); if (s > bs) { bs = s; best = i; } }
                if (best < 0) continue; int dist = Map.Dist(d.Sector, front[best]); var e = dist > 250 ? w.Land.Order(d, front[best], true, false) : "x"; if (e != "") e = w.Land.Order(d, front[best], false, false); if (e != "") continue; moved++; count[best]++; if (from >= 0) count[from]--;
            }
        }
    }

    // ---------------------------------------------------------------- attack
    readonly SortedDictionary<int, List<Division>> chances = [];
    /// <summary>Every six hours in war: compares own strength around a sector with the estimate of its defenders and orders the promising attacks.</summary>
    /// <summary>Superiority a government asks for before an attack, permille. A prepared plan does not wait for the season of offensives.</summary>
    public int Odds(Country c, bool planned)
    {
        int need = c.Plan.Goal switch { "attack" => 1500, "arm" => 1700, "defend" => 2100, _ => 1850 } + Caution; bool drive = Drive(c); if (!planned && Ratio(c) < 2300 && !Offensive(c) && !drive) need += 1100; if (drive) need -= 500; if (c.Flags.TryGetValue("stand_back", out long since) && w.Hour - since < 24 * 270) need += 2200; else if (c.Flags.TryGetValue("stand_long", out since) && w.Hour - since < 24 * 1500) need += 2600; need += Math.Clamp((1000 - Ratio(c)) / 4, -200, 400); need = Math.Max(1000, need); long shells = w.National(c.Id, Good.Munitions); if (shells < w.DivCount[c.Id] * 1200L) need += shells < w.DivCount[c.Id] * 300L ? 1800 : 500; return need;
    }
    public void Tactical(Country c)
    {
        if (!c.Alive || w.DivCount[c.Id] == 0) return; chances.Clear(); ReadContacts(c); Breakout(c); int me = c.Id; bool any = false; Dictionary<int, (BattlePlan plan, int tight)>? wait = null; /* armies with an offensive plan attack in its direction; beside it they retake own land, enter empty places and use only a clear superiority */ HashSet<int>? side = null; if (!c.HumanControlled) foreach (var a in c.Armies) if (a.Plans.Find(p => p.Kind == PlanKind.Offensive) is { Line.Length: > 0 } go) (wait ??= [])[a.Id] = (go, a.Tight);
        foreach (var d in S.Divisions) { if (!Commands(c, d) || d.Mode is DivMode.Attack or DivMode.Retreat) continue; if (OrderOf(c, d) is 1 or 3 && c.HumanControlled) continue; if (d.Mode == DivMode.March && d.Path.Length > 0 && w.AtWar(me, S.Control[d.Path[^1]])) continue; if (d.Isolated > 0) { if (d.Isolated < 6 && d.Mode == DivMode.Hold && d.Path.Length == 0) Escape(d); continue; } if (d.Cohesion < 62000 || d.Supply < 450) continue; (BattlePlan? plan, int tight) course = default; if (wait != null && d.Order >= 0) if (wait.TryGetValue(d.Army, out var o)) course = o; foreach (var l in Map.Links[d.Sector]) if (w.AtWar(me, S.Control[l.To]) && (l.Strait < 0 || w.Logistics.SeaOpen(l.Strait, me))) { if (course.plan != null && S.Owner[l.To] != me && foeAt.ContainsKey(l.To) && !w.Plans.Forward(course.plan, d.Sector, l.To, course.tight)) (side ??= []).Add(l.To); if (!chances.TryGetValue(l.To, out var v)) chances[l.To] = v = []; v.Add(d); any = true; } }
        if (!any) return; int need = Odds(c, false); bool drive = Drive(c); long since; bool rest = c.Flags.TryGetValue("stand_long", out since) && w.Hour - since < 24 * 1500 && !c.HumanControlled; var used = new HashSet<int>(); int axis = -1; long ab = long.MaxValue, top = TopFoe(c); foreach (int e in Enumerable.Range(0, w.N)) if (w.AtWar(me, e) && S.Countries[e].Alive && !S.Countries[e].Exile) { int cp = Map.Regions[S.Countries[e].Capital].Center; foreach (int s in chances.Keys) { long q = Map.Dist(s, cp) * (2500 - 1500 * w.War.Power(e) / top) / 1000; if (q < ab) { ab = q; axis = cp; } } }
        var far = new Dictionary<int, int>(); var list = new List<(long score, int s, long foe)>(); foreach (var (s, l) in chances)
        {
            long foe = foeAt.GetValueOrDefault(s); int cover = w.Rules.Terrains[(int)Map.SectorTerrain[s]].Cover; int r = Map.SectorRegion[s]; if (S.Regions[r].Admin != me && HoldsLine(c, S.Regions[r].Admin)) continue; foe = foe * (cover + (S.Regions[r].Admin == S.Control[s] ? S.Regions[r].Eff(Bld.Fort) * 60 / 1000 : 0)) / 1000; long own = 0, lead = 0; foreach (var d in l) { own += Str(d) * (1000L + (c.HumanControlled ? 0 : Math.Min(300, d.Plan))) / 1000; int g = GoalOf(c, d); if (g >= 0 && Map.Dist(s, g) < Map.Dist(d.Sector, g)) lead = 300; } if (w.BattleAt.TryGetValue(s, out var b) && b.Attacker == me) foreach (int id in b.Att) own += w.Land.Strength(w.DivById[id]); own = own * (1000 + w.Air.Support(r, me) - w.Air.Support(r, S.Control[s])) / 1000; if (drive) own = own * Math.Max(1000, 1000 + w.M(me, Mod.LandPressure)) / 1000; if (foe > 0 && S.Owner[s] != me) { if (!far.TryGetValue(r, out int weak)) far[r] = weak = w.Land.Stretch(me, r); own = own * (1000 - weak) / 1000; } if (rest && foe == 0 && S.Owner[s] != me && S.Regions[r].Admin != me) continue; if (foe > 0 && own * 1000 < foe * (side != null && side.Contains(s) ? need * 3L / 2 : need)) continue; int friendly = 0; foreach (var q in Map.Links[s]) if (w.Pass(me, S.Control[q.To])) friendly++; long home = S.Owner[s] == me ? 400 : 0, city = Map.Regions[r].Center == s ? 500 : 0; long adv = axis < 0 ? 0 : 900 - Math.Min(900, Map.Dist(s, axis)); list.Add((lead + adv + home + city + friendly * 130 + (foe == 0 ? 500 : Math.Min(900, (own * 1000 / foe - need) / 3)), s, foe));
        }
        list.Sort((x, y) => x.score != y.score ? y.score.CompareTo(x.score) : x.s.CompareTo(y.s));
        int most = c.HumanControlled ? S.Divisions.Count(d => Commands(c, d)) * Limit(c, 4) / 1000 - S.Divisions.Count(d => d.Mode == DivMode.Attack && Commands(c, d)) : w.DivCount[me] / 2 + 1 - S.Divisions.Count(d => d.Mode == DivMode.Attack && d.Country == me);
        foreach (var (_, s, foe) in list)
        {
            if (used.Count >= most) break;
            var l = chances[s].Where(d => !used.Contains(d.Id)).OrderByDescending(Str).ThenBy(d => d.Id).ToList(); if (l.Count == 0) continue; long goal = foe * need / 1000, sum = 0; if (w.BattleAt.TryGetValue(s, out var b) && b.Attacker == me) foreach (int id in b.Att) sum += w.Land.Strength(w.DivById[id]); if (foe > 0 && sum + l.Sum(Str) < goal) continue; int sent = 0; foreach (var d in l)
            {
                // the last division leaves a threatened place only for an empty sector next door
                int stay = 0; foreach (var x in w.DivsAt[d.Sector]) if (x.Country == me && !used.Contains(x.Id) && x.Id != d.Id && x.Mode is DivMode.Hold or DivMode.March) stay++; bool danger = false; foreach (var q in Map.Links[d.Sector]) if (q.To != s && foeAt.GetValueOrDefault(q.To) > Str(d) / 2 && w.AtWar(me, S.Control[q.To])) { danger = true; break; } if (stay == 0 && danger && c.Plan.Goal != "attack") continue;
                if (sum > goal * 3 / 2 && sent > 0 || foe == 0 && sent > 0) break; if (w.Land.Order(d, s, false, true) != "") continue; used.Add(d.Id); sum += Str(d); sent++;
            }
            if (sent > 0) Report(c, "ai.attack", $"#s{s}", sent);
        }
    }
    readonly Dictionary<int, long> way = []; readonly Dictionary<int, int> step = []; readonly PriorityQueue<int, long> ways = new();
    /// <summary>Encircled troops stop holding their sectors and strike together along the weakest way back to supplied territory.</summary>
    void Breakout(Country c)
    {
        var cut = new SortedDictionary<int, List<Division>>(); bool any = false; foreach (var d in S.Divisions) if (d.Isolated > 0 && Commands(c, d)) { any = true; break; } if (!any) return; Components(c.Id);
        foreach (var d in S.Divisions) if (d.Isolated > 0 && Commands(c, d) && compId[d.Sector] >= 0) { if (!cut.TryGetValue(compId[d.Sector], out var l)) cut[compId[d.Sector]] = l = []; l.Add(d); }
        foreach (var (pocket, troops) in cut)
        {
            way.Clear(); step.Clear(); ways.Clear(); foreach (int s in troops.Select(d => d.Sector).Distinct().OrderBy(x => x)) { way[s] = 0; ways.Enqueue(s, s); }
            int exit = -1; while (ways.TryDequeue(out int s, out long k))
            {
                long cost = way[s]; if (k / 10000 > cost) continue; if (compId[s] >= 0 && compId[s] != pocket && w.Land.SupplyRegion(c.Id, s, out _) >= 0) { exit = s; break; } if (cost > 12000) break;
                foreach (var l in Map.Links[s]) { if (l.Strait >= 0) continue; bool own = w.Pass(c.Id, S.Control[l.To]); if (!own && !w.AtWar(c.Id, S.Control[l.To])) continue; long n = cost + (own ? 60 : 700 + foeAt.GetValueOrDefault(l.To)); if (way.TryGetValue(l.To, out long old) && old <= n) continue; way[l.To] = n; step[l.To] = s; ways.Enqueue(l.To, n * 10000 + l.To); }
            }
            if (exit < 0) continue; int gate = -1; for (int s = exit; step.TryGetValue(s, out int prev); s = prev) if (!w.Pass(c.Id, S.Control[s])) gate = s; if (gate < 0) continue;
            var near = new List<Division>(); foreach (var d in troops) { if (d.Mode is DivMode.Attack or DivMode.Retreat) continue; bool next = false; foreach (var l in Map.Links[gate]) if (l.To == d.Sector) { next = true; break; } if (next) near.Add(d); }
            long foe = foeAt.GetValueOrDefault(gate), sum = near.Sum(d => (long)Str(d)); if (near.Count > 0 && (sum * 10 >= foe * 9 || near.Count * 3 >= troops.Count * 2)) { int sent = 0; foreach (var d in near) if (d.Cohesion > 30000 && w.Land.Order(d, gate, false, true) == "") sent++; if (sent > 0) Report(c, "ai.breakout", $"#s{gate}", sent); }
            foreach (var d in troops)
            {
                if (near.Contains(d) || d.Mode is not DivMode.Hold || d.Path.Length > 0) continue; int to = -1; long bd = long.MaxValue; foreach (var l in Map.Links[gate]) if (compId[l.To] == pocket && l.Strait < 0) { long q = Map.Dist(d.Sector, l.To); if (q < bd) { bd = q; to = l.To; } } if (to >= 0 && to != d.Sector) w.Land.Order(d, to, false, false);
            }
        }
    }
    /// <summary>Offensives come in waves: about three weeks of attacks, then a month to refill units and stocks. Only a crushing superiority needs no pause.</summary>
    /// <summary>A great campaign ordered by the government: for about fifteen months the army attacks without pauses and accepts more risk.</summary>
    bool Drive(Country c) => !c.HumanControlled && c.Flags.TryGetValue("drive", out long since) && w.Hour - since < 24 * 450;
    /// <summary>The government has decided to hold the line against this enemy and its puppets for about four years: only own regions are retaken.</summary>
    bool HoldsLine(Country c, int foe)
    {
        if (c.HumanControlled || foe < 0) return false; bool Set(string tag) => c.Flags.TryGetValue("line." + tag, out long since) && w.Hour - since < 24 * 1500;
        var x = S.Countries[foe]; return Set(x.Tag) || x.Overlord >= 0 && Set(S.Countries[x.Overlord].Tag);
    }
    /// <summary>The government has ordered landings on the coast of this enemy, even near its capital.</summary>
    bool Landings(Country c, string tag) => c.Flags.TryGetValue("landings." + tag, out long since) && w.Hour - since < 24 * 900;
    public bool Offensive(Country c) => (w.Day + c.Id * 13) % 52 < (c.Plan.Goal == "attack" ? 24 : 14);
    int Str(Division d) => w.Land.Strength(d);
    void Escape(Division d) { int best = -1, bd = int.MaxValue; foreach (int r in w.RegionsOf[d.Country]) { int k = Map.Dist(d.Sector, Map.Regions[r].Center); if (k < bd) { bd = k; best = r; } } if (best >= 0 && w.Land.FindPath(d.Country, d.Sector, Map.Regions[best].Center, true, 400) is { Length: > 0 } p && p.Length < 8) w.Land.Order(d, Map.Regions[best].Center, false, true); }

    // ---------------------------------------------------------------- across the sea
    void Overseas(Country c)
    {
        if (c.HumanControlled && (c.Delegation & (int)Delegated.Armies) == 0 || c.Merchants - c.MerchantsBusy < 4 || c.Exile || !w.AnyWar(c.Id)) return; if (S.Convoys.Count(v => v.Country == c.Id) > 4) return; ReadContacts(c); Fronts(c, true); Components(c.Id); int home = compId[Map.Regions[c.Capital].Center]; if (home < 0) return;
        // strength and threat of each part of the territory
        var own = new long[compCount]; var foe = new long[compCount]; var width = new int[compCount]; foreach (var d in S.Divisions) if (Commands(c, d) && compId[d.Sector] >= 0) own[compId[d.Sector]] += Str(d); for (int i = 0; i < front.Count; i++) { int k = compId[front[i]]; if (k < 0 || weight[i] < 90) continue; width[k]++; foreach (var l in Map.Links[front[i]]) if (w.AtWar(c.Id, S.Control[l.To])) foe[k] += foeAt.GetValueOrDefault(l.To) / 2 + 40; } foreach (var o in S.Divisions) if (o.Country != c.Id && o.Sector >= 0 && compId[o.Sector] is var k2 && k2 >= 0 && w.War.SameSide(c.Id, o.Country)) own[k2] += Str(o) / 2;
        breadth = width; Bridgeheads(c); int worst = -1; long gap = 0; for (int k = 0; k < compCount; k++) { if (k == home || width[k] == 0 || Full(k)) continue; long g = foe[k] * 13 / 10 + width[k] * 60 - own[k]; if (g > gap) { gap = g; worst = k; } }
        // who fights on land at home or prepares a great campaign keeps at least nine tenths of the army there
        bool busy = width[home] > 0; if (!busy) foreach (var f in c.Flags.Keys) if (f.StartsWith("prepare.", StringComparison.Ordinal)) { busy = true; break; } if (busy && worst >= 0) { int all = 0, away = 0; foreach (var d in S.Divisions) if (d.Country == c.Id && d.Mode != DivMode.Training) { all++; if (d.Sector < 0 || compId[d.Sector] != home) away++; } if (away * 10 >= all) worst = -1; }
        long spare = own[home] - foe[home] * 14 / 10 - width[home] * 90; var pool = S.Divisions.Where(d => Commands(c, d) && compId[d.Sector] == home && d.Mode == DivMode.Hold && d.Cohesion > 70000 && w.Land.StateOf(d) > 600).OrderByDescending(Str).ThenBy(d => d.Id).ToList(); if (pool.Count < 3 || spare <= 0) return;
        // a state safe at home gathers its army in a friendly land near the enemy's heartland, lands from there and feeds the bridgehead
        if (!c.HumanControlled && width[home] == 0 && Heartland(c) && Camps(c, home, width)) return;
        if (c.Flags.Count > 0 && S.Countries.Any(x => w.AtWar(c.Id, x.Id) && Landings(c, x.Tag)) && Invade(c, pool)) return;
        int group = Math.Clamp(pool.Count / 5, 1, pool.Count > 60 ? 8 : 4); if (worst >= 0) { int port = Quay(worst, Map.Regions[c.Capital].Center); if (port >= 0) { Ship(c, pool.Take(group).ToList(), port, -1); return; } }
        if (width[home] == 0 || spare > own[home] / 2) Invade(c, pool);
    }
    int[] landSize = [], crowd = [], breadth = []; long[] fed = [];
    /// <summary>Counts the troops of the whole alliance in every part of the land, including those on the way there, and how well they are supplied.</summary>
    void Bridgeheads(Country c)
    {
        landSize = new int[compCount]; crowd = new int[compCount]; fed = new long[compCount]; foreach (int k in compId) if (k >= 0) landSize[k]++;
        foreach (var d in S.Divisions) if (d.Sector >= 0 && compId[d.Sector] is var k && k >= 0 && (d.Country == c.Id || w.War.SameSide(c.Id, d.Country))) { crowd[k]++; fed[k] += d.Supply; }
        foreach (var o in S.Operations) if (o.State < OpState.Done && o.Phases.Count > 0 && o.Phases[^1] is { Kind: "landing", Targets.Length: > 0 } p && (o.Country == c.Id || w.War.SameSide(c.Id, o.Country)) && compId[p.Targets[0]] is var t && t >= 0) { crowd[t] += p.Units.Length; fed[t] += p.Units.Length * 1000L; }
        PlannedLandings(c, (s, n) => { if (compId[s] is var k && k >= 0) { crowd[k] += n; fed[k] += n * 1000L; } });
    }
    /// <summary>Divisions that find work on a front of this breadth; more of them would only stand in line.</summary>
    int Room(int k) => 12 + breadth[k] * 7;
    /// <summary>A small bridgehead feeds only so many troops. More of them would starve there and look like a reason to send even more.</summary>
    bool Full(int k) => breadth[k] > 0 && crowd[k] >= Room(k) || crowd[k] >= w.Val("bridgehead_base") + landSize[k] * w.Val("bridgehead_sector") || crowd[k] >= 8 && fed[k] / crowd[k] < w.Val("bridgehead_supply");
    /// <summary>Divisions march to the nearest own port and embark there when they are together.</summary>
    bool Ship(Country c, List<Division> l, int toRegion, int toSector)
    {
        int port = -1, bd = int.MaxValue; for (int r = 0; r < w.R; r++) { var x = Map.Regions[r]; if (x.PortZone < 0 || !w.Pass(c.Id, S.Regions[r].Admin) || compId[x.PortSector] != compId[l[0].Sector] || S.Regions[r].Eff(Bld.Port) < 700) continue; int d = Map.Dist(l[0].Sector, x.PortSector); if (d < bd) { bd = d; port = r; } } if (port < 0) return false; var o = new Operation { Id = w.Id(), Country = c.Id, Name = $"{Map.Regions[port].Cs} – {(toRegion >= 0 ? Map.Regions[toRegion].Cs : Map.SectorCs[toSector])}", Created = w.Hour, Ai = true, Phases = [new Phase { Name = "1", Kind = "gather", Units = l.Select(d => d.Id).ToArray(), Targets = [Map.Regions[port].PortSector] }, new Phase { Name = "2", Kind = "landing", Units = l.Select(d => d.Id).ToArray(), Targets = [toSector >= 0 ? toSector : Map.Regions[toRegion].PortSector], Abort = [new Condition { Op = "days", Value = 60 }] }] }; S.Operations.Add(o); if (w.Ops.Approve(o) != "") { S.Operations.Remove(o); return false; } foreach (var d in l) w.Land.Stop(d); return true;
    }
    /// <summary>The enemy's heartland is attacked with a clear superiority, or after years of war with at least equal forces; the historical course adds its date.</summary>
    bool Heartland(Country c)
    {
        long strong = Ratio(c), since = w.Hour; foreach (var x in S.Wars) if (x.End < 0 && (x.A.Members.Contains(c.Id) || x.D.Members.Contains(c.Id))) since = Math.Min(since, x.Start);
        return S.Settings.AiMode == "historical" ? w.Now >= new DateTime(1943, 6, 1) && strong >= 900 : strong >= 1600 || strong >= 900 && w.Hour - since > 24 * 900;
    }
    /// <summary>The port behind the front of a part of the land, a little nearer to where the troops come from.</summary>
    int Quay(int k, int from)
    {
        int port = -1, bd = int.MaxValue; for (int r = 0; r < w.R; r++) { var x = Map.Regions[r]; if (x.PortZone < 0 || compId[x.PortSector] != k || S.Regions[r].Eff(Bld.Port) < 500) continue; int d = int.MaxValue; foreach (int f in front) if (compId[f] == k) d = Math.Min(d, Map.Dist(f, x.PortSector)); if (d == int.MaxValue) return -1; d += Map.Dist(from, x.PortSector) / 20; if (d < bd) { bd = d; port = r; } } return port;
    }
    /// <summary>Troops waiting in friendly lands without a front: they reinforce a bridgehead near by, or prepare a landing. Then more of them are brought from home, sixty at most.</summary>
    bool Camps(Country c, int home, int[] width)
    {
        var ready = new List<Division>[compCount]; int camp = Camp(c, home, width), load = 0; foreach (var d in S.Divisions) if (d.Country == c.Id && d.Sector >= 0 && compId[d.Sector] is var k && k >= 0 && k != home && width[k] == 0) { if (k == camp) load++; if (Commands(c, d) && d.Mode == DivMode.Hold && d.Cohesion > 70000 && w.Land.StateOf(d) > 600) (ready[k] ??= []).Add(d); }
        foreach (var o in S.Operations) if (o.Country == c.Id && o.State < OpState.Done && o.Phases.Count > 0 && o.Phases[^1] is { Kind: "landing", Targets.Length: > 0 } p && compId[p.Targets[0]] is var k && k >= 0 && k == camp) load += p.Units.Count(id => w.DivById.TryGetValue(id, out var d) && (d.Sector < 0 || compId[d.Sector] != k));
        // who has no place on a narrow front is free for another landing
        for (int k = 0; k < compCount; k++) if (k != home && width[k] > 0 && crowd[k] - Room(k) is var extra && extra >= 8) { var idle = S.Divisions.Where(d => d.Country == c.Id && d.Sector >= 0 && compId[d.Sector] == k && Commands(c, d) && d.Mode == DivMode.Hold && d.Cohesion > 70000 && w.Land.StateOf(d) > 600 && !front.Contains(d.Sector)).OrderBy(d => d.Id).Take(extra).ToList(); if (idle.Count >= 8) ready[k] = idle; }
        for (int k = 0; k < compCount; k++)
        {
            if (ready[k] is not { Count: >= 4 } l) continue; l.Sort((a, b) => Str(b) != Str(a) ? Str(b).CompareTo(Str(a)) : a.Id.CompareTo(b.Id)); int at = l[0].Sector, head = -1, hd = int.MaxValue; for (int q = 0; q < compCount; q++) if (q != home && q != k && width[q] > 0 && !Full(q) && Quay(q, at) is var r && r >= 0 && Map.Dist(at, Map.Regions[r].PortSector) < 2500 && Threat(c, r) is var far && far < hd) { hd = far; head = r; }
            if (head >= 0 && Ship(c, l.Take(10).ToList(), head, -1)) return true; if (l.Count >= 8 && Invade(c, l, 12)) return true;
        }
        if (camp < 0 || load >= 60) return false; int quay = CampPort(c, camp); if (quay < 0) return false;
        // troops left behind where the war has ended move on first
        for (int k = 0; k < compCount; k++) if (k != camp && ready[k] is { Count: >= 4 } l && Ship(c, l.Take(10).ToList(), quay, -1)) return true; var pool = S.Divisions.Where(d => Commands(c, d) && compId[d.Sector] == home && d.Mode == DivMode.Hold && d.Cohesion > 70000 && w.Land.StateOf(d) > 600).OrderByDescending(Str).ThenBy(d => d.Id).ToList(); if (pool.Count < 6) return false; return Ship(c, pool.Take(Math.Clamp(pool.Count / 4, 3, 10)).ToList(), quay, -1);
    }
    /// <summary>Distance from the region to the nearest capital of a strong enemy.</summary>
    int Threat(Country c, int r) { int d = 99999; foreach (var x in S.Countries) if (x.Alive && !x.Exile && w.AtWar(c.Id, x.Id) && w.War.Power(x.Id) >= 20000) d = Math.Min(d, Map.DistRegions(r, x.Capital)); return d; }
    /// <summary>A part of the alliance's land without a front that lies closest to the capital of a strong enemy, much closer than home. The enemy with the most troops for every kilometre of the way goes first.</summary>
    int Camp(Country c, int home, int[] width)
    {
        int best = -1; long top = 0; foreach (var x in S.Countries)
        {
            if (!x.Alive || x.Exile || !w.AtWar(c.Id, x.Id) || HoldsLine(c, x.Id)) continue; long p = w.War.Power(x.Id); if (p < 20000) continue; int reach = Math.Min(1800, Map.DistRegions(c.Capital, x.Capital) / 3), k = -1; for (int r = 0; r < w.R; r++) { var y = Map.Regions[r]; if (y.PortZone < 0 || compId[y.PortSector] is var q && (q < 0 || q == home || width[q] > 0 || landSize[q] < 12 || Full(q)) || S.Regions[r].Eff(Bld.Port) < 700 || !w.Pass(c.Id, S.Regions[r].Admin)) continue; int d = Map.DistRegions(r, x.Capital); if (d < reach) { reach = d; k = q; } }
            if (k >= 0 && p * 1000 / (reach + 500) > top) { top = p * 1000 / (reach + 500); best = k; }
        }
        return best;
    }
    /// <summary>The largest usable port of a part of the land.</summary>
    int CampPort(Country c, int k) { int best = -1, bs = 0; for (int r = 0; r < w.R; r++) { var x = Map.Regions[r]; if (x.PortZone >= 0 && compId[x.PortSector] == k && w.Pass(c.Id, S.Regions[r].Admin) && S.Regions[r].Eff(Bld.Port) is var e && e > bs) { bs = e; best = r; } } return best; }
    bool Invade(Country c, List<Division> pool, int each = 40)
    {
        // one landing, and another one for every forty divisions at home (twelve in a camp near the enemy); further beaches are chosen near the first
        var beaches = new List<int>(); PlannedLandings(c, (t, _) => beaches.Add(t)); int ours = c.Armies.Count(a => StrikeOf(a)?.Kind == PlanKind.Invasion); if (ours >= Math.Min(3, 1 + pool.Count / each) || S.Operations.Any(o => o.Country == c.Id && o.State < OpState.Done && o.Phases.Count > 2) || pool.Count < 6) return false; int best = -1; long bs = 0; long first = pool.Take(Math.Clamp(pool.Count / (each < 40 ? 3 : 8), 6, 12)).Sum(Str);
        bool heart = Heartland(c);
        // the reach is measured from the nearest port of the alliance, not from the capital: a fleet with islands at hand can cross an ocean
        var bases = new List<int>(); for (int r = 0; r < w.R; r++) if (Map.Regions[r].PortZone >= 0 && S.Regions[r].Admin is var own0 && own0 >= 0 && (own0 == c.Id || w.Allied(c.Id, own0) && w.Pass(c.Id, own0)) && S.Regions[r].Eff(Bld.Port) >= 500) bases.Add(r);
        for (int r = 0; r < w.R; r++) { var x = Map.Regions[r]; int a = S.Regions[r].Admin; if (x.PortZone < 0 || !w.AtWar(c.Id, a) || w.Pass(c.Id, S.Control[x.PortSector])) continue; var z = S.Seas[x.PortZone]; bool ruled = z.Control >= 0 && w.Allied(c.Id, z.Control) && z.ControlShare >= 700; /* warships clear the way once the landing is planned, but not against a fleet that rules the sea */ if (!ruled && (c.HumanControlled || !heart || z.Control >= 0 && w.AtWar(c.Id, z.Control) && z.ControlShare > 850)) continue; long f = foeAt.GetValueOrDefault(x.PortSector) + S.Regions[r].Eff(Bld.CoastalFort) / 10; foreach (var l in Map.Links[x.PortSector]) f += foeAt.GetValueOrDefault(l.To) / 2; int dist = 99999; foreach (int b in bases) dist = Math.Min(dist, Map.DistRegions(b, r)); if (dist > 4500 || Map.DistRegions(c.Capital, r) > 13000 || HoldsLine(c, a) || !heart && !Landings(c, S.Countries[a].Tag) && Map.DistRegions(r, S.Countries[a].Capital) < 2500) continue; long own = first; if (own < f * 2) continue; long s = 2000 - dist / 5 + (S.Regions[r].Owner == c.Id ? 800 : 0) + (S.Countries[a].Capital == r ? 500 : 0) - f / 3 + S.Regions[r].Civilians / 20000 + (ruled ? 600 : 0); foreach (int t in beaches) if (t == x.PortSector) s = 0; else if (ours > 0 && Map.Dist(t, x.PortSector) < 300) s += 500; if (s > bs) { bs = s; best = r; } }
        if (best < 0) return false; if (!c.HumanControlled)
        {
            int beach = Map.Regions[best].PortSector, port = PortFor(c, compId[pool[0].Sector], beach); if (port < 0 || each < 40 && Map.Dist(Map.Regions[port].PortSector, beach) > 5000) return false; int n = Math.Min(w.Plans.LandingCap(c.Id), Math.Clamp(pool.Count / (each < 40 ? 3 : 4), Math.Min(8, pool.Count * 2 / 3), 16)); var go = pool.Take(n).ToList(); while (go.Count > 3 && w.Navy.ShipsFor(go) > c.Merchants - c.MerchantsBusy) go.RemoveAt(go.Count - 1);
            if (w.Navy.ShipsFor(go) > c.Merchants - c.MerchantsBusy || !Strike(c, go, PlanKind.Invasion, port, beach)) return false; Note(c, "ai.landing", $"#r{best}"); return true;
        }
        var units = pool.Take(Math.Clamp(pool.Count / 6, Math.Min(8, pool.Count * 2 / 3), 16)).ToList(); if (w.Navy.ShipsFor(units) > c.Merchants - c.MerchantsBusy) units = units.Take(Math.Min(8, units.Count)).ToList(); if (w.Navy.ShipsFor(units) > c.Merchants - c.MerchantsBusy) units = units.Take(3).ToList(); if (w.Navy.ShipsFor(units) > c.Merchants - c.MerchantsBusy) return false; Ship(c, units, -1, Map.Regions[best].PortSector); Note(c, "ai.landing", $"#r{best}"); return true;
    }
}
