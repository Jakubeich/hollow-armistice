using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>
/// Battle plans of armies: front lines that follow the enemy, offensive and spearhead arrows, fallback lines, area defence, landings and drops.
/// Also command power, exercises, experience of generals and the recruiting lines. States led by the computer keep a front line and an arrow for every army; their planner chooses the attacks (docs/RULES.md).
/// </summary>
public sealed class PlanSystem(WorldSim w)
{
    WorldState S => w.S; MapDef Map => w.Map;
    public const int Tick = 3, MaxPlans = 24, MaxBonus = 300; public const long PowerCap = 200000;
    readonly Dictionary<int, List<Division>> byOrder = [];
    static readonly List<Division> none = [];

    // ---------------------------------------------------------------- finding things
    public (Army army, BattlePlan plan)? Find(Country c, int id) { foreach (var a in c.Armies) foreach (var p in a.Plans) if (p.Id == id) return (a, p); return null; }
    public List<Division> UnitsOf(int plan) { var l = new List<Division>(); foreach (var d in S.Divisions) if (d.Order == plan) l.Add(d); return l; }
    /// <summary>Divisions of an army, for a group those of all its armies.</summary>
    public List<Division> UnitsOf(Country c, Army a) { var ids = new HashSet<int> { a.Id }; if (a.Group) foreach (var x in c.Armies) if (x.Parent == a.Id) ids.Add(x.Id); var l = new List<Division>(); foreach (var d in S.Divisions) if (d.Country == c.Id && ids.Contains(d.Army)) l.Add(d); return l; }
    Commander? Leader(Country c, Army a) { if (a.Commander >= 0) foreach (var m in c.Commanders) if (m.Id == a.Commander) return m; return null; }
    /// <summary>The highest planning bonus the staff of an army can reach, permille.</summary>
    public int BonusCap(Country c, Army a) => Math.Min(MaxBonus, 150 + (Leader(c, a)?.Planning ?? 0) * 15 + w.M(c.Id, Mod.Planning)) + (Talents.Has(Leader(c, a), "planner") ? 50 : 0) + (Natures.Has(Leader(c, a), "staff_school") ? 30 : 0);

    // ---------------------------------------------------------------- lines
    bool Foe(int c, short against, int holder) => holder >= 0 && holder != c && !w.Pass(c, holder) && (holder == against || S.Countries[holder].Overlord == against || w.AtWar(c, holder) && w.AtWar(c, against) && w.Allied(holder, against));
    /// <summary>True for own or friendly land with a neighbour held by the other side.</summary>
    bool Edge(int c, short against, int s) { if (!w.Pass(c, S.Control[s])) return false; foreach (var l in Map.Links[s]) if (l.Strait < 0 && Foe(c, against, S.Control[l.To])) return true; return false; }
    readonly Queue<int> flood = new();
    /// <summary>The connected border with a state that contains the given sector.</summary>
    public int[] Trace(int c, short against, IEnumerable<int> seeds)
    {
        var got = new HashSet<int>(); flood.Clear(); foreach (int s in seeds) if (Edge(c, against, s) && got.Add(s)) flood.Enqueue(s);
        while (flood.Count > 0) { int s = flood.Dequeue(); foreach (var l in Map.Links[s]) { if (l.Strait >= 0 || !w.Pass(c, S.Control[l.To])) continue; if (Edge(c, against, l.To) && got.Add(l.To)) flood.Enqueue(l.To); foreach (var q in Map.Links[l.To]) if (q.Strait < 0 && Edge(c, against, q.To) && got.Add(q.To)) flood.Enqueue(q.To); } }
        return Chain(got);
    }
    /// <summary>Own sectors next to land held by the other side that the player dragged over.</summary>
    public int[] Part(int c, short against, int[] sectors) => Chain(sectors.Where(s => (uint)s < Map.SectorCount && Edge(c, against, s)));
    /// <summary>Order along the line: starts at one end and always goes on to the nearest place left.</summary>
    public int[] Chain(IEnumerable<int> set)
    {
        var l = set.Distinct().OrderBy(x => x).ToList(); if (l.Count < 3) return [.. l]; int far = l[0]; for (int k = 0; k < 2; k++) { int f = far; far = l.MaxBy(x => Map.Dist(f, x) * 10000L + x % 9999); } var r = new List<int> { far }; l.Remove(far); while (l.Count > 0) { int at = r[^1], b = 0, bd = int.MaxValue; for (int i = 0; i < l.Count; i++) { int d = Map.Dist(at, l[i]); if (d < bd) { bd = d; b = i; } } r.Add(l[b]); l.RemoveAt(b); } return [.. r];
    }
    /// <summary>The front moves with the troops: lost and gained places are replaced by the nearest new ones.</summary>
    int[] Follow(int c, BattlePlan p)
    {
        if (p.Whole)
        {
            // only through own land, so that the line never jumps over a foreign corridor; if everything is lost, whatever is nearest
            var near = new HashSet<int>(p.Line.Where(s => w.Pass(c, S.Control[s]))); bool lost = near.Count * 4 < p.Line.Length; if (lost) near = [.. p.Line]; var ring = near.ToList(); for (int k = 0; k < 3; k++) { var next = new List<int>(); foreach (int s in ring) foreach (var l in Map.Links[s]) if (l.Strait < 0 && (lost || w.Pass(c, S.Control[l.To])) && near.Add(l.To)) next.Add(l.To); ring = next; } return Trace(c, p.Against, near.OrderBy(x => x));
        }
        var keep = new HashSet<int>(); foreach (int s in p.Line) { if (Edge(c, p.Against, s)) { keep.Add(s); continue; } flood.Clear(); var seen = new HashSet<int> { s }; flood.Enqueue(s); int left = 60; while (flood.Count > 0 && left-- > 0) { int x = flood.Dequeue(); bool hit = false; foreach (var l in Map.Links[x]) if (l.Strait < 0 && Edge(c, p.Against, l.To)) { keep.Add(l.To); hit = true; } if (hit) break; foreach (var l in Map.Links[x]) if (l.Strait < 0 && seen.Add(l.To)) flood.Enqueue(l.To); } }
        return Chain(keep);
    }

