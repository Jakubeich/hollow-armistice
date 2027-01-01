"""Clothes and hats. A garment is a stack of thin cloth sheets cut to an outline and laid over the body; the measures come from
photographs of the 1940s (docs/REFERENCES.md): the collar climbs to the jaw at the back, the knot sits four centimetres under the chin."""
import numpy as np, math, bpy
from field import Field, smin, smax, poly2, rot, noise, curve
from kit import mat, mesh, lin

def wool(key, color, melange=.16, rough=.95, grain=1.0, fold=1.0, stripe=0.0):
    """Woven cloth: fibres of slightly different shades, a visible grain and a soft nap."""
    if key in bpy.data.materials: return bpy.data.materials[key]
    m = bpy.data.materials.new(key); m.use_nodes = True; nt = m.node_tree; N, K = nt.nodes, nt.links; b = N['Principled BSDF']; I = b.inputs; c = np.array(lin(color) if isinstance(color, str) else color); I['Roughness'].default_value = rough; I['Specular IOR Level'].default_value = .22; I['Sheen Weight'].default_value = .06; I['Sheen Roughness'].default_value = .5
    co = N.new('ShaderNodeTexCoord'); mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1.0, 1.0, .42); K.new(co.outputs['Object'], mp.inputs['Vector']); f = N.new('ShaderNodeTexNoise'); f.inputs['Scale'].default_value = 5.5; f.inputs['Detail'].default_value = 6; f.inputs['Roughness'].default_value = .75; K.new(mp.outputs[0], f.inputs['Vector']); r = N.new('ShaderNodeValToRGB'); e = r.color_ramp.elements; e[0].position = .34; e[1].position = .68; e[0].color = (*np.clip(c * (1 - melange * 1.6), 0, 1), 1); e[1].color = (*np.clip(c * (1 + melange * 1.6) + .004, 0, 1), 1); K.new(f.outputs[0], r.inputs[0]); out = r.outputs[0]
    if stripe:
        w = N.new('ShaderNodeTexWave'); w.wave_type = 'BANDS'; w.bands_direction = 'X'; w.inputs['Scale'].default_value = .62; w.inputs['Distortion'].default_value = .25; K.new(co.outputs['Object'], w.inputs['Vector']); q = N.new('ShaderNodeValToRGB'); q.color_ramp.elements[0].position = .955; q.color_ramp.elements[1].position = .985; K.new(w.outputs[0], q.inputs[0]); mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mm = N.new('ShaderNodeMath'); mm.operation = 'MULTIPLY'; mm.inputs[1].default_value = stripe; K.new(q.outputs[0], mm.inputs[0]); K.new(mm.outputs[0], mx.inputs[0]); K.new(out, mx.inputs[6]); mx.inputs[7].default_value = (*np.clip(c * 2.2 + .10, 0, 1), 1); out = mx.outputs[2]
    K.new(out, I['Base Color']); g = N.new('ShaderNodeTexNoise'); g.inputs['Scale'].default_value = .28; g.inputs['Detail'].default_value = 2.5; g.inputs['Distortion'].default_value = .6; mp2 = N.new('ShaderNodeMapping'); mp2.inputs['Scale'].default_value = (1.3, 1.0, .5); mp2.inputs['Rotation'].default_value = (0, .5, 0); K.new(co.outputs['Object'], mp2.inputs['Vector']); K.new(mp2.outputs[0], g.inputs['Vector'])
    u = N.new('ShaderNodeBump'); u.inputs['Strength'].default_value = .55 * fold; u.inputs['Distance'].default_value = .9; K.new(g.outputs[0], u.inputs['Height']); t = N.new('ShaderNodeBump'); t.inputs['Strength'].default_value = .5 * grain; t.inputs['Distance'].default_value = .03; K.new(f.outputs[0], t.inputs['Height']); K.new(u.outputs[0], t.inputs['Normal']); K.new(t.outputs[0], I['Normal']); return m
def metal(p=None, kind='gold'): return mat('m_' + kind, dict(gold='#b98d45', silver='#b9b9b4', brass='#a5823f')[kind], .34, 1.0, bump=.35, bscale=4)

def line(y):
    """Height of the top edge of a collar: low at the throat, close under the ear and level at the nape."""
    w = 3.4 - y; return -14.7 + .82 * smin(w, w * .12 + 7.0, 3.0)
def mir(pts): return [(-x, z) for x, z in pts][::-1]
def resample(v, ax, new):
    """A grid of values read on finer axes (linear)."""
    for k in range(3):
        q = np.clip((new[k] - ax[k][0]) / (ax[k][1] - ax[k][0]), 0, len(ax[k]) - 1.001); i = q.astype(int); f = (q - i).astype(np.float32); sh = [1, 1, 1]; sh[k] = -1; f = f.reshape(sh); v = np.take(v, i, k) * (1 - f) + np.take(v, i + 1, k) * f
    return v
