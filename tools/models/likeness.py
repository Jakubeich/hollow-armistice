"""Likeness: the face of a person is measured on a photograph (76 points found by the Vision framework of macOS), turned into the
space of the model and the finished head is bent until the same points lie where they lie on the photograph.
Only the measured numbers are kept (faces.json); no picture ever becomes a part of the game."""
import json, os, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
PARTS = [('contour', 17), ('le', 6), ('re', 6), ('lb', 6), ('rb', 6), ('nose', 8), ('crest', 6), ('mid', 10), ('lips', 14), ('inner', 6), ('lp', 1), ('rp', 1)]
N = sum(n for _, n in PARTS)
def flat(face): return np.array([q for k, _ in PARTS for q in face[k]], float)
def rotation(yaw, pitch, roll):
    a, b, c = yaw, pitch, roll; X = np.array([[1, 0, 0], [0, np.cos(b), -np.sin(b)], [0, np.sin(b), np.cos(b)]]); Z = np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]]); Y = np.array([[np.cos(c), 0, np.sin(c)], [0, 1, 0], [-np.sin(c), 0, np.cos(c)]]); return Y @ X @ Z
def view(P):
    """The camera stands in front of the face: right in the picture is -x, down is -z."""
    return np.c_[-P[:, 0], -P[:, 2]]
FIRST = {k: sum(n for _, n in PARTS[:i]) for i, (k, _) in enumerate(PARTS)}
def pairs():
    """Which point is the mirror image of which."""
    out = np.arange(N); F = FIRST; own = dict(contour=list(range(16, -1, -1)), nose=[0, 7, 6, 5, 4, 3, 2, 1], crest=[0, 1, 2, 3, 5, 4], lips=[6, 5, 4, 3, 2, 1, 0, 13, 12, 11, 10, 9, 8, 7], inner=[2, 1, 0, 5, 4, 3])
    for k, q in own.items(): out[F[k]:F[k] + len(q)] = np.array(q) + F[k]
    for x, y, n in (('le', 're', 6), ('lb', 'rb', 6), ('lp', 'rp', 1)): out[F[x]:F[x] + n] = np.arange(n) + F[y]; out[F[y]:F[y] + n] = np.arange(n) + F[x]
    return out
