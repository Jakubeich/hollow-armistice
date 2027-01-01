using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Context panel: Stav, Příčiny, Možnosti, Historie, Související for everything that can be selected.</summary>
public partial class WorldScreen
{
    public int Focus = -1;
    static string T(string k, params object[] a) => App.T(k, a);
    static Control Row(string k, string v, Color? c = null, string tip = "") => Ui.Row(T(k), v, c, tip);
    static Control Note(string t, Color? c = null) => Ui.L(t, 13, c ?? Ui.Soft, true);
    Button Cmd(string icon, string text, Action a, string tip = "", bool on = true) { var b = Ui.B(text, a, tip, icon, false, on); b.Alignment = HorizontalAlignment.Left; return b; }
    public Button Link(Pick p, string text, string icon) { var b = Cmd(icon, text, () => { FlyToPick(p); Select(p); }); b.ClipText = true; return b; }
    public Button CLink(int c) { var b = Ui.B(Tx.Name(c), () => Select(new("country", c))); b.Icon = Tx.Flag(c); b.AddThemeConstantOverride("icon_max_width", 26); b.Alignment = HorizontalAlignment.Left; return b; }
    public void FlyToPick(Pick p)
    {
        Vector2? at = p.Kind switch { "sector" => M.SectorPos(p.Id), "region" => M.RegionPos(p.Id), "sea" => M.SeaPos(p.Id), "unit" when W.DivById.TryGetValue(p.Id, out var d) && d.Sector >= 0 => M.SectorPos(d.Sector), "battle" when W.S.Battles.Concat(W.S.Reports).FirstOrDefault(b => b.Id == p.Id) is { } b => M.SectorPos(b.Sector), "force" when W.ForceById.TryGetValue(p.Id, out var f) => f.Zone >= 0 ? M.SeaPos(f.Zone) : M.RegionPos(Math.Max(0, f.Port)), "wing" when W.WingById.TryGetValue(p.Id, out var w) => M.RegionPos(w.Base), "country" when W.S.Countries[p.Id].Capital >= 0 => M.RegionPos(W.S.Countries[p.Id].Capital), _ => null };
        if (at is { } v) M.FlyTo(v, p.Kind is "unit" or "battle" or "sector" ? Math.Max(M.Zoom, 24) : p.Kind == "region" ? Math.Max(M.Zoom, 16) : 0);
    }
    Control LogList(Func<LogEntry, bool> f, int max = 30)
    {
        var v = Ui.V(); int n = 0; for (int i = W.S.Log.Count - 1; i >= 0 && n < max; i--) { var x = W.S.Log[i]; if (!f(x)) continue; n++; var l = Ui.L(Tx.Date(x.Hour) + "  " + Tx.T(x.Text) + (x.Count > 1 ? $" ×{x.Count}" : ""), 13, x.Level >= 3 ? Ui.Bad : null, true); v.AddChild(l); } if (n == 0) v.AddChild(Note(T("ui.nothing_yet"))); return v;
    }
    static bool About(LogEntry x, char kind, int id) => x.Text.Args.Any(a => a == "#" + kind + id);
    string Est(int country, long real, string what) { if (Me < 0 || country == Me) return Tx.N(real); var (lo, hi) = W.Intel.Range(Me, country, real, what); return lo == hi ? Tx.N(real) : $"{Tx.N(Round(lo))} – {Tx.N(Round(hi))}"; static long Round(long v) { long p = 1; while (v / p >= 100) p *= 10; return v / p * p; } }

    public Inspection? InspectionOf(Pick p) => p.Kind switch
    {
        "sector" => SectorPanel(p.Id), "region" => RegionPanel(p.Id), "country" => CountryPanel(p.Id), "unit" => W.DivById.ContainsKey(p.Id) ? UnitPanel(p.Id) : null, "units" => UnitsPanel(() => M.Units), "stack" => UnitsPanel(() => M.GroupAt(p.Id)), "contact" => ContactPanel(p.Id), "battle" => BattlePanel(p.Id),
        "army" => C.Armies.Any(a => a.Id == p.Id) ? ArmyInspection(p.Id) : null, "airbase" => BasePanel(p.Id), "fleet" => FleetPanel(p.Id), "sea" => SeaPanel(p.Id), "force" => ForcePanel(p.Id), "wing" => WingPanel(p.Id), "convoy" => ConvoyPanel(p.Id), "op" => OpPanel(p.Id), "war" => WarPanel(p.Id), _ => null,
    };
    Inspection Make(Pick p, string title, string icon, Texture2D? pic = null) => new() { Key = p.Key, Title = title, Icon = icon, Picture = pic };

