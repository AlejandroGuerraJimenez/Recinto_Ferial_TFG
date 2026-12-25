"""Sci-fi duck fishing booth (Cyber Ducks): one cabinet with the glowing water tank built inside.

Authored in Unity metres (Y up). The origin is the middle of the floor under the tank's row of the booth and
the front, where the player stands and leans over the counter, faces -Z. Unity places it a few metres in front
of the player without any rotation.

Separate FBXs, so the scripted parts stay apart:
  Booth      the static cabinet: plinth, counter bar, tank basin, opening, header, scoreboard frame, sign,
             wiring, vents, LED strips and the catch tray on the right wing
  Water      the glowing disc inside the basin, centred on its surface. Unity pulses it
  Swirl      three spiral arms that lie on the water. Unity turns them slowly
  Duck       one robot duck, centred on its body, looking toward +Z. Unity tints body, wings and belly
  DuckRing   the ring on its back that the hook catches, centred on itself, axis Z
  Rod        the fishing rod: origin in the middle of the grip, pointing toward +Z, 0.67 m long
  Hook       the hook at the end of the line, origin at its top, bend 0.12 m below

Materials are repainted in Unity by lowercase name:
  body, gunmetal, plinth, hardware, steel, display, screen, cyan, orange, yellow, warn, bumper, lamp,
  water, ripple, duckbody, duckwing, belly, beak, ring.
"""

import math
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.abspath(os.path.join(ROOT, "..", "shared")))

import bpy  # noqa: E402

import kit  # noqa: E402
from kit import Group  # noqa: E402

PROJECT = os.path.abspath(os.path.join(ROOT, "..", ".."))
BLEND_PATH = os.path.join(ROOT, "Booth.blend")
OUT_DIR = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models", "DuckFishing")

BODY = (0.05, 0.08, 0.18, 1.0)
GUNMETAL = (0.17, 0.19, 0.23, 1.0)
PLINTH = (0.03, 0.045, 0.09, 1.0)
HARDWARE = (0.10, 0.10, 0.12, 1.0)
STEEL = (0.62, 0.64, 0.70, 1.0)
DISPLAY = (0.02, 0.04, 0.08, 1.0)
SCREEN = (0.03, 0.14, 0.24, 1.0)
CYAN = (0.35, 0.86, 1.0, 1.0)
ORANGE = (1.0, 0.27, 0.02, 1.0)
YELLOW = (1.0, 0.82, 0.10, 1.0)
WARN = (0.93, 0.74, 0.12, 1.0)
BUMPER = (0.70, 0.08, 0.10, 1.0)
LAMP = (1.0, 0.12, 0.04, 1.0)
WATER = (0.04, 0.42, 0.78, 1.0)
RIPPLE = (0.55, 0.95, 1.0, 1.0)
DUCK_BODY = (0.98, 0.82, 0.12, 1.0)
DUCK_WING = (0.76, 0.62, 0.08, 1.0)
BELLY = (0.90, 0.92, 0.95, 1.0)
BEAK = (0.95, 0.46, 0.08, 1.0)
RING = (0.93, 0.72, 0.28, 1.0)

# ---- layout. Keep these in sync with DuckFishingMachineLayout.cs.
CAB_X = 1.55
CAB_FRONT, CAB_BACK = -0.72, 1.65
BACK_FACE = 1.58                       # inner face of the back wall
OPEN_X = 1.20                          # the opening, between the pillars
OPEN_TOP = 2.20
DECK_Y = 0.73                          # floor of the interior
COUNTER_TOP = 0.98
COUNTER_X = 1.80
COUNTER_FRONT = -1.30
START_SEAT = (-0.20, COUNTER_TOP, -1.15)
HEADER_TOP = 2.55
ROOF_Y0, ROOF_Y1 = 2.55, 2.66
TANK = (0.0, 0.50)                     # centre (x, z)
TANK_IN, TANK_OUT = 0.90, 1.02
WALL_TOP = 0.84
WATER_Y = 0.78
BOARD_X = 0.97
BOARD_Y0, BOARD_Y1 = 2.48, 3.28
BOARD_FRONT = -0.88
SCREEN_FACE = -0.89
SIGN_X = 0.98
SIGN_Y0, SIGN_Y1 = 3.32, 3.70
SIGN_FACE = -0.625
TRAY_X0, TRAY_X1 = 1.80, 3.10
TRAY_Z0, TRAY_Z1 = -1.30, -0.04
TRAY_COLS = (2.02, 2.45, 2.88)
TRAY_ROWS = (-0.84, -0.36)
DUCK_PATH = 0.60

Z_UP = (0.0, 0.0, 1.0)
Y_UP = (0.0, 1.0, 0.0)


def out(name):
    return os.path.join(OUT_DIR, name + ".fbx")


def polar(radius, degrees, centre=(0.0, 0.0)):
    angle = math.radians(degrees)
    return centre[0] + radius * math.cos(angle), centre[1] + radius * math.sin(angle)


def bar(g, key, x0, x1, y0, y1, face_z, depth=0.02):
    """Strip stuck into a face that looks toward -Z and standing proud of it."""
    g.box(key, x0, x1, y0, y1, face_z - depth, face_z + 0.004)


def outline(g, key, points, face_z, width=0.03, depth=0.02):
    count = len(points)
    for i in range(count):
        x0, y0 = points[i]
        x1, y1 = points[(i + 1) % count]
        g.beam(key, (x0, y0, face_z - depth * 0.5), (x1, y1, face_z - depth * 0.5), width, depth, hint=Z_UP, extend=width * 0.5)


def rect_frame(g, key, x0, x1, y0, y1, face_z, width=0.025, depth=0.02):
    outline(g, key, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], face_z, width, depth)


def rivets(g, key, x0, x1, y0, y1, face_z, radius=0.012):
    for x in (x0, x1):
        for y in (y0, y1):
            g.tube(key, (x, y, face_z + 0.003), (x, y, face_z - 0.01), radius, sides=6)


