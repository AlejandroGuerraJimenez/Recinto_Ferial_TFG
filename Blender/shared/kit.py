"""Shared Blender helpers for the fairground model scripts (Ferris wheel, ticket booth).

Everything is authored in Unity metres (Y up). Blender stores Z up, and Unity imports the FBX with X
mirrored, so a Unity point (x, y, z) becomes Blender (-x, -z, y). The FBX export bakes the axis
change, which means a piece authored here lands in Unity without any rotation.

Geometry is collected in a Group (plain vertex and face lists, one material slot per key) and turned
into a single mesh object only once, so a model with thousands of beams stays fast to build and to
join. Never call transform_apply(scale=True) on these objects: in Blender 5.2 it also bakes the location.
"""

import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

import zfix

# Coplanar faces of different materials are pulled this far apart on export (see zfix.py). Big models raise it.
ZFIGHT_EPS = 0.002


def unity_to_blender(x, y, z):
    return (-x, -z, y)


def U(x, y, z):
    return Vector(unity_to_blender(x, y, z))


def to_unity(vector):
    return (-vector.x, vector.z, -vector.y)


BOX_FACES = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (0, 4, 7, 3), (1, 2, 6, 5)]
PRISM_FACES = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.lights, bpy.data.cameras):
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


def axis_frame(axis, hint=None):
    """Orthonormal frame (axis, u, v) in Blender space. hint picks the side u points to."""
    axis = Vector(axis).normalized()
    if hint is None:
        hint = Vector((0.0, 0.0, 1.0)) if abs(axis.z) < 0.9 else Vector((1.0, 0.0, 0.0))
    u = axis.cross(hint)
    if u.length < 1e-6:
        u = axis.cross(Vector((1.0, 0.0, 0.0)) if abs(axis.x) < 0.9 else Vector((0.0, 1.0, 0.0)))
    u.normalize()
    v = axis.cross(u).normalized()
    return axis, u, v


def tris_of(points):
    """Triangulation of a simple (possibly concave) 2D polygon."""
    poly = [Vector((p[0], p[1], 0.0)) for p in points]
    return tessellate_polygon([poly])


