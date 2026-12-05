"""Minecart track network for map C: one closed loop, a wye junction and a spur to the mine.

Every segment shares its end point and heading with its neighbours, so a cart can follow
them without jumps. apply() patches an already built Mapa_C scene and can be run again.
"""
import bpy, bmesh, json, math, os
from mathutils import Vector
import pp_lib as pp
import build_map as bm

PIECE = 6.1              # real rail length of PP_Rail_Straight_02 (the old code used 6.4: gaps)
CENTER_FIX = 0.035       # the mesh is not centred on its own axis
BASE_Z = 0.12
RAIL_TOP = 0.145         # rail head height above the path
CAVE_DROP = 1.15         # the cave entrance floated this much above the ground

LOOP = [(-10,-54.6),(-3.5,-54.6),(3,-54.6),(18,-52.5),(34,-47),(48,-37),(59,-20),(62,-5),(56,16),
        (42,38),(22,54),(4,62),(-18,56),(-46,36),(-62,10),(-65,-14),(-52,-32),(-30,-49),(-18,-54.2)]
NORTH, SOUTH, MERGE = (-59,17), (-59,-24), Vector((-88,0,BASE_Z))
MINE_END = [(-88,0,BASE_Z),(-100,0,BASE_Z),(-106,0,BASE_Z),(-109,0,0.02),(-112,0,-0.2)]
STOPS = {"casa": (-3.5,-54.6), "clareira": (62,-5), "mina": (-111,0)}

# ---------- curves ----------
def catmull(p0, p1, p2, p3, t):
    return 0.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t**3)

def centripetal(p0, p1, p2, p3, t):
    """Catmull-Rom with centripetal spacing: no overshoot next to straight sections"""
    t1 = (p1-p0).length**0.5; t2 = t1+(p2-p1).length**0.5; t3 = t2+(p3-p2).length**0.5
    u = t1 + (t2-t1)*t
    mix = lambda a, b, ta, tb: a*((tb-u)/(tb-ta)) + b*((u-ta)/(tb-ta))
    a1, a2, a3 = mix(p0,p1,0,t1), mix(p1,p2,t1,t2), mix(p2,p3,t2,t3)
    return mix(mix(a1,a2,0,t2), mix(a2,a3,t1,t3), t1, t2)

def closed_spline(pts, step=0.4):
    P = [Vector((x, y, BASE_Z)) for x, y in pts]; n = len(P); out = []
    for i in range(n):
        p = [P[(i+k-1) % n] for k in range(4)]
        m = max(2, int((p[2]-p[1]).length/step))
        out += [centripetal(*p, j/m) for j in range(m)]
    return out

def open_spline(pts, step=0.4):
    P = [Vector(p) for p in pts]; P = [P[0]*2-P[1]] + P + [P[-1]*2-P[-2]]; out = []
    for i in range(1, len(P)-2):
        m = max(2, int((P[i+1]-P[i]).length/step))
        out += [catmull(P[i-1], P[i], P[i+1], P[i+2], j/m) for j in range(m)]
    return out + [P[-2]]

def bezier(a, da, b, db, k=0.42, n=90):
    """smooth branch that leaves a along da and arrives at b along db"""
    h = (b-a).length*k; c1, c2 = a + da*h, b - db*h
    return [a*(1-t)**3 + c1*3*t*(1-t)**2 + c2*3*t*t*(1-t) + b*t**3 for t in (i/n for i in range(n+1))]

def network():
    loop = closed_spline(LOOP); n = len(loop)
    near = lambda q: min(range(n), key=lambda i: (loop[i].to_2d()-Vector(q)).length)
    iN, iS = near(NORTH), near(SOUTH)
    cut = lambda a, b: [loop[(a+k) % n] for k in range((b-a) % n + 1)]
    heading = lambda i: (loop[(i+1) % n]-loop[i-1]).normalized()
    west = Vector((-1,0,0))
    return {
        "anel_oeste":  cut(iN, iS),    # N -> S, short side
        "anel_leste":  cut(iS, iN),    # S -> N, house, clearing, lake
        "ramal_norte": bezier(loop[iN], heading(iN), MERGE, west),
        "ramal_sul":   bezier(loop[iS], -heading(iS), MERGE, west),
        "mina":        open_spline(MINE_END),
    }

