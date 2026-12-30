namespace HollowArmistice.Simulation.Core;

/// <summary>The only way anything outside the simulation may change it.</summary>
public sealed class Command
{
    public int Schema = 1;
    public string Player = "host";
    public string Country = "";
    public long Sequence;
    public long ExecuteAtHour;
    public string Type = "";
    public Dictionary<string, string> Payload = [];

    public Command() { }
    public Command(string type, params (string k, string v)[] args)
    {
        Type = type;
        foreach (var (k, v) in args) Payload[k] = v;
    }
    public string Str(string k, string def = "") => Payload.TryGetValue(k, out var v) ? v : def;
    public int Int(string k, int def = 0) => int.TryParse(Str(k), out int v) ? v : def;
    public long Long(string k, long def = 0) => long.TryParse(Str(k), out long v) ? v : def;
    public bool Bool(string k) => Str(k) is "1" or "true";
    public int[] Ints(string k) => Str(k).Length == 0 ? [] : Str(k).Split(',').Select(s => int.TryParse(s, out int v) ? v : -1).ToArray();
}

/// <summary>A localisable message. Arguments that start with '@' are localisation keys themselves.</summary>
public sealed class Msg
{
    public string Key = "";
    public string[] Args = [];
    public Msg() { }
    public Msg(string key, params object[] args)
    {
        Key = key;
        Args = args.Select(a => a is Fix f ? f.ToString("0.##") : a.ToString() ?? "").ToArray();
    }
    public override string ToString() => Args.Length == 0 ? Key : $"{Key}({string.Join(", ", Args)})";
}

public sealed class CommandResult
{
    public bool Ok;
    public Msg Reason = new("ok");
    public long Sequence;
    public static CommandResult Success(Msg? m = null) => new() { Ok = true, Reason = m ?? new("ok") };
    public static CommandResult Fail(string key, params object[] a) => new() { Ok = false, Reason = new(key, a) };
}

/// <summary>One recorded change of a value with its cause, used by the "Causes" panel and diagnostics.</summary>
public sealed class Change
{
    public long Hour;
    public string Subject = "", Field = "";
    public Fix Old, New;
    public Msg Cause = new();
}

/// <summary>Common face of the large campaign and of the small scenarios.</summary>
public interface IScenarioSim
{
    string Kind { get; }
    GameClock Clock { get; }
    void Step();
    /// <summary>Computes a part of an hour and tells whether the hour is complete; a simulation with short hours does all of it.</summary>
    bool Advance() { Step(); return true; }
    /// <summary>Finishes an hour that is under way and tells whether there was one.</summary>
    bool Complete() => false;
    /// <summary>Is an hour under way?</summary>
    bool Partial => false;
    CommandResult Submit(Command c);
    bool Finished { get; }
    object StateObject { get; }
}
