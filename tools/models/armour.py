"""Tanks. Three hulls of different schools, each after photographs of a real construction (docs/REFERENCES.md): the light one riveted
with four large wheels on leaf springs, the medium one with a cast turret and three two-wheeled bogies, the heavy one made of upright
plates with overlapping wheels and a track seventy centimetres wide. Turrets and guns fit all of them. Metres, +Y forward."""
import math, numpy as np, solid
from solid import *
from solid import M
def dbl(f): f(1); f(-1)
def fine(): return solid.FINE

# ------------------------------------------------------------------ guns: (length, calibre radius, muzzle brake, breech sleeve)
GUNS = dict(mg_t=(.7, .014, 0, .03), cannon_s1=(1.15, .028, 0, .05), cannon_s2=(1.6, .032, 0, .055), howitzer_s=(.9, .055, 0, .085), cannon_m1=(1.8, .042, 0, .07), cannon_m2=(2.5, .046, 0, .075), hv_m1=(2.9, .042, 1, .07), hv_m2=(3.6, .046, 1, .078), howitzer_m=(1.35, .075, 0, .11), rocket_m=(1.2, 0, 0, 0), cannon_l1=(3.4, .062, 0, .1), hv_l=(4.6, .062, 1, .098), howitzer_l=(1.9, .105, 0, .15), howitzer_x=(2.1, .14, 1, .19), flak_s=(1.3, .02, 0, .04), flak_m=(1.9, .028, 1, .05), flak_l=(3.6, .055, 1, .085))
def barrel(p, gun, up=0.0, m='paint'):
    """Tapered tube in two steps with a bore that can be looked into; a double-baffle brake on the long guns."""
    L, r, brake, sl = GUNS[gun]; p = np.array(p, float); e = math.radians(up); d = np.array([0, math.cos(e), math.sin(e)]); q = r / L; bore = [(1.0, r * .60), (1 - 4 * q, r * .56), (1 - 4 * q, 0)]
    prof = [(-.05, sl), (.22, sl * .97), (.235, sl * .90), (.24, r * 1.42), (.60, r * 1.24), (.605, r * 1.12), (.62, r * 1.10)]
    if brake: prof += [(1 - 7.2 * q, r * 1.02), (1 - 7 * q, r * 1.5), (1 - 6.4 * q, r * 1.62), (1 - 5.4 * q, r * 1.62), (1 - 5.2 * q, r * 1.05), (1 - 3.6 * q, r * 1.05), (1 - 3.3 * q, r * 1.75), (1 - 2.0 * q, r * 1.80), (1 - 1.8 * q, r * 1.15), (1 - 1.0 * q, r * 1.15), (1 - .9 * q, r * 1.45), (1.0, r * 1.40)]
    else: prof += [(1 - 2.4 * q, r), (1 - 2.3 * q, r * 1.13), (1 - .15 * q, r * 1.13), (1.0, r * 1.06)]
    turn(p, p + d * L, prof + (bore if fine() else [(1.0, 0)]), m, 32, smooth=30); turn(p + d * (L - 3.9 * r), p + d * (L - 3.8 * r), [(0, r * .57), (1, r * .57)], 'black', 16) if fine() else None
def machine_gun(p, d, k=1.0, big=False):
    """Air-cooled gun with a perforated jacket; the big one stands on the turret with its box of rounds."""
    p, d = np.array(p, float), np.array(d, float); d /= np.linalg.norm(d); L = (1.25 if big else .42) * k; turn(p, p + d * L, [(0, .026 * k), (.55, .024 * k), (.56, .013 * k), (.96, .013 * k), (.96, .018 * k), (1, .018 * k), (1, 0)], 'gun', 14)
    if big:
        box(p - d * .2, (.075, .5, .11), 'gun', .01); box(p - d * .25 + [.13, 0, .0], (.16, .24, .18), 'paint2', .01); cyl(p - d * .1 - [0, 0, .32], p - d * .1, .028, 'gun', n=12); [cyl(p - d * .47 + [s * .05, 0, .03], p - d * .47 + [s * .05, 0, -.07], .012, 'gun', n=8) for s in (-1, 1)]

# ------------------------------------------------------------------ running gear
def road_wheel(r, w, kind):
    """Wheel standing across X at the origin, face to +X. spoke: pressed spokes behind a tyre, dish: large plate with a ring of bolts, tyre: heavy dish with a thick tyre."""
    n = 40; t = dict(spoke=.80, dish=.90, tyre=.86)[kind]; a, b = (-w / 2, 0, 0), (w / 2, 0, 0)
    if not fine(): turn(a, b, [(0, 0), (0, r), (1, r), (1, r * t)], 'rubber', 30, caps=False); turn(a, b, [(.95, r * t), (.78, r * .5), (.98, r * .2), (.98, 0)], 'paint', 30, caps=False); return
    turn(a, b, [(0, r * t), (0, r * .965), (.08, r), (.92, r), (1, r * .965), (1, r * t)], 'rubber', n, caps=False)
    if kind == 'spoke':
        turn(a, b, [(.02, r * (t + .01)), (.02, r * .66), (.25, r * .62), (.75, r * .62), (.98, r * .66), (.98, r * (t + .01))], 'paint', n, caps=False); turn((-w * .1, 0, 0), (w * .1, 0, 0), [(0, 0), (0, r * .64), (1, r * .64), (1, 0)], 'dark', n)
        for k in np.arange(6) * np.pi / 3: u = np.array([0, math.cos(k), math.sin(k)]); v = np.array([0, -math.sin(k), math.cos(k)]); loft([[u * r * q + v * r * h * s + np.array([w * x, 0, 0]) for s, x in ((-1, .14), (-1, .30 + .1 * (1 - q)), (1, .30 + .1 * (1 - q)), (1, .14))] for q, h in ((.16, .15), (.40, .10), (.70, .15))], 'paint', .004)
        turn((-w * .1, 0, 0), (w * .62, 0, 0), [(0, r * .28), (.72, r * .27), (.8, r * .20), (.98, r * .18), (1, r * .13), (1, 0)], 'paint', 28)
    else:
        d = kind == 'dish'; turn(a, b, [(.05, 0), (.05, r * t), (1.0, r * t), (1.0, r * (t - .05)), (.86, r * (t - .08)), (.70 if d else .52, r * .52), (.76 if d else .50, r * .32), (.90 if d else .80, r * .28), (.96 if d else 1.0, r * .25), (1.12, r * .17), (1.14, r * .14), (1.14, 0)], 'paint', n, smooth=28)
        nut = lambda q, k, s, x: ball((w * x, math.cos(k) * r * q, math.sin(k) * r * q), r * s, 'paint', 8)
        [nut(t - .045, k, .022, .5) for k in np.arange(20) * np.pi / 10] if d else None; [nut(.225, k, .028, .44) for k in np.arange(8) * np.pi / 4]
