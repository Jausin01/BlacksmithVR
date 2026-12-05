"""Three mine layouts built behind a mine entrance, each in its own scene.

The walkable area is a union of round rooms and corridors. Walls are pack rock panels
placed along its outline; floor and ceiling are simple meshes made here.
"""
import bpy, bmesh, math, random
from mathutils import Vector, noise
import pp_lib as pp
import build_map as bm
import forge_area as fa

HEIGHT = 5.6
NAMES = {"1": "Galeria central", "2": "Descida em niveis", "3": "Lago subterraneo", "4": "Galeria do lago"}
WALLS = ["Cave_Wall_Even_%02d" % i for i in range(1, 6)]
ORES = {"ferro": ["Rock_Veins_01_Iron", "Rock_Veins_02_Iron", "Rock_Veins_03_Iron"],
        "cobre": ["Rock_Veins_01_Copper", "Rock_Veins_02_Copper", "Rock_Veins_03_Copper"],
        "prata": ["Rock_Veins_01_Silver", "Rock_Veins_02_Silver", "Rock_Veins_03_Silver"],
        "ouro":  ["Rock_Veins_01_Gold", "Rock_Veins_02_Gold", "Rock_Veins_03_Gold"],
        "rubi":  ["Rock_Gem_01_Red", "Rock_Gem_02_Red", "Rock_Gem_03_Red"],
        "azul":  ["Rock_Gem_01_Blue", "Rock_Gem_02_Blue", "Rock_Gem_03_Blue"]}

def segment_distance(p, a, b):
    ab = b-a; t = max(0.0, min(1.0, (p-a).dot(ab)/ab.length_squared))
    return (p-a-ab*t).length, t

