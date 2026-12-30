using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Simulation.LandCombat;

/// <summary>Pure formulas of the hourly land battle, shared by the training scenario and the campaign (docs/RULES.md, 4).</summary>
public static class CombatMath
{
    public static readonly Fix MaxCohesionLoss = 8;
    public static readonly Fix PersonnelLossPerCohesion = Fix.FromDecimal(0.0006m);
    public static readonly Fix EquipmentLossPerCohesion = Fix.FromDecimal(0.001m);
    public static readonly Fix RetreatCohesion = 20;
    public static readonly Fix RecoveryPerHour = 2;
    public const int HoursBeforeRecovery = 6;
    public const int ReliefHours = 2;
    public const int BaseWidthPlain = 4, BaseWidthPass = 2, MaxFlankBonus = 2;

    /// <summary>E = State * (0.4+0.6*Cohesion) * (0.5+0.5*Supply) * (1-0.4*Fatigue); inputs are 0..1.</summary>
    public static Fix Effectiveness(Fix state, Fix cohesion, Fix supply, Fix fatigue) =>
        state.Clamp01()
        * (Fix.Permille(400) + Fix.Permille(600) * cohesion.Clamp01())
        * (Fix.Half + Fix.Half * supply.Clamp01())
        * (Fix.One - Fix.Permille(400) * fatigue.Clamp01());

    public static Fix CohesionLoss(Fix enemyPressure, Fix ownResistance) =>
        Fix.Min(MaxCohesionLoss, 2 * enemyPressure / Fix.Max(Fix.One, ownResistance));

    public static int Width(int baseWidth, int extraApproaches) =>
        baseWidth + Math.Clamp(extraApproaches, 0, MaxFlankBonus);
}
