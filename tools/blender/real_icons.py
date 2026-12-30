"""
US-285 (spec 033 §3.4): the UI icons, realistic, 256 x 256 each (the business icon 224).

  goods (33)       the real thing in the realistic scene's light, three-quarter view, a soft contact oval; processed goods in what
                   they are sold in (milk in the steel can, curd in a clay handi, atta, bran and feed in an open jute sack ...)
  objects (29)     rendered objects (a gold coin, the store's stacked sacks, savings' coins with a shoot, the business shopfront); the cattle full body from the map's own models (gap 4, A); the pump, borewell, drip, channel,
                   solar panel, trolley and sapling are the map's own pictures
  weather (7)      rendered weather, no disc (gap 1, B)
  stars (3)        rendered brass stars, no disc (gap 2, B): solid polished gold, faded pale matt brass, empty pressed in
  medallions (6)   enamel discs on a brass rim with the mark in relief; health a green cross on cream (gap 3, A: the red cross on white is
                   the protected Red Cross emblem); close; the Overlays button's layers (the 77th icon)

Run headless from the repository root:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/real_icons.py -- [names]
With no names every icon is rendered. FTC_ART_OUT sends the files somewhere else (a preview). Each row in sprites.json gets
"look": "material" (spec 033 AC-4), so render.py never overwrites it.
"""
import importlib.util
import json
import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
NAMES = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
sys.argv = [a for a in sys.argv if a != "--"][:1]   # render_real reads names after "--": none for it
_spec = importlib.util.spec_from_file_location("render_real", os.path.join(HERE, "render_real.py"))
RR = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(RR)

import bpy
import numpy as np
from mathutils import Matrix, Vector

R, S, A, B, F, T, C = RR.R, RR.S, RR.A, RR.B, RR.F, RR.T, RR.C
OUT = os.environ.get("FTC_ART_OUT") or RR.OUT
ICON_PX = 256
CAM = None


# ---------------------------------------------------------------- materials and parts

def M(name, hexv, rough=0.8, metal=0.0, grain=0.0, scale=200.0, coat=0.0):
    return A.surface("ic_" + name, hexv, rough=rough, metal=metal, grain=grain, grain_scale=scale, coat=coat)


def glow(m, hexv, strength):
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Emission Color"].default_value = R.srgb(hexv)
    bsdf.inputs["Emission Strength"].default_value = strength
    return m


def clear(m, amount, ior=1.33):
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Transmission Weight"].default_value = amount
    bsdf.inputs["IOR"].default_value = ior
    return m


def gold():
    return M("goldBright", 0xF2B226, 0.2, metal=1.0)


def gold_field():
    return M("goldField", 0xC88C1E, 0.45, metal=0.95, grain=0.05, scale=500)


def gold_coin(o, name, loc, r=0.035, tilt=(0.0, 0.0), rot_z=0.0):
    """A loose gold coin, lying (tilt tips it about x and y)."""
    m = Matrix.Translation(loc) @ Matrix.Rotation(rot_z, 4, "Z") @ Matrix.Rotation(tilt[0], 4, "X") @ Matrix.Rotation(tilt[1], 4, "Y")
    parts = [cyl(name, r, r, r * 0.18, (0, 0, 0), gold(), segs=48), cyl(name + "f", r * 0.84, r * 0.84, r * 0.19, (0, 0, 0), gold_field(), segs=48)]
    for q in parts:
        q.matrix_world = m @ q.matrix_world
    o += parts


def brass():
    return M("brassWarm", 0xE09A28, 0.28, metal=1.0, grain=0.04, scale=400)


cyl, box, ball = (lambda *a, **k: B.cyl(*a, **k)), (lambda *a, **k: B.box(*a, **k)), (lambda *a, **k: B.ball(*a, **k))


def lathe(name, profile, m, loc=(0, 0, 0), n=40, cap=True):
    """Turned round z: profile is [(radius, height)] from the foot up."""
    x, y, z = loc
    verts = [(x + r * math.cos(k * math.tau / n), y + r * math.sin(k * math.tau / n), z + h) for r, h in profile for k in range(n)]
    faces = [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(len(profile) - 1) for k in range(n)]
    if cap:
        faces.append(tuple(reversed(range(n))))
    return R.poly_mesh(name, verts, faces, m, smooth=True, outline=False)


def turned(objs, degrees):
    for o in objs:
        o.matrix_world = Matrix.Rotation(math.radians(degrees), 4, "Z") @ o.matrix_world
    return objs


def lean(objs, degrees):
    """Tips a model built standing along z towards the screen's right (world (1, 1, 0)), so a long thing lies across the square."""
    return R.turn(objs, Matrix.Rotation(math.radians(degrees), 4, Vector((-1, 1, 0)).normalized()))


def facing(objs, tilt=0.35):
    """Turns a model built lying in x-y (a coin's face up) to face the camera, tipped back a little to show its edge."""
    return R.turn(objs, R.facing_camera(tilt))


# ---------------------------------------------------------------- goods: fruit

def fruit_one(o, name, mat_name, loc, r, scale, rot=0.0, stalk=True, leaf=True):
    m = T.fruit(mat_name)
    obj = R.sphere(name, r, loc, m, scale=scale, segs=32, rings=20, outline=False)
    obj.matrix_world = Matrix.Translation(loc) @ Matrix.Rotation(rot, 4, "Y") @ Matrix.Translation(Vector(loc) * -1) @ obj.matrix_world
    o.append(obj)
    x, y, z = loc
    top = z + r * scale[2]
    if stalk:
        o.append(F.rod(name + "stalk", (x, y, top - r * 0.1), (x + r * 0.05, y, top + r * 0.22), r * 0.05, M("stalk", 0x5A4128, 0.7), segs=8))
    if leaf:
        b = R.Batch(name + "leaf")
        C.real_leaf(b, M("fruitLeaf", 0x3F7A2C, 0.55, grain=0.1, scale=300), x + r * 0.04, y, top + r * 0.12, r * 0.9, r * 0.38, 0.6, -0.35)
        o += b.objects()


def good_apple():
    o = []
    fruit_one(o, "a1", "apple", (0, 0, 0.06), 0.06, (1, 1, 0.92))
    fruit_one(o, "a2", "appleDeep", (0.09, -0.06, 0.05), 0.05, (1, 1, 0.92), leaf=False)
    return o


def good_mango():
    o = []
    fruit_one(o, "m1", "mango", (0, 0, 0.05), 0.05, (0.85, 0.75, 1.25), rot=0.5)
    fruit_one(o, "m2", "mangoBlush", (0.08, -0.06, 0.045), 0.045, (0.85, 0.75, 1.25), rot=-0.4, leaf=False)
    return o


def good_guava():
    o = []
    fruit_one(o, "g1", "guava", (0, 0, 0.055), 0.055, (1, 1, 1.05))
    fruit_one(o, "g2", "guavaPale", (0.085, -0.06, 0.045), 0.045, (1, 1, 1.05), leaf=False)
    return o


def good_papaya():
    o = []
    fruit_one(o, "p1", "papaya", (-0.03, 0.03, 0.055), 0.055, (0.8, 0.8, 1.5), rot=1.2, leaf=False)
    # a half, cut open: orange flesh and black seeds
    flesh, seed = M("papayaFlesh", 0xE0662A, 0.5, grain=0.08, scale=400), M("papayaSeed", 0x1E1A18, 0.3, coat=0.5)
    half = R.sphere("p2", 0.05, (0.08, -0.06, 0.035), T.fruit("papaya"), scale=(1.5, 0.8, 0.8), segs=32, rings=20, outline=False)
    o.append(half)
    o.append(R.sphere("p2cut", 0.05, (0.08, -0.06, 0.068), flesh, scale=(1.42, 0.74, 0.06), segs=32, rings=8, outline=False))
    b = R.Batch("papSeeds")
    rnd = random.Random(7)
    for _ in range(26):
        b.sphere(seed, 0.0045, Matrix.Translation((0.08 + rnd.uniform(-0.04, 0.04), -0.06 + rnd.uniform(-0.012, 0.012), 0.072)), segs=8, rings=5)
    o += b.objects()
    return o


def good_banana():
    """A hand of five curved fingers joined at the crown."""
    o = []
    m, tip = T.fruit("banana"), M("bananaTip", 0x3A2A18, 0.8)
    b = R.Batch("bananas")
    crown = Vector((-0.07, 0.0, 0.07))
    for i in range(5):
        spread = (i - 2) * 0.22
        pts = []
        for k in range(9):
            t = k / 8
            a = spread
            pts.append(crown + Vector((math.cos(a) * 0.16 * t, math.sin(a) * 0.16 * t, -0.06 * math.sin(t * math.pi * 0.8) + 0.03 * t * t)))
        for k in range(8):
            r = 0.016 * (0.6 + 0.4 * math.sin(math.pi * (k + 0.5) / 8) ** 0.5)
            F.stick(b, m, pts[k], pts[k + 1], r, r, segs=7)
        F.stick(b, tip, pts[-1], pts[-1] + (pts[-1] - pts[-2]) * 0.3, 0.005, 0.003, segs=6)
    o += b.objects()
    o.append(cyl("crown", 0.014, 0.016, 0.03, tuple(crown - Vector((0.012, 0, 0))), M("bananaCrown", 0x6E7A2A, 0.7), segs=12, rot=B.lie("x")))
    for ob in o:
        for poly in getattr(ob.data, "polygons", []):
            poly.use_smooth = True
    return o


# ---------------------------------------------------------------- goods: vegetables, grain and fodder

def good_potato():
    o = []
    rnd = random.Random(3)
    skin = M("potatoSkin", 0xA27A48, 0.9, grain=0.35, scale=90)
    eye = M("potatoEye", 0x6E4E2C, 0.9)
    for i, (x, y, z, r, rot) in enumerate(((0, 0, 0.04, 0.05, 0.4), (0.075, -0.05, 0.035, 0.042, -0.6), (-0.06, -0.06, 0.032, 0.038, 1.2))):
        p = R.sphere("pot%d" % i, r, (x, y, z), skin, scale=(1.3, 0.95, 0.78), segs=28, rings=16, outline=False)
        p.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rot, 4, "Z") @ Matrix.Translation((-x, -y, -z)) @ p.matrix_world
        disp = p.modifiers.new("lumpy", "DISPLACE")
        tex = bpy.data.textures.get("potatoLumps") or bpy.data.textures.new("potatoLumps", "CLOUDS")
        tex.noise_scale = 0.03
        disp.texture, disp.strength = tex, 0.008
        o.append(p)
        for k in range(3):
            a = rnd.uniform(0, math.tau)
            o.append(ball("eye", r * 0.07, (x + math.cos(a) * r * 0.9, y + math.sin(a) * r * 0.6, z + r * 0.45), eye, scale=(1, 1, 0.4)))
    return o


def good_radish():
    o = [lathe("mooli", [(0.0, -0.18), (0.006, -0.16), (0.014, -0.11), (0.022, -0.05), (0.027, 0.0), (0.028, 0.02), (0.022, 0.03)],
               M("mooli", 0xEEE9DC, 0.5, grain=0.12, scale=300, coat=0.2))]
    o.append(lathe("mooliTop", [(0.028, 0.0), (0.029, 0.02), (0.02, 0.034)], M("mooliTop", 0xA8C46A, 0.6), cap=True))
    b = R.Batch("radishLeaves")
    rnd = random.Random(5)
    ms = [M("radLeafA", 0x4E8A2E, 0.6, grain=0.1, scale=300), M("radLeafB", 0x3C7424, 0.6, grain=0.1, scale=300)]
    for i in range(7):
        a = i * math.tau / 7 + rnd.uniform(-0.2, 0.2)
        C.real_leaf(b, ms[i % 2], 0, 0, 0.03, rnd.uniform(0.12, 0.16), 0.045, a, -1.05 + rnd.uniform(-0.15, 0.15))
    o += b.objects()
    o = lean(o, 62)
    return o


def leafy_bunch(name, hexes, leaf_len, leaf_w, n, stem_hex=0x5E8A34, tie_hex=0xB4572E, red_stem=False, lacy=False):
    """A market bunch of greens: stems gathered by a tie, leaves fanning out above it, lying on its side."""
    rnd = random.Random(len(name) * 7)
    b = R.Batch(name)
    stem = M(name + "Stem", stem_hex, 0.7)
    ms = [M("%sLeaf%d" % (name, i), h, 0.55, grain=0.12, scale=300) for i, h in enumerate(hexes)]
    for i in range(n):
        a = rnd.uniform(-0.55, 0.55)
        e = rnd.uniform(0.2, 0.75)
        tip = Vector((math.sin(a) * 0.09, rnd.uniform(-0.03, 0.03), 0.10 + math.cos(a) * 0.08 * e))
        base = Vector((rnd.uniform(-0.006, 0.006), rnd.uniform(-0.006, 0.006), -0.05))
        F.stick(b, stem, base, tip, 0.0025, 0.0016, segs=5)
        for k in range(2 if lacy else 3):
            p = base + (tip - base) * rnd.uniform(0.55, 1.0)
            C.real_leaf(b, ms[(i + k) % len(ms)], p.x, p.y, p.z, leaf_len * rnd.uniform(0.75, 1.2), leaf_w, a * 2 + rnd.uniform(-1.2, 1.2) + (math.pi if k % 2 else 0),
                        rnd.uniform(-0.5, 0.4))
    o = b.objects()
    tie = M(name + "Tie", tie_hex, 0.9, grain=0.2, scale=600)
    o.append(cyl(name + "tie", 0.012, 0.012, 0.012, (0, 0, 0.0), tie, segs=16))
    return lean(o, 55)


def good_spinach():
    return leafy_bunch("spinach", (0x2F6A2A, 0x3E7E32, 0x285E24), 0.075, 0.05, 14)


def good_methi():
    return leafy_bunch("methi", (0x4C8C34, 0x5E9C3E), 0.028, 0.02, 26, lacy=False)