def sprocket(r, w, teeth=15, holes=7):
    a, b = (-w / 2, 0, 0), (w / 2, 0, 0)
    if not fine(): turn(a, b, [(0, 0), (0, r), (1, r), (1, 0)], 'paint', 24); return
    for x in (-w * .28, w * .28):
        o = []
        for k in range(teeth): c = 2 * np.pi * k / teeth; q = np.pi / teeth; o += [(r * .90, c - q * .95), (r * .92, c - q * .55), (r * 1.10, c - q * .18), (r * 1.10, c + q * .18), (r * .92, c + q * .55)]
        loft([[(x + e, math.cos(k) * h, math.sin(k) * h) for h, k in o] for e in (-w * .045, w * .045)], 'track', .004)
    turn(a, b, [(.12, 0), (.12, r * .80), (.94, r * .80), (.97, r * .72), (.92, r * .66), (.88, r * .40), (1.0, r * .34), (1.06, r * .20), (1.08, 0)], 'paint', 40, smooth=28); [turn((w * .30, math.cos(k) * r * .53, math.sin(k) * r * .53), (w * .412, math.cos(k) * r * .53, math.sin(k) * r * .53), [(0, r * .11), (1, r * .11), (1, 0)], 'dark', 16) for k in np.arange(holes) * 2 * np.pi / holes]; [ball((w * .46, math.cos(k) * r * .76, math.sin(k) * r * .76), r * .028, 'paint', 8) for k in np.arange(14) * np.pi / 7]; [ball((w * .50, math.cos(k) * r * .27, math.sin(k) * r * .27), r * .028, 'paint', 8) for k in np.arange(8) * np.pi / 4]
def link(w, p, t, kind):
    """One shoe lying on its inner side; the ground is towards -Z."""
    if kind == 'pads': box((0, 0, 0), (w * .86, p * .80, t), 'rubber', .006); [box((s * w * .20, 0, -t * .75), (w * .46, p * .22, t * .7), 'track', .005, rot(0, 0, s * 24)) for s in (-1, 1)]; [box((s * w * .47, 0, -t * .1), (w * .07, p * .98, t * 1.25), 'track', .008) for s in (-1, 1)]; [cyl((-w * .5, y, 0), (w * .5, y, 0), t * .36, 'track', n=8) for y in (-p * .42, p * .42)]; [box((s * w * .46, 0, t * .95), (w * .05, p * .34, t * 1.2), 'track', .006) for s in (-1, 1)]
    elif kind == 'wide': box((0, 0, 0), (w, p * .72, t * .8), 'track', .006); box((0, -p * .12, -t * .7), (w * .99, p * .16, t * .9), 'track', .006); [box((x * w, p * .16, -t * .5), (w * .10, p * .42, t * .6), 'track', .005) for x in (-.45, -.2, .2, .45)]; [cyl((x * w - w * .045, p * .46 * s, 0), (x * w + w * .045, p * .46 * s, 0), t * .55, 'track', n=8) for i, x in enumerate(np.linspace(-.44, .44, 9)) for s in (1 if i % 2 else -1,)]; [box((s * w * .16, 0, t * 1.1), (w * .045, p * .5, t * 1.8), 'track', .01) for s in (-1, 1)]
    else: [box((s * w * .34, 0, 0), (w * .32, p * .78, t), 'track', .006) for s in (-1, 1)]; [box((0, s * p * .27, 0), (w * .5, p * .2, t), 'track', .004) for s in (-1, 1)]; box((0, 0, -t * .65), (w * .98, p * .15, t * .8), 'track', .005); [cyl((-w * .5, y, 0), (w * .5, y, 0), t * .5, 'track', n=8) for y in (-p * .44, p * .44)]; [box((s * w * .13, 0, t * .9), (w * .05, p * .5, t * 1.5), 'track', .006) for s in (-1, 1)]
def belt(circles, x, w, p, t, kind, sag=None):
    """Track round the wheels; the upper run hangs between its supports."""
    P = np.array(around([(y, z, r + t * .5) for y, z, r in circles], 14 if fine() else 5), float); P = np.r_[P, P[:1]]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; s = np.linspace(0, L[-1], 700 if fine() else 90); P = np.c_[np.interp(s, L, P[:, 0]), np.interp(s, L, P[:, 1])]
    if sag:
        ys, k = sag; ys = np.array(sorted(ys)); mid = (P[:, 1].max() + P[:, 1].min()) / 2 + .02
        for a, b in zip(ys, ys[1:]): u = (P[:, 0] - a) / (b - a); P[:, 1] -= np.where((u > 0) & (u < 1) & (P[:, 1] > mid), k * (b - a) * 4 * u * (1 - u), 0)
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    if not fine():
        Q = P[:-1:2]; c = Q.mean(0); D = np.roll(Q, -1, 0) - np.roll(Q, 1, 0); N = np.c_[D[:, 1], -D[:, 0]] / np.linalg.norm(D, axis=1)[:, None]; R = [Q - N * t * .4, Q + N * t * .8]; loft([[(x + e * w / 2, *q) for q in R[k]] for e, k in ((-1, 0), (-1, 1), (1, 1), (1, 0), (-1, 0))], 'track', 0, False); return
    n = int(round(L[-1] / p)); q = L[-1] / n; me = stamp(lambda: link(w, q, t, kind)); at = lambda d: np.array([np.interp(d % L[-1], L, P[:, k]) for k in (0, 1)])
    for i in range(n): a, b = at((i + .02) * q), at((i + .98) * q); d = b - a; put(me, (x, *(a + b) / 2), rot(math.degrees(math.atan2(d[1], d[0]))))
def rivet_line(pts, step=.085, r=.011, m='paint'):
    """Heads of rivets along a line."""
    if not fine(): return
    P = np.array(pts, float); me = bolt(r, m)
    for a, b in zip(P, P[1:]):
        n = max(2, int(np.linalg.norm(b - a) / step) + 1); [put(me, a + (b - a) * i / (n - 1)) for i in range(n)]
def bolt(r, m='paint'): return stamp(lambda: ball((0, 0, 0), r, m, 8))

# ------------------------------------------------------------------ things carried outside
def roll(a, b, r, m='canvas'):
    """Rolled tarpaulin with two straps."""
    a, b = np.array(a, float), np.array(b, float); n = 26 if fine() else 5; g = np.random.default_rng(int(abs(a[0] * 100 + a[1] * 37)) + 3); u, v = frame_(b - a); t = np.linspace(0, 2 * np.pi, 22 if fine() else 6, endpoint=False); f = g.uniform(0, 6, 4); loft([[a + (b - a) * q + (u * math.cos(k) + v * math.sin(k)) * r * (1 + .06 * math.sin(3 * k + f[0] + q * 5) + .05 * math.sin(q * 19 + f[1]) + .03 * math.sin(7 * k + f[2]) - .14 * sum(math.exp(-((q - w) / .03) ** 2) for w in (.25, .75))) for k in t] for q in np.linspace(0, 1, n)], m, smooth=60)
    if fine(): [turn(a + (b - a) * (w - .012), a + (b - a) * (w + .012), [(0, r * .90), (0, r * .93), (1, r * .93), (1, r * .90)], 'leather', 24) for w in (.25, .75)]
