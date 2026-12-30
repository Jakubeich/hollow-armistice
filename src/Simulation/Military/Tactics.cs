using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>What a side does in a battle for one day.</summary>
/// <param name="Phase">Phase of the battle in which it can be chosen; empty is the open battle.</param>
/// <param name="Att">Change of the damage dealt by the attacker, permille.</param>
/// <param name="Def">Change of the damage dealt by the defender, permille.</param>
/// <param name="Width">Change of the room for troops, permille.</param>
/// <param name="Beats">The tactic of the other side it cancels.</param>
/// <param name="Next">Phase the battle goes to on the next day.</param>
/// <param name="Need">Condition, see <see cref="Tactics.Can"/>.</param>
public sealed record Tactic(string Id, bool Attack, string Icon, string Phase, int Att, int Def, int Width, int Chance, string Beats = "", string Next = "", string Need = "");

/// <summary>Who may use a tactic: taken from the side that chooses.</summary>
public struct SideTraits { public int Level, Recon, Speed, Guns, Armour, Special; public string Preferred, General; public Terrain Ground; public bool River; }

/// <summary>Tactics of battles: every side draws one each day, the side with better scouting may answer the other one with its counter.</summary>
public static class Tactics
{
    public const int Hours = 24;
    public static readonly Tactic[] All =
    [
        new("attack", true, "sword", "", 50, 0, 0, 40), new("assault", true, "soldier", "", 100, 50, 100, 20, "", "close", "ground"), new("shock", true, "bolt", "", 150, 50, 0, 20, "delay", "", "level3"),
        new("encircle", true, "exile", "", 150, 0, 100, 16, "", "", "recon"), new("pierce", true, "spearhead", "", 200, 0, 0, 16, "elastic", "withdraw", "fast"), new("blitz", true, "tank", "", 250, 0, 0, 12, "withdrawal", "", "armour"),
        new("fire", true, "target", "", 150, -50, 0, 16, "counter", "", "guns"), new("sneak", true, "mountain", "", 150, -50, -100, 14, "ambush", "", "special"), new("crossing", true, "anchor", "", 50, -50, 0, 25, "", "bridge", "river"),
        new("defend", false, "shield", "", 0, 50, 0, 40), new("delay", false, "clock", "", -150, -50, -100, 20, "encircle"), new("withdrawal", false, "down", "", -200, -100, 0, 14, "assault", "withdraw", "level3"),
        new("counter", false, "sword", "", 0, 150, 0, 18, "shock", "", "level3"), new("ambush", false, "eye", "", -200, 0, 0, 16, "pierce", "", "cover"), new("elastic", false, "refresh", "", -150, 100, 0, 12, "blitz", "", "level5"),
        new("backhand", false, "spearhead", "", -50, 250, 0, 10, "pierce", "", "armour"), new("barrage", false, "target", "", -50, 150, 0, 14, "assault", "", "guns"),
        new("storm", true, "soldier", "close", 150, 100, -100, 30, "", "close"), new("grind", true, "sword", "close", 50, 0, -150, 30), new("hold_houses", false, "fort", "close", -100, 50, -100, 30, "storm", "close"), new("clear_houses", false, "shield", "close", 0, 100, -100, 30),
        new("chase", true, "spearhead", "withdraw", 150, 50, 0, 30, "", "withdraw"), new("follow", true, "sword", "withdraw", 0, -50, 0, 30), new("rear_guard", false, "shield", "withdraw", -200, 0, -100, 30, "chase"), new("slip", false, "exile", "withdraw", -250, -200, 0, 30, "", "withdraw"),
        new("rush_bridge", true, "bolt", "bridge", 200, 50, -150, 30), new("widen_bridge", true, "anchor", "bridge", 50, 0, -50, 30, "", "bridge"), new("hold_bridge", false, "fort", "bridge", -150, 100, -100, 30, "rush_bridge", "bridge"), new("blow_bridge", false, "fire", "bridge", -200, 0, -150, 20),
    ];
    static readonly Dictionary<string, Tactic> by = All.ToDictionary(t => t.Id);
    public static Tactic? Find(string? id) => id != null && by.TryGetValue(id, out var t) ? t : null;
    /// <summary>The tactic of the other side that cancels this one.</summary>
    public static Tactic? CounterOf(Tactic t) => Array.Find(All, x => x.Attack != t.Attack && x.Phase == t.Phase && x.Beats == t.Id);
    /// <summary>Tactics a country or a general may prefer.</summary>
    public static IEnumerable<Tactic> Choices => All.Where(t => t.Phase == "");
    public static bool Can(Tactic t, in SideTraits s) => t.Need switch
    {
        "" => true, "level3" => s.Level >= 3, "level5" => s.Level >= 5, "recon" => s.Recon >= 14, "fast" => s.Speed >= 250, "armour" => s.Armour >= 150, "guns" => s.Guns >= 250, "special" => s.Special >= 300 && s.Ground is Terrain.Mountains or Terrain.Hills or Terrain.Forest or Terrain.Jungle,
        "river" => s.River, "ground" => s.Ground is Terrain.Urban or Terrain.Forest or Terrain.Hills, "cover" => s.Ground is not (Terrain.Plains or Terrain.Desert), _ => false,
    };
    /// <summary>What decides who reads the plans of the other: scouting of the troops and the level of the commander.</summary>
    public static int Insight(in SideTraits s) => s.Level * 3 + s.Recon;
    static Tactic Draw(bool attack, string phase, in SideTraits s, Rng rng)
    {
        int sum = 0; foreach (var t in All) if (t.Attack == attack && t.Phase == phase && Can(t, s)) sum += Weight(t, s); int k = rng.Next(sum); foreach (var t in All) if (t.Attack == attack && t.Phase == phase && Can(t, s)) { k -= Weight(t, s); if (k < 0) return t; }
        return All[0];
    }
    static int Weight(Tactic t, in SideTraits s) => t.Chance * (t.Id == s.General ? 3 : t.Id == s.Preferred ? 2 : 1);
    /// <summary>Chance of the better informed side to answer with a counter, permille.</summary>
    public static int CounterChance(int more) => more <= 0 ? 0 : Math.Min(500, 100 + more * 15);
    public static void Choose(Battle b, in SideTraits att, in SideTraits def, Rng rng)
    {
        string phase = b.PhaseNow = b.Phase; var a = Draw(true, phase, att, rng); var d = Draw(false, phase, def, rng); int more = Insight(att) - Insight(def); bool lucky = rng.Next(1000) < CounterChance(Math.Abs(more));
        if (lucky && more > 0 && CounterOf(d) is { } x && Can(x, att)) a = x; else if (lucky && more < 0 && CounterOf(a) is { } y && Can(y, def)) d = y;
        b.AttTactic = a.Id; b.DefTactic = d.Id; b.TacticAt = 0; if (b.Days.Count < 60) b.Days.Add(a.Id + "/" + d.Id); b.Phase = d.Beats == a.Id || a.Beats == d.Id ? "" : a.Next != "" ? a.Next : d.Next;
    }
    /// <summary>True when the tactic of that side was cancelled by the other one.</summary>
    public static bool Beaten(Battle b, bool attacker) { var a = Find(b.AttTactic); var d = Find(b.DefTactic); return a != null && d != null && (attacker ? d.Beats == a.Id : a.Beats == d.Id); }
    public static int Damage(Battle b, bool byAttacker) { int v = 1000; if (Find(b.AttTactic) is { } a && !Beaten(b, true)) v += byAttacker ? a.Att : a.Def; if (Find(b.DefTactic) is { } d && !Beaten(b, false)) v += byAttacker ? d.Att : d.Def; return Math.Max(400, v); }
    public static int Room(Battle b) { int v = 1000; if (Find(b.AttTactic) is { } a && !Beaten(b, true)) v += a.Width; if (Find(b.DefTactic) is { } d && !Beaten(b, false)) v += d.Width; return Math.Max(500, v); }
}
