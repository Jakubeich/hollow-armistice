"""Ground, plants, water, smoke and sky. Trees branch like trees and carry single leaves, grass and corn stand as blades and ears, smoke is a
cloud of density and the light comes from a computed atmosphere. Studied on photographs (docs/REFERENCES.md). Metres, +Z up."""
import math, os, tempfile, numpy as np, bpy
import kit, solid
from field import noise, rot, curve
def link(o): bpy.context.scene.collection.objects.link(o); return o
def once(key, f):
    """Mesh made once in a scene and then only placed."""
    k = 'n_' + key
    if k not in bpy.data.meshes: o = f(); me = o.data; me.name = k; bpy.data.objects.remove(o)
    return bpy.data.meshes[k]
def place(me, p, yaw=0.0, s=1.0, tilt=0.0):
    from mathutils import Matrix, Vector
    o = link(bpy.data.objects.new(me.name, me)); o.matrix_world = Matrix.Translation(Vector([float(q) for q in p])) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Scale(s, 4); return o

# ------------------------------------------------------------------ shaders
class G:
    """Short hand for building shader nodes."""
    def __init__(s, m): m.use_nodes = True; s.m, s.t = m, m.node_tree; s.N, s.K = s.t.nodes, s.t.links
    def new(s, kind, **a): n = s.N.new('ShaderNode' + kind); [setattr(n, k, v) for k, v in a.items()]; return n
    def set(s, sock, v):
        if v is None: return
        if hasattr(v, 'is_output'): s.K.new(v, sock)
        elif isinstance(v, (tuple, list, np.ndarray)): v = [float(q) for q in v]; sock.default_value = v if len(v) == len(sock.default_value) else (*v, 1)
        else: sock.default_value = v
    def math(s, op, a, b=0.0, c=None): n = s.new('Math', operation=op); s.set(n.inputs[0], a); s.set(n.inputs[1], b); s.set(n.inputs[2], c); return n.outputs[0]
    def vec(s, op, a, b=None): n = s.new('VectorMath', operation=op); s.set(n.inputs[0], a); s.set(n.inputs[1], b); return n.outputs['Value' if op in ('DOT_PRODUCT', 'LENGTH') else 0]
    def xyz(s, v): n = s.new('SeparateXYZ'); s.K.new(v, n.inputs[0]); return n.outputs
    def join(s, x, y, z=0.0): n = s.new('CombineXYZ'); [s.set(n.inputs[i], q) for i, q in enumerate((x, y, z))]; return n.outputs[0]
    def noise(s, v, scale, detail=6, rough=.6, stretch=None):
        if stretch: q = s.new('Mapping'); q.inputs['Scale'].default_value = stretch; s.K.new(v, q.inputs['Vector']); v = q.outputs[0]
        n = s.new('TexNoise'); s.K.new(v, n.inputs['Vector']); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = rough; return n.outputs[0]
    def ramp(s, v, a, b, lo=0.0, hi=1.0): n = s.new('MapRange', interpolation_type='SMOOTHSTEP'); s.set(n.inputs[0], v); [s.set(n.inputs[i + 1], q) for i, q in enumerate((a, b, lo, hi))]; return n.outputs[0]
    def mix(s, f, a, b, mode='MIX'): n = s.new('Mix', data_type='RGBA', blend_type=mode); s.set(n.inputs[0], f); s.set(n.inputs[6], a); s.set(n.inputs[7], b); return n.outputs[2]
    def bump(s, h, strength=.5, dist=.02, n0=None): n = s.new('Bump'); n.inputs['Strength'].default_value = strength; n.inputs['Distance'].default_value = dist; s.K.new(h, n.inputs['Height']); s.set(n.inputs['Normal'], n0); return n.outputs[0]
    def out(s, col, rough=.8, normal=None, spec=.3, metal=0.0, alpha=None): b = s.N['Principled BSDF'].inputs; s.set(b['Base Color'], col); s.set(b['Roughness'], rough); s.set(b['Normal'], normal); s.set(b['Specular IOR Level'], spec); s.set(b['Metallic'], metal); s.set(b['Alpha'], alpha); return s.m
def material(name, f):
    if name not in bpy.data.materials: g = G(bpy.data.materials.new(name)); f(g)
    return bpy.data.materials[name]
def leafy(name, thin=.35, rough=.55, spec=.25):
    """Colour from the mesh; light also shines through the blade."""
    def f(g): c = g.new('VertexColor', layer_name='Col').outputs[0]; r = g.new('ObjectInfo').outputs['Random']; c = g.mix(1.0, c, g.mix(r, (.80, .84, .78), (1.18, 1.10, 1.0)), 'MULTIPLY'); g.out(c, rough, None, spec); t = g.new('BsdfTranslucent'); g.set(t.inputs[0], g.mix(1.0, c, (1.5, 1.45, .75), 'MULTIPLY')); m = g.new('MixShader'); m.inputs[0].default_value = thin; g.K.new(g.N['Principled BSDF'].outputs[0], m.inputs[1]); g.K.new(t.outputs[0], m.inputs[2]); g.K.new(m.outputs[0], g.N['Material Output'].inputs[0])
    return material(name, f)