    // ---------------------------------------------------------------- running
    readonly Dictionary<int, int> foeAt = [];
    public void Step()
    {
        if (w.Hour % Tick != 1) return; foreach (var d in S.Divisions) if (d.Plan > 0 && d.Order < 0 && !S.Countries[d.Country].HumanControlled) d.Plan--; bool any = false; foreach (var c in S.Countries) { foreach (var a in c.Armies) if (a.Plans.Count > 0) { any = true; break; } if (any) break; } if (!any) return;
        byOrder.Clear(); foreach (var d in S.Divisions) if (d.Order >= 0) { if (!byOrder.TryGetValue(d.Order, out var l)) byOrder[d.Order] = l = []; l.Add(d); }
        foreach (var c in S.Countries)
        {
            if (!c.Alive) continue; bool read = false; for (int i = 0; i < c.Armies.Count; i++)
            {
                var a = c.Armies[i]; if (a.Plans.Count == 0) continue; if (!read) { read = true; foeAt.Clear(); foreach (var x in c.Contacts) if (x.Hour > w.Hour - 24 * 5) foeAt[x.Sector] = foeAt.GetValueOrDefault(x.Sector) + x.Strength; } foreach (var p in a.Plans.ToArray()) if (a.Plans.Contains(p)) Run(c, a, p);
                if (c.HumanControlled && a.Running && !a.Plans.Any(p => p.Kind is PlanKind.Offensive or PlanKind.Spearhead or PlanKind.Invasion or PlanKind.Paradrop)) { a.Running = false; w.Log("army", 2, new("log.plan_done", a.Name), c.Id, -1, a.Id); }
            }
        }
    }
    List<Division> Free(BattlePlan p) { var l = new List<Division>(); foreach (var d in byOrder.GetValueOrDefault(p.Id) ?? none) if (d.Sector >= 0 && d.Operation < 0 && d.Mode is not (DivMode.Training or DivMode.Embark or DivMode.Sail)) l.Add(d); return l; }
    static bool Idle(Division d) => d.Mode == DivMode.Hold && d.Path.Length == 0;
    void Run(Country c, Army a, BattlePlan p)
    {
        var l = Free(p); bool go = a.Running || p.Running; if (go && c.HumanControlled) foreach (var d in l) if (d.Manual && Idle(d)) d.Manual = false; l.RemoveAll(d => d.Manual); p.Note = "";
        switch (p.Kind)
        {
            case PlanKind.Front when !c.HumanControlled:
                {
                    // the planner of the state draws the lines and spreads the troops (AiSystem.Plans); a running plan attacks by the same rules as a player's
                    var next = a.Plans.Find(x => x.Kind == PlanKind.Offensive && x.From == p.Id); if (a.Running && next != null && w.AtWar(c.Id, p.Against)) { var dist = Distances(next.Line); Attack(c, a, l, s => dist[s], next.Line); } Plan(c, a, p, l, next != null, a.Running); break;
                }
            case PlanKind.Front:
                {
                    p.Line = Follow(c.Id, p); if (p.Line.Length == 0) { p.Note = "plan.no_border"; Remove(c, a, p); return; }
                    var next = a.Plans.Find(x => x.Kind == PlanKind.Offensive && x.From == p.Id); int[]? dist = go && next != null && w.AtWar(c.Id, p.Against) ? Distances(next.Line) : null; if (go && next != null && dist == null) next.Note = "plan.no_war";
                    if (dist != null && next!.Line.All(t => w.Pass(c.Id, S.Control[t]))) { Finished(c, a, next); dist = null; next = a.Plans.Find(x => x.Kind == PlanKind.Offensive && x.From == p.Id); if (next != null) dist = Distances(next.Line); }
                    Place(c, a, p, l, p.Line, s => Weight(c.Id, p.Against, s, dist)); if (dist != null) Attack(c, a, l, s => dist[s], next!.Line); Plan(c, a, p, l, next != null, go); break;
                }
            case PlanKind.Offensive: if (p.From < 0 || a.Plans.All(x => x.Id != p.From)) Remove(c, a, p); break; // led by the troops of its front
            case PlanKind.Spearhead: Spear(c, a, p, l, go); break;
            case PlanKind.Fallback: { var line = p.Line.Where(s => w.Pass(c.Id, S.Control[s])).ToArray(); if (line.Length == 0) { p.Note = "plan.lost"; break; } Place(c, a, p, l, line, _ => 100); break; }
            case PlanKind.Area: { var at = Places(c.Id, p); if (at.Count == 0) { p.Note = "plan.no_places"; break; } Place(c, a, p, l, [.. at.Keys], s => at[s]); Attack(c, a, l, s => p.Regions.Contains(Map.SectorRegion[s]) ? 0 : int.MaxValue, []); break; }
            case PlanKind.Invasion: Invade(c, a, p, l, go); break;
            case PlanKind.Paradrop: Jump(c, a, p, l, go); break;
        }
    }
    long Weight(int c, short against, int s, int[]? dist) { long v = 100; foreach (var l in Map.Links[s]) if (Foe(c, against, S.Control[l.To])) { v += 20 + foeAt.GetValueOrDefault(l.To) / 4; if (dist != null && dist[l.To] < dist[s]) v += 120; } return Map.SectorTerrain[s] == Terrain.Mountains ? v * 7 / 10 : v; }
    readonly Dictionary<int, (int[] line, int[] far)> maps = [];
    /// <summary>Whether a step from one sector to another leads forward by an offensive order. The distances of a drawn line are kept.</summary>
    public bool Forward(BattlePlan p, int from, int to, int tight) { if (!maps.TryGetValue(p.Id, out var m) || !ReferenceEquals(m.line, p.Line)) { if (maps.Count > 400) maps.Clear(); maps[p.Id] = m = (p.Line, (int[])Distances(p.Line).Clone()); } return m.far[to] != int.MaxValue && (tight == 2 ? m.far[to] < m.far[from] : m.far[to] <= m.far[from] + (tight == 0 ? 1 : 0)); }
    int[] steps = [];
    /// <summary>Marches from every sector to the goal line, counted in sectors over land.</summary>
    int[] Distances(int[] goal) { if (steps.Length == 0) steps = new int[Map.SectorCount]; Array.Fill(steps, int.MaxValue); flood.Clear(); foreach (int t in goal) { steps[t] = 0; flood.Enqueue(t); } while (flood.Count > 0) { int s = flood.Dequeue(); foreach (var l in Map.Links[s]) if (l.Strait < 0 && steps[l.To] == int.MaxValue) { steps[l.To] = steps[s] + 1; flood.Enqueue(l.To); } } return steps; }

