"""
Spec 049 §3.1 (US-350, US-348, US-349): what the City asks the district to build, on the scrub between the main road and the highway, facing the highway.

  village_solar_w / _m / _e   one acre each of the solar park, side by side: four rows of panels that run on into the next acre, the fence along both sides and at the two ends;
                           the east end by the estate road has the gate, the inverter house and its transformer
  village_solar_site          one acre while it is built: posts and rails, a first row of panels, crates and a cable trench
  village_college          two acres: a long two-storey block with a clock tower, its lawns, the library beside it
  village_hospital         two acres: a three-storey block with the red cross, the emergency porch, an ambulance
  village_college_site, village_hospital_site   the same two acres while the district builds: walls half up in bamboo scaffolding, bricks, sand, rods
Each is framed to itself (no recorded frame), like the estate's pieces. The solar acres are in acres (1 = the tile); the two buildings at the village's building scale.
"""
import math
import random

from mathutils import Matrix

R = S = A = G = F = B = V = None   # set by install()

ROWS = (0.330, 0.115, -0.100, -0.315)   # each row's middle; the panels face the sun, down the page
TILT = 24.0


# ---------------------------------------------------------------- the solar park

def galv():
    return B.mat("galvPark", 0x7C868D, rough=0.45, metal=0.75, grain=0.1, scale=120.0)


def table(o, y, x0=-0.5, x1=0.5, n=10, panels=True):
    """One row of modules on its rails and posts, open at both ends so the next acre carries it on."""
    frame = B.mat("pvFrame", 0xAEB4BA, rough=0.35, metal=0.85)
    cell = B.mat("pvCellPark", 0x16305E, rough=0.14, grain=0.1, scale=90, metal=0.4)
    line = B.mat("pvLine", 0x8E9AAC, rough=0.4, metal=0.6)
    t = Matrix.Translation((0, y, 0.062)) @ Matrix.Rotation(math.radians(TILT), 4, "X")

    def on(name, size, loc, m, **kw):
        part = R.box(name, size, (0, 0, 0), m, outline=False, **kw)
        part.matrix_world = t @ Matrix.Translation(loc)
        o.append(part)

    step, deep = (x1 - x0) / n, 0.132
    if panels:
        for i in range(n):
            x = x0 + (i + 0.5) * step
            on("frame", (step - 0.003, deep, 0.006), (x, 0, 0), frame, bevel=0.001)
            for k in (-1, 1):   # two modules one above the other
                on("glass", (step - 0.009, deep / 2 - 0.006, 0.002), (x, k * deep / 4, 0.0034), cell)
                for j in (-1, 0, 1):
                    on("bus", (0.0008, deep / 2 - 0.006, 0.0006), (x + j * step * 0.24, k * deep / 4, 0.0047), line)
                on("cross", (step - 0.009, 0.0008, 0.0006), (x, k * deep / 4, 0.0047), line)
    for y2 in (-0.040, 0.040):
        on("rail", (x1 - x0, 0.006, 0.006), ((x0 + x1) / 2, y2, -0.007), galv())
    for i in range(5):
        x = x0 + (i + 0.5) * (x1 - x0) / 5
        for dy in (-0.036, 0.036):
            top = 0.062 + dy * math.tan(math.radians(TILT)) - 0.008
            o.append(V.rod("post", (x, y + dy, 0.0), (x, y + dy, top), 0.0036, galv(), segs=6))


