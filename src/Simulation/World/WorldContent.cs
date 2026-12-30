using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

public sealed class PersonDef { public string Name = ""; public string Post = ""; public string Trait = ""; public string Bloc = ""; public int Skill = 500; public string[] Natures = []; }
/// <summary>Everything about a state that does not depend on the start date.</summary>
public sealed class CountryDef
{
    public string Tag = "", Cs = "", En = "", CsAdj = "", EnAdj = "", Colour = "#888888", Flag = "", Names = "", Profile = "", CsFormal = "", EnFormal = "", Culture = ""; public string[] Cores = []; public Dictionary<string, string> PartiesCs = [], PartiesEn = []; public string[] StrengthsCs = [], StrengthsEn = [], ProblemsCs = [], ProblemsEn = [];
}
/// <summary>Starting situation of one state in one scenario.</summary>
public sealed class CountryStart
{
    public string Tag = "", Capital = "", Gov = "Authoritarian", Bloc = "Conservative", Overlord = "", Status = "independent", Host = "", Doctrine = ""; public bool Exile, Dormant; public int[] Parties = []; public string Election = ""; public int ElectionYears;
    public int Trust = 500, Stability = 500, WarSupport = 300, MobSupport = 300, Weariness, Corruption = 200, Reputation = 500; public long Treasury = -1, Debt = -1; public string[] Laws = []; public int TechYear = 1935; public string[] Techs = [];
    public int Divisions, Motorized, Armoured, Cavalry, Mountain, Garrisons, Marines; public int Quality = 500, Reserves; public int Fighters, Bombers, NavalPlanes, Transports, Recon; public int BB, CV, CA, CL, DD, SS, Escorts, Merchants;
    public PersonDef[] People = []; public PersonDef[] Generals = []; public string[] ShipNames = []; public string DifficultyHint = "normal"; public string[] Deploy = []; public double Industry = 1.0;
}
public sealed class TreatyStart { public string Kind = "", A = "", B = ""; public int Days = 3650; public string Good = ""; public int Daily; }
public sealed class AllianceStart { public string Id = "", Cs = "", En = "", Leader = "", Purpose = ""; public string[] Members = []; public bool Council; }
public sealed class WarStart { public string Id = "", Cause = ""; public string[] Attackers = [], Defenders = []; public string Date = ""; public string[] Goals = []; }
public sealed class RelationStart { public string A = "", B = ""; public int Value; }
public sealed class ScenarioDef
{
    public int Schema = 1; public string Id = "", Start = "", End = "1949-12-31", OwnerField = "37"; public CountryStart[] Countries = []; public TreatyStart[] Treaties = []; public AllianceStart[] Alliances = []; public WarStart[] Wars = []; public RelationStart[] Relations = []; public string[] Subset = []; public string[] Claims = [], Control = []; public string[] Recommended = []; public string Base = "";
}
public sealed class EventOption { public string Id = ""; public string[] Effects = []; public int Ai = 100; public string[] AiIf = []; public string[] When = []; }
public sealed class EventDef
{
    public string Id = "", Kind = "event", Picture = ""; public string[] Tags = []; public string[] When = []; public int Chance = 1000; public bool Once = true; public int Cooldown = 365; public string Mode = "any"; public EventOption[] Options = []; public string From = "", Until = ""; public bool Major; public int Days = 14; public bool Triggered; public string Pick = "";
}
public sealed class ObjectiveDef { public string Id = ""; public string[] Tags = []; public string Measure = ""; public int Target; public string Arg = ""; public string[] When = []; public bool Relative; public string Icon = ""; }
public sealed class NamePool { public string Id = ""; public string[] First = [], Last = []; }

/// <summary>National industry of the start: steel and refinery levels, share of water power, institutes, mix of factories, fortifications and naval bases.</summary>
public sealed class EconomyDef
{
    /// <summary>Order after a complete defeat: heir and patron of client states, areas or regions that pass to a winner, areas that stay with the new owner.</summary>
    public Dictionary<string, string> Heirs = [], Awards = [], AwardIf = [], Splits = []; public string[] Kept = [], Reclaim = [];
    public Dictionary<string, int> Steel = [], Refinery = [], Hydro = [], Food = [], Labs = [], Forts = [], CityForts = []; public Dictionary<string, Dictionary<string, double>> Mix = []; public Dictionary<string, string[]> Bases = [];
}

/// <summary>Immutable content of a loaded game: base data plus active modifications.</summary>
public sealed class WorldContent
{
    public MapDef Map = new(); public WorldRules Rules = new(); public CountryDef[] Countries = []; public Dictionary<string, CountryDef> ByTag = []; public Dictionary<string, ScenarioDef> Scenarios = []; public EventDef[] Events = []; public Dictionary<string, EventDef> EventById = []; public ObjectiveDef[] Objectives = []; public Dictionary<string, NamePool> Names = []; public string Fingerprint = ""; public Dictionary<string, string[]> Fleet = []; public EconomyDef Economy = new();
    public string[] ShipNames(string tag) => Fleet.TryGetValue(tag, out var n) ? n : [];
}
