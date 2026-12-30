using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Leading troops with the mouse: the right button sends the chosen divisions, wings and ships, the tools of the battle plan draw lines and arrows. Every order goes through a command.</summary>
public partial class WorldScreen
{
    /// <summary>What a click on a plan does next.</summary>
    enum Touch { None, Assign, Edit, Delete }
    PlanKind? _draw; Touch _touch; int _editing = -1; bool _rail, _assist; public readonly HashSet<int> Wings = [], Ships = [];
    public Army? Chosen => C.Armies.Find(a => a.Id == M.Army);
    List<Division> Picked() { var l = new List<Division>(); foreach (int id in M.Units) if (W.DivById.TryGetValue(id, out var d) && d.Country == Me) l.Add(d); return l; }
    /// <summary>The army all chosen divisions belong to, or their group.</summary>
    void SyncArmy()
    {
        if (M.Units.Count == 0 && M.Army < 0 && Wings.Count == 0 && Ships.Count == 0 && M.Guarded.Count == 0 && !_ops.Visible && _generalsShown != "?") return; // no troops before or now
        var ids = Picked().Select(d => d.Army).Distinct().Where(a => a >= 0).ToList(); int now = M.Army; if (M.Units.Count == 0) { if (Chosen is { } e && W.Plans.UnitsOf(C, e).Count > 0) now = -1; }
        else if (ids.Count == 1) now = Chosen is { Group: true } g0 && C.Armies.Find(a => a.Id == ids[0])?.Parent == g0.Id && C.Armies.Count(a => a.Parent == g0.Id) == 1 ? g0.Id : ids[0]; else if (ids.Count > 1) { var up = ids.Select(i => C.Armies.Find(a => a.Id == i)?.Parent ?? -1).Distinct().ToList(); now = up.Count == 1 ? up[0] : -1; } else now = -1;
        if (M.Units.Count == 0 && Chosen is { } k && M.Sel.Kind == "army" && M.Sel.Id == k.Id) now = k.Id; if (now != M.Army) { M.Army = now; if (now < 0) StopTools(); } Guard(); BuildOps(); BuildGenerals();
    }
    /// <summary>Hatches what the chosen troops look after: regions guarded by an army, targets of wings, zones of a fleet.</summary>
    void Guard()
    {
        var g = new Dictionary<int, Color>(); int n = W.Map.SectorCount; if (Chosen is { } a) foreach (var p in a.Plans) if (p.Kind == PlanKind.Area) foreach (int r in p.Regions) g[r] = new Color(WorldMap.Vivid(new(a.Colour)), 0.85f);
        foreach (var w in MyWings()) if (w.Target >= 0 && Flies(w.Mission)) { var gold = new Color(0.95f, 0.8f, 0.35f, 0.75f); if (w.SeaTarget) g[n + w.Target] = gold; else foreach (int r in W.Map.AirZoneAt(w.Target).Regions) g[r] = gold; } foreach (var f in MyShips()) { if (FleetBy(f.Fleet) is { Zones.Length: > 0 } fl) foreach (int z in fl.Zones) g[n + z] = new(0.62f, 0.85f, 1f, 0.6f); else if (f.Target >= 0) g[n + f.Target] = new(0.62f, 0.85f, 1f, 0.6f); }
        if (g.Count == M.Guarded.Count && g.All(x => M.Guarded.TryGetValue(x.Key, out var c) && c == x.Value)) return; M.Guarded = g; M.Repaint();
    }

