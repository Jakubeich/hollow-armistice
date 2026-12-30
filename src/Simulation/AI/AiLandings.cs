using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.AI;

/// <summary>Naval invasions and parachute drops of states without a player. They are ordinary plans of an army: the same limit, preparation and command of the sea or air as for a player.</summary>
public sealed partial class AiSystem
{
    static bool IsStrike(BattlePlan p) => p.Kind is PlanKind.Invasion or PlanKind.Paradrop;
    static BattlePlan? StrikeOf(Army a) { foreach (var p in a.Plans) if (IsStrike(p)) return p; return null; }

    readonly HashSet<int> apart = []; long apartAt = -1; int apartOf = -1;
    /// <summary>Divisions that wait for a landing or a drop, and paratroopers who have aircraft; the front does not take them.</summary>
    bool Apart(Country c, Division d)
    {
        if (apartAt != w.Hour || apartOf != c.Id)
        {
            apartAt = w.Hour; apartOf = c.Id; apart.Clear(); foreach (var a in c.Armies) if (StrikeOf(a) is { } p) foreach (var x in S.Divisions) if (x.Order == p.Id) apart.Add(x.Id);
            if (w.TemplateIndex[c.Id].Values.Any(PlanSystem.Airborne) && Lift(c) >= PlanSystem.PlanesPerDivision && w.War.HomeShare(c) > 700) foreach (var x in S.Divisions) if (x.Country == c.Id && x.Isolated == 0 && Para(c, x)) apart.Add(x.Id);
        }
        return apart.Count > 0 && apart.Contains(d.Id);
    }
    bool Para(Country c, Division d) => w.TemplateIndex[c.Id].TryGetValue(d.Template, out var t) && PlanSystem.Airborne(t);
    /// <summary>Transport planes of the state that can fly.</summary>
    int Lift(Country c) { int n = 0; foreach (var x in S.Wings) if (x.Country == c.Id && x.Type == Good.TransportPlanes) n += x.Ready; return n; }

    /// <summary>A new army for one landing or drop, or an empty one that is left, with the free general who plans best.</summary>
    Army? StrikeArmy(Country c, bool sea)
    {
        var full = new HashSet<int>(); foreach (var d in S.Divisions) if (d.Country == c.Id) full.Add(d.Army); var a = c.Armies.Find(x => !x.Group && x.Plans.Count == 0 && !full.Contains(x.Id)); if (a == null) { if (c.Armies.Count >= 70) return null; a = new Army { Id = w.Id(), Name = $"@army.n|{c.Armies.Count(x => !x.Group) + 1}" }; c.Armies.Add(a); }
        var busy = c.Armies.Where(x => x != a && (x.Group || full.Contains(x.Id))).Select(x => x.Commander).ToHashSet(); int Fit(Commander m) => m.Planning * 2 + m.Mobile + (Talents.Has(m, sea ? "invader" : "commando") ? 10 : 0) + (sea && Natures.Has(m, "gallipoli") ? 3 : 0);
        var g = c.Commanders.Where(m => m.Branch == "land" && !busy.Contains(m.Id)).OrderByDescending(Fit).ThenBy(m => m.Id).FirstOrDefault(); if (g == null && w.Plans.Hire(c, "land", out int id) == "") g = c.Commanders.Find(m => m.Id == id); if (g != null) { foreach (var x in c.Armies) if (x != a && x.Commander == g.Id) x.Commander = -1; a.Commander = g.Id; } a.Stance = 1; return a;
    }
    /// <summary>Draws the plan and gives it the divisions. False when the rules do not allow it.</summary>
    bool Strike(Country c, List<Division> l, PlanKind kind, int from, int target)
    {
        var a = StrikeArmy(c, kind == PlanKind.Invasion); if (a == null) return false; foreach (var d in l) { w.Land.Stop(d); d.Army = a.Id; d.Order = -1; d.Post = -1; d.Drill = false; }
        apartAt = -1; if (w.Plans.Add(c, a, kind, -1, from, [target], [], false, l.Select(d => d.Id).ToArray(), out _) != "") return false; a.Running = true; return true;
    }