# ---------- sampling ----------
class Path:
    def __init__(self, pts):
        self.p = pts; self.s = [0.0]
        for a, b in zip(pts, pts[1:]): self.s.append(self.s[-1]+(b-a).length)
        self.length = self.s[-1]

    def point(self, s):
        """position at distance s, extrapolated past both ends"""
        if s <= 0: return self.p[0] + (self.p[1]-self.p[0]).normalized()*s
        if s >= self.length: return self.p[-1] + (self.p[-1]-self.p[-2]).normalized()*(s-self.length)
        lo, hi = 0, len(self.s)-1
        while hi-lo > 1:
            mid = (lo+hi)//2
            lo, hi = (mid, hi) if self.s[mid] <= s else (lo, mid)
        return self.p[lo].lerp(self.p[hi], (s-self.s[lo])/(self.s[hi]-self.s[lo]))

    def frame(self, s):
        d = (self.point(s+0.3)-self.point(s-0.3)).normalized()
        side = Vector((-d.y, d.x, 0)).normalized()
        return self.point(s), side, d

# ---------- meshes ----------
def template():
    """straight rail cut into short slices so that it bends smoothly"""
    b = bmesh.new(); b.from_mesh(pp.mesh("Rail_Straight_02"))
    x = 0.4
    while x < PIECE:
        bmesh.ops.bisect_plane(b, geom=b.verts[:]+b.edges[:]+b.faces[:], plane_co=(x,0,0), plane_no=(1,0,0))
        x += 0.5
    me = bpy.data.meshes.new("rail_tpl"); b.to_mesh(me); b.free()
    return me

def without_ballast(tpl):
    """sleepers and rails only, for the bridge sections"""
    b = bmesh.new(); b.from_mesh(tpl)
    seeds = [v for v in b.verts if v.co.z < -0.5]; found = set(seeds)
    while seeds:
        for e in seeds.pop().link_edges:
            for v in e.verts:
                if v not in found: found.add(v); seeds.append(v)
    bmesh.ops.delete(b, geom=list(found), context="VERTS")
    me = bpy.data.meshes.new("rail_open"); b.to_mesh(me); b.free()
    return me

def over_water(depth, p):
    return depth(p.x, p.y) < -0.1

def rail_object(sc, tpl, path, name, lift=0.0, open_tpl=None, depth=None):
    n = max(1, round(path.length/PIECE)); sx = path.length/(n*PIECE)
    out = bmesh.new()
    for k in range(n):
        wet = depth and over_water(depth, path.point((k+0.5)*PIECE*sx))
        first = len(out.verts); out.from_mesh(open_tpl if wet else tpl); out.verts.ensure_lookup_table()
        for v in out.verts[first:]:
            co = v.co.copy()
            p, side, _ = path.frame((k*PIECE + co.x)*sx)
            v.co = p + side*(co.y+CENTER_FIX) + Vector((0, 0, co.z*0.5+lift))
    me = bpy.data.meshes.new(name); out.to_mesh(me); out.free()
    me.materials.append(pp.palette_mat())
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    return o

# ---------- flat rail bridges ----------
def trestle(sc, path, name, depth):
    """deck, side beams and posts wherever the path crosses water"""
    step, s, spans, start = 0.5, 0.0, [], None
    while s <= path.length:
        wet = over_water(depth, path.point(s))
        if wet and start is None: start = s
        if not wet and start is not None: spans.append((start-2.5, s+2.5)); start = None
        s += step
    wood = bm.flat("F_madeira", (0.13,0.055,0.025))
    def box(b, centre, d, side, size):
        along, across, high = (v/2 for v in size)
        vs = [b.verts.new(centre + d*(i*along) + side*(j*across) + Vector((0,0,k*high)))
              for k in (-1,1) for j in (-1,1) for i in (-1,1)]
        for f in ((0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)): b.faces.new([vs[i] for i in f])
    for n, (a, z) in enumerate(spans):
        b = bmesh.new(); count = max(1, int((z-a)/0.8)); seg = (z-a)/count
        for i in range(count):
            p, side, d = path.frame(a + (i+0.5)*seg); flat = Vector((d.x, d.y, 0)).normalized()
            box(b, p + Vector((0,0,-0.08)), flat, side, (seg+0.02, 2.5, 0.1))
            for k in (-1,1):
                box(b, p + side*k*1.2 + Vector((0,0,-0.24)), flat, side, (seg+0.05, 0.22, 0.28))
                if i % 4 == 0: box(b, p + side*k*1.2 + Vector((0,0,-1.3)), flat, side, (0.28, 0.28, 2.3))
        bmesh.ops.recalc_face_normals(b, faces=b.faces[:])
        me = bpy.data.meshes.new("%s_%d" % (name, n)); b.to_mesh(me); b.free(); me.materials.append(wood)
        sc.collection.objects.link(bpy.data.objects.new(me.name, me))
    return len(spans)

