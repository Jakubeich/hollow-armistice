namespace HollowArmistice.Simulation.Training;

// Authored shape of data/scenarios/lhota.json (snake_case in the file).
public sealed class TrainingScenarioDef
{
    public string ScenarioId = "", Title = "", TitleEn = "";
    public string StartDate = "1937-09-01";
    public int DurationDays = 5;
    public string SimulationMode = "";
    public int InitialTrust = 60;
    public List<TrainingNodeDef> Nodes = [];
    public List<TrainingConnectionDef> Connections = [];
    public TrainingConstructionDef Construction = new();
    public TrainingObjectivesDef Objectives = new();
    public TrainingPhaseTwoDef? PhaseTwo;
}
public sealed class TrainingNodeDef
{
    public string Id = "", Name = "", Type = "";
    public int X, Y, Stock, DailyDemand, LocalReserve;
    public string Terrain = "plains";
}
public sealed class TrainingConnectionDef
{
    public string Id = "", From = "", To = "";
    public int Capacity;
    public int[]? CapacityByDay;
    public string? Requires;
    public int FromDay = 1;
}
public sealed class TrainingConstructionDef { public int Crews = 1, DailyWork = 2, DetourCost = 4, InfirmaryCost = 4; }
public sealed class TrainingObjectivesDef
{
    public int MinimumTownShipments = 18;
    public decimal MinimumDailyMilitaryCoverage = 0.8m;
    public int TrustSuccess = 4, TrustFailure = -12;
}
public sealed class TrainingPhaseTwoDef
{
    public int LastDay = 10, StockArrival = 50, BridgeCapacity = 10;
    public int ReadyCohesion = 85, UnreadyCohesion = 55, InfirmaryReturnPercent = 20;
    public decimal PassCover = 1.4m;
    public int EnemyDailySupply = 8, EnemyStock = 16;
    public List<TrainingConnectionDef> ExtraConnections = [];
    public List<TrainingPathDef> Footpaths = [];
    public List<TrainingUnitDef> Units = [];
}
public sealed class TrainingPathDef { public string Id = "", From = "", To = ""; public bool Mountain; }
public sealed class TrainingUnitDef
{
    public string Id = "", Name = "", NameEn = "", Side = "player", Type = "infantry", Node = "";
    public int Men = 900, DailySupply = 3;
}
