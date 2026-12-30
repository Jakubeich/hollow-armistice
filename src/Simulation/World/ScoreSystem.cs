using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>
/// Evaluation: 35 % national goals, 25 % public services, 20 % reliability (neutral = 50), 20 % administration.
/// Seventy points and more with an independent government at home is a success. The date of evaluation does not end the game.
/// </summary>
public sealed class ScoreSystem(WorldSim w)
{
    WorldState S => w.S;
    public sealed record Card(int Goals, int Services, int Reliability, int Administration, int Total);
    public static readonly string[] Measures = ["industry", "building", "hold", "own", "food", "goods", "health", "trust", "stability", "reliability", "reputation", "corruption", "debt", "techs", "tech", "divisions", "allies", "peace", "influence", "ships", "weariness", "development", "independent", "reserve", "energy", "score_event"];
    /// <summary>Goals that count, and the days a new government has for choosing them.</summary>
    public const int Main = 3, ChoiceDays = 7;
    public Card Of(Country c)
    {
        int sum = 0, count = 0; foreach (var g in c.Goals) if (!g.Aside) { sum += g.Progress; count++; } int goals = count == 0 ? 50 : sum / count / 10; long pop = 0, sv = 0; foreach (var r in S.Regions) if (r.Owner == c.Id) { long v = r.Civilians / 1000 + 1; pop += v; if (r.Admin == c.Id) sv += v * (r.Food * 4L + r.Goods * 2 + r.Health * 2 + r.Energy * 2) / 10; else sv += v * 250; }
        int services = pop == 0 ? 0 : (int)Math.Clamp((sv / pop - 500) / 5, 0, 100); /* half of the normal supply is already a collapse */ int rel = c.I(Ind.Reliability) / 10; int home = w.War.HomeShare(c); long income = Math.Max(1, c.LastMonth.Taxes * 12); int solvent = (int)Math.Clamp(1000 - c.Debt * 250 / income, 0, 1000); int admin = (c.I(Ind.Trust) + c.I(Ind.Stability) + 1000 - c.I(Ind.Corruption) + home + solvent) / 50; if (c.Exile || !c.Alive) { admin /= 3; services /= 2; }
        return new(goals, services, rel, admin, (goals * 35 + services * 25 + rel * 20 + admin * 20) / 100);
    }
    /// <summary>Goals of a state at the start of a campaign or at its foundation; relative targets grow from the current value.</summary>
    public void Assign(Country c)
    {
        foreach (var o in w.Content.Objectives) { if (o.Tags.Length > 0 && !o.Tags.Contains(c.Tag) || c.Goals.Any(g => g.Id == o.Id) || !w.Events.All(o.When, c)) continue; int target = o.Target; if (o.Relative) target = (int)Math.Max(1, Value(c, o.Measure, o.Arg) * o.Target / 100); c.Goals.Add(new Objective { Id = o.Id, Target = target, Arg = o.Arg }); }
        // the goals written for this very state come first, the common ones are drawn so that neighbours differ
        int Tags(Objective g) => Array.Find(w.Content.Objectives, o => o.Id == g.Id)!.Tags.Length is > 0 and <= 2 ? 0 : 1; var main = c.Goals.OrderBy(Tags).ThenBy(g => Tags(g) == 0 ? 0L : (long)(StableHash.Of(g.Id + c.Tag) % 1000)).ThenBy(g => c.Goals.IndexOf(g)).Take(Main).ToHashSet(); foreach (var g in c.Goals) g.Aside = !main.Contains(g);
    }
    /// <summary>The government chooses its three goals during the first week; later the choice is fixed until the evaluation.</summary>
    public string Choose(Country c, int[] ids)
    {
        if (w.Day >= ChoiceDays) return "err.goals_late"; ids = ids.Distinct().ToArray(); if (ids.Length != Math.Min(Main, c.Goals.Count) || ids.Any(i => (uint)i >= c.Goals.Count)) return "err.goals_count"; for (int i = 0; i < c.Goals.Count; i++) c.Goals[i].Aside = !ids.Contains(i); return "";
    }
    /// <summary>Progress of all goals from the current state.</summary>
    public void Review() { foreach (var c in S.Countries) foreach (var g in c.Goals) Measure(c, g); }
    public void Daily()
    {
        foreach (var c in S.Countries) if (w.Day % 7 == c.Id % 7 && c.Goals.Count > 0) foreach (var g in c.Goals) Measure(c, g);
        if (S.Outcome == "" && S.Globals.TryGetValue("end", out long end) && w.Hour >= end)
        {
            var best = "none"; foreach (var c in S.Countries) { if (w.War.Unborn(c.Id)) continue; /* never existed in this campaign */ var k = Of(c); S.Final[c.Tag] = $"{k.Total}|{k.Goals}|{k.Services}|{k.Reliability}|{k.Administration}"; if (c.HumanControlled) best = k.Total >= 70 && c.Alive && !c.Exile && c.Overlord < 0 ? "success" : k.Total >= 45 ? "partial" : "failure"; } S.Outcome = best; w.Log("score", 4, new("log.evaluation"));
        }
    }
    /// <summary>Current value of a measure; targets and values are shown side by side in the goals screen.</summary>
    public long Value(Country c, string measure, string arg)
    {
        long sum = 0, n = 0; switch (measure)
        {
            case "industry": foreach (int r in w.RegionsOf[c.Id]) for (int b = 0; b <= (int)Bld.Refinery; b++) sum += S.Regions[r].B[b]; return sum;
            case "building": if (Enum.TryParse<Bld>(arg, out var bd)) foreach (int r in w.RegionsOf[c.Id]) sum += S.Regions[r].B[(int)bd]; return sum;
            case "hold": foreach (var a in arg.Split(',')) foreach (int r in w.Events.Regions(a)) { n++; if (S.Regions[r].Admin == c.Id) sum++; } return n == 0 ? 0 : sum * 100 / n;
            case "own": foreach (var a in arg.Split(',')) foreach (int r in w.Events.Regions(a)) { n++; if (S.Regions[r].Owner == c.Id && S.Regions[r].Admin == c.Id) sum++; } return n == 0 ? 0 : sum * 100 / n;
            case "food": case "goods": case "health": case "energy": case "development": foreach (int i in w.RegionsOf[c.Id]) { var r = S.Regions[i]; if (r.Owner != c.Id) continue; long v = r.Civilians / 1000 + 1; n += v; sum += v * (measure switch { "food" => r.Food, "goods" => r.Goods, "health" => r.Health, "energy" => r.Energy, _ => r.Development }); } return n == 0 ? 0 : sum / n / 10;
            case "trust": return c.I(Ind.Trust) / 10; case "stability": return c.I(Ind.Stability) / 10; case "reliability": return c.I(Ind.Reliability) / 10; case "reputation": return c.I(Ind.Reputation) / 10; case "influence": return c.I(Ind.Influence) / 10; case "corruption": return c.I(Ind.Corruption) / 10; case "weariness": return c.I(Ind.Weariness) / 10;
            case "debt": return c.Debt * 100 / Math.Max(1, c.LastMonth.Taxes * 12);
            case "techs": foreach (var t in c.Tech) sum += t; return sum; case "tech": return w.HasTech(c, arg) ? 1 : 0;
            case "divisions": return w.DivCount[c.Id]; case "ships": foreach (var s in S.Ships) if (s.Country == c.Id) sum++; return sum;
            case "allies": for (int i = 0; i < w.N; i++) if (i != c.Id && S.Countries[i].Alive && (w.Allied(c.Id, i) || w.Diplomacy.Has(c.Id, i, TreatyKind.Guarantee))) sum++; return sum;
            case "peace": return w.AnyWar(c.Id) ? 0 : 1; case "independent": return c.Alive && !c.Exile && c.Overlord < 0 ? 1 : 0;
            case "reserve": if (Enum.TryParse<Good>(arg, out var g)) { long use = c.Need[(int)g]; return use <= 0 ? 0 : w.National(c.Id, g) / use; } return 0;
            case "score_event": return S.Fired.ContainsKey(arg) ? 1 : 0;
            default: return 0;
        }
    }
    /// <summary>Shares in percent are never near zero in a living state, so progress counts from half of the target.</summary>
    static long Floor(string m, long target) => m is "food" or "goods" or "health" or "energy" or "trust" or "stability" or "reliability" or "reputation" ? target / 2 : 0;
    public static bool LowerIsBetter(string m) => m is "corruption" or "debt" or "weariness";
    void Measure(Country c, Objective g) { var d = Array.Find(w.Content.Objectives, o => o.Id == g.Id); if (d == null) return; long v = Value(c, d.Measure, g.Arg); g.Progress = LowerIsBetter(d.Measure) ? v <= g.Target ? 1000 : (int)Math.Max(0, 1000 - (v - g.Target) * 1000 / Math.Max(20, g.Target)) : (int)Math.Clamp((v - Floor(d.Measure, g.Target)) * 1000 / Math.Max(1, g.Target - Floor(d.Measure, g.Target)), 0, 1000); bool done = g.Progress >= 1000; if (done && !g.Done) { g.Done = true; if (g.DoneAt == 0) { g.DoneAt = w.Hour; if (w.Hour > 24 * 30) { w.Shift(c, Ind.Influence, 80, new("cause.goal", "@goal." + d.Id)); w.Shift(c, Ind.Trust, 30, new("cause.goal", "@goal." + d.Id)); w.Log("goal", 2, new("log.goal", "@goal." + d.Id), c.Id); } } } else if (!done) g.Done = false; }
}
