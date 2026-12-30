using System.Collections.Generic;
using Godot;

namespace HollowArmistice.Client.UI;

/// <summary>Original icon set: stroke paths on a 24×24 grid, rasterised once per size and colour.</summary>
public static class Icons
{
    static readonly Dictionary<string, string> Paths = new()
    {
        ["menu"] = "M4 7h16M4 12h16M4 17h16", ["close"] = "M6 6l12 12M18 6L6 18", ["pause"] = "M9 5v14M15 5v14", ["play"] = "M8 5l11 7-11 7z",
        ["plus"] = "M12 5v14M5 12h14", ["minus"] = "M5 12h14", ["up"] = "M6 15l6-6 6 6", ["down"] = "M6 9l6 6 6-6", ["check"] = "M5 13l5 5L19 7", ["pin"] = "M9 4h6l-1 6 3 3H7l3-3zM12 13v7",
        ["search"] = "M10.5 4a6.5 6.5 0 1 0 .01 0M15.5 15.5L20 20", ["save"] = "M5 4h11l3 3v13H5zM8 4v5h7V4M8 20v-6h8v6", ["gear"] = "M12 8.5a3.5 3.5 0 1 0 .01 0M12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M18.4 5.6l-2.1 2.1M7.7 16.3l-2.1 2.1",
        ["compare"] = "M4 5h7v14H4zM13 5h7v14h-7zM6 9h3M15 9h3M6 13h3M15 13h3", ["book"] = "M4 5c3-1 6-1 8 1 2-2 5-2 8-1v14c-3-1-6-1-8 1-2-2-5-2-8-1zM12 6v14", ["help"] = "M9 9a3 3 0 1 1 4 3c-1 .5-1 1-1 2M12 17.5v.5M12 3a9 9 0 1 0 .01 0",
        ["bridge"] = "M2 16h20M4 16c2-7 14-7 16 0M8 16v-4.5M12 16v-5.5M16 16v-4.5M2 20h20", ["rail"] = "M8 3v18M16 3v18M6 6h12M6 11h12M6 16h12", ["depot"] = "M3 10l9-6 9 6v10H3zM8 20v-7h8v7M8 16h8", ["town"] = "M3 20V11l5-3v12M8 20V6l4-3 4 3v14M16 20v-9l5 2v7zM11 9h2M11 13h2",
        ["fort"] = "M4 20V8h3v3h3V8h4v3h3V8h3v12zM10 20v-5h4v5", ["width"] = "M3 5v14M21 5v14M6 12h12M9 9l-3 3 3 3M15 9l3 3-3 3", ["lock"] = "M6 11h12v9H6zM8 11V8c0-5 8-5 8 0v3M12 14v3", ["cross"] = "M9 4h6v5h5v6h-5v5H9v-5H4V9h5z", ["hammer"] = "M5 19l8-8M10 6l4-2 5 5-2 4-3-3-3 1z", ["truck"] = "M2 7h11v9H2zM13 10h5l3 3v3h-8M6 16a2 2 0 1 0 .01 0M17 16a2 2 0 1 0 .01 0",
        ["gov"] = "M4 9l8-5 8 5zM5 20h14M6 9v8M10 9v8M14 9v8M18 9v8M4 17h16", ["law"] = "M12 4v16M7 20h10M5 7h14M5 7l-3 7h6zM19 7l-3 7h6z", ["diplo"] = "M3 12l4-4 4 2 3-2 4 1 3 3-6 6-3 1-3-2zM8 13l3 3", ["ally"] = "M8 8a4 4 0 1 0 .01 0M16 8a4 4 0 1 0 .01 0M12 13a4 4 0 1 0 .01 0", ["trade"] = "M4 8h13l-3-3M20 16H7l3 3",
        ["coins"] = "M8 6a5 3 0 1 0 .01 0M3 9v5c0 4 10 4 10 0V9M16 11a5 3 0 1 0 .01 0M11 14v4c0 4 10 4 10 0v-4", ["factory"] = "M3 20V10l5 3v-3l5 3v-3l5 3V4h3v16zM7 17h2M12 17h2", ["flask"] = "M9 3h6M10 3v6l-5 9c-1 2 0 3 2 3h10c2 0 3-1 2-3l-5-9V3M8 15h8", ["people"] = "M8 5a3 3 0 1 0 .01 0M2 19c0-7 12-7 12 0M17 7a2.5 2.5 0 1 0 .01 0M16 13c4-1 6 2 6 5",
        ["soldier"] = "M12 9a3 3 0 1 0 .01 0M6 9c0-6 12-6 12 0zM5 21c0-8 14-8 14 0", ["train"] = "M6 4h12v11H6zM6 10h12M9 19l-2 2M15 19l2 2M9 15v0M8 13h1M15 13h1M6 15l2 3h8l2-3", ["tank"] = "M3 14h18l-2 5H5zM7 14v-4h8v4M15 11l7-2M8 17h0M12 17h0M16 17h0", ["plane"] = "M12 3v18M3 12l9-3 9 3M9 20l3-2 3 2", ["ship"] = "M3 14h18l-3 6H6zM7 14v-4h10v4M11 10V4M11 5l5 2-5 1",
        ["anchor"] = "M12 5a2 2 0 1 0 .01 0M12 9v12M8 12h8M4 14c1 6 15 6 16 0", ["eye"] = "M2 12c5-8 15-8 20 0-5 8-15 8-20 0M12 9a3 3 0 1 0 .01 0", ["flag"] = "M6 21V4M6 5c5-3 7 3 13 0v8c-6 3-8-3-13 0", ["promise"] = "M5 3h14v18H5zM8 8h8M8 12h8M9 17l2 1 4-3", ["sword"] = "M5 19l3-3M6 14l4 4M9 15L19 4l1 1L10 16M18 19l-3-3M14 18l4-4", ["dove"] = "M4 6c4 0 7 2 8 6 1-3 4-5 8-4-1 1-1 2-2 3 0 6-6 8-11 6l-4 3 2-5c-1-3-1-6-1-9",
        ["history"] = "M12 4a8 8 0 1 1-7 4M4 4v5h5M12 8v5l3 2", ["chart"] = "M4 4v16h16M7 16l4-5 3 3 5-8", ["map"] = "M3 6l6-2 6 2 6-2v14l-6 2-6-2-6 2zM9 4v14M15 6v14", ["mountain"] = "M2 19l7-12 4 6 2-3 7 9zM7 11l2 2 2-2", ["cloud"] = "M6 17c-5 0-4-7 1-6 1-6 10-5 10 0 5 0 5 6 1 6zM8 20l-1 2M12 20l-1 2M16 20l-1 2", ["mine"] = "M4 20l9-9M8 5c5 0 9 4 10 10-3-4-7-7-10-10", ["bolt"] = "M13 2L5 13h6l-1 9 8-12h-6z",
        ["target"] = "M12 4a8 8 0 1 0 .01 0M12 8a4 4 0 1 0 .01 0M12 2v4M12 18v4M2 12h4M18 12h4", ["shield"] = "M12 3l8 3c0 8-3 12-8 15-5-3-8-7-8-15z", ["mail"] = "M3 6h18v13H3zM3 7l9 7 9-7", ["warn"] = "M12 3l10 18H2zM12 10v5M12 18v.5", ["info"] = "M12 3a9 9 0 1 0 .01 0M12 11v6M12 7.5v.5", ["ear"] = "M7 10c0-9 11-8 11 0 0 5-5 5-5 9-1 3-5 2-5-1M10 10c0-4 5-4 5 0", ["net"] = "M12 4a2 2 0 1 0 .01 0M5 16a2 2 0 1 0 .01 0M19 16a2 2 0 1 0 .01 0M11 8l-5 8M13 8l5 8M7 18h10", ["design"] = "M4 20l4-1L20 7l-3-3L5 16zM14 7l3 3",
        ["exile"] = "M4 20V6h9v14M9 13v0M13 12h8M18 9l3 3-3 3", ["store"] = "M4 4h16v5H4zM5 9v11h14V9M10 13h4", ["fast"] = "M4 5l8 7-8 7zM12 5l8 7-8 7z", ["medal"] = "M8 3l4 7 4-7M12 10a5 5 0 1 0 .01 0M12 13v4M10 15h4", ["star"] = "M12 3l2.7 6 6.3.7-4.7 4.3 1.3 6.5L12 17.3 6.400 20.5 7.700 14 3 9.700 9.300 9z", ["mod"] = "M10 4h4v4h5v5h-3v3h3v4h-5v-3h-4v3H5v-7H3v-4h2V8h5z",
        // orders of a battle plan, leading of troops, air and sea missions
        ["repeat"] = "M7 8c-5 0-5 8 0 8 4 0 6-8 10-8 5 0 5 8 0 8-4 0-6-8-10-8z", ["front"] = "M3 15c4-5 6 1 9-3s5-3 9-6M4 11l2 3M9 9l1 3M14 7l1 3M19 3l1 3M3 20h18", ["offensive"] = "M4 20c0-6 2-9 8-10V5l9 7-9 7v-4c-4 0-6 1-8 5z", ["spearhead"] = "M3 21L14 10M10 5l11-2-2 11-3-4zM5 13l-2 2M11 19l-2 2", ["fallback"] = "M3 7h18M3 7l3 4 3-4 3 4 3-4 3 4 3-4M12 14v6M9 17l3 3 3-3", ["area"] = "M12 3l7 3c0 6-2 9-7 12-5-3-7-6-7-12zM3 21h18M8 9h8M8 12h8", ["invasion"] = "M2 20c3-3 5 0 7-1s4-1 6 0 4 1 7 0M4 14h11l3-4M9 14V8h4l2 6M16 4l4 1-1 4M20 5l-6 5",
        ["paradrop"] = "M4 11c0-10 16-10 16 0zM4 11l8 9M20 11l-8 9M9.500 11l2.500 9M14.500 11L12 20", ["assign"] = "M9 6a3 3 0 1 0 .01 0M3 20c0-9 12-9 12 0M18 8v8M14 12h8", ["unassign"] = "M9 6a3 3 0 1 0 .01 0M3 20c0-9 12-9 12 0M14 12h8", ["half"] = "M4 5h7v14H4zM14 5h2M18 5h2v2M20 10v4M20 17v2h-2M16 19h-2v-2M14 14v-4M14 7V5", ["join"] = "M4 5l6 5v4l-6 5M20 5l-6 5v4l6 5M10 12h4", ["drill"] = "M4 20h16M7 20V9h10v11M12 9V3l5 2-5 2M10 13h4M10 16h4",
        ["chevron1"] = "M6 14l6-5 6 5", ["chevron2"] = "M6 11l6-5 6 5M6 18l6-5 6 5", ["chevron3"] = "M6 9l6-5 6 5M6 15l6-5 6 5M6 21l6-5 6 5", ["loose"] = "M3 9c3-4 5 3 9-1s6 1 9-2M3 17h2M8 17h2M13 17h2M18 17h2", ["steady"] = "M3 8h18M5 8v4M10 8v4M15 8v4M20 8v4M3 17h7M14 17h7", ["rigid"] = "M3 7h18M3 12h18M3 17h18M7 7v10M12 7v10M17 7v10", ["bomb"] = "M12 9c4 0 5 4 4 7l-4 5-4-5c-1-3 0-7 4-7zM9 3h6l-1 6h-4z", ["seamine"] = "M12 8a5 5 0 1 0 .01 0M12 3v5M12 18v3M4 13h3M17 13h3M6 7l2.500 2.500M18 7l-2.500 2.500", ["broom"] = "M12 3v9M7 12h10l2 8H5zM9 16v4M12 16v4M15 16v4", ["baton"] = "M5 19L17 7M15 5l4 4M4 17l3 3M12 3l1 2 2 .3-1.500 1.400",
        ["sun"] = "M12 8a4 4 0 1 0 .01 0M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M19 5l-2 2M7 17l-2 2", ["rain"] = "M7 13a4 4 0 0 1 0-7 5 5 0 0 1 9-1 4 4 0 0 1 1 8zM8 16l-1 4M12 16l-1 4M16 16l-1 4", ["snow"] = "M12 3v18M4 7.500l16 9M20 7.500l-16 9M9 4l3 3 3-3M9 20l3-3 3 3", ["mud"] = "M3 9c3-3 6 3 9 0s6 3 9 0M3 15c3-3 6 3 9 0s6 3 9 0",
        ["wheat"] = "M12 21V6M12 6c-2-1-2-3 0-4 2 1 2 3 0 4M12 11c-3 0-5-2-5-5 3 0 5 2 5 5M12 11c3 0 5-2 5-5-3 0-5 2-5 5M12 16c-3 0-5-2-5-5 3 0 5 2 5 5M12 16c3 0 5-2 5-5-3 0-5 2-5 5", ["drop"] = "M12 3c4 6 6 8 6 12a6 6 0 0 1-12 0c0-4 2-6 6-12z", ["tree"] = "M12 3l5 7h-3l4 6H6l4-6H7zM12 16v5",
        // modules of tanks and aircraft
        ["gun"] = "M3 14l15-7 1.500 3-15 7zM7 15l2 5h6M18 7l3-1.500", ["rifle"] = "M3 17l3-4 15-6M6 13l3 3 2-4M13 10l1 4", ["fire"] = "M12 21c-5 0-7-3.500-6-7 1-3 4-4 4-10 4 2 4 5 4 7 1-1 1-2 1-3 3 3 4 13-3 13", ["flak"] = "M4 20h12M10 20v-5M7 15h6M8 14l9-10M11 15l9-10", ["wall"] = "M3 6h18v12H3zM3 12h18M9 6v6M15 6v6M6 12v6M12 12v6M18 12v6",
        ["radio"] = "M4 10h16v10H4zM7 10l8-7M8 15a1.500 1.500 0 1 0 .01 0M13 13h4M13 16h4", ["shell"] = "M9 20V9c0-3 2-5 3-6 1 1 3 3 3 6v11zM9 17h6M9 10h6", ["wave"] = "M2 9c3-4 5-4 7 0s4 4 6 0 4-4 7 0M2 16c3-4 5-4 7 0s4 4 6 0 4-4 7 0", ["wrench"] = "M20 7a5 5 0 0 1-7 6l-7 7-3-3 7-7a5 5 0 0 1 6-7l-3 3 .5 3 3 .5z",
        ["torpedo"] = "M3 12c1-2 3-3 5-3h9l4-3v12l-4-3H8c-2 0-4-1-5-3zM8 9v6M17 9v6", ["crate"] = "M4 7h16v12H4zM4 7l16 12M20 7L4 19", ["radar"] = "M5 4c0 8 6 14 14 14M5 4l14 14M12 11l5-5M9 20h8M12 15l-1 5M17 3a4 4 0 0 1 4 4",
        ["cavalry"] = "M4 20L20 4", ["inf"] = "M3 5l18 14M21 5L3 19", ["layers"] = "M12 4l9 5-9 5-9-5zM3 13l9 5 9-5", ["clock"] = "M12 4a8 8 0 1 0 .01 0M12 8v4l3 2", ["left"] = "M15 6l-6 6 6 6", ["right"] = "M9 6l6 6-6 6", ["trash"] = "M5 7h14M9 7V4h6v3M7 7l1 13h8l1-13M10 11v5M14 11v5", ["globe"] = "M12 3a9 9 0 1 0 .01 0M3 12h18M12 3c-5 5-5 13 0 18M12 3c5 5 5 13 0 18", ["podium"] = "M3 20v-6h6V8h6v3h6v9z", ["crowd"] = "M8 8a2.500 2.500 0 1 0 .01 0M16 8a2.500 2.500 0 1 0 .01 0M3 19c0-7 10-7 10 0M11 19c0-7 10-7 10 0",
    };
    static readonly Dictionary<(string, int, uint), Texture2D> Cache = [];
    public static void Forget() { foreach (var t in Cache.Values) t.Dispose(); Cache.Clear(); }