def fence(o, x0, y0, x1, y1, gap=None):
    """Chain link on concrete posts with a wire along the top; gap: (from, to) along its length for a gate."""
    length = math.hypot(x1 - x0, y1 - y0)
    n = max(2, int(round(length / 0.125)))
    wire = B.mat("fenceWire", 0x8D9499, rough=0.5, metal=0.7)
    for i in range(n + 1):
        f = i / n
        if gap and gap[0] < f * length < gap[1]:
            continue
        x, y = x0 + (x1 - x0) * f, y0 + (y1 - y0) * f
        o.append(V.box("fencePost", (0.010, 0.010, 0.078), (x, y, 0.039), F.concrete(0), bevel=0.001))
    parts = [(0, length)] if not gap else [(0, gap[0]), (gap[1], length)]
    dx, dy = (x1 - x0) / length, (y1 - y0) / length
    for a, b in parts:
        pa, pb = (x0 + dx * a, y0 + dy * a), (x0 + dx * b, y0 + dy * b)
        for z in (0.016, 0.040, 0.064, 0.076):
            o.append(V.rod("wire", (pa[0], pa[1], z), (pb[0], pb[1], z), 0.0010, wire, segs=4))
        m = int((b - a) / 0.020)
        for i in range(m):   # the mesh, as crossing wires
            s0, s1 = a + (b - a) * i / m, a + (b - a) * (i + 1) / m
            for lo, hi in ((0.014, 0.064), (0.064, 0.014)):
                o.append(V.rod("mesh", (x0 + dx * s0, y0 + dy * s0, lo), (x0 + dx * s1, y0 + dy * s1, hi), 0.0006, wire, segs=3))


def gravel(o, rnd, w, d, cx=0.0, cy=0.0):
    """Short dry grass worn to earth between the rows: strips of beaten ground."""
    earth = B.mat("parkEarth", 0xA98C5E, rough=1.0, grain=0.25, scale=90.0)
    o.append(R.box("aisle", (w, d, 0.003), (cx, cy, 0.0016), earth, outline=False))


def solar_acre(end):
    rnd = random.Random(3490 + {"w": 0, "m": 1, "e": 2, "site": 3}[end])
    o = []
    x1 = 0.17 if end == "e" else 0.5
    for y in (0.2225, 0.0075, -0.2075):
        gravel(o, rnd, x1 + 0.5 if end == "e" else 1.0, 0.045, (x1 - 0.5) / 2 if end == "e" else 0.0, y)
    if end == "site":
        for k, y in enumerate(ROWS):
            table(o, y, panels=k == 0)
        o.append(R.box("trench", (0.9, 0.022, 0.004), (0, -0.205, 0.004), B.mat("trenchEarth", 0x6B4A2C, rough=1.0, grain=0.3), outline=False))
        for k, (x, y) in enumerate(((-0.30, -0.425), (-0.19, -0.425), (0.24, -0.43))):
            o.append(V.box("crate%d" % k, (0.085, 0.040, 0.050), (x, y, 0.025), F.wood(k % 3), bevel=0.002))
        B.rebar_bundle(o, 0.02, -0.425, 0.008, n=8, length=0.16)
        return o
    for y in ROWS:
        table(o, y, x1=x1, n=10 if x1 == 0.5 else 7)
    fence(o, -0.5, 0.455, 0.5, 0.455)
    fence(o, -0.5, -0.445, 0.5, -0.445)
    if end == "w":
        fence(o, -0.492, -0.445, -0.492, 0.455)
    if end == "e":   # the gate on the estate road's side, the inverter house, its transformer, the sign
        fence(o, 0.488, -0.445, 0.488, 0.455, gap=(0.13, 0.33))
        for y in (-0.315, -0.115):
            o.append(V.box("gatePost", (0.022, 0.022, 0.105), (0.488, y, 0.0525), V.lime(0xE6D6B0), bevel=0.002))
        gravel(o, rnd, 0.29, 0.88, 0.335, 0.005)
        V.plant_house(o, 0.335, 0.300, 0.20, 0.15, 0.115, 0x2F7A4A, "inverter")
        B.signboard(o, 0.335, 0.300 - 0.082, 0.137, 0.15, 0.026, 0x2F7A4A, 0xE9B53A, "none")
        green = B.mat("trafoGreen", 0x4C6B57, rough=0.5, metal=0.3, grain=0.12)
        o.append(V.box("trafo", (0.085, 0.060, 0.070), (0.335, 0.110, 0.045), green, bevel=0.003))
        for i in range(7):
            o.append(V.box("fin", (0.0035, 0.074, 0.052), (0.302 + i * 0.011, 0.110, 0.045), green))
        for i in (-1, 0, 1):
            o.append(V.cyl("bushing", 0.0050, 0.0034, 0.026, (0.335 + i * 0.022, 0.110, 0.093), B.mat("porcelain", 0x7A3B22, rough=0.25, coat=0.6), segs=10))
        o.append(V.box("trafoPad", (0.12, 0.09, 0.012), (0.335, 0.110, 0.006), F.concrete(1), bevel=0.001))
        o.append(V.rod("signPostA", (0.23, -0.395, 0.0), (0.23, -0.395, 0.095), 0.0036, galv(), segs=8))
        o.append(V.rod("signPostB", (0.36, -0.395, 0.0), (0.36, -0.395, 0.095), 0.0036, galv(), segs=8))
        o.append(V.box("board", (0.155, 0.006, 0.056), (0.295, -0.399, 0.083), V.paint(0x2F7A4A), bevel=0.001))
        o.append(V.cyl("sun", 0.013, 0.013, 0.003, (0.246, -0.4035, 0.083), V.paint(0xF0C23A), segs=24, rot=B.lie("y")))
        for i in range(8):
            a = i * math.tau / 8
            o.append(V.box("ray", (0.008, 0.002, 0.0026), (0.246 + math.cos(a) * 0.0195, -0.4035, 0.083 + math.sin(a) * 0.0195), V.paint(0xF0C23A), rot=Matrix.Rotation(-a, 3, "Y")))
        for k, z in enumerate((0.094, 0.080, 0.068)):
            o.append(V.box("words%d" % k, (0.076 - k * 0.014, 0.002, 0.0055 if k else 0.008), (0.314 - k * 0.007, -0.4032, z), V.paint(0xF1EBDA)))
    return o