# ---------- scene patching ----------
def drop(objs):
    for o in list(objs): bpy.data.objects.remove(o)

def lower_cave(sc):
    M, _ = bm.cave_transform(bm.V["C"]["mina"])
    spots = [(n[:-4], (M @ pp.from_unity(m)).translation) for n, m in bm.cave_items()]
    moved, removed = 0, []
    for o in list(sc.collection.objects):
        if o.type != "MESH" or o.get("cave_lowered"): continue
        base = o.name.split(".")[0]; p = o.matrix_world.translation
        if not any(base == n and (p-q).length < 0.05 for n, q in spots): continue
        if base.startswith("PP_Rail") and "Slat" not in base:
            removed.append(o); continue          # replaced by the continuous spur
        o.location.z -= CAVE_DROP; o["cave_lowered"] = True; moved += 1
    drop(removed)
    return moved

def open_mine_floor(sc):
    """removes the ground over the entrance ramp and the water that flooded the tunnel"""
    ground = next(o for o in sc.collection.objects if o.name.startswith("Terreno"))
    b = bmesh.new(); b.from_mesh(ground.data)
    faces = [f for f in b.faces if -116 < f.calc_center_median().x < -110 and abs(f.calc_center_median().y) < 9]
    bmesh.ops.delete(b, geom=faces, context="FACES"); b.to_mesh(ground.data); b.free()
    water = next(o for o in sc.collection.objects if o.name.startswith("Agua"))
    for v in water.data.vertices: v.co.x = max(v.co.x, -105.0)

def repaint_ground(sc, paths):
    v = bm.V["C"]; clear = Vector(v["clareira"])
    rail = bm.Dist([p.p for p in paths.values()])
    ground = next(o for o in sc.collection.objects if o.name.startswith("Terreno"))
    for f in ground.data.polygons:
        c = f.center
        if c.z < -0.35: m = 4
        elif rail(c.x, c.y) < 2.0: m = 3
        else:
            d = (c.to_2d()-clear).length
            m = 5 if d < 11 else 2 if d < 44 + bm.noise.noise((c.x*.1, c.y*.1, 1))*8 else (1 if v["chao"] == "terra" else 0)
        f.material_index = m

def clear_corridor(sc, paths, radius=2.4):
    keep = ("PP_Mountain", "PP_Bridge", "PP_Cave", "PP_Mine_Wooden", "PP_Rail", "PP_Stone")
    rail = bm.Dist([p.p for p in paths.values()])
    drop(o for o in sc.collection.objects if o.type == "MESH" and o.name.startswith("PP_")
         and not o.name.startswith(keep) and not o.get("cave_lowered")
         and rail(*o.matrix_world.translation.to_2d()) < radius)

def rebuild_bridges(sc, paths):
    """arched footbridges for the walking trails, flat trestles for the track"""
    v = bm.V["C"]; depth = bm.depth_fn(v)
    drop(o for o in sc.collection.objects if o.name.startswith(("PP_Bridge", "Ponte_trilho")))
    for pts in v["trilhas"].values(): bm.bridges(sc, bm.spline(pts), depth)
    return sum(trestle(sc, p, "Ponte_trilho_"+k, depth) for k, p in paths.items())

def place_carts(sc, paths):
    drop(o for o in sc.collection.objects if o.name.startswith("PP_Mine_Cart"))
    for k, (name, where) in enumerate(STOPS.items()):
        path = min(paths.values(), key=lambda p: min((q.to_2d()-Vector(where)).length for q in p.p))
        i = min(range(len(path.p)), key=lambda i: (path.p[i].to_2d()-Vector(where)).length)
        p, _, d = path.frame(path.s[i])
        me = pp.mesh("Mine_Cart_%02d" % (1+k))
        low = min(v.co.z for v in me.vertices)
        o = pp.put(sc, "Mine_Cart_%02d" % (1+k), (p.x, p.y, p.z+RAIL_TOP-low))
        o.rotation_euler = d.to_track_quat("X", "Z").to_euler()

