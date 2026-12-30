using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.AI;

/// <summary>Air wings and task forces of the planner.</summary>
public sealed partial class AiSystem
{
    void AirForce(Country c)
    {
        bool war = w.AnyWar(c.Id); if (w.Day % 7 == c.Id % 7) RaiseWings(c); if (!war) { if (w.Day % 7 == c.Id % 7) { bool fuel = w.National(c.Id, Good.Fuel) > c.Need[(int)Good.Fuel] * 25 + 2000; foreach (var a in S.Wings) if (a.Country == c.Id && !a.Manual) { a.Mission = fuel && a.Exp < 350 ? AirMission.Training : AirMission.Rest; a.Target = -1; } } return; }
        // zones ordered by importance: battles, seen enemies, own border; the middle region stands for its zone
        var spots = new SortedDictionary<int, long>(); void Spot(int r, long v) { r = Map.AirHub(r); spots[r] = spots.GetValueOrDefault(r) + v; } foreach (var b in S.Battles) if (b.Attacker == c.Id || b.Defender == c.Id || w.War.SameSide(c.Id, b.Attacker) || w.War.SameSide(c.Id, b.Defender)) Spot(Map.SectorRegion[b.Sector], b.Attacker == c.Id || b.Defender == c.Id ? 100 : 40); var fights = spots.Keys.ToHashSet(); foreach (var x in c.Contacts) if (x.Sector >= 0 && w.AtWar(c.Id, x.Country)) Spot(Map.SectorRegion[x.Sector], 4); if (spots.Count == 0) foreach (int r in w.RegionsOf[c.Id]) if (Border(c, r)) Spot(r, 1); spots.TryAdd(Map.AirHub(c.Capital), 2);
        var load = new Dictionary<(int, Good), int>(); var plants = new SortedDictionary<int, long>(); foreach (var z in Map.AirZones) { long v = 0; foreach (int r in z.Regions) if (w.AtWar(c.Id, S.Regions[r].Admin)) v += S.Regions[r].B[..10].Sum() * 10 - S.Regions[r].Eff(Bld.AntiAirDefence) / 100; if (v > 0) plants[z.Hub] = v; }
        foreach (var a in S.Wings)
        {
            if (a.Country != c.Id || a.Manual || a.ArriveAt > w.Hour) continue; if (a.Ready < 6 || a.Fatigue > 700) { a.Mission = AirMission.Rest; continue; } if (a.Type == Good.NavalPlanes) { Patrol(c, a); continue; }
            int set = w.Air.Missions(a), range = w.Air.Range(a); bool Can(AirMission x) => (set >> (int)x & 1) != 0; int Pick(SortedDictionary<int, long> from, out int near) { int best = -1; long bs = 0, nd = long.MaxValue; near = -1; foreach (var (r, v) in from) { int d = Map.DistRegions(a.Base, r); if (d < nd && v > 20) { nd = d; near = r; } if (d > range + 900) continue; int cover = w.Air.Coverage(a.Base, range, r, false); if (cover < 50) continue; long s = v * cover * 100 / (100 + load.GetValueOrDefault((r, a.Type))); if (s > bs) { bs = s; best = r; } } return best; }
            var m = AirMission.Rest; int best = -1, near = -1; switch (a.Type)
            {
                case Good.Fighters: best = Pick(spots, out near); m = AirMission.Superiority; break;
                case Good.ReconPlanes: best = Pick(spots, out near); m = AirMission.Recon; break;
                case Good.TransportPlanes: foreach (var d in S.Divisions) if (d.Isolated > 1 && d.Sector >= 0 && w.Allied(c.Id, d.Country) && w.Air.Coverage(a.Base, range, Map.SectorRegion[d.Sector], false) >= 50) { best = Map.AirHub(Map.SectorRegion[d.Sector]); break; } m = AirMission.SupplyDrop; if (best < 0) { a.Mission = AirMission.Rest; continue; } break;
                default: if (Can(AirMission.GroundSupport)) { best = Pick(spots, out near); m = AirMission.GroundSupport; } if (best < 0 || !fights.Contains(best)) { int city = Pick(plants, out int far); if (near < 0) near = far; if (city >= 0) { best = city; m = Can(AirMission.StrategicBombing) && !Can(AirMission.GroundSupport) ? AirMission.StrategicBombing : Can(AirMission.Interdiction) ? AirMission.Interdiction : AirMission.LogisticsStrike; } } break;
            }
            if (near >= 0 && w.Air.Coverage(a.Base, range, near, false) < 300 && Closer(c, a, near)) continue; if (best < 0 || w.Air.CanAssign(a, m, best, false) != "") { a.Mission = AirMission.Rest; continue; } a.Mission = m; a.Target = best; a.SeaTarget = false; load[(best, a.Type)] = load.GetValueOrDefault((best, a.Type)) + 60;
        }
    }
    bool Closer(Country c, AirWing a, int target) { int best = -1; long bs = Map.DistRegions(a.Base, target) - 150; for (int r = 0; r < w.R; r++) { if (S.Regions[r].Eff(Bld.Airfield) < 700 || !w.Pass(c.Id, S.Regions[r].Admin)) continue; int d = Map.DistRegions(r, target); if (d < 120 || d >= bs) continue; if (Map.DistRegions(a.Base, r) > w.Air.Range(a) * 2) continue; bs = d; best = r; } return best >= 0 && w.Air.Transfer(a, best) == ""; }
    void Patrol(Country c, AirWing a) { int best = -1; long bs = 0; int range = w.Air.Range(a); for (int z = 0; z < Map.Seas.Length; z++) { if (Map.DistRegionSea(a.Base, z) > range) continue; var s = S.Seas[z]; long v = 1; foreach (var (o, p) in s.Presence) if (w.AtWar(c.Id, o)) v += p; v += s.Sunk; if (v > bs) { bs = v; best = z; } } if (best < 0) { a.Mission = AirMission.Rest; return; } a.Mission = AirMission.NavalPatrol; a.Target = best; a.SeaTarget = true; }
    void RaiseWings(Country c)
    {
        foreach (var g in new[] { Good.Fighters, Good.Bombers, Good.NavalPlanes, Good.TransportPlanes, Good.ReconPlanes }) for (int role = 0; role < w.Bureau.RoleCount(g); role++)
        {
            long stock = w.National(c.Id, g) / 1000; if (stock < 50) break; if (role > 0) stock = Math.Min(stock, w.Bureau.Spare(c, g, role)); int weak = 0; foreach (var a in S.Wings) if (a.Country == c.Id && a.Type == g && (role == 0 || a.Role == role)) weak += a.Max - a.Planes; if (stock - weak < 50 || role == 0 && w.Bureau.Spare(c, g, 0) < 50) continue;
            int best = -1; long bs = long.MinValue; foreach (int r in w.RegionsOf[c.Id]) { if (S.Regions[r].Eff(Bld.Airfield) < 900 || S.Regions[r].Owner != c.Id) continue; int used = 0; foreach (var a in S.Wings) if (a.Base == r) used += a.Max; if (used + 100 > w.Air.Parking(r) * 3 / 2) continue; long s = S.Regions[r].B[(int)Bld.Airfield] * 100 - Map.DistRegions(r, c.Capital) / 4 + w.Stock(r, g) / 100; if (s > bs) { bs = s; best = r; } } if (best >= 0) w.Air.Raise(c, g, best, w.Commands.WingName(c, g), role);
        }
    }

