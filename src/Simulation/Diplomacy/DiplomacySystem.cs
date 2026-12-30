using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Diplomacy;

/// <summary>Relations with memory, offers with reasons and counter-offers, treaties, alliances and foreign trade.</summary>
public sealed class DiplomacySystem(WorldSim w)
{
    const int G = WorldRules.G; WorldState S => w.S;
    public static readonly string[] OfferKinds = ["trade", "transit", "nonaggression", "guarantee", "access", "ports", "airfields", "intel", "milaid", "ecoaid", "licence", "invite", "join", "territory", "mediate", "ultimatum", "ceasefire", "peace", "reconstruction", "demand"];

    // ---------------------------------------------------------------- relations
    public void Remember(int a, int b, string kind, int value, int decayPerMonth) { if (a == b) return; var r = w.Rel(a, b); var m = r.Mods.Find(x => x.Kind == kind); if (m == null) r.Mods.Add(m = new RelMod { Kind = kind }); m.Value = Math.Clamp(m.Value + value, -900, 700); m.Decay = decayPerMonth; m.Hour = w.Hour; Recalc(r); }
    public static int Affinity(GovType a, Bloc ba, GovType b, Bloc bb)
    {
        static int Camp(GovType g, Bloc x) => g == GovType.Communist || x == Bloc.Communist ? 2 : g == GovType.Fascist || x == Bloc.Fascist ? 1 : g is GovType.Parliamentary or GovType.Presidential or GovType.ConstitutionalMonarchy or GovType.Exile ? 0 : 3; int p = Camp(a, ba), q = Camp(b, bb); if (p == q) return p == 3 ? 40 : 130; if (p == 3 || q == 3) return p == 2 || q == 2 ? -90 : 0; return p == 2 || q == 2 ? -170 : -120;
    }
    public List<Msg> Reasons(int a, int b)
    {
        var l = new List<Msg>(); var r = w.Rel(a, b); var x = S.Countries[a]; var y = S.Countries[b]; l.Add(new("rel.history", Sg(r.Base))); l.Add(new("rel.politics", Sg(Affinity(x.Gov, x.Ruling, y.Gov, y.Ruling)))); foreach (var m in r.Mods) l.Add(new("rel." + m.Kind, Sg(m.Value))); int t = Situation(a, b); if (t != 0) l.Add(new("rel.situation", Sg(t))); return l;
    }
    static string Sg(int v) => v > 0 ? "+" + v / 10 : (v / 10).ToString();
    int Situation(int a, int b)
    {
        int v = 0; if (w.AtWar(a, b)) v -= 700; if (w.Allied(a, b)) v += 250; int common = 0; for (int i = 0; i < w.N; i++) if (w.AtWar(a, i) && w.AtWar(b, i)) common++; v += Math.Min(300, common * 120); foreach (var t in w.S.Treaties) if (t.Active && (t.A == a && t.B == b || t.A == b && t.B == a)) v += t.Kind switch { TreatyKind.Guarantee => 80, TreatyKind.NonAggression => 50, TreatyKind.Trade => 25, TreatyKind.MilitaryAid or TreatyKind.EconomicAid => 60, TreatyKind.Embargo => -120, _ => 15 }; return v;
    }
    public void Recalc(Relation r) { var a = S.Countries[r.A]; var b = S.Countries[r.B]; int v = r.Base + Affinity(a.Gov, a.Ruling, b.Gov, b.Ruling) + Situation(r.A, r.B); foreach (var m in r.Mods) v += m.Value; r.Value = Math.Clamp(v, -1000, 1000); }

