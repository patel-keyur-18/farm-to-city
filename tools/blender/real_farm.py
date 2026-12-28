"""
US-278 (spec 032 §3.10): your farm, realistic: the houses, huts, sheds, stores, wells, irrigation and the cattle yard.

Built at the old models' places and measures (render.py), so every picture keeps its size and anchor (AC-1). What reads as one flat
shape in the toon art is built from its parts: straw by the strand, walls brick by brick, tin as corrugated sheet, roof tiles one by
one. The canal's water is the river's material (real_ground.py): it drifts along +x, west to east, and one acre's loop meets the next.
Used by render_real.py.
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

R = S = A = G = None

SOLAR_TILT, SOLAR_Z = 40.0, 0.085   # the panel's tilt (the founder's front thatch slopes about 42 degrees) and its middle above its anchor


# ---------------------------------------------------------------- materials (principled, each with a fine grain)

def mat(name, hexv, rough=0.9, grain=0.16, scale=160.0, metal=0.0, coat=0.0):
    return A.surface("farm_" + name, hexv, rough=rough, metal=metal, grain=grain, grain_scale=scale, coat=coat)


def mats(name, *hexes, **kw):
    return [mat("%s%d" % (name, i), h, **kw) for i, h in enumerate(hexes)]


def straws():
    return mats("straw", 0xC9A24E, 0xB28A3C, 0xD9B866, 0x9C7632, rough=0.75, grain=0.1, scale=300.0)


def old_thatch():
    return mats("thatch", 0xA8864A, 0x8F7040, 0xBD9C5C, 0x77592F, rough=0.85, grain=0.1, scale=300.0)


def brick_mats():
    return mats("brick", 0xA9502F, 0x98472A, 0xB75E3A, 0x8A422A, rough=0.92, grain=0.22, scale=240.0)


def mortar():
    return mat("mortar", 0xB9A88E, rough=1.0, grain=0.2, scale=300.0)


def wood(shade=0):
    return mat("wood%d" % shade, (0x7C5132, 0x5C3B24, 0x9A7048)[shade], rough=0.75, grain=0.3, scale=90.0)


def bamboo():
    return mat("bamboo", 0xB99456, rough=0.6, grain=0.2, scale=120.0)


def rope():
    return mat("rope", 0xCDB184, rough=0.95, grain=0.2, scale=400.0)


def concrete(shade=0):
    return mat("concrete%d" % shade, (0xB4AC9E, 0x968E82, 0xCBC3B4)[shade], rough=0.95, grain=0.2, scale=130.0)


def iron():
    return mat("iron", 0x45484D, rough=0.45, grain=0.18, scale=200.0, metal=0.7)


def steel():
    return mat("steel", 0xAEB4BA, rough=0.35, grain=0.08, scale=200.0, metal=0.85)


def water(name="stillWater", hexv=0x3C6A70):
    """Still water: dark and glassy, so the sky's blue shows on it."""
    return mat(name, hexv, rough=0.05, grain=0.06, scale=60.0)


def clay():
    return mat("clay", 0xA2502C, rough=0.7, grain=0.16, scale=180.0)


def mud(shade=0):
    return mat("mud%d" % shade, (0xB98A5C, 0x94694A, 0xC9A072)[shade], rough=1.0, grain=0.22, scale=110.0)


# ---------------------------------------------------------------- parts

def stick(b, m, p0, p1, r0, r1=None, segs=5):
    """A straw, a stalk, a rope or a twig from p0 to p1."""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    if d.length < 1e-5:
        return
    b.cone(m, r0, r0 if r1 is None else r1, d.length, Matrix.Translation(p0) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4(), segs=segs)


def rod(name, p0, p1, r, m, segs=10):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    return R.cylinder(name, r, r, d.length, tuple((p0 + p1) / 2), m, segs=segs, rot=d.to_track_quat("Z", "Y").to_matrix(), smooth=True, outline=False)


def brick_wall(b, rnd, x0, y0, x1, y1, z0, z1, thick=0.018, course=0.0105, length=0.028, ragged=False):
    """Bricks laid in staggered courses from (x0, y0) to (x1, y1), on a mortar core. ragged: the top courses stop unevenly (a wall going up)."""
    a, c = Vector((x0, y0, 0)), Vector((x1, y1, 0))
    d = c - a
    run, angle = d.length, math.atan2(d.y, d.x)
    turn = Matrix.Rotation(angle, 4, "Z")
    core_top = z0 + (z1 - z0) * (0.6 if ragged else 1.0) - 0.002
    mid = (a + c) / 2
    b.box(mortar(), (run - 0.004, thick - 0.004, max(0.002, core_top - z0)), Matrix.Translation((mid.x, mid.y, (z0 + core_top) / 2)) @ turn)
    bricks = brick_mats()
    rows = int(round((z1 - z0) / course))
    for row in range(rows):
        offset = (row % 2) * length / 2
        t = -offset
        while t < run - 0.002:
            lo, hi = max(0.0, t), min(run, t + length)
            t += length
            if hi - lo < 0.006:
                continue
            if ragged and row > rows * 0.55 and rnd.random() < (row / rows - 0.45):
                continue
            p = a + d.normalized() * ((lo + hi) / 2)
            b.box(bricks[rnd.randrange(4)], (hi - lo - 0.0016, thick + rnd.uniform(-0.001, 0.001), course - 0.0018),
                  Matrix.Translation((p.x, p.y, z0 + course * (row + 0.5))) @ turn)


def brick_stack(b, rnd, x, y, columns=3, rows=3, angle=0.0):
    bricks = brick_mats()
    for i in range(rows):
        for j in range(columns - (i == rows - 1)):
            b.box(bricks[rnd.randrange(4)], (0.046, 0.023, 0.016),
                  Matrix.Translation((x + (j + (i == rows - 1) * 0.5 - (columns - 1) / 2) * 0.049, y + rnd.uniform(-0.002, 0.002), 0.009 + i * 0.017))
                  @ Matrix.Rotation(angle + rnd.uniform(-0.07, 0.07), 4, "Z"))


def heap(b, rnd, ms, cx, cy, z, rx, ry, h, n, size, flat=0.55):
    """A loose heap of grains, clods or chips over a dome."""
    for _ in range(n):
        a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1))
        x, y = cx + math.cos(a) * rx * t, cy + math.sin(a) * ry * t
        zz = z + h * math.sqrt(max(0.0, 1 - t * t)) * rnd.uniform(0.75, 1.05)
        b.sphere(rnd.choice(ms), size * rnd.uniform(0.6, 1.35), Matrix.Translation((x, y, zz)), scale=(1.15, 1.0, flat), segs=6, rings=4)


def loose(b, rnd, ms, cx, cy, z, rx, ry, n, length, r=0.0011, lift=0.006):
    """Straws or chopped stalks lying about."""
    for _ in range(n):
        a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1))
        p = Vector((cx + math.cos(a) * rx * t, cy + math.sin(a) * ry * t, z + rnd.uniform(0, lift)))
        h = rnd.uniform(0, math.tau)
        stick(b, rnd.choice(ms), p, p + Vector((math.cos(h), math.sin(h), rnd.uniform(-0.12, 0.2))) * length * rnd.uniform(0.6, 1.2), r, r * 0.4, segs=3)


def thatch_slope(b, rnd, ms, e0, e1, r1, r0, courses, spread, strand=0.0016):
    """One face of a thatched roof from its eave (e0 to e1) up to its ridge (r0 to r1): courses of straws laid down the slope, each course
    lapping the one below, with a ragged edge at the eave."""
    e0, e1, r0, r1 = Vector(e0), Vector(e1), Vector(r0), Vector(r1)
    for c in range(courses):
        t0, t1 = c / courses, min(1.0, (c + 1.55) / courses)
        left, right = e0.lerp(r0, t0), e1.lerp(r1, t0)
        n = max(3, int((right - left).length / spread))
        for i in range(n):
            u = (i + rnd.random()) / n
            low = left.lerp(right, u)
            high = e0.lerp(r0, t1).lerp(e1.lerp(r1, t1), min(1.0, max(0.0, u + rnd.uniform(-0.02, 0.02))))
            drop = (low - high) * rnd.uniform(-0.06, 0.14 if c == 0 else 0.06)
            lift = Vector((0, 0, 0.004 + rnd.uniform(0, 0.004)))
            stick(b, ms[(c + (rnd.random() < 0.3) * rnd.randrange(1, 4)) % len(ms)], low + drop + lift, high + lift * 0.3, strand * rnd.uniform(0.7, 1.35), strand * 0.35, segs=3)


def thatch_cone(b, rnd, ms, z0, r0, z1, courses, per, strand=0.0016):
    """A round thatched roof: straws in courses from the eave (radius r0 at z0) to the point at z1."""
    for c in range(courses):
        t0, t1 = c / courses, min(0.995, (c + 1.6) / courses)
        n = max(10, int(per * (1 - t0)))
        for i in range(n):
            a = (i + rnd.random()) * math.tau / n
            lo = (r0 * (1 - t0)) * rnd.uniform(0.97, 1.07 if c == 0 else 1.03)
            hi = r0 * (1 - t1)
            p0 = (math.cos(a) * lo, math.sin(a) * lo, z0 + (z1 - z0) * t0 + rnd.uniform(-0.004, 0.006))
            a2 = a + rnd.uniform(-0.05, 0.05)
            p1 = (math.cos(a2) * hi, math.sin(a2) * hi, z0 + (z1 - z0) * t1 + 0.004)
            stick(b, ms[(c + (rnd.random() < 0.3) * rnd.randrange(1, 4)) % len(ms)], p0, p1, strand * rnd.uniform(0.7, 1.35), strand * 0.35, segs=3)


def tin_sheet(name, w, d, z, m, tilt=0.0, ribs=26, amp=0.0042, cx=0.0, cy=0.0, rot_z=0.0):
    """A corrugated galvanised sheet w (along x) by d, its ridges running down y."""
    nx, ny = ribs * 6, 6
    bm = bmesh.new()
    grid = [[bm.verts.new((-w / 2 + w * i / nx, -d / 2 + d * j / ny, amp * math.sin(i / nx * ribs * math.tau))) for j in range(ny + 1)] for i in range(nx + 1)]
    for i in range(nx):
        for j in range(ny):
            bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
    bm.transform(Matrix.Translation((cx, cy, z)) @ Matrix.Rotation(rot_z, 4, "Z") @ Matrix.Rotation(tilt, 4, "X"))
    return R.obj_from_bm(name, bm, m, outline=False)


def tin():
    return mat("tin", 0x9DA6AA, rough=0.42, grain=0.2, scale=38.0, metal=0.75)


def rusty():
    return mat("rustyTin", 0x93603F, rough=0.75, grain=0.4, scale=70.0, metal=0.25)


def pot(name, x, y, z=0.0, r=0.022):
    return [R.sphere(name, r, (x, y, z + r * 0.9), clay(), scale=(1, 1, 0.9), segs=20, rings=14, outline=False),
            R.cylinder(name + "neck", r * 0.42, r * 0.52, r * 0.42, (x, y, z + r * 1.85), clay(), segs=18, smooth=True, outline=False),
            R.cylinder(name + "lip", r * 0.55, r * 0.55, r * 0.10, (x, y, z + r * 2.06), clay(), segs=18, smooth=True, outline=False),
            R.cylinder(name + "mouth", r * 0.38, r * 0.38, r * 0.06, (x, y, z + r * 2.10), mat("potDark", 0x2A1A10), segs=14, outline=False)]


def charpai(x, y, along=0.13, across=0.06, angle=0.0, quilt=True):
    """A rope cot: turned legs, a wooden frame, the rope woven both ways, a folded quilt at one end."""
    o = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(R.cylinder("cotLeg", 0.0042, 0.0034, 0.036, (sx * (along / 2 - 0.005), sy * (across / 2 - 0.004), 0.018), wood(0), segs=10, outline=False))
        o.append(R.box("cotEnd", (0.006, across, 0.006), (sx * (along / 2 - 0.005), 0, 0.037), wood(0), outline=False))
        o.append(R.box("cotSide", (along, 0.006, 0.006), (0, sx * (across / 2 - 0.004), 0.037), wood(0), outline=False))
    for k in range(13):
        o.append(R.box("weaveA", (0.0017, across - 0.008, 0.0016), (-along / 2 + 0.012 + k * (along - 0.024) / 12, 0, 0.0395), rope(), outline=False))
    for k in range(7):
        o.append(R.box("weaveB", (along - 0.012, 0.0017, 0.0016), (0, -across / 2 + 0.008 + k * (across - 0.016) / 6, 0.041), rope(), outline=False))
    if quilt:
        o.append(R.box("quilt", (along * 0.34, across * 0.74, 0.011), (along * 0.25, 0, 0.047), mat("quilt", 0x9E3A36, rough=0.95, scale=500), bevel=0.004, outline=False))
        o.append(R.box("quiltStripe", (along * 0.08, across * 0.745, 0.0112), (along * 0.25, 0, 0.0472), mat("quiltStripe", 0xCFA140, rough=0.95), outline=False))
    return R.group(o + [], rot_z=angle) if x == 0 and y == 0 else moved(R.group(o, rot_z=angle), x, y)


def moved(objs, x, y, z=0.0):
    for o in objs:
        o.matrix_world = Matrix.Translation((x, y, z)) @ o.matrix_world
    return objs


def plank_door(name, x, y, z, w, h, paint, face="y"):
    """A plank door in a frame: boards with gaps, two battens, a handle. y: the wall's face (the door stands just proud of it, towards -y)."""
    m = mat(name + "paint", paint, rough=0.7, grain=0.3, scale=80.0)
    o = [R.box(name + "frame", (w + 0.016, 0.008, h + 0.012), (x, y - 0.001, z + 0.006), wood(1), outline=False),
         R.box(name + "gap", (w, 0.006, h), (x, y - 0.004, z), mat("doorGap", 0x1D2A30), outline=False)]
    boards = 5
    for i in range(boards):
        o.append(R.box(name + "board%d" % i, (w / boards - 0.0012, 0.005, h - 0.002), (x - w / 2 + (i + 0.5) * w / boards, y - 0.007, z), m, bevel=0.0006, outline=False))
    for dz in (-h * 0.28, h * 0.28):
        o.append(R.box(name + "batten%d" % (dz > 0), (w - 0.004, 0.0035, 0.007), (x, y - 0.0108, z + dz), m, outline=False))
    o.append(R.sphere(name + "handle", 0.0028, (x + w * 0.3, y - 0.012, z), mat("brass", 0xC79A36, rough=0.35, metal=0.9), segs=10, rings=6, outline=False))
    return o


def leaves(name, cx, cy, cz, rx, rz, hexes, n, length, width, seed):
    """A small bush built leaf by leaf."""
    rnd = random.Random(seed)
    b = R.Batch(name)
    ms = [mat("%sLeaf%d" % (name, i), h, rough=0.65, grain=0.12, scale=200) for i, h in enumerate(hexes)]
    for i in range(n):
        a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1))
        R.leaf(b, ms[i % len(ms)], cx + math.cos(a) * rx * t * 0.8, cy + math.sin(a) * rx * t * 0.8, cz + rnd.uniform(-rz, rz) * (1 - t * 0.5),
               length * rnd.uniform(0.7, 1.2), width, a, rnd.uniform(0.0, 0.9))
    return b.objects()


def sack(name, x, y, z, angle=0.0, hexv=0xB4915F):
    """A filled jute sack lying down, tied at its neck."""
    jute = mat("jute%x" % hexv, hexv, rough=1.0, grain=0.35, scale=420.0)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=20, radius=1.0)
    for v in bm.verts:                                                       # a sphere pushed out towards a pillow's corners
        c = v.co.copy()
        v.co = Vector((0.030 * math.copysign(abs(c.x) ** 0.55, c.x), 0.0175 * math.copysign(abs(c.y) ** 0.6, c.y),
                       0.0132 * math.copysign(abs(c.z) ** 0.75, c.z)))
    o = [R.obj_from_bm(name, bm, jute, smooth=True, outline=False),
         R.box(name + "seam", (0.046, 0.0012, 0.0006), (-0.002, 0, 0.0133), rope(), outline=False),
         R.cylinder(name + "neck", 0.007, 0.011, 0.014, (0.031, 0, 0.002), jute, segs=12, rot=Matrix.Rotation(math.radians(90), 3, "Y"), outline=False),
         R.cylinder(name + "tie", 0.0085, 0.0085, 0.003, (0.030, 0, 0.002), rope(), segs=12, rot=Matrix.Rotation(math.radians(90), 3, "Y"), outline=False)]
    return moved(R.group(o, rot_z=angle), x, y, z)


def scaffold(b, rnd, xs, ys, top, rails, planks=()):
    """Bamboo scaffolding: uprights at every (x, y), rails along x at each height, lashed with rope where they cross."""
    bam = bamboo()
    for y in ys:
        for x in xs:
            lean = rnd.uniform(-0.004, 0.004)
            stick(b, bam, (x, y, 0.0), (x + lean, y, top * rnd.uniform(0.97, 1.05)), 0.0044, 0.0036, segs=8)
        for z in rails:
            stick(b, bam, (min(xs) - 0.02, y - 0.006, z), (max(xs) + 0.02, y - 0.006, z + rnd.uniform(-0.004, 0.004)), 0.0033, 0.003, segs=7)
            for x in xs:
                for k in (-1, 1):
                    stick(b, rope(), (x - 0.006, y - 0.010, z - 0.006 * k), (x + 0.006, y - 0.010, z + 0.006 * k), 0.0012, segs=4)
    for z in planks:
        for k in range(3):
            b.box(wood(2), (max(xs) - min(xs) + 0.02, 0.011, 0.005), Matrix.Translation(((min(xs) + max(xs)) / 2, min(ys) - 0.004 - k * 0.012, z + 0.004)))


def building_litter(b, rnd, bx, sx, y):
    """What waits at a house going up: a stack of bricks and a heap of sand."""
    brick_stack(b, rnd, bx, y, 3, 3)
    sand = mats("sand", 0xBE9656, 0xAE8749, 0xCBA566, rough=1.0, scale=400.0)
    b.sphere(sand[0], 0.043, Matrix.Translation((sx, y, 0.0)), scale=(1.15, 1.0, 0.66), segs=24, rings=16)
    heap(b, rnd, sand, sx, y, 0.003, 0.055, 0.047, 0.027, 700, 0.0018, flat=0.7)


# ---------------------------------------------------------------- houses and huts

def model_hut():
    """The founder's home: a lime-washed mud house on a plinth, brick showing where the lime has fallen, a teal plank door, a hipped roof of
    old thatch laid straw by straw with a bound ridge, pots by the door and a charpai."""
    rnd = random.Random(281)
    lime = mat("hutLime", 0xD9C29A, rough=0.97, grain=0.14, scale=70.0)
    o = [R.box("plinth", (0.50, 0.38, 0.04), (0, 0, 0.02), mud(1), bevel=0.008, outline=False),
         R.box("walls", (0.44, 0.32, 0.19), (0, 0, 0.135), lime, bevel=0.004, outline=False),
         R.box("skirt", (0.446, 0.326, 0.034), (0, 0, 0.056), mud(0), bevel=0.002, outline=False)]
    b = R.Batch("hutPatch")
    brick_wall(b, rnd, -0.215, -0.1605, -0.165, -0.1605, 0.073, 0.115, thick=0.004, ragged=True)
    brick_wall(b, rnd, 0.15, -0.1605, 0.205, -0.1605, 0.073, 0.104, thick=0.004, ragged=True)
    brick_wall(b, rnd, 0.2205, -0.12, 0.2205, -0.05, 0.073, 0.12, thick=0.004, ragged=True)
    o += b.objects()
    o += plank_door("hutDoor", 0.07, -0.160, 0.105, 0.078, 0.128, 0x3E7C8C)
    o.append(R.box("lintel", (0.12, 0.022, 0.016), (0.07, -0.166, 0.186), wood(0), outline=False))
    o.append(R.box("window", (0.07, 0.008, 0.06), (-0.11, -0.161, 0.155), mat("windowDark", 0x1E140D), outline=False))
    for dz in (-0.032, 0.032):
        o.append(R.box("winRail%d" % (dz > 0), (0.082, 0.016, 0.008), (-0.11, -0.164, 0.155 + dz), wood(0), outline=False))
    for i in range(-2, 3):
        o.append(rod("bar%d" % i, (-0.11 + i * 0.015, -0.166, 0.127), (-0.11 + i * 0.015, -0.166, 0.185), 0.0022, wood(1), segs=8))
    o.append(R.box("window2", (0.008, 0.07, 0.06), (0.222, 0.02, 0.155), mat("windowDark", 0x1E140D), outline=False))
    for i in range(5):
        o.append(rod("beam%d" % i, (-0.18 + i * 0.09, -0.155, 0.224), (-0.18 + i * 0.09, -0.192, 0.224), 0.0075, wood(0), segs=10))
    straw = old_thatch()
    ov, z0, z1, ridge = 0.062, 0.222, 0.425, 0.20
    w2, d2 = 0.22 + ov, 0.16 + ov
    o.append(R.hip_roof("underRoof", 0.44, 0.32, z1 - z0 - 0.018, ridge, z0 + 0.006, straw[3], overhang=ov - 0.012, outline=False))
    b = R.Batch("hutThatch")
    corners = [(-w2, -d2, z0), (w2, -d2, z0), (w2, d2, z0), (-w2, d2, z0)]
    ends = [(-ridge / 2, 0, z1), (ridge / 2, 0, z1)]
    for e0, e1, r1, r0 in ((corners[0], corners[1], ends[1], ends[0]), (corners[1], corners[2], ends[1], ends[1]),
                           (corners[2], corners[3], ends[0], ends[1]), (corners[3], corners[0], ends[0], ends[0])):
        thatch_slope(b, rnd, straw, e0, e1, r1, r0, 9, 0.0036)
    for i in range(150):                                                     # the ridge: straws bent over it
        x = rnd.uniform(-ridge / 2 - 0.012, ridge / 2 + 0.012)
        for side in (-1, 1):
            stick(b, straw[rnd.randrange(3)], (x, 0, z1 + 0.012), (x + rnd.uniform(-0.01, 0.01), side * 0.035, z1 - 0.022), 0.0016, 0.0006, segs=3)
    stick(b, wood(1), (-ridge / 2 - 0.02, 0, z1 + 0.016), (ridge / 2 + 0.02, 0, z1 + 0.016), 0.005, segs=8)
    for x in (-0.07, 0.0, 0.07):
        for side in (-1, 1):
            stick(b, rope(), (x, 0, z1 + 0.023), (x, side * 0.036, z1 - 0.018), 0.0022, segs=5)
    o += b.objects()
    o.append(R.box("step", (0.12, 0.05, 0.02), (0.07, -0.215, 0.01), mud(1), bevel=0.004, outline=False))
    o += pot("pot1", 0.165, -0.215) + pot("pot2", 0.20, -0.198, r=0.017)
    o += charpai(-0.165, -0.228, along=0.15, across=0.065)
    return R.group(o, scale=R.BUILDING_SCALE)


