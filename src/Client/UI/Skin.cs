using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace HollowArmistice.Client.UI;

/// <summary>Metal, paper and glass of the interface. Every surface is drawn by the game itself: a small vector picture, a little grain, cut into nine parts.</summary>
public static class Skin
{
    const string Ns = "xmlns=\"http://www.w3.org/2000/svg\"";
    static readonly Dictionary<string, ImageTexture> Made = [];
    /// <summary>Lets the pictures go when the program ends, so the engine finds nothing left over.</summary>
    public static void Forget() { foreach (var t in Made.Values) t.Dispose(); Made.Clear(); }
    static string G(string id, string top, string bottom, bool across = false) => $"<linearGradient id=\"{id}\" x1=\"0\" y1=\"0\" x2=\"{(across ? 1 : 0)}\" y2=\"{(across ? 0 : 1)}\"><stop offset=\"0\" stop-color=\"{top}\"/><stop offset=\"1\" stop-color=\"{bottom}\"/></linearGradient>";
    static string R(double x, double y, double w, double h, string fill, string stroke = "none", double sw = 1, double rx = 0) => string.Create(CultureInfo.InvariantCulture, $"<rect x=\"{x}\" y=\"{y}\" width=\"{w}\" height=\"{h}\" rx=\"{rx}\" fill=\"{fill}\" stroke=\"{stroke}\" stroke-width=\"{sw}\"/>");
    static string Rivet(double x, double y) => string.Create(CultureInfo.InvariantCulture, $"<circle cx=\"{x}\" cy=\"{y}\" r=\"2.6\" fill=\"#0c0b0a\"/><circle cx=\"{x}\" cy=\"{y - 0.3}\" r=\"1.9\" fill=\"#6d685c\"/><circle cx=\"{x - 0.5}\" cy=\"{y - 0.9}\" r=\"0.8\" fill=\"#a59d8b\"/>");