class Shape:
    """Fits head turn and proportions together. The prior (how faces differ and which measures go together) is learnt from the photographs themselves."""
    def __init__(s, views):
        # the model seen from known angles gives every point its place in space, and how the finder errs when the head turns
        s.yaws = np.array([v['yaw'] for v in views], float); O = [flat(v) for v in views]; k = views[0]['scale']; X = np.zeros((N, 3)); cam = [views[0]['centre']] * len(O)     # the head turns around the middle of the picture
        for _ in range(1):
            for i in range(N):
                A, b = [], []
                for y, o, c in zip(s.yaws, O, cam): R = rotation(np.radians(y), 0, 0); A += [-R[0], -R[2]]; b += [(o[i, 0] - c[0]) / k, (o[i, 1] - c[1]) / k]
                X[i] = np.linalg.solve(np.array(A).T @ np.array(A) + np.diag([1e-6, 2e-2, 1e-6]), np.array(A).T @ np.array(b) + np.array([0, 2e-2 * 6, 0]))
        s.pair = pairs(); s.X = (X + X[s.pair] * [-1, 1, 1]) / 2; s.err = np.array([(o - np.array(c)) / k - view(s.X @ rotation(np.radians(y), 0, 0).T) for y, o, c in zip(s.yaws, O, cam)]); q = np.argsort(s.yaws); s.yaws, s.err = s.yaws[q], s.err[q]
        # free numbers: one triple for every pair of points, two for a point on the middle line
        s.B = np.zeros((N * 3, 0)); cols = []
        for i in range(N):
            j = s.pair[i]
            if j < i: continue
            for a in range(3):
                c = np.zeros((N, 3)); c[i, a] = 1; c[j, a] = -1 if a == 0 else 1
                if i == j and a == 0: continue
                cols.append(c.ravel())
        s.B = np.array(cols).T; D = np.linalg.norm(s.X[:, None] - s.X[None], axis=2); K3 = np.kron(.45 ** 2 * np.exp(-(D / 3.5) ** 2) + .12 ** 2 * np.eye(N), np.diag([1, .5, 1])); P = np.linalg.pinv(s.B); s.C = P @ K3 @ P.T; s.mu = np.zeros(s.B.shape[1])
        w = np.concatenate([np.full(n, dict(contour=.13, lb=.16, rb=.16, crest=.20, mid=.20, lp=.12, rp=.12, inner=.14).get(k, .11)) for k, n in PARTS]); s.sig = np.repeat(w, 2)
    def save(s, f): np.savez(f, X=s.X, B=s.B, C=s.C, mu=s.mu, sig=s.sig, yaws=s.yaws, err=s.err)
    @classmethod
    def load(c, f): s = object.__new__(c); s.__dict__.update({k: v for k, v in np.load(f).items()}); s.pair = pairs(); return s
    def measure(s, o):
        q = s.pose(s.target(s.mu), o)
        for _ in range(6): u, _v = s.shape(o, q); q = s.pose(s.target(u), o, q)
        T = s.target(u); c = np.array([0, s.X[:, 1].mean(), 0]); k = np.sqrt(((s.X[:, [0, 2]] - s.X[:, [0, 2]].mean(0)) ** 2).sum() / ((T[:, [0, 2]] - T[:, [0, 2]].mean(0)) ** 2).sum()); return (T - c) * k + c, q
    def bias(s, yaw):
        y = np.clip(np.degrees(yaw), s.yaws[0], s.yaws[-1]); i = min(np.searchsorted(s.yaws, y, 'right') - 1, len(s.yaws) - 2); f = (y - s.yaws[i]) / (s.yaws[i + 1] - s.yaws[i]); return s.err[i] * (1 - f) + s.err[i + 1] * f
    def project(s, T, q): return q[3] * (view(T @ rotation(*q[:3]).T) + s.bias(q[0])) + q[4:6]
    def pose(s, T, o, q=None):
        w = 1 / s.sig.reshape(-1, 2); w = w.copy(); w[:17] *= .4
        def solve(q):
            lam = 1e-2; r = ((s.project(T, q) - o) * w / q[3]).ravel(); e = r @ r
            for _ in range(40):
                J = np.zeros((len(r), 6))
                for a, h in enumerate((1e-3, 1e-3, 1e-3, q[3] * 1e-3, 1e-1, 1e-1)): p = q.copy(); p[a] += h; J[:, a] = (((s.project(T, p) - o) * w / q[3]).ravel() - r) / h
                H = J.T @ J; H[1, 1] += (1 / .10) ** 2; g = J.T @ r; g[1] += q[1] / .10 ** 2; st = np.linalg.solve(H + lam * np.diag(np.diag(H)), -g); p = q + st; p[0] = np.clip(p[0], -1.2, 1.2); r2 = ((s.project(T, p) - o) * w / p[3]).ravel(); e2 = r2 @ r2
                if e2 < e: done = e - e2 < 1e-6 * e; q, r, e, lam = p, r2, e2, lam * .4
                else: lam *= 4; done = lam > 1e6
                if done: break
            return q, e
        if q is not None: return solve(q)[0]
        k = np.ptp(o[17:29, 0]) / 8.8; c = o[17:41].mean(0); return min((solve(np.array([y, 0, 0, k, *c])) for y in (-.7, -.35, 0, .35, .7)), key=lambda t: t[1])[0]
    def shape(s, o, q):
        """The most likely proportions for the measured points when the turn of the head is known."""
        R = rotation(*q[:3]); L = np.array([[-R[0]], [-R[2]]]).reshape(2, 3); A = np.einsum('ab,nbk->nak', L, s.B.reshape(N, 3, -1)).reshape(N * 2, -1); y = (((o - q[4:6]) / q[3]) - s.bias(q[0]) - view(s.X @ R.T)).ravel(); sig = s.sig * (1 + .5 * abs(np.sin(q[0])) * np.repeat(np.arange(N) < 17, 2))
        W = A / sig[:, None] ** 2; V = np.linalg.inv(W.T @ A + np.linalg.inv(s.C)); return V @ (W.T @ y + np.linalg.solve(s.C, s.mu)), V
    def target(s, u): return s.X + (s.B @ u).reshape(N, 3)
    def learn(s, O, rounds=12, say=print):
        q = [None] * len(O); u = [s.mu] * len(O)
        for r in range(rounds):
            q = [s.pose(s.target(a), o, b) for a, o, b in zip(u, O, q)]; res = [s.shape(o, b) for o, b in zip(O, q)]; u = [a for a, _ in res]; U = np.array(u)
            # the overall size cannot be told from a picture: every head gets the same distance of its points from their centre
            f = []
            for a in U: T = s.target(a); f.append(np.sqrt(((s.X[:, [0, 2]] - s.X[:, [0, 2]].mean(0)) ** 2).sum() / ((T[:, [0, 2]] - T[:, [0, 2]].mean(0)) ** 2).sum()))
            P = np.linalg.pinv(s.B); U = np.array([P @ ((s.target(a) - [0, s.X[:, 1].mean(), 0]) * k + [0, s.X[:, 1].mean(), 0] - s.X).ravel() for a, k in zip(U, f)]); q = [np.r_[b[:3], b[3] / k, b[4:]] for b, k in zip(q, f)]; u = list(U)
            s.mu = np.median(U, 0); s.C = np.cov((U - s.mu).T) * .9 + np.mean([v for _, v in res], 0) * .9 + np.eye(len(s.mu)) * .03 ** 2; e = [np.sqrt((((s.project(s.target(a), b) - o) / b[3])[17:] ** 2).mean()) for a, b, o in zip(u, q, O)]; say('round', r, 'median error cm', round(float(np.median(e)), 3), 'worst', round(float(max(e)), 2))
        return q, u, e

