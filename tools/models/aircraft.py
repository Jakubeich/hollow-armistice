"""Aircraft. Every kind follows the lines of a type of its class seen on photographs (docs/REFERENCES.md): bodies are smooth skins drawn
through cross-sections, wings have a real aerofoil, hinge lines and rounded tips. Metres, +Y forward, origin at the quarter chord of the wing."""
import math, numpy as np, bpy, solid, kit
from solid import *
from field import curve
from armour import machine_gun, bolt
def dbl(f): f(1); f(-1)
def fine(): return solid.FINE

# ------------------------------------------------------------------ painted skin
CAMO = dict(top='#3d442f', top2='#4e4534', low='#7d8b8f')
def skin():
    """Paint in two shades with a pale belly, the seams between the sheets, exhaust and oil, scuffed at the edges."""
    if not fine(): return 'paint'
    if 'skin' in bpy.data.materials: return bpy.data.materials['skin']
    solid.WORN.add('skin'); solid.PAL['skin'] = CAMO['top']; keep = solid.SOIL.copy(); solid.SOIL.update(top=.01, much=0.0); solid.ROUGH['skin'] = .44; m = solid.surface('skin', CAMO['top']); solid.SOIL.update(keep); nt = m.node_tree; N, K = nt.nodes, nt.links; co = N.new('ShaderNodeTexCoord').outputs['Object']; G = solid.GRAIN
    def math_(op, a, b=0.0):
        q = N.new('ShaderNodeMath'); q.operation = op
        for k, x in enumerate((a, b)):
            if isinstance(x, (int, float)): q.inputs[k].default_value = x
            else: K.new(x, q.inputs[k])
        return q.outputs[0]
    def mix(f, a, b, mode='MIX'):
        q = N.new('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = mode; K.new(f, q.inputs[0]) if not isinstance(f, (int, float)) else setattr(q.inputs[0], 'default_value', f)
        for k, x in ((6, a), (7, b)):
            if isinstance(x, tuple): q.inputs[k].default_value = (*x, 1)
            else: K.new(x, q.inputs[k])
        return q.outputs[2]
    def step(v, a, b): r = N.new('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; r.inputs[1].default_value = a; r.inputs[2].default_value = b; K.new(v, r.inputs[0]); return r.outputs[0]
    b = N['Principled BSDF']; old = b.inputs['Base Color'].links[0].from_socket; geo = N.new('ShaderNodeNewGeometry'); nz = N.new('ShaderNodeSeparateXYZ'); K.new(geo.outputs['Normal'], nz.inputs[0]); xyz = N.new('ShaderNodeSeparateXYZ'); K.new(co, xyz.inputs[0]); n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = .42 / G; n.inputs['Detail'].default_value = 1.0; K.new(co, n.inputs['Vector']); L = lambda c: tuple(kit.lin(c))
    # the pattern is laid on as a ratio to the first shade, so that dirt and wear stay on top of it
    ratio = lambda c: tuple(float(x / max(y, 1e-3)) for x, y in zip(L(c), L(CAMO['top']))); tone = mix(step(n.outputs[0], .493, .507), (1.0, 1.0, 1.0), ratio(CAMO['top2'])); tone = mix(step(nz.outputs[2], -.22, -.34), tone, ratio(CAMO['low']))
    q = N.new('ShaderNodeVectorMath'); q.operation = 'MULTIPLY'; K.new(old, q.inputs[0]); K.new(tone, q.inputs[1]); out = q.outputs[0]
    def seam(ax, pitch, w): v = math_('ABSOLUTE', math_('SUBTRACT', math_('FRACT', math_('DIVIDE', xyz.outputs[ax], pitch * G)), .5)); return step(v, w / pitch, .2 * w / pitch)
    flat = step(math_('ABSOLUTE', nz.outputs[2]), .72, .9); s = math_('MAXIMUM', seam(1, .86, .016), math_('MULTIPLY', seam(0, .74, .014), flat)); out = mix(math_('MULTIPLY', s, .55), out, tuple(x * .25 for x in L(CAMO['top']))); K.new(out, b.inputs['Base Color']); return m
def alloy(): return 'metal'

# ------------------------------------------------------------------ shapes
def fuselage(sec, m, n=56, steps=6, name=None):
    """sec: (y, half width, half height, centre z, squareness); a smooth skin through all of them."""
    S = np.array([(*s, 2.2)[:5] for s in sec], float); Q = curve(S, n=steps) if fine() else S; Q[:, 1:3] = np.maximum(Q[:, 1:3], .004); t = np.linspace(0, 2 * np.pi, n if fine() else 10, endpoint=False); g = lambda a, e: math.copysign(abs(a) ** (2 / e), a); loft([[(g(math.cos(k), e) * w, y, z + g(math.sin(k), e) * h) for k in t] for y, w, h, z, e in Q], m, smooth=60)
    o = Q[np.argsort(Q[:, 0])]
    def side_(y, z):
        """Half width of the body at a height."""
        w, h, c, e = [np.interp(y, o[:, 0], o[:, k]) for k in (1, 2, 3, 4)]; u = min(1, abs(z - c) / h); return w * max(0, 1 - u ** e) ** (1 / e)
    return side_
def foil(n=15, camber=.02):
    """Upper then lower side of an aerofoil, chord 1, thickness 1."""
    x = (1 - np.cos(np.linspace(0, np.pi, n))) / 2; y = 5 * (.2969 * np.sqrt(x) - .126 * x - .3516 * x ** 2 + .2843 * x ** 3 - .1036 * x ** 4); return x, y
class Wing:
    """Span along X (or Z for a fin). edges(s) gives the leading edge and the chord; height the dihedral."""
    def __init__(w, S, edges, height, thick=(.13, .075), s0=0.0, upright=False, x=0.0):
        w.S, w.edges, w.height, w.thick, w.s0, w.up, w.x = S, edges, height, thick, s0, upright, x
    def at(w, s, f, side=1, lift=0.0):
        """Point on the skin: span, share of the chord, upper (1) or lower (-1) side."""
        le, c = w.edges(s); q = s / w.S; t = (w.thick[0] + (w.thick[1] - w.thick[0]) * q); y = 5 * t * (.2969 * math.sqrt(f) - .126 * f - .3516 * f ** 2 + .2843 * f ** 3 - .1036 * f ** 4) * c; h = w.height(s) + (y if side > 0 else -y * .72) + side * lift; return (w.x + h - w.height(s), le - f * c, w.height(0) + s) if w.up else (s, le - f * c, h)
    def build(w, m, mirror=True):
        n = 15 if fine() else 5; f = (1 - np.cos(np.linspace(0, np.pi, n))) / 2; k = np.linspace(0, 1, 34 if fine() else 7); ss = w.s0 + (w.S - w.s0) * (1 - (1 - k) ** 1.7) * .9995
        for sg in ((1, -1) if mirror and not w.up else (1,)): loft([[np.array(w.at(s, a, 1)) * [sg, 1, 1] for a in f] + [np.array(w.at(s, a, -1)) * [sg, 1, 1] for a in f[-2:0:-1]] for s in ss], m, smooth=50)
    def line(w, pts, r=.008, m='black', mirror=True, sides=(1,)):
        """Gap between two sheets, drawn through (span, share of chord)."""
        if fine(): [tube([np.array(w.at(s, a, d, .001)) * [sg, 1, 1] for s, a in pts], r, m, 4) for sg in ((1, -1) if mirror and not w.up else (1,)) for d in sides]
def ellipse(S, c0, y0, le=.30):
    """Spitfire-like plan: the front edge bows a little, the rear one a lot."""
    def f(s): q = min(s / S, .9999); c = c0 * max(1 - q ** 2.15, 0) ** .5; c = max(c, .02); return y0 + le * c - (0.10 * q ** 2) * c0 * .2, c
    return f
def taper(S, c0, c1, le0, le1, tip=.09, s1=0.0, bow=.42):
    """Straight edges from the section s1 to a rounded tip."""
    def f(s):
        q = max(0, (s - s1) / (S - s1)); le, c = le0 + (le1 - le0) * q, c0 + (c1 - c0) * q; e = (s - S * (1 - tip)) / (S * tip)
        if e > 0: k = math.sqrt(max(1 - e * e, 1e-4)); le, c = le - c * bow * (1 - k), c * max(k, .03)
        return le, c
    return f
def round_(centre, r, m, wing=None, sides=1, body=None, off=.005, inner=0.0, mirror=1):
    """A disc or a ring of paint that follows the skin."""
    if not fine(): return
    A = np.linspace(0, 2 * np.pi, 40, endpoint=False); R = np.linspace(inner, r, 7); P = []
    for q in R:
        for a in A:
            u, v = centre[0] + q * math.cos(a), centre[1] + q * math.sin(a)
            if wing: le, c = wing.edges(abs(u)); x, y, z = wing.at(abs(u), float(np.clip((le - v) / c, .001, .999)), sides, off); P.append((mirror * x, y, z))
            else: P.append((mirror * (body(u, v) + off), u, v))
    n = len(A); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(R) - 1) for j in range(n)]; kit.mesh('mark', P, [], F, M(m), True)