class Mine:
    def __init__(self, key, rooms, halls, lake=None, open_mouth=False):
        """rooms: name -> (x, y, radius, floor height); halls: (from, to, width)"""
        self.sc = pp.new_scene("Mina_" + key)
        self.f = fa.Frame(self.sc, (0,0,0))
        self.rnd = random.Random(70 + int(key))
        self.rooms = {k: (Vector((v[0], v[1])), v[2], v[3]) for k, v in rooms.items()}
        self.halls = [(self.rooms[a], self.rooms[b], w) for a, b, w in halls]
        self.lake = lake
        self.open_mouth = open_mouth                              # no wall behind the entrance
        self.nodes = {}
        self.torches = 0
        self.shell()
        self.walls()

    # ---------- shape ----------
    def distance(self, x, y):
        """negative inside the walkable area"""
        p = Vector((x, y)); d = 1e9
        for c, r, _ in self.rooms.values():
            d = min(d, (p-c).length - r - noise.noise((x*0.22, y*0.22, 2))*1.1)
        for (a, ra, _), (b, rb, _), w in self.halls:
            d = min(d, segment_distance(p, a, b)[0] - w/2 - noise.noise((x*0.3, y*0.3, 5))*0.5)
        return d

    def floor(self, x, y):
        """rooms are flat, corridors ramp between them"""
        p = Vector((x, y))
        for c, r, h in self.rooms.values():
            if (p-c).length <= r+1.5: return h
        best = None
        for (a, ra, ha), (b, rb, hb), w in self.halls:
            d, _ = segment_distance(p, a, b)
            L = (b-a).length; s = (p-a).dot((b-a)/L)
            h = ha + (hb-ha)*max(0, min(1, (s-ra)/max(1.0, L-ra-rb)))
            if best is None or d < best[0]: best = (d, h)
        return best[1]

    def bounds(self):
        xs = [c.x+k*(r+4) for c, r, _ in self.rooms.values() for k in (-1,1)]
        ys = [c.y+k*(r+4) for c, r, _ in self.rooms.values() for k in (-1,1)]
        return min(xs), max(xs), min(ys), max(ys)

    # ---------- shell ----------
    def shell(self):
        x0, x1, y0, y1 = self.bounds(); S = 1.0
        for name, colour, top in (("Chao", (0.17,0.115,0.075), False), ("Teto", (0.10,0.13,0.18), True)):
            b = bmesh.new(); verts = {}
            def vert(i, j):
                if (i,j) not in verts:
                    x, y = x0+i*S, y0+j*S
                    z = self.floor(x,y) + noise.noise((x*0.35, y*0.35, 9 if top else 1))*(0.7 if top else 0.07)
                    verts[i,j] = b.verts.new((x, y, z + (HEIGHT-0.5 if top else 0)))
                return verts[i,j]
            for j in range(int((y1-y0)/S)):
                for i in range(int((x1-x0)/S)):
                    cx, cy = x0+(i+0.5)*S, y0+(j+0.5)*S
                    if self.distance(cx, cy) > 1.6: continue
                    if not top and self.lake and (Vector((cx,cy))-Vector(self.lake[:2])).length < self.lake[2]: continue
                    q = [vert(i,j), vert(i+1,j), vert(i+1,j+1), vert(i,j+1)]
                    if top: q.reverse()
                    b.faces.new((q[0], q[1], q[2])); b.faces.new((q[0], q[2], q[3]))
            me = bpy.data.meshes.new(name); b.to_mesh(me); b.free()
            me.materials.append(bm.flat("M_"+name, colour))
            self.sc.collection.objects.link(bpy.data.objects.new(name, me))

    def outline(self, S=0.5):
        """marching squares over the distance field, chained into closed loops"""
        x0, x1, y0, y1 = self.bounds()
        nx, ny = int((x1-x0)/S)+1, int((y1-y0)/S)+1
        value = [[self.distance(x0+i*S, y0+j*S) for i in range(nx)] for j in range(ny)]
        links = {}
        for j in range(ny-1):
            for i in range(nx-1):
                corners = ((i,j), (i+1,j), (i+1,j+1), (i,j+1))
                cut = []
                for a, b in zip(corners, corners[1:] + corners[:1]):
                    va, vb = value[a[1]][a[0]], value[b[1]][b[0]]
                    if (va < 0) != (vb < 0):
                        t = va/(va-vb)
                        cut.append((round(x0+(a[0]+(b[0]-a[0])*t)*S, 3), round(y0+(a[1]+(b[1]-a[1])*t)*S, 3)))
                for k in range(0, len(cut)-1, 2):
                    links.setdefault(cut[k], []).append(cut[k+1]); links.setdefault(cut[k+1], []).append(cut[k])
        loops, seen = [], set()
        for start in links:
            if start in seen: continue
            loop, cur = [], start
            while cur is not None:
                loop.append(Vector(cur)); seen.add(cur)
                cur = next((n for n in links[cur] if n not in seen), None)
            if len(loop) > 8: loops.append(loop + [loop[0]])
        return loops

    def walls(self, step=3.4):
        for loop in self.outline():
            total = sum((b-a).length for a, b in zip(loop, loop[1:]))
            count = max(3, round(total/step)); step_len = total/count
            points, walked, want = [loop[0]], 0.0, step_len
            for a, b in zip(loop, loop[1:]):
                seg = (b-a).length
                while seg > 0 and walked+seg >= want:
                    points.append(a.lerp(b, (want-walked)/seg)); want += step_len
                walked += seg
            points[-1] = points[0] if len(points) > count else points[-1]
            for a, b in zip(points, points[1:] + points[:1]):
                if (b-a).length < 0.3: continue
                if self.open_mouth and (a.y+b.y)/2 < 0.6 and abs(a.x+b.x)/2 < 3.6: continue
                d = (b-a).normalized(); mid = (a+b)/2
                out = Vector((self.distance(mid.x+0.3, mid.y)-self.distance(mid.x-0.3, mid.y),
                              self.distance(mid.x, mid.y+0.3)-self.distance(mid.x, mid.y-0.3))).normalized()
                length = (b-a).length*1.3
                p = a - d*(length*0.12) + out*0.7
                z = min(self.floor(a.x,a.y), self.floor(b.x,b.y))
                rise = abs(self.floor(a.x,a.y)-self.floor(b.x,b.y))
                self.f.put(self.rnd.choice(WALLS), (p.x, p.y, z-0.3), math.degrees(math.atan2(d.y, d.x)),
                           (length/13.4, 0.9, (HEIGHT+0.6+rise)/9.4))

    # ---------- dressing ----------
    def put(self, name, x, y, rz=None, s=1.0, z=0.0):
        rz = self.rnd.uniform(0,360) if rz is None else rz
        return self.f.put(name, (x, y, self.floor(x,y)+z), rz, s)

    def light(self, x, y, z, colour, energy):
        return self.f.light((x, y, self.floor(x,y)+z), colour, energy)

    def flame(self, x, y, z, size=0.16):
        """low-poly flame so that a lit torch reads as lit"""
        mat = bm.flat("M_chama", (1.0,0.35,0.03))
        b = mat.node_tree.nodes["Principled BSDF"]
        b.inputs["Emission Color"].default_value = (1.0,0.38,0.04,1); b.inputs["Emission Strength"].default_value = 4
        s = size
        verts = [(s*0.7,0,0), (0,s*0.7,0), (-s*0.7,0,0), (0,-s*0.7,0), (0,0,-s*0.6), (0,0,s*2.0)]
        faces = [(0,1,5),(1,2,5),(2,3,5),(3,0,5),(1,0,4),(2,1,4),(3,2,4),(0,3,4)]
        self.f.mesh(verts, faces, mat, (x, y, self.floor(x,y)+z))

    def torch(self, x, y, energy=130):
        self.put("Torch_Standing_01", x, y, 0, 1.15)
        top = max(v.co.z for v in pp.mesh("Torch_Standing_01").vertices)*1.15
        self.flame(x, y, top+0.08)
        lamp = self.light(x, y, top+0.45, (1,0.52,0.18), energy)
        lamp.data.use_shadow = False                              # the torch itself would block it
        self.torches += 1

    def open_wall(self, x, y):
        """true when the spot is not inside a corridor mouth"""
        p = Vector((x, y))
        return all(segment_distance(p, a[0], b[0])[0] > w/2+0.9 for a, b, w in self.halls)

    def wall_spots(self, room, count, inset, offset=0.0):
        c, r, _ = self.rooms[room]; spots = []
        for k in range(48):
            a = offset + k/48*math.tau; d = Vector((math.cos(a), math.sin(a)))
            reach = r - 1.5
            while self.distance(*(c+d*reach)) < -inset and reach < r+3: reach += 0.1
            p = c+d*reach
            if reach < r+2.9 and self.open_wall(p.x, p.y) and all((p-o[0]).length > 2.6 for o in spots):
                spots.append((p, a))
        if len(spots) > count: spots = [spots[int(i*len(spots)/count)] for i in range(count)]
        return spots

    def ores(self, room, kinds, count):
        for i, (p, a) in enumerate(self.wall_spots(room, count, 0.8)):
            kind = kinds[i % len(kinds)]
            node = self.put(self.rnd.choice(ORES[kind]), p.x, p.y, math.degrees(a)+180, self.rnd.uniform(0.75, 1.05), -0.1)
            node["ore"] = kind
            self.nodes[kind] = self.nodes.get(kind, 0) + 1
            if kind in ("ouro", "rubi", "azul"):                  # rare ores glow a little
                colour = {"ouro": (1,0.8,0.2), "rubi": (1,0.15,0.2), "azul": (0.2,0.5,1)}[kind]
                q = p - Vector((math.cos(a), math.sin(a)))*1.1
                self.light(q.x, q.y, 1.2, colour, 14).data.use_shadow = False

    def torches_in(self, room, count, offset=0.35):
        for p, a in self.wall_spots(room, count, 0.55, offset): self.torch(p.x, p.y)

    def rubble(self, room, count=14):
        c, r, _ = self.rooms[room]
        for _ in range(count):
            a, d = self.rnd.uniform(0, math.tau), r*self.rnd.uniform(0.82, 1.0)
            x, y = c.x+math.cos(a)*d, c.y+math.sin(a)*d
            if self.open_wall(x, y) and self.distance(x, y) < -0.3:
                self.put("Pebbles_%02d" % self.rnd.randint(1, 11), x, y, None, self.rnd.uniform(0.6, 1.0))
            self.put("Stalactite_0%d" % self.rnd.randint(1, 9), x, y, None, self.rnd.uniform(0.7, 1.5), HEIGHT-0.45)

    def supports(self, hall, count=2):
        (a, ra, _), (b, rb, _), w = self.halls[hall]
        d = (b-a).normalized(); L = (b-a).length
        for k in range(count):
            s = ra + (L-ra-rb)*(k+0.5)/count; p = a+d*s
            yaw = math.degrees(math.atan2(d.y, d.x))+90
            self.put("Mine_Wooden_Support_0%d" % (3 + k % 3), p.x, p.y, yaw, ((w+0.5)/11, 0.6, 4.6/9.7))
            if k % 2 == 0:
                side = Vector((-d.y, d.x))*(w/2-0.45)
                self.torch(p.x+side.x, p.y+side.y, 90)

    def sign(self, x, y, face, ore):
        """signpost with a sample of the ore found that way"""
        self.put("Signpost_02", x, y, face, 0.55)
        self.put(ORES[ore][0], x+0.55, y+0.2, 0, 0.35)

    def entrance(self, x, y):
        self.put("Mine_Entrance_Wooden_01", x, y, 0, (0.55, 0.8, 0.46))
        self.put("Lantern_01_Yellow_Light_Iron", x-2.2, y+0.6, 0, 1.2, 1.6)
        self.light(x, y+1.0, 3.0, (1,0.65,0.3), 90)
        self.light(x, y-3.0, 2.5, (0.6,0.75,1.0), 120)             # daylight coming in

    def lighting(self):
        w = bpy.data.worlds.get("W_mina") or bpy.data.worlds.new("W_mina"); w.use_nodes = True
        bg = w.node_tree.nodes["Background"]
        bg.inputs["Color"].default_value = (0.30, 0.34, 0.46, 1); bg.inputs["Strength"].default_value = 0.6
        self.sc.world = w
        self.sc.view_settings.view_transform = "Standard"
        self.sc.eevee.taa_render_samples = 16

    def storage(self, x, y, cart=True):
        """cart, crates and wheelbarrow where the player drops what was mined"""
        if cart: self.put("Mine_Cart_02", x, y, 70, 1.0, 0.45)
        self.put("Crate_Wooden_01", x+1.8, y+0.4, 15, 1.1); self.put("Crate_Wooden_02", x+1.9, y+1.5, 40, 0.9)
        self.put("Wheelbarrow_New_01", x-2.0, y+0.8, -30, 0.8)

