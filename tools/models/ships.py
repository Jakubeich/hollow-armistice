"""Warships and a freighter of the forties (docs/REFERENCES.md). The water line is z = 0, metres, +Y forward. A hull is a table of
half-breadths with flare and rake; what makes a ship believable is the crowd of small things on it, so rails, windows, floats, lockers,
guns and rigging are stamped in their hundreds. sea() lays water with a bow wave round the hull."""
import math, numpy as np, bpy, solid, kit
from solid import *
from field import noise, curve
def dbl(f): f(1); f(-1)
def fine(): return solid.FINE
solid.PAL.update(hull='#6c777c', dazzle='#3b474f', boot='#17181a', float_='#77725c', planks='#6d624f', shipdeck='#4a5358'); solid.WORN |= {'hull', 'shipdeck'}; solid.ROUGH.update(hull=.55, shipdeck=.8, planks=.85, boot=.6)
SH = {'Battleship': dict(L=227, B=31.4, D=8.6), 'Carrier': dict(L=250, B=28.4, D=10), 'HeavyCruiser': dict(L=192, B=21, D=8.6), 'LightCruiser': dict(L=169, B=18.8, D=7.8), 'Destroyer': dict(L=114.8, B=12, D=6.4), 'Submarine': dict(L=67, B=6.2, D=2.0), 'Escort': dict(L=62.5, B=10.1, D=5.6), 'Transport': dict(L=134.6, B=17.3, D=7.6)}

# ------------------------------------------------------------------ paint
def hullpaint(scheme=0):
    """Two greys in large sloping fields, as the admiralties prescribed, with rust under the anchors and along the scuppers."""
    if not fine(): return 'navy'
    n = 'hull'
    if n in bpy.data.materials: return bpy.data.materials[n]
    keep = solid.SOIL.copy(); solid.SOIL.update(top=.01, much=0); m = solid.surface(n, solid.PAL[n]); solid.SOIL.update(keep); nt = m.node_tree; N, K = nt.nodes, nt.links; b = N['Principled BSDF']; old = b.inputs['Base Color'].links[0].from_socket; co = N.new('ShaderNodeTexCoord').outputs['Object']; mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.004, .021, .020); mp.inputs['Rotation'].default_value = (.62, 0, 0); mp.inputs['Location'].default_value = (scheme * 3.7, scheme * 1.3, 0); K.new(co, mp.inputs[0]); t = N.new('ShaderNodeTexVoronoi'); t.feature = 'F1'; t.distance = 'CHEBYCHEV'; t.inputs['Scale'].default_value = 1.35; K.new(mp.outputs[0], t.inputs['Vector']); sp = N.new('ShaderNodeSeparateColor'); K.new(t.outputs['Color'], sp.inputs[0]); r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value = .56; r.inputs[2].default_value = .57; K.new(sp.outputs[0], r.inputs[0])
    ratio = tuple(float(a / c) for a, c in zip(kit.lin(solid.PAL['dazzle']), kit.lin(solid.PAL['hull']))); mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; K.new(r.outputs[0], mx.inputs[0]); mx.inputs[6].default_value = (1, 1, 1, 1); mx.inputs[7].default_value = (*ratio, 1); q = N.new('ShaderNodeVectorMath'); q.operation = 'MULTIPLY'; K.new(old, q.inputs[0]); K.new(mx.outputs[2], q.inputs[1])
    s = N.new('ShaderNodeTexNoise'); s.inputs['Scale'].default_value = 1.0; s.inputs['Detail'].default_value = 6; m2 = N.new('ShaderNodeMapping'); m2.inputs['Scale'].default_value = (.9, .9, .07); K.new(co, m2.inputs[0]); K.new(m2.outputs[0], s.inputs['Vector']); r2 = N.new('ShaderNodeMapRange'); r2.inputs[1].default_value = .62; r2.inputs[2].default_value = .80; r2.inputs[4].default_value = .55; K.new(s.outputs[0], r2.inputs[0]); m3 = N.new('ShaderNodeMix'); m3.data_type = 'RGBA'; K.new(r2.outputs[0], m3.inputs[0]); K.new(q.outputs[0], m3.inputs[6]); m3.inputs[7].default_value = (*kit.lin('#5a4030'), 1); K.new(m3.outputs[2], b.inputs['Base Color']); return m
def P(): return hullpaint()

# ------------------------------------------------------------------ hull
class Hull:
    """t runs from -1 at the stern to 1 at the stem; the raised forecastle, if there is one, begins at brk and is up metres higher."""
    def __init__(h, L, B, D, flare=.35, rake=.75, sheer=.38, entry=.10, stern=.62, brk=None, up=2.4, draft=3.0, full=.35, counter=.5):
        h.L, h.B, h.D, h.flare, h.rake, h.sheer, h.entry, h.stern, h.brk, h.up, h.draft, h.full, h.counter = L, B, D, flare, rake, sheer, entry, stern, brk, up, draft, full, counter
    def low(h, t): return h.D * (1 + h.sheer * max(0, t - .1) ** 2.2 + .05 * max(0, -t - .4))
    def top(h, y): t = y / (h.L / 2); return h.low(t) + (h.up if h.brk is not None and t > h.brk else 0)
    def half(h, t, z):
        q = float(np.clip(z / h.D, -1, 1.7)); a = h.full; e = lambda p, s: max(0, 1 - max(0, (t - s) / (1 - s)) ** p); dk = e(2.5, a); wl = e(1.55, a - .25); st = 1 - (1 - h.stern) * max(0, (-t - .35) / .65) ** 2; r = (-t - .93) / .07; st *= math.sqrt(max(1 - r * r, .0)) if r > 0 else 1; k = wl + (dk - wl) * max(0, q) ** (1.3 + h.flare) if t > a - .25 else dk; k *= 1 - .06 * max(0, 1 - q) ; under = (1 - (max(0, -z) / h.draft) ** 3 * .55) if z < 0 else 1; return h.B / 2 * k * st * under
    def y(h, t, z): q = np.clip(1 - z / h.D, -.6, 1.5); return t * (h.L / 2 - (h.rake * h.D * q if t > 0 else -h.counter * h.D * -q * .5))
    def edge(h, y, z=None): return h.half(min(max(y / (h.L / 2), -.999), .999), h.top(y) if z is None else z)
    def build(h, m, deck='planks', boot=1.1, bulwark=0.0):
        n = 76 if fine() else 15; T = np.sin(np.linspace(-1, 1, n) * np.pi / 2) * .4 + np.linspace(-1, 1, n) * .6; T = np.clip(T, -.9995, .9995)
        def band(t0, t1, za, zb, mt, k):
            ts = [t0] + [t for t in T if t0 < t < t1] + [t1]
            for s in (-1, 1): loft([[(s * h.half(t, z), h.y(t, z), z) for z in (za(t) + (zb(t) - za(t)) * q for q in np.linspace(0, 1, k))] for t in ts], mt, 0, False, False, 50)
        c = lambda v: (lambda t: v); e = .9995; band(-e, e, c(-1.2 if fine() else -h.draft), c(-.1), 'boot' if fine() else 'red', 2); band(-e, e, c(-.1), c(boot), 'boot' if fine() else 'black', 2); band(-e, e, c(boot), h.low, m, 9 if fine() else 3)
        if h.brk is not None: band(h.brk, e, h.low, lambda t: h.low(t) + h.up, m, 5 if fine() else 2); b0 = h.brk; loft([[(x, h.y(b0, z), z) for x in np.linspace(-1, 1, 3) * h.half(b0, z)] for z in (h.low(b0) - .3, h.low(b0) + h.up)], m, 0, False, False)
        def floor(t0, t1, lift):
            ts = [t0] + [t for t in T if t0 < t < t1] + [t1]; loft([[(q * h.half(t, h.low(t) + lift) * .998, h.y(t, h.low(t) + lift), h.low(t) + lift + .10 * (1 - q * q)) for q in (-1, -.5, 0, .5, 1)] for t in ts], deck, 0, False, False)
        floor(-e, h.brk if h.brk is not None else e, 0); floor(h.brk, e, h.up) if h.brk is not None else None
        if not fine(): return
        # portholes in two rows, plating strakes, hawse and anchor, rails
        ph = stamp(lambda: turn((0, 0, 0), (.10, 0, 0), [(0, .19), (1, .19), (1, .13), (.3, .13), (.3, 0)], 'black', 10))
        for frac, step in ((.80, 3.7), (.56, 4.3)):
            for y in np.arange(-h.L * .44, h.L * .45, step):
                if (int(y * 7) % 5) < 2 or (frac < .7 and abs(y) < h.L * .16): continue
                z = h.top(y) - (1 - frac) * h.D; t = y / (h.L / 2); [put(ph, (s * (h.half(t, z) + .0), h.y(t, z), z), rot(0, 0, 0 if s > 0 else 180)) for s in (-1, 1)]
        for z in np.linspace(boot + .8, h.D * .9, 4): [tube([(s * (h.half(t, z) + .01), h.y(t, z), z) for t in np.linspace(-.985, .97, 60)], .014, m, 4) for s in (-1, 1)]
        ta = .925; za = h.low(ta) + (h.up if h.brk is not None else 0) - h.D * .30; k = h.L / 200 + .35
        for s in (-1, 1): x, y = s * h.half(ta, za), h.y(ta, za); turn((x - s * .4, y, za + .7 * k), (x + s * .35, y, za + .5 * k), [(0, .7 * k), (1, .75 * k), (1, .45 * k), (0, .45 * k)], 'dark', 18); tube([(x + s * .25, y, za + .6 * k), (x + s * .32, y - .05, za - 1.1 * k)], .16 * k, 'gun', 8); [tube([(x + s * .32, y, za - 1.1 * k), (x + s * .38, y + e_ * .9 * k, za - .75 * k), (x + s * .36, y + e_ * 1.1 * k, za - .25 * k)], [.20 * k, .17 * k, .05 * k], 'gun', 8) for e_ in (-1, 1)]
        self_ = h; [h.rail([(s * h.edge(y) * .985, y, h.top(y)) for y in np.linspace(a, b, max(4, int((b - a) / 2.4)))]) for s in (-1, 1) for a, b in (((-h.L * .485, h.L * .485),) if h.brk is None else ((-h.L * .485, h.brk * h.L / 2 - .5), (h.brk * h.L / 2 + .5, h.L * .485)))]; [box((x, h.L * .40 + i * h.L * .018, h.top(h.L * .41) + .35), (.5, .8, .6), 'gun', .1) for x in (-h.B * .10, h.B * .10) for i in (0, 2)]; [tube([(s * h.B * .05, h.L * .40, h.top(h.L * .4) + .3), (s * h.B * .055, h.L * .455, h.top(h.L * .455) + .25)], .13, 'gun', 6) for s in (-1, 1)]; cyl((0, h.L * .492, h.top(h.L * .49)), (0, h.L * .497, h.top(h.L * .49) + 4.2), .07, m, n=6); cyl((0, -h.L * .49, h.top(-h.L * .49)), (0, -h.L * .497, h.top(-h.L * .49) + 4.6), .07, m, n=6)
    def rail(h, pts, H=1.05): rail(pts, H)
