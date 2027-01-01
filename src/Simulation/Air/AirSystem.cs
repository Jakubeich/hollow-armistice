using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Air;

/// <summary>Air operations in windows of six hours: readiness, runway, fuel, range, weather, combat and effects on land and sea.</summary>
public sealed class AirSystem(WorldSim w)
{
    WorldState S => w.S;
    /// <summary>AvailableSorties = min(ReadyAircraft, AvailableCrews, RunwayCapacity, FuelSupportedFlights).</summary>
    public static int AvailableSorties(int ready, int crews, int runway, int fuelFlights) => Math.Max(0, Math.Min(Math.Min(ready, crews), Math.Min(runway, fuelFlights)));
    public int Runway(int region) => S.Regions[region].Eff(Bld.Airfield) * 60 / 1000;
    public int Parking(int region) => S.Regions[region].B[(int)Bld.Airfield] * 200;
    /// <summary>Range of the aircraft of one role the country really has, km.</summary>
    public int Range(int c, Good t, int role = 0) => BaseRange(t) * (1000 + w.M(c, Mod.AirRange)) / 1000 * w.Bureau.Field(S.Countries[c], t, role).V[(int)Val.Range] / 1000;
    public static int BaseRange(Good t) => t switch { Good.Fighters => 750, Good.Bombers => 1700, Good.TransportPlanes => 2000, Good.NavalPlanes => 1100, _ => 1600 };
    public int Range(AirWing a) => Range(a.Country, a.Type, a.Role);
    public int Distance(AirWing a, int target, bool sea) => sea ? w.Map.DistRegionSea(a.Base, target) : w.Map.DistRegions(a.Base, target);
    static int Part(int km, int range, int km2) { int rad = Math.Max(20, (int)Math.Sqrt(km2 / 3.14)); return Math.Clamp((range - km + rad) * 500 / rad, 0, 1000); }
    /// <summary>Share of an air zone, or of a sea, the wing can reach from its base; the rest of the zone is out of its range. The efficiency of every mission follows it.</summary>
    public int Coverage(int from, int range, int target, bool sea)
    {
        if (sea) return Part(w.Map.DistRegionSea(from, target), range, w.Map.Seas[target].Km2); var z = w.Map.AirZoneAt(target); long v = 0, all = 0; foreach (int r in z.Regions) { int km2 = Math.Max(1, w.Map.Regions[r].Km2); v += (long)Part(w.Map.DistRegions(from, r), range, km2) * km2; all += km2; } return (int)(v / all);
    }
    public int Coverage(AirWing a) => a.Target < 0 ? 0 : Coverage(a.Base, Range(a), a.Target, a.SeaTarget);
    /// <summary>Missions the aircraft of a wing are equipped for.</summary>
    public int Missions(AirWing a) => w.Bureau.Field(S.Countries[a.Country], a.Type, a.Role).Set;
    public int Support(int region, int country) { int v = 0; foreach (var (k, x) in S.AirSupport) { int r = k / w.N; if (r < region) continue; if (r > region) break; int c = k % w.N; if (c == country || w.Allied(c, country)) v += x; } return Math.Min(400, v); }
    public string CanAssign(AirWing a, AirMission m, int target, bool sea)
    {
        if (a.ArriveAt > w.Hour) return "air.in_transfer"; if (m is AirMission.Rest or AirMission.Training) return ""; if (target < 0) return "air.no_target"; if (m != AirMission.Transfer && sea != Marine(m) && !(m is AirMission.Recon or AirMission.Superiority)) return "air.wrong_place"; if (m == AirMission.Transfer) { if (sea || S.Regions[target].Eff(Bld.Airfield) < 300 || !w.Pass(a.Country, S.Regions[target].Admin) && !w.Diplomacy.Has(a.Country, S.Regions[target].Admin, TreatyKind.AirAccess)) return "air.no_field"; if (Distance(a, target, false) > Range(a) * 2) return "air.range"; return ""; }
        if ((Missions(a) >> (int)m & 1) == 0) return "air.wrong_type"; return Coverage(a.Base, Range(a), target, sea) < 50 ? "air.range" : "";
    }
    /// <summary>What keeps the whole wing on the ground whatever the weather and the time of day; empty when it could take off.</summary>
    public string Grounded(AirWing a) => a.Ready <= 0 || a.Crews <= 0 ? "air.none_ready" : Runway(a.Base) == 0 ? "air.runway" : w.Stock(a.Base, Good.Fuel) < w.Val("air_sortie_fuel") * 4L ? "air.fuel" : "";
    static bool Marine(AirMission m) => m is AirMission.NavalPatrol or AirMission.EscortSea;
    bool Over(AirWing a, AirWing o) => o.SeaTarget == a.SeaTarget && o.Target >= 0 && (a.SeaTarget ? o.Target == a.Target : w.Map.AirZoneOf[o.Target] == w.Map.AirZoneOf[a.Target]);
    bool Reaches(AirWing a, int region, int range) => Part(w.Map.DistRegions(a.Base, region), range, Math.Max(1, w.Map.Regions[region].Km2)) > 0;
    bool Helps(AirWing a, Battle b) => w.Allied(a.Country, b.Attacker) || w.Allied(a.Country, b.Defender);
    readonly SortedSet<int> fights = [];
    /// <summary>Regions of the zone where the wing has battles to support.</summary>
    void Fights(AirWing a, int zone, int range) { fights.Clear(); foreach (var b in S.Battles) { int r = w.Map.SectorRegion[b.Sector]; if (w.Map.AirZoneOf[r] == zone && Helps(a, b) && Reaches(a, r, range)) fights.Add(r); } }
    /// <summary>Region of the zone the mission is flown against, -1 when there is nothing to do. Bombers prefer places worth bombing.</summary>
    int Goal(AirWing a, AirMission m, bool pick)
    {
        int hub = a.Target; if (a.SeaTarget || Fighter(m) || m is AirMission.Recon) return hub; var z = w.Map.AirZoneAt(hub); int range = Range(a); if (m == AirMission.GroundSupport) { Fights(a, z.Id, range); return fights.Count == 0 ? -1 : fights.Min; }
        long sum = 0; int best = -1; var l = new List<(int r, long v)>(); foreach (int r in z.Regions)
        {
            var x = S.Regions[r]; if (!Reaches(a, r, range)) continue; long v = 0; switch (m)
            {
                case AirMission.Airlift or AirMission.SupplyDrop: foreach (int s in w.Map.Regions[r].Sectors) foreach (var d in w.DivsAt[s]) if ((d.Country == a.Country || w.Allied(d.Country, a.Country)) && (d.Supply <= 900 || d.Isolated > 0)) v += 1 + d.Isolated; if (v == 0 && m == AirMission.Airlift && r != a.Base && w.Pass(a.Country, x.Admin)) v = 1; if (v > sum) { sum = v; best = r; } continue;
                case AirMission.PortStrike: if (w.Map.Regions[r].PortZone >= 0) foreach (var f in S.Forces) if (f.Port == r && w.AtWar(a.Country, f.Country)) v += 5; break;
                case AirMission.StrategicBombing: if (w.AtWar(a.Country, x.Admin)) v = 1 + 3 * (x.B[(int)Bld.ArmsFactory] + x.B[(int)Bld.VehiclePlant] + x.B[(int)Bld.AircraftPlant]) + 2 * (x.B[(int)Bld.PowerPlant] + x.B[(int)Bld.Refinery] + x.B[(int)Bld.Shipyard]); break;
                default: if (w.AtWar(a.Country, x.Admin)) { v = 1 + x.B[(int)Bld.Railway]; foreach (int s in w.Map.Regions[r].Sectors) foreach (var d in w.DivsAt[s]) if (w.AtWar(a.Country, d.Country)) v += 3; } break;
            }
            if (v > 0) { l.Add((r, v)); sum += v; }
        }
        if (l.Count == 0) return best; if (!pick) return l[0].r; long k = S.Rng.Combat.Next((int)Math.Min(int.MaxValue, sum)); foreach (var (r, v) in l) { if (k < v) return r; k -= v; } return l[^1].r;
    }
    /// <summary>A wing with several missions flies those that have work in its zone, in turn when there are more.</summary>
    AirMission Choose(AirWing a)
    {
        var use = new List<AirMission>(); var all = new List<AirMission>(); bool Enemy(Func<AirWing, bool> f) { foreach (var o in S.Wings) if (w.AtWar(a.Country, o.Country) && Over(a, o) && f(o)) return true; return false; }
        for (int i = 1; i < 31; i++) { if ((a.Set >> i & 1) == 0) continue; var m = (AirMission)i; if (CanAssign(a, m, a.Target, a.SeaTarget) != "") continue; all.Add(m); bool work = a.SeaTarget || m switch { AirMission.Superiority => Enemy(_ => true), AirMission.Defence => Enemy(o => o.Type != Good.Fighters), AirMission.Escort => S.Wings.Any(o => o.Type != Good.Fighters && w.Allied(a.Country, o.Country) && Over(a, o)), AirMission.Recon => true, _ => Goal(a, m, false) >= 0 }; if (work) use.Add(m); }
        var l = use.Count > 0 ? use : all; return l.Count == 0 ? a.Mission : l[(int)((w.Hour / 6 + a.Id) % l.Count)];
    }
    /// <summary>Power counts all effects of a flight, Air its strength against other aircraft, Tough how much it stands.</summary>
    sealed class Flight { public AirWing A = null!; public int N; public long Power, Air; public int Tough, Loss, Place, Range; public int[] V = []; }
    static int Rate(int[] v, params (Val k, int n)[] w) { long s = 0; int all = 0; foreach (var (k, n) in w) { s += (long)v[(int)k] * n; all += n; } return (int)(s / all); }
    public void Step()
    {
        S.AirSupport.Clear(); foreach (var r in S.Regions) { r.AirCover = r.AirCover * 7 / 10; if (r.AirCover < 30) r.AirSide = -1; } if (S.Wings.Count == 0) return;
        var runway = new Dictionary<int, int>(); var groups = new SortedDictionary<int, List<Flight>>();
        foreach (var a in S.Wings)
        {
            var c = S.Countries[a.Country]; a.LastSorties = 0; a.Limit = ""; if (a.Target >= 0 && !a.SeaTarget) a.Target = w.Map.AirHub(a.Target); if (a.ArriveAt > w.Hour) { a.Limit = "air.in_transfer"; continue; } if (a.NextBase >= 0) { a.Base = a.NextBase; a.NextBase = -1; }
            // ground crews: repairs need spare parts from the base
            var v = w.Bureau.Field(c, a.Type, a.Role).V; int broken = a.Planes - a.Ready; if (broken > 0) { long sp = w.Consume(a.Country, a.Base, Good.SpareParts, Math.Max(20, broken * 4)); a.Ready = Math.Min(a.Planes, a.Ready + Math.Max(1, (int)(broken * (sp > 0 ? 30L : 8) * (1000 + w.M(a.Country, Mod.Repair)) / 100000 * v[(int)Val.Reliability] / 1000))); } if (a.Crews < a.Planes && c.Recruits > 100) { int n = Math.Min(a.Planes - a.Crews, 3); a.Crews += n; c.Recruits -= n * 5; c.Active += n * 5; }
            if (a.Planes < a.Max && a.Refill > 0) { ref long st = ref w.Stock(a.Base, a.Type); long n = Math.Min(Math.Min(a.Max - a.Planes, a.Refill * 4), st / 1000); if (n > 0) n = Math.Min(n, w.Bureau.Spare(c, a.Type, a.Role)); if (n > 0) { st -= n * 1000; a.Planes += (int)n; a.Ready += (int)n; } }
            if (a.Mission is AirMission.Rest or AirMission.Transfer) { a.Fatigue = Math.Max(0, a.Fatigue - 60); if (a.Mission == AirMission.Transfer) a.Mission = AirMission.Rest; continue; } if (a.Mission == AirMission.Training) { long f = w.Consume(a.Country, a.Base, Good.Fuel, a.Ready); if (f > 0) { a.Exp = Math.Min(450, a.Exp + (w.Hour % 24 < 6 ? 2 : 0)); a.Fatigue = Math.Min(1000, a.Fatigue + 10); if (w.Hour % 24 < 6 && (w.Day + a.Id) % 10 == 0 && a.Ready >= 30) c.AirExp = Math.Min(ExpCap, c.AirExp + 1); } if (a.Fatigue > 400) a.Fatigue -= 25; continue; }
            if (a.Set != 0) a.Mission = Choose(a); var e = CanAssign(a, a.Mission, a.Target, a.SeaTarget); if (e != "") { a.Limit = e; continue; } if (a.Fatigue > 850) { a.Limit = "air.tired"; a.Fatigue -= 50; continue; }
            int place = Goal(a, a.Mission, true); if (place < 0) { a.Limit = "air.no_work"; a.Fatigue = Math.Max(0, a.Fatigue - 40); continue; } int reach = Range(a), cover = Coverage(a.Base, reach, a.Target, a.SeaTarget);
            if (!runway.TryGetValue(a.Base, out int rw)) rw = Runway(a.Base); var wx = a.SeaTarget ? S.Seas[a.Target].Weather : S.Regions[place].Weather; int fly = Math.Min(w.Weather.Flying(wx), w.Weather.Flying(S.Regions[a.Base].Weather)); bool night = !GameClock.IsDay(w.Now, (int)w.Map.Regions[a.Base].Lat, (int)(w.Map.Regions[a.Base].X + w.Map.LonCut)); if (night) fly = fly * Math.Min(900, (a.Type == Good.Bombers ? 500 : 200) + v[(int)Val.Night]) / 1000;
            int per = w.Val("air_sortie_fuel") * (a.Type is Good.Bombers or Good.TransportPlanes ? 2 : 1) * (500 + Math.Min(reach, Distance(a, a.SeaTarget ? a.Target : place, a.SeaTarget))) / 700 * v[(int)Val.Fuel] / 1000 + 1; long fuel = w.Stock(a.Base, Good.Fuel); int ready = a.Ready * fly / 1000; int n2 = AvailableSorties(ready, a.Crews, rw, (int)Math.Min(100000, fuel / per)); a.Limit = n2 == 0 ? fly < 250 ? "air.weather" : fuel < per ? "air.fuel" : rw == 0 ? "air.runway" : "air.none_ready" : n2 == rw && rw < ready ? "air.runway" : n2 < ready && n2 < a.Crews ? "air.fuel" : ""; if (n2 <= 0) continue;
            runway[a.Base] = rw - n2; w.Consume(a.Country, a.Base, Good.Fuel, (long)n2 * per); a.LastSorties = n2; a.LastFlight = w.Hour; a.Fatigue = Math.Min(1000, a.Fatigue + 30 + n2 * 30 / Math.Max(1, a.Planes)); long q = c.Quality[(int)a.Type]; long pow = (long)n2 * q / 1000 * (600 + a.Exp * 8 / 10) / 1000 * (1000 - a.Fatigue / 3) / 1000 * (1000 + w.M(a.Country, Mod.AirCombat)) / 1000 * cover / 1000;
            int key = a.SeaTarget ? w.Map.AirZones.Length + a.Target : w.Map.AirZoneOf[a.Target]; if (!groups.TryGetValue(key, out var g)) groups[key] = g = []; g.Add(new Flight { A = a, N = n2, Power = pow, V = v, Range = reach, Place = place, Air = pow * Rate(v, (Val.AirAttack, 5), (Val.AirDefence, 1), (Val.Agility, 2), (Val.Speed, 2)) / 1000, Tough = Math.Max(300, Rate(v, (Val.AirDefence, 6), (Val.Agility, 2), (Val.Speed, 2))) });
        }
        foreach (var (key, g) in groups) Resolve(key, g);
    }
    public const int ExpCap = 5000;
    static bool Fighter(AirMission m) => m is AirMission.Superiority or AirMission.Defence or AirMission.Escort;
    void Resolve(int key, List<Flight> g)
    {
        bool sea = key >= w.Map.AirZones.Length; var zone = sea ? null : w.Map.AirZones[key]; var rng = S.Rng.Combat; int guns = 0; if (zone != null) foreach (int r in zone.Regions) guns += S.Regions[r].Eff(Bld.AntiAirDefence);
        long Weight(Flight o) => Fighter(o.A.Mission) || o.A.Type == Good.Fighters ? o.Air * 10 : o.Air * 2;
        foreach (var f in g)
        {
            long foe = 0, friend = 1; foreach (var o in g) if (w.AtWar(f.A.Country, o.A.Country)) foe += Weight(o); else if (o.A.Country == f.A.Country || w.Allied(f.A.Country, o.A.Country)) friend += Weight(o);
            // bombers fly into the guns of their goal, fighters meet those of the whole zone
            int aa = 0; if (!sea && S.Regions[f.Place].Admin is var ad && w.AtWar(f.A.Country, ad)) aa = (Fighter(f.A.Mission) ? guns / zone!.Regions.Length : S.Regions[f.Place].Eff(Bld.AntiAirDefence)) * 6 / 1000 * (1000 + w.M(ad, Mod.AntiAirFire)) / 1000; int rate = foe == 0 ? 0 : (int)Math.Min(130, foe * 55 / (friend + 1)); if (f.A.Type != Good.Fighters) rate = rate * 13 / 10; rate = rate * 1000 / f.Tough; aa = aa * 1000 / f.Tough; long loss = f.N * (long)(rate + aa) * rng.Range(600, 1400) / 1000 + f.A.RestLoss + f.N * 1000L / Math.Max(300, f.V[(int)Val.Reliability]); f.A.RestLoss = loss % 1000; f.Loss = (int)Math.Min(f.N, loss / 1000);
        }
        // both sides are applied after all results are known
        long best = 0; short top = -1; if (!sea) foreach (var f in g) { if (f.A.Type != Good.Fighters) continue; long net = 0; foreach (var o in g) if (o.A.Type == Good.Fighters) net += w.AtWar(f.A.Country, o.A.Country) ? -o.Air : o.A.Country == f.A.Country || w.Allied(f.A.Country, o.A.Country) ? o.Air : 0; if (net > best) { best = net; top = f.A.Country; } }
        foreach (var f in g)
        {
            var a = f.A; var c = S.Countries[a.Country]; int dead = f.Loss * 6 / 10; a.Planes -= f.Loss; a.Ready = Math.Max(0, a.Ready - f.Loss - f.N * 4 / 100); a.Crews = Math.Max(0, a.Crews - dead); a.Lost += f.Loss; long men = Math.Min(c.Active, dead * 5L); c.Active -= men; c.Dead += men; w.Lose(a.Country, a.Type, f.Loss * 1000L); if (f.Loss > 0) { a.Exp = Math.Min(1000, a.Exp + 4); c.AirExp = Math.Min(ExpCap, c.AirExp + f.Loss); }
        }
        // rule of the sky holds for the whole zone; a big zone needs more fighters
        if (zone != null && top >= 0) { int gain = (int)Math.Min(1000, best * 5 * Math.Clamp(300_000 / Math.Max(1, zone.Km2 / 1000), 400, 1600) / 1000); foreach (int q in zone.Regions) { var r = S.Regions[q]; r.AirSide = top; r.AirCover = Math.Min(1000, r.AirCover + gain); } }
        foreach (var f in g)
        {
            var a = f.A; int left = f.N - f.Loss; if (left <= 0) continue; bool contested = false; foreach (var o in g) if (w.AtWar(a.Country, o.A.Country) && o.A.Type == Good.Fighters && o.Air * 2 > f.Air) contested = true; long eff = f.Power * left / f.N * (contested ? 5 : 10) / 10; long As(Val k) => eff * f.V[(int)k] / 1000;
            switch (a.Mission)
            {
                case AirMission.GroundSupport when !sea: { Fights(a, key, f.Range); long all = As(Val.Ground) * (a.Type == Good.Bombers ? 3 : 2) / 2 * (1000 + w.M(a.Country, Mod.AirSupport)) / 1000; foreach (int r in fights) { int k = r * w.N + a.Country; S.AirSupport[k] = (int)Math.Min(350, S.AirSupport.GetValueOrDefault(k) + all * 10 / (7 + 3 * fights.Count)); } break; }
                case AirMission.Interdiction when !sea: { eff = As(Val.Ground); var r = S.Regions[f.Place]; if (!w.AtWar(a.Country, r.Admin)) break; r.Interdiction = (int)Math.Min(800, r.Interdiction + eff * 2); int[] hit = [(int)Bld.Railway, (int)Bld.Bridge, (int)Bld.PowerPlant, (int)Bld.Refinery, (int)Bld.ArmsFactory, (int)Bld.Airfield, (int)Bld.Port]; int b = hit[rng.Next(hit.Length)]; if (r.B[b] > 0) { long whole = 1000 - Math.Min(900, r.Dmg[b]); r.Dmg[b] += (int)((eff * whole * whole / (w.Val("bomb_spread") * r.B[b]) + 500) / 1000); } long dead = Math.Min(r.Dependents / 2000, eff * 2); r.Dependents -= dead; S.Countries[r.Admin].CivilDead += dead; if (dead > 0 && eff > 40) w.Shift(S.Countries[r.Admin], Ind.Weariness, 1, new("cause.bombing")); break; }
                case AirMission.StrategicBombing or AirMission.LogisticsStrike when !sea:
                    {
                        var r = S.Regions[f.Place]; if (!w.AtWar(a.Country, r.Admin)) break; bool rail = a.Mission == AirMission.LogisticsStrike; eff = As(rail ? Val.Ground : Val.Bombing); if (rail) r.Interdiction = (int)Math.Min(900, r.Interdiction + eff * 3); Bld[] hit = rail ? [Bld.Railway, Bld.Railway, Bld.Bridge, Bld.Road] : [Bld.ArmsFactory, Bld.PowerPlant, Bld.Refinery, Bld.Shipyard, Bld.ArmsFactory]; int b = (int)hit[rng.Next(hit.Length)]; if (r.B[b] > 0) { long whole = 1000 - Math.Min(900, r.Dmg[b]); r.Dmg[b] += (int)((eff * whole * whole * 5 / 4 / (w.Val("bomb_spread") * r.B[b]) + 500) / 1000); }
                        long dead = rail ? 0 : Math.Min(r.Dependents / 2000, eff * 3); r.Dependents -= dead; S.Countries[r.Admin].CivilDead += dead; if (dead > 0 && eff > 40) w.Shift(S.Countries[r.Admin], Ind.Weariness, 1, new("cause.bombing")); break;
                    }
                case AirMission.PortStrike when !sea: w.Navy.PortAttack(a, f.Place, As(Val.Naval)); break;
                case AirMission.Recon: if (sea) w.Intel.AirRecon(a.Country, a.Target, true, (int)Math.Min(1000, 300 + As(Val.Scout) * 8)); else foreach (int r in zone!.Regions) if (Reaches(a, r, f.Range)) w.Intel.AirRecon(a.Country, r, false, (int)Math.Min(1000, 200 + As(Val.Scout) * 8)); break;
                case AirMission.NavalPatrol when sea: w.Navy.AirAttack(a, a.Target, As(Val.Naval)); break;
                case AirMission.EscortSea when sea: w.Navy.AddAirCover(a.Target, a.Country, (int)eff); break;
                case AirMission.Airlift: case AirMission.SupplyDrop: Drop(a, f.Place, (int)(left * (long)f.V[(int)Val.Cargo] / 1000)); break;
            }
        }
    }
    /// <summary>Transport aircraft move real supplies from the stock of their base straight to cut-off troops.</summary>
    void Drop(AirWing a, int region, int flights)
    {
        long room = flights * 25L; foreach (int s in w.Map.Regions[region].Sectors) foreach (var d in w.DivsAt[s]) { if (d.Country != a.Country && !w.Allied(d.Country, a.Country) || d.Supply > 900 && d.Isolated == 0) continue; var st = w.Land.Stats(d); for (int k = 0; k < 2 && room > 0; k++) { long want = Math.Min(room, Math.Max(0, (k == 0 ? st.Supply[0] : st.MunFight) * 5 - d.Store[k])); ref long q = ref w.Stock(a.Base, Military.LandSystem.StoreGoods[k]); long v = Math.Min(want, q); q -= v; d.Store[k] += v; room -= v; } if (room <= 0) return; }
        if (room > 0 && w.Pass(a.Country, S.Regions[region].Admin) && region != a.Base) foreach (var g in new[] { Good.Food, Good.Munitions }) { ref long q = ref w.Stock(a.Base, g); long v = Math.Min(room / 2, q / 4); if (v <= 0) continue; q -= v; w.Stock(region, g) += v; }
    }
    public AirWing? Raise(Country c, Good type, int region, string name, int role = 0) { if (S.Regions[region].Admin != c.Id || S.Regions[region].B[(int)Bld.Airfield] == 0) return null; var a = new AirWing { Id = w.Id(), Country = c.Id, Name = name, Type = type, Role = role, Base = region, Planes = 0, Ready = 0, Crews = 0, Exp = 200, Mission = AirMission.Rest }; S.Wings.Add(a); w.WingById[a.Id] = a; return a; }
    public string Transfer(AirWing a, int region) { var e = CanAssign(a, AirMission.Transfer, region, false); if (e != "") return e; int used = S.Wings.Where(x => x.Base == region || x.NextBase == region).Sum(x => x.Planes); if (used + a.Planes > Parking(region) * 3 / 2) return "air.full"; a.ArriveAt = w.Hour + 6 + Distance(a, region, false) / 60; a.NextBase = region; a.Mission = AirMission.Rest; a.Target = -1; return ""; }
    void Kill(AirWing a) { w.Lose(a.Country, a.Type, a.Planes * 1000L); var c = S.Countries[a.Country]; long men = Math.Min(c.Active, a.Crews * 5L); c.Active -= men; c.Recruits += men; S.Wings.Remove(a); w.WingById.Remove(a.Id); }
    public void BaseLost(int region, int to)
    {
        for (int i = S.Wings.Count - 1; i >= 0; i--) { var a = S.Wings[i]; if (a.NextBase == region) a.NextBase = a.Base; if (a.Base != region || a.Country == to || w.Pass(a.Country, to)) continue; int best = -1, bd = Range(a) * 3; for (int r = 0; r < w.R; r++) if (r != region && S.Regions[r].Admin >= 0 && S.Regions[r].Eff(Bld.Airfield) >= 500 && w.Pass(a.Country, S.Regions[r].Admin)) { int d = w.Map.DistRegions(region, r); if (d < bd) { bd = d; best = r; } } if (best < 0) { Kill(a); continue; } int left = (a.Planes - a.Ready) + a.Ready / 10; left = Math.Min(left, a.Planes); w.Lose(a.Country, a.Type, left * 1000L); a.Planes -= left; a.Ready = Math.Min(a.Ready, a.Planes); a.Base = best; a.NextBase = -1; a.ArriveAt = w.Hour + 24; a.Mission = AirMission.Rest; a.Target = -1; }
    }
    public void Dissolve(int c) { for (int i = S.Wings.Count - 1; i >= 0; i--) if (S.Wings[i].Country == c) Kill(S.Wings[i]); }
    public void Evacuate(Country c, int host) { int field = w.RegionsOf[host].Where(r => S.Regions[r].B[(int)Bld.Airfield] > 0).OrderBy(r => w.Map.DistRegions(r, c.HomeCapital)).ThenBy(r => r).FirstOrDefault(-1); for (int i = S.Wings.Count - 1; i >= 0; i--) { var a = S.Wings[i]; if (a.Country != c.Id) continue; if (field < 0 || w.Map.DistRegions(a.Base, field) > Range(a) * 3) { Kill(a); continue; } int left = a.Planes * 6 / 10; w.Lose(c.Id, a.Type, left * 1000L); a.Planes -= left; a.Ready = Math.Min(a.Ready, a.Planes); a.Base = field; a.NextBase = -1; a.ArriveAt = w.Hour + 48; a.Mission = AirMission.Rest; } }
}