# ---------------------------------------------------------------- the founder's home, step by step (spec 034 §3.3, US-290)

def roof_tiles():
    return mats("homeTile", 0xA9502F, 0x964426, 0xB86038, 0x8E3F22, rough=0.78, grain=0.22, scale=200)


def tile_slope(o, rnd, x0, x1, y_eave, z_eave, y_top, z_top, rows, cols, tiles, name="leanTile"):
    """One slope of half-round country tiles (khaprail), from the eave (y_eave, z_eave) up to (y_top, z_top), towards +y, as tiled_roof lays them."""
    run, rise = y_top - y_eave, z_top - z_eave
    pitch, slope = math.atan2(rise, run), math.hypot(rise, run)
    width = (x1 - x0) / cols
    o.append(R.poly_mesh(name + "Under", [(x0, y_eave, z_eave - 0.004), (x1, y_eave, z_eave - 0.004), (x1, y_top, z_top - 0.004), (x0, y_top, z_top - 0.004)],
                         [(0, 1, 2, 3)], tiles[1], outline=False))
    for j in range(rows):
        t = (j + 0.5) / rows
        for i in range(cols):
            x = x0 + (i + 0.5) * width
            o.append(R.cylinder(name, width * 0.5, width * 0.42, slope / rows * 1.22,
                                (x + rnd.uniform(-0.001, 0.001), y_eave + run * t, z_eave + rise * t + 0.002),
                                tiles[rnd.randrange(len(tiles))], segs=10, smooth=True, outline=False,
                                rot=(Matrix.Rotation(pitch, 3, "X") @ Matrix.Rotation(math.radians(-90), 3, "X"))))


def barred_window(o, name, x, y, z, w, h, face="y"):
    """A small window: dark opening, a wooden frame and iron bars; face y (front) or x (the right side)."""
    dark = mat("windowDark", 0x1E140D)
    if face == "y":
        o.append(R.box(name, (w, 0.008, h), (x, y - 0.001, z), dark, outline=False))
        for dz in (-h / 2, h / 2):
            o.append(R.box(name + "rail", (w + 0.012, 0.014, 0.008), (x, y - 0.004, z + dz), wood(0), outline=False))
        for i in range(1, 5):
            o.append(rod(name + "bar", (x - w / 2 + i * w / 5, y - 0.006, z - h / 2), (x - w / 2 + i * w / 5, y - 0.006, z + h / 2), 0.0018, iron(), segs=6))
    else:
        o.append(R.box(name, (0.008, w, h), (x + 0.001, y, z), dark, outline=False))
        for dz in (-h / 2, h / 2):
            o.append(R.box(name + "rail", (0.014, w + 0.012, 0.008), (x + 0.004, y, z + dz), wood(0), outline=False))
        for i in range(1, 5):
            o.append(rod(name + "bar", (x + 0.006, y - w / 2 + i * w / 5, z - h / 2), (x + 0.006, y - w / 2 + i * w / 5, z + h / 2), 0.0018, iron(), segs=6))


def gable_ends(o, x_half, y0, y1, z, rise, over, m):
    """The two wall triangles under a gable roof whose ridge runs along x."""
    d2 = (y1 - y0) / 2
    cy = (y0 + y1) / 2
    for sx in (-1, 1):
        x = sx * (x_half + 0.003)
        o.append(R.poly_mesh("gableEnd", [(x, y0, z - 0.001), (x, y1, z - 0.001), (x, cy, z + rise * d2 / (d2 + over) - 0.002)], [(0, 1, 2)], m, outline=False))


def model_home_khaprail():
    """Step 1 (the Hamlet): the mud house rebuilt and lime-washed fresh, under a roof of half-round clay tiles (khaprail) on a gable, with a tiled
    verandah on three posts across the front where the charpai stands."""
    rnd = random.Random(290)
    lime = mat("khapLime", 0xE6D3AE, rough=0.97, grain=0.12, scale=70.0)
    tiles = roof_tiles()
    w, d, cy = 0.46, 0.30, 0.02
    fy = cy - d / 2
    o = [R.box("plinth", (0.52, 0.47, 0.04), (0, -0.015, 0.02), mud(1), bevel=0.008, outline=False),
         R.box("walls", (w, d, 0.20), (0, cy, 0.14), lime, bevel=0.004, outline=False),
         R.box("skirt", (w + 0.006, d + 0.006, 0.034), (0, cy, 0.056), mud(0), bevel=0.002, outline=False)]
    o += plank_door("khapDoor", 0.07, fy, 0.106, 0.078, 0.13, 0x3E7C8C)
    o.append(R.box("lintel", (0.12, 0.022, 0.016), (0.07, fy - 0.006, 0.19), wood(0), outline=False))
    barred_window(o, "winF", -0.11, fy, 0.15, 0.07, 0.06)
    barred_window(o, "winS", w / 2, cy, 0.15, 0.07, 0.06, face="x")
    over, rise, z = 0.05, 0.16, 0.24
    roof = []
    tiled_roof(roof, rnd, w, d, rise, 0.0, over, rows=8, cols=22)
    o += moved(roof, 0, cy, z)
    gable_ends(o, w / 2, fy, cy + d / 2, z, rise, over, lime)
    # the verandah: posts on the plinth's front, a tiled lean-to from under the main eave
    vy = -0.225
    for k, x in enumerate((-0.22, 0.0, 0.22)):
        o.append(R.box("post%d" % k, (0.016, 0.016, 0.15), (x, vy, 0.115), wood(1), bevel=0.002, outline=False))
        o.append(R.box("postFoot%d" % k, (0.026, 0.026, 0.012), (x, vy, 0.046), R.toon("stone", 0x9C9283), outline=False))
    o.append(R.box("beam", (0.47, 0.016, 0.016), (0, vy, 0.196), wood(0), outline=False))
    tile_slope(o, rnd, -0.245, 0.245, vy - 0.035, 0.192, fy - over + 0.01, 0.238, 4, 22, tiles)
    for i in range(6):
        x = -0.22 + i * 0.088
        o.append(rod("rafter%d" % i, (x, vy - 0.02, 0.19), (x, fy, 0.232), 0.0035, wood(1), segs=8))
    o += pot("pot1", 0.17, -0.247) + pot("pot2", 0.205, -0.232, r=0.017)
    o += charpai(-0.13, -0.185, along=0.15, across=0.065)
    return R.group(o, scale=R.BUILDING_SCALE)


def model_home_pucca():
    """Step 2 (the Village): a pucca house of red brick laid in lime mortar, pointed and left bare, on a plastered plinth; a flat roof with a
    parapet of pierced brick, a deep verandah on four plastered piers, a green door, grilled windows under sunshades, and the black water tank."""
    rnd = random.Random(291)
    w, d, cy = 0.46, 0.30, 0.03
    fy = cy - d / 2
    plaster = mat("homePlaster", 0xECE3D0, rough=0.95, grain=0.1, scale=80.0)
    slab = R.toon("homeSlab", 0xD8CDB8)
    o = [R.box("plinth", (0.53, 0.48, 0.05), (0, -0.015, 0.025), concrete(1), bevel=0.004, outline=False),
         R.box("core", (w - 0.03, d - 0.03, 0.21), (0, cy, 0.155), mortar(), outline=False)]
    b = R.Batch("homeBrick")
    x0, x1, y0, y1 = -w / 2, w / 2, fy, cy + d / 2
    for (ax, ay, bx, by) in ((x0, y0, -0.03, y0), (0.11, y0, x1, y0), (x1, y0, x1, y1), (x0, y1, x1, y1), (x0, y0, x0, y1)):
        brick_wall(b, rnd, ax, ay, bx, by, 0.05, 0.26, thick=0.02)
    brick_wall(b, rnd, -0.03, y0, 0.11, y0, 0.205, 0.26, thick=0.02)          # over the door
    o += b.objects()
    o += plank_door("puccaDoor", 0.04, fy, 0.127, 0.084, 0.15, 0x3F7A45)
    for k, x in enumerate((-0.15, 0.17)):
        barred_window(o, "win%d" % k, x, fy - 0.01, 0.16, 0.07, 0.07)
        o.append(R.box("chhajja%d" % k, (0.1, 0.036, 0.008), (x, fy - 0.022, 0.208), slab, outline=False))
    barred_window(o, "winS", w / 2 + 0.01, cy, 0.16, 0.07, 0.07, face="x")
    o.append(R.box("roof", (w + 0.02, d + 0.02, 0.018), (0, cy, 0.269), slab, bevel=0.002, outline=False))
    # the verandah: a slab on four piers
    vy = -0.215
    o.append(R.box("verandahFloor", (0.5, 0.1, 0.004), (0, vy + 0.02, 0.052), R.toon("homeFloor", 0xB9A58A), outline=False))
    for k, x in enumerate((-0.225, -0.075, 0.075, 0.225)):
        o.append(R.box("pier%d" % k, (0.026, 0.026, 0.168), (x, vy, 0.136), plaster, bevel=0.002, outline=False))
    o.append(R.box("verandahSlab", (0.5, 0.11, 0.016), (0, vy + 0.03, 0.228), slab, bevel=0.002, outline=False))
    o.append(R.box("verandahFascia", (0.5, 0.006, 0.026), (0, vy - 0.026, 0.222), plaster, outline=False))
    # the parapet: plastered posts with pierced brick (jaali) between, and a coping
    zp = 0.278
    posts = set()                                                            # one post at each corner (two coincident boxes render black)
    for (ax, ay, bx, by) in ((x0 - 0.01, y0 - 0.01, x1 + 0.01, y0 - 0.01), (x1 + 0.01, y0 - 0.01, x1 + 0.01, y1 + 0.01),
                             (x0 - 0.01, y1 + 0.01, x1 + 0.01, y1 + 0.01), (x0 - 0.01, y0 - 0.01, x0 - 0.01, y1 + 0.01)):
        a, c = Vector((ax, ay, 0)), Vector((bx, by, 0))
        dv = c - a
        n = max(2, int(dv.length / 0.05))
        ang = math.atan2(dv.y, dv.x)
        for i in range(n + 1):
            p = a + dv * (i / n)
            if (round(p.x, 4), round(p.y, 4)) in posts:
                continue
            posts.add((round(p.x, 4), round(p.y, 4)))
            o.append(R.box("parapetPost", (0.014, 0.014, 0.04), (p.x, p.y, zp + 0.02), plaster, outline=False))
        for i in range(n):
            for row in range(2):
                for k in range(3):
                    t = (i + (k + 0.5 + 0.5 * (row % 2)) / 3.5) / n
                    p = a + dv * t
                    o.append(R.box("jaali", (0.012, 0.01, 0.008), (p.x, p.y, zp + 0.012 + row * 0.014), brick_mats()[rnd.randrange(4)],
                                   rot_z=ang, outline=False))
        mid = (a + c) / 2
        o.append(R.box("coping", (dv.length + 0.014, 0.02, 0.006), (mid.x, mid.y, zp + 0.043), plaster, rot_z=ang, outline=False))
    for cxx in (x0 - 0.01, x1 + 0.01):                                       # the corners' caps, where the copings meet
        for cyy in (y0 - 0.01, y1 + 0.01):
            o.append(R.box("copingCorner", (0.024, 0.024, 0.008), (cxx, cyy, zp + 0.044), plaster, outline=False))
    tank = mat("tank", 0x26282B, rough=0.55, grain=0.1)
    o.append(R.cylinder("tank", 0.032, 0.032, 0.05, (0.15, cy + 0.07, 0.303), tank, segs=28, smooth=True, outline=False))
    o.append(R.cylinder("tankLid", 0.012, 0.012, 0.006, (0.15, cy + 0.07, 0.331), tank, segs=16, outline=False))
    o.append(rod("downPipe", (x1 + 0.012, fy + 0.02, 0.27), (x1 + 0.012, fy + 0.02, 0.05), 0.0042, mat("pvc", 0x7D858C, rough=0.5), segs=10))
    o.append(R.box("step", (0.13, 0.05, 0.025), (0.04, -0.27, 0.0125), concrete(1), bevel=0.003, outline=False))
    o += pot("pot1", 0.2, -0.205) + pot("pot2", 0.165, -0.19, r=0.017)
    o += charpai(-0.14, -0.185, along=0.15, across=0.065)
    return R.group(o, scale=R.BUILDING_SCALE)


def model_home_haveli():
    """Step 3 (the Township): a haveli, two storeys of ochre lime plaster round an open courtyard: a tall arched gate with a studded double door,
    jharokhas on carved brackets across the upper floor, cream bands at each floor, a parapet of kangura merlons, a chhatri at each front
    corner, and the tulsi on its platform in the courtyard."""
    rnd = random.Random(292)
    ochre = mat("haveliOchre", 0xD49A5A, rough=0.96, grain=0.12, scale=70.0)
    cream = mat("haveliCream", 0xEFE2C6, rough=0.95, grain=0.1, scale=80.0)
    stone = mat("haveliStone", 0xB79C7A, rough=0.97, grain=0.2, scale=120.0)
    dark = mat("windowDark", 0x1E140D)
    w, d, cy, wing = 0.52, 0.46, 0.03, 0.13
    x0, x1, y0, y1 = -w / 2, w / 2, cy - d / 2, cy + d / 2
    g, u = 0.055, 0.21            # ground floor from the plinth, the upper floor's sill
    top = 0.39
    o = [R.box("plinth", (w + 0.05, d + 0.07, 0.055), (0, cy - 0.01, 0.0275), stone, bevel=0.005, outline=False),
         R.box("court", (w - 2 * wing, d - 2 * wing, 0.004), (0, cy, g + 0.002), R.toon("courtFloor", 0xC9B38E), outline=False)]
    # four wings round the courtyard
    for name, (cx, cyy, sx, sy) in (("front", (0, y0 + wing / 2, w, wing)), ("back", (0, y1 - wing / 2, w, wing)),
                                     ("left", (x0 + wing / 2, cy, wing, d - 2 * wing)), ("right", (x1 - wing / 2, cy, wing, d - 2 * wing))):
        o.append(R.box(name, (sx, sy, top - g), (cx, cyy, (g + top) / 2), ochre, outline=False))
        # bands and dado stand out only on the outer faces; the pieces meet at the joins and never overlap (overlapping faces render black)
        for z, hh, out, m in ((u - 0.012, 0.016, 0.004, cream), (top - 0.004, 0.014, 0.004, cream), (g + 0.015, 0.03, 0.003, stone)):
            if name in ("front", "back"):
                dy = -out if name == "front" else out
                o.append(R.box(name + "trim", (sx + 2 * out, sy + out, hh), (cx, cyy + dy / 2, z), m, outline=False))
            else:
                dx = -out if name == "left" else out
                o.append(R.box(name + "trim", (sx + out, sy, hh), (cx + dx / 2, cyy, z), m, outline=False))
    iw, idp, out, hh, z = w - 2 * wing, d - 2 * wing, 0.004, 0.014, top - 0.004  # the top band round the courtyard's inner faces
    for sy in (-1, 1):
        o.append(R.box("courtTrim", (iw, out, hh), (0, cy + sy * (idp / 2 - out / 2), z), cream, outline=False))
        o.append(R.box("courtTrim", (out, idp - 2 * out, hh), (sy * (iw / 2 - out / 2), cy, z), cream, outline=False))
    for sx in (-1, 1):                                                       # one skin over each side wall, across the wings' joins
        o.append(R.box("sideSkin", (0.002, d, top - g - 0.004), (sx * (w / 2 + 0.001), cy, (g + top) / 2), ochre, outline=False))
    # the courtyard's inner faces: dark doorways and a cream band
    for k, x in enumerate((-0.06, 0.06)):
        o.append(R.box("innerDoor%d" % k, (0.04, 0.004, 0.08), (x, y1 - wing - 0.002, g + 0.04), dark, outline=False))
    o.append(R.box("chabutara", (0.05, 0.05, 0.035), (0, cy, g + 0.0175), cream, bevel=0.004, outline=False))
    o += leaves("tulsiH", 0, cy, g + 0.06, 0.02, 0.02, (0x3F8A3A, 0x5FA34A, 0x2F6E30), 44, 0.014, 0.008, 292)
    # the gate: a tall arch with a studded double door
    gw, gh = 0.1, 0.16
    o.append(R.box("gateFrame", (gw + 0.04, 0.012, u - g), (0, y0 - 0.004, (g + u) / 2), cream, outline=False))  # up to the jharokha over it
    door = mat("haveliDoor", 0x5A3A22, rough=0.7, grain=0.3, scale=80.0)
    brass = mat("brass", 0xC79A36, rough=0.35, metal=0.9)
    for sx in (-1, 1):
        o.append(R.box("gateLeaf%d" % sx, (gw / 2 - 0.003, 0.008, gh), (sx * gw / 4, y0 - 0.012, g + gh / 2), door, bevel=0.001, outline=False))
        for row in range(5):
            for col in range(2):
                o.append(R.sphere("stud", 0.0028, (sx * (0.012 + col * 0.022), y0 - 0.017, g + 0.02 + row * 0.03), brass, segs=8, rings=5, outline=False))
    # ground-floor windows: small, arched, barred
    for x in (-0.18, -0.105, 0.105, 0.18):
        o.append(R.box("gWin", (0.034, 0.006, 0.05), (x, y0 - 0.002, g + 0.085), dark, outline=False))
        o.append(R.cylinder("gWinArch", 0.017, 0.017, 0.006, (x, y0 - 0.002, g + 0.11), dark, segs=20, rot=Matrix.Rotation(math.radians(90), 3, "X"), outline=False))
        for i in range(1, 4):
            o.append(rod("gBar", (x - 0.017 + i * 0.0085, y0 - 0.006, g + 0.06), (x - 0.017 + i * 0.0085, y0 - 0.006, g + 0.115), 0.0013, iron(), segs=5))
    # jharokhas: boxes out on brackets, each with three arched openings and a little curved roof
    for k, x in enumerate((-0.15, 0.0, 0.15)):
        jy = y0 - 0.028
        jw = 0.09 if k == 1 else 0.075
        o.append(R.box("jBase%d" % k, (jw + 0.012, 0.05, 0.012), (x, jy + 0.008, u + 0.006), cream, bevel=0.002, outline=False))
        for sx in (-1, 1):
            o.append(R.box("jBracket", (0.008, 0.03, 0.03), (x + sx * jw * 0.35, jy + 0.012, u - 0.016), cream, outline=False,
                           rot=Matrix.Rotation(math.radians(35), 3, "X")))
        o.append(R.box("jBody%d" % k, (jw, 0.042, 0.11), (x, jy + 0.006, u + 0.067), ochre, outline=False))
        for i in range(3):
            ox = x + (i - 1) * jw / 3
            o.append(R.box("jOpen", (jw / 3 - 0.012, 0.004, 0.06), (ox, jy - 0.016, u + 0.058), dark, outline=False))
            o.append(R.cylinder("jArch", jw / 6 - 0.006, jw / 6 - 0.006, 0.004, (ox, jy - 0.016, u + 0.088), dark, segs=16,
                                rot=Matrix.Rotation(math.radians(90), 3, "X"), outline=False))
        o.append(R.box("jCornice%d" % k, (jw + 0.014, 0.05, 0.008), (x, jy + 0.004, u + 0.126), cream, outline=False))
        o.append(R.sphere("jRoof%d" % k, 1.0, (x, jy + 0.006, u + 0.13), cream, scale=(jw / 2 + 0.004, 0.027, 0.022), segs=24, rings=10, outline=False))
        o.append(R.cylinder("jFinial", 0.0035, 0.0015, 0.016, (x, jy + 0.006, u + 0.16), brass, segs=8, outline=False))
    # side windows on the right
    for yy in (cy - 0.12, cy, cy + 0.12):
        o.append(R.box("sWinG", (0.006, 0.034, 0.05), (x1 + 0.002, yy, g + 0.085), dark, outline=False))
        o.append(R.box("sWinU", (0.006, 0.034, 0.06), (x1 + 0.002, yy, u + 0.06), dark, outline=False))
        o.append(R.box("sShade", (0.022, 0.05, 0.006), (x1 + 0.012, yy, u + 0.1), cream, outline=False))
    # kangura merlons round the parapet, a cornice under them
    for name, (cx, cyy, sx, sy) in (("front", (0, y0 + wing / 2, w, wing)), ("back", (0, y1 - wing / 2, w, wing)),
                                     ("left", (x0 + wing / 2, cy, wing, d - 2 * wing)), ("right", (x1 - wing / 2, cy, wing, d - 2 * wing))):
        o.append(R.box(name + "roof", (sx - 0.004, sy - 0.004, 0.004), (cx, cyy, top + 0.003), R.toon("roofLime", 0xD9CDB5), outline=False))
    merlons = set()
    for (ax, ay, bx, by) in ((x0, y0, x1, y0), (x1, y0, x1, y1), (x0, y1, x1, y1), (x0, y0, x0, y1),
                             (x0 + wing, y0 + wing, x1 - wing, y0 + wing), (x1 - wing, y0 + wing, x1 - wing, y1 - wing),
                             (x0 + wing, y1 - wing, x1 - wing, y1 - wing), (x0 + wing, y0 + wing, x0 + wing, y1 - wing)):
        a, c = Vector((ax, ay, 0)), Vector((bx, by, 0))
        dv = c - a
        n = max(2, int(dv.length / 0.024))
        ang = math.atan2(dv.y, dv.x)
        for i in range(n + 1):
            p = a + dv * (i / n)
            if (round(p.x, 4), round(p.y, 4)) in merlons:                    # one merlon at each corner (two coincident render black)
                continue
            merlons.add((round(p.x, 4), round(p.y, 4)))
            o.append(R.box("kangura", (0.012, 0.01, 0.018), (p.x, p.y, top + 0.012), cream, rot_z=ang, outline=False))
            o.append(R.sphere("kanguraTop", 0.0068, (p.x, p.y, top + 0.022), cream, scale=(1, 0.8, 1.2), segs=8, rings=5, outline=False))
    # a chhatri at each front corner: four pillars and a dome
    for sx in (-1, 1):
        ccx, ccy = sx * (w / 2 - 0.035), y0 + 0.035
        o.append(R.box("chhatriBase", (0.06, 0.06, 0.01), (ccx, ccy, top + 0.005), cream, outline=False))
        for px in (-1, 1):
            for py in (-1, 1):
                o.append(R.cylinder("chhatriPillar", 0.004, 0.004, 0.05, (ccx + px * 0.022, ccy + py * 0.022, top + 0.035), cream, segs=8, outline=False))
        o.append(R.box("chhatriSlab", (0.064, 0.064, 0.008), (ccx, ccy, top + 0.062), cream, outline=False))
        o.append(R.sphere("chhatriDome", 0.03, (ccx, ccy, top + 0.066), cream, scale=(1, 1, 0.9), segs=24, rings=12, outline=False))
        o.append(R.cylinder("chhatriFinial", 0.004, 0.0015, 0.02, (ccx, ccy, top + 0.104), brass, segs=8, outline=False))
    o.append(R.box("step", (0.15, 0.05, 0.03), (0, y0 - 0.06, 0.015), stone, bevel=0.003, outline=False))
    o += pot("pot1", 0.11, y0 - 0.05) + pot("pot2", 0.14, y0 - 0.04, r=0.017)
    o += charpai(-0.17, y0 - 0.06, along=0.13, across=0.06)
    return R.group(o, scale=R.BUILDING_SCALE * 0.88)   # on the pucca's footprint: clear of the well and the acre's back edge (map never cramped)