    /// <summary>Vector picture drawn at double density, with even grain so that large areas do not look like plastic.</summary>
    public static ImageTexture Tex(string key, int w, int h, string body, float grain = 0, string defs = "")
    {
        if (Made.TryGetValue(key, out var t)) return t; body = System.Text.RegularExpressions.Regex.Replace(body, "(fill|stroke)=\"#([0-9a-fA-F]{6})([0-9a-fA-F]{2})\"", m => $"{m.Groups[1]}=\"#{m.Groups[2]}\" {m.Groups[1]}-opacity=\"{(Convert.ToInt32(m.Groups[3].Value, 16) / 255.0).ToString("0.###", CultureInfo.InvariantCulture)}\""); var img = new Image(); img.LoadSvgFromString($"<svg {Ns} width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\"><defs>{defs}</defs>{body}</svg>", 2);
        if (grain > 0)
        {
            var r = new Random(1937); var d = img.GetData(); int row = img.GetWidth(); for (int i = 0; i + 3 < d.Length; i += 4) { if (d[i + 3] < 200) continue; int x = i / 4 % row, y = i / 4 / row; float n = ((float)r.NextDouble() - 0.5f + 0.35f * MathF.Sin(y * 1.7f + 3 * MathF.Sin(y * 0.31f))) * grain; for (int k = 0; k < 3; k++) d[i + k] = (byte)Math.Clamp(d[i + k] + n, 0, 255); }
            img = Image.CreateFromData(row, img.GetHeight(), false, img.GetFormat(), d);
        }
        t = ImageTexture.CreateFromImage(img); t.SetSizeOverride(new Vector2I(w, h)); return Made[key] = t;
    }
    static StyleBoxTexture Nine(ImageTexture t, int edge, int pad, bool tile = false, int padV = -1)
    {
        var b = new StyleBoxTexture { Texture = t }; b.SetTextureMarginAll(edge); b.SetContentMarginAll(pad); if (padV >= 0) b.ContentMarginTop = b.ContentMarginBottom = padV;
        if (tile) b.AxisStretchHorizontal = b.AxisStretchVertical = StyleBoxTexture.AxisStretchMode.TileFit; return b;
    }

    /// <summary>Main window: dark steel with a riveted frame.</summary>
    public static StyleBox Window(int pad = 10) => Nine(Tex("window", 96, 96, R(0, 0, 96, 96, "#070706") + R(1, 1, 94, 94, "url(#m)") + R(4, 4, 88, 88, "#0a0a09") + R(5, 5, 86, 86, "url(#b)") + "<path d=\"M1.5 94V1.5H94\" fill=\"none\" stroke=\"#6a655a\" stroke-width=\"1\"/><path d=\"M5.5 90V5.5H90\" fill=\"none\" stroke=\"#38352f\" stroke-width=\"1\"/>" + Corner(0, 0) + Corner(1, 0) + Corner(0, 1) + Corner(1, 1), 7, G("m", "#48453d", "#24221e") + G("b", "#262421", "#1c1b18")), 16, pad);
    static string Corner(int x, int y) { double cx = x == 0 ? 7 : 89, cy = y == 0 ? 7 : 89; return R(cx - 6, cy - 6, 12, 12, "#35322c", "#0a0a09", 1, 1) + Rivet(cx, cy); }
    /// <summary>Panel without rivets, for strips along the edges of the screen.</summary>
    public static StyleBox Strip(int pad = 6) => Nine(Tex("strip", 48, 48, R(0, 0, 48, 48, "#080807") + R(1, 1, 46, 46, "url(#b)") + "<path d=\"M1.5 46V1.5H46\" fill=\"none\" stroke=\"#4d4940\" stroke-width=\"1\"/>", 6, G("b", "#2c2a26", "#191816")), 6, pad);
    public static StyleBox TitleBar(int pad = 8) => Nine(Tex("title", 48, 40, R(0, 0, 48, 40, "#0a0a09") + R(1, 1, 46, 37, "url(#b)") + R(1, 1, 46, 1, "#5d584d") + R(1, 37, 46, 1, "#3c3831"), 5, G("b", "#3a372f", "#1e1c19")), 5, pad, false, 4);
    /// <summary>Bar above a section: warm on the left, fading into the window.</summary>
    public static StyleBox Header() => Nine(Tex("header", 64, 24, R(0, 0, 64, 24, "#0b0a09") + R(1, 1, 62, 22, "url(#b)") + R(1, 1, 62, 1, "url(#l)") + R(1, 1, 3, 22, "#b08a55"), 5, G("b", "#4b3a28", "#25221d", true) + G("l", "#8b6d45", "#3a352c", true)), 5, 8, false, 3);
    /// <summary>Recessed box behind numbers and lists.</summary>
    public static StyleBox Slot(int pad = 6) => Nine(Tex("slot", 32, 32, R(0, 0, 32, 32, "#080807") + R(1, 1, 30, 30, "#11100f") + R(1, 1, 30, 2, "#050505") + R(1, 30, 30, 1, "#3a372f"), 4, ""), 5, pad);
    /// <summary>Raised plate of one row or card.</summary>
    public static StyleBox Plate(int pad = 6) => Nine(Tex("plate", 40, 40, R(0, 0, 40, 40, "#0a0a09") + R(1, 1, 38, 38, "url(#b)") + R(1, 1, 38, 1, "#4a463d") + R(1, 38, 38, 1, "#1a1916"), 5, G("b", "#302e29", "#242320")), 5, pad);
    public static StyleBox PlateLit(int pad = 6) => Nine(Tex("platelit", 40, 40, R(0, 0, 40, 40, "#0a0a09") + R(1, 1, 38, 38, "url(#b)", "#b08a55", 1) + R(2, 2, 36, 1, "#8b6d45"), 5, G("b", "#4a3c2b", "#2f291f")), 5, pad);
    /// <summary>Green card: running research, known technology, working production.</summary>
    public static StyleBox Green(int pad = 6) => Nine(Tex("green", 40, 40, R(0, 0, 40, 40, "#0a0a09") + R(1, 1, 38, 38, "url(#b)", "#3f5a3c", 1) + R(2, 2, 36, 1, "#5d8157"), 5, G("b", "#31452f", "#1f2c1f")), 5, pad);
    /// <summary>Typed sheet of paper on the desk: statistics, descriptions, reports.</summary>
    public static StyleBox Sheet(int pad = 10) => Nine(Tex("sheet", 96, 96, R(0, 0, 96, 96, "#0d0b08") + R(2, 2, 92, 92, "url(#r)") + R(2, 2, 92, 92, "none", "#6d5531", 1), 9, "<radialGradient id=\"r\" cx=\"0.5\" cy=\"0.5\" r=\"0.75\"><stop offset=\"0\" stop-color=\"#dcc190\"/><stop offset=\"0.7\" stop-color=\"#cfb27e\"/><stop offset=\"1\" stop-color=\"#a88a58\"/></radialGradient>"), 30, pad);
    public static StyleBox Tooltip() => Nine(Tex("tip", 32, 32, R(0, 0, 32, 32, "#050505") + R(1, 1, 30, 30, "#0e0e0d", "#5c5445", 1)), 4, 9);

    static StyleBox Button(string key, string top, string bottom, string light, string edge, int pad, int padV) => Nine(Tex("btn" + key, 40, 32, R(0, 0, 40, 32, "#070706", "none", 0, 2) + R(1, 1, 38, 30, "url(#b)", edge, 1, 1) + R(2, 2, 36, 1, light) + "<path d=\"M3 4.5v3M37 4.5v3M3 24.5v3M37 24.5v3\" stroke=\"#00000088\" stroke-width=\"1\"/>", 4, G("b", top, bottom)), 6, pad, false, padV);
    public static StyleBox Btn(string kind, string state, int pad = 9, int padV = 5) => (kind, state) switch
    {
        (_, "disabled") => Button("off", "#23221f", "#1c1b19", "#2c2a26", "#2a2824", pad, padV),
        ("green", "hover") => Button("greenH", "#4f7a46", "#2f4d2c", "#86ad78", "#78a068", pad, padV), ("green", "pressed") => Button("greenP", "#253d23", "#33552f", "#31502d", "#78a068", pad, padV), ("green", _) => Button("green", "#3d6137", "#243b23", "#6b9160", "#4d6e45", pad, padV),
        ("copper", "hover") => Button("copperH", "#a4683f", "#6b3f27", "#d79a68", "#d29a66", pad, padV), ("copper", "pressed") => Button("copperP", "#5b3522", "#7f4d30", "#7b4b30", "#d29a66", pad, padV), ("copper", _) => Button("copper", "#875233", "#573320", "#b87d53", "#9a6841", pad, padV),
        ("red", "hover") => Button("redH", "#91402f", "#5c241b", "#c8705a", "#c46a55", pad, padV), ("red", "pressed") => Button("redP", "#4c1f18", "#6d2e22", "#6b2d22", "#c46a55", pad, padV), ("red", _) => Button("red", "#6f2f23", "#451b14", "#a45443", "#82412f", pad, padV),
        (_, "hover") => Button("H", "#56524a", "#36332d", "#8d8676", "#a78a5b", pad, padV), (_, "pressed") => Button("P", "#2a261f", "#4a3d2a", "#3a3124", "#c39a60", pad, padV), _ => Button("", "#403d36", "#292723", "#5f5a4f", "#3b3831", pad, padV),
    };
    /// <summary>Tab above a page; the open one is lit.</summary>
    public static StyleBox Tab(bool on, bool hover = false) => on ? Btn("copper", "", 9, 4) : Btn("", hover ? "hover" : "", 9, 4);

    /// <summary>Gives a button one of the metals: "", "green", "copper", "red".</summary>
    public static T Metal<T>(this T b, string kind, int pad = 9, int padV = 5) where T : Button
    {
        string sig = $"{kind}|{pad}|{padV}"; if (b.HasMeta("metal") && b.GetMeta("metal").AsString() == sig) return b; b.SetMeta("metal", sig); // the clock calls this in every frame
        foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) b.AddThemeStyleboxOverride(s, Btn(kind, s, pad, padV)); b.AddThemeStyleboxOverride("hover_pressed", Btn(kind, "pressed", pad, padV)); return b;
    }
    /// <summary>Button that is only its content: rows, cards and round emblems.</summary>
    public static T Bare<T>(this T b, StyleBox normal, StyleBox? hover = null, StyleBox? down = null) where T : Button
    {
        if (b.HasMeta("metal")) b.RemoveMeta("metal"); b.AddThemeStyleboxOverride("normal", normal); b.AddThemeStyleboxOverride("disabled", normal); b.AddThemeStyleboxOverride("hover", hover ?? normal); b.AddThemeStyleboxOverride("pressed", down ?? hover ?? normal); b.AddThemeStyleboxOverride("hover_pressed", down ?? hover ?? normal); return b;
    }
    public static readonly StyleBoxEmpty None = new();
}