def good_amaranth():
    return leafy_bunch("amaranth", (0x8A2440, 0x6E8A30, 0xA0304C), 0.06, 0.034, 16, stem_hex=0x8A2A40)


def good_coriander():
    return leafy_bunch("coriander", (0x4C9038, 0x3C7C2E), 0.022, 0.024, 30, lacy=True)


def sheaf(name, stalk_hexes, n, length, head=None, tie_hex=0xB4572E, spread=0.3, leaf_hex=None):
    """A bundle tied in the middle, lying on its side: straw, fodder, sorghum, berseem, wheat."""
    rnd = random.Random(len(name) * 13)
    b = R.Batch(name)
    ms = [M("%sStalk%d" % (name, i), h, 0.75, grain=0.15, scale=500) for i, h in enumerate(stalk_hexes)]
    heads = []
    for i in range(n):
        a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1)) * 0.018
        mid = Vector((math.cos(a) * t, math.sin(a) * t, 0))
        fan = Vector((math.cos(a) * spread * t * 5, math.sin(a) * spread * t * 5, 0))
        top = mid + fan * length + Vector((0, 0, length * rnd.uniform(0.85, 1.0)))
        foot = mid - fan * length * 0.6 - Vector((0, 0, length * 0.55 * rnd.uniform(0.9, 1.0)))
        F.stick(b, ms[i % len(ms)], foot, top, 0.0022, 0.0016, segs=5)
        heads.append(top)
        if leaf_hex and i % 3 == 0:
            C.real_leaf(b, M(name + "Leaf", leaf_hex, 0.6, grain=0.1, scale=300), top.x, top.y, top.z - length * 0.4, length * 0.5, 0.012, a, rnd.uniform(-0.2, 0.6))
    if head:
        head(b, heads, rnd)
    o = b.objects()
    o.append(cyl(name + "tie", 0.022, 0.022, 0.014, (0, 0, 0.0), M(name + "Tie", tie_hex, 0.9, grain=0.25, scale=600), segs=20))
    return lean(o, 58)


def good_straw():
    return sheaf("straw", (0xE0C27A, 0xD2B068, 0xE8CF8E), 70, 0.12, spread=0.3)


def good_green_fodder():
    return sheaf("fodder", (0x5E9A3A, 0x4C8A30, 0x6EA844), 50, 0.12, leaf_hex=0x4E8E32, spread=0.45)


def good_sorghum():
    def heads(b, tops, rnd):
        m = [M("jowarHead", 0xB0603A, 0.85, grain=0.3, scale=600), M("jowarHead2", 0x9A4E2C, 0.85, grain=0.3, scale=600)]
        for top in tops[::4]:
            for _ in range(14):
                b.sphere(rnd.choice(m), 0.0038, Matrix.Translation(top + Vector((rnd.gauss(0, 0.006), rnd.gauss(0, 0.006), rnd.uniform(0, 0.028)))), segs=6, rings=4)
    return sheaf("sorghum", (0x6E9A40, 0x8AA850), 24, 0.13, head=heads, leaf_hex=0x5E8E38, spread=0.35)


def good_berseem():
    def heads(b, tops, rnd):
        w = M("berseemFlower", 0xEDE8D6, 0.7, grain=0.2, scale=600)
        for top in tops[::3]:
            for _ in range(10):
                b.sphere(w, 0.003, Matrix.Translation(top + Vector((rnd.gauss(0, 0.004), rnd.gauss(0, 0.004), rnd.uniform(0.0, 0.01)))), segs=6, rings=4)
        lm = [M("berseemLeaf", 0x4E9A36, 0.6, grain=0.1, scale=300), M("berseemLeaf2", 0x3C842C, 0.6, grain=0.1, scale=300)]
        for top in tops[1::2]:
            for k in range(3):
                C.real_leaf(b, lm[k % 2], top.x, top.y, top.z - 0.02, 0.022, 0.012, k * 2.1 + rnd.uniform(0, 1), rnd.uniform(-0.2, 0.5))
    return sheaf("berseem", (0x6AA048, 0x5A9040), 36, 0.11, head=heads, spread=0.45)


def good_wheat():
    def heads(b, tops, rnd):
        ear, awn = M("wheatEar", 0xC07E1E, 0.6, grain=0.2, scale=600), M("wheatAwn", 0xD8A848, 0.7)
        for top in tops:
            for j in range(8):
                for sd in (-1, 1):
                    p = top + Vector((sd * 0.0034, 0, 0.004 + j * 0.0052))
                    b.sphere(ear, 0.0058, Matrix.Translation(p), scale=(0.8, 0.7, 1.4), segs=7, rings=5)
                    F.stick(b, awn, p, p + Vector((sd * 0.005, 0, 0.016)), 0.0005, 0.0002, segs=3)
    return sheaf("wheat", (0xD9B25A, 0xE6C266, 0xC99A3E), 26, 0.12, head=heads, spread=0.9)


def good_maize():
    """A cob with its husk pulled back."""
    o = []
    kern = [M("kernel", 0xE8B02A, 0.45, coat=0.3), M("kernel2", 0xD89A1E, 0.45, coat=0.3)]
    b = R.Batch("cob")
    for j in range(22):
        t = j / 21
        z = -0.06 + t * 0.13
        r = 0.026 * (1 - 0.35 * t * t)
        for k in range(14):
            a = k * math.tau / 14 + (j % 2) * math.pi / 14
            b.sphere(kern[(j + k) % 2], 0.0062 * (1 - 0.3 * t), Matrix.Translation((math.cos(a) * r, math.sin(a) * r, z)) @ Matrix.Rotation(a, 4, "Z"),
                     scale=(0.7, 1.0, 0.85), segs=8, rings=5)
    o += b.objects()
    o.append(cyl("core", 0.022, 0.016, 0.13, (0, 0, 0.005), M("cobCore", 0xE6C070, 0.8), segs=16))
    h = R.Batch("husk")
    hm = [M("husk", 0x8AA848, 0.6, grain=0.15, scale=400), M("husk2", 0xA8B860, 0.6, grain=0.15, scale=400)]
    for i in range(5):
        C.real_leaf(h, hm[i % 2], 0, 0, -0.065, 0.13, 0.04, i * math.tau / 5, -1.25)
    o += h.objects()
    return lean(o, 58)


def good_okra():
    o = []
    m, cap = M("okra", 0x4E8A2A, 0.55, grain=0.15, scale=400), M("okraCap", 0x6E8A30, 0.7)
    for i, (x, y, a) in enumerate(((0, 0, 0.2), (0.035, -0.03, -0.3), (-0.035, -0.025, 0.6), (0.01, 0.035, -0.1))):
        pod = R.cylinder("pod%d" % i, 0.014, 0.002, 0.14, (0, 0, 0.07), m, segs=5, smooth=True, outline=False)
        cp = R.cylinder("cap%d" % i, 0.011, 0.014, 0.018, (0, 0, -0.006), cap, segs=10, smooth=True, outline=False)
        for ob in (pod, cp):
            ob.matrix_world = Matrix.Translation((x, y, 0.016)) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(math.radians(84), 4, "X") @ ob.matrix_world
            sub = ob.modifiers.new("smooth", "SUBSURF")
            sub.levels = sub.render_levels = 1
        o += [pod, cp]
    return o


def good_peas():
    o = []
    pod = M("peaPod", 0x5E9A36, 0.5, grain=0.1, scale=300)
    pea = M("pea", 0x7AB43E, 0.35, coat=0.4)
    # an open pod with peas in a row, and a closed one behind it
    for i, (y, open_) in enumerate(((0.0, True), (0.05, False))):
        shell = R.sphere("pod%d" % i, 0.05, (0, y, 0.012), pod, scale=(1.8, 0.5 if open_ else 0.42, 0.18 if open_ else 0.42), segs=32, rings=16, outline=False)
        o.append(shell)
        if open_:
            for k in range(6):
                o.append(ball("pea%d" % k, 0.0118, (-0.062 + k * 0.025, y, 0.025), pea, segs=16, rings=10))
    return turned(o, 40)


def bowl_of(name, grain_hex, size, n, bowl="brass", flat=0.55, shape=(1.2, 1.0, 0.55), extra=None):
    """A bowl heaped with grain, pulses or seed."""
    rnd = random.Random(len(name) * 11)
    bm = {"brass": brass(), "steel": B.steel(), "clay": M("bowlClay", 0x9A4A26, 0.85, grain=0.2, scale=200)}[bowl]
    o = [lathe(name + "bowl", [(0.045, 0.0), (0.06, 0.006), (0.085, 0.03), (0.1, 0.055), (0.104, 0.058), (0.098, 0.058), (0.082, 0.032), (0.0, 0.012)], bm, cap=False)]
    b = R.Batch(name)
    ms = [M(name + "G%d" % i, h, 0.7, grain=0.15, scale=600) for i, h in enumerate(grain_hex)]
    for _ in range(n):
        a, t = rnd.uniform(0, math.tau), math.sqrt(rnd.uniform(0, 1))
        zz = 0.05 + 0.04 * math.sqrt(max(0.0, 1 - t * t)) * rnd.uniform(0.85, 1.05)
        b.sphere(rnd.choice(ms), size * rnd.uniform(0.8, 1.2), Matrix.Translation((math.cos(a) * 0.09 * t, math.sin(a) * 0.09 * t, zz)) @ Matrix.Rotation(rnd.uniform(0, 6), 4, "Z"),
                 scale=shape, segs=6, rings=4)
    o += b.objects()
    o.append(R.sphere(name + "core", 0.088, (0, 0, 0.045), ms[0], scale=(1, 1, 0.42), segs=24, rings=12, outline=False))
    if extra:
        o += extra()
    return o


def good_rice():
    """Paddy: the grain in its golden husk (the good is named Paddy since US-304)."""
    return bowl_of("paddy", (0xD2AE52, 0xC49A3E, 0xDDBE6A), 0.0062, 520, shape=(2.0, 0.7, 0.55))


def good_rice_milled():
    return bowl_of("rice", (0xF2EEE2, 0xE6E0CE), 0.0062, 520, shape=(1.9, 0.75, 0.6))


def good_cloth():
    """Three lengths of folded cloth, stacked a little askew: indigo, madder and turmeric, each with its border."""
    o = []
    gold = M("clothBorder", 0xD9A93C, 0.6, grain=0.1, scale=500)
    for i, (hexv, turn) in enumerate(((0x2E4E86, 0.10), (0xA83A2C, -0.12), (0xD98A1E, 0.06))):
        m = M("cloth%d" % i, hexv, 0.92, grain=0.22, scale=520)
        rot = Matrix.Rotation(turn, 3, "Z")
        z = 0.019 + i * 0.036
        for k, dz in enumerate((-0.008, 0.008)):     # the two halves of the fold
            o.append(R.box("layer%d%d" % (i, k), (0.17, 0.12, 0.015), rot @ Vector((0.004 * k, 0, z + dz)), m, bevel=0.005, rot_z=turn))
        o.append(R.cylinder("fold%d" % i, 0.0155, 0.0155, 0.17, rot @ Vector((0, -0.056, z)), m, segs=20,
                            rot=rot @ Matrix.Rotation(math.radians(90), 3, "Y"), smooth=True))
        for x in (0.052, 0.066):                     # the border's two bands, over the top
            o.append(R.box("band%d%d" % (i, int(x * 1000)), (0.007, 0.114, 0.0025), rot @ Vector((x, 0.002, z + 0.0158)), gold, rot_z=turn))
    return o


def good_lentils():
    return bowl_of("lentils", (0xD8692E, 0xC85A24), 0.0075, 360, shape=(1.0, 1.0, 0.45))


def good_mustard():
    def sprig():
        b = R.Batch("mustardSprig")
        stem, flower = M("mustStem", 0x5E8A34, 0.7), glow(M("mustFlower", 0xE8C21E, 0.6), 0xE8C21E, 0.15)
        F.stick(b, stem, Vector((0.05, -0.06, 0.07)), Vector((0.12, -0.12, 0.15)), 0.002, 0.0015)
        rnd = random.Random(9)
        for _ in range(16):
            b.sphere(flower, 0.0055, Matrix.Translation((0.12 + rnd.gauss(0, 0.009), -0.12 + rnd.gauss(0, 0.009), 0.15 + rnd.gauss(0, 0.007))), scale=(1, 1, 0.6), segs=8, rings=5)
        return b.objects()
    return bowl_of("mustard", (0x4A2E1E, 0x6A3E22), 0.0048, 640, bowl="clay", shape=(1, 1, 1), extra=sprig)


def good_cotton():
    """A wicker basket's worth of raw cotton in a brass bowl: white locks heaped high, two bolls still in their burrs."""
    rnd = random.Random(352)
    lint = (M("cottonLint", 0xF2EEE4, 0.95, grain=0.12, scale=240), M("cottonLintShade", 0xDDD6C6, 0.95, grain=0.12, scale=240))
    burr = M("cottonBurr", 0x6A4228, 0.85)

    def heap():
        b = R.Batch("cottonHeap")
        for i in range(150):
            a, d = rnd.uniform(0, math.tau), 0.082 * math.sqrt(rnd.random())
            z = 0.060 + 0.062 * (1.0 - (d / 0.082) ** 2) * rnd.uniform(0.75, 1.0)
            b.sphere(lint[i % 2], rnd.uniform(0.011, 0.017), Matrix.Translation((math.cos(a) * d, math.sin(a) * d, z)), scale=(1, 1, 0.85), segs=9, rings=6)
        for a in (-1.1, -2.2):
            x, y = math.cos(a) * 0.118, math.sin(a) * 0.118
            for k in range(5):
                d = k * math.tau / 5
                b.cone(burr, 0.0065, 0.0008, 0.026, R.at(x + math.cos(d) * 0.010, y + math.sin(d) * 0.010, 0.004, tilt=0.75, tilt_dir=d + math.pi / 2), segs=4)
            for k in range(4):
                d = k * math.tau / 4
                b.sphere(lint[k % 2], 0.0125, Matrix.Translation((x + math.cos(d) * 0.009, y + math.sin(d) * 0.009, 0.020)), segs=9, rings=6)
        return b.objects()
    return bowl_of("cottonBase", (0xE8E2D4, 0xD8D0BE), 0.0060, 200, bowl="brass", shape=(1, 1, 1), extra=heap)


