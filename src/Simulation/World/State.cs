using System.Text.Json.Serialization;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Simulation.World;

// Plain data only. Quantities are long thousandths ("milli"), shares are permille 0..1000, people are whole persons.
public enum Ind : byte { Trust, Stability, Cohesion, Mobilisation, WarSupport, Weariness, Influence, Reputation, Corruption, Reliability, Count }
public enum Weather : byte { Clear, Overcast, Rain, HeavyRain, Thunder, Snow, Frost, Heat, Mud, Fog, SeaStorm, Flood }

public sealed class IndChange { public long Hour; public int Delta; public Msg Cause = new(); }
public sealed class Indicator { public int Value = 500; public List<IndChange> Log = []; }

public sealed class RegionState
{
    public int Id; public short Admin, Owner; public long AdminSince;
    // every civilian is in exactly one of these accounts
    public long Dependents, Basic, Skilled, IdleBasic, IdleSkilled, Refugees; public long BirthRest;
    public int[] B = new int[(int)Bld.Count]; public int[] Dmg = new int[(int)Bld.Count];
    public int Unrest, Loyalty = 700, Resistance, Garrison;
    public int Food = 1000, Goods = 1000, Energy = 1000, Labour = 1000, Health = 800; public int Development;
    public Weather Weather; public int Temp, Wet, SnowCm; public int Forecast, ForecastSure;
    public long Farm; public long[] Deposit = new long[8]; public int Hydro; public int Interdiction, AirCover; public short AirSide = -1; public int LawlessDays;
    [JsonIgnore] public long Civilians => Dependents + Basic + Skilled + IdleBasic + IdleSkilled + Refugees;
    [JsonIgnore] public long Workforce => Basic + Skilled + IdleBasic + IdleSkilled;
    public int Eff(Bld b) => B[(int)b] * (1000 - Dmg[(int)b]);   // milli levels that work
}

