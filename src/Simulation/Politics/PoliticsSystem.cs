using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Politics;

/// <summary>Indicators with causes, laws, cabinet, parties, elections, crises, conscription and care for the wounded.</summary>
public sealed class PoliticsSystem(WorldSim w)
{
    WorldState S => w.S;
    public static readonly string[] Posts = ["head", "pm", "foreign", "defence", "finance", "industry", "transport", "interior", "agriculture", "research", "staff", "army", "air", "navy"];
    public static bool Democratic(GovType g) => g is GovType.Parliamentary or GovType.Presidential or GovType.ConstitutionalMonarchy or GovType.Transitional;

    /// <summary>Equilibrium of an indicator with its parts, shown to the player as the expected development.</summary>
    public (int target, List<Msg> parts) Expected(Country c, Ind i)
    {
        var p = new List<Msg>(); int t = 0; void A(string k, int v, bool always = false) { if (v == 0 && !always) return; t += v; p.Add(new("part." + k, (v >= 0 ? "+" : "") + (v / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture))); }
        long pop = 0, food = 0, goods = 0, health = 0, idle = 0, work = 1, unrest = 0, energy = 0; foreach (int r in w.RegionsOf[c.Id]) { var x = S.Regions[r]; if (x.Owner != c.Id) continue; long v = x.Civilians / 1000; pop += v; food += v * x.Food; goods += v * x.Goods; health += v * x.Health; unrest += v * x.Unrest; energy += v * x.Energy; idle += (x.IdleBasic + x.IdleSkilled) / 1000; work += x.Workforce / 1000; } if (pop == 0) pop = 1; bool war = w.AnyWar(c.Id);
        switch (i)
        {
            case Ind.Trust: A("base", 380, true); A("food", (int)((food / pop - 850) * 12 / 10)); A("goods", (int)((goods / pop - 700) * 3 / 10)); A("health", (int)((health / pop - 600) / 4)); A("jobs", (int)(60 - idle * 400 / work)); A("weariness", -c.I(Ind.Weariness) / (war ? 6 : 4)); A("corruption", -c.I(Ind.Corruption) / 5); A("reliability", (c.I(Ind.Reliability) - 500) / 6); A("laws", w.M(c.Id, Mod.Trust)); A("services", (c.SocialRate - 500) / 5); A("taxes", (500 - c.TaxRate) / 5); if (war) A("unity", c.I(Ind.WarSupport) / 5); break;
            case Ind.Stability: A("base", 360, true); A("trust", (c.I(Ind.Trust) - 400) * 35 / 100); A("cabinet", (c.I(Ind.Cohesion) - 500) / 4); A("party", (c.Parties[(int)c.Ruling] - 300) / 4); A("unrest", -(int)(unrest / pop) / 3); A("laws", w.M(c.Id, Mod.Stability)); A("weariness", -c.I(Ind.Weariness) / 6); if (war) A("unity", c.I(Ind.WarSupport) / 7); A("regime", c.Gov switch { GovType.Transitional => -60, GovType.Fascist or GovType.Communist => 80, GovType.AbsoluteMonarchy => 40, _ => 20 }); break;
            case Ind.Cohesion: A("base", 420, true); long loyal = 0; int n = 0, blocs = c.Cabinet.Select(m => m.Bloc).Distinct().Count(); foreach (var m in c.Cabinet) { loyal += m.Loyalty; n++; } if (n > 0) A("loyalty", (int)(loyal / n - 500) / 2); A("coalition", -(blocs - 1) * 25); A("trust", (c.I(Ind.Trust) - 450) / 5); A("crisis", -Math.Min(18, c.CrisisDays) * 8); break;
            case Ind.WarSupport: A("base", c.Gov is GovType.Fascist ? 420 : c.Gov is GovType.Communist or GovType.Military ? 340 : 220, true); A("threat", (int)Math.Min(350, c.Threat / 3)); A("laws", w.M(c.Id, Mod.WarSupport)); if (war) A("war", 200); A("weariness", -c.I(Ind.Weariness) / 3); break;
            case Ind.Mobilisation: A("base", 250, true); A("support", c.I(Ind.WarSupport) * 4 / 10); A("trust", (c.I(Ind.Trust) - 450) / 4); if (war) A("war", 200); A("weariness", -c.I(Ind.Weariness) / 3); break;
            case Ind.Corruption: A("base", 180, true); A("laws", w.M(c.Id, Mod.Corruption)); A("regime", c.Gov is GovType.Authoritarian or GovType.Fascist or GovType.Communist or GovType.AbsoluteMonarchy ? 90 : 0); A("trust", (450 - c.I(Ind.Trust)) / 5); A("admin", w.M(c.Id, Mod.AdminCost) < -100 ? 40 : 0); break;
            case Ind.Reputation: A("base", 500, true); A("reliability", (c.I(Ind.Reliability) - 500) / 3); break;
            default: t = c.I(i); break;
        }
        return (Math.Clamp(t, 0, 1000), p);
    }
    public void Daily(Country c)
    {
        if (!c.Exile) { foreach (var i in Drifting) { var (t, _) = Expected(c, i); int cur = c.I(i), d = Math.Clamp((t - cur) / 12, -7, 6); if (d == 0 && t != cur) d = Math.Sign(t - cur); w.Shift(c, i, d, new("cause.trend_" + i.ToString().ToLowerInvariant())); } }
        bool war = w.AnyWar(c.Id); int grow = war ? 1 + (int)Math.Min(4, c.Dead * 40 / (c.Active + 100000)) + w.M(c.Id, Mod.Weariness) / 2 : -4; if (war && c.I(Ind.Weariness) > 600 && w.Day % 2 == 0) grow = 0; if (w.Day % 2 == c.Id % 2 || !war) w.Shift(c, Ind.Weariness, grow, new(war ? "cause.war_lasts" : "cause.peace_lasts"));
        w.Shift(c, Ind.Influence, 3 + c.I(Ind.Trust) / 300 + w.M(c.Id, Mod.Influence) / 10, new("cause.governing"));
        foreach (var l in c.Laws) if (l.Pending >= 0 && w.Hour >= l.DoneAt) { l.Current = l.Pending; l.Pending = -1; l.ChangedAt = w.Hour; var d = w.Rules.Laws[l.Current]; foreach (var (b, v) in d.Support) { int bi = (int)Enum.Parse<Bloc>(b); w.Shift(c, Ind.Trust, v * c.Parties[bi] / 1000, new("cause.law", "@law." + d.Id)); } w.RefreshMods(c); w.Log("politics", 1, new("log.law", "@law." + d.Id), c.Id); }
        if (c.Mods.Count > 0 && c.Mods.RemoveAll(m => m.Until <= w.Hour) > 0) w.RefreshMods(c); if (c.DoctrineNext != "" && w.Hour >= c.DoctrineDone) { c.Doctrine = c.DoctrineNext; c.DoctrineNext = ""; w.RefreshMods(c); w.Log("research", 1, new("log.doctrine", "@tech." + c.Doctrine), c.Id); }
        Crisis(c); Elections(c); Manpower(c); Threat(c);
        if (w.Day % 30 == c.Id % 30) { /* partners slowly forget, good and bad */ w.Shift(c, Ind.Reliability, (500 - c.I(Ind.Reliability)) / w.Val("reliability_memory"), new("cause.forgotten")); foreach (var m in c.Cabinet) { m.Experience = Math.Min(1000, m.Experience + 8); m.Skill = Math.Min(900, m.Skill + 1); int fit = (int)m.Bloc == (int)c.Ruling ? 3 : -4; m.Loyalty = Math.Clamp(m.Loyalty + fit + (c.I(Ind.Trust) - 450) / 100, 100, 950); } PartyDrift(c); }
    }
    static readonly Ind[] Drifting = [Ind.Trust, Ind.Stability, Ind.Cohesion, Ind.WarSupport, Ind.Mobilisation, Ind.Corruption, Ind.Reputation];
    void Threat(Country c)
    {
        if (w.Day % 7 != c.Id % 7) return; long own = w.War.Power(c.Id) + 1, t = 0; var near = new SortedSet<int>(); foreach (int r in w.RegionsOf[c.Id]) foreach (int q in w.Map.Regions[r].Neighbours) if (S.Regions[q].Admin is var a && a >= 0 && a != c.Id) near.Add(a); foreach (int a in near) { if (w.Allied(a, c.Id)) continue; int op = w.Opinion(c.Id, a); int hostile = op < 0 ? 300 - op : Math.Max(0, 250 - op); var x = S.Countries[a]; int war = 0; for (int k = 0; k < w.N; k++) if (w.AtWar(a, k)) { war = 200; break; } int agg = 1000 - x.I(Ind.Reputation); t += Math.Min(900, w.War.Power(a) * 300 / own) * (hostile + war + agg / 3) / 1000; if (w.AtWar(a, c.Id)) t += 400; } c.Threat = (c.Threat + Math.Min(1000, t)) / 2;
    }

