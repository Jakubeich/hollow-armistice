using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HollowArmistice.Client.UI;

/// <summary>Colours, theme and small factories. Every screen is built from these pieces.</summary>
public static class Ui
{
    /// <summary>Win = window, Deep = recessed, Plate = raised row, Lit = chosen row, Text and Soft = letters, Accent = bronze of icons and lines, Shade = outlines on the map, Paper and Pen = typed sheets.</summary>
    public static readonly Color Win = new("211F1C"), Deep = new("131211"), Plate = new("2D2B27"), Lit = new("41372A"), Text = new("ECE7DA"), Soft = new("A8A08F"), Accent = new("C8A469"), Red = new("DB5A42"), Water = new("16283A"), Gold = new("F0BE4B"),
        Shade = new("0B0C0D"), Paper = new("D3B782"), Pen = new("2B2117"), PenSoft = new("5E4B30"), Blue = new("7DB0DC"), Green = new("6FBF62"), Bar = new("5D9A52");
    public static Font Body, Bold, Title, Type;

    public static bool Safe => App.I.Settings.ColorMode is 1 or 2;
    public static Color Good => Safe ? new("6CB4F0") : Green;      // red-green safe alternatives
    public static Color Bad => Safe ? new("FF9A3C") : Red;
    public static int Fs(int s) => (int)Math.Round(s * App.I.Settings.TextScale);

    public static StyleBoxFlat Box(Color bg, Color? border = null, int bw = 0, int radius = 1, int pad = 8)
    {
        var b = new StyleBoxFlat { BgColor = bg, BorderColor = border ?? Colors.Transparent };
        b.SetBorderWidthAll(bw); b.SetCornerRadiusAll(radius); b.SetContentMarginAll(pad);
        return b;
    }

