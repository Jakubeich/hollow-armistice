using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client;

/// <summary>Root of the client: owns services and the one visible screen.</summary>
public partial class App : Control
{
    public const string Version = "0.9.0";
    public static App I = null!;
    /// <summary>An automatic save that is still being written is finished before the program ends.</summary>
    public override void _ExitTree() { Saves?.Finish(); base._ExitTree(); Skin.Forget(); Icons.Forget(); Renders.Forget(); HollowArmistice.Client.Map.FigureModel.Forget(); HollowArmistice.Client.World.Flags.Forget(); }
    public Settings Settings = new();
    public DataFiles Data = null!;
    public Localizer Loc = null!;
    public SaveSystem Saves = null!;
    public AudioDirector? Audio;
    public Control? Screen;
    /// <summary>Connection of a shared game; null when playing alone.</summary>
    public INetGame? Net;
    WorldContent? _world;
    /// <summary>World data with the active mods, loaded on first use.</summary>
    public WorldContent World => _world ??= WorldLoader.Load(Data);
    public readonly TipLayer Tips = new();
    readonly Control _layer = new() { MouseFilter = MouseFilterEnum.Ignore };
    PanelContainer? _toast; double _toastTime;

    public static string T(string key, params object[] a) => I.Loc.T(key, a);
    public static string T(Msg m) => I.Loc.T(m);
    /// <summary>Text without diacritics, so that a search for "Plzen" finds Plzeň.</summary>
    public static string Plain(string s) => Words.Plain(s);
    public static bool En => I.Loc.Language == "en";

    bool _quitting;
    /// <summary>The only way out of the program. Sounds stop first; the mixer needs a moment to release them.</summary>
    public async void Quit(int code = 0) { if (_quitting) return; _quitting = true; Audio?.Close(); await ToSignal(GetTree().CreateTimer(0.15), SceneTreeTimer.SignalName.Timeout); GetTree().Quit(code); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Quit(); }

    public override void _Ready()
    {
        I = this; GetTree().AutoAcceptQuit = false;
        Settings = Settings.Load();
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--fresh")) Settings = new();
        try
        {
            string? near = OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://") : Path.GetDirectoryName(OS.GetExecutablePath());
            Data = new DataFiles(DataFiles.FindRoot(near));
            ReloadContent();
        }
        catch (ContentException) when (Settings.ActiveMods.Count > 0)
        {
            // A package broken since the last start must not keep the game from opening.
            Settings.ActiveMods = []; ReloadContent(); CallDeferred(MethodName.ToastKey, "mods.disabled");
        }
        catch (ContentException e)
        {
            AddChild(new Label { Text = "Chyba dat hry / Game data error:\n" + e.Message, Position = new(40, 40) });
            return;
        }
        string saveDir = Path.Combine(Settings.Dir, "saves");
        Saves = new SaveSystem(saveDir);
        SetAnchorsPreset(LayoutPreset.FullRect);
        _layer.SetAnchorsPreset(LayoutPreset.FullRect); _layer.ZIndex = 100;
        ApplySettings();
        AddChild(_layer); AddChild(Tips);
        // SOUND OFF: all music and sound effects are switched off for now. To bring them back, uncomment this line
        // and the other places marked SOUND OFF (SettingsScreen.cs, AutoTest.cs).
        // Audio = new AudioDirector(); AddChild(Audio);
        GetWindow().Title = T("game.title");
        GetWindow().MinSize = new(1100, 650);
        Show(new MainMenu());
        int i = Array.IndexOf(args, "--autotest");
        if (i >= 0) AddChild(new AutoTest(i + 1 < args.Length ? args[i + 1] : "menu", args));
    }

    /// <summary>Rereads localisation with the active mods.</summary>
    public void ReloadContent()
    {
        Data.ModDirs = ModDirectories();
        Loc = new Localizer(Data, Settings.Language); _world = null;
    }
    public string ModsRoot => Path.Combine(Path.GetDirectoryName(Data.Root)!, "mods");
    /// <summary>Packages added by the player live beside the settings, so that updating the game never touches them.</summary>
    public static string UserMods => Path.Combine(Settings.Dir, "mods");
    public List<ModInfo> Mods() => ModCatalog.Scan(ModsRoot, UserMods);
    public List<string> ModDirectories() { var all = Mods(); return Settings.ActiveMods.Select(id => all.Find(m => m.Id == id && m.Problem == "")?.Dir).OfType<string>().ToList(); }

