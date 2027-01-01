using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Navy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>
/// Operations with phases and conditions. The staff gives the orders; whenever an order cannot be carried out,
/// the operation says which condition or unit stops it. Player and AI use the same object.
/// </summary>
public sealed class OperationSystem(WorldSim w)
{
    WorldState S => w.S;
    public static readonly string[] Kinds = ["gather", "attack", "exploit", "hold", "air", "landing", "withdraw"];
    public static readonly string[] ConditionOps = ["always", "cohesion", "supply", "state", "days", "previous", "weather", "daylight", "control", "enemy_max", "air_cover", "sea_control", "losses", "stock_fuel", "stock_munitions", "after", "hold_days"];

    public List<Division> Units(Operation o, Phase p)
    {
        var l = new List<Division>(); if (p.Kind == "air") return l; foreach (int id in p.Units) if (w.DivById.TryGetValue(id, out var d) && d.Country == o.Country) l.Add(d);
        if (p.Units.Length == 0 && o.Army >= 0) foreach (var d in S.Divisions) if (d.Country == o.Country && d.Army == o.Army && d.Mode != DivMode.Training) l.Add(d);
        return l;
    }
    /// <summary>Divisions of all phases together.</summary>
    List<Division> All(Operation o) => o.Phases.SelectMany(p => Units(o, p)).DistinctBy(d => d.Id).ToList();
    /// <summary>Divisions whose state the conditions of a phase measure. An air phase has none of its own, so it looks at the troops it supports.</summary>
    List<Division> Measured(Operation o, Phase p) { if (p.Kind != "air") return Units(o, p); var l = All(o); if (l.Count == 0 && o.Army >= 0) foreach (var d in S.Divisions) if (d.Country == o.Country && d.Army == o.Army && d.Mode != DivMode.Training) l.Add(d); return l; }

    // ------------------------------------------------------------- places
    /// <summary>What the targets of a phase are.</summary>
    public static PlaceKind PlaceOf(Phase p) => p.Place != PlaceKind.Auto ? p.Place : p.Kind == "air" ? PlaceKind.Region : PlaceKind.Sector;
    public int RegionAt(Phase p, int t) => PlaceOf(p) switch { PlaceKind.Sector => w.Map.SectorRegion[t], PlaceKind.Region => t, _ => -1 };
    /// <summary>The sector of a target, the centre for a region, -1 for a sea.</summary>
    public int SectorAt(Phase p, int t) => PlaceOf(p) switch { PlaceKind.Sector => t, PlaceKind.Region => w.Map.Regions[t].Center, _ => -1 };
    bool Exists(Phase p, int t) => t >= 0 && t < PlaceOf(p) switch { PlaceKind.Sector => w.Map.SectorCount, PlaceKind.Region => w.R, _ => w.Map.Seas.Length };