/// <summary>Window in the manner of a control desk: title plate, optional tabs, frame with rivets. The content is a column below the title.</summary>
public partial class Win : PanelContainer
{
    public readonly VBoxContainer Body = new(); public readonly HBoxContainer Head = new(); readonly Label _title;
    public string Caption { get => _title.Text; set => _title.Text = value.ToUpper(); }
    public Win() : this("", null) { }
    public Win(string title, Action? close, bool centred = false, int pad = 9)
    {
        AddThemeStyleboxOverride("panel", Skin.Window(pad)); _title = Ui.L("", 16, Ui.Text, false, false, true); _title.ClipText = true; _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; _title.HorizontalAlignment = centred ? HorizontalAlignment.Center : HorizontalAlignment.Left; _title.Expand(); Caption = title;
        var bar = new PanelContainer(); bar.AddThemeStyleboxOverride("panel", Skin.TitleBar()); Head.AddThemeConstantOverride("separation", 5); Head.AddChild(_title); bar.AddChild(Head); if (close != null) Head.AddChild(Ui.Close(close));
        Body.AddThemeConstantOverride("separation", 6); Body.Expand(true); var v = Ui.V(bar, Body); v.AddThemeConstantOverride("separation", 7); AddChild(v);
    }
    /// <summary>Picture before the title.</summary>
    public void Lead(Control c) { Head.AddChild(c); Head.MoveChild(c, 0); }
    /// <summary>Puts a control between the title and the cross.</summary>
    public void Tool(Control c) { Head.AddChild(c); Head.MoveChild(c, Math.Max(1, Head.GetChildCount() - 2)); }
}
