using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.AI;

/// <summary>Staff work of states without a player: battle plans, field marshals, traits, preferred tactics, ship designs and refits. They use the same rules and prices as a player.</summary>
public sealed partial class AiSystem
{
    const int GoalSteps = 7, PlanWait = 6;
    readonly Dictionary<int, int[]> ways2 = [];
    /// <summary>Every army at the front has a front line and an arrow towards the enemy capital. Between offensives it prepares, then the plan is carried out.</summary>
    void Plans(Country c)
    {
        if (c.HumanControlled) return; bool war = w.AnyWar(c.Id) && !c.Exile; if (!war) { foreach (var a in c.Armies) if (a.Plans.Count > 0) Drop(c, a); return; }
        ways2.Clear(); var by = new Dictionary<int, List<Division>>(); foreach (var d in S.Divisions) if (d.Country == c.Id && d.Army >= 0 && d.Sector >= 0 && d.Mode is not (DivMode.Training or DivMode.Embark or DivMode.Sail) && d.Operation < 0) { if (!by.TryGetValue(d.Army, out var l)) by[d.Army] = l = []; l.Add(d); }
        bool wave = (w.Day + c.Id * 13) % 52 < (c.Plan.Goal == "attack" ? 36 : 16) || Drive(c) || Ratio(c) >= 2300; if (c.Flags.TryGetValue("stand_back", out long since) && w.Hour - since < 24 * 270 || c.Flags.TryGetValue("stand_long", out since) && w.Hour - since < 24 * 1500) wave = false; bool shells = w.National(c.Id, Good.Munitions) >= w.DivCount[c.Id] * 300L;
        foreach (var a in c.Armies)
        {
            if (a.Group || StrikeOf(a) != null) continue; var l = by.GetValueOrDefault(a.Id); var line = new SortedSet<int>(); var foes = new SortedDictionary<int, int>(); if (l != null) foreach (var d in l) { bool edge = false; foreach (var q in Map.Links[d.Sector]) { int h = S.Control[q.To]; if (q.Strait < 0 && w.AtWar(c.Id, h)) { edge = true; foes[h] = foes.GetValueOrDefault(h) + 1; } } if (edge) line.Add(d.Sector); }
            if (line.Count == 0) { if (a.Plans.Count > 0) Drop(c, a); continue; } int foe = foes.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First().Key; var front = a.Plans.Find(p => p.Kind == PlanKind.Front); if (front != null && front.Against != foe && foes.GetValueOrDefault(front.Against) * 2 < foes[foe]) { Drop(c, a); front = null; }
            if (front == null) { front = new BattlePlan { Id = w.Id(), Kind = PlanKind.Front, Against = (short)foe, Since = w.Hour }; a.Plans.Add(front); a.Running = false; } front.Line = [.. line]; foreach (var d in l!) if (d.Order != front.Id) { d.Order = front.Id; d.Post = -1; }
            var goal = a.Plans.Find(p => p.Kind == PlanKind.Offensive); if (goal != null && goal.Line.All(s => w.Pass(c.Id, S.Control[s]))) { a.Plans.Remove(goal); goal = null; }
            if (goal == null && w.Day % 2 == a.Id % 2 && Goal(c, foe, front.Line) is { Length: > 0 } to) { goal = new BattlePlan { Id = w.Id(), Kind = PlanKind.Offensive, Against = front.Against, From = front.Id, Line = to, Since = w.Hour }; a.Plans.Add(goal); }
            bool go = wave && goal != null && !HoldsLine(c, front.Against) && shells; if (!go) a.Running = false; else if (!a.Running && (front.Ready >= 700 || (w.Day + c.Id * 13) % 52 >= PlanWait || Drive(c))) a.Running = true;
            a.Stance = Drive(c) ? 1 : 0; a.Tight = Drive(c) ? 0 : 1; if (!a.Running && goal != null && a.Commander >= 0 && a.AbilityUntil <= w.Hour && c.Command > 90000 && front.Ready < 500) w.Plans.Order(c, a, "staff");
        }
    }
    void Drop(Country c, Army a) { foreach (var d in S.Divisions) if (d.Country == c.Id && d.Order >= 0 && a.Plans.Any(p => p.Id == d.Order)) { d.Order = -1; d.Post = -1; } a.Plans.Clear(); a.Running = false; }
    /// <summary>Enemy places some sectors ahead on the shortest way over land to the capital of the enemy.</summary>
    int[] Goal(Country c, int foe, int[] line)
    {
        var x = S.Countries[foe]; int cap = Map.Regions[x.Overlord >= 0 && w.AtWar(c.Id, x.Overlord) ? S.Countries[x.Overlord].Capital : x.Capital].Center; if (!ways2.TryGetValue(cap, out var far)) { far = new int[Map.SectorCount]; Array.Fill(far, int.MaxValue); far[cap] = 0; flood.Clear(); flood.Enqueue(cap); while (flood.Count > 0) { int s = flood.Dequeue(); foreach (var l in Map.Links[s]) if (l.Strait < 0 && far[l.To] == int.MaxValue) { far[l.To] = far[s] + 1; flood.Enqueue(l.To); } } ways2[cap] = far; }
        var goal = new SortedSet<int>(); for (int k = 0; k < line.Length; k += Math.Max(1, line.Length / 3)) { int at = line[k]; if (far[at] == int.MaxValue) continue; for (int i = 0; i < GoalSteps && far[at] > 0; i++) foreach (var l in Map.Links[at]) if (l.Strait < 0 && far[l.To] < far[at]) { at = l.To; break; } if (w.AtWar(c.Id, S.Control[at])) goal.Add(at); foreach (var l in Map.Links[at]) if (w.AtWar(c.Id, S.Control[l.To]) && far[l.To] == far[at]) goal.Add(l.To); } return [.. goal];
    }
    /// <summary>Goal of the running plan the division belongs to, or -1.</summary>
    int GoalOf(Country c, Division d) { if (d.Army < 0 || d.Order < 0 || c.HumanControlled) return -1; foreach (var a in c.Armies) if (a.Id == d.Army) { if (!a.Running) return -1; foreach (var p in a.Plans) if (p.Kind == PlanKind.Offensive && p.Line.Length > 0) return p.Line[0]; } return -1; }

