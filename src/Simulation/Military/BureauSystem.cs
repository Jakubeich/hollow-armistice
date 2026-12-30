using HollowArmistice.Simulation.Air;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>
/// Designs of tanks and aircraft made of modules, and the vehicles a country really has.
/// A design changes nothing by itself: new values reach the troops only as the factories deliver the new vehicles.
/// </summary>
public sealed class BureauSystem(WorldSim w)
{
    public const int MaxDesigns = 90, TankPart = 20, TankLevel = 5, PlanePart = 3, MaxLevel = 20, StartLevel = 5, Values = (int)Val.Count;
    public const int Tank = 0, Hunter = 1, Howitzer = 2, Flak = 3, Roles = 8;
    public static readonly Good[] Goods = [Good.LightTanks, Good.MediumTanks, Good.HeavyTanks, Good.Fighters, Good.Bombers, Good.TransportPlanes, Good.NavalPlanes, Good.ReconPlanes];
    WorldState S => w.S;
    readonly Dictionary<string, PartDef> parts = w.Rules.Parts.ToDictionary(p => p.Id); readonly Dictionary<string, FrameDef> frames = w.Rules.Frames.ToDictionary(f => f.Id);
    readonly Dictionary<(int, int), (int[] V, int Set)> cache = [];
    readonly Dictionary<string, (int[] add, int[] share)> numbers = w.Rules.Parts.ToDictionary(p => p.Id, p => (Row(p.Add), Row(p.Share)));
    readonly Dictionary<string, int[]> bases = w.Rules.Frames.ToDictionary(f => f.Id, f => Row(f.Base));
    static int[] Row(Dictionary<string, int> d) { var v = new int[Values]; foreach (var (k, x) in d) v[(int)Enum.Parse<Val>(k)] = x; return v; }

    public static bool Modular(Good g) => g is >= Good.LightTanks and <= Good.HeavyTanks or >= Good.Fighters and <= Good.ReconPlanes;
    static bool IsTank(Good g) => g <= Good.HeavyTanks;
    static int Key(Good g, int role) => (int)g * Roles + role;
    /// <summary>Values that do not exist on the standard vehicle are counted from zero, the others are permille of it.</summary>
    static bool FromZero(int v) => (Val)v is Val.Swim or Val.Night;
    public FrameDef? Frame(string id) => frames.GetValueOrDefault(id);
    public PartDef? Part(string id) => parts.GetValueOrDefault(id);
    public FrameDef FrameOf(Good g, int role) => Array.Find(w.Rules.Frames, f => f.Good == g && (!f.Plane || f.Role == role)) ?? w.Rules.Frames.First(f => f.Good == g);
    public int RoleCount(Good g) => IsTank(g) ? 4 : w.Rules.Frames.Count(f => f.Good == g);
    public static string RoleName(Good g, int role, FrameDef f) => f.Plane ? "frame." + f.Id : "veh." + g + "." + role;
    public string RoleName(Good g, int role) => RoleName(g, role, FrameOf(g, role));

    // ---------------------------------------------------------------- what the country knows
    public string Locked(Country c, PartDef p) => p.Tech != "" && !w.HasTech(c, p.Tech) ? "yard.tech" : p.Year > w.Now.Year ? "yard.year" : "";
    public bool Open(Country c, FrameDef f) => w.HasTech(c, f.Tech) && w.HasTech(c, w.Rules.Products.First(p => p.Good == f.Good).Tech);
    public bool Open(Country c, SlotDef s) => s.Tech == "" || w.HasTech(c, s.Tech);
    static readonly (string tech, int n)[] Steps = [("light_tank_2", 2), ("medium_armour", 3), ("medium_tank_2", 3), ("medium_tank_3", 3), ("heavy_armour", 2), ("heavy_tank_2", 2)];
    /// <summary>Thickest armour and strongest engine of a tank; every step of armour research adds some levels.</summary>
    public int TopLevel(Country c) { int n = StartLevel; foreach (var (t, k) in Steps) if (w.HasTech(c, t)) n += k; return Math.Min(MaxLevel, n); }

