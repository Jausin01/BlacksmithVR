"""Builds one map variant: terrain, rivers, rails, trails, mountains, forest, house and caves."""
import bpy, bmesh, json, math, os, random, re
from mathutils import Vector, Matrix, noise
import pp_lib as pp

A, B = 115.0, 90.0                      # valley half-axes (m)
HOUSE_SCALE = 0.008
CAVE_ANCHOR = Vector((29, 95, 0))       # cave entrance in the demo scene
FILES = os.listdir(os.path.join(pp.PACK, "Meshes"))
DEMO = json.load(open(os.path.join(pp.OUT, "demo_layout.json")))

V = {
 "A": dict(nome="Vale Classico", chao="terra", casa=(0,-5), casa_rot=-90, mina=90, passo=-45,
    clareira=(-68,-8),
    rios=[([(75,80),(40,40),(30,0),(38,-38),(12,-60),(0,-100)],8),([(-80,72),(-42,40),(-30,5),(-36,-38),(-72,-60),(-95,-62)],7)],
    lagos=[(68,12,17),(-8,40,9)],
    trilhos={"mina":[(8,-18),(15,0),(14,30),(4,60),(0,88),(0,98)],
             "floresta":[(8,-18),(-12,-24),(-34,-22),(-52,-16),(-60,-12)],
             "passagem":[(8,-18),(22,-28),(40,-38),(60,-50),(70,-58)],
             "anel":[(-60,-12),(-62,22),(-46,52),(-22,68),(4,60)]},
    trilhas={"mina":[(0,-10),(-10,12),(-16,38),(-8,66),(0,88)],
             "floresta":[(-6,-8),(-30,-6),(-50,-4),(-68,-8)],
             "passagem":[(6,-8),(26,-18),(50,-34),(72,-56),(88,-70),(115,-92)]}),
 "B": dict(nome="Duas Margens", chao="grama", casa=(-4,-32), casa_rot=0, mina=75, passo=0,
    clareira=(-64,-40),
    rios=[([(-125,28),(-78,6),(-40,14),(-5,-4),(35,8),(70,-14),(80,-50),(62,-95)],11),([(38,95),(52,55),(40,22),(35,8)],6)],
    lagos=[(74,45,16)],
    trilhos={"mina":[(6,-40),(22,-26),(24,2),(28,30),(26,60),(30,84),(32,96)],
             "floresta":[(6,-40),(-12,-50),(-34,-52),(-52,-46),(-58,-42)],
             "passagem":[(6,-40),(30,-36),(55,-20),(76,-2),(98,0)],
             "anel":[(-58,-42),(-72,-18),(-66,36),(-36,56),(0,52),(26,60)]},
    trilhas={"mina":[(-2,-24),(-10,-4),(-6,24),(10,52),(24,72),(30,84)],
             "floresta":[(-10,-32),(-32,-32),(-50,-36),(-64,-40)],
             "passagem":[(4,-28),(30,-24),(58,-6),(90,6),(110,2),(145,6)]}),
 "C": dict(nome="Lago da Montanha", chao="grama", casa=(-4,-46), casa_rot=90, mina=180, passo=90,
    clareira=(70,-6),
    rios=[([(-72,82),(-48,52),(-24,28),(-8,16)],7),([(14,0),(32,-22),(34,-52),(52,-95)],8)],
    lagos=[(0,12,27)],
    trilhos={"mina":[(4,-56),(-24,-52),(-48,-34),(-70,-12),(-92,0),(-116,0)],
             "floresta":[(4,-56),(26,-50),(46,-36),(58,-18),(62,-10)],
             "passagem":[(62,-10),(56,16),(42,38),(20,54),(8,66)],
             "anel":[(8,66),(-18,54),(-46,34),(-70,-12)]},
    trilhas={"mina":[(-10,-40),(-34,-26),(-52,-4),(-80,4),(-106,0)],
             "floresta":[(4,-40),(24,-34),(46,-20),(70,-6)],
             "passagem":[(8,-40),(40,-4),(36,28),(14,48),(2,72),(-4,100),(4,128)]}),
}