    // ------------------------------------------------------------- wings
    public List<AirWing> Wings(Operation o, Phase p) { var l = new List<AirWing>(); if (p.Kind == "air") foreach (int id in p.Units) if (w.WingById.TryGetValue(id, out var a) && a.Country == o.Country) l.Add(a); return l; }
    /// <summary>The mission a wing gets in an air phase: the first one of its kind that its aircraft are equipped for.</summary>
    AirMission MissionOf(AirWing a, bool sea)
    {
        AirMission[] l = (a.Type, sea) switch
        {
            (Good.Fighters, true) => [AirMission.Superiority, AirMission.EscortSea], (_, true) => [AirMission.NavalPatrol, AirMission.EscortSea, AirMission.Recon],
            (Good.Fighters, _) => [AirMission.Superiority, AirMission.Defence], (Good.Bombers, _) => [AirMission.GroundSupport, AirMission.StrategicBombing], (Good.TransportPlanes, _) => [AirMission.SupplyDrop, AirMission.Airlift], (Good.NavalPlanes, _) => [AirMission.GroundSupport, AirMission.PortStrike], _ => [AirMission.Recon],
        };
        int can = w.Air.Missions(a); foreach (var m in l) if ((can >> (int)m & 1) != 0) return m; return l[0];
    }
    /// <summary>What a wing would do in the phase. Wings are shared among the targets in turn; one that cannot reach its target takes another. Why is empty when it can fly.</summary>
    public (AirMission mission, int target, bool sea, string why) Sortie(Phase p, AirWing a)
    {
        bool sea = PlaceOf(p) == PlaceKind.Sea; var m = MissionOf(a, sea); int n = p.Targets.Length, first = Math.Max(0, Array.IndexOf(p.Units, a.Id)); string why = ""; int at = -1;
        for (int i = 0; i < n; i++) { int x = p.Targets[(first + i) % n]; if (!Exists(p, x)) continue; int t = sea ? x : w.Map.AirHub(RegionAt(p, x)); var e = w.Air.CanAssign(a, m, t, sea); if (e == "") return (m, t, sea, ""); if (at < 0) { at = t; why = e; } }
        return (m, at, sea, why == "" ? "air.no_target" : why);
    }
    static bool Flies(AirWing a, AirMission m, int t, bool sea) => a.Mission == m && a.Target == t && a.SeaTarget == sea;
    /// <summary>Gives the wings their missions and counts the hours in which at least one of them carries its mission out.</summary>
    bool Fly(Operation o, Phase p)
    {
        var l = Wings(o, p); if (l.Count == 0) { Finish(o, OpState.Failed, "op.no_wings_left"); return false; } bool on = false; Msg? why = null;
        foreach (var a in l)
        {
            var (m, t, sea, e) = Sortie(p, a); if (e != "") { why ??= new("op.air_blocked", a.Name, "@" + e); continue; }
            if (!Flies(a, m, t, sea)) { a.Mission = m; a.Target = t; a.SeaTarget = sea; a.Limit = ""; a.LastSorties = 0; } a.Set = 0; a.Manual = true;
            // counted from the first flight window; waiting for weather, rest or a battle belongs to the mission, no fuel, runway or aircraft means nobody is there
            var stop = w.Air.Grounded(a); if (stop == "" && a.LastSorties == 0 && a.Limit is not ("" or "air.weather" or "air.tired" or "air.no_work")) stop = a.Limit;
            if (stop != "") why ??= new("op.air_blocked", a.Name, "@" + stop); else if (a.LastSorties > 0 || a.Limit != "") on = true;
        }
        if (on) p.Flown++; if (why != null) o.Blocked = why; int need = HoldDays(p) * 24; if (p.Flown >= need) return true;
        if (w.Hour - p.StartedAt > need + 24 * 14) { if (why != null) Note(o, why.Key, why.Args); Finish(o, OpState.Failed, "op.air_failed"); } return false;
    }
    static int HoldDays(Phase p) => p.Start.Where(k => k.Op == "hold_days").Select(k => k.Value).FirstOrDefault(3);

    // ------------------------------------------------------------- conditions
    public static readonly string[] Comparisons = [">=", ">", "<=", "<", "="];
    /// <summary>Conditions that are either true or not; they are compared only with "=" and "!=".</summary>
    public static bool YesNo(string op) => op is "previous" or "daylight" or "control";
    /// <summary>Conditions without any comparison.</summary>
    public static bool Plain(string op) => op is "always" or "hold_days" or "after";
    /// <summary>Conditions that hold as soon as a phase runs, so they cannot end it.</summary>
    public static bool StartOnly(string op) => op is "always" or "previous";
    /// <summary>The usual comparison. A phase starts when a value is high enough and ends when it falls; time, losses and enemies work the other way round.</summary>
    public static string Usual(string op, bool start) => YesNo(op) ? "=" : op switch { "enemy_max" => start ? "<=" : ">", "days" or "hold_days" or "losses" or "after" or "always" => ">=", _ => start ? ">=" : "<" };
    public static string Compare(Phase p, Condition k) => k.Cmp != "" ? k.Cmp : Usual(k.Op, p.Start.Contains(k));
    static bool Is(int v, string cmp, int x) => cmp switch { ">" => v > x, "<=" => v <= x, "<" => v < x, "=" => v == x, "!=" => v != x, _ => v >= x };
    public static string Word(string cmp) => "opc." + cmp switch { ">" => "gt", "<=" => "le", "<" => "lt", "=" => "eq", "!=" => "ne", _ => "ge" };