def model_home_bungalow():
    """Step 4 (the Town, spec 037 3.7): a modern concrete bungalow, two storeys in white with a sandstone panel, wide glazed windows under thin
    sunshades, a car porch with a balcony over it, a lawn with flower beds behind a low boundary wall and an iron gate."""
    rnd = random.Random(323)
    box, toon, cyl = R.box, R.toon, R.cylinder
    white = mat("bungalowWhite", 0xF2EEE4, rough=0.92, grain=0.08, scale=90.0)
    stone = mat("bungalowStone", 0xB57A55, rough=0.95, grain=0.28, scale=55.0)
    slab, cap = toon("bungalowSlab", 0xD9D2C4), toon("bungalowCap", 0x8C4F38)
    glass = mat("glass", 0x31505E, rough=0.06, grain=0.05, scale=40.0, metal=0.55)
    frame = mat("bungalowFrame", 0x4A3426, rough=0.6, grain=0.2, scale=80.0)
    drive = concrete(1)
    fy = -0.06                                        # the front of the ground floor
    o = [box("plot", (0.56, 0.52, 0.006), (0, -0.02, 0.003), toon("lawn", 0x7DA64A), outline=False),
         box("drive", (0.155, 0.22, 0.004), (0.185, -0.17, 0.008), drive, outline=False),
         box("path", (0.05, 0.22, 0.004), (-0.05, -0.17, 0.008), toon("path", 0xCDBFA4), outline=False),
         box("plinth", (0.38, 0.27, 0.04), (-0.07, 0.07, 0.026), concrete(0), bevel=0.004, outline=False)]
    o.append(box("ground", (0.35, 0.24, 0.155), (-0.075, 0.07, 0.122), white, outline=False))
    o.append(box("stonePanel", (0.085, 0.008, 0.32), (-0.195, fy - 0.004, 0.2), stone, outline=False))
    o.append(box("firstSlab", (0.38, 0.27, 0.016), (-0.07, 0.07, 0.207), slab, bevel=0.002, outline=False))
    o.append(box("upper", (0.33, 0.21, 0.14), (-0.085, 0.085, 0.285), white, outline=False))
    o.append(box("roof", (0.37, 0.25, 0.016), (-0.08, 0.08, 0.363), slab, bevel=0.002, outline=False))
    o.append(box("parapetF", (0.37, 0.012, 0.03), (-0.08, -0.039, 0.386), white, outline=False))
    o.append(box("parapetB", (0.37, 0.012, 0.03), (-0.08, 0.199, 0.386), white, outline=False))
    for sx in (-0.259, 0.099):
        o.append(box("parapetS", (0.012, 0.226, 0.03), (sx, 0.08, 0.386), white, outline=False))
    o.append(box("copeF", (0.376, 0.018, 0.006), (-0.08, -0.039, 0.404), cap, outline=False))
    o.append(box("mumty", (0.1, 0.08, 0.075), (-0.17, 0.14, 0.408), white, outline=False))   # the stair's room on the roof
    o.append(box("mumtyRoof", (0.115, 0.095, 0.01), (-0.17, 0.14, 0.45), slab, outline=False))
    tank = mat("tank", 0x26282B, rough=0.55, grain=0.1)
    o.append(cyl("tank", 0.03, 0.03, 0.046, (0.04, 0.14, 0.397), tank, segs=28, smooth=True, outline=False))

    def window(name, x, y, z, ww, hh, panes=3):
        o.append(box(name + "glass", (ww, 0.006, hh), (x, y - 0.002, z), glass, outline=False))
        for k in range(panes + 1):
            o.append(box(name + "mullion", (0.005, 0.009, hh + 0.006), (x - ww / 2 + k * ww / panes, y - 0.004, z), frame, outline=False))
        for dz in (-hh / 2, hh / 2):
            o.append(box(name + "rail", (ww + 0.008, 0.009, 0.005), (x, y - 0.004, z + dz), frame, outline=False))
        o.append(box(name + "shade", (ww + 0.03, 0.032, 0.006), (x, y - 0.016, z + hh / 2 + 0.016), slab, outline=False))

    o += plank_door("bungalowDoor", -0.05, fy, 0.109, 0.075, 0.13, 0x6B3E22)
    o.append(box("canopy", (0.11, 0.05, 0.01), (-0.05, fy - 0.022, 0.186), slab, outline=False))
    window("winG", 0.047, fy, 0.122, 0.085, 0.085)
    window("winU0", -0.07, -0.02, 0.285, 0.11, 0.082, panes=4)
    window("winStone", -0.195, fy - 0.008, 0.29, 0.05, 0.1, panes=2)
    window("winStoneG", -0.195, fy - 0.008, 0.125, 0.05, 0.075, panes=2)
    o += plank_door("bungalowBalconyDoor", 0.052, -0.02, 0.268, 0.048, 0.105, 0x6B3E22)
    # the car porch on the right, its roof a balcony for the upper floor
    o.append(box("porchSlab", (0.17, 0.19, 0.016), (0.18, -0.05, 0.204), slab, bevel=0.002, outline=False))
    o.append(box("porchFascia", (0.174, 0.006, 0.03), (0.18, -0.146, 0.204), stone, outline=False))
    for x in (0.112, 0.25):
        o.append(box("porchColumn", (0.022, 0.022, 0.2), (x, -0.13, 0.1), white, bevel=0.002, outline=False))
    o.append(rod("railTop", (0.1, -0.138, 0.262), (0.262, -0.138, 0.262), 0.004, iron(), segs=8))
    o.append(rod("railSide", (0.262, -0.138, 0.262), (0.262, 0.04, 0.262), 0.004, iron(), segs=8))
    for i in range(10):
        o.append(rod("baluster", (0.1 + i * 0.018, -0.138, 0.215), (0.1 + i * 0.018, -0.138, 0.262), 0.0017, iron(), segs=6))
    for i in range(1, 10):
        o.append(rod("balusterS", (0.262, -0.138 + i * 0.019, 0.215), (0.262, -0.138 + i * 0.019, 0.262), 0.0017, iron(), segs=6))
    # the boundary wall, its gates at the drive and the path
    wall, coping = white, cap
    y0, y1, x0, x1, hh = -0.28, 0.24, -0.28, 0.28, 0.05
    for name, cx, cy, sx, sy in (("back", 0, y1, x1 - x0, 0.016), ("left", x0, (y0 + y1) / 2, 0.016, y1 - y0 - 0.016), ("right", x1, (y0 + y1) / 2, 0.016, y1 - y0 - 0.016),
                                 ("frontL", -0.179, y0, 0.202, 0.016), ("frontM", 0.043, y0, 0.122, 0.016), ("frontR", 0.2745, y0, 0.011, 0.016)):
        o.append(box(name, (sx, sy, hh), (cx, cy, hh / 2 + 0.006), wall, outline=False))
        o.append(box(name + "cap", (sx + 0.004, sy + 0.006, 0.008), (cx, cy, hh + 0.01), coping, outline=False))
    for x in (-0.074, -0.022, 0.108, 0.262):
        o.append(box("gatePost", (0.022, 0.022, 0.078), (x, y0, 0.045), stone, outline=False))
        o.append(box("gateCap", (0.028, 0.028, 0.008), (x, y0, 0.088), coping, outline=False))
    for a, b_ in ((-0.063, -0.033), (0.12, 0.251)):
        for z in (0.02, 0.058):
            o.append(rod("gateRail", (a, y0, z), (b_, y0, z), 0.0025, iron(), segs=6))
        n = max(2, int((b_ - a) / 0.014))
        for i in range(n + 1):
            o.append(rod("gateBar", (a + (b_ - a) * i / n, y0, 0.012), (a + (b_ - a) * i / n, y0, 0.066), 0.0016, iron(), segs=5))
    # flower beds along the front wall and by the left wall, pots at the door
    for k, (x, y) in enumerate(((-0.235, -0.235), (-0.175, -0.24), (-0.115, -0.238), (0.02, -0.24), (-0.245, -0.17), (-0.248, -0.11))):
        o += leaves("bed%d" % k, x, y, 0.025, 0.028, 0.02, (0x3F8A3A, 0x5FA34A, 0x2F6E30), 30, 0.016, 0.009, 323 + k)
        o.append(R.sphere("bloom", 0.006, (x + rnd.uniform(-0.012, 0.012), y - 0.008, 0.043), toon("bloom%d" % (k % 3), (0xD9483B, 0xE7A52C, 0xC85A9A)[k % 3]), segs=8, rings=6, outline=False))
    o += pot("pot1", -0.115, -0.09, r=0.018) + pot("pot2", 0.015, -0.088, r=0.015)
    return R.group(o, scale=R.BUILDING_SCALE * 0.9)   # on the pucca's footprint: clear of the well and the acre's back edge (map never cramped)


def home_site(model, seed, span, top, front, litter, scale=1.0):
    """A home step going up round the old home (spec 034 §3.3: you live in it meanwhile, and nothing being built looks finished): bamboo
    scaffolding round it with plank walks, and what the step needs waiting in front."""
    o = model()
    rnd = random.Random(seed)
    b = R.Batch("homeWorks")
    xs = [-span, -span / 3, span / 3, span]
    scaffold(b, rnd, xs, (front,), top, [top * k for k in (0.3, 0.55, 0.8)], planks=(top * 0.55,))
    for sx in (-1, 1):
        scaffold(b, rnd, (sx * span,), (front + 0.12, front + 0.24), top, [top * k for k in (0.3, 0.55, 0.8)])
    litter(b, rnd)
    o += b.objects()
    return R.group(o, scale=R.BUILDING_SCALE * scale)


def tile_bundle(b, rnd, x, y, n=4):
    """New clay tiles stacked on edge in rows, waiting to go up."""
    tiles = roof_tiles()
    for row in range(n):
        for k in range(9):
            b.box(tiles[rnd.randrange(4)], (0.026, 0.0045, 0.036), Matrix.Translation((x + row * 0.03, y + k * 0.006, 0.018)) @ Matrix.Rotation(rnd.uniform(-0.05, 0.05), 4, "Z"))


def cement_bags(b, rnd, x, y):
    grey = mat("cementBag", 0xCFCBC2, rough=0.9, grain=0.2, scale=200.0)
    for i in range(3):
        for j in range(2 - (i == 2)):
            b.sphere(grey, 1.0, Matrix.Translation((x + (j - 0.5 + (i == 2) * 0.5) * 0.05, y, 0.012 + i * 0.02)), scale=(0.026, 0.017, 0.011), segs=12, rings=8)


def model_home_site(step):
    """The site of each step: the old home inside scaffolding. Khaprail: tiles and bamboo waiting; pucca: bricks and sand; haveli: bricks, cement and timber."""
    if step == "khaprail":
        def litter(b, rnd):
            tile_bundle(b, rnd, 0.19, -0.33)
            building_litter(b, rnd, -0.2, 0.32, -0.33)
        return home_site(_hut_parts, 293, 0.27, 0.42, -0.25, litter)
    if step == "pucca":
        def litter(b, rnd):
            building_litter(b, rnd, -0.19, 0.06, -0.34)
            brick_stack(b, rnd, 0.22, -0.34, 3, 3, angle=0.1)
        return home_site(_khaprail_parts, 294, 0.28, 0.42, -0.27, litter)

    if step == "bungalow":   # the haveli in scaffolding, with the frame's steel waiting too
        def litter(b, rnd):
            building_litter(b, rnd, -0.22, 0.02, -0.35)
            brick_stack(b, rnd, 0.24, -0.36, 4, 3, angle=0.15)
            cement_bags(b, rnd, 0.24, -0.29)
            for i in range(9):
                stick(b, steel(), (-0.34 + i * 0.007, -0.31, 0.008 + (i % 3) * 0.006), (-0.34 + i * 0.007, -0.14, 0.008 + (i % 3) * 0.006), 0.0024, segs=6)
        return home_site(_haveli_parts, 296, 0.28, 0.44, -0.27, litter, scale=0.88)

    def litter(b, rnd):
        building_litter(b, rnd, -0.22, 0.02, -0.35)
        brick_stack(b, rnd, 0.24, -0.36, 4, 3, angle=0.15)
        cement_bags(b, rnd, 0.24, -0.29)
        for i in range(4):
            stick(b, wood(0), (-0.33, -0.3 + i * 0.016, 0.008 + (i % 2) * 0.01), (-0.33, -0.18 + i * 0.016, 0.008 + (i % 2) * 0.01), 0.007, segs=8)
    return home_site(_pucca_parts, 295, 0.28, 0.38, -0.27, litter)


def _ungrouped(fn):
    """A home's parts before its group scale (the site scales them once, with its scaffolding)."""
    saved = R.group
    R.group = lambda objs, **kw: objs
    try:
        return fn()
    finally:
        R.group = saved


def _hut_parts():
    return _ungrouped(model_hut)


def _khaprail_parts():
    return _ungrouped(model_home_khaprail)


def _pucca_parts():
    return _ungrouped(model_home_pucca)


def _haveli_parts():
    return _ungrouped(model_home_haveli)


def model_hand_hut(stage):
    """The hand's hut: a round mud hut under a conical thatch laid straw by straw; building: the mud wall part up in courses, a bamboo frame
    lashed at the top, bundles of thatch and bricks waiting."""
    rnd = random.Random(282)
    straw = old_thatch()
    o = [R.cylinder("plinth", 0.17, 0.172, 0.03, (0, 0, 0.015), mud(1), segs=48, outline=False)]
    if stage == "done":
        o.append(R.cylinder("wall", 0.14, 0.14, 0.15, (0, 0, 0.105), mud(2), segs=48, smooth=True, outline=False))
        o.append(R.cylinder("band", 0.1425, 0.1425, 0.03, (0, 0, 0.045), mud(0), segs=48, outline=False))
        o += plank_door("door", 0.0, -0.1375, 0.082, 0.056, 0.10, 0x3E7C8C)
        o.append(R.cylinder("underRoof", 0.215, 0.0, 0.215, (0, 0, 0.3045), straw[3], segs=48, outline=False))
        b = R.Batch("thatch")
        thatch_cone(b, rnd, straw, 0.188, 0.226, 0.43, 11, 230)
        for i in range(60):                                                   # the tied crown
            a = rnd.uniform(0, math.tau)
            stick(b, straw[rnd.randrange(3)], (math.cos(a) * 0.045, math.sin(a) * 0.045, 0.39), (math.cos(a) * 0.006, math.sin(a) * 0.006, 0.458), 0.0022, 0.0006, segs=3)
        for z, r in ((0.392, 0.046), (0.250, 0.166)):
            for i in range(48):
                a0, a1 = i * math.tau / 48, (i + 1) * math.tau / 48
                stick(b, rope(), (math.cos(a0) * r, math.sin(a0) * r, z), (math.cos(a1) * r, math.sin(a1) * r, z), 0.0022, segs=4)
        o += b.objects()
        o += pot("pot", 0.10, -0.14, r=0.018)
    else:
        o.append(R.cylinder("wall", 0.14, 0.14, 0.07, (0, 0, 0.065), mud(2), segs=48, smooth=True, outline=False))
        for k, z in enumerate((0.048, 0.072)):
            o.append(R.cylinder("lift%d" % k, 0.1412, 0.1412, 0.0035, (0, 0, z), mud(1), segs=48, outline=False))
        o.append(R.cylinder("inside", 0.122, 0.122, 0.004, (0, 0, 0.101), mud(1), segs=40, outline=False))
        b = R.Batch("frame")
        for i in range(10):
            a = i * math.tau / 10 + 0.1
            stick(b, bamboo(), (math.cos(a) * 0.162, math.sin(a) * 0.162, 0.092), (math.cos(a) * -0.006, math.sin(a) * -0.006, 0.372), 0.0058, 0.0036, segs=8)
        for z, r in ((0.215, 0.092), (0.16, 0.126)):
            for i in range(40):
                a0, a1 = i * math.tau / 40, (i + 1) * math.tau / 40
                stick(b, bamboo(), (math.cos(a0) * r, math.sin(a0) * r, z), (math.cos(a1) * r, math.sin(a1) * r, z), 0.0034, segs=6)
        for i in range(26):
            a = rnd.uniform(0, math.tau)
            stick(b, rope(), (math.cos(a) * 0.014, math.sin(a) * 0.014, 0.34), (math.cos(a + 2.4) * 0.014, math.sin(a + 2.4) * 0.014, 0.35), 0.0018, segs=4)
        for k, (x, y, z, turn) in enumerate(((0.175, -0.095, 0.022, 0.2), (0.190, -0.04, 0.022, 0.5), (0.180, -0.068, 0.057, 0.38))):
            d = Vector((math.sin(turn), math.cos(turn), 0)) * 0.058
            mid = Vector((x, y, z))
            for i in range(90):                                              # a bundle of thatch grass, tied round the middle
                off = Vector((rnd.uniform(-0.016, 0.016), rnd.uniform(-0.016, 0.016), rnd.uniform(-0.016, 0.016)))
                if off.length > 0.019:
                    continue
                stick(b, straws()[rnd.randrange(4)], mid - d + off * 1.15, mid + d * rnd.uniform(0.9, 1.12) + off, 0.0022, 0.001, segs=3)
            stick(b, rope(), mid - d * 0.08, mid + d * 0.08, 0.0215, segs=16)
        brick_stack(b, rnd, -0.20, -0.075, 2, 3, angle=0.2)
        o += b.objects()
    return R.group(o, scale=R.BUILDING_SCALE)


