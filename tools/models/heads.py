"""People: a parametric head and bust. Centimetres, origin between the eyes at ear depth, +Y is where the face looks, +Z up.
A person is a dictionary; everything that is missing comes from the defaults or, for unknown people, from the name."""
import numpy as np, bpy, math, skull
from field import Field, smin, smax, rot, poly2, noise, curve

DEF = dict(age=52, fat=0.0, width=1.0, length=1.0, jaw=1.0, chin=0.0, chinw=1.0, cheek=0.0, brow=0.0, browz=0.0, eye=1.0, eyesep=0.0, open=1.0, slant=0.0, deep=0.0, bags=0.4,
           nose=1.0, nosew=1.0, noseup=0.0, hump=0.0, lips=1.0, mouthw=1.0, smile=0.0, ear=1.0, forehead=0.0, neck=1.0,
           skin='fair', hair='side', haircol='brown', bald=0.0, tache='', beard='', glasses='', cap='', coat='suit', cloth='', browt=1.0, eyes='brown', yaw=16, tilt=0.0, monocle=False)

def head(P, h=0.08):
    p = {**DEF, **P}
    woman = p['hair'] in ('woman', 'bun', 'updo')
    if woman: p.update(jaw=p['jaw'] * .90, chinw=p['chinw'] * .97, nose=p['nose'] * .90, nosew=p['nosew'] * .88, brow=min(p['brow'], 0) - .35, width=p['width'] * .96, length=p['length'] * .96, lips=p['lips'] * 1.15, neck=p['neck'] * 1.06, mouthw=p['mouthw'] * .92, browt=p['browt'] * .55, open=p['open'] * 1.12, age=p['age'] - 12, bags=p['bags'] * .4, ear=p['ear'] * .85, cheek=0, fat=max(p['fat'], .35))
    W, L, F = p['width'], p['length'], p['fat']; old = float(np.clip((p['age'] - 40) / 35, 0, 1)); f = Field((-10.4, -12.2, -19), (10.4, 13.4, 13.4), h); skull.fill(f, p)
    def Z(z): return z * L
    # neck: column leaning forward, the two long muscles, larynx, double chin
    n = p['neck']; f.cone((0, -4.0, -6), (0, -4.8, -21), 3.9 * n + F * .45, 5.0 * n + F * .6, .6 if not woman else 2.6); f.cone((0, -1.0, -11), (0, -2.1, -21), 2.8 + F * .3, 3.5 + F * .45, .9); f.ell((0, 2.2, -13.6), (0.7, 0.6, 1.0), 1.4) if not woman else None; f.cone2((4.1, -4.8, -7.5), (1.3, .5, -19.5), 0.7, 0.7, 1.4)
    if F > 0.3: f.ell((0, 2.6, Z(-11.0) - .3), (3.2 + F * .8, 2.8, 0.7 + F * 0.45), 1.3)
    # nose: a bony bridge with sloping sides, a round tip, two wings that curl around the nostrils and a septum that hangs below them
    N, nw, up = p['nose'], p['nosew'], p['noseup']; tz = Z(-3.70) + up * 0.5; ty = 8.55 + 2.50 * N; hu = p['hump']; back = 9.0; east = p['skin'] == 'east'; lo = .30 * east     # in East Asia the bridge is lower, the eye lies nearer to the surface and its lid has hardly a crease
    f.path(*curve([(0, 8.30, 1.5), (0, 8.32 - lo + hu * .15, 0.35), (0, 8.75 - lo + (N - 1) * .9 + hu * 0.5, -1.0), (0, 9.55 - lo * .7 + (N - 1) * 1.8 + hu * 0.4, -2.3), (0, ty - .95, tz + .30)], [0.36, 0.27, 0.31 * (0.8 + nw * 0.2), 0.40 * (.7 + nw * .3), 0.58 * (0.6 + nw * 0.4)]), 0.7)
    f.cone2((.30, 8.05, .55), (1.45, 8.45, 1.45), .22, .20, 1.0)                                  # the root runs out into the brows
    f.cone2((.42, 7.45, -.5), (.92 * nw, 8.15, tz + .75), .50, .76, 1.1)                          # the sides slope down to the cheeks
    f.ell((0, ty - .86, tz - .02), (.82 * (.45 + nw * .55), .84, .76), .5)                       # tip
    f.ell2((.30 * nw, ty - .72, tz - .06), (.52, .56, .56), .35)                                  # with its two domes
    f.ell((0, ty - 2.0, tz + .02), (1.02 * nw, 1.25, .60), .55)                                  # the body between the wings
    f.cone((0, ty - .95, tz - .56), (0, back - .05, tz - .98), .25, .36, .32)                     # septum
    wing = rot(-10, 0, 14); f.ell2((1.20 * nw, ty - 2.30, tz - .16), (.52, .92, .66), .22, '+', wing); f.path2(*curve([(.72 * nw, ty - 1.25, tz - .10), (1.22 * nw, ty - 1.65, tz - .22), (1.52 * nw, ty - 2.35, tz - .34), (1.36 * nw, ty - 3.0, tz - .55)], [.24, .27, .28, .24]), .22)
    # the openings look down and a little forward: their edge is higher than the septum
    nos = rot(-14, 0, 20); f.ell2((.70 * nw, ty - 1.92, tz - .72), (.33 * (.5 + nw * .5), .68, .42), .10, '-', nos); f.ell2((.72 * nw, ty - 1.98, tz - .38), (.24, .46, .42), .10, '-', nos)
    # mouth: a man's lips are thin and nearly the colour of the skin
    mz, mw, lp, sm = Z(-7.05), 2.72 * p['mouthw'], p['lips'], p['smile'] + .08; my = 9.05     # a calm mouth is level: without the lift it looks cross
    f.cone((0, my + .36, tz - 1.35), (0, my + 0.32, mz + 0.80), 0.12, 0.17, 0.5, '-')
    # the lips lie in the skin over the teeth and swell out of it by a few millimetres only
    l1 = lp * .88; zc = mz + sm * .35; on = lambda x, z, r, out: (x, front(f, max(x, .02), z) - r + out, z)
    lipu = [on(0, mz + .22, .24 * l1, .13), on(.45, mz + .29, .27 * l1, .15), on(1.2, mz + .20, .22 * l1, .04), on(1.9, mz + .09, .15 * l1, -.07), on(mw - .1, zc, .07, -.10)]; lipl = [on(0, mz - .36, .40 * l1, .17), on(.55, mz - .38, .42 * l1, .19), on(1.2, mz - .28, .31 * l1, .06), on(1.9, mz - .11, .16 * l1, -.07), on(mw - .1, zc, .07, -.10)]
    f.path2(*curve(lipu, [.24 * l1, .27 * l1, .22 * l1, .15 * l1, .07]), .45); f.path2(*curve(lipl, [.40 * l1, .42 * l1, .31 * l1, .16 * l1, .07]), .40)
    f.ell2((mw + .15, front(f, mw + .15, zc) + .30, zc - .05), (.30, .32, .42), .8, '-')          # the corners sink in
    # the slit follows the finished lips at an even depth
    xs = np.linspace(0, mw - .05, 12); line = [mz - .08 + .11 * math.sin(min(1, x / 1.5) * math.pi) ** 1.5 + sm * .4 * (x / mw) ** 2 for x in xs]; ys = [front(f, x, z) for x, z in zip(xs, line)]
    for q in (-.02, .10, .22): f.path2([(x, y - q * (1.15 - x / mw), z) for x, y, z in zip(xs, ys, line)], [.075 * (1.1 - .8 * (x / mw) ** 3) for x in xs], .10, '-')
    f.ell((0, my + 0.22, mz - 1.50), (1.5, 0.80, 0.36), 1.1, '-')
    # eyes: lids are a shell over the ball with an almond opening
    ex = 3.15 * (.4 + .6 * min(W, 1.05)) + p['eyesep']; ey, r = 6.50 - p['deep'] * 0.3 + .22 * east, 1.22; e = p['eye'] * p['open']; bz = 1.52 + p['browz']
    top, bot = .47 * e, .52 * p['eye'] * (.6 + .4 * p['open'])
    if p['brow'] > 0: f.path2(*curve([(0.9, 8.6, bz - .1), (2.6, 8.0, bz), (4.1, 6.7, bz - .05), (5.0, 5.3, bz - .5)], np.array([.2, .3, .20, .03]) * (.6 + p['brow'] * .6)), 1.8)
    f.ell2((1.80, 8.6, 0.25), (0.5, 1.0, 0.75), 0.9, '-')
    for s in (-1, 1):
        c = np.array([s * ex, ey, 0.0]); m = 2.7; sl, x, y, z = f.box(c - m, c + m); x, y, z = x - c[0], y - c[1], z - c[2]; u = x * s; d = np.sqrt(x * x + y * y + z * z); t = np.clip(u / 1.62, -1, 1); zz = z - (.1 + p['slant'] * 0.28) * t
        # the outer corner lies deeper than the ball, so the shell is stretched to the side
        lid = np.sqrt((x / 1.20) ** 2 + y * y + z * z) - (r + 0.12 + .04 * old); f.v[sl] = smin(f.v[sl], lid.astype(np.float32), 0.75)
        hole = np.maximum(np.maximum(zz - lids(t, top, 1), -zz - lids(t, bot, -1)), np.abs(u) - 1.57); f.v[sl] = smax(f.v[sl], -np.maximum(hole, 0.2 - y).astype(np.float32), 0.05)
        hood = old * .5 + max(0, 1 - p['open']) + .5 * east; f.path([(c[0] - s * 1.35, ey + 0.95, 0.42), (c[0] - s * .4, ey + 1.32, top + .36), (c[0] + s * .6, ey + 1.2, top + .33), (c[0] + s * 1.6, ey + 0.6, 0.35)], [0.01, 0.02, 0.02, 0.01], 0.30, '-')
        f.path(*curve([(c[0] - s * 1.0, ey + .7, 1.25), (c[0] + s * .4, ey + .62 + hood * .2, 1.2 - hood * .2), (c[0] + s * 1.3, ey + .02 + hood * .2, .95 - hood * .25), (c[0] + s * 2.2, ey - 1.5, .55 - hood * .3)], [.14, .18 + hood * .16, .12 + hood * .14, .01]), 1.3)
        b = p['bags'] * (0.2 + old * 0.5); f.path([(c[0] - s * 1.1, ey + .9, -0.8), (c[0], ey + .9, -1.1), (c[0] + s * 1.2, ey + 0.5, -0.9)], [0.02, 0.02 + b * 0.35, 0.02], 0.6) if b > .1 else None
    f.ell2((3.9, 4.95, -2.0), (1.8, 1.3, 1.1 + F * .5), 2.0)
    # ears: rim, inner fold, bowl, tragus, lobe
    E = p['ear'] * 1.0
    for s in (-1, 1):
        R = rot(0, 0, s * 19) @ rot(12); c = np.array([s * (7.0 * W + .60), -2.4, -1.3]); q = lambda *a: c + R @ (np.array([s * a[0], a[1], a[2]]) * E)
        f.ell(c, (0.34 * E, 1.55 * E, 2.7 * E), 0.25, '+', R); f.ell(q(.55, .15, .15), (.42 * E, 1.12 * E, 2.0 * E), .25, '-', R)
        rim = [(.1, 1.35, .3), (.3, 1.25, 1.6), (.42, .35, 2.65), (.46, -.8, 2.45), (.46, -1.5, 1.2), (.4, -1.6, -.2), (.3, -1.2, -1.5)]; f.path(*curve([q(*a) for a in rim], np.array([.17, .24, .27, .27, .25, .22, .2]) * E, 6), .28)
        fold = [(.12, .3, 1.75), (.24, -.35, 1.1), (.3, -.75, 0), (.24, -.55, -1.05), (.2, .1, -1.35)]; f.path(*curve([q(*a) for a in fold], np.array([.14, .24, .28, .26, .24]) * E, 6), .35)
        f.ell(q(.32, .35, -.35), (.4 * E, .55 * E, .78 * E), .22, '-', R); f.ell(q(.12, 1.05, -.45), (.24 * E, .3 * E, .42 * E), .25, '+', R); f.ell(q(.12, .45, -2.15), (.3 * E, .72 * E, .62 * E), .35, '+', R)
        f.cone(c + [s * -.75, 1.0, .6], c + [s * -.85, .9, -.9], .75 * E, .75 * E, .8)
    return f, p, dict(ex=ex, ey=ey, r=r, mz=mz, tz=tz, ty=ty, my=my, mw=mw, bz=bz, W=W, L=L, old=old, top=top, bot=bot, slant=.1 + p['slant'] * .28)
