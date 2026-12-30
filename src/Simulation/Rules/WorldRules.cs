using HollowArmistice.Simulation.Geography;
namespace HollowArmistice.Simulation.Rules;

public enum Good : byte
{
    Food, Coal, Iron, Steel, Oil, Fuel, Aluminium, Copper, Rubber, Timber, Materials, Components, Consumer, SpareParts, Uniforms, Munitions,
    SmallArms, Support, Trucks, Artillery, AntiAir, LightTanks, MediumTanks, HeavyTanks, Fighters, Bombers, TransportPlanes, NavalPlanes, ReconPlanes, Trains,
    Count
}
public enum Bld : byte
{
    CivilFactory, Engineering, ArmsFactory, VehiclePlant, AircraftPlant, Shipyard, Steelworks, Refinery, Mine, PowerPlant, Agriculture,
    Research, University, Hospital, Barracks, Airfield, Port, Railway, Road, Warehouse, LogisticsHub, Fort, CoastalFort, AntiAirDefence, Radar, NavalBase, ArmyBase, TrainingCentre, Bridge,
    Count
}
public enum Mod : byte
{
    Production, ArmsOutput, Construction, Extraction, Farming, Energy, Research, Transport, SupplyUse, Fuel, TaxIncome, ConsumerNeed, Recruit, Training, Stability, Trust, WarSupport, Weariness, AdminCost, Corruption,
    LandPressure, LandResistance, Cohesion, Recovery, Speed, Entrench, Planning, ArmourPower, ArtilleryPower, AirCombat, AirSupport, AirRange, NavalCombat, SubCombat, AntiSub, Convoys, Detection, Intel, Medical, Repair, Resistance, Occupation, Diplomacy, Influence, SynthFuel, SynthRubber, FortBonus, WinterFight, Landing, AntiAirFire, FactoryLimit,
    Count
}
public enum ShipClass : byte { Destroyer, Escort, LightCruiser, HeavyCruiser, Battleship, Carrier, Submarine, Transport, Count }
public enum Bat : byte { Infantry, Motorized, Mechanized, Cavalry, Mountain, Marine, Airborne, LightArmour, MediumArmour, HeavyArmour, Recon, Engineer, Artillery, AntiAir, Medical, Logistics, Signals, Garrison, LightHunter, MediumHunter, HeavyHunter, LightHowitzer, MediumHowitzer, HeavyHowitzer, LightFlak, MediumFlak, HeavyFlak, Count }
public enum LawKind : byte { Conscription, Economy, Trade, WorkHours, Taxes, Spending, Rationing, Education, ResearchPolicy, Industry, Health, LocalGov, Occupation, Count }
public enum GovType : byte { Parliamentary, Presidential, ConstitutionalMonarchy, AbsoluteMonarchy, Authoritarian, Military, Communist, Fascist, Transitional, Exile }
public enum Bloc : byte { Democratic, Conservative, Socialist, Communist, Fascist, Agrarian, Count }
public enum Cat : byte { Food, Promise, Industry, Military, Humanitarian, Trade, Construction, Count }