def cable(g, points, radius=0.022, key="hardware"):
    for index in range(len(points) - 1):
        g.tube(key, points[index], points[index + 1], radius, sides=6, extend=radius * 0.7)


def vent_slots(g, key, x0, x1, y0, y1, face_z, count, horizontal=True, depth=0.012):
    for i in range(count):
        t = (i + 0.5) / count
        if horizontal:
            y = y0 + (y1 - y0) * t
            g.box(key, x0, x1, y - 0.012, y + 0.012, face_z - depth, face_z + 0.004)
        else:
            x = x0 + (x1 - x0) * t
            g.box(key, x - 0.012, x + 0.012, y0, y1, face_z - depth, face_z + 0.004)


def side_box(g, key, sign, face_x, depth, y0, y1, z0, z1):
    """Box stuck on a side face at x = face_x, growing toward sign (-1 toward -X, +1 toward +X)."""
    g.box(key, face_x - sign * 0.004, face_x + sign * depth, y0, y1, z0, z1)


def side_vents(g, key, sign, face_x, y0, y1, z0, z1, count):
    for i in range(count):
        t = (i + 0.5) / count
        y = y0 + (y1 - y0) * t
        side_box(g, key, sign, face_x, 0.012, y - 0.012, y + 0.012, z0, z1)


def hazard_stripe(g, x0, x1, y0, y1, face_z, step=0.14):
    count = int(round((x1 - x0) / step))
    for i in range(count):
        key = "warn" if i % 2 == 0 else "hardware"
        g.box(key, x0 + i * step, x0 + (i + 1) * step, y0, y1, face_z - 0.006, face_z + 0.004)


# --------------------------------------------------------------------------- the booth

def build_cabinet(g):
    """Plinth, body, pillars, header, roof and the counter bar."""
    g.box("plinth", -CAB_X - 0.12, CAB_X + 0.12, 0.0, 0.12, CAB_FRONT - 0.10, CAB_BACK + 0.10)
    g.box("body", -CAB_X, CAB_X, 0.12, DECK_Y, CAB_FRONT, CAB_BACK)
    g.box("gunmetal", -OPEN_X, OPEN_X, DECK_Y, DECK_Y + 0.03, -0.60, BACK_FACE)         # interior deck plate
    g.box("body", -OPEN_X, OPEN_X, DECK_Y, COUNTER_TOP - 0.03, CAB_FRONT, -0.55)         # sill under the opening
    for sign in (-1, 1):
        g.box("body", min(sign * OPEN_X, sign * CAB_X), max(sign * OPEN_X, sign * CAB_X), DECK_Y, HEADER_TOP, CAB_FRONT, CAB_BACK)
    g.box("body", -OPEN_X, OPEN_X, DECK_Y, OPEN_TOP, BACK_FACE, CAB_BACK)
    g.box("body", -CAB_X, CAB_X, OPEN_TOP, HEADER_TOP, CAB_FRONT, CAB_BACK)
    g.box("gunmetal", -CAB_X - 0.11, CAB_X + 0.11, ROOF_Y0, ROOF_Y1, CAB_FRONT - 0.12, CAB_BACK + 0.11)

    # counter bar: a sturdy slab on a recessed apron, with a steel top plate and a lip that glows
    g.box("body", -COUNTER_X + 0.08, COUNTER_X - 0.08, 0.12, 0.86, COUNTER_FRONT + 0.08, CAB_FRONT + 0.02)
    g.box("gunmetal", -COUNTER_X, COUNTER_X, 0.86, 0.94, COUNTER_FRONT, CAB_FRONT + 0.12)
    g.box("steel", -COUNTER_X + 0.03, COUNTER_X - 0.03, 0.94, COUNTER_TOP, COUNTER_FRONT + 0.03, CAB_FRONT + 0.09)
    bar(g, "orange", -COUNTER_X + 0.1, COUNTER_X - 0.1, 0.885, 0.905, COUNTER_FRONT, 0.012)
    hazard_stripe(g, -COUNTER_X + 0.12, COUNTER_X - 0.12, COUNTER_TOP - 0.002, COUNTER_TOP + 0.006, COUNTER_FRONT + 0.05)


def build_counter_apron(g):
    apron_z = COUNTER_FRONT + 0.08
    bar(g, "cyan", -COUNTER_X + 0.14, COUNTER_X - 0.14, 0.14, 0.17, apron_z, 0.014)
    for x0, x1 in ((-1.55, -0.70), (0.70, 1.55)):
        g.box("hardware", x0, x1, 0.26, 0.74, apron_z - 0.016, apron_z + 0.004)
        rect_frame(g, "cyan", x0 + 0.03, x1 - 0.03, 0.29, 0.71, apron_z - 0.016, 0.02, 0.012)
        rivets(g, "steel", x0 + 0.07, x1 - 0.07, 0.33, 0.67, apron_z - 0.016)
        vent_slots(g, "display", x0 + 0.18, x1 - 0.18, 0.36, 0.64, apron_z - 0.016, 5)
    # steel nameplate in the middle
    g.box("steel", -0.42, 0.42, 0.40, 0.70, apron_z - 0.022, apron_z + 0.004)
    rect_frame(g, "hardware", -0.40, 0.40, 0.42, 0.68, apron_z - 0.022, 0.016, 0.012)
    rivets(g, "hardware", -0.37, 0.37, 0.45, 0.65, apron_z - 0.022, 0.011)
    g.box("hardware", -0.12, 0.12, 0.54, 0.56, apron_z - 0.03, apron_z - 0.022)
    # corner guards at the counter ends
    for sign in (-1, 1):
        g.box("gunmetal", sign * 1.74 - 0.07, sign * 1.74 + 0.07, 0.12, 0.88, apron_z - 0.06, apron_z + 0.1)
        bar(g, "orange", sign * 1.74 - 0.025, sign * 1.74 + 0.025, 0.2, 0.8, apron_z - 0.06, 0.012)


