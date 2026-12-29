"""
US-279 (spec 032 §3.11): your businesses and stalls, realistic: the mill, bakery, dairy, brick kiln, tuition centre, restaurant and
kirana (finished and half-built), your five shops on your own acre and on the square's pitches, the empty pitches, the newcomers and
their carts, and the chimney smoke.

Built at the old models' places and measures (render.py), so every picture keeps its size and anchor (AC-1). Nothing shows work that
may not be happening: no smoke, steam or fire is part of a building (spec 032 §3.11). The smoke is its own picture, modelled at the
chimney's own place, so the game draws it exactly where it draws the building. Used by render_real.py.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

R = S = A = G = F = None


# ---------------------------------------------------------------- materials

def mat(name, hexv, rough=0.9, grain=0.14, scale=140.0, metal=0.0, coat=0.0):
    return A.surface("biz_" + name, hexv, rough=rough, metal=metal, grain=grain, grain_scale=scale, coat=coat)


def paint(name, hexv):
    """A painted board or painted wood."""
    return mat(name, hexv, rough=0.6, grain=0.1, scale=90.0)


def lime(name, hexv):
    """Lime wash on a wall: matt, softly blotched."""
    return mat(name, hexv, rough=0.97, grain=0.10, scale=55.0)


def cloth(name, hexv):
    return mat(name, hexv, rough=0.95, grain=0.10, scale=520.0)


def glass():
    m = mat("glass", 0xDCEDEC, rough=0.05, grain=0.0)
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Transmission Weight"].default_value = 0.92
    return m


def steel():
    return mat("steel", 0xBBC1C7, rough=0.28, grain=0.06, scale=200.0, metal=0.85)


def alu():
    return mat("alu", 0xC9CDD1, rough=0.42, grain=0.10, scale=160.0, metal=0.8)


def brass():
    return mat("brass", 0xC79A36, rough=0.34, grain=0.08, scale=200.0, metal=0.9)


def soot():
    return mat("soot", 0x241B15, rough=1.0, grain=0.3, scale=200.0)


def jute(hexv=0xB4915F):
    return mat("jute%x" % hexv, hexv, rough=1.0, grain=0.35, scale=420.0)


def rubber():
    return mat("rubber", 0x1E1E20, rough=0.85, grain=0.15, scale=200.0)


# ---------------------------------------------------------------- parts

def box(name, size, loc, m, **kw):
    kw.setdefault("outline", False)
    return R.box(name, size, loc, m, **kw)


def cyl(name, r1, r2, depth, loc, m, segs=20, **kw):
    kw.setdefault("outline", False)
    kw.setdefault("smooth", segs >= 12)
    return R.cylinder(name, r1, r2, depth, loc, m, segs=segs, **kw)


def ball(name, r, loc, m, scale=(1, 1, 1), segs=16, rings=10):
    return R.sphere(name, r, loc, m, scale=scale, segs=segs, rings=rings, outline=False)


def lie(axis):
    """Turns a standing cylinder to lie along x or y."""
    return Matrix.Rotation(math.radians(90), 3, "Y" if axis == "x" else "X")


def yard(o, rnd, w, d, y0):
    """A beaten-earth yard before the door: a worn patch with a ragged edge and a few pebbles, flush with the ground."""
    n = 72
    pts = []
    for i in range(n):
        a = i * math.tau / n
        c, s = math.cos(a), math.sin(a)
        k = rnd.uniform(0.95, 1.0)
        pts.append((w / 2 * math.copysign(abs(c) ** 0.45, c) * k, y0 + d / 2 * math.copysign(abs(s) ** 0.45, s) * k))
    verts = [(x, y, 0.0045) for x, y in pts] + [(x, y, 0.0) for x, y in pts]
    faces = [tuple(range(n))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
    o.append(R.poly_mesh("yard", verts, faces, mat("yardEarth", 0x9C7B52, rough=1.0, grain=0.2, scale=90.0), outline=False))
    b = R.Batch("yardPebbles")
    peb = F.mats("yardPebble", 0x8C7250, 0xAD9470, 0x786045, rough=1.0, scale=300.0)
    for _ in range(int(w * d * 1400)):
        x, y = rnd.uniform(-w * 0.45, w * 0.45), y0 + rnd.uniform(-d * 0.43, d * 0.43)
        b.sphere(rnd.choice(peb), rnd.uniform(0.0014, 0.0034), Matrix.Translation((x, y, 0.0048)), scale=(1.3, 1.0, 0.45), segs=6, rings=4)
    o += b.objects()


def ring(b, m, cx, cy, cz, r, thick, axis="y", n=28):
    """A hoop: a wheel's rim or tyre, standing in the plane whose normal is `axis` (z: lying flat)."""
    def p(a):
        c, s = math.cos(a) * r, math.sin(a) * r
        return {"y": (cx + c, cy, cz + s), "x": (cx, cy + c, cz + s), "z": (cx + c, cy + s, cz)}[axis]
    for i in range(n):
        F.stick(b, m, p(i * math.tau / n), p((i + 1.04) * math.tau / n), thick, segs=8)


def wheel(o, name, x, y, z, r, spokes=12, tyre=0.0042, spoke_m=None):
    b = R.Batch(name)
    ring(b, rubber(), x, y, z, r - tyre * 0.6, tyre)
    ring(b, F.wood(1), x, y, z, r - tyre * 2.0, tyre * 0.65)
    for i in range(spokes):
        a = i * math.tau / spokes
        F.stick(b, spoke_m or F.wood(0), (x, y, z), (x + math.cos(a) * (r - tyre * 1.8), y, z + math.sin(a) * (r - tyre * 1.8)), tyre * 0.34, segs=6)
    o += b.objects()
    o.append(cyl(name + "hub", r * 0.2, r * 0.2, 0.011, (x, y, z), F.iron(), segs=14, rot=lie("y")))


def sheet(name, p00, p10, p11, p01, m, sag=0.006, ripple=0.0018, nx=22, ny=10, folds=5):
    """A cloth stretched between four corners (p00 to p10 along one edge), sagging in the middle, with folds running across."""
    p00, p10, p11, p01 = Vector(p00), Vector(p10), Vector(p11), Vector(p01)
    verts = []
    for j in range(ny + 1):
        v = j / ny
        for i in range(nx + 1):
            u = i / nx
            p = p00.lerp(p10, u).lerp(p01.lerp(p11, u), v)
            p.z += -sag * math.sin(math.pi * u) * math.sin(math.pi * v) + ripple * math.sin(u * folds * math.tau) * math.sin(math.pi * v)
            verts.append(tuple(p))
    faces = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]
    return R.poly_mesh(name, verts, faces, m, outline=False)


def awning(o, x0, x1, y_wall, z_top, out, drop, m_a, m_b, strips=7):
    """A striped cloth awning with a scalloped hanging edge, on two iron stays."""
    w = (x1 - x0) / strips
    for i in range(strips):
        m = m_a if i % 2 == 0 else m_b
        a, c = x0 + i * w, x0 + (i + 1) * w
        o.append(sheet("awn%d" % i, (a, y_wall, z_top), (c, y_wall, z_top), (c, y_wall - out, z_top - drop), (a, y_wall - out, z_top - drop), m,
                       sag=0.0016, ripple=0.0, nx=4, ny=8))
        cx = (a + c) / 2
        pts = [(a, y_wall - out - 0.0004, z_top - drop)]
        for k in range(1, 8):
            u = k / 8
            pts.append((a + w * u, y_wall - out - 0.0004, z_top - drop - 0.004 - 0.009 * math.sin(math.pi * u)))
        pts.append((c, y_wall - out - 0.0004, z_top - drop))
        o.append(R.poly_mesh("flap%d" % i, pts, [tuple(range(len(pts)))], m, outline=False))
    for x in (x0 + 0.004, x1 - 0.004):
        o.append(F.rod("stay", (x, y_wall, z_top - drop - 0.02), (x, y_wall - out + 0.002, z_top - drop - 0.002), 0.0016, F.iron(), segs=6))


def umbrella(o, cx, cy, top, radius, drop, m_a, m_b, name="umbrella"):
    """A market umbrella: eight cloth panels that sag between their ribs, a hem, ribs and a knob."""
    b = R.Batch(name + "ribs")
    for i in range(8):
        a0, a1 = i * math.tau / 8 + 0.2, (i + 1) * math.tau / 8 + 0.2
        verts, nr, na = [], 8, 6
        for j in range(nr + 1):
            t = j / nr
            for k in range(na + 1):
                u = k / na
                a = a0 + (a1 - a0) * u
                belly = math.sin(math.pi * u)
                rr = radius * t * (1 - 0.06 * belly * t)
                z = top - drop * t ** 1.5 - 0.007 * belly * t
                verts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr, z))
        faces = [(j * (na + 1) + k, j * (na + 1) + k + 1, (j + 1) * (na + 1) + k + 1, (j + 1) * (na + 1) + k) for j in range(nr) for k in range(na)]
        o.append(R.poly_mesh("%s%d" % (name, i), verts, faces, m_a if i % 2 else m_b, outline=False))
        F.stick(b, F.wood(1), (cx, cy, top - 0.004), (cx + math.cos(a0) * radius, cy + math.sin(a0) * radius, top - drop - 0.002), 0.0014, segs=5)
    o += b.objects()
    o.append(ball(name + "knob", 0.006, (cx, cy, top + 0.004), brass()))


def signboard(o, x, y, z, w, h, ground, stripe, emblem):
    """A painted board: a frame, a stripe, and a painted picture of what is sold (no lettering: the words are the sheet's)."""
    o.append(box("signFrame", (w + 0.008, 0.008, h + 0.008), (x, y + 0.001, z), F.wood(1)))
    o.append(box("signFace", (w, 0.008, h), (x, y - 0.002, z), paint("sign%x" % ground, ground), bevel=0.0008))
    o.append(box("signStripe", (w - 0.008, 0.009, h * 0.17), (x, y - 0.0026, z - h * 0.30), paint("stripe%x" % stripe, stripe)))
    f = y - 0.0078
    ex = x - w * 0.34
    if emblem == "millstone":
        o.append(cyl("emWheel", h * 0.28, h * 0.28, 0.003, (ex, f, z + h * 0.1), mat("emStone", 0x8D877C), segs=28, rot=lie("y")))
        o.append(cyl("emEye", h * 0.07, h * 0.07, 0.004, (ex, f - 0.0006, z + h * 0.1), paint("emDark", 0x35302A), rot=lie("y")))
    elif emblem == "loaf":
        o.append(ball("emLoaf", h * 0.24, (ex, f, z + h * 0.12), paint("emCrust", 0xB06A2C), scale=(1.55, 0.14, 0.85)))
        for k in (-1, 0, 1):
            o.append(box("emScore", (0.002, 0.001, h * 0.17), (ex + k * h * 0.17, f - 0.0042, z + h * 0.19), paint("emScoreM", 0xE0B06A), rot=Matrix.Rotation(0.5, 3, "Y")))
    elif emblem == "can":
        o.append(box("emCan", (h * 0.36, 0.003, h * 0.44), (ex, f, z + h * 0.09), paint("emBlue", 0x2A62A8), bevel=0.003))
        o.append(box("emNeck", (h * 0.2, 0.003, h * 0.16), (ex, f, z + h * 0.36), paint("emBlue", 0x2A62A8)))
    elif emblem == "book":
        for sx in (-1, 1):
            o.append(box("emPage", (h * 0.42, 0.003, h * 0.34), (ex + sx * h * 0.22, f, z + h * 0.11), paint("emPaper", 0xF1EBDA), rot=Matrix.Rotation(sx * -0.16, 3, "Y")))
    elif emblem == "thali":
        o.append(cyl("emPlate", h * 0.33, h * 0.33, 0.003, (ex, f, z + h * 0.1), steel(), segs=28, rot=lie("y")))
        for k, (dx, dz, c) in enumerate(((-0.13, 0.08, 0xD9A83C), (0.13, 0.08, 0x4E8A38), (0.0, -0.12, 0xE9E2D0))):
            o.append(cyl("emBowl%d" % k, h * 0.1, h * 0.1, 0.004, (ex + dx * h, f - 0.001, z + h * (0.1 + dz)), paint("emFood%d" % k, c), rot=lie("y")))
    elif emblem == "wheel":
        o.append(cyl("emTyre", h * 0.3, h * 0.3, 0.003, (ex, f, z + h * 0.1), paint("emTyreM", 0x1D1B1A), segs=28, rot=lie("y")))
        o.append(cyl("emRim", h * 0.16, h * 0.16, 0.004, (ex, f - 0.0006, z + h * 0.1), paint("emRimM", 0xD5D2CA), segs=20, rot=lie("y")))
        o.append(cyl("emHub", h * 0.05, h * 0.05, 0.005, (ex, f - 0.0012, z + h * 0.1), paint("emHubM", 0x5A5650), segs=12, rot=lie("y")))
    elif emblem == "brick":
        for r_, (dx, dz) in enumerate(((-0.4, 0.0), (0.4, 0.0), (0.0, 0.14))):
            o.append(box("emBrick%d" % r_, (h * 0.36, 0.003, h * 0.2), (ex + dx * h, f, z + h * (0.0 + dz) + h * 0.05), paint("emBrickRed", 0xB5502F)))
    elif emblem == "packet":
        o.append(box("emPacket", (h * 0.3, 0.003, h * 0.46), (ex, f, z + h * 0.09), paint("emPacketRed", 0xC8402F), bevel=0.002))
        o.append(box("emWindow", (h * 0.16, 0.0032, h * 0.14), (ex, f - 0.0004, z + h * 0.14), paint("emPacketWin", 0xF3E3A0)))
        o.append(box("emCrimp", (h * 0.32, 0.0034, h * 0.04), (ex, f - 0.0006, z + h * 0.31), paint("emPacketCrimp", 0xE6B422)))
    elif emblem == "bed":
        o.append(box("emFrame", (h * 0.56, 0.003, h * 0.07), (ex, f, z + h * 0.02), paint("emBedWood", 0x7A4A24)))
        o.append(box("emMattress", (h * 0.5, 0.0032, h * 0.12), (ex, f - 0.0004, z + h * 0.11), paint("emBedCloth", 0xE9E2D0)))
        o.append(box("emPillow", (h * 0.14, 0.0034, h * 0.09), (ex - h * 0.17, f - 0.0006, z + h * 0.2), paint("emBedRed", 0xB0402C)))
        for sx, tall in ((-1, 0.36), (1, 0.22)):
            o.append(box("emPost", (h * 0.07, 0.0036, h * tall), (ex + sx * h * 0.29, f - 0.0008, z + h * (tall / 2 - 0.12)), paint("emBedWood", 0x7A4A24)))
    elif emblem == "spool":
        o.append(box("emThread", (h * 0.34, 0.003, h * 0.3), (ex, f, z + h * 0.1), paint("emIndigo", 0x2E4A7D)))
        for dz in (-1, 1):
            o.append(box("emFlange", (h * 0.48, 0.0035, h * 0.07), (ex, f - 0.0002, z + h * 0.1 + dz * h * 0.19), F.wood(2)))
        for k in (-1, 0, 1):
            o.append(box("emTurn", (h * 0.34, 0.001, h * 0.018), (ex, f - 0.002, z + h * (0.1 + k * 0.08)), paint("emTurnM", 0x7F97BE)))
    elif emblem == "scissors":
        for k in (-1, 1):
            o.append(box("emBlade%d" % k, (h * 0.5, 0.003, h * 0.055), (ex + h * 0.05, f - 0.0004 * (k + 1), z + h * 0.1), steel(), rot=Matrix.Rotation(k * 0.42, 3, "Y")))
            o.append(cyl("emGrip%d" % k, h * 0.11, h * 0.11, 0.003, (ex - h * 0.23, f, z + h * (0.1 + 0.14 * k)), paint("emGripRed", 0xB0402C), segs=18, rot=lie("y")))
            o.append(cyl("emGripHole%d" % k, h * 0.055, h * 0.055, 0.0036, (ex - h * 0.23, f - 0.0006, z + h * (0.1 + 0.14 * k)), paint("sign%x" % ground, ground), segs=14, rot=lie("y")))
    elif emblem == "saw":
        o.append(box("emSawBlade", (h * 0.6, 0.003, h * 0.17), (ex + h * 0.08, f, z + h * 0.1), steel()))
        for k in range(7):
            o.append(box("emTooth%d" % k, (h * 0.05, 0.003, h * 0.05), (ex - h * 0.18 + k * h * 0.085, f - 0.0002, z + h * 0.008), steel(), rot=Matrix.Rotation(0.785, 3, "Y")))
        o.append(box("emSawGrip", (h * 0.16, 0.0036, h * 0.3), (ex - h * 0.27, f - 0.0006, z + h * 0.11), paint("emBedWood", 0x7A4A24), bevel=0.001))
    elif emblem == "sack":
        o.append(ball("emSack", h * 0.24, (ex, f, z + h * 0.08), paint("emJute", 0xC9A46A), scale=(1.1, 0.14, 1.0)))
        o.append(box("emTie", (h * 0.2, 0.003, h * 0.1), (ex, f - 0.0036, z + h * 0.32), paint("emJute2", 0xA07F4A)))
    # lines of painted lettering, as strokes: no real words
    rnd = random.Random(int(w * 1000) + ground)
    ink = paint("signInk%x" % ground, 0xF3EBD6 if sum(((ground >> 16) & 255, (ground >> 8) & 255, ground & 255)) < 380 else 0x6B2F22)
    for row, (zz, hh) in enumerate(((z + h * 0.17, h * 0.2), (z - h * 0.08, h * 0.11))):
        px = x - w * 0.18 + row * 0.012
        while px < x + w * 0.42 - row * 0.02:
            gw = rnd.uniform(0.005, 0.011)
            o.append(box("glyph", (gw * 0.7, 0.001, hh * rnd.uniform(0.75, 1.0)), (px + gw * 0.35, f + 0.0012, zz), ink))
            px += gw


def shutter(o, w, y, z):
    """A rolling shutter rolled up above an open front: its slats round the drum."""
    for k in range(7):
        a = k * math.tau / 7
        o.append(cyl("slat%d" % k, 0.0072, 0.0072, w, (0, y + math.cos(a) * 0.0092, z + math.sin(a) * 0.0092), mat("shutterSteel", 0x8A939A, rough=0.45, metal=0.7), segs=10, rot=lie("x")))
    o.append(cyl("drum", 0.0108, 0.0108, w + 0.006, (0, y, z), F.iron(), segs=14, rot=lie("x")))


def barred_window(o, x, y, z, w, h):
    o.append(box("winDark", (w, 0.008, h), (x, y, z), soot()))
    for dz in (-h / 2 - 0.003, h / 2 + 0.003):
        o.append(box("winRail", (w + 0.014, 0.014, 0.007), (x, y - 0.002, z + dz), F.wood(0)))
    for dx in (-w / 2 - 0.004, w / 2 + 0.004):
        o.append(box("winJamb", (0.007, 0.012, h + 0.006), (x + dx, y - 0.001, z), F.wood(0)))
    for i in range(1, 4):
        o.append(F.rod("winBar", (x - w / 2 + i * w / 4, y - 0.007, z - h / 2), (x - w / 2 + i * w / 4, y - 0.007, z + h / 2), 0.0018, F.iron(), segs=6))


def side_windows(o, w, d, cy, z):
    """A window on each side wall and one at the back."""
    for sx in (-1, 1):
        o.append(box("sideWin", (0.008, 0.045, 0.045), (sx * (w / 2 + 0.002), cy, z), soot()))
        for dz in (-0.026, 0.026):
            o.append(box("sideRail", (0.012, 0.056, 0.006), (sx * (w / 2 + 0.003), cy, z + dz), F.wood(0)))
    o.append(box("backWin", (0.05, 0.008, 0.045), (-0.04, cy + d / 2 + 0.002, z), soot()))


def bench(o, x, y, w=0.11, z=0.035):
    for k in range(2):
        o.append(box("benchPlank", (w, 0.0135, 0.006), (x, y - 0.0075 + k * 0.015, z), F.wood(2), bevel=0.001))
    for sx in (-1, 1):
        o.append(box("benchLeg", (0.007, 0.026, z - 0.003), (x + sx * (w / 2 - 0.012), y, (z - 0.003) / 2), F.wood(1)))


def milk_can(o, x, y, z=0.0, r=0.018):
    o.append(cyl("canBody", r, r, 0.036, (x, y, z + 0.018), alu(), segs=24))
    o.append(cyl("canShoulder", r, r * 0.6, 0.012, (x, y, z + 0.042), alu(), segs=24))
    o.append(cyl("canNeck", r * 0.6, r * 0.6, 0.008, (x, y, z + 0.052), alu(), segs=20))
    o.append(cyl("canLid", r * 0.72, r * 0.64, 0.006, (x, y, z + 0.059), steel(), segs=20))
    b = R.Batch("canBands")
    for zz in (0.006, 0.034):
        ring(b, steel(), x, y, z + zz, r + 0.0004, 0.0012, axis="z", n=24)
    ring(b, steel(), x + r * 0.95, y, z + 0.047, 0.006, 0.0011, axis="y", n=12)
    o += b.objects()


def gas_cylinder(o, x, y, z, r=0.018, h=0.056):
    red = paint("gasRed", 0xA9362A)
    o.append(cyl("gasBody", r, r, h, (x, y, z + h / 2), red, segs=24))
    o.append(ball("gasTop", r, (x, y, z + h), red, scale=(1, 1, 0.45)))
    b = R.Batch("gasCollar")
    ring(b, red, x, y, z + h + r * 0.62, r * 0.55, 0.0018, axis="z", n=18)
    o += b.objects()
    o.append(cyl("gasValve", 0.003, 0.003, 0.012, (x, y, z + h + r * 0.5), brass(), segs=10))


def kadhai(o, name, x, y, z, r, inside_hex=None):
    """A black iron kadhai: a wide round-bottomed pan with two ear handles."""
    verts, rings_, n = [], 8, 32
    for j in range(rings_ + 1):
        t = j / rings_
        rr, zz = r * math.sin(t * math.pi / 2 * 0.98 + 0.02), z + r * 0.55 * (1 - math.cos(t * math.pi / 2))
        verts += [(x + math.cos(i * math.tau / n) * rr, y + math.sin(i * math.tau / n) * rr, zz) for i in range(n)]
    faces = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(rings_) for i in range(n)]
    o.append(R.poly_mesh(name, verts, faces, mat("blackIron", 0x2A2A2C, rough=0.5, metal=0.7), smooth=True, outline=False))
    b = R.Batch(name + "rim")
    ring(b, F.iron(), x, y, z + r * 0.55, r, r * 0.055, axis="z", n=32)
    for sx in (-1, 1):
        ring(b, F.iron(), x + sx * r * 1.05, y, z + r * 0.55, r * 0.2, r * 0.045, axis="z", n=12)
    o += b.objects()
    if inside_hex is not None:
        o.append(cyl(name + "in", r * 0.9, r * 0.9, 0.002, (x, y, z + r * 0.44), mat("in%x" % inside_hex, inside_hex, rough=0.35, grain=0.08, scale=200), segs=32))


def patila(o, x, y, z, r, h, liquid=None):
    o.append(cyl("patila", r * 0.9, r, h, (x, y, z + h / 2), alu(), segs=24))
    b = R.Batch("patilaRim")
    ring(b, alu(), x, y, z + h, r, 0.0016, axis="z", n=24)
    o += b.objects()
    if liquid is not None:
        o.append(cyl("liquid", r * 0.92, r * 0.92, 0.0016, (x, y, z + h + 0.0004), mat("liq%x" % liquid, liquid, rough=0.3, grain=0.1, scale=300), segs=24))


def kettle(o, x, y, z, r=0.014):
    o.append(ball("kettle", r, (x, y, z + r * 0.8), alu(), scale=(1, 1, 0.82)))
    o.append(cyl("kettleLid", r * 0.5, r * 0.4, r * 0.2, (x, y, z + r * 1.62), alu()))
    o.append(ball("kettleKnob", r * 0.16, (x, y, z + r * 1.8), soot()))
    o.append(F.rod("spout", (x - r * 0.75, y, z + r * 0.7), (x - r * 1.65, y, z + r * 1.45), r * 0.16, alu(), segs=8))
    b = R.Batch("kettleHandle")
    for i in range(10):
        a0, a1 = i * math.pi / 10, (i + 1) * math.pi / 10
        F.stick(b, soot(), (x + math.cos(a0) * r * 0.85, y, z + r * 1.4 + math.sin(a0) * r * 0.9), (x + math.cos(a1) * r * 0.85, y, z + r * 1.4 + math.sin(a1) * r * 0.9), r * 0.09, segs=6)
    o += b.objects()


def glass_jar(o, x, y, z, r, h, fill=None, lid_hex=0xA9362A, fill_share=0.65):
    o.append(cyl("jar", r, r, h, (x, y, z + h / 2), glass(), segs=24))
    if fill is not None:
        rnd = random.Random(int((x + 1) * 9000 + (y + 1) * 700))
        b = R.Batch("jarFill")
        m = mat("fill%x" % fill, fill, rough=0.7, grain=0.16, scale=260)
        for _ in range(60):
            a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1)) * r * 0.66
            b.sphere(m, r * rnd.uniform(0.2, 0.3), Matrix.Translation((x + math.cos(a) * t, y + math.sin(a) * t, z + rnd.uniform(0.003, h * fill_share))), segs=7, rings=5)
        o += b.objects()
    o.append(cyl("jarLid", r * 1.05, r * 1.05, h * 0.14, (x, y, z + h * 1.06), paint("lid%x" % lid_hex, lid_hex), segs=20))


def crate(o, x, y, z, w, d, h, m=None):
    """A slatted crate."""
    m = m or F.wood(2)
    o.append(box("crateFloor", (w, d, 0.003), (x, y, z + 0.0015), m))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(box("cratePost", (0.005, 0.005, h), (x + sx * (w / 2 - 0.0025), y + sy * (d / 2 - 0.0025), z + h / 2), F.wood(1)))
    for s in (-1, 1):
        for dz in (h * 0.3, h * 0.78):
            o.append(box("slatX", (w, 0.0035, h * 0.24), (x, y + s * d / 2, z + dz), m))
            o.append(box("slatY", (0.0035, d, h * 0.24), (x + s * w / 2, y, z + dz), m))


def open_sack(o, x, y, z, r, h, grain_hex, seed):
    """A jute sack standing open, its rim rolled down, heaped with grain or pulses."""
    rnd = random.Random(seed)
    m = jute()
    o.append(cyl("sackBody", r * 0.92, r, h, (x, y, z + h / 2), m, segs=24))
    o.append(ball("sackFoot", r, (x, y, z + h * 0.2), m, scale=(1.06, 1.06, 0.42)))
    b = R.Batch("sackRoll")
    ring(b, jute(0xC4A270), x, y, z + h, r * 0.95, r * 0.17, axis="z", n=26)
    o += b.objects()
    b = R.Batch("sackGrain")
    gm = mat("grain%x" % grain_hex, grain_hex, rough=0.8, grain=0.18, scale=300)
    F.heap(b, rnd, [gm], x, y, z + h * 0.96, r * 0.8, r * 0.8, r * 0.42, 190, r * 0.1, flat=0.7)
    o += b.objects()


def tray_of(o, name, cx, cy, z, cols, rows, dx, dy, r, hexv, flat=0.62):
    """A steel tray of buns (pav) or the like."""
    o.append(box(name, (cols * dx + 0.006, rows * dy + 0.006, 0.0035), (cx, cy, z + 0.0018), steel(), bevel=0.001))
    rnd = random.Random(int((cx + 1) * 5000 + z * 900))
    ms = [mat("bun%x_%d" % (hexv, i), c, rough=0.6, grain=0.16, scale=240) for i, c in enumerate((hexv, hexv - 0x0C0A06))]
    for i in range(cols):
        for j in range(rows):
            o.append(ball("bun", r, (cx + (i - (cols - 1) / 2) * dx, cy + (j - (rows - 1) / 2) * dy, z + 0.0035 + r * flat), rnd.choice(ms),
                          scale=(1.05, 1.0, flat), segs=12, rings=8))


def thaal(o, x, y, z, r, kind):
    """A broad steel thaal of rasgulla in syrup, or a pyramid of laddoo."""
    o.append(cyl("thaal", r, r * 0.86, 0.007, (x, y, z + 0.0035), steel(), segs=32))
    if kind == "rasgulla":
        o.append(cyl("syrup", r * 0.9, r * 0.9, 0.0016, (x, y, z + 0.0074), mat("syrup", 0xE0C477, rough=0.08, grain=0.05), segs=32))
        white = mat("rasgulla", 0xEFE7D2, rough=0.45, grain=0.07, scale=500)
        for k in range(11):
            rr, a = (0.0, 0.0) if k == 0 else ((r * 0.4, k * math.tau / 4 + 0.4) if k < 5 else (r * 0.68, k * math.tau / 6))
            o.append(ball("ras", r * 0.19, (x + math.cos(a) * rr, y + math.sin(a) * rr, z + 0.0105), white, scale=(1, 1, 0.9), segs=12, rings=8))
        return
    laddoo = mat("laddoo", 0xC78524, rough=0.85, grain=0.3, scale=520)
    s = r * 0.3
    for layer, count in enumerate((4, 3, 2, 1)):
        for i in range(count):
            for j in range(count):
                o.append(ball("laddoo", s * 0.55, (x + (i - (count - 1) / 2) * s, y + (j - (count - 1) / 2) * s, z + 0.007 + s * 0.5 + layer * s * 0.78), laddoo, segs=12, rings=8))


def veg_heaps(o, x0, y0, z, w, d, seed):
    """Heaps of vegetables, each its own shape: tomatoes, onions, potatoes, okra, cauliflower, greens, lemons and chillies."""
    rnd = random.Random(seed)
    kinds = ("tomato", "onion", "potato", "okra", "cauli", "greens", "lemon", "chilli")
    hexes = {"tomato": 0xB52C1C, "onion": 0x8A3A66, "potato": 0xA5804C, "okra": 0x4E8426, "cauli": 0xE6DFC2, "lemon": 0xDDBB1E, "chilli": 0x2C7020}
    cols, rows = 4, 2
    b = R.Batch("veg%d" % seed)
    stalk = mat("vegStalk", 0x3E6A24, rough=0.7)
    for k, kind in enumerate(kinds):
        cx = x0 - w / 2 + w * (k % cols + 0.5) / cols
        cy = y0 - d / 2 + d * (k // cols + 0.5) / rows
        rx, ry = w / cols * 0.43, d / rows * 0.43
        if kind == "greens":
            o += F.leaves("greens%d" % seed, cx, cy, z + 0.011, rx, 0.007, (0x3C7A2C, 0x57963A, 0x2D6024), 90, 0.017, 0.0085, seed + 3)
            continue
        m = mat("veg_" + kind, hexes[kind], rough=0.42 if kind in ("tomato", "onion", "chilli") else 0.7, grain=0.14, scale=300)
        count = {"cauli": 4, "okra": 34, "chilli": 38, "lemon": 20}.get(kind, 18)
        for i in range(count):
            a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1))
            high = (1 - t) * 0.014
            p = Vector((cx + math.cos(a) * rx * t * 0.82, cy + math.sin(a) * ry * t * 0.82, z + 0.005 + high * (i / count + 0.35)))
            if kind in ("okra", "chilli"):
                h = rnd.uniform(0, math.tau)
                q = p + Vector((math.cos(h), math.sin(h), rnd.uniform(-0.1, 0.25))) * (0.018 if kind == "okra" else 0.015)
                F.stick(b, m, p, q, 0.0026 if kind == "okra" else 0.0019, 0.0005, segs=6)
            elif kind == "cauli":
                for _ in range(46):
                    off = Vector((rnd.gauss(0, 0.0046), rnd.gauss(0, 0.0046), abs(rnd.gauss(0, 0.0032))))
                    b.sphere(m, rnd.uniform(0.0028, 0.0042), Matrix.Translation(p + off + Vector((0, 0, 0.004))), segs=8, rings=5)
                o += F.leaves("cauliLeaf%d_%d" % (seed, i), p.x, p.y, p.z + 0.001, 0.016, 0.003, (0x5E8F4A, 0x76A862), 9, 0.015, 0.008, seed + i)
            else:
                r = {"tomato": 0.0078, "onion": 0.0078, "potato": 0.0082, "lemon": 0.0058}[kind] * rnd.uniform(0.85, 1.12)
                scale = {"tomato": (1, 1, 0.86), "onion": (1, 1, 0.9), "potato": (1.25, 0.92, 0.74), "lemon": (1.18, 0.95, 0.95)}[kind]
                b.sphere(m, r, Matrix.Translation(p) @ Matrix.Rotation(rnd.uniform(0, math.tau), 4, "Z"), scale=scale, segs=12, rings=8)
                if kind == "tomato":
                    b.sphere(stalk, 0.0017, Matrix.Translation(p + Vector((0, 0, r * 0.84))), scale=(1.4, 1.4, 0.5), segs=6, rings=4)
                if kind == "onion":
                    F.stick(b, mat("onionTip", 0xC9A079), p + Vector((0, 0, r * 0.8)), p + Vector((0.001, 0, r * 1.5)), 0.0016, 0.0003, segs=5)
    o += b.objects()


# ---------------------------------------------------------------- the shed businesses: mill, bakery, dairy

def shed_site(o, rnd, w, d, cy):
    """The yard and the plinth under a shed."""
    yard(o, rnd, w + 0.18, 0.22, -0.14)
    o.append(box("plinth", (w + 0.03, d + 0.03, 0.035), (0, cy, 0.0175), F.concrete(1), bevel=0.004))
    b = R.Batch("plinthFace")
    F.brick_wall(b, rnd, -w / 2 - 0.012, cy - d / 2 - 0.016, w / 2 + 0.012, cy - d / 2 - 0.016, 0.0, 0.031, thick=0.004)
    o += b.objects()


def shed_going_up(o, rnd, w, d, cy, sand_x, brick_x):
    """A shed half built: ragged brick walls on the plinth, bamboo scaffolding, a stack of bricks and a heap of sand."""
    b = R.Batch("rising")
    for sx in (-1, 1):
        F.brick_wall(b, rnd, sx * (w / 2 - 0.01), cy - d / 2 + 0.01, sx * (w / 2 - 0.01), cy + d / 2 - 0.02, 0.035, 0.128, thick=0.02, ragged=True)
    F.brick_wall(b, rnd, -w / 2, cy + d / 2 - 0.01, w / 2, cy + d / 2 - 0.01, 0.035, 0.15, thick=0.02, ragged=True)
    F.scaffold(b, rnd, (-w / 2 - 0.02, w / 2 + 0.02), (cy - d / 2 - 0.02, cy + d / 2 + 0.02), 0.21, (0.15,))
    F.building_litter(b, rnd, brick_x, sand_x, -0.11)
    o += b.objects()


def packed_crate(o, x, y, w, d, h):
    """A machine waiting in its crate: boards nailed round, two battens."""
    o.append(box("crateBody", (w - 0.006, d - 0.006, h - 0.006), (x, y, h / 2), F.wood(1)))
    for k in range(4):
        z = (k + 0.5) * h / 4
        o.append(box("crateBoard", (w, d, h / 4 - 0.003), (x, y, z), F.wood(2), bevel=0.001))
    for sx in (-1, 1):
        o.append(box("crateBatten", (0.008, d + 0.004, h + 0.002), (x + sx * (w / 2 - 0.012), y, h / 2), F.wood(0)))


def shed_shell(o, rnd, w, d, cy, wall_m, band_hex, floor_m, h=0.17):
    """Back and side walls, two front piers, the painted band, the rolled shutter and the corrugated roof."""
    o.append(box("back", (w, 0.02, h), (0, cy + d / 2 - 0.01, 0.035 + h / 2), wall_m))
    for sx in (-1, 1):
        o.append(box("side", (0.0202, d - 0.002, h - 0.001), (sx * (w / 2 - 0.0098), cy, 0.035 + h / 2), wall_m))
        o.append(box("pier", (0.04, 0.03, h - 0.002), (sx * (w / 2 - 0.0205), cy - d / 2 + 0.0143, 0.035 + h / 2), wall_m))
    o.append(box("bandFront", (w + 0.006, 0.033, 0.032), (0, cy - d / 2 + 0.0138, 0.035 + h + 0.012), paint("band%x" % band_hex, band_hex), bevel=0.001))
    shutter(o, w - 0.09, cy - d / 2 + 0.004, 0.035 + h - 0.016)
    o.append(box("floor", (w - 0.042, d - 0.034, 0.006), (0, cy + 0.008, 0.039), floor_m))
    tilt, z = math.radians(7), 0.035 + h + 0.032
    o.append(F.tin_sheet("roof", w + 0.034, d + 0.055, z, F.tin(), tilt=tilt, ribs=22, cy=cy - 0.012))
    for y in (cy - d / 2 - 0.02, cy, cy + d / 2 - 0.005):
        o.append(F.rod("purlin", (-w / 2 - 0.01, y, z + (y - cy + 0.012) * math.tan(tilt) - 0.009), (w / 2 + 0.01, y, z + (y - cy + 0.012) * math.tan(tilt) - 0.009), 0.004, F.wood(1), segs=8))
    for sx in (-1, 1):                                                       # the gap between wall top and sloping roof, closed
        x = sx * (w / 2 - 0.011)
        top = [z + (y - cy + 0.012) * math.tan(tilt) - 0.007 for y in (cy - d / 2 + 0.03, cy + d / 2 - 0.002)]
        o.append(R.poly_mesh("gableFill", [(x, cy - d / 2 + 0.03, 0.035 + h - 0.002), (x, cy + d / 2 - 0.002, 0.035 + h - 0.002),
                                           (x, cy + d / 2 - 0.002, top[1]), (x, cy - d / 2 + 0.03, top[0])], [(0, 1, 2, 3)], wall_m, outline=False))
    side_windows(o, w, d, cy, 0.13)
    return h


