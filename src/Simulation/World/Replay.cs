using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Simulation.World;

/// <summary>
/// A campaign can be played again from its start: the same settings and the same accepted commands at the same hours give the same world.
/// The save already holds everything needed, no separate recording is made.
/// </summary>
public static class Replay
{
    /// <summary>The world at the start of the recorded game with the recorded commands waiting on its tape.</summary>
    public static WorldSim Begin(WorldContent content, WorldState recorded)
    {
        var w = WorldFactory.Create(content, recorded.Settings.Scenario, Json.Clone(recorded.Settings)); w.Tape = new(recorded.History.Select(Json.Clone));
        // games from before control changes were recorded: whoever leads a state now has led it from the start
        if (recorded.History.All(k => k.Type != "control")) foreach (var c in recorded.Countries) if (c.HumanControlled) { var x = w.S.Countries[c.Id]; x.HumanControlled = true; x.Difficulty = c.Difficulty; }
        return w;
    }
    /// <summary>Hash of the world without the traces of refused and waiting commands, which a replay does not repeat.</summary>
    public static string Fingerprint(WorldState s)
    {
        var c = Json.Clone(s); c.History = []; c.LastSequence = []; c.Queue = []; c.Log.RemoveAll(l => l.Kind == "command"); return Json.Hash(c);
    }
    public static bool Verify(WorldContent content, WorldState recorded) { var w = Begin(content, recorded); while (w.Hour < recorded.Clock.Hour) w.Step(); w.FinishTape(); return Fingerprint(w.S) == Fingerprint(recorded); }
}
