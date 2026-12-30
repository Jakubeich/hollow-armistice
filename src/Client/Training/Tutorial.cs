using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;

namespace HollowArmistice.Client.Training;

/// <summary>Ten lessons. Each one is complete when the real game state says so, whichever way the player got there.</summary>
public partial class Tutorial : PanelContainer
{
    readonly TrainingScreen _s; int _step; float _zoom0; Vector2 _center0; string _first0 = ""; bool _compared;
    readonly List<(string key, Func<bool> done)> _steps;
    public int Step => _step;
    public Tutorial(TrainingScreen s)
    {
        _s = s;
        _steps =
        [
            ("move", () => _s.Map.Zoom != _zoom0 && _s.Map.Center.DistanceTo(_center0) > 1),
            ("select", () => _s.Selected.Length > 0),
            ("supply", () => _s.Selected == "node:sedlo"),
            ("bridge", () => _s.Selected == "conn:bridge" || _s.S.Day >= 3),
            ("build", () => _s.S.S.Project != null || _s.S.S.Completed.Count > 0 || _s.S.S.WaitingForMorning.Count > 0),
            ("priority", () => _s.S.S.First != _first0 || _s.S.S.Applied.Any(c => c.Type == "SetPriority")),
            ("time", () => _s.S.S.Days.Count >= 1),
            ("results", () => _s.S.S.Days.Count >= 3),
            ("cause", () => _s.TabIsCauses || _s.S.Finished),
            ("finish", () => _s.S.Finished),
        ];
    }
    public Tutorial() { _s = null!; _steps = []; }
    public override void _Ready()
    {
        _zoom0 = _s.Map.Zoom; _center0 = _s.Map.Center; _first0 = _s.S.S.First;
        AddThemeStyleboxOverride("panel", Skin.Window(12));
         CustomMinimumSize = new(560, 0);
        Build();
    }
    void Build()
    {
        Ui.Clear(this);
        if (_step >= _steps.Count) { QueueFree(); return; }
        var k = _steps[_step].key;
        AddChild(Ui.V(Ui.H(Ui.Icon("book", 20, Ui.Gold), Ui.L(App.T("tut.head", _step + 1, _steps.Count, "@tut." + k + ".t"), 16, Ui.Accent, true, true), Ui.B(App.T("tut.skip"), () => { _step++; Build(); }), Ui.IconButton("close", App.T("tut.end"), QueueFree, 14)), Ui.L(App.T("tut." + k), 14, null, true)));
        ResetSize();
    }
    public override void _Process(double dt) { _s.Dock(this, 10); if (_step < _steps.Count && _steps[_step].done()) { App.I.Audio?.Play("success"); _step++; Build(); } }
}