    // ---------------------------------------------------------------- daily
    /// <summary>The daily round in parts; the weekly market is the longest computation of the game and may spread over several frames.</summary>
    public IEnumerable<bool> Daily()
    {
        int wd = (int)(w.Day % 7); for (int i = wd; i < S.Relations.Count; i += 7) { var r = S.Relations[i]; for (int k = r.Mods.Count - 1; k >= 0; k--) { var m = r.Mods[k]; if (m.Decay <= 0) continue; int d = Math.Max(1, m.Decay * 7 / 30); m.Value = m.Value > 0 ? Math.Max(0, m.Value - d) : Math.Min(0, m.Value + d); if (m.Value == 0) r.Mods.RemoveAt(k); } Recalc(r); }
        yield return true; bool dirty = false;
        foreach (var t in S.Treaties) if (t.Active)
            {
                if (t.Until > 0 && t.Until <= w.Hour) { End(t, "expired"); dirty = true; continue; }
                if (w.AtWar(t.A, t.B) && t.Kind != TreatyKind.Truce && t.Kind != TreatyKind.Embargo) { End(t, "war"); dirty = true; continue; }
                if (!S.Countries[t.A].Alive || !S.Countries[t.B].Alive) { End(t, "gone"); dirty = true; }
                if (t.Kind is TreatyKind.EconomicAid or TreatyKind.Reconstruction && w.Hour - t.From > 0) { var a = S.Countries[t.A]; if (a.Treasury > t.Price) { w.Economy.Pay(a, S.Countries[t.B], t.Price); t.Delivered += t.Price; if (t.Kind == TreatyKind.Reconstruction) Rebuild(S.Countries[t.B], t.Price); } else t.Missed++; }
            }
        if (dirty) { w.RefreshDiplomacy(); S.Treaties.RemoveAll(t => !t.Active && w.Hour - t.Until > 24 * 365 * 3); known = -1; }
        for (int i = 0; i < S.Offers.Count; i++) { var o = S.Offers[i]; if (o.State != OfferState.Open) { if (w.Hour - o.Hour > 24 * 200) S.Offers.RemoveAt(i--); continue; } if (w.Hour >= o.Expires) { o.State = OfferState.Expired; w.Log("diplomacy", 1, new("log.offer_expired", "@offer." + o.Kind, "$" + S.Countries[o.From].Tag), o.To, -1, o.Id, o.From); continue; } var to = S.Countries[o.To]; if (!to.HumanControlled && w.Hour - o.Hour >= 24) AnswerByAi(o); }
        if (w.Day % 7 == 2) foreach (var _ in Market()) yield return true;
        Votes();
    }
    void Rebuild(Country c, long money) { foreach (int r in w.RegionsOf[c.Id]) { var x = S.Regions[r]; for (int b = 0; b < x.Dmg.Length; b++) if (x.Dmg[b] > 0) x.Dmg[b] = Math.Max(0, x.Dmg[b] - (int)Math.Min(12, 1 + money / 400)); } }
    public void End(Treaty t, string why)
    {
        t.Active = false; t.End = why; t.Until = w.Hour; if (first.TryGetValue(Key(t.A, t.B, t.Kind), out var f) && f == t) { if (S.Treaties.Find(q => q.Active && q.Kind == t.Kind && q.A == t.A && q.B == t.B) is { } next) first[Key(t.A, t.B, t.Kind)] = next; else first.Remove(Key(t.A, t.B, t.Kind)); }
    }
    // index of the first active treaty of every pair and kind; the list only grows at its end between two clean-ups
    readonly Dictionary<int, Treaty> first = []; int known = -1; List<Treaty>? source;
    static int Key(int a, int b, TreatyKind k) => ((a << 8) + b << 6) + (int)k;
    public Treaty? Find(int a, int b, TreatyKind k)
    {
        var l = S.Treaties; if (known < 0 || known > l.Count || source != l) { first.Clear(); known = 0; source = l; }
        for (; known < l.Count; known++) { var t = l[known]; if (t.Active) first.TryAdd(Key(t.A, t.B, t.Kind), t); }
        return first.GetValueOrDefault(Key(a, b, k));
    }
    public bool Has(int a, int b, TreatyKind k) => Find(a, b, k) != null || Find(b, a, k) != null;
    public Treaty Sign(TreatyKind k, int a, int b, int days) { var t = new Treaty { Id = w.Id(), Kind = k, A = (short)a, B = (short)b, From = w.Hour, Until = w.Hour + days * 24L }; S.Treaties.Add(t); w.RefreshDiplomacy(); Recalc(w.Rel(a, b)); return t; }

    // ---------------------------------------------------------------- offers
    public Offer Make(string kind, int from, int to) => new() { Id = w.Id(), Kind = kind, From = (short)from, To = (short)to, Hour = w.Hour, Expires = w.Hour + 24 * 14 };
    /// <summary>Checks which make an offer impossible. Empty string = the offer can be sent.</summary>
    public string Invalid(Offer o)
    {
        if (o.From == o.To) return "offer.self"; var a = S.Countries[o.From]; var b = S.Countries[o.To]; if (!a.Alive || !b.Alive) return "offer.gone"; bool war = w.AtWar(o.From, o.To); if (war && o.Kind is not ("ceasefire" or "peace")) return "offer.at_war"; if (!war && o.Kind is "ceasefire" or "peace") return "offer.no_war"; if (o.Kind is "ultimatum" or "demand" or "nonaggression" or "guarantee" && b.Overlord == a.Id) return "offer.subject";
        if (S.Offers.Any(x => x.State == OfferState.Open && x.Kind == o.Kind && x.From == o.From && x.To == o.To && x.Good == o.Good)) return "offer.pending"; if (S.Offers.Any(x => x.State == OfferState.Rejected && x.Kind == o.Kind && x.From == o.From && x.To == o.To && x.Good == o.Good && w.Hour - x.Hour < 24 * 30 && o.Previous != x.Id)) return "offer.recent";
        var k = o.Kind switch { "transit" => TreatyKind.Transit, "nonaggression" => TreatyKind.NonAggression, "guarantee" => TreatyKind.Guarantee, "access" => TreatyKind.MilitaryAccess, "ports" => TreatyKind.PortAccess, "airfields" => TreatyKind.AirAccess, "intel" => TreatyKind.IntelSharing, _ => (TreatyKind?)null }; if (k is { } kk && Find(o.From, o.To, kk) != null) return "offer.exists";
        if (o.Kind is "trade" && (o.Daily <= 0 || o.Good >= Good.Count)) return "offer.amount"; if (o.Kind == "invite" && AllianceOf(o.From) == null) return "offer.no_alliance"; if (o.Kind == "join" && AllianceOf(o.To) == null) return "offer.no_alliance"; if (o.Kind is "territory" or "ultimatum" && (o.Regions.Length == 0 || o.Regions.Any(r => S.Regions[r].Owner != o.To))) return "offer.regions"; return "";
    }
    public Alliance? AllianceOf(int c) => S.Alliances.Find(a => a.Active && a.Members.Contains((short)c));
    long Power(int c) => w.War.Power(c);