    // ---------------------------------------------------------------- values of a design
    /// <summary>Raw values of a set of modules, in tenths.</summary>
    public int[] Raw(FrameDef f, string[] fit, int armour, int engine)
    {
        var v = (int[])bases[f.Id].Clone(); var share = new int[Values]; int thrust = 0; for (int i = 0; i < fit.Length; i++)
        {
            if (fit[i] == "" || !parts.TryGetValue(fit[i], out var p)) continue; var (a, s) = numbers[p.Id]; int n = p.Kind == "engine_a" ? f.Engines : 1; for (int k = 0; k < Values; k++) { v[k] += a[k] * ((Val)k is Val.Thrust or Val.Cost ? n : 1); share[k] += s[k]; } if (n > 0 && p.Kind == "engine_a") thrust += a[(int)Val.Thrust] * n;
        }
        if (!f.Plane) { v[(int)Val.Armour] += 20 * armour; share[(int)Val.Speed] += 25 * engine - 12 * armour; share[(int)Val.Cost] += 15 * armour + 10 * engine; share[(int)Val.Fuel] += 20 * engine; v[(int)Val.Reliability] -= 8 * armour + 6 * engine; }
        else v[(int)Val.Speed] += Math.Max(0, thrust - v[(int)Val.Weight]) * 8 / f.Engines; // spare thrust makes the aircraft faster
        for (int k = 0; k < Values; k++) if (share[k] != 0) v[k] = (int)(v[k] * (long)Math.Max(100, 1000 + share[k]) / 1000); v[(int)Val.Reliability] = Math.Clamp(v[(int)Val.Reliability], 100, 1000); return v;
    }
    public int[] Standard(FrameDef f, int role) => Raw(f, f.Fits[f.Plane ? 0 : role], f.Armour, f.Engine);
    /// <summary>Values against the standard: a tank is compared with the standard tank of its role, an aircraft with the basic aircraft of its kind.</summary>
    int[] Ratio(FrameDef f, int role, int[] raw)
    {
        var b = f.Plane ? Standard(FrameOf(f.Good, 0), 0) : Standard(f, role); var v = new int[Values]; for (int k = 0; k < Values; k++) v[k] = FromZero(k) ? raw[k] : b[k] <= 0 ? 1000 : (int)Math.Clamp(raw[k] * 1000L / b[k], 200, 5000); return v;
    }
    public int Missions(FrameDef f, string[] fit)
    {
        int set = 0; void Add(string[] l) { foreach (var m in l) set |= 1 << (int)Enum.Parse<AirMission>(m); } if (!f.Plane) return 0; Add(f.Missions); for (int i = 0; i < fit.Length; i++) if (parts.TryGetValue(fit[i], out var p) && (p.Kind != "wgun" || i == 0)) Add(p.Missions); return set;
    }
    public (int[] V, int Set) Of(Good g, int role, string frame, string[] fit, int armour, int engine) { var f = Frame(frame) ?? FrameOf(g, role); return (Ratio(f, role, Raw(f, fit, armour, engine)), Missions(f, fit)); }
    public (int[] V, int Set) Of(Country c, Design d)
    {
        if (cache.TryGetValue((c.Id, d.Id), out var x)) return x; if (d.Modules.Length > 0) return cache[(c.Id, d.Id)] = Of(d.Good, d.Role, d.Frame, d.Modules, d.Armour, d.Engine);
        // designs from older games were made of points
        var (v, set) = Base(d.Good, 0); v = (int[])v.Clone(); foreach (var k in new[] { Val.Soft, Val.Hard, Val.AirAttack, Val.Ground, Val.Naval, Val.Bombing }) v[(int)k] = d.Attack; foreach (var k in new[] { Val.Armour, Val.Break, Val.Defence, Val.AirDefence }) v[(int)k] = d.Protection; v[(int)Val.Speed] = v[(int)Val.Agility] = d.Mobility; v[(int)Val.Range] = d.Range; v[(int)Val.Reliability] = d.Reliability; v[(int)Val.Cost] = d.Cost; v[(int)Val.Fuel] = d.FuelUse; return cache[(c.Id, d.Id)] = (v, set);
    }
    readonly Dictionary<int, (int[] V, int Set)> standard = [];
    public (int[] V, int Set) Base(Good g, int role) { if (standard.TryGetValue(Key(g, role), out var x)) return x; var f = FrameOf(g, role); var fit = f.Fits[f.Plane ? 0 : role]; return standard[Key(g, role)] = Of(g, role, f.Id, fit, f.Armour, f.Engine); }
    public void Forget() => cache.Clear();
    public Design? Find(Country c, int id) => c.Designs.Find(d => d.Id == id);
    /// <summary>Production cost against the standard product, permille.</summary>
    public int Cost(Country c, Good g, Design? d) => d == null ? 1000 : d.Modules.Length == 0 ? d.Cost : CostOf(g, d.Frame, d.Role, d.Modules, d.Armour, d.Engine);
    public int CostOf(Good g, string frame, int role, string[] fit, int armour, int engine) { var f = Frame(frame) ?? FrameOf(g, role); var b = FrameOf(g, 0); return Math.Clamp((int)(Raw(f, fit, armour, engine)[(int)Val.Cost] * 1000L / Math.Max(1, Standard(b, 0)[(int)Val.Cost])), 250, 4000); }

