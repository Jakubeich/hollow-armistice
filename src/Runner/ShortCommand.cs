using HollowArmistice.Content;
using HollowArmistice.Simulation.Autoplay;
using HollowArmistice.Simulation.Congress;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Islands;

namespace HollowArmistice.Runner;

/// <summary>Runs the automatic players of the short scenarios for balancing and as a console demonstration.</summary>
public static class ShortCommand
{
    public static int Islands(Args a)
    {
        var data = new DataFiles(DataFiles.FindRoot()); var loc = new Localizer(data, a.Str("lang", "cs")); var def = ScenarioLoader.Islands(data);
        foreach (string plan in a.Str("plan", "careful,together,bare,idle").Split(','))
        {
            int n = a.Int("runs", 20), win = 0; string sample = ""; long del = 0, ret = 0; for (int seed = 1; seed <= n; seed++) { var g = new IslandsSim(def); g.S.Rng = new((ulong)seed); ShortBots.Play(g, plan); if (g.S.Success == true) win++; del += g.S.Delivered; ret += g.Returned; if (seed == 1) sample = string.Join("\n", g.S.Log.Select(l => $"    {g.Clock.At(l.Hour):d.M. HH}h {loc.T(l.Text)}")); }
            Console.WriteLine($"{plan,-9} úspěch {win}/{n}, průměr doručeno {del / (double)n:0.0}, vráceno {ret / (double)n:0.0}"); if (a.Has("log")) Console.WriteLine(sample);
        }
        return 0;
    }
    public static int Congress(Args a)
    {
        var data = new DataFiles(DataFiles.FindRoot()); var loc = new Localizer(data, a.Str("lang", "cs")); var def = ScenarioLoader.Congress(data); int feasible = 0; var probe = new CongressSim(def);
        for (int p = 0; p < 4; p++) for (int s = 0; s < 3; s++) for (int r = 0; r < 4; r++) for (int w = 0; w < 4; w++) { int[] t = [p, s, r, w]; var v = def.Parties.Select(x => probe.Evaluate(x.Id, t)).ToArray(); if (v.All(x => x >= -34)) { feasible++; Console.WriteLine($"  {def.Issues[0].Options[p],-10} {def.Issues[1].Options[s],-8} {def.Issues[2].Options[r],-10} {def.Issues[3].Options[w],-7} {string.Join(" / ", v)}"); } }
        Console.WriteLine($"dosažitelných dohod {feasible}"); foreach (string plan in new[] { "joint", "concession", "hasty", "idle" }) { int n = a.Int("runs", 20), win = 0, sign = 0, war = 0, score = 0, day = 0; string sample = ""; for (int seed = 1; seed <= n; seed++) { var g = new CongressSim(def); g.S.Rng = new((ulong)seed); ShortBots.Negotiate(g, plan); if (g.S.Success == true) win++; if (g.S.Signed) { sign++; day += (int)(g.S.SignedAt / 24) + 1; } if (g.S.Conflict) war++; score += g.S.Score; if (seed == 1) sample = string.Join("\n", g.S.Log.Select(l => $"    {g.Clock.At(l.Hour):d.M. HH}h {loc.T(l.Text)}")) + "\n    " + string.Join(", ", g.Goals().Select(x => $"{x.id} {x.have}/{x.need}{(x.ok ? "" : "!")}")); } Console.WriteLine($"{plan,-11} úspěch {win}/{n}, podepsáno {sign} (den {(sign == 0 ? 0 : day / sign)}), konflikt {war}, skóre {score / n}"); if (a.Has("log")) Console.WriteLine(sample); }
        return 0;
    }
}
