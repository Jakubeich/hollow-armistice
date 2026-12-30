using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Politics;

/// <summary>
/// Government commitments. Draft → negotiation → agreement → fulfilment or breach. Progress counts only what really arrived,
/// a reward is paid once, repeated breaches towards the same partner cost a deposit.
/// </summary>
public sealed class PromiseSystem(WorldSim w)
{
    const int G = WorldRules.G; WorldState S => w.S;
    public IEnumerable<Promise> Of(int c) => S.Promises.Where(p => p.Country == c);
    public int BreachesLastYear(int c, string party, int pref) { int n = 0; foreach (var p in S.Promises) if (p.Country == c && p.Party == party && p.PartyRef == pref && p.State == PromiseState.Broken && w.Hour - p.Deadline < 24 * 365) n++; return n; }

    // ---------------------------------------------------------------- quarterly offer
    public void Quarterly(Country c)
    {
        string batch = $"{w.Now.Year}Q{(w.Now.Month + 2) / 3}"; S.Promises.RemoveAll(p => p.Country == c.Id && p.State is PromiseState.Proposed or PromiseState.Negotiating && p.Country == c.Id && p.Batch != batch); var regs = w.RegionsOf[c.Id].Where(r => S.Regions[r].Owner == c.Id).ToList(); if (regs.Count == 0) return; c.LastPromiseOffer = w.Hour; var list = new List<Promise>();
        int hungry = regs.OrderBy(r => S.Regions[r].Food + S.Regions[r].Loyalty / 4).ThenBy(r => r).First(); list.Add(New(c, "region", hungry, "deliver", Good.Food, hungry, Math.Max(1000, S.Regions[hungry].Civilians / 1000 * 12), 75, "promise.why_food"));
        int poor = regs.OrderBy(r => S.Regions[r].Goods).ThenBy(r => r).First(); list.Add(New(c, "region", poor, "deliver", Good.Consumer, poor, Math.Max(500, S.Regions[poor].Civilians * (30 + 200L * S.Regions[poor].Development / 1000) / 1000000 * 25), 80, "promise.why_goods"));
        int build = regs.OrderByDescending(r => S.Regions[r].Civilians / 1000 * (1000 - Math.Min(900, S.Regions[r].B[(int)Bld.Hospital] * 200))).ThenBy(r => r).First(); list.Add(NewBuild(c, "people", -1, S.Regions[build].B[(int)Bld.Hospital] < 6 ? Bld.Hospital : Bld.University, build));
        var armyRegion = regs.OrderByDescending(r => w.Map.Regions[r].Sectors.Sum(s => w.DivsAt[s].Count)).ThenBy(r => r).First(); list.Add(New(c, "staff", -1, "deliver", c.Threat > 300 ? Good.Munitions : Good.Trucks, armyRegion, c.Threat > 300 ? 6000 : 20000, 90, "promise.why_staff")); list.Add(New(c, "staff", -1, "reserve", Good.Fuel, -1, Math.Max(2000, w.National(c.Id, Good.Fuel) * 11 / 10), 90, "promise.why_reserve"));
        var ally = S.Countries.Where(o => o.Id != c.Id && o.Alive && !o.Exile && w.RegionsOf[o.Id].Count > 0 && (w.Allied(o.Id, c.Id) || w.Opinion(o.Id, c.Id) > 250) && !w.AtWar(o.Id, c.Id)).OrderByDescending(o => w.AnyWar(o.Id) ? 1000 : 0 + w.Opinion(o.Id, c.Id)).ThenBy(o => o.Id).FirstOrDefault(); if (ally != null) list.Add(New(c, "ally", ally.Id, "deliver", w.AnyWar(ally.Id) ? Good.Munitions : Good.Steel, ally.Capital, 5000, 100, "promise.why_ally"));
        list.Add(New(c, "people", -1, "civil_share", Good.Food, -1, Math.Min(500, c.CivilShare + 100), 90, "promise.why_share"));
        list.RemoveAll(p => p.Kind == "deliver" && !Reachable(c, p)); foreach (var p in list.OrderBy(p => (StableHash.Of(p.Kind + p.Party + p.Good + batch + c.Tag)) % 97).Take(4)) { p.Batch = batch; S.Promises.Add(p); } if (c.HumanControlled) w.Log("promise", 3, new("log.promises_offered"), c.Id); else foreach (var p in list.Where(p => S.Promises.Contains(p)).OrderBy(p => Difficulty(c, p)).Take(c.I(Ind.Trust) < 400 ? 2 : 1)) if (Difficulty(c, p) < 700 && Agree(c, p) == "") Prepare(c, p);
    }
    Promise New(Country c, string party, int pref, string kind, Good g, int region, long amount, int days, string why)
    {
        var p = new Promise { Id = w.Id(), Country = c.Id, Party = party, PartyRef = pref, Kind = kind, Good = g, Region = region, Amount = g >= Good.SmallArms && kind == "deliver" ? amount / 1000 * 1000 : amount, Created = w.Hour, Deadline = w.Hour + days * 24L, State = PromiseState.Proposed, Why = why, Reward = 35, Penalty = 55, Funds = amount * w.Rules.Goods[(int)g].Price / 1000 }; if (kind == "civil_share") p.Funds = 0; int bad = BreachesLastYear(c.Id, party, pref); if (bad >= 2) p.Deposit = 2000 + c.LastMonth.Taxes / 10; p.Versions.Add(new PromiseVersion { Hour = w.Hour, Amount = p.Amount, Deadline = p.Deadline, By = party, BothAgreed = false }); return p;
    }
    Promise NewBuild(Country c, string party, int pref, Bld b, int region) { var p = New(c, party, pref, "build", Good.Materials, region, 1, 240, "promise.why_build"); p.Building = b; p.Amount = 1; p.Baseline = S.Regions[region].B[(int)b]; p.Funds = w.Rules.Buildings[(int)b].Work * 3; return p; }
    /// <summary>A delivery makes sense only when some other own region holds the goods and a route leads to the place.</summary>
    bool Reachable(Country c, Promise p) { var t = w.Logistics.Routes(p.Region, c.Id, S.Regions[p.Region].Admin); bool ok = false; foreach (int r in w.RegionsOf[c.Id]) if (r != p.Region && t.Cost[r] < int.MaxValue && w.Stock(r, p.Good) - (w.Economy.Use.Length == 0 ? 0 : w.Economy.Use[r * G + (int)p.Good] * 4) > (p.Good >= Good.SmallArms ? 1000 : 100)) { ok = true; break; } w.Logistics.Release(t); return ok; }
    /// <summary>A state without a player also does what it has promised: raises the civil share or starts the building.</summary>
    void Prepare(Country c, Promise p) { if (p.Kind == "civil_share") c.CivilShare = Math.Max(c.CivilShare, (int)p.Amount); else if (p.Kind == "build" && w.Economy.Start(c, p.Region, p.Building, false, out _) is { } q) { q.Crews = 2; S.Projects.Remove(q); S.Projects.Insert(0, q); } }
    /// <summary>The highest share for civilians that the government has agreed to and has not yet kept.</summary>
    public int SharePromised(Country c) { int v = 0; foreach (var p in S.Promises) if (p.Country == c.Id && p.State == PromiseState.Agreed && p.Kind == "civil_share") v = Math.Max(v, (int)p.Amount); return v; }
    int Difficulty(Country c, Promise p) => p.Kind switch { "deliver" => (int)Math.Min(2000, p.Amount * 1600 / Math.Max(1, w.National(c.Id, p.Good) - w.Stock(p.Region, p.Good) - c.Need[(int)p.Good] * 6)) + (p.Party == "ally" ? 300 : 0), "reserve" => 950, "civil_share" => 400, _ => CanBuild(c, p.Building) ? 600 : 1500 };
    /// <summary>The materials for the building are in the country, not only hoped for.</summary>
    bool CanBuild(Country c, Bld b) { var d = w.Rules.Buildings[(int)b]; return w.National(c.Id, Good.Materials) >= d.Materials * 1000L && w.National(c.Id, Good.Steel) >= d.Steel * 1000L && w.National(c.Id, Good.Components) >= d.Components * 1000L; }

