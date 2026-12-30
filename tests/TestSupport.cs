using HollowArmistice.Content;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Tests;

public static class T
{
    public static readonly DataFiles Data = new(DataFiles.FindRoot());
    public static string RepoRoot => Path.GetDirectoryName(Data.Root)!;
    public static TrainingScenarioDef Lhota() => TrainingLoader.Load(Data);

    /// <summary>Plays one plan day by day the way a player would, through commands only.</summary>
    public static TrainingSim PlayLhota(int buildDay, int[] militaryFirst, bool phaseTwo = false, string project = "detour")
    {
        var sim = new TrainingSim(Lhota(), phaseTwo);
        for (int day = 1; day <= 5; day++)
        {
            Assert.True(sim.Submit(new Command("SetPriority", ("first", militaryFirst.Contains(day) ? "sedlo" : "hradek"))).Ok);
            if (day == buildDay) Assert.True(sim.Submit(new Command("StartProject", ("project", project))).Ok);
            sim.RunDays(1);
        }
        return sim;
    }
}
