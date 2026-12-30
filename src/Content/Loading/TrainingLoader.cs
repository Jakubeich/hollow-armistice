using HollowArmistice.Simulation.Training;

namespace HollowArmistice.Content;

public static class TrainingLoader
{
    public static TrainingScenarioDef Load(DataFiles data, string rel = "scenarios/lhota.json")
    {
        var d = data.Load<TrainingScenarioDef>(rel);
        string f = "data/" + rel;
        void Bad(string field, string p) => throw new ContentException(f, field, p);
        var ids = new HashSet<string>();
        foreach (var n in d.Nodes) if (!ids.Add(n.Id)) Bad($"nodes/{n.Id}", "duplicitní id / duplicate id");
        foreach (var need in new[] { "brod", "lhota", "hradek", "sedlo", "stran", "pila" }) if (!ids.Contains(need)) Bad("nodes", $"chybí uzel / missing node {need}");
        var cids = new HashSet<string>();
        foreach (var c in d.Connections.Concat(d.PhaseTwo?.ExtraConnections ?? []))
        {
            if (!cids.Add(c.Id)) Bad($"connections/{c.Id}", "duplicitní id / duplicate id");
            if (!ids.Contains(c.From) || !ids.Contains(c.To)) Bad($"connections/{c.Id}", "odkaz na neexistující uzel / unknown node");
            if (c.Capacity < 0 || (c.CapacityByDay?.Any(x => x < 0) ?? false)) Bad($"connections/{c.Id}/capacity", "záporná kapacita / negative capacity");
            if (c.CapacityByDay != null && c.CapacityByDay.Length < d.DurationDays) Bad($"connections/{c.Id}/capacity_by_day", "méně dní než trvání / shorter than duration");
        }
        if (d.DurationDays < 1) Bad("duration_days", "musí být kladné / must be positive");
        if (d.Construction.DailyWork < 1) Bad("construction/daily_work", "musí být kladné / must be positive");
        if (d.Construction.DetourCost < 1) Bad("construction/detour_cost", "musí být kladné / must be positive");
        if (!DateTime.TryParseExact(d.StartDate, "yyyy-MM-dd", null, 0, out _)) Bad("start_date", "neplatné datum / invalid date");
        foreach (var p in d.PhaseTwo?.Footpaths ?? []) if (!ids.Contains(p.From) || !ids.Contains(p.To)) Bad($"phase_two/footpaths/{p.Id}", "neexistující uzel / unknown node");
        foreach (var u in d.PhaseTwo?.Units ?? []) if (!ids.Contains(u.Node)) Bad($"phase_two/units/{u.Id}", "neexistující uzel / unknown node");
        return d;
    }
}