def bark(col=(.075, .058, .044)): return material('bark%.3f' % col[0], lambda g: (lambda co: g.out(g.mix(g.ramp(g.noise(co, 9, 7, .7, (1, 1, .22)), .38, .62), tuple(np.array(col) * .35), tuple(np.array(col) * 1.6)), .95, g.bump(g.noise(co, 14, 6, .7, (1, 1, .18)), .9, .03), .15))(g.new('TexCoord').outputs['Object']))

# ------------------------------------------------------------------ trees
def rods(S, m, n=6, name='rods'):
    """One mesh of many tapered rods: (p0, p1, r0, r1)."""
    m = solid.M(m) if isinstance(m, str) else m
    A = np.array([np.r_[a, b, r, q] for a, b, r, q in S], float); a, b, r, q = A[:, :3], A[:, 3:6], A[:, 6], A[:, 7]; d = b - a; d /= np.maximum(np.linalg.norm(d, axis=1), 1e-9)[:, None]; big = ((r > .03) & (np.linalg.norm(b - a, axis=1) > r))[:, None]; a, b = a - d * (r[:, None] * .22) * big, b + d * (q[:, None] * .30) * big; h = np.where(np.abs(d[:, 2:]) < .9, [[0, 0, 1.0]], [[1.0, 0, 0]]); u = np.cross(d, h); u /= np.linalg.norm(u, axis=1)[:, None]; v = np.cross(d, u); t = np.arange(n) * 2 * np.pi / n; c = np.cos(t)[None, :, None] * u[:, None] + np.sin(t)[None, :, None] * v[:, None]; V = np.stack([a[:, None] + c * r[:, None, None], b[:, None] + c * q[:, None, None]], 1).reshape(-1, 3); k = np.arange(len(S))[:, None] * 2 * n; i = np.arange(n)[None]; j = (i + 1) % n; return kit.mesh(name, V, [], np.stack([k + i, k + j, k + n + j, k + n + i], -1).reshape(-1, 4), m, True)
def cards(P, D, W, L, w, col, m, name='leaves', cup=.18):
    """Single leaves: stalk at P, pointing along D, broad side along W."""
    D = D / np.maximum(np.linalg.norm(D, axis=1), 1e-9)[:, None]; W = W - D * (W * D).sum(1)[:, None]; W /= np.maximum(np.linalg.norm(W, axis=1), 1e-9)[:, None]; N = np.cross(D, W); L, w = np.broadcast_to(L, len(P))[:, None], np.broadcast_to(w, len(P))[:, None]; mid = P + D * L * .48; V = np.stack([P, mid + W * w / 2 + N * w * cup, P + D * L - N * L * .10, mid - W * w / 2 + N * w * cup], 1).reshape(-1, 3); k = np.arange(len(P))[:, None] * 4; return kit.mesh(name, V, np.concatenate([k + [0, 1, 2], k + [0, 2, 3]]), None, m, False, np.repeat(col, 4, 0))
def tint(g, n, col, var=.25, warm=.12): col = np.array(col); return np.clip(col[None] * (1 + g.normal(0, var, (n, 1))) * (1 + g.normal(0, warm, (n, 1)) * [[1, .3, -.6]]), .002, 1)
def joined(l, o):
    """Foliage and wood become one mesh, so a tree can be planted a thousand times."""
    with kit.window(): bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in (*(l if isinstance(l, tuple) else (l,)), o)]; bpy.context.view_layer.objects.active = o; bpy.ops.object.join()
    return o
