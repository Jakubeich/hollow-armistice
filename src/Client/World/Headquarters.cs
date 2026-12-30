using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Army headquarters: list of divisions on the left, cards of generals and the bar of the battle plan at the bottom, choice of commanders.</summary>
public partial class WorldScreen
{
    PanelContainer _ops = null!; string _opsShown = "", _fly = "";
    /// <summary>Narrow buttons of the plan bar when a small window leaves little room beside the panel.</summary>
    bool _slim; public bool OrdersShown => _ops.Visible;
    static bool Held(Key k) => Input.IsKeyPressed(k);
    static bool ShiftDown => Held(Key.Shift); static bool CtrlDown => Held(Key.Ctrl) || Held(Key.Meta);
    Commander? Boss(int id) => id < 0 ? null : C.Commanders.Find(m => m.Id == id);
    static readonly string[] Colours = ["#00675F", "#8C2F2B", "#2F5D8A", "#B07A1E", "#5B3F8C", "#3F7A33", "#A6472B", "#1F7F9C", "#8A2F66", "#6F6A2A", "#4B5563", "#C9A227"], Badges = ["star", "shield", "sword", "fort", "tank", "inf", "cavalry", "mountain", "anchor", "bolt", "medal", "paradrop"];

    // ------------------------------------------------------------- list of divisions
    static Control Skill(string icon, int v, string name) => Gap_(Ui.H(Ui.Icon(icon, 15, Ui.Accent), Ui.L(v.ToString(), 14, Ui.Gold, false, true)), 3).Tip(name + ": " + v);
    static Control Skills(Commander m, int gap = 11) => Gap_(Ui.H(Skill("sword", m.Mobile, T("sk.mobile")), Skill("shield", m.Defence, T("sk.defence")), Skill("map", m.Planning, T("sk.planning")), Skill("truck", m.Logistics, T("sk.logistics")), Skill("flag", m.Organisation, T("sk.organisation")), Skill("net", m.Coordination, T("sk.coordination"))), gap);
    static Control Medals(Commander m) { var f = Flow(3); if (m.Trait != "") f.AddChild(Ui.Img(Art.Emblem("medal", 24, "bronze"), 24).Tip(T("trait." + m.Trait))); foreach (int t in m.Skilled) f.AddChild(Ui.Img(Art.Emblem(((Terrain)t) switch { Terrain.Mountains or Terrain.Pass => "mountain", Terrain.Forest or Terrain.Jungle => "tree", Terrain.Urban => "town", Terrain.Desert => "sun", Terrain.Marsh => "mud", _ => "map" }, 24, "green"), 24).Tip(T("cmdr.expert", T("ter." + (Terrain)t)))); if (m.Citations != null) foreach (var x in m.Citations) f.AddChild(MedalIcon(x, 24)); return f; }
    /// <summary>What the commander knows, and a green button while something can still be chosen.</summary>
    Control Learned(Commander m, Action? after = null)
    {
        var f = Medals(m); if (m.Natures != null) foreach (var id in m.Natures) if (Natures.Find(id) is { } n) { var p = Ui.Img(Icons.Get(n.Icon, 16), 16); f.AddChild(Ui.Card(p, Ui.Deep, 3).Tip(NatureTip(n))); } foreach (var id in m.Talents) if (Talents.Find(id) is { } t) { var b = Ui.IconButton(t.Icon, TalentTip(t), () => PickTalent(m, after), 16); b.CustomMinimumSize = new(24, 24); b.Metal("copper", 2, 2); f.AddChild(b); }
        if (Talents.Free(m) > 0) { var b = Ui.IconButton("plus", T("talent.pick") + "\n" + T("talent.free", Talents.Free(m)), () => PickTalent(m, after), 14); b.CustomMinimumSize = new(24, 24); b.Metal("green", 2, 2); f.AddChild(b); } return f;
    }
    /// <summary>Character and origin cannot be chosen, so they have a dark plate without a button.</summary>
    static string NatureTip(Nature n) => T("nature." + n.Id) + "\n" + T("nature." + n.Id + ".d") + "\n" + T(n.Tags.Length == 0 ? "nature.common" : n.Tags[0] == "-" ? "nature.person" : "nature.state");
    static string NatureText(Commander m) => m.Natures == null ? "" : string.Concat(m.Natures.Select(id => "\n" + T("nature." + id) + ": " + T("nature." + id + ".d")));
    string TalentTip(Talent t) => T("talent." + t.Id) + "\n" + T("talent." + t.Id + ".d") + (t.Need == "" ? "" : "\n" + (t.Need == "terrain" ? T("talent.need_terrain") : t.Need == "marshal" ? T("talent.need_marshal") : T("talent.needs", T("talent." + t.Need))));
    /// <summary>Talents of a commander: free ones in the upper rows, those with a condition below them.</summary>
    public void PickTalent(Commander m, Action? after = null)
    {
        var body = Ui.V(); void Fill()
        {
            Ui.Clear(body); body.AddChild(Gap_(Ui.H(Pic(Art.Portrait(m.Name, m.Branch == "land" ? "army" : "navy", 60), 45, 60), Gap_(Ui.V(Cut(m.Name, 15, null, true), Skills(m), Ui.L(T("talent.free", Math.Max(0, Talents.Free(m))), 13, Talents.Free(m) > 0 ? Ui.Gold : Ui.Soft)), 3).Expand()), 10));
            if (m.Natures is { Count: > 0 }) { body.AddChild(Ui.H2(T("nature.title"))); foreach (var id in m.Natures) if (Natures.Find(id) is { } n) body.AddChild(Ui.Card(Gap_(Ui.H(Ui.Icon(n.Icon, 26, Ui.Gold), Gap_(Ui.V(Cut(T("nature." + n.Id), 14, null, true), Ui.L(T("nature." + n.Id + ".d"), 11, Ui.Soft, true)), 1).Expand()), 8), Ui.Deep, 6).Tip(NatureTip(n))); }
            foreach (bool more in new[] { false, true })
            {
                body.AddChild(Ui.H2(T(more ? "talent.advanced" : "talent.basic"))); var g = new GridContainer { Columns = 2 }; g.AddThemeConstantOverride("h_separation", 4); g.AddThemeConstantOverride("v_separation", 4); foreach (var t in Talents.All.Where(t => t.Branch == m.Branch && t.Need != "" == more && (t.Need != "marshal" || m.Marshal)))
                {
                    var x = t; bool has = m.Talents.Contains(t.Id); string no = has ? "" : Talents.Locked(m, t); var d = Ui.L(T("talent." + t.Id + ".d"), 11, Ui.Soft, true); var b = Ui.CardButton(Gap_(Ui.H(Ui.Icon(t.Icon, 28, has ? Ui.Gold : no != "" ? new Color(Ui.Soft, 0.5f) : Ui.Accent), Gap_(Ui.V(Cut(T("talent." + t.Id), 14, no != "" ? Ui.Soft : null, true), d), 1).Expand(), has ? Ui.Icon("check", 18, Ui.Good) : null), 8), () => { if (has) return; if (Do("talent", ("id", m.Id), ("talent", x.Id)).Ok) { _opsShown = "?"; Fill(); RefreshSide(); BuildOps(); after?.Invoke(); } }, TalentTip(t) + (no == "" ? "" : "\n\n" + T(no)), has, null, 6); b.CustomMinimumSize = new(300, 58); g.AddChild(b);
                }
                body.AddChild(g);
            }
        }
        Fill(); App.I.Dialog(T("talent.title"), Ui.Scroll(body), new(676, m.Branch == "land" ? 640 : 520));
    }
    static string BossTip(Commander m) => m.Name + (m.Marshal ? " · " + T("cmdr.marshal") : "") + "\n" + T("cmdr.level", PlanSystem.LevelOf(m)) + $" ({m.Experience}/{PlanSystem.NextLevel(m)})\n" + T("cmdr.skills", m.Organisation, m.Coordination, m.Defence, m.Mobile, m.Logistics, m.Planning) + (m.Trait != "" ? "\n" + T("trait." + m.Trait) : "") + NatureText(m) + string.Concat(m.Skilled.Select(t => "\n" + T("cmdr.expert", T("ter." + (Terrain)t)))) + (m.Fictional ? "\n" + T("ui.fictional") : "");
    /// <summary>Number of divisions and how many the commander can lead.</summary>
    (int n, int max) Load_(Army a) => a.Group ? (C.Armies.Count(x => x.Parent == a.Id), LandSystem.GroupLimit) : (W.S.Divisions.Count(d => d.Country == Me && d.Army == a.Id), LandSystem.LimitOf(a));
    Inspection ArmyInspection(int id)
    {
        Army? A() => C.Armies.Find(a => a.Id == id); var a0 = A(); var i = Make(new("army", id), a0 == null ? "–" : Tx.Stored(a0.Name), a0?.Badge ?? "star"); Func<Control> Live(Func<Army, Control> f) => () => A() is { } a ? f(a) : Note(T("army.unknown"));
        i.State = Live(ArmyFace); i.Causes = Live(ArmyReasons);
        i.Options = Live(a =>
        {
            var v = Ui.V(Cmd("star", T("ar.pick_leader"), () => PickCommander(a)), Cmd("design", T("cmd.rename"), () => AskText(T("cmd.rename"), Tx.Stored(a.Name), n => Do("army", ("action", "rename"), ("id", a.Id), ("name", n)))), Cmd(a.Badge, T("ar.look"), () => PickLook(a)));
            if (!a.Group) { var gs = C.Armies.Where(x => x.Group).ToList(); v.AddChild(Ui.H2(T("ar.parent"))); v.AddChild(Ui.Choice(gs.Select(x => Tx.Stored(x.Name)).Prepend(T("ui.none")), gs.FindIndex(x => x.Id == a.Parent) + 1, n => Do("army", ("action", "parent"), ("id", a.Id), ("parent", n == 0 ? -1 : gs[n - 1].Id)))); v.AddChild(Cmd("podium", T("ar.new_group"), () => Do("army", ("action", "group"), ("ids", new[] { a.Id })))); v.AddChild(Ui.H2(T("ar.order"))); for (int k = 0; k < 4; k++) { int n = k; var b = Cmd(new[] { "shield", "fort", "sword", "star" }[k], T("ar.order" + k), () => Do("army", ("action", "order"), ("id", a.Id), ("order", n), ("targets", a.Targets)), T("ar.order" + k + ".d")); if (a.Order == k) b.Metal("copper"); v.AddChild(b); } }
            v.AddChild(Cmd("trash", T("ar.delete"), () => Ask(T("ar.delete_ask"), () => { Do("army", ("action", "delete"), ("id", a.Id)); M.Army = -1; M.Units.Clear(); ClearSide(); }))); if (M.Units.Count > 0) { v.AddChild(Ui.H2(T("ar.divisions"))); v.AddChild(UnitOrders([.. M.Units.Where(W.DivById.ContainsKey)])); } return v;
        });
        i.History = () => LogList(x => x.Ref == id && x.Kind == "army"); return i;
    }
    /// <summary>General, his skills and the divisions: name of a division, its two bars, what it does. A click chooses one, Shift and Ctrl add and take away.</summary>
    Control ArmyFace(Army a)
    {
        var m = Boss(a.Commander); var (n, max) = Load_(a); var v = Gap_(Ui.V(), 4); var l = W.Plans.UnitsOf(C, a).OrderBy(d => d.Mode == DivMode.Training).ThenBy(d => d.Army).ThenBy(d => d.Id).ToList();
        var face = Ui.CardButton(Pic(Art.Portrait(m?.Name ?? "", "army", 84), 63, 84), () => PickCommander(a), (m == null ? T("ui.vacant") : BossTip(m)) + "\n\n" + T("ar.pick_leader"), false, null, 3); var count = Ui.L($"{n}/{max}", 18, n > max ? Ui.Bad : Ui.Gold, false, true); count.Tip(T(a.Group ? "ar.group_load" : "ar.load", n, max));
        v.AddChild(Gap_(Ui.H(face, Gap_(Ui.V(Gap_(Ui.H(Cut(m?.Name ?? T("ui.vacant"), 15, m == null ? Ui.Bad : null, true), count), 6), Cut(m == null ? T("ar.no_leader") : T("cmdr.level", PlanSystem.LevelOf(m)) + (m.Marshal ? " · " + T("cmdr.marshal") : ""), 12, Ui.Soft), m == null ? null : Skills(m), m == null ? null : Learned(m)), 3).Expand()), 8)); if (m != null) v.AddChild(Gap_(Ui.H(Ui.L(T("tac.preferred"), 12, Ui.Soft), TacticButton(m).Expand()), 6));
        if (a.Group) { v.AddChild(Ui.H2(T("ar.armies"))); foreach (var x in C.Armies.Where(x => x.Parent == a.Id)) { var y = x; int k = W.S.Divisions.Count(d => d.Country == Me && d.Army == x.Id); v.AddChild(Ui.CardButton(Gap_(Ui.H(new ColorRect { Color = new(x.Colour), CustomMinimumSize = new(5, 24) }, Pic(Art.Portrait(Boss(x.Commander)?.Name ?? "", "army", 32), 24, 32), Cut(Tx.Stored(x.Name), 13, null, true), Ui.L(k + "/" + LandSystem.LimitOf(x), 13, k > LandSystem.LimitOf(x) ? Ui.Bad : Ui.Gold)), 6), () => SelectArmy(y, false), Tx.Stored(x.Name), false, null, 4)); } }
        v.AddChild(Picked_(l)); if (l.Count == 0) v.AddChild(Note(T("ar.empty"))); foreach (var d in l.Take(120)) v.AddChild(UnitRow(d, a.Plans.Count > 0)); return v;
    }
    /// <summary>Number of chosen divisions with everything that can be done with them at once.</summary>
    Control Picked_(List<Division> all)
    {
        var u = Picked(); int[] ids = [.. u.Select(d => d.Id)]; bool on = u.Count > 0; Button B(string icon, string tip, Action a, bool ok = true, bool lit = false) { var b = Ui.IconButton(icon, tip, a, 16).On(ok); b.CustomMinimumSize = new(26, 24); if (lit) b.Metal("copper", 2, 2); return b; } string K(string a) => "  [" + KeyText(a) + "]"; var n = Ui.L(T("ar.selected", u.Count), 13, Ui.Gold, false, true);
        var bar = Flow(2); foreach (var b in new[] { B("check", T("ar.select_all") + "  [Shift+A]", () => { M.Units = [.. all.Select(d => d.Id)]; Reselect(); }, all.Count > 0), B("half", T("ar.select_half") + "  [Shift+S]", Half, u.Count > 1), B("shield", T("cmd.stop") + K("ord_hold"), () => Do("stop", ("units", ids)), on), B("train", T("tool.rail") + K("ord_rail") + "\n" + T("tool.rail_how"), () => Ways(true), on, _rail), B("target", T("tool.assist") + "  [Ctrl]\n" + T("tool.assist_how"), () => Ways(false), on, _assist), B("join", T("ar.consolidate") + K("ord_merge") + "\n" + T("ar.consolidate_tip"), () => Do("consolidate", ("units", ids)), u.Count > 1), B("design", T("unit.template"), () => PickTemplate(ids), on), B("plus", T("cmd.new_army"), () => NewArmy(ids), on), B("unassign", T("ar.leave"), () => { Do("army", ("action", "assign"), ("id", -1), ("units", ids)); }, u.Any(d => d.Army >= 0)), B("trash", T("cmd.disband"), () => Ask(T("cmd.disband_ask", ids.Length), () => { Do("disband", ("units", ids)); M.Units.Clear(); Reselect(); }), on) }) bar.AddChild(b);
        return Ui.Card(Gap_(Ui.V(n, bar), 3), Ui.Deep, 5);
    }
    void NewArmy(int[] ids) { var r = Do("army", ("action", "create"), ("units", ids), ("colour", Colours[C.Armies.Count % Colours.Length])); if (r.Ok) { M.Army = -1; SyncArmy(); if (Chosen is { } a) Select(new("army", a.Id)); } }
    void PickTemplate(int[] ids) { var box = Ui.V(); foreach (var t in C.Templates.Where(t => !t.Retired)) { var x = t; box.AddChild(Ui.CardButton(TemplateFace(t, TemplateStats.Of(t, W.Rules, W.Bureau.Fits(C, true))), () => { App.I.CloseTopDialog(); Do("set_template", ("units", ids), ("template", x.Id)); }, Tx.Stored(t.Name))); } App.I.Dialog(T("unit.template"), Ui.Scroll(box), new(520, 520)); }
    static string ModeIcon(Division d) => d.Drill ? "drill" : d.Mode switch { DivMode.March => "right", DivMode.Rail => "train", DivMode.Embark or DivMode.Sail or DivMode.Land => "ship", DivMode.Attack => d.Assist ? "target" : "sword", DivMode.Retreat => "exile", DivMode.Training => "star", _ => d.Entrench > 5 ? "fort" : "" };
    Control UnitRow(Division d, bool planned)
    {
        bool on = M.Units.Contains(d.Id); var st = W.Land.Stats(d); int men = (int)Math.Min(1000, d.Men * 1000 / Math.Max(1, st.Men)), eq = Math.Min(1000, W.Land.EquipmentRatio(d)); int rank = d.Exp >= 750 ? 3 : d.Exp >= 450 ? 2 : d.Exp >= 250 ? 1 : 0; var name = Cut(Tx.Stored(d.Name), 13, on ? Ui.Gold : null);
        var row = Gap_(Ui.H(new UprightBar { Value = d.Cohesion / 100000f, Bar = new("6FC25C") }, new UprightBar { Value = Math.Min(men, eq) / 1000f, Bar = new("E09A3C") }, Ui.Icon(WorldMap.TypeOf(M.TemplateOf(d)), 18, Ui.Accent), name, d.Mode == DivMode.Training ? Ui.L(Tx.Pm(d.Training), 11, Ui.Soft) : null, planned && d.Order < 0 && d.Mode != DivMode.Training ? Ui.L("!", 15, Ui.Gold, false, true).Tip(T("ar.no_orders")) : null, d.Note != "" ? Ui.Icon("warn", 14, Ui.Bad) : null, rank > 0 ? Ui.Icon("chevron" + rank, 15, Ui.Gold) : null, d.Supply < 500 ? Ui.Icon("truck", 14, Ui.Bad) : null, ModeIcon(d) is { Length: > 0 } ic ? Ui.Icon(ic, 15, d.Mode == DivMode.Attack ? Ui.Bad : null) : null), 5);
        var b = Ui.CardButton(row, () => { if (ShiftDown || CtrlDown) { if (!M.Units.Remove(d.Id)) M.Units.Add(d.Id); } else M.Units = [d.Id]; _forcesShown = _generalsShown = ""; BuildOps(); BuildGenerals(); M.QueueRedraw(); MarkDirty(); Callable.From(RefreshSide).CallDeferred(); }, $"{Tx.Stored(d.Name)}\n{Tx.Stored(M.TemplateOf(d)?.Name ?? "–")}\n{T("divm." + d.Mode)}{(d.Sector >= 0 ? " – " + Tx.Sector(d.Sector) : "")}\n{T("unit.cohesion")}: {Tx.Pm(d.Cohesion / 100)}\n{T("unit.men")}: {Tx.Pm(men)}\n{T("unit.equipment")}: {Tx.Pm(eq)}\n{T("unit.supply")}: {Tx.Pm(d.Supply)}\n{T("unit.exp")}: {Tx.Pm(d.Exp)}" + (d.Plan > 0 ? "\n" + T("ar.planning") + ": +" + Tx.Pm(d.Plan) : "") + (d.Note == "" ? "" : "\n✕ " + T(d.Note)) + "\n\n" + T("ar.row_how"), on, null, 3).Expand(); b.FocusMode = FocusModeEnum.None;
        b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true } k && (k.DoubleClick && k.ButtonIndex == MouseButton.Left || k.ButtonIndex == MouseButton.Right)) { if (k.ButtonIndex == MouseButton.Right) Select(new("unit", d.Id)); if (d.Sector >= 0) M.FlyTo(M.SectorPos(d.Sector), Math.Max(M.Zoom, 24)); } }; return b;
    }
    Control ArmyReasons(Army a)
    {
        var m = Boss(a.Commander); var (n, max) = Load_(a); var l = W.Plans.UnitsOf(C, a).Where(d => d.Sector >= 0).ToList(); var v = Ui.V(Ui.H2(T("ar.planning")), Row("ar.plan_cap", "+" + Tx.Pm(W.Plans.BonusCap(C, a))), Row("ar.plan_now", "+" + Tx.Pm(l.Count == 0 ? 0 : (int)l.Average(d => d.Plan))), Note(T("ar.plan_note"))); if (n > max) v.AddChild(Ui.L(T("ar.over", n, max), 13, Ui.Bad, true)); if (m == null) v.AddChild(Ui.L(T("ar.no_leader"), 13, Ui.Bad, true)); if (a.Parent >= 0 && C.Armies.Find(x => x.Id == a.Parent) is { } g) v.AddChild(Note(T("ar.under", Tx.Stored(g.Name), Boss(g.Commander)?.Name ?? T("ui.vacant"))));
        if (a.Plans.Count > 0) { v.AddChild(Ui.H2(T("ar.plans"))); foreach (var p in a.Plans) { var q = p; int k = W.Plans.UnitsOf(p.Id).Count; v.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Icon(PlanIcon(p.Kind), 18), Gap_(Ui.V(Cut(T("planm." + p.Kind), 13, null, true), Cut(p.Note != "" ? T(p.Note) : T("plan.ready_pct", p.Ready / 10), 12, p.Note is "" or "plan.ready" or "plan.preparing" or "plan.gathering" or "plan.at_sea" ? Ui.Soft : Ui.Bad)), 0).Expand(), p.Kind == PlanKind.Offensive ? null : Fig("soldier", k.ToString(), T("ar.divisions"))), 7), () => PlanCard(a, q), T("planm." + p.Kind), false, null, 4)); } }
        if (l.Count > 0) { v.AddChild(Ui.H2(T("unit.weakest"))); foreach (var d in l.OrderBy(d => W.Land.Readiness(d)).Take(6)) { v.AddChild(Ui.L(Tx.Stored(d.Name) + " " + Tx.Pm(W.Land.Readiness(d)), 14, null, false, true)); v.AddChild(Ui.L(SupplyTip(d), 12, Ui.Soft, true)); } } return v;
    }
    static string PlanIcon(PlanKind k) => k switch { PlanKind.Front => "front", PlanKind.Offensive => "offensive", PlanKind.Spearhead => "spearhead", PlanKind.Fallback => "fallback", PlanKind.Area => "area", PlanKind.Invasion => "invasion", _ => "paradrop" };
    /// <summary>One order of a plan: who carries it out, how far it is prepared and what stands in its way.</summary>
    void PlanCard(Army a, BattlePlan p0)
    {
        int id = p0.Id; (Army army, BattlePlan plan)? P() => Pointed(id); var i = Make(new("plan", id), T("planm." + p0.Kind), PlanIcon(p0.Kind)); i.State = () =>
        {
            if (P() is not { } f) return Note(T("plan.unknown")); var p = f.plan; var l = W.Plans.UnitsOf(id); var v = Gap_(Ui.V(p.Title is { Length: > 0 } title ? Gap_(Ui.H(Cut(Tx.Stored(title), 15, Ui.Gold, true), Ui.IconButton("design", T("plan.rename"), () => AskText(T("plan.rename"), Tx.Stored(title), n => Do("plan", ("action", "title"), ("id", id), ("name", n))), 15)), 6) : null, Ui.CardButton(Gap_(Ui.H(new ColorRect { Color = new(f.army.Colour), CustomMinimumSize = new(5, 26) }, Cut(Tx.Stored(f.army.Name), 14, null, true), Ui.Icon("right", 14)), 8), () => SelectArmy(f.army, false), "", false, null, 4), BigBar("clock", T("plan.prepared"), p.Ready, Ui.Bar), Row("ar.divisions", l.Count.ToString()), p.Against >= 0 ? Row("plan.against", Tx.Name(p.Against)) : null, p.Kind == PlanKind.Invasion ? Row("plan.days", T("ui.days", W.Plans.LandingDays(C, f.army, Math.Max(1, l.Count)))) : null, p.Note != "" ? Ui.L(T(p.Note), 13, p.Note is "plan.ready" or "plan.preparing" or "plan.gathering" or "plan.at_sea" ? Ui.Gold : Ui.Bad, true) : null), 6);
            if (p.Kind is not PlanKind.Front and not PlanKind.Area) v.AddChild(Ui.B(T(p.Running ? "plan.stop_one" : p.Kind == PlanKind.Fallback ? "plan.fall_back" : "plan.run_one"), () => Do("plan", ("action", "run"), ("id", id)), "", p.Running ? "pause" : "play", !p.Running)); v.AddChild(Ui.H(Ui.B(T("plan.pick_units"), () => { M.Units = [.. l.Select(d => d.Id)]; Reselect(); }, "", "soldier", false, l.Count > 0).Expand(), Ui.B(T("plan.delete"), () => { Do("plan", ("action", "delete"), ("id", id)); SelectArmy(f.army, false); }, "", "trash").Expand())); foreach (var d in l.Take(80)) v.AddChild(UnitRow(d, true)); return v;
        }; Inspect(i);
    }

    // ------------------------------------------------------------- choice of a commander
    public void PickCommander(Army a) => PickBoss("land", a.Group, a.Commander, T("ar.pick_leader") + " – " + Tx.Stored(a.Name), id => Do("army", ("action", "commander"), ("id", a.Id), ("commander", id)));
    void PickBoss(string branch, bool marshals, int now, string title, Action<int> pick)
    {
        var body = Ui.V(); Control d = null!; void Fill()
        {
            Ui.Clear(body); long cost = PlanSystem.HireCost(C); body.AddChild(Gap_(Ui.H(Fig("baton", (C.Command / 1000).ToString(), T("top.command")), Ui.Spacer(), branch == "land" ? Ui.B(T("officer.show"), () => OfficerDialog(Fill), T("officer.show_tip"), "soldier") : null, Ui.B(T(branch == "land" ? "cmdr.hire" : "cmdr.hire_sea", cost / 1000), () => { if (Do("hire", ("branch", branch)).Ok) Fill(); }, T(branch == "land" ? "cmdr.hire_land_tip" : "cmdr.hire_tip"), "plus", true, C.Command >= cost), Ui.B(T("cmdr.nobody"), () => { App.I.CloseTopDialog(); pick(-1); }, "", "close", false, now >= 0)), 8));
            var list = Gap_(Ui.V(), 3); var l = C.Commanders.Where(m => m.Branch == branch).OrderByDescending(m => m.Id == now).ThenByDescending(m => !marshals || m.Marshal).ThenByDescending(PlanSystem.LevelOf).ThenByDescending(m => m.Mobile + m.Defence + m.Planning + m.Logistics).ToList(); foreach (var m in l)
            {
                var x = m; string post = branch == "land" ? C.Armies.Find(a => a.Commander == m.Id) is { } ar ? Tx.Stored(ar.Name) : "" : C.Fleets.Find(f => f.Commander == m.Id) is { } fl ? Tx.Stored(fl.Name) : ""; bool can = !marshals || m.Marshal; Control? up = branch == "land" && !m.Marshal ? Ui.B(T("cmdr.promote", Natures.PromoteCost(x) / 1000), () => { if (Do("promote", ("id", x.Id)).Ok) Fill(); }, T("cmdr.promote_tip"), "medal", false, C.Command >= Natures.PromoteCost(x)) : null; if (up != null) up.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                var b = Ui.CardButton(Gap_(Ui.H(Pic(Art.Portrait(m.Name, branch == "land" ? "army" : "navy", 60), 45, 60), Ui.L(PlanSystem.LevelOf(m).ToString(), 22, Ui.Gold, false, true).Min(26).Tip(T("cmdr.level", PlanSystem.LevelOf(m))), Gap_(Ui.V(Cut(m.Name + (m.Marshal ? "  ★" : ""), 14, can ? null : Ui.Soft, true), Skills(m, 9), Gap_(Ui.H(Learned(m, Fill), Cut(post == "" ? T("ar.unused") : post, 11, post == "" ? Ui.Soft : Ui.Accent)), 5)), 2).Expand(), up), 8), () => { if (!can) { App.I.Toast(T("army.needs_marshal"), true); return; } App.I.CloseTopDialog(); pick(x.Id); }, BossTip(m), m.Id == now, null, 5); list.AddChild(b);
            }
            if (l.Count == 0) list.AddChild(Note(T("cmdr.none"))); body.AddChild(Ui.Scroll(list));
        }
        Fill(); body.Expand(true); d = App.I.Dialog(title, body, new(640, 620)); _ = d;
    }
    void PickLook(Army a)
    {
        var cs = Flow(4); foreach (var c in Colours) { var x = c; var b = Ui.CardButton(new ColorRect { Color = new(c), CustomMinimumSize = new(44, 30) }, () => Do("army", ("action", "look"), ("id", a.Id), ("colour", x)), c, a.Colour == c, null, 4); cs.AddChild(b); } var bs = Flow(4); foreach (var g in Badges) { var x = g; bs.AddChild(Ui.CardButton(Ui.Icon(g, 30), () => Do("army", ("action", "look"), ("id", a.Id), ("badge", x)), "", a.Badge == g, null, 7)); } App.I.Dialog(T("ar.look"), Ui.V(Ui.H2(T("ar.colour")), cs, Ui.H2(T("ar.badge")), bs), new(420, 340));
    }

    // ------------------------------------------------------------- cards of generals
    /// <summary>Field marshals with their armies, then the others. A click chooses the army, Shift adds it, the right button gives it the chosen divisions, a second click opens the choice of a commander.</summary>
    void BuildGenerals()
    {
        if (_generals == null || Observer) return; var count = new Dictionary<int, int>(); var lit = new HashSet<int>(); var fight = new HashSet<int>(); foreach (var d in W.S.Divisions) if (d.Country == Me && d.Army >= 0) { count[d.Army] = count.GetValueOrDefault(d.Army) + 1; if (M.Units.Contains(d.Id)) lit.Add(d.Army); if (d.Mode == DivMode.Attack) fight.Add(d.Army); }
        var order = new List<(Army a, Army? up)>(); foreach (var g in C.Armies.Where(a => a.Group)) { order.Add((g, null)); foreach (var x in C.Armies.Where(a => a.Parent == g.Id)) order.Add((x, g)); } foreach (var a in C.Armies.Where(a => !a.Group && C.Armies.All(g => g.Id != a.Parent)).OrderBy(a => count.GetValueOrDefault(a.Id) == 0)) order.Add((a, null)); int max = Math.Clamp(_generalRoom - 1, 0, 20);
        string sig = max + "|" + M.Army + "|" + string.Join(";", order.Take(max + 1).Select(x => $"{x.a.Id},{x.a.Commander},{x.a.Colour},{x.a.Badge},{x.a.Name},{count.GetValueOrDefault(x.a.Id)},{lit.Contains(x.a.Id)},{fight.Contains(x.a.Id)},{x.a.Running},{x.a.Exercise},{Attacks(x.a)},{LandSystem.LimitOf(x.a)}")); if (sig == _generalsShown) return; _generalsShown = sig; Ui.Clear(_generals);
        foreach (var (a, up) in order.Take(max)) _generals.AddChild(GeneralCard(a, up, a.Group ? C.Armies.Count(x => x.Parent == a.Id) : count.GetValueOrDefault(a.Id), lit.Contains(a.Id) || M.Army == a.Id, fight.Contains(a.Id))); if (order.Count > max && max > 0) { var more = Ui.B("+" + (order.Count - max), () => OpenBook("army", "command"), T("ar.more")); more.Metal("", 4, 2); more.SizeFlagsVertical = SizeFlags.ShrinkEnd; _generals.AddChild(more); }
        var add = Ui.IconButton("plus", T("cmd.new_army") + "\n" + T("ar.new_how"), () => { if (M.Units.Count > 0) NewArmy([.. M.Units]); else NewArmy([]); }, 20); add.CustomMinimumSize = new(38, 60); add.SizeFlagsVertical = SizeFlags.ShrinkEnd; _generals.AddChild(add); Callable.From(Arrange).CallDeferred();
    }
    static bool Attacks(Army a) => a.Plans.Any(p => p.Kind is PlanKind.Offensive or PlanKind.Spearhead or PlanKind.Invasion or PlanKind.Paradrop);
    Control GeneralCard(Army a, Army? up, int n, bool on, bool fight)
    {
        var cm = Boss(a.Commander); int max = a.Group ? LandSystem.GroupLimit : LandSystem.LimitOf(a); bool attack = Attacks(a); var go = new Button { CustomMinimumSize = new(52, 16), Icon = Icons.Get(a.Running ? "pause" : attack ? "play" : a.Exercise > 0 ? "drill" : a.Badge, 11, attack || a.Running ? Colors.White : null), IconAlignment = HorizontalAlignment.Center, FocusMode = FocusModeEnum.None, TooltipText = a.Running ? T("ops.stop") : attack ? T("ops.run") : Tx.Stored(a.Name) }; go.Metal(a.Running ? "copper" : attack ? "green" : "", 2, 0); go.Pressed += () => { if (attack || a.Running) { App.I.Audio?.Play("click"); Do("army", ("action", "run"), ("id", a.Id)); _generalsShown = ""; BuildGenerals(); BuildOps(); } else SelectArmy(a, true); };
        var pic = Ui.Img(Art.Portrait(cm?.Name ?? "", "army", 62), 47); var num = Ui.L($"{n}/{max}", 12, n > max ? Ui.Bad : Ui.Gold, false, true); num.HorizontalAlignment = HorizontalAlignment.Center; var v = Gap_(Ui.V(new ColorRect { Color = new(a.Colour), CustomMinimumSize = new(48, 4) }, pic, Gap_(Ui.H(Ui.Icon(fight ? "sword" : a.Group ? "podium" : "soldier", 13, fight ? Ui.Bad : null), num), 3)), 1); ((HBoxContainer)v.GetChild(2)).Alignment = BoxContainer.AlignmentMode.Center;
        var b = Ui.CardButton(v, () => { if (M.Army == a.Id && !ShiftDown && M.Units.Count > 0) PickCommander(a); else SelectArmy(a, false, ShiftDown); }, Tx.Stored(a.Name) + "\n" + (cm != null ? BossTip(cm) : T("ui.vacant")) + "\n" + T(a.Group ? "ar.group_load" : "ar.load", n, max) + (up != null ? "\n" + T("ar.under", Tx.Stored(up.Name), Boss(up.Commander)?.Name ?? T("ui.vacant")) : "") + "\n\n" + T("ar.card_how"), on, a.Group ? Skin.Green(4) : Skin.Strip(4), 4); b.FocusMode = FocusModeEnum.None;
        b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && M.Units.Count > 0 && !a.Group) { Do("army", ("action", "assign"), ("id", a.Id), ("units", M.Units)); M.Army = -1; SyncArmy(); Reselect(); } else if (e is InputEventMouseButton { Pressed: true, DoubleClick: true, ButtonIndex: MouseButton.Left }) SelectArmy(a, true); }; var box = Gap_(Ui.V(go, b), 1); box.SizeFlagsVertical = SizeFlags.ShrinkEnd; return box;
    }
    public void SelectArmy(Army a) => SelectArmy(a, true);
    public void SelectArmy(Army a, bool fly, bool add = false)
    {
        Wings.Clear(); Ships.Clear(); var l = W.Plans.UnitsOf(C, a).Where(d => d.Sector >= 0 && d.Mode != DivMode.Training).ToList(); if (!add) M.Units.Clear(); foreach (var d in l) M.Units.Add(d.Id); if (!add) StopTools(); M.Army = a.Id; if (fly && l.Count > 0) M.FlyTo(M.SectorPos(l[0].Sector), Math.Max(M.Zoom, 18)); if (add) SyncArmy(); Select(add && Chosen == null ? new("units", M.Units.Min()) : new("army", Chosen?.Id ?? a.Id)); Guard();
    }

    // ------------------------------------------------------------- bar of the battle plan
    Button Op(string icon, string tip, Action a, bool on = false, bool ok = true, int w = 34) { var b = Ui.IconButton(icon, tip, a, _slim ? 17 : 22).On(ok); b.CustomMinimumSize = new(_slim ? Math.Min(w, 23) : w, 32); b.FocusMode = FocusModeEnum.None; if (on) b.Metal("copper", 2, 2); return b; }
    static Control Rule() => new ColorRect { Color = new(0, 0, 0, 0.55f), CustomMinimumSize = new(2, 28), SizeFlagsVertical = SizeFlags.ShrinkCenter };
    void BuildOps()
    {
        if (_ops == null) return; string sig; if (Wings.Count > 0) sig = AirSig(); else if (Ships.Count > 0) sig = NavalSig(); else if (Chosen is { } x && !Observer) sig = $"a{x.Id},{x.Stance},{x.Tight},{x.Exercise},{x.Running},{x.Ability},{x.AbilityUntil},{x.Plans.Count},{string.Join("+", x.Plans.Select(p => p.Ready / 20 + p.Note + p.Guard))},{_draw},{_touch},{_editing},{_fly},{C.Command / 1000},{M.Units.Count},{x.Name},{x.Commander},{BonusNow(x)},{x.Plans.Find(p => p.Title != null)?.Title}"; else sig = "";
        if (sig == _opsShown) return; _opsShown = sig; Ui.Clear(_ops); _ops.Visible = sig != ""; if (sig == "") { Callable.From(Arrange).CallDeferred(); return; } var v = Gap_(Ui.V(), 3); _ops.AddChild(v); if (Wings.Count > 0) AirBar(v); else if (Ships.Count > 0) NavalBar(v); else PlanBar(v, Chosen!); Callable.From(Arrange).CallDeferred();
    }
    int BonusNow(Army a) { int n = 0, s = 0; foreach (var d in W.Plans.UnitsOf(C, a)) { n++; s += d.Plan; } return n == 0 ? 0 : s / n / 10; }
    void PlanBar(VBoxContainer v, Army a)
    {
        string K(string act, bool shift = false) => "  [" + (shift ? "Shift+" : "") + KeyText(act) + "]"; string D(PlanKind k) => T("planm." + k) + "{0}\n" + T("planm." + k + ".d"); bool attack = Attacks(a), area = a.Plans.Any(p => p.Kind == PlanKind.Area); int sel = M.Units.Count;
        // flyouts above the bar
        if (_fly is "stance" or "tight") { var f = Gap_(Ui.H(), 3); f.Alignment = BoxContainer.AlignmentMode.Center; for (int i = 0; i < 3; i++) { int n = i; string key = _fly; f.AddChild(Ui.B(T($"ops.{key}{i}"), () => { Do("army", ("action", key), ("id", a.Id), ("value", n)); _fly = ""; BuildOps(); }, T($"ops.{key}{i}.d"), key == "stance" ? "chevron" + (i + 1) : new[] { "loose", "steady", "rigid" }[i]).Also(b => { if ((key == "stance" ? a.Stance : a.Tight) == n) b.Metal("copper", 8, 4); })); } v.AddChild(f); }
        if (area && a.Plans.Find(p => p.Kind == PlanKind.Area) is { } g) { var f = Gap_(Ui.H(), 2); f.Alignment = BoxContainer.AlignmentMode.Center; string[] ic = ["town", "anchor", "ship", "plane", "fort", "rail"]; for (int i = 0; i < 6; i++) { int bit = 1 << i; f.AddChild(Op(ic[i], T("ops.guard" + i), () => { if ((g.Guard ^ bit) != 0) Do("plan", ("action", "guard"), ("id", g.Id), ("value", g.Guard ^ bit)); BuildOps(); }, (g.Guard & bit) != 0)); } v.AddChild(f); }
        // name of the operation, readiness, special orders of the general
        if (a.Plans.Find(p => p.Title is { Length: > 0 }) is { } named) { var nb = Ui.B(Tx.Stored(named.Title!) + " · " + Tx.Stored(a.Name), () => AskText(T("plan.rename"), Tx.Stored(named.Title!), n => { Do("plan", ("action", "title"), ("id", named.Id), ("name", n)); BuildOps(); }), T("plan.rename")); nb.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; nb.FocusMode = FocusModeEnum.None; nb.AddThemeColorOverride("font_color", Ui.Gold); v.AddChild(nb); }
        var head = Gap_(Ui.H(new ColorRect { Color = new(a.Colour), CustomMinimumSize = new(5, 24) }, Ui.Icon(a.Badge, 20).Tip(Tx.Stored(a.Name)), a.Plans.Any(p => p.Title is { Length: > 0 }) ? Ui.Spacer() : Cut(T(a.Plans.Count == 0 ? "ops.no_plan" : a.Running ? "ops.running" : "ops.plan_of", Tx.Stored(a.Name)), 13, null, true)), 6); if (attack) head.AddChild(Fig("clock", "+" + BonusNow(a) + " %", T("ar.planning") + "\n" + T("ar.plan_note"))); head.AddChild(Fig("baton", (C.Command / 1000).ToString(), T("top.command"))); foreach (var (ab, ic, by) in PlanSystem.Abilities) { var y = ab; string shut = W.Plans.Closed(C, a, ab); if (shut != "" && a.Ability != ab) { var no = Ui.IconButton(ic, T("ability." + ab) + "\n" + T("ability." + ab + ".d") + "\n✕ " + T("ability.by", T("talent." + by)), () => { }, 13).On(false); no.CustomMinimumSize = new(20, 24); no.FocusMode = FocusModeEnum.None; head.AddChild(no); continue; } bool run = a.Ability == ab && a.AbilityUntil > W.Hour; var b = Ui.IconButton(ic, T("ability." + ab) + "\n" + T("ability." + ab + ".d") + "\n" + (run ? T("ability.left", Tx.Days(a.AbilityUntil - W.Hour)) : T("ability.cost", W.Plans.AbilityCost(C, a, ab) / 1000)), () => { Do("army", ("action", "ability"), ("id", a.Id), ("ability", y)); BuildOps(); }, 15).On(run || a.Commander >= 0 && a.AbilityUntil <= W.Hour && C.Command >= W.Plans.AbilityCost(C, a, ab)); b.CustomMinimumSize = new(26, 24); b.FocusMode = FocusModeEnum.None; if (run) b.Metal("green", 2, 2); head.AddChild(b); }
        var go = Ui.B(T(a.Running ? "ops.stop_short" : "ops.run_short"), () => { Do("army", ("action", "run"), ("id", a.Id)); _generalsShown = ""; BuildOps(); BuildGenerals(); }, T(a.Running ? "ops.stop" : "ops.run"), a.Running ? "pause" : "play", !a.Running, attack || a.Running); if (a.Running) go.Metal("copper", 10, 4); go.FocusMode = FocusModeEnum.None; head.AddChild(go); v.AddChild(head);
        // tools in the order of the staff table
        Button Draw_(PlanKind k, string key, bool shift = false, bool ok = true) => Op(PlanIcon(k), string.Format(D(k), key == "" ? "" : K(key, shift)), () => StartDraw(k), _draw == k, ok); var r = Gap_(Ui.H(), 2); r.Alignment = BoxContainer.AlignmentMode.Center; foreach (var c in new Control[]
        {
            Op("drill", T("ops.exercise") + K("ord_exercise") + "\n" + T("ops.exercise.d"), () => { Do("army", ("action", "exercise"), ("id", a.Id), ("value", ShiftDown ? a.Exercise == 2 ? 0 : 2 : a.Exercise > 0 ? 0 : 1)); BuildOps(); }, a.Exercise > 0), Op("chevron" + (a.Stance + 1), T("ops.stance") + ": " + T("ops.stance" + a.Stance) + "\n" + T("ops.stance" + a.Stance + ".d"), () => { _fly = _fly == "stance" ? "" : "stance"; BuildOps(); }, _fly == "stance"), Op(new[] { "loose", "steady", "rigid" }[a.Tight], T("ops.tight") + ": " + T("ops.tight" + a.Tight) + "\n" + T("ops.tight" + a.Tight + ".d"), () => { _fly = _fly == "tight" ? "" : "tight"; BuildOps(); }, _fly == "tight"), Rule(),
            Draw_(PlanKind.Invasion, "", false, !area), Draw_(PlanKind.Paradrop, "", false, !area), Rule(), Draw_(PlanKind.Front, "ord_front", false, !area), Draw_(PlanKind.Offensive, "ord_attack", false, !area), Draw_(PlanKind.Spearhead, "ord_attack", true, !area), Rule(), Draw_(PlanKind.Fallback, "ord_fallback", false, !area), Draw_(PlanKind.Area, "ord_area", false, a.Plans.Count == 0 || area), Rule(),
            Op("assign", T("tool.Assign") + "\n" + T("tool.Assign_how"), () => SetTouch(Touch.Assign), _touch == Touch.Assign, sel > 0 && a.Plans.Count > 0), Op("unassign", T("tool.Unassign") + "  [Ctrl+" + KeyText("ord_hold") + "]\n" + T("tool.Unassign_how"), () => Do("plan", ("action", "assign"), ("id", -1), ("units", M.Units)), false, sel > 0 && a.Plans.Count > 0), Rule(), Op("design", T("tool.Edit") + "\n" + T("tool.Edit_how"), () => SetTouch(Touch.Edit), _touch == Touch.Edit, a.Plans.Count > 0 && !area), Rule(),
            Op("trash", T("tool.Delete") + K("ord_delete") + "\n" + T("tool.Delete_how"), () => { if (ShiftDown) { Do("plan", ("action", "clear"), ("army", a.Id)); StopTools(); Guard(); BuildOps(); } else SetTouch(Touch.Delete); }, _touch == Touch.Delete, a.Plans.Count > 0),
        }) r.AddChild(c); v.AddChild(r);
        var bad = a.Plans.Where(p => p.Note is not ("" or "plan.ready" or "plan.preparing" or "plan.gathering" or "plan.at_sea")).Select(p => T("planm." + p.Kind) + ": " + T(p.Note)).FirstOrDefault(); if (bad != null) { var w = Cut(bad, 12, Ui.Bad); w.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(w); }
    }
}

/// <summary>Thin standing bar at the edge of a row.</summary>
public partial class UprightBar : Control
{
    public float Value; public Color Bar;
    public UprightBar() { CustomMinimumSize = new(5, 20); SizeFlagsVertical = SizeFlags.Fill; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() { DrawRect(new(Vector2.Zero, Size), Ui.Shade); float h = (Size.Y - 2) * Math.Clamp(Value, 0, 1); DrawRect(new(1, Size.Y - 1 - h, Size.X - 2, h), Bar); }
}