def build_frontage(g):
    """Pillar fronts, opening trim, header and roof lights."""
    for sign in (-1, 1):
        x_in, x_out = sign * OPEN_X, sign * CAB_X
        xa, xb = min(x_in, x_out), max(x_in, x_out)
        # panel on the pillar front, a vent column and a hazard band
        g.box("hardware", xa + 0.05, xb - 0.05, 1.20, 2.10, CAB_FRONT - 0.016, CAB_FRONT + 0.004)
        rect_frame(g, "cyan", xa + 0.07, xb - 0.07, 1.23, 2.07, CAB_FRONT - 0.016, 0.014, 0.012)
        vent_slots(g, "display", xa + 0.09, xb - 0.09, 1.34, 1.94, CAB_FRONT - 0.016, 7)
        rivets(g, "steel", xa + 0.09, xb - 0.09, 1.28, 2.02, CAB_FRONT - 0.016)
        hazard_stripe(g, xa + 0.05, xb - 0.05, 0.78, 0.86, CAB_FRONT, step=0.0875)
        g.box("hardware", xa + 0.04, xb - 0.04, 0.73, 0.78, CAB_FRONT - 0.02, CAB_FRONT + 0.004)
        # glowing edge of the opening
        bar(g, "orange", min(sign * (OPEN_X - 0.06), x_in), max(sign * (OPEN_X - 0.06), x_in), 1.02, 2.16, CAB_FRONT, 0.02)
    bar(g, "cyan", -OPEN_X + 0.06, OPEN_X - 0.06, OPEN_TOP - 0.05, OPEN_TOP - 0.01, CAB_FRONT, 0.02)

    # header front: vent grilles at both ends, hidden mostly behind the scoreboard
    for sign in (-1, 1):
        xa, xb = (1.02, 1.50) if sign > 0 else (-1.50, -1.02)
        g.box("hardware", xa, xb, 2.26, 2.50, CAB_FRONT - 0.016, CAB_FRONT + 0.004)
        vent_slots(g, "display", xa + 0.04, xb - 0.04, 2.30, 2.46, CAB_FRONT - 0.016, 4)
    bar(g, "orange", -1.40, 1.40, 2.215, 2.245, CAB_FRONT, 0.012)

    # roof lights and edge
    roof_front = CAB_FRONT - 0.12
    bar(g, "cyan", -CAB_X - 0.06, CAB_X + 0.06, ROOF_Y0 + 0.02, ROOF_Y0 + 0.05, roof_front, 0.014)
    for sign in (-1, 1):
        side_box(g, "cyan", sign, sign * (CAB_X + 0.11), 0.014, ROOF_Y0 + 0.02, ROOF_Y0 + 0.05, roof_front + 0.04, CAB_BACK + 0.06)
        g.box("cyan", sign * 1.30 - 0.04, sign * 1.30 + 0.04, ROOF_Y1, ROOF_Y1 + 0.012, -0.2, 1.4)
    g.box("hardware", -0.4, 0.4, ROOF_Y1, ROOF_Y1 + 0.1, 0.5, 1.2)
    for x in (-0.28, 0.0, 0.28):
        g.box("lamp", x - 0.05, x + 0.05, ROOF_Y1 + 0.1, ROOF_Y1 + 0.116, 0.74, 0.96)


def build_sides_and_back(g):
    for sign in (-1, 1):
        face = sign * (CAB_X)
        # panel seams
        for z in (-0.20, 0.45, 1.10):
            side_box(g, "hardware", sign, face, 0.012, 0.16, 2.50, z - 0.012, z + 0.012)
        for y in (0.9, 1.5, 2.1):
            side_box(g, "hardware", sign, face, 0.010, y - 0.01, y + 0.01, -0.70, 1.62)
        side_box(g, "cyan", sign, face, 0.012, 0.15, 0.18, -0.68, 1.60)
        side_box(g, "orange", sign, face, 0.012, 2.30, 2.33, -0.68, 1.60)
    # right wall: a service door with a lit window and a handle
    side_box(g, "hardware", 1, CAB_X, 0.03, 0.40, 1.90, 0.20, 1.00)
    side_box(g, "gunmetal", 1, CAB_X + 0.03, 0.02, 0.44, 1.86, 0.24, 0.96)
    side_box(g, "screen", 1, CAB_X + 0.05, 0.01, 1.22, 1.72, 0.40, 0.80)
    side_box(g, "cyan", 1, CAB_X + 0.05, 0.015, 1.20, 1.22, 0.38, 0.82)
    side_box(g, "cyan", 1, CAB_X + 0.05, 0.015, 1.72, 1.74, 0.38, 0.82)
    side_box(g, "steel", 1, CAB_X + 0.05, 0.05, 0.86, 1.06, 0.85, 0.89)
    side_vents(g, "display", 1, CAB_X + 0.05, 0.56, 1.08, 0.34, 0.86, 5)
    # left wall: vents, a junction box and a conduit with colour wires
    side_vents(g, "display", -1, -CAB_X, 1.40, 2.10, 0.10, 0.90, 7)
    side_box(g, "hardware", -1, -CAB_X, 0.10, 0.50, 1.10, 0.30, 0.80)
    side_box(g, "lamp", -1, -CAB_X - 0.10, 0.012, 0.92, 0.98, 0.36, 0.44)
    side_box(g, "orange", -1, -CAB_X - 0.10, 0.012, 0.92, 0.98, 0.50, 0.58)
    cable(g, [(-CAB_X - 0.06, 0.5, 1.1), (-CAB_X - 0.06, 2.3, 1.1)], 0.05, "hardware")
    cable(g, [(-CAB_X - 0.10, 0.6, 1.12), (-CAB_X - 0.10, 2.3, 1.12)], 0.016, "bumper")
    cable(g, [(-CAB_X - 0.10, 0.6, 1.08), (-CAB_X - 0.10, 2.3, 1.08)], 0.016, "warn")
    # back
    for x0, x1 in ((-1.35, -0.35), (0.35, 1.35)):
        bar(g, "hardware", x0, x1, 0.4, 1.9, CAB_BACK + 0.0, 0.02)
        vent_slots(g, "display", x0 + 0.1, x1 - 0.1, 0.7, 1.5, CAB_BACK, 6)
    g.box("cyan", -1.5, 1.5, 0.15, 0.18, CAB_BACK, CAB_BACK + 0.014)


