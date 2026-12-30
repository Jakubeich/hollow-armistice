using System;
using System.Globalization;
using System.Linq;
using Godot;
using HollowArmistice.Client.UI;
using HollowArmistice.Content;
using HollowArmistice.Simulation.Core;
using HollowArmistice.Simulation.Rules;
using HollowArmistice.Simulation.World;

namespace HollowArmistice.Client.World;

/// <summary>Names, numbers and pictures of campaign objects in the current language.</summary>
public static class Tx
{
    public static WorldSim W = null!;
    static WorldContent C => W.Content;
    public static string T(string k, params object[] a) => App.T(k, a);
    public static string T(Msg m) => WorldText.T(App.I.Loc, C, m);
    public static string Stored(string s) => s.StartsWith('@') ? WorldText.Arg(App.I.Loc, C, s) : s;
    public static string Name(int c) => (uint)c < W.N ? Name(W.S.Countries[c].Tag) : "–";
    public static string Name(string tag) => C.ByTag.TryGetValue(tag, out var d) ? App.En ? d.En : d.Cs : tag;
    public static CountryDef Def(int c) => C.ByTag[W.S.Countries[c].Tag];
    public static Color Colour(int c) => (uint)c < W.N && C.ByTag.TryGetValue(W.S.Countries[c].Tag, out var d) ? new Color(d.Colour) : new("B9B3A1");
    public static Texture2D Flag(int c) => (uint)c < W.N && C.ByTag.TryGetValue(W.S.Countries[c].Tag, out var d) ? Flags.Get(d.Flag) : Flags.Get("h:#fff");
    public static string Region(int r) => W.Map.RegionName(r, App.En);
    public static string Sector(int s) => W.Map.SectorName(s, App.En);
    /// <summary>Name of the air zone a region lies in.</summary>
    public static string Sky(int r) => W.Map.AirName(r, App.En);
    public static string Sea(int z) => W.Map.SeaName(z, App.En);
    public static string Good(Good g) => T("good." + g);
    public static string Bld(Bld b) => T("bld." + b);
    public static string Party(Country c, Bloc b) { var d = C.ByTag[c.Tag]; var p = App.En ? d.PartiesEn : d.PartiesCs; return p.TryGetValue(b.ToString(), out var n) ? n : T("bloc." + b); }
    public static string Commander(Country c, int id) => c.Commanders.Find(x => x.Id == id)?.Name ?? T("ui.vacant");

    // numbers
    static CultureInfo Cult => Words.Numbers;
    public static string N(long v) => v.ToString("#,0", Cult);
    public static string N1(double v) => v.ToString(Math.Abs(v) >= 100 ? "#,0" : "#,0.#", Cult);
    /// <summary>At most four characters and a unit, for narrow boxes: 950, 12,4k, 380k, 1,2M.</summary>
    public static string Short(long v) { long a = Math.Abs(v); return a >= 10_000_000 ? (v / 1e6).ToString("0", Cult) + "M" : a >= 1_000_000 ? (v / 1e6).ToString("0.0", Cult) + "M" : a >= 100_000 ? (v / 1000).ToString("0", Cult) + "k" : a >= 10_000 ? (v / 1e3).ToString("0.#", Cult) + "k" : N(v); }
    /// <summary>Goods and money are stored in thousandths.</summary>
    public static string Milli(long v) => N1(v / 1000.0);
    public static string Signed(long milli) => (milli > 0 ? "+" : "") + Milli(milli);
    public static string Pm(int permille) => (permille / 10.0).ToString("0", Cult) + " %";
    /// <summary>Unit prices are stored in thousands of the currency.</summary>
    public static string Price(long v) => N(v) + " " + App.T("ui.thousand");
    public static string People(long v) => v >= 1_000_000 ? (v / 1e6).ToString("0.0", Cult) + " " + T("ui.mil") : v >= 10_000 ? (v / 1000).ToString("#,0", Cult) + " " + T("ui.thousand") : N(v);
    public static string Date(long hour) => Date(W.S.Clock.At(hour));
    public static string Date(DateTime d) => App.En ? d.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : $"{d.Day}. {d.Month}. {d.Year}";
    public static string DateH(long hour) { var d = W.S.Clock.At(hour); return Date(d) + $" {d.Hour:00}:00"; }
    public static string Days(long hours) => T("ui.days", Math.Max(0, (hours + 23) / 24));

