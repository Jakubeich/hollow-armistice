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

/// <summary>Designers of tanks and aircraft: chassis with slots for modules, a drawing that follows them, values on paper and the lines that build the design.</summary>
public partial class WorldScreen
{
    static readonly Good[] TankGoods = [Good.LightTanks, Good.MediumTanks, Good.HeavyTanks];
    sealed class Draft { public Good Good; public int Role, From, Armour, Engine; public string[] Fit = []; public string Name = ""; public bool Load = true; }
    readonly Draft _tank = new() { Good = Good.LightTanks }, _plane = new() { Good = Good.Fighters };
    static Texture2D PartPic(PartDef p, int size, bool ok = true) => Art.Emblem(p.Icon, size, !ok ? "grey" : (char.IsDigit(p.Id[^1]) ? p.Id[^1] - '0' : p.Tech != "" ? 2 : 1) switch { >= 3 => "green", 2 => "blue", _ => "bronze" });
    /// <summary>Picture of a vehicle kind; tanks are drawn after the modules of the design that is being built.</summary>
    Texture2D VehiclePic(Good g, int role, int h, Design? d = null)
    {
        var (f, fit, _, _) = W.Bureau.Fit(C, g, role, d?.Id ?? 0); return f.Plane ? Art.Airframe(f.Id, h) : Art.TankOf(f.Id, fit[0], fit[1], h);
    }
    Texture2D WingPic(AirWing a, int h) => Art.Airframe(W.Bureau.FrameOf(a.Type, a.Role).Id, h);
    string WingKind(AirWing a) => T(W.Bureau.RoleName(a.Type, a.Role));
    static string Tenth(int v) => (v / 10.0).ToString(Math.Abs(v) >= 1000 || v % 10 == 0 ? "0" : "0.#", Words.Numbers);
    static bool Less(Val v) => v is Val.Cost or Val.Fuel or Val.Weight;
    string PartTip(PartDef m, FrameDef f)
    {
        var p = new List<string>(); foreach (var (k, v) in m.Add) p.Add($"{T("val." + k)} {(v > 0 ? "+" : "")}{(k == "Reliability" ? Tenth(v) + " %" : Tenth(v))}"); foreach (var (k, v) in m.Share) p.Add($"{T("val." + k)} {(v > 0 ? "+" : "")}{Tenth(v)} %"); if (m.Kind == "engine_a" && f.Engines > 1) p.Add(T("vd.engines", f.Engines)); foreach (var k in m.Missions) p.Add("+ " + T("airm." + k));
        string no = W.Bureau.Locked(C, m); return T("part." + m.Id) + "\n" + (p.Count == 0 ? T("sd.plain") : string.Join("\n", p)) + (no == "" ? "" : "\n✕ " + (no == "yard.tech" ? T("sd.need", T("tech." + m.Tech)) : T("sd.year", m.Year)));
    }
    /// <summary>Modules for one slot; those that are not known yet are grey and say what is missing.</summary>
    void PickPart(Draft x, FrameDef f, int at)
    {
        var s = f.Slots[at]; var v = Gap_(Ui.V(), 3); void Put(string id) { x.Fit[at] = id; App.I.CloseTopDialog(); RebuildBook(); } if (!s.Fixed && x.Fit[at] != "") v.AddChild(Ui.B(T("sd.empty_slot"), () => Put(""), "", "trash"));
        foreach (string kind in s.Kinds)
        {
            var l = W.Rules.Parts.Where(p => p.Kind == kind && (p.Frames.Length == 0 || p.Frames.Contains(f.Id))).ToList(); if (l.Count == 0) continue; if (s.Kinds.Length > 1) v.AddChild(Ui.H2(T("kind." + kind))); foreach (var m in l)
            {
                var y = m; string no = W.Bureau.Locked(C, m); if (no == "") { var fit = (string[])x.Fit.Clone(); fit[at] = m.Id; no = W.Bureau.Check(C, f, x.Role, fit, x.Armour, x.Engine); if (no is not ("bureau.gun" or "bureau.twice" or "bureau.heavy") && !no.StartsWith("bureau.role")) no = ""; } bool known = W.Bureau.Locked(C, m) == "", ok = known && no != "bureau.twice"; var tip = PartTip(m, f); if (known && no != "") tip += "\n✕ " + T(no);
                v.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Img(PartPic(m, 34, ok), 34), Gap_(Ui.V(Cut(T("part." + m.Id), 14, ok ? null : Ui.Soft, true), Cut(string.Join(" · ", tip.Split('\n').Skip(1)), 11, no == "" ? Ui.Soft : Ui.Bad)), 1).Expand(), x.Fit[at] == m.Id ? Ui.Icon("check", 18, Ui.Good) : null), 9), () => { if (ok) Put(y.Id); else App.I.Toast(tip.Split('\n')[^1], true); }, tip, x.Fit[at] == m.Id, null, 5));
            }
        }
        App.I.Dialog(T("vslot." + s.Name), Ui.Scroll(v), new(600, 520));
    }
    Control TankDesignPage() => VehiclePage(_tank, false);
    Control PlaneDesignPage() => VehiclePage(_plane, true);
    Control VehiclePage(Draft x, bool air)
    {
        // what is designed: chassis with the four roles of a tank, or an airframe
        var kinds = Flow(3); void Kind_(Good g, int role, Texture2D pic) { bool on = x.Good == g && x.Role == role; long n = W.Bureau.Have(C, g, role) / 1000; var f = W.Bureau.FrameOf(g, role); bool open = W.Bureau.Open(C, f); var b = Ui.CardButton(Gap_(Ui.V(Pic(pic, air ? 62 : 70, 24), Centre(Ui.L(open ? Tx.Short(n) : "–", 11, open ? Ui.Gold : Ui.Soft))), 0), () => { x.Good = g; x.Role = role; x.From = role == 0 ? C.ActiveDesign[(int)g] : C.Designs.FindLast(d => d.Good == g && d.Role == role && !d.Retired)?.Id ?? 0; x.Load = true; RebuildBook(); }, T(air ? "frame." + f.Id : "frame." + f.Id) + "\n" + (open ? T("vd.have", Tx.N(n)) : "✕ " + T("sd.need", T("tech." + (W.HasTech(C, f.Tech) ? W.Rules.Products.First(p => p.Good == g).Tech : f.Tech)))), on, null, 3); if (!open) b.Modulate = new(1, 1, 1, 0.5f); kinds.AddChild(b); }
        if (air) foreach (var g in PlaneGoods) for (int r = 0; r < W.Bureau.RoleCount(g); r++) Kind_(g, r, VehiclePic(g, r, 22)); else foreach (var g in TankGoods) Kind_(g, g == x.Good ? x.Role : 0, VehiclePic(g, 0, 24));
        var roles = air ? null : Gap_(Ui.H(), 3); if (roles != null) for (int r = 0; r < 4; r++) { int n = r; string key = W.Bureau.RoleName(x.Good, r); long have = W.Bureau.Have(C, x.Good, r) / 1000; roles.AddChild(Ui.CardButton(Gap_(Ui.H(Pic(VehiclePic(x.Good, r, 20), 48, 20), Ui.L(Tx.Short(have), 12, Ui.Gold, false, true)), 5), () => { x.Role = n; x.From = n == 0 ? C.ActiveDesign[(int)x.Good] : C.Designs.FindLast(d => d.Good == x.Good && d.Role == n && !d.Retired)?.Id ?? 0; x.Load = true; RebuildBook(); }, T(key) + "\n" + T("vd.role" + r), r == x.Role, null, 4).Expand()); }
        if (x.From != 0 && W.Bureau.Find(C, x.From) is not { Retired: false, Modules.Length: > 0 }) { x.From = 0; x.Load = true; }
        var (frame, old, oa, oe) = W.Bureau.Fit(C, x.Good, x.Role, x.From); if (x.Load || x.Fit.Length != frame.Slots.Length) { x.Fit = [.. old]; x.Armour = oa; x.Engine = oe; x.Name = x.From == 0 ? T("sd.new_name", C.Designs.Count(d => d.Good == x.Good && d.Role == x.Role) + 1) : Tx.Stored(W.Bureau.Find(C, x.From)!.Name); x.Load = false; }
        // finished designs of the kind
        var list = C.Designs.Where(d => d.Good == x.Good && d.Role == x.Role && !d.Retired && d.Modules.Length > 0).OrderByDescending(d => d.Created).ThenByDescending(d => d.Id).ToList(); var lines = W.S.Lines.Where(l => l.Country == Me && W.Rules.Products[l.Product] is { Ship: null } p && p.Good == x.Good).ToList(); int main = C.ActiveDesign[(int)x.Good]; int Built(int id) => lines.Count(l => id == 0 ? x.Role == 0 && l.Design == 0 && main == 0 : l.Design == id || l.Design == 0 && main == id);
        var pick = Gap_(Ui.H(Ui.Choice(list.Select(d => $"{Tx.Stored(d.Name)} ({Built(d.Id)})").Prepend($"{T("vd.standard")} ({Built(0)})"), list.FindIndex(d => d.Id == x.From) + 1, i => { x.From = i == 0 ? 0 : list[i - 1].Id; x.Load = true; RebuildBook(); }).Expand().Tip(T("vd.pick_tip")), x.Role != 0 ? null : Ui.B(T(x.From == main ? "ds.used" : "ds.use"), () => { if (Do("design_use", ("good", (int)x.Good), ("design", x.From)).Ok) RebuildBook(); }, T("ds.use_tip"), x.From == main ? "check" : "", x.From == main, x.From != main)), 4); var name = new LineEdit { Text = x.Name, MaxLength = 40 }.Expand(); name.TextChanged += t => x.Name = t;
        // weapons and turret above the drawing, chassis and engine below it
        bool open_ = W.Bureau.Open(C, frame); var top = Flow(3); var low = Flow(3); for (int i = 0; i < frame.Slots.Length; i++)
        {
            int at = i; var s = frame.Slots[i]; var m = W.Bureau.Part(x.Fit[i]); Button b; if (!W.Bureau.Open(C, s)) { b = new Button { Icon = Icons.Get("lock", 18, new Color(Ui.Soft, 0.7f)), Disabled = true, IconAlignment = HorizontalAlignment.Center, CustomMinimumSize = new(62, 48), TooltipText = T("vslot." + s.Name) + "\n" + T("sd.locked", T("tech." + s.Tech)) }; b.Bare(Skin.Slot(2), Skin.Slot(2)); }
            else b = SlotButton_(m == null ? null : PartPic(m, 38), T("vslot." + s.Name) + (m == null ? "\n" + T("sd.empty") : "\n" + PartTip(m, frame)) + "\n\n" + T(s.Fixed ? "sd.slot_fixed" : "sd.slot_free"), () => PickPart(x, frame, at), s.Fixed ? null : () => x.Fit[at] = "", 62, 48, x.Fit[i] != old[i]); (s.Name is "main_gun" or "turret" or "primary" or "weapon" || s.Name == "special" && !air ? top : low).AddChild(b);
        }
        int most = Math.Max(W.Bureau.TopLevel(C), Math.Max(frame.Armour, frame.Engine)); if (!air) { low.AddChild(Ui.Gap(4, 4)); foreach (bool arm in new[] { true, false }) { int now = arm ? x.Armour : x.Engine; void Add(int d) { int step = ShiftDown ? 5 : 1; int v = Math.Clamp(now + d * step, 0, most); if (arm) x.Armour = v; else x.Engine = v; RebuildBook(); } low.AddChild(Ui.Card(Gap_(Ui.H(Ui.Icon(arm ? "shield" : "gear", 18, Ui.Accent), Gap_(Ui.V(Tool_("up", T(arm ? "vd.armour_up" : "vd.engine_up"), () => Add(1), now < most), Tool_("down", T(arm ? "vd.armour_down" : "vd.engine_down"), () => Add(-1), now > 0)), 0), Gap_(Ui.V(Ui.L(now.ToString(), 18, now != (arm ? oa : oe) ? Ui.Good : Ui.Gold, false, true), Ui.L("/ " + most, 10, Ui.Soft)), 0).Min(24)), 5), Ui.Deep, 4).Tip(T(arm ? "vd.armour" : "vd.engine") + "\n" + T("vd.level_tip"))); } }
        // values on paper, changes against the saved design
        var a = W.Bureau.Raw(frame, x.Fit, x.Armour, x.Engine); var o = W.Bureau.Raw(frame, old, oa, oe); int ca = W.Bureau.CostOf(x.Good, frame.Id, x.Role, x.Fit, x.Armour, x.Engine), co = W.Bureau.CostOf(x.Good, frame.Id, x.Role, old, oa, oe); var st = Gap_(Ui.V(Centre(Ui.Typed(T("vd.values"), 15))), 4); VBoxContainer part = null!; void Part(string k) { part = Gap_(Ui.V(Ui.Typed(T(k), 13)), 1).Expand(); st.AddChild(part); }
        void S(Val v, string unit = "", bool always = true) { int now = a[(int)v], was = o[(int)v]; if (!always && now == 0 && was == 0) return; var h = (HBoxContainer)Ui.TypedRow(T("val." + v), Tenth(now) + unit); if (now != was) h.AddChild(Ui.Typed((now > was ? "+" : "") + Tenth(now - was), 11, false, now > was != Less(v) ? new("2F5A22") : new("8C1F12"))); part.AddChild(h); }
        Part("sd.base"); S(Val.Speed, " km/h"); if (air) S(Val.Range, " km"); S(Val.Reliability, " %"); S(Val.Fuel); if (air) { S(Val.Weight); S(Val.Thrust); } else S(Val.Swim, " %", false);
        Part("sd.combat"); foreach (var v in air ? new[] { Val.AirAttack, Val.AirDefence, Val.Agility, Val.Ground, Val.Naval, Val.Bombing } : new[] { Val.Soft, Val.Hard, Val.Armour, Val.Break, Val.Defence, Val.Flak }) S(v, "", v is Val.AirAttack or Val.AirDefence or Val.Agility or Val.Soft or Val.Hard or Val.Armour or Val.Break or Val.Defence); if (air) { Part("sd.other"); S(Val.Scout, "", false); S(Val.Cargo, "", false); S(Val.Night, " %", false); if (part.GetChildCount() == 1) { st.RemoveChild(part); part.QueueFree(); } }
        Part("sd.price"); var pc = (HBoxContainer)Ui.TypedRow(T("val.Cost"), Tx.Pm(ca)); if (ca != co) pc.AddChild(Ui.Typed(((ca - co) / 10).ToString("+0;-0") + " %", 11, false, ca < co ? new("2F5A22") : new("8C1F12"))); part.AddChild(pc); if (air) { var can = Flow(2); int set = W.Bureau.Missions(frame, x.Fit); foreach (var m in Enum.GetValues<AirMission>()) if (Flies(m) && (set >> (int)m & 1) != 0) can.AddChild(Ui.Img(Art.Emblem(MissionIcon(m), 24, "green"), 24).Tip(T("airm." + m) + "\n" + T("airm." + m + ".d"))); st.AddChild(Gap_(Ui.V(Ui.Typed(T("vd.missions"), 13), can), 2)); }
        // what is wrong, price and buttons
        int cost = W.Bureau.Price(frame, (frame, old, oa, oe), x.Fit, x.Armour, x.Engine), exp = air ? C.AirExp : C.ArmyExp; string Exp(int v) => air ? v.ToString() : Tenth(v); string bad = W.Bureau.Check(C, frame, x.Role, x.Fit, x.Armour, x.Engine); Control? lift = null; if (air) { int wt = a[(int)Val.Weight], th = Math.Max(1, a[(int)Val.Thrust]); lift = Gap_(Ui.H(Ui.Icon("down", 16, Ui.Soft), new MeterBar { Value = Math.Min(1, wt / (double)th), Bar = wt > th ? Ui.Red : Ui.Bar, CustomMinimumSize = new(120, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter }.Expand(), Ui.L($"{Tenth(wt)} / {Tenth(th)}", 14, wt > th ? Ui.Bad : Ui.Gold, false, true)), 6).Tip(T("vd.lift_tip")); }
        var act = Flow(4); act.AddChild(Ui.B(T("sd.auto"), () => { (x.Fit, x.Armour, x.Engine) = W.Bureau.Suggest(C, frame, x.Role); RebuildBook(); }, T("vd.auto_tip"), "gear", false, open_)); act.AddChild(Ui.B(T("tp2.reset"), () => { x.Load = true; RebuildBook(); }, "", "repeat", false, cost > 0)); if (x.From != 0) act.AddChild(Ui.B(T("sd.retire"), () => { if (Do("design_retire", ("id", x.From)).Ok) { x.From = 0; x.Load = true; RebuildBook(); } }, T("vd.retire_tip"), "trash"));
        act.AddChild(Ui.B(T("sd.save", Exp(cost)), () => { var r = Do("vehicle_design", ("frame", frame.Id), ("role", x.Role), ("name", x.Name), ("modules", string.Join(",", x.Fit)), ("armour", x.Armour), ("engine", x.Engine), ("from", x.From), ("use", true)); if (r.Ok) { x.From = C.Designs[^1].Id; x.Load = true; RebuildBook(); } }, T(air ? "vd.save_air" : "vd.save_tank"), "save", true, cost > 0 && exp >= cost && bad == ""));
        // which lines build it
        var who = Gap_(Ui.V(), 3); foreach (var l in lines.OrderByDescending(l => W.S.Regions[l.Region].B[(int)l.Plant]).ThenBy(l => l.Id).Take(24)) { var li = l; var d = W.Economy.DesignOf(C, l); bool on = d == null ? x.From == 0 && x.Role == 0 : d.Id == x.From; who.AddChild(Ui.CardButton(Gap_(Ui.H(Ui.Icon(on ? "check" : "minus", 14, on ? Ui.Good : Ui.Soft), Ui.Img(Art.Of(l.Plant, 18), 18), Cut(Tx.Region(l.Region), 12).Expand(), Cut(d == null ? T("vd.standard") : Tx.Stored(d.Name), 11, on ? Ui.Gold : Ui.Soft), RightL(Tx.Milli(l.LastOutput), 12, Ui.Gold)), 6), () => { int id = on ? 0 : x.From; if (Do("line_design", ("id", li.Id), ("design", id)).Ok) RebuildBook(); }, T("vd.line_tip"), on, Skin.Slot(3), 3)); }
        var (field, _) = W.Bureau.Field(C, x.Good, x.Role); var want = W.Bureau.Of(x.Good, x.Role, frame.Id, old, oa, oe).V; long own = W.Bureau.Have(C, x.Good, x.Role) / 1000; var now_ = Flow(10); foreach (var v in air ? new[] { Val.AirAttack, Val.AirDefence, Val.Agility, Val.Range, Val.Ground, Val.Naval, Val.Bombing } : new[] { Val.Soft, Val.Hard, Val.Armour, Val.Break, Val.Defence, Val.Speed, Val.Reliability }) if (field[(int)v] != 1000 || want[(int)v] != 1000) now_.AddChild(Ui.L($"{T("val." + v)} {Tx.Pm(field[(int)v])}", 12, field[(int)v] >= 1000 ? Ui.Good : Ui.Bad).Tip(T("vd.field_tip", Tx.Pm(want[(int)v]))));
        var head = Gap_(Ui.H(Ui.Img(Art.Emblem(air ? "plane" : "tank", 30, "bronze"), 30), Gap_(Ui.V(Cut(T(W.Bureau.RoleName(x.Good, x.Role)), 15, Ui.Gold, true), Cut(T("frame." + frame.Id) + (open_ ? "" : " · ✕ " + T("sd.need", T("tech." + (W.HasTech(C, frame.Tech) ? W.Rules.Products.First(p => p.Good == x.Good).Tech : frame.Tech)))), 11, open_ ? Ui.Soft : Ui.Bad)), 0).Expand()), 8);
        var sheet = new Blueprint { Ship = air ? Art.Airframe(frame.Id, 110) : Art.TankOf(frame.Id, x.Fit[0], x.Fit[1], 110), Seed = (int)x.Good + x.Role, CustomMinimumSize = new(0, 150) }.Expand();
        var left = Gap_(Ui.V(kinds, roles, head, pick, name, Bar(T(air ? "vd.weapons" : "vd.turret"), T("sd.how")), top, sheet, Bar(T(air ? "vd.airframe" : "vd.chassis"), T("sd.how")), low, lift, bad == "" || !open_ ? null : Ui.L("✕ " + T(bad), 13, Ui.Bad, true), act, Ui.L(T(air ? "vd.exp_air" : "vd.exp_army", Exp(exp)), 13, exp < cost ? Ui.Bad : Ui.Gold), Ui.H2(T("vd.troops", Tx.N(own))), now_.Or(now_.GetChildCount() == 0, () => Note(T("vd.all_standard"))), Note(T("vd.how")), Ui.H2($"{T("vd.lines")} ({lines.Count})"), who.Or(lines.Count == 0, () => Note(T("vd.no_lines")))), 6);
        return Split(Ui.Scroll(left), Ui.Sheet(st, 12), 270);
    }
    /// <summary>Opens the designer on a product or on a design.</summary>
    public void OpenVehicle(Good g, int design = 0)
    {
        bool air = g >= Good.Fighters; var x = air ? _plane : _tank; var d = W.Bureau.Find(C, design); x.Good = g; x.Role = d?.Role ?? 0; x.From = design; x.Load = true; string page = air ? "planedesign" : "tankdesign"; if (PageId == page) RebuildBook(); else OpenBook("production", page);
    }
}
