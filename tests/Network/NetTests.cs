using System.Net;
using System.Text;
using HollowArmistice.Session;
using HollowArmistice.Session.Net;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

public class NetTests
{
    static NetHost Host(string code = "") => new("Zkouška", "Hostitel", "1", "data", 0, IPAddress.Loopback, false) { ViewEvery = TimeSpan.Zero, Code = code };
    static NetClient Join(NetHost h, string name, string code = "", string token = "", string version = "1", string content = "data") => new("127.0.0.1", h.Port, name, version, content, code, token);
    static void Until(Func<bool> ok, NetHost h, params NetClient[] c) { var t = DateTime.UtcNow; while (!ok()) { h.Pump(); foreach (var x in c) x.Pump(); Thread.Sleep(2); Assert.True(DateTime.UtcNow - t < TimeSpan.FromSeconds(20), "timeout"); } }
    static WorldSim World() => WorldFactory.Create(W.Content, "1937", new GameSettings { Scenario = "1937", Seed = 77 });
    static (NetHost h, NetClient a, NetClient b, WorldSim w) Game()
    {
        var h = Host(); var a = Join(h, "Anna"); var b = Join(h, "Bob"); Until(() => a.Link == LinkState.Joined && b.Link == LinkState.Joined, h, a, b); Assert.Equal("", h.Take("host", "FRA", [], false)); a.Take("CZE", [], false); b.Take("GER", [], false); Until(() => a.Me?.Country == "CZE" && b.Me?.Country == "GER", h, a, b); a.Ready(true); b.Ready(true); Until(() => h.CanStart() == "", h, a, b);
        var w = World(); for (int i = 0; i < 30; i++) w.Step(); Assert.Equal("", h.Start(w)); Until(() => a.State != null && b.State != null, h, a, b); return (h, a, b, w);
    }
    static CommandResult Send(NetHost h, NetClient c, Command k, long hour) { CommandResult? r = null; void On(long _, CommandResult x) => r = x; c.Result += On; c.Order(k, hour); Until(() => r != null, h, c); c.Result -= On; return r!; }

