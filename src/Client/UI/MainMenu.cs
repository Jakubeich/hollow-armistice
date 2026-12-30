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

/// <summary>Painting behind the menu: a frontier at dusk with a railway bridge, searchlights and aircraft. Drawn by the game.</summary>
public partial class MenuPicture : Control
{
    double _t; GradientTexture2D _sky = null!, _beam = null!;
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; _sky = new GradientTexture2D { Width = 4, Height = 512, FillFrom = new(0, 0), FillTo = new(0, 1), Gradient = new Gradient { Offsets = [0, 0.35f, 0.58f, 0.7f, 1], Colors = [new("11161D"), new("2A3038"), new("6E5A41"), new("C08A4C"), new("3A2A1E")] } };
        _beam = new GradientTexture2D { Width = 4, Height = 256, FillFrom = new(0, 1), FillTo = new(0, 0), Gradient = new Gradient { Offsets = [0, 1], Colors = [new Color(1, 0.93f, 0.72f, 0.20f), new Color(1, 0.93f, 0.72f, 0)] } };
    }
    public override void _Process(double dt) { if (App.I.Settings.ReducedMotion && _t > 0) return; _t += App.I.Settings.ReducedMotion ? 20 : dt; QueueRedraw(); }
    static float N(float x, float p) => MathF.Sin(x * 3.1f + p) * 0.5f + MathF.Sin(x * 7.3f + p * 1.7f) * 0.3f + MathF.Sin(x * 17.9f + p * 2.3f) * 0.14f + MathF.Sin(x * 41f + p) * 0.05f;
    public override void _Draw()
    {
        float w = Size.X, h = Size.Y; float t = (float)_t; DrawTextureRect(_sky, new(0, 0, w, h * 1.02f), false);
        for (int k = 0; k < 26; k++) { float x = Mathf.PosMod(k * 0.137f + t * (0.0012f + 0.0004f * (k % 4)), 1.3f) - 0.15f, y = 0.10f + 0.40f * (k * 0.377f % 1), s = 0.06f + 0.05f * (k % 5); for (int j = 0; j < 5; j++) DrawSetTransformAndCircle(new((x + s * 0.35f * (j - 2)) * w, (y + 0.006f * MathF.Sin(j * 2 + k)) * h), new(s * w * 0.42f, s * h * (0.13f + 0.03f * (j % 2))), y < 0.32f ? new Color(0.08f, 0.09f, 0.11f, 0.17f) : new Color(0.9f, 0.62f, 0.34f, 0.075f)); } DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        foreach (var (bx, a0, sp) in new[] { (0.16f, -0.35f, 0.11f), (0.80f, 0.3f, 0.083f), (0.93f, -0.1f, 0.14f) }) { float a = a0 + 0.22f * MathF.Sin(t * sp + bx * 9); var o = new Vector2(bx * w, h * 0.78f); Vector2 D(float q) => new Vector2(MathF.Sin(q), -MathF.Cos(q)) * h * 0.95f; DrawPolygon([o + new Vector2(-4, 0), o + D(a - 0.055f), o + D(a + 0.055f), o + new Vector2(4, 0)], [Colors.White], [new(0, 1), new(0, 0), new(1, 0), new(1, 1)], _beam); }
        void Ridge(float y, float amp, float f, float p, Color c) { var l = new Vector2[74]; for (int i = 0; i <= 71; i++) { float x = i / 71f; l[i] = new(x * w, (y - amp * (0.5f + N(x * f, p))) * h); } l[72] = new(w, h + 2); l[73] = new(0, h + 2); DrawColoredPolygon(l, c); }
        Ridge(0.70f, 0.10f, 1.5f, 1, new("5B4735")); Ridge(0.75f, 0.09f, 2.1f, 4, new("3F3228")); for (int g = 0; g < 2; g++) for (int i = 0; i < 3 - g; i++) { float px = Mathf.PosMod(t * (0.012f + 0.004f * g) + g * 0.45f, 1.3f) - 0.15f; Plane(new((px - i * 0.035f) * w, h * (0.17f + 0.11f * g + 0.022f * (i % 2 == 0 ? i : -i))), 0.9f - 0.25f * g); }
        // town and bridge
        float b = h * 0.80f; var ink = new Color("1B1612"); var r = new Random(5); for (int i = 0; i < 46; i++) { float x = w * (0.62f + 0.40f * i / 46f), bw = w * (0.008f + 0.008f * r.NextSingle()), bh = h * (0.03f + 0.06f * r.NextSingle()); DrawRect(new(x, b - bh, bw, bh + h * 0.06f), new Color("261F19")); if (i % 4 == 0) DrawColoredPolygon([new(x, b - bh), new(x + bw / 2, b - bh - h * 0.035f), new(x + bw, b - bh)], new("261F19")); if (i % 9 == 5) { DrawRect(new(x, b - bh * 1.9f, bw * 0.5f, bh * 1.9f), new("261F19")); DrawColoredPolygon([new(x - 1, b - bh * 1.9f), new(x + bw * 0.25f, b - bh * 2.6f), new(x + bw * 0.5f + 1, b - bh * 1.9f)], new("261F19")); } if (r.NextSingle() < 0.55f) DrawRect(new(x + bw * 0.35f, b - bh * 0.6f, 3, 4), new Color(1, 0.76f, 0.36f, 0.85f)); }
        Ridge(0.86f, 0.05f, 2.6f, 2.2f, new("241C16")); float by = h * 0.79f, x0 = -10, x1 = w * 0.60f; DrawRect(new(x0, by, x1 - x0, h * 0.012f), ink); int spans = 4; for (int i = 0; i < spans; i++) { float a = x0 + (x1 - x0) * i / spans, l = (x1 - x0) / spans; var arc = new Vector2[17]; for (int k = 0; k <= 16; k++) arc[k] = new(a + l * k / 16, by - h * 0.075f * MathF.Sin(MathF.PI * k / 16)); DrawPolyline(arc, ink, 5, true); for (int k = 2; k < 16; k += 2) { DrawLine(arc[k], new(arc[k].X, by), ink, 2.2f, true); if (k > 2) DrawLine(arc[k], new(arc[k - 2].X, by), ink, 1.4f, true); } DrawColoredPolygon([new(a + l - 9, by), new(a + l + 9, by), new(a + l + 14, h), new(a + l - 14, h)], ink); }
        float tx = Mathf.PosMod(t * 0.018f, 1.5f) * w * 0.8f - w * 0.25f; for (int i = 0; i < 9; i++) { float cx = tx - i * 40; if (cx > x1 - 46 || cx < -60) continue; DrawRect(new(cx, by - (i == 0 ? 19 : 14), 37, i == 0 ? 17 : 12), ink); if (i == 0) { DrawRect(new(cx + 26, by - 27, 5, 10), ink); for (int k = 0; k < 7; k++) DrawCircle(new(cx + 26 - k * 13, by - 34 - k * 4.5f), 5 + k * 2.4f, new Color(0.75f, 0.68f, 0.58f, 0.20f - k * 0.025f)); } else if (i % 3 == 1) DrawRect(new(cx + 6, by - 11, 5, 4), new Color(1, 0.8f, 0.45f, 0.8f)); }
        Ridge(0.95f, 0.035f, 3.2f, 0.4f, new("120E0B")); for (int i = 0; i < 13; i++) Man(new(w * (0.70f + 0.022f * i), h * (0.955f - 0.012f * MathF.Sin(i * 0.5f))), h * 0.055f, i, t); for (int i = 0; i < 15; i++) { float x = w * (0.02f + 0.038f * i), y = h * 0.965f; DrawLine(new(x, y + 12), new(x + 4, y - 26), new("0C0907"), 4, true); for (int k = 0; k < 3; k++) if (i < 14) DrawPolyline([new(x + 2, y - 20 + k * 11), new(x + w * 0.019f, y - 16 + k * 11), new(x + w * 0.038f + 2, y - 20 + k * 11)], new("0C0907"), 1.4f, true); }
        DrawRect(new(0, 0, w, h), new Color(0.05f, 0.04f, 0.03f, 0.16f));
    }
    void DrawSetTransformAndCircle(Vector2 at, Vector2 radius, Color c) { DrawSetTransform(at, 0, radius / 32); DrawCircle(Vector2.Zero, 32, c); }
    void Plane(Vector2 c, float k) { var ink = new Color("16130F"); Vector2 P(float x, float y) => c + new Vector2(x, y) * k; DrawColoredPolygon([P(-26, -1), P(18, -4), P(26, 0), P(18, 4), P(-24, 3)], ink); DrawColoredPolygon([P(-4, 0), P(9, 0), P(1, 17), P(-6, 17)], ink); DrawColoredPolygon([P(-2, 0), P(8, 0), P(3, -11), P(-2, -11)], ink); DrawColoredPolygon([P(-26, 0), P(-18, 0), P(-24, -10), P(-29, -10)], ink); }
    void Man(Vector2 f, float s, int i, float t) { var c = new Color("0D0A08"); float g = App.I.Settings.ReducedMotion ? 0 : MathF.Sin(t * 2.2f + i * 1.1f) * s * 0.10f; DrawLine(f + new Vector2(-g, 0), f + new Vector2(0, -s * 0.45f), c, s * 0.11f, true); DrawLine(f + new Vector2(g, 0), f + new Vector2(0, -s * 0.45f), c, s * 0.11f, true); DrawColoredPolygon([f + new Vector2(-s * 0.15f, -s * 0.38f), f + new Vector2(s * 0.13f, -s * 0.38f), f + new Vector2(s * 0.10f, -s * 0.80f), f + new Vector2(-s * 0.10f, -s * 0.80f)], c); DrawRect(new(f + new Vector2(-s * 0.24f, -s * 0.76f), new(s * 0.14f, s * 0.24f)), c); DrawCircle(f + new Vector2(0, -s * 0.89f), s * 0.075f, c); DrawColoredPolygon([f + new Vector2(-s * 0.13f, -s * 0.90f), f + new Vector2(s * 0.13f, -s * 0.90f), f + new Vector2(s * 0.07f, -s * 1.0f), f + new Vector2(-s * 0.07f, -s * 1.0f)], c); DrawLine(f + new Vector2(s * 0.12f, -s * 0.5f), f + new Vector2(-s * 0.10f, -s * 1.22f), c, s * 0.045f, true); }
}
