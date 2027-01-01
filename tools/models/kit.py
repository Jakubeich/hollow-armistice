"""Shared workshop: scene, materials, lights and rendering. Run by Blender in the background; see build.sh."""
import bpy, numpy as np, math, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

def reset(engine='CYCLES', samples=40, size=(512, 512), clear=True):
    bpy.ops.wm.read_homefile(use_empty=True); s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = size; s.render.film_transparent = clear; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'
    bpy.ops.preferences.addon_enable(module='cycles'); s.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'METAL'; pr.get_devices()
    for d in pr.devices: d.use = d.type == 'METAL'
    c = s.cycles; c.device = 'GPU'; c.samples = samples; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.max_bounces = 6; c.transparent_max_bounces = 8; c.use_adaptive_sampling = True; c.adaptive_threshold = 0.02; s.render.use_persistent_data = False; c.use_light_tree = False  # building the light tree sometimes never ends (Blender 5.2.3)
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; return s
def world(color, strength=1.0):
    b = bpy.context.scene.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*color, 1); b.inputs[1].default_value = strength
def lin(h):
    """Linear colour from #rrggbb."""
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]; return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)

def mat(name, color='#808080', rough=0.6, metal=0.0, sss=0.0, coat=0.0, sheen=0.0, attr=None, bump=0.0, bscale=60.0, spec=0.5, emit=None, detail=3.0, wear=0.0, wearcol='#b8b0a0'):
    """Principled material; attr takes the colour from the mesh, bump adds fine grain, wear lightens edges."""
    key = f'{name}'
    if key in bpy.data.materials: return bpy.data.materials[key]
    m = bpy.data.materials.new(key); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; I = b.inputs; c = lin(color) if isinstance(color, str) else color; I['Base Color'].default_value = (*c, 1); I['Roughness'].default_value = rough; I['Metallic'].default_value = metal; I['Specular IOR Level'].default_value = spec; I['Coat Weight'].default_value = coat; I['Coat Roughness'].default_value = 0.12; I['Sheen Weight'].default_value = sheen
    if sss: I['Subsurface Weight'].default_value = sss; I['Subsurface Radius'].default_value = (1.0, 0.36, 0.2); I['Subsurface Scale'].default_value = 0.35
    out = None
    if attr: a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = attr; out = a.outputs[0]
    if wear:
        g = nt.nodes.new('ShaderNodeNewGeometry'); r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = 0.52; r.color_ramp.elements[1].position = 0.62; nt.links.new(g.outputs['Pointiness'], r.inputs[0]); mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mm = nt.nodes.new('ShaderNodeMath'); mm.operation = 'MULTIPLY'; mm.inputs[1].default_value = wear; nt.links.new(r.outputs[0], mm.inputs[0]); nt.links.new(mm.outputs[0], mx.inputs[0])
        if out: nt.links.new(out, mx.inputs[6])
        else: mx.inputs[6].default_value = (*c, 1)
        mx.inputs[7].default_value = (*lin(wearcol), 1); out = mx.outputs[2]
    if out: nt.links.new(out, I['Base Color'])
    if bump:
        t = nt.nodes.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = bscale; t.inputs['Detail'].default_value = detail; co = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(co.outputs['Object'], t.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump; u.inputs['Distance'].default_value = 0.05; nt.links.new(t.outputs[0], u.inputs['Height']); nt.links.new(u.outputs[0], I['Normal'])
    if emit: I['Emission Color'].default_value = (*lin(emit[0]), 1); I['Emission Strength'].default_value = emit[1]
    return m

def mesh(name, v, tris, quads=None, material=None, smooth=True, colors=None):
    me = bpy.data.meshes.new(name); tris = np.asarray(tris, np.int32).reshape(-1, 3); quads = np.zeros((0, 4), np.int32) if quads is None else np.asarray(quads, np.int32).reshape(-1, 4); nt, nq = len(tris), len(quads); me.vertices.add(len(v)); me.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); me.loops.add(nt * 3 + nq * 4); me.loops.foreach_set('vertex_index', np.concatenate([tris.ravel(), quads.ravel()]).astype(np.int32)); me.polygons.add(nt + nq)
    me.polygons.foreach_set('loop_start', np.concatenate([np.arange(nt) * 3, nt * 3 + np.arange(nq) * 4]).astype(np.int32)); me.update(calc_edges=True); me.polygons.foreach_set('use_smooth', np.full(nt + nq, smooth))
    if colors is not None: a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[colors, np.ones(len(v))][:, :4].astype(np.float32).ravel())
    me.validate(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if material: me.materials.append(material)
    return o
def area(loc, target, power, size, color=(1, 1, 1)):
    l = bpy.data.lights.new('a', 'AREA'); l.energy = power; l.size = size; l.color = color; o = bpy.data.objects.new('a', l); bpy.context.scene.collection.objects.link(o); o.location = loc; aim(o, target); return o
def aim(o, target):
    from mathutils import Vector
    o.rotation_euler = (Vector(target) - Vector(o.location)).to_track_quat('-Z', 'Y').to_euler()
def camera(loc, target, lens=85, ortho=None):
    c = bpy.data.cameras.new('c'); c.lens = lens; c.clip_end = 5000; c.clip_start = 0.05
    if ortho: c.type = 'ORTHO'; c.ortho_scale = ortho
    o = bpy.data.objects.new('c', c); bpy.context.scene.collection.objects.link(o); o.location = loc; aim(o, target); bpy.context.scene.camera = o; return o
def window():
    """Operators called through the MCP server have no window of their own."""
    import contextlib; w = bpy.context.window_manager.windows; return bpy.context.temp_override(window=w[0]) if len(w) and not bpy.context.window else contextlib.nullcontext()
def render(path):
    os.makedirs(os.path.dirname(path), exist_ok=True); s = bpy.context.scene; s.render.filepath = path; bpy.ops.render.render(write_still=True)
def args(): return sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
