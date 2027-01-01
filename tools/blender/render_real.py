"""
Spec 032 (the realistic valley): the game's sprites rendered realistic at 8x. No baked shadows (the owner, 2026-11-27, after the device check: ADR 0183).

US-283 (the device check) rendered the family house (4 facings), here, and its wheat acre, now in real_crops.py with the other crops
(US-274). The people and portraits are in real_people.py (US-276), the animals, vehicles and machines in real_animals.py (US-277).
Later stories add their categories to SPRITES below.

Run headless from the repository root:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/render_real.py -- [names]
With no names every sprite here is rendered. Output: unity/FarmToCity/Assets/Resources/Art/Blender/<name>.png
and an entry for each in sprites.json carrying its own `ppu` (the manifest's global pixelsPerUnit stays today's until every sprite is
re-rendered: then it becomes 1,056 and the per-sprite field goes). FTC_ART_OUT sends the files somewhere else (a preview).
"""
import importlib.util
import json
import math
import os
import random
import sys

os.environ["FTC_SCALE"] = "8"   # render.py reads it at import: 1,056 px an acre (spec 032 §3.2)

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
_spec = importlib.util.spec_from_file_location("samples", os.path.join(HERE, "samples.py"))
S = importlib.util.module_from_spec(_spec)
sys.modules["samples"] = S
_spec.loader.exec_module(S)
R = S.R
_gspec = importlib.util.spec_from_file_location("real_ground", os.path.join(HERE, "real_ground.py"))
G = importlib.util.module_from_spec(_gspec)
sys.modules["real_ground"] = G
_gspec.loader.exec_module(G)
_cspec = importlib.util.spec_from_file_location("real_crops", os.path.join(HERE, "real_crops.py"))
C = importlib.util.module_from_spec(_cspec)
sys.modules["real_crops"] = C
_cspec.loader.exec_module(C)
_tspec = importlib.util.spec_from_file_location("real_trees", os.path.join(HERE, "real_trees.py"))
T = importlib.util.module_from_spec(_tspec)
sys.modules["real_trees"] = T
_tspec.loader.exec_module(T)
_aspec = importlib.util.spec_from_file_location("real_animals", os.path.join(HERE, "real_animals.py"))
A = importlib.util.module_from_spec(_aspec)
sys.modules["real_animals"] = A
_aspec.loader.exec_module(A)
_pspec = importlib.util.spec_from_file_location("real_people", os.path.join(HERE, "real_people.py"))
P = importlib.util.module_from_spec(_pspec)
sys.modules["real_people"] = P
_pspec.loader.exec_module(P)

OUT = os.environ.get("FTC_ART_OUT") or os.path.join(HERE, "..", "..", "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender")
R.OUT_DIR = OUT
S.OUT = OUT
PPU = 132 * R.SCALE
SUN_ELEVATION = 60.0     # degrees (spec 032 §3.1); azimuth as the game's other art


# ---------------------------------------------------------------- the scene

def start():
    """The realistic scene (Cycles, AgX, soft sun and sky) with the sun at 60 degrees."""
    sc, cam = S.start("real")
    G.reset()
    G.install(R)
    _real_toon = R.toon

    def toon(name, hexv, soft=False):
        """The edge tiles' tops (`flatgrass` ...) are the ground's seamless terrain; everything else is the sample's physically based material."""
        for kind in ("grass", "earth", "soil", "road", "paved"):
            if name == "flat" + kind:
                return G.top_material("grass" if kind in ("road", "paved") else kind, hexv)
        if name == "ridge":
            return G.top_material("ridge", hexv)
        if name in PATCHES:
            return G.patch_material(hexv)
        return _real_toon(name, hexv, soft)

    R.toon = toon

    # Bare patches overlap on the lawn; two coplanar tops make Cycles render the overlap black. Each disc of a batch gets its own tiny step (0.4 mm of an acre's width).
    plain_cone = getattr(R.Batch.cone, "plain", R.Batch.cone)
    steps = {"n": 0}

    def cone(self, mat, r1, r2, depth, m, segs=5):
        if mat.name.startswith("real_patch"):
            steps["n"] += 1
            m = R.Matrix.Translation((0, 0, 0.0004 * (steps["n"] % 40))) @ m
        plain_cone(self, mat, r1, r2, depth, m, segs)

    cone.plain = plain_cone
    R.Batch.cone = cone

    # Furrows: 18 mm ridges leave grooves so deep and narrow that the sky light never reaches them and they render black; a shallower ridge keeps them brown.
    def soil_ridges(b, top_z=0.003):
        for x in R.RIDGE_X:
            b.box(R.toon("ridge", R.SOIL_RIDGE), (0.075, 0.94, 0.010), R.Matrix.Translation((x, 0, top_z + 0.005)))

    R.soil_ridges = soil_ridges
    sun = next(o for o in bpy.data.objects if o.type == "LIGHT")
    horizontal = math.hypot(-0.35, -1.0)
    to_light = Vector((-0.35, -1.0, horizontal * math.tan(math.radians(SUN_ELEVATION)))).normalized()
    sun.rotation_euler = to_light.to_track_quat("Z", "Y").to_euler()
    return sc, cam


