"""Sci-fi Ferris wheel (La Noria) for the fairground.

Authored in Unity metres at real size: the hub is the origin, the wheel turns in the XY plane around the
Z axis, and the visitors stand on the -Z side (the front). Unity places the model at the London Eye
site with scale 1, 73 m above the floor slab, so nothing is scaled at runtime.

Separate FBXs, so the scripted parts stay apart:
  Wheel   everything that turns: hub, the two ring trusses, the spokes, the ring lights and the pod hinge arms
  Pod     one glass capsule. The origin is its hinge; Unity hangs twelve of them on the hinge pins and
          counter-rotates them so they stay upright
  Frame   everything that stands still: the two A-frames, the axle and its bearings, the boarding deck with
          stairs, rails, gates and the ticket terminal

Materials are repainted in Unity by lowercase name:
  body, gunmetal, hardware, steel, deck, warn, red, cyan, yellow, lampa, lampb, lampc, glass, lampin,
  screen, display.
"""

import math
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.abspath(os.path.join(ROOT, "..", "shared")))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import kit  # noqa: E402

kit.ZFIGHT_EPS = 0.02  # the wheel is seen from tens of metres, where a 24-bit depth buffer resolves centimetres, not millimetres
from kit import Group, U  # noqa: E402

PROJECT = os.path.abspath(os.path.join(ROOT, "..", ".."))
BLEND_PATH = os.path.join(ROOT, "Wheel.blend")
OUT_DIR = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models", "FerrisWheel")

# ---- palette: navy and gunmetal bodies, red / cyan / yellow neon
BODY = (0.05, 0.08, 0.18, 1.0)
GUNMETAL = (0.17, 0.19, 0.23, 1.0)
HARDWARE = (0.10, 0.10, 0.12, 1.0)
STEEL = (0.62, 0.64, 0.70, 1.0)
DECK = (0.12, 0.13, 0.16, 1.0)
WARN = (0.93, 0.74, 0.12, 1.0)
RED = (1.0, 0.10, 0.14, 1.0)
CYAN = (0.35, 0.86, 1.0, 1.0)
YELLOW = (1.0, 0.85, 0.10, 1.0)
LAMP_A = (0.55, 0.95, 1.0, 1.0)
LAMP_B = (1.0, 0.72, 0.22, 1.0)
LAMP_C = (1.0, 0.30, 0.45, 1.0)
GLASS = (0.30, 0.72, 0.95, 1.0)
LAMP_IN = (1.0, 0.90, 0.65, 1.0)
SCREEN = (0.03, 0.12, 0.20, 1.0)
DISPLAY = (0.02, 0.04, 0.08, 1.0)

# ---- layout. Keep these in sync with FerrisWheelLayout.cs.
R_OUT = 58.0              # centre line of the outer ring truss
R_IN = 39.0               # centre line of the inner ring truss
HUB_R = 8.0
PLANE_Z = 3.4             # the two wheel planes sit at z = +-PLANE_Z
OUT_HALF_R, OUT_HALF_Z = 1.3, 0.7
IN_HALF_R, IN_HALF_Z = 0.9, 0.5
OUT_SEGMENTS = 60
IN_SEGMENTS = 40
SPOKES = 12
POD_COUNT = 12
HINGE_R = 61.4            # radius of the pod hinge pins
POD_Z = -8.6              # the pods hang on the front side of the wheel

HOUSING_Z = 15.5          # centre of the axle bearings, one per A-frame
LEG_TOP = (4.2, -4.6)     # where the legs meet the bearing (x, y)
FOOT_X, FOOT_Y, FOOT_Z = 36.0, -71.8, 22.0
FLOOR_Y = -73.0           # the walk slab (FerrisWheelSiteLayout.FootBelowHubMeters)

DECK_TOP = -68.0          # boarding deck: its top sits level with the pod floor at the bottom of the turn
DECK_X = 40.0
DECK_Z0, DECK_Z1 = -31.0, -12.8
STAIR_X = 30.7

# ---- pod, origin = hinge pin
POD_CENTER_Y = -5.0
POD_R = 3.4
POD_FLOOR_Y = -6.5        # feet. Keep in sync with FerrisWheelLayout.PodSeatLocal.


def P(angle, radius, z):
    return (radius * math.cos(angle), radius * math.sin(angle), z)


def out(name):
    return os.path.join(OUT_DIR, name + ".fbx")


Z_UP = (0.0, 0.0, 1.0)

# --------------------------------------------------------------------------- generic parts


def ring_truss(g, radius, half_r, half_z, segments, zc, chord, diag, diag_sides, key_chord="body", key_diag="gunmetal"):
    corners = ((half_r, half_z), (half_r, -half_z), (-half_r, half_z), (-half_r, -half_z))
    for i in range(segments):
        a0 = 2.0 * math.pi * i / segments
        a1 = 2.0 * math.pi * (i + 1) / segments
        for dr, dz in corners:
            g.beam(key_chord, P(a0, radius + dr, zc + dz), P(a1, radius + dr, zc + dz), chord, extend=chord * 0.5)
        for dz in diag_sides:
            if i % 2 == 0:
                start, end = (a0, radius - half_r), (a1, radius + half_r)
            else:
                start, end = (a0, radius + half_r), (a1, radius - half_r)
            g.beam(key_diag, P(start[0], start[1], zc + dz), P(end[0], end[1], zc + dz), diag, hint=Z_UP)


