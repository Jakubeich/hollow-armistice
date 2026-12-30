using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>First steps in the large campaign. A lesson ends when the live game shows that the player did the thing.</summary>
public partial class Guide : PanelContainer
{
    readonly WorldScreen _s = null!; int _step; float _zoom; long _hour; readonly List<(string key, Func<bool> done)> _steps = []; string _mode = "", _order = ""; int _projects, _research;
    public Guide() { }
    public Guide(WorldScreen s)
    {
        _s = s; _zoom = s.M.Zoom; _hour = s.W.Hour; _mode = s.M.Mode.Id; _order = string.Join(",", s.C.Priority); _projects = Projects; _research = s.C.Research.Count;
        _steps = [("zoom", () => Math.Abs(_s.M.Zoom - _zoom) > 2), ("region", () => _s.M.Sel.Kind is "sector" or "region"), ("mode", () => _s.M.Mode.Id == "supply" || _s.M.Mode.Id == "capacity"), ("stocks", () => _s.PageId == "stocks"), ("build", () => Projects > _projects || _s.PageId == "construction"), ("research", () => _s.C.Research.Count > _research || _s.PageId == "research"), ("transport", () => _s.PageId == "transport" || string.Join(",", _s.C.Priority) != _order), ("promises", () => _s.PageId == "promises"), ("compare", () => App.I.DialogOpen && _compare), ("army", () => _s.PageId == "command" || _s.M.Units.Count > 0), ("time", () => _s.W.Hour >= _hour + 24), ("delegate", () => _s.PageId == "delegation")];
    }
    int Projects => _s.W.S.Projects.Count(p => p.Country == _s.Me); bool _compare => _steps[_step].key == "compare" && _s.Comparing;
    public static void Start(WorldScreen s) { foreach (var g in s.GetChildren().OfType<Guide>()) g.QueueFree(); s.AddChild(new Guide(s)); }
    public override void _Ready()
    {
        ZIndex = 25; AddThemeStyleboxOverride("panel", Skin.Window(12));  CustomMinimumSize = new(560, 0); Build();
    }
    void Build()
    {
        Ui.Clear(this); if (_step >= _steps.Count) { App.I.Toast(App.T("guide.done")); QueueFree(); return; } var k = _steps[_step].key; _zoom = _s.M.Zoom; _hour = _s.W.Hour;
        AddChild(Ui.V(Ui.H(Ui.Icon("book", 20, Ui.Gold), Ui.L(App.T("tut.head", _step + 1, _steps.Count, "@guide." + k + ".t"), 16, Ui.Accent, true, true), Ui.B(App.T("tut.skip"), () => { _step++; Build(); }), Ui.IconButton("close", App.T("tut.end"), QueueFree, 14)), Ui.L(App.T("guide." + k), 14, null, true))); ResetSize();
    }
    public override void _Process(double dt) { _s.Dock(this, 96); if (_step < _steps.Count && _steps[_step].done()) { App.I.Audio?.Play("success"); _step++; Build(); } }
}