    /// <summary>Score above zero = accept. Every part of the sum is kept as a reason the other side can partly see.</summary>
    public int Evaluate(Offer o)
    {
        o.Reasons.Clear(); int me = o.To, he = o.From; var a = S.Countries[he]; var b = S.Countries[me]; int s = 0; void R(string k, int v) { if (v == 0) return; s += v; o.Reasons.Add(new("why." + k, (v > 0 ? "+" : "") + v)); }
        int rel = w.Opinion(me, he); int trust = a.I(Ind.Reliability); var mem = w.Rel(me, he); int broken = mem.Broken.Count; long pw = Power(me) + 1, ph = Power(he) + 1; int ratio = (int)Math.Min(4000, ph * 1000 / pw); bool threatened = b.Threat > 300;
        if (broken > 0 && o.Kind is not ("peace" or "ceasefire" or "ultimatum" or "demand")) R("broken", -Math.Min(60, broken * 20));
        switch (o.Kind)
        {
            case "trade":
                {
                    // from sells when Daily > 0 and Arg == 0; Arg == 1 means "from" wants to buy
                    bool weBuy = o.Arg != 1; int seller = weBuy ? he : me, buyer = weBuy ? me : he; int fair = w.Rules.Goods[(int)o.Good].Price; if (Has(me, he, TreatyKind.Embargo)) { R("embargo", -200); break; } R("relations", rel / 25); R("reliability", (trust - 500) / 25); if (WarOnFriend(me, he)) R("war", -60);
                    if (weBuy) { long need = w.Economy.Use.Length == 0 ? 0 : b.Need[(int)o.Good], spare = w.Logistics.Spare(b, o.Good); R("need", spare < 0 ? 45 : spare > need * 20 ? -40 : 5); int over = (int)(o.Price * 100 / Math.Max(1, fair)) - 100; R("price", -over); if (b.Treasury < o.Daily * o.Price / 1000 * 30) R("money", -40); }
                    else { long spare = w.Logistics.Spare(b, o.Good); R("spare", spare > o.Daily * 20 ? 25 : spare > 0 ? 0 : -60); int over = (int)(o.Price * 100 / Math.Max(1, fair)) - 100; R("price", over); int law = b.Laws[(int)LawKind.Trade].Current; int lv = w.Rules.Laws[law].Level; R("trade_law", lv * 8 - 12); }
                    _ = seller; _ = buyer; break;
                }
            case "transit": R("relations", rel / 10 - 15); R("reliability", (trust - 500) / 20); if (w.AnyWar(he)) R("neutrality", -25); if (w.Allied(me, he)) R("ally", 50); break;
            case "nonaggression": R("relations", rel / 12); R("reliability", (trust - 550) / 12); R("fear", Math.Min(45, (ratio - 700) / 40)); if (WarOnFriend(me, he)) R("war", -50); if (HasClaim(me, he)) R("claims", -45); break;
            case "guarantee": R("protection", ratio > 800 ? 40 : 15); R("relations", rel / 12); if (WarOnFriend(he, me)) R("war", -20); if (Affinity(a.Gov, a.Ruling, b.Gov, b.Ruling) < -100) R("politics", -40); break;
            case "access": case "ports": case "airfields": R("relations", rel / 8 - 45); R("sovereignty", -25); if (w.Allied(me, he)) R("ally", 80); if (SharedWar(me, he)) R("common_war", 90); if (b.Overlord == he) R("subject", 200); if (w.AnyWar(he) && !SharedWar(me, he)) R("neutrality", -40); break;
            case "intel": R("relations", rel / 9 - 30); R("reliability", (trust - 500) / 15); if (w.Allied(me, he)) R("ally", 60); if (SharedWar(me, he)) R("common_war", 40); break;
            case "milaid": case "ecoaid": R("gift", 70); if (rel < -300) R("relations", rel / 8); break;
            case "licence": R("relations", rel / 10 - 20); R("price", (int)Math.Min(60, o.Price / 400)); if (w.Allied(me, he)) R("ally", 35); if (HasClaim(he, me)) R("threat", -60); break;
            case "invite": case "join":
                {
                    var al = AllianceOf(o.Kind == "invite" ? he : me)!; R("relations", rel / 9 - 30); if (threatened) R("threat", 45); R("politics", Affinity(a.Gov, a.Ruling, b.Gov, b.Ruling) / 4); if (AllianceOf(me) is { } mine && mine != al) R("other_alliance", -120); bool war = al.Members.Any(m => w.AnyWar(m)); if (war && !w.AnyWar(o.Kind == "invite" ? me : he)) R("war_risk", o.Kind == "invite" ? -70 : -20); int foe = al.Members.Count(m => w.Opinion(me, m) < -300); if (foe > 0 && o.Kind == "invite") R("bad_members", -40 * foe); R("reliability", (trust - 500) / 15); break;
                }
            case "territory": { long v = o.Regions.Sum(r => RegionValue(me, r)); R("land", -(int)Math.Min(400, 40 + v / 20)); R("price", (int)Math.Min(120, o.Price / 1500)); R("relations", rel / 20); if (ratio > 3000) R("fear", 40); break; }
            case "ultimatum": case "demand":
                {
                    long v = o.Regions.Length == 0 ? 60 : o.Regions.Sum(r => RegionValue(me, r)); R("land", -(int)Math.Min(260, 40 + v / 25)); R("fear", (int)Math.Min(220, (ratio - 1000) / 14)); int friends = Protectors(me, he); R("protection", -Math.Min(200, friends * 55)); R("will", (300 - b.I(Ind.WarSupport)) / 6); if (!w.War.CanDeclare(a, b, out _)) R("bluff", -80); break;
                }
            case "ceasefire": { var war = CommonWar(me, he); int will = b.WarWill; R("will", (450 - will) / 4); R("weariness", b.I(Ind.Weariness) / 12 - 10); if (war != null) { if (w.War.Total(war)) R("politics", -200); int adv = Advantage(me, he); R("front", -adv / 4); /* a side that is clearly winning does not stop, and only its leading government may stop it */ R("prospects", -Math.Clamp((w.Ai.Ratio(b) - 1100) / 4, 0, 250)); if (w.War.Speaker(war, me) != me) R("speaker", -300); if (w.War.Helped(me, he)) R("others", -200); } break; }
            case "peace": s = w.War.EvaluatePeace(o, me); break;
            case "mediate": R("relations", rel / 15); R("reputation", (a.I(Ind.Reputation) - 500) / 10); R("weariness", b.I(Ind.Weariness) / 10); break;
            case "reconstruction": R("gift", 60); R("relations", rel / 15); break;
        }
        o.Score = s; return s;
    }
    bool WarOnFriend(int me, int he) { for (int i = 0; i < w.N; i++) if (w.AtWar(he, i) && w.Allied(me, i)) return true; return false; }
    public bool SharedWar(int a, int b) { for (int i = 0; i < w.N; i++) if (w.AtWar(a, i) && w.AtWar(b, i)) return true; return false; }
    public bool HasClaim(int a, int b) => S.Wars.Any(x => x.End < 0 && x.Goals.Any(g => g.By == a && g.Against == b)) || S.Countries[a].Flags.ContainsKey("claim." + S.Countries[b].Tag);
    public War? CommonWar(int a, int b) => S.Wars.Find(x => x.End < 0 && (x.A.Members.Contains((short)a) && x.D.Members.Contains((short)b) || x.A.Members.Contains((short)b) && x.D.Members.Contains((short)a)));
    public int Protectors(int c, int against) { int n = 0; for (int i = 0; i < w.N; i++) { if (i == c || i == against || !S.Countries[i].Alive || S.Countries[i].Exile) continue; if ((w.Allied(i, c) || Find(i, c, TreatyKind.Guarantee) != null) && !w.Allied(i, against)) n += Power(i) * 3 > Power(against) ? 2 : 1; } return n; }
    public long RegionValue(int c, int r) { var x = S.Regions[r]; long v = x.Civilians / 40000 * (300 + x.Development) / 1000; for (int b = 0; b <= (int)Bld.Refinery; b++) v += x.B[b] * 6; for (int d = 0; d < 8; d++) v += x.Deposit[d] / 800; if (S.Countries[c].Capital == r) v += 400; return v; }
    int Advantage(int me, int he) { long mine = 0, his = 0; foreach (var r in S.Regions) { if (r.Owner == he && r.Admin >= 0 && (r.Admin == me || w.Allied(r.Admin, me))) mine += r.Civilians / 100000; if (r.Owner == me && r.Admin >= 0 && w.AtWar(me, r.Admin)) his += r.Civilians / 100000; } long t = mine + his; return t == 0 ? 0 : (int)((mine - his) * 400 / t); }