    // ------------------------------------------------------------- places
    Inspection SectorPanel(int s)
    {
        int r = W.Map.SectorRegion[s]; var i = Make(new("sector", s), Tx.Sector(s), "map", Tx.Flag(W.S.Control[s])); RegionState R() => W.S.Regions[r];
        i.State = () => SectorFace(s);
        i.Causes = () => { var ter = W.Rules.Terrains[(int)W.Map.SectorTerrain[s]]; return Ui.V(Ui.H2(T("in.terrain_effect")), Row("in.width", ter.Width.ToString()), Row("in.cover", Tx.Pm(ter.Cover)), Row("in.speed", Tx.Pm(ter.Speed)), Row("in.fort", (R().Eff(Bld.Fort) / 1000.0).ToString("0.#")), Ui.H2(T("in.neighbours")), Ui.V(W.Map.Links[s].Select(l => (Control)Ui.H(Ui.L(Tx.Sector(l.To) + $", {l.Km} km" + (l.River ? ", " + T("in.river") : "") + (l.Strait >= 0 ? ", " + T("in.strait") : ""), 13, W.S.Control[l.To] == Me ? null : W.AtWar(Me, W.S.Control[l.To]) ? Ui.Bad : Ui.Soft))).ToArray())); };
        i.Options = () => { var v = Ui.V(); if (M.Units.Count > 0) { var u = M.Units.ToArray(); v.AddChild(Cmd("flag", T("cmd.move", Tx.Sector(s), Eta(u, s)), () => Do("move", ("units", u), ("sector", s), ("attack", W.AtWar(Me, W.S.Control[s]))))); v.AddChild(Cmd("train", T("cmd.rail", Tx.Sector(s)), () => Do("move", ("units", u), ("sector", s), ("rail", true), ("fallback", true)))); } else v.AddChild(Note(T("in.select_units"))); foreach (var c in RegionActions(r)) v.AddChild(c); return v; };
        i.History = () => LogList(x => About(x, 's', s) || About(x, 'r', r)); i.Related = () => Ui.V([Link(new("region", r), Tx.Region(r), "map"), CLink(R().Admin), .. W.Map.SectorZones[s].Select(z => (Control)Link(new("sea", z), Tx.Sea(z), "anchor"))]); return i;
    }
    IEnumerable<Control> RegionActions(int r)
    {
        var s = W.S.Regions[r]; if (s.Admin != Me) yield break; yield return Cmd("hammer", T("cmd.build_here"), () => { Focus = r; OpenBook("eco", "construction"); }); yield return Cmd("soldier", T("cmd.raise_here"), () => { Focus = r; OpenBook("people", "recruitment"); });
        for (int b = 0; b < (int)Bld.Count; b++) if (s.Dmg[b] > 30 && s.B[b] > 0) { int bb = b; yield return Cmd("hammer", T("cmd.repair", Tx.Bld((Bld)b), Tx.Pm(s.Dmg[b])), () => Do("repair", ("building", (Bld)bb), ("region", r))); }
        if (W.AnyWar(Me)) foreach (var b in Simulation.Economy.EconomySystem.Movable) if (s.B[(int)b] > 0) { var bb = b; var x = Cmd("train", Tx.Bld(b) + ": " + T("evac.button"), () => Do("evacuate", ("building", bb), ("region", r))); x.TooltipText = T("evac.tip"); yield return x; }
    }
    Inspection RegionPanel(int r)
    {
        var i = Make(new("region", r), Tx.Region(r), "map", Tx.Flag(W.S.Regions[r].Admin)); RegionState R() => W.S.Regions[r]; var def = W.Map.Regions[r];
        i.State = () => M.Mode.Air ? Gap_(Ui.V(AirFace(r, false), RegionFace(r)), 6) : RegionFace(r);
        i.Causes = () =>
        {
            var v = Ui.V(); var sh = W.Logistics.Shortages.GetValueOrDefault(R().Admin)?.Where(q => q.Region == r).ToList(); v.AddChild(Ui.H2(T("in.shortages"))); if (sh == null || sh.Count == 0) v.AddChild(Note(T("in.no_shortages"))); else foreach (var q in sh.OrderByDescending(q => q.Missing).Take(12)) v.AddChild(Ui.L($"{Tx.Good(q.Good)} – {T("cat." + q.Cat)}: {T("in.missing", Tx.Milli(q.Missing))}" + (q.Why == "" ? "" : ". " + T(q.Why)), 13, q.Cat == Cat.Food ? Ui.Bad : null, true));
            v.AddChild(Ui.H2(T("in.routes"))); foreach (int ei in W.Map.NodeEdges[r]) { var e = W.Map.Edges[ei]; if (e.Kind == EdgeKind.Sea) continue; int o = e.A == r ? e.B : e.A; long cap = W.Logistics.Capacity(e); int load = W.Logistics.LoadOn(ei, W.Day); v.AddChild(Ui.Meter(o < W.R ? Tx.Region(o) : Tx.Sea(o - W.R), load, cap, load > cap * 0.95 ? Ui.Bad : load > cap * 0.7 ? Ui.Gold : Ui.Accent, $"{Tx.Milli(load)} / {Tx.Milli(cap)}", W.S.EdgeDamage[ei] > 0 ? T("lg.damage", Tx.Pm(W.S.EdgeDamage[ei])) : "")); } return v;
        };
        i.Options = () => { var v = Ui.V(); foreach (var c in RegionActions(r)) v.AddChild(c); if (R().Admin >= 0 && R().Admin != Me) v.AddChild(Cmd("diplo", T("cmd.talk", Tx.Name(R().Admin)), () => { Partner = R().Admin; OpenBook("diplo", "relations"); })); v.AddChild(Cmd("truck", T("cmd.show_supply"), () => SetMode("capacity"))); v.AddChild(Cmd("compare", T("world.compare"), ComparePlans)); return v; };
        i.History = () => LogList(x => About(x, 'r', r) || x.Place == r && x.Kind is "map" or "build"); i.Related = () => Ui.V([CLink(R().Admin), .. R().Owner != R().Admin ? new Control[] { CLink(R().Owner) } : [], .. def.Neighbours.Select(n => (Control)Link(new("region", n), Tx.Region(n), "map")), .. def.Zones.Take(4).Select(z => (Control)Link(new("sea", z), Tx.Sea(z), "anchor"))]); return i;
    }
    Inspection SeaPanel(int z)
    {
        var i = Make(new("sea", z), Tx.Sea(z), "anchor"); SeaState S() => W.S.Seas[z];
        i.State = () => { var v = Ui.V(M.Mode.Air ? AirFace(z, true) : null, Row("in.control", S().Control < 0 ? T("lg.sea_none") : Tx.Name(S().Control) + " " + Tx.Pm(S().ControlShare)), Row("in.weather", T("wx." + S().Weather)), Ui.Meter(T("in.storm"), S().Storm, 1000, Ui.Gold, Tx.Pm(S().Storm)), Row("in.sunk", S().Sunk.ToString()), Ui.H2(T("in.presence"))); foreach (var (c, q) in S().Presence.OrderByDescending(x => x.Value).Take(8)) if (q > 0) v.AddChild(Ui.H(Ui.Img(Tx.Flag(c), 20), Ui.L(Tx.Name(c), 13, null, true), Ui.L(Tx.N(q), 13, null, false, true))); v.AddChild(Ui.H2(T("in.fleets"))); foreach (var f in W.S.Forces) if (f.Zone == z && W.Intel.Sees(Me, f)) v.AddChild(Link(new("force", f.Id), Tx.Name(f.Country) + " – " + Tx.Stored(f.Name), "ship")); int moving = W.S.Shipments.Count(s => s.Path.Length > s.Step && s.Path[Math.Min(s.Step, s.Path.Length - 1)] == W.R + z); v.AddChild(Row("in.convoys", moving.ToString())); return v; };
        i.Causes = () => Ui.V([Note(T("in.sea_note")), .. W.S.NavalReports.Where(n => n.Zone == z).TakeLast(8).Reverse().Select(n => (Control)Ui.L($"{Tx.Date(n.Hour)}: {Tx.Name(n.A)} – {Tx.Name(n.B)}, {T(n.Result == "" ? "ui.none" : n.Result)}", 13, null, true))]);
        i.Options = () => { var v = Ui.V(); foreach (var f in W.S.Forces.Where(f => f.Country == Me).Take(20)) v.AddChild(Cmd("ship", T("cmd.send_patrol", Tx.Stored(f.Name)), () => Do("force_mission", ("id", f.Id), ("mission", (int)NavalMission.Patrol), ("zone", z)))); if (v.GetChildCount() == 0) v.AddChild(Note(T("navy.none"))); return v; };
        i.History = () => LogList(x => About(x, 'z', z)); i.Related = () => Ui.V(W.Map.Seas[z].Links.Select(l => (Control)Link(new("sea", l.zone), $"{Tx.Sea(l.zone)}, {l.km} km", "anchor")).ToArray()); return i;
    }

