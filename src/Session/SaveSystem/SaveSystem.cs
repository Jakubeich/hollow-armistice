using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Session;

public sealed class SaveHeader
{
    public int Format = SaveSystem.CurrentFormat;
    public string GameVersion = "", Kind = "", Scenario = "", Title = "", Country = "", GameDate = "", SavedAt = "";
    public string ContentHash = "", StateHash = "", ThumbnailPng = "", Custom = "", Seats = "";
    public List<string> Mods = [];
}
public sealed class SaveEntry { public string Slot = "", Path = ""; public SaveHeader? Header; public string? Problem; public bool HasBackup; public DateTime Modified; }
public sealed class SaveProblem(string message) : Exception(message);

/// <summary>
/// File layout: "KHSAVE1\n", one line of JSON header, then a gzip stream with the JSON state.
/// A save goes to a temporary file, is read back and verified, and only then replaces the old one, which stays as .bak.
/// </summary>
public sealed class SaveSystem(string directory)
{
    public const int CurrentFormat = 3;
    const string Magic = "KHSAVE1";
    public readonly string Directory = directory;
    /// <summary>Upgrades from format N to N+1 working on raw JSON.</summary>
    public static readonly Dictionary<int, Action<JsonNode>> Migrations = [];

    string PathOf(string slot) => Path.Combine(Directory, string.Concat(slot.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ' ' ? c : '_')) + ".khsave");

    Task pending = Task.CompletedTask;
    /// <summary>Waits for an automatic save that is still being written. Every other work with the files starts with it.</summary>
    public void Finish() => pending.Wait();

    public string Save<T>(string slot, SaveHeader h, T state) { Finish(); return Write(slot, h, Json.Bytes(state)); }
    string Write(string slot, SaveHeader h, byte[] body)
    {
        System.IO.Directory.CreateDirectory(Directory);
        h.StateHash = Hash(body); h.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string path = PathOf(slot), tmp = path + ".tmp", bak = path + ".bak";
        using (var fs = File.Create(tmp))
        {
            fs.Write(Encoding.UTF8.GetBytes(Magic + "\n" + JsonSerializer.Serialize(h, Json.State) + "\n"));
            using (var gz = new GZipStream(fs, CompressionLevel.Fastest, true)) gz.Write(body);
            fs.Flush(true);
        }
        var (_, check) = ReadRaw(tmp);
        if (Hash(check) != h.StateHash) { File.Delete(tmp); throw new SaveProblem("save.verify_failed"); }
        if (File.Exists(path)) File.Move(path, bak, true);
        File.Move(tmp, path, true);
        return path;
    }

    /// <summary>Three rotating automatic slots, the oldest is replaced.</summary>
    public string AutoSave<T>(SaveHeader h, T state)
    {
        Finish(); var slot = Oldest(); Save(slot, h, state);
        return slot;
    }
    string Oldest() => Enumerable.Range(1, 3).Select(i => $"auto-{i}").OrderBy(s => File.Exists(PathOf(s)) ? File.GetLastWriteTimeUtc(PathOf(s)) : DateTime.MinValue).First();
    /// <summary>The same without holding up the game: the state is copied at once, compression, check and writing run beside the game. The caller learns about a failure from another thread.</summary>
    public void AutoSaveBeside<T>(SaveHeader h, T state, Action<string> failed)
    {
        Finish(); var body = Json.Bytes(state); pending = Task.Run(() => { try { Write(Oldest(), h, body); } catch (Exception e) when (e is SaveProblem or IOException or UnauthorizedAccessException) { failed(e.Message); } });
    }

    public (SaveHeader header, T state) Load<T>(string slot, bool backup = false)
    {
        Finish(); string path = PathOf(slot) + (backup ? ".bak" : "");
        if (!File.Exists(path)) throw new SaveProblem("save.missing");
        var (h, body) = ReadRaw(path);
        if (h.Format > CurrentFormat) throw new SaveProblem("save.newer");
        if (Hash(body) != h.StateHash) throw new SaveProblem("save.damaged");
        try
        {
            if (h.Format < CurrentFormat)
            {
                var node = JsonNode.Parse(body)!;
                for (int f = h.Format; f < CurrentFormat; f++) if (Migrations.TryGetValue(f, out var m)) m(node);
                h.Format = CurrentFormat;
                return (h, node.Deserialize<T>(Json.State)!);
            }
            return (h, JsonSerializer.Deserialize<T>(body, Json.State)!);
        }
        catch (JsonException) { throw new SaveProblem("save.damaged"); }
    }

    static (SaveHeader, byte[]) ReadRaw(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            string Line() { var b = new List<byte>(); int c; while ((c = fs.ReadByte()) >= 0 && c != '\n') b.Add((byte)c); return Encoding.UTF8.GetString([.. b]); }
            if (Line() != Magic) throw new SaveProblem("save.not_a_save");
            var h = JsonSerializer.Deserialize<SaveHeader>(Line(), Json.State)!;
            using var gz = new GZipStream(fs, CompressionMode.Decompress);
            using var ms = new MemoryStream(); gz.CopyTo(ms);
            return (h, ms.ToArray());
        }
        catch (Exception e) when (e is JsonException or InvalidDataException or EndOfStreamException) { throw new SaveProblem("save.damaged"); }
    }

    public List<SaveEntry> List()
    {
        Finish(); if (!System.IO.Directory.Exists(Directory)) return [];
        var res = new List<SaveEntry>();
        foreach (var f in System.IO.Directory.GetFiles(Directory, "*.khsave"))
        {
            var e = new SaveEntry { Slot = Path.GetFileNameWithoutExtension(f), Path = f, Modified = File.GetLastWriteTime(f), HasBackup = File.Exists(f + ".bak") };
            try
            {
                using var r = new StreamReader(f);
                if (r.ReadLine() != Magic) e.Problem = "save.not_a_save";
                else { e.Header = JsonSerializer.Deserialize<SaveHeader>(r.ReadLine()!, Json.State); if (e.Header!.Format > CurrentFormat) e.Problem = "save.newer"; }
            }
            catch (Exception) { e.Problem = "save.damaged"; }
            res.Add(e);
        }
        return res.OrderByDescending(x => x.Modified).ToList();
    }

    public void Delete(string slot) { Finish(); File.Delete(PathOf(slot)); File.Delete(PathOf(slot) + ".bak"); }
    static string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b))[..16];
}