    void AnswerByAi(Offer o)
    {
        int s = Evaluate(o); if (s > 0) { Accept(o); return; }
        // near misses are answered by a counter-offer with better terms
        if (s > -35 && o.Kind == "trade" && o.Previous < 0) { var n = Make("trade", o.To, o.From); n.Good = o.Good; n.Daily = s > -20 ? o.Daily : o.Daily / 2; n.Days = o.Days; n.Arg = o.Arg == 1 ? 0 : 1; int d = Math.Max(5, -s + 3); n.Price = Math.Max(1, o.Arg != 1 ? o.Price * (100 - d) / 100 : o.Price * (100 + d) / 100); n.Previous = o.Id; o.State = OfferState.Countered; o.Counter = n.Id; S.Offers.Add(n); w.Log("diplomacy", 2, new("log.counter", "$" + S.Countries[o.To].Tag, "@offer." + o.Kind), o.From, -1, n.Id, o.To); return; }
        if (s > -35 && o.Kind is "nonaggression" or "access" or "transit" or "intel" && o.Price < 20000 && o.Previous < 0 && s > -35) { var n = Make(o.Kind, o.To, o.From); n.Days = Math.Min(o.Days, 180); n.Arg = 7; n.Price = 2000 + -s * 400; n.Previous = o.Id; o.State = OfferState.Countered; o.Counter = n.Id; S.Offers.Add(n); w.Log("diplomacy", 2, new("log.counter", "$" + S.Countries[o.To].Tag, "@offer." + o.Kind), o.From, -1, n.Id, o.To); return; }
        Reject(o);
    }
    public string Send(Offer o) { var e = Invalid(o); if (e != "") return e; S.Offers.Add(o); w.Log("diplomacy", S.Countries[o.To].HumanControlled ? 4 : 1, new("log.offer", "$" + S.Countries[o.From].Tag, "@offer." + o.Kind), o.To, -1, o.Id, o.From); return ""; }
    public void Reject(Offer o)
    {
        o.State = OfferState.Rejected; var a = S.Countries[o.From]; w.Log("diplomacy", a.HumanControlled ? 2 : 0, new("log.rejected", "$" + S.Countries[o.To].Tag, "@offer." + o.Kind), o.From, -1, o.Id, o.To); if (o.Kind is "ultimatum" or "demand") { Remember(o.From, o.To, "ultimatum", -120, 6); S.Countries[o.From].Flags["ultimatum." + S.Countries[o.To].Tag] = w.Hour; }
    }
    public void Accept(Offer o)
    {
        o.State = OfferState.Accepted; var a = S.Countries[o.From]; var b = S.Countries[o.To]; int days = Math.Clamp(o.Days, 30, 3650); w.Log("diplomacy", a.HumanControlled || b.HumanControlled ? 2 : 1, new("log.accepted", "$" + b.Tag, "@offer." + o.Kind, "$" + a.Tag), o.From, -1, o.Id, o.To); Treaty t;
        if (o.Arg == 7 && o.Price > 0) { w.Economy.Pay(b, a, o.Price); }   // counter-offer with compensation: the original applicant pays
        int x = o.Arg == 7 ? o.To : o.From, y = o.Arg == 7 ? o.From : o.To;
        switch (o.Kind)
        {
            case "trade": { int seller = o.Arg == 1 ? o.To : o.From, buyer = o.Arg == 1 ? o.From : o.To; t = Sign(TreatyKind.Trade, seller, buyer, days); t.Good = o.Good; t.Daily = o.Daily; t.Price = o.Price; Remember(seller, buyer, "trade", 15, 1); break; }
            case "transit": Sign(TreatyKind.Transit, x, y, days); break;
            case "nonaggression": Sign(TreatyKind.NonAggression, x, y, days); Remember(x, y, "pact", 60, 2); break;
            case "guarantee": Sign(TreatyKind.Guarantee, o.From, o.To, days); Remember(x, y, "guarantee", 90, 2); break;
            case "access": Sign(TreatyKind.MilitaryAccess, x, y, days); break;
            case "ports": Sign(TreatyKind.PortAccess, x, y, days); break;
            case "airfields": Sign(TreatyKind.AirAccess, x, y, days); break;
            case "intel": Sign(TreatyKind.IntelSharing, x, y, days); Remember(x, y, "pact", 30, 2); break;
            case "milaid": t = Sign(TreatyKind.MilitaryAid, o.From, o.To, days); t.Good = o.Good; t.Daily = o.Daily; Remember(x, y, "aid", 80, 2); break;
            case "ecoaid": t = Sign(TreatyKind.EconomicAid, o.From, o.To, days); t.Price = Math.Max(1, o.Price / days); Remember(x, y, "aid", 80, 2); break;
            case "reconstruction": t = Sign(TreatyKind.Reconstruction, o.From, o.To, days); t.Price = Math.Max(1, o.Price / days); Remember(x, y, "aid", 120, 1); break;
            case "licence": t = Sign(TreatyKind.Licence, o.To, o.From, days); t.Tech = NextLicence(b, a, o.Tech()); w.Economy.Pay(a, b, o.Price); a.Flags["licence." + t.Tech] = w.Hour; break;
            case "invite": Join(AllianceOf(o.From)!, o.To); break;
            case "join": Join(AllianceOf(o.To)!, o.From); break;
            case "territory": if (o.Price > 0) w.Economy.Pay(a, b, o.Price); foreach (int r in o.Regions) w.War.Transfer(r, o.From, false); w.Shift(b, Ind.Stability, -40 * o.Regions.Length, new("cause.ceded")); break;
            case "ultimatum": case "demand": foreach (int r in o.Regions) w.War.Transfer(r, o.From, false); w.Shift(b, Ind.Trust, -120, new("cause.ultimatum")); w.Shift(b, Ind.Stability, -80, new("cause.ultimatum")); w.Shift(a, Ind.Influence, 60, new("cause.success")); w.Shift(a, Ind.Reputation, -60, new("cause.ultimatum_sent")); Remember(o.From, o.To, "ultimatum", -250, 4); w.Politics.OnConcession(b); break;
            case "ceasefire": w.War.Ceasefire(CommonWar(o.From, o.To), 60); break;
            case "peace": w.War.SignOffer(o); break;
            case "mediate": { var war = S.Wars.Find(z => z.Id == o.War && z.End < 0); if (war != null) { war.Flags(w, "mediated"); Remember(o.From, o.To, "mediation", 40, 2); w.Shift(a, Ind.Reputation, 15, new("cause.mediation")); foreach (var foe in war.A.Members.Contains(b.Id) ? war.D.Members : war.A.Members) { var n = Make("ceasefire", b.Id, foe); if (Invalid(n) == "") { S.Offers.Add(n); break; } } } break; }
        }
    }
    int NextLicence(Country owner, Country buyer, int wish) { if (wish >= 0 && wish < owner.Tech.Length && owner.Tech[wish] == 1 && buyer.Tech[wish] == 0) return wish; for (int i = 0; i < owner.Tech.Length; i++) if (owner.Tech[i] == 1 && buyer.Tech[i] == 0 && w.Rules.Techs[i].Requires.All(r => w.HasTech(buyer, r))) return i; return -1; }

