using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Diplomacy;

/// <summary>Wars as objects, calls to arms, occupation, capitulation, exile and peace settlements that really change the map.</summary>
public sealed class WarSystem(WorldSim w)
{
    const int G = WorldRules.G; WorldState S => w.S;

    // ---------------------------------------------------------------- strength
    public long Power(int c) => w.Memo(1, c, 0, () =>
    {
        long p = 0; foreach (var d in S.Divisions) if (d.Country == c && d.Mode != DivMode.Training) p += w.Land.Strength(d); foreach (var a in S.Wings) if (a.Country == c) p += a.Planes * 4; foreach (var s in S.Ships) if (s.Country == c) p += w.Rules.Ships[(int)s.Class].Hull / 15; foreach (int r in w.RegionsOf[c]) p += S.Regions[r].B[(int)Bld.ArmsFactory] * 150 + S.Regions[r].B[(int)Bld.VehiclePlant] * 150 + S.Regions[r].Civilians / 60000; return p;
    });
    public bool SameSide(int a, int b) { foreach (var x in S.Wars) if (x.End < 0) { if (x.A.Members.Contains((short)a) && (x.A.Members.Contains((short)b) || x.A.Out.Contains((short)b))) return true; if (x.D.Members.Contains((short)a) && (x.D.Members.Contains((short)b) || x.D.Out.Contains((short)b))) return true; } return false; }
    public void AddLoss(int c, int by, long men) { if (men <= 0) return; foreach (var x in S.Wars) if (x.End < 0 && (x.A.Members.Contains((short)c) && (by < 0 || x.D.Members.Contains((short)by)) || x.D.Members.Contains((short)c) && (by < 0 || x.A.Members.Contains((short)by)))) { var t = S.Countries[c].Tag; x.Losses[t] = x.Losses.GetValueOrDefault(t) + men; break; } }

    // ---------------------------------------------------------------- declaring war
    public bool CanDeclare(Country a, Country b, out string why)
    {
        why = ""; if (a.Id == b.Id || !a.Alive || !b.Alive) why = "offer.gone"; else if (w.AtWar(a.Id, b.Id)) why = "offer.at_war"; else if (w.Allied(a.Id, b.Id)) why = "war.ally"; else if (w.Diplomacy.Has(a.Id, b.Id, TreatyKind.Truce)) why = "war.truce"; else if (a.Exile) why = "war.exile";
        else { int need = a.Gov switch { GovType.Parliamentary or GovType.Presidential or GovType.ConstitutionalMonarchy => 450, GovType.Transitional => 500, GovType.Communist or GovType.Fascist => 150, _ => 250 }; if (a.I(Ind.WarSupport) < need && a.Threat < 700) why = "war.support"; else if (a.I(Ind.Influence) < 60) why = "err.influence"; }
        return why == "";
    }
    public War Declare(Country a, Country b, string cause, List<WarGoal> goals, string name = "")
    {
        if (w.Diplomacy.Find(a.Id, b.Id, TreatyKind.NonAggression) is { } na || (na = w.Diplomacy.Find(b.Id, a.Id, TreatyKind.NonAggression)) != null) { w.Diplomacy.End(na, "broken"); w.Diplomacy.Break(a, b, na.Id); }
        foreach (var g in S.Treaties) if (g.Active && g.Kind == TreatyKind.Guarantee && g.A == a.Id && g.B == b.Id) { w.Diplomacy.End(g, "broken"); w.Diplomacy.Break(a, b, g.Id); }
        // a new victim joins the running war of the same aggressor against a common enemy instead of opening a separate one
        bool Joins(WarSide own, WarSide foes, string n) => own.Members.Contains(a.Id) && (n != "" && n == name || foes.Members.Any(m => w.Allied(m, b.Id) || SameSide(m, b.Id)));
        var war = S.Wars.Find(x => x.End < 0 && (Joins(x.A, x.D, x.Name) || Joins(x.D, x.A, x.Name))); bool lead = war == null || war.A.Members.Contains(a.Id);
        if (war == null) { war = new War { Id = w.Id(), Name = name == "" || S.Wars.Any(x => x.Name == name) ? $"@war.pair|${a.Tag}|${b.Tag}" : name, Cause = cause, Start = w.Hour, Attacker = a.Id, Defender = b.Id }; war.A.Members.Add(a.Id); S.Wars.Add(war); }
        war.Goals.AddRange(goals); w.Shift(a, Ind.Influence, -60, new("cause.war")); w.Shift(a, Ind.Reputation, a.Gov == GovType.Fascist ? -40 : -80, new("cause.war_declared", "$" + b.Tag));
        w.Log("war", 4, new("log.war", "$" + a.Tag, "$" + b.Tag), b.Id, -1, war.Id, a.Id); Enter(war, !lead, b.Id, "attacked"); w.Shift(b, Ind.WarSupport, 250, new("cause.attacked")); w.Shift(b, Ind.Trust, 60, new("cause.attacked")); if (b.I(Ind.Mobilisation) < 700) w.Shift(b, Ind.Mobilisation, 300, new("cause.attacked"));
        foreach (var o in S.Countries) if (o.Id != a.Id && o.Id != b.Id) w.Diplomacy.Remember(o.Id, a.Id, "aggression", w.Allied(o.Id, a.Id) ? 0 : w.Opinion(o.Id, b.Id) > 0 ? -90 : -25, 2);
        Call(war, a.Id, lead); Call(war, b.Id, !lead); w.RefreshDiplomacy(); w.ControlChanged = true; return war;
    }
    public void Enter(War war, bool attackers, int c, string why)
    {
        var side = attackers ? war.A : war.D; var other = attackers ? war.D : war.A; if (side.Members.Contains((short)c) || other.Members.Contains((short)c)) return; side.Members.Add((short)c); side.Members.Sort(); side.Out.Remove((short)c); war.Log.Add(new LogEntry { Hour = w.Hour, Kind = "join", Country = (short)c, Text = new("war.join_" + why, "$" + S.Countries[c].Tag) }); S.Countries[c].CapitulationDays = 0; w.RefreshDiplomacy();
        foreach (var x in S.Countries) if (x.Alive && x.Overlord == c && x.Status is "colony" or "puppet" or "dominion" && !(x.Status == "dominion" && w.Opinion(x.Id, c) < 100)) Enter(war, attackers, x.Id, "subject"); if (S.Countries[c].Overlord >= 0 && S.Countries[c].Status is "colony" or "puppet") Enter(war, attackers, S.Countries[c].Overlord, "overlord");
        // entry through a guarantee must not leave non-aggression pacts with the enemy alive
        foreach (var t in S.Treaties) if (t.Active && t.Kind is TreatyKind.NonAggression or TreatyKind.Trade or TreatyKind.Transit or TreatyKind.MilitaryAccess && w.AtWar(t.A, t.B)) w.Diplomacy.End(t, "war");
    }
    /// <summary>Each binding obligation is used at most once per war, so chains always end.</summary>
    void Call(War war, int principal, bool attackers)
    {
        var queue = new List<(string key, int state, int score, string why)>();
        foreach (var t in S.Treaties) if (t.Active && !attackers && t.Kind == TreatyKind.Guarantee && t.B == principal) queue.Add(("t" + t.Id, t.A, 60, "guarantee"));
        foreach (var al in S.Alliances) if (al.Active && al.Members.Contains((short)principal)) foreach (var m in al.Members) if (m != principal) queue.Add(("a" + al.Id + "-" + m, m, attackers ? -20 : 70, "alliance"));
        foreach (var (key, st, bonus, why) in queue.OrderBy(q => q.state).ThenBy(q => q.key, StringComparer.Ordinal))
        {
            if (war.Called.Contains(key)) continue; war.Called.Add(key); var c = S.Countries[st]; if (!c.Alive || c.Exile || c.Status == "supervised" || war.A.Members.Contains(c.Id) || war.D.Members.Contains(c.Id)) continue; if ((attackers ? war.D.Members : war.A.Members).Any(m => w.Allied(m, st))) continue;
            if (c.HumanControlled) { S.Events.Add(new ActiveEvent { Id = w.Id(), Event = attackers ? "sys_call_attack" : "sys_call_defence", Country = c.Id, Hour = w.Hour, Expires = w.Hour + 72, From = (short)principal, Region = war.Id }); w.Log("war", 4, new("log.called", "$" + S.Countries[principal].Tag, "$" + c.Tag), c.Id, -1, war.Id, principal); continue; }
            int s = bonus + w.Opinion(st, principal) / 12 + (c.I(Ind.WarSupport) - 350) / 10 + (c.I(Ind.Reliability) - 500) / 12; long foes = 0, friends = 1; foreach (var m in attackers ? war.D.Members : war.A.Members) foes += Power(m); foreach (var m in attackers ? war.A.Members : war.D.Members) friends += Power(m); friends += Power(st); s -= (int)Math.Min(45, foes * 12 / friends); if (S.Settings.AiMode == "historical" && c.Flags.ContainsKey("honour." + S.Countries[principal].Tag)) s += 100; if (S.Settings.AiMode == "historical" && c.Flags.ContainsKey("refuse." + S.Countries[principal].Tag)) s -= 200;
            Answer(war, c, principal, attackers, s > 0, why);
        }
    }
    public void Answer(War war, Country c, int principal, bool attackers, bool yes, string why = "alliance")
    {
        if (war.End >= 0) return; var p = S.Countries[principal]; if (yes) { Enter(war, attackers, c.Id, why); w.KeptWord(c, 40, new("cause.kept_word", "$" + p.Tag)); w.Diplomacy.Remember(c.Id, principal, "helped", 150, 1); w.Shift(c, Ind.WarSupport, 120, new("cause.war")); w.Log("war", 3, new("log.joined", "$" + c.Tag, "$" + p.Tag), c.Id, -1, war.Id, principal); w.RefreshDiplomacy(); }
        else { if (!attackers) { w.Shift(c, Ind.Reliability, -120, new("cause.refused_call", "$" + p.Tag)); w.Shift(c, Ind.Reputation, -60, new("cause.refused_call", "$" + p.Tag)); w.Diplomacy.Remember(c.Id, principal, "betrayed", -300, 2); foreach (var t in S.Treaties) if (t.Active && t.Kind == TreatyKind.Guarantee && t.A == c.Id && t.B == principal) w.Diplomacy.End(t, "refused"); } w.Log("war", 3, new("log.refused", "$" + c.Tag, "$" + p.Tag), principal, -1, war.Id, c.Id); }
    }