    // ---------------------------------------------------------------- navy
    void Fleet(Country c)
    {
        bool war = w.AnyWar(c.Id); var ports = new List<int>(); var foePorts = new SortedSet<int>(); if (war) for (int r = 0; r < w.R; r++) { int z = Map.Regions[r].PortZone; if (z >= 0 && w.AtWar(c.Id, S.Regions[r].Admin) && S.Regions[r].B[(int)Bld.Port] >= 2) foePorts.Add(z); } foreach (int r in w.RegionsOf[c.Id]) if (Map.Regions[r].PortZone >= 0) ports.Add(Map.Regions[r].PortZone);
        var lanes = new SortedDictionary<int, int>(); if (war) foreach (var s in S.Shipments) if (s.Payer == c.Id && s.Ships > 0 && s.State != ShipState.Returning) for (int i = s.Step; i < s.Path.Length; i++) if (s.Path[i] >= w.R) { int z = s.Path[i] - w.R; lanes[z] = lanes.GetValueOrDefault(z) + (int)s.Ships + (int)Math.Min(20, S.Seas[z].Sunk); }
        var cross = war ? Crossing(c) : []; int guard = 0, first = 0; foreach (var f in S.Forces)
        {
            if (f.Country != c.Id || f.Manual && c.HumanControlled) continue; var l = w.Navy.Ships(f); if (l.Count == 0) continue; if (!war) { if (f.Port >= 0) f.Mission = l.Average(s => s.Exp) < 350 && w.National(c.Id, Good.Fuel) > c.Need[(int)Good.Fuel] * 30 + 3000 ? NavalMission.Training : NavalMission.Port; else w.Navy.Order(f, NavalMission.Port, -1); continue; }
            if (f.Port < 0 && f.DropPort >= 0) continue; if (f.Port >= 0 && (f.Fuel < 700 || f.Fatigue > 200 || l.Sum(s => s.Hull) / l.Count < 750)) { f.Mission = NavalMission.Repair; continue; } if (f.Port < 0 && f.Path.Length > 0) continue; bool subs = l.All(s => s.Class == ShipClass.Submarine), light = !subs && l.All(s => s.Class is ShipClass.Destroyer or ShipClass.Escort); int from = f.Zone >= 0 ? f.Zone : Map.Regions[f.Port].PortZone; int best = -1; long bs = long.MinValue;
            if (subs) { foreach (int p in foePorts) foreach (int z in Map.Seas[p].Links.Select(x => x.zone).Append(p)) { long s = 3000 - Map.DistSeas(from, z) / 2 + StableHash.Of(f.Id + ":" + z + ":" + w.Day / 21) % 1400 - Danger(c, z) * 2; if (s > bs) { bs = s; best = z; } } if (best >= 0) w.Navy.Order(f, NavalMission.Raid, best); }
            else if (light) { int k = guard++; var top = lanes.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Select(x => x.Key).ToList(); best = cross.Count > 0 && k % 2 == 0 ? cross[first++ % cross.Count] : top.Count > 0 ? top[k % Math.Min(top.Count, 12)] : ports.Count > 0 ? ports[k % ports.Count] : -1; if (best >= 0) w.Navy.Order(f, NavalMission.Escort, best); }
            else { int pw = w.Navy.ForcePower(f); foreach (int z in foePorts.Concat(foePorts.SelectMany(p => Map.Seas[p].Links.Select(x => x.zone))).Concat(ports).Concat(cross).Distinct()) { long d = Danger(c, z); if (d * 6 > pw * (13 - Caution / 100) / 10 + 60) continue; long s = 2500 - Map.DistSeas(from, z) + (foePorts.Contains(z) ? 700 : 0) + (ports.Contains(z) ? 400 : 0) + (cross.Contains(z) ? 1500 : 0) + Math.Min(600, d * 3) - S.Forces.Count(o => o.Country == c.Id && o.Id != f.Id && (o.Target == z || o.Zone == z)) * 500; if (s > bs) { bs = s; best = z; } } if (best >= 0) { f.Engage = c.Plan.Goal == "attack" ? 350 : 200; w.Navy.Order(f, foePorts.Contains(best) && !cross.Contains(best) ? NavalMission.Blockade : NavalMission.Patrol, best); } }
        }
    }
    long Danger(Country c, int zone) { long v = 0; foreach (var (o, p) in S.Seas[zone].Presence) if (w.AtWar(c.Id, o)) v += p; return v; }
}
