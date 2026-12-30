using HollowArmistice.Simulation.Core;

namespace HollowArmistice.Simulation.Training;

public sealed class TrainingShipment { public int Id; public string To = "", For = ""; public int Quantity; public string[] Path = []; public long DepartHour, ArriveHour; }

public sealed class TrainingProject { public string Id = ""; public int Work, Cost; public long StartedHour; }

public sealed class TrainingDay
{
    public int Day;
    public int BridgeCapacity, TotalCapacity, UsedCapacity;
    public string First = "";
    public int TownDelivered, MilitaryDelivered, ReserveUsed, ReserveAfter, StockAfter, MilitaryDemand, TownDemand;
    public Fix Coverage;
    public string? Built;
}

public enum UnitStance { Hold, Reserve, March, Attack, Retreat }

public sealed class TrainingUnit
{
    public string Id = "", Name = "", NameEn = "", Side = "", Type = "infantry";
    public string Node = "";
    public string? Target; public string? Edge; public Fix Progress;   // hours marched on the current edge
    public UnitStance Stance;
    public int Men, MaxMen, DailySupply;
    public int Wounded, Missing, Dead;
    public Fix Cohesion = 100, Fatigue, Supply = Fix.One, MenCarry, EquipmentState = Fix.One;
    public int OnHand;                       // shipments carried by the unit
    public long LastCombatHour = -1000, ReliefReadyHour = -1;
    public bool Active, Destroyed;
    public Msg Status = new("unit.holding");
}

public sealed class TrainingBattle
{
    public string Node = ""; public long Start; public long? End; public string AttackerSide = "";
    public List<string> Units = [];
    public Dictionary<string, Fix> StartCohesion = [];
    public Dictionary<string, int> StartMen = [];
    public Fix AttackerPressureSum, DefenderPressureSum, AttackerSupplySum, DefenderSupplySum; public int Hours;
    public string? Winner; public List<Msg> Causes = [];
}

public sealed class TrainingLogEntry { public long Hour; public int Level; public Msg Text = new(); public string Focus = ""; }

public sealed class TrainingState
{
    public string ScenarioId = "";
    public GameClock Clock = new();
    public RngSet Rng = new(1937);
    public int LastDay;
    public bool PhaseTwo;
    public int Stock, Reserve, Trust, NextId = 1;
    public string First = "hradek";
    public int StockpileTarget;
    public TrainingProject? Project;
    public List<string> Completed = [];          // built and active
    public List<string> WaitingForMorning = [];   // built, active from the next dawn
    public Dictionary<string, int> Delivered = [];
    public List<TrainingShipment> InTransit = [];
    public List<TrainingDay> Days = [];
    public TrainingDay Today = new();
    public bool TownPromiseResolved, TownPromiseKept, MilitaryReady = true, PhaseOneSuccess;
    public Dictionary<string, string> Control = [];
    public List<TrainingUnit> Units = [];
    public List<TrainingBattle> Battles = [];
    public int EnemyStock;
    public string EnemyPlan = "observe"; public Msg EnemyReason = new("lhota.enemy.waits");
    public long InfirmaryReadyHour = -1; public int Treated;
    public List<TrainingLogEntry> Log = [];
    public List<Change> Changes = [];
    public List<Command> Applied = [];
    public long LastSequence;
    public bool Finished; public bool? Success;
    public int Consumed, Arrived;                 // shipment balance check
}
