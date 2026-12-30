using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>
/// Officers who lead single divisions. They give no bonus themselves; the division remembers its notable deeds, a deed can be
/// honoured with a medal that helps this division, and an experienced officer can be promoted to a general.
/// </summary>
public sealed class OfficerSystem(WorldSim w)
{
    public const int Courage = 0, Scouting = 1, Service = 2, Assault = 3, Defence = 4, Medals = 5, MaxDeeds = 14, MedalExp = 100, ExpTop = 1000, BigCity = 400;
    /// <summary>Icons of the medals; their names are localisation keys medal.0 … medal.4.</summary>
    public static readonly string[] Icons = ["medal", "eye", "truck", "sword", "shield"];
    static readonly int[] Worth = [100, 150, -75, 50, 50];
    WorldState S => w.S;
    readonly Dictionary<(int, int), string> names = [];

    /// <summary>The name is made from the list of the state and never stored; a promoted officer is followed by another one.</summary>
    public string NameOf(Division d)
    {
        if (names.TryGetValue((d.Id, d.Officer), out var n)) return n; var pool = w.Content.Names[w.Content.ByTag[S.Countries[d.Country].Tag].Names]; var rng = new Rng(StableHash.Of("officer|" + d.Id + "|" + d.Officer)); n = pool.First[rng.Next(pool.First.Length)] + " " + pool.Last[rng.Next(pool.Last.Length)]; if (names.Count > 6000) names.Clear(); return names[(d.Id, d.Officer)] = n;
    }
    /// <summary>Rank shown with the name: colonel, brigadier, major general. It grows with experience and changes nothing.</summary>
    public static int Rank(Division d) => d.OfficerExp >= 400 ? 2 : d.OfficerExp >= 150 ? 1 : 0;
    public static int Count(Division d) { int n = 0; if (d.Deeds != null) foreach (var x in d.Deeds) if (x.Medal >= 0) n++; return n; }
    public static int Waiting(Division d) { int n = 0; if (d.Deeds != null) foreach (var x in d.Deeds) if (x.Medal < 0) n++; return n; }

    // ---------------------------------------------------------------- deeds
    /// <summary>Remembers a deed. The same place counts once, and at most one deed is written in five days.</summary>
    public void Note(Division d, string kind, int sector)
    {
        d.Deeds ??= []; foreach (var x in d.Deeds) if (x.Kind == kind && x.Place == sector || w.Hour - x.Hour < 24 * 5) return; d.Deeds.Add(new Deed { Hour = w.Hour, Kind = kind, Place = sector, Plan = Named(d) }); d.OfficerExp = Math.Min(ExpTop, d.OfficerExp + 15);
        if (d.Deeds.Count > MaxDeeds) { int i = d.Deeds.FindIndex(x => x.Medal < 0); d.Deeds.RemoveAt(i < 0 ? 0 : i); }
    }
    string? Named(Division d) { if (d.Order < 0 || w.Land.ArmyOf(d) is not { Running: true } a) return null; foreach (var p in a.Plans) if (p.Title is { Length: > 0 } t) return t; return null; }
    /// <summary>What taking a place means: the seat of a government, a big city, or nothing to remember.</summary>
    public string Prize(int sector)
    {
        int r = w.Map.SectorRegion[sector]; if (w.Map.Regions[r].Center == sector) foreach (var c in S.Countries) if (c.Capital == r && c.Alive) return "capital"; foreach (var x in w.Map.Regions[r].Cities) if (x.Sector == sector && x.Pop >= BigCity) return "city"; return "";
    }
    /// <summary>After a battle: who took a place, who broke a long resistance, who held against a stronger enemy.</summary>
    public void Battle(Battle b, bool won)
    {
        if (won) { string prize = Prize(b.Sector); foreach (int id in b.Att) if (w.DivById.TryGetValue(id, out var d) && !d.Assist) { if (d.Expedition >= 0) Note(d, "landing", b.Sector); else if (prize != "" && b.Hours >= 12) Note(d, prize, b.Sector); else if (b.Hours >= 168) Note(d, "siege", b.Sector); } }
        else if (b.Hours >= 96 && b.AttMen * 10 >= b.DefMen * 12) foreach (int id in b.Def) if (w.DivById.TryGetValue(id, out var d)) Note(d, "stand", b.Sector);
    }

