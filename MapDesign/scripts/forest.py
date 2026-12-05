"""Three forest variants east of the rail loop. Each scene reuses the map objects of Area_3."""
import bpy, math, random
from mathutils import Vector, noise
import pp_lib as pp
import build_map as bm
import forge_area as fa
import rails

NAMES = {"1": "Tres bosques", "2": "Pinheiral fechado", "3": "Acampamento do lenhador"}
HUB = (74, -6)
REPLACED = ("PP_Fir_Tree", "PP_Fantasy_Birch", "PP_Rock", "PP_Grass", "PP_Mushroom", "PP_Pebbles",
            "PP_Tree_Trunk", "PP_Log_Pile", "PP_Campfire")

def in_zone(x, y): return x > 44 and -62 < y < 52

def files(prefix): return [f[3:-4] for f in bm.variants(prefix)]
FIR, BIRCH, OAK = files("Fir_Tree"), files("Fantasy_Birch_Tree"), files("Tree")
LEAFLESS = files("Leafless_Tree")

class Forest:
    def __init__(self, key, trails, clearings):
        name = "Floresta_" + key
        old = bpy.data.scenes.get(name)
        if old:
            src_objs = set(bpy.data.scenes["Area_3"].collection.objects)
            bpy.data.batch_remove([o for o in old.collection.objects if o not in src_objs])
            bpy.data.scenes.remove(old)
        self.sc = pp.new_scene(name)
        src = bpy.data.scenes["Area_3"]
        for o in src.collection.objects:
            p = o.matrix_world.translation
            if o.type == "CAMERA": continue
            if o.type == "MESH" and o.data.name.startswith(REPLACED) and in_zone(p.x, p.y): continue
            self.sc.collection.objects.link(o)
        self.sc.world = src.world
        self.sc.view_settings.view_transform = "Standard"
        self.sc.eevee.taa_render_samples = 16
        self.f = fa.Frame(self.sc, (0,0,0))
        self.rnd = random.Random(40 + int(key))
        v = bm.V["C"]; self.depth = bm.depth_fn(v)
        self.rail = bm.Dist([p for p in rails.network().values()])
        self.trails = [bm.spline(t) for t in trails]
        dirt = bm.flat("T_trilha", (0.38,0.24,0.11))
        for t in self.trails: bm.ribbon(self.sc, t, self.depth, 2.2, dirt, 0.11, lambda x, y: False)
        old_trails = [bm.spline(t) for t in v["trilhas"].values()]
        self.path = bm.Dist(self.trails + old_trails)
        self.clearings = clearings + [(66,-8,7)]      # keep the rail stop open
        self.taken = []
        self.platform()

    def platform(self):
        """wooden platform at the forest rail stop"""
        track = rails.network()["anel_leste"]
        for y in (-9.5, -6.5, -3.5):
            a = min(track, key=lambda p: abs(p.y-y) + (0 if p.x > 50 else 99))
            b = min(track, key=lambda p: abs(p.y-(y+3)) + (0 if p.x > 50 else 99))
            d = (b-a).to_2d().normalized(); yaw = math.degrees(math.atan2(d.y, d.x))
            side = Vector((d.y, -d.x))                       # east of a northbound track
            edge = a.to_2d() + side*1.5
            self.f.put("Wooden_Floor_01", (edge.x + side.x*1.7, edge.y + side.y*1.7, 0.14), yaw, (1,0.55,1))
        self.put("Street_Lights_01", 65.8, -11.5, 180, 0.8)

    def put(self, name, x, y, rz=None, s=1.0, z=0.0):
        rz = self.rnd.uniform(0,360) if rz is None else rz
        return self.f.put(name, (x,y,z), rz, s)

    def ground(self, x, y, r, name, rgb, z=0.09):
        wob = lambda t: r*(1 + noise.noise((t*0.45, r, 1))*0.18)
        vs = [(x+math.cos(t/40*math.tau)*wob(t), y+math.sin(t/40*math.tau)*wob(t), z) for t in range(40)]
        self.f.mesh(vs, [list(range(40))], bm.flat(name, rgb))

    def free(self, x, y, pad, gap):
        if bm.q(x,y) > 0.97 or not in_zone(x,y) or self.depth(x,y) < -0.15: return False
        if self.rail(x,y) < pad+1.6 or self.path(x,y) < pad: return False
        if any(math.hypot(x-cx, y-cy) < r for cx, cy, r in self.clearings): return False
        return all((Vector((x,y))-o).length >= gap for o in self.taken) if gap else True

    def scatter(self, pick, count, pad, gap, scale=(0.85,1.2), centre=(78,-5), spread=(18,26)):
        """pick(x, y) returns the list of meshes allowed at that spot"""
        done = tries = 0
        while done < count and tries < count*40:
            tries += 1
            x = self.rnd.gauss(centre[0], spread[0]); y = self.rnd.gauss(centre[1], spread[1])
            if not self.free(x, y, pad, gap): continue
            self.put(self.rnd.choice(pick(x,y)), x, y, None, self.rnd.uniform(*scale), -0.05)
            if gap: self.taken.append(Vector((x,y)))
            done += 1
        return done

    def stump(self, x, y, s=2.0):
        self.put("Tree_Trunk_01", x, y, None, (s, s, 1.1))

    def chopping_spot(self, x, y, rz=0):
        """stump to split logs, wood piles and a saw bench"""
        t = fa.Frame(self.sc, (x,y,0), rz)
        t.put("Tree_Trunk_01", (0,0,0), 0, (2.2,2.2,1.1))
        t.put("Axe_Used_01_Iron", (0.05,0,0.62), 30)
        for dx, dy, r in ((2.2,1.4,20), (2.7,0.3,95), (-2.4,1.6,60)): t.put("Log_Pile_01", (dx,dy,0), r, 1.4)
        t.put("Wooden_Table_01", (0,2.6,0)); t.put("Saw_New_01_Iron", (0,2.6,0.86), 20, 0.8)
        t.put("Tree_Trunk_02", (-0.5,2.6,0.83), 0, 0.8)

    def lamp(self, x, y, kind="Torch_Standing_01", energy=30, height=1.8):
        self.put(kind, x, y, 0, 1.2); self.f.light((x,y,height), (1,0.55,0.2), energy)

    def undergrowth(self, grass=260, rocks=24, mushrooms=40):
        self.scatter(lambda x,y: files("Grass"), grass, 1.2, 0, (0.9,1.8))
        self.scatter(lambda x,y: files("Rock_Moss") + files("Rock_Pile_Moss"), rocks, 2.2, 0, (0.5,1.0))
        self.scatter(lambda x,y: files("Mushrooms_Brown"), mushrooms, 1.2, 0, (1.0,1.8))

