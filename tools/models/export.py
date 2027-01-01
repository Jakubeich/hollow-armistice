"""Light models for the map: blender -b --factory-startup -P export.py -- [folder] [names]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, kit, solid, machines as mc, troops as tr
from mathutils import Matrix, Vector
def soldier(pose, **k): return lambda: tr.man(pose, **k)
UNITS = {'infantry': soldier('walk'), 'infantry_b': soldier('walk2'), 'infantry_c': soldier('stand'), 'infantry_f': soldier('aim'), 'marine': soldier('walk', hat='beret'), 'marine_b': soldier('walk2', hat='beret'), 'para': tr.para, 'mountain': tr.mountain, 'cavalry': tr.cavalry, 'cavalry_b': lambda: tr.cavalry(1), 'truck': mc.truck, 'gun': lambda: tr.crew_gun(mc.field_gun), 'flak': lambda: tr.crew_gun(mc.flak_gun), 'light': lambda: mc.tank('light_tank', 'cannon_s2', 'turret_1'), 'medium': lambda: mc.tank('medium_tank', 'cannon_m2', 'turret_2'), 'heavy': lambda: mc.tank('heavy_tank', 'hv_l', 'turret_3'), 'destroyer_tank': lambda: mc.tank('medium_tank', 'hv_m2', 'casemate'), 'train': mc.locomotive}
for k in mc.PL: UNITS['air_' + k] = lambda k=k: mc.plane(k, ground=False)
for k in mc.SH: UNITS['ship_' + k] = lambda k=k: mc.ship(k)
def join(objs, name):
    """One mesh per material; props stay apart so they can spin."""
    dg = bpy.context.evaluated_depsgraph_get(); by = {}
    import numpy as np
    for o in objs:
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); n = len(me.vertices)
        if not n: continue
        by.setdefault(o.data.materials[0].name, []).append(o)
    with kit.window(): return merge(objs, name)
def merge(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.convert(target='MESH'); bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = name; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); return o
if __name__ == '__main__':
    a = kit.args(); out = a[0] if a else os.path.join(kit.ROOT, 'src/Client/assets/models'); os.makedirs(out, exist_ok=True)
    for n, f in UNITS.items():
        if len(a) > 1 and n not in a[1].split(','): continue
        kit.reset(); solid.FINE = mc.FINE = tr.FINE = False; solid.PROPS.clear(); f(); bpy.context.view_layer.update(); props = [(c, [o for o in b]) for c, b in solid.PROPS] if n.startswith('air_') else []; blades = {o for _, b in props for o in b}; body = join([o for o in bpy.context.scene.objects if o.type == 'MESH' and o not in blades], n); tris = 0
        for i, (c, b) in enumerate(props): p = join(b, f'prop{i}'); p.data.transform(Matrix.Translation(-Vector(c))); p.location = c; p.parent = body
        for o in bpy.context.scene.objects: o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles)
        with kit.window(): bpy.ops.export_scene.gltf(filepath=os.path.join(out, n + '.glb'), export_format='GLB', export_yup=True, export_apply=True, export_texcoords=False, export_animations=False, export_cameras=False, export_lights=False)
        print('DONE', n, tris, len(body.data.materials), flush=True)