def build_interior(g):
    face = BACK_FACE
    # back wall: panels, glowing monitors, lamps and cable runs
    bar(g, "gunmetal", -1.12, -0.30, 1.05, 2.05, face, 0.025)
    bar(g, "gunmetal", 0.30, 1.12, 1.05, 2.05, face, 0.025)
    rect_frame(g, "cyan", -1.06, -0.36, 1.12, 1.98, face - 0.025, 0.018, 0.012)
    rect_frame(g, "orange", 0.36, 1.06, 1.12, 1.98, face - 0.025, 0.018, 0.012)
    bar(g, "screen", -0.98, -0.44, 1.40, 1.90, face - 0.025, 0.012)
    bar(g, "screen", 0.44, 0.98, 1.42, 1.90, face - 0.025, 0.012)
    for x in (-0.86, -0.72, -0.58):
        bar(g, "cyan", x - 0.04, x + 0.04, 1.58, 1.60, face - 0.037, 0.008)
    vent_slots(g, "display", 0.48, 0.94, 1.18, 1.34, face - 0.025, 3)
    vent_slots(g, "display", -0.94, -0.48, 1.16, 1.32, face - 0.025, 3)
    for i, key in enumerate(("lamp", "yellow", "cyan", "lamp")):
        bar(g, key, -0.14 + i * 0.09, -0.08 + i * 0.09, 1.86, 1.92, face - 0.02, 0.008)
    g.box("hardware", -0.22, 0.22, 0.76, 1.00, face - 0.18, face)
    g.box("steel", -0.12, 0.12, 0.88, 0.90, face - 0.185, face - 0.17)
    # thick pipes and loose wires on the back wall
    cable(g, [(-0.2, 1.0, face - 0.06), (-0.2, 2.1, face - 0.06)], 0.045, "steel")
    cable(g, [(0.2, 1.0, face - 0.06), (0.2, 2.1, face - 0.06)], 0.045, "steel")
    cable(g, [(-1.15, 2.0, face - 0.05), (-0.8, 2.12, face - 0.07), (-0.2, 2.1, face - 0.06)], 0.02, "bumper")
    cable(g, [(1.15, 1.8, face - 0.05), (0.8, 2.12, face - 0.07), (0.2, 2.1, face - 0.06)], 0.02, "warn")
    cable(g, [(-1.15, 0.9, face - 0.05), (-0.6, 0.95, face - 0.08), (-0.2, 1.0, face - 0.06)], 0.018, "cyan")
    # side walls inside the opening
    for sign in (-1, 1):
        wall = sign * OPEN_X
        grow = -sign
        side_box(g, "gunmetal", grow, wall, 0.025, 1.05, 2.05, 0.15, 1.45)
        side_box(g, "hardware", grow, wall, 0.045, 1.15, 1.40, 0.35, 0.70)
        side_box(g, "screen" if sign < 0 else "display", grow, wall, 0.06, 1.25, 1.34, 0.40, 0.65)
        side_vents(g, "display", grow, wall, 1.55, 1.95, 0.30, 1.30, 5)
        side_box(g, "cyan", grow, wall, 0.05, 1.03, 1.06, 0.1, 1.5)
        cable(g, [(wall + grow * 0.06, 0.8, 1.2), (wall + grow * 0.06, 2.2, 1.2)], 0.034, "hardware")
        cable(g, [(wall + grow * 0.075, 0.9, 1.26), (wall + grow * 0.075, 2.15, 1.26)], 0.014, "bumper" if sign > 0 else "warn")
    # ceiling lamp over the tank
    cx, cz = TANK
    g.tube("hardware", (cx, OPEN_TOP, cz), (cx, OPEN_TOP - 0.10, cz), 0.66, sides=28)
    g.tube("cyan", (cx, OPEN_TOP - 0.10, cz), (cx, OPEN_TOP - 0.115, cz), 0.52, sides=28)
    g.torus("steel", (cx, OPEN_TOP - 0.10, cz), Y_UP, 0.64, 0.015, 0.018, 28, 4)


def build_tank(g):
    cx, cz = TANK
    steps = 36
    mid_r = (TANK_IN + TANK_OUT) * 0.5
    y_mid = (DECK_Y + WALL_TOP) * 0.5
    chord = 2.0 * mid_r * math.sin(math.pi / steps)
    for i in range(steps):
        ax, az = polar(mid_r, 360.0 * i / steps, (cx, cz))
        bx, bz = polar(mid_r, 360.0 * (i + 1) / steps, (cx, cz))
        g.beam("gunmetal", (ax, y_mid, az), (bx, y_mid, bz), TANK_OUT - TANK_IN, WALL_TOP - DECK_Y, hint=Y_UP, extend=chord * 0.04)
    # base collar and glowing rim
    for i in range(steps):
        ax, az = polar(TANK_OUT + 0.06, 360.0 * i / steps, (cx, cz))
        bx, bz = polar(TANK_OUT + 0.06, 360.0 * (i + 1) / steps, (cx, cz))
        g.beam("hardware", (ax, DECK_Y + 0.02, az), (bx, DECK_Y + 0.02, bz), 0.14, 0.05, hint=Y_UP, extend=0.02)
    g.torus("cyan", (cx, WALL_TOP + 0.006, cz), Y_UP, mid_r, 0.012, 0.05, 48, 4)
    g.torus("cyan", (cx, DECK_Y + 0.05, cz), Y_UP, TANK_OUT + 0.08, 0.008, 0.008, 48, 4)
    # red bumpers
    for i in range(8):
        angle = 45.0 * i + 22.5
        ax, az = polar(mid_r, angle - 6.5, (cx, cz))
        bx, bz = polar(mid_r, angle + 6.5, (cx, cz))
        g.beam("bumper", (ax, WALL_TOP + 0.045, az), (bx, WALL_TOP + 0.045, bz), 0.14, 0.09, hint=Y_UP, extend=0.01)
        px, pz = polar(mid_r, angle, (cx, cz))
        g.tube("steel", (px, WALL_TOP + 0.09, pz), (px, WALL_TOP + 0.10, pz), 0.012, sides=6)
    # inside the basin: a darker bed under the water
    g.tube("hardware", (cx, DECK_Y + 0.03, cz), (cx, DECK_Y + 0.05, cz), TANK_IN - 0.01, sides=36)