    static readonly string[] Invaders = ["infantry", "invader", "planner", "engineer"], Jumpers = ["commando", "infantry", "planner"], Attackers = ["infantry", "assault", "planner", "engineer", "ranger", "staff", "quarter", "defender"], Tankers = ["armour", "breakthrough", "planner", "engineer", "ranger", "staff", "quarter"], Marshals = ["m_attack", "m_defence", "m_supply", "m_reserve"], Admirals = ["scout", "gunner", "iron", "guardian", "carrier", "wolf"], Raiders = ["wolf", "silent", "scout", "gunner"];
    /// <summary>Traits for commanders with a free place, marshals over groups of armies and the preferred tactic.</summary>
    void Staff(Country c)
    {
        var fast = new Dictionary<int, int>(); var all = new Dictionary<int, int>(); foreach (var d in S.Divisions) if (d.Country == c.Id && d.Army >= 0) { all[d.Army] = all.GetValueOrDefault(d.Army) + 1; if (w.Land.Stats(d).Mobile) fast[d.Army] = fast.GetValueOrDefault(d.Army) + 1; } bool subs = S.Ships.Count(s => s.Country == c.Id && s.Class == ShipClass.Submarine) * 2 > S.Ships.Count(s => s.Country == c.Id);
        foreach (var m in c.Commanders) { if (Talents.Free(m) <= 0) continue; var a = c.Armies.Find(x => x.Commander == m.Id); if (a == null && m.Branch == "land") continue; foreach (var t in m.Branch != "land" ? subs ? Raiders : Admirals : a != null && StrikeOf(a) is { } strike ? strike.Kind == PlanKind.Invasion ? Invaders : Jumpers : m.Marshal ? Marshals.Concat(Attackers) : a != null && fast.GetValueOrDefault(a.Id) * 2 > all.GetValueOrDefault(a.Id) ? Tankers : Attackers) if (w.Plans.Teach(m, t) == "") break; }
        c.Tactic = c.Plan.Goal == "attack" ? "assault" : c.Plan.Goal == "defend" ? "delay" : "";
        var arms = c.Armies.Where(a => !a.Group).ToList(); int want = arms.Count >= 4 ? (arms.Count + LandSystem.GroupLimit - 1) / LandSystem.GroupLimit : 0; var groups = c.Armies.Where(a => a.Group).ToList();
        if (groups.Count < want && c.Armies.Count < 60) { var free = c.Commanders.Where(m => m.Branch == "land" && c.Armies.All(a => a.Commander != m.Id)).OrderByDescending(m => m.Marshal ? 1 : 0).ThenByDescending(m => m.Organisation + m.Planning + m.Mobile + m.Defence).ThenBy(m => m.Id).FirstOrDefault(); if (free != null && (free.Marshal || w.Plans.Promote(c, free) == "")) { var g = new Army { Id = w.Id(), Name = $"@army.group|{groups.Count + 1}", Group = true, Commander = free.Id, Badge = "podium" }; c.Armies.Add(g); groups.Add(g); } else if (free == null && c.Command > PlanSystem.HireCost(c) + PlanSystem.PromoteCost) w.Plans.Hire(c, "land", out _); }
        foreach (var a in arms) if (a.Parent < 0 || groups.All(g => g.Id != a.Parent)) { a.Parent = -1; foreach (var g in groups) if (arms.Count(x => x.Parent == g.Id) < LandSystem.GroupLimit) { a.Parent = g.Id; break; } }
    }