# ---------- shared features ----------
def pool(m, centre, radius, crystals, crystal_scale=2.6):
    """water disc with a stone shore and glowing crystals"""
    cx, cy = centre
    edge = radius + 1.0                                      # reaches under the stepped floor edge
    water = [(cx+math.cos(t/48*math.tau)*edge, cy+math.sin(t/48*math.tau)*edge, -0.35) for t in range(48)]
    m.f.mesh(water, [list(range(48))], bm.flat("M_agua", (0.01,0.20,0.30), 0.15))
    bed = [(cx+(x-cx)*1.02, cy+(y-cy)*1.02, -1.4) for x, y, _ in water]
    m.f.mesh(bed, [list(range(48))], bm.flat("M_fundo", (0.01,0.04,0.06)))
    stones = round(radius*5)
    for k in range(stones):
        a = k/stones*math.tau
        m.f.put("Rock_Pile_%02d" % m.rnd.randint(1, 6), (cx+math.cos(a)*radius*1.04, cy+math.sin(a)*radius*1.04, -0.15),
                m.rnd.uniform(0,360), 0.16)
    for x, y in crystals:
        m.f.put("Crystal_Cluster_01_Blue", (x, y, -0.6), m.rnd.uniform(0,360), crystal_scale)
        m.f.light((x, y, 0.8), (0.25,0.7,1.0), 70)

