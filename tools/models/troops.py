"""Soldiers, civilians and horses. Limbs have the lengths of real bones, wool folds where a joint bends it, webbing follows the body and hands
close round whatever they hold; the faces come from the model used for the portraits. Studied on photographs of infantry in full marching
order (docs/REFERENCES.md). Metres, +Y forward, +X the right-hand side."""
import math, numpy as np, bpy
from field import Field, smin, smax, rot, noise, curve
import solid, kit
from solid import *
def fine(): return solid.FINE
solid.PAL.update(helmet='#42422f', cloth='#5d5539', cloth2='#5b5a48', web='#7d7355', winter='#c9c8c0', skin='#a37861', boots='#33241a', horse='#3d2415', hoof='#1b1714', shirt='#cfcabb', suit='#33343a', suit2='#4a4238', suit3='#2b3340', felt='#3a352e', tan='#4a2f1c', dress='#3d4a4e', dress2='#5a3a30', dress3='#5c5240', scarf='#8a7d68', stocking='#8a6a55', nurse='#c4c1b6'); solid.ROUGH.update(helmet=.86, web=.95, boots=.68, horse=.50, hoof=.6, shirt=.9, suit=.95, suit2=.95, suit3=.95, felt=.95, tan=.5); solid.WORN |= {'helmet'}; solid.GRITTY.update(web=(140, .4), cloth=(230, .30), cloth2=(230, .3), suit=(260, .25), suit2=(260, .25), suit3=(260, .25), winter=(200, .3), felt=(200, .2), boots=(24, .15), horse=(60, .10), skin=(50, .08), helmet=(120, .15))
solid.BUDGET = dict(cloth=700, skin=170, leather=130, boots=110, helmet=150, canvas=170, web=36, horse=1300, hoof=60, dark=120)
def put(f, m, n=0):
    P, t, q = f.mesh(); o = kit.mesh('body', P, t, q, M(m), True); f.v[:] = 9
    if not fine(): d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, (n or solid.BUDGET.get(m, 260)) / max(1, len(t) + 2 * len(q)))
    return o
def limb(f, pts, r, k=.03): f.path([tuple(p) for p in pts], r, k)
def place(objs, loc, R):
    from mathutils import Matrix, Vector
    m = Matrix.Translation(Vector([float(x) for x in loc])) @ Matrix(np.array(R).tolist()).to_4x4(); bpy.context.view_layer.update()
    for o in objs: o.matrix_world = m @ o.matrix_world
def since(f): a = set(bpy.context.scene.objects); f(); return [o for o in bpy.context.scene.objects if o not in a]

# ------------------------------------------------------------------ heads
FACES = [dict(age=24, width=.97, jaw=1.04, brow=.2, hair='crew', haircol='brown', cheek=.35, nose=1.02), dict(age=33, width=1.0, jaw=1.1, brow=.45, hair='crew', haircol='darkbrown', nose=1.1, hump=.3, deep=.3, beard='stubble'), dict(age=21, width=.95, length=1.02, jaw=.96, hair='short', haircol='blond', noseup=.2, eyes='blue', skin='ruddy'), dict(age=29, width=1.02, length=.97, jaw=1.12, hair='crew', haircol='brown', nose=.95, tache='normal', chin=.3)]
WOMEN = [dict(age=31, hair='woman', haircol='brown', lip=1.1), dict(age=46, hair='bun', haircol='darkgrey', fat=.2), dict(age=24, hair='woman', haircol='blond', eyes='blue', lip=1.15)]
def who_(k): return WOMEN[(k - 100) % len(WOMEN)] if k >= 100 else FACES[k % len(FACES)]
def face(c, R, k=0, hat=True):
    """Head of the portrait model, scaled to metres; every face is built once in a scene."""
    import heads
    from mathutils import Matrix
    key = f'face{k}{int(bool(hat))}'; got = [o for o in bpy.context.scene.objects if o.get('face') == key]; one = got[0].get('make') if got else None; got = [o for o in got if o.get('make') == one]
    if got: new = [o.copy() for o in got]; [bpy.context.scene.collection.objects.link(o) for o in new]
    else:
        def build():
            rng = np.random.default_rng(k); hf, p, m = heads.head({**who_(k), **({'hair': ('side', 'back', 'wave')[k % 3]} if not hat and k < 100 else {}), 'cap': 'x' if hat else '', 'yaw': 0}, HEAD); v, t, q = hf.mesh(); tr = np.r_[t, q[:, [0, 1, 2]], q[:, [0, 2, 3]]]; v = heads.lines(v.astype(np.float64), hf.grad(v), p, m).astype(np.float32); keep = v[:, 2] > -16.5; kit.mesh('head', v, tr[keep[tr].all(1)], None, flesh(heads), True, heads.skin_colours(v, p, m)); heads.eyeballs(p, m, kit.mat('eye', rough=.06, attr='Col', coat=1.0, spec=.6)); heads.grow(hf, v, tr, p, m, rng, (.22 if hat else .9) * (1 if HEAD < .15 else .4))
        new = since(build)
    n = str(len(bpy.data.objects)); T = Matrix.Translation([float(x) for x in c]) @ Matrix(np.array(R).tolist()).to_4x4() @ Matrix.Scale(.01, 4)
    for o in new: o['face'] = key; o['make'] = n; o.matrix_world = T
def flesh(heads):
    """Skin of the portraits; light sinks into it by millimetres although the head is modelled in centimetres."""
    m = heads.skin_material(); N = m.node_tree.nodes; N['Principled BSDF'].inputs['Subsurface Scale'].default_value *= .01
    for n in N:
        if n.type == 'BUMP': n.inputs['Distance'].default_value *= .01
    return m