def broadleaf(h=12.0, seed=1, col=(.070, .118, .026), leaf=.15, dense=1.0, snow=False, bare=False, spread=1.0):
    """Oak or lime grown in the open: short bole, heavy limbs, a dome of foliage in masses with the sky showing between them."""
    def make():
        g = np.random.default_rng(seed); S, T = [], []; k = h / 12
        def grow(p, d, L, r, lvl):
            n = 5 if lvl < 2 else 3; q = p
            for i in range(n):
                d = d + g.normal(0, .13 + .03 * lvl, 3) + np.array([0, 0, .05 if lvl else 0]) - np.array([0, 0, .10 if lvl > 3 else 0]); d /= np.linalg.norm(d); e = q + d * L / n; r0, r1 = r * (1 - .55 * i / n), r * (1 - .55 * (i + 1) / n); S.append((q, e, r0, r1)); q = e
                if lvl >= 3: T.append((q, d))
                if lvl < 5 and (i > 0 or lvl > 0) and not (lvl == 0 and i < 2):
                    for _ in range(2 if lvl in (0, 1, 2) else 1): a = np.cross(d, g.normal(0, 1, 3)); a /= np.linalg.norm(a); b = g.uniform(.75, 1.15) if lvl < 2 else g.uniform(.6, 1.0); c = d * math.cos(b) + a * math.sin(b) * spread; c[2] = max(c[2], -.15) + (.12 if lvl == 0 else 0); grow(q, c / np.linalg.norm(c), L * g.uniform(.60, .80) * (.95 if lvl else 1.0), r1 * g.uniform(.52, .68), lvl + 1)
        grow(np.array([0, 0, -.15 * k]), np.array([0, 0, 1.0]), 5.4 * k, .36 * k, 0); S.append((np.array([0, 0, -.2 * k]), np.array([0, 0, .7 * k]), .58 * k, .36 * k)); o = rods(S, bark(), 6); 
        if bare: return o
        P = np.array([p for p, _ in T]); D = np.array([d for _, d in T]); m = max(1, int(62000 * dense / len(P))); P = np.repeat(P, m, 0) + g.normal(0, .27 * k, (len(P) * m, 3)) * [1, 1, .7]; D = np.repeat(D, m, 0) + g.normal(0, .8, P.shape) + [0, 0, -.25]; W = g.normal(0, 1, P.shape); C = tint(g, len(P), col); inner = np.clip(np.linalg.norm((P - P.mean(0)) / P.std(0), axis=1) / 2.2, .45, 1.1); C *= inner[:, None]
        if snow: C = np.where((g.random(len(P)) < .55)[:, None], [[.80, .84, .90]], C * .6)
        l = cards(P, D, W, leaf * k * g.uniform(.7, 1.25, len(P)), leaf * .62 * k, C, leafy('leafm')); return joined(l, o)
    return once(f'tree{h}{seed}{snow}{bare}{leaf}{col[0]:.3f}', make)
def spruce(h=16.0, seed=1, snow=False, col=(.034, .062, .022)):
    """Norway spruce: whorls of boughs that hang and turn up at the tip, with curtains of twigs below them."""
    def make():
        g = np.random.default_rng(seed); S = [(np.array([0, 0, -.2]), np.array([0, 0, h * .5]), h * .016, h * .010), (np.array([0, 0, h * .5]), np.array([0, 0, h]), h * .010, .01)]; P, D, W, L = [], [], [], []; z = h * .06
        while z < h * .985:
            f = z / h; R = (h * .235 * (1 - f) ** .95 + .03) * (1 + .14 * math.sin(z * 2.1 + seed) * math.sin(z * .9)); n = int(6 + 2 * (1 - f)); a0 = g.random() * 6.28
            for i in range(n):
                a = a0 + i * 6.283 / n + g.normal(0, .18); l = R * g.uniform(.58, 1.15); u = np.array([math.cos(a), math.sin(a), 0]); s = np.linspace(0, 1, 6); dz = (-.42 * s + .30 * s ** 3) * l * (1 - f * .75) + f ** 3 * l * .7 * s; Q = np.array([0, 0, z]) + u * (s * l)[:, None] + np.c_[0 * s, 0 * s, dz]; [S.append((Q[j], Q[j + 1], .018 * (1 - j / 6) + .003, .018 * (1 - (j + 1) / 6) + .003)) for j in range(5)]; c = max(6, int(l / .085)); t = np.linspace(.12, 1, c); q = np.stack([np.interp(t, s, Q[:, k]) for k in range(3)], 1); v = np.array([-u[1], u[0], 0])
                for sd in (-1, 1): P.append(q); D.append(u * .62 + sd * v * .75 + np.c_[0 * t, 0 * t, -.42 - .25 * g.random(c)]); W.append(np.tile([0, 0, 1.0], (c, 1)) + g.normal(0, .5, (c, 3))); L.append((.20 + .30 * l * (1 - t) ** .7 * .5 + .08) * g.uniform(.7, 1.2, c) * min(1, .30 + 5 * (1 - f)))
                P.append(q); D.append(u * .35 + np.c_[g.normal(0, .3, c), g.normal(0, .3, c), -.9 + 0 * t]); W.append(np.tile(v, (c, 1))); L.append((.16 + .10 * l * (1 - t)) * g.uniform(.6, 1.2, c) * min(1, .30 + 5 * (1 - f))); P.append(q[-1:]); D.append((u + [0, 0, .1])[None]); W.append(v[None]); L.append(np.array([.22]))
            z += h * .017 * g.uniform(.8, 1.2) * (1 - f * .4)
        o = rods(S, bark((.060, .044, .034)), 5); P, D, W, L = map(np.concatenate, (P, D, W, L)); C = tint(g, len(P), col, .22, .10); C *= np.clip(.45 + np.hypot(P[:, 0], P[:, 1]) / (h * .17 * (1 - P[:, 2] / h) + .15) * .65, .35, 1.15)[:, None]
        if snow: C = np.where((g.random(len(P)) < .62)[:, None], [[.80, .84, .90]], C)
        l = cards(P, D, W, L, L * .24, C, leafy('needlem', .10, .7, .15), cup=.05); return joined(l, o)
    return once(f'spruce{h}{seed}{snow}', make)