# ---------------------------------------------------------------- the college and the hospital: two acres, their front to the highway

HALF, BACK, FRONT = 0.79, 0.29, -0.285   # the plot at the village's building scale


def campus_wall(o, h, wall_hex, gate=0.13):
    """A plastered wall under a brick coping round two acres, its gate in the middle of the front."""
    m, cap = V.lime(wall_hex), F.brick_mats()[0]
    for name, x0, y0, x1, y1, hh in (("back", -HALF, BACK, HALF, BACK, h), ("left", -HALF + 0.001, FRONT, -HALF + 0.001, BACK, h - 0.001), ("right", HALF - 0.001, FRONT, HALF - 0.001, BACK, h - 0.002),
                                     ("frontL", -HALF, FRONT, -gate, FRONT, h - 0.012), ("frontR", gate, FRONT, HALF, FRONT, h - 0.012)):
        w, d = max(0.020, abs(x1 - x0)), max(0.020, abs(y1 - y0))
        o.append(V.box("wall_" + name, (w, d, hh), ((x0 + x1) / 2, (y0 + y1) / 2, hh / 2), m))
        o.append(V.box("coping_" + name, (w + 0.008, d + 0.008, 0.007), ((x0 + x1) / 2, (y0 + y1) / 2, hh + 0.0035), cap, bevel=0.001))
    for sx in (-1, 1):
        o.append(V.box("gatePost", (0.034, 0.034, h + 0.045), (sx * gate, FRONT, (h + 0.045) / 2), m, bevel=0.002))
        o.append(V.box("gateCap", (0.042, 0.042, 0.009), (sx * gate, FRONT, h + 0.0495), cap, bevel=0.0015))


def lawn(o, x, y, w, d):
    o.append(R.box("kerb", (w + 0.012, d + 0.012, 0.007), (x, y, 0.0035), F.brick_mats()[1], outline=False))
    o.append(R.box("lawn", (w, d, 0.010), (x, y, 0.005), B.mat("campusLawn", 0x5F8F34, rough=1.0, grain=0.35, scale=240.0), outline=False))


def going_up(seed, wall_hex, gate, blocks):
    """Two acres while they are built on: the wall round them, each block's walls half up in scaffolding, rods and a heap of earth."""
    rnd = random.Random(seed)
    o = []
    V.ground(o, rnd, 1.50, 0.40, -0.06)
    campus_wall(o, 0.050, wall_hex, gate)
    for x, w, d, cy in blocks:
        part = []
        V.going_up(part, rnd, w, d, cy)
        o += F.moved(part, x, 0, 0)
    B.rebar_bundle(o, 0.36, -0.215, 0.008, n=9, length=0.20)
    return o