    // ---------------------------------------------------------------- laws and cabinet
    public string CanPass(Country c, LawDef d)
    {
        var l = c.Laws[(int)d.Kind]; if (l.Pending >= 0) return "law.pending"; if (l.Current >= 0 && w.Rules.Laws[l.Current].Id == d.Id) return "law.current"; if (d.War && !w.AnyWar(c.Id)) return "law.war_only"; if (c.I(Ind.WarSupport) < d.MinWarSupport) return "law.war_support"; if (d.Governments.Length > 0 && d.Governments.Contains(c.Gov.ToString())) return "law.regime"; if (w.Hour - l.ChangedAt < 24 * 60 && l.ChangedAt > 0) return "law.recent"; if (c.I(Ind.Influence) < LawCost(c, d)) return "err.influence"; if (Democratic(c.Gov) && Majority(c, d) < 350) return "law.majority"; return "";
    }
    public int LawCost(Country c, LawDef d) { int step = Math.Abs(d.Level - (c.Laws[(int)d.Kind].Current >= 0 ? w.Rules.Laws[c.Laws[(int)d.Kind].Current].Level : 0)); int k = d.Influence * (80 + 20 * step) / 100; if (Democratic(c.Gov)) k = k * (1700 - Majority(c, d)) / 1000; return k; }
    /// <summary>Share of deputies ready to vote for a law, permille.</summary>
    public int Majority(Country c, LawDef d) { int yes = 0; for (int b = 0; b < (int)Bloc.Count; b++) { int s = d.Support.GetValueOrDefault(((Bloc)b).ToString()) + (b == (int)c.Ruling ? 12 : 0) + (w.AnyWar(c.Id) ? 10 : 0); yes += c.Parties[b] * Math.Clamp(500 + s * 20, 0, 1000) / 1000; } return Math.Clamp(yes, 0, 1000); }
    public string Pass(Country c, string id) { if (!w.Rules.LawIndex.TryGetValue(id, out int i)) return "law.unknown"; var d = w.Rules.Laws[i]; var e = CanPass(c, d); if (e != "") return e; w.Shift(c, Ind.Influence, -LawCost(c, d), new("cause.law", "@law." + d.Id)); var l = c.Laws[(int)d.Kind]; l.Pending = i; l.DoneAt = w.Hour + 24L * d.Days * (w.AnyWar(c.Id) ? 5 : 10) / 10; return ""; }