    // ---------------------------------------------------------------- care of the plans
    /// <summary>Every day: leaves behind who cannot reach the port, gives special orders and drops plans that have lost their sense.</summary>
    void Strikes(Country c)
    {
        if (c.HumanControlled) return; foreach (var a in c.Armies)
        {
            if (StrikeOf(a) is not { } p || p.Sent) continue; int t = p.Line[0]; long age = w.Hour - p.Since; int from = p.From; var l = new List<Division>(); foreach (var d in S.Divisions) if (d.Order == p.Id) l.Add(d);
            if (age > 24 * 35 && p.Ready == 0) foreach (var d in l.ToArray()) if (d.Sector < 0 || Map.SectorRegion[d.Sector] != from) { d.Order = -1; d.Post = -1; l.Remove(d); apartAt = -1; }
            long foe = 0, own = 0; foreach (var x in c.Contacts) if (x.Hour > w.Hour - 24 * 5 && x.Sector == t) foe += x.Strength; foreach (var d in l) own += Str(d); int holder = S.Control[t];
            if (l.Count < (p.Kind == PlanKind.Invasion ? 3 : 1) || w.Pass(c.Id, holder) || !w.AtWar(c.Id, holder) || HoldsLine(c, holder) || own * 2 < foe * 3 || age > 24 * (p.Kind == PlanKind.Invasion ? 260 : 60) || p.Kind == PlanKind.Paradrop && p.Ready >= 1000 && p.Note is "plan.guarded" or "air.range" or "plan.planes") { Drop(c, a); apartAt = -1; continue; }
            a.Running = !Together(c, p, age); if (p.Kind == PlanKind.Invasion && p.Ready < 500 && a.Commander >= 0 && a.AbilityUntil <= w.Hour) w.Plans.Order(c, a, "landing");
        }
    }
    /// <summary>Beaches near each other that were planned within a month are attacked on the same day: who is ready first waits for the others.</summary>
    bool Together(Country c, BattlePlan p, long age)
    {
        if (p.Kind != PlanKind.Invasion || age > 24 * 180) return false; foreach (var a in c.Armies) if (StrikeOf(a) is { Kind: PlanKind.Invasion, Sent: false } q && q != p && q.Ready < 1000 && Math.Abs(q.Since - p.Since) <= 24 * 30 && Map.Dist(q.Line[0], p.Line[0]) < 350) return true; return false;
    }
    /// <summary>Seas on the way of landings that are being prepared by the state and its allies and are not commanded yet; warships go there first.</summary>
    List<int> Crossing(Country c)
    {
        var need = new List<int>(); foreach (var o in S.Countries) if (o.Alive && (o.Id == c.Id || w.War.SameSide(c.Id, o.Id))) foreach (var a in o.Armies) foreach (var p in a.Plans) if (p.Kind == PlanKind.Invasion && (o.Id == c.Id || p.Ready >= 700)) foreach (int z in w.Navy.SeaPath(o.Id, Map.Regions[p.From].PortZone, Map.SectorZones[p.Line[0]][0])) { var s = S.Seas[z]; if ((s.Control < 0 || !w.Allied(c.Id, s.Control) || s.ControlShare < 650) && !need.Contains(z)) need.Add(z); } return need;
    }

    // ---------------------------------------------------------------- landings
    /// <summary>The port nearest to the target from which there is a way over the sea.</summary>
    int PortFor(Country c, int home, int target)
    {
        int best = -1, bd = int.MaxValue; for (int r = 0; r < w.R; r++) { var x = Map.Regions[r]; if (x.PortZone < 0 || compId[x.PortSector] != home || !w.Pass(c.Id, S.Regions[r].Admin) || S.Regions[r].Eff(Bld.Port) < 700) continue; int d = Map.Dist(x.PortSector, target); if (d < bd && w.Navy.SeaPath(c.Id, x.PortZone, Map.SectorZones[target][0]).Length > 0) { bd = d; best = r; } } return best;
    }
    /// <summary>Divisions already ordered to land in each part of the land, for the whole alliance.</summary>
    void PlannedLandings(Country c, Action<int, int> add) { foreach (var o in S.Countries) if (o.Id == c.Id || w.War.SameSide(c.Id, o.Id)) foreach (var a in o.Armies) foreach (var p in a.Plans) if (p.Kind == PlanKind.Invasion) { int n = 0; foreach (var d in S.Divisions) if (d.Order == p.Id) n++; add(p.Line[0], n); } }

