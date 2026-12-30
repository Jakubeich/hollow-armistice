using System;
using System.Linq;
using HollowArmistice.Client.World;
using HollowArmistice.Session;
using HollowArmistice.Session.Net;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client;

/// <summary>What the campaign screen needs from a shared game. The App pumps it every frame, whichever screen is open.</summary>
public interface INetGame
{
    bool IsHost { get; } string PlayerId { get; } LobbyState? Lobby { get; } string Status { get; }
    void Pump(); void Close(); CommandResult Send(Command c, WorldSim w); void Pause(bool on); void Speed(int v); void Say(string text); void AfterHour(WorldSim w);
    Seat? Me => Lobby?.Of(PlayerId);
}

public sealed class HostGame(NetHost h) : INetGame
{
    public readonly NetHost Host = h; public bool IsHost => true; public string PlayerId => "host"; public LobbyState? Lobby => Host.Lobby; public string Status => "";
    public void Pump() => Host.Pump(); public void Close() => Host.Dispose(); public CommandResult Send(Command c, WorldSim w) => Host.Order("host", c); public void Say(string t) => Host.Say(Host.HostSeat.Name, t); public void AfterHour(WorldSim w) { }
    public void Pause(bool on) => Tell(Host.Pause("host", on)); public void Speed(int v) => Tell(Host.SetSpeed("host", v)); static void Tell(string e) { if (e != "") App.I.Toast(App.T(e), true); }
}

public sealed class GuestGame : INetGame
{
    public readonly NetClient Client; public bool IsHost => false; public string PlayerId => Client.PlayerId; public LobbyState? Lobby => Client.Lobby; public string Status => Client.Link switch { LinkState.Joined => App.T("net.ping", Client.Ping), LinkState.Lost => App.T("net.reconnecting"), LinkState.Refused => Tx.T(Client.Refusal ?? new("net.lost")), _ => App.T("net.connecting") };
    public GuestGame(NetClient c) { Client = c; c.Result += (_, r) => { if (!r.Ok) { App.I.Toast(Tx.W == null ? App.T(r.Reason) : Tx.T(r.Reason), true); if (App.I.Screen is WorldScreen s) s.MarkDirty(); } }; }
    public void Pump() => Client.Pump(); public void Close() => Client.Dispose(); public void Pause(bool on) => Client.Pause(on); public void Speed(int v) => Client.Speed(v); public void Say(string t) => Client.Say(t); public void AfterHour(WorldSim w) { }
    /// <summary>The order is tried on the local view for an immediate answer; the host decides and its next view replaces whatever we guessed.</summary>
    public CommandResult Send(Command c, WorldSim w)
    {
        if (Client.Link != LinkState.Joined) return CommandResult.Fail("net.reconnecting"); if (Client.Me is { } me && CommandSystem.Area.TryGetValue(c.Type, out var a) && !me.May(a)) return CommandResult.Fail(me.Observer ? "err.observer" : "net.not_your_area", "@net.area." + a);
        var copy = new Command { Type = c.Type, Country = c.Country, Player = c.Player, ExecuteAtHour = c.ExecuteAtHour, Payload = new(c.Payload) }; CommandResult r; try { c.Sequence = 0; r = w.Submit(c); } catch (Exception) { r = CommandResult.Success(); }
        if (r.Ok) Client.Order(copy, w.Hour); return r;
    }
}
