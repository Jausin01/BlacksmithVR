"""One ballast surface for the whole network: the union of every line, so nothing stacks."""
import bpy, bmesh
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt
import rails

HALF_TOP = 1.15              # half width of the flat top
SKIRT_RUN, FOOT_Z = 0.4, -0.18

def strip_triangles(path, skip_spans, verts, faces):
    """flat quads along one line, left open inside the trestle spans"""
    steps = max(1, int(path.length/0.5)); previous = None
    for i in range(steps+1):
        s = path.length*i/steps
        if any(a < s < b for a, b in skip_spans): previous = None; continue
        p, side, _ = path.frame(s)
        pair = (p.to_2d() + side.to_2d()*HALF_TOP, p.to_2d() - side.to_2d()*HALF_TOP)
        if previous:
            for tri in ((previous[0], previous[1], pair[1]), (previous[0], pair[1], pair[0])):
                n = len(verts); verts.extend(tri); faces.append([n, n+1, n+2])
        previous = pair

def union(verts, faces):
    out_v, _, out_f, _, _, sources = delaunay_2d_cdt(verts, [], faces, 1, 1e-4)
    up = []
    for f, origin in zip(out_f, sources):
        if not origin: continue        # a hole enclosed by the lines, such as inside the wye
        a, b, c = (out_v[i] for i in f[:3])
        up.append(list(f) if (b-a).cross(c-a) > 0 else list(f)[::-1])
    return out_v, up

def boundary(faces):
    """directed edges that belong to a single face"""
    edges = {(f[i], f[(i+1) % len(f)]) for f in faces for i in range(len(f))}
    return [(a, b) for a, b in edges if (b, a) not in edges]

def build(sc, lines, top_z, colour, material, name="Trilho_leito"):
    """lines: list of (path, skip_spans)"""
    verts, faces = [], []
    for path, skip in lines: strip_triangles(path, skip, verts, faces)
    pts, faces = union(verts, faces)
    rim = boundary(faces)
    outward = {}
    for a, b in rim:
        d = (pts[b]-pts[a]).normalized(); n = Vector((d.y, -d.x))      # faces are CCW
        for i in (a, b): outward[i] = outward.get(i, Vector((0, 0))) + n
    coords = [(p.x, p.y, top_z) for p in pts]
    foot = {}
    for i, n in outward.items():
        q = pts[i] + n.normalized()*SKIRT_RUN
        foot[i] = len(coords); coords.append((q.x, q.y, FOOT_Z))
    faces += [[b, a, foot[a], foot[b]] for a, b in rim]
    me = bpy.data.meshes.new(name); me.from_pydata(coords, [], faces); me.materials.append(material)
    layer = me.uv_layers.new(name="UVMap")
    for loop in layer.data: loop.uv = colour
    sc.collection.objects.link(bpy.data.objects.new(name, me))