    /// <summary>Spreads divisions over the places of a line, more where the need is greater. Who already stands well stays.</summary>
    void Place(Country c, Army a, BattlePlan p, List<Division> l, int[] line, Func<int, long> need)
    {
        if (l.Count == 0) return; var open = new Dictionary<int, int>(); int n = l.Count, m = line.Length;
        if (n < m) for (int i = 0; i < n; i++) open[line[(int)((2L * i + 1) * m / (2L * n))]] = 1;
        else { var v = line.Select(need).ToArray(); var k = new int[m]; Array.Fill(k, 1); for (int left = n - m; left > 0; left--) { int b = 0; for (int i = 1; i < m; i++) if (v[i] * (k[b] + 1) > v[b] * (k[i] + 1)) b = i; k[b]++; } for (int i = 0; i < m; i++) open[line[i]] = k[i]; }
        var free = new List<Division>(); bool Take(int s) { if (!open.TryGetValue(s, out int k)) return false; if (k == 1) open.Remove(s); else open[s] = k - 1; return true; }
        foreach (var d in l) if (d.Post < 0 || !Take(d.Post)) free.Add(d);
        // a neighbouring place is good enough, otherwise the whole line would shuffle after every change
        if (free.Count > 0) for (int i = free.Count - 1; i >= 0; i--) { var d = free[i]; if (d.Post < 0 || !line.Contains(d.Post)) continue; foreach (var q in Map.Links[d.Post]) if (Take(q.To)) { free.RemoveAt(i); break; } }
        foreach (int s in line) while (open.ContainsKey(s) && free.Count > 0) { int b = 0, bd = int.MaxValue; for (int i = 0; i < free.Count; i++) { int d = Map.Dist(free[i].Sector, s); if (d < bd) { bd = d; b = i; } } free[b].Post = s; free.RemoveAt(b); Take(s); }
        foreach (var d in l) { if (d.Post < 0 || d.Post == d.Sector || !Idle(d) || d.Cohesion < 25000) continue; Go(d, d.Post); if (d.Note != "") p.Note = d.Note; }
    }
    /// <summary>Longer ways by rail where it runs, the rest on foot.</summary>
    void Go(Division d, int sector) { var e = Map.Dist(d.Sector, sector) > 200 ? w.Land.Order(d, sector, true, false) : "x"; if (e != "") e = w.Land.Order(d, sector, false, false); if (e != "") d.Note = e; }

