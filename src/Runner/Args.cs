namespace HollowArmistice.Runner;

public sealed class Args
{
    public readonly string Verb = "";
    public readonly List<string> Positional = [];
    readonly Dictionary<string, string> _o = [];
    public Args(string[] a)
    {
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--")) { bool v = i + 1 < a.Length && !a[i + 1].StartsWith("--"); _o[a[i][2..]] = v ? a[++i] : "1"; }
            else if (Verb == "") Verb = a[i]; else Positional.Add(a[i]);
    }
    public string Str(string k, string d = "") => _o.GetValueOrDefault(k, d);
    public int Int(string k, int d) => int.TryParse(Str(k), out int v) ? v : d;
    public bool Has(string k) => _o.ContainsKey(k);
}
