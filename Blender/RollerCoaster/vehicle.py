"""One coaster car. Origin: centre between the wheels at rolling height. Nose toward +Z.

Wheel gauge follows dimensions.RAIL_SPACING so a regenerated model still sits on the rails.
Couplers stay on the car for a later articulated train.
"""

from kit import Group

import dimensions as dim


def build_vehicle(mats):
    g = Group("Vehicle", mats)
    half = dim.VEHICLE_HALF
    wr = dim.WHEEL_RADIUS
    axle_z = dim.WHEEL_BASE * 0.5

    # road wheels: contact at y = 0, gauge = rail spacing
    for side in (-1, 1):
        x = dim.wheel_x(side)
        for z in (-axle_z, axle_z):
            x0, x1 = (x - dim.WHEEL_WIDTH * 0.5, x + dim.WHEEL_WIDTH * 0.5)
            g.tube("hardware", (x0, wr, z), (x1, wr, z), wr, sides=10)
            g.tube("steel", (x0 - 0.01, wr, z), (x1 + 0.01, wr, z), wr * 0.35, sides=8)
        g.tube("steel", (x, wr, -axle_z), (x, wr, axle_z), 0.035, sides=8)

    # chassis and yellow body
    g.box("hardware", -0.78, 0.78, 0.30, 0.40, -half + 0.08, half - 0.08)
    g.box("yellow", -0.82, 0.82, 0.40, 0.92, -half + 0.12, half - 0.28)
    g.box("yellow", -0.70, 0.70, 0.40, 0.78, half - 0.28, half - 0.06)
    g.box("body", -0.84, 0.84, 0.38, 0.46, -half + 0.10, half - 0.10)
    g.prism_yz("yellow", (
        (half - 0.28, 0.40),
        (half - 0.04, 0.40),
        (half - 0.04, 0.62),
        (half - 0.28, 0.78),
    ), -0.70, 0.70)

    # two seats and lap bars
    for z in (-0.55, 0.35):
        g.box("body", -0.62, -0.08, 0.46, 0.58, z - 0.28, z + 0.22)
        g.box("body", 0.08, 0.62, 0.46, 0.58, z - 0.28, z + 0.22)
        g.box("gunmetal", -0.62, -0.08, 0.58, 0.95, z - 0.30, z - 0.22)
        g.box("gunmetal", 0.08, 0.62, 0.58, 0.95, z - 0.30, z - 0.22)
        g.beam("steel", (-0.58, 0.78, z + 0.18), (-0.12, 0.78, z + 0.18), 0.04, 0.04)
        g.beam("steel", (0.12, 0.78, z + 0.18), (0.58, 0.78, z + 0.18), 0.04, 0.04)

    # lights and couplers
    g.box("cyan", -0.18, -0.08, 0.58, 0.68, half - 0.08, half - 0.02)
    g.box("cyan", 0.08, 0.18, 0.58, 0.68, half - 0.08, half - 0.02)
    g.box("red", -0.16, -0.08, 0.58, 0.66, -half + 0.02, -half + 0.08)
    g.box("red", 0.08, 0.16, 0.58, 0.66, -half + 0.02, -half + 0.08)
    g.tube("steel", (0.0, 0.36, half - 0.06), (0.0, 0.36, half + 0.08), 0.05, sides=8)
    g.tube("steel", (0.0, 0.36, -half - 0.08), (0.0, 0.36, -half + 0.06), 0.05, sides=8)
    g.box("hardware", -0.08, 0.08, 0.30, 0.42, half + 0.04, half + 0.12)
    g.box("hardware", -0.08, 0.08, 0.30, 0.42, -half - 0.12, -half - 0.04)
    return g