class Group:
    """One exported mesh: vertex and face lists plus a material slot per key."""

    def __init__(self, name, materials):
        self.name = name
        self.materials = materials
        self.keys = []
        self.verts = []
        self.faces = []
        self.face_slot = []

    # ------------------------------------------------------------------ raw

    def _slot(self, key):
        if key not in self.materials:
            raise KeyError("Unknown material key: " + key)
        if key not in self.keys:
            self.keys.append(key)
        return self.keys.index(key)

    def add(self, key, verts, faces):
        slot = self._slot(key)
        base = len(self.verts)
        self.verts.extend((v[0], v[1], v[2]) for v in verts)
        for face in faces:
            self.faces.append(tuple(base + index for index in face))
            self.face_slot.append(slot)

    def merge(self, other):
        """Append another group (same material table)."""
        for face, slot in zip(other.faces, other.face_slot):
            key = other.keys[slot]
            self.faces.append(tuple(self.verts.__len__() + index for index in face))
            self.face_slot.append(self._slot(key))
        self.verts.extend(other.verts)

    # ------------------------------------------------------------------ shapes (Unity metres)

    def box(self, key, x0, x1, y0, y1, z0, z1):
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
        self.add(key, verts, BOX_FACES)

    def beam_b(self, key, a, b, width_u, width_v=None, hint=None, extend=0.0):
        """Rectangular bar between two Blender-space points."""
        a = Vector(a)
        b = Vector(b)
        axis, u, v = axis_frame(b - a, hint)
        a = a - axis * extend
        b = b + axis * extend
        wv = width_u if width_v is None else width_v
        verts = []
        for point in (a, b):
            for su, sv in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                verts.append(point + u * (su * width_u * 0.5) + v * (sv * wv * 0.5))
        self.add(key, verts, PRISM_FACES)

    def beam(self, key, start, end, width_u, width_v=None, hint=None, extend=0.0):
        """Rectangular bar between two Unity points. hint (Unity vector) picks the side width_u runs along."""
        hint_b = None if hint is None else Vector(unity_to_blender(*hint))
        self.beam_b(key, U(*start), U(*end), width_u, width_v, hint_b, extend)

    def tube_b(self, key, a, b, radius, sides=8, extend=0.0, radius_b=None):
        a = Vector(a)
        b = Vector(b)
        axis, u, v = axis_frame(b - a)
        a = a - axis * extend
        b = b + axis * extend
        rb = radius if radius_b is None else radius_b
        verts = []
        for point, r in ((a, radius), (b, rb)):
            for index in range(sides):
                angle = 2.0 * math.pi * index / sides
                verts.append(point + (u * math.cos(angle) + v * math.sin(angle)) * r)
        faces = []
        for index in range(sides):
            nxt = (index + 1) % sides
            faces.append((index, nxt, sides + nxt, sides + index))
        faces.append(tuple(range(sides)))
        faces.append(tuple(range(2 * sides - 1, sides - 1, -1)))
        self.add(key, verts, faces)

    def tube(self, key, start, end, radius, sides=8, extend=0.0, radius_end=None):
        self.tube_b(key, U(*start), U(*end), radius, sides, extend, radius_end)

    def torus(self, key, center, axis_unity, major, axial, radial, major_segments=16, minor_segments=6):
        """Ring around an axis. axial and radial are the two minor radii."""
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
        self.add(key, verts, faces)

    def sphere(self, key, center, radius, segments=16, rings=10, scale=(1.0, 1.0, 1.0)):
        """UV sphere with its poles on the Unity Y axis."""
        verts = []
        cx, cy, cz = center
        sx, sy, sz = scale
        verts.append(unity_to_blender(cx, cy + radius * sy, cz))
        for ring in range(1, rings):
            polar = math.pi * ring / rings
            ring_r = math.sin(polar)
            height = math.cos(polar)
            for index in range(segments):
                azimuth = 2.0 * math.pi * index / segments
                verts.append(unity_to_blender(
                    cx + radius * sx * ring_r * math.cos(azimuth),
                    cy + radius * sy * height,
                    cz + radius * sz * ring_r * math.sin(azimuth),
                ))
        verts.append(unity_to_blender(cx, cy - radius * sy, cz))
        faces = []
        for index in range(segments):
            faces.append((0, 1 + index, 1 + (index + 1) % segments))
        for ring in range(rings - 2):
            top = 1 + ring * segments
            bottom = top + segments
            for index in range(segments):
                nxt = (index + 1) % segments
                faces.append((top + index, bottom + index, bottom + nxt, top + nxt))
        last = len(verts) - 1
        base = last - segments
        for index in range(segments):
            faces.append((last, base + (index + 1) % segments, base + index))
        self.add(key, verts, faces)

    def prism_xy(self, key, points, z0, z1):
        """Front silhouette (Unity x, y) extruded between two z values."""
        n = len(points)
        verts = [U(x, y, z0) for x, y in points] + [U(x, y, z1) for x, y in points]
        faces = []
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, n + j, n + i))
        for tri in tris_of(points):
            faces.append(tuple(tri))
            faces.append(tuple(n + k for k in tri))
        self.add(key, verts, faces)

    def prism_yz(self, key, points, x0, x1):
        """Side silhouette (Unity z, y) extruded between two x values."""
        n = len(points)
        verts = [U(x0, y, z) for z, y in points] + [U(x1, y, z) for z, y in points]
        faces = []
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, n + j, n + i))
        for tri in tris_of(points):
            faces.append(tuple(tri))
            faces.append(tuple(n + k for k in tri))
        self.add(key, verts, faces)

    def prism_xz(self, key, points, y0, y1):
        """Plan-view polygon (Unity x, z) extruded between two y values."""
        n = len(points)
        verts = [U(x, y0, z) for x, z in points] + [U(x, y1, z) for x, z in points]
        faces = []
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, n + j, n + i))
        for tri in tris_of(points):
            faces.append(tuple(tri))
            faces.append(tuple(n + k for k in tri))
        self.add(key, verts, faces)

    def text(self, key, body, center, size, extrude=0.003, flat=False):
        """Lettering readable from -Z. center.z is the surface it sits on (flat: lying on y = center.y)."""
        curve = bpy.data.curves.new(self.name + "Text", "FONT")
        curve.body = body
        curve.size = size
        curve.extrude = extrude
        curve.resolution_u = 2
        curve.align_x = "CENTER"
        curve.align_y = "CENTER"
        obj = bpy.data.objects.new(self.name + "Text", curve)
        bpy.context.collection.objects.link(obj)
        if flat:
            obj.location = U(center[0], center[1] - extrude * 0.5, center[2])
            obj.rotation_euler = (0.0, 0.0, math.radians(180))
        else:
            obj.location = U(center[0], center[1], center[2] - extrude)
            obj.rotation_euler = (math.radians(90), 0.0, math.radians(180))
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.convert(target="MESH")
        obj = bpy.context.view_layer.objects.active
        mesh = obj.data
        matrix = obj.matrix_world
        verts = [matrix @ v.co for v in mesh.vertices]
        faces = [tuple(p.vertices) for p in mesh.polygons]
        self.add(key, verts, faces)
        bpy.data.objects.remove(obj, do_unlink=True)
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)

    # ------------------------------------------------------------------ output

    def build(self, name=None, pivot=None):
        """Turns the collected geometry into one mesh object at the world origin. pivot (Unity) becomes its origin."""
        name = name or self.name
        verts = self.verts
        if pivot is not None:
            shift = U(*pivot)
            verts = [Vector(v) - shift for v in verts]
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([tuple(v) for v in verts], [], self.faces)
        mesh.update()
        if len(mesh.polygons) != len(self.face_slot):
            raise RuntimeError("%s: %d faces became %d polygons" % (name, len(self.face_slot), len(mesh.polygons)))
        for key in self.keys:
            mesh.materials.append(self.materials[key])
        mesh.polygons.foreach_set("material_index", self.face_slot)
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        zfix.separate_coplanar(obj, ZFIGHT_EPS)
        return obj

    def triangles(self):
        return sum(len(face) - 2 for face in self.faces)


