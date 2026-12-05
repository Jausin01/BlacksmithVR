"""Replaces the forge yard of Mapa_Final with the chosen design (variant A of forge_preview)."""
import bpy, bmesh
import forge_area as fa
import forge_preview as fp
import mesh_build as mb

SCENE = "Mapa_Final"

def remove_old(sc):
    removed = []
    for o in list(sc.collection.all_objects):
        if not o.data: continue
        d = (o.matrix_world.translation - fp.CENTRE).xy.length
        if d > 5.5: continue
        small_box = o.type == "MESH" and o.data.name.startswith("m") and max(o.dimensions) < 1.0
        glow = o.type == "LIGHT" and o.data.type == "POINT" and d < 2.5
        if o.data.name.startswith(fp.OLD) or small_box or glow:
            removed.append(o.data.name); mb.unlink(sc, o)
    return removed

def join(sc, objects, name, material):
    """many lumps become one mesh, so they cost one draw call"""
    bme = bmesh.new()
    for o in objects:
        me = o.data.copy(); me.transform(o.matrix_world); bme.from_mesh(me); bpy.data.meshes.remove(me)
    joined = mb.new_object(sc, name, bme, material)
    for o in objects:
        me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    return joined

def run():
    sc = bpy.data.scenes[SCENE]
    if sc.get("forge_design") == "A": return {"skipped": "already applied"}
    bpy.context.window.scene = sc
    bpy.context.view_layer.update()
    removed = remove_old(sc)
    before = set(sc.collection.all_objects)
    fp.variant_a(fa.Frame(sc, fp.CENTRE, 90))
    bpy.context.view_layer.update()
    added = [o for o in sc.collection.all_objects if o not in before]
    lumps = [o for o in added if o.type == "MESH" and o.data.name.startswith("lump")]
    groups = {}
    for o in lumps: groups.setdefault(o.data.materials[0], []).append(o)
    for material, objects in groups.items():
        join(sc, objects, "Forja_brasa" if material.name.startswith("F_brasa") else "Forja_carvao", material)
    sc["forge_design"] = "A"
    return {"removed": len(removed), "added": len(added) - len(lumps) + 2}
