using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Economy;

/// <summary>
/// One transport network shared by civilians, industry, trade and armies. Nodes are regions and naval zones;
/// each land and port edge has a daily capacity that shipments reserve for the day they pass it.
/// </summary>
public sealed class LogisticsSystem(WorldSim w)
{
    const int G = WorldRules.G; const int Days = WorldSim.LoadDays;
    WorldState S => w.S; MapDef Map => w.Map;
    public sealed record Shortage(int Region, Good Good, Cat Cat, long Missing, string Why);
    /// <summary>Last dispatch problems per country; explanation data, recomputed every day.</summary>
    public SortedDictionary<int, List<Shortage>> Shortages => S.Shortages;
    public SortedDictionary<int, long> MissingMerchants => S.MissingMerchants;

    // ---------------------------------------------------------------- capacity
    public int NodeRegion(int node) => node < w.R ? node : -1;
    public long Capacity(Edge e)
    {
        if (e.Kind == EdgeKind.Sea) return long.MaxValue / 4; long c;
        if (e.Kind == EdgeKind.Port) { var r = S.Regions[e.A]; c = r.Eff(Bld.Port) * (long)w.Val("port_capacity") * (1000 + w.M(r.Admin, Mod.Transport) / 2) / 1000; return c * (1000 - Math.Min(800, r.Interdiction)) / 1000; }
        return Land(e, Half(S.Regions[e.A]), Half(S.Regions[e.B]));
    }
    long Land(Edge e, long a, long b) => Math.Min(a, b) * (1000 - S.EdgeDamage[e.Id]) / 1000 * (700 + Math.Min(5, e.Border) * 60) / 1000;
    // values that stay the same during one search
    readonly long[] half = new long[w.R]; readonly int[] halfOf = new int[w.R], openOf = new int[w.Map.Nodes]; readonly bool[] open = new bool[w.Map.Nodes]; int search;
    long HalfNow(int r) { if (halfOf[r] != search) { halfOf[r] = search; half[r] = Half(S.Regions[r]); } return half[r]; }
    bool OpenNow(int node, int c, int c2) { if (openOf[node] != search) { openOf[node] = search; open[node] = NodeOpen(node, c, c2); } return open[node]; }
    long Half(RegionState r)
    {
        long c = r.Eff(Bld.Railway) * (long)w.Val("rail_capacity") + r.Eff(Bld.Road) * (long)w.Val("road_capacity") + r.Eff(Bld.LogisticsHub) * (long)w.Val("hub_capacity") + 2000; int wx = r.Weather switch { World.Weather.Snow => 850, World.Weather.Frost => 900, World.Weather.Mud => 900, World.Weather.Flood => 500, World.Weather.HeavyRain => 950, _ => 1000 };
        return c * wx / 1000 * (1000 - r.Dmg[(int)Bld.Bridge] / 2) / 1000 * (1000 + w.M(r.Admin, Mod.Transport)) / 1000 * (1000 - Math.Min(800, r.Interdiction) - r.Resistance / 4) / 1000;
    }
    public int LoadOn(int edge, long day) => S.Load[day % Days][edge];
    public void NewDay() { Array.Clear(S.Load[(w.Day + Days - 1) % Days]); foreach (var r in S.Regions) { r.Interdiction = r.Interdiction * 6 / 10; } }
    public int EdgeHours(Edge e, int country) => e.Kind switch { EdgeKind.Sea => 1 + e.Km / 22, EdgeKind.Port => 14 + e.Km / 25, _ => 3 + e.Km * 10 / (90 + 25 * Math.Min(8, (S.Regions[e.A].Eff(Bld.Railway) + S.Regions[e.B].Eff(Bld.Railway)) / 2000)) };

