using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;
using Xunit;

namespace HollowArmistice.Tests;

public partial class PlanTests
{
    [Fact(DisplayName = "In a war with a distant enemy a computer government gathers troops at the border of a campaign prepared in advance")]
    public void PreparedBorder()
    {
        (int, string) AtBorder(bool prepare)
        {
            var w = New("FRA"); var c = w.Tag("GER")!; int pol = w.Tag("POL")!.Id; w.War.Declare(c, w.Tag("MEX")!, "test", []); if (prepare) c.Flags["prepare.POL"] = w.Hour; for (int h = 0; h < 24 * 30; h++) w.Step();
            Assert.True(w.AnyWar(c.Id)); string foes = string.Join("/", w.S.Countries.Where(e => w.AtWar(c.Id, e.Id)).Select(e => e.Tag));
            return (w.S.Divisions.Count(d => d.Country == c.Id && d.Sector >= 0 && w.Map.Links[d.Sector].Any(l => w.S.Control[l.To] == pol)), foes);
        }
        var (without, f1) = AtBorder(false); var (with, f2) = AtBorder(true); Assert.True(with > without + 3, $"{without} → {with} ({f1}, {f2})");
    }

    [Fact(DisplayName = "No screen asks the system for a language culture, which the exported game does not carry")]
    public void No_system_cultures()
    {
        string src = Path.GetFullPath(Path.Combine(HollowArmistice.Content.DataFiles.FindRoot(), "..", "src")); Assert.True(Directory.Exists(src), src);
        var bad = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")).Where(f => { var t = File.ReadAllText(f); return t.Contains("GetCultureInfo(") || t.Contains("new CultureInfo("); }).ToList();
        Assert.Empty(bad);
    }
}
