"""Buildings and works in metres: walls with real openings, bonded brick, laid tiles, steelwork, cranes, furnaces. Each follows a photographed
building of its kind (docs/REFERENCES.md). Fronts look to +Y."""
import math, numpy as np, bpy
import kit, solid, nature as N, machines as mc, troops as tr
from solid import box, cyl, ball, turn, tube, loft, plan, side, moved, stamp, M
from nature import material, rods, place, scatter, once
from field import rot, noise, curve
A = np.array
# ------------------------------------------------------------------ surfaces laid in courses
def lay(g, R=None):
    """Coordinates on the wall: along the course and up the slope. R: round the axis of a tower of this radius."""
    c = g.new('TexCoord'); co = c.outputs['Object']
    if R: q = g.xyz(co); return co, g.math('MULTIPLY', g.math('ARCTAN2', q[0], q[1]), R), q[2]
    n = c.outputs['Normal']; t = g.vec('NORMALIZE', g.vec('CROSS_PRODUCT', (0.0, 0.0, 1.0), n)); return co, g.vec('DOT_PRODUCT', co, t), g.vec('DOT_PRODUCT', co, g.vec('CROSS_PRODUCT', n, t))
def weather(g, co, u, v, c, much=1.0, ao=.8):
    """Rain streaks, soot in corners, damp at the foot."""
    st = g.noise(g.join(g.math('MULTIPLY', u, 1.5), g.math('MULTIPLY', v, .10)), 1.0, 6, .65); c = g.mix(g.ramp(st, .50, .74, 0, .55 * much), c, g.mix(1.0, c, (.42, .39, .35), 'MULTIPLY')); big = g.noise(co, .16, 6, .6); c = g.mix(g.ramp(big, .3, .7), g.mix(1.0, c, (.80, .78, .76), 'MULTIPLY'), g.mix(1.0, c, (1.14, 1.12, 1.08), 'MULTIPLY')); a = g.new('AmbientOcclusion'); a.samples = 6; a.inputs['Distance'].default_value = ao; c = g.mix(g.ramp(a.outputs['AO'], .45, .95, .65 * much, 0), c, g.mix(1.0, c, (.25, .22, .19), 'MULTIPLY')); z = g.xyz(co)[2]; return g.mix(g.math('MULTIPLY', g.ramp(z, .1, 1.6, .55 * much, 0), g.ramp(g.noise(co, 1.1, 6, .7), .35, .6)), c, (.055, .048, .036))
def coursed(name, c1, c2, mortar, w, h, gap=.012, rough=.9, much=1.0, R=None, offs=.5, strength=.5, spec=.2):
    def f(g):
        co, u, v = lay(g, R); b = g.new('TexBrick', offset=offs); g.K.new(g.join(u, v), b.inputs['Vector']); I = b.inputs; I['Scale'].default_value = 1; I['Brick Width'].default_value = w; I['Row Height'].default_value = h; I['Mortar Size'].default_value = gap; I['Mortar Smooth'].default_value = .2; g.set(I['Color1'], c1); g.set(I['Color2'], c2); g.set(I['Mortar'], mortar); fine = g.noise(co, 9, 6, .7); c = g.mix(.35, b.outputs[0], g.mix(fine, (.6, .6, .6), (1.4, 1.4, 1.4)), 'MULTIPLY'); c = weather(g, co, u, v, c, much); g.out(c, rough, g.bump(g.math('ADD', g.math('MULTIPLY', b.outputs['Fac'], -1.0), g.math('MULTIPLY', fine, .5)), strength, .02), spec)
    return material(name, f)
def render_(name, col, much=1.0, R=None, rough=.92):
    def f(g): co, u, v = lay(g, R); n = g.noise(co, 1.6, 8, .7); c = g.mix(g.ramp(n, .35, .65), tuple(A(col) * .86), tuple(np.clip(A(col) * 1.08, 0, 1))); g.out(weather(g, co, u, v, c, much), rough, g.bump(g.noise(co, 22, 5, .6), .25, .01), .2)
    return material(name, f)
def roofing(name, c1, c2, w=.24, h=.34, wave=.5, rough=.85, step=1.0, moss=.5, metal=0.0, spec=.25):
    """Tiles, slates or sheet: every piece has its own shade, the rows overlap."""
    def f(g):
        co, u, v = lay(g); b = g.new('TexBrick', offset=0.0 if wave else .5); g.K.new(g.join(u, v), b.inputs['Vector']); I = b.inputs; I['Scale'].default_value = 1; I['Brick Width'].default_value = w; I['Row Height'].default_value = h; I['Mortar Size'].default_value = .006; g.set(I['Color1'], c1); g.set(I['Color2'], c2); g.set(I['Mortar'], tuple(A(c1) * .25)); r = g.math('SUBTRACT', 1.0, g.math('FRACT', g.math('DIVIDE', v, h))); s = g.math('ABSOLUTE', g.math('SINE', g.math('MULTIPLY', u, math.pi / w))); H = g.math('ADD', g.math('MULTIPLY', r, step), g.math('MULTIPLY', s, wave)); c = g.mix(g.ramp(r, .0, .25, .55, 0) if step else 0.0, b.outputs[0], g.mix(1.0, b.outputs[0], (.3, .3, .3), 'MULTIPLY')); c = g.mix(g.ramp(g.noise(co, .9, 8, .7), .52, .72, 0, moss), c, (.050, .052, .030)); c = weather(g, co, u, v, c, .8); g.out(c, rough, g.bump(H, .8, .05), spec, metal)
    return material(name, f)
