"""Machines are put together from solids: extruded plates, turned parts, tubes and lofted skins. Metres, +Y forward, +Z up.
FINE = True builds for pictures (bevels, many segments, worn paint), False builds light models for the map."""
import bpy, bmesh, numpy as np, math
import kit
FINE = True; GRAIN = 1.0; PROPS = []
PAL = dict(paint='#4f5039', paint2='#3a3c2a', cast='#4f5039', sand='#8a7a50', grey='#6d7579', navy='#77828a', deck='#8a6f4a', steeldeck='#4d555a', red='#6d241d', dark='#1d1e1c', track='#4a443b', rubber='#232322', metal='#8d9194', gun='#2c2e2f', wood='#5c4430', brass='#9c8650', glass='#26343a', canvas='#7c7350', white='#d5d2c6', skyb='#8fa3ad', green='#4a5236', prop='#1b1a18', yellow='#c99a2e', black='#141414', rust='#4c3326', copper='#a65d33', skin='#b98465', cloth='#6a6444', leather='#3f281a', concrete='#99948a', brick='#8a4a34', roof='#5a3228', slate='#3c4247', plaster='#c0b08c', plank='#8a6540', leaf='#3f5226', grass='#59662f', earth='#5b4630', lamp='#ffd98a', cream='#d9cfae', blue='#2f4668', horse='#4a2c1a', hay='#b99a4a')
ROUGH = dict(glass=.06, brass=.38, metal=.34, gun=.36, copper=.32, black=.4, prop=.5, rubber=.85, canvas=.95, cloth=.95, wood=.6, lamp=.5); METAL = dict(brass=1, metal=1, gun=.8, copper=1, track=.6, rust=.3)
WORN = {'cast', 'paint', 'paint2', 'sand', 'grey', 'navy', 'green', 'red', 'skyb', 'steeldeck'}
def M(n):
    c = PAL.get(n, n)
    if n == 'cast': c = PAL['paint']
    if n == 'cast' and not FINE: n = 'paint'
    if n in bpy.data.materials: return bpy.data.materials[n]
    if not FINE: m = kit.mat(n, c, ROUGH.get(n, .7), METAL.get(n, 0) * .6); return m
    if n == 'lamp': return kit.mat(n, c, emit=(c, 6.0))
    if n == 'glass': return kit.mat(n, c, .05, 0, coat=1.0, spec=.8)
    return surface(n, c)