def courtyard_extras(o, rnd, lime, charpai_at=True):
    """The courtyard of a family house, as approved at the device check: the tulsi on its chabutara, a pot, the washing on its line, a
    charpai, gate leaves, finials and a pebbled floor."""
    box, cyl, sph = R.box, R.cylinder, R.sphere
    o.append(box("chabutara", (0.04, 0.04, 0.05), (-0.10, -0.13, 0.025), lime, bevel=0.004, outline=False))
    o.append(box("niche", (0.012, 0.004, 0.014), (-0.10, -0.152, 0.034), R.toon("niche", 0x6A4026), outline=False))
    o.append(box("chabutaraCap", (0.046, 0.046, 0.008), (-0.10, -0.13, 0.054), R.toon("famDado", 0xC9794A), outline=False))
    o += leaves("tulsi", -0.10, -0.13, 0.08, 0.019, 0.018, (0x3F8A3A, 0x5FA34A, 0x2F6E30), 44, 0.014, 0.008, 271)
    o += pot("pot1", 0.125, -0.145, 0.006)
    for x in (-0.145, 0.145):
        o.append(cyl("linePost%d" % (x > 0), 0.003, 0.003, 0.09, (x, -0.15, 0.045), wood(0), segs=8, outline=False))
    o.append(rod("line", (-0.145, -0.15, 0.088), (0.145, -0.15, 0.088), 0.0012, rope(), segs=6))
    for i, (x, c) in enumerate(((-0.03, 0xB9482C), (0.022, 0xC9A03C), (0.072, 0x2E5E96))):
        o.append(box("cloth%d" % i, (0.036, 0.003, 0.032), (x, -0.15, 0.071), mat("wash%d" % i, c, rough=0.95, scale=500), outline=False))
    if charpai_at:
        o += charpai(0.06, -0.095, along=0.11, across=0.05)
    for sx in (-1, 1):
        o.append(box("gateLeaf", (0.034, 0.006, 0.055), (sx * 0.021, -0.17, 0.0425), wood(0), rot_z=math.radians(sx * 24), outline=False))
        o.append(sph("finial", 0.007, (sx * 0.045, -0.17, 0.082), lime, segs=12, rings=8, outline=False))
    b = R.Batch("pebbles")
    peb = [R.toon("pebbleA", 0xB9AA8E), R.toon("pebbleB", 0xA39478), R.toon("pebbleC", 0xCDBFA3)]
    for i in range(70):
        b.sphere(peb[i % 3], 0.0045, Matrix.Translation((rnd.uniform(-0.14, 0.14), rnd.uniform(-0.165, -0.04), 0.004)), scale=(1.3, 1, 0.5), segs=6, rings=4)
    o += b.objects()


def model_family_building():
    """A family house going up: the courtyard walls, the stone plinth, half-raised brick walls with the doorway left, bamboo scaffolding
    lashed round them, and bricks and sand waiting in front."""
    rnd = random.Random(283)
    toon, box = R.toon, R.box
    w, d, cy = 0.31, 0.18, 0.06
    ay0, ay1 = -0.17, cy - d / 2
    o = [box("yard", (w + 0.04, ay1 - ay0, 0.006), (0, (ay0 + ay1) / 2, 0.003), toon("aangan", 0xD8BF92), outline=False),
         box("plinth", (w + 0.03, d + 0.03, 0.035), (0, cy, 0.0175), toon("plinth", R.PLINTH), bevel=0.005, outline=False)]
    b = R.Batch("house")
    for sx in (-1, 1):
        brick_wall(b, rnd, sx * (w / 2 + 0.01), ay0, sx * (w / 2 + 0.01), ay1, 0.0, 0.05)
        brick_wall(b, rnd, sx * 0.045, ay0, sx * (w / 2 + 0.002), ay0, 0.0, 0.05)
        brick_wall(b, rnd, sx * (w / 2 - 0.01), cy - d / 2, sx * (w / 2 - 0.01), cy + d / 2, 0.035, 0.12, thick=0.02, ragged=True)
    brick_wall(b, rnd, -w / 2, cy + d / 2 - 0.01, w / 2, cy + d / 2 - 0.01, 0.035, 0.137, thick=0.02, ragged=True)
    brick_wall(b, rnd, -0.17, cy - d / 2 + 0.01, -0.05, cy - d / 2 + 0.01, 0.035, 0.098, thick=0.02, ragged=True)
    brick_wall(b, rnd, 0.09, cy - d / 2 + 0.01, 0.17, cy - d / 2 + 0.01, 0.035, 0.108, thick=0.02, ragged=True)
    scaffold(b, rnd, (-w / 2 - 0.02, 0.0, w / 2 + 0.02), (cy - d / 2 - 0.02, cy + d / 2 + 0.02), 0.2, (0.15,))
    building_litter(b, rnd, -0.06, 0.09, -0.12)
    o += b.objects()
    o.append(R.cylinder("tasla", 0.022, 0.014, 0.011, (0.02, -0.135, 0.012), iron(), segs=20, outline=False))
    o.append(R.cylinder("taslaMix", 0.019, 0.019, 0.002, (0.02, -0.135, 0.017), concrete(1), segs=20, outline=False))
    return R.group(o, scale=R.BUILDING_SCALE * R.HOUSE_SCALE)


def model_pucca(flats=False, shop=None):
    """A pucca house: brick and concrete, a floor higher. A lime-washed ground floor with its ochre dado, a slab and front balcony with an
    iron railing, a pale blue upper floor with glazed windows under sunshades, a coped parapet and the water tank; the courtyard as before.
    shop ("open" or "shut", spec 037): a shop-house, its ground floor a shop on the road: no courtyard wall, a signboard, the shutter up
    over a counter of goods or rolled down."""
    rnd = random.Random(284)
    toon, box, cyl = R.toon, R.box, R.cylinder
    w, d, cy = 0.31, 0.18, 0.06
    ay0, ay1 = -0.17, cy - d / 2
    fy = ay1
    lime, dado = toon("famLime", 0xF3E9D6), toon("famDado", 0xC9794A)
    upper = mat("puccaUpper", 0x93BFD6, rough=0.95, grain=0.10, scale=70.0)
    slab, cap = toon("roofSlab", 0xD8CDB8), toon("coping", 0xCFC3AE)
    glass = mat("glass", 0x31505E, rough=0.06, grain=0.05, scale=40.0, metal=0.55)
    frame = wood(1)
    o = [box("yard", (w + 0.04, ay1 - ay0, 0.006), (0, (ay0 + ay1) / 2, 0.003), toon("aangan", 0xD8BF92), outline=False),
         box("plinth", (w + 0.03, d + 0.03, 0.035), (0, cy, 0.0175), toon("plinth", R.PLINTH), bevel=0.005, outline=False)]
    wall = toon("yardWall", 0xE6D6B6)
    for sx in (-1, 1) if not shop else ():
        o.append(box("sideWall%d" % sx, (0.018, ay1 - ay0, 0.05), (sx * (w / 2 + 0.01), (ay0 + ay1) / 2, 0.025), wall, outline=False))
        o.append(box("frontWall%d" % sx, (w / 2 - 0.045, 0.018, 0.05), (sx * (w / 4 + 0.032), ay0, 0.025), wall, outline=False))
        o.append(box("cap%d" % sx, (w / 2 - 0.04, 0.024, 0.008), (sx * (w / 4 + 0.032), ay0, 0.054), toon("wallCap", 0xB98A55), outline=False))
        o.append(box("gatePost%d" % sx, (0.022, 0.022, 0.075), (sx * 0.045, ay0, 0.0375), lime, outline=False))
    o.append(box("walls", (w, d, 0.15), (0, cy, 0.11), lime, outline=False))
    o.append(box("dado", (w + 0.004, d + 0.004, 0.04), (0, cy, 0.055), dado, outline=False))
    for k, x in enumerate((-0.085, 0.085) if not shop else ()):
        o += plank_door("doorG%d" % k, x, fy, 0.087, 0.048, 0.098, 0x2F66A0)
        o.append(box("lintel%d" % k, (0.068, 0.012, 0.009), (x, fy - 0.006, 0.145), slab, outline=False))

    def window(name, x, y, z, ww, hh):
        o.append(box(name + "glass", (ww, 0.006, hh), (x, y - 0.002, z), glass, outline=False))
        for dx in (-ww / 2, 0.0, ww / 2):
            o.append(box(name + "mullion", (0.004, 0.009, hh + 0.006), (x + dx, y - 0.004, z), frame, outline=False))
        for dz in (-hh / 2, hh / 2):
            o.append(box(name + "rail", (ww + 0.008, 0.009, 0.004), (x, y - 0.004, z + dz), frame, outline=False))
        for k in range(1, 6):
            o.append(rod(name + "bar", (x - ww / 2 + k * ww / 6, y - 0.009, z - hh / 2), (x - ww / 2 + k * ww / 6, y - 0.009, z + hh / 2), 0.0011, iron(), segs=5))

    if not shop:
        window("windowG", 0.0, fy, 0.128, 0.05, 0.044)
    o.append(box("slab", (w + 0.014, d + 0.014, 0.016), (0, cy, 0.193), slab, bevel=0.002, outline=False))
    o.append(box("balcony", (w - 0.02, 0.07, 0.012), (0, fy - 0.035, 0.193), slab, bevel=0.002, outline=False))
    ry = fy - 0.068
    o.append(rod("railTop", (-0.145, ry, 0.238), (0.145, ry, 0.238), 0.004, iron(), segs=8))
    o.append(rod("railMid", (-0.145, ry, 0.206), (0.145, ry, 0.206), 0.002, iron(), segs=8))
    for i in range(17):
        o.append(rod("baluster", (-0.145 + i * 0.29 / 16, ry, 0.198), (-0.145 + i * 0.29 / 16, ry, 0.238), 0.0017, iron(), segs=6))
    for sx in (-0.145, 0.145):
        o.append(rod("railSide", (sx, ry, 0.238), (sx, fy, 0.238), 0.003, iron(), segs=8))
    o.append(box("upper", (w - 0.01, d - 0.01, 0.115), (0, cy, 0.2585), upper, outline=False))
    o += plank_door("doorU", 0.095, fy + 0.005, 0.246, 0.046, 0.088, 0x2F66A0)
    if flats:   # a door for each first-floor family, one in each colour so the two read apart
        o += plank_door("doorU2", -0.055, fy + 0.005, 0.246, 0.046, 0.088, 0x3E7C4A)
    for k, x in enumerate((-0.115, 0.015) if flats else (-0.095, -0.015)):
        window("windowU%d" % k, x, fy + 0.005, 0.263, 0.05, 0.05)
        o.append(box("shade%d" % k, (0.068, 0.03, 0.007), (x, fy - 0.010, 0.299), slab, outline=False, rot=Matrix.Rotation(math.radians(-8), 3, "X")))
    for sx in (-1, 1):
        o.append(box("sideGlass", (0.004, 0.045, 0.045), (sx * (w / 2 - 0.004), cy, 0.263), glass, outline=False))
        o.append(box("sideShade", (0.026, 0.062, 0.006), (sx * (w / 2 + 0.006), cy, 0.292), slab, outline=False))
    o.append(box("roof", (w + 0.004, d + 0.004, 0.016), (0, cy, 0.325), slab, outline=False))
    o.append(box("parapet", (w + 0.008, d + 0.008, 0.02), (0, cy, 0.341), toon("famLimeShade", 0xE2D5BC), outline=False))
    o.append(box("roofFloor", (w - 0.02, d - 0.02, 0.002), (0, cy, 0.3512), concrete(0), outline=False))
    for k in range(19):
        x = -w / 2 - 0.002 + 0.0175 * k
        for y in (cy - d / 2 + 0.004, cy + d / 2 - 0.004):
            o.append(box("cope", (0.0165, 0.02, 0.007), (x, y, 0.3545), cap, outline=False))
    tank = mat("tank", 0x26282B, rough=0.55, grain=0.1)
    o.append(cyl("tank", 0.03, 0.03, 0.046, (-0.10, cy + 0.03, 0.378), tank, segs=28, smooth=True, outline=False))
    for z in (0.366, 0.382):
        o.append(cyl("tankRib", 0.0316, 0.0316, 0.005, (-0.10, cy + 0.03, z), tank, segs=28, outline=False))
    o.append(cyl("tankLid", 0.012, 0.012, 0.006, (-0.10, cy + 0.03, 0.403), tank, segs=16, outline=False))
    o.append(rod("downPipe", (w / 2 + 0.006, cy - 0.05, 0.345), (w / 2 + 0.006, cy - 0.05, 0.04), 0.0042, mat("pvc", 0x7D858C, rough=0.5), segs=10))
    for i, (x, z, sx, sz) in enumerate(((0.14, 0.066, 0.034, 0.03), (-0.13, 0.062, 0.04, 0.022))):
        o.append(box("stain%d" % i, (sx, 0.0022, sz), (x, fy - 0.0012, z), toon("brick", 0xB5653E), outline=False))
    if shop:
        shop_front(o, fy, shop == "open")
    else:
        courtyard_extras(o, rnd, lime)
    if flats or shop:
        o += flats_extras(w, d, cy, slab)
    return R.group(o, scale=R.BUILDING_SCALE * R.HOUSE_SCALE)


STOREY = 0.132   # from one floor slab of a pucca house to the next


def model_big_building(w=0.50, d=0.28, storeys=4):
    """The acre's one big building of 16 flats (US-345, spec 047 §3.3, Preview 72): four flats a floor, two either side of a stair tower in the
    middle of the front; the same lime ground floor, blue upper floors, slabs, balconies and roof as the four-storey house; one courtyard
    with its gate before the stair door."""
    rnd = random.Random(286)
    toon, box, cyl = R.toon, R.box, R.cylinder
    cy = 0.06
    fy, ay0 = cy - d / 2, cy - d / 2 - 0.13
    lime, dado = toon("famLime", 0xF3E9D6), toon("famDado", 0xC9794A)
    upper = mat("puccaUpper", 0x93BFD6, rough=0.95, grain=0.10, scale=70.0)
    slab, cap = toon("roofSlab", 0xD8CDB8), toon("coping", 0xCFC3AE)
    glass = mat("glass", 0x31505E, rough=0.06, grain=0.05, scale=40.0, metal=0.55)
    dark = mat("stairDark", 0x2A2019, rough=0.9)
    wall = toon("yardWall", 0xE6D6B6)
    o = [box("yard", (w + 0.04, fy - ay0, 0.006), (0, (ay0 + fy) / 2, 0.003), toon("aangan", 0xD8BF92), outline=False),
         box("plinth", (w + 0.03, d + 0.03, 0.035), (0, cy, 0.0175), toon("plinth", R.PLINTH), bevel=0.005, outline=False)]
    for sx in (-1, 1):
        o.append(box("sideWall%d" % sx, (0.018, fy - ay0, 0.05), (sx * (w / 2 + 0.01), (ay0 + fy) / 2, 0.025), wall, outline=False))
        o.append(box("frontWall%d" % sx, (w / 2 - 0.045, 0.018, 0.05), (sx * (w / 4 + 0.032), ay0, 0.025), wall, outline=False))
        o.append(box("cap%d" % sx, (w / 2 - 0.04, 0.024, 0.008), (sx * (w / 4 + 0.032), ay0, 0.054), toon("wallCap", 0xB98A55), outline=False))
        o.append(box("gatePost%d" % sx, (0.022, 0.022, 0.075), (sx * 0.045, ay0, 0.0375), lime, outline=False))
        o.append(box("gateLeaf", (0.034, 0.006, 0.055), (sx * 0.021, ay0, 0.0425), wood(0), rot_z=math.radians(sx * 24), outline=False))
    o.append(box("walls", (w, d, 0.15), (0, cy, 0.11), lime, outline=False))
    o.append(box("dado", (w + 0.004, d + 0.004, 0.04), (0, cy, 0.055), dado, outline=False))

    def window(x, y, z, ww=0.05, hh=0.05):
        o.append(box("glass", (ww, 0.006, hh), (x, y - 0.002, z), glass, outline=False))
        for dx in (-ww / 2, 0.0, ww / 2):
            o.append(box("mullion", (0.004, 0.009, hh + 0.006), (x + dx, y - 0.004, z), wood(1), outline=False))
        for dz in (-hh / 2, hh / 2):
            o.append(box("rail", (ww + 0.008, 0.009, 0.004), (x, y - 0.004, z + dz), wood(1), outline=False))
        for k in range(1, 6):
            o.append(rod("bar", (x - ww / 2 + k * ww / 6, y - 0.009, z - hh / 2), (x - ww / 2 + k * ww / 6, y - 0.009, z + hh / 2), 0.0011, iron(), segs=5))

    mid = w / 4 + 0.022                 # the middle of the front on either side of the stair
    reach = w / 2 - 0.05                # how wide each side's balcony is
    colours = ((0x2F66A0, 0x3E7C4A), (0xA8452E, 0x2F66A0), (0x3E7C4A, 0xC08A2E), (0x2F66A0, 0xA8452E))
    for up in range(storeys):
        z0 = 0.193 + (up - 1) * STOREY   # the slab this floor stands on
        for k, sx in enumerate((-1, 1)):
            name = "blockDoor%d%d" % (up, k)
            if up == 0:
                o += plank_door(name, sx * mid, fy, 0.087, 0.048, 0.098, colours[0][k])
                for dx in (-0.065, 0.065):
                    window(sx * mid + dx, fy, 0.128, 0.04, 0.044)
                continue
            o += plank_door(name, sx * mid, fy + 0.005, z0 + 0.053, 0.046, 0.088, colours[up][k])
            for dx in (-0.065, 0.065):
                window(sx * mid + dx, fy + 0.005, z0 + 0.070, 0.045)
                o.append(box("shade", (0.06, 0.03, 0.007), (sx * mid + dx, fy - 0.010, z0 + 0.106), slab, outline=False, rot=Matrix.Rotation(math.radians(-8), 3, "X")))
            bx0, bx1, ry = sx * mid - reach / 2, sx * mid + reach / 2, fy - 0.058
            o.append(box("balcony", (reach + 0.006, 0.06, 0.012), (sx * mid, fy - 0.03, z0), slab, bevel=0.002, outline=False))
            o.append(rod("railTop", (bx0, ry, z0 + 0.045), (bx1, ry, z0 + 0.045), 0.004, iron(), segs=8))
            o.append(rod("railMid", (bx0, ry, z0 + 0.013), (bx1, ry, z0 + 0.013), 0.002, iron(), segs=8))
            for i in range(12):
                x = bx0 + i * (bx1 - bx0) / 11
                o.append(rod("baluster", (x, ry, z0 + 0.005), (x, ry, z0 + 0.045), 0.0017, iron(), segs=6))
            for x in (bx0, bx1):
                o.append(rod("railSide", (x, ry, z0 + 0.045), (x, fy, z0 + 0.045), 0.003, iron(), segs=8))
        if up:
            o.append(box("slab", (w + 0.014, d + 0.014, 0.016), (0, cy, z0), slab, bevel=0.002, outline=False))
            o.append(box("upper", (w - 0.01, d - 0.01, 0.117), (0, cy, z0 + 0.0665), upper, outline=False))
        for sx in (-1, 1):               # the back flats' own windows on both side walls
            for y in (cy - d / 4, cy + d / 4):
                z = z0 + 0.070 if up else 0.128
                o.append(box("sideGlass", (0.004, 0.05, 0.045), (sx * (w / 2 - (0.004 if up else -0.001)), y, z), glass, outline=False))
                o.append(box("sideShade", (0.026, 0.066, 0.006), (sx * (w / 2 + 0.006), y, z + 0.029), slab, outline=False))
    lift = (storeys - 2) * STOREY
    top = 0.35 + lift
    o.append(box("roof", (w + 0.004, d + 0.004, 0.016), (0, cy, 0.325 + lift), slab, outline=False))
    o.append(box("parapet", (w + 0.008, d + 0.008, 0.02), (0, cy, 0.341 + lift), toon("famLimeShade", 0xE2D5BC), outline=False))
    o.append(box("roofFloor", (w - 0.02, d - 0.02, 0.002), (0, cy, 0.3512 + lift), concrete(0), outline=False))
    n = int((w + 0.004) / 0.0175)
    for k in range(n + 1):
        for y in (cy - d / 2 + 0.004, cy + d / 2 - 0.004):
            o.append(box("cope", (0.0165, 0.02, 0.007), (-w / 2 - 0.002 + k * (w + 0.004) / n, y, 0.3545 + lift), cap, outline=False))
    tank = mat("tank", 0x26282B, rough=0.55, grain=0.1)
    for x in (-0.19, -0.115, 0.115, 0.19):
        o.append(cyl("tank", 0.03, 0.03, 0.046, (x, cy + d / 2 - 0.055, 0.378 + lift), tank, segs=28, smooth=True, outline=False))
        o.append(cyl("tankLid", 0.012, 0.012, 0.006, (x, cy + d / 2 - 0.055, 0.403 + lift), tank, segs=16, outline=False))
        for z in (0.366, 0.382):
            o.append(cyl("tankRib", 0.0316, 0.0316, 0.005, (x, cy + d / 2 - 0.055, z + lift), tank, segs=28, outline=False))
    # the stair tower, a little proud of the front, its head room above the roof
    ty, tl, th = fy + 0.030, 0.10, top + 0.075
    o.append(box("tower", (0.076, tl, th), (0, ty, th / 2), lime, outline=False))
    o.append(box("towerRoof", (0.094, tl + 0.018, 0.010), (0, ty, th + 0.005), slab, outline=False))
    ff = ty - tl / 2
    o.append(box("entry", (0.044, 0.004, 0.10), (0, ff - 0.001, 0.085), dark, outline=False))
    o.append(box("entryShade", (0.07, 0.034, 0.007), (0, ff - 0.016, 0.145), slab, outline=False))
    o.append(box("step", (0.06, 0.03, 0.018), (0, ff - 0.015, 0.009), slab, outline=False))
    for k in range(storeys - 1):
        z = 0.225 + k * STOREY
        o.append(box("jali", (0.036, 0.004, 0.05), (0, ff - 0.001, z), dark, outline=False))
        for j in range(4):
            o.append(box("jaliV", (0.003, 0.006, 0.05), (-0.018 + j * 0.012, ff - 0.002, z), slab, outline=False))
            o.append(box("jaliH", (0.036, 0.006, 0.003), (0, ff - 0.002, z - 0.025 + j * 0.0167), slab, outline=False))
    for sx in (-1, 1):
        o.append(rod("downPipe", (sx * (w / 2 + 0.006), cy, top), (sx * (w / 2 + 0.006), cy, 0.04), 0.0042, mat("pvc", 0x7D858C, rough=0.5), segs=10))
        ly, x0 = cy - d / 2 + 0.05, sx * 0.14 - 0.075
        for x in (x0, x0 + 0.15):
            o.append(rod("linePost", (x, ly, top), (x, ly, top + 0.08), 0.0025, wood(1), segs=6))
        o.append(rod("line", (x0, ly, top + 0.075), (x0 + 0.15, ly, top + 0.075), 0.0012, iron(), segs=5))
        for k, (dx, colour, cw) in enumerate(((0.022, 0xC8452E, 0.028), (0.062, 0xE0A32A, 0.034), (0.102, 0x2F7E8C, 0.024), (0.132, 0xF1E7D2, 0.022))):
            o.append(box("washing%d" % k, (cw, 0.004, 0.05), (x0 + (dx if sx < 0 else 0.15 - dx), ly, top + 0.048), toon("washing%d" % k, colour), outline=False))
    # the courtyard: a tulsi, a pot, a charpai, either side of the way from the gate to the stair
    yy = (ay0 + fy) / 2
    o.append(box("chabutara", (0.04, 0.04, 0.05), (-0.18, yy - 0.01, 0.025), lime, bevel=0.004, outline=False))
    o.append(box("chabutaraCap", (0.046, 0.046, 0.008), (-0.18, yy - 0.01, 0.054), dado, outline=False))
    o += leaves("tulsi", -0.18, yy - 0.01, 0.08, 0.019, 0.018, (0x3F8A3A, 0x5FA34A, 0x2F6E30), 44, 0.014, 0.008, 271)
    o += pot("pot1", 0.215, yy + 0.03, 0.006)
    o += charpai(0.14, yy, along=0.11, across=0.05)
    return R.group(o, scale=R.BUILDING_SCALE * R.HOUSE_SCALE)