MATS = dict(
 brick=lambda: coursed('brickw', (.26, .088, .050), (.17, .055, .034), (.25, .225, .19), .25, .083), brown=lambda: coursed('brownw', (.175, .085, .052), (.110, .055, .038), (.20, .18, .155), .25, .083), yellow=lambda: coursed('yelloww', (.34, .235, .115), (.27, .175, .085), (.27, .25, .21), .25, .083), stone=lambda: coursed('stonew', (.34, .31, .255), (.27, .245, .20), (.17, .155, .13), .72, .34, .014, much=.9), rubble=lambda: coursed('rubblew', (.23, .205, .165), (.15, .135, .11), (.26, .24, .20), .34, .19, .022),
 white=lambda: render_('whitew', (.60, .575, .52)), cream=lambda: render_('creamw', (.53, .43, .275)), ochre=lambda: render_('ochrew', (.47, .33, .165)), grey=lambda: render_('greyw', (.33, .32, .30)), rose=lambda: render_('rosew', (.45, .27, .20)), trim=lambda: render_('trimw', (.47, .44, .38), .7),
 concrete=lambda: coursed('concretew', (.27, .26, .235), (.235, .225, .205), (.17, .165, .15), 3.6, .20, .008, much=1.5, strength=.35), board=lambda: coursed('boardw', (.150, .098, .058), (.105, .070, .044), (.025, .018, .012), .17, 6.0, .010, offs=0, much=.8), tarred=lambda: coursed('tarredw', (.036, .031, .027), (.024, .021, .019), (.008, .007, .006), .17, 6.0, .010, offs=0, much=.7), green=lambda: coursed('greenw', (.075, .092, .048), (.060, .075, .040), (.02, .025, .013), .17, 6.0, .010, offs=0, much=.9), paving=lambda: N.earth('paving', (.150, .142, .128), (.115, .108, .098), bump=.25),
 tile=lambda: roofing('tiler', (.185, .072, .045), (.120, .050, .034)), oldtile=lambda: roofing('oldtiler', (.150, .070, .046), (.092, .050, .036), moss=.8), slates=lambda: roofing('slater', (.092, .098, .108), (.060, .064, .073), .28, .22, 0, .55, moss=.3, spec=.4), sheet=lambda: roofing('sheetr', (.20, .20, .195), (.17, .17, .168), .16, 2.6, 1.6, .55, .15, .25, .2), rusty=lambda: roofing('rustyr', (.150, .068, .038), (.100, .052, .034), .16, 2.6, 1.6, .85, .15, .2), greensheet=lambda: roofing('gsheetr', (.080, .098, .055), (.065, .080, .045), .16, 2.6, 1.6, .8, .15, .3), copper=lambda: roofing('copperr', (.16, .30, .235), (.12, .24, .19), .55, 3.0, 0, .7, .1, 0, .1), felt=lambda: roofing('feltr', (.050, .048, .045), (.040, .038, .036), 1.0, 8.0, 0, .95, 0, .3))
def W(n): return MATS[n]() if isinstance(n, str) and n in MATS else M(n) if isinstance(n, str) else n
def pane():
    def f(g): r = g.new('ObjectInfo').outputs['Random']; z = g.new('TexCoord').outputs['Generated']; cur = g.math('MULTIPLY', g.ramp(r, .60, .62), g.ramp(g.math('ABSOLUTE', g.math('SUBTRACT', g.xyz(z)[0], .5)), .16, .22)); c = g.mix(cur, g.mix(r, (.010, .013, .015), (.030, .034, .036)), (.22, .20, .165)); co = g.new('TexCoord').outputs['Object']; b = g.out(c, .06, g.bump(g.noise(co, 1.3, 2, .5), .05, .05), .9)
    return material('panew', f)

# ------------------------------------------------------------------ walls and openings
FRAMES = dict(cottage='#cfc8b6', works='#2f3a33', town='#d8d2c2', brown='#3b2a1c')
def window(w, h, kind='town', sill=True, head=None):
    """Joinery set back in the wall; X along the wall, +Y outwards, origin at the lower left corner of the opening."""
    def f():
        fr = FRAMES.get(kind, FRAMES['town']); m = kit.mat('joinery' + kind, fr, .6); y = -.16; t = .07 if kind != 'works' else .045
        kit.mesh('glass', A([[0, y - .02, 0], [w, y - .02, 0], [w, y - .02, h], [0, y - .02, h]]), [], [(0, 1, 2, 3)], pane(), False); [box((x, y, h / 2), (t, .07, h), m, 0) for x in (t / 2, w - t / 2)]; [box((w / 2, y, z), (w, .07, t), m, 0) for z in (t / 2, h - t / 2)]
        if kind == 'works': nx, nz = max(2, round(w / .55)), max(2, round(h / .5)); [box((w * i / nx, y, h / 2), (.035, .05, h), m, 0) for i in range(1, nx)]; [box((w / 2, y, h * i / nz), (w, .05, .035), m, 0) for i in range(1, nz)]
        else: [box((w * i / max(1, round(w / .6)), y + .01, h / 2), (.075, .07, h), m, 0) for i in range(1, max(1, round(w / .6)))]; box((w / 2, y + .015, h * .70), (w, .08, .08), m, 0); box((w / 2, y, h * .35), (w, .05, .035), m, 0)
        if sill: box((w / 2, .05, -.05), (w + .24, .26, .10), W('trim'), .01)
        if head: box((w / 2, .012, h + .14), (w + .34, .07, .28), W(head), .01)
    return once(f'win{w:.2f}{h:.2f}{kind}{sill}{head}', lambda: bpy.data.objects.new('t', stamp(f)))