def ring_strip(g, key, radius, z, segments, width, thick):
    for i in range(segments):
        a0 = 2.0 * math.pi * i / segments
        a1 = 2.0 * math.pi * (i + 1) / segments
        g.beam(key, P(a0, radius, z), P(a1, radius, z), width, thick, hint=Z_UP, extend=width * 0.4)


def ring_lamps(g, radius, z, count, size=0.34):
    keys = ("lampa", "lampb", "lampc")
    for i in range(count):
        angle = 2.0 * math.pi * (i + 0.5) / count
        half = size * 0.5 / radius
        g.beam(keys[i % 3], P(angle - half, radius, z), P(angle + half, radius, z), size, size * 0.5, hint=Z_UP)


def truss(g, a, b, size, chord, bay, key_chord="body", key_diag="gunmetal", key_ring="hardware"):
    """Square lattice girder between two Unity points. Returns (axis, u, v) in Blender space for the strips."""
    A = U(*a)
    B = U(*b)
    axis, u, v = kit.axis_frame(B - A)
    half = size * 0.5
    offsets = (u * half + v * half, -u * half + v * half, -u * half - v * half, u * half - v * half)
    for off in offsets:
        g.beam_b(key_chord, A + off, B + off, chord, chord, extend=chord * 0.5)
    length = (B - A).length
    bays = max(1, int(round(length / bay)))
    for j in range(bays):
        p0 = A + (B - A) * (j / bays)
        p1 = A + (B - A) * ((j + 1) / bays)
        for face in range(4):
            c0 = offsets[face]
            c1 = offsets[(face + 1) % 4]
            if (j + face) % 2 == 0:
                g.beam_b(key_diag, p0 + c0, p1 + c1, chord * 0.55, chord * 0.55)
            else:
                g.beam_b(key_diag, p0 + c1, p1 + c0, chord * 0.55, chord * 0.55)
        if j > 0:
            for face in range(4):
                g.beam_b(key_ring, p0 + offsets[face], p0 + offsets[(face + 1) % 4], chord * 0.5, chord * 0.5)
    return axis, u, v, offsets


def truss_strip(g, key, a, b, frame, toward, width=0.24, thick=0.12):
    """Neon bar along the face of a truss whose outward normal best matches the Unity direction `toward`."""
    A = U(*a)
    B = U(*b)
    axis, u, v, offsets = frame
    wanted = Vector(kit.unity_to_blender(*toward))
    best = None
    for face in range(4):
        middle = (offsets[face] + offsets[(face + 1) % 4]) * 0.5
        score = middle.normalized().dot(wanted.normalized())
        if best is None or score > best[0]:
            best = (score, middle)
    middle = best[1]
    normal = middle.normalized()
    lift = normal * (thick * 0.4)
    g.beam_b(key, A + middle + lift, B + middle + lift, width, thick, hint=normal)


def railing(g, p0, p1, height=1.1, spacing=2.5, key_post="gunmetal", key_rail="steel"):
    a = Vector(p0)
    b = Vector(p1)
    length = (b - a).length
    count = max(1, int(math.ceil(length / spacing)))
    for i in range(count + 1):
        p = a + (b - a) * (i / count)
        g.box(key_post, p.x - 0.05, p.x + 0.05, p.y, p.y + height, p.z - 0.05, p.z + 0.05)
    for level, width in ((height, 0.09), (height * 0.5, 0.06)):
        g.beam(key_rail, (a.x, a.y + level, a.z), (b.x, b.y + level, b.z), width, extend=0.05)


# --------------------------------------------------------------------------- the wheel