    readonly SortedDictionary<int, List<Division>> chances = [];
    /// <summary>Attacks from places next to the enemy towards the goal. How good the odds must be follows the way of leading the army.</summary>
    void Attack(Country c, Army a, List<Division> l, Func<int, int> dist, int[] goal)
    {
        if (!c.HumanControlled) return; // a government weighs the attacks of all its armies together, only in the directions of their plans (AiSystem.Tactical)
        chances.Clear(); bool force = a.Ability == "force" && a.AbilityUntil > w.Hour; int rest = a.Stance switch { 0 => 80000, 1 => 60000, _ => 40000 }, odds = force ? 500 : a.Stance switch { 0 => 1700, 1 => 1200, _ => 800 };
        foreach (var d in l)
        {
            if (!Idle(d) || d.Cohesion < rest || d.Supply < (a.Stance == 2 ? 300 : 450)) continue; int here = dist(d.Sector); foreach (var q in Map.Links[d.Sector])
            {
                if (!w.AtWar(c.Id, S.Control[q.To]) || q.Strait >= 0 && !w.Logistics.SeaOpen(q.Strait, c.Id)) continue; int t = dist(q.To); if (t == int.MaxValue) continue; bool on = goal.Length == 0 || t < here || t == here && a.Tight < 2 || a.Tight == 0 && t <= here + 1; if (!on) continue;
                if (!chances.TryGetValue(q.To, out var v)) chances[q.To] = v = []; v.Add(d);
            }
        }
        if (chances.Count == 0) return; var used = new HashSet<int>(); var far = new Dictionary<int, int>();
        foreach (var (s, v) in chances.OrderBy(x => foeAt.GetValueOrDefault(x.Key)).ThenBy(x => goal.Length == 0 ? 0 : dist(x.Key)).ThenBy(x => x.Key))
        {
            int r = Map.SectorRegion[s]; long foe = (long)foeAt.GetValueOrDefault(s) * (w.Rules.Terrains[(int)Map.SectorTerrain[s]].Cover + (S.Regions[r].Admin == S.Control[s] ? S.Regions[r].Eff(Bld.Fort) * 60 / 1000 : 0)) / 1000; long sum = 0; if (w.BattleAt.TryGetValue(s, out var b) && w.Allied(c.Id, b.Attacker)) foreach (int id in b.Att) sum += w.Land.Strength(w.DivById[id]);
            // attacks far from the own bases are weaker, so better odds are needed
            if (foe > 0 && S.Owner[s] != c.Id) { if (!far.TryGetValue(r, out int weak)) far[r] = weak = w.Land.Stretch(c.Id, r); foe = foe * 1000 / Math.Max(300, 1000 - weak); }
            var able = v.Where(d => !used.Contains(d.Id)).OrderByDescending(w.Land.Strength).ThenBy(d => d.Id).ToList(); if (able.Count == 0) continue; long want = foe * odds / 1000; if (foe > 0 && (sum + able.Sum(d => (long)w.Land.Strength(d) * (1000 + Math.Min(300, d.Plan)) / 1000)) < want) continue; int sent = 0;
            foreach (var d in able)
            {
                if (foe == 0 && sent > 0 || foe > 0 && sum > want * 3 / 2 && sent > 0) break;
                // a rigid army never leaves a place on the line empty in front of an enemy
                if (a.Tight == 2 && foe > 0 && !w.DivsAt[d.Sector].Any(x => x.Id != d.Id && w.Allied(c.Id, x.Country) && !used.Contains(x.Id) && x.Mode == DivMode.Hold) && Map.Links[d.Sector].Any(q => q.To != s && foeAt.GetValueOrDefault(q.To) > 0 && w.AtWar(c.Id, S.Control[q.To]))) continue;
                if (w.Land.Order(d, s, false, true) != "") continue; used.Add(d.Id); sent++; sum += w.Land.Strength(d); d.Post = s;
            }
        }
    }
    /// <summary>Troops that wait at their line for an attack prepare it; the advantage melts once it has begun.</summary>
    void Plan(Country c, Army a, BattlePlan p, List<Division> l, bool attack, bool go)
    {
        int cap = BonusCap(c, a), up = 3 * (1000 + (Leader(c, a)?.Planning ?? 0) * 50 + (Talents.Has(Leader(c, a), "organiser") ? 300 : 0) + (Natures.Has(Leader(c, a), "lineage") ? 50 : 0)) / 1000 * (a.Ability == "staff" && a.AbilityUntil > w.Hour ? 2 : 1); int sum = 0, at = 0; foreach (var d in l) { bool there = Idle(d) && (d.Post == d.Sector || p.Line.Contains(d.Sector)); if (there) at++; if (go) d.Plan = Math.Max(0, d.Plan - 1); else if (attack && there && d.Cohesion > 50000) d.Plan = d.Plan > cap ? d.Plan - 1 : Math.Min(cap, d.Plan + up); else if (d.Plan > 0) d.Plan = Math.Max(0, d.Plan - 1); sum += d.Plan; }
        p.Ready = l.Count == 0 ? 0 : attack ? sum * 1000 / l.Count / Math.Max(1, cap) : at * 1000 / l.Count; if (l.Count == 0) p.Note = "plan.no_units"; p.Ready = Math.Min(1000, p.Ready);
    }
    void Spear(Country c, Army a, BattlePlan p, List<Division> l, bool go)
    {
        int k = Array.FindIndex(p.Line, s => !w.Pass(c.Id, S.Control[s])); if (k < 0) { Finished(c, a, p); return; } int gate = p.Line[k]; var start = p.Line.Take(k).Reverse().Concat(Map.Links[gate].Where(q => q.Strait < 0 && w.Pass(c.Id, S.Control[q.To])).Select(q => q.To).OrderBy(x => x)).FirstOrDefault(-1); if (start < 0) { p.Note = "plan.cut"; return; }
        foreach (var d in l) { bool next = Map.Links[d.Sector].Any(q => q.To == gate); d.Post = next ? d.Sector : start; if (!next && Idle(d) && d.Cohesion > 25000 && d.Sector != start) { Go(d, start); if (d.Note != "") p.Note = d.Note; } }
        if (go) { if (!w.AtWar(c.Id, S.Control[gate])) p.Note = "plan.no_war"; else Attack(c, a, l, s => { int i = Array.IndexOf(p.Line, s); return s == gate ? 0 : i >= 0 && i < k || Map.Links[gate].Any(q => q.To == s) ? 1 : int.MaxValue; }, [gate]); } Plan(c, a, p, l, true, go);
    }
    /// <summary>Places worth a guard: 1 capital and cities, 2 ports, 4 coast, 8 airfields, 16 forts, 32 depots and railways.</summary>
    SortedDictionary<int, long> Places(int c, BattlePlan p)
    {
        var at = new SortedDictionary<int, long>(); void Add(int s, long v) { if (s >= 0 && w.Pass(c, S.Control[s])) at[s] = at.GetValueOrDefault(s) + v; } foreach (int r in p.Regions)
        {
            var d = Map.Regions[r]; var x = S.Regions[r]; if ((p.Guard & 1) != 0) Add(d.Center, r == S.Countries[c].Capital ? 400 : 100 + d.Pop / 4000); if ((p.Guard & 2) != 0 && d.PortZone >= 0) Add(d.PortSector, 120 + x.B[(int)Bld.Port] * 15); if ((p.Guard & 4) != 0) foreach (int s in d.Sectors) if (Map.Coastal(s)) Add(s, 60); if ((p.Guard & 8) != 0 && x.B[(int)Bld.Airfield] > 0) Add(d.Center, 60); if ((p.Guard & 16) != 0 && x.B[(int)Bld.Fort] > 0) Add(d.Center, 60); if ((p.Guard & 32) != 0 && x.B[(int)Bld.Railway] > 0) Add(d.Center, 40); if (x.Resistance > 150) Add(d.Center, x.Resistance / 3);
        }
        return at;
    }