def insignia(y, z, r, body=None, wing=None, s=None):
    """Neutral white and dark rings: the aircraft serves any country."""
    c = (y, z) if body else (s, y)
    for k in (1, -1): round_(c, r, 'white', wing, 1, body, .006, r * .56, k); round_(c, r * .56, 'paint2', wing, 1, body, .006, 0, k)
def letters(t, y, z, size, body, m='white'):
    """Code painted on the side of the body, bent along it."""
    if not fine(): return
    for k in (1, -1):
        o = text(t, (0, y, z), rot(90, 0, 90 * k), size, m); q = o.matrix_world.copy(); me = o.data; me.transform(q); o.matrix_world.identity()
        for v in me.vertices: v.co.x = k * (body(v.co.y, v.co.z) + .022)

# ------------------------------------------------------------------ engines
def smear(c, r, n, w, spin):
    """Propeller caught at a hundredth of a second: each blade is drawn out into a dark translucent sector."""
    na, nr = 288, 14; t = np.linspace(.08, 1, nr); a = np.arange(na) * 2 * np.pi / na; A_, T_ = np.meshgrid(a, t, indexing='ij'); P = np.stack([c[0] + np.cos(A_) * T_ * r, c[1] + 0 * A_, c[2] + np.sin(A_) * T_ * r], -1).reshape(-1, 3); i = np.arange(na)[:, None] * nr + np.arange(nr - 1)[None]; j = ((np.arange(na) + 1) % na)[:, None] * nr + np.arange(nr - 1)[None]
    half = w * (.45 + 1.2 * np.sin(np.minimum(1, T_ + .1) * np.pi) ** .7) / 2 / T_; off = np.abs((A_ - spin + np.pi / n) % (2 * np.pi / n) - np.pi / n); sm = .16; k = np.clip((half + sm - off) / (2 * min(sm, .16)), 0, 1); k = k * k * (3 - 2 * k) * np.clip(half / (half + sm) * 1.7, 0, .92) + .03
    o = kit.mesh('blur', P, [], np.stack([i, j, j + 1, i + 1], -1).reshape(-1, 4), None, True); q = o.data.attributes.new('blur', 'FLOAT', 'POINT'); q.data.foreach_set('value', k.reshape(-1).astype(np.float32)); q = o.data.attributes.new('tip', 'FLOAT', 'POINT'); q.data.foreach_set('value', (T_ > .93).reshape(-1).astype(np.float32))
    m = bpy.data.materials.get('blurm')
    if m is None:
        m = bpy.data.materials.new('blurm'); m.use_nodes = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; b.inputs['Roughness'].default_value = .5; x = N.new('ShaderNodeAttribute'); x.attribute_name = 'blur'; K.new(x.outputs['Fac'], b.inputs['Alpha']); y = N.new('ShaderNodeAttribute'); y.attribute_name = 'tip'; z = N.new('ShaderNodeMix'); z.data_type = 'RGBA'; z.inputs[6].default_value = (.022, .022, .022, 1); z.inputs[7].default_value = (.55, .36, .03, 1); K.new(y.outputs['Fac'], z.inputs[0]); K.new(z.outputs[2], b.inputs['Base Color'])
    o.data.materials.clear(); o.data.materials.append(m)
def blades(c, r, n, turning, tips='yellow', w=.085, spin=.35):
    if turning and fine(): smear(c, r, n, w * 1.6, spin + c[0]); return
    y = c[1]; out = []; solid.PROPS.append(((c[0], y, c[2]), out))
    for a in np.arange(n) * 2 * np.pi / n + spin:
        d = np.array([math.cos(a), 0, math.sin(a)]); q = np.array([-math.sin(a), 0, math.cos(a)]); R = []
        for t in np.linspace(.07, 1, 16 if fine() else 4):
            ch = w * r * (.45 + 1.35 * math.sin(min(1, (t + .12) / 1.0) * np.pi) ** .7) if t < .93 else w * r * 1.0 * math.sqrt(max(1 - ((t - .93) / .07) ** 2, .02)); tw = math.radians(62 - 46 * t); u = q * math.cos(tw) + np.array([0, math.sin(tw), 0]); th = .012 * r * (2.6 - 2.0 * t); v = np.cross(d, u); R.append([np.array([c[0], y, c[2]]) + d * r * t + u * ch * e + v * th * h for e, h in ((-.5, 0), (-.1, 1), (.28, .7), (.5, 0), (.2, -.4), (-.2, -.5))])
        o = loft(R, 'prop', smooth=50); o.name = 'prop'; out.append(o)
        if fine() and tips: P = np.array([c[0], y, c[2]]); o = loft([[P + d * r * (t + (0)) + (np.array(p) - P - d * r * R_t) * 1.10 * sh for p in ring_] for t, ring_, R_t, sh in ((.905, R[-3], np.linspace(.07, 1, 16)[-3], 1), (.945, R[-3], np.linspace(.07, 1, 16)[-3], .97), (.975, R[-3], np.linspace(.07, 1, 16)[-3], .80), (.995, R[-3], np.linspace(.07, 1, 16)[-3], .45))], tips, smooth=50)
def spinner(c, r, L, m='paint2'): c = np.array(c, float); turn(c - [0, .10, 0], c + [0, L, 0], [(0, r * .96), (.05, r), (.25, r * .98), (.5, r * .82), (.72, r * .58), (.88, r * .32), (.97, r * .13), (1, .005)], m, 40, smooth=60)
def inline_engine(c, w, h, stubs=6, m=None, pitch=.27, z=.10, back=.55):
    """Exhaust stubs on both sides of a row of cylinders."""
    if not fine(): return
    c = np.array(c, float)
    for s in (-1, 1):
        box(c + [s * w, -back - pitch * (stubs - 1) / 2, z], (.03, pitch * stubs + .06, .15), 'rust', .01)
        for i in range(stubs): p = c + [s * w, -back - pitch * i, z]; tube([p, p + [s * .07, -.03, .0], p + [s * .115, -.13, -.005]], [.042, .046, .034], 'rust', 10)
