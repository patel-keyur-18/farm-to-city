"""
Spec 034 §3.2 (US-289): the loader's pictures, from the game's own realistic models.

  loader_panorama   the valley left to right: your hut and fields, the village with its temple, the township, the city's skyline far off
  loader_cart       the bullock cart that rolls along the road (the progress), facing the city
  loader_smoke      one wisp of smoke from the hut's chimney

Run headless from the repository root:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/real_loader.py -- [names]
FTC_ART_OUT sends the files somewhere else (a preview); FTC_QUICK=1 renders small and fast (for framing).
The panorama is written as a JPEG (it has no transparency); tools/blender/loader_launch.py then makes the iOS launch image from it.
"""
import importlib.util
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("render_real", os.path.join(HERE, "render_real.py"))
RR = importlib.util.module_from_spec(_spec)
sys.modules["render_real"] = RR
_spec.loader.exec_module(RR)
R, S, A, P, B, V, F = RR.R, RR.S, RR.A, RR.P, RR.B, RR.V, RR.F

OUT = os.environ.get("FTC_ART_OUT") or os.path.join(HERE, "..", "..", "unity", "FarmToCity", "Assets", "Resources", "Art", "Loader")
QUICK = os.environ.get("FTC_QUICK") == "1"
WIDTH, HEIGHT = 2560, 1184            # the iPhone 13's 2.16:1; the loader crops to cover other screens
ROAD_Y = -1.95                         # the road runs along x here: straight across the bottom of the picture
CAM_AT, CAM_TO, LENS = (0.3, -8.6, 2.5), (0.3, 4.0, -1.15), 42.0


# ---------------------------------------------------------------- helpers

def built(name):
    """A sprite's model, realistic (no outline), as the game renders it."""
    return RR.smooth_plants(S.finish(RR.SPRITES[name]()))


def place(objs, x, y, turn=0.0, k=1.0):
    """Moves a model built round the origin to (x, y), turned `turn` degrees and scaled by k."""
    m = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Diagonal((k, k, k, 1.0))
    for o in objs:
        if o.parent is None:
            o.matrix_world = m @ o.matrix_world
    return objs


def put(name, x, y, turn=0.0, k=1.0):
    return place(built(name), x, y, turn, k)


def material(name, hexv):
    return S.real_material(name, hexv)


def slab(name, size, loc, m, turn=0.0):
    o = R.box(name, size, loc, m)
    o.rotation_euler = (0, 0, math.radians(turn))
    return o


# ---------------------------------------------------------------- the city far off (new: a skyline of towers and a water tank)

def tower_block(rnd, x, y, w, d, h, wall_hex, name):
    """A city block: a plain concrete tower with bands of windows, a parapet and a few water tanks on the roof."""
    o = []
    wall = material(name + "Wall", wall_hex)
    glass = material(name + "Glass", 0x8696A8)
    o.append(slab(name, (w, d, h), (x, y, h / 2), wall))
    floors = max(3, int(h / 0.06))
    for f in range(1, floors):
        z = f * h / floors
        o.append(slab(name + "Win%d" % f, (w * 0.86, d + 0.006, h / floors * 0.38), (x, y, z - h / floors * 0.5), glass))
    for c in range(1, int(w / 0.12)):                             # the frame between windows
        o.append(slab(name + "Col%d" % c, (0.012, d + 0.008, h * 0.96), (x - w / 2 + c * w / int(w / 0.12), y, h * 0.49), wall))
    o.append(slab(name + "Lip", (w + 0.02, d + 0.02, 0.03), (x, y, h + 0.015), wall))
    for k in range(rnd.randint(1, 3)):
        tx = x + rnd.uniform(-w * 0.3, w * 0.3)
        o.append(R.cylinder(name + "Tank%d" % k, 0.035, 0.035, 0.06, (tx, y, h + 0.06), material(name + "TankM", 0x3E4A55), segs=14))
    return o