    // ---------------------------------------------------------------- landings and drops
    /// <summary>Most divisions one landing may carry; amphibious equipment raises the number.</summary>
    public int LandingCap(int c) => 10 + Math.Max(0, w.M(c, Mod.Landing)) / 40;
    /// <summary>Days needed to prepare a landing of so many divisions.</summary>
    public int LandingDays(Country c, Army a, int n) => Math.Max(7, n * 7 * 1000 / (1000 + (Leader(c, a)?.Planning ?? 0) * 50) / (a.Ability == "landing" && a.AbilityUntil > w.Hour ? 2 : 1) * (Talents.Has(Leader(c, a), "invader") ? 7 : 10) / 10 * (Natures.Has(Leader(c, a), "gallipoli") ? 9 : 10) / 10);
    void Invade(Country c, Army a, BattlePlan p, List<Division> l, bool go)
    {
        int port = p.From, t = p.Line[0]; if (p.Sent) { if (S.Convoys.Any(v => v.Operation == p.Id)) { p.Note = "plan.at_sea"; return; } if (w.Pass(c.Id, S.Control[t])) Finished(c, a, p); else { p.Sent = false; p.Ready = 300; } return; }
        if (!w.Pass(c.Id, S.Regions[port].Admin)) { p.Note = "sea.no_port"; return; } if (l.Count == 0) { p.Note = "plan.no_units"; p.Ready = 0; return; } int there = 0; foreach (var d in l) { if (Map.SectorRegion[d.Sector] == port) { there++; if (!Idle(d) && d.Mode != DivMode.Rail) continue; } else if (Idle(d)) Go(d, Map.Regions[port].PortSector); }
        if (there < l.Count) { p.Note = "plan.gathering"; return; } p.Ready = Math.Min(1000, p.Ready + Math.Max(1, 1000 * Tick / (24 * LandingDays(c, a, l.Count)))); if (l.Count > LandingCap(c.Id)) { p.Note = "plan.too_many"; return; } if (p.Ready < 1000) { p.Note = "plan.preparing"; return; } if (!go) { p.Note = "plan.ready"; return; } if (!w.AtWar(c.Id, S.Control[t])) { p.Note = "plan.no_war"; return; }
        var e = w.Navy.CheckTransport(c, l, -1, t, out var path, out _); if (e.Count > 0) { p.Note = e[0].Key; return; } foreach (int z in path) { var x = S.Seas[z]; if (x.Control < 0 || !w.Allied(c.Id, x.Control) || x.ControlShare < 500) { p.Note = "plan.supremacy"; return; } }
        var r = w.Navy.Embark(c, l, -1, t, p.Id); if (r != "") p.Note = r; else { p.Sent = true; foreach (var d in l) d.Operation = -1; }
    }
    public static bool Airborne(Template t) => t.Line[(int)Bat.Airborne] * 2 >= t.Line.Sum() && t.Line.Sum() > 0;
    /// <summary>Transport planes needed for one division.</summary>
    public const int PlanesPerDivision = 40;
    void Jump(Country c, Army a, BattlePlan p, List<Division> l, bool go)
    {
        int field = p.From, t = p.Line[0], r = Map.SectorRegion[t]; if (!w.Pass(c.Id, S.Regions[field].Admin) || S.Regions[field].Eff(Bld.Airfield) < 300) { p.Note = "air.no_field"; return; } if (l.Count == 0) { p.Note = "plan.no_units"; p.Ready = 0; return; } int there = 0; foreach (var d in l) { if (Map.SectorRegion[d.Sector] == field) there++; else if (Idle(d)) Go(d, Map.Regions[field].Center); } if (there < l.Count) { p.Note = "plan.gathering"; return; }
        p.Ready = Math.Min(1000, p.Ready + 1000 * Tick / (24 * 7)); if (p.Ready < 1000) { p.Note = "plan.preparing"; return; } if (!go) { p.Note = "plan.ready"; return; } if (!w.AtWar(c.Id, S.Control[t])) { p.Note = "plan.no_war"; return; }
        int planes = 0; foreach (var x in S.Wings) if (x.Country == c.Id && x.Type == Good.TransportPlanes && x.Base == field && x.ArriveAt <= w.Hour) planes += x.Ready; bool gliders = w.Land.Runs(a, "gliders"); if (planes < l.Count * (gliders ? PlanesPerDivision / 2 : PlanesPerDivision)) { p.Note = "plan.planes"; return; } if (Map.DistRegions(field, r) > w.Air.Range(c.Id, Good.TransportPlanes) / 2) { p.Note = "air.range"; return; } var s = S.Regions[r]; if (s.AirSide >= 0 && w.AtWar(c.Id, s.AirSide) && s.AirCover > 250) { p.Note = "plan.air"; return; } if (w.Weather.Flying(s.Weather) < 400) { p.Note = "air.weather"; return; }
        int land = !Held(t) ? t : Map.Links[t].Where(q => q.Strait < 0 && w.AtWar(c.Id, S.Control[q.To]) && !Held(q.To)).Select(q => q.To).OrderBy(x => x).FirstOrDefault(-1); if (land < 0) { p.Note = "plan.guarded"; return; } bool Held(int x) => w.DivsAt[x].Any(d => w.AtWar(c.Id, d.Country));
        foreach (var d in l) { w.Land.Stop(d); w.Land.Casualties(c, d, d.Men * (20 + s.Eff(Bld.AntiAirDefence) / 100) / (gliders ? 2000 : 1000), null); w.MoveDivision(d, land); d.Cohesion = d.Cohesion * (gliders ? 8 : 6) / 10; d.Entrench = 0; d.Post = -1; } foreach (var d in l) w.Officers.Note(d, "drop", land); w.Land.Capture(land, c.Id); w.Log("army", 3, new("log.dropped", "$" + c.Tag, "#s" + land, l.Count), c.Id, land); Finished(c, a, p);
    }