def can(p, rz=0):
    """Jerrycan."""
    def f(): box((0, 0, .22), (.16, .33, .42), 'paint2', .03); [box((s * .081, 0, .22), (.008, .04, .30), 'paint2', .003, rot(a)) for s in (-1, 1) for a in (38, -38)]; [tube([(x, -.10, .43), (x, -.08, .48), (x, .06, .48), (x, .08, .43)], .010, 'paint2', 6) for x in (-.045, 0, .045)]; cyl((0, .12, .42), (0, .15, .47), .03, 'paint2', n=12)
    moved(f, p, rot(0, 0, rz))
def shovel(a, b, up=(0, 0, 1)): a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.linalg.norm(b - a); tube([a, a + (b - a) * .72], .017, 'wood', 8); u = np.cross(d, up); loft([[a + (b - a) * q + u * w * s + np.array(up) * h for s, h in ((-1, .012), (0, 0), (1, .012))] for q, w in ((.70, .03), (.76, .10), (.92, .10), (1, .02))], 'gun', 0, False, False)
def lamp(p, r=.085):
    p = np.array(p, float); turn(p - [0, .13, 0], p, [(0, r * .3), (.3, r * .8), (.85, r), (1, r)], 'paint', 24); turn(p, p + [0, .012, 0], [(0, r * .92), (.6, r * .8), (1, 0)], 'glass', 24)
    if fine(): cyl(p - [0, .07, r * 2], p - [0, .07, 0], .014, 'gun', n=8); [tube([p + [s * r * 1.5, -.1, -r * 2], p + [s * r * 1.5, .06, -r * .5], p + [s * r * 1.3, .07, r * .9], p + [0, .05, r * 1.6]], .008, 'paint', 6) for s in (-1, 1)]
def shackle(p, r=.07): p = np.array(p, float); [box(p + [s * r * .7, -.02, 0], (.03, .14, .13), 'paint', .01) for s in (-1, 1)]; tube([p + [r * .55 * math.cos(k), .05 + r * 1.5 * math.sin(k) * (math.sin(k) > 0), -.09 * math.sin(k)] for k in np.linspace(0, np.pi, 9)], .017, 'gun', 8)
def cable(pts, r=.016):
    """Steel rope with an eye at both ends."""
    if fine(): from field import curve; Q = curve(pts, n=7); tube(Q, r, 'gun', 8); [tube([np.array(e) + [0, .06 * math.cos(k), .035 * math.sin(k)] for k in np.linspace(0, 2 * np.pi, 13)], r * .8, 'gun', 6) for e in (pts[0], pts[-1])]
def hatch(c, r, m='paint', square=False):
    c = np.array(c, float)
    if square: box(c + [0, 0, .015], (r * 2, r * 1.7, .035), m, .012); [box(c + [s * r * .6, -r * .85, .02], (.07, .07, .035), m, .008) for s in (-1, 1)]; tube([c + [-.06, 0, .035], c + [-.05, 0, .065], c + [.05, 0, .065], c + [.06, 0, .035]], .008, 'gun', 6) if fine() else None; return
    turn(c, c + [0, 0, .05], [(0, r * 1.12), (.6, r * 1.10), (.6, r), (1, r * .96), (1, 0)], m, 32); box(c + [0, -r * 1.05, .03], (.16, .07, .04), m, .008); tube([c + [-.07, .02, .045], c + [-.05, .02, .08], c + [.05, .02, .08], c + [.07, .02, .045]], .009, 'gun', 6) if fine() else None
def cupola(c, r, h, slits=7, m='paint', lid=0):
    """Commander's drum with vision slits; lid is the angle of the open hatch."""
    c = np.array(c, float); turn(c - [0, 0, .02], c + [0, 0, h], [(0, r * 1.14), (.16, r * 1.12), (.17, r), (.80, r), (.82, r * 1.05), (.96, r * 1.05), (1, r * .98), (1, 0)], m, 40, smooth=30)
    if fine(): [(box(c + np.array([math.sin(a) * r * 1.0, math.cos(a) * r * 1.0, h * .50]), (r * .46, .07, h * .34), m, .01, rot(0, 0, -math.degrees(a))), box(c + np.array([math.sin(a) * (r + .037), math.cos(a) * (r + .037), h * .50]), (r * .32, .006, h * .11), 'glass', 0, rot(0, 0, -math.degrees(a)))) for a in np.arange(slits) * 2 * np.pi / slits]
    hatch(c + [0, 0, h], r * .74, m)
def louvres(c, s, n, m='paint', along='y'):
    """Grille of slanted slats in a frame."""
    c = np.array(c, float); w, l = s
    if not fine(): box(c, (w, l, .02), 'dark', 0); return
    box(c, (w, l, .012), 'black', 0); [box(c + [k * w / 2, 0, .02], (.035, l + .03, .045), m, .008) for k in (-1, 1)]; [box(c + [0, k * l / 2, .02], (w + .03, .035, .045), m, .008) for k in (-1, 1)]; [box(c + [0, -l / 2 + l * (i + .5) / n, .02], (w, l / n * .62, .008), m, .002, rot(28)) for i in range(n)]
def ball_mount(p, d, r=.17, gun=True): p, d = np.array(p, float), np.array(d, float); d /= np.linalg.norm(d); turn(p - d * .05, p + d * .06, [(0, r * 1.25), (.5, r * 1.22), (.8, r * 1.02), (1, r * .86)], 'paint', 28); ball(p + d * .03, r * .74, 'cast', 20); machine_gun(p + d * .1, d) if gun else None
def exhaust(a, b, r): turn(a, b, [(0, r * .5), (.06, r), (.9, r), (.96, r * .6), (1, r * .5), (1, 0)], 'rust', 20)