    // ---------------------------------------------------------------- administration follows control
    public void RefreshAdministration()
    {
        bool any = false; foreach (var r in S.Regions)
        {
            var def = w.Map.Regions[r.Id]; short centre = S.Control[def.Center]; if (centre == r.Admin) continue; int mine = 0; foreach (int s in def.Sectors) if (S.Control[s] == centre) mine++; if (mine * 3 < def.Sectors.Length && r.Admin >= 0 && S.Countries[r.Admin].Alive && !S.Countries[r.Admin].Exile) continue; ChangeAdmin(r, centre, true); any = true;
        }
        if (any) { w.RefreshRegions(); foreach (var c in S.Countries) if (c.Alive && !c.Exile && w.RegionsOf[c.Id].Count == 0) LostEverything(c); else if (c.Alive && !c.Exile && S.Regions[c.Capital].Admin != c.Id) MoveCapital(c); }
    }
    public void ChangeAdmin(RegionState r, short to, bool byForce)
    {
        short from = r.Admin; if (from == to) return; var a = from >= 0 ? S.Countries[from] : null; var b = S.Countries[to]; int keep = byForce ? w.Val("capture_stock") : 1000; bool friendly = a != null && (w.Allied(from, to) || SameSide(from, to)); if (friendly) keep = 1000;
        for (int g = 0; g < G; g++) { ref long s = ref S.Stock[r.Id * G + g]; long lost = g >= (int)Good.SmallArms ? s - s * keep / 1000 / 1000 * 1000 : s - s * keep / 1000; lost = Math.Min(lost, s); s -= lost; if (a != null) w.Lose(from, (Good)g, lost); b.Captured[g] += s; }
        for (int i = S.Projects.Count - 1; i >= 0; i--) if (S.Projects[i].Region == r.Id) { var p = S.Projects[i]; for (int k = 0; k < 3; k++) w.Lose(p.Country, k == 0 ? Good.Materials : k == 1 ? Good.Steel : Good.Components, p.Paid[k]); S.Projects.RemoveAt(i); }
        foreach (var l in S.Lines) if (l.Region == r.Id) { l.Country = to; l.Experience = friendly ? l.Experience : Math.Max(350, l.Experience * 7 / 10); if (!w.HasTech(b, w.Rules.Products[l.Product].Tech)) { l.Product = w.Economy.DefaultProduct(b, l.Plant); l.Work = 0; l.Started = false; } }
        r.Admin = to; r.AdminSince = w.Hour; if (from >= 0 && byForce && !friendly) w.Log("map", 1, new("log.region", "#r" + r.Id, "$" + S.Countries[from].Tag, "$" + b.Tag), to, r.Id, -1, from); S.Border.Add($"{w.Now:yyyy-MM-dd}|{r.Id}|{(from >= 0 ? S.Countries[from].Tag : "-")}|{b.Tag}"); if (S.Border.Count > 8000) S.Border.RemoveRange(0, 2000);
        w.Air.BaseLost(r.Id, to); w.Navy.PortLost(r.Id, to); if (r.Owner == to) { r.Resistance = 0; r.Loyalty = Math.Max(r.Loyalty, 600); } else if (!friendly) { r.Loyalty = Math.Min(r.Loyalty, 250); r.Resistance = Math.Max(r.Resistance, 60); }
    }
    /// <summary>Every hour: a government never stays in a town that somebody else holds, whether it was lost in a battle, by a treaty or by an event.</summary>
    public void Capitals() { foreach (var c in S.Countries) if (c.Alive && !c.Exile && S.Regions[c.Capital].Admin != c.Id && w.RegionsOf[c.Id].Count > 0) MoveCapital(c); }
    void MoveCapital(Country c)
    {
        int best = -1; long bv = -1; foreach (int r in w.RegionsOf[c.Id]) { var x = S.Regions[r]; long v = (x.Civilians * (200 + x.Development) / 1000 + (x.Owner == c.Id ? 20_000_000 : 0)) * 800 / (300 + w.Map.DistRegions(r, c.HomeCapital)); if (v > bv) { bv = v; best = r; } } if (best < 0) return; if (c.HomeCapital == c.Capital || S.Regions[c.HomeCapital].Admin != c.Id) { } c.Capital = best;
        // a settlement hands over regions one after another; the government moves once and people hear only of the last place
        for (int i = S.Log.Count - 1; i >= 0 && S.Log[i].Hour == w.Hour; i--) if (S.Log[i].Country == c.Id && S.Log[i].Text.Key == "log.capital_moved") { S.Log[i].Text = new("log.capital_moved", "$" + c.Tag, "#r" + best); S.Log[i].Place = best; return; }
        w.Shift(c, Ind.Stability, -100, new("cause.capital_lost")); w.Shift(c, Ind.WarSupport, -60, new("cause.capital_lost")); w.Shift(c, Ind.Weariness, 80, new("cause.capital_lost")); w.Log("war", 3, new("log.capital_moved", "$" + c.Tag, "#r" + best), c.Id, best);
    }
    void LostEverything(Country c) { if (w.AnyWar(c.Id)) Capitulate(c, true); else Annexed(c); }
    public void Annexed(Country c)
    {
        c.Alive = false; c.Exile = false; for (int i = S.Divisions.Count - 1; i >= 0; i--) if (S.Divisions[i].Country == c.Id) Dissolve(S.Divisions[i]); w.Air.Dissolve(c.Id); w.Navy.Dissolve(c.Id); SendHome(c); foreach (var x in S.Wars) if (x.End < 0) { if (x.A.Members.Remove(c.Id)) x.A.Out.Add(c.Id); if (x.D.Members.Remove(c.Id)) x.D.Out.Add(c.Id); } foreach (var a in S.Alliances) if (a.Active && a.Members.Contains(c.Id)) w.Diplomacy.Leave(a, c.Id, false); foreach (var t in S.Treaties) if (t.Active && (t.A == c.Id || t.B == c.Id)) w.Diplomacy.End(t, "gone"); foreach (var x in S.Countries) if (x.Overlord == c.Id) { x.Overlord = -1; x.Status = "independent"; } S.Operations.RemoveAll(o => o.Country == c.Id && o.State < OpState.Done); w.RefreshDiplomacy(); w.Log("war", 3, new("log.gone", "$" + c.Tag), c.Id);
    }
    void Dissolve(Division d) { for (int k = 0; k < 8; k++) w.Lose(d.Country, (Good)((int)Good.SmallArms + k), d.Eq[k] * 1000L); for (int k = 0; k < 4; k++) w.Lose(d.Country, Military.LandSystem.StoreGoods[k], d.Store[k]); var c = S.Countries[d.Country]; long back = Math.Min(c.Active, d.Men); c.Active -= back; c.Recruits += back; w.Land.Remove(d); }
    /// <summary>Returns people from military accounts to the regions of the state (or of its former territory).</summary>
    public void SendHome(Country c, long keep = 0)
    {
        long n = Math.Max(0, c.Recruits - keep) + (keep == 0 ? c.Reserves : 0); if (n <= 0) return; c.Recruits = Math.Min(c.Recruits, keep); if (keep == 0) c.Reserves = 0; var regs = S.Regions.Where(r => r.Owner == c.Id).ToList(); if (regs.Count == 0) regs = [S.Regions[c.HomeCapital]]; long tot = Math.Max(1, regs.Sum(r => r.Workforce)); long rest = n; foreach (var r in regs) { long v = n * (r.Workforce / 100) / Math.Max(1, tot / 100); v = Math.Min(v, rest); r.IdleBasic += v; rest -= v; } regs[0].IdleBasic += rest;
    }

