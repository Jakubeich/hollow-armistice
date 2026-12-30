using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Client.Scenarios;

/// <summary>What the two short scenarios have in common: orders, the log, alerts and the closing report.</summary>
public abstract partial class ShortScreen : GameScreen
{
    protected abstract List<TrainingLogEntry> Entries { get; } protected abstract string Prefix { get; } public string Selected = ""; int _seen; bool _shown;
    public static string T(string k, params object[] a) => App.T(k, a);
    protected abstract Inspection ViewOf(string key); protected abstract Control ResultBody(); protected abstract bool Won { get; } protected abstract Control NewGame();
    public void Do(Command c) { var r = Sim.Submit(c); App.I.Toast(r); if (r.Ok) App.I.Audio?.Play("order"); MarkDirty(); Map.QueueRedraw(); }
    public void Select(string key) { Selected = key; App.I.Audio?.Play("select"); if (key == "") ClearSide(); else Inspect(ViewOf(key)); Map.QueueRedraw(); }
    protected override void OnSideClosed() { Selected = ""; Map.QueueRedraw(); }
    public override void _Ready() { base._Ready(); _seen = Entries.Count; _shown = Sim.Finished; if (Sim.Clock.Hour == 0) Callable.From(Briefing).CallDeferred(); }
    /// <summary>Numbers of the briefing come from the definition, so custom scenarios describe themselves correctly.</summary>
    protected abstract object[] BriefArgs(int line);
    void Briefing() => App.I.Dialog(T(Prefix + ".title"), Ui.Scroll(Ui.V(Ui.L(T(Prefix + ".brief1", BriefArgs(1)), 18, Ui.Text, true, false, true), Ui.Gap(), Ui.L(T(Prefix + ".brief2", BriefArgs(2)), 14, null, true), Ui.L(T(Prefix + ".brief3", BriefArgs(3)), 14, null, true), Ui.L(T(Prefix + ".brief4", BriefArgs(4)), 14, null, true))), new(660, 420), (T("ui.understood"), null, true));
    protected override void AfterStep()
    {
        foreach (var l in Entries.Skip(_seen)) if (l.Level >= 3) { App.I.Audio?.Play(l.Level >= 4 ? "critical" : "alert"); if (App.I.Settings.AutoPause.Contains("critical")) Pause(); } _seen = Entries.Count;
        if (Sim.Finished && !_shown) { _shown = true; Pause(); Callable.From(Result).CallDeferred(); }
    }
    protected override void OnRefresh()
    {
        Ui.Clear(Alerts); foreach (var l in Entries.Where(l => l.Level >= Math.Max(1, App.I.Settings.MinAlertLevel) && Sim.Clock.Hour - l.Hour < 30).TakeLast(4).Reverse()) Alerts.AddChild(AlertCard(l.Level, $"{Sim.Clock.At(l.Hour):d. M. HH}:00  {App.T(l.Text)}", l.Focus == "" ? null : () => Select(l.Focus)));
        if (Current != null && Selected != "" && Current.Key == Selected) Current = ViewOf(Selected);
    }
    protected Control LogList(Func<TrainingLogEntry, bool>? f = null) { var v = Ui.V(); foreach (var l in Entries.Where(f ?? (_ => true)).Reverse()) v.AddChild(Ui.L($"{Sim.Clock.At(l.Hour):d. M. HH}:00  {App.T(l.Text)}", 13, l.Level >= 3 ? Ui.Bad : null, true)); if (v.GetChildCount() == 0) v.AddChild(Ui.L(T("ui.nothing_yet"), 13, Ui.Soft)); return v; }
    protected Control Related(params (string icon, string text, string key)[] l) { var v = Ui.V(); foreach (var (i, t, k) in l) { var b = Ui.B(t, () => Select(k), "", i); b.Alignment = HorizontalAlignment.Left; v.AddChild(b); } return v; }
    public static Control Grid(int cols, IEnumerable<(string t, Color? c, bool bold)> cells) { var g = new GridContainer { Columns = cols }; g.AddThemeConstantOverride("h_separation", 14); foreach (var (t, c, b) in cells) g.AddChild(Ui.L(t, 13, c, false, b)); return g; }
    void Result()
    {
        App.I.Audio?.Play(Won ? "success" : "critical"); App.I.Dialog(T("lhota.result"), Ui.Scroll(ResultBody()), new(700, 520), (T("lhota.again"), () => { var g = (GameScreen)NewGame(); g.Custom = Custom; App.I.Show(g); }, !Won), (T("menu.to_main"), Leave, Won), (T("ui.close"), null, false));
    }
    protected void Save(string slot, bool auto, string kind, object state)
    {
        var h = SaveDialogs.Header(kind, kind, T(Prefix + ".title"), "", Sim.Clock.Now, this); if (auto) App.I.Saves.AutoSave(h, state); else App.I.Saves.Save(slot, h, state);
    }
}