    [Fact(DisplayName = "T10: players join, choose states and the host alone decides")]
    public void JoinAndOrder()
    {
        var (h, a, b, w) = Game(); using var _ = h; Assert.True(w.Tag("CZE")!.HumanControlled); Assert.True(w.Tag("GER")!.HumanControlled); Assert.False(w.Tag("POL")!.HumanControlled); int ger = w.Tag("GER")!.TaxRate;
        Assert.True(Send(h, a, new Command("budget", ("item", "tax"), ("value", "610")), w.Hour).Ok); Assert.Equal(610, w.Tag("CZE")!.TaxRate); Until(() => a.State!.Countries[w.Tag("CZE")!.Id].TaxRate == 610, h, a, b);
        // an order in the name of another state still acts only on the sender's own state
        var forged = new Command("budget", ("item", "tax"), ("value", "990")) { Country = "GER", Player = "host" }; Send(h, a, forged, w.Hour); Assert.Equal(ger, w.Tag("GER")!.TaxRate); Assert.Equal(990, w.Tag("CZE")!.TaxRate); a.Dispose(); b.Dispose();
    }
    [Fact(DisplayName = "T10: a repeated and a late order are refused, conflicting orders run one after another")]
    public void Repeated()
    {
        var (h, a, b, w) = Game(); using var _ = h; var ok = Send(h, a, new Command("reserve_days", ("value", "33")), w.Hour); Assert.True(ok.Ok); w.Tag("CZE")!.ReserveDays = 20; CommandResult? r = null; a.Result += (_, x) => r = x;
        a.Raw(new() { Type = "order", Seq = ok.Sequence, Hour = w.Hour, Command = new Command("reserve_days", ("value", "33")) }); Until(() => r != null, h, a, b); Assert.False(r!.Ok); Assert.Equal("cmd.old", r.Reason.Key); Assert.Equal(20, w.Tag("CZE")!.ReserveDays);
        for (int i = 0; i < 80; i++) w.Step(); var late = Send(h, a, new Command("reserve_days", ("value", "40")), w.Hour - 80); Assert.False(late.Ok); Assert.Equal("net.too_late", late.Reason.Key); a.Dispose(); b.Dispose();
    }
    [Fact(DisplayName = "T10: network pause and speed")]
    public void Time()
    {
        var (h, a, b, w) = Game(); using var _ = h; Assert.Equal("", h.Pause("host", false)); Assert.False(h.Lobby.Paused); a.Pause(true); Until(() => h.Lobby.PausedBy == a.PlayerId && b.Lobby!.PausedBy == a.PlayerId, h, a, b); Assert.Equal(a.PlayerId, h.Lobby.PausedBy); string? why = null; b.Result += (_, r) => why = r.Reason.Key; b.Pause(false); Until(() => why != null, h, a, b); Assert.Equal("net.paused_other", why); Assert.True(h.Lobby.Paused); a.Pause(false); Until(() => !b.Lobby!.Paused, h, a, b);
        b.Speed(4); Until(() => a.Lobby!.Speed == 4, h, a, b); h.Lobby.AnyoneSpeed = false; why = null; b.Speed(1); Until(() => why != null, h, a, b); Assert.Equal("net.not_allowed", why); Assert.Equal(4, h.Lobby.Speed); a.Dispose(); b.Dispose();
    }
    [Fact(DisplayName = "T10: a lost player stops time and returns to the same seat")]
    public void Return()
    {
        var (h, a, b, w) = Game(); using var _ = h; h.Pause("host", false); string id = a.PlayerId, token = a.Token; Send(h, a, new Command("reserve_days", ("value", "31")), w.Hour); a.Cut(); Until(() => h.Lobby.Of(id) is { Connected: false }, h, b); a.Pump(); Assert.Equal(LinkState.Lost, a.Link); Assert.True(h.Lobby.Paused); h.LetAi(id); Assert.False(w.Tag("CZE")!.HumanControlled); w.Step();
        Until(() => a.Link == LinkState.Joined && a.State != null, h, a, b); Assert.Equal(id, a.PlayerId); Assert.True(w.Tag("CZE")!.HumanControlled); Assert.True(Send(h, a, new Command("reserve_days", ("value", "32")), w.Hour).Ok);
        // a restarted program that kept its token also returns, a stranger without it does not get the seat
        a.Dispose(); Until(() => h.Lobby.Of(id) is { Connected: false }, h, b); var x = Join(h, "Cizí"); Until(() => x.Link == LinkState.Joined, h, x, b); Assert.NotEqual(id, x.PlayerId); var a2 = Join(h, "Anna", token: token); Until(() => a2.Link == LinkState.Joined, h, a2, b, x); Assert.Equal(id, a2.PlayerId); Assert.True(Send(h, a2, new Command("reserve_days", ("value", "35")), w.Hour).Ok); a2.Dispose(); b.Dispose(); x.Dispose();
    }
    [Fact(DisplayName = "T10: wrong code, version or data are refused before the game")]
    public void Refused()
    {
        using var h = Host("tajné"); foreach (var (c, key) in new[] { (Join(h, "A", "jiné"), "net.bad_code"), (Join(h, "B", "tajné", version: "2"), "net.other_version"), (Join(h, "C", "tajné", content: "x"), "net.other_content") }) { Until(() => c.Link == LinkState.Refused, h, c); Assert.Equal(key, c.Refusal!.Key); c.Dispose(); } var ok = Join(h, "D", "tajné"); Until(() => ok.Link == LinkState.Joined, h, ok); ok.Dispose();
    }
    [Fact(DisplayName = "T10: two players share one government by areas, a third cannot take the same area")]
    public void Shared()
    {
        using var h = Host(); var a = Join(h, "Anna"); var b = Join(h, "Bob"); Until(() => a.Link == LinkState.Joined && b.Link == LinkState.Joined, h, a, b); h.Take("host", "FRA", ["politics", "diplomacy"], false); a.Take("FRA", ["economy"], false); Until(() => a.Me?.Country == "FRA", h, a, b); string? no = null; b.Result += (_, r) => no = r.Reason.Key; b.Take("FRA", ["economy", "army"], false); Until(() => no != null, h, a, b); Assert.Equal("net.taken", no); b.Take("FRA", ["army", "air", "navy"], false); Until(() => b.Me?.Country == "FRA", h, a, b); a.Ready(true); b.Ready(true); Until(() => h.CanStart() == "", h, a, b);
        var w = World(); h.Start(w); Until(() => a.State != null && b.State != null, h, a, b); Assert.True(Send(h, a, new Command("budget", ("item", "tax"), ("value", "520")), w.Hour).Ok); var wrong = Send(h, b, new Command("budget", ("item", "tax"), ("value", "100")), w.Hour); Assert.Equal("net.not_your_area", wrong.Reason.Key); Assert.Equal(520, w.Tag("FRA")!.TaxRate); Assert.Equal("net.not_your_area", h.Order("host", new Command("budget", ("item", "tax"), ("value", "90"))).Reason.Key); a.Dispose(); b.Dispose();
    }
    [Fact(DisplayName = "T10/T08: a player receives only what the state may know")]
    public void Hidden()
    {
        var (h, a, b, w) = Game(); using var _ = h; int me = w.Tag("CZE")!.Id, foe = w.Tag("GER")!.Id; var s = a.State!; Assert.All(s.Divisions, d => Assert.True(d.Country == me || w.Allied(me, d.Country))); Assert.Contains(s.Divisions, d => d.Country == me); Assert.DoesNotContain(s.Wings, x => x.Country == foe); Assert.DoesNotContain(s.Lines, x => x.Country != me); Assert.DoesNotContain(s.Promises, x => x.Country != me); Assert.DoesNotContain(s.Operations, x => x.Country != me); Assert.DoesNotContain(s.Offers, o => o.From != me && o.To != me); Assert.Empty(s.History);
        var g = s.Countries[foe]; Assert.Equal(0, g.Treasury); Assert.All(g.Tech, t => Assert.Equal(0, t)); Assert.Empty(g.Templates); Assert.Empty(g.Contacts); Assert.Empty(g.Research); Assert.Equal("develop", g.Plan.Goal); Assert.Empty(g.Flags); Assert.Equal(0ul, s.Settings.Seed); Assert.NotEqual(Json.Hash(w.S.Rng), Json.Hash(s.Rng)); Assert.Equal(0, w.RegionsOf[foe].Sum(r => s.Stock[r * WorldRules.G + (int)Good.Steel])); Assert.Equal(w.S.Countries[me].Treasury, s.Countries[me].Treasury);
        // the raw text of what is sent names no German division
        var text = Encoding.UTF8.GetString(Json.Bytes(PlayerView.For(w, me))); foreach (var d in w.S.Divisions.Where(d => d.Country == foe).Take(200)) Assert.DoesNotContain($"\"Id\":{d.Id},\"Country\":{foe},", text); a.Dispose(); b.Dispose();
    }
    [Fact(DisplayName = "T10: the view stays equal to a fresh one after many partial updates")]
    public void Partial()
    {
        var (h, a, b, w) = Game(); using var _ = h; int me = w.Tag("CZE")!.Id; for (int i = 0; i < 10; i++) { for (int k = 0; k < 7; k++) w.Step(); long hour = w.Hour; Until(() => a.State!.Clock.Hour == hour, h, a, b); } var full = PlayerView.For(w, me); foreach (var f in ViewSender.ByName.Values) Assert.True(Json.Hash(f.GetValue(full)) == Json.Hash(f.GetValue(a.State!)), f.Name); var local = new WorldSim(W.Content, a.State!); Assert.Equal(w.RegionsOf[me].Count, local.RegionsOf[me].Count); a.Dispose(); b.Dispose();
    }
    [Fact(DisplayName = "T10: the host saves the campaign and players take their seats again")]
    public void SaveAndRestore()
    {
        var dir = Path.Combine(Path.GetTempPath(), "kh-net-" + Guid.NewGuid().ToString("N")); try
        {
            var saves = new SaveSystem(dir); string hash; { var (h, a, b, w) = Game(); for (int i = 0; i < 20; i++) w.Step(); Send(h, a, new Command("reserve_days", ("value", "44")), w.Hour); saves.Save("net", new SaveHeader { Kind = "world", Seats = h.SaveSeats() }, w.S); hash = Json.Hash(w.S); a.Dispose(); b.Dispose(); h.Dispose(); }
            var (head, st) = saves.Load<WorldState>("net"); var w2 = new WorldSim(W.Content, st); Assert.Equal(hash, Json.Hash(w2.S)); using var h2 = Host(); h2.Restore(head.Seats, st); Assert.Equal("FRA", h2.HostSeat.Country); var a2 = Join(h2, "Anna"); Until(() => a2.Link == LinkState.Joined, h2, a2); Assert.Equal("CZE", a2.Me!.Country); a2.Ready(true); Until(() => h2.CanStart() == "", h2, a2); Assert.Equal("", h2.Start(w2)); Until(() => a2.State != null, h2, a2); Assert.Equal(44, a2.State!.Countries[w2.Tag("CZE")!.Id].ReserveDays);
            // the state of the player who did not come back may be given to the AI
            var bob = h2.Lobby.Seats.Find(s => s.Name == "Bob")!; h2.LetAi(bob.Id); Assert.False(w2.Tag("GER")!.HumanControlled); a2.Dispose();
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact(DisplayName = "T10: damaged data close only the connection that sent them")]
    public void Garbage()
    {
        var (h, a, b, w) = Game(); using var _ = h; using var t = new System.Net.Sockets.TcpClient(); t.Connect(IPAddress.Loopback, h.Port); t.GetStream().Write(Enumerable.Range(0, 500).Select(i => (byte)(i * 7)).ToArray()); for (int i = 0; i < 50; i++) { h.Pump(); a.Pump(); b.Pump(); Thread.Sleep(2); } b.Raw(new() { Type = "nonsense" }); Until(() => !h.Lobby.Of(b.PlayerId)!.Connected, h, a); Assert.True(Send(h, a, new Command("reserve_days", ("value", "28")), w.Hour).Ok); a.Dispose(); b.Dispose();
    }
}