    // ------------------------------------------------------------- tools
    public void StartDraw(PlanKind k)
    {
        if (Observer) return; if (_draw == k) { StopTools(); return; } if (Chosen is not { } a) { App.I.Toast(T(M.Units.Count > 0 ? "plan.make_army" : "plan.choose_army"), true); return; } if (k == PlanKind.Offensive && !a.Plans.Any(Open(a))) { App.I.Toast(T(a.Plans.Any(p => p.Kind == PlanKind.Front) ? "plan.has_goal" : "plan.needs_front"), true); return; }
        StopTools(); _draw = k; M.Tool = k; M.Cursor = DrawHint; BuildOps(); M.QueueRedraw();
    }
    static Func<BattlePlan, bool> Open(Army a) => p => p.Kind is PlanKind.Front or PlanKind.Offensive && !a.Plans.Any(x => x.Kind == PlanKind.Offensive && x.From == p.Id);
    void SetTouch(Touch t) { bool same = _touch == t; StopTools(); if (!same) { _touch = t; M.Cursor = TouchHint; } BuildOps(); M.QueueRedraw(); }
    public void StopTools() { bool was = _draw != null || _touch != Touch.None || _rail || _assist; _draw = null; _touch = Touch.None; _editing = -1; _rail = _assist = false; M.Tool = null; M.Stroke.Clear(); M.StrokeFrom = -1; M.Cursor = null; if (was) { BuildOps(); M.QueueRedraw(); } }
    void Ways(bool rail) { bool on = rail ? _rail : _assist; StopTools(); if (!on) { if (rail) _rail = true; else _assist = true; M.Cursor = () => (T(rail ? "tool.rail" : "tool.assist"), T(rail ? "tool.rail_how" : "tool.assist_how"), false); } BuildOps(); M.QueueRedraw(); }
    (string, string, bool)? TouchHint() => (T("tool." + _touch), T(_editing >= 0 ? "tool.edit_draw" : "tool." + _touch + "_how"), false);
    (string, string, bool)? DrawHint()
    {
        if (_draw is not { } k) return null; int s = M.Hover, n = M.Units.Count > 0 && Chosen is { } a && M.Units.Count < W.Plans.UnitsOf(C, a).Count ? M.Units.Count : 0; string at = s < 0 ? "" : s < W.Map.SectorCount ? $"{Tx.Region(W.Map.SectorRegion[s])} · {Tx.Name(W.S.Control[s])} · {T("wx." + W.S.Regions[W.Map.SectorRegion[s]].Weather)}" : Tx.Sea(s - W.Map.SectorCount); string how = T(k is PlanKind.Invasion or PlanKind.Paradrop && M.StrokeFrom >= 0 ? $"tool.{k}_how2" : $"tool.{k}_how"); if (n > 0) how += "\n" + T("tool.selected", n); string bad = Trouble(k, s); return (T("planm." + k), (at == "" ? "" : at + "\n") + how + (bad == "" ? "" : "\n" + bad), bad != "");
    }
    /// <summary>Why the pointer is in a wrong place; empty when it is all right.</summary>
    string Trouble(PlanKind k, int s)
    {
        if (s < 0 || Chosen is not { } a) return ""; bool sea = s >= W.Map.SectorCount; bool ours = !sea && W.Pass(Me, W.S.Control[s]); int r = sea ? -1 : W.Map.SectorRegion[s]; return k switch
        {
            PlanKind.Front => NearBorder(s) < 0 ? T("plan.no_border") : "", PlanKind.Offensive => ours ? T("plan.enemy_land") : sea ? T("plan.enemy_land") : "", PlanKind.Fallback or PlanKind.Area => ours ? "" : T("plan.own_land"),
            PlanKind.Invasion => M.StrokeFrom < 0 ? r < 0 || !ours || W.Map.Regions[r].PortZone < 0 ? T("sea.no_port") : "" : sea ? "" : ours ? T("plan.enemy_land") : !W.Map.Coastal(s) ? T("sea.no_coast") : "", PlanKind.Paradrop => M.StrokeFrom < 0 ? r < 0 || !ours || W.S.Regions[r].B[(int)Bld.Airfield] == 0 ? T("air.no_field") : "" : ours || sea ? T("plan.enemy_land") : "", _ => "",
        };
    }
    /// <summary>Own sector on the border closest to the place, at most two steps away.</summary>
    int NearBorder(int s, int against = -1)
    {
        if ((uint)s >= W.Map.SectorCount) return -1; bool Edge(int x) => W.Pass(Me, W.S.Control[x]) && W.Map.Links[x].Any(l => l.Strait < 0 && !W.Pass(Me, W.S.Control[l.To]) && (against < 0 || W.S.Control[l.To] == against)); if (Edge(s)) return s; var ring = new List<int> { s }; var seen = new HashSet<int> { s }; for (int k = 0; k < 2; k++) { var next = new List<int>(); foreach (int x in ring) foreach (var l in W.Map.Links[x]) if (l.Strait < 0 && seen.Add(l.To)) next.Add(l.To); int hit = next.Where(Edge).OrderBy(x => W.Map.Dist(x, s)).FirstOrDefault(-1); if (hit >= 0) return hit; ring = next; } return -1;
    }
    /// <summary>State on the other side of the border: the one whose land lies under the pointer, otherwise the closest neighbour.</summary>
    int Across(int own, int pointed) { if ((uint)pointed < W.Map.SectorCount && !W.Pass(Me, W.S.Control[pointed])) return W.S.Control[pointed]; var p = M.ToWorld(M.Pointer); return W.Map.Links[own].Where(l => l.Strait < 0 && !W.Pass(Me, W.S.Control[l.To])).OrderBy(l => (M.SectorPos(l.To) - p).LengthSquared()).Select(l => (int)W.S.Control[l.To]).FirstOrDefault(-1); }
    CommandResult Plan(PlanKind k, int[] line, int from = -1, int against = -1, bool whole = false, int[]? regions = null)
    {
        var a = Chosen!; var u = Picked().Select(d => d.Id).ToArray(); var r = Do("plan", ("action", "add"), ("army", a.Id), ("kind", (int)k), ("against", against), ("from", from), ("line", line), ("regions", regions ?? []), ("whole", whole), ("units", u)); if (r.Ok) { M.Stroke.Clear(); if (k != PlanKind.Area) StopTools(); Guard(); BuildOps(); } return r;
    }

