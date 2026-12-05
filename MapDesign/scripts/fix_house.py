"""Turns the pack house into the player's home: matte materials and no second forge."""
import bpy, math
import pp_lib as pp
import mesh_build as mb

# forge set that duplicated the stations of the forge yard
REMOVED = ("Casa_Forge_low", "Casa_Bellows", "Casa_FireIron", "Casa_Workbench",
           "Casa_Vase_low_ForgeMat", "Casa_Ingot_low")
# storage corner under the porch, where the forge was: (pack mesh, x, y, heading in degrees)
ADDED = (("Tool_Holder_01", -3.1, -43.9, 0), ("Crate_Wooden_01", -2.0, -43.8, 8),
         ("Crate_Wooden_02", -1.7, -43.1, -12))
ROUGHNESS = 0.9

def matte(material):
    """the pack maps made wood and stone look like wet rubber"""
    for node in material.node_tree.nodes:
        if node.type != "BSDF_PRINCIPLED": continue
        for name, value in (("Metallic", 0.0), ("Roughness", ROUGHNESS)):
            socket = node.inputs[name]
            for link in list(socket.links): material.node_tree.links.remove(link)
            socket.default_value = value

def home_collection(source):
    name = "Casa_jogo"
    old = bpy.data.collections.get(name)
    if old: bpy.data.collections.remove(old)
    home = bpy.data.collections.new(name)
    home.instance_offset = source.instance_offset
    for o in source.all_objects:
        if o.name.startswith(REMOVED): continue
        home.objects.link(o)
        for slot in o.material_slots:
            if slot.material: matte(slot.material)
    return home

def apply(sc):
    empty = next(o for o in sc.collection.all_objects if o.type == "EMPTY" and o.instance_collection)
    source = empty.instance_collection
    home = home_collection(source)
    copy = empty.copy(); copy.instance_collection = home
    sc.collection.objects.link(copy); mb.unlink(sc, empty)
    for name, x, y, heading in ADDED:
        pp.put(sc, name, (x, y, 0.04), heading)
    return {"removed": len(source.all_objects) - len(home.objects), "added": len(ADDED)}