def build_scoreboard(g):
    x = BOARD_X
    g.box("gunmetal", -x, x, BOARD_Y0, BOARD_Y1, BOARD_FRONT, CAB_FRONT)
    g.box("display", -(x - 0.06), x - 0.06, BOARD_Y0 + 0.06, BOARD_Y1 - 0.06, SCREEN_FACE, BOARD_FRONT + 0.012)
    rect_frame(g, "cyan", -(x - 0.04), x - 0.04, BOARD_Y0 + 0.04, BOARD_Y1 - 0.04, BOARD_FRONT, 0.02, 0.016)
    rivets(g, "steel", -(x - 0.02), x - 0.02, BOARD_Y0 + 0.02, BOARD_Y1 - 0.02, BOARD_FRONT, 0.012)
    for side in (-1, 1):
        # end caps with a coloured light bar, and a bracket back to the roof
        g.box("hardware", side * (x + 0.02) - 0.03, side * (x + 0.02) + 0.03, BOARD_Y0 + 0.08, BOARD_Y1 - 0.08, BOARD_FRONT + 0.02, CAB_FRONT - 0.02)
        g.box("orange" if side > 0 else "cyan", side * (x + 0.055) - 0.014, side * (x + 0.055) + 0.014, BOARD_Y0 + 0.16, BOARD_Y1 - 0.16, BOARD_FRONT + 0.05, CAB_FRONT - 0.05)
        g.tube("hardware", (side * 0.82, ROOF_Y1, -0.4), (side * 0.82, BOARD_Y0 + 0.12, -0.78), 0.035, sides=6)
    # a little tilt rail under the board
    g.box("steel", -0.3, 0.3, BOARD_Y0 - 0.04, BOARD_Y0, BOARD_FRONT + 0.02, CAB_FRONT)


def build_sign(g):
    x = SIGN_X
    back = SIGN_FACE + 0.22
    g.box("gunmetal", -x, x, SIGN_Y0, SIGN_Y1, SIGN_FACE, back)
    g.box("display", -(x - 0.07), x - 0.07, SIGN_Y0 + 0.05, SIGN_Y1 - 0.05, SIGN_FACE - 0.012, SIGN_FACE + 0.004)
    rect_frame(g, "cyan", -(x - 0.04), x - 0.04, SIGN_Y0 + 0.03, SIGN_Y1 - 0.03, SIGN_FACE - 0.012, 0.022, 0.016)
    rect_frame(g, "orange", -(x - 0.085), x - 0.085, SIGN_Y0 + 0.065, SIGN_Y1 - 0.065, SIGN_FACE - 0.012, 0.012, 0.01)
    g.text("yellow", "CYBER DUCKS", (0.0, (SIGN_Y0 + SIGN_Y1) * 0.5, SIGN_FACE - 0.012), 0.21, extrude=0.012)
    rivets(g, "steel", -(x - 0.015), x - 0.015, SIGN_Y0 + 0.015, SIGN_Y1 - 0.015, SIGN_FACE, 0.011)
    for side in (-1, 1):
        g.tube("hardware", (side * 0.72, HEADER_TOP, 0.0), (side * 0.72, SIGN_Y0 + 0.02, 0.0), 0.05, sides=8)
        g.box("hardware", side * 0.72 - 0.09, side * 0.72 + 0.09, ROOF_Y1, ROOF_Y1 + 0.05, -0.1, 0.1)
        # cables climbing from the sign to the roof, bending as they go
        cable(g, [(side * 0.90, SIGN_Y1, back - 0.06), (side * 1.04, SIGN_Y1 + 0.18, back + 0.05),
                  (side * 1.22, SIGN_Y1 - 0.2, back + 0.12), (side * 1.26, ROOF_Y1, 0.2)], 0.024, "hardware")
        cable(g, [(side * 0.84, SIGN_Y1, back - 0.04), (side * 0.98, SIGN_Y1 + 0.22, back + 0.07),
                  (side * 1.16, SIGN_Y1 - 0.14, back + 0.16), (side * 1.20, ROOF_Y1, 0.30)], 0.014,
              "bumper" if side > 0 else "warn")
    # little lamps above the sign
    for i in range(5):
        x_lamp = -0.4 + i * 0.2
        key = ("cyan", "orange")[i % 2]
        g.box(key, x_lamp - 0.04, x_lamp + 0.04, SIGN_Y1, SIGN_Y1 + 0.03, SIGN_FACE + 0.02, SIGN_FACE + 0.1)


