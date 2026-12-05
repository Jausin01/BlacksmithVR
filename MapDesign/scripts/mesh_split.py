"""Splits a large mesh into a grid of chunks.

Unity cannot generate lightmap UVs for the whole terrain; smaller pieces work and also cull better.
"""
import bpy, bmesh
from mathutils import Vector

def grid_chunks(mesh, columns=3, rows=3):
    """returns one new mesh per non empty grid cell, using the local XY plane"""
    xs = [v.co.x for v in mesh.vertices]; ys = [v.co.y for v in mesh.vertices]
    low = Vector((min(xs), min(ys))); size = Vector((max(xs), max(ys))) - low

    def cell(center):
        col = min(int((center.x - low.x) / size.x * columns), columns - 1)
        row = min(int((center.y - low.y) / size.y * rows), rows - 1)
        return row * columns + col

    cells = [cell(p.center) for p in mesh.polygons]
    chunks = []
    for key in sorted(set(cells)):
        bm = bmesh.new(); bm.from_mesh(mesh); bm.faces.ensure_lookup_table()
        outside = [f for f, c in zip(bm.faces, cells) if c != key]
        bmesh.ops.delete(bm, geom=outside, context="FACES")
        chunk = bpy.data.meshes.new("%s_%d" % (mesh.name, key))
        for material in mesh.materials: chunk.materials.append(material)
        bm.to_mesh(chunk); bm.free()
        chunks.append(chunk)
    return chunks
