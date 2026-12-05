"""Exports scene Mapa_Final to Assets/BlacksmithMap.

Pack meshes become placement records (Unity instantiates the pack prefabs).
Everything modelled here goes into one GLB whose node names carry the collider group.
Unity axes: (x, y, z) = (-x_blender, z_blender, -y_blender).
"""
import bpy, json, math, os, shutil
from mathutils import Vector, Matrix
import pp_lib as pp
import build_map as bm
import glb_alpha
import mesh_split

SCENE = "Mapa_Final"
TARGET = os.path.join(pp.ROOT, "Assets", "BlacksmithMap")
ORE_LEVEL = {"ferro": 1, "cobre": 1, "prata": 2, "ouro": 2, "rubi": 3, "azul": 3}
SOFT = ("PP_Grass", "PP_Mushroom", "PP_Pebbles", "PP_Flower", "PP_Plant", "PP_Fern", "PP_Bush")
SOLID_MATERIALS = ("F_madeira", "FurnitureMat", "T_pedra")

def point(v):
    return [round(-v.x, 4), round(v.z, 4), round(-v.y, 4)]

def base_name(block):
    head, _, tail = block.name.rpartition(".")
    return head if tail.isdigit() else block.name

def is_pack_piece(o):
    """true when the mesh is an untouched pack mesh that Unity already has"""
    name = base_name(o.data)
    if not name.startswith("PP_") or "_corte" in o.name: return False
    original = pp.mesh(name + ".fbx")
    return original is not None and len(original.vertices) == len(o.data.vertices)

def group_of(o):
    name = o.name
    if name.startswith(("Terreno", "Mina_Chao", "Remendo", "Casa_Ground", "Ponte_pe_piso")): return "walk"
    if "_corte" in name or name.startswith(("Casa_", "Boca_", "Mina_Teto", "Ponte", "Trilho_batente")): return "solid"
    if any(s.material and s.material.name.startswith(SOLID_MATERIALS) for s in o.material_slots): return "solid"
    return "decor"

def piece_group(name):
    if name.startswith("PP_Bridge"): return "walk"
    return "decor" if name.startswith(SOFT + ("PP_Stalactite",)) else "solid"

def piece(o):
    C = pp.C
    M = C.inverted() @ o.matrix_basis @ C
    loc, rot, scale = M.decompose()
    error = max(abs(a-b) for ra, rb in zip(M, Matrix.LocRotScale(loc, rot, scale)) for a, b in zip(ra, rb))
    name = base_name(o.data)
    ore = o.get("ore", "")
    record = {"asset": name, "position": [round(v, 4) for v in loc],
              "rotation": [round(v, 6) for v in (rot.x, rot.y, rot.z, rot.w)],
              "scale": [round(v, 4) for v in scale], "group": piece_group(name),
              "ore": ore, "oreLevel": ORE_LEVEL.get(ore, 0), "gate": bool(o.get("gate")),
              "inMine": bool(o.get("mine"))}
    return record, error

def asset_bounds(name):
    vs = [point(v.co) for v in pp.mesh(name + ".fbx").vertices]
    return {"asset": name, "min": [min(v[i] for v in vs) for i in range(3)],
            "max": [max(v[i] for v in vs) for i in range(3)]}

def light_record(o):
    d = o.data
    direction = o.matrix_basis.to_3x3() @ Vector((0, 0, -1))
    return {"sun": d.type == "SUN", "position": point(o.matrix_basis.translation), "direction": point(direction),
            "color": [round(c, 4) for c in d.color], "energy": round(d.energy, 3),
            "inMine": bool(o.get("mine")), "gate": bool(o.get("gate"))}

def instanced_objects(sc):
    """(object, map matrix) for meshes that live inside collection instances, such as the house"""
    for empty in sc.collection.all_objects:
        source = empty.instance_collection if empty.type == "EMPTY" else None
        if not source: continue
        base = empty.matrix_basis @ Matrix.Translation(-source.instance_offset)
        for o in source.all_objects:
            if o.type == "MESH": yield o, base @ o.matrix_world

