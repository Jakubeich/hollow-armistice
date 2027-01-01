using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Navy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Air bases with their wings and fleets with their task forces: lists on the left, missions in the bar at the bottom, targets with the right button.</summary>
public partial class WorldScreen
{
    readonly HashSet<AirMission> _air = []; NavalMission _sea = NavalMission.Patrol;
    static readonly Good[] PlaneGoods = [Good.Fighters, Good.Bombers, Good.NavalPlanes, Good.TransportPlanes, Good.ReconPlanes];
    List<AirWing> MyWings() => [.. Wings.Select(i => W.WingById.GetValueOrDefault(i)).Where(a => a != null && a.Country == Me).Select(a => a!)];
    List<TaskForce> MyShips() => [.. Ships.Select(i => W.ForceById.GetValueOrDefault(i)).Where(f => f != null && f.Country == Me).Select(f => f!)];
    static Button Tool_(string icon, string tip, Action a, bool ok = true, bool lit = false) { var b = Ui.IconButton(icon, tip, a, 16).On(ok); b.CustomMinimumSize = new(26, 24); b.FocusMode = FocusModeEnum.None; if (lit) b.Metal("copper", 2, 2); return b; }
    static Control Middle(params Control?[] c) { var h = Gap_(Ui.H(c), 2); h.Alignment = BoxContainer.AlignmentMode.Center; return h; }

