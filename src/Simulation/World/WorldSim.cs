using System.Diagnostics;
using HollowArmistice.Simulation.AI;
using HollowArmistice.Simulation.Air;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Diplomacy;
using HollowArmistice.Simulation.Economy;
using HollowArmistice.Simulation.Events;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Military;
using HollowArmistice.Simulation.Navy;
using HollowArmistice.Simulation.Politics;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

/// <summary>
/// Host of the campaign: owns the state, derived indexes and the fixed order of systems in one hour (docs/RULES.md, 2).
/// Game rules live in the system classes, never here.
/// </summary>
public sealed class WorldSim : IScenarioSim
{
    public const int G = WorldRules.G, LoadDays = 48;
    public readonly WorldContent Content; public readonly MapDef Map; public readonly WorldRules Rules; public WorldState S;
    public string Kind => "world"; public GameClock Clock => S.Clock; public object StateObject => S;
    public bool Finished => false;
    public long Hour => S.Clock.Hour; public long Day => S.Clock.Hour / 24; public DateTime Now => S.Clock.Now;
    public int R => Map.Regions.Length; public int N => S.Countries.Length;

    // derived data, rebuilt after loading; never saved
    public List<Division>[] DivsAt = []; public Dictionary<int, Division> DivById = []; public int[][] Mods => S.Mods; public bool[] WarM = []; public bool[] PassM = []; public bool[] AllyM = [];
    public Dictionary<(int, int), Relation> RelIndex = []; public long[] Incoming = []; public Dictionary<int, AirWing> WingById = []; public Dictionary<int, TaskForce> ForceById = []; public Dictionary<int, Ship> ShipById = []; public List<int>[] RegionsOf = []; public Dictionary<string, short> TagId = []; public Dictionary<int, Battle> BattleAt = []; public Dictionary<int, Template>[] TemplateIndex = [];
    public Dictionary<string, int> Gates = []; public SortedDictionary<long, List<Shipment>> Due = []; public bool ControlChanged = true; public long MapVersion; public bool Previewing;
    public int[] DivCount = [];

    public readonly WeatherSystem Weather; public readonly EconomySystem Economy; public readonly LogisticsSystem Logistics; public readonly LandSystem Land; public readonly OfficerSystem Officers; public readonly AirSystem Air; public readonly NavySystem Navy; public readonly ShipyardSystem Yards; public readonly BureauSystem Bureau; public readonly PoliticsSystem Politics; public readonly PromiseSystem Promises; public readonly DiplomacySystem Diplomacy; public readonly WarSystem War; public readonly OperationSystem Ops; public readonly PlanSystem Plans; public readonly IntelSystem Intel; public readonly EventSystem Events; public readonly AiSystem Ai; public readonly CommandSystem Commands; public readonly ScoreSystem Score; public readonly ResearchSystem Research;
    public readonly Profiler Perf = new();

    public WorldSim(WorldContent content, WorldState state)
    {
        Content = content; Map = content.Map; Rules = content.Rules; S = state; BureauSystem.Upgrade(S);
        Weather = new(this); Economy = new(this); Logistics = new(this); Land = new(this); Air = new(this); Yards = new(this); Bureau = new(this); Navy = new(this); Politics = new(this); Promises = new(this); Diplomacy = new(this); War = new(this); Ops = new(this); Plans = new(this); Officers = new(this); Intel = new(this); Events = new(this); Ai = new(this); Commands = new(this); Score = new(this); Research = new(this);
        Rebuild();
    }
    public WorldSim Clone(bool preview = false) { Complete(); return new(Content, Json.Clone(S)) { Previewing = preview }; }

