"""
US-280 (spec 032 §3.12): the village and town, realistic: the shops and public buildings, the four farmstead house views, the pond and
the hand pump, the school, clinic and doctor's quarters (finished and being built), the civic buildings, the utilities and the eleven
empty plots.

Built at the old models' places and measures (render.py), so every picture keeps its size and anchor (AC-1). Models are written
unscaled and facing -y; `install` gives each the old picture's scale and facing. The only smoke is the diesel generator's: the game
counts it from the day it is built until the grid comes (spec 025 §3.1). Used by render_real.py.
"""
import math
import random

from mathutils import Matrix, Vector

R = S = A = G = F = B = None


# ---------------------------------------------------------------- materials and small parts

def box(name, size, loc, m, **kw):
    return B.box(name, size, loc, m, **kw)


def cyl(name, r1, r2, depth, loc, m, segs=20, **kw):
    return B.cyl(name, r1, r2, depth, loc, m, segs=segs, **kw)


def ball(name, r, loc, m, scale=(1, 1, 1), segs=16, rings=10):
    return B.ball(name, r, loc, m, scale=scale, segs=segs, rings=rings)


def lime(hexv):
    return B.lime("village%x" % hexv, hexv)


def paint(hexv):
    return B.paint("village%x" % hexv, hexv)


def slab_m():
    return B.mat("roofSlabVillage", 0xBCAE92, rough=0.98, grain=0.22, scale=70.0)


def stone_m(hexv=0xABA293):
    return B.mat("villageStone%x" % hexv, hexv, rough=0.95, grain=0.3, scale=160.0)


def mud_m(hexv=0xB48860):
    return B.mat("villageMud%x" % hexv, hexv, rough=1.0, grain=0.3, scale=60.0)


def tank_m():
    return B.mat("blackTank", 0x232426, rough=0.55, grain=0.08, scale=120.0)


def rod(name, p0, p1, r, m, segs=10):
    return F.rod(name, p0, p1, r, m, segs=segs)


def bricks(o, rnd, runs, z0, z1, thick=0.018, ragged=False, name="walls"):
    """Brick walls along the given (x0, y0, x1, y1) runs."""
    b = R.Batch(name)
    for x0, y0, x1, y1 in runs:
        F.brick_wall(b, rnd, x0, y0, x1, y1, z0, z1, thick=thick, ragged=ragged)
    o += b.objects()


def door(o, x, y, z0, w, h, hexv, name="door"):
    """A two-leaf plank door in a wooden frame, facing -y."""
    o.append(box(name + "Dark", (w + 0.004, 0.006, h), (x, y - 0.001, z0 + h / 2), B.soot()))
    for dx in (-w / 2 - 0.003, w / 2 + 0.003):
        o.append(box(name + "Jamb", (0.007, 0.013, h + 0.004), (x + dx, y - 0.003, z0 + h / 2), F.wood(0)))
    o.append(box(name + "Lintel", (w + 0.02, 0.015, 0.009), (x, y - 0.004, z0 + h + 0.0045), F.wood(0)))
    m = paint(hexv)
    for s in (-1, 1):
        cx = x + s * w / 4
        o.append(box(name + "Leaf", (w / 2 - 0.002, 0.006, h - 0.004), (cx, y - 0.006, z0 + h / 2), m, bevel=0.0007))
        for dz in (0.24, 0.74):
            o.append(box(name + "Batten", (w / 2 - 0.007, 0.0035, 0.005), (cx, y - 0.0098, z0 + h * dz), m))
        o.append(ball(name + "Knob", 0.0027, (x + s * 0.006, y - 0.0115, z0 + h * 0.48), B.brass(), segs=8, rings=6))


def window(o, x, y, z, w, h, shutter_hex=None, name="win"):
    """A barred window facing -y, its two shutters folded back when painted."""
    B.barred_window(o, x, y, z, w, h)
    if shutter_hex is not None:
        for s in (-1, 1):
            o.append(box(name + "Shutter", (w * 0.42, 0.005, h + 0.004), (x + s * (w * 0.5 + w * 0.25 + 0.006), y - 0.004, z), paint(shutter_hex), bevel=0.0006))
    o.append(box(name + "Sill", (w + 0.022, 0.018, 0.006), (x, y - 0.006, z - h / 2 - 0.008), stone_m()))


def flat_roof(o, w, d, z, cy, m, lip_m=None, lip=0.022, over=0.012, t=0.012, name="roof"):
    """A concrete slab with a low parapet round it (four walls, so no two tops lie in one plane)."""
    o.append(box(name + "Slab", (w + over * 2, d + over * 2, t), (0, cy, z + t / 2), slab_m(), bevel=0.002))
    if lip:
        lip_m = lip_m or m
        W, D, top = w + over * 2 - 0.004, d + over * 2 - 0.004, z + t + lip / 2 - 0.001
        for s in (-1, 1):
            o.append(box(name + "LipX", (W, 0.012, lip), (0, cy + s * (D / 2 - 0.006), top), lip_m))
            o.append(box(name + "LipY", (0.012, D - 0.0244, lip - 0.0016), (s * (W / 2 - 0.0062), cy, top - 0.0008), lip_m))
            o.append(box(name + "Coping", (W + 0.006, 0.016, 0.004), (0, cy + s * (D / 2 - 0.006), top + lip / 2 + 0.001), stone_m(0xC2BAA6)))


def water_tank(o, x, y, z, r=0.032, h=0.05):
    o.append(cyl("tank", r, r, h, (x, y, z + h / 2), tank_m(), segs=28))
    for k in (0.25, 0.55, 0.85):
        o.append(cyl("tankRib", r * 1.05, r * 1.05, 0.004, (x, y, z + h * k), tank_m(), segs=28))
    o.append(ball("tankDome", r * 0.97, (x, y, z + h), tank_m(), scale=(1, 1, 0.3), segs=24, rings=10))
    o.append(cyl("tankCap", r * 0.32, r * 0.32, 0.008, (x, y, z + h + r * 0.3), tank_m(), segs=16))
    o.append(rod("tankPipe", (x + r, y, z + 0.006), (x + r + 0.012, y, z - 0.03), 0.0028, F.iron(), segs=8))


def flag_cloth(o, x, y, z, w=0.062, h=0.045, bands=(0xE88428, 0xE9E6DA, 0x1E7A22), along="y", name="flag"):
    """A cloth flag flying from a pole at (x, y), its top at z."""
    n = len(bands)
    for i, hexv in enumerate(bands):
        z1, z0 = z - h * i / n, z - h * (i + 1) / n
        end = (x, y + w, 0) if along == "y" else (x + w, y, 0)
        o.append(B.sheet(name + str(i), (x, y, z1), (end[0], end[1], z1 - 0.006), (end[0], end[1], z0 - 0.006), (x, y, z0),
                         B.cloth("flagCloth%x" % hexv, hexv), sag=0.0, ripple=0.0032, nx=18, ny=2, folds=2))


def shade_tree(o, x, y, k=1.0, seed=11):
    """A young neem in a yard: a trunk, two limbs and a crown of leaves."""
    bark = B.mat("neemBarkVillage", 0x6E4E34, rough=0.97, grain=0.35, scale=140.0)
    o.append(cyl("trunk", 0.012 * k, 0.0085 * k, 0.11 * k, (x, y, 0.055 * k), bark, segs=14))
    for dx, dy, dz in ((0.03, 0.01, 0.165), (-0.028, -0.012, 0.172)):
        o.append(rod("limb", (x, y, 0.095 * k), (x + dx * k, y + dy * k, dz * k), 0.0048 * k, bark, segs=8))
    for i, (dx, dy, dz, rx, rz) in enumerate(((0.0, 0.0, 0.185, 0.062, 0.042), (0.036, 0.012, 0.165, 0.042, 0.03), (-0.036, -0.014, 0.168, 0.042, 0.03))):
        o += F.leaves("neem%d_%d" % (seed, i), x + dx * k, y + dy * k, dz * k, rx * k, rz * k, (0x3F7A28, 0x57923A, 0x2E5E20), 260, 0.02, 0.0085, seed + i)


def grass_tufts(o, rnd, spots, blades=14, h=0.03, name="tufts"):
    b = R.Batch(name)
    ms = F.mats("villageTuft", 0x5E8A2E, 0x77A23C, 0x4C7424, rough=0.95, scale=200.0)
    for x, y in spots:
        for _ in range(blades):
            a, lean = rnd.uniform(0, math.tau), rnd.uniform(0.15, 0.6)
            hh = h * rnd.uniform(0.6, 1.15)
            p = Vector((x + rnd.uniform(-0.012, 0.012), y + rnd.uniform(-0.012, 0.012), 0.001))
            F.stick(b, ms[rnd.randrange(3)], p, p + Vector((math.cos(a) * lean * hh, math.sin(a) * lean * hh, hh)), 0.0018, 0.0002, segs=3)
    o += b.objects()


def pots(o, spots):
    for i, (x, y, z, r) in enumerate(spots):
        o += F.pot("pot%d_%d" % (i, int((x + 1) * 100)), x, y, z, r)


# ---------------------------------------------------------------- the houses

def back_windows(o, w, d, z, cy=0.0):
    """A window on the back and each side wall, so a house turned away from the camera still reads as a home."""
    B.side_windows(o, w, d, cy, z)


def model_house(variant):
    """A village house: 0 a small mud house with a terracotta tile roof, 1 lime-washed with a flat roof, parapet and water tank,
    2 a bigger two-storey house with a stair up its side; each on a plinth with a beaten-earth yard before the door."""
    rnd = random.Random(2800 + variant)
    o = []
    if variant == 2:
        w, d = 0.40, 0.28
        B.yard(o, rnd, 0.40, 0.14, -0.21)
        o.append(box("plinth", (w + 0.04, d + 0.04, 0.04), (0, 0, 0.02), F.concrete(1), bevel=0.004))
        wall = lime(0xE6D6B6)
        o.append(box("ground", (w, d, 0.15), (0, 0, 0.115), wall))
        o.append(box("dado", (w + 0.004, d + 0.004, 0.03), (0, 0, 0.055), lime(0xA8603C)))
        o.append(box("band", (w + 0.012, d + 0.012, 0.016), (0, 0, 0.192), paint(0xB97E34)))
        o.append(box("upper", (w * 0.62, d - 0.006, 0.118), (-w * 0.19, 0, 0.275), wall))
        flat_roof(o, w, d, 0.198, 0, wall, lip=0.0, over=0.006, name="deck")
        for s in (-1, 1):   # the terrace's rail on the open side
            o.append(box("terraceLip", (w * 0.38, 0.012, 0.024), (w * 0.31, s * (d / 2 - 0.004), 0.221), wall))
        o.append(box("terraceEnd", (0.012, d - 0.021, 0.0232), (w / 2 - 0.004, 0, 0.2206), wall))
        top = []
        flat_roof(top, w * 0.62, d - 0.006, 0.334, 0, wall, lip=0.016, over=0.006, name="top")
        o += F.moved(top, -w * 0.19, 0, 0)
        door(o, 0.08, -d / 2, 0.04, 0.062, 0.105, 0x6A3A78)
        window(o, -0.09, -d / 2, 0.13, 0.05, 0.045, shutter_hex=0x3C6A72)
        window(o, -0.09, -d / 2 + 0.003, 0.28, 0.05, 0.045, shutter_hex=0x3C6A72, name="up")
        for i in range(5):
            o.append(box("stair%d" % i, (0.05, 0.034, 0.04 + i * 0.038), (w / 2 + 0.031, d / 2 - 0.04 - i * 0.035, (0.04 + i * 0.038) / 2), F.concrete(2), bevel=0.0016))
        back_windows(o, w, d, 0.13)
        water_tank(o, -0.16, 0.06, 0.346, r=0.03, h=0.044)
        pots(o, ((-0.17, -0.185, 0.004, 0.019), (-0.13, -0.19, 0.004, 0.014)))
        return o
    w, d = (0.32, 0.24) if variant == 0 else (0.36, 0.26)
    B.yard(o, rnd, w, 0.12, -d / 2 - 0.07)
    if variant == 0:
        B.tiled_house(o, rnd, w, d, 0.16, 0.0, mud_m(0xB78A5E), 0x7C4E30)
    else:
        wall = lime(0xE9DEC2)
        o.append(box("plinth", (w + 0.05, d + 0.05, 0.04), (0, 0, 0.02), F.concrete(1), bevel=0.004))
        o.append(box("walls", (w, d, 0.18), (0, 0, 0.13), wall))
        o.append(box("dado", (w + 0.004, d + 0.004, 0.03), (0, 0, 0.055), lime(0x4C7E8C)))
        flat_roof(o, w, d, 0.22, 0, wall, lip=0.024)
        water_tank(o, 0.1, 0.05, 0.232)
        o.append(rod("aerial", (-0.12, 0.07, 0.23), (-0.12, 0.07, 0.30), 0.0016, F.iron(), segs=6))
    door(o, 0.06, -d / 2, 0.035 if variant == 0 else 0.04, 0.062, 0.10, (0x2F6A78, 0x8C3E3E)[variant])
    window(o, -0.08, -d / 2, 0.13, 0.048, 0.044, shutter_hex=(0x7A4A2A, 0x3F6E4A)[variant])
    back_windows(o, w, d, 0.13)
    if variant == 0:
        pots(o, ((-0.13, -d / 2 - 0.05, 0.004, 0.018), (-0.095, -d / 2 - 0.062, 0.004, 0.013)))
        o += F.charpai(0.09, -d / 2 - 0.085, along=0.085, across=0.042)
    else:
        pots(o, ((0.135, -d / 2 - 0.05, 0.004, 0.017),))
        B.bench(o, -0.09, -d / 2 - 0.06, w=0.09)
    return o


# ---------------------------------------------------------------- the village's shops, tea stall, temple, hall and dairy

def shop(o, rnd, wall_hex, board_hex, stripe_hex, awn_a, awn_b, emblem):
    """A one-room village shop: lime walls round an open front with shelves inside, a rolled shutter, a flat roof, a painted board and
    a striped awning on two poles."""
    w, d, h, z0 = 0.34, 0.24, 0.17, 0.04
    wall = lime(wall_hex)
    o.append(box("plinth", (0.40, 0.30, z0), (0, 0, z0 / 2), F.concrete(1), bevel=0.004))
    o.append(box("back", (w, 0.02, h), (0, d / 2 - 0.01, z0 + h / 2), wall))
    for s in (-1, 1):
        o.append(box("side", (0.0202, d - 0.002, h - 0.001), (s * (w / 2 - 0.0098), 0, z0 + h / 2), wall))
        o.append(box("pier", (0.045, 0.022, h - 0.002), (s * (w / 2 - 0.023), -d / 2 + 0.0105, z0 + h / 2), wall))
    o.append(box("lintel", (w + 0.002, 0.026, 0.04), (0, -d / 2 + 0.012, z0 + h - 0.019), wall))
    o.append(box("floor", (w - 0.042, d - 0.03, 0.005), (0, 0.006, z0 + 0.003), F.concrete(0)))
    o.append(box("inner", (w - 0.045, 0.006, h - 0.03), (0, d / 2 - 0.023, z0 + (h - 0.03) / 2), lime(0x7A6248)))
    for z in (z0 + 0.052, z0 + 0.092):
        o.append(box("shelf", (w - 0.06, 0.05, 0.006), (0, d / 2 - 0.05, z), F.wood(2)))
    o.append(box("counter", (0.17, 0.042, 0.05), (-0.015, -d / 2 + 0.032, z0 + 0.025), F.wood(1), bevel=0.002))
    o.append(box("counterTop", (0.182, 0.052, 0.006), (-0.015, -d / 2 + 0.032, z0 + 0.053), F.wood(2), bevel=0.001))
    B.shutter(o, w - 0.092, -d / 2 + 0.005, z0 + h - 0.044)
    flat_roof(o, w, d, z0 + h, 0, wall, lip=0.016, over=0.012)
    B.side_windows(o, w, d, 0.0, 0.14)
    B.signboard(o, 0, -d / 2 - 0.012, z0 + h + 0.008, 0.28, 0.048, board_hex, stripe_hex, emblem)
    B.awning(o, -0.155, 0.155, -d / 2 - 0.004, z0 + 0.132, 0.085, 0.04, B.cloth("shopAwnA%x" % awn_a, awn_a), B.cloth("shopAwnB%x" % awn_b, awn_b))
    for x in (-0.15, 0.15):
        o.append(rod("pole", (x, -d / 2 - 0.085, 0.0), (x, -d / 2 - 0.085, z0 + 0.095), 0.0045, F.bamboo(), segs=10))
    return w, d, z0


def jars_on_shelves(o, fills, y, zs):
    for k, z in enumerate(zs):
        for i, fill in enumerate(fills[k % len(fills)]):
            B.glass_jar(o, -0.11 + i * 0.045, y, z, 0.012, 0.024, fill=fill)


def model_grocery():
    rnd = random.Random(2811)
    o = []
    w, d, z0 = shop(o, rnd, 0xC9A674, 0xE3AE2E, 0x2C6AA6, 0x2C6AA6, 0xE6DCC0, "sack")
    jars_on_shelves(o, ((0xB9772E, 0xE3C26A, 0xA63A28, 0x8A6A3A, 0xD9D0B4, 0x7C4A22), (0x4E7A30, 0xB9482C, 0xE9E2D0, 0xC9921F, 0x6A3A28, 0xD8B455)), d / 2 - 0.05, (z0 + 0.055, z0 + 0.095))
    for i, (x, hexv) in enumerate(((-0.12, 0xC9A55A), (-0.062, 0xB4552C), (-0.004, 0xD9CBA0))):
        B.open_sack(o, x, -0.165, 0.0, 0.027, 0.052, hexv, 2811 + i)
    B.crate(o, 0.085, -0.17, 0.0, 0.07, 0.048, 0.035)
    B.veg_heaps(o, 0.085, -0.17, 0.033, 0.066, 0.044, 2815)
    return o


