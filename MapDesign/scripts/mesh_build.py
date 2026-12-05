"""Small mesh helpers shared by the map fix modules."""
import bpy, bmesh
from mathutils import Vector

UP = Vector((0, 0, 1))

def unlink(sc, o):
    """removes an object from one scene only, other variant scenes keep it"""
    for c in [sc.collection] + list(sc.collection.children_recursive):
        if o.name in c.objects: c.objects.unlink(o)

def palette_uv(mesh, island_filter):
    """palette coordinate of the largest face accepted by island_filter(face)"""
    uv = mesh.uv_layers.active.data
    best = max((p for p in mesh.polygons if island_filter(p)), key=lambda p: p.area)
    return tuple(uv[best.loop_start].uv)

def frame(p, forward):
    flat = Vector((forward.x, forward.y, 0)).normalized()
    return p, Vector((-flat.y, flat.x, 0))

def sweep(bm, frames, profile, uv=None):
    """closed (side, height) profile extruded through (point, side) frames, with end caps"""
    rings = [[bm.verts.new(p + side*y + UP*z) for y, z in profile] for p, side in frames]
    n = len(profile)
    faces = [bm.faces.new((a[i], a[(i+1) % n], b[(i+1) % n], b[i]))
             for a, b in zip(rings, rings[1:]) for i in range(n)]
    faces += [bm.faces.new(rings[0][::-1]), bm.faces.new(rings[-1])]
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    if uv:
        layer = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
        for f in faces:
            for loop in f.loops: loop[layer].uv = uv

def rectangle(width, bottom, top, centre=0.0):
    a, b = centre - width/2, centre + width/2
    return [(a, bottom), (b, bottom), (b, top), (a, top)]

def new_object(sc, name, bm, material):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(material)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    return o