    // ---------------------------------------------------------------- one-sided acts
    public string Act(Country a, Country b, string act)
    {
        if (a == b || !b.Alive) return "offer.gone"; string key = "act." + act + "." + b.Tag; if (a.Flags.TryGetValue(key, out long h) && w.Hour - h < 24 * 30) return "offer.recent";
        int cost = act switch { "improve" => 40, "protest" => 20, "embargo" => 60, "lift_embargo" => 10, "condemn" => 30, _ => 0 }; if (a.I(Ind.Influence) < cost) return "err.influence";
        switch (act)
        {
            case "improve": if (w.AtWar(a.Id, b.Id)) return "offer.at_war"; Remember(a.Id, b.Id, "improve", 45 + w.M(a.Id, Mod.Diplomacy) / 6, 4); break;
            case "protest": Remember(a.Id, b.Id, "protest", -40, 4); w.Shift(b, Ind.Reputation, -12, new("cause.protest", "$" + a.Tag)); break;
            case "condemn": w.Shift(b, Ind.Reputation, -20, new("cause.protest", "$" + a.Tag)); Remember(a.Id, b.Id, "protest", -60, 3); break;
            case "embargo": if (Has(a.Id, b.Id, TreatyKind.Embargo)) return "offer.exists"; foreach (var t in S.Treaties.Where(t => t.Active && t.Kind == TreatyKind.Trade && (t.A == a.Id && t.B == b.Id || t.A == b.Id && t.B == a.Id)).ToList()) { End(t, "embargo"); Break(a, b, t.Id); } Sign(TreatyKind.Embargo, a.Id, b.Id, 730); Remember(a.Id, b.Id, "embargo", -100, 3); break;
            case "lift_embargo": { var t = Find(a.Id, b.Id, TreatyKind.Embargo); if (t == null) return "offer.no_treaty"; End(t, "lifted"); w.RefreshDiplomacy(); Remember(a.Id, b.Id, "improve", 30, 4); break; }
        }
        w.Shift(a, Ind.Influence, -cost, new("cause.diplomacy")); a.Flags[key] = w.Hour; w.Log("diplomacy", b.HumanControlled ? 2 : 1, new("log.act." + act, "$" + a.Tag, "$" + b.Tag), b.Id, -1, -1, a.Id); return "";
    }
    /// <summary>Breaking a treaty is remembered by the partner and lowers the reliability seen by everyone.</summary>
    public void Break(Country who, Country against, int treaty) { var r = w.Rel(who.Id, against.Id); if (!r.Broken.Contains(treaty)) r.Broken.Add(treaty); Remember(who.Id, against.Id, "broken", -180, 2); w.Shift(who, Ind.Reliability, -60, new("cause.broken_treaty", "$" + against.Tag)); w.Shift(who, Ind.Reputation, -30, new("cause.broken_treaty", "$" + against.Tag)); }
    public string Cancel(Country c, Treaty t) { if (!t.Active || t.A != c.Id && t.B != c.Id) return "offer.no_treaty"; End(t, "cancelled"); var other = S.Countries[t.A == c.Id ? t.B : t.A]; Break(c, other, t.Id); w.RefreshDiplomacy(); w.Log("diplomacy", 2, new("log.cancelled", "$" + c.Tag, "@treaty." + t.Kind), other.Id, -1, t.Id, c.Id); return ""; }