    public void Rebuild()
    {
        S.Divisions.Sort((a, b) => a.Id.CompareTo(b.Id));
        for (short i = 0; i < N; i++) TagId[S.Countries[i].Tag] = i;
        DivsAt = new List<Division>[Map.SectorCount]; for (int i = 0; i < DivsAt.Length; i++) DivsAt[i] = [];
        DivById = S.Divisions.ToDictionary(d => d.Id); foreach (var d in S.Divisions) if (d.Sector >= 0) DivsAt[d.Sector].Add(d);
        WingById = S.Wings.ToDictionary(w => w.Id); ShipById = S.Ships.ToDictionary(w => w.Id); ForceById = S.Forces.ToDictionary(w => w.Id); BattleAt = S.Battles.ToDictionary(b => b.Sector);
        RelIndex = S.Relations.ToDictionary(r => ((int)r.A, (int)r.B)); Incoming = new long[R * G]; Due = [];
        foreach (var s in S.Shipments) { if (s.State != ShipState.Returning) Incoming[s.To * G + (int)s.Good] += s.Amount; Schedule(s, true); }
        bool fresh = S.Mods.Length != N || S.Mods[0].Length != (int)Mod.Count; if (fresh) { S.Mods = new int[N][]; for (int i = 0; i < N; i++) S.Mods[i] = new int[(int)Mod.Count]; }
        TemplateIndex = S.Countries.Select(c => c.Templates.ToDictionary(t => t.Id)).ToArray(); Land.ClearCache(); Yards.Forget(); Bureau.Forget();
        if (Gates.Count == 0) foreach (var (k, x, y) in new[] { ("suez", 201.0, 30.5), ("panama", 88.9, 9.1), ("kiel", 178.6, 54.2), ("straits", 197.6, 41.1), ("sound", 181.1, 55.7), ("gibraltar", 163.2, 36.15) }) Gates[k] = Enumerable.Range(0, R).MinBy(r => MapDef.DistXY(Map.Regions[r].X, Map.Regions[r].Lat, x, y));
        if (S.FrontStart == "") S.FrontStart = Encode(S.Control);
        RefreshDiplomacy(); RefreshRegions(); if (fresh) for (int i = 0; i < N; i++) RefreshMods(S.Countries[i]);
    }

    public void RefreshRegions()
    {
        RegionsOf = new List<int>[N]; for (int i = 0; i < N; i++) RegionsOf[i] = []; foreach (var r in S.Regions) if (r.Admin >= 0) RegionsOf[r.Admin].Add(r.Id); MapVersion++;
    }
    /// <summary>War, passage and alliance matrices from the list of wars and treaties.</summary>
    public void RefreshDiplomacy()
    {
        WarM = new bool[N * N]; PassM = new bool[N * N]; AllyM = new bool[N * N];
        foreach (var w in S.Wars) if (w.End < 0 && (w.Ceasefire < 0 || w.Ceasefire < Hour)) foreach (var a in w.A.Members) foreach (var b in w.D.Members) if (a != b) WarM[a * N + b] = WarM[b * N + a] = true;
        void Pass(int a, int b) { PassM[a * N + b] = true; }
        for (int i = 0; i < N; i++) { PassM[i * N + i] = AllyM[i * N + i] = true; var c = S.Countries[i]; if (c.Overlord >= 0) { Pass(i, c.Overlord); Pass(c.Overlord, i); AllyM[i * N + c.Overlord] = AllyM[c.Overlord * N + i] = true; } if (c.Host >= 0) { Pass(i, c.Host); AllyM[i * N + c.Host] = AllyM[c.Host * N + i] = true; } }
        foreach (var t in S.Treaties) if (t.Active) { if (t.Kind == TreatyKind.MilitaryAccess) Pass(t.A, t.B); if (t.Kind == TreatyKind.Alliance) AllyM[t.A * N + t.B] = AllyM[t.B * N + t.A] = true; }
        foreach (var a in S.Alliances) if (a.Active) foreach (var x in a.Members) foreach (var y in a.Members) AllyM[x * N + y] = true;
        foreach (var w in S.Wars) if (w.End < 0) foreach (var side in new[] { w.A, w.D }) foreach (var x in side.Members) foreach (var y in side.Members) if (AllyM[x * N + y] || !WarM[x * N + y]) { Pass(x, y); }
        for (int k = 0; k < WarM.Length; k++) if (WarM[k]) PassM[k] = false;
        MapVersion++;
    }
    public void RefreshMods(Country c)
    {
        var m = Mods[c.Id]; Array.Clear(m);
        void Add(Dictionary<string, int> d, int f = 1000) { foreach (var (k, v) in d) m[(int)Enum.Parse<Mod>(k)] += v * f / 1000; }
        for (int i = 0; i < c.Tech.Length; i++) if (c.Tech[i] == 1 && !(c.DoctrineNext == Rules.Techs[i].Id && Hour < c.DoctrineDone)) Add(Rules.Techs[i].Mods);
        foreach (var l in c.Laws) if (l.Current >= 0) Add(Rules.Laws[l.Current].Mods);
        foreach (var p in c.Cabinet) { if (Rules.TraitIndex.TryGetValue(p.Trait, out int t)) Add(Rules.Traits[t].Mods, 500 + p.Skill); if (p.Trait2 != "" && Rules.TraitIndex.TryGetValue(p.Trait2, out t)) Add(Rules.Traits[t].Mods, 500); }
        foreach (var t in c.Mods) if (t.Until > Hour) m[(int)t.Mod] += t.Value;
        // every office gives a small bonus that follows the skill of the person holding it
        foreach (var p in c.Cabinet) { int q = (p.Skill - 500) * p.Loyalty / 1000; Mod? k = p.Post switch { "foreign" => Mod.Diplomacy, "defence" => Mod.Recovery, "finance" => Mod.TaxIncome, "industry" => Mod.Production, "transport" => Mod.Transport, "interior" => Mod.Stability, "agriculture" => Mod.Farming, "research" => Mod.Research, "staff" => Mod.Planning, "army" => Mod.LandPressure, "air" => Mod.AirCombat, "navy" => Mod.NavalCombat, _ => null }; if (k is { } kk) m[(int)kk] += q / 6; }
    }