    public string PersonName(Country c) { var def = w.Content.ByTag[c.Tag]; if (!w.Content.Names.TryGetValue(def.Names, out var p) || p.First.Length == 0) return c.Tag + " " + S.Rng.Misc.Next(1000); return p.First[S.Rng.Misc.Next(p.First.Length)] + " " + p.Last[S.Rng.Misc.Next(p.Last.Length)]; }
    public List<Minister> Candidates(Country c, string post)
    {
        // candidates are stable for a quarter so that the list does not change while the player decides
        var rng = new Rng(StableHash.Of(c.Tag + post) * 2654435761UL + (ulong)(w.Day / 90) + S.Settings.Seed); var def = w.Content.ByTag[c.Tag]; w.Content.Names.TryGetValue(def.Names, out var pool); var l = new List<Minister>(); for (int i = 0; i < 4; i++) { var b = i < 2 ? c.Ruling : (Bloc)rng.Next((int)Bloc.Count); var t = w.Rules.Traits[rng.Next(w.Rules.Traits.Length)]; string name = pool == null || pool.First.Length == 0 ? $"{c.Tag} {i}" : pool.First[rng.Next(pool.First.Length)] + " " + pool.Last[rng.Next(pool.Last.Length)]; l.Add(new Minister { Id = -1 - i, Name = name, Post = post, Bloc = b, Trait = t.Id, Skill = rng.Range(350, 760), Influence = rng.Range(200, 700), Loyalty = b == c.Ruling ? rng.Range(600, 850) : rng.Range(350, 700), Fictional = true }); } return l;
    }
    public string Appoint(Country c, string post, int candidate)
    {
        if (!Posts.Contains(post)) return "gov.post"; if (post == "head" && c.Gov is not (GovType.Exile or GovType.Transitional)) return "gov.head"; var l = Candidates(c, post); if ((uint)candidate >= l.Count) return "gov.candidate"; int cost = 50 + l[candidate].Influence / 20; if (c.I(Ind.Influence) < cost) return "err.influence"; if (c.Cabinet.Any(m => m.Name == l[candidate].Name)) return "gov.candidate"; w.Shift(c, Ind.Influence, -cost, new("cause.appointment")); Install(c, l[candidate]); return "";
    }
    public void Install(Country c, Minister m) { var old = c.Cabinet.Find(x => x.Post == m.Post); if (old != null) { c.Cabinet.Remove(old); w.Shift(c, Ind.Cohesion, -20 - old.Influence / 25, new("cause.dismissal", old.Name)); } m.Id = w.Id(); m.Since = w.Hour; c.Cabinet.Add(m); w.RefreshMods(c); w.Log("politics", 2, new("log.minister", m.Name, "@post." + m.Post), c.Id); }

