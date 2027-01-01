"""Sculpting with distance fields: smooth clay made of ellipsoids and cones on a grid, turned into a mesh by OpenVDB (part of Blender)."""
import numpy as np

def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * 0.25
def smax(a, b, k): return -smin(-a, -b, k)
def rot(rx=0, ry=0, rz=0):
    """Rotation matrix from degrees; columns are the axes of the turned body."""
    a, b, c = np.radians([rx, ry, rz]); X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]]); Z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]]); return Z @ Y @ X

class Field:
    """Distances on a regular grid. Every body touches only its own neighbourhood, so hundreds of them stay quick."""
    def __init__(s, lo, hi, h):
        s.lo = np.array(lo, np.float32); s.h = h; s.n = np.ceil((np.array(hi) - s.lo) / h).astype(int) + 1; s.ax = [s.lo[i] + np.arange(s.n[i], dtype=np.float32) * h for i in range(3)]; s.v = np.full(s.n, 50, np.float32)
    def box(s, lo, hi):
        a = np.clip(np.floor((np.array(lo) - s.lo) / s.h).astype(int), 0, s.n); b = np.clip(np.ceil((np.array(hi) - s.lo) / s.h).astype(int) + 1, 0, s.n); sl = tuple(slice(int(a[i]), int(b[i])) for i in range(3))
        return sl, s.ax[0][sl[0]][:, None, None], s.ax[1][sl[1]][None, :, None], s.ax[2][sl[2]][None, None, :]
    def put(s, sl, d, k, op):
        if d.size == 0: return
        s.v[sl] = smin(s.v[sl], d, k) if op == '+' else smax(s.v[sl], -d, k) if op == '-' else smax(s.v[sl], d, k)
    def ell(s, c, r, k=0.6, op='+', R=None, full=False):
        c = np.array(c, float); r = np.array(r, float) * np.ones(3); m = r.max() + max(k, 0.3) + 0.6; sl, x, y, z = s.box(s.lo, s.ax_hi()) if full else s.box(c - m, c + m); x, y, z = x - c[0], y - c[1], z - c[2]
        if R is not None: x, y, z = (R[0, 0] * x + R[1, 0] * y + R[2, 0] * z), (R[0, 1] * x + R[1, 1] * y + R[2, 1] * z), (R[0, 2] * x + R[1, 2] * y + R[2, 2] * z)
        r = r.astype(np.float32); k0 = np.sqrt((x / r[0]) ** 2 + (y / r[1]) ** 2 + (z / r[2]) ** 2); k1 = np.sqrt((x / r[0] ** 2) ** 2 + (y / r[1] ** 2) ** 2 + (z / r[2] ** 2) ** 2)
        s.put(sl, (k0 * (k0 - 1) / np.maximum(k1, 1e-6)).astype(np.float32), k, op)
    def ell2(s, c, r, k=0.6, op='+', R=None):
        """The same body on both sides of the face."""
        s.ell(c, r, k, op, R); M = None if R is None else np.diag([-1., 1, 1]) @ R @ np.diag([-1., 1, 1]); s.ell((-c[0], c[1], c[2]), r, k, op, M)
    def ax_hi(s): return np.array([a[-1] for a in s.ax])
    def cone(s, a, b, ra, rb, k=0.6, op='+', flat=None):
        """Rounded cone from a to b; flat=(direction, factor) squeezes it."""
        a, b = np.array(a, float), np.array(b, float); m = max(ra, rb) + max(k, 0.3) + 0.6; sl, x, y, z = s.box(np.minimum(a, b) - m, np.maximum(a, b) + m); d = b - a; L = max(1e-6, d @ d)
        x, y, z = x - a[0], y - a[1], z - a[2]; t = np.clip((x * d[0] + y * d[1] + z * d[2]) / L, 0, 1); s.put(sl, (np.sqrt((x - d[0] * t) ** 2 + (y - d[1] * t) ** 2 + (z - d[2] * t) ** 2) - (ra + (rb - ra) * t)).astype(np.float32), k, op)
    def cone2(s, a, b, ra, rb, k=0.6, op='+'): s.cone(a, b, ra, rb, k, op); s.cone((-a[0], a[1], a[2]), (-b[0], b[1], b[2]), ra, rb, k, op)
    def path(s, pts, r, k=0.4, op='+'):
        for i in range(len(pts) - 1): s.cone(pts[i], pts[i + 1], r[i], r[i + 1], k, op)
    def path2(s, pts, r, k=0.4, op='+'): s.path(pts, r, k, op); s.path([(-p[0], p[1], p[2]) for p in pts], r, k, op)
    def grid(s): return s.ax[0][:, None, None], s.ax[1][None, :, None], s.ax[2][None, None, :]
    def like(s, v): f = object.__new__(Field); f.lo, f.h, f.n, f.ax, f.v = s.lo, s.h, s.n, s.ax, v; return f
    def at(s, p):
        """Distance at points, trilinear."""
        q = (p - s.lo) / s.h; i = np.clip(np.floor(q).astype(int), 0, s.n - 2); f = np.clip(q - i, 0, 1); r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): r = r + s.v[i[:, 0] + a, i[:, 1] + b, i[:, 2] + c] * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
        return r
    def grad(s, p, e=0.12):
        g = np.stack([s.at(p + d) - s.at(p - d) for d in np.eye(3) * e], 1); return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-6)
    def mesh(s, adapt=0.0):
        import openvdb as vdb
        g = vdb.FloatGrid(3.0); g.copyFromArray(np.ascontiguousarray(np.clip(s.v / s.h, -3, 3).astype(np.float32)), tolerance=0.0); p, t, q = g.convertToPolygons(0.0, adapt); return p.astype(np.float32) * s.h + s.lo, t[:, ::-1], q[:, ::-1]