def head(c, look=0.0, hat='helmet', cl='cloth', h=None, k=0, nod=0.0):
    """c is the point between the eyes, at the depth of the ears."""
    c = np.array(c, float); R = rot(0, 0, look) @ rot(-nod); at = lambda p: c + R @ np.array(p, float)
    if fine(): face(c, R, k, hat not in ('none',))
    else:
        f = Field(c - .24, c + .24, .02); f.ell(at((0, -.015, .035)), (.076, .096, .092), .02, R=R); f.ell(at((0, .025, -.055)), (.056, .066, .066), .03, R=R); f.cone(at((0, .088, .012)), at((0, .112, -.03)), .010, .015, .014); f.cone(at((0, -.02, -.06)), at((0, -.03, -.19)), .054, .060, .02); put(f, 'skin')
    g = Field(c - [.24, .26, .1], c + [.24, .28, .26], .0045 if fine() else .02); x, y, z = g.grid(); X, Y, Z = (R[0, a] * (x - c[0]) + R[1, a] * (y - c[1]) + R[2, a] * (z - c[2]) for a in (0, 1, 2)); th = .0032 if fine() else .012
    def dome(r, o, flare=0.0, cut=None, thick=th):
        e = np.exp(-(np.clip(Z - cut, 0, 9) / .020) ** 2) * flare; k0 = np.sqrt((X / (r[0] * (1 + e))) ** 2 + ((Y - o[0]) / (r[1] * (1 + e))) ** 2 + ((Z - o[1]) / r[2]) ** 2); return smax(np.abs((k0 - 1) * min(r)) - thick, cut - Z, .003)
    if hat == 'helmet':
        # steel shell: low over the ears, higher at the brow, a turned rim
        cut = .034 - .036 * np.clip((.075 - Y) / .10, 0, 1) - .006 * np.clip((-.05 - Y) / .06, 0, 1); g.v = np.broadcast_to(dome((.113, .136, .110), (-.018, .046), .075, cut), g.v.shape).astype(np.float32).copy(); o = put(g, 'helmet')
        if fine(): [tube([at((s * .088, -.004, .012)), at((s * .074, .018, -.055)), at((s * .036, .052, -.112)), at((0, .060, -.120))], .0045, 'web', 6) for s in (-1, 1)]; box(at((-.050, .043, -.095)), (.016, .008, .012), 'metal', .002, R @ rot(20, 0, 30))
        return
    if hat in ('cap', 'mountain'):
        cut = .050 - .018 * np.clip((.06 - Y) / .16, 0, 1); a = dome((.088, .112, .100), (-.018, .040), .03, cut, th * 1.3); top = np.sqrt((X / .104) ** 2 + ((Y + .022) / .128) ** 2 + ((Z - .108) / .030) ** 2); v = smin(a, (top - 1) * .03, .016); v = np.maximum(v, -(np.sqrt((X / .078) ** 2 + ((Y + .018) / .101) ** 2 + ((Z - .040) / .080) ** 2) - 1) * .078)
        vis = np.maximum(np.abs(Z - .046 + np.clip(Y - .07, 0, 1) * .42) - th, np.sqrt((X / .078) ** 2 + ((Y - .055) / .098) ** 2) * .09 - .09); vis = np.maximum(vis, .055 - Y); g.v = smin(v, vis, .006).astype(np.float32); put(g, cl)
    elif hat == 'garrison': a = np.maximum(np.abs(X) - .070 * np.clip(1 - np.abs((Y + .02) / .135) ** 3, 0, 1) ** .6 * np.clip(1 - (Z - .04) / .13, .1, 1), np.maximum(.045 - Z, Z - .125 + ((Y + .02) / .12) ** 2 * .02)); g.v = a.astype(np.float32); put(g, cl)
    elif hat == 'beret': a = np.sqrt(((X - .022) / .130) ** 2 + ((Y + .022) / .135) ** 2 + ((Z - .102 + (X - .02) * .24) / .034) ** 2); b = np.sqrt((X / .087) ** 2 + ((Y + .018) / .110) ** 2 + ((Z - .070) / .036) ** 2); g.v = np.maximum(smin((a - 1) * .034, (b - 1) * .036, .022), .040 - Z).astype(np.float32); put(g, 'red')
    elif hat == 'para':
        cut = .028 - .030 * np.clip((.07 - Y) / .10, 0, 1); g.v = np.broadcast_to(dome((.112, .134, .110), (-.018, .046), .0, cut, th * 1.4), g.v.shape).astype(np.float32).copy(); put(g, 'helmet'); [tube([at((s * .092, -.005, .010)), at((s * .070, .028, -.070)), at((0, .058, -.118))], .006, 'web', 6) for s in (-1, 1)] if fine() else None
    elif hat == 'hat':
        a = np.sqrt((X / (.092 - np.clip(Z - .05, 0, 1) * .16)) ** 2 + ((Y + .018) / (.114 - np.clip(Z - .05, 0, 1) * .14)) ** 2) * .09 - .09; a = smax(a, Z - .158 + .022 * np.exp(-(X / .022) ** 2), .012); a = np.maximum(a, .052 - Z); br = np.maximum(np.abs(Z - .054 - np.clip(np.abs(X) - .09, 0, 1) * .32 + np.clip(Y - .1, 0, 1) * .15) - th, np.sqrt((X / .148) ** 2 + ((Y + .012) / .172) ** 2) * .15 - .15); g.v = smin(a, br, .006).astype(np.float32); put(g, 'felt'); turn(at((0, -.018, .058)), at((0, -.018, .086)), [(0, .1035), (1, .1005)], 'black', 32, caps=False) if fine() else None
    elif hat == 'scarf': # headscarf tied under the chin
        a = np.sqrt((X / .094) ** 2 + ((Y + .022) / .118) ** 2 + ((Z - .034) / .108) ** 2); b = np.sqrt((X / .086) ** 2 + ((Y + .022) / .088) ** 2 + ((Z + .055) / .105) ** 2); v = smin((a - 1) * .094, (b - 1) * .086, .03); open_ = np.sqrt((X / .066) ** 2 + ((Z + .018) / .098) ** 2) * .07 - .07; v = np.maximum(v, -np.maximum(open_, .012 - Y)); v = np.maximum(v, -(np.sqrt((X / .080) ** 2 + ((Y + .010) / .104) ** 2 + ((Z - .012) / .110) ** 2) - 1) * .080) if fine() else v; v = v + np.sin(Z * 95 + X * 30 + Y * 60) * .0016; g.v = np.maximum(v, -.095 - Z).astype(np.float32); put(g, 'scarf')
    elif not fine(): g.ell(at((0, -.025, .050)), (.084, .104, .088), 0, R=R); g.v = np.maximum(g.v, (.03 + (Y - .02) * .5 - Z)).astype(np.float32); put(g, 'dark')

# ------------------------------------------------------------------ poses: hips (y, z), feet (x, y, lift, toe-down angle), knees point towards, lean, shoulder turn, rifle (centre, up, left) or hands
POSE = {
 'walk': dict(hip=.915, foot=((.07, .40, .015, -14), (-.09, -.36, .115, 42)), knee=((.10, .6, .5), (-.10, .4, .4)), lean=7, twist=-8, look=6, gun=((.01, .30, 1.13), 20, 52)),
 'walk2': dict(hip=.915, foot=((.09, -.36, .115, 42), (-.07, .40, .015, -14)), knee=((.10, .4, .4), (-.10, .6, .5)), lean=7, twist=6, look=-8, gun=((.01, .30, 1.13), 22, 50)),
 'stand': dict(hip=.955, foot=((.14, .04, 0, 0), (-.12, -.02, 0, 0)), knee=((.16, .6, .5), (-.14, .6, .5)), lean=0, twist=0, look=14, gun=((.00, .23, 1.10), 34, 62)),
 'idle': dict(hip=.955, foot=((.13, .05, 0, 0), (-.11, -.02, 0, 0)), knee=((.16, .6, .5), (-.14, .6, .5)), lean=0, twist=0, look=8, hr=(-.262, .05, .845), hl=(.265, .03, .850)),
 'talk': dict(hip=.955, foot=((.12, -.02, 0, 0), (-.13, .06, 0, 0)), knee=((.16, .6, .5), (-.14, .6, .5)), lean=1, twist=8, look=-10, hr=(-.20, .34, 1.20), hl=(.262, .02, .850)),
 'up': dict(hip=.955, foot=((.13, .05, 0, 0), (-.12, -.04, 0, 0)), knee=((.16, .6, .5), (-.14, .6, .5)), lean=-2, twist=-6, look=4, nod=-6, hr=(-.262, .06, .850), hl=(.24, .20, 1.93)),
 'hold': dict(hip=.955, foot=((.12, .03, 0, 0), (-.12, -.02, 0, 0)), knee=((.16, .6, .5), (-.14, .6, .5)), lean=2, twist=0, look=0, nod=12, hr=(-.10, .30, 1.13), hl=(.10, .30, 1.13)),
 'go': dict(hip=.920, foot=((.07, .34, .010, -10), (-.08, -.30, .075, 32)), knee=((.10, .6, .5), (-.10, .4, .4)), lean=5, twist=-6, look=4, hr=(-.25, .22, .88), hl=(.26, -.20, .89)),
 'go2': dict(hip=.920, foot=((.08, -.30, .075, 32), (-.07, .34, .010, -10)), knee=((.10, .4, .4), (-.10, .6, .5)), lean=6, twist=6, look=-5, nod=5, hr=(-.265, -.04, .85), hl=(.265, .02, .85)),
 'sit': dict(hip=.52, foot=((.13, .46, 0, 0), (-.13, .44, 0, 0)), knee=((.14, .9, 1.2), (-.14, .9, 1.2)), lean=6, twist=0, look=0, hr=(-.16, .40, .74), hl=(.16, .42, .74)),
 'write': dict(hip=.52, foot=((.13, .40, 0, 0), (-.13, .44, 0, 0)), knee=((.14, .9, 1.2), (-.14, .9, 1.2)), lean=14, twist=0, look=0, nod=22, hr=(-.10, .48, .83), hl=(.20, .44, .82)),
 'aim': dict(hip=.485, foot=((.15, -.40, .035, 72), (-.13, .42, 0, 0)), knee=((.13, .3, -.5), (-.16, .8, .9)), lean=11, twist=26, look=2, nod=6, tuck=(.055, .055), gun=((.100, .715, 1.075), 0, 2)),
 'ride': dict(hip=1.60, foot=((.33, .12, .84, -6), (-.33, .12, .84, -6)), knee=((.40, .9, 1.4), (-.40, .9, 1.4)), lean=3, twist=0, look=0, hr=(-.07, .40, 1.72), hl=(.07, .40, 1.72)),
 'crew': dict(hip=.485, foot=((.15, -.40, .035, 72), (-.13, .42, 0, 0)), knee=((.13, .3, -.5), (-.16, .8, .9)), lean=16, twist=0, look=0, hr=(-.17, .50, .92), hl=(.17, .50, .96))}
