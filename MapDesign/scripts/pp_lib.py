"""Library: imports each pack FBX once and creates light instances."""
import bpy, os, json, math
from mathutils import Matrix, Vector

ROOT = r"C:\MyProjects\BlacksmithVR"
PACK = os.path.join(ROOT, "Assets", "PurePoly", "Mining_Pack")
OUT = os.path.join(ROOT, "MapDesign")
CACHE = {}

def palette_mat():
    m = bpy.data.materials.get("PP_Palette")
    if m: return m
    m = bpy.data.materials.new("PP_Palette"); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(os.path.join(PACK, "Textures", "PP_Color_Palette.png"))
    t.interpolation = "Closest"
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.9
    return m

def mesh(name):
    """FBX mesh (name without 'PP_' and extension also accepted), transform applied."""
    key = name if name.lower().endswith(".fbx") else "PP_%s.fbx" % name
    if key in CACHE: return CACHE[key]
    path = os.path.join(PACK, "Meshes", key)
    if not os.path.exists(path):
        CACHE[key] = None; return None
    before = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    parts = []
    for o in new:
        if o.type == "MESH":
            me = o.data.copy(); me.transform(o.matrix_world); parts.append(me)
    for o in new: bpy.data.objects.remove(o)
    if not parts:
        CACHE[key] = None; return None
    if len(parts) > 1:
        import bmesh
        bm = bmesh.new()
        for p in parts: bm.from_mesh(p)
        bm.to_mesh(parts[0]); bm.free()
    me = parts[0]; me.name = key[:-4]
    me.materials.clear(); me.materials.append(palette_mat())
    for poly in me.polygons: poly.material_index = 0
    CACHE[key] = me
    return me

# Unity (x,y,z) -> Blender (-x,-z,y)
C = Matrix(((-1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1)))

def from_unity(row12):
    M = Matrix((row12[0:4], row12[4:8], row12[8:12], (0,0,0,1)))
    return C @ M @ C.inverted()

def new_scene(name):
    old = bpy.data.scenes.get(name)
    if old:
        bpy.data.batch_remove(list(old.collection.all_objects))
        sc = old
    else:
        sc = bpy.data.scenes.new(name)
    bpy.context.window.scene = sc
    return sc

def put(sc, name, loc=(0,0,0), rz=0.0, scale=1.0, matrix=None):
    me = mesh(name)
    if me is None: return None
    o = bpy.data.objects.new(me.name, me)
    if matrix is not None: o.matrix_world = matrix
    else:
        o.location = loc; o.rotation_euler = (0,0,math.radians(rz))
        o.scale = (scale,)*3 if isinstance(scale,(int,float)) else scale
    sc.collection.objects.link(o)
    return o

def light(sc, kind, loc, color, energy, radius=0.2):
    l = bpy.data.lights.new(kind, kind); l.color = color; l.energy = energy
    if kind == "POINT": l.shadow_soft_size = radius
    o = bpy.data.objects.new(kind, l); o.location = loc; sc.collection.objects.link(o)
    return o

def setup_sky(sc, sky=(0.35,0.55,0.8), strength=0.7, sun=3.0, sun_color=(1,0.93,0.8), sun_rot=(50,10,35)):
    w = bpy.data.worlds.get("W_"+sc.name) or bpy.data.worlds.new("W_"+sc.name)
    w.use_nodes = True
    bg = w.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (*sky,1); bg.inputs["Strength"].default_value = strength
    sc.world = w
    o = light(sc, "SUN", (0,0,100), sun_color, sun)
    o.rotation_euler = tuple(math.radians(a) for a in sun_rot)
    sc.view_settings.view_transform = "Standard"

def shot(sc, file, pos, target, lens=35, res=(1280,800), ortho=None):
    cam = bpy.data.cameras.new("cam"); cam.lens = lens; cam.clip_end = 5000
    if ortho: cam.type = "ORTHO"; cam.ortho_scale = ortho
    o = bpy.data.objects.new("cam", cam); sc.collection.objects.link(o)
    o.location = pos
    o.rotation_euler = (Vector(target)-Vector(pos)).to_track_quat("-Z","Y").to_euler()
    sc.camera = o
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.image_settings.file_format = "JPEG"
    sc.render.filepath = os.path.join(OUT, "renders", file)
    bpy.context.window.scene = sc
    bpy.ops.render.render(write_still=True)