def model_big_building_site():
    """The big building going up (US-345): its plinth, a ground floor of raw brick with door and window gaps, the concrete frame and slabs above with
    the first floor's walls begun, rods standing out of the top columns, bamboo scaffolding with plank walks over the front and the side, and bricks,
    cement, sand and a mixer waiting in front."""
    rnd = random.Random(287)
    toon, box, cyl = R.toon, R.box, R.cylinder
    w, d, cy = 0.50, 0.28, 0.06
    fy = cy - d / 2
    slab = concrete(2)
    o = [box("yard", (w + 0.04, 0.13, 0.006), (0, fy - 0.065, 0.003), toon("aangan", 0xD8BF92), outline=False),
         box("plinth", (w + 0.03, d + 0.03, 0.035), (0, cy, 0.0175), toon("plinth", R.PLINTH), bevel=0.005, outline=False)]
    b = R.Batch("siteWorks")
    x0, x1, y0, y1 = -w / 2 + 0.01, w / 2 - 0.01, fy + 0.01, cy + d / 2 - 0.01
    gaps = ((x0, -0.175), (-0.125, -0.045), (0.045, 0.125), (0.175, x1))   # the walls between the door and window openings
    for a, c in gaps:
        brick_wall(b, rnd, a, y0, c, y0, 0.035, 0.180)
    brick_wall(b, rnd, x1, y0, x1, y1, 0.035, 0.180)
    brick_wall(b, rnd, x0, y0, x0, y1, 0.035, 0.180)
    for a, c in ((x0, -0.13), (0.13, x1)):   # the first floor's walls, begun
        brick_wall(b, rnd, a, y0, c, y0, 0.201, 0.262, ragged=True)
    brick_wall(b, rnd, x1, y0, x1, y1, 0.201, 0.275, ragged=True)
    for floor in range(3):
        z = 0.193 + floor * STOREY
        o.append(box("slab%d" % floor, (w + 0.014, d + 0.014, 0.016), (0, cy, z), slab, bevel=0.002, outline=False))
        top = STOREY - 0.016 if floor < 2 else 0.055   # the third storey's columns are only started
        for x in (-0.235, -0.08, 0.08, 0.235):
            for y in (fy + 0.015, cy + d / 2 - 0.015):
                o.append(box("column", (0.022, 0.022, top), (x, y, z + 0.008 + top / 2), concrete(0), outline=False))
                if floor == 2:
                    for sx in (-0.006, 0.006):
                        for sy in (-0.006, 0.006):
                            o.append(rod("bar", (x + sx, y + sy, z + top), (x + sx, y + sy, z + top + 0.05), 0.0011, rusty(), segs=5))
    top = 0.193 + 2 * STOREY + 0.06
    scaffold(b, rnd, (-w / 2 - 0.02, -0.12, 0.02, 0.15, w / 2 + 0.03), (fy - 0.035,), top, (0.10, 0.20, 0.33, 0.45), planks=(0.20, 0.33, 0.45))
    building_litter(b, rnd, -0.17, 0.05, fy - 0.10)
    brick_stack(b, rnd, 0.20, fy - 0.09)
    cement_bags(b, rnd, 0.13, fy - 0.10)
    o += b.objects()
    o.append(cyl("mixer", 0.020, 0.030, 0.045, (-0.06, fy - 0.09, 0.045), iron(), segs=20, rot=Matrix.Rotation(math.radians(35), 3, "Y"), outline=False))
    return R.group(o, scale=R.BUILDING_SCALE * R.HOUSE_SCALE)


def shop_front(o, fy, opened):
    """A shop on the road below the flats (spec 037 3.5): a wide shutter bay under a painted signboard; open, the rolled shutter at the top,
    a dim inside with shelves, a counter and baskets of goods; shut, the ribbed shutter down to the floor."""
    box, toon, cyl = R.box, R.toon, R.cylinder
    w, z0, h = 0.22, 0.035, 0.11
    steel = mat("shutter", 0x8A949C, rough=0.45, grain=0.05, scale=50.0, metal=0.6)
    o.append(box("bayFrame", (w + 0.016, 0.008, h + 0.014), (0, fy - 0.001, z0 + h / 2 + 0.004), wood(1), outline=False))
    o.append(box("sign", (w, 0.01, 0.034), (0, fy - 0.076, 0.183), toon("signRed", 0x9E3526), outline=False))   # hung on the balcony edge, in sight
    for k in range(9):
        o.append(box("letter%d" % k, (0.011, 0.002, 0.016), (-0.08 + k * 0.02, fy - 0.0822, 0.183), toon("signCream", 0xF4E6C0), outline=False))
    if opened:
        o.append(box("inside", (w, 0.004, h), (0, fy - 0.006, z0 + h / 2), mat("shopDim", 0x2A2019, rough=0.9), outline=False))
        for k, z in enumerate((0.085, 0.115)):
            o.append(box("shelf%d" % k, (w - 0.02, 0.008, 0.004), (0, fy - 0.010, z), wood(2), outline=False))
            for j in range(10):
                o.append(box("jar%d_%d" % (k, j), (0.012, 0.008, 0.016), (-0.09 + j * 0.02, fy - 0.011, z + 0.01),
                             toon("jar%d" % ((j + k) % 3), (0xD8A33A, 0x5E8B3C, 0xC65B3A)[(j + k) % 3]), outline=False))
        o.append(cyl("roll", 0.011, 0.011, w + 0.004, (0, fy - 0.012, z0 + h - 0.006), steel, segs=16, rot=Matrix.Rotation(math.radians(90), 3, "Y"), outline=False))
        o.append(box("counter", (w - 0.04, 0.035, 0.04), (0, fy - 0.035, z0 - 0.015 + 0.02), wood(0), bevel=0.002, outline=False))
        for j, c in enumerate((0x6E9A3A, 0xC8502F, 0xD9B23E)):
            x = -0.055 + j * 0.055
            o.append(cyl("basket%d" % j, 0.02, 0.024, 0.012, (x, fy - 0.035, z0 + 0.031), toon("cane", 0xB58A52), segs=16, outline=False))
            o.append(R.sphere("goods%d" % j, 0.018, (x, fy - 0.035, z0 + 0.038), toon("good%d" % j, c), segs=14, rings=8, scale=(1.0, 1.0, 0.55), outline=False))
    else:
        o.append(box("down", (w, 0.006, h), (0, fy - 0.006, z0 + h / 2), steel, outline=False))
        for k in range(12):
            o.append(box("rib%d" % k, (w, 0.004, 0.0028), (0, fy - 0.0102, z0 + 0.006 + k * h / 12), steel, outline=False))
        o.append(box("lock", (0.014, 0.006, 0.01), (0, fy - 0.012, z0 + 0.012), iron(), outline=False))


def flats_extras(w, d, cy, slab):
    """What shows a house is let by the floor: the outside stair up to the first floor, and both floors' washing on the shared terrace."""
    box, toon = R.box, R.toon
    o = []
    x, y0, y1, n = w / 2 + 0.035, cy - d / 2 - 0.06, cy + d / 2, 11
    for i in range(n):   # solid masonry steps, climbing from the front along the side wall
        h = 0.193 * (i + 1) / n
        o.append(box("step%d" % i, (0.05, (y1 - y0) / n + 0.001, h), (x, y0 + (i + 0.5) * (y1 - y0) / n, h / 2), slab, outline=False))
    o.append(rod("stairRail", (x + 0.024, y0, 0.055), (x + 0.024, y1, 0.24), 0.0035, iron(), segs=8))
    for i in range(0, n, 2):
        h, y = 0.193 * (i + 1) / n, y0 + (i + 0.5) * (y1 - y0) / n
        o.append(rod("stairPost%d" % i, (x + 0.024, y, h), (x + 0.024, y, h + 0.046), 0.002, iron(), segs=6))
    ly = cy - d / 2 + 0.035
    for sx in (-0.02, 0.13):
        o.append(rod("linePost", (sx, ly, 0.35), (sx, ly, 0.43), 0.0025, wood(1), segs=6))
    o.append(rod("line", (-0.02, ly, 0.425), (0.13, ly, 0.425), 0.0012, iron(), segs=5))
    for k, (cx, colour, cw) in enumerate(((0.002, 0xC8452E, 0.028), (0.042, 0xE0A32A, 0.034), (0.082, 0x2F7E8C, 0.024), (0.112, 0xF1E7D2, 0.022))):
        o.append(box("washing%d" % k, (cw, 0.004, 0.05), (cx, ly, 0.398), toon("washing%d" % k, colour), outline=False))
    return o


def model_pucca_building():
    """A pucca house going up: the family's house as it stands (the approved realistic house), bamboo scaffolding to the new roof with plank
    walks, and bricks and sand waiting in front."""
    rnd = random.Random(285)
    o = S.house_detail()
    w, d, cy = 0.31, 0.18, 0.06
    b = R.Batch("puccaWorks")
    scaffold(b, rnd, (-w / 2 - 0.03, 0.0, w / 2 + 0.03), (cy - d / 2 - 0.035,), 0.30, (0.08, 0.16, 0.24), planks=(0.24,))
    building_litter(b, rnd, -0.115, 0.14, -0.183)
    o += b.objects()
    return R.group(o, scale=R.BUILDING_SCALE * R.HOUSE_SCALE)


# ---------------------------------------------------------------- the yard, the farmsteads

def model_tulsi():
    """A tulsi chaura: a whitewashed stepped planter with an ochre band and a niche for the lamp, and a holy basil bush leaf by leaf."""
    white, ochre = mat("tulsiLime", 0xDCCFB4, rough=0.97, scale=90), mat("ochre", 0xB4702C, rough=0.9)
    o = [R.box("step", (0.10, 0.10, 0.02), (0, 0, 0.01), white, bevel=0.004, outline=False),
         R.box("pot", (0.07, 0.07, 0.07), (0, 0, 0.055), white, bevel=0.004, outline=False),
         R.box("neck", (0.078, 0.078, 0.008), (0, 0, 0.090), ochre, bevel=0.002, outline=False),
         R.box("band", (0.072, 0.072, 0.012), (0, 0, 0.07), ochre, outline=False),
         R.box("niche", (0.02, 0.004, 0.022), (0, -0.0355, 0.045), mat("nicheDark", 0x4A2A16), outline=False),
         R.sphere("flame", 0.0035, (0, -0.040, 0.040), mat("lamp", 0xE8A02A, rough=0.4), scale=(1, 1, 1.5), segs=10, rings=6, outline=False),
         R.box("soil", (0.064, 0.064, 0.004), (0, 0, 0.0955), mud(1), outline=False)]
    for i, (x, y) in enumerate(((0, 0), (0.012, -0.008), (-0.012, 0.006))):
        o.append(rod("stem%d" % i, (0, 0, 0.095), (x, y, 0.15), 0.002, wood(1), segs=6))
    o += leaves("tulsiBush", 0, 0, 0.128, 0.042, 0.028, (0x3C7A2C, 0x55923A, 0x2C5E22), 190, 0.016, 0.0085, 286)
    return R.group(o, scale=R.BUILDING_SCALE)


def model_woodpile():
    """Split firewood stacked, bark on the outside and pale wood at the cut ends with their rings, and an axe in the chopping block."""
    rnd = random.Random(287)
    bark = mats("bark", 0x6B4A32, 0x5A3D28, 0x7A5638, rough=1.0, grain=0.35, scale=220)
    cut = mats("cutWood", 0xC29B68, 0xB48A56, rough=0.85, grain=0.2, scale=260)
    ring = mat("growthRing", 0x8E6A40, rough=0.9)
    o = []
    turn = Matrix.Rotation(math.radians(90), 3, "X")

    def log(x, z, r, length):
        y = rnd.uniform(-0.006, 0.006)
        o.append(R.cylinder("log", r, r * rnd.uniform(0.9, 1.0), length, (x, y, z), bark[rnd.randrange(3)], segs=14, rot=turn, outline=False))
        for end in (-1, 1):
            o.append(R.cylinder("end", r * 0.86, r * 0.86, 0.0016, (x, y + end * (length / 2 + 0.0004), z), cut[rnd.randrange(2)], segs=14, rot=turn, outline=False))
            for k, rr in enumerate((0.5, 0.18)):
                o.append(R.cylinder("ring", r * rr, r * rr, 0.0018 + k * 0.0003, (x, y + end * (length / 2 + 0.0006), z), ring if k == 0 else cut[0], segs=12, rot=turn, outline=False))

    for row in range(3):
        for i in range(4 - row):
            log((i - (3 - row) / 2) * 0.034, 0.016 + row * 0.029, 0.0162, 0.128 + rnd.uniform(-0.008, 0.008))
    o.append(R.cylinder("block", 0.03, 0.033, 0.04, (0.11, -0.03, 0.02), bark[0], segs=22, outline=False))
    o.append(R.cylinder("blockTop", 0.027, 0.027, 0.002, (0.11, -0.03, 0.0408), cut[0], segs=22, outline=False))
    o.append(R.cylinder("blockRing", 0.014, 0.014, 0.0022, (0.11, -0.03, 0.041), ring, segs=16, outline=False))
    o.append(rod("axehandle", (0.101, -0.03, 0.045), (0.128, -0.03, 0.108), 0.0034, wood(2), segs=10))
    o.append(R.box("axehead", (0.026, 0.006, 0.015), (0.100, -0.03, 0.047), iron(), bevel=0.0012, rot=Matrix.Rotation(math.radians(24), 3, "Y"), outline=False))
    b = R.Batch("chips")
    loose(b, rnd, cut, 0.09, -0.06, 0.002, 0.05, 0.035, 26, 0.011, r=0.0022, lift=0.002)
    o += b.objects()
    return R.group(o, scale=R.BUILDING_SCALE)


def model_chhappar():
    """A farmstead's cattle shelter: a mud back wall, wooden posts, a sloping roof of thatch on bamboo rafters, a mud manger with fodder."""
    rnd = random.Random(288)
    straw = old_thatch()
    o = [R.box("backWall", (0.2, 0.025, 0.13), (0, 0.06, 0.065), mud(0), bevel=0.006, outline=False)]
    for x in (-0.085, 0.085):
        o.append(R.cylinder("post%d" % (x > 0), 0.0068, 0.0058, 0.078, (x, -0.06, 0.039), wood(1), segs=10, outline=False))
        o.append(rod("rafter%d" % (x > 0), (x, -0.072, 0.069), (x, 0.074, 0.148), 0.0042, bamboo(), segs=8))
    o.append(rod("beam", (-0.1, -0.062, 0.074), (0.1, -0.062, 0.074), 0.0048, wood(0), segs=8))
    o.append(R.poly_mesh("underRoof", [(-0.104, -0.078, 0.076), (0.104, -0.078, 0.076), (0.104, 0.075, 0.152), (-0.104, 0.075, 0.152)], [(0, 1, 2, 3)], straw[3], outline=False))
    b = R.Batch("chhapparThatch")
    thatch_slope(b, rnd, straw, (-0.11, -0.085, 0.078), (0.11, -0.085, 0.078), (0.11, 0.08, 0.160), (-0.11, 0.08, 0.160), 8, 0.0034)
    for z, y in ((0.103, -0.028), (0.135, 0.032)):
        stick(b, bamboo(), (-0.112, y, z + 0.011), (0.112, y, z + 0.011), 0.003, segs=7)
    loose(b, rnd, straws(), 0, 0.0, 0.002, 0.085, 0.05, 90, 0.022)
    o += b.objects()
    o.append(R.box("manger", (0.11, 0.032, 0.028), (-0.01, 0.028, 0.014), mud(2), bevel=0.006, outline=False))
    b = R.Batch("chhapparFodder")
    loose(b, rnd, mats("fodder", 0x6E9A34, 0x86AA44, 0xB9A456, rough=0.8), -0.01, 0.028, 0.030, 0.048, 0.012, 110, 0.016, r=0.0013, lift=0.008)
    o += b.objects()
    return R.group(o, scale=R.BUILDING_SCALE)


# ---------------------------------------------------------------- stores

def model_granary():
    """Your godown: a small pucca store on a high plinth, cream plaster over brick with a terracotta dado, a green steel double door with a
    padlock up three steps, barred vents, a corrugated red roof, and jute sacks on a pallet."""
    o = []
    w, d, h, pz = 0.30, 0.21, 0.15, 0.06
    plaster = mat("godownPlaster", 0xD8C79E, rough=0.97, grain=0.12, scale=60)
    dado, cement = mat("godownDado", 0x9C5434, rough=0.95), concrete(0)
    o.append(R.box("plinth", (w + 0.05, d + 0.05, pz), (0, 0, pz / 2), cement, bevel=0.005, outline=False))
    for i in range(3):
        o.append(R.box("step%d" % i, (0.09, 0.03, pz * (3 - i) / 3), (0.05, -d / 2 - 0.025 - (2 - i) * 0.028 + 0.028, pz * (3 - i) / 6), concrete(2), bevel=0.002, outline=False))
    o.append(R.box("walls", (w, d, h), (0, 0, pz + h / 2), plaster, outline=False))
    o.append(R.box("dado", (w + 0.004, d + 0.004, 0.035), (0, 0, pz + 0.0175), dado, outline=False))
    door = mat("godownDoor", 0x2F5E3A, rough=0.5, grain=0.18, scale=70, metal=0.45)
    o.append(R.box("doorFrame", (0.09, 0.006, 0.118), (0.05, -d / 2 - 0.001, pz + 0.059), iron(), outline=False))
    for sx in (-1, 1):
        o.append(R.box("door%d" % sx, (0.0385, 0.009, 0.11), (0.05 + sx * 0.0196, -d / 2 - 0.004, pz + 0.055), door, bevel=0.0008, outline=False))
        for dz in (0.025, 0.055, 0.085):
            o.append(R.box("rib%d" % sx, (0.034, 0.003, 0.004), (0.05 + sx * 0.0196, -d / 2 - 0.0095, pz + dz), door, outline=False))
    o.append(R.box("hasp", (0.016, 0.004, 0.004), (0.05, -d / 2 - 0.012, pz + 0.064), iron(), outline=False))
    o.append(R.box("padlock", (0.012, 0.007, 0.014), (0.05, -d / 2 - 0.014, pz + 0.052), mat("brass", 0xC79A36, rough=0.35, metal=0.9), bevel=0.002, outline=False))
    dark = mat("ventDark", 0x17120E)
    for name, loc, size in (("ventFront", (-0.08, -d / 2 - 0.002, pz + h - 0.03), (0.05, 0.006, 0.028)),
                            ("ventSide", (w / 2 + 0.002, 0.0, pz + h - 0.03), (0.006, 0.05, 0.028))):
        o.append(R.box(name, size, loc, dark, outline=False))
        for i in (-1.5, -0.5, 0.5, 1.5):
            front = size[0] > size[1]
            x = loc[0] + (i * 0.011 if front else 0.004)
            y = loc[1] + (-0.004 if front else i * 0.011)
            o.append(rod(name + "bar", (x, y, loc[2] - 0.016), (x, y, loc[2] + 0.016), 0.0019, iron(), segs=6))
    roof = mat("roofRed", 0x8E3A2C, rough=0.5, grain=0.3, scale=60, metal=0.4)
    for sx in (-1, 1):
        o.append(R.poly_mesh("gable%d" % sx, [(sx * w / 2, -d / 2, pz + h), (sx * w / 2, d / 2, pz + h), (sx * w / 2, 0, pz + h + 0.066)], [(0, 1, 2)], plaster, outline=False))
    pitch = math.atan2(0.07, d / 2 + 0.025)
    slope = math.hypot(0.07, d / 2 + 0.025)
    for sy in (-1, 1):
        o.append(tin_sheet("roof%d" % sy, w + 0.05, slope + 0.006, pz + h + 0.037, roof, tilt=-sy * pitch, ribs=22, amp=0.0034, cy=sy * (d / 2 + 0.025) / 2))
    o.append(rod("ridgeCap", (-w / 2 - 0.027, 0, pz + h + 0.075), (w / 2 + 0.027, 0, pz + h + 0.075), 0.008, roof, segs=10))
    o.append(R.box("pallet", (0.11, 0.07, 0.006), (-0.07, -d / 2 - 0.07, 0.010), wood(2), outline=False))
    for i in (-1, 0, 1):
        o.append(R.box("slat%d" % i, (0.014, 0.07, 0.008), (-0.07 + i * 0.045, -d / 2 - 0.07, 0.004), wood(1), outline=False))
    for i, (x, y, z, r) in enumerate(((-0.097, -d / 2 - 0.07, 0.028, 1.5), (-0.046, -d / 2 - 0.07, 0.028, 1.62), (-0.07, -d / 2 - 0.07, 0.054, 1.4))):
        o += sack("sack%d" % i, x, y, z, angle=r)
    R.back_details(o, w, d, pz + 0.1, dark)
    return R.group(o, scale=R.BUILDING_SCALE * R.GRANARY_SCALE)


