"""Removes flickering between the flat layers of the ground (terrain, yard, trails, paths)."""
import bpy
import numpy as np
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt
import mesh_build as mb

TERRAIN_TOP = 0.02    # highest terrain vertex
YARD_Z = 0.035        # dirt yard of the house
LOW_TRAIL_Z = 0.06    # main trails (forest trails stay at 0.11)
PATCH_Z = -0.13       # patch under the mine mouth, only seen through holes
STEP = 0.007          # height step between overlapping copies of a piece
STAGGERED = ("PP_Stone_Path", "PP_Crate_Wooden", "PP_Rock_Moss")

def replace_mesh(o, edit):
    me = o.data.copy(); edit(o, me); o.data = me

def set_height(o, z):
    def edit(obj, me):
        local = z - obj.matrix_basis.translation.z
        for v in me.vertices: v.co.z = local
    replace_mesh(o, edit)

def flatten_terrain(o):
    def edit(obj, me):
        limit = TERRAIN_TOP - obj.matrix_basis.translation.z
        for v in me.vertices: v.co.z = min(v.co.z, limit)
    replace_mesh(o, edit)

def unpaint_track(o):
    """terrain faces painted for the old track take the material of their neighbours"""
    me = o.data
    dirt = next(i for i, m in enumerate(me.materials) if m.name.startswith("T_trilha"))
    around = {}
    for p in me.polygons:
        for v in p.vertices: around.setdefault(v, []).append(p.index)
    pending = {p.index for p in me.polygons if p.material_index == dirt}
    count = len(pending)
    while pending:
        found = {}
        for i in pending:
            near = [me.polygons[j].material_index for v in me.polygons[i].vertices for j in around[v] if j not in pending]
            if near: found[i] = max(set(near), key=near.count)
        if not found: break
        for i, m in found.items(): me.polygons[i].material_index = m
        pending -= set(found)
    return count

def merge_ribbons(sc, ribbons, z, name):
    """2D union: crossing trails become one surface without stacked faces"""
    verts, faces = [], []
    for o in ribbons:
        o.data.calc_loop_triangles()
        for t in o.data.loop_triangles:
            pts = [(o.matrix_basis @ o.data.vertices[i].co).to_2d() for i in t.vertices]
            if abs((pts[1]-pts[0]).cross(pts[2]-pts[0])) < 1e-5: continue
            n = len(verts); verts += pts; faces.append([n, n+1, n+2])
    out_v, _, out_f, _, _, sources = delaunay_2d_cdt(verts, [], faces, 1, 1e-4)
    up = []
    for f, origin in zip(out_f, sources):
        if not origin: continue        # a hole enclosed by crossing trails
        a, b, c = (out_v[i] for i in f[:3])
        up.append(list(f) if (b-a).cross(c-a) > 0 else list(f)[::-1])
    me = bpy.data.meshes.new(name)
    me.from_pydata([(v.x, v.y, z) for v in out_v], [], up)
    me.materials.append(ribbons[0].data.materials[0])
    sc.collection.objects.link(bpy.data.objects.new(name, me))
    for o in ribbons: mb.unlink(sc, o)

def footprint(o):
    pts = [o.matrix_basis @ Vector(c) for c in o.bound_box]
    return [min(p[k] for p in pts) for k in (0, 1)], [max(p[k] for p in pts) for k in (0, 1)]

def stagger(sc, kind):
    """overlapping copies of the same pack piece get slightly different heights"""
    tiles = [o for o in sc.collection.all_objects if o.type == "MESH" and kind in o.name]
    done = []
    for o in tiles:
        lo, hi = footprint(o)
        used = {level for lo2, hi2, level in done
                if all(lo[k] < hi2[k] and hi[k] > lo2[k] for k in (0, 1))}
        level = next(i for i in range(len(used)+1) if i not in used)
        done.append((lo, hi, level))
        if level:
            c = o.copy(); c.matrix_basis = o.matrix_basis.copy(); c.location.z += STEP*level
            sc.collection.objects.link(c); mb.unlink(sc, o)
    return len(tiles)

def apply(sc):
    meshes = [o for o in sc.collection.all_objects if o.type == "MESH"]
    trails = {}
    for o in meshes:
        mats = [m.name for m in o.data.materials if m]
        if o.name.startswith("Terreno"):
            flatten_terrain(o); unpaint_track(o)
        elif o.name.startswith("Remendo"): set_height(o, PATCH_Z)
        elif "T_patio" in mats: set_height(o, YARD_Z)
        elif o.name.startswith("Trilha"):
            z = round((o.matrix_basis @ o.data.vertices[0].co).z, 2)
            trails.setdefault(z, []).append(o)
    for z, ribbons in sorted(trails.items()):
        low = z < 0.09
        merge_ribbons(sc, ribbons, LOW_TRAIL_Z if low else z, "Trilha_unida_" + ("principal" if low else "floresta"))
    return {"trail_layers": {str(z): len(r) for z, r in trails.items()}, "staggered": {kind: stagger(sc, kind) for kind in STAGGERED}}