def rail(pts, H=1.05):
    """Posts and wires."""
    if not fine(): return
    post = stamp(lambda: cyl((0, 0, 0), (0, 0, H), .045, 'hull', n=5)); [put(post, p) for p in pts]; [tube([np.array(p) + [0, 0, H * k] for p in pts], .028, 'hull', 4) for k in (.5, 1.0)]

# ------------------------------------------------------------------ parts
def block(o, z, h, m=None, win=0.0, over=.0, rails=True, slope=1.0, doors=True):
    """Deckhouse on an outline of (x, y); win is the height of a row of windows, over the width of the platform above."""
    m = m or P(); O = np.array(o, float); c = O.mean(0); plan(o, z, z + h, m, .05 if fine() else 0, slope); N_ = len(O); per = np.r_[O, O[:1]]
    if fine():
        w = stamp(lambda: box((0, 0, 0), (.62, .10, .62), 'glass', .0)); d = stamp(lambda: box((0, 0, 0), (.8, .10, 1.8), 'hull', .03)); vent = stamp(lambda: box((0, 0, 0), (1.1, .25, .7), 'hull', .03)); g = np.random.default_rng(int(abs(c[1] * 13 + z * 7 + h)) % 9999)
        for a, b in zip(per, per[1:]):
            l = np.linalg.norm(b - a); u = (b - a) / max(l, 1e-6); n = np.array([u[1], -u[0]]); n = n if n @ ((a + b) / 2 - c) > 0 else -n; R = rot(0, 0, math.degrees(math.atan2(u[1], u[0]))); k = int(l / 1.25)
            if win and l > 1.5: [put(w, (*(a + u * (i + .5) * l / k + n * .02), z + win), R) for i in range(k)]
            elif l > 4:
                for i in range(int(l / 2.6)):
                    q = a + u * (i + .5) * l / int(l / 2.6); r = g.random()
                    if r < .28 and h > 2: put(d, (*(q + n * .03), z + 1.1), R)
                    elif r < .55: put(vent, (*(q + n * .1), z + h * .72), R)
                    elif r < .85: put(w, (*(q + n * .0), z + h * .62), R, .7)
    if over: Q = c + (O - c) * (1 + 2 * over / np.ptp(O, 0).min()); plan([tuple(p) for p in Q], z + h, z + h + .16, 'shipdeck' if fine() else 'steeldeck', .02)
    else: Q = O * 1.0; plan([tuple(p) for p in c + (O - c) * slope * .995], z + h, z + h + .05, 'shipdeck' if fine() else 'steeldeck', 0)
    if rails and fine():
        E = np.r_[Q, Q[:1]]; pts = [np.array([*(a + (b - a) * i / max(1, int(np.linalg.norm(b - a) / 1.6))), z + h + .1]) for a, b in zip(E, E[1:]) for i in range(max(1, int(np.linalg.norm(b - a) / 1.6)))]; rail(pts + pts[:1])
    return z + h + (.16 if over else .05)
def rect(x, y, w, l, cut=0.0):
    """Outline with the forward corners cut."""
    return [(x - w / 2, y - l / 2), (x + w / 2, y - l / 2), (x + w / 2, y + l / 2 - cut), (x + w / 2 - cut, y + l / 2), (x - w / 2 + cut, y + l / 2), (x - w / 2, y + l / 2 - cut)] if cut else [(x - w / 2, y - l / 2), (x + w / 2, y - l / 2), (x + w / 2, y + l / 2), (x - w / 2, y + l / 2)]
def rounded(x, y, w, l, k=9):
    """Outline with a round front, as bridges have."""
    r = w / 2; a = np.linspace(0, np.pi, k if fine() else 4); return [(x - w / 2, y - l / 2), (x + w / 2, y - l / 2)] + [(x + r * math.cos(q), y + l / 2 - r * .8 + r * .8 * math.sin(q)) for q in a]
def clutter(x, y, z, w, l, n, seed=0):
    """Lockers, ventilators, reels and rafts standing about on a deck."""
    if not fine(): return
    g = np.random.default_rng(seed + int(abs(y) * 10)); m = P(); a = stamp(lambda: box((0, 0, .45), (1.3, .8, .9), 'hull', .05)); b = stamp(lambda: (cyl((0, 0, 0), (0, 0, 1.3), .22, 'hull', n=12), turn((0, 0, 1.3), (0, 0, 1.75), [(0, .24), (.2, .5), (.7, .5), (1, .15), (1, 0)], 'hull', 16))); c = stamp(lambda: (turn((-.6, 0, .6), (.6, 0, .6), [(0, .55), (.08, .55), (.09, .32), (.91, .32), (.92, .55), (1, .55), (1, 0)], 'float_', 16), box((0, 0, .15), (1.4, .4, .3), 'hull', .03))); d = stamp(lambda: box((0, 0, .7), (.7, 2.2, 1.4), 'hull', .06))
    for i in range(n): q = (x + g.uniform(-.5, .5) * w, y + g.uniform(-.5, .5) * l, z); put([a, b, c, d][g.integers(4)], q, rot(0, 0, float(g.choice([0, 90, 0, 45]))), g.uniform(.7, 1.15))
