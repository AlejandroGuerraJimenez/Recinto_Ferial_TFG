"""Track library: cross-tie, a pattern straight, and the static demo circuit.

CrossTie origin is the midpoint between the rail axes. Place it at
sample.position + sample.up * RAIL_AXIS_Y when the sample lies on the rolling surface.
"""

import math

from kit import Group

import dimensions as dim


def build_crosstie(mats):
    g = Group("CrossTie", mats)
    half = dim.RAIL_SPACING * 0.5
    # beam under the rails, clamps at each rail axis, hanger down toward the spine
    g.box("steel", -half - 0.12, half + 0.12, -0.16, -0.04, -dim.TIE_HALF_Z, dim.TIE_HALF_Z)
    for side in (-1, 1):
        x = dim.rail_x(side)
        g.box("hardware", x - 0.10, x + 0.10, -0.04, 0.05, -0.07, 0.07)
        g.box("gunmetal", x - 0.08, x + 0.08, 0.05, 0.09, -0.05, 0.05)
    g.box("steel", -0.08, 0.08, -dim.SPINE_DROP + dim.RAIL_RADIUS, -0.16, -0.06, 0.06)
    return g


def build_straight(mats, length=8.0):
    """Pattern straight, origin at mid-span on the rolling surface, +Z forward. Preview only."""
    g = Group("TrackStraight", mats)
    half = length * 0.5
    for side in (-1, 1):
        x = dim.rail_x(side)
        g.tube("red", (x, dim.RAIL_AXIS_Y, -half), (x, dim.RAIL_AXIS_Y, half), dim.RAIL_RADIUS, sides=8)
    g.tube("steel", (0.0, -dim.SPINE_DROP, -half), (0.0, -dim.SPINE_DROP, half), dim.SPINE_RADIUS, sides=8)
    z = -half + 0.5
    while z <= half - 0.5 + 1e-6:
        y = dim.RAIL_AXIS_Y
        g.box("steel", -dim.rail_x(1) - 0.12, dim.rail_x(1) + 0.12, y - 0.16, y - 0.04,
              z - dim.TIE_HALF_Z, z + dim.TIE_HALF_Z)
        z += dim.TIE_PITCH
    return g


def demo_knots():
    """Closed circuit used by the workshop demo, station connectors included."""
    return [
        dim.EXIT_BOARD,
        (-25.0, 4.0, 18.0),
        (-13.0, 6.0, 23.0),
        (12.0, 9.0, 23.0),
        (25.0, 8.0, 17.0),
        (30.0, 6.0, 0.0),
        (25.0, 4.0, -17.0),
        (12.0, 3.0, -23.0),
        (-13.0, 3.0, -23.0),
        (-25.0, 3.0, -18.0),
        dim.ENTRY_BOARD,
    ]


# filled after dimensions is imported; keep board connectors next to the station pose
def _board_connectors():
    sx, sy, sz = dim.STATION_BOARD
    dim.EXIT_BOARD = (sx, sy, sz + dim.STATION_HALF)
    dim.ENTRY_BOARD = (sx, sy, sz - dim.STATION_HALF)


_board_connectors()


def sample_demo(step=1.0):
    """Centripetal Catmull-Rom through the demo knots, then the 12 m station straight."""
    knots = demo_knots()
    points = []
    for i in range(len(knots) - 1):
        p0 = knots[i - 1] if i > 0 else knots[i]
        p1 = knots[i]
        p2 = knots[i + 1]
        p3 = knots[i + 2] if i + 2 < len(knots) else knots[i + 1]
        chord = _dist(p1, p2)
        n = max(1, int(math.ceil(chord / step)))
        for k in range(n):
            points.append(_catmull(p0, p1, p2, p3, k / n))
    # station straight from entry back to exit, y = station height
    entry, exit_ = dim.ENTRY_BOARD, dim.EXIT_BOARD
    n = max(1, int(round(dim.STATION_LENGTH / step)))
    for k in range(n + 1):
        t = k / n
        points.append((
            entry[0] + (exit_[0] - entry[0]) * t,
            entry[1] + (exit_[1] - entry[1]) * t,
            entry[2] + (exit_[2] - entry[2]) * t,
        ))
    return _frames(points)


