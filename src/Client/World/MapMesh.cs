using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace HollowArmistice.Client.World;

/// <summary>Triangles and border lines of the atlas, loaded once per run. Also answers which sector lies under a point.</summary>
public sealed class MapMesh
{
    public const int River = 65532, Other = 65534;
    public ArrayMesh Fill = null!, LinesFar = null!; public int Labels, Sectors;
    /// <summary>Tiles of the detailed map; the renderer skips those outside the window.</summary>
    public readonly List<ArrayMesh> FillTiles = [], LineTiles = [];
    const float TileW = 30, TileH = 24, FarError = 0.05f;
    static int Tile(Vector2 p) => (int)(p.Y / TileH) * 100 + (int)(p.X / TileW);
    sealed class Part { public List<Vector2> V = [], N = []; public List<Color> C = []; public List<int> I = []; }
    Vector2[] _v = []; int[] _i = []; ushort[] _owner = [];      // owner of each triangle
    readonly Dictionary<int, List<int>> _grid = [];
    public Rect2[] Box = [];
    static MapMesh? _one;
    public static MapMesh Get(string mapDir, int sectors, int seas) => _one ??= new MapMesh(mapDir, sectors, seas);

    MapMesh(string dir, int sectors, int seas)
    {
        Sectors = sectors; Labels = sectors + seas;
        using (var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(dir, "mesh.bin")))))
        {
            r.ReadBytes(8); int n = r.ReadInt32(); if (n != Labels) throw new InvalidDataException("mesh.bin does not match world.json");
            var v = new List<Vector2>(640000); var c = new List<Color>(640000); var ix = new List<int>(1800000); var own = new List<ushort>(600000); Box = new Rect2[n];
            for (int s = 0; s < n; s++)
            {
                int vc = r.ReadInt32(), tc = r.ReadInt32(), b = v.Count; var col = Color.Color8((byte)(s >> 8), (byte)s, (byte)(s >= sectors ? 255 : 0)); float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
                for (int k = 0; k < vc; k++) { var p = new Vector2(r.ReadSingle(), r.ReadSingle()); v.Add(p); c.Add(col); x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y); }
                Box[s] = vc == 0 ? new() : new(x0, y0, x1 - x0, y1 - y0);
                for (int k = 0; k < tc; k += 3)
                {
                    int a = b + r.ReadUInt16(), d = b + r.ReadUInt16(), e = b + r.ReadUInt16(); int t = own.Count; ix.Add(a); ix.Add(d); ix.Add(e); own.Add((ushort)s);
                    int gx0 = (int)Math.Min(v[a].X, Math.Min(v[d].X, v[e].X)), gx1 = (int)Math.Max(v[a].X, Math.Max(v[d].X, v[e].X)), gy0 = (int)Math.Min(v[a].Y, Math.Min(v[d].Y, v[e].Y)), gy1 = (int)Math.Max(v[a].Y, Math.Max(v[d].Y, v[e].Y));
                    for (int y = gy0; y <= gy1; y++) for (int x = gx0; x <= gx1; x++) { if (!_grid.TryGetValue(y * 1000 + x, out var l)) _grid[y * 1000 + x] = l = []; l.Add(t); }
                }
            }
            _v = [.. v]; _i = [.. ix]; _owner = [.. own]; Fill = Make(_v, null, [.. c], _i);
            var tiles = new SortedDictionary<int, Part>(); var map = new int[_v.Length]; var from = new int[_v.Length]; Array.Fill(from, -1);
            for (int t = 0; t < _owner.Length; t++) { int key = Tile(Box[_owner[t]].GetCenter()); if (!tiles.TryGetValue(key, out var part)) tiles[key] = part = new(); for (int k = 0; k < 3; k++) { int x = _i[t * 3 + k]; if (from[x] != key) { from[x] = key; map[x] = part.V.Count; part.V.Add(_v[x]); part.C.Add(c[x]); } part.I.Add(map[x]); } }
            foreach (var part in tiles.Values) FillTiles.Add(Make([.. part.V], null, [.. part.C], [.. part.I]));
        }
        LoadLines(dir, sectors);
    }
    static ArrayMesh Make(Vector2[] v, Vector2[]? uv, Color[] c, int[] i)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.Color] = c; if (uv != null) a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Index] = i;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, Mesh.ArrayFormat.FlagUse2DVertices); GC.KeepAlive(a); /* the engine reads the array without holding it */ return m;
    }
    void LoadLines(string dir, int sectors)
    {
        var tiles = new SortedDictionary<int, Part>(); var far = new Part();
        void Poly(Vector2[] p, int a, int b)
        {
            if (p.Length < 2) return; int key = Tile(p[p.Length / 2]); if (!tiles.TryGetValue(key, out var part)) tiles[key] = part = new(); Add(part, p, a, b); Add(far, Simplify(p), a, b);
        }
        static void Add(Part part, Vector2[] p, int a, int b)
        {
            var (v, n, c, ix) = (part.V, part.N, part.C, part.I); int s = v.Count; var col = Color.Color8((byte)(a >> 8), (byte)a, (byte)(b >> 8), (byte)b); bool ring = p[0] == p[^1] && p.Length > 3;
            for (int k = 0; k < p.Length; k++)
            {
                var d0 = k > 0 ? (p[k] - p[k - 1]).Normalized() : ring ? (p[k] - p[^2]).Normalized() : (p[1] - p[0]).Normalized(); var d1 = k + 1 < p.Length ? (p[k + 1] - p[k]).Normalized() : ring ? (p[1] - p[0]).Normalized() : d0;
                var m = d0 + d1; if (m.LengthSquared() < 0.01f) m = d0; m = m.Normalized(); float cos = Math.Max(0.55f, m.Dot(d0)); var nn = new Vector2(-m.Y, m.X) / cos;
                v.Add(p[k]); v.Add(p[k]); n.Add(nn); n.Add(-nn); c.Add(col); c.Add(col); if (k > 0) { int q = s + k * 2; ix.Add(q - 2); ix.Add(q - 1); ix.Add(q); ix.Add(q); ix.Add(q - 1); ix.Add(q + 1); }
            }
        }
        static int Code(int l, int sectors) => l > 0 ? l - 1 : l > -1000 && l < 0 ? sectors - l - 1 : Other;
        using (var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(dir, "rivers.bin"))))) { int k = r.ReadInt32(); for (int i = 0; i < k; i++) { int rank = r.ReadInt32(), m = r.ReadInt32(); var p = new Vector2[m]; for (int j = 0; j < m; j++) p[j] = new(r.ReadSingle(), r.ReadSingle()); Poly(p, River, rank); } }
        using (var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(dir, "geometry.bin")))))
        {
            r.ReadBytes(8); int k = r.ReadInt32(); r.ReadInt64(); for (int i = 0; i < k; i++) { int a = r.ReadInt16(), b = r.ReadInt16(), m = r.ReadInt32(); var p = new Vector2[m]; for (int j = 0; j < m; j++) p[j] = new(r.ReadSingle(), r.ReadSingle()); if (a > -2000 && b > -2000) Poly(p, Code(a, sectors), Code(b, sectors)); }
        }
        LinesFar = Make([.. far.V], [.. far.N], [.. far.C], [.. far.I]); foreach (var t in tiles.Values) LineTiles.Add(Make([.. t.V], [.. t.N], [.. t.C], [.. t.I]));
    }
    /// <summary>Douglas–Peucker: leaves out points that nobody can see when the whole continent is on the screen.</summary>
    static Vector2[] Simplify(Vector2[] p)
    {
        if (p.Length < 4) return p; var keep = new bool[p.Length]; keep[0] = keep[^1] = true; var todo = new Stack<(int, int)>(); if (p[0] == p[^1]) { int m = p.Length / 2; keep[m] = true; todo.Push((0, m)); todo.Push((m, p.Length - 1)); } else todo.Push((0, p.Length - 1));
        while (todo.TryPop(out var q)) { var (a, b) = q; float worst = FarError; int at = -1; var d = p[b] - p[a]; float len = d.Length(); for (int k = a + 1; k < b; k++) { float e = len < 1e-6f ? p[k].DistanceTo(p[a]) : Math.Abs(d.Cross(p[k] - p[a])) / len; if (e > worst) { worst = e; at = k; } } if (at >= 0) { keep[at] = true; todo.Push((a, at)); todo.Push((at, b)); } }
        var l = new List<Vector2>(); for (int k = 0; k < p.Length; k++) if (keep[k]) l.Add(p[k]); return [.. l];
    }
    /// <summary>Number of the sector (below Sectors) or naval zone under a map point, -1 for lakes and the frame.</summary>
    public int At(Vector2 p)
    {
        if (!_grid.TryGetValue((int)p.Y * 1000 + (int)p.X, out var l)) return -1;
        foreach (int t in l) { var a = _v[_i[t * 3]]; var b = _v[_i[t * 3 + 1]]; var c = _v[_i[t * 3 + 2]]; float d1 = (b - a).Cross(p - a), d2 = (c - b).Cross(p - b), d3 = (a - c).Cross(p - c); if (d1 >= 0 && d2 >= 0 && d3 >= 0 || d1 <= 0 && d2 <= 0 && d3 <= 0) return _owner[t]; }
        return -1;
    }
}