def palm(h=9.0, seed=1):
    def make():
        g = np.random.default_rng(seed); q = curve([(0, 0, -.2), (h * .03, 0, h * .35), (h * .10, .02 * h, h * .72), (h * .16, .03 * h, h)]); S = [(q[i], q[i + 1], .17 - .05 * i / len(q), .17 - .05 * (i + 1) / len(q)) for i in range(len(q) - 1)]; top = q[-1]; P, D, W, L = [], [], [], []
        for i in range(24):
            a = i * 2.4 + g.normal(0, .1); e = 1.15 - 1.75 * i / 24; u = np.array([math.cos(a), math.sin(a), 0]); l = h * .34 * g.uniform(.85, 1.1); s = np.linspace(0, 1, 9); Q = top + u * (np.sin(s * 1.35) / 1.35 * l * math.cos(e * .8))[:, None] + np.c_[0 * s, 0 * s, (s * math.sin(e) - .75 * s ** 2) * l]; [S.append((Q[j], Q[j + 1], .022 * (1 - j / 9) + .004, .022 * (1 - (j + 1) / 9) + .004)) for j in range(8)]; t = np.linspace(.12, 1, 46); p = np.stack([np.interp(t, s, Q[:, k]) for k in range(3)], 1); dd = np.gradient(p, axis=0); dd /= np.linalg.norm(dd, axis=1)[:, None]; v = np.array([-u[1], u[0], 0])
            for sd in (-1, 1): P.append(p); D.append(dd * .55 + sd * v * .8 + np.c_[0 * t, 0 * t, -.35 - .2 * g.random(46)]); W.append(dd); L.append(h * .085 * np.sin(np.clip(t * 1.05, 0, 1) * np.pi * .93 + .12) + .05)
        o = rods(S, bark((.13, .11, .085)), 8); P, D, W, L = map(np.concatenate, (P, D, W, L)); l = cards(P, D, W, L, .045 + 0 * L, tint(g, len(P), (.060, .105, .028), .2), leafy('leafm'), cup=.3); return joined(l, o)
    return once(f'palm{h}{seed}', make)

# ------------------------------------------------------------------ blades
def blades(n, size, h, w, col, seed=1, lean=.45, dry=0.0, name='blades', clump=0):
    """Patch of grass: bent blades of three pieces."""
    def make():
        g = np.random.default_rng(seed); P = np.c_[g.uniform(-size / 2, size / 2, (n, 2)), np.zeros(n) - .02]
        if clump: c = g.uniform(-size / 2, size / 2, (clump, 2)); P[:, :2] = c[g.integers(clump, size=n)] + g.normal(0, size * .045, (n, 2))
        H = h * g.uniform(.45, 1.15, n); a = g.random(n) * 6.283; l = np.abs(g.normal(0, lean, n)); D = np.c_[np.cos(a), np.sin(a), 0 * a]; W = np.c_[-np.sin(a), np.cos(a), 0 * a] * (w * g.uniform(.6, 1.2, n))[:, None] / 2; V = []
        for t, k in ((0, 1), (.4, .9), (.75, .6), (1, .04)): c = P + D * (H * l * t ** 2)[:, None] + np.c_[0 * a, 0 * a, H * t * np.sqrt(np.clip(1 - (l * t) ** 2 * .5, .2, 1))]; V += [c - W * k, c + W * k]
        V = np.stack(V, 1).reshape(-1, 3); k = np.arange(n)[:, None] * 8; Q = np.concatenate([k + [i, i + 1, i + 3, i + 2] for i in (0, 2, 4)]); C = tint(g, n, col, .25); d = g.random(n) < dry; C[d] = tint(g, d.sum(), (.30, .22, .09), .2); C = np.repeat(C, 8, 0) * np.tile(np.repeat([.35, .75, 1.05, 1.15], 2), n)[:, None]; return kit.mesh(name, V, [], Q, leafy('bladem', .30, .6, .2), False, C)
    return once(f'bl{n}{size}{h}{w}{col[0]:.3f}{seed}{dry}{lean}{clump}', make)
