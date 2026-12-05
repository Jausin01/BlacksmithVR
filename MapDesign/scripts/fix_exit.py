"""Extends the fence of the map exit from one mountain to the other and records its blocker."""
import math
import mesh_build as mb

WEST_END, EAST_END = -49.6, 37.6      # both ends sit inside the mountains
PIECE_STEP = 1.35

def apply(sc):
    fence = sorted((o for o in sc.collection.all_objects
                    if o.type == "MESH" and "Log_Fence" in o.data.name and o.matrix_basis.translation.y > 60),
                   key=lambda o: o.matrix_basis.translation.x)
    added = 0
    for end, step, limit in ((fence[0], -PIECE_STEP, WEST_END), (fence[-1], PIECE_STEP, EAST_END)):
        x = end.location.x + step
        while (x - limit)*step < 0:
            copy = end.copy(); copy.location.x = x; sc.collection.objects.link(copy)
            x += step; added += 1
    y = fence[0].location.y
    # [centre x, centre y, heading, width], same layout as the gem room gate
    sc["boundaries"] = [[(WEST_END+EAST_END)/2, y, 0.0, EAST_END-WEST_END]]
    return {"fence_pieces_added": added}