def turret_big(y, z, size, n, r, L, back=False, up=3, bar=0.0):
    """Main turret on its armoured drum: slab face, sloping roof, sighting hoods, rangefinder arms, canvas round the barrels."""
    m = P(); k = size; d = -1 if back else 1; e = math.radians(up); turn((0, y, z - bar - .4), (0, y, z), [(0, k * .56), (1, k * .56), (1, 0)], m, 48)
    o = [(-.50, .74), (.50, .74), (.66, .18), (.62, -.70), (.40, -.98), (-.40, -.98), (-.62, -.70), (-.66, .18)]; loft([[(x * k * a, y + d * (q * k * b + s), z + h * k) for x, q in o] for h, a, b, s in ((.02, 1, 1, 0), (.30, 1.0, 1.0, 0), (.38, .95, .93, -.02 * k))], m, .06 if fine() else 0, smooth=20)
    xs = np.linspace(-1, 1, n) * k * (.36 if n > 2 else .22) if n > 1 else [0]
    for x in xs:
        a = np.array([x, y + d * k * .70, z + .20 * k]); v = np.array([0, d * math.cos(e), math.sin(e)]); turn(a, a + v * L, [(0, r * 1.75), (.30, r * 1.55), (.31, r * 1.35), (.72, r * 1.08), (.97, r), (.975, r * 1.15), (1, r * 1.12), (1, r * .62), (.96, r * .6), (.96, 0)] if fine() else [(0, r * 1.7), (1, r), (1, 0)], m, 18)
        if fine(): turn(a - v * .2, a + v * r * 4.0, [(0, r * 3.0), (.35, r * 2.9), (.7, r * 2.2), (1, r * 1.65)], 'float_', 18, smooth=60)
    if fine(): turn((-k * .74, y - d * k * .62, z + .26 * k), (k * .74, y - d * k * .62, z + .26 * k), [(0, k * .06), (1, k * .06), (1, 0)], m, 14); [box((x * k, y + d * k * .40, z + .40 * k), (.10 * k, .16 * k, .07 * k), m, .03) for x in (-.34, 0, .34)]; [box((s * k * .30, y - d * k * .45, z + .385 * k + .3), (1.6, 2.4, .35), 'float_', .15) for s in (-1, 1)] if k > 6 else None; rail([(s * k * .5, y - d * k * q, z + .37 * k) for s, q in ((-1, .3), (-1, .85), (1, .85), (1, .3))], .8)
def mount(p, face, up=12, twin=True, k=1.0, r=.09, L=4.6, shield=True):
    """Secondary mounting looking to an angle from the bow."""
    def f():
        m = P(); turn((0, 0, -.2), (0, 0, .5), [(0, 1.7), (1, 1.6), (1, 0)], m, 28)
        if shield: loft([[(x, y, z_) for x, y in o] for z_, o in ((.35, [(-1.55, 1.7), (1.55, 1.7), (1.9, .6), (1.8, -1.7), (-1.8, -1.7), (-1.9, .6)]), (1.8, [(-1.5, 1.45), (1.5, 1.45), (1.8, .5), (1.7, -1.6), (-1.7, -1.6), (-1.8, .5)]), (2.35, [(-1.3, .8), (1.3, .8), (1.5, .3), (1.4, -1.4), (-1.4, -1.4), (-1.5, .3)]))], m, .04 if fine() else 0, smooth=25)
        e = math.radians(up); v = np.array([0, math.cos(e), math.sin(e)])
        for x in ((-.62, .62) if twin else (0,)): a = np.array([x, 1.2, 1.35]); turn(a, a + v * L, [(0, r * 2.4), (.18, r * 2.2), (.2, r * 1.5), (1, r), (1, 0)], 'gun' if not shield else m, 12)
    moved(f, p, rot(0, 0, -face), k)
def pompom(p, face=90):
    """Light anti-aircraft gun with its round shield."""
    if not fine(): cyl(p, np.array(p) + [0, 0, 1.4], 1.1, 'navy', n=8); return
    def f(): turn((0, 0, 0), (0, 0, 1.0), [(0, 1.75), (1, 1.75), (1, 1.68), (.05, 1.68), (.05, 0)], P(), 24); cyl((0, 0, 0), (0, 0, 1.2), .5, 'hull', n=12); box((0, .1, 1.35), (1.1, .9, .5), 'hull', .06); [turn((x, .3, 1.35 + z_), (x, 2.2, 2.0 + z_), [(0, .09), (.7, .06), (.9, .06), (.92, .10), (1, .10), (1, 0)], 'gun', 8) for x in (-.36, .36) for z_ in (0, .26)]
    put(cached('pompom', f), p, rot(0, 0, -face))
def cached(key, f):
    """Mesh of a repeated part, made once per scene."""
    if not any(m.name == 'c_' + key for m in bpy.data.meshes): me = stamp(f); me.name = 'c_' + key
    return bpy.data.meshes['c_' + key]
def boat(p, l=8.0, davits=True, s=1):
    def f():
        ys = np.linspace(-1, 1, 15 if fine() else 5); hb = lambda t: 1.15 * (1 - abs(t) ** 2.6) + .04; loft([[(x * hb(t), t * 4, .25 + (1.05 + .35 * t * t) * abs(x) ** 1.8 * (1 if abs(x) > 0 else 0)) for x in np.linspace(-1, 1, 9)] for t in ys], 'hull' if fine() else 'navy', 0, False, False, 60); loft([[(x * hb(t) * .96, t * 3.9, 1.25 + .33 * t * t + .22 * (1 - x * x)) for x in (-1, -.5, 0, .5, 1)] for t in ys], 'float_' if fine() else 'canvas', 0, False, False, 60)
    put(cached('boat', f), p, None, l / 8)
    if davits and fine(): [tube(curve([(p[0] - s * .5, p[1] + e * l * .36, p[2] - 1.0), (p[0] - s * 1.2, p[1] + e * l * .36, p[2] + 1.6), (p[0] - s * .6, p[1] + e * l * .36, p[2] + 2.9), (p[0], p[1] + e * l * .36, p[2] + 2.8)]), .09, 'hull', 6) for e in (-1, 1)]; [tube([(p[0], p[1] + e * l * .36, p[2] + 2.8), (p[0], p[1] + e * l * .36, p[2] + 1.3)], .03, 'gun', 4) for e in (-1, 1)]
def raft(p, R=None):
    """Carley float."""
    if fine(): put(cached('raft', lambda: tube([(1.0 * math.copysign(abs(math.cos(a)) ** .7, math.cos(a)), 0, .65 * math.copysign(abs(math.sin(a)) ** .7, math.sin(a))) for a in np.linspace(0, 2 * np.pi, 21)], .20, 'float_', 10)), p, R)
def funnel(y, z, w, l, h, rake=.0, cap=True, m=None, x=0.0):
    m = m or P(); n = 40 if fine() else 8; t = np.linspace(0, 2 * np.pi, n, endpoint=False); ring_ = lambda q, k: [(x + math.cos(a) * w / 2 * k, y - q * rake * h + math.sin(a) * l / 2 * k, z + q * h) for a in t]; loft([ring_(q, k) for q, k in ((0, 1.10), (.04, 1.02), (.80, 1.0), (.81, 1.05), (.83, 1.05), (.84, 1.0))], m, smooth=50); loft([ring_(q, k) for q, k in ((.84, 1.0), (.96, 1.0), (.97, 1.06), (1.0, 1.06), (1.0, .93), (.86, .90))], 'black', 0, False, smooth=50); loft([ring_(.90, .92), ring_(.901, .01)], 'black', 0, False)
    if not fine(): return
    for q in (.25, .52): loft([ring_(q, 1.0), ring_(q, 1.03), ring_(q + .012, 1.03), ring_(q + .012, 1.0)], m, 0, False)
    [tube([(x + s * w * .2, y + l * .52, z), (x + s * w * .2, y + l * .52 - rake * h, z + h * 1.06)], .16, 'hull', 8) for s in (-1, 1)]; [tube([(x + e * w * .5 * math.cos(b), y - q0 * rake * h + l * .5 * math.sin(b), z + q0 * h), (x + e * w * 1.6, y + (1 if b > 0 else -1) * l * .9, z)], .03, 'gun', 4) for e in (-1, 1) for b, q0 in ((.6, .82), (-.6, .82))]
    if cap: [tube([(x + math.cos(a) * w * .5, y - rake * h + math.sin(a) * l * .5, z + h), (x, y - rake * h, z + h * 1.07)], .06, 'black', 4) for a in np.arange(8) * np.pi / 4]