    /// <summary>Left click while a tool is chosen. True when the click belonged to the tool.</summary>
    bool ToolClick(Pick p)
    {
        if (p.Kind == "plan" && _draw == null && Pointed(p.Id) is { } f)
        {
            if (_touch == Touch.Delete) { Do("plan", ("action", "delete"), ("id", p.Id)); if (!M.Shift) StopTools(); Guard(); BuildOps(); return true; }
            if (_touch == Touch.Edit) { if (f.plan.Kind is PlanKind.Front or PlanKind.Offensive or PlanKind.Fallback) { _editing = p.Id; BuildOps(); } else App.I.Toast(T("tool.no_edit"), true); return true; }
            if (_touch == Touch.Assign || M.Ctrl) { Do("plan", ("action", "assign"), ("id", p.Id), ("units", M.Units)); StopTools(); return true; }
            if (M.Shift) { Do("plan", ("action", "run"), ("id", p.Id)); BuildOps(); return true; }
            if (M.Army != f.army.Id) SelectArmy(f.army, false); PlanCard(f.army, f.plan); return true;
        }
        if (_draw is not { } k || Chosen is not { } a) return _touch != Touch.None; int s = M.Mesh.At(M.ToWorld(M.Pointer)); if (s < 0) s = SectorOf(p); if (s < 0 || s >= W.Map.SectorCount) return true; int r = W.Map.SectorRegion[s]; switch (k)
        {
            case PlanKind.Front: { int own = NearBorder(s, W.Pass(Me, W.S.Control[s]) ? -1 : W.S.Control[s]); if (own < 0) App.I.Toast(T("plan.no_border"), true); else Plan(k, [own], -1, Across(own, s), true); break; }
            case PlanKind.Area: { var now = a.Plans.Find(x => x.Kind == PlanKind.Area); if (now == null) Plan(k, [], -1, -1, false, [r]); else { Do("plan", ("action", "regions"), ("id", now.Id), ("regions", now.Regions.Contains(r) ? now.Regions.Where(x => x != r) : now.Regions.Append(r))); Guard(); BuildOps(); } break; }
            case PlanKind.Invasion or PlanKind.Paradrop: { var bad = M.StrokeFrom < 0 ? Trouble(k, s) : ""; if (bad != "") App.I.Toast(bad, true); else if (M.StrokeFrom < 0) M.StrokeFrom = r; else Plan(k, [s], M.StrokeFrom); M.QueueRedraw(); break; }
            default: App.I.Toast(T($"tool.{k}_how"), true); break;
        }
        return true;
    }
    (Army army, BattlePlan plan)? Pointed(int id) => W.Plans.Find(C, id);

