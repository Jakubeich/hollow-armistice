using HollowArmistice.Content;

namespace HollowArmistice.Runner;

/// <summary>Turns data/map/geometry.bin (shared border arcs) into triangles per sector: data/map/mesh.bin, read by the client.</summary>
public static class MeshCommand
{
    readonly record struct P(float X, float Y);
    sealed class Arc { public int Left, Right; public P[] Pts = []; }

    public static int Run(Args o)
    {
        var dir = Path.Combine(DataFiles.FindRoot(null), "map"); using var rd = new BinaryReader(File.OpenRead(Path.Combine(dir, "geometry.bin")));
        rd.ReadBytes(8); int n = rd.ReadInt32(); rd.ReadInt32(); rd.ReadInt32(); var arcs = new Arc[n];
        for (int i = 0; i < n; i++) { var a = arcs[i] = new Arc { Left = rd.ReadInt16(), Right = rd.ReadInt16() }; int c = rd.ReadInt32(); a.Pts = new P[c]; for (int k = 0; k < c; k++) a.Pts[k] = new(rd.ReadSingle(), rd.ReadSingle()); }
        int land = arcs.Max(a => Math.Max(a.Left, a.Right)), seas = -arcs.SelectMany(a => new[] { a.Left, a.Right }).Where(l => l > -1000).Min(), max = land + seas; int Id(int l) => l > 0 ? l : l > -1000 && l < 0 ? land - l : 0; var by = new List<(Arc a, bool rev)>[max + 1]; for (int i = 1; i <= max; i++) by[i] = [];
        foreach (var a in arcs) { if (Id(a.Left) is var l and > 0) by[l].Add((a, false)); if (Id(a.Right) is var r and > 0) by[r].Add((a, true)); }
        var res = new (List<P> v, List<int> t, double err)[max + 1];
        Parallel.For(1, max + 1, i => res[i] = Build(Rings(by[i])));
        using var w = new BinaryWriter(File.Create(Path.Combine(dir, "mesh.bin"))); w.Write("KHMESH1\0"u8); w.Write(max); int vt = 0, tt = 0, bad = 0;
        for (int i = 1; i <= max; i++)
        {
            var (v, t, err) = res[i]; w.Write(v.Count); w.Write(t.Count); foreach (var p in v) { w.Write(p.X); w.Write(p.Y); } foreach (int k in t) w.Write((ushort)k);
            vt += v.Count; tt += t.Count / 3; if (err > 0.002) { bad++; if (bad < 20) Console.WriteLine($"sector {i - 1}: area error {err:P2}, {v.Count} points"); } if (v.Count > 65000) throw new InvalidDataException("sector too detailed");
        }
        Console.WriteLine($"{max} sectors and zones, {vt} vertices, {tt} triangles, {bad} inexact"); return 0;
    }
    static double Area(IReadOnlyList<P> r) { double s = 0; for (int i = 0, j = r.Count - 1; i < r.Count; j = i++) s += (double)r[j].X * r[i].Y - (double)r[i].X * r[j].Y; return s / 2; }

    /// <summary>Joins arcs end to start. At a point visited twice it takes the arc with the sharpest turn, so rings never cross.</summary>
    static List<List<P>> Rings(List<(Arc a, bool rev)> arcs)
    {
        var segs = arcs.Select(x => x.rev ? x.a.Pts.Reverse().ToArray() : x.a.Pts).ToList(); var from = segs.GroupBy(s => s[0]).ToDictionary(g => g.Key, g => g.ToList()); var rings = new List<List<P>>();
        while (from.Count > 0)
        {
            var k0 = from.First(); var s = k0.Value[^1]; Take(k0.Key, s); var ring = new List<P>(s); var start = s[0];
            while (ring[^1] != start)
            {
                if (!from.TryGetValue(ring[^1], out var l)) break; var a = ring[^2]; var b = ring[^1]; double ax = b.X - a.X, ay = b.Y - a.Y;
                var q = l.Count == 1 ? l[0] : l.MinBy(c => { double bx = c[1].X - b.X, by_ = c[1].Y - b.Y; return Math.Atan2(ax * by_ - ay * bx, ax * bx + ay * by_); })!;
                Take(b, q); ring.AddRange(q.Skip(1));
            }
            if (ring.Count > 1 && ring[^1] == ring[0]) ring.RemoveAt(ring.Count - 1); if (ring.Count >= 3 && Math.Abs(Area(ring)) > 1e-9) rings.Add(ring);
        }
        return rings;
        void Take(P k, P[] s) { from[k].Remove(s); if (from[k].Count == 0) from.Remove(k); }
    }
    static bool Inside(IReadOnlyList<P> r, P p) { bool c = false; for (int i = 0, j = r.Count - 1; i < r.Count; j = i++) if (r[i].Y > p.Y != r[j].Y > p.Y && p.X < (r[j].X - r[i].X) * (p.Y - r[i].Y) / (r[j].Y - r[i].Y) + r[i].X) c = !c; return c; }