    /// <summary>Once in half a year the navy looks at new modules and draws better ships; in peace old ships are rebuilt one at a time.</summary>
    /// <summary>Twice a year newer tanks and aircraft are designed. Great producers give a third of their lines to tank destroyers, close support aircraft or heavy bombers.</summary>
    void Bureau(Country c)
    {
        if (c.HumanControlled) return; var lines = new Dictionary<Good, List<Line>>(); foreach (var l in S.Lines) if (l.Country == c.Id && w.Rules.Products[l.Product] is { Ship: null } p && BureauSystem.Modular(p.Good)) { if (!lines.TryGetValue(p.Good, out var x)) lines[p.Good] = x = []; x.Add(l); }
        foreach (var g in BureauSystem.Goods)
        {
            if (!lines.TryGetValue(g, out var own)) continue; int now = Fresh(g, 0, c.ActiveDesign[(int)g]); if (now > 0) c.ActiveDesign[(int)g] = now; if (g != Good.Bombers && g != Good.LightTanks && g != Good.MediumTanks) continue;
            for (int i = 0; i < own.Count; i++) { int role = i % 3 != 2 ? 0 : g == Good.Bombers ? own.Count >= 6 && i % 6 == 5 && w.Bureau.Open(c, w.Bureau.FrameOf(g, 2)) ? 2 : 1 : BureauSystem.Hunter; var l = own[i]; var old = w.Bureau.Find(c, l.Design); if (role == 0) { if (old != null) l.Design = 0; continue; } int id = Fresh(g, role, old?.Role == role ? old.Id : c.Designs.FindLast(d => d.Good == g && d.Role == role && !d.Retired)?.Id ?? 0); if (id > 0) l.Design = id; }
        }
        int Fresh(Good g, int role, int now)
        {
            var old = w.Bureau.Find(c, now); if (old != null && w.Hour - old.Created < 24 * 180) return now; var f = w.Bureau.FrameOf(g, role); if (!w.Bureau.Open(c, f)) return now; var (fit, armour, engine) = w.Bureau.Suggest(c, f, role); return w.Bureau.Create(c, f, role, $"@ai.machine|@{w.Bureau.RoleName(g, role)}|{w.Now.Year}", fit, armour, engine, now, out int id) == "" ? id : now;
        }
    }
    void Shipyards(Country c)
    {
        if (c.HumanControlled) return; bool yard = false; foreach (int r in w.RegionsOf[c.Id]) if (S.Regions[r].Eff(Bld.Shipyard) >= 300) { yard = true; break; } if (!yard) return;
        for (int k = 0; k < (int)ShipClass.Transport; k++)
        {
            var cls = (ShipClass)k; int p = Array.FindIndex(w.Rules.Products, x => x.Ship == cls); if (p < 0 || !w.HasTech(c, w.Rules.Products[p].Tech)) continue; int now = c.ActiveShip[k]; if (now != 0 && w.Yards.Find(c, now) is { } d && w.Hour - d.Created < 24 * 180) continue;
            var fit = w.Yards.Suggest(c, cls); if (w.Yards.Check(c, cls, fit) == "" && w.Yards.Create(c, cls, $"@ship.{cls}|{w.Now.Year}", fit, now, out int id) == "") c.ActiveShip[k] = id;
        }
        if (w.AnyWar(c.Id) || S.Ships.Any(s => s.Country == c.Id && s.Refit >= 0)) return; foreach (var s in S.Ships) if (s.Country == c.Id && s.Class != ShipClass.Transport && c.ActiveShip[(int)s.Class] is var id and > 0 && s.Design != id && w.Yards.Refit(c, [s], id) == "") break;
    }
}
