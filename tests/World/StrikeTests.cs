using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Tests;

/// <summary>Character of commanders, and landings and drops of computer governments by the same plans as a player's.</summary>
public class StrikeTests
{
    static WorldSim New(string year = "1937") { var w = W.New(year); w.CheckBalance = false; return w; }

    [Fact(DisplayName = "Invented commanders get a character by lot, real ones only documented traits, and state traits stay with their states")]
    public void Characters()
    {
        var w = New("1941"); foreach (var c in w.S.Countries) foreach (var m in c.Commanders)
            {
                if (m.Fictional) Assert.InRange(m.Natures!.Count, 1, 2); foreach (var id in m.Natures ?? []) { var n = Natures.Find(id)!; Assert.NotNull(n); Assert.True(n.Branch == "" || n.Branch == m.Branch, id); if (!m.Fictional) Assert.True(n.Tags.Length > 0, m.Name); if (m.Fictional && n.Tags.Length > 0) Assert.Contains(c.Tag, n.Tags); }
            }
        var ger = w.Tag("GER")!; Assert.Contains("desert_fox", ger.Commanders.Single(m => m.Name == "Erwin Rommel").Natures!); Assert.Contains("lineage", w.Tag("JAP")!.Commanders.Single(m => m.Name == "Hideki Tódžó" || m.Name == "Hisaiči Terauči").Natures!);
    }

    [Fact(DisplayName = "Character changes battles, learning, preparation and prices, and takes no place of a chosen trait")]
    public void Effects()
    {
        var w = New(); var c = w.Tag("GER")!; var st = w.Land.Stats(c.Id, c.Templates[0].Id); Commander Of(params string[] n) => new() { Name = "Test", Level = 1, Natures = [.. n] };
        Assert.Equal(100, Natures.Battle(Of("desert_fox"), st, true, Terrain.Desert, false)); Assert.Equal(0, Natures.Battle(Of("desert_fox"), st, true, Terrain.Plains, false)); Assert.Equal(40, Natures.Battle(Of("bold"), st, true, Terrain.Plains, false)); Assert.Equal(-40, Natures.Battle(Of("bold"), st, false, Terrain.Plains, false)); Assert.Equal(40, Natures.Battle(Of("freedom"), st, false, Terrain.Plains, true));
        Assert.Equal(750, Natures.Learning(Of("old_guard"))); Assert.Equal(24000, Natures.PromoteCost(Of("lineage"))); Assert.Equal(15000, Natures.PromoteCost(Of("connected"))); Assert.Equal(1, Talents.Free(Of("bold", "staff_school")));
        var m = Of(); m.Id = w.Id(); c.Commanders.Add(m); var a = new Army { Id = w.Id(), Commander = m.Id }; c.Armies.Add(a); int cap = w.Plans.BonusCap(c, a), days = w.Plans.LandingDays(c, a, 10); long price = w.Plans.AbilityCost(c, a, "force");
        m.Natures = ["staff_school", "gallipoli", "civil_war"]; Assert.Equal(cap + 30, w.Plans.BonusCap(c, a)); Assert.True(w.Plans.LandingDays(c, a, 10) < days); Assert.Equal(price * 8 / 10, w.Plans.AbilityCost(c, a, "force"));
    }

    [Fact(DisplayName = "A computer government lands by a plan of an army: the limit, the preparation and the port are those of a player")]
    public void Landing_by_plan()
    {
        var w = New(); var jap = w.Tag("JAP")!; BattlePlan? plan = null; Army? army = null; int first = -1; bool landed = false; int most = 0;
        for (int d = 0; d < 300 && !landed; d++)
        {
            for (int h = 0; h < 24; h++) w.Step(); foreach (var a in jap.Armies) foreach (var p in a.Plans) if (p.Kind == PlanKind.Invasion) { if (plan == null) { plan = p; army = a; first = (int)w.Day; } most = Math.Max(most, w.S.Divisions.Count(x => x.Order == p.Id)); Assert.True(p.Ready <= 1000); if (p.Sent) Assert.Equal(1000, p.Ready); }
            landed = plan != null && w.S.Log.Any(e => e.Text.Key == "log.landed" && e.Country == jap.Id);
        }
        Assert.NotNull(plan); Assert.True(landed); Assert.InRange(most, 1, w.Plans.LandingCap(jap.Id)); Assert.True(w.Day - first >= 7); Assert.True(w.Map.Regions[plan!.From].PortZone >= 0); Assert.DoesNotContain(w.S.Operations, o => o.Country == jap.Id && o.Phases.Count > 0 && o.Phases[^1].Kind == "landing" && w.AtWar(jap.Id, w.S.Control[o.Phases[^1].Targets[0]]) && o.State < OpState.Running); Assert.NotNull(army);
    }

