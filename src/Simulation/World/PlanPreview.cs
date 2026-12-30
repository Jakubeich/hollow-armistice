using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>What a plan would bring in the next days. Only values the government itself knows are collected.</summary>
public sealed class PlanResult
{
    public int Hours, FoodService, GoodsService, Energy, Supply, Hungry, Promises, PromisesLate, LinesBlocked, Trust, Delivered, Waiting; public long Treasury, Missing; public long[] Stock = new long[WorldRules.G], Made = new long[WorldRules.G]; public List<string> Refused = [];
}

/// <summary>
/// Runs copies of the world forward and never touches the live game. The copies draw their own random numbers,
/// so a comparison shows a plausible week, not a look into the real future.
/// </summary>
public static class PlanPreview
{
    public static WorldSim Copy(WorldSim w)
    {
        var c = w.Clone(true); c.S.Rng = new RngSet(StableHash.Of("preview:" + w.S.Settings.Seed + ":" + w.Day)); return c;
    }
    public static PlanResult Run(WorldSim copy, int country, IEnumerable<Command> plan, int hours)
    {
        var res = new PlanResult { Hours = hours }; var c = copy.S.Countries[country]; bool human = c.HumanControlled; c.HumanControlled = true;
        foreach (var k in plan) { k.Country = c.Tag; k.Player = "preview"; k.Sequence = 0; var r = copy.Submit(k); if (!r.Ok) res.Refused.Add(r.Reason.Key); }
        var made0 = (long[])c.Produced.Clone(); var sent = copy.S.Shipments.Where(s => s.Payer == country).Select(s => s.Id).ToHashSet(); var seen = new HashSet<int>(sent);
        for (int h = 0; h < hours; h++) { copy.Step(); if (h % 6 == 0) foreach (var s in copy.S.Shipments) if (s.Payer == country) seen.Add(s.Id); }
        c.HumanControlled = human; long pop = 1, f = 0, g = 0, e = 0; foreach (int r in copy.RegionsOf[country]) { var x = copy.S.Regions[r]; long p = x.Civilians / 1000 + 1; pop += p; f += p * x.Food; g += p * x.Goods; e += p * x.Energy; }
        res.FoodService = (int)(f / pop); res.GoodsService = (int)(g / pop); res.Energy = (int)(e / pop); var left = copy.S.Shipments.Where(s => s.Payer == country).ToList(); res.Delivered = seen.Count - left.Count; res.Waiting = left.Count(s => s.State == ShipState.Waiting); res.Treasury = c.Treasury; res.Trust = c.I(Ind.Trust);
        var d = copy.S.Divisions.Where(x => x.Country == country && x.Mode != DivMode.Training).ToList(); res.Supply = d.Count == 0 ? 1000 : (int)d.Average(x => x.Supply); res.Hungry = d.Count(x => x.Supply < 500); for (int i = 0; i < WorldRules.G; i++) { res.Stock[i] = copy.National(country, (Good)i); res.Made[i] = c.Produced[i] >= made0[i] ? c.Produced[i] - made0[i] : c.Produced[i]; }
        foreach (var p in copy.S.Promises) if (p.Country == country && p.State == PromiseState.Agreed && p.Amount > 0) { res.Promises += (int)Math.Min(1000, p.Done * 1000 / p.Amount); if (p.Deadline - copy.Hour < 24 * 14 && p.Done < p.Amount) res.PromisesLate++; }
        res.LinesBlocked = copy.S.Lines.Count(l => l.Country == country && l.Blocked != ""); res.Missing = copy.Logistics.Shortages.TryGetValue(country, out var sh) ? sh.Sum(x => x.Missing) : 0; return res;
    }
}
