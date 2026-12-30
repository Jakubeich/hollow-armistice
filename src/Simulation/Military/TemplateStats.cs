using HollowArmistice.Simulation.Geography;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Simulation.Military;

/// <summary>Values of a division pattern before national modifiers; also shown live by the division designer.</summary>
public sealed class TemplateStats
{
    public int Men, Pressure, Resistance, Speed = 99, Recon, TrainDays, Battalions, ArtPressure, ArmourPressure, Weight, Vehicles; public int Armour, Pierce; public int[] Eq = new int[8]; public long[] Supply = new long[4]; public long MunFight; public int[] Terrain = new int[10]; public long Work, Money; public bool Mobile, Landing, Alpine, Special; public int Medical, Engineers, Logistics, Signals; /* resistance while attacking; fire against aircraft; tanks that swim and reliability of the vehicles, permille */ public int Break, Flak, Swim, Reliability = 1000; /// <summary>Room the division takes in a battle; places of a terrain are counted for divisions of twenty.</summary>
    public int Width;
    public static readonly Good[] EqGoods = [Good.SmallArms, Good.Support, Good.Trucks, Good.Artillery, Good.AntiAir, Good.LightTanks, Good.MediumTanks, Good.HeavyTanks];
    public const int MaxLine = 25, MaxSupport = 5;