def lattice(y, z, h, w0, w1, m=None):
    """Mast of crossed bars."""
    m = m or P(); C = lambda q, i: np.array([(-1, -1), (1, -1), (1, 1), (-1, 1)][i % 4]) * (w0 + (w1 - w0) * q) / 2; p = lambda q, i: np.array([*(C(q, i) + [0, y]), z + q * h]); [tube([p(0, i), p(1, i)], .16, m, 6) for i in range(4)]; n = int(h / (w0 * .8)) if fine() else 0; [[tube([p(j / n, i), p((j + 1) / n, i + 1)], .08, m, 4), tube([p(j / n, i + 1), p((j + 1) / n, i)], .08, m, 4), tube([p(j / n, i), p(j / n, i + 1)], .09, m, 4)] for j in range(n) for i in range(4)]
def mast(y, z, h, tripod=True, yards=((.62, 9), (.80, 6)), top=True, radar=False, m=None):
    m = m or P(); turn((0, y, z), (0, y - .02 * h, z + h), [(0, .42), (.55, .32), (.56, .24), (1, .10), (1, 0)], m, 14); [tube([(s * h * .13, y - h * .17, z), (0, y - .012 * h, z + h * .56)], [.30, .22], m, 10) for s in (-1, 1)] if tripod else None
    for t, w in yards: tube([(-w / 2, y - .02 * h * t, z + h * t), (w / 2, y - .02 * h * t, z + h * t)], .11, m, 6)
    if not fine(): return
    if top: q = z + h * .50; turn((0, y - .01 * h, q), (0, y - .01 * h, q + 1.3), [(0, .4), (.1, 1.5), (1, 1.6), (1, 1.5), (.3, 1.4), (.3, 0)], m, 24)
    if radar: q = np.array([0, y - .015 * h, z + h * .68]); [tube([q + [a, .5, 0], q + [a, .5, 1.9]], .05, m, 4) for a in np.linspace(-1.7, 1.7, 7)]; [tube([q + [-1.7, .5, b], q + [1.7, .5, b]], .05, m, 4) for b in np.linspace(0, 1.9, 5)]
    for t, w in yards: [tube([(e * w * .42, y - .02 * h * t, z + h * t), (e * w * .5, y - .12 * h, z)], .022, 'gun', 4) for e in (-1, 1)]; [cyl((e * w * .3, y - .02 * h * t, z + h * t), (e * w * .3, y - .02 * h * t, z + h * t + .8), .08, m, n=6) for e in (-1, 1)]
def director(p, k=1.0, face=0):
    """Fire-control tower with its rangefinder."""
    def f(): m = P(); turn((0, 0, 0), (0, 0, 1.0), [(0, 1.1), (1, 1.1), (1, 0)], m, 24); body([(-1.3, 1.1, .85, 1.75, ), (-.6, 1.45, 1.05, 1.8), (.7, 1.45, 1.05, 1.8), (1.4, 1.1, .85, 1.75)], m, 24, 4); turn((-2.9, .2, 1.9), (2.9, .2, 1.9), [(0, .34), (.12, .34), (.13, .22), (.87, .22), (.88, .34), (1, .34), (1, 0)], m, 14); box((0, .9, 2.7), (1.4, .4, .4), 'glass', .02) if fine() else None
    moved(f, p, rot(0, 0, -face), k)
def light(p): turn(np.array(p) - [0, 0, .0], np.array(p) + [0, 0, .7], [(0, .3), (1, .25), (1, 0)], 'hull', 12) if fine() else None; turn(np.array(p) + [-.35, 0, 1.05], np.array(p) + [.45, 0, 1.05], [(0, .3), (.3, .5), (1, .52), (1, .45), (.8, .45), (.8, 0)], 'metal', 18) if fine() else None
def rig(*pts):
    if fine(): [tube(curve([a, (np.array(a) + b) / 2 - [0, 0, np.linalg.norm(np.array(a) - b) * .025], b], n=6), .035, 'gun', 4) for a, b in pts]
def ventil(p, k=1.0, m=None): p = np.array(p, float); turn(p, p + [0, 0, 1.6 * k], [(0, .34 * k), (1, .30 * k)], m or P(), 14); tube(curve([p + [0, 0, 1.5 * k], p + [0, .05 * k, 2.0 * k], p + [0, .5 * k, 2.35 * k]]), [.30 * k] * 6 + [.40 * k, .5 * k, .55 * k, .58 * k, .6 * k][:5], m or P(), 14) if fine() else None
def number(t, h, y, z, size):
    """Pennant number on the bow, bent along the hull."""
    if not fine(): return
    for s in (1, -1):
        o = text(t, (0, y, z), rot(90, 0, 90 * s), size, 'white'); me = o.data; me.transform(o.matrix_world); o.matrix_world.identity(); k = h.L / 2
        for v in me.vertices: v.co.x = s * (h.half(min(v.co.y / k * 1.0, .99), v.co.z) + .10); v.co.y = h.y(v.co.y / k, v.co.z)
def turned(f, x, y, face, z=0.0): moved(f, (x, y, z), rot(0, 0, -face))

# ------------------------------------------------------------------ the ships
def battleship():
    h = Hull(227, 31.4, 8.4, flare=.25, sheer=.16, rake=.55, stern=.70, full=.18); h.build(P(), 'planks'); m = P(); z = h.D; T = h.top; F = fine()
    turret_big(67, T(67) + 1.2, 13.2, 4, .40, 15.5, bar=1.6); turret_big(49, T(49) + 5.4, 10.6, 2, .40, 15.5, bar=6); turret_big(-66, z + 1.0, 13.2, 4, .40, 15.5, True, bar=1.5); block(rect(0, 41, 14, 12, 3), z, 4.4)
    a = block(rect(0, 5, 24, 62, 3), z, 3.2, over=.4); b = block(rect(0, 24, 19, 21, 3), a, 3.0, over=.7); c = block(rounded(0, 25, 15.5, 16), b, 3.2, over=.9); d = block(rounded(0, 24.5, 13.5, 14), c, 3.1, over=.8); e = block(rounded(0, 25, 12.5, 12), d, 3.0, win=1.9, over=1.1); f = block(rounded(0, 24, 10.5, 9.5), e, 2.8, win=1.8, over=.9); director((0, 25, f), 1.25); [director((s * 5.0, 20, e), 1.0, s * 40) for s in (-1, 1)]; block(rect(0, 18, 6, 6), f - 2, 5); mast(16.5, f + 1, 17, True, ((.45, 9), (.70, 6)), True, True)
    funnel(6.5, a, 5.6, 8.4, 15.0); funnel(-22, a, 5.6, 8.0, 14.0); block(rect(0, -8, 17, 9), a, 5.6) if F else None; [tube([(s * 8.5, -13, a), (s * 8.5, -13, a + 8), (s * 13.5, -9, a + 11.5)], .28, m, 8) for s in (-1, 1)]; [boat((s * 9.4, y, a + 1.0), l, False) for s in (-1, 1) for y, l in ((-14.5, 9), (-3, 10))]; boat((0, -13.5, a + .9), 11, False)
    g = block(rect(0, -36, 17, 26, 2), z, 5.8, over=.4); k = block(rect(0, -38, 11, 12), g, 3.2, over=.6); director((0, -41, k), 1.15, 180); mast(-30.5, g, 24, True, ((.60, 8), (.82, 5)), True, True); director((0, -34.5, k), .9, 180)
    for s in (-1, 1): [mount((s * x, y, q), s * 82, 14, True, 1.35, .10, 5.0) for x, y, q in ((11.6, 21, a - .1), (12.2, 11, z + .5), (12.0, -21, z + .5), (11.8, -31, z + .5))]; [pompom((s * x, y, q), s * 80) for x, y, q in ((7.4, 9, a + 5), (8.2, -17.5, a + 4.5), (6.6, -30, g), (9.5, 34.5, a), (6, -46, g), (5.5, 13, c), (7, -80, z + .1), (6, 84, T(84) + .1))]; [light((s * 5.4, y, q)) for y, q in ((18.5, d), (-17, a + 6))]; [raft((s * 8.6, y, q), rot(0, 0, 90)) for y, q in ((30, a + 1.3), (27, a + 1.3), (-42, z + 3), (-45, z + 3), (15, b + 1.2))]
    [block(rect(s * 5.2, -17.5, 3.0, 4.0), a, 4.4) for s in (-1, 1)] if F else None; [clutter(0, y, q, w, l, n, i) for i, (y, q, w, l, n) in enumerate(((5, a, 18, 34, 34), (-36, g, 13, 20, 14), (-20, a, 17, 12, 12), (90, T(90) + .1, 8, 14, 9), (-90, z + .1, 12, 22, 12), (34, a, 14, 6, 8)))]; rig(((0, 111, T(111) + 1), (0, 16.4, f + 14)), ((0, 16.4, f + 15), (0, -31, g + 22)), ((0, -31, g + 21), (0, -110, z + 3)), ((3, 16.4, f + 9), (3, -31, g + 15)), ((-3, 16.4, f + 9), (-3, -31, g + 15))); return h