def build_tray(g):
    """Catch tray on the right wing: pulled ducks go in the six docks."""
    x0, x1, z0, z1 = TRAY_X0, TRAY_X1, TRAY_Z0, TRAY_Z1
    g.box("body", x0 + 0.10, x1 - 0.10, 0.12, 0.86, z0 + 0.08, z1 - 0.06)
    g.box("plinth", x0 + 0.04, x1 - 0.04, 0.0, 0.12, z0 + 0.0, z1 + 0.04)
    g.box("gunmetal", x0, x1, 0.86, 0.94, z0, z1)
    g.box("steel", x0 + 0.03, x1 - 0.03, 0.94, COUNTER_TOP, z0 + 0.03, z1 - 0.03)
    bar(g, "orange", x0 + 0.1, x1 - 0.1, 0.885, 0.905, z0, 0.012)
    bar(g, "cyan", x0 + 0.16, x1 - 0.16, 0.14, 0.17, z0 + 0.08, 0.014)
    g.box("cyan", x1 - 0.004, x1 + 0.012, 0.88, 0.91, z0 + 0.05, z1 - 0.05)
    # raised lip around the tray, so a duck cannot slide off
    g.box("gunmetal", x0 + 0.03, x1 - 0.03, COUNTER_TOP, COUNTER_TOP + 0.05, z0 + 0.03, z0 + 0.08)
    g.box("gunmetal", x1 - 0.08, x1 - 0.03, COUNTER_TOP, COUNTER_TOP + 0.05, z0 + 0.03, z1 - 0.03)
    g.box("gunmetal", x0 + 0.03, x1 - 0.03, COUNTER_TOP, COUNTER_TOP + 0.05, z1 - 0.08, z1 - 0.03)
    g.box("cyan", x0 + 0.04, x1 - 0.09, COUNTER_TOP + 0.05, COUNTER_TOP + 0.056, z0 + 0.05, z0 + 0.06)
    # six docks
    for x in TRAY_COLS:
        for z in TRAY_ROWS:
            g.box("hardware", x - 0.19, x + 0.19, COUNTER_TOP, COUNTER_TOP + 0.01, z - 0.2, z + 0.2)
            g.torus("cyan", (x, COUNTER_TOP + 0.012, z), Y_UP, 0.16, 0.004, 0.012, 24, 4)
    # a plaque on the front
    g.box("steel", 2.22, 2.68, 0.42, 0.66, z0 + 0.08 - 0.02, z0 + 0.08 + 0.004)
    rivets(g, "hardware", 2.25, 2.65, 0.45, 0.63, z0 + 0.08 - 0.02, 0.01)


def build_booth(mats):
    g = Group("Booth", mats)
    build_cabinet(g)
    build_counter_apron(g)
    build_frontage(g)
    build_sides_and_back(g)
    build_interior(g)
    build_tank(g)
    build_scoreboard(g)
    build_sign(g)
    build_tray(g)
    return g


# --------------------------------------------------------------------------- water and ducks

def build_water(mats):
    g = Group("Water", mats)
    radius = TANK_IN - 0.015
    n = 48
    disc = [polar(radius, 360.0 * i / n) for i in range(n)]
    g.prism_xz("water", disc, -0.02, 0.0)
    g.torus("cyan", (0.0, 0.003, 0.0), Y_UP, radius - 0.02, 0.006, 0.014, 48, 4)
    for r in (0.30, 0.52, 0.72):
        g.torus("ripple", (0.0, 0.003, 0.0), Y_UP, r, 0.004, 0.006, 40, 4)
    core = [polar(0.10, 360.0 * i / 20) for i in range(20)]
    g.prism_xz("ripple", core, 0.0, 0.008)
    return g


def build_swirl(mats):
    g = Group("Swirl", mats)
    for arm in range(3):
        offset = 120.0 * arm
        previous = None
        steps = 18
        for i in range(steps + 1):
            t = i / steps
            r = 0.14 + 0.66 * t
            theta = offset + 330.0 * t
            x, z = polar(r, theta)
            point = (x, 0.0, z)
            if previous is not None:
                g.beam("ripple", previous, point, 0.022 * (1.0 - 0.5 * t), 0.006, hint=Y_UP, extend=0.006)
            previous = point
    return g


def build_duck(mats):
    g = Group("Duck", mats)
    g.sphere("duckbody", (0.0, 0.0, 0.0), 1.0, segments=16, rings=10, scale=(0.15, 0.11, 0.18))
    g.sphere("belly", (0.0, -0.05, 0.03), 1.0, segments=12, rings=8, scale=(0.10, 0.06, 0.11))
    g.sphere("duckbody", (0.0, 0.12, 0.15), 0.085, segments=14, rings=9)
    # visor across the eyes, glowing
    g.sphere("cyan", (0.0, 0.135, 0.19), 1.0, segments=12, rings=7, scale=(0.078, 0.03, 0.05))
    g.box("beak", -0.034, 0.034, 0.088, 0.122, 0.225, 0.31)
    g.box("beak", -0.028, 0.028, 0.080, 0.092, 0.230, 0.29)
    # antenna with a red tip
    g.tube("hardware", (0.045, 0.185, 0.12), (0.055, 0.285, 0.10), 0.006, sides=6)
    g.sphere("lamp", (0.055, 0.295, 0.10), 0.016, segments=8, rings=6)
    # wings with a bolt each
    for side in (-1, 1):
        g.sphere("duckwing", (side * 0.15, 0.01, -0.01), 1.0, segments=10, rings=7, scale=(0.03, 0.05, 0.10))
        g.tube("steel", (side * 0.165, 0.01, -0.01), (side * 0.185, 0.01, -0.01), 0.012, sides=6)
    # tail plate and a small thruster that glows
    g.box("duckwing", -0.035, 0.035, 0.05, 0.09, -0.22, -0.14)
    g.tube("hardware", (0.0, 0.025, -0.17), (0.0, 0.025, -0.24), 0.03, sides=8)
    g.sphere("cyan", (0.0, 0.025, -0.244), 0.024, segments=8, rings=6, scale=(1.0, 1.0, 0.35))
    # chest light
    g.box("cyan", -0.02, 0.02, 0.0, 0.03, 0.172, 0.185)
    return g


def build_duck_ring(mats):
    g = Group("DuckRing", mats)
    g.torus("ring", (0.0, 0.0, 0.0), (0.0, 0.0, 1.0), 0.065, 0.014, 0.014, 20, 6)
    g.tube("hardware", (0.0, -0.065, 0.0), (0.0, -0.125, 0.0), 0.009, sides=6)
    return g


# --------------------------------------------------------------------------- the rod