    /// <summary>Current value of a condition and whether it holds at this moment; the pair is shown to the player.</summary>
    public (bool ok, int now) Test(Operation o, Phase p, Condition k)
    {
        if (k.Op is "always") return (true, k.Value); if (k.Op == "hold_days" && p.Start.Contains(k)) return (true, k.Value); if (k.Op == "after") { bool on = DateTime.TryParse(k.Arg, out var dt) && w.Now >= dt; return (on, on ? 1 : 0); }
        if (Value(o, p, k) is not { } v) return (false, 0); return (Is(v, Compare(p, k), YesNo(k.Op) ? 1 : k.Value), v);
    }
    /// <summary>Null when there is nothing to measure; such a condition never holds.</summary>
    int? Value(Operation o, Phase p, Condition k)
    {
        int first = p.Targets.Length > 0 && Exists(p, p.Targets[0]) ? p.Targets[0] : -1; int sea = first >= 0 && PlaceOf(p) == PlaceKind.Sea ? first : -1, region = first >= 0 ? RegionAt(p, first) : -1;
        int? Avg(Func<Division, long> f) { var l = Measured(o, p); return l.Count == 0 ? null : (int)(l.Sum(f) / l.Count); }
        switch (k.Op)
        {
            case "cohesion": return Avg(d => d.Cohesion / 1000); case "supply": return Avg(d => d.Supply / 10); case "state": return Avg(d => w.Land.StateOf(d) / 10);
            case "days": case "hold_days": return (int)((w.Hour - (p.StartedAt >= 0 ? p.StartedAt : o.Created)) / 24);
            case "previous": return o.Current > 0 && o.Phases[o.Current - 1].State != 2 ? 0 : 1;
            case "weather": return sea >= 0 ? 100 - S.Seas[sea].Storm / 10 : region < 0 ? null : w.Weather.Ground(region) / 10;
            case "daylight": { if (sea < 0 && region < 0) return 1; var (lat, x) = sea >= 0 ? (w.Map.Seas[sea].Lat, w.Map.Seas[sea].X) : (w.Map.Regions[region].Lat, w.Map.Regions[region].X); return GameClock.IsDay(w.Now, (int)lat, (int)(x + w.Map.LonCut)) ? 1 : 0; }
            case "control": { var l = int.TryParse(k.Arg, out int q) ? [q] : p.Targets.Where(t => Exists(p, t)).Select(t => SectorAt(p, t)).ToArray(); return l.Length > 0 && l.All(s => (uint)s < w.Map.SectorCount && w.Pass(o.Country, S.Control[s])) ? 1 : 0; }
            case "enemy_max": { int n = 0; foreach (int t in p.Targets) if (Exists(p, t)) { if (PlaceOf(p) == PlaceKind.Region) foreach (int s in w.Map.Regions[t].Sectors) n += Known(o.Country, s); else if (sea < 0) n += Known(o.Country, t); } return n; }
            case "air_cover": return region < 0 ? null : S.Regions[region].AirSide < 0 ? 0 : (w.Allied(o.Country, S.Regions[region].AirSide) ? 1 : -1) * S.Regions[region].AirCover / 10;
            case "sea_control": { int z = sea >= 0 ? sea : region < 0 ? -1 : PlaceOf(p) == PlaceKind.Region && w.Map.Regions[region].PortZone >= 0 ? w.Map.Regions[region].PortZone : w.Map.SectorZones[SectorAt(p, first)].FirstOrDefault(-1); return z < 0 ? 0 : S.Seas[z].Control >= 0 && w.Allied(o.Country, S.Seas[z].Control) ? S.Seas[z].ControlShare / 10 : 0; }
            // men of the whole operation, because that is what was counted at its approval
            case "losses": return o.StartMen <= 0 ? 0 : (int)Math.Max(0, 100 - All(o).Sum(d => d.Men) * 100 / o.StartMen);
            case "stock_fuel": case "stock_munitions": { int g = k.Op == "stock_fuel" ? 2 : 1; return Avg(d => { var st = w.Land.Stats(d); long per = g == 1 ? st.MunFight : st.Supply[2]; return per <= 0 ? 7 : d.Store[g] / per; }); }
            default: return null;
        }
    }
    /// <summary>The condition holds and has held long enough.</summary>
    public bool Met(Operation o, Phase p, Condition k) => Test(o, p, k).ok && (k.Hours <= 0 || k.Since >= 0 && w.Hour - k.Since >= k.Hours);
    /// <summary>Keeps the beginning of every condition that has to last.</summary>
    void Watch(Operation o, Phase p, List<Condition> l) { foreach (var k in l) if (k.Hours > 0) k.Since = !Test(o, p, k).ok ? -1 : k.Since < 0 ? w.Hour : k.Since; }
    // the numeric op.wait_, op.abort_ and op.retreat_ texts remain for the diaries of older saved games
    Msg Waiting(Operation o, Phase p, Condition k)
    {
        var (ok, now) = Test(o, p, k); if (ok) return new("op.wait_hours", "@condn." + k.Op, k.Since < 0 ? 0 : w.Hour - k.Since, k.Hours); var cmp = Compare(p, k);
        return cmp == "!=" ? new("op.wait_not", "@condn." + k.Op) : Plain(k.Op) || YesNo(k.Op) ? new("op.wait_" + k.Op, now, k.Value, k.Arg) : new("op.need_" + k.Op, now, k.Value, "", "@" + Word(cmp));
    }
    void NoteEnd(Operation o, Phase p, bool retreat, Condition k) { string what = retreat ? "retreat" : "abort"; var cmp = Compare(p, k); if (cmp == "!=") Note(o, $"op.{what}_not", "@condn." + k.Op); else if (Plain(k.Op) || YesNo(k.Op)) Note(o, $"op.{what}_" + k.Op, k.Value); else Note(o, (retreat ? "op.back_" : "op.stop_") + k.Op, Test(o, p, k).now, k.Value, "@" + Word(cmp)); }
    int Known(int country, int sector) { int n = 0; foreach (var c in S.Countries[country].Contacts) if (c.Sector == sector && w.AtWar(country, c.Country)) n++; return n; }
    void Note(Operation o, string key, params object[] a) { o.Log.Add(new LogEntry { Hour = w.Hour, Kind = "op", Text = new(key, a) }); if (o.Log.Count > 120) o.Log.RemoveAt(0); }