def cruiser(heavy):
    L, B, D = (192, 21, 8.4) if heavy else (169, 18.8, 7.4); h = Hull(L, B, D, flare=.45, sheer=.28, rake=.85, stern=.66, brk=None if heavy else -.18, up=2.3, full=.12); h.build(P(), 'planks'); m = P(); T = h.top; z = T(20); za = T(-L * .35); k = 8.6 if heavy else 7.4; n, r, l = (2, .24, 10.2) if heavy else (3, .17, 7.6)
    turret_big(L * .33, T(L * .33) + 1.0, k, n, r, l, bar=1.4); turret_big(L * .245, T(L * .245) + 4.2, k, n, r, l, bar=4.8); turret_big(-L * .335, za + .9, k, n, r, l, True, bar=1.4); turret_big(-L * .25, za + 4.0, k, n, r, l, True, bar=4.6); block(rect(0, L * .205, k * 1.0, 10, 2), z, 3.0); block(rect(0, -L * .215, k, 9), za, 3.0)
    a = block(rect(0, L * .02, B * .74, L * .34, 2), z, 2.7, over=.4); q0 = L * .145; b = block(rounded(0, q0, B * .62, 15), a, 2.9, over=.7); c = block(rounded(0, q0 + .5, B * .56, 12.5), b, 2.8, over=.7); d = block(rounded(0, q0 + .8, B * .54, 10.5), c, 2.7, win=1.75, over=1.0); e = block(rounded(0, q0 + .3, B * .40, 7), d, 1.7, over=.5); director((0, q0 + .5, e), 1.05); mast(q0 - 7.5, a, 27, True, ((.62, 8), (.80, 5)), True, True)
    funnel(L * .062, a, 4.8, 6.6, 12.5, 0 if not heavy else .10); funnel(-L * .075, a, 4.8, 6.2, 12.0, 0 if not heavy else .10); g = block(rect(0, -L * .155, B * .50, 15), a - (.4 if heavy else 2.4), 3.4, over=.6); director((0, -L * .165, g), .95, 180); mast(-L * .125, g - 1, 22, True, ((.62, 7), (.82, 4)), True); block(rect(0, -L * .005, B * .42, 8), a, 3.6)
    for s in (-1, 1): [mount((s * B * .37, y, a - (0 if heavy else .1)), s * 86, 16, True, 1.05, .10, 4.2) for y in (L * .085, L * .025, -L * .035)]; [boat((s * B * .42, y, a + .9), 8, True, s) for y in (-L * .075, -L * .125)]; [pompom((s * x, y, q), s * 80) for x, y, q in ((B * .22, q0 - 8, b), (B * .30, L * .055, a + .1), (B * .20, -L * .15, g), (B * .2, -L * .43, za + .1))]; [raft((s * B * .375, y, a - 1.4), rot(0, 0, 90)) for y in (L * .11, L * .10, -L * .10, -L * .11)]; light((s * B * .22, q0 - 4, c)); [cyl((s * B * .38 + e_ * .55, -L * .175 - 3.6, za + 1.0), (s * B * .38 + e_ * .55, -L * .175 + 3.6, za + 1.0), .30, 'hull', n=12) for e_ in (-1, 0, 1)]
    [clutter(0, y, q, w, l_, n_, i) for i, (y, q, w, l_, n_) in enumerate(((0, a, B * .55, L * .22, 34), (-L * .16, a, B * .5, 18, 8), (L * .43, T(L * .43) + .1, 5, 12, 7), (-L * .43, za + .1, 9, 16, 9)))]; rig(((0, L * .485, T(L * .485) + 1), (0, q0 - 8, a + 24)), ((0, q0 - 8, a + 25), (0, -L * .127, g + 19)), ((0, -L * .127, g + 19), (0, -L * .485, za + 3)), ((2.5, q0 - 8, a + 17), (2.5, -L * .127, g + 13)), ((-2.5, q0 - 8, a + 17), (-2.5, -L * .127, g + 13))); return h
def destroyer():
    L, B, D = 114.8, 12.0, 5.2; h = Hull(L, B, D, flare=.6, sheer=.55, rake=1.05, stern=.72, full=.05); h.build(P(), 'shipdeck' if fine() else 'steeldeck', .8); m = P(); T = h.top; z = T(0); gun = lambda y, q, back=False: turned(lambda: mount((0, 0, 0), 0, 7, False, 1.22, .13, 4.6), 0, y, 180 if back else 0, q)
    a = block(rect(0, 1, B * .60, L * .52, 1.5), z, 2.5, over=.25); gun(L * .335, T(L * .335) + .4); gun(L * .255, T(L * .255) + 2.9); block(rect(0, L * .25, 5.4, 6.5, 1), T(L * .25), 2.5); q0 = L * .165; b = block(rounded(0, q0, 7.2, 9.5), a, 2.6, over=.4); c = block(rounded(0, q0 + .3, 6.6, 7.6), b, 2.6, win=1.65, over=.8); director((0, q0 + .2, c + .8), .95); block(rect(0, q0 + .2, 2.6, 2.6), c, .8); mast(q0 - 5.2, b, 21, False, ((.66, 6), (.84, 4)), True, True)
    funnel(L * .062, a, 2.9, 4.8, 8.4, .13); funnel(-L * .072, a, 2.9, 4.8, 8.4, .13); gun(-L * .17, a + .3, True); block(rect(0, -L * .235, 5.6, 8), z, 2.5); gun(-L * .245, z + 2.9, True); gun(-L * .325, z + .4, True)
    for y in (-L * .005, -L * .125): cyl((0, y, a), (0, y, a + .8), 1.5, m, n=24); [turn((x, y - 3.7, a + 1.25), (x, y + 3.7, a + 1.25), [(0, .30), (.10, .33), (.9, .30), (.91, .36), (1, .36), (1, .28), (.9, .28), (.9, 0)], 'hull' if fine() else 'metal', 14) for x in (-1.5, -.75, 0, .75, 1.5)]; box((0, y - 1, a + 1.9), (2.6, 1.8, 1.0), m, .1)
    for s in (-1, 1): boat((s * 4.6, L * .10, a + .4), 7, True, s); [pompom((s * x, y, q), s * 80) for x, y, q in ((2.9, L * .115, b), (3.4, L * .015, a), (3.0, -L * .19, a - 2.3))]; [raft((s * 3.7, y, a - 1.2), rot(0, 0, 90)) for y in (L * .13, -L * .03, -L * .05)]; [cyl((s * 2.8, -L * .43 + i * .95, z + .8), (s * 4.1, -L * .43 + i * .95, z + .8), .36, 'gun', n=12) for i in range(8)]; tube([(s * 3.45, -L * .44, z + .4), (s * 3.45, -L * .36, z + .4)], .1, m, 6); light((s * 2.2, L * .04, a + 2))
    [clutter(0, y, q, w, l, n, i) for i, (y, q, w, l, n) in enumerate(((0, a, 5, 44, 26), (L * .42, T(L * .42) + .1, 2.5, 8, 5), (-L * .29, z + .1, 6, 9, 8), (-L * .4, z + .1, 5, 10, 6)))]; number('793', h, L * .345, T(L * .345) - 3.0, 2.9); rig(((0, L * .485, T(L * .485) + 1), (0, q0 - 5.4, b + 19)), ((0, q0 - 5.4, b + 19), (0, -L * .072 - 1, a + 9.5)), ((0, q0 - 5.4, b + 18), (0, -L * .48, z + 3)), ((2, q0 - 5.4, b + 14), (2, -L * .08, a + 9)), ((-2, q0 - 5.4, b + 14), (-2, -L * .08, a + 9))); return h