def model_chemist():
    rnd = random.Random(2812)
    o = []
    w, d, z0 = shop(o, rnd, 0xE9E2CC, 0xE9E8DE, 0x2F8A4E, 0x2F8A4E, 0xE9E2CC, "none")
    green = paint(0x1F7A42)
    y = -d / 2 - 0.012 - 0.0085
    o.append(box("crossV", (0.012, 0.004, 0.038), (-0.095, y, z0 + 0.178), green))
    o.append(box("crossH", (0.038, 0.0042, 0.012), (-0.095, y - 0.0001, z0 + 0.178), green))
    for k, z in enumerate((z0 + 0.055, z0 + 0.095)):
        for i in range(11):
            m = paint((0xE9E6DA, 0x8A4A22, 0x2C6AA6, 0xB9382C, 0x2F8A4E)[(i * 3 + k) % 5])
            o.append(cyl("bottle", 0.008, 0.008, 0.026, (-0.13 + i * 0.026, d / 2 - 0.05, z + 0.016), m, segs=14))
            o.append(cyl("cap", 0.0045, 0.0045, 0.006, (-0.13 + i * 0.026, d / 2 - 0.05, z + 0.032), B.alu(), segs=12))
    o.append(box("glassCase", (0.15, 0.03, 0.026), (-0.015, -d / 2 + 0.03, z0 + 0.07), B.glass(), bevel=0.001))
    for i in range(5):
        o.append(box("carton", (0.02, 0.018, 0.014), (-0.07 + i * 0.028, -d / 2 + 0.03, z0 + 0.063), paint((0xE9E6DA, 0x2C6AA6, 0xC9921F)[i % 3])))
    B.bench(o, 0.075, -0.175, w=0.085)
    return o


def model_dealer():
    rnd = random.Random(2813)
    o = []
    shop(o, rnd, 0xD9C694, 0x2F7A44, 0xD9A93C, 0xC9971F, 0x8A6A28, "none")
    leaf_y = -0.12 - 0.012 - 0.009
    o += F.leaves("signSprig", -0.095, leaf_y, 0.214, 0.014, 0.012, (0xB9D66A, 0xD6E68A), 26, 0.018, 0.008, 2813)
    white, green = B.mat("fertBag", 0xD9D4C4, rough=0.7, grain=0.2, scale=300), B.mat("seedBagVillage", 0x587E30, rough=0.85, grain=0.25, scale=300)
    for i in range(4):
        o.append(box("stack", (0.112, 0.066, 0.025), (-0.19, -0.085 + (i % 2) * 0.006, 0.054 + i * 0.026), white if i % 2 == 0 else green, bevel=0.008, rot_z=(i % 3 - 1) * 0.08))
    for i, hexv in enumerate((0xB9A06A, 0xC9B488)):
        o += F.sack("dealerSack%d" % i, -0.08 + i * 0.062, -0.175, 0.018, angle=0.25 * i, hexv=hexv)
    for i in range(3):   # drums of spray
        x = 0.07 + i * 0.036
        o.append(cyl("sprayCan", 0.014, 0.014, 0.038, (x, -0.172, 0.019), paint((0x2C6AA6, 0xB9382C, 0xC9971F)[i]), segs=20))
        o.append(cyl("sprayCap", 0.006, 0.006, 0.008, (x, -0.172, 0.042), tank_m(), segs=12))
    return o


def model_tea_stall():
    """The village's tea stall: a thatched lean-to over a mud counter with its clay stove, kettle and glasses, a jar of biscuits, a bench."""
    rnd = random.Random(2814)
    o = []
    B.yard(o, rnd, 0.28, 0.20, -0.03)
    o.append(box("counter", (0.22, 0.08, 0.07), (0, -0.045, 0.035), mud_m(0xA87A52), bevel=0.006))
    o.append(box("counterTop", (0.232, 0.092, 0.008), (0, -0.045, 0.074), F.wood(2), bevel=0.0015))
    o.append(cyl("chulha", 0.03, 0.034, 0.032, (0.064, -0.045, 0.094), F.clay(), segs=24))
    o.append(box("chulhaMouth", (0.022, 0.004, 0.017), (0.064, -0.079, 0.091), B.soot()))
    B.kettle(o, 0.064, -0.045, 0.11, r=0.019)
    B.patila(o, -0.002, -0.036, 0.078, 0.02, 0.022, liquid=0x8A4E24)
    for i in range(5):
        o.append(cyl("glassCup", 0.0056, 0.0048, 0.017, (-0.095 + i * 0.016, -0.07, 0.0865), B.glass(), segs=14))
        o.append(cyl("chai", 0.0047, 0.0042, 0.009, (-0.095 + i * 0.016, -0.07, 0.0828), B.mat("chaiInGlass", 0xA8642E, rough=0.2), segs=14))
    B.glass_jar(o, -0.078, -0.028, 0.078, 0.017, 0.036, fill=0xC08A3A)
    for x in (-0.12, 0.12):
        o.append(rod("post", (x, 0.09, 0.0), (x, 0.09, 0.2), 0.0075, F.bamboo(), segs=12))
        o.append(rod("front", (x, -0.012, 0.0), (x, -0.012, 0.172), 0.0065, F.bamboo(), segs=12))
    o.append(R.poly_mesh("thatchBed", [(-0.158, 0.108, 0.202), (0.158, 0.108, 0.202), (0.158, -0.026, 0.17), (-0.158, -0.026, 0.17)], [(0, 1, 2, 3)], F.old_thatch()[0], outline=False))
    b = R.Batch("thatch")
    F.thatch_slope(b, rnd, F.straws(), Vector((-0.162, -0.032, 0.17)), Vector((0.162, -0.032, 0.17)), Vector((0.162, 0.112, 0.208)), Vector((-0.162, 0.112, 0.208)), 7, 0.012, strand=0.0017)
    o += b.objects()
    o.append(rod("eavePole", (-0.162, -0.03, 0.17), (0.162, -0.03, 0.17), 0.004, F.bamboo(), segs=8))
    B.bench(o, 0.0, -0.14, w=0.20, z=0.052)
    return o


def model_temple():
    """The village temple: a whitewashed sanctum on a stone plinth with steps, a ribbed curving shikhara crowned by an amalaka and a
    brass kalash, a red door with a bell and a saffron flag."""
    rnd = random.Random(2815)
    o = []
    white, trim = lime(0xE6DFCB), lime(0xC9B48C)
    o.append(box("plinth", (0.30, 0.30, 0.036), (0, 0, 0.018), stone_m(), bevel=0.004))
    o.append(box("plinth2", (0.264, 0.264, 0.016), (0, 0, 0.044), stone_m(0xC2BAA6), bevel=0.003))
    for i in range(3):
        o.append(box("step%d" % i, (0.10, 0.024, 0.052 - i * 0.017), (0, -0.160 - i * 0.022, (0.052 - i * 0.017) / 2), stone_m(0x9C9486), bevel=0.002))
    o.append(box("sanctum", (0.18, 0.18, 0.14), (0, 0, 0.122), white))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(box("pilaster", (0.022, 0.022, 0.141), (sx * 0.086, sy * 0.086, 0.1224), trim, bevel=0.003))
    for z, w in ((0.060, 0.196), (0.190, 0.202), (0.202, 0.19)):
        o.append(box("moulding", (w, w, 0.009), (0, 0, z), trim, bevel=0.0025))
    door(o, 0, -0.091, 0.052, 0.052, 0.088, 0xA8241C)
    o.append(ball("bell", 0.012, (0, -0.112, 0.145), B.brass(), scale=(1, 1, 1.1)))
    o.append(rod("bellString", (0, -0.112, 0.155), (0, -0.098, 0.182), 0.0012, F.rope(), segs=5))
    z, r = 0.206, 0.094
    for i in range(10):
        rr = r * (1 - (i / 11.0) ** 1.8 * 0.72)
        o.append(cyl("tier%d" % i, rr, rr * 0.95, 0.0165, (0, 0, z + 0.008), white, segs=16, smooth=False, rot=Matrix.Rotation(math.radians(11.25 * (i % 2)), 3, "Z")))
        o.append(cyl("rib%d" % i, rr * 1.045, rr * 1.045, 0.0035, (0, 0, z + 0.0178), trim, segs=16, smooth=False, rot=Matrix.Rotation(math.radians(11.25 * (i % 2)), 3, "Z")))
        z += 0.0178
    o.append(ball("amalaka", 0.04, (0, 0, z + 0.009), trim, scale=(1, 1, 0.42), segs=24, rings=12))
    o.append(ball("kalash", 0.017, (0, 0, z + 0.034), B.brass()))
    o.append(cyl("kalashNeck", 0.006, 0.01, 0.012, (0, 0, z + 0.05), B.brass(), segs=16))
    o.append(ball("kalashTip", 0.006, (0, 0, z + 0.06), B.brass()))
    o.append(rod("flagpole", (0.026, 0, z), (0.026, 0, 0.505), 0.0028, F.bamboo(), segs=8))
    flag_cloth(o, 0.028, 0, 0.505, w=0.076, h=0.046, bands=(0xD8701C,), along="x")
    pots(o, ((-0.10, -0.175, 0.002, 0.013),))
    return o


def model_council_hall():
    """The council hall (panchayat bhavan): a lime-washed hall with a red dado behind a pillared veranda, steps, a board and the flag."""
    o = []
    wall, trim = lime(0xE8DCB8), lime(0xA8502E)
    o.append(box("plinth", (0.46, 0.34, 0.05), (0, 0, 0.025), stone_m(), bevel=0.004))
    o.append(box("walls", (0.40, 0.19, 0.17), (0, 0.005, 0.135), wall))
    o.append(box("dado", (0.404, 0.194, 0.032), (0, 0.005, 0.066), trim))
    door(o, 0, -0.09, 0.05, 0.062, 0.105, 0x2F5E4A)
    for x in (-0.122, 0.122):
        window(o, x, -0.09, 0.133, 0.05, 0.05, shutter_hex=0x2F5E4A, name="w%d" % (x > 0))
    flat_roof(o, 0.42, 0.28, 0.22, -0.03, wall, lip=0.022, over=0.012)
    o.append(box("veranEdge", (0.446, 0.008, 0.013), (0, -0.1845, 0.2255), trim))
    for x in (-0.185, -0.07, 0.07, 0.185):
        o.append(box("pillarBase", (0.036, 0.036, 0.016), (x, -0.145, 0.058), trim, bevel=0.002))
        o.append(cyl("pillar", 0.0135, 0.012, 0.16, (x, -0.145, 0.14), wall, segs=18))
        o.append(box("capital", (0.034, 0.034, 0.012), (x, -0.145, 0.2145), trim, bevel=0.002))
    for i, (w, y, z) in enumerate(((0.16, -0.185, 0.034), (0.14, -0.207, 0.017))):
        o.append(box("steps%d" % i, (w, 0.025, z), (0, y, z / 2), stone_m(0x9C9486), bevel=0.002))
    B.signboard(o, 0, -0.186, 0.249, 0.17, 0.036, 0x2F5D3A, 0xE3AE2E, "book")
    o.append(rod("pole", (0.18, 0.06, 0.23), (0.18, 0.06, 0.41), 0.0035, B.steel(), segs=10))
    o.append(ball("poleTop", 0.006, (0.18, 0.06, 0.413), B.brass()))
    flag_cloth(o, 0.1835, 0.06, 0.405, w=0.074, h=0.048, along="x")
    pots(o, ((-0.2, -0.19, 0.0, 0.018), (0.2, -0.19, 0.0, 0.018)))
    return o


def model_dairy():
    """The village dairy co-op (ADR 0061): a lime-washed collection centre with a blue band and a painted milk can, the platform where
    farmers pour, their cans, a steel bulk cooler and a weighing scale."""
    rnd = random.Random(2817)
    o = []
    B.yard(o, rnd, 0.46, 0.16, -0.24)
    o.append(box("plinth", (0.44, 0.32, 0.05), (0, 0, 0.025), stone_m(), bevel=0.004))
    wall = lime(0xE9E2CC)
    o.append(box("walls", (0.38, 0.24, 0.17), (0, 0, 0.135), wall))
    o.append(box("band", (0.385, 0.245, 0.03), (0, 0, 0.17), paint(0x23589A)))
    flat_roof(o, 0.38, 0.26, 0.22, -0.01, wall, lip=0.016, over=0.018)
    door(o, -0.1, -0.12, 0.05, 0.066, 0.106, 0x23589A)
    o.append(box("hatchDark", (0.11, 0.008, 0.062), (0.065, -0.1205, 0.13), B.soot()))
    for z in (0.096, 0.165):
        o.append(box("hatchRail", (0.124, 0.014, 0.007), (0.065, -0.123, z), F.wood(0)))
    o.append(box("counter", (0.14, 0.05, 0.012), (0.065, -0.147, 0.096), F.concrete(2), bevel=0.002))
    B.signboard(o, 0.0, -0.152, 0.232, 0.19, 0.046, 0xE9E8DE, 0x23589A, "can")
    for i, (x, y) in enumerate(((0.12, -0.20), (0.162, -0.172), (0.2, -0.207))):
        B.milk_can(o, x, y, 0.0, r=0.018)
    o.append(cyl("cooler", 0.055, 0.055, 0.11, (0.272, 0.06, 0.125), B.steel(), segs=36, rot=B.lie("x")))
    for x in (0.227, 0.317):
        o.append(box("coolerLeg", (0.01, 0.07, 0.07), (x, 0.06, 0.035), B.alu()))
    o.append(box("scale", (0.044, 0.044, 0.022), (-0.2, -0.185, 0.011), F.iron(), bevel=0.002))
    o.append(box("scalePlate", (0.054, 0.054, 0.005), (-0.2, -0.185, 0.025), B.steel(), bevel=0.001))
    B.side_windows(o, 0.38, 0.24, 0.0, 0.13)
    return o


# ---------------------------------------------------------------- the pond and the hand pump

