using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Navy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Designer of ships from modules, refits, and the choice of preferred battle tactics.</summary>
public partial class WorldScreen
{
    ShipClass _sCls = ShipClass.Destroyer; int _sFrom; string[] _sFit = []; string _sName = ""; bool _sLoad = true;
    Button SlotButton_(Texture2D? pic, string tip, Action act, Action? clear, int w, int h, bool lit = false) { var b = new Button { Icon = pic ?? Icons.Get("plus", 13, new Color(Ui.Soft, 0.6f)), TooltipText = tip, CustomMinimumSize = new(w, h), IconAlignment = HorizontalAlignment.Center, FocusMode = FocusModeEnum.None }; b.Bare(pic == null ? Skin.Slot(2) : lit ? Skin.PlateLit(2) : Skin.Plate(2), Skin.PlateLit(2)); b.Pressed += () => { App.I.Audio?.Play("click"); act(); }; if (clear != null) b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) { clear(); RebuildBook(); } }; return b; }
    string ModuleTip(ModuleDef m)
    {
        var p = new List<string>(); void A(string k, int v, string unit = "") { if (v != 0) p.Add($"{T(k)} {v.ToString("+0;-0")}{unit}"); } A("sd.attack", m.Attack); A("sd.torpedo", m.Torpedo); A("sd.anti_sub", m.AntiSub); A("sd.anti_air", m.AntiAir); A("sd.planes", m.Planes); A("sd.speed", m.Speed); A("sd.detection", m.Detection); A("sd.stealth", m.Stealth); A("sd.mines", m.Mines); A("sd.sweep", m.Sweep); A("sd.hull", m.HullShare / 10, " %"); A("sd.range", m.RangeShare / 10, " %"); A("sd.fuel", m.FuelShare / 10, " %"); A("sd.work", m.WorkShare / 10, " %"); A("sd.work", m.Work);
        string no = W.Yards.Locked(C, m); return T("mod." + m.Id) + "\n" + (p.Count == 0 ? T("sd.plain") : string.Join("\n", p)) + (no == "" ? "" : "\n✕ " + (no == "yard.tech" ? T("sd.need", T("tech." + m.Tech)) : T("sd.year", m.Year)));
    }
    static int GradeOf(ModuleDef m) => char.IsDigit(m.Id[^1]) ? m.Id[^1] - '0' : 0;
    static Texture2D ModulePic(ModuleDef m, int size, bool ok = true) => Art.Emblem(m.Icon, size, !ok ? "grey" : GradeOf(m) switch { >= 3 => "green", 2 => "blue", _ => "bronze" });
    /// <summary>Modules that fit a slot, the unknown ones greyed out with the missing research.</summary>
    void PickModule(SlotDef s, int at)
    {
        var v = Gap_(Ui.V(), 3); void Put(string id) { _sFit[at] = id; App.I.CloseTopDialog(); RebuildBook(); } if ((!s.Fixed || s.Optional) && _sFit[at] != "") v.AddChild(Ui.B(T("sd.empty_slot"), () => Put(""), "", "trash"));
        foreach (string kind in s.Kinds) foreach (var m in W.Rules.Modules.Where(m => m.Kind == kind)) { var x = m; bool ok = W.Yards.Locked(C, m) == ""; var tip = ModuleTip(m); v.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(ModulePic(m, 34, ok), 34), Gap_(Ui.V(Cut(T("mod." + m.Id), 14, ok ? null : Ui.Soft, true), Cut(string.Join(" · ", tip.Split('\n').Skip(1)), 11, ok ? Ui.Soft : Ui.Bad)), 1).Expand(), _sFit[at] == m.Id ? Ui.Icon("check", 18, Ui.Good) : null), 9), () => { if (ok) Put(x.Id); else App.I.Toast(tip.Split('\n')[^1], true); }, tip, _sFit[at] == m.Id, null, 5)); }
        App.I.Dialog(T("slot." + s.Name), Ui.Scroll(v), new(600, 480));
    }
    Control ShipDesignPage()
    {
        if (W.Yards.Hull(_sCls) is not { } hull) return Note(T("yard.class")); if (_sFrom != 0 && W.Yards.Find(C, _sFrom) is not { Retired: false }) { _sFrom = 0; _sLoad = true; }
        if (_sLoad || _sFit.Length != hull.Slots.Length) { _sFit = [.. W.Yards.Fit(C, _sCls, _sFrom)]; _sName = _sFrom == 0 ? T("sd.new_name", C.ShipDesigns.Count(d => d.Class == _sCls) + 1) : Tx.Stored(W.Yards.Find(C, _sFrom)!.Name); _sLoad = false; }
        var kinds = Flow(3); for (int k = 0; k < (int)ShipClass.Transport; k++) { var cls = (ShipClass)k; int own = W.S.Ships.Count(s => s.Country == Me && s.Class == cls); var b = Ui.CardButton(Gap_(Ui.V(Pic(Art.Ship(cls, 22), 70, 22), Centre(Ui.L(own.ToString(), 11, Ui.Soft))), 1), () => { _sCls = cls; _sFrom = C.ActiveShip[(int)cls]; _sLoad = true; RebuildBook(); }, T("ship." + cls) + $" ({own})", cls == _sCls, null, 3); kinds.AddChild(b); }
        var list = C.ShipDesigns.Where(d => d.Class == _sCls && !d.Retired).ToList(); int used = C.ActiveShip[(int)_sCls]; string Mark(int id) => id == used ? " ✓" : ""; int Built(int id) => W.S.Ships.Count(s => s.Country == Me && s.Class == _sCls && s.Design == id);
        var pick = Gap_(Ui.H(Ui.Choice(list.Select(d => $"{Tx.Stored(d.Name)} ({Built(d.Id)}){Mark(d.Id)}").Prepend($"{T("sd.standard")} ({Built(0)}){Mark(0)}"), list.FindIndex(d => d.Id == _sFrom) + 1, i => { _sFrom = i == 0 ? 0 : list[i - 1].Id; _sLoad = true; RebuildBook(); }).Expand(), Ui.B(T(_sFrom == used ? "ds.used" : "ds.use"), () => { if (Do("ship_use", ("class", (int)_sCls), ("id", _sFrom)).Ok) RebuildBook(); }, T("sd.use_tip"), _sFrom == used ? "check" : "", _sFrom == used, _sFrom != used)), 4);
        var old = W.Yards.Fit(C, _sCls, _sFrom); int cost = W.Yards.Price(old, _sFit); var nm = new LineEdit { Text = _sName, MaxLength = 40 }.Expand(); nm.TextChanged += x => _sName = x;
        // custom slots above the drawing, fixed ones below it
        var fix = Flow(3); var free = Flow(3); for (int i = 0; i < hull.Slots.Length; i++)
        {
            int at = i; var s = hull.Slots[i]; var m = W.Yards.Module(_sFit[i]); Button b; bool must = s.Fixed && !s.Optional; if (!W.Yards.Open(C, s)) { b = new Button { Icon = Icons.Get("lock", 18, new Color(Ui.Soft, 0.7f)), Disabled = true, IconAlignment = HorizontalAlignment.Center, CustomMinimumSize = new(62, 48), TooltipText = T("sd.locked", T("tech." + s.Tech)) }; b.Bare(Skin.Slot(2), Skin.Slot(2)); }
            else b = SlotButton_(m == null ? null : ModulePic(m, 38), T("slot." + s.Name) + (m == null ? "\n" + T("sd.empty") : "\n" + ModuleTip(m)) + "\n\n" + T(must ? "sd.slot_fixed" : "sd.slot_free"), () => PickModule(s, at), must ? null : () => _sFit[at] = "", 62, 48, _sFit[i] != old[i]); (s.Fixed ? fix : free).AddChild(b);
        }
        var a = W.Yards.Compute(_sCls, _sFit); var o = W.Yards.Compute(_sCls, old); var st = Gap_(Ui.V(Centre(Ui.Typed(T("sd.values"), 15))), 4); VBoxContainer part = null!; void Part(string k) { part = Gap_(Ui.V(Ui.Typed(T(k), 13)), 1).Expand(); } void S(string k, long v, long w, string unit = "", bool less = false) { var h = (HBoxContainer)Ui.TypedRow(T(k), Tx.N(v) + unit); if (v != w) h.AddChild(Ui.Typed((v - w).ToString("+#,0;-#,0"), 11, false, v > w != less ? new("2F5A22") : new("8C1F12"))); part.AddChild(h); }
        Part("sd.base"); S("sd.hull", a.Hull, o.Hull); S("sd.speed", a.Speed, o.Speed); S("sd.range", a.Range, o.Range, " km"); S("sd.fuel", a.Fuel, o.Fuel, "", true); part.AddChild(Ui.TypedRow(T("sd.crew"), Tx.N(a.Crew * 10L))); st.AddChild(part); Part("sd.combat"); S("sd.attack", a.Attack, o.Attack); S("sd.torpedo", a.Torpedo, o.Torpedo); S("sd.anti_sub", a.AntiSub, o.AntiSub); S("sd.anti_air", a.AntiAir, o.AntiAir); S("sd.planes", a.Planes, o.Planes); st.AddChild(part); Part("sd.other"); S("sd.detection", a.Detection, o.Detection); S("sd.stealth", a.Stealth, o.Stealth); S("sd.mines", a.Mines, o.Mines); S("sd.sweep", a.Sweep, o.Sweep); st.AddChild(part); Part("sd.price"); S("sd.work", a.Work, o.Work, "", true); part.AddChild(Ui.TypedRow(T("sd.steel"), Tx.N((long)a.Steel * a.Work / Math.Max(1, W.Rules.Ships[(int)_sCls].Work)))); st.AddChild(part);
        var act = Flow(4); act.AddChild(Ui.B(T("sd.auto"), () => { _sFit = W.Yards.Suggest(C, _sCls); RebuildBook(); }, T("sd.auto_tip"), "gear")); act.AddChild(Ui.B(T("tp2.reset"), () => { _sLoad = true; RebuildBook(); }, "", "repeat", false, cost > 0)); if (_sFrom != 0) act.AddChild(Ui.B(T("sd.retire"), () => { if (Do("ship_retire", ("id", _sFrom)).Ok) { _sFrom = 0; _sLoad = true; RebuildBook(); } }, T("sd.retire_tip"), "trash")); act.AddChild(Ui.B(T("sd.save", cost), () => { if (Do("ship_design", ("class", (int)_sCls), ("name", _sName), ("modules", string.Join(",", _sFit)), ("from", _sFrom), ("use", true)).Ok) { _sFrom = C.ActiveShip[(int)_sCls]; _sLoad = true; RebuildBook(); } }, T("sd.save_tip"), "save", true, cost > 0 && C.NavalExp >= cost));
        // finished ships that lie in a harbour with a yard and were built to another design
        var refit = Gap_(Ui.V(), 3); int n = 0; if (used == _sFrom && cost == 0) foreach (var s in W.S.Ships.Where(s => s.Country == Me && s.Class == _sCls && (s.Refit >= 0 || s.Design != used)).OrderByDescending(s => s.Refit >= 0).ThenBy(s => s.Id)) { if (++n > 40) break; var x = s; int port = W.ForceById.GetValueOrDefault(s.Force)?.Port ?? -1; bool can = port >= 0 && W.S.Regions[port].Admin == Me && W.S.Regions[port].Eff(Bld.Shipyard) >= 300; refit.AddChild(Ui.Card(Gap_(Ui.H(Pic(Art.Ship(s.Class, 18), 60, 18), Cut(Tx.Stored(s.Name), 12).Expand(), Cut(port >= 0 ? Tx.Region(port) : T("sd.at_sea"), 11, Ui.Soft), s.Refit >= 0 ? new MeterBar { Value = s.RefitWork / (double)Math.Max(1, s.RefitNeed), Bar = Ui.Bar, CustomMinimumSize = new(90, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter } : Ui.B(T("sd.refit", Tx.N(W.Yards.RefitCost(C, s, used) / 1000)), () => { if (Do("ship_refit", ("ships", new[] { x.Id }), ("design", used)).Ok) RebuildBook(); }, T(can ? "sd.refit_tip" : port < 0 ? "yard.port" : "yard.no_yard"), "hammer", false, can)), 6), Ui.Plate, 3)); }
        return Split(Ui.Scroll(Gap_(Ui.V(kinds, pick, nm, Bar(T("sd.free"), T("sd.how")), free, new Blueprint { Ship = Art.Ship(_sCls, 96), Seed = (int)_sCls, CustomMinimumSize = new(0, 150) }.Expand(), Bar(T("sd.fixed"), T("sd.how")), fix, act, Ui.L(T("sd.exp", C.NavalExp), 13, C.NavalExp < cost ? Ui.Bad : Ui.Gold), Note(T("sd.how")), Ui.H2($"{T("sd.refits")} ({n})"), refit.Or(n == 0, () => Note(T("sd.no_refit")))), 6)), Ui.Sheet(st, 12), 270);
    }

    // ------------------------------------------------------------- tactics
    static string TacticIcon(string id) => Tactics.Find(id)?.Icon ?? "help";
    /// <summary>Numbers of a tactic, what it cancels and what it needs.</summary>
    public static string TacticTip(string id)
    {
        if (Tactics.Find(id) is not { } t) return ""; var p = new List<string> { T("tac." + id) }; if (t.Att != 0) p.Add(T("tac.att", (t.Att / 10).ToString("+0;-0"))); if (t.Def != 0) p.Add(T("tac.def", (t.Def / 10).ToString("+0;-0"))); if (t.Width != 0) p.Add(T("tac.width", (t.Width / 10).ToString("+0;-0"))); if (t.Beats != "") p.Add(T("tac.beats", T("tac." + t.Beats))); if (Tactics.CounterOf(t) is { } c) p.Add(T("tac.beaten_by", T("tac." + c.Id))); if (t.Next != "") p.Add(T("tac.next", T("tac.phase_" + t.Next))); if (t.Need != "") p.Add(T("tac.needs", T("tac.need_" + t.Need))); return string.Join("\n", p);
    }
    /// <summary>Both chosen tactics in the battle window; the cancelled one is crossed out.</summary>
    Control TacticRow(Battle b)
    {
        Control One(string id, bool att) { if (id == "") return Ui.L(T("tac.unknown"), 12, Ui.Soft).Expand(); bool dead = Tactics.Beaten(b, att); var name = Cut(T("tac." + id), 12, dead ? Ui.Soft : null, true); var pic = Ui.Img(Art.Emblem(dead ? "close" : TacticIcon(id), 30, dead ? "grey" : att ? "red" : "blue"), 30); var text = Gap_(Ui.V(name, Ui.L(dead ? T("tac.cancelled") : "", 10, Ui.Bad)), 0).Expand(); if (!att) { name.HorizontalAlignment = HorizontalAlignment.Right; } var h = att ? Gap_(Ui.H(pic, text), 6) : Gap_(Ui.H(text, pic), 6); return h.Expand().Tip(TacticTip(id) + (dead ? "\n" + T("tac.cancelled") : "")); }
        var row = Gap_(Ui.H(One(b.AttTactic, true), One(b.DefTactic, false)), 8); string phase = T("tac.phase_" + (b.PhaseNow == "" ? "open" : b.PhaseNow)); return Ui.Card(Gap_(Ui.V(Centre(Ui.L(b.End < 0 && b.AttTactic != "" ? phase + " · " + T("tac.left", Math.Max(1, Tactics.Hours - b.TacticAt)) : phase, 11, Ui.Soft)), row), 3), Ui.Deep, 5).Tip(T("tac.how"));
    }
    /// <summary>Button with the preferred tactic of the country or of one general.</summary>
    Button TacticButton(Commander? m, Action? after = null) { string id = m == null ? C.Tactic : m.Tactic; var b = Ui.B(id == "" ? T("tac.none") : T("tac." + id), () => PickTactic(m, after), T(m == null ? "tac.country_tip" : "tac.general_tip") + (id == "" ? "" : "\n\n" + TacticTip(id)), id == "" ? "target" : TacticIcon(id)); b.ClipText = true; return b; }
    public void PickTactic(Commander? m, Action? after = null)
    {
        var body = Ui.V(); void Fill()
        {
            Ui.Clear(body); string now = m == null ? C.Tactic : m.Tactic; body.AddChild(Note(T("tac.how"))); void Set(string id) { if (Do("tactic", ("id", m?.Id ?? -1), ("tactic", id)).Ok) { Fill(); RefreshSide(); after?.Invoke(); } } body.AddChild(Ui.B(T("tac.none"), () => Set(""), "", "close", now == "", now != ""));
            var cols = Gap_(Ui.H(), 8); foreach (bool att in new[] { true, false }) { var v = Gap_(Ui.V(Ui.H2(T(att ? "tac.attack_side" : "tac.defence_side"))), 3).Expand(); foreach (var t in Tactics.Choices.Where(t => t.Attack == att)) { var x = t; v.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(Art.Emblem(t.Icon, 28, att ? "red" : "blue"), 28), Gap_(Ui.V(Cut(T("tac." + t.Id), 13, null, true), Cut(t.Need == "" ? T("tac.always") : T("tac.need_" + t.Need), 11, Ui.Soft)), 0).Expand(), now == t.Id ? Ui.Icon("check", 16, Ui.Good) : null), 6), () => Set(x.Id), TacticTip(t.Id), now == t.Id, null, 4)); } cols.AddChild(v); } body.AddChild(cols);
        }
        Fill(); App.I.Dialog(m == null ? T("tac.country") : T("tac.of", m.Name), Ui.Scroll(body), new(640, 600));
    }
}