def escort():
    """Corvette on the hull of a whale-catcher."""
    L, B, D = 62.5, 10.1, 4.2; h = Hull(L, B, D, flare=.8, sheer=.95, rake=.55, stern=.55, brk=.10, up=1.9, full=.05, entry=.2); h.build(P(), 'shipdeck' if fine() else 'steeldeck', .8); m = P(); T = h.top; z = T(-8); zf = T(8)
    turned(lambda: mount((0, 0, 0), 0, 8, False, 1.1, .13, 4.4, True), 0, 19.5, 0, zf + 2.4); block(rect(0, 19, 5.0, 4.6, 1), zf, 2.2, rails=True); a = block(rect(0, 8.5, 7.6, 12, 1.2), zf - .1, 2.5, over=.3); b = block(rounded(0, 9.6, 6.6, 7.6), a, 2.4, win=1.5, over=1.1); block(rect(0, 9.2, 2.4, 2.6), b, 2.0, win=1.2); [box((s * 3.9, 9.8, b + .55), (.10, 6.4, 1.1), 'float_', .04) for s in (-1, 1)] if fine() else None; box((0, 13.6, b + .55), (5.6, .10, 1.1), 'float_', .04) if fine() else None; mast(13.9, zf, 21, False, ((.64, 5), (.86, 4)), True)
    d = block(rect(0, -8, 5.6, 19), z, 2.4, over=.2); funnel(-1.5, d, 3.0, 3.6, 8.2, .05); [ventil((s * 1.9, y, d), 1.35) for s in (-1, 1) for y in (2.4, -5.2)]; cyl((0, -14.2, d), (0, -14.2, d + 2.0), 1.1, m, n=20); pompom((0, -14.2, d + 2.0), 180)
    for s in (-1, 1): boat((s * 3.9, -3.0, d + .2), 6.4, True, s); [cyl((s * 2.4, -L * .46 + i * .85, z + .7), (s * 3.4, -L * .46 + i * .85, z + .7), .34, 'gun', n=12) for i in range(6)]; [raft((s * 3.0, y, d - 1.1), rot(0, 0, 90)) for y in (-9, -11.4)]; light((s * 2.5, 6.6, b)); mount((s * 4.0, -19, z + .1), s * 90, 30, False, .5, .16, 2.0, False)
    clutter(0, -9, d, 4, 12, 10, 3); clutter(0, -21, z + .1, 6, 8, 9, 5); clutter(0, 24, zf + .3, 2.6, 4, 4, 6); number('K234', h, L * .33, T(L * .33) - 2.9, 1.9); rig(((0, L * .485, T(L * .485) + 1), (0, 13.5, zf + 19)), ((0, 13.5, zf + 19), (0, -1.9, d + 8.6)), ((0, 13.5, zf + 18), (0, -L * .48, z + 3)), ((1.6, 13.6, zf + 13), (1.6, -2, d + 8)), ((-1.6, 13.6, zf + 13), (-1.6, -2, d + 8))); return h
def submarine():
    """Casing of slotted plates over round tanks, tower with periscopes, net wire."""
    L = 67.0; m = 'navy' if not fine() else P(); body([(-33.4, .1, .3, .6), (-30, .7, .8, .3), (-22, 1.9, 1.7, -.3), (-10, 2.4, 2.2, -.7), (4, 2.45, 2.3, -.8), (16, 2.2, 2.2, -.6), (25, 1.4, 1.9, -.1), (31, .55, 1.5, .5), (33.4, .06, 1.1, 1.3)], m, 40, 2.1); [moved(lambda: body([(-15, .1, .1, -.35), (-11, .75, .85, -.45), (0, 1.0, 1.05, -.5), (10, .75, .85, -.45), (14.5, .08, .1, -.3)], m, 24), (s * 2.25, 0, 0)) for s in (-1, 1)]
    ts = np.linspace(-1, 1, 40 if fine() else 9); w = lambda t: 1.35 * (1 - max(0, t) ** 3 * .93) * (1 - max(0, -t) ** 2.4 * .80); zt = lambda t: 1.75 + .75 * max(0, t) ** 2.2 - .45 * max(0, -t) ** 2; loft([[(-w(t) * 1.15, t * 32.6, .55 + .5 * max(0, t) ** 2), (-w(t), t * 32.6, zt(t)), (w(t), t * 32.6, zt(t)), (w(t) * 1.15, t * 32.6, .55 + .5 * max(0, t) ** 2)] for t in ts], m, .04 if fine() else 0, smooth=25); loft([[(-w(t) * .97, t * 32.4, zt(t) + .03), (w(t) * .97, t * 32.4, zt(t) + .03)] for t in ts], 'planks' if fine() else 'steeldeck', 0, False, False)
    if fine(): sl = stamp(lambda: box((0, 0, 0), (.06, .42, .16), 'black', 0)); [put(sl, (s * (w(t) * 1.03 + .0), t * 32.6, zt(t) - .32 - j * .3)) for s in (-1, 1) for j in (0, 1) for t in np.arange(-.86, .80, .0215) if (int(t * 40) % 7) or j == 0]
    o = [(math.sin(a) * 1.35, 2.2 + math.cos(a) * (2.6 if math.cos(a) > 0 else 2.4)) for a in np.linspace(0, 2 * np.pi, 28 if fine() else 8, endpoint=False)]; plan(o, 1.7, 5.0, m, .04, .97); walls = [(x * 1.06, 2.2 + (y - 2.2) * 1.06) for x, y in o]; loft([[(x, y, q) for x, y in walls] for q in (4.6, 5.75)] + [[(x * .95, 2.2 + (y - 2.2) * .95, q) for x, y in walls] for q in (5.75, 5.05)], m, 0, False); plan([(-1.7, -5.8), (1.7, -5.8), (1.5, .4), (-1.5, .4)], 3.5, 3.62, 'shipdeck' if fine() else 'steeldeck', .02); [tube([(x, y, 1.7), (x, y, 3.5)], .07, m, 6) for x in (-1.2, 1.2) for y in (-5.2, -2.6)]
    [tube([(x, y, 4), (x, y, q)], r, 'metal', 10) for x, y, q, r in ((0, 2.6, 9.6, .13), (.15, 1.3, 8.4, .11), (-.8, .9, 7.3, .05))]; mount((0, 10.6, 1.95), 0, 6, False, .62, .17, 6.4, False); box((0, 10.4, 3.0), (.7, 1.2, .6), m, .05); [mount((0, y, 3.6), 180, 28, True, .42, .16, 4.6, False) for y in (-4.3, -1.7)]
    if fine(): rail([(-1.6, -5.7, 3.6), (-1.65, -3.5, 3.6), (-1.55, -1.2, 3.6)]), rail([(1.6, -5.7, 3.6), (1.65, -3.5, 3.6), (1.55, -1.2, 3.6)]), rail([(-1.6, -5.7, 3.6), (0, -5.8, 3.6), (1.6, -5.7, 3.6)]); rail([(s * 1.05, y, zt(y / 32.6)) for s in (1,) for y in np.arange(5.5, 26, 2.6)], .9); rail([(-1.05, y, zt(y / 32.6)) for y in np.arange(5.5, 26, 2.6)], .9); [tube([(s * .5, 32.3, 2.6), (s * .1, 4.7, 5.8)], .035, 'gun', 4) for s in (0,)]; [tube([(s * 1.2, -.2, 5.6), (s * .3, -31.5, 1.5)], .035, 'gun', 4) for s in (-1, 1)]; text('U 47', (1.40, 2.4, 3.6), rot(90, 0, 90), 1.0); light((-.7, 3.6, 4.4)); [tube([(s * 1.41, y, 2.2), (s * 1.41, y, 4.7)], .04, m, 5) for s in (-1, 1) for y in (.9, 1.3)]
    h = Hull(L, 5.2, 2.0, full=.0, stern=.2, rake=.2, sheer=0); return h