# ---------------------------------------------------------------- the subjects

def house(facing):
    objs = S.subject_house_detail()
    return R.refit(objs, R.FACINGS[facing])


def clump(b, rnd, x, y, stage, mats):
    """One clump of wheat at a growth stage: blades (g1, g2), green stalks with green ears (g3) or the ripe clump of the sample (ready)."""
    if stage == "ready":
        return S.wheat_clump(b, rnd, x, y, mats["ripe"])
    green, deep = mats["green"], mats["deep"]
    if stage in ("g1", "g2"):
        h = 0.045 if stage == "g1" else 0.085
        n = 9 if stage == "g1" else 16
        for k in range(n):
            a = k * math.tau / n + rnd.uniform(-0.3, 0.3)
            b.cone(green[k % 2], 0.0045, 0.0, h * rnd.uniform(0.8, 1.2), R.at(x + math.cos(a) * 0.004, y + math.sin(a) * 0.004, 0.02, tilt=0.38 + rnd.uniform(-0.1, 0.1), tilt_dir=a), segs=3)
        return
    for k in range(12):   # g3: tall green stalks, the ears in the boot
        a = k * math.tau / 12 + rnd.uniform(-0.4, 0.4)
        h = rnd.uniform(0.100, 0.135)
        m = R.at(x + math.cos(a) * 0.008, y + math.sin(a) * 0.008, 0.02, tilt=rnd.uniform(0.06, 0.2), tilt_dir=a * 0.3 + 0.8)
        b.cone(green[k % 2], 0.0030, 0.0020, h, m, segs=4)
        ear = mats["ear_green"]
        top = m @ Matrix.Translation((0, 0, h))
        for j in range(5):
            b.sphere(ear, 0.0055, top @ Matrix.Translation((0.0028 * (1 if j % 2 else -1), 0, 0.004 + j * 0.0045)), scale=(0.8, 0.7, 1.45), segs=6, rings=4)
    for k in range(5):
        a = rnd.uniform(0, math.tau)
        R.leaf(b, deep[k % 2], x, y, 0.03 + rnd.uniform(0, 0.04), rnd.uniform(0.05, 0.07), 0.007, a, rnd.uniform(-0.2, 0.35))


def wheat_mats(toon):
    """The wheat's materials, in the colours approved at the device check."""
    return {
        "ripe": ([toon("wheatStalkA", 0xD9B25A), toon("wheatStalkB", 0xE6C266), toon("wheatStalkC", 0xC99A3E)],
                 [toon("wheatEarA", 0xE0A12E), toon("wheatEarB", 0xF0BE48), toon("wheatEarC", 0xCC8A22)],
                 [toon("wheatLeafA", 0xBFA35C), toon("wheatLeafB", 0xA88E48)], toon("wheatAwn", 0xE2B455)),
        "green": [toon("wheatGreenA", 0x7CBF45), toon("wheatGreenB", 0x5FA238)],
        "deep": [toon("wheatDeepA", 0x5FA238), toon("wheatDeepB", 0x4C8C2E)],
        "ear_green": toon("wheatEarGreen", 0xA8CF5A),
    }


SPRITES = {"family_house_s": lambda: house("s")}   # your families' houses face south on every plot (US-278)


# ---------------------------------------------------------------- the ground and boundaries (US-273): today's models, realistic