def two(a, b, l1, l2, hint):
    """Joint between a and b for bones of given lengths, bent towards the hint."""
    a, b, hint = (np.array(q, float) for q in (a, b, hint)); d = b - a; L = np.linalg.norm(d); u = d / L; L2 = min(L, (l1 + l2) * .999); x = (l1 ** 2 - l2 ** 2 + L2 ** 2) / (2 * L2); h = math.sqrt(max(l1 ** 2 - x ** 2, 0)); n = hint - a; n = n - u * (n @ u); n /= max(np.linalg.norm(n), 1e-6); return a + u * x * L / L2 + n * h
def crease(f, segs, seed=0, all_=.0022):
    """Folds of cloth: rings pressed together near a bent joint, long soft ones between. segs: (a, b, radius, depth at a, depth at b, rings per metre)."""
    I = np.nonzero(np.abs(f.v) < .022); X = np.stack([f.ax[k][I[k]] for k in range(3)], -1).astype(np.float64); d = noise(X * [1, 1, .55], 11, seed + 3) * .0034 + noise(X, 30, seed + 5) * all_ * .6
    for n, (a, b, r, da, db, q) in enumerate(segs):
        a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); u = (b - a) / L; s = (X - a) @ u; p = X - a - s[:, None] * u; w = np.exp(-np.clip(np.linalg.norm(p, axis=1) / r - 1.15, 0, 9) ** 2 * 18) * np.clip((s + .05) / .05, 0, 1) * np.clip((L + .05 - s) / .05, 0, 1); t = np.clip(s / L, 0, 1)
        if not w.any(): continue
        amp = da * np.exp(-(t / .34) ** 2) + db * np.exp(-((1 - t) / .34) ** 2); g = noise(p * 13 + u * (s + noise(X, 7, seed + n) * .075)[:, None] * q, 1, seed + 17 * n); w = w * np.clip(.75 + noise(X, 9, seed + n + 40) * 1.6, 0, 1.5); d += w * amp * (np.abs(g) * 2.0 - .55)
    f.v[I] += d.astype(np.float32)
def soft(c, s, R, m, r=.018, puff=.006, h=None, seed=0):
    """Canvas bag: a box with round edges that bulges a little."""
    c = np.array(c, float)
    if not fine(): return box(c, s, m, 0, R)
    s = np.array(s, float) / 2; e = np.linalg.norm(s) + .03; f = Field(c - e, c + e, h or .0055); x, y, z = f.grid(); q = [np.abs(R[0, k] * (x - c[0]) + R[1, k] * (y - c[1]) + R[2, k] * (z - c[2])) for k in range(3)]; b = [np.clip(1 - (q[(k + 1) % 3] / s[(k + 1) % 3]) ** 2, 0, 1) * np.clip(1 - (q[(k + 2) % 3] / s[(k + 2) % 3]) ** 2, 0, 1) * puff for k in range(3)]; w = [q[k] - s[k] + r - b[k] for k in range(3)]; f.v = (np.sqrt(sum(np.clip(a, 0, 9) ** 2 for a in w)) + np.minimum(np.maximum(np.maximum(w[0], w[1]), w[2]), 0) - r).astype(np.float32); I = np.nonzero(np.abs(f.v) < .015); X = np.stack([f.ax[k][I[k]] for k in range(3)], -1); f.v[I] += (noise(X, 16, seed) * .003 + noise(X, 40, seed + 1) * .0005).astype(np.float32); return put(f, m)
def strap(P, N, w, t, m, closed=False):
    """Flat band through points with normals."""
    P, N = np.array(P, float), np.array(N, float); T = np.roll(P, -1, 0) - np.roll(P, 1, 0)
    if not closed: T[0], T[-1] = P[1] - P[0], P[-1] - P[-2]
    W = np.cross(N, T); W /= np.linalg.norm(W, axis=1)[:, None]; R = [[P[i] + W[i] * a * w / 2 + N[i] * b for a, b in ((-1, -.002), (1, -.002), (1, t), (-1, t))] for i in range(len(P))]; return loft(R + R[:1] if closed else R, m, 0, not closed, smooth=50)
def grip(c, ax, up, r=.024, s=1, m='skin'):
    """Hand closed round a bar: ax runs along the bar, up points from the palm through the bar."""
    c, ax, up = (np.array(q, float) for q in (c, ax, up)); ax /= np.linalg.norm(ax); up = up - ax * (up @ ax); up /= np.linalg.norm(up); sd = np.cross(ax, up) * s; f = Field(c - .12, c + .12, .0042 if fine() else .018); P = lambda a, b, d: c + ax * a + sd * b + up * d
    if not fine(): f.ell(c - up * .01, (.042, .045, .042), .02); return put(f, m, 36)
    f.cone(P(-.030, -.006, -r - .013), P(.030, -.006, -r - .013), .015, .015, .014); f.cone(P(-.028, -.030, -r + .002), P(.026, -.030, -r + .002), .013, .013, .014)
    for i, l in enumerate((.92, 1.0, .97, .82)):
        a = .033 - i * .0215; A = [math.radians(q) for q in (-100, -45, 10, 10 + 62 * l)]; Q = [P(a + .003 * j, math.cos(q) * (r + .009), math.sin(q) * (r + .009)) for j, q in enumerate(A)]; f.path([tuple(q) for q in Q], [.0105, .0098, .0088, .0078], .004)
    f.path([tuple(q) for q in (P(.020, -.030, -r), P(.045, -r - .010, .000), P(.062, -r * .55, r + .006))], [.0135, .011, .0088], .008); return put(f, m)
def boot(A, pitch, yaw, m='boots'):
    """Ankle boot with a thick sole; A is the ankle."""
    R = rot(0, 0, yaw) @ rot(-pitch); A = np.array(A, float); f = Field(A - .24, A + .24, .0055 if fine() else .022); x, y, z = f.grid(); X, Y, Z = (R[0, a] * (x - A[0]) + R[1, a] * (y - A[1]) + R[2, a] * (z - A[2]) for a in (0, 1, 2)); Z = Z + .085; q = lambda *p: tuple(A + R @ (np.array(p, float) - [0, 0, .085]))
    f.cone(q(0, -.005, .155), q(0, -.012, .085), .046, .045, .02); f.ell(q(0, -.045, .050), (.037, .046, .048), .02, R=R); f.cone(q(0, .012, .082), q(0, .105, .046), .040, .033, .03); f.ell(q(0, .135, .038), (.043, .058, .030), .02, R=R); lx = .047 - .010 * np.exp(-((Y - .025) / .035) ** 2) - np.clip(-.02 - Y, 0, 1) * .05
    o = np.maximum(np.abs(X) - lx * np.sqrt(np.clip(1 - np.clip(np.abs(Y - .055) / .150, 0, 1) ** 4, 0, 1)), np.abs(Y - .055) - .150); sole = np.maximum(o, np.abs(Z - .013) - .010); sole = np.maximum(sole, -np.maximum(np.maximum(-.004 - Y + .0, Y - .045) , Z - .013)); f.v = smin(f.v, sole.astype(np.float32), .003); f.v = np.maximum(f.v, (.001 - Z).astype(np.float32))
    if fine(): I = np.nonzero(np.abs(f.v) < .012); p = np.stack([f.ax[k][I[k]] for k in range(3)], -1); f.v[I] += (noise(p, 22, 2) * .0022 + noise(p * [1, 1, 1.6], 44, 3) * .0012).astype(np.float32)
    put(f, m)
    if fine(): [tube([q(-.022, .030 + i * .014, .121 - i * .0095), q(0, .036 + i * .014, .1275 - i * .0095), q(.022, .030 + i * .014, .121 - i * .0095)], .0026, 'black', 5) for i in range(6)]
