"""Roller-coaster workshop models, phase 2.

Authored in Unity metres (Y up, +Z forward). The table is physical size; the attraction is
logical 1:1. The blend preview scales the attraction by 1:100 onto the usable deck.

Separate FBXs:
  Table, Pedestal, Button, Dial
  Station, Vehicle, CrossTie
  SupportBase, SupportColumn, SupportHead

Materials, lowercase in Unity: body, gunmetal, hardware, steel, deck, shell, red, yellow,
cyan, screen, glass.
"""

import json
import math
import os
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
sys.path.insert(0, os.path.abspath(os.path.join(ROOT, "..", "shared")))

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import kit  # noqa: E402
from kit import Group, U  # noqa: E402

import dimensions as dim  # noqa: E402
import station  # noqa: E402
import supports  # noqa: E402
import table as table_mod  # noqa: E402
import track  # noqa: E402
import vehicle  # noqa: E402

PROJECT = os.path.abspath(os.path.join(ROOT, "..", ".."))
BLEND_PATH = os.path.join(ROOT, "RollerCoaster.blend")
OUT_DIR = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models", "RollerCoaster")
PREVIEW_DIR = os.path.join(ROOT, "previews")
REF_PATH = os.path.join(ROOT, "assembly_ref.json")

BODY = (0.05, 0.08, 0.18, 1.0)
GUNMETAL = (0.17, 0.19, 0.23, 1.0)
HARDWARE = (0.10, 0.10, 0.12, 1.0)
STEEL = (0.62, 0.64, 0.70, 1.0)
DECK = (0.04, 0.10, 0.22, 1.0)
SHELL = (0.86, 0.88, 0.91, 1.0)
RED = (1.0, 0.10, 0.14, 1.0)
CYAN = (0.35, 0.86, 1.0, 1.0)
YELLOW = (1.0, 0.85, 0.10, 1.0)
SCREEN = (0.03, 0.12, 0.20, 1.0)
GLASS = (0.30, 0.72, 0.95, 1.0)
CONCRETE = (0.20, 0.20, 0.21, 1.0)
REPORT = {}


def out(name):
    return os.path.join(OUT_DIR, name + ".fbx")


def materials():
    mats = {
        "body": kit.make_material("Body", BODY, 0.38, metallic=0.45),
        "gunmetal": kit.make_material("Gunmetal", GUNMETAL, 0.30, metallic=0.85),
        "hardware": kit.make_material("Hardware", HARDWARE, 0.32, metallic=0.85),
        "steel": kit.make_material("Steel", STEEL, 0.20, metallic=0.95),
        "deck": kit.make_material("Deck", DECK, 0.55, metallic=0.35),
        "shell": kit.make_material("Shell", SHELL, 0.42, metallic=0.15),
        "red": kit.make_material("Red", RED, 0.18, emission=1.8),
        "cyan": kit.make_material("Cyan", CYAN, 0.18, emission=1.8),
        "yellow": kit.make_material("Yellow", YELLOW, 0.22, metallic=0.2),
        "screen": kit.make_material("Screen", SCREEN, 0.22, emission=0.9),
        "glass": kit.make_material("Glass", GLASS, 0.05, emission=0.15),
        "concrete": kit.make_material("Concrete", CONCRETE, 0.85),
    }
    try:
        mats["glass"].surface_render_method = "BLENDED"
        mats["glass"].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.35
    except Exception as error:
        print("glass alpha unavailable:", error)
    return mats


def parse_spacing():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--rail-spacing" in args:
        dim.RAIL_SPACING = float(args[args.index("--rail-spacing") + 1])
        print("RAIL_SPACING override", dim.RAIL_SPACING)


def hide_export(obj):
    obj.hide_render = True
    obj.hide_viewport = True
    obj.hide_set(True)


def place(obj, name, position, scale=1.0, right=(1.0, 0.0, 0.0), up=(0.0, 1.0, 0.0),
          tangent=(0.0, 0.0, 1.0), scale_y=None):
    copy = bpy.data.objects.new(name, obj.data)
    bpy.context.collection.objects.link(copy)
    copy.matrix_world = unity_matrix(position, right, up, tangent, scale, scale_y)
    return copy


def unity_matrix(position, right, up, tangent, scale, scale_y=None):
    """World matrix for a kit mesh (already in Blender space) posed in Unity coordinates."""
    sx = scale
    sy = scale if scale_y is None else scale_y
    sz = scale
    ux = Vector(right).normalized()
    uy = Vector(up).normalized()
    uz = Vector(tangent).normalized()
    unity = Matrix.Identity(4)
    unity.col[0][0:3] = ux * sx
    unity.col[1][0:3] = uy * sy
    unity.col[2][0:3] = uz * sz
    unity.col[3][0:3] = Vector(position)
    # C maps Unity (x, y, z) to Blender (-x, -z, y); mesh vertices already live in Blender space
    convert = Matrix((
        (-1.0, 0.0, 0.0, 0.0),
        (0.0, 0.0, -1.0, 0.0),
        (0.0, 1.0, 0.0, 0.0),
        (0.0, 0.0, 0.0, 1.0),
    ))
    inverse = Matrix((
        (-1.0, 0.0, 0.0, 0.0),
        (0.0, 0.0, 1.0, 0.0),
        (0.0, -1.0, 0.0, 0.0),
        (0.0, 0.0, 0.0, 1.0),
    ))
    return convert @ unity @ inverse