GROUND_PREFIXES = ("bund", "corner", "edge", "fence", "grass", "ground", "hedge", "hill", "scrub", "street")
for _n in sorted(R.SPRITES):
    if _n.startswith(GROUND_PREFIXES):
        SPRITES[_n] = R.SPRITES[_n]


# Patterns for the ground sprites' own materials (the sample's table in samples.py has none for them): checked before the sample's, first match wins.
S.PATTERNS[:0] = [
    ("bundtop", ("grass", 110, 0.30)), ("bundworntop", ("grass", 110, 0.30)), ("bundtuft", ("grass", 140, 0.30)), ("bundworntuft", ("grass", 140, 0.30)),
    ("bundworn", ("earth", 90, 0.30)), ("bund", ("earth", 90, 0.30)),
    ("hillbush", ("leaf", 90, 0.35)), ("hilldry", ("earth", 60, 0.35)), ("hill", ("grass", 60, 0.45)), ("rock", ("stone", 70, 0.35)),
    ("hedge", ("leaf", 120, 0.35)), ("mudwall", ("earth", 80, 0.30)), ("gatewood", ("wood", 50, 0.25)), ("bamboo", ("wood", 80, 0.22)),
    ("scrub", ("leaf", 100, 0.40)), ("lantana", ("leaf", 100, 0.40)), ("tuft", ("grass", 160, 0.30)), ("reed", ("grass", 160, 0.30)), ("stem", ("grass", 160, 0.25)),
    ("asphalt", ("stone", 260, 0.25)), ("streetedge", ("stone", 160, 0.25)), ("vergestone", ("stone", 120, 0.30)), ("ghat", ("stone", 120, 0.30)),
    ("lime", ("plaster", 90, 0.18)), ("ochrered", ("plaster", 90, 0.20)),
    ("roadline", ("plaster", 120, 0.12)), ("road", ("earth", 90, 0.30)), ("rut", ("earth", 130, 0.30)), ("path", ("earth", 90, 0.30)), ("pat", ("earth", 90, 0.30)),
    ("worn", ("earth", 90, 0.30)), ("squareearth", ("earth", 90, 0.30)), ("usarpatch", ("earth", 90, 0.30)),
]
S.ROUGH.setdefault("earth", 1.0)


# Bare patches on a lawn: their palette colours are near white, and the sun would make chalk of them (spec 032 §3.1: the colour comes from today's palette).
PATCHES = ("path", "pat", "usarPatch", "scrubSand", "scrubDry", "scrubGreen", "worn", "squareEarth", "road", "rut")