    public static Theme BuildTheme()
    {
        Body = ThemeDB.FallbackFont;                 // engine font: same metrics on every platform, full Czech set
        // created once: the map keeps laid out lines, which must not outlive their font
        Bold ??= new FontVariation { BaseFont = Body, VariationEmbolden = 0.6f };
        Type ??= new SystemFont { FontNames = ["American Typewriter", "Rockwell", "Courier New", "Noto Serif", "DejaVu Serif"], FontWeight = 500 };
        Title ??= new FontVariation { BaseFont = Type, SpacingGlyph = 1 };
        var t = new Theme { DefaultFont = Body, DefaultFontSize = Fs(13) };
        t.SetColor("font_color", "Label", Text); t.SetColor("font_shadow_color", "Label", new Color(0, 0, 0, 0.75f)); t.SetConstant("shadow_offset_x", "Label", 0); t.SetConstant("shadow_offset_y", "Label", 1);
        t.SetColor("default_color", "RichTextLabel", Text);
        foreach (var s in new[] { "normal_font_size", "bold_font_size", "italics_font_size" }) t.SetFontSize(s, "RichTextLabel", Fs(13));
        t.SetFont("bold_font", "RichTextLabel", Bold);
        foreach (var cls in new[] { "Button", "OptionButton", "MenuButton" })
        {
            foreach (var st in new[] { "normal", "hover", "pressed", "disabled" }) t.SetStylebox(st, cls, Skin.Btn("", st)); t.SetStylebox("hover_pressed", cls, Skin.Btn("", "pressed")); t.SetStylebox("focus", cls, Box(Colors.Transparent, new Color(Gold, 0.75f), 1, 1, 6));
            foreach (var x in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" }) t.SetColor(x, cls, Text); t.SetColor("font_disabled_color", cls, new Color(Text, 0.38f)); t.SetColor("icon_disabled_color", cls, new Color(1, 1, 1, 0.35f)); t.SetFontSize("font_size", cls, Fs(13));
        }
        t.SetStylebox("panel", "PanelContainer", Skin.Strip(10));
        t.SetStylebox("panel", "Panel", Skin.Strip(10));
        t.SetStylebox("panel", "TooltipPanel", Skin.Tooltip()); t.SetColor("font_color", "TooltipLabel", Text); t.SetFontSize("font_size", "TooltipLabel", Fs(13));
        t.SetStylebox("panel", "PopupMenu", Skin.Strip(6)); t.SetColor("font_color", "PopupMenu", Text); t.SetColor("font_hover_color", "PopupMenu", Gold); t.SetColor("font_disabled_color", "PopupMenu", new Color(Text, 0.35f)); t.SetStylebox("hover", "PopupMenu", Box(Lit, null, 0, 0, 2));
        t.SetStylebox("normal", "LineEdit", Skin.Slot(6)); t.SetStylebox("focus", "LineEdit", Box(Colors.Transparent, Gold, 1, 1, 6)); t.SetStylebox("read_only", "LineEdit", Skin.Slot(6));
        t.SetColor("font_color", "LineEdit", Text); t.SetColor("caret_color", "LineEdit", Gold); t.SetColor("font_placeholder_color", "LineEdit", new Color(Text, 0.4f)); t.SetColor("selection_color", "LineEdit", new Color(Accent, 0.45f));
        t.SetColor("font_color", "CheckBox", Text); foreach (var x in new[] { "font_hover_color", "font_hover_pressed_color" }) t.SetColor(x, "CheckBox", Gold); t.SetColor("font_pressed_color", "CheckBox", Text); t.SetColor("font_focus_color", "CheckBox", Text); t.SetFontSize("font_size", "CheckBox", Fs(13));
        foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" }) t.SetStylebox(st, "CheckBox", Box(Colors.Transparent, null, 0, 2, 3)); t.SetStylebox("focus", "CheckBox", Box(Colors.Transparent, new Color(Gold, 0.75f), 1, 1, 2));
        foreach (var on in new[] { true, false })
        {
            var tex = Skin.Tex(on ? "chk1" : "chk0", 20, 20, "<rect x=\"1\" y=\"1\" width=\"18\" height=\"18\" fill=\"#0c0b0a\" stroke=\"#6a6353\"/>" + (on ? "<path d=\"M5 10.5l3.5 4L15 5.5\" fill=\"none\" stroke=\"#e9c25a\" stroke-width=\"2.6\" stroke-linecap=\"round\"/>" : "")); foreach (var x in on ? new[] { "checked", "checked_disabled", "radio_checked" } : ["unchecked", "unchecked_disabled", "radio_unchecked"]) t.SetIcon(x, "CheckBox", tex);
        }
        foreach (var sb in new[] { "VScrollBar", "HScrollBar" }) { t.SetStylebox("scroll", sb, Box(new Color(0, 0, 0, 0.55f), null, 0, 1, 4)); t.SetStylebox("grabber", sb, Box(new("57503F"), new("7D725A"), 1, 1, 4)); t.SetStylebox("grabber_highlight", sb, Box(new("80714F"), new("B79A62"), 1, 1, 4)); t.SetStylebox("grabber_pressed", sb, Box(new("A08650"), Gold, 1, 1, 4)); }
        t.SetStylebox("slider", "HSlider", Box(new("0C0B0A"), new("48433A"), 1, 1, 3)); t.SetStylebox("grabber_area", "HSlider", Box(new("7A5E37"), new("48433A"), 1, 1, 3)); t.SetStylebox("grabber_area_highlight", "HSlider", Box(new("99753F"), new("48433A"), 1, 1, 3));
        var knob = Skin.Tex("knob", 14, 20, "<rect x=\"1\" y=\"1\" width=\"12\" height=\"18\" rx=\"1\" fill=\"url(#k)\" stroke=\"#0a0a09\"/><path d=\"M5 6v8M9 6v8\" stroke=\"#3a2f1f\"/>", 0, "<linearGradient id=\"k\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"#d9b77d\"/><stop offset=\"1\" stop-color=\"#7d6038\"/></linearGradient>"); foreach (var x in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(x, "HSlider", knob);
        t.SetStylebox("panel", "Tree", Skin.Slot(4)); t.SetStylebox("focus", "Tree", Box(Colors.Transparent, Gold, 1, 1, 4)); foreach (var x in new[] { "title_button_normal", "title_button_hover", "title_button_pressed" }) t.SetStylebox(x, "Tree", Box(Deep, null, 0, 0, 5));
        foreach (var x in new[] { "selected", "selected_focus", "hovered", "hovered_selected", "hovered_selected_focus", "cursor", "cursor_unfocused" }) t.SetStylebox(x, "Tree", Box(x.StartsWith("cursor") ? Colors.Transparent : Lit, null, 0, 0, 2)); foreach (var x in new[] { "font_color", "font_selected_color", "font_hovered_color", "font_hovered_selected_color", "title_button_color" }) t.SetColor(x, "Tree", Text); t.SetColor("guide_color", "Tree", new Color(Text, 0.12f)); t.SetFontSize("font_size", "Tree", Fs(13)); t.SetFontSize("title_button_font_size", "Tree", Fs(13)); t.SetConstant("item_margin", "Tree", 4);
        t.SetConstant("separation", "VBoxContainer", 5); t.SetConstant("separation", "HBoxContainer", 6); t.SetConstant("h_separation", "HFlowContainer", 4); t.SetConstant("v_separation", "HFlowContainer", 4); t.SetConstant("h_separation", "GridContainer", 5); t.SetConstant("v_separation", "GridContainer", 5);
        return t;
    }

    public static Label L(string text, int size = 13, Color? color = null, bool wrap = false, bool bold = false, bool serif = false)
    {
        var l = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", Fs(size));
        if (color != null) l.AddThemeColorOverride("font_color", color.Value);
        if (serif) l.AddThemeFontOverride("font", Title); else if (bold) l.AddThemeFontOverride("font", Bold);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; l.CustomMinimumSize = new(60, 0); }
        return l;
    }
    public static Label H1(string t) => L(t.ToUpper(), 17, Text, false, false, true);
    /// <summary>Bar above a section.</summary>
    public static Label H2(string t) { var l = L(t, 13, Text, false, true); l.AddThemeStyleboxOverride("normal", Skin.Header()); l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l; }
    /// <summary>Letters typed on a sheet of paper.</summary>
    public static Label Typed(string t, int size = 13, bool wrap = false, Color? c = null) { var l = L(t, size, c ?? Pen, wrap); l.AddThemeFontOverride("font", Type); l.AddThemeColorOverride("font_shadow_color", Colors.Transparent); return l; }
    public static Control TypedRow(string name, string value, Color? c = null, string tip = "") { var h = H(Typed(name, 12, true, PenSoft), Typed(value, 13, false, c)); return tip == "" ? h : h.Tip(tip); }
    public static PanelContainer Sheet(Control c, int pad = 12) { var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", Skin.Sheet(pad)); p.AddChild(c); return p; }

    public static Button B(string text, Action act, string tip = "", string icon = "", bool primary = false, bool enabled = true)
    {
        var b = new Button { Text = text, TooltipText = tip, Disabled = !enabled };
        if (icon != "") { b.Icon = Icons.Get(icon, 18, primary ? Text : null); b.AddThemeConstantOverride("h_separation", 6); }
        if (primary) b.Metal("green", 10, 6);
        b.Pressed += () => { App.I.Audio?.Play("click"); act(); };
        return b;
    }
    public static Button IconButton(string icon, string tip, Action act, int size = 24, bool toggle = false)
    {
        var b = new Button { Icon = Icons.Get(icon, size), TooltipText = tip, ToggleMode = toggle, CustomMinimumSize = new(size + 10, size + 8), IconAlignment = HorizontalAlignment.Center }; b.Metal("", 3, 3);
        b.Pressed += () => { App.I.Audio?.Play("click"); act(); };
        return b;
    }
    /// <summary>Bronze cross in the corner of a window.</summary>
    public static Button Close(Action act) { var b = IconButton("close", App.T("ui.close"), act, 14); b.CustomMinimumSize = new(26, 24); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; b.FocusMode = Control.FocusModeEnum.Click; return b; }
    /// <summary>Whole card works as one button; the content lies over it and lets the mouse through, except for its own controls.</summary>
    public static CardButton CardButton(Control content, Action act, string tip = "", bool on = false, StyleBox? face = null, int pad = 5)
    {
        var b = new CardButton { TooltipText = tip, Pad = pad }; b.Bare(on ? Skin.PlateLit(pad) : face ?? Skin.Plate(pad), Skin.PlateLit(pad)); b.AddChild(content); content.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize, pad); Pass(content); b.Inner = content; b.Pressed += () => { App.I.Audio?.Play("select"); act(); }; return b;
    }
    static void Pass(Node n) { if (n is Control c && c is not (BaseButton or Godot.Range or LineEdit)) c.MouseFilter = c.TooltipText != "" ? Control.MouseFilterEnum.Pass : Control.MouseFilterEnum.Ignore; foreach (var x in n.GetChildren()) Pass(x); }
    /// <summary>Small round "?" that keeps longer explanations out of the page.</summary>
    public static Control Help(string text) => Icon("help", 18, Soft).Tip(text);

    public static VBoxContainer V(params Control?[] c) => Fill(new VBoxContainer(), c);
    public static HBoxContainer H(params Control?[] c) => Fill(new HBoxContainer(), c);
    public static T Fill<T>(T box, params Control?[] c) where T : Control { foreach (var x in c) if (x != null) box.AddChild(x); return box; }
    public static T Expand<T>(this T c, bool v = false) where T : Control { c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; if (v) c.SizeFlagsVertical = Control.SizeFlags.ExpandFill; return c; }
    public static T Min<T>(this T c, float w, float h = 0) where T : Control { c.CustomMinimumSize = new(w, h); return c; }
    public static T Tip<T>(this T c, string t) where T : Control { c.TooltipText = t; c.MouseFilter = Control.MouseFilterEnum.Stop; return c; }
    /// <summary>Takes this control, or another one instead of it. The one that is not used is freed, because outside the tree nobody else would do it.</summary>
    public static Control Or(this Control c, bool instead, Func<Control> other) { if (!instead) return c; c.Free(); return other(); }
    public static Control Gap(float h = 6, float w = 0) => new Control { CustomMinimumSize = new(w, h), MouseFilter = Control.MouseFilterEnum.Ignore };
    public static Control Spacer() => new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
    public static ColorRect Line() => new ColorRect { Color = new Color(0, 0, 0, 0.6f), CustomMinimumSize = new(0, 1) };
    public static PanelContainer Card(Control c, Color? bg = null, int pad = 8) { var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", bg == Lit ? Skin.PlateLit(pad) : bg == Win ? Skin.Window(pad) : bg == Deep ? Skin.Slot(pad) : bg is { A: < 1 } ? Skin.Strip(pad) : Skin.Plate(pad)); p.AddChild(c); return p; }
    public static ScrollContainer Scroll(Control c) { var s = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true }; c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; s.AddChild(c); return s; }
    public static TextureRect Img(Texture2D t, int size) => new() { Texture = t, CustomMinimumSize = new(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
    public static TextureRect Icon(string n, int size = 18, Color? c = null) => Img(Icons.Get(n, size, c), size);

    /// <summary>Name on the left, value on the right.</summary>
    public static Control Row(string name, string value, Color? color = null, string tip = "")
    {
        var h = H(L(name, 13, Soft, true), L(value, 13, color, false, true));
        return tip == "" ? h : h.Tip(tip);
    }
    public static Control Meter(string name, double v, double max, Color? c = null, string text = "", string tip = "")
    {
        var m = new MeterBar { Value = max <= 0 ? 0 : v / max, Bar = c == null || c == Accent ? Ui.Bar : c == Good && !Safe ? Ui.Bar : c.Value, CustomMinimumSize = new(80, 9) }.Expand();
        var box = V(H(L(name, 13, Soft, true), L(text == "" ? $"{v:0}" : text, 13, null, false, true)), m);
        box.AddThemeConstantOverride("separation", 1);
        return tip == "" ? box : box.Tip(tip);
    }
    /// <summary>Colour of letters that is set again and again: a change of the theme lays the whole screen out anew, so equal colours are skipped.</summary>
    public static void Tint(Control c, Color color) { if (!c.HasThemeColorOverride("font_color") || c.GetThemeColor("font_color") != color) c.AddThemeColorOverride("font_color", color); }
    public static void Clear(Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }

    public static OptionButton Choice(IEnumerable<string> items, int selected, Action<int> act)
    {
        var o = new OptionButton(); foreach (var i in items) o.AddItem(i);
        if (o.ItemCount > 0) o.Selected = Math.Clamp(selected, 0, o.ItemCount - 1);
        o.ItemSelected += i => act((int)i); return o;
    }
    public static CheckBox Check(string text, bool on, Action<bool> act) { var c = new CheckBox { Text = text, ButtonPressed = on }; c.Toggled += v => act(v); return c; }
    public static HSlider Slider(double min, double max, double step, double val, Action<double> act) { var s = new HSlider { MinValue = min, MaxValue = max, Step = step, Value = val, CustomMinimumSize = new(140, 20) }.Expand(); s.ValueChanged += v => act(v); return s; }
}

public partial class MeterBar : Control
{
    public double Value; public Color Bar;
    public override void _Draw()
    {
        DrawRect(new(0, 0, Size.X, Size.Y), Ui.Shade); float w = (Size.X - 2) * (float)Math.Clamp(Value, 0, 1), h = Size.Y - 2;
        DrawRect(new(1, 1, w, h), Bar.Darkened(0.22f)); DrawRect(new(1, 1, w, h * 0.45f), Bar.Lightened(0.08f)); DrawRect(new(0, 0, Size.X, Size.Y), new("4A453A"), false, 1);
    }
}

/// <summary>Button that takes its size from the content laid over it.</summary>
public partial class CardButton : Button
{
    public Control? Inner; public int Pad = 5;
    /// <summary>A card of a given size, whatever is in it.</summary>
    public bool Fixed; Vector2 _floor;
    // the engine's own button ignores _GetMinimumSize, so the size of the content is written as the custom size
    public override void _Ready() { _floor = CustomMinimumSize; if (Inner == null || Fixed) return; Inner.MinimumSizeChanged += Fit; Fit(); }
    void Fit() { var need = _floor.Max(Inner!.GetCombinedMinimumSize() + new Vector2(Pad * 2, Pad * 2)); if (need != CustomMinimumSize) CustomMinimumSize = need; }
}

/// <summary>Sortable, scrollable table drawn by one control, so thousands of rows stay cheap.</summary>
public partial class DataTable : Control
{
    public sealed record Col(string Title, float Width, bool Right = false);
    public sealed class Row { public string[] Cells = []; public double[]? Sort; public Color? Color; public string? Icon; public Texture2D? Pic; public object? Tag; public string Tip = ""; }
    public List<Col> Cols = []; public List<Row> Rows = [];
    public Action<Row>? OnPick, OnOpen; public object? Selected;
    int _sort = -1; bool _desc; float _scroll; int _hover = -1;
    float RowH => Ui.Fs(13) + 13;
    public DataTable() { ClipContents = true; FocusMode = FocusModeEnum.Click; SizeFlagsHorizontal = SizeFlags.ExpandFill; SizeFlagsVertical = SizeFlags.ExpandFill; CustomMinimumSize = new(200, 120); }
    public DataTable Set(IEnumerable<Row> rows) { Rows = rows.ToList(); ApplySort(); _scroll = Mathf.Clamp(_scroll, 0, MaxScroll); QueueRedraw(); return this; }
    float MaxScroll => Math.Max(0, Rows.Count * RowH - (Size.Y - RowH));
    void ApplySort()
    {
        if (_sort < 0) return;
        Func<Row, double> num = r => r.Sort != null && _sort < r.Sort.Length ? r.Sort[_sort] : double.NaN;
        bool numeric = Rows.Count > 0 && !double.IsNaN(num(Rows[0]));
        Rows = (numeric ? (_desc ? Rows.OrderByDescending(num) : Rows.OrderBy(num)) : _desc ? Rows.OrderByDescending(r => r.Cells[_sort], Words.Order) : Rows.OrderBy(r => r.Cells[_sort], Words.Order)).ToList();
    }
    float Scale() { float s = Cols.Sum(c => c.Width); return s <= 0 ? 1 : Size.X / s; }
    public override void _Draw()
    {
        float k = Scale(), rh = RowH; int fs = Ui.Fs(13); float x, y;
        int first = (int)(_scroll / rh);
        for (int i = first; i < Rows.Count && (y = rh + i * rh - _scroll) < Size.Y; i++)
        {
            var r = Rows[i];
            bool on = r.Tag != null && Equals(r.Tag, Selected); DrawRect(new(0, y, Size.X, rh - 1), on ? Ui.Lit : i == _hover ? Ui.Lit.Darkened(0.2f) : i % 2 == 1 ? new("262420") : new("2B2925")); DrawRect(new(0, y, Size.X, 1), new("3D3A33")); if (on) DrawRect(new(0, y, 3, rh - 1), Ui.Accent);
            x = 0;
            for (int c = 0; c < Cols.Count && c < r.Cells.Length; c++)
            {
                float w = Cols[c].Width * k, off = 5;
                if (c == 0 && r.Pic != null) { DrawTextureRect(r.Pic, new(x + 4, y + 4, (rh - 8) * 1.5f, rh - 8), false); off += (rh - 8) * 1.5f + 5; }
                else if (c == 0 && r.Icon != null) { DrawTextureRect(Icons.Get(r.Icon, 18, r.Color), new(x + 4, y + (rh - 18) / 2, 18, 18), false); off += 23; }
                DrawString(Ui.Body, new(x + off, y + rh * 0.68f), r.Cells[c], Cols[c].Right ? HorizontalAlignment.Right : HorizontalAlignment.Left, w - off - 6, fs, r.Color ?? (Cols[c].Right ? new("F2D48A") : Ui.Text));
                x += w;
            }
        }
        DrawRect(new(0, 0, Size.X, rh), new("332B20")); DrawRect(new(0, 0, Size.X, 1), new("6B5736")); x = 0;
        for (int c = 0; c < Cols.Count; c++) { float w = Cols[c].Width * k; DrawString(Ui.Bold, new(x + 5, rh * 0.7f), Cols[c].Title + (_sort == c ? _desc ? " ▾" : " ▴" : ""), Cols[c].Right ? HorizontalAlignment.Right : HorizontalAlignment.Left, w - 11, Ui.Fs(12), new("D9C9A8")); x += w; }
        DrawLine(new(0, rh), new(Size.X, rh), Ui.Shade);
        if (MaxScroll > 0) { float vis = Size.Y - rh, len = Math.Max(20, vis * vis / (Rows.Count * rh)); DrawRect(new(Size.X - 5, rh + (vis - len) * _scroll / MaxScroll, 4, len), new("80714F")); }
        if (Rows.Count == 0) DrawString(Ui.Body, new(8, rh * 1.8f), App.T("ui.empty_list"), HorizontalAlignment.Left, -1, fs, Ui.Soft);
    }
    int RowAt(Vector2 p) { if (p.Y < RowH) return -1; int i = (int)((p.Y - RowH + _scroll) / RowH); return i >= 0 && i < Rows.Count ? i : -1; }
    public override string _GetTooltip(Vector2 p) { int i = RowAt(p); return i < 0 ? "" : Rows[i].Tip; }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { int h = RowAt(m.Position); if (h != _hover) { _hover = h; QueueRedraw(); } }
        else if (e is InputEventPanGesture g) { _scroll = Mathf.Clamp(_scroll + g.Delta.Y * 14, 0, MaxScroll); QueueRedraw(); AcceptEvent(); }
        else if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp) { _scroll = Mathf.Clamp(_scroll + (b.ButtonIndex == MouseButton.WheelDown ? 1 : -1) * RowH * 3 * Math.Max(0.3f, b.Factor), 0, MaxScroll); QueueRedraw(); AcceptEvent(); }
            else if (b.ButtonIndex == MouseButton.Left)
            {
                if (b.Position.Y < RowH) { float x = 0, k = Scale(); for (int c = 0; c < Cols.Count; c++) { x += Cols[c].Width * k; if (b.Position.X < x) { if (_sort == c) _desc = !_desc; else { _sort = c; _desc = false; } ApplySort(); QueueRedraw(); break; } } }
                else if (RowAt(b.Position) is var i and >= 0) { Selected = Rows[i].Tag; App.I.Audio?.Play("select"); if (b.DoubleClick && OnOpen != null) OnOpen(Rows[i]); else OnPick?.Invoke(Rows[i]); QueueRedraw(); }
                AcceptEvent();
            }
        }
        else if (e is InputEventKey { Pressed: true } key && Rows.Count > 0 && key.Keycode is Key.Down or Key.Up && e is InputEventKey k2)
        {
            int i = Math.Clamp(Rows.FindIndex(r => Equals(r.Tag, Selected)) + (k2.Keycode == Key.Down ? 1 : -1), 0, Rows.Count - 1);
            Selected = Rows[i].Tag; if (i * RowH < _scroll) _scroll = i * RowH; else if ((i + 2) * RowH - _scroll > Size.Y) _scroll = Math.Min(MaxScroll, (i + 2) * RowH - Size.Y);
            OnPick?.Invoke(Rows[i]); QueueRedraw(); AcceptEvent();
        }
    }
    public override void _Notification(int what) { if (what == NotificationMouseExit) { _hover = -1; QueueRedraw(); } if (what == NotificationResized) QueueRedraw(); }
}