def export_custom(objects, instanced, path):
    temp = bpy.data.scenes.new("Export_tmp")
    previous = bpy.context.window.scene
    chunks = []
    for i, o in enumerate(objects):
        c = o.copy(); c.name = "%s__%04d" % (group_of(o), i); c.matrix_basis = o.matrix_basis.copy()
        if not o.name.startswith("Terreno"):
            temp.collection.objects.link(c)
            continue
        for n, mesh in enumerate(mesh_split.grid_chunks(o.data)):
            part = c.copy(); part.name = "%s_%d" % (c.name, n); part.data = mesh
            temp.collection.objects.link(part); chunks.append(mesh)
        bpy.data.objects.remove(c)
    for i, (o, matrix) in enumerate(instanced):
        c = o.copy(); c.name = "%s__i%04d" % (group_of(o), i); c.matrix_world = matrix
        temp.collection.objects.link(c)
    bpy.context.window.scene = temp
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_active_scene=True,
                              export_cameras=False, export_lights=False, export_extras=False,
                              export_animations=False)
    bpy.context.window.scene = previous
    bpy.data.batch_remove(list(temp.collection.objects))
    bpy.data.scenes.remove(temp)
    for mesh in chunks: bpy.data.meshes.remove(mesh)

def missing_prefabs(names):
    found = set()
    for _, _, files in os.walk(os.path.join(pp.PACK, "Prefabs")):
        found.update(f[:-7] for f in files if f.endswith(".prefab"))
    return sorted(set(names) - found)

def run(spawn):
    sc = bpy.data.scenes[SCENE]
    meshes = [o for o in sc.collection.all_objects if o.type == "MESH"]
    pieces, custom, worst = [], [], 0.0
    for o in meshes:
        if is_pack_piece(o):
            record, error = piece(o); pieces.append(record); worst = max(worst, error)
        else:
            custom.append(o)
    instanced = list(instanced_objects(sc))
    names = sorted({p["asset"] for p in pieces})
    lx, ly, radius = sc["lake"]; gx, gy, yaw, width = sc["gate"]
    layout = {
        "pieces": pieces,
        "assets": [asset_bounds(n) for n in names],
        "lights": [light_record(o) for o in sc.collection.all_objects if o.type == "LIGHT"],
        "lake": {"position": point(Vector((lx, ly, 0))), "radius": radius},
        # yaw turns a Unity box so that its local x follows the fence
        "gate": {"position": point(Vector((gx, gy, 0))), "yaw": round(180 - math.degrees(yaw), 2), "width": width},
        "spawn": {"position": point(Vector(spawn[0])), "yaw": spawn[1]},
        "boundaries": [{"position": point(Vector((x, y, 0))), "yaw": round(180 - math.degrees(h), 2), "width": w}
                       for x, y, h, w in (list(b) for b in sc.get("boundaries", []))],
    }
    for folder in ("Data", "Models"): os.makedirs(os.path.join(TARGET, folder), exist_ok=True)
    with open(os.path.join(TARGET, "Data", "map_layout.json"), "w") as f: json.dump(layout, f)
    shutil.copy(os.path.join(pp.OUT, "rail_paths.json"), os.path.join(TARGET, "Data", "rail_paths.json"))
    export_custom(custom, instanced, os.path.join(TARGET, "Models", "MapCustom.glb"))
    glb_alpha.fix(os.path.join(TARGET, "Models", "MapCustom.glb"))
    return {"pieces": len(pieces), "custom": len(custom), "instanced": len(instanced), "assets": len(names), "lights": len(layout["lights"]),
            "ores": sum(1 for p in pieces if p["ore"]), "gate_pieces": sum(1 for p in pieces if p["gate"]),
            "gate_lights": sum(1 for l in layout["lights"] if l["gate"]),
            "max_decompose_error": round(worst, 4), "no_prefab": missing_prefabs(names),
            "custom_names": sorted({o.name.split(".")[0] for o in custom}),
            "glb_mb": round(os.path.getsize(os.path.join(TARGET, "Models", "MapCustom.glb"))/1e6, 2)}
