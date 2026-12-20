"""Modular supports. Only the column length changes; plates and connectors keep their shape.

SupportBase / SupportColumn: origin at the bottom centre.
SupportHead: origin at the connection with the track spine.
SupportColumn is COLUMN_UNIT metres tall so Unity can scale Y without stretching the ends.
"""

from kit import Group

import dimensions as dim


def build_base(mats):
    g = Group("SupportBase", mats)
    g.box("hardware", -0.40, 0.40, 0.0, 0.10, -0.40, 0.40)
    g.box("body", -0.32, 0.32, 0.10, 0.28, -0.32, 0.32)
    g.box("steel", -0.22, 0.22, 0.28, dim.BASE_H, -0.22, 0.22)
    g.tube("gunmetal", (0.0, dim.BASE_H - 0.04, 0.0), (0.0, dim.BASE_H, 0.0), 0.16, sides=8)
    return g


def build_column(mats):
    g = Group("SupportColumn", mats)
    h = dim.COLUMN_UNIT
    # uniform shaft: Y scale must not deform a shaped capital
    g.tube("steel", (0.0, 0.0, 0.0), (0.0, h, 0.0), 0.11, sides=8)
    return g


def build_head(mats):
    g = Group("SupportHead", mats)
    # origin = spine connection; the yoke hangs in -Y
    g.box("steel", -0.28, 0.28, -0.10, 0.0, -0.16, 0.16)
    g.box("hardware", -0.36, 0.36, -0.18, -0.10, -0.12, 0.12)
    g.tube("gunmetal", (0.0, -dim.HEAD_DROP, 0.0), (0.0, -0.18, 0.0), 0.13, sides=8)
    g.box("cyan", -0.20, 0.20, -0.12, -0.10, 0.12, 0.16)
    return g