def instance(obj, name, location_unity=(0.0, 0.0, 0.0), rotation_unity_y_deg=0.0):
    """Linked copy of a built object, for previews. Shares the mesh, so it costs nothing."""
    copy = bpy.data.objects.new(name, obj.data)
    copy.location = U(*location_unity)
    copy.rotation_euler = (0.0, 0.0, math.radians(-rotation_unity_y_deg))
    bpy.context.collection.objects.link(copy)
    return copy


def unity_bounds(obj):
    lows = [math.inf, math.inf, math.inf]
    highs = [-math.inf, -math.inf, -math.inf]
    for vertex in obj.data.vertices:
        point = obj.matrix_world @ vertex.co
        unity = to_unity(point)
        for axis in range(3):
            lows[axis] = min(lows[axis], unity[axis])
            highs[axis] = max(highs[axis], unity[axis])
    return lows, highs


def export_fbx(obj, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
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


def report(label, obj, group):
    lows, highs = unity_bounds(obj)
    print(label.upper() + "_BOUNDS", [round(v, 3) for v in lows], [round(v, 3) for v in highs], "TRIS", group.triangles())


# --------------------------------------------------------------------------- previews

def add_preview_rig(sun_at, kicker_at, fill_at, clip_end=60.0, sky=(0.45, 0.68, 0.9, 1.0)):
    scene = bpy.context.scene
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    if background is not None:
        background.inputs["Color"].default_value = sky
        background.inputs["Strength"].default_value = 1.1
    scene.world = world

    bpy.ops.object.light_add(type="SUN", location=unity_to_blender(*sun_at))
    sun = bpy.context.active_object
    sun.data.energy = 3.2
    sun.rotation_euler = (math.radians(52), 0.0, math.radians(35))

    bpy.ops.object.light_add(type="AREA", location=unity_to_blender(*kicker_at))
    kicker = bpy.context.active_object
    kicker.data.energy = 600.0
    kicker.data.color = (0.35, 0.86, 1.0)
    kicker.data.size = 2.0
    kicker.rotation_euler = (math.radians(75), 0.0, math.radians(50))

    bpy.ops.object.light_add(type="AREA", location=unity_to_blender(*fill_at))
    fill = bpy.context.active_object
    fill.data.energy = 250.0
    fill.data.color = (1.0, 0.75, 0.5)
    fill.data.size = 2.0
    fill.rotation_euler = (math.radians(90), 0.0, 0.0)

    bpy.ops.object.camera_add(location=(0.0, 0.0, 0.0))
    camera = bpy.context.active_object
    camera.data.clip_start = 0.05
    camera.data.clip_end = clip_end
    scene.camera = camera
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


def render_preview(root, views, suffix="", size=(1280, 720)):
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = size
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
        scene.render.filepath = os.path.join(root, name + suffix + ".png")
        bpy.ops.render.render(write_still=True)


def lerp3(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
