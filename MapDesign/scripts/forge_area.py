"""House/forge area variants on top of map C (reuses objects, no duplication)."""
import bpy, math, os, random
from mathutils import Vector, Matrix, noise
import pp_lib as pp
import build_map as bm

HOUSE = Vector((-4, -46, 0)); S = bm.HOUSE_SCALE
YARD = Vector((-3, -39, 0)); RX, RY = 18.0, 13.0
NAMES = {"1": "Forja na varanda", "2": "Pavilhao ao lado", "3": "Patio de forja aberto"}
PORCH = ("Anvil", "StumpAnvil", "WeaponStand", "Spear", "Great", "Grear", "Hammer", "Axe_", "AxeHandle", "Sword", "HorseShoe", "Shield")

class Frame:
    """places pieces in the local coordinates of an area"""
    def __init__(self, sc, pos, rz=0):
        self.sc = sc
        self.T = Matrix.Translation(Vector(pos).to_3d()) @ Matrix.Rotation(math.radians(rz), 4, "Z")
    def m(self, loc, rz=0, s=1):
        s = (s,)*3 if isinstance(s, (int, float)) else s
        return self.T @ Matrix.LocRotScale(Vector(loc), Matrix.Rotation(math.radians(rz), 3, "Z"), Vector(s))
    def put(self, name, loc=(0,0,0), rz=0, s=1):
        return pp.put(self.sc, name, matrix=self.m(loc, rz, s))
    def mesh(self, verts, faces, mat, loc=(0,0,0), rz=0):
        me = bpy.data.meshes.new("m"); me.from_pydata(verts, [], faces); me.materials.append(mat)
        o = bpy.data.objects.new("m", me); o.matrix_world = self.m(loc, rz); self.sc.collection.objects.link(o)
        return o
    def box(self, size, mat, loc, rz=0):
        x, y, z = (v/2 for v in size)
        v = [(a*x, b*y, c*z) for c in (-1,1) for b in (-1,1) for a in (-1,1)]
        f = [(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)]
        return self.mesh(v, f, mat, loc, rz)
    def glb(self, prefix, loc, rz=0):
        """a single loose piece of the house model (chair, table...)"""
        parts = [o for o in bpy.data.collections["CasaFerreiro"].objects if o.name.startswith("Casa_" + prefix)]
        pts = [o.matrix_world @ Vector(c) for o in parts for c in o.bound_box]
        mn = Vector(map(min, zip(*pts))); mx = Vector(map(max, zip(*pts)))
        base = Matrix.Translation((-(mn.x+mx.x)/2, -(mn.y+mx.y)/2, -mn.z))
        for p in parts:
            o = bpy.data.objects.new(p.name, p.data)
            o.matrix_world = self.m(loc, rz, S) @ base @ p.matrix_world
            self.sc.collection.objects.link(o)
    def light(self, loc, color, energy):
        return pp.light(self.sc, "POINT", self.T @ Vector(loc), color, energy)

def wood():  return bm.flat("F_madeira", (0.13,0.055,0.025))
def paper(): return bm.flat("F_papel", (0.72,0.58,0.34))
def fire():
    m = bm.flat("F_fogo", (1,0.25,0.02))
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Emission Color"].default_value = (1,0.22,0.02,1); b.inputs["Emission Strength"].default_value = 3
    return m

# ---------- composed pieces ----------
def anvil(f, loc, rz=0):
    x, y = loc
    f.put("Tree_Trunk_01", (x,y,0), 0, (1.9,1.9,0.62))
    f.put("Anvil_Used_01_Used_Iron", (x,y,0.31), rz, 0.7)
    f.put("Hammer_Used_01_Iron", (x+0.3,y-0.12,0.9), 90, 0.8)

def furnace(f, name, loc, mouth_y, glow_z=0.55):
    x, y = loc
    f.put(name, (x,y,0))
    f.box((0.55,0.05,0.22), fire(), (x, y+mouth_y+0.3, glow_z-0.12))
    f.light((x, y+mouth_y-0.45, 0.9), (1,0.42,0.1), 90)

def ingot_table(f, loc, rz=0):
    t = Frame(f.sc, f.T @ Vector((loc[0],loc[1],0)), math.degrees(f.T.to_euler().z)+rz)
    t.put("Wooden_Table_02")
    for i, c in enumerate(("Iron","Copper","Silver","Gold")):
        for k in range(3):
            name = "Bar_%s_01" % c
            t.put(name, (-0.62+i*0.41, -0.2+k*0.2, 0.83), 0, 0.8)