# ---------- variants ----------
def three_groves():
    """one clearing for each kind of wood, joined at a central workshop"""
    groves = {"pinheiro": ((80,24), FIR), "carvalho": ((96,-8), OAK), "betula": ((76,-36), BIRCH)}
    trails = [[(63,-8),(68,-7),HUB]] + [[HUB, mid, c] for (c,_), mid in zip(groves.values(), [(75,10),(85,-4),(78,-20)])]
    clear = [(HUB[0], HUB[1], 10.5)] + [(c[0], c[1], 9) for c,_ in groves.values()]
    w = Forest("1", trails, clear)
    w.ground(*HUB, 10.0, "T_toco", (0.24,0.17,0.10))
    colours = {"pinheiro": (0.09,0.20,0.05), "carvalho": (0.28,0.46,0.07), "betula": (0.34,0.24,0.06)}
    for name, (c, kind) in groves.items():
        w.ground(*c, 9.5, "T_"+name, colours[name])
        for k in range(4):                                    # cuttable trees, easy to walk around
            a = k/4*math.tau + 0.6
            x, y = c[0]+math.cos(a)*5.2, c[1]+math.sin(a)*5.2
            w.put(w.rnd.choice(kind), x, y, None, 0.8); w.taken.append(Vector((x,y)))
        w.stump(c[0]+1.2, c[1]-1.0); w.stump(c[0]-1.6, c[1]+1.4, 1.6)
        w.put("Log_Pile_02", c[0]-0.5, c[1]-2.2, 30, 1.2)
        w.put("Signpost_02", c[0] + (HUB[0]-c[0])*0.48 + 1.8, c[1] + (HUB[1]-c[1])*0.48, 90, 0.6)
    w.chopping_spot(HUB[0]+1.5, HUB[1]-1.0, 0)
    cozy_hub(w)
    nearest = lambda x,y: min(groves.values(), key=lambda g: math.hypot(x-g[0][0], y-g[0][1]))[1]
    w.scatter(nearest, 150, 2.6, 3.9)
    w.undergrowth()
    return w

