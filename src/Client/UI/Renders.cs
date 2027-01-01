using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace HollowArmistice.Client.UI;

/// <summary>Pictures rendered from the game's own 3D models (tools/models). A picture is read once and kept in the sizes that were asked for.</summary>
public static class Renders
{
    const string Root = "res://assets/renders/";
    static readonly Dictionary<string, Image?> Sources = [];
    static readonly Dictionary<string, ImageTexture> Made = [];
    /// <summary>Lets the pictures go when the program ends, so the engine finds nothing left over.</summary>
    public static void Forget() { foreach (var t in Made.Values) t.Dispose(); foreach (var i in Sources.Values) i?.Dispose(); Made.Clear(); Sources.Clear(); }

    public static byte[] Bytes(string file) => Godot.FileAccess.GetFileAsBytes(Root + file);
    static Image? Read(string file)
    {
        var d = Bytes(file); if (d.Length == 0) return null; var img = new Image(); var e = file.EndsWith(".png") ? img.LoadPngFromBuffer(d) : img.LoadWebpFromBuffer(d); if (e != Error.Ok) return null;
        if (img.GetFormat() != Image.Format.Rgba8) img.Convert(Image.Format.Rgba8); return img;
    }
    /// <summary>A sheet that stays in memory because many small pictures are cut from it.</summary>
    public static Image? Sheet(string file) => Sources.TryGetValue(file, out var i) ? i : Sources[file] = Read(file);
    public static bool Has(string file) => Godot.FileAccess.FileExists(Root + file);

    /// <summary>The picture at the given height in pixels of the interface, stored at double density.</summary>
    public static ImageTexture Get(string file, int height) => Keep($"{file}@{height}", () => Shrink(Read(file) ?? Blank(), height));
    /// <summary>The whole picture for large areas, with smaller copies inside for clean scaling.</summary>
    public static ImageTexture Full(string file) => Keep(file, () => { var i = Read(file) ?? Blank(); i.GenerateMipmaps(); return (i, i.GetSize()); });
    /// <summary>Makes a picture only the first time it is asked for.</summary>
    public static ImageTexture Keep(string key, Func<(Image img, Vector2I size)> make)
    {
        if (Made.TryGetValue(key, out var t)) return t; var (img, size) = make(); t = ImageTexture.CreateFromImage(img); t.SetSizeOverride(size); img.Dispose(); return Made[key] = t;
    }
    static Image Blank() => Image.CreateEmpty(8, 8, false, Image.Format.Rgba8);
    public static (Image, Vector2I) Shrink(Image img, int height)
    {
        int w = Math.Max(1, (int)Math.Round(img.GetWidth() * height / (float)img.GetHeight())); if (height * 2 < img.GetHeight()) img.Resize(w * 2, height * 2, Image.Interpolation.Lanczos); return (img, new(w, height));
    }
    public static Image Cut(string sheet, int cell, int cols, int index, int to)
    {
        var s = Sheet(sheet); if (s == null) return Image.CreateEmpty(to, to, false, Image.Format.Rgba8); var c = s.GetRegion(new Rect2I(index % cols * cell, index / cols * cell, cell, cell)); if (to != cell) c.Resize(to, to, to < cell ? Image.Interpolation.Lanczos : Image.Interpolation.Cubic); return c;
    }
    /// <summary>Multiplies the picture by a colour.</summary>
    public static Image Tint(Image img, Color c, float alpha = 1)
    {
        var d = img.GetData(); for (int i = 0; i + 3 < d.Length; i += 4) { d[i] = (byte)Math.Min(255, d[i] * c.R); d[i + 1] = (byte)Math.Min(255, d[i + 1] * c.G); d[i + 2] = (byte)Math.Min(255, d[i + 2] * c.B); d[i + 3] = (byte)(d[i + 3] * alpha); }
        var r = Image.CreateFromData(img.GetWidth(), img.GetHeight(), false, Image.Format.Rgba8, d); img.Dispose(); return r;
    }

    // ------------------------------------------------------------- people
    sealed class Index { public Dictionary<string, string> people { get; set; } = []; public Dictionary<string, int> pool { get; set; } = []; public Dictionary<string, string> groups { get; set; } = []; }
    sealed class Names { public string id { get; set; } = ""; public string[] first { get; set; } = []; public string[] last { get; set; } = []; }
    static Index? _index; static readonly Dictionary<string, HashSet<string>> First = [], Last = [];
    static void Prepare()
    {
        if (_index != null) return; try { _index = JsonSerializer.Deserialize<Index>(Bytes("portraits.json")); } catch (JsonException) { } _index ??= new();
        try { foreach (var n in JsonSerializer.Deserialize<Names[]>(File.ReadAllText(Path.Combine(App.I.Data.Root, "world", "names.json"))) ?? []) { foreach (var f in n.first) Put(First, f, n.id); foreach (var l in n.last) Put(Last, l, n.id); } } catch (Exception e) when (e is IOException or JsonException) { }
        static void Put(Dictionary<string, HashSet<string>> d, string k, string v) { if (!d.TryGetValue(k, out var s)) d[k] = s = []; s.Add(v); }
    }
    /// <summary>File of a portrait: a person of history has a head modelled after them, anybody else gets one that suits the origin of the name.</summary>
    public static string PortraitFile(string name, string coat)
    {
        if (name == "") return "portraits/vacant.webp"; Prepare(); if (_index!.people.TryGetValue(name, out var file) && Has($"portraits/{file}.webp")) return $"portraits/{file}.webp";
        var a = new HashSet<string>(); var b = new HashSet<string>(); var w = name.Split(' ', StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < w.Length; i++) for (int n = 1; n <= w.Length - i; n++) { var p = string.Join(' ', w.Skip(i).Take(n)); if (First.TryGetValue(p, out var x)) a.UnionWith(x); if (Last.TryGetValue(p, out var y)) b.UnionWith(y); }
        var both = a.Intersect(b).ToList(); var from = (both.Count > 0 ? both : b.Count > 0 ? [.. b] : [.. a]).Order(StringComparer.Ordinal).ToList(); uint h = Simulation.Core.StableHash.Of(name);
        string kind = from.Count > 0 && _index.groups.TryGetValue(from[(int)(h % (uint)from.Count)], out var g) ? g : "north"; int count = Math.Max(1, _index.pool.GetValueOrDefault(kind, 1)); return $"portraits/{kind}{(h >> 7) % (uint)count}_{(coat is "army" or "air" or "navy" ? coat : "civil")}.webp";
    }
}