DUST = '#8d7c5e'; SOIL = dict(top=1.3, much=1.0)
GRITTY = dict(canvas=(45, .35), cloth=(60, .35), leather=(30, .3), earth=(6, .6), concrete=(12, .4), brick=(8, .4), plaster=(9, .3), rust=(20, .5), cast=(16, .30), wood=(14, .2), track=(18, .4), rubber=(22, .25))
def surface(n, c):
    """A used surface: uneven colour, dirt in the corners, dust from the road, worn edges. Follows photographs of vehicles in service, where no two plates have the same shade."""
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; N, K = nt.nodes, nt.links; b = N['Principled BSDF']; I = b.inputs; G = GRAIN; painted = n in WORN; I['Metallic'].default_value = 0 if painted else METAL.get(n, 0); I['Specular IOR Level'].default_value = .35
    co = N.new('ShaderNodeTexCoord').outputs['Object']; geo = N.new('ShaderNodeNewGeometry')
    def noise_(scale, detail=6, rough=.65, stretch=None):
        t = N.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = scale / G; t.inputs['Detail'].default_value = detail; t.inputs['Roughness'].default_value = rough; v = co
        if stretch: q = N.new('ShaderNodeMapping'); q.inputs['Scale'].default_value = stretch; K.new(co, q.inputs['Vector']); v = q.outputs[0]
        K.new(v, t.inputs['Vector']); return t.outputs[0]
    def ramp(v, a, b_, lo=0.0, hi=1.0): r = N.new('ShaderNodeMapRange'); r.inputs[1].default_value = a; r.inputs[2].default_value = b_; r.inputs[3].default_value = lo; r.inputs[4].default_value = hi; r.interpolation_type = 'SMOOTHSTEP'; K.new(v, r.inputs[0]); return r.outputs[0]
    def calc(op, a, b_):
        q = N.new('ShaderNodeMath'); q.operation = op
        for k, x in enumerate((a, b_)):
            if isinstance(x, (int, float)): q.inputs[k].default_value = x
            else: K.new(x, q.inputs[k])
        return q.outputs[0]
    def mix(f, a, col, mode='MIX'):
        q = N.new('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = mode
        if isinstance(f, (int, float)): q.inputs[0].default_value = f
        else: K.new(f, q.inputs[0])
        for k, x in ((6, a), (7, col)):
            if isinstance(x, tuple): q.inputs[k].default_value = (*x, 1)
            else: K.new(x, q.inputs[k])
        return q.outputs[2]
    base = np.array(kit.lin(c) if isinstance(c, str) else c); T = lambda v: tuple(float(x) for x in np.clip(v, 0, 1)); g0 = noise_(1.1, 8, .7); out = mix(ramp(g0, .3, .7), T(base * .72), T(base * 1.22 + .004)); r0 = ROUGH.get(n, .62); rough = ramp(noise_(3.0), .3, .7, max(.03, r0 - .12), min(1, r0 + .14))
    if painted: out = mix(ramp(noise_(5, 5, .7, (1, 1, .08)), .58, .78, 0, .35), out, T(base * .55))
    if painted: out = mix(calc('MULTIPLY', ramp(noise_(15, 3, .5), .665, .69, 0, .8), ramp(noise_(1.7, 3), .50, .62)), out, T(base * .30 + .004))
    if n == 'walnut': out = mix(ramp(noise_(34, 9, .68, (5, .22, 5)), .36, .62), T(base * .38), T(base * 1.45)); out = mix(ramp(noise_(90, 4, .6, (6, .12, 6)), .56, .70, 0, .6), out, T(base * .25))
    if n == 'wood': out = mix(ramp(noise_(9, 8, .6, (9, .5, 9)), .35, .65), T(base * .55), T(base * 1.25))
    # dirt settles in the corners
    ao = N.new('ShaderNodeAmbientOcclusion'); ao.samples = 6; ao.inputs['Distance'].default_value = .16 * G; dirt = ramp(ao.outputs['AO'], .45, .92, .62, 0.0); out = mix(dirt, out, T(base * .16 + np.array([.010, .008, .006])))
    if painted or n in ('track', 'rubber', 'wood', 'tilt', 'boots', 'web', 'cloth', 'canvas', 'gun', 'cast', 'metal'):
        xyz = N.new('ShaderNodeSeparateXYZ'); K.new(co, xyz.inputs[0]); nz = N.new('ShaderNodeSeparateXYZ'); K.new(geo.outputs['Normal'], nz.inputs[0]); low = ramp(xyz.outputs[2], .05 * G, SOIL['top'] * G, 1, 0); flat = ramp(nz.outputs[2], .3, 1.0); d = calc('ADD', calc('MULTIPLY', low, .60 * SOIL['much']), calc('MULTIPLY', flat, .20)); d = calc('MULTIPLY', d, ramp(noise_(4.2, 9, .75), .40, .70, .05, 1.0)); out = mix(d, out, T(np.array(kit.lin(DUST)) * .50)); rough = calc('MAXIMUM', rough, calc('MULTIPLY', d, 1.3))
    if painted or n in ('gun', 'metal', 'track', 'wood'):
        bv = N.new('ShaderNodeBevel'); bv.samples = 4; bv.inputs['Radius'].default_value = .012 * G; dt = N.new('ShaderNodeVectorMath'); dt.operation = 'DOT_PRODUCT'; K.new(bv.outputs[0], dt.inputs[0]); K.new(geo.outputs['Normal'], dt.inputs[1]); e = ramp(dt.outputs['Value'], .996, .93, 0, 1); e = calc('MULTIPLY', e, ramp(noise_(7, 6, .8), .42, .62, .12, .85)); out = mix(e, out, T(base * 1.5 + .035) if painted else T(np.array([.30, .29, .27]) if n != 'wood' else base * 1.8))
    K.new(out, I['Base Color']); K.new(rough, I['Roughness']); sc, st = GRITTY.get(n, (9, .10)); u = N.new('ShaderNodeBump'); u.inputs['Strength'].default_value = st; u.inputs['Distance'].default_value = .02 * G; K.new(noise_(sc, 6, .6), u.inputs['Height']); K.new(u.outputs[0], I['Normal']); return m

def finish(name, bm, m, bevel=0.0, smooth=35):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.materials.append(M(m) if isinstance(m, str) else m); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(smooth))
    if FINE and bevel: b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 2; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(28); b.harden_normals = True
    return o