def build_wheel(mats):
    g = Group("Wheel", mats)
    front = -(PLANE_Z + OUT_HALF_Z)
    rear = PLANE_Z + OUT_HALF_Z

    for s in (-1, 1):
        zc = s * PLANE_Z
        ring_truss(g, R_OUT, OUT_HALF_R, OUT_HALF_Z, OUT_SEGMENTS, zc, 0.38, 0.22, (OUT_HALF_Z, -OUT_HALF_Z))
        ring_truss(g, R_IN, IN_HALF_R, IN_HALF_Z, IN_SEGMENTS, zc, 0.30, 0.20, (IN_HALF_Z, -IN_HALF_Z), key_diag="gunmetal")

        face = s * (PLANE_Z + OUT_HALF_Z + 0.2)
        ring_strip(g, "red", R_OUT + 0.85, face, OUT_SEGMENTS, 0.22, 0.10)
        ring_strip(g, "cyan", R_OUT - 0.85, face, OUT_SEGMENTS, 0.22, 0.10)
        ring_lamps(g, R_OUT, face, 60)
        inner_face = s * (PLANE_Z + IN_HALF_Z + 0.2)
        ring_strip(g, "yellow", R_IN, inner_face, IN_SEGMENTS, 0.26, 0.10)

        # spokes: web plate, two chords, zig-zag diagonals and a neon bar down the middle
        r0, r1 = HUB_R - 0.5, R_OUT - OUT_HALF_R
        bays = 15
        for k in range(SPOKES):
            a = 2.0 * math.pi * k / SPOKES
            tx, ty = -math.sin(a), math.cos(a)

            def sp(r, off, dz=0.0):
                x, y, z = P(a, r, zc + dz)
                return (x + tx * off, y + ty * off, z)

            g.beam("body", sp(r0, 0.0), sp(r1, 0.0), 1.05, 0.12, hint=Z_UP)
            for off in (-0.5, 0.5):
                g.beam("body", sp(r0, off), sp(r1, off), 0.34, 0.34, extend=0.2)
            for j in range(bays):
                ra = r0 + (r1 - r0) * j / bays
                rb = r0 + (r1 - r0) * (j + 1) / bays
                sign = 1.0 if j % 2 == 0 else -1.0
                g.beam("gunmetal", sp(ra, 0.5 * sign), sp(rb, -0.5 * sign), 0.2, 0.2)
            g.beam("cyan", sp(r0 + 3.0, 0.0, s * 0.2), sp(r1 - 1.0, 0.0, s * 0.2), 0.16, 0.08, hint=Z_UP)

        # braces from the hub plate out to the first third of every spoke
        for k in range(SPOKES):
            a = 2.0 * math.pi * k / SPOKES
            g.beam("gunmetal", P(a, 9.2, s * 5.0), P(a, 14.0, zc), 1.3, 0.9, hint=Z_UP)

    # ties between the two planes, at the outer and inner rings
    for i in range(30):
        a = 2.0 * math.pi * i / 30
        for dr in (-OUT_HALF_R, OUT_HALF_R):
            g.beam("hardware", P(a, R_OUT + dr, -PLANE_Z + OUT_HALF_Z), P(a, R_OUT + dr, PLANE_Z - OUT_HALF_Z), 0.28, extend=0.1)
    for k in range(SPOKES):
        a = 2.0 * math.pi * k / SPOKES
        g.beam("hardware", P(a, R_IN, -PLANE_Z + IN_HALF_Z), P(a, R_IN, PLANE_Z - IN_HALF_Z), 0.34, extend=0.1)
        b = a + math.pi / SPOKES
        g.beam("hardware", P(b, R_IN, -PLANE_Z + IN_HALF_Z), P(b, R_IN, PLANE_Z - IN_HALF_Z), 0.26, extend=0.1)

    # hub: drum, tiers, gear bands, glowing cores
    g.tube("gunmetal", (0.0, 0.0, -4.6), (0.0, 0.0, 4.6), HUB_R, sides=36)
    for s in (-1, 1):
        g.tube("body", (0.0, 0.0, s * 4.6), (0.0, 0.0, s * 5.4), 9.2, sides=36)
        g.tube("gunmetal", (0.0, 0.0, s * 5.4), (0.0, 0.0, s * 6.2), 6.8, sides=32)
        g.tube("hardware", (0.0, 0.0, s * 6.2), (0.0, 0.0, s * 7.0), 4.8, sides=28)
        g.tube("cyan", (0.0, 0.0, s * 7.0), (0.0, 0.0, s * 7.12), 3.0, sides=28)
        g.torus("yellow", (0.0, 0.0, s * 5.45), (0.0, 0.0, 1.0), 8.3, 0.14, 0.14, 48, 4)
        g.torus("cyan", (0.0, 0.0, s * 6.25), (0.0, 0.0, 1.0), 6.4, 0.12, 0.12, 40, 4)
        g.torus("red", (0.0, 0.0, s * 7.15), (0.0, 0.0, 1.0), 3.9, 0.12, 0.12, 32, 4)
        for tooth in range(36):
            a = 2.0 * math.pi * tooth / 36
            g.beam("steel", P(a, HUB_R - 0.2, s * 1.7), P(a, HUB_R + 1.6, s * 1.7), 0.9, 2.2, hint=Z_UP)
        for tooth in range(8):
            a = 2.0 * math.pi * (tooth + 0.5) / 8
            g.beam("hardware", P(a, 3.0, s * 7.0), P(a, 4.7, s * 7.0), 0.8, 0.5, hint=Z_UP)

    # pod hinges: two struts from the front ring to the pin, the pin itself and its collar
    d = 0.046
    for k in range(POD_COUNT):
        a = 2.0 * math.pi * k / POD_COUNT
        hinge = P(a, HINGE_R, POD_Z)
        for sign in (-1.0, 1.0):
            g.beam("gunmetal", P(a + sign * d, R_OUT + OUT_HALF_R, front), hinge, 0.62, 0.62, extend=0.1)
        g.beam("gunmetal", P(a, R_OUT + OUT_HALF_R, front), P(a, HINGE_R - 0.4, POD_Z + 1.4), 0.7, 0.5, hint=Z_UP)
        g.tube("steel", (hinge[0], hinge[1], POD_Z - 1.7), (hinge[0], hinge[1], POD_Z + 1.7), 0.55, sides=12)
        g.tube("hardware", (hinge[0], hinge[1], POD_Z + 1.0), (hinge[0], hinge[1], POD_Z + 1.35), 1.15, sides=12)
        g.tube("hardware", (hinge[0], hinge[1], POD_Z - 1.7), (hinge[0], hinge[1], POD_Z - 1.4), 0.9, sides=12)
        g.torus("cyan", (hinge[0], hinge[1], POD_Z - 1.72), (0.0, 0.0, 1.0), 0.75, 0.05, 0.05, 16, 4)

    return g


