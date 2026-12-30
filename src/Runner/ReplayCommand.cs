using HollowArmistice.Content;
using HollowArmistice.Session;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Runner;

/// <summary>Plays a saved campaign again from its first hour and says whether it ends in the same world.</summary>
public static class ReplayCommand
{
    public static int Run(Args o)
    {
        string path = Path.GetFullPath(o.Positional.FirstOrDefault() ?? throw new ContentException("replay", "soubor", "chybí soubor uložené hry")); var content = WorldLoader.Load(new DataFiles(DataFiles.FindRoot())); var (h, st) = new SaveSystem(Path.GetDirectoryName(path)!).Load<WorldState>(Path.GetFileNameWithoutExtension(path));
        if (h.ContentHash != content.Fingerprint) Console.WriteLine("pozor: hra vznikla s jinými daty"); bool same = Replay.Verify(content, st); Console.WriteLine($"{h.Title} {h.Country} do {h.GameDate}, příkazů {st.History.Count}: {(same ? "shodné" : "LIŠÍ SE")}"); return same ? 0 : 1;
    }
}
