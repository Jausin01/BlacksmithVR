"""Fixes transparency in the exported GLB.

The house materials come out as alpha BLEND, which sorts badly in Unity and is costly on Quest.
Everything becomes opaque, except the few meshes whose texture really has holes: those use alpha clip.
"""
import json, struct

CUTOUT_MESHES = ("Sign3_low", "Hay_low", "Ground_high")
CUTOFF = 0.5

def read(path):
    with open(path, "rb") as f: data = f.read()
    length = struct.unpack("<I", data[12:16])[0]
    return json.loads(data[20:20 + length]), data[20 + length:]

def write(path, gltf, rest):
    text = json.dumps(gltf, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    total = 20 + len(text) + len(rest)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, total))
        f.write(struct.pack("<I4s", len(text), b"JSON") + text + rest)

def fix(path):
    gltf, rest = read(path)
    materials = gltf["materials"]
    blended = {i for i, m in enumerate(materials) if m.get("alphaMode") == "BLEND"}
    for i in blended: materials[i].pop("alphaMode")
    cutouts = {}
    for mesh in gltf["meshes"]:
        if not any(key in mesh["name"] for key in CUTOUT_MESHES): continue
        for primitive in mesh["primitives"]:
            source = primitive["material"]
            if source not in blended: continue
            if source not in cutouts:
                cutouts[source] = len(materials)
                materials.append(dict(materials[source], name=materials[source]["name"] + "_cutout",
                                      alphaMode="MASK", alphaCutoff=CUTOFF))
            primitive["material"] = cutouts[source]
    write(path, gltf, rest)
    return {"made_opaque": len(blended), "cutout_materials": len(cutouts)}
