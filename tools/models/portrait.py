"""Renders busts: blender -b --factory-startup -P portrait.py -- <json with people> <output folder> [width]"""
import sys, os, json, time, math, zlib; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, kit, heads, wear, likeness

BACK = ['#4a4438', '#3f443c', '#4c4034', '#3b4149', '#4a4434', '#3a423c']
def bust(P):
    rng = np.random.default_rng(zlib.crc32(P['name'].encode())); hf, p, m = heads.head(P); v, tri, quad = hf.mesh(); v = v.astype(np.float32); tris = np.r_[tri, quad[:, [0, 1, 2]], quad[:, [0, 2, 3]]]
    v = heads.lines(v.astype(np.float64), hf.grad(v), p, m)
    v = (v + np.stack([heads.noise(v, .10, int(rng.integers(999))) * .16, heads.noise(v, .13, int(rng.integers(999))) * .10, heads.noise(v, .12, int(rng.integers(999))) * .12], -1)).astype(np.float32)
    if p['cap'] and p['cap'] != 'keffiyeh': k = np.clip((v[:, 2] - 4.9) / 2, 0, 1)[:, None] * .09; v = (v + (np.array([0, -1.1, 4.5]) - v) * k).astype(np.float32)     # the crown is hidden inside the cap
    keep = v[:, 2] > -18.8; skin = heads.skin_material(); kit.mesh('head', v, tris[keep[tris].all(1)], None, skin, True, heads.skin_colours(v, p, m)); heads.eyeballs(p, m, kit.mat('eye', rough=.09, attr='Col', coat=.35, spec=.35)); heads.grow(hf, v, tris, p, m, rng)
    if p['glasses']: glasses(p, m, hf)
    bare = set(bpy.context.scene.objects); wear.hat(p, m); hats = set(bpy.context.scene.objects) - bare
    if P.get('bend') or P.get('pitch') or P.get('roll'): likeness.bend_scene(*P.get('bend', ([], [], [0] * 5)), P.get('pitch', 0), P.get('roll', 0), 2 if p['hair'] in ('woman', 'updo', 'bun', 'long') else int(p['hair'] in ('pomp', 'wave', 'curly', 'brush', 'fringe')))
    # the peak may shade the eyes, not hide them
    low = lambda o: min((c.co.z for c in o.data.vertices), default=9.0); peak = [low(o) for o in hats if o.name.startswith('visor')]; eyes = [np.mean([c.co.z for c in o.data.vertices]) for o in bpy.context.scene.objects if o.name.startswith('eye') and o.type == 'MESH']
    if peak and eyes:
        up = float(np.clip(max(eyes) + 1.25 - min(peak), 0, 1.5))
        if os.environ.get('SAY'): print('PEAK', P['file'], round(min(peak) - max(eyes), 2), round(up, 2), flush=True)
        for o in hats: o.location.z += up
    # the throat steps back behind the collar
    h = bpy.data.objects['head'].data.vertices; q = np.zeros(len(h) * 3, np.float32); h.foreach_get('co', q); q = q.reshape(-1, 3); q[:, 1] -= np.clip((-13.2 - q[:, 2]) / 1.6, 0, 1) * np.clip((q[:, 1] + 3) / 4, 0, 1) * (2.4 if p['hair'] not in ('woman', 'bun', 'updo') else .3); h.foreach_set('co', q.ravel())
    mine = set(bpy.context.scene.objects); wear.dress(hf, p, m, rng)
    # a finger or two of the throat show between the jaw and the collar
    for o in bpy.context.scene.objects:
        if o not in mine and o.parent is None: o.location.z += .5
    return p, m, rng