    // ------------------------------------------------------------- drawing with the right button
    Vector2 _pen;
    void Pen(Vector2 at, int phase)
    {
        if (_draw == null && _editing < 0) { if (phase == 0) { _pen = at; _panned = true; } else if (phase == 1) { M.Center -= (at - _pen) / M.Zoom; _pen = at; M.Clamp(); } return; }
        if (phase == 0) { M.Stroke.Clear(); _pen = at; Ink(at); return; } int n = Math.Max(1, (int)((at - _pen).Length() / 5)); var from = _pen; for (int i = 1; i <= n; i++) Ink(from.Lerp(at, i / (float)n)); _pen = at; if (phase == 2) Drawn();
    }
    bool _panned;
    void Ink(Vector2 p)
    {
        int s = M.Mesh.At(M.ToWorld(p)); if (s < 0 || s >= W.Map.SectorCount) return; var l = M.Stroke; if (l.Count > 0 && l[^1] == s) return; var k = _draw ?? Pointed(_editing)?.plan.Kind; bool ours = W.Pass(Me, W.S.Control[s]);
        if (k == PlanKind.Spearhead) { int back = l.IndexOf(s); if (back >= 0) { l.RemoveRange(back + 1, l.Count - back - 1); return; } if (l.Count > 0 && !W.Map.Links[l[^1]].Any(q => q.To == s && q.Strait < 0)) foreach (int x in Join(l[^1], s)) l.Add(x); else l.Add(s); return; }
        if (k == PlanKind.Front) { if (!ours) { foreach (var q in W.Map.Links[s]) if (q.Strait < 0 && W.Pass(Me, W.S.Control[q.To]) && !l.Contains(q.To)) l.Add(q.To); } else if (!l.Contains(s) && NearBorder(s) == s) l.Add(s); return; }
        if (k == PlanKind.Offensive ? !ours : ours) { if (!l.Contains(s)) l.Add(s); }
    }
    /// <summary>Shortest chain of neighbours between two sectors, without the first one.</summary>
    List<int> Join(int a, int b) { var from = new Dictionary<int, int> { [a] = a }; var q = new Queue<int>(); q.Enqueue(a); while (q.TryDequeue(out int s) && s != b && from.Count < 900) foreach (var l in W.Map.Links[s]) if (l.Strait < 0 && from.TryAdd(l.To, s)) q.Enqueue(l.To); var r = new List<int>(); if (!from.ContainsKey(b)) return r; for (int s = b; s != a; s = from[s]) r.Add(s); r.Reverse(); return r; }
    void Drawn()
    {
        var l = M.Stroke.ToArray(); if (_editing >= 0) { if (l.Length > 0 && Do("plan", ("action", "line"), ("id", _editing), ("line", l)).Ok) StopTools(); M.Stroke.Clear(); return; } if (_draw is not { } k || Chosen is not { } a) return; if (l.Length == 0) { App.I.Toast(T(k == PlanKind.Front ? "plan.no_border" : k == PlanKind.Fallback ? "plan.own_land" : "plan.enemy_land"), true); return; }
        switch (k)
        {
            case PlanKind.Front: { var foe = l.SelectMany(s => W.Map.Links[s]).Where(q => q.Strait < 0 && !W.Pass(Me, W.S.Control[q.To])).GroupBy(q => W.S.Control[q.To]).OrderByDescending(g => g.Count()).Select(g => (int)g.Key).FirstOrDefault(-1); Plan(k, l, -1, foe); break; }
            case PlanKind.Offensive: { var best = a.Plans.Where(Open(a)).OrderBy(p => p.Line.Min(s => l.Min(t => W.Map.Dist(s, t)))).First(); Plan(k, l, best.Id, best.Against); break; }
            case PlanKind.Spearhead: { var front = a.Plans.Where(p => p.Kind == PlanKind.Front).OrderBy(p => p.Line.Min(s => W.Map.Dist(s, l[0]))).FirstOrDefault(); Plan(k, l, front?.Id ?? -1); break; }
            case PlanKind.Area: { var now = a.Plans.Find(x => x.Kind == PlanKind.Area); var regs = l.Select(s => W.Map.SectorRegion[s]).Distinct().ToArray(); if (now == null) Plan(k, [], -1, -1, false, regs); else { Do("plan", ("action", "regions"), ("id", now.Id), ("regions", now.Regions.Union(regs))); Guard(); BuildOps(); } M.Stroke.Clear(); break; }
            case PlanKind.Fallback: Plan(k, l); break; default: M.Stroke.Clear(); break;
        }
        if (_draw != null) M.Stroke.Clear();
    }