def radial(c, r, L, m, stubs=True, body_r=None, gills=True, cool=.62):
    """Round cowling, open in front with two rows of cylinders, flaps for the air behind."""
    c = np.array(c, float); turn(c - [0, L, 0], c, [(0, r * .97), (.12, r), (.55, r * 1.015), (.80, r * .99), (.92, r * .93), (.98, r * .85), (1.0, r * .78), (.975, r * .72), (.90, r * .72), (.60, r * .80)], m, 56, caps=False, smooth=60); turn(c - [0, L * .72, 0], c - [0, L * .70, 0], [(0, 0), (0, r * .95), (1, r * .95), (1, 0)], 'black', 32)
    if not fine(): cyl(c - [0, L * .3, 0], c - [0, .02, 0], r * .72, 'dark', n=20); return
    turn(c - [0, L * .45, 0], c + [0, .06, 0], [(0, r * .36), (.55, r * .34), (.7, r * .24), (1, r * .14)], 'metal', 28)
    for i, k in enumerate(np.arange(9) * 2 * np.pi / 9 + .17): d = np.array([math.cos(k), 0, math.sin(k)]); a = c - [0, L * .30, 0]; turn(a + d * r * .30, a + d * r * .74, [(q / 14 + e, r * (.125 if e else .098)) for q in range(14) for e in (0, .035)], 'gun', 14, smooth=20); [tube([a + d * r * .26 + [0, .05, 0] + np.array([-d[2], 0, d[0]]) * o * r, a + d * r * .72 + [0, .07, 0] + np.array([-d[2], 0, d[0]]) * o * r], r * .018, 'metal', 6) for o in (-.06, .06)]
    if gills: [box(c - [0, L * 1.0, 0] + np.array([math.cos(k), 0, math.sin(k)]) * r * 1.0, (.012, L * .16, r * .19), m, .003, rot(0, -math.degrees(k)) @ rot(0, 0, -7)) for k in np.arange(4, 32) * 2 * np.pi / 36 - np.pi / 2 + .1]
def nacelle(x, y, z, r, L, m, kind='radial', prop=1.6, blades_=3, turning=False, side_=True, drop=.0):
    """Housing on the wing with its engine."""
    if kind == 'radial':
        radial((x, y, z), r, r * 1.35, m); fuselage([(y - r * 1.25, r * .93, r * .93, z), (y - r * 2.2, r * .92, r * .94, z - .01), (y - L * .55, r * .78, r * .82, z), (y - L * .8, r * .45, r * .52, z + .05), (y - L, .04, .05, z + .12)], m) if x == 0 else moved(lambda: fuselage([(y - r * 1.25, r * .93, r * .93, z), (y - r * 2.2, r * .92, r * .94, z - .01), (y - L * .55, r * .78, r * .82, z), (y - L * .8, r * .45, r * .52, z + .05), (y - L, .04, .05, z + .12)], m), (x, 0, 0)); blades((x, y + .10, z), prop, blades_, turning); spinner((x, y + .10, z), r * .19, r * .42, 'metal')
        if fine(): tube([(x + r * .62, y - r * 1.2, z - r * .70), (x + r * .64, y - r * 1.9, z - r * .80), (x + r * .62, y - r * 2.6, z - r * .84)], .07, 'rust', 12)
    else:
        moved(lambda: fuselage([(y, r * .62, r * .66, z + .02), (y - .30, r * .80, r * .95, z - .03, 2.4), (y - .9, r * .86, r * 1.12, z - .10, 2.6), (y - 1.8, r * .88, r * 1.15, z - .10, 2.6), (y - L * .62, r * .80, r * .90, z - .02), (y - L * .85, r * .42, r * .5, z + .08), (y - L, .04, .05, z + .16)], m), (x, 0, 0)); spinner((x, y + .04, z + .02), r * .62, r * 1.05); blades((x, y + .20, z + .02), prop, blades_, turning); inline_engine((x, y, z), r * .84, r, 6, pitch=.21, z=.22, back=.42); turn((x, y - .55, z - r * .98), (x, y - .06, z - r * .84), [(0, r * .55), (.7, r * .50), (1, r * .44), (1, r * .38), (.6, r * .38)], m, 24) if fine() else None

# ------------------------------------------------------------------ crew and glass
def clear():
    if 'canopy' in bpy.data.materials: return bpy.data.materials['canopy']
    if not fine(): return M('glass')
    m = kit.mat('canopy', '#9fb0b4', .04, spec=.8, coat=1.0); m.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value = .20; return m
def pilot(x, y, z, k=1.0):
    """Head in a leather helmet with goggles, shoulders with the straps of the parachute."""
    if not fine(): return
    ball((x, y, z), .115 * k, 'leather', 20, (.92, 1.05, 1.12)); ball((x, y + .045 * k, z - .025 * k), .095 * k, 'skin', 18, (.86, .92, 1.1)); [ball((x + s * .042 * k, y + .125 * k, z + .035 * k), .036 * k, 'glass', 12, (1, .5, .8)) for s in (-1, 1)]; [ball((x + s * .105 * k, y, z - .01), .045 * k, 'leather', 12, (.5, 1, 1)) for s in (-1, 1)]; body([(y - .14, .10, .05, z - .30), (y - .08, .24, .14, z - .30), (y + .04, .25, .17, z - .32), (y + .14, .12, .08, z - .36)], 'leather', 20)
def hood(y0, y1, w, z, h, front=.28, back=.35, frames=(), m='paint', square=2.3, seats=(), flat=False):
    """Glasshouse from y0 (rear) to y1 (front): windscreen, sliding part, frames, crew inside."""
    L = y1 - y0; g = lambda y: min(1, max(0, (y1 - y) / (L * front))) ** (.75) * min(1, max(0, (y - y0) / (L * back)) ** .55 if back else 1); t = np.linspace(0, np.pi, 25 if fine() else 6); e = lambda a: math.copysign(abs(a) ** (2 / square), a); P = lambda y, k, o=1.0: (e(math.cos(k)) * w * (.62 + .38 * g(y)) * o, y, z + e(math.sin(k)) * h * max(g(y), .02) * o); ys = np.linspace(y0, y1, 40 if fine() else 6)
    if fine(): body([(y0 + .02, w * .55, .10, z - .06), (y0 + L * .2, w * .86, .20, z - .15), (y1 - L * .15, w * .84, .20, z - .15), (y1 - .03, w * .5, .10, z - .08)], 'black', 24)
    loft([[P(y, k) for k in t] for y in ys], clear(), 0, False, False, 80); [pilot(0, y, z + h * .52, 1.0) for y in seats]
    if fine():
        [tube([P(y, k, 1.008) for k in t], .017, m, 6) for y in frames]; [tube([P(y, k, 1.008) for y in ys[2:-2]], .013, m, 6) for k in (.50, np.pi - .50)]; [tube([P(y, k, 1.008) for y in np.linspace(y1 - L * front, y1 - .01, 9)], .018, m, 6) for k in (1.15, np.pi - 1.15)]; [tube([P(y, k, 1.004) for y in ys], .020, m, 6) for k in (.02, np.pi - .02)]