def city_college():
    rnd = random.Random(3480)
    o = []
    V.ground(o, rnd, 1.50, 0.40, -0.06)
    campus_wall(o, 0.050, 0xE4D3A4)
    cream, red = V.lime(0xECDDB6), 0x9A3A28
    w, d, cy, h = 1.06, 0.18, 0.165, 0.24
    cx = -0.16
    block = []
    pillars = [-0.49 + i * 0.098 for i in range(11) if abs(-0.49 + i * 0.098) > 0.10]
    V.long_block(block, cream, red, w, d, h, cy, 0xD9C690, red, pillars)
    front = cy - d / 2
    block.append(V.box("storeyBand", (w + 0.012, d + 0.012, 0.012), (0, cy, 0.035 + h * 0.5), V.lime(red), bevel=0.0012))
    for i in range(11):
        x = -0.44 + i * 0.088
        if abs(x) < 0.10:
            continue
        V.window(block, x, front, 0.158, 0.046, 0.046, name="up%d" % i)
        if i % 3 == 1:
            V.door(block, x, front, 0.035, 0.044, 0.082, 0x2F5D3A, name="room%d" % i)
        else:
            V.window(block, x, front, 0.066, 0.046, 0.042, name="low%d" % i)
    # the clock tower over the entrance: red brick to its waist, a clock on two sides, a small dome
    tw, ty, th = 0.17, cy - 0.060, 0.40
    block.append(V.box("tower", (tw, 0.17, th), (0, ty, 0.035 + th / 2), cream))
    block.append(V.box("towerBase", (tw + 0.010, 0.18, 0.10), (0, ty, 0.085), V.lime(red), bevel=0.002))
    V.door(block, 0, ty - 0.0905, 0.036, 0.070, 0.090, 0x4A2A16, name="mainDoor")
    for z in (0.175, 0.285):
        block.append(V.box("towerBand", (tw + 0.012, 0.182, 0.010), (0, ty, z), V.lime(red), bevel=0.001))
    for face in ("front", "side"):
        loc = (0, ty - 0.087, 0.350) if face == "front" else (tw / 2 + 0.002, ty, 0.350)
        rot = B.lie("y") if face == "front" else B.lie("x")
        block.append(V.cyl("clockRim", 0.041, 0.041, 0.005, loc, V.lime(red), segs=36, rot=rot))
        out = (0, -0.002, 0) if face == "front" else (0.002, 0, 0)
        block.append(V.cyl("clockFace", 0.036, 0.036, 0.005, tuple(a + b for a, b in zip(loc, out)), V.paint(0xF4EEDC), segs=36, rot=rot))
        ink = V.paint(0x2A2622)
        if face == "front":
            block.append(V.box("hour", (0.004, 0.002, 0.019), (0.004, loc[1] - 0.0052, loc[2] + 0.006), ink, rot=Matrix.Rotation(0.6, 3, "Y")))
            block.append(V.box("minute", (0.003, 0.002, 0.028), (-0.006, loc[1] - 0.0056, loc[2] + 0.010), ink, rot=Matrix.Rotation(-0.5, 3, "Y")))
        else:
            block.append(V.box("hour", (0.002, 0.004, 0.019), (loc[0] + 0.0052, 0.004 + ty, loc[2] + 0.006), ink, rot=Matrix.Rotation(-0.6, 3, "X")))
            block.append(V.box("minute", (0.002, 0.003, 0.028), (loc[0] + 0.0056, -0.006 + ty, loc[2] + 0.010), ink, rot=Matrix.Rotation(0.5, 3, "X")))
    top = 0.035 + th
    block.append(V.box("towerEave", (tw + 0.040, 0.21, 0.012), (0, ty, top + 0.006), V.slab_m(), bevel=0.002))
    for sx in (-1, 1):
        for sy in (-1, 1):
            block.append(V.cyl("chhatri", 0.0075, 0.0070, 0.050, (sx * 0.050, ty + sy * 0.050, top + 0.037), cream, segs=14))
    block.append(V.box("chhatriSlab", (0.145, 0.145, 0.010), (0, ty, top + 0.067), V.slab_m(), bevel=0.002))
    block.append(V.ball("dome", 0.056, (0, ty, top + 0.074), V.lime(red), scale=(1, 1, 0.92), segs=36, rings=20))
    block.append(V.rod("finial", (0, ty, top + 0.12), (0, ty, top + 0.152), 0.0030, B.brass(), segs=8))
    block.append(V.ball("finialBall", 0.0065, (0, ty, top + 0.142), B.brass()))
    B.signboard(block, 0.30, front - 0.022, 0.035 + h + 0.027, 0.32, 0.032, 0x2F5D3A, 0xE6DCC0, "book")
    o += F.moved(block, cx, 0, 0)
    # the library: one tall storey under a tiled roof, long windows
    lx, ly, lw, ld, lh = 0.590, 0.060, 0.25, 0.33, 0.165
    o.append(V.box("libPlinth", (lw + 0.03, ld + 0.03, 0.030), (lx, ly, 0.015), F.concrete(1), bevel=0.003))
    o.append(V.box("libWalls", (lw, ld, lh), (lx, ly, 0.030 + lh / 2), cream))
    o.append(V.box("libDado", (lw + 0.004, ld + 0.004, 0.032), (lx, ly, 0.046), V.lime(red)))
    V.door(o, lx, ly - ld / 2, 0.030, 0.056, 0.096, 0x4A2A16, name="libDoor")
    for dx in (-0.080, 0.080):
        V.window(o, lx + dx, ly - ld / 2, 0.112, 0.040, 0.082, name="lib%d" % round(dx * 100))
    glass = B.mat("endGlass", 0x31505E, rough=0.08, metal=0.5)
    for k in range(4):
        y = ly - 0.115 + k * 0.077
        o.append(V.box("libSide", (0.004, 0.036, 0.082), (lx + lw / 2 + 0.0015, y, 0.112), glass))
        o.append(V.box("libSill", (0.012, 0.046, 0.006), (lx + lw / 2 + 0.004, y, 0.068), V.lime(red)))
        o.append(V.box("libShade", (0.020, 0.050, 0.005), (lx + lw / 2 + 0.008, y, 0.158), V.slab_m()))
    roof = []
    F.tiled_roof(roof, rnd, ld, lw + 0.02, 0.070, 0.0, 0.024, rows=8, cols=19)
    for part in roof:
        part.matrix_world = Matrix.Translation((lx, ly, 0.030 + lh + 0.004)) @ Matrix.Rotation(math.radians(90), 4, "Z") @ part.matrix_world
    o += roof
    for sy in (-1, 1):
        y = ly + sy * (ld / 2 - 0.002)
        o.append(R.poly_mesh("libGable", [(lx - lw / 2, y, 0.030 + lh - 0.004), (lx + lw / 2, y, 0.030 + lh - 0.004), (lx, y, 0.030 + lh + 0.062)], [(0, 1, 2)], cream, outline=False))
    # lawns either side of the way in, a flag, trees, benches
    lawn(o, -0.445, -0.165, 0.50, 0.15)
    lawn(o, 0.300, -0.165, 0.24, 0.15)
    for x, y, k, seed in ((-0.66, -0.175, 1.05, 3481), (-0.46, -0.160, 0.95, 3482), (0.33, -0.170, 1.0, 3483)):
        V.shade_tree(o, x, y, k=k, seed=seed)
    fx, fy = -0.265, -0.165
    for i, r in enumerate((0.046, 0.033, 0.022)):
        o.append(V.box("flagStep%d" % i, (r * 2, r * 2, 0.014), (fx, fy, 0.012 + i * 0.014), V.stone_m() if i % 2 == 0 else V.lime(0xE9DCB8), bevel=0.002))
    o.append(V.rod("flagpole", (fx, fy, 0.04), (fx, fy, 0.36), 0.0036, B.steel(), segs=10))
    V.flag_cloth(o, fx, fy, 0.356, w=0.070, h=0.048, along="x")
    B.bench(o, 0.24, -0.135, w=0.11, z=0.045)
    return o