/// <summary>Drawing sheet behind the ship: grid, measures and construction circles drawn by the game itself.</summary>
public partial class Blueprint : Control
{
    public Texture2D? Ship; public int Seed;
    public Blueprint() { ClipContents = true; MouseFilter = MouseFilterEnum.Pass; }
    public override void _Draw()
    {
        var z = Size; DrawRect(new(Vector2.Zero, z), new("2C3D52")); var thin = new Color(0.75f, 0.85f, 0.95f, 0.07f); var pen = new Color(0.78f, 0.88f, 0.97f, 0.28f); for (float x = 0; x < z.X; x += 12) DrawLine(new(x, 0), new(x, z.Y), x % 60 == 0 ? new Color(thin, 0.16f) : thin); for (float y = 0; y < z.Y; y += 12) DrawLine(new(0, y), new(z.X, y), y % 60 == 0 ? new Color(thin, 0.16f) : thin);
        if (Ship == null) return; float w = Math.Min(z.X * 0.72f, 420), h = w * Ship.GetHeight() / Ship.GetWidth(); if (h > z.Y * 0.62f) { h = z.Y * 0.62f; w = h * Ship.GetWidth() / Ship.GetHeight(); } var at = new Vector2((z.X - w) / 2, (z.Y - h) / 2 - 4); float line = at.Y + h * 0.78f;
        DrawLine(new(at.X - 26, line), new(at.X + w + 26, line), pen); DrawLine(new(at.X, z.Y - 16), new(at.X + w, z.Y - 16), pen); foreach (float x in new[] { at.X, at.X + w }) DrawLine(new(x, line), new(x, z.Y - 10), pen); for (int i = 1; i < 8; i++) DrawLine(new(at.X + w * i / 8, z.Y - 19), new(at.X + w * i / 8, z.Y - 13), pen);
        for (int i = 0; i < 3; i++) { var c = new Vector2(z.X * (0.1f + 0.4f * ((i + Seed) % 3)), 24); DrawArc(c, 9 + i * 4, 0, Mathf.Tau, 40, pen); DrawLine(c - new Vector2(22, 0), c + new Vector2(22, 0), pen); DrawLine(c - new Vector2(0, 18), c + new Vector2(0, 18), pen); } DrawTextureRect(Ship, new(at, new(w, h)), false); DrawRect(new(Vector2.One, z - Vector2.One * 2), pen, false);
    }
}