    public string Validate(Operation o)
    {
        if (o.Phases.Count == 0) return "op.no_phases"; if (o.Phases.Count > 8) return "op.many_phases";
        foreach (var p in o.Phases)
        {
            if (!Kinds.Contains(p.Kind)) return "op.kind"; if (p.Kind is "attack" or "exploit" or "landing" or "gather" or "air" && p.Targets.Length == 0) return "op.no_target";
            if (p.Kind != "air" && PlaceOf(p) != PlaceKind.Sector || !p.Targets.All(t => Exists(p, t))) return "op.bad_target"; if (p.Kind == "landing" && w.Map.SectorZones[p.Targets[0]].Length == 0) return "sea.no_coast";
            if (p.Kind == "air") { var l = Wings(o, p); if (l.Count == 0) return "op.no_wings"; string why = ""; bool can = false; foreach (var a in l) { var e = Sortie(p, a).why; if (e is "" or "air.in_transfer") can = true; else if (why == "") why = e; } if (!can) return why; }
            else if (Units(o, p).Count == 0) return "op.no_units";
            foreach (var k in p.Start.Concat(p.Abort).Concat(p.Retreat)) if (Check(o, p, k) is { Length: > 0 } e) return e;
        }
        return "";
    }
    string Check(Operation o, Phase p, Condition k)
    {
        if (!ConditionOps.Contains(k.Op) || k.Hours is < 0 or > 240 || k.Cmp != "" && !(YesNo(k.Op) ? k.Cmp is "=" or "!=" : Comparisons.Contains(k.Cmp))) return "op.condition"; if (StartOnly(k.Op) && !p.Start.Contains(k)) return "op.condition_end"; if (k.Op == "after" && !DateTime.TryParse(k.Arg, out _)) return "op.condition_date";
        if (PlaceOf(p) == PlaceKind.Sea && k.Op is "control" or "enemy_max" or "air_cover") return "op.condition_place"; if (p.Targets.Length == 0 && k.Op is "weather" or "control" or "enemy_max" or "air_cover" or "sea_control") return "op.no_target"; return k.Op is "cohesion" or "supply" or "state" or "losses" or "stock_fuel" or "stock_munitions" && Measured(o, p).Count == 0 ? "op.condition_units" : "";
    }
    public static void Reset(Phase p) { p.State = p.Flown = 0; p.StartedAt = p.EndedAt = -1; foreach (var k in p.Start.Concat(p.Abort).Concat(p.Retreat)) { k.Since = -1; k.Cmp ??= ""; k.Arg ??= ""; } }
    public string Approve(Operation o)
    {
        var e = Validate(o); if (e != "") return e; foreach (var x in S.Operations) if (x != o && x.Country == o.Country && x.State is > OpState.Draft and < OpState.Done) foreach (var p in x.Phases) if (p.Kind == "air" && p.State < 2 && o.Phases.Any(q => q.Kind == "air" && q.Units.Intersect(p.Units).Any())) return "op.wing_busy";
        o.State = OpState.Preparing; o.Current = 0; o.Created = w.Hour; o.StartMen = All(o).Sum(d => d.Men); foreach (var p in o.Phases) { Reset(p); foreach (var d in Units(o, p)) d.Operation = o.Id; } Note(o, "op.approved"); return "";
    }
    /// <summary>Stops or continues an operation. Time that passed during the pause does not count for lasting conditions.</summary>
    public void Pause(Operation o) { bool stop = o.State != OpState.Paused; if (stop) foreach (var p in o.Phases) foreach (var k in p.Start.Concat(p.Abort).Concat(p.Retreat)) k.Since = -1; o.State = stop ? OpState.Paused : o.Current < o.Phases.Count && o.Phases[o.Current].State == 1 ? OpState.Running : OpState.Waiting; }
    public void Finish(Operation o, OpState st, string why)
    {
        o.State = st; Note(o, why); foreach (var d in S.Divisions) if (d.Operation == o.Id) { d.Operation = -1; if (st is OpState.Cancelled or OpState.Failed && d.Mode is DivMode.Attack) w.Land.Stop(d); }
        // after a success the wings go on with their missions, otherwise they return to rest
        if (st is OpState.Cancelled or OpState.Failed) foreach (var p in o.Phases) if (p.Kind == "air" && p.StartedAt >= 0) foreach (var a in Wings(o, p)) { var (m, t, sea, _) = Sortie(p, a); if (Flies(a, m, t, sea)) { a.Mission = AirMission.Rest; a.Target = -1; a.SeaTarget = false; } }
        if (!o.Ai || st == OpState.Done) w.Log("operation", o.Ai ? 0 : 3, new("log.op_" + st.ToString().ToLowerInvariant(), o.Name), o.Country, -1, o.Id);
    }