def city_hospital():
    rnd = random.Random(3491)
    o = []
    V.ground(o, rnd, 1.50, 0.40, -0.06)
    campus_wall(o, 0.050, 0xDDE3DC, gate=0.15)
    white, teal = V.lime(0xEDEEE6), 0x3E7E96
    w, d, cy, h = 0.92, 0.20, 0.160, 0.135
    cx = -0.23
    block = []
    V.long_block(block, white, teal, w, d, h, cy, 0xD9D9CC, teal, [-0.42 + i * 0.12 for i in range(8) if not (i in (3, 4))], up=2 * V.FLOOR)
    front = cy - d / 2
    xs = [-0.405 + i * 0.09 for i in range(10)]
    for k in range(2):
        z = 0.035 + h + k * V.FLOOR
        V.upper_floor(block, w, d, cy, z, xs, teal, "ward%d" % k, rail=k == 0)
        glass = B.mat("endGlass", 0x31505E, rough=0.08, metal=0.5)
        for y in (cy - d * 0.24, cy + d * 0.24):   # the end that shows from this side
            block.append(V.box("eastEnd", (0.004, 0.044, 0.042), (w / 2 + 0.0015, y, z + 0.060), glass))
            block.append(V.box("eastSill", (0.012, 0.056, 0.005), (w / 2 + 0.004, y, z + 0.036), V.lime(teal)))
            block.append(V.box("eastShade", (0.020, 0.060, 0.005), (w / 2 + 0.008, y, z + 0.086), V.slab_m()))
    for i, x in enumerate(xs):
        if 2 < i < 7:
            continue
        V.window(block, x, front, 0.100, 0.046, 0.044, name="ground%d" % i)
    V.door(block, 0, front, 0.035, 0.095, 0.092, 0x2C6A78, name="mainDoor")
    roof = 0.035 + h + 2 * V.FLOOR
    V.red_cross(block, 0, front - 0.022, roof + 0.030, 0.070, "roofCross")
    block.append(V.box("stairHead", (0.13, 0.11, 0.075), (-0.33, cy + 0.02, roof + 0.045), white))
    block.append(V.box("stairSlab", (0.15, 0.13, 0.010), (-0.33, cy + 0.02, roof + 0.0875), V.slab_m(), bevel=0.002))
    for x in (0.18, 0.27, 0.36):   # the water tanks on the roof
        block.append(V.cyl("tank", 0.031, 0.031, 0.055, (x, cy + 0.03, roof + 0.040), V.paint(0x1F2A36), segs=22))
        block.append(V.cyl("tankCap", 0.033, 0.010, 0.012, (x, cy + 0.03, roof + 0.073), V.paint(0x1F2A36), segs=22))
    # the porch over the way in: four columns, a deep slab with a red edge
    py = front - 0.155
    for sx in (-1, 1):
        for y in (py - 0.045, py + 0.05):
            block.append(V.cyl("porchPillar", 0.011, 0.011, 0.118, (sx * 0.105, y, 0.059), white, segs=16))
    block.append(V.box("porch", (0.27, 0.17, 0.014), (0, py, 0.125), V.slab_m(), bevel=0.002))
    block.append(V.box("porchEdge", (0.274, 0.006, 0.026), (0, py - 0.086, 0.126), V.paint(0xB0281C)))
    for k in range(5):
        block.append(V.box("porchWord", (0.022, 0.002, 0.011), (-0.066 + k * 0.033, py - 0.0898, 0.126), V.paint(0xF4EEDC)))
    o += F.moved(block, cx, 0, 0)
    # the emergency wing: two storeys, its own cross and a wide door for the ambulance
    ex, ey, ew, ed, eh = 0.545, 0.090, 0.34, 0.30, 0.235
    o.append(V.box("wingPlinth", (ew + 0.03, ed + 0.03, 0.026), (ex, ey, 0.013), F.concrete(1), bevel=0.003))
    o.append(V.box("wing", (ew, ed, eh), (ex, ey, 0.026 + eh / 2), white))
    o.append(V.box("wingDado", (ew + 0.004, ed + 0.004, 0.030), (ex, ey, 0.041), V.lime(teal)))
    o.append(V.box("wingBand", (ew + 0.010, ed + 0.010, 0.011), (ex, ey, 0.150), V.lime(teal), bevel=0.001))
    wing_roof = []
    V.flat_roof(wing_roof, ew, ed, 0.026 + eh, 0.0, white, lip_m=V.lime(0xD9D9CC), lip=0.024, over=0.01, name="wingRoof")
    o += F.moved(wing_roof, ex, ey, 0)
    ef = ey - ed / 2
    V.door(o, ex - 0.055, ef, 0.026, 0.110, 0.098, 0xB0281C, name="emergency")
    V.window(o, ex + 0.085, ef, 0.092, 0.060, 0.044, name="wingLow")
    for dx in (-0.105, 0.0, 0.105):
        V.window(o, ex + dx, ef, 0.200, 0.046, 0.046, name="wingUp%d" % round(dx * 100))
    V.red_cross(o, ex, ef - 0.012, 0.290, 0.050, "wingCross")
    glass = B.mat("endGlass", 0x31505E, rough=0.08, metal=0.5)
    for y in (ey - 0.085, ey, ey + 0.085):
        for z in (0.092, 0.200):
            o.append(V.box("wingSide", (0.004, 0.044, 0.044), (ex + ew / 2 + 0.0015, y, z), glass))
            o.append(V.box("wingSill", (0.012, 0.056, 0.005), (ex + ew / 2 + 0.004, y, z - 0.026), V.lime(teal)))
            o.append(V.box("wingShade", (0.020, 0.060, 0.005), (ex + ew / 2 + 0.008, y, z + 0.027), V.slab_m()))
    o.append(R.box("bay", (0.60, 0.115, 0.005), (0.44, -0.150, 0.0045), B.mat("bayAsphalt", 0x55534F, rough=0.95, grain=0.2, scale=200.0), outline=False))
    V.vehicle(o, 0.52, -0.135, 0xF1EEE4, "ambulanceA", boxy=True, lamp_hex=0x2A62C8, stripe_hex=0xB0281C)
    V.vehicle(o, 0.30, -0.165, 0xF1EEE4, "ambulanceB", boxy=True, lamp_hex=0x2A62C8, stripe_hex=0xB0281C)
    lawn(o, -0.560, -0.170, 0.34, 0.14)
    for x, y, k, seed in ((-0.67, -0.170, 1.0, 3492), (-0.50, -0.175, 0.95, 3493)):
        V.shade_tree(o, x, y, k=k, seed=seed)
    B.bench(o, -0.36, -0.110, w=0.12, z=0.035)
    return o


# ---------------------------------------------------------------- install

def install(render, samples, animals, ground, farm, business, village):
    global R, S, A, G, F, B, V
    R, S, A, G, F, B, V = render, samples, animals, ground, farm, business, village
    scale = R.BUILDING_SCALE * R.VILLAGE_SCALE
    return {
        "village_solar_w": lambda: solar_acre("w"), "village_solar_m": lambda: solar_acre("m"), "village_solar_e": lambda: solar_acre("e"), "village_solar_site": lambda: solar_acre("site"),
        "village_college": lambda: R.group(city_college(), scale=scale), "village_hospital": lambda: R.group(city_hospital(), scale=scale),
        "village_college_site": lambda: R.group(going_up(3485, 0xE4D3A4, 0.13, ((-0.42, 0.52, 0.18, 0.165), (0.14, 0.50, 0.18, 0.165), (0.590, 0.25, 0.28, 0.080))), scale=scale),
        "village_hospital_site": lambda: R.group(going_up(3495, 0xDDE3DC, 0.15, ((-0.46, 0.46, 0.20, 0.160), (0.035, 0.44, 0.20, 0.160), (0.545, 0.34, 0.28, 0.100))), scale=scale),
    }