    public bool GateOpen(string gate, int c) { if (gate == "" || !w.Gates.TryGetValue(gate, out int r)) return true; int a = S.Regions[r].Admin; return a < 0 || !w.AtWar(c, a); }
    public bool SeaOpen(int z, int c) { var s = S.Seas[z]; return s.Control < 0 || s.ControlShare < 650 || !w.AtWar(c, s.Control); }
    bool NodeOpen(int node, int c, int c2) { if (node >= w.R) return SeaOpen(node - w.R, c); int a = S.Regions[node].Admin; return a == c || a == c2 || w.Pass(c, a) || Transit(c, a) || c2 >= 0 && c2 != c && Commercial(c, a) && Commercial(c2, a); }
    /// <summary>Foreign trade may cross a third state at peace without a treaty unless relations are openly hostile; own cargo needs a transit agreement.</summary>
    bool Commercial(int c, int a) => a >= 0 && !w.AtWar(c, a) && w.Opinion(a, c) > -350;
    readonly HashSet<int> transit = []; long transitVersion = -1;
    public bool Transit(int c, int a) { if (transitVersion != w.MapVersion) { transitVersion = w.MapVersion; transit.Clear(); foreach (var t in S.Treaties) if (t.Active && t.Kind == TreatyKind.Transit) transit.Add(t.A * w.N + t.B); } return transit.Contains(c * w.N + a); }

    // ---------------------------------------------------------------- routes
    public sealed class Tree { public int Root; public int[] Prev = []; public int[] Cost = []; }
    readonly PriorityQueue<int, long> pq = new(); readonly Stack<Tree> pool = new();
    /// <summary>Quickest routes from every node to the root over territory open to the country (Dijkstra, ties by node id).</summary>
    /// <param name="owner">Stop when the way from every region of this state is known.</param><param name="from">Stop when the way from this region is known.</param>
    public Tree Routes(int root, int c, int partner = -1, int limit = int.MaxValue, int owner = -1, int from = -1)
    {
        int left = owner >= 0 ? w.RegionsOf[owner].Count : -1;
        var t = pool.Count > 0 ? pool.Pop() : new Tree { Prev = new int[Map.Nodes], Cost = new int[Map.Nodes] }; t.Root = root; Array.Fill(t.Cost, int.MaxValue); Array.Fill(t.Prev, -1); pq.Clear(); search++; t.Cost[root] = 0; pq.Enqueue(root, root);
        while (pq.TryDequeue(out int n, out long pr))
        {
            int d = (int)(pr / 4096); if (d > t.Cost[n]) continue; if (d > limit || n == from) break; if (left > 0 && n < w.R && S.Regions[n].Admin == owner && --left == 0) break;
            foreach (int ei in Map.NodeEdges[n])
            {
                var e = Map.Edges[ei]; int q = e.A == n ? e.B : e.A; if (t.Cost[q] <= d || !OpenNow(q, c, partner)) continue; if (e.Kind == EdgeKind.Sea && !GateOpen(e.Gate, c)) continue;
                int h = EdgeHours(e, c); if (e.Kind != EdgeKind.Sea) { long cap = e.Kind == EdgeKind.Port ? Capacity(e) : Land(e, HalfNow(e.A), HalfNow(e.B)); long free = cap - LoadOn(ei, w.Day + (d + h) / 24); if (cap < 300) continue; if (free < cap / 12) h += 96; else if (free < cap / 3) h += 16; } else if (q >= w.R && S.Seas[q - w.R].Storm > 680) h = h * 3 / 2;
                int nd = d + h; if (nd < t.Cost[q]) { t.Cost[q] = nd; t.Prev[q] = ei; pq.Enqueue(q, nd * 4096L + q); }
            }
        }
        return t;
    }
    public void Release(Tree t) { if (pool.Count < 64) pool.Push(t); }
    /// <summary>Node path from a source to the root of the tree.</summary>
    public int[] PathFrom(Tree t, int from) { if (t.Cost[from] == int.MaxValue) return []; var l = new List<int> { from }; int n = from; while (n != t.Root) { var e = Map.Edges[t.Prev[n]]; n = e.A == n ? e.B : e.A; l.Add(n); if (l.Count > Map.Nodes) return []; } return [.. l]; }
    public int EdgeBetween(int a, int b) { foreach (int e in Map.NodeEdges[a]) if (Map.Edges[e].A == b || Map.Edges[e].B == b) return e; return -1; }
    /// <summary>Free capacity of the narrowest place on the way on the days the cargo passes it.</summary>
    public long Bottleneck(int[] path, int c, out int edge) { long best = long.MaxValue; edge = -1; int h = 0; for (int i = 0; i + 1 < path.Length; i++) { int e = EdgeBetween(path[i], path[i + 1]); var x = Map.Edges[e]; h += EdgeHours(x, c); if (x.Kind == EdgeKind.Sea) continue; long f = Capacity(x) - LoadOn(e, w.Day + Math.Min(Days - 2, h / 24)); if (f < best) { best = f; edge = e; } } return Math.Max(0, best); }

