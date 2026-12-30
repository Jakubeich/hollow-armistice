using System.Text.Json.Nodes;
using HollowArmistice.Content;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Runner;

/// <summary>Runs a world and its reloaded copy side by side and names the first value in which they differ.</summary>
public static class ResumeCommand
{
    public static int Run(Args o)
    {
        var content = WorldLoader.Load(new DataFiles(DataFiles.FindRoot())); var a = WorldFactory.Create(content, o.Str("scenario", "1937"), new GameSettings { Seed = (ulong)o.Int("seed", 1937), AiMode = o.Str("mode", "historical") });
        for (int i = 0; i < o.Int("before", 8) * 24; i++) a.Step(); var b = a.Clone(); int days = o.Int("days", 90), again = o.Int("again", 1000);
        for (int h = 0; h < days * 24; h++)
        {
            string prev = ""; a.Step(); b.Step(); if (o.Has("hourly") || h % 24 == 23) if (Json.Hash(a.S) != Json.Hash(b.S)) { Console.WriteLine($"rozdíl po {h + 1} hodinách, {a.Now:yyyy-MM-dd HH}"); int n = 0; Diff(JsonNode.Parse(Json.Bytes(a.S)), JsonNode.Parse(Json.Bytes(b.S)), prev, ref n); return 1; }
            if (h > 0 && h % (again * 24) == 0) b = a.Clone();
        }
        Console.WriteLine($"shodné po {days} dnech, otisk {Json.Hash(a.S)}"); return 0;
    }
    static void Diff(JsonNode? a, JsonNode? b, string path, ref int n)
    {
        if (n > 7 && path.PadRight(1)[1..].Split('.')[0] != "Stock" || n > 25) return; if (a is JsonObject x && b is JsonObject y) { foreach (var (k, v) in x) if (k != "Log") { if (path == "") n = 0; if (path == "" && k == "Stock") n = 23; Diff(v, y[k], path + "." + k, ref n); } return; }
        if (a is JsonArray p && b is JsonArray q) { if (p.Count != q.Count) { Console.WriteLine($"{path}: délka {p.Count} / {q.Count}"); n++; } for (int i = 0; i < Math.Min(p.Count, q.Count); i++) Diff(p[i], q[i], $"{path}[{i}]", ref n); return; }
        string s = a?.ToJsonString() ?? "null", t = b?.ToJsonString() ?? "null"; if (s != t) { n++; Console.WriteLine($"{path}: {s} / {t}"); }
    }
}
