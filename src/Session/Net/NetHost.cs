using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Session.Net;

/// <summary>
/// The authoritative side of a shared game. It alone runs the simulation; others send orders and get a view limited to what their state knows.
/// All methods are called from the game loop, connections only fill their queues.
/// </summary>
public sealed class NetHost : IDisposable
{
    sealed class Guest { public Wire Wire = null!; public string Seat = "", Tag = ""; public ViewSender Sender = new(); public bool Fresh = true; public DateTime Since = DateTime.UtcNow, NextView; public int Orders; public DateTime OrdersFrom; }
    public readonly LobbyState Lobby = new(); public WorldSim? World; public readonly string Version, Content; public string Code = ""; public string Problem = "";
    /// <summary>Shortest time between two views; the host never sends another one while the last still waits in the line.</summary>
    public TimeSpan ViewEvery = TimeSpan.FromMilliseconds(700);
    readonly TcpListener listener; readonly UdpClient? finder; readonly List<Guest> guests = []; readonly Dictionary<string, string> tokens = []; readonly HashSet<string> away = []; bool closed, dirty; int nextId = 1; public int Port { get; }
    public event Action<Command, Seat, CommandResult>? Ordered; public event Action? Changed;

    public NetHost(string room, string name, string version, string content, int port = Wire.Port, IPAddress? bind = null, bool announce = true)
    {
        Version = version; Content = content; Lobby.Room = Clean(room, 40); Lobby.Seats.Add(new() { Id = "host", Name = Clean(name, 24), Host = true, Connected = true, Ready = true }); listener = new(bind ?? IPAddress.Any, port); listener.Start(); Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        if (announce) try { finder = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true }; finder.Client.Bind(new IPEndPoint(bind ?? IPAddress.Any, Port)); } catch (SocketException) { finder = null; }
    }
    public static string Clean(string s, int max) { var t = new string([.. s.Where(c => !char.IsControl(c))]).Trim(); return t.Length > max ? t[..max] : t; }
    public Seat HostSeat => Lobby.Of("host")!;
    public IEnumerable<string> Links() { foreach (var g in guests) yield return $"{Lobby.Of(g.Seat)?.Name} {g.Wire.BytesOut / 1024} kB"; }

    // ----------------------------------------------------------------- lobby
    public string Take(string seat, string country, string[] areas, bool observer)
    {
        if (Lobby.Of(seat) is not { } s) return "net.no_seat"; if (Lobby.Running && !(s.Country == "" && !s.Observer)) return "net.running"; areas = [.. areas.Where(CommandSystem.Areas.Contains).Distinct().Order(StringComparer.Ordinal)];
        if (observer) { if (!Lobby.Observers) return "net.no_observers"; s.Observer = true; s.Country = country; s.Areas = []; }
        else { foreach (var o in Lobby.Seats) if (o != s && !o.Observer && o.Country == country && country != "" && (o.Areas.Length == 0 || areas.Length == 0 || o.Areas.Intersect(areas).Any())) return "net.taken"; s.Observer = false; s.Country = country; s.Areas = areas; }
        if (!s.Host) s.Ready = false; if (Lobby.Running) Seat_(s); Touch(); return "";
    }
    public void Touch() { dirty = true; Changed?.Invoke(); }
    public void Say(string name, string text) { text = Clean(text, 300); if (text == "") return; Lobby.Chat.Add(new() { Name = name, Text = text }); Trim(); Touch(); }
    void Notice(string key, params object[] a) { Lobby.Chat.Add(new() { Notice = new(key, a) }); Trim(); Touch(); }
    void Trim() { if (Lobby.Chat.Count > 80) Lobby.Chat.RemoveRange(0, 20); }
    public string CanStart()
    {
        if (HostSeat.Country == "") return "net.host_country"; foreach (var s in Lobby.Seats) if (s.Connected && !s.Host && (!s.Ready || s.Country == "")) return "net.not_ready"; return "";
    }
    /// <summary>Begins or continues a campaign. Every state with a seat is led by people; the rest stays with the AI.</summary>
    public string Start(WorldSim w) { var e = CanStart(); if (e != "") return e; World = w; foreach (var s in Lobby.Seats) if (w.Tag(s.Country) is not { } st || !st.Alive && w.Hour == 0) return "net.no_such_state"; Lobby.Running = true; Lobby.Paused = true; Lobby.PausedBy = "host"; foreach (var s in Lobby.Seats) Seat_(s); foreach (var g in guests) { g.Fresh = true; g.NextView = default; } Notice("net.started"); return ""; }
    void Seat_(Seat s) { if (World?.Tag(s.Country) is { } c && !s.Observer) World.SetHuman(c, Lobby.Seats.Any(x => !x.Observer && x.Country == s.Country && x.Connected) || !away.Contains(s.Id)); }
    public void Kick(string seat) { if (guests.Find(g => g.Seat == seat) is { } g) { g.Wire.Send(new() { Type = "refuse", Reason = new("net.kicked") }); g.Wire.Finish(); guests.Remove(g); } if (seat != "host") { var s = Lobby.Of(seat); Lobby.Seats.Remove(s!); tokens.Remove(seat); if (s != null) { away.Add(seat); if (World?.Tag(s.Country) is { } c && !Lobby.Seats.Any(x => !x.Observer && x.Country == s.Country)) World.SetHuman(c, false); } Touch(); } }

    // ----------------------------------------------------------------- time
    public string SetSpeed(string seat, int speed) { if (Lobby.Of(seat) is not { } s || s.Observer) return "net.not_allowed"; if (!s.Host && !Lobby.AnyoneSpeed) return "net.not_allowed"; if (speed is < 1 or > 5) return "cmd.value"; Lobby.Speed = speed; Touch(); return ""; }
    /// <summary>Anyone may stop time. Only the one who stopped it, or the host, may start it again.</summary>
    public string Pause(string seat, bool on)
    {
        if (Lobby.Of(seat) is not { } s || s.Observer) return "net.not_allowed"; if (on) { if (!Lobby.Paused) { Lobby.Paused = true; Lobby.PausedBy = seat; Notice("net.paused", s.Name); } return ""; }
        if (!Lobby.Paused) return ""; if (!s.Host && Lobby.PausedBy != seat) return "net.paused_other"; Lobby.Paused = false; Lobby.PausedBy = ""; Notice("net.resumed", s.Name); return "";
    }
    /// <summary>A state whose players all left can be led by the AI until one of them returns.</summary>
    public void LetAi(string seat) { if (Lobby.Of(seat) is not { Connected: false } s) return; away.Add(seat); if (!Lobby.Seats.Any(x => x.Country == s.Country && x.Connected && !x.Observer) && World?.Tag(s.Country) is { } c) World.SetHuman(c, false); Notice("net.ai_leads", "$" + s.Country); }
    public bool AiLeads(string seat) => away.Contains(seat);

    // ----------------------------------------------------------------- orders
    /// <summary>Orders run in the order in which they reached the host, each checked against the state the earlier ones left behind.</summary>
    public CommandResult Order(string seat, Command c, long issued = -1)
    {
        if (World == null) return CommandResult.Fail("net.not_running"); if (Lobby.Of(seat) is not { } s) return CommandResult.Fail("net.no_seat"); if (s.Observer) return CommandResult.Fail("err.observer"); if (!CommandSystem.Area.TryGetValue(c.Type, out var area)) return CommandResult.Fail("cmd.unknown");
        if (!s.May(area)) return CommandResult.Fail("net.not_your_area", "@net.area." + area); if (issued >= 0 && World.Hour - issued > 72) return CommandResult.Fail("net.too_late", World.Hour - issued); c.Player = seat; c.Country = s.Country; c.Schema = 1; if (c.ExecuteAtHour > World.Hour + 24 * 365) return CommandResult.Fail("cmd.value");
        var r = World.Submit(c); r.Sequence = c.Sequence; Ordered?.Invoke(c, s, r); if (r.Ok) foreach (var g in guests) if (g.Tag == s.Country) g.NextView = default; return r;
    }

    // ----------------------------------------------------------------- loop
    public void Pump()
    {
        if (closed) return; try { while (listener.Pending()) { var t = listener.AcceptTcpClient(); if (guests.Count >= 12) { t.Close(); continue; } guests.Add(new() { Wire = new Wire(t, 4096) }); } } catch (SocketException e) { Problem = e.Message; }
        Answer(); var now = DateTime.UtcNow; foreach (var g in guests.ToList())
        {
            while (g.Wire.Received.TryDequeue(out var m)) { try { Handle(g, m, now); } catch (Exception e) when (e is JsonException or FormatException or OverflowException) { g.Wire.Close("net.bad_data"); } }
            if (g.Seat == "" && now - g.Since > TimeSpan.FromSeconds(10)) g.Wire.Close("net.silent"); if (g.Seat != "" && now - g.Wire.LastHeard > TimeSpan.FromSeconds(20)) g.Wire.Close("net.silent"); if (g.Wire.Closed) Lost(g);
        }
        if (dirty) { dirty = false; if (World != null) Lobby.Hour = World.Hour; foreach (var g in guests) if (g.Seat != "") g.Wire.Send(new() { Type = "lobby", Lobby = Lobby }); }
        if (World != null && Lobby.Running) foreach (var g in guests) if (g.Seat != "" && now >= g.NextView && g.Wire.Queued < 2_000_000 && Lobby.Of(g.Seat) is { Country.Length: > 0 } s) { if (g.Fresh) { g.Sender.Reset(); } g.Tag = s.Country; int me = World.Tag(s.Country)!.Id; g.Wire.Send(new() { Type = "view", Hour = World.Hour, Ok = g.Fresh, Body = g.Sender.Changes(s.Observer ? PlayerView.Whole(World) : PlayerView.For(World, me)) }); g.Fresh = false; g.NextView = now + ViewEvery; }
    }
    void Lost(Guest g)
    {
        guests.Remove(g); if (Lobby.Of(g.Seat) is not { } s) return; s.Connected = false; if (!Lobby.Running) { Lobby.Seats.Remove(s); tokens.Remove(s.Id); } else if (!s.Observer) { Lobby.Paused = true; Lobby.PausedBy = "host"; } Notice("net.left", s.Name);
    }
    void Handle(Guest g, NetMessage m, DateTime now)
    {
        if (g.Seat == "") { if (m.Type != "hello") { g.Wire.Close("net.bad_data"); return; } Hello(g, m); return; }
        var s = Lobby.Of(g.Seat)!; void Reply(string e) => g.Wire.Send(new() { Type = "result", Seq = m.Seq, Ok = e == "", Reason = new(e == "" ? "ok" : e) }); switch (m.Type)
        {
            case "ping": g.Wire.Send(new() { Type = "pong", Seq = m.Seq }); break;
            case "seat": Reply(m.Seat == null ? "cmd.value" : Take(s.Id, Clean(m.Seat.Country, 8), m.Seat.Areas.Length > 8 ? [] : m.Seat.Areas, m.Seat.Observer)); break;
            case "ready": s.Ready = m.Ok && s.Country != ""; Touch(); break;
            case "chat": Say(s.Name, m.Text); break;
            case "pause": Reply(Pause(s.Id, m.Ok)); break;
            case "speed": Reply(SetSpeed(s.Id, m.Value)); break;
            case "full": g.Fresh = true; g.NextView = default; break;
            case "order":
                if (m.Command == null) { Reply("cmd.value"); break; } if (now - g.OrdersFrom > TimeSpan.FromSeconds(1)) { g.OrdersFrom = now; g.Orders = 0; } if (++g.Orders > 60) { Reply("net.too_many"); break; }
                m.Command.Sequence = m.Seq; var r = Order(s.Id, m.Command, m.Hour); g.Wire.Send(new() { Type = "result", Seq = m.Seq, Ok = r.Ok, Reason = r.Reason, Hour = World?.Hour ?? 0 }); break;
            case "bye": g.Wire.Close("net.closed"); break;
            default: g.Wire.Close("net.bad_data"); break;
        }
    }
    void Hello(Guest g, NetMessage m)
    {
        void No(string k, params object[] a) { g.Wire.Send(new() { Type = "refuse", Reason = new(k, a) }); g.Wire.Finish(); guests.Remove(g); } if (Code != "" && !Same(m.Code, Code)) { No("net.bad_code"); return; } if (m.Version != Version) { No("net.other_version", Version); return; } if (m.Content != Content) { No("net.other_content"); return; }
        string name = Clean(m.Player, 24); if (name == "") name = "?"; string? back = null; if (m.Token != "") foreach (var (id, t) in tokens) if (Same(m.Token, t)) back = id; Seat s;
        if (back != null && Lobby.Of(back) is { } old)
        {
            // the newest connection with the right token wins; an old one that hangs is dropped
            if (guests.Find(x => x != g && x.Seat == back) is { } stale) { stale.Wire.Close("net.closed"); guests.Remove(stale); } s = old; s.Connected = true; away.Remove(s.Id); Seat_(s); Notice("net.back", s.Name);
        }
        else
        {
            // a continued campaign offers the empty seats of the saved one to players of the same name
            var free = Lobby.Resumed || Lobby.Running ? Lobby.Seats.Find(x => !x.Host && !x.Connected && !tokens.ContainsKey(x.Id) && x.Name == name) : null; if (free == null && Lobby.Seats.Count(x => x.Connected || Lobby.Running) >= 8) { No("net.full"); return; }
            if (free != null) { s = free; s.Connected = true; Seat_(s); } else { while (Lobby.Of("p" + nextId) != null) nextId++; string n = name; for (int i = 2; Lobby.Seats.Any(x => x.Name == n); i++) n = $"{name} {i}"; s = new() { Id = "p" + nextId++, Name = n, Connected = true }; Lobby.Seats.Add(s); } tokens[s.Id] = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)); Notice("net.joined", s.Name);
        }
        g.Seat = s.Id; g.Tag = s.Country; g.Fresh = true; long last = World?.S.LastSequence.GetValueOrDefault(s.Id) ?? 0; g.Wire.Send(new() { Type = "welcome", Player = s.Id, Token = tokens[s.Id], Seq = last, Lobby = Lobby });
    }
    static bool Same(string a, string b) => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes(b)));
    void Answer()
    {
        if (finder == null) return; try { while (finder.Available > 0) { IPEndPoint from = new(IPAddress.Any, 0); var b = finder.Receive(ref from); if (Encoding.ASCII.GetString(b) != Finder.Question) continue; var a = JsonSerializer.SerializeToUtf8Bytes(new RoomInfo { Room = Lobby.Room, Port = Port, Players = Lobby.Seats.Count(s => s.Connected), Scenario = Lobby.Scenario, Running = Lobby.Running, Locked = Code != "", Version = Version }, Json.State); finder.Send(a, from); } } catch (SocketException) { }
    }
    /// <summary>Seats for the header of a save, without tokens: whoever continues the campaign takes a seat again by name.</summary>
    public string SaveSeats() => JsonSerializer.Serialize(Lobby.Seats, Json.State);
    public void Restore(string seats, WorldState s)
    {
        foreach (var x in JsonSerializer.Deserialize<List<Seat>>(seats, Json.State)!) { if (x.Host) { HostSeat.Country = x.Country; HostSeat.Areas = x.Areas; continue; } x.Connected = x.Ready = false; Lobby.Seats.Add(x); } Lobby.Resumed = true; Lobby.Scenario = s.Settings.Scenario; Lobby.Difficulty = s.Settings.Difficulty; Lobby.AiMode = s.Settings.AiMode; Lobby.Fog = s.Settings.Fog; Lobby.Hour = s.Clock.Hour; Touch();
    }
    public void Dispose() { if (closed) return; closed = true; foreach (var g in guests) { g.Wire.Send(new() { Type = "refuse", Reason = new("net.host_left") }); g.Wire.Finish(); } listener.Stop(); finder?.Dispose(); }
}

public sealed class RoomInfo { public string Room = "", Address = "", Scenario = "", Version = ""; public int Port, Players; public bool Running, Locked; }
/// <summary>Asks the local network which rooms are open.</summary>
public static class Finder
{
    public const string Question = "HOLLOW-ARMISTICE?";
    public static async Task<List<RoomInfo>> Search(int port = Wire.Port, int ms = 1200, string to = "255.255.255.255")
    {
        var res = new List<RoomInfo>(); try
        {
            using var u = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true }; await u.SendAsync(Encoding.ASCII.GetBytes(Question), new IPEndPoint(IPAddress.Parse(to), port)); using var c = new CancellationTokenSource(ms);
            while (true) { var r = await u.ReceiveAsync(c.Token); if (r.Buffer.Length > 2000) continue; try { var i = JsonSerializer.Deserialize<RoomInfo>(r.Buffer, Json.State); if (i != null) { i.Address = r.RemoteEndPoint.Address.ToString(); i.Room = NetHost.Clean(i.Room, 40); if (res.All(x => x.Address != i.Address || x.Port != i.Port)) res.Add(i); } } catch (JsonException) { } }
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException) { }
        return res;
    }
}