def assemble_preview(built, mats):
    table_obj = built["Table"]
    table_obj.hide_render = False
    table_obj.hide_viewport = False
    table_obj.hide_set(False)

    scale = dim.MOCKUP_SCALE
    board = (0.0, dim.TABLE_THICK, dim.USABLE_Z)

    def board_point(logical):
        return (
            board[0] + logical[0] * scale,
            board[1] + logical[1] * scale,
            board[2] + logical[2] * scale,
        )

    station_pos = board_point(dim.STATION_BOARD)
    place(built["Station"], "PreviewStation", station_pos, scale)

    samples = track.sample_demo(step=1.0)
    demo = track.build_demo_track(mats, samples)
    demo_obj = demo.build("DemoTrack")
    demo_obj.location = U(*board)
    demo_obj.scale = (scale, scale, scale)
    kit.report("DemoTrack", demo_obj, demo)

    for i, sample in enumerate(track.tie_samples(samples)):
        p = sample["p"]
        axis = (
            p[0] + sample["u"][0] * dim.RAIL_AXIS_Y,
            p[1] + sample["u"][1] * dim.RAIL_AXIS_Y,
            p[2] + sample["u"][2] * dim.RAIL_AXIS_Y,
        )
        place(built["CrossTie"], "PreviewTie%d" % i, board_point(axis), scale,
              sample["r"], sample["u"], sample["t"])

    for i, sample in enumerate(track.support_samples(samples)):
        p, up = sample["p"], sample["u"]
        head = (p[0] - up[0] * dim.SPINE_DROP, p[1] - up[1] * dim.SPINE_DROP, p[2] - up[2] * dim.SPINE_DROP)
        foot = (head[0], 0.0, head[2])
        place(built["SupportBase"], "PreviewBase%d" % i, board_point(foot), scale)
        column_h = max(0.2, head[1] - dim.BASE_H - dim.HEAD_DROP)
        col_pos = (foot[0], dim.BASE_H, foot[2])
        place(built["SupportColumn"], "PreviewColumn%d" % i, board_point(col_pos), scale,
              scale_y=scale * column_h / dim.COLUMN_UNIT)
        place(built["SupportHead"], "PreviewHead%d" % i, board_point(head), scale,
              sample["r"], sample["u"], sample["t"])

    # vehicle on the station and on the lift hill
    place(built["Vehicle"], "PreviewVehicleStation",
          board_point(dim.STATION_BOARD), scale)
    hill = track._at_distance(samples, samples[-1]["s"] * 0.28)
    place(built["Vehicle"], "PreviewVehicleHill", board_point(hill["p"]), scale,
          hill["r"], hill["u"], hill["t"])

    for name, seat in table_mod.button_seats():
        place(built["Button"], "PreviewButton_" + name, seat, 1.0)
    place(built["Dial"], "PreviewDial", table_mod.dial_seat(), 1.0)

    # floor variant: pedestal under the table, offset so the desk preview stays clean
    ped = place(built["Pedestal"], "PreviewPedestal", (1.40, 0.0, 0.0), 1.0)
    table_floor = place(built["Table"], "PreviewTableFloor", (1.40, dim.PEDESTAL_H, 0.0), 1.0)
    return samples, ped, table_floor


def write_reference(samples):
    payload = dim.connector_table()
    payload["station_board"] = list(dim.STATION_BOARD)
    payload["demo_length_m"] = round(samples[-1]["s"], 3)
    payload["demo_knots"] = [list(k) for k in track.demo_knots()]
    payload["exports"] = [
        "Table", "Pedestal", "Button", "Dial", "Station", "Vehicle",
        "CrossTie", "SupportBase", "SupportColumn", "SupportHead",
    ]
    with open(REF_PATH, "w", encoding="utf-8") as handle:
        json.dump(payload, handle, indent=2)
    print("WROTE", REF_PATH)