def turret(y, z, r, d=-1, x=0.0, e=12):
    """Power-driven glass dome with a pair of guns."""
    c = np.array([x, y, z], float); t = clear(); turn(c - [0, 0, .06], c + [0, 0, .06], [(0, r * 1.10), (.5, r * 1.12), (1, r * 1.02)], 'paint2', 40); th = np.linspace(0, np.pi / 2, 12 if fine() else 4); ph = np.linspace(0, 2 * np.pi, 33 if fine() else 9); loft([[c + np.array([math.cos(a) * math.sin(p), math.cos(a) * math.cos(p), math.sin(a) * 1.05]) * r for p in ph[:-1]] for a in th], t, 0, True, smooth=80)
    if fine(): [tube([c + np.array([math.cos(a) * math.sin(p), math.cos(a) * math.cos(p), math.sin(a) * 1.05]) * r * 1.008 for a in th], .014, 'paint2', 6) for p in np.arange(8) * np.pi / 4 + .2]; [tube([c + np.array([math.cos(a) * math.sin(p), math.cos(a) * math.cos(p), math.sin(a) * 1.05]) * r * 1.008 for p in ph], .014, 'paint2', 6) for a in (.55,)]; pilot(x, y - d * r * .1, z + r * .40, .9)
    v = np.array([0, d * math.cos(math.radians(e)), math.sin(math.radians(e))]); [turn(c + [s * r * .32, 0, r * .30], c + [s * r * .32, 0, r * .30] + v * (r + .95), [(0, .035), (.45, .033), (.46, .018), (.97, .018), (.97, .026), (1, .026)], 'gun', 12) for s in (-1, 1)]
def nose_glass(y, L, w, h, z, m='paint', ribs=8):
    """Glazed nose of a bomber."""
    q = np.linspace(0, 1, 14 if fine() else 4); P = lambda a, k, o=1.0: (math.cos(k) * w * (max(0, 1 - a ** 2.3)) ** .5 * o, y + L * a, z + math.sin(k) * h * (max(0, 1 - a ** 2.3)) ** .5 * o - .12 * L * a); t = np.linspace(0, 2 * np.pi, 41 if fine() else 9)
    loft([[P(a, k) for k in t[:-1]] for a in q * .995], clear(), 0, True, smooth=80); [tube([P(a, k, 1.006) for a in np.linspace(0, .93, 12)], .016, m, 6) for k in np.arange(ribs) * 2 * np.pi / ribs + .2] if fine() else None; [tube([P(a, k, 1.006) for k in t], .016, m, 6) for a in (.0, .38, .70, .93)] if fine() else None; turn((0, y - .02, z), (0, y, z), [(0, 0), (0, h * .97), (1, h * .97), (1, 0)], 'black', 32) if fine() else None; pilot(0, y + L * .22, z + .12, .95)
    machine_gun((.10, y + L * .80, z - .12), (0, 1, .06), 1.6) if fine() else None
def wheel_leg(x, y, z, ground, r, w, m='paint', door=True, twin=False, rake=.0, spat=False):
    """Leg, tyre with its hub, scissors and the door that covers it in the air."""
    c = np.array([x, y, ground + r]); tyre = stamp(lambda: (turn((-w / 2, 0, 0), (w / 2, 0, 0), [(0, r * .55), (.0, r * .80), (.10, r * .94), (.30, r), (.70, r), (.90, r * .94), (1, r * .80), (1, r * .55)], 'rubber', 40, caps=False, smooth=60), turn((-w * .42, 0, 0), (w * .42, 0, 0), [(0, 0), (.05, r * .30), (.18, r * .40), (.10, r * .58), (.90, r * .58), (.82, r * .40), (.95, r * .30), (1, 0)], 'metal', 32))); s = 1 if x >= 0 else -1; o = (w * .9 + .05) if not twin else 0
    [put(tyre, c + [q, 0, 0]) for q in ((-w * .75, w * .75) if twin else (0,))]; a = c - [s * o, 0, 0]; top = np.array([x - s * o * .6, y + rake, z]); tube([c, a], .035 + r * .03, 'metal', 10) if o else cyl(c - [w, 0, 0], c + [w, 0, 0], .035 + r * .03, 'metal'); tube([a, a + (top - a) * .5], .04 + r * .04, 'metal', 14); tube([a + (top - a) * .45, top], .055 + r * .06, 'paint2', 14)
    if door and fine(): d = top - a; loft([[a + d * t + np.array([-s * .10, e * r * .52 * (1 - .25 * t), 0]) + np.array([s * .015, 0, 0]) * h for e, h in ((-1, 0), (0, 1), (1, 0))] for t in (.05, .5, 1)], m, .004, False, False); tube([a + d * .35 + [0, -.05, 0], a + d * .9 + [0, -r * 1.2, 0]], .025, 'metal', 8)
def stores(y, z, L, r, kind='bomb', x=0.0):
    """Bomb with fins or torpedo with screws."""
    if kind == 'bomb': turn((x, y - L / 2, z), (x, y + L / 2, z), [(0, .02), (.05, r * .35), (.35, r * .92), (.55, r), (.80, r * .92), (.94, r * .5), (1, .01)], 'paint2', 32, smooth=60); [box((x + math.cos(k) * r * .55, y - L * .42, z + math.sin(k) * r * .55), (r * .9, L * .2, .012), 'paint2', .002, rot(0, -math.degrees(k))) for k in np.arange(4) * np.pi / 2 + np.pi / 4]; turn((x, y - L * .47, z), (x, y - L * .40, z), [(0, r * .92), (1, r * .92), (1, r * .88), (0, r * .88)], 'paint2', 32) if fine() else None
    else: turn((x, y - L / 2, z), (x, y + L / 2, z), [(0, .03), (.03, r * .3), (.16, r * .85), (.24, r), (.82, r), (.93, r * .9), (.985, r * .5), (1, .01)], 'metal', 36, smooth=50); turn((x, y + L * .22, z), (x, y + L * .24, z), [(0, r * 1.01), (1, r * 1.01)], 'red', 36); [box((x + math.cos(k) * r * .8, y - L * .42, z + math.sin(k) * r * .8), (r * .8, L * .10, .015), 'metal', .002, rot(0, -math.degrees(k))) for k in np.arange(4) * np.pi / 2]
def tail(m, plane_, fin, twin=None, rudder=.58):
    """Tailplane and fin(s) with the hinge of elevator and rudder. plane_ and fin are wings."""
    plane_.build(m); plane_.line([(plane_.S * .06, rudder), (plane_.S * .93, rudder)], .010)
    for x in (twin or (0,)): fin.x = x; fin.build(m); fin.line([(fin.S * .06, rudder), (fin.S * .95, rudder)], .010, sides=(1, -1))
def controls(w, a, b, f0, f1, flap=.74):
    """Aileron between two spans, flap further in."""
    w.line([(f1, flap), (f0, flap)], .010); w.line([(a, 1.0), (a, flap - .02), (b, flap + .02), (b, 1.0)], .010); w.line([(f0, .99), (f0, flap)], .007); w.line([(a * .55, .02), (a * .55, flap)], .004)
def windows(xs, z, side_, r=.15, square=False):
    for y in xs:
        for s in (-1, 1): x = side_(y, z); (box((s * (x - .01), y, z), (.05, r * 1.7, r * 2.0), 'glass', .05) if square else turn((s * (x - .04), y, z), (s * (x + .012), y, z), [(0, r), (1, r), (1, 0)], 'glass', 24)) if fine() else None
def aerial(a, b): tube([a, b], .008, 'dark', 4) if fine() else None