STEP = .0068; HEAD = .11
WOMAN = ('dress', 'dress2', 'dress3', 'nurse')
def man(pose='walk', hat='helmet', cloth='cloth', pack=True, coat=False, extra=None, at=(0, 0, 0), yaw=0.0, face_=None):
    soldier = cloth in ('cloth', 'winter'); she = cloth in WOMAN; who = face_ if face_ is not None else int(abs(at[0] * 7.3 + at[1] * 3.1 + yaw * .37)) % len(FACES) if soldier else (len(cloth) + len(hat) * 2) % len(FACES)
    def build():
        p = POSE[pose]; h = STEP if fine() else .026; H = np.array([0, 0, p['hip']]); RB = rot(-p['lean']); up = RB @ [0, 0, 1.0]; L = lambda x, y, z: H + RB @ np.array([x, y, z], float); tw = math.radians(p.get('twist', 0)); RS = RB @ rot(0, 0, -math.degrees(tw)); C = lambda x, y, z: H + RB @ [0, 0, z] + RS @ np.array([x, y, 0], float); f = Field((-.50, -.56, -.02), (.50, .72, max(p['hip'] + .60, max(p['hr'][2], p['hl'][2]) + .06 if 'hr' in p else 0)), h); segs = []
        # trunk: seat, belly, blouse gathered above the belt, chest, shoulders sloping from the neck
        f.ell(L(0, -.012, .02), (.160, .122, .135), .04, R=RB); f.ell(L(0, .004, .13), (.150, .112, .13), .05, R=RB); f.ell(C(0, .004, .205), (.168, .126, .080), .03, R=RS); f.ell(C(0, .006, .33), (.172, .118, .175), .05, R=RS); f.ell(C(0, -.012, .41), (.160, .105, .10), .05, R=RS)
        for s in (-1, 1): f.cone(C(s * .06, -.012, .515), C(s * .165, -.008, .470), .052, .060, .045)
        torso = f.like(f.v.copy()); neck = C(0, -.004, .525); legs = []
        for i, s in enumerate((1, -1)):
            q = p['foot'][i]; q = tuple(q) + (0,) * (4 - len(q)); A = np.array([q[0], q[1], q[2] + .085]); a = L(s * .085, 0, -.02); K = two(a, A, .435, .415, p['knee'][i]); j = A + (K - A) * (.30 if soldier else .05); legs.append((a, K, A, q[3], j))
            if soldier: limb(f, [a, a + (K - a) * .45, K], [.105, .098, .076], .045); limb(f, [K, K + (j - K) * .5, j], [.076, .081, .070], .03); f.ell(j + (K - A) * .035, (.074, .078, .040), .02); segs += [(a, K, .10, .006, .009, 30), (K, j, .08, .008, .014, 42)]
            elif she: continue
            else: limb(f, [a, a + (K - a) * .5, K], [.098, .088, .074], .045); limb(f, [K, j], [.074, .066], .03); f.cone(j, A - [0, 0, .035], .066, .068, .02); segs += [(a, K, .10, .004, .006, 26), (K, A, .075, .006, .010, 30)]
        if she: # coat with a skirt to the calf, falling in soft folds; walking pulls it fore and aft
            x, y, z = f.grid(); z0, z1 = H[2] + .16, .40 if H[2] > .8 else .30; t = np.clip((z0 - z) / (z0 - z1), 0, 1); fy = [q[1] for q in p['foot']]; go = max(fy) - min(fy); cy = -.005 + (max(fy) + min(fy)) / 2 * t; th = np.arctan2(y - cy, x); w = 1 + (.045 * np.sin(th * 9 + 1.3 * np.sin(z * 7)) + .03 * np.sin(th * 5 + 2)) * t; ax, ay = (.142 + .085 * t ** .8) * w, (.112 + (.075 + go * .34) * t ** .9) * w; d = (np.sqrt((x / ax) ** 2 + ((y - cy) / ay) ** 2) - 1) * np.minimum(ax, ay)
            if H[2] < .8: k = (legs[0][1] + legs[1][1]) / 2; S = f.like(np.full(f.v.shape, 9.0, np.float32)); [(S.cone(H + [q, .02, .0], k + [q * 1.1, .02, .015], .125, .095, .05), S.cone(k + [q * 1.1, .02, .015], [q * 1.25, k[1] + .05, z1 - .10], .095, .085, .05)) for q in (-.085, 0, .085)]; d = S.v + .010 * np.sin(x * 60 + np.sin(z * 12)) * np.clip((k[2] - z) / .2, 0, 1)
            f.v = smin(f.v, np.maximum(d, np.maximum(z1 - z, z - z0)).astype(np.float32), .025)
            for a, K, A, pitch, j in legs: g = Field(np.minimum(K, A) - .12, np.maximum(K, A) + .12, .006 if fine() else .024); u = K - A; g.path([tuple(K), tuple(A + u * .66 - [0, .012, 0]), tuple(A + u * .12), tuple(A - [0, 0, .02])], [.056, .056, .036, .036], .02); put(g, 'stocking', 30)
        elif not coat and not soldier and H[2] > .8: # jacket: hangs clear of the trousers and ends in a hem
            x, y, z = f.grid(); lx, ly, lz = ((x - H[0]) * RB[0, a] + (y - H[1]) * RB[1, a] + (z - H[2]) * RB[2, a] for a in (0, 1, 2)); t = np.clip((.10 - lz) / .30, 0, 1); ax, ay = .160 + .030 * t, .124 + .028 * t; J = (np.sqrt((lx / ax) ** 2 + ((ly + .008) / ay) ** 2) - 1) * ay; J = smin(np.broadcast_to(J, f.v.shape).astype(np.float32), f.v - .009, .03); J = np.maximum(J, np.maximum(-.205 - lz, lz - .10)); J = np.maximum(J, np.where(ly > 0, np.clip(-.03 - lz, 0, 1) * .42 - np.abs(lx - .008) - .001, -9)); f.v = np.minimum(f.v, J.astype(np.float32))
        elif coat or not soldier: # skirt of a jacket or a greatcoat
            z1 = -.20 if not coat else -.42; f.ell(L(0, 0, -.02), (.172, .132, .17), .04, R=RB); [f.cone(L(s * .05, 0, .02), L(s * .075, 0, z1 + .10), .125, .120, .04) for s in (-1, 1)] if p['hip'] > .8 and p['hip'] < 1.2 else None
        hands = []
        if p.get('gun'):
            c, e, w = p['gun'][:3]; c = np.array(c, float); G = rot(0, 0, w) @ rot(e); g = lambda y, z=0.0: c + G @ [0, y, z]; pts = ((1, g(-.262, -.030)), (-1, g(.13, .010)))
            hands = [(1, pts[0][1], G @ [0, 1, .35], G @ [0, -.35, 1], .015), (-1, pts[1][1], G @ [0, 1, 0], G @ [0, 0, 1], .021)]; place(since(rifle_), c, G)
        else: hands = [(-1, np.array(p['hr'], float), None, None, .012), (1, np.array(p['hl'], float), None, None, .012)]
        for s, Q, ax, u, r in hands:
            S = C(s * .180, -.008, .462); hint = S + np.array([s * .50, -.45, -.65]) if pose != 'aim' else S + np.array([s * .25 if s < 0 else .55, 0, -.8]); d = Q - S; W = Q - d / np.linalg.norm(d) * .05; E = two(S, W, .285, .255, hint); d = Q - E; d /= np.linalg.norm(d); W = Q - d * .062
            if ax is None: ax = np.cross(d, [s, 0, 0]) if pose != 'ride' else np.array([1.0, 0, 0]); u = np.array([-s, 0, 0.0]) if pose != 'ride' else np.array([0, 0, 1.0]); ax = np.array([0, 1.0, .1]) if np.linalg.norm(ax) < .2 else ax
            limb(f, [S, S + (E - S) * .5, E], [.066, .061, .054], .035); limb(f, [E, E + (W - E) * .55, W], [.054, .049, .039], .02); segs += [(S, E, .062, .0025, .010, 38), (E, W, .052, .010, .004, 44)]; grip(Q, ax, u, r, s); sk = Field(Q - .13, Q + .13, .005 if fine() else .02); sk.cone(Q - d * .02 - np.array(u) / np.linalg.norm(u) * .028, W, .023, .027, .01); put(sk, 'skin', 16)
        sew = lambda I, X: None
        if fine():
            crease(f, segs, seed=int(p['hip'] * 100) + int(yaw) % 7); I = np.nonzero(np.abs(f.v) < .016); X = np.stack([f.ax[k][I[k]] for k in range(3)], -1); q = (X - H) @ RB; fr = q[:, 1] > .02; e = lambda c0, c1, w0, w1: np.clip((w0 - np.abs(q[:, 0] - c0)) / .006, 0, 1) * np.clip((w1 - np.abs(q[:, 2] - c1)) / .006, 0, 1) * fr; d = 0
            if soldier: d = e(0, .33, .020, .19) * .0035 + sum(e(s * .083, .345, .050, .058) * .0055 + e(s * .083, .388, .052, .020) * .004 for s in (-1, 1)); a, K = legs[1][0], legs[1][1]; u = (K - a) / np.linalg.norm(K - a); t = (X - a) @ u; w = X - a - t[:, None] * u; w = w / np.maximum(np.linalg.norm(w, axis=1), 1e-6)[:, None]; b = np.array([-.75, .66, 0]); b = b - u * (b @ u); b /= np.linalg.norm(b); m_ = np.clip((w @ b - .72) / .06, 0, 1); d = d + m_ * np.clip((.085 - np.abs(t - .21)) / .006, 0, 1) * .006 + m_ * np.clip((.028 - np.abs(t - .148)) / .006, 0, 1) * .004
            else: op = np.clip((q[:, 2] - .255) * .30, 0, .07); d = (np.abs(q[:, 0] - .010) < .004) * (q[:, 2] < .26) * (q[:, 2] > -.10) * fr * -.004 + np.clip((.060 * np.clip((q[:, 2] - .262) / .09, 0, 1) - (np.abs(q[:, 0]) - op)) / .005, 0, 1) * (np.abs(q[:, 0]) > op) * (q[:, 2] > .262) * (q[:, 2] < .475) * fr * .0045 + sum(np.exp(-((q[:, 0] + .010) ** 2 + (q[:, 2] - z_) ** 2) / .0075 ** 2) for z_ in (.225, .14)) * fr * .004
            f.v[I] -= np.asarray(d * np.ones(len(X)), np.float32)
        if not soldier: # the jacket is open above the button: shirt, tie, lapels
            x, y, z = f.grid(); lx, ly, lz = ((x - H[0]) * RB[0, a] + (y - H[1]) * RB[1, a] + (z - H[2]) * RB[2, a] for a in (0, 1, 2)); cut = np.minimum((np.abs(lx) - np.clip((lz - .255) * .30, 0, .07)), 9); v = f.v.copy(); f.v = np.maximum(f.v, np.minimum(-cut, np.minimum(ly - .02, .006 + v)).astype(np.float32)).astype(np.float32) if fine() else f.v
        put(f, cloth)
        if not soldier: sh = torso.like((torso.v + .004).astype(np.float32)); x, y, z = sh.grid(); sh.v = np.maximum(sh.v, np.maximum(np.maximum(H[2] + .20 - z, np.abs(x) - .09), -.0 - y)).astype(np.float32); put(sh, 'shirt'); (None)
        # surface of the trunk along rays: what is worn lies on it
        def surf(o, d):
            o, d = np.atleast_2d(np.array(o, float)), np.atleast_2d(np.array(d, float)); d = d / np.linalg.norm(d, axis=1)[:, None]; r = np.linspace(.30, .02, 90); v = np.stack([torso.at(o + d * q) for q in r], 1); k = np.argmax(v < 0, axis=1); return o + d * r[k][:, None], d
        def ring(z, w, m, t=.004): a = np.linspace(0, 2 * np.pi, 48 if fine() else 10, endpoint=False); P, N = surf([C(0, 0, z)] * len(a), [RS @ [math.cos(q), math.sin(q), 0] for q in a]); strap(P + N * .003, N, w, t, m, True)
        if soldier: # collar, belt, braces, pouches
            cz = neck + up * .012; g = Field(neck - .13, neck + .13, .0048 if fine() else .02); x, y, z = g.grid(); lx, ly, lz = ((x - neck[0]) * RS[0, a] + (y - neck[1]) * RS[1, a] + (z - neck[2]) * RS[2, a] for a in (0, 1, 2)); r = np.sqrt(lx ** 2 + (ly * .93) ** 2); wall = np.abs(r - .068 + lz * .16 - np.exp(-((lz + .01) / .022) ** 2) * .006) - (.0045 if fine() else .012); v = np.maximum(wall, np.maximum(lz - .040 + np.clip(ly, 0, 1) * .55, -.035 - lz)); v = np.maximum(v, np.where(ly > 0, np.clip(lz + .012, 0, 1) * .75 - np.abs(lx) + .002, -9)); g.v = v.astype(np.float32); put(g, cloth, 90)
            ring(.118, .055, 'web')
            if fine():
                box(surf(C(0, 0, .118), RS @ [0, 1, 0])[0][0] + RS @ [0, .008, 0], (.045, .008, .058), 'brass', .003, RS)
                for s in (-1, 1): a = np.radians(np.linspace(-52, 232, 40)); xx = np.interp(a, [-1, 1.2, 1.9, 4.1], [s * .088, s * .088, s * .075, -s * .055]); P, N = surf([C(x, 0, .335) for x in xx], [RS @ [0, math.cos(q), math.sin(q)] for q in a]); strap(P + N * .002, N, .042, .0035, 'web')
            for s in (-1, 1):
                q, n = surf(C(s * .088, 0, .165), RS @ [s * .22, 1, 0]); q = q[0] + RS @ [0, .026, 0]; T = RS @ rot(0, 0, -s * 14); soft(q, (.088, .062, .165), T, 'web', .012, .004, .0048, 3 + s)
                if fine(): soft(q + T @ [0, .010, .045], (.094, .066, .080), T, 'web', .010, .003, .0048, 8 + s); box(q + T @ [0, .046, .010], (.020, .004, .055), 'web', .001, T); ball(q + T @ [0, .049, .004], .006, 'brass', 10)
            if fine(): # bottle in its cradle on the right, bayonet on the left
                B = surf(C(0, 0, .03), RS @ [.95, -.30, 0])[0][0] + RS @ [.045, -.01, -.035]; T = RS @ rot(0, 0, -72); g = Field(B - .16, B + .16, .005); g.ell(B, (.062, .030, .088), .01, R=T); g.cone(B + up * .08, B + up * .115, .014, .013, .006); put(g, 'cloth2'); [strap([B + T @ [x, y, z] for x, y, z in ((x0, .034, .085), (x0, .035, .0), (x0 * .8, .026, -.075), (0, 0, -.093))], [T @ [0, 1, 0]] * 4, .022, .003, 'web') for x0 in (-.030, .030)]; tube([B + up * .115, B + up * .128], .013, 'wood', 12)
                B = surf(C(0, 0, .06), RS @ [-.97, -.24, 0])[0][0] + RS @ [-.022, 0, -.02]; T = RS @ rot(8, 0, 80); box(B, (.045, .012, .12), 'web', .004, T); turn(B + T @ [0, 0, -.03], B + T @ [0, 0, -.27], [(0, .012), (.95, .010), (1, .006), (1, 0)], 'black', 12); tube([B + T @ [0, 0, .04], B + T @ [0, .0, .13]], .013, 'wood', 12); box(B + T @ [0, 0, .035], (.05, .010, .010), 'metal', .002, T)
        for s, (a, K, A, pitch, j) in zip((1, -1), legs):
            u = (K - A) / np.linalg.norm(K - A)
            if soldier: # webbing anklet between trousers and boot
                g = Field(A - .13, A + .24, .0055 if fine() else .022); g.cone(A + u * .035, j + u * .02, .052, .060, .01); put(g, 'web'); [box(A + u * z + np.array([s * .055, 0, 0]), (.008, .045, .016), 'boots', .002, rot(-math.degrees(math.atan2(u[1], u[2])))) for z in (.055, .095)] if fine() else None
            boot(A, pitch, -s * 7 if p['hip'] < 1.3 else -s * 12, 'boots' if fine() else 'leather') if soldier or fine() else boot(A, pitch, -s * 7, 'leather')
        lean = math.radians(p['lean']); E = neck + up * .135 + np.array([p.get('tuck', (0, 0))[0], .030 + p.get('tuck', (0, 0))[1] - math.sin(lean) * .02, p.get('tuck', (0, 0))[1] * -.35]); head(E, p.get('look', 0), hat, cloth if soldier else 'felt', k=who + 100 if she and who < 100 else who, nod=p.get('nod', 0))
        if not soldier and fine(): # collar and tie
            g = Field(neck - .12, neck + .12, .0045); x, y, z = g.grid(); r = np.sqrt((x - neck[0]) ** 2 + ((y - neck[1]) * .95) ** 2); lz = z - neck[2]; g.v = np.maximum(np.abs(r - .062 + lz * .10) - .004, np.maximum(lz - .035 + np.clip(y - neck[1], 0, 1) * .5, -.03 - lz)).astype(np.float32); put(g, 'shirt'); q, n = surf([C(0, 0, z) for z in (.47, .42, .36, .30, .25)], [RS @ [0, 1, 0]] * 5); (strap(np.r_[q[:1] + [[0, -.004, .035]], q + n * .004], np.r_[n[:1], n], .034, .006, 'red' if len(cloth) % 2 else 'black') if not she else None)
        if pack and soldier:
            q = surf(C(0, 0, .37), RS @ [0, -1, 0])[0][0]; T = RS; B = q + T @ [0, -.055, -.01]; soft(B, (.285, .115, .27), T, 'canvas', .022, .010, .006, 21); soft(q + T @ [0, -.035, -.265], (.27, .085, .12), T, 'web', .03, .012, .006, 25)
            if fine():
                soft(B + T @ [0, -.010, .075], (.298, .126, .135), T, 'canvas', .020, .006, .006, 23); [box(B + T @ [x, -.075, .005], (.024, .004, .17), 'web', .001, T) for x in (-.075, .075)]; [box(B + T @ [x, -.079, -.035], (.034, .006, .022), 'brass', .002, T) for x in (-.075, .075)]
                a, b = B + T @ [-.17, -.02, .165], B + T @ [.17, -.02, .165]; turn(a, b, [(0, 0), (0, .044), (.02, .052), (.3, .054), (.32, .049), (.34, .054), (.66, .054), (.68, .049), (.70, .054), (.98, .052), (1, .044), (1, 0)], 'cloth2', 26, smooth=60); [turn(a + (b - a) * x, a + (b - a) * (x + .05), [(0, .052), (1, .052)], 'web', 26) for x in (.305, .665)]; tube([q + T @ [.02, -.09, -.21], q + T @ [.02, -.10, -.48]], .014, 'wood', 10); tube([q + T @ [-.05, -.10, -.48], q + T @ [.09, -.10, -.48]], .013, 'wood', 10)
        ch = L(0, 0, .36); sh = L(0, 0, .48)
        if extra: extra(p, H, ch, sh, up)
    place(since(build), at, rot(0, 0, yaw) * (.94 if she else 1.0))