def rank_fence(m, hall, along):
    """removable fence across a corridor; Unity hides it when the rank unlocks"""
    (a, _, _), (b, _, _), w = m.halls[hall]
    d = (b-a).normalized(); side = Vector((-d.y, d.x))
    length = w + 0.8
    start = a + d*along - side*(length/2)
    fence = m.put("Wooden_Fence_01", start.x, start.y, math.degrees(math.atan2(side.y, side.x)), (length/3.0, 1.2, 1.0))
    lamp = a + d*(along-0.35)
    lantern = m.put("Lantern_01_Yellow_Light_Red", lamp.x, lamp.y, 0, 1.0, 0.75)
    glow = m.light(lamp.x, lamp.y, 1.3, (1,0.2,0.15), 25)
    for o in (fence, lantern, glow): o["gate"] = True
    mid = a + d*along
    m.gate = (mid.x, mid.y, math.atan2(d.y, d.x), length)

def cozy_centre(m, x, y, cart=True):
    """campfire and seats on one side, table and storage on the other, lamps around the lake"""
    pool(m, (x, y+1), 4.0, ((x-1.2,y+1.8), (x+1.4,y+0.2)), 1.8)
    for a in (35, 145, 215, 325):
        px, py = x+math.cos(math.radians(a))*5.4, y+1+math.sin(math.radians(a))*5.4
        face = math.degrees(math.atan2(y+1-py, x-px))
        m.put("Street_Lights_01", px, py, face, 0.65)
        m.light(px+(x-px)*0.12, py+(y+1-py)*0.12, 2.2, (1,0.6,0.25), 45)
    fx, fy = x-6.8, y-4.0
    m.put("Campfire_01", fx, fy, 0, 1.0); m.light(fx, fy, 0.8, (1,0.45,0.12), 130)
    for a in (60, 150, 250):
        m.put("Tree_Trunk_01", fx+math.cos(math.radians(a))*1.7, fy+math.sin(math.radians(a))*1.7, a+90, (1.4,1.4,0.9))
    tx, ty = x+6.6, y-4.2
    m.put("Wooden_Table_01", tx, ty, 35, 1.0)
    m.put("Lantern_02_Yellow_Light_Iron", tx, ty, 0, 0.8, 0.83); m.light(tx, ty, 1.5, (1,0.65,0.3), 35)
    for dx, dy in ((1.6,0.7), (1.9,-0.3)):
        m.put("Barrel_01", tx+dx, ty+dy, None, 1.0)
    m.storage(x+6.0, y-1.2, cart)
    for k in range(34):                                      # mushrooms along the shore
        a = m.rnd.uniform(0, math.tau)
        m.put(m.rnd.choice(["Mushroom_Dark_Brown_%02d" % i for i in range(1, 11)]),
              x+math.cos(a)*4.3, y+1+math.sin(a)*4.3, None, m.rnd.uniform(0.6, 1.1))

