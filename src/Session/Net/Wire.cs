using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net.Sockets;
using System.Reflection;
using System.Text.Json;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Session.Net;

/// <summary>One frame of the protocol: a short JSON head and an optional compressed body.</summary>
public sealed class NetMessage
{
    public string Type = "", Player = "", Text = "", Token = "", Code = "", Version = "", Content = ""; public long Seq, Hour; public int Value; public bool Ok; public Msg? Reason; public Command? Command; public LobbyState? Lobby; public Seat? Seat;
    [System.Text.Json.Serialization.JsonIgnore] public byte[] Body = [];
}
/// <summary>A place at the table. Several seats may share one state when each has its own areas; no areas means the whole government.</summary>
public sealed class Seat
{
    public string Id = "", Name = "", Country = ""; public string[] Areas = []; public bool Observer, Ready, Connected, Host;
    public bool May(string area) => !Observer && (Areas.Length == 0 || Areas.Contains(area));
}
public sealed class ChatLine { public string Name = "", Text = ""; public Msg? Notice; }
public sealed class LobbyState
{
    public string Room = "", Scenario = "1937", Difficulty = "normal", AiMode = "historical", PausedBy = ""; public bool Fog = true, AnyoneSpeed = true, Observers, Running, Paused = true, Resumed; public ulong Seed = 1937; public int Speed = 2; public long Hour; public List<Seat> Seats = []; public List<ChatLine> Chat = [];
    public Seat? Of(string id) => Seats.Find(s => s.Id == id);
}

/// <summary>A TCP connection with its own reader and writer. Received messages wait in a queue until the game loop takes them.</summary>
public sealed class Wire : IDisposable
{
    public const int Port = 47371, HeadLimit = 256 * 1024; public readonly int BodyLimit; readonly TcpClient tcp; readonly NetworkStream net; readonly BlockingCollection<byte[]> output = new(512); readonly CancellationTokenSource stop = new();
    public readonly ConcurrentQueue<NetMessage> Received = new(); public volatile bool Closed; public string Problem = ""; long queued; public long Queued => Interlocked.Read(ref queued); public long BytesIn, BytesOut; public DateTime LastHeard = DateTime.UtcNow;
    public Wire(TcpClient c, int bodyLimit) { tcp = c; BodyLimit = bodyLimit; c.NoDelay = true; net = c.GetStream(); new Thread(Read) { IsBackground = true, Name = "net-read" }.Start(); new Thread(Write) { IsBackground = true, Name = "net-write" }.Start(); }
    public void Send(NetMessage m)
    {
        if (Closed) return; var head = JsonSerializer.SerializeToUtf8Bytes(m, Json.State); var f = new byte[8 + head.Length + m.Body.Length]; BinaryPrimitives.WriteInt32LittleEndian(f, head.Length); BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(4), m.Body.Length); head.CopyTo(f, 8); m.Body.CopyTo(f, 8 + head.Length);
        Interlocked.Add(ref queued, f.Length); if (!output.TryAdd(f)) Close("net.slow");
    }
    void Write() { try { foreach (var f in output.GetConsumingEnumerable(stop.Token)) { net.Write(f); BytesOut += f.Length; Interlocked.Add(ref queued, -f.Length); } } catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException or SocketException) { Close("net.lost"); } }
    void Read()
    {
        try
        {
            var size = new byte[8]; while (!Closed)
            {
                net.ReadExactly(size); int h = BinaryPrimitives.ReadInt32LittleEndian(size), b = BinaryPrimitives.ReadInt32LittleEndian(size.AsSpan(4)); if (h is < 2 or > HeadLimit || b < 0 || b > BodyLimit) { Close("net.bad_data"); return; }
                var head = new byte[h]; net.ReadExactly(head); var body = b == 0 ? [] : new byte[b]; if (b > 0) net.ReadExactly(body); var m = JsonSerializer.Deserialize<NetMessage>(head, Json.State); if (m == null || Received.Count > 2000) { Close("net.bad_data"); return; } m.Body = body; BytesIn += 8 + h + b; LastHeard = DateTime.UtcNow; Received.Enqueue(m);
            }
        }
        catch (JsonException) { Close("net.bad_data"); } catch (Exception e) when (e is IOException or ObjectDisposedException or SocketException) { Close("net.lost"); }
    }
    /// <summary>Lets the writer finish what is queued, then closes; used for a refusal with a reason.</summary>
    public void Finish() { output.CompleteAdding(); var t = DateTime.UtcNow; new Thread(() => { while (Queued > 0 && !Closed && DateTime.UtcNow - t < TimeSpan.FromSeconds(3)) Thread.Sleep(5); Thread.Sleep(50); Close("net.closed"); }) { IsBackground = true }.Start(); }
    public void Close(string why) { if (Closed) return; Problem = why; Closed = true; stop.Cancel(); tcp.Close(); }
    public void Dispose() => Close("net.closed");
}

/// <summary>Splits a view of the world into its parts and sends only those that changed since the last time.</summary>
public sealed class ViewSender
{
    static readonly FieldInfo[] Fields = typeof(WorldState).GetFields(BindingFlags.Public | BindingFlags.Instance); readonly Dictionary<string, ulong> sent = [];
    public static readonly Dictionary<string, FieldInfo> ByName = Fields.ToDictionary(f => f.Name);
    public void Reset() => sent.Clear();
    public byte[] Changes(WorldState view)
    {
        using var ms = new MemoryStream(); using (var gz = new GZipStream(ms, CompressionLevel.Fastest, true)) using (var o = new BinaryWriter(gz))
        {
            foreach (var f in Fields) { var b = JsonSerializer.SerializeToUtf8Bytes(f.GetValue(view), f.FieldType, Json.State); ulong h = Hash(b); if (sent.TryGetValue(f.Name, out ulong old) && old == h) continue; sent[f.Name] = h; o.Write(f.Name); o.Write(b.Length); o.Write(b); }
            o.Write("");
        }
        return ms.ToArray();
    }
    /// <summary>Applies received parts to a copy of the references, so that a damaged message never leaves a half-changed state.</summary>
    public static WorldState Apply(WorldState? now, byte[] data)
    {
        var s = new WorldState(); if (now != null) foreach (var f in Fields) f.SetValue(s, f.GetValue(now)); using var gz = new GZipStream(new MemoryStream(data), CompressionMode.Decompress); using var i = new BinaryReader(gz); long total = 0;
        while (true) { string n = i.ReadString(); if (n == "") return s; int len = i.ReadInt32(); if (len < 0 || (total += len) > 400_000_000 || !ByName.TryGetValue(n, out var f)) throw new InvalidDataException("net.bad_data"); f.SetValue(s, JsonSerializer.Deserialize(i.ReadBytes(len), f.FieldType, Json.State)); }
    }
    static ulong Hash(byte[] b) { ulong h = 14695981039346656037; int i = 0; for (; i + 8 <= b.Length; i += 8) { h ^= BitConverter.ToUInt64(b, i); h *= 1099511628211; h ^= h >> 29; } for (; i < b.Length; i++) { h ^= b[i]; h *= 1099511628211; } return h ^ (ulong)b.Length; }
}
