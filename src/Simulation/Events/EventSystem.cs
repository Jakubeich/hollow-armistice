using System.Globalization;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Events;

/// <summary>
/// Events are data: conditions and effects are short sentences ("ind trust &lt; 400", "stock Food -500").
/// The full vocabulary is in docs/RULES.md, chapter Events, and is checked by <see cref="Check"/> when content is loaded.
/// </summary>
public sealed class EventSystem(WorldSim w)
{
    WorldState S => w.S;
    public static readonly string[] ConditionWords = ["tag", "date", "after", "fired", "war", "peace", "ind", "flag", "gflag", "owns", "controls", "holds", "exists", "exile", "gov", "bloc", "stock", "tech", "rel", "power", "mode", "allied", "industry", "season", "weather", "overlord", "subject", "treaty", "law", "losing", "home", "unrest", "food", "goods", "energy", "debt", "threat", "neighbour", "port", "warcount", "days", "treasury", "refugees", "resistance", "occupies", "human", "divisions"];
    public static readonly string[] EffectWords = ["ind", "money", "stock", "rel", "relall", "war", "annex", "cede", "puppet", "treaty", "endtreaty", "alliance", "flag", "gflag", "trigger", "mod", "dead", "damage", "gov", "party", "law", "minister", "release", "free", "goal", "mobilise", "region", "tech", "build", "people", "will", "divisions", "peace", "join", "sys", "none", "subject", "ceasefire", "occupy", "exile", "unflag"];

