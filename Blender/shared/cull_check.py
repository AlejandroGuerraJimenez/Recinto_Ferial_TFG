"""Renders each FBX twice, with and without back-face culling, and reports what disappears.

Unity's URP Lit draws only the front of every triangle (Cull Back). Blender previews draw both sides, so a
triangle with flipped winding looks fine in Blender and simply is not there in the headset.

    blender -b -P Blender/shared/cull_check.py -- <fbx-folder> <out-folder> [name-filter ...]

Writes <out>/<model>_<view>_{both,culled,diff}.png and prints the share of pixels that change per view.
"""

import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

SIZE = (640, 480)
VIEWS = {
    "frontL": (-35.0, 25.0),
    "frontR": (35.0, 25.0),
    "backL": (145.0, 25.0),
    "backR": (215.0, 25.0),
    "top": (0.0, 80.0),
}


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.worlds):
        for item in list(block):
            block.remove(item)


def base_color(material):
    node = material.node_tree.nodes.get("Principled BSDF") if material.use_nodes else None
    if node is not None:
        return tuple(node.inputs["Base Color"].default_value)
    return tuple(material.diffuse_color)


COLORS = {}


def make_flat(material, cull):
    if material.name not in COLORS:
        COLORS[material.name] = base_color(material)
    color = COLORS[material.name]
    material.use_nodes = True
    tree = material.node_tree
    tree.nodes.clear()
    out = tree.nodes.new("ShaderNodeOutputMaterial")
    diffuse = tree.nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = color
    if not cull:
        tree.links.new(diffuse.outputs[0], out.inputs["Surface"])
        return
    geometry = tree.nodes.new("ShaderNodeNewGeometry")
    transparent = tree.nodes.new("ShaderNodeBsdfTransparent")
    mix = tree.nodes.new("ShaderNodeMixShader")
    tree.links.new(geometry.outputs["Backfacing"], mix.inputs[0])
    tree.links.new(diffuse.outputs[0], mix.inputs[1])
    tree.links.new(transparent.outputs[0], mix.inputs[2])
    tree.links.new(mix.outputs[0], out.inputs["Surface"])


def setup_scene(center, extent):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 8
    scene.cycles.use_denoising = False
    scene.cycles.transparent_max_bounces = 16
    scene.render.resolution_x, scene.render.resolution_y = SIZE
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.8, 0.85, 0.9, 1.0)
    background.inputs["Strength"].default_value = 1.0
    scene.world = world
    bpy.ops.object.light_add(type="SUN", location=(0, 0, 10))
    bpy.context.active_object.rotation_euler = (math.radians(45), 0, math.radians(30))
    bpy.context.active_object.data.energy = 3.0
    bpy.ops.object.camera_add()
    camera = bpy.context.active_object
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = extent * 1.15
    camera.data.clip_start = 0.01
    camera.data.clip_end = extent * 10
    scene.camera = camera
    return scene, camera


def aim(camera, center, extent, yaw_deg, pitch_deg):
    # yaw 0 looks from Unity -Z toward +Z; Unity -Z is Blender +Y
    yaw = math.radians(yaw_deg)
    pitch = math.radians(pitch_deg)
    direction_unity = Vector((math.sin(yaw) * math.cos(pitch), math.sin(pitch), -math.cos(yaw) * math.cos(pitch)))
    position_unity = Vector(center) + direction_unity * extent * 3.0
    to_b = lambda v: Vector((-v.x, -v.z, v.y))
    location = to_b(position_unity)
    target = to_b(Vector(center))
    forward = (target - location).normalized()
    right = forward.cross(Vector((0, 0, 1))).normalized()
    up = right.cross(forward).normalized()
    camera.matrix_world = Matrix.Translation(location) @ Matrix((right, up, -forward)).transposed().to_4x4()


def render_to(scene, path):
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(path)
    pixels = list(image.pixels)
    bpy.data.images.remove(image)
    return pixels


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    folder, out = args[0], args[1]
    filters = [a.lower() for a in args[2:]]
    os.makedirs(out, exist_ok=True)
    for dirpath, _, files in os.walk(folder):
        for name in sorted(files):
            if not name.lower().endswith(".fbx"):
                continue
            path = os.path.join(dirpath, name)
            model = os.path.basename(dirpath) + "_" + os.path.splitext(name)[0]
            if filters and not any(f in model.lower() for f in filters):
                continue
            clear()
            COLORS.clear()
            bpy.ops.import_scene.fbx(filepath=path)
            meshes = [o for o in bpy.data.objects if o.type == "MESH"]
            points = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
            lows = [min(p[a] for p in points) for a in range(3)]
            highs = [max(p[a] for p in points) for a in range(3)]
            center_b = [(lows[a] + highs[a]) / 2 for a in range(3)]
            center = (-center_b[0], center_b[2], -center_b[1])
            extent = max(highs[a] - lows[a] for a in range(3))
            scene, camera = setup_scene(center, extent)
            report = []
            for view, (yaw, pitch) in VIEWS.items():
                aim(camera, center, extent, yaw, pitch)
                for material in bpy.data.materials:
                    make_flat(material, cull=False)
                both = render_to(scene, os.path.join(out, "%s_%s_both.png" % (model, view)))
                for material in bpy.data.materials:
                    make_flat(material, cull=True)
                culled = render_to(scene, os.path.join(out, "%s_%s_culled.png" % (model, view)))
                changed = 0
                total = SIZE[0] * SIZE[1]
                diff = list(culled)
                for index in range(0, len(both), 4):
                    if abs(both[index] - culled[index]) + abs(both[index + 1] - culled[index + 1]) + abs(both[index + 2] - culled[index + 2]) > 0.06:
                        changed += 1
                        diff[index], diff[index + 1], diff[index + 2] = 1.0, 0.0, 0.0
                if changed:
                    image = bpy.data.images.new("diff", SIZE[0], SIZE[1])
                    image.pixels = diff
                    image.filepath_raw = os.path.join(out, "%s_%s_diff.png" % (model, view))
                    image.file_format = "PNG"
                    image.save()
                    bpy.data.images.remove(image)
                report.append("%s=%.2f%%" % (view, 100.0 * changed / total))
            print("CULL %-34s %s" % (model, " ".join(report)))


if __name__ == "__main__":
    main()