def model_road(links, paved=False, state=""):
    """render.py's road acre without overlapping coplanar boxes (the arms start at the centre square's edge): Cycles turns overlapping coplanar tops black."""
    R_toon = R.toon
    o = R.ground_block("road", R.GRASS, R.GRASS_EDGE)
    b = R.Batch("paved" if paved else "road")
    dirt, rut = R_toon("road", R.ROAD), R_toon("rut", R.ROAD_RUT)
    if paved:
        dirt, rut = R_toon("asphalt", R.ASPHALT), R_toon("roadLine", R.ROAD_LINE)
    if state == "worn":       # spec 039 §3.3: the tar gone grey and pale, the dashes faded, cracks and a patch
        dirt, rut = R_toon("asphaltWorn", 0x9C9CA0), R_toon("roadLineWorn", 0xA9A592)
    elif state == "potholed":  # the tar broken up to the dirt below, the dashes mostly gone
        dirt, rut = R_toon("asphaltBroken", 0xA3A3A1), R_toon("roadLineBroken", 0x9C9887)
    half = 0.5 + R.SEAM
    w = 0.40
    b.box(dirt, (w, w, 0.004), R.Matrix.Translation((0, 0, 0.003)))
    for bit, (dx, dy) in ((1, (1, 0)), (2, (-1, 0)), (4, (0, 1)), (8, (0, -1))):
        if not links & bit:
            continue
        length = half - w / 2
        cx, cy = dx * (w / 2 + length / 2), dy * (w / 2 + length / 2)
        size = (length, w, 0.004) if dx else (w, length, 0.004)
        b.box(dirt, size, R.Matrix.Translation((cx, cy, 0.003)))
        if paved:
            n = 3 if not state else (3 if state == "worn" else 1)
            for i in range(n):
                t = w / 2 + (i + 0.5) / n * length
                ds = (0.11, 0.03, 0.002) if dx else (0.03, 0.11, 0.002)
                b.box(rut, ds, R.Matrix.Translation((dx * t, dy * t, 0.0055)))
            continue
        for k in (-0.09, 0.09):
            rs = (length, 0.035, 0.002) if dx else (0.035, length, 0.002)
            b.box(rut, rs, R.Matrix.Translation((cx + (0 if dx else k), cy + (k if dx else 0), 0.0055)))
    if state:
        crack, hole, crumb = R_toon("crack", 0x3A3A3F), R_toon("hole", 0x2B2824), R_toon("crumb", 0xB4AE9F)
        bare, patch = R_toon("bareDirt", R.ROAD), R_toon("patch", 0x626268)
        if state == "worn":
            for i, (x, y, ln, rot) in enumerate(((0.10, 0.07, 0.10, 0.4), (-0.12, -0.05, 0.13, -0.3), (0.04, -0.13, 0.08, 0.9), (-0.05, 0.12, 0.12, -0.6), (0.15, -0.02, 0.09, 0.1), (-0.17, 0.09, 0.07, 1.2))):
                b.box(crack, (ln, 0.007, 0.0016), R.Matrix.Translation((x, y, 0.0062)) @ R.Matrix.Rotation(rot, 4, "Z"))
            b.box(patch, (0.10, 0.07, 0.0014), R.Matrix.Translation((-0.06, 0.08, 0.0058)) @ R.Matrix.Rotation(0.3, 4, "Z"))
            b.box(patch, (0.07, 0.09, 0.0014), R.Matrix.Translation((0.12, -0.09, 0.0058)) @ R.Matrix.Rotation(-0.2, 4, "Z"))
        else:
            for i, (x, y, w2, h2, rot) in enumerate(((0.10, 0.07, 0.14, 0.09, 0.4), (-0.12, -0.05, 0.12, 0.10, -0.5), (0.04, -0.13, 0.11, 0.07, 0.9), (-0.05, 0.12, 0.10, 0.08, -0.2), (0.17, -0.05, 0.07, 0.06, 0.1))):
                b.box(bare, (w2 * 1.5, h2 * 1.5, 0.0006), R.Matrix.Translation((x, y, 0.0058 + 0.0008 * i)) @ R.Matrix.Rotation(rot, 4, "Z"))   # the tar gone, the dirt showing
                b.sphere(hole, w2 * 0.5, R.Matrix.Translation((x, y, 0.0066 + 0.0008 * i)) @ R.Matrix.Rotation(rot, 4, "Z"), scale=(1.0, h2 / w2, 0.10), segs=10, rings=5)
                for k in range(5):
                    ang = rot + k * 1.2
                    b.sphere(crumb, 0.007, R.Matrix.Translation((x + w2 * 0.85 * math.cos(ang), y + h2 * 0.85 * math.sin(ang), 0.0105)), scale=(1.2, 1, 0.6), segs=6, rings=4)
            for x, y in ((0.2, 0.19), (-0.19, 0.2), (0.21, -0.18)):   # the edge crumbling onto the verge
                for k in range(4):
                    b.sphere(crumb, 0.009, R.Matrix.Translation((x + 0.018 * k, y - 0.012 * k, 0.0082)), scale=(1.2, 1, 0.6), segs=6, rings=4)
    stones = R_toon("vergeStone", 0xC9C2B4)
    for x, y in ((0.36, 0.36), (-0.36, -0.36), (0.36, -0.36)):
        b.sphere(stones, 0.02, R.Matrix.Translation((x, y, 0.008)), scale=(1.2, 1, 0.6), segs=8, rings=5)
    return o + b.objects()


for _m in (3, 12, 11, 7, 4, 8):   # the bits are the picture's: 4 runs to the upper right (the map's y - 1), 8 to the lower left
    SPRITES["ground_road_%d" % _m] = (lambda m=_m: (lambda: model_road(m)))()
    SPRITES["ground_paved_%d" % _m] = (lambda m=_m: (lambda: model_road(m, True)))()
    SPRITES["ground_worn_%d" % _m] = (lambda m=_m: (lambda: model_road(m, True, "worn")))()
    SPRITES["ground_potholed_%d" % _m] = (lambda m=_m: (lambda: model_road(m, True, "potholed")))()

# ---- an avenue (spec 053 §3.6, US-328): two carriageways with a planted strip and lamps between them ----