    // ---------------------------------------------------------------- rules of a design
    public (FrameDef frame, string[] fit, int armour, int engine) Fit(Country c, Good g, int role, int id)
    {
        var d = id == 0 ? null : Find(c, id); if (d is { Modules.Length: > 0 } && Frame(d.Frame) is { } f) return (f, d.Modules, d.Armour, d.Engine); f = FrameOf(g, role); return (f, f.Fits[f.Plane ? 0 : role], f.Armour, f.Engine);
    }
    /// <summary>Biggest gun of a tank: a turret takes what the chassis allows, a fixed superstructure one size more.</summary>
    static int GunRoom(FrameDef f, PartDef turret) => turret.Size == 9 ? f.Gun + 1 : Math.Min(f.Gun, turret.Size);
    public string Check(Country c, FrameDef f, int role, string[] fit, int armour, int engine)
    {
        if (fit.Length != f.Slots.Length || role < 0 || role >= (f.Plane ? Roles : 4) || f.Plane && role != f.Role) return "cmd.value"; if (!Open(c, f)) return "yard.tech"; var seen = new HashSet<string>();
        for (int i = 0; i < fit.Length; i++) { var s = f.Slots[i]; if (fit[i] == "") { if (s.Fixed) return "yard.fixed"; continue; } if (!Open(c, s)) return "yard.tech"; if (Part(fit[i]) is not { } p || !s.Kinds.Contains(p.Kind) || p.Frames.Length > 0 && !p.Frames.Contains(f.Id)) return "cmd.value"; if (Locked(c, p) is { Length: > 0 } e) return e; if (p.Kind.StartsWith("special") && !seen.Add(p.Id)) return "bureau.twice"; }
        if (f.Plane) { var v = Raw(f, fit, 0, 0); return v[(int)Val.Weight] > v[(int)Val.Thrust] ? "bureau.heavy" : ""; }
        int top = TopLevel(c); if (armour < 0 || engine < 0 || armour > MaxLevel || engine > MaxLevel) return "cmd.value"; if (armour > Math.Max(top, f.Armour) || engine > Math.Max(top, f.Engine)) return "bureau.level"; var gun = Part(fit[0])!; var turret = Part(fit[1])!; if (gun.Size > GunRoom(f, turret)) return "bureau.gun"; bool fix = turret.Size == 9;
        return role switch { Tank => gun.Kind == "flak" ? "bureau.role_tank" : "", Hunter => gun.Kind == "gun" && gun.Id != "mg_t" ? "" : "bureau.role_hunter", Howitzer => gun.Kind == "howitzer" ? "" : "bureau.role_howitzer", _ => gun.Kind == "flak" && !fix ? "" : "bureau.role_flak" };
    }
    /// <summary>Experience for a new design: army experience in tenths for tanks, air experience for aircraft.</summary>
    public int Price(FrameDef f, (FrameDef frame, string[] fit, int armour, int engine) from, string[] to, int armour, int engine)
    {
        int n = 0; bool same = from.frame.Id == f.Id; for (int i = 0; i < to.Length; i++) if (!same || i >= from.fit.Length || from.fit[i] != to[i]) n++; if (f.Plane) return n * PlanePart; return n * TankPart + (same ? Math.Abs(armour - from.armour) + Math.Abs(engine - from.engine) : armour + engine) * TankLevel;
    }
    public string Create(Country c, FrameDef f, int role, string name, string[] fit, int armour, int engine, int from, out int id)
    {
        id = -1; if (f.Plane) armour = engine = 0; if (Check(c, f, role, fit, armour, engine) is { Length: > 0 } e) return e; if (name == "") return "design.name"; if (c.Designs.Count(d => !d.Retired) >= MaxDesigns) return "design.many"; int cost = Price(f, Fit(c, f.Good, role, from), fit, armour, engine); if (cost == 0 && (from == 0 || Find(c, from)?.Role == role)) return "yard.same";
        if ((f.Plane ? c.AirExp : c.ArmyExp) < cost) return "bureau.exp"; if (f.Plane) c.AirExp -= cost; else c.ArmyExp -= cost; id = w.Id(); var v = Ratio(f, role, Raw(f, fit, armour, engine));
        c.Designs.Add(new Design { Id = id, Good = f.Good, Frame = f.Id, Role = role, Name = name, Modules = fit, Armour = armour, Engine = engine, Created = w.Hour, Cost = CostOf(f.Good, f.Id, role, fit, armour, engine), Reliability = v[(int)Val.Reliability], Range = v[(int)Val.Range] }); return "";
    }