def slit(T):
    """Height of the open eye against its width."""
    e = T[FIRST['le']:FIRST['le'] + 6]; return float((e[1, 2] + e[2, 2] - e[4, 2] - e[5, 2]) / 2 / (e[0, 0] - e[3, 0]))

# ------------------------------------------------------------------ bending the finished head
FACES = os.path.join(HERE, 'faces.json')
def anchors():
    """The neck, the back and the crown of the head stay where they are."""
    A = [(x, y, z) for z in (-17, -20) for x, y in ((0, 2), (4, 0), (-4, 0), (5, -5), (-5, -5), (0, -9))] + [(x, y, z) for z in (-9, -3, 3, 8) for x, y in ((0, -10), (6, -7), (-6, -7))]; return np.array(A, float)
class Bend:
    def __init__(s, centres, move):
        A = anchors(); s.c = np.r_[centres, A].astype(np.float32); d = np.r_[move, np.zeros_like(A)]; K = -np.linalg.norm(s.c[:, None] - s.c[None], axis=2).astype(float); n = len(s.c); M = np.block([[K - np.eye(n) * .35, np.ones((n, 1))], [np.ones((1, n)), np.zeros((1, 1))]]); s.w = np.linalg.solve(M, np.r_[d, np.zeros((1, 3))]).astype(np.float32)
    def __call__(s, v):
        out = np.array(v, np.float32)
        for i in range(0, len(out), 20000): q = out[i:i + 20000]; k = np.sqrt(np.maximum((q ** 2).sum(1)[:, None] + (s.c ** 2).sum(1)[None] - 2 * q @ s.c.T, 0)); out[i:i + 20000] = q - k @ s.w[:-1] + s.w[-1]
        return out
ANGLES = np.array([0, 18, 36, 54, 70.])
def outline(mask, o, q):
    """How far the head with its hair reaches from the middle of the eyes, upwards and to both sides (cm, by angle). mask: picture of the person's outline, o: points in the pixels of the mask."""
    c = np.r_[o[17:29]].mean(0); h, w = mask.shape; out = []
    for a in ANGLES:
        for s in (-1, 1):
            t = np.radians(s * a) - q[2]; d = np.array([np.sin(t), -np.cos(t)]); k = np.arange(4, 22, .04) * q[3]; x, y = (c[None] + k[:, None] * d).T; ins = (x > 2) & (x < w - 3) & (y > 2) & (y < h - 3); n = len(k) if ins.all() else int(np.argmin(ins)); v = mask[y[:n].astype(int), x[:n].astype(int)] < 128
            out.append(float(k[np.argmax(v)] / q[3]) if v.any() else None)
    return out
def outline_gap(a, b):
    """Mean difference of two outlines for every angle; a side that is missing or torn in one of them does not count."""
    d = np.array([np.nan if x is None or y is None or min(x, y) < 5.5 or abs(x - y) > 3.5 else x - y for x, y in zip(a, b)]).reshape(-1, 2); n = (~np.isnan(d)).sum(1); return np.where(n > 0, np.nansum(d, 1) / np.maximum(n, 1), 0)
def pgm(f):
    b = open(f, 'rb').read(); _, wh, _m, d = b.split(b'\n', 3); w, h = map(int, wh.split()); return np.frombuffer(d, np.uint8).reshape(h, w)
def smooth(up):
    """Heads are round: one torn measure must not make a corner."""
    u = np.array(up, float); m = np.array([np.median(u[max(0, i - 1):i + 2]) if 0 < i < 4 else u[i] for i in range(5)]); m[0] = np.clip(m[0], m[1] - .25, m[1] + .35)
    for i in (1, 2, 3, 4): m[i] = np.clip(m[i], m[i - 1] - .7, m[i - 1] + .55)
    return m
def scalp(up):
    """The top of the head grows or shrinks along the measured outline."""
    c, d = [], []
    for a, r, k in zip(np.radians(ANGLES), (11.35, 10.9, 9.8, 8.6, 7.7), up):
        for s in ((-1, 1) if a else (1,)):
            n = np.array([s * np.sin(a), 0, np.cos(a)]); c += [n * r + [0, -2.4, 0], n * r * .90 + [0, 2.6, 0], n * r * .92 + [0, -6.6, 0]]; d += [n * k, n * k * .85, n * k * .8]
    return np.array(c), np.array(d)