ROD_TIP_Z = 0.665      # where the line leaves the rod. Keep in sync with FishingRodFactory.cs.
HOOK_BEND = (          # the bend of the hook, relative to the hook's origin. Keep in sync with FishingRodFactory.cs.
    (0.0, -0.100, 0.000),
    (0.0, -0.118, 0.012),
    (0.0, -0.124, 0.032),
    (0.0, -0.108, 0.046),
    (0.0, -0.088, 0.040),
)


def build_rod(mats):
    """The rod held in the hand: origin in the middle of the grip, pointing toward +Z."""
    g = Group("Rod", mats)
    # grip, pommel and LED rings
    g.tube("hardware", (0.0, 0.0, -0.14), (0.0, 0.0, 0.085), 0.021, sides=12)
    g.tube("gunmetal", (0.0, 0.0, -0.165), (0.0, 0.0, -0.14), 0.026, sides=12)
    g.torus("orange", (0.0, 0.0, -0.152), (0.0, 0.0, 1.0), 0.026, 0.004, 0.004, 14, 4)
    for z in (-0.105, -0.045):
        g.torus("cyan", (0.0, 0.0, z), (0.0, 0.0, 1.0), 0.0215, 0.004, 0.004, 14, 4)
    # collar between the grip and the blade
    g.tube("gunmetal", (0.0, 0.0, 0.085), (0.0, 0.0, 0.125), 0.026, sides=12, radius_end=0.017)
    g.torus("orange", (0.0, 0.0, 0.092), (0.0, 0.0, 1.0), 0.026, 0.004, 0.004, 14, 4)
    # reel under the grip: a housing, a glowing core and a crank
    g.box("gunmetal", -0.02, 0.02, -0.075, -0.018, -0.035, 0.075)
    g.tube("gunmetal", (-0.026, -0.068, 0.018), (0.026, -0.068, 0.018), 0.036, sides=14)
    g.tube("cyan", (-0.034, -0.068, 0.018), (0.034, -0.068, 0.018), 0.021, sides=14)
    g.tube("steel", (0.034, -0.068, 0.018), (0.056, -0.068, 0.018), 0.004, sides=6)
    g.tube("steel", (0.056, -0.068, 0.018), (0.056, -0.068, 0.046), 0.004, sides=6)
    g.sphere("orange", (0.056, -0.068, 0.050), 0.011, segments=8, rings=6)
    # tapering blade with glowing bands and guides
    g.tube("hardware", (0.0, 0.0, 0.125), (0.0, 0.0, 0.64), 0.017, sides=10, radius_end=0.0055)
    for z, key in ((0.20, "cyan"), (0.34, "orange"), (0.48, "cyan")):
        t = (z - 0.125) / (0.64 - 0.125)
        r = 0.017 + (0.0055 - 0.017) * t
        g.torus(key, (0.0, 0.0, z), (0.0, 0.0, 1.0), r, 0.005, 0.0035, 12, 4)
    for z in (0.27, 0.41, 0.55):
        t = (z - 0.125) / (0.64 - 0.125)
        r = 0.017 + (0.0055 - 0.017) * t
        g.tube("steel", (0.0, -r, z), (0.0, -r - 0.018, z), 0.0025, sides=5)
        g.torus("steel", (0.0, -r - 0.026, z), (0.0, 0.0, 1.0), 0.008, 0.0015, 0.0015, 10, 4)
    # tip: a glowing bead and the eyelet the line runs through
    g.tube("steel", (0.0, 0.0, 0.64), (0.0, 0.0, 0.658), 0.0065, sides=8)
    g.sphere("cyan", (0.0, 0.0, ROD_TIP_Z - 0.004), 0.0105, segments=10, rings=7)
    g.torus("steel", (0.0, 0.0, 0.652), (1.0, 0.0, 0.0), 0.011, 0.002, 0.002, 12, 4)
    return g


def build_hook(mats):
    """The hook at the end of the line: origin at its top, the bend is HOOK_BEND."""
    g = Group("Hook", mats)
    g.torus("steel", (0.0, 0.012, 0.0), (1.0, 0.0, 0.0), 0.008, 0.0025, 0.0025, 12, 4)
    g.tube("steel", (0.0, 0.006, 0.0), (0.0, -0.012, 0.0), 0.0035, sides=6)
    g.box("hardware", -0.009, 0.009, -0.034, -0.006, -0.009, 0.009)
    g.box("cyan", -0.0095, 0.0095, -0.022, -0.017, -0.0095, 0.0095)
    g.tube("steel", (0.0, -0.034, 0.0), (0.0, -0.100, 0.0), 0.0048, sides=6)
    for index in range(len(HOOK_BEND) - 1):
        g.tube("steel", HOOK_BEND[index], HOOK_BEND[index + 1], 0.0048, sides=6, extend=0.003)
    g.sphere("orange", HOOK_BEND[-1], 0.0075, segments=8, rings=6)
    g.sphere("cyan", (0.0, -0.062, 0.0), 0.012, segments=10, rings=7, scale=(1.0, 1.5, 1.0))
    return g


# --------------------------------------------------------------------------- previews

PREVIEW_VIEWS = (
    ("preview", (-4.6, 2.4, -5.6), (0.4, 1.6, 0.6), 32),
    ("preview_front", (0.0, 1.9, -5.2), (0.0, 1.9, 0.0), 36),
    ("preview_tank", (0.3, 2.0, -2.6), (0.0, 0.95, 0.5), 40),
    ("preview_board", (-0.6, 2.7, -3.4), (0.0, 3.0, -0.6), 40),
    ("preview_tray", (4.6, 1.9, -3.2), (2.5, 0.9, -0.6), 36),
    ("preview_side", (6.5, 1.8, 0.5), (0.5, 1.6, 0.5), 30),
    ("preview_back", (-3.5, 2.6, 6.0), (0.0, 1.6, 0.5), 32),
    ("preview_rod", (-4.3, 1.55, -3.6), (-3.0, 1.25, -2.0), 40),
    ("preview_rod_grip", (-3.7, 1.45, -2.9), (-3.0, 1.34, -2.45), 55),
    ("preview_hook", (-3.45, 1.12, -2.15), (-3.0, 1.09, -1.58), 70),
)


