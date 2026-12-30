using System.Text.Json;
using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Content;

/// <summary>Flat key → text tables. All *.json files in data/localization/{lang}/ are merged, mods may add more.</summary>
public sealed class Localizer
{
    public static readonly string[] Languages = ["cs", "en"];
    readonly Dictionary<string, Dictionary<string, string>> _tables = [];
    public string Language = "cs";
    public readonly HashSet<string> Missing = [];

    public Localizer(DataFiles data, string language = "cs")
    {
        Language = language;
        foreach (var l in Languages)
        {
            var t = _tables[l] = [];
            foreach (var root in new[] { data.Root }.Concat(data.ModDirs.Select(m => Path.Combine(m, "data"))))
            {
                var dir = Path.Combine(root, "localization", l);
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.json").Order(StringComparer.Ordinal))
                    try { foreach (var (k, v) in JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f), Json.Content)!) t[k] = v; }
                    catch (JsonException e) { throw new ContentException(Path.GetRelativePath(Path.GetDirectoryName(data.Root)!, f), e.Path ?? "", e.Message); }
            }
        }
    }

    public IReadOnlyDictionary<string, string> Table(string lang) => _tables[lang];
    public bool Has(string key) => _tables[Language].ContainsKey(key);
    public void Add(string lang, string key, string text) => _tables[lang][key] = text;

    public string T(string key, params object[] args)
    {
        if (!_tables[Language].TryGetValue(key, out var s) && !_tables["en"].TryGetValue(key, out s)) { Missing.Add(key); s = key; }
        if (args.Length == 0) return s;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i] switch { string x when x.StartsWith('@') => T(x[1..]), Fix f => f.ToString("0.##"), var o => o.ToString() ?? "" };
            s = s.Replace("{" + i + "}", Language == "cs" && args[i] is Fix ? a.Replace('.', ',') : a);
        }
        return s;
    }
    public string T(Msg m) => T(m.Key, m.Args);
}
