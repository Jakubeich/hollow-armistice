using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Navy;

/// <summary>Ships as individuals, task forces, contacts, control of zones, convoys, troop transport and landings.</summary>
public sealed class NavySystem(WorldSim w)
{
    WorldState S => w.S;
    public List<Ship> Ships(TaskForce f) { var l = new List<Ship>(); foreach (var s in S.Ships) if (s.Force == f.Id) l.Add(s); return l; }
    readonly Dictionary<int, List<Ship>> byForce = []; bool dirty = true;
    public void Touch() => dirty = true;
    List<Ship> Of(int force) { if (dirty) { byForce.Clear(); foreach (var s in S.Ships) if (s.Force >= 0) { if (!byForce.TryGetValue(s.Force, out var l)) byForce[s.Force] = l = []; l.Add(s); } dirty = false; } return byForce.TryGetValue(force, out var x) ? x : []; }
    ShipDef Def(Ship s) => s.Design == 0 ? w.Rules.Ships[(int)s.Class] : w.Yards.Stats(S.Countries[s.Country], s.Class, s.Design);
    public long FuelNeed(TaskForce f) { long v = 0; foreach (var s in Of(f.Id)) v += Def(s).Fuel * 6; return v; }

    // ---------------------------------------------------------------- building and organisation
    public void Launch(Country c, ShipClass cls, int region)
    {
        if (cls == ShipClass.Transport) { c.Merchants++; w.Log("navy", 0, new("log.merchant"), c.Id, region); return; } int crew = Math.Max(20, w.Rules.Ships[(int)cls].Crew * 10); long men = Math.Min(c.Recruits, crew); c.Recruits -= men; c.Active += men;
        var s = new Ship { Id = w.Id(), Country = c.Id, Class = cls, Year = w.Now.Year, Name = ShipName(c, cls), Crew = (int)men, Port = region, Exp = 150, Design = c.ActiveShip[(int)cls] }; S.Ships.Add(s); w.ShipById[s.Id] = s; var home = S.Forces.Where(f => f.Country == c.Id && f.Port >= 0 && !f.Manual).OrderBy(f => Of(f.Id).Count).ThenBy(f => f.Id).FirstOrDefault(f => Of(f.Id).Count < 12 && (cls == ShipClass.Submarine) == Of(f.Id).All(x => x.Class == ShipClass.Submarine)); home ??= NewForce(c, region, ""); s.Force = home.Id; s.Port = home.Port; Touch(); w.Log("navy", 1, new("log.launched", s.Name, "@ship." + cls), c.Id, region);
    }
    public string ShipName(Country c, ShipClass cls) { var names = w.Content.ShipNames(c.Tag); string p = cls == ShipClass.Submarine ? "U " : ""; for (int k = 0; k < names.Length; k++) { string n = names[(S.Rng.Misc.Next(names.Length) + k) % names.Length]; if (cls != ShipClass.Submarine && !S.Ships.Any(s => s.Country == c.Id && s.Name == n)) return n; } return $"{(p == "" ? cls.ToString()[..1] : "U")} {c.NextLocalId++}"; }
    public TaskForce NewForce(Country c, int port, string name) { var f = new TaskForce { Id = w.Id(), Country = c.Id, Port = port, Name = name == "" ? w.Commands.ForceName(c) : name }; S.Forces.Add(f); w.ForceById[f.Id] = f; return f; }
    public string Order(TaskForce f, NavalMission m, int zone)
    {
        if (Of(f.Id).Count == 0) return "navy.empty"; foreach (var x in Of(f.Id)) if (x.Refit >= 0 && AtSea(m)) return "navy.refitting"; if (m is NavalMission.Port or NavalMission.Repair or NavalMission.Training || m == NavalMission.Strike && zone < 0) { f.Mission = m; f.Target = -1; GoHome(f); return ""; } if ((uint)zone >= w.Map.Seas.Length) return "navy.no_zone"; int from = f.Zone >= 0 ? f.Zone : w.Map.Regions[f.Port].PortZone; var p = SeaPath(f.Country, from, zone); if (p.Length == 0) return "navy.no_path"; int km = 0; for (int i = 0; i + 1 < p.Length; i++) km += w.Map.DistSeas(p[i], p[i + 1]); int range = Of(f.Id).Min(s => Def(s).Range); if (km > range) return "navy.range"; f.Mission = m; f.Target = zone; f.Path = p[1..]; if (f.Zone < 0) { f.Zone = from; f.Port = -1; f.NextHour = w.Hour + 8; } if (f.Path.Length > 0) f.NextHour = w.Hour + Travel(f, f.Zone, f.Path[0]); f.Note = ""; return "";
    }
    int Travel(TaskForce f, int a, int b) { var l = Of(f.Id); int sp = 30; foreach (var s in l) sp = Math.Min(sp, Def(s).Speed * (500 + s.Hull / 2) / 1000); int storm = S.Seas[b].Storm; return Math.Max(4, w.Map.DistSeas(a, b) * 10 / Math.Max(60, sp * 12)) * (storm > 680 ? 14 : 10) / 10; }
    readonly PriorityQueue<int, long> pq = new();
    /// <summary>Quickest way between zones through straits and canals open to the country.</summary>
    public int[] SeaPath(int c, int from, int to, bool avoid = false)
    {
        if (from == to) return [from]; var cost = new int[w.Map.Seas.Length]; var prev = new int[cost.Length]; Array.Fill(cost, int.MaxValue); cost[from] = 0; prev[from] = -1; pq.Clear(); pq.Enqueue(from, from); while (pq.TryDequeue(out int z, out long pr)) { int d = (int)(pr / 1024); if (d > cost[z]) continue; if (z == to) break; foreach (var (q, km, gate) in w.Map.Seas[z].Links) { if (!w.Logistics.GateOpen(gate, c)) continue; int n = d + km + (S.Seas[q].Storm > 680 ? 300 : 0); if (avoid && S.Seas[q].Control is var k && k >= 0 && w.AtWar(c, k)) n += S.Seas[q].ControlShare * 6; if (n < cost[q]) { cost[q] = n; prev[q] = z; pq.Enqueue(q, n * 1024L + q); } } }
        if (cost[to] == int.MaxValue) return []; var l = new List<int>(); for (int z = to; z >= 0; z = prev[z]) l.Add(z); l.Reverse(); return [.. l];
    }
    bool Haven(TaskForce f, int r) { var x = S.Regions[r]; return w.Map.Regions[r].PortZone >= 0 && x.Admin >= 0 && x.Eff(Bld.Port) >= 500 && (x.Admin == f.Country || w.Allied(x.Admin, f.Country) || w.Diplomacy.Has(f.Country, x.Admin, TreatyKind.PortAccess)); }
    /// <summary>Gives the ships another home port and sends them there.</summary>
    public string Rebase(TaskForce f, int r) { if (!Haven(f, r)) return "navy.no_port"; if (Of(f.Id).Count == 0) return "navy.empty"; int from = f.Zone >= 0 ? f.Zone : w.Map.Regions[f.Port].PortZone; if (SeaPath(f.Country, from, w.Map.Regions[r].PortZone).Length == 0) return "navy.no_path"; f.Home = r; f.Mission = NavalMission.Port; f.Target = -1; f.Note = ""; if (f.Port == r) return ""; if (f.Port >= 0) { f.Zone = from; f.Port = -1; } GoHome(f); return ""; }
    int HomePort(TaskForce f) { if (f.Home >= 0 && Haven(f, f.Home) && (f.Zone < 0 || SeaPath(f.Country, f.Zone, w.Map.Regions[f.Home].PortZone).Length > 0)) return f.Home; int z = f.Zone >= 0 ? f.Zone : -1; int best = -1; long bd = long.MaxValue; for (int r = 0; r < w.R; r++) { var x = S.Regions[r]; if (w.Map.Regions[r].PortZone < 0 || x.Admin < 0 || x.Eff(Bld.Port) < 500 || x.Admin != f.Country && !(w.Allied(x.Admin, f.Country) || w.Diplomacy.Has(f.Country, x.Admin, TreatyKind.PortAccess))) continue; long d = (z < 0 ? 0 : w.Map.DistRegionSea(r, z)) - (x.Admin == f.Country ? 400 : 0) - x.Eff(Bld.NavalBase) / 4; if (d < bd) { bd = d; best = r; } } return best; }
    public void GoHome(TaskForce f) { if (f.Port >= 0) return; int r = HomePort(f); if (r < 0) { f.Note = "navy.no_port"; return; } var p = SeaPath(f.Country, f.Zone, w.Map.Regions[r].PortZone); if (p.Length == 0) { f.Note = "navy.no_path"; return; } f.DropPort = r; f.Path = p[1..]; f.NextHour = w.Hour + (f.Path.Length > 0 ? Travel(f, f.Zone, f.Path[0]) : 8); }