def curve(pts, r=None, n=5):
    """More points on a smooth curve through the given ones (Catmull-Rom); with r also the radii."""
    P = np.array(pts, float); P = np.c_[P, r] if r is not None else P; Q = np.r_[[2 * P[0] - P[1]], P, [2 * P[-1] - P[-2]]]; o = []
    for i in range(len(P) - 1):
        a, b, c, d = Q[i:i + 4]
        for t in np.arange(n) / n: o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    o = np.array(o + [P[-1]]); return (o[:, :-1], np.maximum(o[:, -1], .005)) if r is not None else o

def poly2(x, z, pts):
    """Signed distance to a polygon in two coordinates, negative inside."""
    p = np.array(pts, np.float32); n = len(p); x, z = np.broadcast_arrays(x, z); d = np.full(x.shape, 1e9, np.float32); inside = np.zeros(x.shape, bool)
    for i in range(n):
        a, b = p[i], p[i - 1]; e = b - a; wx, wz = x - a[0], z - a[1]; t = np.clip((wx * e[0] + wz * e[1]) / max(e @ e, 1e-9), 0, 1); d = np.minimum(d, (wx - e[0] * t) ** 2 + (wz - e[1] * t) ** 2)
        c = (a[1] > z) != (b[1] > z); inside ^= c & (x < (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1] if b[1] != a[1] else 1e-9) + a[0])
    return np.where(inside, -np.sqrt(d), np.sqrt(d)).astype(np.float32)

def noise(p, scale, seed=0):
    """Smooth value noise for points, -1..1."""
    T = (np.random.default_rng(seed).random((32, 32, 32)) * 2 - 1).astype(np.float32).ravel(); q = np.asarray(p, np.float32) * np.asarray(scale, np.float32) + np.float32(100.3); i = np.floor(q); f = q - i; f = f * f * (3 - 2 * f); i = i.astype(np.int32); o = 0
    X = [((i[..., 0] + a) & 31) << 10 for a in (0, 1)]; Y = [((i[..., 1] + a) & 31) << 5 for a in (0, 1)]; Z = [(i[..., 2] + a) & 31 for a in (0, 1)]; fx, fy, fz = f[..., 0], f[..., 1], f[..., 2]
    for a in (0, 1):
        for b in (0, 1): k = X[a] + Y[b]; u = T[k + Z[0]]; o = o + (u + (T[k + Z[1]] - u) * fz) * ((fx if a else 1 - fx) * (fy if b else 1 - fy))
    return o