def cozy_hub(w):
    """shelter over the bench, a campfire with seats, a tent and warm lamps"""
    x, y = HUB
    fa.shelter(fa.Frame(w.sc, (x+1.5, y+1.6, 0), 0), 2.5, 4.8, mid=False)
    w.f.light((x+1.5, y+1.6, 2.3), (1,0.62,0.28), 60)
    w.put("Lantern_01_Yellow_Light_Iron", x+0.8, y+1.6, 0, 1.0, 0.86)
    fire = Vector((x+5.0, y+5.2))
    w.put("Campfire_01", fire.x, fire.y, 0, 1.0)
    w.f.light((fire.x, fire.y, 0.8), (1,0.45,0.12), 110)
    for a in (20, 100, 190, 300):                              # seats around the fire
        r = math.radians(a)
        w.stump(fire.x+math.cos(r)*1.7, fire.y+math.sin(r)*1.7, 1.5)
    w.put("Tent_01", x-2.5, y+7.0, 160, 0.75)
    for px, py in ((x-4.5,y-5.0), (x+6.5,y-5.5), (x+9.0,y+2.0), (x-6.5,y+3.0)):
        w.put("Street_Lights_01", px, py, math.degrees(math.atan2(y-py, x-px)), 0.65)
        w.f.light((px+(x-px)*0.12, py+(y-py)*0.12, 2.3), (1,0.6,0.25), 35)
    for px, py, r in ((x-5.5,y-7.5,15), (x+4.5,y-8.2,-8)):
        for k in range(3): w.put("Log_Fence_01", px+k*1.25*math.cos(math.radians(r)), py+k*1.25*math.sin(math.radians(r)), r+90)
    for _ in range(46):                                        # grass and mushrooms soften the edge
        a, d = w.rnd.uniform(0, math.tau), w.rnd.uniform(9.2, 11.0)
        px, py = x+math.cos(a)*d, y+math.sin(a)*d
        if w.path(px,py) > 1.4 and w.rail(px,py) > 3:
            w.put(w.rnd.choice(files("Grass") + files("Mushrooms_Brown")), px, py, None, w.rnd.uniform(1.1,1.8))

def pine_forest():
    """dense pines, a winding trail, torches and a hidden old clearing"""
    trails = [[(63,-6),(70,-4),(76,3),(84,-6),(93,2),(91,15),(82,22),(80,30)], [(70,-4),(72,-12),(76,-17)]]
    w = Forest("2", trails, [(76,-18,7), (80,31,8)])
    w.ground(78,-5, 25, "T_agulhas", (0.07,0.11,0.035), 0.075)
    w.ground(76,-18, 7.5, "T_toco", (0.24,0.17,0.10)); w.ground(80,31, 8.5, "T_musgo", (0.13,0.30,0.12), 0.095)
    w.chopping_spot(76,-19.5, 0)
    w.lamp(72,-20, "Campfire_02", 60, 0.7)
    for k in range(6):                                        # ring of standing stones
        a = k/6*math.tau
        w.put("Rock_Menhir_Moss_0%d" % (1+k%4), 80+math.cos(a)*5.6, 31+math.sin(a)*5.6, math.degrees(a)+90, 0.45)
    w.put(LEAFLESS[0], 80, 33.5, 0, 1.25); w.put("Rune_Stone_01", 80, 30.5, 0, 1.2)
    w.f.light((80,31,2.0), (0.3,0.8,0.7), 60)
    for t in w.trails[:1]:
        for i in range(6, len(t)-4, 11):
            d = (t[i+1]-t[i]).normalized(); p = t[i] + Vector((-d.y,d.x))*(1.7 if i % 2 else -1.7)
            w.lamp(p.x, p.y)
    for x, y, r in ((69,6,20), (88,-14,110), (97,14,60), (72,18,150)):
        w.put("Tree_Root_0%d" % w.rnd.randint(1,3), x, y, r, 0.55)
    w.scatter(lambda x,y: FIR, 240, 2.0, 2.9, (0.85,1.45))
    w.scatter(lambda x,y: LEAFLESS, 10, 2.4, 3.0, (0.8,1.1))
    w.undergrowth(220, 34, 130)
    w.scatter(lambda x,y: files("Mushroom_Long_Dark_Brown"), 60, 1.2, 0, (1.0,2.0))
    return w