    // ---------------------------------------------------------------- parties, elections, crises
    void PartyDrift(Country c)
    {
        var p = c.Parties; int t = c.I(Ind.Trust) - 450; int r = (int)c.Ruling; int move = Math.Clamp(t / 25, -12, 10); Shift2(p, r, move); if (c.I(Ind.Stability) < 350) { Shift2(p, (int)Bloc.Communist, 4); Shift2(p, (int)Bloc.Fascist, 4); } else if (c.I(Ind.Stability) > 600) { Shift2(p, (int)Bloc.Democratic, 2); } Shift2(p, S.Rng.Politics.Next(p.Length), S.Rng.Politics.Range(-5, 6));
    }
    public static void Shift2(int[] p, int k, int by) { by = Math.Clamp(p[k] + by, 5, 950) - p[k]; if (by == 0) return; int rest = 1000 - p[k]; p[k] += by; if (rest <= 0) return; for (int i = 0; i < p.Length; i++) if (i != k) p[i] = Math.Max(0, p[i] - by * p[i] / rest); int sum = p.Sum(); p[k] += 1000 - sum; }
    void Elections(Country c)
    {
        if (c.NextElection < 0 || w.Hour < c.NextElection || c.Exile) return; if (w.AnyWar(c.Id) && c.Gov != GovType.Presidential && c.Gov != GovType.Transitional) { c.NextElection += 24 * 180; w.Log("politics", 1, new("log.election_postponed"), c.Id); return; }
        for (int i = 0; i < 6; i++) Shift2(c.Parties, S.Rng.Politics.Next(6), S.Rng.Politics.Range(-25, 30)); int best = 0; for (int i = 1; i < 6; i++) if (c.Parties[i] > c.Parties[best]) best = i; int years = c.ElectionYears > 0 ? c.ElectionYears : 4; c.NextElection = w.Hour + years * 24L * 365; if (c.Gov == GovType.Transitional) { c.Gov = GovType.Parliamentary; if (c.Status == "supervised" && w.Hour - c.NextElection < 0) { c.Status = "independent"; c.Overlord = -1; w.RefreshDiplomacy(); } }
        w.Log("politics", 3, new("log.election", "@bloc." + (Bloc)best, c.Parties[best] / 10), c.Id); if (best == (int)c.Ruling) { w.Shift(c, Ind.Trust, 25, new("cause.election")); w.Shift(c, Ind.Influence, 80, new("cause.election")); } else NewGovernment(c, (Bloc)best, "cause.election");
    }
    /// <summary>A real change of government: new head of the cabinet from the winning camp and replacement of the least loyal ministers.</summary>
    public void NewGovernment(Country c, Bloc b, string cause)
    {
        c.Ruling = b; string post = c.Gov == GovType.Presidential ? "head" : "pm"; var lead = Candidates(c, post)[0]; lead.Bloc = b; Install(c, lead); foreach (var m in c.Cabinet.Where(m => m.Bloc != b && m.Post is not ("head" or "pm") && m.Loyalty < 650).OrderBy(m => m.Loyalty).ThenBy(m => m.Id).Take(4).ToList()) { var n = Candidates(c, m.Post)[0]; n.Bloc = b; Install(c, n); } c.CrisisDays = 0; w.Shift(c, Ind.Trust, 90, new(cause)); w.Shift(c, Ind.Cohesion, 120, new(cause)); w.Log("politics", 3, new("log.new_government", "@bloc." + b, lead.Name), c.Id); foreach (var r in S.Relations) if (r.A == c.Id || r.B == c.Id) w.Diplomacy.Recalc(r);
    }
    void Crisis(Country c)
    {
        if (c.Exile) return; if (c.I(Ind.Trust) < 300) c.CrisisDays++; else c.CrisisDays = Math.Max(0, c.CrisisDays - 1); if (c.CrisisDays < 14 || S.Events.Any(e => e.Country == c.Id && e.Event.StartsWith("sys_crisis"))) return; if (c.Flags.TryGetValue("crisis", out long h) && w.Hour - h < 24 * 90) return; c.Flags["crisis"] = w.Hour;
        string kind = Democratic(c.Gov) ? "sys_crisis_parliament" : c.Gov is GovType.Military or GovType.Authoritarian or GovType.AbsoluteMonarchy ? "sys_crisis_regime" : "sys_crisis_party"; S.Events.Add(new ActiveEvent { Id = w.Id(), Event = kind, Country = c.Id, Hour = w.Hour, Expires = w.Hour + 24 * 7 }); w.Log("politics", 4, new("log.crisis", "$" + c.Tag), c.Id);
    }
    public void SetRegime(Country c, GovType g, Bloc b) { c.Gov = g; c.Ruling = b; if (Democratic(g)) { if (c.NextElection < 0) c.NextElection = w.Hour + 24 * 365; } else c.NextElection = -1; w.RefreshMods(c); foreach (var r in S.Relations) if (r.A == c.Id || r.B == c.Id) w.Diplomacy.Recalc(r); w.Log("politics", 3, new("log.regime", "$" + c.Tag, "@gov." + g), c.Id); }
    public void OnConcession(Country c) { if (c.I(Ind.Cohesion) < 500 && Democratic(c.Gov)) NewGovernment(c, c.Ruling, "cause.ceded"); }
    public void Restored(Country c) { c.Ind[(int)Ind.Trust].Value = Math.Max(450, c.I(Ind.Trust)); c.Ind[(int)Ind.Stability].Value = Math.Max(400, c.I(Ind.Stability)); c.Ind[(int)Ind.Weariness].Value = 250; if (c.Treasury < 5000) c.Treasury = 20000; w.Economy.ClearCache(); }

