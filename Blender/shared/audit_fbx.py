"""Audits the exported FBX files the way Unity will draw them (back faces culled).

Run headless:
    blender -b -P Blender/shared/audit_fbx.py -- <fbx-folder> [report.json]

For every FBX it prints tris, Unity-space bounds and, per connected piece of geometry:
  - closed pieces with a negative signed volume: inside-out, invisible from outside once back faces are culled
  - open pieces (sheets, text, caps): their winding decides which side is visible, so they are listed
  - pieces thinner than THIN metres on one axis: they z-fight or vanish at distance on a headset
"""

import json
import os
import sys

import bmesh
import bpy

THIN = 0.008  # metres; below this a Quest 3 render at 1.0 scale loses the piece at arm's length


def to_unity(co):
    return (-co.x, co.z, -co.y)


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (bpy.data.meshes, bpy.data.materials):
        for item in list(block):
            block.remove(item)


def components(bm):
    seen = set()
    for face in bm.faces:
        if face.index in seen:
            continue
        stack = [face]
        seen.add(face.index)
        piece = []
        while stack:
            current = stack.pop()
            piece.append(current)
            for edge in current.edges:
                for other in edge.link_faces:
                    if other.index not in seen:
                        seen.add(other.index)
                        stack.append(other)
        yield piece


def signed_volume(faces):
    cloud = [tuple(vert.co) for face in faces for vert in face.verts]
    cx = sum(p[0] for p in cloud) / len(cloud)
    cy = sum(p[1] for p in cloud) / len(cloud)
    cz = sum(p[2] for p in cloud) / len(cloud)
    volume = 0.0
    for face in faces:
        verts = [(vert.co.x - cx, vert.co.y - cy, vert.co.z - cz) for vert in face.verts]
        a = verts[0]
        for index in range(1, len(verts) - 1):
            b, c = verts[index], verts[index + 1]
            volume += (a[0] * (b[1] * c[2] - b[2] * c[1]) - a[1] * (b[0] * c[2] - b[2] * c[0]) + a[2] * (b[0] * c[1] - b[1] * c[0])) / 6.0
    return volume


def audit_object(obj):
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.faces.ensure_lookup_table()
    matrix = obj.matrix_world
    material_names = [slot.material.name if slot.material else "<none>" for slot in obj.material_slots]
    result = {
        "name": obj.name,
        "tris": sum(len(face.verts) - 2 for face in bm.faces),
        "faces": len(bm.faces),
        "materials": material_names,
        "inverted": [],
        "open": [],
        "thin": [],
        "zero_area": sum(1 for face in bm.faces if face.calc_area() < 1e-10),
    }
    lows = [1e9] * 3
    highs = [-1e9] * 3
    for vert in bm.verts:
        unity = to_unity(matrix @ vert.co)
        for axis in range(3):
            lows[axis] = min(lows[axis], unity[axis])
            highs[axis] = max(highs[axis], unity[axis])
    result["bounds"] = [[round(v, 3) for v in lows], [round(v, 3) for v in highs]]

    for piece in components(bm):
        boundary = sum(1 for face in piece for edge in face.edges if len(edge.link_faces) == 1)
        slots = sorted({face.material_index for face in piece})
        names = [material_names[slot] for slot in slots if slot < len(material_names)]
        points = [matrix @ vert.co for face in piece for vert in face.verts]
        size = [max(p[a] for p in points) - min(p[a] for p in points) for a in range(3)]
        centre = [round(sum(p[a] for p in points) / len(points), 3) for a in range(3)]
        info = {"faces": len(piece), "materials": names, "size": [round(s, 4) for s in size],
                "centre_unity": [round(v, 3) for v in (-centre[0], centre[2], -centre[1])]}
        if boundary == 0:
            volume = signed_volume(piece)
            if volume < 0:
                info["volume"] = round(volume, 6)
                result["inverted"].append(info)
        else:
            info["boundary_edges"] = boundary
            result["open"].append(info)
        if min(size) < THIN and len(piece) > 2:
            result["thin"].append(info)
    bm.free()
    return result


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    folder = args[0]
    report_path = args[1] if len(args) > 1 else None
    report = {}
    for dirpath, _, files in os.walk(folder):
        for name in sorted(files):
            if not name.lower().endswith(".fbx"):
                continue
            path = os.path.join(dirpath, name)
            clear()
            bpy.ops.import_scene.fbx(filepath=path)
            entries = [audit_object(obj) for obj in bpy.data.objects if obj.type == "MESH"]
            key = os.path.relpath(path, folder).replace("\\", "/")
            report[key] = entries
            for entry in entries:
                print("%-48s tris=%6d inverted=%3d open=%3d thin=%3d zero=%d b=%s" % (
                    key + ":" + entry["name"], entry["tris"], len(entry["inverted"]), len(entry["open"]),
                    len(entry["thin"]), entry["zero_area"], entry["bounds"]))
    if report_path:
        with open(report_path, "w", encoding="utf-8") as handle:
            json.dump(report, handle, indent=1)


if __name__ == "__main__":
    main()