    // ------------------------------------------------------------- right click
    void RightClick(Vector2 at)
    {
        if (Observer) { OrderMenu(M.PickAt(at), at); return; } var p = M.PickAt(at); int s = SectorOf(p); if (s < 0 && p.Kind != "sea") { int h = M.Mesh.At(M.ToWorld(at)); if (h >= 0 && h < W.Map.SectorCount) s = h; } int sea = p.Kind == "sea" ? p.Id : -1, r = s >= 0 ? W.Map.SectorRegion[s] : -1;
        if (_draw is PlanKind.Invasion or PlanKind.Paradrop && M.StrokeFrom >= 0) { if (s < 0) return; var bad = Trouble(_draw.Value, s); if (bad != "") App.I.Toast(bad, true); else Plan(_draw.Value, [s], M.StrokeFrom); return; }
        if (_draw != null || _touch != Touch.None) { StopTools(); return; } if (M.Alt) { OrderMenu(p, at); return; }
        if (p.Kind == "plan" && Pointed(p.Id) is { } f) { if (M.Ctrl) { M.Units = [.. W.Plans.UnitsOf(p.Id).Select(d => d.Id)]; if (M.Units.Count > 0) Select(new("army", f.army.Id)); return; } }
        if (Wings.Count > 0) { AimWings(p, r, sea); return; } if (Ships.Count > 0) { AimShips(p, r, sea); return; }
        var u = Picked(); if (u.Count == 0) { OrderMenu(p, at); return; } if (s < 0) { App.I.Toast(T("order.to_sea"), true); return; } Send(u, s, M.Shift, M.Ctrl || _assist);
    }
    /// <summary>Move, attack, support, rail or ship: the way that fits the place, as with one click of the right button.</summary>
    void Send(List<Division> u, int s, bool append, bool assist)
    {
        var ids = u.Select(d => d.Id).ToArray(); bool foe = W.AtWar(Me, W.S.Control[s]); int r = W.Map.SectorRegion[s]; if (assist) { Do("support", ("units", ids), ("sector", s)); return; } if (_rail) { Do("move", ("units", ids), ("sector", s), ("rail", true), ("fallback", true)); if (!append) StopTools(); return; } if (append) { Do("move", ("units", ids), ("sector", s), ("attack", foe), ("append", true)); return; }
        var first = u.Find(d => d.Sector >= 0 && d.Mode is not (DivMode.Sail or DivMode.Embark)); if (first != null && first.Sector != s && W.Land.FindPath(Me, first.Sector, s, foe).Length == 0 && W.Pass(Me, W.S.Control[s]) && W.Map.Regions[r].PortZone >= 0) { Do("embark", ("units", ids), ("region", r)); return; }
        if (first != null && first.Sector != s && foe && W.Land.FindPath(Me, first.Sector, s, true).Length == 0 && W.Map.Coastal(s)) { App.I.Toast(T("tool.use_invasion"), true); return; } Do("move", ("units", ids), ("sector", s), ("attack", foe));
    }