    public void Step()
    {
        for (int i = 0; i < S.Operations.Count; i++)
        {
            var o = S.Operations[i]; if (o.State is OpState.Draft or OpState.Approved or OpState.Paused or >= OpState.Done) { if (o.State >= OpState.Done && o.Ai && w.Hour - o.Created > 24 * 120) { S.Operations.RemoveAt(i--); } continue; } /* plans of people may have conditions counted in hours */ if (o.Ai && !Turn(o)) continue; Run(o);
        }
    }
    bool Turn(Operation o) => (w.Hour + o.Id) % 3 == 0;
    void Run(Operation o)
    {
        if (o.Current >= o.Phases.Count) { Finish(o, OpState.Done, "op.done"); return; }
        var p = o.Phases[o.Current]; var l = Units(o, p); if (l.Count == 0 && p.Kind != "air") { Finish(o, OpState.Failed, "op.no_units_left"); return; }
        if (p.State == 0)
        {
            // planning gives a growing bonus while the troops wait for the start conditions
            Watch(o, p, p.Start); if (Turn(o)) foreach (var d in l) if (d.Mode == DivMode.Hold) d.Plan = Math.Min(200 + w.M(o.Country, Mod.Planning), d.Plan + 2);
            foreach (var k in p.Start) if (!Met(o, p, k)) { o.State = OpState.Waiting; o.Blocked = Waiting(o, p, k); return; }
            p.State = 1; p.StartedAt = w.Hour; o.State = OpState.Running; o.Blocked = new("op.ok"); Note(o, "op.phase_started", p.Name); w.Log("operation", o.Ai ? 0 : 2, new("log.op_phase", o.Name, p.Name), o.Country, p.Targets.Length > 0 ? SectorAt(p, p.Targets[0]) : -1, o.Id);
        }
        Watch(o, p, p.Retreat); Watch(o, p, p.Abort);
        foreach (var k in p.Retreat) if (Met(o, p, k)) { NoteEnd(o, p, true, k); foreach (var d in l) if (d.Mode == DivMode.Attack) w.Land.Stop(d); foreach (var d in l) { int r = NearestDepot(o.Country, d.Sector); if (r >= 0) w.Land.Order(d, w.Map.Regions[r].Center, false, false); } Finish(o, OpState.Failed, "op.retreated"); return; }
        foreach (var k in p.Abort) if (Met(o, p, k)) { NoteEnd(o, p, false, k); Finish(o, OpState.Failed, "op.aborted"); return; }
        if (Drive(o, p, l)) { p.State = 2; p.EndedAt = w.Hour; Note(o, "op.phase_done", p.Name); o.Current++; if (o.Current >= o.Phases.Count) Finish(o, OpState.Done, "op.done"); }
    }
    int NearestDepot(int c, int sector) { if (sector < 0) return -1; int best = -1, bd = int.MaxValue; foreach (int r in w.RegionsOf[c]) { if (S.Countries[c].Contacts.Any(x => x.Sector >= 0 && w.Map.SectorRegion[x.Sector] == r)) continue; int d = w.Map.Dist(sector, w.Map.Regions[r].Center); if (d < bd && d > 60) { bd = d; best = r; } } return best; }

