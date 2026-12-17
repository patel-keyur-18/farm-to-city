"""
US-309 (spec 040 §3.5 and §12, ADR 0245): the highway junction's two pictures, realistic, standing on the two acres where the link road meets the highway.

  highway_gantry    a galvanised steel gantry over the highway with a blue direction board and a white arrow, a kilometre stone beside it
  highway_terminal  the truck terminal on the link road's last acre: a weighbridge, a plastered cabin with a flat roof, a red and white barrier and a lamp
Each is framed to itself (no recorded frame), like the estate's pieces.
"""
import math

from mathutils import Matrix

R = S = A = G = F = B = None   # set by install()


def steel():
    return B.mat("hwySteel", 0x9AA1A6, rough=0.45, metal=0.7, grain=0.1, scale=120.0)


def blue():
    return B.mat("hwyBlue", 0x1B5E8C, rough=0.4, coat=0.5)


def white():
    return B.mat("hwyWhite", 0xF1EEE4, rough=0.45, coat=0.3)


def red():
    return B.mat("hwyRed", 0xC03A2B, rough=0.5, coat=0.3)


def gantry():
    o = []
    for k, x in enumerate((-0.36, 0.36)):
        o.append(B.box("col%d" % k, (0.018, 0.018, 0.27), (x, 0, 0.135), steel(), bevel=0.001))
        o.append(B.box("foot%d" % k, (0.05, 0.05, 0.012), (x, 0, 0.006), F.concrete(0), bevel=0.002))
    for k, z in enumerate((0.262, 0.236)):
        o.append(B.box("chord%d" % k, (0.76, 0.008, 0.008), (0, 0, z), steel(), bevel=0.0008))
    for i in range(14):   # the truss's zigzag between the two chords
        x = -0.36 + i * 0.0554
        o.append(B.box("web%d" % i, (0.004, 0.004, 0.036), (x + 0.0277, 0, 0.249), steel(), rot=Matrix.Rotation(math.radians(30 if i % 2 else -30), 3, "Y")))
    # the board hangs from the lower chord: blue with a white rim and a white arrow ahead
    o.append(B.box("rim", (0.33, 0.006, 0.122), (0, -0.007, 0.168), white(), bevel=0.003))
    o.append(B.box("board", (0.316, 0.007, 0.108), (0, -0.0095, 0.168), blue(), bevel=0.002))
    o.append(B.box("shaft", (0.20, 0.0016, 0.016), (-0.02, -0.0135, 0.168), white()))
    for sgn in (1, -1):   # the head: two bars meeting at the tip, x = 0.10
        o.append(B.box("head%d" % (sgn > 0), (0.056, 0.0016, 0.016), (0.098 - 0.0198, -0.0135, 0.168 + sgn * 0.0198), white(), rot=Matrix.Rotation(math.radians(45 * sgn), 3, "Y")))
    for k, x in enumerate((-0.14, 0.14)):
        o.append(B.box("hang%d" % k, (0.004, 0.004, 0.056), (x, -0.002, 0.2125), steel()))
    # a kilometre stone on the verge
    o.append(B.box("stone", (0.034, 0.026, 0.05), (0.46, -0.16, 0.025), white(), bevel=0.004))
    o.append(B.box("stoneTop", (0.034, 0.026, 0.012), (0.46, -0.16, 0.056), red(), bevel=0.004))
    return R.group(o, rot_z=math.radians(90), scale=R.BUILDING_SCALE)


def terminal():
    o = []
    plaster = B.mat("hwyPlaster", 0xE6D8B8, rough=0.92, grain=0.2, scale=90.0)
    glass = B.mat("hwyGlass", 0x2A3A42, rough=0.15, coat=0.6)
    # the weighbridge: a concrete platform with its steel deck and a kerb each side
    o.append(B.box("pit", (0.46, 0.15, 0.006), (-0.08, 0.06, 0.003), F.concrete(0), bevel=0.002))
    o.append(B.box("deck", (0.40, 0.11, 0.004), (-0.08, 0.06, 0.008), B.mat("hwyDeck", 0x5B6166, rough=0.5, metal=0.6, grain=0.1, scale=100.0), bevel=0.001))
    for k in range(7):
        o.append(B.box("rib%d" % k, (0.004, 0.11, 0.0014), (-0.25 + k * 0.0285 * 1.6, 0.06, 0.0105), steel()))
    # the cabin
    o.append(B.box("cabin", (0.17, 0.11, 0.092), (0.22, -0.02, 0.046), plaster, bevel=0.002))
    o.append(B.box("roof", (0.20, 0.14, 0.008), (0.22, -0.02, 0.096), F.concrete(0), bevel=0.002))
    o.append(B.box("window", (0.07, 0.003, 0.034), (0.2, -0.0765, 0.058), glass, bevel=0.001))
    o.append(B.box("door", (0.034, 0.003, 0.062), (0.28, -0.0765, 0.034), B.mat("hwyDoor", 0x2F5D66, rough=0.5, coat=0.2), bevel=0.001))
    o.append(B.box("sign", (0.09, 0.004, 0.022), (0.22, -0.078, 0.082), blue(), bevel=0.001))
    # the barrier: a post and a red and white pole, half raised
    o.append(B.box("barrierPost", (0.018, 0.018, 0.05), (-0.34, -0.05, 0.025), steel(), bevel=0.001))
    for k in range(6):
        c = red() if k % 2 == 0 else white()
        a = math.radians(11)   # raised to the right: a turn about Y by a negative angle lifts +x
        d = 0.019 + k * 0.038
        o.append(B.box("pole%d" % k, (0.038, 0.008, 0.008), (-0.34 + d * math.cos(a), -0.05, 0.05 + d * math.sin(a)), c, rot=Matrix.Rotation(-a, 3, "Y")))
    # a lamp
    o.append(B.cyl("lampStem", 0.004, 0.004, 0.17, (0.36, 0.1, 0.085), steel(), segs=10))
    o.append(B.box("lampArm", (0.04, 0.005, 0.005), (0.34, 0.1, 0.17), steel()))
    o.append(B.box("lamp", (0.026, 0.012, 0.006), (0.325, 0.1, 0.168), B.mat("hwyLamp", 0xF2E6B8, rough=0.35, coat=0.4)))
    return R.group(o, rot_z=math.radians(90), scale=R.BUILDING_SCALE)


def install(render, samples, animals, ground, farm, business):
    """Returns the builders by name. They have no recorded frame: each is framed to itself."""
    global R, S, A, G, F, B
    R, S, A, G, F, B = render, samples, animals, ground, farm, business
    return {"highway_gantry": gantry, "highway_terminal": terminal}