    // ---------------------------------------------------------------- end of an order
    void Finished(Country c, Army a, BattlePlan p) { w.Log("army", 1, new("log.order_done", a.Name, "@planm." + p.Kind), c.Id, p.Line.Length > 0 ? p.Line[0] : -1, a.Id); Remove(c, a, p); }
    /// <summary>Orders that followed the removed one start where it started.</summary>
    public void Remove(Country c, Army a, BattlePlan p)
    {
        a.Plans.Remove(p); if (p.Kind == PlanKind.Front) a.Plans.RemoveAll(x => { if (x.Kind != PlanKind.Offensive || !Chained(a, x, p.Id)) return false; return true; }); else foreach (var x in a.Plans) if (x.Kind == PlanKind.Offensive && x.From == p.Id) x.From = p.From;
        var front = p.Kind == PlanKind.Spearhead ? a.Plans.Find(x => x.Id == p.From) : null; foreach (var d in S.Divisions) if (d.Order == p.Id) { d.Order = front?.Id ?? -1; d.Post = -1; }
    }
    static bool Chained(Army a, BattlePlan x, int root) { for (int i = 0; i < 30; i++) { if (x.From == root) return true; var up = a.Plans.Find(q => q.Id == x.From); if (up == null) return false; x = up; } return false; }

    // ---------------------------------------------------------------- commands
    /// <summary>Draws a new order. The result is an error key or an empty string.</summary>
    public string Add(Country c, Army a, PlanKind kind, short against, int from, int[] line, int[] regions, bool whole, int[] units, out int id)
    {
        id = -1; if (a.Plans.Count >= MaxPlans) return "plan.many"; if (line.Any(s => (uint)s >= Map.SectorCount) || regions.Any(r => (uint)r >= w.R) || line.Length > 400) return "cmd.value"; var p = new BattlePlan { Kind = kind, Against = against, From = from, Whole = whole, Since = w.Hour };
        switch (kind)
        {
            case PlanKind.Front: if (against < 0 || against >= w.N || against == c.Id || line.Length == 0) return "plan.no_border"; p.Line = whole ? Trace(c.Id, against, line) : Part(c.Id, against, line); p.From = -1; if (p.Line.Length == 0) return "plan.no_border"; break;
            case PlanKind.Offensive: { var f = a.Plans.Find(x => x.Id == from && x.Kind is PlanKind.Front or PlanKind.Offensive); f = f != null && f.Id == from ? f : null; if (f == null) return "plan.needs_front"; p.Against = f.Against; p.Line = Chain(line.Where(s => !w.Pass(c.Id, S.Control[s]))); if (p.Line.Length == 0) return "plan.enemy_land"; if (Distances(f.Line)[p.Line[0]] == int.MaxValue) return "order.no_path"; foreach (var x in a.Plans) if (x.Kind == PlanKind.Offensive && x.From == from) return "plan.has_goal"; break; }
            case PlanKind.Spearhead: { var path = line.Distinct().ToList(); while (path.Count > 0 && w.Pass(c.Id, S.Control[path[0]]) && path.Count > 1 && w.Pass(c.Id, S.Control[path[1]])) path.RemoveAt(0); if (path.All(s => w.Pass(c.Id, S.Control[s]))) return "plan.enemy_land"; for (int i = 0; i + 1 < path.Count; i++) if (!Map.Links[path[i]].Any(q => q.To == path[i + 1])) return "plan.gap"; p.Line = [.. path]; p.Against = S.Control[path.First(s => !w.Pass(c.Id, S.Control[s]))]; if (a.Plans.All(x => x.Id != from)) p.From = -1; break; }
            case PlanKind.Fallback: p.Line = Chain(line.Where(s => w.Pass(c.Id, S.Control[s]))); if (p.Line.Length == 0) return "plan.own_land"; p.From = -1; break;
            case PlanKind.Area: if (a.Plans.Any(x => x.Kind != PlanKind.Area)) return "plan.area_only"; p.Regions = [.. regions.Distinct().Where(r => w.Pass(c.Id, S.Regions[r].Admin)).OrderBy(r => r)]; if (p.Regions.Length == 0) return "plan.own_land"; p.From = -1; break;
            case PlanKind.Invasion: if ((uint)from >= w.R || Map.Regions[from].PortZone < 0 || S.Regions[from].Admin != c.Id && !w.Pass(c.Id, S.Regions[from].Admin)) return "sea.no_port"; p.Line = [.. line.Take(1)]; if (p.Line.Length == 0 || !Map.Coastal(p.Line[0])) return "sea.no_coast"; if (w.Pass(c.Id, S.Control[p.Line[0]])) return "plan.enemy_land"; p.Against = S.Control[p.Line[0]]; if (w.Navy.SeaPath(c.Id, Map.Regions[from].PortZone, Map.SectorZones[p.Line[0]][0]).Length == 0) return "navy.no_path"; break;
            case PlanKind.Paradrop: if ((uint)from >= w.R || S.Regions[from].B[(int)Bld.Airfield] == 0 || !w.Pass(c.Id, S.Regions[from].Admin)) return "air.no_field"; p.Line = [.. line.Take(1)]; if (p.Line.Length == 0 || w.Pass(c.Id, S.Control[p.Line[0]])) return "plan.enemy_land"; p.Against = S.Control[p.Line[0]]; break;
            default: return "cmd.value";
        }
        if (kind != PlanKind.Area && a.Plans.Any(x => x.Kind == PlanKind.Area)) return "plan.area_only"; p.Id = id = w.Id(); if (c.HumanControlled && kind is (PlanKind.Offensive or PlanKind.Spearhead or PlanKind.Invasion or PlanKind.Paradrop)) p.Title = w.Officers.Title(c, id); a.Plans.Add(p);
        // chosen divisions belong to the new order; without a choice those that have none yet
        if (kind != PlanKind.Offensive) { var all = UnitsOf(c, a); var pick = all.Where(d => units.Contains(d.Id)).ToList(); bool some = pick.Count > 0 && pick.Count < all.Count; if (!some) pick = kind switch { PlanKind.Paradrop => all.Where(d => Airborne(w.TemplateIndex[c.Id][d.Template])).ToList(), PlanKind.Invasion => all.Where(d => d.Order < 0).Take(LandingCap(c.Id)).ToList(), PlanKind.Spearhead => all.Where(d => w.Land.Stats(d).Mobile) is var q && q.Any() ? q.ToList() : all.Where(d => d.Order < 0 || d.Order == from).Take(Math.Max(1, all.Count / 4)).ToList(), PlanKind.Fallback when a.Plans.Any(x => x.Kind == PlanKind.Front) => [], _ => all.Where(d => d.Order < 0).ToList() }; Assign(c, pick, p); }
        return "";
    }
    public int Assign(Country c, List<Division> l, BattlePlan? p) { int n = 0; if (p?.Kind == PlanKind.Offensive) { var a = c.Armies.Find(x => x.Plans.Contains(p)); for (int i = 0; i < 30 && p is { Kind: PlanKind.Offensive }; i++) { int f = p.From; p = a?.Plans.Find(x => x.Id == f); } } foreach (var d in l) { if (p is { Kind: PlanKind.Paradrop } && !Airborne(w.TemplateIndex[c.Id][d.Template])) continue; d.Order = p?.Id ?? -1; d.Post = -1; d.Manual = false; n++; } return n; }