def disc(name, r, z0, z1, m, rnd, n=72, wobble=0.016, sx=1.0, sy=1.0):
    """A flat round patch with a ragged edge."""
    ph = [rnd.uniform(0, math.tau) for _ in range(3)]
    pts = []
    for i in range(n):
        a = i * math.tau / n
        rr = r + wobble * (math.sin(a * 3 + ph[0]) * 0.55 + math.sin(a * 5 + ph[1]) * 0.3 + math.sin(a * 11 + ph[2]) * 0.2)
        pts.append((math.cos(a) * rr * sx, math.sin(a) * rr * sy))
    verts = [(x, y, z1) for x, y in pts] + [(x, y, z0) for x, y in pts]
    faces = [tuple(range(n))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
    return R.poly_mesh(name, verts, faces, m, outline=False)


def model_pond():
    """The village pond across most of its acre: still water in a trodden, grassy bank, ghat steps on the temple's side (-x), lotus
    pads and two flowers, reeds along the far side."""
    rnd = random.Random(2818)
    o = [disc("bank", 0.428, 0.0, 0.010, mud_m(0x8E7A50), rnd, wobble=0.012),
         disc("wetEdge", 0.398, 0.0098, 0.0112, B.mat("wetMud", 0x5E5236, rough=0.5, grain=0.25, scale=90), rnd, wobble=0.01),
         disc("water", 0.378, 0.0110, 0.0124, F.water("villagePond", 0x35605A), rnd, wobble=0.009)]
    for i in range(4):
        o.append(box("ghat%d" % i, (0.034, 0.23 - i * 0.012, 0.03 - i * 0.0055), (-0.416 + i * 0.033, 0.0, (0.03 - i * 0.0055) / 2), stone_m((0xABA293, 0x9C9486)[i % 2]), bevel=0.002))
    pad = B.mat("lotusPad", 0x3E7A34, rough=0.45, grain=0.2, scale=160)
    for i, (x, y, r) in enumerate(((0.12, 0.08, 0.036), (0.165, 0.045, 0.024), (0.085, 0.125, 0.022), (-0.1, -0.15, 0.034), (-0.135, -0.11, 0.022),
                                   (0.2, -0.12, 0.032), (0.17, -0.165, 0.02), (-0.02, 0.2, 0.03), (0.02, 0.235, 0.019))):
        o.append(cyl("pad%d" % i, r, r, 0.0016, (x, y, 0.0136 + i * 0.00012), pad, segs=22))
    for i, (x, y) in enumerate(((0.128, 0.072), (0.194, -0.116))):
        o += F.leaves("lotusBloom%d" % i, x, y, 0.026, 0.013, 0.007, (0xD9789A, 0xE6A0B8, 0xC25A80), 46, 0.017, 0.008, 2820 + i)
        o.append(ball("lotusHeart%d" % i, 0.004, (x, y, 0.031), paint(0xD9A81F)))
    grass_tufts(o, rnd, [(math.cos(a) * 0.405, math.sin(a) * 0.405) for a in [rnd.uniform(-1.3, 2.2) for _ in range(46)]], blades=13, h=0.034, name="reeds")
    grass_tufts(o, rnd, [(math.cos(a) * 0.418, math.sin(a) * 0.418) for a in [rnd.uniform(2.6, 4.6) for _ in range(12)]], blades=9, h=0.018, name="bankGrass")
    b = R.Batch("bankStones")
    ms = F.mats("pondStone", 0x9C9486, 0x8A8276, 0xABA293, rough=0.95, scale=160)
    for _ in range(60):
        a = rnd.uniform(0, math.tau)
        rr = rnd.uniform(0.385, 0.42)
        b.sphere(rnd.choice(ms), rnd.uniform(0.004, 0.012), Matrix.Translation((math.cos(a) * rr, math.sin(a) * rr, 0.012)), scale=(1.3, 1.0, 0.55), segs=8, rings=5)
    o += b.objects()
    return o


def model_handpump():
    """A green India Mark II hand pump on its cement platform, with a drain and a steel pot waiting."""
    green = B.mat("pumpGreen", 0x2F6E48, rough=0.45, grain=0.22, scale=90, metal=0.4)
    o = [cyl("base", 0.06, 0.06, 0.012, (0, 0, 0.006), F.concrete(0), segs=32),
         box("drain", (0.03, 0.085, 0.006), (0, -0.092, 0.003), F.concrete(1), bevel=0.001),
         cyl("plate", 0.027, 0.027, 0.008, (0, 0, 0.016), green, segs=20),
         cyl("body", 0.0125, 0.0125, 0.09, (0, 0, 0.062), green, segs=18),
         cyl("head", 0.0185, 0.0185, 0.032, (0, 0, 0.118), green, segs=18),
         cyl("headCap", 0.021, 0.021, 0.006, (0, 0, 0.137), green, segs=18),
         rod("spout", (0, -0.012, 0.104), (0, -0.048, 0.094), 0.0062, green, segs=12),
         rod("spoutLip", (0, -0.048, 0.094), (0, -0.05, 0.082), 0.0058, green, segs=12),
         rod("handle", (0, 0.005, 0.128), (0, 0.07, 0.122), 0.0042, F.iron(), segs=10),
         ball("grip", 0.0068, (0, 0.07, 0.122), F.iron())]
    B.patila(o, 0.0, -0.062, 0.012, 0.016, 0.022, liquid=0x5C8490)
    return o


# ---------------------------------------------------------------- plots: walls, gates and boards

def boundary(o, rnd, h, plastered=True, wall_hex=0xD9CEAE):
    """The village plot's low wall: the back and the far side whole, the street side (+x) with its gate gap, the front lower."""
    runs = (("back", -0.29, 0.28, 0.29, 0.28, h), ("far", -0.28, -0.268, -0.28, 0.2665, h - 0.001),
            ("front", -0.2665, -0.27, 0.2665, -0.27, h - 0.01), ("street", 0.28, -0.08, 0.28, 0.2665, h - 0.0008),
            ("streetFront", 0.28, -0.268, 0.28, -0.19, h - 0.0016))
    if not plastered:
        for name, x0, y0, x1, y1, hh in runs:
            bricks(o, rnd, ((x0, y0, x1, y1),), 0.0, hh, thick=0.022, name="plot" + name)
        return
    wall = lime(wall_hex)
    for name, x0, y0, x1, y1, hh in runs:
        sx, sy = abs(x1 - x0) or 0.022, abs(y1 - y0) or 0.022
        c = ((x0 + x1) / 2, (y0 + y1) / 2)
        o.append(box("wall" + name, (sx, sy, hh), (c[0], c[1], hh / 2), wall))
        o.append(box("coping" + name, (sx + 0.003, sy + 0.003, 0.006), (c[0], c[1], hh + 0.0026), F.brick_mats()[1], bevel=0.0012))


def gate_posts(o, h, hex_=0xE6D6B0):
    for i, y in enumerate((-0.08, -0.19)):
        o.append(box("gatePost%d" % i, (0.032, 0.032, h), (0.28, y, h / 2), lime(hex_), bevel=0.002))
        o.append(box("gateCap%d" % i, (0.038, 0.038, 0.008), (0.28, y, h + 0.004), F.brick_mats()[0], bevel=0.0015))


def ground(o, rnd, w, d, cy):
    B.yard(o, rnd, w, d, cy)


def glyph_board(o, glyph):
    """The empty plot: its low brick wall with the gate gap, a few stones and grass, and a painted board on a post showing what will stand here."""
    rnd = random.Random(2830)
    runs = ((-0.30, 0.30, 0.30, 0.30, 0.04), (-0.30, -0.30, 0.30, -0.30, 0.0392), (-0.30, -0.2875, -0.30, 0.2875, 0.0384), (0.30, 0.0, 0.30, 0.2875, 0.0396))
    for i, (x0, y0, x1, y1, hh) in enumerate(runs):
        bricks(o, rnd, ((x0, y0, x1, y1),), 0.0, hh, thick=0.03, name="plot%d" % i)
    o.append(rod("post", (0.22, -0.222, 0.0), (0.22, -0.222, 0.165), 0.0072, F.wood(0), segs=12))
    o.append(box("boardFrame", (0.13, 0.008, 0.096), (0.22, -0.229, 0.17), F.wood(1), bevel=0.001))
    o.append(box("board", (0.118, 0.008, 0.084), (0.22, -0.2325, 0.17), paint(0xE6D2A0), bevel=0.0008))
    glyph(o)
    grass_tufts(o, rnd, ((-0.22, -0.2), (-0.12, 0.2), (0.12, 0.22), (-0.2, 0.02), (0.18, -0.1)), blades=9, h=0.022)
    heap = R.Batch("plotRubble")
    F.brick_stack(heap, rnd, -0.17, 0.17, 2, 2, angle=0.4)
    o += heap.objects()
    return o


def gbox(o, name, size, x, z, hexv, rot=None):
    """A part of a board's picture, standing proud of the board."""
    kw = {} if rot is None else {"rot": rot}
    o.append(box(name, size, (x, -0.2385, z), paint(hexv), **kw))


def gdisc(o, name, r, x, z, hexv, depth=0.007):
    o.append(cyl(name, r, r, depth, (x, -0.239, z), paint(hexv), segs=20, rot=B.lie("y")))


def glyph_school(o):
    for sx in (-1, 1):
        gbox(o, "page%d" % sx, (0.038, 0.006, 0.03), 0.22 + sx * 0.02, 0.168, 0xF4F0E2, rot=Matrix.Rotation(sx * -0.2, 3, "Y"))
    gbox(o, "spine", (0.004, 0.008, 0.034), 0.22, 0.166, 0x2F5D3A)
    gdisc(o, "lamp", 0.008, 0.22, 0.2, 0xD9981F)


def glyph_cross(o):
    gbox(o, "crossA", (0.058, 0.006, 0.019), 0.22, 0.17, 0xB0281C)
    gbox(o, "crossB", (0.019, 0.0064, 0.058), 0.22, 0.17, 0xB0281C)


def glyph_house(o):
    gbox(o, "walls", (0.05, 0.006, 0.03), 0.22, 0.158, 0xC98A4A)
    gbox(o, "roofL", (0.04, 0.0064, 0.01), 0.205, 0.183, 0x9A3A22, rot=Matrix.Rotation(-0.55, 3, "Y"))
    gbox(o, "roofR", (0.04, 0.0068, 0.01), 0.235, 0.183, 0x9A3A22, rot=Matrix.Rotation(0.55, 3, "Y"))
    gbox(o, "doorG", (0.012, 0.0075, 0.019), 0.22, 0.153, 0x3A2416)


def glyph_lamp(o):
    gdisc(o, "lampGlyph", 0.019, 0.22, 0.168, 0xD9981F)
    gbox(o, "lampCap", (0.042, 0.006, 0.008), 0.22, 0.192, 0x4A2E18)
    gbox(o, "lampFoot", (0.022, 0.006, 0.008), 0.22, 0.146, 0x4A2E18)


def glyph_hall(o):
    for dx in (-0.032, 0, 0.032):
        gbox(o, "arch", (0.018, 0.006, 0.036), 0.22 + dx, 0.158, 0x6E3E1E)
        gdisc(o, "archTop", 0.009, 0.22 + dx, 0.176, 0x6E3E1E, depth=0.0066)
    gbox(o, "archRoof", (0.102, 0.0062, 0.012), 0.22, 0.197, 0x9A3A22)


def glyph_swing(o):
    gbox(o, "swingBar", (0.084, 0.006, 0.008), 0.22, 0.199, 0x4A2E18)
    for dx in (-0.018, 0.018):
        gbox(o, "ropeG", (0.0045, 0.0062, 0.042), 0.22 + dx, 0.175, 0x4A2E18)
    gbox(o, "seatG", (0.05, 0.0066, 0.009), 0.22, 0.152, 0xC9481F)


def glyph_tank(o):
    gbox(o, "tankG", (0.048, 0.006, 0.034), 0.22, 0.18, 0x2C6AA6)
    for dx in (-0.018, 0.018):
        gbox(o, "legG", (0.007, 0.0064, 0.034), 0.22 + dx, 0.15, 0x4A2E18)


def glyph_generator(o):
    gbox(o, "shedG", (0.052, 0.006, 0.032), 0.213, 0.157, 0x5E666C)
    gbox(o, "chimG", (0.011, 0.0064, 0.048), 0.24, 0.188, 0x3A2416)


def glyph_grid(o):
    gbox(o, "poleG", (0.009, 0.006, 0.072), 0.22, 0.168, 0x4A2E18)
    for z, w in ((0.196, 0.07), (0.176, 0.05)):
        gbox(o, "armG", (w, 0.0064, 0.008), 0.22, z, 0x4A2E18)


def glyph_drains(o):
    gbox(o, "chanG", (0.09, 0.006, 0.014), 0.22, 0.162, 0x2C6AA6)
    for dx in (-0.03, 0, 0.03):
        gbox(o, "grateG", (0.007, 0.0066, 0.024), 0.22 + dx, 0.162, 0x3A2416)


def glyph_bin(o):
    gbox(o, "binG", (0.034, 0.006, 0.042), 0.22, 0.162, 0x2F6E34)
    gbox(o, "lidG", (0.046, 0.0064, 0.009), 0.22, 0.19, 0x3A2416)


def glyph_police(o):
    gdisc(o, "badge", 0.034, 0.22, 0.17, 0x1E3A6E)
    gdisc(o, "badgeRim", 0.022, 0.22, 0.17, 0xD9981F, depth=0.0074)
    gdisc(o, "badgeHub", 0.009, 0.22, 0.17, 0xB0281C, depth=0.0078)


def glyph_fire(o):
    gdisc(o, "flameBase", 0.026, 0.22, 0.16, 0xB0281C)
    gbox(o, "flameTip", (0.028, 0.0064, 0.028), 0.223, 0.182, 0xB0281C, rot=Matrix.Rotation(0.78, 3, "Y"))
    gdisc(o, "flameCore", 0.012, 0.22, 0.155, 0xE88428, depth=0.0076)


def glyph_treatment(o):
    gdisc(o, "drop", 0.024, 0.22, 0.158, 0x2C78B8)
    gbox(o, "dropTip", (0.028, 0.0064, 0.028), 0.22, 0.175, 0x2C78B8, rot=Matrix.Rotation(0.785, 3, "Y"))


def glyph_sewage(o):
    gbox(o, "pipeFlat", (0.064, 0.006, 0.018), 0.213, 0.18, 0x6A5236)
    gbox(o, "pipeDown", (0.018, 0.0064, 0.04), 0.238, 0.163, 0x6A5236)
    gdisc(o, "drip", 0.009, 0.238, 0.133, 0x2C78B8, depth=0.0076)


def glyph_bank(o):
    """The embankment plot's board: a low earth bank with water behind it."""
    y = -0.237
    o.append(box("bankWater", (0.09, 0.0016, 0.018), (0.22, y, 0.188), paint(0x2E6B8F)))
    o.append(box("bankEarth", (0.07, 0.0016, 0.022), (0.22, y - 0.001, 0.164), paint(0x8A5A2C)))
    o.append(box("bankTop", (0.052, 0.0016, 0.008), (0.22, y - 0.001, 0.179), paint(0x4F7A32)))


def model_embankment(stage):
    """The embankment (spec 043 §3.3): a long earth bank across the tile, stone pitching on the river side, grass on top, a path along its crest. Being built it is half
    height and bare, with a heap of soil, a basket and a stack of stones."""
    rnd = random.Random(2861)
    o = []
    half, h, top = 0.707, (0.055 if stage == "building" else 0.11), 0.07  # half a tile side (1.414), so neighbours meet
    base = 0.17
    earth = B.mat("bankEarthM", 0x8C6A42, rough=1.0, grain=0.25, scale=110.0)
    pts = []
    for x in (-half, half):
        pts += [(x, -base, 0.0), (x, -top, h), (x, top, h), (x, base, 0.0)]
    faces = [(0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (0, 1, 2, 3), (4, 7, 6, 5)]
    o.append(R.poly_mesh("bank", pts, faces, earth, outline=False))
    if stage == "building":
        heap = R.Batch("bankSpoil")
        for i in range(46):
            x, y = rnd.uniform(-0.3, -0.12), rnd.uniform(-0.26, -0.18)
            o.append(ball("clod%d" % i, rnd.uniform(0.007, 0.014), (x, y, rnd.uniform(0.004, 0.02)), earth, segs=8, rings=6))
        o += stone_row(rnd, 0.05, 0.26, -0.22, 0.0, 14, 0.015)
        o.append(cyl("basket", 0.022, 0.03, 0.024, (0.0, -0.22, 0.014), F.wood(2), segs=14))
        return along_river(o)
    o.append(box("crest", (2 * half - 0.01, 0.075, 0.006), (0, 0, h + 0.002), B.mat("bankPath", 0xB8965E, rough=1.0, grain=0.2, scale=140.0)))
    for side in (-1, 1):
        o.append(box("turf%d" % side, (2 * half - 0.004, 0.028, 0.006), (0, side * 0.052, h + 0.004), B.mat("bankGrass", 0x4F7A32, rough=1.0, grain=0.3, scale=160.0)))
    for k, (yy, zz) in enumerate(((0.15, 0.018), (0.128, 0.045), (0.106, 0.072), (0.084, 0.096))):
        o += stone_row(rnd, -half + 0.02, half - 0.02, yy, zz, 33, 0.019)
    o += stone_row(rnd, -half + 0.02, half - 0.02, -0.175, 0.008, 29, 0.012)
    return along_river(o)


def along_river(o):
    """Turns the bank a quarter turn: built along x, it must run along the river's row with its stone pitching to the water."""
    import bpy
    bpy.context.view_layer.update()
    turn = Matrix.Rotation(-math.pi / 2, 4, "Z")
    for ob in o:
        ob.matrix_world = turn @ ob.matrix_world
    return o


def stone_row(rnd, x0, x1, y, z, n, r):
    """A course of rounded grey stones."""
    out = []
    for i in range(n):
        x = x0 + (x1 - x0) * i / max(1, n - 1) + rnd.uniform(-0.006, 0.006)
        out.append(ball("stone", r * rnd.uniform(0.8, 1.15), (x, y + rnd.uniform(-0.004, 0.004), z), B.mat("bankStone%d" % (i % 3), (0x8D8578, 0x9A9184, 0x7D766B)[i % 3], rough=1.0, grain=0.25, scale=200.0),
                        scale=(1.0, 0.8, 0.7), segs=10, rings=7))
    return out


def glyph_solar(o):
    """The solar park's sign: a sun over a tilted panel."""
    gdisc(o, "sun", 0.013, 0.245, 0.190, 0xE9A92B)
    for k in range(8):
        a = k * math.tau / 8
        gbox(o, "ray%d" % k, (0.008, 0.005, 0.0024), 0.245 + math.cos(a) * 0.0195, 0.190 + math.sin(a) * 0.0195, 0xE9A92B, rot=Matrix.Rotation(-a, 3, "Y"))
    gbox(o, "panel", (0.062, 0.005, 0.030), 0.206, 0.155, 0x1F4C86)
    for k in (-1, 0, 1):
        gbox(o, "cell%d" % k, (0.0016, 0.006, 0.030), 0.206 + k * 0.0155, 0.155, 0xC9D3DE)
    gbox(o, "cellRow", (0.062, 0.006, 0.0016), 0.206, 0.155, 0xC9D3DE)


def glyph_mall(o):
    """The mall's sign: a wide shop front with a striped awning and a tall red entrance."""
    gbox(o, "front", (0.092, 0.005, 0.034), 0.22, 0.156, 0xE4D0A6)
    for k in range(3):
        gbox(o, "pane%d" % k, (0.018, 0.006, 0.018), (0.186, 0.212, 0.254)[k], 0.151, 0x4E7480)
    for k in range(9):
        gbox(o, "awn%d" % k, (0.0103, 0.0065, 0.009), 0.1788 + k * 0.0103, 0.1755, (0x2F7D45, 0xF1EBDA)[k % 2])
    gbox(o, "portal", (0.022, 0.0075, 0.050), 0.233, 0.164, 0xB4573A)
    gbox(o, "door", (0.012, 0.0085, 0.026), 0.233, 0.153, 0x86A6AC)


def glyph_it(o):
    """The IT firm's sign: a screen on its stand with two angle brackets, as on the firm's tower."""
    gbox(o, "screen", (0.074, 0.005, 0.046), 0.22, 0.168, 0x2C3C66)
    gbox(o, "stand", (0.010, 0.005, 0.014), 0.22, 0.139, 0x53656E)
    gbox(o, "foot", (0.034, 0.006, 0.004), 0.22, 0.132, 0x53656E)
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(o, "bracket%d%d" % (sx, sz), (0.0175, 0.0065, 0.0046), 0.22 + sx * 0.0175, 0.168 + sz * 0.0058, 0xF0B53A, rot=Matrix.Rotation(sx * sz * 0.75, 3, "Y"))


def glyph_export(o):
    """The export house's sign: a globe and an arrow going out, as over its office door."""
    gdisc(o, "sea", 0.0225, 0.200, 0.166, 0x6FB3D6)
    gdisc(o, "landA", 0.0088, 0.193, 0.172, 0x5E9A3E)
    gdisc(o, "landB", 0.0074, 0.207, 0.160, 0x5E9A3E)
    gbox(o, "shaft", (0.032, 0.005, 0.0070), 0.246, 0.166, 0xC2542E)
    for s_ in (-1, 1):
        gbox(o, "head%d" % s_, (0.0190, 0.0054, 0.0064), 0.2585, 0.166 + s_ * 0.0058, 0xC2542E, rot=Matrix.Rotation(s_ * 0.72, 3, "Y"))


PLOTS = {"mall": glyph_mall, "it": glyph_it, "export": glyph_export, "embankment": glyph_bank, "treatment": glyph_treatment, "sewage": glyph_sewage, "police": glyph_police, "fire": glyph_fire, "school": glyph_school, "secondary": glyph_school, "clinic": glyph_cross, "college": glyph_school, "hospital": glyph_cross, "quarters": glyph_house, "watchman": glyph_lamp, "hall": glyph_hall,
         "playground": glyph_swing, "tower": glyph_tank, "generator": glyph_generator, "grid": glyph_grid, "drains": glyph_drains,
         "collection": glyph_bin, "solar": glyph_solar}


# ---------------------------------------------------------------- public buildings

def going_up(o, rnd, w, d, cy):
    """A building site on a plot: the plinth, ragged brick walls, bamboo scaffolding, a stack of bricks and a heap of sand."""
    o.append(box("plinth", (w + 0.03, d + 0.10, 0.035), (0, cy - 0.035, 0.0175), F.concrete(1), bevel=0.004))
    bricks(o, rnd, ((-w / 2 + 0.01, cy - d / 2 + 0.01, -w / 2 + 0.01, cy + d / 2 - 0.02), (w / 2 - 0.01, cy - d / 2 + 0.01, w / 2 - 0.01, cy + d / 2 - 0.02),
                    (0.0, cy - d / 2 + 0.03, 0.0, cy + d / 2 - 0.02)), 0.035, 0.12, thick=0.02, ragged=True, name="rising")
    bricks(o, rnd, ((-w / 2, cy + d / 2 - 0.01, w / 2, cy + d / 2 - 0.01),), 0.035, 0.14, thick=0.02, ragged=True, name="risingBack")
    b = R.Batch("site")
    F.scaffold(b, rnd, (-w / 2 - 0.02, 0.0, w / 2 + 0.02), (cy - d / 2 - 0.02, cy + d / 2 + 0.02), 0.205, (0.145,))
    F.building_litter(b, rnd, -0.10, 0.12, -0.095)
    o += b.objects()


def long_block(o, wall_m, dado_hex, w, d, h, cy, roof_lip_hex, edge_hex, pillars, sill_hex=None, up=0.0):
    """A school or clinic block: walls with a painted dado, a flat roof with a parapet, and a lower veranda roof on pillars. up: how much higher the walls go
    than the veranda, for the floors an enlarged building gains (US-346)."""
    o.append(box("plinth", (w + 0.03, d + 0.10, 0.035), (0, cy - 0.035, 0.0175), F.concrete(1), bevel=0.004))
    o.append(box("walls", (w, d, h + up), (0, cy, 0.035 + (h + up) / 2), wall_m))
    o.append(box("dado", (w + 0.004, d + 0.004, 0.035), (0, cy, 0.0525), lime(dado_hex)))
    flat_roof(o, w, d, 0.035 + h + up, cy, wall_m, lip_m=lime(roof_lip_hex), lip=0.026, over=0.01)
    vy, vh = cy - d / 2 - 0.05, h - 0.035
    for x in pillars:
        o.append(cyl("pillar", 0.0095, 0.0088, vh, (x, vy, 0.035 + vh / 2), wall_m, segs=16))
        o.append(box("pillarFoot", (0.026, 0.026, 0.012), (x, vy, 0.041), lime(dado_hex), bevel=0.0016))
    o.append(box("verandahRoof", (w + 0.02, 0.10, 0.010), (0, cy - d / 2 - 0.045, 0.035 + vh + 0.005), slab_m(), bevel=0.0015))
    o.append(box("verandahEdge", (w + 0.022, 0.009, 0.016), (0, vy - 0.046, 0.035 + vh + 0.005), lime(edge_hex)))
    return vy


def model_school(stage):
    """The government primary school (spec 018): two classrooms with their doors and windows, a blackboard painted on the front wall, the
    pillared veranda, the green name board, the flag on its stepped platform, slates' bench; its wall and gate on the street."""
    rnd = random.Random(2840)
    o = []
    w, d, cy, h = 0.42, 0.16, 0.17, 0.15
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, w, d, cy)
        return o
    boundary(o, rnd, 0.045, wall_hex=0xD9C494)
    gate_posts(o, 0.075, 0xEADDB4)
    wall = lime(0xE9D7A8)
    long_block(o, wall, 0x8A3226, w, d, h, cy, 0xD9C690, 0x8A3226, (-0.19, -0.065, 0.065, 0.19))
    front = cy - d / 2
    for x in (-0.10, 0.10):
        door(o, x, front, 0.035, 0.046, 0.095, 0x2A5E40, name="room%d" % (x > 0))
        window(o, x + (0.068 if x > 0 else -0.068), front, 0.118, 0.04, 0.038, name="sch%d" % (x > 0))
    o.append(box("blackboard", (0.072, 0.006, 0.046), (0, front - 0.004, 0.112), B.mat("blackboard", 0x22302A, rough=0.85), bevel=0.001))
    for i, (x, z, ww) in enumerate(((-0.012, 0.124, 0.03), (0.004, 0.112, 0.045), (-0.008, 0.1, 0.022))):
        o.append(box("chalk%d" % i, (ww, 0.001, 0.0025), (x, front - 0.0075, z), paint(0xD9D6C8)))
    B.signboard(o, 0.0, front - 0.022, 0.035 + h + 0.027, 0.27, 0.03, 0x2F5D3A, 0xE6DCC0, "book")
    fx, fy = -0.13, -0.14
    for i, r in enumerate((0.05, 0.036, 0.024)):
        o.append(box("flagStep%d" % i, (r * 2, r * 2, 0.014), (fx, fy, 0.007 + i * 0.014), stone_m() if i % 2 == 0 else lime(0xE9DCB8), bevel=0.002))
    o.append(rod("flagpole", (fx, fy, 0.04), (fx, fy, 0.30), 0.0036, B.steel(), segs=10))
    o.append(ball("flagTop", 0.0055, (fx, fy, 0.303), B.brass()))
    flag_cloth(o, fx, fy + 0.004, 0.296, w=0.064, h=0.044, along="y")
    B.bench(o, 0.12, front - 0.135, w=0.12, z=0.035)
    return o


def model_secondary(stage, step=0):
    """The secondary school (US-313, spec 036 §3.6): a longer two-storey block in the primary school's cream lime with a deep blue dado, two
    rows of windows, a pillared veranda along its front, the green name board, the flag on its stepped platform and a bench for waiting parents;
    being built, the same plinth and ragged walls as the others' sites."""
    rnd = random.Random(2846)
    o = []
    w, d, cy, h = 0.50, 0.17, 0.17, 0.24
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, w, d, cy)
        return o
    boundary(o, rnd, 0.045, wall_hex=0xD9C494)
    gate_posts(o, 0.075, 0xEADDB4)
    wall = lime(0xEBDCB2)
    long_block(o, wall, 0x2E5C86, w, d, h, cy, 0xD9C690, 0x2E5C86, (-0.22, -0.11, 0.0, 0.11, 0.22), up=step * FLOOR)
    for k in range(step):
        upper_floor(o, w, d, cy, 0.035 + h + k * FLOOR, (-0.19, -0.095, 0.0, 0.095, 0.19), 0x2E5C86, "third%d" % k)
    front = cy - d / 2
    o.append(box("storeyBand", (w + 0.012, d + 0.012, 0.012), (0, cy, 0.035 + h * 0.5), lime(0x2E5C86), bevel=0.0012))
    for x in (-0.19, -0.095, 0.095, 0.19):
        window(o, x, front, 0.062, 0.046, 0.040, name="low%d" % round(x * 100))
    door(o, 0, front, 0.035, 0.058, 0.096, 0x2A4E6E, name="mainDoor")
    for x in (-0.19, -0.095, 0.0, 0.095, 0.19):
        window(o, x, front, 0.158, 0.044, 0.044, name="up%d" % round(x * 100))
    B.signboard(o, 0.0, front - 0.022, 0.035 + h + step * FLOOR + 0.027, 0.32, 0.032, 0x2F5D3A, 0xE6DCC0, "book")
    fx, fy = -0.15, -0.14
    for i, r in enumerate((0.05, 0.036, 0.024)):
        o.append(box("flagStep%d" % i, (r * 2, r * 2, 0.014), (fx, fy, 0.007 + i * 0.014), stone_m() if i % 2 == 0 else lime(0xE9DCB8), bevel=0.002))
    o.append(rod("flagpole", (fx, fy, 0.04), (fx, fy, 0.34), 0.0036, B.steel(), segs=10))
    o.append(ball("flagTop", 0.0055, (fx, fy, 0.343), B.brass()))
    flag_cloth(o, fx, fy + 0.004, 0.336, w=0.064, h=0.044, along="y")
    B.bench(o, 0.14, front - 0.135, w=0.12, z=0.035)
    shade_tree(o, 0.25, -0.02, k=0.95, seed=2847)
    return o