# ------------------------------------------------------------------ hulls; each returns where the turret stands and how wide the hull is
def track_pair(circles, hw, w, p, t, kind, sag): dbl(lambda s: belt(circles, s * hw, w, p, t, kind, sag))
def light_hull():
    p = 'paint'; hw = .92; t = .035; side([(-2.02, .62), (-1.6, .42), (1.72, .42), (1.98, .56), (1.98, 1.00), (.98, 1.12), (-2.15, 1.12)], -.72, .72, p, .012)
    side([(.98, 1.08), (.86, 1.60), (-.88, 1.60), (-.88, 1.08)], -.92, .92, p, .012); side([(-.86, 1.10), (-.86, 1.50), (-1.45, 1.46), (-2.18, 1.22), (-2.18, 1.10)], -.74, .74, p, .012)
    wl = [1.27, .46, -.42, -1.23]; R = .385; z = R + .05; f = fine(); wm = stamp(lambda: road_wheel(R, .13, 'dish')); sp = stamp(lambda: sprocket(.315, .20, 17, 8)); idl = stamp(lambda: sprocket(.26, .18, 17, 6)); rr = stamp(lambda: road_wheel(.11, .12, 'tyre'))
    def g(s):
        F = rot(0, 0, 0 if s > 0 else 180); [put(wm, (s * (hw + .02), y, z), F) for y in wl]; put(sp, (s * hw, 1.93, .74), F); put(idl, (s * hw, -1.96, .62), F); [put(rr, (s * hw, y, .965), F) for y in (.62, -.55)]
        if f:
            for c in ((wl[0] + wl[1]) / 2, (wl[2] + wl[3]) / 2):
                [box((s * .80, c, .60 + i * .026), (.07, .62 - i * .075, .022), 'gun', .004) for i in range(7)]; cyl((s * .72, c, .52), (s * .90, c, .52), .07, p, n=16); [tube([(s * .82, c, .52), (s * .82, c + e * .40, z)], .032, p, 8) for e in (-1, 1)]
        # mudguard: long flat sheet, turned up in front, on brackets
        P = [(2.28, 1.02), (2.12, 1.13), (1.80, 1.14), (.95, 1.12), (-1.9, 1.12), (-2.22, 1.05)]; loft([[(s * .73, *a), (s * 1.10, *a), (s * 1.10, a[0], a[1] - .018), (s * .73, a[0], a[1] - .018)] for a in P], p, .003); loft([[(s * 1.10, a[0], a[1]), (s * 1.10, a[0], a[1] - .06)] for a in P], p, 0, False, False)
        if f:
            [loft([[(s * .73, y, 1.10), (s * 1.06, y, 1.10), (s * .73, y, .94)], [(s * .73, y + .015, 1.10), (s * 1.06, y + .015, 1.10), (s * .73, y + .015, .94)]], p, 0) for y in (1.55, .4, -.7, -1.7)]
            rivet_line([(s * .925, .90, 1.13), (s * .925, .80, 1.565), (s * .925, -.84, 1.565), (s * .925, -.84, 1.13)]); rivet_line([(s * .925, .86, 1.15), (s * .925, -.82, 1.15)], .10); rivet_line([(s * .745, -.95, 1.44), (s * .745, -1.5, 1.41), (s * .745, -2.12, 1.20)]); rivet_line([(s * .725, 1.9, .98), (s * .725, 1.9, .60)])
        shackle((s * .46, 2.02, .66))
    dbl(g); track_pair([(wl[3], z, R), (wl[0], z, R), (1.93, .74, .305), (.62, .965, .11), (-.55, .965, .11), (-1.96, .62, .25)], hw, .29, .105, t, 'open', ([1.93, .62, -.55, -1.96], .03))
    if f:
        from numpy import linspace as L_; rivet_line([(-.68, 1.99, .96), (.68, 1.99, .96)]); rivet_line([(-.68, 1.99, .60), (.68, 1.99, .60)]); [rivet_line([(x, .975 - (zz - 1.13) * .23 + .008, zz) for zz in (1.14, 1.57)], .075) for x in (-.88, .88, -.02)]; rivet_line([(-.86, .885, 1.575), (.86, .885, 1.575)]); rivet_line([(-.86, .985, 1.15), (.86, .985, 1.15)]); rivet_line([(-.66, 1.90, 1.02), (.66, 1.90, 1.02)]); rivet_line([(-.68, .02, 1.605), (.0, .78, 1.605)], .1)
        # driver's visor, bow gun, lamps, tools, boxes
        box((.42, .94, 1.38), (.42, .07, .19), p, .015, rot(13)); box((.42, .985, 1.385), (.26, .015, .035), 'black', 0, rot(13)); [box((.42, .97, 1.385 + k * .05), (.34, .03, .014), p, .003, rot(13)) for k in (-1, 1)]; ball_mount((-.44, .935, 1.36), (0, 1, .23), .15); lamp((.86, 2.06, 1.30), .075); lamp((-.86, 2.06, 1.30), .075); box((.2, 1.45, 1.075), (.62, .52, .02), p, .006, rot(-7)); [box((x, 1.18, 1.115), (.10, .06, .03), p, .006, rot(-7)) for x in (.02, .38)]
        box((.95, -.30, 1.22), (.24, .62, .18), p, .012); box((.95, -.30, 1.32), (.25, .64, .02), p, .006); cyl((.95, -1.35, 1.24), (.95, -1.85, 1.24), .115, 'rust', n=24); tube([(.95, -1.35, 1.24), (.95, -1.15, 1.24), (.80, -1.05, 1.24)], .035, 'rust', 10); shovel((1.00, 1.62, 1.16), (1.00, .62, 1.16)); tube([(.88, 1.55, 1.16), (.88, .75, 1.16)], .014, 'gun', 8); louvres((.32, -1.35, 1.475), (.42, .62), 8); louvres((-.32, -1.35, 1.475), (.42, .62), 8); roll((-.62, -1.98, 1.36), (.62, -1.98, 1.36), .11); cable([(.93, .7, 1.30), (.94, .2, 1.24), (.94, -.55, 1.40)], .013); box((.93, .55, 1.40), (.02, .22, .10), p, .006); box((.945, .55, 1.40), (.01, .13, .022), 'black', 0)
        tube([(-.84, -.7, 1.6), (-.85, -.74, 2.9)], .006, 'dark', 6)
    return dict(z=1.60, y=-.02, s=.80, w=.90, front=(.93, 1.10))