def stations(f):
    """VR forge station: furnace ahead, anvil behind, quench on the right, bellows on the left"""
    anvil(f, (0,-0.75))
    f.put("Quenching_Trough_01", (1.15,0.1,0), 0, 1.35)
    f.box((0.5,0.5,0.55), wood(), (-1.25,0.7,0.28))
    f.put("Bellows_02", (-1.25,0.7,0.56), 35, 1.9)
    f.put("Forging_Tongs_01", (-0.75,-0.7,0.02), 20)
    f.put("Barrel_02", (-1.8,1.75,0)); f.put("Charcoal_Fork_New_01_Iron", (-1.3,1.55,0.15), 15)
    f.put("Bucket_01", (1.55,0.9,0))

def handle_bench(f, loc, rz=0):
    """bench where a log becomes a handle"""
    t = Frame(f.sc, f.T @ Vector((loc[0],loc[1],0)), math.degrees(f.T.to_euler().z)+rz)
    t.put("Wooden_Table_01")
    t.put("Saw_New_01_Iron", (0.2,0,0.86), 25, 0.8)
    t.put("Tree_Trunk_02", (-0.5,0,0.83), 0, 0.8)
    t.put("Log_Pile_01", (1.8,0.1,0), 5, 1.2); t.put("Log_Pile_01", (1.8,0.1,0.55), 0, 1.0)

def shelter(f, post=2.5, width=6.25, roof="Blacksmith_Roof_06", mid=True):
    """gable roof assembled from pack pieces"""
    kx = width/6.25
    for x in (-width/2+0.2, 0, width/2-0.2):
        for y in (-2.2, 2.2):
            if x == 0 and (y < 0 or not mid): continue
            f.put("Beam_Wooden_01", (x,y,0), 0, (1.2,1.2,(post+0.15)/5.71))
    ridge = post + 1.27
    f.put(roof, (width/2,0,ridge), 0, (kx,0.6,0.6))
    f.put(roof, (-width/2,0,ridge), 180, (kx,0.6,0.6))
    for x in (-width/2+0.2, width/2-0.2):
        f.put("Blacksmith_Roof_Support_01", (x,0,post), 90, (0.7,1,0.4))
    for y in (-2.2, 2.2):
        f.box((width, 0.14, 0.14), wood(), (0,y,post))

