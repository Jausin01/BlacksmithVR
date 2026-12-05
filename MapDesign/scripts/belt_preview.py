"""Renders tool-belt variants (player view and outside view) in a temporary scene.
Nothing in the map scene is changed and the .blend is not saved."""
import bpy, bmesh, os, math, sys
from mathutils import Vector, Matrix
import pp_lib as pp

OUT = os.path.join(pp.OUT, "renders", "belt")
CREATED = []          # datablocks to remove at the end


def V(p): return Vector(p)
def to_blender(p): return Vector((p[0], p[2], p[1]))        # player space: x right, y up, z forward


def look(forward, up):
    """Same basis as Unity's Quaternion.LookRotation."""
    f = V(forward).normalized(); r = V(up).cross(f).normalized(); u = f.cross(r)
    return Matrix((r, u, f)).transposed()


def material(name, rgb):
    m = bpy.data.materials.new("_bp_" + name); m.diffuse_color = (*rgb, 1.0); m.roughness = 0.85
    CREATED.append(("materials", m)); return m


def add(scene, name, verts, faces, mats, face_mats=None, uvs=None):
    me = bpy.data.meshes.new("_bp_" + name)
    me.from_pydata([to_blender(v) for v in verts], [], faces)
    for m in mats: me.materials.append(m)
    if face_mats:
        for poly, i in zip(me.polygons, face_mats): poly.material_index = i
    if uvs:
        layer = me.uv_layers.new()
        for loop, uv in zip(layer.data, uvs): loop.uv = uv
    ob = bpy.data.objects.new("_bp_" + name, me); scene.collection.objects.link(ob)
    CREATED.append(("meshes", me)); return ob


def tool_space(points, parts, length, grip_fraction, max_thickness, head_high=None, width_scale=1.0):
    """Port of ToolFactory.cs: +Z towards the head, -Y the striking side, origin at the grip."""
    lo = [min(p[i] for p in points) for i in range(3)]; hi = [max(p[i] for p in points) for i in range(3)]
    size = [hi[i] - lo[i] for i in range(3)]
    h = max(range(3), key=lambda i: size[i]); a, b = (h + 1) % 3, (h + 2) % 3
    def end(low):
        q = [p for p in points if (p[h] <= lo[h] + size[h] * 0.2 if low else p[h] >= hi[h] - size[h] * 0.2)]
        mn = [min(p[i] for p in q) for i in range(3)]; mx = [max(p[i] for p in q) for i in range(3)]
        return [mx[i] - mn[i] for i in range(3)], [(mx[i] + mn[i]) / 2 for i in range(3)]
    low, high = end(True), end(False)
    if head_high is None:
        head_high = max(high[0][a], high[0][b]) > max(low[0][a], low[0][b])
    head, butt = (high, low) if head_high else (low, high)
    along = V((0, 0, 0)); along[h] = 1 if head_high else -1
    side = a if head[0][a] > head[0][b] else b
    grip = V(butt[1]); grip[h] = (lo[h] if head_high else hi[h]) + along[h] * size[h] * grip_fraction
    strike = V((0, 0, 0)); strike[side] = 1 if head[1][side] >= grip[side] else -1
    scale = length / size[h]
    thick = max(butt[0][a], butt[0][b]) * scale
    slim = min(1.0, max_thickness / thick) if max_thickness else 1.0
    s = [scale * slim] * 3; s[h] = scale; s[side] = scale * max(slim, 0.8) * width_scale
    turn = look(along, -strike).inverted()
    return [turn @ V([(p[i] - grip[i]) * s[i] for i in range(3)]) for p in points]


def pack_tool(file, length, grip=0.2, thick=0.036, head_high=None, width=1.0):
    me = pp.mesh(file)
    pts = [V((-v.co.x, v.co.z, -v.co.y)) for v in me.vertices]        # as Unity imports it
    faces = [list(p.vertices) for p in me.polygons]
    uv = me.uv_layers.active
    uvs = [tuple(d.uv) for d in uv.data] if uv else None
    return dict(v=tool_space(pts, None, length, grip, thick, head_high, width), f=faces,
                mats=[pp.palette_mat()], face_mats=None, uvs=uvs)