    [Fact(DisplayName = "Troops exhausted on the beach go home instead of storming it again every day")]
    public void Failed_landing()
    {
        var w = New(); foreach (var x in w.S.Countries) x.HumanControlled = true; var jap = w.Tag("JAP")!; var chi = w.Tag("CHI")!; if (!w.AtWar(jap.Id, chi.Id)) w.War.Declare(jap, chi, "test", []);
        int home = w.RegionsOf[jap.Id].First(r => w.Map.Regions[r].PortZone >= 0 && w.S.Regions[r].Eff(Bld.Port) >= 1000); int beach = Enumerable.Range(0, w.R).Where(r => w.S.Regions[r].Admin == chi.Id && w.Map.Regions[r].PortZone >= 0 && w.S.Control[w.Map.Regions[r].PortSector] == chi.Id).Select(r => w.Map.Regions[r].PortSector).First(s => w.Navy.SeaPath(jap.Id, w.Map.Regions[home].PortZone, w.Map.SectorZones[s][0]).Length > 0);
        var d = w.S.Divisions.First(x => x.Country == jap.Id && x.Mode == DivMode.Hold && x.Sector >= 0); foreach (var g in w.S.Divisions.Where(x => x.Country == chi.Id && x.Mode == DivMode.Hold && x.Sector >= 0).Take(6).ToList()) w.MoveDivision(g, beach); w.MoveDivision(d, w.Map.Regions[home].PortSector);
        Assert.Equal("", w.Navy.Embark(jap, [d], -1, beach, -1)); bool fought = false; int days = 0; for (; days < 90 && w.S.Convoys.Any(v => v.Divisions.Contains(d.Id)); days++) for (int h = 0; h < 24; h++) { w.Step(); if (d.Mode == DivMode.Attack) { fought = true; d.Cohesion = Math.Min(d.Cohesion, 12000); } }
        Assert.True(fought); Assert.True(days < 90); Assert.False(w.DivById.ContainsKey(d.Id) && d.Sector == beach);
    }

    [Fact(DisplayName = "A computer government raises paratroopers for its transport planes and drops them behind the front by a plan")]
    public void Drop_by_plan()
    {
        var w = New("1941"); var c = w.Tag("GER")!; c.Tech[w.Rules.TechIndex["airborne"]] = 1; c.ArmyExp = 5000; bool plan = false, dropped = false;
        for (int d = 0; d < 400 && !dropped; d++) { foreach (var x in w.S.Wings) if (x.Country == c.Id && x.Type == Good.TransportPlanes) x.Planes = x.Ready = 100; for (int h = 0; h < 24; h++) w.Step(); plan |= c.Armies.Any(a => a.Plans.Any(p => p.Kind == PlanKind.Paradrop)); dropped = w.S.Log.Any(e => e.Text.Key == "log.dropped" && e.Country == c.Id); }
        Assert.Contains(w.S.Divisions, d => d.Country == c.Id && PlanSystem.Airborne(w.TemplateIndex[c.Id][d.Template])); Assert.True(plan); Assert.True(dropped);
    }

    [Fact(DisplayName = "A government that lost its homeland and its last fighting ally gives up its remnant after two months and the war can end")]
    public void Remnant_surrenders()
    {
        var w = New("1941"); foreach (var x in w.S.Countries) x.HumanControlled = false; var ita = w.Tag("ITA")!; var uk = w.Tag("UKG")!; Assert.True(w.AtWar(ita.Id, uk.Id)); int keep = w.RegionsOf[ita.Id].Where(r => w.Map.DistRegions(r, ita.HomeCapital) > 1500).MinBy(r => w.S.Regions[r].Civilians);
        for (int s = 0; s < w.S.Control.Length; s++) if (w.S.Control[s] == ita.Id && w.Map.SectorRegion[s] != keep) w.Land.SetControl(s, uk.Id); w.RefreshDiplomacy(); foreach (var r in w.S.Regions) if (r.Admin == ita.Id && r.Id != keep) w.War.ChangeAdmin(r, uk.Id, true); w.RefreshRegions();
        foreach (var o in w.S.Countries) if (o != ita && w.War.SameSide(o.Id, ita.Id)) o.Collapsed = true; foreach (var d in w.S.Divisions.Where(d => d.Country == ita.Id || w.S.Countries[d.Country].Collapsed).ToList()) w.Land.Surrender(d, uk); /* nobody takes Italy back meanwhile */ ita.Collapsed = true; ita.Exile = false; int days = 0; Assert.True(w.War.BestHost(ita) >= 0); /* a neutral friend */ Assert.True(w.War.HomeShare(ita) < 60);
        for (; days < 90 && w.S.Wars.Any(x => x.End < 0 && x.A.Members.Concat(x.D.Members).Contains(ita.Id)); days++) { foreach (var o in w.S.Countries) if (o != ita && w.War.SameSide(o.Id, ita.Id)) o.Collapsed = true; /* whoever joins later stands no better */ for (int h = 0; h < 24; h++) w.Step(); }
        Assert.InRange(days, 30, 75);
    }
}