def freighter():
    L, B, D = 134.6, 17.3, 7.4; h = Hull(L, B, D, flare=.35, sheer=.34, rake=.42, stern=.80, full=.55, entry=.3, counter=.7); m = P() if fine() else 'dark'; h.build(m, 'shipdeck' if fine() else 'steeldeck', 1.6); T = h.top; z = h.D; w = 'hull' if fine() else 'white'; hold = 'planks' if fine() else 'rust'
    a = block(rect(0, -2, B * .84, 21, 0), z, 2.7, over=.4); b = block(rect(0, -1.5, B * .74, 17), a, 2.6, over=1.0); c = block(rect(0, .5, B * .66, 11.5), b, 2.6, win=1.5, over=1.3); d = block(rect(0, 3.0, B * .40, 5.5), c, 2.4, win=1.45, over=.8); funnel(-4.0, b, 4.2, 5.0, 9.6, .0, True); [ventil((s * x, y, q), 1.5) for s in (-1, 1) for x, y, q in ((3.6, -7.5, b), (4.6, 7.8, a), (2.4, -9.0, b))]; block(rect(0, -L * .435, B * .56, 9.5), T(-L * .43), 2.6, over=.4)
    for y in (L * .355, L * .235, L * .115, -L * .165, -L * .315):
        q = T(y); plan(rect(0, y, 8.2, 10.4), q, q + 1.3, m, .05); plan(rect(0, y, 7.9, 10.1), q + 1.3, q + 1.62, 'float_' if fine() else 'canvas', .08)
        if fine(): [box((0, y + e, q + 1.66), (7.95, .14, .06), 'gun', 0) for e in (-3.4, 0, 3.4)]
    for y in (L * .295, L * .062 + 5.0, -L * .24):
        q = T(y); turn((0, y, q), (0, y, q + 17), [(0, .55), (.8, .42), (1, .28), (1, 0)], w, 16); block(rect(0, y, 7.5, 3.2), q, 2.4); tube([(-3.8, y, q + 13.5), (3.8, y, q + 13.5)], .22, w, 8); cyl((0, y, q + 17), (0, y, q + 22), .13, w, n=8)
        for s in (-1, 1):
            for e in (-1, 1): foot = np.array([s * 1.6, y + e * 1.7, q + 2.6]); tip = np.array([s * (3.0 if e > 0 else 6.2), y + e * 11.5, q + (13.0 if e > 0 else 10)]); tube([foot, foot + (tip - foot) * .5, tip], [.17, .22, .13], w, 8); rig((tuple(tip), (s * 3.6, y, q + 13.5)), (tuple(tip), (tip[0], tip[1], q + 3))); [tube([(s * .4, y + e * .1, q + 16.8), (s * B * .47, y + e * 3.2, q + .4)], .03, 'gun', 4)]
    for y, q in ((L * .455, T(L * .455)), (-L * .465, T(-L * .465) + 2.9)): cyl((0, y, q), (0, y, q + 1.4), 1.9, m, n=24); mount((0, y, q + 1.4), 0 if y > 0 else 180, 12, False, .75, .15, 4.4, False)
    for s in (-1, 1): [boat((s * B * .43, y, b + .3), 7.6, True, s) for y in (-7.0, 1.5)]; [pompom((s * x, y, q), s * 90) for x, y, q in ((B * .36, 6.4, c), (B * .30, -L * .40, T(-L * .4) + 2.7))]; [raft((s * B * .46, y, z + 1.8), rot(0, 0, 90) @ rot(24)) for y in (13, -17)]
    [box((x, y, T(y) + 1.1), (2.2, 4.6, 2.0), k, .08) for x, y, k in ((-5.8, L * .235, 'float_'), (5.8, L * .36, 'canvas'), (-5.6, -L * .165, 'canvas'), (5.9, -L * .31, 'float_'), (5.8, L * .12, 'paint'))] if fine() else None; [clutter(0, y, T(y), B * .8, 10, 9, i) for i, y in enumerate((L * .42, -L * .24, L * .18, -L * .37))]; rig(((0, L * .485, T(L * .485) + 1), (0, L * .295, T(L * .295) + 21)), ((0, L * .295, T(L * .295) + 21), (0, L * .062 + 5, z + 21)), ((0, L * .062 + 5, z + 21), (0, -L * .24, z + 21)), ((0, -L * .24, z + 21), (0, -L * .48, z + 5))); return h
def carrier():
    from aircraft import plane
    L, B, D = 250.0, 28.4, 9.6; h = Hull(L, B, D, flare=.5, sheer=.22, rake=.6, stern=.80, full=.12); h.build(P(), 'shipdeck' if fine() else 'steeldeck', 1.6); m = P(); F = fine(); zd = D + 7.0; dk = [(-12, -125), (12.5, -125), (14.5, -118), (15.5, -40), (16.2, 60), (14.0, 98), (11.8, 128), (-11.8, 128), (-14.0, 100), (-15.2, 60), (-17.4, 28), (-17.4, -2), (-15.2, -20), (-14.5, -118)]
    # hangar: open galleries with roller doors behind, posts, catwalks along the edge
    plan([(x * .80, y * .93) for x, y in dk], D - .5, zd - .9, 'dazzle' if F else 'navy', 0); plan(dk, zd - .9, zd, m, .08 if F else 0); plan([(x * .992, y * .998) for x, y in dk], zd, zd + .06, 'planks' if F else 'deck', 0); loft([[(x, y, z_) for x in (-11.8, 11.8)] for y, z_ in ((128, zd - .02), (130.2, zd - .7), (131.0, zd - 2.0))], m, 0, False, False)
    if F:
        solid.PAL['line'] = '#d8d5c8'; [box((s * 1.6 - 1.5, y, zd + .09), (.35, 4.6, .03), 'line', 0) for s in (0,) for y in np.arange(-110, 118, 8.6)]; [box((s * 10.6, 0, zd + .08), (.28, 225, .03), 'line', 0) for s in (-1, 1)]; [box((-.5, y, zd + .13), (23, .16, .10), 'gun', 0) for y in np.linspace(-112, -40, 12)]; [plan(rect(-1, y, 13.6, 14.6), zd + .05, zd + .10, 'shipdeck', .03) for y in (-62, 74)]; text('10', (0, 116, zd + .10), rot(0, 0, 180), 13, 'line'); text('10', (0, -113, zd + .10), rot(0, 0, 0), 13, 'line')
        post = stamp(lambda: box((0, 0, -2.9), (.45, .45, 5.8), 'hull', 0)); door = stamp(lambda: box((0, 0, 0), (.12, 8.6, 4.6), 'hull', .03)); g = np.random.default_rng(4)
        for s in (-1, 1): [put(post, (s * 13.4, y, zd - .9)) for y in np.arange(-108, 112, 7.2)]; [put(door, (s * 12.4, y, D + 2.7)) for y in np.arange(-92, 92, 9.4) if g.random() < .72]; plan([(s * 14.0, -112), (s * 16.8, -112), (s * 16.8, 104), (s * 14.0, 104)], zd - 1.9, zd - 1.75, 'shipdeck', 0); rail([(s * 16.7, y, zd - 1.8) for y in np.arange(-112, 105, 3.0)]); [raft((s * 16.9, y, zd - 1.3), rot(0, 0, 90)) for y in np.arange(-100, 96, 13)]
    for s in (-1, 1): [pompom((s * 16.6, y, zd - 1.8), s * 90) for y in (-104, -97, -84, -52, -45, 38, 45, 82, 90)]; [mount((s * 17.4, y, zd - 2.2), s * 85, 16, False, 1.15, .13, 4.6) for y in (-70, -76, 66, 72)] if s < 0 else None
    # island
    x0 = 13.6; off = set(objects()); a = block(rect(0, 12, 6.2, 36, 1), zd, 3.2, over=.5); b = block(rect(0, 14, 5.6, 25, 1), a, 2.9, over=.8); c = block(rounded(0, 21, 5.2, 10), b, 2.8, over=.9); d = block(rounded(0, 21, 5.0, 8.6), c, 2.7, win=1.7, over=1.0); director((0, 21.5, d), 1.0); funnel(5, b - 1, 5.0, 11, 11.0, .05); mast(14.8, d - 1.4, 19, True, ((.55, 7), (.75, 5)), True, True); director((0, -5.5, a + .2), .95, 180); [mount((0, y, zd + .6 + q), fc, 8, True, 1.05, .12, 4.4) for y, q, fc in ((33.5, .3, 0), (39.5, -.4, 0), (-10.0, .3, 180), (-16.0, -.4, 180))]; [pompom((0, y, q), 90) for y, q in ((27.5, a), (-1.2, a), (26.0, b))]; clutter(0, 8, b, 4, 14, 8, 2); light((2.0, 13, c))
    for o in objects():
        if o not in off: o.matrix_world.translation.x += x0
    spots = [(-6.4, 92, 24), (5.0, 99, 24), (-6.0, 104.5, 24), (6.2, 86, 24), (-5.6, 79, 24), (4.8, 71, 24), (-7.2, 65, 24), (5.2, 57, 20), (-6.4, 50, 20), (-8, -96, -8), (3, -102, -5)] if F else [(-5, 88, 20), (5, 78, 20), (-5, 62, 20), (4, 50, 20)]
    # the aircraft on deck are the light models, one mesh for all of them
    f0, g0 = solid.FINE, solid.GRAIN; solid.FINE = False; me = stamp(lambda: plane('naval', True) if F else toy()); solid.FINE = f0; solid.GRAIN = g0; lo = min(v.co.z for v in me.vertices); [put(me, (x, y, zd + .1 - lo), rot(0, 0, -a_)) for x, y, a_ in spots]
    if F: man = stamp(lambda: (body([(-.14, .22, .55, .85), (.14, .22, .55, .85)], 'blue', 8), ball((0, 0, 1.62), .14, 'skin', 8))); g = np.random.default_rng(8); [put(man, (g.uniform(-13, 11), g.uniform(-100, 110), zd + .1)) for _ in range(70)]
    rig(((x0, 14.4, d + 15), (0, -120, zd + 1)), ((x0, 14.4, d + 14), (0, 124, zd + 1))); return h