def facade(a, b, z0, z1, op, m, kind='town', sill=True, head=None, t=.24):
    """Wall from a to b (outside on the right) with openings (u, v, w, h[, kind]); kind None leaves a hole, 'door' hangs a door."""
    a, b = A(a, float), A(b, float); L = np.linalg.norm(b - a); e = (b - a) / L; n = A([e[1], -e[0]]); us = sorted({0.0, L, *[round(x, 4) for o in op for x in (o[0], o[0] + o[2])]}); vs = sorted({0.0, z1 - z0, *[round(x, 4) for o in op for x in (o[1], o[1] + o[3])]}); V, Q = [], []; P = lambda u, v, d=0.0: (*(a + e * u - n * d), z0 + v)
    def quad(*p): Q.append(range(len(V), len(V) + 4)); V.extend(p)
    for u0, u1 in zip(us, us[1:]):
        for v0, v1 in zip(vs, vs[1:]):
            c = ((u0 + u1) / 2, (v0 + v1) / 2)
            if not any(o[0] < c[0] < o[0] + o[2] and o[1] < c[1] < o[1] + o[3] for o in op): quad(P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1))
    for o in op: u0, v0, u1, v1 = o[0], o[1], o[0] + o[2], o[1] + o[3]; quad(P(u0, v0), P(u0, v1), P(u0, v1, t), P(u0, v0, t)); quad(P(u1, v0, t), P(u1, v1, t), P(u1, v1), P(u1, v0)); quad(P(u0, v1), P(u1, v1), P(u1, v1, t), P(u0, v1, t)); quad(P(u0, v0, t), P(u1, v0, t), P(u1, v0), P(u0, v0))
    kit.mesh('wall', A(V), [], [tuple(q) for q in Q], W(m), False); R = np.c_[[*(-e), 0], [*n, 0], [0, 0, 1]]
    for o in op:
        k = o[4] if len(o) > 4 else kind
        if k is None: continue
        me = door(o[2], o[3]) if k == 'door' else window(o[2], o[3], k, sill, head); solid.put(me, P(o[0] + o[2], o[1]), R)
def door(w, h, col='#3a2c20'):
    def f(): m = coursed('doorw' + col, tuple(kit.lin(col)), tuple(A(kit.lin(col)) * .8), (.01, .008, .006), .16, 6.0, .010, offs=0, much=.5); y = -.18; kit.mesh('door', A([[0, y, 0], [w, y, 0], [w, y, h], [0, y, h]]), [], [(0, 1, 2, 3)], m, False); [box((x, y + .02, h / 2), (.1, .08, h), m, 0) for x in (.05, w - .05, w / 2)]; [box((w / 2, y + .02, z), (w, .08, .1), m, 0) for z in (.05, h - .05, h * .5)]
    return once(f'door{w}{h}{col}', lambda: bpy.data.objects.new('t', stamp(f)))
def block(x0, y0, x1, y1, z0, z1, m, rows=((1.0, 1.6),), bay=3.0, ww=1.2, kind='town', head=None, plinth=.6, cornice=.35, doors=(), sill=True, sides='ybxa', trim='trim', edge=.9):
    """Body of a building. rows: (sill height, window height) from z0. doors: (side, position 0..1, width, height). Sides: y front, b back, x right, a left."""
    C = dict(b=((x0, y0), (x1, y0)), x=((x1, y0), (x1, y1)), y=((x1, y1), (x0, y1)), a=((x0, y1), (x0, y0)))
    for k, (a, b) in C.items():
        L = math.dist(a, b); n = max(1, int((L - 2 * edge + (bay - ww)) / bay)) if k in sides else 0; s = (L - 2 * edge - n * ww) / max(1, n); D = [(d[1] * L - d[2] / 2, .02, d[2], d[3], d[4] if len(d) > 4 else 'door') for d in doors if d[0] == k]; op = [(edge + s / 2 + i * (ww + s), v, ww, h) for i in range(n) for v, h in rows]; op = [o for o in op if not any(o[0] < d[0] + d[2] + .15 and d[0] < o[0] + o[2] + .15 and o[1] < d[1] + d[3] + .1 for d in D)]; facade(a, b, z0, z1, op + D, m, kind, sill, head)
    if plinth: [box((*c, z0 + plinth / 2), s, W('rubble' if m not in ('concrete', 'board', 'green') else 'concrete'), .02) for c, s in ((((x0 + x1) / 2, y0 - .02), (x1 - x0 + .12, .12, plinth)), (((x0 + x1) / 2, y1 + .02), (x1 - x0 + .12, .12, plinth)) if not any(d[0] == 'y' for d in doors) else (((x0 + x1) / 2, y1 - .1), (.1, .1, .1)), ((x0 - .02, (y0 + y1) / 2), (.12, y1 - y0 + .12, plinth)), ((x1 + .02, (y0 + y1) / 2), (.12, y1 - y0 + .12, plinth)))]
    if cornice: band(x0, y0, x1, y1, z1 - cornice, z1, .16, trim); band(x0, y0, x1, y1, z1 - .12, z1, .28, trim)