# ---------- variants ----------
def central_gallery():
    """a hub with three clearly separated rooms, one per ore tier"""
    rooms = {"boca": (0,0,3.2,0), "central": (0,17,8.5,0), "comum": (-20,24,6.5,0),
             "nobre": (3,40,6.5,0), "gemas": (21,22,5.5,0)}
    m = Mine("1", rooms, [("boca","central",5.0), ("central","comum",4.4), ("central","nobre",4.4), ("central","gemas",3.8)])
    m.entrance(0, 1.5)
    m.supports(0, 1); m.supports(1, 2); m.supports(2, 2); m.supports(3, 2)
    m.ores("comum", ["ferro","ferro","cobre"], 9)
    m.ores("nobre", ["prata","prata","ouro"], 8)
    m.ores("gemas", ["rubi","azul"], 5)
    for room, count in (("central",5), ("comum",3), ("nobre",3), ("gemas",2)):
        m.torches_in(room, count); m.rubble(room)
    m.storage(2.8, 19.0)
    m.put("Campfire_01", -2.8, 15.0, 0, 0.9); m.light(-2.8, 15.0, 0.8, (1,0.45,0.12), 90)
    for a in (40, 170, 290):
        m.put("Tree_Trunk_01", -2.8+math.cos(math.radians(a))*1.5, 15.0+math.sin(math.radians(a))*1.5, None, (1.4,1.4,0.9))
    m.sign(-6.0, 22.0, 160, "ferro"); m.sign(3.8, 24.4, 90, "ouro"); m.sign(7.0, 16.0, 10, "rubi")
    m.put("Wooden_Blockade_01", 13.2, 20.1, 105, 1.0)            # gems unlock with rank
    m.light(21, 22, 2.6, (0.9,0.35,0.55), 90)
    m.labels = [("Entrada",0,0), ("Salão central",0,17), ("Ferro e cobre",-20,24), ("Prata e ouro",3,40), ("Gemas",21,22)]
    return m