# ------------------------------------------------------------------ the kinds: each builds the machine in level flight and tells where its wheels touch
def fighter(m, T):
    F = fuselage([(2.92, .30, .32, .02), (2.55, .37, .45, -.02, 2.3), (1.9, .41, .56, -.05, 2.6), (.95, .43, .62, -.03, 2.6), (.2, .45, .64, .0, 2.4), (-.6, .45, .66, .04, 2.3), (-1.35, .42, .66, .09, 2.2), (-2.2, .33, .53, .14, 2.1), (-3.2, .225, .40, .19), (-4.3, .13, .28, .23), (-5.1, .07, .20, .26), (-5.6, .02, .08, .28)], m); W = Wing(5.6, ellipse(5.6, 2.56, .02), lambda s: -.44 + max(0, s - .5) * .105, (.132, .07)); W.build(m); controls(W, 3.1, 4.95, .55, 3.0); fuselage([(1.0, .2, .04, -.45), (.75, .60, .14, -.44), (0, .72, .16, -.44), (-1.0, .66, .11, -.40), (-1.9, .42, .05, -.34), (-2.4, .2, .02, -.30)], m)
    spinner((0, 3.0, .02), .31, .66); blades((0, 3.18, .02), 1.62, 3, T); inline_engine((0, 2.75, 0), .385, .5, 6, z=.23, pitch=.235, back=.30); hood(-1.30, .42, .31, .56, .42, .38, .30, (-.12, -.78), m, 2.2, (-.35,)); fuselage([(-1.0, .22, .22, .66), (-1.4, .24, .24, .62), (-2.2, .16, .20, .55), (-3.1, .05, .10, .50)], m)
    tail(m, Wing(1.62, ellipse(1.62, 1.18, -4.62, .34), lambda s: .36, (.10, .08), .02), Wing(1.42, ellipse(1.42, 1.42, -4.80, .36), lambda s: .24, (.09, .07), 0, True), rudder=.52)
    body([(1.95, .11, .06, -.72), (1.2, .13, .13, -.70), (.6, .08, .05, -.66)], m, 20); moved(lambda: body([(.10, .20, .10, -.56), (-.4, .22, .14, -.56), (-1.0, .20, .06, -.48)], m, 24, 4), (1.35, 0, 0)); [turn((s * 1.95, .35, -.30), (s * 1.95, 1.62, -.30), [(0, .055), (.42, .05), (.45, .028), (1, .026), (1, .018)], 'gun', 16) for s in (-1, 1)]
    cyl((0, -1.42, .82), (0, -1.50, 1.45), .028, m, .016, 12); aerial((0, -1.50, 1.44), (0, -5.35, 1.62)); insignia(-2.35, .20, .33, F); insignia(-.12, 0, .56, wing=W, s=3.85); letters('KM', -1.38, .16, .52, F); letters('B', -3.16, .22, .52, F); return dict(gear=(.92, .72, -.40, .31, .17), tail=(-4.95, .10, .13), prop=1.62, hub=(3.18, .02))
def heavy_fighter(m, T):
    F = fuselage([(4.55, .05, .06, -.12), (4.35, .26, .28, -.10), (3.7, .43, .47, -.04), (2.7, .50, .60, 0, 2.4), (1.4, .52, .68, .02, 2.4), (0, .50, .68, .04, 2.3), (-1.6, .42, .58, .08), (-3.4, .28, .42, .13), (-5.2, .16, .28, .18), (-6.6, .06, .14, .22), (-7.0, .02, .05, .24)], m); W = Wing(8.1, taper(8.1, 2.75, 1.25, .70, .05, .07), lambda s: -.30 + max(0, s - 2.2) * .10, (.15, .09)); W.build(m); controls(W, 4.6, 7.5, .7, 4.5)
    [nacelle(s * 2.25, 2.75, -.28, .56, 4.6, m, 'inline', 1.62, 3, T) for s in (-1, 1)]; hood(-1.9, 2.55, .40, .56, .52, .24, .16, (1.35, .55, -.2, -1.0), m, 2.3, (1.0, -.95)); machine_gun((0, -1.55, .92), (0, -1, .28), 1.5) if fine() else None; [cyl((x, 4.2, .02 - abs(x) * .2), (x, 4.78, .02 - abs(x) * .2), .022, 'gun', n=10) for x in (-.18, -.06, .06, .18)]
    tail(m, Wing(2.35, taper(2.35, 1.25, 1.05, -5.35, -5.45, .06), lambda s: .34, (.10, .09), .02), Wing(1.35, taper(1.35, 1.15, .75, -5.35, -5.62, .35), lambda s: -.12, (.09, .07), 0, True), (-2.38, 2.38)); insignia(-3.0, .14, .32, F); insignia(-.35, 0, .62, wing=W, s=5.6); letters('G9', -1.85, .10, .46, F); letters('D', -4.0, .16, .42, F); aerial((0, -1.9, 1.05), (0, -5.6, .55)); return dict(gear=(2.25, .95, -.7, .42, .24), tail=(-6.3, .12, .16), prop=1.62, hub=(2.95, -.26))
def close_support(m, T):
    F = fuselage([(3.55, .34, .36, -.02), (3.1, .44, .58, -.10, 2.6), (2.4, .47, .70, -.12, 2.8), (1.4, .50, .74, -.06, 2.6), (.3, .52, .76, 0, 2.4), (-1.0, .50, .72, .04, 2.3), (-2.4, .40, .56, .08), (-4.0, .26, .40, .13), (-5.6, .14, .27, .17), (-6.6, .05, .14, .20)], m)
    W = Wing(6.95, taper(6.95, 2.75, 1.55, .85, .30, .05), lambda s: -.52 - .42 * min(s, 2.15) / 2.15 + max(0, s - 2.15) * .145, (.16, .10)); W.build(m); controls(W, 4.7, 6.6, .7, 4.6, .76); [W.line([(.9, 1.0), (2.1, 1.0)], .02, m)]; spinner((0, 3.62, -.02), .33, .62); blades((0, 3.80, -.02), 1.72, 3, T); inline_engine((0, 3.3, 0), .455, .5, 6, z=.08, pitch=.27, back=.35); turn((0, 2.6, -.72), (0, 3.42, -.52), [(0, .40), (.6, .38), (1, .32), (1, .27), (.5, .27)], m, 32)
    hood(-2.05, 1.45, .40, .62, .62, .26, .16, (.62, .02, -.75, -1.30), m, 2.5, (.45, -1.25)); machine_gun((0, -1.8, 1.05), (0, -1, .35), 1.6) if fine() else None; tail(m, Wing(2.5, taper(2.5, 1.25, 1.10, -5.05, -5.10, .05), lambda s: .42, (.10, .09), .02), Wing(1.75, taper(1.75, 1.75, 1.15, -4.75, -5.20, .14), lambda s: .22, (.09, .07), 0, True)); [tube([(s * .16, -5.7, .10), (s * 1.35, -5.6, .40)], .035, m, 10) for s in (-1, 1)]
    stores(.45, -1.20, 1.9, .23); [stores(.2, -1.02, 1.0, .11, x=s * 3.5) for s in (-1, 1)]; [stores(.2, -.98, 1.0, .11, x=s * 3.95) for s in (-1, 1)]; insignia(-3.05, .12, .33, F); insignia(-.28, 0, .60, wing=W, s=5.2); letters('T6', -2.05, .10, .46, F); letters('K', -4.0, .14, .42, F); cyl((0, -1.0, 1.2), (0, -1.12, 1.85), .025, m, n=10); aerial((0, -1.12, 1.84), (0, -5.7, 1.95)); return dict(gear=(2.15, .72, -.94, .40, .22), tail=(-5.9, .02, .16), prop=1.72, hub=(3.8, -.02), spat=True, fixed=True)