def loft(rings, m, bevel=0.0, caps=True, closed=True, smooth=35, name='loft'):
    bm = bmesh.new(); V = [[bm.verts.new(p) for p in r] for r in rings]; n = len(V[0])
    for a, b in zip(V, V[1:]):
        for i in range(n if closed else n - 1):
            q = [a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]]
            try: bm.faces.new(q)
            except ValueError: pass
    if caps and closed: bm.faces.new(V[0][::-1]); bm.faces.new(V[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); return finish(name, bm, m, bevel, smooth)
def side(pts, x0, x1, m, bevel=.02, inset=0.0):
    """Plate cut to an outline of (y, z) points, from x0 to x1; inset slopes the two sides."""
    P = np.array(pts, float); c = P.mean(0); Q = c + (P - c) * (1 - inset); return loft([[(x0, *p) for p in Q], [(x0 + (x1 - x0) * .12, *p) for p in P], [(x1 - (x1 - x0) * .12, *p) for p in P], [(x1, *p) for p in Q]] if inset else [[(x0, *p) for p in P], [(x1, *p) for p in P]], m, bevel)
def plan(pts, z0, z1, m, bevel=.02, scale=1.0, shift=(0, 0)):
    """Block standing on an outline of (x, y) points; scale narrows the top."""
    P = np.array(pts, float); c = P.mean(0); Q = c + (P - c) * scale + shift; return loft([[(*p, z0) for p in P], [(*p, z1) for p in Q]], m, bevel)
def box(c, s, m, bevel=.015, R=None):
    c = np.array(c, float); h = np.array(s, float) / 2; v = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; r = [[np.array([a * h[0], b * h[1], k * h[2]]) for a, b in v] for k in (-1, 1)]
    if R is not None: r = [[R @ p for p in q] for q in r]
    return loft([[c + p for p in q] for q in r], m, bevel)
def frame_(d):
    d = np.array(d, float); d /= np.linalg.norm(d); a = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [0, 1., 0]); a /= np.linalg.norm(a); return a, np.cross(d, a)