def rifle_():
    from ordnance import rifle; rifle(False)

# ------------------------------------------------------------------ horse
def horse(at=(0, 0, 0), yaw=0, step=0, draught=False):
    """Cavalry horse at a walk, 1.55 m at the withers: straight cannon bones, hocks that bend backwards, a long dry head."""
    def build():
        h = .012 if fine() else .042; f = Field((-.40, -1.35, -.02), (.40, 1.62, 2.24), h); f.ell((0, .02, 1.16), (.262, .60, .300), .05); f.ell((0, .10, 1.22), (.245, .45, .30), .08); f.ell((0, .47, 1.20), (.205, .27, .345), .08); f.ell((0, .62, 1.12), (.175, .155, .20), .10); f.ell((0, -.50, 1.27), (.250, .35, .265), .10); f.ell((0, -.70, 1.14), (.200, .20, .25), .08); f.cone((0, .05, 1.42), (0, .42, 1.46), .07, .075, .10)
        limb(f, [(0, .56, 1.20), (0, .80, 1.50), (0, .965, 1.80)], [.175, .118, .080], .08); limb(f, [(0, .46, 1.34), (0, .73, 1.62), (0, .93, 1.89)], [.140, .100, .074], .08); limb(f, [(0, .34, 1.45), (0, .64, 1.735), (0, .895, 1.975)], [.075, .052, .046], .09)
        N = np.array([0, .73, -.68]); N /= np.linalg.norm(N); o = np.array([0, .985, 1.955]); q = lambda a, b=0.0, x=0.0: tuple(o + N * a + np.array([0, N[2], -N[1]]) * -b + [x, 0, 0]); T = rot(math.degrees(math.atan2(N[2], N[1])))
        limb(f, [q(0), q(.20, .005), q(.40, .005)], [.074, .060, .046], .04); f.ell(q(.12, -.070), (.056, .108, .088), .04, R=T); f.ell(q(.28, -.045), (.040, .11, .050), .05, R=T); f.ell(q(.455, -.010), (.047, .062, .050), .03, R=T); f.ell(q(.47, -.045), (.030, .040, .028), .02, R=T); [f.ell(q(.135, .030, s * .062), (.020, .034, .022), .015, R=T) for s in (-1, 1)]; [f.ell(q(.495, .012, s * .036), (.012, .018, .011), .008, '-', R=T) for s in (-1, 1)] if fine() else None; [limb(f, [q(-.01, .055, s * .045), tuple(np.array(q(-.015, .06, s * .055)) + [0, .02, .055]), tuple(np.array(q(-.02, .06, s * .055)) + [0, .025, .115])], [.026, .024, .006], .015) for s in (-1, 1)]
        st = [(1, .26, 0), (-1, -.20, .02), (1, -.22, .02), (-1, .20, 0)] if not step else [(1, -.20, .02), (-1, .26, 0), (1, .20, 0), (-1, -.22, .02)]; hoof = []
        for i, (s, d, l) in enumerate(st):
            if i < 2: P = [(s * .115, .50, 1.00), (s * .125, .50 + d * .35, .74), (s * .118, .52 + d * .62, .50 + l), (s * .118, .51 + d * .95, .17 + l), (s * .118, .55 + d, .085 + l)]; r = [.125, .074, .049, .036, .035]; f.ell(P[2], (.047, .048, .055), .02); limb(f, P, r, .03); f.ell(P[3], (.041, .046, .042), .015)
            else: P = [(s * .125, -.52, 1.06), (s * .150, -.44 + d * .15, .86), (s * .125, -.70 + d * .55, .56 + l), (s * .118, -.70 + d * .95, .19 + l), (s * .118, -.65 + d, .085 + l)]; r = [.165, .110, .052, .037, .035]; f.ell(P[2], (.042, .056, .062), .02); limb(f, P, r, .04); f.ell(P[3], (.042, .048, .044), .015)
            hoof.append(P[-1])
        if fine(): I = np.nonzero(np.abs(f.v) < .03); X = np.stack([f.ax[k][I[k]] for k in range(3)], -1); rib = np.sin(X[:, 1] * 58 + X[:, 2] * 8) * np.exp(-((X[:, 1] - .05) / .30) ** 2 - ((X[:, 2] - 1.12) / .16) ** 2) * .0022; f.v[I] += (noise(X, 5, 4) * .005 + noise(X, 14, 5) * .0022 + rib).astype(np.float32)
        skin = f.like(f.v.copy()); x, y, z = f.grid()
        if fine():
            # a bay: black legs and muzzle, darker along the back, lighter under the belly
            V, t, qd = f.mesh(); c = np.repeat(np.array([[.105, .042, .018]]), len(V), 0) * (1 + noise(V, 4, 9) * .22 + noise(V, 60, 10) * .10)[:, None]; dk = np.array([.012, .009, .008]); w = np.clip((.60 - V[:, 2] + noise(V, 9, 3) * .05) / .16, 0, 1); o_ = np.array(q(.50)); w = np.maximum(w, np.clip((.17 - np.linalg.norm(V - o_, axis=1)) / .11, 0, 1) * .88); w = np.maximum(w, np.clip((V[:, 2] - 1.42) / .15, 0, 1) * (V[:, 1] < .4) * .45); w = np.maximum(w, np.clip((V[:, 2] - 2.06) / .06, 0, 1) * .7); c = c * (1 - w[:, None]) + dk * w[:, None]; c = c * (1 + .35 * np.clip((1.05 - V[:, 2]) / .15, 0, 1) * (V[:, 2] > .8) * (np.abs(V[:, 1]) < .5))[:, None]; r = .50 + noise(V, 6, 12) * .06; kit.mesh('body', V, t, qd, kit.mat('hide', rough=.52, attr='Col', sheen=.10, bump=.05, bscale=420, spec=.30), True, np.c_[np.clip(c, 0, 1), r]); f.v[:] = 9
        else: put(f, 'horse')
        for p in hoof: g = Field(np.array(p) - .11, np.array(p) + .11, .006 if fine() else .03); g.cone(p, (p[0], p[1] + .035, p[2] - .07), .040, .058, .01); g.v = np.maximum(g.v, (p[2] - .083 - g.grid()[2]).astype(np.float32)); put(g, 'hoof' if fine() else 'dark')
        # blanket and girth lie on the hide, saddle on top; a draught horse wears collar, hames, back band and traces instead
        if draught:
            d = .78 * (y - .77) + .63 * (z - 1.08); near_ = np.maximum(.25 - y, .96 - z); g = f.like(np.maximum(np.sqrt((skin.v - .022) ** 2 + d ** 2) - .046, near_).astype(np.float32)); put(g, 'leather'); g = f.like(np.maximum(np.sqrt((skin.v - .070) ** 2 + d ** 2) - .013, near_).astype(np.float32)); put(g, 'wood')
            g = f.like(np.maximum(np.abs(skin.v - .006) - .009, np.abs(y - .10) - .040).astype(np.float32)); put(g, 'leather'); [tube(curve([(s * .235, .60, 1.27), (s * .295, .10, 1.13), (s * .315, -.50, 1.04), (s * .30, -1.32, .84)]), .016, 'leather', 8) for s in (-1, 1)]; [tube(curve([(s * .245, -.62, 1.10), (s * .20, -.60, 1.38), (0, -.58, 1.545)]), .009, 'leather', 6) for s in (-1, 1)]
        t = .010 if fine() else .022; g = f.like(np.maximum(np.abs(skin.v - t) - t * .8, np.maximum(np.abs(y + .06) - .38, 1.02 - z)).astype(np.float32)); put(g, 'cloth2' if fine() else 'canvas') if not draught else None; g = f.like(np.maximum(np.abs(skin.v - t * .5) - t * .8, np.abs(y - .20) - .045).astype(np.float32)); g.v = np.maximum(g.v, (z - 1.40).astype(np.float32)); put(g, 'leather') if fine() and not draught else None
        g = Field((-.30, -.40, 1.0), (.30, .40, 1.72), h * .8); g.ell((0, -.02, 1.50), (.135, .25, .055), .02); g.ell((0, -.27, 1.55), (.125, .055, .065), .05); g.ell((0, .20, 1.55), (.075, .050, .070), .05); put(g, 'tan' if fine() else 'leather') if not draught else None; g = f.like(np.maximum(np.abs(skin.v - t * 3.2) - t * .8, np.sqrt(((y - .04) / .19) ** 2 + ((z - 1.25) / .26) ** 2) * .2 - .2).astype(np.float32)); put(g, 'tan' if fine() else 'leather') if not draught else None
        if fine():
            import heads
            for s in (-1, 1):
                ball(q(.135, .040, s * .072), .0165, 'black', 16); E = lambda a, b, w=.062: q(a, b, s * w); [tube(curve(p), .0085, 'leather', 6) for p in ([q(.03, .080, 0), E(.05, .045, .066), E(.12, -.09, .058), E(.13, -.13, .02)], [q(.32, .062, 0), E(.32, .03, .060), E(.33, -.055, .050), q(.33, -.075, 0)], [E(.05, .045, .066), E(.20, .0, .070), E(.40, -.022, .056)])]; tube([tuple(np.array(q(.40, -.03, s * .058)) + [math.cos(k) * 0, math.cos(k) * .022, math.sin(k) * .022]) for k in np.linspace(0, 6.3, 15)], .0045, 'metal', 6); tube(curve([q(.40, -.03, s * .060), (s * .13, .95, 1.60), (s * .10, .62, 1.66), (s * .05, .42, 1.70)]), .0075, 'leather', 6); draught or tube([(s * .255, .10, 1.36), (s * .335, .13, .93)], .010, 'leather', 6); draught or tube([(s * (.335 + .055 * math.sin(k)), .135, .855 + .055 * abs(math.cos(k)) * (1 if math.cos(k) > 0 else 0) - (.0 if math.cos(k) > 0 else .03)) for k in np.linspace(-1.9, 1.9, 15)], .008, 'metal', 8)
            g = np.random.default_rng(2); n = 5200; t = g.random(n) ** .9; c0 = np.array([np.interp(t, [0, .55, 1], [a, b, c]) for a, b, c in ((0, 0, 0), (.42, .72, .97), (1.545, 1.815, 2.045))]).T + g.normal(0, .010, (n, 3)); L = .20 * (.6 + g.random(n) * .5); k = np.linspace(0, 1, 9)[None, :, None]; sd = np.where(g.random(n) < .9, 1, -1)[:, None]; out = np.stack([sd[:, 0] * (.075 + .03 * g.random(n)), -.02 + g.normal(0, .02, n), -1 * np.ones(n)], -1) * L[:, None]; Q = c0[:, None] + out[:, None] * np.stack([k[..., 0] ** .5, k[..., 0], k[..., 0] ** 1.5], -1); heads.strands('mane', Q.astype(np.float32), .0011, (.020, .012, .008), g, .3)
            n = 6500; a = g.random(n) * 6.28; r = g.random(n) ** .5; c0 = np.stack([np.cos(a) * r * .035, -.865 + np.sin(a) * r * .03, 1.33 + g.normal(0, .02, n)], -1); k = np.linspace(0, 1, 12); L = .55 + g.random(n) * .45; yy = -np.interp(k, [0, .12, .3, 1], [0, .085, .12, .10]); w = 1 + np.interp(k, [0, .3, .7, 1], [0, .8, 1.6, .8]); Q = np.stack([c0[:, :1] * w[None] + np.sin(k * 5 + a[:, None]) * .010, c0[:, 1:2] + yy[None] + np.sin(a)[:, None] * r[:, None] * .03 * w[None], c0[:, 2:] - (k ** 1.15)[None] * L[:, None] + np.interp(k, [0, .1, .25], [0, .015, 0])[None]], -1); heads.strands('tail', Q.astype(np.float32), .0012, (.020, .012, .008), g, .3)
        else: g = Field((-.12, -1.15, .5), (.12, -.75, 1.42), .035); limb(g, [(0, -.85, 1.33), (0, -.98, 1.20), (0, -1.0, .62)], [.035, .062, .025], .03); put(g, 'dark'); g = Field((-.15, .3, 1.45), (.15, 1.1, 2.15), .035); limb(g, [(.02, .98, 2.03), (.045, .72, 1.76), (.04, .42, 1.50)], [.035, .055, .03], .03); put(g, 'dark')
    place(since(build), at, rot(0, 0, yaw))