    // ---------------------------------------------------------------- generals
    public static int LevelOf(Commander m) => m.Level > 0 ? m.Level : Math.Clamp((m.Mobile + m.Defence + m.Planning + m.Logistics - 4) / 4 + 1, 1, 9);
    public static int NextLevel(Commander m) => 60 * LevelOf(m) * (LevelOf(m) + 1) / 2 + 400;
    /// <summary>Every battle teaches; a new level adds three points spread by the character of the person.</summary>
    static void Learn(Commander m)
    {
        if (m.Level == 0) m.Level = LevelOf(m); if (m.Level >= 9 || m.Experience < NextLevel(m)) return; m.Experience -= NextLevel(m) - 400; m.Level++; var h = new Rng(StableHash.Of(m.Name + "|" + m.Level)); /* the character decides where one of the three points goes */ int[] way = Natures.Has(m, "attacker") ? [0, 2] : Natures.Has(m, "stubborn") ? [1, 3] : []; for (int i = 0; i < 3; i++) switch (i == 0 && way.Length > 0 ? way[h.Next(2)] : h.Next(6)) { case 0: m.Mobile = Math.Min(10, m.Mobile + 1); break; case 1: m.Defence = Math.Min(10, m.Defence + 1); break; case 2: m.Planning = Math.Min(10, m.Planning + 1); break; case 3: m.Logistics = Math.Min(10, m.Logistics + 1); break; case 4: m.Organisation = Math.Min(10, m.Organisation + 1); break; default: m.Coordination = Math.Min(10, m.Coordination + 1); break; }
    }
    public static long HireCost(Country c) => Math.Min(80, 5 + 5 * c.Hired) * 1000L; public const long PromoteCost = 30000;
    public static long AbilityCost(string a) => a switch { "staff" => 25000, "force" => 40000, "stand" => 40000, "probe" => 20000, "siege" => 40000, "bridges" => 25000, "supplies" => 30000, "gliders" => 30000, "landing" => 25000, _ => 0 };
    /// <summary>Special orders in the order of the bar, with the trait of the general that opens them.</summary>
    public static readonly (string Id, string Icon, string Talent)[] Abilities = [("staff", "map", ""), ("force", "sword", ""), ("stand", "shield", ""), ("probe", "eye", "infantry"), ("siege", "shell", "siege"), ("bridges", "bridge", "engineer"), ("supplies", "truck", "quarter"), ("gliders", "paradrop", "commando"), ("landing", "invasion", "invader")];
    public string Closed(Country c, Army a, string ability) { foreach (var x in Abilities) if (x.Id == ability) return x.Talent == "" || Talents.Has(Leader(c, a), x.Talent) ? "" : "ability.closed"; return "cmd.value"; }
    /// <summary>Price of a special order of this army; a general with a good staff pays less.</summary>
    public long AbilityCost(Country c, Army a, string ability) => AbilityCost(ability) * (Talents.Has(Leader(c, a), "staff") ? 7 : 10) / 10 * (Natures.Has(Leader(c, a), "civil_war") ? 8 : 10) / 10;
    public string Teach(Commander m, string id) { if (Talents.Find(id) is not { } t) return "cmd.value"; string no = Talents.Locked(m, t); if (no == "") m.Talents.Add(id); return no; }
    public string Hire(Country c, string branch, out int id)
    {
        id = -1; if (branch is not ("land" or "sea")) return "cmd.value"; if (branch == "land" && w.Officers.Best(c) is { } first) return w.Officers.Promote(c, first, out id); long cost = HireCost(c); if (c.Command < cost) return "err.command"; if (c.Commanders.Count >= 200) return "army.many"; var pool = w.Content.Names[w.Content.ByTag[c.Tag].Names]; var rng = new Rng(StableHash.Of(c.Tag + "|hire|" + c.Hired)); string name = ""; for (int k = 0; k < 40; k++) { name = pool.First[rng.Next(pool.First.Length)] + " " + pool.Last[rng.Next(pool.Last.Length)]; if (c.Commanders.All(m => m.Name != name)) break; }
        c.Command -= cost; c.Hired++; int Roll() => 1 + rng.Next(4); id = w.Id(); c.Commanders.Add(new Commander { Id = id, Name = name, Fictional = true, Rank = 1, Organisation = Roll(), Coordination = Roll(), Defence = Roll(), Mobile = Roll(), Logistics = Roll(), Planning = Roll(), Specialty = (Terrain)rng.Next(10), Branch = branch, Level = 1, Natures = Natures.Draw(c.Tag, branch, rng) }); return "";
    }
    public string Promote(Country c, Commander m) { if (m.Branch != "land" || m.Marshal) return "army.no_commander"; if (c.Command < Natures.PromoteCost(m)) return "err.command"; c.Command -= Natures.PromoteCost(m); m.Marshal = true; m.Level = Math.Max(1, LevelOf(m) - 1); m.Rank = 3; return ""; }
    public string Order(Country c, Army a, string ability) { if (a.Commander < 0) return "army.no_leader"; long cost = AbilityCost(c, a, ability); if (cost == 0) return "cmd.value"; if (Closed(c, a, ability) is { Length: > 0 } no) return no; if (a.AbilityUntil > w.Hour) return "army.ability_runs"; if (c.Command < cost) return "err.command"; c.Command -= cost; a.Ability = ability; a.AbilityUntil = w.Hour + 24 * 7; return ""; }