    // ---------------------------------------------------------------- hourly
    SortedDictionary<int, int> airCover => S.AirCover;
    public void AddAirCover(int zone, int c, int v) { airCover[zone * 256 + c] = airCover.GetValueOrDefault(zone * 256 + c) + v; var p = S.Seas[zone].Presence; p[c] = Math.Min(3000, p.GetValueOrDefault(c) + v); }
    public void Step()
    {
        for (int i = 0; i < S.Forces.Count; i++)
        {
            var f = S.Forces[i]; if (f.Port >= 0 || w.Hour < f.NextHour) continue;
            if (f.Path.Length > 0) { int z = f.Path[0]; f.Zone = z; f.Path = f.Path[1..]; f.NextHour = f.Path.Length > 0 ? w.Hour + Travel(f, z, f.Path[0]) : w.Hour + 6; continue; }
            if (f.DropPort >= 0) { int r = f.DropPort; f.DropPort = -1; if (S.Regions[r].Admin >= 0 && w.Pass(f.Country, S.Regions[r].Admin) || w.Diplomacy.Has(f.Country, S.Regions[r].Admin, TreatyKind.PortAccess)) { f.Port = r; f.Zone = -1; if (f.Phase > 0) f.Phase = 0; foreach (var s in Of(f.Id)) s.Port = r; } else GoHome(f); }
        }
        Convoys(); if (w.Hour % 6 == 3) { Duty(-1, false); Mines(); } if (w.Hour % 6 == 1) { Zones(); Fights(); airCover.Clear(); } if (w.Hour % 24 == 2) PortsDaily();
    }
    void PortsDaily()
    {
        for (int i = S.Forces.Count - 1; i >= 0; i--)
        {
            var f = S.Forces[i]; var l = Of(f.Id); if (l.Count == 0) { if (!f.Manual || f.Port < 0) { S.Forces.RemoveAt(i); w.ForceById.Remove(f.Id); } continue; } long need = FuelNeed(f);
            if (f.Port >= 0)
            {
                var r = S.Regions[f.Port]; f.Fatigue = Math.Max(0, f.Fatigue - 120); if (f.Fuel < 1000 && need > 0) { long want = need * 12 * (1000 - f.Fuel) / 1000; long got = w.Consume(f.Country, f.Port, Good.Fuel, Math.Min(want, need * 4)); f.Fuel = (int)Math.Min(1000, f.Fuel + got * 1000 / (need * 12) + 1); } int yard = 6 + r.Eff(Bld.NavalBase) / 250 + r.Eff(Bld.Shipyard) / 400; foreach (var s in l) if (s.Hull < 1000) { long st = w.Consume(f.Country, f.Port, Good.Steel, Def(s).Steel * 4); s.Hull = Math.Min(1000, s.Hull + (st > 0 ? yard : yard / 4) * (1000 + w.M(f.Country, Mod.Repair)) / 1000 * 900 / (600 + Def(s).Hull / 10)); }
                if (f.Mission == NavalMission.Training && f.Fuel > 300) { foreach (var s in l) s.Exp = Math.Min(450, s.Exp + 1); if ((w.Day + f.Id) % 5 == 0) S.Countries[f.Country].NavalExp += 1 + l.Count / 6; f.Fuel -= 25; }
            }
            else { Detach(f, l); l = Of(f.Id); f.Fuel = Math.Max(0, f.Fuel - 1000 / 12 * (f.Mission is NavalMission.Port ? 1 : 1)); w.UseUp(f.Country, Good.Fuel, 0); f.Fatigue = Math.Min(1000, f.Fatigue + 45); if (f.Fuel < 260 || f.Fatigue > 850 || l.Sum(s => s.Hull) / l.Count < f.Repair) { if (f.DropPort < 0) { f.Note = f.Fuel < 260 ? "navy.fuel" : f.Fatigue > 850 ? "navy.tired" : "navy.damaged"; GoHome(f); } } }
        }
        w.Yards.Daily();
    }
    // ---------------------------------------------------------------- fleets
    public const int FleetLimit = 10;
    public static bool AtSea(NavalMission m) => m is not (NavalMission.Port or NavalMission.Repair or NavalMission.Training or NavalMission.Transport);
    Fleet? FleetOf(TaskForce f) { if (f.Fleet >= 0) foreach (var x in S.Countries[f.Country].Fleets) if (x.Id == f.Fleet) return x; return null; }
    public Commander? Admiral(TaskForce f) { int id = FleetOf(f) is { Commander: >= 0 } x ? x.Commander : f.Commander; if (id >= 0) foreach (var m in S.Countries[f.Country].Commanders) if (m.Id == id) return m; return null; }
    /// <summary>Zone of a task force: forces with the same mission spread over the zones of the fleet and take turns every three days.</summary>
    int Beat(TaskForce f, NavalMission m) { var z = FleetOf(f)?.Zones ?? []; if (z.Length == 0) return f.Target; int k = 0; foreach (var o in S.Forces) { if (o == f) break; if (o.Fleet == f.Fleet && o.Country == f.Country && o.Mission == m) k++; } return z[(int)((k + w.Day / 3) % z.Length)]; }
    /// <summary>Gives a mission to a task force; the zones come from its fleet.</summary>
    public string Assign(TaskForce f, NavalMission m) { if (m == NavalMission.Strike) { if ((FleetOf(f)?.Zones.Length ?? 0) == 0) return "navy.no_zones"; f.Since = w.Hour; return Order(f, m, -1); } int z = Beat(f, m); if (z < 0) { if (AtSea(m)) return "navy.no_zones"; return Order(f, m, -1); } f.Since = w.Hour; return Order(f, m, z); }
    bool Fit(TaskForce f, List<Ship> l) => f.Fuel >= 850 && f.Fatigue <= 200 && l.Sum(s => s.Hull) / l.Count >= Math.Min(950, f.Repair + 250);
    /// <summary>Forces of players: sail out again after refuelling, move between the zones of the fleet and wait in port for a sighted enemy.</summary>
    public void Duty(int only, bool now)
    {
        foreach (var f in S.Forces.ToArray())
        {
            if (!f.Manual || only >= 0 && f.Country != only || !S.Countries[f.Country].HumanControlled) continue; var l = Of(f.Id); if (l.Count == 0) continue;
            // repaired ships return to the force they came from
            if (f.Phase < 0) { if (f.Port >= 0 && l.All(s => s.Hull >= 950) && w.ForceById.TryGetValue(-f.Phase, out var home) && home.Port == f.Port) { foreach (var s in l) s.Force = home.Id; S.Forces.Remove(f); w.ForceById.Remove(f.Id); Touch(); } continue; }
            if (!AtSea(f.Mission) || f.DropPort >= 0) continue; if (f.Mission == NavalMission.Strike) { Strike(f, l); continue; }
            if (f.Port >= 0) { if (Fit(f, l) || now && f.Fuel > 400) { int z = Beat(f, f.Mission); if (z >= 0) { var e = Order(f, f.Mission, z); f.Since = w.Hour; if (e != "") f.Note = e; } } continue; }
            if (f.Path.Length == 0 && w.Hour - f.Since >= 72 || now) { int z = Beat(f, f.Mission); if (z >= 0 && z != f.Target) { var e = Order(f, f.Mission, z); if (e != "") f.Note = e; f.Since = w.Hour; } }
        }
    }
    void Strike(TaskForce f, List<Ship> l)
    {
        var zones = FleetOf(f)?.Zones ?? []; int power = ForcePower(f) + 1, best = -1; long bs = 0; foreach (var o in S.Forces) if (o.Port < 0 && o.Zone >= 0 && w.AtWar(f.Country, o.Country) && zones.Contains(o.Zone) && w.Intel.Sees(f.Country, o)) { int his = ForcePower(o) + 1; if (power * 1000L / his < 1300 - f.Engage) continue; if (his > bs) { bs = his; best = o.Zone; } }
        if (best >= 0 && (f.Port < 0 || f.Fuel > 400)) { if (f.Target == best && f.Port < 0) return; var e = Order(f, NavalMission.Strike, best); f.Note = e; f.Since = w.Hour; return; } if (f.Port < 0 && f.Path.Length == 0 && w.Hour - f.Since >= 24) { f.Target = -1; GoHome(f); }
    }
    /// <summary>Mines wear down enemy ships that pass; sweepers clear them.</summary>
    void Mines()
    {
        foreach (var f in S.Forces) if (f.Port < 0 && f.Path.Length == 0 && f.Zone >= 0 && f.Mission is NavalMission.Mines or NavalMission.Sweep && f.Port < 0 && f.Zone >= 0) { var m = S.Seas[f.Zone].Mines; int n = 0; foreach (var s in Of(f.Id)) n += f.Mission == NavalMission.Mines ? 2 + Def(s).Mines : 5 + Def(s).Sweep; if (f.Mission == NavalMission.Mines) m[f.Country] = Math.Min(1000, m.GetValueOrDefault(f.Country) + n); else foreach (int c in m.Keys.ToArray()) if (w.AtWar(f.Country, c)) { m[c] -= n; if (m[c] <= 0) m.Remove(c); } }
        for (int z = 0; z < S.Seas.Length; z++) { var m = S.Seas[z].Mines; if (m.Count == 0) continue; foreach (int c in m.Keys.ToArray()) { if (w.Hour % 24 == 3 && w.Day % 7 == 0 && --m[c] <= 0) { m.Remove(c); continue; } foreach (var f in S.Forces.ToArray()) { if (f.Zone != z || f.Port >= 0 || !w.AtWar(c, f.Country) || S.Rng.Combat.Next(1000) >= m[c] / 25) continue; var l = Of(f.Id); if (l.Count == 0) continue; var s = l[S.Rng.Combat.Next(l.Count)]; s.Hull -= S.Rng.Combat.Range(80, 420); var lost = new List<string>(); if (s.Hull <= 0) Sink(s, lost); w.Log("navy", lost.Count > 0 ? 2 : 1, new(lost.Count > 0 ? "log.mine_sunk" : "log.mine_hit", "#z" + z, s.Name), f.Country, -2 - z, -1, c); } } }
    }
    /// <summary>Badly hit ships of a player's force go home on their own, the rest stays on its mission.</summary>
    void Detach(TaskForce f, List<Ship> l)
    {
        if (f.Repair == 0 || l.Count < 2 || !f.Manual || !S.Countries[f.Country].HumanControlled) return; var bad = l.Where(s => s.Hull < f.Repair).ToList(); if (bad.Count == 0 || bad.Count == l.Count) return; var n = NewForce(S.Countries[f.Country], -1, ""); n.Zone = f.Zone; n.Fleet = f.Fleet; n.Manual = true; n.Mission = NavalMission.Repair; n.Phase = -f.Id; n.Fuel = f.Fuel; n.Fatigue = f.Fatigue; foreach (var s in bad) s.Force = n.Id; Touch(); GoHome(n);
    }
    /// <summary>Bombs on ships lying in a harbour.</summary>
    public void PortAttack(AirWing a, int region, long eff)
    {
        var here = S.Forces.Where(f => f.Port == region && w.AtWar(a.Country, f.Country) && Of(f.Id).Count > 0).ToList(); var r = S.Regions[region]; int k = (int)Bld.Port; if (w.AtWar(a.Country, r.Admin) && r.B[k] > 0) r.Dmg[k] = Math.Min(900, r.Dmg[k] + (int)Math.Min(60, eff / (4 * r.B[k]) + 1)); if (here.Count == 0) return; var t = here[S.Rng.Combat.Next(here.Count)]; var lost = new List<string>(); long hit = eff * (a.Type == Good.NavalPlanes ? 5 : 3) * 600 / (600 + r.Eff(Bld.AntiAirDefence) / 4 + Of(t.Id).Sum(s => Def(s).AntiAir) * 2); Damage(t, Of(t.Id), hit, lost); if (lost.Count > 0) w.Log("navy", 3, new("log.port_strike", "#r" + region, lost.Count), t.Country, w.Map.Regions[region].PortSector, -1, a.Country);
    }
    int Punch(Ship s, int c) { var d = Def(s); return (d.Attack + d.Torpedo / 2 + d.Planes) * s.Hull / 1000 * (600 + s.Exp * 8 / 10) / 1000 * (1000 + w.M(c, Mod.NavalCombat)) / 1000; }
    public int ForcePower(TaskForce f) { int p = 0; foreach (var s in Of(f.Id)) p += Punch(s, f.Country); return p; }
    void Zones()
    {
        for (int z = 0; z < S.Seas.Length; z++) { var s = S.Seas[z]; if (s.Presence.Count == 0) continue; foreach (int k in s.Presence.Keys.ToArray()) { int v = s.Presence[k] * 93 / 100; if (v < 5) s.Presence.Remove(k); else s.Presence[k] = v; } }
        foreach (var f in S.Forces) if (f.Zone >= 0 && f.Mission is not (NavalMission.Port or NavalMission.Repair)) { var p = S.Seas[f.Zone].Presence; int pw = ForcePower(f) / 6 + 6; p[f.Country] = Math.Min(3000, p.GetValueOrDefault(f.Country) + pw); }
        for (int z = 0; z < S.Seas.Length; z++) { var s = S.Seas[z]; long all = 0; long best = 0; short who = -1; foreach (var (c, v) in s.Presence) { long side = 0; foreach (var (o, q) in s.Presence) if (o == c || w.Allied(o, c)) side += q; all += v; if (side > best) { best = side; who = (short)c; } } s.Control = who; s.ControlShare = all < 25 ? 0 : (int)(best * 1000 / all); }
    }
    readonly List<TaskForce> here = [];
    void Fights()
    {
        for (int z = 0; z < S.Seas.Length; z++)
        {
            here.Clear(); foreach (var f in S.Forces) if (f.Zone == z && f.Port < 0) here.Add(f); if (here.Count < 2) continue; for (int i = 0; i < here.Count; i++) for (int j = i + 1; j < here.Count; j++) if (w.AtWar(here[i].Country, here[j].Country)) Meet(here[i], here[j], z);
        }
    }
    /// <summary>Search → contact → confirmation → decision → exchange of fire → disengagement → return or further patrol.</summary>
    void Meet(TaskForce a, TaskForce b, int z)
    {
        var A = Of(a.Id); var B = Of(b.Id); if (A.Count == 0 || B.Count == 0) return; var rng = S.Rng.Combat; var sea = S.Seas[z]; int see = w.Weather.Seeing(sea.Weather); bool subsA = A.All(s => s.Class == ShipClass.Submarine), subsB = B.All(s => s.Class == ShipClass.Submarine); if (subsA && subsB) return; var steps = new List<string> { "search" };
        int Look(TaskForce f, List<Ship> m, List<Ship> o) { int det = m.Max(s => Def(s).Detection) + m.Count / 2 + (f.Mission is NavalMission.Patrol or NavalMission.Recon or NavalMission.Blockade ? 10 : 0); int hide = o.Min(s => Def(s).Stealth) - o.Count + (o.Count > 0 && S.Forces.Find(x => x.Id == o[0].Force) is { } of && Talents.Has(Admiral(of), "silent") && o.All(s => s.Class == ShipClass.Submarine) ? 12 : 0); return Math.Clamp((det * (1000 + w.M(f.Country, Mod.Detection) + (Admiral(f)?.Coordination ?? 0) * 12 + (Talents.Has(Admiral(f), "scout") ? 150 : 0)) / 1000 - hide / 2 + airCover.GetValueOrDefault(z * 256 + f.Country) / 6) * see / 1000 * 900 / (300 + (int)Math.Sqrt(w.Map.Seas[z].Km2) / 3), 2, 85); }
        bool sa = rng.Next(100) < Look(a, A, B), sb = rng.Next(100) < Look(b, B, A); if (!sa && !sb) return; steps.Add("contact"); if (rng.Next(1000) > see && !(sa && sb)) return; steps.Add("confirmed"); int pa = ForcePower(a) + 1, pb = ForcePower(b) + 1; bool Wants(TaskForce f, int mine, int his) => mine * 1000 / his >= 1300 - f.Engage; bool wa = sa && Wants(a, pa, pb), wb = sb && Wants(b, pb, pa); if (!wa && !wb) return; int va = A.Min(s => Def(s).Speed), vb = B.Min(s => Def(s).Speed); if (!wa && va > vb + 2 && sa || !wb && vb > va + 2 && sb) { return; } steps.Add("engaged");
        var lossA = new List<string>(); var lossB = new List<string>(); var hitA = Fire(b, B, a, A, subsA, sb && !sa, see); var hitB = Fire(a, A, b, B, subsB, sa && !sb, see); Damage(a, A, hitA, lossA); Damage(b, B, hitB, lossB); steps.Add("disengaged"); a.Fatigue = Math.Min(1000, a.Fatigue + 80); b.Fatigue = Math.Min(1000, b.Fatigue + 80); S.Countries[a.Country].NavalExp += 2; S.Countries[b.Country].NavalExp += 2; foreach (var m in new[] { Admiral(a), Admiral(b) }) if (m != null) m.Experience += 12 * Military.Natures.Learning(m) / 1000; if (Of(a.Id).Count > 0 && hitA > hitB * 2) { GoHome(a); steps.Add("returned"); } if (Of(b.Id).Count > 0 && hitB > hitA * 2) { GoHome(b); steps.Add("returned"); }
        S.NavalReports.Add(new NavalReport { Hour = w.Hour, Zone = z, A = a.Country, B = b.Country, LossA = [.. lossA], LossB = [.. lossB], Result = lossA.Count < lossB.Count ? "a" : lossB.Count < lossA.Count ? "b" : "draw", Phases = [.. steps] }); if (S.NavalReports.Count > 800) S.NavalReports.RemoveRange(0, 200); if (lossA.Count + lossB.Count > 0) w.Log("navy", 2, new("log.naval_battle", "#z" + z, "$" + S.Countries[a.Country].Tag, lossA.Count, "$" + S.Countries[b.Country].Tag, lossB.Count), a.Country, -2 - z, -1, b.Country);
    }
    long Fire(TaskForce f, List<Ship> m, TaskForce tf, List<Ship> o, bool subs, bool surprise, int see)
    {
        var lead = Admiral(f); int gun = Talents.Has(lead, "gunner") ? 1100 : 1000, sub = Talents.Has(lead, "wolf") ? 1150 : 1000, asw = Talents.Has(lead, "guardian") ? 1150 : 1000, wings = Talents.Has(lead, "carrier") ? 1150 : 1000; long p = 0; foreach (var s in m) { var d = Def(s); long v = subs ? d.AntiSub * 5L * (1000 + w.M(f.Country, Mod.AntiSub)) / 1000 * asw / 1000 : s.Class == ShipClass.Submarine ? d.Torpedo * 3L * (1000 + w.M(f.Country, Mod.SubCombat)) / 1000 * sub / 1000 : ((d.Attack * 2L + d.Torpedo) * gun / 1000 + d.Planes * 6L * see / 1000 * wings / 1000) * (1000 + w.M(f.Country, Mod.NavalCombat)) / 1000; p += v * s.Hull / 1000 * (600 + s.Exp * 8 / 10) / 1000; s.Exp = Math.Min(1000, s.Exp + 3); } if (m.Any(s => Def(s).Planes > 0)) p = p * 1000 / (1000 + o.Sum(s => Def(s).AntiAir) * 2); return p * (surprise ? 13 : 10) / 10 * S.Rng.Combat.Range(600, 1500) / 1000 * (1000 - f.Fatigue / 3) / 1000 * (1000 + Skill(f, Admiral(f)?.Mobile ?? 0) * 20) / 1000;
    }
    int Skill(TaskForce f, int v) { int n = 0; if (f.Fleet >= 0) foreach (var o in S.Forces) if (o.Fleet == f.Fleet && o.Country == f.Country) n++; return n > FleetLimit ? v * FleetLimit / n : v; }
    void Damage(TaskForce f, List<Ship> l, long hit, List<string> lost)
    {
        hit = hit * (1000 - Skill(f, Admiral(f)?.Defence ?? 0) * 15 - (Talents.Has(Admiral(f), "iron") ? 100 : 0)) / 1000;
        // damage is spread over the ships, bigger ones attract more fire
        long tot = Math.Max(1, l.Sum(s => 300L + Def(s).Hull / 4)); foreach (var s in l.ToArray()) { var d = Def(s); long share = hit * (300 + d.Hull / 4) / tot * S.Rng.Combat.Range(300, 1900) / 1000; int k = (int)(share * 1000 / Math.Max(100, d.Hull)); s.Hull -= k; if (s.Hull <= 0) Sink(s, lost); }
    }
    public void Sink(Ship s, List<string>? lost = null) { lost?.Add(s.Name); var c = S.Countries[s.Country]; long men = Math.Min(c.Active, s.Crew); c.Active -= men; c.Dead += men * 7 / 10; c.Recruits += men - men * 7 / 10; S.Ships.Remove(s); w.ShipById.Remove(s.Id); Touch(); c.Flags["ships_lost"] = c.Flags.GetValueOrDefault("ships_lost") + 1; if (s.Class is ShipClass.Battleship or ShipClass.Carrier) { w.Log("navy", 3, new("log.sunk", s.Name, "@ship." + s.Class), c.Id); w.Shift(c, Ind.WarSupport, -12, new("cause.ship_lost", s.Name)); } }
    public void AirAttack(AirWing a, int zone, long eff)
    {
        airCover[zone * 256 + a.Country] = airCover.GetValueOrDefault(zone * 256 + a.Country) + (int)eff; var pr = S.Seas[zone].Presence; pr[a.Country] = Math.Min(3000, pr.GetValueOrDefault(a.Country) + (int)eff / 2); foreach (var f in S.Forces) if (f.Zone == zone && f.Port < 0 && w.AtWar(a.Country, f.Country)) { if (S.Rng.Combat.Next(100) > 25 + eff / 8) continue; var l = Of(f.Id); if (l.Count == 0) continue; long aa = l.Sum(s => Def(s).AntiAir); long hit = eff * (a.Type == Good.NavalPlanes ? 5 : 2) * 600 / (600 + aa * 4); var lost = new List<string>(); Damage(f, l, hit, lost); if (lost.Count > 0) w.Log("navy", 2, new("log.air_sunk", "#z" + zone, lost.Count), f.Country, -2 - zone, -1, a.Country); return; }
    }