AV_HALF, AV_STRIP = 0.33, 0.055     # half its width, and half the strip's


def avenue_lamp(x, y, along_x):
    """A steel post with two arms, a lamp over each carriageway."""
    steel, glass = R.toon("lampPost", 0x55606A), R.toon("lampGlass", 0xF6EBC4)
    b = R.Batch("lamp")
    b.cone(steel, 0.010, 0.006, 0.255, R.Matrix.Translation((x, y, 0.018)))
    b.cone(steel, 0.017, 0.013, 0.025, R.Matrix.Translation((x, y, 0.018)))
    arm = (0.012, 0.17, 0.007) if along_x else (0.17, 0.012, 0.007)
    b.box(steel, arm, R.Matrix.Translation((x, y, 0.272)))
    for k in (-1, 1):
        lx, ly = (x, y + k * 0.09) if along_x else (x + k * 0.09, y)
        b.box(steel, (0.022, 0.05, 0.008) if along_x else (0.05, 0.022, 0.008), R.Matrix.Translation((lx, ly, 0.271)))
        b.box(glass, (0.016, 0.042, 0.005) if along_x else (0.042, 0.016, 0.005), R.Matrix.Translation((lx, ly, 0.265)))
    return b.objects()


def model_avenue(links):
    """An avenue's acre by its links. The strip stops short of a crossing; on a straight acre it runs through, with a lamp at its middle."""
    o = R.ground_block("road", R.GRASS, R.GRASS_EDGE, depth=0.02)   # no deep sides: nothing shows them, and the picture is a third smaller
    b = R.Batch("avenue")
    tar, line = R.toon("asphalt", R.ASPHALT), R.toon("roadLine", R.ROAD_LINE)
    kerb, bed = R.toon("vergeStoneKerb", 0xD8D2C4), R.toon("bundTuftBed", 0x6F9A46)
    half, w = 0.5 + R.SEAM, AV_HALF
    straight = links in (3, 12)
    b.box(tar, (2 * w, 2 * w, 0.004), R.Matrix.Translation((0, 0, 0.003)))
    rnd = random.Random(links * 7 + 1)
    plants = []
    for bit, (dx, dy) in ((1, (1, 0)), (2, (-1, 0)), (4, (0, 1)), (8, (0, -1))):
        if not links & bit:
            continue
        length = half - w
        mid = w + length / 2
        b.box(tar, (length, 2 * w, 0.004) if dx else (2 * w, length, 0.004), R.Matrix.Translation((dx * mid, dy * mid, 0.003)))
        start = 0.0 if straight or links in (4, 8) else w + 0.02          # where the strip begins, from the middle
        long = half - start
        m = start + long / 2
        def along(a, c): return (dx * a + (0 if dx else c), dy * a + (c if dx else 0))
        x, y = along(m, 0)
        b.box(kerb, (long, 2 * AV_STRIP, 0.012) if dx else (2 * AV_STRIP, long, 0.012), R.Matrix.Translation((x, y, 0.0105)))
        b.box(bed, (long - 0.004, 2 * AV_STRIP - 0.022, 0.008) if dx else (2 * AV_STRIP - 0.022, long - 0.004, 0.008), R.Matrix.Translation((x, y, 0.0155)))
        for side in (-1, 1):                                               # the lane dashes of each carriageway, and its white edge
            c = side * (AV_STRIP + (w - AV_STRIP) / 2)
            for i in range(3 if start == 0 else 1):
                t = start + (i + 0.5) / (3 if start == 0 else 1) * long
                x, y = along(t, c)
                b.box(line, (0.085, 0.014, 0.002) if dx else (0.014, 0.085, 0.002), R.Matrix.Translation((x, y, 0.0062)))
            x, y = along(start + long / 2 if start == 0 else w + length / 2, side * (w - 0.018))
            el = long if start == 0 else length
            b.box(line, (el, 0.009, 0.002) if dx else (0.009, el, 0.002), R.Matrix.Translation((x, y, 0.0062)))
        n = max(2, int(long / 0.075))
        for i in range(n):
            t = start + (i + 0.5) / n * long
            if start == 0 and t < 0.05:
                continue                                                   # room for the lamp's foot
            x, y = along(t, rnd.uniform(-0.008, 0.008))
            plants.append((x, y, rnd.uniform(0.020, 0.028), rnd.random()))
    leaf, red, yellow = R.toon("hedgeLeaf", 0x4F7F35), R.toon("flowerRed", 0xD2453A), R.toon("flowerYellow", 0xF0BE3C)
    p = R.Batch("hedgeStrip")
    for x, y, r, pick in plants:
        p.sphere(leaf, r, R.Matrix.Translation((x, y, 0.022 + r * 0.55)), scale=(1.15, 1.15, 0.95), segs=10, rings=7)
        for k in range(5):
            a = k * 1.256 + pick * 6
            p.sphere(red if pick < 0.5 else yellow, 0.0055, R.Matrix.Translation((x + r * 0.75 * math.cos(a), y + r * 0.75 * math.sin(a), 0.022 + r * 1.15)), segs=6, rings=4)
    o += b.objects() + p.objects()
    if straight or links in (4, 8):
        o += avenue_lamp(0, 0, links == 3)
    return o