    // ---------------------------------------------------------------- automatic design
    static int Weight(string frame, int role, Val v) => frame switch
    {
        "light_tank" or "medium_tank" or "heavy_tank" => role switch { Hunter => v switch { Val.Hard => 4, Val.Defence => 2, Val.Soft => 1, Val.Reliability => 1, _ => 0 }, Howitzer => v switch { Val.Soft => 4, Val.Reliability => 1, Val.Defence => 1, _ => 0 }, Flak => v switch { Val.Flak => 6, Val.Reliability => 1, _ => 0 }, _ => v switch { Val.Soft => 3, Val.Hard => 2, Val.Break => 3, Val.Armour => 2, Val.Reliability => 1, _ => 0 } },
        "light_fighter" or "heavy_fighter" => v switch { Val.AirAttack => 3, Val.AirDefence => 3, Val.Agility => 2, Val.Range => 1, _ => 0 },
        "tactical" => v switch { Val.Ground => 3, Val.Bombing => 2, Val.AirDefence => 3, Val.Range => 1, _ => 0 }, "close_support" => v switch { Val.Ground => 6, Val.AirDefence => 3, Val.Agility => 1, _ => 0 }, "strategic" => v switch { Val.Bombing => 5, Val.AirDefence => 3, Val.Range => 1, Val.Night => 1, _ => 0 },
        "naval_bomber" or "naval_medium" => v switch { Val.Naval => 5, Val.AirDefence => 3, Val.Range => 2, _ => 0 }, "transport" or "large_transport" => v switch { Val.Cargo => 6, Val.AirDefence => 2, Val.Range => 1, _ => 0 }, _ => v switch { Val.Scout => 5, Val.Range => 3, Val.AirDefence => 2, _ => 0 },
    };
    long Score(FrameDef f, int role, string[] fit, int armour, int engine) { var v = Ratio(f, role, Raw(f, fit, armour, engine)); long s = 0; for (int k = 0; k < Values; k++) s += (long)Weight(f.Id, role, (Val)k) * v[k]; return s; }
    /// <summary>The best modules the country knows for the usual task, within sensible reliability and price.</summary>
    public (string[] fit, int armour, int engine) Suggest(Country c, FrameDef f, int role)
    {
        var fit = (string[])f.Fits[f.Plane ? 0 : role].Clone(); int armour = f.Armour, engine = f.Engine; var kind = fit.Select(x => x == "" ? "" : parts[x].Kind).ToArray(); int limit = f.Plane ? 1700 : 1350; int start = CostOf(f.Good, f.Id, role, fit, armour, engine); bool Fine(string[] x, int a, int e) => Check(c, f, role, x, a, e) == "" && Raw(f, x, a, e)[(int)Val.Reliability] >= 760 && CostOf(f.Good, f.Id, role, x, a, e) * 1000L / start <= limit;
        // the engine of an aircraft comes first: it decides what else can be carried
        var order = Enumerable.Range(0, fit.Length).OrderBy(i => f.Slots[i].Name == "engine" ? 0 : f.Slots[i].Fixed ? 1 : 2); bool changed = true; for (int round = 0; round < 3 && changed; round++)
        {
            changed = false; foreach (int i in order)
            {
                var s = f.Slots[i]; if (!Open(c, s)) continue; string best = fit[i]; long bs = Score(f, role, fit, armour, engine); foreach (var p in w.Rules.Parts)
                {
                    if (!s.Kinds.Contains(p.Kind) || s.Fixed && p.Kind != kind[i] || p.Kind is "camera" && f.Good != Good.ReconPlanes || p.Id is "jet" && f.Good != Good.Fighters || p.Id == "casemate" != (kind[i] == "turret" && f.Fits[f.Plane ? 0 : role][i] == "casemate") && p.Kind == "turret" || f.Plane && kind[i] != "" && p.Kind != kind[i]) continue;
                    if (p.Kind == "engine_a") { if (Locked(c, p) == "" && numbers[p.Id].add[(int)Val.Thrust] > numbers[best].add[(int)Val.Thrust]) best = p.Id; continue; } var was = fit[i]; fit[i] = p.Id; long v = Fine(fit, armour, engine) ? Score(f, role, fit, armour, engine) : long.MinValue; fit[i] = was; if (v > bs) { bs = v; best = p.Id; }
                }
                if (best != fit[i]) { fit[i] = best; changed = true; }
            }
        }
        if (!f.Plane) for (int k = 0; k < 8; k++) { bool a = Fine(fit, armour + 1, engine), e = Fine(fit, armour, engine + 1); if (k % 2 == 0 && a) armour++; else if (e) engine++; else if (a) armour++; else break; } return (fit, armour, engine);
    }