def toy():
    """Aircraft on the deck of the map model: a handful of faces."""
    body([(-6.5, .1, .2, 1.6), (-2, .6, .8, 1.5), (3.6, .7, .8, 1.4)], 'paint', 6); [box((0, y, z), (w, c, .2), 'paint', 0) for y, z, w, c in ((.3, 1.2, 15, 2.4), (-6, 1.8, 6, 1.3))]; box((0, -6, 2.6), (.2, 1.4, 1.6), 'paint', 0); [box((s * 1.7, .8, .5), (.3, .8, 1.0), 'rubber', 0) for s in (-1, 1)]
KINDS = dict(Battleship=battleship, Carrier=carrier, HeavyCruiser=lambda: cruiser(True), LightCruiser=lambda: cruiser(False), Destroyer=destroyer, Submarine=submarine, Escort=escort, Transport=freighter)
SPEED = dict(Battleship=.9, Carrier=1.0, HeavyCruiser=1.0, LightCruiser=1.0, Destroyer=1.15, Submarine=.6, Escort=.75, Transport=.45)

# ------------------------------------------------------------------ water
def sea(h, speed=1.0):
    """Water round the ship: swell, the wave thrown up by the bow, foam along the side and the wake. It fades out towards its edge."""
    L, B = h.L, h.B; k = L / 200; nx, ny = 190, 620; wx = B * 1.5 + L * .10; x = np.linspace(-1, 1, nx); x = np.sign(x) * np.abs(x) ** 1.25 * wx; y = np.linspace(-L * .66, L * .585, ny); X, Y = np.meshgrid(x, y); G = np.stack([X, Y, 0 * X], -1); t = Y / (L / 2); hw = np.array([h.half(float(q), .3) if abs(q) < .998 else 0 for q in y / (L / 2)])[:, None]; stem = h.y(.9995, 0.2); aft = np.clip((stem - Y) / (L * .5), 0, 3); gap = np.abs(X) - hw
    n = lambda s, seed: noise(G, s, seed); swell = n(.055 / k ** .5, 1) * .38 + n(.13 / k ** .3, 2) * .20 + n(.34, 3) * .10 + n(.8, 4) * .05
    # diverging bow wave: a crest that leaves the side at a flat angle, highest just behind the stem
    behind = np.clip(stem - Y, 0, None); crest = behind * .17; w = 1.1 * k + behind * .035; bow = np.exp(-((gap - crest * .75 + .3) / w) ** 2) * np.exp(-behind / (L * .30)) * np.clip(behind / (3 * k), 0, 1); Z = swell * min(1, k + .35) + bow * (2.6 + n(.5 / k ** .5, 13) * 1.6 + n(1.6, 14) * .7) * k * speed + np.exp(-np.clip(gap, 0, None) / (1.2 * k)) * .35 * speed * (behind > 0)
    tear = (n(.55 / k ** .5, 5) * .5 + n(1.3, 6) * .35 + n(2.9, 7) * .25); side_ = np.exp(-np.clip(gap, 0, None) / ((1.1 + aft * 2.4) * k)) * (behind > 0) * (.55 + .4 * speed); wake = np.exp(-(X / (hw.max() * (.62 + .25 * np.clip(-t - 1, 0, 1)))) ** 4) * (Y < -L * .475) * np.exp((Y + L * .475) / (L * .30)); lace = 1 - np.abs(n(.42 / k ** .4, 11) * 1.3 + n(1.1, 12) * .8); foam = np.clip((np.maximum.reduce([bow * 1.5 * speed, side_ * 1.0, wake * .95 * speed]) * (.55 + .55 * lace) + tear * .75 - .40) * 1.9, 0, 1); foam = np.maximum(foam, np.clip((n(.22, 8) + n(.9, 9) * .7 - 1.05) * 3, 0, .6))
    yc, yh = (y[0] + y[-1]) / 2, (y[-1] - y[0]) / 2; edge = np.clip((1 - (np.abs(X / wx) ** 3.2 + np.abs((Y - yc) / yh) ** 5) ** (1 / 3.2)) / .30, 0, 1); fade = edge * edge * (3 - 2 * edge); V = np.stack([X, Y, Z], -1).reshape(-1, 3); i = np.arange((ny - 1) * nx).reshape(ny - 1, nx)[:, :-1].ravel(); hole = (gap < -.9)[:-1, :-1].ravel(); i = i[~hole]
    m = bpy.data.materials.new('sea_'); m.use_nodes = True; nt = m.node_tree; N, K = nt.nodes, nt.links; b = N['Principled BSDF']; a = N.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; sp = N.new('ShaderNodeSeparateColor'); K.new(a.outputs[0], sp.inputs[0]); mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; K.new(sp.outputs[0], mx.inputs[0]); mx.inputs[6].default_value = (.010, .026, .034, 1); mx.inputs[7].default_value = (.72, .77, .78, 1); K.new(mx.outputs[2], b.inputs['Base Color']); r = N.new('ShaderNodeMapRange'); r.inputs[3].default_value = .10; r.inputs[4].default_value = .85; K.new(sp.outputs[0], r.inputs[0]); K.new(r.outputs[0], b.inputs['Roughness']); b.inputs['IOR'].default_value = 1.33; K.new(a.outputs[1], b.inputs['Alpha']); w_ = N.new('ShaderNodeTexNoise'); w_.inputs['Scale'].default_value = .55; w_.inputs['Detail'].default_value = 7; co = N.new('ShaderNodeTexCoord'); K.new(co.outputs['Object'], w_.inputs['Vector']); u = N.new('ShaderNodeBump'); u.inputs['Strength'].default_value = .9; u.inputs['Distance'].default_value = .55; K.new(w_.outputs[0], u.inputs['Height']); K.new(u.outputs[0], b.inputs['Normal'])
    return kit.mesh('sea', V, [], np.stack([i, i + 1, i + nx + 1, i + nx], -1), m, True, np.c_[foam.ravel(), foam.ravel(), foam.ravel(), fade.ravel()])
def ship(c='Battleship', water=False):
    solid.GRAIN = 9.0 if solid.FINE else 14.0; h = KINDS[c]()
    if water and fine():
        if c == 'Submarine':
            import bmesh
            for o in objects():
                if o.type == 'MESH' and len(o.data.vertices) > 200: b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(0, 0, -.8), plane_no=(0, 0, 1), clear_inner=True); b.to_mesh(o.data); b.free()
        sea(h, SPEED[c])
    return h
