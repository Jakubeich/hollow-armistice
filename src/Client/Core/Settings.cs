using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace HollowArmistice.Client;

public sealed class Settings
{
    public string Language { get; set; } = "cs";
    public double UiScale { get; set; } = 1.0;
    public double TextScale { get; set; } = 1.0;
    public int ColorMode { get; set; }                  // 0 standard, 1 deuteranopia, 2 protanopia, 3 tritanopia, 4 high contrast
    public bool ReducedMotion { get; set; }
    public double CameraSpeed { get; set; } = 1.0;
    public double MarkerScale { get; set; } = 1.0;
    /// <summary>3D models of units on the maps; without them only the counters are drawn.</summary>
    public bool MapModels { get; set; } = true;
    public int MinAlertLevel { get; set; }              // hide alerts below this level
    public List<string> AutoPause { get; set; } = ["decision", "critical", "war", "battle_end"];
    public double Music { get; set; } = 0.5;
    public double Ambient { get; set; } = 0.5;
    public double Actions { get; set; } = 0.7;
    public double Alerts { get; set; } = 0.8;
    public bool Fullscreen { get; set; }
    public int AutosaveDays { get; set; } = 30;
    public Dictionary<string, string> Keys { get; set; } = [];
    public List<string> ActiveMods { get; set; } = [];
    public string PlayerName { get; set; } = "Hráč";

    public static readonly (string action, Key key)[] DefaultKeys =
    [
        ("pause", Key.Space), ("speed1", Key.Key1), ("speed2", Key.Key2), ("speed3", Key.Key3), ("speed4", Key.Key4), ("speed5", Key.Key5),
        ("step_hour", Key.Period), ("step_day", Key.Comma), ("search", Key.F), ("next_alert", Key.Tab), ("cam_up", Key.W), ("cam_down", Key.S), ("cam_left", Key.A), ("cam_right", Key.D),
        ("quick_save", Key.F5), ("quick_load", Key.F9), ("pin_tip", Key.P), ("encyclopedia", Key.F1), ("diagnostics", Key.F3), ("capital", Key.Home),
        ("win_gov", Key.Q), ("win_diplo", Key.E), ("win_trade", Key.R), ("win_build", Key.T), ("win_production", Key.Y), ("win_recruit", Key.U), ("win_log", Key.I), ("win_army", Key.O),
        ("ord_front", Key.Z), ("ord_attack", Key.X), ("ord_fallback", Key.C), ("ord_area", Key.V), ("ord_exercise", Key.K), ("ord_hold", Key.H), ("ord_rail", Key.B), ("ord_merge", Key.G), ("ord_delete", Key.Delete),
    ];
    public Key KeyFor(string action)
    {
        if (Keys.TryGetValue(action, out var s) && Enum.TryParse<Key>(s, out var k)) return k;
        foreach (var (a, key) in DefaultKeys) if (a == action) return key;
        return Key.None;
    }

    /// <summary>Folder with everything the game writes. The built-in tests have their own, so that they never touch a player's settings, scenarios or games.</summary>
    public static string Dir => _dir ??= OS.GetCmdlineUserArgs().Contains("--autotest") ? Path.Combine(OS.GetUserDataDir(), "autotest") : OS.GetUserDataDir();
    static string? _dir;
    static string File => Path.Combine(Dir, "settings.json");
    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(System.IO.File.ReadAllText(File)) ?? new(); }
        catch (Exception) { return new(); }          // first start or unreadable file: defaults
    }
    public void Save()
    {
        Directory.CreateDirectory(Dir);
        System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
