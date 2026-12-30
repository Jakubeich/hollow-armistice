using HollowArmistice.Content;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Runner;

public static class ScenarioCommand
{
    sealed class Plan { public int Id, BuildDay; public int[] MilitaryFirstDays = []; }

    public static int Run(Args a)
    {
        var data = new DataFiles(DataFiles.FindRoot());
        var loc = new Localizer(data, a.Str("lang", "cs"));
        string file = a.Positional.Count > 0 ? a.Positional[0] : "data/scenarios/lhota.json";
        var def = TrainingLoader.Load(data, file.Replace('\\', '/').Split("data/")[^1]);
        int days = a.Int("days", def.DurationDays);
        var plan = data.Load<List<Plan>>("scenarios/lhota_plans.json").Find(p => p.Id == a.Int("case", 1)) ?? throw new ContentException("lhota_plans.json", "id", "neznámý plán");
        var sim = new TrainingSim(def, days > def.DurationDays);
        Console.WriteLine($"{def.Title} – plán {plan.Id}, {days} dní");
        Console.WriteLine("Den Přednost Most Celkem Hrádek Sedlo +Rezerva Krytí Sklad Zbylá rezerva");
        int shown = 0;
        while (!sim.Finished && sim.Day <= days)
        {
            if (sim.S.Clock.HourOfDay == 0)
            {
                sim.Submit(new Command("SetPriority", ("first", plan.MilitaryFirstDays.Contains(sim.Day) ? "sedlo" : "hradek")));
                if (sim.Day == plan.BuildDay) sim.Submit(new Command("StartProject", ("project", "detour")));
            }
            sim.Step();
            if (sim.S.Days.Count > shown)
            {
                var d = sim.S.Days[shown++];
                Console.WriteLine($"{d.Day,3} {def.Nodes.Find(n => n.Id == d.First)!.Name,-8} {d.BridgeCapacity,4} {d.TotalCapacity,6} {d.TownDelivered,6} {d.MilitaryDelivered,5} {d.ReserveUsed,8} {(d.Coverage * 100).Round(),4}% {d.StockAfter,5} {d.ReserveAfter,14}");
            }
        }
        var s = sim.S;
        if (s.PhaseTwo) foreach (var l in s.Log.Where(l => l.Hour >= 120)) Console.WriteLine($"  {s.Clock.At(l.Hour):d.M. HH}h {loc.T(l.Text)}");
        Console.WriteLine($"Výsledek: Hrádek {s.Delivered["hradek"]}, Sedlo {s.Delivered["sedlo"]}, rezerva {s.Reserve}, sklad {s.Stock}, důvěra {s.Trust}, úspěch {(s.Success == true ? "ano" : "ne")}, otisk {Json.Hash(s)}");
        return 0;
    }
}