    // ---------------------------------------------------------------- alliances
    public Alliance Found(Country c, string name, string purpose) { var a = new Alliance { Id = w.Id(), Name = name, Leader = c.Id, Members = [c.Id], Founded = w.Hour, Purpose = purpose }; S.Alliances.Add(a); w.RefreshDiplomacy(); w.Log("alliance", 2, new("log.alliance_new", name, "$" + c.Tag), c.Id); return a; }
    public void Join(Alliance a, int c) { if (a.Members.Contains((short)c)) return; if (AllianceOf(c) is { } old) Leave(old, c, false); a.Members.Add((short)c); a.Members.Sort(); foreach (var m in a.Members) Remember(m, c, "ally", 60, 2); w.RefreshDiplomacy(); w.Log("alliance", 2, new("log.alliance_join", "$" + S.Countries[c].Tag, a.Name), c, -1, a.Id); }
    public void Leave(Alliance a, int c, bool penalty)
    {
        a.Members.Remove((short)c); a.Votes.Remove(S.Countries[c].Tag); if (penalty) { foreach (var m in a.Members) Remember(m, c, "left_alliance", -90, 3); if (a.Members.Any(m => w.AnyWar(m))) w.Shift(S.Countries[c], Ind.Reliability, -80, new("cause.left_alliance")); } if (a.Members.Count < 2) a.Active = false; else if (a.Leader == c) a.Leader = a.Members.OrderByDescending(m => Power(m)).ThenBy(m => m).First(); w.RefreshDiplomacy(); w.Log("alliance", 2, new("log.alliance_leave", "$" + S.Countries[c].Tag, a.Name), c, -1, a.Id);
    }
    /// <summary>Council votes on a project or a candidate: one state one vote, ties decided by the leader.</summary>
    public string StartVote(Alliance a, Country by, string on, int candidate) { if (a.VoteOn != "") return "offer.pending"; a.VoteOn = on; a.Candidate = (short)candidate; a.VoteUntil = w.Hour + 24 * 5; a.Votes.Clear(); a.Votes[by.Tag] = 1; return ""; }
    void Votes()
    {
        foreach (var a in S.Alliances)
        {
            if (!a.Active || a.VoteOn == "") continue; foreach (var m in a.Members) { var c = S.Countries[m]; if (c.HumanControlled || a.Votes.ContainsKey(c.Tag)) continue; int v = a.VoteOn == "admit" ? w.Opinion(m, a.Candidate) + 150 : a.VoteOn == "project" ? c.Treasury > c.LastMonth.Taxes / 3 ? 100 : -50 : w.Opinion(m, a.Leader); a.Votes[c.Tag] = v > 0 ? 1 : 0; }
            if (w.Hour < a.VoteUntil && a.Votes.Count < a.Members.Count) continue; int yes = a.Votes.Values.Count(v => v == 1); bool ok = yes * 2 > a.Votes.Count || yes * 2 == a.Votes.Count && a.Votes.GetValueOrDefault(S.Countries[a.Leader].Tag) == 1; if (ok && a.VoteOn == "admit" && a.Candidate >= 0) { var o = Make("invite", a.Leader, a.Candidate); if (Invalid(o) == "") S.Offers.Add(o); }
            if (ok && a.VoteOn == "project") foreach (var m in a.Members) { var c = S.Countries[m]; long pay = c.LastMonth.Taxes / 10; c.Treasury -= pay; c.Mods.Add(new TimedMod { Mod = Mod.Planning, Value = 60, Until = w.Hour + 24 * 180, Cause = new("cause.alliance_project") }); c.Mods.Add(new TimedMod { Mod = Mod.Transport, Value = 40, Until = w.Hour + 24 * 180, Cause = new("cause.alliance_project") }); }
            w.Log("alliance", 1, new(ok ? "log.vote_yes" : "log.vote_no", a.Name, "@vote." + a.VoteOn), a.Leader, -1, a.Id); a.VoteOn = ""; a.Votes.Clear();
        }
    }

