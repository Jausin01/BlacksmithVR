"""One continuous arched footbridge per river crossing, and gapless rail trestles."""
import bpy, bmesh, math
from mathutils import Vector
import pp_lib as pp
import build_map as bm_map
import rails
import mesh_build as mb
import fix_rails

END_Z, RISE = 0.13, 0.55     # deck height at the banks and extra height at the middle
WIDTH, PLANK = 2.0, 0.6
POST_SPACING = 2.4

def pack_colours():
    """wood, dark wood and rope coordinates taken from the pack bridge"""
    me = pp.mesh("Bridge_03")
    deck = mb.palette_uv(me, lambda p: p.normal.z > 0.9 and abs(p.center.y) < 0.6)
    post = mb.palette_uv(me, lambda p: abs(p.center.y) > 1.0 and abs(p.normal.z) < 0.2 and p.center.x < 0.3)
    rope = mb.palette_uv(me, lambda p: p.center.z > 1.8 and 2.9 < p.center.x < 3.9)
    return deck, post, rope

def spans(sc):
    """(start, end) of each crossing, from the chains of pack bridge modules"""
    chains = {}
    for o in [o for o in sc.collection.all_objects if o.name.startswith("PP_Bridge")]:
        m = o.matrix_basis
        heading = round(m.to_euler().z, 3)
        chains.setdefault(heading, []).append(o)
    out = []
    for heading, objs in chains.items():
        d = Vector((math.cos(heading), math.sin(heading), 0))
        objs.sort(key=lambda o: o.matrix_basis.translation.dot(d))
        group = [objs[0]]
        def close():
            a, last = group[0].matrix_basis.translation, group[-1].matrix_basis
            out.append((Vector((a.x, a.y, 0)),
                        Vector((last.translation.x, last.translation.y, 0)) + d*8.3*last.to_scale().x, list(group)))
        for o in objs[1:]:
            prev = group[-1].matrix_basis
            expected = prev.translation + d*8.3*prev.to_scale().x
            if (o.matrix_basis.translation - expected).length > 1.0: close(); group.clear()
            group.append(o)
        close()
    return out

def footbridge(sc, index, a, b, colours):
    deck_uv, post_uv, rope_uv = colours
    length = (b-a).length; d = (b-a)/length
    side = Vector((-d.y, d.x, 0))
    top = lambda s: END_Z + RISE*math.sin(math.pi*min(1, max(0, s/length)))
    at = lambda s, z=0.0: (a + d*s + Vector((0, 0, top(s)+z)), side)
    deck, guard = bmesh.new(), bmesh.new()
    steps = max(2, int(length/0.5))
    run = [at(length*i/steps) for i in range(steps+1)]
    mb.sweep(deck, run, mb.rectangle(WIDTH-0.04, -0.16, -0.05), post_uv)       # solid underside
    count = round(length/PLANK); step = length/count
    for i in range(count):
        mb.sweep(deck, [at(i*step+0.012), at((i+1)*step-0.012)], mb.rectangle(WIDTH, -0.07, 0.0), deck_uv)
    for k in (-1, 1):
        mb.sweep(guard, run, mb.rectangle(0.18, -0.30, 0.05, k*(WIDTH/2+0.03)), post_uv)
    n = max(2, round(length/POST_SPACING))
    for i in range(n+1):
        s = length*i/n; end = i in (0, n)
        size, height = (0.28, 1.2) if end else (0.18, 1.0)
        bottom = -2.4 if (i % 2 == 0 and not end) else -top(s)-0.1
        for k in (-1, 1):
            c = a + d*s + side*k*(WIDTH/2+0.12)
            mb.sweep(guard, [(c - d*size/2, side), (c + d*size/2, side)],
                     mb.rectangle(size, top(s)+bottom, top(s)+height), post_uv)
            if i < n:                                                         # sagging rope
                rope = []
                for j in range(7):
                    t = j/6; u = s + length/n*t
                    rope.append((a + d*u + side*k*(WIDTH/2+0.12) +
                                 Vector((0, 0, top(u) + 0.9 - 0.2*4*t*(1-t))), side))
                mb.sweep(guard, rope, mb.rectangle(0.07, -0.035, 0.035), rope_uv)
    mb.new_object(sc, "Ponte_pe_piso_%d" % index, deck, pp.palette_mat())
    mb.new_object(sc, "Ponte_pe_guarda_%d" % index, guard, pp.palette_mat())

def trestle(sc, path, index, a, z, wood):
    b = bmesh.new(); steps = max(2, int((z-a)/0.5))
    run = []
    for i in range(steps+1):
        p, _, d = path.frame(a + (z-a)*i/steps)
        run.append(mb.frame(p, d))
    mb.sweep(b, run, mb.rectangle(2.5, -0.115, -0.015))
    for k in (-1, 1):
        mb.sweep(b, run, mb.rectangle(0.22, -0.36, -0.08, k*1.2))
        count = max(1, int((z-a)/3.2))
        for i in range(count+1):
            p, _, d = path.frame(a + 0.2 + (z-a-0.4)*i/count)
            c, side = mb.frame(p, d); flat = Vector((d.x, d.y, 0)).normalized()
            c = c + side*k*1.2
            mb.sweep(b, [(c - flat*0.14, side), (c + flat*0.14, side)], mb.rectangle(0.28, -2.45, -0.15))
    mb.new_object(sc, "Ponte_trilho_anel_leste_%d" % index, b, wood)

def wet_spans(path, depth):
    s, found, start = 0.0, [], None
    while s <= path.length:
        wet = rails.over_water(depth, path.point(s))
        if wet and start is None: start = s
        if not wet and start is not None: found.append((start-2.5, s+2.5)); start = None
        s += 0.5
    return found

def apply(sc):
    crossings = spans(sc); colours = pack_colours()
    for i, (a, b, modules) in enumerate(crossings):
        footbridge(sc, i, a, b, colours)
        for o in modules: mb.unlink(sc, o)
    for o in [o for o in sc.collection.all_objects if o.name.startswith("Ponte_trilho")]:
        mb.unlink(sc, o)
    depth = bm_map.depth_fn(bm_map.V["C"]); wood = bm_map.flat("F_madeira", (0.13,0.055,0.025))
    path = fix_rails.paths()["anel_leste"]
    rail_spans = wet_spans(path, depth)
    for i, (a, z) in enumerate(rail_spans): trestle(sc, path, i, a, z, wood)
    return {"footbridges": [[round(a.x,1), round(a.y,1), round(b.x,1), round(b.y,1), len(m)] for a, b, m in crossings],
            "rail_trestles": len(rail_spans)}
