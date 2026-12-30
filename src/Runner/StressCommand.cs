using System.Diagnostics;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Runner;

/// <summary>Stress world of the brief, section 16.4: the 1941 world filled up to the required numbers, measured for thirty days in three repetitions.</summary>
public static class StressCommand
{
    const int Divisions = 3000, WingsWanted = 300, ForcesWanted = 150, ShipmentsWanted = 10000;
    public static int Run(Args o)
    {
        int days = o.Int("days", 30), runs = o.Int("runs", 3); var content = WorldLoader.Load(new DataFiles(DataFiles.FindRoot())); var start = Build(content); string csv = "beh;den;sekund;hodin_za_s;zasilek;pamet_mb\n", first = ""; int bad = 0;
        Console.WriteLine($"vlád {start.S.Countries.Count(c => c.Alive)}, sektorů {start.Map.SectorCount}, krajů {start.R}, divizí {start.S.Divisions.Count}, letek {start.S.Wings.Count}, svazů {start.S.Forces.Count}, zásilek {start.S.Shipments.Count}, válek {start.S.Wars.Count}, linek {start.S.Lines.Count}, smluv {start.S.Treaties.Count(t => t.Active)}"); byte[] bytes = Json.Bytes(start.S); if (o.Has("save")) { start.SetHuman(start.Tag("GER")!, true); string p = Path.GetFullPath(o.Str("save")); new SaveSystem(Path.GetDirectoryName(p)!).Save(Path.GetFileNameWithoutExtension(p), new SaveHeader { Kind = "world", Scenario = "1941", Title = "stress", Country = "GER", GameDate = start.Now.ToString("yyyy-MM-dd HH:00"), ContentHash = content.Fingerprint }, start.S); }
        for (int run = 1; run <= runs; run++)
        {
            var w = new WorldSim(content, System.Text.Json.JsonSerializer.Deserialize<WorldState>(bytes, Json.State)!); var all = Stopwatch.StartNew(); var steps = new List<double>(days * 24); long min = long.MaxValue;
            for (int d = 1; d <= days; d++) { var sw = Stopwatch.StartNew(); for (int h = 0; h < 24; h++) { var one = Stopwatch.StartNew(); if (h == 0) Fill(w); w.Step(); steps.Add(one.Elapsed.TotalMilliseconds); } min = Math.Min(min, w.S.Shipments.Count); csv += $"{run};{d};{sw.Elapsed.TotalSeconds:0.000};{24 / sw.Elapsed.TotalSeconds:0};{w.S.Shipments.Count};{GC.GetTotalMemory(false) / 1048576}\n"; }
            double sec = all.Elapsed.TotalSeconds; steps.Sort(); string hash = Json.Hash(w.S); if (first == "") first = hash; if (hash != first || w.BalanceError() != null || w.PeopleError() != null) bad++;
            Console.WriteLine($"běh {run}: {sec:0.0} s, {days * 24 / sec:0} hodin/s, hodina medián {steps[steps.Count / 2]:0.0} ms, 95. percentil {steps[steps.Count * 95 / 100]:0.0} ms, nejdelší {steps[^1]:0.0} ms, zásilek nejméně {min}, na konci divizí {w.S.Divisions.Count}, otisk {hash}, bilance {w.BalanceError() ?? "v pořádku"}, lidé {w.PeopleError() ?? "v pořádku"}");
            Console.WriteLine("  " + string.Join(", ", w.Perf.Ticks.Keys.OrderByDescending(w.Perf.Ms).Take(10).Select(k => $"{k} {w.Perf.Ms(k):0} ms")));
            if (run < runs) continue; var dir = Path.Combine(Path.GetTempPath(), "hollow-armistice-stress"); var saves = new SaveSystem(dir); var t = Stopwatch.StartNew(); string file = saves.Save("stress", new SaveHeader { Kind = "world" }, w.S); double save = t.Elapsed.TotalSeconds; t.Restart(); var (_, st) = saves.Load<WorldState>("stress"); _ = new WorldSim(content, st); Console.WriteLine($"uložení {save:0.00} s, načtení {t.Elapsed.TotalSeconds:0.00} s, soubor {new FileInfo(file).Length / 1048576.0:0.0} MB, shodný stav {(Json.Hash(st) == hash ? "ano" : "NE")}"); File.Delete(file);
        }
        GC.Collect(); Console.WriteLine($"paměť: živá data {GC.GetTotalMemory(true) / 1048576} MB, proces {Process.GetCurrentProcess().WorkingSet64 / 1048576} MB, výsledky {(bad == 0 ? "shodné a v bilanci" : "CHYBA")}"); if (o.Has("csv")) File.WriteAllText(o.Str("csv"), csv); return bad == 0 ? 0 : 1;
    }
    static WorldSim Build(WorldContent content)
    {
        var w = WorldFactory.Create(content, "1941", new GameSettings { Scenario = "1941", Seed = 1941 }); var s = w.S; var src = s.Divisions.ToList();
        for (int i = 0, tries = 0; s.Divisions.Count < Divisions && tries < 200000; i++, tries++)
        {
            var a = src[i % src.Count]; var c = s.Countries[a.Country]; if (c.Exile) continue; if (c.Recruits < a.Men) w.Politics.Draft(c, a.Men - c.Recruits); if (c.Recruits < a.Men) continue; var d = Json.Clone(a); d.Id = w.Id(); d.Name = a.Name + "/" + s.Divisions.Count; c.Recruits -= d.Men; c.Active += d.Men; s.Divisions.Add(d); for (int k = 0; k < 8; k++) s.Ledger.Initial[(int)Good.SmallArms + k] += d.Eq[k] * 1000L; Good[] kept = [Good.Food, Good.Munitions, Good.Fuel, Good.SpareParts]; for (int k = 0; k < 4; k++) s.Ledger.Initial[(int)kept[k]] += d.Store[k];
        }
        var wings = s.Wings.ToList(); for (int i = 0; s.Wings.Count < WingsWanted; i++) { var a = Json.Clone(wings[i % wings.Count]); a.Id = w.Id(); s.Wings.Add(a); s.Ledger.Initial[(int)a.Type] += a.Planes * 1000L; }
        var ships = s.Ships.GroupBy(x => x.Force).Where(g => g.Key >= 0 && g.Count() > 1).OrderByDescending(g => g.Count()).ToList(); for (int i = 0; s.Forces.Count < ForcesWanted && i < ships.Count * 4; i++) { var l = ships[i % ships.Count].Where(x => x.Force == ships[i % ships.Count].First().Force).ToList(); var f = s.Forces.Find(x => x.Id == l[0].Force); if (f == null || l.Count < 2) continue; var n = Json.Clone(f); n.Id = w.Id(); s.Forces.Add(n); foreach (var x in l.Take(l.Count / 2)) x.Force = n.Id; }
        w = new WorldSim(content, s); foreach (var (a, b) in new[] { ("GER", "SOV"), ("JAP", "USA"), ("ITA", "TUR"), ("BRA", "ARG") }) { var x = w.Tag(a); var y = w.Tag(b); if (x == null || y == null) continue; if (!w.War.CanDeclare(x, y, out string why)) { Console.WriteLine($"válka {a}–{b}: {why}"); continue; } w.War.Declare(x, y, "stress", [new WarGoal { By = x.Id, Against = y.Id, Kind = "puppet" }]); }
        Fill(w); return w;
    }
    /// <summary>Keeps ten thousand shipments on the way: small food deliveries between regions of the same state next to the ordinary traffic.</summary>
    static void Fill(WorldSim w)
    {
        for (int round = 0; round < 60 && w.S.Shipments.Count < ShipmentsWanted; round++) foreach (var c in w.S.Countries)
        {
            if (!c.Alive || c.Exile) continue; var regs = w.RegionsOf[c.Id]; if (regs.Count < 3) continue; int to = regs[(int)((w.Day * 7 + round * 5) % regs.Count)]; var tree = w.Logistics.Routes(to, c.Id);
            foreach (int from in regs) { if (from == to || tree.Cost[from] == int.MaxValue || w.S.Shipments.Count >= ShipmentsWanted) continue; w.Logistics.Send(c, Good.Food, 100, w.Logistics.PathFrom(tree, from), Cat.Food); } w.Logistics.Release(tree);
        }
    }
}