    // ------------------------------------------------------------- states
    Inspection CountryPanel(int c)
    {
        var i = Make(new("country", c), Tx.Name(c), "flag", Tx.Flag(c)); Country K() => W.S.Countries[c];
        i.State = () => CountryFace(c);
        i.Causes = () => { var v = Ui.V(); if (c == Me) { foreach (Ind n in Enum.GetValues<Ind>()) if (n != Ind.Count) v.AddChild(Ui.L(T("ind." + n) + " " + Tx.Pm(C.I(n)), 14, null, false, true).Tip(IndTip(n))); return v; } v.AddChild(Ui.H2(T("in.why_opinion"))); foreach (var m in W.Diplomacy.Reasons(Me, c)) v.AddChild(Ui.L(Tx.T(m), 13, null, true)); return v; };
        i.Options = () => { var v = Ui.V(); if (c == Me) { v.AddChild(Cmd("gov", T("book.gov"), () => OpenBook("gov"))); v.AddChild(Cmd("star", T("world.delegate"), () => OpenBook("gov", "delegation"))); return v; } v.AddChild(Cmd("diplo", T("cmd.talk", Tx.Name(c)), () => { Partner = c; OpenBook("diplo", "relations"); })); v.AddChild(Cmd("eye", T("cmd.map_relations"), () => { M.Sel = new("country", c); SetMode("relations"); })); return v; };
        i.History = () => LogList(x => x.Country == c && x.Level >= 2 || x.Other == c && x.Level >= 2 || x.Text.Args.Contains("$" + K().Tag) && x.Level >= 2, 40);
        i.Related = () => { var v = Ui.V(); if (W.Diplomacy.AllianceOf(c) is { } a) { v.AddChild(Ui.H2(Tx.Stored(a.Name))); foreach (var m in a.Members) v.AddChild(CLink(m)); } foreach (var w in W.S.Wars.Where(w => w.End < 0 && (w.A.Members.Contains((short)c) || w.D.Members.Contains((short)c)))) v.AddChild(Link(new("war", w.Id), Tx.Stored(w.Name), "sword")); var sub = W.S.Countries.Where(o => o.Overlord == c && o.Alive).ToList(); if (sub.Count > 0) { v.AddChild(Ui.H2(T("in.subjects"))); foreach (var o in sub) v.AddChild(CLink(o.Id)); } v.AddChild(Ui.H2(T("in.treaties"))); foreach (var t in W.S.Treaties.Where(t => t.Active && (t.A == c || t.B == c) && t.Kind != TreatyKind.Trade).Take(20)) v.AddChild(Ui.L(T("treaty." + t.Kind) + " – " + Tx.Name(t.A == c ? t.B : t.A), 13, null, true)); return v; }; return i;
    }