def water_tank_tower(x, y, h=1.6):
    """The city's overhead water tank: a concrete bowl on a ring of columns."""
    m = material("cityTank", 0xC9C3B6)
    o = [R.cylinder("tankBowl", 0.34, 0.22, 0.36, (x, y, h + 0.18), m, segs=28)]
    o.append(R.cylinder("tankCap", 0.36, 0.30, 0.08, (x, y, h + 0.40), m, segs=28))
    for k in range(6):
        a = k * math.tau / 6
        o.append(R.cylinder("tankLeg%d" % k, 0.035, 0.035, h, (x + 0.2 * math.cos(a), y + 0.2 * math.sin(a), h / 2), m, segs=10))
    o.append(R.cylinder("tankRing", 0.24, 0.24, 0.04, (x, y, h * 0.5), m, segs=28))
    return o


def skyline(x0, x1, y):
    """Towers of mixed height along the horizon: pale and bluish with distance (the haze)."""
    rnd = random.Random(34)
    o = []
    x = x0
    i = 0
    while x < x1:
        w = rnd.uniform(0.45, 0.9)
        h = rnd.uniform(1.0, 2.3) * (1.25 if x1 - x < (x1 - x0) * 0.55 else 0.75)
        hexv = rnd.choice((0xD9D2C4, 0xC9D1DA, 0xDCCDBD, 0xBFC9D3, 0xD6D8D6))   # cream, peach, grey-blue: pale with distance
        o += tower_block(rnd, x + w / 2, y + rnd.uniform(-0.6, 0.9), w, rnd.uniform(0.5, 0.8), h, hexv, "city%d" % i)
        x += w + rnd.uniform(0.05, 0.35)
        i += 1
    x = x0 - 1.0
    while x < x1:                                               # a lower row in front, so the skyline has depth
        w = rnd.uniform(0.5, 1.1)
        o += tower_block(rnd, x + w / 2, y - 2.2 + rnd.uniform(-0.3, 0.3), w, 0.5, rnd.uniform(0.4, 0.85), rnd.choice((0xD8CDBB, 0xCDBFAE, 0xC4CCD3)), "low%d" % i)
        x += w + rnd.uniform(0.0, 0.2)
        i += 1
    o += water_tank_tower(x0 + (x1 - x0) * 0.3, y - 1.2)
    return o


# ---------------------------------------------------------------- the land

def ground():
    """The valley floor: a road along the bottom (dirt, then paved towards the city) and the grass beyond the acres."""
    o = []
    o.append(slab("valley", (90, 90, 0.02), (4, 40, -0.03), material("grassValley", 0x8DAA58)))
    o.append(slab("roadDirt", (12.0, 0.62, 0.01), (-4.0, ROAD_Y, 0.002), R.toon("road", R.ROAD)))
    o.append(slab("roadPaved", (12.0, 0.62, 0.01), (8.0, ROAD_Y, 0.003), R.toon("asphalt", R.ASPHALT)))
    return o


# The acres, as on the map: a tile each, side by side. Columns x from -6 to 7, rows y from -1 to 6. Anything not listed is grass.
FIELDS = {
    (-5, 0): "crop_wheat_ready", (-4, 0): "crop_mustard_ready", (-5, 1): "crop_mustard_ready", (-4, 1): "crop_wheat_ready",
    (-3, 1): "crop_wheat_ready", (-2, 1): "crop_potato_g3", (-6, 0): "crop_wheat_ready", (-6, 1): "crop_wheat_ready",
    (-6, 2): "crop_mustard_ready", (-5, 2): "crop_wheat_ready", (-4, 2): "crop_berseem_ready", (-3, 2): "crop_mustard_ready",
    (-2, 2): "crop_wheat_ready", (1, 0): "crop_rice_g3", (2, 0): "crop_sugarcane_g2", (-1, 4): "crop_wheat_ready",
    (-3, 3): "crop_wheat_ready", (-2, 3): "crop_maize_g3", (-6, 3): "crop_wheat_ready", (-5, 3): "crop_berseem_ready",
    (-4, 3): "crop_mustard_ready", (5, 0): "crop_wheat_ready", (6, 0): "crop_mustard_ready", (6, 1): "crop_wheat_ready",
}