def model_mill(stage):
    """A village atta chakki: a lime-washed brick shed with a maroon band and a yellow signboard, its shutter rolled up; inside, the
    stone chakki under its hopper, belt-driven by a blue motor, flour in a steel tray; outside, farmers' sacks, a platform scale, a bench
    and the electric pole."""
    rnd = random.Random(2791)
    o = []
    w, d, cy = 0.34, 0.22, 0.08
    shed_site(o, rnd, w, d, cy)
    if stage == "building":
        shed_going_up(o, rnd, w, d, cy, -0.02, -0.10)
        packed_crate(o, 0.12, -0.10, 0.10, 0.08, 0.08)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    h = shed_shell(o, rnd, w, d, cy, lime("millLime", 0xE9D5AC), 0x7E2A25, F.concrete(0))
    signboard(o, 0.0, cy - d / 2 - 0.046, 0.035 + h - 0.004, 0.22, 0.05, 0xE3AE2E, 0xA8362A, "millstone")
    mx, my = -0.05, cy - 0.03
    o.append(box("chakkiBase", (0.092, 0.092, 0.05), (mx, my, 0.067), F.concrete(1), bevel=0.004))
    for k, z in enumerate((0.103, 0.124)):
        o.append(cyl("millstone", 0.044, 0.044, 0.019, (mx, my, z), mat("millStone%d" % k, (0x8E877A, 0x9C9588)[k], rough=0.98, grain=0.34, scale=260), segs=36))
    o.append(cyl("collar", 0.047, 0.047, 0.006, (mx, my, 0.137), F.iron(), segs=36))
    tin = mat("hopperTin", 0xA7B0B5, rough=0.4, grain=0.18, scale=60, metal=0.75)
    o.append(R.poly_mesh("hopper", [(mx - 0.038, my - 0.038, 0.202), (mx + 0.038, my - 0.038, 0.202), (mx + 0.038, my + 0.038, 0.202), (mx - 0.038, my + 0.038, 0.202),
                                    (mx - 0.011, my - 0.011, 0.14), (mx + 0.011, my - 0.011, 0.14), (mx + 0.011, my + 0.011, 0.14), (mx - 0.011, my + 0.011, 0.14)],
                         [(4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], tin, outline=False))
    b = R.Batch("wheatInHopper")
    F.heap(b, rnd, [mat("wheatGrain", 0xB98A3E, rough=0.7, scale=300)], mx, my, 0.192, 0.03, 0.03, 0.012, 240, 0.0032, flat=0.7)
    o += b.objects()
    o.append(box("spout", (0.022, 0.045, 0.01), (mx, my - 0.062, 0.09), tin, rot=Matrix.Rotation(math.radians(18), 3, "X")))
    o.append(cyl("tray", 0.032, 0.027, 0.018, (mx, my - 0.088, 0.051), steel(), segs=32))
    o.append(ball("flour", 0.027, (mx, my - 0.088, 0.058), mat("flour", 0xEFE5CE, rough=1.0, grain=0.06, scale=500), scale=(1, 1, 0.3)))
    blue = paint("motorBlue", 0x25588C)
    o.append(cyl("motor", 0.025, 0.025, 0.062, (0.10, my + 0.02, 0.072), blue, segs=24, rot=lie("x")))
    for k in range(7):
        o.append(cyl("fin", 0.027, 0.027, 0.0028, (0.078 + k * 0.0072, my + 0.02, 0.072), blue, segs=24, rot=lie("x")))
    o.append(box("motorFoot", (0.07, 0.05, 0.012), (0.10, my + 0.02, 0.048), F.iron(), bevel=0.002))
    o.append(cyl("pulley", 0.021, 0.021, 0.012, (mx + 0.052, my + 0.02, 0.072), F.iron(), segs=24, rot=lie("x")))
    for z in (0.052, 0.092):
        o.append(box("belt", (0.098, 0.007, 0.003), (0.025 + mx / 2 + 0.03, my + 0.02, z), rubber()))
    for i, (x, y) in enumerate(((0.108, cy + 0.065), (0.108, cy + 0.025), (0.11, cy + 0.045))):
        o += F.sack("inSack%d" % i, x, y, 0.056 + (0.026 if i == 2 else 0.0), angle=math.radians(10 * i))
    for i, (x, y, r) in enumerate(((-0.175, -0.095, 0.2), (-0.128, -0.132, -0.3), (-0.152, -0.113, 1.2))):
        o += F.sack("yardSack%d" % i, x, y, 0.018 + (0.025 if i == 2 else 0.0), angle=r)
    o.append(box("scale", (0.062, 0.052, 0.014), (0.12, -0.10, 0.009), F.iron(), bevel=0.002))
    o.append(box("scalePlate", (0.064, 0.054, 0.004), (0.12, -0.10, 0.019), steel(), bevel=0.001))
    o.append(F.rod("scalePost", (0.15, -0.078, 0.005), (0.15, -0.078, 0.082), 0.004, F.iron()))
    o.append(cyl("scaleDial", 0.016, 0.016, 0.007, (0.15, -0.083, 0.084), steel(), rot=lie("y")))
    o.append(cyl("dialFace", 0.012, 0.012, 0.002, (0.15, -0.0872, 0.084), paint("dialFace", 0xF1EDE2), rot=lie("y")))
    o.append(box("needle", (0.0014, 0.001, 0.01), (0.1525, -0.0888, 0.087), paint("needle", 0xA9362A), rot=Matrix.Rotation(0.6, 3, "Y")))
    bench(o, 0.02, -0.17)
    pole = F.concrete(1)
    o.append(cyl("pole", 0.0078, 0.0062, 0.32, (0.22, cy + 0.02, 0.16), pole, segs=12))
    o.append(box("crossarm", (0.074, 0.008, 0.008), (0.22, cy + 0.02, 0.305), F.iron()))
    for dx in (-0.03, 0.03):
        o.append(cyl("insulator", 0.0045, 0.0035, 0.012, (0.22 + dx, cy + 0.02, 0.315), paint("insulator", 0xE4E0D4)))
    o.append(F.rod("wire", (0.19, cy + 0.02, 0.32), (0.165, cy + 0.01, 0.235), 0.0013, rubber(), segs=5))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


def model_bakery(stage):
    """A village bakery: a lime-washed shed with a green band and a painted loaf; inside, the brick bhatti (its mouth dark: no fire is
    painted on) with its chimney, the kneading table, a rack of trays; at the front, the case of pav and rusk; outside, firewood, atta
    sacks and the pav-wala's bicycle."""
    rnd = random.Random(2792)
    o = []
    w, d, cy = 0.36, 0.24, 0.08
    ox, oy = -0.09, cy + 0.03
    shed_site(o, rnd, w, d, cy)
    if stage == "building":
        shed_going_up(o, rnd, w, d, cy, -0.12, 0.10)
        b = R.Batch("ovenRising")
        for x0, y0, x1, y1 in ((-0.06, -0.06, 0.06, -0.06), (0.06, -0.06, 0.06, 0.06), (-0.06, 0.06, 0.06, 0.06), (-0.06, -0.06, -0.06, 0.06)):
            F.brick_wall(b, rnd, ox + x0, oy + y0, ox + x1, oy + y1, 0.035, 0.085)
        o += b.objects()
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    h = shed_shell(o, rnd, w, d, cy, lime("bakeLime", 0xE8D5A8), 0x255A42, F.concrete(0))
    signboard(o, 0.02, cy - d / 2 - 0.046, 0.035 + h + 0.004, 0.22, 0.046, 0xEFE4C4, 0x255A42, "loaf")
    o.append(box("ovenCore", (0.122, 0.122, 0.098), (ox, oy, 0.089), F.mortar()))
    b = R.Batch("oven")
    for x0, y0, x1, y1 in ((-0.066, -0.063, 0.066, -0.063), (0.063, -0.063, 0.063, 0.063), (-0.063, -0.063, -0.063, 0.063)):
        F.brick_wall(b, rnd, ox + x0, oy + y0, ox + x1, oy + y1, 0.04, 0.14, thick=0.008)
    o += b.objects()
    o.append(box("ovenTop", (0.142, 0.142, 0.013), (ox, oy, 0.146), F.concrete(1), bevel=0.002))
    o.append(box("ovenMouth", (0.05, 0.006, 0.035), (ox, oy - 0.0685, 0.076), soot()))
    o.append(cyl("ovenArch", 0.025, 0.025, 0.006, (ox, oy - 0.0683, 0.0935), soot(), rot=lie("y")))
    o.append(box("peelStick", (0.006, 0.12, 0.004), (ox + 0.085, oy - 0.075, 0.07), F.wood(2), rot=Matrix.Rotation(math.radians(-25), 3, "X")))
    o.append(box("chimneyCore", (0.034, 0.034, 0.18), (ox - 0.02, oy + 0.03, 0.238), F.mortar()))
    b = R.Batch("bakeChimney")
    for x0, y0, x1, y1 in ((-0.02, -0.018, 0.02, -0.018), (0.018, -0.018, 0.018, 0.018), (-0.02, 0.018, 0.02, 0.018), (-0.018, -0.018, -0.018, 0.018)):
        F.brick_wall(b, rnd, ox - 0.02 + x0, oy + 0.03 + y0, ox - 0.02 + x1, oy + 0.03 + y1, 0.152, 0.325, thick=0.006)
    o += b.objects()
    o.append(box("chimneyCap", (0.052, 0.052, 0.011), (ox - 0.02, oy + 0.03, 0.331), F.concrete(1), bevel=0.002))
    o.append(box("chimneyMouth", (0.026, 0.026, 0.002), (ox - 0.02, oy + 0.03, 0.3372), soot()))
    tx, ty = 0.07, cy - 0.05
    o.append(box("table", (0.132, 0.072, 0.008), (tx, ty, 0.09), F.wood(2), bevel=0.001))
    for lx in (-0.055, 0.055):
        for ly in (-0.025, 0.025):
            o.append(box("tableLeg", (0.008, 0.008, 0.05), (tx + lx, ty + ly, 0.063), F.wood(1)))
    o.append(ball("dough", 0.022, (tx - 0.035, ty, 0.101), mat("dough", 0xE9DCBE, rough=0.8, grain=0.06), scale=(1.25, 1, 0.55)))
    o.append(F.rod("pin", (tx - 0.058, ty - 0.026, 0.0985), (tx - 0.012, ty - 0.028, 0.0985), 0.0042, F.wood(2)))
    tray_of(o, "tableTray", tx + 0.03, ty, 0.094, 3, 3, 0.017, 0.017, 0.0088, 0xB9772C)
    sx_, sy_ = 0.05, cy - d / 2 - 0.035
    case = F.wood(1)
    o.append(box("caseBase", (0.17, 0.06, 0.05), (sx_, sy_, 0.06), case, bevel=0.002))
    for ax in (-0.083, 0.0, 0.083):
        for ay in (-0.028, 0.028):
            o.append(box("casePost", (0.0045, 0.0045, 0.046), (sx_ + ax, sy_ + ay, 0.108), case))
    o.append(box("caseTop", (0.176, 0.066, 0.005), (sx_, sy_, 0.1325), case, bevel=0.001))
    tray_of(o, "caseTray", sx_ - 0.042, sy_ - 0.008, 0.085, 4, 2, 0.018, 0.018, 0.0088, 0xB9772C)
    rusk = mat("rusk", 0xAE7432, rough=0.8, grain=0.2, scale=420)
    for i in range(4):
        for k in range(2):
            o.append(box("caseRusk", (0.011, 0.036, 0.011), (sx_ + 0.022 + i * 0.014, sy_ - 0.006, 0.0915 + k * 0.012), rusk, bevel=0.002))
    for i, x in enumerate((sx_ - 0.052, sx_, sx_ + 0.052)):
        glass_jar(o, x, sy_, 0.135, 0.016, 0.038, fill=0xB9772C if i == 1 else 0xAE7432)
    rx, ry = w / 2 - 0.052, cy + 0.04
    for lx in (-0.027, 0.027):
        for ly in (-0.052, 0.052):
            o.append(box("rackLeg", (0.005, 0.005, 0.152), (rx + lx, ry + ly, 0.117), steel()))
    for k, z in enumerate((0.07, 0.11, 0.15)):
        tray_of(o, "rackTray%d" % k, rx, ry, z, 2, 5, 0.022, 0.019, 0.0092, 0xB9772C - k * 0x050301)
    bark = mat("bark", 0x6A4628, rough=1.0, grain=0.4, scale=200)
    end = mat("logEnd", 0xC2975F, rough=0.9, grain=0.26, scale=320)
    for row in range(3):
        for i in range(4 - row):
            y, z = cy - 0.06 + (i - (3 - row) / 2) * 0.034, 0.016 + row * 0.027
            o.append(cyl("log", 0.0128, 0.0124, 0.094 + 0.008 * (i % 2), (-w / 2 - 0.05, y, z), bark, segs=14, rot=lie("x")))
            o.append(cyl("logCut", 0.0106, 0.0106, 0.0016, (-w / 2 - 0.0976 - 0.004 * (i % 2), y, z), end, segs=14, rot=lie("x")))
    for i, (x, y, r) in enumerate(((0.19, -0.10, 0.3), (0.232, -0.128, -0.2))):
        o += F.sack("attaSack%d" % i, x, y, 0.018, angle=r, hexv=0xC6B38C)
    bx, by = -0.07, -0.21
    frame = mat("cycle", 0x1F3358, rough=0.35, metal=0.5)
    for x in (bx - 0.048, bx + 0.048):
        wheel(o, "cycleWheel%d" % (x > bx), x, by, 0.034, 0.032, spokes=16, tyre=0.0036, spoke_m=steel())
    seat_post, bar_front, crank = (bx - 0.018, by, 0.07), (bx + 0.032, by, 0.068), (bx - 0.002, by, 0.034)
    for p0, p1 in ((seat_post, bar_front), (crank, seat_post), (crank, bar_front), ((bx - 0.048, by, 0.034), seat_post), ((bx - 0.048, by, 0.034), crank),
                   ((bx + 0.048, by, 0.034), (bx + 0.03, by, 0.082))):
        o.append(F.rod("tube", p0, p1, 0.0028, frame, segs=8))
    o.append(box("saddle", (0.02, 0.01, 0.006), (bx - 0.019, by, 0.076), mat("leather", 0x33241C), bevel=0.002))
    o.append(F.rod("handle", (bx + 0.03, by - 0.018, 0.084), (bx + 0.03, by + 0.018, 0.084), 0.0028, F.iron(), segs=8))
    o.append(box("carrierBox", (0.052, 0.042, 0.03), (bx - 0.05, by, 0.087), F.tin(), bevel=0.003))
    o.append(box("carrierLid", (0.054, 0.044, 0.005), (bx - 0.05, by, 0.1045), paint("tinRed", 0xA9362A), bevel=0.001))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


def model_dairy(stage):
    """A village dairy: a lime-washed room with a saffron band and a painted milk can; the steel-topped counter with clay pots of curd
    and a slab of paneer; inside, the kadhai on its burner, the gas cylinder, the cream separator and a chest freezer; outside, milk
    cans and the paneer press under its stone."""
    rnd = random.Random(2793)
    o = []
    w, d, cy = 0.34, 0.22, 0.08
    shed_site(o, rnd, w, d, cy)
    if stage == "building":
        shed_going_up(o, rnd, w, d, cy, -0.03, -0.11)
        packed_crate(o, 0.11, -0.10, 0.11, 0.07, 0.07)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    h = shed_shell(o, rnd, w, d, cy, lime("dairyLime", 0xEBE0C2), 0xD06E1E, mat("tileFloor", 0xD8D2C4, rough=0.35, grain=0.06))
    o.append(box("dadoBack", (w - 0.04, 0.003, 0.035), (0, cy + d / 2 - 0.0214, 0.059), paint("dairyDado", 0x5E97AE)))
    for sx in (-1, 1):
        o.append(box("dadoSide", (0.0035, d + 0.002, 0.035), (sx * (w / 2 + 0.0012), cy, 0.0525), paint("dairyDado", 0x5E97AE)))
        o.append(box("dadoPier", (0.042, 0.003, 0.035), (sx * (w / 2 - 0.0205), cy - d / 2 - 0.0024, 0.0525), paint("dairyDado", 0x5E97AE)))
    signboard(o, 0.0, cy - d / 2 - 0.046, 0.035 + h + 0.004, 0.22, 0.046, 0xEDE9DC, 0xD06E1E, "can")
    kx, ky = -0.11, cy - 0.04
    o.append(box("burner", (0.07, 0.07, 0.03), (kx, ky, 0.057), F.iron(), bevel=0.003))
    kadhai(o, "dairyKadhai", kx, ky, 0.073, 0.05, inside_hex=0xF0E8D6)
    gas_cylinder(o, kx - 0.072, ky + 0.035, 0.041, r=0.018, h=0.052)
    sx0, sy0 = 0.02, cy + 0.06
    o.append(cyl("sepStand", 0.021, 0.013, 0.06, (sx0, sy0, 0.072), F.iron()))
    o.append(cyl("sepBody", 0.013, 0.03, 0.04, (sx0, sy0, 0.122), steel(), segs=28))
    o.append(cyl("sepBowl", 0.036, 0.03, 0.016, (sx0, sy0, 0.149), steel(), segs=28))
    o.append(F.rod("sepSpout", (sx0 - 0.012, sy0 - 0.01, 0.12), (sx0 - 0.05, sy0 - 0.028, 0.104), 0.003, steel()))
    white = mat("freezerWhite", 0xDDE0E0, rough=0.3, grain=0.04)
    o.append(box("freezer", (0.10, 0.07, 0.075), (w / 2 - 0.072, cy + 0.04, 0.079), white, bevel=0.007))
    o.append(box("freezerLid", (0.103, 0.073, 0.008), (w / 2 - 0.072, cy + 0.04, 0.121), mat("freezerLid", 0xC2C9CC, rough=0.3), bevel=0.003))
    o.append(F.rod("freezerHandle", (w / 2 - 0.096, cy + 0.002, 0.118), (w / 2 - 0.048, cy + 0.002, 0.118), 0.0022, F.iron()))
    cx0, cy0 = 0.03, cy - d / 2 - 0.035
    o.append(box("counter", (0.18, 0.06, 0.05), (cx0, cy0, 0.06), F.wood(1), bevel=0.002))
    for i in range(4):
        o.append(box("counterPanel", (0.037, 0.003, 0.036), (cx0 - 0.066 + i * 0.044, cy0 - 0.0312, 0.059), F.wood(0), bevel=0.001))
    o.append(box("counterTop", (0.186, 0.066, 0.006), (cx0, cy0, 0.088), steel(), bevel=0.001))
    curd = mat("curd", 0xF0EADA, rough=0.3, grain=0.04)
    for x in (cx0 - 0.065, cx0 - 0.034, cx0 - 0.003):
        o.append(cyl("curdPot", 0.0112, 0.0145, 0.022, (x, cy0, 0.102), F.clay(), segs=24))
        o.append(cyl("curdTop", 0.0128, 0.0128, 0.002, (x, cy0, 0.1136), curd, segs=24))
    o.append(box("paneerTray", (0.062, 0.046, 0.004), (cx0 + 0.055, cy0, 0.093), steel(), bevel=0.001))
    o.append(box("paneer", (0.046, 0.032, 0.018), (cx0 + 0.055, cy0, 0.104), mat("paneer", 0xF0E8CF, rough=0.7, grain=0.09, scale=600), bevel=0.002))
    o.append(cyl("gheeTin", 0.012, 0.012, 0.03, (cx0 + 0.078, cy0 + 0.019, 0.106), mat("gheeTin", 0xD6A21C, rough=0.3, metal=0.7)))
    for x, y in ((-0.18, -0.09), (-0.147, -0.122), (-0.192, -0.137)):
        milk_can(o, x, y, 0.005)
    px, py = 0.22, -0.17
    o.append(box("pressBase", (0.07, 0.05, 0.02), (px, py, 0.016), F.wood(0), bevel=0.002))
    for x in (px - 0.03, px + 0.03):
        o.append(box("pressPost", (0.008, 0.008, 0.07), (x, py, 0.055), F.wood(1)))
    o.append(box("pressCloth", (0.045, 0.035, 0.018), (px, py, 0.036), cloth("muslin", 0xE4DCC8), bevel=0.006))
    o.append(box("pressBoard", (0.05, 0.04, 0.006), (px, py, 0.0495), F.wood(2), bevel=0.001))
    o.append(ball("pressStone", 0.019, (px, py, 0.064), mat("pressStone", 0x8C8578, rough=1.0, grain=0.35, scale=200), scale=(1.2, 1, 0.68)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the brick kiln

def brick_block(o, rnd, w, d, z0, z1, cy, name):
    """A solid block of laid brick: coursed faces on a mortar core, bricks laid flat across the top."""
    o.append(box(name + "core", (w - 0.012, d - 0.012, z1 - z0 - 0.004), (0, cy, (z0 + z1) / 2 - 0.002), F.mortar()))
    b = R.Batch(name)
    for x0, y0, x1, y1 in ((-w / 2, -d / 2 + 0.005, w / 2, -d / 2 + 0.005), (w / 2 - 0.005, -d / 2, w / 2 - 0.005, d / 2),
                           (-w / 2, d / 2 - 0.005, w / 2, d / 2 - 0.005), (-w / 2 + 0.005, -d / 2, -w / 2 + 0.005, d / 2)):
        F.brick_wall(b, rnd, x0, cy + y0, x1, cy + y1, z0, z1 - 0.004, thick=0.01)
    bricks = F.brick_mats()
    nx, ny = int(w / 0.03), int(d / 0.017)
    for i in range(nx):
        for j in range(ny):
            b.box(bricks[rnd.randrange(4)], (w / nx - 0.0018, d / ny - 0.0018, 0.005),
                  Matrix.Translation((-w / 2 + (i + 0.5) * w / nx, cy - d / 2 + (j + 0.5) * d / ny, z1 - 0.0025 + rnd.uniform(-0.0006, 0.0006))))
    o += b.objects()


def logs(o, x, y, n=5):
    bark = mat("bark", 0x6A4628, rough=1.0, grain=0.4, scale=200)
    end = mat("logEnd", 0xC2975F, rough=0.9, grain=0.26, scale=320)
    for i in range(n):
        px, pz = x + (i % 3) * 0.027 + (i // 3) * 0.013, 0.014 + (i // 3) * 0.022
        o.append(cyl("kilnLog", 0.0122, 0.0122, 0.1, (px, y, pz), bark, segs=14, rot=lie("y")))
        o.append(cyl("kilnLogCut", 0.0102, 0.0102, 0.0014, (px, y - 0.0506, pz), end, segs=14, rot=lie("y")))


def clay_heap(o, rnd, x, y, r, h):
    m = F.mats("kilnClay", 0x9C5A34, 0x8A4E2E, 0xAC6A40, rough=1.0, scale=200)
    o.append(R.dome("clayCore", r * 0.9, h * 0.85, (x, y, 0.001), m[0], segs=28, rings=16))
    b = R.Batch("clayLumps")
    F.heap(b, rnd, m, x, y, 0.002, r, r, h, 260, r * 0.09, flat=0.75)
    o += b.objects()


KILN_CY = 0.06
KILN_CHIMNEY = (0.04, KILN_CY + 0.02, 0.43)          # the chimney's mouth, in the model's own units: the smoke starts here


def model_brick_kiln(stage):
    """A village clamp kiln: stepped walls of laid brick, three arched fire mouths blackened with soot (no fire is painted on), a tall
    brick chimney, a stack of fired bricks, a clay heap with its mould, and firewood."""
    rnd = random.Random(2794)
    o = []
    cy = KILN_CY
    yard(o, rnd, 0.5, 0.22, -0.16)
    o.append(box("plinth", (0.34, 0.26, 0.03), (0, cy, 0.015), F.concrete(1), bevel=0.004))
    if stage == "building":
        brick_block(o, rnd, 0.30, 0.22, 0.03, 0.082, cy, "course")
        b = R.Batch("kilnRising")
        for x0, y0, x1, y1 in ((-0.12, -0.085, 0.12, -0.085), (0.115, -0.085, 0.115, 0.085), (-0.12, 0.085, 0.12, 0.085), (-0.115, -0.085, -0.115, 0.085)):
            F.brick_wall(b, rnd, x0, cy + y0, x1, cy + y1, 0.082, 0.128, ragged=True)
        F.scaffold(b, rnd, (-0.17, 0.17), (cy - 0.13, cy + 0.13), 0.21, (0.15,))
        F.brick_stack(b, rnd, 0.207, -0.10, 2, 3)
        o += b.objects()
        clay_heap(o, rnd, -0.2, -0.10, 0.055, 0.038)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    brick_block(o, rnd, 0.30, 0.22, 0.03, 0.10, cy, "base")
    brick_block(o, rnd, 0.25, 0.18, 0.10, 0.16, cy, "mid")
    brick_block(o, rnd, 0.20, 0.14, 0.16, 0.21, cy, "top")
    stain = mat("sootStain", 0x4A2E22, rough=1.0, grain=0.5, scale=160)
    for x in (-0.09, 0.0, 0.09):
        fy = cy - 0.111
        o.append(cyl("stain", 0.031, 0.031, 0.002, (x, fy + 0.0005, 0.08), stain, segs=24, rot=lie("y")))
        o.append(box("mouth", (0.046, 0.005, 0.042), (x, fy - 0.001, 0.06), soot()))
        o.append(cyl("mouthArch", 0.023, 0.023, 0.005, (x, fy - 0.0012, 0.081), soot(), segs=24, rot=lie("y")))
        b = R.Batch("arch")
        bricks = F.brick_mats()
        for k in range(9):
            a = k * math.pi / 8
            b.box(bricks[k % 4], (0.012, 0.01, 0.0085), Matrix.Translation((x + math.cos(a) * 0.029, fy - 0.001, 0.081 + math.sin(a) * 0.029)) @ Matrix.Rotation(-a, 4, "Y"))
        F.heap(b, rnd, F.mats("ash", 0x8D857A, 0x6E675E, 0x3A332C, rough=1.0, scale=300), x, fy - 0.014, 0.031, 0.022, 0.012, 0.008, 60, 0.0034)
        o += b.objects()
    chx, chy = KILN_CHIMNEY[0], KILN_CHIMNEY[1]
    o.append(box("chimneyCore", (0.05, 0.05, 0.2), (chx, chy, 0.31), F.mortar()))
    b = R.Batch("chimney")
    for x0, y0, x1, y1 in ((-0.03, -0.027, 0.03, -0.027), (0.027, -0.03, 0.027, 0.03), (-0.03, 0.027, 0.03, 0.027), (-0.027, -0.03, -0.027, 0.03)):
        F.brick_wall(b, rnd, chx + x0, chy + y0, chx + x1, chy + y1, 0.21, 0.41, thick=0.008)
    o += b.objects()
    o.append(box("chimneyCap", (0.076, 0.076, 0.013), (chx, chy, 0.4165), mat("capSooty", 0x6A4234, rough=1.0, grain=0.4, scale=150), bevel=0.002))
    o.append(box("chimneyMouth", (0.042, 0.042, 0.002), (chx, chy, 0.424), soot()))
    b = R.Batch("kilnStack")
    bricks = F.brick_mats()
    for i in range(4):
        for j in range(3):
            b.box(bricks[(i + j) % 4], (0.048, 0.025, 0.0152), Matrix.Translation((0.22 + (j % 2) * 0.006, cy - 0.09 + j * 0.028, 0.009 + i * 0.0165)) @ Matrix.Rotation(rnd.uniform(-0.08, 0.08), 4, "Z"))
    o += b.objects()
    clay_heap(o, rnd, -0.22, cy - 0.06, 0.075, 0.05)
    for dx, sx_, sy_ in ((-0.033, 0.006, 0.035), (0.033, 0.006, 0.035), (0.0, 0.0, 0.0)):
        if sx_:
            o.append(box("mouldSide", (sx_, sy_, 0.014), (-0.12 + dx, cy - 0.17, 0.012), F.wood(2)))
    for dy in (-0.0175, 0.0175):
        o.append(box("mouldEnd", (0.072, 0.006, 0.014), (-0.12, cy - 0.17 + dy, 0.012), F.wood(2)))
    logs(o, 0.06, cy - 0.17)
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the rice and oil mill (US-304, spec 038 §12)

# By size (small, medium, large): hall width, depth and wall height, the husk chimney's height, the drying floor, paddy sacks, drums, silos.
RICE_SIZES = (
    dict(w=0.30, d=0.20, h=0.15, chim=0.30, apron=(0.17, 0.085), sacks=3, drums=2, silos=0, bay=False),
    dict(w=0.36, d=0.22, h=0.17, chim=0.37, apron=(0.20, 0.095), sacks=5, drums=3, silos=1, bay=True),
    dict(w=0.42, d=0.25, h=0.21, chim=0.45, apron=(0.23, 0.105), sacks=7, drums=4, silos=2, bay=True),
)
RICE_CY = 0.08


def rice_chimney_top(size):
    """The husk chimney's mouth, in the model's own units: the smoke starts here (it stands at the hall's back right)."""
    z = RICE_SIZES[size]
    return (z["w"] / 2 - 0.035, RICE_CY + z["d"] / 2 + 0.035, z["chim"] + 0.01)


def drum(o, x, y, hexv, z0=0.0):
    """A 200-litre steel drum: a ribbed barrel with a lid."""
    m = paint("drum%x" % hexv, hexv)
    o.append(cyl("drum", 0.0125, 0.0125, 0.036, (x, y, z0 + 0.018), m, segs=20))
    for dz in (0.009, 0.027):
        o.append(cyl("drumRib", 0.0133, 0.0133, 0.0016, (x, y, z0 + dz), m, segs=20))
    o.append(cyl("drumLid", 0.0108, 0.0108, 0.0012, (x, y, z0 + 0.0366), F.iron(), segs=20))


def oil_tins(o, x, y, rows=2, cols=3):
    """Square 15 kg tins of oil stacked on a pallet."""
    o.append(box("pallet", (cols * 0.0185 + 0.004, rows * 0.0185 + 0.004, 0.005), (x, y, 0.0025), F.wood(2)))
    tin_m = paint("oilTin", 0xD9A62E)
    for i in range(cols):
        for j in range(rows):
            o.append(box("oilTin", (0.0165, 0.0165, 0.026), (x + (i - (cols - 1) / 2) * 0.0185, y + (j - (rows - 1) / 2) * 0.0185, 0.018), tin_m, bevel=0.0012))
            o.append(box("oilTinCap", (0.005, 0.005, 0.003), (x + (i - (cols - 1) / 2) * 0.0185 + 0.004, y + (j - (rows - 1) / 2) * 0.0185, 0.0325), F.iron()))


def silo(o, x, y, h):
    """A steel storage bin for paddy: ribbed drum, a cone roof, a ladder up its side, a chute at the foot."""
    m = mat("siloSteel", 0xB9C0C4, rough=0.45, grain=0.12, scale=120, metal=0.8)
    o.append(cyl("siloBody", 0.036, 0.036, h, (x, y, 0.03 + h / 2), m, segs=28))
    for k in range(1, 6):
        o.append(cyl("siloRib", 0.0373, 0.0373, 0.0022, (x, y, 0.03 + h * k / 6), m, segs=28))
    o.append(cyl("siloRoof", 0.041, 0.004, 0.03, (x, y, 0.03 + h + 0.015), m, segs=28))
    o.append(cyl("siloCap", 0.007, 0.007, 0.008, (x, y, 0.03 + h + 0.034), m, segs=12))
    o.append(cyl("siloPlinth", 0.039, 0.039, 0.03, (x, y, 0.015), F.concrete(1), segs=28))
    lx = x + 0.026
    for dx in (-0.004, 0.004):
        o.append(F.rod("ladderRail", (lx + dx, y - 0.026, 0.03), (lx + dx, y - 0.026, 0.03 + h), 0.0013, F.iron(), segs=6))
    for k in range(1, int(h / 0.014)):
        o.append(F.rod("ladderRung", (lx - 0.005, y - 0.026, 0.03 + k * 0.014), (lx + 0.005, y - 0.026, 0.03 + k * 0.014), 0.0012, F.iron(), segs=6))
    o.append(box("siloChute", (0.014, 0.02, 0.012), (x - 0.01, y - 0.04, 0.05), F.iron(), rot=Matrix.Rotation(math.radians(-24), 3, "X")))


def rice_machines(o, size, w, cy, d):
    """Seen through the open front: the rice huller (green iron, a hopper and a flywheel) and the oil expeller (a heavy grey press over
    its drip tray), a blue motor between them with its belts."""
    green = paint("hullerGreen", 0x2F6B45)
    grey = mat("pressGrey", 0x7C8187, rough=0.5, grain=0.2, scale=140, metal=0.6)
    hx, hy = -w * 0.2, cy - 0.025
    o.append(box("hullerBody", (0.07, 0.052, 0.058), (hx, hy, 0.069), green, bevel=0.003))
    tin = mat("hopperTin", 0xA7B0B5, rough=0.4, grain=0.18, scale=60, metal=0.75)
    o.append(R.poly_mesh("hullerHopper", [(hx - 0.034, hy - 0.026, 0.162), (hx + 0.034, hy - 0.026, 0.162), (hx + 0.034, hy + 0.026, 0.162), (hx - 0.034, hy + 0.026, 0.162),
                                          (hx - 0.011, hy - 0.011, 0.098), (hx + 0.011, hy - 0.011, 0.098), (hx + 0.011, hy + 0.011, 0.098), (hx - 0.011, hy + 0.011, 0.098)],
                         [(4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], tin, outline=False))
    b = R.Batch("paddyInHopper")
    F.heap(b, rnd_for(size), [mat("paddyGrain", 0xC9A64A, rough=0.7, scale=300)], hx, hy, 0.152, 0.028, 0.022, 0.011, 200, 0.003, flat=0.7)
    o += b.objects()
    o.append(cyl("flywheel", 0.027, 0.027, 0.008, (hx + 0.043, hy + 0.012, 0.092), F.iron(), segs=28, rot=lie("x")))
    o.append(cyl("flywheelHub", 0.008, 0.008, 0.011, (hx + 0.043, hy + 0.012, 0.092), steel(), segs=14, rot=lie("x")))
    o.append(box("huskChute", (0.02, 0.03, 0.012), (hx - 0.012, hy + 0.04, 0.05), green, rot=Matrix.Rotation(math.radians(20), 3, "X")))
    o.append(box("riceSpout", (0.016, 0.04, 0.01), (hx - 0.016, hy - 0.046, 0.058), tin, rot=Matrix.Rotation(math.radians(22), 3, "X")))
    o += F.sack("riceBag", hx - 0.016, hy - 0.07, 0.039, hexv=0xE6DCC2)
    ex, ey = w * 0.2, cy - 0.02
    o.append(box("pressBase", (0.07, 0.07, 0.03), (ex, ey, 0.05), F.concrete(1), bevel=0.003))
    o.append(cyl("pressBody", 0.026, 0.026, 0.07, (ex, ey, 0.1), grey, segs=28))
    o.append(cyl("pressBand", 0.028, 0.028, 0.006, (ex, ey, 0.083), F.iron(), segs=28))
    o.append(cyl("pressFeed", 0.028, 0.012, 0.028, (ex, ey, 0.149), tin, segs=24))
    o.append(box("pressTray", (0.05, 0.03, 0.006), (ex, ey - 0.05, 0.047), steel(), bevel=0.001))
    o.append(box("oilCan", (0.016, 0.016, 0.022), (ex, ey - 0.052, 0.059), paint("oilTin", 0xD9A62E), bevel=0.001))
    o.append(box("cakeChute", (0.022, 0.028, 0.008), (ex + 0.035, ey + 0.004, 0.056), grey))
    blue = paint("motorBlue", 0x25588C)
    mx = (hx + ex) / 2 + 0.004
    o.append(cyl("motor", 0.022, 0.022, 0.05, (mx, cy + 0.06, 0.062), blue, segs=24, rot=lie("x")))
    o.append(box("motorFoot", (0.06, 0.04, 0.01), (mx, cy + 0.06, 0.044), F.iron(), bevel=0.002))
    for z in (0.06, 0.1):
        o.append(box("belt", (0.1, 0.006, 0.003), (mx, cy + 0.06, z), rubber()))


def rnd_for(size):
    return random.Random(2800 + size)


def model_rice_mill(size, stage):
    """A village rice and oil mill: a lime-washed hall with a maroon band and a yellow board, its shutter rolled up; inside, the green rice
    huller and the oil expeller with a motor between; behind, a brick chimney for the husk fire (no smoke is part of the picture); before it a
    drying floor spread with paddy, jute sacks, white rice bags, drums and tins of oil. The medium adds a side bay and a silo; the large a taller
    hall, two silos and a loading step."""
    z = RICE_SIZES[size]
    w, d, h, cy = z["w"], z["d"], z["h"], RICE_CY
    rnd = random.Random(2800 + size)
    o = []
    shed_site(o, rnd, w + 0.2, d, cy)
    chx, chy = rice_chimney_top(size)[0], rice_chimney_top(size)[1]
    if stage == "building":
        shed_going_up(o, rnd, w, d, cy, -0.02, -w / 2 - 0.02)
        for k in range(size + 1):
            packed_crate(o, w / 2 - 0.05 - k * 0.075, -0.10 - k * 0.012, 0.07, 0.06, 0.06 + 0.012 * k)
        b = R.Batch("chimneyRising")
        for x0, y0, x1, y1 in ((-0.02, -0.018, 0.02, -0.018), (0.018, -0.02, 0.018, 0.02), (-0.02, 0.018, 0.02, 0.018), (-0.018, -0.02, -0.018, 0.02)):
            F.brick_wall(b, rnd, chx + x0, chy + y0, chx + x1, chy + y1, 0.0, 0.08 + 0.03 * size, ragged=True, thick=0.008)
        o += b.objects()
        for k in range(z["silos"]):
            o.append(cyl("siloPad", 0.039, 0.039, 0.014, (w / 2 + 0.065, cy + 0.075 - k * 0.1, 0.042), F.concrete(1), segs=28))
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    h = shed_shell(o, rnd, w, d, cy, lime("riceLime", 0xE6D2A6), 0x7E2A25, F.concrete(0), h=h)
    signboard(o, 0.0, cy - d / 2 - 0.046, 0.035 + h - 0.004, w * 0.62, 0.05, 0xE3AE2E, 0x2F6B45, "sack")
    rice_machines(o, size, w, cy, d)
    # the husk chimney at the back right: laid brick round a core, a sooty cap
    ch = z["chim"]
    o.append(box("chimneyCore", (0.036, 0.036, ch), (chx, chy, ch / 2), F.mortar()))
    b = R.Batch("chimney")
    for x0, y0, x1, y1 in ((-0.02, -0.018, 0.02, -0.018), (0.018, -0.02, 0.018, 0.02), (-0.02, 0.018, 0.02, 0.018), (-0.018, -0.02, -0.018, 0.02)):
        F.brick_wall(b, rnd, chx + x0, chy + y0, chx + x1, chy + y1, 0.0, ch, thick=0.008)
    o += b.objects()
    o.append(box("chimneyCap", (0.05, 0.05, 0.01), (chx, chy, ch + 0.003), mat("capSooty", 0x6A4234, rough=1.0, grain=0.4, scale=150), bevel=0.002))
    o.append(box("chimneyMouth", (0.028, 0.028, 0.002), (chx, chy, ch + 0.0085), soot()))
    # the husk heap by the hall's side, bran-brown
    b = R.Batch("huskHeap")
    F.heap(b, rnd, F.mats("husk", 0xC8A25C, 0xB48F48, 0xD6B672), -w / 2 - 0.045, cy + 0.04, 0.0, 0.032, 0.028, 0.026, 320, 0.0022, flat=0.75)
    o += b.objects()
    # the drying floor in the yard, spread and raked in rows
    aw, ad = z["apron"]
    ax, ay = -0.03 - 0.0 * w, cy - d / 2 - 0.085
    o.append(box("dryingFloor", (aw, ad, 0.008), (ax, ay, 0.004), F.concrete(2), bevel=0.0008))
    b = R.Batch("paddyOnFloor")
    pm = F.mats("paddySpread", 0xC9A64A, 0xB89238, 0xD6B65C, rough=0.7, scale=320)
    rows = 5
    for r in range(rows):
        yy = ay - ad / 2 + (r + 0.5) * ad / rows
        F.heap(b, rnd, pm, ax, yy, 0.0078, aw * 0.46, ad / rows * 0.4, 0.0032, int(aw * ad / rows * 52000), 0.0019, flat=0.5)
    o += b.objects()
    o.append(F.rod("rakeHandle", (ax + aw / 2 + 0.012, ay + ad / 2 - 0.004, 0.0), (ax + aw / 2 - 0.016, ay + ad / 2 - 0.006, 0.07), 0.0016, F.wood(1), segs=6))
    o.append(box("rakeHead", (0.003, 0.02, 0.004), (ax + aw / 2 - 0.016, ay + ad / 2 - 0.006, 0.07), F.wood(1)))
    # paddy sacks to the left of the door, white rice bags to the right, drums and tins of oil
    for i in range(z["sacks"]):
        col, row = i % 4, i // 4
        o += F.sack("paddySack%d" % i, -w / 2 - 0.02 - col * 0.034 - row * 0.017, cy - d / 2 - 0.045 - row * 0.012, 0.018 + (0.026 if row else 0.0), angle=0.2 * i)
    for i in range(1 + size):
        o += F.sack("riceSack%d" % i, w / 2 + 0.03 + (i % 2) * 0.03, cy - d / 2 - 0.03 - (i // 2) * 0.026, 0.018, angle=-0.3 * i, hexv=0xE6DCC2)
    for i in range(z["drums"]):
        drum(o, w / 2 - 0.02 - (i % 2) * 0.03, cy - d / 2 - 0.095 - (i // 2) * 0.03, (0x2A62A8, 0x3E7A3A, 0xA9362A, 0x2A62A8)[i])
    oil_tins(o, w / 2 + 0.05, cy - d / 2 - 0.1, 2, 2 + size)
    bench(o, -w / 2 + 0.03, cy - d / 2 - 0.15)
    # medium and large: a side bay for the press, a loading step
    if z["bay"]:
        bw = 0.12 + 0.02 * size
        bx = -w / 2 - bw / 2 + 0.002
        bd, bh = d * 0.8, h * 0.8
        o.append(box("bayBack", (bw, 0.02, bh), (bx, cy + bd / 2 - 0.01 + 0.02, 0.035 + bh / 2), lime("riceLime2", 0xDBC796)))
        o.append(box("bayFront", (bw, 0.02, bh), (bx, cy - bd / 2 + 0.03, 0.035 + bh / 2), lime("riceLime2", 0xDBC796)))
        o.append(box("bayEnd", (0.02, bd, bh), (bx - bw / 2 + 0.01, cy + 0.02, 0.035 + bh / 2), lime("riceLime2", 0xDBC796)))
        o.append(F.tin_sheet("bayRoof", bw + 0.03, bd + 0.07, 0.035 + bh + 0.014, F.tin(), tilt=math.radians(9), ribs=10, cx=bx, cy=cy + 0.03))
        o.append(box("bayDoor", (0.05, 0.006, bh * 0.7), (bx, cy - bd / 2 + 0.019, 0.035 + bh * 0.35), F.wood(1)))
    if size == 2:
        o.append(box("dock", (0.15, 0.05, 0.03), (w / 2 + 0.01, cy - d / 2 - 0.02, 0.05), F.concrete(0), bevel=0.002))
    for k in range(z["silos"]):
        silo(o, w / 2 + 0.065, cy + 0.075 - k * 0.1, 0.2 + 0.03 * size)
    pole = F.concrete(1)
    o.append(cyl("pole", 0.0078, 0.0062, 0.32, (-w / 2 - 0.12, cy - 0.02, 0.16), pole, segs=12))
    o.append(box("crossarm", (0.074, 0.008, 0.008), (-w / 2 - 0.12, cy - 0.02, 0.305), F.iron()))
    for dx in (-0.03, 0.03):
        o.append(cyl("insulator", 0.0045, 0.0035, 0.012, (-w / 2 - 0.12 + dx, cy - 0.02, 0.315), paint("insulator", 0xE4E0D4)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the food processing plant (US-162, spec 042 §3.1, §12)

# By size (small, medium, large): the packing hall, its stainless tanks, the boiler stack, the pallets of cartons in the yard, a second dock bay.
FOOD_SIZES = (
    dict(w=0.30, d=0.21, h=0.15, tanks=1, stack=0.30, pallets=3, bay=False),
    dict(w=0.345, d=0.235, h=0.18, tanks=2, stack=0.38, pallets=5, bay=False),
    dict(w=0.39, d=0.26, h=0.215, tanks=3, stack=0.46, pallets=7, bay=False),
)
FOOD_CY = 0.03
FOOD_BAND = 0x2F7F86
CARTON_LABELS = (0xC8402F, 0xE6B422, 0xE07B2A, 0x3A6FB0)   # chips, cornflakes, fruit pulp, packed milk


def food_stack_top(size):
    """The boiler stack's mouth, in the model's own units: the smoke starts here (it stands at the hall's back right)."""
    z = FOOD_SIZES[size]
    return (z["w"] / 2 - 0.045, FOOD_CY + z["d"] / 2 + 0.04, z["stack"] + 0.01)


def stainless_tank(o, x, y, h, r):
    """A vertical stainless tank on four legs: a ribbed drum, a dished top with a hatch, a gauge ladder, an outlet valve at the foot."""
    m = steel()
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(F.rod("tankLeg", (x + sx * r * 0.7, y + sy * r * 0.7, 0.0), (x + sx * r * 0.7, y + sy * r * 0.7, 0.03), 0.0034, F.iron(), segs=8))
    o.append(cyl("tankBody", r, r, h, (x, y, 0.03 + h / 2), m, segs=28))
    for k in range(1, 4):
        o.append(cyl("tankBand", r * 1.03, r * 1.03, 0.0022, (x, y, 0.03 + h * k / 4), m, segs=28))
    o.append(cyl("tankTop", r, r * 0.55, 0.024, (x, y, 0.03 + h + 0.012), m, segs=28))
    o.append(cyl("tankHatch", r * 0.22, r * 0.22, 0.008, (x, y, 0.03 + h + 0.028), F.iron(), segs=14))
    o.append(F.rod("gauge", (x + r * 1.02, y, 0.05), (x + r * 1.02, y, 0.03 + h - 0.01), 0.0018, F.iron(), segs=6))
    o.append(cyl("valve", 0.006, 0.006, 0.014, (x, y - r - 0.006, 0.05), paint("valveRed", 0xB5372A), segs=12, rot=lie("y")))


def carton_pallet(o, x, y, cols, rows, layers, label):
    """Kraft cartons stacked on a pallet, each with a coloured label for what is inside, a wrap of film round the top."""
    cw, cd, ch = 0.021, 0.017, 0.015
    o.append(box("palletBoards", (cols * cw + 0.006, rows * cd + 0.006, 0.006), (x, y, 0.003), F.wood(2)))
    carton = paint("carton", 0xC9A46A)
    lab = paint("label%x" % label, label)
    for k in range(layers):
        for i in range(cols):
            for j in range(rows):
                cx, cy_, z = x + (i - (cols - 1) / 2) * cw, y + (j - (rows - 1) / 2) * cd, 0.006 + ch * (k + 0.5)
                o.append(box("carton", (cw - 0.0014, cd - 0.0014, ch - 0.0012), (cx, cy_, z), carton, bevel=0.0008))
                if j == 0:
                    o.append(box("cartonLabel", (cw * 0.55, 0.0012, ch * 0.5), (cx, cy_ - cd / 2 - 0.0002, z), lab))


def food_loading_dock(o, w, d, cy, h):
    """The dock annex on the hall's left: a low block with a roller door on the front, a raised concrete apron before it and a steel canopy over the apron."""
    dx = -w / 2 - 0.095
    ah = h * 0.82
    wall = paint("dockWall", 0xCFD8D8)
    o.append(box("annex", (0.16, d * 0.7, ah), (dx, cy + d * 0.05, 0.035 + ah / 2), wall))
    fy = cy + d * 0.05 - d * 0.35
    o.append(F.tin_sheet("annexRoof", 0.19, d * 0.7 + 0.05, 0.035 + ah + 0.012, F.tin(), tilt=math.radians(5), ribs=12, cx=dx, cy=cy + d * 0.05))
    o.append(box("rollerDoor", (0.1, 0.005, ah * 0.7), (dx, fy - 0.0025, 0.035 + ah * 0.35), mat("rollerSteel", 0x9AA3A8, rough=0.45, metal=0.7)))
    for k in range(7):
        o.append(box("rollerRib", (0.1, 0.0012, 0.0016), (dx, fy - 0.0055, 0.045 + k * ah * 0.09), F.iron()))
    o.append(box("dockApron", (0.18, 0.07, 0.016), (dx, fy - 0.04, 0.043), F.concrete(0), bevel=0.002))
    o.append(F.tin_sheet("dockCanopy", 0.19, 0.08, 0.035 + ah * 0.94, F.tin(), tilt=math.radians(6), ribs=12, cx=dx, cy=fy - 0.04))
    for sx in (-1, 1):
        o.append(F.rod("canopyPost", (dx + sx * 0.085, fy - 0.075, 0.05), (dx + sx * 0.085, fy - 0.075, 0.035 + ah * 0.94), 0.003, F.iron(), segs=8))


def model_food_plant(size, stage):
    """A small food processing plant: a cream hall with a teal band, a steel roof, a loading dock with a roller door and canopy on the left;
    stainless tanks with a pipe run to the hall's right wall; a boiler stack at the back; pallets of coloured cartons in the yard. The
    medium adds a second tank and a side bay; the large a taller hall and a third tank. No smoke is part of the picture."""
    z = FOOD_SIZES[size]
    w, d, h, cy = z["w"], z["d"], z["h"], FOOD_CY
    rnd = random.Random(3100 + size)
    o = []
    # Its base from the dock's end to the tanks' and no further: an acre is 0.75 across in these units, the picture stands a little up and to the right on it, and the estate's
    # wall is on the edge (the owner, 2026-12-29: the large one stood on the wall and over the road's verge).
    x0, x1 = -w / 2 - 0.185, w / 2 + 0.115
    first = len(o)
    yard(o, rnd, x1 - x0 - 0.03, 0.22, -0.155)
    o.append(box("plinth", (x1 - x0, d + 0.03, 0.035), (0, cy, 0.0175), F.concrete(1), bevel=0.004))
    b = R.Batch("plinthFace")
    F.brick_wall(b, rnd, (x0 - x1) / 2 + 0.003, cy - d / 2 - 0.016, (x1 - x0) / 2 - 0.003, cy - d / 2 - 0.016, 0.0, 0.031, thick=0.004)
    o += b.objects()
    for part in o[first:]:
        part.matrix_world = Matrix.Translation(((x0 + x1) / 2, 0, 0)) @ part.matrix_world
    sx_, sy_, sz_ = food_stack_top(size)
    if stage == "building":
        shed_going_up(o, rnd, w, d, cy, -0.02, -w / 2 - 0.02)
        for k in range(size + 1):
            packed_crate(o, w / 2 - 0.06 - k * 0.08, -0.10 - k * 0.012, 0.075, 0.062, 0.07 + 0.012 * k)
        b = R.Batch("stackRising")
        for x0, y0, x1, y1 in ((-0.016, -0.014, 0.016, -0.014), (0.014, -0.016, 0.014, 0.016), (-0.016, 0.014, 0.016, 0.014), (-0.014, -0.016, -0.014, 0.016)):
            F.brick_wall(b, rnd, sx_ + x0, sy_ + y0, sx_ + x1, sy_ + y1, 0.0, 0.07 + 0.03 * size, ragged=True, thick=0.007)
        o += b.objects()
        for k in range(z["tanks"]):
            o.append(cyl("tankPad", 0.034, 0.034, 0.014, (w / 2 + 0.07, cy + 0.075 - k * 0.095, 0.042), F.concrete(1), segs=28))
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    h = shed_shell(o, rnd, w, d, cy, paint("plantWall", 0xDCE3E3), FOOD_BAND, F.concrete(0), h=h)
    signboard(o, 0.0, cy - d / 2 - 0.046, 0.035 + h - 0.004, w * 0.62, 0.05, 0xF1D9A8, FOOD_BAND, "packet")
    # inside the open front: a packing line, a conveyor with cartons and a sealing machine
    belt_m = paint("beltGrey", 0x5A6168)
    o.append(box("conveyor", (w * 0.62, 0.03, 0.012), (0.0, cy - 0.02, 0.07), belt_m, bevel=0.001))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(F.rod("conveyorLeg", (sx * w * 0.29, cy - 0.02 + sy * 0.012, 0.04), (sx * w * 0.29, cy - 0.02 + sy * 0.012, 0.066), 0.0022, F.iron(), segs=6))
    o.append(box("sealer", (0.06, 0.05, 0.07), (w * 0.12, cy - 0.02, 0.105), paint("sealerBlue", 0x2A62A8), bevel=0.003))
    o.append(box("sealerHood", (0.07, 0.056, 0.012), (w * 0.12, cy - 0.02, 0.146), steel(), bevel=0.002))
    for k in range(4):
        o.append(box("beltCarton", (0.02, 0.016, 0.014), (-w * 0.28 + k * 0.045, cy - 0.02, 0.083), paint("carton", 0xC9A46A), bevel=0.0008))
    # the boiler stack at the back right: a steel flue with bands and a stay wire
    st = z["stack"]
    o.append(cyl("stackFlue", 0.011, 0.011, st, (sx_, sy_, st / 2), mat("stackSteel", 0x8E979C, rough=0.5, grain=0.14, scale=120, metal=0.7), segs=20))
    for k in range(1, 4):
        o.append(cyl("stackBand", 0.0118, 0.0118, 0.002, (sx_, sy_, st * k / 4), F.iron(), segs=20))
    o.append(cyl("stackCap", 0.0145, 0.0115, 0.008, (sx_, sy_, st + 0.003), F.iron(), segs=20))
    o.append(cyl("stackMouth", 0.0095, 0.0095, 0.002, (sx_, sy_, st + 0.0085), soot(), segs=20))
    o.append(box("boilerHouse", (0.07, 0.05, 0.075), (sx_ - 0.045, sy_ - 0.02, 0.035 + 0.0375), paint("boilerWall", 0xC4CCCC), bevel=0.002))
    # tanks on the right with a pipe run into the wall
    for k in range(z["tanks"]):
        stainless_tank(o, w / 2 + 0.07, cy + 0.07 - k * 0.088, 0.15 + 0.012 * size, 0.032)
    o.append(F.rod("pipeRun", (w / 2 + 0.07, cy + 0.07, 0.12), (w / 2 + 0.007, cy + 0.07, 0.12), 0.0034, steel(), segs=10))
    o.append(F.rod("pipeRun2", (w / 2 + 0.07, cy - 0.018, 0.09), (w / 2 + 0.007, cy - 0.018, 0.09), 0.0034, steel(), segs=10))
    # the dock, with a van backed up to it
    food_loading_dock(o, w, d, cy, h)
    # pallets of cartons in the front yard, each colour a product
    for i in range(z["pallets"]):
        col, row = i % 4, i // 4
        carton_pallet(o, -w / 2 + 0.03 + col * 0.075, cy - d / 2 - 0.1 - row * 0.062, 2, 2, 2 + (i % 2), CARTON_LABELS[i % 4])
    if z["bay"]:
        bw = 0.13 + 0.02 * size
        bx = w / 2 + bw / 2 - 0.002 + 0.12
        bd, bh = d * 0.62, h * 0.78
        wall = paint("plantWall2", 0xCFD8D8)
        o.append(box("bayBack", (bw, 0.02, bh), (bx, cy + bd / 2 - 0.01 + 0.02, 0.035 + bh / 2), wall))
        o.append(box("bayEnd", (0.02, bd, bh), (bx + bw / 2 - 0.01, cy + 0.02, 0.035 + bh / 2), wall))
        o.append(box("bayFront", (bw, 0.02, bh), (bx, cy - bd / 2 + 0.03, 0.035 + bh / 2), wall))
        o.append(F.tin_sheet("bayRoof", bw + 0.03, bd + 0.07, 0.035 + bh + 0.014, F.tin(), tilt=math.radians(8), ribs=10, cx=bx, cy=cy + 0.03))
    pole = F.concrete(1)
    o.append(cyl("pole", 0.0078, 0.0062, 0.34, (-w / 2 - 0.2, cy - 0.06, 0.17), pole, segs=12))
    o.append(box("crossarm", (0.074, 0.008, 0.008), (-w / 2 - 0.2, cy - 0.06, 0.325), F.iron()))
    for dx in (-0.03, 0.03):
        o.append(cyl("insulator", 0.0045, 0.0035, 0.012, (-w / 2 - 0.2 + dx, cy - 0.06, 0.335), paint("insulator", 0xE4E0D4)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the textile mill (US-353, spec 050 §3.3, §12)

# By size (small, medium, large): the weaving hall, its saw teeth, the chimney, cotton bales, rolls of cloth, the office's floors, the water tank.
TEXTILE_SIZES = (
    dict(w=0.58, d=0.27, h=0.15, teeth=5, chim=0.46, stacks=1, racks=1, floors=1, tank=False, shed=True),
    dict(w=0.78, d=0.28, h=0.16, teeth=6, chim=0.54, stacks=2, racks=2, floors=2, tank=True, shed=True),
    dict(w=0.98, d=0.30, h=0.18, teeth=8, chim=0.64, stacks=3, racks=2, floors=2, tank=True, shed=False),
)
TEXTILE_CY = 0.09
# It covers two acres side by side (the owner, 2026-12-29). An acre is 0.75 across in these units and a wall may stand on its edge, so everything stays within these of the middle.
TEXTILE_LONG, TEXTILE_SHORT = 0.67, 0.30
TEXTILE_INDIGO = 0x2E4A7D


def round_chimney(o, rnd, x, y, h, r0=0.026, r1=0.017):
    """A tall round mill chimney: bricks laid in rings on a tapering core, a pale collar near the top, a sooty mouth."""
    base = 0.075
    brick_block_at(o, rnd, x, y, 0.06, 0.06, 0.035, base)
    o.append(cyl("chimCore", r0 - 0.002, r1 - 0.002, h - base, (x, y, base + (h - base) / 2), F.mortar(), segs=28))
    b = R.Batch("roundChimney")
    bricks = F.brick_mats()
    rows = int((h - base) / 0.0088)
    for row in range(rows):
        k = row / rows
        r, z = r0 + (r1 - r0) * k, base + (row + 0.5) * 0.0088
        n = max(10, int(math.tau * r / 0.0125))
        for i in range(n):
            a = (i + (row % 2) / 2) * math.tau / n
            b.box(bricks[rnd.randrange(4)], (0.004, math.tau * r / n - 0.0014, 0.0074),
                  Matrix.Translation((x + math.cos(a) * r, y + math.sin(a) * r, z)) @ Matrix.Rotation(a, 4, "Z"))
    o += b.objects()
    pale = lime("chimBand", 0xE9DFC8)
    for z, extra in ((h - 0.075, 0.003), (h - 0.0048, 0.0055)):
        rr = r0 + (r1 - r0) * (z - base) / (h - base) + extra
        o.append(cyl("chimCollar", rr, rr, 0.011, (x, y, z), pale, segs=28))
    o.append(cyl("chimMouth", r1 * 0.84, r1 * 0.84, 0.002, (x, y, h + 0.0012), soot(), segs=22))


def brick_block_at(o, rnd, x, y, w, d, z0, z1):
    """A brick base standing anywhere: four coursed faces and a stone cap."""
    b = R.Batch("blockAt")
    for x0, y0, x1, y1 in ((-w / 2, -d / 2, w / 2, -d / 2), (w / 2, -d / 2, w / 2, d / 2), (-w / 2, d / 2, w / 2, d / 2), (-w / 2, -d / 2, -w / 2, d / 2)):
        F.brick_wall(b, rnd, x + x0, y + y0, x + x1, y + y1, z0, z1, thick=0.008)
    o += b.objects()
    o.append(box("blockCap", (w + 0.014, d + 0.014, 0.008), (x, y, z1 + 0.004), lime("chimBand", 0xE9DFC8), bevel=0.0012))


def mill_window(o, x, y, z, w, h, axis="y"):
    """A tall arched mill window: a pale brick arch and sill, many small panes in white bars. axis "y": it looks to the front; "x": to the right."""
    pale, bar, pane = lime("windowPale", 0xE9DFC8), paint("millBar", 0xF2EEE2), mat("millPane", 0x4C6F80, rough=0.12, grain=0.1, scale=60)
    def put(name, sx, sz, dx, dz, out, thick, m, **kw):
        size = (sx, thick, sz) if axis == "y" else (thick, sx, sz)
        loc = (x + dx, y - out, z + dz) if axis == "y" else (x + out, y + dx, z + dz)
        o.append(box(name, size, loc, m, **kw))
    def disc(name, r, dz, out, thick, m):
        loc = (x, y - out, z + dz) if axis == "y" else (x + out, y, z + dz)
        o.append(cyl(name, r, r, thick, loc, m, segs=26, rot=lie("y" if axis == "y" else "x")))
    disc("archPale", w / 2 + 0.006, h / 2, 0.001, 0.006, pale)              # each layer a hair further out: faces in one plane render black
    put("jambPale", w + 0.012, h, 0, 0, 0.0013, 0.006, pale)
    disc("archPane", w / 2, h / 2, 0.0022, 0.007, pane)
    put("pane", w, h, 0, 0, 0.0026, 0.007, pane)
    for k in (-1, 1):
        put("barV", 0.0018, h + w * 0.42, k * w / 6, w * 0.21, 0.0064, 0.0018, bar)
    for k in range(4):
        put("barH", w, 0.0018, 0, -h / 2 + (k + 1) * h / 4, 0.006, 0.0018, bar)
    put("sill", w + 0.018, 0.007, 0, -h / 2 - 0.0035, 0.004, 0.012, pale, bevel=0.0008)


def cotton_bale(o, x, y, z, turn=0.0, seed=0):
    """A pressed bale of cotton in its hessian wrap: white showing at the ends, four iron hoops round it."""
    rot = Matrix.Rotation(turn, 3, "Z")
    o.append(box("bale", (0.056, 0.032, 0.029), (x, y, z + 0.0145), mat("baleCotton", 0xF1ECDF, rough=1.0, grain=0.22, scale=240), bevel=0.0045, rot=rot))
    o.append(box("baleWrap", (0.045, 0.0332, 0.0302), (x, y, z + 0.0145), mat("baleWrap", 0xD9C59B, rough=1.0, grain=0.26, scale=320), bevel=0.0045, rot=rot))
    for k in (-1, 0, 1):
        c = Vector((x, y, z + 0.0145)) + rot @ Vector((k * 0.014, 0, 0))
        o.append(box("hoop", (0.0013, 0.0336, 0.0306), tuple(c), mat("hoopRope", 0x8A6B42, rough=1.0, grain=0.2, scale=300), rot=rot))


def bale_stack(o, x, y, n, cols=4):
    """Bales stacked in rows, the upper ones set back."""
    left, layer, per = n, 0, cols
    while left > 0 and per > 0:
        for i in range(min(per, left)):
            cotton_bale(o, x + (i - (per - 1) / 2) * 0.0595, y + layer * 0.002, layer * 0.0295, turn=(0.03 if (i + layer) % 2 else -0.025))
        left -= per
        layer += 1
        per -= 1


def cloth_rolls(o, x, y, n):
    """Rolls of new cloth lying on a wooden rack, most of them grey cloth as it leaves the loom, a few in colour."""
    colours = (0xEDE6D4, 0xE3DAC4, 0x2E4A7D, 0xF0EADB, 0xB5402F, 0xE8E0CB, 0xD9A02E, 0xEDE6D4)
    per = (n + 1) // 2
    width = per * 0.0185 + 0.008
    for sy in (-1, 1):
        o.append(box("rackBeam", (width, 0.005, 0.005), (x, y + sy * 0.026, 0.0155), F.wood(1)))
        for sx in (-1, 1):
            o.append(box("rackLeg", (0.005, 0.005, 0.014), (x + sx * (width / 2 - 0.004), y + sy * 0.026, 0.007), F.wood(1)))
    for i in range(n):
        layer, col = i // per, i % per
        px, pz = x + (col - (per - 1) / 2) * 0.0185 + layer * 0.009, 0.0268 + layer * 0.0155
        c = colours[i % 8]
        o.append(cyl("clothRoll", 0.0089, 0.0089, 0.075, (px, y, pz), cloth("roll%x" % c, c), segs=22, rot=lie("y")))
        o.append(cyl("clothCore", 0.0026, 0.0026, 0.081, (px, y, pz), F.wood(2), segs=10, rot=lie("y")))


def mill_office(o, rnd, x, y, w, d, floors):
    """The mill's office at the hall's left end: cream plaster, green doors, a balcony on the upper floor, a flat roof with a parapet."""
    wall, pale = lime("officePlaster", 0xE8D9B4), lime("windowPale", 0xE9DFC8)
    fh = 0.098
    top = 0.035 + fh * floors
    o.append(box("officeBlock", (w, d, fh * floors), (x, y, 0.035 + fh * floors / 2), wall))
    fy = y - d / 2
    for f in range(floors):
        z0 = 0.035 + fh * f
        o.append(box("officeBand", (w + 0.006, d + 0.006, 0.007), (x, y, z0 + fh - 0.0065), paint("band%x" % TEXTILE_INDIGO, TEXTILE_INDIGO)))
        o.append(box("officeDoor", (0.028, 0.005, 0.062), (x - w * 0.2, fy - 0.001, z0 + 0.031), paint("millGreen", 0x2F6B4C)))
        o.append(box("officeWinPale", (0.04, 0.004, 0.042), (x + w * 0.2, fy - 0.0008, z0 + 0.047), pale))
        o.append(box("officeWin", (0.032, 0.005, 0.034), (x + w * 0.2, fy - 0.0016, z0 + 0.047), mat("millPane", 0x4C6F80, rough=0.12, grain=0.1, scale=60)))
        for k in (-1, 0, 1):
            o.append(F.rod("officeBarV", (x + w * 0.2 + k * 0.008, fy - 0.005, z0 + 0.03), (x + w * 0.2 + k * 0.008, fy - 0.005, z0 + 0.064), 0.001, F.iron(), segs=6))
        if f > 0:
            o.append(box("balcony", (w, 0.032, 0.005), (x, fy - 0.016, z0 + 0.001), F.concrete(0), bevel=0.001))
            for i in range(9):
                bx = x - w / 2 + 0.003 + i * (w - 0.006) / 8
                o.append(F.rod("baluster", (bx, fy - 0.0305, z0 + 0.003), (bx, fy - 0.0305, z0 + 0.028), 0.0011, F.iron(), segs=6))
            o.append(F.rod("handrail", (x - w / 2 + 0.002, fy - 0.0305, z0 + 0.029), (x + w / 2 - 0.002, fy - 0.0305, z0 + 0.029), 0.0017, F.iron(), segs=8))
    o.append(box("officeSlab", (w - 0.008, d - 0.008, 0.004), (x, y, top + 0.0022), F.concrete(0)))
    for sx in (-1, 1):
        o.append(box("parapetS", (0.007, d - 0.0142, 0.0155), (x + sx * (w / 2 - 0.0035), y, top + 0.00775), wall))
    for sy in (-1, 1):
        o.append(box("parapetF", (w, 0.007, 0.016), (x, y + sy * (d / 2 - 0.0035), top + 0.008), wall))


def face_mill(objs, face):
    """Along x as modelled; along y mirrored first, so the glass of the saw teeth and the windowed end still look at the camera once it is turned."""
    if face == "s":
        return objs
    m = Matrix.Diagonal((-1.0, 1.0, 1.0, 1.0))
    for o in objs:
        o.matrix_world = m @ o.matrix_world
        if o.type == "MESH":                                    # keep the faces outward: bake the mirror and turn them round again
            o.data = o.data.copy()
            o.data.transform(o.matrix_world)
            o.matrix_world = Matrix.Identity(4)
            o.data.flip_normals()
    return R.refit(objs, R.FACINGS["e"])


def model_textile_mill(size, stage):
    """The textile mill: a long red-brick weaving hall with tall arched windows under a saw-tooth roof whose upright sides are glass, a tall
    round chimney, the office at its left end, pressed bales of cotton and rolls of cloth in the yard. Each size adds a saw tooth, a taller
    chimney and more bales; from the medium a water tank stands on the roof; the large mill's office has an upper floor with a balcony."""
    z = TEXTILE_SIZES[size]
    w, d, h, cy, n = z["w"], z["d"], z["h"], TEXTILE_CY, z["teeth"]
    rnd = random.Random(3530 + size)
    o = []
    ow = 0.12 + 0.01 * size                                    # the office
    site = w + ow
    yard(o, rnd, 2 * TEXTILE_LONG, 0.25, -TEXTILE_SHORT + 0.125)
    o.append(box("plinth", (site + 0.04, d + 0.03, 0.035), (0, cy, 0.0175), F.concrete(1), bevel=0.004))
    b = R.Batch("plinthFace")
    F.brick_wall(b, rnd, -site / 2 - 0.017, cy - d / 2 - 0.016, site / 2 + 0.017, cy - d / 2 - 0.016, 0.0, 0.031, thick=0.004)
    o += b.objects()
    hx = ow / 2                                                # the hall's centre, the office to its left
    left, right, front, back = hx - w / 2, hx + w / 2, cy - d / 2, cy + d / 2
    z0, z1 = 0.035, 0.035 + h
    chx, chy = left - ow / 2, back - 0.036                     # in the corner behind the office: nothing stands behind the hall
    if stage == "building":
        b = R.Batch("millRising")
        F.brick_wall(b, rnd, left, front + 0.01, left + w * 0.62, front + 0.01, z0, z0 + 0.075, thick=0.016, ragged=True)
        F.brick_wall(b, rnd, right - 0.008, front + 0.01, right - 0.008, back, z0, z0 + 0.10, thick=0.016, ragged=True)
        F.brick_wall(b, rnd, left, back - 0.008, right, back - 0.008, z0, z0 + 0.125, thick=0.016, ragged=True)
        F.brick_wall(b, rnd, left - ow + 0.008, front + 0.01, left - ow + 0.008, back - 0.05, z0, z0 + 0.06, thick=0.014, ragged=True)
        F.scaffold(b, rnd, (left - 0.01, right + 0.02), (front - 0.02, back + 0.02), 0.21, (0.15,))
        F.building_litter(b, rnd, left, left + 0.2, front - 0.085)
        o += b.objects()
        for k in range(n - 1):                                 # the roof trusses going up, one for each saw tooth
            x0, x1 = left + w * k / n, left + w * (k + 1) / n
            for y in (front + 0.03, back - 0.03):
                o.append(F.rod("truss", (x0, y, z1), (x1, y, z1 + w / n * 0.52), 0.003, F.iron(), segs=8))
                o.append(F.rod("trussPost", (x1, y, z0), (x1, y, z1 + w / n * 0.52), 0.003, F.iron(), segs=8))
                o.append(F.rod("trussTie", (x0, y, z1), (x1, y, z1), 0.0025, F.iron(), segs=8))
        for k in range(size + 2):
            packed_crate(o, right - 0.05 - k * 0.078, front - 0.075 - (k % 2) * 0.01, 0.07, 0.054, 0.062 + 0.01 * (k % 2))
        brick_block_at(o, rnd, chx, chy, 0.06, 0.06, 0.035, 0.075)
        b = R.Batch("chimRising")
        F.brick_wall(b, rnd, chx - 0.02, chy - 0.02, chx + 0.02, chy - 0.02, 0.083, 0.13 + 0.03 * size, ragged=True, thick=0.008)
        F.brick_wall(b, rnd, chx + 0.02, chy - 0.02, chx + 0.02, chy + 0.02, 0.083, 0.13 + 0.03 * size, ragged=True, thick=0.008)
        o += b.objects()
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)

    # the hall's walls: a mortar core with laid brick on the two faces that show
    o.append(box("hallCore", (w - 0.012, d - 0.012, h), (hx, cy, z0 + h / 2), F.mortar()))
    b = R.Batch("hallBrick")
    F.brick_wall(b, rnd, left, front + 0.004, right, front + 0.004, z0, z1, thick=0.01)
    F.brick_wall(b, rnd, right - 0.004, front, right - 0.004, back, z0, z1, thick=0.01)
    o += b.objects()
    pale, glass_m = lime("windowPale", 0xE9DFC8), mat("roofGlass", 0x7FA6B5, rough=0.1, grain=0.08, scale=60)
    o.append(box("string", (w + 0.008, d + 0.008, 0.008), (hx, cy, z1 + 0.001), pale, bevel=0.0008))
    o.append(box("skirt", (w + 0.006, d + 0.006, 0.012), (hx, cy, z0 + 0.006), F.concrete(1)))
    # the saw teeth: each a slope rising to the right and an upright side of glass
    tw, rise = w / n, w / n * 0.52
    slope = math.atan2(rise, tw)
    for k in range(n):
        x0, x1 = left + tw * k, left + tw * (k + 1)
        o.append(R.poly_mesh("tooth", [(x0, front, z1), (x1, front, z1), (x1, front, z1 + rise), (x0, back, z1), (x1, back, z1), (x1, back, z1 + rise)],
                             [(0, 1, 2), (3, 5, 4), (1, 4, 5, 2)], F.brick_mats()[k % 2], outline=False))
        # the front gable: a pale edge along the slope
        o.append(F.rod("rakeEdge", (x0, front - 0.002, z1 + 0.003), (x1, front - 0.002, z1 + rise + 0.003), 0.0038, pale, segs=8))
        run = math.hypot(tw, rise)
        sh = F.tin_sheet("toothRoof", d + 0.03, run + 0.008, 0.0, F.tin(), ribs=16)
        turn = Matrix.Translation(((x0 + x1) / 2, cy, z1 + rise / 2 + 0.007)) @ Matrix.Rotation(-slope, 4, "Y") @ Matrix.Rotation(math.radians(-90), 4, "Z")
        sh.data.transform(turn)
        o.append(sh)
        o.append(box("toothGlass", (0.004, d - 0.02, rise - 0.016), (x1 + 0.002, cy, z1 + rise / 2 + 0.003), glass_m))
        for j in range(9):
            y = front + 0.01 + (d - 0.02) * j / 8
            o.append(box("glassBar", (0.0026, 0.0026, rise - 0.012), (x1 + 0.0046, y, z1 + rise / 2 + 0.003), paint("millBar", 0xF2EEE2)))
        o.append(box("glassRail", (0.003, d - 0.016, 0.0024), (x1 + 0.0046, cy, z1 + rise / 2), paint("millBar", 0xF2EEE2)))
        o.append(box("glassHead", (0.012, d + 0.02, 0.006), (x1 + 0.001, cy, z1 + rise + 0.003), F.iron()))
    # tall windows between brick piers; the gate stands under the second tooth
    gate = 1
    for k in range(n):
        x = left + tw * (k + 0.5)
        if k == gate:
            gw, gh = min(0.074, tw * 0.62), h * 0.62
            o.append(box("gatePale", (gw + 0.016, 0.008, gh), (x, front - 0.003, z0 + gh / 2), pale))
            o.append(cyl("gateArch", gw / 2 + 0.008, gw / 2 + 0.008, 0.008, (x, front - 0.003, z0 + gh), pale, segs=30, rot=lie("y")))
            o.append(box("gateDark", (gw, 0.01, gh), (x, front - 0.004, z0 + gh / 2), soot()))
            o.append(cyl("gateDarkArch", gw / 2, gw / 2, 0.01, (x, front - 0.004, z0 + gh), soot(), segs=30, rot=lie("y")))
            for sx in (-1, 1):                                 # its two leaves stand open
                o.append(box("gateLeaf", (0.004, gw * 0.46, gh), (x + sx * (gw / 2 + 0.003), front - 0.008 - gw * 0.23, z0 + gh / 2), paint("millGreen", 0x2F6B4C)))
            for j in range(2):
                cotton_bale(o, x + (j - 0.5) * 0.05, front - 0.026, z0, turn=0.1 - 0.2 * j)
        else:
            for dx in ((-0.24, 0.24) if tw > 0.12 else (0.0,)):
                mill_window(o, x + dx * tw, front - 0.002, z0 + h * 0.47, min(0.034, tw * 0.3), h * 0.42)
    for k in range(4):
        c = 4
        mill_window(o, right + 0.002, front + d * (k + 0.5) / c, z0 + h * 0.47, 0.034, h * 0.42, axis="x")
    for k in range(n + 1):
        o.append(box("pier", (0.012, 0.009, h), (min(max(left + tw * k, left + 0.006), right - 0.006), front - 0.0035, z0 + h / 2), F.brick_mats()[1]))
    signboard(o, hx + w * 0.02, front - 0.012, z1 + 0.012, w * 0.42, 0.034, 0xF1D9A8, TEXTILE_INDIGO, "spool")
    od = d - 0.082                                             # the office stops short of the back: the chimney's corner
    mill_office(o, rnd, left - ow / 2, front + od / 2, ow, od, z["floors"])
    round_chimney(o, rnd, chx, chy, z["chim"])
    if z["tank"]:                                              # the office roof's black water tank
        tz = 0.035 + 0.098 * z["floors"]
        o.append(cyl("roofTank", 0.021, 0.021, 0.038, (left - ow / 2, front + od * 0.6, tz + 0.027), paint("tankBlack", 0x24272B), segs=26))
        o.append(cyl("roofTankLid", 0.012, 0.007, 0.008, (left - ow / 2, front + od * 0.6, tz + 0.05), paint("tankBlack", 0x24272B), segs=20))
    # the yard: bales in on the left, rolls of cloth out on the right; the smaller mills keep more bales under a tin shed at the end
    for k in range(z["stacks"]):
        bale_stack(o, left - ow * 0.2 + k * 0.235 - (0.1 if size == 2 else 0.0), front - 0.105 - 0.012 * (k % 2), 10 if k % 2 == 0 else 7, cols=4)
    for k in range(z["racks"]):
        cloth_rolls(o, right - 0.09 - k * 0.17, front - 0.095, 8 if k == 0 else 6)
    if z["shed"]:
        sx = (left - ow - TEXTILE_LONG) / 2
        sw = left - ow - 0.04 + TEXTILE_LONG
        storage_shed(o, sx, cy + 0.02, w=sw - 0.04, d=0.16, h=0.10)
        bale_stack(o, sx, cy + 0.02, 6 if size == 0 else 3, cols=3 if size == 0 else 2)
    pole = F.concrete(1)
    px, py = -TEXTILE_LONG + 0.02, front - 0.02
    o.append(cyl("pole", 0.0078, 0.0062, 0.34, (px, py, 0.17), pole, segs=12))
    o.append(box("crossarm", (0.074, 0.008, 0.008), (px, py, 0.325), F.iron()))
    for dx in (-0.03, 0.03):
        o.append(cyl("insulator", 0.0045, 0.0035, 0.012, (px + dx, py, 0.335), paint("insulator", 0xE4E0D4)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the mall (US-354, spec 051 §3.1, §7)
MALL_W, MALL_FRONT, MALL_BACK = 1.24, -0.02, 0.270              # inside TEXTILE_LONG and TEXTILE_SHORT: it covers two acres like the mill
MALL_BASE, MALL_LOW, MALL_UP = 0.022, 0.150, 0.132              # the floor above the paving, the ground floor, the second floor
# Each shopfront: its sign's ground and stripe, and what stands in its window. The supermarket is four units wide, the food court two, at the visible end.
MALL_GROUND = ((-0.62, -0.13, 0x2F7D45, 0xF2E3A0, "shelves"), (0.13, 0.2525, 0xA83260, 0xF0D9C8, "dresses"), (0.2525, 0.375, 0x274C8F, 0xE8C24A, "phones"),
               (0.375, 0.62, 0xD2691E, 0xFBEBC2, "tables"))
MALL_UPPER = ((-0.62, -0.4975, 0x7A3E9D, 0xF1DDF5, "dresses"), (-0.4975, -0.375, 0x1F7A80, 0xF3E9C9, "boxes"), (-0.375, -0.2525, 0xC23B2E, 0xF6E2A6, "toys"), (-0.2525, -0.13, 0x3A3F47, 0xE3B34C, "boxes"),
              (0.13, 0.2525, 0xE0A92F, 0x7A2E1E, "toys"), (0.2525, 0.375, 0xC2527E, 0xF7E6EC, "salon"), (0.375, 0.4975, 0x2F6B4C, 0xF1E3B2, "boxes"), (0.4975, 0.62, 0x2A62A8, 0xF4F0E2, "phones"))


def mall_glass():
    return mat("mallGlass", 0x4E7480, rough=0.1, grain=0.08, scale=50)


def mall_window(o, x0, x1, y, z, kind, seed):
    """What stands behind a shop's glass, drawn just before it: frocks on dummies, shelves of goods, boxes, bright toys, screens, mirrors."""
    rnd = random.Random(seed)
    cols = (0xC8402F, 0xE6B422, 0x2F8A57, 0xF1EBDA, 0x3565A8, 0xD97A2B, 0xB04A86)
    f, w = y - 0.0045, x1 - x0
    def bit(name, dx, dz, sx, sz, c, out=0.0, **kw):
        o.append(box(name, (sx, 0.003, sz), (dx, f - out, z + dz), paint("shop%x" % c, c), **kw))
    if kind == "shelves":
        n = int(w / 0.06)
        for i in range(n):
            cx = x0 + w * (i + 0.5) / n
            for lv in range(4):
                bit("shelf", cx, 0.012 + lv * 0.018, 0.048, 0.0016, 0xE9E2D0, 0.0004)
                for k in range(6):
                    bit("good", cx - 0.0195 + k * 0.0078, 0.0186 + lv * 0.018, 0.0062, rnd.uniform(0.008, 0.0125), cols[rnd.randrange(7)], 0.0008)
    elif kind == "dresses":
        for i in range(3):
            cx, c = x0 + w * (i + 0.5) / 3, cols[(i * 2 + seed) % 7]
            bit("bodice", cx, 0.054, 0.010, 0.016, c, bevel=0.0015)
            o.append(cyl("skirt", 0.0125, 0.0055, 0.032, (cx, f + 0.003, z + 0.031), paint("shop%x" % c, c), segs=16))
            o.append(ball("dummyHead", 0.0052, (cx, f, z + 0.068), paint("shopSkin", 0xB98A60)))
            bit("stand", cx, 0.008, 0.002, 0.016, 0x5A5650)
    elif kind == "tables":
        for i in range(4):
            cx = x0 + w * (i + 0.5) / 4
            bit("counter", cx, 0.018, 0.044, 0.028, (0xB5502F, 0x2F7D45, 0xE0A92F, 0x8A3326)[i])
            bit("menu", cx, 0.066, 0.046, 0.016, (0xF6E2A6, 0xF1EBDA, 0xC8402F, 0xF6E2A6)[i])
            bit("food", cx, 0.036, 0.030, 0.008, (0xE6B422, 0xD97A2B, 0xF1EBDA, 0x9C4A22)[i], 0.0006)
    elif kind == "phones":
        for i in range(4):
            cx = x0 + w * (i + 0.5) / 4
            bit("screenEdge", cx, 0.05, 0.020, 0.032, 0x22262B)
            bit("screen", cx, 0.05, 0.017, 0.028, (0x5FB6D9, 0xE88A4A, 0x7ACB8E, 0xB08AE0)[i], 0.0006)
            bit("plinth", cx, 0.013, 0.020, 0.026, 0xE9E2D0)
    elif kind == "salon":
        for i in range(3):
            cx = x0 + w * (i + 0.5) / 3
            o.append(cyl("mirror", 0.013, 0.013, 0.003, (cx, f, z + 0.052), mat("mirror", 0xC9DCE0, rough=0.05, grain=0.02), segs=24, rot=lie("y")))
            bit("chair", cx, 0.018, 0.016, 0.026, 0x8A2F4C, bevel=0.002)
    else:
        for i in range(5):
            cx = x0 + w * (i + 0.5) / 5
            for lv in range(3):
                bit("stock", cx, 0.012 + lv * 0.020, 0.015, 0.0135, cols[(i + lv * 3 + seed) % 7], bevel=0.0012 if kind == "toys" else 0)


def mall_shop(o, x0, x1, fy, z, high, sign, stripe, kind, seed):
    """One shopfront: glass from floor to canopy, a steel-framed door, a thin canopy, and its painted sign above."""
    w, cx = x1 - x0, (x0 + x1) / 2
    gh = high - 0.058
    o.append(box("shopGlass", (w - 0.012, 0.005, gh), (cx, fy - 0.0015, z + gh / 2), mall_glass()))
    mall_window(o, x0 + 0.008, x1 - (0.036 if w < 0.3 else 0.07), fy, z, kind, seed)
    doors = (x1 - 0.02,) if w < 0.3 else (x1 - 0.046, x1 - 0.022)
    for dx in doors:
        o.append(box("shopDoorFrame", (0.024, 0.008, 0.068), (dx, fy - 0.0035, z + 0.034), steel()))
        o.append(box("shopDoor", (0.0195, 0.0096, 0.063), (dx, fy - 0.0035, z + 0.0335), mat("mallDoor", 0x86A6AC, rough=0.12, grain=0.06)))
        o.append(box("doorPull", (0.0016, 0.012, 0.022), (dx - 0.006, fy - 0.0035, z + 0.034), brass()))
    o.append(box("shopCanopy", (w - 0.004, 0.026, 0.0045), (cx, fy - 0.013, z + gh + 0.003), F.concrete(0), bevel=0.001))
    zs, hs = z + gh + 0.028, 0.034
    o.append(box("mallSign", (w - 0.016, 0.009, hs), (cx, fy - 0.0045, zs), paint("sign%x" % sign, sign), bevel=0.0012))
    o.append(box("mallSignLine", (w * 0.52, 0.0108, 0.0052), (cx + w * 0.10, fy - 0.0045, zs + 0.004), paint("sign%x" % stripe, stripe)))
    o.append(box("mallSignLine", (w * 0.34, 0.0106, 0.0032), (cx + w * 0.01, fy - 0.0045, zs - 0.0075), paint("sign%x" % stripe, stripe)))
    o.append(cyl("mallSignMark", 0.0105, 0.0105, 0.0116, (cx - min(w * 0.33, 0.09), fy - 0.0045, zs), paint("sign%x" % stripe, stripe), segs=24, rot=lie("y")))
    o.append(cyl("mallSignMark", 0.0062, 0.0062, 0.0126, (cx - min(w * 0.33, 0.09), fy - 0.0045, zs), paint("sign%x" % sign, sign), segs=20, rot=lie("y")))


def small_car(o, x, y, hexv, turn=math.pi / 2):
    """A parked hatchback: one body, a glasshouse with a painted roof, four wheels, lamps."""
    n0 = len(o)
    body, dark = mat("car%x" % hexv, hexv, rough=0.3, grain=0.04), mat("carGlass", 0x26343D, rough=0.1, metal=0.3)
    o.append(box("carBody", (0.112, 0.050, 0.021), (0, 0, 0.0225), body, bevel=0.0065))
    o.append(box("carNose", (0.030, 0.047, 0.006), (0.036, 0, 0.0345), body, bevel=0.0028))
    o.append(box("carGlasshouse", (0.064, 0.0445, 0.020), (-0.014, 0, 0.0405), dark, bevel=0.006))
    o.append(box("carRoof", (0.046, 0.040, 0.0035), (-0.016, 0, 0.0512), body, bevel=0.0016))
    for sy in (-1, 1):
        o.append(box("carPillar", (0.0045, 0.0015, 0.018), (-0.014, sy * 0.0226, 0.0405), body))
        o.append(ball("carLamp", 0.0046, (0.0545, sy * 0.0175, 0.0265), paint("lampCream", 0xF4ECC8), scale=(0.6, 1.1, 0.8)))
        o.append(box("carTail", (0.003, 0.009, 0.006), (-0.0555, sy * 0.0185, 0.027), paint("carTail", 0xA82A20)))
        for dx in (-0.034, 0.034):
            o.append(cyl("carTyre", 0.0125, 0.0125, 0.009, (dx, sy * 0.0225, 0.0125), rubber(), segs=20, rot=lie("y")))
            o.append(cyl("carHub", 0.0066, 0.0066, 0.0098, (dx, sy * 0.0225, 0.0125), steel(), segs=14, rot=lie("y")))
    m = Matrix.Translation((x, y, 0.006)) @ Matrix.Rotation(turn, 4, "Z")
    for p in o[n0:]:
        p.matrix_world = m @ p.matrix_world


def scooter(o, x, y, hexv):
    """A scooter on its stand, nose to the building."""
    m = mat("scoot%x" % hexv, hexv, rough=0.35, grain=0.05)
    for dy in (-0.019, 0.019):
        o.append(cyl("scootWheel", 0.0085, 0.0085, 0.0045, (x, y + dy, 0.0145), rubber(), segs=18, rot=lie("x")))
    o.append(box("scootBody", (0.0095, 0.022, 0.012), (x, y - 0.012, 0.0215), m, bevel=0.0035))
    o.append(box("scootFloor", (0.009, 0.018, 0.003), (x, y + 0.004, 0.0145), m))
    o.append(box("scootShield", (0.012, 0.0035, 0.021), (x, y + 0.0145, 0.0255), m, bevel=0.0015))
    o.append(box("scootSeat", (0.0085, 0.021, 0.004), (x, y - 0.0115, 0.0295), paint("scootSeat", 0x2A2422), bevel=0.0015))
    o.append(F.rod("scootBar", (x - 0.009, y + 0.013, 0.0385), (x + 0.009, y + 0.013, 0.0385), 0.0011, F.iron(), segs=6))


def planter(o, x, y, rnd, w=0.05, z=0.006):
    """A long brick-red planter with clipped shrubs and marigolds."""
    o.append(box("planter", (w, 0.022, 0.016), (x, y, z + 0.008), paint("planterClay", 0xA4552F), bevel=0.0015))
    n = max(2, int(w / 0.016))
    for i in range(n):
        px = x - w / 2 + w * (i + 0.5) / n
        o.append(ball("shrub", 0.0095, (px, y, z + 0.0225), mat("shrub%d" % (i % 2), (0x3F7D2A, 0x55913A)[i % 2], rough=1.0, grain=0.4, scale=260), scale=(1, 1, 0.9)))
        for k in range(3):
            a = rnd.uniform(0, math.tau)
            o.append(ball("bloom", 0.0022, (px + math.cos(a) * 0.006, y + math.sin(a) * 0.006, z + 0.0302), paint("marigold", 0xE8932A)))


MALL_GATES = (-0.545, 0.545)                                   # the way in and the way out, both in the front wall
MALL_GATE_W = 0.092


def mall_wall(o, rnd, stage, wall=None, cope=None):
    """A low wall all round it, closed but for two car gates in front: piers, a terracotta coping, and at each gate two lamp pillars and a raised barrier."""
    lx, sy, t, h = TEXTILE_LONG - 0.006, TEXTILE_SHORT - 0.006, 0.012, 0.030
    g = MALL_GATE_W / 2 + 0.012
    front = [(-lx, MALL_GATES[0] - g), (MALL_GATES[0] + g, MALL_GATES[1] - g), (MALL_GATES[1] + g, lx)]
    runs = [("x", sy, -lx, lx)] + [("y", s_ * lx, -sy, sy) for s_ in (-1, 1)] + [("x", -sy, a, b) for a, b in front]
    if stage == "building":
        b = R.Batch("mallWallRising")
        for axis, at, a, c in runs:
            F.brick_wall(b, rnd, *((a, at, c, at) if axis == "x" else (at, a, at, c)), 0.0, 0.026, thick=t, ragged=True)
        o += b.objects()
        return
    wall, cope = wall or lime("mallWall", 0xE9D8B4), cope or lime("mallTerra", 0xB4573A)
    for k, (axis, at, a, c) in enumerate(runs):
        n, mid, hh = c - a, (a + c) / 2, h - 0.0004 * k       # each run a hair lower than the last: tops in one plane render black at the corners
        o.append(box("mallWall", (n, t, hh) if axis == "x" else (t, n, hh), (mid, at, hh / 2) if axis == "x" else (at, mid, hh / 2), wall))
        o.append(box("mallCope", (n + 0.003, t + 0.005, 0.004) if axis == "x" else (t + 0.005, n + 0.003, 0.004), (mid, at, hh + 0.002) if axis == "x" else (at, mid, hh + 0.002), cope, bevel=0.001))
        piers = max(1, round(n / 0.135))
        for i in range(piers + 1) if axis == "x" else range(1, piers):   # a corner's pier is the front or back run's
            q = a + n * i / piers
            o.append(box("mallPier", (0.019, 0.019, h + 0.007), (q, at, (h + 0.007) / 2) if axis == "x" else (at, q, (h + 0.007) / 2), wall))
            o.append(box("mallPierCap", (0.0225, 0.0225, 0.0038), (q, at, h + 0.0089) if axis == "x" else (at, q, h + 0.0089), cope, bevel=0.0008))
    red, white, green = paint("gateRed", 0xC23B2E), paint("gateWhite", 0xF1EEE4), paint("gateGreen", 0x2F7D45)
    for i, gx in enumerate(MALL_GATES):
        for s_ in (-1, 1):
            px = gx + s_ * g
            o.append(box("gatePillar", (0.026, 0.026, 0.066), (px, -sy, 0.033), cope, bevel=0.0015))
            o.append(box("gatePillarCap", (0.031, 0.031, 0.005), (px, -sy, 0.0685), wall, bevel=0.0012))
            o.append(ball("gateLamp", 0.0085, (px, -sy, 0.079), paint("lampCream", 0xF4ECC8)))
            o.append(cyl("gateDisc", 0.0088, 0.0088, 0.003, (px, -sy - 0.0135, 0.047), green if i == 0 else red, segs=26, rot=lie("y")))        # green: the way in; a white bar on red: no way in here
            o.append(box("gateBar", (0.0115, 0.0044, 0.0032) if i else (0.0032, 0.0044, 0.0105), (px, -sy - 0.0135, 0.047), white))
        base = gx - g + 0.017                                   # the barrier, raised
        o.append(box("barrierPost", (0.010, 0.013, 0.027), (base, -sy + 0.018, 0.0195), paint("barrierGrey", 0x5B6066), bevel=0.0015))
        tilt = math.radians(68)
        for k in range(6):
            d = 0.007 + k * 0.0125
            o.append(box("barrierArm", (0.0125, 0.0034, 0.0042), (base + math.cos(tilt) * d, -sy + 0.018, 0.030 + math.sin(tilt) * d), (white, red)[k % 2], rot=Matrix.Rotation(-tilt, 3, "Y")))
    gx = MALL_GATES[0] - g - 0.031                             # the guard's cabin inside the way in, on its outer side, clear of the drive
    o.append(box("cabin", (0.036, 0.034, 0.052), (gx, -sy + 0.032, 0.032), wall, bevel=0.0015))
    o.append(box("cabinGlass", (0.0368, 0.026, 0.017), (gx, -sy + 0.032, 0.041), mall_glass()))
    o.append(box("cabinGlassF", (0.028, 0.0348, 0.017), (gx, -sy + 0.032, 0.0412), mall_glass()))
    o.append(box("cabinRoof", (0.046, 0.044, 0.005), (gx, -sy + 0.032, 0.0605), cope, bevel=0.0015))


def painted_arrow(o, x, y, angle, z):
    """A white road arrow lying on the drive, pointing along x turned by angle."""
    m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(angle, 4, "Z")
    pts = [(-0.026, -0.0028), (0.006, -0.0028), (0.006, -0.0085), (0.024, 0.0), (0.006, 0.0085), (0.006, 0.0028), (-0.026, 0.0028)]
    o.append(R.poly_mesh("driveArrow", [tuple(m @ Vector((px, py, 0.0))) for px, py in pts], [tuple(range(7))], paint("bayWhite", 0xEDE8DB), outline=False))


def mall_forecourt(o, rnd, stage):
    """The paving before it inside its wall: a one-way drive from the way in to the way out along the front, parking on the left, a red path to the doors, cafe tables on the right."""
    w, y0, y1 = 2 * TEXTILE_LONG - 0.02, -TEXTILE_SHORT + 0.004, MALL_FRONT + 0.02
    o.append(box("paving", (w, y1 - y0, 0.006), (0, (y0 + y1) / 2, 0.003), mat("paving", 0xB9AE9A, rough=0.95, grain=0.16, scale=60), bevel=0.001))
    for i in range(1, 27):
        o.append(box("paveJoint", (0.0012, y1 - y0 - 0.004, 0.0005), (-w / 2 + i * w / 27, (y0 + y1) / 2, 0.00625), mat("paveJoint", 0x8F8574)))
    for i in range(1, 5):
        o.append(box("paveJoint", (w - 0.004, 0.0012, 0.0005), (0, y0 + i * (y1 - y0) / 5, 0.0063), mat("paveJoint", 0x8F8574)))
    # the way round the back and the ends, between the building and the wall
    strip = mat("backPaving", 0xA99F8C, rough=0.95, grain=0.18, scale=60)
    o.append(box("backStrip", (w, MALL_BACK - MALL_FRONT + 0.03, 0.004), (0, (MALL_BACK + MALL_FRONT) / 2 + 0.013, 0.002), strip))
    tar = mat("mallDrive", 0x55524E, rough=0.95, grain=0.22, scale=150)
    lane_y = -TEXTILE_SHORT + 0.062
    o.append(box("drive", (1.20, 0.076, 0.0012), (0, lane_y, 0.0068), tar))
    for gx in MALL_GATES:                                      # each gate's ramp runs over the verge to the highway's edge
        o.append(box("apron", (MALL_GATE_W, 0.335, 0.0066), (gx, -TEXTILE_SHORT + 0.025 - 0.1675, 0.0035), tar))
    if stage == "building":
        return
    z = 0.0078
    for ay in (-0.075, -0.20):
        painted_arrow(o, MALL_GATES[0], -TEXTILE_SHORT + ay, math.pi / 2, z)
        painted_arrow(o, MALL_GATES[1], -TEXTILE_SHORT + ay, -math.pi / 2, z)
    for x in (-0.33, 0.16, 0.38):
        painted_arrow(o, x, lane_y, 0.0, z)
    red = mat("redPath", 0xA8583E, rough=0.95, grain=0.18, scale=120)
    o.append(box("redPath", (0.15, 0.148, 0.0008), (0, -0.124, 0.0068), red))
    white = paint("bayWhite", 0xEDE8DB)
    for i in range(6):                                         # a zebra crossing over the drive to the doors
        o.append(box("zebra", (0.013, 0.070, 0.0006), (-0.0625 + i * 0.025, lane_y, z), white))
    for i in range(5):                                         # the bays start past the way in: nothing stands in front of a gate
        o.append(box("bayLine", (0.003, 0.118, 0.0006), (-0.475 + i * 0.076, -0.135, 0.0068), white))
    for i, c in enumerate((0xB0352B, 0xE9E5DA, None, 0x2F5D8C)):
        if c is not None:
            small_car(o, -0.437 + i * 0.076, -0.133, c, turn=math.pi / 2 if i % 2 else -math.pi / 2)
    small_car(o, 0.27, lane_y, 0xD9A02E, turn=0.0)             # one on its way out
    for i, c in enumerate((0x2F8A57, 0xE6B422, 0x3565A8)):
        scooter(o, -0.155 + i * 0.019, -0.105, c)


def model_mall(size, stage):
    """The mall: a long sandstone building with a row of glass shopfronts under painted signs, a tall glass entrance in a terracotta portal, solar
    panels, coolers and a glass ridge on its flat roof; a low wall round it with a way in and a way out for cars, parking, café tables at the food court's end. With the second floor,
    eight more shops behind a glass-railed gallery. Its long front and its right end look at the camera."""
    rnd = random.Random(3540 + size)
    o = []
    stone, terra, pale = lime("mallStone", 0xE4D0A6), lime("mallTerra", 0xB4573A), lime("mallPale", 0xF0E6CF)
    d, cy = MALL_BACK - MALL_FRONT, (MALL_BACK + MALL_FRONT) / 2
    x0, x1 = -MALL_W / 2, MALL_W / 2
    mall_forecourt(o, rnd, stage)
    mall_wall(o, rnd, stage)
    o.append(box("mallPlinth", (MALL_W + 0.02, d + 0.012, MALL_BASE), (0, cy, MALL_BASE / 2), F.concrete(1), bevel=0.003))
    if stage == "building":
        post, slab = F.concrete(1), F.concrete(0)
        z, high = MALL_BASE, MALL_LOW                          # a concrete frame: columns and the roof slab, brick going up behind
        for i in range(9):
            for y in (MALL_FRONT + 0.012, cy, MALL_BACK - 0.012):
                o.append(box("frameColumn", (0.017, 0.017, high - 0.011), (x0 + 0.012 + i * (MALL_W - 0.024) / 8, y, z + (high - 0.011) / 2), post))
        o.append(box("frameSlab", (MALL_W, d, 0.010), (0, cy, z + high - 0.0055), slab, bevel=0.0012))
        b = R.Batch("mallRising")
        F.brick_wall(b, rnd, x0 + 0.012, MALL_BACK - 0.02, x1 - 0.012, MALL_BACK - 0.02, MALL_BASE, MALL_BASE + 0.10, thick=0.014, ragged=True)
        F.brick_wall(b, rnd, x1 - 0.014, MALL_FRONT + 0.03, x1 - 0.014, MALL_BACK - 0.03, MALL_BASE, MALL_BASE + 0.075, thick=0.014, ragged=True)
        F.brick_wall(b, rnd, x0 + 0.02, MALL_FRONT + 0.03, x0 + 0.34, MALL_FRONT + 0.03, MALL_BASE, MALL_BASE + 0.05, thick=0.014, ragged=True)
        top = MALL_BASE + MALL_LOW
        F.scaffold(b, rnd, (0.05, x1 + 0.02), (MALL_FRONT - 0.03, MALL_FRONT - 0.005), top + 0.03, (0.09, 0.17))
        F.building_litter(b, rnd, -0.5, -0.36, -0.13)
        for k in range(3):
            F.brick_stack(b, rnd, -0.2 + k * 0.05, -0.14, columns=3, rows=4)
        o += b.objects()
        for i in range(17):                                    # iron rods standing out of the columns still to rise
            cx = x0 + 0.012 + (i // 2) * (MALL_W - 0.024) / 8 + (0.004 if i % 2 else -0.004)
            o.append(F.rod("starter", (cx, cy, top - 0.004), (cx, cy, top + 0.026), 0.0012, F.rusty(), segs=5))
        for k in range(3):
            packed_crate(o, 0.18 + k * 0.085, -0.14 - (k % 2) * 0.012, 0.072, 0.054, 0.058 + 0.012 * (k % 2))
        mixer(o, 0.5, -0.14)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)

    top = MALL_BASE + MALL_LOW
    o.append(box("mallWalls", (MALL_W, d, MALL_LOW), (0, cy, MALL_BASE + MALL_LOW / 2), stone, bevel=0.002))
    for i, (a, b_, sign, stripe, kind) in enumerate(MALL_GROUND):
        mall_shop(o, a, b_, MALL_FRONT, MALL_BASE, MALL_LOW - 0.012, sign, stripe, kind, 11 + i)
        o.append(box("pilaster", (0.011, 0.012, MALL_LOW), (b_, MALL_FRONT - 0.005, MALL_BASE + MALL_LOW / 2), pale, bevel=0.001))
    o.append(box("pilaster", (0.011, 0.012, MALL_LOW), (x0, MALL_FRONT - 0.005, MALL_BASE + MALL_LOW / 2), pale, bevel=0.001))
    fy2, d2 = MALL_FRONT + 0.034, d - 0.034
    if size:                                                   # the second floor, set back behind a gallery with a glass rail
        cy2 = (fy2 + MALL_BACK) / 2
        o.append(box("gallerySlab", (MALL_W + 0.012, d + 0.012, 0.008), (0, cy, top + 0.002), pale, bevel=0.001))
        o.append(box("mallUpper", (MALL_W - 0.002, d2, MALL_UP), (0, cy2, top + 0.006 + MALL_UP / 2), stone, bevel=0.002))
        for i, (a, b_, sign, stripe, kind) in enumerate(MALL_UPPER):
            mall_shop(o, a, b_, fy2, top + 0.006, MALL_UP - 0.010, sign, stripe, kind, 31 + i)
            o.append(box("pilasterUp", (0.009, 0.010, MALL_UP), (b_, fy2 - 0.004, top + 0.006 + MALL_UP / 2), pale))
        for a, b_ in ((x0, -0.118), (0.118, x1)):
            o.append(box("galleryGlass", (b_ - a - 0.004, 0.0022, 0.022), ((a + b_) / 2, MALL_FRONT - 0.001, top + 0.018), mat("railGlass", 0x9FC3CB, rough=0.08, grain=0.04)))
            o.append(F.rod("galleryRail", (a, MALL_FRONT - 0.001, top + 0.031), (b_, MALL_FRONT - 0.001, top + 0.031), 0.0017, steel(), segs=8))
            n = int((b_ - a) / 0.06)
            for i in range(n + 1):
                gx = a + 0.002 + (b_ - a - 0.004) * i / n
                o.append(F.rod("galleryPost", (gx, MALL_FRONT - 0.001, top + 0.006), (gx, MALL_FRONT - 0.001, top + 0.031), 0.0013, steel(), segs=6))
        top += 0.006 + MALL_UP
    ry0 = fy2 if size else MALL_FRONT
    rd, rcy = MALL_BACK - ry0, (MALL_BACK + ry0) / 2
    # the right end, which looks at the camera: glass and an awning for the food court, a tall banner on the wall, windows above
    for k in range(2):
        gy = cy - 0.075 + k * 0.15
        o.append(box("endGlass", (0.005, 0.115, 0.072), (x1 + 0.0015, gy, MALL_BASE + 0.044), mall_glass()))
        for j in range(4):
            o.append(box("endMullion", (0.0075, 0.002, 0.072), (x1 + 0.0015, gy - 0.0575 + j * 0.0383, MALL_BASE + 0.044), steel()))
        for j in range(5):
            c = (0xD2691E, 0xFBEBC2)[j % 2]
            o.append(box("endAwning", (0.034, 0.0232, 0.003), (x1 + 0.016, gy - 0.0464 + j * 0.0232, MALL_BASE + 0.089), cloth("endAwn%x" % c, c), rot=Matrix.Rotation(0.42, 3, "Y")))
    o.append(box("endSign", (0.008, 0.21, 0.030), (x1 + 0.003, cy, MALL_BASE + 0.122), paint("signd2691e", 0xD2691E), bevel=0.001))
    o.append(box("endSignLine", (0.0098, 0.12, 0.005), (x1 + 0.003, cy, MALL_BASE + 0.124), paint("signfbebc2", 0xFBEBC2)))
    if size:
        for k, (c, c2) in enumerate(((0xB4573A, 0xF0E6CF), (0x2F6B4C, 0xF6E2A6), (0x274C8F, 0xF2E3A0))):
            by = rcy - 0.09 + k * 0.09
            o.append(box("banner", (0.005, 0.054, 0.092), (x1 + 0.0025, by, top - MALL_UP / 2 - 0.002), paint("sign%x" % c, c)))
            o.append(cyl("bannerMark", 0.014, 0.014, 0.0066, (x1 + 0.0025, by, top - MALL_UP / 2 + 0.014), paint("sign%x" % c2, c2), segs=24, rot=lie("x")))
            o.append(box("bannerLine", (0.0062, 0.034, 0.005), (x1 + 0.0025, by, top - MALL_UP / 2 - 0.018), paint("sign%x" % c2, c2)))
    # the entrance: a terracotta portal a little taller than the roof, glass from floor to top, sliding doors, a canopy on rods, a brass sun
    pt = top + 0.052
    py = MALL_FRONT - 0.030
    for sx in (-1, 1):
        o.append(box("portalSide", (0.026, ry0 + 0.05 - py, pt - MALL_BASE + 0.010), (sx * 0.105, (py + ry0 + 0.05) / 2, (pt + MALL_BASE - 0.010) / 2), terra, bevel=0.002))
    o.append(box("portalTop", (0.238, ry0 + 0.052 - py, 0.046), (0, (py + ry0 + 0.05) / 2, pt - 0.018), terra, bevel=0.002))
    o.append(box("portalGlass", (0.186, 0.006, pt - 0.042 - MALL_BASE), (0, py + 0.012, (pt - 0.042 + MALL_BASE) / 2), mall_glass()))
    for i in range(5):
        o.append(box("portalMullion", (0.0028, 0.010, pt - 0.042 - MALL_BASE), (-0.093 + i * 0.0465, py + 0.0105, (pt - 0.042 + MALL_BASE) / 2), steel()))
    for i in range(2 + 2 * size):
        zz = MALL_BASE + 0.078 + i * 0.044
        if zz < pt - 0.05:
            o.append(box("portalBar", (0.186, 0.0092, 0.0024), (0, py + 0.0105, zz), steel()))
    for sx in (-1, 1):
        o.append(box("slideDoor", (0.036, 0.012, 0.064), (sx * 0.0195, py + 0.008, MALL_BASE + 0.033), mat("mallDoor", 0x86A6AC, rough=0.12, grain=0.06)))
        o.append(box("slideEdge", (0.0024, 0.0136, 0.064), (sx * 0.0022, py + 0.008, MALL_BASE + 0.033), steel()))
        o.append(F.rod("canopyRod", (sx * 0.07, py - 0.036, MALL_BASE + 0.084), (sx * 0.07, py + 0.004, MALL_BASE + 0.118), 0.0013, steel(), segs=6))
    o.append(box("portalCanopy", (0.18, 0.044, 0.006), (0, py - 0.018, MALL_BASE + 0.0805), pale, bevel=0.0015))
    for k in range(2):
        o.append(box("step", (0.19 - 0.016 * k, 0.018, 0.011 * (k + 1) - 0.004), (0, py - 0.022 + 0.012 * k, 0.006 + (0.011 * (k + 1) - 0.004) / 2), F.concrete(1)))
    sun = pt - 0.017
    o.append(cyl("sun", 0.0125, 0.0125, 0.005, (0, py - 0.0015, sun), brass(), segs=28, rot=lie("y")))
    for i in range(12):
        a = i * math.tau / 12
        o.append(box("ray", (0.0026, 0.004, 0.0068), (math.cos(a) * 0.0175, py - 0.0012, sun + math.sin(a) * 0.0175), brass(), rot=Matrix.Rotation(math.pi / 2 - a, 3, "Y")))
    # the roof: a parapet with a terracotta coping, coolers, two rows of solar panels, tanks, and the glass ridge behind the entrance
    o.append(box("mallRoof", (MALL_W - 0.012, rd - 0.012, 0.003), (0, rcy, top + 0.0012), mat("roofPale", 0xCFC7B6, rough=0.95, grain=0.2, scale=70)))
    for sx in (-1, 1):
        o.append(box("parapetS", (0.009, rd - 0.018, 0.018), (sx * (MALL_W / 2 - 0.0045), rcy, top + 0.009), stone))
        o.append(box("copingS", (0.013, rd - 0.026, 0.004), (sx * (MALL_W / 2 - 0.0045), rcy, top + 0.02), terra))
    for yy in (ry0 + 0.0045, MALL_BACK - 0.0045):
        o.append(box("parapetF", (MALL_W, 0.009, 0.018), (0, yy, top + 0.009), stone))
        o.append(box("copingF", (MALL_W + 0.004, 0.013, 0.004), (0, yy, top + 0.02), terra))
    panel, frame = mat("solarCell", 0x1E3563, rough=0.16, grain=0.08, scale=90), alu()
    tilt = Matrix.Rotation(math.radians(20), 3, "X")
    for row in range(2):
        for i in range(7):
            sx = -0.55 + i * 0.062
            sy = rcy - 0.035 + row * 0.085
            o.append(box("solarFrame", (0.058, 0.056, 0.0028), (sx, sy, top + 0.0155), frame, rot=tilt))
            o.append(box("solarPanel", (0.0545, 0.0525, 0.0034), (sx, sy, top + 0.0156), panel, rot=tilt))
            for k in (-1, 0, 1):
                o.append(box("solarLine", (0.0007, 0.0525, 0.0037), (sx + k * 0.0136, sy, top + 0.0156), frame, rot=tilt))
    for i in range(5):
        ax, ay = 0.18 + (i % 3) * 0.075, rcy + 0.055 - (i // 3) * 0.075
        o.append(box("cooler", (0.050, 0.038, 0.026), (ax, ay, top + 0.0155), alu(), bevel=0.002))
        o.append(cyl("coolerFan", 0.0135, 0.0135, 0.003, (ax, ay, top + 0.0295), soot(), segs=22))
        o.append(cyl("coolerHub", 0.0045, 0.0045, 0.0042, (ax, ay, top + 0.0296), alu(), segs=12))
    for i in range(2):
        water_tank(o, 0.47 + i * 0.075, rcy + 0.05, h=top + 0.004)
    verts = [(-0.05, ry0 + 0.075, top + 0.004), (0.05, ry0 + 0.075, top + 0.004), (0.05, MALL_BACK - 0.03, top + 0.004), (-0.05, MALL_BACK - 0.03, top + 0.004),
             (0.0, ry0 + 0.075, top + 0.034), (0.0, MALL_BACK - 0.03, top + 0.034)]
    o.append(R.poly_mesh("skylight", verts, [(0, 3, 5, 4), (1, 4, 5, 2), (0, 4, 1), (3, 2, 5)], mall_glass(), outline=False))
    o.append(F.rod("ridge", verts[4], verts[5], 0.0022, steel(), segs=8))
    for i in range(6):
        yy = ry0 + 0.075 + (MALL_BACK - 0.03 - ry0 - 0.075) * i / 5
        for sx in (-1, 1):
            o.append(F.rod("skyBar", (sx * 0.0505, yy, top + 0.0045), (0, yy, top + 0.0345), 0.0013, steel(), segs=6))
    # the forecourt's things: planters by the path, cafe tables under umbrellas, lamps
    for px in (-0.092, 0.092):
        planter(o, px, -0.105, rnd, 0.032)
        planter(o, px, -0.165, rnd, 0.032)
    for i in range(3):
        tx, ty = 0.25 + i * 0.125, -0.112 - (i % 2) * 0.030
        o.append(cyl("cafeTop", 0.020, 0.020, 0.003, (tx, ty, 0.034), pale, segs=26))
        o.append(cyl("cafeLeg", 0.0022, 0.0022, 0.028, (tx, ty, 0.02), F.iron(), segs=8))
        umbrella(o, tx, ty, 0.092, 0.042, 0.015, cloth("cafe%d" % i, (0xD2691E, 0x2F7D45, 0xB0352B)[i]), cloth("cafeCream", 0xFBEBC2), name="cafe%d" % i)
        for a in (0.5, 2.6, 4.7):
            o.append(box("cafeSeat", (0.013, 0.013, 0.003), (tx + math.cos(a) * 0.031, ty + math.sin(a) * 0.031, 0.0225), F.wood(2), bevel=0.001))
            o.append(cyl("cafeSeatLeg", 0.0016, 0.0016, 0.016, (tx + math.cos(a) * 0.031, ty + math.sin(a) * 0.031, 0.014), F.iron(), segs=6))
    planter(o, 0.375, -0.184, rnd, 0.40)
    for lx in (-0.158, 0.155, 0.6):
        o.append(F.rod("lampPost", (lx, -0.187, 0.004), (lx, -0.187, 0.115), 0.0025, F.iron(), segs=8))
        o.append(ball("lampGlobe", 0.0085, (lx, -0.187, 0.121), paint("lampCream", 0xF4ECC8)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the IT firm (US-355, spec 051 §3.5)
IT_SIZES = (                                                    # 10, 20 and 40 desks: the office grows wider, then higher, then gains a second block (spec 051 §3.5)
    dict(w=0.40, floors=2, bays=5, coolers=3, cars=2, scooters=4, wing=0),
    dict(w=0.54, floors=3, bays=7, coolers=5, cars=3, scooters=6, wing=0),
    dict(w=0.54, floors=4, bays=7, coolers=6, cars=4, scooters=8, wing=3),
)
IT_BASE, IT_STOREY, IT_BACK, IT_D = 0.024, 0.100, 0.262, 0.215
IT_END, IT_TOWER = 0.062, 0.0                                   # the main block's right end, and the stair tower over the door in line with the gate
IT_WING = (0.170, 0.530)                                        # the second block, at 40 desks
IT_LANE = -0.238                                                # the one-way drive along the front, from the way in to the way out


def royal_palm(o, x, y, k=1.0, seed=1):
    """A royal palm: a smooth pale trunk, a green shaft and a crown of arching fronds, each with its leaflets."""
    rnd = random.Random(seed)
    b = R.Batch("palm%d" % seed)
    bark, shaft, rib = mat("palmBark", 0xA79C8A, rough=0.95, grain=0.25, scale=160), paint("palmShaft", 0x7FA24A), paint("palmRib", 0x7E9A3E)
    greens = [mat("palmLeaf%d" % i, h, rough=0.7, grain=0.15, scale=200) for i, h in enumerate((0x3F7A28, 0x57923A, 0x4B8A30))]
    h = 0.150 * k
    F.stick(b, bark, (x, y, 0.0), (x, y, h * 0.55), 0.0088 * k, 0.0078 * k, segs=12)
    F.stick(b, bark, (x, y, h * 0.55), (x, y, h), 0.0078 * k, 0.0062 * k, segs=12)
    F.stick(b, shaft, (x, y, h), (x, y, h + 0.026 * k), 0.0064 * k, 0.0040 * k, segs=10)
    top = h + 0.024 * k
    for i in range(13):
        a, lift = i * math.tau / 13 * 2 + rnd.uniform(-0.15, 0.15), (0.95, 0.55, 0.15)[i % 3] + rnd.uniform(-0.1, 0.1)
        ln, prev = 0.078 * k * rnd.uniform(0.9, 1.08), Vector((x, y, top))
        for j in range(1, 8):                                   # the rib rises, then hangs under its own weight
            t = j / 7
            r_, z_ = ln * t, ln * (lift * t - (0.75 + lift * 0.5) * t * t)
            q = Vector((x + math.cos(a) * r_, y + math.sin(a) * r_, top + z_))
            F.stick(b, rib, prev, q, 0.0011 * k, 0.0008 * k, segs=4)
            for side in (-1, 1):
                for u in (0.25, 0.75):
                    m_ = prev.lerp(q, u)
                    R.leaf(b, greens[(i + j) % 3], m_.x, m_.y, m_.z, 0.030 * k * (1.05 - 0.55 * abs(t - 0.45)), 0.0060 * k, a + side * 0.95, -0.35)
            prev = q
    o += b.objects()


def hedge(o, x0, y0, x1, y1, h=0.022):
    """A clipped hedge from one point to another."""
    w, d = max(0.017, abs(x1 - x0)), max(0.017, abs(y1 - y0))
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    o.append(box("hedge", (w, d, h), (cx, cy, 0.006 + h / 2), mat("hedge", 0x3A6E24, rough=1.0, grain=0.5, scale=420.0), bevel=0.005))
    rnd, b = random.Random(int((cx * 7 + cy * 13) * 1000)), R.Batch("hedgeLeaves%d" % int((cx * 7 + cy * 13) * 1000))
    ms = [mat("hedgeLeaf%d" % i, c, rough=0.9, grain=0.15) for i, c in enumerate((0x3F7A28, 0x57923A, 0x2F6420))]
    for i in range(int((w + d) * 1100)):
        R.leaf(b, ms[i % 3], cx + rnd.uniform(-w / 2, w / 2), cy + rnd.uniform(-d / 2, d / 2), 0.006 + h * rnd.uniform(0.55, 1.02), 0.008, 0.0045, rnd.uniform(0, math.tau), rnd.uniform(0.1, 1.0))
    o += b.objects()


def flower_bed(o, x, y, w, d, hexes, seed):
    """An oval bed of low flowers on dark earth, one colour a ring."""
    rnd = random.Random(seed)
    n = 40
    rim = [(x + math.cos(i * math.tau / n) * w / 2, y + math.sin(i * math.tau / n) * d / 2) for i in range(n)]
    o.append(R.poly_mesh("bedEarth", [(u, v, 0.0098) for u, v in rim] + [(u, v, 0.004) for u, v in rim],
                         [tuple(range(n))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)], mat("bedEarth", 0x5A3B22, rough=1.0, grain=0.3, scale=200), outline=False))
    b = R.Batch("bed%d" % seed)
    green = mat("bedLeaf", 0x4B8A30, rough=0.95, grain=0.2)
    ms = [paint("bloom%x" % h, h) for h in hexes]
    for i in range(int(w * d * 26000)):
        a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1))
        px, py = x + math.cos(a) * t * w * 0.47, y + math.sin(a) * t * d * 0.47
        b.sphere(green, 0.0040, Matrix.Translation((px, py, 0.012)), segs=6, rings=4)
        b.sphere(ms[min(len(ms) - 1, int((1 - t) * len(ms)))], 0.0032, Matrix.Translation((px, py, 0.0168)), segs=6, rings=4)
    o += b.objects()


def fountain(o, x, y):
    """A round stone basin with a small raised bowl; still water, so the picture never lies about running."""
    stone, water = F.concrete(0), mat("poolWater", 0x4E9DB4, rough=0.06, grain=0.05, scale=60)
    o.append(cyl("basin", 0.050, 0.050, 0.018, (x, y, 0.015), stone, segs=44))
    o.append(cyl("basinWater", 0.043, 0.043, 0.003, (x, y, 0.0235), water, segs=44))
    o.append(cyl("bowlFoot", 0.010, 0.006, 0.034, (x, y, 0.040), stone, segs=20))
    o.append(cyl("bowl", 0.008, 0.024, 0.010, (x, y, 0.060), stone, segs=32))
    o.append(cyl("bowlWater", 0.020, 0.020, 0.002, (x, y, 0.0648), water, segs=32))


def it_plot(o, rnd, stage):
    """Its two acres: a lawn from wall to wall (bare earth while it is built), a low plastered wall with a way in and a way out, a one-way drive
    between them that nothing stands on, and a paved walk along the front."""
    lx, ly = TEXTILE_LONG - 0.006, TEXTILE_SHORT - 0.006
    if stage == "building":
        o.append(box("itEarth", (2 * lx, 2 * ly, 0.005), (0, 0, 0.0025), mat("yardEarth", 0x9C7B52, rough=1.0, grain=0.2, scale=90.0)))
    else:
        o.append(box("itLawn", (2 * lx, 2 * ly, 0.005), (0, 0, 0.0025), mat("campusLawn", 0x5F8F34, rough=1.0, grain=0.35, scale=240.0)))
        o.append(box("itWalk", (1.12, 0.062, 0.0014), (0, IT_BACK - IT_D - 0.045, 0.0056), mat("paving", 0xB9AE9A, rough=0.95, grain=0.16, scale=60)))
        for i in range(1, 24):
            o.append(box("paveJoint", (0.0012, 0.062, 0.0004), (-0.56 + i * 1.12 / 24, IT_BACK - IT_D - 0.045, 0.0064), mat("paveJoint", 0x8F8574)))
    mall_wall(o, rnd, stage, lime("itWall", 0xE6DCC6), lime("itCope", 0x53656E))   # the mall's own gates: a way in on the left, a way out on the right
    tar = mat("mallDrive", 0x55524E, rough=0.95, grain=0.22, scale=150)
    for gx in MALL_GATES:                                      # each gate's ramp runs over the verge to the highway's edge
        o.append(box("itApron", (MALL_GATE_W, 0.335, 0.0066), (gx, -TEXTILE_SHORT + 0.025 - 0.1675, 0.0035), tar))
    if stage == "building":
        return
    o.append(box("itDrive", (MALL_GATES[1] - MALL_GATES[0] + MALL_GATE_W, 0.076, 0.0012), (0, IT_LANE, 0.0060), tar))
    for i, gx in enumerate(MALL_GATES):
        for ay in (-0.075, -0.20):
            painted_arrow(o, gx, -TEXTILE_SHORT + ay, math.pi / 2 if i == 0 else -math.pi / 2, 0.0078)
    for x in (-0.36, -0.16, 0.18, 0.36):
        painted_arrow(o, x, IT_LANE, 0.0, 0.0074)
    o.append(box("itDoorPath", (0.090, 0.130, 0.0010), (0, -0.128, 0.0052), mat("redPath", 0xA8583E, rough=0.95, grain=0.18, scale=120)))
    for i in range(5):                                         # a zebra crossing over the drive's end of it
        o.append(box("zebra", (0.011, 0.070, 0.0006), (-0.040 + i * 0.020, IT_LANE, 0.0069), paint("bayWhite", 0xEDE8DB)))


def it_window(o, x0, x1, y, z, h, rnd):
    """One bay of an office floor from outside: tinted glass, two desks with lit screens and someone at one of them, steel mullions."""
    w, cx = x1 - x0, (x0 + x1) / 2
    o.append(box("itGlass", (w, 0.004, h), (cx, y - 0.0005, z + h / 2), mat("itGlass", 0x3F6474, rough=0.12, grain=0.08, scale=50)))
    for k in (0, 1):
        dx = x0 + w * (0.28 + 0.44 * k)
        o.append(box("itDesk", (w * 0.36, 0.0025, 0.0028), (dx, y - 0.0028, z + h * 0.24), paint("itDeskWood", 0xC9A46A)))
        o.append(box("itScreenEdge", (0.0150, 0.0025, 0.0115), (dx, y - 0.0030, z + h * 0.24 + 0.0085), paint("itDark", 0x1F2428)))
        o.append(box("itScreen", (0.0128, 0.0025, 0.0092), (dx, y - 0.0036, z + h * 0.24 + 0.0085), paint("itScreen%d" % k, rnd.choice((0x7FD0E8, 0xA6E3B0, 0xF2D27A, 0x9DB8F0)))))
    if rnd.random() < 0.6:
        c = rnd.choice((0xC8402F, 0xE6B422, 0x2F8A57, 0xF1EBDA, 0xB04A86))
        px = x0 + w * 0.5
        o.append(box("itShirt", (0.0100, 0.0024, 0.0130), (px, y - 0.0026, z + h * 0.24 + 0.0060), paint("shop%x" % c, c), bevel=0.001))
        o.append(ball("itHead", 0.0042, (px, y - 0.0026, z + h * 0.24 + 0.0165), paint("shopSkin", 0x8A5A38), scale=(1, 0.5, 1)))
    for i in (0, 1):
        o.append(box("itMullion", (0.0022, 0.008, h), (x0 + i * w, y - 0.002, z + h / 2), alu()))


def it_tower(o, tx, front, h, top, white, indigo):
    """The stair tower: taller than the roof, glass from the door up, an indigo panel with a painted screen on both faces that show."""
    tw = 0.082
    # the stair tower: taller than the roof, glass from the door up, an indigo panel with a painted screen
    pt, py = top + 0.052, front - 0.026
    td = 0.090
    o.append(box("itTowerFoot", (tw + 0.016, td + 0.008, IT_BASE - 0.0006), (tx, py + td / 2, (IT_BASE - 0.0006) / 2), F.concrete(1), bevel=0.002))
    o.append(box("itTower", (tw, td, pt - IT_BASE), (tx, py + td / 2, (pt + IT_BASE) / 2), indigo, bevel=0.002))
    gh = h - 0.082
    if gh > 0.03:
        o.append(box("itTowerGlass", (tw - 0.026, 0.004, gh), (tx, py - 0.0008, IT_BASE + 0.090 + gh / 2), mall_glass()))
        for i in range(3):
            o.append(box("itTowerBar", (0.0024, 0.0075, gh), (tx - (tw - 0.026) / 2 + i * (tw - 0.026) / 2, py - 0.0012, IT_BASE + 0.090 + gh / 2), steel()))
        for i in range(1, int(gh / 0.034) + 1):
            o.append(box("itTowerBar", (tw - 0.026, 0.0070, 0.0022), (tx, py - 0.0012, IT_BASE + 0.090 + i * 0.034 - 0.006), steel()))
    o.append(box("itDoorGlass", (0.050, 0.006, 0.066), (tx, py - 0.0010, IT_BASE + 0.033), mat("mallDoor", 0x86A6AC, rough=0.12, grain=0.06)))
    for dx in (-0.0255, 0.0, 0.0255):
        o.append(box("itDoorEdge", (0.0026, 0.0085, 0.066), (tx + dx, py - 0.0010, IT_BASE + 0.033), steel()))
    o.append(box("itCanopy", (0.100, 0.052, 0.006), (tx, py - 0.022, IT_BASE + 0.0765), white, bevel=0.0015))
    for sx in (-1, 1):
        o.append(F.rod("itCanopyPost", (tx + sx * 0.043, py - 0.043, 0.005), (tx + sx * 0.043, py - 0.043, IT_BASE + 0.0735), 0.0024, steel(), segs=10))
    for k in range(2):
        o.append(box("itStep", (0.092 - 0.012 * k, 0.018, 0.010 * (k + 1)), (tx, py - 0.022 + 0.012 * k, 0.005 + 0.005 * (k + 1)), F.concrete(1)))
    ez = pt - 0.026                                            # the sign: a white screen with two amber angle brackets, on both faces that show
    for face in ("front", "end"):
        def on(name, across, high, off, up, m, rot=0.0, lift=0.0):
            if face == "front":
                o.append(box(name, (across, 0.004, high), (tx + off, py - 0.0015 - lift, ez + up), m, rot=Matrix.Rotation(rot, 3, "Y")))
            else:
                o.append(box(name, (0.004, across, high), (tx + tw / 2 + 0.0015 + lift, py + td / 2 + off, ez + up), m, rot=Matrix.Rotation(-rot, 3, "X")))
        on("itSign", 0.050, 0.032, 0, 0, paint("gateWhite", 0xF1EEE4))
        on("itSignFace", 0.044, 0.026, 0, 0, indigo, lift=0.0008)
        amber = paint("itAmber", 0xF0B53A)
        for s_ in (-1, 1):
            for v in (-1, 1):
                on("itBracket", 0.0105, 0.0030, s_ * 0.0125, v * 0.0034, amber, rot=s_ * v * 0.75, lift=0.0016)


def it_block(o, rnd, x0, x1, floors, bays, coolers, tx=None):
    """One office block, a band of glass on each floor with slate sunshades and terracotta fins; with tx, the stair tower over the door there."""
    w, d, cx = x1 - x0, IT_D, (x0 + x1) / 2
    cy, front, h, tw = IT_BACK - d / 2, IT_BACK - d, floors * IT_STOREY, 0.082
    o.append(box("itPlinth", (w + 0.024, d + 0.024, IT_BASE), (cx, cy, IT_BASE / 2), F.concrete(1), bevel=0.003))
    white, terra, slate, indigo = lime("itWhite", 0xEFEAE0), lime("mallTerra", 0xB4573A), paint("itSlate", 0x53656E), paint("itIndigo", 0x2C3C66)
    o.append(box("itWalls", (w, d, h), (cx, cy, IT_BASE + h / 2), white, bevel=0.002))
    inner = (x0 + 0.012, x1 - 0.012)
    bw = (inner[1] - inner[0]) / bays
    for k in range(floors):
        zz = IT_BASE + k * IT_STOREY
        for i in range(bays):
            a = inner[0] + i * bw
            if tx is not None and a + bw > tx - tw / 2 + 0.004 and a < tx + tw / 2 - 0.004:
                if a < tx - tw / 2 - 0.022:                    # the part of a bay left of the tower
                    it_window(o, a + 0.002, tx - tw / 2 - 0.002, front, zz + 0.026, 0.050, rnd)
                elif a + bw > tx + tw / 2 + 0.022:
                    it_window(o, tx + tw / 2 + 0.002, a + bw - 0.002, front, zz + 0.026, 0.050, rnd)
                continue
            it_window(o, a + 0.002, a + bw - 0.002, front, zz + 0.026, 0.050, rnd)
        o.append(box("itShade", (w + 0.012, 0.024, 0.0045), (cx, front - 0.010, zz + 0.0800), slate, bevel=0.001))
        for i in range(4):                                     # the right end looks at the camera too
            gy = front + 0.022 + (d - 0.044) * (i + 0.5) / 4
            o.append(box("itEndGlass", (0.004, (d - 0.044) / 4 - 0.006, 0.046), (x1 + 0.0005, gy, zz + 0.050), mat("itGlass", 0x3F6474, rough=0.12, grain=0.08, scale=50)))
            if (i + k) % 2 == 0:
                o.append(box("itScreenEdge", (0.0025, 0.0140, 0.0110), (x1 + 0.0028, gy, zz + 0.045), paint("itDark", 0x1F2428)))
                o.append(box("itScreen", (0.0025, 0.0118, 0.0088), (x1 + 0.0034, gy, zz + 0.045), paint("itScreen0", 0x7FD0E8)))
        o.append(box("itEndShade", (0.020, d + 0.004, 0.0045), (x1 + 0.008, cy, zz + 0.0801), slate, bevel=0.001))
        o.append(box("itBand", (w + 0.004, d + 0.004, 0.008), (cx, cy, zz + 0.0145), terra if k == 0 else white))
    for i in range(bays + 1):                                  # terracotta fins between the bays, from the first floor to the roof
        fx = inner[0] + i * bw
        if tx is not None and abs(fx - tx) < tw / 2 + 0.008:
            continue
        o.append(box("itFin", (0.0055, 0.018, h - IT_STOREY + 0.004), (fx, front - 0.008, IT_BASE + IT_STOREY + (h - IT_STOREY) / 2 + 0.002), terra, bevel=0.0008))
    top = IT_BASE + h
    if tx is not None:
        it_tower(o, tx, front, h, top, white, indigo)
    # the roof: a parapet, coolers in rows, a dish, a tank
    o.append(box("itRoof", (w - 0.012, d - 0.012, 0.003), (cx, cy, top + 0.0012), mat("roofPale", 0xCFC7B6, rough=0.95, grain=0.2, scale=70)))
    for sx in (-1, 1):
        o.append(box("itParapetS", (0.009, d - 0.018, 0.018), (cx + sx * (w / 2 - 0.0045), cy, top + 0.009), white))
        o.append(box("itCopingS", (0.013, d - 0.026, 0.004), (cx + sx * (w / 2 - 0.0045), cy, top + 0.020), slate))
    for yy in (front + 0.0045, IT_BACK - 0.0045):
        o.append(box("itParapetF", (w, 0.009, 0.018), (cx, yy, top + 0.009), white))
        o.append(box("itCopingF", (w + 0.004, 0.013, 0.004), (cx, yy, top + 0.020), slate))
    for i in range(coolers):
        ax, ay = x0 + 0.055 + (i % 3) * 0.066, IT_BACK - 0.050 - (i // 3) * 0.062
        o.append(box("cooler", (0.046, 0.036, 0.026), (ax, ay, top + 0.0155), alu(), bevel=0.002))
        o.append(cyl("coolerFan", 0.0125, 0.0125, 0.003, (ax, ay, top + 0.0295), soot(), segs=22))
        o.append(cyl("coolerHub", 0.0042, 0.0042, 0.0042, (ax, ay, top + 0.0296), alu(), segs=12))
    water_tank(o, x1 - 0.045, IT_BACK - 0.045, h=top + 0.004)
    if tx is None:
        return
    dx, dy = tx - 0.090, IT_BACK - 0.065
    o.append(F.rod("dishPole", (dx, dy, top), (dx, dy, top + 0.044), 0.0034, F.iron(), segs=10))
    o.append(cyl("dish", 0.030, 0.006, 0.010, (dx + 0.006, dy - 0.010, top + 0.054), paint("dishWhite", 0xE4E2DA), segs=30, rot=Matrix.Rotation(math.radians(58), 3, "X") @ Matrix.Rotation(math.radians(180), 3, "X")))
    o.append(F.rod("dishArm", (dx + 0.006, dy - 0.012, top + 0.054), (dx + 0.010, dy - 0.040, top + 0.072), 0.0014, F.iron(), segs=6))


def it_rising(o, rnd, x0, x1, floors):
    """A block while it is built: columns and slabs up to one floor short, brick going up behind, scaffolding in front."""
    w, cx, front, cy = x1 - x0, (x0 + x1) / 2, IT_BACK - IT_D, IT_BACK - IT_D / 2
    post, slab, up = F.concrete(1), F.concrete(0), max(1, floors - 1)
    o.append(box("itPlinth", (w + 0.024, IT_D + 0.024, IT_BASE), (cx, cy, IT_BASE / 2), F.concrete(1), bevel=0.003))
    b = R.Batch("itRising%d" % int(x0 * 1000))
    for k in range(up):
        zz = IT_BASE + k * IT_STOREY
        for i in range(5):
            for y in (front + 0.012, IT_BACK - 0.012):
                o.append(box("frameColumn", (0.016, 0.016, IT_STOREY - 0.010), (x0 + 0.012 + i * (w - 0.024) / 4, y, zz + (IT_STOREY - 0.010) / 2), post))
        o.append(box("frameSlab", (w, IT_D, 0.010), (cx, cy, zz + IT_STOREY - 0.0055), slab, bevel=0.0012))
        high = 0.080 if k < up - 1 else 0.045
        F.brick_wall(b, rnd, x0 + 0.012, IT_BACK - 0.02, x1 - 0.012, IT_BACK - 0.02, zz, zz + high, thick=0.013, ragged=True)
        F.brick_wall(b, rnd, x1 - 0.014, front + 0.03, x1 - 0.014, IT_BACK - 0.03, zz, zz + high * 0.8, thick=0.013, ragged=True)
        F.brick_wall(b, rnd, x0 + 0.02, front + 0.012, cx - 0.02, front + 0.012, zz, zz + high * 0.6, thick=0.013, ragged=True)
    top = IT_BASE + up * IT_STOREY
    F.scaffold(b, rnd, (cx + 0.02, x1 + 0.02), (front - 0.032, front - 0.008), top + 0.02, tuple(0.09 + 0.09 * i for i in range(up)))
    o += b.objects()
    for i in range(10):                                        # iron rods standing out of the columns still to rise
        px = x0 + 0.012 + (i // 2) * (w - 0.024) / 4 + (0.004 if i % 2 else -0.004)
        o.append(F.rod("starter", (px, front + 0.012, top - 0.004), (px, front + 0.012, top + 0.026), 0.0012, F.rusty(), segs=5))


def model_it_office(size, stage):
    """The IT firm on its own two acres by the highway: a white office of 2, 3 or 4 floors with lit screens behind its glass and an indigo stair tower over the
    door, and at 40 desks a second block joined by a glass bridge; parking on the left, a garden with neems and tea tables on the right, a low wall with a way in and a way out, and a clear drive between them."""
    z = IT_SIZES[size]
    rnd = random.Random(3550 + size)
    o = []
    front = IT_BACK - IT_D
    it_plot(o, rnd, stage)
    if stage == "building":
        it_rising(o, rnd, IT_END - z["w"], IT_END, z["floors"])
        if z["wing"]:
            it_rising(o, rnd, IT_WING[0], IT_WING[1], z["wing"])
        b = R.Batch("itLitter")
        F.building_litter(b, rnd, -0.42, -0.30, -0.14)
        for k in range(3):
            F.brick_stack(b, rnd, -0.20 + k * 0.05, -0.17, columns=3, rows=3)
        o += b.objects()
        rebar_bundle(o, 0.36, -0.20, 0.006, n=9, length=0.20)
        mixer(o, 0.18, -0.13)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    it_block(o, rnd, IT_END - z["w"], IT_END, z["floors"], z["bays"], z["coolers"], tx=IT_TOWER)
    if z["wing"]:
        it_block(o, rnd, IT_WING[0], IT_WING[1], z["wing"], 5, 4)
        bz, by = IT_BASE + IT_STOREY, IT_BACK - 0.095            # the glass bridge between the two first floors
        n = IT_WING[0] - IT_END
        mx = (IT_WING[0] + IT_END) / 2
        o.append(box("itBridgeFloor", (n + 0.004, 0.056, 0.008), (mx, by, bz + 0.004), F.concrete(0)))
        o.append(box("itBridgeGlass", (n, 0.050, 0.052), (mx, by, bz + 0.034), mall_glass()))
        o.append(box("itBridgeRoof", (n + 0.002, 0.060, 0.006), (mx, by, bz + 0.063), paint("itSlate", 0x53656E)))
        for i in range(1, 4):
            o.append(box("itBridgeBar", (0.0024, 0.053, 0.052), (IT_END + n * i / 4, by, bz + 0.034), steel()))
    # the left: a small car park opening on the drive, scooters under a tin shade beside the door
    tar = mat("mallDrive", 0x55524E, rough=0.95, grain=0.22, scale=150)
    white = paint("bayWhite", 0xEDE8DB)
    o.append(box("itPark", (0.312, 0.116, 0.0010), (-0.324, -0.143, 0.0058), tar))
    for i in range(5):
        o.append(box("bayLine", (0.0028, 0.100, 0.0006), (-0.476 + i * 0.076, -0.138, 0.0067), white))
    for i, c in enumerate((0xE9E5DA, 0xB0352B, 0x2F5D8C, 0xD9A02E)[:z["cars"]]):
        small_car(o, -0.438 + i * 0.076, -0.136, c, turn=math.pi / 2 if i % 2 else -math.pi / 2)
    sx0, sy0 = -0.110, -0.128
    o.append(box("itStand", (0.104, 0.112, 0.0012), (sx0, sy0, 0.0060), tar))
    for dx in (-0.046, 0.046):
        for dy in (-0.048, 0.048):
            o.append(F.rod("shadePost", (sx0 + dx, sy0 + dy, 0.005), (sx0 + dx, sy0 + dy, 0.058), 0.0024, F.iron(), segs=8))
    o.append(F.tin_sheet("scooterShade", 0.108, 0.120, 0.061, F.tin(), tilt=math.radians(5), ribs=9, amp=0.0028, cx=sx0, cy=sy0))
    cols = (0xB0352B, 0x2F8A57, 0xE6B422, 0x3565A8, 0xE9E5DA, 0x5A3E7A, 0xD97A2B, 0x2A2C2E)
    for i in range(z["scooters"]):
        scooter(o, sx0 - 0.030 + (i % 4) * 0.020, sy0 - 0.024 + (i // 4) * 0.050, cols[i])
    # hedges along the wall between and beside the gates, never across one; palms on the lawns
    lx, ly = TEXTILE_LONG - 0.026, TEXTILE_SHORT - 0.022
    clear = MALL_GATE_W / 2 + 0.030
    hedge(o, MALL_GATES[0] + clear, -ly, MALL_GATES[1] - clear, -ly, h=0.018)
    hedge(o, lx, -0.170, lx, 0.215)
    hedge(o, -lx, -0.170, -lx, 0.215)
    for n, (px, py) in enumerate(((-0.545, -0.110), (0.170, -0.182), (0.425, -0.182))):
        royal_palm(o, px, py, k=0.82 + 0.05 * (n % 3), seed=60 + n)
    # the right: a garden with a fountain, a ring path, tea tables and flower beds
    gx, gy = 0.270, -0.112
    walk = mat("paving", 0xB9AE9A, rough=0.95, grain=0.16, scale=60)
    o.append(cyl("ringPath", 0.076, 0.076, 0.0016, (gx, gy, 0.0057), walk, segs=48))
    fountain(o, gx, gy)
    V = sys.modules["real_village"]
    flower_bed(o, 0.120, -0.108, 0.085, 0.036, (0xE8932A, 0xC8402F), 1)
    flower_bed(o, 0.480, -0.070, 0.085, 0.036, (0xB04A86, 0xF1EBDA), 3)
    pale = lime("mallPale", 0xF0E6CF)
    for i in range(2):
        tx, ty = 0.395 + i * 0.078, -0.100 - i * 0.034
        o.append(cyl("cafeTop", 0.018, 0.018, 0.003, (tx, ty, 0.036), pale, segs=26))
        o.append(cyl("cafeLeg", 0.0022, 0.0022, 0.026, (tx, ty, 0.023), F.iron(), segs=8))
        umbrella(o, tx, ty, 0.094, 0.040, 0.015, cloth("cafe%d" % i, (0xD2691E, 0x2F7D45)[i]), cloth("cafeCream", 0xFBEBC2), name="cafe%d" % i)
        for a in (0.5, 2.6, 4.7):
            o.append(box("cafeSeat", (0.013, 0.013, 0.003), (tx + math.cos(a) * 0.029, ty + math.sin(a) * 0.029, 0.0245), F.wood(2), bevel=0.001))
            o.append(cyl("cafeSeatLeg", 0.0016, 0.0016, 0.014, (tx + math.cos(a) * 0.029, ty + math.sin(a) * 0.029, 0.017), F.iron(), segs=6))
    V.shade_tree(o, -0.585, 0.090, k=1.05, seed=3551)
    V.shade_tree(o, 0.590, -0.020, k=0.85, seed=3552)
    if z["w"] < 0.5:
        V.shade_tree(o, -0.430, 0.150, k=1.0, seed=3555)
    if not z["wing"]:                                          # the room the second block will take: a grove
        for i, (px, py, k) in enumerate(((0.210, 0.170, 0.95), (0.370, 0.110, 1.05), (0.540, 0.165, 1.0))):
            V.shade_tree(o, px, py, k=k, seed=3560 + i)
        flower_bed(o, 0.200, 0.050, 0.110, 0.036, (0xC8402F, 0xE6B422), 5)
    for lx in (-0.180, 0.335):                                 # lamps on the lawns, off the drive
        o.append(F.rod("lampPost", (lx, -0.190, 0.004), (lx, -0.190, 0.115), 0.0025, F.iron(), segs=8))
        o.append(ball("lampGlobe", 0.0085, (lx, -0.190, 0.121), paint("lampCream", 0xF4ECC8)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the export house (US-356, spec 052 §3.1)
EXPORT_HALL = (-0.500, 0.215)                                   # the goods hall, west to east; its office stands on the right
EXPORT_OFFICE = (0.255, 0.560)
EXPORT_FRONT, EXPORT_BACK, EXPORT_H = 0.045, 0.262, 0.150
EXPORT_DOCKS = (-0.415, -0.265, -0.115, 0.035)                  # one door for each kind of goods


def goods_lorry(o, x, y, hexv, turn=-math.pi / 2):
    """A closed goods lorry: a painted cab, a cream box body with a stripe, six wheels. Its nose points along x turned by `turn`."""
    n0 = len(o)
    cab, dark = mat("lorry%x" % hexv, hexv, rough=0.35, grain=0.05), mat("carGlass", 0x26343D, rough=0.1, metal=0.3)
    cream, frame = paint("lorryBox", 0xEDE6D3), F.iron()
    o.append(box("lorryFrame", (0.172, 0.040, 0.009), (0, 0, 0.0185), frame))
    o.append(box("lorryBox", (0.116, 0.060, 0.062), (-0.028, 0, 0.0545), cream, bevel=0.0018))
    o.append(box("lorryStripe", (0.1164, 0.0606, 0.011), (-0.028, 0, 0.0455), cab))
    for k in range(5):
        o.append(box("lorryRib", (0.0014, 0.0610, 0.060), (-0.076 + k * 0.024, 0, 0.0545), paint("lorryRib", 0xD5CBB2)))
    o.append(box("lorryCab", (0.044, 0.056, 0.048), (0.060, 0, 0.0445), cab, bevel=0.006))
    o.append(box("lorryScreen", (0.004, 0.047, 0.019), (0.0813, 0, 0.0545), dark))
    o.append(box("lorryBumper", (0.006, 0.056, 0.008), (0.0835, 0, 0.0235), steel()))
    for sy in (-1, 1):
        o.append(box("lorryWindow", (0.021, 0.0015, 0.016), (0.064, sy * 0.0282, 0.0555), dark))
        o.append(ball("lorryLamp", 0.0048, (0.0835, sy * 0.021, 0.0335), paint("lampCream", 0xF4ECC8), scale=(0.6, 1.1, 0.8)))
        for dx in (-0.066, -0.040, 0.058):
            o.append(cyl("lorryTyre", 0.0150, 0.0150, 0.0115, (dx, sy * 0.0255, 0.0150), rubber(), segs=22, rot=lie("y")))
            o.append(cyl("lorryHub", 0.0075, 0.0075, 0.0125, (dx, sy * 0.0255, 0.0150), steel(), segs=14, rot=lie("y")))
    m = Matrix.Translation((x, y, 0.006)) @ Matrix.Rotation(turn, 4, "Z")
    for p in o[n0:]:
        p.matrix_world = m @ p.matrix_world


def cloth_bolts(o, x, y, z, rnd):
    """Bolts of cloth on a pallet, in bright colours."""
    o.append(box("palletBoards", (0.062, 0.046, 0.006), (x, y, z + 0.003), F.wood(2)))
    cols = (0xB0352B, 0x2F6B8F, 0xE0A92F, 0x2F7D45, 0x8A3A6B, 0xD9702E)
    for k in range(3):
        for i in range(5 - k):
            c = cols[(i + k * 2) % 6]
            o.append(cyl("bolt", 0.0058, 0.0058, 0.040, (x + (i - (4 - k) / 2) * 0.0118, y, z + 0.0120 + k * 0.0102), cloth("bolt%x" % c, c), segs=16, rot=lie("y")))


def model_export_house(stage):
    """The export house on two acres by the highway: a long goods hall under a blue-grey roof with four dock doors, a lorry backed up to two of them and goods waiting on
    the dock, an office with a globe on its sign, and round them lawns, trees and hedges inside a low wall. A way in and a way out, and a one-way drive nothing stands on."""
    rnd = random.Random(3560)
    o = []
    lx, ly = TEXTILE_LONG - 0.006, TEXTILE_SHORT - 0.006
    sand, brown = lime("exportWall", 0xE8D3A6), lime("exportCope", 0x7A4A2E)
    lane = IT_LANE
    d, cy = EXPORT_BACK - EXPORT_FRONT, (EXPORT_BACK + EXPORT_FRONT) / 2
    hx0, hx1 = EXPORT_HALL
    hw, hcx = hx1 - hx0, (hx0 + hx1) / 2
    if stage == "building":
        o.append(box("exportEarth", (2 * lx, 2 * ly, 0.005), (0, 0, 0.0025), mat("yardEarth", 0x9C7B52, rough=1.0, grain=0.2, scale=90.0)))
    else:
        o.append(box("exportLawn", (2 * lx, 2 * ly, 0.005), (0, 0, 0.0025), mat("campusLawn", 0x5F8F34, rough=1.0, grain=0.35, scale=240.0)))
    mall_wall(o, rnd, stage, sand, brown)
    tar = mat("mallDrive", 0x55524E, rough=0.95, grain=0.22, scale=150)
    for gx in MALL_GATES:
        o.append(box("exportApron", (MALL_GATE_W, 0.335, 0.0066), (gx, -TEXTILE_SHORT + 0.025 - 0.1675, 0.0035), tar))
    base = 0.034                                               # the dock's height: a lorry's floor
    o.append(box("exportPlinth", (hw + 0.03, d + 0.050, base), (hcx, cy - 0.020, base / 2), F.concrete(1), bevel=0.003))
    ox0, ox1 = EXPORT_OFFICE
    ow, ocx, od = ox1 - ox0, (ox0 + ox1) / 2, 0.165
    ocy = EXPORT_BACK - od / 2
    if stage == "building":
        post = F.concrete(1)
        for i in range(7):                                     # the hall's portal frames, its back wall going up
            x = hx0 + 0.012 + i * (hw - 0.024) / 6
            for y in (EXPORT_FRONT + 0.010, EXPORT_BACK - 0.010):
                o.append(box("exportPost", (0.013, 0.013, EXPORT_H), (x, y, base + EXPORT_H / 2), post))
            if i < 5:
                o.append(F.rod("exportRafter", (x, EXPORT_FRONT + 0.010, base + EXPORT_H), (x, cy, base + EXPORT_H + 0.038), 0.0042, F.rusty(), segs=6))
                o.append(F.rod("exportRafter", (x, cy, base + EXPORT_H + 0.038), (x, EXPORT_BACK - 0.010, base + EXPORT_H), 0.0042, F.rusty(), segs=6))
        b = R.Batch("exportRising")
        F.brick_wall(b, rnd, hx0 + 0.012, EXPORT_BACK - 0.012, hx1 - 0.012, EXPORT_BACK - 0.012, base, base + 0.085, thick=0.013, ragged=True)
        F.brick_wall(b, rnd, hx1 - 0.012, EXPORT_FRONT + 0.02, hx1 - 0.012, EXPORT_BACK - 0.02, base, base + 0.065, thick=0.013, ragged=True)
        for x0, y0, x1, y1 in ((ox0, ocy - od / 2, ox1, ocy - od / 2), (ox1, ocy - od / 2, ox1, ocy + od / 2), (ox0, ocy + od / 2, ox1, ocy + od / 2), (ox0, ocy - od / 2, ox0, ocy + od / 2)):
            F.brick_wall(b, rnd, x0, y0, x1, y1, 0.0, 0.075, thick=0.013, ragged=True)
        F.scaffold(b, rnd, (ox0 - 0.02, ox1 + 0.02), (ocy - od / 2 - 0.03, ocy - od / 2 - 0.006), 0.17, (0.10,))
        F.building_litter(b, rnd, -0.30, -0.18, -0.12)
        for k in range(3):
            F.brick_stack(b, rnd, 0.22 + k * 0.05, -0.12, columns=3, rows=3)
        o += b.objects()
        rebar_bundle(o, -0.02, -0.13, 0.006, n=9, length=0.20)
        mixer(o, 0.44, -0.11)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)

    # the drive and the lorries' yard before the docks
    o.append(box("exportDrive", (MALL_GATES[1] - MALL_GATES[0] + MALL_GATE_W, 0.076, 0.0012), (0, lane, 0.0060), tar))
    o.append(box("exportYard", (0.640, 0.200, 0.0010), (-0.190, -0.104, 0.0058), mat("exportYard", 0x8E8A80, rough=0.95, grain=0.2, scale=110)))
    for i, gx in enumerate(MALL_GATES):
        for ay in (-0.075, -0.20):
            painted_arrow(o, gx, -TEXTILE_SHORT + ay, math.pi / 2 if i == 0 else -math.pi / 2, 0.0078)
    for x in (-0.38, -0.13, 0.12, 0.36):
        painted_arrow(o, x, lane, 0.0, 0.0074)
    white, green = paint("bayWhite", 0xEDE8DB), paint("exportDoor", 0x2F6B5A)
    # the goods hall: lime-washed walls on a brick-red dado, four doors, a canopy over the dock, a shallow gable of blue-grey sheets
    wall = lime("exportHall", 0xEBDDBB)
    o.append(box("exportWalls", (hw, d, EXPORT_H), (hcx, cy, base + EXPORT_H / 2), wall, bevel=0.002))
    o.append(box("exportDado", (hw + 0.004, d + 0.004, 0.018), (hcx, cy, base + 0.009), lime("exportRed", 0x9A4A30)))
    for k, x in enumerate(EXPORT_DOCKS):
        o.append(box("dockFrame", (0.098, 0.008, 0.100), (x, EXPORT_FRONT - 0.002, base + 0.050), F.concrete(0)))
        shut = k == 3
        o.append(box("dockInside", (0.086, 0.0095, 0.092), (x, EXPORT_FRONT - 0.002, base + 0.046), soot()))
        roll = 0.090 if shut else 0.026                        # three doors rolled up, the fourth down
        o.append(box("dockDoor", (0.086, 0.0110, roll), (x, EXPORT_FRONT - 0.002, base + 0.092 - roll / 2), green))
        for j in range(int(roll / 0.009)):
            o.append(box("dockSlat", (0.086, 0.0122, 0.0014), (x, EXPORT_FRONT - 0.002, base + 0.088 - j * 0.009), paint("exportDoorDeep", 0x25574A)))
        for sx in (-1, 1):                                     # rubber buffers on the dock's edge
            o.append(box("dockBuffer", (0.010, 0.008, 0.016), (x + sx * 0.034, EXPORT_FRONT - 0.048, base - 0.010), rubber()))
        if not shut:                                           # what waits inside, just behind the opening
            for j in range(7):                                 # two rows of cartons, the upper one shorter
                up = j // 4
                o.append(box("dockGoods", (0.0185, 0.0126, 0.0165), (x - 0.030 + (j % 4) * 0.0200 + up * 0.0100, EXPORT_FRONT - 0.0015, base + 0.0088 + up * 0.0175), paint("goodsCarton", 0xB08A54), bevel=0.001))
    o.append(box("dockCanopy", (hw + 0.010, 0.062, 0.006), (hcx, EXPORT_FRONT - 0.032, base + 0.112), F.concrete(0), bevel=0.0015))
    for i in range(5):
        x = hx0 + 0.010 + i * (hw - 0.020) / 4
        o.append(F.rod("canopyTie", (x, EXPORT_FRONT - 0.058, base + 0.115), (x, EXPORT_FRONT - 0.001, base + 0.140), 0.0015, steel(), segs=6))
    sheet_m = mat("exportRoof", 0x6E8794, rough=0.55, grain=0.16, scale=120, metal=0.35)
    tilt, half = math.radians(17), d / 2 + 0.018
    for s_ in (-1, 1):
        rot = Matrix.Rotation(-s_ * tilt, 3, "X")
        ln = half / math.cos(tilt)
        mid = (hcx, cy + s_ * half / 2, base + EXPORT_H + half * math.tan(tilt) / 2 + 0.002)
        o.append(box("exportRoof", (hw + 0.028, ln, 0.0045), mid, sheet_m, rot=rot))
        for i in range(32):
            x = hx0 - 0.008 + i * (hw + 0.016) / 31
            o.append(box("roofRib", (0.0040, ln, 0.0072), (x, mid[1], mid[2]), sheet_m, rot=rot))
    top = base + EXPORT_H + half * math.tan(tilt)
    o.append(box("roofRidge", (hw + 0.032, 0.016, 0.006), (hcx, cy, top + 0.004), mat("exportRidge", 0x586E7A, rough=0.55, grain=0.12, metal=0.35)))
    for sx, x in ((-1, hx0 + 0.0005), (1, hx1 - 0.0005)):       # the gable ends
        o.append(R.poly_mesh("exportGable", [(x, EXPORT_FRONT, base + EXPORT_H - 0.002), (x, EXPORT_BACK, base + EXPORT_H - 0.002), (x, cy, base + EXPORT_H + d / 2 * math.tan(tilt))], [(0, 1, 2)], wall, outline=False))
    for i in range(4):                                         # ventilators along the ridge
        x = hx0 + 0.10 + i * (hw - 0.20) / 3
        o.append(cyl("vent", 0.0105, 0.0105, 0.012, (x, cy, top + 0.012), alu(), segs=20))
        o.append(ball("ventCap", 0.0125, (x, cy, top + 0.020), alu(), scale=(1, 1, 0.55)))
    # goods on the dock: bolts of cloth, sacks of rice, tins of oil in cartons
    cloth_bolts(o, -0.190, EXPORT_FRONT - 0.026, base, rnd)
    for i in range(6):
        o.append(box("riceSack", (0.031, 0.022, 0.020), (0.092 + (i % 3) * 0.033, EXPORT_FRONT - 0.026, base + 0.010 + (i // 3) * 0.0205), jute(0xD0B988), bevel=0.007))
    # two lorries loading, backed up to the dock; their noses stay clear of the drive
    goods_lorry(o, EXPORT_DOCKS[0], -0.096, 0xC2542E)
    goods_lorry(o, EXPORT_DOCKS[2], -0.096, 0x2F6B8F)
    for x in (-0.490, -0.340, -0.190, -0.040, 0.110):
        o.append(box("bayLine", (0.0030, 0.170, 0.0006), (x, -0.104, 0.0067), white))
    # the office: two floors, a terrace, a globe on its sign
    oh = 0.200
    o.append(box("officePlinth", (ow + 0.02, od + 0.02, 0.022), (ocx, ocy, 0.011), F.concrete(1), bevel=0.003))
    o.append(box("officeWalls", (ow, od, oh), (ocx, ocy, 0.022 + oh / 2), wall, bevel=0.002))
    fy = ocy - od / 2
    red = lime("exportRed", 0x9A4A30)
    o.append(box("officeDado", (ow + 0.004, od + 0.004, 0.018), (ocx, ocy, 0.031), red))
    o.append(box("officeBand", (ow + 0.012, od + 0.012, 0.007), (ocx, ocy, 0.022 + oh * 0.5), red, bevel=0.001))
    glass_m = mat("itGlass", 0x3F6474, rough=0.12, grain=0.08, scale=50)
    for f in range(2):
        z = 0.022 + 0.056 + f * 0.098
        for i in range(5):
            x = ox0 + 0.036 + i * (ow - 0.072) / 4
            if f == 0 and i == 2:
                continue
            o.append(box("officeSill", (0.040, 0.010, 0.050), (x, fy - 0.001, z), F.concrete(0)))
            o.append(box("officeGlass", (0.033, 0.0125, 0.042), (x, fy - 0.001, z), glass_m))
            o.append(box("officeBar", (0.0022, 0.0140, 0.042), (x, fy - 0.001, z), white))
        for i in range(3):
            y = ocy - od / 2 + 0.034 + i * (od - 0.068) / 2
            o.append(box("officeSillE", (0.010, 0.036, 0.050), (ox1 + 0.001, y, z), F.concrete(0)))
            o.append(box("officeGlassE", (0.0125, 0.029, 0.042), (ox1 + 0.001, y, z), glass_m))
    o += F.plank_door("officeDoor", ocx, fy + 0.001, 0.022, 0.044, 0.074, 0x2F6B5A)
    o.append(box("officePorch", (0.092, 0.048, 0.006), (ocx, fy - 0.022, 0.112), F.concrete(0), bevel=0.0015))
    for sx in (-1, 1):
        o.append(cyl("porchPillar", 0.0050, 0.0044, 0.104, (ocx + sx * 0.040, fy - 0.040, 0.057), wall, segs=16))
    ot = 0.022 + oh
    o.append(box("officeRoof", (ow - 0.010, od - 0.010, 0.003), (ocx, ocy, ot + 0.0012), mat("roofPale", 0xCFC7B6, rough=0.95, grain=0.2, scale=70)))
    for sx in (-1, 1):
        o.append(box("officeLipS", (0.010, od - 0.019, 0.018), (ocx + sx * (ow / 2 - 0.005), ocy, ot + 0.009), wall))
    for yy in (fy + 0.005, EXPORT_BACK - 0.005):
        o.append(box("officeLipF", (ow, 0.010, 0.019), (ocx, yy, ot + 0.0095), wall))
        o.append(box("officeCope", (ow + 0.005, 0.014, 0.004), (ocx, yy, ot + 0.021), red))
    water_tank(o, ox1 - 0.048, EXPORT_BACK - 0.048, h=ot + 0.004)
    sz, sy_ = ot + 0.050, fy + 0.002                           # the sign over the door: a globe with two lines round it
    o.append(box("exportSign", (0.150, 0.009, 0.058), (ocx, sy_, sz), paint("exportSign", 0x2B4F6B), bevel=0.0015))
    o.append(box("exportSignEdge", (0.158, 0.0070, 0.066), (ocx, sy_ + 0.001, sz), F.wood(1)))
    o.append(cyl("globe", 0.0215, 0.0215, 0.011, (ocx - 0.040, sy_ - 0.001, sz), paint("globeSea", 0x6FB3D6), segs=36, rot=lie("y")))
    for dx, dz, r in ((-0.007, 0.006, 0.0085), (0.007, -0.004, 0.0075), (-0.004, -0.011, 0.0050)):
        o.append(cyl("globeLand", r, r, 0.0122, (ocx - 0.040 + dx, sy_ - 0.001, sz + dz), paint("globeLand", 0x5E9A3E), segs=20, rot=lie("y")))
    gold = paint("exportGold", 0xF0B53A)
    o.append(box("signArrow", (0.052, 0.0112, 0.0080), (ocx + 0.022, sy_, sz), gold))
    for s_ in (-1, 1):
        o.append(box("signArrowHead", (0.024, 0.0114 + 0.0004 * s_, 0.0080), (ocx + 0.043, sy_, sz + s_ * 0.0070), gold, rot=Matrix.Rotation(s_ * 0.72, 3, "Y")))
    # greenery: hedges along the wall and never across a gate, trees at the ends, palms and beds before the office
    ex, ey = TEXTILE_LONG - 0.026, TEXTILE_SHORT - 0.022
    clear = MALL_GATE_W / 2 + 0.030
    hedge(o, MALL_GATES[0] + clear, -ey, MALL_GATES[1] - clear, -ey, h=0.018)
    hedge(o, ex, -0.170, ex, 0.215)
    hedge(o, -ex, -0.170, -ex, 0.215)
    V = sys.modules["real_village"]
    V.shade_tree(o, -0.585, 0.120, k=1.05, seed=3561)
    V.shade_tree(o, -0.590, -0.060, k=0.90, seed=3562)
    royal_palm(o, 0.285, -0.110, k=0.86, seed=71)
    royal_palm(o, 0.520, -0.125, k=0.84, seed=72)
    walk = mat("paving", 0xB9AE9A, rough=0.95, grain=0.16, scale=60)
    o.append(box("officeWalk", (0.060, 0.240, 0.0012), (ocx, -0.080, 0.0056), walk))
    flower_bed(o, 0.330, 0.010, 0.095, 0.040, (0xE8932A, 0xC8402F), 11)
    flower_bed(o, 0.490, 0.010, 0.095, 0.040, (0xB04A86, 0xF1EBDA), 12)
    for x in (0.355, 0.465):
        o.append(cyl("pot", 0.012, 0.015, 0.024, (x, fy - 0.030, 0.034), paint("potClay", 0xA4552F), segs=14))
        o.append(cyl("leaves", 0.019, 0.007, 0.030, (x, fy - 0.030, 0.060), paint("potLeaf", 0x3F7D2A), segs=9))
    for x in (0.185, 0.560):
        o.append(F.rod("lampPost", (x, -0.186, 0.004), (x, -0.186, 0.115), 0.0025, F.iron(), segs=8))
        o.append(ball("lampGlobe", 0.0085, (x, -0.186, 0.121), paint("lampCream", 0xF4ECC8)))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


# ---------------------------------------------------------------- the construction firm's yard (US-305, spec 038 §12)

# By size (small, medium, large): the site office, an open store shed, bricks stacks, cement bag stacks, sand heaps, a steel rack, a water tank, a hoist, mixers.
YARD_SIZES = (
    dict(office=(0.17, 0.12, 0.12), shed=False, brick=2, cement=2, heaps=2, steel=False, tank=False, hoist=False, mixers=1),
    dict(office=(0.20, 0.13, 0.13), shed=True, brick=3, cement=3, heaps=3, steel=True, tank=True, hoist=False, mixers=1),
    dict(office=(0.22, 0.14, 0.14), shed=True, brick=4, cement=4, heaps=4, steel=True, tank=True, hoist=True, mixers=2),
)
YARD_CY = 0.09


def timber_stack(o, x, y, layers=4, per=3):
    """Planks stacked in layers, each laid across the one below."""
    for k in range(layers):
        for j in range(per):
            if k % 2 == 0:
                o.append(box("plank", (0.085, 0.0125, 0.0065), (x, y + (j - (per - 1) / 2) * 0.0135, 0.004 + k * 0.0068), F.wood(2 if (j + k) % 2 else 0), bevel=0.0005))
            else:
                o.append(box("plank", (0.0125, 0.085, 0.0065), (x + (j - (per - 1) / 2) * 0.0135, y, 0.004 + k * 0.0068), F.wood(0 if (j + k) % 2 else 2), bevel=0.0005))


def rebar_bundle(o, x, y, z, n=7, length=0.11):
    """Steel bars lying side by side in two layers."""
    iron = mat("rebar", 0x6E4A36, rough=0.7, grain=0.3, scale=160, metal=0.5)
    for i in range(n):
        for layer in range(2 if i < n - 2 else 1):
            o.append(cyl("bar", 0.0016, 0.0016, length, (x, y + (i - n / 2) * 0.0036 + layer * 0.0018, z + layer * 0.0032), iron, segs=8, rot=lie("x")))


def mixer(o, x, y):
    """A concrete mixer: an orange drum tilted on a frame with two wheels."""
    orange = paint("mixerOrange", 0xD2661F)
    o.append(box("mixerFrame", (0.05, 0.03, 0.008), (x, y, 0.016), F.iron(), bevel=0.001))
    o.append(cyl("mixerDrum", 0.0165, 0.0165, 0.03, (x, y, 0.036), orange, segs=22, rot=Matrix.Rotation(math.radians(28), 3, "X")))
    o.append(cyl("mixerMouth", 0.0105, 0.016, 0.01, (x, y - 0.014, 0.0455), orange, segs=22, rot=Matrix.Rotation(math.radians(28), 3, "X")))
    for sx in (-1, 1):
        o.append(cyl("mixerWheel", 0.011, 0.011, 0.004, (x + sx * 0.0285, y, 0.011), rubber(), segs=16, rot=lie("x")))
    o.append(F.rod("mixerHandle", (x - 0.022, y + 0.013, 0.02), (x - 0.022, y + 0.035, 0.03), 0.0015, F.iron(), segs=6))


def barrow(o, x, y, angle=0.0):
    """A wheelbarrow: a steel tray, one wheel, two wooden handles."""
    tray = paint("barrowTray", 0x2E6B8F)
    o.append(box("barrowTray", (0.032, 0.05, 0.012), (x, y, 0.02), tray, bevel=0.002, rot=Matrix.Rotation(angle, 3, "Z")))
    o.append(cyl("barrowWheel", 0.011, 0.011, 0.004, (x, y - 0.03, 0.011), rubber(), segs=14, rot=lie("x")))
    for sx in (-1, 1):
        o.append(F.rod("barrowHandle", (x + sx * 0.012, y + 0.02, 0.022), (x + sx * 0.012, y + 0.055, 0.032), 0.0016, F.wood(1), segs=6))


def site_office(o, rnd, w, d, h, cy):
    """A one-room site office: lime-washed walls on a plinth, a door, a barred window, a tin roof sloping back."""
    wall = lime("siteLime", 0xD7C9A8)
    o.append(box("officeWalls", (w, d, h), (-0.1, cy, 0.035 + h / 2), wall))
    o.append(box("officeDoor", (0.03, 0.006, h * 0.72), (-0.1 + w * 0.2, cy - d / 2 - 0.0005, 0.035 + h * 0.36), F.wood(1)))
    o.append(box("officeWinDark", (0.04, 0.006, 0.036), (-0.1 - w * 0.22, cy - d / 2 - 0.0005, 0.035 + h * 0.58), soot()))
    for k in (-1, 0, 1):
        o.append(F.rod("officeBar", (-0.1 - w * 0.22 + k * 0.011, cy - d / 2 - 0.004, 0.035 + h * 0.58 - 0.018), (-0.1 - w * 0.22 + k * 0.011, cy - d / 2 - 0.004, 0.035 + h * 0.58 + 0.018), 0.0013, F.iron(), segs=6))
    tilt, z = math.radians(10), 0.035 + h + 0.012
    o.append(F.tin_sheet("officeRoof", w + 0.03, d + 0.05, z, F.tin(), tilt=tilt, ribs=12, cx=-0.1, cy=cy - 0.008))


def storage_shed(o, x, cy, w=0.18, d=0.11, h=0.10):
    """An open store shed: four posts and a tin roof, cement bags and a rack inside."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(F.rod("shedPost", (x + sx * w / 2, cy + sy * d / 2, 0.035), (x + sx * w / 2, cy + sy * d / 2, 0.035 + h), 0.0045, F.wood(1), segs=8))
    o.append(F.tin_sheet("shedRoof", w + 0.03, d + 0.03, 0.035 + h + 0.01, F.tin(), tilt=math.radians(6), ribs=12, cx=x, cy=cy))
    o.append(box("shedFloor", (w - 0.01, d - 0.01, 0.005), (x, cy, 0.0375), F.concrete(1)))


def water_tank(o, x, y, h=0.1):
    """A black plastic tank on a four-legged steel stand."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(F.rod("tankLeg", (x + sx * 0.018, y + sy * 0.018, 0.035), (x + sx * 0.016, y + sy * 0.016, 0.035 + h), 0.0025, F.iron(), segs=6))
    o.append(cyl("tank", 0.027, 0.027, 0.05, (x, y, 0.035 + h + 0.025), paint("tankBlack", 0x25282B), segs=24))
    o.append(cyl("tankLid", 0.012, 0.012, 0.006, (x, y, 0.035 + h + 0.053), paint("tankLid", 0x25282B), segs=14))


def hoist(o, x, y, h=0.26):
    """A material hoist: a lattice mast with a bucket on a rope and a winch at the foot."""
    iron = F.iron()
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(F.rod("mast", (x + sx * 0.011, y + sy * 0.011, 0.035), (x + sx * 0.011, y + sy * 0.011, 0.035 + h), 0.0018, iron, segs=6))
    for k in range(1, int(h / 0.035)):
        z = 0.035 + k * 0.035
        o.append(F.rod("brace", (x - 0.011, y - 0.011, z), (x + 0.011, y + 0.011, z + 0.017), 0.001, iron, segs=5))
    o.append(box("hoistTop", (0.034, 0.034, 0.006), (x, y, 0.035 + h), iron))
    o.append(F.rod("rope", (x, y - 0.011, 0.035 + h), (x, y - 0.011, 0.035 + h * 0.45), 0.0009, rubber(), segs=4))
    o.append(box("bucket", (0.024, 0.018, 0.014), (x, y - 0.014, 0.035 + h * 0.43), paint("bucketSteel", 0x7F8A90), bevel=0.0015))
    o.append(box("winch", (0.032, 0.022, 0.018), (x + 0.03, y + 0.01, 0.044), paint("winchRed", 0x9C3A2A), bevel=0.002))


def model_truck_depot(stage, bus=False):
    """A truck depot on an industrial plot (spec 039 §3.5, US-161), or with bus=True the bus company's office (§3.6, US-307), a bus at its door and a bench: a one-room office, a truck standing in the yard, diesel drums, a signboard with a wheel; being built it is rising walls and scaffolding, no truck."""
    rnd = random.Random(2930)
    o = []
    cy = YARD_CY
    yard(o, rnd, 0.62, 0.30, -0.08)
    o.append(box("plinth", (0.24, 0.20, 0.03), (-0.2, cy + 0.02, 0.0175), F.concrete(1), bevel=0.004))
    ow, od, oh = 0.19, 0.14, 0.11
    if stage == "building":
        b = R.Batch("depotRising")
        cx = -0.2
        for x0, y0, x1, y1 in ((cx - ow / 2, cy - od / 2, cx + ow / 2, cy - od / 2), (cx + ow / 2, cy - od / 2, cx + ow / 2, cy + od / 2),
                               (cx - ow / 2, cy + od / 2, cx + ow / 2, cy + od / 2), (cx - ow / 2, cy - od / 2, cx - ow / 2, cy + od / 2)):
            F.brick_wall(b, rnd, x0, y0, x1, y1, 0.035, 0.035 + oh * (0.55 + 0.1 * (x0 > cx)), ragged=True, thick=0.012)
        F.scaffold(b, rnd, (cx - ow / 2 - 0.02, cx + ow / 2 + 0.02), (cy - od / 2 - 0.025, cy + od / 2 + 0.025), 0.2, (0.13,))
        F.brick_stack(b, rnd, 0.1, cy - 0.11, 3, 3)
        F.heap(b, rnd, F.mats("depotSand", 0xBE9656, 0xAE8749, 0xCBA566, rough=1.0, scale=400.0), 0.2, cy - 0.1, 0.035, 0.05, 0.04, 0.03, 420, 0.0019, flat=0.7)
        o += b.objects()
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    office = []
    site_office(office, rnd, ow, od, oh, cy + 0.02)
    o += A.placed(office, 0.0, 1.0, shift=(-0.1, 0.0, 0.0))  # the office sits to the left of the yard, the truck to the right
    signboard(o, -0.1, cy - 0.15, 0.06, 0.15, 0.045, 0xD9A62E, 0x2E6B8F, "wheel")
    for sx in (-1, 1):
        o.append(F.rod("signPost", (-0.1 + sx * 0.07, cy - 0.15, 0.03), (-0.1 + sx * 0.07, cy - 0.15, 0.1), 0.0025, F.wood(1), segs=8))
    o += A.placed(A.model_bus("side") if bus else A.model_truck("side"), 0.0, (0.78 if bus else 0.85) / (R.BUILDING_SCALE * R.MILL_SCALE), shift=(0.14, cy - 0.015, 0.012))
    if bus:
        o.append(box("bench", (0.09, 0.024, 0.008), (-0.21, cy - 0.11, 0.058), F.wood(1), bevel=0.002))
        o.append(box("benchBack", (0.09, 0.006, 0.03), (-0.21, cy - 0.098, 0.082), F.wood(1), bevel=0.002))
        for sx in (-1, 1):
            o.append(box("benchLeg%d" % sx, (0.006, 0.02, 0.026), (-0.21 + sx * 0.038, cy - 0.11, 0.043), F.iron(), bevel=0.001))
    for k, (dx, dy) in enumerate(() if bus else ((0.0, 0.0), (0.036, 0.006), (0.016, 0.034))):
        o.append(cyl("drum%d" % k, 0.017, 0.017, 0.048, (-0.29 + dx, cy - 0.11 + dy, 0.035 + 0.024), paint("drumRed", 0x9C3A2A), segs=20))
        o.append(cyl("drumRim%d" % k, 0.0175, 0.0175, 0.004, (-0.29 + dx, cy - 0.11 + dy, 0.035 + 0.04), F.iron(), segs=20))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


def model_construction_yard(size, stage):
    """A contractor's yard on an industrial plot: a site office, stacks of bricks and bags of cement, sand and gravel heaps, planks, a mixer and a wheelbarrow, bamboo scaffolding, a signboard
    with a brick; the medium adds an open store shed, a steel rack and a water tank; the large a material hoist, more stacks and a second mixer."""
    z = YARD_SIZES[size]
    rnd = random.Random(2810 + size)
    o = []
    cy = YARD_CY
    ow, od, oh = z["office"]
    yard(o, rnd, 0.62 + 0.04 * size, 0.30, -0.08)
    o.append(box("plinth", (0.6 + 0.04 * size, 0.30, 0.03), (0.0, cy, 0.0175), F.concrete(1), bevel=0.004))
    if stage == "building":
        b = R.Batch("officeRising")
        for x0, y0, x1, y1 in ((-0.1 - ow / 2, cy - od / 2, -0.1 + ow / 2, cy - od / 2), (-0.1 + ow / 2, cy - od / 2, -0.1 + ow / 2, cy + od / 2),
                               (-0.1 - ow / 2, cy + od / 2, -0.1 + ow / 2, cy + od / 2), (-0.1 - ow / 2, cy - od / 2, -0.1 - ow / 2, cy + od / 2)):
            F.brick_wall(b, rnd, x0, y0, x1, y1, 0.035, 0.035 + oh * (0.55 + 0.1 * (x0 > -0.1)), ragged=True, thick=0.012)
        F.scaffold(b, rnd, (-0.1 - ow / 2 - 0.02, -0.1 + ow / 2 + 0.02), (cy - od / 2 - 0.025, cy + od / 2 + 0.025), 0.2, (0.13,))
        F.brick_stack(b, rnd, 0.12, cy - 0.12, 3, 3)
        F.brick_stack(b, rnd, 0.22, cy - 0.1, 2, 3)
        F.heap(b, rnd, F.mats("sand", 0xBE9656, 0xAE8749, 0xCBA566, rough=1.0, scale=400.0), 0.0, cy - 0.12, 0.035, 0.05, 0.04, 0.03, 420, 0.0019, flat=0.7)
        o += b.objects()
        for k in range(size + 1):
            packed_crate(o, 0.12 + k * 0.07, cy + 0.05, 0.06, 0.05, 0.05 + 0.01 * k)
        for k in range(z["hoist"] and 1 or 0):
            hoist(o, 0.26, cy + 0.06, 0.18)
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    site_office(o, rnd, ow, od, oh, cy)
    signboard(o, 0.075, cy - 0.15, 0.06, 0.15, 0.045, 0xD9A62E, 0x2E6B8F, "brick")
    for sx in (-1, 1):
        o.append(F.rod("signPost", (0.075 + sx * 0.07, cy - 0.15, 0.03), (0.075 + sx * 0.07, cy - 0.15, 0.1), 0.0025, F.wood(1), segs=8))
    # bricks, bags, heaps, planks
    b = R.Batch("yardGoods")
    bx = 0.12
    for i in range(z["brick"]):
        F.brick_stack(b, rnd, bx + (i % 2) * 0.062, cy - 0.065 - (i // 2) * 0.034, 3, 3 + (i % 2))
    for i, hexv in enumerate((0xBE9656, 0xAB9E8A, 0xBE9656, 0x9A8C7A)[:z["heaps"]]):
        sand = F.mats("heap%d" % i, hexv, hexv - 0x0A0A0A, hexv + 0x080808, rough=1.0, scale=400.0)
        F.heap(b, rnd, sand, 0.02 + i * 0.075, cy - 0.12 - (i % 2) * 0.035, 0.035, 0.034, 0.03, 0.022 + 0.004 * (i % 2), 320, 0.0018, flat=0.7)
    o += b.objects()
    for i in range(z["cement"]):
        o += F.sack("cementBag%d" % i, -0.2 - (i % 2) * 0.034, cy - 0.11 - (i // 2) * 0.03, 0.019 + (0.022 if i % 2 else 0.0), angle=0.25 * i, hexv=0xA8A298)
    timber_stack(o, 0.25, cy + 0.03)
    for i in range(z["mixers"]):
        mixer(o, 0.18 + i * 0.07, cy + 0.085)
    barrow(o, -0.04, cy - 0.095, 0.4)
    F_b = R.Batch("scaffoldStack")
    F.scaffold(F_b, rnd, (-0.2, -0.12), (cy + 0.05, cy + 0.09), 0.17, (0.1,))
    o += F_b.objects()
    if z["shed"]:
        storage_shed(o, -0.21 + 0.0, cy + 0.1, 0.17, 0.1, 0.1)
        o += F.sack("shedBag", -0.2, cy + 0.1, 0.045, angle=0.3, hexv=0xA8A298)
    if z["steel"]:
        rebar_bundle(o, 0.27, cy - 0.075, 0.0135)
        rebar_bundle(o, 0.27, cy - 0.095, 0.0135)
    if z["tank"]:
        water_tank(o, 0.0, cy + 0.12)
    if z["hoist"]:
        hoist(o, 0.32, cy + 0.08)
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


def model_for_sale_sign():
    """A board on two posts: 'for sale' as a red stripe and a painted house, no lettering."""
    o = []
    for sx in (-1, 1):
        o.append(F.rod("saleSignPost", (sx * 0.028, 0, 0.0), (sx * 0.028, 0, 0.085), 0.0024, F.wood(1), segs=8))
    o.append(box("saleBoard", (0.085, 0.006, 0.05), (0, 0, 0.082), paint("saleBoard", 0xF1E6CC), bevel=0.0012))
    o.append(box("saleStripe", (0.085, 0.007, 0.014), (0, -0.0004, 0.066), paint("saleStripe", 0xB4352A)))
    o.append(box("saleHouse", (0.022, 0.007, 0.016), (-0.018, -0.0008, 0.088), paint("saleHouse", 0x2E6B8F)))
    o.append(box("saleRoof", (0.028, 0.007, 0.006), (-0.018, -0.0008, 0.099), paint("saleRoof", 0x8A3A25), rot=Matrix.Rotation(0.0, 3, "Y")))
    return R.group(o, scale=R.BUILDING_SCALE)


# ---------------------------------------------------------------- the tiled houses of business: tuition centre, restaurant, kirana

def open_ends(roof):
    """The tiled roof's under-surface without its two end triangles: the gable there is wall, not tile."""
    for ob in roof:
        if not ob.name.startswith("underTiles"):
            continue
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bm.normal_update()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.normal.x) > 0.9], context="FACES_ONLY")
        bm.to_mesh(ob.data)
        bm.free()


def tiled_house(o, rnd, w, d, h, cy, wall_m, dado_hex):
    """Walls on a plinth with a painted dado, gable ends, and a roof of terracotta tiles."""
    o.append(box("plinth", (w + 0.03, d + 0.03, 0.03), (0, cy, 0.015), F.concrete(1), bevel=0.004))
    o.append(box("walls", (w, d, h), (0, cy, 0.03 + h / 2), wall_m))
    o.append(box("dado", (w + 0.004, d + 0.004, 0.03), (0, cy, 0.045), paint("dado%x" % dado_hex, dado_hex)))
    over, rise, z = 0.022, 0.058, 0.03 + h
    roof = []
    F.tiled_roof(roof, rnd, w, d, rise, 0.0, over, rows=8, cols=19)
    open_ends(roof)
    o += F.moved(roof, 0, cy, z + 0.002)
    for sx in (-1, 1):
        x = sx * (w / 2 + 0.003)
        o.append(R.poly_mesh("gableEnd", [(x, cy - d / 2, z - 0.001), (x, cy + d / 2, z - 0.001), (x, cy, z + rise * (d / 2) / (d / 2 + over) - 0.002)], [(0, 1, 2)], wall_m, outline=False))
    for i in range(9):
        x = -w / 2 + 0.01 + i * (w - 0.02) / 8
        o.append(F.rod("rafterEnd", (x, cy - d / 2 + 0.004, z - 0.002), (x, cy - d / 2 - over + 0.004, z - 0.012), 0.0032, F.wood(1), segs=8))


def house_going_up(o, rnd, w, d, cy, litter_y):
    """Half-raised walls of two rooms on the plinth, bamboo scaffolding, bricks and sand."""
    o.append(box("plinth", (w + 0.03, d + 0.03, 0.03), (0, cy, 0.015), F.concrete(1), bevel=0.004))
    b = R.Batch("rising")
    for sx in (-1, 1):
        F.brick_wall(b, rnd, sx * (w / 2 - 0.01), cy - d / 2 + 0.01, sx * (w / 2 - 0.01), cy + d / 2 - 0.02, 0.03, 0.108, thick=0.02, ragged=True)
    F.brick_wall(b, rnd, -w / 2, cy + d / 2 - 0.01, w / 2, cy + d / 2 - 0.01, 0.03, 0.13, thick=0.02, ragged=True)
    F.brick_wall(b, rnd, 0.0, cy - d / 2 + 0.01, 0.0, cy + d / 2 - 0.02, 0.03, 0.085, thick=0.02, ragged=True)
    for x0, x1 in ((-w / 2 + 0.02, -0.075), (0.075, w / 2 - 0.02)):
        F.brick_wall(b, rnd, x0, cy - d / 2 + 0.01, x1, cy - d / 2 + 0.01, 0.03, 0.082, thick=0.02, ragged=True)
    F.scaffold(b, rnd, (-w / 2 - 0.02, 0.0, w / 2 + 0.02), (cy - d / 2 - 0.02, cy + d / 2 + 0.02), 0.2, (0.145,))
    F.building_litter(b, rnd, -0.087, 0.14, litter_y)
    o += b.objects()


def model_tuition(stage):
    """A tuition centre: one lime-washed classroom under a tiled roof, a maroon dado, a green door, two barred windows, a blue name
    board with a painted open book, a verandah on two posts, a blackboard on the front wall, benches and a slate on its stand."""
    rnd = random.Random(2795)
    o = []
    w, d, h, cy = 0.34, 0.20, 0.16, 0.06
    yard(o, rnd, 0.52, 0.34, -0.12)
    if stage == "building":
        house_going_up(o, rnd, w, d, cy, -0.10)
        return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)
    tiled_house(o, rnd, w, d, h, cy, lime("schoolLime", 0xE7D7A9), 0x822F24)
    front = cy - d / 2 - 0.004
    o += F.plank_door("tuitionDoor", 0.0, front + 0.002, 0.085, 0.048, 0.108, 0x255A3E)
    barred_window(o, -0.115, front + 0.001, 0.113, 0.056, 0.044)
    o.append(box("boardFrame", (0.082, 0.007, 0.056), (0.115, front - 0.001, 0.113), F.wood(2)))
    o.append(box("blackboard", (0.07, 0.008, 0.044), (0.115, front - 0.004, 0.113), mat("blackboard", 0x1F2E28, rough=0.7, grain=0.2, scale=60)))
    rndc = random.Random(5)
    for row in range(3):
        x = 0.087
        while x < 0.138 - row * 0.008:
            gw = rndc.uniform(0.004, 0.009)
            o.append(box("chalk", (gw * 0.7, 0.001, 0.0022), (x + gw * 0.35, front - 0.0086, 0.127 - row * 0.012), paint("chalk", 0xD9DCD2)))
            x += gw
    signboard(o, 0.0, front - 0.024, 0.03 + h - 0.018, 0.20, 0.03, 0x24507F, 0xE8DFC6, "book")
    vy = cy - d / 2 - 0.047
    for x in (-0.062, 0.062):
        o.append(cyl("post", 0.0085, 0.0085, 0.11, (x, vy, 0.085), lime("postLime", 0xE7D7A9), segs=16))
        o.append(box("postFoot", (0.024, 0.024, 0.018), (x, vy, 0.031), F.concrete(1), bevel=0.002))
    o.append(box("verandah", (0.168, 0.074, 0.009), (0, vy + 0.012, 0.1405), F.concrete(0), bevel=0.002))
    o.append(box("step", (0.10, 0.05, 0.022), (0, vy + 0.015, 0.011), F.concrete(0), bevel=0.002))
    for x in (-0.16, 0.0):
        bench(o, x, -0.15, w=0.11, z=0.03)
        o.append(box("benchBack", (0.11, 0.006, 0.016), (x, -0.134, 0.05), F.wood(2), bevel=0.001))
        for sx in (-1, 1):
            o.append(box("backPost", (0.006, 0.006, 0.03), (x + sx * 0.045, -0.134, 0.043), F.wood(1)))
    for dx in (-0.022, 0.022):
        o.append(F.rod("standLeg", (0.20 + dx, -0.125, 0.0), (0.20 + dx * 0.4, -0.134, 0.114), 0.0034, F.wood(1)))
    o.append(box("slateFrame", (0.07, 0.007, 0.055), (0.20, -0.139, 0.09), F.wood(2), rot=Matrix.Rotation(-0.12, 3, "X")))
    o.append(box("slate", (0.058, 0.008, 0.043), (0.20, -0.141, 0.09), mat("slate", 0x28332F, rough=0.5, grain=0.1), rot=Matrix.Rotation(-0.12, 3, "X")))
    side_windows(o, w, d, cy, 0.115)
    return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)


RESTAURANT_CHIMNEY = (-0.11, 0.07 + 0.04, 0.03 + 0.15 + 0.108)     # the chimney's mouth, in the model's own units


def model_restaurant(stage):
    """A village eating house: cream walls under a tiled roof, a green door, a wide serving window under a red and cream awning, a
    blue signboard with a painted thali, a brick chimney (no steam is painted on), two round tables with stools and an umbrella."""
    rnd = random.Random(2796)
    o = []
    w, d, h, cy = 0.34, 0.20, 0.15, 0.07
    yard(o, rnd, 0.52, 0.36, -0.12)
    if stage == "building":
        house_going_up(o, rnd, w, d, cy, -0.11)
        return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)
    tiled_house(o, rnd, w, d, h, cy, lime("eatCream", 0xE6D2A2), 0x245A40)
    front = cy - d / 2 - 0.004
    o += F.plank_door("eatDoor", 0.11, front + 0.002, 0.08, 0.048, 0.10, 0x245A40)
    o.append(box("hatchDark", (0.138, 0.008, 0.062), (-0.06, front + 0.001, 0.103), mat("eatInside", 0x3A2A1C, rough=1.0)))
    for x in (-0.108, -0.072, -0.036):
        patila(o, x, front - 0.006, 0.0735, 0.0135, 0.019)
    o.append(box("hatchSill", (0.152, 0.024, 0.007), (-0.06, front - 0.008, 0.07), F.wood(0), bevel=0.001))
    for x in (-0.132, 0.012):
        o.append(box("hatchJamb", (0.007, 0.012, 0.066), (x, front - 0.002, 0.103), F.wood(0)))
    awning(o, -0.14, 0.016, front - 0.002, 0.144, 0.054, 0.016, cloth("awnRed", 0x99251C), cloth("awnCream", 0xE6DDC4))
    signboard(o, 0.0, front - 0.026, 0.03 + h - 0.001, 0.19, 0.027, 0x1D4260, 0xD9A93C, "thali")
    chx, chy = RESTAURANT_CHIMNEY[0], RESTAURANT_CHIMNEY[1]
    o.append(box("chimneyCore", (0.032, 0.032, 0.10), (chx, chy, 0.03 + h + 0.053), F.mortar()))
    b = R.Batch("eatChimney")
    for x0, y0, x1, y1 in ((-0.02, -0.017, 0.02, -0.017), (0.017, -0.02, 0.017, 0.02), (-0.02, 0.017, 0.02, 0.017), (-0.017, -0.02, -0.017, 0.02)):
        F.brick_wall(b, rnd, chx + x0, chy + y0, chx + x1, chy + y1, 0.03 + h + 0.015, 0.03 + h + 0.099, thick=0.006)
    o += b.objects()
    o.append(box("chimneyCap", (0.05, 0.05, 0.009), (chx, chy, 0.03 + h + 0.1035), F.concrete(1), bevel=0.002))
    o.append(box("chimneyMouth", (0.026, 0.026, 0.002), (chx, chy, 0.03 + h + 0.1085), soot()))
    for i, x in enumerate((-0.13, 0.08)):
        o.append(cyl("tableTop", 0.045, 0.045, 0.008, (x, -0.1, 0.061), F.wood(2), segs=36))
        o.append(cyl("tableLeg", 0.007, 0.007, 0.055, (x, -0.1, 0.03), F.wood(1)))
        o.append(cyl("tableFoot", 0.022, 0.018, 0.006, (x, -0.1, 0.006), F.wood(1)))
        for dx in (-0.062, 0.062):
            o.append(cyl("stoolTop", 0.0165, 0.0165, 0.006, (x + dx, -0.1, 0.034), F.wood(0), segs=24))
            for k in range(3):
                a = k * math.tau / 3
                o.append(F.rod("stoolLeg", (x + dx + math.cos(a) * 0.012, -0.1 + math.sin(a) * 0.012, 0.0), (x + dx + math.cos(a) * 0.007, -0.1 + math.sin(a) * 0.007, 0.033), 0.0022, F.wood(1), segs=6))
        if i == 1:
            o.append(cyl("plate", 0.016, 0.015, 0.003, (x - 0.014, -0.104, 0.0665), steel(), segs=24))
            o.append(cyl("tumbler", 0.0055, 0.0048, 0.014, (x + 0.016, -0.092, 0.072), steel()))
    o.append(F.rod("umbrellaPole", (-0.13, -0.1, 0.064), (-0.13, -0.1, 0.18), 0.0038, F.wood(1)))
    umbrella(o, -0.13, -0.1, 0.183, 0.072, 0.026, cloth("eatShadeA", 0x99251C), cloth("eatShadeB", 0xAE3A26))
    side_windows(o, w, d, cy, 0.11)
    return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)


def brass_scale(o, x, y, z, s=1.0):
    """A hand scale on a post: a beam, three cords a side and two shallow pans."""
    o.append(cyl("balancePost", 0.0032 * s, 0.0044 * s, 0.045 * s, (x, y, z + 0.0225 * s), brass()))
    o.append(box("balanceBeam", (0.062 * s, 0.004 * s, 0.0035 * s), (x, y, z + 0.046 * s), brass(), bevel=0.0008))
    b = R.Batch("balanceCords")
    for sx in (-1, 1):
        px = x + sx * 0.029 * s
        for k in range(3):
            a = k * math.tau / 3
            F.stick(b, F.iron(), (px, y, z + 0.045 * s), (px + math.cos(a) * 0.013 * s, y + math.sin(a) * 0.013 * s, z + 0.019 * s), 0.0006, segs=4)
        o.append(cyl("pan", 0.009 * s, 0.0148 * s, 0.0045 * s, (px, y, z + 0.017 * s), brass(), segs=24))
    o += b.objects()


def model_kirana(stage):
    """A village grocery: cream walls under a tiled roof, an open front with shelves of jars and tins under an orange awning, a green
    signboard with a painted sack, a plank door; out front, open sacks of grain and pulses, a crate of greens and a brass scale."""
    rnd = random.Random(2797)
    o = []
    w, d, h, cy = 0.34, 0.20, 0.15, 0.07
    yard(o, rnd, 0.52, 0.36, -0.12)
    if stage == "building":
        house_going_up(o, rnd, w, d, cy, -0.11)
        return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)
    tiled_house(o, rnd, w, d, h, cy, lime("kiranaCream", 0xE8D6A6), 0x37702C)
    front = cy - d / 2 - 0.004
    o += F.plank_door("kiranaDoor", 0.122, front + 0.002, 0.08, 0.046, 0.10, 0x5E3A1E)
    o.append(box("shopDark", (0.158, 0.008, 0.088), (-0.05, front + 0.001, 0.103), mat("kiranaInside", 0x2E2016, rough=1.0)))
    colours = (0xC9A23C, 0xA9462C, 0x6C8A34, 0xD9D2BC, 0x8A5A2C, 0xB9762C)
    for row, z in enumerate((0.082, 0.114)):
        o.append(box("shelf", (0.154, 0.018, 0.0035), (-0.05, front - 0.008, z - 0.001), F.wood(2)))
        for i in range(7):
            x = -0.116 + i * 0.022
            if (i + row) % 3 == 0:
                o.append(box("tinBox", (0.016, 0.012, 0.02), (x, front - 0.009, z + 0.011), paint("shelfTin%d" % ((i + row) % 6), colours[(i + row) % 6]), bevel=0.001))
            else:
                glass_jar(o, x, front - 0.009, z + 0.001, 0.0082, 0.02, fill=colours[(i * 2 + row) % 6])
    for x in (-0.132, 0.032):
        o.append(box("frontJamb", (0.007, 0.012, 0.092), (x, front - 0.002, 0.103), F.wood(0)))
    awning(o, -0.14, 0.04, front - 0.002, 0.148, 0.056, 0.016, cloth("awnOrange", 0xC8661A), cloth("awnCream2", 0xE6DDC4), strips=8)
    signboard(o, 0.0, front - 0.026, 0.03 + h + 0.001, 0.19, 0.027, 0x24492E, 0xD9A93C, "sack")
    for i, (x, y, grain) in enumerate(((-0.142, -0.102, 0xC9A24E), (-0.094, -0.12, 0xB5542C), (-0.108, -0.082, 0xE4DAC0))):
        open_sack(o, x, y, 0.004, 0.025, 0.043 if i != 2 else 0.05, grain, 300 + i)
    crate(o, 0.01, -0.11, 0.004, 0.072, 0.052, 0.038)
    o += F.leaves("kiranaGreens", 0.01, -0.11, 0.046, 0.032, 0.008, (0x3C7A2C, 0x57963A, 0x2D6024), 110, 0.019, 0.009, 88)
    o.append(box("stand", (0.052, 0.052, 0.004), (0.11, -0.11, 0.05), F.wood(2), bevel=0.001))
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(box("standLeg", (0.005, 0.005, 0.047), (0.11 + sx * 0.021, -0.11 + sy * 0.021, 0.025), F.wood(1)))
    brass_scale(o, 0.11, -0.11, 0.052)
    side_windows(o, w, d, cy, 0.11)
    return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)


def model_hardware_store(stage):
    """A building-materials shop: ochre walls under a tiled roof, a wide open front, a maroon name board with a sack; out front,
    stacked cement bags, a brick stack, a bundle of steel rods and timber planks on two sleepers."""
    rnd = random.Random(3161)
    o = []
    w, d, h, cy = 0.38, 0.20, 0.155, 0.075
    yard(o, rnd, 0.56, 0.38, -0.12)
    if stage == "building":
        house_going_up(o, rnd, w, d, cy, -0.11)
        return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)
    tiled_house(o, rnd, w, d, h, cy, lime("hardwareOchre", 0xD9B36A), 0x7A2E24)
    front = cy - d / 2 - 0.004
    o.append(box("shopDark", (0.22, 0.008, 0.095), (-0.04, front + 0.001, 0.106), mat("hardwareInside", 0x2E2016, rough=1.0)))
    for x in (-0.152, 0.072):
        o.append(box("frontJamb", (0.008, 0.012, 0.098), (x, front - 0.002, 0.106), F.wood(0)))
    o += F.plank_door("hardwareDoor", 0.135, front + 0.002, 0.08, 0.046, 0.10, 0x5E3A1E)
    signboard(o, -0.02, front - 0.026, 0.03 + h + 0.001, 0.22, 0.028, 0x6E2A22, 0xE9C46A, "sack")
    # cement bags, three courses
    grey = mat("cementBag", 0xA9A79D, rough=1.0, grain=0.3, scale=300.0)
    for row, n in enumerate((3, 2, 1)):
        for i in range(n):
            x = -0.20 + i * 0.047 + row * 0.0235
            o.append(box("cementBag", (0.044, 0.03, 0.018), (x, -0.095, 0.012 + row * 0.019), grey, bevel=0.006))
            o.append(box("bagBand", (0.012, 0.0305, 0.0182), (x, -0.095, 0.012 + row * 0.019), paint("bagBand", 0xB5402C)))
    # a neat brick stack
    b = R.Batch("hardwareBricks")
    for k in range(4):
        F.brick_wall(b, rnd, -0.052, -0.118 + k * 0.014, 0.018, -0.118 + k * 0.014, 0.004, 0.058, thick=0.012, course=0.0095, length=0.022)
    o += b.objects()
    # steel rods in a bundle, on two blocks
    for x in (0.035, 0.105):
        o.append(box("rodBlock", (0.012, 0.03, 0.014), (x, -0.105, 0.011), F.concrete(1), bevel=0.002))
    for i in range(9):
        dy, dz = (i % 3) * 0.0065, (i // 3) * 0.0058
        o.append(F.rod("steelRod", (0.015, -0.112 + dy, 0.022 + dz), (0.205, -0.108 + dy, 0.022 + dz), 0.0026, steel(), segs=8))
    # timber planks leaning on two sleepers
    for x in (0.13, 0.19):
        o.append(box("sleeper", (0.01, 0.06, 0.01), (x, -0.062, 0.009), F.wood(1)))
    for i in range(4):
        o.append(box("plank", (0.11, 0.012, 0.007), (0.165, -0.084 + i * 0.015, 0.018 + (i % 2) * 0.008), F.wood(2 if i % 2 else 1), bevel=0.001))
    side_windows(o, w, d, cy, 0.11)
    return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)


def model_private_clinic(stage):
    """A doctor's private practice (US-317): a white two-room building with a teal band and a flat roof with a parapet and a water tank, a tin
    awning over the door, a white board with a red cross, a waiting bench and two pots out front."""
    rnd = random.Random(3171)
    o = []
    w, d, h, cy = 0.38, 0.21, 0.165, 0.08
    yard(o, rnd, 0.52, 0.34, -0.11)
    if stage == "building":
        house_going_up(o, rnd, w, d, cy, -0.11)
        return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)
    white, teal, red = paint("clinicWhite", 0xE9E6DC), paint("clinicTeal", 0x2F7F86), paint("clinicRed", 0xB0281C)
    o.append(box("plinth", (w + 0.03, d + 0.03, 0.028), (0, cy, 0.014), F.concrete(1), bevel=0.004))
    o.append(box("walls", (w, d, h), (0, cy, 0.028 + h / 2), white, bevel=0.003))
    o.append(box("band", (w + 0.004, d + 0.004, 0.028), (0, cy, 0.028 + 0.022), teal))
    o.append(box("roofSlab", (w + 0.022, d + 0.022, 0.012), (0, cy, 0.028 + h + 0.006), F.concrete(0), bevel=0.002))
    top = 0.028 + h + 0.012
    for sx in (-1, 1):
        o.append(box("parapetSide", (0.012, d + 0.012, 0.022), (sx * w / 2, cy, top + 0.011), white))
    for sy in (-1, 1):
        o.append(box("parapetFront", (w, 0.012, 0.022), (0, cy + sy * d / 2, top + 0.011), white))
    o.append(cyl("tank", 0.038, 0.038, 0.05, (w / 2 - 0.07, cy + 0.04, top + 0.035), paint("tankBlack", 0x2A2C2E), segs=20))
    front = cy - d / 2 - 0.003
    o += F.plank_door("clinicDoor", -0.02, front + 0.002, 0.08, 0.05, 0.105, 0x2F7F86)
    dark = mat("clinicGlass", 0x2A3A42, rough=0.3)
    for x in (-0.13, 0.11):
        o.append(box("windowFrame", (0.064, 0.008, 0.056), (x, front, 0.125), teal))
        o.append(box("window", (0.052, 0.008, 0.044), (x, front - 0.002, 0.125), dark))
        o.append(box("windowBar", (0.004, 0.01, 0.044), (x, front - 0.002, 0.125), white))
    o.append(F.tin_sheet("awning", 0.13, 0.055, 0.162, F.tin(), tilt=math.radians(12), ribs=9, amp=0.0032, cx=-0.02, cy=front - 0.027))
    board_y, board_z = front - 0.012, 0.028 + h + 0.028
    o.append(box("boardFrame", (0.11, 0.008, 0.068), (-0.02, board_y + 0.001, board_z), F.wood(1)))
    o.append(box("board", (0.1, 0.008, 0.058), (-0.02, board_y - 0.002, board_z), white))
    o.append(box("crossA", (0.044, 0.01, 0.014), (-0.02, board_y - 0.003, board_z), red))
    o.append(box("crossB", (0.014, 0.0104, 0.044), (-0.02, board_y - 0.003, board_z), red))
    seat = F.wood(2)
    o.append(box("bench", (0.11, 0.032, 0.008), (0.13, -0.07, 0.036), seat, bevel=0.0015))
    o.append(box("benchBack", (0.11, 0.006, 0.028), (0.13, -0.055, 0.058), seat, bevel=0.0015))
    for sx in (-1, 1):
        o.append(box("benchLeg", (0.008, 0.028, 0.034), (0.13 + sx * 0.048, -0.07, 0.017), F.iron()))
    for x in (-0.19, -0.155):
        o.append(cyl("pot", 0.012, 0.016, 0.026, (x, -0.055, 0.013), paint("potClay", 0xA4552F), segs=14))
        o.append(cyl("leaves", 0.02, 0.008, 0.03, (x, -0.055, 0.04), paint("potLeaf", 0x3F7D2A), segs=9))
    side_windows(o, w, d, cy, 0.12)
    return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)


def model_hotel(size, stage):
    """A highway hotel (US-319): an ochre block with a maroon band, rooms in rows behind a railed gallery on each upper floor (8, 16 or 24
    rooms: two floors of four, two of eight, three of eight), a reception door under a tin awning, a name board with a painted bed, a water tank,
    a bench, pots and a traveller's trunks out front."""
    rnd = random.Random(3191 + size)
    o = []
    floors, bays = (2, 2, 3)[size], (4, 8, 8)[size]
    bay, storey, d, cy = 0.062, 0.098, 0.17, 0.08
    w, h = bays * bay + 0.024, floors * storey
    yard(o, rnd, w + 0.14, 0.34, -0.11)
    if stage == "building":
        house_going_up(o, rnd, w, d, cy, -0.11)
        return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)
    ochre, maroon = paint("hotelOchre", 0xD9A75A), paint("hotelMaroon", 0x8A3326)
    rail, dark = paint("hotelRail", 0xE9E6DC), mat("hotelGlass", 0x2A3A42, rough=0.3)
    base, front = 0.026, cy - d / 2
    o.append(box("plinth", (w + 0.03, d + 0.03, base), (0, cy, base / 2), F.concrete(1), bevel=0.004))
    o.append(box("walls", (w, d, h), (0, cy, base + h / 2), ochre, bevel=0.003))
    for k in range(floors):
        z0 = base + k * storey
        for i in range(bays):
            x = -w / 2 + 0.012 + bay * (i + 0.5)
            if k == 0 and i == bays // 2:
                continue  # the reception door
            o.append(box("roomDoor", (0.026, 0.008, 0.062), (x - 0.008, front - 0.002, z0 + 0.033), paint("hotelDoor", 0x2F6A5A)))
            o.append(box("roomWindow", (0.018, 0.008, 0.028), (x + 0.017, front - 0.002, z0 + 0.05), dark))
        if k > 0:  # the gallery: a slab, its rail and posts
            o.append(box("gallery", (w + 0.008, 0.042, 0.008), (0, front - 0.021, z0), F.concrete(0), bevel=0.0015))
            o.append(box("handrail", (w + 0.008, 0.005, 0.005), (0, front - 0.04, z0 + 0.036), rail))
            for i in range(bays * 4 + 1):
                o.append(box("baluster", (0.0035, 0.0035, 0.032), (-w / 2 + i * w / (bays * 4), front - 0.04, z0 + 0.019), rail))
    for i in range(bays + 1):
        o.append(box("post", (0.009, 0.009, h - storey), (-w / 2 + 0.012 + bay * i if 0 < i < bays else (i and 1 or -1) * w / 2, front - 0.038, base + (h - storey) / 2), rail))
    door_x = -w / 2 + 0.012 + bay * (bays // 2 + 0.5)
    o += F.plank_door("hotelEntry", door_x, front - 0.001, 0.05, 0.026, 0.075, 0x8A3326)
    o.append(F.tin_sheet("awning", 0.11, 0.06, base + 0.088, F.tin(), tilt=math.radians(12), ribs=9, amp=0.0032, cx=door_x, cy=front - 0.066))
    top = base + h
    o.append(box("band", (w + 0.006, d + 0.006, 0.016), (0, cy, top + 0.008), maroon))
    for sx in (-1, 1):
        o.append(box("parapetSide", (0.012, d + 0.012, 0.022), (sx * w / 2, cy, top + 0.027), ochre))
    for sy in (-1, 1):
        o.append(box("parapetFront", (w, 0.012, 0.022), (0, cy + sy * d / 2, top + 0.027), ochre))
    o.append(cyl("tank", 0.036, 0.036, 0.048, (w / 2 - 0.06, cy + 0.03, top + 0.05), paint("tankBlack", 0x2A2C2E), segs=20))
    signboard(o, door_x if bays > 4 else 0.0, front - 0.012, top + 0.062, 0.15, 0.062, 0x8A3326, 0xD9A75A, "bed")
    seat = F.wood(2)
    bx = w / 2 - 0.05
    o.append(box("bench", (0.1, 0.03, 0.008), (bx, -0.085, 0.034), seat, bevel=0.0015))
    for sx in (-1, 1):
        o.append(box("benchLeg", (0.008, 0.026, 0.03), (bx + sx * 0.044, -0.085, 0.015), F.iron()))
    for i, (sw, sh, c) in enumerate(((0.046, 0.03, 0x2F4F7F), (0.036, 0.022, 0x7A4A24), (0.026, 0.038, 0xB0402C))):
        x = -w / 2 + 0.05 + i * 0.044
        o.append(box("trunk", (sw, 0.024, sh), (x, -0.075, 0.006 + sh / 2), paint("trunk%x" % c, c), bevel=0.003))
        o.append(box("strap", (sw * 0.14, 0.025, sh + 0.001), (x, -0.075, 0.0065 + sh / 2), paint("strapTan", 0xC9A46A)))
    for x in (door_x - 0.055, door_x + 0.055):
        o.append(cyl("pot", 0.011, 0.015, 0.024, (x, -0.04, 0.012), paint("potClay", 0xA4552F), segs=14))
        o.append(cyl("leaves", 0.019, 0.007, 0.03, (x, -0.04, 0.038), paint("potLeaf", 0x3F7D2A), segs=9))
    side_windows(o, w, d, cy, 0.09)
    return R.group(o, scale=R.BUILDING_SCALE * R.VILLAGE_SCALE)


# ---------------------------------------------------------------- the square: pitches and your shops

def pitch_base(o, number=1):
    """A council pitch: a low brick chabutra with a plastered top and its number painted on a small post."""
    rnd = random.Random(2800 + number)
    w, d = R.PITCH_W, R.PITCH_D
    o.append(box("pitchCore", (w - 0.01, d - 0.01, 0.014), (0, 0, 0.007), F.mortar()))
    b = R.Batch("pitchEdge")
    for x0, y0, x1, y1 in ((-w / 2, -d / 2 + 0.004, w / 2, -d / 2 + 0.004), (w / 2 - 0.004, -d / 2, w / 2 - 0.004, d / 2),
                           (-w / 2, d / 2 - 0.004, w / 2, d / 2 - 0.004), (-w / 2 + 0.004, -d / 2, -w / 2 + 0.004, d / 2)):
        F.brick_wall(b, rnd, x0, y0, x1, y1, 0.0, 0.018, thick=0.008, course=0.009, length=0.024)
    o += b.objects()
    o.append(box("pitchTop", (w - 0.017, d - 0.017, 0.006), (0, 0, 0.019), mat("pitchPlaster", 0xBCA47C, rough=1.0, grain=0.16, scale=70), bevel=0.001))
    px, py = w / 2 - 0.013, -d / 2 + 0.013
    o.append(F.rod("pitchPost", (px, py, 0.02), (px, py, 0.068), 0.0036, F.wood(1)))
    o.append(box("pitchPlate", (0.029, 0.0045, 0.023), (px, py - 0.006, 0.067), paint("pitchPlate", 0xEDE9DC), bevel=0.001))
    for i in range(number):
        o.append(box("pitchNo", (0.0032, 0.0015, 0.013), (px - (number - 1) * 0.003 + i * 0.006, py - 0.0088, 0.067), paint("pitchInk", 0x1F4E88)))


def model_pitch_empty(number):
    o = []
    pitch_base(o, number)
    return R.group(o, scale=R.BUILDING_SCALE)


def hand_cart(o, z0):
    """A thela: a plank bed with a rim on four spoked wheels, two push bars. Returns its bed's top."""
    length, width, height = 0.17, 0.09, 0.07
    for k in range(5):
        o.append(box("cartPlank", (length, width / 5 - 0.0014, 0.01), (0, -width / 2 + (k + 0.5) * width / 5, z0 + height), mat("cartWood%d" % (k % 2), (0xB48A5C, 0xA27A4E)[k % 2], rough=0.75, grain=0.28, scale=90.0), bevel=0.001))
    for s in (-1, 1):
        o.append(box("cartRimLong", (length + 0.008, 0.006, 0.014), (0, s * (width / 2 + 0.002), z0 + height + 0.008), F.wood(0), bevel=0.001))
        o.append(box("cartRimEnd", (0.006, width - 0.002, 0.014), (s * (length / 2 + 0.001), 0, z0 + height + 0.0078), F.wood(0), bevel=0.001))
    for i, x in enumerate((-length / 2 + 0.032, length / 2 - 0.032)):
        for s in (-1, 1):
            wheel(o, "cartWheel%d%d" % (i, s > 0), x, s * (width / 2 + 0.009), z0 + 0.027, 0.027, spokes=10)
        o.append(F.rod("axle", (x, -width / 2 - 0.008, z0 + 0.027), (x, width / 2 + 0.008, z0 + 0.027), 0.003, F.iron()))
        for s in (-1, 1):
            o.append(F.rod("spring", (x, s * 0.03, z0 + 0.027), (x, s * 0.03, z0 + height - 0.004), 0.003, F.iron(), segs=8))
    for s in (-1, 1):
        o.append(F.rod("pushBar", (length / 2 - 0.01, s * 0.03, z0 + height + 0.004), (length / 2 + 0.062, s * 0.03, z0 + height + 0.006), 0.0034, F.wood(0)))
    o.append(F.rod("grip", (length / 2 + 0.06, -0.034, z0 + height + 0.006), (length / 2 + 0.06, 0.034, z0 + height + 0.006), 0.0034, F.wood(0)))
    return z0 + height + 0.006


def cart_umbrella(o, z0, hex_a, hex_b):
    ux, uy = -0.17 / 2 + 0.005, 0.09 / 2 - 0.005
    top = z0 + 0.07 + 0.22
    o.append(F.rod("umbrellaPole", (ux, uy, z0 + 0.06), (ux + 0.02, uy + 0.02, top), 0.004, F.bamboo()))
    umbrella(o, ux + 0.02, uy + 0.02, top, 0.11, 0.042, cloth("um%x" % hex_a, hex_a), cloth("um%x" % hex_b, hex_b))
    return ux, uy


def model_veg_cart(on_pitch=True, number=1):
    """The sabzi stall: a handcart heaped with vegetables, a brass scale hanging from its pole, a faded blue and cream umbrella over
    it, a crate of spare stock under the bed."""
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    top = hand_cart(o, z0)
    veg_heaps(o, 0.0, 0.0, top, 0.162, 0.086, 7)
    crate(o, -0.02, 0.0, z0, 0.062, 0.046, 0.034, m=paint("blueCrate", 0x2A5A8E))
    ux, uy = cart_umbrella(o, z0, 0x2A619A, 0xDDD2B6)
    b = R.Batch("scaleCords")
    F.stick(b, F.iron(), (ux + 0.008, uy - 0.004, z0 + 0.20), (ux + 0.03, uy - 0.012, z0 + 0.178), 0.0008, segs=4)
    for sx in (-1, 1):
        for dx in (-0.007, 0.007):
            F.stick(b, F.iron(), (ux + 0.03 + sx * 0.018, uy - 0.012, z0 + 0.178), (ux + 0.03 + sx * 0.018 + dx, uy - 0.012, z0 + 0.15), 0.0006, segs=4)
    F.stick(b, brass(), (ux + 0.01, uy - 0.012, z0 + 0.178), (ux + 0.05, uy - 0.012, z0 + 0.178), 0.0018, segs=6)
    o += b.objects()
    for sx in (-1, 1):
        o.append(cyl("hangPan", 0.007, 0.0105, 0.0042, (ux + 0.03 + sx * 0.018, uy - 0.012, z0 + 0.149), brass(), segs=20))
    return R.group(o, scale=R.BUILDING_SCALE)


def basket(o, x, y, z, r, h, fill_hex=None, seed=1):
    """A woven cane basket, rows of weave round it."""
    cane = F.mats("cane", 0xB08A4C, 0x96733C, rough=0.85, scale=260)
    o.append(cyl("basketCore", r * 0.78, r * 0.97, h, (x, y, z + h / 2), cane[1], segs=24))
    b = R.Batch("weave")
    for k in range(5):
        t = (k + 0.5) / 5
        ring(b, cane[k % 2], x, y, z + h * t, r * (0.8 + 0.2 * t), h / 5 * 0.46, axis="z", n=24)
    ring(b, cane[0], x, y, z + h, r * 1.02, h * 0.12, axis="z", n=24)
    if fill_hex is not None:
        F.heap(b, random.Random(seed), [mat("basketFill%x" % fill_hex, fill_hex, rough=0.7, grain=0.18, scale=300)], x, y, z + h * 0.94, r * 0.82, r * 0.82, r * 0.35, 40, r * 0.18, flat=0.8)
    o += b.objects()


def stall_frame(o, rnd, w, d, h, sy):
    for x in (-w / 2, w / 2):
        for y, hh in ((sy - d / 2, h), (sy + d / 2, h + 0.03)):
            o.append(box("post", (0.012, 0.012, hh), (x, y, hh / 2), F.wood(1), bevel=0.0012))


def trestle_table(o, ty, planks=True):
    for x in (-0.10, 0.10):
        for dy in (-0.028, 0.028):
            o.append(F.rod("trestleLeg", (x, ty + dy * 1.25, 0.0), (x, ty + dy * 0.6, 0.056), 0.0042, F.wood(1)))
        o.append(box("trestleBar", (0.012, 0.062, 0.008), (x, ty, 0.054), F.wood(1)))
    if planks:
        for k in range(4):
            o.append(box("tablePlank", (0.242, 0.0188, 0.009), (0, ty - 0.03 + k * 0.02, 0.0625), F.wood(2 if k % 2 else 0), bevel=0.001))


def model_veg_shed(stage="done"):
    """The stall on your own acre: a tin lean-to on four posts with a green board and baskets, a plank table of vegetable heaps in the
    open before it. Being built: the posts and rafters up, the tin sheets and planks still on the ground."""
    rnd = random.Random(2801)
    o = []
    yard(o, rnd, 0.40, 0.24, -0.08)
    w, d, h, sy = 0.26, 0.10, 0.16, 0.08
    o.append(box("shedPlinth", (w + 0.02, d + 0.02, 0.02), (0, sy, 0.01), F.concrete(1), bevel=0.003))
    stall_frame(o, rnd, w, d, h, sy)
    tilt = math.radians(-14)
    if stage == "building":
        slope = lambda y: h + 0.016 - (y - sy) * math.tan(-tilt)
        for x in (-w / 2, 0.0, w / 2):
            o.append(F.rod("rafter", (x, sy - d / 2 - 0.018, slope(sy - d / 2 - 0.018) - 0.004), (x, sy + d / 2 + 0.018, slope(sy + d / 2 + 0.018) - 0.004), 0.0044, F.wood(0), segs=8))
        o.append(F.rod("beam", (-w / 2 - 0.012, sy - d / 2, h - 0.004), (w / 2 + 0.012, sy - d / 2, h - 0.004), 0.0044, F.wood(0), segs=8))
        for k in range(3):
            o.append(F.tin_sheet("waitingTin%d" % k, 0.14, 0.085, 0.012 + k * 0.011, F.tin(), ribs=11, cx=-0.05 + k * 0.006, cy=-0.07 + k * 0.004, rot_z=0.08 * k))
        for k in range(5):
            o.append(box("waitingPlank", (0.17, 0.017, 0.008), (0.06, -0.135 + (k % 3) * 0.019, 0.009 + (k // 3) * 0.009), F.wood(2), bevel=0.001, rot_z=0.04 * (k - 2)))
        for k in range(2):
            basket(o, -0.165, -0.115, 0.004 + k * 0.017, 0.028, 0.026)
        b = R.Batch("vegSite")
        F.building_litter(b, rnd, -0.13, 0.135, -0.035)
        o += b.objects()
        return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)
    for i, x in enumerate((-0.08, 0.0, 0.08)):
        basket(o, x, sy + 0.01, 0.02, 0.032, 0.03, fill_hex=(0xB52C1C, 0xA5804C, 0x8A3A66)[i], seed=40 + i)
    o.append(F.tin_sheet("roof", w + 0.05, d + 0.052, h + 0.025, F.tin(), tilt=tilt, ribs=18, cy=sy))
    signboard(o, 0, sy - d / 2 - 0.009, h - 0.014, 0.16, 0.036, 0x2F7A44, 0xE8DFC6, "sack")
    ty = -0.05
    trestle_table(o, ty)
    veg_heaps(o, 0.0, ty, 0.067, 0.228, 0.076, 11)
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


def tea_poles(o, z0):
    for x in (-0.11, 0.11):
        o.append(F.rod("poleBack", (x, 0.085, z0), (x, 0.085, z0 + 0.192), 0.0042, F.bamboo()))
        o.append(F.rod("poleFront", (x, 0.03, z0), (x, 0.03, z0 + 0.162), 0.0042, F.bamboo()))


def stacked_bench(o, x, y, z, upside=False):
    o.append(box("benchSeat", (0.09, 0.025, 0.007), (x, y, z + (0.003 if upside else 0.03)), F.wood(0), bevel=0.001))
    for sgn in (-1, 1):
        o.append(box("benchLeg", (0.006, 0.02, 0.026), (x + sgn * 0.036, y, z + (0.0195 if upside else 0.0135)), F.wood(1)))


def model_tea_counter(on_pitch=True, number=2, stage="done"):
    """Your tea stall: a blue tarpaulin on bamboo poles; in the open before it, a blue plank counter with chai on a stove, a kettle,
    jars of rusk and glasses; a water drum, a gas cylinder and two benches. Being built (your acre): the poles up, the tarpaulin
    rolled, the counter's bare frame, one bench still upside down."""
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    tea_poles(o, z0)
    cy = -0.01
    if stage == "building":
        o.append(F.rod("ridge", (-0.118, 0.085, z0 + 0.19), (0.118, 0.085, z0 + 0.19), 0.0038, F.bamboo()))
        o.append(cyl("rolledTarp", 0.017, 0.017, 0.19, (-0.01, 0.075, z0 + 0.018), cloth("tarpBlue", 0x24588C), rot=lie("x")))
        for x in (-0.06, 0.04):
            o.append(cyl("tarpTie", 0.0178, 0.0178, 0.005, (x, 0.075, z0 + 0.018), F.rope(), rot=lie("x")))
        for sx in (-1, 1):
            for sy in (-1, 1):
                o.append(box("frameLeg", (0.008, 0.008, 0.065), (sx * 0.075, cy + sy * 0.023, z0 + 0.0325), F.wood(2)))
            o.append(box("frameEnd", (0.008, 0.054, 0.008), (sx * 0.075, cy, z0 + 0.062), F.wood(2)))
        for sy in (-1, 1):
            o.append(box("frameRail", (0.158, 0.008, 0.008), (0, cy + sy * 0.023, z0 + 0.06), F.wood(2)))
        for k in range(4):
            o.append(box("waitingPlank", (0.15, 0.016, 0.007), (0.012 + k * 0.004, -0.066 - (k % 2) * 0.017, z0 + 0.004 + (k // 2) * 0.008), F.wood(0), bevel=0.001, rot_z=0.05 * (k - 1.5)))
        stacked_bench(o, -0.06, -0.082, z0, upside=True)
        o.append(cyl("drum", 0.022, 0.022, 0.05, (0.09, 0.06, z0 + 0.025), paint("drumBlue", 0x24588C), segs=24))
        o.append(cyl("paintTin", 0.012, 0.012, 0.022, (0.085, -0.045, z0 + 0.011), steel()))
        o.append(cyl("paintTop", 0.0108, 0.0108, 0.0015, (0.085, -0.045, z0 + 0.0224), paint("teaBlue", 0x2C6A78)))
        return R.group(o, scale=R.BUILDING_SCALE)
    tarp = cloth("tarpBlue", 0x24588C)
    o.append(sheet("tarp", (-0.127, 0.097, z0 + 0.193), (0.127, 0.097, z0 + 0.193), (0.127, 0.018, z0 + 0.162), (-0.127, 0.018, z0 + 0.162), tarp, sag=0.008, ripple=0.0022, folds=6))
    o.append(cyl("drum", 0.022, 0.022, 0.05, (-0.09, 0.06, z0 + 0.025), paint("drumBlue", 0x24588C), segs=24))
    o.append(cyl("drumLid", 0.023, 0.023, 0.005, (-0.09, 0.06, z0 + 0.0525), paint("drumLid", 0x1B456E), segs=24))
    gas_cylinder(o, 0.08, 0.06, z0, r=0.0145, h=0.046)
    blue = paint("teaBlue", 0x2C6A78)
    o.append(box("counter", (0.158, 0.053, 0.063), (0, cy, z0 + 0.0318), blue, bevel=0.002))
    for i in range(6):
        o.append(box("counterBoard", (0.025, 0.003, 0.058), (-0.066 + i * 0.0264, cy - 0.0276, z0 + 0.032), blue, bevel=0.001))
    o.append(box("counterTop", (0.172, 0.063, 0.008), (0, cy, z0 + 0.069), F.wood(2), bevel=0.0012))
    signboard(o, 0, cy - 0.0318, z0 + 0.04, 0.118, 0.026, 0xD9A93C, 0x99251C, "can")
    o.append(box("stove", (0.05, 0.04, 0.012), (0.045, cy, z0 + 0.079), F.iron(), bevel=0.002))
    patila(o, 0.045, cy, z0 + 0.085, 0.02, 0.022, liquid=0x9C6430)
    kettle(o, 0.008, cy + 0.012, z0 + 0.073)
    for x in (-0.066, -0.04):
        glass_jar(o, x, cy + 0.01, z0 + 0.073, 0.0112, 0.03, fill=0xB98238)
    for i in range(4):
        o.append(cyl("teaGlass", 0.0042, 0.0048, 0.013, (-0.015 + (i % 2) * 0.011, cy - 0.013 + (i // 2) * 0.011, z0 + 0.0795), glass(), segs=14))
    for x, y in ((-0.05, -0.075), (0.065, -0.082)):
        stacked_bench(o, x, y, z0)
    return R.group(o, scale=R.BUILDING_SCALE)


def kiosk(o, rnd, z0, wall_m, dado_hex, roof, sign_hex, sign_stripe, emblem, awn_a, awn_b, jars=True):
    """A small shop open to the front: three walls, a roof, a signboard over it and a striped awning."""
    w, d, h, cy = 0.20, 0.08, 0.15, 0.055
    o.append(box("kioskBack", (w, 0.016, h), (0, cy + d / 2 - 0.008, z0 + h / 2), wall_m))
    for sx in (-1, 1):
        o.append(box("kioskSide", (0.0162, d - 0.001, h - 0.001), (sx * (w / 2 - 0.0079), cy, z0 + h / 2), wall_m))
    o.append(box("kioskInside", (w - 0.03, 0.006, h - 0.03), (0, cy + d / 2 - 0.019, z0 + (h - 0.03) / 2), mat("kioskDark", 0x2E2016, rough=1.0)))
    if dado_hex is not None:
        for sx in (-1, 1):
            o.append(box("kioskDado", (0.0035, d + 0.001, 0.03), (sx * (w / 2 + 0.0012), cy, z0 + 0.016), paint("dado%x" % dado_hex, dado_hex)))
    for z in (z0 + 0.07, z0 + 0.1):
        o.append(box("kioskShelf", (w - 0.034, 0.016, 0.0034), (0, cy + 0.012, z), F.wood(2)))
        for i in range(6):
            hexv = (0xC9A23C, 0xD9D2BC, 0xB9762C)[(i + int(z * 90)) % 3]
            if jars:
                glass_jar(o, -0.066 + i * 0.0265, cy + 0.011, z + 0.002, 0.0072, 0.018, fill=hexv)
            else:
                folded(o, -0.066 + i * 0.0265, cy + 0.011, z + 0.002, 0.021, 0.014, (0x2E4E86, 0xA83A2C, 0xD98A1E, 0x3E7A4A)[(i + int(z * 90)) % 4], n=2)
    if roof == "tile":
        tiles = []
        F.tiled_roof(tiles, rnd, w, d, 0.034, 0.0, 0.018, rows=5, cols=12)
        open_ends(tiles)
        o += F.moved(tiles, 0, cy, z0 + h + 0.002)
        for sx in (-1, 1):
            o.append(R.poly_mesh("kioskGable", [(sx * (w / 2 - 0.001), cy - d / 2, z0 + h - 0.001), (sx * (w / 2 - 0.001), cy + d / 2, z0 + h - 0.001), (sx * (w / 2 - 0.001), cy, z0 + h + 0.022)], [(0, 1, 2)], wall_m, outline=False))
    else:
        o.append(box("kioskRoof", (w + 0.03, d + 0.03, 0.011), (0, cy, z0 + h + 0.0055), F.concrete(2), bevel=0.0025))
    signboard(o, 0, cy - d / 2 - 0.021, z0 + h + 0.019, 0.168, 0.036, sign_hex, sign_stripe, emblem)
    awning(o, -w / 2, w / 2, cy - d / 2, z0 + h - 0.016, 0.032, 0.022, cloth("kioskAwn%x" % awn_a, awn_a), cloth("kioskAwn%x" % awn_b, awn_b), strips=6)


def folded(o, x, y, z, w, d, hexv, n=3):
    """Folded lengths of cloth, one on another, each a little askew."""
    m = cloth("bolt%x" % hexv, hexv)
    for k in range(n):
        o.append(box("folded", (w, d, 0.0052), (x, y, z + 0.0028 + k * 0.0056), m, bevel=0.0018, rot_z=0.05 * (k - 1)))


def sewing_machine(o, x, y, z):
    """A black treadle-style machine on the table: bed, pillar, arm, needle head and a hand wheel."""
    black = mat("machineBlack", 0x1C1A1A, rough=0.3, metal=0.5)
    o.append(box("machineBed", (0.062, 0.024, 0.006), (x, y, z + 0.003), black, bevel=0.0015))
    o.append(box("machinePillar", (0.012, 0.012, 0.028), (x + 0.021, y, z + 0.02), black, bevel=0.003))
    o.append(box("machineArm", (0.052, 0.01, 0.011), (x - 0.001, y, z + 0.034), black, bevel=0.0035))
    o.append(box("machineHead", (0.011, 0.012, 0.022), (x - 0.025, y, z + 0.027), black, bevel=0.003))
    o.append(F.rod("needleBar", (x - 0.025, y, z + 0.008), (x - 0.025, y, z + 0.018), 0.0012, steel()))
    o.append(cyl("handWheel", 0.0105, 0.0105, 0.005, (x + 0.033, y, z + 0.03), brass(), segs=20, rot=lie("x")))
    o.append(cyl("spool", 0.004, 0.004, 0.008, (x + 0.004, y, z + 0.0435), paint("spoolRed", 0xB0402C), segs=12))


def kurta(o, x, y, top, hexv):
    """A stitched kurta on a hanger: shoulders, body flaring to the hem, two short sleeves."""
    m = cloth("kurta%x" % hexv, hexv)
    o.append(R.poly_mesh("kurtaBody", [(x - 0.008, y, top), (x + 0.008, y, top), (x + 0.012, y, top - 0.064), (x - 0.012, y, top - 0.064)], [(0, 1, 2, 3)], m, outline=False))
    for sx in (-1, 1):
        o.append(R.poly_mesh("kurtaSleeve", [(x + sx * 0.007, y, top), (x + sx * 0.015, y, top - 0.02), (x + sx * 0.011, y, top - 0.025), (x + sx * 0.0085, y, top - 0.012)], [(0, 1, 2, 3)], m, outline=False))
    o.append(F.rod("hanger", (x - 0.01, y - 0.001, top + 0.002), (x + 0.01, y - 0.001, top + 0.002), 0.0011, F.wood(2)))
    o.append(F.rod("hook", (x, y, top + 0.002), (x, y, top + 0.018), 0.001, F.iron()))


def model_tailor(on_pitch=True, number=1, stage="done"):
    """Your tailor: a small shop with a blue board and folded cloth on its shelves; in front, a table with the sewing machine and
    lengths of cloth, and a rail of stitched kurtas beside it. Being built (your acre): the walls half raised, the table's frame."""
    rnd = random.Random(2820)
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    ty = -0.042
    if stage == "building":
        w, d, cy = 0.20, 0.08, 0.055
        b = R.Batch("tailorRising")
        F.brick_wall(b, rnd, -w / 2, cy + d / 2 - 0.008, w / 2, cy + d / 2 - 0.008, z0, z0 + 0.12, thick=0.016, ragged=True)
        for sx in (-1, 1):
            F.brick_wall(b, rnd, sx * (w / 2 - 0.008), cy - d / 2, sx * (w / 2 - 0.008), cy + d / 2 - 0.016, z0, z0 + 0.09, thick=0.016, ragged=True)
        F.scaffold(b, rnd, (-w / 2 - 0.016, w / 2 + 0.016), (cy - d / 2 - 0.014, cy + d / 2 + 0.012), 0.19, (0.135,))
        F.brick_stack(b, rnd, 0.065, -0.07, 2, 3, angle=0.1)
        o += b.objects()
        for sx in (-1, 1):
            for sy in (-1, 1):
                o.append(box("frameLeg", (0.008, 0.008, 0.052), (-0.025 + sx * 0.05, ty + sy * 0.022, z0 + 0.026), F.wood(2)))
        for sy in (-1, 1):
            o.append(box("frameRail", (0.11, 0.008, 0.008), (-0.025, ty + sy * 0.022, z0 + 0.048), F.wood(2)))
        packed_crate(o, -0.105, -0.075, 0.04, 0.032, 0.036)
        return R.group(o, scale=R.BUILDING_SCALE)
    kiosk(o, rnd, z0, lime("tailorWall", 0xE6DCC8), 0x2E4E86, "tile", 0x2E4E86, 0xD9A93C, "scissors", 0xA83A2C, 0xE9E2D2, jars=False)
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(box("tableLeg", (0.009, 0.009, 0.05), (-0.015 + sx * 0.062, ty + sy * 0.022, z0 + 0.025), F.wood(1)))
    o.append(box("tableTop", (0.146, 0.062, 0.008), (-0.015, ty, z0 + 0.054), F.wood(2), bevel=0.0012))
    sewing_machine(o, -0.042, ty, z0 + 0.058)
    folded(o, 0.018, ty, z0 + 0.058, 0.028, 0.036, 0xA83A2C, 3)
    folded(o, 0.044, ty + 0.004, z0 + 0.058, 0.022, 0.032, 0xD98A1E, 2)
    o.append(sheet("lengthOfCloth", (-0.024, ty - 0.033, z0 + 0.059), (0.012, ty - 0.033, z0 + 0.059), (0.012, ty - 0.04, z0 + 0.014), (-0.024, ty - 0.04, z0 + 0.014),
                   cloth("lengthBlue", 0x2C6A78), sag=0.003, ripple=0.0016, folds=4))
    for x in (0.072, 0.158):
        o.append(F.rod("railPost", (x, -0.028, z0), (x, -0.028, z0 + 0.114), 0.0036, F.bamboo()))
    o.append(F.rod("rail", (0.066, -0.028, z0 + 0.112), (0.164, -0.028, z0 + 0.112), 0.003, F.bamboo()))
    for x, hexv in ((0.085, 0xE9E2D2), (0.116, 0xB0402C), (0.147, 0x3E7A4A)):
        kurta(o, x, -0.028, z0 + 0.094, hexv)
    stacked_bench(o, -0.06, -0.092, z0)
    return R.group(o, scale=R.BUILDING_SCALE)


def timber_stack(o, x, y, z, length, n=3, rows=2):
    for r in range(rows):
        for k in range(n):
            o.append(box("timber", (length, 0.017, 0.011), (x + 0.004 * r, y + k * 0.019 - (n - 1) * 0.0095, z + 0.006 + r * 0.012), F.wood((k + r) % 3), bevel=0.001, rot_z=0.015 * (k - r)))


def cot_frame(o, x, y, z, strung=False):
    """A charpai in the making: four turned legs and the frame; its rope is not yet strung."""
    for sx in (-1, 1):
        for sy in (-1, 1):
            o.append(cyl("cotLeg", 0.0062, 0.0075, 0.046, (x + sx * 0.042, y + sy * 0.025, z + 0.023), F.wood(1), segs=14))
    for sy in (-1, 1):
        o.append(box("cotSide", (0.096, 0.007, 0.01), (x, y + sy * 0.025, z + 0.035), F.wood(2), bevel=0.001))
    for sx in (-1, 1):
        o.append(box("cotEnd", (0.007, 0.05, 0.01), (x + sx * 0.042, y, z + 0.035), F.wood(2), bevel=0.001))
    if strung:
        b = R.Batch("cotRope")
        for k in range(7):
            F.stick(b, F.rope(), (x - 0.036 + k * 0.012, y - 0.022, z + 0.039), (x - 0.036 + k * 0.012, y + 0.022, z + 0.039), 0.0011, segs=4)
        for k in range(4):
            F.stick(b, F.rope(), (x - 0.04, y - 0.015 + k * 0.01, z + 0.0396), (x + 0.04, y - 0.015 + k * 0.01, z + 0.0396), 0.0011, segs=4)
        o += b.objects()


def model_carpenter(on_pitch=True, number=1, stage="done"):
    """Your carpenter: an open shed under a sloping tin roof with a plank back wall and tools on it; a heavy workbench, stacked
    timber, and in front a charpai half strung. Being built (your acre): the posts and rafters up, tin and timber on the ground."""
    rnd = random.Random(2821)
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    w, d, h, sy = 0.21, 0.085, 0.155, 0.05
    for x in (-w / 2, w / 2):
        for y, hh in ((sy - d / 2, h), (sy + d / 2, h + 0.027)):
            o.append(box("post", (0.012, 0.012, hh), (x, y, z0 + hh / 2), F.wood(1), bevel=0.0012))
    tilt = math.radians(-15)
    if stage == "building":
        slope = lambda y: z0 + h + 0.014 + (y - sy) * math.tan(-tilt)   # higher at the back, on the taller posts
        for y in (sy - d / 2, sy + d / 2):
            o.append(F.rod("beam", (-w / 2 - 0.01, y, slope(y) - 0.006), (w / 2 + 0.01, y, slope(y) - 0.006), 0.0046, F.wood(1), segs=8))
        for x in (-w / 2, 0.0, w / 2):
            o.append(F.rod("rafter", (x, sy - d / 2 - 0.016, slope(sy - d / 2 - 0.016)), (x, sy + d / 2 + 0.016, slope(sy + d / 2 + 0.016)), 0.0042, F.wood(0), segs=8))
        for k in range(3):
            o.append(F.tin_sheet("waitingTin%d" % k, 0.12, 0.075, z0 + 0.012 + k * 0.011, F.tin(), ribs=10, cx=-0.035 + k * 0.006, cy=-0.05 + k * 0.004, rot_z=0.08 * k))
        timber_stack(o, 0.06, -0.078, z0, 0.11)
        return R.group(o, scale=R.BUILDING_SCALE)
    for k in range(9):
        o.append(box("wallPlank", (w / 9 - 0.0018, 0.009, h - 0.006), (-w / 2 + (k + 0.5) * w / 9, sy + d / 2 - 0.004, z0 + (h - 0.006) / 2), F.wood(k % 2), bevel=0.001))
    o.append(F.tin_sheet("roof", w + 0.042, d + 0.048, z0 + h + 0.023, F.tin(), tilt=tilt, ribs=16, cy=sy))
    signboard(o, 0, sy - d / 2 - 0.016, z0 + h - 0.004, 0.15, 0.036, 0x2F5E3A, 0xD9A93C, "saw")
    wall_y = sy + d / 2 - 0.011
    o.append(box("hungSaw", (0.05, 0.003, 0.014), (-0.052, wall_y, z0 + 0.092), steel(), rot=Matrix.Rotation(0.12, 3, "Y")))
    o.append(box("hungSawGrip", (0.015, 0.004, 0.022), (-0.082, wall_y, z0 + 0.096), F.wood(1), bevel=0.001))
    for x in (-0.012, 0.006, 0.022):
        o.append(F.rod("chisel", (x, wall_y, z0 + 0.072), (x, wall_y, z0 + 0.1), 0.002, steel()))
        o.append(F.rod("chiselGrip", (x, wall_y, z0 + 0.1), (x, wall_y, z0 + 0.114), 0.0036, F.wood(0)))
    o.append(cyl("mallet", 0.011, 0.011, 0.026, (0.06, wall_y, z0 + 0.104), F.wood(2), segs=14, rot=lie("x")))
    o.append(F.rod("malletGrip", (0.06, wall_y, z0 + 0.07), (0.06, wall_y, z0 + 0.104), 0.0032, F.wood(1)))
    by = -0.012
    for sx in (-1, 1):
        for s in (-1, 1):
            o.append(box("benchPost", (0.012, 0.012, 0.048), (-0.038 + sx * 0.052, by + s * 0.016, z0 + 0.024), F.wood(1)))
    o.append(box("workbench", (0.128, 0.048, 0.012), (-0.038, by, z0 + 0.054), F.wood(2), bevel=0.0015))
    o.append(box("plank", (0.11, 0.015, 0.006), (-0.04, by - 0.006, z0 + 0.063), F.wood(0), bevel=0.0008, rot_z=0.06))
    o.append(box("planeBody", (0.028, 0.013, 0.011), (-0.066, by + 0.012, z0 + 0.0655), F.wood(1), bevel=0.0018))
    o.append(box("planeIron", (0.006, 0.01, 0.009), (-0.064, by + 0.012, z0 + 0.074), steel(), rot=Matrix.Rotation(-0.5, 3, "Y")))
    timber_stack(o, 0.072, 0.004, z0, 0.076, n=3, rows=3)
    cot_frame(o, 0.035, -0.083, z0, strung=True)
    curl = mat("shaving", 0xD9B77A, rough=0.8)
    b = R.Batch("shavings")
    for _ in range(36):
        ring(b, curl, -0.075 + rnd.uniform(-0.03, 0.04), -0.056 + rnd.uniform(-0.02, 0.016), z0 + 0.003, rnd.uniform(0.0035, 0.0055), 0.0011, axis=rnd.choice("xyz"), n=8)
    o += b.objects()
    return R.group(o, scale=R.BUILDING_SCALE)


def clay_stove(o, x, y, z):
    """A mud chulha with its fire mouth to the front (cold: no flame is painted on)."""
    o.append(cyl("chulha", 0.032, 0.028, 0.038, (x, y, z + 0.019), F.clay(), segs=28))
    o.append(box("chulhaMouth", (0.02, 0.006, 0.019), (x, y - 0.029, z + 0.012), soot()))
    b = R.Batch("chulhaWood")
    for dx in (-0.006, 0.005):
        F.stick(b, F.wood(1), (x + dx, y - 0.024, z + 0.006), (x + dx * 2.4, y - 0.052, z + 0.005), 0.0036, segs=8)
    o += b.objects()


def model_sweet_shop(on_pitch=True, number=3, stage="done"):
    """The halwai: a lime-washed kiosk with a pink awning and a red board; a counter with thaals of rasgulla and a pyramid of laddoo;
    beside it the chulha with its kadhai of milk. Being built (your acre): the walls half raised, the counter's frame, the kadhai
    waiting upside down."""
    rnd = random.Random(2802)
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    case_y = -0.04
    if stage == "building":
        w, d, cy = 0.20, 0.08, 0.055
        b = R.Batch("sweetRising")
        F.brick_wall(b, rnd, -w / 2, cy + d / 2 - 0.008, w / 2, cy + d / 2 - 0.008, z0, z0 + 0.12, thick=0.016, ragged=True)
        for sx in (-1, 1):
            F.brick_wall(b, rnd, sx * (w / 2 - 0.008), cy - d / 2, sx * (w / 2 - 0.008), cy + d / 2 - 0.016, z0, z0 + 0.09, thick=0.016, ragged=True)
        F.scaffold(b, rnd, (-w / 2 - 0.016, w / 2 + 0.016), (cy - d / 2 - 0.014, cy + d / 2 + 0.012), 0.19, (0.135,))
        F.brick_stack(b, rnd, 0.055, -0.065, 2, 3, angle=0.1)
        o += b.objects()
        for sx in (-1, 1):
            for sy in (-1, 1):
                o.append(box("frameLeg", (0.008, 0.008, 0.048), (-0.03 + sx * 0.04, case_y + sy * 0.02, z0 + 0.024), F.wood(2)))
        for sy in (-1, 1):
            o.append(box("frameRail", (0.09, 0.008, 0.008), (-0.03, case_y + sy * 0.02, z0 + 0.044), F.wood(2)))
        o.append(R.dome("upturned", 0.03, 0.018, (-0.105, -0.055, z0), mat("blackIron", 0x2A2A2C, rough=0.5, metal=0.7), segs=28, rings=12))
        return R.group(o, scale=R.BUILDING_SCALE)
    kiosk(o, rnd, z0, lime("sweetLime", 0xEBD6B4), None, "flat", 0xA82F28, 0xD9A93C, "thali", 0xBE4A66, 0xE9E2D2)
    o.append(box("case", (0.172, 0.05, 0.05), (0.02, case_y, z0 + 0.025), F.wood(1), bevel=0.002))
    for i in range(4):
        o.append(box("casePanel", (0.035, 0.003, 0.034), (-0.043 + i * 0.042, case_y - 0.0262, z0 + 0.026), F.wood(0), bevel=0.001))
    o.append(box("caseTop", (0.178, 0.056, 0.005), (0.02, case_y, z0 + 0.0525), F.wood(2), bevel=0.001))
    thaal(o, -0.036, case_y, z0 + 0.055, 0.0225, "rasgulla")
    thaal(o, 0.012, case_y, z0 + 0.055, 0.0225, "rasgulla")
    thaal(o, 0.068, case_y, z0 + 0.055, 0.024, "laddoo")
    bx, by = -0.10, -0.05
    clay_stove(o, bx, by, z0)
    kadhai(o, "sweetKadhai", bx, by, z0 + 0.038, 0.032, inside_hex=0xEDE3CA)
    return R.group(o, scale=R.BUILDING_SCALE)


def model_restaurant_pitch(on_pitch=True, number=1):
    """The restaurant on a pitch: a cream kiosk with a green dado, tiles and a red awning; a counter with a handi of dal and a stack of
    thalis, a tawa on its chulha beside it (no steam is painted on)."""
    rnd = random.Random(2803)
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    kiosk(o, rnd, z0, lime("eatCream", 0xE6D2A2), 0x245A40, "tile", 0x1D4260, 0xD9A93C, "thali", 0x99251C, 0xE6DDC4)
    case_y = -0.04
    o.append(box("case", (0.172, 0.05, 0.05), (0.02, case_y, z0 + 0.025), F.wood(1), bevel=0.002))
    o.append(box("caseTop", (0.178, 0.056, 0.005), (0.02, case_y, z0 + 0.0525), steel(), bevel=0.001))
    patila(o, -0.032, case_y, z0 + 0.055, 0.022, 0.024, liquid=0xB9801E)
    o.append(F.rod("ladle", (-0.028, case_y, z0 + 0.081), (0.0, case_y - 0.012, z0 + 0.096), 0.0022, steel()))
    for i in range(5):
        o.append(cyl("thali", 0.019, 0.021, 0.0032, (0.05, case_y, z0 + 0.057 + i * 0.0042), steel(), segs=32))
    for i in range(3):
        o.append(cyl("tumbler", 0.0052, 0.0046, 0.014, (0.086 + (i % 2) * 0.012, case_y - 0.01 + i * 0.009, z0 + 0.062), steel()))
    bx, by = -0.10, -0.05
    clay_stove(o, bx, by, z0)
    o.append(cyl("tawa", 0.035, 0.034, 0.0045, (bx, by, z0 + 0.0405), mat("blackIron", 0x2A2A2C, rough=0.45, metal=0.7), segs=32))
    o.append(cyl("roti", 0.017, 0.017, 0.002, (bx + 0.006, by - 0.003, z0 + 0.044), mat("roti", 0xC49A58, rough=0.9, grain=0.34, scale=300), segs=28))
    return R.group(o, scale=R.BUILDING_SCALE)


def model_kirana_pitch(on_pitch=True, number=1):
    """The kirana on a pitch: a cream kiosk with a green dado, tiles and an orange awning; a counter with a brass scale and ghee tins,
    open sacks of grain beside it."""
    rnd = random.Random(2804)
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    kiosk(o, rnd, z0, lime("kiranaCream", 0xE8D6A6), 0x37702C, "tile", 0x24492E, 0xD9A93C, "sack", 0xC8661A, 0xE6DDC4)
    case_y = -0.04
    o.append(box("case", (0.172, 0.05, 0.05), (0.02, case_y, z0 + 0.025), F.wood(1), bevel=0.002))
    o.append(box("caseTop", (0.178, 0.056, 0.005), (0.02, case_y, z0 + 0.0525), F.wood(2), bevel=0.001))
    brass_scale(o, -0.025, case_y, z0 + 0.055)
    tin = mat("gheeTin", 0xD6A21C, rough=0.3, metal=0.7)
    for x, z in ((0.052, 0.0), (0.081, 0.0), (0.066, 0.026)):
        o.append(cyl("gheeTin", 0.0132, 0.0132, 0.025, (x, case_y, z0 + 0.0675 + z), tin, segs=28))
        o.append(cyl("tinBand", 0.0136, 0.0136, 0.008, (x, case_y, z0 + 0.0675 + z), paint("gheeBand", 0x99251C), segs=28))
    for i, (x, y, grain) in enumerate(((-0.102, -0.05, 0xC9A24E), (-0.066, -0.064, 0xB5542C))):
        open_sack(o, x, y, z0, 0.022, 0.04, grain, 330 + i)
    return R.group(o, scale=R.BUILDING_SCALE)


def model_pitch_building(number):
    """A shop being set up on a pitch (any of the five): the bamboo frame up, the awning cloth rolled, crates and counter planks waiting."""
    o = []
    pitch_base(o, number)
    z0 = 0.022
    rnd = random.Random(2810 + number)
    b = R.Batch("setupFrame")
    for x in (-0.095, 0.095):
        for y, top in ((0.075, 0.175), (0.01, 0.152)):
            F.stick(b, F.bamboo(), (x, y, z0), (x + rnd.uniform(-0.003, 0.003), y, z0 + top), 0.0045, 0.0038, segs=8)
            for k in (-1, 1):
                F.stick(b, F.rope(), (x - 0.007, y - 0.006, z0 + top - 0.012 - 0.006 * k), (x + 0.007, y - 0.006, z0 + top - 0.012 + 0.006 * k), 0.0016, segs=4)
    for y, top in ((0.075, 0.163), (0.01, 0.14)):
        F.stick(b, F.bamboo(), (-0.108, y, z0 + top), (0.108, y, z0 + top + 0.003), 0.004, segs=8)
    for x in (-0.095, 0.095):
        F.stick(b, F.bamboo(), (x, 0.01, z0 + 0.14), (x, 0.075, z0 + 0.163), 0.0036, segs=8)
    o += b.objects()
    o.append(cyl("rolledCloth", 0.015, 0.015, 0.15, (-0.012, 0.056, z0 + 0.015), cloth("setupCloth", 0xC9BC9C), rot=lie("x")))
    for x in (-0.055, 0.03):
        o.append(cyl("clothTie", 0.0157, 0.0157, 0.005, (x, 0.056, z0 + 0.015), F.rope(), rot=lie("x")))
    crate(o, -0.072, -0.035, z0, 0.056, 0.044, 0.036)
    crate(o, -0.068, -0.033, z0 + 0.037, 0.05, 0.04, 0.03)
    for k in range(4):
        o.append(box("setupPlank", (0.128, 0.016, 0.007), (0.034 + k * 0.003, -0.03 - (k % 2) * 0.018, z0 + 0.004 + (k // 2) * 0.008), F.wood(2 if k % 2 else 0), bevel=0.001, rot_z=0.06 * (k - 1.5)))
    return R.group(o, scale=R.BUILDING_SCALE)


def model_newcomer_cart(kind, on_pitch=False, number=1):
    """A newcomer's thela under an orange and yellow umbrella (yours are blue, so a rival reads at a glance), loaded by what they sell."""
    o = []
    if on_pitch:
        pitch_base(o, number)
    z0 = 0.022 if on_pitch else 0.0
    top = hand_cart(o, z0)
    if kind == "veg":
        veg_heaps(o, 0.0, 0.0, top, 0.162, 0.086, 13)
        crate(o, -0.02, 0.0, z0, 0.062, 0.046, 0.034, m=paint("greenCrate", 0x37702C))
    elif kind == "chai":
        o.append(box("stove", (0.05, 0.045, 0.014), (0.035, 0.0, top + 0.007), F.iron(), bevel=0.002))
        patila(o, 0.035, 0.0, top + 0.014, 0.021, 0.024, liquid=0x9C6430)
        kettle(o, -0.008, 0.018, top)
        for i in range(6):
            o.append(cyl("teaGlass", 0.0042, 0.0048, 0.013, (-0.052 + (i % 3) * 0.012, -0.016 + (i // 3) * 0.013, top + 0.0066), glass(), segs=14))
        glass_jar(o, -0.062, 0.022, top, 0.011, 0.03, fill=0xB98238)
        signboard(o, 0, -0.056, z0 + 0.06, 0.10, 0.022, 0xD9A93C, 0x99251C, "can")
        gas_cylinder(o, -0.02, 0.0, z0, r=0.0135, h=0.038)
    elif kind == "meals":
        patila(o, 0.03, 0.0, top, 0.026, 0.03, liquid=0xB9801E)
        o.append(F.rod("ladle", (0.034, 0.0, top + 0.034), (0.064, -0.016, top + 0.05), 0.0022, steel()))
        for i in range(5):
            o.append(cyl("thali", 0.019, 0.021, 0.0032, (-0.04, 0.0, top + 0.002 + i * 0.0042), steel(), segs=32))
        for i in range(3):
            o.append(cyl("tumbler", 0.0052, 0.0046, 0.014, (-0.006, -0.02 + i * 0.017, top + 0.007), steel()))
        signboard(o, 0, -0.056, z0 + 0.06, 0.10, 0.022, 0xD9A93C, 0x99251C, "thali")
    else:
        for sx in (-1, 1):
            for sy in (-1, 1):
                o.append(box("sweetCasePost", (0.0045, 0.0045, 0.046), (sx * 0.064, sy * 0.034, top + 0.023), F.wood(1)))
        o.append(box("sweetCaseTop", (0.136, 0.076, 0.005), (0, 0, top + 0.0485), F.wood(1), bevel=0.001))
        thaal(o, -0.03, 0.0, top + 0.051, 0.022, "rasgulla")
        thaal(o, 0.032, 0.0, top + 0.051, 0.022, "laddoo")
        thaal(o, -0.028, 0.0, top, 0.025, "laddoo")
        thaal(o, 0.032, 0.0, top, 0.025, "rasgulla")
    cart_umbrella(o, z0, 0xB23E04, 0xCE8E04)
    return R.group(o, scale=R.BUILDING_SCALE)


# ---------------------------------------------------------------- the smoke: its own picture, at the chimney's own place

def smoke(name, mouth, scale, puffs, grey, density, seed):
    """Soft smoke rising from `mouth` (a point of the building's model) and drifting to the east: a few overlapping volumes broken up
    by noise. Built in the building's own units and scaled with it, so its picture's anchor is the building's."""
    def volume(d):
        m = bpy.data.materials.new("%s%d" % (name, int(d)))
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        out, vol = nt.nodes.new("ShaderNodeOutputMaterial"), nt.nodes.new("ShaderNodeVolumePrincipled")
        co, noise, ramp = nt.nodes.new("ShaderNodeTexCoord"), nt.nodes.new("ShaderNodeTexNoise"), nt.nodes.new("ShaderNodeMapRange")
        noise.inputs["Scale"].default_value, noise.inputs["Detail"].default_value = 26.0, 5.0
        ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value, ramp.inputs["To Max"].default_value = 0.40, 0.68, d
        nt.links.new(co.outputs["Object"], noise.inputs["Vector"])
        nt.links.new(noise.outputs["Fac"], ramp.inputs["Value"])
        nt.links.new(ramp.outputs["Result"], vol.inputs["Density"])
        vol.inputs["Color"].default_value = (grey, grey * 0.97, grey * 0.93, 1)
        nt.links.new(vol.outputs["Volume"], out.inputs["Volume"])
        return m

    rnd = random.Random(seed)
    o = []
    for i, (dx, dz, r) in enumerate(puffs):
        bm_obj = R.sphere("%sPuff%d" % (name, i), r, (mouth[0] + dx + rnd.uniform(-0.004, 0.004), mouth[1], mouth[2] + dz), volume(density * (1.0 - i * 0.15)), segs=24, rings=16, outline=False)
        o.append(bm_obj)
    return R.group(o, scale=scale)


# ---------------------------------------------------------------- the dairy farm (US-320, spec 043 §3.5, ADR 0280)

# One, two or three open sheds side by side (the farm's size), each with three cattle at a manger under the back of a tin roof; the middle one of three holds
# buffaloes, as does the second of two. In the yard: a water trough, milk churns and the dung heap. A shed is half built while the farm is.
DAIRY_SHED, DAIRY_CY = 0.25, 0.08


def dairy_churn(o, x, y):
    """A tall steel milk churn with its lid."""
    o.append(cyl("churn", 0.017, 0.017, 0.042, (x, y, 0.021), steel(), segs=20))
    o.append(cyl("churnNeck", 0.017, 0.009, 0.010, (x, y, 0.047), steel(), segs=20))
    o.append(cyl("churnLid", 0.011, 0.011, 0.006, (x, y, 0.055), steel(), segs=16))


def dairy_shed(o, rnd, x, kind, stage):
    """One shed: a concrete floor, a brick back wall, a manger, posts and a tin roof over the back; its cattle with their heads to the wall."""
    w = DAIRY_SHED - 0.012
    o.append(box("shedFloor", (w, 0.22, 0.016), (x, DAIRY_CY, 0.008), F.concrete(0), bevel=0.003))
    b = R.Batch("dairyShed")
    F.brick_wall(b, rnd, x - w / 2, DAIRY_CY + 0.10, x + w / 2, DAIRY_CY + 0.10, 0.016, 0.055 if stage == "building" else 0.095, thick=0.018, ragged=stage == "building")
    o += b.objects()
    for sx in (-1, 1):
        for yy, h in ((0.095, 0.16), (-0.005, 0.135)):
            o.append(F.rod("shedPost", (x + sx * (w / 2 - 0.008), DAIRY_CY + yy, 0.016), (x + sx * (w / 2 - 0.008), DAIRY_CY + yy, h), 0.0055, F.wood(1), segs=8))
    if stage == "building":
        for i in range(3):
            o.append(F.tin_sheet("waiting%d" % i, 0.11, 0.08, 0.020 + i * 0.008, F.tin(), ribs=8, amp=0.0035, cx=x, cy=DAIRY_CY - 0.07, rot_z=math.radians(3 * i - 3)))
        return
    o.append(box("manger", (w - 0.02, 0.03, 0.024), (x, DAIRY_CY + 0.072, 0.028), F.concrete(1), bevel=0.003))
    o.append(box("mangerFodder", (w - 0.035, 0.018, 0.008), (x, DAIRY_CY + 0.072, 0.043), paint("fodderGreen", 0x6E8F3A)))
    o.append(F.tin_sheet("shedRoof", w + 0.012, 0.12, 0.160, F.tin(), tilt=math.radians(9), ribs=10, amp=0.0042, cx=x, cy=DAIRY_CY + 0.062))
    for i in (-1, 0, 1):
        o += A.placed(A.animal(kind, "eat"), 180.0 + rnd.uniform(-6, 6), 0.62, (x + i * 0.072, DAIRY_CY - 0.012 + rnd.uniform(-0.008, 0.008), 0.016))


def model_dairy_farm(size, stage):
    rnd = random.Random(3200 + size)
    o = []
    sheds = size + 1
    wide = sheds * DAIRY_SHED
    yard(o, rnd, wide + 0.20, 0.20, -0.15)
    for i in range(sheds):
        dairy_shed(o, rnd, (i - (sheds - 1) / 2) * DAIRY_SHED, "buffalo" if i % 2 else "cow", stage)
    if stage == "building":
        packed_crate(o, wide / 2 - 0.05, -0.13, 0.075, 0.062, 0.07)
    else:
        for k in range(size + 3):
            dairy_churn(o, -wide / 2 + 0.01 + k * 0.042, -0.14 - (k % 2) * 0.012)
        o.append(box("trough", (0.11, 0.045, 0.028), (wide / 2 - 0.08, -0.13, 0.016), F.concrete(1), bevel=0.004))
        o.append(box("troughWater", (0.096, 0.031, 0.004), (wide / 2 - 0.08, -0.13, 0.030), paint("troughWater", 0x4F7F8A)))
        heap = paint("dung", 0x4A3724)
        for k in range(26):
            r = rnd.uniform(0.010, 0.020)
            o.append(cyl("dungClod", r, r * 0.4, r * 1.2, (wide / 2 + 0.07 + rnd.uniform(-0.03, 0.03), -0.04 + rnd.uniform(-0.03, 0.03), rnd.uniform(0.004, 0.018)), heap, segs=9))
    return R.group(o, scale=R.BUILDING_SCALE * R.MILL_SCALE)


def install(render, samples, animals, ground, farm):
    """Returns (sprites, bases): the builders by name, and for each the recorded picture whose frame it is held to (None: its own)."""
    global R, S, A, G, F
    R, S, A, G, F = render, samples, animals, ground, farm
    sprites = {}

    def facing_s(fn):
        return lambda: R.refit(fn(), R.FACINGS["s"])

    for kind, fn in (("flour_mill", model_mill), ("bakery", model_bakery), ("dairy", model_dairy), ("brick_kiln", model_brick_kiln),
                     ("tuition", model_tuition), ("restaurant", model_restaurant), ("kirana", model_kirana),
                     ("hardware_store", model_hardware_store)):
        sprites[kind + "_s"] = facing_s(lambda fn=fn: fn("done"))
        sprites[kind + "_building_s"] = facing_s(lambda fn=fn: fn("building"))
    sprites["veg_stall_s"] = lambda: model_veg_shed()
    sprites["tea_stall_s"] = lambda: model_tea_counter(on_pitch=False)
    sprites["sweet_shop_s"] = lambda: model_sweet_shop(on_pitch=False)
    shops = {"veg_stall": model_veg_cart, "tea_stall": model_tea_counter, "sweet_shop": model_sweet_shop,
             "restaurant": model_restaurant_pitch, "kirana": model_kirana_pitch}
    for n, deg in R.PITCH_FACING.items():
        for shop, fn in shops.items():
            sprites["%s_pitch_%d" % (shop, n)] = (lambda fn=fn, n=n, deg=deg: lambda: R.refit(fn(on_pitch=True, number=n), deg))()
        sprites["pitch_empty_%d" % n] = (lambda n=n: lambda: model_pitch_empty(n))()
        for k in ("veg", "chai", "sweets", "meals"):
            sprites["newcomer_%s_pitch_%d" % (k, n)] = (lambda k=k, n=n, deg=deg: lambda: R.refit(model_newcomer_cart(k, True, n), deg))()
    for k in ("veg", "chai", "sweets", "meals"):
        sprites["newcomer_%s_cart_s" % k] = (lambda k=k: lambda: model_newcomer_cart(k))()
    bases = {name: name for name in sprites}
    # The six new pictures of a shop not yet open (spec 032 §3.11): each held to a finished picture's frame and anchor.
    for shop, fn in (("veg_stall", lambda: model_veg_shed("building")), ("tea_stall", lambda: model_tea_counter(on_pitch=False, stage="building")),
                     ("sweet_shop", lambda: model_sweet_shop(on_pitch=False, stage="building"))):
        sprites[shop + "_building_s"] = fn
        bases[shop + "_building_s"] = shop + "_s"
    for n, deg in R.PITCH_FACING.items():
        sprites["pitch_building_%d" % n] = (lambda n=n, deg=deg: lambda: R.refit(model_pitch_building(n), deg))()
        bases["pitch_building_%d" % n] = "tea_stall_pitch_%d" % n
    for shop, fn in (("tailor", model_tailor), ("carpenter", model_carpenter)):   # spec 043 §3.8: no recorded frame to hold to
        sprites[shop + "_s"] = lambda fn=fn: fn(on_pitch=False)
        sprites[shop + "_building_s"] = lambda fn=fn: fn(on_pitch=False, stage="building")
        for n, deg in R.PITCH_FACING.items():
            sprites["%s_pitch_%d" % (shop, n)] = (lambda fn=fn, n=n, deg=deg: lambda: R.refit(fn(on_pitch=True, number=n), deg))()
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        sprites["rice_oil_mill%s_s" % suffix] = (lambda size=size: lambda: R.refit(model_rice_mill(size, "done"), R.FACINGS["s"]))()
        sprites["rice_oil_mill%s_building_s" % suffix] = (lambda size=size: lambda: R.refit(model_rice_mill(size, "building"), R.FACINGS["s"]))()
        sprites["rice_mill_smoke%s" % suffix] = (lambda size=size: lambda: smoke("riceSmoke%d" % size, rice_chimney_top(size), R.BUILDING_SCALE * R.MILL_SCALE,
                                                  ((0.0, 0.022, 0.02), (0.007, 0.058, 0.03), (0.022, 0.098, 0.04), (0.046, 0.14, 0.047)), 0.5, 170.0, 20 + size))()
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        sprites["construction_firm%s_s" % suffix] = (lambda size=size: lambda: R.refit(model_construction_yard(size, "done"), R.FACINGS["s"]))()
        sprites["construction_firm%s_building_s" % suffix] = (lambda size=size: lambda: R.refit(model_construction_yard(size, "building"), R.FACINGS["s"]))()
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        sprites["food_plant%s_s" % suffix] = (lambda size=size: lambda: R.refit(model_food_plant(size, "done"), R.FACINGS["s"]))()
        sprites["food_plant%s_building_s" % suffix] = (lambda size=size: lambda: R.refit(model_food_plant(size, "building"), R.FACINGS["s"]))()
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        for face in ("s", "e"):                                # its two acres lie along the map's x ("s") or y ("e"): the long front always looks at the camera
            for stage in ("done", "building"):
                sprites["textile_mill%s%s_%s" % (suffix, "_building" if stage == "building" else "", face)] = (
                    lambda size=size, stage=stage, face=face: lambda: face_mill(model_textile_mill(size, stage), face))()
    sprites["export_house_s"] = lambda: R.refit(model_export_house("done"), R.FACINGS["s"])
    sprites["export_house_building_s"] = lambda: R.refit(model_export_house("building"), R.FACINGS["s"])
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        for stage in ("done", "building"):
            sprites["it_firm%s%s_s" % (suffix, "_building" if stage == "building" else "")] = (
                lambda size=size, stage=stage: lambda: R.refit(model_it_office(size, stage), R.FACINGS["s"]))()
    sprites["mall_s"] = lambda: R.refit(model_mall(0, "done"), R.FACINGS["s"])   # one plot, its front to the highway: one way round
    sprites["mall_1_s"] = lambda: R.refit(model_mall(1, "done"), R.FACINGS["s"])   # the second floor goes up while the ground floor trades: no site of its own
    sprites["mall_building_s"] = lambda: R.refit(model_mall(0, "building"), R.FACINGS["s"])
    sprites["truck_company_s"] = lambda: R.refit(model_truck_depot("done"), R.FACINGS["s"])
    sprites["truck_company_building_s"] = lambda: R.refit(model_truck_depot("building"), R.FACINGS["s"])
    sprites["bus_company_s"] = lambda: R.refit(model_truck_depot("done", True), R.FACINGS["s"])
    sprites["bus_company_building_s"] = lambda: R.refit(model_truck_depot("building", True), R.FACINGS["s"])
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        sprites["dairy_farm%s_s" % suffix] = (lambda size=size: lambda: R.refit(model_dairy_farm(size, "done"), R.FACINGS["s"]))()
        sprites["dairy_farm%s_building_s" % suffix] = (lambda size=size: lambda: R.refit(model_dairy_farm(size, "building"), R.FACINGS["s"]))()
    sprites["private_clinic_s"] = lambda: R.refit(model_private_clinic("done"), R.FACINGS["s"])
    sprites["private_clinic_building_s"] = lambda: R.refit(model_private_clinic("building"), R.FACINGS["s"])
    for size in range(3):
        suffix = "" if size == 0 else "_%d" % size
        sprites["hotel%s_s" % suffix] = (lambda size=size: lambda: R.refit(model_hotel(size, "done"), R.FACINGS["s"]))()
        sprites["hotel%s_building_s" % suffix] = (lambda size=size: lambda: R.refit(model_hotel(size, "building"), R.FACINGS["s"]))()
    sprites["house_for_sale_sign"] = lambda: model_for_sale_sign()
    own = [n for n in sprites if n.startswith("rice_") or n.startswith("food_plant") or n.startswith("textile_mill") or n.startswith("mall") or n.startswith("it_firm") or n.startswith("export_house") or n.startswith("construction_firm") or n.startswith("truck_company") or n.startswith("bus_company") or n.startswith("hardware_store") or n.startswith("dairy_farm") or n.startswith("private_clinic") or n.startswith("hotel") or n == "house_for_sale_sign"]
    sprites["kiln_smoke"] = lambda: smoke("kilnSmoke", KILN_CHIMNEY, R.BUILDING_SCALE * R.MILL_SCALE,
                                          ((0.0, 0.026, 0.026), (0.008, 0.07, 0.036), (0.026, 0.118, 0.047), (0.054, 0.166, 0.056), (0.09, 0.206, 0.06)), 0.42, 190.0, 7)
    sprites["kitchen_smoke"] = lambda: smoke("kitchenSmoke", RESTAURANT_CHIMNEY, R.BUILDING_SCALE * R.VILLAGE_SCALE,
                                             ((0.0, 0.018, 0.016), (0.007, 0.048, 0.023), (0.022, 0.08, 0.029), (0.043, 0.108, 0.032)), 0.78, 120.0, 11)
    bases["kiln_smoke"] = bases["kitchen_smoke"] = None
    for n in own:
        bases[n] = None   # the mill is new: no recorded frame, each is framed to itself (as the estate's pieces)
    return sprites, bases
