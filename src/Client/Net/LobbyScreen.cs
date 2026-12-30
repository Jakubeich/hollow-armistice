using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Client.World;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Session.Net;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;
using Json = HollowArmistice.Simulation.Core.Json;

namespace HollowArmistice.Client;

/// <summary>Founding, finding and filling a shared game. Works on a local network or over a direct address; no account is needed.</summary>
public partial class LobbyScreen : Control
{
    sealed class LastGame { public string Host { get; set; } = ""; public int Port { get; set; } public string Token { get; set; } = ""; public string Name { get; set; } = ""; }
    static string[] Areas => CommandSystem.Areas;
    VBoxContainer _left = null!, _right = null!; string _shown = ""; List<RoomInfo> _rooms = []; bool _searching, _starting; string? _error; WorldSim? _made; string _resume = ""; string _code = ""; static string LastFile => Path.Combine(Settings.Dir, "last-network-game.json");
    static INetGame? Net => App.I.Net; static LobbyState? L => Net?.Lobby;
    public static void Open() { App.I.Show(new LobbyScreen()); }

    public override void _Ready()
    {
        var bg = new MenuPicture(); bg.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(bg); var box = Ui.H(); box.AddThemeConstantOverride("separation", 14); var a = Ui.Card(_left = Ui.V(), Ui.Win, 14).Expand(true); a.SizeFlagsStretchRatio = 1.5f; var b = Ui.Card(_right = Ui.V(), Ui.Win, 14).Expand(true); box.AddChild(a); box.AddChild(b);
        AddChild(box); box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); box.OffsetLeft = box.OffsetTop = 40; box.OffsetRight = box.OffsetBottom = -40; if (Net == null) Entrance(); else Refresh();
    }
    void Head(string title, Action back) => _left.AddChild(Ui.H(Ui.IconButton("left", App.T("ui.back"), back, 18), Ui.H1(title)));

    // ------------------------------------------------------------- entrance
    void Entrance()
    {
        _shown = "entrance"; Ui.Clear(_left); Ui.Clear(_right); Head(App.T("menu.multiplayer"), () => App.I.Show(new MainMenu())); _left.AddChild(Ui.L(App.T("net.intro"), 13, Ui.Soft, true)); var name = new LineEdit { Text = App.I.Settings.PlayerName, MaxLength = 24 }.Expand(); name.TextChanged += t => { App.I.Settings.PlayerName = t.Trim() == "" ? App.T("net.player") : t.Trim(); App.I.Settings.Save(); }; _left.AddChild(Ui.H(Ui.L(App.T("net.your_name"), 14).Min(150), name));
        _left.AddChild(Ui.Line()); _left.AddChild(Ui.H2(App.T("net.found"))); var room = new LineEdit { Text = App.T("net.room_default", App.I.Settings.PlayerName), MaxLength = 40 }.Expand(); var code = new LineEdit { PlaceholderText = App.T("net.code_hint"), MaxLength = 40 }.Expand(); var port = new SpinBox { MinValue = 1024, MaxValue = 65535, Value = Wire.Port }; _left.AddChild(Ui.H(Ui.L(App.T("net.room"), 14).Min(150), room)); _left.AddChild(Ui.H(Ui.L(App.T("net.code"), 14).Min(150), code)); _left.AddChild(Ui.H(Ui.L(App.T("net.port"), 14).Min(150), port, Ui.L(App.T("net.port_note"), 12, Ui.Soft, true).Expand()));
        _left.AddChild(Ui.H(Ui.B(App.T("net.found"), () => HostRoom(room.Text, code.Text, (int)port.Value, ""), "", "plus", true), Ui.B(App.T("net.continue_saved"), () => Saved(room.Text, code.Text, (int)port.Value), "", "depot"))); _left.AddChild(Ui.Line());
        _left.AddChild(Ui.H2(App.T("net.direct"))); var addr = new LineEdit { PlaceholderText = "192.168.1.20", MaxLength = 120 }.Expand(); var jport = new SpinBox { MinValue = 1024, MaxValue = 65535, Value = Wire.Port }; var jcode = new LineEdit { PlaceholderText = App.T("net.code"), MaxLength = 40 }.Expand(); _left.AddChild(Ui.H(Ui.L(App.T("net.address"), 14).Min(150), addr, jport)); _left.AddChild(Ui.H(Ui.L(App.T("net.code"), 14).Min(150), jcode)); _left.AddChild(Ui.H(Ui.B(App.T("net.join"), () => Join(addr.Text.Trim(), (int)jport.Value, jcode.Text), "", "right", true), Last() is { } l ? Ui.B(App.T("net.return", l.Host), () => Join(l.Host, l.Port, jcode.Text, l.Token, l.Name), App.T("net.return_tip"), "history") : null));
        _right.AddChild(Ui.H(Ui.H2(App.T("net.local")).Expand(), Ui.B(App.T("net.search"), Search, "", "search"))); _right.AddChild(Ui.L(App.T(_searching ? "net.searching" : _rooms.Count == 0 ? "net.none_found" : "net.pick_room"), 13, Ui.Soft, true)); var list = Ui.V(); foreach (var r in _rooms) list.AddChild(Ui.Card(Ui.H(Ui.Icon(r.Locked ? "lock" : "ally", 26, Ui.Accent), Ui.V(Ui.H2(r.Room), Ui.L(App.T("net.room_info", r.Players, App.T("scen.w" + r.Scenario), r.Address) + (r.Running ? "  ·  " + App.T("net.running_now") : ""), 12, Ui.Soft, true), r.Version != App.Version ? Ui.L(App.T("net.other_version", r.Version), 12, Ui.Bad, true) : null).Expand(), Ui.B(App.T("net.join"), () => { if (r.Locked) AskCode(r); else Join(r.Address, r.Port, ""); }, "", "right", true)))); _right.AddChild(Ui.Scroll(list));
    }
    void AskCode(RoomInfo r) { var e = new LineEdit { MaxLength = 40 }; App.I.Dialog(App.T("net.code"), Ui.V(Ui.L(App.T("net.code_ask", r.Room), 14, null, true), e), new(420, 0), (App.T("ui.cancel"), null, false), (App.T("net.join"), () => Join(r.Address, r.Port, e.Text), true)); e.CallDeferred(Control.MethodName.GrabFocus); }
    async void Search() { if (_searching) return; _searching = true; Entrance(); var r = await Finder.Search(); if (!IsInstanceValid(this) || Net != null) return; _rooms = r; _searching = false; Entrance(); }
    static LastGame? Last() { try { return JsonSerializer.Deserialize<LastGame>(File.ReadAllText(LastFile)); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return null; } }

    public void HostRoom(string room, string code, int port, string save, bool loopback = false)
    {
        try
        {
            var h = new NetHost(room, App.I.Settings.PlayerName, App.Version, App.I.World.Fingerprint, port, loopback ? System.Net.IPAddress.Loopback : null, !loopback) { Code = code.Trim() }; _code = code.Trim(); if (save != "") { var (head, st) = App.I.Saves.Load<WorldState>(save); _made = new WorldSim(App.I.World, st); h.Restore(head.Seats, st); _resume = save; } h.Changed += () => _shown = ""; App.I.Net = new HostGame(h); Refresh();
        }
        catch (SocketException e) { App.I.Toast(App.T("net.port_busy", e.Message), true); } catch (Exception e) when (e is SaveProblem or ContentException) { App.I.Toast(App.T(e.Message), true); }
    }
    void Saved(string room, string code, int port)
    {
        var l = App.I.Saves.List().Where(e => e.Problem == null && e.Header!.Seats != "").ToList(); var v = Ui.V(); if (l.Count == 0) v.AddChild(Ui.L(App.T("net.no_saves"), 14, Ui.Soft, true)); foreach (var e in l) v.AddChild(Ui.Card(Ui.H(Ui.V(Ui.L(e.Slot, 15, null, true, true), Ui.L($"{e.Header!.GameDate}  ·  {string.Join(", ", JsonSerializer.Deserialize<List<Seat>>(e.Header.Seats, Json.State)!.Select(s => $"{s.Name} ({s.Country})"))}", 12, Ui.Soft, true)).Expand(), Ui.B(App.T("menu.load"), () => { App.I.CloseTopDialog(); HostRoom(room, code, port, e.Slot); }, "", "", true)))); App.I.Dialog(App.T("net.continue_saved"), Ui.Scroll(v), new(640, 440), (App.T("ui.cancel"), null, false));
    }
    public void Join(string host, int port, string code, string token = "", string name = "")
    {
        if (host == "") { App.I.Toast(App.T("net.need_address"), true); return; } string fp; try { fp = App.I.World.Fingerprint; } catch (ContentException e) { App.I.Toast(e.Message, true); return; } var c = new NetClient(host, port, name == "" ? App.I.Settings.PlayerName : name, App.Version, fp, code.Trim(), token); c.Changed += () => { _shown = ""; if (c.Link == LinkState.Joined) try { File.WriteAllText(LastFile, JsonSerializer.Serialize(new LastGame { Host = host, Port = port, Token = c.Token, Name = c.Me?.Name ?? "" })); } catch (IOException) { } };
        c.View += s => { if (App.I.Screen is WorldScreen w) { w.Receive(s); return; } if (App.I.Screen is not LobbyScreen || c.Me is not { } me) return; var sim = new WorldSim(App.I.World, s); App.I.Show(new WorldScreen(sim, sim.Tag(me.Country)!.Id) { Observer = me.Observer }); }; App.I.Net = new GuestGame(c); Refresh();
    }

    // ------------------------------------------------------------- room
    public override void _Process(double dt)
    {
        if (_error != null) { App.I.Toast(_error, true); _error = null; _starting = false; _shown = ""; }
        if (Net is GuestGame { Client.Link: LinkState.Refused } g) { var why = g.Client.Refusal ?? new("net.lost"); Net.Close(); App.I.Net = null; App.I.Toast(App.T(why), true); Entrance(); return; }
        if (Net != null && _shown != Key()) Refresh();
    }
    string Key() => Net == null ? "entrance" : Net.PlayerId + Net.Status.Split(' ')[0] + (L == null ? "" : Json.Hash(L)) + _starting;
    void Refresh()
    {
        _shown = Key(); Ui.Clear(_left); Ui.Clear(_right); void Back() { Net?.Close(); App.I.Net = null; Entrance(); } if (L is not { } l) { Head(App.T("menu.multiplayer"), Back); _left.AddChild(Ui.L(Net!.Status, 16)); return; }
        bool host = Net!.IsHost; var me = Net.Me; Head(l.Room, Back); if (host) _left.AddChild(Ui.L(App.T("net.share", string.Join(", ", Addresses()), (Net as HostGame)!.Host.Port) + (_code != "" ? "  " + App.T("net.with_code", _code) : ""), 13, Ui.Soft, true)); else _left.AddChild(Ui.L(Net.Status, 12, Ui.Soft));
        // settings of the campaign: the host changes them, others only read
        bool edit = host && !l.Running && !l.Resumed && !_starting; Control Row(string k, Control c) => Ui.H(Ui.L(App.T(k), 13).Min(150), c.Expand()); Control Pick(IEnumerable<string> names, int now, Action<int> f) { var c = Ui.Choice(names, now, i => { f(i); (Net as HostGame)!.Host.Touch(); }); c.Disabled = !edit; return c; }
        var ids = App.I.World.Scenarios.Keys.Order(StringComparer.Ordinal).ToList(); _left.AddChild(Row("net.scenario", Pick(ids.Select(i => App.T("scen.w" + i)), Math.Max(0, ids.IndexOf(l.Scenario)), i => { l.Scenario = ids[i]; foreach (var s in l.Seats) { s.Country = ""; s.Ready = s.Host; } }))); string[] ai = ["historical", "open"]; _left.AddChild(Row("ng.ai", Pick([App.T("ng.historical"), App.T("ng.open")], Array.IndexOf(ai, l.AiMode), i => l.AiMode = ai[i]))); _left.AddChild(Row("ng.difficulty", Pick(NewGame.Difficulties.Select(d => App.T("diff." + d)), Array.IndexOf(NewGame.Difficulties, l.Difficulty), i => l.Difficulty = NewGame.Difficulties[i])));
        CheckBox Tick(string k, bool on, Action<bool> f, bool live = false) { var c = Ui.Check(App.T(k), on, v => { f(v); (Net as HostGame)!.Host.Touch(); }); c.Disabled = !(edit || live && host); return c.Tip(App.T(k + "_tip")); } var ticks = new HFlowContainer(); ticks.AddChild(Tick("net.fog", l.Fog, v => l.Fog = v)); ticks.AddChild(Tick("net.anyone_speed", l.AnyoneSpeed, v => l.AnyoneSpeed = v, true)); ticks.AddChild(Tick("net.observers", l.Observers, v => l.Observers = v, true)); _left.AddChild(ticks); _left.AddChild(Ui.Line());
        // the player's own seat
        if (me != null) _left.AddChild(SeatForm(l, me, l.Running && me.Country != "")); _left.AddChild(Ui.Line()); _left.AddChild(Ui.H2(App.T("net.players"))); var list = Ui.V(); foreach (var s in l.Seats) list.AddChild(SeatRow(s, host)); _left.AddChild(Ui.Scroll(list));
        if (host) { string why = (Net as HostGame)!.Host.CanStart(); _left.AddChild(Ui.H(Ui.L(_starting ? App.T("ng.loading") : why == "" ? App.T("net.ready_all") : App.T(why), 13, why == "" ? Ui.Good : Ui.Soft, true).Expand(), Ui.B(App.T(l.Resumed ? "menu.continue" : "net.start"), Begin, "", "play", true, why == "" && !_starting))); }
        else if (me != null && !l.Running) _left.AddChild(Ui.H(Ui.Spacer(), Ui.B(App.T(me.Ready ? "net.not_yet" : "net.ready"), () => (Net as GuestGame)!.Client.Ready(!me.Ready), "", me.Ready ? "close" : "check", !me.Ready, me.Country != "")));
        _right.AddChild(Ui.H2(App.T("net.chat"))); _right.AddChild(Chat());
    }
    /// <summary>Addresses of this computer, read from the system without asking the network.</summary>
    static IEnumerable<string> Addresses() { try { return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback).SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString()).Distinct().Take(3).DefaultIfEmpty("127.0.0.1").ToList(); } catch (System.Net.NetworkInformation.NetworkInformationException) { return ["127.0.0.1"]; } }
    static string Name(string tag) => App.I.World.ByTag.TryGetValue(tag, out var d) ? App.En ? d.En : d.Cs : tag; static Texture2D? FlagOf(string tag) => App.I.World.ByTag.TryGetValue(tag, out var d) ? Flags.Get(d.Flag) : null;
    static string Role(Seat s) => s.Observer ? App.T("net.observer") : s.Areas.Length == 0 ? App.T("net.whole") : string.Join(", ", s.Areas.Select(a => App.T("net.area." + a)));
    static Control SeatRow(Seat s, bool host)
    {
        bool ai = Net is HostGame h0 && h0.Host.AiLeads(s.Id); var v = Ui.V(Ui.L(s.Name + (s.Host ? "  ·  " + App.T("net.host") : ""), 15, null, false, true), Ui.L((s.Country == "" ? App.T("net.no_country") : Name(s.Country) + "  ·  " + Role(s)) + (ai ? "  ·  " + App.T("net.led_by_ai") : ""), 12, Ui.Soft, true));
        return Ui.Card(Ui.H(FlagOf(s.Country) is { } f ? Ui.Img(f, 34) : Ui.Icon("people", 30, Ui.Soft), v.Expand(), Ui.L(App.T(!s.Connected ? "net.away" : s.Ready || L!.Running ? "net.is_ready" : "net.choosing"), 12, !s.Connected ? Ui.Bad : s.Ready || L!.Running ? Ui.Good : Ui.Soft), host && !s.Host && L!.Running && !s.Connected && !ai ? Ui.B(App.T("net.let_ai"), () => ((HostGame)Net!).Host.LetAi(s.Id), App.T("net.let_ai_tip")) : null, host && !s.Host ? Ui.IconButton("close", App.T("net.kick"), () => ((HostGame)Net!).Host.Kick(s.Id), 15) : null), s.Id == Net!.PlayerId ? Ui.Lit : Ui.Plate, 7);
    }
    Control SeatForm(LobbyState l, Seat me, bool locked)
    {
        var tags = App.I.World.Scenarios[l.Scenario].Countries.Where(c => !c.Dormant).Select(c => c.Tag).Where(App.I.World.ByTag.ContainsKey).OrderBy(Name, Words.Order).ToList(); void Take(string tag, string[] areas, bool obs) { if (Net is HostGame h) { var e = h.Host.Take("host", tag, areas, obs); if (e != "") App.I.Toast(App.T(e), true); _shown = ""; } else ((GuestGame)Net!).Client.Take(tag, areas, obs); }
        var pick = Ui.Choice(tags.Select(Name).Prepend(App.T("net.pick_country")), tags.IndexOf(me.Country) + 1, i => Take(i == 0 ? "" : tags[i - 1], me.Areas, me.Observer)); pick.Disabled = locked || _starting; var flow = new HFlowContainer(); foreach (var a in Areas) { var c = Ui.Check(App.T("net.area." + a), me.Areas.Length == 0 || me.Areas.Contains(a), on => { var set = (me.Areas.Length == 0 ? Areas : me.Areas).Where(x => x != a).Concat(on ? [a] : Array.Empty<string>()).ToArray(); if (set.Length == 0) { App.I.Toast(App.T("net.need_area"), true); _shown = ""; return; } Take(me.Country, set.Length == Areas.Length ? [] : set, false); }); c.Disabled = locked || me.Observer; flow.AddChild(c); }
        CheckBox? obs = null; if (l.Observers && !me.Host) { obs = Ui.Check(App.T("net.observer"), me.Observer, on => Take(me.Country, [], on)); obs.Disabled = locked; obs.Tip(App.T("net.observer_tip")); } return Ui.V(Ui.H(Ui.L(App.T("net.your_state"), 13).Min(150), pick.Expand(), obs), Ui.H(Ui.L(App.T("net.your_areas"), 13).Min(150), flow.Expand()));
    }
    static Control Chat()
    {
        var v = Ui.V(); foreach (var c in L!.Chat) v.AddChild(c.Notice != null ? Ui.L(App.T(c.Notice.Key, c.Notice.Args.Select(a => (object)(a.StartsWith('$') ? Name(a[1..]) : a)).ToArray()), 12, Ui.Soft, true) : Ui.L(c.Name + ": " + c.Text, 13, null, true)); var s = Ui.Scroll(v); Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = 100000; }).CallDeferred(); var e = new LineEdit { PlaceholderText = App.T("net.write"), MaxLength = 300 }.Expand(); void Send() { if (e.Text.Trim() == "") return; Net!.Say(e.Text); e.Clear(); } e.TextSubmitted += _ => Send(); return Ui.V(s, Ui.H(e, Ui.IconButton("mail", App.T("net.send"), Send, 18))).Expand(true);
    }
    /// <summary>Seats and chat over a running game.</summary>
    public static void Players()
    {
        if (L == null) return; var v = Ui.V(); foreach (var s in L.Seats) v.AddChild(SeatRow(s, Net!.IsHost)); App.I.Dialog(App.T("net.players"), Ui.V(v, Ui.L(Net!.Status, 12, Ui.Soft), Ui.Line(), Chat()), new(620, 520), (App.T("ui.close"), null, true));
    }
    public void Begin()
    {
        if (Net is not HostGame h || _starting) return; _starting = true; _shown = ""; var l = h.Host.Lobby; if (_made != null) { Enter(); return; } var set = new GameSettings { Scenario = l.Scenario, AiMode = l.AiMode, Difficulty = l.Difficulty, Fog = l.Fog, Seed = (ulong)Random.Shared.NextInt64(1, long.MaxValue), Mods = [.. App.I.Settings.ActiveMods] }; WorldContent c = App.I.World; Task.Run(() => { try { _made = WorldFactory.Create(c, l.Scenario, set); foreach (var s in l.Seats) if (!s.Observer && _made.Tag(s.Country) is { } x) _made.SetHuman(x, true, l.Difficulty); CallDeferred(MethodName.Enter); } catch (Exception e) when (e is ContentException or InvalidOperationException) { _error = e.Message; } });
    }
    void Enter() { if (Net is not HostGame h || _made == null) return; var e = h.Host.Start(_made); if (e != "") { _error = App.T(e); return; } App.I.Show(new WorldScreen(_made, _made.Tag(h.Host.HostSeat.Country)!.Id)); }
}