def descending_levels():
    """three chambers in a row, deeper means rarer"""
    rooms = {"boca": (0,0,3.2,0), "um": (0,15,7.0,0), "dois": (16,35,7.0,-2.6), "tres": (-6,52,8.0,-5.2)}
    m = Mine("2", rooms, [("boca","um",5.0), ("um","dois",4.4), ("dois","tres",4.4)])
    m.entrance(0, 1.5)
    m.supports(0, 1); m.supports(1, 3); m.supports(2, 3)
    m.ores("um", ["ferro","cobre"], 9)
    m.ores("dois", ["prata","ouro"], 8)
    m.ores("tres", ["rubi","azul","ouro"], 8)
    for room, count in (("um",4), ("dois",4), ("tres",4)):
        m.torches_in(room, count); m.rubble(room)
    m.storage(-2.0, 16.5)
    m.sign(3.6, 20.0, 50, "ouro"); m.sign(11.0, 39.0, 140, "rubi")
    for x, y, c in ((-10,55,"Blue"), (-2,57,"Red"), (-11,48,"Blue")):
        m.put("Crystal_Cluster_01_"+c, x, y, None, 2.0)
        m.light(x, y, 1.2, (0.35,0.55,1.0) if c == "Blue" else (1.0,0.3,0.35), 45)
    m.labels = [("Entrada",0,0), ("Nível 1: ferro e cobre",0,15), ("Nível 2: prata e ouro",16,35), ("Nível 3: gemas",-6,52)]
    return m

def underground_lake():
    """walking loop around a lake with ore alcoves off the main ring"""
    ring = {"sul": (0,16,6.0,0), "oeste": (-14,30,6.0,0), "norte": (0,44,6.0,0), "leste": (14,30,6.0,0)}
    rooms = {"boca": (0,0,3.2,0), **ring, "ferro": (-27,22,4.8,0), "ouro": (14,53,4.8,0), "gemas": (28,35,4.2,0)}
    halls = [("boca","sul",5.0), ("sul","oeste",6.5), ("oeste","norte",6.5), ("norte","leste",6.5), ("leste","sul",6.5),
             ("oeste","ferro",3.8), ("norte","ouro",3.8), ("leste","gemas",3.6)]
    rooms["meio"] = (0,30,10.0,0)
    m = Mine("3", rooms, halls, lake=(0,30,7.0))
    m.entrance(0, 1.5)
    pool(m, (0,30), 8.0, ((-2.5,31.5), (2.8,28), (1,33.5)))
    m.supports(0, 1); m.supports(5, 2); m.supports(6, 1); m.supports(7, 1)
    m.ores("ferro", ["ferro","ferro","cobre"], 7)
    m.ores("ouro", ["prata","ouro"], 6)
    m.ores("gemas", ["rubi","azul"], 5)
    m.ores("oeste", ["cobre"], 2); m.ores("norte", ["prata"], 2)
    for room, count in (("sul",3), ("oeste",2), ("norte",2), ("leste",2), ("ferro",2), ("ouro",2), ("gemas",1)):
        m.torches_in(room, count); m.rubble(room, 9)
    m.storage(-3.5, 14.0)
    m.sign(-17.0, 27.0, 210, "ferro"); m.sign(3.5, 46.5, 40, "ouro"); m.sign(17.5, 33.0, 15, "rubi")
    m.labels = [("Entrada",0,0), ("Lago com cristais",0,30), ("Ferro e cobre",-27,22), ("Prata e ouro",14,53), ("Gemas",28,35)]
    return m