    // ---------------------------------------------------------------- vehicles and ships
    public long TrainsOwned(int c) => w.National(c, Good.Trains) / 1000;
    long MerchantsFree(Country c) => c.Merchants - c.MerchantsBusy;
    /// <summary>
    /// Creates a shipment. Goods leave the stock, capacity is reserved for each day of the journey, ships and trains are taken from the pool.
    /// </summary>
    public Shipment? Send(Country payer, Good g, long amount, int[] path, Cat cat, int promise = -1, int trade = -1, Country? shipping = null)
    {
        if (path.Length < 2 || amount <= 0) return null; shipping ??= payer; int weight = w.Rules.Goods[(int)g].Weight; long free = Bottleneck(path, payer.Id, out _); if (cat == Cat.Military) free = free * (1000 - Math.Clamp(payer.CivilShare, 0, 900)) / 1000; amount = Math.Min(amount, Math.Min(free / weight, w.Stock(path[0], g))); bool equip = g >= Good.SmallArms; if (equip) amount -= amount % 1000; if (amount < (equip ? 1000 : 50)) return null;
        bool sea = false; int seaHours = 0; for (int i = 0; i + 1 < path.Length; i++) if (path[i] >= w.R || path[i + 1] >= w.R) { sea = true; seaHours += EdgeHours(Map.Edges[EdgeBetween(path[i], path[i + 1])], payer.Id); }
        long ships = 0; if (sea) { long per = w.Val("merchant_capacity") * 1000L; ships = (amount * weight + per * 2 / 3) / per; long have = MerchantsFree(shipping); if (have < ships) { MissingMerchants[shipping.Id] = MissingMerchants.GetValueOrDefault(shipping.Id) + ships - have; if (have <= 0) return null; ships = have; amount = Math.Min(amount, have * per / weight); if (equip) amount -= amount % 1000; if (amount <= 0) return null; } shipping.MerchantsBusy += ships; }
        long trains = 0; if (!sea || path.Length > 4) { long per = w.Val("train_capacity") * 1000L; trains = (amount * weight + per * 2 / 3) / per; long have = Math.Max(0, TrainsOwned(payer.Id) - payer.TrainsBusy); if (have < trains) { trains = have; long can = (have * per + per / 3) / weight; if (can < amount) { amount = can; if (equip) amount -= amount % 1000; if (amount <= 0) { shipping.MerchantsBusy -= ships; return null; } } } payer.TrainsBusy += trains; }
        ref long st = ref w.Stock(path[0], g); st -= amount; int h = 0; for (int i = 0; i + 1 < path.Length; i++) { int e = EdgeBetween(path[i], path[i + 1]); var x = Map.Edges[e]; h += EdgeHours(x, payer.Id); if (x.Kind != EdgeKind.Sea) S.Load[(w.Day + Math.Min(Days - 2, h / 24)) % Days][e] += (int)(amount * weight); }
        var s = new Shipment { Id = w.Id(), Country = payer.Id, Payer = shipping.Id, Good = g, Amount = amount, Cat = cat, From = path[0], To = path[^1], Path = path, NextHour = w.Hour + EdgeHours(Map.Edges[EdgeBetween(path[0], path[1])], payer.Id), Promise = promise, Trade = trade, Sent = w.Hour, Ships = ships, Trains = trains };
        S.Shipments.Add(s); w.Incoming[s.To * G + (int)g] += amount; w.Schedule(s); return s;
    }
    bool sweep;
    public void MoveShipments()
    {
        while (w.Due.Count > 0) { var f = w.Due.First(); if (f.Key > w.Hour) break; w.Due.Remove(f.Key); f.Value.Sort((x, y) => x.Id.CompareTo(y.Id)); foreach (var s in f.Value) Advance(s); }
        if (sweep) { S.Shipments.RemoveAll(s => s.Amount < 0); sweep = false; }
    }
    void End(Shipment s) { var c = S.Countries[s.Payer]; c.MerchantsBusy = Math.Max(0, c.MerchantsBusy - s.Ships); var p = S.Countries[s.Country]; p.TrainsBusy = Math.Max(0, p.TrainsBusy - s.Trains); s.Amount = -1; sweep = true; }
    void Advance(Shipment s)
    {
        if (s.State == ShipState.Returning) { End(s); return; }
        int next = s.Path[s.Step + 1]; var c = S.Countries[s.Country]; int e = EdgeBetween(s.Path[s.Step], next); bool open = NodeOpen(next, s.Country, S.Regions[s.To].Admin) && (Map.Edges[e].Kind == EdgeKind.Sea || Capacity(Map.Edges[e]) >= 300) && GateOpen(Map.Edges[e].Gate, s.Country);
        if (!open)
        {
            // the cargo stays in the last reachable node, tries another route, then goes back to stock
            s.State = ShipState.Waiting; s.Delay += 12; s.Why = "ship.route_cut"; int here = s.Path[s.Step]; var t = Routes(s.To, s.Country, S.Regions[s.To].Admin); var p = PathFrom(t, here); Release(t);
            if (p.Length >= 2) { s.Path = p; s.Step = 0; s.State = ShipState.Moving; s.Why = "ship.rerouted"; s.NextHour = w.Hour + EdgeHours(Map.Edges[EdgeBetween(p[0], p[1])], s.Country); w.Schedule(s); return; }
            if (s.Delay >= 120 && here < w.R) { w.Incoming[s.To * G + (int)s.Good] -= s.Amount; s.To = here; w.Incoming[here * G + (int)s.Good] += s.Amount; Deliver(s, here, true); return; }
            if (s.Delay >= 360) { w.Incoming[s.To * G + (int)s.Good] -= s.Amount; w.Lose(s.Country, s.Good, s.Amount); w.Log("transport", 2, new("log.cargo_lost", "@good." + s.Good, Q(s.Amount)), s.Country); End(s); return; }
            s.NextHour = w.Hour + 12; w.Schedule(s); return;
        }
        s.State = ShipState.Moving; s.Step++;
        if (next >= w.R) { long lost = w.Navy.ConvoyRisk(s, next - w.R); if (lost > 0) { w.Incoming[s.To * G + (int)s.Good] -= lost; s.Amount -= lost; w.Lose(s.Country, s.Good, lost); if (s.Amount <= 0) { End(s); return; } } }
        if (s.Step == s.Path.Length - 1) { Deliver(s, next, false); return; }
        s.NextHour = w.Hour + EdgeHours(Map.Edges[EdgeBetween(s.Path[s.Step], s.Path[s.Step + 1])], s.Country); w.Schedule(s);
    }
    void Deliver(Shipment s, int region, bool returned)
    {
        w.Stock(region, s.Good) += s.Amount; w.Incoming[region * G + (int)s.Good] -= s.Amount; var c = S.Countries[s.Country];
        if (!returned) { if (s.Promise >= 0) w.Promises.OnDelivered(s); if (s.Trade >= 0) w.Diplomacy.OnTradeDelivered(s, region); }
        s.State = ShipState.Returning; s.Amount = 0; s.NextHour = w.Hour + Math.Max(4, (w.Hour - s.Sent) * 7 / 10); w.Schedule(s); _ = c;
    }
    public static string Q(long milli) => (milli / 1000.0).ToString(Math.Abs(milli) >= 100000 ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture);