def flag(at=(0, 0, 0)):
    x, y, z = at; cyl((x, y, z), (x, y, z + 3.0), .025, 'wood', n=10); ball((x, y, z + 3.03), .05, 'brass', 12)

# ------------------------------------------------------------------ arms of service
def slung(p, H, ch, sh, up):
    """Carbine across the back."""
    c = ch + np.array([0, -.20, .05]); place(since(rifle_), c, rot(0, 38) @ rot(90))
def cavalry(step=0): horse(step=step); man('ride', 'cap', pack=False, extra=slung)
def para():
    def chute(p, H, ch, sh, up): soft(ch + [0, -.185, -.02], (.30, .16, .40), rot(-p['lean']), 'canvas', .04, .02, .006, 5); [tube([ch + [s * .10, -.12, .16], sh + [s * .10, -.01, .072], ch + [s * .10, .128, .02], H + [s * .09, .135, .02]], .012, 'web', 6) for s in (-1, 1)] if fine() else None
    man('walk', 'para', pack=False, extra=chute)
def mountain():
    def skis(p, H, ch, sh, up):
        for s in (-1, 1): P = curve([ch + [s * .13, -.27, -.72], ch + [s * .09, -.29, .1], ch + [s * .05, -.31, .92], ch + [s * .045, -.24, 1.08]]); strap(P, [[0, -1, 0]] * len(P), .072, .012 if fine() else .03, 'wood')
        if fine(): tube(curve([sh + [-.14, -.02, .085], ch + [-.04, .135, .05], H + [.12, .12, .16], H + [.19, 0, .12], H + [.1, -.13, .2], sh + [-.13, -.09, .02]]), .020, 'hay', 10); tube([ch + [.2, -.26, -.5], ch + [-.05, -.30, .9]], .010, 'wood', 8)
        else: tube([sh + [-.16, .0, .06], ch + [0, .16, 0], H + [.17, .05, .16]], .03, 'hay', 6)
    man('walk', 'mountain', extra=skis)