    // ---------------------------------------------------------------- daily
    public void Daily()
    {
        foreach (var r in S.Regions) Occupation(r);
        bool dirty = false; foreach (var x in S.Wars) if (x.End < 0 && x.Ceasefire > 0 && x.Ceasefire <= w.Hour) { x.Ceasefire = -1; dirty = true; w.Log("war", 3, new("log.ceasefire_over", x.Name), x.Defender, -1, x.Id, x.Attacker); } if (dirty) w.RefreshDiplomacy();
        for (int i = 0; i < w.N; i++) { var c = S.Countries[i]; if (!c.Alive) continue; if (c.Exile) { Exiled(c); continue; } bool war = w.AnyWar(i); Will(c, war); if (war) { int home = HomeShare(c); /* a government that has lost its homeland and then its last strong ally does not fight on from a remnant for years */ bool remnant = home < 60 && Forsaken(c); if (home < 300 && (c.WarWill < 250 || home < 60) && !c.Collapsed || remnant) c.CapitulationDays++; else c.CapitulationDays = Math.Max(0, c.CapitulationDays - 1); bool army = w.DivCount[i] > 0; if (c.CapitulationDays >= (remnant || c.WarWill >= 250 ? 60 : 7) || home < 60 && !army && !c.Collapsed) Capitulate(c, home < 60); } else c.CapitulationDays = 0; }
        if (w.Day % 7 == 3) Hopeless();
        for (int i = 0; i < S.Wars.Count; i++) { var x = S.Wars[i]; if (x.End < 0) CheckEnd(x); else if (x.Result == "settle") Settle(x); }
        Withdrawals();
    }
    /// <summary>A government that has faced a many times stronger enemy for most of a year without any relief lays down arms; when the will to fight is broken, a smaller superiority is enough. A player decides alone.</summary>
    void Hopeless()
    {
        for (int i = 0; i < w.N; i++)
        {
            var c = S.Countries[i]; if (!c.Alive || c.Exile || c.HumanControlled) continue; int ratio = w.AnyWar(i) ? w.Ai.Ratio(c) : 1000; if (ratio > w.Val(c.WarWill < 250 && MainWarDays(c) > w.Val("hopeless_after") ? "hopeless_broken" : "hopeless_ratio")) { /* a short relief sets the count back by three weeks, it does not erase it */ if (c.Flags.TryGetValue("hopeless", out long was)) { if (was + 24 * 21 >= w.Hour) c.Flags.Remove("hopeless"); else c.Flags["hopeless"] = was + 24 * 21; } continue; }
            if (!c.Flags.TryGetValue("hopeless", out long since)) { c.Flags["hopeless"] = w.Hour; continue; } if (w.Hour - since < 24L * w.Val("hopeless_days") || Resolved(c, HomeShare(c))) continue;
            c.Flags.Remove("hopeless"); w.Log("war", 3, new("log.hopeless", "$" + c.Tag), c.Id, c.Capital); Capitulate(c, false);
        }
    }
    /// <summary>Age of the war against the strongest enemy side, in days.</summary>
    long MainWarDays(Country c) { long best = -1, days = 0; foreach (var x in S.Wars) if (x.End < 0 && (x.A.Members.Contains(c.Id) || x.D.Members.Contains(c.Id))) { long p = SidePower(x.A.Members.Contains(c.Id) ? x.D : x.A); if (p > best) { best = p; days = (w.Hour - x.Start) / 24; } } return days; }
    public int HomeShare(Country c) { long all = 0, have = 0; foreach (var r in S.Regions) if (r.Owner == c.Id) { long v = r.Civilians / 1000 * (120 + r.Development); if (!w.Map.Areas[w.Map.Regions[r.Id].Area].id.StartsWith(' ') && w.Map.DistRegions(r.Id, c.HomeCapital) > 4500) v /= 6; all += v; if (r.Admin == c.Id || r.Admin >= 0 && !w.AtWar(c.Id, r.Admin)) have += v; } return all == 0 ? 0 : (int)(have * 1000 / all); }
    int Held(Country c) { long all = 0, have = 0; foreach (var r in S.Regions) if (r.Owner == c.Id) { long v = r.Civilians / 1000; all += v; if (r.Admin == c.Id) have += v; } return all == 0 ? 0 : (int)(have * 1000 / all); }
    void Will(Country c, bool war)
    {
        int home = HomeShare(c); int allies = 0; for (int i = 0; i < w.N; i++) if (i != c.Id && SameSideAlive(c.Id, i)) allies++; int food = 0, n = 0; foreach (int r in w.RegionsOf[c.Id]) { food += S.Regions[r].Food; n++; } food = n == 0 ? 0 : food / n; long active = c.Active + 1; int dead = (int)Math.Min(300, c.Dead * 60 / active);
        int v = 120 + c.I(Ind.WarSupport) * 4 / 10 + c.I(Ind.Stability) * 2 / 10 + c.I(Ind.Trust) * 15 / 100 - c.I(Ind.Weariness) * 4 / 10 + (home - 700) * 4 / 10 + (food - 800) / 6 + Math.Min(90, allies * 25) - dead / 2 + (S.Regions[c.HomeCapital].Admin == c.Id ? 60 : -90); /* after three years against a crushing superiority nobody believes in victory any more */ if (war && MainWarDays(c) > w.Val("hopeless_after")) v -= Math.Max(0, w.Val("hopeless_broken") - w.Ai.Ratio(c)); v = Math.Clamp(v, 0, 1000); c.WarWill += Math.Clamp(v - c.WarWill, home < 150 ? -25 : home < 400 ? -10 : -5, 8); if (Resolved(c, home)) c.WarWill = Math.Max(c.WarWill, 280); _ = war;
    }
    /// <summary>A vow to fight to the end holds for five years, but not when most of the country is lost and the enemy is several times stronger.</summary>
    bool Resolved(Country c, int home) => c.Flags.TryGetValue("resolve", out long sworn) && w.Hour - sworn < 24 * 1800 && (home >= 200 || w.Ai.Ratio(c) >= 350);
    /// <summary>A government of the computer that has already capitulated once and beside which nobody who still stands fights any more. A friendly neutral is no help.</summary>
    bool Forsaken(Country c) { if (!c.Collapsed || c.HumanControlled) return false; for (int i = 0; i < w.N; i++) if (i != c.Id && SameSideAlive(c.Id, i) && !S.Countries[i].Collapsed) return false; return true; }
    bool SameSideAlive(int a, int b) { var x = S.Countries[b]; return x.Alive && !x.Exile && w.AnyWar(b) && SameSide(a, b); }
    public short BestHost(Country c) { short best = -1; long bp = -1; foreach (var x in S.Countries) { if (x.Id == c.Id || !x.Alive || x.Exile || x.Collapsed || x.Status is "puppet" or "colony") continue; bool friend = SameSideAlive(c.Id, x.Id) || w.Allied(c.Id, x.Id) && !w.AtWar(c.Id, x.Id); if (!friend || S.Regions[x.HomeCapital].Admin != x.Id || HomeShare(x) < 600) continue; long p = Power(x.Id); if (p > bp) { bp = p; best = x.Id; } } return best; }