class Bust:
    def __init__(s, hf, p, m, lo=(-27, -18, -47), hi=(27, 13, -6.4), h=0.25):
        F = p['fat']; W = .5 + .5 * p['width']; b = s.f = Field(lo, hi, h); s.p, s.m = p, m; s.hf = hf
        # chest, shoulder line from the neck to the padded sleeve, arms
        b.ell((0, -4.6 + F * .6, -38), (16.4 * W + F * 1.8, 10.4 + F * 2.0, 21), 0, full=True); b.cone2((3.0, -6.2, -12.6), (15.6 * W, -5.4, -19.2), 3.0, 3.4, 3.2); b.ell2((17.6 * W, -5.2, -23.4), (4.7, 5.5, 5.2), 2.6); b.cone2((18.8 * W, -4.6, -25), (22.2 * W, -3.4, -47), 4.9, 4.7, 2.2); b.ell2((7.4, 2.2 + F, -30.5), (6.6, 4.4, 6.6), 3.4)
        # collars are cut round the bare neck, not round the jaw
        X, Y, Z = np.meshgrid(*b.ax, indexing='ij'); q = Field(lo, hi, h); n = p['neck']; q.cone((0, -3.4, -4), (0, -4.6, -21), 4.75 * n + F * .4, 5.6 * n + F * .5, 1.5); q.cone((0, .4, -8), (0, -1.6, -21), 3.4 + F * .5, 3.8 + F * .4, 1.8); q.cone2((4.4, -3.4, -7.5), (1.6, .8, -19.5), 1.1, .8, 1.8); s.neck = q.v; s.body = b.v.copy(); s.all = smin(s.body, s.neck, 1.4)
        # drapes: long shallow folds that hang from the shoulder and meet at the button
        G = np.stack([X * 1.0 + np.sign(X) * (Z + 20) * .28, Y * .5, Z * .32], -1).reshape(-1, 3); s.w = (noise(G, .22, 9) * .42 + noise(G, .5, 4) * .13).reshape(b.v.shape).astype(np.float32); arm = np.exp(-((np.abs(X) - 15.4 * W - (Z + 24) * -.05) / 1.3) ** 2) * np.clip((-20 - Z) / 6, 0, 1); s.w += (arm * .55).astype(np.float32); s.w *= np.clip(s.neck / 5, 0, 1)
    def add(s, v, m, colors=None):
        P, t, q = s.f.like(v.astype(np.float32)).mesh()
        if len(P): return mesh('cloth', P, t, q, m, True, colors(P) if colors else None)
    def sheet(s, base, off, th, mask, lo, hi, m, h=.1, colors=None, edge=.09):
        """Cloth of thickness th lying off above a surface; mask(x, y, z) is negative inside the outline. off may depend on the place."""
        g = Field(lo, hi, h); x, y, z = g.grid(); b = resample(base, s.f.ax, g.ax); o = off(x, y, z) if callable(off) else off; r = smax((np.abs(b - o) - th / 2).astype(np.float32), np.broadcast_to(mask(x, y, z), b.shape).astype(np.float32), edge); P, t, q = g.like(r).mesh()
        if len(P): return mesh('sheet', P, t, q, m, True, colors(P) if colors else None)
    def band(s, base, off, th, pts, m, h=.09, edge=.09, reach=1.7):
        """A collar: the outline is given by the way round the neck from the front and by the height over the slanting line of the collar."""
        s.sheet(base, off, th, lambda x, y, z: np.maximum(poly2(np.abs(np.arctan2(x, y + 3.0)) * 5.6, z - line(y), pts), np.minimum(s.near(x, y, z) - reach, 9) - np.clip(y - 1, 0, 9) * 3), (-11.5, -14.5, -23), (11.5, 8.5, -6.5), m, h, edge=edge)
    def near(s, x, y, z): return resample(s.neck, s.f.ax, [x.ravel(), y.ravel(), z.ravel()])
    def patch(s, base, off, th, pts, m, both=False, h=.1, colors=None, edge=.09, cut=None):
        """A sheet cut to an outline seen from the front."""
        for q in ([pts, mir(pts)] if both else [pts]):
            a = np.array(q, float); c = a.mean(0); ys = [s.surface(base, 0, float(np.clip(u, -24, 24)), float(max(w, -46)))[1] for u, w in np.r_[a, [c]]]; s.sheet(base, off, th, lambda x, y, z, q=q: poly2(x, z, q) if cut is None else np.maximum(poly2(x, z, q), cut(x, y, z)), (a[:, 0].min() - .4, min(ys) - 1.2, max(a[:, 1].min() - .4, -46.5)), (a[:, 0].max() + .4, max(ys) + 3.0, a[:, 1].max() + .4), m, h, colors, edge)
    def surface(s, base, off, x, z):
        """Where a ray from the front meets a layer."""
        i = int(np.clip(round((x - s.f.lo[0]) / s.f.h), 0, s.f.n[0] - 1)); k = int(np.clip(round((z - s.f.lo[2]) / s.f.h), 0, s.f.n[2] - 1)); col = base[i, :, k] - off; j = np.nonzero(col < 0)[0]
        if not len(j): return np.array([x, -6., z])
        j = min(j[-1], len(col) - 2); t = col[j] / (col[j] - col[j + 1] - 1e-6); return np.array([x, s.f.ax[1][j] + abs(t) * s.f.h, z])

def ball(c, r, m, flat=1.0, n=14):
    th = np.linspace(0, np.pi, n); ph = np.linspace(0, 2 * np.pi, 2 * n, endpoint=False); T, H = np.meshgrid(th, ph, indexing='ij'); v = np.stack([r * np.sin(T) * np.cos(H), r * flat * np.cos(T), r * np.sin(T) * np.sin(H)], -1).reshape(-1, 3) + c; i = np.arange((n - 1) * 2 * n).reshape(n - 1, 2 * n); return mesh('ball', v, [], np.stack([i, np.roll(i, -1, 1), np.roll(i, -1, 1) + 2 * n, i + 2 * n], -1).reshape(-1, 4), m)
def star(c, r, m, points=5, depth=.35, up=False):
    a = np.arange(points * 2) * np.pi / points + np.pi / 2; R = np.where(np.arange(points * 2) % 2 == 0, r, r * .42); ring = np.stack([R * np.cos(a), np.zeros(points * 2), R * np.sin(a)], -1); v = np.r_[ring, [[0, depth, 0]]]
    if up: v = v[:, [0, 2, 1]]
    v = v + c; n = points * 2; return mesh('star', v, [(i, n, (i + 1) % n) for i in range(n)], None, m, False)
def stud(c, r, m):
    """Uniform button: domed disc with a rim and a relief."""
    f = Field(np.array(c) - r * 1.6, np.array(c) + r * 1.6, r / 9); x, y, z = f.grid(); d = np.sqrt((x - c[0]) ** 2 + (z - c[2]) ** 2); h = .22 * r + .16 * r * np.clip(1 - (d / r) ** 2, 0, 1) + .10 * r * np.exp(-((d - r * .86) / (r * .09)) ** 2) + .09 * r * np.sin(np.arctan2(z - c[2], x - c[0]) * 5) * np.exp(-((d - r * .42) / (r * .2)) ** 2); f.v = smax(d - r, np.abs(y - c[1] - 0 * x) - h, r * .1).astype(np.float32); P, t, q = f.mesh(); return mesh('stud', P, t, q, m)
