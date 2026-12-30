using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;

namespace HollowArmistice.Client.World;

/// <summary>Draws flags from the short descriptions in countries.json ("h:#fff,#d8203f;disc:#…"). Simplified drawings, no copied artwork.</summary>
public static class Flags
{
    static readonly Dictionary<string, Texture2D> Cache = [];
    public static void Forget() { foreach (var t in Cache.Values) t.Dispose(); Cache.Clear(); }
    static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    static string R(double x, double y, double w, double h, string c) => $"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(w)}\" height=\"{F(h)}\" fill=\"{c}\"/>";
    static string C(double x, double y, double r, string c) => $"<circle cx=\"{F(x)}\" cy=\"{F(y)}\" r=\"{F(r)}\" fill=\"{c}\"/>";
    static string P(string d, string c) => $"<path d=\"{d}\" fill=\"{c}\"/>";
    static string Star(double x, double y, double r, string c, int n = 5) { var s = new StringBuilder(); for (int i = 0; i < n * 2; i++) { double a = -Math.PI / 2 + i * Math.PI / n, q = i % 2 == 0 ? r : r * (n == 5 ? 0.38 : 0.5); s.Append(i == 0 ? "M" : "L").Append(F(x + Math.Cos(a) * q)).Append(' ').Append(F(y + Math.Sin(a) * q)); } return P(s + "Z", c); }
    static string Union(double x, double y, double w, double h) => $"<g transform=\"translate({F(x)} {F(y)}) scale({F(w / 60)} {F(h / 40)})\">" + R(0, 0, 60, 40, "#1f3f7f") + "<path d=\"M0 0L60 40M60 0L0 40\" stroke=\"#fff\" stroke-width=\"8\"/><path d=\"M0 0L60 40M60 0L0 40\" stroke=\"#c8202f\" stroke-width=\"3\"/>" + R(23, 0, 14, 40, "#fff") + R(0, 13, 60, 14, "#fff") + R(26, 0, 8, 40, "#c8202f") + R(0, 16, 60, 8, "#c8202f") + "</g>";