    // ============================================================= air bases
    public void SelectBase(int region, params int[] wings)
    {
        M.Units.Clear(); Ships.Clear(); Wings.Clear(); foreach (int i in wings) Wings.Add(i); if (wings.Length == 0) { var here = W.S.Wings.Where(a => a.Country == Me && a.Base == region).ToList(); if (here.Count == 1) Wings.Add(here[0].Id); } SyncAir(); Select(new("airbase", region));
    }
    /// <summary>Missions of the chosen wings are shown as pressed.</summary>
    void SyncAir() { _air.Clear(); if (MyWings().FirstOrDefault() is { } a) foreach (var m in Enum.GetValues<AirMission>()) if ((a.Set >> (int)m & 1) != 0 || a.Set == 0 && a.Mission == m && Flies(m)) _air.Add(m); _opsShown = "?"; Guard(); }
    static bool Flies(AirMission m) => m is not (AirMission.Rest or AirMission.Training or AirMission.Transfer);
    bool CanFly(AirWing a, AirMission m) => (W.Air.Missions(a) >> (int)m & 1) != 0;
    Inspection BasePanel(int region)
    {
        var i = Make(new("airbase", region), Tx.Region(region), "plane", Tx.Flag(Math.Max(0, (int)W.S.Regions[region].Admin))); List<AirWing> L() => [.. W.S.Wings.Where(a => a.Country == Me && a.Base == region).OrderBy(a => a.Type).ThenBy(a => a.Role).ThenBy(a => a.Id)];
        i.State = () =>
        {
            var l = L(); int n = W.S.Wings.Where(a => a.Base == region).Sum(a => a.Planes), park = W.Air.Parking(region); var v = Gap_(Ui.V(Gap_(Ui.H(Pic(Art.Of(Bld.Airfield, 40), 44, 44), Gap_(Ui.V(Gap_(Ui.H(Cut(T("air.base_level", W.S.Regions[region].B[(int)Bld.Airfield]), 14, null, true), Ui.L($"{n}/{park}", 18, n > park ? Ui.Bad : Ui.Gold, false, true).Tip(T("air.capacity", n, park))), 6), new MeterBar { Value = park == 0 ? 0 : n / (double)park, Bar = n > park ? Ui.Red : Ui.Bar, CustomMinimumSize = new(60, 7) }, Gap_(Ui.H(Fig("right", W.Air.Runway(region).ToString(), T("air.runway")), Fig(Art.Of(Good.Fuel, 18), Tx.Short(W.Stock(region, Good.Fuel) / 1000), T("air.fuel"), W.Stock(region, Good.Fuel) < 20000 ? Ui.Bad : null, 18), Fig("sun", T("wx." + W.S.Regions[region].Weather), T("in.weather"))), 10)), 3).Expand()), 8)), 4);
            v.AddChild(WingTools(l, region)); if (l.Count == 0) v.AddChild(Note(T("air.base_empty"))); foreach (var g in l.GroupBy(a => (a.Type, a.Role))) { v.AddChild(Ui.H2($"{T(W.Bureau.RoleName(g.Key.Type, g.Key.Role))} ({g.Sum(a => a.Planes)})")); foreach (var a in g) v.AddChild(WingRow(a)); }
            if (W.S.Regions[region].Admin == Me) { v.AddChild(Ui.H2(T("air.new"))); var add = Cells(5); foreach (var g in PlaneGoods) for (int q = 0; q < W.Bureau.RoleCount(g); q++) { var x = g; int role = q; if (role > 0 && !W.Bureau.Open(C, W.Bureau.FrameOf(g, role)) && W.Bureau.Have(C, g, role) == 0) continue; long free = W.Bureau.Spare(C, g, role), st = Math.Min(free, W.Stock(region, g) / 1000), all = Math.Min(free, W.National(Me, g) / 1000); var num = Ui.L("+ " + Tx.Short(st), 12, st > 0 ? Ui.Gold : Ui.Soft, false, true); num.HorizontalAlignment = HorizontalAlignment.Center; add.AddChild(Ui.CardButton(Gap_(Ui.V(Pic(Art.Airframe(W.Bureau.FrameOf(g, role).Id, 22), 60, 24), num), 1), () => { var r = Do("wing_raise", ("good", (int)x), ("region", region), ("role", role)); if (r.Ok && W.S.Wings.Where(a => a.Country == Me && a.Base == region).MaxBy(a => a.Id) is { } nw) SelectBase(region, nw.Id); }, $"{T("air.raise")}: {T(W.Bureau.RoleName(g, role))}\n{T("air.new_stock", Tx.N(st), Tx.N(all))}", false, null, 3).Expand()); } v.AddChild(add); } return v;
        };
        i.Causes = () => { var l = L().Where(a => a.Limit != "").ToList(); var v = Ui.V(Note(T("air.formula")), Row("air.runway", W.Air.Runway(region).ToString()), Row("air.fuel", Tx.Milli(W.Stock(region, Good.Fuel))), Row("in.weather", T("wx." + W.S.Regions[region].Weather))); foreach (var a in l) v.AddChild(Ui.L(Tx.Stored(a.Name) + ": " + T(a.Limit), 13, Ui.Bad, true)); if (l.Count == 0) v.AddChild(Note(T("air.no_limits"))); return v; };
        i.Options = () => { var u = MyWings().Where(a => a.Base == region).ToList(); if (u.Count == 0) return Note(T("air.pick_wing")); int[] ids = [.. u.Select(a => a.Id)]; var v = Ui.V(Note(T("air.how")), Ui.L(T("air.size"), 13), Ui.Choice(["25", "50", "100", "150", "200"], u[0].Max switch { <= 25 => 0, <= 50 => 1, <= 100 => 2, <= 150 => 3, _ => 4 }, n => Do("wing_size", ("units", ids), ("value", new[] { 25, 50, 100, 150, 200 }[n])))); v.AddChild(Ui.H2(T("air.move_to"))); foreach (int r in W.RegionsOf[Me].Where(r => r != region && W.S.Regions[r].Eff(Bld.Airfield) >= 300).OrderBy(r => W.Map.DistRegions(region, r)).Take(8)) { int q = r; v.AddChild(Cmd("plane", $"{Tx.Region(r)} · {W.S.Wings.Where(a => a.Base == r).Sum(a => a.Planes)}/{W.Air.Parking(r)}", () => Do("wing_transfer", ("units", ids), ("region", q)))); } return v; };
        i.Related = () => Ui.V(Link(new("region", region), Tx.Region(region), "map")); return i;
    }
    /// <summary>Everything that can be done with the chosen wings, as small buttons above the list.</summary>
    Control WingTools(List<AirWing> all, int region)
    {
        var u = MyWings().Where(a => a.Base == region).ToList(); int[] ids = [.. u.Select(a => a.Id)]; bool on = u.Count > 0; int fill = on ? u[0].Refill : 1; void Again() { _opsShown = "?"; RefreshSide(); BuildOps(); } var bar = Flow(2); foreach (var b in new[]
        {
            Tool_("check", T("ar.select_all"), () => { bool full = u.Count == all.Count; Wings.Clear(); if (!full) foreach (var a in all) Wings.Add(a.Id); SyncAir(); Again(); }, all.Count > 0), Tool_("join", T("air.merge") + "  [" + KeyText("ord_merge") + "]", () => { Do("wing_merge", ("units", ids)); Wings.RemoveWhere(x => !W.WingById.ContainsKey(x)); Again(); }, u.Count > 1), Tool_("half", T("air.split"), () => { Do("wing_split", ("units", ids)); Again(); }, on),
            Tool_("chevron" + (fill + 1), T("air.refill") + ": " + T("air.refill" + fill) + "\n" + T("air.refill_tip"), () => { Do("wing_refill", ("units", ids), ("value", (fill + 1) % 3)); Again(); }, on), Tool_("drill", T("airm.Training") + "  [" + KeyText("ord_exercise") + "]", () => ToggleAir(AirMission.Training), on, on && u[0].Mission == AirMission.Training), Tool_("pause", T("airm.Rest") + "  [" + KeyText("ord_hold") + "]", () => ToggleAir(AirMission.Rest), on, on && u[0].Mission == AirMission.Rest), Tool_("trash", T("cmd.disband"), () => Ask(T("air.disband_ask"), () => { Do("wing_disband", ("units", ids)); Wings.Clear(); Again(); }), on),
        }) bar.AddChild(b);
        return Ui.Card(Gap_(Ui.V(Ui.L(T("ar.selected", u.Count), 13, Ui.Gold, false, true), bar), 3), Ui.Deep, 5);
    }
    Control WingRow(AirWing a)
    {
        bool on = Wings.Contains(a.Id); var sign = Gap_(Ui.H(), 1); var set = a.Set == 0 ? [a.Mission] : Enum.GetValues<AirMission>().Where(m => (a.Set >> (int)m & 1) != 0).ToList(); foreach (var m in set.Take(4)) sign.AddChild(Ui.Icon(MissionIcon(m), 16, m == a.Mission && a.LastSorties > 0 ? Ui.Good : Flies(m) ? Ui.Accent : Ui.Soft)); string where = a.ArriveAt > W.Hour ? T("air.arrives", Tx.Region(a.NextBase >= 0 ? a.NextBase : a.Base), a.ArriveAt - W.Hour) : a.Target < 0 || !Flies(a.Mission) ? T("airm." + a.Mission) : (a.SeaTarget ? Tx.Sea(a.Target) : Tx.Sky(a.Target)); int cover = a.Target >= 0 && Flies(a.Mission) ? W.Air.Coverage(a) : 0; int eff = a.Planes == 0 ? 0 : Math.Min(1000, a.LastSorties * 1000 / a.Planes); bool flies = Flies(a.Mission) && a.Target >= 0;
        var row = Gap_(Ui.H(new UprightBar { Value = a.Planes == 0 ? 0 : a.Ready / (float)a.Planes, Bar = new("6FC25C") }, new UprightBar { Value = 1 - a.Fatigue / 1000f, Bar = new("E09A3C") }, Pic(WingPic(a, 24), 58, 26), Gap_(Ui.V(Cut(Tx.Stored(a.Name), 13, on ? Ui.Gold : null, true), Cut(where + (flies ? $" · {cover / 10} %" : ""), 11, a.Limit != "" && flies ? Ui.Bad : Ui.Soft)), 0).Expand(), sign, a.Refill == 2 ? Ui.Icon("chevron2", 13, Ui.Gold) : a.Refill == 0 ? Ui.Icon("minus", 11, Ui.Soft) : null, RightL($"{a.Planes}/{a.Max}", 13, a.Planes < a.Max / 2 ? Ui.Bad : Ui.Gold)), 5);
        var b = Ui.CardButton(row, () => { if (ShiftDown || CtrlDown) { if (!Wings.Remove(a.Id)) Wings.Add(a.Id); } else { Wings.Clear(); Wings.Add(a.Id); } SyncAir(); BuildOps(); Callable.From(RefreshSide).CallDeferred(); }, $"{Tx.Stored(a.Name)}\n{WingKind(a)}: {a.Planes} / {a.Max}\n{T("air.ready")}: {a.Ready}\n{T("unit.exp")}: {Tx.Pm(a.Exp)}\n{T("unit.fatigue")}: {Tx.Pm(a.Fatigue)}\n{T("air.sorties")}: {a.LastSorties}" + (flies ? $"\n{T("air.coverage")}: {cover / 10} %" : "") + (a.Limit == "" || !flies ? "" : "\n✕ " + T(a.Limit)) + "\n\n" + T("air.row_how"), on, null, 3).Expand(); b.FocusMode = FocusModeEnum.None;
        b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true } k && (k.ButtonIndex == MouseButton.Right || k.DoubleClick && k.ButtonIndex == MouseButton.Left)) { if (k.ButtonIndex == MouseButton.Right) Inspect(WingPanel(a.Id)); else if (a.Target >= 0) M.FlyTo(a.SeaTarget ? M.SeaPos(a.Target) : M.RegionPos(a.Target)); } }; return b;
    }
    string AirSig() => "w" + string.Join(",", Wings.Order()) + "|" + string.Join(",", _air.Order()) + "|" + string.Join(",", MyWings().Select(a => (int)a.Mission + ":" + a.Target));
    void AirBar(VBoxContainer v)
    {
        var u = MyWings(); if (u.Count == 0) { Wings.Clear(); _ops.Visible = false; return; } var row = Gap_(Ui.H(), 2); row.Alignment = BoxContainer.AlignmentMode.Center; string Key_(AirMission m) => m switch { AirMission.Superiority => KeyText("ord_front"), AirMission.Defence => KeyText("ord_attack"), AirMission.GroundSupport => KeyText("ord_fallback"), AirMission.StrategicBombing => KeyText("ord_area"), AirMission.LogisticsStrike => "Shift+" + KeyText("ord_area"), AirMission.PortStrike => KeyText("ord_rail"), _ => "" };
        foreach (var m in new[] { AirMission.Superiority, AirMission.Defence, AirMission.Escort, AirMission.GroundSupport, AirMission.Interdiction, AirMission.StrategicBombing, AirMission.LogisticsStrike, AirMission.PortStrike, AirMission.NavalPatrol, AirMission.EscortSea, AirMission.Recon, AirMission.Airlift, AirMission.SupplyDrop }) if (u.Any(a => CanFly(a, m))) { var x = m; string k = Key_(m); row.AddChild(Op(MissionIcon(m), T("airm." + m) + (k == "" ? "" : "  [" + k + "]") + "\n" + T("airm." + m + ".d"), () => ToggleAir(x), _air.Contains(m), true, 40)); } row.AddChild(Rule()); row.AddChild(Op("drill", T("airm.Training") + "  [" + KeyText("ord_exercise") + "]", () => ToggleAir(AirMission.Training), u.All(a => a.Mission == AirMission.Training))); row.AddChild(Op("pause", T("airm.Rest") + "  [" + KeyText("ord_hold") + "]", () => ToggleAir(AirMission.Rest), u.All(a => a.Mission == AirMission.Rest)));
        v.AddChild(Middle(Ui.Icon("plane", 18), Ui.L(T("air.wings_planes", u.Count, u.Sum(a => a.Planes)), 13, null, false, true))); v.AddChild(row); v.AddChild(Middle(Ui.L(T(_air.Count == 0 ? "air.bar_pick" : "air.bar_aim"), 12, Ui.Gold)));
    }
    /// <summary>Presses or releases a mission. Wings that already fly somewhere change it at once, the others wait for a target.</summary>
    void ToggleAir(AirMission m)
    {
        var u = MyWings(); if (u.Count == 0) return; if (!Flies(m)) { Do("wing_mission", ("units", u.Select(a => a.Id)), ("mission", (int)m)); SyncAir(); RefreshSide(); BuildOps(); return; } if (!u.Any(a => CanFly(a, m))) { App.I.Toast(T("air.wrong_type"), true); return; } if (!_air.Remove(m)) _air.Add(m);
        foreach (var g in u.Where(a => a.Target >= 0 && Flies(a.Mission)).GroupBy(a => (a.Target, a.SeaTarget))) { var ok = _air.Where(x => g.Any(a => W.Air.CanAssign(a, x, g.Key.Target, g.Key.SeaTarget) == "")).Select(x => (int)x).ToArray(); if (ok.Length > 0 || _air.Count == 0) Do("wing_missions", ("units", g.Select(a => a.Id)), ("missions", ok), ("target", g.Key.Target), ("sea", g.Key.SeaTarget)); } _opsShown = "?"; Guard(); RefreshSide(); BuildOps();
    }
    /// <summary>Presses exactly this mission.</summary>
    public void ToggleAirForTest(AirMission m, bool only) { if (only) _air.Clear(); _air.Add(m); _opsShown = "?"; BuildOps(); }
    /// <summary>Right button with wings chosen: another airfield moves them, any other place gives them the pressed missions there.</summary>
    void AimWings(Pick p, int r, int sea)
    {
        var u = MyWings(); if (u.Count == 0) { Wings.Clear(); return; } int[] ids = [.. u.Select(a => a.Id)]; if (p.Kind == "wing" && W.WingById.TryGetValue(p.Id, out var o)) r = o.Base; bool field = r >= 0 && r != u[0].Base && W.S.Regions[r].B[(int)Bld.Airfield] > 0 && W.Pass(Me, W.S.Regions[r].Admin);
        if (field && (p.Kind == "wing" || M.Ctrl || _air.Count == 0)) { var t = Do("wing_transfer", ("units", ids), ("region", r)); if (t.Ok) App.I.Toast(T("air.moving", Tx.Region(r))); } else if (_air.Count == 0) { App.I.Toast(T("air.bar_pick"), true); return; } else if (r >= 0 || sea >= 0) Do("wing_missions", ("units", ids), ("missions", _air.Select(m => (int)m)), ("target", sea >= 0 ? sea : r), ("sea", sea >= 0)); _opsShown = "?"; Guard(); RefreshSide(); BuildOps(); M.QueueRedraw();
    }
    /// <summary>Balance in the air over a region or a sea: planes of both sides, who rules the sky and what our wings do there.</summary>
    Control AirFace(int place, bool sea)
    {
        if (!sea) place = W.Map.AirHub(place); var here = W.S.Wings.Where(a => a.Target == place && a.SeaTarget == sea && Flies(a.Mission)).ToList(); var ours = here.Where(a => a.Country == Me || W.Allied(Me, a.Country)).ToList(); var foes = here.Where(a => W.AtWar(Me, a.Country)).ToList(); int n = ours.Sum(a => a.Planes), k = foes.Sum(a => a.Planes); int known = foes.Count == 0 ? 1000 : foes.Max(a => W.Intel.Knowledge(Me, a.Country)); var v = Gap_(Ui.V(Ui.H2(sea ? T("air.over") : T("air.over_zone", Tx.Sky(place)))), 4);
        v.AddChild(Gap_(Ui.H(Ui.Icon("plane", 18, new("8FB6DC")), Ui.L(n.ToString(), 15, Ui.Gold, false, true), new DuelBar { A = n, D = k, CustomMinimumSize = new(80, 16), SizeFlagsVertical = SizeFlags.ShrinkCenter }.Expand().Tip(T("air.superiority")), Ui.L(known > 500 ? k.ToString() : "~" + (k + 25) / 50 * 50, 15, Ui.Gold, false, true), Ui.Icon("plane", 18, new("E08A70"))), 6)); if (!sea) { var r = W.S.Regions[place]; v.AddChild(Note(r.AirSide < 0 ? T("lg.air_empty") : T("lg.air_side", Tx.Name(r.AirSide), r.AirCover))); } if (!sea) v.AddChild(Ui.L(T("air.zone_size", W.Map.AirZoneAt(place).Regions.Length, Tx.N(W.Map.AirZoneAt(place).Km2)), 11, Ui.Soft)); if (MyWings().FirstOrDefault() is { } first) v.AddChild(Ui.L(T("air.zone_cover", W.Air.Coverage(first.Base, W.Air.Range(first), place, sea) / 10), 12, Ui.Gold)); foreach (var g in ours.GroupBy(a => a.Mission)) v.AddChild(Gap_(Ui.H(Ui.Icon(MissionIcon(g.Key), 16), Cut(T("airm." + g.Key), 12), Fig("plane", g.Sum(a => a.Planes).ToString(), T("air.planes")), Fig("right", g.Sum(a => a.LastSorties).ToString(), T("air.sorties"))), 6)); return v;
    }

    // ============================================================= fleets
    public void SelectFleet(int fleet, params int[] forces)
    {
        M.Units.Clear(); Wings.Clear(); Ships.Clear(); foreach (int i in forces) Ships.Add(i); if (MyShips().FirstOrDefault(f => NavySystem.AtSea(f.Mission)) is { } s) _sea = s.Mission; _opsShown = "?"; Select(new("fleet", fleet));
    }
    /// <summary>Own forces lying at the same place, together with their fleet.</summary>
    void SelectForce(TaskForce f) { var l = W.S.Forces.Where(x => x.Country == Me && x.Fleet == f.Fleet && x.Port == f.Port && (f.Port >= 0 || x.Zone == f.Zone)).Select(x => x.Id).ToArray(); SelectFleet(f.Fleet, l); }
    Fleet? FleetBy(int id) => C.Fleets.Find(f => f.Id == id);
    Inspection FleetPanel(int id)
    {
        var i = Make(new("fleet", id), FleetBy(id) is { } f0 ? Tx.Stored(f0.Name) : T("navy.loose"), "anchor", Tx.Flag(Me)); List<TaskForce> L() => [.. W.S.Forces.Where(f => f.Country == Me && f.Fleet == id).OrderBy(f => f.Id)];
        i.State = () =>
        {
            var fl = FleetBy(id); var l = L(); var v = Gap_(Ui.V(), 4); var m = Boss(fl?.Commander ?? -1); var ships = l.SelectMany(f => W.Navy.Ships(f)).ToList(); if (fl != null)
            {
                var face = Ui.CardButton(Pic(Art.Portrait(m?.Name ?? "", "navy", 84), 63, 84), () => PickAdmiral(fl), (m == null ? T("ui.vacant") : BossTip(m)) + "\n\n" + T("navy.pick_admiral"), false, Skin.Strip(4), 3); face.SizeFlagsVertical = SizeFlags.ShrinkBegin; var row = Flow(3); row.SizeFlagsVertical = SizeFlags.ShrinkBegin; foreach (var g in ships.GroupBy(s => s.Class).OrderBy(g => g.Key)) row.AddChild(Fig(Art.Ship(g.Key, 12), g.Count().ToString(), T("ship." + g.Key), null, 36));
                v.AddChild(Gap_(Ui.H(face, Gap_(Ui.V(Gap_(Ui.H(Cut(m?.Name ?? T("ui.vacant"), 15, m == null ? Ui.Bad : null, true), Ui.L($"{l.Count}/{NavySystem.FleetLimit}", 18, l.Count > NavySystem.FleetLimit ? Ui.Bad : Ui.Gold, false, true).Tip(T("navy.fleet_load", l.Count, NavySystem.FleetLimit))), 6), m == null ? Cut(T("navy.no_admiral"), 12, Ui.Soft) : Cut(T("cmdr.level", Simulation.Military.PlanSystem.LevelOf(m)), 12, Ui.Soft), m == null ? null : Skills(m), m == null ? null : Learned(m), row), 3).Expand()), 8));
                var zs = Flow(3); foreach (int z in fl.Zones) { int q = z; zs.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Icon("anchor", 13), Ui.L(Tx.Sea(z), 12)), 3), () => M.FlyTo(M.SeaPos(q)), Tx.Sea(z) + "\n" + T("lg.sea_control", W.S.Seas[z].Control < 0 ? "–" : Tx.Name(W.S.Seas[z].Control), Tx.Pm(W.S.Seas[z].ControlShare)), false, null, 3)); } v.AddChild(Ui.Card(Gap_(Ui.V(Gap_(Ui.H(Cut(T("navy.zones", fl.Zones.Length), 13, null, true), Ui.IconButton("close", T("navy.zones_clear"), () => { Do("fleet", ("action", "zones"), ("id", id), ("zones", "")); Guard(); RefreshSide(); }, 11).On(fl.Zones.Length > 0)), 4), zs.Or(fl.Zones.Length == 0, () => Note(T("navy.zones_how")))), 3), Ui.Deep, 5));
            }
            v.AddChild(ForceTools(l, fl)); if (l.Count == 0) v.AddChild(Note(T("navy.fleet_empty"))); foreach (var f in l) v.AddChild(ForceRow(f)); return v;
        };
        i.Causes = () => { var l = L(); return Ui.V([Row("navy.need", Tx.Milli(l.Sum(W.Navy.FuelNeed))), Note(T("navy.note")), .. l.Where(f => f.Note != "").Select(f => (Control)Ui.L(Tx.Stored(f.Name) + ": " + T(f.Note), 13, Ui.Bad, true))]); };
        i.Options = () =>
        {
            var v = Ui.V(); int[] u = [.. MyShips().Select(f => f.Id)]; if (FleetBy(id) is { } fl) { v.AddChild(Cmd("star", T("navy.pick_admiral"), () => PickAdmiral(fl))); v.AddChild(Cmd("design", T("cmd.rename"), () => AskText(T("cmd.rename"), Tx.Stored(fl.Name), n => Do("fleet", ("action", "rename"), ("id", id), ("name", n))))); v.AddChild(Cmd("trash", T("navy.dissolve"), () => Ask(T("navy.dissolve_ask"), () => { Do("fleet", ("action", "delete"), ("id", id)); SelectFleet(-1); }))); }
            v.AddChild(Ui.H2(T("navy.move_to"))); foreach (var o in C.Fleets.Where(o => o.Id != id)) { var x = o; v.AddChild(Cmd("right", Tx.Stored(o.Name), () => { if (Do("fleet", ("action", "assign"), ("id", x.Id), ("forces", u)).Ok) SelectFleet(x.Id, u); }).On(u.Length > 0)); } v.AddChild(Cmd("plus", T("navy.new_fleet"), () => NewFleet(u)).On(u.Length > 0)); return v;
        };
        i.History = () => Ui.V(W.S.NavalReports.Where(n => n.A == Me || n.B == Me).TakeLast(12).Reverse().Select(n => (Control)Ui.L($"{Tx.Date(n.Hour)} {Tx.Sea(n.Zone)}: {Tx.Name(n.A)} – {Tx.Name(n.B)}", 13, null, true)).ToArray()); i.Related = () => Ui.V(C.Fleets.Where(o => o.Id != id).Select(o => (Control)Link(new("fleet", o.Id), Tx.Stored(o.Name), "anchor")).ToArray()); return i;
    }
    void PickAdmiral(Fleet f) => PickBoss("sea", false, f.Commander, T("navy.pick_admiral") + " – " + Tx.Stored(f.Name), id => Do("fleet", ("action", "commander"), ("id", f.Id), ("commander", id)));
    void NewFleet(int[] u) { if (Do("fleet", ("action", "create"), ("forces", u)).Ok && C.Fleets.Count > 0) SelectFleet(C.Fleets[^1].Id, u); }
    Control ForceTools(List<TaskForce> all, Fleet? fl)
    {
        var u = MyShips(); int[] ids = [.. u.Select(f => f.Id)]; bool on = u.Count > 0; void Again() { _opsShown = "?"; Ships.RemoveWhere(x => !W.ForceById.ContainsKey(x)); RefreshSide(); BuildOps(); } int fix = on ? u[0].Repair : 450, next = fix switch { 0 => 250, <= 250 => 450, <= 450 => 700, _ => 0 }; bool re = !on || u[0].Reinforce; var bar = Flow(2); foreach (var b in new[]
        {
            Tool_("check", T("ar.select_all"), () => { bool full = u.Count == all.Count; Ships.Clear(); if (!full) foreach (var f in all) Ships.Add(f.Id); Again(); }, all.Count > 0), Tool_("half", T("navy.split_half"), () => { foreach (var f in u) { var s = W.Navy.Ships(f).OrderBy(x => x.Class).ThenBy(x => x.Id).ToList(); if (s.Count > 1) Do("force_split", ("id", f.Id), ("ships", s.Where((_, n) => n % 2 == 1).Select(x => x.Id)), ("name", "")); } Again(); }, u.Any(f => W.Navy.Ships(f).Count > 1)), Tool_("minus", T("navy.split"), () => SplitForce(u[0]), u.Count == 1 && W.Navy.Ships(u[0]).Count > 1), Tool_("join", T("navy.join") + "  [" + KeyText("ord_merge") + "]", MergeShips, u.Count > 1), Tool_("plus", T("navy.new_fleet"), () => NewFleet(ids), on),
            Tool_("gear", T("navm.Repair"), () => { foreach (var f in u) Do("force_mission", ("id", f.Id), ("mission", (int)NavalMission.Repair)); Again(); }, on), Tool_("ship", T("navy.reinforce") + ": " + T(re ? "ui.yes" : "ui.no") + "\n" + T("navy.reinforce_tip"), () => { foreach (var f in u) Do("force_rules", ("id", f.Id), ("reinforce", !re)); Again(); }, on, on && re), Tool_("shield", T("navy.repair_at", fix / 10) + "\n" + T("navy.repair_tip"), () => { foreach (var f in u) Do("force_rules", ("id", f.Id), ("repair", next)); Again(); }, on), Tool_("design", T("cmd.rename"), () => AskText(T("cmd.rename"), Tx.Stored(u[0].Name), n => { Do("force_rename", ("id", u[0].Id), ("name", n)); Again(); }), u.Count == 1),
        }) bar.AddChild(b);
        return Ui.Card(Gap_(Ui.V(Ui.L(T("ar.selected", u.Count), 13, Ui.Gold, false, true), bar), 3), Ui.Deep, 5);
    }
    readonly HashSet<int> _shipsOpen = [];
    Control ForceRow(TaskForce f)
    {
        bool on = Ships.Contains(f.Id), open = _shipsOpen.Contains(f.Id); var sh = W.Navy.Ships(f); var row = Flow(6); foreach (var g in sh.GroupBy(s => s.Class).OrderBy(g => g.Key)) row.AddChild(Fig(Art.Ship(g.Key, 11), g.Count().ToString(), T("ship." + g.Key), null, 36)); string where = f.Port >= 0 ? T("navy.port", Tx.Region(f.Port)) : f.Zone >= 0 ? Tx.Sea(f.Zone) : "–"; if (f.Target >= 0 && f.Target < W.Map.Seas.Length && f.Target != f.Zone) where += " → " + Tx.Sea(f.Target);
        var more = Ui.IconButton(open ? "up" : "down", T("navy.show_ships"), () => { if (!_shipsOpen.Remove(f.Id)) _shipsOpen.Add(f.Id); Callable.From(RefreshSide).CallDeferred(); }, 11); more.CustomMinimumSize = new(22, 22); more.SizeFlagsVertical = SizeFlags.ShrinkCenter; more.FocusMode = FocusModeEnum.None;
        var b = Ui.CardButton(Gap_(Ui.H(new UprightBar { Value = sh.Count == 0 ? 0 : (float)sh.Average(s => s.Hull) / 1000, Bar = new("6FC25C") }, new UprightBar { Value = f.Fuel / 1000f, Bar = new("E09A3C") }, Ui.Icon(MissionIcon(f.Mission), 22, f.Note != "" ? Ui.Bad : f.Mission == NavalMission.Port ? Ui.Soft : Ui.Accent), Gap_(Ui.V(Gap_(Ui.H(Cut(Tx.Stored(f.Name), 13, on ? Ui.Gold : null, true), Ui.Icon("chevron" + (f.Engage < 350 ? 1 : f.Engage < 700 ? 2 : 3), 14, Ui.Soft), Ui.L(sh.Count.ToString(), 13, Ui.Gold)), 4), Cut(where, 11, Ui.Soft), row), 0).Expand(), more), 6), () => { if (ShiftDown || CtrlDown) { if (!Ships.Remove(f.Id)) Ships.Add(f.Id); } else { Ships.Clear(); Ships.Add(f.Id); } if (NavySystem.AtSea(f.Mission)) _sea = f.Mission; _opsShown = "?"; _forcesShown = ""; BuildOps(); M.QueueRedraw(); Callable.From(RefreshSide).CallDeferred(); }, $"{Tx.Stored(f.Name)}\n{where}\n{T("navm." + f.Mission)}\n{T("unit.strength")}: {Tx.N(W.Navy.ForcePower(f))}\n{T("navy.fuel")}: {Tx.Pm(f.Fuel)}\n{T("unit.fatigue")}: {Tx.Pm(f.Fatigue)}\n{T("navy.engage")}: {T("navy.engage" + (f.Engage < 350 ? 0 : f.Engage < 700 ? 1 : f.Engage < 1100 ? 2 : 3))}" + (f.Note == "" ? "" : "\n✕ " + T(f.Note)) + "\n\n" + T("navy.row_how"), on, null, 3).Expand(); b.FocusMode = FocusModeEnum.None;
        b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true } k && (k.ButtonIndex == MouseButton.Right || k.DoubleClick && k.ButtonIndex == MouseButton.Left)) { if (k.ButtonIndex == MouseButton.Right) Inspect(ForcePanel(f.Id)); else M.FlyTo(f.Zone >= 0 ? M.SeaPos(f.Zone) : M.RegionPos(Math.Max(0, f.Port))); } }; if (!open) return b;
        var l = Gap_(Ui.V(b), 1); foreach (var s in sh.OrderBy(s => s.Class)) l.AddChild(Ui.H(Ui.Gap(0, 14), Ui.Card(Gap_(Ui.H(new UprightBar { Value = s.Hull / 1000f, Bar = LevelBar(s.Hull) }, Pic(Art.Ship(s.Class, 16), 54, 16), Cut(Tx.Stored(s.Name), 12), Ui.L(Tx.Pm(s.Hull), 11, Ui.Soft)), 5), Ui.Plate, 2).Expand().Tip($"{Tx.Stored(s.Name)}\n{T("ship." + s.Class)} ({s.Year})\n{Tx.Pm(s.Hull)}"))); return l;
    }
    string NavalSig() => "f" + string.Join(",", Ships.Order()) + "|" + _sea + "|" + string.Join(",", MyShips().Select(f => (int)f.Mission + ":" + f.Engage + ":" + f.Fleet));
    static readonly NavalMission[] SeaMissions = [NavalMission.Patrol, NavalMission.Strike, NavalMission.Raid, NavalMission.Escort, NavalMission.Blockade, NavalMission.Mines, NavalMission.Sweep, NavalMission.SupportLanding];
    void NavalBar(VBoxContainer v)
    {
        var u = MyShips(); if (u.Count == 0) { Ships.Clear(); _ops.Visible = false; return; } string Key_(NavalMission m) => m switch { NavalMission.Patrol => KeyText("ord_front"), NavalMission.Strike => KeyText("ord_attack"), NavalMission.Raid => KeyText("ord_fallback"), NavalMission.Escort => KeyText("ord_area"), NavalMission.Mines => KeyText("ord_rail"), NavalMission.Sweep => "Shift+" + KeyText("ord_rail"), NavalMission.Training => KeyText("ord_exercise"), NavalMission.Port => KeyText("ord_hold"), _ => "" };
        Button B(NavalMission m, int w = 40) => Op(MissionIcon(m), T("navm." + m) + (Key_(m) == "" ? "" : "  [" + Key_(m) + "]") + "\n" + T("navm." + m + ".d"), () => SetNaval(m), u.All(f => f.Mission == m), true, w); var rule = Gap_(Ui.H(), 2); rule.Alignment = BoxContainer.AlignmentMode.Center; int[] eng = [150, 500, 900, 1300]; int now = u[0].Engage < 350 ? 0 : u[0].Engage < 700 ? 1 : u[0].Engage < 1100 ? 2 : 3; rule.AddChild(Ui.Icon("ship", 18)); rule.AddChild(Ui.L(T("navy.forces_ships", u.Count, u.Sum(f => W.Navy.Ships(f).Count)) + "   ", 13, null, false, true)); for (int i = 0; i < 4; i++) { int n = i; var b = Tool_(new[] { "shield", "chevron1", "chevron2", "chevron3" }[i], T("navy.engage") + ": " + T("navy.engage" + i) + "\n" + T("navy.engage_tip"), () => { foreach (var f in u) Do("force_rules", ("id", f.Id), ("engage", eng[n])); _opsShown = "?"; BuildOps(); RefreshSide(); }, true, i == now); rule.AddChild(b); }
        var row = Gap_(Ui.H(), 2); row.Alignment = BoxContainer.AlignmentMode.Center; foreach (var m in SeaMissions) row.AddChild(B(m)); row.AddChild(Rule()); row.AddChild(B(NavalMission.Training, 34)); row.AddChild(B(NavalMission.Repair, 34)); row.AddChild(B(NavalMission.Port, 34)); v.AddChild(rule); v.AddChild(row); v.AddChild(Middle(Ui.L(T(u.All(f => f.Fleet >= 0) ? "navy.bar_fleet" : "navy.bar_force"), 12, Ui.Gold)));
    }
    void SetNaval(NavalMission m)
    {
        var u = MyShips(); if (u.Count == 0) return; if (NavySystem.AtSea(m)) _sea = m; foreach (var f in u) { bool zones = FleetBy(f.Fleet)?.Zones.Length > 0; if (NavySystem.AtSea(m) && !zones && (m == NavalMission.Strike || f.Target < 0)) { App.I.Toast(T("navy.no_zones"), true); break; } Do("force_mission", zones || !NavySystem.AtSea(m) ? [("id", f.Id), ("mission", (int)m)] : [("id", f.Id), ("mission", (int)m), ("zone", f.Target)]); } _opsShown = "?"; RefreshSide(); BuildOps(); M.QueueRedraw();
    }
    void MergeShips() { var u = MyShips(); if (u.Count < 2) return; foreach (var f in u.Skip(1).ToArray()) if (!Do("force_merge", ("id", f.Id), ("into", u[0].Id)).Ok) break; Ships.RemoveWhere(x => !W.ForceById.ContainsKey(x)); _opsShown = "?"; RefreshSide(); BuildOps(); }
    /// <summary>Right button with task forces chosen: a sea is added to the zones of the fleet or taken away, a port becomes their home.</summary>
    void AimShips(Pick p, int r, int sea)
    {
        var u = MyShips(); if (u.Count == 0) { Ships.Clear(); return; } if (p.Kind == "force" && W.ForceById.TryGetValue(p.Id, out var o)) { if (o.Port >= 0) r = o.Port; else sea = o.Zone; }
        if (sea >= 0)
        {
            var fl = u.All(f => f.Fleet == u[0].Fleet) ? FleetBy(u[0].Fleet) : null; if (fl != null) { bool off = fl.Zones.Contains(sea); var zones = off ? fl.Zones.Where(z => z != sea).ToArray() : [.. fl.Zones, sea]; Do("fleet", ("action", "zones"), ("id", fl.Id), ("zones", zones)); foreach (var f in u) if (!NavySystem.AtSea(f.Mission) && !off) Do("force_mission", ("id", f.Id), ("mission", (int)_sea)); }
            else foreach (var f in u) Do("force_mission", ("id", f.Id), ("mission", (int)(_sea == NavalMission.Strike ? NavalMission.Patrol : _sea)), ("zone", sea));
        }
        else if (r >= 0 && W.Map.Regions[r].PortZone >= 0) { foreach (var f in u) if (!Do("force_mission", ("id", f.Id), ("mission", (int)NavalMission.Port), ("port", r)).Ok) break; } else App.I.Toast(T("navy.aim_sea"), true); _opsShown = "?"; Guard(); RefreshSide(); BuildOps(); M.QueueRedraw();
    }
}