    // ------------------------------------------------------------- troops
    Inspection UnitPanel(int id)
    {
        var d0 = W.DivById[id]; var i = Make(new("unit", id), Tx.Stored(d0.Name), WorldMap.TypeOf(M.TemplateOf(d0)), Tx.Flag(d0.Country)); Division? D() => W.DivById.GetValueOrDefault(id); Func<Control> Live(Func<Division, Control> f) => () => D() is { } d ? f(d) : Note(T("unit.gone"));
        i.State = Live(d => d.Country == Me && d.Mode != DivMode.Training ? Gap_(Ui.V(Picked_([d]), UnitFace(d)), 5) : UnitFace(d));
        i.Causes = Live(d =>
        {
            var st = W.Land.Stats(d); var v = Ui.V(Ui.H2(T("unit.supply")), Ui.L(SupplyTip(d), 13, null, true), Ui.H2(T("unit.equipment")), Ui.L(EqTip(d, st), 13, null, true), Ui.H2(T("unit.power")), Row("unit.pressure", Tx.N(st.Pressure)), Row("unit.resistance", Tx.N(st.Resistance)), Row("unit.armour", st.Armour.ToString()), Row("unit.pierce", st.Pierce.ToString()), Row("unit.speed", st.Speed + " km/h")); if (d.Sector >= 0) v.AddChild(Row("unit.terrain", (st.Terrain[(int)W.Map.SectorTerrain[d.Sector]] / 10.0).ToString("+0;-0;0") + " %")); if (W.Land.Commander(d) is { } cm) { v.AddChild(Ui.H2(T("unit.commander"))); v.AddChild(Ui.L(cm.Name, 14)); v.AddChild(Note(CommanderText(cm))); } if (d.Note != "") v.AddChild(Ui.L(T(d.Note), 13, Ui.Bad, true)); if (d.Isolated > 0) v.AddChild(Ui.L(T("unit.isolated", d.Isolated / 24), 13, Ui.Bad, true)); return v;
        });
        i.Options = Live(d => d.Country != Me ? Note(T("unit.foreign")) : UnitOrders([d.Id])); i.History = Live(d => Ui.V([DeedList(d), Ui.H2(T("officer.battles")), .. W.S.Reports.Where(b => b.AttNames.Contains(d.Name) && b.Attacker == d.Country || b.DefNames.Contains(d.Name) && b.Defender == d.Country).TakeLast(12).Reverse().Select(b => (Control)Link(new("battle", b.Id), $"{Tx.Date(b.Start)} {Tx.Sector(b.Sector)}", "sword")), LogList(x => x.Ref == id && x.Kind == "army" || x.Text.Args.Contains(d.Name) && x.Country == d.Country, 15)]));
        i.Related = Live(d => { var v = Ui.V(CLink(d.Country)); if (d.Sector >= 0) v.AddChild(Link(new("sector", d.Sector), Tx.Sector(d.Sector), "map")); if (C.Armies.Find(a => a.Id == d.Army) is { } a) v.AddChild(Cmd("star", Tx.Stored(a.Name), () => SelectArmy(a))); if (d.Operation >= 0 && W.S.Operations.Any(o => o.Id == d.Operation)) v.AddChild(Link(new("op", d.Operation), W.S.Operations.Find(o => o.Id == d.Operation)!.Name, "target")); return v; }); return i;
    }
    public string CommanderText(Commander m) => T("cmdr.skills", m.Organisation, m.Coordination, m.Defence, m.Mobile, m.Logistics, m.Planning) + (m.Trait != "" ? ". " + T("trait." + m.Trait) : "") + (m.Fictional ? ". " + T("ui.fictional") : "");
    string SupplyTip(Division d)
    {
        int r = W.Land.SupplyRegion(d.Country, d.Sector, out int hops); var st = W.Land.Stats(d); var l = new List<string> { r < 0 ? T("unit.no_depot") : T("unit.depot", Tx.Region(r), hops) }; for (int k = 0; k < 4; k++) { var g = LandSystem.StoreGoods[k]; long need = Math.Max(1, st.Supply[k]); l.Add($"{Tx.Good(g)}: {T("unit.store", Tx.Milli(d.Store[k]), Tx.N1(d.Store[k] / (double)need))}" + (r >= 0 ? ", " + T("unit.in_depot", Tx.Milli(W.Stock(r, g))) : "")); } return string.Join("\n", l);
    }
    static string EqTip(Division d, TemplateStats st) => string.Join("\n", Enumerable.Range(0, 8).Where(k => st.Eq[k] > 0).Select(k => $"{Tx.Good(TemplateStats.EqGoods[k])}: {Tx.N(d.Eq[k])} / {Tx.N(st.Eq[k])}"));
    Control UnitOrders(int[] u)
    {
        var v = Ui.V(Note(T("unit.right_click")), Cmd("shield", T("cmd.stop"), () => Do("stop", ("units", u))), Cmd("star", T("cmd.release"), () => Do("release", ("units", u)), T("cmd.release_tip"))); if (u.Any(i => W.DivById[i].Mode == DivMode.Training)) v.AddChild(Cmd("flag", T("cmd.deploy"), () => Do("deploy", ("units", u))));
        v.AddChild(Ui.H2(T("unit.army"))); var arm = C.Armies.ToList(); v.AddChild(Ui.Choice(arm.Select(a => Tx.Stored(a.Name)).Prepend(T("cmd.no_army")), arm.FindIndex(a => a.Id == W.DivById[u[0]].Army) + 1, i => Do("army", ("action", "assign"), ("id", i == 0 ? -1 : arm[i - 1].Id), ("units", u)))); v.AddChild(Cmd("plus", T("cmd.new_army"), () => AskText(T("cmd.new_army"), "", n => Do("army", ("action", "create"), ("name", n), ("units", u))))); v.AddChild(Ui.H2(T("unit.template"))); var tpl = C.Templates.Where(t => !t.Retired).ToList(); v.AddChild(Ui.Choice(tpl.Select(t => Tx.Stored(t.Name)), tpl.FindIndex(t => t.Id == W.DivById[u[0]].Template), i => Do("set_template", ("units", u), ("template", tpl[i].Id))));
        if (u.Length == 1) v.AddChild(Cmd("design", T("cmd.rename"), () => AskText(T("cmd.rename"), Tx.Stored(W.DivById[u[0]].Name), n => Do("rename", ("units", u), ("name", n))))); v.AddChild(Cmd("trash", T("cmd.disband"), () => Ask(T("cmd.disband_ask", u.Length), () => { Do("disband", ("units", u)); M.Units.Clear(); ClearSide(); }))); return v;
    }
    public void Ask(string text, Action yes) => App.I.Dialog(T("ui.confirm"), Ui.L(text, 15, null, true), new(460, 200), (T("ui.no"), null, false), (T("ui.yes"), yes, true));
    public void AskText(string title, string start, Action<string> ok) { var e = new LineEdit { Text = start, MaxLength = 40 }; Control d = null!; e.TextSubmitted += t => { App.I.CloseTopDialog(); if (t.Trim() != "") ok(t.Trim()); }; d = App.I.Dialog(title, Ui.V(e), new(440, 170), (T("ui.cancel"), null, false), (T("ui.ok"), () => { if (e.Text.Trim() != "") ok(e.Text.Trim()); }, true)); e.CallDeferred(Control.MethodName.GrabFocus); e.CallDeferred(LineEdit.MethodName.SelectAll); }
    Inspection UnitsPanel(Func<IEnumerable<int>> ids)
    {
        List<Division> L() => ids().Select(x => W.DivById.GetValueOrDefault(x)).Where(d => d != null).Select(d => d!).ToList(); var l0 = L(); var i = Make(new("units", l0.Count > 0 ? l0[0].Id : 0), T("unit.many", l0.Count), "soldier", l0.Count > 0 ? Tx.Flag(l0[0].Country) : null);
        i.State = () => { var l = L(); if (l.Count == 0) return Note(T("unit.gone")); i.Title = T("unit.many", l.Count); if (l.Any(d => d.Country != Me)) return UnitsFace(l); return Gap_(Ui.V([Picked_(l), .. l.Take(120).Select(d => UnitRow(d, false))]), 3); };
        i.Causes = () => { var l = L().OrderBy(d => W.Land.Readiness(d)).Take(8); return Ui.V([Ui.H2(T("unit.weakest")), .. l.SelectMany(d => new Control[] { Ui.L(Tx.Stored(d.Name) + " " + Tx.Pm(W.Land.Readiness(d)), 14, null, false, true), Ui.L(SupplyTip(d), 12, Ui.Soft, true) })]); };
        i.Options = () => { var u = L().Where(d => d.Country == Me).Select(d => d.Id).ToArray(); return u.Length == 0 ? Note(T("unit.foreign")) : UnitOrders(u); }; return i;
    }
    Inspection ContactPanel(int div)
    {
        Contact? K() => C.Contacts.Find(x => x.Div == div); var k0 = K(); var i = Make(new("contact", div), k0 == null ? T("unit.gone") : T("in.contact", Tx.Name(k0.Country)), "eye", k0 == null ? null : Tx.Flag(k0.Country));
        i.State = () => { if (K() is not { } k) return Note(T("unit.lost_contact")); return Ui.V(Row("unit.place", Tx.Sector(k.Sector)), Row("unit.strength", "~" + Tx.N(k.Strength)), Ui.Meter(T("in.confidence"), k.Confidence, 1000, Ui.Accent, Tx.Pm(k.Confidence)), Row("in.age", T("ui.hours", W.Hour - k.Hour)), Row("in.source", T("src." + k.Source)), Note(T("in.contact_note"))); };
        i.Options = () => K() is { } k ? Ui.V(M.Units.Count > 0 ? Cmd("sword", T("cmd.attack", Tx.Sector(k.Sector), Eta([.. M.Units], k.Sector)), () => Do("move", ("units", M.Units), ("sector", k.Sector), ("attack", true))) : Note(T("in.select_units")), Cmd("plane", T("cmd.recon"), () => { var w = W.S.Wings.Find(a => a.Country == Me && a.Type == Good.ReconPlanes && W.Air.CanAssign(a, AirMission.Recon, W.Map.SectorRegion[k.Sector], false) == ""); if (w == null) App.I.Toast(T("air.no_recon"), true); else Do("wing_mission", ("units", new[] { w.Id }), ("mission", (int)AirMission.Recon), ("target", W.Map.SectorRegion[k.Sector])); })) : Note(T("unit.lost_contact"));
        i.Related = () => K() is { } k ? Ui.V(CLink(k.Country), Link(new("sector", k.Sector), Tx.Sector(k.Sector), "map")) : Ui.V(); return i;
    }
    Inspection BattlePanel(int id)
    {
        Battle? B() => W.S.Battles.Find(b => b.Id == id) ?? W.S.Reports.Find(b => b.Id == id); var b0 = B(); var i = Make(new("battle", id), T("bt.title", b0 == null ? "" : Tx.Sector(b0.Sector)), "sword"); Func<Control> Live(Func<Battle, Control> f) => () => B() is { } b ? f(b) : Note(T("ui.nothing_yet"));
        i.State = Live(BattleFace);
        i.Causes = Live(b => Ui.V([Ui.H2(T(b.End < 0 ? "bt.factors" : "bt.causes")), .. (b.Causes.Length > 0 ? b.Causes : b.Factors.OrderByDescending(f => f.Value).Take(5).Select(f => f.Key)).Select((c, n) => (Control)Ui.L($"{n + 1}. {T("bf." + c)}", 14, null, true)), Note(T("bt.note")), b.Days.Count > 0 ? Ui.H2(T("tac.history")) : null, .. b.Days.Select((x, n) => { var p = x.Split('/'); return (Control)Ui.L($"{n + 1}. {T("tac." + p[0])} – {T("tac." + p[1])}", 13, null, true); })]));
        i.Options = Live(b => { var v = Ui.V(); if (b.End >= 0) return Note(T("bt.over")); var mine = b.Att.Concat(b.Def).Where(u => W.DivById.TryGetValue(u, out var d) && d.Country == Me).ToArray(); if (mine.Length > 0) { v.AddChild(Cmd("soldier", T("bt.select"), () => { M.Units = [.. mine]; Select(new("units", mine[0])); })); v.AddChild(Cmd("exile", T("bt.stop"), () => Do("stop", ("units", mine)))); } if (M.Units.Count > 0) v.AddChild(Cmd("sword", T("bt.reinforce"), () => Do("move", ("units", M.Units), ("sector", b.Sector), ("attack", b.Attacker == Me || W.Allied(Me, b.Attacker))))); return v; }); i.Related = Live(b => Ui.V(CLink(b.Attacker), CLink(b.Defender), Link(new("sector", b.Sector), Tx.Sector(b.Sector), "map"))); return i;
    }