    /// <summary>A government leaves without a battle (an ultimatum was accepted): its home troops hand over their arms, the fleet and air force that can reach the host follow it.</summary>
    public void GoIntoExile(Country c, short host)
    {
        w.RefreshRegions(); if (c.Exile || w.RegionsOf[c.Id].Count > 0) return; int taker = S.Regions[c.HomeCapital].Admin; for (int i = S.Divisions.Count - 1; i >= 0; i--) if (S.Divisions[i].Country == c.Id) w.Land.Surrender(S.Divisions[i], taker >= 0 ? S.Countries[taker] : null);
        c.Alive = true; c.Exile = true; c.Collapsed = true; c.Host = host; c.Gov = GovType.Exile; w.Air.Evacuate(c, host); w.Navy.Evacuate(c, host); foreach (var al in S.Alliances) if (al.Active && al.Members.Contains(c.Id)) w.Diplomacy.Leave(al, c.Id, false); SendHome(c, Math.Min(c.Recruits, 8000)); w.Log("war", 4, new("log.exile", "$" + c.Tag, "$" + S.Countries[host].Tag), c.Id, c.HomeCapital); w.RefreshDiplomacy();
    }
    /// <summary>In historical mode the great wars are not settled by a routine offer between tired governments.</summary>
    public bool Total(War x) => S.Settings.AiMode == "historical" && x.Name is "@war.ww2" or "@war.scw" or "@war.sino_war" or "@war.sino" or "@war.pacific_war" or "@war.winter_war" && w.Hour - x.Start < 24 * 2700 && !(x.A.Out.Contains(x.Attacker) && S.Countries[x.Attacker].Collapsed);
    public void Capitulate(Country c, bool total)
    {
        short host = BestHost(c); bool aggressor = !c.HumanControlled && S.Wars.Any(x => x.End < 0 && x.Attacker == c.Id && w.Hour - x.Start > 24 * 120); bool exile = host >= 0 && !aggressor && !Forsaken(c) && (c.HumanControlled || c.I(Ind.Reliability) + c.I(Ind.WarSupport) > 500 || total); w.Log("war", 4, new(exile ? "log.exile" : "log.capitulated", "$" + c.Tag, host >= 0 ? "$" + S.Countries[host].Tag : "–"), c.Id, c.Capital);
        // strongest enemy holding land takes over what is left
        var hold = new SortedDictionary<int, long>(); foreach (var r in S.Regions) if (r.Owner == c.Id && r.Admin >= 0 && w.AtWar(c.Id, r.Admin)) hold[r.Admin] = hold.GetValueOrDefault(r.Admin) + r.Civilians; int winner = hold.Count > 0 ? hold.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First().Key : -1; if (winner < 0) for (int i = 0; i < w.N; i++) if (w.AtWar(c.Id, i)) { winner = i; break; }
        // troops in the lost homeland lay down arms, expeditions follow the exile government
        for (int i = S.Divisions.Count - 1; i >= 0; i--) { var d = S.Divisions[i]; if (d.Country != c.Id) continue; bool home = d.Sector < 0 ? false : S.Owner[d.Sector] == c.Id && w.Map.DistRegions(w.Map.SectorRegion[d.Sector], c.HomeCapital) < 4500; if (!exile || home) w.Land.Surrender(d, winner >= 0 ? S.Countries[winner] : null); }
        var colony = new List<int>(); foreach (var r in S.Regions) { if (r.Admin != c.Id) continue; bool far = w.Map.DistRegions(r.Id, c.HomeCapital) > 3000; if (exile && far && hold.Count > 0) { colony.Add(r.Id); continue; } }
        if (winner >= 0) { for (int s = 0; s < S.Control.Length; s++) if (S.Control[s] == c.Id && !colony.Contains(w.Map.SectorRegion[s])) { int near = winner; foreach (var l in w.Map.Links[s]) { int o = S.Control[l.To]; if (o >= 0 && w.AtWar(c.Id, o)) { near = o; break; } } w.Land.SetControl(s, (short)near); } w.RefreshDiplomacy(); foreach (var r in S.Regions) if (r.Admin == c.Id && !colony.Contains(r.Id)) ChangeAdmin(r, S.Control[w.Map.Regions[r.Id].Center], true); }
        w.RefreshRegions(); c.CapitulationDays = 0; w.Shift(c, Ind.Trust, -200, new("cause.capitulation"));
        if (exile) { c.Exile = colony.Count == 0; c.Host = host; c.Collapsed = true; if (c.Exile) { c.Gov = GovType.Exile; w.Air.Evacuate(c, host); w.Navy.Evacuate(c, host); } else { c.Capital = colony.OrderByDescending(r => S.Regions[r].Civilians).First(); } SendHome(c, Math.Max(20000, c.Recruits / 10)); }
        else
        {
            c.Collapsed = true; foreach (var x in S.Wars) if (x.End < 0) { if (x.A.Members.Remove(c.Id)) { x.A.Out.Add(c.Id); } if (x.D.Members.Remove(c.Id)) { x.D.Out.Add(c.Id); } } foreach (var a in S.Alliances) if (a.Active && a.Members.Contains(c.Id)) w.Diplomacy.Leave(a, c.Id, false); w.Air.Dissolve(c.Id); w.Navy.Surrendered(c.Id, winner); SendHome(c); if (w.RegionsOf[c.Id].Count == 0) { c.Alive = true; c.Exile = true; c.Host = -1; c.Gov = GovType.Exile; }
        }
        foreach (var x in S.Countries) if (x.Alive && x.Overlord == c.Id && x.Status is "puppet") { x.Overlord = -1; x.Status = "independent"; }
        w.RefreshDiplomacy();
    }
    void Exiled(Country c)
    {
        // a government comes back with its capital or with a solid part of the country, not with every village that changes hands
        if (w.RegionsOf[c.Id].Count > 0 && (S.Regions[c.HomeCapital].Admin == c.Id || Held(c) >= 250)) { c.Exile = false; bool home = S.Regions[c.HomeCapital].Admin == c.Id; c.Capital = home ? c.HomeCapital : w.RegionsOf[c.Id].OrderByDescending(r => S.Regions[r].Civilians).First(); if (home) { c.Collapsed = false; c.Host = -1; } c.Gov = GovType.Transitional; c.WarWill = 700; if (w.Rel(c.Id, c.Id) != null) { } w.Shift(c, Ind.Trust, 250, new("cause.return")); w.Shift(c, Ind.Stability, 200, new("cause.return")); w.Log("war", 4, new("log.returned", "$" + c.Tag, "#r" + c.Capital), c.Id, c.Capital); c.NextElection = w.Hour + 24 * 270; w.RefreshDiplomacy(); return; }
        if (c.Host >= 0 && (!S.Countries[c.Host].Alive || S.Countries[c.Host].Exile)) { c.Host = BestHost(c); if (c.Host >= 0) w.Log("war", 2, new("log.new_host", "$" + c.Tag, "$" + S.Countries[c.Host].Tag), c.Id); w.RefreshDiplomacy(); }
    }

    // ---------------------------------------------------------------- occupation
    void Occupation(RegionState r)
    {
        if (r.Admin < 0) return; int admin = r.Admin; var a = S.Countries[admin]; bool own = r.Owner == admin;
        if (own) { r.Resistance = Math.Max(0, r.Resistance - 8); int goal = Math.Clamp(500 + a.I(Ind.Trust) / 3 - r.Unrest / 3 + (r.Food - 900) / 4, 0, 1000); r.Loyalty += Math.Sign(goal - r.Loyalty) * 2; }
        else
        {
            var o = S.Countries[r.Owner]; bool friend = w.Allied(admin, r.Owner) || SameSide(admin, r.Owner); if (friend) { r.Resistance = Math.Max(0, r.Resistance - 10); r.Loyalty = Math.Min(700, r.Loyalty + 3); return; }
            int law = w.M(admin, Mod.Resistance); int men = 0; foreach (int s in w.Map.Regions[r.Id].Sectors) foreach (var d in w.DivsAt[s]) if (d.Country == admin || w.Allied(d.Country, admin)) men += (int)d.Men; int need = (int)Math.Max(400, r.Civilians * w.Val("resistance_garrison") / 1000 * r.Resistance / 1000 + 200); r.Garrison = Math.Min(1000, men * 1000 / need);
            int target = Math.Clamp(260 + law + (o.Alive ? 120 : 0) + (o.Exile && o.Host >= 0 ? 80 : 0) + (1000 - r.Food) / 3 + (1000 - r.Goods) / 6 - r.Garrison * 4 / 10 - r.Loyalty / 3 + a.I(Ind.Corruption) / 8, 0, 900); r.Resistance += Math.Clamp(target - r.Resistance, -6, 5); int loyal = Math.Clamp(180 + r.Food / 5 + r.Goods / 6 - law / 3 - r.Resistance / 4 + r.Health / 10, 0, 700); r.Loyalty += Math.Sign(loyal - r.Loyalty);
            if (r.Resistance > 400 && S.Rng.Politics.Next(1000) < r.Resistance / 40) { int b = S.Rng.Politics.Next(3) switch { 0 => (int)Bld.Railway, 1 => (int)Bld.PowerPlant, _ => (int)Bld.ArmsFactory }; if (r.B[b] > 0) { r.Dmg[b] = Math.Min(800, r.Dmg[b] + 120); w.Log("occupation", 2, new("log.sabotage", "#r" + r.Id, "@bld." + (Bld)b), admin, r.Id); } }
        }
        int calm = Math.Clamp((900 - r.Food) / 2 + (700 - r.Goods) / 5 + (own ? (450 - a.I(Ind.Trust)) / 3 : (300 - r.Loyalty) / 3) + (900 - r.Energy) / 8, 0, 1000); r.Unrest += Math.Clamp(calm - r.Unrest, -6, 6); if (r.Unrest > 500 && w.Day % 10 == r.Id % 10) { w.Shift(a, Ind.Stability, -4, new("cause.unrest", "#r" + r.Id)); if (r.Unrest > 700) w.Log("politics", 2, new("log.unrest", "#r" + r.Id), admin, r.Id); }
    }

