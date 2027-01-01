using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HollowArmistice.Client;

/// <summary>Music, ambience, action and alert buses with separate volumes. Sounds come from res://assets.</summary>
public partial class AudioDirector : Node
{
    readonly List<AudioStreamPlayer> _voices = [];
    AudioStreamPlayer _music = null!; readonly Dictionary<string, AudioStreamPlayer> _ambient = []; readonly Dictionary<string, float> _ambientTarget = [];
    readonly Dictionary<string, AudioStream?> _cache = [];
    string _mood = ""; int _track;
    static readonly HashSet<string> AlertSounds = ["alert", "critical", "diplomacy", "deny", "event"];

    public override void _Ready()
    {
        foreach (var b in new[] { "Music", "Ambient", "Actions", "Alerts" }) { AudioServer.AddBus(); int i = AudioServer.BusCount - 1; AudioServer.SetBusName(i, b); AudioServer.SetBusSend(i, "Master"); }
        _music = new() { Bus = "Music" }; AddChild(_music); _music.Finished += NextTrack;
        for (int i = 0; i < 8; i++) { var v = new AudioStreamPlayer(); _voices.Add(v); AddChild(v); }
        foreach (var a in new[] { "wind", "rain", "sea", "rail", "battle", "harbour", "planes" })
        {
            var p = new AudioStreamPlayer { Bus = "Ambient", VolumeDb = -60 }; _ambient[a] = p; _ambientTarget[a] = 0; AddChild(p);
        }
        ApplyVolumes();
        SetMood("menu");
    }
    AudioStream? Load(string path)
    {
        if (_cache.TryGetValue(path, out var s)) return s;
        string full = "res://assets/" + path + ".wav";
        var a = ResourceLoader.Exists(full) ? GD.Load<AudioStream>(full) : null;
        if (a is AudioStreamWav w && path.Contains("amb_")) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopBegin = 0; w.LoopEnd = (int)(w.GetLength() * w.MixRate); }
        return _cache[path] = a;
    }
    public void ApplyVolumes()
    {
        var s = App.I.Settings;
        foreach (var (bus, v) in new[] { ("Music", s.Music), ("Ambient", s.Ambient), ("Actions", s.Actions), ("Alerts", s.Alerts) })
        { int i = AudioServer.GetBusIndex(bus); if (i < 0) continue; AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb((float)Math.Max(0.0001, v))); AudioServer.SetBusMute(i, v <= 0.001); }
    }
    public void Play(string name)
    {
        if (Load("sounds/" + name) is not { } s) return;
        var v = _voices.FirstOrDefault(x => !x.Playing) ?? _voices[0];
        v.Bus = AlertSounds.Contains(name) ? "Alerts" : "Actions"; v.Stream = s; v.Play();
    }
    public bool Playing => _music.Playing; public string Heard => string.Join(",", _ambient.Where(a => a.Value.Playing).Select(a => a.Key)); public void Silence() { foreach (var k in _ambient.Keys) _ambientTarget[k] = 0; }
    /// <summary>Stops every sound for good, so that the engine can let go of it before the program ends.</summary>
    public void Close() { SetProcess(false); _music.Finished -= NextTrack; foreach (var p in _voices.Concat(_ambient.Values).Append(_music)) { p.Stop(); p.Stream = null; } _cache.Clear(); }
    public void SetMood(string mood) { if (_mood == mood) return; _mood = mood; _track = 0; NextTrack(); }
    void NextTrack()
    {
        string[] list = _mood switch { "menu" => ["atlas"], "war" => ["front", "atlas"], _ => ["cabinet", "atlas"] };
        if (Load("music/" + list[_track++ % list.Length]) is { } s) { _music.Stream = s; _music.Play(); }
    }
    /// <summary>0..1 loudness per ambience, set from what the camera is looking at.</summary>
    public void Ambience(string name, float level) { if (_ambientTarget.ContainsKey(name)) _ambientTarget[name] = level; }
    public override void _Process(double dt)
    {
        foreach (var (n, p) in _ambient)
        {
            float cur = Mathf.DbToLinear(p.VolumeDb), t = _ambientTarget[n], next = Mathf.MoveToward(cur, t, (float)dt * 0.5f);
            p.VolumeDb = Mathf.LinearToDb(Math.Max(next, 0.001f));
            if (t > 0.01f && !p.Playing && Load("sounds/amb_" + n) is { } s) { p.Stream = s; p.Play(); }
            if (next <= 0.002f && p.Playing) p.Stop();
        }
    }
}
