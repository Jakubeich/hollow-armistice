"""Goods, buildings, metal icons, rings and signs: blender -b --factory-startup -P things.py -- goods|buildings|icons|rings [names] [folder]"""
import sys, os, json, time, re, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, kit, solid, machines as mc, troops as tr, goods, buildings
from solid import *
from field import Field, noise, rot
RN = os.path.join(kit.ROOT, 'src/Client/assets/renders')
solid.PAL.update(coal='#1b1c1f', ore='#8a4a2e', steel='#a9b3ba', alu='#d3d7d8', cu='#c0713a', bread='#b8742e', grain='#d2a044', log='#6e4a2c', cut='#cfa36a', enamel='#7d2620', cross='#a32a20', book='#7a2f28', water='#2f5a70', fire='#ff8a2a', hot='#ffb050', stone='#8d877a', jute='#a58a58', olive='#666a43', civ='#a8683a', arms='#66733e', eng='#a08a50', bluef='#5b7f98', white2='#e4e0d4', tile='#8a3f2c', window='#2a3338', lawn='#5b6a36', asphalt='#4a4844', gravel='#7d7564'); solid.ROUGH.update(steel=.28, alu=.3, cu=.28, coal=.45, ore=.8, window=.08, water=.1, enamel=.25); solid.METAL.update(steel=1, alu=1, cu=1, coal=.1)
VEHICLES = ('Fighters', 'Bombers', 'TransportPlanes', 'NavalPlanes', 'ReconPlanes', 'Trucks', 'Artillery', 'AntiAir', 'LightTanks', 'MediumTanks', 'HeavyTanks', 'Trains')
GOODS, VIEW, BLD = goods.GOODS, goods.VIEW, buildings.BLD
# ------------------------------------------------------------------ icons: pen strokes turned into metal rods
def curves(d):
    """Polylines of an SVG path on the 24 x 24 grid."""
    t = re.findall(r'[A-Za-z]|-?(?:\d+\.\d*|\.\d+|\d+)', d); i = 0; out = []; p = np.zeros(2); start = p; cmd = ''; last = None; num = lambda: float(t[i])
    def take(n):
        nonlocal i; v = [float(x) for x in t[i:i + n]]; i += n; return v
    while i < len(t):
        if t[i].isalpha(): cmd = t[i]; i += 1
        c = cmd.upper(); o = p if cmd.islower() else np.zeros(2)
        if c == 'Z': out[-1].append(start.copy()); p = start; continue
        if c == 'M': p = o + take(2); start = p; out.append([p]); cmd = 'l' if cmd == 'm' else 'L'; continue
        if out[-1] and not np.allclose(out[-1][-1], p): out.append([p])
        if c == 'L': p = o + take(2); out[-1].append(p)
        elif c == 'H': p = np.array([o[0] + take(1)[0], p[1]]); out[-1].append(p)
        elif c == 'V': p = np.array([p[0], o[1] + take(1)[0]]); out[-1].append(p)
        elif c in 'CSQT':
            if c == 'C': v = take(6); a, b, e = o + v[0:2], o + v[2:4], o + v[4:6]
            elif c == 'S': v = take(4); a = 2 * p - last if last is not None else p; b, e = o + v[0:2], o + v[2:4]
            elif c == 'Q': v = take(4); q = o + v[0:2]; e = o + v[2:4]; a, b = p + (q - p) * 2 / 3, e + (q - e) * 2 / 3
            else: v = take(2); e = o + v; a, b = p, e
            for k in np.linspace(0, 1, 15)[1:]: out[-1].append(p * (1 - k) ** 3 + 3 * a * k * (1 - k) ** 2 + 3 * b * k * k * (1 - k) + e * k ** 3)
            p, last = e, b; continue
        elif c == 'A':
            rx, ry, ph, big, sw, x, y = take(7); e = o + [x, y]; h = (p - e) / 2; k = np.hypot(h[0] / rx, h[1] / ry); s = max(1, k); rx *= s; ry *= s; u = h / [rx, ry]; n = u @ u; co = math.sqrt(max(0, (1 - n) / n)) * (-1 if big == sw else 1) if n > 0 else 0; cc = co * np.array([rx * u[1], -ry * u[0]]) + (p + e) / 2; a0 = math.atan2((p[1] - cc[1]) / ry, (p[0] - cc[0]) / rx); a1 = math.atan2((e[1] - cc[1]) / ry, (e[0] - cc[0]) / rx)
            if sw and a1 <= a0: a1 += 2 * np.pi
            if not sw and a1 >= a0: a1 -= 2 * np.pi
            for a in np.linspace(a0, a1, 25)[1:]: out[-1].append(cc + [rx * math.cos(a), ry * math.sin(a)])
            p = e
        last = None
    return [np.array(q) for q in out]
