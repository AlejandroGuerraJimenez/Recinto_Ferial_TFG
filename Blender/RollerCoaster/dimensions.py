"""Shared measures for the roller-coaster workshop models.

The table, pedestal, buttons and dial are authored at physical size. The attraction
(station, track, supports, vehicle) is authored at logical metres, scale 1:1. Unity
applies the 1:100 mock-up reduction once, on the workspace root.

Changing RAIL_SPACING and regenerating updates the station rails, the cross-ties
and the vehicle wheels, which all read this module.
"""

# ---- mock-up ----------------------------------------------------------------
MOCKUP_SCALE = 0.01          # 1:100, preview / Unity workspace only
USABLE_LOGICAL_W = 92.0      # metres, X
USABLE_LOGICAL_D = 64.0      # metres, Z
MAX_HEIGHT = 40.0

# ---- physical table (metres) ------------------------------------------------
TABLE_W = 1.00
TABLE_D = 0.80
TABLE_THICK = 0.06           # bottom y = 0, work surface y = 0.06
MARGIN_SIDE = 0.04
MARGIN_BACK = 0.04
MARGIN_FRONT = 0.12          # console strip, toward -Z (the user)
USABLE_W = TABLE_W - 2.0 * MARGIN_SIDE          # 0.92
USABLE_D = TABLE_D - MARGIN_FRONT - MARGIN_BACK  # 0.64
USABLE_Z = (MARGIN_FRONT - MARGIN_BACK) * 0.5    # +0.04, centre of the usable deck
FOOT_H = 0.008
BUTTON_SIZE = 0.045
DIAL_RADIUS = 0.028
PEDESTAL_H = 0.76            # floor placement, matches the workshop lift

# ---- attraction, logical metres --------------------------------------------
RAIL_SPACING = 1.20          # centre to centre
RAIL_DIAMETER = 0.15
RAIL_RADIUS = RAIL_DIAMETER * 0.5
RAIL_AXIS_Y = -RAIL_RADIUS   # rolling surface is y = 0, rail axis sits one radius below
TIE_PITCH = 1.0
TIE_HALF_Z = 0.09
SPINE_DROP = 0.55            # spine / support-head connection below the rolling surface
SPINE_RADIUS = 0.15
STATION_LENGTH = 12.0
STATION_HALF = STATION_LENGTH * 0.5
STATION_TRACK_Y = 3.0        # rolling surface of the station above the board
VEHICLE_LENGTH = 3.0
VEHICLE_HALF = VEHICLE_LENGTH * 0.5
WHEEL_RADIUS = 0.22
WHEEL_WIDTH = 0.10
WHEEL_BASE = 1.90            # distance between axles
PILLAR_REF = 15.0
COLUMN_UNIT = 1.0            # SupportColumn height; Unity scales Y only
BASE_H = 0.40
HEAD_DROP = 0.28

# Station connectors in station-local space: rolling surface, +Z forward.
ENTRY = (0.0, 0.0, -STATION_HALF)
EXIT = (0.0, 0.0, STATION_HALF)
ENTRY_DIR = (0.0, 0.0, 1.0)
EXIT_DIR = (0.0, 0.0, 1.0)

# Workshop placement of the station on the 92 x 64 m board (logical).
STATION_BOARD = (-30.0, STATION_TRACK_Y, 0.0)


def rail_x(side):
    """side = -1 left, +1 right."""
    return side * RAIL_SPACING * 0.5


def wheel_x(side):
    return rail_x(side)


def connector_table():
    return {
        "rail_spacing": RAIL_SPACING,
        "rail_diameter": RAIL_DIAMETER,
        "rail_radius": RAIL_RADIUS,
        "rail_axis_y": RAIL_AXIS_Y,
        "rolling_surface_y": 0.0,
        "tie_pitch": TIE_PITCH,
        "spine_drop": SPINE_DROP,
        "station_length": STATION_LENGTH,
        "station_entry": {"position": list(ENTRY), "direction": list(ENTRY_DIR)},
        "station_exit": {"position": list(EXIT), "direction": list(EXIT_DIR)},
        "vehicle_length": VEHICLE_LENGTH,
        "vehicle_pivot": "centre between wheels at rolling height, +Z forward",
        "crosstie_pivot": "midpoint between rail axes",
        "support_head_pivot": "connection with the track spine",
        "mockup_scale": MOCKUP_SCALE,
        "table_surface_y": TABLE_THICK,
    }
