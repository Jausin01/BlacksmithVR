"""Builds scene Mapa_Final: the chosen house area and forest, with mine 4 behind the
west entrance and the track running into its central hall.

Source scenes stay untouched. Meshes that cross the mine volume are trimmed on copies.
"""
import bpy, bmesh, math, importlib
from mathutils import Vector, Matrix
import pp_lib as pp
import build_map as bm
import rails, mine

SOURCE, FINAL = "Floresta_1", "Mapa_Final"
PLACE = Matrix.Translation((-112, 0, 0)) @ Matrix.Rotation(math.radians(90), 4, "Z")   # mine +y -> world west
TRACK = [(-88,0,rails.BASE_Z), (-100,0,rails.BASE_Z), (-112,0,rails.BASE_Z), (-124.6,0,rails.BASE_Z)]
STOP = (-122.6, 0)
FACADE = "PP_Mountain_Cave_Entrance_02"

def inside(m, p):
    """true when a world point lies in the walkable volume of the mine"""
    q = PLACE.inverted() @ p
    return -1.6 < q.z < mine.HEIGHT+0.4 and q.y > -0.6 and m.distance(q.x, q.y) < 0.35

def world_bounds(o):
    cs = [o.matrix_basis @ Vector(c) for c in o.bound_box]
    return [(min(c[i] for c in cs), max(c[i] for c in cs)) for i in range(3)]

def mine_bounds(m):
    x0, x1, y0, y1 = m.bounds()
    cs = [PLACE @ Vector((x, y, 0)) for x in (x0, x1) for y in (y0, y1)]
    return [(min(c[i] for c in cs), max(c[i] for c in cs)) for i in range(2)] + [(-2.0, mine.HEIGHT+0.5)]

def overlaps(a, b):
    return all(a[i][0] < b[i][1] and a[i][1] > b[i][0] for i in range(3))

def trimmed(m, o, region):
    """copy of o without the faces that cross the mine; None when nothing crosses"""
    M = o.matrix_basis
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=b.faces[:])
    near = lambda p: all(region[i][0]-2 < p[i] < region[i][1]+2 for i in range(3))
    for _ in range(5):
        long = [e for e in b.edges
                if ((M @ e.verts[0].co)-(M @ e.verts[1].co)).length > 2.0
                and near(M @ ((e.verts[0].co+e.verts[1].co)/2))]
        if not long: break
        bmesh.ops.subdivide_edges(b, edges=long, cuts=1)
        bmesh.ops.triangulate(b, faces=b.faces[:])
    def crosses(f):
        a, c, d = (M @ v.co for v in f.verts)
        return any(inside(m, a*(i/4) + c*(j/4) + d*((4-i-j)/4)) for i in range(5) for j in range(5-i))
    gone = [f for f in b.faces if crosses(f)]
    if not gone: b.free(); return None
    bmesh.ops.delete(b, geom=gone, context="FACES")
    me = o.data.copy(); b.to_mesh(me); b.free()
    copy = o.copy(); copy.data = me; copy.name = o.name.split(".")[0] + "_corte"
    return copy

def clear_site(sc, m):
    """removes the demo cave and anything standing where the mine goes"""
    region = mine_bounds(m); cut, removed = [], 0
    for o in list(sc.collection.objects):
        base = o.name.split(".")[0]
        if base == "Trilho_mina" or (o.get("cave_lowered") and base != FACADE):
            sc.collection.objects.unlink(o); removed += 1; continue
        if base.startswith("PP_Mine_Cart") and (o.matrix_basis.translation.x < -100):
            sc.collection.objects.unlink(o); continue
        if o.type != "MESH" or base.startswith(("Trilho", "Ponte")): continue
        if not overlaps(world_bounds(o), region): continue
        solid = base.startswith(("PP_Mountain", "Terreno"))
        if not solid and inside(m, o.matrix_basis.translation):
            sc.collection.objects.unlink(o); removed += 1; continue
        if solid:
            new = trimmed(m, o, region)
            if new:
                sc.collection.objects.unlink(o); sc.collection.objects.link(new); cut.append(new.name)
    return removed, cut

def add_mine(sc, m):
    for o in m.sc.collection.objects:
        c = o.copy(); c.name = "Mina_" + o.name
        if o.type == "LIGHT":
            c.data = o.data.copy(); c.data.use_shadow = False
        c.matrix_basis = PLACE @ o.matrix_basis
        c["mine"] = True
        sc.collection.objects.link(c)

def add_track(sc):
    path = rails.Path(rails.open_spline(TRACK))
    tpl = rails.template(); rails.rail_object(sc, tpl, path, "Trilho_mina_final"); bpy.data.meshes.remove(tpl)
    end = path.p[-1]
    wood = bm.flat("F_madeira", (0.13,0.055,0.025))
    def beam(name, size, at):
        x, y, z = (v/2 for v in size)
        vs = [(i*x, j*y, k*z) for k in (-1,1) for j in (-1,1) for i in (-1,1)]
        fs = ((0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6))
        me = bpy.data.meshes.new(name); me.from_pydata(vs, [], fs); me.materials.append(wood)
        o = bpy.data.objects.new(name, me); o.location = at; sc.collection.objects.link(o)
    beam("Trilho_batente", (0.3, 2.0, 0.3), (end.x-0.15, end.y, end.z+0.55))
    for k in (-1, 1): beam("Trilho_batente_pe", (0.28, 0.25, 0.75), (end.x-0.15, end.y+k*0.75, end.z+0.25))
    me = pp.mesh("Mine_Cart_03"); low = min(v.co.z for v in me.vertices)
    cart = pp.put(sc, "Mine_Cart_03", (STOP[0], STOP[1], rails.BASE_Z+rails.RAIL_TOP-low))
    cart.rotation_euler = (0, 0, math.pi)
    paths = {k: rails.Path(v) for k, v in rails.network().items()}
    paths["mina"] = path
    old = rails.STOPS["mina"]; rails.STOPS["mina"] = STOP
    rails.export(paths); rails.STOPS["mina"] = old
    return paths