    // ---------------------------------------------------------------- daily dispatch of one state
    public struct Demand { public int Region; public Good Good; public Cat Cat; public long Target, Missing; public int Cover; public int Promise; }
    long[] target = [], free = [], avail = []; readonly List<Demand> demands = [];
    /// <summary>Stock every region should hold, by category. Also used by the planner screens and by the AI to find imports.</summary>
    public List<Demand> Demands(Country c)
    {
        demands.Clear(); var eco = w.Economy; if (eco.Use.Length == 0) return demands; var regs = w.RegionsOf[c.Id]; int days = Math.Clamp(c.ReserveDays / 2, 6, 30);
        foreach (int r in regs)
        {
            int b = r * G; int lead = Math.Clamp((Map.DistRegions(r, c.Capital) - 1500) / 250, 0, 30); /* goods for distant regions are ordered for the length of the voyage as well */ void Add(Good g, Cat cat, long t) { if (t > 0 && t < 150 && g < Good.Munitions) t = 150; /* the smallest useful lot */ if (t > 30) demands.Add(new() { Region = r, Good = g, Cat = cat, Target = t }); }
            Add(Good.Food, Cat.Food, eco.Use[b + (int)Good.Food] * days); Add(Good.Consumer, Cat.Food, eco.Use[b + (int)Good.Consumer] * (days / 2 + lead));
            foreach (var g in Industrial) Add(g, Cat.Industry, eco.Use[b + (int)g] * days);
            Add(Good.Uniforms, Cat.Military, eco.Use[b + (int)Good.Uniforms] * days); if (c.CivilShare > 0) Add(Good.SpareParts, Cat.Humanitarian, eco.Use[b + (int)Good.SpareParts] * (days + lead));
        }
        foreach (var p in S.Projects) if (p.Country == c.Id && !p.Paused && S.Regions[p.Region].Admin == c.Id) { for (int g = 0; g < 3; g++) { long q = eco.ProjectWant(p, g); if (q > 0) demands.Add(new() { Region = p.Region, Good = g == 0 ? Good.Materials : g == 1 ? Good.Steel : Good.Components, Cat = Cat.Construction, Target = Math.Min(q, p.Total[g] * p.Crews * 900 / Math.Max(1, p.Need) + 500) }); } }
        if (w.Land.Requests.TryGetValue(c.Id, out var rq)) foreach (var (k, m) in rq) if (m > 30) demands.Add(new() { Region = k / G, Good = (Good)(k % G), Cat = Cat.Military, Target = m });
        w.Promises.AddDemands(c, demands); return demands;
    }
    public static readonly Good[] Industrial = [Good.Coal, Good.Iron, Good.Steel, Good.Oil, Good.Aluminium, Good.Copper, Good.Rubber, Good.Timber, Good.Components];