public sealed class GoodDef { public string Id = ""; public int Weight = 1; public int Price; public string Icon = ""; public bool Equipment; }
public sealed class BuildingDef { public string Id = ""; public int Work, Max, Materials, Steel, Components, Workers, Energy, Upkeep; public string Group = ""; }
/// <summary>What a line makes. Amounts per finished unit are in thousandths of a unit; work in points.</summary>
public sealed class ProductDef
{
    public string Id = ""; public Good Good; public Bld Plant; public int Work; public Dictionary<string, int> Inputs = []; public string Tech = ""; public string Family = ""; public ShipClass? Ship; public int Year; public int Batch = 1;
}
public sealed class BattalionDef
{
    public string Id = ""; public int Men, Pressure, Resistance, Armour, Pierce, Speed, Width, Supplies, Fuel, Munitions, Recon, TrainDays, Tech, Flak; public bool Support; public Dictionary<string, int> Equipment = []; public Dictionary<string, int> TerrainMod = []; public string TechId = "";
}
public sealed class TechDef { public string Id = ""; public string Branch = ""; public int Year, Cost; public string[] Requires = []; public Dictionary<string, int> Mods = []; public string[] Unlocks = []; public int Quality; public string QualityOf = ""; }
public sealed class LawDef { public string Id = ""; public LawKind Kind; public int Level, Influence, Days, MinWarSupport; public bool War; public Dictionary<string, int> Mods = []; public Dictionary<string, int> Support = []; public string[] Governments = []; public int Money; }
public sealed class ShipDef { public ShipClass Class; public int Hull, Attack, Torpedo, AntiSub, AntiAir, Planes, Speed, Range, Crew, Fuel, Detection, Stealth, Steel, Work, Year; /* set only by modules */ public int Mines, Sweep; public ShipDef Copy() => (ShipDef)MemberwiseClone(); }
/// <summary>Equipment for a slot of a hull. Values are added to those of the hull; shares are permille of it.</summary>
public sealed class ModuleDef { public string Id = "", Kind = "", Icon = "", Tech = ""; public int Year, Attack, Torpedo, AntiSub, AntiAir, Planes, Speed, Detection, Stealth, Mines, Sweep, Work, HullShare, RangeShare, FuelShare, WorkShare; }
public sealed class SlotDef { public string Name = ""; public string[] Kinds = []; public string Std = "", Tech = ""; public bool Fixed, Optional; }
/// <summary>Slots of a class; Scale enlarges anti-aircraft guns with the size of the ship.</summary>
public sealed class HullDef { public ShipClass Class; public int Scale = 1000; public SlotDef[] Slots = []; }
public sealed class TraitDef { public string Id = ""; public string Post = ""; public Dictionary<string, int> Mods = []; }
public sealed class TerrainDef { public Terrain Id; public int Width, Cover, Speed, Attrition; }
public sealed class Balance
{
    public int BaseWork = 40, DaysToTrain = 90; public int FoodPerThousand = 100, ConsumerPerThousand = 10; public int WagesPerSoldier = 1; public int TaxPerWorker = 6;
    public Dictionary<string, int> Values = [];
    public int this[string k] => Values.TryGetValue(k, out int v) ? v : throw new KeyNotFoundException("balance.values." + k);
}

/// <summary>All authored rules, loaded and validated by the Content library.</summary>
public sealed class WorldRules
{
    public GoodDef[] Goods = []; public BuildingDef[] Buildings = []; public ProductDef[] Products = []; public BattalionDef[] Battalions = []; public TechDef[] Techs = []; public LawDef[] Laws = []; public ShipDef[] Ships = []; public ModuleDef[] Modules = []; public HullDef[] Hulls = []; public FrameDef[] Frames = []; public PartDef[] Parts = []; public TraitDef[] Traits = []; public TerrainDef[] Terrains = [];
    public Balance Balance = new();
    public Dictionary<string, int> TechIndex = [], LawIndex = [], ProductIndex = [], TraitIndex = [];
    public (int[] goods, int[] amounts)[] ProductInputs = [];
    public LawDef[][] LawsByKind = [];
    public const int G = (int)Good.Count;
    public static readonly string[] Branches = ["industry", "construction", "energy", "agriculture", "transport", "logistics", "medicine", "communication", "electronics", "land", "armour", "aviation", "naval", "recon", "organisation", "doctrine", "special"];
    public void Index()
    {
        for (int i = 0; i < Techs.Length; i++) TechIndex[Techs[i].Id] = i; for (int i = 0; i < Laws.Length; i++) LawIndex[Laws[i].Id] = i;
        for (int i = 0; i < Products.Length; i++) ProductIndex[Products[i].Id] = i; for (int i = 0; i < Traits.Length; i++) TraitIndex[Traits[i].Id] = i;
        ProductInputs = Products.Select(p => (p.Inputs.Keys.Select(k => (int)Enum.Parse<Good>(k, true)).ToArray(), p.Inputs.Values.ToArray())).ToArray();
        LawsByKind = Enumerable.Range(0, (int)LawKind.Count).Select(k => Laws.Where(l => (int)l.Kind == k).OrderBy(l => l.Level).ToArray()).ToArray();
    }
}