    public static string Path(string n) => Paths.GetValueOrDefault(n, Paths["info"]);
    public static IEnumerable<string> All => Paths.Keys;
    public static bool Has(string n) => Paths.ContainsKey(n);
    /// <summary>Without a colour the icon is embossed bronze: dark edge below, light above.</summary>
    public static Texture2D Get(string name, int size = 24, Color? color = null, float width = 1.9f)
    {
        var key = (name, size, color?.ToRgba32() ?? 1);
        if (Cache.TryGetValue(key, out var t)) return t;
        string p = Paths.GetValueOrDefault(name, Paths["info"]), w = width.ToString(System.Globalization.CultureInfo.InvariantCulture), f = Solid.Contains(name) ? "url(#g)" : "none"; string line = $"d=\"{p}\" stroke-linecap=\"round\" stroke-linejoin=\"round\""; string c = color is { } k ? "#" + k.ToHtml(false) : "url(#g)"; if (color != null && f != "none") f = c;
        string svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\"><defs><linearGradient id=\"g\" gradientUnits=\"userSpaceOnUse\" x1=\"0\" y1=\"3\" x2=\"0\" y2=\"21\"><stop offset=\"0\" stop-color=\"#ecd3a2\"/><stop offset=\"0.5\" stop-color=\"#bd9458\"/><stop offset=\"1\" stop-color=\"#7e5c33\"/></linearGradient></defs>"
            + (size < 12 ? "" : $"<path {line} fill=\"{(f == "none" ? "none" : "#0b0a09")}\" stroke=\"#0b0a09\" stroke-opacity=\"0.85\" stroke-width=\"{(width + 1.7f).ToString(System.Globalization.CultureInfo.InvariantCulture)}\" transform=\"translate(0 0.6)\"/>") + $"<path {line} fill=\"{f}\" stroke=\"{c}\" stroke-width=\"{w}\"/></svg>";
        var img = new Image();
        img.LoadSvgFromString(svg, size * 2 / 24f);
        var tex = ImageTexture.CreateFromImage(img);
        tex.SetSizeOverride(new Vector2I(size, size));
        return Cache[key] = tex;
    }
    /// <summary>Icons made of closed shapes that look better filled.</summary>
    static readonly HashSet<string> Solid = ["play", "star", "shield", "bolt", "flag", "offensive"];
}