    // ---------------------------------------------------------------- queries
    public int M(int c, Mod m) => c < 0 ? 0 : Mods[c][(int)m];
    public bool AtWar(int a, int b) => a >= 0 && b >= 0 && WarM[a * N + b];
    public bool Pass(int mover, int land) => mover >= 0 && land >= 0 && PassM[mover * N + land];
    public bool Allied(int a, int b) => a >= 0 && b >= 0 && AllyM[a * N + b];
    public bool AnyWar(int c) { for (int i = 0; i < N; i++) if (WarM[c * N + i]) return true; return false; }
    public ref long Stock(int region, Good g) => ref S.Stock[region * G + (int)g];
    public long National(int c, Good g) { long t = 0; foreach (int r in RegionsOf[c]) t += S.Stock[r * G + (int)g]; return t; }
    public Country Of(int id) => S.Countries[id];
    public Country? Tag(string t) => TagId.TryGetValue(t, out var i) ? S.Countries[i] : null;
    public int Id() => S.NextId++;
    /// <summary>A value computed at most once a day; kinds: 1 power, 2 national stock, 3 fuel reserve, 4 held by units.</summary>
    public long Memo(int kind, int c, int good, Func<long> f) { if (S.MemoDay != Day) { S.Memo.Clear(); S.MemoDay = Day; } int k = (kind * 1000 + c) * 100 + good; if (S.Memo.TryGetValue(k, out long v)) return v; return S.Memo[k] = f(); }
    /// <summary>Number of divisions, planes, warships or merchant ships (kind 0..3); in a filtered view the estimate that came with it.</summary>
    public long Forces(int c, int kind) => S.Estimates != null && S.Estimates.TryGetValue(c, out var e) ? e[kind] : kind switch { 0 => S.Divisions.Count(d => d.Country == c), 1 => S.Wings.Where(a => a.Country == c).Sum(a => a.Planes), 2 => S.Ships.Count(a => a.Country == c && a.Class != ShipClass.Transport), _ => S.Countries[c].Merchants * 10 };
    public int Val(string k) => Rules.Balance[k];
    public bool HasTech(Country c, string id) => id == "" || (Rules.TechIndex.TryGetValue(id, out int i) && c.Tech[i] == 1);
    public Relation Rel(int a, int b)
    {
        var k = (Math.Min(a, b), Math.Max(a, b)); if (RelIndex.TryGetValue(k, out var r)) return r;
        r = new Relation { A = (short)k.Item1, B = (short)k.Item2 }; S.Relations.Add(r); RelIndex[k] = r; return r;
    }
    public int Opinion(int a, int b) => a == b ? 1000 : RelIndex.TryGetValue((Math.Min(a, b), Math.Max(a, b)), out var r) ? r.Value : 0;