def band(x0, y0, x1, y1, z0, z1, out=.08, m='trim'): t = out; [box((*c, (z0 + z1) / 2), s, W(m), .01) for c, s in ((((x0 + x1) / 2, y0 - t / 2), (x1 - x0 + 2 * t, t, z1 - z0)), (((x0 + x1) / 2, y1 + t / 2), (x1 - x0 + 2 * t, t, z1 - z0)), ((x0 - t / 2, (y0 + y1) / 2), (t, y1 - y0, z1 - z0)), ((x1 + t / 2, (y0 + y1) / 2), (t, y1 - y0, z1 - z0)))]
def slab(p, m, t=.14):
    """Roof plane from four corners, thickness downwards."""
    p = A(p, float); n = np.cross(p[1] - p[0], p[3] - p[0]); n = n / np.linalg.norm(n) * (1 if n[2] > 0 else -1); return loft([p - n * t, p], W(m), 0, smooth=20)
def gable(x0, y0, x1, y1, z, rise, m='tile', wall='brick', axis='x', over=.45, gutter=True):
    if axis == 'y':
        c = A([(x0 + x1) / 2, (y0 + y1) / 2]); w, d = x1 - x0, y1 - y0; return moved(lambda: gable(-d / 2, -w / 2, d / 2, w / 2, z, rise, m, wall, 'x', over, gutter), (*c, 0), rot(0, 0, 90))
    ym = (y0 + y1) / 2; k = rise / ((y1 - y0) / 2); e = over * .7
    for s, y in ((-1, y0), (1, y1)): slab([(x0 - over, y + s * e, z - e * k), (x1 + over, y + s * e, z - e * k), (x1 + over, ym, z + rise), (x0 - over, ym, z + rise)][::s], m)
    for x, s in ((x0, -1), (x1, 1)): kit.mesh('gable', A([[x, y0, z], [x, y1, z], [x, ym, z + rise - .04]]), [(0, 1, 2)] if s > 0 else [(0, 2, 1)], None, W(wall), False)
    tube([(x0 - over, ym, z + rise + .02), (x1 + over, ym, z + rise + .02)], .11, W('felt') if m in ('sheet', 'felt', 'rusty', 'greensheet') else W(m), 8)
    if gutter: g = kit.mat('zinc', '#6f7371', .5, .5); [tube([(x0 - over, y + s * (e + .08), z - e * k - .06), (x1 + over, y + s * (e + .08), z - e * k - .06)], .075, g, 8) for s, y in ((-1, y0), (1, y1))]; [tube([(x, y + s * (e + .08), z - e * k - .1), (x, y + s * .08, z - e * k - .7), (x, y + s * .08, .1)], .05, g, 8) for s, y in ((-1, y0), (1, y1)) for x in (x0 + .25, x1 - .25)]
def hip(x0, y0, x1, y1, z, rise, m='tile', over=.5, flat=0.0):
    e = over; a, b, c, d = x0 - e, y0 - e, x1 + e, y1 + e; w = min(c - a, d - b) / 2 * (1 - flat); q = [(a + w, b + w), (c - w, b + w), (c - w, d - w), (a + w, d - w)]; p = [(a, b), (c, b), (c, d), (a, d)]
    for i in range(4): j = (i + 1) % 4; k = [(*p[i], z), (*p[j], z), (*q[j], z + rise), (*q[i], z + rise)]; kit.mesh('roof', A(k), [] if math.dist(q[i], q[j]) > .01 else [(0, 1, 2)], [(0, 1, 2, 3)] if math.dist(q[i], q[j]) > .01 else None, W(m), False); tube([(*p[i], z), (*q[i], z + rise)], .10, W(m), 8)
    tube([(*q[0], z + rise), (*q[2], z + rise)], .11, W(m), 8) if not flat else kit.mesh('top', A([(*k, z + rise) for k in q]), [], [(0, 1, 2, 3)], W('felt'), False); box(((a + c) / 2, (b + d) / 2, z - .06), (c - a, d - b, .12), W('trim'), 0)
def flatroof(x0, y0, x1, y1, z, m='trim', par=.7): kit.mesh('top', A([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]), [], [(0, 1, 2, 3)], W('felt'), False); [box((*c, z + par / 2), s, W(m), .02) for c, s in ((((x0 + x1) / 2, y0 + .15), (x1 - x0, .3, par)), (((x0 + x1) / 2, y1 - .15), (x1 - x0, .3, par)), ((x0 + .15, (y0 + y1) / 2), (.3, y1 - y0, par)), ((x1 - .15, (y0 + y1) / 2), (.3, y1 - y0, par)))]
def flue(x, y, z, h=1.6, m='brick', pots=2, w=.6): box((x, y, z + h / 2), (w * max(1, pots * .8), w, h), W(m), .02); box((x, y, z + h), (w * max(1, pots * .8) + .14, w + .14, .16), W('trim'), .02); [turn((x + (i - (pots - 1) / 2) * .42, y, z + h), (x + (i - (pots - 1) / 2) * .42, y, z + h + .55), [(0, .15), (.8, .12), (.85, .16), (1, .16), (1, .10)], 'brick', 12) for i in range(pots)]
def dormer(x, y, z, w=1.4, h=1.5, m='tile', wall='cream', s=1): moved(lambda: (facade((w / 2, 0), (-w / 2, 0), 0, h, [(.2, .15, w - .4, h - .3)], wall), [kit.mesh('ch', A([[q * w / 2, 0, 0], [q * w / 2, 0, h], [q * w / 2, -h * 1.2, h]]), [(0, 1, 2)], None, W(wall), False) for q in (-1, 1)], gable(-w / 2, -h * 1.4, w / 2, .05, h, w * .4, m, wall, 'y', .15, False)), (x, y, z), rot(0, 0, 0 if s > 0 else 180))
def stack(x, y, h, r=1.1, m='brick', smoke=0.0, seed=1, wind=.8):
    """Works chimney: battered brick shaft, corbelled head, iron bands, soot at the top."""
    c1, c2 = dict(brick=((.25, .090, .052), (.17, .058, .036)), brown=((.17, .085, .055), (.11, .056, .040)), yellow=((.33, .23, .12), (.26, .17, .085)), white=((.50, .47, .41), (.46, .43, .37)))[m]; mt = coursed(f'stack{m}{r:.2f}', c1, c2, (.23, .21, .18), .25, .083, R=r, much=1.3); o = turn((0, 0, 0), (0, 0, h), [(0, r * 1.35), (.05, r * 1.35), (.055, r * 1.18), (.92, r * .74), (.925, r * .80), (.94, r * .88), (.965, r * .88), (.97, r * .80), (1, r * .78), (1, r * .56), (.95, r * .55)], mt, 40, caps=False); o.location = (x, y, 0); [turn((x, y, h * t), (x, y, h * t + .12), [(0, r * (1.18 - .44 * (t - .055) / .865) + .03), (1, r * (1.18 - .44 * (t - .055) / .865) + .03)], 'rust', 40, caps=False) for t in (.3, .5, .7, .85)]
    kit.mesh('soot', A([[x + math.cos(a) * r * .6, y + math.sin(a) * r * .6, h * .985] for a in np.linspace(0, 6.283, 24, endpoint=False)]), [(0, i, i + 1) for i in range(1, 23)], None, M('black'), False); N.plume((x, y, h - r * .3), h * smoke, r * .75, wind, .24, seed) if smoke else None