def front(f, x, z):
    """How far forward the face reaches at a point seen from the front."""
    i, k = int(round((x - f.lo[0]) / f.h)), int(round((z - f.lo[2]) / f.h)); c = f.v[i, :, k]; j = np.nonzero(c < 0)[0][-1]; return float(f.ax[1][j] + f.h * c[j] / (c[j] - c[j + 1]))
def lids(t, a, up):
    """Edge of a lid from the inner (-1) to the outer corner (1): the upper one is highest inside, the lower one lowest outside."""
    q = np.clip(1 - np.abs(t + (.16 if up > 0 else -.18) * (1 - t * t)) ** 2.4, 0, 1); return a * q ** .75
def lines(v, nrm, p, m):
    """Folds and wrinkles: the finished skin is pushed in along curves and bulges beside them."""
    old, F, L = m['old'], p['fat'], m['L']; d = np.zeros(len(v)); ax = np.c_[np.abs(v[:, 0]), v[:, 1:]]
    K_ = np.nonzero(nrm[:, 1] > -.3)[0]; S_ = ax[K_].astype(np.float32)
    def snap(q):
        """The points are given roughly; the fold has to lie on the skin of this very face."""
        e = S_ - np.array(q, np.float32); return S_[np.argmin(e[:, 0] ** 2 + e[:, 2] ** 2 + .03 * e[:, 1] ** 2)]
    def groove(pts, depth, width, side=None, puff=0.0, mid=False):
        nonlocal d
        pts = np.array([snap(q) for q in curve([tuple(q) for q in pts], None, 4)]); best = np.full(len(v), 1e9); lat = np.zeros(len(v)); al = np.zeros(len(v)); k = np.where(((ax > pts.min(0) - 3) & (ax < pts.max(0) + 3)).all(1))[0]
        if not len(k): return
        q = ax[k]; b = np.full(len(k), 1e9); l = np.zeros(len(k)); a = np.zeros(len(k)); n = len(pts) - 1
        for i in range(n):
            e = pts[i + 1] - pts[i]; t = np.clip(((q - pts[i]) @ e) / (e @ e), 0, 1); w = q - pts[i] - t[:, None] * e; dd = np.linalg.norm(w, axis=1); c = dd < b; b = np.where(c, dd, b); a = np.where(c, (i + t) / n, a)
            if side is not None: l = np.where(c, w @ np.array(side, float), l)
        fade = np.sin((np.clip(a, 0, 1) * (.5 if mid else 1) + (.5 if mid else 0)) * np.pi) ** (.5 if not mid else .8); g = -depth * np.exp(-(b / width) ** 2)
        if puff: g = g + puff * np.exp(-((l - width * 2.2) / (width * 2.4)) ** 2) * np.exp(-(b / (width * 5)) ** 2)
        d[k] += g * fade
    tz, mz, nw, ex, ey, mw = m['tz'], m['mz'], p['nosew'], m['ex'], m['ey'], m['mw']; sm = max(0, p['smile'])
    # from the wing of the nose around the mouth
    a = .115 + old * .23 + sm * .1 + F * .05; groove([(1.95 * nw, 9.0, tz - .1), (2.5, 8.9, tz - 1.1), (2.95, 8.5, mz + 1.2), (3.2, 8.1, mz + .1), (3.1, 8.1, mz - .8)], a * .9, .38, (1, .3, .3), a * .7)
    groove([(mw + .1, 8.4, mz - .1), (mw + .35, 8.0, mz - 1.0), (mw + .3, 7.9, mz - 2.0)], 0.004 + old * .028, .32, (1, 0, 0), .02 * old)
    groove([(1.05 * nw, m['ty'] - 1.0, tz + .42), (1.50 * nw, m['ty'] - 1.7, tz + .40), (1.85 * nw, m['ty'] - 2.4, tz + .0), (1.90 * nw, m['ty'] - 2.6, tz - .6)], .045, .20)
    # the crease of the upper lid, under the eye, crow's feet
    groove([(ex - 1.35, 7.6, .52), (ex - .5, 7.8, m['top'] + .42), (ex + .6, 7.7, m['top'] + .40), (ex + 1.6, 6.9, .42)], (.05 + old * .02) * (.35 if p['skin'] == 'east' else 1), .10, (0, 0, 1), .02)
    groove([(ex - 1.4, 8.0, -.75), (ex - .5, 8.1, -1.5), (ex + .6, 7.8, -1.75), (ex + 1.6, 7.1, -1.4)], .004 + old * .024 + p['bags'] * .016, .30, (0, 0, 1), .035 * old + p['bags'] * .020)
    groove([(ex - 1.2, 8.1, -.55), (ex, 8.25, -.82), (ex + 1.2, 7.7, -.65)], .008 + old * .014, .09)
    for z1, z2 in ((.35, .95), (.05, .2), (-.3, -.6)): groove([(ex + 1.65, 6.9, z1), (ex + 2.2, 6.4, (z1 + z2) / 2), (ex + 2.8, 5.7, z2)], (.010 + old * .030) * (1 + sm), .08)
    # forehead, between the brows, over the root of the nose
    if old > .1:
        for i, z in enumerate((3.3, 4.2, 5.2)): groove([(x, 9.0 - x * x * .07 - max(0, z - 3) * .3, z + .22 * math.sin(x * 1.1 + i) - x * .03) for x in np.linspace(0, 4.1 - i * .4, 8)], (.014 + old * .055), .16, mid=True)
    fr = .012 + old * .036 + max(0, p['brow']) * .025; groove([(.55, 9.15, .95), (.72, 9.2, 1.7), (.62, 9.1, 2.6)], fr, .20, (1, 0, 0), fr * .3); groove([(.0, 8.9, .75), (.5, 8.8, .7)], fr * .8, .14, mid=True)
    # cheek in front of the ear, jowl, neck
    groove([(3.4, 7.2, -9.2 * L), (3.4, 6.2, -10.6 * L)], old * .1, .3, (1, 0, 0), old * .06)
    for z in (-14.2, -16.0): groove([(x, 3.9 - x * x * .13 - (z + 14) * .1, z + x * .16) for x in np.linspace(0, 4, 6)], .03 + old * .07, .12, mid=True)
    # weathered skin: shallow lumps and fine creases, stronger with age
    face = np.clip((v[:, 1] - 1) / 4, 0, 1) * (v[:, 2] < 6.5); q = v * [1, .7, 1]; tex = noise(q, .9, 41) * .05 + noise(q, 2.2, 42) * .028 + noise(q * [1, 1, 1.7], 4.6, 43) * .016; eyes = np.exp(-(((ax[:, 0] - ex) / 1.7) ** 2 + (v[:, 2] / .55) ** 2)); d = d * 1.75 + tex * face * (.35 + old * .85) * (1 - np.clip(eyes * 1.2, 0, 1))
    return v + nrm * d[:, None]