def verify(built):
    checks = []

    def bounds(name):
        return kit.unity_bounds(built[name])

    t_lo, t_hi = bounds("Table")
    checks.append(("table_origin_bottom", abs(t_lo[1]) < 0.002))
    checks.append(("table_surface", abs(t_hi[1] - dim.TABLE_THICK) < 0.02 or t_hi[1] >= dim.TABLE_THICK - 0.001))
    checks.append(("table_centred_x", abs(t_lo[0] + t_hi[0]) < 0.02))
    checks.append(("table_centred_z", abs(t_lo[2] + t_hi[2]) < 0.02))

    s_lo, s_hi = bounds("Station")
    checks.append(("station_z_span", abs((s_hi[2] - s_lo[2]) - dim.STATION_LENGTH) < 0.35))
    checks.append(("station_centred_z", abs(s_lo[2] + s_hi[2]) < 0.35))
    checks.append(("station_rolling", s_lo[1] < -2.5 and s_hi[1] > 0.2))

    v_lo, v_hi = bounds("Vehicle")
    checks.append(("vehicle_forward_z", (v_hi[2] - v_lo[2]) > (v_hi[0] - v_lo[0])))
    checks.append(("vehicle_contact", abs(v_lo[1]) < 0.03))
    checks.append(("vehicle_length", abs((v_hi[2] - v_lo[2]) - dim.VEHICLE_LENGTH) < 0.35))

    c_lo, c_hi = bounds("CrossTie")
    checks.append(("crosstie_centred", abs(c_lo[0] + c_hi[0]) < 0.05 and abs(c_lo[2] + c_hi[2]) < 0.05))
    checks.append(("crosstie_gauge", (c_hi[0] - c_lo[0]) > dim.RAIL_SPACING))

    b_lo, b_hi = bounds("SupportBase")
    checks.append(("base_bottom", abs(b_lo[1]) < 0.002))
    col_lo, col_hi = bounds("SupportColumn")
    checks.append(("column_bottom", abs(col_lo[1]) < 0.002))
    checks.append(("column_unit", abs((col_hi[1] - col_lo[1]) - dim.COLUMN_UNIT) < 0.02))
    h_lo, h_hi = bounds("SupportHead")
    checks.append(("head_connection", abs(h_hi[1]) < 0.03))

    p_lo, p_hi = bounds("Pedestal")
    checks.append(("pedestal_bottom", abs(p_lo[1]) < 0.002))

    failed = [name for name, ok in checks if not ok]
    for name, ok in checks:
        print("CHECK", name, "OK" if ok else "FAIL")
    if failed:
        raise RuntimeError("verification failed: " + ", ".join(failed))
    print("VERIFY_OK", len(checks))


PREVIEW_VIEWS = (
    # offset so aim_camera is not looking straight down the world-up axis
    ("preview_top", (0.02, 1.35, 0.06), (0.0, 0.06, 0.04), 50),
    ("preview_front", (0.0, 0.28, -1.15), (0.0, 0.10, 0.0), 40),
    ("preview_side", (1.20, 0.32, 0.04), (0.0, 0.10, 0.04), 40),
    ("preview_detail", (-0.42, 0.22, -0.18), (-0.30, 0.10, 0.04), 55),
    ("preview", (0.85, 0.55, -0.95), (0.05, 0.08, 0.04), 35),
)


def main():
    parse_spacing()
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    kit.clear_scene()
    kit.ZFIGHT_EPS = 0.0015
    mats = materials()

    groups = {
        "Table": table_mod.build_table(mats),
        "Pedestal": table_mod.build_pedestal(mats),
        "Button": table_mod.build_button(mats),
        "Dial": table_mod.build_dial(mats),
        "Station": station.build_station(mats),
        "Vehicle": vehicle.build_vehicle(mats),
        "CrossTie": track.build_crosstie(mats),
        "SupportBase": supports.build_base(mats),
        "SupportColumn": supports.build_column(mats),
        "SupportHead": supports.build_head(mats),
    }

    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    built = {}
    for name, group in groups.items():
        kit.ZFIGHT_EPS = 0.001 if name in ("Table", "Pedestal", "Button", "Dial") else 0.004
        obj = group.build(name)
        kit.report(name, obj, group)
        kit.export_fbx(obj, out(name))
        built[name] = obj
        hide_export(obj)
        lows, highs = kit.unity_bounds(obj)
        REPORT[name] = {
            "tris": group.triangles(),
            "bounds_min": [round(v, 4) for v in lows],
            "bounds_max": [round(v, 4) for v in highs],
            "size": [round(highs[i] - lows[i], 4) for i in range(3)],
        }

    verify(built)
    samples, _, _ = assemble_preview(built, mats)
    write_reference(samples)

    ground = Group("PreviewGround", mats)
    ground.box("concrete", -2.2, 2.6, -0.02, 0.0, -2.0, 2.0)
    ground.build()
    kit.add_preview_rig((1.2, 1.6, -1.4), (0.6, 0.4, -0.8), (-0.5, 0.5, 0.6), clip_end=20.0)
    for obj in bpy.data.objects:
        if obj.type == "LIGHT" and obj.data.type == "AREA":
            obj.data.energy *= 0.018
        elif obj.type == "LIGHT" and obj.data.type == "SUN":
            obj.data.energy = 1.8
    bpy.context.scene.view_settings.view_transform = "AgX"

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    kit.render_preview(PREVIEW_DIR, PREVIEW_VIEWS)
    print("WROTE", BLEND_PATH)
    print("RAIL_SPACING", dim.RAIL_SPACING, "WHEEL_X", dim.wheel_x(1), "TIE_HALF", dim.RAIL_SPACING * 0.5)
    report_path = os.path.join(ROOT, "build_report.json")
    with open(report_path, "w", encoding="utf-8") as handle:
        json.dump(REPORT, handle, indent=2)
    print("WROTE", report_path)


if __name__ == "__main__":
    main()