def sawtooth(x0, y0, x1, y1, z, n, m, roof='slates', rise=2.6):
    """North-light roof: a steep glazed side and a long slated one in every bay."""
    w = (x1 - x0) / n
    for i in range(n):
        a = x0 + i * w; b, c = a + w, a + w * .30; [kit.mesh('tooth', A([[a, y, z], [b, y, z], [c, y, z + rise]]), [(0, 1, 2)] if s < 0 else [(0, 2, 1)], None, W(m), False) for y, s in ((y0, -1), (y1, 1))]; slab([(c, y0 - .2, z + rise), (b + .05, y0 - .2, z), (b + .05, y1 + .2, z), (c, y1 + .2, z + rise)], roof, .12); k = max(2, int((y1 - y0) / 1.2)); L = math.hypot(c - a, rise); q = A([(c - a), 0, rise]) / L; nm = A([-q[2], 0, q[0]]); g0 = A([a + .02, y0, z]); kit.mesh('light', A([g0 + nm * .02, g0 + [0, y1 - y0, 0] + nm * .02, g0 + [0, y1 - y0, 0] + q * L + nm * .02, g0 + q * L + nm * .02]), [], [(0, 3, 2, 1)], pane(), False); S = [(g0 + [0, j * (y1 - y0) / k, 0] + nm * .05, g0 + [0, j * (y1 - y0) / k, 0] + q * L + nm * .05, .035, .035) for j in range(k + 1)] + [(g0 + q * L * t + nm * .05, g0 + [0, y1 - y0, 0] + q * L * t + nm * .05, .04, .04) for t in (.02, .5, .98)]; rods(S, kit.mat('joineryworks', FRAMES['works'], .6), 4); [band_(p) for p in ()]; [tube([(a, y, z), (c, y, z + rise), (b, y, z)], .09, W('trim'), 6) for y in (y0 - .1, y1 + .1)]

# ------------------------------------------------------------------ steelwork
def steel(col='#4b4a44', name=None): return solid.surface(name or 'steel' + col, col) if (name or 'steel' + col) not in bpy.data.materials else bpy.data.materials[name or 'steel' + col]
def truss(a, b, w=1.0, n=8, r=.07, w2=None, up=(0, 0, 1)):
    """Four chords with diagonals, tapering from w to w2."""
    a, b = A(a, float), A(b, float); d = b - a; d /= np.linalg.norm(d); u = np.cross(d, up); u /= np.linalg.norm(u); v = np.cross(u, d); w2 = w if w2 is None else w2; c = lambda t, i: a + (b - a) * t + (u * ((-1, 1, 1, -1)[i]) + v * ((-1, -1, 1, 1)[i])) * (w + (w2 - w) * t) / 2; S = [(c(0, i), c(1, i), r, r) for i in range(4)]
    for k in range(n):
        t0, t1 = k / n, (k + 1) / n
        for i in range(4): j = (i + 1) % 4; S.append((c(t0, i if k % 2 else j), c(t1, j if k % 2 else i), r * .55, r * .55)); S.append((c(t1, i), c(t1, j), r * .5, r * .5))
    return S
def legs(p, top, h, w, wt, n=4, r=.12): x, y, z = p; return truss((x, y, z), (x, y, z + h), w, n, r, wt, (0, 1, 0))
def rail(pts, h=1.05, step=1.6, r=.025):
    S = []; P = [A(p, float) for p in pts]
    for a, b in zip(P, P[1:]): L = np.linalg.norm(b - a); n = max(1, int(L / step)); S += [(a + (b - a) * i / n, a + (b - a) * i / n + [0, 0, h], r, r) for i in range(n + 1)] + [(a + [0, 0, h * k], b + [0, 0, h * k], r, r) for k in (.5, 1)]
    return S