    public static string Svg(string spec)
    {
        var parts = spec.Split(';'); var s = new StringBuilder(); var head = parts[0]; var kind = head.Split(':')[0]; var c = head.Contains(':') ? head[(head.IndexOf(':') + 1)..].Split(',') : []; const double W = 60, H = 40;
        switch (kind)
        {
            case "h": for (int i = 0; i < c.Length; i++) s.Append(R(0, H * i / c.Length, W, H / c.Length + 0.2, c[i])); break;
            case "v": for (int i = 0; i < c.Length; i++) s.Append(R(W * i / c.Length, 0, W / c.Length + 0.2, H, c[i])); break;
            case "q": s.Append(R(0, 0, W, H, c[1])).Append(R(0, 0, W, H / 2, c[0])); break;
            case "d": s.Append(R(0, 0, W, H, c[1])).Append(P("M0 0H60L0 40Z", c[0])); break;
            case "n": s.Append(R(0, 0, W, H, c[0])).Append(R(17, 0, 9, H, c[1])).Append(R(0, 15.5, W, 9, c[1])); if (c.Length > 2) s.Append(R(19.5, 0, 4, H, c[2])).Append(R(0, 18, W, 4, c[2])); break;
            case "cz": s.Append(R(0, 0, W, 20, "#fff")).Append(R(0, 20, W, 20, "#c8202f")).Append(P("M0 0L30 20L0 40Z", "#1f4f94")); break;
            case "uk": s.Append(Union(0, 0, 60, 40)); break;
            case "us": { for (int i = 0; i < 13; i++) s.Append(R(0, i * H / 13, W, H / 13 + 0.1, i % 2 == 0 ? "#b8202f" : "#fff")); if (c.Length > 0 && c[0] == "11") { s.Append(R(0, 0, 60, 40, "#fff")); for (int i = 0; i < 11; i++) s.Append(R(0, i * H / 11, W, H / 11 + 0.1, i % 2 == 0 ? "#b8202f" : "#fff")); s.Append(R(0, 0, 22, 18.5, "#1f3f7f")).Append(Star(11, 9.2, 6, "#fff")); } else { s.Append(R(0, 0, 27, 21.5, "#1f3f7f")); for (int y = 0; y < 5; y++) for (int x = 0; x < 6; x++) s.Append(C(3 + x * 4.2, 2.8 + y * 4, 1, "#fff")); } break; }
            case "br": s.Append(R(0, 0, W, H, "#1a8f4c")).Append(P("M30 4L55 20L30 36L5 20Z", "#f2c400")).Append(C(30, 20, 8.5, "#1f3f94")).Append("<path d=\"M22 18Q30 15 38 22\" stroke=\"#fff\" stroke-width=\"1.6\" fill=\"none\"/>"); break;
            case "cl": s.Append(R(0, 0, W, 20, "#fff")).Append(R(0, 20, W, 20, "#d8202f")).Append(R(0, 0, 20, 20, "#1f4fa0")).Append(Star(10, 10, 6, "#fff")); break;
            case "gr": for (int i = 0; i < 9; i++) s.Append(R(0, i * H / 9, W, H / 9 + 0.1, i % 2 == 0 ? "#2f6fc0" : "#fff")); s.Append(R(0, 0, 22, 22.2, "#2f6fc0")).Append(R(9, 0, 4.4, 22.2, "#fff")).Append(R(0, 9, 22, 4.4, "#fff")); break;
            case "pa": s.Append(R(0, 0, W, H, "#fff")).Append(R(30, 0, 30, 20, "#d8202f")).Append(R(0, 20, 30, 20, "#1f4fa0")).Append(Star(15, 10, 6, "#1f4fa0")).Append(Star(45, 30, 6, "#d8202f")); break;
            case "np": s.Append(R(0, 0, W, H, "#f4f0e4")).Append(P("M4 2L44 20H18L44 38H4Z", "#c8202f")).Append(C(14, 13, 3, "#fff")).Append(Star(14, 28, 4.4, "#fff", 8)); break;
            case "rays": s.Append(R(0, 0, W, H, "#f2c400")); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6, b = a + Math.PI / 12; s.Append(P($"M30 20L{F(30 + Math.Cos(a) * 50)} {F(20 + Math.Sin(a) * 50)}L{F(30 + Math.Cos(b) * 50)} {F(20 + Math.Sin(b) * 50)}Z", "#c8202f")); } s.Append(C(30, 20, 7, "#f2c400")); break;
            case "cn": s.Append(R(0, 0, W, H, "#c8202f")).Append(R(0, 0, 30, 20, "#1f3f94")).Append(Star(15, 10, 7, "#fff", 12)).Append(C(15, 10, 3.2, "#1f3f94")).Append(C(15, 10, 2.6, "#fff")); break;
            default: s.Append(R(0, 0, W, H, "#888")); break;
        }
        foreach (var m in parts.Skip(1))
        {
            var k = m.Split(':'); string a = k.Length > 1 ? k[1].Split(',')[0] : "#fff"; var all = k.Length > 1 ? k[1].Split(',') : [];
            s.Append(k[0] switch
            {
                "disc" => C(30, 20, 7.5, a), "taeguk" => C(30, 20, 8, "#c8202f") + P("M22 20A8 8 0 0 0 38 20A4 4 0 0 0 30 20A4 4 0 0 1 22 20Z", "#1f3f94") + R(12, 8, 7, 2, "#222") + R(41, 8, 7, 2, "#222") + R(12, 30, 7, 2, "#222") + R(41, 30, 7, 2, "#222"), "star" => Star(30, 20, 9, a), "starh" => Star(12, 11, 7, a), "bar" => R(0, 0, 18, H, a), "hoist" => R(0, 0, 15, H, a), "tri" => P("M0 0L27 20L0 40Z", a), "plus" => R(26, 10, 8, 20, a) + R(20, 16, 20, 8, a),
                "crescent" => C(27, 20, 9, a) + C(30, 20, 7.4, c[c.Length / 2]) + Star(38, 20, 4, a), "eagle" => P("M30 9L33 13L43 11L40 20L42 27L34 25L30 33L26 25L18 27L20 20L17 11L27 13Z", a), "danzig" => R(12, 17, 10, 3, a) + R(15.5, 13.5, 3, 10, a) + R(12, 30, 10, 3, a) + R(15.5, 26.5, 3, 10, a) + P("M11 11L12 5L15 8L17 4L19 8L22 5L23 11Z", "#e8b830"), "dcross" => R(17, 0, 7, H, a) + R(0, 16.5, W, 7, a),
                "ccan" => Union(0, 0, 30, 20), "shield" => P("M23 11H37V21Q37 28 30 31Q23 28 23 21Z", a), "shieldr" => P("M38 14H52V24Q52 31 45 34Q38 31 38 24Z", a), "stars" => Star(44, 9, 3.4, a) + Star(51, 18, 3.2, a) + Star(37, 18, 3.2, a) + Star(44, 32, 3.8, a) + Star(15, 31, 4.6, a),
                "tris" => P("M23 26L30 13L37 26Z", a), "dots" => Star(24, 20, 2.6, a) + Star(30, 17, 2.6, a) + Star(36, 20, 2.6, a), "sunc" => Star(30, 20, 7, a, 12), "penn" => C(15, 10, 6, a), "cstripes" => string.Concat(all.Select((x, i) => R(0, 8 + i * 6, W, 6.1, x))), _ => "",
            });
        }
        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"60\" height=\"40\" viewBox=\"0 0 60 40\">{s}<rect x=\"0.5\" y=\"0.5\" width=\"59\" height=\"39\" fill=\"none\" stroke=\"#172C35\" stroke-opacity=\"0.55\"/></svg>";
    }
    public static Texture2D Get(string spec)
    {
        if (Cache.TryGetValue(spec, out var t)) return t; var img = new Image(); if (img.LoadSvgFromString(Svg(spec), 2) != Error.Ok) img = Image.CreateEmpty(60, 40, false, Image.Format.Rgba8);
        return Cache[spec] = ImageTexture.CreateFromImage(img);
    }
}