def icon(name, d, solid_, at, m):
    for q in curves(d):
        q = np.array([q[k] for k in range(len(q)) if k == 0 or not np.allclose(q[k], q[k - 1])]); 
        if len(q) == 1: q = np.array([q[0], q[0] + [0, .02]])
        closed = bool(len(q) > 3 and np.linalg.norm(q[0] - q[-1]) < .06); q = q[:-1] if closed else q; P = np.c_[q[:, 0] - 12 + at[0], 12 - q[:, 1] + at[1], np.zeros(len(q))]; c = bpy.data.curves.new('c', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = 1.02; c.bevel_resolution = 5; s = c.splines.new('POLY'); s.points.add(len(P) - 1); s.points.foreach_set('co', np.c_[P, np.ones(len(P))].astype(np.float32).ravel()); s.use_cyclic_u = closed; o = bpy.data.objects.new(name, c); bpy.context.scene.collection.objects.link(o); c.materials.append(m); o.scale = (1, 1, 1.25)
        if not closed: [ball((*p, 0), 1.02, m, 20, (1, 1, 1.25)) for p in (P[0, :2], P[-1, :2])]
        if solid_ and closed: loft([[(x, y, z) for x, y, _ in P] for z in (-.6, .75)], m, .25)
def icon_paths():
    s = open(os.path.join(kit.ROOT, 'src/Client/UI/Icons.cs'), encoding='utf-8').read(); return dict(re.findall(r'\["(\w+)"\] = "([^"]+)"', s)), set(re.findall(r'"(\w+)"', re.search(r'Solid = \[(.*?)\]', s).group(1)))
def flatlight(R, k=1.0): kit.world((.32, .32, .33), .55); kit.area((-R * .9, R * 1.3, R * 1.0), (0, 0, 0), 26 * R * R * k, R * .5, (1, .96, .88)); kit.area((R * 1.2, -R * .6, R * .8), (0, 0, 0), 5 * R * R * k, R * .8, (.8, .88, 1))
def sheet(n, cols, cell, path, build, unit=30.0, samples=48):
    rows = -(-n // cols); s = kit.reset(samples=samples, size=(cols * cell, rows * cell)); at = lambda i: ((i % cols - (cols - 1) / 2) * unit, ((rows - 1) / 2 - i // cols) * unit); [build(i, at(i)) for i in range(n)]; kit.camera((0, 0, 500), (0, 0, 0), ortho=max(cols, rows) * unit); bpy.context.scene.camera.rotation_euler = (0, 0, 0)
    kit.world((.35, .35, .36), .6); a = bpy.data.lights.new('s', 'SUN'); a.energy = 5.2; a.angle = .25; a.color = (1, .97, .9); o = bpy.data.objects.new('s', a); bpy.context.scene.collection.objects.link(o); o.rotation_euler = (math.radians(-38), math.radians(-34), 0); b = bpy.data.lights.new('s2', 'SUN'); b.energy = .9; b.angle = .5; b.color = (.75, .85, 1); o = bpy.data.objects.new('s2', b); bpy.context.scene.collection.objects.link(o); o.rotation_euler = (math.radians(50), math.radians(40), 0)
    s.view_settings.look = 'AgX - Medium High Contrast'; s.render.image_settings.file_format = 'PNG' if path.endswith('.png') else 'WEBP'; s.render.image_settings.quality = 92; kit.render(path); print('DONE', path, n)
RINGS = dict(bronze=('#b9874a', '#33291a'), red=('#a8432c', '#3c1410'), green=('#6f9355', '#1d3016'), blue=('#5f8bb2', '#16283a'), grey=('#83817a', '#232220')); LAURELS = 5
def ring(i, at):
    nm = list(RINGS)[i % 5]; hi, lo = RINGS[nm]; m = kit.mat('ring' + nm, hi, .3, .95, bump=.12, bscale=.6, detail=6); f = kit.mat('field' + nm, tuple(c * .55 for c in kit.lin(lo)), .6, .3, bump=.25, bscale=.4, detail=8); x, y = at; laurel = i >= 5; k = .80 if laurel else 1.0; turn((x, y, 0), (x, y, 2.6), [(0, 14 * k), (.45, 14 * k), (.8, 13.5 * k), (1, 12.8 * k), (.75, 12.0 * k), (.4, 11.5 * k), (.35, 0)], m, 96, caps=False, smooth=60); turn((x, y, .8), (x, y, 1.2), [(0, 11.7 * k), (.3, 11.7 * k), (0, .1)], f, 96, caps=False, smooth=80)
    [ball((x + math.cos(a) * 12.9 * k, y + math.sin(a) * 12.9 * k, 2.3), .38, m, 10) for a in np.arange(36) * np.pi / 18] if not laurel else [loft([[(x + math.cos(b) * (13.2) + (math.cos(b + s * 1.0) * u + math.cos(b + s * 1.0 + np.pi / 2) * v * w) , y + math.sin(b) * 13.2 + (math.sin(b + s * 1.0) * u + math.sin(b + s * 1.0 + np.pi / 2) * v * w), 2.4 + h) for v, h in ((-1, 0), (0, .5), (1, 0))] for u, w in ((-2.6, .05), (-1.2, .8), (.4, 1.0), (1.8, .6), (2.9, .05))], m, 0, False, False, 50) for s in (-1, 1) for j in range(9) for b in [-np.pi / 2 + s * (.28 + j * .285)]]
PLATES = ['#5a3d24', '#5c281f', '#4b4d2a', '#38502f', '#2c3f55', '#3a3832']
def plate(i, at): x, y = at; m = kit.mat(f'plate{i}', PLATES[i], .5, .35, bump=.15, bscale=.5, detail=8); e = kit.mat('edge', '#a8864e', .3, 1); box((x, y, 0), (28.6, 16.6, 1.6), e, .5); box((x, y, .5), (27, 15, 1.6), m, .35); [ball((x + a * 12.4, y + b * 6.4, 1.3), .55, e, 12) for a in (-1, 1) for b in (-1, 1)]
MED = 10
def medal(i, at):
    x, y = at; g = kit.mat('goldm', '#c79a45', .25, 1); s = kit.mat('silverm', '#c4c5c2', .25, 1); red = kit.mat('ribr', '#7a1d1d', .8, sheen=.3); return
if __name__ == '__main__':
    a = kit.args(); what = a[0]; names = a[1].split(',') if len(a) > 1 and a[1] else None; out = a[2] if len(a) > 2 else RN; solid.FINE = mc.FINE = tr.FINE = True
    if what in ('goods', 'buildings'):
        D = GOODS if what == 'goods' else BLD
        for n in names or D:
            t = time.time(); g = what == 'goods'; kit.reset(samples=48); solid.GRAIN = 1.0 if g else 1.6; D[n](); az, el = VIEW[n] if g else (34, 30); solid.stage((256, 256), f'{out}/{what}/{n}.webp', az, el, fit=.96 if g else .99, floor=g, samples=48, key=1.15 if g else 1.35, base=0 if g and n not in VEHICLES else None); print('DONE', n, round(time.time() - t, 1), flush=True)
    if what == 'icons':
        P, S = icon_paths(); N = list(P); cols = 12
        for tone, col, mt, ro in (('bronze', '#e8bd78', .5, .34), ('light', '#e9e6de', .55, .36)): sheet(len(N), cols, 96, f'{out}/icons_{tone}.png', lambda i, at: icon(N[i], P[N[i]], N[i] in S, at, kit.mat('icon', col, ro, mt)), 26)
        json.dump(dict(cols=cols, cell=96, names=N), open(f'{out}/icons.json', 'w'))
    if what == 'rings': sheet(10, 5, 160, f'{out}/rings.png', ring); sheet(6, 3, 128, f'{out}/plates.png', plate)
