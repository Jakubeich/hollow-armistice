using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Simulation.Congress;

public sealed class IssueDef { public string Id = ""; public string[] Options = []; }
public sealed class PartyDef { public string Id = ""; public int Trust, Threshold; public Dictionary<string, int[]> Values = []; }
public sealed class CongressDef
{
    public string Title = "", StartDate = ""; public int DurationDays, FollowDays, PointsPerDay, Treasury, ConcessionCost, PortWork, SuppliesGoal, Brigades, AreaGoal, PortOpenBy;
    public List<IssueDef> Issues = []; public List<PartyDef> Parties = [];
    public PartyDef Party(string id) => Parties.Find(p => p.Id == id)!; public int IssueIndex(string id) => Issues.FindIndex(i => i.Id == id);
}

public sealed class PartyState { public string Id = ""; public int Trust, Patience = 1000, Concessions, AbsentUntil = -1; public List<string> Known = []; public Reply? Last; }
public sealed class Reply { public string Party = ""; public long Hour; public bool Accept; public int[] Terms = []; public List<Msg> Reasons = []; public int[]? Counter; }
public sealed class FollowDay { public int Day, Port, Delivered, Brigades, Area, Tension; }
public sealed class CongressState
{
    public GameClock Clock = new(); public RngSet Rng = new(1947); public int Points, Treasury, Tension = 38; public List<PartyState> Parties = []; public List<Reply> Replies = []; public int[] Draft = [0, 0, 0, 0];
    public bool Signed; public int[] Terms = []; public long SignedAt = -1; public string Focus = "port"; public int PortWork, PortDay = -1, PortCapacity, Delivered, DeliveredToday, Rail = 9, Withdrawn, WithdrawTimer, Hidden, Found, Area = 20; public bool Conflict; public List<FollowDay> Follow = [];
    public int Score; public string Outcome = ""; public List<TrainingLogEntry> Log = []; public List<Command> Applied = []; public long LastSequence; public bool Finished; public bool? Success;
}

/// <summary>Twenty-one days of talks between four delegations and ninety days in which the signed text is really carried out.</summary>
public sealed class CongressSim : IScenarioSim
{
    public readonly CongressDef Def; public CongressState S;
    public string Kind => "congress"; public GameClock Clock => S.Clock; public bool Finished => S.Finished; public object StateObject => S;
    public CongressSim(CongressDef d) : this(d, new CongressState { Clock = new(DateTime.ParseExact(d.StartDate, "yyyy-MM-dd", null).AddHours(8)), Points = d.PointsPerDay, Treasury = d.Treasury })
    { foreach (var p in d.Parties) S.Parties.Add(new() { Id = p.Id, Trust = p.Trust }); Log(1, new("con.log.start"), "table"); }
    public CongressSim(CongressDef d, CongressState s) { Def = d; S = s; }
    public long Hour => S.Clock.Hour; public int Day => (int)((Hour + 8) / 24) + 1; public int FollowDay => S.Signed ? (int)((Hour - S.SignedAt) / 24) : 0;
    public PartyState Party(string id) => S.Parties.Find(p => p.Id == id)!; void Log(int l, Msg m, string f = "") => S.Log.Add(new() { Hour = Hour, Level = l, Text = m, Focus = f });
    int Opt(string issue) => S.Terms[Def.IssueIndex(issue)]; string OptId(string issue) => Def.Issues[Def.IssueIndex(issue)].Options[Opt(issue)];

