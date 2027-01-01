using System;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;

namespace HollowArmistice.Client;

public static class SettingsScreen
{
    static readonly double[] Scales = [0.8, 0.9, 1.0, 1.1, 1.25, 1.5, 1.75, 2.0];
    public static void Open() => Build(0);

    static void Build(int tab)
    {
        var s = App.I.Settings; var body = Ui.V();
        Control Row(string key, Control c) => Ui.H(Ui.L(App.T(key), 14).Min(300), c.Expand());
        void Reopen(int t) { s.Save(); App.I.ApplySettings(); App.I.CloseTopDialog(); Build(t); if (App.I.Screen is MainMenu) App.I.Show(new MainMenu()); }
        string[] tabs = ["set.view", "set.sound", "set.game", "set.keys"];
        var bar = Ui.H(); for (int i = 0; i < tabs.Length; i++) { if (i == 1) continue; /* SOUND OFF: delete this "if" to show the sound tab again */ int n = i; var tb = Ui.B(App.T(tabs[i]), () => { App.I.CloseTopDialog(); Build(n); }); if (n == tab) tb.Metal("copper", 10, 6); bar.AddChild(tb); }
        body.AddChild(bar); body.AddChild(Ui.Gap());
        switch (tab)
        {
            case 0:
                body.AddChild(Row("set.language", Ui.Choice(["Čeština", "English"], s.Language == "en" ? 1 : 0, i => { s.Language = i == 1 ? "en" : "cs"; Reopen(0); })));
                body.AddChild(Row("set.ui_scale", Ui.Choice(Scales.Select(x => $"{x * 100:0} %"), Array.FindIndex(Scales, x => Math.Abs(x - s.UiScale) < 0.01), i => { s.UiScale = Scales[i]; Reopen(0); })));
                body.AddChild(Row("set.text_scale", Ui.Choice(Scales.Take(6).Select(x => $"{x * 100:0} %"), Array.FindIndex(Scales, x => Math.Abs(x - s.TextScale) < 0.01), i => { s.TextScale = Scales[i]; Reopen(0); })));
                body.AddChild(Row("set.colors", Ui.Choice(new[] { "set.c0", "set.c1", "set.c2", "set.c3", "set.c4" }.Select(k => App.T(k)), s.ColorMode, i => { s.ColorMode = i; Reopen(0); })));
                body.AddChild(Row("set.marker", Ui.Slider(0.7, 1.8, 0.1, s.MarkerScale, v => { s.MarkerScale = v; s.Save(); })));
                body.AddChild(Row("set.fullscreen", Ui.Check("", s.Fullscreen, v => { s.Fullscreen = v; s.Save(); App.I.ApplySettings(); })));
                body.AddChild(Row("set.models", Ui.Check(App.T("set.models_note"), s.MapModels, v => { s.MapModels = v; s.Save(); })));
                body.AddChild(Row("set.motion", Ui.Check(App.T("set.motion_note"), s.ReducedMotion, v => { s.ReducedMotion = v; s.Save(); })));
                break;
            case 1:
                body.AddChild(Row("set.music", Ui.Slider(0, 1, 0.05, s.Music, v => { s.Music = v; s.Save(); App.I.Audio?.ApplyVolumes(); })));
                body.AddChild(Row("set.ambient", Ui.Slider(0, 1, 0.05, s.Ambient, v => { s.Ambient = v; s.Save(); App.I.Audio?.ApplyVolumes(); })));
                body.AddChild(Row("set.actions", Ui.Slider(0, 1, 0.05, s.Actions, v => { s.Actions = v; s.Save(); App.I.Audio?.ApplyVolumes(); App.I.Audio?.Play("order"); })));
                body.AddChild(Row("set.alerts", Ui.Slider(0, 1, 0.05, s.Alerts, v => { s.Alerts = v; s.Save(); App.I.Audio?.ApplyVolumes(); App.I.Audio?.Play("alert"); })));
                break;
            case 2:
                body.AddChild(Row("set.camera", Ui.Slider(0.3, 3, 0.1, s.CameraSpeed, v => { s.CameraSpeed = v; s.Save(); })));
                body.AddChild(Row("set.min_alert", Ui.Choice(new[] { "alert.0", "alert.1", "alert.2", "alert.3" }.Select(k => App.T(k)), s.MinAlertLevel, i => { s.MinAlertLevel = i; s.Save(); })));
                body.AddChild(Row("set.autosave", Ui.Choice(new[] { 0, 7, 30, 90 }.Select(d => d == 0 ? App.T("ui.never") : App.T("set.every_days", d)), Math.Max(0, Array.IndexOf([0, 7, 30, 90], s.AutosaveDays)), i => { s.AutosaveDays = new[] { 0, 7, 30, 90 }[i]; s.Save(); })));
                body.AddChild(Ui.H2(App.T("set.autopause")));
                foreach (var k in new[] { "decision", "critical", "war", "battle_end", "research", "build", "offer" }) body.AddChild(Ui.Check(App.T("autopause." + k), s.AutoPause.Contains(k), v => { if (v) s.AutoPause.Add(k); else s.AutoPause.RemoveAll(x => x == k); s.Save(); }));
                break;
            case 3:
                var grid = new GridContainer { Columns = 2 }; grid.AddThemeConstantOverride("h_separation", 24);
                foreach (var (a, _) in Settings.DefaultKeys)
                {
                    string act = a; var b = new KeyButton { Action = act }; grid.AddChild(Ui.H(Ui.L(App.T("key." + act), 14).Min(230), b.Min(130)));
                }
                body.AddChild(Ui.L(App.T("set.keys_note"), 13, Ui.Soft, true)); body.AddChild(grid); body.AddChild(Ui.B(App.T("set.keys_reset"), () => { s.Keys.Clear(); Reopen(3); }));
                break;
        }
        App.I.Dialog(App.T("menu.settings"), Ui.Scroll(body), new(760, 580), (App.T("ui.close"), null, true));
    }
}

/// <summary>Click, then press the new key.</summary>
public partial class KeyButton : Button
{
    public string Action = ""; bool _wait;
    public override void _Ready() { Refresh(); Pressed += () => { _wait = true; Text = App.T("set.press_key"); }; }
    void Refresh() => Text = OS.GetKeycodeString(App.I.Settings.KeyFor(Action));
    public override void _Input(InputEvent e)
    {
        if (!_wait || e is not InputEventKey { Pressed: true } k) return;
        _wait = false; GetViewport().SetInputAsHandled();
        var s = App.I.Settings;
        if (k.Keycode != Key.Escape)
        {
            var other = Settings.DefaultKeys.Select(d => d.action).FirstOrDefault(a => a != Action && s.KeyFor(a) == k.Keycode);
            if (other != null) App.I.Toast(App.T("set.key_taken", "@key." + other), true); else { s.Keys[Action] = k.Keycode.ToString(); s.Save(); }
        }
        Refresh();
    }
}