def acres():
    o = []
    far = ("crop_wheat_ready", "crop_mustard_ready", "crop_berseem_ready", "crop_maize_g3", "ground_grass", "crop_wheat_g3", "crop_sugarcane_g2")
    for gx in range(-7, 8):
        for gy in range(-1, 9):
            name = FIELDS.get((gx, gy))
            if name is None and gy >= 5:                    # the neighbours' fields beyond the town
                name = far[(gx * 5 + gy * 3) % len(far)]
            if name is None:
                name = ("ground_grass", "ground_grass_1", "ground_grass_2")[(gx * 7 + gy * 3) % 3]
            o += put(name, gx, gy)
    return o


def farm():
    """Your farm at the left: the hut, the well, the kitchen garden, a haystack, a bullock, a neem and a mango."""
    o = []
    o += put("hut", -2.6, -0.1)
    o += put("well", -1.75, 0.05, k=0.9)
    o += put("bed_garden_spinach_ready", -3.2, -0.6, k=0.8)
    o += put("bed_garden_radish_ready", -2.65, -0.75, k=0.8)
    o += put("village_haystack", -3.4, 0.05)
    o += put("animal_bullock_eat", -1.6, -0.55)
    o += put("tree_neem", -1.3, 0.45)
    o += put("tree_mango_mature", -3.75, -0.35)
    return o


def village():
    """The village in the middle: its temple, houses, a banyan, the pond and the tea stall."""
    o = []
    o += put("village_pond", -0.6, 0.6)
    o += put("village_temple_e", 0.0, 1.6, turn=-90)
    o += put("village_banyan", 0.7, 2.3)
    o += put("village_house_0_s", -0.9, 2.4)
    o += put("village_house_2_s", 1.1, 3.0)
    o += put("village_house_0_s", 0.2, 3.4)
    o += put("village_tea_stall_s", 0.8, 1.1)
    return o


def township():
    """The township to the right: pucca houses, the school, the clinic, the water tower and the mill."""
    o = []
    o += put("pucca_house_s", 2.0, 2.4)
    o += put("pucca_house_s", 2.8, 2.6)
    o += put("family_house_s", 3.6, 2.3)
    o += put("village_school_e", 2.4, 3.9, turn=-90)
    o += put("village_clinic_e", 3.8, 4.1, turn=-90)
    o += put("village_tower_e", 4.6, 3.2, turn=-90)
    o += put("flour_mill_s", 3.2, 1.2)
    o += put("tree_neem", 1.7, 1.5)
    o += put("tree_neem", 4.4, 1.0)
    return o


def horizon():
    """Beyond the acres: a line of trees across the valley and low blue hills, so the land doesn't end in a ruler line."""
    rnd = random.Random(7)
    o = []
    x = -12.0
    while x < 18.0:
        o += put(rnd.choice(("tree_neem", "village_tree", "tree_mango_mature")), x, rnd.uniform(10.2, 11.2), turn=rnd.uniform(0, 360), k=rnd.uniform(0.8, 1.15))
        x += rnd.uniform(0.22, 0.5)
    hill = material("hillHaze", 0x86A0A4)
    for i, (hx, hr, hh) in enumerate(((-14, 9, 1.9), (-4, 10, 1.3), (7, 8, 1.0), (-24, 8, 1.6))):
        o.append(R.sphere("hill%d" % i, 1.0, (hx, 46.0, 0), hill, scale=(hr, 4.0, hh), segs=48, rings=24, outline=False))
    return o


def panorama():
    return ground() + acres() + farm() + village() + township() + horizon() + skyline(4.0, 15.0, 20.0)


# ---------------------------------------------------------------- the cart and the smoke