FLOOR = 0.115   # what a floor adds to an enlarged public building (US-346)


def upper_floor(o, w, d, cy, z, xs, band_hex, name, rail=True):
    """A floor above the veranda: its band, a row of windows, two on the end wall, and a railing along the veranda's roof."""
    front = cy - d / 2
    o.append(box(name + "Band", (w + 0.010, d + 0.010, 0.011), (0, cy, z), lime(band_hex), bevel=0.0012))
    for x in xs:
        window(o, x, front, z + 0.060, 0.046, 0.044, name="%s%d" % (name, round(x * 100)))
    glass = B.mat("endGlass", 0x31505E, rough=0.08, metal=0.5)
    for y in (cy - d * 0.24, cy + d * 0.24):
        o.append(box(name + "End", (0.004, 0.040, 0.042), (-w / 2 - 0.0015, y, z + 0.060), glass))
        o.append(box(name + "EndSill", (0.012, 0.052, 0.005), (-w / 2 - 0.004, y, z + 0.036), lime(band_hex)))
        o.append(box(name + "EndShade", (0.020, 0.056, 0.005), (-w / 2 - 0.008, y, z + 0.086), slab_m()))
    if rail:
        y, x0, x1 = front - 0.086, -w / 2 + 0.004, w / 2 - 0.004
        o.append(rod(name + "Rail", (x0, y, z + 0.030), (x1, y, z + 0.030), 0.0024, F.iron(), segs=6))
        for i in range(13):
            x = x0 + (x1 - x0) * i / 12
            o.append(rod(name + "RailPost", (x, y, z - 0.004), (x, y, z + 0.030), 0.0015, F.iron(), segs=5))


def vehicle(o, x, y, body_hex, name, cab_hex=None, boxy=False, lamp_hex=None, stripe_hex=None):
    """A small parked vehicle, its bonnet to the right: a police jeep, or an ambulance van (boxy)."""
    body, dark = B.mat(name + "Paint", body_hex, rough=0.35, grain=0.05), B.mat(name + "Glass", 0x22303A, rough=0.1, metal=0.4)
    tyre = B.rubber()
    l, w, h = 0.125, 0.056, 0.030
    o.append(box(name + "Body", (l, w, h), (x, y, 0.016 + h / 2), body, bevel=0.005))
    cab = (0.088, w - 0.004, 0.040) if boxy else (0.066, w - 0.006, 0.030)
    cx, cz = x - (0.016 if boxy else 0.020), 0.016 + h + cab[2] / 2 - 0.002
    o.append(box(name + "Cab", cab, (cx, y, cz), B.mat(name + "Cab", cab_hex or body_hex, rough=0.4, grain=0.05), bevel=0.005))
    o.append(box(name + "Side", (cab[0] * (0.36 if boxy else 0.84), cab[1] + 0.002, cab[2] * 0.5), (cx + (cab[0] * 0.26 if boxy else 0), y, cz + 0.003), dark))
    o.append(box(name + "Screen", (0.002, cab[1] - 0.010, cab[2] * 0.62), (cx + cab[0] / 2 + 0.0012, y, cz + 0.002), dark))
    if not boxy:   # a jeep's hood on its posts, the spare wheel behind, bumper and lamps in front
        o.append(box(name + "Hood", (cab[0] + 0.006, cab[1] + 0.006, 0.007), (cx, y, cz + cab[2] / 2), B.mat(name + "HoodCloth", 0x4E5A34, rough=0.95, grain=0.3, scale=200), bevel=0.003))
        for sy in (-1, 1):
            o.append(box(name + "PostB", (0.006, 0.004, cab[2]), (cx - 0.004, y + sy * (cab[1] / 2), cz), body))
            o.append(box(name + "PostC", (0.008, 0.004, cab[2]), (cx - cab[0] / 2 + 0.004, y + sy * (cab[1] / 2), cz), body))
        o.append(cyl(name + "Spare", 0.0145, 0.0145, 0.009, (x - l / 2 - 0.004, y, 0.036), tyre, segs=20, rot=B.lie("x")))
        o.append(box(name + "Bumper", (0.005, w + 0.002, 0.007), (x + l / 2 + 0.002, y, 0.020), B.steel(), bevel=0.001))
        for sy in (-1, 1):
            o.append(cyl(name + "Head", 0.0055, 0.0055, 0.004, (x + l / 2 + 0.001, y + sy * 0.018, 0.036), paint(0xF2E8C0), segs=14, rot=B.lie("x")))
    if stripe_hex:
        o.append(box(name + "Stripe", (l + 0.001, w + 0.002, 0.008), (x, y, 0.034), paint(stripe_hex)))
    if boxy:   # a red cross on its side
        o.append(box(name + "CrossA", (0.020, cab[1] + 0.003, 0.006), (cx - cab[0] * 0.22, y, cz + 0.002), paint(0xB0281C)))
        o.append(box(name + "CrossB", (0.006, cab[1] + 0.0034, 0.020), (cx - cab[0] * 0.22, y, cz + 0.002), paint(0xB0281C)))
    if lamp_hex:
        o.append(box(name + "Lamp", (0.012, 0.026, 0.008), (cx + 0.004, y, cz + cab[2] / 2 + (0.003 if boxy else 0.007)), B.mat(name + "LampGlass", lamp_hex, rough=0.2), bevel=0.002))
    for dx in (-0.040, 0.040):
        for sy in (-1, 1):
            o.append(cyl(name + "Wheel", 0.0155, 0.0155, 0.012, (x + dx, y + sy * (w / 2 - 0.004), 0.0155), tyre, segs=20, rot=B.lie("y")))
            o.append(cyl(name + "Hub", 0.0070, 0.0070, 0.0130, (x + dx, y + sy * (w / 2 - 0.0035), 0.0155), B.steel(), segs=14, rot=B.lie("y")))


def red_cross(o, x, y, z, size, name="cross"):
    o.append(box(name + "Board", (size, 0.008, size), (x, y, z), paint(0xE9E6DA), bevel=0.001))
    o.append(box(name + "A", (size * 0.64, 0.004, size * 0.20), (x, y - 0.0055, z), paint(0xB0281C)))
    o.append(box(name + "B", (size * 0.20, 0.0044, size * 0.64), (x, y - 0.0056, z), paint(0xB0281C)))