    // ---------------------------------------------------------------- end of wars and settlements
    void CheckEnd(War x)
    {
        bool Active(short m) => S.Countries[m].Alive && !S.Countries[m].Exile; bool a = x.A.Members.Any(Active), d = x.D.Members.Any(Active); if (a && d) { WhitePeace(x); return; } x.End = w.Hour; x.Result = "settle"; string res = a ? "attackers" : d ? "defenders" : "none"; x.Log.Add(new LogEntry { Hour = w.Hour, Kind = "end", Text = new("war.end_" + res) }); var win = a ? x.A : x.D; w.RefreshDiplomacy(); foreach (var m in win.Members) { var c = S.Countries[m]; w.Shift(c, Ind.Trust, 80, new("cause.victory")); w.Shift(c, Ind.Influence, 150, new("cause.victory")); } w.Log("war", 4, new("log.war_over", x.Name, "@war.end_" + res), win.Members.Count > 0 ? win.Members[0] : -1, -1, x.Id);
        x.Attacker = x.Attacker; if (a) x.Called.Add("won:A"); else x.Called.Add("won:D");
    }
    /// <summary>Exhausted opponents without contact look for a ceasefire and then a peace on the existing lines.</summary>
    void WhitePeace(War x)
    {
        if ((w.Day + x.Id) % 14 != 0 || w.Hour - x.Start < 24 * 200 || Total(x)) return;
        // nine years without a decision: governments that still stand on both sides settle
        if (w.Hour - x.Start > 24L * w.Val("war_deadlock") && !S.Countries[x.Attacker].Collapsed) { var p = Speaker(x.A, x.Attacker); var q = Speaker(x.D, x.Defender); if (!p.HumanControlled && !q.HumanControlled) { Compromise(x); return; } }
        // governments that already stopped the fighting twice sign: allies of a fallen aggressor leave one by one, standing sides reach a compromise
        if (x.Ceasefire > w.Hour && x.Log.Count(l => l.Kind == "ceasefire") >= 2)
        {
            var p = Speaker(x.A, x.Attacker); var q = Speaker(x.D, x.Defender); if (p.HumanControlled || q.HumanControlled) return;
            if (!(x.A.Out.Contains(x.Attacker) && S.Countries[x.Attacker].Collapsed)) { Compromise(x); return; }
            var end = w.Diplomacy.Make("peace", p.Id, q.Id); end.Terms = [new PeaceTerm { Kind = "white" }]; end.War = x.Id; SignOffer(end); return;
        }
        var a = S.Countries[x.A.Members[0]]; var d = S.Countries[x.D.Members.First(m => S.Countries[m].Alive)]; if (a.HumanControlled || d.HumanControlled || a.WarWill > 380 || d.WarWill > 420 || Helped(a.Id, d.Id) || Helped(d.Id, a.Id)) return; var o = w.Diplomacy.Make("peace", a.Id, d.Id); o.Terms = [new PeaceTerm { Kind = "white" }]; o.War = x.Id; if (EvaluatePeace(o, d.Id) > 0) SignOffer(o);
    }
    /// <summary>Does a strong third state fight the same enemy in a war of its own? Then there is no reason to settle for a draw.</summary>
    public bool Helped(int me, int foe) { long p = Power(foe); for (int i = 0; i < w.N; i++) if (i != me && w.AtWar(i, foe) && !SameSide(me, i) && !S.Countries[i].Exile && Power(i) * 2 > p) return true; return false; }
    /// <summary>Who speaks for a side: its principal while it still fights, otherwise its strongest member.</summary>
    Country Speaker(WarSide side, short principal) => side.Members.Contains(principal) && !S.Countries[principal].Exile ? S.Countries[principal] : S.Countries[side.Members.Where(m => S.Countries[m].Alive && !S.Countries[m].Exile).OrderByDescending(m => Power(m)).ThenBy(m => m).DefaultIfEmpty(principal).First()];
    /// <summary>Per mille of a state's people who do not live under the given enemy side (a ceasefire hides the enemy from HomeShare).</summary>
    int Kept(short c, WarSide foe) { long all = 1, lost = 0; foreach (var r in S.Regions) if (r.Owner == c) { long v = r.Civilians / 1000; all += v; if (foe.Members.Contains(r.Admin)) lost += v; } return (int)(1000 - lost * 1000 / all); }
    /// <summary>Peace of two exhausted sides that still stand: a side keeps the land it went to war for and holds when it is clearly stronger, or when the old owner is mostly overrun and the side is not three times weaker. Everything else goes home.</summary>
    void Compromise(War x)
    {
        long a = SidePower(x.A), d = SidePower(x.D); x.End = w.Hour; x.Result = "peace"; w.RefreshDiplomacy();
        var parts = x.A.Members.Concat(x.D.Members).Concat(x.A.Out).Concat(x.D.Out).ToHashSet(); var used = new HashSet<int>(); var deal = new PeaceDeal { Id = w.Id(), War = x.Id, Hour = w.Hour };
        foreach (var g in x.Goals.Where(g => g.Kind == "regions").OrderBy(g => g.By))
        {
            var own = x.A.Members.Contains(g.By) ? x.A : x.D; var foe = own == x.A ? x.D : x.A; if (!own.Members.Contains(g.By) || !foe.Members.Contains(g.Against) && !foe.Out.Contains(g.Against)) continue; long mine = own == x.A ? a : d, his = own == x.A ? d : a; if (!(mine * 2 > his * 3 || mine * 3 > his && Kept(g.Against, own) < 400)) continue;
            int heart = S.Countries[g.Against].HomeCapital is var hc && hc >= 0 ? w.Map.Regions[hc].Area : -1; /* no state disappears in a compromise */ var rs = g.Regions.Where(r => S.Regions[r].Owner == g.Against && w.Map.Regions[r].Area != heart && own.Members.Contains(S.Regions[r].Admin) && !used.Contains(r)).Distinct().ToArray(); if (rs.Length == 0 || !S.Countries[g.By].Alive || S.Countries[g.By].Exile) continue;
            deal.Terms.Add(new PeaceTerm { Kind = "cede", From = g.Against, To = g.By, Regions = rs }); used.UnionWith(rs);
        }
        foreach (var o in parts.OrderBy(v => v)) { var back = S.Regions.Where(r => r.Owner == o && r.Admin >= 0 && r.Admin != o && parts.Contains(r.Admin) && !w.AtWar(o, r.Admin) && !used.Contains(r.Id)).Select(r => r.Id).ToArray(); if (back.Length > 0) deal.Terms.Add(new PeaceTerm { Kind = "return", To = o, Regions = back }); }
        deal.Terms.Add(new PeaceTerm { Kind = "prisoners" }); Execute(deal, x);
    }
    /// <summary>The state that negotiates for the side of the given member.</summary>
    public int Speaker(War x, int member) => x.A.Members.Contains((short)member) ? Speaker(x.A, x.Attacker).Id : Speaker(x.D, x.Defender).Id;
    long SidePower(WarSide side) { long p = 0; foreach (var m in side.Members) p += Power(m); return p; }
    public void Ceasefire(War? x, int days) { if (x == null) return; x.Ceasefire = w.Hour + days * 24; x.Log.Add(new LogEntry { Hour = w.Hour, Kind = "ceasefire", Text = new("war.ceasefire") }); foreach (var b in S.Battles) b.Att.Clear(); foreach (var d in S.Divisions) if (d.Mode is DivMode.Attack) w.Land.Stop(d); w.RefreshDiplomacy(); w.Log("war", 3, new("log.ceasefire", x.Name), x.Attacker, -1, x.Id, x.Defender); }

