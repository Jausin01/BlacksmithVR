"""Temporary scenes to audit and redesign the forge yard. Nothing here is saved in the .blend."""
import bpy, math
from mathutils import Vector, Matrix
import pp_lib as pp

CENTRE = Vector((-10.5, -34.5, 0))   # forge yard of the final map; the player faces west

def snapshot(name, hide=()):
    """a copy of the final map around the yard, without the objects whose mesh name is in hide"""
    old = bpy.data.scenes.get(name)
    if old: bpy.data.scenes.remove(old)
    src = bpy.data.scenes["Mapa_Final"]
    sc = bpy.data.scenes.new(name)
    sc.world = src.world
    sc.view_settings.view_transform = "Standard"
    for o in src.collection.all_objects:
        d = (o.matrix_world.translation - CENTRE).xy.length
        if o.type == "LIGHT" and o.data.type == "POINT" and d > 14: continue
        if o.type == "MESH" and o.data.name.startswith("PP_") and d > 45: continue
        if o.data and d < 6 and o.data.name.startswith(hide) and hide: continue
        sc.collection.objects.link(o)
    bpy.context.window.scene = sc
    sc.eevee.taa_render_samples = 24
    return sc

def view(sc, file, pos, target, lens=24, res=(1280, 800), ortho=None):
    pp.shot(sc, "forge/" + file, pos, target, lens=lens, res=res, ortho=ortho)

def standard_views(sc, tag):
    c = CENTRE
    view(sc, tag + "_top.jpg", (c.x - 0.4, c.y, 40), (c.x - 0.4, c.y + 0.01, 0), ortho=10.5, res=(1000, 1000))
    view(sc, tag + "_player.jpg", c + Vector((1.0, 0.0, 1.62)), c + Vector((-1.3, 0.0, 0.65)), lens=18)
    view(sc, tag + "_wide.jpg", c + Vector((5.2, -4.6, 3.6)), c + Vector((-1.2, 0.3, 0.6)), lens=28)