def seg(n): return n if FINE else max(6, min(12, n // 3))
def turn(a, b, prof, m, n=32, bevel=0.0, smooth=35, caps=True):
    """Turned part along a-b; prof lists (position 0..1 or beyond, radius)."""
    a, b = np.array(a, float), np.array(b, float); u, v = frame_(b - a); t = np.linspace(0, 2 * np.pi, seg(n), endpoint=False); return loft([[a + (b - a) * p + (u * math.cos(k) + v * math.sin(k)) * max(r, 1e-4) for k in t] for p, r in prof], m, bevel, caps, smooth=smooth)
def cyl(a, b, r, m, r2=None, n=24, bevel=0.0): return turn(a, b, [(0, r), (1, r if r2 is None else r2)], m, n, bevel)
def ball(c, r, m, n=20, squash=(1, 1, 1)):
    k = seg(n) // 2 + 2; t = np.linspace(0, 2 * np.pi, seg(n), endpoint=False); q = np.linspace(0.02, np.pi - .02, k); s = np.array(squash); return loft([[np.array(c) + np.array([math.sin(p) * math.cos(j), math.sin(p) * math.sin(j), math.cos(p)]) * r * s for j in t] for p in q], m, smooth=80)
def tube(pts, r, m, n=10):
    P = [np.array(p, float) for p in pts]; R = [r] * len(P) if np.isscalar(r) else r; rings = []; t = np.linspace(0, 2 * np.pi, n if FINE else 5, endpoint=False)
    for i, p in enumerate(P): d = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]; u, v = frame_(d); rings.append([p + (u * math.cos(k) + v * math.sin(k)) * R[i] for k in t])
    return loft(rings, m, smooth=60)
def body(sec, m, n=28, up=2.3):
    """sec: (y, half width, half height, centre z)."""
    t = np.linspace(0, 2 * np.pi, seg(n), endpoint=False); g = lambda a: math.copysign(abs(a) ** (2 / up), a); return loft([[(g(math.cos(k)) * w, y, z + g(math.sin(k)) * h) for k in t] for y, w, h, z in sec], m, smooth=70)
def rot(rx=0, ry=0, rz=0): from field import rot as r; return r(rx, ry, rz)
def both(f):
    f(1); f(-1)

def objects(): return list(bpy.context.scene.objects)
def stamp(f):
    """Builds a part once and gives back its finished mesh, to be placed many times."""
    old = set(objects()); f(); new = [o for o in objects() if o not in old]; bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); bm = bmesh.new(); mats = []
    for o in new:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); mt = o.data.materials[0]
        if mt not in mats: mats.append(mt)
        k = mats.index(mt); me.polygons.foreach_set('material_index', [k] * len(me.polygons)); bm.from_mesh(me); bpy.data.meshes.remove(me)
    out = bpy.data.meshes.new('part'); bm.to_mesh(out); bm.free(); [out.materials.append(x) for x in mats]; out.set_sharp_from_angle(angle=math.radians(40))
    for o in new: bpy.data.objects.remove(o)
    return out
def put(me, p, R=None, s=1.0):
    from mathutils import Matrix
    o = bpy.data.objects.new('put', me); bpy.context.scene.collection.objects.link(o); q = np.eye(4); q[:3, :3] = (np.eye(3) if R is None else R) * np.array(s); q[:3, 3] = p; o.matrix_world = Matrix(q.tolist()); return o
def moved(f, p=(0, 0, 0), R=None, s=1.0):
    """Runs a builder and moves everything it made."""
    from mathutils import Matrix
    old = set(objects()); f(); q = np.eye(4); q[:3, :3] = (np.eye(3) if R is None else R) * np.array(s); q[:3, 3] = p; q = Matrix(q.tolist()); bpy.context.view_layer.update()
    for o in objects():
        if o not in old: o.matrix_world = q @ o.matrix_world
def text(t, p, R, size, m='white', off=.003):
    """Stencilled marking."""
    if not FINE: return
    c = bpy.data.curves.new('t', 'FONT'); c.body = t; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.extrude = off; o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); me.materials.clear(); me.materials.append(M(m)); return put(me, p, R)
def wheel(c, r, w, m='paint', tyre=True, spokes=0, holes=6):
    """Wheel standing across X."""
    c = np.array(c, float); a, b = c - [w / 2, 0, 0], c + [w / 2, 0, 0]
    if spokes:
        turn(a, b, [(0, r * .88), (0, r), (1, r), (1, r * .88)], 'metal', 40); [cyl(c, c + np.array([0, math.cos(k) * r * .9, math.sin(k) * r * .9]), r * .055, 'wood', n=8) for k in np.arange(spokes) * 2 * np.pi / spokes]; cyl(a - [w * .3, 0, 0], b + [w * .3, 0, 0], r * .17, 'paint', n=16); return
    k0 = .66 if tyre is True else .84
    if tyre: turn(a, b, [(0, r * k0), (.0, r * .90), (.14, r), (.86, r), (1, r * .90), (1, r * k0)], 'rubber', 40, caps=False)
    turn(a, b, [(.12, r * .1), (.1, r * .28), (.22, r * .34), (.22, r * .56), (.04, r * (.7 if tyre is True else .86 if tyre else .97)), (.96, r * (.7 if tyre is True else .86 if tyre else .97)), (.78, r * .56), (.78, r * .34), (.9, r * .28), (.88, r * .1)], m, 32)
    if FINE:
        for s in (0, 1): [ball(a + (b - a) * (.13 if not s else .87) + np.array([0, math.cos(k), math.sin(k)]) * r * .2, r * .035, 'gun', 8) for k in np.arange(holes) * 2 * np.pi / holes]