def model_cart():
    """A bullock cart (bail gadi): two bullocks under a yoke, a two-wheeled plank cart with a jute load and the driver, facing +x (the city)."""
    o = []
    for s in (-1, 1):
        o += A.placed(A.animal("bullock", "stand"), 90, A.ANIMAL_SCALE, (0.0, s * 0.062 * A.ANIMAL_SCALE, 0))
    wood = A.surface("cartWood", 0x8E6238, rough=0.78, grain=0.22, grain_scale=220.0)
    old = A.surface("cartOld", 0x6B4A2C, rough=0.8, grain=0.22, grain_scale=220.0)
    iron = A.surface("cartIron", 0x3E4045, rough=0.5, metal=0.8, grain=0.1, grain_scale=300.0)
    k = A.ANIMAL_SCALE
    z0 = A.CATTLE["bullock"]["legs"] + 0.028
    yz = (z0 + 0.047) * k
    nose = 0.071 * k                      # the yoke at the necks: turned to face +x, the heads are at +x
    bx = -0.12 * k                        # the cart's bed starts behind the bullocks
    tack = [A.P.obj("yoke", [A.P.tube([(nose, -0.12 * k, yz), (nose, 0, yz + 0.006 * k), (nose, 0.12 * k, yz)], [0.0065 * k] * 3, n=14)], old)]
    tack.append(A.P.obj("pole", [A.P.tube([(nose, 0, yz), (bx, 0, yz * 0.92), (bx - 0.30 * k, 0, yz * 0.86)], [0.006 * k, 0.007 * k, 0.007 * k], n=12)], wood))
    bed_z = yz * 0.86
    tack.append(slab("cartBed", (0.32 * k, 0.17 * k, 0.012 * k), (bx - 0.16 * k, 0, bed_z), wood))
    for s in (-1, 1):
        tack.append(slab("cartSide%d" % s, (0.32 * k, 0.008 * k, 0.05 * k), (bx - 0.16 * k, s * 0.085 * k, bed_z + 0.025 * k), old))
        for j in range(5):
            tack.append(A.P.obj("stake%d%d" % (s, j), [A.P.tube([(bx - (0.02 + j * 0.07) * k, s * 0.085 * k, bed_z), (bx - (0.02 + j * 0.07) * k, s * 0.09 * k, bed_z + 0.07 * k)], [0.0028 * k] * 2, n=8)], old))
        wy = s * 0.105 * k
        B.wheel(tack, "wheel%d" % s, bx - 0.17 * k, wy, bed_z - 0.005 * k, bed_z - 0.004 * k, spokes=12, tyre=0.006 * k, spoke_m=wood)
    tack.append(R.cylinder("axle", 0.006 * k, 0.006 * k, 0.22 * k, (bx - 0.17 * k, 0, bed_z - 0.005 * k), iron, segs=10))
    tack[-1].rotation_euler = (math.radians(90), 0, 0)
    load = []
    for j, (dx, dy, dz) in enumerate(((0.05, -0.035, 0), (0.05, 0.035, 0), (0.13, -0.035, 0), (0.13, 0.035, 0), (0.09, 0, 0.032), (0.21, 0, 0))):
        load += F.sack("cartSack%d" % j, bx - dx * k, dy * k, bed_z + 0.018 * k + dz * k, angle=math.radians(90), hexv=0xB4915F)
    driver = RR.SPRITES["person_labourer_m_front"]()                 # the carter stands at the front of his load, facing the road ahead
    lift = Matrix.Translation((bx - 0.035 * k, 0.03 * k, bed_z + 0.008 * k)) @ Matrix.Rotation(math.radians(90), 4, "Z")
    for d in driver:
        if d.parent is None:
            d.matrix_world = lift @ d.matrix_world
    return o + tack + load + driver