def medium_hull():
    p = 'paint'; hw = 1.05; t = .042; f = fine()
    side([(-2.30, .72), (-2.05, .47), (1.85, .47), (2.15, .60), (2.15, 1.14), (-2.35, 1.14)], -.83, .83, p, .012); U = [(2.40, 1.10), (1.62, 1.88), (-.95, 1.88), (-2.42, 1.68), (-2.72, 1.36), (-2.55, 1.10)]; side(U, -1.31, 1.31, p, .014)
    # rounded cast nose with its bolted flanges
    turn((-.85, 2.08, .86), (.85, 2.08, .86), [(0, .33), (0, .40), (.03, .43), (.30, .445), (.70, .445), (.97, .43), (1, .40), (1, .33)], 'cast', 56, smooth=50)
    dG = np.array([-.78, .78]) / math.hypot(.78, .78); nG = np.array([dG[1], -dG[0]]); G = lambda x, k, h=0.0: np.array([x, *(np.array([2.40, 1.10]) + dG * k + nG * h)]); RG = rot(-45)
    R = .255; z = R + t; by = [1.36, -.05, -1.46]; wl = [b + e for b in by for e in (.35, -.35)]; wm = stamp(lambda: road_wheel(R, .22, 'spoke')); sp = stamp(lambda: sprocket(.325, .34, 13, 6)); idl = stamp(lambda: road_wheel(.28, .22, 'spoke')); rr = stamp(lambda: road_wheel(.095, .22, 'tyre'))
    def bogie():
        if not f: box((.02, 0, .62), (.30, .40, .46), p, .02); return
        # springs in an upright box, arms down to both axles, skid above, roller behind
        loft([[(x, y * k, h) for x, y in ((-.16, -.20), (.13, -.20), (.13, .20), (-.16, .20))] for h, k in ((.40, .78), (.48, 1), (.80, 1), (.84, 1.12), (.88, 1.12))], p, .014); [box((.135, y, .62), (.02, .035, .34), p, .006) for y in (-.13, -.045, .045, .13)]; [ball((.15, y, .855), .014, p, 8) for y in (-.18, -.06, .06, .18)]
        for e in (-1, 1): loft([[np.array([x, e * y, h + k]) for x, k in ((-.12, -.055), (.12, -.055), (.12, .055), (-.12, .055))] for y, h in ((.02, .46), (.16, .44), (.35, z))], p, .012); cyl((-.13, e * .35, z), (.155, e * .35, z), .055, p, n=16)
        box((0, .02, .955), (.20, .40, .035), p, .01); box((-.02, .02, .90), (.12, .12, .08), p, .01); [tube([(.05, -.12, .86), (.05, -.26, .90)], .035, p, 8)]
    bg = stamp(bogie)
    def g(s):
        F = rot(0, 0, 0 if s > 0 else 180); [put(wm, (s * hw, y, z), F) for y in wl]; put(sp, (s * hw, 2.10, .86), F); put(idl, (s * hw, -2.26, .73), F); [put(bg, (s * hw, y, 0), np.diag([s, 1, 1])) for y in by]; [put(rr, (s * hw, y - .30, .93), F) for y in by]
        P = [(2.36, 1.13), (2.52, 1.12), (2.66, 1.04), (2.74, .90)]; loft([[(s * .84, *a), (s * 1.31, *a), (s * 1.31, a[0] - .02, a[1] - .02), (s * .84, a[0] - .02, a[1] - .02)] for a in P], p, .003); loft([[(s * 1.31, *a) for a in P + [(2.36, .98)]], [(s * 1.30, *a) for a in P + [(2.36, .98)]]], p, .003); side([(-2.55, 1.10), (-2.72, 1.36), (-2.86, 1.10), (-2.86, 1.06), (-2.55, 1.06)], s * .84, s * 1.31, p, .006)
        shackle((s * .52, 2.50, .66)); shackle((s * .52, -2.36, .70)) if f else None
        lamp(G(s * 1.04, .28, .20), .085)
        if f: [tube([G(s * 1.12, .75, 0), G(s * 1.12, .75, .10), G(s * 1.12, .60, .10), G(s * 1.12, .60, 0)], .016, p, 8)]; [ball((s * x, 2.08 + .447 * math.cos(k), .86 + .447 * math.sin(k)), .016, p, 8) for x in (.30, .80) for k in np.linspace(-.5, 1.25, 8)]; turn((s * .285, 2.08, .86), (s * .315, 2.08, .86), [(0, .44), (0, .475), (1, .475), (1, .44)], p, 56); tube([(s * 1.315, 2.36, 1.13), (s * 1.315, 1.60, 1.875), (s * 1.315, -.95, 1.878), (s * 1.315, -2.42, 1.675)], .008, p, 6)
    dbl(g); track_pair([(wl[-1], z, R), (wl[0], z, R), (2.10, .86, .325), (by[0] - .30, .93, .095), (by[1] - .30, .93, .095), (by[2] - .30, .93, .095), (-2.26, .73, .28)], hw, .42, .150, t, 'pads', ([2.10, by[0] - .3, by[1] - .3, by[2] - .3, -2.26], .022))
    # hoods of the driver and his mate, bow gun
    for s in (-1, 1): moved(lambda: (body([(1.42, .04, .02, 1.88), (1.50, .22, .06, 1.875), (1.64, .235, .10, 1.86), (1.78, .23, .13, 1.77), (1.90, .21, .08, 1.63), (1.94, .04, .02, 1.58)], 'cast', 36, 5.0), box((0, 1.70, 1.965), (.17, .10, .05), p, .012), box((0, 1.753, 1.968), (.12, .006, .022), 'black', 0)), (s * .50, 0, 0))
    ball_mount(G(-.50, .34, .0), (0, .80, .30), .16)
    if f:
        hatch((.50, 1.36, 1.89), .22, p, True); hatch((-.50, 1.36, 1.89), .22, p, True); lk = stamp(lambda: link(.42, .150, t, 'pads')); [put(lk, G(.0 + i * .0, .16 + i * .152, .06), RG @ rot(180)) for i in range(5)]; [box(G(x, .52, .10), (.02, .74, .02), p, .004, RG) for x in (-.12, .12)]
        shovel(G(.42, .72, .05), G(.42, .06, .05), (0, .7, .7)); louvres((0, -1.35, 1.835), (1.1, .5), 9); [box((s * .40, -1.95, 1.755), (.72, .55, .02), p, .008, rot(7.7)) for s in (-1, 1)]; [tube([(s * .40 - .1, -1.95, 1.77), (s * .40 - .1, -1.95, 1.80), (s * .40 + .1, -1.95, 1.80), (s * .40 + .1, -1.95, 1.77)], .009, 'gun', 6) for s in (-1, 1)]; hatch((1.02, -1.15, 1.86), .09, p); hatch((-1.02, -1.15, 1.86), .09, p)
        roll((-1.0, -2.28, 1.86), (.55, -2.28, 1.86), .15); roll((-.8, -2.05, 1.86), (.35, -2.03, 1.88), .12); box((.92, -2.22, 1.80), (.50, .36, .26), 'wood', .008); [box((.92, -2.22 + k * .183, 1.80), (.52, .012, .03), 'gun', .002) for k in (-1, 1)]; can((1.10, -1.72, 1.77), 90); can((1.10, -1.50, 1.79), 90); cable([(1.33, 1.35, 1.52), (1.335, .6, 1.44), (1.335, -.3, 1.50), (1.335, -1.2, 1.42), (1.33, -1.95, 1.52)]); [box((1.325, y, 1.50), (.03, .05, .07), p, .006) for y in (1.1, .15, -.75, -1.7)]
        tube([(1.34, 1.05, 1.72), (1.34, .20, 1.72)], .016, 'wood', 8); box((1.34, 1.10, 1.70), (.03, .10, .17), 'gun', .01); text('T 14127', (1.314, -.45, 1.70), rot(90, 0, 90), .15); tube([(-1.05, -.85, 1.88), (-1.06, -.9, 3.3)], .007, 'dark', 6); text('T 14127', (0, 2.525, .93), rot(90 - 10, 0, 180), .12)
    return dict(z=1.88, y=.18, s=1.0, w=1.28, front=(1.60, 1.88))