def glasses(p, m, hf):
    from field import Field
    r = 1.95 if p['glasses'] != 'pince' else 1.7; g = Field((-9.5, -3, -4), (9.5, 13.5, 4), .055); y = m['ey'] + 2.55; ex = m['ex'] + .05; w = .085 if p['glasses'] != 'horn' else .24
    # the rims stand clear of the brow and the cheek of this very face
    a = np.linspace(0, 2 * np.pi, 33); rim = np.c_[ex + np.cos(a) * r, -np.abs(np.cos(a) * r + ex - 1) * .10, -.15 + np.sin(a) * r]
    while y < m['ey'] + 4.2 and hf.at((rim + [0, y, 0]).astype(np.float32)).min() < w + .10: y += .08
    for s in (-1, 1):
        if p.get('monocle') and s < 0: continue
        g.path([(s * ex + math.cos(a) * r * (1.08 if p['glasses'] == 'horn' else 1), y - abs(math.cos(a) * r + ex - 1) * .10, -.15 + math.sin(a) * r * (.88 if p['glasses'] == 'horn' else 1)) for a in np.linspace(0, 2 * np.pi, 33)], [w] * 33, .02)
        if p['glasses'] not in ('pince',) and not p.get('monocle'): g.path(*heads.curve([(s * (ex + r), y - .35, .1), (s * (ex + r + .7), y - 1.3, .2), (s * 6.95 * p['width'], y - 5.5, .3), (s * 7.5 * p['width'], .3, .45), (s * 7.75 * p['width'], -1.8, .5)], [w, w * .9, w * .8, w * .7, w * .7]), .02)
        n = 28; a = np.linspace(0, 2 * np.pi, n, endpoint=False); q = np.c_[s * ex + np.cos(a) * r, np.full(n, y - .1), -.15 + np.sin(a) * r]; gm = kit.mat('lens', '#ffffff', .02); gm.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value = .035 if p['glasses'] != 'dark' else .93; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.02, .02, .02, 1) if p['glasses'] == 'dark' else (0, 0, 0, 1); kit.mesh('lens', np.r_[q, [[s * ex, y + .12, -.15]]], [(i, (i + 1) % n, n) for i in range(n)], None, gm)
    if not p.get('monocle'): g.path([(-(ex - r) , y - .05, .25), (0, y + .5, .55), (ex - r, y - .05, .25)], [w] * 3, .02)
    P, t, q = g.mesh(); kit.mesh('frame', P, t, q, kit.mat('gold', '#94743c', .32, 1.0) if p['glasses'] != 'horn' and p['glasses'] != 'dark' else kit.mat('hornrim', '#1c120b', .25, coat=.6))
def studio(p, rng):
    from mathutils import Matrix
    root = bpy.data.objects.new('root', None); bpy.context.scene.collection.objects.link(root)
    for o in list(bpy.context.scene.objects):
        if o is not root and o.parent is None: o.parent = root
    root.rotation_euler = (0, 0, math.radians(p['yaw'])); bc = p.get('back') or BACK[int(rng.integers(len(BACK)))]; s = 1 if p['yaw'] >= 0 else -1
    # a painted studio backdrop, lit behind the shoulder and falling off to the corners
    kit.mesh('wall', np.array([[-150, -75, -120], [150, -75, -120], [150, -75, 120], [-150, -75, 120]]), [], [(3, 2, 1, 0)], kit.mat('wall' + bc, bc, .95, bump=.4, bscale=.03, detail=5), False); kit.world((.05, .055, .065), .40)
    hat = p['cap'] not in ('', 'side', 'beret'); up = 1.9 if hat else .6 if p['cap'] else 0
    kit.area((-66 * s, 58, 66 if not hat else 30), (0, 0, -4), 128000 if not hat else 86000, 18, (1, .965, .92)); kit.area((80 * s, 60, 6 if not hat else -4), (0, 0, -4), 9500 if not hat else 14000, 70, (.90, .94, 1)); kit.area((44 * s, -46, 40), (0, 0, -2), 16000, 30, (1, .95, .88)); kit.area((-20 * s, -30, 0), (24 * s, -75, 0), 26000, 30, (1, .93, .82)); kit.camera((0, 190, -2 + up), (0, 0, -5.9 + up), 176 if not hat else 158); bpy.context.scene.view_settings.exposure = .34
def shoot(P, path, w=330):
    # on the processor: a few seconds slower, but the graphics card would take 4.5 GB of memory instead of 1.7
    s = kit.reset(samples=64, size=(w, w * 4 // 3), clear=False); s.cycles.device = 'CPU'; s.render.image_settings.file_format = 'WEBP'; s.render.image_settings.color_mode = 'RGB'; s.render.image_settings.quality = 88; p, m, rng = bust(P); studio(p, rng)
    if P.get('clay'):
        # nobody holds the office: a plain clay bust in the dark
        bpy.context.view_layer.material_override = kit.mat('clay', P['clay'], .9, bump=.2, bscale=1.2); s.view_settings.exposure = -.1
    kit.render(path); bpy.context.view_layer.material_override = None
if __name__ == '__main__':
    a = kit.args(); W = int(os.environ.get("PW", 312))
    part = next((x.split('=')[1].split('/') for x in a if x.startswith('part=')), (0, 1)); a = [x for x in a if not x.startswith('part=')]; left = next((int(x[5:]) for x in a if x.startswith('most=')), 9999); os.makedirs(a[1], exist_ok=True)
    for P in json.load(open(a[0], encoding='utf-8'))[int(part[0])::int(part[1])]:
        f = os.path.join(a[1], P['file'] + '.webp')
        if os.path.exists(f) and '--again' not in a: continue
        if left == 0: print('MORE', flush=True); break
        left -= 1; t = time.time(); shoot(P, f, W); print('PORTRAIT', P['name'], round(time.time() - t, 1), flush=True)
