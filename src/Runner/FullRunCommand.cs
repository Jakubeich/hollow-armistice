using System.Diagnostics;
using System.Text.Json;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Runner;

/// <summary>One complete automatic game (acceptance test T13): plays past the final review and checks the state every day. The result is written as JSON for tools/t13_report.py.</summary>
public static class FullRunCommand
{
    static SortedDictionary<string, string> Holders(WorldSim w, short[] admin)
    {
        var all = new SortedDictionary<string, string>(StringComparer.Ordinal); foreach (var g in Enumerable.Range(0, admin.Length).GroupBy(r => w.Map.Areas[w.Map.Regions[r].Area].id)) all[g.Key.Trim()] = string.Join(" ", g.GroupBy(r => admin[r]).OrderByDescending(q => q.Count()).ThenBy(q => q.Key).Select(q => (q.Key < 0 ? "-" : w.S.Countries[q.Key].Tag) + ":" + q.Count())); return all;
    }
    public static int Run(Args o)
    {
        string scenario = o.Str("scenario", "1937"), path = Path.GetFullPath(o.Str("out", $"build/t13/{scenario}-{o.Int("seed", 1)}.json")); Directory.CreateDirectory(Path.GetDirectoryName(path)!); var content = WorldLoader.Load(new DataFiles(DataFiles.FindRoot()));
        var w = WorldFactory.Create(content, scenario, new GameSettings { Scenario = scenario, AiMode = o.Str("mode", "historical"), Seed = (ulong)o.Int("seed", 1) }); var problems = new SortedDictionary<string, (int count, string first)>(StringComparer.Ordinal);
        void Bad(string kind, string detail) { if (!problems.TryGetValue(kind, out var p)) Console.WriteLine($"  {w.Now:yyyy-MM-dd} {kind}: {detail}"); problems[kind] = (p.count + 1, p.first ?? $"{w.Now:yyyy-MM-dd}: {detail}"); }
        int extra = o.Int("extra", 30), limit = o.Int("days", 5200), after = 0, days = 0, saves = 0; double slowest = 0; var sw = Stopwatch.StartNew(); var years = new List<object>(); var fought = new Dictionary<int, long>(); var strength0 = Industry(w); string stop = "";
        var admin = new short[w.R]; var held = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal); // who held each area on the last day of a war
        while (days < limit && after < extra)
        {
            var one = Stopwatch.StartNew(); var open = w.S.Wars.Where(x => x.End < 0).ToArray(); if (open.Length > 0) for (int r = 0; r < admin.Length; r++) admin[r] = w.S.Regions[r].Admin;
            try { for (int h = 0; h < 24; h++) w.Step(); } catch (Exception e) { Bad("exception", e.GetType().Name + ": " + e.Message + " " + e.StackTrace?.Split('\n')[0].Trim()); stop = "exception"; break; }
            foreach (var x in open) if (x.End >= 0) held[x.Name.TrimStart('@')] = Holders(w, admin);
            days++; slowest = Math.Max(slowest, one.Elapsed.TotalSeconds); if (w.S.Outcome != "") after++; Daily(w, Bad, fought);
            if (w.Now.Month == 1 && w.Now.Day == 1)
            {
                // a yearly save is loaded into a second world; both must describe the same state
                byte[] bytes = Json.Bytes(w.S); saves++; if (Json.Hash(JsonSerializer.Deserialize<WorldState>(bytes, Json.State)!) != Json.Hash(w.S)) Bad("save_roundtrip", "the loaded state differs");
                GC.Collect(); years.Add(new { year = w.Now.Year, state_mb = bytes.Length / 1048576.0, live_mb = GC.GetTotalMemory(true) / 1048576.0, shipments = w.S.Shipments.Count, log = w.S.Log.Count, divisions = w.S.Divisions.Count, industry = Industry(w).world, treasury = w.S.Countries.Sum(c => c.Treasury) / 1000, debt = w.S.Countries.Sum(c => c.Debt) / 1000, wars = w.S.Wars.Count(x => x.End < 0), regions = Regions(w) });
                Console.WriteLine($"{w.Now:yyyy-MM-dd} {days / sw.Elapsed.TotalSeconds:0.0} dnů/s, stav {bytes.Length / 1048576.0:0.0} MB, problémů {problems.Count}");
            }
        }
        if (w.S.Outcome == "") Bad("no_ending", "the final review never came"); if (w.S.Final.Count == 0) Bad("no_score", "no state was scored"); foreach (var f in w.S.Faults) Bad("fault", f); var end = Industry(w);
        var majors = new SortedDictionary<string, object>(StringComparer.Ordinal); foreach (var t in new[] { "GER", "SOV", "UKG", "FRA", "USA", "ITA", "JAP", "CHI", "POL", "CZE" }) if (w.Tag(t) is { } c) majors[t] = new { status = !c.Alive ? "gone" : c.Exile ? "exile" : "home", regions = w.RegionsOf[c.Id].Count, gov = c.Gov.ToString(), industry = end.by.GetValueOrDefault(c.Id), before = strength0.by.GetValueOrDefault(c.Id), dead = c.Dead, civil_dead = c.CivilDead, score = w.S.Final.GetValueOrDefault(t, "") };
        var result = new { held, fired = w.S.Fired.ToDictionary(x => x.Key, x => x.Value), scenario, seed = o.Int("seed", 1), mode = o.Str("mode", "historical"), version = content.Fingerprint, days, date = w.Now.ToString("yyyy-MM-dd"), stop, seconds = sw.Elapsed.TotalSeconds, slowest_day_s = slowest, saves, hash = Json.Hash(w.S), balance = w.BalanceError() ?? "", people = w.PeopleError() ?? "", problems = problems.Select(p => new { kind = p.Key, p.Value.count, p.Value.first }), wars = w.S.Wars.Select(x => new { name = x.Name, start = w.S.Clock.At(x.Start).ToString("yyyy-MM-dd"), end = x.End < 0 ? "" : w.S.Clock.At(x.End).ToString("yyyy-MM-dd"), x.Result, attacker = w.S.Countries[x.Attacker].Tag, defender = w.S.Countries[x.Defender].Tag }), alive = w.S.Countries.Count(c => c.Alive && !c.Exile), final = w.S.Final, majors, map = new SortedDictionary<string, int>(w.S.Countries.Where(c => c.Alive).ToDictionary(c => c.Tag, c => w.S.Regions.Count(r => r.Owner == c.Id)), StringComparer.Ordinal), years };
        File.WriteAllText(path, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); foreach (var p in problems) Console.WriteLine($"  {p.Key}: {p.Value.count}× první {p.Value.first}"); Console.WriteLine($"{scenario}/{o.Int("seed", 1)}: {days} dnů, {sw.Elapsed.TotalSeconds:0} s, konec {w.Now:yyyy-MM-dd}, problémů {problems.Count}, uloženo {path}"); return problems.Count == 0 ? 0 : 1;
    }
    static SortedDictionary<string, int> Regions(WorldSim w) { var d = new SortedDictionary<string, int>(StringComparer.Ordinal); foreach (var t in new[] { "GER", "SOV", "JAP", "CHI", "ITA", "FRA", "UKG", "USA" }) if (w.Tag(t) is { } c) d[t] = w.RegionsOf[c.Id].Count; return d; }
    static (long world, Dictionary<int, long> by) Industry(WorldSim w) { var by = new Dictionary<int, long>(); long all = 0; foreach (var c in w.S.Countries) { long n = w.Score.Value(c, "industry", ""); by[c.Id] = n; all += n; } return (all, by); }
    static void Daily(WorldSim w, Action<string, string> bad, Dictionary<int, long> fought)
    {
        var s = w.S; bool Lasts(int key, bool now, int days) { if (!now) { fought.Remove(-key); return false; } if (!fought.TryGetValue(-key, out long from)) { fought[-key] = w.Hour; return false; } return w.Hour - from > 24 * days; }
        for (int i = 0; i < s.Stock.Length; i++) if (s.Stock[i] < 0) { bad("negative_stock", $"{w.Map.Regions[i / WorldRules.G].Cs} {(Good)(i % WorldRules.G)} {s.Stock[i]}"); break; }
        if (w.BalanceError() is { } b) bad("goods_balance", b); if (w.PeopleError() is { } p) bad("people_balance", p);
        foreach (var d in s.Divisions)
        {
            string id = $"{s.Countries[d.Country].Tag} {d.Name}"; if (d.Sector < -1 || d.Sector >= w.Map.SectorCount) bad("unit_position", id + " " + d.Sector); else if (d.Sector < 0 && !s.Convoys.Any(c => c.Divisions.Contains(d.Id))) bad("unit_lost_at_sea", id); if (d.Men < 0 || d.Cohesion is < 0 or > 100000) bad("unit_values", id); if (!s.Countries[d.Country].Alive) bad("unit_of_dead_state", id);
            if (d.Mode == DivMode.Attack && d.Target >= 0 && !w.BattleAt.ContainsKey(d.Target)) { if (!fought.TryGetValue(d.Id, out long since)) fought[d.Id] = w.Hour; else if (w.Hour - since > 24 * 10) bad("stuck_attack", id); } else fought.Remove(d.Id);
        }
        foreach (var c in s.Countries)
        {
            foreach (var i in c.Ind) if (i.Value is < 0 or > 1000) { bad("indicator_range", c.Tag); break; } if (!c.Alive) continue; if (c.Exile) { /* host -1: the state surrendered, its land is occupied and it waits for a peace; an exile government must sit in a living state */ if (c.Host >= 0 && Lasts(1_000_000 + c.Id, !s.Countries[c.Host].Alive || s.Countries[c.Host].Exile, 3)) bad("exile_with_lost_host", c.Tag); continue; }
            int n = w.RegionsOf[c.Id].Count; if (n == 0) { bad("state_without_land", c.Tag); continue; } if (s.Regions[c.Capital].Admin != c.Id) bad("capital_not_held", c.Tag); if (c.Cabinet.Count == 0) bad("no_government", c.Tag); if (c.Overlord == c.Id) bad("own_overlord", c.Tag); if (c.Debt < 0 || c.Treasury < -1_000_000_000) bad("budget_values", $"{c.Tag} {c.Treasury} {c.Debt}"); if (c.Prisoners < 0 || c.Recruits < 0 || c.Wounded < 0) bad("people_values", c.Tag);
        }
        foreach (var x in s.Wars) if (x.End >= 0 && x.Result is "settle" or "conference" && Lasts(3_000_000 + x.Id, x.End >= 0, 45)) bad("war_without_settlement", x.Name);
        foreach (var x in s.Wars) if (x.End < 0)
        {
            bool A(short m) => s.Countries[m].Alive; if (Lasts(2_000_000 + x.Id, !x.A.Members.Any(A) || !x.D.Members.Any(A), 3)) bad("war_without_side", x.Name); foreach (var m in x.A.Members) if (x.D.Members.Contains(m)) bad("both_sides_of_war", s.Countries[m].Tag);
            // nobody left at home on one side and still no peace after a year
            if ((!x.A.Members.Any(m => A(m) && !s.Countries[m].Exile) || !x.D.Members.Any(m => A(m) && !s.Countries[m].Exile))) { if (!fought.TryGetValue(-x.Id, out long since)) fought[-x.Id] = w.Hour; else if (w.Hour - since > 24 * 365) bad("unsolvable_peace", x.Name); } else fought.Remove(-x.Id);
        }
        if (s.Shipments.Count > 40000) bad("shipments_runaway", s.Shipments.Count.ToString()); if (s.Offers.Count > 5000) bad("offers_runaway", s.Offers.Count.ToString()); if (s.Events.Count > 500) bad("events_runaway", s.Events.Count.ToString());
    }
}