def ground_patch(sc):
    """closes the hole left around the old cave ramp, outside the mine walls"""
    me = bpy.data.meshes.new("Remendo_chao")
    me.from_pydata([(-119,-15,-0.06), (-108,-15,-0.06), (-108,15,-0.06), (-119,15,-0.06)], [], [(0,1,2,3)])
    me.materials.append(bm.flat("M_Chao", (0.17,0.115,0.075)))
    sc.collection.objects.link(bpy.data.objects.new("Remendo_chao", me))

def trim_ceiling(sc):
    """the ceiling must not stick out in front of the mouth"""
    roof = next(o for o in sc.collection.objects if o.name.startswith("Mina_Teto"))
    me = roof.data.copy(); b = bmesh.new(); b.from_mesh(me)
    bmesh.ops.delete(b, geom=[f for f in b.faces if f.calc_center_median().y < 0.4], context="FACES")
    b.to_mesh(me); b.free(); roof.data = me

def mouth_facade(sc):
    """rock panels around the wooden frame hide the cut edges of the mountain"""
    rnd = [("Cave_Wall_Even_01", -11.5, 8.8, -0.3, 8.6), ("Cave_Wall_Even_02", 2.7, 8.8, -0.3, 8.6),
           ("Cave_Wall_Even_03", -3.2, 6.4, 4.4, 4.4)]            # mesh, start y, width, base z, height
    for name, y, width, z, height in rnd:
        o = pp.put(sc, name, (-111.7, y, z), 90, (width/13.4, 1.0, height/9.4))
        o.name = "Boca_" + name

def mouth_props(sc):
    """signpost with an ore sample and a lamp post on each side of the track"""
    pp.put(sc, "Signpost_02", (-109.6, 3.1, 0), 0, 0.7)
    pp.put(sc, "Rock_Veins_01_Iron", (-109.7, 3.9, -0.05), 40, 0.45)
    for side in (-1, 1):
        pp.put(sc, "Street_Lights_01", (-109.4, side*4.6, 0), -90*side, 0.75)
        pp.light(sc, "POINT", (-109.4, side*3.7, 2.4), (1,0.6,0.25), 60)

def build():
    m = mine.lake_gallery(linked=True); m.lighting()
    old = bpy.data.scenes.get(FINAL)
    if old: bpy.data.scenes.remove(old)
    sc = bpy.data.scenes[SOURCE].copy(); sc.name = FINAL
    removed, cut = clear_site(sc, m)
    add_mine(sc, m); ground_patch(sc); mouth_facade(sc); mouth_props(sc); trim_ceiling(sc); paths = add_track(sc)
    import fix_map; fix_map.apply(sc)
    report = rails.check(paths)
    hits = rails.obstacles(sc, {"mina": paths["mina"]})
    lake = PLACE @ Vector((0, 20, 0))
    gx, gy, heading, width = m.gate
    gate = PLACE @ Vector((gx, gy, 0))
    sc["lake"] = [lake.x, lake.y, 4.0]
    sc["gate"] = [gate.x, gate.y, heading + math.pi, width]          # direction of the fence in the map
    return {"removed": removed, "trimmed": cut, "joints": report["joints"],
            "mine_track": report["length_minradius"]["mina"], "obstacles": hits}

# ---------- renders ----------
INSIDE = {"trilho_dentro": ((-114.5,1.9,1.75), (-127,-0.4,1.0), 17),
          "chegada_salao": ((-119.5,3.2,1.75), (-131,-2,0.9), 17),
          "volta": ((-124.5,-2.6,1.75), (-105,0.5,1.2), 18)}
OUTSIDE = {"boca": ((-92,4.5,2.4), (-112,0,1.8), 22),
           "montanha": ((-62,-38,30), (-125,2,6), 28)}

def shots():
    sc = bpy.data.scenes[FINAL]
    lamps = [o for o in sc.collection.objects if o.type == "LIGHT"]
    def light_filter(keep_mine):
        for o in lamps:
            o.hide_render = bool(o.get("mine")) != keep_mine and not (not keep_mine and o.data.type == "SUN")
    world = sc.world
    sc.world = bpy.data.worlds["W_mina"]; light_filter(True)
    for n, (pos, target, lens) in INSIDE.items():
        pp.shot(sc, "final_%s.jpg" % n, pos, target, lens=lens, res=(1600,900))
    sc.world = world; light_filter(False)
    for n, (pos, target, lens) in OUTSIDE.items():
        pp.shot(sc, "final_%s.jpg" % n, pos, target, lens=lens, res=(1600,900))
    for o in lamps: o.hide_render = False