def bomber(m, T):
    F = fuselage([(4.15, .50, .58, -.02, 2.4), (3.6, .60, .74, .02, 2.8), (2.6, .66, .90, .06, 3.0), (1.0, .68, .96, .06, 3.2), (-1.5, .68, .92, .08, 3.2), (-3.5, .60, .78, .16, 2.8), (-5.5, .46, .58, .26, 2.5), (-7.4, .34, .44, .34), (-8.6, .28, .34, .38), (-9.0, .16, .2, .4)], m); W = Wing(10.2, taper(10.2, 3.45, 1.35, 1.05, .15, .06), lambda s: .38 + .14 * min(s, 3.0) / 3.0 * 1.6 - max(0, s - 3.0) * .012, (.16, .09)); W.build(m); controls(W, 6.0, 9.6, .8, 5.8)
    [nacelle(s * 2.95, 2.75, .30, .74, 5.6, m, 'radial', 1.92, 3, T) for s in (-1, 1)]; nose_glass(4.12, 1.35, .50, .58, -.02); hood(1.75, 3.75, .54, .72, .46, .36, .30, (3.1, 2.4), m, 2.8, (2.75,)); turret(.95 - 1.9, 1.0, .46); [machine_gun((s * .62, -3.6, .35), (s * .9, -.35, -.1), 1.6) for s in (-1, 1)] if fine() else None; turn((0, -9.0, .4), (0, -9.35, .4), [(0, .22), (.6, .18), (1, .02)], 'glass', 20); [machine_gun((s * .08, -9.2, .42), (0, -1, .1), 1.5) for s in (-1, 1)] if fine() else None
    tail(m, Wing(3.4, taper(3.4, 1.95, 1.65, -7.05, -7.15, .04), lambda s: .72, (.11, .09), .02), Wing(2.15, taper(2.15, 1.75, 1.35, -7.0, -7.2, .22), lambda s: -.05, (.10, .08), 0, True), (-3.42, 3.42)); windows((-2.6, -3.6), .30, F, .20, True); insignia(-5.0, .24, .42, F); insignia(-.75, 0, .80, wing=W, s=7.6); letters('327', -6.65, .32, .46, F); aerial((0, 1.6, 1.3), (0, -7.4, .95)); return dict(gear=(2.95, -.35, -.2, .58, .34), nose=(3.35, -.6, .38, .24), prop=1.92, hub=(2.85, .30))
def strategic(m, T):
    F = fuselage([(6.6, .56, .60, -.25, 2.2), (6.0, .74, .86, -.12, 2.4), (5.0, .84, 1.12, .0, 2.8), (3.0, .88, 1.24, .02, 3.2), (0, .90, 1.24, .02, 3.4), (-3.0, .88, 1.14, .10, 3.2), (-6.0, .74, .94, .26, 2.8), (-9.0, .56, .70, .44, 2.5), (-11.6, .42, .50, .58), (-12.6, .36, .42, .62), (-12.9, .3, .36, .63)], m); W = Wing(15.5, taper(15.5, 4.95, 1.75, 1.55, .55, .05), lambda s: -.15 + max(0, s - 3.0) * .105, (.18, .09)); W.build(m); controls(W, 9.2, 14.7, .95, 9.0)
    for s in (-1, 1): nacelle(s * 3.45, 4.35, -.28, .60, 6.6, m, 'inline', 1.98, 3, T); nacelle(s * 7.35, 3.75, .10, .58, 5.0, m, 'inline', 1.98, 3, T)
    nose_glass(6.58, .95, .55, .60, -.27, ribs=6); turret(5.9, .62, .50, 1, e=4); hood(3.0, 5.35, .62, .98, .62, .30, .22, (4.6, 3.9, 3.4), m, 2.7, (4.25,)); turret(-4.2, 1.12, .52); ball((0, -13.0, .66), .40, 'glass', 28, (.95, 1.1, 1.05)); [machine_gun((s * .16, -13.2, .66 + e), (0, -1, .06), 1.8) for s in (-1, 1) for e in (-.10, .08)] if fine() else None
    tail(m, Wing(4.9, taper(4.9, 2.35, 1.75, -10.2, -10.5, .05), lambda s: .86, (.11, .09), .02), Wing(3.5, taper(3.5, 1.9, 1.35, -10.15, -10.65, .30), lambda s: -.95, (.09, .07), 0, True), (-4.95, 4.95)); insignia(-6.6, .20, .68, F); insignia(-.95, 0, 1.25, wing=W, s=11.6); letters('KO', -4.95, .14, .95, F, 'white'); letters('W', -8.35, .32, .85, F); aerial((0, 2.6, 1.5), (0, -11.0, 1.0)); windows(np.linspace(1.6, -1.8, 5), .72, F, .10); return dict(gear=(3.45, 1.55, -.55, .84, .52), tail=(-11.4, .12, .30), prop=1.98, hub=(4.55, -.26))
def naval(m, T):
    F = fuselage([(2.95, .66, .68, .0), (2.2, .72, .80, -.04, 2.3), (1.2, .70, .92, -.08, 2.4), (0, .66, .98, -.08, 2.4), (-1.4, .60, .96, -.04, 2.3), (-2.8, .48, .76, .08), (-4.4, .32, .50, .22), (-6.0, .18, .32, .32), (-7.0, .06, .16, .38)], m); W = Wing(7.9, taper(7.9, 3.05, 1.45, .95, .20, .04, bow=.2), lambda s: -.40 + max(0, s - 1.6) * .115, (.15, .09)); W.build(m); controls(W, 5.2, 7.5, .9, 5.1)
    radial((0, 3.75, .0), .72, .95, m); blades((0, 3.90, 0), 1.95, 3, T); spinner((0, 3.90, 0), .13, .30, 'metal'); hood(-2.35, 1.55, .44, .72, .66, .22, .10, (.75, .0, -.7, -1.45), m, 2.5, (.55, -.85)); turret(-2.35, .82, .50, -1); body([(-2.6, .40, .30, .62), (-3.4, .34, .28, .55), (-4.4, .2, .16, .50)], m, 24)
    tail(m, Wing(3.15, taper(3.15, 1.70, 1.05, -5.35, -5.85, .06, bow=.2), lambda s: .52, (.10, .08), .02), Wing(2.05, taper(2.05, 2.05, 1.10, -4.95, -5.75, .07, bow=.2), lambda s: .40, (.10, .07), 0, True)); stores(-.2, -1.22, 4.2, .28, 'torpedo'); insignia(-4.0, .16, .36, F); insignia(-.55, 0, .70, wing=W, s=5.5); letters('46', 2.45, .1, .34, F); letters('46', -5.1, .27, .30, F); cyl((0, -.35, 1.35), (0, -.45, 2.0), .025, m, n=10); aerial((0, -.45, 2.0), (0, -6.0, 2.3)); return dict(gear=(1.65, .75, -.45, .42, .25), tail=(-6.0, .10, .17), prop=1.95, hub=(3.9, 0))