def flashlight_tool():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(pp.ROOT, "Assets", "BlacksmithMap", "Models", "Flashlight.glb"))
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    colours = [material("body", (0.035, 0.035, 0.04)), material("lens", (1.0, 0.85, 0.35)),
               material("button", (0.45, 0.02, 0.03))]
    pts, faces, face_mats, lens = [], [], [], []
    for o in new:
        if o.type != "MESH": continue
        name = o.data.materials[0].name
        slot = 1 if "002" in name else 2 if "001" in name else 0
        base = len(pts)
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            pts.append(V((-w.x, w.z, -w.y)))
            if slot == 1: lens.append(pts[-1])
        for p in o.data.polygons:
            faces.append([base + i for i in p.vertices]); face_mats.append(slot)
    for o in new: bpy.data.objects.remove(o)
    size = [max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(3)]
    h = max(range(3), key=lambda i: size[i])
    mid = (max(p[h] for p in pts) + min(p[h] for p in pts)) / 2
    high = sum(p[h] for p in lens) / len(lens) > mid
    return dict(v=tool_space(pts, None, 0.2, 0.35, 0.04, high), f=faces, mats=colours, face_mats=face_mats, uvs=None)


def read_obj(path):
    v, f = [], []
    for line in open(path):
        k, *rest = line.split()
        if k == "v": v.append(V([float(x) for x in rest]))
        else: f.append([int(x) - 1 for x in rest])
    return v, f


def place(scene, name, tool, pos, rot, scale=1.0, ghost=None):
    verts = [V(pos) + rot @ (v * scale) for v in tool["v"]]
    if ghost:
        return add(scene, name, verts, tool["f"], [ghost])
    return add(scene, name, verts, tool["f"], tool["mats"], tool["face_mats"], tool["uvs"])


def capsule(scene, name, a, b, radius, mat):
    bm = bmesh.new(); a, b = V(a), V(b); d = b - a
    if d.length > 1e-4:
        m = Matrix.Translation((a + b) / 2) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        bmesh.ops.create_cone(bm, cap_ends=False, segments=14, radius1=radius, radius2=radius, depth=d.length, matrix=m)
    for p in (a, b):
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=radius, matrix=Matrix.Translation(p))
    bm.verts.ensure_lookup_table(); bm.verts.index_update()
    verts = [v.co.copy() for v in bm.verts]; faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free(); add(scene, name, verts, faces, [mat])