    // ---------------------------------------------------------------- conditions
    static bool Compare(long v, string op, long k) => op switch { "<" => v < k, ">" => v > k, "<=" => v <= k, ">=" => v >= k, "=" => v == k, _ => false };
    static long Num(string s) => long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long v) ? v : 0;
    public bool All(string[] list, Country c, int region = -1) { foreach (var s in list) if (!Any(s, c, region)) return false; return true; }
    readonly Dictionary<string, (bool not, string[] t)[]> parsed = [];
    bool Any(string s, Country c, int region) { if (!parsed.TryGetValue(s, out var alt)) parsed[s] = alt = s.Split(" | ").Select(x => { bool n = x.StartsWith('!'); return (n, (n ? x[1..] : x).Split(' ', StringSplitOptions.RemoveEmptyEntries)); }).ToArray(); foreach (var (not, t) in alt) if (Test(t, c, region) != not) return true; return false; }
    int[]? areaIndexed; Dictionary<string, List<int>> areaRegions = [];
    public List<int> Regions(string area) { if (areaIndexed == null) { areaIndexed = []; foreach (var r in w.Map.Regions) { var id = w.Map.Areas[r.Area].id; if (!areaRegions.TryGetValue(id, out var l)) areaRegions[id] = l = []; l.Add(r.Id); } } return areaRegions.TryGetValue(area, out var x) ? x : []; }

    bool Test(string[] t, Country c, int region)
    {
        string a = t.Length > 1 ? t[1] : ""; Country? T(string s) => s == "THIS" ? c : w.Tag(s);
        switch (t[0])
        {
            case "tag": foreach (var x in a.Split(',')) if (x == c.Tag) return true; return false;
            case "date": { var d = DateTime.ParseExact(t[2], "yyyy-MM-dd", CultureInfo.InvariantCulture); return Compare(w.Now.Date.Ticks, a, d.Ticks); }
            case "days": return Compare(w.Day, a, Num(t[2]));
            case "after": { if (!S.Fired.TryGetValue(a, out long h)) return false; return w.Hour - h >= Num(t.Length > 2 ? t[2] : "0") * 24; }
            case "fired": return S.Fired.ContainsKey(a);
            case "war": { if (a == "") return w.AnyWar(c.Id); var x = T(a); if (t.Length > 2) { var y = T(t[2]); return x != null && y != null && w.AtWar(x.Id, y.Id); } return x != null && w.AtWar(c.Id, x.Id); }
            case "peace": { var x = a == "" ? c : T(a); return x != null && !w.AnyWar(x.Id); }
            case "ind": { var x = c; int k = 1; if (t.Length > 4) { x = T(t[1]); k = 2; if (x == null) return false; } return Enum.TryParse<Ind>(t[k], true, out var i) && Compare(x.I(i), t[k + 1], Num(t[k + 2])); }
            case "flag": { var x = t.Length > 2 ? T(t[2]) : c; return x != null && x.Flags.ContainsKey(a); }
            case "gflag": return S.Globals.ContainsKey(a);
            case "owns": { var x = t.Length > 2 ? T(t[2]) : c; return x != null && a.Split(',').All(q => Regions(q) is var l && l.Count > 0 && l.All(r => S.Regions[r].Owner == x.Id)); }
            case "controls": { var x = t.Length > 2 ? T(t[2]) : c; return x != null && a.Split(',').All(q => Regions(q) is var l && l.Count > 0 && l.All(r => S.Regions[r].Admin == x.Id)); }
            case "holds": { var y = City(a); return y != null && S.Control[y.Sector] == c.Id; }
            case "occupies": return Compare(w.RegionsOf[c.Id].Count(r => S.Regions[r].Owner != c.Id && !w.Allied(c.Id, S.Regions[r].Owner)), a, Num(t[2]));
            case "exists": { var x = T(a); return x != null && x.Alive && !x.Exile; }
            case "exile": { var x = a == "" ? c : T(a); return x != null && x.Exile; }
            case "gov": return a.Split(',').Contains(c.Gov.ToString());
            case "bloc": { var x = t.Length > 2 ? T(t[2]) : c; return x != null && a.Split(',').Contains(x.Ruling.ToString()); }
            case "stock": { if (!Enum.TryParse<Good>(a, out var g)) return false; long use = c.Need[(int)g]; long days = use <= 0 ? 999 : w.National(c.Id, g) / use; return Compare(days, t[2], Num(t[3])); }
            case "tech": return w.HasTech(c, a);
            case "rel": { var x = T(a); return x != null && Compare(w.Opinion(c.Id, x.Id), t[2], Num(t[3])); }
            case "power": { var x = T(a); return x != null && Compare(w.War.Power(c.Id) * 100 / (w.War.Power(x.Id) + 1), t[2], Num(t[3])); }
            case "mode": return S.Settings.AiMode == a;
            case "allied": { var x = T(a); return x != null && x != c && w.Allied(c.Id, x.Id); }
            case "industry": { long n = 0; foreach (int r in w.RegionsOf[c.Id]) for (int b = 0; b <= (int)Bld.Refinery; b++) n += S.Regions[r].B[b]; return Compare(n, a, Num(t[2])); }
            case "season": return GameClock.SeasonAt(w.Now, w.Map.Regions[c.HomeCapital].Lat < 0).ToString().Equals(a, StringComparison.OrdinalIgnoreCase);
            case "weather": if (region >= 0) return S.Regions[region].Weather.ToString() == a; foreach (int r in w.RegionsOf[c.Id]) if (S.Regions[r].Weather.ToString() == a || Storm(r, a)) return true; return false;
            case "overlord": { if (a == "") return c.Overlord >= 0; var x = T(a); return x != null && c.Overlord == x.Id; }
            case "subject": return S.Countries.Any(x => x.Alive && x.Overlord == c.Id);
            case "treaty": { if (!Enum.TryParse<TreatyKind>(a, out var k)) return false; var x = T(t[2]); return x != null && w.Diplomacy.Has(c.Id, x.Id, k); }
            case "law": return c.Laws.Any(l => l.Current >= 0 && w.Rules.Laws[l.Current].Id == a);
            case "losing": { var x = a == "" ? c : T(a); return x != null && w.AnyWar(x.Id) && w.War.HomeShare(x) < 850; }
            case "home": return Compare(w.War.HomeShare(c), a, Num(t[2]));
            case "unrest": case "food": case "goods": case "energy": case "resistance": { bool low = a[0] == '<'; int best = low ? int.MaxValue : int.MinValue; if (region >= 0) best = Reg(region, t[0]); else foreach (int r in w.RegionsOf[c.Id]) { int v = Reg(r, t[0]); if (low ? v < best : v > best) best = v; } return w.RegionsOf[c.Id].Count > 0 && Compare(best, a, Num(t[2])); }
            case "refugees": { long n = 0; foreach (int r in w.RegionsOf[c.Id]) n += S.Regions[r].Refugees; return Compare(n / 1000, a, Num(t[2])); }
            case "debt": return Compare(c.Debt / Math.Max(1, c.LastMonth.Taxes * 12 / 100), a, Num(t[2]));      // % of yearly income
            case "treasury": return Compare(c.Treasury / Math.Max(1, c.LastMonth.Taxes / 30), a, Num(t[2]));      // days of income
            case "threat": return Compare(c.Threat, a, Num(t[2]));
            case "neighbour": { var x = T(a); if (x == null) return false; foreach (int r in w.RegionsOf[c.Id]) foreach (int q in w.Map.Regions[r].Neighbours) if (S.Regions[q].Admin == x.Id) return true; return false; }
            case "port": foreach (int r in w.RegionsOf[c.Id]) if (w.Map.Regions[r].PortZone >= 0) return true; return false;
            case "warcount": { int n = 0; for (int i = 0; i < w.N; i++) if (w.AtWar(c.Id, i)) n++; return Compare(n, a, Num(t[2])); }
            case "human": return c.HumanControlled;
            case "divisions": return Compare(w.DivCount[c.Id], a, Num(t[2]));
            default: return false;
        }
    }
    /// <summary>Storms rage at sea, so a region has one when the zone of its port does.</summary>
    bool Storm(int r, string weather = "SeaStorm") => weather == "SeaStorm" && w.Map.Regions[r].PortZone >= 0 && S.Seas[w.Map.Regions[r].PortZone].Weather == Weather.SeaStorm;
    /// <summary>City by its English name; underscores stand for spaces.</summary>
    HollowArmistice.Simulation.Geography.MapDef.City? City(string name) { if (cities == null) { cities = []; foreach (var r in w.Map.Regions) foreach (var x in r.Cities) cities.TryAdd(x.En.Replace(' ', '_'), x); } return cities.GetValueOrDefault(name); }
    Dictionary<string, HollowArmistice.Simulation.Geography.MapDef.City>? cities;
    int Reg(int r, string k) { var x = S.Regions[r]; return k switch { "unrest" => x.Unrest, "food" => x.Food, "goods" => x.Goods, "energy" => x.Energy, _ => x.Resistance }; }
    int PickRegion(Country c, string how, string[] when)
    {
        foreach (var q in when) if (q.StartsWith("holds ") && City(q[6..]) is { } y) return w.Map.SectorRegion[y.Sector]; var l = w.RegionsOf[c.Id]; if (l.Count == 0) return c.Capital; long Score(int r) { var x = S.Regions[r]; var d = w.Map.Regions[r]; return how switch { "hungry" => 1000 - x.Food, "unrest" => x.Unrest * 2 + x.Resistance, "flood" => x.Weather == Weather.Flood ? 1000 + x.Civilians / 100000 : 0, "storm" => Storm(r) ? 1000 + x.B[(int)Bld.Port] * 100 : -1, "port" => d.PortZone >= 0 ? x.B[(int)Bld.Port] * 100 : -1, "industry" => x.B[..10].Sum(), "mine" => x.B[(int)Bld.Mine] * 10 + x.Deposit.Sum() / 1000, "rail" => x.B[(int)Bld.Railway] * 10 + d.Neighbours.Length, "border" => d.Neighbours.Count(q => S.Regions[q].Admin != c.Id && S.Regions[q].Admin >= 0) * 100 + x.B[(int)Bld.Road], "foreign" => x.Owner != c.Id ? x.Civilians / 10000 : -1, "farm" => x.Farm / 100, "refugees" => x.Refugees, "capital" => r == c.Capital ? 1 : 0, "city" => x.Civilians * x.Development / 1000000, "any" => StableHash.Of(r + ":" + w.Day) % 1000, _ => r == c.Capital ? 1 : 0 }; }
        int best = l[0]; long bs = long.MinValue; foreach (int r in l) { long s = Score(r); if (s > bs) { bs = s; best = r; } } return best;
    }

    // ---------------------------------------------------------------- daily
    public void Daily()
    {
        for (int i = 0; i < S.Events.Count; i++) { var e = S.Events[i]; var c = S.Countries[e.Country]; if (!c.HumanControlled || w.Hour >= e.Expires) { S.Events.RemoveAt(i--); if (w.Content.EventById.TryGetValue(e.Event, out var d)) Resolve(e, d, Choose(c, d, e)); } }
        foreach (var d in w.Content.Events)
        {
            if (d.Triggered || d.Mode != "any" && d.Mode != S.Settings.AiMode) continue; if (d.Once && S.Fired.ContainsKey(d.Id)) continue; if (d.From != "" && string.CompareOrdinal(w.Now.ToString("yyyy-MM-dd"), d.From) < 0) continue; if (d.Until != "" && string.CompareOrdinal(w.Now.ToString("yyyy-MM-dd"), d.Until) > 0) continue;
            if (d.Tags.Length > 0) { foreach (var t in d.Tags) if (w.Tag(t) is { } c && Try(d, c) && d.Once) break; }
            else for (int k = 0; k < w.N; k++) { var c = S.Countries[(k + (int)w.Day) % w.N]; if (Try(d, c) && d.Once) break; }
        }
    }
    bool Try(EventDef d, Country c)
    {
        if (!c.Alive || c.Exile && !d.When.Any(x => x.StartsWith("exile"))) return false; string key = "ev." + d.Id; if (!d.Once && c.Flags.TryGetValue(key, out long last) && w.Hour - last < d.Cooldown * 24L) return false; if (S.Events.Any(e => e.Event == d.Id && e.Country == c.Id)) return false; if (!All(d.When, c)) return false; if (d.Chance < 1000 && S.Rng.Politics.Next(1000) >= d.Chance) return false; Fire(d, c, -1); return true;
    }
    public void Fire(EventDef d, Country c, int from)
    {
        S.Fired[d.Id] = w.Hour; if (!d.Once) c.Flags["ev." + d.Id] = w.Hour; var e = new ActiveEvent { Id = w.Id(), Event = d.Id, Country = c.Id, Hour = w.Hour, Expires = w.Hour + d.Days * 24L, From = (short)from, Region = PickRegion(c, d.Pick, d.When) };
        w.Log("event", d.Major ? 4 : c.HumanControlled ? 3 : 1, new("ev." + d.Id + ".t", "#r" + e.Region, "$" + c.Tag), c.Id, e.Region, e.Id, from); if (c.HumanControlled) S.Events.Add(e); else Resolve(e, d, Choose(c, d, e));
    }
    public bool Available(EventOption o, Country c, int region) => All(o.When, c, region);
    int Choose(Country c, EventDef d, ActiveEvent e)
    {
        long sum = 0; var wt = new long[d.Options.Length]; for (int i = 0; i < wt.Length; i++) { var o = d.Options[i]; if (!Available(o, c, e.Region)) continue; long v = Math.Max(0, o.Ai); foreach (var r in o.AiIf) { int sp = r.IndexOf(' '); if (Any(r[(sp + 1)..], c, e.Region)) v = v * Num(r[..sp]) / 100; } wt[i] = v; sum += v; } if (sum <= 0) { for (int i = 0; i < wt.Length; i++) if (Available(d.Options[i], c, e.Region)) return i; return d.Options.Length - 1; }
        if (d.Major && S.Settings.AiMode == "historical") return Array.IndexOf(wt, wt.Max()); long x = S.Rng.Politics.Next((int)Math.Min(int.MaxValue, sum)); for (int i = 0; i < wt.Length; i++) { if (x < wt[i]) return i; x -= wt[i]; } return 0;
    }
    public string Answer(int id, int option) { var e = S.Events.Find(x => x.Id == id); if (e == null || !w.Content.EventById.TryGetValue(e.Event, out var d)) return "event.gone"; if ((uint)option >= d.Options.Length || !Available(d.Options[option], S.Countries[e.Country], e.Region)) return "event.option"; S.Events.Remove(e); Resolve(e, d, option); return ""; }
    /// <summary>Region and state that the title and the answers of an event may name.</summary>
    string Place(ActiveEvent e) => $"|#r{e.Region}|" + (e.From >= 0 ? "$" + S.Countries[e.From].Tag : "");
    void Resolve(ActiveEvent e, EventDef d, int option)
    {
        if ((uint)option >= d.Options.Length) return; var o = d.Options[option]; var c = S.Countries[e.Country]; S.Fired[d.Id + ":" + o.Id] = w.Hour; if (!e.Event.StartsWith("sys_")) w.Log("choice", c.HumanControlled ? 1 : d.Major ? 3 : 0, new("log.choice", "@ev." + d.Id + ".t" + Place(e), "@ev." + d.Id + ".o." + o.Id + Place(e), "$" + c.Tag), c.Id, e.Region, e.Id); foreach (var x in o.Effects) Apply(x, c, e);
    }

    // ---------------------------------------------------------------- effects
    void Apply(string s, Country c, ActiveEvent e)
    {
        var t = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); string a = t.Length > 1 ? t[1] : "", b = t.Length > 2 ? t[2] : ""; var cause = new Msg("cause.event", "@ev." + e.Event + ".t"); Country? T(string x) => x == "THIS" ? c : x == "FROM" ? e.From >= 0 ? S.Countries[e.From] : null : w.Tag(x); int reg = e.Region >= 0 && e.Region < w.R ? e.Region : c.Capital;
        switch (t[0])
        {
            case "none": break;
            case "ind": { var x = c; int k = 1; if (t.Length > 3) { x = T(a)!; k = 2; } if (x != null && Enum.TryParse<Ind>(t[k], true, out var i)) w.Shift(x, i, (int)Num(t[k + 1]), cause); break; }
            case "money": { long v = Num(a) * Math.Max(1, c.LastMonth.Taxes / 30); c.Treasury += v; if (v > 0) c.Month.Aid += v; else c.Month.Other -= v; break; }       // days of tax income
            case "stock": { if (!Enum.TryParse<Good>(a, out var g)) break; long v = Num(b) * Math.Max(100, c.Need[(int)g]); bool eq = g >= Good.SmallArms; if (eq) v = Num(b) * 1000; if (v > 0) w.Produce(c.Id, c.Capital, g, eq ? v : v); else { long left = -v; foreach (int r in w.RegionsOf[c.Id]) { ref long q = ref w.Stock(r, g); long k = Math.Min(q, left); q -= k; left -= k; w.Lose(c.Id, g, k); if (left <= 0) break; } } break; }      // days of national use, pieces for equipment
            case "rel": if (T(a) is { } o1) w.Diplomacy.Remember(c.Id, o1.Id, "event", (int)Num(b), 2); break;
            case "relall": foreach (var x in S.Countries) if (x.Id != c.Id && x.Alive && (a == "all" || x.Ruling.ToString() == a)) w.Diplomacy.Remember(c.Id, x.Id, "event", (int)Num(b), 3); break;
            case "war": if (T(a) is { } foe && w.War.CanDeclare(c, foe, out var why) | why is "war.support" or "err.influence") { var goals = new List<WarGoal>(); if (b == "annex" || b == "puppet") goals.Add(new WarGoal { By = c.Id, Against = foe.Id, Kind = b }); else if (b != "") goals.Add(new WarGoal { By = c.Id, Against = foe.Id, Regions = b.Split(',').SelectMany(Regions).ToArray() }); w.War.Declare(c, foe, e.Event, goals, t.Length > 3 ? "@war." + t[3] : ""); } break;
            case "annex": if (T(a) is { } an) { foreach (var x in S.Regions.Where(r => r.Owner == an.Id).Select(r => r.Id).ToList()) w.War.Transfer(x, c.Id, true); if (an.Alive) w.War.Annexed(an); Absorb(c, an); } break;
            case "cede": if (T(b) is { } to) foreach (int r in a.Split(',').SelectMany(Regions)) { if (S.Regions[r].Owner != to.Id && (S.Regions[r].Owner == c.Id || t.Length > 3)) w.War.Transfer(r, to.Id, true); } break;
            case "occupy": if (T(b) is { } oc) foreach (int r in a.Split(',').SelectMany(Regions)) { if (S.Regions[r].Admin != c.Id && t.Length < 4) continue; foreach (int s2 in w.Map.Regions[r].Sectors) w.Land.SetControl(s2, oc.Id); w.War.ChangeAdmin(S.Regions[r], oc.Id, false); } w.RefreshRegions(); break;
            case "exile": if (T(a) is { } hs) w.War.GoIntoExile(c, hs.Id); break;
            case "puppet": if (T(a) is { } pu && pu != c) { pu.Overlord = c.Id; pu.Status = t.Length > 2 ? b : "puppet"; w.RefreshDiplomacy(); } break;
            case "free": { var x = a == "" ? c : T(a); if (x != null) { x.Overlord = -1; x.Status = "independent"; w.RefreshDiplomacy(); } break; }
            case "subject": if (T(a) is { } ov && ov != c) { c.Overlord = ov.Id; c.Status = b == "" ? "puppet" : b; w.RefreshDiplomacy(); } break;
            case "treaty": if (Enum.TryParse<TreatyKind>(a, out var tk) && T(b) is { } tp && tp != c && w.Diplomacy.Find(c.Id, tp.Id, tk) == null) { var q = w.Diplomacy.Sign(tk, c.Id, tp.Id, t.Length > 3 ? (int)Num(t[3]) : 1825); if (tk == TreatyKind.EconomicAid) q.Price = Math.Max(1, c.LastMonth.Taxes / 30 * (t.Length > 4 ? Num(t[4]) : 15) / 100); if (tk == TreatyKind.MilitaryAid) { q.Good = t.Length > 4 && Enum.TryParse<Good>(t[4], out var mg) ? mg : Good.SmallArms; q.Daily = t.Length > 5 ? Num(t[5]) * 1000 : 5000; } } break;
            case "endtreaty": if (Enum.TryParse<TreatyKind>(a, out var ek) && T(b) is { } ep) { foreach (var q in S.Treaties) if (q.Active && q.Kind == ek && (q.A == c.Id && q.B == ep.Id || q.B == c.Id && q.A == ep.Id)) w.Diplomacy.End(q, "event"); w.RefreshDiplomacy(); } break;
            case "alliance": { var al = S.Alliances.Find(x => x.Active && x.Name == "@alliance." + a); if (al == null) al = w.Diplomacy.Found(c, "@alliance." + a, "defence"); else w.Diplomacy.Join(al, c.Id); foreach (var x in t.Skip(2)) if (w.Tag(x) is { Alive: true } m) w.Diplomacy.Join(al, m.Id); break; }
            case "join": if (T(a) is { } side) foreach (var x in S.Wars) if (x.End < 0 && (x.A.Members.Contains(side.Id) || x.D.Members.Contains(side.Id)) && !(x.A.Members.Contains(c.Id) || x.D.Members.Contains(c.Id))) { bool att = x.A.Members.Contains(side.Id); if ((att ? x.D.Members : x.A.Members).Any(m => w.Allied(m, c.Id))) continue; w.War.Enter(x, att, c.Id, "alliance"); w.Log("war", 3, new("log.joined", "$" + c.Tag, "$" + side.Tag), c.Id, -1, x.Id, side.Id); } break;
            case "peace": if (T(a) is { } pt && w.Diplomacy.CommonWar(c.Id, pt.Id) is { } wr) { var o = w.Diplomacy.Make("peace", c.Id, pt.Id); o.War = wr.Id; o.Terms = [new PeaceTerm { Kind = b == "" ? "white" : "cede", From = b == "" ? (short)-1 : pt.Id, To = b == "" ? (short)-1 : c.Id, Regions = b == "" ? [] : b.Split(',').SelectMany(Regions).Where(r => S.Regions[r].Owner == pt.Id).ToArray() }, new PeaceTerm { Kind = "white" }]; if (o.Terms[0].Kind == "cede" && o.Terms[0].Regions.Length == 0) o.Terms = [o.Terms[1]]; w.War.SignOffer(o); } break;
            case "ceasefire": if (T(a) is { } ct) w.War.Ceasefire(w.Diplomacy.CommonWar(c.Id, ct.Id), (int)Math.Max(30, Num(b))); break;
            case "flag": { var x = t.Length > 2 ? T(b) : c; if (x != null) x.Flags[a] = w.Hour; break; }
            case "unflag": { var x = t.Length > 2 ? T(b) : c; if (x != null) x.Flags.Remove(a); break; }
            case "gflag": S.Globals[a] = w.Hour; break;
            case "trigger": if (w.Content.EventById.TryGetValue(a, out var ev) && (b == "" ? c : T(b)) is { Alive: true } tc) Fire(ev, tc, c.Id); break;
            case "mod": if (Enum.TryParse<Mod>(a, out var md)) { c.Mods.Add(new TimedMod { Mod = md, Value = (int)Num(b), Until = w.Hour + Num(t[3]) * 24, Cause = cause }); w.RefreshMods(c); } break;
            case "dead": { var r = S.Regions[reg]; long n = Math.Min(r.Dependents / 10, Num(a)); r.Dependents -= n; c.CivilDead += n; break; }
            case "people": { var r = S.Regions[reg]; long n = Num(a); if (n > 0) { r.Refugees += n; S.Births += n; } else { n = Math.Min(-n, r.Refugees); r.Refugees -= n; r.IdleBasic += n * 45 / 100; r.Dependents += n - n * 45 / 100; } break; }
            case "damage": if (Enum.TryParse<Bld>(a, out var bd)) { var r = S.Regions[reg]; if (r.B[(int)bd] > 0) r.Dmg[(int)bd] = Math.Clamp(r.Dmg[(int)bd] + (int)Num(b), 0, 950); } break;
            case "region": { var r = S.Regions[reg]; int v = (int)Num(b); switch (a) { case "unrest": r.Unrest = Math.Clamp(r.Unrest + v, 0, 1000); break; case "loyalty": r.Loyalty = Math.Clamp(r.Loyalty + v, 0, 1000); break; case "resistance": r.Resistance = Math.Clamp(r.Resistance + v, 0, 1000); break; case "health": r.Health = Math.Clamp(r.Health + v, 0, 1000); break; case "development": r.Development = Math.Clamp(r.Development + v, 0, 1000); break; } break; }
            case "build": if (Enum.TryParse<Bld>(a, out var bb)) { var p = w.Economy.Start(c, reg, bb, false, out _); if (p != null) p.Work = p.Need * (int)Num(b) / 100; } break;
            case "gov": if (Enum.TryParse<GovType>(a, out var gt) && Enum.TryParse<Bloc>(b, out var bl)) w.Politics.SetRegime(c, gt, bl); break;
            case "party": if (Enum.TryParse<Bloc>(a, out var pb)) Politics.PoliticsSystem.Shift2(c.Parties, (int)pb, (int)Num(b)); break;
            case "law": if (w.Rules.LawIndex.TryGetValue(a, out int li)) { var l = c.Laws[(int)w.Rules.Laws[li].Kind]; l.Current = li; l.Pending = -1; l.ChangedAt = w.Hour; w.RefreshMods(c); } break;
            case "minister": { string name = string.Join(' ', t.Skip(3)).Replace('_', ' '); w.Politics.Install(c, new Minister { Name = name, Post = a, Bloc = c.Ruling, Trait = w.Rules.TraitIndex.ContainsKey(b) ? b : "", Skill = 620 }); break; }
            case "release": if (T(a) is { } rl) { foreach (int r in b.Split(',').SelectMany(Regions)) if (S.Regions[r].Owner == c.Id || t.Length > 3) w.War.Transfer(r, rl.Id, false); w.RefreshRegions(); if (w.RegionsOf[rl.Id].Count > 0) { bool fresh = !rl.Alive; rl.Alive = true; rl.Exile = false; rl.Collapsed = false; rl.Overlord = -1; rl.Status = "independent"; if (S.Regions[rl.Capital].Admin != rl.Id) rl.Capital = w.RegionsOf[rl.Id][0]; rl.HomeCapital = rl.Capital; if (rl.Gov == GovType.Exile) rl.Gov = GovType.Transitional; w.Politics.Restored(rl); if (fresh) { w.Score.Assign(rl); w.Log("war", 4, new("log.founded", "$" + rl.Tag, "#r" + rl.Capital), rl.Id, rl.Capital, -1, c.Id); } } w.RefreshDiplomacy(); } break;
            case "goal": if (T(a) is { } gg) c.Flags["claim." + gg.Tag] = w.Hour; break;
            case "mobilise": c.Mobilised = (int)Num(a); break;
            case "will": c.WarWill = Math.Clamp(c.WarWill + (int)Num(a), 0, 1000); break;
            case "tech": if (w.Rules.TechIndex.TryGetValue(a, out int ti) && c.Tech[ti] == 0) w.Research.Learn(c, ti); break;
            case "divisions": { int n = (int)Num(a); long need = n * 9000L; if (c.Recruits < need) w.Politics.Draft(c, need - c.Recruits); for (int i = 0; i < n; i++) w.Land.Raise(c, c.Templates[0].Id, reg, w.Commands.DivisionName(c)); break; }
            case "sys": System(a, c, e); break;
        }
    }
    /// <summary>What an annexed state had besides land: treasury, foreign trade and equipment of its laboratories.</summary>
    void Absorb(Country c, Country o) { if (o.Treasury > 0) { c.Treasury += o.Treasury; c.Month.Aid += o.Treasury; o.Treasury = 0; } c.Merchants += Math.Max(0, o.Merchants); o.Merchants = o.MerchantsBusy = 0; }
    void System(string act, Country c, ActiveEvent e)
    {
        var war = S.Wars.Find(x => x.Id == e.Region); switch (act)
        {
            case "call_yes": case "call_no": if (war != null && e.From >= 0) w.War.Answer(war, c, e.From, e.Event.EndsWith("attack"), act == "call_yes"); break;
            case "conference_auto": if (war != null) w.War.ConferenceOver(war); break;
            case "new_government": { int best = 0; for (int i = 1; i < c.Parties.Length; i++) if (i != (int)c.Ruling && (best == (int)c.Ruling || c.Parties[i] > c.Parties[best])) best = i; w.Politics.NewGovernment(c, (Bloc)best, "cause.new_government"); break; }
            case "early_election": c.NextElection = w.Hour + 24L * w.Val("election_campaign_days"); break;
            case "confidence": { int ch = c.I(Ind.Cohesion) / 2 + c.Parties[(int)c.Ruling] / 2; if (S.Rng.Politics.Next(1000) < ch) { w.Shift(c, Ind.Trust, 60, new("cause.confidence")); c.CrisisDays = 0; } else System("new_government", c, e); break; }
            case "purge": foreach (var m in c.Cabinet) if (m.Loyalty < 500) m.Loyalty += 150; w.Shift(c, Ind.Cohesion, 60, new("cause.purge")); w.Shift(c, Ind.Reputation, -40, new("cause.purge")); c.CrisisDays = 0; break;
            case "reforms": w.Shift(c, Ind.Trust, 120, new("cause.reforms")); c.CrisisDays = 0; break;
        }
    }

    // ---------------------------------------------------------------- validation of authored text
    public static string? Check(string s, bool effect, Func<string, bool> tag, Func<string, bool> area, Func<string, bool> ev, WorldRules rules)
    {
        foreach (var raw in effect ? [s] : s.Split(" | "))
        {
            var t = raw.TrimStart('!').Split(' ', StringSplitOptions.RemoveEmptyEntries); if (t.Length == 0) return "empty"; if (!(effect ? EffectWords : ConditionWords).Contains(t[0])) return "unknown word " + t[0]; bool Tag(int i) => t.Length > i && (t[i] is "THIS" or "FROM" || tag(t[i])); bool Areas(string x) => x.Split(',').All(area); int need = (effect, t[0]) switch { (_, "none") or (false, "war" or "peace" or "exile" or "overlord" or "subject" or "losing" or "port" or "human") or (true, "free" or "mobilise") => 1, (true, "mod") => 4, (true, "minister") => 4, (false, "date" or "days" or "industry" or "unrest" or "food" or "goods" or "energy" or "debt" or "threat" or "warcount" or "treasury" or "refugees" or "resistance" or "occupies" or "divisions" or "home") => 3, (false, "ind" or "rel" or "power" or "stock") => 4, (true, "occupy" or "ind" or "rel" or "relall" or "stock" or "cede" or "treaty" or "endtreaty" or "damage" or "region" or "build" or "gov" or "party" or "release") => 3, _ => 2 }; if (t.Length < need) return "too few words";
            switch (t[0])
            {
                case "tag": if (!t[1].Split(',').All(tag)) return "unknown state"; break; case "rel": case "power": case "exists": case "allied": case "neighbour": case "annex": case "puppet": case "goal": case "join": case "peace" when effect: case "war" when effect: case "ceasefire": case "exile" when effect: case "subject" when effect: if (!Tag(1)) return "unknown state " + t[1]; if (effect && t[0] is "war" or "peace" && t.Length > 2 && t[2] is not ("annex" or "puppet") && !Areas(t[2])) return "unknown area " + t[2]; break;
                case "owns": case "controls": if (!Areas(t[1])) return "unknown area " + t[1]; if (t.Length > 2 && !Tag(2)) return "unknown state"; break; case "occupy": case "cede": if (!Areas(t[1])) return "unknown area " + t[1]; if (!Tag(2)) return "unknown state " + t[2]; break; case "release": if (!Tag(1) || !Areas(t[2])) return "unknown state or area"; break;
                case "ind": if (!Enum.TryParse<Ind>(t.Length > 4 - (effect ? 1 : 0) ? t[2] : t[1], true, out _)) return "unknown indicator"; break; case "tech": if (!rules.TechIndex.ContainsKey(t[1])) return "unknown technology " + t[1]; break; case "law": if (!rules.LawIndex.ContainsKey(t[1])) return "unknown law " + t[1]; break; case "stock": if (!Enum.TryParse<Good>(t[1], out _)) return "unknown good " + t[1]; break; case "treaty": case "endtreaty": if (!Enum.TryParse<TreatyKind>(t[1], out _)) return "unknown treaty " + t[1]; if (!Tag(2)) return "unknown state " + t[2]; break; case "mod": if (!Enum.TryParse<Mod>(t[1], out _)) return "unknown modifier " + t[1]; break; case "damage": case "build": if (!Enum.TryParse<Bld>(t[1], out _)) return "unknown building " + t[1]; break; case "trigger": if (!ev(t[1])) return "unknown event " + t[1]; if (t.Length > 2 && !Tag(2)) return "unknown state"; break; case "gov" when effect: if (!Enum.TryParse<GovType>(t[1], out _) || !Enum.TryParse<Bloc>(t[2], out _)) return "unknown regime"; break; case "date": if (!DateTime.TryParseExact(t[2], "yyyy-MM-dd", null, 0, out _)) return "bad date"; break;
                case "season": if (!Enum.TryParse<Season>(t[1], true, out _)) return "unknown season"; break; case "weather": if (!Enum.TryParse<Weather>(t[1], out _)) return "unknown weather"; break; case "after": case "fired": if (!ev(t[1].Split(':')[0])) return "unknown event " + t[1]; break;
            }
        }
        return null;
    }
}