    // ----------------------------------------------------------------- talks
    /// <summary>Sum of the party's interests; zero or more means it would sign.</summary>
    public int Evaluate(string party, int[] terms, List<Msg>? why = null)
    {
        var d = Def.Party(party); var p = Party(party); int sum = -d.Threshold; for (int i = 0; i < Def.Issues.Count; i++) { int v = d.Values[Def.Issues[i].Id][terms[i]]; sum += v; if (why != null && Math.Abs(v) >= 10) why.Add(new(v > 0 ? "con.why.likes" : "con.why.minds", "@con.opt." + Def.Issues[i].Options[terms[i]])); }
        int trust = (p.Trust - 500) / 20; sum += trust + p.Concessions * 10; if (why != null) { if (Math.Abs(trust) >= 3) why.Add(new(trust > 0 ? "con.why.trust" : "con.why.distrust")); if (p.Concessions > 0) why.Add(new("con.why.concession", p.Concessions)); } if (S.Tension > 70) { sum += party == "unie" ? 6 : -6; why?.Add(new("con.why.tension")); } return sum;
    }
    /// <summary>The smallest change that would win the party over, or the one that helps most.</summary>
    int[]? Counter(string party, int[] terms)
    {
        int now = Evaluate(party, terms), best = now; int[]? res = null; for (int i = 0; i < terms.Length; i++) for (int o = 0; o < Def.Issues[i].Options.Length; o++) { if (o == terms[i]) continue; var t = (int[])terms.Clone(); t[i] = o; int v = Evaluate(party, t); if (v > best) { best = v; res = t; } } return res;
    }
    Reply Ask(string party, int[] terms)
    {
        var why = new List<Msg>(); int v = Evaluate(party, terms, why); var p = Party(party); var r = new Reply { Party = party, Hour = Hour, Terms = (int[])terms.Clone(), Accept = v >= 0, Reasons = why.OrderBy(m => m.Key is "con.why.minds" or "con.why.distrust" or "con.why.tension" == (v < 0) ? 0 : 1).Take(4).ToList() };
        if (!r.Accept) { r.Counter = Counter(party, terms); p.Patience = Math.Max(0, p.Patience - 70 - Math.Min(80, -v)); if (p.Patience == 0) { p.AbsentUntil = Day + 3; p.Patience = 500; Log(3, new("con.log.left", "@con.party." + party), "party:" + party); } } p.Last = r; S.Replies.Add(r); return r;
    }
    public CommandResult Submit(Command c) { if (S.Finished) return CommandResult.Fail("lhota.err.finished"); string e = Run(c); if (e != "") return CommandResult.Fail(e); c.ExecuteAtHour = Hour; c.Sequence = ++S.LastSequence; S.Applied.Add(c); return CommandResult.Success(); }
    int[]? TermsOf(Command c) { var t = c.Ints("terms"); return t.Length == Def.Issues.Count && !t.Where((v, i) => v < 0 || v >= Def.Issues[i].Options.Length).Any() ? t : null; }
    string Run(Command c)
    {
        if (c.Type == "Focus") { if (c.Str("on") is not ("port" or "rail" or "area")) return "isl.err.value"; S.Focus = c.Str("on"); return ""; }
        if (S.Signed)
        {
            if (c.Type != "Protest") return "con.err.signed"; if (S.Found == 0) return "con.err.nothing_found"; if (S.Treasury < 5) return "con.err.money"; S.Treasury -= 5; S.Hidden = Math.Max(0, S.Hidden - S.Found); S.Withdrawn = Math.Min(Def.Brigades, S.Withdrawn + S.Found); Log(2, new("con.log.protest", S.Found), "area"); S.Found = 0; S.Tension += 3; return "";
        }
        if (c.Type == "Draft") { var t = TermsOf(c); if (t == null) return "isl.err.value"; S.Draft = t; return ""; }
        int cost = c.Type switch { "Probe" or "Talk" or "Propose" or "Ask" or "Calm" => 1, "Concede" or "Pressure" => 2, _ => -1 }; if (cost < 0) return "cmd.unknown"; if (S.Points < cost) return "con.err.points"; string id = c.Str("party"); if (c.Type is "Probe" or "Talk" or "Ask" or "Concede" or "Pressure") { if (!S.Parties.Any(p => p.Id == id)) return "isl.err.value"; if (Party(id).AbsentUntil > Day) return "con.err.absent"; }
        switch (c.Type)
        {
            case "Probe": { string issue = c.Str("issue"); if (Def.IssueIndex(issue) < 0) return "isl.err.value"; if (Party(id).Known.Contains(issue)) return "con.err.known"; Party(id).Known.Add(issue); Log(0, new("con.log.probe", "@con.party." + id, "@con.issue." + issue), "party:" + id); break; }
            case "Talk": { var p = Party(id); int gain = 12 + S.Rng.Politics.Next(14) + (p.Trust < 400 ? 6 : 0); p.Trust = Math.Min(900, p.Trust + gain); p.Patience = Math.Min(1000, p.Patience + 60); Log(0, new("con.log.talk", "@con.party." + id, gain / 10), "party:" + id); break; }
            case "Concede": { var p = Party(id); if (p.Concessions >= 2) return "con.err.enough"; if (S.Treasury < Def.ConcessionCost) return "con.err.money"; S.Treasury -= Def.ConcessionCost; p.Concessions++; p.Trust = Math.Min(900, p.Trust + 30); Log(1, new("con.log.concede", "@con.party." + id, Def.ConcessionCost), "party:" + id); break; }
            case "Pressure": { var p = Party(id); p.Concessions = Math.Min(2, p.Concessions + 1); p.Trust = Math.Max(0, p.Trust - 110); S.Tension = Math.Min(100, S.Tension + 9); Party("unie").Trust += id == "unie" ? 0 : 10; Log(2, new("con.log.pressure", "@con.party." + id), "party:" + id); break; }
            case "Calm": { int v = 7 + S.Rng.Politics.Next(6); S.Tension = Math.Max(0, S.Tension - v); Log(1, new("con.log.calm", v), "area"); break; }
            case "Ask": { var t = TermsOf(c); if (t == null) return "isl.err.value"; var r = Ask(id, t); Log(1, new(r.Accept ? "con.log.would_sign" : "con.log.refuses", "@con.party." + id), "party:" + id); break; }
            case "Propose":
                {
                    var t = TermsOf(c); if (t == null) return "isl.err.value"; if (S.Parties.Any(p => p.AbsentUntil > Day)) return "con.err.absent"; S.Draft = t; var all = S.Parties.Select(p => Ask(p.Id, t)).ToList(); if (all.All(r => r.Accept)) Sign(t); else Log(2, new("con.log.rejected", all.Count(r => r.Accept), all.Count), "table"); break;
                }
        }
        S.Points -= cost; return "";
    }
    void Sign(int[] t) { S.Signed = true; S.Terms = (int[])t.Clone(); S.SignedAt = Hour; S.Tension = Math.Max(0, S.Tension - 25); Log(4, new("con.log.signed", Day), "table"); }