def track(pts, x, w, m='track', pitch=.13, t=.045):
    """Tread running round an outline of (y, z) points."""
    P = np.array(pts + [pts[0]], float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; n = int(L[-1] / pitch) if FINE else 0; at = lambda s: np.array([np.interp(s % L[-1], L, P[:, i]) for i in (0, 1)])
    if FINE:
        for i in range(n): p = at(i * L[-1] / n); q = at((i + .86) * L[-1] / n); d = q - p; l = np.linalg.norm(d); k = np.array([d[1], -d[0]]) / l; c = (p + q) / 2; R = rot(math.degrees(math.atan2(d[1], d[0]))); box((x, *c), (w, l, t), m, .008, R); box((x, *(c + k * t * .75)), (w * .92, l * .25, t * .7), m, .004, R)
    else:
        o = P[:-1]; c = o.mean(0); inn = c + (o - c) * .86; loft([[(x + s * w / 2, *p) for p in o] for s in (-1, 1)], m)
def around(circles, n=9):
    """Belt outline round circles (y, z, r) given in order, outside on the right-hand side."""
    out = []
    for i, (y, z, r) in enumerate(circles):
        a, b = circles[i - 1], circles[(i + 1) % len(circles)]; d0 = np.array([y - a[0], z - a[1]]); d1 = np.array([b[0] - y, b[1] - z]); k0 = math.atan2(-d0[0], d0[1]); k1 = math.atan2(-d1[0], d1[1])
        while k1 < k0: k1 += 2 * np.pi
        if k1 - k0 > 1.6 * np.pi: k1 = k0
        out += [(y + r * math.cos(k), z + r * math.sin(k)) for k in np.linspace(k0, k1, n if FINE else 4)]
    return out
def rivets(a, b, n, m='gun', r=.012):
    if FINE: [ball(np.array(a) + (np.array(b) - np.array(a)) * i / (n - 1), r, m, 6) for i in range(n)]

# ------------------------------------------------------------------ stage
def border(path, w=.05):
    """Lets the ground of a diorama die away before it meets the edge of the picture."""
    im = bpy.data.images.load(path, check_existing=False); im.colorspace_settings.name = 'Non-Color'; b, h = im.size; p = np.empty(b * h * 4, np.float32); im.pixels.foreach_get(p); p = p.reshape(h, b, 4); y, x = np.mgrid[:h, :b] + .5; t = np.clip(np.minimum(np.minimum(x, b - x) / b, np.minimum(y, h - y) / h) / w, 0, 1); p[..., 3] *= t * t * (3 - 2 * t); im.pixels.foreach_set(p.ravel()); im.file_format = 'WEBP'; im.save(filepath=path, quality=90); bpy.data.images.remove(im)
def soften(path, room=.2):
    """Lets the shadow on the ground fade out before the edge of the picture. The shadow is the only thing that is see-through."""
    im = bpy.data.images.load(path, check_existing=False); im.colorspace_settings.name = 'Non-Color'; w, h = im.size; p = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(p); p = p.reshape(h, w, 4); x = np.minimum(np.arange(w), np.arange(w)[::-1]) / (h * room); y = np.minimum(np.arange(h), np.arange(h)[::-1]) / (h * room); f = np.clip(np.minimum(x[None, :], y[:, None]), 0, 1); f = f * f * (3 - 2 * f)
    p[..., 3] = np.where((p[..., 3] < .97) & (p[..., :3].max(-1) < .12), p[..., 3] * f, p[..., 3]); im.pixels.foreach_set(p.ravel()); im.file_format = 'WEBP'; im.save(filepath=path, quality=90); bpy.data.images.remove(im)
def daylight(right, up, d, key=1.0, tint=(1, .95, .86)):
    """Open sky for the reflections, brown ground below the horizon and a sun over the left shoulder, as on a photograph taken outdoors."""
    w = bpy.context.scene.world; nt = w.node_tree; N, K = nt.nodes, nt.links; bg = N['Background']; co = N.new('ShaderNodeTexCoord'); z = N.new('ShaderNodeSeparateXYZ'); K.new(co.outputs['Generated'], z.inputs[0]); r = N.new('ShaderNodeValToRGB'); e = r.color_ramp; mr = N.new('ShaderNodeMapRange'); mr.inputs[1].default_value = -1; mr.inputs[2].default_value = 1; K.new(z.outputs[2], mr.inputs[0]); K.new(mr.outputs[0], r.inputs[0]); e.elements[0].position = 0; e.elements[0].color = (.045, .037, .028, 1); e.elements[1].position = 1; e.elements[1].color = (.22, .31, .46, 1)
    for p, c in ((.47, (.10, .085, .065)), (.505, (.86, .88, .90)), (.62, (.55, .64, .76))): q = e.elements.new(p); q.color = (*c, 1)
    K.new(r.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = .62 * key
    def lamp(v, power, angle, col): from mathutils import Vector; l = bpy.data.lights.new('sun', 'SUN'); l.energy = power; l.angle = math.radians(angle); l.color = col; o = bpy.data.objects.new('sun', l); bpy.context.scene.collection.objects.link(o); o.rotation_euler = Vector(v).to_track_quat('Z', 'Y').to_euler()
    lamp(right * -.80 + up * .95 + d * .60, 4.8 * key, 2.0, tint); lamp(right * .9 + up * .55 - d * .8, 1.3 * key, 12, (.85, .92, 1))
def stage(size, path, az=62, el=17, fit=.95, floor=True, samples=32, key=1.0, turnz=0.0, sun=(1, .95, .86), pad=(0, 0), ground=.70, base=None):
    """Frames everything in the scene from the given side and renders it with a soft shadow on a clear background."""
    from mathutils import Vector, Matrix
    s = bpy.context.scene; bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); P = []
    for o in s.objects:
        if o.type in ('MESH',) and o.data.vertices: k = np.zeros(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', k); k = k.reshape(-1, 3); k = k * [ground, ground, 1] if o.name.split('.')[0] in ('island', 'waterw') else k; P.append(k @ np.array(o.matrix_world.to_3x3()).T + np.array(o.matrix_world.translation))
        if o.get('reach'): P.append(np.array([list(o['reach'])]))
    P = np.concatenate(P); lo, hi = P.min(0), P.max(0); c = (lo + hi) / 2; R = np.linalg.norm(hi - lo) / 2; a, e = math.radians(az), math.radians(el); d = np.array([math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)]); right = np.array([-math.cos(a), math.sin(a), 0]); up = np.cross(d, -right) * -1; up = up if up[2] > 0 else -up
    u, v = P @ right, P @ up; cu, cv = (u.max() + u.min()) / 2, (v.max() + v.min()) / 2; w, h = np.ptp(u), np.ptp(v); W, H = size; sc = max(w / W, h / H) / fit * max(W, H); mid = c + right * (cu - c @ right) + up * (cv - c @ up); kit.camera(mid + d * R * 6, mid, ortho=sc)
    daylight(right, up, d, key, sun)
    if floor: me = kit.mesh('floor', np.array([[-9, -9, 0], [9, -9, 0], [9, 9, 0], [-9, 9, 0]]) * R + [c[0], c[1], lo[2] if base is None else base], [], [(0, 1, 2, 3)], kit.mat('floor', '#777777', 1), False); me.is_shadow_catcher = True
    s.render.resolution_x, s.render.resolution_y = size; s.cycles.samples = samples; s.view_settings.look = 'AgX - Medium High Contrast'; s.render.image_settings.file_format = 'WEBP'; s.render.image_settings.color_mode = 'RGBA'; s.render.image_settings.quality = 90; kit.render(path); soften(path) if floor else border(path)