    public void ApplySettings()
    {
        Loc.Language = Settings.Language; System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentCulture = Words.Numbers;
        Theme = Ui.BuildTheme();
        var w = GetWindow();
        float dpi = Math.Max(1, DisplayServer.ScreenGetScale(w.CurrentScreen));
        w.ContentScaleFactor = (float)Settings.UiScale * dpi;
        if (!OS.GetCmdlineUserArgs().Contains("--autotest")) w.Mode = Settings.Fullscreen ? Window.ModeEnum.Fullscreen : w.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : w.Mode;
        Audio?.ApplyVolumes();
    }

    public void Show(Control screen)
    {
        if (Net != null && screen is not (HollowArmistice.Client.World.WorldScreen or LobbyScreen)) { Net.Close(); Net = null; }
        while (DialogOpen) CloseTopDialog();
        if (Screen != null) { Screen.QueueFree(); RemoveChild(Screen); }
        Screen = screen;
        screen.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(screen); MoveChild(screen, 0);
        Audio?.SetMood(screen is MainMenu ? "menu" : "game"); Audio?.Silence();
    }

    /// <summary>Short confirmation or refusal in the lower middle of the window.</summary>
    public void Toast(string text, bool bad = false)
    {
        _toast?.QueueFree();
        _toast = Ui.Card(Ui.H(Ui.Icon(bad ? "warn" : "check", 20, bad ? Ui.Bad : Ui.Good), Ui.L(text, 14)), new Color(Ui.Win, 0.98f), 10);
        _toast.MouseFilter = MouseFilterEnum.Ignore;
        _layer.AddChild(_toast); _toastTime = bad ? 5 : 3;
        _toast.ResetSize();
        _toast.Position = new((Size.X - _toast.Size.X) / 2, Size.Y - 262);
        if (bad) Audio?.Play("deny");
    }
    void ToastKey(string key) => Toast(T(key), true);
    public void Toast(CommandResult r) { if (!r.Ok) Toast(T(r.Reason), true); else if (r.Reason.Key != "ok") Toast(T(r.Reason)); }

    public override void _Process(double dt) { Net?.Pump(); Tips.Tick(dt); if (_toast != null && (_toastTime -= dt) < 0) { _toast.QueueFree(); _toast = null; } }

    /// <summary>Modal window with a shaded background; returns the root so callers may close it.</summary>
    public Control Dialog(string title, Control body, Vector2 size, params (string text, Action? act, bool primary)[] buttons)
    {
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), MouseFilter = MouseFilterEnum.Stop };
        shade.SetAnchorsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer(); center.SetAnchorsPreset(LayoutPreset.FullRect);
        void Close() { Ui.Clear(shade); shade.QueueFree(); }
        var row = buttons.Length > 0 ? Ui.H(Ui.Spacer()) : null;
        foreach (var (text, act, primary) in buttons) { var b = Ui.B(text, () => { Close(); act?.Invoke(); }, "", "", primary); b.CustomMinimumSize = new(120, 32); row!.AddChild(b); }
        if (row != null) row.AddChild(Ui.Spacer());
        body.SizeFlagsVertical = SizeFlags.ExpandFill;
        var panel = new Win(title, Close, true, 12); panel.Body.AddChild(body); if (row != null) panel.Body.AddChild(row);
        panel.CustomMinimumSize = new(Math.Min(size.X, Size.X - 40), Math.Min(size.Y, Size.Y - 40));
        center.AddChild(panel); shade.AddChild(center); _layer.AddChild(shade);
        shade.SetMeta("dialog", true); shade.SetMeta("close", Callable.From(Close));
        return shade;
    }
    public Control? TopDialog => _layer.GetChildren().LastOrDefault(c => c.HasMeta("dialog") && !c.IsQueuedForDeletion()) as Control;
    public bool DialogOpen => _layer.GetChildren().Any(c => c.HasMeta("dialog") && !c.IsQueuedForDeletion());
    public bool InTopDialog(Node n) => _layer.GetChildren().LastOrDefault(c => c.HasMeta("dialog") && !c.IsQueuedForDeletion()) is { } d && d.IsAncestorOf(n);
    public void CloseTopDialog()
    {
        var d = _layer.GetChildren().LastOrDefault(c => c.HasMeta("dialog") && !c.IsQueuedForDeletion());
        if (d != null) ((Callable)d.GetMeta("close")).Call();
    }
    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape } && DialogOpen) { CloseTopDialog(); GetViewport().SetInputAsHandled(); }
    }
    /// <summary>Game shortcuts are off while the player types.</summary>
    public bool Typing => GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;
}

