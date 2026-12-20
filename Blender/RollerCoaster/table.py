"""Physical construction table, pedestal, button and dial.

Table origin: bottom centre of the assembly. The work surface sits at y = 0.06 m.
Front (console) faces -Z, matching the workshop camera.
"""

import math

from kit import Group

import dimensions as dim


def build_table(mats):
    g = Group("Table", mats)
    hw, hd = dim.TABLE_W * 0.5, dim.TABLE_D * 0.5
    top = dim.TABLE_THICK
    foot = dim.FOOT_H

    # anthracite chassis and dark-blue deck
    g.box("body", -hw + 0.003, hw - 0.003, foot + 0.010, top - 0.012, -hd, hd)
    g.box("gunmetal", -hw, hw, foot, foot + 0.010, -hd, hd)
    g.box("deck", -hw + 0.012, hw - 0.012, top - 0.012, top, -hd + 0.012, hd - 0.012)

    # usable 92 x 64 cm field, shifted toward +Z so the front strip holds the console
    ux, uz = dim.USABLE_W * 0.5, dim.USABLE_D * 0.5
    zc = dim.USABLE_Z
    lip = 0.010
    g.box("cyan", -ux, ux, top, top + 0.008, zc - uz, zc - uz + lip)
    g.box("cyan", -ux, ux, top, top + 0.008, zc + uz - lip, zc + uz)
    g.box("cyan", -ux, -ux + lip, top, top + 0.008, zc - uz, zc + uz)
    g.box("cyan", ux - lip, ux, top, top + 0.008, zc - uz, zc + uz)

    # white shells on the long sides
    g.box("shell", -hw, -hw + 0.018, foot + 0.012, top - 0.004, -hd + 0.04, hd - 0.04)
    g.box("shell", hw - 0.018, hw, foot + 0.012, top - 0.004, -hd + 0.04, hd - 0.04)

    # low feet, flush with y = 0
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * (hw - 0.06), sz * (hd - 0.06)
            g.box("hardware", x - 0.035, x + 0.035, 0.0, foot, z - 0.035, z + 0.035)

    _console(g, top, hd)
    return g


def _console(g, top, hd):
    z0, z1 = -hd, -hd + dim.MARGIN_FRONT
    g.box("body", -0.48, 0.48, top, top + 0.002, z0 + 0.008, z1 - 0.002)
    # inclined panel facing the user
    g.prism_yz("shell", (
        (z0 + 0.010, top + 0.002),
        (z0 + 0.055, top + 0.038),
        (z0 + 0.070, top + 0.038),
        (z0 + 0.028, top + 0.002),
    ), -0.46, 0.46)
    g.box("screen", -0.16, 0.16, top + 0.018, top + 0.034, z0 + 0.038, z0 + 0.046)
    g.box("cyan", -0.168, 0.168, top + 0.010, top + 0.018, z0 + 0.036, z0 + 0.048)
    g.box("cyan", -0.168, 0.168, top + 0.034, top + 0.042, z0 + 0.036, z0 + 0.048)

    # wells for the separate Button / Dial meshes
    for i, x in enumerate(_button_xs()):
        g.tube("hardware", (x, top + 0.002, _button_z()), (x, top + 0.010, _button_z()),
               dim.BUTTON_SIZE * 0.52, sides=10)
        key = "cyan" if i == 0 else "steel"
        g.tube(key, (x, top + 0.010, _button_z()), (x, top + 0.020, _button_z()),
               dim.BUTTON_SIZE * 0.42, sides=10)
    dx, dz = _dial_xz()
    g.tube("hardware", (dx, top + 0.002, dz), (dx, top + 0.012, dz), dim.DIAL_RADIUS + 0.006, sides=12)


def _button_xs():
    return [-0.30 + i * 0.075 for i in range(7)]


def _button_z():
    return -dim.TABLE_D * 0.5 + 0.078


def _dial_xz():
    return (0.34, -dim.TABLE_D * 0.5 + 0.078)


def button_seats():
    """Unity seats: press along local -Y. Origin of Button.fbx is the travel centre."""
    y = dim.TABLE_THICK + 0.010
    z = _button_z()
    names = ("play", "pause", "stop", "undo", "redo", "center", "save")
    return [(names[i], (x, y, z)) for i, x in enumerate(_button_xs())]


def dial_seat():
    x, z = _dial_xz()
    return (x, dim.TABLE_THICK + 0.012, z)


def build_button(mats):
    g = Group("Button", mats)
    r = dim.BUTTON_SIZE * 0.5
    # pivot = centre of the press travel; cap sits above, stem below
    g.tube("steel", (0.0, -0.008, 0.0), (0.0, 0.004, 0.0), r * 0.92, sides=12)
    g.tube("cyan", (0.0, 0.004, 0.0), (0.0, 0.014, 0.0), r, sides=12)
    g.tube("hardware", (0.0, -0.016, 0.0), (0.0, -0.008, 0.0), r * 0.45, sides=8)
    return g


def build_dial(mats):
    g = Group("Dial", mats)
    r = dim.DIAL_RADIUS
    # pivot = rotation axis
    g.tube("gunmetal", (0.0, -0.008, 0.0), (0.0, 0.010, 0.0), r, sides=14)
    g.tube("steel", (0.0, 0.010, 0.0), (0.0, 0.016, 0.0), r * 0.72, sides=14)
    g.box("cyan", -0.005, 0.005, 0.016, 0.026, 0.0, r * 0.70)
    g.tube("hardware", (0.0, -0.014, 0.0), (0.0, -0.008, 0.0), r * 0.35, sides=8)
    return g


def build_pedestal(mats):
    g = Group("Pedestal", mats)
    h = dim.PEDESTAL_H
    g.box("body", -0.22, 0.22, 0.012, 0.04, -0.18, 0.18)
    g.box("hardware", -0.24, 0.24, 0.0, 0.012, -0.20, 0.20)
    g.tube("gunmetal", (0.0, 0.04, 0.0), (0.0, h - 0.05, 0.0), 0.07, sides=12)
    g.tube("steel", (0.0, 0.18, 0.0), (0.0, h - 0.20, 0.0), 0.045, sides=10)
    g.box("body", -0.18, 0.18, h - 0.05, h, -0.14, 0.14)
    g.box("cyan", -0.16, 0.16, h - 0.016, h - 0.008, -0.12, 0.12)
    for i in range(4):
        a = math.pi * 0.5 * i + math.pi * 0.25
        x, z = 0.16 * math.cos(a), 0.13 * math.sin(a)
        g.tube("hardware", (x, 0.04, z), (x, 0.10, z), 0.012, sides=6)
    return g