    // ---------------------------------------------------------------- drops
    /// <summary>Paratroopers are raised once there are aircraft for them: a division for every forty, three at most.</summary>
    bool RaisePara(Country c)
    {
        int tech = w.Rules.TechIndex.GetValueOrDefault("airborne", -1); if (c.HumanControlled || tech < 0 || c.Tech[tech] != 1) return false; int want = Math.Min(3, Lift(c) / PlanSystem.PlanesPerDivision); if (want == 0) return false; int have = 0; foreach (var d in S.Divisions) if (d.Country == c.Id && Para(c, d)) have++; if (have >= want) return false;
        var t = c.Templates.Find(x => !x.Retired && PlanSystem.Airborne(x)); if (t == null)
        {
            var line = new int[(int)Bat.Count]; line[(int)Bat.Airborne] = 6; var sup = new int[(int)Bat.Count]; int price = LandSystem.TemplatePrice(c, line, sup) * 10; if (c.ArmyExp < price || c.Templates.Count >= 30) return false; c.ArmyExp -= price; t = new Template { Id = w.Id(), Name = "@tpl.para", Line = line, Support = sup }; c.Templates.Add(t); w.Land.TemplateChanged(c.Id);
        }
        return w.Land.Raise(c, t.Id, c.Capital, w.Commands.DivisionName(c, t)) != null;
    }
    /// <summary>Once a week: rested paratroopers drop on an empty port, town or capital close behind the front or near a landing of the alliance.</summary>
    void Airdrop(Country c)
    {
        if (c.HumanControlled || c.Exile || !w.AnyWar(c.Id) || Lift(c) < PlanSystem.PlanesPerDivision || c.Armies.Any(a => StrikeOf(a)?.Kind == PlanKind.Paradrop)) return; var l = S.Divisions.Where(d => d.Country == c.Id && Para(c, d) && d.Mode == DivMode.Hold && d.Isolated == 0 && d.Cohesion > 80000 && w.Land.StateOf(d) > 700).OrderBy(d => d.Id).ToList(); if (l.Count == 0) return;
        // the aircraft must stand where the troops can walk or ride to them; the biggest group of paratroopers decides
        Components(c.Id); int land = l.GroupBy(d => compId[d.Sector]).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key; if (land < 0) return; l.RemoveAll(d => compId[d.Sector] != land); bool Here(AirWing k) => compId[Map.Regions[k.Base].Center] == land;
        ReadContacts(c); var landings = new List<int>(); PlannedLandings(c, (t, _) => landings.Add(t)); int range = w.Air.Range(c.Id, Good.TransportPlanes) / 2; AirWing? wing = null; int target = -1; long bs = 0; AirWing? far = null; int towards = -1; long fs = 0;
        for (int r = 0; r < w.R; r++)
        {
            int a = S.Regions[r].Admin; if (!w.AtWar(c.Id, a) || HoldsLine(c, a) || S.Regions[r].AirSide >= 0 && w.AtWar(c.Id, S.Regions[r].AirSide) && S.Regions[r].AirCover > 250) continue; var x = Map.Regions[r]; int t = x.PortZone >= 0 ? x.PortSector : x.Center; if (w.Pass(c.Id, S.Control[t]) || foeAt.GetValueOrDefault(t) > 0) continue;
            // the troops must be relieved soon: own or allied land within two steps, or a landing near by
            bool near = false; long guard = 0; foreach (var q in Map.Links[t]) { guard += foeAt.GetValueOrDefault(q.To); if (w.Pass(c.Id, S.Control[q.To])) near = true; else foreach (var q2 in Map.Links[q.To]) if (w.Pass(c.Id, S.Control[q2.To])) { near = true; break; } } if (!near) foreach (int s in landings) if (s != t && Map.Dist(s, t) < 160) { near = true; break; } if (!near || guard > l.Take(2).Sum(d => (long)Str(d)) * 2) continue;
            long v = 1000 + (S.Countries[a].Capital == r ? 800 : 0) + (x.PortZone >= 0 ? 400 : 0) + S.Regions[r].Civilians / 5000 - guard / 4; foreach (var k in S.Wings) { if (k.Country != c.Id || k.Type != Good.TransportPlanes || k.Ready < PlanSystem.PlanesPerDivision || k.ArriveAt > w.Hour) continue; int d = Map.DistRegions(k.Base, r); if (d <= range && Here(k)) { if (v > bs) { bs = v; target = t; wing = k; } } else if (v * 1000 / d > fs) { fs = v * 1000 / d; far = k; towards = r; } }
        }
        if (target < 0)
        {
            if (far == null) return; int to = -1; long near = Here(far) ? Map.DistRegions(far.Base, towards) - 150 : long.MaxValue; for (int r = 0; r < w.R; r++) { if (r == far.Base || S.Regions[r].Eff(Bld.Airfield) < 700 || compId[Map.Regions[r].Center] != land || !w.Pass(c.Id, S.Regions[r].Admin)) continue; int d = Map.DistRegions(r, towards); if (d < near && Map.DistRegions(far.Base, r) <= w.Air.Range(far) * 2) { near = d; to = r; } } if (to >= 0) w.Air.Transfer(far, to); return;
        }
        l = l.Take(Math.Min(3, wing!.Ready / PlanSystem.PlanesPerDivision)).ToList(); if (Strike(c, l, PlanKind.Paradrop, wing.Base, target)) Note(c, "ai.airdrop", $"#r{Map.SectorRegion[target]}");
    }
}