def good_cottonseed():
    return bowl_of("cottonseed", (0x5A4634, 0x8A7A66), 0.0062, 520, bowl="clay", shape=(1.45, 0.95, 0.9))


# ---------------------------------------------------------------- goods: processed, in what they are sold in

def good_milk():
    o = []
    B.milk_can(o, 0, 0, 0)
    return o


def good_curd():
    clay = M("handi", 0x9C4424, 0.85, grain=0.2, scale=120)
    o = [lathe("handi", [(0.0, 0.0), (0.05, 0.003), (0.085, 0.035), (0.095, 0.07), (0.085, 0.1), (0.07, 0.115), (0.074, 0.122), (0.077, 0.128), (0.068, 0.128)], clay, cap=False)]
    o.append(R.sphere("dahi", 0.068, (0, 0, 0.12), M("dahi", 0xF6F1E4, 0.45, grain=0.05, scale=200), scale=(1, 1, 0.12), segs=32, rings=10, outline=False))
    return o


def good_ghee():
    o = [lathe("lota", [(0.0, 0.0), (0.045, 0.002), (0.08, 0.04), (0.084, 0.07), (0.06, 0.105), (0.045, 0.118), (0.055, 0.13), (0.05, 0.132)], brass(), cap=False)]
    o.append(R.sphere("ghee", 0.047, (0, 0, 0.122), glow(M("ghee", 0xE8B840, 0.25, coat=0.6), 0xE8B840, 0.08), scale=(1, 1, 0.1), segs=32, rings=8, outline=False))
    o.append(cyl("spoon", 0.003, 0.003, 0.12, (0.02, 0, 0.15), B.steel(), segs=8, rot=Matrix.Rotation(0.5, 3, "Y")))
    return o


def good_chips():
    """A foil packet of chips: a puffed bag in red, crimped yellow at top and foot, a clear window, a few chips beside it."""
    o = []
    red, gold = M("chipsRed", 0xC8402F, 0.35, metal=0.25, coat=0.4), M("chipsGold", 0xE6B422, 0.4, metal=0.3)
    o.append(R.sphere("bag", 0.06, (0, 0, 0.085), red, scale=(1.0, 0.62, 1.4), segs=36, rings=16, outline=False))
    for z in (0.168, 0.002):
        o.append(box("crimp", (0.1, 0.016, 0.016), (0, 0, z + 0.008), gold, bevel=0.003))
    o.append(R.sphere("window", 0.03, (0, -0.034, 0.095), M("chipsWindow", 0xF3E3A0, 0.3, coat=0.6), scale=(1.0, 0.12, 1.15), segs=24, rings=10, outline=False))
    chip = M("chip", 0xE0B24A, 0.55)
    for k, (x, y, rot) in enumerate(((0.095, -0.03, 0.3), (0.115, 0.01, -0.5), (0.085, 0.03, 0.9))):
        o.append(cyl("chip%d" % k, 0.022, 0.022, 0.004, (x, y, 0.004 + 0.0045 * k), chip, segs=20, rot=Matrix.Rotation(rot * 0.2, 3, "X")))
    return o


def good_cornflakes():
    """A cereal box: yellow carton with a red band and a bowl of flakes pictured on it, flakes spilled in front."""
    o = []
    o.append(box("carton", (0.11, 0.045, 0.16), (0, 0, 0.08), M("flakesBox", 0xE6B422, 0.55), bevel=0.004))
    o.append(box("band", (0.112, 0.047, 0.026), (0, 0, 0.145), M("flakesBand", 0xC8402F, 0.5), bevel=0.002))
    o.append(R.sphere("pictBowl", 0.026, (0, -0.0235, 0.075), M("flakesBowl", 0xF3EBD6, 0.4), scale=(1.4, 0.08, 0.8), segs=24, rings=10, outline=False))
    o.append(R.sphere("pictFlakes", 0.021, (0, -0.0262, 0.086), M("flakesFlake", 0xD9A24A, 0.6), scale=(1.3, 0.08, 0.55), segs=24, rings=8, outline=False))
    flake = M("flake", 0xD9A24A, 0.6)
    for k, (x, y) in enumerate(((0.10, -0.045), (0.12, -0.02), (0.085, -0.015), (0.105, 0.012), (0.13, -0.045))):
        o.append(cyl("flake%d" % k, 0.011, 0.011, 0.003, (x, y, 0.0035), flake, segs=12, rot=Matrix.Rotation(0.4 * k, 3, "X")))
    return o


def good_fruit_pulp():
    """A carton of fruit pulp: a squared orange carton with a green leaf band and the fruit pictured; a half fruit in front."""
    o = []
    o.append(box("carton", (0.075, 0.05, 0.13), (0, 0, 0.065), M("pulpBox", 0xE8782A, 0.45, coat=0.3), bevel=0.003))
    o.append(box("gable", (0.075, 0.05, 0.012), (0, 0, 0.136), M("pulpTop", 0xF3E3A0, 0.4), bevel=0.002))
    o.append(box("leafBand", (0.077, 0.052, 0.022), (0, 0, 0.032), M("pulpLeaf", 0x4E8A38, 0.5), bevel=0.002))
    o.append(R.sphere("pictFruit", 0.024, (0, -0.0262, 0.085), M("pulpFruit", 0xF2B134, 0.4), scale=(1.0, 0.09, 1.0), segs=24, rings=10, outline=False))
    o.append(R.sphere("fruit", 0.03, (0.085, -0.02, 0.03), M("fruitSkin", 0xE6A22C, 0.5, coat=0.3), segs=24, rings=12, outline=False))
    o.append(R.sphere("fruitCut", 0.0285, (0.085, -0.0505, 0.03), M("fruitFlesh", 0xF28C28, 0.35, coat=0.5), scale=(0.97, 0.08, 0.97), segs=24, rings=8, outline=False))
    return o


def good_packed_milk():
    """A pouch of packed milk: a blue pillow bag with a white drop and band, crimped at the top."""
    o = []
    blue = M("pouchBlue", 0x3A6FB0, 0.3, coat=0.5)
    o.append(R.sphere("pouch", 0.06, (0, 0, 0.075), blue, scale=(1.1, 0.4, 1.2), segs=36, rings=16, outline=False))
    o.append(box("crimp", (0.11, 0.014, 0.014), (0, 0, 0.152), M("pouchCrimp", 0xDCE3E6, 0.4), bevel=0.002))
    o.append(R.sphere("drop", 0.026, (0, -0.0225, 0.078), M("pouchDrop", 0xF4F2EA, 0.3), scale=(0.8, 0.12, 1.15), segs=24, rings=10, outline=False))
    o.append(R.sphere("band", 0.05, (0, -0.0175, 0.03), M("pouchBand", 0xF4F2EA, 0.3), scale=(1.05, 0.1, 0.16), segs=24, rings=8, outline=False))
    return o


def plate(name, r):
    return lathe(name, [(0.0, 0.0), (r * 0.8, 0.0), (r, 0.006), (r * 1.02, 0.009), (r * 0.98, 0.009), (r * 0.78, 0.003), (0.0, 0.003)], B.steel(), n=48, cap=False)


def good_paneer():
    p = M("paneer", 0xF4EEDC, 0.6, grain=0.18, scale=500)
    return [plate("plate", 0.12), box("block", (0.15, 0.1, 0.055), (-0.015, 0.01, 0.033), p, bevel=0.006),
            box("cube", (0.035, 0.035, 0.035), (0.075, -0.05, 0.022), p, bevel=0.004, rot_z=0.5),
            box("cube2", (0.032, 0.032, 0.032), (0.035, -0.075, 0.021), p, bevel=0.004, rot_z=-0.3)]


def sack_of(name, hexv, seed):
    o = []
    B.open_sack(o, 0, 0, 0, 0.06, 0.09, hexv, seed)
    return o


def good_atta():
    return sack_of("atta", 0xE8DCC0, 11)


def good_bran():
    return sack_of("bran", 0xA8743E, 12)


def good_mustard_oil():
    """A 15 kg tin of mustard oil: yellow-painted tin, a screw cap, a wire handle, a painted band."""
    tin = M("oilTinPaint", 0xD9A62E, 0.5, metal=0.35, grain=0.1, scale=200)
    band = M("oilTinBand", 0x2F6B45, 0.55)
    o = [box("tin", (0.13, 0.13, 0.17), (0, 0, 0.085), tin, bevel=0.008),
         box("tinBand", (0.1325, 0.1325, 0.04), (0, 0, 0.085), band, bevel=0.006),
         cyl("tinNeck", 0.018, 0.018, 0.016, (0.03, 0.03, 0.178), B.steel(), segs=20),
         cyl("tinCap", 0.0195, 0.0195, 0.008, (0.03, 0.03, 0.19), F.iron(), segs=20)]
    o.append(F.rod("tinHandleL", (-0.03, 0.0, 0.17), (-0.03, 0.0, 0.205), 0.0035, F.iron(), segs=8))
    o.append(F.rod("tinHandleR", (-0.03 + 0.05, 0.0, 0.17), (-0.03 + 0.05, 0.0, 0.205), 0.0035, F.iron(), segs=8))
    o.append(F.rod("tinHandleTop", (-0.03, 0.0, 0.205), (0.02, 0.0, 0.205), 0.0035, F.iron(), segs=8))
    return o


def good_oil_cake():
    """Mustard cake: a jute sack of it, with two pressed cakes leaned in front."""
    o = sack_of("cake", 0x8A6A3A, 14)
    cake = M("pressCake", 0x4E3622, 0.95, grain=0.35, scale=300)
    for k in range(2):
        o.append(cyl("cake%d" % k, 0.05, 0.05, 0.014, (0.06 + k * 0.012, -0.075, 0.03 + k * 0.016), cake, segs=28, rot=Matrix.Rotation(math.radians(-70), 3, "X")))
    return o


def good_cattle_feed():
    return sack_of("feed", 0x8A6A3A, 13)


def good_rasgulla():
    o = []
    B.thaal(o, 0, 0, 0, 0.12, "rasgulla")
    return o


def good_atta_laddoo():
    o = []
    B.thaal(o, 0, 0, 0, 0.12, "laddoo")
    return o


def good_pav():
    o = []
    B.tray_of(o, "tray", 0, 0, 0, 3, 2, 0.06, 0.06, 0.03, 0xD08A44)
    return turned(o, 45)


def good_rusk():
    o = []
    crust, crumb = M("ruskCrust", 0xB87434, 0.75, grain=0.2, scale=400), M("ruskCrumb", 0xDCA864, 0.9, grain=0.35, scale=500)
    for i in range(6):
        y = (i - 2.5) * 0.022
        rot = Matrix.Rotation(math.radians(-14), 3, "X")
        o.append(box("slice%d" % i, (0.12, 0.016, 0.06), (0, y, 0.034), crust, bevel=0.007, rot=rot))
        o.append(box("crumb%d" % i, (0.108, 0.017, 0.048), (0, y - 0.0006, 0.034), crumb, rot=rot))
    return turned(o, 30)


# ---------------------------------------------------------------- objects

def animal(kind):
    return lambda: A.model_animal(kind, "stand")


def map_picture(name):
    return lambda: RR.smooth_plants(S.finish(RR.SPRITES[name]()))


def obj_bell():
    br = brass()
    o = [lathe("bell", [(0.0, 0.16), (0.02, 0.158), (0.035, 0.145), (0.045, 0.11), (0.055, 0.06), (0.075, 0.02), (0.085, 0.0), (0.08, -0.004), (0.06, 0.02), (0.045, 0.06),
                        (0.035, 0.11), (0.0, 0.13)], br, n=48, cap=False)]
    o.append(ball("clapper", 0.016, (0, 0, 0.005), M("bellIron", 0x3A3A3C, 0.5, metal=0.8)))
    o.append(R.sphere("loop", 0.018, (0, 0, 0.17), br, scale=(1, 0.4, 1), segs=20, rings=12, outline=False))
    return o


def obj_gear():
    st = M("gearSteel", 0x9AA0A6, 0.32, metal=0.9, grain=0.05, scale=400)
    n, r0, r1 = 10, 0.085, 0.105
    pts = []
    for i in range(n):
        for a, r in ((0.0, r0), (0.12, r1), (0.38, r1), (0.5, r0)):
            ang = (i + a) * math.tau / n
            pts.append((math.cos(ang) * r, math.sin(ang) * r))
    verts = [(x, y, z) for z in (0.0, 0.03) for x, y in pts]
    k = len(pts)
    faces = [tuple(range(k))[::-1], tuple(range(k, 2 * k))] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)]
    g = R.poly_mesh("gear", verts, faces, st, smooth=False, outline=False)
    bev = g.modifiers.new("bevel", "BEVEL")
    bev.width, bev.segments = 0.003, 2
    o = [g, cyl("hub", 0.035, 0.035, 0.04, (0, 0, 0.02), M("gearHub", 0x7A8086, 0.3, metal=0.9), segs=32),
         cyl("hole", 0.016, 0.016, 0.042, (0, 0, 0.02), M("gearHole", 0x2A2C2E, 0.6), segs=24)]
    return facing(o)