def model_cold_store():
    """Space in the cold store: an insulated warehouse of white panels with a blue band, a steel cold-room door with a long handle up one
    step, a flat roof with the compressor and its fan, and crates of potatoes by the door."""
    rnd = random.Random(289)
    o = []
    w, d, h, pz = 0.30, 0.21, 0.15, 0.04
    panel = mat("coldPanel", 0xBFC9CD, rough=0.45, grain=0.05, scale=40, metal=0.25)
    blue, door = mat("coldBlue", 0x2F6C94, rough=0.5), steel()
    o.append(R.box("plinth", (w + 0.04, d + 0.04, pz), (0, 0, pz / 2), concrete(0), bevel=0.005, outline=False))
    o.append(R.box("step", (0.10, 0.03, pz * 0.5), (0.05, -d / 2 - 0.03, pz / 4), concrete(2), bevel=0.002, outline=False))
    o.append(R.box("walls", (w, d, h), (0, 0, pz + h / 2), panel, bevel=0.002, outline=False))
    o.append(R.box("band", (w + 0.004, d + 0.004, 0.03), (0, 0, pz + 0.12), blue, outline=False))
    joint = mat("coldJoint", 0x7E898F, rough=0.6)
    for i in range(1, 6):
        o.append(R.box("joint%d" % i, (0.0022, d + 0.006, h - 0.004), (-w / 2 + i * w / 6, 0, pz + h / 2), joint, outline=False))
    o.append(R.box("doorFrame", (0.106, 0.008, 0.126), (0.05, -d / 2 - 0.002, pz + 0.063), blue, outline=False))
    o.append(R.box("door", (0.09, 0.012, 0.112), (0.05, -d / 2 - 0.006, pz + 0.056), door, bevel=0.002, outline=False))
    o.append(rod("handle", (0.083, -d / 2 - 0.019, pz + 0.032), (0.083, -d / 2 - 0.019, pz + 0.082), 0.0034, iron(), segs=10))
    for z in (0.02, 0.092):
        o.append(R.box("hinge", (0.016, 0.004, 0.007), (0.012, -d / 2 - 0.013, pz + z), iron(), outline=False))
    o.append(R.box("roof", (w + 0.03, d + 0.03, 0.014), (0, 0, pz + h + 0.007), mat("coldRoof", 0x78909E, rough=0.45, metal=0.55), bevel=0.004, outline=False))
    unit = mat("unit", 0x8C969C, rough=0.5, metal=0.4)
    o.append(R.box("unit", (0.085, 0.075, 0.045), (-0.07, 0.01, pz + h + 0.0365), unit, bevel=0.004, outline=False))
    top = pz + h + 0.0595
    o.append(R.cylinder("fanWell", 0.029, 0.029, 0.003, (-0.07, 0.01, top + 0.001), mat("fanDark", 0x15181B), segs=24, outline=False))
    for i in range(6):
        a = i * math.tau / 6
        o.append(R.box("blade", (0.024, 0.008, 0.0014), (-0.07 + math.cos(a) * 0.013, 0.01 + math.sin(a) * 0.013, top + 0.0032), iron(), rot_z=a + 0.3, outline=False))
    for rr in (0.012, 0.022, 0.030):
        for i in range(24):
            a0, a1 = i * math.tau / 24, (i + 1) * math.tau / 24
            o.append(rod("grille", (-0.07 + math.cos(a0) * rr, 0.01 + math.sin(a0) * rr, top + 0.006), (-0.07 + math.cos(a1) * rr, 0.01 + math.sin(a1) * rr, top + 0.006), 0.0009, steel(), segs=4))
    o.append(rod("pipe", (-0.03, 0.01, pz + h + 0.035), (0.01, 0.01, pz + h + 0.014), 0.0045, iron(), segs=8))
    potato = mats("potato", 0xA98452, 0x97744A, 0xB8955F, rough=0.9, scale=260)
    for i, (x, z) in enumerate(((-0.10, 0.0), (-0.045, 0.0), (-0.07, 0.027))):
        y = -d / 2 - 0.07
        o.append(R.box("crateFloor%d" % i, (0.05, 0.05, 0.003), (x, y, z + 0.0015), wood(2), outline=False))
        for sx in (-1, 1):
            for sy in (-1, 1):
                o.append(R.box("cratePost", (0.005, 0.005, 0.027), (x + sx * 0.0235, y + sy * 0.0235, z + 0.0135), wood(1), outline=False))
            for dz in (0.008, 0.021):
                o.append(R.box("slatX", (0.05, 0.003, 0.007), (x, y + sx * 0.025, z + dz), wood(2), outline=False))
                o.append(R.box("slatY", (0.003, 0.05, 0.007), (x + sx * 0.025, y, z + dz), wood(2), outline=False))
        b = R.Batch("potatoes%d" % i)
        heap(b, rnd, potato, x, y, z + 0.022, 0.019, 0.019, 0.008, 30, 0.0072, flat=0.72)
        o += b.objects()
    R.back_details(o, w, d, pz + 0.1, mat("ventDark", 0x17120E))
    return R.group(o, scale=R.BUILDING_SCALE * R.GRANARY_SCALE)


# ---------------------------------------------------------------- water: the well, the tube well, the pump

def stone_ring(o, rnd, r, z0, z1, courses, blocks, depth=0.022):
    stones = mats("wellStone", 0x9C9486, 0x8A8276, 0xABA293, 0x7C766C, rough=0.95, grain=0.3, scale=160)
    o.append(R.cylinder("core", r - 0.006, r - 0.006, z1 - z0 - 0.002, (0, 0, (z0 + z1) / 2 - 0.001), mortar(), segs=40, outline=False))
    ch = (z1 - z0) / courses
    for c in range(courses):
        for i in range(blocks):
            a = (i + (c % 2) * 0.5 + rnd.uniform(-0.06, 0.06)) * math.tau / blocks
            o.append(R.box("stone", (depth + rnd.uniform(-0.002, 0.003), r * math.tau / blocks - 0.0035, ch - 0.0028),
                           (math.cos(a) * (r - depth / 2 + 0.003), math.sin(a) * (r - depth / 2 + 0.003), z0 + ch * (c + 0.5)),
                           stones[rnd.randrange(4)], rot_z=a, bevel=0.0028, outline=False))


def tiled_roof(o, rnd, w, d, h, z, overhang, rows=5, cols=15):
    """A small gable roof, ridge along x, of terracotta tiles row on row."""
    tiles = mats("roofTile", 0xA9502F, 0x964426, 0xB86038, rough=0.78, grain=0.22, scale=200)
    w2, d2 = w / 2 + overhang, d / 2 + overhang
    o.append(R.gable_roof("underTiles", w, d, h - 0.004, z - 0.003, tiles[1], overhang=overhang - 0.004, outline=False))
    pitch, slope = math.atan2(h, d2), math.hypot(h, d2)
    for sy in (-1, 1):
        for j in range(rows):
            t = (j + 0.5) / rows
            for i in range(cols):
                x = -w2 + (i + 0.5) * 2 * w2 / cols
                o.append(R.cylinder("tile", 2 * w2 / cols * 0.5, 2 * w2 / cols * 0.42, slope / rows * 1.22,
                                    (x + rnd.uniform(-0.001, 0.001), sy * d2 * (1 - t), z + h * t + 0.002),
                                    tiles[rnd.randrange(3)], segs=10, smooth=True, outline=False,
                                    rot=(Matrix.Rotation(-sy * pitch, 3, "X") @ Matrix.Rotation(math.radians(90 * sy), 3, "X"))))
    o.append(rod("ridgeTile", (-w2, 0, z + h + 0.004), (w2, 0, z + h + 0.004), 0.008, tiles[0], segs=12))


def model_well(pump=False):
    """The well: a parapet of dressed stone round dark water, two timber posts, an axle with its pulley and rope, a terracotta-tiled roof and
    a brass pot. With a pump: the electric pump on its plinth against the parapet, its pipes and switch box."""
    rnd = random.Random(290)
    o = []
    if pump:
        pipe = mat("pipe", 0x4E555C, rough=0.4, metal=0.7)
        o += [R.box("pumpPlinth", (0.075, 0.05, 0.018), (0, -0.115, 0.009), concrete(0), bevel=0.003, outline=False),
              rod("motor", (-0.032, -0.115, 0.036), (0.008, -0.115, 0.036), 0.017, mat("pumpMotor", 0x25645A, rough=0.45, metal=0.35), segs=22)]
        for k in range(6):
            o.append(rod("fin%d" % k, (-0.029 + k * 0.0055, -0.115, 0.036), (-0.0268 + k * 0.0055, -0.115, 0.036), 0.0188, mat("pumpFin", 0x1D4E46, rough=0.5, metal=0.35), segs=22))
        o += [rod("volute", (0.010, -0.115, 0.036), (0.026, -0.115, 0.036), 0.021, mat("pumpBody", 0x25588E, rough=0.45, metal=0.35), segs=24),
              rod("suctionUp", (0.03, -0.115, 0.036), (0.03, -0.115, 0.106), 0.006, pipe),
              rod("suctionOver", (0.03, -0.115, 0.105), (0.03, -0.045, 0.105), 0.006, pipe),
              rod("suctionDown", (0.03, -0.045, 0.106), (0.03, -0.045, 0.058), 0.006, pipe),
              rod("delivery", (0.034, -0.12, 0.022), (0.034, -0.162, 0.014), 0.007, pipe),
              R.box("switch", (0.02, 0.012, 0.026), (-0.012, -0.075, 0.12), mat("switchBox", 0xA9A294, rough=0.6), bevel=0.002, outline=False),
              rod("switchPost", (-0.012, -0.075, 0.0), (-0.012, -0.075, 0.11), 0.0035, iron(), segs=8),
              rod("cable", (-0.012, -0.077, 0.108), (-0.018, -0.112, 0.052), 0.0016, mat("cable", 0x141414, rough=0.6), segs=6)]
        turn = Matrix.Rotation(math.radians(R.PUMP_TURN), 4, "Z")
        for part in o:
            part.matrix_world = turn @ part.matrix_world
    stone_ring(o, rnd, 0.0875, 0.0, 0.072, 4, 17)
    lip = mats("lipStone", 0xB2A999, 0xA29989, rough=0.92, grain=0.25, scale=150)
    for i in range(12):
        a = (i + 0.5) * math.tau / 12
        o.append(R.box("lip", (0.027, 0.093 * math.tau / 12 - 0.0025, 0.016), (math.cos(a) * 0.081, math.sin(a) * 0.081, 0.077), lip[i % 2], rot_z=a, bevel=0.003, outline=False))
    o.append(R.cylinder("wellDark", 0.069, 0.069, 0.003, (0, 0, 0.0815), mat("wellDark", 0x12201F, rough=1.0), segs=40, outline=False))
    o.append(R.cylinder("water", 0.064, 0.064, 0.003, (0, 0, 0.083), water("wellWater", 0x244A4E), segs=40, outline=False))
    for s in (-1, 1):
        o.append(R.box("post%d" % s, (0.016, 0.016, 0.20), (s * 0.075, 0, 0.17), wood(0), bevel=0.002, outline=False))
        for dy in (-1, 1):
            o.append(rod("brace", (s * 0.075, dy * 0.002, 0.235), (s * 0.075, dy * 0.045, 0.268), 0.0036, wood(1), segs=8))
    o.append(rod("axle", (-0.085, 0, 0.215), (0.085, 0, 0.215), 0.0075, wood(1), segs=14))
    o.append(rod("pulley", (-0.008, 0, 0.215), (0.008, 0, 0.215), 0.023, wood(2), segs=24))
    o.append(rod("pulleyRim", (-0.003, 0, 0.215), (0.003, 0, 0.215), 0.0245, iron(), segs=24))
    o.append(rod("rope", (0, -0.022, 0.215), (0, -0.022, 0.092), 0.0028, rope(), segs=8))
    brass = mat("brass", 0xC79A36, rough=0.32, metal=0.9)
    o.append(R.sphere("lota", 0.021, (0.052, -0.082, 0.101), brass, scale=(1, 1, 0.85), segs=24, rings=14, outline=False))
    o.append(R.cylinder("lotaNeck", 0.011, 0.014, 0.012, (0.052, -0.082, 0.120), brass, segs=20, smooth=True, outline=False))
    o.append(R.cylinder("lotaLip", 0.016, 0.016, 0.003, (0.052, -0.082, 0.126), brass, segs=20, outline=False))
    tiled_roof(o, rnd, 0.20, 0.13, 0.057, 0.263, 0.015)
    return R.group(o, rot_z=math.radians(-90), scale=R.BUILDING_SCALE)


def pour(o, rnd, p0, p1, r, splash_z, name="pour"):
    """Water pouring from a pipe's mouth: a falling stream that thickens and breaks, foam and drops where it lands. A still picture."""
    foam = mat("foam", 0xDDEBEE, rough=0.25, grain=0.1, scale=300)
    stream = mat("stream", 0xA9CDD6, rough=0.12, grain=0.12, scale=200)
    p0, p1 = Vector(p0), Vector(p1)
    mid = p0.lerp(p1, 0.45) + Vector((0, 0, (p0.z - p1.z) * 0.28))
    pts = [p0, p0.lerp(mid, 0.55) + Vector((0, 0, 0.002)), mid, mid.lerp(p1, 0.55) + Vector((0, 0, 0.003)), p1]
    for i in range(4):
        o.append(rod("%s%d" % (name, i), tuple(pts[i]), tuple(pts[i + 1]), r * (0.85 + i * 0.14), stream, segs=10))
    b = R.Batch(name + "Foam")
    heap(b, rnd, [foam], p1.x, p1.y, splash_z, r * 3.2, r * 3.2, r * 1.2, 40, r * 0.6, flat=0.65)
    for i in range(14):
        a = rnd.uniform(0, math.tau)
        b.sphere(foam, r * rnd.uniform(0.18, 0.34), Matrix.Translation((p1.x + math.cos(a) * r * rnd.uniform(3, 5), p1.y + math.sin(a) * r * rnd.uniform(3, 5), splash_z + rnd.uniform(0.002, 0.012))), segs=6, rings=4)
    o += b.objects()


def hauz(o, x, y, w, d, h=0.035, t=0.009):
    """A small cement tank, open at the top, holding water."""
    cement = concrete(0)
    o.append(R.box("tankFloor", (w - 0.003, d - 0.003, 0.006), (x, y, 0.0035), concrete(1), outline=False))
    for s in (-1, 1):
        o.append(R.box("tankSide%d" % s, (t, d, h), (x + s * (w / 2 - t / 2), y, h / 2), cement, bevel=0.0022, outline=False))
        o.append(R.box("tankEnd%d" % s, (w - 2 * t, t, h), (x, y + s * (d / 2 - t / 2), h / 2), cement, bevel=0.0022, outline=False))
    o.append(R.box("tankWater", (w - 2 * t + 0.001, d - 2 * t + 0.001, 0.004), (x, y, h - 0.008), water("tankWater", 0x3E7078), outline=False))


def model_pump_outlet():
    rnd = random.Random(291)
    pipe = mat("pipe", 0x4E555C, rough=0.4, metal=0.7)
    o = [rod("riser", (0, 0.045, 0.0), (0, 0.045, 0.062), 0.009, pipe), rod("spout", (0, 0.047, 0.060), (0, 0.016, 0.060), 0.009, pipe),
         rod("collar", (0, 0.045, 0.012), (0, 0.045, 0.020), 0.0125, iron())]
    hauz(o, 0, -0.01, 0.11, 0.07)
    pour(o, rnd, (0, 0.016, 0.058), (0, 0.003, 0.030), 0.0058, 0.029)
    return R.group(o, scale=R.BUILDING_SCALE * 0.8)


def model_tubewell():
    """The borewell's pump room: brick laid course by course, a cement slab roof, a plank door, the pipe pouring into a tank and its channel."""
    rnd = random.Random(292)
    pipe = mat("pipe", 0x4E555C, rough=0.4, metal=0.7)
    o = [R.box("floor", (0.146, 0.126, 0.004), (0, 0.03, 0.002), concrete(1), outline=False),
         R.box("inner", (0.134, 0.114, 0.106), (0, 0.03, 0.055), mortar(), outline=False)]
    b = R.Batch("pumpRoom")
    for x0, y0, x1, y1 in ((-0.075, -0.030, 0.075, -0.030), (-0.075, 0.090, 0.075, 0.090), (-0.070, -0.035, -0.070, 0.095), (0.070, -0.035, 0.070, 0.095)):
        brick_wall(b, rnd, x0, y0, x1, y1, 0.0, 0.11, thick=0.012)
    o += b.objects()
    o.append(R.box("roof", (0.17, 0.15, 0.014), (0, 0.03, 0.117), concrete(2), bevel=0.003, outline=False))
    o += plank_door("door", -0.035, -0.0365, 0.040, 0.042, 0.072, 0x2F5E76)
    o.append(rod("pipe", (0.035, -0.036, 0.065), (0.035, -0.092, 0.065), 0.009, pipe))
    hauz(o, 0.035, -0.115, 0.11, 0.07)
    pour(o, rnd, (0.035, -0.092, 0.063), (0.035, -0.105, 0.030), 0.0058, 0.029)
    o.append(R.box("channel", (0.033, 0.199, 0.006), (0.035, -0.25, 0.0035), concrete(1), outline=False))
    for s in (-1, 1):
        o.append(R.box("channelLip%d" % s, (0.006, 0.2, 0.013), (0.035 + s * 0.015, -0.25, 0.0065), concrete(0), bevel=0.0015, outline=False))
    o.append(R.box("channelWater", (0.025, 0.2, 0.003), (0.035, -0.25, 0.008), water("tankWater", 0x3E7078), outline=False))
    return R.group(o, scale=R.BUILDING_SCALE)


def model_solar_panel():
    """A pump's solar panel on a roof: dark blue cells under glass in an aluminium frame, tilted on two rails and four short stubs. The game
    lays it on the founder's roof (the well's pump) and on the borewell's pump room (the owner, 2026-11-29)."""
    frame = mat("pvFrame", 0xAEB4BA, rough=0.35, metal=0.85)
    cell = mat("pvCell", 0x13294F, rough=0.12, grain=0.12, scale=90, metal=0.45)
    line = mat("pvLine", 0x8E9AAC, rough=0.4, metal=0.6)
    tilt = Matrix.Rotation(math.radians(SOLAR_TILT), 3, "X")
    t4 = Matrix.Translation((0, 0, SOLAR_Z)) @ tilt.to_4x4()
    o = [R.box("frame", (0.22, 0.15, 0.010), (0, 0, SOLAR_Z), frame, rot=tilt, bevel=0.002, outline=False)]

    def on_panel(name, size, loc, m):
        part = R.box(name, size, (0, 0, 0), m, outline=False)
        part.matrix_world = t4 @ Matrix.Translation(loc)
        o.append(part)

    for i in range(6):
        for j in range(4):
            on_panel("cell", (0.0310, 0.0300, 0.002), (-0.0825 + i * 0.033, -0.048 + j * 0.032, 0.0058), cell)
            for dx in (-0.007, 0.007):
                on_panel("bus", (0.0007, 0.0300, 0.0006), (-0.0825 + i * 0.033 + dx, -0.048 + j * 0.032, 0.0071), line)
    for x, y, ww, hh in ((0, 0.0715, 0.22, 0.007), (0, -0.0715, 0.22, 0.007), (-0.1065, 0, 0.007, 0.15), (0.1065, 0, 0.007, 0.15)):
        on_panel("lip", (ww, hh, 0.004), (x, y, 0.0065), frame)
    galv = mat("galv", 0x6F7A82, rough=0.45, metal=0.8)
    for y in (-0.045, 0.045):
        on_panel("rail", (0.236, 0.008, 0.007), (0, y, -0.0085), galv)
        for x in (-0.095, 0.095):
            on_panel("stub", (0.008, 0.008, 0.018), (x, y, -0.018), galv)
    return R.group(o, scale=R.YARD_PROP_SCALE * 0.94)   # square to the roofs, so narrower to fit today's frame