def model_smoke():
    """The chulha's smoke rising through the hut's thatch by the ridge (the hut's own units and scale): denser than the map's kitchen
    smoke, so one wisp reads against the fields behind it. The loader drifts it slowly."""
    return B.smoke("loaderSmoke", (0.06, 0.0, 0.43), R.BUILDING_SCALE,
                   ((0.0, 0.02, 0.02), (0.01, 0.055, 0.028), (0.028, 0.095, 0.035), (0.055, 0.14, 0.042), (0.09, 0.19, 0.05)), 0.66, 190.0, 34)


# ---------------------------------------------------------------- the render

def scene():
    sc, cam = RR.start()
    cam.data.type = "PERSP"
    cam.data.lens = LENS
    cam.data.sensor_fit = "HORIZONTAL"
    cam.location = CAM_AT
    cam.rotation_euler = (Vector(CAM_TO) - Vector(CAM_AT)).to_track_quat("-Z", "Y").to_euler()
    cam.data.clip_end = 300
    cam.data.shift_y = 0.09                                  # more sky above the valley for the title, the same perspective
    sc.render.resolution_x, sc.render.resolution_y = (WIDTH // 4, HEIGHT // 4) if QUICK else (WIDTH, HEIGHT)
    sc.cycles.samples = 12 if QUICK else 160
    try:                                                    # the Mac's GPU when there is one: the same picture, much sooner
        prefs = bpy.context.preferences.addons["cycles"].preferences
        prefs.compute_device_type = "METAL"
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        sc.cycles.device = "GPU"
    except Exception as e:
        print("no GPU:", e)
    sun = next(o for o in bpy.data.objects if o.type == "LIGHT")
    to_light = Vector((-0.6, -0.8, 0.55)).normalized()      # a low morning sun from the left: long, warm light
    sun.rotation_euler = to_light.to_track_quat("Z", "Y").to_euler()
    return sc, cam


def sky(sc):
    """The sky behind the valley: blue overhead, warm and pale at the horizon. Only camera rays see it; the light stays the approved fill."""
    nt = sc.world.node_tree
    bg = nt.nodes["Background"]
    out = nt.nodes["World Output"]
    tex = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.48
    ramp.color_ramp.elements[0].color = (0.98, 0.86, 0.66, 1)
    ramp.color_ramp.elements[1].position = 0.95
    ramp.color_ramp.elements[1].color = (0.33, 0.56, 0.86, 1)
    shown = nt.nodes.new("ShaderNodeBackground")
    shown.inputs[1].default_value = 1.0
    path = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(tex.outputs["Window"], sep.inputs[0])
    nt.links.new(sep.outputs["Y"], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], shown.inputs[0])
    nt.links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(bg.outputs[0], mix.inputs[1])
    nt.links.new(shown.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    sc.render.film_transparent = False


def render(sc, name):
    os.makedirs(OUT, exist_ok=True)
    still = name == "loader_panorama"
    sc.render.image_settings.file_format = "JPEG" if still else "PNG"
    if still:
        sc.render.image_settings.color_mode = "RGB"
        sc.render.image_settings.quality = 92
    sc.render.filepath = os.path.join(OUT, name + (".jpg" if still else ".png"))
    bpy.ops.render.render(write_still=True)
    if not still:                                    # a picture laid over the panorama: the catcher's faint square dropped, the margin cut
        S.OUT = OUT
        S.clean_shadow(sc.render.filepath)
    print("rendered", name, sc.render.filepath)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = argv or ["loader_panorama", "loader_cart", "loader_smoke"]
    for name in names:
        sc, cam = scene()
        if name == "loader_panorama":
            panorama()
            sky(sc)
        elif name == "loader_cart":
            objs = place(model_cart(), -1.0, ROAD_Y)
            S.catcher(objs, pad=0.1)                       # its shadow on the road, nothing else
        elif name == "loader_smoke":
            place(model_smoke(), -2.6, -0.1)
        S.finish([o for o in bpy.data.objects if o.type == "MESH"])   # no toon outline on anything (the loader's own boxes too)
        render(sc, name)


if __name__ == "__main__":
    main()