# --------------------------------------------------------------------------- the pod (origin = hinge pin)


def build_pod(mats):
    g = Group("Pod", mats)
    cy = POD_CENTER_Y

    # hinge sleeve around the wheel's pin, and the stem down to the roof
    g.tube("gunmetal", (0.0, 0.0, -0.95), (0.0, 0.0, 0.95), 0.9, sides=12)
    g.tube("hardware", (0.0, 0.0, -1.05), (0.0, 0.0, -0.9), 1.1, sides=12)
    g.tube("hardware", (0.0, 0.0, 0.9), (0.0, 0.0, 1.05), 1.1, sides=12)
    g.box("gunmetal", -0.42, 0.42, -2.05, -0.3, -0.45, 0.45)
    for side in (-1, 1):
        g.tube("steel", (side * 0.75, -0.45, 0.0), (side * 0.75, -1.9, 0.0), 0.14, sides=8)
        g.tube("hardware", (side * 0.75, -0.40, 0.0), (side * 0.75, -0.75, 0.0), 0.2, sides=8)
    g.torus("hardware", (0.0, -2.0, 0.0), (0.0, 1.0, 0.0), 1.45, 0.12, 0.12, 20, 4)
    for angle in (0.0, 90.0, 180.0, 270.0):
        r = math.radians(angle)
        g.beam("hardware", (0.0, -2.0, 0.0), (1.45 * math.cos(r), -2.0, 1.45 * math.sin(r)), 0.16, 0.12, extend=0.05)

    # roof cap, glowing rim, interior light
    g.tube("gunmetal", (0.0, -1.75, 0.0), (0.0, -2.25, 0.0), 1.55, sides=24)
    g.torus("cyan", (0.0, -2.0, 0.0), (0.0, 1.0, 0.0), 1.58, 0.06, 0.06, 24, 4)
    g.tube("lampin", (0.0, -2.30, 0.0), (0.0, -2.25, 0.0), 0.95, sides=16)

    # glass shell and its frame
    g.sphere("glass", (0.0, cy, 0.0), POD_R, segments=18, rings=10)
    # the glowing band rides at waist height and the plain ring above the rider's head, so nothing crosses the eyes
    waist = POD_FLOOR_Y + 0.95
    g.torus("cyan", (0.0, waist, 0.0), (0.0, 1.0, 0.0), math.sqrt(POD_R ** 2 - (waist - cy) ** 2) + 0.02, 0.13, 0.16, 24, 4)
    g.torus("hardware", (0.0, cy, 0.0), (1.0, 0.0, 0.0), POD_R + 0.02, 0.07, 0.07, 20, 4)
    g.torus("hardware", (0.0, cy, 0.0), (0.0, 0.0, 1.0), POD_R + 0.02, 0.07, 0.07, 20, 4)
    g.torus("hardware", (0.0, cy + 1.6, 0.0), (0.0, 1.0, 0.0), math.sqrt(POD_R ** 2 - 1.6 ** 2) + 0.02, 0.07, 0.07, 20, 4)
    for angle in (45.0, 135.0, 225.0, 315.0):
        r = math.radians(angle)
        x, z = (POD_R + 0.1) * math.cos(r), (POD_R + 0.1) * math.sin(r)
        g.box("lampb", x - 0.16, x + 0.16, waist - 0.16, waist + 0.16, z - 0.16, z + 0.16)

    # floor: disc, glowing underside, two benches
    g.tube("gunmetal", (0.0, POD_FLOOR_Y - 0.14, 0.0), (0.0, POD_FLOOR_Y, 0.0), 3.0, sides=24)
    g.torus("cyan", (0.0, POD_FLOOR_Y - 0.14, 0.0), (0.0, 1.0, 0.0), 2.96, 0.06, 0.06, 24, 4)
    for side in (-1, 1):
        g.box("body", side * 2.05 - 0.28, side * 2.05 + 0.28, POD_FLOOR_Y, POD_FLOOR_Y + 0.46, -0.95, 0.95)
        g.box("display", side * 2.05 - 0.22, side * 2.05 + 0.22, POD_FLOOR_Y + 0.46, POD_FLOOR_Y + 0.52, -0.9, 0.9)
    g.tube("hardware", (0.0, POD_FLOOR_Y - 0.14, 0.0), (0.0, POD_FLOOR_Y - 0.5, 0.0), 0.7, sides=12, radius_end=0.35)
    g.tube("steel", (0.0, POD_FLOOR_Y - 0.5, 0.0), (0.0, cy - POD_R - 0.05, 0.0), 0.12, sides=8)
    g.torus("cyan", (0.0, cy - POD_R - 0.05, 0.0), (0.0, 1.0, 0.0), 0.38, 0.05, 0.05, 16, 4)
    return g