    // ---------------------------------------------------------------- trade
    public void SendTrade(Country seller)
    {
        onWay.Clear(); foreach (var s in S.Shipments) if (s.Trade >= 0 && s.State != ShipState.Returning) onWay[s.Trade] = onWay.GetValueOrDefault(s.Trade) + s.Amount;
        for (int i = 0; i < S.Treaties.Count; i++)
        {
            var t = S.Treaties[i]; if (!t.Active || t.A != seller.Id || t.Kind is not (TreatyKind.Trade or TreatyKind.MilitaryAid)) continue; var buyer = S.Countries[t.B]; t.Due += t.Daily; if (buyer.Exile || w.RegionsOf[buyer.Id].Count == 0) continue; long batch = t.Good >= Good.SmallArms ? Math.Max(1000, t.Daily * 5) : Math.Max(t.Daily * 4, Math.Min(t.Daily * 25, 2500)); long owed = t.Due - t.Delivered - onWay.GetValueOrDefault(t.Id); if (owed < batch && (owed < t.Daily * 40 || owed < 60)) continue;
            int from = -1; long best = 0; foreach (int r in w.RegionsOf[seller.Id]) { long f = w.Stock(r, t.Good) - w.Economy.Use[r * G + (int)t.Good] * 6; if (f > best) { best = f; from = r; } } if (from < 0 || best < t.Daily / 2) { t.Missed++; if (t.Missed > 45) { t.Missed = 0; End(t, "undelivered"); if (t.Kind == TreatyKind.Trade && t.Delivered * 2 >= t.Due) { } else if (t.Kind == TreatyKind.Trade) { Remember(seller.Id, buyer.Id, "undelivered", -25, 3); w.Shift(seller, Ind.Reliability, -6, new("cause.undelivered", "$" + buyer.Tag)); } else Break(seller, buyer, t.Id); } continue; }
            int to = -1; long low = long.MaxValue; foreach (int r in w.RegionsOf[buyer.Id]) { long use = w.Economy.Use[r * G + (int)t.Good]; if (use <= 0 && r != buyer.Capital) continue; long days = (w.Stock(r, t.Good) + w.Incoming[r * G + (int)t.Good]) * 100 / Math.Max(1, use) + (r == buyer.Capital && use == 0 ? 100000 : 0); if (days < low) { low = days; to = r; } } if (to < 0) to = buyer.Capital; if (to == from) continue;
            var tree = w.Logistics.Routes(to, seller.Id, buyer.Id, from: from); var path = w.Logistics.PathFrom(tree, from); w.Logistics.Release(tree); if (path.Length < 2) { t.Missed++; if (t.Missed > 60) { End(t, "no_route"); w.Log("trade", 1, new("log.trade_no_route", "@good." + t.Good, "$" + seller.Tag), buyer.Id, -1, t.Id, seller.Id); } continue; }
            var s = w.Logistics.Send(seller, t.Good, Math.Min(best, Math.Max(owed, batch)), path, Cat.Trade, -1, t.Id, buyer.Merchants - buyer.MerchantsBusy > 0 ? buyer : seller); if (s != null) { t.Missed = Math.Max(0, t.Missed - 3); seller.Exported[(int)t.Good] += s.Amount; } else t.Missed++;
        }
    }
    readonly Dictionary<int, long> onWay = [];
    public void OnTradeDelivered(Shipment s, int region) { var t = S.Treaties.Find(x => x.Id == s.Trade); var to = S.Regions[region].Admin; if (t == null || to < 0) return; t.Delivered += s.Amount; S.Countries[t.B].Imported[(int)s.Good] += s.Amount; if (t.Kind == TreatyKind.Trade) w.Economy.Pay(S.Countries[t.B], S.Countries[t.A], s.Amount * t.Price / 1000); }
    /// <summary>Weekly: automatic import looks for sellers of what the state lacks. Uses the same offers and evaluation as the player.</summary>
    IEnumerable<bool> Market()
    {
        if (w.Economy.Use.Length == 0) yield break; var spare = new long[w.N * G]; for (int c = 0; c < w.N; c++) { var x = S.Countries[c]; if (!x.Alive || x.Exile) continue; foreach (var g in Tradable) spare[c * G + (int)g] = w.Logistics.Spare(x, g); }
        var coming = new long[w.N * G]; foreach (var t in S.Treaties) if (t.Active && t.Kind == TreatyKind.Trade) { coming[t.B * G + (int)t.Good] += t.Daily; spare[t.B * G + (int)t.Good] += t.Daily * 20; spare[t.A * G + (int)t.Good] -= t.Daily * 20; }
        // building sites also need goods that the state does not use every day; without this a country with no steelworks could never build anything
        var sites = new SortedDictionary<int, long>(); foreach (var p in S.Projects) if (!p.Paused && S.Regions[p.Region].Admin == p.Country) for (int g = 0; g < 3; g++) { long q = w.Economy.ProjectWant(p, g); if (q > 0) { int k = p.Country * G + (int)Economy.EconomySystem.BuildGoods[g]; sites[k] = sites.GetValueOrDefault(k) + q; } }
        // a contract makes sense only where goods can really travel; the answer is kept for this round of the market
        var refused = new HashSet<int>(); var open = new Dictionary<int, bool>(); bool Reachable(int s, int b) { if (open.TryGetValue(s * w.N + b, out bool ok)) return ok; int to = S.Countries[b].Capital, from = S.Countries[s].Capital; if (S.Regions[to].Admin != b || S.Regions[from].Admin != s) ok = true; else { var tree = w.Logistics.Routes(to, s, b); ok = w.Logistics.PathFrom(tree, from).Length >= 2; w.Logistics.Release(tree); } return open[s * w.N + b] = ok; }
        for (int b = 0; b < w.N; b++)
        {
            var buyer = S.Countries[b]; if (!buyer.Alive || buyer.Exile || buyer.HumanControlled && (buyer.Delegation & 2) == 0) continue; yield return true; int law = w.Rules.Laws[buyer.Laws[(int)LawKind.Trade].Current].Level;
            long purse = long.MaxValue; if (buyer.HumanControlled) { purse = buyer.LastMonth.Taxes / 30 * buyer.DelegationLimits[1] / 1000; foreach (var t in S.Treaties) if (t.Active && t.Kind == TreatyKind.Trade && t.B == b) purse -= t.Daily * t.Price / 1000; }
            foreach (var g in Tradable)
            {
                long site = sites.GetValueOrDefault(b * G + (int)g), need = buyer.Need[(int)g] + site / 60; if (need < 6) continue; long gap = site - spare[b * G + (int)g]; if (gap <= 0) continue; long daily = Math.Min(Math.Min(need * 9 / 10, gap / 12 + need / 8), need * 5 / 4 - coming[b * G + (int)g]); if (daily < 5) continue; if (buyer.Treasury < daily * w.Rules.Goods[(int)g].Price / 1000 * 10 && buyer.Debt > buyer.LastMonth.Taxes * 40) continue;
                refused.Clear(); for (int tries = 0; tries < 6 && daily >= 5; tries++)
                {
                    int best = -1; long bs = long.MinValue; for (int s = 0; s < w.N; s++) { if (s == b || refused.Contains(s)) continue; long f = spare[s * G + (int)g]; var x = S.Countries[s]; if (f < daily * 4 || coming[s * G + (int)g] > 0 /* importers do not resell */ || !x.Alive || x.Exile || w.AtWar(s, b) || x.HumanControlled) continue; if (Has(s, b, TreatyKind.Embargo)) continue; long sc = w.Opinion(s, b) + Math.Min(400, f / Math.Max(1, daily)) - w.Map.DistRegions(buyer.Capital, x.Capital) / 12 + (x.Overlord == b || buyer.Overlord == s ? 500 : 0) + (w.Allied(s, b) ? 200 : 0); if (sc > bs) { bs = sc; best = s; } }
                    if (best < 0) break; if (!Reachable(best, b)) { refused.Add(best); continue; } var o = Make("trade", b, best); o.Arg = 1; o.Good = g; o.Daily = Math.Min(daily, spare[best * G + (int)g] / 6); o.Price = w.Rules.Goods[(int)g].Price * (law >= 2 ? 100 : 105) / 100; o.Days = 120; int score = Evaluate(o); if (score < 0 && score > -45) { o.Price = o.Price * (100 - score + 2) / 100; score = Evaluate(o); }
                    if (score <= 0 || purse != long.MaxValue && o.Daily * o.Price / 1000 > purse) { refused.Add(best); continue; } spare[best * G + (int)g] -= o.Daily * 20; var tr = Sign2(best, b, o); if (buyer.HumanControlled) { purse -= tr.Daily * tr.Price / 1000; buyer.Plan.Log.Add(new LogEntry { Hour = w.Hour, Country = (short)b, Kind = "ai", Text = new("ai.import", "@good." + g, tr.Daily / 1000.0, "$" + S.Countries[best].Tag) }); } daily -= tr.Daily; spare[b * G + (int)g] += tr.Daily * 20; coming[b * G + (int)g] += tr.Daily;
                }
            }
        }
        w.RefreshDiplomacy();
    }
    Treaty Sign2(int seller, int buyer, Offer o) { var t = new Treaty { Id = w.Id(), Kind = TreatyKind.Trade, A = (short)seller, B = (short)buyer, From = w.Hour, Until = w.Hour + o.Days * 24L, Good = o.Good, Daily = o.Daily, Price = o.Price }; S.Treaties.Add(t); return t; }
    public static readonly Good[] Tradable = [Good.Food, Good.Coal, Good.Iron, Good.Steel, Good.Oil, Good.Fuel, Good.Aluminium, Good.Copper, Good.Rubber, Good.Timber, Good.Components, Good.Consumer, Good.SpareParts, Good.Munitions, Good.Materials];
}

public static class DiplomacyExtensions
{
    public static int Tech(this Offer o) => o.Regions.Length > 0 && o.Kind == "licence" ? o.Regions[0] : -1;
    public static void Flags(this War war, WorldSim w, string key) => war.Log.Add(new LogEntry { Hour = w.Hour, Kind = key, Text = new("war." + key) });
}