def lake_gallery(linked=False):
    """linked: joined to the map, so the mouth stays open and the cart comes from the track"""
    """separate ore rooms (variant 1) around a cozy lake hall (variant 3)"""
    rooms = {"boca": (0,0,3.2,0), "central": (0,19,11.0,0), "comum": (-22,28,6.5,0),
             "nobre": (3,46,6.5,0), "gemas": (23,26,5.5,0)}
    m = Mine("4", rooms, [("boca","central",5.0), ("central","comum",4.4), ("central","nobre",4.4), ("central","gemas",3.8)],
             lake=(0,20,4.0), open_mouth=linked)
    m.entrance(0, 1.5)
    m.supports(0, 1); m.supports(1, 2); m.supports(2, 2); m.supports(3, 2)
    m.ores("comum", ["ferro","ferro","cobre"], 9)
    m.ores("nobre", ["prata","prata","ouro"], 8)
    m.ores("gemas", ["rubi","azul"], 5)
    for room, count in (("central",6), ("comum",3), ("nobre",3), ("gemas",2)):
        m.torches_in(room, count); m.rubble(room)
    cozy_centre(m, 0, 19, cart=not linked)
    m.sign(-9.6, 25.5, 160, "ferro"); m.sign(4.0, 29.0, 90, "ouro"); m.sign(9.8, 24.5, 10, "rubi")
    rank_fence(m, 3, 14.0)
    m.light(23, 26, 2.6, (0.9,0.35,0.55), 90)
    m.labels = [("Entrada",0,0), ("Lago",0,20), ("Ferro e cobre",-22,28), ("Prata e ouro",3,46), ("Gemas",23,26)]
    return m

BUILDERS = {"1": central_gallery, "2": descending_levels, "3": underground_lake, "4": lake_gallery}

# camera: position (x, y), target (x, y), lens; heights are measured from the floor
VIEWS = {
    "1": {"entrada": ((0,4.5), (0,18), 18), "salao": ((-5.5,11.5), (4,22), 17),
          "minerio": ((-15.5,22.5), (-23,25.5), 18), "fundo": ((3,34), (4,44), 17)},
    "2": {"entrada": ((0,4.5), (1,18), 18), "salao": ((-3,10.5), (6,24), 17),
          "minerio": ((13,31), (20,39), 18), "fundo": ((1.5,47), (-9,55), 17)},
    "3": {"entrada": ((0,4.5), (0,22), 18), "salao": ((-6,17), (3,32), 16),
          "minerio": ((-22.5,24.5), (-30,20), 18), "fundo": ((9,40), (-3,29), 17)},
    "4": {"entrada": ((0,6.0), (0,20), 18), "salao": ((-3.5,9.5), (2,23), 16),
          "minerio": ((-17,26), (-25,29.5), 18), "fogueira": ((-2.5,12.0), (-8,16), 18),
          "cerca": ((8.6,21.2), (17,24.3), 20), "fundo": ((3,40), (0,20), 17)},
}

def build(key):
    m = BUILDERS[key](); m.lighting()
    tris = sum(len(p.vertices)-2 for o in m.sc.collection.objects if o.type == "MESH" for p in o.data.polygons)
    return {"name": NAMES[key], "tris": tris, "torches": m.torches, "nodes": m.nodes, "labels": m.labels,
            "heights": {k: v[2] for k, v in m.rooms.items()}}

def shots(key, only=None):
    sc = bpy.data.scenes["Mina_" + key]
    ceiling = next(o for o in sc.collection.objects if o.name.startswith("Teto"))
    floor = next(o for o in sc.collection.objects if o.name.startswith("Chao"))
    def floor_at(x, y):
        return min(((v.co.x-x)**2 + (v.co.y-y)**2, v.co.z) for v in floor.data.vertices)[1]
    for n, (pos, target, lens) in VIEWS[key].items():
        if only and n not in only: continue
        pp.shot(sc, "mina%s_%s.jpg" % (key, n), (*pos, floor_at(*pos)+1.65), (*target, floor_at(*target)+1.1),
                lens=lens, res=(1600,900))
    if only and "topo" not in only: return
    ceiling.hide_render = True
    sun = pp.light(sc, "SUN", (0,0,60), (1,0.95,0.9), 1.6); sun.rotation_euler = (math.radians(20), 0, math.radians(30))
    pp.shot(sc, "mina%s_topo.jpg" % key, (0,27,200), (0,27.01,0), ortho=72, res=(1200,1200))
    bpy.data.objects.remove(sun); ceiling.hide_render = False