    // ------------------------------------------------------------- keys
    bool OrderKey(InputEventKey k)
    {
        if (Observer || k.AltPressed) return false; var st = App.I.Settings; bool Is(string a) => k.Keycode == st.KeyFor(a); bool shift = k.ShiftPressed, ctrl = k.CtrlPressed || k.MetaPressed;
        if (Wings.Count > 0) { AirMission? m = Is("ord_front") ? AirMission.Superiority : Is("ord_attack") ? AirMission.Defence : Is("ord_fallback") ? AirMission.GroundSupport : Is("ord_area") ? shift ? AirMission.LogisticsStrike : AirMission.StrategicBombing : Is("ord_rail") ? AirMission.PortStrike : Is("ord_exercise") ? AirMission.Training : Is("ord_hold") ? AirMission.Rest : null; if (m is { } x && !ctrl) { ToggleAir(x); return true; } if (Is("ord_merge")) { Do("wing_merge", ("units", Wings)); return true; } return false; }
        if (Ships.Count > 0) { NavalMission? m = Is("ord_front") ? NavalMission.Patrol : Is("ord_attack") ? NavalMission.Strike : Is("ord_fallback") ? NavalMission.Raid : Is("ord_area") ? NavalMission.Escort : Is("ord_rail") ? shift ? NavalMission.Sweep : NavalMission.Mines : Is("ord_exercise") ? NavalMission.Training : Is("ord_hold") ? NavalMission.Port : null; if (m is { } x && !ctrl) { SetNaval(x); return true; } if (Is("ord_merge")) { MergeShips(); return true; } return false; }
        if (shift && !ctrl && k.Keycode == Key.A && Chosen is { } all) { M.Units = [.. W.Plans.UnitsOf(C, all).Select(d => d.Id)]; Select(new("army", all.Id)); return true; } if (shift && !ctrl && k.Keycode == Key.S && M.Units.Count > 1) { Half(); return true; }
        if (M.Units.Count == 0 && Chosen == null) return false; if (ctrl) { if (Is("ord_hold")) { Do("plan", ("action", "assign"), ("id", -1), ("units", M.Units)); return true; } return false; }
        if (Is("ord_front")) StartDraw(PlanKind.Front); else if (Is("ord_attack")) StartDraw(shift ? PlanKind.Spearhead : PlanKind.Offensive); else if (Is("ord_fallback")) StartDraw(PlanKind.Fallback); else if (Is("ord_area")) StartDraw(PlanKind.Area);
        else if (Is("ord_exercise") && Chosen is { } a) { Do("army", ("action", "exercise"), ("id", a.Id), ("value", shift ? a.Exercise == 2 ? 0 : 2 : a.Exercise == 1 ? 0 : 1)); BuildOps(); } else if (Is("ord_hold")) Do("stop", ("units", M.Units)); else if (Is("ord_rail")) Ways(true); else if (Is("ord_merge")) Do("consolidate", ("units", M.Units)); else if (Is("ord_delete")) SetTouch(Touch.Delete); else return false; return true;
    }
    void Half() { var l = Picked().OrderBy(d => d.Id).ToList(); M.Units = [.. l.Take((l.Count + 1) / 2).Select(d => d.Id)]; Reselect(); }
    /// <summary>The same panel for a changed choice of divisions.</summary>
    void Reselect() { _forcesShown = _generalsShown = ""; SyncArmy(); if (M.Units.Count == 0 && Chosen == null) ClearSide(); else if (Chosen is { } a) Select(new("army", a.Id)); else if (M.Units.Count == 1) Select(new("unit", M.Units.First())); else Select(new("units", M.Units.Min())); }
}
