"""Rebuilds the track without stacked geometry.

The pack rail has a ballast longer than the piece, so neighbours flickered. Here the ballast
is one merged surface (fix_ballast), and where two lines coincide only one rail is kept.
"""
import bpy, bmesh
from mathutils import Vector, kdtree
import pp_lib as pp
import build_map as bm_map
import rails, mine_link
import mesh_build as mb
import fix_ballast

ORDER = ["anel_leste", "anel_oeste", "ramal_norte", "ramal_sul", "mina_final"]   # priority
RAIL_OFFSET = 0.645          # rail centre from the track axis
SLEEPER_STEP, RAIL_STEP = 0.007, 0.003
# height level per line: only lines that meet need different levels
LEVEL = {"anel_leste": 0, "anel_oeste": 1, "ramal_norte": 2, "ramal_sul": 3, "mina_final": 1}
BALLAST_DROP = 0.002         # ballast top below the track axis
SAME_RAIL, SAME_SLEEPER = 0.14, 0.7
CHUNK = 2                    # rail pieces per object
BANK_OVERLAP = 0.6           # how far the ballast runs onto each end of a trestle

def paths():
    out = {k: rails.Path(v) for k, v in rails.network().items() if k != "mina"}
    out["mina_final"] = rails.Path(rails.open_spline(mine_link.TRACK))
    return out

def samples(path, step=0.1):
    return [path.frame(i*step) for i in range(int(path.length/step)+1)]

class Near:
    """horizontal distance to a growing set of points"""
    def __init__(self): self.pts, self.tree = [], None
    def add(self, pts):
        self.pts += [Vector((p.x, p.y, 0)) for p in pts]
        self.tree = kdtree.KDTree(len(self.pts))
        for i, p in enumerate(self.pts): self.tree.insert(p, i)
        self.tree.balance()
    def __call__(self, p):
        return 1e9 if not self.tree else self.tree.find(Vector((p.x, p.y, 0)))[2]

def islands(bm):
    seen = set()
    for start in bm.verts:
        if start in seen: continue
        stack, found = [start], [start]; seen.add(start)
        while stack:
            for e in stack.pop().link_edges:
                for v in e.verts:
                    if v not in seen: seen.add(v); stack.append(v); found.append(v)
        yield found

def ballast_colour(full):
    """palette coordinate of the dirt under the sleepers"""
    b = bmesh.new(); b.from_mesh(full)
    bed = next(isle for isle in islands(b) if min(v.co.z for v in isle) < -0.5)
    layer = b.loops.layers.uv.active
    face = max((f for v in bed for f in v.link_faces if f.normal.z > 0.9), key=lambda f: f.calc_area())
    uv = tuple(face.loops[0][layer].uv); b.free()
    return uv

def split_template():
    """sleepers and rails of one piece, each as its own mesh, plus the ballast colour"""
    full = rails.template()
    colour = ballast_colour(full)
    parts = {}
    for key in ("sleepers", "rails"):
        b = bmesh.new(); b.from_mesh(rails.without_ballast(full))
        drop = [v for isle in islands(b) if (max(v.co.z for v in isle) > 0.2) != (key == "rails") for v in isle]
        bmesh.ops.delete(b, geom=drop, context="VERTS")
        me = bpy.data.meshes.new("tpl_" + key); b.to_mesh(me); b.free(); parts[key] = me
    return parts, colour

def bend(out, tpl, path, k, sx, lift):
    first = len(out.verts); out.from_mesh(tpl); out.verts.ensure_lookup_table()
    new = out.verts[first:]
    for v in new:
        co = v.co.copy()
        p, side, _ = path.frame((k*rails.PIECE + co.x)*sx)
        v.co = p + side*(co.y + rails.CENTER_FIX) + Vector((0, 0, co.z*0.5 + lift))
    return new

def sleeper_mesh(path, tpl, sx, pieces, lift, taken):
    out = bmesh.new()
    for k in pieces: bend(out, tpl, path, k, sx, lift)
    drop = [v for isle in list(islands(out))
            if taken(sum((v.co for v in isle), Vector())/len(isle)) < SAME_SLEEPER for v in isle]
    bmesh.ops.delete(out, geom=drop, context="VERTS")
    return out

def rail_mesh(path, tpl, sx, pieces, lift, taken):
    out = bmesh.new()
    for k in pieces: bend(out, tpl, path, k, sx, lift)
    drop = [f for f in out.faces if taken(f.calc_center_median()) < SAME_RAIL]
    bmesh.ops.delete(out, geom=drop, context="FACES")
    return out

def join(sc, name, meshes):
    out = bmesh.new()
    for b in meshes:
        me = bpy.data.meshes.new("part"); b.to_mesh(me); b.free()
        out.from_mesh(me); bpy.data.meshes.remove(me)
    return mb.new_object(sc, name, out, pp.palette_mat())

def apply(sc):
    import fix_bridges     # imported here: fix_bridges imports this module
    for o in [o for o in sc.collection.all_objects
              if o.name.startswith("Trilho_") and not o.name.startswith("Trilho_batente")]:
        mb.unlink(sc, o)
    parts, colour = split_template()
    depth = bm_map.depth_fn(bm_map.V["C"])
    axes, heads = Near(), Near()
    all_paths = paths(); lines = []
    for key in ORDER:
        path = all_paths[key]
        count = max(1, round(path.length/rails.PIECE)); sx = path.length/(count*rails.PIECE)
        wet = fix_bridges.wet_spans(path, depth) if key == "anel_leste" else []
        lines.append((path, [(a + BANK_OVERLAP, b - BANK_OVERLAP) for a, b in wet]))
        for n, first in enumerate(range(0, count, CHUNK)):
            pieces = range(first, min(count, first + CHUNK))
            sleepers = sleeper_mesh(path, parts["sleepers"], sx, pieces, -SLEEPER_STEP*LEVEL[key], axes)
            iron = rail_mesh(path, parts["rails"], sx, pieces, -RAIL_STEP*LEVEL[key], heads)
            join(sc, "Trilho_%s_%02d" % (key, n), [sleepers, iron])
        line = samples(path)
        axes.add([p for p, _, _ in line])
        heads.add([p + side*k*RAIL_OFFSET for p, side, _ in line for k in (-1, 1)])
    fix_ballast.build(sc, lines, rails.BASE_Z - BALLAST_DROP, colour, pp.palette_mat())
    for me in parts.values(): bpy.data.meshes.remove(me)
    return {"lines": len(ORDER)}