def obj_coin():
    """A gold coin (the owner, Preview 39): a polished rim and wheat sprig in relief on a satin field."""
    bright, field = gold(), gold_field()
    o = [cyl("coin", 0.1, 0.1, 0.02, (0, 0, 0), bright, segs=64), cyl("field", 0.084, 0.084, 0.021, (0, 0, 0), field, segs=64)]
    b = R.Batch("coinRelief")
    B.ring(b, bright, 0, 0, 0.0105, 0.072, 0.0025, axis="z", n=64)
    for i in range(6):
        for sd in (-1, 1):
            b.sphere(bright, 0.0125, Matrix.Translation((sd * 0.011, -0.03 + i * 0.015, 0.0105)) @ Matrix.Rotation(sd * -0.5, 4, "Z"), scale=(0.62, 1.35, 0.5), segs=10, rings=6)
    b.sphere(bright, 0.011, Matrix.Translation((0, 0.06, 0.0105)), scale=(0.62, 1.35, 0.5), segs=10, rings=6)
    o += b.objects()
    o.append(box("stem", (0.006, 0.06, 0.006), (0, -0.045, 0.0105), bright))
    return facing(o)


def basket_shell(k):
    cane, dark = M("cane", 0xB88A48, 0.85, grain=0.3, scale=500 / k), M("caneDark", 0x8E6430, 0.85, grain=0.3, scale=500 / k)
    o = [lathe("tokri", [(0.0, 0.0), (0.07 * k, 0.0), (0.1 * k, 0.04 * k), (0.12 * k, 0.075 * k), (0.122 * k, 0.08 * k), (0.0, 0.08 * k)], cane, n=48, cap=False)]
    b = R.Batch("weave")
    for i in range(5):
        B.ring(b, dark, 0, 0, (0.012 + i * 0.016) * k, (0.075 + i * 0.0105) * k, 0.003 * k, axis="z", n=40)
    B.ring(b, dark, 0, 0, 0.08 * k, 0.122 * k, 0.006 * k, axis="z", n=40)
    return o + b.objects()


def obj_basket():
    """A cane tokri of the stall's vegetables, at the map's own size so the vegetables are in proportion."""
    k = 0.4
    o = basket_shell(k)
    o.append(R.sphere("heap", 0.11 * k, (0, 0, 0.07 * k), M("basketIn", 0x6E4A2A, 0.9), scale=(1, 1, 0.3), segs=24, rings=10, outline=False))
    B.veg_heaps(o, 0, 0, 0.074 * k, 0.17 * k, 0.17 * k, 31)
    return o


def obj_compost():
    o = basket_shell(1.0)
    rnd = random.Random(41)
    b = R.Batch("compost")
    F.heap(b, rnd, [M("compost", 0x3E2818, 0.95, grain=0.3, scale=300), M("compost2", 0x5A3A22, 0.95, grain=0.3, scale=300)], 0, 0, 0.07, 0.11, 0.11, 0.05, 420, 0.009)
    F.loose(b, rnd, [M("compostStraw", 0xC9A050, 0.8)], 0, 0, 0.1, 0.08, 0.08, 18, 0.05, r=0.0016)
    return o + b.objects()


def paper(name, hexv=0xEFE4C8):
    return M(name, hexv, 0.85, grain=0.12, scale=300)


def obj_letter():
    pp = paper("envelope", 0xEDE2C4)
    o = [box("env", (0.2, 0.13, 0.006), (0, 0, 0.003), pp, bevel=0.002)]
    flap = R.poly_mesh("flap", [(-0.1, 0.065, 0.0065), (0.1, 0.065, 0.0065), (0, -0.01, 0.0065)], [(0, 2, 1)], paper("flap", 0xE2D4B0), outline=False)
    o.append(flap)
    o.append(R.sphere("seal", 0.022, (0, -0.008, 0.008), M("wax", 0xA82A20, 0.35, coat=0.6), scale=(1, 1, 0.3), segs=24, rings=10, outline=False))
    return facing(o, 0.5)


def scroll(name, ribbon_hex, seal):
    pp = paper(name + "Paper")
    o = [cyl(name, 0.03, 0.03, 0.18, (0, 0, 0), pp, segs=32, rot=B.lie("x"))]
    for s in (-1, 1):
        o.append(cyl(name + "end%d" % s, 0.031, 0.031, 0.004, (s * 0.09, 0, 0), paper(name + "End", 0xD8C8A0), segs=32, rot=B.lie("x")))
        o.append(cyl(name + "core%d" % s, 0.008, 0.008, 0.005, (s * 0.091, 0, 0), M("scrollCore", 0x8A6A40, 0.8), segs=16, rot=B.lie("x")))
    o.append(cyl(name + "ribbon", 0.0315, 0.0315, 0.016, (0.02, 0, 0), M(name + "Ribbon", ribbon_hex, 0.6, grain=0.1, scale=600), segs=32, rot=B.lie("x")))
    if seal:
        o.append(R.sphere(name + "seal", 0.016, (0.02, -0.03, 0.0), M("wax", 0xA82A20, 0.35, coat=0.6), scale=(1, 0.35, 1), segs=20, rings=10, outline=False))
    return turned(o, 40)


def obj_deed():
    return scroll("deed", 0xA82A20, True)


def obj_scroll():
    return scroll("scroll", 0x7A3A20, False)


def book(name, cover_hex, band_hex, title=True, thick=0.05):
    cover = M(name + "Cover", cover_hex, 0.75, grain=0.2, scale=400)
    pages = paper(name + "Pages", 0xF0E6CC)
    o = [box(name + "pages", (0.15, 0.2, thick - 0.006), (0.003, 0, thick / 2), pages),
         box(name + "front", (0.156, 0.206, 0.004), (0, 0, thick - 0.002), cover, bevel=0.0015),
         box(name + "back", (0.156, 0.206, 0.004), (0, 0, 0.002), cover, bevel=0.0015),
         box(name + "spine", (0.006, 0.206, thick), (-0.078, 0, thick / 2), cover, bevel=0.002)]
    if band_hex:
        o.append(box(name + "band", (0.158, 0.03, thick + 0.001), (0, 0.06, thick / 2), M(name + "Band", band_hex, 0.4, metal=0.6), bevel=0.0015))
    if title:
        o.append(box(name + "title", (0.08, 0.05, 0.001), (0.01, -0.02, thick + 0.0005), brass()))
    return turned(o, 20)


def obj_codex():
    return book("codex", 0x2E6A3E, None)


def obj_menu():
    """The bahi-khata: a red cloth ledger tied with a cord."""
    o = book("ledger", 0xA82A20, None, title=False, thick=0.06)
    o.append(cyl("cord", 0.0025, 0.0025, 0.2, (0, 0, 0.061), M("cord", 0xD8B860, 0.7), segs=8, rot=B.lie("y")))
    return turned(o, 0)


def obj_orders():
    o = []
    B.crate(o, 0, 0, 0, 0.16, 0.12, 0.08)
    B.veg_heaps(o, 0, 0, 0.07, 0.15, 0.11, 7)
    o.append(box("slip", (0.05, 0.07, 0.002), (0.06, -0.075, 0.07), paper("slip", 0xF6F0DE), rot=Matrix.Rotation(-0.5, 3, "X")))
    return turned(o, 10)


def obj_seed():
    cloth = M("seedCloth", 0xE0CFA4, 0.95, grain=0.25, scale=500)
    o = [lathe("seedBag", [(0.0, 0.0), (0.05, 0.002), (0.075, 0.03), (0.078, 0.06), (0.06, 0.1), (0.03, 0.125), (0.026, 0.14), (0.04, 0.16), (0.0, 0.165)], cloth)]
    o.append(cyl("seedTie", 0.029, 0.029, 0.01, (0, 0, 0.13), M("seedTie", 0xA84A28, 0.8), segs=20))
    rnd = random.Random(2)
    b = R.Batch("seeds")
    sm = M("seedGrain", 0xB8823C, 0.6, coat=0.2)
    for _ in range(14):
        b.sphere(sm, 0.0055, Matrix.Translation((rnd.uniform(0.04, 0.12), rnd.uniform(-0.1, -0.03), 0.004)), scale=(1.4, 0.9, 0.7), segs=8, rings=5)
    return o + b.objects()


def obj_drip():
    """A coil of black drip line with its green drippers, a drop of water falling from one."""
    pipe, dripper = M("dripPipe", 0x202022, 0.45, coat=0.3), M("dripper", 0x3E8A3A, 0.4, coat=0.3)
    b = R.Batch("coil")
    pts = []
    for k in range(121):
        a = k / 120 * math.tau * 2.25
        r = 0.09 - 0.012 * k / 120
        pts.append(Vector((math.cos(a) * r, math.sin(a) * r * 0.85, 0.008 + 0.008 * k / 120)))
    for k in range(120):
        F.stick(b, pipe, pts[k], pts[k + 1], 0.0075, 0.0075, segs=10)
    o = b.objects()
    for k in range(6, 120, 20):
        p = pts[k]
        o.append(ball("dripper%d" % k, 0.011, tuple(p + Vector((0, 0, 0.006))), dripper, scale=(1.2, 1.2, 0.8)))
    water = clear(M("drop", 0x7FB8E0, 0.05, coat=0.8), 0.6)
    p = pts[106]
    o.append(R.sphere("drop", 0.012, (p.x, p.y - 0.006, p.z - 0.022), water, scale=(1, 1, 1.35), segs=24, rings=14, outline=False))
    return o


def obj_fertiliser():
    bag = M("urea", 0xF2F0E8, 0.55, grain=0.08, scale=300)
    o = [box("bag", (0.13, 0.07, 0.19), (0, 0, 0.095), bag, bevel=0.022),
         box("band", (0.132, 0.072, 0.035), (0, 0, 0.12), M("ureaBand", 0x2F7A2C, 0.55), bevel=0.01),
         box("stitch", (0.12, 0.02, 0.006), (0, 0, 0.19), M("stitch", 0xD8D2C0, 0.8))]
    return turned(o, 45)


def obj_spray():
    tank = M("sprayTank", 0x2E6E9A, 0.35, coat=0.3)
    st = B.steel()
    o = [lathe("tank", [(0.0, 0.0), (0.05, 0.0), (0.055, 0.01), (0.055, 0.15), (0.045, 0.17), (0.0, 0.175)], tank)]
    o.append(cyl("cap", 0.022, 0.022, 0.016, (0, 0, 0.18), M("sprayCap", 0xD8D8D0, 0.5), segs=20))
    o.append(F.rod("pump", (0.0, 0.0, 0.18), (0.0, 0.0, 0.24), 0.005, st, segs=10))
    o.append(box("handle", (0.06, 0.01, 0.01), (0, 0, 0.245), st))
    o.append(F.rod("lance", (0.05, 0.0, 0.03), (0.17, 0.0, 0.15), 0.004, st, segs=10))
    o.append(F.rod("hose", (0.03, 0.0, 0.02), (0.06, 0.0, 0.03), 0.005, M("hose", 0x1E1E20, 0.7), segs=10))
    return turned(o, 45)


def obj_megaphone():
    tin = M("megaTin", 0xBEC4C8, 0.35, metal=0.8, grain=0.06, scale=400)
    o = [lathe("horn", [(0.012, 0.0), (0.02, 0.04), (0.04, 0.1), (0.075, 0.16), (0.08, 0.165), (0.074, 0.165)], tin, n=48, cap=False)]
    o.append(cyl("mouth", 0.014, 0.014, 0.04, (0, 0, -0.015), M("megaGrip", 0x2A2A2C, 0.6), segs=20))
    o.append(cyl("rim", 0.082, 0.082, 0.006, (0, 0, 0.165), M("megaRim", 0xA82A20, 0.5), segs=48))
    return lean(o, 75)


def obj_flame():
    """A clay diya with a burning wick: the fuel and fire icon."""
    clay = M("diya", 0xA04E28, 0.85, grain=0.15, scale=200)
    o = [lathe("diya", [(0.0, 0.0), (0.04, 0.0), (0.07, 0.02), (0.08, 0.035), (0.074, 0.036), (0.06, 0.024), (0.0, 0.018)], clay, n=48, cap=False)]
    o.append(R.sphere("oil", 0.062, (0, 0, 0.024), M("oil", 0x8A6A20, 0.1, coat=0.8), scale=(1, 1, 0.05), segs=32, rings=8, outline=False))
    fl = hot_lamp("flame", 0xFFD050, 0xF06A08, 1.2)
    core = lamp("flameCore", 0xFFCC40, 1.6)
    o.append(lathe("flame", [(0.0, 0.0), (0.018, 0.02), (0.02, 0.04), (0.014, 0.07), (0.006, 0.095), (0.0, 0.11)], fl, loc=(0.06, 0, 0.034)))
    o.append(lathe("flameCore", [(0.0, 0.0), (0.008, 0.012), (0.009, 0.025), (0.004, 0.045), (0.0, 0.055)], core, loc=(0.06, 0, 0.036)))
    return o


# ---------------------------------------------------------------- the owner's picks in Preview 39's second round: the store T2, savings S2, business B1

def savings_stack():
    """Savings (S2): two stacks of gold coins with a green shoot growing from the taller: money that grows."""
    o = []
    for i in range(6):
        gold_coin(o, "a%d" % i, (0.0 + (i % 2) * 0.002, 0.0, 0.004 + i * 0.0068), 0.04, rot_z=i * 0.7)
    for i in range(3):
        gold_coin(o, "b%d" % i, (0.075, -0.05, 0.004 + i * 0.0068), 0.035, rot_z=i)
    b = R.Batch("shoot")
    stem = M("shootStem", 0x4E8A2E, 0.6)
    F.stick(b, stem, Vector((0, 0, 0.044)), Vector((0.004, 0, 0.11)), 0.003, 0.0022, segs=8)
    lm = [M("shootLeaf", 0x3E8A2E, 0.5, grain=0.1, scale=300), M("shootLeaf2", 0x5AA03A, 0.5, grain=0.1, scale=300)]
    C.real_leaf(b, lm[0], 0.004, 0, 0.1, 0.05, 0.026, 0.4, -0.2)
    C.real_leaf(b, lm[1], 0.004, 0, 0.09, 0.045, 0.024, 0.4 + math.pi, -0.1)
    C.real_leaf(b, lm[0], 0.004, 0, 0.108, 0.035, 0.018, 2.0, 0.6)
    return o + b.objects()


