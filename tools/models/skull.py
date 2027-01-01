"""The shape of a head: anatomical landmarks (centimetres) joined by a smooth surface.
Origin between the eyes at the depth of the ears, +Y where the face looks, +Z up. The numbers are average distances of
grown men, checked against measured police photographs from the front and from the side (docs/REFERENCES.md)."""
import numpy as np

CENTRE = np.array([0, 0, -1.0])
# rows by height: z, then (x, y) from the middle of the face to the back of the head. The nose, lids, lips and ears are added later.
ROWS = [
    (11.35, [(0, -2.2)]), (10.9, [(0, 1.9), (2.7, -2.2), (0, -5.6)]),
    (9.8, [(0, 4.9), (2.4, 4.1), (4.3, 1.2), (5.05, -2.4), (4.0, -5.8), (0, -8.3)]),
    (8, [(0, 6.75), (2.5, 6.2), (4.6, 4.2), (6.0, 1.4), (6.6, -2.4), (6.1, -5.8), (3.9, -8.5), (0, -9.7)]),
    (6, [(0, 7.95), (2.4, 7.5), (4.4, 6.1), (6.0, 3.3), (7.0, -0.4), (7.35, -3.2), (6.8, -6.4), (4.4, -9.2), (0, -10.6)]),
    (4, [(0, 8.65), (2.2, 8.3), (4.2, 7.2), (5.7, 4.9), (6.6, 2.0), (7.3, -1.0), (7.55, -3.4), (7.0, -6.6), (4.5, -9.6), (0, -11.0)]),
    (2.0, [(0, 9.15), (1.4, 9.05), (2.7, 8.6), (4.1, 7.55), (5.25, 6.1), (6.1, 4.1), (6.7, 1.6), (7.3, -1.2), (7.5, -3.4), (6.9, -6.7), (4.4, -9.6), (0, -10.9)]),
    (0.2, [(0, 8.35), (1.5, 7.3), (3.1, 7.1), (4.7, 6.45), (5.8, 5.0), (6.55, 3.0), (6.95, 0.6), (7.25, -2), (7.1, -4.3), (6.4, -7.0), (4.1, -9.4), (0, -10.4)]),
    (-2, [(0, 8.3), (1.6, 7.7), (3.0, 7.35), (4.5, 6.55), (5.7, 5.0), (6.55, 3.0), (7.0, 1.0), (6.95, -2), (6.5, -4.8), (5.6, -7.2), (3.6, -8.9), (0, -9.7)]),
    (-4, [(0, 8.9), (1.9, 8.2), (3.2, 7.55), (4.5, 6.45), (5.6, 4.8), (6.3, 2.8), (6.6, .5), (6.55, -2), (6.1, -4.6), (5.1, -6.8), (0, -9.0)]),
    (-6, [(0, 9.1), (1.4, 8.75), (2.6, 7.9), (3.9, 6.55), (4.9, 4.8), (5.7, 2.6), (6.1, 0), (6.05, -2.4), (5.5, -5), (0, -8.6)]),
    (-8, [(0, 8.7), (1.4, 8.25), (2.6, 7.3), (3.7, 6.0), (4.6, 4.3), (5.25, 2.2), (5.55, 0.0), (5.35, -2.2)]),
    (-9.7, [(0, 8.75), (1.2, 8.45), (2.3, 7.5), (3.2, 5.95), (3.9, 4.1), (4.45, 1.9)]),
    (-10.95, [(0, 8.1), (1.25, 7.7), (2.1, 6.4), (2.85, 4.5)]),
    (-11.45, [(0, 6.2), (1.9, 4.8)]), (-11.6, [(0, 3.4), (2.6, 2.0)]), (-10.6, [(4.0, 0.8)]), (-12.6, [(0, 0)]), (-12.5, [(3.4, -2.2), (0, -5)]), (-9.5, [(4.6, -4.4)])]

