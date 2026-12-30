using System.Text.Json;
using System.Text.Json.Nodes;
using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Content;

/// <summary>Reads data files, applying active mod patches (RFC 7386 merge patch) on top of the base game.</summary>
public sealed class DataFiles(string root)
{
    public readonly string Root = root;
    /// <summary>Directories of active mods in load order. Files under mod/data override or patch the base data.</summary>
    public List<string> ModDirs = [];
    readonly List<(string rel, JsonNode patch, string name)> extra = [];
    /// <summary>The same data with one more patch on top, used by custom scenarios.</summary>
    public DataFiles With(string rel, JsonNode patch, string name) { var d = new DataFiles(Root) { ModDirs = ModDirs }; d.extra.AddRange(extra); d.extra.Add((rel, patch, name)); return d; }

    public static string FindRoot(string? start = null)
    {
        foreach (var s in new[] { start, Environment.GetEnvironmentVariable("KH_DATA"), AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            for (var d = s == null ? null : new DirectoryInfo(s); d != null; d = d.Parent)
            {
                if (File.Exists(Path.Combine(d.FullName, "data", "scenarios", "lhota.json"))) return Path.Combine(d.FullName, "data");
                var res = Path.Combine(d.FullName, "Resources", "data");
                if (File.Exists(Path.Combine(res, "scenarios", "lhota.json"))) return res;
            }
        throw new ContentException("data/", "", "složka s daty nebyla nalezena / data folder not found");
    }

    public string PathOf(string rel) => Path.Combine(Root, rel);
    public bool Exists(string rel) => File.Exists(PathOf(rel)) || ModDirs.Any(m => File.Exists(Path.Combine(m, "data", rel)));

    public T Load<T>(string rel, JsonSerializerOptions? options = null)
    {
        options ??= Json.Content;
        string file = "data/" + rel;
        JsonNode? node = File.Exists(PathOf(rel)) ? Parse(PathOf(rel), file) : null;
        foreach (var m in ModDirs)
        {
            string full = Path.Combine(m, "data", rel), patch = Path.Combine(m, "data", rel[..^5] + ".patch.json");
            string mod = Path.GetFileName(m);
            if (File.Exists(full)) { node = Parse(full, $"mods/{mod}/{file}"); Check<T>(node, $"mods/{mod}/{file}", options); }
            if (File.Exists(patch))
            {
                string pf = $"mods/{mod}/data/{rel[..^5]}.patch.json";
                node = Merge(node, Parse(patch, pf), pf, ""); Check<T>(node, pf, options);
            }
        }
        foreach (var (r, p, name) in extra) if (r == rel) { node = Merge(node, p, $"scenarios/{name}.json", "patch"); Check<T>(node, $"scenarios/{name}.json", options); }
        if (node == null) throw new ContentException(file, "", "soubor chybí / file is missing");
        return Check<T>(node, file, options);
    }

    static T Check<T>(JsonNode? node, string file, JsonSerializerOptions options)
    {
        try { return node.Deserialize<T>(options) ?? throw new ContentException(file, "", "prázdný obsah / empty"); }
        catch (JsonException e) { throw new ContentException(file, e.Path ?? "", e.Message); }
    }

    static JsonNode? Parse(string path, string shown)
    {
        try { return JsonNode.Parse(File.ReadAllText(path), null, new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException e) { throw new ContentException(shown, $"řádek {e.LineNumber + 1}", e.Message); }
    }

    /// <summary>
    /// Merge patch with two additions for lists: {"@id":{"x":{...}}} patches the item whose "id" is x, {"@add":[...]} appends.
    /// </summary>
    static JsonNode? Merge(JsonNode? target, JsonNode? patch, string file, string at)
    {
        if (patch is not JsonObject po) return patch?.DeepClone();
        if (target is JsonArray arr)
        {
            foreach (var (k, v) in po)
            {
                if (k == "@add" && v is JsonArray add) foreach (var x in add) arr.Add(x?.DeepClone());
                else if (k == "@id" && v is JsonObject ids)
                    foreach (var (id, p) in ids)
                    {
                        int i = arr.ToList().FindIndex(n => n is JsonObject o && (string?)o["id"] == id);
                        if (i < 0) throw new ContentException(file, $"{at}/@id/{id}", "položka s tímto id neexistuje / no item with this id");
                        if (p == null) { arr.RemoveAt(i); continue; }
                        var m = Merge(arr[i]!.DeepClone(), p, file, $"{at}/{id}"); arr[i] = m;
                    }
                else throw new ContentException(file, $"{at}/{k}", "seznam lze měnit jen přes @id nebo @add / lists accept only @id or @add");
            }
            return arr;
        }
        var res = target as JsonObject ?? new JsonObject();
        foreach (var (k, v) in po)
        {
            if (v == null) { res.Remove(k); continue; }
            var old = res[k]; res.Remove(k);
            res[k] = Merge(old, v, file, $"{at}/{k}");
        }
        return res;
    }
}