def deck_(x0, y0, x1, y1, z, m, railing=True): box(((x0 + x1) / 2, (y0 + y1) / 2, z - .08), (x1 - x0, y1 - y0, .16), m, 0); return rail([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), (x0, y0, z)]) if railing else []
def crane(x, y, yaw=0, reach=62, h=9.0, col='#6a6a52', load=True, jib=22.0):
    """Travelling dockside crane with a lattice jib, after the Stothert & Pitt pattern."""
    def f():
        m = steel(col); S = []; g = 4.2
        for a in (-1, 1):
            for b in (-1, 1): S.append((A([a * g / 2 * 1.15, b * g / 2 * 1.15, .5]), A([a * g / 2 * .7, b * g / 2 * .7, h - 1]), .20, .17)); box((a * g / 2 * 1.15, b * g / 2 * 1.15, .45), (.5, 1.3, .7), m, .04)
            for t0, t1 in ((.05, .5), (.5, .95)): c = lambda t, s: A([a * g / 2 * (1.15 - .45 * t), s * g / 2 * (1.15 - .45 * t), .5 + (h - 1.5) * t]); S += [(c(t0, -1), c(t1, 1), .07, .07), (c(t0, 1), c(t1, -1), .07, .07), (c(t1, -1), c(t1, 1), .09, .09)]; c2 = lambda t, s: A([s * g / 2 * (1.15 - .45 * t), a * g / 2 * (1.15 - .45 * t), .5 + (h - 1.5) * t]); S += [(c2(t0, -1), c2(t1, 1), .07, .07), (c2(t0, 1), c2(t1, -1), .07, .07), (c2(t1, -1), c2(t1, 1), .09, .09)]
        S += deck_(-2, -2, 2, 2, h - .8, m); turn((0, 0, h - .8), (0, 0, h - .2), [(0, 1.5), (1, 1.5)], 'gun', 32); facade((1.6, 2.0), (-1.6, 2.0), h - .2, h + 2.6, [(.35, .9, 2.5, 1.2, 'works')], m, sill=False); facade((1.6, -3.2), (1.6, 2.0), h - .2, h + 2.6, [(3.4, .9, 1.4, 1.2, 'works')], m, sill=False); facade((-1.6, 2.0), (-1.6, -3.2), h - .2, h + 2.6, [(.4, .9, 1.4, 1.2, 'works')], m, sill=False); facade((-1.6, -3.2), (1.6, -3.2), h - .2, h + 2.6, [], m); box((0, -.6, h + 2.66), (3.6, 5.6, .14), W('felt'), .02); box((0, -3.8, h + .9), (2.6, 1.2, 1.6), m, .05)
        e = math.radians(reach); p = A([0, 1.6, h + .6]); q = p + A([0, math.cos(e), math.sin(e)]) * jib; S += truss(p, q, 1.5, 16, .085, .5, (1, 0, 0)); t = A([0, -2.0, h + 7.0]); S += truss((0, -1.4, h + 2.6), t, 1.5, 5, .08, .5, (1, 0, 0)); S += [(t + [s * .2, 0, 0], q + [s * .2, 0, 0], .03, .03) for s in (-1, 1)] + [(t, A([0, -3.8, h + 1.8]), .05, .05)]; turn(q - [.3, 0, 0], q + [.3, 0, 0], [(0, .4), (.3, .3), (.7, .3), (1, .4)], 'gun', 20); H = q + [0, .35, 0]; k = 4.2; S.append((H, A([H[0], H[1], k + 1.2]), .03, .03)); rods(S, m, 6); ball((H[0], H[1], k + 1.1), .22, 'gun', 12, (1, 1, 1.5))
        if load: box((H[0], H[1], k - .7), (1.8, 1.8, 1.5), W('board'), .02); rods([(A([H[0], H[1], k + .9]), A([H[0] + a * .9, H[1] + b * .9, k + .05]), .02, .02) for a in (-1, 1) for b in (-1, 1)], 'gun', 4)
    moved(f, (x, y, 0), rot(0, 0, yaw))
def track_(y0, y1, x=0, z=0.0):
    """Permanent way: ballast, sleepers, flat-bottomed rails."""
    loft([[(x + a, y, z + b) for a, b in ((-2.0, -.05), (-1.35, .28), (1.35, .28), (2.0, -.05))] for y in np.linspace(y0, y1, 24)], N.earth('ballast', (.105, .095, .082), (.075, .066, .056), 2.2, bump=1.0), 0, False, False, 60); sl = once('sleeper', lambda: bpy.data.objects.new('t', stamp(lambda: box((0, 0, 0), (2.5, .24, .15), kit.mat('sleeper', '#2f251d', .95, bump=.6, bscale=5), .01)))); [solid.put(sl, (x, y, z + .29)) for y in np.arange(y0 + .3, y1, .65)]; [[box((x + s * .75, (y0 + y1) / 2, z + k), (w, y1 - y0, t), 'rust' if k < .5 else kit.mat('railtop', '#9a9a98', .3, .9), 0) for k, w, t in ((.375, .13, .03), (.44, .02, .12), (.51, .07, .035))] for s in (-1, 1)]
