using HollowArmistice.Simulation.Congress;
using HollowArmistice.Simulation.Islands;

namespace HollowArmistice.Content;

public static class ScenarioLoader
{
    public static IslandsDef Islands(DataFiles data, string rel = "scenarios/islands.json")
    {
        var d = data.Load<IslandsDef>(rel); void Bad(string f, string p) => throw new ContentException("data/" + rel, f, p);
        if (d.Ships.Length < 1 || d.ShipCapacity < 1 || d.PortDaily < 1 || d.DurationDays < 1) Bad("ships/ship_capacity/port_daily/duration_days", "musí být kladné / must be positive"); if (d.Routes.Count == 0) Bad("routes", "chybí trasa / no route");
        foreach (var r in d.Routes) { if (r.Hours < 1) Bad($"routes/{r.Id}/hours", "musí být kladné / must be positive"); if (r.Fog is < 0 or > 1000) Bad($"routes/{r.Id}/fog", "0–1000"); if (r.Points.Length < 2 || r.Points.Any(p => p.Length != 2)) Bad($"routes/{r.Id}/points", "aspoň dva body [x, y] / at least two points"); }
        if (d.Routes.Select(r => r.Id).Distinct().Count() != d.Routes.Count) Bad("routes", "duplicitní id / duplicate id"); foreach (var (k, v) in d.Storm.Slow) { if (d.Route(k) == null) Bad($"storm/slow/{k}", "neznámá trasa / unknown route"); if (v is < 0 or > 950) Bad($"storm/slow/{k}", "0–950"); } if (d.Route(d.Raider.Route) == null) Bad("raider/route", "neznámá trasa / unknown route");
        if (!DateTime.TryParseExact(d.StartDate, "yyyy-MM-dd", null, 0, out _)) Bad("start_date", "neplatné datum / invalid date"); return d;
    }
    public static CongressDef Congress(DataFiles data, string rel = "scenarios/congress.json")
    {
        var d = data.Load<CongressDef>(rel); void Bad(string f, string p) => throw new ContentException("data/" + rel, f, p);
        foreach (var need in new[] { "port", "supplies", "area", "supervision" }) if (d.IssueIndex(need) < 0) Bad("issues", $"chybí bod / missing issue {need}"); foreach (var need in new[] { "primori", "kordie", "unie" }) if (d.Party(need) == null) Bad("parties", $"chybí strana / missing party {need}");
        foreach (var p in d.Parties) foreach (var i in d.Issues) if (!p.Values.TryGetValue(i.Id, out var v) || v.Length != i.Options.Length) Bad($"parties/{p.Id}/values/{i.Id}", "počet hodnot musí odpovídat možnostem / one value per option");
        if (d.DurationDays < 1 || d.FollowDays < 1 || d.PointsPerDay < 1 || d.PortWork < 1 || d.SuppliesGoal < 1 || d.Brigades < 1 || d.AreaGoal < 1) Bad("duration_days/follow_days/points_per_day/…", "musí být kladné / must be positive");
        if (!DateTime.TryParseExact(d.StartDate, "yyyy-MM-dd", null, 0, out _)) Bad("start_date", "neplatné datum / invalid date"); return d;
    }
}