def model_avenue_wear(state):
    """What wear adds on an avenue's tar, over any of its shapes: cracks and patches, or potholes down to the dirt. No ground of its own."""
    b = R.Batch("wear")
    crack, patch = R.toon("crack", 0x3A3A3F), R.toon("patch", 0x626268)
    hole, bare, crumb = R.toon("hole", 0x2B2824), R.toon("bareEarthPit", 0x9A7650), R.toon("crumb", 0x8F897B)
    # Clear of the strip on both headings, and of the lamp's post, which rises over the acre's far corner on screen.
    spots = ((0.27, 0.11, 0.4), (0.11, 0.27, 1.3), (-0.27, -0.12, -0.5), (0.20, -0.22, 0.9), (-0.22, 0.19, -0.2), (-0.13, -0.27, 0.1))
    for i, (x, y, rot) in enumerate(spots):
        turn = R.Matrix.Rotation(rot, 4, "Z")
        if state == "worn":
            for k, (ox, oy, ln, more) in enumerate(((0, 0, 0.10, 0), (0.035, 0.022, 0.06, 0.9), (-0.03, 0.02, 0.05, -0.7))):   # a crack that branches
                b.box(crack, (ln, 0.0055, 0.0016), R.Matrix.Translation((x + ox, y + oy, 0.0066)) @ R.Matrix.Rotation(rot + more, 4, "Z"))
            if i % 2 == 0:
                b.sphere(patch, 0.05, R.Matrix.Translation((x - 0.01, y - 0.03, 0.0052)) @ turn, scale=(1.0, 0.7, 0.03), segs=14, rings=5)
            continue
        size = 0.052 if i % 2 == 0 else 0.036
        for ox, oy, r in ((0, 0, 1.45), (0.5, 0.25, 0.9), (-0.55, -0.2, 0.8)):                       # the tar broken away in a ragged ring, the dirt showing
            b.sphere(bare, size * r, R.Matrix.Translation((x + ox * size, y + oy * size, 0.0050)) @ turn, scale=(1.0, 0.72, 0.03), segs=11, rings=5)
        b.sphere(hole, size, R.Matrix.Translation((x, y, 0.0058)) @ turn, scale=(1.0, 0.66, 0.06), segs=13, rings=5)
        for k in range(7):
            a = rot + k * 0.9
            b.sphere(crumb, 0.0055, R.Matrix.Translation((x + size * 1.5 * math.cos(a), y + size * 1.1 * math.sin(a), 0.0075)), scale=(1.2, 1, 0.6), segs=6, rings=4)
    return b.objects()


for _s, _n in (("", "paved"), ("worn", "worn"), ("potholed", "potholed")):   # a crossing of a paved road (it was drawn as a square of dirt until US-328)
    SPRITES["ground_%s_15" % _n] = (lambda s=_s: (lambda: model_road(15, True, s)))()
SPRITES["ground_road_15"] = lambda: model_road(15)   # two dirt roads crossing
for _m in (3, 12, 4, 8, 11, 7, 15):
    SPRITES["ground_avenue_%d" % _m] = (lambda m=_m: (lambda: model_avenue(m)))()
for _s in ("worn", "potholed"):
    SPRITES["avenue_" + _s] = (lambda s=_s: (lambda: model_avenue_wear(s)))()


