using System.Net.Sockets;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Session.Net;

public enum LinkState { Connecting, Joined, Lost, Refused, Closed }

/// <summary>A guest of a shared game: sends orders, receives the lobby and views of the world, and returns to its seat after a lost connection.</summary>
public sealed class NetClient : IDisposable
{
    readonly string host, version, content, code; readonly int port; Wire? wire; Task<Wire>? opening; DateTime retry, pinged; long seq; int attempts; Task<WorldState>? reading; readonly Queue<byte[]> views = []; bool closed;
    public LinkState Link = LinkState.Connecting; public string Name, Token, PlayerId = ""; public Msg? Refusal; public LobbyState? Lobby; public WorldState? State; public long ViewHour; public int Ping, MaxAttempts = 20; public long BytesIn => wire?.BytesIn ?? 0; public int Views;
    public event Action<long, CommandResult>? Result; public event Action<WorldState>? View; public event Action? Changed;
    public Seat? Me => Lobby?.Of(PlayerId);

    public NetClient(string host, int port, string name, string version, string content, string code = "", string token = "") { this.host = host; this.port = port; Name = name; this.version = version; this.content = content; this.code = code; Token = token; Open(); }
    void Open() { Link = attempts == 0 ? LinkState.Connecting : LinkState.Lost; opening = Task.Run(async () => { var t = new TcpClient(); try { using var c = new CancellationTokenSource(6000); await t.ConnectAsync(host, port, c.Token); return new Wire(t, 128 * 1024 * 1024); } catch { t.Dispose(); throw; } }); }

    public void Pump()
    {
        if (closed || Link is LinkState.Refused or LinkState.Closed) return; var now = DateTime.UtcNow; if (opening is { IsCompleted: true } o)
        {
            opening = null; if (o.IsCompletedSuccessfully) { wire = o.Result; views.Clear(); reading = null; State = null; wire.Send(new() { Type = "hello", Player = Name, Version = version, Content = content, Code = code, Token = Token }); }
            else { _ = o.Exception; Again(now, "net.unreachable"); }
        }
        if (opening == null && wire == null && now >= retry) Open(); if (wire == null) { Read(); return; }
        while (wire != null && wire.Received.TryDequeue(out var m)) Handle(m, now); if (wire != null && Link == LinkState.Joined && now - pinged > TimeSpan.FromSeconds(3)) { pinged = now; wire.Send(new() { Type = "ping" }); if (now - wire.LastHeard > TimeSpan.FromSeconds(20)) wire.Close("net.silent"); }
        Read(); if (wire is { Closed: true } && wire.Received.IsEmpty) { var why = wire.Problem; wire = null; if (Link != LinkState.Refused) Again(now, why); }
    }
    void Again(DateTime now, string why) { if (++attempts > MaxAttempts || Token == "" && attempts > 1) { Link = LinkState.Refused; Refusal = new(why); } else { Link = LinkState.Lost; retry = now + TimeSpan.FromSeconds(Math.Min(8, attempts)); } Changed?.Invoke(); }
    /// <summary>Views are decoded beside the game loop, always in the order in which they came.</summary>
    void Read()
    {
        if (reading is { IsCompleted: true } r) { reading = null; if (r.IsCompletedSuccessfully) { State = r.Result; Views++; ViewHour = State.Clock.Hour; View?.Invoke(State); } else { _ = r.Exception; views.Clear(); State = null; wire?.Send(new() { Type = "full" }); } }
        if (reading == null && views.Count > 0) { var b = views.Dequeue(); var s = State; reading = Task.Run(() => ViewSender.Apply(s, b)); }
    }
    void Handle(NetMessage m, DateTime now)
    {
        switch (m.Type)
        {
            case "welcome": PlayerId = m.Player; Token = m.Token; seq = Math.Max(seq, m.Seq); Lobby = m.Lobby; Link = LinkState.Joined; attempts = 0; Changed?.Invoke(); break;
            case "lobby": Lobby = m.Lobby; Changed?.Invoke(); break;
            case "refuse": Refusal = m.Reason; Link = LinkState.Refused; Changed?.Invoke(); wire?.Close("net.closed"); wire = null; break;
            case "result": Result?.Invoke(m.Seq, new() { Ok = m.Ok, Reason = m.Reason ?? new("ok"), Sequence = m.Seq }); break;
            case "view": if (m.Ok) { views.Clear(); reading = null; State = null; } views.Enqueue(m.Body); break;
            case "pong": Ping = (int)(now - pinged).TotalMilliseconds; break;
        }
    }
    public long Order(Command c, long hour) { c.Sequence = ++seq; wire?.Send(new() { Type = "order", Seq = c.Sequence, Hour = hour, Command = c }); return c.Sequence; }
    /// <summary>Sends a message exactly as given; tests use it for repeated and late orders.</summary>
    public void Raw(NetMessage m) => wire?.Send(m);
    public void Take(string country, string[] areas, bool observer) => wire?.Send(new() { Type = "seat", Seat = new() { Country = country, Areas = areas, Observer = observer } });
    public void Ready(bool on) => wire?.Send(new() { Type = "ready", Ok = on });
    public void Say(string text) => wire?.Send(new() { Type = "chat", Text = text });
    public void Pause(bool on) => wire?.Send(new() { Type = "pause", Ok = on });
    public void Speed(int v) => wire?.Send(new() { Type = "speed", Value = v });
    /// <summary>Breaks the connection without a goodbye, as a torn cable would.</summary>
    public void Cut() => wire?.Close("net.lost");
    public void Dispose() { if (closed) return; closed = true; Link = LinkState.Closed; if (wire != null) { wire.Send(new() { Type = "bye" }); wire.Finish(); } }
}
