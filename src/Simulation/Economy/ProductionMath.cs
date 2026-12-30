namespace HollowArmistice.Simulation.Economy;

/// <summary>Production line arithmetic from section 7.5 of the brief. Work and ratios are in thousandths, truncated.</summary>
public static class ProductionMath
{
    public const int StartExperience = 350, MaxExperience = 1000, DailyGain = 10, RelatedKeep = 850;
    /// <summary>DailyWork = BaseWork × Experience × min(WorkforceRatio, EnergyRatio); result in milli work points.</summary>
    public static long DailyWork(long baseWork, int experience, int workforce, int energy) => baseWork * experience * Math.Min(workforce, energy) / 1000;
    /// <summary>
    /// Adds work to the unit in progress. Materials are taken when a unit is started; without them no work is stored for later.
    /// start() must reserve the materials of n units and return how many it could really reserve.
    /// </summary>
    public static long Advance(ref long progress, ref bool started, long workMilli, long costMilli, Func<long, long> start)
    {
        long done = 0, work = workMilli;
        if (!started) { if (start(1) < 1) { progress = 0; return 0; } started = true; }
        if (progress + work < costMilli) { progress += work; return 0; }
        work -= costMilli - progress; done = 1; progress = 0; started = false;
        long full = work / costMilli;
        if (full > 0) { long got = start(full); done += got; work -= got * costMilli; if (got < full) return done; }
        if (work > 0 && start(1) == 1) { started = true; progress = work; }
        return done;
    }
    public static int Learn(int experience, int workedPermille) => Math.Min(MaxExperience, experience + DailyGain * workedPermille / 1000);
    public static int Retool(int experience, bool sameFamily) => sameFamily ? Math.Max(StartExperience, experience * RelatedKeep / 1000) : StartExperience;
}