def naval_medium(m, T):
    F = fuselage([(5.9, .52, .58, .0), (5.2, .74, .86, .02), (4.0, .92, 1.08, .04), (2.0, 1.02, 1.22, .02), (0, 1.02, 1.24, .02), (-2.5, .96, 1.14, .06), (-5.0, .80, .92, .14), (-7.5, .58, .68, .24), (-9.4, .44, .50, .30), (-9.9, .40, .46, .31)], m); W = Wing(12.4, taper(12.4, 4.1, 1.35, 1.45, .15, .07), lambda s: .12 + max(0, s - 1.6) * .085, (.17, .09)); W.build(m); controls(W, 7.6, 11.8, 1.0, 7.4)
    [nacelle(s * 3.15, 3.35, .15, .80, 6.4, m, 'radial', 1.85, 4, T) for s in (-1, 1)]; nose_glass(5.88, 1.15, .52, .58, .0); hood(2.7, 5.15, .62, .88, .50, .34, .26, (4.4, 3.7, 3.2), m, 2.7, (4.0,)); turret(-2.6, 1.12, .50); nose_g = lambda: nose_glass(9.88, .9, .40, .46, .31, ribs=6); moved(nose_g, (0, 0, 0), rot(0, 0, 180)); tail(m, Wing(4.4, taper(4.4, 2.5, 1.15, -7.4, -8.35, .08), lambda s: .50, (.11, .08), .02), Wing(2.95, taper(2.95, 3.0, 1.25, -6.9, -8.45, .14), lambda s: .50, (.10, .07), 0, True))
    stores(.5, -1.52, 5.2, .24, 'torpedo'); windows((-4.4,), .20, F, .34); windows(np.linspace(3.0, -1.5, 4), .45, F, .14); insignia(-5.7, .16, .52, F); insignia(-.95, 0, 1.0, wing=W, s=9.3); letters('361', 0 - 8.05, 1.85 - 1.6, .40, F); aerial((0, 2.4, 1.5), (0, -8.6, 3.1)); return dict(gear=(3.15, .85, -.3, .66, .42), tail=(-8.8, .0, .22), prop=1.85, hub=(3.45, .15))
def liner(m, T, k=1.0, four=False):
    """Transport: round cabin with windows, cockpit let into the nose."""
    F = fuselage([(6.35 * k, .05, .06, -.30), (6.15 * k, .38, .40, -.28), (5.6 * k, .74, .78, -.18), (4.7 * k, 1.02, 1.10, -.05), (3.2 * k, 1.19, 1.26, .02), (0, 1.22, 1.28, .02), (-3.2 * k, 1.20, 1.25, .03), (-5.8 * k, .96, 1.02, .16), (-8.6 * k, .62, .68, .36), (-10.8 * k, .32, .40, .50), (-12.2 * k, .06, .14, .58)], m)
    if fine():
        # windscreen in two panes with a post, side panes, all pressed into the curve of the nose
        for s in (-1, 1):
            for a, b, z0, z1 in ((.06, .56, .50, .84), (.62, .93, .46, .80)):
                P = []
                for u in np.linspace(a, b, 7):
                    for v in np.linspace(z0, z1, 5):
                        ys = np.linspace(3.2 * k, 6.2 * k, 200); hit = [y for y in ys if F(y, v) >= u]; P.append((s * (u + .012 * u), (hit[-1] if hit else 3.2 * k) + .018, v + .012))
                kit.mesh('pane', P, [], [(i * 5 + j, i * 5 + j + 1, i * 5 + j + 6, i * 5 + j + 5) for i in range(6) for j in range(4)], M('glass'), True)
        ball((0, 3.4 * k, 1.28), .22, 'glass', 24, (1, 1.2, .8)); [cyl((0, 2.4 * k, 1.28), (0, 2.35 * k, 1.75), .02, m, n=10)]
    windows(np.linspace(2.9 * k, -3.6 * k, 7 if not four else 10), .28, F, .17, True)
    if fine(): [box((s * (F(-4.9 * k, .05) - .004), -4.9 * k, .02), (.012, 1.35, 1.35), 'dark', .10) for s in (1,)]; [box((s * (F(-4.9 * k, .05) + .004), -4.9 * k, .02), (.012, 1.30, 1.30), m, .10, rot(0, 0, -4)) for s in (1,)]
    return F
def transport(m, T):
    F = liner(m, T); W = Wing(14.4, lambda s: (1.55, 4.2) if s < 3.6 else taper(14.4, 4.2, 1.25, 1.55, -.95, .06, 3.6)(s), lambda s: -.92 + max(0, s - 3.6) * .095, (.15, .08)); W.build(m); controls(W, 8.4, 13.6, 1.2, 8.2, .78); [nacelle(s * 2.85, 3.95, -.62, .70, 5.4, m, 'radial', 1.75, 3, T) for s in (-1, 1)]
    tail(m, Wing(4.05, taper(4.05, 2.4, 1.15, -9.35, -10.45, .09), lambda s: .62, (.11, .08), .02), Wing(3.25, taper(3.25, 3.35, 1.35, -8.55, -10.55, .16), lambda s: .62, (.10, .07), 0, True)); insignia(-6.7, .20, .50, F); insignia(-1.2, 0, 1.0, wing=W, s=9.8); letters('W7', 3.95, -.28, .85, F); aerial((0, 2.35, 1.72), (0, -10.6, 3.6)); return dict(gear=(2.85, .75, -.9, .58, .38), tail=(-10.6, .15, .20), prop=1.75, hub=(4.05, -.62), nodoor=True)
def large_transport(m, T):
    F = liner(m, T, 1.18, True); W = Wing(17.9, taper(17.9, 5.0, 1.45, 1.95, .10, .05), lambda s: -.80 + max(0, s - 1.4) * .115, (.16, .08)); W.build(m); controls(W, 11.0, 17.0, 1.3, 10.8, .78); [(nacelle(s * 3.75, 4.2, -.62, .68, 5.2, m, 'radial', 1.90, 3, T), nacelle(s * 7.75, 3.75, -.16, .66, 4.6, m, 'radial', 1.90, 3, T)) for s in (-1, 1)]
    tail(m, Wing(5.6, taper(5.6, 2.9, 1.4, -10.9, -11.9, .09), lambda s: .72, (.11, .08), .02), Wing(4.3, taper(4.3, 3.9, 1.6, -10.2, -12.4, .13), lambda s: .72, (.10, .07), 0, True)); insignia(-7.9, .22, .52, F); insignia(-1.2, 0, 1.15, wing=W, s=12.6); letters('27', 4.55, -.30, .85, F); return dict(gear=(3.75, -.70, -.8, .60, .36), nose=(5.35, -.9, .46, .28), prop=1.90, hub=(4.3, -.62), twin=True, nodoor=True)