def heavy_hull():
    p = 'paint'; hw = 1.40; tw = .70; t = .05; f = fine()
    side([(-2.95, .75), (-2.75, .50), (2.45, .50), (2.98, .86), (2.98, 1.02), (2.72, 1.24), (-2.95, 1.24)], -.98, .98, p, .016); side([(2.02, 1.22), (1.93, 1.82), (-3.02, 1.82), (-3.10, 1.22)], -1.56, 1.56, p, .014); side([(2.02, 1.22), (2.02, 1.33), (2.66, 1.27), (2.72, 1.22)], -.98, .98, p, .01)
    R = .40; z = R + t; wl = np.linspace(2.02, -2.0, 8); wo = stamp(lambda: road_wheel(R, .20, 'tyre')); sp = stamp(lambda: sprocket(.37, .52, 20, 8)); idl = stamp(lambda: road_wheel(.31, .40, 'dish'))
    def g(s):
        F = rot(0, 0, 0 if s > 0 else 180); [put(wo, (s * (hw + (.21 if i % 2 == 0 else -.03)), y, z), F) for i, y in enumerate(wl)]; [put(wo, (s * (hw - .25), y, z), F) for i, y in enumerate(wl) if i % 2 == 0]; put(sp, (s * hw, 2.60, .86), F); put(idl, (s * hw, -2.68, .66), F)
        # sheet over the track in front on hinges, skirts in four lengths along the side
        loft([[(s * x, *a) for x, a in ((.98, (y, h)), (1.79, (y, h - .02)), (1.79, (y, h - .04)), (.98, (y, h - .02)))] for y, h in ((2.0, 1.385), (2.50, 1.435), (2.85, 1.40), (3.10, 1.24))], p, .003); [box((s * x, 2.52, 1.445), (.10, .07, .02), p, .004) for x in (1.2, 1.6)] if f else None
        for i in range(4): y1 = 1.98 - i * 1.25; y0 = y1 - 1.225; w0 = .012 * ((i * 7) % 3 - 1); loft([[(s * 1.555, y, 1.38), (s * (1.70 + w0), y, 1.31), (s * (1.80 + w0), y, 1.16), (s * (1.795 + w0), y, 1.155), (s * 1.695, y, 1.295), (s * 1.555, y, 1.365)] for y in (y0, y1)], p, .003); [ball((s * 1.565, y, 1.40), .015, p, 8) for y in np.linspace(y0 + .12, y1 - .12, 4)] if f else None
        shackle((s * .84, 2.98, .92), .085)
        if f: side([(2.05, .62), (2.98, .80), (3.12, .92), (3.04, 1.08), (2.05, 1.2)], s * .96, s * 1.02, p, .01); [tube([(s * .5, -3.12, 1.0), (s * .5, -3.12, 1.0 + .01)], .02, p)]; exhaust((s * .42, -3.20, 1.05), (s * .42, -3.20, 1.86), .13); box((s * .42, -3.14, 1.3), (.42, .05, .75), p, .01)
    dbl(g); track_pair([(wl[-1], z, R), (wl[0], z, R), (2.60, .86, .37), (wl[1], z + .01, R), (wl[-2], z, R), (-2.68, .66, .31)], hw, tw, .130, t, 'wide', ([2.62, wl[1]], .02))
    if f:
        box((.50, 2.035, 1.60), (.62, .10, .27), p, .02, rot(8)); box((.50, 2.10, 1.60), (.40, .03, .13), p, .012, rot(8)); box((.50, 2.118, 1.60), (.30, .008, .035), 'black', 0, rot(8)); ball_mount((-.52, 1.99, 1.56), (0, 1, .12), .20)
        lk = stamp(lambda: link(.24, .130, t, 'open')); [put(lk, (x, 2.885, 1.12), rot(-50 + 180) @ rot(0, 0, 90)) for x in np.arange(-.70, .72, .132)]; [put(lk, (x, 2.86, .72), rot(180 - 124) @ rot(0, 0, 90)) for x in np.arange(-.70, .72, .132)]; shovel((-.75, 2.35, 1.32), (.55, 2.42, 1.32)); lamp((1.22, 2.10, 1.62), .085)
        cable([(1.20, 1.75, 1.85), (1.38, .9, 1.85), (1.36, -.4, 1.85), (1.30, -1.6, 1.85), (.9, -2.0, 1.86)], .022); cable([(-1.20, 1.75, 1.85), (-1.38, .9, 1.85), (-1.36, -.4, 1.85), (-1.30, -1.6, 1.85)], .022); hatch((.68, 1.50, 1.83), .24); hatch((-.68, 1.50, 1.83), .24); [louvres((s * 1.05, y, 1.835), (.72, .55), 8) for s in (-1, 1) for y in (-1.75, -2.55)]; box((0, -2.15, 1.835), (1.1, 1.25, .035), p, .012); [turn((s * .28, -2.1, 1.85), (s * .28, -2.1, 1.92), [(0, .13), (.7, .12), (1, .05), (1, 0)], p, 20) for s in (-1, 1)]; roll((.55, -2.92, 1.95), (1.45, -2.92, 1.95), .13); can((-1.2, -2.85, 1.83), 90); can((-.95, -2.85, 1.83), 90); tube([(-1.45, -1.3, 1.82), (-1.46, -1.36, 3.5)], .007, 'dark', 6); tube([(1.575, 1.0, 1.62), (1.575, -.2, 1.62)], .018, 'wood', 8); box((1.58, 1.05, 1.61), (.03, .11, .18), 'gun', .01); tube([(1.575, -.6, 1.58), (1.575, -1.7, 1.58)], .016, 'gun', 8); [box((1.57, y, 1.60), (.03, .05, .06), p, .006) for y in (.7, .1, -.8, -1.5)]
    return dict(z=1.82, y=.12, s=1.16, w=1.54, front=(1.95, 1.82))

# ------------------------------------------------------------------ turrets, standing on the origin; each returns where the gun leaves it
def walls(outline, prof, m, bevel=0.0, smooth=35):
    """Rings of one outline (x, y): prof lists (height, scale, shift back, lift of the front)."""
    o = np.array(outline, float); loft([[(x * k, y * k - b, h + c * y) for x, y in o] for h, k, b, c in prof], m, bevel, smooth=smooth)
