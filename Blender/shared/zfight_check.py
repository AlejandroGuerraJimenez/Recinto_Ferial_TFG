"""Finds triangles that share a plane, face the same way and overlap: the z-fighting pairs.

Both triangles pass the depth test at nearly the same depth, so the GPU shows a random mix of the two
(flicker when the head moves, and bits of the panel that is "behind" showing through).

    blender -b -P Blender/shared/zfight_check.py -- <fbx-folder> <report.json> [name-filter ...]
"""

import json
import os
import sys
from collections import defaultdict

import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

PLANE_TOL = 0.0015   # metres between the two planes
NORMAL_Q = 200       # normal quantisation (1/200)


def to_unity(v):
    return (-v[0], v[2], -v[1])


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (bpy.data.meshes, bpy.data.materials):
        for item in list(block):
            block.remove(item)


def basis(normal):
    helper = (1.0, 0.0, 0.0) if abs(normal[0]) < 0.9 else (0.0, 1.0, 0.0)
    ux = (normal[1] * helper[2] - normal[2] * helper[1], normal[2] * helper[0] - normal[0] * helper[2], normal[0] * helper[1] - normal[1] * helper[0])
    length = (ux[0] ** 2 + ux[1] ** 2 + ux[2] ** 2) ** 0.5
    ux = tuple(c / length for c in ux)
    uy = (normal[1] * ux[2] - normal[2] * ux[1], normal[2] * ux[0] - normal[0] * ux[2], normal[0] * ux[1] - normal[1] * ux[0])
    return ux, uy


def project(point, ux, uy):
    return (point[0] * ux[0] + point[1] * ux[1] + point[2] * ux[2], point[0] * uy[0] + point[1] * uy[1] + point[2] * uy[2])


def inside(p, a, b, c):
    d1 = (p[0] - b[0]) * (a[1] - b[1]) - (a[0] - b[0]) * (p[1] - b[1])
    d2 = (p[0] - c[0]) * (b[1] - c[1]) - (b[0] - c[0]) * (p[1] - c[1])
    d3 = (p[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (p[1] - a[1])
    neg = d1 < 0 or d2 < 0 or d3 < 0
    pos = d1 > 0 or d2 > 0 or d3 > 0
    return not (neg and pos)


def samples(t):
    a, b, c = t
    centre = ((a[0] + b[0] + c[0]) / 3, (a[1] + b[1] + c[1]) / 3)
    out = [centre]
    for corner in t:
        out.append((centre[0] + (corner[0] - centre[0]) * 0.7, centre[1] + (corner[1] - centre[1]) * 0.7))
    return out


def overlaps(t1, t2):
    return any(inside(p, *t2) for p in samples(t1)) or any(inside(p, *t1) for p in samples(t2))


def area2d(t):
    a, b, c = t
    return abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2


def audit(obj, material_names):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    tree = BVHTree.FromObject(obj, depsgraph)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    matrix = obj.matrix_world.copy()
    buckets = defaultdict(list)
    for face in bm.faces:
        normal = (matrix.to_3x3() @ face.normal).normalized()
        if face.calc_area() < 1e-7:
            continue
        points = [tuple(matrix @ v.co) for v in face.verts]
        d = sum(normal[i] * points[0][i] for i in range(3))
        key = (round(normal[0] * NORMAL_Q), round(normal[1] * NORMAL_Q), round(normal[2] * NORMAL_Q))
        buckets[key].append((d, normal, points, face.material_index, face.calc_area()))
    pairs = 0
    visible = 0
    visible_area = 0.0
    visible_by_material = defaultdict(float)
    pairs = 0
    area = 0.0
    examples = []
    by_material = defaultdict(int)
    for key, items in buckets.items():
        items.sort(key=lambda it: it[0])
        for i, first in enumerate(items):
            for second in items[i + 1:]:
                if second[0] - first[0] > PLANE_TOL:
                    break
                ux, uy = basis(first[1])
                t1 = [project(p, ux, uy) for p in first[2]]
                t2 = [project(p, ux, uy) for p in second[2]]
                if overlaps(t1, t2):
                    pairs += 1
                    shared = min(area2d(t1), area2d(t2))
                    if first[3] != second[3] and material_names[first[3]] != material_names[second[3]]:
                        centroid = Vector([sum(p[a] for p in first[2]) / 3 for a in range(3)])
                        n = Vector(first[1])
                        origin_world = centroid + n * 0.004
                        inv = matrix.inverted()
                        origin_local = inv @ origin_world
                        dir_local = (inv.to_3x3() @ (-n)).normalized()
                        hit = tree.ray_cast(origin_local, dir_local, 0.02)
                        scale = matrix.to_3x3().median_scale
                        if hit[0] is not None and abs(hit[3] * scale - 0.004) < 0.002:
                            visible += 1
                            visible_area += shared
                            visible_by_material["+".join(sorted((material_names[first[3]], material_names[second[3]])))] += shared
                    area += shared
                    names = tuple(sorted({material_names[first[3]], material_names[second[3]]}))
                    by_material[names] += 1
                    if len(examples) < 12 and shared > 1e-4:
                        centre = tuple(round(v, 2) for v in to_unity([sum(p[a] for p in first[2]) / 3 for a in range(3)]))
                        examples.append({"at": centre, "area_cm2": round(shared * 1e4, 1), "gap_mm": round((second[0] - first[0]) * 1000, 2), "materials": names})
    bm.free()
    return pairs, area, examples, dict(by_material), visible, visible_area, dict(visible_by_material)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    folder, report_path = args[0], args[1]
    filters = [a.lower() for a in args[2:]]
    report = {}
    for dirpath, _, files in os.walk(folder):
        for name in sorted(files):
            if not name.lower().endswith(".fbx"):
                continue
            model = os.path.basename(dirpath) + "/" + name
            if filters and not any(f in model.lower() for f in filters):
                continue
            clear()
            bpy.ops.import_scene.fbx(filepath=os.path.join(dirpath, name))
            for obj in [o for o in bpy.data.objects if o.type == "MESH"]:
                names = [s.material.name if s.material else "<none>" for s in obj.material_slots]
                pairs, area, examples, by_material, visible, visible_area, visible_by_material = audit(obj, names)
                print("ZFIGHT %-36s pairs=%5d area=%8.3f m2  VISIBLE differing-material pairs=%4d area=%7.4f m2" % (model, pairs, area, visible, visible_area))
                report[model] = {"visible_pairs": visible, "visible_area_m2": round(visible_area, 4), "visible_by_material": {k: round(v, 4) for k, v in visible_by_material.items()}, "pairs": pairs, "area_m2": round(area, 4), "by_material": {"+".join(k): v for k, v in by_material.items()}, "examples": examples}
    with open(report_path, "w", encoding="utf-8") as handle:
        json.dump(report, handle, indent=1)


if __name__ == "__main__":
    main()