def model_corner_stone():
    """The boundary stone a little larger: without the toon outline it would draw 6% smaller than today's (spec 032 AC-1: frames within 5%)."""
    o = [R.box("stone", (0.028, 0.028, 0.05), (0, 0, 0.025), R.toon("lime", 0xF2EBDD), bevel=0.005),
         R.box("top", (0.03, 0.03, 0.012), (0, 0, 0.047), R.toon("ochreRed", 0xC2452D), bevel=0.004)]
    return R.group(o, scale=1.7)


SPRITES["corner_stone"] = model_corner_stone


def smooth_plants(objs):
    """Leaves and bushes are built as low-poly blobs for the toon look: smooth-shade them and subdivide once so a realistic render doesn't show facets."""
    for o in objs:
        names = " ".join(sl.material.name.lower() for sl in o.material_slots if sl.material)
        if any(k in names for k in ("hillbush", "hedge", "scrub", "lantana", "bush")) and o.type == "MESH":   # not the tufts: thin cones go black when displaced
            for poly in o.data.polygons:
                poly.use_smooth = True
            if not any(m.type == "SUBSURF" for m in o.modifiers):
                mod = o.modifiers.new("subdiv", "SUBSURF")
                mod.levels = 1
                mod.render_levels = 2
                tex = bpy.data.textures.get("leafy") or bpy.data.textures.new("leafy", "CLOUDS")
                tex.noise_scale = 0.012          # a lumpy, leafy edge instead of a smooth blob
                tex.noise_depth = 2
                disp = o.modifiers.new("leafy", "DISPLACE")
                disp.texture = tex
                disp.strength = 0.006
                disp.mid_level = 0.5
    return objs


def _variant(base, v):
    def build():
        G.VARIANT = v
        try:
            return R.SPRITES[base]()
        finally:
            G.VARIANT = 0
    return build


def _frame(base, f):
    def build():
        G.FRAME = f
        try:
            return R.SPRITES[base]()
        finally:
            G.FRAME = 0
    return build


for _base in ("ground_grass", "ground_earth", "ground_soil", "ground_scrub"):     # three variants of the big kinds, picked per acre by the game
    for _v in (1, 2):
        SPRITES["%s_%d" % (_base, _v)] = _variant(_base, _v)
for _base in ("ground_water", "edge_water"):                                       # the river's flowing frames (12, looping)
    for _f in range(G.WATER_FRAMES):
        SPRITES["%s_%d" % (_base, _f)] = _frame(_base, _f)

# ---------------------------------------------------------------- the crops, the kitchen garden and the planting pit (US-274)

CROP_SPRITES = C.install(R, S, clump, wheat_mats)
SPRITES.update(CROP_SPRITES)

# ---------------------------------------------------------------- the trees (US-275)

TREE_SPRITES = T.install(R, S, C)
SPRITES.update(TREE_SPRITES)


# ---------------------------------------------------------------- people and portraits (US-276)

PEOPLE_SPRITES, PORTRAITS = P.install(R, S)
SPRITES.update(PEOPLE_SPRITES)


# ---------------------------------------------------------------- animals, vehicles and machines (US-277)

ANIMAL_SPRITES = A.install(R, S, P)
SPRITES.update(ANIMAL_SPRITES)


# ---------------------------------------------------------------- your farm: houses, sheds, stores, water, the cattle yard (US-278)

_fspec = importlib.util.spec_from_file_location("real_farm", os.path.join(HERE, "real_farm.py"))
F = importlib.util.module_from_spec(_fspec)
sys.modules["real_farm"] = F
_fspec.loader.exec_module(F)
FARM_SPRITES, FARM_BASES = F.install(R, S, A, G)
SPRITES.update(FARM_SPRITES)


# ---------------------------------------------------------------- your businesses and stalls (US-279)

_bspec = importlib.util.spec_from_file_location("real_business", os.path.join(HERE, "real_business.py"))
B = importlib.util.module_from_spec(_bspec)
sys.modules["real_business"] = B
_bspec.loader.exec_module(B)
BUSINESS_SPRITES, BUSINESS_BASES = B.install(R, S, A, G, F)
SPRITES.update(BUSINESS_SPRITES)


# ---------------------------------------------------------------- the village and town (US-280)

