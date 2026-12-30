using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.LandCombat;

namespace HollowArmistice.Tests.Unit;

public class CoreTests
{
    [Fact]
    public void Fix_arithmetic_is_exact_and_large_values_do_not_overflow()
    {
        Assert.Equal(24, (40 * Fix.FromDecimal(0.75m) * Fix.FromDecimal(0.8m)).Trunc());
        Fix big = 5_000_000_000L; Assert.Equal((Fix)10_000_000_000L, big * 2); Assert.Equal((Fix)2_500_000_000L, big / 2);
        Assert.Equal((Fix)12, Fix.Sqrt(144)); Assert.Equal(-2, Fix.FromDecimal(-1.5m).Floor()); Assert.Equal(-1, Fix.FromDecimal(-1.5m).Trunc());
    }

    [Fact]
    public void Equal_groups_on_plain_lose_1_67_cohesion_in_first_hour()
    {
        var e = CombatMath.Effectiveness(1, 1, 1, 0);
        Assert.Equal(Fix.One, e);
        Assert.InRange(CombatMath.CohesionLoss(20 * e, 24 * e).ToDouble(), 1.6666, 1.6667);
        Assert.Equal(CombatMath.MaxCohesionLoss, CombatMath.CohesionLoss(1000, 1));
    }

    [Fact]
    public void Clock_handles_leap_years_and_daylight()
    {
        var c = new GameClock(new(1940, 2, 28)) { Hour = 24 }; Assert.Equal(new DateTime(1940, 2, 29), c.Now);
        c = new(new(1941, 2, 28)) { Hour = 24 }; Assert.Equal(new DateTime(1941, 3, 1), c.Now);
        Assert.InRange(GameClock.DaylightMinutes(50, 172), 940, 1000); Assert.InRange(GameClock.DaylightMinutes(50, 355), 450, 500);
        Assert.InRange(GameClock.DaylightMinutes(0, 100), 715, 725); Assert.True(GameClock.DaylightMinutes(-50, 355) > 900);
        Assert.Equal(Season.Summer, GameClock.SeasonAt(new(1940, 1, 1), true));
    }

    [Fact]
    public void Rng_state_is_resumable()
    {
        var a = new Rng(5); a.NextU64(); var b = new Rng { State = a.State };
        Assert.Equal(a.NextU64(), b.NextU64());
    }
}
