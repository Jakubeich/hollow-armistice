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
        var l = new List<Division>(); foreach (int id in p.Units) if (w.DivById.TryGetValue(id, out var d) && d.Country == o.Country) l.Add(d);
        if (p.Units.Length == 0 && o.Army >= 0) foreach (var d in S.Divisions) if (d.Country == o.Country && d.Army == o.Army && d.Mode != DivMode.Training) l.Add(d);
        return l;
    }
    static int Avg(List<Division> l, Func<Division, long> f) => l.Count == 0 ? 0 : (int)(l.Sum(f) / l.Count);

    /// <summary>Current value of a condition and whether it holds; the pair is shown to the player.</summary>
    public (bool ok, int now) Test(Operation o, Phase p, Condition k)
    {
        var l = Units(o, p); int target = p.Targets.Length > 0 ? p.Targets[0] : -1; int region = target >= 0 && target < w.Map.SectorCount ? w.Map.SectorRegion[target] : -1; int v;
        switch (k.Op)
        {
            case "always": case "hold_days": return (true, k.Value);
            case "cohesion": v = Avg(l, d => d.Cohesion / 1000); return (v >= k.Value, v);
            case "supply": v = Avg(l, d => d.Supply / 10); return (v >= k.Value, v);
            case "state": v = Avg(l, d => w.Land.StateOf(d) / 10); return (v >= k.Value, v);
            case "days": v = (int)((w.Hour - (p.StartedAt >= 0 ? p.StartedAt : o.Created)) / 24); return (v >= k.Value, v);
            case "previous": v = o.Current > 0 ? o.Phases[o.Current - 1].State : 2; return (v == 2, v);
            case "weather": v = region < 0 ? 1000 : w.Weather.Ground(region) / 10; return (v >= k.Value, v);
            case "daylight": v = region < 0 ? 1 : GameClock.IsDay(w.Now, (int)w.Map.Regions[region].Lat, (int)(w.Map.Regions[region].X + w.Map.LonCut)) ? 1 : 0; return (v == 1, v);
            case "control": { int s = int.TryParse(k.Arg, out int q) ? q : target; v = s >= 0 && w.Pass(o.Country, S.Control[s]) ? 1 : 0; return (v == 1, v); }
            case "enemy_max": v = 0; foreach (int t in p.Targets) v += Known(o.Country, t); return (v <= k.Value, v);
            case "air_cover": v = region < 0 || S.Regions[region].AirSide < 0 ? 0 : (w.Allied(o.Country, S.Regions[region].AirSide) ? 1 : -1) * S.Regions[region].AirCover / 10; return (v >= k.Value, v);
            case "sea_control": { int z = target >= 0 && w.Map.SectorZones[target].Length > 0 ? w.Map.SectorZones[target][0] : -1; v = z < 0 ? 0 : S.Seas[z].Control >= 0 && w.Allied(o.Country, S.Seas[z].Control) ? S.Seas[z].ControlShare / 10 : 0; return (v >= k.Value, v); }
            case "losses": { long men = 0; foreach (var d in l) men += d.Men; v = o.StartMen <= 0 ? 0 : (int)Math.Max(0, 100 - men * 100 / o.StartMen); return (v >= k.Value, v); }
            case "stock_fuel": case "stock_munitions": { int g = k.Op == "stock_fuel" ? 2 : 1; v = Avg(l, d => { var st = w.Land.Stats(d); long per = g == 1 ? st.MunFight : st.Supply[2]; return per <= 0 ? 7 : d.Store[g] / per; }); return (v >= k.Value, v); }
            case "after": { bool ok = DateTime.TryParse(k.Arg, out var dt) && w.Now >= dt; return (ok, ok ? 1 : 0); }
            default: return (false, 0);
        }
    }
    int Known(int country, int sector) { int n = 0; foreach (var c in S.Countries[country].Contacts) if (c.Sector == sector && w.AtWar(country, c.Country)) n++; return n; }
    void Note(Operation o, string key, params object[] a) { o.Log.Add(new LogEntry { Hour = w.Hour, Kind = "op", Text = new(key, a) }); if (o.Log.Count > 120) o.Log.RemoveAt(0); }

    public string Validate(Operation o)
    {
        if (o.Phases.Count == 0) return "op.no_phases"; if (o.Phases.Count > 8) return "op.many_phases"; foreach (var p in o.Phases) { if (!Kinds.Contains(p.Kind)) return "op.kind"; if (p.Kind is "attack" or "exploit" or "landing" or "gather" && p.Targets.Length == 0) return "op.no_target"; if (p.Kind != "air" && p.Targets.Any(t => (uint)t >= w.Map.SectorCount)) return "op.no_target"; if (Units(o, p).Count == 0 && p.Kind != "air") return "op.no_units"; foreach (var c in p.Start.Concat(p.Abort).Concat(p.Retreat)) if (!ConditionOps.Contains(c.Op)) return "op.condition"; if (p.Kind == "landing" && w.Map.SectorZones[p.Targets[0]].Length == 0) return "sea.no_coast"; } return "";
    }
    public string Approve(Operation o) { var e = Validate(o); if (e != "") return e; o.State = OpState.Preparing; o.Current = 0; o.StartMen = o.Phases.SelectMany(p => Units(o, p)).DistinctBy(d => d.Id).Sum(d => d.Men); foreach (var p in o.Phases) { p.State = 0; p.StartedAt = p.EndedAt = -1; foreach (var d in Units(o, p)) d.Operation = o.Id; } Note(o, "op.approved"); return ""; }
    public void Finish(Operation o, OpState st, string why) { o.State = st; Note(o, why); foreach (var d in S.Divisions) if (d.Operation == o.Id) { d.Operation = -1; if (st is OpState.Cancelled or OpState.Failed && d.Mode is DivMode.Attack) w.Land.Stop(d); } if (!o.Ai || st == OpState.Done) w.Log("operation", o.Ai ? 0 : 3, new("log.op_" + st.ToString().ToLowerInvariant(), o.Name), o.Country, -1, o.Id); }

    public void Step()
    {
        for (int i = 0; i < S.Operations.Count; i++)
        {
            var o = S.Operations[i]; if (o.State is OpState.Draft or OpState.Approved or OpState.Paused or >= OpState.Done) { if (o.State >= OpState.Done && o.Ai && w.Hour - o.Created > 24 * 120) { S.Operations.RemoveAt(i--); } continue; } if ((w.Hour + o.Id) % 3 != 0) continue; Run(o);
        }
    }
    void Run(Operation o)
    {
        if (o.Current >= o.Phases.Count) { Finish(o, OpState.Done, "op.done"); return; }
        var p = o.Phases[o.Current]; var l = Units(o, p); if (l.Count == 0 && p.Kind != "air") { Finish(o, OpState.Failed, "op.no_units_left"); return; }
        if (p.State == 0)
        {
            // planning gives a growing bonus while the troops wait for the start conditions
            foreach (var d in l) if (d.Mode == DivMode.Hold) d.Plan = Math.Min(200 + w.M(o.Country, Mod.Planning), d.Plan + 2);
            foreach (var k in p.Start) { var (ok, now) = Test(o, p, k); if (!ok) { o.State = OpState.Waiting; o.Blocked = new("op.wait_" + k.Op, now, k.Value, k.Arg); return; } }
            p.State = 1; p.StartedAt = w.Hour; o.State = OpState.Running; o.Blocked = new("op.ok"); Note(o, "op.phase_started", p.Name); w.Log("operation", o.Ai ? 0 : 2, new("log.op_phase", o.Name, p.Name), o.Country, p.Targets.Length > 0 ? p.Targets[0] : -1, o.Id);
        }
        foreach (var k in p.Retreat) if (Test(o, p, k).ok) { Note(o, "op.retreat_" + k.Op, k.Value); foreach (var d in l) if (d.Mode == DivMode.Attack) w.Land.Stop(d); int home = w.Map.Regions[S.Countries[o.Country].Capital].Center; foreach (var d in l) { int r = NearestDepot(o.Country, d.Sector); if (r >= 0) w.Land.Order(d, w.Map.Regions[r].Center, false, false); } _ = home; Finish(o, OpState.Failed, "op.retreated"); return; }
        foreach (var k in p.Abort) if (Test(o, p, k).ok) { Note(o, "op.abort_" + k.Op, k.Value); Finish(o, OpState.Failed, "op.aborted"); return; }
        if (Drive(o, p, l)) { p.State = 2; p.EndedAt = w.Hour; Note(o, "op.phase_done", p.Name); o.Current++; if (o.Current >= o.Phases.Count) Finish(o, OpState.Done, "op.done"); }
    }
    int NearestDepot(int c, int sector) { if (sector < 0) return -1; int best = -1, bd = int.MaxValue; foreach (int r in w.RegionsOf[c]) { if (S.Countries[c].Contacts.Any(x => x.Sector >= 0 && w.Map.SectorRegion[x.Sector] == r)) continue; int d = w.Map.Dist(sector, w.Map.Regions[r].Center); if (d < bd && d > 60) { bd = d; best = r; } } return best; }

    /// <summary>Gives missing orders of a running phase; true = the phase reached its aim.</summary>
    bool Drive(Operation o, Phase p, List<Division> l)
    {
        int c = o.Country; o.Blocked = new("op.ok");
        switch (p.Kind)
        {
            case "hold": case "air":
                {
                    if (p.Kind == "air") foreach (var a in S.Wings) if (a.Country == c && p.Units.Contains(a.Id) && p.Targets.Length > 0) { var m = a.Type switch { Good.Fighters => AirMission.Superiority, Good.Bombers => AirMission.GroundSupport, Good.TransportPlanes => AirMission.SupplyDrop, Good.NavalPlanes => AirMission.GroundSupport, _ => AirMission.Recon }; int r = w.Map.AirHub(w.Map.SectorRegion[p.Targets[0]]); var e = w.Air.CanAssign(a, m, r, false); if (e != "") { o.Blocked = new("op.air_blocked", a.Name, "@" + e); continue; } a.Mission = m; a.Target = r; a.SeaTarget = false; }
                    int days = p.Start.Concat(p.Abort).Where(k => k.Op == "hold_days").Select(k => k.Value).FirstOrDefault(3); return w.Hour - p.StartedAt >= days * 24;
                }
            case "gather":
                {
                    int there = 0; foreach (var d in l) { int t = p.Targets[Math.Abs(d.Id) % p.Targets.Length]; if (d.Sector == t || d.Sector >= 0 && d.Path.Length == 0 && w.Map.Dist(d.Sector, t) < 45) { there++; continue; } if (d.Path.Length > 0 || d.Mode is DivMode.Embark or DivMode.Sail) continue; var e = w.Land.Order(d, t, true, false); if (e != "") e = w.Land.Order(d, t, false, false); if (e != "") o.Blocked = new("op.unit_blocked", d.Name, "@" + e); } return there * 10 >= l.Count * 8;
                }
            case "withdraw":
                {
                    if (p.Targets.Length == 0) return true; int there = 0; foreach (var d in l) { int t = p.Targets[0]; if (d.Sector == t) { there++; continue; } if (d.Path.Length > 0) continue; if (d.Mode == DivMode.Attack) w.Land.Stop(d); w.Land.Order(d, t, false, false); } return there * 10 >= l.Count * 8;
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