    public static int WidthOf(Bat b) => b switch { Bat.Artillery or Bat.LightHowitzer or Bat.MediumHowitzer or Bat.HeavyHowitzer => 3, Bat.AntiAir or Bat.Garrison or Bat.LightFlak or Bat.MediumFlak or Bat.HeavyFlak => 1, Bat.Recon or Bat.Engineer or Bat.Medical or Bat.Logistics or Bat.Signals => 0, _ => 2 };
    /// <summary>Foot, motorised and armoured battalions stand in regiments of their own.</summary>
    public static int GroupOf(Bat b) => b switch { Bat.LightArmour or Bat.MediumArmour or Bat.HeavyArmour or >= Bat.LightHunter and < Bat.Count => 2, Bat.Motorized or Bat.Mechanized or Bat.Cavalry => 1, _ => 0 };
    /// <summary>Regiments of five battalions needed for a pattern; a division has at most five.</summary>
    public static int Regiments(int[] line) { var n = new int[3]; for (int b = 0; b < line.Length; b++) n[GroupOf((Bat)b)] += line[b]; return (n[0] + 4) / 5 + (n[1] + 4) / 5 + (n[2] + 4) / 5; }
    /// <summary>Fit holds the values of the vehicles for every chassis and role (see BureauSystem.Fits); without it tanks are the standard ones.</summary>
    public static TemplateStats Of(Template t, WorldRules r, int[][]? fit = null)
    {
        var s = new TemplateStats(); long arm = 0, pierce = 0; int total = 0; var bal = r.Balance; int food = 0, fuel = 0, mun = 0, trucks = 0; long terr0 = 0, terr0r = 0; var terr = new long[10]; long press = 0, resist = 0, push = 0, heavy = 0, guns = 0, flak = 0, rel = 0, swim = 0; int tanks = 0;
        for (int b = 0; b < (int)Bat.Count; b++)
        {
            int n = t.Line[b] + t.Support[b]; if (n == 0) continue; var d = r.Battalions[b]; var (good, role) = BureauSystem.KindOf((Bat)b); var v = role < 0 || fit == null ? null : fit[((int)good - (int)Good.LightTanks) * 4 + role]; int V(Val k) => v == null ? 1000 : v[(int)k];
            long pr = (long)n * d.Pressure * V(Val.Soft), rs = (long)n * d.Resistance * V(Val.Defence); press += pr; resist += rs; push += (long)n * d.Resistance * V(Val.Break); flak += (long)n * d.Flak * V(Val.Flak); s.Men += n * d.Men; s.Recon += n * d.Recon; food += n * d.Supplies; fuel += n * d.Fuel * V(Val.Fuel) / 1000; mun += n * d.Munitions; total += n; if (t.Line[b] > 0) s.Speed = Math.Min(s.Speed, (d.Speed * V(Val.Speed) + 500) / 1000);
            arm += n * (long)d.Armour * d.Resistance * V(Val.Armour); pierce += n * (long)d.Pierce * d.Pressure * V(Val.Hard); s.TrainDays = Math.Max(s.TrainDays, d.TrainDays); s.Battalions += t.Line[b]; s.Width += t.Line[b] * WidthOf((Bat)b);
            if ((Bat)b == Bat.Artillery || role == BureauSystem.Howitzer) guns += pr; else if (role >= 0) heavy += pr; if (role >= 0) { tanks += n; rel += (long)n * V(Val.Reliability); swim += (long)n * (v == null ? 0 : v[(int)Val.Swim]); }
            foreach (var (k, q) in d.Equipment) s.Eq[(int)Enum.Parse<Good>(k) - (int)Good.SmallArms] += n * q;
            foreach (var (k, q) in d.TerrainMod) terr[(int)Enum.Parse<Terrain>(k)] += (long)q * n * d.Pressure; terr0 += (long)n * d.Pressure; terr0r += (long)n * d.Resistance;
        }
        if (total == 0) { s.Speed = 0; return s; }
        s.Pressure = (int)((press + 500) / 1000); s.Resistance = (int)((resist + 500) / 1000); s.Break = (int)((push + 500) / 1000); s.Flak = (int)(flak / 1000); s.ArtPressure = (int)((guns + 500) / 1000); s.ArmourPressure = (int)((heavy + 500) / 1000); if (tanks > 0) { s.Reliability = Math.Clamp((int)(rel / tanks), 300, 1600); s.Swim = (int)(swim / Math.Max(1, s.Battalions)); }
        s.Armour = (int)(arm / 100 / Math.Max(1, terr0r)); s.Pierce = (int)(pierce / 100 / Math.Max(1, terr0)); for (int i = 0; i < 10; i++) s.Terrain[i] = (int)(terr[i] / Math.Max(1, terr0));
        s.Medical = t.Support[(int)Bat.Medical] + t.Line[(int)Bat.Medical]; s.Engineers = t.Support[(int)Bat.Engineer]; s.Logistics = t.Support[(int)Bat.Logistics]; s.Signals = t.Support[(int)Bat.Signals]; trucks = s.Eq[2]; _ = trucks; int save = 1000 - Math.Min(3, s.Logistics) * 100;
        s.Supply[0] = food * (long)bal["supply_food"] / 22 * save / 1000; s.Supply[1] = mun * (long)bal["supply_munitions_idle"] / 20 * save / 1000; s.MunFight = mun * (long)bal["supply_munitions_fight"] / 20 * save / 1000; s.Supply[2] = (long)fuel * bal["supply_fuel_per_point"]; s.Supply[3] = (s.Eq[2] + s.Eq[3] + 4 * (s.Eq[5] + s.Eq[6] * 2 + s.Eq[7] * 3) * 1000 / s.Reliability) * (long)bal["supply_spares"] / 20;
        s.Vehicles = s.Eq[2] + s.Eq[5] + s.Eq[6] + s.Eq[7]; s.Mobile = s.Speed >= 8; s.Landing = t.Line[(int)Bat.Marine] * 2 >= s.Battalions; s.Alpine = t.Line[(int)Bat.Mountain] * 2 >= s.Battalions; s.Special = LandSystem.SpecialOf(t) * 2 >= s.Battalions; s.Weight = Math.Max(1, s.Men / 4000 + s.Vehicles / 60);
        for (int i = 0; i < 8; i++) { var p = r.Products.First(x => x.Good == EqGoods[i]); s.Work += (long)s.Eq[i] * p.Work; s.Money += (long)s.Eq[i] * r.Goods[(int)EqGoods[i]].Price; }
        return s;
    }
}