    static (List<P>, List<int>, double) Build(List<List<P>> rings)
    {
        var v = new List<P>(); var t = new List<int>(); if (rings.Count == 0) return (v, t, 0);
        // the sign of the total decides which orientation is an outline; the other one is a hole
        double sum = rings.Sum(Area); int sign = Math.Sign(sum); var outer = rings.Where(r => Math.Sign(Area(r)) == sign).ToList(); var holes = rings.Where(r => Math.Sign(Area(r)) != sign).ToList(); double got = 0;
        foreach (var o in outer)
        {
            var mine = holes.Where(h => outer.Count == 1 || outer.Where(x => Inside(x, Mid(h))).MinBy(x => Math.Abs(Area(x))) == o).ToList(); int b = v.Count; var pts = new List<P>(o); if (sign < 0) pts.Reverse();
            foreach (var h in mine.OrderByDescending(h => h.Max(p => p.X))) { var hh = new List<P>(h); if (Area(hh) > 0) hh.Reverse(); Bridge(pts, hh); }
            v.AddRange(pts); foreach (int i in Ear(pts)) t.Add(b + i);
        }
        for (int i = 0; i < t.Count; i += 3) got += Math.Abs((double)(v[t[i + 1]].X - v[t[i]].X) * (v[t[i + 2]].Y - v[t[i]].Y) - (double)(v[t[i + 2]].X - v[t[i]].X) * (v[t[i + 1]].Y - v[t[i]].Y)) / 2;
        return (v, t, Math.Abs(got - Math.Abs(sum)) / Math.Max(1e-9, Math.Abs(sum)));
    }
    static P Mid(List<P> h) { var a = h[0]; var b = h[1]; return new((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
    static double Cross(P a, P b, P c) => (double)(b.X - a.X) * (c.Y - a.Y) - (double)(b.Y - a.Y) * (c.X - a.X);
    static void Bridge(List<P> pts, List<P> h)
    {
        int hi = 0; for (int i = 1; i < h.Count; i++) if (h[i].X > h[hi].X) hi = i; var m = h[hi]; int best = -1; double bd = double.MaxValue;
        // nearest outline vertex that sees the hole
        foreach (int i in Enumerable.Range(0, pts.Count).OrderBy(i => D(pts[i], m)))
        {
            var q = pts[i]; if (D(q, m) >= bd) break; bool ok = true; for (int k = 0, j = pts.Count - 1; ok && k < pts.Count; j = k++) if (pts[j] != q && pts[k] != q && Hit(m, q, pts[j], pts[k])) ok = false;
            for (int k = 0, j = h.Count - 1; ok && k < h.Count; j = k++) if (h[j] != m && h[k] != m && Hit(m, q, h[j], h[k])) ok = false;
            var pr = pts[(i + pts.Count - 1) % pts.Count]; var nx = pts[(i + 1) % pts.Count]; bool convex = Cross(pr, q, nx) >= 0; bool inside = convex ? Cross(pr, q, m) >= 0 && Cross(q, nx, m) >= 0 : !(Cross(q, pr, m) >= 0 && Cross(nx, q, m) >= 0); if (ok && inside) { best = i; bd = D(q, m); }
        }
        if (best < 0) return; var ins = new List<P>(); for (int k = 0; k <= h.Count; k++) ins.Add(h[(hi + k) % h.Count]); ins.Add(pts[best]); pts.InsertRange(best + 1, ins);
        static double D(P a, P b) => (double)(a.X - b.X) * (a.X - b.X) + (double)(a.Y - b.Y) * (a.Y - b.Y);
        static bool Hit(P a, P b, P c, P d) => Cross(a, b, c) * Cross(a, b, d) < 0 && Cross(c, d, a) * Cross(c, d, b) < 0;
    }
    static List<int> Ear(List<P> p)
    {
        var res = new List<int>(p.Count * 3); int n = p.Count; var next = new int[n]; var prev = new int[n]; for (int i = 0; i < n; i++) { next[i] = (i + 1) % n; prev[i] = (i + n - 1) % n; } int left = n, at = 0, idle = 0;
        while (left > 3)
        {
            int a = prev[at], c = next[at]; double cr = Cross(p[a], p[at], p[c]); bool ear = cr > 0;
            if (ear) for (int k = next[c]; k != a; k = next[k]) { var q = p[k]; if (q == p[a] || q == p[at] || q == p[c]) continue; if (Cross(p[a], p[at], q) >= 0 && Cross(p[at], p[c], q) >= 0 && Cross(p[c], p[a], q) >= 0) { ear = false; break; } }
            if (ear || cr == 0 || idle > left * 2) { if (cr > 0) { res.Add(a); res.Add(at); res.Add(c); } next[a] = c; prev[c] = a; left--; at = next[c]; idle = 0; } else { at = c; idle++; }
        }
        if (Cross(p[prev[at]], p[at], p[next[at]]) > 0) { res.Add(prev[at]); res.Add(at); res.Add(next[at]); } return res;
    }
}