def store_stack():
    """The store (T2): three jute sacks stacked, two lying side by side and one across them."""
    o = F.sack("s1", -0.018, 0.0, 0.0, 0.0) + F.sack("s2", 0.018, 0.0, 0.0, 0.0, 0xA98654) + F.sack("s3", 0.0, 0.0, 0.024, math.radians(90), 0xBE9B66)
    return turned(o, 35)


def business_shop():
    """Businesses (B1, the 78th icon): a little shopfront: a lime-washed front, a striped awning, a counter of jars and sacks."""
    lime = M("shopLime", 0xEAE0C8, 0.95, grain=0.1, scale=120)
    o = [box("body", (0.14, 0.09, 0.1), (0, 0.045, 0.05), lime, bevel=0.002),
         box("roof", (0.15, 0.1, 0.008), (0, 0.045, 0.104), M("shopRoof", 0x8A4A2A, 0.8), bevel=0.002),
         box("opening", (0.11, 0.004, 0.065), (0, -0.0005, 0.045), M("shopDark", 0x2A1A10, 1.0)),
         box("counter", (0.12, 0.022, 0.03), (0, -0.012, 0.015), F.wood(1), bevel=0.0015)]
    B.awning(o, -0.07, 0.07, 0.0, 0.098, 0.035, 0.02, M("awnRed", 0xB0301E, 0.9, grain=0.1, scale=500), M("awnCream", 0xF0E4C8, 0.9, grain=0.1, scale=500), strips=7)
    for i, (x, c) in enumerate(((-0.04, 0xE0A020), (-0.015, 0x6A8A2A), (0.01, 0xB04020))):
        B.glass_jar(o, x, -0.012, 0.03, 0.008, 0.02, fill=c)
    B.open_sack(o, 0.045, -0.012, 0.03, 0.011, 0.014, 0xE8DCC0, 3)
    return turned(o, 30)


# ---------------------------------------------------------------- weather (no disc)

def cloud(name, hexv, loc=(0, 0, 0), size=1.0, dark=False):
    m = M(name, hexv, 0.95, grain=0.15, scale=40)
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Subsurface Weight"].default_value = 0.0 if dark else 0.25
    bsdf.inputs["Subsurface Radius"].default_value = (0.05, 0.05, 0.05)
    o = []
    x0, y0, z0 = loc
    for i, (x, z, r) in enumerate(((-0.085, -0.01, 0.055), (-0.03, 0.035, 0.07), (0.035, 0.05, 0.075), (0.09, 0.0, 0.055), (0.0, -0.02, 0.06), (-0.05, -0.03, 0.045), (0.06, -0.03, 0.05))):
        s = R.sphere("%s%d" % (name, i), r * size, (x0 + x * size, y0, z0 + z * size), m, scale=(1, 0.8, 0.92), segs=40, rings=24, outline=False)
        tex = bpy.data.textures.get("cloudPuff") or bpy.data.textures.new("cloudPuff", "CLOUDS")
        tex.noise_scale = 0.025
        d = s.modifiers.new("puff", "DISPLACE")
        d.texture, d.strength = tex, 0.008 * size
        o.append(s)
    return o


def lamp(name, hexv, strength):
    """Light only, no lit surface: a bright saturated emitter keeps its colour under AgX where a bright surface turns pale."""
    return glow(M(name, 0x000000, 1.0), hexv, strength)


def hot_lamp(name, centre_hex, edge_hex, strength):
    """A glowing body: hot and pale where it faces you, deeper at its edge (a sun, a flame)."""
    m = lamp(name, edge_hex, strength)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.35
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value = R.srgb(centre_hex)
    mix.inputs[7].default_value = R.srgb(edge_hex)
    nt.links.new(lw.outputs["Facing"], mix.inputs[0])
    nt.links.new(mix.outputs[2], bsdf.inputs["Emission Color"])
    return m


def sun(name, hexv, loc=(0, 0, 0), r=0.07, strength=6.0, centre=0xFFE27A):
    m = hot_lamp(name, centre, hexv, strength)
    return [R.sphere(name, r, loc, m, segs=48, rings=24, outline=False)]


def to_screen(objs):
    """Weather is built in the x-z plane (x right, z up): turned to face the camera."""
    return R.turn(objs, Matrix.Rotation(math.radians(45), 4, "Z"))


def streaks(n, hexv, seed, x0, x1, z0, z1, length=0.035):
    m = M("rain%x" % hexv, hexv, 0.15, coat=0.6)
    clear(m, 0.35)
    rnd = random.Random(seed)
    b = R.Batch("rain")
    for i in range(n):
        x, z = x0 + (x1 - x0) * (i + rnd.uniform(0.1, 0.9)) / n, rnd.uniform(z0, z1)
        F.stick(b, m, Vector((x, 0.0, z)), Vector((x - length * 0.35, 0.0, z - length)), 0.0045, 0.0022, segs=8)
    o = b.objects()
    for ob in o:
        for poly in ob.data.polygons:
            poly.use_smooth = True
    return o


def bolt(name, scale=1.0, loc=(0, 0, 0)):
    pts = [(0.012, 0.0), (0.04, 0.0), (0.012, -0.05), (0.032, -0.05), (-0.02, -0.13), (-0.002, -0.07), (-0.022, -0.07)]
    x0, y0, z0 = loc
    verts = [(x0 + x * scale, y0 + d, z0 + z * scale) for d in (-0.006, 0.006) for x, z in pts]
    n = len(pts)
    faces = [tuple(range(n)), tuple(range(n, 2 * n))[::-1]] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    m = lamp(name, 0xFFC820, 1.3)
    return [R.poly_mesh(name, verts, faces, m, smooth=False, outline=False)]


def w_sun():
    return to_screen(sun("sun", 0xF08A00, r=0.075, strength=1.1))


def w_heatwave():
    o = sun("hot", 0xE04808, (0, 0, 0.07), r=0.065, strength=1.1, centre=0xFFB040)
    # parched earth below: pale clay broken into plates, the cracks dark between them
    rnd = random.Random(4)
    clay = [M("dry%d" % i, h, 1.0, grain=0.3, scale=150) for i, h in enumerate((0xC49460, 0xB88752, 0xCC9E6A))]
    o.append(R.sphere("bed", 0.12, (0, 0, -0.1), M("crack", 0x3A2414, 1.0), scale=(1, 0.45, 0.07), segs=40, rings=12, outline=False))
    for i in range(-4, 5):
        for j in range(-2, 3):
            x, y = i * 0.026 + rnd.uniform(-0.006, 0.006) + (j % 2) * 0.013, j * 0.022 + rnd.uniform(-0.005, 0.005)
            if (x / 0.115) ** 2 + (y / 0.05) ** 2 > 1:
                continue
            o.append(cyl("plate%d%d" % (i, j), 0.0135, 0.0125, 0.008, (x, y, -0.094 + rnd.uniform(-0.0015, 0.0015)), rnd.choice(clay), segs=rnd.choice((5, 6, 7)),
                         rot=Matrix.Rotation(rnd.uniform(0, 6), 3, "Z")))
    return to_screen(o)


def w_cloudy():
    return to_screen(sun("sunBehind", 0xF08A00, (0.05, 0.05, 0.06), r=0.055, strength=1.1) + cloud("cloudW", 0xE4E9EE, (-0.01, -0.02, -0.02)))


def w_rain():
    return to_screen(cloud("cloudR", 0xB8C0C8, (0, 0, 0.03)) + streaks(5, 0x5A8CC0, 1, -0.08, 0.08, -0.11, -0.06))


def w_heavy_rain():
    return to_screen(cloud("cloudH", 0x7E8892, (0, 0, 0.03), dark=True) + streaks(9, 0x4A7CB0, 2, -0.1, 0.1, -0.13, -0.05, 0.045))


def w_storm():
    return to_screen(cloud("cloudS", 0x5E6670, (0, 0, 0.03), dark=True) + bolt("bolt", 1.5, (0.01, -0.09, 0.0)))


def w_frost():
    """An ice crystal: six arms with branches, clear and frosted, facing the camera."""
    ice = M("ice", 0xBFDDF2, 0.12, coat=0.8)
    clear(ice, 0.55, 1.31)
    b = R.Batch("crystal")
    for k in range(6):
        a = k * math.tau / 6
        d = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((-d.y, d.x, 0))
        F.stick(b, ice, Vector((0, 0, 0)), d * 0.11, 0.007, 0.0045, segs=6)
        for t, l in ((0.45, 0.04), (0.72, 0.03)):
            p = d * 0.11 * t
            for s in (-1, 1):
                F.stick(b, ice, p, p + (d * 0.6 + side * s).normalized() * l, 0.0045, 0.002, segs=6)
    o = b.objects()
    o.append(cyl("hub", 0.022, 0.022, 0.012, (0, 0, 0), ice, segs=6))
    return facing(o, 0.0)


# ---------------------------------------------------------------- stars and medallions: plates facing the camera

def plate_obj(name, pts, extrude, bevel, z, mat, grow=0.0):
    """A filled outline extruded and bevelled, facing the camera (real_marks.py's plate, in units)."""
    if grow:
        cx = sum(p[0] for p in pts) / len(pts)
        cy = sum(p[1] for p in pts) / len(pts)
        pts = [(cx + (x - cx) * (1 + grow), cy + (y - cy) * (1 + grow)) for x, y in pts]
    area = sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts)))
    if area < 0:
        pts = list(reversed(pts))
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "2D"
    cu.fill_mode = "BOTH"
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for p, (x, y) in zip(sp.points, pts):
        p.co = (x, y, 0, 1)
    sp.use_cyclic_u = True
    cu.offset = -bevel
    cu.extrude = extrude
    cu.bevel_depth = bevel
    cu.bevel_resolution = 4
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(mat)
    ob.matrix_world = CAM.matrix_world.to_3x3().to_4x4() @ Matrix.Translation((0, 0, z))
    return ob


def meshed(objs):
    """Curves to meshes, so the frame can read their vertices."""
    out = []
    dg = bpy.context.evaluated_depsgraph_get()
    for ob in objs:
        if ob.type == "MESH":
            out.append(ob)
            continue
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
        nob = bpy.data.objects.new(ob.name + "_m", me)
        nob.matrix_world = ob.matrix_world.copy()
        bpy.context.scene.collection.objects.link(nob)
        for poly in me.polygons:
            poly.use_smooth = True
        bpy.data.objects.remove(ob)
        out.append(nob)
    return out


def circle(cx, cy, r, n=64):
    return [(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n)) for k in range(n)]


def star_pts(r=1.0, inner=0.45, cx=0.0, cy=0.0):
    return [(cx + (r if k % 2 == 0 else r * inner) * math.cos(math.pi / 2 + k * math.pi / 5), cy + (r if k % 2 == 0 else r * inner) * math.sin(math.pi / 2 + k * math.pi / 5))
            for k in range(10)]


def star(kind):
    def build():
        if kind == 2:
            m = M("starGold", 0xF0A818, 0.22, metal=1.0, coat=0.3)
            return meshed([plate_obj("star", star_pts(1.0), 0.06, 0.12, 0.0, m)])
        if kind == 1:
            m = M("starPale", 0xE6D2A0, 0.6, metal=0.35, grain=0.1, scale=6)
            return meshed([plate_obj("star", star_pts(1.0), 0.06, 0.12, 0.0, m)])
        rim = M("starEmptyRim", 0x9C8A6A, 0.5, metal=0.6)
        pit = M("starEmptyPit", 0x4A3E2E, 0.8, metal=0.2)
        return meshed([plate_obj("starRim", star_pts(1.0), 0.06, 0.1, 0.0, rim), plate_obj("starPit", star_pts(0.62), 0.02, 0.05, 0.1, pit)])
    return build


ENAMEL = {"happiness": 0xC86E10, "health": 0xF0E4C4, "population": 0x2A6E74, "shield": 0x2A4E7E, "close": 0xA82E1E, "overlays": 0x3A5E7E}
MARK = {"health": 0x2F7F24}


def mark_parts(kind):
    """The mark's outlines in a unit disc."""
    if kind == "health":   # two bars: a concave cross outline fills with a dark flipped face
        a, b = 0.17, 0.55
        return [[(-a, -b), (a, -b), (a, b), (-a, b)], [(-b, -a), (b, -a), (b, a), (-b, a)]]
    if kind == "close":
        bars = []
        for ang in (math.pi / 4, -math.pi / 4):
            c, s = math.cos(ang), math.sin(ang)
            bars.append([(x * c - y * s, x * s + y * c) for x, y in ((-0.55, -0.12), (0.55, -0.12), (0.55, 0.12), (-0.55, 0.12))])
        return bars
    if kind == "happiness":
        smile = [(0.42 * math.cos(a), 0.42 * math.sin(a) - 0.02) for a in [math.pi * (1.15 + 0.7 * k / 16) for k in range(17)]]
        smile += [(0.30 * math.cos(a), 0.30 * math.sin(a) + 0.04) for a in [math.pi * (1.85 - 0.7 * k / 16) for k in range(17)]]
        return [circle(-0.2, 0.2, 0.1, 24), circle(0.2, 0.2, 0.1, 24), smile]
    if kind == "population":
        out = []
        for cx, cy, s in ((-0.3, -0.08, 0.8), (0.3, -0.08, 0.8), (0.0, -0.14, 1.0)):
            out.append(circle(cx, cy + 0.34 * s, 0.13 * s, 28))
            out.append([(cx + 0.27 * s * math.cos(a), cy - 0.12 * s + 0.3 * s * math.sin(a)) for a in [math.pi * k / 20 for k in range(21)]])
        return out
    if kind == "shield":
        sh = [(-0.45, 0.42), (0.45, 0.42), (0.45, 0.0)] + [(0.45 * math.cos(a) , -0.0 + 0.6 * math.sin(a)) for a in [-math.pi * k / 20 for k in range(1, 20)]] + [(-0.45, 0.0)]
        return [sh]
    if kind == "overlays":
        def diamond(cy, w=0.55, h=0.3):
            return [(0, cy + h), (w, cy), (0, cy - h), (-w, cy)]
        return [diamond(-0.16), diamond(0.14)]
    raise KeyError(kind)