def model_police(stage, step=0):
    """The police station (US-314, spec 043 §3.1): a cream block with a red dado and a navy band, a barred lock-up window, the navy name
    board, the blue lamp on its post, the flag on its stepped platform and a bench for those who come to complain."""
    rnd = random.Random(2848)
    o = []
    w, d, cy, h = 0.46, 0.17, 0.17, 0.17
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, w, d, cy)
        return o
    boundary(o, rnd, 0.05, wall_hex=0xD9C494)
    gate_posts(o, 0.085, 0x8A2A22)
    wall = lime(0xEADDB6)
    long_block(o, wall, 0x8A2A22, w, d, h, cy, 0xD9C690, 0x1E3A6E, (-0.20, -0.07, 0.07, 0.20), up=step * FLOOR)
    for k in range(step):
        upper_floor(o, w, d, cy, 0.035 + h + k * FLOOR, (-0.17, -0.057, 0.057, 0.17), 0x1E3A6E, "floor%d" % k, rail=k == 0)
    if step:   # a jeep in the yard, and from the second step a radio mast on the roof
        vehicle(o, 0.075, -0.165, 0xE9E4D2, "jeep", cab_hex=0x26323A, lamp_hex=0x2A62C8, stripe_hex=0x1E3A6E)
    if step > 1:
        top = 0.035 + h + step * FLOOR
        for dx, dy in ((-0.016, -0.010), (0.016, -0.010), (0.0, 0.018)):
            o.append(rod("mastLeg", (0.15 + dx, cy + 0.03 + dy, top), (0.15 + dx * 0.25, cy + 0.03 + dy * 0.25, top + 0.17), 0.0026, B.steel(), segs=6))
        for k in range(5):
            f = 1 - 0.75 * k / 5
            o.append(cyl("mastRing", 0.018 * f, 0.018 * f, 0.003, (0.15, cy + 0.03, top + 0.02 + k * 0.032), B.steel(), segs=3))
        o.append(rod("aerial", (0.15, cy + 0.03, top + 0.16), (0.15, cy + 0.03, top + 0.235), 0.0018, B.steel(), segs=5))
        o.append(ball("mastLamp", 0.006, (0.15, cy + 0.03, top + 0.238), paint(0xC0301E)))
    front = cy - d / 2
    door(o, 0, front, 0.035, 0.056, 0.10, 0x1E3A6E, name="mainDoor")
    window(o, -0.14, front, 0.115, 0.05, 0.046, name="office")
    o.append(box("lockup", (0.066, 0.006, 0.052), (0.14, front - 0.003, 0.11), B.mat("lockupDark", 0x1A1712, rough=0.9), bevel=0.001))
    for i in range(6):
        x = 0.14 - 0.027 + i * 0.0108
        o.append(rod("bar%d" % i, (x, front - 0.008, 0.086), (x, front - 0.008, 0.134), 0.0016, F.iron(), segs=6))
    B.signboard(o, 0.0, front - 0.022, 0.035 + h + step * FLOOR + 0.03, 0.30, 0.036, 0x1E3A6E, 0xE6DCC0, "book")
    lx, ly = 0.20, -0.14
    o.append(rod("lampPole", (lx, ly, 0.0), (lx, ly, 0.17), 0.0058, F.iron(), segs=10))
    o.append(ball("blueLamp", 0.018, (lx, ly, 0.185), B.mat("blueGlass", 0x2A62C8, rough=0.2)))
    fx, fy = -0.16, -0.14
    for i, r in enumerate((0.05, 0.036, 0.024)):
        o.append(box("flagStep%d" % i, (r * 2, r * 2, 0.014), (fx, fy, 0.007 + i * 0.014), stone_m() if i % 2 == 0 else lime(0xE9DCB8), bevel=0.002))
    o.append(rod("flagpole", (fx, fy, 0.04), (fx, fy, 0.32), 0.0036, B.steel(), segs=10))
    o.append(ball("flagTop", 0.0055, (fx, fy, 0.323), B.brass()))
    flag_cloth(o, fx, fy + 0.004, 0.316, w=0.064, h=0.044, along="y")
    if not step:
        B.bench(o, 0.09, front - 0.135, w=0.11, z=0.035)
    return o


def model_fire(stage):
    """The fire station (US-314, spec 043 §3.1): two wide red bay doors in a white-washed shed, a tall hose tower with its red cap, the red
    sand buckets on their rail and a brass bell."""
    rnd = random.Random(2849)
    o = []
    w, d, cy, h = 0.36, 0.19, 0.17, 0.16
    ox = -0.06
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, w + 0.10, d, cy)
        return o
    boundary(o, rnd, 0.04, wall_hex=0xD6D2BC)
    wall = lime(0xE9E6D6)
    front = cy - d / 2
    o.append(box("apron", (w + 0.03, 0.12, 0.012), (ox, front - 0.06, 0.006), F.concrete(1), bevel=0.002))
    o.append(box("walls", (w, d, h), (ox, cy, h / 2), wall))
    o.append(box("redBand", (w + 0.006, d + 0.006, 0.03), (ox, cy, h - 0.019), lime(0xA8261A), bevel=0.001))
    roof = []
    flat_roof(roof, w, d, h, cy, wall, lip_m=lime(0xD9D4BE), lip=0.022, over=0.01)
    o += F.moved(roof, ox, 0, 0)
    for k, x in enumerate((ox - 0.09, ox + 0.09)):
        o.append(box("bay%d" % k, (0.14, 0.008, 0.112), (x, front - 0.003, 0.056), paint(0xB0281C), bevel=0.001))
        for dx in (-0.035, 0.0, 0.035):
            o.append(box("bayRib%d_%d" % (k, round(dx * 1000)), (0.004, 0.003, 0.108), (x + dx, front - 0.009, 0.056), paint(0x7E1C12)))
        o.append(box("bayGlass%d" % k, (0.11, 0.003, 0.018), (x, front - 0.0095, 0.092), B.mat("bayGlass", 0x9FB8C0, rough=0.25)))
    B.signboard(o, ox, front - 0.022, h + 0.03, 0.22, 0.032, 0xA8261A, 0xEFE6CC, "book")
    tx, ty, th = 0.19, 0.19, 0.38
    o.append(box("tower", (0.085, 0.085, th), (tx, ty, th / 2), wall, bevel=0.002))
    for z in (0.15, 0.24, 0.33):
        o.append(box("towerSlit%d" % round(z * 100), (0.022, 0.004, 0.04), (tx, ty - 0.044, z), B.mat("slitDark", 0x1A1712, rough=0.9)))
    o.append(box("towerBand", (0.092, 0.092, 0.016), (tx, ty, th - 0.008), lime(0xA8261A), bevel=0.001))
    o.append(cyl("towerCap", 0.07, 0.004, 0.06, (tx, ty, th + 0.03), paint(0xA8261A), segs=4))
    for x in (0.12, 0.24):
        o.append(rod("railPost", (x, -0.08, 0.0), (x, -0.08, 0.085), 0.004, F.wood(0), segs=8))
    o.append(rod("rail", (0.115, -0.08, 0.082), (0.245, -0.08, 0.082), 0.0035, F.wood(0), segs=8))
    for i, x in enumerate((0.14, 0.18, 0.22)):
        o.append(cyl("bucket%d" % i, 0.014, 0.019, 0.032, (x, -0.08, 0.052), paint(0xB0281C), segs=14))
    o.append(rod("bellPole", (-0.22, -0.12, 0.0), (-0.22, -0.12, 0.13), 0.0045, F.wood(0), segs=8))
    o.append(ball("bell", 0.016, (-0.20, -0.12, 0.11), B.brass(), scale=(1, 1, 1.1)))
    o.append(rod("bellArm", (-0.222, -0.12, 0.128), (-0.198, -0.12, 0.128), 0.0035, F.wood(0), segs=8))
    return o


def plant_house(o, x, y, w, d, h, band_hex, name):
    """A plant's small lime-washed pump or blower house: a flat roof, a door and a window."""
    wall = lime(0xE9E6D6)
    o.append(box(name + "Walls", (w, d, h), (x, y, h / 2), wall))
    o.append(box(name + "Band", (w + 0.006, d + 0.006, 0.022), (x, y, h - 0.016), lime(band_hex), bevel=0.001))
    roof = []
    flat_roof(roof, w, d, h, y, wall, lip_m=lime(0xD9D4BE), lip=0.018, over=0.008, name=name + "Roof")
    o += F.moved(roof, x, 0, 0)
    front = y - d / 2
    door(o, x - w * 0.22, front, 0.0, 0.04, h * 0.62, 0x2A4E6E, name=name + "Door")
    window(o, x + w * 0.22, front, h * 0.45, 0.042, 0.036, name=name + "Win")


def railing(o, pts, z, name):
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        o.append(rod("%sTop%d" % (name, i), (a[0], a[1], z + 0.028), (b[0], b[1], z + 0.028), 0.0022, F.iron(), segs=6))
        o.append(rod("%sPost%d" % (name, i), (a[0], a[1], z), (a[0], a[1], z + 0.03), 0.0026, F.iron(), segs=6))


def model_treatment(stage, step=0):
    """The water treatment plant (US-315, spec 042 §3.5): two open settling tanks with clear water, the pipe that feeds them, a pump house with a
    blue band and a high tap stand; the same bare walls while it is being built."""
    rnd = random.Random(2850)
    o = []
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, 0.46, 0.17, 0.17)
        return o
    boundary(o, rnd, 0.04, wall_hex=0xD6D2BC)
    water = B.mat("tankWater", 0x2E7FA6, rough=0.12)
    tanks = [(-0.13, 0.03, 0.155, 0.20), (0.05, 0.03, 0.155, 0.20)] + ([(-0.13, -0.165, 0.155, 0.125), (0.05, -0.165, 0.155, 0.125)] if step else [])   # enlarged: two more in front
    for k, (x, y, w, d) in enumerate(tanks):
        h = 0.055
        o.append(box("tankFloor%d" % k, (w, d, 0.012), (x, y, 0.006), F.concrete(1)))
        for dx, dy, sx, sy in ((0, d / 2, w + 0.016, 0.016), (0, -d / 2, w + 0.016, 0.016), (w / 2, 0, 0.016, d), (-w / 2, 0, 0.016, d)):
            o.append(box("tankWall%d" % k, (sx, sy, h), (x + dx, y + dy, h / 2), lime(0xC9CCC4), bevel=0.0016))
        o.append(box("water%d" % k, (w - 0.014, d - 0.014, 0.006), (x, y, h - 0.014), water))
        o.append(box("baffle%d" % k, (w - 0.02, 0.006, 0.012), (x, y + 0.02, h - 0.008), lime(0xC9CCC4)))
    o.append(rod("mainPipe", (-0.21, 0.165, 0.05), (0.13, 0.165, 0.05), 0.011, F.iron(), segs=12))
    for x in (-0.13, 0.05):
        o.append(rod("feed%d" % round(x * 100), (x, 0.165, 0.05), (x, 0.128, 0.05), 0.008, F.iron(), segs=10))
    plant_house(o, 0.195, 0.12, 0.13, 0.13, 0.12, 0x2C6AA6, "pump")
    B.signboard(o, 0.195, 0.12 - 0.082, 0.145, 0.11, 0.024, 0x2C6AA6, 0xE6DCC0, "book")
    for dx in (-0.016, 0.016):
        for dy in (-0.016, 0.016):
            o.append(rod("standLeg", (0.19 + dx, -0.10 + dy, 0.0), (0.19 + dx * 0.6, -0.10 + dy * 0.6, 0.13), 0.0038, F.iron(), segs=6))
    o.append(cyl("standTank", 0.036, 0.036, 0.05, (0.19, -0.10, 0.155), paint(0x1F2A36), segs=20))
    o.append(cyl("standCap", 0.038, 0.01, 0.012, (0.19, -0.10, 0.186), paint(0x1F2A36), segs=20))
    if step:   # a pipe between the rows, and a second water stand beside the first
        o.append(rod("crossPipe", (-0.13, -0.085, 0.045), (0.05, -0.085, 0.045), 0.009, F.iron(), segs=10))
        for dx in (-0.016, 0.016):
            for dy in (-0.016, 0.016):
                o.append(rod("standLegB", (0.19 + dx, -0.19 + dy, 0.0), (0.19 + dx * 0.6, -0.19 + dy * 0.6, 0.13), 0.0038, F.iron(), segs=6))
        o.append(cyl("standTankB", 0.036, 0.036, 0.05, (0.19, -0.19, 0.155), paint(0x1F2A36), segs=20))
        o.append(cyl("standCapB", 0.038, 0.01, 0.012, (0.19, -0.19, 0.186), paint(0x1F2A36), segs=20))
    else:
        railing(o, ((-0.22, -0.085), (-0.13, -0.085), (-0.04, -0.085), (0.05, -0.085), (0.135, -0.085)), 0.0, "tankRail")
    return o


def model_sewage(stage, step=0):
    """The sewage plant (US-315, spec 042 §3.5): a round settling tank with its walkway bridge, two shallow drying beds, the inlet pipe and a blower
    house with a brown band; the same bare walls while it is being built."""
    rnd = random.Random(2851)
    o = []
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, 0.46, 0.17, 0.17)
        return o
    boundary(o, rnd, 0.04, wall_hex=0xCFC8B2)
    h = 0.052
    for cx, cy, r in (((-0.13, 0.115, 0.100), (-0.13, -0.125, 0.100)) if step else ((-0.09, 0.04, 0.125),)):   # enlarged: two settling tanks
        o.append(cyl("clarifierBase", r + 0.014, r + 0.014, h - 0.014, (cx, cy, (h - 0.014) / 2), lime(0xC9CCC4), segs=40))
        o.append(cyl("sludgeWater", r, r, 0.006, (cx, cy, h - 0.012), B.mat("sewageWater", 0x5E6B3A, rough=0.2), segs=40))
        for i in range(40):
            a, b = math.tau * i / 40, math.tau * (i + 1) / 40
            o.append(rod("rim%d" % i, (cx + math.cos(a) * (r + 0.008), cy + math.sin(a) * (r + 0.008), h - 0.004), (cx + math.cos(b) * (r + 0.008), cy + math.sin(b) * (r + 0.008), h - 0.004), 0.008, lime(0xC9CCC4), segs=8))
        o.append(box("bridge", (2 * r + 0.05, 0.032, 0.008), (cx, cy, h + 0.012), F.wood(0), bevel=0.0012))
        o.append(cyl("hub", 0.022, 0.022, 0.035, (cx, cy, h + 0.012), F.iron(), segs=16))
        railing(o, [(cx - r - 0.02 + i * (2 * r + 0.04) / 4, cy + 0.016) for i in range(5)], h + 0.014, "bridgeRail")
    for k, y in enumerate((-0.035, -0.105)):
        x, w, d = 0.14, 0.17, 0.055
        for dx, dy, sx, sy in ((0, d / 2, w + 0.012, 0.012), (0, -d / 2, w + 0.012, 0.012), (w / 2, 0, 0.012, d), (-w / 2, 0, 0.012, d)):
            o.append(box("bedWall%d" % k, (sx, sy, 0.026), (x + dx, y + dy, 0.013), F.concrete(1), bevel=0.001))
        o.append(box("sludge%d" % k, (w - 0.012, d - 0.012, 0.012), (x, y, 0.01), B.mat("sludge", 0x4A3A28, rough=0.95)))
    if step:   # one pipe feeds both, and a third drying bed
        o.append(rod("inlet", (-0.245, -0.15, 0.045), (-0.245, 0.17, 0.045), 0.011, paint(0x5A4632), segs=12))
        o.append(box("bedWall2", (0.182, 0.067, 0.026), (0.14, -0.180, 0.013), F.concrete(1), bevel=0.001))
        o.append(box("sludge2", (0.158, 0.043, 0.004), (0.14, -0.180, 0.0275), B.mat("sludge", 0x4A3A28, rough=0.95)))
    else:
        o.append(rod("inlet", (-0.23, 0.165, 0.045), (cx - 0.02, 0.165, 0.045), 0.013, paint(0x5A4632), segs=12))
        o.append(rod("inletDrop", (cx - 0.02, 0.165, 0.045), (cx - 0.02, cy + r, 0.045), 0.011, paint(0x5A4632), segs=10))
    plant_house(o, 0.175, 0.11, 0.14, 0.12, 0.11, 0x7A5A36, "blower")
    B.signboard(o, 0.175, 0.11 - 0.078, 0.133, 0.115, 0.024, 0x2F5D3A, 0xE6DCC0, "book")
    return o


def model_clinic(stage, step=0):
    """The village health centre: one lime-washed block with a blue dado and a red cross, its pillared veranda, the bench where people
    wait and a neem in the yard."""
    rnd = random.Random(2842)
    o = []
    w, d, cy, h = 0.40, 0.16, 0.17, 0.15
    ground(o, rnd, 0.54, 0.30, -0.10)
    if stage == "building":
        boundary(o, rnd, 0.045, plastered=False)
        going_up(o, rnd, w, d, cy)
        return o
    boundary(o, rnd, 0.045, wall_hex=0xD6D2BC)
    gate_posts(o, 0.075, 0xE9E6D6)
    wall = lime(0xE9E6D6)
    long_block(o, wall, 0x3E7E96, w, d, h, cy, 0xD9D4BE, 0x3E7E96, (-0.18, -0.06, 0.06, 0.18), up=step * FLOOR)
    for k in range(step):
        upper_floor(o, w, d, cy, 0.035 + h + k * FLOOR, (-0.145, -0.048, 0.048, 0.145), 0x3E7E96, "ward%d" % k)
    if step:
        vehicle(o, 0.11, -0.185, 0xF1EEE4, "ambulance", boxy=True, lamp_hex=0x2A62C8, stripe_hex=0xB0281C)
    front = cy - d / 2
    door(o, 0, front, 0.035, 0.056, 0.095, 0x2A647C)
    for x in (-0.13, 0.13):
        window(o, x, front, 0.115, 0.054, 0.042, name="cl%d" % (x > 0))
    red_cross(o, 0, front - 0.02, 0.035 + h + step * FLOOR + 0.03, 0.054, "roofCross")
    B.bench(o, -0.10, front - 0.12, w=0.14, z=0.035)
    B.bench(o, 0.10, front - 0.12, w=0.10, z=0.035)
    if not step:
        pots(o, ((0.2, -0.06, 0.004, 0.017),))
    shade_tree(o, -0.236, 0.0, k=0.95, seed=2843)
    return o


