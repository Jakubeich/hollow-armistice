using System;
using System.Text.RegularExpressions;
using Godot;

namespace HollowArmistice.Client.UI;

/// <summary>Explanations under the cursor. The first line is the heading, numbers are yellow, gains green, losses and obstacles red. It replaces the plain bubbles of the engine.</summary>
public partial class TipLayer : Control
{
    readonly PanelContainer _box = new(); readonly RichTextLabel _text = new(); double _still, _gone; Vector2 _at; string _shown = "";
    public TipLayer()
    {
        MouseFilter = MouseFilterEnum.Ignore; ZIndex = 200; SetAnchorsPreset(LayoutPreset.FullRect); _box.Visible = false; _box.MouseFilter = MouseFilterEnum.Ignore;
        _text.BbcodeEnabled = true; _text.FitContent = true; _text.ScrollActive = false; _text.AutowrapMode = TextServer.AutowrapMode.WordSmart; _text.MouseFilter = MouseFilterEnum.Ignore; _box.AddChild(_text); AddChild(_box);
    }
    public override void _Ready() => _box.AddThemeStyleboxOverride("panel", Skin.Tooltip());
    /// <summary>Text of the explanation that is on the screen, empty when there is none.</summary>
    public string Shown => _box.Visible ? _shown : "";

    public void Tick(double dt)
    {
        var p = GetGlobalMousePosition(); if (p.DistanceSquaredTo(_at) > 9) { _still = _box.Visible ? _still : 0; _at = p; } else _still += dt;
        string t = Input.IsMouseButtonPressed(MouseButton.Left) ? "" : Under(p); if (t == "" && _box.Visible && (_gone += dt) < 0.12 && !Input.IsMouseButtonPressed(MouseButton.Left)) return; if (t != "") _gone = 0; else { _box.Visible = false; _shown = ""; if (_still > 0.3) _still = 0; return; }
        if (_still < 0.22 && !_box.Visible) return;
        if (t != _shown) { _shown = t; float w = 0; foreach (var line in t.Split('\n')) w = Math.Max(w, Ui.Body.GetStringSize(line, HorizontalAlignment.Left, -1, Ui.Fs(14)).X + 6); _text.CustomMinimumSize = new(Math.Min(w, 400), 0); _text.Text = Colour(t); _box.ResetSize(); }
        _box.Visible = true; var v = GetViewportRect().Size; var s = _box.GetCombinedMinimumSize(); _box.Size = s; var q = p + new Vector2(16, 18); if (q.X + s.X > v.X - 4) q.X = Math.Max(4, p.X - s.X - 8); if (q.Y + s.Y > v.Y - 4) q.Y = Math.Max(4, p.Y - s.Y - 8); _box.Position = q;
    }
    string Under(Vector2 p) { var c = GetViewport().GuiGetHoveredControl(); while (c != null && c != this) { var t = c.GetTooltip(c.GetGlobalTransform().AffineInverse() * p); if (t != "") return t; if (c.MouseFilter == MouseFilterEnum.Stop) return ""; c = c.GetParent() as Control; } return ""; }

    /// <summary>The same coloured text for a window that stays open.</summary>
    public static RichTextLabel Rich(string t) => new() { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new(300, 0), Text = Colour(t), MouseFilter = MouseFilterEnum.Ignore };
    static readonly Regex Num = new(@"(?<![\p{L}\d])([+\-−]?\d[\d\s\u00A0\u202F.,]*\d|[+\-−]?\d)(\s?%)?", RegexOptions.Compiled);
    /// <summary>Marks numbers and signs in an ordinary text.</summary>
    public static string Colour(string t)
    {
        var lines = t.Replace("[", "[lb]").Split('\n'); string gold = Ui.Gold.ToHtml(false), good = Ui.Good.ToHtml(false), bad = Ui.Bad.ToHtml(false);
        for (int i = 0; i < lines.Length; i++) { bool head = i == 0 && lines.Length > 1; string x = lines[i]; if (x.TrimStart().StartsWith('✕')) { lines[i] = $"[color=#{bad}]{x}[/color]"; continue; } x = Num.Replace(x, m => $"[color=#{(m.Value[0] == '+' ? good : m.Value[0] is '-' or '−' ? bad : gold)}]{m.Value}[/color]"); lines[i] = head ? $"[b]{x}[/b]" : x; }
        return string.Join("\n", lines);
    }
}
