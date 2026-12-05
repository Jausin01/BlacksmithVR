"""Catalog sheet of candidate pieces."""
import bpy, math
from mathutils import Vector
import pp_lib as pp

NAMES = ["Furnace_01","Furnace_02","Furnace_03","Bellows_01","Bellows_02","Anvil_New_01_New_Iron","Anvil_Used_01_Used_Iron",
 "Quenching_Trough_01","Quenching_Trough_02","Grinding_Stone_01","Tool_Holder_01","Tool_Holder_02","Forging_Tongs_01","Charcoal_Fork_New_01_Iron",
 "Wooden_Table_01","Wooden_Table_02","Barrel_01","Bucket_01","Chimney_01","Bar_Iron_01","Whetstone_01",
 "Blacksmith_Roof_01","Blacksmith_Roof_06","Blacksmith_Roof_Small_01","Blacksmith_Roof_End_01","Blacksmith_Roof_Support_01","Beam_Wooden_01","Beam_Wooden_Edge_01",
 "Wooden_Floor_01","Stone_Ground_01","Stone_Path_01","Wooden_Wall_01","Wooden_Wall_Small_01","Wooden_Beam_Wall_01","Fence_House_01",
 "Blacksmithing_Sign_01","Blacksmithing_Sign_02","Street_Lights_01","Lantern_01_Yellow_Light_Iron","Paper_Roll_01","Inkbottle_01","Candle_Holder_01"]

def run():
    sc = pp.new_scene("Catalogo")
    info = {}
    black = bpy.data.materials.new("txt"); black.use_nodes = True
    black.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0,0,0,1)
    for i, n in enumerate(NAMES):
        me = pp.mesh(n)
        if me is None: info[n] = None; continue
        mn = Vector(map(min, zip(*[v.co for v in me.vertices]))); mx = Vector(map(max, zip(*[v.co for v in me.vertices])))
        info[n] = [[round(a,2) for a in mn], [round(a,2) for a in mx]]
        col, row = i % 7, i // 7
        cx, cy = col*6.0, -row*6.0
        s = min(1.8, 4.2/max(mx-mn))
        c = (mn+mx)/2
        pp.put(sc, n, (cx - c.x*s, cy - c.y*s, -mn.z*s), 0, s)
        cu = bpy.data.curves.new("t", "FONT"); cu.body = n; cu.size = 0.42; cu.align_x = "CENTER"; cu.materials.append(black)
        t = bpy.data.objects.new("t", cu); t.location = (cx, cy-2.7, 0.05); sc.collection.objects.link(t)
    pp.setup_sky(sc, sky=(0.8,0.82,0.85), strength=0.9, sun=2.5)
    pp.shot(sc, "catalogo.jpg", (18, -15-34, 40), (18, -15, 0), lens=50, res=(1900,1500))
    return info