def model_quarters(stage):
    """The doctor's quarters: a bigger family house, ochre under a tiled gable, a veranda with two pillars, a tulsi and a brass plate."""
    rnd = random.Random(2844)
    o = []
    w, d, cy, h = 0.46, 0.24, 0.12, 0.13
    ground(o, rnd, 0.54, 0.40, -0.05)
    if stage == "building":
        boundary(o, rnd, 0.035, plastered=False)
        going_up(o, rnd, w, d, cy)
        return o
    boundary(o, rnd, 0.035, wall_hex=0xD6C296)
    wall = lime(0xDDB476)
    B.tiled_house(o, rnd, w, d, h, cy, wall, 0x8A4428)
    front = cy - d / 2
    door(o, 0, front, 0.03, 0.056, 0.09, 0x5A3018)
    for x in (-0.15, 0.15):
        window(o, x, front, 0.10, 0.05, 0.046, shutter_hex=0x5A3018, name="q%d" % (x > 0))
    vy = front - 0.045
    for x in (-0.10, 0.10):
        o.append(cyl("pillar", 0.0095, 0.0086, h - 0.032, (x, vy - 0.02, (h - 0.032) / 2 + 0.012), lime(0xE9DCB8), segs=16))
        o.append(box("pillarFoot", (0.026, 0.026, 0.016), (x, vy - 0.02, 0.008), stone_m(), bevel=0.0016))
    o.append(box("porch", (0.25, 0.10, 0.012), (0, vy - 0.002, 0.006), F.concrete(2), bevel=0.002))
    roof = []
    F.tiled_roof(roof, rnd, 0.25, 0.07, 0.022, 0.0, 0.014, rows=3, cols=13)
    B.open_ends(roof)
    o += F.moved(roof, 0, vy - 0.012, h - 0.012)
    o.append(box("plaque", (0.036, 0.004, 0.022), (0.066, front - 0.004, 0.108), B.brass(), bevel=0.001))
    o.append(cyl("tulsiPot", 0.022, 0.017, 0.03, (-0.175, -0.07, 0.018), F.clay(), segs=20))
    o += F.leaves("tulsiQ", -0.175, -0.07, 0.056, 0.021, 0.019, (0x3F8A3A, 0x5FA34A, 0x2F6E30), 60, 0.014, 0.008, 2844)
    gate_posts(o, 0.065, 0xDDB476)
    grass_tufts(o, rnd, ((0.17, -0.2), (-0.22, -0.18), (0.1, -0.23)), blades=10, h=0.022)
    return o


def model_watchman():
    """The watchman's post: a small brick chowki under a tiled gable, open in front with his cot and stick, a lantern on a pole and a bell."""
    rnd = random.Random(2845)
    o = []
    w, d, cy, h = 0.26, 0.20, 0.14, 0.11
    ground(o, rnd, 0.54, 0.34, -0.07)
    boundary(o, rnd, 0.035)
    o.append(box("plinth", (w + 0.03, d + 0.08, 0.03), (0, cy - 0.025, 0.015), F.concrete(1), bevel=0.004))
    bricks(o, rnd, ((-w / 2, cy + d / 2 - 0.01, w / 2, cy + d / 2 - 0.01),), 0.03, 0.03 + h - 0.02, thick=0.02, name="chowkiBack")
    for sx in (-1, 1):
        bricks(o, rnd, ((sx * (w / 2 - 0.01), cy - d / 2, sx * (w / 2 - 0.01), cy + d / 2 - 0.022),), 0.03, 0.03 + h - 0.021, thick=0.02, name="chowkiSide%d" % (sx > 0))
    roof = []
    F.tiled_roof(roof, rnd, w, d + 0.02, 0.040, 0.0, 0.020, rows=6, cols=15)
    o += F.moved(roof, 0, cy, 0.03 + h - 0.016)
    o += F.moved(F.charpai(0, cy - 0.02, along=0.12, across=0.06), 0, 0, 0.03)
    o.append(rod("lathi", (-0.105, cy - d / 2 - 0.015, 0.002), (-0.115, cy - d / 2 + 0.002, 0.135), 0.0034, F.bamboo(), segs=8))
    o.append(rod("lampPole", (0.2, -0.12, 0.0), (0.2, -0.12, 0.175), 0.0058, F.wood(0), segs=10))
    o.append(box("lampGlass", (0.028, 0.028, 0.034), (0.2, -0.12, 0.192), B.mat("lanternGlass", 0xE0B040, rough=0.2), bevel=0.002))
    for dx in (-0.014, 0.014):
        for dy in (-0.014, 0.014):
            o.append(rod("lampRib", (0.2 + dx, -0.12 + dy, 0.173), (0.2 + dx, -0.12 + dy, 0.211), 0.0016, F.iron(), segs=5))
    o.append(cyl("lampCap", 0.026, 0.006, 0.016, (0.2, -0.12, 0.217), F.iron(), segs=4))
    o.append(ball("bell", 0.012, (-0.19, -0.12, 0.09), B.brass(), scale=(1, 1, 1.1)))
    o.append(rod("bellArm", (-0.215, -0.12, 0.0), (-0.215, -0.12, 0.112), 0.0045, F.wood(0), segs=8))
    o.append(rod("bellBar", (-0.218, -0.12, 0.11), (-0.186, -0.12, 0.11), 0.0035, F.wood(0), segs=8))
    gate_posts(o, 0.065)
    return o


def model_watch_post(stage):
    """A further watchman's post on a road's verge (US-365, ADR 0380): the chowki alone, a cabin with a lantern, no yard; or its walls half up."""
    rnd = random.Random(2865)
    o = []
    w, d, h = 0.15, 0.125, 0.115
    o.append(box("plinth", (w + 0.03, d + 0.045, 0.022), (0, -0.008, 0.011), F.concrete(1), bevel=0.003))
    done = stage == "done"
    up = h - 0.02 if done else 0.05
    bricks(o, rnd, ((-w / 2, d / 2 - 0.01, w / 2, d / 2 - 0.01),), 0.022, 0.022 + up, thick=0.018, name="postBack")
    for sx in (-1, 1):
        bricks(o, rnd, ((sx * (w / 2 - 0.009), -d / 2, sx * (w / 2 - 0.009), d / 2 - 0.02),), 0.022, 0.022 + (up if done or sx < 0 else 0.03), thick=0.018, name="postSide%d" % (sx > 0))
    if not done:
        for x, y in ((-w / 2 - 0.015, -d / 2), (w / 2 + 0.015, -d / 2), (w / 2 + 0.015, d / 2), (-w / 2 - 0.015, d / 2)):
            o.append(rod("scaffold", (x, y, 0.0), (x, y, 0.125), 0.0035, F.bamboo(), segs=8))
        for y in (-d / 2, d / 2):
            o.append(rod("scaffoldBar", (-w / 2 - 0.022, y, 0.1), (w / 2 + 0.022, y, 0.1), 0.0028, F.bamboo(), segs=8))
        bricks(o, rnd, ((-0.045, -0.105, 0.02, -0.105),), 0.0, 0.028, thick=0.03, name="postStack")
        return o
    roof = []
    F.tiled_roof(roof, rnd, w, d + 0.02, 0.040, 0.0, 0.020, rows=5, cols=10)
    o += F.moved(roof, 0, 0, 0.022 + h - 0.016)
    o += F.moved(F.charpai(-0.012, 0.012, along=0.085, across=0.045), 0, 0, 0.022)
    o.append(rod("lathi", (0.05, -d / 2 - 0.012, 0.0), (0.056, -d / 2 + 0.002, 0.11), 0.003, F.bamboo(), segs=8))
    x, y = w / 2 + 0.035, -d / 2 - 0.005
    o.append(rod("lampPole", (x, y, 0.0), (x, y, 0.165), 0.0055, F.wood(0), segs=10))
    o.append(box("lampGlass", (0.026, 0.026, 0.032), (x, y, 0.181), B.mat("lanternGlass", 0xE0B040, rough=0.2), bevel=0.002))
    for dx in (-0.013, 0.013):
        for dy in (-0.013, 0.013):
            o.append(rod("lampRib", (x + dx, y + dy, 0.163), (x + dx, y + dy, 0.199), 0.0015, F.iron(), segs=5))
    o.append(cyl("lampCap", 0.024, 0.006, 0.015, (x, y, 0.205), F.iron(), segs=4))
    return o


def model_hall(step=0):
    """The community hall: a long open hall on a raised plinth, five pillars and a beam across the front, a tiled gable with a small flag,
    steps from the yard and a neem for shade."""
    rnd = random.Random(2846)
    o = []
    w, d, cy, h = 0.48, 0.22, 0.14, 0.12
    ground(o, rnd, 0.54, 0.36, -0.07)
    boundary(o, rnd, 0.035)
    wall = lime(0xE6D2A4)
    o.append(box("plinth", (w + 0.03, d + 0.10, 0.04), (0, cy - 0.04, 0.02), F.concrete(1), bevel=0.004))
    o.append(box("backWall", (w, 0.02, h), (0, cy + d / 2 - 0.01, 0.04 + h / 2), wall))
    for sx in (-1, 1):
        o.append(box("sideWall", (0.02, d - 0.022, h - 0.001), (sx * (w / 2 - 0.0098), cy - 0.001, 0.04 + h / 2), wall))
    o.append(box("backDado", (w - 0.042, 0.006, 0.03), (0, cy + d / 2 - 0.023, 0.055), lime(0x8A4428)))
    for x in (-0.09, 0.09):
        window(o, x, cy + d / 2 - 0.022, 0.112, 0.045, 0.04, name="back%d" % (x > 0))
    for x in (-0.228, -0.114, 0.0, 0.114, 0.228):
        o.append(cyl("pillar", 0.011, 0.0096, h - 0.006, (x, cy - d / 2, 0.037 + h / 2), wall, segs=16))
        o.append(box("pillarFoot", (0.028, 0.028, 0.014), (x, cy - d / 2, 0.047), lime(0x8A4428), bevel=0.0018))
    o.append(box("beam", (w, 0.025, 0.018), (0, cy - d / 2, 0.04 + h), F.wood(0), bevel=0.0015))
    lift = 0.0
    if step:   # an upper floor: a slab over the pillars, its walls and windows, and a gallery with a railing in front
        lift, z = 0.125, 0.04 + h + 0.009
        o.append(box("gallery", (w + 0.02, d + 0.05, 0.012), (0, cy - 0.015, z + 0.006), slab_m(), bevel=0.0015))
        o.append(box("upperWalls", (w - 0.01, d - 0.045, lift - 0.012), (0, cy + 0.017, z + 0.012 + (lift - 0.012) / 2), wall))
        o.append(box("upperDado", (w - 0.006, d - 0.041, 0.020), (0, cy + 0.017, z + 0.022), lime(0x8A4428)))
        uf = cy + 0.017 - (d - 0.045) / 2
        for x in (-0.185, -0.093, 0.093, 0.185):
            window(o, x, uf, z + 0.070, 0.046, 0.046, name="up%d" % round(x * 100))
        door(o, 0, uf, z + 0.012, 0.046, 0.082, 0x5A3018, name="upDoor")
        for y in (cy - 0.03, cy + 0.06):
            o.append(box("upEnd", (0.004, 0.040, 0.042), (-w / 2 + 0.0035, y, z + 0.070), B.mat("endGlass", 0x31505E, rough=0.08, metal=0.5)))
            o.append(box("upEndShade", (0.020, 0.056, 0.005), (-w / 2 - 0.003, y, z + 0.096), slab_m()))
        ry = cy - 0.015 - (d + 0.05) / 2 + 0.006
        o.append(rod("galleryRail", (-w / 2, ry, z + 0.044), (w / 2, ry, z + 0.044), 0.0034, F.wood(0), segs=8))
        for i in range(17):
            x = -w / 2 + i * w / 16
            o.append(rod("galleryPost", (x, ry, z + 0.012), (x, ry, z + 0.044), 0.0019, F.wood(0), segs=6))
    if step > 1:   # a wing down the left of the yard: a room for meetings under its own tiled gable
        ww, wd, wh, wx, wy = 0.15, 0.165, 0.105, -0.165, -0.125
        o.append(box("wingPlinth", (ww + 0.022, wd + 0.012, 0.028), (wx, wy, 0.014), F.concrete(1), bevel=0.003))
        o.append(box("wingWalls", (ww, wd, wh), (wx, wy, 0.028 + wh / 2), wall))
        o.append(box("wingDado", (ww + 0.004, wd + 0.004, 0.022), (wx, wy, 0.040), lime(0x8A4428)))
        door(o, wx + 0.035, wy - wd / 2, 0.028, 0.036, 0.074, 0x5A3018, name="wingDoor")
        window(o, wx - 0.032, wy - wd / 2, 0.088, 0.044, 0.040, name="wingWin")
        wing = []
        F.tiled_roof(wing, rnd, ww, wd + 0.01, 0.042, 0.0, 0.020, rows=5, cols=9)
        o += F.moved(wing, wx, wy, 0.028 + wh)
        for sx in (-1, 1):
            x = wx + sx * (ww / 2 - 0.002)
            o.append(R.poly_mesh("wingGable", [(x, wy - wd / 2, 0.028 + wh - 0.004), (x, wy + wd / 2, 0.028 + wh - 0.004), (x, wy, 0.028 + wh + 0.036)], [(0, 1, 2)], wall, outline=False))
        o.append(rod("noticePostA", (0.10, -0.165, 0.0), (0.10, -0.165, 0.085), 0.0036, F.wood(0), segs=8))
        o.append(rod("noticePostB", (0.175, -0.165, 0.0), (0.175, -0.165, 0.085), 0.0036, F.wood(0), segs=8))
        o.append(box("notice", (0.088, 0.006, 0.044), (0.1375, -0.167, 0.072), F.wood(1), bevel=0.001))
        for i, (dx, c) in enumerate(((-0.026, 0xEDE4C8), (0.0, 0xD9A31F), (0.026, 0xEDE4C8))):
            o.append(box("paper%d" % i, (0.020, 0.002, 0.026), (0.1375 + dx, -0.1712, 0.073), paint(c)))
    h += lift
    roof = []
    F.tiled_roof(roof, rnd, w, d + 0.02, 0.055, 0.0, 0.026, rows=7, cols=27)
    o += F.moved(roof, 0, cy, 0.04 + h + 0.012)
    for sx in (-1, 1):
        x = sx * (w / 2 - 0.002)
        o.append(R.poly_mesh("gableEnd", [(x, cy - d / 2, 0.04 + h + 0.006), (x, cy + d / 2, 0.04 + h + 0.006), (x, cy, 0.04 + h + 0.05)], [(0, 1, 2)], wall, outline=False))
    for i, (ww, y, z) in enumerate(((0.15, cy - d / 2 - 0.068, 0.026), (0.13, cy - d / 2 - 0.09, 0.013))):
        o.append(box("steps%d" % i, (ww, 0.024, z), (0, y, z / 2), stone_m(0x9C9486), bevel=0.002))
    o.append(rod("flagPole", (0, cy, 0.04 + h + 0.056), (0, cy, 0.04 + h + 0.135), 0.003, F.bamboo(), segs=8))
    flag_cloth(o, 0.002, cy, 0.04 + h + 0.133, w=0.055, h=0.032, bands=(0xD8701C,), along="x")
    if step < 2:
        shade_tree(o, -0.236, 0.0, k=0.95, seed=2847)
    gate_posts(o, 0.065)
    return o


