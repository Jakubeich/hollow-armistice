using System;
using System.Linq;
using Godot;
using HollowArmistice.Client.Training;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client;

public partial class MainMenu : Control
{
    public override void _Ready()
    {
        var bg = new MenuPicture(); bg.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(bg); var latest = App.I.Saves.List().FirstOrDefault(e => e.Problem == null);
        var logo = Ui.L(App.T("game.title"), 58, new("EFE3C4"), false, false, true); logo.HorizontalAlignment = HorizontalAlignment.Center; logo.AddThemeConstantOverride("outline_size", 14); logo.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.04f, 0.03f, 0.85f)); var sub = Ui.L(App.T("game.subtitle"), 15, new("D9C79C")); sub.HorizontalAlignment = HorizontalAlignment.Center; sub.AddThemeConstantOverride("outline_size", 6); sub.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.7f));
        var menu = Ui.V(); menu.AddThemeConstantOverride("separation", 4); int w = (int)(330 * Math.Max(1, App.I.Settings.TextScale * 0.9f));
        void Add(string key, string icon, Action a, bool primary = false, bool enabled = true) { var b = Ui.B(App.T(key), a, "", icon, primary, enabled); b.Alignment = HorizontalAlignment.Left; b.CustomMinimumSize = new(w, 38); b.AddThemeFontOverride("font", Ui.Title); b.AddThemeFontSizeOverride("font_size", Ui.Fs(16)); menu.AddChild(b); }
        Add("menu.continue", "play", () => SaveDialogs.Load(latest!.Slot), latest != null, latest != null);
        Add("menu.new", "globe", () => App.I.Show(new World.NewGame()), latest == null);
        Add("menu.load", "depot", SaveDialogs.OpenList);
        Add("menu.multiplayer", "ally", LobbyScreen.Open);
        Add("menu.tutorial", "book", () => Start(false, true));
        Add("menu.scenarios", "flag", Scenarios);
        Add("menu.settings", "gear", SettingsScreen.Open);
        var more = new GridContainer { Columns = 2 }; more.AddThemeConstantOverride("h_separation", 4); more.AddThemeConstantOverride("v_separation", 4); void Small(string key, string icon, Action a) { var b = Ui.B(App.T(key), a, "", icon); b.Alignment = HorizontalAlignment.Left; b.ClipText = true; b.TooltipText = App.T(key); b.AddThemeFontSizeOverride("font_size", Ui.Fs(12)); b.CustomMinimumSize = new(0, 28); more.AddChild(b.Expand()); }
        Small("menu.custom", "hammer", CustomScenarios.Open); Small("menu.mods", "gear", ModManager.Open); Small("menu.history", "history", HistoryOverview.Open); Small("menu.encyclopedia", "info", Encyclopedia.Open); Small("menu.about", "help", About); Small("menu.quit", "exile", () => GetTree().Quit()); menu.AddChild(Ui.Gap(2)); menu.AddChild(more);
        var panel = new PanelContainer(); panel.AddThemeStyleboxOverride("panel", Skin.Window(14)); panel.AddChild(menu); var col = Ui.V(logo, sub, Ui.Gap(18), panel); panel.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; col.SetAnchorsAndOffsetsPreset(LayoutPreset.Center); col.GrowHorizontal = GrowDirection.Both; col.GrowVertical = GrowDirection.Both; AddChild(col);
        var v = Ui.L(App.T("save.version", App.Version), 12, new("B9AB88")); v.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight); v.GrowHorizontal = GrowDirection.Begin; v.GrowVertical = GrowDirection.Begin; v.OffsetRight = -14; v.OffsetBottom = -10; AddChild(v);
    }
    public static void Start(bool phaseTwo, bool tutorial)
    {
        ShortGames.Start("lhota", null, phaseTwo, tutorial);
    }
    static void Scenarios()
    {
        Control Item(string key, string icon, Action a) => Ui.Card(Ui.H(Ui.Icon(icon, 34, Ui.Accent), Ui.V(Ui.H2(App.T(key)), Ui.L(App.T(key + ".d"), 14, null, true)).Expand(), Ui.B(App.T("ui.play"), () => { App.I.CloseTopDialog(); a(); }, "", "play", true)));
        App.I.Dialog(App.T("menu.scenarios"), Ui.Scroll(Ui.V(Item("scen.lhota5", "bridge", () => Start(false, false)), Item("scen.lhota10", "fort", () => Start(true, false)), Item("scen.islands", "ship", HollowArmistice.Client.Scenarios.IslandsScreen.Start), Item("scen.congress", "diplo", HollowArmistice.Client.Scenarios.CongressScreen.Start))), new(760, 520));
    }
    static void About() => App.I.Dialog(App.T("menu.about"), Ui.Scroll(Ui.L(App.T("about.text"), 14, null, true)), new(640, 420), (App.T("ui.close"), null, true));
}

