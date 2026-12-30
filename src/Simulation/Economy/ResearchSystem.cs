using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Economy;

/// <summary>Research capacity comes from institutes, universities and money; early technology costs more.</summary>
public sealed class ResearchSystem(WorldSim w)
{
    WorldState S => w.S;
    public int Slots(Country c) { long ind = 0; foreach (int r in w.RegionsOf[c.Id]) ind += S.Regions[r].B[(int)Bld.Research] * 2 + S.Regions[r].B[(int)Bld.University]; return Math.Clamp(1 + (int)(ind / 4), 1, 6); }
    /// <summary>Points per day in thousandths.</summary>
    public long Capacity(Country c) { long p = 0; foreach (int i in w.RegionsOf[c.Id]) { var r = S.Regions[i]; int e = Math.Min(r.Energy, r.Labour); p += (r.Eff(Bld.Research) * 9L + r.Eff(Bld.University) * 4L) * e / 1000 / 10; } p += 600; return p * (1000 + w.M(c.Id, Mod.Research)) / 1000 * (400 + c.ResearchRate * 12 / 10) / 1000; }
    /// <summary>Cost grows by 15 % for every year ahead of time and falls when partners already know the technology.</summary>
    public long Cost(Country c, int tech)
    {
        var t = w.Rules.Techs[tech]; long k = t.Cost * 1000L; int ahead = Math.Max(0, t.Year - w.Now.Year); k = k * (100 + 15 * ahead + (ahead > 2 ? 25 * (ahead - 2) : 0)) / 100; if (c.Flags.ContainsKey("licence." + tech)) k = k * 40 / 100; int known = 0; foreach (var o in S.Countries) if (o.Alive && o.Tech.Length > tech && o.Tech[tech] == 1) known++; return k * (100 - Math.Min(35, known * 2)) / 100;
    }
    public string CanStart(Country c, int tech) { if ((uint)tech >= w.Rules.Techs.Length) return "research.unknown"; if (c.Tech[tech] == 1) return "research.known"; if (c.Research.Any(j => j.Tech == tech)) return "research.running"; if (!w.Rules.Techs[tech].Requires.All(r => w.HasTech(c, r))) return "research.requires"; if (c.Research.Count >= Slots(c)) return "research.slots"; return ""; }
    public int DaysLeft(Country c, ResearchJob j) { long per = Math.Max(1, Capacity(c) / Math.Max(1, Math.Min(Slots(c), c.Research.Count))); per = Math.Min(per, 2500); return (int)((Cost(c, j.Tech) - j.Progress + per - 1) / per); }
    public void Daily(Country c)
    {
        if (c.Research.Count == 0) return; long cap = Capacity(c); if (c.Exile) cap /= 4; int n = Math.Min(Slots(c), c.Research.Count); long each = Math.Min(2500, cap / Math.Max(1, n));
        for (int i = 0; i < c.Research.Count && i < n; i++) { var j = c.Research[i]; j.Progress += each; if (j.Progress < Cost(c, j.Tech)) continue; c.Research.RemoveAt(i--); n--; Learn(c, j.Tech); }
    }
    public void Learn(Country c, int tech) { c.Tech[tech] = 1; w.RefreshMods(c); var t = w.Rules.Techs[tech]; w.Log("research", 1, new("log.research", "@tech." + t.Id), c.Id, -1, tech); if (t.Branch == "doctrine" && c.DoctrineNext == "") { c.DoctrineNext = t.Id; c.DoctrineDone = w.Hour + 24 * 45; foreach (var d in S.Divisions) if (d.Country == c.Id) d.Training = Math.Max(300, d.Training - 80); } }
}
