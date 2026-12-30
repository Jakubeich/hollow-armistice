using HollowArmistice.Simulation.Congress;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Islands;

namespace HollowArmistice.Simulation.Autoplay;

/// <summary>Automatic players of the short scenarios. They use the same commands as a person.</summary>
public static class ShortBots
{
    /// <summary>careful: pairs with escorts on the lane without a known threat; together: all ships at once; bare: no escorts, one lane; idle: nothing.</summary>
    public static void Play(IslandsSim g, string plan)
    {
        while (!g.Finished)
        {
            if (plan != "idle") { var ready = g.S.Ships.Where(x => x.Place == ShipPlace.Home && x.ReadyAt <= g.Hour).Select(x => x.Id).ToList(); if (ready.Count > 0 && g.S.Delivered + g.S.Ships.Where(x => x.Place is ShipPlace.Port || x.Place == ShipPlace.Sea && !g.S.Convoys.Find(k => k.Id == x.Convoy)!.Back).Sum(x => x.Cargo) < g.Def.GoalPackages) Send(g, plan, ready); if (plan == "careful") Steer(g); }
            g.Step();
        }
    }
    static string Lane(IslandsSim g) => g.Def.Routes.OrderBy(r => g.EtaNew(r.Id, g.Hour) + (g.S.KnownHour >= 0 && g.S.KnownRoute == r.Id && g.Hour - g.S.KnownHour < 60 ? 14 : 0) - r.Fog / 200).First().Id;
    static void Send(IslandsSim g, string plan, List<int> ready)
    {
        string lane = plan == "careful" ? Lane(g) : "direct"; if (g.Hour + g.EtaNew(lane, g.Hour) + 12 + 34 > g.EndHour) return;
        if (plan == "together") { if (ready.Count >= g.Alive) g.Submit(new Command("Depart", ("ships", string.Join(",", ready)), ("route", lane), ("escorts", "1"))); return; }
        if (plan == "bare") { g.Submit(new Command("Depart", ("ships", string.Join(",", ready)), ("route", lane), ("escorts", "0"))); return; }
        int size = g.Hour == 0 ? 3 : Math.Min(3, ready.Count); int esc = Math.Min(g.S.FreeEscorts, g.Hour == 0 ? 2 : 2); g.Submit(new Command("Depart", ("ships", string.Join(",", ready.Take(size))), ("route", lane), ("escorts", $"{esc}")));
    }
    static void Steer(IslandsSim g)
    {
        foreach (var k in g.S.Convoys.Where(k => !k.InPort).ToList()) if (g.S.FreeEscorts > 0 && k.Escorts == 0) g.Submit(new Command("Escort", ("convoy", $"{k.Id}"), ("escorts", "1")));
        var busy = g.S.Convoys.Where(k => !k.InPort).OrderBy(k => k.Escorts).FirstOrDefault(); string route = busy?.Route ?? "direct"; string mission = g.S.AirCrews < 35 ? "rest" : busy != null ? "cover" : "recon"; if (g.S.AirMission != mission && !(g.S.AirMission == "rest" && g.S.AirCrews < 70) || g.S.AirRoute != route) g.Submit(new Command("Air", ("mission", mission), ("route", route)));
    }

    /// <summary>joint and concession aim at two different texts and win the delegations over first; hasty proposes at once and never talks.</summary>
    public static void Negotiate(CongressSim g, string plan)
    {
        int[] want = plan == "concession" ? [2, 1, 1, 3] : [1, 0, 1, 1];
        while (!g.Finished)
        {
            if (!g.S.Signed && plan != "idle") while (g.S.Points > 0) { string t = string.Join(",", want); if (plan == "hasty") { if (!g.Submit(new Command("Propose", ("terms", t))).Ok) break; continue; } if (g.S.Tension > 62) { g.Submit(new Command("Calm")); continue; } var worst = g.S.Parties.Where(p => p.AbsentUntil <= g.Day).OrderBy(p => g.Evaluate(p.Id, want)).FirstOrDefault(); if (worst == null) break; int v = g.Evaluate(worst.Id, want); if (v >= 0) { if (!g.Submit(new Command("Propose", ("terms", t))).Ok) break; if (g.S.Signed) break; continue; } if (v < -8 && worst.Concessions < 2 && g.S.Treasury >= g.Def.ConcessionCost + 5 && g.S.Points >= 2) { g.Submit(new Command("Concede", ("party", worst.Id))); continue; } if (!g.Submit(new Command("Talk", ("party", worst.Id))).Ok) break; }
            if (g.S.Signed) { string f = g.S.PortDay < 0 ? "port" : g.S.Area < 60 && g.S.Rail >= 11 ? "area" : "rail"; if (g.S.Focus != f) g.Submit(new Command("Focus", ("on", f))); if (g.S.Found > 0) g.Submit(new Command("Protest")); } g.Step();
        }
    }
}