# ------------------------------------------------------------------ colours
SKIN = dict(fair=(.53, .352, .262), ruddy=(.545, .328, .243), pale=(.565, .395, .305), olive=(.48, .325, .235), tan=(.385, .235, .15), east=(.50, .345, .235), brown=(.215, .118, .07), dark=(.125, .070, .046))
HAIR = dict(black=(.010, .009, .008), darkbrown=(.028, .018, .012), brown=(.060, .036, .021), chestnut=(.095, .046, .024), blond=(.30, .20, .10), sandy=(.20, .13, .07), red=(.19, .068, .026), grey=(.19, .18, .17), darkgrey=(.085, .08, .076), silver=(.36, .35, .33), white=(.56, .545, .51))
EYES = dict(brown=(.070, .032, .015), dark=(.028, .015, .010), blue=(.050, .080, .115), grey=(.065, .076, .082), green=(.06, .072, .042), hazel=(.115, .075, .03))
def brow_line(ax, p, m): return m['bz'] - .22 + np.interp(ax, [1.0, 2.2, 3.7, 4.6, 5.5], [-.14, .03, .18, .16, -.06])
def skin_colours(v, p, m):
    """Colour and, in the fourth column, roughness of the skin."""
    base = np.array(SKIN[p['skin']]); x, y, z = v[:, 0], v[:, 1], v[:, 2]; ax = np.abs(x); c = np.repeat(base[None], len(v), 0); dark = p['skin'] in ('brown', 'dark'); old = m['old']
    def tint(w, col, a): nonlocal c; w = np.clip(w, 0, 1)[:, None] * a; c = c * (1 - w) + np.array(col)[None] * w
    def blob(cx, cy, cz, rx, ry, rz): return np.exp(-(((ax - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 + ((z - cz) / rz) ** 2))
    n1, n2, n3 = noise(v, .5, 3), noise(v, 1.7, 5), noise(v, 5.5, 6); red = base * [.98, .70, .66]; rd = .95 if p['skin'] == 'ruddy' else .70; tint(blob(0, 8.5, 5, 5, 4, 2.6), base * [1.02, 1.0, .93], .6)
    tint(blob(4.2, 7.4, -3.2, 2.1, 3, 1.8) * (.75 + n2 * .5), red, .8 * rd); tint(blob(0, m['ty'], m['tz'], 1.7, 1.9, 1.2) * (.85 + n2 * .3), red, .8 * rd); tint(blob(8.2, -2.4, -1.4, 1.5, 3, 3.6), red * [1, .95, .95], .22); tint(blob(0, 9.6, -10, 2.0, 2, 1.2), red, .35); tint(blob(0, 3, -15, 5, 5, 3.4), red, .3)
    # eye sockets
    tint(blob(m['ex'] - .5, m['ey'] + 1.2, -.75, 1.5, 1.3, .6), base * [.70, .56, .58], .5 + .3 * old); tint(blob(m['ex'], m['ey'] + 1.2, .85, 1.7, 1.4, .5), base * [.72, .57, .53], .6); tint(blob(1.75, 7.6, .1, .5, 1, .8), base * [.78, .6, .58], .5)
    # the rims of the lids are pink and wet
    u = (ax - m['ex']) / 1.62; t = np.clip(u, -1, 1); zz = z - m['slant'] * t; eye = (np.abs(u) < 1.02) * (y > m['ey'] + .3); up, lo = lids(t, m['top'], 1), lids(t, m['bot'], -1); tint(np.exp(-((zz - up - .02) / .09) ** 2) * eye, base * [.42, .30, .27], .6); tint(np.exp(-((zz + lo + .02) / .08) ** 2) * eye, base * [.92, .68, .64], .5)
    # lips fade into the skin
    lz = z - m['mz'] - np.clip(ax - 1.2, 0, 2) * -.03; hi = .52 * p['lips'] * np.clip(1 - (ax / (m['mw'] + .1)) ** 2.2, 0, 1) ** .6 + (.06 * np.exp(-((ax - .5) / .35) ** 2) - .05 * np.exp(-(ax / .22) ** 2)); lo2 = .74 * p['lips'] * np.clip(1 - (ax / (m['mw'] + .05)) ** 2, 0, 1) ** .6
    w = np.clip((hi - lz) / .16 + .5, 0, 1) * np.clip((lz + lo2) / .22 + .5, 0, 1) * (y > m['my'] - 2.0) * (ax < m['mw'] + .1); ul = np.clip(lz / .12 + .5, 0, 1); tint(w * ul * (.9 + n3 * .3), base * ([.60, .46, .46] if dark else [.66, .43, .40]), .62); tint(w * (1 - ul) * (.9 + n3 * .3), base * ([.70, .52, .52] if dark else [.75, .50, .47] if p['hair'] not in ('woman', 'bun', 'updo') else [.74, .36, .36]), .62); tint(np.exp(-((lz + .03) / .06) ** 2) * (ax < m['mw']) * (y > m['my'] - 2), base * [.35, .2, .2], .55)
    if p['hair'] not in ('woman', 'bun', 'updo'):
        # shadow of the shaved beard, cooler than the cheeks
        b = np.exp(-np.clip(z + 5.2 - np.clip(ax - 2.4, 0, 9) * .62, 0, 9) ** 2 / .9) * np.exp(-np.clip(-13.2 - z, 0, 9) ** 2 / 1.5) * np.clip((y + .3) / 2, 0, 1) * (1 - np.clip(w * 2, 0, 1)); hc = np.array(HAIR[p['haircol']]); tint(b * (.8 + n3 * .5), base * [.66, .70, .74] + hc * .1 if hc.mean() < .2 else base * [.86, .88, .9], .46)
    # hair on the head darkens the skin below it
    if p['hair'] not in ('none',): tint(hairline(v, p, m) * .9, base * .45 + np.array(HAIR[p['haircol']]) * .5, .55)
    # the jaw keeps the light off the throat
    jx, jy, jz = (0, 2.0, 3.7, 5.2, 6.5, 7.35, 7.8), (9.0, 8.0, 6.6, 5.2, 3.9, 3.0, 2.6), (-11.3, -10.9, -9.9, -8.7, -7.2, -5.5, -3.6)
    if not p['beard']: dz, dy = np.interp(ax, jx, jz) - z, np.interp(ax, jx, jy) - y; tint(np.clip((dz - .1) / 1.5, 0, 1) * np.clip((dy - .1) / 2.0, 0, 1) * np.exp(-np.clip(dz - 4, 0, 9) / 5), base * [.40, .29, .25], .72 if p['hair'] not in ('woman', 'bun', 'updo') else .35)
    # blotches, small veins, spots of age
    n = n1 * .05 + n2 * .06 + n3 * .05 * (1 + old); c = c * (1 + n[:, None] * [.8, 1.25, 1.3]); vein = np.clip(1 - np.abs(noise(v, 3.2, 8)) * 9, 0, 1) * (blob(4.0, 7.6, -3.6, 1.7, 3, 1.4) + blob(1.4, 9.5, m['tz'], .8, 1.5, .8)); tint(vein, base * [.92, .5, .48], .22 * rd * (.4 + old))
    if old > .3: tint(np.clip((noise(v, 1.25, 11) - .62) * 9, 0, 1) * (z > -3), base * [.74, .62, .52], .4 * old)
    r = .52 - .13 * blob(0, 9.5, 3.5, 3.2, 3, 3) - .15 * blob(0, m['ty'], m['tz'] + .8, 1.4, 2, 1.6) + .10 * blob(5.6, 5.4, 2.2, 1.6, 2.4, 2.6) - .09 * w + n2 * .05 + n3 * .05; return np.c_[np.clip(c, 0, 1), np.clip(r, .22, .8)]
def skin_material():
    m = bpy.data.materials.new('skin'); m.use_nodes = True; nt = m.node_tree; N, K = nt.nodes, nt.links; b = N['Principled BSDF']; I = b.inputs; a = N.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; K.new(a.outputs[0], I['Base Color']); K.new(a.outputs[1], I['Roughness'])
    I['Subsurface Weight'].default_value = 1.0; I['Subsurface Radius'].default_value = (1.0, .34, .17); I['Subsurface Scale'].default_value = .11; I['Specular IOR Level'].default_value = .30; I['Coat Weight'].default_value = .012; I['Coat Roughness'].default_value = .28; co = N.new('ShaderNodeTexCoord'); prev = None
    # creases, pores, grain
    for kind, scale, dist, st in (('ShaderNodeTexNoise', 2.4, .030, .6), ('ShaderNodeTexVoronoi', 8.0, .020, .7), ('ShaderNodeTexNoise', 14, .014, .7)):
        t = N.new(kind); t.inputs['Scale'].default_value = scale; K.new(co.outputs['Object'], t.inputs['Vector']); u = N.new('ShaderNodeBump'); u.inputs['Strength'].default_value = st; u.inputs['Distance'].default_value = dist; K.new(t.outputs[0], u.inputs['Height'])
        if kind == 'ShaderNodeTexNoise': t.inputs['Detail'].default_value = 5
        if prev: K.new(prev.outputs[0], u.inputs['Normal'])
        prev = u
    K.new(prev.outputs[0], I['Normal']); return m

# ------------------------------------------------------------------ hair: every strand is combed over the skull
def march(f, root, dirs, length, lift, steps, rng, curl=0.0, settle=0.35, clump=0.0, lock=22):
    """Strands start at root and follow dirs(p) while staying lift centimetres above the skin; neighbours gather into locks."""
    n = len(root); P = np.zeros((n, steps, 3), np.float32); p = root.copy(); P[:, 0] = p; st = (length / (steps - 1))[:, None]; ph = rng.random((n, 3)) * 6.28; prev = None
    for i in range(1, steps):
        g = f.grad(p); d = dirs(p, i / (steps - 1)); d = d - g * (d * g).sum(1, keepdims=True); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
        if prev is not None: d = d * .6 + prev * .4; d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
        prev = d; t = i / (steps - 1); want = lift * np.minimum(1, t * 2.2) ** .6; p = p + d * st + (np.sin(ph + i * 1.9) * curl if curl else 0); dist = f.at(p); p = p + f.grad(p) * ((want - dist) * (settle + .4))[:, None]; P[:, i] = p
    if clump and n > lock * 4:
        from mathutils.kdtree import KDTree
        k = n // lock; kd = KDTree(k)
        for i in range(k): kd.insert(P[i, 0], i)
        kd.balance(); near = np.array([kd.find(q)[1] for q in P[:, 0]]); t = np.linspace(0, 1, steps)[None, :, None]; amount = clump * t ** 1.3 * (.55 + rng.random((n, 1, 1)) * .6); P = P + (P[near] - P) * np.clip(amount, 0, .95).astype(np.float32); P[f.at(P.reshape(-1, 3)).reshape(n, steps) < -.05] += 0
    return P
def roots(v, tri, mask, count, rng):
    """Even random points on the part of the skin where mask is above a random number."""
    a, b, c = v[tri[:, 0]], v[tri[:, 1]], v[tri[:, 2]]; w = np.linalg.norm(np.cross(b - a, c - a), axis=1) * np.clip(mask[tri].mean(1), 0, 1); s = w.sum()
    if s <= 0: return np.zeros((0, 3), np.float32)
    i = rng.choice(len(tri), count, p=w / s); u, q = rng.random((2, count)); k = u + q > 1; u[k], q[k] = 1 - u[k], 1 - q[k]; return (a[i] + (b[i] - a[i]) * u[:, None] + (c[i] - a[i]) * q[:, None]).astype(np.float32)
def fur(o, col, rng, length=1.6, count=60000):
    """Covers a finished mesh with hair that stands off and curls."""
    me = o.data; n = len(me.vertices); v = np.zeros(n * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); N = np.zeros(n * 3, np.float32); me.vertices.foreach_get('normal', N); N = N.reshape(-1, 3); i = rng.integers(0, n, count); a = v[i] + rng.normal(0, .06, (count, 3)); d = N[i] + np.stack([noise(a, .8, s) for s in (1, 2, 3)], -1) * 1.3 + [0, 0, -.35]; d /= np.linalg.norm(d, axis=1)[:, None]; L = length * (.5 + rng.random(count) * .7); t = np.linspace(0, 1, 6); b = np.stack([noise(a, 1.4, s) for s in (4, 5, 6)], -1); P = a[:, None] + d[:, None] * (t[None, :, None] * L[:, None, None]) + b[:, None] * (t[None, :, None] ** 2 * L[:, None, None]) * .8; return strands('fur', P.astype(np.float32), .014, col, rng, .4)
def strands(name, P, radius, col, rng, var=.25, rough=.46, tip=.35):
    n, k = P.shape[:2]; c = bpy.data.hair_curves.new(name); c.add_curves([k] * n); c.points.foreach_set('position', P.reshape(-1, 3).ravel()); t = np.linspace(0, 1, k); r = (radius * (1 - (1 - tip) * t ** 2))[None] * (0.7 + rng.random((n, 1)) * .6); c.points.foreach_set('radius', r.astype(np.float32).ravel())
    col = np.array(col); a = c.attributes.new('Col', 'FLOAT_COLOR', 'CURVE'); q = col[None] * (1 + (rng.random((n, 1)) - .5) * 2 * var)
    # a few grey hairs in the dark ones
    if col.mean() < .15 and name != 'lash': g = rng.random(n) < .04; q[g] = q[g] * .4 + .13
    if .15 < col.mean() < .6 and np.ptp(col) < .08: g = rng.random(n); q = q * np.where(g < .38, .30, np.where(g > .8, 1.5, .85))[:, None]     # grey is dark and white hair together
    a.data.foreach_set('color', np.c_[np.clip(q, 0, 1), np.ones(n)].astype(np.float32).ravel()); o = bpy.data.objects.new(name, c); bpy.context.scene.collection.objects.link(o)
    key = f'hair{rough}'; m = bpy.data.materials.get(key)
    if not m:
        m = bpy.data.materials.new(key); m.use_nodes = True; nt = m.node_tree; at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; h = nt.nodes.new('ShaderNodeBsdfHairPrincipled'); h.parametrization = 'COLOR'; h.inputs['Roughness'].default_value = rough; h.inputs['Radial Roughness'].default_value = .5; nt.links.new(at.outputs[0], h.inputs['Color']); nt.links.new(h.outputs[0], nt.nodes['Material Output'].inputs[0])
    c.materials.append(m); return o
def hairline(v, p, m):
    """1 where hair grows on the skull. bald: 0 full, .5 receding, 1 only a wreath."""
    x, y, z = v[:, 0], v[:, 1], v[:, 2]; ax = np.abs(x); b = p['bald']; wob = noise(v, .5, 20) * .30 + noise(v, 1.3, 21) * .16 + noise(v, 4.0, 22) * .30
    # over the forehead the line is nearly level, at the temples it turns down in a round corner; it recedes from the corners first
    front = 6.5 + p['forehead'] * .5 + b * 3.4 - np.clip(1.6 - ax, 0, 1.6) * p.get('peak', .12) * 1.6 + np.clip((ax - 1.8) / 2.6, 0, 1) ** 1.5 * (.25 + b * 3.4); temple = np.interp(z, [-1.4, -.6, .6, 2.0, 4.0, 5.5, 7.0, 9.0], [.2, 1.2, 2.1, 2.5, 2.75, 3.05, 3.4, 3.4]) - b * 2.6 * np.clip((z - .5) / 3, 0, 1)
    k = .9; p1, p2 = z - front, (temple - y) * .9; h = np.clip(k - np.abs(p1 - p2), 0, k) / k; fore = np.maximum(p1, p2) - h * h * k * .25; sd = z - np.interp(y, [-10, -6.5, -4.4, -2.6, -.8, .2, 1.2], [-7.4, -6.6, -4.0, 1.7, 1.9, -1.4, -.6]); a = np.where(y > .7, np.where(z > -1.1, fore, -2), sd) + wob * .8; w = np.clip(a / 1.0 + .42, 0, 1) ** 1.3
    if b > .45: top = np.clip((z - (10.4 - (b - .45) * 11.5) - np.clip(-y - 4.5, 0, 9) * .55 - wob) / 1.6, 0, 1); w = w * (1 - top * min(1, (b - .45) * 3.2))
    ear = np.exp(-((ax - 8.0) / 1.3) ** 2 - ((y + 2.4) / 2.0) ** 2 - ((z + 1.3) / 3.0) ** 2); return w * (1 - np.clip(ear * 2.2, 0, 1))
STYLE = dict(updo=(5.2, 1.7, .03), side=(6.0, .95, .02), back=(7.0, .6, 0), slick=(7.0, .28, 0), crew=(1.2, .6, 0), short=(2.1, .34, .008), curly=(3.4, .9, .16), wave=(6.4, 1.2, .05), brush=(2.8, 1.8, 0), centre=(6.0, .7, 0), fringe=(5.0, .45, 0), long=(9, 1.3, .03), woman=(9.5, 1.5, .05), bun=(9, .8, .02), shaved=(.45, .22, 0), tight=(1.4, .75, .16), pomp=(5.6, 1.45, .015))
def comb(style, part):
    def d(p, t):
        x, y, z = p[:, 0], p[:, 1], p[:, 2]; o = np.zeros_like(p); side = np.sign(x) * np.clip(np.abs(x) / 5, 0, 1); low = np.clip((5.5 - z) / 4, 0, 1)
        if style in ('side', 'wave', 'fringe'):
            q = np.clip((x * part - 2.8) / .5, -1, 1); o[:, 0] = part * q; o[:, 1] = -.75 if style != 'fringe' else np.where(q > 0, -.3, .35); o[:, 2] = np.where(q > 0, -.8, -.15)
        elif style == 'centre': o[:, 0] = np.sign(x); o[:, 1] = -.5; o[:, 2] = -.4
        elif style == 'pomp': up = np.clip(1 - t * 1.9, 0, 1) * np.clip((y + 1) / 5, 0, 1); o[:, 1] = -1 + up * .75; o[:, 2] = up * 1.5; o[:, 0] = side * .25
        elif style == 'updo': o[:, 1] = -.8 + noise(p, .55, 51) * 2.2; o[:, 0] = side * .3 + noise(p, .55, 52) * 2.2; o[:, 2] = .1 + noise(p, .55, 53) * 2.0; low = low * .45     # soft waves turning in locks
        elif style in ('back', 'slick', 'bun'): o[:, 1] = -1; o[:, 0] = side * .1; o[:, 2] = -.1
        elif style in ('woman', 'long'): o[:, 0] = np.sign(x) * .8; o[:, 1] = -.6; o[:, 2] = -.6
        elif style in ('brush',): o[:, 1] = .15; o[:, 2] = 1; o[:, 0] = side * .3
        elif style == 'curly': o[:, 1] = -.4 + noise(p, .75, 51) * 2.4; o[:, 0] = side * .3 + noise(p, .75, 52) * 2.4; o[:, 2] = .1 + noise(p, .75, 53) * 2.2
        else: o[:, 1] = -.6; o[:, 2] = .45; o[:, 0] = side * .3     # short hair stands up and back
        o = o * (1 - low[:, None]) + np.c_[np.zeros_like(x), np.full_like(x, -.75), np.full_like(x, -1.)] * low[:, None]; return o
    return d
def grow(f, v, tri, p, m, rng, dens=1.0):
    col = np.array(HAIR[p['haircol']]); st = p['hair']; out = []; under_cap = bool(p['cap']); st = 'short' if under_cap and st in ('brush', 'pomp', 'wave', 'curly', 'side', 'back', 'slick', 'centre', 'fringe') else st
    if st != 'none':
        L, lift, curl = STYLE[st if not (p['skin'] in ('dark', 'brown') and st not in ('woman', 'bun', 'long', 'shaved')) else 'tight']; mask = hairline(v, p, m); part = p.get('part') or (-1 if rng.random() < .75 else 1); lift = lift * p.get('volume', 1)
        if under_cap: mask = mask * (v[:, 2] < 4.2)
        tr = v[tri].mean(1); area = np.linalg.norm(np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]]), axis=1) / 2; n = int(np.clip((area * mask[tri].mean(1)).sum(), 20, 700) * (115 if L > 2 else 170) * dens); R = roots(v, tri, mask, n, rng)
        if len(R):
            z = R[:, 2]; low = np.clip((5.0 - z) / 4.5, 0, 1)
            if st not in ('woman', 'long', 'bun', 'updo', 'tight', 'curly'): low = np.maximum(low, np.clip((8.6 - z) / 4.6, 0, 1) * np.clip(np.abs(R[:, 0]) / 5.0, 0, 1) * np.clip((R[:, 1] + 9) / 4, 0, 1))     # the sides were cropped close
            ln = L * (1 - low * (.84 if st not in ('woman', 'long', 'bun', 'updo') else .1)) * (.6 + rng.random(len(R)) * .55); lf = (lift * (1 - low * (.86 if st != 'updo' else .45))) * rng.random(len(R)) ** .6 + .02; fly = rng.random(len(R)) < .02; lf[fly] += rng.random(fly.sum()) * .5
            if p['bald'] > .3: lf *= .5; ln *= .8
            out.append(strands('hair', march(f, R, comb(st, part), ln, lf, 9, rng, curl or .012, clump=.75 if L > 3 else .3), .013, col, rng, .3))
    x, y, z = v[:, 0], v[:, 1], v[:, 2]; ax = np.abs(x)
    # eyebrows: dense near the nose, thinning out to the temple
    mask = np.exp(-((z - brow_line(ax, p, m)) / (np.interp(ax, [1, 2.5, 4, 5.4], [.30, .33, .25, .13]) * (.6 + .4 * p['browt']))) ** 2) * np.interp(ax, [.8, 1.5, 3.4, 5.0], [0, .85, 1, 0]) * (y > 4.4); R = roots(v, tri, mask, int(1250 * p['browt']), rng); bc = np.array(HAIR[{'white': 'grey', 'silver': 'darkgrey', 'grey': 'darkgrey'}.get(p['haircol'], p['haircol'])])     # brows turn grey later than the head
    if len(R): out.append(strands('brows', march(f, R, lambda q, t: np.c_[np.sign(q[:, 0]), np.full(len(q), -.35), np.interp(np.abs(q[:, 0]), [1, 1.8, 3.6, 5], [1.3, .55, .05, -.45])], .7 + rng.random(len(R)) * .6, .13 * p['browt'] * rng.random(len(R)) + .02, 6, rng, clump=.25, lock=5), .0105, bc * .8 + np.array(SKIN[p['skin']]) * .05, rng, rough=.45))
    # lashes
    A = []
    for s in (-1, 1):
        for up, n, ln in ((1, 100, .40), (-1, 40, .20)):
            t = np.sort(rng.random(n)) * 1.8 - .88; e = lids(t, m['top'] if up > 0 else m['bot'], up); z0 = up * e + m['slant'] * t; u = t * 1.57; y0 = m['ey'] + np.sqrt(np.maximum((m['r'] + .13) ** 2 - (u / 1.20) ** 2 - z0 ** 2, .05)); o = np.stack([s * (m['ex'] + u), y0, z0 + up * .02], -1); d = np.stack([s * (u * .45), np.full(n, 1.), np.full(n, up * .25)], -1); d /= np.linalg.norm(d, axis=1)[:, None]; k = np.linspace(0, 1, 5)[None, :, None]; l = (ln * (.6 + rng.random(n) * .5))[:, None, None]; A.append(o[:, None] + d[:, None] * k * l + np.array([0, 0, up * .5])[None, None] * k ** 2 * l)
    out.append(strands('lash', np.concatenate(A).astype(np.float32), .008, np.minimum(col, .05) * .6 + .004, rng, rough=.4))
    mz, tz, my = m['mz'], m['tz'], m['my']; top, low_ = tz - 1.15, mz + .42; tc = np.array(HAIR[p.get('tachecol', p['haircol'])]) if p.get('tachecol', p['haircol']) else col
    def beard(mask, n, L, lift, d, r=.0135):
        soft = mask.astype(float); q = roots(v, tri, soft, int(n * 2.2), rng); w = noise(q, 1.6, 31) if len(q) else 0
        if len(q): out.append(strands('beard', march(f, q, d, L * (.5 + rng.random(len(q)) * .7 + w * .15), lift * (.15 + 1.25 * rng.random(len(q)) ** 1.5), 8, rng, .030, clump=.30, lock=7), r, tc, rng, .60))
    side = lambda a, b: (lambda q, t: np.c_[np.tanh(q[:, 0] / .7) * a, np.full(len(q), -.1), np.full(len(q), b)]); T = p['tache']
    def mo(aw, drop, full=1.0):
        """Outline of a moustache: thins out to the ends, hangs a little at the corners, sparse in the groove below the nose."""
        u = np.clip(ax / aw, 0, 1); hi = top + .02 - (1 - full) * 1.25 - ax * drop * .55 - u ** 3 * .42 * full; lo = low_ + .08 - ax * drop + u ** 4 * .25; wob = noise(v, 2.6, 41) * .16; return np.clip((hi + wob - z) / .42, 0, 1) * np.clip((z - lo + wob) / .30, 0, 1) * np.clip((aw + wob * 2 - ax) / .9, 0, 1) * (y > 6.2) * (1 - .12 * np.exp(-(ax / .10) ** 2))
    zone = (z < top) & (z > low_) & (y > 7.5)
    if T == 'tooth': beard(mo(1.75, .06, .72), 1900, .40, .09, side(.45, -.95), .0085)
    elif T == 'pencil': beard((np.abs(z - (low_ + .30 - ax * .14)) < .27 + noise(v, 2, 3) * .06) & (ax < 2.0 + noise(v, 2, 5) * .5) & (ax > .05) & (y > 7), 520, .42, .08, side(.5, -.9))
    elif T == 'small': beard(mo(2.35, .14, .42), 1900, .40, .09, side(.8, -.8), .0085)
    elif T == 'normal': beard(mo(2.60, .16, .66), 3000, .50, .13, side(.85, -.75), .0095)
    elif T == 'thick': beard(mo(2.80, .18, .86), 4400, .60, .20, side(.8, -.85), .0110)
    elif T == 'walrus': beard(mo(2.95, .22), 6000, .98, .32, side(.6, -1), .0115)
    elif T == 'handle': beard(mo(3.0, .10, .85), 3600, 2.1, .32, lambda q, t: np.c_[np.tanh(q[:, 0] / .5), np.full(len(q), -.15), np.full(len(q), -.35 + t * 1.5)]); beard(mo(1.6, .10, .85), 1700, .50, .20, side(.7, -.9), .0110)
    elif T == 'handle2': beard(mo(2.9, .22, .9), 6000, 3.0, .42, lambda q, t: np.c_[np.tanh(q[:, 0] / .5) * 1.2, np.full(len(q), -.10), np.full(len(q), -.62 + t * 1.75) + (mz + .8 - q[:, 2]) * .5], .0105); beard(mo(1.8, .12), 2600, .60, .28, side(.7, -.9), .0115)
    B = p['beard']; down = lambda q, t: np.c_[-q[:, 0] * .05, np.full(len(q), .25), np.full(len(q), -1.)]
    lipz = (np.abs(z - mz) < .85) & (ax < m['mw'] + .1); cheekline = np.clip((-7.0 + np.clip(ax - 2.7, 0, 9) * .85 + noise(v, 1.2, 33) * .35 - z) / .7, 0, 1) * ((ax > 2.5) | (z < mz - 1.0)); full = np.maximum(cheekline * (z > -13) * (y > .8), mo(3.6, .26)) * ~lipz
    if B == 'goatee': beard((ax < 1.9) & (z < mz - 1.2) & (z > -11.6) & (y > 6), 4500, 2.6, .7, down)
    elif B == 'van': beard(np.clip(1 - np.abs(ax - 2.55) / .55, 0, 1) * (z < mz + .9) * (z > mz - 2.2) * (y > 5), 2200, 1.0, .35, down, .0110); beard(np.clip((2.7 + np.clip(-z - 9, 0, 3) * .25 - ax) / .6, 0, 1) * (z < mz - .85) * (z > -12.6) * (y > 4), 8500, 2.4, .8, down, .0115)
    elif B == 'full': beard(full, 16000, 2.2, .85, down, .0115)
    elif B == 'long': beard(cheekline * ~lipz * (z > -13) * (y > .8), 17000, 5.0, 1.5, down, .0115); beard(mo(3.7, .30), 7000, 1.7, .5, side(.7, -1), .0115)
    elif B == 'short': beard(full, 17000, .75, .28, down, .010)
    elif B == 'stubble': beard(full, 9000, .25, .08, down, .02)
    elif B == 'chops': beard((ax > 4.2) & (z < 1) & (z > -9) & (y > .8) & (y < 6.8), 7000, 1.6, .9, down)
    return out