def export(paths):
    """segments in Unity coordinates, one point every ~1 m, for the cart script"""
    unity = lambda p: [round(-p.x, 3), round(p.z+RAIL_TOP, 3), round(-p.y, 3)]
    nodes = {"anel_oeste": ("N","S"), "anel_leste": ("S","N"), "ramal_norte": ("N","M"),
             "ramal_sul": ("S","M"), "mina": ("M","fim_mina")}
    data = {"segments": [dict(name=k, start=nodes[k][0], end=nodes[k][1], length=round(p.length, 2),
                points=[unity(p.point(i*p.length/max(1, int(p.length)))) for i in range(int(p.length)+1)])
            for k, p in paths.items()],
            "stops": {k: unity(Vector((x, y, BASE_Z))) for k, (x, y) in STOPS.items()}}
    with open(os.path.join(pp.OUT, "rail_paths.json"), "w") as f: json.dump(data, f)

def check(paths):
    """joint gaps / heading errors and the tightest curve radius of each segment"""
    ends = []
    for k, p in paths.items():
        ends.append((k, "start", p.p[0], (p.p[1]-p.p[0]).normalized()))
        ends.append((k, "end", p.p[-1], (p.p[-1]-p.p[-2]).normalized()))
    joints = []
    for i, a in enumerate(ends):
        for b in ends[i+1:]:
            gap = (a[2]-b[2]).length
            if gap < 1.0:
                ang = math.degrees(a[3].angle(b[3])); joints.append((a[0], b[0], round(gap, 3), round(min(ang, 180-ang), 1)))
    radius = {}
    for k, p in paths.items():
        r = 1e9; s = 2.0
        while s < p.length-2:
            turn = p.frame(s-1.5)[2].to_2d().angle(p.frame(s+1.5)[2].to_2d(), 0)
            if abs(turn) > 1e-4: r = min(r, 3.0/abs(turn))
            s += 0.5
        radius[k] = (round(p.length, 1), round(r, 1))
    return {"joints": joints, "length_minradius": radius}

def obstacles(sc, paths):
    """casts rays along the cart volume and lists whatever is in the way"""
    bpy.context.window.scene = sc; dg = bpy.context.evaluated_depsgraph_get(); hits = {}
    skip = ("Trilho", "PP_Mine_Cart", "Ponte_trilho", "Trilha", "Terreno", "Agua", "Patio")
    for k, p in paths.items():
        s = 0.0
        while s < p.length-1:
            a, side, _ = p.frame(s); b = p.point(s+1.0)
            for off in (-0.65, 0, 0.65):
                for h in (0.55, 1.1):
                    start = a + side*off + Vector((0,0,h)); d = b + side*off + Vector((0,0,h)) - start
                    ok, loc, _, _, o, _ = sc.ray_cast(dg, start, d.normalized(), distance=d.length)
                    if ok and not o.name.startswith(skip):
                        hits.setdefault(o.name, (k, round(loc.x), round(loc.y)))
            s += 1.0
    return hits

def apply():
    sc = bpy.data.scenes["Mapa_C"]
    paths = {k: Path(v) for k, v in network().items()}
    cave = lower_cave(sc); open_mine_floor(sc)
    drop(o for o in sc.collection.objects if o.name.startswith("Trilho_"))
    tpl = template(); open_tpl = without_ballast(tpl); depth = bm.depth_fn(bm.V["C"])
    for k, p in paths.items():
        rail_object(sc, tpl, p, "Trilho_"+k, 0.004 if k.startswith("ramal") else 0.0, open_tpl, depth)
    bpy.data.meshes.remove(tpl); bpy.data.meshes.remove(open_tpl)
    repaint_ground(sc, paths); clear_corridor(sc, paths); bridges = rebuild_bridges(sc, paths); place_carts(sc, paths)
    export(paths)
    # area scenes share the map objects: link the newly created ones
    new = [o for o in sc.collection.objects if o.name.startswith(("Trilho_", "PP_Bridge", "PP_Mine_Cart", "Ponte_trilho"))]
    for area in (s for s in bpy.data.scenes if s.name.startswith("Area_")):
        for o in new:
            if o.name not in area.collection.objects: area.collection.objects.link(o)
    report = check(paths); report["cave_moved"] = cave; report["rail_bridges"] = bridges
    report["obstacles"] = obstacles(sc, paths)
    return report