    public static string WeatherIcon(Weather w) => w switch { Weather.Clear or Weather.Heat => "sun", Weather.Overcast or Weather.Fog => "cloud", Weather.Rain or Weather.HeavyRain or Weather.Thunder or Weather.Flood => "rain", Weather.Snow or Weather.Frost => "snow", Weather.Mud => "mud", _ => "cloud" };
    public static string GoodIcon(Good g) => g switch
    {
        Simulation.Rules.Good.Food => "wheat", Simulation.Rules.Good.Coal or Simulation.Rules.Good.Iron or Simulation.Rules.Good.Copper or Simulation.Rules.Good.Aluminium => "mine", Simulation.Rules.Good.Steel or Simulation.Rules.Good.Components or Simulation.Rules.Good.SpareParts => "gear", Simulation.Rules.Good.Oil or Simulation.Rules.Good.Fuel or Simulation.Rules.Good.Rubber => "drop",
        Simulation.Rules.Good.Timber => "tree", Simulation.Rules.Good.Materials => "bridge", Simulation.Rules.Good.Consumer => "store", Simulation.Rules.Good.Uniforms => "soldier", Simulation.Rules.Good.Munitions => "bolt", Simulation.Rules.Good.SmallArms or Simulation.Rules.Good.Support => "sword", Simulation.Rules.Good.Trucks => "truck",
        Simulation.Rules.Good.Artillery or Simulation.Rules.Good.AntiAir => "target", Simulation.Rules.Good.LightTanks or Simulation.Rules.Good.MediumTanks or Simulation.Rules.Good.HeavyTanks => "tank", Simulation.Rules.Good.Trains => "train", _ => "plane",
    };
    public static string BldIcon(Bld b) => b switch
    {
        Simulation.Rules.Bld.Railway => "rail", Simulation.Rules.Bld.Road => "truck", Simulation.Rules.Bld.Port or Simulation.Rules.Bld.NavalBase => "anchor", Simulation.Rules.Bld.Shipyard => "ship", Simulation.Rules.Bld.Airfield or Simulation.Rules.Bld.AircraftPlant => "plane", Simulation.Rules.Bld.VehiclePlant => "tank", Simulation.Rules.Bld.Mine => "mine", Simulation.Rules.Bld.PowerPlant => "bolt",
        Simulation.Rules.Bld.Agriculture => "wheat", Simulation.Rules.Bld.Research or Simulation.Rules.Bld.University => "flask", Simulation.Rules.Bld.Hospital => "cross", Simulation.Rules.Bld.Warehouse or Simulation.Rules.Bld.LogisticsHub => "depot", Simulation.Rules.Bld.Fort or Simulation.Rules.Bld.CoastalFort or Simulation.Rules.Bld.AntiAirDefence => "fort", Simulation.Rules.Bld.Radar => "ear",
        Simulation.Rules.Bld.Barracks or Simulation.Rules.Bld.ArmyBase or Simulation.Rules.Bld.TrainingCentre => "soldier", Simulation.Rules.Bld.Bridge => "bridge", Simulation.Rules.Bld.ArmsFactory => "sword", _ => "factory",
    };
    public static Color Level(int permille) => permille >= 850 ? Ui.Good : permille >= 600 ? Ui.Gold : Ui.Bad;
    public static Color IndColour(Ind i, int v) => i is Ind.Corruption or Ind.Weariness ? Level(1000 - v) : v >= 500 ? Ui.Good : v >= 300 ? Ui.Gold : Ui.Bad;
}