def eyeballs(p, m, material):
    """Ball with iris and pupil; rings run around the axis of sight. A pink corner closes the slit towards the nose."""
    from kit import mesh, mat
    ir = np.array(EYES[p['eyes']]); look = math.radians(-p['yaw'] * .55); rng = np.random.default_rng(5); fib = rng.random(180)
    for s in (-1, 1):
        nr, ns = 64, 90; th = np.linspace(0, 2.4, nr) ** 1.0; ph = np.linspace(0, 2 * np.pi, ns, endpoint=False); T, H = np.meshgrid(th, ph, indexing='ij'); R = m['r'] + .05 * np.exp(-(T / .36) ** 4); v = np.stack([R * np.sin(T) * np.cos(H), R * np.cos(T), R * np.sin(T) * np.sin(H)], -1).reshape(-1, 3); t = T.ravel(); h = H.ravel(); streak = .6 + .8 * fib[(h / (2 * np.pi) * 180).astype(int) % 180]; k = np.clip((t - .17) / .3, 0, 1)
        iris = ir[None] * (streak * (1.35 - .5 * k))[:, None] + np.array([[.05, .028, .010]]) * np.exp(-((t - .2) / .07) ** 2)[:, None]; white = np.array([[.40, .355, .32]]) * (1 - .3 * np.clip(t - .6, 0, 1))[:, None]; red = np.clip((np.abs(np.cos(h)) - .4) * (t - .5) * 1.6, 0, 1)[:, None] * [0, .32, .34]; white = white * (1 - red); a = np.clip((t - .165) / .03, 0, 1)[:, None]; b = np.clip((t - .455) / .06, 0, 1)[:, None]; ring = np.exp(-((t - .455) / .05) ** 2)[:, None]; c = np.clip((.003 * (1 - a) + iris * a) * (1 - ring * .75) * (1 - b) + white * b, 0, 1)
        i = np.arange((nr - 1) * ns).reshape(nr - 1, ns); q = np.stack([i, i + ns, np.roll(i, -1, 1) + ns, np.roll(i, -1, 1)], -1).reshape(-1, 4); a = look + p.get('gaze', 0); v = v @ np.array([[np.cos(a), np.sin(a), 0], [-np.sin(a), np.cos(a), 0], [0, 0, 1]]); mesh('eye', v + [s * m['ex'], m['ey'], 0], [], q, material, True, c)
        g = Field((s * (m['ex'] - 1.42) - .5, m['ey'] + .2, -.5), (s * (m['ex'] - 1.42) + .5, m['ey'] + 1.2, .4), .05); g.ell((s * (m['ex'] - 1.33), m['ey'] + .50, -.09), (.30, .30, .20)); P, tr, qu = g.mesh(); mesh('caruncle', P, tr, qu, mat('caruncle', (.42, .17, .14), .25, sss=.3))