# ---------- 2D geometry ----------
def spline(pts, step=1.0):
    P = [Vector(p) for p in pts]
    P = [P[0]*2-P[1]] + P + [P[-1]*2-P[-2]]
    out = []
    for i in range(1, len(P)-2):
        p0,p1,p2,p3 = P[i-1:i+3]
        n = max(2, int((p2-p1).length/step))
        for k in range(n):
            t = k/n
            out.append(0.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t**3))
    out.append(P[-2])
    return out

def length(line): return sum((b-a).length for a,b in zip(line, line[1:]))

class Dist:
    """fast distance to a set of lines (grid hash)"""
    def __init__(self, lines, cell=16):
        self.c, self.g = cell, {}
        for L in lines:
            for p in L: self.g.setdefault((int(p.x//cell), int(p.y//cell)), []).append(p)
    def __call__(self, x, y):
        i, j = int(x//self.c), int(y//self.c); d = 99.0
        for a in (-1,0,1):
            for b in (-1,0,1):
                for p in self.g.get((i+a,j+b), ()):
                    d = min(d, math.hypot(p.x-x, p.y-y))
        return d

def q(x, y): return math.hypot(x/A, y/B)
def edge(deg, k=1.0):
    t = math.radians(deg); r = 1/math.hypot(math.cos(t)/A, math.sin(t)/B)
    return Vector((math.cos(t)*r*k, math.sin(t)*r*k))
def adiff(a, b): return abs((a-b+180) % 360 - 180)

def flat(name, rgb, rough=0.95):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb,1); b.inputs["Roughness"].default_value = rough
    return m

def variants(prefix):
    return [f for f in FILES if re.fullmatch(r"PP_%s_\d+\.fbx" % prefix, f)]

# ---------- terrain ----------
def depth_fn(v):
    """ground height from rivers and lakes"""
    river = [(Dist([spline(p)]), w) for p,w in v["rios"]]
    def depth(x, y):
        z = 0.0
        for d,w in river:
            k = d(x,y) + noise.noise((x*.12,y*.12,3))*1.2
            z = min(z, -2.2*min(1, max(0, (w/2+2.5-k)/2.5)))
        for lx,ly,r in v["lagos"]:
            k = math.hypot(x-lx,y-ly) + noise.noise((x*.08,y*.08,7))*4
            z = min(z, -2.2*min(1, max(0, (r+2.5-k)/2.5)))
        return z
    return depth

def terrain(sc, v, rios, trilhas, trilhos, out_road, hole):
    path, road, rail = Dist(trilhas), Dist([out_road]), Dist(trilhos)
    clear = Vector(v["clareira"])
    depth = depth_fn(v)
    bm = bmesh.new(); S = 2.0
    nx, ny = int(2*(A*1.45)/S), int(2*(B*1.5)/S)
    grid = {}
    for j in range(ny+1):
        for i in range(nx+1):
            x, y = -A*1.45 + i*S, -B*1.5 + j*S
            if q(x,y) > 1.2 and road(x,y) > 9: continue
            if hole(x,y): continue
            z = depth(x,y)
            if z > -0.05: z += noise.noise((x*.15,y*.15,0))*0.12 - 0.05
            grid[i,j] = bm.verts.new((x,y,z))
    mats = [flat("T_grama",(0.17,0.34,0.06)), flat("T_terra",(0.085,0.048,0.028)), flat("T_floresta",(0.065,0.15,0.035)),
            flat("T_trilha",(0.38,0.24,0.11)), flat("T_leito",(0.12,0.09,0.06)), flat("T_grama2",(0.22,0.40,0.07))]
    base = 1 if v["chao"]=="terra" else 0
    for j in range(ny):
        for i in range(nx):
            try: c = [grid[i,j], grid[i+1,j], grid[i+1,j+1], grid[i,j+1]]
            except KeyError: continue
            for tri in ((c[0],c[1],c[2]), (c[0],c[2],c[3])):
                f = bm.faces.new(tri); p = f.calc_center_median()
                if p.z < -0.35: m = 4
                elif rail(p.x,p.y) < 2.0: m = 3
                elif (Vector((p.x,p.y))-clear).length < 11: m = 5
                elif (Vector((p.x,p.y))-clear).length < 44 + noise.noise((p.x*.1,p.y*.1,1))*8: m = 2
                else: m = base
                f.material_index = m
    me = bpy.data.meshes.new("Terreno"); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    sc.collection.objects.link(bpy.data.objects.new("Terreno", me))
    # water: a single plane below the ground
    ring = [(math.cos(t/64*math.tau)*A*1.15, math.sin(t/64*math.tau)*B*1.15, -0.9) for t in range(64)]
    me = bpy.data.meshes.new("Agua"); me.from_pydata(ring, [], [list(range(64))])
    me.materials.append(flat("T_agua",(0.02,0.27,0.55),0.2))
    sc.collection.objects.link(bpy.data.objects.new("Agua", me))
    return depth

def ribbon(sc, line, depth, width, mat, z, hole):
    vs, fs, prev = [], [], False
    for i,p in enumerate(line):
        d = (line[min(i+1,len(line)-1)] - line[max(i-1,0)]).normalized()
        side = Vector((-d.y,d.x)) * (width/2 + noise.noise((p.x*.3,p.y*.3,5))*0.3)
        ok = depth(p.x,p.y) > -0.3 and not hole(p.x,p.y)
        if ok:
            vs += [(p.x+side.x,p.y+side.y,z), (p.x-side.x,p.y-side.y,z)]
            if prev: n = len(vs); fs.append((n-4,n-3,n-1,n-2))
        prev = ok
    me = bpy.data.meshes.new("Faixa"); me.from_pydata(vs, [], fs); me.materials.append(mat)
    sc.collection.objects.link(bpy.data.objects.new("Trilha", me))

# ---------- rails and bridges ----------
def sample(line, cum, s):
    s = min(max(s,0), cum[-1]-1e-4)
    lo = 0
    while cum[lo+1] < s: lo += 1
    a, b = line[lo], line[lo+1]; d = (b-a).normalized()
    return a + d*(s-cum[lo]), d

def rail_mesh(sc, line, name):
    src = pp.mesh("Rail_Straight_02"); step = 6.4
    cum = [0]
    for a,b in zip(line, line[1:]): cum.append(cum[-1]+(b-a).length)
    bm = bmesh.new()
    for k in range(int(math.ceil(cum[-1]/step))):
        n0 = len(bm.verts); bm.from_mesh(src); bm.verts.ensure_lookup_table()
        for vert in bm.verts[n0:]:
            co = vert.co; p, d = sample(line, cum, k*step + co.x)
            vert.co = (p.x - d.y*co.y, p.y + d.x*co.y, co.z*0.5 + 0.12)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.materials.append(pp.palette_mat())
    sc.collection.objects.link(bpy.data.objects.new(name, me))

def bridges(sc, line, depth):
    start = None
    for i,p in enumerate(line):
        wet = depth(p.x,p.y) < -0.4 and q(p.x,p.y) < 1.05
        if wet and start is None: start = max(0,i-4)
        if not wet and start is not None:
            a, b = line[start], line[min(len(line)-1,i+3)]; d = b-a
            n = max(1, round(d.length/8.3))
            for k in range(n):
                p0 = a + d*(k/n)
                pp.put(sc, "Bridge_03", (p0.x,p0.y,-0.25), math.degrees(math.atan2(d.y,d.x)), (d.length/n/8.3,1.15,1))
            start = None

# ---------- house and cave ----------
def house(sc, loc, rz):
    src = bpy.data.scenes["Asset_Smiths"]
    col = bpy.data.collections.get("CasaFerreiro")
    if not col:
        col = bpy.data.collections.new("CasaFerreiro")
        for o in src.collection.all_objects:
            if o.type == "MESH":
                n = bpy.data.objects.new("Casa_"+o.name, o.data); n.matrix_world = o.matrix_world.copy(); col.objects.link(n)
    e = bpy.data.objects.new("Casa_do_Ferreiro", None); e.instance_type = "COLLECTION"; e.instance_collection = col
    e.location = (loc[0], loc[1], 0.02); e.rotation_euler.z = math.radians(rz); e.scale = (HOUSE_SCALE,)*3
    sc.collection.objects.link(e)

def cave_items():
    out = []
    for n,m in DEMO["items"]:
        x, y = -m[3], -m[11]
        net = (y > 128 or x < -160) and not n.startswith("PP_Mountain")
        door = 14 < x < 46 and 90 < y <= 128 and not re.match(r"PP_Mountain_Cave_\d", n)
        if net or door: out.append((n,m))
    return out

def cave_transform(mina_deg):
    E = edge(mina_deg, 0.97); turn = mina_deg - 90
    return Matrix.Translation((E.x,E.y,0)) @ Matrix.Rotation(math.radians(turn),4,"Z") @ Matrix.Translation(-CAVE_ANCHOR), E

# ---------- assembly ----------
def build(key):
    v = V[key]; rnd = random.Random(7 + ord(key))
    sc = pp.new_scene("Mapa_" + key)
    trilhos = {k: spline(p) for k,p in v["trilhos"].items()}
    trilhas = {k: spline(p) for k,p in v["trilhas"].items()}
    out_dir = edge(v["passo"]).normalized()
    pass_pts = v["trilhas"]["passagem"]
    end = Vector(pass_pts[-1])
    out_road = spline([pass_pts[-2], pass_pts[-1], tuple(end+out_dir*22+Vector((-out_dir.y,out_dir.x))*8), tuple(end+out_dir*48)])
    E2 = edge(v["mina"], 0.97); md = E2.normalized()
    def hole(x, y):
        r = Vector((x,y)) - E2
        return 3 < r.dot(md) < 45 and abs(r.dot(Vector((-md.y,md.x)))) < 9
    depth = terrain(sc, v, v["rios"], list(trilhas.values()), list(trilhos.values()), out_road, hole)
    trail_mat = flat("T_trilha",(0.38,0.24,0.11))
    for l in list(trilhas.values()) + [out_road]: ribbon(sc, l, depth, 2.8, trail_mat, 0.07, hole)
    # packed dirt/stone yard around the house
    disc = [(v["casa"][0]+math.cos(t/40*math.tau)*(10+noise.noise((t*.7,0,0))), v["casa"][1]+math.sin(t/40*math.tau)*(10+noise.noise((t*.7,1,0))), 0.05) for t in range(40)]
    me = bpy.data.meshes.new("Patio"); me.from_pydata(disc, [], [list(range(40))]); me.materials.append(flat("T_patio",(0.24,0.17,0.10)))
    sc.collection.objects.link(bpy.data.objects.new("Patio", me))
    for k,l in trilhos.items(): rail_mesh(sc, l, "Trilho_"+k)
    for l in list(trilhos.values()) + [trilhas[k] for k in trilhas]: bridges(sc, l, depth)

    # surrounding mountains
    M, E = cave_transform(v["mina"])
    cave = cave_items()
    cave_pts = [M @ pp.from_unity(m).translation for n,m in cave if "Entrance" not in n]
    big = ["Mountain_Cave_%02d" % i for i in (1,2,3,4,5,6,7,9,11,13)]
    gap = {}
    mts = []
    for ring, (off, sc0, step, zz) in enumerate([(22,0.85,15,-1),(55,1.35,21,-2)]):
        for t in range(0, 360, step):
            if any(adiff(t,g) < (w if ring==0 else (w-3 if g==v["passo"] else 0)) for g,w in gap.items()): continue
            p = edge(t) + edge(t).normalized()*(off + rnd.uniform(-3,5))
            if ring and any(math.hypot(c.x-p.x, c.y-p.y) < 42 for c in cave_pts): continue
            s = sc0*rnd.uniform(.85,1.15)
            mts.append(pp.put(sc, rnd.choice(big), (p.x,p.y,zz), t+90+rnd.uniform(-15,15)+180*rnd.randint(0,1), (s,s*0.8,s*rnd.uniform(.9,1.25))))
    # pass flanks and far background
    side = Vector((-out_dir.y, out_dir.x))
    for k in (-1,1):
        for dist, s in ((12,0.4),(34,0.55)):
            p = edge(v["passo"]) + out_dir*dist + side*k*(40+dist*0.25)
            mts.append(pp.put(sc, rnd.choice(big), (p.x,p.y,-1), v["passo"]+rnd.uniform(-20,20), s))
    # opens the pass and mine corridors by pushing mountains aside
    G = edge(v["passo"])
    corridors = [(G-out_dir*45, G+out_dir*140, 21), (E-E.normalized()*40, E+E.normalized()*75, 15)]
    for o in mts:
        for a,b,half in corridors:
            M3 = Matrix.LocRotScale(o.location, o.rotation_euler, o.scale)
            d = (b-a).normalized(); lat = Vector((-d.y,d.x)); L = (b-a).length
            sgn = 1 if (Vector(o.location[:2])-a).dot(lat) >= 0 else -1
            worst = 0
            for vert in o.data.vertices:
                r = (M3 @ vert.co).to_2d() - a
                if 0 < r.dot(d) < L: worst = max(worst, half - sgn*r.dot(lat))
            if worst > 0:
                o.location.x += lat.x*sgn*worst; o.location.y += lat.y*sgn*worst
    p = edge(v["passo"]) + out_dir*160
    for k in (-1,0,1):
        pp.put(sc, rnd.choice(big), (p.x+side.x*k*55, p.y+side.y*k*55, -6), v["passo"]+90, 1.1)

    # closed gate at the pass: the player sees the road but cannot cross
    gate = edge(v["passo"], 1.0)
    near = min(trilhas["passagem"], key=lambda p: (p-gate).length)
    yaw = math.degrees(math.atan2(out_dir.y, out_dir.x))
    for k in range(-17, 18):
        p = near + side*k*1.35
        pp.put(sc, "Log_Fence_01", (p.x,p.y,0), yaw+90, 1.25)
    for k in (-1,1):
        p = near - out_dir*1.6 + side*k*1.2
        pp.put(sc, "Wooden_Blockade_01", (p.x,p.y,0), yaw+180, 1.2)
        p = near - out_dir*1.0 + side*k*3.6
        pp.put(sc, "Torch_Standing_01", (p.x,p.y,0), 0, 1.3)
    p = near - out_dir*3 + side*5
    pp.put(sc, "Signpost_02", (p.x,p.y,0), yaw, 0.7)

    # cave (copied from the demo)
    for n,m in cave: pp.put(sc, n, matrix=M @ pp.from_unity(m))
    pp.put(sc, "Mountain_Cave_Entrance_02", (E.x+edge(v["mina"]).normalized().x*15, E.y+edge(v["mina"]).normalized().y*15, 0), v["mina"]-90) if not any("Mountain_Cave_Entrance" in n for n,m in cave) else None

    # house, delivery crate, request board
    hx, hy = v["casa"]; R = Matrix.Rotation(math.radians(v["casa_rot"]),2)
    house(sc, v["casa"], v["casa_rot"])
    def near_house(dx,dy): p = R @ Vector((dx,dy)); return (hx+p.x, hy+p.y, 0)
    pp.put(sc, "Crate_Wooden_01", near_house(6.2,2.6), v["casa_rot"]+10, 1.2)
    pp.put(sc, "Signpost_01", near_house(6.0,4.0), v["casa_rot"]+90, 0.6)
    pp.put(sc, "Well_01", near_house(-1,-9.5), 0)
    pp.put(sc, "Campfire_01", near_house(9,-5), 0)
    for k in range(-6,7):
        pp.put(sc, "Log_Fence_01", near_house(-7, k*1.25), v["casa_rot"]+90)

    # clearing: chopping stump and log piles
    cx, cy = v["clareira"]
    pp.put(sc, "Tree_Trunk_01", (cx,cy,0), 0, (2.0,2.0,1.1))
    for dx,dy,r in ((2.5,1.5,20),(2.9,0.4,95),(-3,-2,50)): pp.put(sc, "Log_Pile_01", (cx+dx,cy+dy,0), r, 1.3)
    pp.put(sc, "Campfire_02", (cx-4,cy+3,0))

    # carts and torches along the routes
    carts = variants("Mine_Cart")
    for k,l in trilhos.items():
        if k == "anel": continue
        p = l[8]; d = l[9]-p
        pp.put(sc, rnd.choice(carts), (p.x,p.y,0.75), math.degrees(math.atan2(d.y,d.x)))
    for k,l in trilhas.items():
        for i in range(14, len(l)-4, 22):
            d = (l[i+1]-l[i]).normalized(); p = l[i] + Vector((-d.y,d.x))*2.4
            if depth(p.x,p.y) > -0.2 and q(p.x,p.y) < 0.98:
                pp.put(sc, "Torch_Standing_01", (p.x,p.y,0))

    # vegetation and rocks
    path_d, rail_d = Dist(list(trilhas.values())+[out_road]), Dist(list(trilhos.values()))
    house_v, clear_v, taken = Vector(v["casa"]), Vector(v["clareira"]), []
    cam_v = house_v + Matrix.Rotation(math.radians(v["casa_rot"]),2) @ Vector((17,-9))
    def free(x,y,pad,gapt):
        p = Vector((x,y))
        if depth(x,y) < -0.15 or path_d(x,y) < pad or rail_d(x,y) < pad+0.6: return False
        for a,b,r in ((E-E.normalized()*45, E, 10), (near-out_dir*30, near+out_dir*40, 9)):
            t = min(1, max(0, (p-a).dot(b-a)/(b-a).length_squared))
            if (p-a-(b-a)*t).length < r+pad: return False
        if (p-cam_v).length < 6+pad: return False
        if (p-house_v).length < 13+pad or (p-clear_v).length < 11+pad or (p-E).length < 10 or (p-near).length < 12: return False
        if any((p-o).length < gapt for o in taken): return False
        return True
    def scatter(prefixes, n, pad, gapt, area, scale=(0.85,1.25), qmax=1.02):
        files = [f for pre in prefixes for f in variants(pre)]
        if not files: return
        done = tries = 0
        while done < n and tries < n*30:
            tries += 1; x,y = area()
            if q(x,y) > qmax or not free(x,y,pad,gapt): continue
            pp.put(sc, rnd.choice(files), (x,y,-0.05), rnd.uniform(0,360), rnd.uniform(*scale)); done += 1
            if gapt > 2: taken.append(Vector((x,y)))
    anywhere = lambda: (rnd.uniform(-A,A), rnd.uniform(-B,B))
    forest = lambda: tuple(clear_v + Vector((rnd.gauss(0,22), rnd.gauss(0,22))))
    rim = lambda: tuple(edge(rnd.uniform(0,360), rnd.uniform(0.84,1.02)))
    scatter(["Fir_Tree","Fir_Tree","Fantasy_Birch_Tree"], 230, 3.0, 3.8, forest)
    scatter(["Fir_Tree"], 110, 3.0, 4.0, rim)
    scatter(["Fantasy_Birch_Tree","Fir_Tree"], 70, 3.5, 6.0, anywhere, qmax=0.9)
    scatter(["Rock","Rock_Moss","Rock_Pile_Moss"], 130, 2.0, 2.5, anywhere, (0.6,1.4))
    scatter(["Mushrooms_Brown","Pebbles"], 90, 1.5, 0.5, forest)
    scatter(["Grass"], 450, 1.2, 0.3, anywhere, (0.9,1.8))

    if v["chao"] == "terra": pp.setup_sky(sc, sky=(0.42,0.55,0.75), strength=0.8, sun=3.2, sun_color=(1,0.86,0.66), sun_rot=(52,0,40))
    else: pp.setup_sky(sc, sky=(0.35,0.6,0.85), strength=0.85, sun=3.2, sun_color=(1,0.94,0.82), sun_rot=(46,0,-30))
    sc.eevee.taa_render_samples = 16

    # torches seen from outside: only the forge light
    hp = near_house(2.4,-2.2); pp.light(sc, "POINT", (hp[0],hp[1],1.4), (1,0.45,0.12), 120)

    tris = 0
    cave_names = {n[:-4] for n,m in cave}
    for o in sc.collection.objects:
        if o.type == "MESH":
            p = o.matrix_world.translation
            if q(p.x,p.y) <= 1.6 or o.name.startswith("PP_Mountain"):
                tris += sum(len(f.vertices)-2 for f in o.data.polygons)
    sec = lambda l, sp: round(length(l)/sp)
    return dict(nome=v["nome"], casa=v["casa"], clareira=v["clareira"], mina=[E.x,E.y], passagem=[near.x,near.y],
        tris=tris, objetos=len(sc.collection.objects),
        tempos={k:[round(length(trilhas[k])), sec(trilhas[k],2.5), round(length(trilhos[k])) if k!="passagem" or key!="C" else None, sec(trilhos[k],7.0)] for k in trilhas})