def model_playground(step=0):
    """The playground: swept earth with a swing frame and two swings, a slide with its ladder and a see-saw, inside a low wall."""
    rnd = random.Random(2848)
    o = []
    wood, red, yellow = F.wood(0), paint(0xB9442A), paint(0xD9A31F)
    ground(o, rnd, 0.54, 0.50, 0.0)
    boundary(o, rnd, 0.03)
    for sx in (-1, 1):
        o.append(rod("swingLegA", (sx * 0.11, 0.105, 0.0), (sx * 0.11, 0.15, 0.163), 0.0062, wood, segs=10))
        o.append(rod("swingLegB", (sx * 0.11, 0.195, 0.0), (sx * 0.11, 0.15, 0.163), 0.0062, wood, segs=10))
    o.append(rod("swingBar", (-0.125, 0.15, 0.163), (0.125, 0.15, 0.163), 0.0066, wood, segs=10))
    for i, dx in enumerate((-0.05, 0.05)):
        for sx in (-0.017, 0.017):
            o.append(rod("swingRope", (dx + sx, 0.15, 0.16), (dx + sx, 0.15 + (i - 0.5) * 0.02, 0.048), 0.0017, F.rope(), segs=6))
        o.append(box("seat%d" % i, (0.05, 0.022, 0.008), (dx, 0.15 + (i - 0.5) * 0.02, 0.044), yellow, bevel=0.0015))
    o.append(box("slideDeck", (0.054, 0.05, 0.008), (-0.17, -0.09, 0.1), wood, bevel=0.001))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(rod("slideLeg", (-0.17 + sx * 0.022, -0.09 + sy * 0.02, 0.0), (-0.17 + sx * 0.022, -0.09 + sy * 0.02, 0.1), 0.0042, wood, segs=8))
        o.append(rod("ladderRail", (-0.17 + sx * 0.022, -0.065, 0.1), (-0.17 + sx * 0.022, -0.012, 0.0), 0.0036, wood, segs=8))
        o.append(rod("chuteSide", (-0.17 + sx * 0.026, -0.114, 0.112), (-0.17 + sx * 0.026, -0.262, 0.026), 0.004, red, segs=8))
    for k in range(5):
        t = (k + 0.5) / 5
        o.append(box("rung", (0.044, 0.01, 0.005), (-0.17, -0.065 + t * 0.053, 0.1 * (1 - t)), wood))
    o.append(R.poly_mesh("chute", [(-0.194, -0.114, 0.103), (-0.146, -0.114, 0.103), (-0.146, -0.262, 0.017), (-0.194, -0.262, 0.017)], [(0, 1, 2, 3)], B.steel(), outline=False))
    o.append(cyl("seesawBase", 0.016, 0.01, 0.036, (0.08, -0.12, 0.018), F.iron(), segs=4))
    o.append(box("seesawPlank", (0.23, 0.03, 0.008), (0.08, -0.12, 0.048), red, rot=Matrix.Rotation(0.17, 3, "Y"), bevel=0.0015))
    for s in (-1, 1):
        o.append(rod("seesawGrip", (0.08 + s * 0.085, -0.12, 0.048 - s * 0.0146), (0.08 + s * 0.085, -0.12, 0.072 - s * 0.0146), 0.0026, F.iron(), segs=6))
    if step:   # a roundabout and climbing bars
        blue, green = paint(0x2C6AA6), paint(0x3E7E4A)
        cx, cy = 0.185, 0.035
        o.append(cyl("roundBase", 0.012, 0.012, 0.020, (cx, cy, 0.010), F.iron(), segs=14))
        o.append(cyl("roundDeck", 0.056, 0.056, 0.007, (cx, cy, 0.022), blue, segs=36))
        o.append(cyl("roundRim", 0.058, 0.058, 0.004, (cx, cy, 0.0185), yellow, segs=36))
        for k in range(6):
            a = k * math.tau / 6
            px, py = cx + math.cos(a) * 0.046, cy + math.sin(a) * 0.046
            o.append(rod("roundPost", (px, py, 0.024), (px, py, 0.060), 0.0024, yellow, segs=6))
            o.append(rod("roundArm", (px, py, 0.060), (cx, cy, 0.064), 0.0024, yellow, segs=6))
        for x in (-0.075, 0.045):
            for y in (-0.028, 0.028):
                o.append(rod("barsPost", (x, y, 0.0), (x, y, 0.105), 0.0040, green, segs=8))
            o.append(rod("barsEnd", (x, -0.028, 0.105), (x, 0.028, 0.105), 0.0034, green, segs=8))
            for z in (0.035, 0.070):
                o.append(rod("barsStep", (x, -0.028, z), (x, 0.028, z), 0.0026, green, segs=6))
        for y in (-0.028, 0.028):
            o.append(rod("barsRail", (-0.075, y, 0.105), (0.045, y, 0.105), 0.0036, green, segs=8))
        for k in range(1, 7):
            x = -0.075 + k * 0.12 / 7
            o.append(rod("barsRung", (x, -0.028, 0.105), (x, 0.028, 0.105), 0.0026, yellow, segs=6))
    if step > 1:   # a climbing dome, a shade roof with benches for those who watch, and a sandpit
        dx, dy, r = -0.055, -0.170, 0.058
        ring = lambda t, z: [(dx + math.cos(k * math.tau / 8 + t) * math.sqrt(max(0, r * r - z * z)), dy + math.sin(k * math.tau / 8 + t) * math.sqrt(max(0, r * r - z * z)), z * 1.15) for k in range(8)]
        rings = [ring(0.0, 0.0), ring(0.39, 0.026), ring(0.0, 0.046)]
        for low, high in zip(rings, rings[1:]):
            for k in range(8):
                o.append(rod("dome", low[k], high[k], 0.0024, red, segs=6))
                o.append(rod("dome2", low[(k + 1) % 8], high[k], 0.0024, red, segs=6))
                o.append(rod("domeRing", high[k], high[(k + 1) % 8], 0.0024, yellow, segs=6))
        for k in range(8):
            o.append(rod("domeTop", rings[2][k], (dx, dy, r * 1.15), 0.0022, red, segs=6))
        for x in (0.150, 0.235):
            for y in (0.135, 0.225):
                o.append(rod("shadePost", (x, y, 0.0), (x, y, 0.125 if y > 0.2 else 0.110), 0.0044, wood, segs=8))
        o.append(F.tin_sheet("shadeRoof", 0.125, 0.125, 0.123, paint(0x2C6AA6), tilt=math.radians(8), ribs=12, cx=0.192, cy=0.18))
        B.bench(o, 0.192, 0.185, w=0.075, z=0.0)
        for sx, sy, a, b_ in ((0, 0.036, 0.095, 0.007), (0, -0.036, 0.095, 0.007), (0.044, 0, 0.007, 0.066), (-0.044, 0, 0.007, 0.066)):
            o.append(box("pitEdge", (a, b_, 0.014), (-0.195 + sx, 0.185 + sy, 0.007), wood, bevel=0.0012))
        o.append(box("pitSand", (0.084, 0.066, 0.006), (-0.195, 0.185, 0.005), B.mat("pitSand", 0xE2C98E, rough=1.0, grain=0.25, scale=220)))
        o.append(cyl("bucket", 0.007, 0.0095, 0.014, (-0.205, 0.178, 0.014), red, segs=14))
    grass_tufts(o, rnd, ((-0.22, 0.22), (0.2, 0.23), (0.22, -0.23), (-0.23, -0.0), (0.12, 0.04)) if not step else ((0.22, -0.23), (-0.23, -0.0)), blades=10, h=0.022)
    gate_posts(o, 0.055)
    return o


# ---------------------------------------------------------------- the utilities

def utility_ground(o, rnd, h=0.04, w=0.54, d=0.56):
    B.yard(o, rnd, w, d, 0.0)
    boundary(o, rnd, h)
    gate_posts(o, 0.065)


def shed_walls(o, wall_m, cx, y_back, w, d, h, z0, name):
    o.append(box(name + "Back", (w, 0.02, h), (cx, y_back - 0.01, z0 + h / 2), wall_m))
    for sx in (-1, 1):
        o.append(box(name + "Side", (0.02, d, h - 0.001), (cx + sx * (w / 2 - 0.0102), y_back - 0.02 - d / 2, z0 + h / 2), wall_m))


def model_tower():
    """The water tower: a steel tank under a conical lid on four braced concrete legs with a ladder, a pump house at its foot and a
    standpipe with its tap and trough on the street side."""
    rnd = random.Random(2850)
    o = []
    utility_ground(o, rnd)
    leg = F.concrete(2)
    o.append(box("footing", (0.20, 0.20, 0.018), (0, 0.04, 0.009), F.concrete(1), bevel=0.003))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(box("leg", (0.018, 0.018, 0.31), (sx * 0.072, 0.04 + sy * 0.072, 0.17), leg, bevel=0.002))
    for z0, z1 in ((0.03, 0.17), (0.17, 0.31)):
        for sy in (-1, 1):
            y = 0.04 + sy * 0.072
            o.append(rod("brace", (-0.07, y, z0), (0.07, y, z1), 0.0028, F.iron(), segs=6))
            o.append(rod("brace2", (0.07, y + 0.002, z0), (-0.07, y + 0.002, z1), 0.0028, F.iron(), segs=6))
            o.append(rod("tie", (-0.072, y, z1), (0.072, y, z1), 0.0042, leg, segs=8))
        for sx in (-1, 1):
            o.append(rod("tieY", (sx * 0.072, -0.032, z1 - 0.001), (sx * 0.072, 0.112, z1 - 0.001), 0.0042, leg, segs=8))
    o.append(cyl("deck", 0.118, 0.118, 0.012, (0, 0.04, 0.325), leg, segs=40))
    o.append(cyl("tank", 0.103, 0.103, 0.13, (0, 0.04, 0.396), B.mat("towerSteel", 0x7FA2B8, rough=0.5, grain=0.18, scale=40, metal=0.55), segs=48))
    for z in (0.338, 0.376, 0.416, 0.455):
        o.append(cyl("hoop", 0.106, 0.106, 0.006, (0, 0.04, z), F.iron(), segs=48))
    o.append(cyl("lid", 0.115, 0.012, 0.055, (0, 0.04, 0.488), B.mat("towerLid", 0x9A4A30, rough=0.6, grain=0.2, scale=80, metal=0.2), segs=40))
    o.append(ball("finial", 0.01, (0, 0.04, 0.52), B.brass()))
    for s in (-1, 1):
        o.append(rod("ladderRail", (0.115 + s * 0.0, -0.02 + s * 0.018, 0.0), (0.115, -0.02 + s * 0.018, 0.46), 0.0026, F.iron(), segs=6))
    for k in range(17):
        o.append(rod("ladderRung", (0.115, -0.038, 0.025 + k * 0.026), (0.115, -0.002, 0.025 + k * 0.026), 0.0018, F.iron(), segs=5))
    o.append(box("pumpHouse", (0.10, 0.08, 0.072), (-0.14, -0.12, 0.036), lime(0xE6DCC0)))
    flat = []
    flat_roof(flat, 0.10, 0.08, 0.072, 0.0, lime(0xE6DCC0), lip=0.008, over=0.008, t=0.008, name="pumpRoof")
    o += F.moved(flat, -0.14, -0.12, 0.0)
    door(o, -0.14, -0.16, 0.0, 0.032, 0.052, 0x2F5E8A, name="pumpDoor")
    pipe = B.mat("galvPipe", 0x8F979C, rough=0.4, grain=0.2, scale=60, metal=0.8)
    o.append(rod("riser", (-0.076, -0.06, 0.0), (-0.076, -0.03, 0.34), 0.0072, pipe))
    o.append(rod("main", (-0.14, -0.08, 0.03), (-0.076, -0.058, 0.03), 0.0066, pipe))
    o.append(rod("standpipe", (0.20, 0.05, 0.0), (0.20, 0.05, 0.085), 0.0078, pipe))
    o.append(rod("tap", (0.20, 0.05, 0.08), (0.172, 0.036, 0.076), 0.0046, B.brass(), segs=8))
    o.append(box("trough", (0.105, 0.048, 0.022), (0.19, -0.012, 0.011), F.concrete(0), bevel=0.003))
    o.append(box("troughWater", (0.09, 0.034, 0.002), (0.19, -0.012, 0.0226), F.water("troughW", 0x4C7C86)))
    return o


def model_generator(smoking=True):
    """The diesel generator: a tin-roofed shed with the green engine set, its exhaust stack, red diesel drums and a can, the cable out
    to the poles. While it runs a smut of smoke stands over the stack."""
    rnd = random.Random(2851)
    o = []
    utility_ground(o, rnd)
    wall = lime(0xDCCBA0)
    o.append(box("plinth", (0.34, 0.24, 0.03), (-0.02, 0.06, 0.015), F.concrete(1), bevel=0.004))
    o.append(box("shedBack", (0.30, 0.02, 0.13), (-0.02, 0.17, 0.095), wall))
    for sx in (-1, 1):
        o.append(box("shedSide", (0.02, 0.10, 0.129), (-0.02 + sx * 0.14, 0.11, 0.095), wall))
    green = B.mat("engineGreen", 0x2F5E46, rough=0.45, grain=0.2, scale=90, metal=0.35)
    o.append(box("skid", (0.20, 0.11, 0.012), (-0.02, 0.085, 0.036), F.iron(), bevel=0.002))
    o.append(box("engine", (0.17, 0.095, 0.082), (-0.025, 0.088, 0.083), green, bevel=0.012))
    for k in range(9):
        o.append(box("louvre", (0.062, 0.004, 0.005), (-0.07, 0.039, 0.056 + k * 0.0072), B.soot()))
    o.append(box("engineTop", (0.092, 0.066, 0.028), (-0.044, 0.09, 0.136), F.iron(), bevel=0.006))
    o.append(cyl("alternator", 0.034, 0.034, 0.05, (0.082, 0.09, 0.076), green, segs=28, rot=B.lie("x")))
    o.append(box("panel", (0.04, 0.006, 0.034), (0.035, 0.037, 0.092), B.alu(), bevel=0.001))
    for i, c in enumerate((0xB0281C, 0x1F7A42)):
        o.append(ball("lampDot%d" % i, 0.0045, (0.026 + i * 0.018, 0.033, 0.1), paint(c)))
    for sx in (-1, 1):
        o.append(rod("post", (-0.02 + sx * 0.135, 0.062, 0.0), (-0.02 + sx * 0.135, 0.062, 0.177), 0.0055, F.iron(), segs=10))
    o.append(F.tin_sheet("roof", 0.34, 0.14, 0.19, F.tin(), tilt=math.radians(9), ribs=20, cx=-0.02, cy=0.125))
    stack = B.mat("sootSteel", 0x34302C, rough=0.7, grain=0.3, scale=90, metal=0.5)
    o.append(cyl("stack", 0.012, 0.011, 0.27, (0.09, 0.15, 0.295), stack, segs=18))
    o.append(cyl("stackBand", 0.0135, 0.0135, 0.008, (0.09, 0.15, 0.30), F.iron(), segs=18))
    o.append(cyl("stackCap", 0.017, 0.013, 0.018, (0.09, 0.15, 0.43), stack, segs=18))
    if smoking:
        o += B.smoke("genSmoke", (0.09, 0.15, 0.44), 1.0, ((0.004, 0.02, 0.019), (0.016, 0.056, 0.028), (0.038, 0.092, 0.037)), 0.16, 210.0, 2852)
    red = B.mat("dieselDrum", 0x9E2E1E, rough=0.45, grain=0.22, scale=90, metal=0.4)
    for i, (x, y) in enumerate(((-0.18, -0.12), (-0.11, -0.15), (-0.18, -0.20))):
        o.append(cyl("drum%d" % i, 0.032, 0.032, 0.072, (x, y, 0.036), red, segs=32))
        for z in (0.022, 0.05):
            o.append(cyl("drumRib", 0.0338, 0.0338, 0.004, (x, y, z), red, segs=32))
        o.append(cyl("bung", 0.006, 0.006, 0.005, (x + 0.012, y, 0.0735), F.iron(), segs=12))
    o.append(box("fuelCan", (0.032, 0.022, 0.042), (0.10, -0.16, 0.021), paint(0xC9971F), bevel=0.004))
    o.append(rod("canSpout", (0.11, -0.16, 0.042), (0.122, -0.16, 0.058), 0.003, F.iron(), segs=6))
    o.append(rod("cable", (0.13, 0.10, 0.10), (0.20, 0.12, 0.006), 0.0032, B.rubber(), segs=6))
    return o


def model_grid():
    """The grid connection: a lattice pylon with two cross-arms and insulators, the transformer on its plinth, a meter room and a fence."""
    rnd = random.Random(2853)
    o = []
    utility_ground(o, rnd)
    steel = B.mat("pylonSteel", 0x9AA2A6, rough=0.45, grain=0.18, scale=70, metal=0.8)
    ins = B.mat("insulatorBrown", 0x7A3A22, rough=0.25)
    cx, cy = -0.06, 0.06
    def leg(sx, sy, z):
        s = 0.045 - 0.022 * z / 0.52
        return (cx + sx * s, cy + sy * s, z)
    corners = ((-1, -1), (1, -1), (1, 1), (-1, 1))
    for sx, sy in corners:
        o.append(rod("pylonLeg", leg(sx, sy, 0.0), leg(sx, sy, 0.515), 0.0046, steel, segs=8))
    levels = (0.02, 0.12, 0.22, 0.32, 0.42, 0.505)
    for z0, z1 in zip(levels, levels[1:]):
        for (a, b_), (c, d_) in zip(corners, corners[1:] + corners[:1]):
            o.append(rod("lace", leg(a, b_, z0), leg(c, d_, z1), 0.0019, steel, segs=5))
            o.append(rod("lace2", leg(c, d_, z0), leg(a, b_, z1), 0.0019, steel, segs=5))
            o.append(rod("ring", leg(a, b_, z1), leg(c, d_, z1), 0.0024, steel, segs=5))
    for z, w in ((0.50, 0.30), (0.40, 0.22)):
        o.append(box("arm", (w, 0.012, 0.012), (cx, cy, z), steel, bevel=0.001))
        for sx in (-1, 1):
            x = cx + sx * w / 2.2
            for k in range(4):
                o.append(cyl("shed", 0.0092 - 0.0006 * k, 0.0092 - 0.0006 * k, 0.005, (x, cy, z - 0.014 - k * 0.0085), ins, segs=14))
            o.append(rod("wire", (x, cy, z - 0.046), (x + sx * 0.012, cy + 0.17, z - 0.075), 0.0012, B.rubber(), segs=4))
    o.append(box("xfPlinth", (0.17, 0.12, 0.022), (0.14, -0.04, 0.011), F.concrete(1), bevel=0.003))
    xf = B.mat("xfGrey", 0x5E7470, rough=0.5, grain=0.2, scale=90, metal=0.4)
    o.append(box("transformer", (0.096, 0.066, 0.088), (0.14, -0.04, 0.066), xf, bevel=0.006))
    for k in range(7):
        for s in (-1, 1):
            o.append(box("fin", (0.006, 0.014, 0.07), (0.104 + k * 0.012, -0.04 + s * 0.039, 0.064), xf))
    for dx in (-0.03, 0, 0.03):
        o.append(cyl("bushing", 0.005, 0.005, 0.034, (0.14 + dx, -0.04, 0.127), F.iron(), segs=10))
        for k in range(3):
            o.append(cyl("bushRib", 0.0088, 0.0088, 0.0045, (0.14 + dx, -0.04, 0.122 + k * 0.008), ins, segs=12))
    o.append(box("meterShed", (0.08, 0.06, 0.08), (-0.18, -0.12, 0.04), lime(0xE6DCC0)))
    flat = []
    flat_roof(flat, 0.08, 0.06, 0.08, 0.0, lime(0xE6DCC0), lip=0.0, over=0.008, t=0.008, name="meterRoof")
    o += F.moved(flat, -0.18, -0.12, 0.0)
    door(o, -0.18, -0.15, 0.0, 0.03, 0.056, 0x4A5A62, name="meterDoor")
    b = R.Batch("fence")
    for x0, y0, x1, y1 in ((-0.23, 0.23, 0.23, 0.23), (-0.23, -0.20, 0.23, -0.20), (-0.23, -0.20, -0.23, 0.23)):
        n = 12
        for i in range(n + 1):
            p = Vector((x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n, 0))
            F.stick(b, F.iron(), p, p + Vector((0, 0, 0.052)), 0.0026, segs=6)
        for z in (0.018, 0.034, 0.048):
            F.stick(b, steel, (x0, y0, z), (x1, y1, z), 0.0011, segs=4)
    o += b.objects()
    return o