# ---------------------------------------------------------------- beside the houses (moved here from US-280, the owner, 2026-11-29)

def model_village_haystack():
    """A haystack of paddy straw built round a pole: straw by the strand falling down its sides, a rope band, a tied top."""
    rnd = random.Random(303)
    straw = straws()
    profile = [(0.0, 0.098), (0.045, 0.108), (0.10, 0.098), (0.15, 0.072), (0.19, 0.040), (0.215, 0.012)]   # height, radius

    def radius(z):
        for (z0, r0), (z1, r1) in zip(profile, profile[1:]):
            if z <= z1:
                return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
        return profile[-1][1]

    o = [R.cylinder("core%d" % i, r0 * 0.93, r1 * 0.93, z1 - z0, (0, 0, (z0 + z1) / 2), straw[1], segs=36, smooth=True, outline=False)
         for i, ((z0, r0), (z1, r1)) in enumerate(zip(profile, profile[1:]))]
    b = R.Batch("haystack")
    for i in range(2600):
        a, z = rnd.uniform(0, math.tau), rnd.uniform(0.012, 0.214)
        top = Vector((math.cos(a) * radius(z) * 0.95, math.sin(a) * radius(z) * 0.95, z))
        low_z = max(0.002, z - rnd.uniform(0.014, 0.03))
        a2 = a + rnd.uniform(-0.12, 0.12)
        low = Vector((math.cos(a2) * radius(low_z) * rnd.uniform(1.0, 1.07), math.sin(a2) * radius(low_z) * rnd.uniform(1.0, 1.07), low_z))
        stick(b, straw[rnd.randrange(4)], low, top, 0.0015, 0.0005, segs=3)
    thatch_cone(b, rnd, old_thatch(), 0.196, 0.04, 0.245, 3, 44, strand=0.0015)
    stick(b, wood(1), (0, 0, 0.19), (0.002, 0, 0.285), 0.0048, 0.0034, segs=8)
    for z in (0.085, 0.216):
        r = radius(min(z, 0.214)) * 1.035
        for i in range(40):
            a0, a1 = i * math.tau / 40, (i + 1) * math.tau / 40
            stick(b, rope(), (math.cos(a0) * r, math.sin(a0) * r, z), (math.cos(a1) * r, math.sin(a1) * r, z), 0.002, segs=4)
    loose(b, rnd, straw, 0, 0, 0.002, 0.108, 0.108, 170, 0.02, lift=0.004)
    return R.refit(R.group(o + b.objects(), scale=R.BUILDING_SCALE), 0, 0.75)


def model_village_charpai():
    """A rope cot set out in a yard: turned legs, a wooden frame, the rope woven both ways."""
    return R.group(charpai(0, 0, along=0.16, across=0.08, quilt=False), rot_z=math.radians(20), scale=1.3)


# ---------------------------------------------------------------- irrigation on the fields

def canal_base(b, rnd, o):
    """What the canal keeps wet or dry: the concrete lining open at the top, the beaten footpath on the river side, the grass verge."""
    o.append(R.box("bed", (0.999, 0.082, 0.012), (0, 0, 0.0065), concrete(1), outline=False))
    for s in (-1, 1):
        o.append(R.box("lining%d" % s, (1.0, 0.0115, 0.022), (0, s * 0.03675, 0.011), concrete(0), outline=False))
    for k in range(1, 5):                                                     # casting joints in the lining
        for s in (-1, 1):
            b.box(concrete(1), (0.0022, 0.0125, 0.0008), Matrix.Translation((-0.5 + k * 0.2, s * 0.03675, 0.0224)))
    path = mats("path", 0xA9875C, 0x987850, 0xB99A6C, rough=1.0, grain=0.2, scale=220)
    o.append(R.box("path", (1.0, 0.04, 0.011), (0, 0.06, 0.0055), path[0], outline=False))
    for i in range(90):
        b.sphere(path[rnd.randrange(3)], rnd.uniform(0.0022, 0.0046), Matrix.Translation((rnd.uniform(-0.495, 0.495), rnd.uniform(0.045, 0.077), 0.0115)), scale=(1.3, 1, 0.45), segs=6, rings=4)
    o.append(R.box("verge", (1.0, 0.03, 0.01), (0, -0.0575, 0.005), mat("vergeTurf", 0x5C7E2C, rough=1.0, grain=0.3, scale=260), outline=False))
    grass = mats("vergeGrass", 0x5E8A2C, 0x74A038, 0x8CAA48, rough=0.85, grain=0.1, scale=300)
    for i in range(620):
        x, y = rnd.uniform(-0.496, 0.496), rnd.uniform(-0.070, -0.046)
        p = Vector((x, y, 0.009))
        stick(b, grass[rnd.randrange(3)], p, p + Vector((rnd.uniform(-0.006, 0.006), rnd.uniform(-0.006, 0.006), rnd.uniform(0.006, 0.02))), 0.0016, 0.0002, segs=3)


def model_canal(frame=0):
    """The minor canal in water: the river's water drifting west to east. Frame 0 is the still picture; frame n of 12 leads into the next,
    and one segment meets the next at every frame."""
    rnd = random.Random(293)
    o, b = [], R.Batch("canal")
    canal_base(b, rnd, o)
    keep = G.FRAME
    G.FRAME = frame
    try:
        o.append(R.box("water", (1.0, 0.0625, 0.004), (0, 0, 0.0185), G.top_material("water", 0x4F8FA6), outline=False))
    finally:
        G.FRAME = keep
    return o + b.objects()


def model_canal_dry():
    """The canal shut for the dry season: cracked mud in the bed and two shrinking puddles."""
    rnd = random.Random(294)
    o, b = [], R.Batch("canalDry")
    canal_base(b, rnd, o)
    bed = mats("dryBed", 0x9C7C52, 0x8C6E48, 0xAC8C60, rough=1.0, grain=0.22, scale=240)
    o.append(R.box("mud", (1.0, 0.0625, 0.004), (0, 0, 0.0155), bed[0], outline=False))
    crack = mat("crack", 0x4E3722, rough=1.0)
    x = -0.49
    while x < 0.49:                                                           # cracked plates: crooked cracks across and along
        y = -0.03
        px = x + rnd.uniform(-0.008, 0.008)
        while y < 0.03:
            ny, nx = min(0.031, y + rnd.uniform(0.012, 0.024)), px + rnd.uniform(-0.012, 0.012)
            stick(b, crack, (px, y, 0.0178), (nx, ny, 0.0178), 0.0012, segs=3)
            if rnd.random() < 0.5:
                stick(b, crack, (nx, ny, 0.0178), (nx + rnd.uniform(0.015, 0.035), ny + rnd.uniform(-0.012, 0.012), 0.0178), 0.001, segs=3)
            y, px = ny, nx
        x += rnd.uniform(0.032, 0.05)
    for i in range(70):
        b.sphere(bed[rnd.randrange(3)], rnd.uniform(0.002, 0.0042), Matrix.Translation((rnd.uniform(-0.49, 0.49), rnd.uniform(-0.028, 0.028), 0.0176)), scale=(1.2, 1, 0.4), segs=6, rings=4)
    for k, px in enumerate((-0.22, 0.31)):
        o.append(R.sphere("puddle%d" % k, 0.036, (px, rnd.uniform(-0.008, 0.008), 0.0176), water("puddle", 0x4A6660), scale=(1.1, 0.46, 0.045), segs=24, rings=8, outline=False))
    return o + b.objects()


def model_channel(dry=False):
    """A field channel: a narrow lined nali along the field's edge, still water in it, or its dry mud bottom."""
    rnd = random.Random(295)
    o, b = [R.box("bed", (0.047, 0.999, 0.012), (0, 0, 0.0065), concrete(1), outline=False)], R.Batch("channel")
    for s in (-1, 1):
        o.append(R.box("lining%d" % s, (0.0095, 1.0, 0.02), (s * 0.02025, 0, 0.01), concrete(0), outline=False))
        for k in range(1, 5):
            b.box(concrete(1), (0.0105, 0.0022, 0.0008), Matrix.Translation((s * 0.02025, -0.5 + k * 0.2, 0.0204)))
    if dry:
        bed = mats("dryBed", 0x9C7C52, 0x8C6E48, 0xAC8C60, rough=1.0, grain=0.22, scale=240)
        o.append(R.box("mud", (0.0315, 1.0, 0.004), (0, 0, 0.014), bed[0], outline=False))
        crack = mat("crack", 0x4E3722, rough=1.0)
        y = -0.49
        while y < 0.49:
            stick(b, crack, (-0.015, y + rnd.uniform(-0.01, 0.01), 0.0162), (rnd.uniform(-0.004, 0.006), y + rnd.uniform(-0.006, 0.012), 0.0162), 0.001, segs=3)
            stick(b, crack, (rnd.uniform(-0.004, 0.006), y + rnd.uniform(-0.006, 0.012), 0.0162), (0.015, y + rnd.uniform(-0.008, 0.016), 0.0162), 0.001, segs=3)
            y += rnd.uniform(0.026, 0.044)
        for i in range(50):
            b.sphere(bed[rnd.randrange(3)], rnd.uniform(0.0018, 0.0034), Matrix.Translation((rnd.uniform(-0.013, 0.013), rnd.uniform(-0.49, 0.49), 0.016)), scale=(1.2, 1, 0.4), segs=6, rings=4)
    else:
        o.append(R.box("water", (0.0315, 1.0, 0.004), (0, 0, 0.0155), water("channelWater", 0x3F7886), outline=False))
    return o + b.objects()


def model_canal_end():
    lining = concrete(0)
    o = [R.box("headwall", (0.03, 0.13, 0.05), (0, 0, 0.025), lining, bevel=0.004, outline=False),
         R.box("cope", (0.037, 0.137, 0.008), (0, 0, 0.052), concrete(2), bevel=0.002, outline=False),
         rod("pipeRim", (-0.0145, 0, 0.022), (-0.019, 0, 0.022), 0.027, concrete(1), segs=24),
         rod("mouth", (-0.018, 0, 0.022), (-0.0205, 0, 0.022), 0.021, mat("culvert", 0x141A1C, rough=1.0), segs=24)]
    return R.group(o)


def model_channel_gate():
    """The outlet where a channel leaves the canal: a low cement box with a steel slide gate and its small wheel."""
    gate = mat("gateSteel", 0x3F5864, rough=0.45, metal=0.7)
    red = mat("gateWheel", 0x9E3424, rough=0.5, metal=0.4)
    o = [R.box("box", (0.06, 0.05, 0.022), (0, 0, 0.011), concrete(0), bevel=0.003, outline=False),
         R.box("gate", (0.042, 0.007, 0.03), (0, 0, 0.033), gate, bevel=0.0008, outline=False)]
    for sx in (-1, 1):
        o.append(R.box("guide%d" % sx, (0.005, 0.012, 0.036), (sx * 0.0235, 0, 0.036), iron(), outline=False))
    o.append(rod("spindle", (0, 0, 0.044), (0, 0, 0.053), 0.0022, iron(), segs=8))
    for i in range(20):
        a0, a1 = i * math.tau / 20, (i + 1) * math.tau / 20
        o.append(rod("wheel", (math.cos(a0) * 0.0115, math.sin(a0) * 0.0115, 0.053), (math.cos(a1) * 0.0115, math.sin(a1) * 0.0115, 0.053), 0.002, red, segs=6))
    for i in range(3):
        a = i * math.pi / 3
        o.append(rod("spoke", (math.cos(a) * 0.011, math.sin(a) * 0.011, 0.053), (-math.cos(a) * 0.011, -math.sin(a) * 0.011, 0.053), 0.0012, red, segs=6))
    return R.group(o, scale=R.BUILDING_SCALE * 0.7)


def model_drip():
    """Drip on an acre: a black lateral along each ridge with its drippers, a PVC header across the near edge, a blue filter and its valve."""
    rnd = random.Random(296)
    lateral = mat("dripLateral", 0x17181B, rough=0.45, grain=0.1)
    dripper = mat("dripper", 0x3A9E48, rough=0.45)
    header = mat("dripHeader", 0xC9C6BC, rough=0.4, grain=0.12, scale=60)
    b = R.Batch("drip")
    for x in R.RIDGE_X:
        prev = None
        for j in range(25):
            y = -0.38 + j * 0.76 / 24
            p = (x + 0.035 + (rnd.uniform(-0.004, 0.004) if 0 < j < 24 else 0.0), y, 0.009)
            if prev:
                stick(b, lateral, prev, p, 0.0066, segs=8)
            prev = p
        for j in range(8):
            y = -0.33 + j * 0.095
            stick(b, dripper, (x + 0.035, y - 0.009, 0.010), (x + 0.035, y + 0.009, 0.010), 0.0092, segs=10)
        stick(b, header, (x + 0.035, -0.396, 0.010), (x + 0.035, -0.372, 0.010), 0.0095, segs=10)
    o = b.objects()
    o.append(rod("header", (-0.42, -0.39, 0.010), (0.45, -0.39, 0.010), 0.0105, header, segs=12))
    blue = mat("dripFilter", 0x1F4E8C, rough=0.4, metal=0.25)
    red = mat("dripValve", 0x9E3424, rough=0.5, metal=0.3)
    o += [rod("filter", (0.45, -0.39, 0.0), (0.45, -0.39, 0.060), 0.022, blue, segs=24),
          rod("filterBand", (0.45, -0.39, 0.018), (0.45, -0.39, 0.023), 0.0235, mat("filterBlack", 0x15171A, rough=0.5), segs=24),
          rod("filterCap", (0.45, -0.39, 0.060), (0.45, -0.39, 0.072), 0.025, header, segs=24),
          rod("valve", (0.402, -0.39, 0.030), (0.428, -0.39, 0.030), 0.011, header, segs=14),
          rod("valveStem", (0.414, -0.39, 0.03), (0.414, -0.39, 0.052), 0.003, iron(), segs=8),
          R.box("valveHandle", (0.030, 0.007, 0.005), (0.414, -0.39, 0.054), red, rot_z=math.radians(35), bevel=0.0015, outline=False)]
    return o


# ---------------------------------------------------------------- the cattle yard

def model_shed(part):
    """The cattle shed: a concrete floor open to the front, brick walls laid course by course, brick pillars, bamboo stall rails, straw
    bedding, a lean-to of corrugated tin on purlins, and the lime-washed feed room with its plank door. building: the pillars and a low
    wall up, tin sheets and bricks waiting."""
    rnd = random.Random(297)
    front = part == "front"   # only what stands in front of an animal lying in a bay: the front pillars and the tin roof, drawn over the animals
    o = [] if front else [R.box("floor", (0.50, 0.22, 0.025), (0, 0, 0.0125), concrete(0), bevel=0.004, outline=False)]
    b = R.Batch("shed")
    bf = R.Batch("shedFront")   # the front pillars; in front mode the rest is built only so the random bricks fall as they do in the whole shed
    pillars = (-0.24, -0.08, 0.08)

    def pillar(x, y, z0, h, ragged=False):
        brick_wall(bf if front and y < 0 else b, rnd, x - 0.012, y, x + 0.012, y, z0, z0 + h, thick=0.022, length=0.024, ragged=ragged)

    if part == "building":
        brick_wall(b, rnd, -0.25, 0.1, 0.11, 0.1, 0.025, 0.07, thick=0.025, ragged=True)
        for x in pillars:
            pillar(x, -0.1, 0.025, 0.11)
        brick_stack(b, rnd, -0.155, 0.0, 3, 2)
        loose(b, rnd, mats("grit", 0xC9AC74, 0x968E82, rough=1.0), -0.03, -0.02, 0.026, 0.06, 0.05, 90, 0.006, r=0.0022, lift=0.002)
        o += b.objects()
        for i in range(4):
            o.append(tin_sheet("sheet%d" % i, 0.16, 0.10, 0.030 + i * 0.0085, tin(), ribs=9, amp=0.0035, cx=0.16, cy=-0.02 + i * 0.002, rot_z=math.radians(3 * i - 4)))
        return R.group(o, scale=R.SHED_SCALE)
    brick_wall(b, rnd, -0.25, 0.1, 0.11, 0.1, 0.025, 0.125, thick=0.025)
    brick_wall(b, rnd, -0.245, -0.1, -0.245, 0.09, 0.025, 0.125, thick=0.025)
    for x in pillars:
        pillar(x, -0.1, 0.025, 0.18)
        pillar(x, 0.1, 0.025, 0.15)
    if front:
        slope = math.radians(-11)
        for i, x in enumerate((-0.21, -0.07, 0.07, 0.21)):
            o.append(tin_sheet("roof%d" % i, 0.144, 0.28, 0.215 + i * 0.0007, tin(), tilt=slope, ribs=7, amp=0.0042, cx=x))
        o.append(tin_sheet("rustPatch", 0.086, 0.17, 0.2185, rusty(), tilt=slope, ribs=4, amp=0.0044, cx=-0.13, cy=0.02))
        return R.group(o + bf.objects(), scale=R.SHED_SCALE)
    for x in (-0.16, 0.0):
        for z in (0.055, 0.085):
            stick(b, bamboo(), (x, -0.085, z), (x, 0.085, z), 0.0048, 0.0042, segs=10)
        for y in (-0.08, 0.08):
            stick(b, wood(1), (x, y, 0.025), (x, y, 0.098), 0.0055, 0.0048, segs=8)
    bedding = straws()
    loose(b, rnd, bedding, -0.08, -0.01, 0.027, 0.15, 0.085, 420, 0.026, r=0.0012, lift=0.008)
    tilt = Matrix.Rotation(math.radians(-11), 4, "X")
    for yy in (-0.11, -0.02, 0.09):                                           # purlins under the sheets
        p = tilt @ Vector((0, yy, -0.012))
        stick(b, wood(0), (-0.265, p.y, 0.215 + p.z), (0.265, p.y, 0.215 + p.z), 0.005, segs=8)
    o += b.objects()
    lime = mat("shedLime", 0xCDBB98, rough=0.97, grain=0.14, scale=70)
    o.append(R.box("feedroom", (0.12, 0.22, 0.17), (0.19, 0.0, 0.11), lime, bevel=0.002, outline=False))
    o.append(R.box("feedskirt", (0.122, 0.222, 0.025), (0.19, 0.0, 0.037), mud(0), outline=False))
    o += plank_door("feedDoor", 0.19, -0.110, 0.078, 0.052, 0.098, 0x3E6E78)
    o.append(R.box("window", (0.008, 0.06, 0.045), (0.2505, 0.02, 0.14), mat("windowDark", 0x1E140D), outline=False))
    for i in (-1.5, -0.5, 0.5, 1.5):
        o.append(rod("bar", (0.256, 0.02 + i * 0.014, 0.118), (0.256, 0.02 + i * 0.014, 0.162), 0.0019, iron(), segs=6))
    o.append(R.box("sign", (0.07, 0.006, 0.025), (0.19, -0.113, 0.16), mat("signBoard", 0xC9A03C, rough=0.7, scale=90), outline=False))
    slope = math.radians(-11)
    for i, (x, ww, m) in enumerate(((-0.21, 0.14, tin()), (-0.07, 0.14, tin()), (0.07, 0.14, tin()), (0.21, 0.14, tin()))):
        o.append(tin_sheet("roof%d" % i, ww + 0.004, 0.28, 0.215 + i * 0.0007, m, tilt=slope, ribs=7, amp=0.0042, cx=x))
    o.append(tin_sheet("rustPatch", 0.086, 0.17, 0.2185, rusty(), tilt=slope, ribs=4, amp=0.0044, cx=-0.13, cy=0.02))
    drum = mat("drum", 0x1F5A9A, rough=0.45, grain=0.1, scale=60)
    o.append(R.cylinder("drum", 0.03, 0.03, 0.08, (0.27, -0.09, 0.04), drum, segs=28, smooth=True, outline=False))
    for z in (0.018, 0.058, 0.08):
        o.append(R.cylinder("drumrim", 0.0322, 0.0322, 0.0055, (0.27, -0.09, z), drum, segs=28, outline=False))
    o.append(R.cylinder("drumWater", 0.027, 0.027, 0.002, (0.27, -0.09, 0.0838), water("tankWater", 0x3E7078), segs=24, outline=False))
    return R.group(o, scale=R.SHED_SCALE)