    /// <summary>Terms of the winners after a complete victory: owners get their land back, war goals are met, the rest is restored under supervision.</summary>
    public List<PeaceTerm> Draft(War x)
    {
        bool a = x.Called.Contains("won:A"); var win = a ? x.A : x.D; var lose = a ? x.D : x.A; var terms = new List<PeaceTerm>(); var W = win.Members.Concat(win.Out).ToHashSet(); var L = lose.Members.Concat(lose.Out).ToHashSet(); var used = new HashSet<int>(); var heir = Heirs(W, L); Reclaim(W, L, used, terms);
        foreach (var o in S.Countries) { if (heir[o.Id] >= 0) continue; var back = S.Regions.Where(r => r.Owner == o.Id && r.Admin >= 0 && r.Admin != o.Id && (W.Contains(o.Id) || !L.Contains(o.Id)) && (L.Contains(r.Admin) || W.Contains(r.Admin)) && !StillFighting(r, o.Id, W) && !used.Contains(r.Id)).Select(r => r.Id).ToArray(); if (back.Length > 0 && (W.Contains(o.Id) || o.Alive)) { terms.Add(new PeaceTerm { Kind = "return", To = o.Id, Regions = back }); foreach (int r in back) used.Add(r); } }
        foreach (var g in x.Goals.Where(g => W.Contains(g.By) && L.Contains(g.Against)).OrderBy(g => g.By)) { var by = S.Countries[g.By]; if (!by.Alive || by.Exile) continue; if (g.Kind == "puppet") { terms.Add(new PeaceTerm { Kind = "puppet", From = g.Against, To = g.By }); continue; } var rs = (g.Kind == "annex" ? S.Regions.Where(r => r.Owner == g.Against).Select(r => r.Id) : g.Regions).Where(r => S.Regions[r].Owner == g.Against && !used.Contains(r) && S.Regions[r].Admin >= 0 && W.Contains(S.Regions[r].Admin)).ToArray(); if (rs.Length > 0) { terms.Add(new PeaceTerm { Kind = "cede", From = g.Against, To = g.By, Regions = rs }); foreach (int r in rs) used.Add(r); } }
        foreach (var d in S.Peace) if (d.War == x.Id) foreach (var t in d.Terms) if (t.Kind is "cede" or "return") foreach (int r in t.Regions) if (S.Regions[r].Owner == t.To) used.Add(r); // an earlier separate peace holds
        Reorder(W, L, heir, used, terms);
        foreach (var l in L.OrderBy(v => v)) { var c = S.Countries[l]; if (W.Any(m => w.AtWar(m, l)) || c.Alive && !c.Exile && !c.Collapsed) continue; var rest = S.Regions.Where(r => r.Owner == l && !used.Contains(r.Id)).Select(r => r.Id).ToArray(); if (rest.Length == 0) continue; long pay = Math.Max(20, c.Stats.Count > 0 ? c.Stats[^1].Industry * 4 : 40);
            if (w.Content.Economy.Splits.TryGetValue(c.Tag, out var second) && w.TagId.TryGetValue(second, out var two) && Unborn((short)two) && Zone(rest, W) is { } east)
            {
                long part = pay * People(east) / Math.Max(1, People(rest)); rest = [.. rest.Except(east)]; pay = Math.Max(20, pay - part);
                terms.Add(new PeaceTerm { Kind = "restore", To = (short)two, From = LeadIn(east, W), Regions = east, Days = 730 }); terms.Add(new PeaceTerm { Kind = "reparations", From = (short)two, To = LeadIn(east, W), Amount = Math.Max(20, part), Days = 730 });
            }
            terms.Add(new PeaceTerm { Kind = "restore", To = l, From = LeadIn(rest, W), Regions = rest, Days = 730 }); if (c.LastMonth.Taxes > 0 || c.Stats.Count > 0) terms.Add(new PeaceTerm { Kind = "reparations", From = l, To = LeadIn(rest, W), Amount = pay, Days = 730 }); }
        terms.Add(new PeaceTerm { Kind = "prisoners" }); return terms;
    }
    long People(IEnumerable<int> regs) => regs.Sum(r => S.Regions[r].Civilians);
    /// <summary>The part of a defeated state that communist winners hold, or null when either they or the other winners hold too little of it for a state of its own.</summary>
    int[]? Zone(int[] regs, HashSet<short> W)
    {
        var side = new SortedDictionary<int, int>(); foreach (int r in regs) { short a = S.Regions[r].Admin; side[r] = a < 0 || !W.Contains(a) ? 0 : S.Countries[a].Gov == GovType.Communist ? 1 : -1; }
        // a region held by nobody or cut off from its side joins its neighbours
        for (int pass = 0; pass < 3; pass++) foreach (int r in regs) { int same = 0, sum = 0; foreach (int q in w.Map.Regions[r].Neighbours) if (side.TryGetValue(q, out int v) && v != 0) { sum += v; if (v == side[r]) same++; } if (same == 0 && sum != 0) side[r] = Math.Sign(sum); }
        var east = regs.Where(r => side[r] > 0).ToArray(); var west = regs.Where(r => side[r] < 0).ToArray(); long all = Math.Max(1, People(regs));
        return east.Length >= 3 && west.Length >= 3 && People(east) * 100 / all >= 15 && People(west) * 100 / all >= 15 ? [.. regs.Where(r => side[r] > 0)] : null;
    }
    /// <summary>Land a winner took after 1937 returns to the owner of 1937 when other winners hold most of the area: whoever liberates a country decides whose it is.</summary>
    void Reclaim(HashSet<short> W, HashSet<short> L, HashSet<int> used, List<PeaceTerm> terms)
    {
        var plan = new SortedDictionary<(short from, short to), List<int>>();
        foreach (var id in w.Content.Economy.Reclaim)
        {
            var l = Enumerable.Range(0, w.R).Where(r => w.Map.Areas[w.Map.Regions[r].Area].id == id).ToArray(); if (l.Length == 0) continue; short own = S.Regions[l[0]].Owner; if (!w.TagId.TryGetValue(w.Map.Areas[w.Map.Regions[l[0]].Area].own37, out var first)) continue; short to = (short)first;
            if (own < 0 || own == to || !W.Contains(own) || L.Contains(to) || l.Any(r => S.Regions[r].Owner != own || used.Contains(r))) continue;
            if (l.Count(r => S.Regions[r].Admin is var a && a >= 0 && a != own && W.Contains(a)) * 2 <= l.Length || l.Any(r => S.Regions[r].Admin >= 0 && W.Any(m => w.AtWar(m, S.Regions[r].Admin)))) continue;
            if (!plan.TryGetValue((own, to), out var p)) plan[(own, to)] = p = []; p.AddRange(l);
        }
        foreach (var ((from, to), l) in plan)
        {
            var c = S.Countries[to]; if (!c.Alive && !l.Contains(c.HomeCapital)) continue; // a vanished state needs its capital
            terms.Add(new PeaceTerm { Kind = "cede", From = from, To = to, Regions = [.. l] }); foreach (int r in l) used.Add(r);
        }
    }
    /// <summary>Who gets an award. A rule "STATE AREAS [OTHER]" gives it to the named winner only when STATE owns more than half of AREAS after the terms agreed so far.</summary>
    string Winner(string award, string? rule, List<PeaceTerm> terms)
    {
        if (rule == null) return award; var q = rule.Split(' '); var areas = q[1].Split(','); int all = 0, has = 0;
        for (int r = 0; r < w.R; r++) if (areas.Contains(w.Map.Areas[w.Map.Regions[r].Area].id)) { all++; int own = S.Regions[r].Owner; foreach (var t in terms) if (t.Kind is "cede" or "return" && t.Regions.Contains(r)) own = t.To; if (own >= 0 && S.Countries[own].Tag == q[0]) has++; }
        return has * 2 > all ? award : q.Length > 2 ? q[2] : "";
    }
    /// <summary>
    /// Conquests of the defeated do not outlive them: their land returns to the owners of 1937, client states fall to their heirs and a few areas pass to the winners.
    /// The table is data (economy.json). A state that no longer exists is restored only when it also gets its capital back.
    /// </summary>
    void Reorder(HashSet<short> W, HashSet<short> L, short[] heir, HashSet<int> used, List<PeaceTerm> terms)
    {
        var e = w.Content.Economy; short Id(string tag) => w.TagId.TryGetValue(tag, out var id) ? (short)id : (short)-1; var plan = new SortedDictionary<(short from, short to), List<int>>();
        for (int r = 0; r < w.R; r++)
        {
            var x = S.Regions[r]; if (x.Owner < 0 || used.Contains(r)) continue; var area = w.Map.Areas[w.Map.Regions[r].Area]; short own = x.Owner, to = -1; if (e.Kept.Contains(area.id)) continue; bool client = heir[own] >= 0, lost = L.Contains(own) || client; if (!lost || x.Admin >= 0 && W.Any(m => w.AtWar(m, x.Admin))) continue;
            bool heldHome = Id(area.own37) is var first && first >= 0 && first != own && W.Contains(first) && S.Countries[first].Alive; if (!heldHome && L.Contains(own) && S.Countries[own] is var beaten && (beaten.Collapsed || beaten.Exile || !beaten.Alive) && (e.Awards.GetValueOrDefault(area.id) ?? e.Awards.GetValueOrDefault(w.Map.Regions[r].Cs)) is { } award && Id(Winner(award, e.AwardIf.GetValueOrDefault(area.id) ?? e.AwardIf.GetValueOrDefault(w.Map.Regions[r].Cs), terms)) is var a && a >= 0 && (W.Contains(a) || Unborn(a))) to = a;
            if (to < 0) { to = Id(area.own37); if (to >= 0 && heir[to] >= 0) to = heir[to]; /* the old owner may be missing in this campaign */ if (to < 0 && e.Heirs.TryGetValue(area.own37, out var line) && line.Split(' ') is var q && L.Contains(Id(q[1])) && Id(q[0]) is var h && h >= 0 && !L.Contains(h)) to = h; if (to == own && client) to = heir[own]; }
            if (to < 0 || to == own) continue; if (!plan.TryGetValue((own, to), out var l)) plan[(own, to)] = l = []; l.Add(r);
        }
        foreach (var ((from, to), l) in plan)
        {
            var c = S.Countries[to]; if (!c.Alive || c.Exile || c.Collapsed) { int cap = c.HomeCapital; if (cap < 0) continue; if (S.Regions[cap].Owner != to && !plan.Any(p => p.Key.to == to && p.Value.Contains(cap)) && !terms.Any(t => t.To == to && t.Regions.Contains(cap))) continue; }
            terms.Add(new PeaceTerm { Kind = "cede", From = from, To = to, Regions = [.. l] }); foreach (int r in l) used.Add(r);
        }
    }
    /// <summary>For every client state whose patron has just lost: the state that takes its land over, otherwise -1.</summary>
    short[] Heirs(HashSet<short> W, HashSet<short> L)
    {
        var heir = new short[w.N]; Array.Fill(heir, (short)-1); short Id(string tag) => w.TagId.TryGetValue(tag, out var id) ? (short)id : (short)-1;
        foreach (var (tag, v) in w.Content.Economy.Heirs) { var q = v.Split(' '); short c = Id(tag), h = Id(q[0]), patron = Id(q[1]); if (c >= 0 && h >= 0 && patron >= 0 && L.Contains(patron) && !W.Contains(c) && !L.Contains(h)) heir[c] = h; } return heir;
    }
    /// <summary>A state prepared by the scenario that has not been founded yet.</summary>
    public bool Unborn(short c) => !S.Countries[c].Alive && S.Countries[c].Stats.Count == 0 && w.Content.Scenarios.TryGetValue(S.Settings.Scenario, out var d) && d.Countries.Any(q => q.Tag == S.Countries[c].Tag && q.Dormant);
    /// <summary>Land that another running war is still being fought over is not dealt with in this peace.</summary>
    bool StillFighting(RegionState r, int owner, HashSet<short> W) => w.AtWar(owner, r.Admin) || !W.Contains(r.Admin) && W.Any(m => w.AtWar(m, r.Admin));
    short LeadIn(int[] regs, HashSet<short> W) { var h = new SortedDictionary<short, long>(); foreach (int r in regs) { short a = S.Regions[r].Admin; if (W.Contains(a) && S.Countries[a].Alive && !S.Countries[a].Exile) h[a] = h.GetValueOrDefault(a) + S.Regions[r].Civilians; } if (h.Count > 0) return h.OrderByDescending(v => v.Value).ThenBy(v => v.Key).First().Key; short best = -1; long bp = -1; foreach (var m in W.OrderBy(v => v)) if (S.Countries[m].Alive && !S.Countries[m].Exile && Power(m) > bp) { bp = Power(m); best = m; } return best; }
    void Settle(War x)
    {
        bool a = x.Called.Contains("won:A"); var win = a ? x.A : x.D; var human = win.Members.Select(m => S.Countries[m]).FirstOrDefault(c => c.HumanControlled && c.Alive && !c.Exile); var deal = new PeaceDeal { Id = w.Id(), War = x.Id, Hour = w.Hour, Terms = Draft(x) }; if (win.Members.Count == 0) { x.Result = "none"; return; }
        if (human != null && Power(human.Id) * 3 >= win.Members.Max(m => Power(m)) && !x.Called.Contains("conference")) { x.Called.Add("conference"); S.Events.Add(new ActiveEvent { Id = w.Id(), Event = "sys_conference", Country = human.Id, Hour = w.Hour, Expires = w.Hour + 24 * 21, Region = x.Id }); x.Result = "conference"; return; }
        Execute(deal, x);
    }
    public void ConferenceOver(War x) { if (x.Result == "conference") { x.Result = "settle"; Settle(x); } }

