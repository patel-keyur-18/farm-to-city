"""
US-302 (spec 036 §3.5 and §12, ADR 0232 §5): the industrial estate's pictures, realistic: a brick boundary wall one tile edge long
(along x and y), its gate on the spur road (along x) and the sign on a free plot.

  estate_wall_x/y   a brick wall between plastered piers under a concrete coping, three strands of wire above
  estate_gate_x     two tall plastered pillars with lamps, a steel sliding gate half open, the walls running into them
  plot_sign         an enamel board with a painted cog on two concrete posts: a district plot, free to buy or lease
"""
import math
import random

from mathutils import Matrix

R = S = A = G = F = B = None   # set by install()

WALL_H = 0.082      # about a man and a half beside the 6-head people
PIER = 0.03


def plaster():
    return B.mat("estatePlaster", 0xD8CBB0, rough=0.92, grain=0.2, scale=90.0)


def coping():
    return F.concrete(0)


def wire():
    return B.mat("estateWire", 0x4A4844, rough=0.55, metal=0.6)


def run(o, b, rnd, x0, x1, tag):
    """Brickwork from x0 to x1 with its coping and the wire strands above it."""
    mid, length = (x0 + x1) / 2, x1 - x0
    F.brick_wall(b, rnd, x0, 0.0, x1, 0.0, 0.0, WALL_H, thick=0.022)
    o.append(B.box("coping" + tag, (length, 0.032, 0.008), (mid, 0, WALL_H + 0.004), coping(), bevel=0.0015))
    for k, z in enumerate((0.016, 0.027)):
        o.append(B.box("wire%d%s" % (k, tag), (length, 0.0022, 0.0022), (mid, 0, WALL_H + 0.008 + z), wire()))
    n = max(1, int(length / 0.12))
    for i in range(n + 1):   # the wire's iron stays
        o.append(B.box("stay%d%s" % (i, tag), (0.004, 0.004, 0.034), (x0 + i * length / n, 0, WALL_H + 0.025), wire()))


def pier(o, x, h, tag, w=PIER):
    o.append(B.box("pier" + tag, (w, w + 0.006, h), (x, 0, h / 2), plaster(), bevel=0.002))
    o.append(B.box("cap" + tag, (w + 0.012, w + 0.018, 0.01), (x, 0, h + 0.005), coping(), bevel=0.003))


def wall(axis):
    o, b, rnd = [], R.Batch("estateWall"), random.Random(71 if axis == "x" else 72)
    run(o, b, rnd, -0.5, 0.5, "A")
    for i, x in enumerate((-0.5, 0.0, 0.5)):
        pier(o, x, WALL_H + 0.012, str(i))
    o += b.objects()
    return R.group(o, rot_z=0.0 if axis == "x" else math.radians(90))


def gate():
    o, b, rnd = [], R.Batch("estateGate"), random.Random(73)
    run(o, b, rnd, -0.5, -0.31, "L")
    run(o, b, rnd, 0.31, 0.5, "R")
    pier(o, -0.5, WALL_H + 0.012, "0")
    pier(o, 0.5, WALL_H + 0.012, "1")
    for k, x in enumerate((-0.29, 0.29)):
        pier(o, x, 0.235, "G%d" % k, w=0.075)
        o.append(B.cyl("lampStem%d" % k, 0.004, 0.004, 0.022, (x, 0, 0.255), wire(), segs=8))
        o.append(B.ball("lamp%d" % k, 0.019, (x, 0, 0.28), B.mat("estateLamp", 0xF2E6B8, rough=0.35, coat=0.4), segs=14, rings=9))
    steel = B.mat("estateGateSteel", 0x2F5D66, rough=0.5, metal=0.5, grain=0.1, scale=120.0)
    # the sliding gate, half open: a frame with upright bars, standing on its track behind the right-hand pillar
    x0, x1, y = 0.03, 0.46, 0.034
    for z in (0.016, 0.092, 0.148):
        o.append(B.box("rail%.3f" % z, (x1 - x0, 0.009, 0.011), ((x0 + x1) / 2, y, z), steel, bevel=0.001))
    for i in range(16):
        x = x0 + i * (x1 - x0) / 15
        o.append(B.box("bar%d" % i, (0.0075, 0.007, 0.152), (x, y, 0.082), steel))
        o.append(B.cyl("spike%d" % i, 0.005, 0.0005, 0.018, (x, y, 0.167), steel, segs=8))
    o.append(B.box("track", (0.8, 0.01, 0.004), (0.06, y, 0.002), wire()))
    o += b.objects()
    return R.group(o)


def plot_sign():
    o = []
    post = F.concrete(1)
    for x in (-0.055, 0.055):
        o.append(B.box("post%d" % (x > 0), (0.016, 0.016, 0.17), (x, 0, 0.085), post, bevel=0.002))
    enamel = B.mat("plotEnamel", 0x1F5A6E, rough=0.4, coat=0.5)
    cream = B.mat("plotCream", 0xEFE3C2, rough=0.5, coat=0.3)
    o.append(B.box("rim", (0.17, 0.008, 0.108), (0, -0.01, 0.155), cream, bevel=0.003))
    o.append(B.box("face", (0.156, 0.009, 0.094), (0, -0.012, 0.155), enamel, bevel=0.002))
    # a painted cog: industry, in words no one needs to read
    o.append(B.cyl("cog", 0.027, 0.027, 0.0015, (0, -0.0175, 0.155), cream, segs=32, rot=B.lie("y")))
    for k in range(8):
        a = math.tau * k / 8
        o.append(B.box("tooth%d" % k, (0.0115, 0.0016, 0.0115), (0.0315 * math.cos(a), -0.0175, 0.155 + 0.0315 * math.sin(a)), cream,
                       rot=Matrix.Rotation(-a, 3, "Y")))
    o.append(B.cyl("hub", 0.011, 0.011, 0.002, (0, -0.0185, 0.155), enamel, segs=24, rot=B.lie("y")))
    return R.group(o, rot_z=math.radians(45), scale=R.BUILDING_SCALE)


def install(render, samples, animals, ground, farm, business):
    """Returns the builders by name. They have no recorded frame: each is framed to itself."""
    global R, S, A, G, F, B
    R, S, A, G, F, B = render, samples, animals, ground, farm, business
    return {"estate_wall_x": lambda: wall("x"), "estate_wall_y": lambda: wall("y"), "estate_gate_x": gate, "plot_sign": plot_sign}
