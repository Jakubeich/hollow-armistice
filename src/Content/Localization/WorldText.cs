using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Content;

/// <summary>
/// Texts of the campaign. Arguments of messages may point to other things: "@key" a text, "@key|x|y" a text with its own arguments,
/// "#r12" a region, "#s12" a sector, "#z12" a naval zone and "$TAG" a state.
/// </summary>
public static class WorldText
{
    public static string Arg(Localizer l, WorldContent c, string a)
    {
        bool en = l.Language == "en"; if (a.Length < 2) return a;
        if (a[0] == '@') { var p = a[1..].Split('|'); return l.T(p[0], p.Skip(1).Select(x => (object)Arg(l, c, x)).ToArray()); }
        if (a[0] == '$') return c.ByTag.TryGetValue(a[1..], out var d) ? en ? d.En : d.Cs : a;
        if (a[0] == '#' && int.TryParse(a[2..], out int i)) return a[1] switch { 'r' => c.Map.RegionName(i, en), 's' => c.Map.SectorName(i, en), 'z' => c.Map.SeaName(i, en), _ => a };
        return a;
    }
    public static string T(Localizer l, WorldContent c, Msg m) => l.T(m.Key, m.Args.Select(a => (object)Arg(l, c, a)).ToArray());
}