def lumber_camp():
    """open meadow with a tent, a covered wood workshop and trees all around"""
    camp = (81,-5)
    trails = [[(63,-6),(70,-6),(78,-6),camp], [camp,(86,8),(88,22)], [camp,(88,-14),(86,-30)]]
    w = Forest("3", trails, [(camp[0], camp[1], 16)])
    w.ground(*camp, 16.5, "T_prado", (0.24,0.42,0.07)); w.ground(79,-6, 7.5, "T_toco", (0.24,0.17,0.10), 0.098)
    s = fa.Frame(w.sc, (79,3.5,0), 0)                          # covered workshop
    fa.shelter(s, 2.4, 5.4, mid=False)
    s.put("Wooden_Table_02", (-1.0,0.2,0)); s.put("Saw_New_01_Iron", (-1.0,0.2,0.84), 15, 0.8)
    for k in range(3):
        s.put("Log_Pile_04", (1.5,-1.2+k*0.1,k*0.55), 0, 1.0)
    w.chopping_spot(77,-7, 0)
    for k in range(4): w.stump(86 + k*1.9, -3 + (k%2)*0.5, 1.7)
    tent = (91,3)
    w.put("Tent_01", *tent, 200, 0.85)
    w.lamp(85.5,1.0, "Campfire_01", 90, 0.8)
    for k, r in ((0,20), (1,-35)): w.put("Log_Pile_07", 84.2+k*2.4, -0.6+k*3.0, r, 1.2)
    w.put("Wheelbarrow_New_01", 74,-12, 35); w.put("Horse_Cart_Used_01", 86,-12.5, 160, 0.8)
    for k in range(5): w.put("Log_Fence_01", 74+k*1.25, 10.5, 90, 1.0)
    w.lamp(69.5,-2.5); w.lamp(89,-16)
    for k in range(9):                                         # cuttable trees on the meadow edge
        a = math.radians(-125 + k*31)
        x, y = camp[0]+math.cos(a)*13, camp[1]+math.sin(a)*13
        if w.path(x,y) > 2.2: w.put(w.rnd.choice(OAK), x, y, None, 0.85); w.taken.append(Vector((x,y)))
    def ring(x, y):
        d = math.hypot(x-camp[0], y-camp[1])
        return OAK if d < 21 else (BIRCH if y < -6 else FIR)
    w.scatter(ring, 150, 2.6, 3.8)
    w.undergrowth(300, 20, 30)
    return w

BUILDERS = {"1": three_groves, "2": pine_forest, "3": lumber_camp}

def build(key):
    w = BUILDERS[key]()
    tris = sum(len(p.vertices)-2 for o in w.sc.collection.objects
               if o.type == "MESH" and in_zone(*o.matrix_world.translation.to_2d()) and o.matrix_world.translation.length < 130
               and not o.name.startswith(("PP_Mountain", "Trilho", "Terreno", "Agua"))
               for p in o.data.polygons)
    return {"name": NAMES[key], "zone_tris": tris, "trees": len(w.taken)}

TOP = (76, -4, 90)             # centre x, centre y, width of the top view (m)
VIEWS = {
    "1": {"chegada": ((66.2,-8.8,1.8), (77,-3,1.2), 19), "corte": ((72.3,-12.6,2.2), (76.5,-4,0.8), 22),
          "fogueira": ((83.5,-2.5,1.6), (76,4.5,0.8), 22),
          "dentro": ((88,-9,1.7), (97,-6,1.8), 20)},
    "2": {"chegada": ((64.5,-9,1.8), (76,1,1.6), 22), "corte": ((70,-13,2.0), (76,-19,0.7), 26),
          "dentro": ((80,22.5,1.7), (80,32,2.0), 22)},
    "3": {"chegada": ((65,-10,2.0), (80,-3,1.2), 22), "corte": ((72,-12,2.6), (80,-3,0.8), 26),
          "dentro": ((80,-8,1.7), (90,2,1.4), 22)},
}

def shots(key, only=None):
    sc = bpy.data.scenes["Floresta_" + key]
    x, y, size = TOP
    cams = {"topo": ((x,y,200), (x,y+0.01,0), dict(ortho=size, res=(1200,1200))),
            "geral": ((x-36,y-58,68), (x+2,y,0), dict(lens=38, res=(1600,900)))}
    for n, (pos, target, lens) in VIEWS[key].items(): cams[n] = (pos, target, dict(lens=lens, res=(1600,900)))
    for n, (pos, target, kw) in cams.items():
        if only and n not in only: continue
        pp.shot(sc, "floresta%s_%s.jpg" % (key, n), pos, target, **kw)