# --------------------------------------------------------------------------- the frame


def leg_point(t, s, f):
    """Point on the centre line of a leg. t: -1 left, +1 right. f: 0 at the bearing, 1 at the foot."""
    top = (t * LEG_TOP[0], LEG_TOP[1], s * HOUSING_Z)
    foot = (t * FOOT_X, FOOT_Y, s * FOOT_Z)
    return kit.lerp3(top, foot, f)


def catwalk(g, p, s):
    """Small service platform hung off the outer face of a leg."""
    x, y, z = p
    zc = z + s * 3.0
    g.box("deck", x - 3.0, x + 3.0, y - 0.15, y + 0.1, zc - 1.8, zc + 1.8)
    g.box("hardware", x - 2.9, x + 2.9, y + 0.1, y + 0.14, zc - 1.7, zc + 1.7)
    g.beam("yellow", (x - 3.0, y + 0.1, zc + s * 1.8), (x + 3.0, y + 0.1, zc + s * 1.8), 0.1, 0.05, hint=(0.0, 1.0, 0.0))
    far = zc + s * 1.75
    railing(g, (x - 2.95, y + 0.1, far), (x + 2.95, y + 0.1, far), height=1.1, spacing=1.5)
    railing(g, (x - 2.95, y + 0.1, far), (x - 2.95, y + 0.1, zc - s * 1.75), height=1.1, spacing=1.8)
    railing(g, (x + 2.95, y + 0.1, far), (x + 2.95, y + 0.1, zc - s * 1.75), height=1.1, spacing=1.8)
    g.beam("hardware", (x, y, z), (x, y - 0.2, zc), 0.4, 0.3)


def build_frame(mats):
    g = Group("Frame", mats)

    # axle and bearings
    g.tube("steel", (0.0, 0.0, -HOUSING_Z + 2.2), (0.0, 0.0, HOUSING_Z - 2.2), 3.0, sides=24)
    for s in (-1, 1):
        z_in, z_out = s * (HOUSING_Z - 2.1), s * (HOUSING_Z + 2.3)
        g.tube("gunmetal", (0.0, 0.0, z_in), (0.0, 0.0, z_out), 6.0, sides=28)
        g.tube("hardware", (0.0, 0.0, z_in), (0.0, 0.0, s * (HOUSING_Z - 1.6)), 6.9, sides=28)
        g.tube("hardware", (0.0, 0.0, z_out), (0.0, 0.0, s * (HOUSING_Z + 2.9)), 4.4, sides=24)
        g.tube("cyan", (0.0, 0.0, s * (HOUSING_Z + 2.9)), (0.0, 0.0, s * (HOUSING_Z + 3.02)), 2.2, sides=20)
        g.torus("yellow", (0.0, 0.0, s * (HOUSING_Z + 2.95)), (0.0, 0.0, 1.0), 3.6, 0.12, 0.12, 36, 4)
        g.torus("red", (0.0, 0.0, s * (HOUSING_Z - 1.6)), (0.0, 0.0, 1.0), 6.9, 0.12, 0.12, 40, 4)
        for bolt in range(12):
            a = 2.0 * math.pi * bolt / 12
            g.tube("steel", (6.3 * math.cos(a), 6.3 * math.sin(a), z_out), (6.3 * math.cos(a), 6.3 * math.sin(a), z_out + s * 0.25), 0.2, sides=6)

    for s in (-1, 1):
        # the two legs of this A-frame
        for t in (-1, 1):
            top = (t * LEG_TOP[0], LEG_TOP[1], s * HOUSING_Z)
            foot = (t * FOOT_X, FOOT_Y + 0.2, s * FOOT_Z)
            frame = truss(g, top, foot, 2.4, 0.42, 5.0)
            truss_strip(g, "yellow", top, foot, frame, (0.0, 0.0, s), width=0.3)
            truss_strip(g, "cyan", top, foot, frame, (t, 0.0, 0.0), width=0.26)
            truss_strip(g, "red", top, foot, frame, (t, 0.0, -s), width=0.2)

            # heavy bracket at the bearing and a collar half way down
            g.beam("gunmetal", top, kit.lerp3(top, foot, 0.1), 3.2, 3.2)
            g.beam_b("hardware", U(*kit.lerp3(top, foot, 0.495)), U(*kit.lerp3(top, foot, 0.505)), 3.0, 3.0)

            # foot pad
            g.box("gunmetal", t * FOOT_X - 2.9, t * FOOT_X + 2.9, FLOOR_Y, FLOOR_Y + 1.5, s * FOOT_Z - 2.9, s * FOOT_Z + 2.9)
            g.box("red", t * FOOT_X - 2.95, t * FOOT_X + 2.95, FLOOR_Y + 0.5, FLOOR_Y + 0.62, s * FOOT_Z - 2.95, s * FOOT_Z + 2.95)
            g.box("warn", t * FOOT_X - 2.2, t * FOOT_X + 2.2, FLOOR_Y + 1.5, FLOOR_Y + 1.56, s * FOOT_Z - 2.2, s * FOOT_Z + 2.2)

            # hydraulic ram from the ground to the leg
            leg = leg_point(t, s, 0.5)
            ram_top = (leg[0] - t * 1.6, leg[1], leg[2] + s * 1.9)
            ram_foot = (t * 27.5, FLOOR_Y + 0.6, s * 29.0)
            g.tube("steel", ram_foot, kit.lerp3(ram_foot, ram_top, 0.55), 0.55, sides=10)
            g.tube("cyan", kit.lerp3(ram_foot, ram_top, 0.55), ram_top, 0.32, sides=8)
            g.tube("hardware", kit.lerp3(ram_foot, ram_top, 0.5), kit.lerp3(ram_foot, ram_top, 0.56), 0.8, sides=10)

            catwalk(g, leg_point(t, s, 0.36), s)

        # lateral ties between the two legs, and the sill under the feet
        for f in (0.3, 0.62):
            left, right = leg_point(-1, s, f), leg_point(1, s, f)
            truss(g, left, right, 1.6, 0.3, 4.0)
        left = (-FOOT_X, FLOOR_Y + 0.75, s * FOOT_Z)
        right = (FOOT_X, FLOOR_Y + 0.75, s * FOOT_Z)
        truss(g, left, right, 1.4, 0.32, 4.5)

    build_deck(g)
    return g


