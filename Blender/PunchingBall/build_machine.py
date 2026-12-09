"""Detailed punch cabinet for the fairground booth.

Authored in Unity metres (Y up, front toward -Z). Blender stores Z up, and the
FBX export bakes that axis change so the mesh lands on the PunchMachine root
without a rotation.

The impact pad hangs from Unity at HANG. PunchPadFactory uses that same point.
The pad mesh is a second FBX so it can swing from the hang. Match text and the
start cap stay in Unity.

Target look: Blender/PunchingBall/reference (navy cabinet, cyan neon strips, grilles,
rivets, scoreboard, hydraulic arm, tyre-wrapped orb). Every piece is built straight in
world space from vertex data. Never call transform_apply(scale=True) here: in Blender 5.2
it also bakes the location and the beams fly out of the cabinet.
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.abspath(os.path.join(ROOT, "..", "shared")))
import zfix  # noqa: E402

ZFIGHT_EPS = 0.002  # metres: coplanar faces of different materials are pulled apart by this much
PROJECT = os.path.abspath(os.path.join(ROOT, "..", ".."))
BLEND_PATH = os.path.join(ROOT, "Machine.blend")
FBX_PATH = os.path.join(
    PROJECT, "Assets", "_Project", "Resources", "Models", "PunchingBall", "Machine.fbx"
)
PAD_PATH = os.path.join(
    PROJECT, "Assets", "_Project", "Resources", "Models", "PunchingBall", "Pad.fbx"
)
UPPER_PATH = os.path.join(os.path.dirname(FBX_PATH), "ArmUpper.fbx")
FORE_PATH = os.path.join(os.path.dirname(FBX_PATH), "ArmFore.fbx")
HEAD_PATH = os.path.join(os.path.dirname(FBX_PATH), "ArmHead.fbx")
PREVIEW_PATH = os.path.join(ROOT, "preview.png")

# Same family as HudSignPanel: navy body, blue-violet fill, cyan frame.
BODY = (0.05, 0.08, 0.18, 1.0)
PLINTH = (0.03, 0.045, 0.09, 1.0)
SCREEN = (0.10, 0.07, 0.32, 1.0)
FRAME = (0.35, 0.86, 1.0, 1.0)
HARDWARE = (0.10, 0.10, 0.12, 1.0)
WARN = (0.93, 0.74, 0.12, 1.0)

# Top of the impact pad. Keep this in sync with PunchPadFactory.HangPoint.
HANG = (0.08, 1.74, -1.10)

# Arm rig. Keep these in sync with PunchArmView / PunchPadFactory.
# The arm hangs from a housing on the middle of the header front. The meshes are authored in the
# EXTENDED pose: upper link straight out to the front (-Z), forearm almost vertical, pad LOWERED
# (at HANG, the hitting position, well away from the cabinet). Idle the arm is stowed: yawed 90
# degrees about the vertical axis through the shoulder (elbow out to +X), folded, with the pad raised
# right under the shoulder. START: swing round to the front while the pad moves out, then lower it.
# The end plays it backwards.
SHOULDER_PIVOT = (0.12, 2.40, -0.66)
ELBOW_REST = (0.12, 2.36, -1.08)
WRIST_REST = (HANG[0] + 0.04, HANG[1] + 0.06, HANG[2])
# Wrist when raised (idle). HANG raised = WRIST_RAISED - (0.04, 0.06, 0).
WRIST_RAISED = (0.12, 2.10, -1.10)

# Pad radius pieces. Tread outer radius * 2 = 0.44 = PunchPadFactory.PadWidth.
PAD_BALL = 0.18
PAD_TREAD_R = 0.17
PAD_CENTER_Y = -0.24


def unity_to_blender(x, y, z):
    # Unity imports this FBX with X mirrored (Blender +X lands on Unity -X), so X is negated here.
    # Unity = (-bx, bz, -by).
    return (-x, -z, y)


def U(x, y, z):
    return Vector(unity_to_blender(x, y, z))


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (
        bpy.data.meshes,
        bpy.data.curves,
        bpy.data.materials,
        bpy.data.lights,
        bpy.data.cameras,
    ):
        for item in list(block):
            block.remove(item)


def make_material(name, color, roughness, metallic=0.0, emission=0.0):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    material.diffuse_color = color
    principled = material.node_tree.nodes.get("Principled BSDF")
    if principled is not None:
        principled.inputs["Base Color"].default_value = color
        principled.inputs["Roughness"].default_value = roughness
        principled.inputs["Metallic"].default_value = metallic
        if emission > 0.0:
            principled.inputs["Emission Color"].default_value = color
            principled.inputs["Emission Strength"].default_value = emission
    return material


# --------------------------------------------------------------------------- mesh helpers

BOX_FACES = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (0, 4, 7, 3), (1, 2, 6, 5)]
PRISM_FACES = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]


def new_object(name, verts, faces, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    mesh.update()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    if material is not None:
        mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def box_span(name, x0, x1, y0, y1, z0, z1, material):
    """Box from corner to corner in Unity metres. Pieces that share a number share that face."""
    xa, xb = min(x0, x1), max(x0, x1)
    ya, yb = min(y0, y1), max(y0, y1)
    za, zb = min(z0, z1), max(z0, z1)
    bx0, bx1 = -xb, -xa
    by0, by1 = -zb, -za
    bz0, bz1 = ya, yb
    verts = [
        (bx0, by0, bz0), (bx1, by0, bz0), (bx1, by1, bz0), (bx0, by1, bz0),
        (bx0, by0, bz1), (bx1, by0, bz1), (bx1, by1, bz1), (bx0, by1, bz1),
    ]
    return new_object(name, verts, BOX_FACES, material)


def axis_frame(axis, hint=None):
    axis = Vector(axis).normalized()
    if hint is None:
        hint = Vector((0.0, 0.0, 1.0)) if abs(axis.z) < 0.9 else Vector((1.0, 0.0, 0.0))
    u = axis.cross(hint)
    if u.length < 1e-6:
        u = axis.cross(Vector((1.0, 0.0, 0.0)) if abs(axis.x) < 0.9 else Vector((0.0, 1.0, 0.0)))
    u.normalize()
    v = axis.cross(u).normalized()
    return axis, u, v


def oriented_box(name, start, end, width_u, width_v, material, hint=None):
    """Box whose long axis runs from start to end (Unity metres). Built directly in world space."""
    a = U(*start)
    b = U(*end)
    axis, u, v = axis_frame(b - a, hint)
    verts = []
    for point in (a, b):
        for su, sv in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            verts.append(point + u * (su * width_u * 0.5) + v * (sv * width_v * 0.5))
    return new_object(name, verts, PRISM_FACES, material)


def add_beam(name, start, end, thickness, material):
    return oriented_box(name, start, end, thickness, thickness, material)


def tube(name, start, end, radius, material, sides=8, extend=0.0):
    """Cylinder from start to end (Unity metres)."""
    a = U(*start)
    b = U(*end)
    axis, u, v = axis_frame(b - a)
    a = a - axis * extend
    b = b + axis * extend
    verts = []
    for point in (a, b):
        for index in range(sides):
            angle = 2.0 * math.pi * index / sides
            verts.append(point + (u * math.cos(angle) + v * math.sin(angle)) * radius)
    faces = []
    for index in range(sides):
        nxt = (index + 1) % sides
        faces.append((index, nxt, sides + nxt, sides + index))
    faces.append(tuple(range(sides)))
    faces.append(tuple(range(2 * sides - 1, sides - 1, -1)))
    return new_object(name, verts, faces, material)


def cyl_z(name, x, y, z0, z1, radius, material, sides=8):
    return tube(name, (x, y, z0), (x, y, z1), radius, material, sides)


def torus(name, center, axis_unity, major, axial, radial, material, major_segments=16, minor_segments=6):
    """Ring around an axis. axial/radial are the two minor radii."""
    c = U(*center)
    n, u, v = axis_frame(Vector(unity_to_blender(*axis_unity)))
    verts = []
    for i in range(major_segments):
        theta = 2.0 * math.pi * i / major_segments
        direction = u * math.cos(theta) + v * math.sin(theta)
        for j in range(minor_segments):
            phi = 2.0 * math.pi * j / minor_segments
            verts.append(c + direction * (major + radial * math.cos(phi)) + n * (axial * math.sin(phi)))
    faces = []
    for i in range(major_segments):
        i2 = (i + 1) % major_segments
        for j in range(minor_segments):
            j2 = (j + 1) % minor_segments
            faces.append((
                i * minor_segments + j,
                i * minor_segments + j2,
                i2 * minor_segments + j2,
                i2 * minor_segments + j,
            ))
    return new_object(name, verts, faces, material)


def uv_sphere(name, center, radius, material, segments=24, rings=12):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(
        bm, u_segments=segments, v_segments=rings, radius=radius,
        matrix=Matrix.Translation(U(*center)),
    )
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def prism_2d(name, points, z_front, z_back, material):
    """Flat polygon (Unity x, y) extruded between two z values."""
    count = len(points)
    verts = [U(x, y, z_front) for x, y in points] + [U(x, y, z_back) for x, y in points]
    faces = []
    for index in range(count):
        nxt = (index + 1) % count
        faces.append((index, nxt, count + nxt, count + index))
    faces.append(tuple(range(count)))
    faces.append(tuple(range(2 * count - 1, count - 1, -1)))
    return new_object(name, verts, faces, material)


def add_text(name, body, center, size, material, extrude=0.003):
    """Flat lettering readable from the player (toward -Z). center.z is the surface it sits on."""
    curve = bpy.data.curves.new(name, "FONT")
    curve.body = body
    curve.size = size
    curve.extrude = extrude
    curve.resolution_u = 2
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    obj.location = U(center[0], center[1], center[2] - extrude)
    # Reads correctly from the player side (Blender +Y), where Unity's +X is Blender's -X.
    obj.rotation_euler = (math.radians(90), 0.0, math.radians(180))
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.materials.append(material)
    return obj


def front_strip(name, x0, x1, y0, y1, face_z, material, depth=0.012, embed=0.004):
    """Cyan bar stuck into a front face. face_z is the host surface; the player is toward -Z."""
    return box_span(name, x0, x1, y0, y1, face_z - (depth - embed), face_z + embed, material)


def boolean_op(target, tool, operation):
    bpy.ops.object.select_all(action="DESELECT")
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    modifier = target.modifiers.new("Bool", "BOOLEAN")
    modifier.operation = operation
    modifier.object = tool
    modifier.solver = "EXACT"
    bpy.ops.object.modifier_apply(modifier="Bool")
    mesh = tool.data
    bpy.data.objects.remove(tool, do_unlink=True)
    if mesh.users == 0:
        bpy.data.meshes.remove(mesh)
    return target


def fuse(name, pieces):
    host = pieces[0]
    for piece in pieces[1:]:
        boolean_op(host, piece, "UNION")
    host.name = name
    bpy.ops.object.select_all(action="DESELECT")
    host.select_set(True)
    bpy.context.view_layer.objects.active = host
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0004)
    bpy.ops.mesh.dissolve_limited(angle_limit=math.radians(2))
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_flat()
    return host


def frame_on_face(material, x0, x1, y0, y1, face_z, tag, bar=0.022, depth=None):
    """Closed bezel. Corners overlap so the rectangle has no gaps, and the bar bites the face."""
    d = bar if depth is None else depth
    return [
        front_strip(tag + "Top", x0 - bar, x1 + bar, y1 - bar * 0.35, y1 + bar * 0.65, face_z, material, depth=d),
        front_strip(tag + "Bottom", x0 - bar, x1 + bar, y0 - bar * 0.65, y0 + bar * 0.35, face_z, material, depth=d),
        front_strip(tag + "Left", x0 - bar * 0.65, x0 + bar * 0.35, y0, y1, face_z, material, depth=d),
        front_strip(tag + "Right", x1 - bar * 0.35, x1 + bar * 0.65, y0, y1, face_z, material, depth=d),
    ]


def rivet(name, x, y, face_z, material, radius=0.011, height=0.009):
    return tube(name, (x, y, face_z + 0.003), (x, y, face_z - height), radius, material, sides=6)


def rivet_corners(tag, x0, x1, y0, y1, face_z, material):
    return [
        rivet(tag + "A", x0, y0, face_z, material),
        rivet(tag + "B", x1, y0, face_z, material),
        rivet(tag + "C", x0, y1, face_z, material),
        rivet(tag + "D", x1, y1, face_z, material),
    ]


def cable(name, points, radius, material):
    """Chain of short tubes. Each segment pokes a little past its ends so the bends stay closed."""
    return [
        tube("%s%d" % (name, index), points[index], points[index + 1], radius, material, sides=6, extend=radius * 0.7)
        for index in range(len(points) - 1)
    ]


def lerp3(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


def piston(name, start, end, offset, barrel_end, barrel_r, rod_r, barrel_mat, rod_mat):
    """Hydraulic ram running parallel to a link: fat barrel, thin rod, clevis at each end."""
    a = tuple(start[i] + offset[i] for i in range(3))
    b = tuple(end[i] + offset[i] for i in range(3))
    mid = lerp3(a, b, barrel_end)
    parts = [
        tube(name + "Barrel", a, mid, barrel_r, barrel_mat, sides=8),
        tube(name + "Rod", mid, b, rod_r, rod_mat, sides=6),
        tube(name + "Collar", lerp3(a, b, barrel_end - 0.04), lerp3(a, b, barrel_end + 0.02), barrel_r * 1.35, rod_mat, sides=8),
        oriented_box(name + "LugA", lerp3(a, b, -0.02), lerp3(a, b, 0.04), barrel_r * 2.4, barrel_r * 2.4, barrel_mat),
        oriented_box(name + "LugB", lerp3(a, b, 0.96), lerp3(a, b, 1.02), rod_r * 3.2, rod_r * 3.2, barrel_mat),
    ]
    return parts


# --------------------------------------------------------------------------- cabinet

def build(body, plinth, screen, frame, hardware, warn):
    """Recessed screen, cheeks and header in front of it, arm hanging from a housing on the middle of the header."""
    face = -0.04
    glass = (-0.30, 0.34, 1.16, 2.02)
    left_ped = (-0.62, -0.14, 0.16, 0.88, -0.76, -0.18)
    right_ped = (0.06, 0.56, 0.16, 0.98, -0.70, -0.14)
    housing = (-0.18, 0.34, 2.16, 2.58, -0.62, -0.16)
    elbow = ELBOW_REST
    wrist = (HANG[0] + 0.04, HANG[1] + 0.06, HANG[2])
    lpz = left_ped[4]
    rpz = right_ped[4]

    shell = fuse("Body", [
        box_span("Cabinet", -0.58, 0.52, 0.18, 2.18, face, 0.62, body),
        box_span("LeftCheek", -0.84, -0.52, 0.18, 2.18, -0.24, 0.40, body),
        box_span("RightCheek", 0.46, 0.80, 0.18, 2.18, -0.22, 0.40, body),
        box_span("Header", -0.90, 0.84, 2.12, 2.74, -0.50, 0.66, body),
        box_span("LeftPedestal", *left_ped, body),
        box_span("RightPedestal", *right_ped, body),
        box_span("ArmHousing", *housing, body),
    ])
    boolean_op(shell, box_span(
        "ScreenCut", glass[0] - 0.02, glass[1] + 0.02, glass[2] - 0.02, glass[3] + 0.02,
        face - 0.04, 0.08, body,
    ), "DIFFERENCE")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")

    # The arm moves in Unity, so it ships as separate meshes with their pivot at the joint:
    # upper link (pivot SHOULDER_PIVOT), forearm (pivot ELBOW), wrist head (pivot HANG).
    parts = [shell]
    upper_parts = []
    fore_parts = []
    head_parts = []
    add = parts.append

    def extend(items):
        parts.extend(items)

    # ---- base: dark plinth step, neon kick strips, corner guards, seams
    add(box_span("Base", -0.98, 0.90, 0.0, 0.22, -0.86, 0.70, plinth))
    add(front_strip("KickStrip", -0.98, 0.90, 0.05, 0.10, -0.86, frame, depth=0.016))
    add(box_span("KickLeft", -0.994, -0.976, 0.05, 0.10, -0.80, 0.62, frame))
    add(box_span("KickRight", 0.896, 0.914, 0.05, 0.10, -0.80, 0.62, frame))
    for sx, x0, x1 in (("L", -1.0, -0.90), ("R", 0.82, 0.92)):
        for sz, z0, z1 in (("F", -0.89, -0.79), ("B", 0.63, 0.73)):
            add(box_span("Guard" + sx + sz, x0, x1, 0.0, 0.24, z0, z1, hardware))
    for index, x in enumerate((-0.72, -0.30, 0.30, 0.72)):
        add(front_strip("BaseSeam%d" % index, x - 0.005, x + 0.005, 0.11, 0.20, -0.86, body, depth=0.008))
    extend(rivet_corners("BaseRiv", -0.88, 0.80, 0.14, 0.18, -0.86, hardware))

    # ---- screen glass, bezel, inner border, corner brackets, impact meters
    add(box_span("Glass", glass[0], glass[1], glass[2], glass[3], 0.01, 0.02, screen))
    extend(frame_on_face(
        frame, glass[0] - 0.02, glass[1] + 0.02, glass[2] - 0.02, glass[3] + 0.02, face, "Screen", bar=0.02,
    ))
    extend(frame_on_face(
        frame, glass[0] + 0.02, glass[1] - 0.02, glass[2] + 0.02, glass[3] - 0.02, 0.012, "ScreenInner",
        bar=0.008, depth=0.014,
    ))
    for index, (cx, cy) in enumerate((
        (glass[0] + 0.02, glass[2] + 0.02), (glass[1] - 0.02, glass[2] + 0.02),
        (glass[0] + 0.02, glass[3] - 0.02), (glass[1] - 0.02, glass[3] - 0.02),
    )):
        add(box_span("ScreenCorner%d" % index, cx - 0.026, cx + 0.026, cy - 0.026, cy + 0.026, 0.0, 0.012, hardware))
    add(box_span("ScreenTitle", glass[0] + 0.06, glass[1] - 0.06, 1.90, 1.906, 0.0, 0.012, frame))
    meter_x0, meter_x1 = -0.20, 0.06
    for index, (y0, reach, fill) in enumerate(((1.325, 0.26, frame), (1.28, 0.17, warn), (1.235, 0.10, frame))):
        add(box_span("MeterTrack%d" % index, meter_x0, meter_x1, y0, y0 + 0.034, 0.004, 0.012, plinth))
        add(box_span("Meter%d" % index, meter_x0 + 0.004, meter_x0 + 0.004 + reach, y0 + 0.006, y0 + 0.028, 0.0, 0.006, fill))
        add(add_text("MeterNo%d" % index, str(index + 1), (-0.245, y0 + 0.017, 0.004), 0.034, frame))
    add(add_text("ImpactZone", "IMPACT ZONE", (-0.07, 1.205, 0.004), 0.030, warn))

    # ---- tier lamp column beside the screen: lit from the bottom up
    lamp_x0, lamp_x1 = -0.50, -0.37
    add(box_span("TierHousing", lamp_x0, lamp_x1, 1.14, 2.07, face - 0.012, face, plinth))
    extend(frame_on_face(frame, lamp_x0, lamp_x1, 1.14, 2.07, face - 0.012, "TierFrame", bar=0.008))
    for index in range(9):
        y0 = 1.17 + index * 0.098
        lamp = frame if index < 6 else (screen if index < 8 else warn)
        add(box_span("Tier%d" % index, lamp_x0 + 0.03, lamp_x1 - 0.03, y0, y0 + 0.07, face - 0.024, face - 0.012, lamp))

    # ---- forward left cheek: ranking board with twelve tier blocks
    rank_face = -0.254
    add(box_span("Rank", -0.78, -0.56, 0.86, 2.08, rank_face, -0.236, screen))
    extend(frame_on_face(frame, -0.78, -0.56, 0.86, 2.08, rank_face, "Rank", bar=0.016))
    add(add_text("RankTitle", "RANK", (-0.67, 2.015, rank_face - 0.002), 0.044, frame))
    add(box_span("RankRule", -0.76, -0.58, 1.955, 1.961, rank_face - 0.006, rank_face, frame))
    for row in range(12):
        rank = 12 - row
        y0 = 0.90 + row * 0.083
        fill = warn if rank == 1 else frame
        add(box_span("RankNo%d" % rank, -0.76, -0.705, y0, y0 + 0.065, rank_face - 0.006, rank_face, plinth))
        add(box_span("RankSlot%d" % rank, -0.695, -0.585, y0, y0 + 0.065, rank_face - 0.006, rank_face, plinth))
        reach = 0.102 * (0.30 + 0.70 * (rank_to_fill(rank)))
        add(box_span("RankFill%d" % rank, -0.691, -0.691 + reach, y0 + 0.008, y0 + 0.057, rank_face - 0.012, rank_face - 0.006, fill))
        add(add_text("RankLabel%d" % rank, str(rank), (-0.7325, y0 + 0.0325, rank_face - 0.006), 0.034, frame))
    extend(rivet_corners("RankRiv", -0.805, -0.535, 0.835, 2.105, rank_face, hardware))

    # cheek warning triangle, panel seams, side grooves
    add(prism_2d("WarnTriCheek", [(-0.81, 0.62), (-0.65, 0.62), (-0.73, 0.78)], -0.246, -0.238, warn))
    add(box_span("WarnTriBar", -0.735, -0.725, 0.665, 0.720, -0.251, -0.246, plinth))
    add(box_span("WarnTriDot", -0.735, -0.725, 0.634, 0.646, -0.251, -0.246, plinth))
    for index, y in enumerate((0.34, 0.48)):
        add(box_span("LSeam%d" % index, -0.84, -0.52, y, y + 0.008, -0.246, -0.24, plinth))
    for index, y in enumerate((0.60, 1.00, 1.60, 2.00)):
        add(box_span("LSide%d" % index, -0.846, -0.84, y, y + 0.01, -0.20, 0.36, plinth))
        add(box_span("RSide%d" % index, 0.80, 0.806, y, y + 0.01, -0.18, 0.36, plinth))

    # ---- right cheek: vent slats, warning plate, seams, rivets
    extend(frame_on_face(frame, 0.54, 0.76, 1.20, 1.56, -0.22, "RVent", bar=0.01))
    add(box_span("RVentBack", 0.54, 0.76, 1.20, 1.56, -0.226, -0.22, plinth))
    for index in range(6):
        y0 = 1.23 + index * 0.054
        add(box_span("RVentSlat%d" % index, 0.56, 0.74, y0, y0 + 0.024, -0.236, -0.226, body))
    add(prism_2d("WarnTriRight", [(0.55, 1.68), (0.73, 1.68), (0.64, 1.86)], -0.228, -0.22, warn))
    add(box_span("WarnRBar", 0.635, 0.645, 1.725, 1.785, -0.233, -0.228, plinth))
    add(box_span("WarnRDot", 0.635, 0.645, 1.693, 1.706, -0.233, -0.228, plinth))
    for index, y in enumerate((1.12, 1.64 + 0.30)):
        add(box_span("RSeam%d" % index, 0.46, 0.80, y, y + 0.008, -0.228, -0.22, plinth))
    extend(rivet_corners("RightRiv", 0.50, 0.77, 1.14, 2.08, -0.22, hardware))

    # ---- header: lip, framed vent block, LED bar with label, mini vents, rivets
    add(box_span("HeaderLip", -0.90, 0.84, 2.12, 2.15, -0.53, -0.50, hardware))
    # left: score lamp. Middle: the arm housing (it sticks out in front). Right: framed vents.
    add(box_span("VentBack", 0.42, 0.80, 2.19, 2.52, -0.512, -0.50, plinth))
    extend(frame_on_face(frame, 0.42, 0.80, 2.19, 2.52, -0.50, "Vents", bar=0.012))
    for index in range(6):
        y0 = 2.215 + index * 0.05
        add(box_span("HeaderVent%d" % index, 0.46, 0.76, y0, y0 + 0.03, -0.524, -0.512, body))
    add(box_span("ScoreLamp", -0.86, -0.24, 2.19, 2.42, -0.512, -0.50, screen))
    extend(frame_on_face(frame, -0.86, -0.24, 2.19, 2.42, -0.50, "HighScore", bar=0.012))
    for index in range(10):
        x0 = -0.83 + index * 0.0585
        add(box_span("Led%d" % index, x0, x0 + 0.042, 2.235, 2.375, -0.526, -0.512, frame if index < 7 else plinth))
    add(add_text("HighScoreLabel", "HIGH-SCORE", (-0.55, 2.468, -0.50), 0.052, frame))
    add(front_strip("HeaderStrip", -0.84, 0.78, 2.60, 2.68, -0.50, frame, depth=0.016))
    add(box_span("LeftCorner", -0.856, -0.828, 0.22, 2.70, -0.24, 0.08, frame))
    add(box_span("RightCorner", 0.788, 0.816, 0.22, 2.18, -0.22, 0.08, frame))
    for index in range(6):
        add(rivet("HeaderRiv%d" % index, -0.80 + index * 0.31, 2.71, -0.50, hardware))

    # ---- left pedestal: START boss and ring, coin, card reader, status lamps, harness
    add(box_span("LeftLip", -0.64, -0.12, 0.88, 0.905, -0.78, -0.40, hardware))
    extend(frame_on_face(frame, -0.59, -0.17, 0.28, 0.82, lpz, "LeftPad", bar=0.016))
    add(cyl_z("StartCollar", -0.38, 0.68, -0.81, -0.755, 0.095, hardware, sides=12))
    add(torus("StartRing", (-0.38, 0.68, -0.775), (0.0, 0.0, 1.0), 0.112, 0.008, 0.008, frame, 20, 6))
    add(box_span("WarnPed", -0.575, -0.51, 0.70, 0.78, lpz - 0.008, lpz, warn))
    add(box_span("WarnPedBar", -0.547, -0.538, 0.715, 0.752, lpz - 0.012, lpz - 0.008, plinth))
    add(box_span("WarnPedDot", -0.547, -0.538, 0.70, 0.708, lpz - 0.012, lpz - 0.008, plinth))
    # coin slot
    add(box_span("CoinBack", -0.25, -0.19, 0.60, 0.78, lpz - 0.008, lpz, plinth))
    extend(frame_on_face(frame, -0.25, -0.19, 0.60, 0.78, lpz - 0.008, "Coin", bar=0.007, depth=0.010))
    add(box_span("CoinSlot", -0.226, -0.214, 0.64, 0.74, lpz - 0.018, lpz - 0.008, hardware))
    # card reader
    add(box_span("ReaderBack", -0.54, -0.22, 0.32, 0.54, lpz - 0.008, lpz, plinth))
    extend(frame_on_face(frame, -0.54, -0.22, 0.32, 0.54, lpz - 0.008, "ReaderFrame", bar=0.008, depth=0.010))
    add(box_span("ReaderDisplay", -0.50, -0.26, 0.45, 0.52, lpz - 0.014, lpz - 0.008, screen))
    add(box_span("CardSlot", -0.50, -0.26, 0.385, 0.415, lpz - 0.014, lpz - 0.008, hardware))
    add(box_span("CardLip", -0.49, -0.27, 0.4, 0.405, lpz - 0.018, lpz - 0.014, frame))
    for index, lamp in enumerate((frame, warn, frame)):
        x0 = -0.50 + index * 0.045
        add(box_span("ReaderLamp%d" % index, x0, x0 + 0.025, 0.335, 0.355, lpz - 0.016, lpz - 0.008, lamp))
    extend(rivet_corners("LeftRiv", -0.60, -0.16, 0.24, 0.86, lpz, hardware))

    # ---- right pedestal: louvred door, handle, hinges, top display and vents, side grille
    add(box_span("RightLip", 0.04, 0.58, 0.98, 1.005, -0.72, -0.30, hardware))
    extend(frame_on_face(frame, 0.12, 0.50, 0.34, 0.90, rpz, "RightPad", bar=0.016))
    for index in range(7):
        y0 = 0.40 + index * 0.065
        add(box_span("Louvre%d" % index, 0.17, 0.40, y0, y0 + 0.026, rpz - 0.014, rpz, hardware))
    add(box_span("DoorHandle", 0.44, 0.465, 0.58, 0.70, rpz - 0.022, rpz, hardware))
    for index, y in enumerate((0.38, 0.80)):
        add(box_span("Hinge%d" % index, 0.125, 0.15, y, y + 0.06, rpz - 0.01, rpz, hardware))
    add(box_span("DispBase", 0.16, 0.36, 1.005, 1.035, -0.60, -0.50, hardware))
    add(box_span("DispScreen", 0.17, 0.35, 1.035, 1.045, -0.592, -0.508, screen))
    for index, (x0, x1, z0, z1) in enumerate((
        (0.16, 0.36, -0.60, -0.592), (0.16, 0.36, -0.508, -0.50),
        (0.16, 0.17, -0.60, -0.50), (0.35, 0.36, -0.60, -0.50),
    )):
        add(box_span("DispEdge%d" % index, x0, x1, 1.035, 1.05, z0, z1, frame))
    for index in range(5):
        z0 = -0.64 + index * 0.06
        add(box_span("TopVent%d" % index, 0.40, 0.54, 1.005, 1.022, z0, z0 + 0.03, hardware))
    for index in range(8):
        y0 = 0.34 + index * 0.07
        add(box_span("SideGrille%d" % index, 0.56, 0.572, y0, y0 + 0.028, -0.62, -0.26, hardware))
    extend(rivet_corners("RightPedRiv", 0.09, 0.53, 0.26, 0.94, rpz, hardware))

    # ---- harness: pedestals to base, and across the gap between them
    for index, x in enumerate((-0.50, -0.44, -0.38)):
        extend(cable("HarnessL%d_" % index, [
            (x, 0.25, lpz + 0.004), (x, 0.235, lpz - 0.04), (x, 0.226, lpz - 0.075), (x + (index - 1) * 0.04, 0.226, -0.858),
            (x + (index - 1) * 0.04, 0.19, -0.868),
        ], 0.014, hardware))
    for index, x in enumerate((0.22, 0.28, 0.34)):
        extend(cable("HarnessR%d_" % index, [
            (x, 0.25, rpz + 0.004), (x, 0.235, rpz - 0.04), (x, 0.226, rpz - 0.09), (x + (index - 1) * 0.04, 0.226, -0.858),
            (x + (index - 1) * 0.04, 0.19, -0.868),
        ], 0.014, hardware))
    for index, dy in enumerate((0.0, 0.04)):
        extend(cable("Gap%d_" % index, [
            (-0.14, 0.64 - dy, -0.72), (-0.10, 0.52 - dy, -0.71), (-0.02, 0.48 - dy, -0.70),
            (0.03, 0.52 - dy, -0.69), (0.06, 0.60 - dy, -0.68),
        ], 0.016, hardware))
    extend(cable("SideHarness", [
        (0.56, 0.62, -0.46), (0.62, 0.56, -0.46), (0.64, 0.36, -0.46), (0.62, 0.236, -0.42), (0.56, 0.226, -0.30),
    ], 0.016, hardware))

    # ---- arm: housing detail, shoulder hub, two links, hinges, rams, harness
    hz = housing[4]
    extend(frame_on_face(frame, -0.14, 0.30, 2.20, 2.54, hz, "Hous", bar=0.008))
    for index in range(2):
        y0 = 2.215 + index * 0.045
        add(box_span("HousVent%d" % index, -0.06, 0.22, y0, y0 + 0.025, hz - 0.014, hz, hardware))
    extend(rivet_corners("HousRiv", -0.165, 0.325, 2.19, 2.55, hz, hardware))

    upper_a = SHOULDER_PIVOT
    upper_b = elbow
    fore_a = elbow
    shoulder_cover = SHOULDER_PIVOT
    upper_parts.append(add_beam("UpperArm", upper_a, upper_b, 0.12, body))
    fore_parts.append(add_beam("ForeArm", fore_a, wrist, 0.11, body))
    for index, t in enumerate((0.30, 0.55, 0.80)):
        c = lerp3(upper_a, upper_b, t)
        d = Vector(upper_b) - Vector(upper_a)
        d.normalize()
        upper_parts.append(oriented_box("UpperBand%d" % index, tuple(Vector(c) - d * 0.014), tuple(Vector(c) + d * 0.014), 0.14, 0.14, hardware))
        c = lerp3(fore_a, wrist, t)
        d = Vector(wrist) - Vector(fore_a)
        d.normalize()
        fore_parts.append(oriented_box("ForeBand%d" % index, tuple(Vector(c) - d * 0.014), tuple(Vector(c) + d * 0.014), 0.13, 0.13, hardware))
    front = (-0.063, 0.0, 0.0)
    upper_parts.append(oriented_box("UpperGlow", tuple(Vector(lerp3(upper_a, upper_b, 0.12)) + Vector(front)), tuple(Vector(lerp3(upper_a, upper_b, 0.9)) + Vector(front)), 0.012, 0.012, frame))
    fore_parts.append(oriented_box("ForeGlow", tuple(Vector(lerp3(fore_a, wrist, 0.1)) + Vector(front)), tuple(Vector(lerp3(fore_a, wrist, 0.88)) + Vector(front)), 0.012, 0.012, frame))

    # Static shoulder hub on the housing front: the upper link turns around it.
    c = shoulder_cover
    add(box_span("ShoulderPlate", c[0] - 0.13, c[0] + 0.13, c[1] - 0.12, c[1] + 0.12, hz - 0.012, hz, hardware))
    add(cyl_z("ShoulderStub", c[0], c[1], hz - 0.01, c[2] + 0.02, 0.07, hardware, sides=10))
    # vertical yaw turret: the whole arm turns about this axis
    add(tube("Turret", (c[0], c[1] - 0.12, c[2]), (c[0], c[1] + 0.12, c[2]), 0.095, hardware, sides=12))
    for tag, dy in (("Lo", -0.12), ("Hi", 0.12)):
        add(torus("TurretRing" + tag, (c[0], c[1] + dy, c[2]), (0.0, 1.0, 0.0), 0.098, 0.008, 0.008, frame, 18, 6))
    add(tube("TurretCap", (c[0], c[1] + 0.12, c[2]), (c[0], c[1] + 0.14, c[2]), 0.05, hardware, sides=8))

    # Hinge hubs that move with the links. The axis is Unity X, so the round faces read from the side.
    for name, c, radius, half, bucket in (
        ("Elbow", elbow, 0.09, 0.08, fore_parts),
        ("Wrist", wrist, 0.065, 0.07, fore_parts),
    ):
        bucket.append(tube(name + "Pin", (c[0] - half, c[1], c[2]), (c[0] + half, c[1], c[2]), radius, hardware, sides=10))
        bucket.append(torus(name + "Ring", (c[0] - half - 0.002, c[1], c[2]), (1.0, 0.0, 0.0), radius * 0.78, 0.007, 0.008, frame, 16, 6))
        bucket.append(tube(name + "Bolt", (c[0] - half - 0.014, c[1], c[2]), (c[0] - half + 0.002, c[1], c[2]), radius * 0.28, hardware, sides=6))

    upper_parts.extend(piston("PistonUpper", upper_a, upper_b, (-0.05, 0.075, 0.0), 0.52, 0.030, 0.017, body, hardware))
    fore_parts.extend(piston("PistonFore", fore_a, wrist, (-0.05, 0.0, -0.075), 0.55, 0.027, 0.015, body, hardware))
    # Cables ride on the links so they follow the arm.
    off = Vector((-0.075, -0.035, 0.0))
    up_a = Vector(lerp3(upper_a, upper_b, 0.1)) + off
    up_b = Vector(lerp3(upper_a, upper_b, 0.92)) + off
    fo_a = Vector(lerp3(fore_a, wrist, 0.08)) + off
    fo_b = Vector(lerp3(fore_a, wrist, 0.94)) + off
    upper_parts.extend(cable("ArmHarnessU", [tuple(up_a), tuple((up_a + up_b) * 0.5 + Vector((0.0, -0.015, 0.0))), tuple(up_b)], 0.012, hardware))
    fore_parts.extend(cable("ArmHarnessF", [tuple(fo_a), tuple((fo_a + fo_b) * 0.5 + Vector((0.0, -0.02, 0.0))), tuple(fo_b)], 0.012, hardware))

    # Wrist head: cap, claws and collar the pad neck passes through. It stays upright whatever the arm does.
    head_parts.append(box_span("WristCap", HANG[0] - 0.08, HANG[0] + 0.08, HANG[1], HANG[1] + 0.08, HANG[2] - 0.08, HANG[2] + 0.08, body))
    head_parts.append(box_span("ClawL", HANG[0] - 0.16, HANG[0] - 0.08, HANG[1] - 0.02, HANG[1] + 0.06, HANG[2] - 0.06, HANG[2] + 0.06, body))
    head_parts.append(box_span("ClawR", HANG[0] + 0.08, HANG[0] + 0.16, HANG[1] - 0.02, HANG[1] + 0.06, HANG[2] - 0.06, HANG[2] + 0.06, body))
    head_parts.append(tube("WristCollar", (HANG[0], HANG[1] - 0.05, HANG[2]), (HANG[0], HANG[1] + 0.02, HANG[2]), 0.052, hardware, sides=10))
    head_parts.append(torus("WristCollarRing", (HANG[0], HANG[1] - 0.045, HANG[2]), (0.0, 1.0, 0.0), 0.054, 0.006, 0.007, frame, 16, 6))
    return {"machine": parts, "upper": upper_parts, "fore": fore_parts, "head": head_parts}


def rank_to_fill(rank):
    """1 -> full bar, 12 -> short bar."""
    return (12 - rank) / 11.0


# --------------------------------------------------------------------------- impact pad

def build_pad(hardware, frame, plinth, screen):
    """Orb wrapped in a tread. The mesh top is the hang, so the pad dangles under HANG.

    Overall width is 0.44 (tread outer diameter) so PadWidth in Unity keeps a 1:1 scale.
    """
    cy = PAD_CENTER_Y
    centre = (0.0, cy, 0.0)
    parts = []
    parts.append(uv_sphere("Pad", centre, PAD_BALL, hardware, 24, 12))
    # tread band, wide in the wheel axis (Unity Z), with knobs
    parts.append(torus("Tread", centre, (0.0, 0.0, 1.0), PAD_TREAD_R, 0.085, 0.05, plinth, 24, 8))
    knobs = 24
    for index in range(knobs):
        angle = 2.0 * math.pi * (index + 0.5) / knobs
        radial = (math.cos(angle), math.sin(angle), 0.0)
        inner = (radial[0] * 0.205, cy + radial[1] * 0.205, 0.0)
        outer = (radial[0] * 0.224, cy + radial[1] * 0.224, 0.0)
        parts.append(oriented_box("Knob%d" % index, inner, outer, 0.036, 0.16, hardware, hint=Vector((0.0, 1.0, 0.0))))
    # cyan seam rings either side of the tread
    for sign in (-1, 1):
        parts.append(torus("Seam%d" % sign, (0.0, cy, sign * 0.092), (0.0, 0.0, 1.0), 0.150, 0.008, 0.009, frame, 20, 6))
    # hubs front and back: housing, lens, ring, bolts
    for sign, tag in ((-1, "F"), (1, "B")):
        parts.append(cyl_z("Hub" + tag, 0.0, cy, sign * 0.165, sign * 0.205, 0.075, hardware, sides=14))
        parts.append(cyl_z("Lens" + tag, 0.0, cy, sign * 0.205, sign * 0.212, 0.048, screen, sides=14))
        parts.append(torus("HubRing" + tag, (0.0, cy, sign * 0.207), (0.0, 0.0, 1.0), 0.064, 0.007, 0.008, frame, 18, 6))
        for bolt in range(6):
            angle = 2.0 * math.pi * bolt / 6
            parts.append(cyl_z(
                "HubBolt%s%d" % (tag, bolt), math.cos(angle) * 0.086, cy + math.sin(angle) * 0.086,
                sign * 0.168, sign * 0.21, 0.0075, hardware, sides=6,
            ))
    # metal clamp ring over the top and an equator seam, around Unity X
    parts.append(torus("ClampRing", centre, (1.0, 0.0, 0.0), 0.183, 0.012, 0.012, hardware, 20, 6))
    # neck and collar up to the wrist
    parts.append(tube("Neck", (0.0, cy + 0.14, 0.0), (0.0, 0.0, 0.0), 0.028, hardware, sides=8))
    parts.append(tube("NeckCollar", (0.0, -0.075, 0.0), (0.0, -0.045, 0.0), 0.045, hardware, sides=10))
    parts.append(torus("NeckRing", (0.0, -0.062, 0.0), (0.0, 1.0, 0.0), 0.046, 0.007, 0.007, frame, 14, 6))

    # The pad was authored with its axle along Unity Z (rim facing the player). Turn it a quarter
    # turn about the vertical so the axle runs sideways (X) and the rubber tread faces out to the
    # player, who punches the tyre. Vertex data only: no object rotation.
    quarter_turn = Matrix.Rotation(math.radians(90.0), 4, "Z")
    for part in parts:
        part.data.transform(quarter_turn)
        part.data.update()
    return parts


def unity_bounds(obj):
    lows = [math.inf, math.inf, math.inf]
    highs = [-math.inf, -math.inf, -math.inf]
    for vertex in obj.data.vertices:
        point = obj.matrix_world @ vertex.co
        unity = (-point.x, point.z, -point.y)
        for axis in range(3):
            lows[axis] = min(lows[axis], unity[axis])
            highs[axis] = max(highs[axis], unity[axis])
    return lows, highs


def export_fbx(machine, path):
    zfix.separate_coplanar(machine, ZFIGHT_EPS)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    machine.select_set(True)
    bpy.context.view_layer.objects.active = machine
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        path_mode="AUTO",
    )


def add_preview_rig():
    scene = bpy.context.scene
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    if background is not None:
        background.inputs["Color"].default_value = (0.45, 0.68, 0.9, 1.0)
        background.inputs["Strength"].default_value = 1.1
    scene.world = world

    bpy.ops.object.light_add(type="SUN", location=unity_to_blender(-1.8, 4.4, -2.2))
    sun = bpy.context.active_object
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(52), 0.0, math.radians(40))

    # cyan kicker from the left, warm fill from the screen side
    bpy.ops.object.light_add(type="AREA", location=unity_to_blender(-2.4, 1.4, -2.0))
    kicker = bpy.context.active_object
    kicker.data.energy = 220.0
    kicker.data.color = (0.35, 0.86, 1.0)
    kicker.data.size = 1.5
    kicker.rotation_euler = (math.radians(75), 0.0, math.radians(50))
    bpy.ops.object.light_add(type="AREA", location=unity_to_blender(0.2, 1.7, -1.4))
    fill = bpy.context.active_object
    fill.data.energy = 90.0
    fill.data.color = (1.0, 0.75, 0.5)
    fill.data.size = 1.2
    fill.rotation_euler = (math.radians(90), 0.0, 0.0)

    bpy.ops.object.camera_add(location=(0.0, 0.0, 0.0))
    camera = bpy.context.active_object
    camera.data.clip_start = 0.05
    camera.data.clip_end = 50.0
    bpy.context.scene.camera = camera
    scene.view_settings.view_transform = "Standard"


def aim_camera(camera_unity, target_unity, lens):
    camera = bpy.context.scene.camera
    camera.location = unity_to_blender(*camera_unity)
    target = Vector(unity_to_blender(*target_unity))
    forward = (target - camera.location).normalized()
    world_up = Vector((0.0, 0.0, 1.0))
    right = forward.cross(world_up).normalized()
    up = right.cross(forward).normalized()
    basis = Matrix((right, up, -forward)).transposed()
    camera.matrix_world = Matrix.Translation(camera.location) @ basis.to_4x4()
    camera.data.lens = lens


PREVIEW_VIEWS = (
    # name, camera, target, lens
    ("preview", (-1.9, 1.7, -5.4), (0.05, 1.35, -0.2), 32),
    ("preview_front", (0.0, 1.5, -4.6), (0.0, 1.4, 0.0), 40),
    ("preview_arm", (-0.3, 2.0, -2.6), (0.2, 1.9, -0.6), 40),
    ("preview_pedestals", (-0.4, 0.9, -2.2), (-0.1, 0.55, -0.6), 40),
)


DEPLOYED_VIEWS = (
    ("preview", (-1.9, 1.7, -5.4), (0.05, 1.35, -0.4), 32),
    ("preview_side", (3.6, 1.8, -1.6), (0.1, 1.9, -0.9), 40),
)


def render_preview(views, suffix=""):
    scene = bpy.context.scene
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = "PNG"
    try:
        scene.render.engine = "BLENDER_EEVEE"
        scene.eevee.taa_render_samples = 24
    except Exception as error:  # no GPU in a headless run
        print("EEVEE unavailable, using Workbench:", error)
        scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    for name, camera_unity, target_unity, lens in views:
        aim_camera(camera_unity, target_unity, lens)
        scene.render.filepath = os.path.join(ROOT, name + suffix + ".png")
        bpy.ops.render.render(write_still=True)


def joined_copy(parts, pivot=None):
    """One mesh for Unity. The blend keeps the named pieces so they can be moved by hand.

    pivot (Unity metres) becomes the mesh origin: vertices are shifted in the mesh data, the
    object itself stays at the world origin.
    """
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.duplicate()
    copies = list(bpy.context.selected_objects)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    machine = bpy.context.view_layer.objects.active
    machine.name = "MachineExport"
    bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    if pivot is not None:
        machine.data.transform(Matrix.Translation(-U(*pivot)))
        machine.data.update()
    return machine


def place_pad(pieces):
    """Move the authored pad so the preview shows it hanging on the arm."""
    offset = Vector(unity_to_blender(*HANG))
    for piece in pieces:
        piece.location += offset


# --------------------------------------------------------------------------- arm pose (preview)
# Same maths as PunchArmView in Unity: two-bone IK from the shoulder pivot to a wrist target that
# slides from WRIST_RAISED (t = 0, idle) to WRIST_REST (t = 1, lowered = the authored pose).
# The elbow keeps the bend direction of the authored pose, so the forearm does most of the lift.

def yaw_point(yaw, point, pivot):
    return pivot + yaw @ (point - pivot)


def yaw_matrix(degrees):
    """Unity Quaternion.Euler(0, degrees, 0) as a matrix: +X turns toward -Z."""
    a = math.radians(degrees)
    return Matrix(((math.cos(a), 0.0, math.sin(a)), (0.0, 1.0, 0.0), (-math.sin(a), 0.0, math.cos(a))))


def arm_pose(t, swing=0.0):
    """Returns (elbow, wrist, upper_rot, fore_rot) in Unity space. t is 0 (raised) .. 1 (lowered),
    swing 0 (stowed, elbow to +X, pad under the shoulder) .. 1 (extended, the authored pose)."""
    s = Vector(SHOULDER_PIVOT)
    e0 = Vector(ELBOW_REST)
    w0 = Vector(WRIST_REST)
    w_up = Vector(WRIST_RAISED)
    l1 = (e0 - s).length
    l2 = (w0 - e0).length
    a0 = (w0 - s).normalized()
    bend0 = ((e0 - s) - a0 * (e0 - s).dot(a0)).normalized()
    n0 = a0.cross(bend0).normalized()
    e = t * t * (3.0 - 2.0 * t)
    wrist = w_up.lerp(w0, e)
    reach = wrist - s
    sw = swing * swing * (3.0 - 2.0 * swing)
    reach.z *= sw
    dist = min(max(reach.length, abs(l1 - l2) + 0.01), l1 + l2 - 0.01)
    a = reach.normalized()
    p = (bend0 - a * bend0.dot(a)).normalized()
    x = (l1 * l1 - l2 * l2 + dist * dist) / (2.0 * dist)
    h = math.sqrt(max(l1 * l1 - x * x, 0.0))
    elbow = s + a * x + p * h
    wrist = s + a * dist
    n = a.cross(p).normalized()

    def frame(d, up):
        return Matrix((d, up, d.cross(up))).transposed()

    d1_0 = (e0 - s).normalized()
    d1 = (elbow - s).normalized()
    d2_0 = (w0 - e0).normalized()
    d2 = (wrist - elbow).normalized()
    upper_rot = frame(d1, n) @ frame(d1_0, n0).transposed()
    fore_rot = frame(d2, n) @ frame(d2_0, n0).transposed()
    yaw = yaw_matrix(-90.0 * (1.0 - sw))
    elbow = yaw_point(yaw, elbow, s)
    wrist = yaw_point(yaw, wrist, s)
    return elbow, wrist, yaw @ upper_rot, yaw @ fore_rot


def pose_arm(groups, pad, t, swing=1.0):
    """Move the preview objects to the arm pose. The authored pose is t = 1 (lowered), swing = 1."""
    to_b = Matrix(((-1.0, 0.0, 0.0), (0.0, 0.0, -1.0), (0.0, 1.0, 0.0)))
    elbow, wrist, upper_rot, fore_rot = arm_pose(t, swing)

    def about(pivot_rest, pivot_now, rot):
        rot_b = to_b @ rot @ to_b.inverted()
        return (
            Matrix.Translation(Vector(unity_to_blender(*pivot_now)))
            @ rot_b.to_4x4()
            @ Matrix.Translation(-Vector(unity_to_blender(*pivot_rest)))
        )

    upper_m = about(SHOULDER_PIVOT, SHOULDER_PIVOT, upper_rot)
    fore_m = about(ELBOW_REST, elbow, fore_rot)
    for piece in groups["upper"]:
        piece.matrix_world = upper_m
    for piece in groups["fore"]:
        piece.matrix_world = fore_m
    hang_now = wrist - Vector(WRIST_REST) + Vector(HANG)
    shift = Matrix.Translation(Vector(unity_to_blender(*hang_now)) - Vector(unity_to_blender(*HANG)))
    for piece in groups["head"]:
        piece.matrix_world = shift
    for piece in pad:
        piece.matrix_world = Matrix.Translation(Vector(unity_to_blender(*hang_now)))


def main():
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    clear_scene()
    body = make_material("Body", BODY, 0.38, metallic=0.45)
    plinth = make_material("Plinth", PLINTH, 0.45, metallic=0.3)
    screen = make_material("Screen", SCREEN, 0.22, emission=0.9)
    frame = make_material("Frame", FRAME, 0.18, emission=1.4)
    hardware = make_material("Hardware", HARDWARE, 0.32, metallic=0.85)
    warn = make_material("Warn", WARN, 0.4, emission=0.6)
    groups = build(body, plinth, screen, frame, hardware, warn)
    parts = groups["machine"]
    pad = build_pad(hardware, frame, plinth, screen)
    pad_export = joined_copy(pad)
    pad_export.name = "PadExport"
    pad_lows, pad_highs = unity_bounds(pad_export)
    print("PAD_BOUNDS", pad_lows, pad_highs)
    export_fbx(pad_export, PAD_PATH)
    bpy.data.objects.remove(pad_export, do_unlink=True)
    place_pad(pad)
    ground = box_span("PreviewGround", -4.0, 4.0, -0.04, 0.0, -4.0, 4.0, make_material("Concrete", (0.20, 0.20, 0.21, 1.0), 0.85))
    add_preview_rig()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    machine = joined_copy(parts)
    lows, highs = unity_bounds(machine)
    print("UNITY_BOUNDS", lows, highs)
    print("TRIS", sum(len(polygon.vertices) - 2 for polygon in machine.data.polygons))
    export_fbx(machine, FBX_PATH)
    bpy.data.objects.remove(machine, do_unlink=True)
    for key, pivot, path in (
        ("upper", SHOULDER_PIVOT, UPPER_PATH),
        ("fore", ELBOW_REST, FORE_PATH),
        ("head", HANG, HEAD_PATH),
    ):
        piece = joined_copy(groups[key], pivot)
        piece.name = key.capitalize() + "Export"
        piece_lows, piece_highs = unity_bounds(piece)
        print(key.upper() + "_BOUNDS", piece_lows, piece_highs)
        export_fbx(piece, path)
        bpy.data.objects.remove(piece, do_unlink=True)
        print("WROTE", path)
    render_preview(PREVIEW_VIEWS)
    for suffix, t, swing in (
        ("_stowed", 0.0, 0.0), ("_swing", 0.0, 0.5), ("_front_raised", 0.0, 1.0), ("_front_lowered", 1.0, 1.0),
    ):
        pose_arm(groups, pad, t, swing)
        render_preview(DEPLOYED_VIEWS, suffix)
    pose_arm(groups, pad, 1.0, 1.0)
    print("WROTE", BLEND_PATH)
    print("WROTE", FBX_PATH)
    print("WROTE", PAD_PATH)


if __name__ == "__main__":
    main()
