"""Separates coplanar faces of different materials so a GPU depth buffer can tell them apart.

The model scripts stack details on bigger pieces: a screen panel flush with its frame, a neon strip on a
panel, a clamp the same height as the beam it holds. Cycles resolves the tie the same way every time, a
rasteriser does not, so on a headset the two surfaces flicker and bits of the one underneath show through.

separate_coplanar(obj, eps) finds every pair of triangles that
  - lie in the same plane (within eps * 0.4) and face the same way,
  - overlap,
  - belong to different pieces (disconnected geometry) with different materials,
  - are visible from outside,
and lifts the winner of each pair by eps along its normal. Closed pieces that came out inside-out (a small box nested in a bigger one gets its normals pointed inwards
by "recalculate outside") are turned the right way round first, since a culled back face is a missing part.
The winner is the emissive one, then the smaller
face, then the one added later. Chains (base < plate < detail) are lifted one eps per layer.
Only the face's own vertices move, so the pieces stay watertight and planar.
"""

from collections import defaultdict

import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

NORMAL_Q = 200


def _components(bm):
    parent = list(range(len(bm.verts)))

    def find(index):
        while parent[index] != index:
            parent[index] = parent[parent[index]]
            index = parent[index]
        return index

    for edge in bm.edges:
        a, b = find(edge.verts[0].index), find(edge.verts[1].index)
        if a != b:
            parent[a] = b
    return find


def _basis(normal):
    helper = Vector((1.0, 0.0, 0.0)) if abs(normal.x) < 0.9 else Vector((0.0, 1.0, 0.0))
    ux = normal.cross(helper).normalized()
    uy = normal.cross(ux)
    return ux, uy


def _inside(p, a, b, c):
    d1 = (p[0] - b[0]) * (a[1] - b[1]) - (a[0] - b[0]) * (p[1] - b[1])
    d2 = (p[0] - c[0]) * (b[1] - c[1]) - (b[0] - c[0]) * (p[1] - c[1])
    d3 = (p[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (p[1] - a[1])
    return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))


def _samples(t):
    a, b, c = t
    centre = ((a[0] + b[0] + c[0]) / 3, (a[1] + b[1] + c[1]) / 3)
    out = [centre]
    for corner in t:
        out.append((centre[0] + (corner[0] - centre[0]) * 0.7, centre[1] + (corner[1] - centre[1]) * 0.7))
    return out


def _overlap(t1, t2):
    return any(_inside(p, *t2) for p in _samples(t1)) or any(_inside(p, *t1) for p in _samples(t2))


def orient_closed(bm):
    """Flips closed pieces whose signed volume is negative. Returns how many were flipped."""
    seen = set()
    flipped = 0
    for start in bm.faces:
        if start.index in seen:
            continue
        stack = [start]
        seen.add(start.index)
        piece = []
        closed = True
        while stack:
            face = stack.pop()
            piece.append(face)
            for edge in face.edges:
                if len(edge.link_faces) != 2:
                    closed = False
                for other in edge.link_faces:
                    if other.index not in seen:
                        seen.add(other.index)
                        stack.append(other)
        if not closed:
            continue
        # relative to the piece centre and in double precision: far from the origin a float32 triple product is noise
        cloud = [tuple(vert.co) for face in piece for vert in face.verts]
        cx = sum(p[0] for p in cloud) / len(cloud)
        cy = sum(p[1] for p in cloud) / len(cloud)
        cz = sum(p[2] for p in cloud) / len(cloud)
        volume = 0.0
        for face in piece:
            verts = [(vert.co.x - cx, vert.co.y - cy, vert.co.z - cz) for vert in face.verts]
            a = verts[0]
            for index in range(1, len(verts) - 1):
                b, c = verts[index], verts[index + 1]
                volume += a[0] * (b[1] * c[2] - b[2] * c[1]) - a[1] * (b[0] * c[2] - b[2] * c[0]) + a[2] * (b[0] * c[1] - b[1] * c[0])
        if volume < 0.0:
            bmesh.ops.reverse_faces(bm, faces=piece)
            flipped += 1
    return flipped