def medallion(kind):
    def build():
        rim = brass()
        face = M("enamel_" + kind, ENAMEL[kind], 0.3, coat=0.7)
        mark = M("mark_" + kind, MARK.get(kind, 0xF6EBD0), 0.4, coat=0.5)
        o = [plate_obj("rim", circle(0, 0, 1.0, 96), 0.08, 0.06, -0.05, rim), plate_obj("face", circle(0, 0, 0.86, 96), 0.08, 0.05, 0.0, face)]
        parts = mark_parts(kind)
        for i, part in enumerate(parts):
            if kind == "overlays" and i == 0:   # the lower layer drawn as an outline: a ring of the face colour inside it
                o.append(plate_obj("mark%d" % i, part, 0.04, 0.02, 0.08, mark))
                o.append(plate_obj("markIn%d" % i, [(x * 0.62, (y - (-0.16)) * 0.62 + (-0.16)) for x, y in part], 0.04, 0.015, 0.1, face))
                continue
            o.append(plate_obj("mark%d" % i, part, 0.04, 0.015, 0.16 + 0.02 * i, mark))
        if kind == "shield":
            tick = [(-0.22, 0.05), (-0.1, -0.07), (0.22, 0.25), (0.28, 0.17), (-0.1, -0.2), (-0.28, -0.01)]
            o.append(plate_obj("tick", tick, 0.03, 0.012, 0.22, face))
        return meshed(o)
    return build


# ---------------------------------------------------------------- the list

# ---------------------------------------------------------------- the mall's trades (US-354, spec 051 §3.2)

def placed(objs, x, y, z=0.0, k=1.0, rot=0.0):
    m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rot, 4, "Z") @ Matrix.Scale(k, 4)
    for o in objs:
        o.matrix_world = m @ o.matrix_world
    return objs


def trade_supermarket():
    """A red shopping basket of packets, a milk pouch and a cereal box, its two steel handles up."""
    red, dark = M("cartRed", 0xC23B2E, 0.45, coat=0.3), M("cartRedDark", 0x8E2A20, 0.5)
    o = [box("basketBase", (0.19, 0.12, 0.008), (0, 0, 0.004), dark, bevel=0.002)]
    for sy in (-1, 1):
        o.append(box("basketSide", (0.2, 0.005, 0.07), (0, sy * 0.062, 0.04), red, bevel=0.002))
        for i in range(8):
            o.append(box("basketSlot", (0.011, 0.0062, 0.034), (-0.077 + i * 0.022, sy * 0.062, 0.038), dark, bevel=0.002))
    for sx in (-1, 1):
        o.append(box("basketEnd", (0.005, 0.124, 0.07), (sx * 0.0985, 0, 0.04), red, bevel=0.002))
    for sy in (-1, 1):
        o.append(box("basketRim", (0.206, 0.009, 0.009), (0, sy * 0.063, 0.077), red, bevel=0.003))
    for sx in (-1, 1):
        o.append(box("basketRim", (0.009, 0.13, 0.009), (sx * 0.0995, 0, 0.0771), red, bevel=0.003))
    # a cereal box, a carton of pulp, a milk pouch, greens and two oranges
    def packet(name, size, x, y, rot, face_hex, band_hex):
        w, d, h = size
        return placed([box(name, size, (0, 0, h / 2), M(name, face_hex, 0.5), bevel=0.003), box(name + "Band", (w + 0.0015, d + 0.0015, h * 0.18), (0, 0, h * 0.82), M(name + "Band", band_hex, 0.5), bevel=0.002),
                       R.sphere(name + "Mark", w * 0.24, (0, -d / 2, h * 0.52), M(name + "Mark", 0xF6EBCF, 0.45), scale=(1, 0.08, 1), segs=24, rings=10, outline=False)], x, y, 0.01, 1.0, rot)
    o += packet("cereal", (0.07, 0.034, 0.135), -0.046, 0.024, -0.1, 0xE6B422, 0xC8402F) + packet("pulp", (0.048, 0.04, 0.115), 0.014, 0.02, 0.15, 0xE8782A, 0x4E8A38)
    o += packet("milk", (0.044, 0.03, 0.095), 0.066, 0.012, 0.3, 0x3A6FB0, 0xF4F2EA)
    greens = R.Batch("basketGreens")
    rnd = random.Random(5)
    for i in range(46):
        a = rnd.uniform(0, math.tau)
        greens.sphere([M("basketLeaf", 0x4E8A38, 0.85), M("basketLeaf2", 0x6FA544, 0.85)][i % 2], rnd.uniform(0.007, 0.011), Matrix.Translation((0.058 + math.cos(a) * 0.022, -0.036 + math.sin(a) * 0.012, 0.074 + rnd.uniform(0, 0.022))), scale=(1, 1, 0.6), segs=8, rings=5)
    o += greens.objects()
    for i in range(3):
        o.append(R.sphere("orange%d" % i, 0.02, (-0.066 + i * 0.037, -0.036, 0.077), M("basketOrange", 0xE8872A, 0.5, grain=0.1, scale=500), segs=20, rings=12, outline=False))
    return turned(o, -18)


def trade_food_court():
    """A steel thali: rice, dal, sabzi, curd and a folded roti."""
    o = [plate("thali", 0.125)]
    for (x, y, c, n) in ((-0.062, 0.05, 0xD9A02E, "dal"), (0.0, 0.078, 0x4E8A38, "sabzi"), (0.062, 0.05, 0xF1EBDD, "curd")):
        o.append(lathe(n + "Bowl", [(0.0, 0.004), (0.02, 0.004), (0.031, 0.03), (0.033, 0.031), (0.0, 0.0262)], B.steel(), n=36, cap=False))
        o[-1].matrix_world = Matrix.Translation((x, y, 0)) @ o[-1].matrix_world
        o.append(cyl(n, 0.0285, 0.0285, 0.003, (x, y, 0.0275), M(n, c, 0.45, grain=0.15, scale=300), segs=30))
    rice = R.Batch("riceHeap")
    F.heap(rice, random.Random(6), [M("thaliRice", 0xF5F0E2, 0.7), M("thaliRice2", 0xE9E1CC, 0.7)], 0.03, -0.045, 0.005, 0.046, 0.034, 0.03, 420, 0.0048)
    o += rice.objects()
    for i in range(2):
        o.append(R.sphere("roti%d" % i, 0.045, (-0.05, -0.04 + i * 0.012, 0.009 + i * 0.006), M("roti", 0xDDAE6A, 0.85, grain=0.35, scale=90), scale=(1, 0.8, 0.1), segs=30, rings=8, outline=False))
    return o


def trade_clothes():
    """A turmeric kurta with a madder border on a wooden hanger."""
    cloth_m, trim = M("kurta", 0xE0A12C, 0.85, grain=0.14, scale=600), M("kurtaTrim", 0xA8302A, 0.8, grain=0.1, scale=600)
    outline = [(-0.052, 0.0), (0.052, 0.0), (0.044, 0.105), (0.098, 0.062), (0.112, 0.088), (0.052, 0.158), (0.018, 0.168), (0.0, 0.148), (-0.018, 0.168), (-0.052, 0.158), (-0.112, 0.088), (-0.098, 0.062), (-0.044, 0.105)]
    def slab(name, pts, y0, y1, m):
        n = len(pts)
        verts = [(x, y0, z) for x, z in pts] + [(x, y1, z) for x, z in pts]
        faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
        return R.poly_mesh(name, verts, faces, m, outline=False)
    o = [slab("kurta", outline, -0.008, 0.008, cloth_m), box("hem", (0.105, 0.0175, 0.014), (0, 0, 0.008), trim, bevel=0.001),
         box("placket", (0.012, 0.0176, 0.062), (0, 0, 0.117), trim, bevel=0.001)]
    for i in range(3):
        o.append(R.sphere("button%d" % i, 0.0034, (0, -0.0095, 0.098 + i * 0.018), brass(), segs=12, rings=8, outline=False))
    for s in (-1, 1):
        o.append(box("cuff", (0.03, 0.0176, 0.011), (s * 0.105, 0, 0.0745), trim, rot=Matrix.Rotation(s * -1.08, 3, "Y")))
        o.append(F.rod("hanger", (0, 0.001, 0.18), (s * 0.055, 0.001, 0.157), 0.0042, F.wood(2), segs=10))
    o.append(F.rod("hook", (0, 0.001, 0.178), (0, 0.001, 0.2), 0.002, B.steel(), segs=8))
    o.append(F.rod("hookTop", (0, 0.001, 0.2), (0.012, 0.001, 0.207), 0.002, B.steel(), segs=8))
    return turned(o, 24)


def trade_phones():
    """A phone standing up with its screen lit, and its box beside it."""
    o = [box("phone", (0.082, 0.010, 0.162), (0, 0, 0.081), M("phoneBody", 0x23262B, 0.3, metal=0.3), bevel=0.008),
         box("screen", (0.073, 0.0024, 0.148), (0, -0.0052, 0.081), M("phoneScreen", 0x2E78B8, 0.12, coat=0.6), bevel=0.001)]
    for r in range(4):
        for c in range(3):
            hexv = (0xE6B422, 0x4E9A4A, 0xF1EBDD, 0xD9632E, 0x7A4FA0, 0x39B2C4)[(r * 2 + c) % 6]
            o.append(box("app%d%d" % (r, c), (0.0145, 0.0012, 0.0145), (-0.022 + c * 0.022, -0.0068, 0.045 + r * 0.025), M("app%x" % hexv, hexv, 0.35), bevel=0.0018))
    o.append(box("boxBase", (0.062, 0.095, 0.03), (0.09, 0.012, 0.015), M("phoneBox", 0xF0EADC, 0.6), bevel=0.002))
    o.append(box("boxBand", (0.0632, 0.02, 0.0308), (0.09, 0.012, 0.015), M("phoneBoxBand", 0xD9632E, 0.55), bevel=0.001))
    return turned(o, 22)


def trade_household():
    """A steel pressure cooker with a black handle, a brass lota and a ladle."""
    steel_m, black = B.steel(), M("bakelite", 0x211F1F, 0.4)
    o = [lathe("cooker", [(0.0, 0.0), (0.066, 0.0), (0.072, 0.008), (0.072, 0.082), (0.075, 0.087), (0.075, 0.092), (0.05, 0.106), (0.0, 0.11)], steel_m, n=60, cap=False),
         cyl("cookerBand", 0.0735, 0.0735, 0.004, (0, 0, 0.07), steel_m, segs=60), cyl("valve", 0.009, 0.011, 0.016, (0, 0, 0.117), steel_m, segs=20),
         cyl("valveCap", 0.0125, 0.0125, 0.007, (0, 0, 0.127), black, segs=20),
         box("handle", (0.105, 0.021, 0.015), (0.122, 0, 0.088), black, bevel=0.005), box("handleBack", (0.026, 0.02, 0.013), (-0.084, 0, 0.088), black, bevel=0.004)]
    lota = lathe("lota", [(0.0, 0.0), (0.02, 0.0), (0.036, 0.018), (0.036, 0.034), (0.02, 0.05), (0.024, 0.058), (0.028, 0.061), (0.0, 0.058)], brass(), n=48, cap=False)
    lota.matrix_world = Matrix.Translation((0.052, -0.098, 0)) @ lota.matrix_world
    return turned(o + [lota], 14)