def box(scene, name, c, s, mat):
    x, y, z = c; a, b, d = s[0] / 2, s[1] / 2, s[2] / 2
    v = [(x + i * a, y + j * b, z + k * d) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    add(scene, name, [V(p) for p in v], f, [mat])


def environment(scene):
    box(scene, "dirt", (0, -0.05, 0), (5, 0.1, 5), material("dirt", (0.22, 0.13, 0.075)))
    box(scene, "grass", (0, -0.08, 0), (30, 0.1, 30), material("grass", (0.09, 0.22, 0.04)))
    wood = material("wood", (0.19, 0.09, 0.03)); iron = material("iron", (0.09, 0.09, 0.1))
    box(scene, "stump", (0.15, 0.3, 1.3), (0.45, 0.6, 0.4), wood)
    box(scene, "anvil_base", (0.15, 0.66, 1.3), (0.28, 0.12, 0.2), iron)
    box(scene, "anvil_top", (0.15, 0.78, 1.3), (0.55, 0.12, 0.22), iron)
    box(scene, "table", (-1.2, 0.85, 1.6), (1.2, 0.08, 0.6), wood)
    for x in (-1.74, -0.66):
        box(scene, "leg%d" % int(x * 100), (x, 0.42, 1.6), (0.08, 0.82, 0.5), wood)


def mannequin(scene):
    skin = material("man", (0.42, 0.44, 0.48))
    capsule(scene, "torso", (0, 1.05, -0.02), (0, 1.35, -0.01), 0.125, skin)
    capsule(scene, "hips", (-0.07, 0.95, -0.01), (0.07, 0.95, -0.01), 0.11, skin)
    capsule(scene, "shoulders", (-0.17, 1.40, -0.01), (0.17, 1.40, -0.01), 0.065, skin)
    capsule(scene, "neck", (0, 1.43, 0), (0, 1.52, 0.01), 0.045, skin)
    capsule(scene, "head", (0, 1.60, 0.0), (0, 1.64, 0.0), 0.095, skin)
    for s in (-1, 1):
        capsule(scene, "leg%d" % s, (s * 0.09, 0.92, 0), (s * 0.11, 0.07, 0), 0.065, skin)
        capsule(scene, "arm%d" % s, (s * 0.22, 1.40, 0), (s * 0.31, 1.15, 0.0), 0.045, skin)
        capsule(scene, "fore%d" % s, (s * 0.31, 1.15, 0.0), (s * 0.36, 1.02, 0.24), 0.038, skin)


# Where each tool is (grip position and orientation) for a player with eyes at 1.62 m.
def slots():
    up = lambda: look((0, 1, 0), (0, 0, 1))
    return {
        "hammer":     ((0.22, 0.76, 0.03), up()),
        "tongs":      ((-0.22, 0.80, 0.03), look((0, 1, 0), (1, 0, 0))),
        "pickaxe":    ((0.19, 1.50, -0.15), look((-0.25, -1, 0), (0, 0, 1))),
        "axe":        ((-0.19, 1.50, -0.15), look((0.25, -1, 0), (0, 0, 1))),
        "flashlight": ((-0.12, 1.27, 0.13), up()),
    }


NECK = V((0, 1.52, 0.0))
VIEWS = {   # pitch down, yaw right (degrees)
    "fwd": (8, 0), "down": (62, 0), "reach": (55, 28),
}


def camera(scene, view):
    cam = bpy.data.cameras.new("_bp_cam"); ob = bpy.data.objects.new("_bp_cam", cam)
    scene.collection.objects.link(ob); CREATED.append(("cameras", cam))
    if view in VIEWS:
        pitch, yaw = map(math.radians, VIEWS[view])
        rot = Matrix.Rotation(yaw, 3, "Y") @ Matrix.Rotation(pitch, 3, "X")
        eye = NECK + rot @ V((0, 0.10, 0.08)); forward = rot @ V((0, 0, 1))
        cam.angle = math.radians(100); cam.clip_start = 0.03
    else:
        eye = V((1.35, 1.65, 1.75)) if view == "front" else V((1.05, 1.80, -1.85))
        forward = V((0, 1.0, 0)) - eye
        cam.angle = math.radians(40)
    ob.location = to_blender(eye)
    ob.rotation_euler = to_blender(forward).to_track_quat("-Z", "Y").to_euler()
    scene.camera = ob


def render(name, view, tools, hands, solid, ghost_list, ghost_mat):
    """solid / ghost_list: [(tool name, position, rotation, scale)]"""
    def build(with_ghosts):
        scene = bpy.data.scenes.new("_bp_scene")
        bpy.context.window.scene = scene
        environment(scene)
        if view in ("front", "back"): mannequin(scene)
        for i, (t, pos, rot, k) in enumerate(solid):
            place(scene, "s%d" % i, tools[t], pos, rot, k)
        for i, (h, pos, rot) in enumerate(hands.get(view, [])):
            place(scene, "h%d" % i, tools[h], pos, rot)
        if with_ghosts:
            for i, (t, pos, rot, k) in enumerate(ghost_list):
                place(scene, "g%d" % i, tools[t], pos, rot, k, ghost_mat)
        camera(scene, view)
        world = bpy.data.worlds.new("_bp_world"); world.color = (0.36, 0.55, 0.8); scene.world = world
        CREATED.append(("worlds", world))
        scene.render.engine = "BLENDER_WORKBENCH"
        sh = scene.display.shading
        sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.background_type = "WORLD"
        sh.show_cavity = True; sh.show_object_outline = False
        scene.view_settings.view_transform = "Standard"
        scene.render.resolution_x, scene.render.resolution_y = (800, 720)
        return scene

    for suffix, with_ghosts in (("", False), ("_g", True)):
        if with_ghosts and not ghost_list: continue
        scene = build(with_ghosts)
        scene.render.filepath = os.path.join(OUT, "%s_%s%s.png" % (name, view, suffix))
        bpy.ops.render.render(write_still=True)
        for ob in list(scene.collection.objects): bpy.data.objects.remove(ob)
        bpy.data.scenes.remove(scene)


def run():
    original = bpy.context.window.scene
    for f in os.listdir(OUT):
        if f[:2] in ("A_", "B_", "C_"): os.remove(os.path.join(OUT, f)) if False else None
    tools = {
        "hammer": pack_tool("PP_Hammer_New_01_Iron.fbx", 0.4),
        "pickaxe": pack_tool("PP_Pickaxe_New_06_Iron.fbx", 0.62),
        "axe": pack_tool("PP_Axe_New_01_Iron.fbx", 0.6),
        "tongs": pack_tool("PP_Forging_Tongs_02.fbx", 0.55, 0.42, 0, True, 0.65),
        "flashlight": flashlight_tool(),
    }
    glove = material("glove", (0.07, 0.06, 0.055))
    for side in "LR":
        for pose in ("open", "hold"):
            v, f = read_obj(os.path.join(OUT, "hand_%s_%s.obj" % (side, pose)))
            tools[side + pose] = dict(v=v, f=f, mats=[glove], face_mats=None, uvs=None)
    ghost = material("ghost", (0.30, 0.85, 1.0))

    S = slots()
    rest = Matrix.Identity(3)
    tilt = Matrix.Rotation(math.radians(55), 3, "X")
    idle = [("Lopen", (-0.20, 1.18, 0.42), tilt.inverted()), ("Ropen", (0.20, 1.18, 0.42), tilt.inverted())]
    reaching = [("Ropen", (0.27, 0.93, 0.07), rest), ("Lopen", (-0.24, 1.10, 0.36), tilt.inverted())]
    away = [("Lopen", (-0.36, 1.02, 0.26), rest), ("Ropen", (0.27, 0.93, 0.07), rest)]
    hands = {"fwd": idle, "down": idle, "reach": reaching, "front": away, "back": away}

    def full(names, scale=1.0):
        return [(n, S[n][0], S[n][1], scale) for n in names]

    def compact(names):
        """Smaller copies hugging the body."""
        out = []
        for n in names:
            pos, rot = S[n]
            length = {"hammer": 0.32, "tongs": 0.23, "pickaxe": 0.48, "axe": 0.48, "flashlight": 0.13}[n]
            k = 0.6
            centre = V(pos) + rot @ V((0, 0, length * 0.5))
            out.append((n, centre - rot @ V((0, 0, length * 0.5 * k)), rot, k))
        return out

    every = list(S)
    others = [n for n in every if n != "hammer"]
    for view in ("fwd", "down", "reach", "front", "back"):
        outside = view in ("front", "back")
        # A: nothing is drawn until a hand reaches a slot.
        render("A", view, tools, hands, [], full(every) if outside else full(["hammer"]) if view == "reach" else [], ghost)
        # B: faint tools when looking down, the one under the hand turns solid.
        solid = full(["hammer"]) if view == "reach" or outside else []
        faint = full(others) if view == "reach" or outside else full(every) if view == "down" else []
        render("B", view, tools, hands, solid, faint, ghost)
        # C: small solid tools always there, full size under the hand.
        solid = compact(others) + full(["hammer"]) if view == "reach" else compact(every)
        render("C", view, tools, hands, solid, [], ghost)

    bpy.context.window.scene = original
    for kind, block in CREATED:
        try: getattr(bpy.data, kind).remove(block)
        except Exception: pass
    CREATED.clear()
    return sorted(f for f in os.listdir(OUT) if f.endswith(".png"))
