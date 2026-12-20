"""Station: 12 m of straight track on +Z, origin at the centre of the span, rolling surface y = 0.

Entry at z = -6, exit at z = +6, both tangent to +Z so the circuit continues without a kink.
The platform and columns reach down to y = -STATION_TRACK_Y so the piece sits on the board
when Unity places the origin at height 3 m.
"""

from kit import Group

import dimensions as dim


def build_station(mats):
    g = Group("Station", mats)
    half = dim.STATION_HALF
    ground = -dim.STATION_TRACK_Y
    rail_y = dim.RAIL_AXIS_Y

    # straight rails and spine, shared gauge with CrossTie and Vehicle
    for side in (-1, 1):
        x = dim.rail_x(side)
        g.tube("red", (x, rail_y, -half), (x, rail_y, half), dim.RAIL_RADIUS, sides=8)
        g.tube("hardware", (x, rail_y, -half), (x, rail_y, -half + 0.12), dim.RAIL_RADIUS + 0.02, sides=8)
        g.tube("hardware", (x, rail_y, half - 0.12), (x, rail_y, half), dim.RAIL_RADIUS + 0.02, sides=8)
    g.tube("steel", (0.0, -dim.SPINE_DROP, -half), (0.0, -dim.SPINE_DROP, half), dim.SPINE_RADIUS, sides=8)

    # cross-ties along the station span, skipping the connector plates
    z = -half + 0.5
    while z <= half - 0.5 + 1e-6:
        _tie(g, z)
        z += dim.TIE_PITCH

    # platforms, floor just above the vehicle chassis
    deck = 0.38
    for side in (-1, 1):
        x0, x1 = (side * 1.05, side * 2.45) if side > 0 else (side * 2.45, side * 1.05)
        xa, xb = min(x0, x1), max(x0, x1)
        g.box("deck", xa, xb, deck - 0.08, deck, -5.4, 5.4)
        g.box("cyan", xa + 0.01, xa + 0.05, deck, deck + 0.02, -5.39, 5.39)
        g.box("cyan", xb - 0.05, xb - 0.01, deck, deck + 0.02, -5.39, 5.39)
        _railing(g, side * 2.40, deck, -5.3, 5.3)
        # columns down to the board
        for zc in (-4.6, -1.6, 1.6, 4.6):
            xc = side * 2.15
            g.tube("steel", (xc, ground, zc), (xc, deck - 0.08, zc), 0.09, sides=8)
            g.box("hardware", xc - 0.16, xc + 0.16, ground, ground + 0.08, zc - 0.16, zc + 0.16)
        # canopy posts
        for zc in (-4.8, 0.0, 4.8):
            xc = side * 2.20
            g.tube("gunmetal", (xc, deck, zc), (xc, 3.15, zc), 0.07, sides=8)

    # canopy and white shell roof
    g.box("shell", -2.45, 2.45, 3.15, 3.28, -5.5, 5.5)
    g.box("body", -2.50, 2.50, 3.28, 3.38, -5.55, 5.55)
    g.box("cyan", -2.48, 2.48, 3.14, 3.17, -5.52, -5.44)
    g.box("cyan", -2.48, 2.48, 3.14, 3.17, 5.44, 5.52)
    g.box("glass", -2.20, 2.20, 3.10, 3.14, -5.2, 5.2)

    # boarding gates
    for side in (-1, 1):
        x = side * 1.12
        g.box("gunmetal", x - 0.05, x + 0.05, deck, deck + 1.05, -0.55, -0.45)
        g.box("gunmetal", x - 0.05, x + 0.05, deck, deck + 1.05, 0.45, 0.55)
        g.beam("yellow", (x, deck + 0.95, -0.50), (x, deck + 0.95, 0.50), 0.05, 0.05)
        g.beam("red", (x, deck + 0.55, -0.50), (x, deck + 0.55, 0.50), 0.04, 0.04)

    # traffic light at the exit
    g.tube("hardware", (1.55, deck, 5.55), (1.55, 2.35, 5.55), 0.04, sides=8)
    g.box("hardware", 1.42, 1.68, 2.35, 2.85, 5.46, 5.64)
    g.tube("red", (1.55, 2.70, 5.46), (1.55, 2.70, 5.42), 0.06, sides=8)
    g.tube("yellow", (1.55, 2.55, 5.46), (1.55, 2.55, 5.42), 0.06, sides=8)
    g.tube("cyan", (1.55, 2.40, 5.46), (1.55, 2.40, 5.42), 0.06, sides=8)

    # entry / exit reference plates, tangent +Z
    _connector(g, -half, "yellow")
    _connector(g, half, "cyan")
    return g


def _tie(g, z):
    y = dim.RAIL_AXIS_Y
    g.box("steel", -dim.rail_x(1) - 0.10, dim.rail_x(1) + 0.10, y - 0.16, y - 0.04,
          z - dim.TIE_HALF_Z, z + dim.TIE_HALF_Z)
    g.box("hardware", -0.10, 0.10, -dim.SPINE_DROP - 0.08, y - 0.16, z - 0.06, z + 0.06)


def _railing(g, x, deck, z0, z1):
    g.beam("steel", (x, deck + 1.00, z0), (x, deck + 1.00, z1), 0.04, 0.04)
    g.beam("steel", (x, deck + 0.52, z0), (x, deck + 0.52, z1), 0.03, 0.03)
    z = z0
    while z <= z1 + 1e-6:
        g.tube("gunmetal", (x, deck, z), (x, deck + 1.00, z), 0.025, sides=6)
        z += 1.3


def _connector(g, z, key):
    g.box(key, -0.18, 0.18, -0.04, 0.04, z - 0.04, z + 0.04)
    g.box("hardware", -dim.rail_x(1) - 0.12, dim.rail_x(1) + 0.12, dim.RAIL_AXIS_Y - 0.20,
          dim.RAIL_AXIS_Y - 0.16, z - 0.05, z + 0.05)