    // ---------------------------------------------------------------- goods: every change goes through the ledger
    public void Produce(int c, int region, Good g, long v) { if (v <= 0) return; Stock(region, g) += v; S.Ledger.Produced[(int)g] += v; if (c >= 0) S.Countries[c].Produced[(int)g] += v; }
    public long Consume(int c, int region, Good g, long want) { ref long s = ref Stock(region, g); long v = Math.Min(s, want); if (v <= 0) return 0; s -= v; S.Ledger.Consumed[(int)g] += v; if (c >= 0) S.Countries[c].Consumed[(int)g] += v; return v; }
    public void UseUp(int c, Good g, long v) { S.Ledger.Consumed[(int)g] += v; if (c >= 0) S.Countries[c].Consumed[(int)g] += v; }
    public void Lose(int c, Good g, long v) { if (v <= 0) return; S.Ledger.Lost[(int)g] += v; if (c >= 0) S.Countries[c].Lost[(int)g] += v; }

    // ---------------------------------------------------------------- records
    public void Log(string kind, int level, Msg text, int country = -1, int place = -1, int refId = -1, int other = -1)
    {
        if (Previewing) return;
        for (int i = S.Log.Count - 1; i >= 0 && i > S.Log.Count - 40; i--) { var o = S.Log[i]; if (o.Kind == kind && o.Country == country && o.Text.Key == text.Key && o.Place == place && Hour - o.Hour < 72 && level < 4) { o.Count++; o.Hour = Hour; o.Text = text; return; } }
        S.Log.Add(new LogEntry { Hour = Hour, Kind = kind, Level = level, Text = text, Country = (short)country, Place = place, Ref = refId, Other = (short)other }); if (S.Log.Count > 6000) TrimLog();
    }
    /// <summary>Old everyday messages disappear, turning points and the player's own decisions stay for the final evaluation.</summary>
    void TrimLog()
    {
        int left = 1500; S.Log.RemoveAll(x => { if (left <= 0 || x.Level >= 4 || x.Kind == "choice" && x.Country >= 0 && S.Countries[x.Country].HumanControlled) return false; left--; return true; });
    }
    public void Shift(Country c, Ind i, int delta, Msg cause)
    {
        if (delta == 0) return; var x = c.Ind[(int)i]; int old = x.Value; x.Value = Math.Clamp(old + delta, 0, 1000); int d = x.Value - old; if (d == 0) return;
        var last = x.Log.Count > 0 ? x.Log[^1] : null; if (last != null && last.Cause.Key == cause.Key && Hour - last.Hour < 24 * 14) { last.Delta += d; last.Hour = Hour; return; }
        x.Log.Add(new IndChange { Hour = Hour, Delta = d, Cause = cause }); if (x.Log.Count > 40) x.Log.RemoveAt(0);
    }
    /// <summary>A kept word raises reliability; above the neutral value every further one counts for less, so many small promises do not add up to a perfect name.</summary>
    public void KeptWord(Country c, int gain, Msg cause) { int now = c.I(Ind.Reliability); Shift(c, Ind.Reliability, now <= 500 ? gain : Math.Max(1, gain * (1000 - now) / 500), cause); }
    public void Schedule(Shipment s, bool loaded = false) { long h = Math.Max(s.NextHour, loaded ? Hour : Hour + 1); if (!Due.TryGetValue(h, out var l)) Due[h] = l = []; l.Add(s); }

    public void MoveDivision(Division d, int sector) { if (d.Sector >= 0) DivsAt[d.Sector].Remove(d); d.Sector = sector; if (sector >= 0) { var l = DivsAt[sector]; int i = l.Count; while (i > 0 && l[i - 1].Id > d.Id) i--; l.Insert(i, d); } }