def trade_shoes():
    """A pair of embroidered mojris, toes curled, tan leather soles with a madder upper and gold thread."""
    o = []
    leather, upper, gilt, lining = M("mojriSole", 0x8A5A30, 0.7, grain=0.2, scale=300), M("mojriUpper", 0xA8302A, 0.6, grain=0.12, scale=500), gold(), M("mojriIn", 0xC99A62, 0.85, grain=0.1, scale=300)
    length = ((-0.108, 0.005, 0.017), (-0.098, 0.014, 0.020), (-0.08, 0.024, 0.025), (-0.055, 0.032, 0.031), (-0.025, 0.035, 0.038), (0.01, 0.033, 0.042), (0.045, 0.030, 0.045), (0.075, 0.028, 0.049), (0.092, 0.021, 0.051), (0.102, 0.008, 0.050))
    n = 15
    def shoe():
        verts, faces = [], []
        for y, w, h in length:                              # half-round sections from toe to heel, the sides fuller than a circle
            for i in range(n):
                a = math.pi * i / (n - 1)
                c, q = math.cos(a), math.sin(a)
                verts.append((w * math.copysign(abs(c) ** 0.7, c), y, 0.007 + (h - 0.007) * q ** 0.8))
        for k in range(len(length) - 1):
            for i in range(n - 1):
                faces.append((k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i))
        faces += [tuple(range(n)), tuple(range(len(verts) - 1, len(verts) - n - 1, -1))]
        body = R.poly_mesh("mojri", verts, faces, upper, outline=False)
        for poly in body.data.polygons:
            poly.use_smooth = True
        edge = [(w + 0.0022, y) for y, w, _ in length] + [(-w - 0.0022, y) for y, w, _ in reversed(length)]
        m = len(edge)
        sole = R.poly_mesh("sole", [(x, y, 0.0085) for x, y in edge] + [(x, y, 0.0) for x, y in edge], [tuple(range(m)), tuple(range(2 * m - 1, m - 1, -1))] + [(i, m + i, m + (i + 1) % m, (i + 1) % m) for i in range(m)], leather, outline=False)
        parts = [body, sole]
        ring = [(math.cos(i * math.tau / 40) * 0.0235, 0.036 + math.sin(i * math.tau / 40) * 0.054) for i in range(40)]   # the opening: its lining, and a gold cord round it
        def top(y):
            return 0.0465 + (y - 0.036) * 0.07
        parts.append(R.poly_mesh("opening", [(x, y, top(y) + 0.0012) for x, y in ring], [tuple(range(40))], lining, outline=False))
        parts.append(R.poly_mesh("openingDeep", [(x * 0.72, 0.036 + (y - 0.036) * 0.78, top(y) + 0.0018) for x, y in ring], [tuple(range(40))], M("mojriDeep", 0x5A3A22, 0.95), outline=False))
        for i in range(40):
            (xa, ya), (xb, yb) = ring[i], ring[(i + 1) % 40]
            parts.append(F.rod("cord", (xa, ya, top(ya) + 0.0014), (xb, yb, top(yb) + 0.0014), 0.0021, gilt, segs=6))
        for r in range(3):                                  # gold thread fanned over the toe
            for i in range(5 - r):
                x = (i - (4 - r) / 2) * 0.0095
                y = -0.034 - r * 0.016 - abs(x) * -0.35
                w, h = 0.034 - r * 0.004, 0.0365 - r * 0.0048
                parts.append(R.sphere("thread", 0.0029, (x, y, 0.007 + (h - 0.007) * max(0.05, 1 - (abs(x) / w) ** (1 / 0.7) ) ** 0.4 + 0.0008), gilt, segs=10, rings=6, outline=False))
        for i in range(7):                                  # the curled toe
            a = i / 6 * 2.2
            parts.append(R.sphere("curl", 0.0062 - i * 0.0005, (0, -0.108 - math.sin(a) * 0.012, 0.018 + (1 - math.cos(a)) * 0.013), upper, segs=14, rings=8, outline=False))
        return parts
    o += placed(shoe(), -0.047, 0.0, 0.0, 1.0, 0.12) + placed(shoe(), 0.047, 0.014, 0.0, 1.0, -0.06)
    return turned(o, 32)


def trade_toys():
    """A painted wooden top standing by two story books."""
    o = placed(book("storyA", 0x2F6FA8, None, title=False, thick=0.03), 0.02, 0.03, 0.0, 0.85) + placed(book("storyB", 0xD9A02E, None, title=False, thick=0.026), 0.026, 0.034, 0.0256, 0.76, 0.35)
    prof = [(0.0, 0.0), (0.004, 0.006), (0.012, 0.02), (0.04, 0.05), (0.052, 0.068), (0.05, 0.08), (0.022, 0.094), (0.0085, 0.1), (0.0085, 0.122), (0.0, 0.124)]
    top = [lathe("top", prof, M("topRed", 0xC23B2E, 0.35, coat=0.6), n=60, cap=False)]
    for z, r, c in ((0.0595, 0.0478, 0xF2C230), (0.0685, 0.0528, 0x2F8A57), (0.077, 0.0515, 0xF2C230)):
        top.append(cyl("topBand", r, r, 0.0045, (0, 0, z), M("top%x" % c, c, 0.35, coat=0.6), segs=60))
    lean = Matrix.Translation((-0.09, -0.066, 0.0)) @ Matrix.Rotation(math.radians(13), 4, "Y")
    for q in top:
        q.matrix_world = lean @ q.matrix_world
    return o + top


def trade_salon():
    """A round brass hand mirror, a wooden comb and a jasmine string."""
    o = [cyl("mirrorRim", 0.066, 0.066, 0.009, (0, 0, 0.0045), brass(), segs=60), cyl("mirrorFace", 0.057, 0.057, 0.0102, (0, 0, 0.0045), M("mirrorFace", 0xBFD6DE, 0.05, metal=0.75), segs=60),
         box("mirrorHandle", (0.017, 0.095, 0.0085), (0, -0.108, 0.0045), brass(), bevel=0.004), R.sphere("mirrorKnob", 0.012, (0, -0.158, 0.0045), brass(), scale=(1, 1, 0.6), segs=20, rings=10, outline=False)]
    comb = [box("combBack", (0.13, 0.017, 0.007), (0, 0.016, 0.0035), F.wood(2), bevel=0.003)]
    for i in range(16):
        comb.append(box("combTooth", (0.0036, 0.036, 0.005), (-0.06 + i * 0.008, -0.008, 0.0035), F.wood(2)))
    o += placed(comb, 0.092, -0.06, 0.0, 1.0, 1.05)
    petal, green = M("jasmine", 0xF7F3E6, 0.6), M("jasmineLeaf", 0x4E8A38, 0.8)
    for i in range(13):
        a = 0.5 + i * 0.2
        x, y = math.cos(a) * 0.098, math.sin(a) * 0.088 - 0.004
        o.append(R.sphere("bud%d" % i, 0.0098, (x, y, 0.009), petal if i % 4 != 3 else green, scale=(1, 1, 0.85), segs=16, rings=10, outline=False))
    return facing(o, 0.62)


# ---------------------------------------------------------------- the share market's companies (US-357, spec 053 §3.1): enamel signboards

def rounded(w, h, r, cx=0.0, cy=0.0, n=8):
    pts = []
    for sx, sy, a0 in ((1, 1, 0.0), (-1, 1, 0.5), (-1, -1, 1.0), (1, -1, 1.5)):
        pts += [(cx + sx * (w - r) + r * math.cos(math.pi * (a0 + 0.5 * k / n)), cy + sy * (h - r) + r * math.sin(math.pi * (a0 + 0.5 * k / n))) for k in range(n + 1)]
    return pts


def ring_pts(cx, cy, r0, r1, a0, a1, n=20):
    """A piece of a ring between two angles (in turns)."""
    out = [(cx + r1 * math.cos(math.tau * (a0 + (a1 - a0) * k / n)), cy + r1 * math.sin(math.tau * (a0 + (a1 - a0) * k / n))) for k in range(n + 1)]
    return out + [(cx + r0 * math.cos(math.tau * (a1 - (a1 - a0) * k / n)), cy + r0 * math.sin(math.tau * (a1 - (a1 - a0) * k / n))) for k in range(n + 1)]


CREAM, YOLK, INK, MADDER = 0xF6EBD0, 0xF2B72A, 0x2C2A33, 0xC8432C
SIGN = {"salt": 0x1C7D7A, "power": 0x27408F, "foods": 0x4F7F2C, "lorries": 0xA93A24, "cement": 0x77604A, "cement2": 0x3E6470, "computers": 0x6D3F8A, "computers2": 0x2B5F9E}


def sign_marks(kind):
    """(outline, colour, height) for each piece of the relief, in a unit square."""
    if kind == "salt":      # a bar of soap and its bubbles
        return [(rounded(0.5, 0.27, 0.14, -0.05, -0.2), CREAM, 0), (rounded(0.33, 0.13, 0.08, -0.05, -0.2), 0xBFE0DA, 1), (circle(0.28, 0.33, 0.2, 40), CREAM, 0), (circle(-0.12, 0.38, 0.12, 32), CREAM, 0), (circle(0.23, 0.38, 0.06, 20), 0xBFE0DA, 1)]
    if kind == "power":     # a lamp with a bolt in it
        return [([(-0.09, 0.62), (0.34, 0.62), (0.1, 0.12), (0.38, 0.12), (-0.2, -0.64), (-0.04, -0.08), (-0.34, -0.08)], YOLK, 0)]
    if kind == "foods":     # a full thali
        return [(circle(0, 0, 0.6, 72), CREAM, 0), (circle(0, 0, 0.5, 64), 0xD8CBA6, 1), (circle(-0.2, 0.19, 0.17, 36), YOLK, 2), (circle(0.2, 0.19, 0.17, 36), MADDER, 2), (circle(0, -0.19, 0.22, 40), CREAM, 2)]
    if kind == "lorries":   # a wheel
        o = [(ring_pts(0, 0, 0.44, 0.62, k / 2, (k + 1) / 2, 36), CREAM, 0) for k in range(2)]
        for k in range(8):
            a, c = math.tau * k / 8, 0.05
            o.append(([(0.16 * math.cos(a) - c * math.sin(a), 0.16 * math.sin(a) + c * math.cos(a)), (0.46 * math.cos(a) - c * math.sin(a), 0.46 * math.sin(a) + c * math.cos(a)), (0.46 * math.cos(a) + c * math.sin(a), 0.46 * math.sin(a) - c * math.cos(a)), (0.16 * math.cos(a) + c * math.sin(a), 0.16 * math.sin(a) - c * math.cos(a))], YOLK, 0))
        return o + [(circle(0, 0, 0.2, 40), CREAM, 1)]
    if kind == "cement":    # a stepped foundation
        o = []
        for row, n in ((0, 4), (1, 3), (2, 2)):
            for i in range(n):
                o.append((rounded(0.14, 0.13, 0.03, (i - (n - 1) / 2) * 0.32, -0.36 + row * 0.31), CREAM if (i + row) % 2 == 0 else 0xE2CFA8, 0))
        return o
    if kind == "cement2":   # two pillars and a lintel
        return [(rounded(0.56, 0.1, 0.03, 0, 0.42), CREAM, 1), (rounded(0.56, 0.1, 0.03, 0, -0.48), CREAM, 1), (rounded(0.12, 0.42, 0.03, -0.32, -0.03), 0xE2CFA8, 0), (rounded(0.12, 0.42, 0.03, 0.32, -0.03), 0xE2CFA8, 0), (rounded(0.12, 0.42, 0.03, 0, -0.03), 0xE2CFA8, 0)]
    if kind == "computers":  # a screen on its stand
        return [(rounded(0.6, 0.42, 0.08, 0, 0.12), CREAM, 0), (rounded(0.48, 0.3, 0.04, 0, 0.12), INK, 1), (rounded(0.26, 0.045, 0.02, -0.14, 0.24), YOLK, 2), (rounded(0.18, 0.045, 0.02, -0.22, 0.08), 0x7FD0C0, 2), (rounded(0.09, 0.1, 0.02, 0, -0.38), CREAM, 0), (rounded(0.34, 0.06, 0.03, 0, -0.5), CREAM, 1)]
    if kind == "computers2":  # an abacus: three rods of beads
        o = [(rounded(0.62, 0.56, 0.08), CREAM, 0), (rounded(0.5, 0.44, 0.04), 0x24507F, 1)]
        for row, (y, k) in enumerate(((0.27, 1), (0.0, 3), (-0.27, 2))):
            o.append((rounded(0.5, 0.02, 0.01, 0, y), CREAM, 2))
            for i in range(4):
                x = -0.39 + i * 0.17 if i < k else 0.39 - (3 - i) * 0.17
                o.append((circle(x, y, 0.085, 24), (YOLK, MADDER, 0x7FD0C0)[row], 3))
        return o
    raise KeyError(kind)


def company(kind):
    def build():
        o = [plate_obj("rim", rounded(1.0, 1.0, 0.3), 0.08, 0.06, -0.05, brass()), plate_obj("face", rounded(0.86, 0.86, 0.22), 0.08, 0.05, 0.0, M("sign_" + kind, SIGN[kind], 0.3, coat=0.7))]
        for i, (pts, hexv, up) in enumerate(sign_marks(kind)):
            o.append(plate_obj("mark%d" % i, pts, 0.035, 0.014, 0.16 + 0.06 * up + 0.001 * i, M("sign%x" % hexv, hexv, 0.4, coat=0.5)))
        return meshed(o)
    return build


def obj_shares():
    """A share certificate: cream paper with a green line going up, a madder seal, and two gold coins."""
    o = [plate_obj("sheet", rounded(0.78, 1.0, 0.05), 0.02, 0.012, 0.0, paper("sharePaper")), plate_obj("band", rounded(0.62, 0.08, 0.03, 0, 0.74), 0.012, 0.006, 0.03, M("shareBand", 0x2F6E4A, 0.5))]
    line = [(-0.56, -0.3), (-0.26, 0.02), (-0.02, -0.16), (0.5, 0.42)]
    green = M("shareLine", 0x2F8A3C, 0.4, coat=0.4)
    for i in range(3):
        (xa, ya), (xb, yb) = line[i], line[i + 1]
        d = math.hypot(xb - xa, yb - ya)
        nx, ny = -(yb - ya) / d * 0.055, (xb - xa) / d * 0.055
        o.append(plate_obj("line%d" % i, [(xa + nx, ya + ny), (xb + nx, yb + ny), (xb - nx, yb - ny), (xa - nx, ya - ny)], 0.02, 0.01, 0.05, green))
    for i, (x, y) in enumerate(line):
        o.append(plate_obj("dot%d" % i, circle(x, y, 0.1, 28), 0.024, 0.012, 0.06, green))
    o += [plate_obj("seal", star_pts(0.24, 0.82, -0.38, -0.7), 0.03, 0.012, 0.05, M("shareSeal", MADDER, 0.45, coat=0.5)),
          plate_obj("coinA", circle(0.5, -0.7, 0.36, 64), 0.06, 0.03, 0.12, gold()), plate_obj("coinAf", circle(0.5, -0.7, 0.28, 64), 0.062, 0.03, 0.14, gold_field())]
    return meshed(o)


# ---------------------------------------------------------------- the City's title (US-165, spec 053 §3.4): five crests

CREST = {"weavers": 0xA6352C, "farms": 0xB06A1C, "learning": 0x27538F, "green": 0x2E7440, "trade": 0x5C3A80}


def shield_pts(k=1.0):
    top = [(-0.86 * k, 0.9 * k), (-0.42 * k, 0.8 * k), (0.0, 0.98 * k), (0.42 * k, 0.8 * k), (0.86 * k, 0.9 * k)]
    right = [(0.86 * k * math.cos(a) ** 0.6, (0.05 - 1.08 * math.sin(a)) * k) for a in [math.pi / 2 * i / 16 for i in range(16)]]
    return top + right + [(0.0, -1.03 * k)] + [(-x, y) for x, y in reversed(right)]