def build_demo_track(mats, samples):
    """Rails, spine and ties for the blend preview. Not exported as its own FBX."""
    g = Group("DemoTrack", mats)
    for i in range(len(samples) - 1):
        a, b = samples[i], samples[i + 1]
        # skip the station span: Station.fbx already carries those rails
        if _in_station(a["p"]) and _in_station(b["p"]):
            continue
        for side in (-1, 1):
            g.tube("red", _rail_point(a, side), _rail_point(b, side), dim.RAIL_RADIUS, sides=8)
        g.tube("steel", _offset(a, 0.0, -dim.SPINE_DROP), _offset(b, 0.0, -dim.SPINE_DROP),
               dim.SPINE_RADIUS, sides=8)
    return g


def _rail_point(sample, side):
    return _offset(sample, dim.rail_x(side), dim.RAIL_AXIS_Y)


def _offset(sample, x, y):
    p, r, u = sample["p"], sample["r"], sample["u"]
    return (p[0] + r[0] * x + u[0] * y, p[1] + r[1] * x + u[1] * y, p[2] + r[2] * x + u[2] * y)


def _in_station(p):
    sx, sy, sz = dim.STATION_BOARD
    return abs(p[0] - sx) < 0.6 and abs(p[2] - sz) <= dim.STATION_HALF + 0.05 and abs(p[1] - sy) < 0.4


def tie_samples(samples, pitch=None):
    pitch = dim.TIE_PITCH if pitch is None else pitch
    if len(samples) < 2:
        return []
    length = samples[-1]["s"]
    out = []
    d = pitch
    while d < length - 0.5:
        sample = _at_distance(samples, d)
        if not _in_station(sample["p"]):
            out.append(sample)
        d += pitch
    return out


def support_samples(samples):
    out = []
    last = 0.0
    length = samples[-1]["s"]
    while length - last > 8.0:
        target = last + 8.0
        sample = _at_distance(samples, target)
        if not _in_station(sample["p"]) and sample["p"][1] > 1.6:
            out.append(sample)
            last = target
        else:
            last = target
    return out


def _at_distance(samples, distance):
    for i in range(1, len(samples)):
        if samples[i]["s"] >= distance:
            a, b = samples[i - 1], samples[i]
            span = b["s"] - a["s"]
            t = 0.0 if span < 1e-8 else (distance - a["s"]) / span
            return {
                "p": _lerp(a["p"], b["p"], t),
                "t": _norm(_lerp(a["t"], b["t"], t)),
                "r": _norm(_lerp(a["r"], b["r"], t)),
                "u": _norm(_lerp(a["u"], b["u"], t)),
                "s": distance,
            }
    return samples[-1]


def _frames(points):
    samples = []
    distance = 0.0
    prev_right = (1.0, 0.0, 0.0)
    for i, p in enumerate(points):
        if i == 0:
            tangent = _norm(_sub(points[1], points[0]))
        elif i == len(points) - 1:
            tangent = _norm(_sub(points[-1], points[-2]))
        else:
            tangent = _norm(_sub(points[i + 1], points[i - 1]))
        if i:
            distance += _dist(points[i - 1], p)
        right = _norm(_cross((0.0, 1.0, 0.0), tangent))
        if right == (0.0, 0.0, 0.0):
            right = prev_right
        # keep the previous side to avoid a flip
        if _dot(right, prev_right) < 0.0:
            right = (-right[0], -right[1], -right[2])
        up = _norm(_cross(tangent, right))
        prev_right = right
        samples.append({"p": p, "t": tangent, "r": right, "u": up, "s": distance})
    return samples


def _catmull(p0, p1, p2, p3, t):
    t2, t3 = t * t, t * t * t
    out = []
    for i in range(3):
        out.append(0.5 * (
            (2.0 * p1[i]) +
            (-p0[i] + p2[i]) * t +
            (2.0 * p0[i] - 5.0 * p1[i] + 4.0 * p2[i] - p3[i]) * t2 +
            (-p0[i] + 3.0 * p1[i] - 3.0 * p2[i] + p3[i]) * t3
        ))
    return tuple(out)


def _dist(a, b):
    return math.sqrt((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2 + (a[2] - b[2]) ** 2)


def _sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def _lerp(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)


def _dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def _cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def _norm(v):
    length = math.sqrt(_dot(v, v))
    if length < 1e-8:
        return (0.0, 0.0, 0.0)
    return (v[0] / length, v[1] / length, v[2] / length)
