"""Arcade basketball shooting machine for the fairground booth.

Authored in Unity metres (Y up, front toward -Z), local to the machine root. The root sits at
BasketballHoopLayout.MachinePosition (world 0, 0, 3.44), so the rim lands on the old throw target.
Blender stores Z up, and the FBX export bakes that axis change so every piece lands on the root
without a rotation.

Separate FBXs, so the moving and scripted pieces stay apart:
  Machine      static cabinet: base, cheeks, scoreboard hood, backboard glass, ramp, console, details
  Leds         every cyan and electric-orange trim strip, target graphics and lamps (emission states)
  Rim          motorised rim: ring, bracket and under-glow. Pivot = ring centre. Carries the collider
  Net          the net. Same pivot as the rim, no collider
  StartButton  the START cap. Pivot = where it seats on the console, press along local -Y
  BallStop     ball-stop bar at the foot of the ramp. Pivot = bar centre
  Gate         steel mesh panel across the ramp. Pivot = its hinge, on the panel's top edge; Unity turns it
               a quarter turn about local X when START is pressed, so it lies flat on the two rest pads
               (part of Machine) on top of the rails
  RampBall     one metal ball, centre at the origin. Unity places the copies on the ramp

Materials are repainted in Unity by lowercase name:
  body, gunmetal, plinth, screen (backboard glass), display (scoreboard), cyan, orange, hardware,
  warn, button, ball, mesh (gate wires), net, rim.

Every piece is built straight in world space from vertex data. Never call
transform_apply(scale=True) here: in Blender 5.2 it also bakes the location.
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.abspath(os.path.join(ROOT, "..", "shared")))
import zfix  # noqa: E402

ZFIGHT_EPS = 0.002  # metres: coplanar faces of different materials are pulled apart by this much
PROJECT = os.path.abspath(os.path.join(ROOT, "..", ".."))
BLEND_PATH = os.path.join(ROOT, "Machine.blend")
OUT_DIR = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models", "BasketballMachine")


def out(name):
    return os.path.join(OUT_DIR, name + ".fbx")


# Palette: dark navy body, gunmetal steel, cyan and electric-orange LED trim.
BODY = (0.05, 0.08, 0.18, 1.0)
GUNMETAL = (0.17, 0.19, 0.23, 1.0)
PLINTH = (0.03, 0.045, 0.09, 1.0)
SCREEN = (0.03, 0.12, 0.20, 1.0)
DISPLAY = (0.02, 0.04, 0.08, 1.0)
CYAN = (0.35, 0.86, 1.0, 1.0)
ORANGE = (1.0, 0.27, 0.02, 1.0)
HARDWARE = (0.10, 0.10, 0.12, 1.0)
WARN = (0.93, 0.74, 0.12, 1.0)
BUTTON = (1.0, 0.16, 0.05, 1.0)
BALL = (0.46, 0.48, 0.54, 1.0)
NET = (0.95, 0.95, 0.92, 1.0)
RIM_COLOR = (1.0, 0.36, 0.04, 1.0)

# ---- layout. Keep these in sync with BasketballHoopLayout / BasketballMachineFactory.
RIM = (0.0, 1.78, 0.0)          # ring centre
RIM_MAJOR = 0.2525              # tube centre line; outer radius 0.275
RIM_TUBE = 0.0225
BALL_R = 0.105

BOARD_CENTER = (0.0, 1.81, 0.41)   # collider slab
BOARD_SIZE = (1.16, 0.90, 0.06)
BOARD_FRONT = BOARD_CENTER[2] - BOARD_SIZE[2] * 0.5   # 0.38, the face the player sees

HOOD_Y0, HOOD_Y1 = 2.40, 2.98
HOOD_FRONT = -0.38               # bezel face
SCREEN_FACE = -0.30              # scoreboard glass; the HUD text sits a hair in front (z = -0.32)
SCREEN_X = 0.50
SCREEN_Y0, SCREEN_Y1 = 2.54, 2.80

# Ramp: the top surface runs from RAMP_Y0 at RAMP_Z0 up to the back wall. Balls roll toward -Z.
FRONT_EXT = 2.10                # how much the front half (ramp mouth, console, base) was pushed toward the player
FZ = -FRONT_EXT
FRONT_FACE = -0.98 + FZ         # console front panel
BASE_FRONT = -1.08 + FZ         # plinth front
RAMP_TRIM = 0.15                # ramp mouth pulled back so the console has room for the START cap
RAMP_Z0 = -0.70 + FZ + RAMP_TRIM
RAMP_Z1 = 0.44
RAMP_Y0 = 0.88
RAMP_SLOPE = 0.13


def ramp_y(z):
    return RAMP_Y0 + RAMP_SLOPE * (z - RAMP_Z0)


RAMP_SEC = math.sqrt(1.0 + RAMP_SLOPE * RAMP_SLOPE)
BALL_LANES = (-0.15, 0.15)

STOP_Z = -0.665 + FZ + RAMP_TRIM
GATE_Z = -2.00                  # mesh gate across the ramp; the balls wait behind it until START
GATE_H = 0.26                   # panel height, ramp surface to hinge (BasketballHoopLayout.GateHeight)
GATE_PIVOT = (0.0, ramp_y(GATE_Z) + GATE_H, GATE_Z)
BALL_ROWS = tuple(GATE_Z + 0.17 + 0.23 * i for i in range(2))   # the machine has four balls
STOP_PIVOT = (0.0, ramp_y(STOP_Z) + 0.055, STOP_Z)

CONSOLE_Y = 0.88
BUTTON_SEAT = (0.30, CONSOLE_Y, -2.88)   # clear of the rail end (x 0.34..0.42, z >= RAMP_Z0 - 0.05) and the cheek (x >= 0.60)

# Side silhouette (z, y): concave on purpose, the scoreboard hood overhangs the window.
CHEEK_PROFILE = [
    (0.64, 0.14), (0.64, HOOD_Y0), (-0.30, HOOD_Y0), (-0.30, 1.80),
    (-0.78, 1.14), (-0.98, 0.88), (-0.98, 0.14),
]
CHEEK_IN = 0.60
CHEEK_OUT = 0.76


def ball_centre(row_z, lane_x):
    return (lane_x, ramp_y(row_z) + BALL_R * RAMP_SEC, row_z)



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



# --------------------------------------------------------------------------- extra mesh helpers

def tris_of(points):
    """Triangulation of a simple (possibly concave) 2D polygon."""
    poly = [Vector((p[0], p[1], 0.0)) for p in points]
    return tessellate_polygon([poly])


def prism_yz(name, points_zy, x0, x1, material):
    """Side silhouette (Unity z, y) extruded between two x values."""
    n = len(points_zy)
    verts = [U(x0, y, z) for z, y in points_zy] + [U(x1, y, z) for z, y in points_zy]
    faces = []
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    for tri in tris_of(points_zy):
        faces.append(tuple(tri))
        faces.append(tuple(n + k for k in tri))
    return new_object(name, verts, faces, material)


def prism_xz(name, points_xz, y0, y1, material):
    """Plan-view polygon (Unity x, z) extruded between two y values."""
    n = len(points_xz)
    verts = [U(x, y0, z) for x, z in points_xz] + [U(x, y1, z) for x, z in points_xz]
    faces = []
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    for tri in tris_of(points_xz):
        faces.append(tuple(tri))
        faces.append(tuple(n + k for k in tri))
    return new_object(name, verts, faces, material)


def add_text_flat(name, body, center, size, material, extrude=0.003):
    """Lettering lying on a horizontal surface at y = center.y, upright for a player standing at -Z."""
    curve = bpy.data.curves.new(name, "FONT")
    curve.body = body
    curve.size = size
    curve.extrude = extrude
    curve.resolution_u = 2
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    obj.location = U(center[0], center[1] - extrude * 0.5, center[2])
    obj.rotation_euler = (0.0, 0.0, math.radians(180))
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.materials.append(material)
    return obj


def side_box(name, sign, face_x, depth, y0, y1, z0, z1, material, embed=0.003):
    """Box stuck on a side face at x = face_x, growing outward (sign = -1 left, +1 right)."""
    xa = face_x - sign * embed
    xb = face_x + sign * depth
    return box_span(name, xa, xb, y0, y1, z0, z1, material)


def edge_strip(name, a, b, x, normal, material, off=0.007, thick=0.016, width=0.12, extend=0.0):
    """Bar along a segment of a side silhouette. a, b, normal are (z, y); the bar rides on the outside."""
    az, ay = a
    bz, by = b
    length = math.hypot(bz - az, by - ay)
    dz, dy = (bz - az) / length, (by - ay) / length
    start = (x, ay + normal[1] * off - dy * extend, az + normal[0] * off - dz * extend)
    end = (x, by + normal[1] * off + dy * extend, bz + normal[0] * off + dz * extend)
    return oriented_box(name, start, end, thick, width, material, hint=Vector((1.0, 0.0, 0.0)))


def smooth(obj):
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def make_ball(tag, centre, mats):
    """Metal ball: shell and four dark seams. Built around `centre` (Unity metres)."""
    cx, cy, cz = centre
    pieces = [smooth(uv_sphere("Ball" + tag, centre, BALL_R, mats["ball"], 24, 14))]
    major = BALL_R + 0.0008
    pieces.append(torus("BallSeamEq" + tag, centre, (0.0, 1.0, 0.0), major, 0.0035, 0.0045, mats["hardware"], 28, 4))
    pieces.append(torus("BallSeamMer" + tag, centre, (1.0, 0.0, 0.0), major, 0.0035, 0.0045, mats["hardware"], 28, 4))
    for sign in (-1, 1):
        offset = 0.058 * sign
        radius = math.sqrt(BALL_R * BALL_R - offset * offset) + 0.0008
        pieces.append(torus(
            "BallSeamSide%d%s" % (sign, tag), (cx, cy, cz + offset), (0.0, 0.0, 1.0),
            radius, 0.0035, 0.0045, mats["hardware"], 28, 4,
        ))
    return pieces


# --------------------------------------------------------------------------- cabinet

def _seg(a, b):
    """Edge strip segment (a, b, outward normal) for two (z, y) points, front edge running downward."""
    dz, dy = b[0] - a[0], b[1] - a[1]
    length = math.hypot(dz, dy)
    return (a, b, (dy / length, -dz / length))


def build(m):
    parts, leds, rim, net, button, stop, gate = [], [], [], [], [], [], []
    P = parts.append
    L = leds.append
    body, gun, plinth, hw = m["body"], m["gunmetal"], m["plinth"], m["hardware"]
    cyan, orange, warn = m["cyan"], m["orange"], m["warn"]
    screen, display = m["screen"], m["display"]

    # ---- reinforced base: plinth step, corner guards, kick strips, bolts
    P(box_span("Base", -0.86, 0.86, 0.0, 0.14, BASE_FRONT, 0.70, plinth))
    for sx, x0, x1 in (("L", -0.86, -0.74), ("R", 0.74, 0.86)):
        for sz, z0, z1 in (("F", BASE_FRONT, BASE_FRONT + 0.12), ("B", 0.58, 0.70)):
            P(box_span("Guard" + sx + sz, x0, x1, 0.0, 0.18, z0, z1, hw))
    L(front_strip("KickFront", -0.78, 0.78, 0.05, 0.09, BASE_FRONT, cyan, depth=0.014))
    L(front_strip("BaseAccent", -0.78, 0.78, 0.105, 0.115, BASE_FRONT, orange, depth=0.014))
    for sign, tag in ((-1, "L"), (1, "R")):
        L(side_box("Kick" + tag, sign, sign * 0.86, 0.012, 0.05, 0.09, BASE_FRONT + 0.18, 0.56, cyan))
        L(side_box("BaseAccent" + tag, sign, sign * 0.86, 0.012, 0.105, 0.115, BASE_FRONT + 0.18, 0.56, orange))
    for index, x in enumerate((-0.70, -0.35, 0.0, 0.35, 0.70)):
        P(tube("BaseBolt%d" % index, (x, 0.14, BASE_FRONT + 0.06), (x, 0.158, BASE_FRONT + 0.06), 0.013, hw, sides=6))

    # ---- lower body, console plate
    P(box_span("LowerBody", -0.76, 0.76, 0.14, 0.84, FRONT_FACE, 0.64, body))
    P(box_span("ConsolePlate", -0.76, 0.76, 0.84, CONSOLE_Y, FRONT_FACE, RAMP_Z0, gun))
    L(front_strip("ConsoleEdge", -0.74, 0.74, 0.848, 0.872, FRONT_FACE, orange, depth=0.012))

    # ---- front panel: vent grilles, coin unit, card reader
    face = FRONT_FACE
    for tag, x0, x1 in (("L", -0.70, -0.34), ("R", 0.34, 0.70)):
        P(box_span("Grille%sBack" % tag, x0, x1, 0.26, 0.74, face - 0.008, face, plinth))
        for index in range(8):
            y = 0.285 + index * 0.056
            P(box_span("Grille%sSlat%d" % (tag, index), x0 + 0.03, x1 - 0.03, y, y + 0.026, face - 0.020, face - 0.008, hw))
        parts_frame = frame_on_face(cyan, x0, x1, 0.26, 0.74, face, "Grille" + tag, bar=0.012)
        leds.extend(parts_frame)
    # coin unit
    P(box_span("CoinBack", -0.26, -0.06, 0.40, 0.78, face - 0.012, face, plinth))
    leds.extend(frame_on_face(orange, -0.26, -0.06, 0.40, 0.78, face, "CoinFrame", bar=0.010))
    P(box_span("CoinSlot", -0.17, -0.15, 0.62, 0.72, face - 0.022, face - 0.012, hw))
    P(box_span("CoinLamp", -0.20, -0.12, 0.745, 0.76, face - 0.020, face - 0.012, warn))
    P(box_span("CoinCup", -0.22, -0.10, 0.43, 0.52, face - 0.044, face - 0.012, hw))
    P(box_span("CoinCupDark", -0.20, -0.12, 0.45, 0.50, face - 0.046, face - 0.044, plinth))
    L(add_text("LabelCoin", "COIN", (-0.16, 0.815, face), 0.034, cyan))
    # card reader
    P(box_span("ReaderBack", 0.00, 0.28, 0.40, 0.78, face - 0.012, face, plinth))
    leds.extend(frame_on_face(cyan, 0.00, 0.28, 0.40, 0.78, face, "ReaderFrame", bar=0.010))
    P(box_span("ReaderDisplay", 0.03, 0.25, 0.64, 0.74, face - 0.020, face - 0.012, display))
    P(box_span("CardSlot", 0.04, 0.24, 0.54, 0.575, face - 0.022, face - 0.012, hw))
    L(box_span("CardLip", 0.05, 0.23, 0.575, 0.581, face - 0.024, face - 0.020, cyan))
    for index, lamp in enumerate((cyan, orange, cyan)):
        x0 = 0.05 + index * 0.075
        L(box_span("ReaderLamp%d" % index, x0, x0 + 0.04, 0.45, 0.47, face - 0.022, face - 0.012, lamp))
    L(add_text("LabelCard", "CARD", (0.14, 0.815, face), 0.034, cyan))
    leds.extend([])
    for item in rivet_corners("PanelRiv", -0.74, 0.74, 0.17, 0.80, face, hw):
        P(item)

    # ---- console plate: START collar, pilot lamps, warning plate, bolts
    sx, sy, sz = BUTTON_SEAT
    P(tube("StartCollar", (sx, CONSOLE_Y - 0.004, sz), (sx, CONSOLE_Y + 0.014, sz), 0.108, hw, sides=16))
    L(torus("StartRing", (sx, CONSOLE_Y + 0.015, sz), (0.0, 1.0, 0.0), 0.098, 0.005, 0.009, orange, 28, 5))
    L(add_text_flat("LabelStart", "START", (sx, CONSOLE_Y + 0.003, sz - 0.125), 0.052, orange))
    for index, lamp in enumerate((cyan, orange, cyan)):
        x = -0.32 + index * 0.075
        L(tube("PilotLamp%d" % index, (x, CONSOLE_Y - 0.002, sz), (x, CONSOLE_Y + 0.012, sz), 0.016, lamp, sides=12))
    P(prism_xz("WarnPlate", [(-0.62, -0.93 + FZ), (-0.44, -0.93 + FZ), (-0.53, -0.76 + FZ)], CONSOLE_Y, CONSOLE_Y + 0.004, warn))
    P(box_span("WarnPlateBar", -0.535, -0.525, CONSOLE_Y + 0.004, CONSOLE_Y + 0.0055, -0.885 + FZ, -0.835 + FZ, plinth))
    P(box_span("WarnPlateDot", -0.535, -0.525, CONSOLE_Y + 0.004, CONSOLE_Y + 0.0055, -0.915 + FZ, -0.900 + FZ, plinth))
    for index, (x, z) in enumerate(((-0.70, -0.94 + FZ), (0.70, -0.94 + FZ), (-0.70, -0.74 + FZ), (0.70, -0.74 + FZ))):
        P(tube("PlateBolt%d" % index, (x, CONSOLE_Y, z), (x, CONSOLE_Y + 0.010, z), 0.013, hw, sides=6))

    # ---- cheeks: concave silhouette, neon on the front edge, door panel, warning plate, vents
    profile = [(0.64, 0.84), (0.64, HOOD_Y0), (-0.30, HOOD_Y0), (-0.30, 1.80), (-0.78, 1.14),
               (RAMP_Z0 + 0.10, 1.07), (FRONT_FACE + 0.03, CONSOLE_Y), (FRONT_FACE + 0.03, 0.84)]
    segments = (
        ((-0.30, HOOD_Y0 - 0.02), (-0.30, 1.80), (-1.0, 0.0)),
        ((-0.30, 1.80), (-0.78, 1.14), (-0.809, 0.588)),
        _seg((-0.78, 1.14), (RAMP_Z0 + 0.10, 1.07)),
        _seg((RAMP_Z0 + 0.10, 1.07), (FRONT_FACE + 0.03, CONSOLE_Y)),
    )
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * CHEEK_IN, sign * CHEEK_OUT))
        P(prism_yz("Cheek" + tag, profile, x0, x1, body))
        xc = sign * (CHEEK_IN + CHEEK_OUT) * 0.5
        for index, (a, b, normal) in enumerate(segments):
            L(edge_strip("CheekEdge%s%d" % (tag, index), a, b, xc, normal, cyan, off=0.007, thick=0.016, width=0.13, extend=0.012))
        # door panel on the lower side, orange frame
        face_x = sign * CHEEK_OUT
        for door, dz in enumerate((0.0, -1.0, -2.0)):
            P(side_box("SideDoor%s%d" % (tag, door), sign, face_x, 0.008, 0.30, 0.72, -0.84 + dz, -0.34 + dz, plinth))
            for index, (z0, z1, y0, y1) in enumerate((
                (-0.86, -0.32, 0.70, 0.72), (-0.86, -0.32, 0.30, 0.32), (-0.86, -0.84, 0.30, 0.72), (-0.34, -0.32, 0.30, 0.72),
            )):
                L(side_box("SideDoorFrame%s%d_%d" % (tag, door, index), sign, face_x, 0.014, y0, y1, z0 + dz, z1 + dz, orange))
            P(side_box("SideDoorHandle%s%d" % (tag, door), sign, face_x, 0.030, 0.46, 0.56, -0.47 + dz, -0.43 + dz, hw))
        # warning plate
        xa, xb = sorted((face_x - sign * 0.003, face_x + sign * 0.008))
        P(prism_yz("WarnTri" + tag, [(0.05, 0.40), (0.30, 0.40), (0.175, 0.62)], xa, xb, warn))
        P(side_box("WarnTriBar" + tag, sign, face_x, 0.012, 0.45, 0.52, 0.170, 0.180, plinth, embed=0.0))
        P(side_box("WarnTriDot" + tag, sign, face_x, 0.012, 0.415, 0.428, 0.170, 0.180, plinth, embed=0.0))
        # back stripes
        L(side_box("BackStripeOrange" + tag, sign, face_x, 0.012, 0.30, 2.30, 0.50, 0.54, orange))
        L(side_box("BackStripeCyan" + tag, sign, face_x, 0.012, 0.30, 2.30, 0.56, 0.575, cyan))
        # upper cheek vent panel
        P(side_box("CheekPanel" + tag, sign, face_x, 0.008, 1.20, 2.10, -0.02, 0.44, plinth))
        for index, (z0, z1, y0, y1) in enumerate((
            (-0.04, 0.46, 2.08, 2.10), (-0.04, 0.46, 1.20, 1.22), (-0.04, -0.02, 1.20, 2.10), (0.44, 0.46, 1.20, 2.10),
        )):
            L(side_box("CheekPanelFrame%s%d" % (tag, index), sign, face_x, 0.012, y0, y1, z0, z1, orange))
        for index in range(8):
            y = 1.28 + index * 0.095
            P(side_box("CheekSlat%s%d" % (tag, index), sign, face_x + sign * 0.008, 0.010, y, y + 0.04, 0.04, 0.38, hw, embed=0.0))

    # ---- scoreboard hood: recessed glass, bezel, vents, lamps, glow
    P(box_span("HoodBody", -0.76, 0.76, HOOD_Y0, HOOD_Y1, SCREEN_FACE, 0.64, body))
    for name, x0, x1, y0, y1 in (
        ("HoodBezelTop", -0.76, 0.76, SCREEN_Y1, HOOD_Y1),
        ("HoodBezelBottom", -0.76, 0.76, HOOD_Y0, SCREEN_Y0),
        ("HoodBezelLeft", -0.76, -SCREEN_X, SCREEN_Y0, SCREEN_Y1),
        ("HoodBezelRight", SCREEN_X, 0.76, SCREEN_Y0, SCREEN_Y1),
    ):
        P(box_span(name, x0, x1, y0, y1, HOOD_FRONT, SCREEN_FACE, body))
    P(box_span("ScoreDisplay", -SCREEN_X, SCREEN_X, SCREEN_Y0, SCREEN_Y1, SCREEN_FACE - 0.005, SCREEN_FACE + 0.02, display))
    leds.extend(frame_on_face(cyan, -SCREEN_X, SCREEN_X, SCREEN_Y0, SCREEN_Y1, SCREEN_FACE - 0.005, "ScoreFrame", bar=0.012, depth=0.016))
    L(front_strip("HoodCyan", -0.70, 0.70, 2.415, 2.43, HOOD_FRONT, cyan, depth=0.014))
    L(front_strip("HoodOrange", -0.70, 0.70, 2.925, 2.95, HOOD_FRONT, orange, depth=0.014))
    L(box_span("HoodGlow", -0.66, 0.66, HOOD_Y0 - 0.008, HOOD_Y0, -0.34, -0.12, orange))
    for index, lamp in enumerate((orange, cyan, orange)):
        x = -0.30 + index * 0.30
        L(tube("HoodLamp%d" % index, (x, 2.485, HOOD_FRONT + 0.004), (x, 2.485, HOOD_FRONT - 0.014), 0.016, lamp, sides=12))
    for tag, x0, x1 in (("L", -0.72, -0.56), ("R", 0.56, 0.72)):
        P(box_span("HoodVent%sBack" % tag, x0, x1, 2.57, 2.79, HOOD_FRONT - 0.006, HOOD_FRONT, plinth))
        for index in range(5):
            y = 2.585 + index * 0.042
            P(box_span("HoodVent%sSlat%d" % (tag, index), x0 + 0.012, x1 - 0.012, y, y + 0.020, HOOD_FRONT - 0.016, HOOD_FRONT - 0.006, hw))
        leds.extend(frame_on_face(cyan, x0, x1, 2.57, 2.79, HOOD_FRONT, "HoodVent" + tag, bar=0.008, depth=0.010))
    P(box_span("HoodCap", -0.72, 0.72, HOOD_Y1, HOOD_Y1 + 0.02, -0.34, 0.60, gun))
    for item in rivet_corners("HoodRiv", -0.72, 0.72, 2.45, 2.93, HOOD_FRONT, hw):
        P(item)

    # ---- back wall, backboard glass with bezel, target graphics, rim motor
    P(box_span("BackWall", -CHEEK_IN, CHEEK_IN, 0.84, HOOD_Y0, 0.44, 0.64, body))
    bx = 0.54
    by0, by1 = 1.40, 2.22
    P(box_span("BoardGlass", -bx, bx, by0, by1, BOARD_FRONT, BOARD_CENTER[2] + BOARD_SIZE[2] * 0.5, screen))
    for item in frame_on_face(gun, -bx, bx, by0, by1, BOARD_FRONT, "BoardBezel", bar=0.04, depth=0.040):
        P(item)
    leds.extend(frame_on_face(cyan, -bx, bx, by0, by1, BOARD_FRONT - 0.002, "BoardGlow", bar=0.010, depth=0.012))
    leds.extend(frame_on_face(cyan, -0.20, 0.20, 1.86, 2.16, BOARD_FRONT, "TargetSquare", bar=0.012, depth=0.012))
    leds.extend(frame_on_face(orange, -0.10, 0.10, 1.92, 2.08, BOARD_FRONT, "TargetInner", bar=0.008, depth=0.010))
    for sign, tag in ((-1, "L"), (1, "R")):
        cx = sign * 0.40
        zf = BOARD_FRONT - 0.002
        L(torus("TargetRingOrange" + tag, (cx, 2.04, zf), (0.0, 0.0, 1.0), 0.130, 0.005, 0.010, orange, 32, 4))
        L(torus("TargetRingCyan" + tag, (cx, 2.04, zf), (0.0, 0.0, 1.0), 0.080, 0.005, 0.007, cyan, 32, 4))
        L(cyl_z("TargetDot" + tag, cx, 2.04, zf - 0.004, zf + 0.004, 0.020, orange, 14))
        L(oriented_box("CourtLine" + tag, (sign * 0.50, 1.43, zf), (sign * 0.22, 1.64, zf), 0.006, 0.008, cyan))
    for index, (y, half) in enumerate(((1.50, 0.46), (1.57, 0.36))):
        L(box_span("CourtRow%d" % index, -half, half, y, y + 0.007, BOARD_FRONT - 0.008, BOARD_FRONT + 0.002, cyan))
    # motor housing the rim hangs from
    P(box_span("RimMotor", -0.18, 0.18, 1.70, 1.86, 0.30, BOARD_FRONT, gun))
    L(box_span("RimMotorLed", -0.11, 0.11, 1.775, 1.790, 0.294, 0.302, cyan))
    for sign, tag in ((-1, "L"), (1, "R")):
        P(cyl_z("RimGear" + tag, sign * 0.13, 1.78, 0.292, 0.302, 0.030, hw, 12))
    for item in rivet_corners("RimMotorRiv", -0.15, 0.15, 1.72, 1.84, 0.30, hw):
        P(item)

    # ---- ball-return ramp: wedge, rails, divider, end lip, cyan guide lines
    ramp_pts = [(RAMP_Z0, 0.84), (RAMP_Z0, RAMP_Y0), (RAMP_Z1, ramp_y(RAMP_Z1)), (RAMP_Z1, 0.84)]
    P(prism_yz("RampBody", ramp_pts, -CHEEK_IN, CHEEK_IN, gun))
    rail_h = 0.16
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * 0.34, sign * 0.42))
        pts = [(RAMP_Z0, RAMP_Y0), (RAMP_Z0, RAMP_Y0 + rail_h), (RAMP_Z1, ramp_y(RAMP_Z1) + rail_h), (RAMP_Z1, ramp_y(RAMP_Z1))]
        P(prism_yz("Rail" + tag, pts, x0, x1, hw))
        xc = sign * 0.38
        L(oriented_box("RailLed" + tag, (xc, RAMP_Y0 + rail_h + 0.002, RAMP_Z0), (xc, ramp_y(RAMP_Z1) + rail_h + 0.002, RAMP_Z1), 0.03, 0.008, cyan))
        xe = sign * 0.348
        L(oriented_box("RailLedInner" + tag, (xe, RAMP_Y0 + 0.07, RAMP_Z0), (xe, ramp_y(RAMP_Z1) + 0.07, RAMP_Z1), 0.012, 0.008, orange))
        P(box_span("RailEnd" + tag, x0, x1, 0.84, RAMP_Y0 + rail_h + 0.02, RAMP_Z0 - 0.05, RAMP_Z0, gun))
        for index, z in enumerate((-2.60, -2.10, -1.60, -1.10, -0.60, -0.10, 0.30)):
            P(tube("RailBolt%s%d" % (tag, index), (xc, ramp_y(z) + rail_h - 0.004, z), (xc, ramp_y(z) + rail_h + 0.010, z), 0.012, hw, sides=6))
    pts = [(RAMP_Z0, RAMP_Y0), (RAMP_Z0, RAMP_Y0 + 0.07), (RAMP_Z1, ramp_y(RAMP_Z1) + 0.07), (RAMP_Z1, ramp_y(RAMP_Z1))]
    P(prism_yz("RampDivider", pts, -0.02, 0.02, gun))
    P(box_span("RampLip", -0.34, 0.34, 0.84, RAMP_Y0 + 0.02, RAMP_Z0 - 0.05, RAMP_Z0, plinth))
    for index, x in enumerate((-0.17, 0.17)):
        zs, ze = RAMP_Z0 + 0.04, 0.30
        L(oriented_box("LaneLed%d" % index, (x, ramp_y(zs) + 0.002, zs), (x, ramp_y(ze) + 0.002, ze), 0.012, 0.004, cyan))

    # ---- ball stop and feeder: bar with hazard bands, arms, solenoid
    px, py, pz = STOP_PIVOT
    stop.append(tube("StopBar", (-0.36, py, pz), (0.36, py, pz), 0.026, hw, sides=12))
    for index, x in enumerate((-0.24, 0.0, 0.24)):
        stop.append(tube("StopBand%d" % index, (x - 0.035, py, pz), (x + 0.035, py, pz), 0.0285, warn, sides=12))
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * 0.34, sign * 0.40))
        stop.append(box_span("StopArm" + tag, x0, x1, ramp_y(pz) - 0.01, py + 0.03, pz - 0.022, pz + 0.022, gun))
    stop.append(box_span("StopSolenoid", 0.42, 0.52, ramp_y(pz) - 0.02, ramp_y(pz) + 0.09, pz - 0.05, pz + 0.05, hw))

    # ---- ball gate: a mesh panel hinged along its top edge. Opening turns it a quarter turn toward the player
    # until it lies flat on two rest pads on top of the rails; the mesh pivot is the hinge line.
    gz = GATE_Z
    hy = ramp_y(gz) + GATE_H
    zb, zf = gz - 0.03, gz              # panel thickness; the front face is zb
    zm = gz - 0.015
    gate.append(box_span("GateTop", -0.41, 0.41, hy - 0.03, hy, zb, zf, hw))
    gate.append(box_span("GateBottom", -0.40, 0.40, hy - GATE_H, hy - GATE_H + 0.03, zb, zf, hw))
    for sign, tag in ((-1, "L"), (1, "R")):
        px0, px1 = sorted((sign * 0.31, sign * 0.40))
        gate.append(box_span("GatePost" + tag, px0, px1, hy - GATE_H, hy, zb, zf, hw))
    gate.append(box_span("GateStripe", -0.30, 0.30, hy - GATE_H + 0.007, hy - GATE_H + 0.023, zb - 0.004, zb, warn))
    for index in range(-5, 6):
        x = index * 0.055
        gate.append(tube("GateWireV%d" % (index + 5), (x, hy - GATE_H + 0.03, zm + 0.004), (x, hy - 0.03, zm + 0.004), 0.0045, m["mesh"], sides=6))
    for index in range(1, 4):
        y = hy - GATE_H + 0.03 + 0.05 * index
        gate.append(tube("GateWireH%d" % index, (-0.31, y, zm - 0.004), (0.31, y, zm - 0.004), 0.0045, m["mesh"], sides=6))

    # rest pads: raise the rails under the open panel so it lies flat on them, above the balls
    pad_z0, pad_z1 = gz - GATE_H - 0.04, gz + 0.03
    pad_low = ramp_y(pad_z0) + rail_h - 0.01
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * 0.34, sign * 0.42))
        P(box_span("GatePad" + tag, x0, x1, pad_low, hy, pad_z0, pad_z1, gun))

    # ---- rim: ring, bracket, under-glow
    ring = torus("RimRing", RIM, (0.0, 1.0, 0.0), RIM_MAJOR, RIM_TUBE, RIM_TUBE, m["rim"], 40, 10)
    rim.append(smooth(ring))
    rear = RIM[2] + RIM_MAJOR
    rim.append(box_span("RimBrace", -0.10, 0.10, RIM[1] - 0.017, RIM[1] + 0.017, rear - 0.03, 0.30, gun))
    for sign, tag in ((-1, "L"), (1, "R")):
        rim.append(box_span("RimArm" + tag, sign * 0.07 - 0.012, sign * 0.07 + 0.012, RIM[1] - 0.024, RIM[1] + 0.012, rear - 0.01, 0.30, hw))
    rim.append(torus("RimGlow", (RIM[0], RIM[1] - 0.030, RIM[2]), (0.0, 1.0, 0.0), RIM_MAJOR - 0.032, 0.004, 0.006, cyan, 40, 4))

    # ---- net: two crossing helices and rings, hung from the ring
    top_r, bottom_r, drop = 0.243, 0.115, 0.40
    y_top = RIM[1] - 0.010
    twist = math.radians(34.0)
    strands = 12
    for index in range(strands):
        base = 2.0 * math.pi * index / strands
        for sign, tag in ((1, "A"), (-1, "B")):
            points = []
            for step in range(5):
                t = step / 4.0
                r = top_r + (bottom_r - top_r) * t
                a = base + sign * twist * t
                points.append((RIM[0] + r * math.cos(a), y_top - drop * t, RIM[2] + r * math.sin(a)))
            for piece in cable("NetStrand%s%d_" % (tag, index), points, 0.0042, m["net"]):
                net.append(piece)
    for step in (1, 2, 3, 4):
        t = step / 4.0
        r = top_r + (bottom_r - top_r) * t
        net.append(torus("NetRing%d" % step, (RIM[0], y_top - drop * t, RIM[2]), (0.0, 1.0, 0.0), r, 0.0045, 0.0045, m["net"], 24, 4))

    # ---- START cap
    stx, sty, stz = BUTTON_SEAT
    button.append(tube("StartSkirt", (stx, sty + 0.006, stz), (stx, sty + 0.020, stz), 0.080, hw, sides=20))
    button.append(tube("StartCap", (stx, sty + 0.020, stz), (stx, sty + 0.048, stz), 0.068, m["button"], sides=20))
    button.append(tube("StartTop", (stx, sty + 0.048, stz), (stx, sty + 0.054, stz), 0.054, m["button"], sides=20))

    return {"machine": parts, "leds": leds, "rim": rim, "net": net, "button": button, "stop": stop, "gate": gate}


# --------------------------------------------------------------------------- previews

PREVIEW_VIEWS = (
    # name, camera, target, lens
    ("preview", (-3.6, 2.3, -7.4), (0.0, 1.3, -1.0), 32),
    ("preview_front", (0.0, 1.7, -7.2), (0.0, 1.4, -1.0), 34),
    ("preview_hoop", (0.9, 2.0, -2.2), (0.0, 1.85, 0.2), 36),
    ("preview_ramp", (-1.4, 2.2, -5.6), (0.0, 1.0, -2.0), 36),
    ("preview_console", (0.6, 1.5, -5.4), (0.1, 0.8, -3.2), 36),
    ("preview_side", (8.0, 1.4, -1.25), (0.0, 1.4, -1.25), 26),
)


def main():
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    clear_scene()
    mats = {
        "body": make_material("Body", BODY, 0.38, metallic=0.45),
        "gunmetal": make_material("Gunmetal", GUNMETAL, 0.30, metallic=0.85),
        "plinth": make_material("Plinth", PLINTH, 0.45, metallic=0.3),
        "screen": make_material("Screen", SCREEN, 0.22, emission=0.9),
        "display": make_material("Display", DISPLAY, 0.2, emission=0.3),
        "cyan": make_material("Cyan", CYAN, 0.18, emission=1.6),
        "orange": make_material("Orange", ORANGE, 0.18, emission=1.6),
        "hardware": make_material("Hardware", HARDWARE, 0.32, metallic=0.85),
        "warn": make_material("Warn", WARN, 0.4, emission=0.5),
        "button": make_material("Button", BUTTON, 0.25, emission=1.2),
        "ball": make_material("Ball", BALL, 0.18, metallic=0.9),
        "mesh": make_material("Mesh", BALL, 0.30, metallic=0.9),
        "net": make_material("Net", NET, 0.5),
        "rim": make_material("Rim", RIM_COLOR, 0.3, metallic=0.4, emission=0.4),
    }
    groups = build(mats)

    # one ball at the origin for export, six on the ramp for the previews
    ball_export = make_ball("Export", (0.0, 0.0, 0.0), mats)
    ramp_balls = []
    for row_index, row_z in enumerate(BALL_ROWS):
        for lane_index, lane_x in enumerate(BALL_LANES):
            ramp_balls.extend(make_ball("%d%d" % (row_index, lane_index), ball_centre(row_z, lane_x), mats))

    box_span("PreviewGround", -6.0, 6.0, -0.04, 0.0, -9.0, 4.0, make_material("Concrete", (0.20, 0.20, 0.21, 1.0), 0.85))
    add_preview_rig()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

    os.makedirs(OUT_DIR, exist_ok=True)
    for key, name, pivot in (
        ("machine", "Machine", None),
        ("leds", "Leds", None),
        ("rim", "Rim", RIM),
        ("net", "Net", RIM),
        ("button", "StartButton", BUTTON_SEAT),
        ("stop", "BallStop", STOP_PIVOT),
        ("gate", "Gate", GATE_PIVOT),
    ):
        piece = joined_copy(groups[key], pivot)
        piece.name = name + "Export"
        lows, highs = unity_bounds(piece)
        tris = sum(len(p.vertices) - 2 for p in piece.data.polygons)
        print(name.upper() + "_BOUNDS", [round(v, 3) for v in lows], [round(v, 3) for v in highs], "TRIS", tris)
        export_fbx(piece, out(name))
        bpy.data.objects.remove(piece, do_unlink=True)
    piece = joined_copy(ball_export, (0.0, 0.0, 0.0))
    piece.name = "RampBallExport"
    lows, highs = unity_bounds(piece)
    print("RAMPBALL_BOUNDS", [round(v, 3) for v in lows], [round(v, 3) for v in highs])
    export_fbx(piece, out("RampBall"))
    bpy.data.objects.remove(piece, do_unlink=True)
    for obj in ball_export:
        bpy.data.objects.remove(obj, do_unlink=True)

    render_preview(PREVIEW_VIEWS)
    print("WROTE", BLEND_PATH)


if __name__ == "__main__":
    main()