def build_deck(g):
    # slab, grates, under-structure
    g.box("deck", -DECK_X, DECK_X, DECK_TOP - 1.0, DECK_TOP, DECK_Z0, DECK_Z1)
    for column in range(16):
        x0 = -DECK_X + 1.0 + column * 4.9
        for row in range(2):
            z0 = DECK_Z0 + 1.2 + row * 8.7
            g.box("hardware", x0, x0 + 4.4, DECK_TOP, DECK_TOP + 0.05, z0, z0 + 7.9)
            for slat in range(6):
                zs = z0 + 0.45 + slat * 1.4
                g.box("steel", x0 + 0.15, x0 + 4.25, DECK_TOP + 0.05, DECK_TOP + 0.09, zs, zs + 0.12)
    for z in (DECK_Z0 + 1.0, (DECK_Z0 + DECK_Z1) * 0.5, DECK_Z1 - 1.0):
        g.box("gunmetal", -DECK_X + 0.5, DECK_X - 0.5, DECK_TOP - 1.7, DECK_TOP - 1.0, z - 0.4, z + 0.4)
    for column in range(7):
        x = -36.0 + column * 12.0
        for z in (DECK_Z0 + 1.0, DECK_Z1 - 1.0):
            g.tube("gunmetal", (x, FLOOR_Y, z), (x, DECK_TOP - 1.0, z), 0.5, sides=10)
            g.box("hardware", x - 0.8, x + 0.8, FLOOR_Y, FLOOR_Y + 0.25, z - 0.8, z + 0.8)

    # neon border, safety bands
    g.box("cyan", -DECK_X + 0.3, DECK_X - 0.3, DECK_TOP + 0.002, DECK_TOP + 0.07, DECK_Z0 + 0.3, DECK_Z0 + 0.5)
    g.box("cyan", -DECK_X + 0.3, -DECK_X + 0.5, DECK_TOP + 0.002, DECK_TOP + 0.07, DECK_Z0 + 0.3, DECK_Z1 - 0.3)
    g.box("cyan", DECK_X - 0.5, DECK_X - 0.3, DECK_TOP + 0.002, DECK_TOP + 0.07, DECK_Z0 + 0.3, DECK_Z1 - 0.3)
    g.box("hardware", -DECK_X + 0.5, DECK_X - 0.5, DECK_TOP, DECK_TOP + 0.06, DECK_Z1 - 1.3, DECK_Z1 - 0.5)
    for i in range(66):
        x = -DECK_X + 1.0 + i * 1.2
        g.beam("warn", (x, DECK_TOP + 0.06, DECK_Z1 - 1.3), (x + 0.5, DECK_TOP + 0.06, DECK_Z1 - 0.5), 0.34, 0.03, hint=(0.0, 1.0, 0.0))
    g.box("red", -DECK_X + 0.5, DECK_X - 0.5, DECK_TOP + 0.002, DECK_TOP + 0.07, DECK_Z1 - 0.5, DECK_Z1 - 0.38)

    # rails: front edge (two stair openings), both sides, back edge (gate opening)
    top = DECK_TOP
    gap = 2.2
    railing(g, (-DECK_X, top, DECK_Z0), (-STAIR_X - gap, top, DECK_Z0))
    railing(g, (-STAIR_X + gap, top, DECK_Z0), (STAIR_X - gap, top, DECK_Z0))
    railing(g, (STAIR_X + gap, top, DECK_Z0), (DECK_X, top, DECK_Z0))
    railing(g, (-DECK_X, top, DECK_Z0), (-DECK_X, top, DECK_Z1))
    railing(g, (DECK_X, top, DECK_Z0), (DECK_X, top, DECK_Z1))
    railing(g, (-DECK_X, top, DECK_Z1), (-4.8, top, DECK_Z1))
    railing(g, (4.8, top, DECK_Z1), (DECK_X, top, DECK_Z1))

    # stairs down to the walk slab, two flights
    steps, rise, run = 19, 0.25, 0.36
    for side in (-1, 1):
        cx = side * STAIR_X
        for i in range(steps):
            y = DECK_TOP - rise * (i + 1)
            z1 = DECK_Z0 - run * i
            z0 = z1 - run
            g.box("hardware", cx - 1.6, cx + 1.6, y - 0.06, y, z0, z1)
            g.box("warn", cx - 1.6, cx + 1.6, y, y + 0.02, z0, z0 + 0.05)
        z_end = DECK_Z0 - run * steps
        y_end = DECK_TOP - rise * steps
        for edge in (-1, 1):
            x = cx + edge * 1.7
            g.beam("gunmetal", (x, DECK_TOP - 0.2, DECK_Z0), (x, y_end - 0.2, z_end), 0.16, 0.5, hint=(1.0, 0.0, 0.0))
            g.beam("steel", (x, DECK_TOP + 1.05, DECK_Z0), (x, y_end + 1.05, z_end), 0.08, extend=0.05)
            for post in range(0, steps + 1, 3):
                f = post / steps
                px, py, pz = x, DECK_TOP - rise * steps * f, DECK_Z0 + (z_end - DECK_Z0) * f
                g.box("gunmetal", px - 0.04, px + 0.04, py, py + 1.05, pz - 0.04, pz + 0.04)
            g.beam("cyan", (x, DECK_TOP + 0.9, DECK_Z0), (x, y_end + 0.9, z_end), 0.05, extend=0.05)
        # queuing gate at the top of each flight
        for edge in (-1, 1):
            g.box("gunmetal", cx + edge * 1.7 - 0.14, cx + edge * 1.7 + 0.14, DECK_TOP, DECK_TOP + 1.3, DECK_Z0 + 0.8, DECK_Z0 + 1.1)
            g.box("cyan", cx + edge * 1.7 - 0.08, cx + edge * 1.7 + 0.08, DECK_TOP + 1.05, DECK_TOP + 1.25, DECK_Z0 + 0.74, DECK_Z0 + 0.8)

    # boarding gate in front of the pods
    for side in (-1, 1):
        gx = side * 3.2
        g.box("gunmetal", gx - 0.18, gx + 0.18, DECK_TOP, DECK_TOP + 1.5, DECK_Z1 - 1.9, DECK_Z1 - 1.5)
        g.box("lampa", gx - 0.1, gx + 0.1, DECK_TOP + 1.2, DECK_TOP + 1.4, DECK_Z1 - 2.0, DECK_Z1 - 1.9)
        g.beam("red", (gx - side * 0.18, DECK_TOP + 0.95, DECK_Z1 - 1.7), (side * 0.5, DECK_TOP + 0.95, DECK_Z1 - 1.7), 0.09, 0.09)
        g.beam("warn", (gx - side * 0.18, DECK_TOP + 0.65, DECK_Z1 - 1.7), (side * 0.5, DECK_TOP + 0.65, DECK_Z1 - 1.7), 0.07, 0.07)
    g.box("hardware", -3.0, 3.0, DECK_TOP + 0.06, DECK_TOP + 0.08, DECK_Z1 - 2.2, DECK_Z1 - 0.5)
    g.box("yellow", -3.0, 3.0, DECK_TOP + 0.08, DECK_TOP + 0.1, DECK_Z1 - 0.55, DECK_Z1 - 0.45)

    # queue posts and belts between the stairs and the gate
    for row_x in (-9.0, 9.0):
        for index in range(5):
            z = DECK_Z0 + 4.0 + index * 3.2
            g.tube("gunmetal", (row_x, DECK_TOP, z), (row_x, DECK_TOP + 1.0, z), 0.07, sides=8)
            g.tube("steel", (row_x, DECK_TOP + 1.0, z), (row_x, DECK_TOP + 1.05, z), 0.14, sides=8)
            if index > 0:
                g.beam("red", (row_x, DECK_TOP + 0.95, z - 3.2), (row_x, DECK_TOP + 0.95, z), 0.04, 0.08, hint=(1.0, 0.0, 0.0))

    # ticket terminal on the front edge, to the right of the stairs
    tx, tz = 14.0, DECK_Z0 + 1.3
    g.box("body", tx - 0.55, tx + 0.55, DECK_TOP, DECK_TOP + 1.85, tz - 0.35, tz + 0.35)
    g.box("gunmetal", tx - 0.62, tx + 0.62, DECK_TOP + 1.85, DECK_TOP + 2.0, tz - 0.42, tz + 0.42)
    g.box("hardware", tx - 0.62, tx + 0.62, DECK_TOP, DECK_TOP + 0.2, tz - 0.42, tz + 0.42)
    g.box("screen", tx - 0.4, tx + 0.4, DECK_TOP + 1.18, DECK_TOP + 1.7, tz - 0.38, tz - 0.35)
    g.box("cyan", tx - 0.44, tx + 0.44, DECK_TOP + 1.68, DECK_TOP + 1.73, tz - 0.4, tz - 0.35)
    g.box("cyan", tx - 0.44, tx + 0.44, DECK_TOP + 1.15, DECK_TOP + 1.2, tz - 0.4, tz - 0.35)
    g.box("display", tx - 0.3, tx + 0.3, DECK_TOP + 0.85, DECK_TOP + 0.95, tz - 0.38, tz - 0.34)
    for column in range(3):
        for row in range(3):
            kx = tx - 0.2 + column * 0.2
            ky = DECK_TOP + 0.4 + row * 0.13
            g.box("steel", kx - 0.05, kx + 0.05, ky, ky + 0.08, tz - 0.4, tz - 0.35)
    g.box("yellow", tx + 0.58, tx + 0.64, DECK_TOP + 0.3, DECK_TOP + 1.7, tz - 0.3, tz + 0.3)