    /// <summary>Rejects impossible packages before anybody signs: double claims, foreign land, missing states.</summary>
    public string Check(IEnumerable<PeaceTerm> terms)
    {
        var seen = new HashSet<int>(); int n = 0; foreach (var t in terms) { n++; if (t.Kind is "cede" or "return" or "release" or "restore" or "joint") { if (t.Kind != "joint" && t.Regions.Length == 0) return "peace.empty"; foreach (int r in t.Regions) { if ((uint)r >= S.Regions.Length) return "peace.region"; if (!seen.Add(r)) return "peace.double"; if (t.Kind == "cede" && S.Regions[r].Owner != t.From) return "peace.not_owner"; } if (t.To < 0) return "peace.no_state"; } if (t.Kind == "cede") { var c = S.Countries[t.From]; if (S.Regions.Count(r => r.Owner == t.From) <= t.Regions.Length && terms.Any(q => q.Kind == "puppet" && q.From == t.From)) return "peace.contradiction"; if (c.HomeCapital >= 0 && t.Regions.Contains(c.HomeCapital) && terms.Any(q => q.Kind == "reparations" && q.From == t.From)) return "peace.contradiction"; } if (t.Kind == "puppet" && (t.From == t.To || S.Countries[t.To].Overlord == t.From)) return "peace.contradiction"; }
        return n == 0 ? "peace.empty" : "";
    }
    /// <summary>Every participant values the package by its own interests against the prospects of further fighting.</summary>
    public int EvaluatePeace(Offer o, int me)
    {
        o.Reasons.Clear(); var c = S.Countries[me]; int s = 0; void R(string k, int v) { if (v == 0) return; s += v; o.Reasons.Add(new("why." + k, (v > 0 ? "+" : "") + v)); } long all = 1; foreach (var r in S.Regions) if (r.Owner == me) all += w.Diplomacy.RegionValue(me, r.Id);
        foreach (var t in o.Terms) { long v = 0; foreach (int r in t.Regions) v += w.Diplomacy.RegionValue(me, r); int share = (int)Math.Min(400, v * 400 / all); switch (t.Kind) { case "cede": if (t.From == me) R("land", -30 - share); else if (t.To == me) R("gain", 20 + share); break; case "return": if (t.To == me) R("gain", 20 + share); else if (t.Regions.Any(r => S.Regions[r].Admin == me)) R("land", -share / 3 - 5); break; case "puppet": if (t.From == me) R("independence", -260); else if (t.To == me) R("gain", 120); break; case "reparations": if (t.From == me) R("money", -(int)Math.Min(90, t.Amount * t.Days / Math.Max(1, c.LastMonth.Taxes / 1 + 1) * 4 / 10)); else if (t.To == me) R("gain", 15); break; case "demilitarise": if (t.Regions.Any(r => S.Regions[r].Owner == me)) R("sovereignty", -25); else R("security", 20); break; case "guarantee": if (t.To == me) R("security", 30); break; case "reconstruction": if (t.To == me) R("gain", 25); else if (t.From == me) R("money", -10); break; case "transit": case "port": if (t.From == me) R("sovereignty", -12); else if (t.To == me) R("gain", 15); break; case "autonomy": if (t.From == me) R("sovereignty", -20); else R("gain", 5); break; case "joint": R("security", 8); break; case "release": if (t.From == me) R("land", -20 - share); break; case "white": case "prisoners": R("security", 4); break; } }
        R("will", (420 - c.WarWill) / 4); long mine = 0, his = 1; var war = S.Wars.Find(x => x.Id == o.War) ?? w.Diplomacy.CommonWar(o.From, o.To); if (war != null) { bool amA = war.A.Members.Contains((short)me); foreach (var m in amA ? war.A.Members : war.D.Members) mine += Power(m); foreach (var m in amA ? war.D.Members : war.A.Members) his += Power(m); } int ratio = (int)Math.Min(5000, mine * 1000 / his); R("prospects", Math.Clamp((900 - ratio) / 12, -90, 70)); int lost = 1000 - HomeShare(c); R("occupied", Math.Min(120, lost / 6)); R("reliability", (S.Countries[o.From].I(Ind.Reliability) - 500) / 25); R("weariness", c.I(Ind.Weariness) / 14); o.Score = s; return s;
    }
    public void SignOffer(Offer o)
    {
        var x = S.Wars.Find(z => z.Id == o.War && z.End < 0) ?? w.Diplomacy.CommonWar(o.From, o.To); if (x == null) return; var deal = new PeaceDeal { Id = w.Id(), War = x.Id, Hour = w.Hour, Terms = [.. o.Terms] }; if (Check(deal.Terms) != "") return; o.State = OfferState.Accepted;
        // leaders of both sides end the war for everyone, others can only leave it
        bool lead = (x.Attacker == o.From || x.Defender == o.From || x.A.Members.Count == 1 || x.D.Members.Count == 1) && (x.Attacker == o.To || x.Defender == o.To || x.A.Members.Count == 1 || x.D.Members.Count == 1); bool pf = x.Attacker == o.From || x.Defender == o.From, pt = x.Attacker == o.To || x.Defender == o.To;
        var from = x.A.Members.Contains(o.From) ? x.A : x.D; var to = from == x.A ? x.D : x.A; short who = pf != pt ? pf ? o.To : o.From : SidePower(from) < SidePower(to) ? o.From : o.To; var side = who == o.From ? from : to;
        // the last ally of a state that has already capitulated signs for itself only; the defeated await the final settlement
        if (lead && !(who == x.Attacker || who == x.Defender) && side.Members.Count == 1 && side.Out.Any(m => S.Countries[m].Collapsed)) lead = false;
        deal.Partial = !lead; if (lead) { x.End = w.Hour; x.Result = "peace"; } else { side.Members.Remove(who); side.Out.Add(who); w.RefreshDiplomacy(); } Execute(deal, x, lead ? (short)-1 : who);
    }
    /// <param name="only">State that leaves the war alone; -1 when the peace binds everybody.</param>
    public void Execute(PeaceDeal deal, War x, short only = -1)
    {
        S.Peace.Add(deal); if (x.End >= 0) x.Result = x.Result is "settle" or "conference" ? "settled" : x.Result; var parts = x.A.Members.Concat(x.D.Members).Concat(x.A.Out).Concat(x.D.Out).Distinct().OrderBy(v => v).ToList(); deal.Signed = parts; if (x.End >= 0) { w.RefreshDiplomacy(); }
        foreach (var t in deal.Terms)
        {
            switch (t.Kind)
            {
                case "cede": foreach (int r in t.Regions) { Transfer(r, t.To, true); if (w.Map.Areas[w.Map.Regions[r].Area].own37 == S.Countries[t.To].Tag) { S.Regions[r].Loyalty = 600; S.Regions[r].Resistance = 0; } } if (S.Countries[t.To] is var gain && (!gain.Alive || gain.Exile || gain.Collapsed) && !deal.Terms.Any(q => q.Kind == "restore" && q.To == t.To)) Revive(gain, false, -1); if (t.From >= 0 && S.Countries[t.From] is { Alive: true } none && !S.Regions.Any(r => r.Owner == t.From)) Annexed(none); break;
                case "return": foreach (int r in t.Regions) GiveBack(r, t.To); if (!S.Countries[t.To].Alive || S.Countries[t.To].Exile || S.Countries[t.To].Collapsed) Revive(S.Countries[t.To], false, -1); break;
                case "restore":
                    {
                        var c = S.Countries[t.To]; short from = t.Regions.Length > 0 && Unborn((short)t.To) ? S.Regions[t.Regions[0]].Owner : (short)-1; foreach (int r in t.Regions) GiveBack(r, t.To); Revive(c, true, t.From);
                        if (c.Alive && S.Regions[c.HomeCapital].Owner != c.Id) c.HomeCapital = c.Capital; // the seat of 1937 belongs to somebody else now
                        if (from >= 0 && c.Alive && w.Content.Economy.Splits.GetValueOrDefault(S.Countries[from].Tag) == c.Tag) w.Log("war", 4, new("log.divided", "$" + S.Countries[from].Tag, "$" + c.Tag), from, c.Capital, -1, c.Id);
                        break;
                    }
                case "release": foreach (int r in t.Regions) Transfer(r, t.To, true); Revive(S.Countries[t.To], false, -1); break;
                case "puppet": { var c = S.Countries[t.From]; foreach (var r in S.Regions) if (r.Owner == t.From && r.Admin != t.From) GiveBack(r.Id, t.From); Revive(c, true, t.To); c.Overlord = t.To; c.Status = "puppet"; break; }
                case "reparations": if (t.From >= 0 && t.To >= 0 && t.From != t.To) { var q = w.Diplomacy.Sign(TreatyKind.EconomicAid, t.From, t.To, Math.Max(30, t.Days)); q.Price = Math.Max(1, t.Amount); } break;
                case "demilitarise": { var q = w.Diplomacy.Sign(TreatyKind.Demilitarised, x.Attacker, x.Defender, Math.Max(180, t.Days)); q.Regions = t.Regions; break; }
                case "guarantee": if (t.From >= 0) w.Diplomacy.Sign(TreatyKind.Guarantee, t.From, t.To, Math.Max(365, t.Days)); break;
                case "transit": if (t.From >= 0) w.Diplomacy.Sign(TreatyKind.Transit, t.To, t.From, Math.Max(365, t.Days)); break;
                case "port": if (t.From >= 0) w.Diplomacy.Sign(TreatyKind.PortAccess, t.To, t.From, Math.Max(365, t.Days)); break;
                case "reconstruction": if (t.From >= 0) { var q = w.Diplomacy.Sign(TreatyKind.Reconstruction, t.From, t.To, Math.Max(180, t.Days)); q.Price = Math.Max(1, t.Amount); } break;
                case "autonomy": foreach (int r in t.Regions) { S.Regions[r].Loyalty = Math.Min(1000, S.Regions[r].Loyalty + 250); S.Regions[r].Unrest = 0; } break;
                case "white": foreach (var r in S.Regions) if (r.Admin >= 0 && r.Owner != r.Admin && parts.Contains(r.Admin) && parts.Contains(r.Owner) && (only < 0 || r.Owner == only || r.Admin == only) && !w.AtWar(r.Owner, r.Admin)) GiveBack(r.Id, r.Owner); break;
            }
        }
        foreach (var p in parts) { var c = S.Countries[p]; long back = c.Prisoners; if (!w.AnyWar(p)) { c.Prisoners = 0; c.Recruits += back; w.Shift(c, Ind.Weariness, -150, new("cause.peace")); if (!c.Alive) SendHome(c); } foreach (var q in parts) if (q > p && !w.Diplomacy.Has(p, q, TreatyKind.Truce) && x.End >= 0) S.Treaties.Add(new Treaty { Id = w.Id(), Kind = TreatyKind.Truce, A = p, B = q, From = w.Hour, Until = w.Hour + 24 * 365 * 3 }); }
        w.RefreshRegions(); w.RefreshDiplomacy(); w.ControlChanged = true; if (x.End >= 0 || deal.Partial) w.Log("war", 4, new("log.peace", x.Name), x.Defender, -1, deal.Id, x.Attacker);
    }
    void GiveBack(int region, short to) { foreach (int s in w.Map.Regions[region].Sectors) { S.Owner[s] = to; w.Land.SetControl(s, to); } var r = S.Regions[region]; r.Owner = to; if (r.Admin != to) ChangeAdmin(r, to, false); r.Resistance = 0; r.Loyalty = Math.Max(r.Loyalty, 550); }
    /// <summary>Changes ownership and administration of a whole region.</summary>
    public void Transfer(int region, int to, bool keepLoyalty) { var r = S.Regions[region]; int old = r.Owner; foreach (int s in w.Map.Regions[region].Sectors) { S.Owner[s] = (short)to; w.Land.SetControl(s, (short)to); } r.Owner = (short)to; if (r.Admin != to) ChangeAdmin(r, (short)to, false); r.Loyalty = Math.Min(r.Loyalty, keepLoyalty ? 320 : 380); w.RefreshRegions(); if (old >= 0 && old != to) { w.Log("map", 3, new("log.ceded", "#r" + region, "$" + S.Countries[old].Tag, "$" + S.Countries[to].Tag), old, region, -1, to); var o = S.Countries[old]; if (o.Alive && !o.Exile && w.RegionsOf[old].Count == 0) Annexed(o); else if (o.Capital == region) MoveCapital(o); foreach (int s in w.Map.Regions[region].Sectors) foreach (var d in w.DivsAt[s].ToArray()) if (d.Country == old && !w.AtWar(old, to)) Expel(d); } }
    void Expel(Division d) { int best = -1; long bd = long.MaxValue; foreach (int r in w.RegionsOf[d.Country]) { long k = w.Map.Dist(d.Sector, w.Map.Regions[r].Center); if (k < bd) { bd = k; best = r; } } if (best < 0) { Dissolve(d); return; } d.Path = []; d.Mode = DivMode.Hold; w.MoveDivision(d, w.Map.Regions[best].Center); d.BusyUntil = w.Hour + 24 * 5 + bd / 15; d.Cohesion = Math.Min(d.Cohesion, 50000); }
    void Revive(Country c, bool supervised, short by)
    {
        w.RefreshRegions(); if (w.RegionsOf[c.Id].Count == 0) return; c.Alive = true; c.Exile = false; c.Collapsed = false; c.Host = -1; c.WarWill = 600; if (S.Regions[c.HomeCapital].Admin == c.Id) c.Capital = c.HomeCapital; else if (S.Regions[c.Capital].Admin != c.Id) c.Capital = w.RegionsOf[c.Id].OrderByDescending(r => S.Regions[r].Civilians).First(); if (c.Gov == GovType.Exile || supervised) { c.Gov = GovType.Transitional; if (supervised && by >= 0) { var b = S.Countries[by]; c.Overlord = by; c.Status = "supervised"; if (w.Diplomacy.AllianceOf(c.Id) is { } pact && !pact.Members.Contains(by)) w.Diplomacy.Leave(pact, c.Id, false); foreach (var t in S.Treaties) if (t.Active && t.From < w.Hour && (t.A == c.Id || t.B == c.Id) && t.Kind is TreatyKind.Guarantee or TreatyKind.NonAggression or TreatyKind.MilitaryAccess or TreatyKind.PortAccess or TreatyKind.AirAccess or TreatyKind.IntelSharing or TreatyKind.MilitaryAid or TreatyKind.Licence) w.Diplomacy.End(t, "regime"); /* military pacts of the fallen government are void */ c.Ruling = b.Ruling; if (b.Gov == GovType.Communist) c.Gov = GovType.Communist; } c.NextElection = w.Hour + 24 * 365; } bool fresh = c.Goals.Count == 0; if (fresh) w.Score.Assign(c); w.Politics.Restored(c); w.Log("war", 3, fresh && c.Stats.Count == 0 ? new("log.founded", "$" + c.Tag, "#r" + c.Capital) : new("log.restored", "$" + c.Tag), c.Id, c.Capital);
    }
    /// <summary>Troops that stay on foreign soil after a peace march home; after 90 days they are repatriated and disarmed.</summary>
    void Withdrawals()
    {
        if (w.Day % 5 != 0) return; for (int i = S.Divisions.Count - 1; i >= 0; i--) { var d = S.Divisions[i]; if (d.Sector < 0 || d.Mode is DivMode.Embark or DivMode.Sail) continue; int o = S.Control[d.Sector]; if (o == d.Country || w.Pass(d.Country, o) || w.AtWar(d.Country, o)) { d.Reserved = 0; continue; } d.Reserved += 5; if (d.Path.Length == 0 && d.Reserved > 10) { d.Note = "order.repatriate"; } if (d.Reserved >= 20) { d.Reserved = 0; Expel(d); } }
    }
}
