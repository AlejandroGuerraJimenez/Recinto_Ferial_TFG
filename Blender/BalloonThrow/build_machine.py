"""Sci-fi dart challenge machine for the fairground booth.

Authored in Unity metres (Y up, front toward -Z), local to the machine root. The root sits at
BalloonThrowMachineLayout.MachinePosition (world 0, 0, 3.40), so the target grid lands where the old
gallery hung its bullseyes. The player stands on the foot plate at the front (local z -3.40).
Blender stores Z up, and the FBX export bakes that axis change so every piece lands on the root
without a rotation.

Separate FBXs, so the scripted pieces stay apart:
  Machine      static cabinet: arched casing, 3x3 target sockets, marquee, console, dart rack, lane, cables
  Leds         every cyan / orange trim strip, lamp, numeral and sign letter (emission states)
  Target       one LED-ring target, centre at the origin, face toward -Z. Unity hangs six of them on the grid
  Mine         one spiked mine, centre at the origin. Unity hangs three of them on the grid
  StartButton  the START cap. Pivot = where it seats on the console, press along local -Y
  Dart         one futuristic dart, grip at the origin, point toward +Z

Materials are repainted in Unity by lowercase name:
  body, gunmetal, plinth, screen, display, cyan, orange, hardware, warn, steel, lamp, lampb, startcap.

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
OUT_DIR = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models", "BalloonThrowMachine")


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
STEEL = (0.62, 0.64, 0.70, 1.0)
LAMP = (1.0, 0.12, 0.04, 1.0)
LAMP_B = (1.0, 0.50, 0.05, 1.0)
START_CAP = (0.30, 0.92, 1.0, 1.0)

# ---- layout. Keep these in sync with BalloonThrowMachineLayout / BalloonThrowMachineFactory.
GRID_X = (-0.55, 0.0, 0.55)       # target columns, left to right
GRID_Y = (0.95, 1.50, 2.05)       # target rows, bottom to top
MINE_CELLS = ((0, 2), (1, 1), (2, 2))   # (column, row) of the three mines; the other six cells hold targets
TARGET_R = 0.205                  # target housing radius; the Unity collider is 0.215
SOCKET_R = 0.262
CELL_Z = 0.0                      # target centre depth

CAB_FRONT = -0.30                 # front face of the pillars and the arch
CAB_BACK = 0.95
PLATE_Z = 0.10                    # back plate of the pocket the targets hang in
PLINTH_FRONT = CAB_FRONT - 0.12
OPEN_FLOOR = 0.62                 # floor of the pocket
SPRING_Y = 2.42                   # where the arch starts
INNER_R = 0.90                    # pocket half-width and arch inner radius
OUTER_R = 1.18                    # cabinet half-width and arch outer radius

MQ_FRONT = -0.26                  # marquee front face
HUD_CENTRE = (0.0, 3.77, -0.29)   # the live HUD text floats just in front of the marquee screen

CON_Y = 0.95                      # console top
CON_FRONT = -2.90
CON_BACK = -2.25
START_SEAT = (0.0, CON_Y, -2.55)
DART_SLOT_PITCH = 0.085
DART_SLOTS = tuple(0.375 + DART_SLOT_PITCH * i for i in range(8))   # one groove per throw; Unity puts a live dart in each
DART_SLOT_Y = 1.035               # a dart lies 3 mm above the closed hatch
DART_SLOT_Z = -2.76
RACK_TOP = CON_Y + 0.055
HATCH_HALF = 0.034                # half-width of the hole under every dart
HATCH_Z0, HATCH_Z1 = -2.84, -2.485
HATCH_Z = (HATCH_Z0 + HATCH_Z1) * 0.5
HATCH_Y = RACK_TOP - 0.003        # hinge height: the two leaves lie flush with the rack top
LEAF_W = HATCH_HALF - 0.0005      # each hole is closed by two leaves, hinged on its long edges, that swing down

LANE_END = PLINTH_FRONT           # the lane meets the cabinet plinth here
FOOT_Z0, FOOT_Z1 = -3.75, -3.05   # foot plate the player stands on
LAMP_COUNT = 7
LAMP_R = 0.66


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



# --------------------------------------------------------------------------- extra helpers for this machine

def arch_band(name, cy, r0, r1, a0, a1, z0, z1, material, segs=32):
    """Ring segment around the z axis, centred on (0, cy). Angles in degrees, 0 = +X, 90 = straight up."""
    verts = []
    for i in range(segs + 1):
        t = math.radians(a0 + (a1 - a0) * i / segs)
        c, s = math.cos(t), math.sin(t)
        for r, z in ((r0, z0), (r1, z0), (r1, z1), (r0, z1)):
            verts.append(U(r * c, cy + r * s, z))
    faces = []
    for i in range(segs):
        for k in range(4):
            k2 = (k + 1) % 4
            faces.append((i * 4 + k, i * 4 + k2, (i + 1) * 4 + k2, (i + 1) * 4 + k))
    faces.append((0, 1, 2, 3))
    faces.append((segs * 4 + 3, segs * 4 + 2, segs * 4 + 1, segs * 4))
    return new_object(name, verts, faces, material)


def cone(name, base, apex, radius, material, sides=8):
    a = U(*base)
    b = U(*apex)
    axis, u, v = axis_frame(b - a)
    verts = []
    for index in range(sides):
        angle = 2.0 * math.pi * index / sides
        verts.append(a + (u * math.cos(angle) + v * math.sin(angle)) * radius)
    verts.append(b)
    faces = [(index, (index + 1) % sides, sides) for index in range(sides)]
    faces.append(tuple(range(sides - 1, -1, -1)))
    return new_object(name, verts, faces, material)


def top_frame(material, x0, x1, z0, z1, y, tag, bar=0.010, height=0.004):
    """Closed rectangle lying on a horizontal surface at height y."""
    return [
        box_span(tag + "N", x0, x1, y, y + height, z1 - bar, z1, material),
        box_span(tag + "S", x0, x1, y, y + height, z0, z0 + bar, material),
        box_span(tag + "W", x0, x0 + bar, y, y + height, z0, z1, material),
        box_span(tag + "E", x1 - bar, x1, y, y + height, z0, z1, material),
    ]


def cell_centre(column, row):
    return (GRID_X[column], GRID_Y[row], CELL_Z)


def pol(radius, degrees):
    t = math.radians(degrees)
    return radius * math.cos(t), radius * math.sin(t)


# --------------------------------------------------------------------------- loose pieces

def make_target(centre, tag, m):
    """LED-ring target: steel housing, dark face, cyan outer ring, orange inner ring, numeral core."""
    cx, cy, cz = centre
    solid, glow = [], []
    solid.append(tube("TargetHousing" + tag, (cx, cy, cz), (cx, cy, cz + 0.03), TARGET_R, m["gunmetal"], sides=28))
    solid.append(tube("TargetFace" + tag, (cx, cy, cz - 0.018), (cx, cy, cz), 0.19, m["body"], sides=28))
    glow.append(torus("TargetRingOuter" + tag, (cx, cy, cz - 0.020), (0.0, 0.0, 1.0), 0.172, 0.008, 0.009, m["cyan"], 36, 5))
    glow.append(torus("TargetRingInner" + tag, (cx, cy, cz - 0.020), (0.0, 0.0, 1.0), 0.118, 0.006, 0.006, m["orange"], 32, 4))
    solid.append(tube("TargetCore" + tag, (cx, cy, cz - 0.030), (cx, cy, cz - 0.016), 0.095, m["display"], sides=24))
    glow.append(add_text("TargetScore" + tag, "10", (cx, cy, cz - 0.030), 0.10, m["cyan"], extrude=0.004))
    for index in range(4):
        x, y = pol(0.147, 45 + 90 * index)
        solid.append(box_span("TargetSensor%s%d" % (tag, index), cx + x - 0.010, cx + x + 0.010, cy + y - 0.010, cy + y + 0.010,
                              cz - 0.026, cz - 0.016, m["hardware"]))
    return solid, glow


def make_mine(centre, tag, m):
    """Spiked mine. Red lens toward the player (-Z), hazard band around it."""
    cx, cy, cz = centre
    solid, glow = [], []
    solid.append(smooth(uv_sphere("MineCore" + tag, centre, 0.118, m["gunmetal"], 22, 12)))
    directions = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1)]
    directions += [(sx, sy, 0) for sx in (-1, 1) for sy in (-1, 1)]
    directions += [(sx, sy, 1) for sx in (-1, 1) for sy in (-1, 1)]
    for index, d in enumerate(directions):
        length = math.sqrt(d[0] ** 2 + d[1] ** 2 + d[2] ** 2)
        n = (d[0] / length, d[1] / length, d[2] / length)
        base = (cx + n[0] * 0.100, cy + n[1] * 0.100, cz + n[2] * 0.100)
        apex = (cx + n[0] * 0.190, cy + n[1] * 0.190, cz + n[2] * 0.190)
        solid.append(cone("MineSpike%s%d" % (tag, index), base, apex, 0.026, m["hardware"], 8))
    solid.append(torus("MineBand" + tag, (cx, cy, cz - 0.02), (0.0, 0.0, 1.0), 0.112, 0.010, 0.009, m["warn"], 28, 5))
    glow.append(tube("MineLens" + tag, (cx, cy, cz - 0.104), (cx, cy, cz - 0.136), 0.050, m["lamp"], sides=16))
    glow.append(torus("MineLensRing" + tag, (cx, cy, cz - 0.112), (0.0, 0.0, 1.0), 0.062, 0.006, 0.006, m["orange"], 20, 4))
    return solid, glow


def make_dart(origin, tag, m):
    """Dart lying along +Z: steel tip, dark barrel, cyan grip rings, four fins."""
    ox, oy, oz = origin
    solid, glow = [], []
    solid.append(tube("DartBarrel" + tag, (ox, oy, oz), (ox, oy, oz + 0.17), 0.0135, m["gunmetal"], sides=12))
    solid.append(tube("DartShaft" + tag, (ox, oy, oz - 0.050), (ox, oy, oz), 0.008, m["hardware"], sides=8))
    solid.append(tube("DartTail" + tag, (ox, oy, oz - 0.066), (ox, oy, oz - 0.050), 0.011, m["hardware"], sides=8))
    solid.append(cone("DartTip" + tag, (ox, oy, oz + 0.17), (ox, oy, oz + 0.265), 0.012, m["steel"], 10))
    for index, z in enumerate((0.045, 0.070, 0.095)):
        glow.append(tube("DartGrip%s%d" % (tag, index), (ox, oy, oz + z), (ox, oy, oz + z + 0.008), 0.0165, m["cyan"], sides=12))
    glow.append(box_span("DartFinUp" + tag, ox - 0.002, ox + 0.002, oy - 0.027, oy + 0.027, oz - 0.082, oz - 0.012, m["orange"]))
    glow.append(box_span("DartFinSide" + tag, ox - 0.027, ox + 0.027, oy - 0.002, oy + 0.002, oz - 0.082, oz - 0.012, m["cyan"]))
    return solid, glow


def make_leaf(pivot, direction, tag, m, open_=False):
    """One hatch leaf. pivot = its hinge on the hole wall; direction +1 extends toward +X, -1 toward -X.
    Closed it lies flush with the rack top; open it hangs straight down along the wall."""
    px, py, pz = pivot
    z0, z1 = pz - (HATCH_Z1 - HATCH_Z0) * 0.5 + 0.002, pz + (HATCH_Z1 - HATCH_Z0) * 0.5 - 0.002
    solid, glow = [], []
    if not open_:
        xa, xb = sorted((px, px + direction * LEAF_W))
        solid.append(box_span("LeafPlate" + tag, xa, xb, py - 0.003, py + 0.003, z0, z1, m["gunmetal"]))
        xa, xb = sorted((px + direction * (LEAF_W - 0.004), px + direction * LEAF_W))
        glow.append(box_span("LeafEdge" + tag, xa, xb, py + 0.003, py + 0.0042, z0 + 0.012, z1 - 0.012, m["cyan"]))
    else:
        solid.append(box_span("LeafPlate" + tag, px - 0.003, px + 0.003, py - LEAF_W, py + 0.003, z0, z1, m["gunmetal"]))
        glow.append(box_span("LeafEdge" + tag, px + direction * 0.003, px + direction * 0.0042, py - LEAF_W, py - LEAF_W + 0.004, z0 + 0.012, z1 - 0.012, m["cyan"]))
    return solid, glow


# --------------------------------------------------------------------------- cabinet

def build(m):
    parts, leds, button = [], [], []
    P = parts.append
    L = leds.append
    body, gun, plinth, hw = m["body"], m["gunmetal"], m["plinth"], m["hardware"]
    cyan, orange, warn = m["cyan"], m["orange"], m["warn"]
    screen, display = m["screen"], m["display"]

    def px(items):
        for item in items:
            P(item)

    def lx(items):
        for item in items:
            L(item)

    face = CAB_FRONT

    # ---- cabinet base: plinth step, corner guards, kick strips
    P(box_span("CabBase", -1.30, 1.30, 0.0, 0.12, PLINTH_FRONT, CAB_BACK + 0.10, plinth))
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * 1.18, sign * 1.30))
        for zt, z0, z1 in (("F", PLINTH_FRONT, PLINTH_FRONT + 0.14), ("B", CAB_BACK - 0.04, CAB_BACK + 0.10)):
            P(box_span("CabGuard" + tag + zt, x0, x1, 0.0, 0.20, z0, z1, hw))
    L(front_strip("CabKick", -1.22, 1.22, 0.05, 0.09, PLINTH_FRONT, cyan, depth=0.014))
    L(front_strip("CabBaseAccent", -1.22, 1.22, 0.100, 0.110, PLINTH_FRONT, orange, depth=0.014))

    # ---- lower body: grilles, sensor panel
    P(box_span("CabLower", -OUTER_R, OUTER_R, 0.12, OPEN_FLOOR, CAB_FRONT, CAB_BACK, body))
    L(front_strip("CabLowerEdge", -1.14, 1.14, 0.585, 0.605, face, orange, depth=0.012))
    for tag, x0, x1 in (("L", -1.10, -0.32), ("R", 0.32, 1.10)):
        P(box_span("CabGrille%sBack" % tag, x0, x1, 0.20, 0.55, face - 0.008, face, plinth))
        for index in range(6):
            y = 0.215 + index * 0.054
            P(box_span("CabGrille%sSlat%d" % (tag, index), x0 + 0.03, x1 - 0.03, y, y + 0.024, face - 0.020, face - 0.008, hw))
        lx(frame_on_face(cyan, x0, x1, 0.20, 0.55, face, "CabGrille" + tag, bar=0.012))
    P(box_span("SensorPanel", -0.22, 0.22, 0.20, 0.55, face - 0.012, face, display))
    lx(frame_on_face(orange, -0.22, 0.22, 0.20, 0.55, face, "SensorFrame", bar=0.010))
    L(add_text("SensorLabel", "SENSORS", (0.0, 0.50, face - 0.012), 0.040, cyan, extrude=0.004))
    for index, height in enumerate((0.05, 0.09, 0.13, 0.08, 0.11)):
        x0 = -0.15 + index * 0.065
        L(box_span("SensorBar%d" % index, x0, x0 + 0.035, 0.24, 0.24 + height, face - 0.018, face - 0.012, cyan))
    px(rivet_corners("LowerRiv", -1.12, 1.12, 0.15, 0.57, face, hw))

    # ---- pillars: vents, display, lines, neon edges
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * INNER_R, sign * OUTER_R))
        P(box_span("Pillar" + tag, x0, x1, OPEN_FLOOR, SPRING_Y, CAB_FRONT, CAB_BACK, body))
        vx0, vx1 = sorted((sign * 0.945, sign * 1.135))
        P(box_span("Vent%sBack" % tag, vx0, vx1, 0.78, 1.42, face - 0.008, face, plinth))
        for index in range(8):
            y = 0.80 + index * 0.075
            P(box_span("Vent%sSlat%d" % (tag, index), vx0 + 0.02, vx1 - 0.02, y, y + 0.030, face - 0.020, face - 0.008, hw))
        lx(frame_on_face(cyan, vx0, vx1, 0.78, 1.42, face, "Vent" + tag, bar=0.010))
        ox0, ox1 = sorted((sign * 1.150, sign * 1.172))
        L(front_strip("PillarOuter" + tag, ox0, ox1, 0.70, 2.38, face, orange, depth=0.012))
        ix0, ix1 = sorted((sign * (INNER_R + 0.004), sign * (INNER_R + 0.030)))
        L(front_strip("PillarInner" + tag, ix0, ix1, OPEN_FLOOR + 0.02, SPRING_Y, face, cyan, depth=0.012))
        P(box_span("PillarLineA" + tag, x0, x1, 1.50, 1.516, face - 0.006, face, plinth))
        P(box_span("PillarLineB" + tag, x0, x1, 1.62, 1.636, face - 0.006, face, plinth))
        P(box_span("PillarScreen" + tag, vx0, vx1, 1.72, 2.20, face - 0.010, face, display))
        lx(frame_on_face(orange, vx0, vx1, 1.72, 2.20, face, "PillarScreenFrame" + tag, bar=0.010))
        for index, width in enumerate((0.15, 0.11, 0.17, 0.08, 0.13)):
            y = 1.78 + index * 0.078
            L(box_span("PillarBar%s%d" % (tag, index), vx0 + 0.015, vx0 + 0.015 + width, y, y + 0.022, face - 0.016, face - 0.010, cyan))
        for index in range(7):
            y = 0.95 + index * 0.085
            L(side_box("PillarVent%s%d" % (tag, index), sign, sign * OUTER_R, 0.012, y, y + 0.032, 0.22, 0.78, hw))
        P(side_box("PillarSidePlate" + tag, sign, sign * OUTER_R, 0.010, 1.62, 2.30, 0.20, 0.80, plinth))
        L(side_box("PillarSideStripe" + tag, sign, sign * OUTER_R, 0.014, 0.66, 0.70, 0.0, CAB_BACK - 0.04, cyan))

    # ---- arch, trims, projectors
    P(arch_band("ArchBody", SPRING_Y, INNER_R, OUTER_R, 0, 180, CAB_FRONT, CAB_BACK, body, 40))
    L(arch_band("ArchTrimInner", SPRING_Y, INNER_R + 0.004, INNER_R + 0.030, 0, 180, face - 0.012, face + 0.004, cyan, 40))
    L(arch_band("ArchTrimOuter", SPRING_Y, OUTER_R - 0.030, OUTER_R - 0.008, 0, 180, face - 0.012, face + 0.004, orange, 40))
    P(arch_band("ArchLine", SPRING_Y, 1.035, 1.047, 0, 180, face - 0.006, face + 0.002, plinth, 40))
    for degrees, tag in ((62, "A"), (118, "B")):
        x, y = pol(INNER_R, degrees)
        dx, dy = -math.cos(math.radians(degrees)), -math.sin(math.radians(degrees))
        start = (x, SPRING_Y + y, -0.12)
        end = (x + dx * 0.11, SPRING_Y + y + dy * 0.11, -0.12)
        lens = (x + dx * 0.122, SPRING_Y + y + dy * 0.122, -0.12)
        P(tube("Projector" + tag, start, end, 0.042, hw, sides=12))
        P(tube("ProjectorCollar" + tag, (x + dx * 0.03, SPRING_Y + y + dy * 0.03, -0.12),
               (x + dx * 0.05, SPRING_Y + y + dy * 0.05, -0.12), 0.050, gun, sides=12))
        L(tube("ProjectorLens" + tag, end, lens, 0.032, cyan, sides=12))

    # ---- pocket back plate and dome
    outline = [(-INNER_R, OPEN_FLOOR), (INNER_R, OPEN_FLOOR), (INNER_R, SPRING_Y)]
    for step in range(1, 24):
        x, y = pol(INNER_R, 7.5 * step)
        outline.append((x, SPRING_Y + y))
    outline.append((-INNER_R, SPRING_Y))
    P(prism_2d("BackPlate", outline, PLATE_Z, CAB_BACK, plinth))
    P(box_span("PocketFloor", -INNER_R, INNER_R, OPEN_FLOOR - 0.004, OPEN_FLOOR + 0.012, CAB_FRONT, PLATE_Z, gun))
    L(box_span("PocketFloorLine", -INNER_R + 0.03, INNER_R - 0.03, OPEN_FLOOR + 0.012, OPEN_FLOOR + 0.018, CAB_FRONT + 0.02, CAB_FRONT + 0.05, cyan))
    L(arch_band("DomeTrimCyan", SPRING_Y, 0.795, 0.812, 0, 180, PLATE_Z - 0.010, PLATE_Z + 0.004, cyan, 40))
    L(arch_band("DomeTrimOrange", SPRING_Y, 0.490, 0.504, 0, 180, PLATE_Z - 0.010, PLATE_Z + 0.004, orange, 40))

    # ---- seven lamps in the dome
    for index in range(LAMP_COUNT):
        degrees = 20 + index * 140.0 / (LAMP_COUNT - 1)
        x, y = pol(LAMP_R, degrees)
        y += SPRING_Y
        P(torus("LampRing%d" % index, (x, y, PLATE_Z - 0.012), (0.0, 0.0, 1.0), 0.052, 0.010, 0.008, hw, 18, 4))
        L(tube("Lamp%d" % index, (x, y, PLATE_Z - 0.002), (x, y, PLATE_Z - 0.030), 0.044,
               m["lamp"] if index % 2 == 0 else m["lampb"], sides=16))
        sx, sy = pol(0.575, degrees)
        P(box_span("LampSensor%d" % index, sx - 0.013, sx + 0.013, SPRING_Y + sy - 0.013, SPRING_Y + sy + 0.013,
                   PLATE_Z - 0.014, PLATE_Z, hw))

    # ---- the 3x3 target grid: sockets, bezels, LED rings, stems, sensors
    for row in range(3):
        for column in range(3):
            cx, cy, _ = cell_centre(column, row)
            tag = "%d%d" % (column, row)
            P(tube("Socket" + tag, (cx, cy, PLATE_Z - 0.015), (cx, cy, PLATE_Z), SOCKET_R, plinth, sides=28))
            P(torus("Bezel" + tag, (cx, cy, 0.05), (0.0, 0.0, 1.0), 0.245, 0.030, 0.016, gun, 28, 6))
            L(torus("CellLed" + tag, (cx, cy, 0.026), (0.0, 0.0, 1.0), 0.226, 0.005, 0.006, cyan, 32, 4))
            P(tube("Stem" + tag, (cx, cy, 0.028), (cx, cy, PLATE_Z - 0.010), 0.035, hw, sides=10))
            for k in range(4):
                x, y = pol(0.245, 90 * k)
                P(box_span("CellSensor%s%d" % (tag, k), cx + x - 0.016, cx + x + 0.016, cy + y - 0.016, cy + y + 0.016, 0.0, 0.05, hw))

    # ---- wiring between the cells
    for index, y in enumerate((1.225, 1.775)):
        P(tube("ConduitH%d" % index, (-0.88, y, 0.082), (0.88, y, 0.082), 0.009, hw, sides=6))
    for sign, tag in ((-1, "L"), (1, "R")):
        x = sign * 0.868
        P(tube("ConduitV" + tag, (x, OPEN_FLOOR + 0.04, 0.078), (x, SPRING_Y, 0.078), 0.014, hw, sides=8))
        for index, y in enumerate((0.90, 1.40, 1.90)):
            L(tube("ConduitBand%s%d" % (tag, index), (x, y, 0.078), (x, y + 0.024, 0.078), 0.019, cyan, sides=8))

    # ---- marquee: sign, live screen, wings, standoffs, antennas
    P(box_span("MarqueeBody", -0.80, 0.80, 3.52, 4.24, MQ_FRONT, 0.45, body))
    P(box_span("SignPlate", -0.74, 0.74, 3.97, 4.20, MQ_FRONT - 0.010, MQ_FRONT, display))
    lx(frame_on_face(orange, -0.74, 0.74, 3.97, 4.20, MQ_FRONT, "SignFrame", bar=0.014))
    L(add_text("SignText", "DART CHALLENGE", (0.0, 4.085, MQ_FRONT - 0.010), 0.155, cyan, extrude=0.012))
    P(box_span("HudScreen", -0.60, 0.60, 3.60, 3.94, MQ_FRONT - 0.010, MQ_FRONT, display))
    lx(frame_on_face(cyan, -0.60, 0.60, 3.60, 3.94, MQ_FRONT, "HudFrame", bar=0.014))
    L(front_strip("MarqueeUnder", -0.76, 0.76, 3.525, 3.55, MQ_FRONT, orange, depth=0.012))
    for sign, tag, label in ((-1, "L", "SCORE"), (1, "R", "TIME")):
        wx0, wx1 = sorted((sign * 0.80, sign * 1.12))
        P(box_span("Wing" + tag, wx0, wx1, 3.60, 3.96, MQ_FRONT, 0.10, body))
        sx0, sx1 = sorted((sign * 0.84, sign * 1.08))
        P(box_span("WingScreen" + tag, sx0, sx1, 3.64, 3.92, MQ_FRONT - 0.010, MQ_FRONT, display))
        lx(frame_on_face(orange, sx0, sx1, 3.64, 3.92, MQ_FRONT, "WingFrame" + tag, bar=0.008))
        L(add_text("WingLabel" + tag, label, (sign * 0.96, 3.875, MQ_FRONT - 0.010), 0.045, cyan, extrude=0.004))
        for index, height in enumerate((0.05, 0.09, 0.13, 0.07, 0.11)):
            bx = sign * (0.875 + index * 0.040)
            L(box_span("WingBar%s%d" % (tag, index), bx - 0.013, bx + 0.013, 3.68, 3.68 + height, MQ_FRONT - 0.016, MQ_FRONT - 0.010, cyan))
        P(tube("WingStrut" + tag, (sign * 0.95, 3.60, -0.10), (sign * 0.95, 3.10, -0.10), 0.030, hw, sides=8))
        P(tube("MarqueeStandoff" + tag, (sign * 0.72, 3.52, 0.10), (sign * 0.72, 3.34, 0.10), 0.030, hw, sides=8))
        P(tube("Antenna" + tag, (sign * 0.70, 4.24, 0.20), (sign * 0.70, 4.56, 0.20), 0.012, hw, sides=6))
        L(uv_sphere("AntennaTip" + tag, (sign * 0.70, 4.58, 0.20), 0.030, orange, 12, 8))

    # ---- lane: floor, rails, guide lines
    P(box_span("LaneFloor", -1.10, 1.10, 0.0, 0.05, CON_BACK, LANE_END, gun))
    for x, tag in ((-0.60, "L"), (0.60, "R")):
        L(box_span("LaneLine" + tag, x - 0.012, x + 0.012, 0.05, 0.056, CON_BACK + 0.12, LANE_END - 0.02, cyan))
    for index in range(7):
        z0 = CON_BACK + 0.25 + index * 0.24
        L(box_span("LaneDash%d" % index, -0.015, 0.015, 0.05, 0.056, z0, z0 + 0.12, orange))
    for sign, tag in ((-1, "L"), (1, "R")):
        x0, x1 = sorted((sign * 1.10, sign * 1.18))
        P(box_span("Rail" + tag, x0, x1, 0.05, 0.42, CON_BACK + 0.10, LANE_END, body))
        P(box_span("RailCap" + tag, x0 - 0.01 * sign, x1 + 0.01 * sign, 0.42, 0.45, CON_BACK + 0.10, LANE_END, gun))
        cx0, cx1 = sorted((sign * 1.11, sign * 1.17))
        L(box_span("RailGlow" + tag, cx0, cx1, 0.45, 0.456, CON_BACK + 0.12, LANE_END - 0.02, cyan))
        L(side_box("RailInner" + tag, -sign, sign * 1.10, 0.012, 0.12, 0.14, CON_BACK + 0.14, LANE_END - 0.04, orange))
        for index in range(5):
            z = CON_BACK + 0.30 + index * 0.35
            P(tube("RailPost%s%d" % (tag, index), (sign * 1.14, 0.42, z), (sign * 1.14, 0.47, z), 0.020, hw, sides=8))

    # ---- thick cables from the cabinet to the console
    for x, r, tag in ((-0.55, 0.035, "A"), (0.55, 0.035, "B"), (0.0, 0.022, "C")):
        floor = 0.05 + r
        zs = [PLINTH_FRONT - 0.10, -0.80, -1.10, -1.45, -1.80, -2.05]
        points = [(x, floor, PLINTH_FRONT + 0.04), (x, floor, PLINTH_FRONT - 0.10)]
        for index, z in enumerate(zs[1:]):
            points.append((x + (0.05 if index % 2 == 0 else -0.05) * (1 if x >= 0 else -1), floor, z))
        points += [(x, floor, CON_BACK + 0.20), (x, floor, CON_BACK + 0.06)]
        px(cable("Cable" + tag, points, r, hw))
        for index, z in enumerate((-0.95, -1.62)):
            P(tube("CableClamp%s%d" % (tag, index), (x, floor, z), (x, floor, z + 0.05), r + 0.010, warn, sides=10))

    # ---- console
    P(box_span("ConPlinth", -1.26, 1.26, 0.0, 0.12, CON_FRONT - 0.10, CON_BACK + 0.10, plinth))
    P(box_span("ConBody", -OUTER_R, OUTER_R, 0.12, 0.91, CON_FRONT, CON_BACK, body))
    P(box_span("ConTop", -OUTER_R, OUTER_R, 0.91, CON_Y, CON_FRONT, CON_BACK, gun))
    L(front_strip("ConTopEdge", -1.16, 1.16, 0.915, 0.945, CON_FRONT, orange, depth=0.012))
    L(front_strip("ConKick", -1.22, 1.22, 0.05, 0.09, CON_FRONT - 0.10, cyan, depth=0.014))
    L(front_strip("ConAccent", -1.22, 1.22, 0.100, 0.110, CON_FRONT - 0.10, orange, depth=0.014))
    cf = CON_FRONT
    for tag, x0, x1 in (("L", -1.12, -0.72), ("R", 0.72, 1.12)):
        P(box_span("ConGrille%sBack" % tag, x0, x1, 0.20, 0.80, cf - 0.008, cf, plinth))
        for index in range(9):
            y = 0.215 + index * 0.064
            P(box_span("ConGrille%sSlat%d" % (tag, index), x0 + 0.03, x1 - 0.03, y, y + 0.030, cf - 0.020, cf - 0.008, hw))
        lx(frame_on_face(cyan, x0, x1, 0.20, 0.80, cf, "ConGrille" + tag, bar=0.012))
    # card reader
    P(box_span("ReaderBack", -0.62, -0.20, 0.30, 0.80, cf - 0.012, cf, plinth))
    lx(frame_on_face(cyan, -0.62, -0.20, 0.30, 0.80, cf, "ReaderFrame", bar=0.010))
    P(box_span("ReaderDisplay", -0.58, -0.24, 0.62, 0.74, cf - 0.020, cf - 0.012, display))
    L(add_text("ReaderText", "READY", (-0.41, 0.68, cf - 0.020), 0.040, cyan, extrude=0.004))
    P(box_span("CardSlot", -0.56, -0.26, 0.50, 0.535, cf - 0.022, cf - 0.012, hw))
    L(box_span("CardLip", -0.55, -0.27, 0.535, 0.541, cf - 0.024, cf - 0.020, cyan))
    for index, lamp in enumerate((cyan, orange, cyan)):
        x0 = -0.56 + index * 0.10
        L(box_span("ReaderLamp%d" % index, x0, x0 + 0.06, 0.38, 0.40, cf - 0.022, cf - 0.012, lamp))
    L(add_text("LabelCard", "CARD", (-0.41, 0.835, cf), 0.040, cyan, extrude=0.004))
    # coin unit
    P(box_span("CoinBack", 0.20, 0.62, 0.30, 0.80, cf - 0.012, cf, plinth))
    lx(frame_on_face(orange, 0.20, 0.62, 0.30, 0.80, cf, "CoinFrame", bar=0.010))
    P(box_span("CoinSlot", 0.39, 0.43, 0.56, 0.72, cf - 0.022, cf - 0.012, hw))
    P(box_span("CoinLamp", 0.34, 0.48, 0.745, 0.760, cf - 0.020, cf - 0.012, warn))
    P(box_span("CoinCup", 0.34, 0.48, 0.34, 0.45, cf - 0.044, cf - 0.012, hw))
    P(box_span("CoinCupDark", 0.37, 0.45, 0.36, 0.43, cf - 0.046, cf - 0.044, plinth))
    L(add_text("LabelCoin", "COIN", (0.41, 0.835, cf), 0.040, cyan, extrude=0.004))
    px(rivet_corners("ConRiv", -1.14, 1.14, 0.16, 0.84, cf, hw))

    # ---- console top: haptic screens, pilot lamps, START collar
    for index, (x0, x1) in enumerate(((-1.02, -0.62), (-0.54, -0.22))):
        P(box_span("HapticScreen%d" % index, x0, x1, CON_Y, CON_Y + 0.004, -2.82, -2.48, screen))
        lx(top_frame(cyan, x0, x1, -2.82, -2.48, CON_Y + 0.004, "HapticFrame%d" % index))
        for bar in range(3):
            z = -2.76 + bar * 0.08
            L(box_span("HapticBar%d_%d" % (index, bar), x0 + 0.04, x0 + 0.04 + 0.08 + 0.07 * ((bar + index) % 3), CON_Y + 0.004, CON_Y + 0.007, z, z + 0.025, cyan))
    sx, sy, sz = START_SEAT
    P(tube("StartCollar", (sx, CON_Y - 0.004, sz), (sx, CON_Y + 0.014, sz), 0.108, hw, sides=20))
    L(torus("StartRing", (sx, CON_Y + 0.015, sz), (0.0, 1.0, 0.0), 0.098, 0.005, 0.009, cyan, 32, 5))
    L(add_text_flat("LabelStart", "START", (sx, CON_Y + 0.003, sz - 0.150), 0.055, cyan))
    for index, lamp in enumerate((cyan, orange, cyan)):
        x = -0.12 + index * 0.12
        L(tube("PilotLamp%d" % index, (x, CON_Y - 0.002, -2.36), (x, CON_Y + 0.012, -2.36), 0.016, lamp, sides=12))
    for index, (x, z) in enumerate(((-1.10, -2.84), (1.10, -2.84), (-1.10, -2.31), (1.10, -2.31))):
        P(tube("TopBolt%d" % index, (x, CON_Y, z), (x, CON_Y + 0.010, z), 0.013, hw, sides=6))

    # ---- dart rack on the right of the console: eight grooves, one per throw. The darts themselves are live objects in Unity.
    rx0, rx1 = DART_SLOTS[0] - DART_SLOT_PITCH * 0.5 - 0.01, DART_SLOTS[-1] + DART_SLOT_PITCH * 0.5 + 0.01
    rz0, rz1 = -2.86, -2.40
    # the base is a slab with one hole under every dart: the darts wait below the console top and rise through them
    P(box_span("RackFront", rx0, rx1, CON_Y, RACK_TOP, rz0, HATCH_Z0, gun))
    P(box_span("RackRear", rx0, rx1, CON_Y, RACK_TOP, HATCH_Z1, rz1, gun))
    edges = [rx0] + [x + s * HATCH_HALF for x in DART_SLOTS for s in (-1, 1)] + [rx1]
    for index in range(len(DART_SLOTS) + 1):
        P(box_span("RackStrip%d" % index, edges[2 * index], edges[2 * index + 1], CON_Y, RACK_TOP, HATCH_Z0, HATCH_Z1, gun))
    for index, x in enumerate(DART_SLOTS):
        P(box_span("RackPit%d" % index, x - HATCH_HALF, x + HATCH_HALF, CON_Y + 0.001, CON_Y + 0.003, HATCH_Z0, HATCH_Z1, display))
        L(box_span("RackPitLight%d" % index, x - 0.003, x + 0.003, CON_Y + 0.003, CON_Y + 0.0045, HATCH_Z0 + 0.02, HATCH_Z1 - 0.02, cyan))
    P(box_span("RackBack", rx0, rx1, CON_Y + 0.055, CON_Y + 0.14, rz1 - 0.04, rz1, plinth))
    L(box_span("RackGlow", rx0 + 0.01, rx1 - 0.01, CON_Y + 0.14, CON_Y + 0.148, rz1 - 0.035, rz1 - 0.005, cyan))
    for index in range(len(DART_SLOTS) + 1):
        x = DART_SLOTS[0] - DART_SLOT_PITCH * 0.5 + index * DART_SLOT_PITCH
        P(box_span("RackDivider%d" % index, x - 0.005, x + 0.005, CON_Y + 0.055, CON_Y + 0.105, rz0 + 0.02, rz1 - 0.04, hw))
    L(add_text_flat("LabelDarts", "DARTS", ((rx0 + rx1) * 0.5, CON_Y + 0.003, -2.875), 0.032, cyan))

    # ---- foot plate: diamond plate, neon border
    P(box_span("FootPlate", -0.55, 0.55, 0.0, 0.04, FOOT_Z0, FOOT_Z1, gun))
    L(box_span("FootBorderFront", -0.55, 0.55, 0.04, 0.046, FOOT_Z0, FOOT_Z0 + 0.025, cyan))
    L(box_span("FootBorderBack", -0.55, 0.55, 0.04, 0.046, FOOT_Z1 - 0.025, FOOT_Z1, orange))
    for column in range(10):
        for rib_row in range(6):
            x = -0.45 + column * 0.10
            z = FOOT_Z0 + 0.075 + rib_row * 0.105
            d = 0.035 if (column + rib_row) % 2 == 0 else -0.035
            P(oriented_box("Diamond%d_%d" % (column, rib_row), (x - 0.035, 0.044, z - d), (x + 0.035, 0.044, z + d), 0.012, 0.010, hw))

    # ---- START cap
    stx, sty, stz = START_SEAT
    button.append(tube("StartSkirt", (stx, sty + 0.006, stz), (stx, sty + 0.020, stz), 0.080, hw, sides=24))
    button.append(tube("StartCap", (stx, sty + 0.020, stz), (stx, sty + 0.048, stz), 0.068, m["startcap"], sides=24))
    button.append(tube("StartTop", (stx, sty + 0.048, stz), (stx, sty + 0.054, stz), 0.054, m["startcap"], sides=24))

    return {"machine": parts, "leds": leds, "button": button}


# --------------------------------------------------------------------------- previews

def add_preview_rig():
    scene = bpy.context.scene
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    if background is not None:
        background.inputs["Color"].default_value = (0.45, 0.68, 0.9, 1.0)
        background.inputs["Strength"].default_value = 1.1
    scene.world = world

    bpy.ops.object.light_add(type="SUN", location=unity_to_blender(-2.5, 6.0, -5.0))
    sun = bpy.context.active_object
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(52), 0.0, math.radians(35))

    bpy.ops.object.light_add(type="AREA", location=unity_to_blender(-3.0, 2.0, -4.0))
    kicker = bpy.context.active_object
    kicker.data.energy = 600.0
    kicker.data.color = (0.35, 0.86, 1.0)
    kicker.data.size = 2.0
    kicker.rotation_euler = (math.radians(75), 0.0, math.radians(50))
    bpy.ops.object.light_add(type="AREA", location=unity_to_blender(1.0, 2.2, -4.5))
    fill = bpy.context.active_object
    fill.data.energy = 250.0
    fill.data.color = (1.0, 0.75, 0.5)
    fill.data.size = 2.0
    fill.rotation_euler = (math.radians(90), 0.0, 0.0)

    bpy.ops.object.camera_add(location=(0.0, 0.0, 0.0))
    camera = bpy.context.active_object
    camera.data.clip_start = 0.05
    camera.data.clip_end = 60.0
    bpy.context.scene.camera = camera
    scene.view_settings.view_transform = "Standard"


PREVIEW_VIEWS = (
    # name, camera, target, lens
    ("preview", (-5.2, 2.6, -8.8), (0.0, 1.9, -0.8), 32),
    ("preview_front", (0.0, 2.0, -7.6), (0.0, 2.1, 0.0), 36),
    ("preview_cabinet", (-1.0, 1.9, -3.4), (0.0, 2.3, 0.0), 40),
    ("preview_console", (0.4, 1.7, -4.0), (0.2, 0.95, -2.6), 46),
    ("preview_marquee", (0.0, 3.4, -3.2), (0.0, 3.8, 0.0), 40),
    ("preview_side", (9.0, 1.9, -1.4), (0.0, 1.9, -1.4), 24),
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
        "steel": make_material("Steel", STEEL, 0.20, metallic=0.95),
        "lamp": make_material("Lamp", LAMP, 0.18, emission=2.0),
        "lampb": make_material("LampB", LAMP_B, 0.18, emission=2.0),
        "startcap": make_material("StartCap", START_CAP, 0.25, emission=1.4),
    }
    groups = build(mats)

    # one of each loose piece at the origin for export, then the placed copies for the previews
    target_solid, target_glow = make_target((0.0, 0.0, 0.0), "Export", mats)
    mine_solid, mine_glow = make_mine((0.0, 0.0, 0.0), "Export", mats)
    dart_solid, dart_glow = make_dart((0.0, 0.0, 0.0), "Export", mats)
    groups["target"] = target_solid + target_glow
    groups["mine"] = mine_solid + mine_glow
    groups["dart"] = dart_solid + dart_glow
    leaf_solid, leaf_glow = make_leaf((0.0, 0.0, 0.0), 1, "Export", mats)
    groups["leaf"] = leaf_solid + leaf_glow


    box_span("PreviewGround", -9.0, 9.0, -0.04, 0.0, -11.0, 6.0, make_material("Concrete", (0.20, 0.20, 0.21, 1.0), 0.85))
    add_preview_rig()

    os.makedirs(OUT_DIR, exist_ok=True)
    for key, name, pivot in (
        ("machine", "Machine", None),
        ("leds", "Leds", None),
        ("target", "Target", (0.0, 0.0, 0.0)),
        ("mine", "Mine", (0.0, 0.0, 0.0)),
        ("button", "StartButton", START_SEAT),
        ("dart", "Dart", (0.0, 0.0, 0.0)),
        ("leaf", "HatchLeaf", (0.0, 0.0, 0.0)),
    ):
        # the placed copies stay in the blend; the loose export pieces are exported and then dropped
        parts = groups[key]
        piece = joined_copy(parts, pivot)
        piece.name = name + "Export"
        lows, highs = unity_bounds(piece)
        tris = sum(len(p.vertices) - 2 for p in piece.data.polygons)
        print(name.upper() + "_BOUNDS", [round(v, 3) for v in lows], [round(v, 3) for v in highs], "TRIS", tris)
        export_fbx(piece, out(name))
        bpy.data.objects.remove(piece, do_unlink=True)

    for key in ("target", "mine", "dart", "leaf"):
        for obj in groups[key]:
            bpy.data.objects.remove(obj, do_unlink=True)

    # Previews only: the targets and mines sit in their cells and a dart lies in every groove. They are NOT in Machine.fbx;
    # Unity hangs the real ones there.
    for row in range(3):
        for column in range(3):
            centre = cell_centre(column, row)
            tag = "%d%d" % (column, row)
            if (column, row) in MINE_CELLS:
                make_mine(centre, "Cell" + tag, mats)
            else:
                make_target(centre, "Cell" + tag, mats)
    # slot 0 is caught mid-deploy: hatch open, the dart half way up. The rest are closed with a dart lying on them.
    for index, x in enumerate(DART_SLOTS):
        opened = index == 0
        for side, direction in ((-1, 1), (1, -1)):
            make_leaf((x + side * HATCH_HALF, HATCH_Y, HATCH_Z), direction, "P%d%d" % (index, side), mats, open_=opened)
        make_dart((x, DART_SLOT_Y - (0.045 if opened else 0.0), DART_SLOT_Z), "Live%d" % index, mats)

    sign = [o for o in bpy.data.objects if o.name.startswith("SignText")]
    for obj in sign:
        lows, highs = unity_bounds(obj)
        print("SIGN_BOUNDS", [round(v, 3) for v in lows], [round(v, 3) for v in highs])

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    render_preview(PREVIEW_VIEWS)
    print("WROTE", BLEND_PATH)


if __name__ == "__main__":
    main()