def landmarks(p):
    """Moves the average landmarks to the build of one person."""
    P = np.array([(x, y, z) for z, r in ROWS for x, y in r], float); x, y, z = P.T; W, L, F = p['width'], p['length'], p['fat']; old = np.clip((p['age'] - 40) / 35, 0, 1); g = lambda a, s: np.exp(-(a / s) ** 2)
    front = np.clip((y + 1) / 5, 0, 1); low = np.clip((-z - 1) / 5, 0, 1); nx = x * (W * (1 - low) + low * (.925 + (W - 1) * .5) * (1 + np.clip(p['jaw'] - 1, -.25, .3) * .38)); ny = y.copy(); nz = np.where(z < 0, z * L, z * (1 + (L - 1) * .4)); side = np.clip(x / 3, 0, 1)
    # flesh gathers on the cheeks, the jaw and under the chin
    c = np.exp(-(np.maximum(np.abs(z + 5.5) - 2.2, 0) / 3.4) ** 2) * side; nx += F * c * .60 * np.clip(x / 5, 0, 1) * np.clip((7 - y) / 5, .3, 1); ny += F * g(x - 4, 2.4) * g(z + 5, 3.4) * front * .38; u = g(z + 12.2, 1.6) * np.clip((y + 3) / 5, 0, 1); nz -= F * u * .22; ny += F * u * .10; jl = g(z + 10, 1.8) * g(y - 4, 3) * side; nx += F * jl * .5; nz -= F * jl * .35
    # old faces sink at the temples and under the cheekbones and sag along the jaw
    h = .16 + p['cheek'] * .55 + old * .20 * max(0, 1 - F); m = g(y - 3.2, 3.2) * g(z + 4.9, 2.6) * side; nx += m * .26; ny += g(x - 4.6, 1.6) * g(z + 5.4, 2.2) * front * .30; s = g(x - 4.6, 1.7) * g(z + 5.4, 2.2) * front; nx -= h * s * .8; ny -= h * s * .85; nx -= (.12 + old * .2) * g(z - 2.6, 1.8) * g(y - 4.4, 2.2) * (x > 4); sag = old * g(z + 9, 1.6) * g(y - 5, 2.2) * side; nx += sag * .22; nz -= sag * .25
    # chin, forehead, brow
    ch = g(z + 10.3, 1.7) * g(x, 2.6) * front; ny += (p['chin'] + .10) * ch; nx *= 1 + (p['chinw'] - 1) * .55 * g(z + 10.3, 1.7) * front; nz += np.clip((z - 2) / 9, 0, 1) * p['forehead'] * .9; ny += p['brow'] * .32 * g(z - 1.9, 1.1) * g(x - 2, 2.4) * front
    return np.c_[nx, ny, nz]

def surface(p, n=181):
    """Distance from CENTRE for every direction: lat-long table made by radial basis functions on the landmarks."""
    P = landmarks(p); P = np.r_[P, P[P[:, 0] > 0] * [-1, 1, 1]]; d = P - CENTRE; r = np.linalg.norm(d, axis=1); d /= r[:, None]
    ker = lambda c: np.maximum(2 - 2 * c, 0) ** 1.5; A = ker(d @ d.T) + np.eye(len(d)) * 3e-4; Q = np.c_[np.ones(len(d)), d]; M = np.block([[A, Q], [Q.T, np.zeros((4, 4))]]); w = np.linalg.solve(M, np.r_[r, np.zeros(4)])
    th = np.linspace(0, np.pi, n); ph = np.linspace(-np.pi, np.pi, 2 * n); T, H = np.meshgrid(th, ph, indexing='ij'); D = np.stack([np.sin(T) * np.sin(H), np.sin(T) * np.cos(H), np.cos(T)], -1).reshape(-1, 3); R = ker(D @ d.T) @ w[:-4] + np.c_[np.ones(len(D)), D] @ w[-4:]; return R.reshape(n, 2 * n).astype(np.float32)

def fill(f, p):
    """Writes the skull into an empty distance field, slab by slab: the whole grid at once would need gigabytes."""
    R = surface(p); n = R.shape[0]; gt, gh = np.gradient(R, np.pi / (n - 1), 2 * np.pi / (2 * n - 1)); s = np.maximum(np.sin(np.linspace(0, np.pi, n)), .05)[:, None]; slope = np.minimum(np.sqrt(1 + (gt ** 2 + (gh / s) ** 2) / R ** 2), 2.2).astype(np.float32); X, y, z = f.grid(); y, z = (y - CENTRE[1]).astype(np.float32), (z - CENTRE[2]).astype(np.float32)
    for k in range(0, len(X), 12):
        x = (X[k:k + 12] - CENTRE[0]).astype(np.float32); r = np.sqrt(x * x + y * y + z * z) + 1e-6; t = np.arccos(np.clip(z / r, -1, 1)) * ((n - 1) / np.pi); h = (np.broadcast_to(np.arctan2(x, y), r.shape) + np.pi) * ((2 * n - 1) / (2 * np.pi))
        i = np.clip(t.astype(np.int32), 0, n - 2); j = np.clip(h.astype(np.int32), 0, 2 * n - 2); a, b = t - i, h - j; S = R[i, j] * (1 - a) * (1 - b) + R[i + 1, j] * a * (1 - b) + R[i, j + 1] * (1 - a) * b + R[i + 1, j + 1] * a * b; f.v[k:k + 12] = (r - S) / slope[i, j]