def recon(m, T):
    F = fuselage([(2.35, .58, .60, -.05), (1.7, .56, .66, -.06, 2.6), (.6, .52, .82, .04, 3.2), (-.6, .50, .86, .06, 3.2), (-1.8, .40, .62, .02, 2.8), (-3.6, .26, .40, .05, 2.4), (-5.2, .15, .27, .10), (-6.2, .05, .14, .14)], m); W = Wing(7.6, lambda s: (.72 + .10 * min(s, 3.4), 1.45 + .52 * min(s, 3.4) / 3.4) if s < 3.4 else taper(7.6, 1.97, 1.15, 1.06, .52, .06, 3.4)(s), lambda s: 1.12 + max(0, s - .4) * .035, (.12, .08), .30); W.build(m); controls(W, 4.4, 7.1, .5, 4.3); radial((0, 3.05, -.03), .64, .85, m); blades((0, 3.22, -.03), 1.60, 3, T); spinner((0, 3.22, -.03), .17, .34, 'paint2')
    hood(-1.75, 1.55, .47, .68, .55, .24, .30, (.80, .10, -.65), m, 3.4, (.55, -.85)); machine_gun((0, -1.55, 1.05), (0, -1, .3), 1.4) if fine() else None; tail(m, Wing(1.95, taper(1.95, 1.35, .95, -4.75, -5.05, .10), lambda s: .22, (.10, .08), .02), Wing(1.62, taper(1.62, 1.65, .85, -4.75, -5.45, .28), lambda s: .15, (.09, .07), 0, True))
    [(tube([(s * 1.02, .95, -.78), (s * 3.35, .62, 1.16)], .042, m, 10), tube([(s * 1.02, .70, -.78), (s * 3.35, -.35, 1.14)], .036, m, 10), tube([(s * .40, .85, -.60), (s * 1.05, .85, -.80)], .10, m, 14)) for s in (-1, 1)]; insignia(-2.75, .02, .32, F); insignia(-.05, 0, .55, wing=W, s=5.5); letters('AR', -3.65, .06, .36, F); return dict(gear=(1.05, .85, -.80, .37, .24), tail=(-5.6, -.05, .15), prop=1.60, hub=(3.22, -.03), spat=True, fixed=True)
def long_scout(m, T):
    """Flying boat: deep hull with a step, wing on top, floats under the tips."""
    F = fuselage([(8.9, .10, .30, .35), (8.6, .60, .95, .10, 2.4), (7.6, 1.05, 1.60, -.15, 2.6), (5.4, 1.32, 2.05, -.28, 2.9), (2.0, 1.40, 2.22, -.30, 3.0), (-1.0, 1.34, 2.10, -.14, 3.0), (-4.5, 1.02, 1.55, .45, 2.8), (-8.0, .72, 1.08, .98, 2.5), (-11.0, .46, .72, 1.36), (-13.2, .30, .44, 1.60), (-14.0, .18, .26, 1.66)], m)
    # planing bottom: keel, chine and the step under the wing
    for a, b in (((9.0, .02, -.35), (-.9, 1.20, -2.45)),): loft([[(0, y, -.42 - 2.18 * k ** .55), (w, y, -.42 - 1.62 * k ** .6), (w * .99, y, -.42 - 1.50 * k ** .6), (0, y, .1 - 1.3 * k), (-w * .99, y, -.42 - 1.50 * k ** .6), (-w, y, -.42 - 1.62 * k ** .6)] for y, w, k in ((8.95, .05, .05), (8.3, .60, .36), (7.0, 1.02, .72), (5.0, 1.28, .92), (2.0, 1.36, 1.0), (-.9, 1.32, 1.0))], m, .01, smooth=30)
    W = Wing(16.6, taper(16.6, 5.2, 1.65, 1.75, .35, .06), lambda s: 1.72 + max(0, s - 1.2) * .035, (.16, .09)); W.build(m); controls(W, 10.2, 15.8, 1.4, 10.0); [(nacelle(s * 3.55, 3.55, 1.85, .70, 4.6, m, 'radial', 1.90, 3, T), nacelle(s * 7.55, 3.15, 2.02, .68, 4.2, m, 'radial', 1.90, 3, T)) for s in (-1, 1)]; hood(4.1, 7.0, .88, 1.38, .62, .32, .30, (6.2, 5.5, 4.8), m, 2.8, (5.7,)); turret(8.25, .82, .46, 1, e=3); turret(-3.2, 1.95, .52); ball((0, -14.1, 1.72), .40, 'glass', 28, (.95, 1.15, 1.05)); [machine_gun((s * .15, -14.35, 1.72), (0, -1, .05), 1.8) for s in (-1, 1)] if fine() else None
    tail(m, Wing(5.4, taper(5.4, 2.9, 1.3, -10.9, -11.95, .09), lambda s: 1.95, (.11, .08), .02), Wing(4.6, taper(4.6, 3.5, 1.7, -10.1, -11.75, .14), lambda s: 1.75, (.10, .07), 0, True)); [(moved(lambda: fuselage([(2.2, .04, .10, -1.05), (1.7, .28, .34, -1.12), (.4, .42, .46, -1.16, 2.6), (-1.0, .32, .36, -1.06), (-2.2, .04, .08, -.92)], m), (s * 12.4, 0, 0)), [tube([(s * 12.4, y, -.8), (s * 12.4, y * .7, 2.05)], .07, m, 10) for y in (.9, -.7)], [aerial((s * 12.4, .7, -.7), (s * 13.6, .2, 2.1))]) for s in (-1, 1)]; windows(np.linspace(5.2, -3.4, 7), .35, F, .17); windows(np.linspace(4.6, .5, 4), -.75, F, .15); insignia(-5.7, .62, .66, F); insignia(-1.05, 0, 1.2, wing=W, s=12.4); letters('T', -7.2, .85, .95, F); letters('C', -4.35, .5, .95, F); return dict()
PL = dict(fighter=fighter, heavy_fighter=heavy_fighter, close_support=close_support, bomber=bomber, strategic=strategic, naval=naval, naval_medium=naval_medium, transport=transport, large_transport=large_transport, recon=recon, long_scout=long_scout)
def plane(kind='fighter', ground=True, paint='paint', belly='skyb'):
    """On the ground it stands on its wheels, tail down if it is one of those; in the air the screws turn and the wheels are away."""
    out = []
    def build():
        m = skin(); d = PL[kind](m, not ground); out.append(d)
        if 'gear' not in d or not (ground or d.get('fixed')): return
        x, y, z, r, w = d['gear']; g = min(d['hub'][1] - d['prop'] - .20, z - r * 2 - .30) if not d.get('fixed') else z - 1.12 if kind == 'close_support' else -1.75; d['g'] = g
        for s in (-1, 1):
            wheel_leg(s * x, y, z, g, r, w, m, not d.get('fixed') and not d.get('nodoor'), d.get('twin', False))
            if d.get('spat'): moved(lambda: fuselage([(y + r * 1.32, w * .30, r * .40, g + r * 1.05), (y + r * .9, w * .85, r * .88, g + r * 1.25), (y, w * 1.05, r * 1.02, g + r * 1.42), (y - r * 1.1, w * .8, r * .80, g + r * 1.35), (y - r * 2.1, w * .3, r * .34, g + r * 1.2), (y - r * 2.5, .02, .05, g + r * 1.15)], m), (s * x, 0, 0)); tube([(s * x, y + .02, g + r * 2.1), (s * x, y + .06, z + .10)], [.17, .15], m, 20) if kind == 'close_support' else None
        if 'nose' in d: q = d['nose']; wheel_leg(0, q[0], q[1], g, q[2], q[3], m, False)
        elif 'tail' in d: q = d['tail']; q_ = q[1] - .42 - q[2] * .6; d['q'] = (q[0], q_); wheel_leg(.001, q[0], q[1] + .2, q_ - q[2], q[2], q[2] * .55, m, False)
    old = set(objects()); build(); d = out[0]
    if ground and 'q' in d:
        y0, z0 = d['gear'][1], d['g']; y1, z1 = d['q'][0], d['q'][1] - d['tail'][2]; a = math.degrees(math.atan2(z1 - z0, y0 - y1)); from mathutils import Matrix; R = Matrix(rot(a).tolist()).to_4x4(); bpy.context.view_layer.update()
        for o in objects():
            if o not in old: o.matrix_world = R @ o.matrix_world