    // ---------------------------------------------------------------- merchant shipping
    /// <summary>Amount of cargo lost when a shipment enters a zone with enemy raiders. Escorts and air cover lower the risk.</summary>
    public long ConvoyRisk(Shipment s, int zone)
    {
        long amount = s.Amount; var owner = S.Countries[s.Payer]; int storm = S.Seas[zone].Storm; if (storm > 880 && S.Rng.Misc.Next(1000) < 6) return Sunk(s, owner, zone, 1, -1);
        int raid = 0; short who = -1; foreach (var f in S.Forces) if (f.Zone == zone && f.Port < 0 && f.Mission is NavalMission.Raid or NavalMission.Blockade or NavalMission.Patrol && f.Zone == zone && (w.AtWar(f.Country, s.Payer) || w.AtWar(f.Country, s.Country))) { var l = Of(f.Id); foreach (var x in l) raid += (x.Class == ShipClass.Submarine ? 14 * (1000 + w.M(f.Country, Mod.SubCombat)) / 1000 : 8) * x.Hull / 1000 * (f.Mission == NavalMission.Raid ? 10 : f.Mission == NavalMission.Blockade ? 8 : 4) / 10; who = f.Country; } foreach (var (mc, mv) in S.Seas[zone].Mines) if (w.AtWar(mc, s.Payer)) { raid += mv / 12; if (who < 0) who = (short)mc; } if (raid == 0) return 0;
        int guard = 0; foreach (var f in S.Forces) if (f.Zone == zone && f.Port < 0 && (f.Country == s.Payer || w.Allied(f.Country, s.Payer)) && f.Mission is NavalMission.Escort or NavalMission.Patrol && f.Zone == zone) foreach (var x in Of(f.Id)) guard += (Def(x).AntiSub + 6) * x.Hull / 1000 * (f.Mission == NavalMission.Escort ? 10 : 5) / 10 * (1000 + w.M(f.Country, Mod.AntiSub)) / 1000; foreach (var (k, v) in airCover) if (k / 256 == zone && (k % 256 == s.Payer || w.Allied(k % 256, s.Payer))) guard += v / 3; guard = guard * (1000 + w.M(s.Payer, Mod.Convoys)) / 1000;
        int area = 400 + (int)Math.Sqrt(w.Map.Seas[zone].Km2) / 2; int chance = Math.Min(450, raid * 900 / (area + guard * 6 + raid)); if (S.Rng.Combat.Next(1000) >= chance) return 0; long ships = Math.Max(1, s.Ships * Math.Min(500, 120 + raid) / 1000 * S.Rng.Combat.Range(400, 1300) / 1000); if (guard > 40 && S.Rng.Combat.Next(1000) < Math.Min(500, guard)) { var sub = S.Forces.Where(f => f.Zone == zone && f.Port < 0 && w.AtWar(f.Country, s.Payer)).SelectMany(f => Of(f.Id)).Where(x => x.Class == ShipClass.Submarine).OrderBy(x => x.Hull).ThenBy(x => x.Id).FirstOrDefault(); if (sub != null) { sub.Hull -= 200 + guard; if (sub.Hull <= 0) Sink(sub); } } return Sunk(s, owner, zone, Math.Min(ships, s.Ships), who);
    }
    long Sunk(Shipment s, Country owner, int zone, long ships, int by) { if (s.Ships <= 0) return 0; long lost = s.Amount * ships / s.Ships; if (s.Good >= Good.SmallArms) lost = (lost + 999) / 1000 * 1000; lost = Math.Min(lost, s.Amount); s.Ships -= ships; owner.Merchants -= ships; owner.MerchantsBusy -= ships; owner.MerchantsLost += ships; S.Seas[zone].Sunk += ships; long men = Math.Min(S.Regions[owner.HomeCapital].Basic, ships * 40); S.Regions[owner.HomeCapital].Basic -= men; owner.CivilDead += men; w.Log("navy", 1, new("log.convoy", "#z" + zone, ships), owner.Id, -2 - zone, -1, by); return lost; }

