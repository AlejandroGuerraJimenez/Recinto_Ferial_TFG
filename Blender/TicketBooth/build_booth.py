"""Sci-fi ticket booth (La Taquilla) for the Ferris wheel.

Authored in Unity metres (Y up). The origin is the middle of the booth's footprint on the floor and the
front, where the visitor stands, faces -Z. Unity places it a few metres in front of the wheel's boarding
queue without any rotation.

Separate FBXs, so the scripted parts stay apart:
  Taquilla      the static booth: plinth, cabinet, counter, display tower, awning, pedestal, steel frame behind
  TicketButton  one YES / NO pad, 0.6 x 0.34 x 0.07, centred. Unity tints the cap and lays the label over it
  Hologram      the glowing sphere of the pedestal, centred on itself. Unity spins it

Materials are repainted in Unity by lowercase name:
  body, gunmetal, plinth, hardware, steel, screen, display, cyan, orange, yellow, warn, lamp, holo, padcap.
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
OUT_DIR = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models", "TicketBooth")

BODY = (0.05, 0.08, 0.18, 1.0)
GUNMETAL = (0.17, 0.19, 0.23, 1.0)
PLINTH = (0.03, 0.045, 0.09, 1.0)
HARDWARE = (0.10, 0.10, 0.12, 1.0)
STEEL = (0.62, 0.64, 0.70, 1.0)
SCREEN = (0.03, 0.12, 0.20, 1.0)
DISPLAY = (0.02, 0.04, 0.08, 1.0)
CYAN = (0.35, 0.86, 1.0, 1.0)
ORANGE = (1.0, 0.27, 0.02, 1.0)
YELLOW = (1.0, 0.82, 0.10, 1.0)
WARN = (0.93, 0.74, 0.12, 1.0)
LAMP = (1.0, 0.12, 0.04, 1.0)
HOLO = (0.40, 0.90, 1.0, 1.0)
PAD_CAP = (0.30, 0.80, 0.40, 1.0)

# ---- layout. Keep these in sync with TicketBoothLayout.cs.
CAB_X = 1.40
CAB_FRONT, CAB_BACK = -0.75, 0.85
COUNTER_Y0, COUNTER_Y1 = 1.00, 1.10
COUNTER_FRONT = -1.00
TOWER_X = 1.25
TOWER_FRONT, TOWER_BACK = -0.60, 0.65
TOWER_TOP = 2.35
AWNING_X = 1.55
UPPER_X = 1.45
MARQUEE_Y0, MARQUEE_Y1 = 2.63, 2.90
MARQUEE_Z = -0.90
MARQUEE_HALF_TEXT = 0.75          # the live question sits between the LED bars, centred on x = 0
PAD_X = 0.62                      # YES at -PAD_X, NO at +PAD_X
PAD_Y = 1.33
PAD_Z = -0.90
PEDESTAL = (-2.15, -0.35)
HOLO_CENTRE = (PEDESTAL[0], 1.38, PEDESTAL[1])

Z_UP = (0.0, 0.0, 1.0)


def out(name):
    return os.path.join(OUT_DIR, name + ".fbx")


def bar(g, key, x0, x1, y0, y1, face_z, depth=0.02):
    """Strip stuck into a front face and standing proud toward the visitor (-Z)."""
    g.box(key, x0, x1, y0, y1, face_z - depth, face_z + 0.004)


def outline(g, key, points, face_z, width=0.03, depth=0.02, closed=True):
    count = len(points)
    last = count if closed else count - 1
    for i in range(last):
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
    """Box stuck on a side face at x = face_x, growing outward (sign -1 left, +1 right)."""
    g.box(key, face_x - sign * 0.004, face_x + sign * depth, y0, y1, z0, z1)


# --------------------------------------------------------------------------- the booth

def build_booth(mats):
    g = Group("Taquilla", mats)

    # plinth and cabinet
    g.box("plinth", -1.62, 1.62, 0.0, 0.12, -0.95, 0.98)
    g.box("body", -CAB_X, CAB_X, 0.12, COUNTER_Y0, CAB_FRONT, CAB_BACK)
    bar(g, "cyan", -1.28, 1.28, 0.14, 0.17, CAB_FRONT, 0.014)
    for sign in (-1, 1):
        # orange corner guards: heavy posts with a glowing edge
        g.box("gunmetal", sign * 1.30, sign * 1.50, 0.12, COUNTER_Y0, CAB_FRONT - 0.07, CAB_FRONT + 0.22)
        bar(g, "orange", sign * 1.43 - 0.03, sign * 1.43 + 0.03, 0.2, 0.94, CAB_FRONT - 0.07, 0.012)
        g.box("hardware", sign * 1.42 - 0.12, sign * 1.42 + 0.12, 0.12, 0.2, CAB_FRONT - 0.075, CAB_FRONT + 0.1)
        g.box("hardware", sign * 1.42 - 0.12, sign * 1.42 + 0.12, 0.94, COUNTER_Y0, CAB_FRONT - 0.075, CAB_FRONT + 0.1)

    # recessed access panels on the cabinet front
    for x0, x1 in ((-1.12, -0.28), (0.28, 1.12)):
        g.box("hardware", x0, x1, 0.26, 0.86, CAB_FRONT - 0.018, CAB_FRONT + 0.004)
        rect_frame(g, "cyan", x0 + 0.03, x1 - 0.03, 0.29, 0.83, CAB_FRONT - 0.018, 0.02, 0.012)
        rivets(g, "steel", x0 + 0.07, x1 - 0.07, 0.33, 0.79, CAB_FRONT - 0.018)
    vent_slots(g, "display", 0.40, 1.0, 0.36, 0.76, CAB_FRONT - 0.018, 6)
    g.box("plinth", -0.98, -0.42, 0.40, 0.72, CAB_FRONT - 0.03, CAB_FRONT - 0.018)
    g.box("warn", -0.94, -0.62, 0.55, 0.69, CAB_FRONT - 0.034, CAB_FRONT - 0.03)
    g.box("lamp", -0.55, -0.47, 0.60, 0.68, CAB_FRONT - 0.034, CAB_FRONT - 0.03)
    # service hatch in the middle
    g.box("gunmetal", -0.2, 0.2, 0.2, 0.52, CAB_FRONT - 0.02, CAB_FRONT + 0.004)
    rect_frame(g, "orange", -0.17, 0.17, 0.23, 0.49, CAB_FRONT - 0.02, 0.015, 0.01)
    g.box("steel", -0.06, 0.06, 0.34, 0.38, CAB_FRONT - 0.045, CAB_FRONT - 0.02)
    g.box("warn", -0.17, 0.17, 0.12, 0.2, CAB_FRONT - 0.012, CAB_FRONT + 0.004)

    # counter
    g.box("gunmetal", -1.5, 1.5, COUNTER_Y0, COUNTER_Y1, COUNTER_FRONT, CAB_BACK)
    g.box("cyan", -1.46, 1.46, 1.035, 1.065, COUNTER_FRONT - 0.014, COUNTER_FRONT + 0.004)
    g.box("hardware", -1.5, 1.5, 0.94, COUNTER_Y0, COUNTER_FRONT, CAB_FRONT)
    # card reader and ticket slot
    g.box("hardware", -1.3, -0.82, COUNTER_Y1, 1.17, -0.88, -0.52)
    g.box("display", -1.2, -0.92, 1.17, 1.175, -0.80, -0.74)
    g.box("cyan", -1.2, -0.92, 1.17, 1.18, -0.58, -0.56)
    g.box("hardware", 0.78, 1.14, COUNTER_Y1, 1.16, -0.88, -0.60)
    g.box("display", 0.84, 1.08, 1.16, 1.165, -0.84, -0.78)
    g.box("warn", 0.84, 1.08, 1.16, 1.168, -0.77, -0.75)
    # keypad
    g.box("hardware", -0.22, 0.22, COUNTER_Y1, 1.14, -0.82, -0.40)
    for column in range(3):
        for row in range(4):
            kx = -0.14 + column * 0.14
            kz = -0.76 + row * 0.1
            g.box("steel", kx - 0.04, kx + 0.04, 1.14, 1.165, kz - 0.035, kz + 0.035)
    g.box("cyan", -0.22, 0.22, 1.14, 1.145, -0.84, -0.82)
    # glowing screens in the counter
    g.box("screen", 1.18, 1.44, COUNTER_Y1, 1.115, -0.90, -0.42)
    g.box("screen", -1.44, -1.18, COUNTER_Y1, 1.115, -0.90, -0.42)
    for sx0, sx1 in ((1.16, 1.46), (-1.46, -1.16)):
        g.box("cyan", sx0, sx1, COUNTER_Y1, 1.118, -0.92, -0.9)
        g.box("cyan", sx0, sx1, COUNTER_Y1, 1.118, -0.42, -0.40)
    # docks for the two pads
    for sign in (-1, 1):
        x = sign * PAD_X
        g.box("hardware", x - 0.36, x + 0.36, COUNTER_Y1, 1.15, -1.0, -0.78)
        g.box("cyan", x - 0.34, x + 0.34, 1.15, 1.158, -0.995, -0.985)
        g.box("orange" if sign > 0 else "cyan", x - 0.34, x + 0.34, COUNTER_Y1 + 0.01, 1.14, -1.012, -1.0)

    # display tower
    g.box("body", -TOWER_X, TOWER_X, COUNTER_Y1, TOWER_TOP, TOWER_FRONT, TOWER_BACK)
    for sign in (-1, 1):
        bar(g, "orange", sign * 1.19 - 0.03, sign * 1.19 + 0.03, 1.16, 2.3, TOWER_FRONT, 0.014)
        g.box("gunmetal", sign * 1.10, sign * 1.28, 1.1, TOWER_TOP, TOWER_FRONT - 0.03, TOWER_FRONT + 0.1)
    g.box("hardware", -1.02, 1.02, 1.26, 2.24, TOWER_FRONT - 0.012, TOWER_FRONT + 0.004)
    g.box("screen", -0.98, 0.98, 1.31, 2.19, TOWER_FRONT - 0.028, TOWER_FRONT - 0.008)
    outline(g, "cyan", [(-1.0, 1.50), (-1.0, 2.04), (-0.86, 2.2), (0.86, 2.2), (1.0, 2.04), (1.0, 1.50), (0.86, 1.30), (-0.86, 1.30)],
            TOWER_FRONT - 0.028, 0.035, 0.016)
    for x in (-0.88, 0.88):
        for y in (1.34, 2.16):
            g.tube("steel", (x, y, TOWER_FRONT - 0.03), (x, y, TOWER_FRONT - 0.042), 0.014, sides=6)
    z_text = TOWER_FRONT - 0.03
    g.text("cyan", "TAQUILLA / TICKETS", (0.0, 2.02, z_text), 0.145, 0.006)
    g.text("orange", "Sabor a Feria", (0.0, 1.79, z_text), 0.105, 0.005)
    g.box("cyan", -0.86, 0.86, 1.900, 1.908, z_text - 0.004, z_text + 0.002)
    g.text("orange", "01", (-0.55, 1.63, z_text), 0.16, 0.006)
    g.text("yellow", "12", (0.55, 1.63, z_text), 0.16, 0.006)
    g.box("cyan", -0.08, 0.08, 1.60, 1.67, z_text - 0.004, z_text + 0.002)
    g.box("cyan", -0.22, -0.16, 1.63, 1.64, z_text - 0.004, z_text + 0.002)
    g.box("cyan", 0.16, 0.22, 1.63, 1.64, z_text - 0.004, z_text + 0.002)

    # tower sides: vents, warning decals, conduits
    for sign in (-1, 1):
        fx = sign * TOWER_X
        side_box(g, "hardware", sign, fx, 0.03, 1.5, 2.15, -0.2, 0.45)
        vent_slots_side = 6
        for i in range(vent_slots_side):
            y = 1.62 + i * 0.09
            side_box(g, "display", sign, fx + sign * 0.03, 0.012, y, y + 0.03, -0.14, 0.39)
        side_box(g, "warn", sign, fx, 0.02, 1.2, 1.38, 0.1, 0.34)
        side_box(g, "lamp", sign, fx + sign * 0.02, 0.01, 1.25, 1.33, 0.19, 0.25)
    cable(g, [(1.31, 2.35, 0.0), (1.33, 2.1, 0.0), (1.33, 1.1, 0.02)], 0.045)
    cable(g, [(1.36, 2.35, 0.25), (1.36, 1.4, 0.3), (1.37, 1.1, 0.3)], 0.03)
    for y in (1.3, 1.7, 2.1):
        g.tube("steel", (1.30, y, 0.0), (1.37, y, 0.0), 0.06, sides=8)

    # awning, lower layer: gunmetal slab with a glowing underside edge
    g.box("gunmetal", -AWNING_X, AWNING_X, TOWER_TOP, 2.58, -1.05, 0.92)
    bar(g, "orange", -1.5, 1.5, TOWER_TOP + 0.015, TOWER_TOP + 0.06, -1.05, 0.016)
    g.box("hardware", -AWNING_X + 0.1, AWNING_X - 0.1, TOWER_TOP - 0.06, TOWER_TOP, -0.95, 0.85)
    for sign in (-1, 1):
        g.box("gunmetal", sign * AWNING_X - 0.04, sign * AWNING_X + 0.04, TOWER_TOP - 0.08, 2.58, -1.0, -0.6)
    # upper layer: raised block, chamfered at the top front
    g.prism_yz("body", [(-0.90, 2.58), (0.80, 2.58), (0.80, 3.05), (-0.78, 3.05), (-0.90, 2.93)], -UPPER_X, UPPER_X)
    for sign in (-1, 1):
        g.box("hardware", sign * 1.27 - 0.1, sign * 1.27 + 0.1, 2.62, 2.9, MARQUEE_Z - 0.02, MARQUEE_Z + 0.004)
        rivets(g, "steel", sign * 1.27 - 0.06, sign * 1.27 + 0.06, 2.66, 2.86, MARQUEE_Z - 0.02)
    # marquee: dark recess, cyan frame, LED bars at both ends, the live question in the middle
    g.box("display", -1.1, 1.1, MARQUEE_Y0, MARQUEE_Y1, MARQUEE_Z - 0.014, MARQUEE_Z + 0.004)
    rect_frame(g, "cyan", -1.12, 1.12, MARQUEE_Y0 - 0.02, MARQUEE_Y1 + 0.02, MARQUEE_Z - 0.01, 0.022, 0.016)
    heights = (0.35, 0.6, 0.45, 0.85, 0.55, 0.7)
    for side in (-1, 1):
        for i, h in enumerate(heights):
            x = side * (0.82 + i * 0.045)
            top = MARQUEE_Y0 + 0.03 + (MARQUEE_Y1 - MARQUEE_Y0 - 0.06) * h
            g.box("orange" if i % 3 == 2 else "cyan", x - 0.015, x + 0.015, MARQUEE_Y0 + 0.03, top, MARQUEE_Z - 0.02, MARQUEE_Z - 0.01)
    bar(g, "cyan", -1.4, 1.4, 2.595, 2.615, MARQUEE_Z, 0.012)
    # vents and seams on the upper layer and the roof slab
    vent_slots(g, "display", -0.9, 0.9, 2.95, 3.01, -0.88, 2, horizontal=True, depth=0.01)
    g.box("gunmetal", -1.2, 1.2, 3.05, 3.2, -0.6, 0.6)
    g.box("orange", -1.1, 1.1, 3.14, 3.17, -0.605, -0.6)
    for i in range(6):
        x = -0.85 + i * 0.34
        g.box("display", x, x + 0.22, 3.2, 3.215, -0.4, 0.3)
    g.box("hardware", 0.5, 0.9, 3.2, 3.42, 0.1, 0.35)
    g.tube("steel", (0.7, 3.42, 0.22), (0.7, 3.95, 0.22), 0.025, sides=6)
    g.tube("lamp", (0.7, 3.95, 0.22), (0.7, 4.0, 0.22), 0.04, sides=8)
    for sign in (-1, 1):
        for i in range(4):
            y = 2.7 + i * 0.1
            side_box(g, "display", sign, sign * UPPER_X, 0.012, y, y + 0.035, -0.5, 0.4)
        side_box(g, "hardware", sign, sign * UPPER_X, 0.03, 2.62, 3.0, 0.45, 0.78)
    # cables from the awning down to the cabinet
    cable(g, [(1.5, 2.4, -0.55), (1.58, 2.0, -0.5), (1.62, 1.4, -0.52), (1.6, 0.9, -0.62), (1.56, 0.3, -0.7)], 0.024)
    cable(g, [(1.52, 2.4, -0.5), (1.6, 1.9, -0.44), (1.66, 1.2, -0.46), (1.62, 0.5, -0.6)], 0.02)
    cable(g, [(-1.5, 2.4, -0.5), (-1.58, 1.9, -0.46), (-1.63, 1.2, -0.48), (-1.6, 0.7, -0.62), (-1.56, 0.25, -0.7)], 0.024)

    # cabinet sides
    for sign in (-1, 1):
        fx = sign * CAB_X
        side_box(g, "hardware", sign, fx, 0.03, 0.3, 0.85, -0.4, 0.5)
        for i in range(5):
            z = -0.3 + i * 0.16
            side_box(g, "display", sign, fx + sign * 0.03, 0.012, 0.36, 0.78, z, z + 0.04)
        side_box(g, "cyan", sign, fx, 0.014, 0.14, 0.17, -0.7, 0.8)
    g.box("warn", 0.05, 0.4, 0.6, 0.8, CAB_BACK, CAB_BACK + 0.01)

    # holographic pedestal on the left
    px, pz = PEDESTAL
    g.box("plinth", px - 0.34, px + 0.34, 0.0, 0.1, pz - 0.34, pz + 0.34)
    g.box("body", px - 0.26, px + 0.26, 0.1, 0.9, pz - 0.26, pz + 0.26)
    g.box("yellow", px - 0.1, px + 0.1, 0.25, 0.72, pz - 0.275, pz - 0.26)
    rect_frame(g, "gunmetal", px - 0.14, px + 0.14, 0.21, 0.76, pz - 0.26, 0.035, 0.02)
    g.box("gunmetal", px - 0.33, px + 0.33, 0.9, 0.98, pz - 0.33, pz + 0.33)
    g.box("cyan", px - 0.33, px + 0.33, 0.93, 0.95, pz - 0.335, pz - 0.325)
    g.tube("hardware", (px, 0.98, pz), (px, 1.02, pz), 0.22, sides=16)
    g.torus("cyan", (px, 1.03, pz), (0.0, 1.0, 0.0), 0.2, 0.012, 0.014, 20, 4)
    g.tube("cyan", (px, 1.02, pz), (px, 1.025, pz), 0.12, sides=16)
    for corner in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        g.tube("steel", (px + corner[0] * 0.26, 0.1, pz + corner[1] * 0.26), (px + corner[0] * 0.26, 0.9, pz + corner[1] * 0.26), 0.025, sides=6)

    # steel frame behind the booth
    for sign in (-1, 1):
        x = sign * 2.0
        g.box("gunmetal", x - 0.11, x + 0.11, 0.0, 4.5, 1.55, 1.75)
        g.box("hardware", x - 0.16, x - 0.11, 0.0, 4.5, 1.5, 1.8)
        g.box("hardware", x + 0.11, x + 0.16, 0.0, 4.5, 1.5, 1.8)
        g.box("hardware", x - 0.35, x + 0.35, 0.0, 0.06, 1.35, 1.95)
        for bx in (-0.28, 0.28):
            for bz in (1.43, 1.87):
                g.tube("steel", (x + bx, 0.06, bz), (x + bx, 0.12, bz), 0.025, sides=6)
    for y in (1.2, 2.6, 3.9, 4.45):
        g.box("gunmetal", -2.1, 2.1, y - 0.1, y + 0.1, 1.55, 1.75)
        for sign in (-1, 1):
            g.box("hardware", sign * 2.0 - 0.18, sign * 2.0 + 0.18, y - 0.18, y + 0.18, 1.5, 1.8)
    g.beam("steel", (-1.9, 1.3, 1.65), (-0.3, 2.5, 1.65), 0.09, 0.09)
    g.beam("steel", (1.9, 1.3, 1.65), (0.3, 2.5, 1.65), 0.09, 0.09)
    g.beam("steel", (-1.9, 2.7, 1.65), (1.9, 3.8, 1.65), 0.09, 0.09)
    for y in (2.9, 3.6):
        g.box("gunmetal", -0.12, 0.12, y - 0.07, y + 0.07, CAB_BACK, 1.65)
        g.box("hardware", -0.2, 0.2, y - 0.14, y + 0.14, CAB_BACK, CAB_BACK + 0.06)
        g.box("hardware", -0.2, 0.2, y - 0.14, y + 0.14, 1.6, 1.7)
    g.box("cyan", 1.88, 1.92, 0.3, 4.2, 1.52, 1.54)
    g.box("orange", -1.92, -1.88, 0.3, 4.2, 1.52, 1.54)
    return g


def build_pad(mats):
    g = Group("TicketButton", mats)
    g.box("hardware", -0.31, 0.31, -0.18, 0.18, 0.0, 0.05)
    g.box("padcap", -0.27, 0.27, -0.14, 0.14, -0.034, 0.0)
    for sign in (-1, 1):
        g.box("cyan", -0.31, 0.31, sign * 0.15 - 0.02 + (0.0), sign * 0.15 + 0.02, -0.04, 0.0)
        g.box("cyan", sign * 0.285 - 0.02, sign * 0.285 + 0.02, -0.14, 0.14, -0.04, 0.0)
    return g


def build_hologram(mats):
    g = Group("Hologram", mats)
    r = 0.2
    g.torus("holo", (0.0, 0.0, 0.0), (0.0, 1.0, 0.0), r, 0.006, 0.006, 28, 4)
    g.torus("holo", (0.0, 0.0, 0.0), (1.0, 0.0, 0.0), r, 0.006, 0.006, 28, 4)
    g.torus("holo", (0.0, 0.0, 0.0), (0.0, 0.0, 1.0), r, 0.006, 0.006, 28, 4)
    g.torus("holo", (0.0, 0.0, 0.0), (0.0, 1.0, 0.0), r * 0.7, 0.005, 0.005, 24, 4)
    g.sphere("holo", (0.0, 0.0, 0.0), r * 0.55, segments=12, rings=8)
    g.torus("holo", (0.0, -0.3, 0.0), (0.0, 1.0, 0.0), 0.2, 0.004, 0.004, 24, 4)
    g.torus("holo", (0.0, -0.18, 0.0), (0.0, 1.0, 0.0), 0.12, 0.004, 0.004, 20, 4)
    return g


# --------------------------------------------------------------------------- previews

PREVIEW_VIEWS = (
    ("preview", (-4.6, 1.5, -4.8), (0.0, 1.5, 0.0), 30),
    ("preview_front", (0.0, 1.7, -5.2), (0.0, 1.65, 0.0), 34),
    ("preview_counter", (0.2, 1.9, -2.2), (0.0, 1.15, -0.8), 38),
    ("preview_awning", (-1.0, 1.7, -3.2), (0.0, 2.8, -0.5), 38),
    ("preview_side", (5.2, 1.6, -1.0), (0.0, 1.5, 0.0), 30),
    ("preview_back", (3.0, 2.4, 5.0), (0.0, 2.0, 0.5), 30),
)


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
        "screen": kit.make_material("Screen", SCREEN, 0.22, emission=0.9),
        "display": kit.make_material("Display", DISPLAY, 0.2, emission=0.3),
        "cyan": kit.make_material("Cyan", CYAN, 0.18, emission=1.6),
        "orange": kit.make_material("Orange", ORANGE, 0.18, emission=1.6),
        "yellow": kit.make_material("Yellow", YELLOW, 0.18, emission=1.6),
        "warn": kit.make_material("Warn", WARN, 0.4, emission=0.5),
        "lamp": kit.make_material("Lamp", LAMP, 0.18, emission=2.0),
        "holo": kit.make_material("Holo", HOLO, 0.1, emission=2.0),
        "padcap": kit.make_material("PadCap", PAD_CAP, 0.3, emission=0.8),
        "concrete": kit.make_material("Concrete", (0.20, 0.20, 0.21, 1.0), 0.85),
    }
    groups = {"Taquilla": build_booth(mats), "TicketButton": build_pad(mats), "Hologram": build_hologram(mats)}
    pivots = {"Taquilla": None, "TicketButton": None, "Hologram": None}
    built = {}
    for name, group in groups.items():
        obj = group.build(name, pivots[name])
        kit.report(name, obj, group)
        kit.export_fbx(obj, out(name))
        built[name] = obj

    # previews: the pads sit in their docks, the hologram floats over the pedestal, a slab for the floor
    built["TicketButton"].location = kit.U(-PAD_X, PAD_Y, PAD_Z)
    kit.instance(built["TicketButton"], "PadNo", (PAD_X, PAD_Y, PAD_Z))
    built["Hologram"].location = kit.U(*HOLO_CENTRE)
    ground = Group("PreviewGround", mats)
    ground.box("concrete", -9.0, 9.0, -0.05, 0.0, -10.0, 9.0)
    ground.build()
    kit.add_preview_rig((-3.0, 7.0, -6.0), (-3.0, 2.0, -4.0), (1.5, 2.2, -4.5), clip_end=80.0)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    kit.render_preview(ROOT, PREVIEW_VIEWS)
    print("WROTE", BLEND_PATH)


if __name__ == "__main__":
    main()