    // ------------------------------------------------------------- air, sea, operations, wars
    Inspection WingPanel(int id)
    {
        AirWing? A() => W.WingById.GetValueOrDefault(id); var a0 = A(); var i = Make(new("wing", id), a0 == null ? "–" : Tx.Stored(a0.Name), "plane", a0 == null ? null : Tx.Flag(a0.Country)); Func<Control> Live(Func<AirWing, Control> f) => () => A() is { } a ? f(a) : Note(T("unit.gone"));
        i.State = Live(WingFace);
        i.Causes = Live(a => { int rw = W.Air.Runway(a.Base); long fuel = W.Stock(a.Base, Good.Fuel); return Ui.V(Note(T("air.formula")), Row("air.ready", a.Ready.ToString()), Row("air.crews", a.Crews.ToString()), Row("air.runway", rw.ToString()), Row("air.fuel", Tx.Milli(fuel)), a.Target >= 0 ? Row("air.distance", $"{W.Air.Distance(a, a.Target, a.SeaTarget)} / {W.Air.Range(a)} km") : null, a.Target >= 0 ? Row("air.coverage", $"{W.Air.Coverage(a) / 10} %") : null, Row("in.weather", T("wx." + W.S.Regions[a.Base].Weather))); });
        i.Options = Live(a => { if (a.Country != Me) return Note(T("unit.foreign")); var v = Ui.V(Note(T("air.right_click")), Cmd("pause", T("airm.Rest"), () => Do("wing_mission", ("units", new[] { id }), ("mission", 0))), Cmd("star", T("airm.Training"), () => Do("wing_mission", ("units", new[] { id }), ("mission", (int)AirMission.Training)))); v.AddChild(Ui.L(T("air.size"), 13)); v.AddChild(Ui.Choice(["25", "50", "100", "150", "200"], a.Max switch { <= 25 => 0, <= 50 => 1, <= 100 => 2, <= 150 => 3, _ => 4 }, n => Do("wing_size", ("units", new[] { id }), ("value", new[] { 25, 50, 100, 150, 200 }[n])))); v.AddChild(Cmd("trash", T("cmd.disband"), () => Ask(T("air.disband_ask"), () => Do("wing_disband", ("units", new[] { id }))))); return v; });
        i.Related = Live(a => Ui.V([Link(new("region", a.Base), Tx.Region(a.Base), "map"), .. W.S.Wings.Where(o => o.Base == a.Base && o.Country == a.Country && o != a).Select(o => (Control)Link(new("wing", o.Id), Tx.Stored(o.Name), "plane"))])); return i;
    }
    Inspection ForcePanel(int id)
    {
        TaskForce? F() => W.ForceById.GetValueOrDefault(id); var f0 = F(); var i = Make(new("force", id), f0 == null ? "–" : Tx.Stored(f0.Name), "ship", f0 == null ? null : Tx.Flag(f0.Country)); Func<Control> Live(Func<TaskForce, Control> g) => () => F() is { } f ? g(f) : Note(T("unit.gone"));
        i.State = Live(ForceFace);
        i.Causes = Live(f => Ui.V(Row("navy.need", Tx.Milli(W.Navy.FuelNeed(f))), f.Port >= 0 ? Row("navy.port_fuel", Tx.Milli(W.Stock(f.Port, Good.Fuel))) : null, Note(T("navy.note"))));
        i.Options = Live(f => { if (f.Country != Me) return Note(T("unit.foreign")); var v = Ui.V(Note(T("navy.right_click")), Cmd("anchor", T("navm.Port"), () => Do("force_mission", ("id", id), ("mission", (int)NavalMission.Port))), Cmd("hammer", T("navm.Repair"), () => Do("force_mission", ("id", id), ("mission", (int)NavalMission.Repair))), Ui.L(T("navy.engage"), 13), Ui.Choice([T("navy.engage0"), T("navy.engage1"), T("navy.engage2")], f.Engage < 350 ? 0 : f.Engage < 700 ? 1 : 2, n => Do("force_mission", ("id", id), ("mission", (int)f.Mission), ("zone", f.Target), ("engage", new[] { 150, 500, 900 }[n]))), Cmd("design", T("cmd.rename"), () => AskText(T("cmd.rename"), Tx.Stored(f.Name), n => Do("force_rename", ("id", id), ("name", n))))); if (f.Port >= 0) { var ships = W.Navy.Ships(f); if (ships.Count > 1) v.AddChild(Cmd("minus", T("navy.split"), () => Do("force_split", ("id", id), ("ships", ships.Where((_, n) => n % 2 == 1).Select(s => s.Id))))); foreach (var o in W.S.Forces.Where(o => o.Country == Me && o != f && o.Port == f.Port)) v.AddChild(Cmd("plus", T("navy.merge", Tx.Stored(o.Name)), () => Do("force_merge", ("id", o.Id), ("into", id)))); } return v; });
        i.History = Live(f => Ui.V(W.S.NavalReports.Where(n => n.A == f.Country || n.B == f.Country).TakeLast(12).Reverse().Select(n => (Control)Ui.L($"{Tx.Date(n.Hour)} {Tx.Sea(n.Zone)}: {Tx.Name(n.A)} – {Tx.Name(n.B)}", 13, null, true)).ToArray())); return i;
    }
    Inspection ConvoyPanel(int id)
    {
        var i = Make(new("convoy", id), T("in.troopship"), "ship"); i.State = () => { if (W.S.Convoys.Find(c => c.Id == id) is not { } c) return Note(T("unit.gone")); return Ui.V([Row("in.from", Tx.Region(c.From)), Row("in.to", c.ToSector >= 0 ? Tx.Sector(c.ToSector) : Tx.Region(Math.Max(0, c.ToRegion))), Row("in.ships", Tx.N(c.Ships * 10)), Row("in.next", T("ui.hours", Math.Max(0, c.NextHour - W.Hour))), c.Note != "" ? Ui.L(T(c.Note), 13, Ui.Bad, true) : null, .. c.Divisions.Where(W.DivById.ContainsKey).Select(d => UnitLine(W.DivById[d]))]); }; return i;
    }
    Inspection WarPanel(int id)
    {
        var w = W.S.Wars.Find(x => x.Id == id)!; var i = Make(new("war", id), Tx.Stored(w.Name), "sword"); int side = w.A.Members.Contains((short)Me) ? 0 : w.D.Members.Contains((short)Me) ? 1 : -1;
        i.State = () => WarFace(w);
        i.Causes = () => Ui.V([Row("war.cause", w.Cause == "" ? "–" : App.I.Loc.Has("war.c_" + w.Cause) ? T("war.c_" + w.Cause) : Tx.Stored(w.Name)), Ui.H2(T("war.goals")), .. w.Goals.Take(20).Select(g => (Control)Ui.L($"{Tx.Name(g.By)} → {Tx.Name(g.Against)}: {T("peace.k_" + (g.Kind == "regions" ? "regions" : g.Kind))} {string.Join(", ", g.Regions.Take(6).Select(Tx.Region))}", 13, null, true))]);
        i.Options = () => side < 0 ? Note(T("war.not_ours")) : Ui.V(Cmd("dove", T("cmd.peace_talks"), () => { PeaceWar = id; OpenBook("diplo", "peace"); }), Cmd("history", T("cmd.map_history"), () => SetMode("history")));
        i.History = () => Ui.V([.. w.Log.AsEnumerable().Reverse().Take(40).Select(x => (Control)Ui.L(Tx.Date(x.Hour) + "  " + Tx.T(x.Text), 13, null, true)), LogList(x => x.Ref == id && x.Kind == "war")]); i.Related = () => Ui.V(W.S.Reports.Where(b => b.Attacker >= 0 && w.A.Members.Concat(w.D.Members).Contains(b.Attacker)).TakeLast(20).Reverse().Select(b => (Control)Link(new("battle", b.Id), $"{Tx.Date(b.Start)} {Tx.Sector(b.Sector)}", "sword")).ToArray()); return i;
    }
    Inspection OpPanel(int id)
    {
        Operation? O() => W.S.Operations.Find(o => o.Id == id); var i = Make(new("op", id), O()?.Name ?? "–", "target"); Func<Control> Live(Func<Operation, Control> g) => () => O() is { } o ? g(o) : Note(T("unit.gone"));
        i.State = Live(o => { var v = Ui.V(Row("unit.status", T("opst." + o.State), o.State == OpState.Failed ? Ui.Bad : null)); if (o.Blocked.Key != "op.ok") v.AddChild(Ui.L(T("op.waits", Tx.T(o.Blocked)), 13, Ui.Bad, true)); for (int n = 0; n < o.Phases.Count; n++) { var p = o.Phases[n]; bool now = n == o.Current && o.State is OpState.Running or OpState.Waiting; v.AddChild(Ui.Card(Ui.V([Ui.L($"{n + 1}. {(p.Name == "" ? T("opk." + p.Kind) : p.Name)}", 14, now ? Ui.Accent : null, false, true), Note(T(p.Kind == "air" ? "op.phase_air" : "op.phase_line", T("opk." + p.Kind), p.Kind == "air" ? W.Ops.Wings(o, p).Count : W.Ops.Units(o, p).Count, string.Join(", ", p.Targets.Take(3).Select(t => PlaceText(p, t))))), .. p.Start.Select(k => CondLine(o, p, k)), .. p.Abort.Select(k => (Control)Ui.L("✕ " + T("op.if_abort", CondText(p, k)), 12, Ui.Soft, true)), .. p.Retreat.Select(k => (Control)Ui.L("↩ " + T("op.if_retreat", CondText(p, k)), 12, Ui.Soft, true))]), now ? Ui.Lit : Ui.Plate, 6)); } return v; });
        i.Causes = Live(o => { var v = Ui.V(); var e = W.Ops.Validate(o); v.AddChild(Ui.L(e == "" ? T("op.valid") : T(e), 14, e == "" ? Ui.Good : Ui.Bad, true)); foreach (var x in o.Log.AsEnumerable().Reverse().Take(30)) v.AddChild(Ui.L(Tx.DateH(x.Hour) + "  " + Tx.T(x.Text), 13, null, true)); return v; });
        i.Options = Live(o => Ui.V(o.State is OpState.Draft or OpState.Failed or OpState.Cancelled ? Cmd("play", T("op.approve"), () => Do("operation", ("action", "approve"), ("id", id))) : null, o.State is OpState.Draft or OpState.Paused or OpState.Failed or OpState.Cancelled ? Cmd("design", T("op.edit"), () => OpenPlanner(o)) : null, o.State < OpState.Done && o.State != OpState.Draft ? Cmd("pause", T(o.State == OpState.Paused ? "op.resume" : "op.pause"), () => Do("operation", ("action", "pause"), ("id", id))) : null, o.State < OpState.Done ? Cmd("close", T("op.cancel"), () => Do("operation", ("action", "cancel"), ("id", id))) : null, o.State is OpState.Draft or >= OpState.Done ? Cmd("trash", T("op.delete"), () => { Do("operation", ("action", "delete"), ("id", id)); ClearSide(); }) : null)); return i;
    }
    Control CondLine(Operation o, Phase p, Condition k) { var (ok, now) = o.State is OpState.Draft ? (true, -1) : (W.Ops.Met(o, p, k), W.Ops.Test(o, p, k).now); return Ui.H(Ui.Icon(ok ? "check" : "close", 14, ok ? Ui.Good : Ui.Bad), Ui.L(CondText(p, k) + (o.State != OpState.Draft && !Simulation.Military.OperationSystem.Plain(k.Op) && !Simulation.Military.OperationSystem.YesNo(k.Op) ? $" ({T("op.now", now)})" : ""), 12, null, true)); }
    public static string CondText(Phase p, Condition k)
    {
        var cmp = Simulation.Military.OperationSystem.Compare(p, k); string s = cmp == "!=" ? T("cond.not", T("condn." + k.Op)) : T("cond." + k.Op, k.Op == "control" ? int.TryParse(k.Arg, out int at) ? Tx.Sector(at) : T("cond.target") : k.Arg, k.Value, T(Simulation.Military.OperationSystem.Word(cmp))); return k.Hours > 0 ? T("cond.lasting", s, k.Hours) : s;
    }
}