def wagon(x, y, z=0.0, kind='open', yaw=0):
    """Two-axle goods wagon."""
    def f():
        [solid.wheel((s * .75, w, .5), .5, .13, 'gun', False) for s in (-1, 1) for w in (-1.9, 1.9)]; box((0, 0, 1.1), (2.4, 7.0, .25), 'gun', .02); [box((s * .95, w, .55), (.12, .5, .5), 'gun', .03) for s in (-1, 1) for w in (-1.9, 1.9)]; [cyl((s * .85, e * 3.5, 1.1), (s * .85, e * 4.0, 1.1), .09, 'gun') for s in (-1, 1) for e in (-1, 1)]; [turn((s * .85, e * 4.0, 1.1), (s * .85, e * 4.05, 1.1), [(0, .22), (1, .2)], 'gun', 20) for s in (-1, 1) for e in (-1, 1)]; q = coursed('wagonb', (.13, .045, .030), (.095, .036, .026), (.02, .012, .01), 6.0, .17, .010, much=1.0)
        h = 1.3 if kind == 'open' else 2.3; [box((s * 1.25, 0, 1.2 + h / 2), (.07, 7.0, h), q, .01) for s in (-1, 1)]; [box((0, e * 3.47, 1.2 + h / 2), (2.5, .07, h), q, .01) for e in (-1, 1)]; [box((s * 1.30, w, 1.2 + h / 2), (.05, .09, h), 'gun', 0) for s in (-1, 1) for w in (-3.4, -1.1, 1.1, 3.4)]
        if kind == 'open': coal(0, 0, 2.2, 1.1, 3.2, .45, 1)
        else: loft([[(math.sin(a) * 1.42, e, 3.0 + math.cos(a) * .95 - .1) for a in np.linspace(-1.05, 1.05, 11)] for e in (-3.6, 3.6)], W('felt'), 0, False, False, 80); [kit.mesh('end', A([[math.sin(a) * 1.3, e * 3.45, 3.4 + (math.cos(a) - math.cos(1.05)) * .95] for a in np.linspace(-1.05, 1.05, 11)]), [(0, i, i + 1) for i in range(1, 10)], None, q, False) for e in (-1, 1)]
    moved(f, (x, y, z), rot(0, 0, yaw))
def coal(x, y, z, rx, ry, h, seed=1, m='coalh'):
    """Heap of coal or ore."""
    n = 90; t = np.linspace(-1, 1, n); X, Y = np.meshgrid(t, t, indexing='ij'); d = np.maximum(np.abs(X), np.abs(Y)) * .5 + np.hypot(X, Y) * .5; Z = np.clip(1.05 - d, 0, 1) ** .9 * h; V = np.stack([x + X * rx, y + Y * ry, z + Z], -1).reshape(-1, 3); s = 3.2 / max(rx, 1) + .5; V[:, 2] += noise(V, .8 * s, seed) * .14 * h + np.abs(noise(V, 3.5 * s, seed + 1)) * .035 * h; i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1]; c = dict(coalh=((.012, .012, .013), (.022, .021, .021)), oreh=((.115, .045, .030), (.075, .032, .024)), spoil=((.055, .050, .045), (.075, .066, .055)))[m]; return kit.mesh('heap', V, [], np.stack([i, i + n, i + n + 1, i + 1], -1).reshape(-1, 4), N.earth(m, *c, 1.6, bump=1.0), True)
def pylon(x, y, h=22.0): m = steel('#6d716e'); S = legs((x, y, 0), 0, h, 3.6, .7, 8, .07); [S.extend(truss((x - w, y, z), (x + w, y, z), .5, 8, .04, .5, (0, 0, 1))) for z, w in ((h * .72, 4.2), (h * .84, 3.4), (h * .95, 2.6))]; rods(S, m, 5); [turn((x + s * w, y, z - .2), (x + s * w, y, z - 1.4), [(k / 10, .13 if k % 2 else .06) for k in range(11)], 'leather', 10) for z, w in ((h * .72, 4.1), (h * .84, 3.3), (h * .95, 2.5)) for s in (-1, 1)]
def tank_(x, y, r=6.0, h=7.0, col='#a9a69a'): m = steel(col); turn((x, y, 0), (x, y, h + r * .14), [(0, r), (h / (h + r * .14), r), (1, .05)], m, 64, smooth=20); [turn((x, y, z), (x, y, z + .06), [(0, r + .02), (1, r + .02)], m, 64, caps=False) for z in np.arange(1.6, h, 1.8)]; P = [A([x + math.cos(a) * (r + .55), y + math.sin(a) * (r + .55), .2 + h * t]) for t, a in zip(np.linspace(0, 1, 22), np.linspace(.2, 1.7, 22))]; rods([(p, p + [0, 0, 1], .025, .025) for p in P] + [(p + [0, 0, 1], q + [0, 0, 1], .03, .03) for p, q in zip(P, P[1:])] + [(p, q, .06, .06) for p, q in zip(P, P[1:])] + rail([(x + math.cos(a) * r * .97, y + math.sin(a) * r * .97, h) for a in np.linspace(0, 6.283, 24)], 1.0, 9), m, 5); rods([(p, p - [math.cos(a) * .9, math.sin(a) * .9, 0], .05, .05) for p, a in zip(P, np.linspace(.2, 1.7, 22))], m, 4)
def column(x, y, h, r, col='#8e9290', n=4): m = steel(col); turn((x, y, 0), (x, y, h), [(0, r * 1.25), (.05, r * 1.25), (.06, r), (.62, r), (.65, r * .82), (.97, r * .82), (1, r * .2)], m, 36); [(turn((x, y, z), (x, y, z + .1), [(0, r + .9), (1, r + .9)], 'gun', 28), rods(rail([(x + math.cos(a) * (r + .85), y + math.sin(a) * (r + .85), z + .1) for a in np.linspace(0, 6.283, 14)], 1.0, 9), 'gun', 4)) for z in np.linspace(h * .25, h * .93, n)]; rods([(A([x + r + .3, y + s * .22, .5]), A([x + r + .3, y + s * .22, h * .95]), .03, .03) for s in (-1, 1)] + [(A([x + r + .3, y - .22, z]), A([x + r + .3, y + .22, z]), .02, .02) for z in np.arange(1, h * .95, .4)], 'gun', 4)
def cooling(x, y, h=38.0, steam=True):
    r = lambda t: h * (.40 - .42 * t * (1 - t) * (1 + .35 * t) - .13 * t); m = coursed(f'cool{h}', (.30, .285, .255), (.27, .255, .23), (.20, .19, .17), 40.0, 1.1, .03, R=h * .3, much=1.5, offs=0); o = turn((0, 0, h * .07), (0, 0, h), [(t, r(t)) for t in np.linspace(0, 1, 30)] + [(1, r(1) - .4), (.6, r(.6) - .4)], m, 96, caps=False, smooth=80); o.location = (x, y, 0); n = 36; rods([(A([x + math.cos(a) * r(0) * 1.02, y + math.sin(a) * r(0) * 1.02, 0]), A([x + math.cos(a + s * .087) * r(0), y + math.sin(a + s * .087) * r(0), h * .075]), .22, .22) for a in np.arange(n) * 6.283 / n for s in (-1, 1)], W('concrete'), 6); N.plume((x, y, h * .93), h * .8, r(1) * .8, .7, .16, 7, white=True, dens=2.0) if steam else None