    // ---------------------------------------------------------------- people in uniform
    public long DraftLimit(Country c) { long pop = 0; foreach (int r in w.RegionsOf[c.Id]) { var x = S.Regions[r]; if (x.Owner == c.Id) pop += x.Civilians / (x.Development < 200 && r != c.Capital && w.Map.DistRegions(r, c.HomeCapital) > 3500 ? 6 : 1); } return pop * Math.Max(5, w.M(c.Id, Mod.Recruit)) / 1000 * (600 + c.I(Ind.Mobilisation) * 8 / 10) / 1000; }
    public long InUniform(Country c) => c.Recruits + c.Active + c.Reserves + c.Wounded;
    void Manpower(Country c)
    {
        long back = c.Wounded / w.Val("wounded_return_days") + (c.Wounded > 0 ? 1 : 0); back = Math.Min(back, c.Wounded); if (back > 0) { c.Wounded -= back; long unfit = back * Math.Max(10, 30 - w.M(c.Id, Mod.Medical) / 40) / 100; c.Recruits += back - unfit; S.Regions[c.HomeCapital].Dependents += unfit; }
        if (c.Exile) return; long want = c.Active / 25 + 3000; foreach (var d in S.Divisions) if (d.Country == c.Id) want += Math.Max(0, w.Land.Stats(d).Men - d.Men); want = want * (1000 + c.Mobilised) / 1000; long room = DraftLimit(c) - InUniform(c), need = Math.Min(want - c.Recruits, room);
        if (need > 0)
        {
            if (c.Reserves > 0 && (w.AnyWar(c.Id) || c.Mobilised > 0)) { long v = Math.Min(need, c.Reserves / 12 + 1); c.Reserves -= v; c.Recruits += v; need -= v; }
            long cap = Math.Max(50, DraftLimit(c) / (w.AnyWar(c.Id) ? 60 : 200)); need = Math.Min(need, cap); if (need > 0) Draft(c, need);
        }
        else if (!w.AnyWar(c.Id) && c.Mobilised == 0 && c.Recruits > want * 2 + 10000) { long home = (c.Recruits - want * 2) / 60; if (home > 0) { long keep = c.Recruits - home; long res = c.Reserves; c.Reserves = 0; w.War.SendHome(c, keep); c.Reserves = res + 0; } }
    }
    /// <summary>Moves people from regional labour accounts into the army; the unemployed go first, then ordinary workers.</summary>
    public long Draft(Country c, long men)
    {
        var regs = w.RegionsOf[c.Id].Select(r => S.Regions[r]).Where(r => r.Owner == c.Id).ToList(); long tot = 0; foreach (var r in regs) tot += r.Workforce / 100; if (tot == 0) return 0; long got = 0; foreach (var r in regs) { long v = men * (r.Workforce / 100) / tot; long a = Math.Min(v, r.IdleBasic); r.IdleBasic -= a; long b = Math.Min(v - a, r.Basic / 50); r.Basic -= b; long s = Math.Min(v - a - b, r.Skilled / 100); r.Skilled -= s; got += a + b + s; } c.Recruits += got; return got;
    }
}