    // ---------------------------------------------------------------- negotiation
    /// <summary>The other side answers a changed amount or deadline; every accepted version stays in the history.</summary>
    public string Negotiate(Country c, Promise p, long amount, int extraDays)
    {
        if (p.State is not (PromiseState.Proposed or PromiseState.Negotiating or PromiseState.Agreed)) return "promise.closed"; if (p.Kind == "build") amount = 1; if (amount <= 0) return "promise.amount"; if (p.Versions.Count > 5) return "promise.too_many"; long dl = p.Deadline + extraDays * 24L; if (dl <= w.Hour + 24 * 5) return "promise.deadline"; var first = p.Versions[0]; long cut = 1000 - amount * 1000 / Math.Max(1, first.Amount); long delay = (dl - first.Deadline) / 24; bool agreed = p.State == PromiseState.Agreed; int will = 260 + (c.I(Ind.Reliability) - 500) / 2 - BreachesLastYear(c.Id, p.Party, p.PartyRef) * 120 - (agreed ? 120 : 0); long ask = cut + delay * 4; bool ok = ask <= will; p.Versions.Add(new PromiseVersion { Hour = w.Hour, Amount = amount, Deadline = dl, By = "government", BothAgreed = ok }); if (!ok) { if (!agreed) p.State = PromiseState.Negotiating; return "promise.refused_change"; } p.Amount = p.Good >= Good.SmallArms && p.Kind == "deliver" ? Math.Max(1000, amount / 1000 * 1000) : amount; p.Deadline = dl; if (!agreed) p.State = PromiseState.Negotiating; p.Reward = Math.Clamp((int)(35 * p.Amount / Math.Max(1, first.Amount)), 5, 60); return "";
    }
    public string Agree(Country c, Promise p)
    {
        if (p.State is not (PromiseState.Proposed or PromiseState.Negotiating)) return "promise.closed"; if (S.Promises.Count(x => x.Country == c.Id && x.State == PromiseState.Agreed) >= 8) return "promise.many"; if (p.Deposit > 0) { if (c.Treasury < p.Deposit) return "err.money"; c.Treasury -= p.Deposit; c.Month.Other += p.Deposit; } p.State = PromiseState.Agreed; if (p.Kind == "reserve" || p.Kind == "civil_share") p.LastHour = -1; foreach (var v in p.Versions) if (v == p.Versions[^1]) v.BothAgreed = true; w.Shift(c, Ind.Trust, 6, new("cause.promise_made")); w.Log("promise", 1, new("log.promise_agreed", "@promise.k_" + p.Kind), c.Id, p.Region, p.Id); return "";
    }
    public string Decline(Country c, Promise p) { if (p.State is not (PromiseState.Proposed or PromiseState.Negotiating)) return "promise.closed"; p.State = PromiseState.Declined; if (p.Party == "region") S.Regions[p.PartyRef].Loyalty = Math.Max(0, S.Regions[p.PartyRef].Loyalty - 15); return ""; }