    // ---------------------------------------------------------------- once a day
    public void Daily(Country c)
    {
        c.Command = Math.Min(PowerCap, c.Command + 350 + (w.AnyWar(c.Id) ? 150 : 0) + Math.Max(0, w.M(c.Id, Mod.Planning))); foreach (var m in c.Commanders) Learn(m); foreach (var a in c.Armies) if (a.Ability != "" && a.AbilityUntil <= w.Hour) a.Ability = "";
        if (!c.HumanControlled) return; Exercise(c); Recruit(c);
    }
    /// <summary>Exercise: experience for worn equipment and fuel, the troops are not ready to fight meanwhile.</summary>
    void Exercise(Country c)
    {
        var by = c.Armies.Where(a => a.Exercise > 0).ToDictionary(a => a.Id); int busy = 0; var left = new HashSet<int>(); foreach (var d in S.Divisions)
        {
            if (d.Country != c.Id) continue; Army? a = null; bool on = d.Army >= 0 && by.TryGetValue(d.Army, out a) && Idle(d) && d.Supply > 500 && w.Hour - d.LastFight > 72; if (on && a!.Exercise == 2 && d.Exp >= 250 && d.Training >= 800) on = false; d.Drill = on; if (!on) continue; if (a!.Exercise == 2) left.Add(a.Id); busy++;
            d.Cohesion = Math.Min(d.Cohesion, 20000); if (d.Exp < 300) d.Exp += 3; if (d.Training < 850) d.Training += 5; d.Condition = Math.Max(500, d.Condition - 9); d.Store[2] = Math.Max(0, d.Store[2]); if ((w.Day + d.Id) % 4 == 0 && d.Eq[0] > 20) { int n = 1 + d.Eq[0] / 400; d.Eq[0] -= n; w.Lose(c.Id, Good.SmallArms, n * 1000L); }
        }
        if (busy > 0) { int gain = w.Day % 5 == 0 ? 1 + busy / 12 : 0; c.LandExp += gain; c.ArmyExp = Math.Min(LandSystem.ExpCap, c.ArmyExp + gain * 10); foreach (var a in by.Values) if (a.Exercise == 2 && !left.Contains(a.Id)) { a.Exercise = 0; w.Log("army", 1, new("log.exercise_done", a.Name), c.Id, -1, a.Id); } }
    }
    /// <summary>Every line keeps the chosen number of divisions in training while men and orders last. Finished ones go to their place and join the army.</summary>
    void Recruit(Country c)
    {
        foreach (var q in c.Recruiting.OrderByDescending(q => q.Priority).ToArray())
        {
            var t = c.Templates.Find(x => x.Id == q.Template); if (t == null) { c.Recruiting.Remove(q); continue; } int run = 0; foreach (var d in S.Divisions) if (d.Batch == q.Id && d.Mode == DivMode.Training) run++; q.Note = ""; if (S.Regions[q.Region].Admin != c.Id) { q.Note = "re.lost_place"; continue; }
            while (q.Count != 0 && run < q.Parallel) { var d = w.Land.Raise(c, q.Template, q.Region, w.Commands.DivisionName(c, t)); if (d == null) { q.Note = w.Land.SpecialOver(c, t) ? "train.special" : "train.men"; break; } d.Batch = q.Id; d.Army = q.Army; run++; if (q.Count > 0) q.Count--; } if (q.Count == 0 && run == 0) c.Recruiting.Remove(q);
        }
    }
}
