namespace HollowArmistice.Simulation.Rules;

/// <summary>What a tank or an aircraft can do. Values of a chassis and of its modules are added up; see data/rules/frames.json and parts.json.</summary>
public enum Val : byte { Soft, Hard, Armour, Break, Defence, Flak, Swim, Speed, Reliability, Fuel, Cost, Range, AirAttack, AirDefence, Agility, Ground, Naval, Bombing, Scout, Cargo, Night, Weight, Thrust, Count }

/// <summary>A module of a tank or an aircraft. Add is in tenths (reliability in permille), Share in permille of the sum.</summary>
public sealed class PartDef { public string Id = "", Kind = "", Icon = "", Tech = ""; public int Year, Size; public Dictionary<string, int> Add = [], Share = []; public string[] Missions = [], Frames = []; }

/// <summary>A chassis of a tank or an airframe with its slots. Fits are the standard sets of modules: one for an airframe, one for every role of a tank.</summary>
public sealed class FrameDef
{
    public string Id = "", Tech = ""; public Good Good; public bool Plane; /* role of the aircraft; a tank takes its role from the design */ public int Role; public int Engines = 1, Gun, Armour, Engine;
    public Dictionary<string, int> Base = []; public SlotDef[] Slots = []; public string[][] Fits = []; public string[] Missions = [];
}