    public void Dispatch(Country c)
    {
        var regs = w.RegionsOf[c.Id]; if (regs.Count == 0) return; if (target.Length == 0) { target = new long[w.R * G]; free = new long[w.R * G]; avail = new long[w.R * G]; }
        var short_ = Shortages[c.Id] = []; MissingMerchants[c.Id] = 0; var dem = Demands(c); Array.Clear(c.Need);
        foreach (int r in regs) for (int g = 0; g < G; g++) { int i = r * G + g; target[i] = 0; avail[i] = S.Stock[i] + w.Incoming[i]; c.Need[g] += w.Economy.Use[i]; }
        for (int i = 0; i < dem.Count; i++) if (S.Regions[dem[i].Region].Admin != c.Id) { int k = dem[i].Region * G + (int)dem[i].Good; target[k] = 0; avail[k] = Math.Max(0, S.Stock[k] + w.Incoming[k] - w.Economy.Use[k] * 5); }
        for (int i = 0; i < dem.Count; i++) target[dem[i].Region * G + (int)dem[i].Good] += dem[i].Target;
        foreach (int r in regs) for (int g = 0; g < G; g++) { int i = r * G + g; free[i] = Math.Max(0, S.Stock[i] - target[i]); }
        var trees = new Dictionary<int, Tree>(); var order = Enumerable.Range(0, (int)Cat.Count).OrderBy(k => Array.IndexOf(c.Priority, k)).ToArray();
        foreach (int cat in order)
        {
            var list = new List<Demand>(); for (int i = 0; i < dem.Count; i++) { var d = dem[i]; if ((int)d.Cat != cat) continue; int k = d.Region * G + (int)d.Good; long take = d.Promise > 0 ? 0 : Math.Min(Math.Max(0, avail[k]), d.Target); avail[k] -= take; d.Missing = d.Target - take; d.Cover = (int)(take * 1000 / d.Target); if (d.Missing * 8 > d.Target || d.Good >= Good.SmallArms && d.Missing >= 1000 || d.Promise > 0) list.Add(d); }
            list.Sort((a, b) => a.Cover != b.Cover ? a.Cover.CompareTo(b.Cover) : a.Region != b.Region ? a.Region.CompareTo(b.Region) : a.Good.CompareTo(b.Good));
            foreach (var d in list)
            {
                long miss = d.Missing; string why = "short.no_stock";
                for (int attempt = 0; attempt < 3 && miss > 50; attempt++)
                {
                    long least = d.Good >= Good.SmallArms ? 1000 : 60; bool some = false; foreach (int r in regs) if (r != d.Region && (d.Promise > 0 ? Pledge(r, d.Good) : free[r * G + (int)d.Good]) >= least) { some = true; break; } if (!some) { why = "short.no_stock"; break; } // nothing to send, no need to look for a way
                    if (!trees.TryGetValue(d.Region, out var t)) { t = Routes(d.Region, c.Id, owner: c.Id); trees[d.Region] = t; }
                    int best = -1; int bc = int.MaxValue; long any = 0; foreach (int r in regs) { long f = d.Promise > 0 ? Pledge(r, d.Good) : free[r * G + (int)d.Good]; if (f < least || r == d.Region) continue; any += f; int k = t.Cost[r]; if (k < bc) { bc = k; best = r; } }
                    if (best < 0) { why = any > 0 ? "short.no_route" : "short.no_stock"; break; }
                    var path = PathFrom(t, best); long can = Math.Min(miss, d.Promise > 0 ? Pledge(best, d.Good) : free[best * G + (int)d.Good]); var s = Send(c, d.Good, can, path, d.Cat, d.Promise > 0 ? d.Promise : -1);
                    if (s == null) { why = MissingMerchants[c.Id] > 0 && path.Any(n => n >= w.R) ? "short.no_ships" : TrainsOwned(c.Id) <= c.TrainsBusy ? "short.no_trains" : "short.capacity"; Release(t); trees.Remove(d.Region); free[best * G + (int)d.Good] = attempt == 0 ? free[best * G + (int)d.Good] : 0; if (attempt == 1) break; continue; }
                    free[best * G + (int)d.Good] -= s.Amount; miss -= s.Amount; if (s.Amount < can) why = "short.capacity";
                }
                if (miss * 3 > d.Target && short_.Count < 400) short_.Add(new(d.Region, d.Good, d.Cat, miss, why));
            }
        }
        foreach (var t in trees.Values) Release(t);
        w.Diplomacy.SendTrade(c);
    }
    /// <summary>A public commitment may reach into regional reserves, only four days of local use stay untouched.</summary>
    long Pledge(int r, Good g) => Math.Max(0, S.Stock[r * G + (int)g] - w.Economy.Use[r * G + (int)g] * 4);
    /// <summary>Goods the state could sell: stock above its own targets and a national reserve.</summary>
    public long Spare(Country c, Good g) { long use = 0, have = 0; foreach (int r in w.RegionsOf[c.Id]) { use += w.Economy.Use.Length == 0 ? 0 : w.Economy.Use[r * G + (int)g]; have += w.Stock(r, g); } return have - use * c.ReserveDays; }
}