def fodder():
    return mats("greenFodder", 0x5E9230, 0x75A83C, 0x8DB04C, 0xB4A858, rough=0.8, grain=0.1, scale=300)


def model_manger():
    """One animal's place: a small cement manger heaped with chopped green fodder, and its tethering peg with the rope round it."""
    rnd = random.Random(298)
    o = [R.box("floor", (0.082, 0.038, 0.008), (0, 0, 0.004), concrete(1), outline=False)]
    for s in (-1, 1):
        o.append(R.box("long%d" % s, (0.09, 0.008, 0.035), (0, s * 0.0185, 0.0175), concrete(0), bevel=0.0025, outline=False))
        o.append(R.box("short%d" % s, (0.008, 0.031, 0.035), (s * 0.041, 0, 0.0175), concrete(0), bevel=0.0025, outline=False))
    o.append(R.box("fillBase", (0.075, 0.03, 0.02), (0, 0, 0.018), mat("fodderBase", 0x6E8430, rough=1.0), outline=False))
    b = R.Batch("manger")
    loose(b, rnd, fodder(), 0, 0, 0.030, 0.034, 0.012, 190, 0.012, r=0.0012, lift=0.009)
    stick(b, wood(0), (0.06, 0.012, 0.0), (0.06, 0.012, 0.047), 0.0058, 0.0044, segs=10)
    for z in (0.024, 0.029):
        for i in range(12):
            a0, a1 = i * math.tau / 12, (i + 1) * math.tau / 12
            stick(b, rope(), (0.06 + math.cos(a0) * 0.007, 0.012 + math.sin(a0) * 0.007, z), (0.06 + math.cos(a1) * 0.007, 0.012 + math.sin(a1) * 0.007, z), 0.0017, segs=4)
    return R.group(o + b.objects(), rot_z=math.radians(18), scale=1.0)


def model_water_trough():
    """A round cement nand with clear water, and a steel bucket beside it."""
    o = [R.cylinder("floor", 0.05, 0.05, 0.006, (0, 0, 0.003), concrete(1), segs=40, outline=False),
         ring_wall("trough", 0.056, 0.0475, 0.0, 0.036, concrete(0), 48),
         R.cylinder("water", 0.0478, 0.0478, 0.003, (0, 0, 0.028), water("troughWater", 0x35646E), segs=40, outline=False),
         ring_wall("bucket", 0.0165, 0.0148, 0.0, 0.029, steel(), 28, base=0.0125, cx=0.075, cy=-0.02),
         R.cylinder("bucketFloor", 0.012, 0.012, 0.003, (0.075, -0.02, 0.0015), steel(), segs=24, outline=False),
         R.cylinder("bucketWater", 0.0138, 0.0138, 0.002, (0.075, -0.02, 0.022), water("troughWater", 0x35646E), segs=20, outline=False)]
    for i in range(12):
        a0, a1 = i * math.pi / 12, (i + 1) * math.pi / 12
        o.append(rod("handle", (0.075 + math.cos(a0) * 0.0165, -0.02, 0.029 + math.sin(a0) * 0.016), (0.075 + math.cos(a1) * 0.0165, -0.02, 0.029 + math.sin(a1) * 0.016), 0.0011, iron(), segs=5))
    return R.group(o, scale=1.3)


def ring_wall(name, outer, inner, z0, z1, m, segs, base=None, cx=0.0, cy=0.0):
    """A hollow round wall; base: the outer radius at the bottom when it tapers."""
    bm = bmesh.new()
    low = base if base is not None else outer
    rings = [(low, z0), (outer, z1), (inner, z1), (inner * low / outer, z0)]
    vs = [[bm.verts.new((cx + math.cos(i * math.tau / segs) * r, cy + math.sin(i * math.tau / segs) * r, z)) for i in range(segs)] for r, z in rings]
    for a, b in ((0, 1), (1, 2), (2, 3)):
        for i in range(segs):
            j = (i + 1) % segs
            bm.faces.new((vs[a][i], vs[a][j], vs[b][j], vs[b][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return R.obj_from_bm(name, bm, m, smooth=False, outline=False)


def model_straw_stack(level):
    """The bhusa stack: a brick base and a centre pole, chopped straw heaped to three heights, a thatch cap tied on the full one."""
    rnd = random.Random(299)
    o = [R.cylinder("base", 0.131, 0.131, 0.020, (0, 0, 0.0105), mud(1), segs=40, outline=False)]
    b = R.Batch("strawStack")
    bricks = brick_mats()
    for i in range(34):
        a = i * math.tau / 34
        b.box(bricks[rnd.randrange(4)], (0.022, 0.0245, 0.024), Matrix.Translation((math.cos(a) * 0.1335, math.sin(a) * 0.1335, 0.012)) @ Matrix.Rotation(a, 4, "Z"))
    stick(b, wood(1), (0, 0, 0.0), (0.002, 0, 0.33), 0.0062, 0.0042, segs=9)
    straw = straws()
    if level == "empty":
        loose(b, rnd, straw, 0, 0, 0.023, 0.11, 0.11, 130, 0.022, lift=0.004)
        return R.group(o + b.objects(), scale=R.YARD_PROP_SCALE)
    r, h = {"low": (0.12, 0.07), "mid": (0.13, 0.15), "high": (0.135, 0.25)}[level]
    o.append(R.dome("core", r * 0.95, h * 0.95, (0, 0, 0.022), straw[1]))
    for i in range(int(900 + 5200 * h)):                                      # chaff over the heap, falling down its sides
        a, t = rnd.uniform(0, math.tau), rnd.uniform(0.0, 1.0) ** 1.1
        rr = r * math.sqrt(max(0.0, 1 - t * t))
        p = Vector((math.cos(a) * rr, math.sin(a) * rr, 0.027 + h * t))
        down = Vector((math.cos(a) * h * t, math.sin(a) * h * t, -r * math.sqrt(max(0.0, 1 - t * t)))).normalized()
        d = (down + Vector((rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.6), rnd.uniform(-0.2, 0.4)))).normalized()
        stick(b, straw[rnd.randrange(4)], p - d * 0.006, p + d * rnd.uniform(0.006, 0.016), 0.0011, 0.0004, segs=3)
    loose(b, rnd, straw, 0, 0, 0.022, r * 1.06, r * 1.06, 220, 0.018, lift=0.006)
    if level == "high":
        cap = old_thatch()
        o.append(R.cylinder("capCore", 0.066, 0.006, 0.055, (0, 0, 0.025 + h + 0.014), cap[3], segs=32, outline=False))
        thatch_cone(b, rnd, cap, 0.025 + h - 0.016, 0.078, 0.025 + h + 0.05, 6, 90, strand=0.0015)
        for i in range(32):
            a0, a1 = i * math.tau / 32, (i + 1) * math.tau / 32
            stick(b, rope(), (math.cos(a0) * 0.036, math.sin(a0) * 0.036, 0.025 + h + 0.022), (math.cos(a1) * 0.036, math.sin(a1) * 0.036, 0.025 + h + 0.022), 0.0022, segs=4)
    return R.group(o + b.objects(), scale=R.YARD_PROP_SCALE)


def brick_rim(b, rnd, w, d, h, t=0.022):
    """A pit's brick-lined rim, w by d outside."""
    for y in (-d / 2 + t / 2, d / 2 - t / 2):
        brick_wall(b, rnd, -w / 2, y, w / 2, y, 0.0, h, thick=t, course=h / 2)
    for x in (-w / 2 + t / 2, w / 2 - t / 2):
        brick_wall(b, rnd, x, -d / 2 + t, x, d / 2 - t, 0.0, h, thick=t, course=h / 2)


def model_compost_pit(level):
    """The compost pit: a brick-lined pit, empty, half full or heaped with dung and straw; a spade stood in it when full."""
    rnd = random.Random(300 + level)
    o = [R.box("hole", (0.258, 0.148, 0.004), (0, 0, 0.006), mat("pitDark", 0x2A1B10, rough=1.0), outline=False)]
    b = R.Batch("compost")
    brick_rim(b, rnd, 0.30, 0.19, 0.025)
    dung = mats("dung", 0x3A2716, 0x4C341F, 0x2B1C10, 0x5E4428, rough=1.0, grain=0.4, scale=260)
    straw = straws()
    if level == 0:
        heap(b, rnd, dung, 0, 0, 0.008, 0.115, 0.06, 0.002, 60, 0.006, flat=0.35)
        loose(b, rnd, straw, 0, 0, 0.011, 0.11, 0.058, 26, 0.018)
    else:
        hgt = 0.02 if level == 1 else 0.058
        o.append(R.sphere("heap", 0.12, (0, 0, 0.018), dung[0], scale=(1.02, 0.58, hgt / 0.12), segs=28, rings=14, outline=False))
        heap(b, rnd, dung, 0, 0, 0.020, 0.116, 0.065, hgt * 0.95, 260 * level, 0.0085, flat=0.65)
        for _ in range(70 * level):
            x, y = rnd.uniform(-0.1, 0.1), rnd.uniform(-0.055, 0.055)
            z = 0.025 + hgt * math.sqrt(max(0.0, 1 - (x / 0.12) ** 2 - (y / 0.068) ** 2))
            h = rnd.uniform(0, math.tau)
            stick(b, straw[rnd.randrange(4)], (x, y, z), (x + math.cos(h) * 0.02, y + math.sin(h) * 0.02, z + rnd.uniform(-0.006, 0.006)), 0.0011, 0.0004, segs=3)
    o += b.objects()
    if level == 2:
        o.append(rod("spade", (0.185, 0.02, 0.012), (0.155, 0.02, 0.118), 0.0034, wood(2), segs=10))
        o.append(rod("grip", (0.155, 0.006, 0.118), (0.155, 0.034, 0.118), 0.0034, wood(2), segs=8))
        o.append(R.box("blade", (0.03, 0.004, 0.036), (0.186, 0.02, 0.012), iron(), bevel=0.0012, rot=Matrix.Rotation(math.radians(-16), 3, "Y"), outline=False))
    return R.group(o, scale=R.YARD_PROP_SCALE)


def tyre(name, x, y, z, r, thick, m):
    bm = bmesh.new()
    major, minor = 40, 12
    vs = [[bm.verts.new((x + (r + thick * math.cos(j * math.tau / minor)) * math.cos(i * math.tau / major),
                         y + (r + thick * math.cos(j * math.tau / minor)) * math.sin(i * math.tau / major),
                         z + thick * 0.8 * math.sin(j * math.tau / minor))) for j in range(minor)] for i in range(major)]
    for i in range(major):
        for j in range(minor):
            bm.faces.new((vs[i][j], vs[(i + 1) % major][j], vs[(i + 1) % major][(j + 1) % minor], vs[i][(j + 1) % minor]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return R.obj_from_bm(name, bm, m, smooth=True, outline=False)


def tarpaulin(name, w, d, z, lift, m, seed):
    """A tarpaulin drawn tight over a heap, creased."""
    rnd = random.Random(seed)
    waves = [(rnd.uniform(25, 90), rnd.uniform(25, 90), rnd.uniform(0, math.tau), rnd.uniform(0.0008, 0.0022)) for _ in range(7)]
    nx, ny = 60, 40
    bm = bmesh.new()
    grid = []
    for i in range(nx + 1):
        row = []
        for j in range(ny + 1):
            u, v = i / nx * 2 - 1, j / ny * 2 - 1
            dome = max(0.0, (1 - u * u) * (1 - v * v)) ** 0.55
            crease = sum(a * math.sin(fx * u * w / 2 + fy * v * d / 2 + p) for fx, fy, p, a in waves)
            row.append(bm.verts.new((u * w / 2, v * d / 2, z + lift * dome + crease * min(1.0, dome * 2.5))))
        grid.append(row)
    for i in range(nx):
        for j in range(ny):
            bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
    return R.obj_from_bm(name, bm, m, smooth=True, outline=False)


def model_silage_pit():
    """The silage pit: brick-lined, covered with a dark green tarpaulin weighted with old tyres, a sack of salt at one end."""
    rnd = random.Random(301)
    b = R.Batch("silage")
    brick_rim(b, rnd, 0.34, 0.22, 0.03)
    o = b.objects()
    o.append(tarpaulin("tarp", 0.30, 0.18, 0.032, 0.026, mat("tarp", 0x234232, rough=0.42, grain=0.08, scale=120), 301))
    rubber = mat("tyre", 0x17181A, rough=0.75, grain=0.15, scale=200)
    for i, (x, y) in enumerate(((-0.10, -0.04), (0.0, 0.05), (0.10, -0.03), (-0.05, 0.05), (0.06, -0.06), (-0.12, 0.04))):
        u, v = x / 0.15, y / 0.09
        top = 0.032 + 0.026 * max(0.0, (1 - u * u) * (1 - v * v)) ** 0.55
        o.append(tyre("tyre%d" % i, x, y, top + 0.006, 0.0175, 0.0072, rubber))
    o += sack("salt", 0.205, 0.0, 0.015, angle=1.5, hexv=0xA89F8A)
    return R.group(o, scale=R.YARD_PROP_SCALE)


def model_chaff_cutter():
    """The chaff cutter: a timber stand with its steel feed trough, the flywheel with curved blades on spokes under a red guard, a green
    motor driving it by a belt, and the chopped chaff heaped below."""
    rnd = random.Random(302)
    o = []
    for x in (-0.085, 0.085):
        for y in (-0.048, 0.048):
            o.append(R.box("leg", (0.016, 0.016, 0.046), (x, y, 0.023), wood(1), bevel=0.002, outline=False))
    o.append(R.box("deck", (0.20, 0.12, 0.012), (0, 0, 0.046), wood(0), bevel=0.002, outline=False))
    o.append(R.box("troughFloor", (0.20, 0.05, 0.004), (-0.07, 0, 0.056), steel(), outline=False))
    for s in (-1, 1):
        o.append(R.box("troughSide%d" % s, (0.20, 0.0045, 0.022), (-0.07, s * 0.027, 0.065), steel(), bevel=0.001, outline=False))
    b = R.Batch("feed")
    loose(b, rnd, fodder(), -0.105, 0, 0.060, 0.045, 0.018, 70, 0.034, r=0.0018, lift=0.012)
    o += b.objects()
    hub = (0.05, -0.004, 0.092)
    for i in range(36):
        a0, a1 = i * math.tau / 36, (i + 1) * math.tau / 36
        o.append(rod("rim", (hub[0] + math.cos(a0) * 0.046, hub[1], hub[2] + math.sin(a0) * 0.046), (hub[0] + math.cos(a1) * 0.046, hub[1], hub[2] + math.sin(a1) * 0.046), 0.0042, iron(), segs=8))
    for i in range(5):
        a = i * math.tau / 5 + 0.4
        o.append(rod("spoke", hub, (hub[0] + math.cos(a) * 0.044, hub[1], hub[2] + math.sin(a) * 0.044), 0.0032, iron(), segs=8))
    for i in range(2):
        a = i * math.pi + 1.1
        o.append(rod("knife", (hub[0] + math.cos(a) * 0.008, hub[1] - 0.006, hub[2] + math.sin(a) * 0.008), (hub[0] + math.cos(a + 0.5) * 0.04, hub[1] - 0.006, hub[2] + math.sin(a + 0.5) * 0.04), 0.0048, steel(), segs=6))
    o.append(rod("hub", (hub[0], hub[1] - 0.01, hub[2]), (hub[0], hub[1] + 0.03, hub[2]), 0.0095, steel(), segs=18))
    guard = mat("guard", 0x8E2E22, rough=0.45, metal=0.45)
    for i in range(14):
        a0, a1 = math.radians(-10 + i * 14.3), math.radians(-10 + (i + 1) * 14.3)
        o.append(rod("guard", (hub[0] + math.cos(a0) * 0.055, hub[1] + 0.004, hub[2] + math.sin(a0) * 0.055), (hub[0] + math.cos(a1) * 0.055, hub[1] + 0.004, hub[2] + math.sin(a1) * 0.055), 0.0068, guard, segs=10))
    motor = mat("motor", 0x2C5C3A, rough=0.45, metal=0.35)
    o.append(rod("motor", (0.066, 0.07, 0.062), (0.136, 0.07, 0.062), 0.026, motor, segs=24))
    for k in range(8):
        o.append(rod("fin%d" % k, (0.074 + k * 0.0072, 0.07, 0.062), (0.0768 + k * 0.0072, 0.07, 0.062), 0.0282, motor, segs=24))
    o.append(R.box("motorBase", (0.07, 0.05, 0.012), (0.10, 0.07, 0.032), iron(), outline=False))
    o.append(rod("motorPulley", (0.056, 0.07, 0.062), (0.068, 0.07, 0.062), 0.012, steel(), segs=18))
    belt = mat("belt", 0x141414, rough=0.7)
    for dz in (-0.011, 0.011):
        o.append(rod("belt", (0.061, 0.07, 0.062 + dz), (hub[0], hub[1] + 0.028, hub[2] + dz * 0.85), 0.0024, belt, segs=6))
    cut = mats("chaffBits", 0xB9A850, 0x93A63C, 0xD0B866, rough=0.85, scale=300)
    o.append(R.sphere("chaffCore", 0.045, (0.12, -0.05, 0.002), cut[0], scale=(1.0, 0.7, 0.34), segs=20, rings=10, outline=False))
    b = R.Batch("chaff")
    loose(b, rnd, cut, 0.12, -0.05, 0.006, 0.055, 0.04, 420, 0.008, r=0.0016, lift=0.014)
    o += b.objects()
    return R.group(o, scale=R.YARD_PROP_SCALE)


# ---------------------------------------------------------------- the list

def install(render, samples, animals, ground):
    """Returns (sprites, bases): the builders by name, and for each the recorded picture whose frame it is held to (a canal frame: canal_x)."""
    global R, S, A, G
    R, S, A, G = render, samples, animals, ground
    sprites = {
        "hut": model_hut,
        "home_khaprail": model_home_khaprail, "home_pucca": model_home_pucca, "home_haveli": model_home_haveli, "home_bungalow": model_home_bungalow,
        "home_khaprail_building": lambda: model_home_site("khaprail"), "home_pucca_building": lambda: model_home_site("pucca"),
        "home_haveli_building": lambda: model_home_site("haveli"), "home_bungalow_building": lambda: model_home_site("bungalow"),
        "hand_hut": lambda: model_hand_hut("done"),
        "hand_hut_building": lambda: model_hand_hut("building"),
        "family_house_building_s": lambda: R.refit(model_family_building(), R.FACINGS["s"]),
        "pucca_house_s": lambda: R.refit(model_pucca(), R.FACINGS["s"]),
        "pucca_flats_s": lambda: R.refit(model_pucca(flats=True), R.FACINGS["s"]),
        "pucca_shop_s": lambda: R.refit(model_pucca(shop="open"), R.FACINGS["s"]),
        "pucca_shop_shut_s": lambda: R.refit(model_pucca(shop="shut"), R.FACINGS["s"]),
        "big_building_s": lambda: R.refit(model_big_building(), R.FACINGS["s"]),
        "big_building_site_s": lambda: R.refit(model_big_building_site(), R.FACINGS["s"]),
        "pucca_house_building_s": lambda: R.refit(model_pucca_building(), R.FACINGS["s"]),
        "tulsi": model_tulsi, "woodpile": model_woodpile, "chhappar": model_chhappar,
        "granary": model_granary, "cold_store": model_cold_store,
        "well": model_well, "well_pump": lambda: model_well(pump=True), "pump_outlet": model_pump_outlet, "tubewell": model_tubewell,
        "solar_panel": model_solar_panel,
        "canal_x": model_canal, "canal_x_dry": model_canal_dry, "canal_end": model_canal_end,
        "channel_y": model_channel, "channel_y_dry": lambda: model_channel(dry=True), "channel_gate": model_channel_gate, "drip": model_drip,
        "cattle_shed": lambda: model_shed("done"), "cattle_shed_building": lambda: model_shed("building"), "cattle_shed_front": lambda: model_shed("front"),
        "cattle_manger": model_manger, "water_trough": model_water_trough,
        "silage_pit": model_silage_pit, "chaff_cutter": model_chaff_cutter,
        "village_haystack": model_village_haystack, "village_charpai": model_village_charpai,
    }
    for level in ("empty", "low", "mid", "high"):
        sprites["straw_stack_" + level] = (lambda l=level: (lambda: model_straw_stack(l)))()
    for level in range(3):
        sprites["compost_pit_%d" % level] = (lambda l=level: (lambda: model_compost_pit(l)))()
    bases = {name: name for name in sprites}
    bases["pucca_flats_s"] = "pucca_house_s"   # the same house let by the floor: the same frame and anchor
    bases["big_building_s"] = bases["big_building_site_s"] = "pucca_house_s"   # the same anchor; they reach past the frame (US-345)
    bases["pucca_shop_s"] = bases["pucca_shop_shut_s"] = "pucca_house_s"   # a shop below, flats above (spec 037): its frame too
    bases["cattle_shed_front"] = "cattle_shed"   # the same frame and anchor, so it lies exactly over the whole shed
    for name in sprites:
        if name.startswith("home_"):
            bases[name] = "hut"     # the founder's home keeps the hut's anchor; a larger step reaches past its frame (spec 034 AC-16)
    for f in range(G.WATER_FRAMES):
        sprites["canal_x_%d" % f] = (lambda n=f: (lambda: model_canal(n)))()
        bases["canal_x_%d" % f] = "canal_x"
    return sprites, bases