def corn(n=70, size=.75, seed=1, h=.95, name='corn'):
    """Ripe wheat: stalk, two rows of plump spikelets, awns, a dry leaf."""
    def make():
        g = np.random.default_rng(seed); S, P, D, W, L, B = [], [], [], [], [], []; V, T, C = [], [], []; oc = np.array([[0, 0, -1], [1, 0, 0], [0, 1, 0], [-1, 0, 0], [0, -1, 0], [0, 0, 1.0]]); tr = np.array([[0, 2, 1], [0, 3, 2], [0, 4, 3], [0, 1, 4], [5, 1, 2], [5, 2, 3], [5, 3, 4], [5, 4, 1]])
        for i in range(n):
            p = np.r_[g.uniform(-size / 2, size / 2, 2), 0]; a = g.random() * 6.283; l = abs(g.normal(.10, .08)); H = h * g.uniform(.86, 1.08); u = np.array([math.cos(a), math.sin(a), 0]); q = [p + u * l * t * t * H + [0, 0, H * t] for t in (0, .5, .85, 1)]; [S.append((q[j], q[j + 1], .0021, .0019)) for j in range(3)]; d = q[3] - q[2]; d = d / np.linalg.norm(d) + u * .25; d /= np.linalg.norm(d); v = np.cross(d, g.normal(0, 1, 3)); v /= np.linalg.norm(v); w = np.cross(d, v)
            for j in range(9):
                for s in (-1, 1):
                    c = q[3] + d * (.005 + j * .0095 + (.0045 if s > 0 else 0)) + u * (j / 9) ** 2 * .015 + v * s * .0052; e = d + v * s * .35; e /= np.linalg.norm(e); f = np.cross(e, w); k = 1.0 if 1 < j < 7 else .8; V.append(c + (oc[:, :1] * v * .0046 + oc[:, 1:2] * w * .0052 + oc[:, 2:] * e * .0082) * k); P.append(c + e * .006); D.append(e + g.normal(0, .08, 3)); W.append(w); L.append(g.uniform(.045, .07))
            if g.random() < .7: B.append((q[1] + (q[2] - q[1]) * g.random() * .6, u * g.choice((-1, 1)) + g.normal(0, .5, 3) + [0, 0, -.2]))
        o = rods(S, material('straw', lambda g_: g_.out((.40, .27, .095), .6)), 3); k = len(V); v = np.concatenate(V); t = (np.arange(k)[:, None, None] * 6 + tr[None]).reshape(-1, 3); a = kit.mesh('ears', v, t, None, leafy('earm', .15, .6), True, np.repeat(tint(g, k, (.46, .29, .095), .16), 6, 0)); P, D, W = map(np.array, (P, D, W)); b = cards(P, D, W, np.array(L), .0009, tint(g, k, (.50, .35, .13), .1), leafy('earm', .15, .6), cup=0); q, e = np.array([x for x, _ in B]), np.array([x for _, x in B]); c = cards(q, e, g.normal(0, 1, q.shape), g.uniform(.12, .22, len(q)), .009, tint(g, len(q), (.36, .25, .10), .2), leafy('earm', .15, .6)); return joined((a, b, c), o)
    return once(f'corn{n}{size}{seed}{h}', make)
def scatter(meshes, spots, height=None, s=(.8, 1.25), seed=1):
    """Places the given meshes at (x, y) spots at random size and turn."""
    g = np.random.default_rng(seed); spots = np.array(spots, float).reshape(-1, 2); z = height(spots[:, 0], spots[:, 1]) if height else 0 * spots[:, 0]; return [place(meshes[int(g.integers(len(meshes)))], (x, y, q), g.uniform(0, 360), g.uniform(*s)) for (x, y), q in zip(spots, z)]
def seen(n, seed=1, near=1.0, far=60.0, lens=36, cam=(0, -8), wide=1.12, power=1.7):
    """Random points on the ground inside the camera's view, denser in front."""
    g = np.random.default_rng(seed); d = near + (far - near) * g.random(n) ** power; return np.c_[cam[0] + g.uniform(-1, 1, n) * d * 18 / lens * wide, cam[1] + d]