    // ---------------------------------------------------------------- vehicles the country has
    /// <summary>Values and missions of the vehicles of one role; without a record they are the standard ones.</summary>
    public (int[] V, int Set) Field(Country c, Good g, int role) => c.Parks.TryGetValue(Key(g, role), out var p) && p.V.Length == Values ? (p.V, p.Set) : Base(g, role);
    /// <summary>Vehicles of a role in the whole country, stock and units together.</summary>
    public long Have(Country c, Good g, int role) { if (c.Parks.TryGetValue(Key(g, role), out var p) && (role > 0 || p.Have > 0)) return p.Have; return role > 0 ? 0 : Total(c, g); }
    public int CoverOf(Country c, Good g, int role) => role == 0 ? 1000 : c.Parks.TryGetValue(Key(g, role), out var p) ? p.Cover : 0;
    long Total(Country c, Good g) { long t = w.National(c.Id, g) + w.Economy.HeldByUnits(c, g); foreach (var s in S.Shipments) if (s.Good == g && s.Country == c.Id && s.State != ShipState.Returning) t += s.Amount; return t; }
    /// <summary>Aircraft of a role that lie in the stores and can fill a wing.</summary>
    public long Spare(Country c, Good g, int role)
    {
        bool split = false; for (int r = 1; r < Roles; r++) if (c.Parks.ContainsKey(Key(g, r))) { split = true; break; } if (!split) return role > 0 ? 0 : long.MaxValue; long n = 0; foreach (var a in S.Wings) if (a.Country == c.Id && a.Type == g && a.Role == role) n += a.Planes; return Math.Max(0, Have(c, g, role) / 1000 - n);
    }
    /// <summary>A factory delivered vehicles: they join the park of their role and move its average.</summary>
    public void Made(Country c, Good g, Design? d, long made)
    {
        int role = d?.Role ?? 0; if (d == null && !c.Parks.ContainsKey(Key(g, 0)) || made <= 0) return; var (v, set) = d == null ? Base(g, 0) : Of(c, d); int k = Key(g, role);
        if (!c.Parks.TryGetValue(k, out var p)) { var (bv, bs) = role == 0 ? Base(g, 0) : (v, set); c.Parks[k] = p = new Park { V = (int[])bv.Clone(), Set = bs }; if (!c.Parks.ContainsKey(Key(g, 0))) { var (mv, ms) = Base(g, 0); c.Parks[Key(g, 0)] = new Park { V = (int[])mv.Clone(), Set = ms, Have = Math.Max(0, Total(c, g) - made) }; } else if (role == 0) p.Have = Math.Max(0, Total(c, g) - made); }
        for (int i = 0; i < Values; i++) p.V[i] = (int)((p.V[i] * p.Have + v[i] * made + (p.Have + made) / 2) / (p.Have + made)); p.Have += made;
        if (set != p.Set) { if (p.NextSet != set) { p.NextSet = set; p.NextMade = 0; } p.NextMade += made; if (p.NextMade * 2 >= p.Have) { p.Set = set; p.NextSet = 0; p.NextMade = 0; } } else { p.NextSet = 0; p.NextMade = 0; }
    }
    /// <summary>Losses and deals change all roles of a kind in proportion; the need of the troops shows how much of a role is missing.</summary>
    public void Daily(Country c)
    {
        if (c.Parks.Count == 0) return; int[]? need = null; foreach (var g in Goods)
        {
            if (!c.Parks.TryGetValue(Key(g, 0), out var main)) continue; long all = Total(c, g), sum = 0; bool split = false; for (int r = 0; r < Roles; r++) if (c.Parks.TryGetValue(Key(g, r), out var p)) { sum += p.Have; split |= r > 0; }
            if (all < sum) { long left = all; for (int r = 1; r < Roles; r++) if (c.Parks.TryGetValue(Key(g, r), out var p)) { p.Have = (long)((Int128)p.Have * all / sum); left -= p.Have; } main.Have = Math.Max(0, left); } else main.Have += all - sum;
            if (!split || !IsTank(g)) continue; need ??= Needs(c); for (int r = 1; r < 4; r++) if (c.Parks.TryGetValue(Key(g, r), out var p)) { int n = need[((int)g - (int)Good.LightTanks) * 4 + r]; p.Cover = n == 0 ? 1000 : (int)Math.Min(1000, p.Have / n); }
        }
        w.Land.StatsChanged(c.Id);
    }
    int[] Needs(Country c)
    {
        var n = new int[12]; var used = new Dictionary<int, int>(); foreach (var d in S.Divisions) if (d.Country == c.Id) used[d.Template] = used.GetValueOrDefault(d.Template) + 1; foreach (var t in c.Templates) if (used.TryGetValue(t.Id, out int k)) for (int b = 0; b < t.Line.Length; b++) if (t.Line[b] > 0 && KindOf((Bat)b) is var (g, role) && role > 0) n[((int)g - (int)Good.LightTanks) * 4 + role] += k * t.Line[b] * w.Rules.Battalions[b].Equipment.Values.Sum(); return n;
    }
    /// <summary>Vehicle and role of an armoured battalion.</summary>
    public static (Good good, int role) KindOf(Bat b) => b switch { >= Bat.LightArmour and <= Bat.HeavyArmour => ((Good)((int)Good.LightTanks + (b - Bat.LightArmour)), Tank), >= Bat.LightHunter and <= Bat.HeavyHunter => ((Good)((int)Good.LightTanks + (b - Bat.LightHunter)), Hunter), >= Bat.LightHowitzer and <= Bat.HeavyHowitzer => ((Good)((int)Good.LightTanks + (b - Bat.LightHowitzer)), Howitzer), >= Bat.LightFlak and <= Bat.HeavyFlak => ((Good)((int)Good.LightTanks + (b - Bat.LightFlak)), Flak), _ => (Good.LightTanks, -1) };
    /// <summary>Values of all armoured battalions, chassis * 4 + role. Troops without their special vehicles use ordinary tanks and do half of the work.</summary>
    public int[][] Fits(Country c, bool full = false)
    {
        var f = new int[12][]; for (int i = 0; i < 12; i++)
        {
            var g = (Good)((int)Good.LightTanks + i / 4); int role = i % 4; var v = Field(c, g, role).V; int cover = full ? 1000 : CoverOf(c, g, role); if (cover < 1000) { v = (int[])v.Clone(); foreach (var k in new[] { Val.Soft, Val.Hard, Val.Defence, Val.Flak, Val.Break }) v[(int)k] = v[(int)k] * cover / 1000 + (1000 - cover) / 2; } f[i] = v;
        }
        return f;
    }
    /// <summary>Games saved before the new battalions existed.</summary>
    public static void Upgrade(WorldState s)
    {
        int n = (int)Bat.Count; foreach (var c in s.Countries) { foreach (var t in c.Templates) { if (t.Line.Length < n) { var a = t.Line; Array.Resize(ref a, n); t.Line = a; } if (t.Support.Length < n) { var a = t.Support; Array.Resize(ref a, n); t.Support = a; } } foreach (var p in c.Parks.Values) if (p.V.Length != Values) { int old = p.V.Length; var v = p.V; Array.Resize(ref v, Values); for (int i = old; i < Values; i++) v[i] = FromZero(i) ? 0 : 1000; p.V = v; } }
    }
}