def build_start_parts(mats):
    """Fixed bezel and travelling cap, both relative to the seat on the counter."""
    bezel = Group("StartBezel", mats)
    bezel.tube("gunmetal", (0, 0, 0), (0, 0.016, 0), 0.112, 48, radius_end=0.105)
    bezel.torus("steel", (0, 0.016, 0), (0, 1, 0), 0.098, 0.007, 0.008, 48)
    bezel.torus("yellow", (0, 0.022, 0), (0, 1, 0), 0.098, 0.002, 0.003, 48)
    cap = Group("StartButton", mats)
    cap.tube("cyan", (0, 0.008, 0), (0, 0.045, 0), 0.087, 48, radius_end=0.083)
    cap.tube("cyan", (0, 0.045, 0), (0, 0.05, 0), 0.083, 48, radius_end=0.077)
    cap.text("display", "INICIO", (0, 0.0505, 0), 0.042, extrude=0.001, flat=True)
    return {"StartBezel": bezel, "StartButton": cap}


def main():
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    kit.clear_scene()
    mats = {
        "body": kit.make_material("Body", BODY, 0.38, metallic=0.45),
        "gunmetal": kit.make_material("Gunmetal", GUNMETAL, 0.30, metallic=0.85),
        "plinth": kit.make_material("Plinth", PLINTH, 0.45, metallic=0.3),
        "hardware": kit.make_material("Hardware", HARDWARE, 0.32, metallic=0.85),
        "steel": kit.make_material("Steel", STEEL, 0.20, metallic=0.95),
        "display": kit.make_material("Display", DISPLAY, 0.2, emission=0.3),
        "screen": kit.make_material("Screen", SCREEN, 0.22, emission=0.9),
        "cyan": kit.make_material("Cyan", CYAN, 0.18, emission=1.6),
        "orange": kit.make_material("Orange", ORANGE, 0.18, emission=1.6),
        "yellow": kit.make_material("Yellow", YELLOW, 0.18, emission=1.6),
        "warn": kit.make_material("Warn", WARN, 0.4, emission=0.5),
        "bumper": kit.make_material("Bumper", BUMPER, 0.55),
        "lamp": kit.make_material("Lamp", LAMP, 0.18, emission=2.0),
        "water": kit.make_material("Water", WATER, 0.1, emission=1.1),
        "ripple": kit.make_material("Ripple", RIPPLE, 0.1, emission=1.8),
        "duckbody": kit.make_material("DuckBody", DUCK_BODY, 0.35, metallic=0.2),
        "duckwing": kit.make_material("DuckWing", DUCK_WING, 0.35, metallic=0.2),
        "belly": kit.make_material("Belly", BELLY, 0.3, metallic=0.3),
        "beak": kit.make_material("Beak", BEAK, 0.4),
        "ring": kit.make_material("Ring", RING, 0.25, metallic=0.9, emission=0.4),
        "concrete": kit.make_material("Concrete", (0.42, 0.43, 0.46, 1.0), 0.85),
    }
    groups = {
        "Booth": build_booth(mats),
        **build_start_parts(mats),
        "Water": build_water(mats),
        "Swirl": build_swirl(mats),
        "Duck": build_duck(mats),
        "DuckRing": build_duck_ring(mats),
        "Rod": build_rod(mats),
        "Hook": build_hook(mats),
    }
    built = {}
    for name, group in groups.items():
        obj = group.build(name, None)
        kit.report(name, obj, group)
        kit.export_fbx(obj, out(name))
        built[name] = obj

    # previews: water in the tank, a swirl on it, ducks on the water and two parked in the tray
    for part in ("StartBezel", "StartButton"):
        built[part].location = kit.U(*START_SEAT)
    cx, cz = TANK
    built["Water"].location = kit.U(cx, WATER_Y, cz)
    built["Swirl"].location = kit.U(cx, WATER_Y + 0.006, cz)
    built["Duck"].location = kit.U(cx + DUCK_PATH, WATER_Y + 0.04, cz)
    built["Duck"].rotation_euler = (0.0, 0.0, math.radians(0.0))
    built["DuckRing"].location = kit.U(cx + DUCK_PATH, WATER_Y + 0.04 + 0.2, cz - 0.04)
    for i in range(1, 6):
        angle = 60.0 * i
        x, z = polar(DUCK_PATH, angle, (cx, cz))
        facing = -(angle + 90.0)            # Unity yaw: tangent direction
        kit.instance(built["Duck"], "Duck%d" % i, (x, WATER_Y + 0.04, z), facing)
        kit.instance(built["DuckRing"], "Ring%d" % i, (x, WATER_Y + 0.24, z), facing)
    kit.instance(built["Duck"], "TrayDuckA", (TRAY_COLS[0], COUNTER_TOP + 0.13, TRAY_ROWS[0]), 180.0)
    kit.instance(built["Duck"], "TrayDuckB", (TRAY_COLS[1], COUNTER_TOP + 0.13, TRAY_ROWS[0]), 180.0)
    # the rod as held at 1.35 m, pointing at the tank, with its hook hanging 0.2 m below the line's end
    built["Rod"].location = kit.U(-3.0, 1.35, -2.6)
    built["Hook"].location = kit.U(-3.0, 1.35 - 0.2, -2.6 + 1.0)
    ground = Group("PreviewGround", mats)
    ground.box("concrete", -10.0, 10.0, -0.05, 0.0, -10.0, 10.0)
    ground.build()
    kit.add_preview_rig((-3.0, 8.0, -6.0), (-2.0, 2.5, -4.5), (1.5, 2.4, -4.5), clip_end=80.0)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    kit.render_preview(ROOT, PREVIEW_VIEWS)
    print("WROTE", BLEND_PATH)


if __name__ == "__main__":
    main()
