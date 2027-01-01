using System;
using Godot;
using HollowArmistice.Simulation.Rules;

namespace HollowArmistice.Client.UI;

/// <summary>Pictures of goods, buildings, weapons, ships, round emblems and portraits. All of them are renders of original 3D models, see tools/models.</summary>
public static class Art
{
    public static Texture2D Of(Good g, int size = 24) => Renders.Get($"goods/{g}.webp", size);
    public static Texture2D Of(Bld b, int size = 24) => Renders.Get($"buildings/{b}.webp", size);

    // ------------------------------------------------------------- weapons
    public static string WeaponOf(Good g) => g switch { Good.SmallArms => "rifle", Good.Trucks => "truck", Good.Artillery => "gun", Good.AntiAir => "flak", Good.LightTanks => "light", Good.MediumTanks => "medium", Good.HeavyTanks => "heavy", Good.Fighters => "fighter", Good.Bombers => "bomber", Good.TransportPlanes => "transport", Good.NavalPlanes => "naval", Good.ReconPlanes => "recon", Good.Trains => "train", _ => "" };
    /// <summary>Wide picture of a weapon, or the ordinary picture of the goods.</summary>
    public static Texture2D Wide(Good g, int height = 40) => WeaponOf(g) is { Length: > 0 } k ? Weapon(k, height) : Of(g, height);
    public static Texture2D Weapon(string k, int height) => Renders.Get($"weapons/{k}.webp", height);
    /// <summary>Model of an airframe: the same names for the wide pictures and for the figures on the map.</summary>
    public static string PlaneOf(string frame) => frame switch { "light_fighter" => "fighter", "tactical" => "bomber", "naval_bomber" => "naval", "scout" => "recon", _ => frame };
    public static Texture2D Airframe(string frame, int height) => Weapon(PlaneOf(frame), height);
    /// <summary>Tank put together from its modules: chassis, turret or fixed superstructure, and the barrel.</summary>
    public static Texture2D TankOf(string frame, string gun, string turret, int height) => Renders.Get($"weapons/t_{frame}.{gun}.{turret}.webp", height);
    public static Texture2D Ship(ShipClass c, int height = 32) => Renders.Get($"weapons/ship_{c}.webp", height);

    // ------------------------------------------------------------- emblems
    public static readonly string[] Rings = ["bronze", "red", "green", "blue", "grey"];
    static readonly Color Cream = new("FFF0CC");
    /// <summary>Round medal with a raised icon: laws, national situation, goals, branches of research.</summary>
    public static Texture2D Emblem(string icon, int size = 52, string ring = "bronze", bool laurel = false) => Renders.Keep($"em{icon}{ring}{laurel}@{size}", () =>
    {
        int px = size * 2, s = Math.Max(8, (int)(px * (laurel ? 0.44f : 0.56f))); var img = Renders.Cut("rings.png", 160, 5, Math.Max(0, Array.IndexOf(Rings, ring)) + (laurel ? 5 : 0), px); Stamp(img, icon, s, new((px - s) / 2, (px - s) / 2)); return (img, new(size, size));
    });
    /// <summary>Lays an icon on a plate together with its shadow.</summary>
    static void Stamp(Image on, string icon, int s, Vector2I at)
    {
        using var top = Icons.Relief(icon, s, Cream); using var low = Renders.Tint(Icons.Relief(icon, s, null), new Color(0, 0, 0), 0.75f); int d = Math.Max(1, s / 22); var all = new Rect2I(0, 0, s, s); on.BlendRect(low, all, at + new Vector2I(d, d + 1)); on.BlendRect(top, all, at);
    }
    /// <summary>Enamelled plate of a battalion: 0 brown, 1 red, 2 olive, 3 green, 4 blue, 5 grey.</summary>
    public static Texture2D Battalion(string icon, int plate, int height) => Renders.Keep($"bat{icon}{plate}@{height}", () =>
    {
        int h = height * 2, w = h * 26 / 15, s = (int)(h * 0.84f); var c = Renders.Cut("plates.png", 128, 3, plate, 128); var used = c.GetUsedRect(); var img = c.GetRegion(used); c.Dispose(); img.Resize(w, h, Image.Interpolation.Lanczos); Stamp(img, icon, s, new((w - s) / 2, (h - s) / 2)); return (img, new(height * 26 / 15, height));
    });

    // ------------------------------------------------------------- portraits
    /// <summary>Bust of a person. The uniform follows the office; statesmen and commanders known from history have their own models.</summary>
    public static Texture2D Portrait(string name, string coat = "", int height = 72) => Renders.Get(Renders.PortraitFile(name, coat), height);
}