    // ---------------------------------------------------------------- one hour
    public CommandResult Submit(Command c) => Commands.Submit(c);
    /// <summary>Recorded commands still to come when an old game is being replayed.</summary>
    public Queue<Command>? Tape;
    /// <summary>Applies the recorded commands that belong to the current hour.</summary>
    public void FinishTape() { while (Tape != null && Tape.TryPeek(out var k) && k.ExecuteAtHour <= Hour) { Tape.Dequeue(); Commands.Repeat(k); } }
    /// <summary>Gives a state to a player or back to the AI. Recorded like a command, because the course of the game depends on it.</summary>
    public void SetHuman(Country c, bool on, string difficulty = "")
    {
        Complete(); if (c.HumanControlled == on && (difficulty == "" || c.Difficulty == difficulty)) return; c.HumanControlled = on; if (difficulty != "") c.Difficulty = difficulty; if (!Previewing) S.History.Add(new Command { Type = "control", Player = "system", Country = c.Tag, ExecuteAtHour = Hour, Payload = { ["on"] = on ? "1" : "0", ["difficulty"] = difficulty } });
    }
    IEnumerator<bool>? hour; bool running;
    public bool Partial => hour != null;
    /// <summary>One hour, or the rest of an hour that was started by Advance.</summary>
    public void Step() { while (!Advance()) { } }
    /// <summary>Computes the next part of an hour and tells whether the hour is complete. The parts always run in the same order; a caller may only draw between them.</summary>
    public bool Advance()
    {
        hour ??= Parts(); running = true; bool more = false;
        try { more = hour.MoveNext(); } finally { running = false; if (!more) hour = null; }
        return !more;
    }
    /// <summary>Finishes an hour that is under way. Orders, saves and copies of the world only ever meet complete hours.</summary>
    public bool Complete() { if (hour == null || running) return false; Step(); return true; }
    IEnumerator<bool> Parts()
    {
        int h = S.Clock.HourOfDay; long t0 = Stopwatch.GetTimestamp();
        if (Tape != null) FinishTape(); Commands.RunQueue();
        if (h == 0) Logistics.NewDay();
        if (h % 6 == 0) Weather.Step();
        t0 = Perf.Mark("weather", t0);
        Logistics.MoveShipments(); Perf.Mark("shipments", t0); yield return true; t0 = Stopwatch.GetTimestamp();
        Ops.Step(); Plans.Step(); Land.Step(); t0 = Perf.Mark("land", t0); yield return true; t0 = Stopwatch.GetTimestamp();
        if (h % 6 == 3) Air.Step(); Perf.Mark("air", t0); yield return true; t0 = Stopwatch.GetTimestamp();
        Navy.Step(); Perf.Mark("navy", t0);
        for (int i = h; i < N; i += 24) { yield return true; foreach (var _ in DailyCountry(S.Countries[i])) yield return true; }
        yield return true; t0 = Stopwatch.GetTimestamp();
        if (h == 5) { War.Daily(); foreach (var _ in Diplomacy.Daily()) { Perf.Mark("diplomacy", t0); yield return true; t0 = Stopwatch.GetTimestamp(); } }
        if (h == 7) Events.Daily();
        Perf.Mark("diplomacy", t0); yield return true; t0 = Stopwatch.GetTimestamp();
        if (ControlChanged) { War.RefreshAdministration(); ControlChanged = false; }
        War.Capitals(); if (h % 6 == 4) { yield return true; t0 = Stopwatch.GetTimestamp(); Intel.Step(); } Perf.Mark("intel", t0);
        if (h % 6 == 5) for (int i = 0; i < N; i++) if (S.Countries[i].Alive && AnyWar(i)) { yield return true; t0 = Stopwatch.GetTimestamp(); Ai.Tactical(S.Countries[i]); Perf.Mark("intel", t0); }
        if (h == 23) { yield return true; Score.Daily(); yield return true; if (S.Clock.Hour / 24 % 7 == 6) { RecordFront(); yield return true; } if (CheckBalance) VerifyBalance(); }
        S.Clock.Hour++;
    }
    public bool CheckBalance = true;

    short[]? frontSeen;
    /// <summary>Weekly record of sectors that changed hands; the history map mode replays it.</summary>
    void RecordFront()
    {
        if (Previewing) return; if (frontSeen == null) { frontSeen = Decode(S.FrontStart); foreach (var (_, d) in S.FrontLog) foreach (var p in d.Split(' ')) { var q = p.Split(':'); frontSeen[int.Parse(q[0])] = short.Parse(q[1]); } }
        var sb = new System.Text.StringBuilder(); for (int i = 0; i < frontSeen.Length; i++) if (S.Control[i] != frontSeen[i]) { frontSeen[i] = S.Control[i]; if (sb.Length > 0) sb.Append(' '); sb.Append(i).Append(':').Append(S.Control[i]); } if (sb.Length > 0) S.FrontLog[Hour] = sb.ToString();
    }
    static short[] Decode(string s) => s.Split(' ').SelectMany(p => { var q = p.Split('x'); return Enumerable.Repeat(short.Parse(q[0]), int.Parse(q[1])); }).ToArray();
    static string Encode(short[] a) { var sb = new System.Text.StringBuilder(); for (int i = 0; i < a.Length;) { int j = i; while (j < a.Length && a[j] == a[i]) j++; if (i > 0) sb.Append(' '); sb.Append(a[i]).Append('x').Append(j - i); i = j; } return sb.ToString(); }
    /// <summary>Who held each sector at a given hour, to the week.</summary>
    public short[] FrontAt(long hour) { var a = Decode(S.FrontStart); foreach (var (h, d) in S.FrontLog) { if (h > hour) break; foreach (var p in d.Split(' ')) { var q = p.Split(':'); a[int.Parse(q[0])] = short.Parse(q[1]); } } return a; }