    // ---------------------------------------------------------------- fulfilment
    public void AddDemands(Country c, List<LogisticsSystem.Demand> l)
    {
        foreach (var p in S.Promises) { if (p.Country != c.Id || p.State != PromiseState.Agreed || p.Kind != "deliver" || p.Region < 0) continue; long left = p.Amount - p.Done; foreach (var s in S.Shipments) if (s.Promise == p.Id && s.State != ShipState.Returning) left -= s.Amount; if (left <= 0) continue; l.Add(new() { Region = p.Region, Good = p.Good, Cat = Cat.Promise, Target = Math.Min(left, Math.Max(p.Good >= Good.SmallArms ? 1000 : 200, p.Amount / 6)), Promise = p.Id }); }
    }
    public void OnDelivered(Shipment s) { var p = S.Promises.Find(x => x.Id == s.Promise); if (p == null || p.State != PromiseState.Agreed) return; p.Done += s.Amount; if (p.Done >= p.Amount) Fulfil(p); }
    public void OnBuilt(Country c, Project q) { if (q.Repair) return; foreach (var p in S.Promises) if (p.Country == c.Id && p.State == PromiseState.Agreed && p.Kind == "build" && p.Region == q.Region && p.Building == q.Building && S.Regions[p.Region].B[(int)p.Building] > p.Baseline) { p.Done = 1; Fulfil(p); break; } }
    void Fulfil(Promise p)
    {
        if (p.Rewarded || p.State != PromiseState.Agreed) return; p.State = PromiseState.Fulfilled; p.Rewarded = true; var c = S.Countries[p.Country]; if (p.Deposit > 0) c.Treasury += p.Deposit; w.KeptWord(c, p.Reward / 2, new("cause.promise_kept", "@promise.k_" + p.Kind)); w.Shift(c, Ind.Trust, p.Reward, new("cause.promise_kept", "@promise.k_" + p.Kind)); w.Shift(c, Ind.Influence, p.Reward, new("cause.promise_kept", "@promise.k_" + p.Kind));
        if (p.Party == "region") { var r = S.Regions[p.PartyRef]; r.Loyalty = Math.Min(1000, r.Loyalty + 80); r.Unrest = Math.Max(0, r.Unrest - 60); } else if (p.Party == "ally") w.Diplomacy.Remember(p.Country, p.PartyRef, "promise", 90, 2); else if (p.Party == "staff") { var m = c.Cabinet.Find(x => x.Post == "staff"); if (m != null) m.Loyalty = Math.Min(1000, m.Loyalty + 80); } w.Log("promise", 2, new("log.promise_kept", "@promise.k_" + p.Kind), c.Id, p.Region, p.Id);
    }
    void Breach(Promise p)
    {
        p.State = PromiseState.Broken; var c = S.Countries[p.Country]; int share = p.Amount > 0 ? (int)Math.Min(1000, p.Done * 1000 / p.Amount) : 0; int pen = p.Penalty * (1300 - share) / 1000; w.Shift(c, Ind.Reliability, -pen, new("cause.promise_broken", "@promise.k_" + p.Kind)); w.Shift(c, Ind.Trust, -pen, new("cause.promise_broken", "@promise.k_" + p.Kind)); if (p.Party == "region") { var r = S.Regions[p.PartyRef]; r.Loyalty = Math.Max(0, r.Loyalty - 120); r.Unrest = Math.Min(1000, r.Unrest + 150); } else if (p.Party == "ally") { w.Diplomacy.Remember(p.Country, p.PartyRef, "promise", -150, 2); w.Rel(p.Country, p.PartyRef).Broken.Add(p.Id); } else if (p.Party == "staff") { foreach (var m in c.Cabinet) if (m.Post is "staff" or "defence" or "army") m.Loyalty = Math.Max(50, m.Loyalty - 90); }
        w.Log("promise", 3, new("log.promise_broken", "@promise.k_" + p.Kind, share / 10), c.Id, p.Region, p.Id);
    }
    public void Daily(Country c)
    {
        for (int i = 0; i < S.Promises.Count; i++)
        {
            var p = S.Promises[i]; if (p.Country != c.Id || p.State != PromiseState.Agreed) continue;
            // promises measured by a state that has to last 30 days without a break
            if (p.Kind is "reserve" or "civil_share") { bool ok = p.Kind == "reserve" ? w.National(c.Id, p.Good) >= p.Amount : c.CivilShare >= p.Amount; if (!ok) p.LastHour = -1; else if (p.LastHour < 0) p.LastHour = w.Hour; p.Baseline = p.LastHour < 0 ? 0 : (int)((w.Hour - p.LastHour) / 24); p.Done = p.Amount * Math.Min(30, p.Baseline) / 30; if (p.Baseline >= 30) { Fulfil(p); continue; } }
            if (p.Kind == "deliver" && p.Region >= 0 && p.Party == "ally" && (!S.Countries[p.PartyRef].Alive || w.AtWar(c.Id, p.PartyRef))) { p.State = PromiseState.Declined; continue; }
            if (w.Hour < p.Deadline) continue; long way = 0; if (p.Kind == "deliver") foreach (var s in S.Shipments) if (s.Promise == p.Id && s.State != ShipState.Returning) way += s.Amount;
            // goods already on the way get ten more days, a building near completion a month
            bool late = way > 0 && p.Done + way >= p.Amount * 95 / 100 && w.Hour < p.Deadline + 24 * 10 || p.Kind == "build" && w.Hour < p.Deadline + 24 * 30 && S.Projects.Any(q => q.Region == p.Region && q.Building == p.Building && !q.Repair && q.Work * 10 > q.Need * 8); if (late) continue; if (p.Kind == "deliver" && p.Done >= p.Amount * 95 / 100) Fulfil(p); else Breach(p);
        }
        if (w.Now.Day == 2 && w.Now.Month % 3 == 1 && !c.Exile && w.Hour - c.LastPromiseOffer > 24 * 30) Quarterly(c); if (S.Promises.Count > 4000) S.Promises.RemoveAll(p => p.State >= PromiseState.Fulfilled && w.Hour - p.Deadline > 24L * 365 * 4 && !S.Countries[p.Country].HumanControlled);
    }
}
