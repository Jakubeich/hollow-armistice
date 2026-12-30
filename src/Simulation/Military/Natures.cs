using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>Character or origin of a commander. Nobody can learn it and it takes no place of the chosen talents.</summary>
/// <param name="Branch">land, sea or both.</param>
/// <param name="Tags">States it belongs to, or none for a common character. Traits with the tag "-" belong to single historical persons.</param>
public sealed record Nature(string Id, string Branch, string Icon, params string[] Tags);

/// <summary>
/// Common characters go to invented commanders by lot, together with the tradition of their state. Real persons have only what is well documented
/// about their career (tools/content/natures.py); nobody's character is made up.
/// </summary>
public static class Natures
{
    public static readonly Nature[] All =
    [
        new("bold", "land", "sword"), new("careful", "land", "shield"), new("attacker", "", "offensive"), new("stubborn", "", "wall"), new("old_guard", "", "clock"), new("eager", "", "star"), new("connected", "", "ally"),
        new("lineage", "", "medal", "JAP"), new("staff_school", "land", "map", "GER"), new("civil_war", "land", "flag", "SOV"), new("jaeger", "land", "tree", "FIN"), new("freedom", "land", "fort", "CZE", "POL", "TUR", "EST", "LAT", "LIT", "IRE"),
        new("colonial", "land", "sun", "UKG", "FRA", "VIC", "ITA", "SPA", "SPN", "BEL", "NED", "POR"), new("academy", "land", "truck", "USA"), new("whampoa", "land", "podium", "CHI", "PRC"), new("gallipoli", "land", "invasion", "AUS", "NZL"),
        new("pioneer", "land", "tank", "-"), new("desert_fox", "land", "eye", "-"), new("mountaineer", "land", "mountain", "-"),
    ];
    public static Nature? Find(string id) => Array.Find(All, n => n.Id == id);
    public static bool Has(Commander? m, string id) => m?.Natures != null && m.Natures.Contains(id);
    static bool Fits(Nature n, string branch) => n.Branch == "" || n.Branch == branch;
    /// <summary>One common character, and in every third case the tradition of the state.</summary>
    public static List<string> Draw(string tag, string branch, Rng rng)
    {
        var common = All.Where(n => n.Tags.Length == 0 && Fits(n, branch)).ToList(); var got = new List<string> { common[rng.Next(common.Count)].Id }; if (rng.Next(3) == 0 && Array.Find(All, n => n.Tags.Contains(tag) && Fits(n, branch)) is { } own) got.Add(own.Id); return got;
    }
    /// <summary>Share of a thousand added to a division in a battle.</summary>
    public static int Battle(Commander m, TemplateStats st, bool attack, Terrain ter, bool home)
    {
        if (m.Natures == null) return 0; int v = 0; foreach (var n in m.Natures) v += n switch
        {
            "bold" => attack ? 40 : -40, "careful" => attack ? -40 : 40, "jaeger" => ter is Terrain.Forest or Terrain.Marsh ? 50 : 0, "freedom" => home ? 40 : 0, "colonial" => ter is Terrain.Desert or Terrain.Jungle ? 50 : 0,
            "pioneer" => st.Mobile || st.Armour > 0 ? 60 : 0, "desert_fox" => ter == Terrain.Desert ? 100 : 0, "mountaineer" => ter is Terrain.Mountains or Terrain.Pass ? 80 : 0, _ => 0,
        }; return v;
    }
    /// <summary>Speed of learning, a thousand is usual.</summary>
    public static int Learning(Commander m) => Has(m, "old_guard") ? 750 : Has(m, "eager") ? 1150 : 1000;
    public static long PromoteCost(Commander m) => PlanSystem.PromoteCost * (Has(m, "connected") ? 5 : Has(m, "lineage") ? 8 : 10) / 10;
}