    // ---------------------------------------------------------------- troops at sea
    public long ShipsFor(IEnumerable<Division> l) => l.Sum(d => 1 + w.Land.Stats(d).Weight * 2L);
    /// <summary>Everything that prevents a sea transport; each reason can be shown with a remedy.</summary>
    public List<Msg> CheckTransport(Country c, List<Division> l, int toRegion, int toSector, out int[] path, out int hours)
    {
        path = []; hours = 0; var e = new List<Msg>(); if (l.Count == 0) { e.Add(new("sea.no_units")); return e; } int r0 = l[0].Sector < 0 ? -1 : w.Map.SectorRegion[l[0].Sector]; if (l.Any(d => d.Sector < 0 || w.Map.SectorRegion[d.Sector] != r0)) { e.Add(new("sea.not_together")); return e; } var def = w.Map.Regions[r0]; if (def.PortZone < 0) { e.Add(new("sea.no_port")); return e; }
        if (l.Any(d => d.Mode is DivMode.Attack or DivMode.Embark or DivMode.Sail or DivMode.Training)) e.Add(new("sea.busy")); if (S.Regions[r0].Eff(Bld.Port) < 500 && w.Pass(c.Id, S.Regions[r0].Admin)) e.Add(new("sea.port_damaged", S.Regions[r0].Dmg[(int)Bld.Port] / 10)); if (!w.Pass(c.Id, S.Regions[r0].Admin) && !w.Diplomacy.Has(c.Id, S.Regions[r0].Admin, TreatyKind.PortAccess)) e.Add(new("sea.no_right")); int z = toRegion >= 0 ? w.Map.Regions[toRegion].PortZone : toSector >= 0 && w.Map.SectorZones[toSector].Length > 0 ? w.Map.SectorZones[toSector][0] : -1; if (z < 0) { e.Add(new("sea.no_coast")); return e; }
        path = SeaPath(c.Id, def.PortZone, z, true); if (path.Length == 0) { e.Add(new("navy.no_path")); return e; } int km = 0; for (int i = 0; i + 1 < path.Length; i++) km += w.Map.DistSeas(path[i], path[i + 1]); hours = 24 + km / 22 + 12; long need = ShipsFor(l), free = c.Merchants - c.MerchantsBusy; if (free < need) e.Add(new("sea.ships", need, free)); int worst = 0; foreach (int q in path) if (!w.Logistics.SeaOpen(q, c.Id)) worst++; if (worst > 0) e.Add(new("sea.unsafe", worst)); if (S.Seas[path[^1]].Storm > 700) e.Add(new("sea.storm")); return e;
    }
    public string Embark(Country c, List<Division> l, int toRegion, int toSector, int operation = -1)
    {
        var e = CheckTransport(c, l, toRegion, toSector, out var path, out _); e.RemoveAll(m => m.Key is "sea.unsafe" or "sea.storm"); if (e.Count > 0) return e[0].Key; long ships = ShipsFor(l); c.MerchantsBusy += ships; int port = w.Map.SectorRegion[l[0].Sector]; foreach (var d in l) { w.Land.Stop(d); d.Path = []; d.Mode = DivMode.Embark; d.Operation = operation >= 0 ? operation : d.Operation; } int lift = Math.Max(1, S.Regions[port].Eff(Bld.Port) / 1000); S.Convoys.Add(new TroopConvoy { Id = w.Id(), Country = c.Id, Divisions = l.Select(d => d.Id).ToArray(), Path = path, NextHour = w.Hour + 12 + (int)(ships * 3 / lift), From = port, ToRegion = toRegion, ToSector = toSector, Ships = ships, Operation = operation }); return "";
    }
    void Convoys()
    {
        for (int i = 0; i < S.Convoys.Count; i++)
        {
            var v = S.Convoys[i]; if (w.Hour < v.NextHour) continue; var c = S.Countries[v.Country]; var l = v.Divisions.Where(w.DivById.ContainsKey).Select(id => w.DivById[id]).ToList(); if (l.Count == 0) { c.MerchantsBusy = Math.Max(0, c.MerchantsBusy - v.Ships); S.Convoys.RemoveAt(i--); continue; }
            if (v.Phase == 0) { foreach (var d in l) { d.Mode = DivMode.Sail; w.MoveDivision(d, -1); } v.Phase = 1; v.Step = 0; v.NextHour = w.Hour + 6; continue; }
            if (v.Phase == 1 && v.Step < v.Path.Length - 1)
            {
                v.Step++; int z = v.Path[v.Step]; int raid = 0, guard = 0; short who = -1; foreach (var f in S.Forces) if (f.Zone == z && f.Port < 0) { if (w.AtWar(f.Country, v.Country)) { raid += ForcePower(f) / 4 + Of(f.Id).Count(s => s.Class == ShipClass.Submarine) * 8; who = f.Country; } else if (f.Country == v.Country || w.Allied(f.Country, v.Country)) guard += ForcePower(f) / 3 + Of(f.Id).Sum(s => Def(s).AntiSub) / 2; } if (raid > 0 && S.Rng.Combat.Next(1000) < Math.Min(500, raid * 600 / (200 + guard * 2 + raid))) { int part = S.Rng.Combat.Range(60, 260); long s0 = Math.Max(1, v.Ships * part / 1000); s0 = Math.Min(s0, v.Ships - 1); if (s0 > 0) { v.Ships -= s0; c.Merchants -= s0; c.MerchantsBusy -= s0; c.MerchantsLost += s0; } foreach (var d in l) { w.Land.Casualties(c, d, d.Men * part / 1000, null); for (int k = 0; k < 8; k++) { int n = d.Eq[k] * part / 1000; d.Eq[k] -= n; w.Lose(c.Id, (Good)((int)Good.SmallArms + k), n * 1000L); } d.Cohesion = Math.Max(10000, d.Cohesion - part * 60); } w.Log("navy", 3, new("log.troops_hit", "#z" + z, part / 10), c.Id, -2 - z, -1, who); }
                v.NextHour = w.Hour + (v.Step < v.Path.Length - 1 ? Math.Max(6, w.Map.DistSeas(v.Path[v.Step], v.Path[v.Step + 1]) / 22) : 8); continue;
            }
            // arrival: harbour, open beach or assault
            int sector = v.ToRegion >= 0 && S.Regions[v.ToRegion].Admin is var ad && w.Pass(v.Country, S.Control[w.Map.Regions[v.ToRegion].PortSector]) ? w.Map.Regions[v.ToRegion].PortSector : v.ToSector; if (sector < 0) { sector = w.Map.Regions[v.ToRegion].PortSector; }
            if (w.Pass(v.Country, S.Control[sector])) { foreach (var d in l) Ashore(d, sector); c.MerchantsBusy = Math.Max(0, c.MerchantsBusy - v.Ships); S.Convoys.RemoveAt(i--); continue; }
            if (!w.AtWar(v.Country, S.Control[sector])) { Back(v, l); continue; }
            if (S.Seas[v.Path[^1]].Storm > 700 && v.Phase == 1) { v.NextHour = w.Hour + 12; v.Note = "sea.storm"; continue; }
            bool foe = w.DivsAt[sector].Any(d => w.AtWar(d.Country, v.Country)); foreach (var d in l) { d.Expedition = (short)Math.Min(short.MaxValue, v.Path[^1]); if (foe) { if (v.Phase == 1) w.Land.Engage(d, sector); /* exhausted troops do not storm the beach again, they go home once nobody fights */ } else { Ashore(d, sector); w.Land.Capture(sector, v.Country); } } if (!foe) { c.MerchantsBusy = Math.Max(0, c.MerchantsBusy - v.Ships); S.Convoys.RemoveAt(i--); w.Log("navy", 3, new("log.landed", "$" + c.Tag, "#s" + sector), c.Id, sector); } else { v.Phase = 2; v.NextHour = w.Hour + 24; if (l.All(d => d.Mode != DivMode.Attack)) Back(v, l); }
        }
    }
    static void Clear(Division d) { d.Expedition = -1; d.Path = []; d.Target = -1; d.Progress = 0; }
    void Ashore(Division d, int sector) { Clear(d); d.Mode = DivMode.Hold; w.MoveDivision(d, sector); d.Entrench = 0; }
    void Back(TroopConvoy v, List<Division> l) { if (v.ToRegion == v.From) { v.ToSector = w.Map.Regions[v.From].PortSector; if (!w.Pass(v.Country, S.Control[v.ToSector])) { var f = new TaskForce { Country = v.Country, Zone = v.Path[^1] }; int r = HomePort(f); if (r < 0) { foreach (var d in l) w.Land.Surrender(d, null); return; } v.From = r; v.ToRegion = r; var p2 = SeaPath(v.Country, v.Path[^1], w.Map.Regions[r].PortZone); if (p2.Length > 0) v.Path = p2; v.Step = 0; } } else { v.Path = [.. v.Path.Reverse()]; v.ToRegion = v.From; v.ToSector = -1; v.Step = 0; } v.Phase = 1; v.NextHour = w.Hour + 24; foreach (var d in l) { Clear(d); d.Mode = DivMode.Sail; } }
    public void LandingFailed(Division d) { d.Mode = DivMode.Sail; d.Path = []; d.Target = -1; }
    public void LandingWon(Division d, int sector) { d.BusyUntil = 0; w.Log("navy", 3, new("log.landed", "$" + S.Countries[d.Country].Tag, "#s" + sector), d.Country, sector, d.Id); d.Expedition = -1; }