def crew_gun(fn, big=1.0):
    fn(); man('crew', at=(-1.42, -.95, 0), yaw=-32, pack=False); man('crew', at=(1.35, -1.75, 0), yaw=28, pack=False)
def mg():
    """Medium machine gun on its tripod."""
    turn((0, .10, .75), (0, .62, .75), [(0, .040), (.02, .052), (.98, .052), (1, .040), (1, 0)], 'paint' if fine() else 'gun', 28); turn((0, .60, .75), (0, .88, .75), [(0, .016), (.6, .014), (.62, .024), (.95, .030), (1, .030), (1, .010), (.9, .010), (.9, 0)], 'gun', 18); box((0, -.13, .755), (.085, .46, .135), 'gun', .01); box((0, -.02, .835), (.10, .20, .035), 'gun', .008); [tube(curve([(0, .06, .66), (x * .5, y * .55, .40), (x, y, .02)]), .022, 'paint', 10) for x, y in ((-.46, .58), (.46, .58), (0, -.66))]; box((0, .06, .665), (.10, .16, .06), 'paint', .015)
    if fine(): [tube([(0, y, .75 + 0), (0, y + .012, .75)], .0545, 'paint2', 28) for y in np.linspace(.16, .56, 8)]; box((.19, .02, .70), (.22, .11, .18), 'paint', .01); [turn((.045 + i * .018, .015, .775 - i * .004), (.045 + i * .018, .085, .775 - i * .004), [(0, .006), (.7, .006), (.8, .004), (1, .001)], 'brass', 10) for i in range(6)]; [tube([(s * .04, -.37, .79), (s * .05, -.44, .76), (s * .05, -.45, .68)], .013, 'wood', 10) for s in (-1, 1)]; box((0, -.06, .875), (.012, .012, .06), 'gun', .002); [ball((x, y, .012), .03, 'paint', 12, (1, 1, .4)) for x, y in ((-.46, .58), (.46, .58), (0, -.66))]
    else: box((.17, .0, .68), (.2, .1, .16), 'paint', 0)