def pieces_sheet():
    sc = pp.new_scene("Forge_pieces")
    names = ["Furnace_01", "Furnace_02", "Furnace_03", "Quenching_Trough_01", "Quenching_Trough_02",
             "Water_01", "Water_02", "Barrel_03", "Barrel_04", "Bucket_02", "Chimney_01", "Well_02"]
    sizes = {}
    for i, n in enumerate(names):
        me = pp.mesh(n)
        if me is None: sizes[n] = None; continue
        mn = Vector(map(min, zip(*[v.co for v in me.vertices]))); mx = Vector(map(max, zip(*[v.co for v in me.vertices])))
        sizes[n] = [round(a, 2) for a in mx - mn]
        s = min(2.2, 3.0 / max(mx - mn))
        mid = (mn + mx) / 2
        cx, cy = (i % 4) * 4.0, -(i // 4) * 5.0
        pp.put(sc, n, (cx - mid.x * s, cy - mid.y * s, -mn.z * s), 0, s)
        cu = bpy.data.curves.new("t", "FONT"); cu.body = n; cu.size = 0.32; cu.align_x = "CENTER"
        t = bpy.data.objects.new("t", cu); t.location = (cx, cy - 2.2, 0.05); sc.collection.objects.link(t)
    pp.setup_sky(sc, sky=(0.5, 0.55, 0.65), strength=0.8, sun=2.5)
    view(sc, "pieces.jpg", (6, -22, 17), (6, -5, 0.5), lens=50, res=(1600, 1200))
    return sizes

# ---------- redesign ----------
# Local frame of the player standing in the yard: x right, y forward (west on the map).
import random
import forge_area as fa
import build_map as bm
import bmesh

OLD = ("PP_Furnace", "PP_Anvil", "PP_Tree_Trunk_01", "PP_Hammer", "PP_Quenching", "PP_Bellows", "PP_Barrel_02",
       "PP_Charcoal", "PP_Bucket", "PP_Forging", "PP_Wooden_Table_02", "PP_Bar_", "PP_Grinding", "PP_Tool_Holder")

def cleared(name):
    sc = snapshot(name)
    for o in list(sc.collection.objects):
        if not o.data or (o.matrix_world.translation - CENTRE).xy.length > 5.5: continue
        small_box = o.type == "MESH" and o.data.name.startswith("m") and max(o.dimensions) < 1.0
        glow = o.type == "LIGHT" and o.data.type == "POINT" and (o.matrix_world.translation - CENTRE).xy.length < 2.5
        if o.data.name.startswith(OLD) or small_box or glow: sc.collection.objects.unlink(o)
    return sc, fa.Frame(sc, CENTRE, 90)

def glowing(name, color, strength):
    m = bm.flat(name, color)
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Emission Color"].default_value = (*color, 1); b.inputs["Emission Strength"].default_value = strength
    return m

def chunks(f, centre, spread, count, size, mat, seed=1):
    """a pile of faceted lumps (coal, embers)"""
    rnd = random.Random(seed)
    for i in range(count):
        bme = bmesh.new()
        bmesh.ops.create_icosphere(bme, subdivisions=1, radius=size * rnd.uniform(0.7, 1.25))
        for v in bme.verts: v.co *= rnd.uniform(0.75, 1.2)
        me = bpy.data.meshes.new("lump"); bme.to_mesh(me); bme.free(); me.materials.append(mat)
        o = bpy.data.objects.new("lump", me)
        r, a = math.sqrt(rnd.random()), rnd.uniform(0, math.tau)
        o.matrix_world = f.m((centre[0] + math.cos(a) * r * spread[0], centre[1] + math.sin(a) * r * spread[1],
                              centre[2] + (1 - r) * size * 1.2), rnd.uniform(0, 360))
        f.sc.collection.objects.link(o)

def disc(f, loc, radius, mat, sides=20):
    v = [(math.cos(i / sides * math.tau) * radius, math.sin(i / sides * math.tau) * radius, 0) for i in range(sides)]
    f.mesh(v, [list(range(sides))], mat, loc)

def water():
    m = bm.flat("F_agua", (0.02, 0.22, 0.4))
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.15
    return m

def round_tub(f, loc):
    x, y = loc
    f.put("Quenching_Trough_01", (x, y, 0), 0, 1.35)
    disc(f, (x, y, 0.62), 0.30, water())

def long_tub(f, loc, rz=0):
    """wooden slack tub with iron bands, long enough for a sword"""
    t = fa.Frame(f.sc, f.T @ Vector((loc[0], loc[1], 0)), math.degrees(f.T.to_euler().z) + rz)
    iron = bm.flat("F_ferro", (0.05, 0.05, 0.06))
    for y in (-0.22, 0.22): t.box((1.0, 0.06, 0.66), fa.wood(), (0, y, 0.33))
    for x in (-0.47, 0.47): t.box((0.06, 0.38, 0.66), fa.wood(), (x, 0, 0.33))
    for z in (0.14, 0.54): t.box((1.03, 0.53, 0.05), iron, (0, 0, z))
    t.box((0.9, 0.38, 0.04), water(), (0, 0, 0.565))

def forge(f, loc, rz=0, scale=0.85):
    """open hearth with hood (Furnace_01), live coals, side bellows and a coal bin"""
    t = fa.Frame(f.sc, f.T @ Vector((loc[0], loc[1], 0)), math.degrees(f.T.to_euler().z) + rz)
    hearth = 1.01 * scale
    t.put("Furnace_01", (0, 0, 0), 0, scale)
    coal = bm.flat("F_carvao", (0.012, 0.011, 0.012))
    chunks(t, (0, -0.42, hearth), (0.48, 0.30), 90, 0.055, coal, 3)
    chunks(t, (0, -0.45, hearth + 0.035), (0.20, 0.14), 26, 0.045, glowing("F_brasa", (1.0, 0.16, 0.01), 5), 7)
    t.light((0, -0.45, hearth + 0.35), (1, 0.42, 0.1), 45)
    t.box((0.4, 0.4, 0.62), fa.wood(), (-1.55, -0.45, 0.31))
    t.put("Bellows_02", (-1.55, -0.45, 0.66), 0, 1.7)
    iron = bm.flat("F_ferro", (0.05, 0.05, 0.06))
    t.box((0.35, 0.07, 0.07), iron, (-0.93, -0.45, hearth - 0.02))

def coal_bin(f, loc, rz=0):
    t = fa.Frame(f.sc, f.T @ Vector((loc[0], loc[1], 0)), math.degrees(f.T.to_euler().z) + rz)
    for y in (-0.25, 0.25): t.box((0.6, 0.05, 0.4), fa.wood(), (0, y, 0.2))
    for x in (-0.28, 0.28): t.box((0.05, 0.46, 0.4), fa.wood(), (x, 0, 0.2))
    chunks(t, (0, 0, 0.33), (0.22, 0.18), 45, 0.06, bm.flat("F_carvao", (0.012, 0.011, 0.012)), 11)

def anvil(f, loc, rz=0):
    """face at 0.80 m, a comfortable hammering height"""
    x, y = loc
    f.put("Tree_Trunk_01", (x, y, 0), 0, (1.7, 1.7, 0.72))
    f.put("Anvil_Used_01_Used_Iron", (x, y, 0.36), rz, 0.55)

def extras(f, tables=(-2.3, -0.9), grind=(2.6, -0.9)):
    fa.ingot_table(f, tables, 90)
    f.put("Grinding_Stone_01", (grind[0], grind[1], 0), -60)
    f.put("Tool_Holder_01", (0.4, -2.9, 0), 0)
    f.put("Furnace_02", (-2.9, -3.1, 0), 135, 0.8)   # old kiln kept aside as the ore smelter

def variant_a(f):
    """forge ahead, anvil behind: turn around between them"""
    forge(f, (0, 1.65)); anvil(f, (0, -0.85)); round_tub(f, (1.38, 0.42)); coal_bin(f, (1.65, 1.55), 15)
    extras(f)

def variant_b(f):
    """work triangle: forge ahead, anvil to the right, water to the left"""
    forge(f, (0, 1.65)); anvil(f, (1.1, 0.1), 90); round_tub(f, (-1.0, 0.28)); coal_bin(f, (1.5, 1.6), 10)
    extras(f, (-2.3, -1.1), (2.4, -1.6))

def variant_c(f):
    """everything in front, no turning needed: forge on the left, anvil centre, long tub on the right"""
    forge(f, (-1.55, 1.45), 45); anvil(f, (0.05, 0.9)); long_tub(f, (1.15, 0.45), -50); coal_bin(f, (0.15, 2.0))
    extras(f, (-2.4, -1.2), (2.4, -1.4))

VARIANTS = {"A": variant_a, "B": variant_b, "C": variant_c}

def build(key, roof=False):
    sc, f = cleared("Forge_" + key + ("_roof" if roof else ""))
    VARIANTS[key](f)
    if roof:
        fa.shelter(fa.Frame(sc, f.T @ Vector((0, 0.5, 0)), 90), 2.6, 5.4, mid=False)
    standard_views(sc, key + ("_roof" if roof else ""))