public sealed class Minister { public int Id; public string Name = "", Post = "", Trait = "", Trait2 = ""; public Bloc Bloc; public int Skill = 500, Influence = 400, Loyalty = 700, Experience; public bool Fictional; public long Since; }
public sealed class Law { public int Current; public int Pending = -1; public long DoneAt; public long ChangedAt; }
public sealed class TimedMod { public Mod Mod; public int Value; public long Until; public Msg Cause = new(); }
public sealed class ResearchJob { public int Tech; public long Progress; public long Started; }
public sealed class Design { public int Id; public Good Good; public string Name = ""; public int[] Points = new int[6]; public int Attack = 1000, Protection = 1000, Mobility = 1000, Reliability = 1000, Range = 1000, Cost = 1000, FuelUse = 1000, Upkeep = 1000; public long Created; /* tanks and aircraft are made of modules */ public string Frame = ""; public int Role; public string[] Modules = []; public int Armour, Engine; public bool Retired; }
/// <summary>Tanks or aircraft of one role that a country really has: how many, their average values against the standard ones, and the missions they are equipped for. Newer missions count when at least a half of the park can fly them.</summary>
public sealed class Park { public long Have; public int[] V = []; public int Set, NextSet; public long NextMade; /* permille of the need of the troops */ public int Cover = 1000; }
public sealed class Template { public int Id; public string Name = ""; public int[] Line = new int[(int)Bat.Count]; public int[] Support = new int[(int)Bat.Count]; public bool Retired; }
public sealed class Commander { public int Id; public string Name = ""; public bool Fictional; public int Rank; public int Organisation = 3, Coordination = 3, Defence = 3, Mobile = 3, Logistics = 3, Planning = 3; public int Experience, Fatigue; public string Trait = ""; public Terrain Specialty; public string Branch = "land"; public int Level; public bool Marshal; /* battles fought in each terrain; enough of them make a specialist */ public int[] Fought = new int[10]; public List<int> Skilled = []; /* what the player let the commander learn, see Military.Talents */ public List<string> Talents = []; /* tactic the player wants the commander to prefer */ public string Tactic = ""; /* medals from the time the general led a division */ [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public List<Deed>? Citations; /* character and origin, see Military.Natures */ [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public List<string>? Natures; }
/// <summary>What a division has achieved; Medal is the kind of medal it got for it, or -1.</summary>
public sealed class Deed { public long Hour; public string Kind = ""; public int Place = -1; public int Medal = -1; [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public string? Plan; }
/// <summary>An army, or a group of armies under a field marshal (<see cref="Group"/>). Plans are carried out only while <see cref="Running"/>.</summary>
public sealed class Army { public int Id; public string Name = ""; public int Commander = -1, Parent = -1; public string Colour = "#00675F"; public int Level; public int Order; public int[] Targets = []; public bool Delegated; public bool Group, Running; /* 0 careful, 1 balanced, 2 aggressive */ public int Stance = 1; /* 0 loose, 1 balanced, 2 keep the line */ public int Tight = 1; /* 0 no, 1 always, 2 until trained */ public int Exercise; public string Badge = "star", Ability = ""; public long AbilityUntil; public List<BattlePlan> Plans = []; }
public enum PlanKind : byte { Front, Offensive, Spearhead, Fallback, Area, Invasion, Paradrop }
/// <summary>One order of a battle plan. From: the order an attack starts at; for landings and drops the region of departure.</summary>
public sealed class BattlePlan { public int Id; public PlanKind Kind; public short Against = -1; public int From = -1; public int[] Line = []; public int[] Regions = []; public bool Whole, Running; public int Guard = 63, Ready; public long Since; public string Note = ""; public bool Sent; /* name of the operation */ [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public string? Title; }
/// <summary>A production line of divisions: trains one after another and sends them to the chosen place.</summary>
public sealed class RecruitLine { public int Id, Template, Region, Army = -1; /* -1 = without end */ public int Count = 1, Parallel = 1; public int Priority = 1; public string Note = ""; }
/// <summary>Task forces under one admiral; they share the zones the fleet was sent to.</summary>
public sealed class Fleet { public int Id; public string Name = ""; public int Commander = -1; public int[] Zones = []; public string Colour = "#2F5D8A"; }

public sealed class Budget { public long Taxes, Trade, Aid, Army, Building, Research, Admin, Social, Interest, Production, Other; [JsonIgnore] public long Income => Taxes + Trade + Aid; [JsonIgnore] public long Spending => Army + Building + Research + Admin + Social + Interest + Production + Other; }
public sealed class MonthStat { public int Month; public long Population, Industry, Treasury, Debt, Divisions, Men, Dead, Steel, Food; public int Trust, Stability, Regions; }
public sealed class Contact { public int Div; public int Sector; public short Country; public int Strength; public long Hour; public byte Source; public int Confidence; }
/// <summary>A national goal. Three goals count in the evaluation, the others are secondary (<see cref="Aside"/>).</summary>
public sealed class Objective { public string Id = ""; public int Progress; public bool Done, Aside; public long DoneAt; public int Target; public string Arg = ""; }
public sealed class AiPlan { public string Goal = "develop"; public int Score; public long Since, Reviewed; public short Target = -1; public string Reason = ""; public List<LogEntry> Log = []; }

public sealed class Country
{
    public short Id; public string Tag = ""; public bool Alive, Exile, Collapsed; public short Host = -1, Overlord = -1; public string Status = "independent"; public bool HumanControlled;
    public GovType Gov; public Bloc Ruling; public int[] Parties = new int[(int)Bloc.Count]; public long NextElection = -1; public int ElectionYears;
    public int Capital, HomeCapital; public Indicator[] Ind = []; public List<Minister> Cabinet = []; public Law[] Laws = [];
    public long Treasury, Debt; public int TaxRate = 500, SocialRate = 500, ResearchRate = 500, UpkeepRate = 1000; public Budget Day = new(), Month = new(), LastMonth = new(); public long TreasuryRest;
    public byte[] Tech = []; public List<ResearchJob> Research = []; public int[] Quality = []; public List<Design> Designs = []; public int[] ActiveDesign = []; /* good * 8 + role */ public SortedDictionary<int, Park> Parks = []; public List<ShipDesign> ShipDesigns = []; /* design built by the yards for every class, 0 = standard */ public int[] ActiveShip = new int[(int)ShipClass.Count];
    public int[] Priority = [0, 1, 2, 3, 4, 5, 6]; public int CivilShare = 200; public int ReserveDays = 20;
    public List<Template> Templates = []; public List<Commander> Commanders = []; public List<Army> Armies = []; public List<RecruitLine> Recruiting = []; public List<Fleet> Fleets = [];
    /// <summary>Command power in thousandths; generals, promotions and special orders cost it.</summary>
    public long Command = 50000; public int Hired;
    // people who left the regional accounts
    public long Recruits, Active, Reserves, Wounded, Prisoners, Dead, CivilDead, Away; public long ManRest;
    public long Merchants, MerchantsBusy, MerchantsLost; public long TrainsBusy;
    public int LandExp, AirExp, NavalExp, DoctrineProgress; /* tenths of a point, spent on changes of division templates */ public int ArmyExp; public string Doctrine = ""; /* preferred battle tactic */ public string Tactic = ""; public string DoctrineNext = ""; public long DoctrineDone;
    public SortedDictionary<string, long> Flags = []; public List<TimedMod> Mods = []; public List<Objective> Goals = []; public string Difficulty = "normal";
    public List<Contact> Contacts = []; public AiPlan Plan = new(); public int Delegation; public int[] DelegationLimits = [500, 300, 300, 20, 500, 500];
    public List<MonthStat> Stats = []; public long Threat; public int CapitulationDays, CrisisDays, WarWill = 1000; public int Mobilised;
    public long[] Produced = new long[WorldRules.G], Consumed = new long[WorldRules.G], Imported = new long[WorldRules.G], Exported = new long[WorldRules.G], Lost = new long[WorldRules.G], Captured = new long[WorldRules.G], Need = new long[WorldRules.G];
    /// <summary>Production, use, imports, exports and losses of the last full month, five blocks of all goods; FlowMark holds the totals at its end.</summary>
    public long[] Flow = new long[WorldRules.G * 5], FlowMark = new long[WorldRules.G * 5];
    public int NextLocalId = 1; public long LastPromiseOffer = -1; public List<short> AccessFrom = [];
    public int I(Ind i) => Ind[(int)i].Value;
}

public sealed class Line { public int Id; public short Country; public int Region; public Bld Plant; public int Product; public int Experience = 350; public long Work, Done; public int Priority = 1; public bool Started; public string Blocked = ""; public long LastOutput; public int Staff, Power; public long SinceHour; public int ShipName; /* 0 = the design in use for the goods */ public int Design; }
public sealed class Project { public int Id; public short Country; public int Region; public Bld Building; public int Work, Need; public int Priority; public bool Paused, Repair; public long[] Paid = new long[3]; public long[] Total = new long[3]; public string Blocked = ""; public long Started; public int Crews = 1; }
public enum ShipState : byte { Moving, Waiting, Returning }
public sealed class Shipment
{
    public int Id; public short Country, Payer = -1; public Good Good; public long Amount; public Cat Cat; public int From, To; public int[] Path = []; public int Step; public long NextHour; public ShipState State; public int Promise = -1, Trade = -1; public long Sent; public long Ships, Trains; public string Why = ""; public int Delay;
}

public enum DivMode : byte { Hold, March, Rail, Attack, Embark, Sail, Land, Retreat, Training }
public sealed class Division
{
    public int Id; public short Country; public string Name = ""; public int Template; public int Sector; public long Men; public int[] Eq = new int[8]; /* thousandths of a point, 0..100000 */ public int Cohesion = 100000, Fatigue, Exp, Training = 700, Morale = 700, Condition = 1000;
    public long[] Store = new long[4]; public int Supply = 1000; public int[] Path = []; public int Progress, Need; public DivMode Mode; public int Army = -1, Operation = -1; public bool Manual; public int Entrench, Isolated; public long LastFight = -1000; public int Target = -1;
    public long RestMen; public long RestEq; public int TrainDays; public long BusyUntil; public short Expedition = -1; public string Note = ""; public int Reserved; public int Plan;
    /// <summary>Order of a battle plan the division belongs to, its place in it, support of a battle without advancing, exercise, and the recruiting line it came from.</summary>
    public int Order = -1, Post = -1; public bool Assist, Drill; public int Batch = -1;
    /// <summary>The officer at its head (how many there were before), his experience and what the division has achieved, see Military.OfficerSystem.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public int Officer; [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public int OfficerExp; [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public List<Deed>? Deeds;
}
public sealed class Battle
{
    public int Id; public int Sector; public long Start, End = -1; public List<int> Att = [], Def = []; public short Attacker, Defender; public long AttMen, DefMen, AttLoss, DefLoss, AttEq, DefEq; public int AttPeak, DefPeak; public string Winner = ""; public Weather Weather; public int Hours;
    public SortedDictionary<string, long> Factors = []; public string[] Causes = []; public short NewControl = -1; public int Operation = -1; public string[] AttNames = [], DefNames = []; public List<int> Curve = [];
    /// <summary>Tactics of both sides, hours since they were chosen and the phase of the next choice, see <see cref="Military.Tactics"/>. Days holds the past choices.</summary>
    public string AttTactic = "", DefTactic = "", Phase = "", PhaseNow = ""; public int TacticAt; public List<string> Days = [];
}
public enum AirMission : byte { Rest, Superiority, Defence, Recon, GroundSupport, EscortSea, NavalPatrol, Interdiction, Airlift, SupplyDrop, Transfer, Training, Escort, StrategicBombing, PortStrike, LogisticsStrike }
public sealed class AirWing { public int Id; public short Country; public string Name = ""; public Good Type; public int Planes, Max = 100, Ready, Crews; public int Exp = 300, Fatigue, Morale = 700; public int Base, Target = -1; public bool SeaTarget; public AirMission Mission; public int Lost; public long LastFlight; public int LastSorties; public string Limit = ""; public long ArriveAt; public int NextBase = -1; public bool Manual; public long RestLoss; /* chosen missions as bits, flown by need; order of refilling 0 none, 1 normal, 2 first */ public int Set, Refill = 1; /* kind of aircraft, see FrameDef.Role */ public int Role; }
public sealed class Ship { public int Id; public short Country; public string Name = ""; public ShipClass Class; public int Year; public int Hull = 1000, Exp = 300, Crew; public int Force = -1; public int Port = -1; public long RepairUntil; /* design the ship was built to, 0 = standard; Refit: the design it is being rebuilt to */ public int Design, Refit = -1; public long RefitWork, RefitNeed; }
/// <summary>Pattern of a ship: one module or an empty text for every slot of the hull.</summary>
public sealed class ShipDesign { public int Id; public ShipClass Class; public string Name = ""; public string[] Modules = []; public long Created; public bool Retired; }
public enum NavalMission : byte { Port, Patrol, Recon, Escort, Blockade, Raid, Transport, SupportLanding, Evacuate, Repair, Training, GuardPort, GuardStrait, Strike, Mines, Sweep }
public sealed class TaskForce { public int Id; public short Country; public string Name = ""; public int Commander = -1; public int Zone = -1, Port = -1; public NavalMission Mission; public int Target = -1; public int[] Path = []; public long NextHour; public int Fuel = 1000, Fatigue, Engage = 500; public bool Manual; public string Note = ""; public int[] Cargo = []; public int Phase; public int DropPort = -1; public int Fleet = -1; /* hull in permille that sends the ships home; 0 never */ public int Repair = 450; public bool Reinforce = true; public long Since; /* chosen home port, -1 the nearest */ public int Home = -1; }
public sealed class TroopConvoy { public int Id; public short Country; public int[] Divisions = []; public int[] Path = []; public int Step; public long NextHour; public int From, ToRegion = -1, ToSector = -1; public long Ships; public int Phase; public int Operation = -1; public string Note = ""; }
public sealed class NavalReport { public long Hour; public int Zone; public short A, B; public string[] LossA = [], LossB = []; public string Result = ""; public int ConvoysLost; public string[] Phases = []; }

public enum TreatyKind : byte { Trade, Transit, NonAggression, Guarantee, MilitaryAccess, PortAccess, AirAccess, IntelSharing, MilitaryAid, EconomicAid, Licence, Alliance, Embargo, Truce, Reconstruction, Demilitarised }
public sealed class Treaty { public int Id; public TreatyKind Kind; public short A, B; public long From, Until; public Good Good; public long Daily; public long Price; public Good PayGood; public long PayDaily; public long Delivered, Due, PayDelivered; public bool Active = true; public string End = ""; public int Tech = -1; public int[] Regions = []; public int Missed; }
public enum OfferState : byte { Open, Accepted, Rejected, Countered, Expired }
public sealed class Offer { public int Id; public string Kind = ""; public short From, To; public long Hour, Expires; public OfferState State; public Good Good; public long Daily, Price; public int Days = 365; public int Arg = -1; public int[] Regions = []; public int Score; public List<Msg> Reasons = []; public int Counter = -1; public int Previous = -1; public int War = -1; public PeaceTerm[] Terms = []; }
public sealed class RelMod { public string Kind = ""; public int Value; public int Decay; public long Hour; }
public sealed class Relation { public short A, B; public int Base; public List<RelMod> Mods = []; public int Value; public List<int> Broken = []; public int AdvanceDemand; }
public sealed class Alliance { public int Id; public string Name = ""; public short Leader; public List<short> Members = []; public long Founded; public string Purpose = ""; public bool Council; public int Share = 100; public bool Active = true; public int Project = -1; public SortedDictionary<string, int> Votes = []; public string VoteOn = ""; public long VoteUntil; public short Candidate = -1; }
public sealed class WarSide { public List<short> Members = []; public List<short> Out = []; }
public sealed class War
{
    public int Id; public string Name = ""; public string Cause = ""; public long Start, End = -1; public short Attacker, Defender; public WarSide A = new(), D = new(); public List<WarGoal> Goals = []; public SortedDictionary<string, long> Losses = []; public List<string> Called = []; public List<LogEntry> Log = []; public long Ceasefire = -1; public string Result = "";
}
public sealed class WarGoal { public short By, Against; public string Kind = "regions"; public int[] Regions = []; public string Name = ""; }
public sealed class PeaceTerm { public string Kind = ""; public short From = -1, To = -1; public int[] Regions = []; public long Amount; public int Days; public string Arg = ""; }
public sealed class PeaceDeal { public int Id; public int War; public long Hour; public List<PeaceTerm> Terms = []; public List<short> Signed = []; public List<string> Notes = []; public bool Partial; }

public enum PromiseState : byte { Proposed, Negotiating, Agreed, Fulfilled, Broken, Declined }
public sealed class PromiseVersion { public long Hour; public long Amount, Deadline; public string By = ""; public bool BothAgreed; }
public sealed class Promise
{
    public int Id; public short Country; public string Party = ""; public int PartyRef = -1; public string Kind = ""; public Good Good; public Bld Building; public int Region = -1; public long Amount, Done; public long Created, Deadline; public PromiseState State; public int Reward = 30, Penalty = 45; public long Funds; public List<PromiseVersion> Versions = []; public bool Rewarded; public long Deposit; public string Why = ""; public int Baseline; public long LastHour = -1; public string Batch = "";
}

/// <summary>Cmp compares the measured value with Value: ">=", ">", "<=", "<", "="; for yes/no conditions "=" and "!=". Empty means the usual one, see OperationSystem.Compare.
/// Hours is how long it has to hold without a break, Since the hour when it began to hold.</summary>
public sealed class Condition { public string Op = ""; public string Arg = ""; public int Value; public string Cmp = ""; public int Hours; public long Since = -1; }
/// <summary>What the numbers in Phase.Targets mean. Auto is a region for an air phase and a sector for every other one. Wings over a region fly over its whole air zone.</summary>
public enum PlaceKind : byte { Auto, Sector, Region, Sea }
public sealed class Phase { public string Name = ""; public string Kind = "advance"; public int[] Units = []; public int[] Targets = []; public List<Condition> Start = [], Abort = [], Retreat = []; public int State; public long StartedAt = -1, EndedAt = -1; public PlaceKind Place; /* hours in which at least one wing of an air phase carried out its mission */ public int Flown; }
public enum OpState : byte { Draft, Approved, Preparing, Waiting, Running, Paused, Done, Failed, Cancelled }
public sealed class Operation { public int Id; public short Country; public string Name = ""; public OpState State; public int Army = -1; public List<Phase> Phases = []; public int Current; public int Risk = 500; public List<LogEntry> Log = []; public int[] Reserve = []; public long Created; public Msg Blocked = new("op.ok"); public bool Ai; public long StartMen; public int TransportShare; public int[] Joint = []; public int Landing = -1; public long Deadline = -1; }

public sealed class LogEntry { public long Hour; public string Kind = ""; public int Level; public Msg Text = new(); public short Country = -1, Other = -1; public int Place = -1; public int Ref = -1; public int Count = 1; }
public sealed class ActiveEvent { public int Id; public string Event = ""; public short Country; public long Hour, Expires; public short From = -1; public int Region = -1; }
public sealed class Trade { public short Seller, Buyer; public Good Good; public long Daily; }
public sealed class Ledger { public long[] Initial = new long[WorldRules.G], Produced = new long[WorldRules.G], Consumed = new long[WorldRules.G], Lost = new long[WorldRules.G]; }
public sealed class SeaState { public int Storm; public Weather Weather; public SortedDictionary<int, int> Presence = []; public short Control = -1; public int ControlShare; public long Sunk; public SortedDictionary<int, int> Mines = []; }

public sealed class GameSettings { public string AiMode = "historical"; public string Difficulty = "normal"; public string Scenario = "1937"; public int EventPauseLevel = 3; public ulong Seed = 1937; public bool Fog = true; public string[] Tags = []; public string[] Mods = []; public bool Sandbox; }

public sealed class WorldState
{
    public int Format = 1; public GameSettings Settings = new(); public GameClock Clock = new(); public RngSet Rng = new(); public int NextId = 1;
    public short[] Owner = [], Control = []; public RegionState[] Regions = []; public long[] Stock = []; public SeaState[] Seas = []; public int[] EdgeDamage = [];
    /// <summary>Results of the current day that later steps read again; saved, so that a loaded game continues exactly like the original.</summary>
    public long[] Use = []; public SortedDictionary<int, List<Economy.LogisticsSystem.Shortage>> Shortages = []; public SortedDictionary<int, long> MissingMerchants = []; public SortedDictionary<int, SortedDictionary<int, long>> Requests = []; public SortedDictionary<int, int> AirCover = []; public int[][] Mods = []; public SortedDictionary<int, long> Memo = []; public long MemoDay = -1;
    /// <summary>Only in views sent to other players: estimated divisions, planes, warships and merchant ships of foreign states.</summary>
    public SortedDictionary<int, long[]>? Estimates;
    public Country[] Countries = []; public List<Line> Lines = []; public List<Project> Projects = []; public List<Shipment> Shipments = [];
    public List<Division> Divisions = []; public List<Battle> Battles = [], Reports = []; public List<AirWing> Wings = []; public List<Ship> Ships = []; public List<TaskForce> Forces = []; public List<NavalReport> NavalReports = []; public List<TroopConvoy> Convoys = []; public SortedDictionary<int, int> AirSupport = [];
    public List<Treaty> Treaties = []; public List<Offer> Offers = []; public List<Relation> Relations = []; public List<Alliance> Alliances = []; public List<War> Wars = []; public List<PeaceDeal> Peace = [];
    public List<Promise> Promises = []; public List<Operation> Operations = []; public List<ActiveEvent> Events = []; public SortedDictionary<string, long> Fired = []; public SortedDictionary<string, long> Globals = [];
    public List<LogEntry> Log = []; public List<Change> Changes = []; public Ledger Ledger = new(); public Dictionary<string, long> LastSequence = []; public List<Command> Queue = []; public List<Command> History = [];
    public int[][] Load = []; public long[] LostPeople = new long[2]; public long InitialPeople, Births, NaturalDeaths; public string Outcome = ""; public SortedDictionary<string, string> Final = []; public string FrontStart = ""; public SortedDictionary<long, string> FrontLog = []; public List<string> Border = []; public List<string> Faults = [];
}