def model_drains():
    """The drains: a brick-lined channel down the plot under stone cover slabs and iron gratings, two manholes and a covered settling pit."""
    rnd = random.Random(2854)
    o = []
    utility_ground(o, rnd, h=0.03)
    for sx in (-1, 1):
        bricks(o, rnd, ((sx * 0.05, -0.25, sx * 0.05, 0.25),), 0.0, 0.042, thick=0.022, name="lining%d" % (sx > 0))
    o.append(box("bed", (0.078, 0.50, 0.002), (0, 0, 0.0058), F.water("drainWater", 0x3E5C52)))
    stone = F.concrete(2)
    for i, y in enumerate((-0.205, -0.105, 0.105, 0.205)):
        o.append(box("slab%d" % i, (0.132, 0.068, 0.015), (0, y, 0.0505), stone, bevel=0.003, rot_z=(i % 2 - 0.5) * 0.03))
    for i, y in enumerate((-0.05, 0.05)):
        for s in (-1, 1):
            o.append(box("grateEnd", (0.108, 0.008, 0.008), (0, y + s * 0.033, 0.047), F.iron()))
        for k in range(8):
            o.append(box("grateBar", (0.0055, 0.064, 0.0075), (-0.049 + k * 0.014, y, 0.0475), F.iron()))
    for i, x in enumerate((-0.17, 0.17)):
        y = -0.12 + 0.24 * i
        o.append(cyl("manholeRim", 0.042, 0.042, 0.012, (x, y, 0.006), F.concrete(1), segs=32))
        o.append(cyl("manholeLid", 0.031, 0.031, 0.005, (x, y, 0.014), F.iron(), segs=32))
        for k in (-1, 0, 1):
            o.append(box("lidRib", (0.046, 0.005, 0.002), (x, y + k * 0.012, 0.0172), F.iron()))
    bricks(o, rnd, ((-0.22, 0.12, -0.06, 0.12), (-0.22, 0.24, -0.06, 0.24), (-0.22, 0.136, -0.22, 0.224), (-0.06, 0.136, -0.06, 0.224)), 0.0, 0.032, thick=0.02, name="pit")
    o.append(box("pitCover", (0.15, 0.11, 0.012), (-0.14, 0.18, 0.038), stone, bevel=0.003))
    grass_tufts(o, rnd, ((0.2, 0.2), (0.17, -0.2), (-0.2, -0.2), (-0.16, 0.02)), blades=10, h=0.022)
    return o


def model_collection(yard=None, step=0):
    """The collection post: a tiled shed with a counter, green and blue bins, the collector's handcart and the sorted heap behind a screen.
    With the recycling yard (US-330) three sorting bays take the screen's place along the front: "building" half up, "done" heaped, with bales."""
    rnd = random.Random(2855)
    o = []
    utility_ground(o, rnd)
    wall = lime(0xDCCBA0)
    o.append(box("plinth", (0.26, 0.20, 0.025), (-0.08, 0.12, 0.0125), F.concrete(1), bevel=0.004))
    o.append(box("shedBack", (0.24, 0.02, 0.11), (-0.08, 0.20, 0.08), wall))
    for sx in (-1, 1):
        o.append(box("shedSide", (0.02, 0.159, 0.109), (-0.08 + sx * 0.11, 0.11, 0.08), wall))
    roof = []
    F.tiled_roof(roof, rnd, 0.26, 0.20, 0.052, 0.0, 0.02, rows=6, cols=15)
    o += F.moved(roof, -0.08, 0.12, 0.138)
    for x in (-0.185, 0.025):
        o.append(rod("post", (x, 0.035, 0.0), (x, 0.035, 0.138), 0.0055, F.wood(0), segs=10))
    o.append(box("counter", (0.14, 0.04, 0.046), (-0.08, 0.045, 0.048), F.wood(1), bevel=0.002))
    o.append(box("counterTop", (0.15, 0.048, 0.006), (-0.08, 0.045, 0.074), F.wood(2), bevel=0.001))
    for i, (x, hexv) in enumerate(((0.09, 0x2F6E34), (0.15, 0x275A94), (0.21, 0x2F6E34))):
        m = B.mat("bin%x" % hexv, hexv, rough=0.5, grain=0.16, scale=90)
        o.append(cyl("bin%d" % i, 0.022, 0.026, 0.07, (x, 0.025, 0.035), m, segs=28))
        o.append(cyl("binRim%d" % i, 0.029, 0.029, 0.007, (x, 0.025, 0.0725), m, segs=28))
        o.append(ball("binLid%d" % i, 0.026, (x, 0.025, 0.076), m, scale=(1, 1, 0.3)))
    o.append(box("cartBed", (0.14, 0.074, 0.006), (0.14, -0.10, 0.052), F.wood(2), bevel=0.001))
    for s in (-1, 1):
        o.append(box("cartSide", (0.14, 0.005, 0.028), (0.14, -0.10 + s * 0.0362, 0.068), F.wood(1)))
        o.append(box("cartEnd", (0.005, 0.066, 0.027), (0.14 + s * 0.068, -0.10, 0.0675), F.wood(1)))
        B.wheel(o, "cartWheel%d" % s, 0.15, -0.10 + s * 0.047, 0.033, 0.033, spokes=10)
        o.append(rod("cartShaft", (0.072, -0.10 + s * 0.024, 0.056), (0.0, -0.10 + s * 0.016, 0.004), 0.0034, F.wood(0), segs=8))
    b = R.Batch("cartLoad")
    F.heap(b, rnd, F.mats("sorted", 0x8A7A52, 0x5E6A4A, 0x9A8A6A, 0x6A5A3E, rough=1.0, scale=200), 0.14, -0.10, 0.058, 0.056, 0.026, 0.026, 220, 0.006)
    if not yard:
        F.heap(b, rnd, F.mats("sorted", 0x8A7A52, 0x5E6A4A, 0x9A8A6A, 0x6A5A3E, rough=1.0, scale=200), -0.12, -0.215, 0.004, 0.072, 0.032, 0.03, 420, 0.0065)
    o += b.objects()
    if yard:
        sorting_bays(o, rnd, yard == "done")
        if step:   # a tin roof over the bays
            for x in (-0.236, -0.09, 0.057):
                for y, z in ((-0.240, 0.108), (-0.130, 0.126)):
                    o.append(rod("bayPost", (x, y, 0.0), (x, y, z), 0.0048, F.wood(0), segs=8))
            o.append(F.tin_sheet("bayRoof", 0.325, 0.150, 0.124, F.tin(), tilt=math.radians(9), ribs=26, cx=-0.09, cy=-0.185))
        if step > 1:   # a tall baling shed at the back: a blue tin roof on steel posts, the press under it and the bales it made
            green = B.mat("pressGreen", 0x2F6E46, rough=0.45, grain=0.18, scale=90, metal=0.3)
            for x in (0.075, 0.255):
                for y, z in ((0.075, 0.205), (0.250, 0.232)):
                    o.append(box("balePost", (0.009, 0.009, z), (x, y, z / 2), B.steel(), bevel=0.001))
            o.append(F.tin_sheet("baleRoof", 0.225, 0.215, 0.226, paint(0x2C6AA6), tilt=math.radians(9), ribs=22, cx=0.165, cy=0.1625))
            o.append(box("press", (0.070, 0.064, 0.120), (0.205, 0.200, 0.060), green, bevel=0.004))
            o.append(box("pressMouth", (0.046, 0.004, 0.034), (0.205, 0.167, 0.040), B.soot()))
            o.append(box("pressHead", (0.052, 0.046, 0.030), (0.205, 0.200, 0.134), paint(0xD9A31F), bevel=0.003))
            for i in range(9):
                hexv = (0xB49868, 0xD8CCAA, 0x8C9296, 0x6AA474)[(i * 5 + i // 3) % 4]
                o.append(box("stack%d" % i, (0.044, 0.040, 0.036), (0.095 + (i % 3) * 0.047, 0.115, 0.018 + (i // 3) * 0.037), B.mat("bale%x" % hexv, hexv, rough=0.95, grain=0.35, scale=160), bevel=0.006))
        return o
    for k in range(15):
        x = -0.215 + k * 0.0136
        o.append(rod("screenPole", (x, -0.178, 0.0), (x, -0.178, 0.052 + (k % 3) * 0.003), 0.0044, F.bamboo(), segs=8))
    for z in (0.016, 0.04):
        o.append(rod("screenRail", (-0.222, -0.1835, z), (-0.018, -0.1835, z), 0.0028, F.bamboo(), segs=8))
    return o


def sorting_bays(o, rnd, done):
    """Three brick bays, open to the front: paper, metal and glass; bales stacked beside the shed once it works."""
    edges = (-0.232, -0.137, -0.042, 0.053)
    h = 0.05 if done else 0.026
    bricks(o, rnd, ((edges[0], -0.135, edges[-1], -0.135),), 0.0, h, thick=0.016, name="bayBack")
    for i, x in enumerate(edges):
        bricks(o, rnd, ((x, -0.235, x, -0.148),), 0.0, h * (1.0 if done else (0.5, 1.0, 0.75, 0.5)[i]), thick=0.016, name="bayWall%d" % i)
    if not done:
        bricks(o, rnd, ((0.095, -0.215, 0.195, -0.215), (0.095, -0.193, 0.195, -0.193)), 0.0, 0.034, thick=0.018, name="stack")
        for k in range(5):
            o.append(rod("timber", (-0.04, -0.075 + k * 0.014, 0.008), (0.05, -0.075 + k * 0.014, 0.008), 0.0065, F.wood(k % 3), segs=8))
        b = R.Batch("sand")
        F.heap(b, rnd, F.mats("yardSand", 0xD2B478, 0xC4A46A, 0xDCC28A, rough=1.0, scale=220), 0.02, 0.0, 0.004, 0.05, 0.04, 0.038, 500, 0.0055)
        o += b.objects()
        return
    b = R.Batch("bays")
    for i, cols in enumerate(((0xD8CCAA, 0xB49868, 0xE8E0CC, 0x8E7048), (0x8C9296, 0x6A6E70, 0x9A5A38, 0xB6BCC0), (0x3E7A4A, 0x2E6A62, 0x6AA474, 0x8A6A2A))):
        F.heap(b, rnd, F.mats("bay%d" % i, *cols, rough=0.55 if i else 1.0, scale=180), (edges[i] + edges[i + 1]) / 2, -0.19, 0.004, 0.036, 0.036, 0.038, 260, 0.0085)
    o += b.objects()
    cord = F.wood(0)
    for i, (x, y, z, hexv) in enumerate(((0.105, -0.205, 0.022, 0xB49868), (0.172, -0.205, 0.022, 0xD8CCAA), (0.205, -0.15, 0.022, 0x8C9296), (0.138, -0.205, 0.066, 0xC4AA7A))):
        m = B.mat("bale%x" % hexv, hexv, rough=0.95, grain=0.35, scale=160)
        o.append(box("bale%d" % i, (0.056, 0.042, 0.044), (x, y, z), m, bevel=0.008, rot_z=(i % 2 - 0.5) * 0.08))
        for dx in (-0.014, 0.014):
            o.append(box("cord%d" % i, (0.0035, 0.0445, 0.0465), (x + dx, y, z), cord, rot_z=(i % 2 - 0.5) * 0.08))


def model_enlarging(scaffold):
    """What stands by a public building while it is enlarged and stays open (US-346), drawn over the building's own picture: bricks, sand and cement outside the
    front wall, clear of whatever fills the yard, and for the walled buildings scaffolding along the end wall."""
    rnd = random.Random(2862)
    b, end = R.Batch("enlarging"), []
    if scaffold:
        turned = R.Batch("endScaffold")
        F.scaffold(turned, rnd, (-0.10, 0.0, 0.10), (0.0,), 0.27, (0.09, 0.17, 0.25), planks=(0.17,))
        end = turned.objects()
        turn = Matrix.Translation((-0.305, 0.16, 0.0)) @ Matrix.Rotation(math.radians(-90), 4, "Z")
        for ob in end:
            ob.matrix_world = turn @ ob.matrix_world
    F.building_litter(b, rnd, -0.05, 0.08, -0.325)
    F.cement_bags(b, rnd, -0.15, -0.325)
    return end + b.objects()


# ---------------------------------------------------------------- install

def install(render, samples, animals, ground_mod, farm, business):
    """Returns (sprites, bases): the builders by name, and for each the recorded picture whose frame it is held to (its own)."""
    global R, S, A, G, F, B
    R, S, A, G, F, B = render, samples, animals, ground_mod, farm, business
    village = R.BUILDING_SCALE * R.VILLAGE_SCALE
    sprites = {}

    def put(name, fn, scale=village, facing=None):
        def build():
            objs = R.group(fn(), scale=scale)
            return objs if facing is None else R.refit(objs, R.FACINGS[facing])
        sprites[name] = build

    for variant, facings in ((0, "se"), (1, "e"), (2, "s")):
        for f in facings:
            put("village_house_%d_%s" % (variant, f), lambda v=variant: model_house(v), facing=f)
    for name, fn, f in (("grocery", model_grocery, "s"), ("chemist", model_chemist, "e"), ("dealer", model_dealer, "e"),
                        ("tea_stall", model_tea_stall, "s"), ("temple", model_temple, "e"), ("council_hall", model_council_hall, "s"),
                        ("dairy", model_dairy, "e")):
        put("village_%s_%s" % (name, f), fn, facing=f)
    for kind, fn in (("school", model_school), ("clinic", model_clinic), ("quarters", model_quarters)):
        put("village_%s_e" % kind, lambda fn=fn: fn("done"), facing="e")
        put("village_%s_building_e" % kind, lambda fn=fn: fn("building"), facing="e")
    for kind, fn in (("police", model_police), ("fire", model_fire)):
        put("village_%s_e" % kind, lambda fn=fn: fn("done"), facing="e")
        put("village_%s_building_e" % kind, lambda fn=fn: fn("building"), facing="e")
    for kind, fn in (("treatment", model_treatment), ("sewage", model_sewage)):
        put("village_%s_e" % kind, lambda fn=fn: fn("done"), facing="e")
        put("village_%s_building_e" % kind, lambda fn=fn: fn("building"), facing="e")
    put("village_embankment_e", lambda: model_embankment("done"), facing="e")
    put("village_embankment_building_e", lambda: model_embankment("building"), facing="e")
    put("village_secondary_e", lambda: model_secondary("done"), facing="e")
    put("village_secondary_building_e", lambda: model_secondary("building"), facing="e")
    for name, fn in (("watchman", model_watchman), ("hall", model_hall), ("playground", model_playground), ("tower", model_tower),
                     ("grid", model_grid), ("drains", model_drains), ("collection", model_collection)):
        put("village_%s_e" % name, fn, facing="e")
    for f in ("s", "e"):   # it faces its road: along the map's rows or its columns
        put("village_watch_post_%s" % f, lambda: model_watch_post("done"), facing=f)
        put("village_watch_post_building_%s" % f, lambda: model_watch_post("building"), facing=f)
    put("village_generator_e", lambda: model_generator(True), facing="e")
    put("village_generator_off_e", lambda: model_generator(False), facing="e")
    put("village_recycling_e", lambda: model_collection("done"), facing="e")
    put("village_recycling_building_e", lambda: model_collection("building"), facing="e")
    for name, fn, steps in (("hall", lambda n: model_hall(n), 2), ("playground", lambda n: model_playground(n), 2), ("police", lambda n: model_police("done", n), 2),
                            ("recycling", lambda n: model_collection("done", n), 2), ("clinic", lambda n: model_clinic("done", n), 1), ("secondary", lambda n: model_secondary("done", n), 1),
                            ("treatment", lambda n: model_treatment("done", n), 1), ("sewage", lambda n: model_sewage("done", n), 1)):   # enlarged where they stand (US-346, spec 047 §3.5)
        for n in range(1, steps + 1):
            put("village_%s_%d_e" % (name, n), lambda fn=fn, n=n: fn(n), facing="e")
    put("village_enlarging_e", lambda: model_enlarging(True), facing="e")
    put("village_enlarging_yard_e", lambda: model_enlarging(False), facing="e")
    put("village_pond", model_pond, scale=1.0)
    put("village_handpump", model_handpump, scale=1.3)
    for kind, glyph in PLOTS.items():
        put("place_%s_plot" % kind, lambda glyph=glyph: glyph_board([], glyph), scale=R.BUILDING_SCALE / 1.2)
    bases = {name: (None if name.startswith(("village_embankment", "village_watch_post")) or name in ("place_embankment_plot", "place_solar_plot", "place_college_plot", "place_hospital_plot", "place_mall_plot", "place_it_plot", "place_export_plot") else name) for name in sprites}
    for name in sprites:   # an enlarged building keeps its first picture's anchor and may reach past its frame
        if name.endswith(("_1_e", "_2_e")) and name.startswith("village_") and "house" not in name:
            bases[name] = "village_collection_e" if "recycling" in name else name[:-4] + "_e"
    bases["village_enlarging_e"] = bases["village_enlarging_yard_e"] = "village_hall_e"
    bases.update({"village_recycling_e": "village_collection_e", "village_recycling_building_e": "village_collection_e"})  # on the post's acre
    return sprites, bases