# ------------------------------------------------------------------ ground
def earth(name, base, patch, k=1.0, wet=0.0, bump=.6, grain=1.0):
    """Soil with patches of a second colour, small stones and clods."""
    def f(g):
        co = g.new('TexCoord').outputs['Object']; a, b = np.array(base), np.array(patch); n1 = g.noise(co, .22 * k, 8, .65); n2 = g.noise(co, 2.6 * k, 8, .7); c = g.mix(g.ramp(n1, .40, .60), tuple(a), tuple(b)); c = g.mix(g.ramp(n2, .35, .68), g.mix(1.0, c, (.60, .58, .55), 'MULTIPLY'), g.mix(1.0, c, (1.35, 1.32, 1.25), 'MULTIPLY')); v = g.new('TexVoronoi'); g.K.new(co, v.inputs['Vector']); v.inputs['Scale'].default_value = 11 * k; c = g.mix(g.ramp(v.outputs[0], .12, .30, .35 * grain, 0), c, tuple(a * 1.7 + .02)); h = g.math('ADD', g.math('MULTIPLY', n2, 1.0), g.math('MULTIPLY', g.noise(co, 17 * k, 5, .7), .35)); g.out(c, g.ramp(n1, .35, .6, .95 - .6 * wet, .95), g.bump(h, bump, .10 / k), .25)
    return material(name, f)
SOILS = dict(dirt=((.120, .083, .052), (.085, .058, .036)), mud=((.060, .042, .028), (.036, .026, .018)), meadow=((.050, .062, .020), (.085, .082, .030)), stubble=((.235, .165, .070), (.135, .098, .050)), sand=((.43, .30, .165), (.36, .245, .13)), snow=((.72, .76, .82), (.64, .69, .76)), gravel=((.165, .150, .128), (.115, .104, .088)), rock=((.150, .142, .130), (.090, .086, .080)), moss=((.072, .066, .026), (.115, .062, .026)), jungle=((.030, .034, .012), (.045, .032, .016)), cinder=((.062, .056, .050), (.095, .084, .072)))
def soil(n): return earth('soil_' + n, *SOILS[n], wet=.8 if n == 'mud' else .3 if n == 'jungle' else 0, bump=.25 if n in ('snow', 'sand') else .7, grain=0 if n in ('snow', 'sand') else 1.0)
def land(m, h, x=(-90, 90), y=(-12, 260), nx=300, ny=360, power=2.0, colors=None):
    """Ground seen from the front, finer near the viewer. h(X, Y) gives the height."""
    t = np.linspace(-1, 1, nx); u = np.linspace(0, 1, ny) ** power; Y = y[0] + u * (y[1] - y[0]); wide = .35 + .65 * u; X = (t[:, None] * wide[None]) * (x[1] - x[0]) / 2 + (x[0] + x[1]) / 2; Y = np.broadcast_to(Y[None], X.shape); V = np.stack([X, Y, h(X, Y)], -1).reshape(-1, 3); i = np.arange((nx - 1) * ny).reshape(nx - 1, ny)[:, :-1]; return kit.mesh('ground', V, [], np.stack([i, i + ny, i + ny + 1, i + 1], -1).reshape(-1, 4), soil(m) if isinstance(m, str) else m, True, colors(V) if colors else None)
def fbm(X, Y, s, seed=1, n=5, gain=.5, ridge=False):
    P = np.stack([X, Y, 0 * X + 3.3], -1); o = 0; a = 1.0
    for i in range(n): q = noise(P, s * 2.03 ** i, seed + i); o = o + a * (1 - 2 * np.abs(q) if ridge else q); a *= gain
    return o
def island(m, r=26.0, z=0.0, seed=1, rough=.05, edge=.30, second=None, mix=None, shape=4.0):
    """Piece of ground under a building that fades out towards its edge."""
    n = 220; t = np.linspace(-1, 1, n); X, Y = np.meshgrid(t * r, t * r, indexing='ij'); d = (np.abs(X / r) ** shape + np.abs(Y / r) ** shape) ** (1 / shape) + fbm(X, Y, 5 / r, seed, 3) * .06; f = np.clip((1 - d) / edge, 0, 1); f = f * f * (3 - 2 * f); Z = z + fbm(X, Y, .5, seed + 3, 4) * rough; i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1]; w = np.clip(mix(X, Y), 0, 1) if mix is not None else 0 * X
    A, B = SOILS[m], SOILS[second or m]
    def mat(g):
        co = g.new('TexCoord').outputs['Object']; vc = g.new('VertexColor', layer_name='Col'); s = g.new('SeparateColor'); g.K.new(vc.outputs[0], s.inputs[0]); n1 = g.noise(co, .25, 8, .65); n2 = g.noise(co, 2.2, 8, .7); k = g.ramp(g.math('ADD', s.outputs[0], g.math('MULTIPLY', g.math('SUBTRACT', n2, .5), .5)), .40, .60); q = g.ramp(n1, .4, .6); c = g.mix(k, g.mix(q, A[0], A[1]), g.mix(q, B[0], B[1])); c = g.mix(g.ramp(n2, .35, .68), g.mix(1.0, c, (.62, .60, .57), 'MULTIPLY'), g.mix(1.0, c, (1.3, 1.28, 1.22), 'MULTIPLY')); g.out(c, .93, g.bump(g.math('ADD', n2, g.math('MULTIPLY', g.noise(co, 14, 5, .7), .4)), .7, .12), .2, alpha=s.outputs[1])
    return kit.mesh('island', np.stack([X, Y, Z], -1).reshape(-1, 3), [], np.stack([i, i + n, i + n + 1, i + 1], -1).reshape(-1, 4), material(f'island_{m}_{second}', mat), True, np.c_[w.ravel(), f.ravel(), 0 * w.ravel()])