    /// <summary>Gives missing orders of a running phase; true = the phase reached its aim.</summary>
    bool Drive(Operation o, Phase p, List<Division> l)
    {
        int c = o.Country; o.Blocked = new("op.ok");
        switch (p.Kind)
        {
            case "air": return Fly(o, p);
            case "hold": return w.Hour - p.StartedAt >= HoldDays(p) * 24;
            case "gather":
                {
                    int there = 0; foreach (var d in l) { int t = p.Targets[Math.Abs(d.Id) % p.Targets.Length]; if (d.Sector == t || d.Sector >= 0 && d.Path.Length == 0 && w.Map.Dist(d.Sector, t) < 45) { there++; continue; } if (d.Path.Length > 0 || d.Mode is DivMode.Embark or DivMode.Sail) continue; var e = w.Land.Order(d, t, true, false); if (e != "") e = w.Land.Order(d, t, false, false); if (e != "") o.Blocked = new("op.unit_blocked", d.Name, "@" + e); } return there * 10 >= l.Count * 8;
                }
            case "withdraw":
                {
                    if (p.Targets.Length == 0) { int r = l.Find(d => d.Sector >= 0) is { } any ? NearestDepot(c, any.Sector) : -1; if (r < 0) return true; p.Targets = [w.Map.Regions[r].Center]; } int there = 0; foreach (var d in l) { int t = p.Targets[0]; if (d.Sector == t) { there++; continue; } if (d.Path.Length > 0) continue; if (d.Mode == DivMode.Attack) w.Land.Stop(d); w.Land.Order(d, t, false, false); } return there * 10 >= l.Count * 8;
                }
            case "landing":
                {
                    int t = p.Targets[0]; if (w.Pass(c, S.Control[t]) && l.Any(d => d.Sector == t || d.Sector >= 0 && w.Map.Dist(d.Sector, t) < 80)) return true; if (S.Convoys.Any(v => v.Operation == o.Id)) return false; if (p.EndedAt == -2) { Finish(o, OpState.Failed, "op.landing_failed"); return false; }
                    var e = w.Navy.CheckTransport(S.Countries[c], l, -1, t, out _, out _); if (o.Ai) e.RemoveAll(m => m.Key == "sea.unsafe"); if (e.Count > 0) { o.Blocked = e[0]; return false; } var r = w.Navy.Embark(S.Countries[c], l, -1, t, o.Id); if (r != "") o.Blocked = new(r); else p.EndedAt = -2; return false;
                }
            default:
                {
                    int done = 0; foreach (int t in p.Targets) if (w.Pass(c, S.Control[t]) && !w.BattleAt.ContainsKey(t)) done++; if (done == p.Targets.Length) return true; int tired = 0, orders = 0;
                    var open = p.Targets.Where(t => !(w.Pass(c, S.Control[t]) && !w.BattleAt.ContainsKey(t))).ToArray();
                    foreach (var d in l)
                    {
                        if (d.Mode is DivMode.Attack or DivMode.Retreat or DivMode.Embark or DivMode.Sail or DivMode.Training || d.Path.Length > 0 || d.Sector < 0) { orders++; continue; } int need = 45000 - o.Risk * 15; if (d.Cohesion < Math.Max(36000, need + 15000)) { tired++; continue; } if (d.Supply < 350) { o.Blocked = new("op.unit_supply", d.Name, d.Supply / 10); continue; } if (p.Kind == "exploit" && d.Cohesion < 40000) { tired++; continue; }
                        int best = open.MinBy(t => w.Map.Dist(d.Sector, t) * 10 + t % 7); var e = w.Land.Order(d, best, false, true); if (e != "") o.Blocked = new("op.unit_blocked", d.Name, "@" + e); else orders++;
                    }
                    if (orders == 0 && tired > 0) o.Blocked = new("op.all_tired", tired, l.Count); if (orders == 0 && w.Hour - p.StartedAt > 24 * 45) Finish(o, OpState.Failed, "op.stalled"); return false;
                }
        }
    }
}
