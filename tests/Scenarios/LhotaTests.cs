using System.Text.Json;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Tests.Scenarios;

/// <summary>T01. Expected values live only in the test folder.</summary>
public class LhotaTests
{
    public static IEnumerable<object[]> Cases() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(T.RepoRoot, "tests/Scenarios/LhotaCases.json"))).RootElement.EnumerateArray()
            .Select(e => new object[] { e.GetProperty("case").GetInt32(), e.GetRawText() });

    [Fact]
    public void Fourth_evening_without_detour_leaves_garrison_at_two_thirds()
    {
        var sim = new TrainingSim(T.Lhota());
        sim.RunDays(4);
        var d = sim.S.Days[3];
        Assert.Equal(2, d.MilitaryDelivered); Assert.Equal(2, d.ReserveUsed); Assert.Equal(0, d.ReserveAfter);
        Assert.Equal(67, (d.Coverage * 100).Round());
        Assert.Equal(28, d.StockAfter);
    }

    [Theory, MemberData(nameof(Cases))]
    public void Six_reference_plans(int number, string json)
    {
        var e = JsonDocument.Parse(json).RootElement;
        int[] A(string k) => e.TryGetProperty(k, out var p) ? p.EnumerateArray().Select(x => x.GetInt32()).ToArray() : [];
        int I(string k) => e.GetProperty(k).GetInt32();
        var s = T.PlayLhota(I("build_day"), A("military_first_days")).S;
        Assert.True(number > 0 && s.Finished);
        Assert.Equal((I("town"), I("garrison"), I("reserve"), I("stock"), I("trust")), (s.Delivered["hradek"], s.Delivered["sedlo"], s.Reserve, s.Stock, s.Trust));
        Assert.Equal(e.GetProperty("success").GetBoolean(), s.Success);
        if (A("coverage") is { Length: > 0 } c) Assert.Equal(c, s.Days.Select(d => (int)(d.Coverage * 100).Round()));
        if (A("stocks") is { Length: > 0 } st) Assert.Equal(st, s.Days.Select(d => d.StockAfter));
        if (A("reserves") is { Length: > 0 } r) Assert.Equal(r, s.Days.Select(d => d.ReserveAfter));
    }

    [Fact]
    public void Detour_started_on_day_one_opens_on_day_three_and_on_day_two_opens_on_day_four()
    {
        Assert.Equal([10, 10, 8, 8, 8], T.PlayLhota(1, []).S.Days.Select(d => d.TotalCapacity));
        Assert.Equal([10, 10, 6, 8, 8], T.PlayLhota(2, []).S.Days.Select(d => d.TotalCapacity));
    }

    [Fact]
    public void Duplicate_command_is_not_executed_twice_and_crew_is_exclusive()
    {
        var sim = new TrainingSim(T.Lhota());
        Assert.True(sim.Submit(new Command("StartProject", ("project", "detour")) { Sequence = 1 }).Ok);
        Assert.Equal("cmd.duplicate", sim.Submit(new Command("StartProject", ("project", "detour")) { Sequence = 1 }).Reason.Key);
        Assert.Equal("cmd.no_crew", sim.Submit(new Command("StartProject", ("project", "infirmary")) { Sequence = 2 }).Reason.Key);
    }

    [Fact]
    public void Preview_does_not_touch_live_state()
    {
        var sim = new TrainingSim(T.Lhota()); sim.RunDays(1);
        string h = Json.Hash(sim.S);
        var p = sim.Preview(2, new Command("SetPriority", ("first", "sedlo")));
        Assert.Equal(h, Json.Hash(sim.S)); Assert.Equal(3, p.S.Days.Count);
    }

    [Fact]
    public void Save_and_resume_equals_uninterrupted_run_in_phase_two()
    {
        var a = T.PlayLhota(1, [], phaseTwo: true); a.RunDays(1);
        for (int i = 0; i < 17; i++) a.Step();
        var b = new TrainingSim(a.Def, Json.Clone(a.S));
        a.RunDays(9); b.RunDays(9);
        Assert.True(a.S.Finished); Assert.Equal(Json.Hash(a.S), Json.Hash(b.S));
    }
}

public class LhotaWarTests
{
    static TrainingSim Run(bool ready, Action<TrainingSim>? orders = null)
    {
        var sim = ready ? T.PlayLhota(1, [], true) : T.PlayLhota(0, [], true);
        Assert.True(sim.S.PhaseTwo);
        orders?.Invoke(sim);
        sim.RunDays(5);
        return sim;
    }

    [Fact]
    public void Starting_cohesion_follows_from_the_first_five_days()
    {
        Assert.Equal((Fix)85, T.PlayLhota(1, [], true).Unit("sedlo_guard")!.Cohesion);
        Assert.Equal((Fix)55, T.PlayLhota(0, [], true).Unit("sedlo_guard")!.Cohesion);
    }

    [Fact]
    public void Passive_player_loses_the_pass_and_active_player_holds_it()
    {
        var passive = Run(false);
        Assert.False(passive.S.Success); Assert.Equal("enemy", passive.Owner("sedlo"));
        var active = Run(true, s =>
        {
            Assert.True(s.Submit(new Command("SetPriority", ("first", "sedlo"))).Ok);
            Assert.True(s.Submit(new Command("OrderUnit", ("unit", "hradek_guard"), ("order", "move"), ("target", "sedlo"))).Ok);
        });
        Assert.True(active.S.Success); Assert.NotEmpty(active.S.Battles);
        Assert.All(active.S.Battles, b => Assert.Equal(3, b.Causes.Count));
    }
}
