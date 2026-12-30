using System.Text.Json;
using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Content;

/// <summary>mod.json of one package. Packages hold only data: nothing in them is ever executed.</summary>
public sealed class ModManifest
{
    public string Name = "", NameEn = "", Version = "1.0.0", Author = "", Description = "", DescriptionEn = "", GameVersion = "*";
    public string[] Dependencies = [];
}
public sealed class ModInfo { public string Id = "", Dir = ""; public bool BuiltIn; public ModManifest Manifest = new(); public string Problem = ""; }

public static class ModCatalog
{
    /// <summary>Later roots win when two packages share an id, so a player's copy may replace a bundled sample.</summary>
    public static List<ModInfo> Scan(params string[] roots)
    {
        var res = new SortedDictionary<string, ModInfo>(StringComparer.Ordinal);
        for (int r = 0; r < roots.Length; r++)
        {
            if (!Directory.Exists(roots[r])) continue; foreach (var dir in Directory.GetDirectories(roots[r]).Order(StringComparer.Ordinal))
            {
                string id = Path.GetFileName(dir), file = Path.Combine(dir, "mod.json"), shown = $"mods/{id}/mod.json"; if (id.StartsWith('.')) continue; var m = new ModInfo { Id = id, Dir = dir, BuiltIn = r == 0 }; res[id] = m;
                if (!File.Exists(file)) { m.Problem = $"{shown}: soubor chybí / file is missing"; m.Manifest.Name = id; continue; }
                try { m.Manifest = JsonSerializer.Deserialize<ModManifest>(File.ReadAllText(file), Json.Content) ?? throw new JsonException("prázdný obsah / empty"); if (m.Manifest.Name == "") m.Problem = $"{shown}: name – povinné pole / required field"; }
                catch (JsonException e) { m.Problem = $"{shown}: {e.Path} {e.Message}"; m.Manifest = new() { Name = id }; }
            }
        }
        return [.. res.Values];
    }

    /// <summary>Checks versions, dependencies and order, then really loads all content with the packages applied. Returns the first problem or an empty string.</summary>
    public static string Validate(string dataRoot, IReadOnlyList<ModInfo> active, string gameVersion, bool world = true)
    {
        for (int i = 0; i < active.Count; i++)
        {
            var m = active[i]; string f = $"mods/{m.Id}/mod.json"; if (m.Problem != "") return m.Problem; if (!Fits(m.Manifest.GameVersion, gameVersion)) return $"{f}: game_version – vyžaduje {m.Manifest.GameVersion}, hra má {gameVersion} / requires {m.Manifest.GameVersion}, the game is {gameVersion}";
            foreach (var d in m.Manifest.Dependencies) { int at = -1; for (int k = 0; k < active.Count; k++) if (active[k].Id == d) at = k; if (at < 0) return $"{f}: dependencies – chybí modifikace {d} / missing modification {d}"; if (at > i) return $"{f}: dependencies – {d} se musí načíst dřív / {d} must be loaded earlier"; }
        }
        try
        {
            var data = new DataFiles(dataRoot) { ModDirs = active.Select(m => m.Dir).ToList() }; _ = new Localizer(data); TrainingLoader.Load(data); ScenarioLoader.Islands(data); ScenarioLoader.Congress(data); ScenarioList.All(data); if (world) WorldLoader.Load(data); return "";
        }
        catch (ContentException e) { return e.Message; }
        catch (IOException e) { return e.Message; }
    }
    /// <summary>"*", "1.2.0" (exact) or "&gt;=1.2.0".</summary>
    public static bool Fits(string need, string have) { if (need is "" or "*") return true; bool min = need.StartsWith(">="); if (!Version.TryParse(min ? need[2..].Trim() : need.Trim(), out var n) || !Version.TryParse(have, out var h)) return false; return min ? h >= n : h == n; }
}

/// <summary>A short scenario made by a player or a package: a name and a merge patch over one of the built-in scenarios.</summary>
public sealed class CustomScenario
{
    public string Id = "", Kind = "", Name = "", NameEn = "", Author = "", Description = "", DescriptionEn = ""; public System.Text.Json.Nodes.JsonObject Patch = [];
    [System.Text.Json.Serialization.JsonIgnore] public string Pack = "", Path = "";
}
public static class ScenarioList
{
    public static readonly string[] Kinds = ["lhota", "islands", "congress"];
    /// <summary>data/scenarios/custom/*.json of every active package, then the player's own folder. A damaged file is reported, not hidden.</summary>
    public static List<CustomScenario> All(DataFiles data, string own = "", List<string>? problems = null)
    {
        var res = new List<CustomScenario>(); foreach (var (dir, pack) in data.ModDirs.Select(m => (System.IO.Path.Combine(m, "data", "scenarios", "custom"), System.IO.Path.GetFileName(m))).Append((own, "")))
        {
            if (dir == "" || !Directory.Exists(dir)) continue; foreach (var f in Directory.GetFiles(dir, "*.json").Order(StringComparer.Ordinal))
            {
                string shown = (pack == "" ? "scenarios/" : $"mods/{pack}/data/scenarios/custom/") + System.IO.Path.GetFileName(f); try
                {
                    CustomScenario s; try { s = JsonSerializer.Deserialize<CustomScenario>(File.ReadAllText(f), Json.Content)!; } catch (JsonException e) { throw new ContentException(shown, e.Path ?? "", e.Message); }
                    if (!Kinds.Contains(s.Kind)) throw new ContentException(shown, "kind", string.Join(" | ", Kinds)); if (s.Name == "") throw new ContentException(shown, "name", "povinné pole / required field"); s.Id = System.IO.Path.GetFileNameWithoutExtension(f); s.Pack = pack; s.Path = f; Check(data, s); res.RemoveAll(x => x.Id == s.Id); res.Add(s);
                }
                catch (ContentException e) when (problems != null) { problems.Add(e.Message); }
            }
        }
        return res;
    }
    public static string FileOf(string kind) => $"scenarios/{kind}.json";
    public static void Check(DataFiles data, CustomScenario s) { var d = data.With(FileOf(s.Kind), s.Patch, s.Id); if (s.Kind == "lhota") TrainingLoader.Load(d); else if (s.Kind == "islands") ScenarioLoader.Islands(d); else ScenarioLoader.Congress(d); }
    public static void Save(DataFiles data, string own, CustomScenario s) { Check(data, s); Directory.CreateDirectory(own); File.WriteAllText(System.IO.Path.Combine(own, s.Id + ".json"), JsonSerializer.Serialize(s, new JsonSerializerOptions(Json.Content) { WriteIndented = true })); }
}
