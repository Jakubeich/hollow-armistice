using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Navy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

/// <summary>Battle tactics, the limit of special forces, ships made of modules, and the staff work of states without a player.</summary>
public class TacticTests
{
    static WorldSim New(string me) { var w = W.New(); w.CheckBalance = false; if (me != "") w.Tag(me)!.HumanControlled = true; return w; }
    [Fact(DisplayName = "Tactics follow their conditions, a counter cancels the other side and scouting wins the choice")]
    public void Choice()
    {
        Assert.Equal(Tactics.All.Length, Tactics.All.Select(t => t.Id).Distinct().Count()); foreach (var t in Tactics.All) { if (t.Beats != "") { var o = Tactics.Find(t.Beats)!; Assert.NotEqual(t.Attack, o.Attack); Assert.Equal(t.Phase, o.Phase); } if (t.Next != "") foreach (bool side in new[] { true, false }) Assert.Contains(Tactics.All, x => x.Phase == t.Next && x.Attack == side && x.Need == ""); }
        var poor = new SideTraits { Level = 1, Recon = 5, Preferred = "", General = "", Ground = Terrain.Forest }; var good = new SideTraits { Level = 8, Recon = 25, Preferred = "", General = "", Speed = 1000, Armour = 1000, Guns = 500, Ground = Terrain.Forest }; var rng = new Rng(7); int lost = 0, won = 0;
        for (int i = 0; i < 4000; i++) { var b = new Battle(); Tactics.Choose(b, poor, good, rng); Assert.True(Tactics.Can(Tactics.Find(b.AttTactic)!, poor)); Assert.True(Tactics.Can(Tactics.Find(b.DefTactic)!, good)); if (Tactics.Beaten(b, true)) lost++; if (Tactics.Beaten(b, false)) won++; } Assert.True(lost > won * 2, $"{lost} {won}");
        int Often(string wish) { var r = new Rng(3); int n = 0; var s = poor; s.General = wish; for (int i = 0; i < 4000; i++) { var b = new Battle(); Tactics.Choose(b, s, s, r); if (b.AttTactic == "crossing") n++; } return n; } poor.River = true; Assert.True(Often("crossing") > Often("") * 3 / 2);
        var x = new Battle { AttTactic = "pierce", DefTactic = "ambush" }; Assert.True(Tactics.Beaten(x, true)); Assert.Equal(800, Tactics.Damage(x, true)); x.DefTactic = "defend"; Assert.Equal(1200, Tactics.Damage(x, true)); Assert.Equal(1050, Tactics.Damage(x, false));
    }
    [Fact(DisplayName = "A battle draws tactics every day, keeps them in a save and shows them to the player")]
    public void In_battle()
    {
        var w = New(""); var ger = w.Tag("GER")!; var pol = w.Tag("POL")!; w.War.Declare(ger, pol, "test", []); Battle? b = null; for (int d = 0; d < 60 && b == null; d++) { w.Days(1); b = w.S.Battles.FirstOrDefault(x => x.Hours > 30); } Assert.NotNull(b); Assert.All(w.S.Battles, x => Assert.True(x.AttTactic == "" || Tactics.Find(x.AttTactic)!.Attack && !Tactics.Find(x.DefTactic)!.Attack)); Assert.True(b!.Days.Count >= 2, b.Days.Count + " / " + b.Hours); foreach (var x in w.S.Battles) foreach (bool att in new[] { true, false }) { var l = w.Land.Lines(x, att); Assert.Equal((att ? x.Att : x.Def).Count, l.Fighting.Count + l.Reserve.Count); Assert.True(l.Room > 0 && (l.Used >= l.Room || l.Reserve.All(d => d.BusyUntil > w.Hour)), $"{l.Used}/{l.Room}"); } var v = w.Clone(); w.Days(4); v.Days(4); Assert.Equal(Json.Hash(w.S), Json.Hash(v.S));
        ger.HumanControlled = true; Assert.True(w.Do("GER", "tactic", ("id", -1), ("tactic", "blitz")).Ok); Assert.Equal("blitz", ger.Tactic); Assert.Equal("cmd.value", w.Do("GER", "tactic", ("tactic", "storm")).Reason.Key); var m = ger.Commanders.First(x => x.Branch == "land"); Assert.True(w.Do("GER", "tactic", ("id", m.Id), ("tactic", "delay")).Ok); Assert.Equal("delay", m.Tactic);
    }
    [Fact(DisplayName = "Special battalions stop at a twentieth of the others and never below twenty-four")]
    public void Special()
    {
        var w = New("GER"); var c = w.Tag("GER")!; var line = new int[(int)Bat.Count]; line[(int)Bat.Mountain] = 9; for (int i = 0; i < c.Tech.Length; i++) c.Tech[i] = 1; c.ArmyExp = 5000; Assert.True(w.Do("GER", "template_save", ("id", -1), ("name", "Horská"), ("line", line), ("support", new int[(int)Bat.Count])).Ok); var t = c.Templates[^1]; var (have, max) = w.Land.Special(c); Assert.True(max >= 24); c.Recruits += 5_000_000;
        for (int i = 0; i < 20; i++) w.Do("GER", "raise", ("template", t.Id), ("region", c.Capital)); (have, max) = w.Land.Special(c); Assert.True(have <= max && have + 9 > max, $"{have}/{max}"); Assert.Equal("train.special", w.Do("GER", "raise", ("template", t.Id), ("region", c.Capital)).Reason.Key); line = [.. line]; line[(int)Bat.Mountain] = 20; Assert.Equal("train.special", w.Do("GER", "template_save", ("id", t.Id), ("name", "Horská"), ("line", line), ("support", new int[(int)Bat.Count])).Reason.Key);
        var foot = w.S.Divisions.First(d => d.Country == c.Id && LandSystem.SpecialOf(c.Templates.Find(x => x.Id == d.Template)!) == 0); w.Do("GER", "set_template", ("units", new[] { foot.Id }), ("template", t.Id)); Assert.NotEqual(t.Id, foot.Template);
    }
    [Fact(DisplayName = "Changes of a division template cost army experience, gained by fighting and exercises")]
    public void Experience()
    {
        var w = New("GER"); var c = w.Tag("GER")!; var t = c.Templates[0]; Assert.InRange(c.ArmyExp, 200, 600); CommandResult Save(int id, int[] line, int[] sup, string name) => w.Do("GER", "template_save", ("id", id), ("name", name), ("line", line), ("support", sup)); int had = c.ArmyExp; Assert.True(Save(-1, t.Line, t.Support, "Kopie").Ok); Assert.Equal(had, c.ArmyExp); var copy = c.Templates[^1];
        int b = Array.FindIndex(copy.Line, x => x > 1); var line = (int[])copy.Line.Clone(); line[b]--; Assert.Equal(5, LandSystem.TemplatePrice(c, line, copy.Support)); var bare = new int[(int)Bat.Count]; Assert.True(LandSystem.TemplatePrice(c, line, bare) >= 5); c.ArmyExp = 49; Assert.Equal("template.exp", Save(copy.Id, line, copy.Support, "Kopie").Reason.Key); c.ArmyExp = 50; Assert.True(Save(copy.Id, line, copy.Support, "Kopie").Ok); Assert.Equal(0, c.ArmyExp); Assert.True(Save(copy.Id, line, copy.Support, "Jiný název").Ok);
        var u = w.S.Divisions.Where(d => d.Country == c.Id && d.Mode == DivMode.Hold).Take(12).Select(d => d.Id).ToArray(); int a = int.Parse(w.Do("GER", "army", ("action", "create"), ("units", u)).Reason.Args[0]); Assert.True(w.Do("GER", "army", ("action", "exercise"), ("id", a), ("value", 1)).Ok); w.Days(11); Assert.True(c.ArmyExp >= 20, c.ArmyExp.ToString()); int calm = c.ArmyExp; w.Do("GER", "army", ("action", "exercise"), ("id", a), ("value", 0)); // every template a state starts with can be edited
        foreach (var x in w.S.Countries.Where(x => x.Alive && !x.Exile)) { var first = x.Templates.ToList(); foreach (var y in first) { var r = w.Do(x.Tag, "template_save", ("id", y.Id), ("name", "Vzor"), ("line", y.Line), ("support", y.Support)); Assert.True(r.Ok, x.Tag + " " + y.Name + " " + r.Reason.Key); } }
        foreach (var x in w.S.Countries) x.ArmyExp = 0; w.Tag("JAP")!.ArmyExp = 0; w.Days(10); Assert.True(w.Tag("JAP")!.ArmyExp > 0);
    }
    [Fact(DisplayName = "Ships are designed from modules, built to the design and rebuilt in a yard")]
    public void Ships()
    {
        var w = New("UKG"); var c = w.Tag("UKG")!; foreach (var h in w.Rules.Hulls) Assert.Equal(Json.Hash(w.Rules.Ships[(int)h.Class]), Json.Hash(w.Yards.Compute(h.Class, w.Yards.Standard(h.Class)))); int dd = (int)ShipClass.Destroyer; var fit = w.Yards.Standard(ShipClass.Destroyer); CommandResult Make(string[] f) => w.Do("UKG", "ship_design", ("class", dd), ("name", "Lovec"), ("modules", string.Join(",", f)), ("from", 0), ("use", "1"));
        c.NavalExp = 100; for (int i = 0; i < c.Tech.Length; i++) c.Tech[i] = 0; Assert.Equal("yard.same", Make(fit).Reason.Key); var bad = (string[])fit.Clone(); bad[0] = ""; Assert.Equal("yard.fixed", Make(bad).Reason.Key); bad[0] = "gun_main_1"; Assert.Equal("cmd.value", Make(bad).Reason.Key); bad[0] = "gun_light_3"; Assert.Equal("yard.tech", Make(bad).Reason.Key); for (int i = 0; i < c.Tech.Length; i++) c.Tech[i] = 1; bad[6] = "torpedo_1"; c.NavalExp = 5; Assert.Equal("yard.exp", Make(bad).Reason.Key); c.NavalExp = 100; Assert.True(Make(bad).Ok); Assert.Equal(94, c.NavalExp);
        int id = c.ActiveShip[dd]; var a = w.Yards.Stats(c, ShipClass.Destroyer, id); var b = w.Rules.Ships[dd]; Assert.Equal(b.Attack + 8, a.Attack); Assert.Equal(b.Torpedo + 16, a.Torpedo); Assert.Equal(b.Work + 180 + 250, a.Work); Assert.True(w.Yards.Cost(c, ShipClass.Destroyer, id) > 1000);
        // new ships follow the design in use, an old one needs a harbour with a yard
        int port = w.RegionsOf[c.Id].First(r => w.Map.Regions[r].PortZone >= 0 && w.S.Regions[r].Eff(Bld.Shipyard) >= 300); w.Navy.Launch(c, ShipClass.Destroyer, port); Assert.Equal(id, w.S.Ships[^1].Design); var old = w.S.Ships.First(s => s.Country == c.Id && s.Class == ShipClass.Destroyer && s.Design == 0); var f = w.ForceById[old.Force]; f.Port = -1; Assert.Equal("yard.port", w.Do("UKG", "ship_refit", ("ships", new[] { old.Id }), ("design", id)).Reason.Key); f.Port = port; f.Zone = -1; int all = w.Navy.Ships(f).Count; Assert.True(w.Do("UKG", "ship_refit", ("ships", new[] { old.Id }), ("design", id)).Ok); Assert.True(all == 1 || old.Force != f.Id && w.Navy.Ships(f).Count == all - 1);
        Assert.Equal("navy.refitting", w.Do("UKG", "force_mission", ("id", old.Force), ("mission", (int)NavalMission.Patrol), ("zone", w.Map.Regions[port].PortZone)).Reason.Key); Assert.True(w.Yards.RefitCost(c, old, 0) >= 0 && old.RefitNeed < a.Work * 1000L); for (int d = 0; d < 200 && old.Refit >= 0; d++) { w.Stock(port, Good.Steel) += 5000; w.Days(1); } Assert.Equal(id, old.Design); Assert.Equal(-1, old.Refit); var v = w.Clone(); Assert.Equal(a.Attack, v.Yards.Stats(v.Tag("UKG")!, ShipClass.Destroyer, id).Attack); Assert.True(w.Do("UKG", "ship_retire", ("id", id)).Ok); Assert.Equal(0, c.ActiveShip[dd]); Assert.Equal(a.Attack, w.Yards.Stats(c, ShipClass.Destroyer, id).Attack);
    }
    [Fact(DisplayName = "States without a player draw plans, prepare them, lead them out and give them up after the war")]
    public void Staff()
    {
        var w = New(""); var ger = w.Tag("GER")!; var pol = w.Tag("POL")!; w.Days(10); Assert.All(ger.Armies, a => Assert.Empty(a.Plans)); w.War.Declare(ger, pol, "test", []); int plans = 0, top = 0; bool ran = false; for (int d = 0; d < 60 && pol.Alive && !pol.Exile; d++) { w.Days(1); plans = Math.Max(plans, ger.Armies.Count(a => a.Plans.Any(p => p.Kind == PlanKind.Offensive))); ran |= ger.Armies.Any(a => a.Running); top = Math.Max(top, w.S.Divisions.Where(d => d.Country == ger.Id).Max(d => d.Plan)); }
        Assert.True(plans > 0, "no plan"); Assert.True(ran, "never led out"); Assert.True(top > 60, "bonus " + top); Assert.Contains(w.S.Countries.SelectMany(c => c.Commanders), m => m.Talents.Count > 0); Assert.All(w.S.Countries.SelectMany(c => c.Commanders), m => Assert.True(Talents.Free(m) >= 0)); Assert.All(ger.Armies.Where(a => a.Group), g => Assert.True(ger.Armies.Count(a => a.Parent == g.Id) <= LandSystem.GroupLimit)); Assert.All(w.S.Divisions.Where(d => d.Country == ger.Id && d.Army >= 0), d => Assert.False(ger.Armies.Find(a => a.Id == d.Army)?.Group ?? false));
    }
}