def disc(c, r, m):
    """Plain horn button with a rim and four holes."""
    f = Field(np.array(c) - r * 1.4, np.array(c) + r * 1.4, r / 10); x, y, z = f.grid(); X, Z = x - c[0], z - c[2]; d = np.sqrt(X ** 2 + Z ** 2); h = .16 * r + .10 * r * np.clip((d / r - .6) / .2, 0, 1) - .3 * r * (np.hypot(np.abs(X) - r * .2, np.abs(Z) - r * .2) < r * .1); f.v = smax(d - r, np.abs(y - c[1] + 0 * x) - h, r * .12).astype(np.float32); P, t, q = f.mesh(); return mesh('disc', P, t, q, m)

RIBBONS = [('#5e1f20', '#b5ad92', '#5e1f20'), ('#22395a', '#b9b39f', '#6b2422'), ('#2e4530', '#a5873c', '#2e4530'), ('#1a1a1a', '#bcb8aa', '#1a1a1a'), ('#7a6126', '#6b2020', '#7a6126'), ('#3a2f4e', '#b3a67c', '#3a2f4e'), ('#957230', '#26382a', '#957230'), ('#a5a194', '#6b2020', '#a5a194')]
COLLAR = [(6.6, -8.4), (6.0, -12.6), (5.0, -18.3), (8.9, -18.7), (10.0, -17.3), (10.9, -14.0), (10.3, -9.5)]
LAPEL = [(5.35, -17.9), (8.75, -19.35), (10.3, -20.1), (9.7, -23.4), (1.3, -39.0), (-.3, -39.5), (.3, -36.5)]
def dress(hf, p, m, rng):
    b = Bust(hf, p, m); kind = p['coat']; col = p['cloth'] or dict(dress='#2c3a4c', suit='#23252a', tails='#0f1013', closed='#4d5034', open='#5b5236', navy='#0e131d', robe='#d8d2c2', tunic='#33352f', stand='#1c1d20', shirt='#c9c3b2')[kind]; uniform = kind in ('closed', 'open', 'navy'); up = lambda x, y, z: z - line(y)   # height over the slanting edge of the collar
    cl = wool('cloth' + col + kind, col, .20 if uniform else .16, stripe=.16 if kind == 'suit' and rng.random() < .3 else 0); shirtc = p.get('shirt', '#d3d0c6'); sh = wool('shirt' + shirtc, shirtc, .03, .8, .35, .8); gold, silver = metal(), metal(kind='silver'); brass = silver if p.get('metal') == 'silver' else gold; A, B, N = b.all, b.body, b.neck; J = smin(N - .35, B, 2.2); JW = J - b.w; x, y, z = b.f.grid()
    def coat(off=1.0, v=None):
        r = J - off - b.w; r = smax(r, (up(x, y, z) + 1.6).astype(np.float32), .3); r = smax(r, .75 - N, .25)
        if v is not None: r = smax(r, -np.maximum(poly2(x, z, v), 0 - y).astype(np.float32), .2)
        b.add(r, cl)
    def stand(off, th, low, high, mt, gap=.12, h=.1):
        """Band of cloth around the neck between two heights over the collar line."""
        b.sheet(N, off, th, lambda x, y, z: np.maximum(np.maximum(up(x, y, z) - high, low - up(x, y, z)), np.where(y > 0, gap - np.abs(x), -9)), (-9.5, -13, -21), (9.5, 7, -6.6), mt, h)
    def wings(mt, pts, off, th, h=.09): b.band(smin(N, B, 1.6), off, th, pts, mt, h)
    def button(px, pz, off, r=.62, mt=None): (stud if (mt or brass) in (gold, silver) else disc)(b.surface(JW, off, px, pz), r, mt or brass)
    def roll(edge, a0, a1, w=1.1):
        """The front edge turns over softly, so the cloth stands higher there."""
        e = np.array(edge, float)
        def f(x, y, z): d = np.abs(np.abs(x) - np.interp(z, e[::-1, 1], e[::-1, 0])); return a0 + (a1 - a0) * np.exp(-(d / w) ** 2)
        return f
    def necktie():
        c = p.get('tie') or ('#1b1c16' if uniform else ['#40191b', '#1b2538', '#26262a', '#33332a', '#453823', '#22302a'][rng.integers(6)]); t = wool('tie' + c, c, .22 if not uniform else .1, .55, 1.2, .5); t.node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = .4; w0 = 1.0; b.patch(A, lambda x, y, z: .75 + .5 * np.clip(1 - (np.abs(x) / np.interp(-z, [16, 40], [1.4, 4.2])) ** 2, 0, 1), .45, [(-w0, -16.6), (w0, -16.6), (3.4, -40), (3.2, -46), (-3.2, -46), (-3.4, -40)], t, h=.12); k = b.surface(A, 1.15, 0, -16.5); f = Field(k - [2.6, 2.4, 3], k + [2.6, 2.4, 3], .08); X, Y, Z = f.grid(); g = np.clip((Z - k[2] + 1.6) / 3.0, 0, 1); wd = .85 + .62 * g; f.v = (np.sqrt((X / wd) ** 2 + ((Y - k[1]) / (.62 + .22 * g)) ** 2) - 1) * .7; f.v = smax(f.v.astype(np.float32), (np.abs(Z - k[2] + .1 - .12 * X) - 1.45).astype(np.float32), .5); P, tt, q = f.mesh(); P = P + (np.sin(P[:, [0]] * 2.4 + P[:, [2]] * 1.4) * .04) * [0, 1, 0]; mesh('knot', P, tt, q, t)
    def bow(c):
        k = b.surface(A, .75, 0, -15.9); f = Field(k - [6, 2, 3], k + [6, 2, 3], .1); X, Y, Z = f.grid(); f.ell(k + [0, .45, 0], (.75, .5, .85), .15); u = np.abs(X); hgt = np.interp(u, [.4, 2, 4.6, 5.0], [.75, 1.45, 1.8, 1.7]); r = np.maximum(np.maximum(u - 4.7, .3 - u), np.abs(Z - k[2] - .08 * X) - hgt); th = .22 + .28 * np.clip(u / 2, 0, 1) * np.clip(1 - u / 5.4, 0, 1) + .1 * np.sin((Z - k[2]) * 3.2 / np.maximum(hgt, .5)) * np.exp(-((u - 1.4) / 1.4) ** 2); d = np.abs(Y - k[1] - .15 + .02 * u ** 2) - th; f.v = smin(f.v, smax(r.astype(np.float32), np.broadcast_to(d, f.v.shape).astype(np.float32), .2), .15); P, t, q = f.mesh(); mesh('bow', P, t, q, wool('bow' + c, c, .12, .5, 1, .8))
    if kind in ('suit', 'tails', 'open', 'navy'):
        V = [(-7.6, -6), (7.6, -6), (7.0, -12), (5.9, -18.3), (.9, -38.6), (-.9, -38.6), (-5.9, -18.3), (-7.0, -12)]; b.add(smax(smax(A - .32 - b.w * .25, (np.abs(x) - 9).astype(np.float32), .1), (up(x, y, z) + 2.4).astype(np.float32), .1), sh); stand(.42, .28, -7.0, 0, sh, .1); wings(sh, [(.3, -.15), (3, .15), (18, .5), (18, -3.2), (7.5, -3.3), (3.5, -4.9), (.3, -.8)], .85, .2)
        coat(v=V); lap = cl if kind != 'tails' else mat('silk', '#0b0b0d', .38, sheen=.2); inner = [(6.5, -8), (6.0, -12), (5.0, -18.3), (.3, -38.6)]; off = roll(inner, 1.24, 1.5); b.patch(JW, off, .24, LAPEL, lap, True); rim = roll(inner, 1.40, 1.62)
        def fall(x, y, z):
            # one piece of cloth: from the notch over the shoulders and round the back of the neck
            front = np.maximum(np.minimum(poly2(x, z, COLLAR), poly2(x, z, mir(COLLAR))), -4 - y); back = np.maximum((np.sqrt((x / 10.6) ** 2 + ((y + 4.2) / 10.2) ** 2) - 1) * 8, y + 1.5); return np.maximum(np.maximum(smin(front, back, 1.2), up(x, y, z) + .75), -6.6 - 2.2 * np.clip((y + 3) / 3, 0, 1) - up(x, y, z))
        b.sheet(JW, rim, .28, fall, (-13, -17, -21), (13, 7, -6.6), cl, .11)
        # placket under the lapel and the edge of the front
        b.patch(JW, 1.12, .22, [(-1.7, -37.5), (.6, -38.6), (.9, -46), (-2.2, -46)], cl)
        bow(p['bow']) if p.get('bow') else necktie()
        if kind == 'suit' and (rng.random() < .4 or p.get('square')): b.patch(JW, 1.32, .2, [(-12.6, -28.4), (-7.6, -28.8), (-8.0, -27.4), (-9.0, -26.7), (-9.8, -27.5), (-10.8, -26.9), (-12.0, -27.6)], sh); b.patch(JW, 1.36, .22, [(-12.8, -29.9), (-7.4, -30.3), (-7.4, -28.6), (-12.7, -28.2)], cl)
        elif kind == 'suit': b.patch(JW, 1.2, .24, [(-12.8, -29.9), (-7.4, -30.3), (-7.4, -28.6), (-12.7, -28.2)], cl)
        if kind == 'suit': button(-.6, -40.2, 1.35, .95, mat('horn', '#16110d', .35))
    if kind in ('closed', 'stand', 'tunic'):
        coat(1.0); b.patch(JW, 1.18, .24, [(-1.9, -17.2), (1.2, -17.2), (1.4, -46), (-2.2, -46)], cl); stand(.42, .22, -3, .35 if kind != 'stand' else .5, sh, 0); stand(.85, .32, -4.4, -.35 if kind != 'stand' else .0, cl if not p.get('collar') or kind == 'stand' else wool('col' + p['collar'], p['collar'], .12), .06)
        if kind != 'stand': wings(cl if not p.get('collar') else wool('col' + p['collar'], p['collar'], .12), [(.1, -.7), (2, -.35), (18, .1), (18, -4.4), (8.5, -4.7), (4.8, -5.3), (.7, -3.6)], 1.42, .28)
        for pz in (-22.4, -28.4, -34.4, -40.4): button(-.35, pz, 1.42, .85 if uniform else .7, None if uniform or kind == 'tunic' else mat('horn', '#16110d', .35))
    if kind == 'shirt': b.add(smax(J - .4 - b.w * .6, (up(x, y, z) + 2.2).astype(np.float32), .2), sh); stand(.42, .28, -4.6, 0, sh, .5); wings(sh, [(1.2, -.9), (4, -.2), (18, .4), (18, -3.8), (8.5, -4.0), (5.2, -6.2), (2.6, -3.4)], .95, .22); b.patch(JW, .6, .2, [(-1.5, -20), (1.5, -20), (1.6, -46), (-1.7, -46)], sh)
    if kind == 'dress':
        import heads
        b.sheet(A, lambda x, y, z: -.10 - np.clip(z + 18.2, 0, 5) * .42, .3, lambda x, y, z: np.maximum(np.maximum(np.abs(x) - 10.5, -2 - y), np.maximum(z + 13.5, -24 - z)), (-11, -3, -24.5), (11, 12, -13), bpy.data.materials['skin'], colors=lambda P: heads.skin_colours(P, p, m))
        coat(.8, v=[(-7.6, -8), (7.6, -8), (5.0, -20), (0, -26), (-5.0, -20)]); b.add(smax(smax(A - .32, (np.abs(x) - 8).astype(np.float32), .1), (z + 20.5).astype(np.float32), .1), wool('lace', '#c4bdad', .3, .85, 2)); pearl = mat('pearl', '#d9d1c0', .22, coat=.6); S_ = smin(N, A, .3)
        for a_ in np.linspace(-1.2, 1.2, 31): q = b.surface(S_, .3, 6.2 * math.sin(a_), -17.4 - 3.0 * math.cos(a_) + 2.4 * abs(math.sin(a_)) ** 2 + 1.6); ball(q, .33, pearl, 1, 10)
    if kind == 'robe':
        coat(1.2); tr = wool('robe2' + col, p.get('trim', '#7a663a'), .25, .8, 1.5); hug = lambda x, y, z: up(x, y, z) + 1.6; T_ = [(7.4, -10), (4.6, -12), (-5.6, -46), (-1.4, -46), (6.4, -20)]; b.patch(JW, 1.45, .3, T_, tr, cut=hug); b.patch(JW, 1.75, .3, mir(T_), tr, cut=hug); b.add(smax(A - .45, (up(x, y, z) + .8).astype(np.float32), .1), sh)
    if uniform or p.get('boards'):
        bc = p.get('board', col); bm = wool('board' + bc, bc, .12, .8, 1.6, .3) if bc not in ('gold', 'silver') else mat('bullion' + bc, '#a07a36' if bc == 'gold' else '#a5a59e', .5, .85, bump=1, bscale=5); bx = [(9.6, -7.0), (15.6, -7.6), (17.0, -5.4), (15.6, -3.4), (9.6, -4.2)]; W = b.p['width'] * .5 + .5
        for s in (-1, 1): lo, hi = (9.2, -8.2, -24), (17.4, -2.8, -10.5); lo, hi = (lo, hi) if s > 0 else ((-hi[0], lo[1], lo[2]), (-lo[0], hi[1], hi[2])); b.sheet(JW, 1.32, .3, lambda x, y, z: np.maximum(poly2(np.abs(x), y, bx), -24 - z), lo, hi, bm, .11)
        def on_shoulder(px, py): i = int((px - b.f.lo[0]) / b.f.h); j = int((py - b.f.lo[1]) / b.f.h); k = np.nonzero(JW[i, j] - 1.5 < 0)[0]; return np.array([px, py, b.f.ax[2][k[-1]] + .1])
        if kind != 'navy' or p.get('boards'):
            for s in (-1, 1): [star(on_shoulder(s * (15.2 - i * 1.8), -5.4), .8, gold if bc != 'gold' else silver, 5, .3, True) for i in range(p.get('stars', 2))]; stud(on_shoulder(s * 10.4, -5.6) + [0, .05, 0], .38, brass)
        if kind != 'navy':
            fl = [(4.9, -30.0), (12.6, -29.6), (12.8, -31.9), (10.6, -32.4), (8.8, -33.5), (7.0, -32.6), (4.9, -32.3)]; b.patch(JW, 1.45, .26, fl, cl, True); b.patch(JW, 1.2, .26, [(5.2, -31), (12.4, -31), (12.5, -45), (5.2, -45)], cl, True, .12); b.patch(JW, 1.36, .24, [(7.8, -31), (9.8, -31), (9.9, -45), (7.8, -45)], cl, True, .12); [button(s * 8.8, -32.5, 1.62, .55) for s in (-1, 1)]
        else: [button(s * 5.4, zz, 1.2, .95) for s in (-1, 1) for zz in (-33, -40)]
        if p.get('tabs') and kind == 'closed':
            tc = p['tabs']; tm = wool('tab' + tc, tc, .08, .8, .8, .2) if tc not in ('gold', 'silver') else mat('bullion' + tc, '#a07a36' if tc == 'gold' else '#a5a59e', .5, .85, bump=1, bscale=5); S_ = smin(N, B, 1.6); b.patch(S_, 1.64, .16, [(1.1, -15.9), (3.9, -13.7), (5.6, -16.1), (4.0, -18.4), (1.6, -17.4)], tm, True, .08)
            for s in (-1, 1): star(b.surface(S_, 1.8, s * 3.4, -16.2), .62, gold if tc != 'gold' else silver, 5, .3)
        if p.get('tabs') and kind == 'open':
            tc = p['tabs']; b.patch(JW, lambda x, y, z: 1.80, .16, [(6.9, -15.4), (8.7, -15.6), (8.9, -18.6), (7.8, -19.0), (6.7, -18.4)], wool('tab' + tc, tc if tc[0] == '#' else '#7a1c1c', .08, .8, .8, .2), True, .08); [stud(b.surface(JW, 1.95, s * 7.8, -16.4), .42, gold) for s in (-1, 1)]
        rows = p.get('ribbons', 2)
        if rows:
            n = 3; x0, w_, z0, hh = -12.4, 7.6, -28.6, 1.15; off_ = int(rng.integers(8))
            def rc(P):
                u = (P[:, 0] - x0) / w_ * n; i = np.clip(u.astype(int), 0, n - 1); v = (P[:, 2] - z0) / hh; j = np.clip(v.astype(int), 0, rows - 1); fr = u - i; c = np.zeros((len(P), 3))
                for a in range(n):
                    for bb in range(rows): R = RIBBONS[(a * 3 + bb * 5 + off_) % 8]; k = (i == a) & (j == bb); s3 = np.where(np.abs(fr - .5) > .3, 0, np.where(np.abs(fr - .5) > .1, 1, 2)); C = np.array([lin(q) for q in R]); c[k] = C[s3[k]]
                edge = (np.abs(fr - .5) > .475) | (np.abs(v % 1 - .5) > .44); c[edge] *= .35; return c * .9
            b.patch(JW, 1.36, .24, [(x0, z0), (x0 + w_, z0), (x0 + w_, z0 + rows * hh), (x0, z0 + rows * hh)], mat('ribbon', attr='Col', rough=.75, bump=.3, bscale=9), colors=rc, h=.07, edge=.04)
        for i in range(p.get('medals', 0)): q = b.surface(JW, 1.75, -11.0 + i * 3.0, -35.4); (star(q, 1.5, [gold, silver][i % 2], [5, 8, 4][i % 3], .4) if i % 2 == 0 else stud(q, 1.1, gold))
        if p.get('order'): q = b.surface(smin(N, A, .3), 1.75, 0, -17.6); star(q, 1.3, gold, 4, .35); ball(q + [0, .28, 0], .45, mat('enamel', '#6e1a1a', .2, coat=.8), .5, 10)
        leather = lambda: mat('leather', '#2f1a10', .42, coat=.15, bump=.35, bscale=5); belt = lambda s_, half: (lambda x, y, z: np.maximum(np.abs(x * .74 + s_ * (z + 27) * .67) - half, -2 - y))
        if p.get('strap'): b.sheet(JW, 1.6, .26, belt(1, 1.25), (-19, -4, -46.5), (19, 12.5, -9), leather(), .16)
        if p.get('sash'): b.sheet(JW, 1.6, .22, belt(-1, 3.4), (-19, -4, -46.5), (19, 12.5, -9), wool('sash' + p['sash'], p['sash'], .05, .5, .8, .6), .16)
        if p.get('cords'):
            for sag, wd in ((8.5, .34), (14.5, .3)):
                T = np.linspace(0, 1, 70); ps = [b.surface(JW, 1.75, -17.2 + 15.8 * t, -22.6 - sag * (4 * t * (1 - t)) ** .8 * .62) for t in T]; f = Field((-21, -6, -36), (-.5, 12.5, -17), .13); f.path(ps, [wd * (1 + .22 * (i % 2)) for i in range(70)], .05); P, t, q = f.mesh(); mesh('cords', P, t, q, gold)
    if p.get('pin'): ball(b.surface(JW, 1.85, -6.6, -24.2), .62, mat('pin' + p['pin'], p['pin'], .3, coat=.6), .35, 12)