def board(f, loc, rz=0, roofed=True):
    """Request Board: pack posts, panel and little roof; the papers are simple planes"""
    t = Frame(f.sc, f.T @ Vector((loc[0],loc[1],0)), math.degrees(f.T.to_euler().z)+rz)
    for x in (-1.0, 1.0): t.put("Beam_Wooden_01", (x,0,0), 0, (1.4,1.4,2.35/5.71))
    t.box((1.9,0.08,1.2), wood(), (0,0,1.45))
    for z in (0.83, 2.07): t.box((2.05,0.14,0.09), bm.flat("F_moldura",(0.07,0.03,0.015)), (0,0,z))
    rnd = random.Random(4)
    seals = [(0.6,0.6,0.6),(0.1,0.45,0.1),(0.05,0.2,0.7),(0.35,0.08,0.55),(0.8,0.5,0.03)]
    for i in range(8):
        x = -0.66 + (i%4)*0.44 + rnd.uniform(-.04,.04); z = 1.2 + (i//4)*0.5 + rnd.uniform(-.04,.04)
        t.box((0.31,0.012,0.4), paper(), (x,-0.05,z))
        for k in range(4): t.box((0.22-0.03*(k%2),0.006,0.015), wood(), (x,-0.058,z+0.08-k*0.06))
        t.box((0.06,0.012,0.06), bm.flat("F_selo%d"%(i%5), seals[i%5]), (x+0.07,-0.062,z-0.14))
    if roofed:
        for rz2, x in ((0,1.2),(180,-1.2)):
            t.put("Blacksmith_Roof_06", (x,0,2.78), rz2, (2.4/6.25,0.13,0.2))

def order_table(f, loc, rz=0):
    t = Frame(f.sc, f.T @ Vector((loc[0],loc[1],0)), math.degrees(f.T.to_euler().z)+rz)
    t.put("Wooden_Table_01")
    t.put("Paper_Roll_01", (-0.5,0.05,0.9), 30); t.put("Paper_Roll_02", (-0.3,-0.15,0.9), -15)
    t.put("Inkbottle_01", (0.05,0.15,0.83)); t.put("Feather_01", (0.12,0.15,0.9), 0, 0.7)
    t.put("Candle_Holder_01", (0.7,0.2,0.89)); t.put("Coin_Bag_01", (0.45,-0.1,0.83))
    t.glb("Chair", (-0.45,0.85,0), 0); t.glb("Chair", (0.5,-0.85,0), 180)

def delivery(f, loc, rz=0):
    x, y = loc
    f.put("Crate_Wooden_01", (x,y,0), rz, 1.3); f.put("Crate_Wooden_02", (x+0.15,y+0.9,0), rz+25, 0.9)
    f.put("Blacksmithing_Sign_02", (x+1.0,y,0), rz, 0.55)

# ---------- base scene ----------
def inside(p, grow=0):
    return ((p.x-YARD.x)/(RX+grow))**2 + ((p.y-YARD.y)/(RY+grow))**2 < 1

def base_scene(key, hide):
    sc = pp.new_scene("Area_" + key) if bpy.data.scenes.get("Area_"+key) is None else None
    if sc is None:
        bpy.data.scenes.remove(bpy.data.scenes["Area_"+key]); sc = pp.new_scene("Area_" + key)
    src = bpy.data.scenes["Mapa_C"]
    for o in src.collection.objects:
        p = o.matrix_world.translation
        if o.name.startswith(("Casa_do_Ferreiro", "Patio")): continue
        if o.type == "LIGHT" and o.data.type == "POINT": continue
        if o.type == "MESH" and o.data.name.startswith("PP_") and inside(p, 1.5): continue
        if o.type == "MESH" and o.data.name.startswith(("PP_Log_Fence","PP_Crate","PP_Signpost","PP_Well","PP_Campfire")) and (p-HOUSE).length < 28: continue
        sc.collection.objects.link(o)
    sc.world = src.world
    sc.view_settings.view_transform = "Standard"
    sc.eevee.taa_render_samples = 24
    wob = lambda t: 1 + noise.noise((t*0.35, 2.0, 0))*0.16
    ring = [(YARD.x+math.cos(t/64*math.tau)*RX*wob(t), YARD.y+math.sin(t/64*math.tau)*RY*wob(t), 0.045) for t in range(64)]
    f = Frame(sc, (0,0,0))
    f.mesh(ring, [list(range(64))], bm.flat("T_patio", (0.24,0.17,0.10)))
    # house
    name = "Casa_" + key
    col = bpy.data.collections.get(name)
    if col: bpy.data.collections.remove(col)
    col = bpy.data.collections.new(name)
    for o in bpy.data.collections["CasaFerreiro"].objects:
        if not o.name[5:].startswith(hide): col.objects.link(o)
    e = bpy.data.objects.new("Casa_do_Ferreiro", None); e.instance_type = "COLLECTION"; e.instance_collection = col
    e.location = (HOUSE.x, HOUSE.y, 0.02); e.rotation_euler.z = math.radians(90); e.scale = (S,)*3
    sc.collection.objects.link(e)
    return sc, f

def order_corner(sc, style):
    """where the road reaches the yard (north-east)"""
    f = Frame(sc, (8.6,-37.4,0), 48)   # local -y points at the road
    if style == "1":
        board(f, (0,1.2)); order_table(f, (-2.8,0.9), 8); delivery(f, (2.2,0.9))
        f.put("Street_Lights_01", (1.5,1.6,0), 180, 0.75); f.light((0,0,2.4), (1,0.6,0.25), 25)
    elif style == "2":
        s = Frame(sc, f.T @ Vector((-0.6,2.0,0)), 48)
        shelter(s, 2.4, 5.4)
        board(s, (1.2,1.6), 0, False); order_table(s, (-1.2,0.2)); delivery(s, (2.6,-1.7))
        s.put("Lantern_01_Yellow_Light_Iron", (-0.5,0.4,0.83)); s.light((0,0,2.2), (1,0.6,0.25), 45)
    else:
        board(f, (0.3,1.5)); order_table(f, (-2.9,1.4), -20); delivery(f, (2.6,0.6), -20)
        for x in (-4.6, 4.2):
            f.put("Street_Lights_02" if x > 0 else "Street_Lights_01", (x,0.2,0), 180 if x > 0 else 0, 0.8)
        for k in range(3): f.put("Fence_House_01", (-4.5+k*3.0,2.9,1.0))
        f.put("Barrel_01", (-1.6,1.9,0)); f.put("Well_01", (-6.5,2.2,0))

def common(sc):
    f = Frame(sc, (0,0,0))
    # cart stop behind the house
    for k in range(3): f.put("Wooden_Floor_01", (-2+k*3.03-3, -53.4, 0.12), 0, (1,0.55,1))
    f.put("Street_Lights_01", (-6.0,-51.5,0), -90, 0.8)

def build(key):
    random.seed(int(key))
    if key == "1":
        sc, f = base_scene(key, PORCH + ("Bellows",))
        # porch (world): y between -44 and -41.4, original stone forge to the west
        p = Frame(sc, (-3.4,-42.7,0), 0)
        anvil(p, (0,0))
        p.put("Quenching_Trough_01", (1.2,-0.2,0), 0, 1.35)
        p.box((0.45,0.45,0.55), wood(), (-1.1,0.1,0.28)); p.put("Bellows_02", (-1.1,0.1,0.56), 200, 1.9)
        p.put("Forging_Tongs_01", (0.65,0.1,0.02), -20)
        p.light((-0.8,0.2,1.9), (1,0.55,0.2), 45)
        side = Frame(sc, (2.6,-44.2,0), 0)
        side.put("Grinding_Stone_01", (0,0,0), 90); side.put("Tool_Holder_01", (0.3,-2.2,0), 90)
        ingot_table(f, (-10.2,-44.0), 90)
        handle_bench(f, (-11.0,-39.0), 15)
        f.put("Wooden_Table_01", (2.8,-40.2,0), -10)
    elif key == "2":
        sc, f = base_scene(key, PORCH)
        w = Frame(sc, (-13.2,-44.5,0), 90)  # local +y = west
        shelter(w, 2.5, mid=False)
        furnace(w, "Furnace_03", (0,2.9), -1.12)
        st = Frame(sc, w.T @ Vector((0,0.45,0)), 90); stations(st)
        ingot_table(w, (-2.4,-0.9), 90)
        w.put("Tool_Holder_02", (2.7,-0.4,0), 90); w.put("Grinding_Stone_01", (2.4,-2.9,0), 30)
        w.put("Lantern_03_Yellow_Light_Iron", (-2.7,-2.1,1.6)); w.light((0,-1.0,2.5), (1,0.65,0.3), 40)
        handle_bench(f, (-12.0,-36.8), 10)
        f.put("Wooden_Table_02", (2.6,-41.0,0), 90); f.glb("Chair", (3.4,-41.0,0), 90)
    else:
        sc, f = base_scene(key, PORCH)
        c = Frame(sc, (-10.5,-34.5,0), 90)  # player faces west
        disc = [(math.cos(t/32*math.tau)*4.4, math.sin(t/32*math.tau)*4.4, 0.085) for t in range(32)]
        c.mesh(disc, [list(range(32))], bm.flat("T_pedra", (0.2,0.2,0.21)))
        rnd = random.Random(9)
        for i in range(34):
            a = i/34*math.tau
            c.put("Stone_Path_0%d" % rnd.randint(1,6), (math.cos(a)*4.4, math.sin(a)*4.4, 0.05), rnd.uniform(0,360), 0.7)
        furnace(c, "Furnace_02", (0,3.0), -1.33, 0.75)
        stations(c)
        ingot_table(c, (3.0,-0.3), 90)
        c.put("Grinding_Stone_01", (-3.0,0.8,0), -60); c.put("Tool_Holder_01", (-2.9,-1.4,0), -75)
        for x, y in ((-3.6,3.0),(3.6,3.0)): c.put("Torch_Standing_07", (x,y,0), 0, 1.2); c.light((x,y,1.7), (1,0.5,0.15), 35)
        # small cover only over weapon assembly
        a = Frame(sc, (-13.4,-45.2,0), 90)
        shelter(a, 2.4, 4.6)
        a.put("Wooden_Table_02", (0,0.6,0)); a.put("Tool_Holder_02", (0,2.0,0))
        handle_bench(a, (-0.9,-1.0), 0)
        f.put("Wooden_Table_01", (-3.4,-42.4,0)); f.glb("Chair", (-3.4,-41.6,0), 0)
    order_corner(sc, key)
    common(sc)
    tris = sum(len(p.vertices)-2 for o in sc.collection.objects if o.type == "MESH" and inside(o.matrix_world.translation, 1) for p in o.data.polygons)
    return {"nome": NAMES[key], "tris_patio": tris}

FORGE_VIEW = {"1": ((-1.9,-38.4,1.75), (-3.5,-43.0,0.9), 26),
              "2": ((-7.0,-41.6,1.9), (-14.6,-45.2,0.9), 24),
              "3": ((-5.4,-37.4,2.2), (-12.2,-34.2,0.8), 24)}

def shots(key, only=None):
    sc = bpy.data.scenes["Area_" + key]
    cams = {
        "topo":   ((-3,-39,200), (-3,-38.99,0), dict(ortho=40, res=(1500,1100))),
        "geral":  ((20,-13,21), (-2,-41,0), dict(lens=32, res=(1600,900))),
        "forja":  (FORGE_VIEW[key][0], FORGE_VIEW[key][1], dict(lens=FORGE_VIEW[key][2], res=(1600,900))),
        "chegada":((14.8,-37.2,1.8), (3,-40.6,1.2), dict(lens=21, res=(1600,900))),
        "quadro": ((13.2,-40.0,1.65), (8.0,-36.0,1.2), dict(lens=28, res=(1600,900))),
    }
    for n, (pos, tgt, kw) in cams.items():
        if only and n not in only: continue
        pp.shot(sc, "area%s_%s.jpg" % (key, n), pos, tgt, **kw)