def leaf_pts(x, y, length, width, turn, n=14):
    c, q = math.cos(turn), math.sin(turn)
    side = [(length * i / n, width * math.sin(math.pi * (i / n) ** 0.85)) for i in range(n + 1)]
    return [(x + a * c - b * q, y + a * q + b * c) for a, b in side + [(a, -b) for a, b in reversed(side[1:-1])]]


def bar(xa, ya, xb, yb, w):
    d = math.hypot(xb - xa, yb - ya)
    nx, ny = -(yb - ya) / d * w, (xb - xa) / d * w
    return [(xa + nx, ya + ny), (xb + nx, yb + ny), (xb - nx, yb - ny), (xa - nx, ya - ny)]


def crest_marks(kind):
    if kind == "weavers":   # a woven square: threads over and under
        o = [(rounded(0.09, 0.5, 0.03, -0.36 + i * 0.24, 0.06), CREAM, 0) for i in range(4)]
        for r in range(4):
            for i in range(4):
                up = (i + r) % 2 == 0
                o.append((rounded(0.13, 0.09, 0.03, -0.36 + i * 0.24, 0.42 - r * 0.24), YOLK if up else CREAM, 1 if up else 0))
        return o
    if kind == "farms":     # an ear of wheat
        o = [(bar(0.0, -0.78, 0.0, 0.3, 0.035), CREAM, 0), (leaf_pts(0.0, 0.3, 0.42, 0.1, math.pi / 2), YOLK, 1)]
        for r in range(4):
            y = -0.22 + r * 0.17
            o += [(leaf_pts(0.03, y, 0.4, 0.1, math.pi * 0.3), YOLK, 1), (leaf_pts(-0.03, y, 0.4, 0.1, math.pi * 0.7), YOLK, 1)]
        return o + [(leaf_pts(0.0, -0.66, 0.5, 0.075, math.pi * 0.16), CREAM, 0), (leaf_pts(0.0, -0.66, 0.5, 0.075, math.pi * 0.84), CREAM, 0)]
    if kind == "learning":  # an open book
        page = lambda d: [(d * 0.03, 0.26), (d * 0.3, 0.4), (d * 0.64, 0.32), (d * 0.64, -0.34), (d * 0.3, -0.26), (d * 0.03, -0.42)]
        o = [([(d * x, y - 0.07) for x, y in ((0.0, 0.28), (0.68, 0.36), (0.68, -0.4), (0.0, -0.46))], YOLK, 0) for d in (1, -1)] + [(page(1), CREAM, 1), (page(-1), CREAM, 1)]
        for d in (1, -1):
            o += [(bar(d * 0.16, 0.2 - k * 0.17, d * 0.54, 0.24 - k * 0.17, 0.022), 0x7A6A54, 2) for k in range(3)]
        return o
    if kind == "green":     # a young plant
        return [(bar(0.0, -0.62, 0.0, 0.12, 0.05), CREAM, 0), (leaf_pts(0.0, -0.12, 0.74, 0.22, math.pi * 0.27), 0xBFE08A, 1), (leaf_pts(0.0, -0.12, 0.74, 0.22, math.pi * 0.73), CREAM, 1), (leaf_pts(0.0, 0.1, 0.56, 0.16, math.pi / 2), YOLK, 1)]
    if kind == "trade":     # a coin between two arrows
        def arrow(y, d):
            return [(-d * 0.6, y + 0.055), (d * 0.24, y + 0.055), (d * 0.24, y + 0.17), (d * 0.62, y), (d * 0.24, y - 0.17), (d * 0.24, y - 0.055), (-d * 0.6, y - 0.055)]
        return [(arrow(0.5, 1), CREAM, 0), (arrow(-0.42, -1), CREAM, 0), (circle(0, 0.04, 0.27, 48), YOLK, 1), (circle(0, 0.04, 0.19, 40), 0xD9962A, 2)]
    raise KeyError(kind)


def crest(kind):
    def build():
        o = [plate_obj("rim", shield_pts(1.08), 0.08, 0.05, -0.05, brass()), plate_obj("face", shield_pts(0.9), 0.08, 0.04, 0.0, M("crest_" + kind, CREST[kind], 0.3, coat=0.7))]
        for i, (pts, hexv, up) in enumerate(crest_marks(kind)):
            o.append(plate_obj("mark%d" % i, pts, 0.03, 0.012, 0.15 + 0.05 * up + 0.001 * i, M("crest%x" % hexv, hexv, 0.4, coat=0.5)))
        return meshed(o)
    return build


ICONS = {
    "icon_title_weavers": crest("weavers"), "icon_title_farms": crest("farms"), "icon_title_learning": crest("learning"), "icon_title_green": crest("green"), "icon_title_trade": crest("trade"),
    "icon_shares": obj_shares, "icon_company_salt": company("salt"), "icon_company_power": company("power"), "icon_company_foods": company("foods"), "icon_company_lorries": company("lorries"),
    "icon_company_cement": company("cement"), "icon_company_cement2": company("cement2"), "icon_company_computers": company("computers"), "icon_company_computers2": company("computers2"),
    "icon_trade_supermarket": trade_supermarket, "icon_trade_food_court": trade_food_court, "icon_trade_clothes": trade_clothes, "icon_trade_phones": trade_phones,
    "icon_trade_household": trade_household, "icon_trade_shoes": trade_shoes, "icon_trade_toys": trade_toys, "icon_trade_salon": trade_salon,
    # goods (33)
    "icon_good_amaranth": good_amaranth, "icon_good_apple": good_apple, "icon_good_atta": good_atta, "icon_good_atta_laddoo": good_atta_laddoo,
    "icon_good_banana": good_banana, "icon_good_berseem": good_berseem, "icon_good_bran": good_bran, "icon_good_cattle_feed": good_cattle_feed,
    "icon_good_cloth": good_cloth, "icon_good_cotton": good_cotton, "icon_good_cottonseed": good_cottonseed, "icon_good_coriander": good_coriander, "icon_good_curd": good_curd, "icon_good_ghee": good_ghee, "icon_good_green_fodder": good_green_fodder,
    "icon_good_guava": good_guava, "icon_good_lentils": good_lentils, "icon_good_maize": good_maize, "icon_good_mango": good_mango,
    "icon_good_methi": good_methi, "icon_good_milk": good_milk, "icon_good_mustard": good_mustard, "icon_good_okra": good_okra,
    "icon_good_paneer": good_paneer, "icon_good_papaya": good_papaya, "icon_good_pav": good_pav, "icon_good_peas": good_peas,
    "icon_good_potato": good_potato, "icon_good_radish": good_radish, "icon_good_rasgulla": good_rasgulla, "icon_good_rice": good_rice,
    "icon_good_chips": good_chips, "icon_good_cornflakes": good_cornflakes, "icon_good_fruit_pulp": good_fruit_pulp, "icon_good_packed_milk": good_packed_milk,
    "icon_good_rice_milled": good_rice_milled, "icon_good_mustard_oil": good_mustard_oil, "icon_good_oil_cake": good_oil_cake,
    "icon_good_rusk": good_rusk, "icon_good_sorghum": good_sorghum, "icon_good_spinach": good_spinach, "icon_good_straw": good_straw,
    "icon_good_wheat": good_wheat,
    # objects (28)
    "icon_animal_buffalo": animal("buffalo"), "icon_animal_bullock": animal("bullock"), "icon_animal_cow": animal("cow"),
    "icon_basket": obj_basket, "icon_bell": obj_bell, "icon_borewell": map_picture("tubewell"), "icon_cart": map_picture("tractor_trolley"),
    "icon_channel": map_picture("channel_gate"), "icon_codex": obj_codex, "icon_coin": obj_coin, "icon_compost": obj_compost, "icon_deed": obj_deed,
    "icon_drip": obj_drip, "icon_fertiliser": obj_fertiliser, "icon_flame": obj_flame, "icon_gear": obj_gear, "icon_letter": obj_letter,
    "icon_megaphone": obj_megaphone, "icon_menu": obj_menu, "icon_orders": obj_orders, "icon_pump": map_picture("well_pump"), "icon_sack": store_stack,
    "icon_sapling": map_picture("tree_mango_sapling"), "icon_savings": savings_stack, "icon_scroll": obj_scroll, "icon_seed": obj_seed,
    "icon_solar_panel": map_picture("solar_panel"), "icon_spray": obj_spray, "icon_business": business_shop,
    # weather (7), stars (3), medallions (6)
    "icon_weather_sun": w_sun, "icon_weather_heatwave": w_heatwave, "icon_weather_cloudy": w_cloudy, "icon_weather_rain": w_rain,
    "icon_weather_heavy_rain": w_heavy_rain, "icon_weather_storm": w_storm, "icon_weather_frost": w_frost,
    "icon_star_0": star(0), "icon_star_1": star(1), "icon_star_2": star(2),
    "icon_happiness": medallion("happiness"), "icon_health": medallion("health"), "icon_population": medallion("population"),
    "icon_shield": medallion("shield"), "icon_close": medallion("close"), "icon_overlays": medallion("overlays"),
}
SIZE = {"icon_business": 224}   # 78 icons within 6.8 MB: 77 at 256 and this one at 224 (spec 033 §3.4, US-285 gap 5, A)
NO_OVAL = ("icon_weather_", "icon_star_", "icon_happiness", "icon_health", "icon_population", "icon_shield", "icon_close", "icon_overlays", "icon_company_", "icon_title_")
# What is its own light renders with the Standard view transform: AgX pales a bright orange to peach (as the fire, real_effects.py).
OWN_LIGHT = ("icon_weather_sun", "icon_weather_heatwave", "icon_weather_cloudy", "icon_weather_storm", "icon_flame")
GLOWS = {"icon_weather_sun": (0xF7B52A, 0.9), "icon_weather_heatwave": (0xF06A1E, 0.9), "icon_weather_cloudy": (0xF7B52A, 0.5),
         "icon_weather_storm": (0xFFE070, 0.7), "icon_flame": (0xF5B040, 0.6)}


# ---------------------------------------------------------------- render

def blur(a, r):
    for _ in range(3):   # three box blurs ~ a gaussian
        for axis in (0, 1):
            c = np.cumsum(np.pad(a, [(r + 1, r) if k == axis else (0, 0) for k in range(2)], mode="constant"), axis=axis)
            a = (np.take(c, range(2 * r + 1, c.shape[axis]), axis=axis) - np.take(c, range(0, c.shape[axis] - 2 * r - 1), axis=axis)) / (2 * r + 1)
    return a


def post(path, oval, glow_spec):
    """The contact oval under a good or object; a soft glow around what burns or shines (behind it)."""
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)   # rows from the bottom up, linear, straight alpha
    a = px[:, :, 3].copy()
    add_a = np.zeros_like(a)
    add_c = np.zeros((h, w, 3), dtype=np.float32)
    if oval:
        rows = np.where(a.max(axis=1) > 0.5)[0]
        foot = rows.min()
        band = a[foot:foot + max(4, h // 14), :] > 0.5
        cols = np.where(band.any(axis=0))[0]
        cx, rx = (cols.min() + cols.max()) / 2, max(10.0, (cols.max() - cols.min()) * 0.62)
        ry = max(5.0, rx * 0.2)
        yy, xx = np.mgrid[0:h, 0:w]
        d = ((xx - cx) / rx) ** 2 + ((yy - foot - ry * 0.2) / ry) ** 2
        add_a = 0.32 * np.clip(1.0 - d, 0.0, 1.0) ** 1.5
        add_c[:] = (0.03, 0.02, 0.012)
    if glow_spec:
        hexv, k = glow_spec
        lum = px[:, :, :3].max(axis=2) * a
        hot = np.clip((lum - 0.55) / 0.4, 0, 1)
        g = blur(hot, 9) * k * 1.6
        g = np.clip(g, 0, 0.85)
        col = np.array(R.srgb(hexv)[:3], dtype=np.float32)
        add_c = add_c * add_a[:, :, None] / np.maximum(add_a + g, 1e-6)[:, :, None] + col * (g / np.maximum(add_a + g, 1e-6))[:, :, None]
        add_a = np.clip(add_a + g, 0, 1)
    out_a = a + add_a * (1 - a)
    for c in range(3):
        px[:, :, c] = np.where(out_a > 1e-6, (px[:, :, c] * a + add_c[:, :, c] * add_a * (1 - a)) / np.maximum(out_a, 1e-6), 0)
    px[:, :, 3] = out_a
    img.pixels[:] = px.ravel()
    img.filepath_raw = path
    img.save()
    bpy.data.images.remove(img)


def render_icon(name):
    global CAM
    sc, cam = RR.start()
    CAM = cam
    bpy.context.view_layer.update()   # the camera's matrix is stale until the scene updates
    R.OUT_DIR = OUT
    if name in OWN_LIGHT:
        sc.view_settings.view_transform = "Standard"
        sc.view_settings.look = "None"
    objs = S.finish(ICONS[name]())
    R.ICON_PX = SIZE.get(name, ICON_PX)
    info = R.frame_icon(sc, cam, name, objs)
    R.ICON_PX = ICON_PX
    post(os.path.join(OUT, name + ".png"), not name.startswith(NO_OVAL), GLOWS.get(name))
    info.update({"name": name, "look": "material"})
    return info


def main():
    names = NAMES or sorted(ICONS)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "sprites.json")
    data = json.load(open(path)) if os.path.exists(path) else {"pixelsPerUnit": 1056, "sprites": []}
    manifest = {s["name"]: s for s in data["sprites"]}
    for name in names:
        manifest[name] = render_icon(name)
        print("rendered", name)
    data["sprites"] = [manifest[k] for k in sorted(manifest)]
    with open(path, "w") as f:
        json.dump(data, f, indent=1)
        f.write("\n")


main()
