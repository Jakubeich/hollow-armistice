using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>Something a commander has learned. The player chooses it when the commander has a free place.</summary>
/// <param name="Need">Another talent, "terrain" for experience from battles in a terrain, or empty.</param>
public sealed record Talent(string Id, string Branch, string Icon, string Need = "");

/// <summary>Talents of generals and admirals. Values are shares of a thousand.</summary>
public static class Talents
{
    public static readonly Talent[] All =
    [
        new("infantry", "land", "soldier"), new("armour", "land", "tank"), new("engineer", "land", "fort"), new("planner", "land", "map"), new("quarter", "land", "truck"),
        new("assault", "land", "sword", "infantry"), new("defender", "land", "shield", "infantry"), new("breakthrough", "land", "spearhead", "armour"), new("ranger", "land", "mountain", "terrain"), new("staff", "land", "baton", "planner"),
        new("siege", "land", "shell", "engineer"), new("ambusher", "land", "tree", "defender"), new("commando", "land", "paradrop", "terrain"), new("invader", "land", "invasion", "infantry"), new("organiser", "land", "clock", "planner"), new("trickster", "land", "eye", "ranger"),
        new("m_attack", "land", "offensive", "marshal"), new("m_defence", "land", "wall", "marshal"), new("m_supply", "land", "depot", "marshal"), new("m_reserve", "land", "medal", "marshal"),
        new("scout", "sea", "eye"), new("gunner", "sea", "target"), new("wolf", "sea", "drop"), new("guardian", "sea", "anchor"), new("carrier", "sea", "plane"),
        new("iron", "sea", "shield", "gunner"), new("silent", "sea", "cloud", "wolf"),
    ];
    public static Talent? Find(string id) => Array.Find(All, t => t.Id == id);
    public static bool Has(Commander? m, string id) => m != null && m.Talents.Count > 0 && m.Talents.Contains(id);
    /// <summary>One place on the first level, another on every second one.</summary>
    public static int Places(Commander m) => (PlanSystem.LevelOf(m) + 1) / 2;
    public static int Free(Commander m) => Places(m) - m.Talents.Count;
    /// <summary>Why the commander cannot learn it, or an empty text.</summary>
    public static string Locked(Commander m, Talent t) => t.Branch != m.Branch ? "talent.branch" : m.Talents.Contains(t.Id) ? "talent.known" : t.Need == "marshal" ? m.Marshal ? Room(m) : "talent.need_marshal" : t.Need == "terrain" ? m.Skilled.Count > 0 ? Room(m) : "talent.need_terrain" : t.Need != "" && !m.Talents.Contains(t.Need) ? "talent.need" : Room(m);
    static string Room(Commander m) => Free(m) > 0 ? "" : "talent.full";
    /// <summary>Share added to a division in a battle.</summary>
    public static int Battle(Commander m, TemplateStats st, bool attack, bool fort, bool river, bool knows)
    {
        if (m.Talents.Count == 0) return 0; bool fast = st.Mobile || st.Armour > 0; int v = 0; foreach (var t in m.Talents) v += t switch { "infantry" => fast ? 0 : 80, "armour" => fast ? 80 : 0, "assault" => !fast && attack ? 100 : 0, "defender" => !fast && !attack ? 100 : 0, "breakthrough" => fast && attack ? 120 : 0, "engineer" => attack && (fort || river) ? 150 : 0, "ranger" => knows ? 60 : 0, "siege" => attack && fort ? 100 : 0, "commando" => st.Special ? 100 : 0, /* half of a marshal's talents reaches the divisions */ "m_attack" => attack ? 120 : 0, "m_defence" => attack ? 0 : 120, _ => 0 }; return v;
    }
}