def ring(r): turn((0, 0, -.03), (0, 0, .07), [(0, r * 1.05), (.5, r * 1.05), (.55, r), (1, r), (1, 0)], 'paint2', 56)
def turret_1():
    p = 'paint'; h = .56; ring(.80); a = np.linspace(.92, 2 * np.pi - .92, 26 if fine() else 9); o = [(math.sin(k) * .86, math.cos(k) * .86 - .10) for k in a]; o = [(.60, .80)] + o + [(-.60, .80)]; o = o[::-1]
    walls(o, [(.04, 1.0, 0, 0), (h, .90, .01, 0)], p, .010, 30); plan([(x * .905, y * .905 - .01) for x, y in o], h, h + .022, p, .006)
    if fine():
        P = np.array(o); [rivet_line([(x * k * 1.012, y * k * 1.012, zz) for x, y in np.r_[P, P[:1]]], .08) for zz, k in ((.075, .994), (h - .04, .907))]; [rivet_line([(x, y + .006, .08), (x * .91, y * .91 + .006, h - .05)], .07) for x, y in ((.56, .80), (-.56, .80), (.08, .80))]; [rivet_line([(P[i][0] * 1.01, P[i][1] * 1.01, .08), (P[i][0] * .92, P[i][1] * .92, h - .05)], .07) for i in (4, 9, 18, 23)]
        box((.80, .25, .32), (.10, .26, .12), p, .012, rot(0, 0, -16)); box((.853, .235, .33), (.012, .17, .025), 'black', 0, rot(0, 0, -16)); [box((s * .30, .795, .40), (.20, .04, .09), p, .01, rot(6)) for s in (1,)]; box((.30, .819, .405), (.13, .008, .02), 'black', 0, rot(6))
    ball_mount((-.36, .775, .27), (0, 1, .02), .14); cupola((-.28, -.30, h + .02), .27, .24, 6); cyl((.18, -.1, h), (.18, -.1, h + .20), .035, p, n=14) if fine() else None; hatch((.36, -.38, h + .02), .19) if fine() else None; text('4', (.795, -.36, .30), rot(81, 0, 72), .30)
    return np.array([.12, .78, .28]), .30, .22
def turret_2():
    """Cast in one piece: no edge, a bulge behind for the radio."""
    p = 'cast'; ring(.92); n = 72 if fine() else 16; t = np.linspace(0, 2 * np.pi, n, endpoint=False); sg = lambda v, e: np.sign(v) * np.abs(v) ** e; X = sg(np.sin(t), .82) * .98; Y = sg(np.cos(t), .86); Y = np.where(Y > 0, Y * .98, Y * 1.26); X = X * np.where(Y < 0, 1 - .16 * (Y / 1.26) ** 2, 1 - .10 * np.clip(Y / .98, 0, 1) ** 2); prof = [(.03, .86, .0), (.06, .92, .0), (.12, .975, .0), (.24, 1.0, .0), (.40, .975, .005), (.54, .93, .01), (.63, .87, .015), (.69, .78, .02), (.725, .64, .03), (.745, .42, .04), (.75, .15, .05)]
    loft([[(x * k, y * k - b, h + (.10 * max(0, -y - .75) if h < .2 else 0) + (.02 if h > .6 else 0) * -y) for x, y in zip(X, Y)] for h, k, b in prof], p, smooth=70)
    # wide shield in front of the trunnions
    body([(.66, .66, .30, .36), (.90, .66, .30, .36), (1.02, .63, .275, .36), (1.08, .54, .215, .36), (1.10, .40, .15, .36)], p, 48, 5.0); [ball((s * .78, .72, .36), .15, p, 20, (.6, 1.1, 1.5)) for s in (-1, 1)]
    if fine():
        [tube([(x + .055 * math.cos(k), y, h + .07 * math.sin(k)) for k in np.linspace(0, np.pi, 9)], .017, p, 8) for x, y, h in ((.50, .88, .66), (-.50, .88, .66), (.62, -.92, .66), (-.62, -.92, .66))]; [ball((s * .60, 1.07, .36 + e * .20), .018, p, 8) for s in (-1, 1) for e in (-1, 1)]; turn((-.42, 1.04, .38), (-.42, 1.13, .38), [(0, .07), (1, .055), (1, .03), (.6, .03), (.6, 0)], p, 20); machine_gun((-.42, 1.09, .38), (0, 1, 0), .8); turn((.40, 1.04, .42), (.40, 1.115, .42), [(0, .05), (1, .04), (1, .022), (.5, .022), (.5, 0)], p, 20)
        box((0, -1.24, .40), (1.30, .30, .34), p, .02); box((0, -1.24, .585), (1.34, .33, .02), p, .006); roll((-.62, -1.24, .72), (.62, -1.24, .72), .12); turn((.0, .42, .73), (.0, .42, .79), [(0, .12), (.6, .11), (1, .05), (1, 0)], p, 24); text('27', (.985, -.12, .33), rot(84, 0, 90), .36)
    cupola((.36, -.26, .72), .29, .17, 6, p); hatch((-.38, -.14, .73), .23, p); machine_gun((-.10, .02, 1.14), (.12, 1, .10), 1.0, True) if fine() else None
    return np.array([0, 1.08, .36]), .36, .30
def turret_3():
    """Thick plate bent into a horseshoe, upright walls, bin for the crew's belongings behind."""
    p = 'paint'; h = .72; ring(.88); a = np.linspace(np.pi * .5, np.pi * 1.5, 30 if fine() else 7); o = [(.76, .86), (.90, .30)] + [(math.sin(k) * .92, math.cos(k) * .92 - .10) for k in a] + [(-.90, .30), (-.76, .86)]; o = o[::-1]; walls(o, [(.03, 1, 0, 0), (h, 1, 0, -.05)], p, .014, 30)
    if fine(): walls([(x * 1.0, y) for x, y in o], [(h + .0, .985, 0, -.05), (h + .006, .985, 0, -.05)], p, 0)
    body([(.72, .80, .34, .37), (.92, .80, .34, .37), (1.02, .78, .325, .37), (1.06, .74, .30, .37)], 'cast', 48, 7.0); turn((0, 1.02, .37), (0, 1.16, .37), [(0, .30), (.3, .295), (.8, .26), (1, .22)], 'cast', 40)
    if fine():
        [ball((math.cos(k) * .255, 1.125, .37 + math.sin(k) * .255), .017, 'paint', 8) for k in np.arange(8) * np.pi / 4 + .3]; [turn((x, 1.05, .43), (x, 1.075, .43), [(0, .045), (1, .04), (1, .02), (.2, .02), (.2, 0)], 'cast', 18) for x in (.50,)]; machine_gun((-.50, 1.04, .40), (0, 1, 0), .7)
        plan([(-.62, -.92), (.62, -.92), (.70, -1.10), (.55, -1.40), (-.55, -1.40), (-.70, -1.10)], .16, .62, p, .02); plan([(-.64, -.94), (.64, -.94), (.72, -1.10), (.57, -1.42), (-.57, -1.42), (-.72, -1.10)], .62, .645, p, .006)
        lk = stamp(lambda: link(.30, .130, .05, 'open')); [put(lk, (-.955, y, .40), rot(0, -90, 0)) for y in (-.32, -.18, -.04)]
        for i, q in enumerate((-32, 0, 32)): v = np.array([.55, .80 * math.cos(math.radians(q)), .35 + .3 * math.sin(math.radians(q))]); v /= np.linalg.norm(v); b0 = np.array([.95, .52, .36 + i * .10]); turn(b0, b0 + v * .20, [(0, .045), (1, .045), (1, .037), (.3, .037), (.3, 0)], p, 16)
        box((.93, .52, .46), (.05, .10, .34), p, .008); cyl((.86, .32, .40), (1.00, .32, .40), .055, p, n=20); text('112', (.926, -.12, .37), rot(90, 0, 90), .32, 'white'); turn((0, .30, h), (0, .30, h + .06), [(0, .13), (.6, .12), (1, .05), (1, 0)], p, 24)
    cupola((.36, -.30, h + .02), .33, .24, 7, p); hatch((-.40, .10, h + .0), .24, p, True)
    return np.array([0, 1.14, .37]), .37, .28