# --------------------------------------------------------------------------- previews

def add_ground(mats):
    g = Group("PreviewGround", mats)
    g.box("concrete", -260.0, 260.0, FLOOR_Y - 0.4, FLOOR_Y, -300.0, 220.0)
    return g.build()


PREVIEW_VIEWS = (
    ("preview", (-150.0, -22.0, -235.0), (0.0, -10.0, 0.0), 28),
    ("preview_front", (0.0, -30.0, -260.0), (0.0, -6.0, 0.0), 30),
    ("preview_side", (230.0, -20.0, -30.0), (0.0, -8.0, -4.0), 30),
    ("preview_hub", (-34.0, 4.0, -52.0), (0.0, 0.0, -6.0), 30),
    ("preview_deck", (-52.0, -56.0, -70.0), (0.0, -66.0, -18.0), 28),
    ("preview_pod", (-14.0, -60.0, -28.0), (0.0, -66.0, -8.6), 34),
    ("preview_pod_inside", (0.0, -64.5, -6.2), (0.0, -66.0, -9.5), 20),
)


def main():
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    kit.clear_scene()
    mats = {
        "body": kit.make_material("Body", BODY, 0.38, metallic=0.45),
        "gunmetal": kit.make_material("Gunmetal", GUNMETAL, 0.30, metallic=0.85),
        "hardware": kit.make_material("Hardware", HARDWARE, 0.32, metallic=0.85),
        "steel": kit.make_material("Steel", STEEL, 0.20, metallic=0.95),
        "deck": kit.make_material("Deck", DECK, 0.55, metallic=0.4),
        "warn": kit.make_material("Warn", WARN, 0.4, emission=0.5),
        "red": kit.make_material("Red", RED, 0.18, emission=1.8),
        "cyan": kit.make_material("Cyan", CYAN, 0.18, emission=1.8),
        "yellow": kit.make_material("Yellow", YELLOW, 0.18, emission=1.8),
        "lampa": kit.make_material("LampA", LAMP_A, 0.18, emission=2.2),
        "lampb": kit.make_material("LampB", LAMP_B, 0.18, emission=2.2),
        "lampc": kit.make_material("LampC", LAMP_C, 0.18, emission=2.2),
        "glass": kit.make_material("Glass", GLASS, 0.05, emission=0.15),
        "lampin": kit.make_material("LampIn", LAMP_IN, 0.3, emission=2.0),
        "screen": kit.make_material("Screen", SCREEN, 0.22, emission=0.9),
        "display": kit.make_material("Display", DISPLAY, 0.2, emission=0.3),
        "concrete": kit.make_material("Concrete", (0.20, 0.20, 0.21, 1.0), 0.85),
    }
    try:
        mats["glass"].surface_render_method = "BLENDED"
        mats["glass"].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.35
    except Exception as error:  # the preview then shows the glass opaque
        print("glass alpha unavailable:", error)

    groups = {"Wheel": build_wheel(mats), "Pod": build_pod(mats), "Frame": build_frame(mats)}
    built = {}
    for name, group in groups.items():
        obj = group.build(name)
        kit.report(name, obj, group)
        kit.export_fbx(obj, out(name))
        built[name] = obj

    # previews: the wheel as it would stand, twelve pods on their hinges
    built["Pod"].location = U(*P(0.0, HINGE_R, POD_Z))
    for k in range(1, POD_COUNT):
        a = 2.0 * math.pi * k / POD_COUNT
        kit.instance(built["Pod"], "PodPreview%d" % k, P(a, HINGE_R, POD_Z))
    add_ground(mats)
    kit.add_preview_rig((-120.0, 90.0, -160.0), (-60.0, -50.0, -90.0), (30.0, -50.0, -70.0), clip_end=1200.0)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    kit.render_preview(ROOT, PREVIEW_VIEWS)
    print("WROTE", BLEND_PATH)


if __name__ == "__main__":
    main()