def staff_table():
    box((0, 0, .82), (1.7, 1.1, .05), 'wood', .01); [box((x, y, .4), (.07, .07, .8), 'wood', .005) for x in (-.75, .75) for y in (-.45, .45)]; box((0, 0, .855), (1.5, .92, .008), 'cream', 0)
def radio_set():
    """Field wireless in a steel case: dials under glass, knobs, headphones."""
    p = 'paint'; box((0, 0, .95), (.62, .34, .42), p, .02); box((0, 0, .37), (.75, .5, .74), 'wood', .02); tube([(.27, -.1, 1.16), (.3, -.12, 2.3)], .006, 'metal')
    if not fine(): return
    box((0, .172, .95), (.56, .012, .37), 'paint2', .006); [(turn((x, .172, z), (x, .195, z), [(0, r * 1.15), (.8, r * 1.12), (.8, r), (.4, r), (.4, 0)], 'black', 32), turn((x, .18, z), (x, .186, z), [(0, r * .98), (1, r * .98), (1, 0)], 'cream', 32), [tube([(x + math.sin(k) * r * .72, .1875, z + math.cos(k) * r * .72), (x + math.sin(k) * r * .9, .1875, z + math.cos(k) * r * .9)], .0016, 'black', 4) for k in np.linspace(-1.2, 1.2, 11)], tube([(x, .189, z - r * .3), (x + r * .35, .189, z + r * .7)], .0018, 'red', 4)) for x, z, r in ((-.17, 1.03, .07), (.02, 1.03, .07))]; [turn((x, .172, z), (x, .215, z), [(0, r * 1.2), (.2, r * 1.2), (.25, r), (1, r * .9), (1, 0)], 'black', 20) for x, z, r in ((.2, 1.05, .035), (.2, .95, .028), (-.17, .87, .024), (-.05, .87, .024), (.07, .87, .024), (.18, .85, .018))]; [box((s * .32, 0, 1.02), (.012, .12, .03), 'leather', .004) for s in (-1, 1)]; tube(curve([(-.22, .20, .80), (-.30, .32, .755), (-.12, .36, .755)]), .005, 'black', 6); [turn((x, .33, .765), (x + .03, .33, .765), [(0, .04), (1, .036), (1, 0)], 'black', 20) for x in (-.12, -.02)]
