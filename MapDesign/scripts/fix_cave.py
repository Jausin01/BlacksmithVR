"""One rock wall that fills the mine mouth right up to the rim of the mountain arch.

It replaces the three facade panels. The depth of every point is taken from the mountain around
the hole, so the wall meets the arch instead of sitting behind it.
"""
import bmesh
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree
import pp_lib as pp
import mesh_build as mb

CELL = 0.7
Y0, COLUMNS = -15*CELL, 29                 # grid across the mouth
Z0, ROWS = -1*CELL, 19                     # grid from just under the ground up into the arch
OPENING_HALF, OPENING_TOP = 4*CELL, 7*CELL  # tunnel opening
HOLE_X = -127.0                            # a ray reaching deeper than this went through the mouth
OVER, UNDER = 0.15, 0.6                    # first ring covers the rim, outer rings are buried
FRONT_LIMIT = -110.2                       # stay behind the lamps and the signpost
THROAT_X = -112.9                          # the opening is closed back to the mine frame
CAP_Z = (4.6, 7.0)                         # closes the space above the mine ceiling
RELIEF = 0.7
JAGGED = 0.55                              # how far the opening edge breaks outwards

def mountain_tree(sc):
    verts, faces = [], []
    for o in sc.collection.all_objects:
        if o.type == "MESH" and "Mountain" in o.name:
            n = len(verts)
            verts += [o.matrix_basis @ v.co for v in o.data.vertices]
            faces += [[n+i for i in p.vertices] for p in o.data.polygons]
    return BVHTree.FromPolygons(verts, faces)

def neighbours(i, j):
    for a, b in ((i-1, j), (i+1, j), (i, j-1), (i, j+1)):
        if 0 <= a <= COLUMNS and 0 <= b <= ROWS: yield a, b

def depths(sc):
    """{grid point: x} for the hole and three rings of mountain around it"""
    tree = mountain_tree(sc)
    surface = {}
    for i in range(COLUMNS+1):
        for j in range(ROWS+1):
            hit = tree.ray_cast(Vector((-80, Y0+i*CELL, Z0+j*CELL + 0.001)), Vector((-1, 0, 0)), 80)[0]
            surface[i, j] = hit.x if hit and hit.x > HOLE_X else None
    hole = {k for k, x in surface.items() if x is None}
    ring1 = {n for k in hole for n in neighbours(*k) if n not in hole}
    ring2 = {n for k in ring1 for n in neighbours(*k) if n not in hole and n not in ring1}
    ring3 = {n for k in ring2 for n in neighbours(*k) if n not in hole and n not in ring1 and n not in ring2}
    x = {k: surface[k] + OVER for k in ring1}
    x.update({k: surface[k] - UNDER for k in ring2 | ring3})
    x.update({k: -111.5 for k in hole})
    for _ in range(300):                   # smooth membrane stretched between the rim points
        for k in hole:
            around = [x[n] for n in neighbours(*k) if n in x]
            x[k] = sum(around)/len(around)
    for i, j in hole:
        rock = noise.noise(((Y0+i*CELL)*0.45, (Z0+j*CELL)*0.45, 3.7))*RELIEF
        x[i, j] = min(x[i, j] + rock, FRONT_LIMIT)
    return x, hole

def is_opening(i, j):
    """cell (i, j) lies inside the tunnel opening"""
    return abs(Y0+(i+0.5)*CELL) < OPENING_HALF and Z0+(j+0.5)*CELL < OPENING_TOP

def edge_point(i, j):
    """(y, z) of a grid point; points on the opening edge are pushed outwards to look like broken rock"""
    y, z = Y0+i*CELL, Z0+j*CELL
    side = abs(abs(y)-OPENING_HALF) < 0.01 and 0 < z < OPENING_TOP+0.01
    top = abs(z-OPENING_TOP) < 0.01 and abs(y) < OPENING_HALF+0.01
    push = abs(noise.noise((y*1.3, z*1.3, 8.1)))*2*JAGGED
    if side: y += push if y > 0 else -push
    if top: z += push
    return y, z

def apply(sc):
    panels = [o for o in sc.collection.all_objects if o.name.startswith("Boca_")]
    colour = mb.palette_uv(panels[0].data, lambda p: True)
    for o in panels: mb.unlink(sc, o)
    x, hole = depths(sc)
    bm = bmesh.new()
    layer = bm.loops.layers.uv.new("UVMap")
    verts = {}
    def vert(i, j):
        if (i, j) not in verts: verts[i, j] = bm.verts.new((x[i, j], *edge_point(i, j)))
        return verts[i, j]
    def face(*corners):
        f = bm.faces.new(corners)
        for loop in f.loops: loop[layer].uv = colour
    kept = set()
    for i in range(COLUMNS):
        for j in range(ROWS):
            corners = ((i, j), (i+1, j), (i+1, j+1), (i, j+1))
            if any(c not in x for c in corners): continue
            if is_opening(i, j): continue
            kept.add((i, j))
            a, b, c, d = (vert(*p) for p in corners)
            face(a, b, c); face(a, c, d)                 # counter-clockwise seen from +x
    # throat: from the opening edge back to the mine frame
    back = {}
    def behind(v):
        if v not in back: back[v] = bm.verts.new((THROAT_X, v.co.y, v.co.z))
        return back[v]
    for i, j in kept:
        for other, p, q in (((i-1, j), (i, j+1), (i, j)), ((i+1, j), (i+1, j), (i+1, j+1)),
                            ((i, j-1), (i, j), (i+1, j)), ((i, j+1), (i+1, j+1), (i, j+1))):
            if not is_opening(*other): continue
            a, b = verts[p], verts[q]
            face(b, a, behind(a), behind(b))             # faces look into the opening
    side = OPENING_HALF + 2*JAGGED
    face(*(bm.verts.new((THROAT_X, y, z)) for y, z in
           ((-side, CAP_Z[0]), (side, CAP_Z[0]), (side, CAP_Z[1]), (-side, CAP_Z[1]))))
    mb.new_object(sc, "Boca_rocha", bm, pp.palette_mat())
    return {"cells": len(kept), "removed_panels": len(panels)}