def rockmesh(seed=1, sharp=.5):
    """Weathered boulder: broken planes, rounded edges."""
    def make():
        g = np.random.default_rng(seed); n = 40; t = np.linspace(0, 2 * np.pi, n * 2, endpoint=False); q = np.linspace(.02, np.pi - .02, n); d = np.stack([np.sin(q)[:, None] * np.cos(t), np.sin(q)[:, None] * np.sin(t), np.cos(q)[:, None] * np.ones(len(t))], -1); r = np.full(d.shape[:2], 1.25)
        for _ in range(16): v = g.normal(0, 1, 3); v /= np.linalg.norm(v); r = np.minimum(r, g.uniform(.72, 1.05) / np.maximum(d @ v, .05))
        P = d.reshape(-1, 3); r = r.ravel() * (1 + noise(P, 2.5, seed) * .05 + noise(P, 7, seed + 1) * .025 + noise(P, 18, seed + 2) * .010); V = P * r[:, None] * [1, .8, .62]; m = n * 2; i = np.arange((n - 1) * m).reshape(n - 1, m); j = np.roll(i, -1, 1); return kit.mesh('rock', V, [], np.stack([i, i + m, j + m, j], -1).reshape(-1, 4), earth('stone', (.17, .16, .145), (.105, .10, .092), 1.4, bump=.5), True)
    return once(f'rock{seed}', make)
def ripples(name='water', col=(.012, .026, .030), scale=1.0, strength=.35, mudd=False):
    def f(g): co = g.new('TexCoord').outputs['Object']; h = g.math('ADD', g.noise(co, .9 * scale, 4, .5, (1, .55, 1)), g.math('MULTIPLY', g.noise(co, 4.5 * scale, 3, .5, (1, .6, 1)), .22)); g.out((.075, .058, .036) if mudd else col, .06, g.bump(h, strength, .25 / scale), .5)
    return material(name, f)
def pool(x0, x1, y0, y1, z=0.0, **k): return kit.mesh('pool', np.array([[x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z]]), [], [(0, 1, 2, 3)], ripples(**k), False)

# ------------------------------------------------------------------ smoke, sky, air
def plume(p, height=20.0, r=1.0, wind=.5, spread=.22, seed=1, col=(.02, .019, .018), dens=3.0, n=72, fade=.55, dirn=0.0, white=False):
    """Smoke or steam rising from p: billows torn by turbulence, thinner as they drift."""
    import openvdb as vdb
    H = height; W = r + spread * H; drift = wind * H; L = drift + 2 * W; vox = max(L, H, 2 * W) / n / 1.15; nx, ny, nz = int((L + W) / vox), int(2.6 * W / vox), int((H + W * .8) / vox); x, y, z = np.meshgrid(np.arange(nx) * vox - W * 1.2, np.arange(ny) * vox - 1.3 * W, np.arange(nz) * vox, indexing='ij'); P = np.stack([x, y, z], -1); s = 1 / (r * 1.6 + .10 * H)
    q = P + np.stack([noise(P, s * .9, seed), noise(P, s * .9, seed + 1), noise(P, s * .9, seed + 2)], -1) * (.12 * W + .22 * spread * z)[..., None]; t = np.clip(q[..., 2] / H, 0, 1.3); cx = drift * t ** 1.5; R = r * .8 + (W - r * .8) * t ** .8; d = np.sqrt((q[..., 0] - cx) ** 2 + (q[..., 1]) ** 2) / R; b = noise(P, s * 1.6, seed + 3) * .5 + np.abs(noise(P, s * 3.3, seed + 4)) * .55 + np.abs(noise(P, s * 7, seed + 5)) * .28 + np.abs(noise(P, s * 14, seed + 6)) * .14; D = np.clip((1.05 - d - b * (.55 + .5 * t)) * 3.2, 0, 1) * np.clip(1.12 - t, 0, 1) ** fade * np.clip(z / (r * .5) + .4, 0, 1); D = D.astype(np.float32)
    grid = vdb.FloatGrid(); grid.copyFromArray(D, tolerance=.004); grid.transform = vdb.createLinearTransform(voxelSize=vox); grid.name = 'density'; grid.gridClass = vdb.GridClass.FOG_VOLUME; path = os.path.join(tempfile.mkdtemp(prefix='plume'), 'p.vdb'); vdb.write(path, grids=[grid]); v = bpy.data.volumes.new('plume'); v.filepath = path; o = link(bpy.data.objects.new('plume', v))
    def mat(g): N = g.N; N.remove(N['Principled BSDF']); a = g.new('VolumePrincipled'); a.inputs['Color'].default_value = (*((.86, .87, .88) if white else (.32, .30, .28)), 1); a.inputs['Density'].default_value = dens / r * (.5 if white else 1.0); a.inputs['Anisotropy'].default_value = .25; g.K.new(a.outputs[0], N['Material Output'].inputs['Volume'])
    v.materials.append(material(f'smoke{white}{dens / r:.2f}', mat)); from mathutils import Matrix, Vector; o.matrix_world = Matrix.Translation(Vector([float(k) for k in p])) @ Matrix.Rotation(math.radians(dirn), 4, 'Z') @ Matrix.Translation(Vector((-W * 1.2, -1.3 * W, 0))); q = math.radians(dirn); o['reach'] = [p[0] + math.cos(q) * drift * .75, p[1] + math.sin(q) * drift * .75, p[2] + H * .95]; return o
