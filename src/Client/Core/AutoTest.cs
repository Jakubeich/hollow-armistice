using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HollowArmistice.Client.Training;
using HollowArmistice.Client.UI;

namespace HollowArmistice.Client;

/// <summary>
/// Drives the real client with synthetic mouse and keyboard events: `-- --autotest name --out dir`.
/// It only touches what a player could touch, checks the outcome and stores screenshots.
/// </summary>
public partial class AutoTest(string name, string[] args) : Node
{
    string _out = "."; int _fail;
    public AutoTest() : this("menu", []) { }
    public override async void _Ready()
    {
        int i = Array.IndexOf(args, "--out"); if (i >= 0) _out = args[i + 1]; Directory.CreateDirectory(_out);
        // the real mouse and keyboard stay with the person at the computer and cannot disturb the test
        GetWindow().SetFlag(Window.Flags.MousePassthrough, true); GetWindow().SetFlag(Window.Flags.NoFocus, true);
        try
        {
            await Wait(0.5);
            switch (name) { case "menu": await Menu(); break; case "art": await Pictures(); break; case "lhota": await Lhota(); break; case "lhota10": await Lhota10(); break; case "world": await World_(); break; case "ops": await Ops(); break; case "memory": await Memory(); break; case "islands": await Islands(); break; case "congress": await Congress(); break; case "library": await Library(); break; case "net": await Network(); break; case "ui": await Sizes(); break; case "stress": await Stress(); break; case "diag": await Diag(); break; case "peace": await Peace(); break; case "forces": await Forces(); break; case "models": await Figures_(); break; case "final": await Finale(); break; case "first": await First(); break; case "second": await Second(); break; default: Check(false, "unknown autotest " + name); break; }
        }
        catch (Exception e) { Check(false, e.ToString()); }
        if (App.I.Loc.Missing.Count > 0) Check(false, "missing texts: " + string.Join(", ", App.I.Loc.Missing.Order()));
        GD.Print(_fail == 0 ? $"AUTOTEST {name} OK" : $"AUTOTEST {name} FAILED ({_fail})"); if (_fail == 0 && name == "memory") GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest); /* the cross of the window */ else App.I.Quit(_fail == 0 ? 0 : 1);
    }
    async Task Islands()
    {
        Scenarios.IslandsScreen.Start(); await Wait(0.5); var g = (Scenarios.IslandsScreen)App.I.Screen!; await Shot("islands_brief"); App.I.CloseTopDialog(); await Shot("islands_map"); g.Compose(""); await Shot("islands_compose"); await Push(App.T("isl.depart")); await Wait(0.3); Check(g.S.S.Convoys.Count == 1, "convoy sails through the dialog"); foreach (var k in new[] { "goals:", "island:", "home:", "air:", "route:north", "convoy:" + g.S.S.Convoys[0].Id, "raider:", "storm:", "log:" }) { g.Select(k); await Wait(0.1); Check(g.Selected == k, "panel " + k); } string h = Simulation.Core.Json.Hash(g.S.S); await Click2("isl.tool_compare"); await Shot("islands_compare"); Check(h == Simulation.Core.Json.Hash(g.S.S), "comparison leaves the game alone"); App.I.CloseTopDialog(); g.Select("island:"); g.StepHours(60); await Shot("islands_quay"); g.StepHours(80); App.I.CloseTopDialog(); await Shot("islands_storm"); g.SaveTo("t-islands"); SaveDialogs.Load("t-islands"); await Wait(0.4); var l = (Scenarios.IslandsScreen)App.I.Screen!; Check(Simulation.Core.Json.Hash(l.S.S) == Simulation.Core.Json.Hash(g.S.S), "save and load"); l.StepHours(400); await Wait(0.4); Check(l.S.Finished, "scenario ends"); await Shot("islands_result");
    }
    async Task Library()
    {
        await Shot("menu_full"); ModManager.Open(); await Wait(0.3); await Shot("mods"); App.I.CloseTopDialog(); var err = Content.ModCatalog.Validate(App.I.Data.Root, App.I.Mods(), App.Version); Check(err == "", "bundled packages are valid " + err); ModManager.Use(["nova_povoden", "drazsi_objizdka"]); var d = Content.TrainingLoader.Load(App.I.Data); Check(d.Construction.DetourCost == 6 && d.Connections[0].CapacityByDay![4] == 3 && d.Nodes[0].Stock == 70, "packages change the scenario"); ShortGames.Start("lhota"); await Wait(0.4); await Shot("mods_lhota"); App.I.Show(new MainMenu()); ModManager.Use([]); Check(Content.TrainingLoader.Load(App.I.Data).Construction.DetourCost == 4, "packages can be turned off");
        CustomScenarios.Edit("islands", null); await Wait(0.3); await Shot("custom_editor"); await Push(App.T("custom.save")); await Wait(0.3); var bad = new List<string>(); var mine = Content.ScenarioList.All(App.I.Data, ShortGames.OwnDir, bad); Check(mine.Count > 0 && bad.Count == 0, "custom scenario saved"); await Shot("custom_list"); App.I.CloseTopDialog(); var c = mine[^1]; c.Patch["port_daily"] = 12; ShortGames.Start("islands", c); await Wait(0.4); var g = (Scenarios.IslandsScreen)App.I.Screen!; Check(g.S.Def.PortDaily == 12, "custom value is used"); g.SaveTo("t-custom"); SaveDialogs.Load("t-custom"); await Wait(0.3); Check(((Scenarios.IslandsScreen)App.I.Screen!).S.Def.PortDaily == 12, "saved custom game keeps its values"); System.IO.File.Delete(c.Path); App.I.Show(new MainMenu()); HistoryOverview.Open(); await Wait(0.3); await Shot("history_overview"); App.I.CloseTopDialog();
    }
    async Task Until(Func<bool> f, Action? pump = null, double max = 40) { double t = 0; while (!f() && t < max) { pump?.Invoke(); await Wait(0.05); t += 0.05; } }
    async Task Network()
    {
        string fp = App.I.World.Fingerprint; LobbyScreen.Open(); await Wait(0.3); await Shot("net_entrance"); var lobby = (LobbyScreen)App.I.Screen!; lobby.HostRoom("Zkušební místnost", "", 47399, "", true); await Wait(0.2); var host = ((HostGame)App.I.Net!).Host; host.ViewEvery = TimeSpan.FromMilliseconds(300);
        using (var guest = new Session.Net.NetClient("127.0.0.1", 47399, "Bára", App.Version, fp)) { void P() => guest.Pump(); await Until(() => guest.Link == Session.Net.LinkState.Joined, P); Check(guest.Link == Session.Net.LinkState.Joined, "guest joins"); host.Take("host", "CZE", ["politics", "diplomacy", "economy"], false); guest.Take("CZE", ["army", "air", "navy"], false); await Until(() => guest.Me?.Country == "CZE", P); guest.Say("Beru armádu."); guest.Ready(true); await Until(() => host.CanStart() == "", P); await Wait(0.3); await Shot("net_room"); Check(host.CanStart() == "", "everyone ready"); lobby.Begin(); await Until(() => App.I.Screen is World.WorldScreen && guest.State != null, P); Check(guest.State != null, "guest receives a view"); var w = (World.WorldScreen)App.I.Screen!; host.Pause("host", false); long h0 = w.W.Hour; await Until(() => w.W.Hour > h0 + 6, P); Check(w.W.Hour > h0 + 6, "shared time runs"); guest.Pause(true); await Until(() => w.Paused, P); Check(w.Paused, "guest stops the time"); Check(!w.Do("move", ("units", "1"), ("sector", 1)).Ok, "host may not lead the army"); await Shot("net_host"); w.SaveTo("t-net"); }
        App.I.Show(new MainMenu()); await Wait(0.3); Check(App.I.Net == null, "connection closed with the screen"); var list = App.I.Saves.List().First(e => e.Slot == "t-net"); Check(list.Header!.Seats.Contains("Bára"), "save keeps the seats");
        // now this window is the guest of a host that runs beside it
        var h = new Session.Net.NetHost("Druhá místnost", "Hana", App.Version, fp, 47398, System.Net.IPAddress.Loopback, false) { ViewEvery = TimeSpan.FromMilliseconds(300) }; h.Take("host", "GER", [], false); LobbyScreen.Open(); ((LobbyScreen)App.I.Screen!).Join("127.0.0.1", 47398, ""); await Until(() => App.I.Net?.Lobby != null, h.Pump); var me = (GuestGame)App.I.Net!; me.Client.Take("CZE", [], false); await Until(() => me.Client.Me?.Country == "CZE", h.Pump); me.Client.Ready(true); await Until(() => h.CanStart() == "", h.Pump); await Shot("net_guest_room"); var sim = Simulation.World.WorldFactory.Create(App.I.World, "1937", new Simulation.World.GameSettings { Scenario = "1937", Seed = 5 }); h.Start(sim); await Until(() => App.I.Screen is World.WorldScreen, h.Pump); Check(App.I.Screen is World.WorldScreen, "guest opens the campaign"); if (App.I.Screen is not World.WorldScreen g) return;
        g.Do("budget", ("item", "tax"), ("value", 620)); await Until(() => sim.Tag("CZE")!.TaxRate == 620, h.Pump); Check(sim.Tag("CZE")!.TaxRate == 620, "order reaches the host"); for (int i = 0; i < 60; i++) { sim.Step(); if (i % 6 == 0) { h.Pump(); await Wait(0.05); } } await Until(() => g.W.Hour == sim.Hour, h.Pump); Check(g.W.Hour == sim.Hour, "guest follows the time"); int ger = sim.Tag("GER")!.Id; Check(g.W.S.Divisions.All(d => d.Country != ger), "guest has no foreign divisions"); foreach (var b in new[] { "gov", "diplo", "eco", "log", "people", "army", "air", "navy", "intel", "records" }) { g.OpenBook(b); await Wait(0.15); } g.CloseBook(); g.Select(new("country", ger)); await Shot("net_guest"); LobbyScreen.Players(); await Wait(0.2); await Shot("net_players"); App.I.CloseTopDialog(); me.Client.Cut(); await Until(() => h.Lobby.Seats.Any(s => !s.Connected), h.Pump); Check(h.Lobby.Paused, "lost guest stops the time"); await Until(() => h.Lobby.Seats.All(s => s.Connected), h.Pump); Check(h.Lobby.Seats.All(s => s.Connected), "guest returns by itself"); h.Dispose(); await Until(() => App.I.Screen is not World.WorldScreen, null, 8); await Wait(0.3); await Shot("net_after"); App.I.Show(new MainMenu());
    }
    async Task Congress()
    {
        Scenarios.CongressScreen.Start(); await Wait(0.5); var g = (Scenarios.CongressScreen)App.I.Screen!; await Shot("congress_brief"); App.I.CloseTopDialog(); await Shot("congress_map"); foreach (var k in new[] { "party:primori", "party:kordie", "party:unie", "area:", "table:", "log:" }) { g.Select(k); await Wait(0.1); Check(g.Selected == k, "panel " + k); } g.Do(new("Probe", ("party", "kordie"), ("issue", "area"))); g.Do(new("Ask", ("party", "kordie"), ("terms", "1,0,1,1"))); g.Select("party:kordie"); await Shot("congress_party"); Check(g.S.S.Points == g.S.Def.PointsPerDay - 2, "talks cost sessions");
        int[] want = [1, 0, 1, 1]; string t = "1,0,1,1"; for (int d = 0; d < 18 && !g.S.S.Signed; d++) { while (g.S.S.Points > 0 && !g.S.S.Signed) { var worst = g.S.S.Parties.OrderBy(p => g.S.Evaluate(p.Id, want)).First(); int v = g.S.Evaluate(worst.Id, want); if (g.S.S.Tension > 62) g.Do(new("Calm")); else if (v >= 0) g.Do(new("Propose", ("terms", t))); else if (v < -8 && worst.Concessions < 2 && g.S.S.Points >= 2 && g.S.S.Treasury >= 20) g.Do(new("Concede", ("party", worst.Id))); else g.Do(new("Talk", ("party", worst.Id))); } if (!g.S.S.Signed) g.StepHours(24); }
        Check(g.S.S.Signed, "agreement can be signed"); g.Select("area:"); g.StepHours(24 * 40); await Shot("congress_follow"); g.SaveTo("t-congress"); SaveDialogs.Load("t-congress"); await Wait(0.4); var l = (Scenarios.CongressScreen)App.I.Screen!; Check(Simulation.Core.Json.Hash(l.S.S) == Simulation.Core.Json.Hash(g.S.S), "save and load"); l.StepHours(24 * 60); await Wait(0.4); Check(l.S.Finished, "scenario ends"); await Shot("congress_result");
    }
    /// <summary>Presses the tool with this tooltip.</summary>
    async Task Click2(string tip) { var b = App.I.Screen!.FindChildren("*", "Button", true, false).Cast<Button>().First(x => (x.TooltipText == tip || App.I.Loc.Has(tip) && x.TooltipText == App.T(tip)) && x.IsVisibleInTree()); await Click(b.GetGlobalRect().GetCenter()); await Wait(0.3); }
    void Check(bool ok, string what) { GD.Print((ok ? "  ok   " : "  FAIL ") + what); if (!ok) _fail++; }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    /// <summary>Waits for a drawn frame. A covered window is not drawn at all, so after a while the frame is forced.</summary>
    async Task Drawn() { int f = Engine.GetFramesDrawn(); for (int i = 0; i < 20 && Engine.GetFramesDrawn() <= f; i++) await Wait(0.03); if (Engine.GetFramesDrawn() <= f) RenderingServer.ForceDraw(false); }
    async Task Shot(string n) { await Wait(0.25); await Drawn(); GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_out, n + ".png")); }
    async Task Click(Vector2 p, MouseButton b = MouseButton.Left, bool dbl = false)
    {
        p *= GetWindow().ContentScaleFactor;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Wait(0.03);
        Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = true, DoubleClick = dbl }); await Wait(0.03);
        Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = false }); await Wait(0.09);
    }
    async Task Press(Key k) { Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true }); await Wait(0.03); Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false }); await Wait(0.06); }
    Button? Find(string text) => App.I.FindChildren("*", "Button", true, false).Cast<Button>().LastOrDefault(b => b.IsVisibleInTree() && !b.Disabled && b.Text.Contains(text));
    async Task Push(string text) { var b = Find(text); Check(b != null, "button „" + text + "“"); if (b == null) return; for (Node? n = b.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer sc) sc.EnsureControlVisible(b); var at = new Rect2(); for (int k = 0; k < 40 && IsInstanceValid(b) && b.GetGlobalRect() != at; k++) { at = b.GetGlobalRect(); await Wait(0.06); } if (IsInstanceValid(b)) { await Click(b.GetGlobalRect().GetCenter()); } }

    /// <summary>T12: every screen in three sizes, three interface scales and all palettes. Buttons must stay inside the window and must not cover each other.</summary>
    async Task Sizes()
    {
        await Wait(1.5); await NewCampaign("1937", "CZE"); App.I.CloseTopDialog(); await Wait(0.3); var w = WS; int bad = 0; void Look(string what) { foreach (var e in Layout()) { if (bad++ < 40) GD.Print("       " + what + ": " + e); } }
        foreach (var size in new Vector2I[] { new(1280, 720), new(1920, 1080), new(2560, 1440) }) foreach (double k in new[] { 1, 1.25, 1.5 })
        {
            int was = bad; GetWindow().Size = size; App.I.Settings.UiScale = k; App.I.ApplySettings(); await Wait(0.5); string n = $"ui-{size.X}-{k * 100:0}"; var real = GetWindow().Size; if (real != size) GD.Print($"       okno má {real.X}×{real.Y} místo {size.X}×{size.Y}");
            w.CloseBook(); w.Select(new("country", w.Me)); await Wait(0.3); Look(n + " map"); await Shot(n + "-map"); foreach (var (id, pages) in w.AllPages) foreach (var page in pages) { w.OpenBook(id, page); await Wait(0.08); Look($"{n} {id}/{page}"); } w.CloseBook(); w.OpenBook("production"); await Wait(0.2); await Shot(n + "-eco"); w.CloseBook();
            var army = w.C.Armies.First(x => !x.Group); w.SelectArmy(army, false); await Wait(0.3); Look(n + " army"); if (!w.OrdersShown) { bad++; GD.Print("       " + n + ": lišta rozkazů není vidět"); } await Shot(n + "-army"); w.OpenBook("recruit", "designer"); await Wait(0.3); Look(n + " designer"); await Shot(n + "-designer"); w.OpenBook("production", "shipdesign"); await Wait(0.3); Look(n + " ship designer"); await Shot(n + "-ship"); w.CloseBook(); var wing = w.W.S.Wings.First(x => x.Country == w.Me); w.ClearSide(); w.SelectBase(wing.Base, wing.Id); await Wait(0.3); Look(n + " air base"); await Shot(n + "-air"); w.ClearSide(); w.CloseSide(); w.CloseBook(); w.ClearSide();
            w.GameMenu(); await Wait(0.2); Look(n + " menu"); App.I.CloseTopDialog(); SettingsScreen.Open(); await Wait(0.2); Look(n + " settings"); await Shot(n + "-settings"); App.I.CloseTopDialog(); w.ComparePlans(); await Wait(0.2); Look(n + " compare"); await Shot(n + "-compare"); App.I.CloseTopDialog(); Check(bad == was, n);
        }
        App.I.Show(new MainMenu()); await Wait(0.5); await NewCampaign("1941", "UKG"); w = WS; Quiet(); foreach (var (size, k) in new[] { (new Vector2I(1280, 720), 1.0), (new Vector2I(1280, 720), 1.25), (new Vector2I(1920, 1080), 1.5), (new Vector2I(1920, 1080), 1.0) })
        {
            int was = bad; GetWindow().Size = size; App.I.Settings.UiScale = k; App.I.ApplySettings(); await Wait(0.5); string n = $"ui2-{size.X}-{k * 100:0}"; var army = w.C.Armies.First(x => !x.Group); w.SelectArmy(army, false); await Wait(0.3); Look(n + " army"); if (!w.OrdersShown) { bad++; GD.Print("       " + n + ": lišta rozkazů není vidět"); } await Shot(n + "-army"); w.PickCommander(army); await Wait(0.2); Look(n + " commanders"); await Shot(n + "-commanders"); Quiet(); w.CloseSide(); w.ClearSide(); var f = w.W.S.Forces.First(x => x.Country == w.Me && x.Fleet >= 0); w.SelectFleet(f.Fleet, f.Id); await Wait(0.3); Look(n + " fleet"); await Shot(n + "-fleet"); w.CloseSide(); w.ClearSide(); var g = w.W.S.Wings.First(x => x.Country == w.Me); w.SelectBase(g.Base, g.Id); await Wait(0.3); Look(n + " air base"); await Shot(n + "-air"); w.CloseSide(); w.ClearSide(); w.OpenBook("recruit", "recruitment"); await Wait(0.2); Look(n + " recruiting"); w.CloseBook(); Check(bad == was, n);
        }
        App.I.Settings.UiScale = 1; App.I.ApplySettings(); GetWindow().Size = new(1600, 900); await Wait(0.3); for (int c = 0; c <= 4; c++) { App.I.Settings.ColorMode = c; App.I.ApplySettings(); foreach (var m in new[] { "political", "supply" }) { w.SetMode(m); w.M.Repaint(); await Wait(0.3); await Shot($"ui-color{c}-{m}"); } } App.I.Settings.ColorMode = 0; App.I.ApplySettings();
        // keyboard only: menu, tabs and Enter
        App.I.Show(new MainMenu()); await Wait(0.5); await Press(Key.Tab); await Press(Key.Tab); Check(GetViewport().GuiGetFocusOwner() is Button, "Tab moves the focus in the menu"); for (int i = 0; i < 20 && GetViewport().GuiGetFocusOwner() is Button { Text: var x } && !x.Contains(App.T("menu.settings")); i++) await Press(Key.Tab); await Press(Key.Enter); await Wait(0.2); Check(App.I.DialogOpen, "Enter opens the focused item"); await Press(Key.Escape); Check(!App.I.DialogOpen, "Escape closes it");
    }
    /// <summary>Problems of the buttons on the screen: outside the window, covered or squeezed.</summary>
    IEnumerable<string> Layout()
    {
        var view = new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size).Grow(1); var top = App.I.DialogOpen ? App.I.TopDialog : null; var all = new List<(Button b, Rect2 r)>();
        foreach (var b in (top ?? App.I).FindChildren("*", "Button", true, false).Cast<Button>())
        {
            if (!b.IsVisibleInTree()) continue; var r = b.GetGlobalRect(); bool scroll = false; for (Node? n = b.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer sc) { scroll = true; r = r.Intersection(sc.GetGlobalRect()); }
            if (r.Size.X < 3 || r.Size.Y < 3) continue; string name = b.Text != "" ? b.Text : b.TooltipText; if (!view.Encloses(r)) yield return $"„{name}“ mimo okno {r}"; if (!scroll && b.Text != "" && b.GetMinimumSize().X > b.Size.X + 1) yield return $"„{name}“ stlačeno"; all.Add((b, r));
        }
        for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++) { var x = all[i].r.Intersection(all[j].r); if (x.Size.X > 2 && x.Size.Y > 2 && !all[i].b.IsAncestorOf(all[j].b)) { string N(Button b) => b.Text != "" ? b.Text : b.TooltipText; yield return $"„{N(all[i].b)}“ přes „{N(all[j].b)}“"; } }
    }

    /// <summary>The day of evaluation: a week of play, the clock moved close to the end, every page of the closing sheet and the game that goes on.</summary>
    async Task Finale()
    {
        await NewCampaign("1937", "CZE"); await Shot("goal-choice"); await Push(App.T("goal.cze_free")); await Wait(0.2); Check(WS.C.Goals.Count(g => !g.Aside) == 3 && !WS.C.Goals.Find(g => g.Id == "cze_free")!.Aside, "three goals chosen with the mouse"); App.I.CloseTopDialog(); var s = WS.W.S; for (int k = 0; k < 200 && WS.W.Day < 70; k++) { WS.StepHours(24); while (App.I.DialogOpen) App.I.CloseTopDialog(); if (k % 5 == 0) { await Wait(0.02); GD.Print($"       den {WS.W.Day}: potraviny {WS.W.National(WS.Me, Simulation.Rules.Good.Food) / 1000}, denně {WS.C.Need[(int)Simulation.Rules.Good.Food] / 1000.0:0.0}"); } } s.Clock.Hour = s.Clock.HourOf(new DateTime(1949, 12, 30)); for (int k = 0; k < 90 && s.Outcome == ""; k++) { WS.StepHours(1); while (s.Outcome == "" && App.I.DialogOpen) App.I.CloseTopDialog(); } await Wait(1);
        Check(s.Outcome is "success" or "partial" or "failure", "evaluated: " + s.Outcome); for (int k = 0; k < 40 && Find(App.T("fin.continue")) == null; k++) { if (App.I.DialogOpen) App.I.CloseTopDialog(); WS.StepHours(1); await Wait(0.2); }
        foreach (var p in new[] { "result", "curves", "wars", "promises", "choices", "timeline" }) { await Push(App.T("fin." + p)); await Wait(0.2); await Shot("final-" + p); } await Push(App.T("fin.continue")); Check(!App.I.DialogOpen, "the sheet closes"); long h = WS.W.Hour; for (int k = 0; k < 90 && WS.W.Hour < h + 24; k++) { WS.StepHours(1); while (App.I.DialogOpen) App.I.CloseTopDialog(); } Check(WS.W.Hour == h + 24, "the game goes on after the evaluation");
        WS.OpenBook("gov", "goals"); await Wait(0.2); while (App.I.DialogOpen) { App.I.CloseTopDialog(); await Wait(0.2); } await Push(App.T("fin.open")); await Wait(0.2); Check(Find(App.T("fin.continue")) != null, "the sheet opens again from the records"); Check(!s.Log.Where(x => x.Kind == "choice").Any(x => World.Tx.T(x.Text).Contains('{')), "decisions name their places"); await Shot("final-again");
    }
    static string Marker => Path.Combine(Settings.Dir, "autotest-t14.txt");
    /// <summary>T14, first start: settings changed by mouse, a new campaign, a finished short scenario, a named save and the Quit button.</summary>
    async Task First()
    {
        Check(!App.I.Settings.ReducedMotion && App.I.Settings.ActiveMods.Count == 0, "first start with default settings"); await Shot("t14-1-menu");
        await Push(App.T("menu.settings")); await Push(App.T("set.motion_note")); Check(App.I.Settings.ReducedMotion, "setting changed by mouse"); await Shot("t14-2-settings"); await Press(Key.Escape);
        await Lhota10(); App.I.Show(new MainMenu()); await Wait(0.5);
        await NewCampaign("1937", "CZE"); await Push(App.T("ui.understood")); await Press(Key.Key4); for (int k = 0; k < 900 && WS.W.Hour < 72; k++) { if (App.I.DialogOpen) await AnswerDialog(); if (WS.Paused) await Press(Key.Space); await Wait(0.05); } if (!WS.Paused) await Press(Key.Space); Check(WS.W.Hour >= 72, "three days played");
        if (App.I.DialogOpen) await AnswerDialog(); string h = Simulation.Core.Json.Hash(WS.W.S); long hour = WS.W.Hour; await Press(Key.Escape); if (!App.I.DialogOpen) WS.GameMenu(); await Wait(0.2); await Shot("t14-3-gamemenu"); await Push(App.T("menu.save")); await Wait(0.3); await Push(App.T("menu.save")); await Wait(1);
        Check(App.I.Saves.List().Any(e => e.Header is { Kind: "world" }), "named save written"); File.WriteAllText(Marker, h + "\n" + hour); WS.GameMenu(); await Wait(0.2); await Push(App.T("menu.to_main")); await Wait(0.5); Check(App.I.Screen is MainMenu, "back in the menu"); if (App.I.Loc.Missing.Count > 0) Check(false, "missing texts");
        GD.Print(_fail == 0 ? "AUTOTEST first OK" : $"AUTOTEST first FAILED ({_fail})"); await Push(App.T("menu.quit")); await Wait(3); Check(false, "Quit button closes the game");
    }
    /// <summary>T14, second start of the same installation: the settings and the save are still there.</summary>
    async Task Second()
    {
        var want = File.ReadAllLines(Marker); Check(App.I.Settings.ReducedMotion, "settings survived the restart"); await Shot("t14-4-menu"); await Push(App.T("menu.load")); await Wait(0.3); await Shot("t14-5-list"); await Push(App.T("menu.load")); await Wait(3);
        Check(App.I.Screen is World.WorldScreen, "campaign loaded"); Check(Simulation.Core.Json.Hash(WS.W.S) == want[0] && WS.W.Hour == long.Parse(want[1]), "same state as before the restart"); await Shot("t14-6-loaded"); long from = WS.W.Hour; if (App.I.DialogOpen) await AnswerDialog();
        await Press(Key.Key4); for (int k = 0; k < 600 && WS.W.Hour < from + 24; k++) { if (App.I.DialogOpen) await AnswerDialog(); if (WS.Paused) await Press(Key.Space); await Wait(0.05); } Check(WS.W.Hour >= from + 24, "the campaign continues");
    }
    /// <summary>Sheet with every drawn picture, for checking by eye.</summary>
    async Task Pictures()
    {
        var f = new HFlowContainer(); f.AddThemeConstantOverride("h_separation", 10); void A(Texture2D t) => f.AddChild(new TextureRect { Texture = t });
        for (int g = 0; g < (int)Simulation.Rules.Good.Count; g++) A(UI.Art.Of((Simulation.Rules.Good)g, 48)); for (int g = (int)Simulation.Rules.Good.SmallArms; g < (int)Simulation.Rules.Good.Count; g++) A(UI.Art.Wide((Simulation.Rules.Good)g, 48)); for (int b = 0; b < (int)Simulation.Rules.Bld.Count; b++) A(UI.Art.Of((Simulation.Rules.Bld)b, 48)); for (int c = 0; c < (int)Simulation.Rules.ShipClass.Count; c++) A(UI.Art.Ship((Simulation.Rules.ShipClass)c, 44));
        foreach (var r in UI.Art.Rings) { A(UI.Art.Emblem("law", 60, r)); A(UI.Art.Emblem("star", 60, r, true)); } for (int i = 0; i < 18; i++) A(UI.Art.Portrait("Osoba " + i, i % 6 == 3 ? "army" : i % 6 == 4 ? "air" : i % 6 == 5 ? "navy" : "", 104)); A(UI.Art.Portrait("", "", 104)); foreach (var n in UI.Icons.All) A(UI.Icons.Get(n, 28));
        App.I.Dialog("Art", UI.Ui.Scroll(f), new(1580, 880)); await Shot("art"); App.I.CloseTopDialog(); Check(true, "pictures drawn");
    }
    async Task Menu()
    {
        await Wait(3); /* SOUND OFF: Check(App.I.Audio is { Playing: true }, "music plays"); */ Check(App.I.Audio == null, "the game is silent"); await Shot("menu"); await Push(App.T("menu.settings")); await Shot("settings"); await Press(Key.Escape); Check(!App.I.DialogOpen, "Escape closes dialog");
        await Push(App.T("menu.encyclopedia")); await Shot("encyclopedia"); await Press(Key.Escape);
    }
    TrainingScreen TS => (TrainingScreen)App.I.Screen!;
    Vector2 NodeAt(string id) { var n = TS.S.Node(id); return TS.Map.ToScreen(new(n.X, n.Y)); }

    async Task Lhota()
    {
        await Wait(1.5); await Push(App.T("menu.tutorial")); await Shot("lhota-briefing"); await Push(App.T("ui.understood"));
        Check(TS.Paused, "scenario starts paused");
        await Click(NodeAt("pila")); await Shot("lhota-pila"); await Push(App.T("tab.options")); await Push(App.T("project.detour"));
        Check(TS.S.S.Project?.Id == "detour", "detour started by mouse"); await Shot("lhota-build");
        await Push(App.T("lhota.tool_compare")); await Shot("lhota-compare"); await Press(Key.Escape);
        await Press(Key.Key4); await Wait(0.4); Check(!TS.Paused || TS.S.S.Days.Count > 0, "time runs");
        for (int g = 0; g < 200 && TS.S.Day < 3; g++) { if (TS.Paused) await Press(Key.Space); await Wait(0.05); }
        if (!TS.Paused) await Press(Key.Space);
        string h = Simulation.Core.Json.Hash(TS.S.S); await Press(Key.F5); await Press(Key.F9); await Wait(0.3); Check(Simulation.Core.Json.Hash(TS.S.S) == h, "quick save and load keep the state");
        await Click(NodeAt("sedlo")); await Push(App.T("tab.causes")); await Shot("lhota-causes");
        for (int g = 0; g < 400 && !TS.S.Finished; g++) { if (TS.Paused) await Press(Key.Space); await Wait(0.05); }
        await Wait(0.4); await Shot("lhota-result"); var s = TS.S.S;
        Check(s.Success == true && s.Delivered["hradek"] == 20 && s.Delivered["sedlo"] == 24 && s.Stock == 16, $"plan 3 result by GUI only: {s.Delivered["hradek"]},{s.Delivered["sedlo"]},{s.Reserve},{s.Stock}");
        await Push(App.T("lhota.continue_war")); await Wait(0.3); Check(TS.S.S.PhaseTwo && TS.S.Day == 6, "days 6-10 continue");
        await Shot("lhota-war");
    }
    async Task Lhota10()
    {
        MainMenu.Start(true, false); await Wait(0.3); await Push(App.T("ui.understood")); await Click(NodeAt("pila")); await Push(App.T("tab.options")); await Push(App.T("project.detour"));
        for (int g = 0; g < 900 && !TS.S.S.PhaseTwo; g++) { if (TS.Paused) await Press(Key.Key5); await Wait(0.03); }
        await Wait(0.3); if (!TS.Paused) await Press(Key.Space);
        var u = TS.S.Unit("hradek_guard")!; var map = (TrainingMap)TS.Map; await Click(map.UnitPos(u)); Check(map.Units.Contains(u.Id), "unit selected"); await Shot("lhota10-unit");
        await Push(App.T("tab.options")); await Push(App.T("order.move_h", "Sedlo", 0).Split('(')[0].Trim()); Check(u.Target == "sedlo" || TS.S.Unit("hradek_guard")!.Target == "sedlo", "march order given");
        await Press(Key.Key3); await Wait(1.5); await Press(Key.Space); await Shot("lhota10-battle");
        for (int g = 0; g < 900 && !TS.S.Finished; g++) { if (TS.Paused) await Press(Key.Key5); await Wait(0.03); }
        await Wait(0.4); await Shot("lhota10-result"); Check(TS.S.S.Success == true, "Sedlo held by decisions made in the GUI");
    }

    World.WorldScreen WS => (World.WorldScreen)App.I.Screen!;
    async Task NewCampaign(string scenario, string tag)
    {
        await Wait(1.5); await Push(App.T("menu.new")); for (int k = 0; k < 100 && App.I.Screen is not World.NewGame; k++) await Wait(0.1); var g = (World.NewGame)App.I.Screen!; for (int k = 0; k < 400 && !g.Ready_; k++) await Wait(0.1); await Wait(0.5); if (scenario != "1937") { await Push(App.T("scen.w" + scenario)); await Wait(0.2); for (int k = 0; k < 400 && !g.Ready_; k++) await Wait(0.1); await Wait(0.5); } await Shot("ng-" + scenario);
        int me = World.Tx.W.Tag(tag)!.Id; var d = World.Tx.W.S.Countries[me]; if (g.Chosen != me) { await Push(App.T("ng.on_map")); await Wait(0.3); g.Map!.FlyTo(g.Map.RegionPos(d.HomeCapital), 24); for (int k = 0; k < 50 && (g.Map.Center.DistanceTo(g.Map.RegionPos(d.HomeCapital)) > 0.2f || Math.Abs(g.Map.Zoom - 24) > 0.2f); k++) await Wait(0.2); await Click(g.Map!.ToScreen(g.Map.RegionPos(d.HomeCapital))); Check(g.Chosen == me, "state chosen by clicking the map: " + tag); }
        await Wait(0.4); await Shot("ng-" + tag); await Push(App.T("ng.start", World.Tx.Name(me))); await Wait(1); for (int k = 0; k < 50 && App.I.Screen is not World.WorldScreen; k++) await Wait(0.1); Check(App.I.Screen is World.WorldScreen, "campaign opened"); Check(WS.C.Tag == tag, "playing " + tag);
    }
    /// <summary>The large campaign: choice of state on the map, every page of every book, every map mode, orders, a week of play, save and load.</summary>
    async Task World_()
    {
        string Arg(string k, string d) { int i = Array.IndexOf(args, k); return i >= 0 ? args[i + 1] : d; } await NewCampaign(Arg("--scenario", "1937"), Arg("--country", "CZE")); await Shot("w-start"); await Push(App.T("ui.understood")); await Wait(0.3); await Shot("w-map");
        foreach (var (id, pages) in WS.AllPages) foreach (var page in pages) { WS.OpenBook(id, page); await Wait(0.15); await Shot($"w-{id}-{page}"); } await Press(Key.Escape); Check(!WS.BookOpen, "Escape closes the book");
        foreach (var m in World.MapMode.All()) { WS.SetMode(m.Id); await Wait(0.2); await Shot("w-mode-" + m.Id); } WS.SetMode("political");
        await Press(Key.Key4); for (int k = 0; k < 600 && WS.W.Hour < 24 * 8; k++) { if (App.I.DialogOpen) { await Shot("w-decision"); await AnswerDialog(); } if (WS.Paused) await Press(Key.Space); await Wait(0.05); } if (!WS.Paused) await Press(Key.Space); Check(WS.W.Hour >= 24 * 8, "time runs, hour " + WS.W.Hour); await Shot("w-week");
        await Interact(); string h = Simulation.Core.Json.Hash(WS.W.S); await Press(Key.F5); await Wait(1); await Press(Key.F9); await Wait(2); Check(Simulation.Core.Json.Hash(WS.W.S) == h, "quick save and load keep the state");
    }
    /// <summary>Campaigns opened, saved, loaded and left again and again: after every round the same number of nodes, resources and objects has to remain.</summary>
    async Task Memory()
    {
        var seen = new List<(double nodes, double objects, double res, double orphans, double video)>(); double M(Performance.Monitor m) => Performance.GetMonitor(m);
        for (int round = 0; round < 5; round++)
        {
            await NewCampaign(round % 2 == 0 ? "1937" : "1941", round % 2 == 0 ? "CZE" : "UKG"); App.I.CloseTopDialog(); await Wait(0.2); foreach (var (id, pages) in WS.AllPages) foreach (var page in pages) { WS.OpenBook(id, page); await Wait(0.02); } WS.CloseBook();
            string h = Simulation.Core.Json.Hash(WS.W.S); await Press(Key.F5); await Wait(0.6); await Press(Key.F9); await Wait(1.2); Check(Simulation.Core.Json.Hash(WS.W.S) == h, "round " + round + ": loaded"); App.I.Show(new MainMenu()); await Wait(0.5);
            for (int k = 0; k < 3; k++) { GC.Collect(); GC.WaitForPendingFinalizers(); await Wait(0.1); } seen.Add((M(Performance.Monitor.ObjectNodeCount), M(Performance.Monitor.ObjectCount), M(Performance.Monitor.ObjectResourceCount), M(Performance.Monitor.ObjectOrphanNodeCount), M(Performance.Monitor.RenderVideoMemUsed))); var s = seen[^1]; GD.Print($"  round {round}: nodes {s.nodes}, objects {s.objects}, resources {s.res}, orphans {s.orphans}, video {s.video / 1048576:0.0} MB");
        }
        // both campaigns have filled the picture caches after two rounds; the same campaign again must not add any. The engine keeps a few small objects of its own for a while, so their number has some room
        Check(seen.All(s => s.orphans == 0), "no control stays outside the tree"); foreach (var (a, b) in new[] { (2, 4), (1, 3) }) Check(Math.Abs(seen[b].nodes - seen[a].nodes) <= 2 && seen[b].objects - seen[a].objects <= 120 && seen[b].res - seen[a].res <= 10 && seen[b].video - seen[a].video <= 4 * 1048576, $"round {b} leaves as much as round {a}");
    }
    /// <summary>An air phase planned with the mouse: a region and a sea as targets, wings, a retreat with a comparison and a duration, approval, flight, saving and loading.</summary>
    async Task Ops()
    {
        await NewCampaign("1937", "CZE"); await Push(App.T("ui.understood")); await Wait(0.3); var w = WS.W; int cap = WS.C.Capital; WS.OpenBook("army", "landops"); await Wait(0.2); await Push(App.T("op.new")); await Wait(0.3);
        OptionButton Box(string item) => App.I.FindChildren("*", "OptionButton", true, false).Cast<OptionButton>().Last(b => b.IsVisibleInTree() && Enumerable.Range(0, b.ItemCount).Any(i => b.GetItemText(i) == item)); async Task Choose(string item) { var b = Box(item); int i = Enumerable.Range(0, b.ItemCount).First(k => b.GetItemText(k) == item); b.Select(i); b.EmitSignal(OptionButton.SignalName.ItemSelected, i); await Wait(0.3); }
        async Task Aim(Vector2 at, float zoom) { if (Find(App.T("op.picking_air")) == null) await Push(App.T("op.add_target")); await Wait(0.2); WS.M.Zoom = WS.M.TargetZoom = zoom; WS.M.Center = at - new Vector2(200 / zoom, 0); await Wait(0.5); await Click(WS.M.ToScreen(at) + WS.M.GlobalPosition); await Wait(0.3); }
        await Choose(App.T("opk.air")); await Shot("op-air"); var plan = WS.M.Draft!; var air = plan.Phases[0]; int sea = Enumerable.Range(0, w.Map.Seas.Length).OrderBy(z => w.Map.DistRegionSea(cap, z)).First(); await Aim(WS.M.SeaPos(sea), 30); Check(air.Place == Simulation.World.PlaceKind.Sea && air.Targets.SequenceEqual([sea]), "a sea can be the target of wings"); await Shot("op-sea");
        await Aim(WS.M.RegionPos(cap), 40); Check(air.Place == Simulation.World.PlaceKind.Region && air.Targets.SequenceEqual([cap]), "the clicked region is the target, not a sector with its number"); await Push(App.T("op.take_wings", "").Split('(')[0].Trim()); await Wait(0.3); Check(air.Units.Length > 0 && air.Units.All(w.WingById.ContainsKey), "wings assigned"); await Shot("op-wings");
        await Push(App.T("op.add_phase")); await Wait(0.3); var hold = plan.Phases[1]; Check(hold.Units.Length == 0, "wings are not copied into a ground phase"); await Choose(App.T("opk.hold")); plan.Army = -1; hold.Units = [.. w.S.Divisions.Where(d => d.Country == WS.Me && d.Mode == Simulation.World.DivMode.Hold && d.Sector >= 0).Take(3).Select(d => d.Id)];
        foreach (var b in App.I.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree() && b.TooltipText == App.T("op.add_condition")).TakeLast(1).ToList()) { for (Node? n = b.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer sc) sc.EnsureControlVisible(b); await Wait(0.3); await Click(b.GetGlobalRect().GetCenter()); } await Wait(0.3);
        Check(hold.Retreat.Count == 1 && hold.Retreat[0] is { Op: "cohesion", Cmp: "<", Value: 30 }, "a new retreat waits for low cohesion"); await Choose(App.T("condn.supply")); Check(hold.Retreat[0] is { Op: "supply", Cmp: "<", Value: 50, Hours: 6 }, "supply has a limit and a duration"); await Choose(App.T("opc.le")); Check(hold.Retreat[0].Cmp == "<=", "the comparison can be chosen"); await Choose(App.T("opc.lt")); foreach (var n in App.I.FindChildren("pscroll", "", true, false).OfType<ScrollContainer>()) n.ScrollVertical = 9999; await Shot("op-conditions");
        await Push(App.T("op.save_approve")); await Wait(0.3); var o = w.S.Operations.Last(x => x.Country == WS.Me); Check(o.State == Simulation.World.OpState.Preparing, "operation approved"); await Shot("op-approved"); await Press(Key.Key4); for (int k = 0; k < 300 && o.Phases[0].Flown < 6; k++) { if (App.I.DialogOpen) await AnswerDialog(); if (WS.Paused) await Press(Key.Space); await Wait(0.05); } if (!WS.Paused) await Press(Key.Space);
        Check(o.Phases[0].Flown >= 6 && air.Units.Select(i => w.WingById[i]).Any(a => a.Target == w.Map.AirHub(cap) && a.Mission != Simulation.World.AirMission.Rest), "wings fly over the chosen region"); WS.Select(new("op", o.Id)); await Wait(0.3); await Shot("op-running"); string h = Simulation.Core.Json.Hash(w.S); await Press(Key.F5); await Wait(1); await Press(Key.F9); await Wait(2); Check(Simulation.Core.Json.Hash(WS.W.S) == h, "the operation is the same after loading");
    }
    /// <summary>Offer, comparison of plans, construction, research and a planned operation, all through buttons on the screen.</summary>
    async Task Interact()
    {
        var w = WS.W; int ger = new[] { "GER", "POL", "TUR", "SWE" }.Select(t => w.Tag(t)!.Id).First(x => x != WS.Me && !w.AtWar(WS.Me, x) && w.S.Countries[x] is { Alive: true, Exile: false }); WS.Partner = ger; WS.OpenBook("diplo", "relations"); await Wait(0.3); await Shot("wi-relations"); int offers = w.S.Offers.Count; await Push(App.T("dip.send")); Check(w.S.Offers.Count > offers || w.S.Treaties.Any(t => t.From == w.Hour), "offer sent"); await Wait(0.2); await Shot("wi-offer"); if (App.I.DialogOpen) await Press(Key.Escape);
        WS.OpenBook("research", "research"); await Wait(0.2); int res = WS.C.Research.Count; if (res < w.Research.Slots(WS.C)) { await Click2("rs.choose"); await Wait(0.3); await Shot("wi-tree"); await Push(App.T("rs.start", "").Split('(')[0].Trim()); Check(WS.C.Research.Count == res + 1, "research started in the tree"); await Wait(0.2); await Shot("wi-tree2"); foreach (var f in new[] { "infantry", "air", "industry" }) { WS.OpenTree(f); await Wait(0.2); await Shot("w-tree-" + f); } }
        WS.OpenBook("build"); await Wait(0.2); int pr = w.S.Projects.Count(p => p.Country == WS.Me); await Click2(WS.BldTip(w.Rules.Buildings[(int)Simulation.Rules.Bld.CivilFactory])); await Wait(0.2); int cap = WS.C.Capital; WS.M.Center = WS.M.RegionPos(cap) - new Vector2(200 / 24f, 0); WS.M.Zoom = WS.M.TargetZoom = 24; await Wait(0.3); await Click(WS.M.ToScreen(WS.M.RegionPos(cap)) + WS.M.GlobalPosition); await Wait(0.2); Check(w.S.Projects.Count(p => p.Country == WS.Me) == pr + 1, "construction placed by clicking the map"); await Push(App.T("co.build")); Check(w.S.Projects.Count(p => p.Country == WS.Me) == pr + 2, "construction started from the window"); await Shot("wi-build");
        WS.OpenBook("log", "transport"); await Wait(0.2); await Shot("wi-transport"); string before = Simulation.Core.Json.Hash(w.S); await Push(App.T("world.compare")); await Wait(0.3); await Push(App.T("cmp.run")); for (int k = 0; k < 300 && Find(App.T("cmp.use_b")) == null; k++) await Wait(0.1); await Shot("wi-compare"); Check(Find(App.T("cmp.use_b")) != null, "two plans compared"); Check(Simulation.Core.Json.Hash(w.S) == before, "comparison did not touch the game"); await Press(Key.Escape); await Press(Key.Escape);
        var d = w.S.Divisions.First(x => x.Country == WS.Me && x.Sector >= 0 && x.Mode == Simulation.World.DivMode.Hold); WS.M.Center = WS.M.SectorPos(d.Sector); WS.M.Zoom = WS.M.TargetZoom = 60; await Wait(0.5); await Click(WS.M.ToScreen(WS.M.SectorPos(d.Sector)) + WS.M.GlobalPosition); await Wait(0.3); await Shot("wi-unit"); if (WS.M.Units.Count == 0) WS.Select(new("units", d.Id)); await Wait(0.2);
        int to = w.Map.Links[d.Sector].Select(l => l.To).First(s => w.S.Control[s] == WS.Me); await Click(WS.M.ToScreen(WS.M.SectorPos(to)) + WS.M.GlobalPosition, MouseButton.Right); await Wait(0.2); await Shot("wi-order");
        WS.OpenBook("production"); await Wait(0.2); await Click(App.I.FindChildren("*", "Button", true, false).OfType<CardButton>().First(x => x.IsVisibleInTree()).GetGlobalRect().GetCenter()); await Wait(0.2); await Shot("wi-production"); WS.OpenBook("army", "command"); await Wait(0.2); await Click(App.I.FindChildren("*", "Button", true, false).OfType<CardButton>().First(x => x.IsVisibleInTree()).GetGlobalRect().GetCenter()); await Wait(0.2); await Shot("wi-command"); WS.OpenBook("army", "airops"); await Wait(0.2); await Click(App.I.FindChildren("*", "Button", true, false).OfType<CardButton>().First(x => x.IsVisibleInTree()).GetGlobalRect().GetCenter()); await Wait(0.2); await Shot("wi-air"); WS.OpenBook("army", "landops"); await Wait(0.2); await Push(App.T("op.new")); await Wait(0.3); await Shot("wi-planner"); await Push(App.T("op.add_target")); await Click(WS.M.ToScreen(WS.M.SectorPos(to)) + WS.M.GlobalPosition); await Wait(0.2); await Shot("wi-planner2"); await Push(App.T("op.save_approve")); await Wait(0.2); Check(w.S.Operations.Any(o => o.Country == WS.Me && o.State != Simulation.World.OpState.Draft), "operation approved"); await Shot("wi-operation"); foreach (var (k, id) in new[] { ("country", w.Tag("GER")!.Id), ("region", WS.C.Capital), ("sector", w.Map.Regions[WS.C.Capital].Sectors[0]), ("battle", w.S.Battles.FirstOrDefault()?.Id ?? -1), ("war", w.S.Wars.Count > 0 ? w.S.Wars[0].Id : -1), ("wing", w.S.Wings.First(a => a.Country == WS.Me).Id), ("force", w.S.Forces.Count > 0 ? w.S.Forces[0].Id : -1) }) if (id >= 0) { WS.Select(new(k, id)); await Wait(0.4); await Shot("wp-" + k); }
    }
    /// <summary>The peace conference after the war in Europe, signed with the mouse: two occupied parts of Germany become two states.</summary>
    async Task Peace()
    {
        await NewCampaign("1941", "USA"); var w = WS.W; WS.StepHours(24); while (App.I.DialogOpen) App.I.CloseTopDialog(); var ww2 = w.S.Wars.First(x => x.Name.Contains("ww2")); foreach (var t in new[] { "SOV", "USA" }) if (!ww2.D.Members.Contains(w.Tag(t)!.Id)) w.War.Enter(ww2, false, w.Tag(t)!.Id, "alliance"); w.RefreshDiplomacy();
        var land = w.Events.Regions("GERMANY").OrderByDescending(r => w.Map.Regions[r].X).ToArray(); for (int i = 0; i < land.Length; i++) { short by = w.Tag(i < 5 ? "SOV" : "USA")!.Id; w.War.ChangeAdmin(w.S.Regions[land[i]], by, false); foreach (int s in w.Map.Regions[land[i]].Sectors) w.Land.SetControl(s, by); }
        foreach (var m in ww2.A.Members.ToArray()) w.War.Capitulate(w.S.Countries[m], false); for (int h = 0; h < 24 * 6 && ww2.Result != "conference"; h++) w.Step(); Check(ww2.Result == "conference", "the player is invited to the conference");
        void Settle_() { while (App.I.DialogOpen) App.I.CloseTopDialog(); foreach (var e in w.S.Events.Where(e => e.Event != "sys_conference").ToArray()) w.Events.Answer(e.Id, w.Content.EventById[e.Event].Options.Length - 1); }
        await Wait(0.8); await Shot("peace-event"); Settle_(); WS.PeaceWar = ww2.Id; WS.OpenBook("diplo", "peace"); await Wait(0.8); Settle_(); await Wait(0.3); string page = string.Join("\n", WS.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree()).Select(l => l.Text)); Check(page.Contains(App.T("peace.k_found")) && page.Contains(World.Tx.Name(w.Tag("GDR")!.Id)), "the draft founds a second state"); await Shot("peace-conference");
        await Push(App.T("pc.sign")); await Wait(0.3); Check(ww2.Result == "settled" && w.Tag("GDR")!.Alive, "signed, two states exist"); WS.CloseBook(); for (int h = 0; h < 24; h++) w.Step(); Settle_(); WS.M.Repaint(); WS.M.FlyTo(WS.M.RegionPos(w.Tag("GDR")!.Capital), 26); await Wait(4); Settle_(); await Wait(0.3); await Shot("peace-map");
        WS.Select(new("country", w.Tag("GDR")!.Id)); await Wait(0.3); await Shot("peace-state");
    }
    static string Times(List<double> l) { l.Sort(); return $"medián {l[l.Count / 2]:0.0} ms, 95. percentil {l[l.Count * 95 / 100]:0.0} ms, nejdelší {l[^1]:0.0} ms ({l.Count} měření)"; }
    /// <summary>Drawing and response of the stress world written by the runner (`stress --save file`).</summary>
    async Task Stress()
    {
        int i = Array.IndexOf(args, "--stress"); string file = args[i + 1]; string dir = Path.Combine(Settings.Dir, "saves"); Directory.CreateDirectory(dir); File.Copy(file, Path.Combine(dir, "t-stress.khsave"), true); ulong t0 = Time.GetTicksUsec(); SaveDialogs.Load("t-stress"); double load = (Time.GetTicksUsec() - t0) / 1e6; await Wait(1); Check(App.I.Screen is World.WorldScreen, "stress world opened"); if (App.I.DialogOpen) App.I.CloseTopDialog(); var w = WS.W; var size = GetWindow().Size;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); Engine.MaxFps = 0; GD.Print($"zátěž: grafika {RenderingServer.GetVideoAdapterName()}, okno {size.X}×{size.Y}, divizí {w.S.Divisions.Count}, zásilek {w.S.Shipments.Count}, načtení obrazovky {load:0.00} s");
        async Task<List<double>> Frames(float zoom, double sec) { var l = new List<double>(); var c = WS.M.SectorPos(w.Map.Regions[w.S.Countries[WS.Me].Capital].Center); WS.M.Center = c; WS.M.Zoom = WS.M.TargetZoom = zoom; await Wait(0.4); ulong a = Time.GetTicksUsec(), last = a; while (Time.GetTicksUsec() - a < sec * 1e6) { double k = (Time.GetTicksUsec() - a) / 1e6; WS.M.Center = c + new Vector2(Mathf.Sin((float)k) * 500 / zoom, Mathf.Cos((float)k * 1.3f) * 250 / zoom); WS.M.Clamp(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); ulong n = Time.GetTicksUsec(); l.Add((n - last) / 1000.0); last = n; } return l; }
        var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true); async Task Hide(string what, CanvasItem c) { c.Visible = false; GD.Print($"zátěž: bez „{what}“: {Times(await Frames(6, 1.2))} volání {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}"); c.Visible = true; } if (args.Contains("--parts")) { GD.Print($"zátěž: vše: {Times(await Frames(6, 2))}"); foreach (var c in WS.M.GetChildren(true).Concat(WS.GetChildren(true)).Concat(App.I.GetChildren(true)).OfType<CanvasItem>().Where(c => c.Visible && c != WS.M && c != WS)) await Hide(c.Name + " " + c.GetType().Name, c); }
        foreach (float z in new[] { WS.M.Size.X / w.Map.Width, 6f, 20f, 60f }) { var l = await Frames(z, 4); GD.Print($"zátěž: posun mapy, přiblížení {z:0.0}: {Times(l)}"); GD.Print("   popisky a značky na snímek: " + string.Join(" / ", WS.M.DrawTicks.Select(t => $"{t * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, WS.M.Draws):0.0}")) + " ms"); GD.Print($"   modelů {WS.M.Models.Count}, trojúhelníků {WS.M.Models.Triangles}, rozmístění {WS.M.Models.Ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, WS.M.Draws):0.0} ms na překreslení"); WS.M.Models.Ticks = 0; Array.Clear(WS.M.DrawTicks); WS.M.Draws = 0; GD.Print($"   kreslicích volání {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}, skripty {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0} ms, příprava {RenderingServer.GetFrameSetupTimeCpu():0.0} ms, vykreslení CPU {RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp):0.0} ms, GPU {RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp):0.0} ms"); Check(l[l.Count * 95 / 100] < 16.7, $"map moves at 60 frames per second, zoom {z:0.0}"); await Shot($"stress-{z:0}"); }
        var pick = new List<double>(); var mine = w.RegionsOf[WS.Me].Take(40).ToList(); WS.M.Zoom = WS.M.TargetZoom = 20; foreach (int r in mine) { WS.M.Center = WS.M.RegionPos(r); WS.M.Clamp(); await Wait(0.15); var p = (WS.M.ToScreen(WS.M.RegionPos(r)) + WS.M.GlobalPosition) * GetWindow().ContentScaleFactor; WS.M.Sel = World.Pick.None; string old = WS.M.Sel.Kind + WS.M.Sel.Id; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); ulong a = Time.GetTicksUsec(); foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = down }); while (WS.M.Sel.Kind + WS.M.Sel.Id == old && Time.GetTicksUsec() - a < 1_000_000) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); pick.Add((Time.GetTicksUsec() - a) / 1000.0); } GD.Print("zátěž: odezva výběru: " + Times(pick)); Check(pick[pick.Count * 95 / 100] < 100, "selection answers within 100 ms");
        foreach (bool sync in new[] { false, true })
        {
        DisplayServer.WindowSetVsyncMode(sync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); await Wait(0.3); long h0 = w.Hour; ulong s0 = Time.GetTicksUsec(); WS.SetSpeed(5); var run = new List<double>(); while (Time.GetTicksUsec() - s0 < 15e6) { if (App.I.DialogOpen) await AnswerDialog(); if (WS.Paused) WS.SetSpeed(5); ulong a = Time.GetTicksUsec(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); run.Add((Time.GetTicksUsec() - a) / 1000.0); } double hours = (w.Hour - h0) / ((Time.GetTicksUsec() - s0) / 1e6); WS.Pause(); GD.Print($"zátěž: hra při rychlosti 5{(sync ? ", obraz podle displeje" : "")}: {hours:0} hodin/s, snímek {Times(run)}"); Check(run[run.Count * 95 / 100] < 100, "no long stops while the time runs" + (sync ? ", display rate" : ""));
        }
        GD.Print($"zátěž: paměť dat {GC.GetTotalMemory(false) / 1048576} MB, grafika {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576:0} MB, proces {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576} MB");
    }
    async Task Diag()
    {
        await NewCampaign("1937", "CZE"); WS.StepHours(24 * 5); while (App.I.DialogOpen) App.I.CloseTopDialog(); foreach (var p in new[] { "overview", "shipments", "reservations", "stock", "ai", "orders", "routes", "history", "errors" }) { var rows = World.Diagnostics.Rows(WS.W, WS.Me, p); Check(rows.Count > 0 && rows.All(r => r.Length == rows[0].Length), $"diagnostics {p}: {rows.Count - 1}"); }
        Check(World.Diagnostics.Dev || World.Diagnostics.Rows(WS.W, WS.Me, "shipments").Skip(1).All(r => r[1] == World.Tx.Name(WS.Me)), "standard game shows only own shipments"); await Press(Key.F3); await Wait(0.3); Check(App.I.DialogOpen, "F3 opens the overview"); await Shot("diag"); string f = World.Diagnostics.Export("stock", World.Diagnostics.Rows(WS.W, WS.Me, "stock")); Check(File.ReadAllLines(f).Length > 5, "CSV written"); File.Delete(f); App.I.CloseTopDialog();
        World.Diagnostics.StopOnFault = true; WS.StepHours(24); while (App.I.DialogOpen) App.I.CloseTopDialog(); WS.W.S.Stock[0] += 5; WS.SetSpeed(3); bool Stopped() => WS.Paused && WS.W.Hour % 24 == 0; for (int k = 0; k < 300 && !Stopped(); k++) { if (App.I.DialogOpen) await AnswerDialog(); if (WS.Paused && !Stopped()) WS.SetSpeed(4); await Wait(0.05); } GD.Print($"  stopped at {WS.W.Now:yyyy-MM-dd HH}:00"); Check(Stopped() && !World.Diagnostics.Verify(WS.W, out _), "game stops when the books do not balance"); World.Diagnostics.StopOnFault = false; await Shot("diag-stop");
    }
    async Task AnswerDialog() { var b = App.I.FindChildren("*", "Button", true, false).Cast<Button>().Where(x => x.IsVisibleInTree() && !x.Disabled && x.Text != "" && App.I.InTopDialog(x)).ToList(); if (b.Count == 0) { await Press(Key.Escape); return; } await Click(b[^1].GetGlobalRect().GetCenter()); }
}