    // ---------------------------------------------------------------- lost ports
    public void PortLost(int region, int to)
    {
        foreach (var f in S.Forces.ToArray()) { if (f.Port != region || w.Pass(f.Country, to)) continue; f.Zone = w.Map.Regions[region].PortZone; f.Port = -1; f.Fuel = Math.Max(f.Fuel, 120); foreach (var s in Of(f.Id).ToArray()) if (s.Hull < 400) Sink(s); GoHome(f); if (f.DropPort < 0) foreach (var s in Of(f.Id).ToArray()) Sink(s); }
    }
    public void Dissolve(int c) { foreach (var s in S.Ships.Where(s => s.Country == c).ToArray()) Sink(s); S.Forces.RemoveAll(f => f.Country == c); w.ForceById = S.Forces.ToDictionary(f => f.Id); S.Countries[c].Merchants = 0; S.Countries[c].MerchantsBusy = 0; }
    /// <summary>The fleet of a defeated state: a third sails to a friend, a third is scuttled, the rest falls to the victor.</summary>
    public void Surrendered(int c, int winner) { int i = 0; foreach (var s in S.Ships.Where(s => s.Country == c).ToArray()) { if (winner >= 0 && i++ % 3 == 0 && s.Port >= 0) { var o = S.Countries[winner]; var me = S.Countries[c]; long men = Math.Min(me.Active, s.Crew); me.Active -= men; me.Recruits += men; long nw = Math.Min(o.Recruits, s.Crew); o.Recruits -= nw; o.Active += nw; s.Crew = (int)nw; s.Country = (short)winner; int port = w.RegionsOf[winner].Where(r => w.Map.Regions[r].PortZone >= 0).OrderBy(r => w.Map.DistRegions(r, s.Port)).ThenBy(r => r).FirstOrDefault(-1); if (port < 0) { Sink(s); continue; } var f = NewForce(o, port, ""); s.Force = f.Id; s.Port = port; Touch(); } else Sink(s); } S.Forces.RemoveAll(f => f.Country == c); w.ForceById = S.Forces.ToDictionary(f => f.Id); var m = S.Countries[c]; long give = Math.Max(0, m.Merchants - m.MerchantsBusy) / 2; if (winner >= 0) S.Countries[winner].Merchants += give; m.Merchants -= give; Touch(); }
    public void Evacuate(Country c, int host) { int port = w.RegionsOf[host].Where(r => w.Map.Regions[r].PortZone >= 0).OrderBy(r => w.Map.DistRegions(r, c.HomeCapital)).ThenBy(r => r).FirstOrDefault(-1); foreach (var f in S.Forces.Where(f => f.Country == c.Id).ToArray()) { if (port < 0) { foreach (var s in Of(f.Id).ToArray()) Sink(s); continue; } if (f.Port >= 0 && !w.Pass(c.Id, S.Regions[f.Port].Admin)) { f.Zone = w.Map.Regions[f.Port].PortZone; f.Port = -1; GoHome(f); if (f.DropPort < 0) { f.Port = port; f.Zone = -1; } } } }
}
