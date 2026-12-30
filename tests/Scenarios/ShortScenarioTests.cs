using HollowArmistice.Content;
using HollowArmistice.Simulation.Autoplay;
using HollowArmistice.Simulation.Congress;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Islands;

namespace HollowArmistice.Tests;

public class IslandsTests
{
    static IslandsSim New(ulong seed = 1) { var g = new IslandsSim(ScenarioLoader.Islands(T.Data)); g.S.Rng = new(seed); return g; }
    static Command Depart(string ships, string route, int escorts) => new("Depart", ("ships", ships), ("route", route), ("escorts", $"{escorts}"));
    [Fact(DisplayName = "Islands: the data keep the numbers of the assignment")]
    public void Numbers() { var d = ScenarioLoader.Islands(T.Data); Assert.Equal((14, 36, 4, 5, 4, 8), (d.DurationDays, d.GoalPackages, d.GoalShips, d.Ships.Length, d.ShipCapacity, d.PortDaily)); var g = New(); g.S.Raider.Hull = 0; g.Submit(Depart("0", "direct", 0)); while (g.S.Ships[0].Place != ShipPlace.Home || g.S.Ships[0].ReadyAt > g.Hour) g.Step(); Assert.InRange(g.Hour, 90, 100); }
    [Fact(DisplayName = "Islands: the quay never unloads more than eight packages a day and no package is lost")]
    public void Quay() { var g = New(); g.S.Raider.Hull = 0; g.Submit(Depart("0,1,2,3,4", "direct", 0)); for (int h = 0; h < 24 * 6; h++) g.Step(); Assert.All(g.S.Days, d => Assert.True(d.Unloaded <= 8)); Assert.Equal(20, g.S.Delivered); Assert.True(g.S.Days.Max(d => d.Waiting) >= 3); }
    [Fact(DisplayName = "Islands: careful play wins far more often than sailing without escorts")]
    public void Plans() { int Wins(string plan) { int n = 0; for (ulong s = 1; s <= 30; s++) { var g = New(s); ShortBots.Play(g, plan); if (g.S.Success == true) n++; } return n; } int careful = Wins("careful"), bare = Wins("bare"); Assert.True(careful >= 26, $"careful {careful}"); Assert.True(careful > bare + 3, $"{careful} / {bare}"); Assert.Equal(0, Wins("idle")); }
    [Fact(DisplayName = "Islands: storm slows a lane, rerouting and holding change the arrival")]
    public void Storm() { var g = New(); g.S.Raider.Hull = 0; for (int h = 0; h < 120; h++) g.Step(); g.Submit(Depart("0", "direct", 0)); g.Step(); var k = g.S.Convoys[0]; int before = g.Eta(k); Assert.True(before > 45, before.ToString()); Assert.True(g.Submit(new Command("Reroute", ("convoy", $"{k.Id}"), ("route", "north"))).Ok); Assert.True(g.Eta(k) < before); Assert.True(g.Submit(new Command("Hold", ("convoy", $"{k.Id}"), ("hours", "24"))).Ok); long p = k.Progress; for (int h = 0; h < 20; h++) g.Step(); Assert.Equal(p, k.Progress); }
    [Fact(DisplayName = "Islands: the raider hunts only where it saw something itself")]
    public void Hidden() { var a = New(5); var b = New(5); b.Submit(Depart("0,1,2,3,4", "north", 0)); for (int h = 0; h < 12; h++) { a.Step(); b.Step(); } Assert.Empty(b.S.Raider.SeenAt); Assert.Equal(a.S.Raider.Route, b.S.Raider.Route); Assert.Equal(a.S.Raider.Next, b.S.Raider.Next); }
    [Fact(DisplayName = "Islands: a saved game continues exactly the same")]
    public void Save() { var g = New(3); g.Submit(Depart("0,1", "south", 1)); for (int h = 0; h < 50; h++) g.Step(); var c = new IslandsSim(g.Def, Json.Clone(g.S)); for (int h = 0; h < 200; h++) { g.Step(); c.Step(); } Assert.Equal(Json.Hash(g.S), Json.Hash(c.S)); }
}

public class CongressTests
{
    static CongressSim New(ulong seed = 1) { var g = new CongressSim(ScenarioLoader.Congress(T.Data)); g.S.Rng = new(seed); return g; }
    [Fact(DisplayName = "Congress: 21 days, three delegations, four issues, 90 days of fulfilment")]
    public void Numbers() { var d = ScenarioLoader.Congress(T.Data); Assert.Equal((21, 3, 4, 90), (d.DurationDays, d.Parties.Count, d.Issues.Count, d.FollowDays)); Assert.Contains("joint", d.Issues[0].Options); Assert.Contains("concession", d.Issues[0].Options); }
    [Theory(DisplayName = "Congress: more than one agreement can be reached"), InlineData("joint"), InlineData("concession")]
    public void Ways(string plan) { int win = 0; for (ulong s = 1; s <= 20; s++) { var g = New(s); ShortBots.Negotiate(g, plan); Assert.True(g.S.Signed); if (g.S.Success == true) win++; } Assert.True(win >= 9, $"{win}"); }
    [Fact(DisplayName = "Congress: a proposal without preparation is refused with reasons and a counter-offer")]
    public void Refusal() { var g = New(); g.Submit(new Command("Propose", ("terms", "0,0,0,0"))); Assert.False(g.S.Signed); Assert.Equal(3, g.S.Replies.Count); var no = g.S.Replies.Where(r => !r.Accept).ToList(); Assert.NotEmpty(no); Assert.All(no, r => { Assert.NotEmpty(r.Reasons); Assert.NotNull(r.Counter); Assert.Equal(1, r.Counter!.Where((v, i) => v != r.Terms[i]).Count()); Assert.True(g.Evaluate(r.Party, r.Counter) > g.Evaluate(r.Party, r.Terms)); }); }
    [Fact(DisplayName = "Congress: without a deal the tension decides between truce and war")]
    public void NoDeal() { var calm = New(2); while (!calm.Finished) { if (calm.S.Tension > 35 && calm.S.Points > 0) calm.Submit(new Command("Calm")); calm.Step(); } Assert.False(calm.S.Conflict); Assert.Equal("con.end.truce", calm.S.Outcome); var idle = New(2); while (!idle.Finished) idle.Step(); Assert.True(idle.S.Conflict); Assert.False(idle.S.Success); }
    [Fact(DisplayName = "Congress: fulfilment counts only what was really delivered")]
    public void Counted() { var g = New(4); ShortBots.Negotiate(g, "joint"); Assert.Equal(g.S.Follow.Sum(f => f.Delivered), g.S.Delivered); Assert.Equal(90, g.S.Follow.Count); Assert.All(g.S.Follow, f => Assert.True(f.Delivered <= 16)); }
}