    IEnumerable<bool> DailyCountry(Country c)
    {
        if (!c.Alive) yield break; long t = Stopwatch.GetTimestamp(); RefreshMods(c);
        if (!c.Exile) { Economy.Daily(c); Bureau.Daily(c); t = Perf.Mark("economy", t); } else Economy.ExileDaily(c);
        Plans.Daily(c); Land.DailySupply(c); Perf.Mark("supply", t); yield return true; t = Stopwatch.GetTimestamp(); Logistics.Dispatch(c); Perf.Mark("logistics", t); yield return true; t = Stopwatch.GetTimestamp();
        Research.Daily(c); Politics.Daily(c); Promises.Daily(c); Perf.Mark("politics", t); yield return true; t = Stopwatch.GetTimestamp();
        Ai.Daily(c); Perf.Mark("ai", t);
    }

    /// <summary>initial + produced = stock + in transit + held by units + consumed + lost, for every good.</summary>
    public string? BalanceError()
    {
        var sum = new long[G]; for (int i = 0; i < S.Stock.Length; i++) sum[i % G] += S.Stock[i];
        foreach (var s in S.Shipments) if (s.State != ShipState.Returning) sum[(int)s.Good] += s.Amount;
        foreach (var d in S.Divisions) { for (int k = 0; k < 8; k++) sum[(int)Good.SmallArms + k] += d.Eq[k] * 1000L; sum[(int)Good.Food] += d.Store[0]; sum[(int)Good.Munitions] += d.Store[1]; sum[(int)Good.Fuel] += d.Store[2]; sum[(int)Good.SpareParts] += d.Store[3]; }
        foreach (var w in S.Wings) sum[(int)w.Type] += w.Planes * 1000L;
        foreach (var p in S.Projects) { sum[(int)Good.Materials] += p.Paid[0]; sum[(int)Good.Steel] += p.Paid[1]; sum[(int)Good.Components] += p.Paid[2]; }
        for (int g = 0; g < G; g++) { long want = S.Ledger.Initial[g] + S.Ledger.Produced[g] - S.Ledger.Consumed[g] - S.Ledger.Lost[g]; if (want != sum[g]) return $"{(Good)g}: expected {want}, found {sum[g]} at {Now:yyyy-MM-dd HH}h"; }
        for (int i = 0; i < S.Stock.Length; i++) if (S.Stock[i] < 0) return $"negative stock {(Good)(i % G)} in region {i / G} at {Now:yyyy-MM-dd HH}h";
        return null;
    }
    public string? PeopleError()
    {
        long t = 0; foreach (var r in S.Regions) { if (r.Dependents < 0 || r.Basic < 0 || r.Skilled < 0 || r.IdleBasic < 0 || r.IdleSkilled < 0 || r.Refugees < 0) return $"negative account in region {r.Id}"; t += r.Civilians; }
        foreach (var c in S.Countries) { if (c.Recruits < 0 || c.Reserves < 0 || c.Wounded < 0 || c.Prisoners < 0 || c.Active < 0) return $"negative military account {c.Tag} R{c.Recruits} A{c.Active} Z{c.Reserves} W{c.Wounded} P{c.Prisoners}"; t += c.Recruits + c.Active + c.Reserves + c.Wounded + c.Prisoners + c.Dead + c.CivilDead; }
        long want = S.InitialPeople + S.Births - S.NaturalDeaths; return want == t ? null : $"people: expected {want}, found {t}";
    }
    void VerifyBalance()
    {
        var e = BalanceError() ?? PeopleError(); if (e != null && S.Faults.Count < 50) S.Faults.Add(e);
    }
}

public sealed class Profiler
{
    public readonly SortedDictionary<string, long> Ticks = [];
    public long Mark(string k, long since) { long n = Stopwatch.GetTimestamp(); Ticks[k] = Ticks.GetValueOrDefault(k) + n - since; return n; }
    public double Ms(string k) => Ticks.GetValueOrDefault(k) * 1000.0 / Stopwatch.Frequency;
}