def _emission(material):
    if material is None or not material.use_nodes:
        return 0.0
    node = material.node_tree.nodes.get("Principled BSDF")
    if node is None:
        return 0.0
    strength = node.inputs["Emission Strength"].default_value
    color = node.inputs["Emission Color"].default_value
    return strength if (color[0] + color[1] + color[2]) > 0.0 else 0.0


def separate_coplanar(obj, eps=0.002, verbose=True):
    """Lifts the winning face of every visible coplanar pair. Returns (polygons moved, deepest layer)."""
    mesh = obj.data
    tol = eps * 0.4
    probe = max(0.004, eps * 2.0)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    flipped = orient_closed(bm)
    bm.normal_update()
    find = _components(bm)
    tree = BVHTree.FromBMesh(bm)
    emission = [_emission(slot.material) for slot in obj.material_slots]
    material_key = [slot.material.name if slot.material else "" for slot in obj.material_slots]

    def rank(face):
        index = face.material_index
        glow = emission[index] if index < len(emission) else 0.0
        return (glow, -face.calc_area(), find(face.verts[0].index), face.index)

    buckets = defaultdict(list)
    for loops in bm.calc_loop_triangles():
        face = loops[0].face
        if face.calc_area() < 1e-8:
            continue
        points = [loop.vert.co.copy() for loop in loops]
        normal = face.normal
        d = normal.dot(points[0])
        key = (round(normal.x * NORMAL_Q), round(normal.y * NORMAL_Q), round(normal.z * NORMAL_Q))
        buckets[key].append((d, face, points))

    beats = set()
    checked = set()
    for items in buckets.values():
        items.sort(key=lambda item: item[0])
        for i in range(len(items)):
            d1, f1, p1 = items[i]
            for j in range(i + 1, len(items)):
                d2, f2, p2 = items[j]
                if d2 - d1 > tol:
                    break
                if f1.index == f2.index:
                    continue
                a, b = (f1.index, f2.index) if f1.index < f2.index else (f2.index, f1.index)
                if (a, b) in checked:
                    continue
                if find(f1.verts[0].index) == find(f2.verts[0].index):
                    continue
                m1 = material_key[f1.material_index] if f1.material_index < len(material_key) else ""
                m2 = material_key[f2.material_index] if f2.material_index < len(material_key) else ""
                if m1 == m2:
                    continue
                ux, uy = _basis(f1.normal)
                t1 = [(p.dot(ux), p.dot(uy)) for p in p1]
                t2 = [(p.dot(ux), p.dot(uy)) for p in p2]
                if not _overlap(t1, t2):
                    continue
                # visible? a ray from just outside the plane must reach it
                centroid = (p1[0] + p1[1] + p1[2]) / 3.0
                hit = tree.ray_cast(centroid + f1.normal * probe, -f1.normal, probe * 3.0)
                if hit[0] is None or abs(hit[3] - probe) > tol * 2.0 + 1e-6:
                    continue
                checked.add((a, b))
                winner, loser = (f1, f2) if rank(f1) > rank(f2) else (f2, f1)
                beats.add((winner.index, loser.index))

    level = defaultdict(int)
    for _ in range(12):
        changed = False
        for winner, loser in beats:
            if level[winner] < level[loser] + 1:
                level[winner] = level[loser] + 1
                changed = True
        if not changed:
            break

    lift = defaultdict(int)       # (vertex, normal key) -> layers
    normals = {}
    for face_index, layers in level.items():
        face = bm.faces[face_index]
        key = (round(face.normal.x * NORMAL_Q), round(face.normal.y * NORMAL_Q), round(face.normal.z * NORMAL_Q))
        normals[key] = face.normal.copy()
        for vert in face.verts:
            lift[(vert.index, key)] = max(lift[(vert.index, key)], layers)
    offsets = defaultdict(Vector)
    for (vert_index, key), layers in lift.items():
        offsets[vert_index] += normals[key] * (eps * layers)
    for vert_index, offset in offsets.items():
        bm.verts[vert_index].co += offset

    moved = len(level)
    deepest = max(level.values()) if level else 0
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    if verbose:
        print("ZFIX %s: %d coplanar pairs, %d faces lifted, %d layers, %d inside-out pieces flipped, eps %.4f" % (obj.name, len(beats), moved, deepest, flipped, eps))
    return moved, deepest