def casemate(F):
    """Fixed fighting room: sloping plates, the gun in a cast ball in the front one."""
    p = 'paint'; z, w = F['z'], F['w']; y1, _ = F['front']; h = .62 * (F['s'] * .5 + .5); y0 = y1 - 2.1 * F['s']; lo = [(-w * .97, y0), (w * .97, y0), (w * .97, y1 - .08), (w * .80, y1 + .02), (-w * .80, y1 + .02), (-w * .97, y1 - .08)]; up = [(-w * .80, y0 + .18), (w * .80, y0 + .18), (w * .80, y1 - .46), (w * .70, y1 - .40), (-w * .70, y1 - .40), (-w * .80, y1 - .46)]; loft([[(x, y, z - .02) for x, y in lo], [(x, y, z + h) for x, y in up]], p, .014, smooth=20)
    g = np.array([0, y1 - .16, z + h * .52])
    if fine():
        cupola((-w * .42, y0 + .62, z + h), .29, .20, 7, p); hatch((w * .40, y0 + .60, z + h), .24, p, True); loft([[(x, y1 - .62 + e, z + h + q) for x, q in ((w * .15, 0), (w * .15, .36), (w * .62, .36), (w * .62, 0))] for e in (0, .012)], p, .004); machine_gun((w * .38, y1 - .55, z + h + .20), (0, 1, 0), 1.3); box((-w * .55, y1 - .28, z + h * .55), (.30, .10, .13), p, .012, rot(33)); box((-w * .55, y1 - .23, z + h * .575), (.2, .02, .025), 'black', 0, rot(33)); [box((w * .885 + .012, y, z + h * .5), (.012, .05, .05), p, .004) for y in (y0 + .4, y0 + .9)]; roll((w * .5, y0 + .12, z + .14), (-w * .5, y0 + .12, z + .14), .13); text('231', (w * .89 + .004, y0 + 1.0 * F['s'], z + h * .50), rot(90 - math.degrees(math.atan2(w * .17, h)), 0, 90), .26 * F['s'] + .06)
    s = F['s']; body([(g[1] - .25, .42 * s, .30 * s, g[2]), (g[1] + .02, .42 * s, .30 * s, g[2]), (g[1] + .20, .36 * s, .26 * s, g[2]), (g[1] + .36, .24 * s, .19 * s, g[2]), (g[1] + .42, .16 * s, .13 * s, g[2])], 'cast', 44, 2.8); return g + [0, .38, 0]
HULLS = dict(light_tank=light_hull, medium_tank=medium_hull, heavy_tank=heavy_hull); SIZE = dict(light_tank=4.5, medium_tank=5.6, heavy_tank=6.3); TURRETS = dict(turret_1=turret_1, turret_2=turret_2, turret_3=turret_3)
def tank(frame='medium_tank', gun='cannon_m1', turret='turret_2', paint='paint'):
    F = HULLS[frame](); L, r, brake, sl = GUNS[gun]
    if turret == 'casemate': g = casemate(F); s = F['s']
    else:
        # a small turret on a large hull stays small, a large one on a small hull shrinks to its ring
        s = F['s'] * {('light_tank', 'turret_1'): 1.0, ('light_tank', 'turret_2'): .92, ('light_tank', 'turret_3'): .90, ('medium_tank', 'turret_1'): .92, ('heavy_tank', 'turret_1'): .90, ('heavy_tank', 'turret_2'): .98}.get((frame, turret), 1.0); out = []; moved(lambda: out.append(TURRETS[turret]()), (0, F['y'], F['z']), None, s); q, mid, _ = out[0]; g = q * s + [0, F['y'], F['z']]
    if gun == 'rocket_m':
        top = F['z'] + .78 * s; c = np.array([0, g[1] - .75, top + .32]); R = rot(12); [turn(c + R @ np.array([x, -.75, h]), c + R @ np.array([x, .75, h]), [(0, .060), (1, .060), (1, .050), (.6, .050), (.6, 0)], 'paint2', 16) for x in np.linspace(-.63, .63, 10) for h in (-.14, 0, .14)]; [box(c + R @ np.array([0, y, 0]), (1.42, .05, .46), 'paint', .01, R) for y in (-.5, .35)]; [box(c + [k * .5, -.1, -.28], (.05, .30, .40), 'paint', .01) for k in (-1, 1)]; barrel(g, 'mg_t', 0, 'gun')
    elif gun.startswith('flak'):
        base = np.array([0, g[1] - .55 * s, F['z'] + (.70 * s if turret != 'casemate' else .66)]); e = 30; R = rot(e); loft([[(x, base[1] + .32 - abs(x) * .28 + (0 if k == 0 else -.10), base[2] + z_) for x in (-.72, -.30, .30, .72)] for k, z_ in ((0, -.05), (1, .55))], 'paint', 0, False, False); box(base + [0, -.12, .24], (.40, .62, .26), 'paint', .02, R); tw = {'flak_s': 4, 'flak_m': 2, 'flak_l': 1}[gun]
        [barrel(base + R @ np.array([x, .1, z_]) + [0, 0, .24], gun, e, 'gun') for x in ((-.17, .17) if tw > 1 else (0,)) for z_ in ((-.07, .09) if tw == 4 else (0,))]; [box(base + R @ np.array([k * .30, -.1, .08]) + [0, 0, .24], (.12, .24, .22), 'paint2', .012, R) for k in (-1, 1)] if fine() else None; barrel(g, 'mg_t', 0, 'gun') if turret != 'casemate' else None
    else:
        c = min(max(sl * 1.55, .10), .27 * s); turn(g - [0, .12, 0], g + [0, .10 + sl * 1.6, 0], [(0, c * 1.35), (.35, c * 1.28), (.6, c * 1.12), (1, sl * 1.12), (1, 0)], 'cast', 36, smooth=50); barrel(g + [0, .06, 0], gun, 1.0, 'paint')