    // ---------------------------------------------------------------- medals
    /// <summary>Influence of the government for one medal, permille; every next medal of the same division costs more.</summary>
    public static int Price(Division d) => 25 + 15 * Count(d);
    public string Award(Country c, Division d, long hour, int place, int medal)
    {
        if (medal is < 0 or >= Medals) return "cmd.value"; var x = d.Deeds?.Find(q => q.Hour == hour && q.Place == place); if (x == null) return "officer.no_deed"; if (x.Medal >= 0) return "officer.awarded"; int cost = Price(d); if (c.I(Ind.Influence) < cost) return "err.influence";
        w.Shift(c, Ind.Influence, -cost, new("cause.medals")); x.Medal = medal; d.OfficerExp = Math.Min(ExpTop, d.OfficerExp + MedalExp); return "";
    }
    /// <summary>Effect of the medals of one kind, permille. The second one of a kind counts half, the third a quarter.</summary>
    public static int Effect(Division d, int medal) { if (d.Deeds == null) return 0; int v = 0, part = Worth[medal]; foreach (var x in d.Deeds) if (x.Medal == medal) { v += part; part /= 2; } return v; }

    // ---------------------------------------------------------------- promotion
    /// <summary>Makes a general of the officer. Experience from the field gives levels and skills, longer service a trait of the kind of division.</summary>
    public string Promote(Country c, Division d, out int id)
    {
        id = -1; long cost = PlanSystem.HireCost(c); if (d.Mode == DivMode.Training) return "officer.training"; if (c.Command < cost) return "err.command"; if (c.Commanders.Count >= 200) return "army.many"; var rng = new Rng(StableHash.Of("promote|" + d.Id + "|" + d.Officer)); int level = 1 + Math.Min(3, d.OfficerExp / 200); var st = w.Land.Stats(d);
        var skill = new int[6]; for (int i = 0; i < 6; i++) skill[i] = 1 + rng.Next(3); for (int i = 0; i < level * 2; i++) skill[rng.Next(6)]++; var m = new Commander { Id = w.Id(), Name = NameOf(d), Fictional = true, Rank = 1, Organisation = skill[0], Coordination = skill[1], Defence = skill[2], Mobile = skill[3], Logistics = skill[4], Planning = skill[5], Specialty = d.Sector >= 0 ? w.Map.SectorTerrain[d.Sector] : (Terrain)rng.Next(10), Branch = "land", Level = level }; m.Natures = Natures.Draw(c.Tag, "land", rng);
        if (d.OfficerExp >= 200) m.Talents.Add(st.Mobile || st.Armour > 0 ? "armour" : "infantry"); if (d.Deeds != null) foreach (var x in d.Deeds) if (x.Medal >= 0) (m.Citations ??= []).Add(new Deed { Hour = x.Hour, Kind = x.Kind, Place = x.Place, Medal = x.Medal });
        id = m.Id; c.Command -= cost; c.Hired++; c.Commanders.Add(m); d.Officer++; d.OfficerExp = 0; return "";
    }
    /// <summary>The most experienced officer of the state.</summary>
    public Division? Best(Country c) { Division? best = null; foreach (var d in S.Divisions) if (d.Country == c.Id && d.Mode != DivMode.Training && (best == null || d.OfficerExp > best.OfficerExp)) best = d; return best; }

    // ---------------------------------------------------------------- once a month for governments
    /// <summary>A government with influence to spare honours a few divisions; the medal fits the deed.</summary>
    public void Honour(Country c)
    {
        int left = 3; foreach (var d in S.Divisions) { if (left == 0 || c.I(Ind.Influence) < 550) return; if (d.Country != c.Id || Waiting(d) == 0 || Count(d) > 1) continue; var x = d.Deeds!.FindLast(q => q.Medal < 0)!; if (Award(c, d, x.Hour, x.Place, x.Kind == "stand" ? Defence : Count(d) == 0 ? Assault : Courage) == "") left--; }
    }

    // ---------------------------------------------------------------- names of operations
    public const int Titles = 48;
    /// <summary>A name for a drawn attack that no other plan of the state uses now.</summary>
    public string Title(Country c, int plan) { int n = (int)(StableHash.Of("title|" + c.Tag + "|" + plan) % Titles); for (int i = 0; i < Titles; i++) { string t = "@opname." + (n + i) % Titles; if (!c.Armies.Any(a => a.Plans.Any(p => p.Title == t))) return t; } return "@opname." + n; }
}