    // ----------------------------------------------------------------- one hour
    public void Step()
    {
        if (S.Finished) return; S.Clock.Hour++; if (S.Clock.HourOfDay != 8) { if (S.Signed && S.Clock.HourOfDay == 18 && FollowDay <= Def.FollowDays) Fulfil(); return; }
        foreach (var p in S.Parties) { p.Patience = Math.Min(1000, p.Patience + 15); if (p.AbsentUntil == Day) Log(1, new("con.log.back", "@con.party." + p.Id), "party:" + p.Id); }
        int push = S.Signed ? -1 - (S.Tension > 40 ? 1 : 0) + S.Hidden : (int)(Hour / 24) % 2 + 1; if (S.Rng.Politics.Next(100) < (S.Signed ? 7 : 16)) { int v = 6 + S.Rng.Politics.Next(9); push += v; Log(3, new("con.log.incident" + S.Rng.Politics.Next(3), v), "area"); } S.Tension = Math.Clamp(S.Tension + push, 0, 100);
        if (S.Tension >= 100) { S.Conflict = true; Log(4, new("con.log.war"), "area"); End(); return; }
        if (S.Signed) { if (FollowDay >= Def.FollowDays) End(); return; } S.Points = Def.PointsPerDay; if (Day > Def.DurationDays) { S.Points = 0; if (S.Tension >= 60) { S.Conflict = true; Log(4, new("con.log.war"), "area"); } else Log(4, new("con.log.truce"), "area"); End(); }
        else if (Day == Def.DurationDays - 4) Log(2, new("con.log.days_left", 5), "table");
    }
    /// <summary>One day of carrying out the agreement. Only work, trains and brigades that really move are counted.</summary>
    void Fulfil()
    {
        string port = OptId("port"), sup = OptId("supplies"), area = OptId("area"), watch = OptId("supervision"); bool frost = S.Clock.Now.Month is 12 or 1 or 2 && S.Rng.Weather.Next(100) < 25; int fd = FollowDay; int trust = (int)S.Parties.Average(p => p.Trust);
        if (S.PortDay < 0 && port != "closed") { int w = port switch { "national" => 2, "joint" => fd > 5 ? 3 : 0, _ => 3 } + (S.Focus == "port" ? 1 : 0) - (frost ? 1 : 0); S.PortWork += Math.Max(0, w); if (S.PortWork >= Def.PortWork) { S.PortDay = fd; S.PortCapacity = 6; Log(3, new("con.log.port_open", fd), "port"); } }
        else if (S.PortDay >= 0 && (fd - S.PortDay) % 3 == 0) S.PortCapacity = Math.Min(20, S.PortCapacity + 1);
        if (S.Focus == "rail" && fd % 4 == 0) S.Rail = Math.Min(16, S.Rail + 1); int want = sup switch { "quota" => 9, "market" => 5 + S.Rng.Misc.Next(10), "corridor" => fd > 10 && S.Withdrawn * 2 >= Def.Brigades ? 13 : 3, _ => 0 }; int rail = S.Rail - (frost ? 3 : 0) - (S.Hidden > 0 ? 1 : 0), overland = S.PortDay < 0 ? 3 : 0; S.DeliveredToday = Math.Max(0, Math.Min(want, Math.Min(rail, S.PortCapacity + overland))); S.Delivered += S.DeliveredToday;
        if (S.Withdrawn + S.Hidden < Def.Brigades && ++S.WithdrawTimer >= watch switch { "union" => 7, "staged" => 8, "mutual" => 8, _ => 9 })
        { S.WithdrawTimer = 0; int cheat = watch switch { "union" => 8, "staged" => 18, "mutual" => 28, _ => 50 } - (Party("kordie").Trust - 500) / 25; if (S.Rng.Politics.Next(100) < cheat) { S.Hidden++; if (S.Rng.Politics.Next(100) < watch switch { "union" => 95, "staged" => 70, "mutual" => 65, _ => 15 }) { S.Found++; Log(3, new("con.log.violation"), "area"); } } else { S.Withdrawn++; Log(1, new("con.log.brigade", S.Withdrawn, Def.Brigades), "area"); } }
        int target = area switch { "split" => 72, "joint_area" => trust >= 520 ? 92 : 64, "plebiscite" => 85, _ => 88 } - S.Hidden * 6; int speed = (area == "plebiscite" ? fd % 2 : 1) + (S.Focus == "area" ? 1 : 0); S.Area += Math.Clamp(target - S.Area, -2, speed);
        S.Follow.Add(new() { Day = fd, Port = S.PortCapacity, Delivered = S.DeliveredToday, Brigades = S.Withdrawn, Area = S.Area, Tension = S.Tension });
    }
    public List<(string id, int have, int need, bool ok)> Goals() => [("port", S.PortDay < 0 ? S.PortWork * 100 / Math.Max(1, Def.PortWork) : 100, 100, S.PortDay >= 0 && S.PortDay <= Def.PortOpenBy), ("supplies", S.Delivered, Def.SuppliesGoal, S.Delivered >= Def.SuppliesGoal), ("withdrawal", S.Withdrawn, Def.Brigades, S.Withdrawn >= Def.Brigades), ("area", S.Area, Def.AreaGoal, S.Area >= Def.AreaGoal)];
    void End()
    {
        S.Finished = true; var g = Goals(); int kept = g.Count(x => x.ok); S.Score = S.Signed ? g.Sum(x => Math.Min(25, x.have * 25 / x.need)) : 0; if (S.Conflict) S.Score /= 2;
        S.Success = S.Signed && !S.Conflict && kept >= 3; S.Outcome = S.Conflict ? "con.end.war" : !S.Signed ? "con.end.truce" : kept == 4 ? "con.end.full" : kept == 3 ? "con.end.good" : "con.end.paper"; Log(4, new(S.Outcome), "table");
    }
    public CongressSim Clone() => new(Def, Json.Clone(S));
}