def human(x, y, yaw=0, hat='cap', suit='suit2'): solid.put(once(f'man{hat}{suit}', lambda: bpy.data.objects.new('t', stamp(lambda: small_man(hat, suit)))), (x, y, 0), rot(0, 0, yaw))
def small_man(hat, suit): f = solid.FINE; solid.FINE = False; tr.POSE['_h'] = dict(tr.POSE['stand'], gun=None, hr=(-.24, .06, .90), hl=(.24, .06, .90)); tr.man('_h' if suit != 'cloth' else 'walk', hat, suit, pack=False); solid.FINE = f
def light(f):
    """Vehicle in the light version used on the map, for the background."""
    q = solid.FINE; solid.FINE = False; f(); solid.FINE = q
def vehicle(f, x, y, yaw=0, k=1.0, z=0.0): moved(f, (x, y, z), rot(0, 0, yaw), k)
def tree(x, y, h=9.0, seed=1, yaw=0, **k): return place(N.broadleaf(12.0, 1 + seed % 3, dense=.55, leaf=.24, **k), (x, y, 0), yaw + seed * 77, h / 12)
def fir(x, y, h=12.0, seed=1): return place(N.spruce(16.0, 1 + seed % 2), (x, y, 0), seed * 50, h / 16)
def turf(r, seed=1, n=600, keep=lambda x, y: True, m=((.075, .115, .025), (.09, .11, .03)), h=.35): g = np.random.default_rng(seed); P = g.uniform(-r, r, (n * 3, 2)); P = P[[bool(keep(*p)) and np.hypot(*(p / r)) < .92 for p in P]][:n]; return scatter([N.blades(260, 2.4, h, .035, m[0], i, dry=.25, name='turf') for i in range(3)], P, None, (.7, 1.3), seed)
def fence(x0, y0, x1, y1, n=8, h=1.3): S = [(A([x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, 0]), A([x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, h]), .06, .05) for t in np.linspace(0, 1, n)]; rods(S, 'wood', 6); rods([(A([x0, y0, h * k]), A([x1, y1, h * k]), .035, .035) for k in (.5, .9)], 'wood', 5)
def crates(x, y, n=6, seed=1, s=1.1, m='board'): g = np.random.default_rng(seed); [box((x + (i % 3) * s * 1.15 + g.normal(0, .05), y + (i // 3 % 2) * s * 1.15 * (1 if i < 6 else .5), s * (.5 + (i // 6))), (s, s, s), W(m), .015, rot(0, 0, g.normal(0, 4))) for i in range(n)]
def water(r, z=-.9, m=None, edge=.28, shape=4.0, **k):
    """Harbour water that fades out at the edge."""
    n = 2 + 120; t = np.linspace(-1, 1, n); X, Y = np.meshgrid(t * r, t * r, indexing='ij'); f = np.clip((1 - (np.abs(X / r) ** shape + np.abs(Y / r) ** shape) ** (1 / shape) + N.fbm(X, Y, 5 / r, 4, 3) * .05) / edge, 0, 1); f = f * f * (3 - 2 * f); i = np.arange((n - 1) * n).reshape(n - 1, n)[:, :-1]
    def mat(g): co = g.new('TexCoord').outputs['Object']; q = 26 / r; h = g.math('ADD', g.noise(co, .9 * q, 5, .55, (1, .6, 1)), g.math('MULTIPLY', g.noise(co, 4 * q, 3, .5), .25)); vc = g.new('VertexColor', layer_name='Col'); s = g.new('SeparateColor'); g.K.new(vc.outputs[0], s.inputs[0]); g.out((.012, .030, .034), .09, g.bump(h, .45, .22 / q), .5, alpha=s.outputs[1])
    return kit.mesh('waterw', np.stack([X, Y, 0 * X + z], -1).reshape(-1, 3), [], np.stack([i, i + n, i + n + 1, i + 1], -1).reshape(-1, 4), material(f'waterw{r}', mat), True, np.c_[0 * f.ravel(), f.ravel(), 0 * f.ravel()])