def hat(p, m):
    kind = p['cap']
    if not kind: return
    if kind == 'navycap' and not p.get('capcol'): p = {**p, 'capcol': '#141823', 'band': '#0b0d13'}
    c = p.get('capcol') or p['cloth'] or '#4d5034'; cl = wool('cap' + c, c, .18, fold=.35); bc = p.get('band', c); bm = wool('band' + bc, bc, .12, fold=.15); blk = mat('patent', '#0a0909', .55, coat=.03, bump=.12, bscale=.8); gold, silver = metal(), metal(kind='silver'); br = silver if p.get('metal') == 'silver' else gold; W = p['width']; fh = p['forehead'] * .5
    # the lower edge runs a finger above the eyebrows, lower at the back
    f = Field((-14.5, -16.5, 0), (14.5, 16, 17), .15); x, y, z = f.grid(); zb = z - (3.55 + fh + y * .10); rad = np.sqrt((x / (7.95 * W)) ** 2 + ((y + 1.1) / 10.35) ** 2); ang = np.arctan2(x, y + 1.1); pts = lambda g: np.stack(np.meshgrid(*g.ax, indexing='ij'), -1).reshape(-1, 3); SC = 8.8
    def shell(lo, hi, g=0.0, th=.22, r0=1.0): return smax((np.abs((rad - r0 - g * zb / 10) * SC) - th).astype(np.float32), np.broadcast_to(np.maximum(lo - zb, zb - hi), rad.shape[:2] + zb.shape[2:]).astype(np.float32), .1)
    def add(v, mt, cols=None): P, t, q = f.like(np.broadcast_to(v, f.v.shape).astype(np.float32)).mesh(); return mesh('cap', P, t, q, mt, True, cols)
    def visor(length=4.8, drop=38, mt=blk):
        g = Field((-9, 2.5, -4), (9, 16, 9), .08); X, Y, Z = g.grid(); a = math.radians(drop); inn = np.sqrt((X / (7.95 * W)) ** 2 + ((Y + 1.1) / 10.35) ** 2) - 1; out = np.sqrt((X / (8.05 * W)) ** 2 + (np.maximum(Y - 3.2, 0) / (6.0 + length)) ** 2) - 1; surf = Z - (3.75 + fh + Y * .10) + np.tan(a) * inn * 9.6 + (X / 8) ** 2 * .5; g.v = smax(smax(np.abs(surf) * math.cos(a) - .11, out.astype(np.float32) * 7, .1), np.maximum(-inn * 9, 3.0 - Y).astype(np.float32), .1).astype(np.float32); P, t, q = g.mesh(); mesh('visor', P, t, q, mt)
        rim = [np.array([8.05 * W * math.sin(t), 3.2 + (6.0 + length) * math.cos(t)]) for t in np.linspace(-1.25, 1.25, 50)]; g = Field((-9, 2.5, -4), (9, 16, 9), .09); g.path([(q[0], q[1], 3.75 + fh + q[1] * .10 - math.tan(a) * (math.hypot(q[0] / (7.95 * W), (q[1] + 1.1) / 10.35) - 1) * 9.6 - (q[0] / 8) ** 2 * .5) for q in rim], [.15] * 50, .05); P, t, q = g.mesh(); mesh('rim', P, t, q, mt)
    def front(zc, xx=0.0, r=1.0): return np.array([xx, -1.1 + 10.35 * r * math.sqrt(max(0, 1 - (xx / (7.95 * W * r)) ** 2)) + .25, 3.55 + fh + .9 + zc])
    def leaf(g, a, b_, w): g.cone(a, b_, w, w * .35, .03)
    def wreath(q, s_=1.0):
        g = Field(np.array(q) - [2.6, 1, 1.8], np.array(q) + [2.6, 1.2, 1.8], .06)
        for s in (-1, 1):
            for t in np.linspace(.2, 2.35, 10): c_ = np.array([q[0] + s * math.sin(t) * 1.45 * s_, q[1] - t * t * .05, q[2] - 1.05 * math.cos(t) * s_]); d = np.array([s * math.cos(t), 0, math.sin(t)]); n_ = np.array([s * math.sin(t), 0, -math.cos(t)]); leaf(g, c_, c_ + d * .42 + n_ * .28, .13); leaf(g, c_, c_ + d * .42 - n_ * .2, .13)
        P, t, k = g.mesh(); mesh('wreath', P, t, k, br)
    def eagle(q, s_=1.0):
        q = np.array(q, float); g = Field(q - [3.2, 1, 1.6], q + [3.2, 1, 1.6], .06); g.ell(q + [0, .05, 0], (.34 * s_, .26, .62 * s_), .1); g.ell(q + [.08, .1, .72 * s_], (.2, .2, .22), .1)
        for s in (-1, 1): [g.path(*curve([q + [s * .2, 0, .35 - i * .13], q + [s * (.9 + .1 * i), -.05, .55 - i * .2], q + np.array([s * (2.5 - i * .33) * s_, -.32, .42 - i * .27])], [.1, .11, .04], 4), .04) for i in range(5)]
        [g.cone(q + [0, 0, -.5], q + [s * .28, 0, -1.05], .1, .06, .05) for s in (-1, 0, 1)]; P, t, k = g.mesh(); mesh('eagle', P, t, k, br)
    def badge(zc, r0=1.0, s_=1.0):
        q = front(zc, 0, r0); n = p.get('badge', 'star'); en = lambda c_: mat('en' + c_, c_, .28, coat=.5)
        if n == 'redstar': star(q, 1.45 * s_, en('#7e1717'), 5, .35)
        elif n == 'star': star(q, 1.35 * s_, br, 5, .35)
        elif n == 'eagle': eagle(q, s_ * .85)
        elif n == 'round': stud(q, 1.15 * s_, br); ball(q + [0, .3, 0], .55 * s_, en(p.get('cock', '#1f3f7f')), .3, 12)
        else: wreath(q, s_ * .9); star(q + [0, .1, 0], .6 * s_, br, 5, .25)
    if kind in ('peaked', 'german', 'soviet', 'navycap'):
        rise, R, H = dict(german=(3.0, 1.36, 4.4), soviet=(1.0, 1.40, 3.3), navycap=(.9, 1.34, 3.5), peaked=(1.5, 1.33, 3.7))[kind]; add(shell(-.3, 4.0, th=.26, r0=1.02), bm); lift = np.clip((y + 11) / 21, 0, 1.1) ** 1.4 * rise; zt = zb - lift - (np.abs(x) / 10) ** 2 * -.35; g = np.clip((zt - 3.4) / (H + .001), 0, 1); prof = 1.03 + (R - 1.03) * np.sin(np.clip(g * 1.12, 0, 1) * np.pi / 2) ** .9; G = pts(f); nz = (noise(G * [1, 1, .6], .28, 4) * .30 + noise(G, .8, 7) * .08).reshape(f.v.shape); side = (rad - prof) * SC - nz * np.clip(g * 2.2, 0, 1); top = zt - 3.4 - H + (rad / R) ** 4 * .35 - nz * .7; crown = smax(side.astype(np.float32), top.astype(np.float32), .5); add(np.maximum(crown, 3.6 - zb), wool('cap' + p['captop'], p['captop'], .05, fold=.3) if p.get('captop') else cl)
        pipe = p.get('piping'); pm = wool('pipe' + (pipe or c), pipe or c, .08, fold=0); add(smax((np.hypot(side, top) - .19).astype(np.float32), -9 + 0 * rad, .05), pm); [add(np.hypot((rad - 1.05) * SC, zb - q) - .14, pm) for q in ((3.95, -.1) if pipe else (3.95,))]
        visor(4.6 if kind != 'german' else 4.4, 40); cord = br if p.get('cord', True) else blk; twist = .17 + .05 * np.sin(ang * 60 + zb * 9); drop_ = .55 - .25 * np.cos(ang * 1.0); [add(np.maximum(np.hypot((rad - 1.075) * SC, zb - h_ - drop_) - twist, 1.5 - y), cord) for h_ in (.15, .52)]; [stud(np.array([s * 8.2 * W, 2.0, 4.75 + fh]), .5, br) for s in (-1, 1)]
        if kind == 'german': wreath(front(1.6, 0, 1.03), .8); ball(front(1.6, 0, 1.03), .38, mat('cock', '#7a1717', .5), .4, 10); eagle(front(6.6, 0, 1.22), .95)
        elif kind == 'navycap': wreath(front(2.2, 0, 1.03), 1.15); ball(front(2.2, 0, 1.03), .5, br, .5, 10)
        else: badge(2.0 if kind == 'soviet' or p.get('badge') in ('redstar', 'round') else 4.9, 1.03 if kind == 'soviet' or p.get('badge') in ('redstar', 'round') else 1.13, 1.0)
        if kind == 'navycap' or p.get('oak'):
            g = Field((-8, 5, -3), (8, 16, 7), .08); a = math.tan(math.radians(40))
            for s in (-1, 1):
                for i in range(9): t = .10 + i * .115; ex_, ey_ = 8.05 * W * math.sin(t) * .88, 3.2 + (10.6) * math.cos(t) * .93; q = np.array([s * ex_, ey_, 3.75 + fh + ey_ * .1 - a * (math.hypot(ex_ / (7.95 * W), (ey_ + 1.1) / 10.35) - 1) * 9.6 - (ex_ / 8) ** 2 * .5 + .13]); d = np.array([s * math.cos(t), -math.sin(t) * 1.2, 0]); [g.cone(q, q + d * .55 + np.array([0, k_, 0]), .14, .07, .04) for k_ in (.4, -.4)]
            P, t, q = g.mesh(); mesh('oak', P, t, q, gold)
    elif kind == 'kepi':
        G = pts(f); nz = (noise(G, .4, 4) * .12).reshape(f.v.shape); hgt = 7.9 + y * .03; add(shell(-.3, 3.0, th=.28, r0=1.02), bm); add(smax(((rad - 1.02 + zb * .008) * SC - nz).astype(np.float32), (np.maximum(2.6 - zb, zb - hgt - (rad) ** 2 * -.25)).astype(np.float32), .25), wool('cap' + (p.get('captop') or c), p.get('captop') or c, .1, fold=.2)); visor(4.0, 34); [add(np.hypot((rad - 1.045) * SC, zb - h) - .15, br) for h in (3.2, 3.65, 4.1)]; [add(np.maximum(np.hypot((rad - 1.03) * SC, zb - .6) - .17, 1.5 - y), br)]; badge(1.9, 1.05, .8)
    elif kind == 'side':
        w = np.clip(1 - (zb - .5) / 10.6, .02, 1); G = pts(f); nz = (noise(G, .5, 4) * .16).reshape(f.v.shape); d = (np.sqrt((x / (8.05 * W * w ** .50)) ** 2 + ((y + 1.2) / 10.6) ** 2) - 1) * 5.0 - nz; hgt = 8.9 - ((y + 1) / 10.5) ** 2 * 1.3 - np.exp(-(x / 1.0) ** 2) * .8; add(smax(d.astype(np.float32), np.maximum(-.3 - zb, zb - hgt).astype(np.float32), .4), cl); add(smax((np.abs(d - .16) - .14).astype(np.float32), np.maximum(-.35 - zb, zb - 4.3 + np.exp(-((y - 9) / 3.0) ** 2) * 1.0).astype(np.float32), .1), bm); badge(4.7, .97, .8)
    elif kind == 'beret':
        g = Field((-17, -15, -1), (15, 14, 15), .16); X, Y, Z = g.grid(); g.ell((-3.4, -1.0, 7.7), (11.6, 11.6, 3.5), 0, R=rot(6, 0) @ rot(0, -20), full=True); g.ell((0, -1.1, 5.4), (8.0 * W, 10.4, 4.2), 1.6); G = pts(g); g.v = g.v - (noise(G, .22, 4) * .35 + noise(G, .6, 6) * .12).reshape(g.v.shape).astype(np.float32); g.v = smax(g.v, (3.6 + fh + Y * .10 - Z - np.clip(-X - 7, 0, 9) * .5).astype(np.float32), .4); P, t, q = g.mesh(); mesh('beret', P, t, q, cl); add(shell(-.35, .65, th=.18, r0=1.03), mat('leatherband', '#0d0b0a', .45, bump=.2, bscale=4)); badge(2.6, 1.08, 1.0)
    elif kind == 'fez': add(smax(((rad - 1.02 + zb * .022) * 8.2).astype(np.float32), np.broadcast_to(np.maximum(-.2 - zb, zb - 10.8), f.v.shape).astype(np.float32), .3), wool('fez', p.get('capcol', '#651414'), .1, fold=.15))
    elif kind == 'fur': G = pts(f); v = smax(((rad - 1.08 - zb * .006) * SC).astype(np.float32), np.broadcast_to(np.maximum(-.2 - zb, zb - 8.4), f.v.shape).astype(np.float32), 1.4); import heads; heads.fur(add(v + (noise(G, .9, 2) * .25).reshape(v.shape), wool('fur', p.get('capcol', '#2c2825'), .5, 1, 3, .5)), lin(p.get('capcol', '#2c2825')), np.random.default_rng(4), 1.1, 90000); badge(4.5, 1.2)
    elif kind == 'turban':
        g = Field((-13, -15, 0), (13, 14, 17), .15)
        for i in range(12): a = math.radians(-34 + i * 6.2); g.path([(math.cos(t) * (8.7 * W + .35 * math.sin(i * 1.7)), -1.0 + math.sin(t) * 10.4, 5.7 + i * .46 + math.sin(t) * math.sin(a) * 4.4 + abs(math.cos(t)) * .8) for t in np.linspace(0, 2 * np.pi, 40)], [1.05] * 40, .12)
        g.ell((0, -1.2, 8), (7.4, 9.4, 5), .8); P, t, q = g.mesh(); mesh('turban', P, t, q, wool('turban' + c, p.get('capcol', '#c4bba6'), .06, .9, .8, 1.2))
    elif kind == 'keffiyeh':
        g = Field((-17, -17, -26), (17, 13, 15), .2); X, Y, Z = g.grid(); g.ell((0, -1.4, 3.4), (8.5, 10.7, 8.8), 0, full=True); g.cone2((7.7, -3.5, 0), (10.8, -1.5, -25), 2.3, 4.4, 3); g.cone((0, -8, 2), (0, -10, -25), 6, 8, 3); G = pts(g); fl = np.sin(np.arctan2(X, Y + 3) * 15 + Z * .12 + noise(G, .15, 5).reshape(g.v.shape) * 3) * .45 * np.clip((3 - Z) / 6, 0, 1); g.v = (g.v + fl).astype(np.float32); inner = np.sqrt((X / 7.4) ** 2 + ((Z + 6) / 12.6) ** 2) - 1; g.v = smax(g.v, -np.maximum(inner * 7, 1.0 - Y).astype(np.float32), .4); inn = (np.sqrt((X / 7.9) ** 2 + ((Y + 1.1) / 10.1) ** 2 + ((Z - 2.8) / 8.6) ** 2) - 1) * 8; g.v = np.maximum(g.v, -inn).astype(np.float32); P, t, q = g.mesh(); mesh('kef', P, t, q, wool('kef', p.get('capcol', '#cbc4b4'), .05, .9, .6, .8)); [add(np.hypot((rad - 1.13) * SC, zb - 1.9 - h) - .55 - .05 * np.sin(ang * 50), wool('agal', '#0d0c0b', .3, .9, 3)) for h in (0, 1.1)]
    elif kind in ('homburg', 'topi'):
        G = pts(f); nz = (noise(G, .35, 4) * .15).reshape(f.v.shape); cr = np.maximum((rad - 1.03 + zb * .014) * SC - nz, np.maximum(-.3 - zb, zb - 9.4 + 1.7 * np.exp(-(x / 2.0) ** 2) + np.clip(-y - 2, 0, 9) * .12)); add(smax(cr.astype(np.float32), -9 + 0 * rad, .3), cl); add(shell(-.1, 3.2, th=.2, r0=1.06), mat('hatband', '#0d0d0e', .5, bump=.3, bscale=6)); br_ = smax((np.abs(zb + .1 - np.clip(np.abs(x) - 8.5, 0, 9) ** 2 * .2 + np.clip(np.abs(y) - 9, 0, 9) * .08) - .14).astype(np.float32), np.maximum((rad - 1.52) * 9, (1.0 - rad) * 9).astype(np.float32), .1); add(br_, cl); add(np.hypot((rad - 1.5) * 9, zb + .1 - np.clip(np.abs(x) - 8.5, 0, 9) ** 2 * .2 + np.clip(np.abs(y) - 9, 0, 9) * .08) - .24, cl)