/// <summary>Scene behind the menu: a frontier at dusk with a railway bridge and troops, rendered from the game's own 3D models. Searchlights and aircraft move over it.</summary>
public partial class MenuPicture : Control
{
    double _t; GradientTexture2D _beam = null!; Texture2D _scene = null!, _bomber = null!, _fighter = null!;
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; _scene = Renders.Full("menu.webp"); _bomber = Renders.Full("events/fly_bomber.webp"); _fighter = Renders.Full("events/fly_fighter.webp");
        _beam = new GradientTexture2D { Width = 4, Height = 256, FillFrom = new(0, 1), FillTo = new(0, 0), Gradient = new Gradient { Offsets = [0, 1], Colors = [new Color(1, 0.93f, 0.72f, 0.17f), new Color(1, 0.93f, 0.72f, 0)] } };
    }
    public override void _Process(double dt) { if (App.I.Settings.ReducedMotion && _t > 0) return; _t += App.I.Settings.ReducedMotion ? 20 : dt; QueueRedraw(); }
    public override void _Draw()
    {
        float w = Size.X, h = Size.Y, t = (float)_t; if (w < 2 || h < 2) return;
        // the camera breathes a little, so the picture does not stand still
        float grow = 0.018f, sway = App.I.Settings.ReducedMotion ? 0 : MathF.Sin(t * 0.09f) * grow; var frame = new Rect2(-w * (grow + sway), -h * grow, w * (1 + 2 * grow), h * (1 + 2 * grow)); World.EventPicture.DrawCover(this, _scene, frame, 0.6f);
        foreach (var (bx, a0, sp) in new[] { (0.70f, -0.35f, 0.11f), (0.80f, 0.3f, 0.083f), (0.57f, -0.1f, 0.14f) }) { float a = a0 + 0.22f * MathF.Sin(t * sp + bx * 9); var o = new Vector2(bx * w, h * 0.60f); Vector2 D(float q) => new Vector2(MathF.Sin(q), -MathF.Cos(q)) * h * 0.85f; DrawPolygon([o + new Vector2(-3, 0), o + D(a - 0.05f), o + D(a + 0.05f), o + new Vector2(3, 0)], [Colors.White], [new(0, 1), new(0, 0), new(1, 0), new(1, 1)], _beam); }
        for (int g = 0; g < 2; g++) for (int i = 0; i < 3; i++) { float px = Mathf.PosMod(t * (0.012f + 0.005f * g) + g * 0.45f, 1.3f) - 0.15f, k = (g == 0 ? 0.062f : 0.034f) * w; var at = new Vector2((px - i * 0.04f) * w, h * (0.10f + 0.10f * g + 0.03f * (i % 2 == 0 ? i : -i) + 0.004f * MathF.Sin(t * 0.7f + i * 2 + g))); DrawTextureRect(g == 0 ? _bomber : _fighter, new(at - new Vector2(k, k / 2) / 2, new(k, k / 2)), false, new Color(0.62f, 0.52f, 0.46f)); }
        DrawRect(new(0, 0, w, h), new Color(0.05f, 0.04f, 0.03f, 0.12f));
    }
}