def air(d=.0025, y=(-20, 420), x=300, z=60, col=(.80, .87, 1.0)):
    """Haze that dims what is far away."""
    def mat(g): N = g.N; N.remove(N['Principled BSDF']); a = g.new('VolumeScatter'); a.inputs['Color'].default_value = (*col, 1); a.inputs['Density'].default_value = d; a.inputs['Anisotropy'].default_value = .45; g.K.new(a.outputs[0], N['Material Output'].inputs['Volume'])
    o = solid.box((0, sum(y) / 2, z / 2 - 5), (2 * x, y[1] - y[0], z), material('air', mat), 0); o.name = 'air'; return o
def sky(az=-55.0, el=22.0, k=1.0, clouds=.5, cover=.50, dust=1.5, sun=1.0, scale=1.0, soft=.6, grey=0.0, warm=None):
    """Computed atmosphere with clouds that lie in a layer; az = 0 is behind the viewer, positive to the right; the sun lamp matches the sky."""
    w = bpy.context.scene.world; w.use_nodes = True; nt = w.node_tree; g = G.__new__(G); g.t, g.N, g.K = nt, nt.nodes, nt.links; b = g.N['Background']; t = g.new('TexSky'); kinds = [i.identifier for i in t.bl_rna.properties['sky_type'].enum_items]; t.sky_type = next(q for q in ('MULTIPLE_SCATTERING', 'NISHITA', 'SINGLE_SCATTERING') if q in kinds); t.sun_disc = False; t.sun_elevation = math.radians(el); t.sun_rotation = math.radians(180 - az)
    for q in ('dust_density', 'aerosol_density'):
        if hasattr(t, q): setattr(t, q, dust)
    a, e = math.radians(az), math.radians(el); S = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)]); co = g.new('TexCoord').outputs['Generated']; q = g.xyz(co); z = g.math('ADD', g.math('MAXIMUM', q[2], 0.0), .09); P = g.join(g.math('DIVIDE', q[0], z), g.math('DIVIDE', q[1], z)); P2 = g.vec('ADD', P, tuple(S * [.16, .16, 0])); n = lambda v: g.math('ADD', g.math('MULTIPLY', g.noise(v, .42 * scale, 9, .56), .8), g.math('MULTIPLY', g.noise(v, 1.7 * scale, 7, .6), .2)); n1, n2 = n(P), n(P2); c0 = .62 - .28 * cover; m = g.ramp(n1, c0, c0 + .16 * soft + .03); lit = g.ramp(g.math('SUBTRACT', n1, n2), -.05, .07, .30, 1.0); lowsun = np.clip(el / 30, 0, 1); W = np.array(warm) if warm else np.array([1.0, .70 + .27 * lowsun, .46 + .50 * lowsun]); B = 1.15 * (.35 + .65 * lowsun) * 8; cl = g.mix(lit, tuple(np.array([.36, .40, .47]) * B * .55), tuple(W * B)); sk = g.mix(grey, t.outputs[0], (3.2, 3.5, 3.9)) if grey else t.outputs[0]; col = g.mix(g.math('MULTIPLY', g.math('MULTIPLY', m, clouds), g.ramp(q[2], .004, .05)), sk, cl); g.K.new(col, b.inputs[0]); b.inputs[1].default_value = .13 * k
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = 6.0 * sun * k * (.45 + .55 * lowsun); l.angle = math.radians(.8 + 14 * grey); l.color = tuple(np.array([1.0, .66 + .28 * lowsun, .36 + .50 * lowsun])); o = link(bpy.data.objects.new('sun', l)); from mathutils import Vector; o.rotation_euler = Vector(S).to_track_quat('Z', 'Y').to_euler(); return S