_vspec = importlib.util.spec_from_file_location("real_village", os.path.join(HERE, "real_village.py"))
V = importlib.util.module_from_spec(_vspec)
sys.modules["real_village"] = V
_vspec.loader.exec_module(V)
VILLAGE_SPRITES, VILLAGE_BASES = V.install(R, S, A, G, F, B)
SPRITES.update(VILLAGE_SPRITES)


# ---------------------------------------------------------------- effects and signs (US-282)

_espec = importlib.util.spec_from_file_location("real_effects", os.path.join(HERE, "real_effects.py"))
E = importlib.util.module_from_spec(_espec)
sys.modules["real_effects"] = E
_espec.loader.exec_module(E)
EFFECT_SPRITES, EFFECT_BASES = E.install(R, S, A, G, F, B)
SPRITES.update(EFFECT_SPRITES)


# ---------------------------------------------------------------- the industrial estate (US-302)

_ispec = importlib.util.spec_from_file_location("real_estate", os.path.join(HERE, "real_estate.py"))
I = importlib.util.module_from_spec(_ispec)
sys.modules["real_estate"] = I
_ispec.loader.exec_module(I)
SPRITES.update(I.install(R, S, A, G, F, B))


# ---------------------------------------------------------------- the highway junction (US-309)

_hspec = importlib.util.spec_from_file_location("real_highway", os.path.join(HERE, "real_highway.py"))
H = importlib.util.module_from_spec(_hspec)
sys.modules["real_highway"] = H
_hspec.loader.exec_module(H)
SPRITES.update(H.install(R, S, A, G, F, B))


# ---------------------------------------------------------------- the City's three buildings (US-350, US-348, US-349)

_yspec = importlib.util.spec_from_file_location("real_city", os.path.join(HERE, "real_city.py"))
Y = importlib.util.module_from_spec(_yspec)
sys.modules["real_city"] = Y
_yspec.loader.exec_module(Y)
SPRITES.update(Y.install(R, S, A, G, F, B, V))


# ---------------------------------------------------------------- the town's street lamps (US-373)

_lspec = importlib.util.spec_from_file_location("real_streets", os.path.join(HERE, "real_streets.py"))
L = importlib.util.module_from_spec(_lspec)
sys.modules["real_streets"] = L
_lspec.loader.exec_module(L)
SPRITES.update(L.install(R, S, A, G, F, B))


# ---------------------------------------------------------------- main

def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = argv or list(SPRITES) + list(PORTRAITS)
    os.makedirs(OUT, exist_ok=True)
    manifest_path = os.path.join(OUT, "sprites.json")
    with open(manifest_path) as f:
        data = json.load(f)
    manifest = {s["name"]: s for s in data["sprites"]}
    for name in names:
        sc, cam = start()
        if name in PORTRAITS:   # a card picture: its own framing, today's 256 px, no map scale
            info = P.render_portrait(sc, cam, name, PORTRAITS[name], OUT)
            info.update({"name": name, "ppu": data["pixelsPerUnit"]})   # today's scale, said out loud: render.py skips whatever has its own ppu
        else:
            objs = smooth_plants(S.finish(SPRITES[name]()))
            if not name.startswith("traffic_") and (name in CROP_SPRITES or name in TREE_SPRITES or name in PEOPLE_SPRITES or name in ANIMAL_SPRITES or name in FARM_SPRITES or BUSINESS_BASES.get(name) or (name in VILLAGE_SPRITES and VILLAGE_BASES.get(name)) or name in EFFECT_SPRITES):
                objs = C.hold_frame(C.FRAMES.get(name) or FARM_BASES.get(name) or BUSINESS_BASES.get(name) or VILLAGE_BASES.get(name) or EFFECT_BASES.get(name) or name, objs, cam)
            half = 2 if name.startswith("traffic_") and "constable" not in name else 1   # vehicles are shown at 0.45 of their model: half the pixels are still twice what the closest zoom shows (US-367)
            sc.render.resolution_percentage = 100 // half
            info = R.frame_and_render(sc, cam, name, objs)
            info.update({"name": name, "ppu": PPU // half, "w": info["w"] // half, "h": info["h"] // half})
        manifest[name] = info
        print("rendered", name, info)
    data["sprites"] = [manifest[k] for k in sorted(manifest)]
    with open(manifest_path, "w") as f:
        json.dump(data, f, indent=1)
        f.write("\n")


if __name__ == "__main__":
    main()