LIPS = np.arange(FIRST['lips'], FIRST['lp'])
MOUTH = np.r_[np.arange(5, 9) + FIRST['mid'], LIPS]
def sunk(d):
    """One photograph hardly tells how deep the mouth lies: it stays near the line from the nose to the chin. Returns the shift forward."""
    line = (d[np.arange(8) + FIRST['nose'], 1].mean() + d[7:10, 1].mean()) / 2; r = d[LIPS[:14], 1].mean() - line; return float(np.clip(r, -.45, .7) - r)
def part(q):
    """Under a moustache the finder guesses: the lips may not cross, and neither is thinner than a lip can be. Returns the correction."""
    z = q[:, 2].copy(); up, low, a, b = np.array([1, 3, 5]), np.array([11, 10, 9]), np.array([14, 15, 16]), np.array([19, 18, 17])     # left, middle, right
    seam = (z[a] + z[b]) / 2; z[a], z[b] = seam + .03, seam - .03
    z[up] = np.maximum(z[up], seam + [.30, .34, .30]); z[low] = np.minimum(z[low], seam - [.44, .55, .44])
    for i, j in ((2, (1, 3)), (4, (3, 5))): z[i] = max(z[i], z[list(j)].mean() + .04)
    for i, o, k, n in ((0, 13, 12, 0), (6, 7, 8, 2)): m = (z[o] + seam[n]) / 2; z[i], z[k] = max(z[i], m + .16), min(z[k], m - .24)     # towards the corners
    out = np.zeros_like(q); out[:, 2] = z - q[:, 2]; return out
def settle(centres, move, up=(0, 0, 0, 0, 0)):
    """An eye moves as a whole (its opening is a matter of the lids); the flesh below the jaw goes with the jaw."""
    c, d = np.array(centres, float), np.array(move, float)
    for a, b in (('le', 'lp'), ('re', 'rp')): i = np.r_[np.arange(6) + FIRST[a], FIRST[b]]; d[i] = d[i].mean(0)
    # brows turn less than the finder thinks: too steep they look angry
    for a in ('lb', 'rb'): i = np.arange(6) + FIRST[a]; z = d[i, 2]; d[i, 2] = z.mean() + (z - z.mean()) * .45
    d[MOUTH, 1] += sunk(d)
    d[LIPS] += part(c[LIPS] + d[LIPS])
    j = np.arange(4, 13); e = d[j] * [.8, .8, 1]; sc, sd = scalp(up); return np.r_[c, c[j] * [.88, 1, 1] + [0, -3.4, -1.3], sc], np.r_[d, e, sd]
def tilt(v, pitch, roll):
    """Nods and leans the head over the neck (degrees); the collar stays level."""
    o = np.array([0, -3.5, -12.5]); w = np.clip((v[:, 2] + 17.5) / 7.5, 0, 1); w = (w * w * (3 - 2 * w))[:, None]; R = rotation(0, np.radians(pitch), np.radians(roll)); return v + ((v - o) @ R.T + o - v) * w
def bend_scene(centres, move, up=(0, 0, 0, 0, 0), pitch=0, roll=0, volume=False):
    """Everything that belongs to the head follows it: skin, eyes, hair, beard, glasses, hat."""
    import bpy
    g = Bend(*settle(centres, move, up)) if len(centres) else (lambda v: v)
    up = smooth(up)     # the outline is that of the hair: the skull follows only as far as skulls differ
    lo, hi = np.array([-1.5, -1.4, -1.1, -.7, -.5]), np.array([1.1, 1.0, .8, .5, .3]); k = g
    if len(centres): k = Bend(*settle(centres, move, np.clip(up, lo, hi))); g = Bend(*settle(centres, move, np.clip(up, lo, hi + ([1.1, 1.1, .9, .5, .1] if volume == 1 else [1.2, 1.2, 1.4, 1.4, 1.0] if volume else [.3, .3, .3, .2, 0]))))
    b = lambda v, hair: tilt((g if hair else k)(v), pitch, roll).astype(np.float32)
    for o in bpy.context.scene.objects:
        if o.type == 'MESH': p = o.data.vertices; key = 'co'
        elif o.type == 'CURVES': p = o.data.points; key = 'position'
        else: continue
        v = np.zeros(len(p) * 3, np.float32); p.foreach_get(key, v); p.foreach_set(key, b(v.reshape(-1, 3), o.name.startswith('hair')).ravel()); o.data.update() if o.type == 'MESH' else o.data.update_tag()
