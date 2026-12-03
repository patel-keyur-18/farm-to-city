"""
US-284 (spec 033 §3.1): the UI's 16 material frames, rendered in the realistic map's light (Cycles, AgX, the sun at 60 degrees, sky
fill, no outline) as flat cards facing the camera. Each is a 9-slice texture drawn at 2 texture pixels a UI unit (the game sets
`unitySliceScale` 0.5), so on the iPhone 13 (UI scale 1.195) about 1.7 texture pixels fall on each screen pixel.

  sheet_frame       timber, four mitred bars with brass studs on the mitres, round every sheet (18 units of timber)
  card_frame        the same timber, thinner (14 units), round cards, toasts, the Why? sheet, the overlay chooser and card
  paper_face        tileable cream paper with a faint fibre, under every frame and alone as Dadi's letter
  ribbon            madder-red cloth with notched ends and a gold zari line, behind a sheet's title (cream title, 7.5:1)
  button_primary    deep green enamel        } a raised face on a darker lip (today's 9-unit bottom edge)
  button_secondary  sand-coloured brass      }
  button_danger     deep red enamel          }
  button_disabled   grey stone               }
  pill              dark timber, the HUD's cards, the alert count, the guide's nudge and banner
  disc, disc_red, disc_green   a brass-rimmed enamel disc for the HUD's round buttons (sand; red when urgent; green when open)
  badge             a red enamel stud with a cream rim, 3-slice so a long number makes it a pill
  tab_on, tab_off   a tab in the frame's timber: rich and raised, faded and sunk
  help_ring         a brass ring round cream enamel: the ? and the close button

Every frame's face colour is measured from its render and written to ui-skin.json (`face`), so the contrast test reads what is drawn.

Run headless from the repository root:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/real_ui.py
FTC_ART_OUT sends the files somewhere else (a preview).
"""
import importlib.util
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = [a for a in sys.argv if a != "--"]
_spec = importlib.util.spec_from_file_location("render_real", os.path.join(HERE, "render_real.py"))
RR = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(RR)

import bpy
import numpy as np
from mathutils import Vector

OUT = os.environ.get("FTC_ART_OUT") or os.path.join(HERE, "..", "..", "unity", "FarmToCity", "Assets", "Resources", "Art", "Ui")

# Base colours are set deeper than the measured face they give: AgX pales and the sky tints (measured, then tuned).
WOOD_LIGHT, WOOD_DARK = 0x8E5A2C, 0x4A2C14
TAB_OFF_LIGHT, TAB_OFF_DARK = 0xD2AE7C, 0xB08654
PILL_LIGHT, PILL_DARK = 0x5C3A1E, 0x301C0C
PAPER = 0xFFF0CC
BRASS = 0xC9963A
MADDER, ZARI = 0x7E2216, 0xE8C450
ENAMEL = {"primary": 0x2F6A16, "danger": 0xA82A1C, "red": 0xA82A1C, "green": 0x2F6A16, "sand": 0xE8B860, "cream": 0xF6E7C2}
STONE = 0xB7B0A0

# The face each frame's text sits on (sRGB), what the tuning aims for: today's palette, deeper where a white title must pass 4.5:1.
TARGET = {
    "sheet_frame": 0x7A4E28, "card_frame": 0x7A4E28, "tab_on": 0x7A4E28, "tab_off": 0xCDAA7A, "pill": 0x4E3219,
    "paper_face": 0xFFF1D0, "ribbon": 0x8F2B1E, "help_ring": 0xF6E6C0,
    "button_primary": 0x3F7D20, "button_secondary": 0xEDC57A, "button_danger": 0xB83A2C, "button_disabled": 0xC9C2B0,
    "disc": 0xEFCB86, "disc_red": 0xB83A2C, "disc_green": 0x3F7D20, "badge": 0xB83A2C,
}
SECONDARY = 0xE4B45C


def lin(hexv):
    return RR.R.srgb(hexv)


def nodes_material(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    return m, nt, b


def px_coords(nt, rot=0.0, stretch=(1.0, 1.0)):
    """Object coordinates in frame pixels (the plates are built in px / ppu), turned by rot radians and stretched."""
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    ppu = RR.R.PX_PER_UNIT
    mp.inputs["Scale"].default_value = (ppu * stretch[0], ppu * stretch[1], ppu)
    mp.inputs["Rotation"].default_value = (0, 0, rot)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    return mp.outputs["Vector"]


def wood(name, light, dark, vertical, rough=0.55):
    """Timber: fine grain lines about 6 px apart running along the bar, wandering, over broader light and dark streaks; varnished."""
    m, nt, b = nodes_material(name)
    co = px_coords(nt, 0.0, (1.0, 0.14) if vertical else (0.14, 1.0))   # stretched along the bar: long lines
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 0.05
    noise.inputs["Detail"].default_value = 2.0
    nt.links.new(co, noise.inputs["Vector"])
    wobble = nt.nodes.new("ShaderNodeVectorMath")   # the grain wanders: the noise nudges the coordinates, it doesn't replace them
    wobble.operation = "MULTIPLY_ADD"
    wobble.inputs[1].default_value = (9.0, 9.0, 0.0)
    nt.links.new(noise.outputs["Color"], wobble.inputs[0])
    nt.links.new(co, wobble.inputs[2])
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type = "BANDS"
    wave.bands_direction = "X" if vertical else "Y"
    wave.wave_profile = "SAW"
    wave.inputs["Scale"].default_value = 2 * math.pi / (10 * 6.0)
    wave.inputs["Distortion"].default_value = 2.5
    wave.inputs["Detail"].default_value = 2.0
    nt.links.new(wobble.outputs["Vector"], wave.inputs["Vector"])
    streak = nt.nodes.new("ShaderNodeTexNoise")   # broad streaks: some boards and runs lighter, some darker
    streak.inputs["Scale"].default_value = 0.03
    nt.links.new(co, streak.inputs["Vector"])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "FLOAT"
    mix.inputs["Factor"].default_value = 0.45
    nt.links.new(wave.outputs["Fac"], mix.inputs["A"])
    nt.links.new(streak.outputs["Fac"], mix.inputs["B"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.2
    ramp.color_ramp.elements[0].color = lin(dark)
    ramp.color_ramp.elements[1].position = 0.8
    ramp.color_ramp.elements[1].color = lin(light)
    nt.links.new(mix.outputs["Result"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.10
    nt.links.new(wave.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = rough
    b.inputs["Coat Weight"].default_value = 0.25
    b.inputs["Coat Roughness"].default_value = 0.3
    return m


def paper(name):
    """Cream paper: long faint fibres (noise stretched along x) and a fine tooth; matte."""
    m, nt, b = nodes_material(name)
    co = px_coords(nt, 0.4, (0.25, 1.0))
    fib = nt.nodes.new("ShaderNodeTexNoise")
    fib.inputs["Scale"].default_value = 0.35
    fib.inputs["Detail"].default_value = 6.0
    nt.links.new(co, fib.inputs["Vector"])
    tooth = nt.nodes.new("ShaderNodeTexNoise")
    tooth.inputs["Scale"].default_value = 0.9
    nt.links.new(px_coords(nt), tooth.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.35
    ramp.color_ramp.elements[0].color = lin(0xF6E2B4)
    ramp.color_ramp.elements[1].position = 0.65
    ramp.color_ramp.elements[1].color = lin(PAPER)
    nt.links.new(fib.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"])
    mix = nt.nodes.new("ShaderNodeMath")
    mix.operation = "ADD"
    nt.links.new(fib.outputs["Fac"], mix.inputs[0])
    nt.links.new(tooth.outputs["Fac"], mix.inputs[1])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.05
    nt.links.new(mix.outputs["Value"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.9
    return m


def cloth(name, shade=1.0):
    """Madder cotton: a faint weave as a bump, matte with a soft sheen."""
    m, nt, b = nodes_material(name)
    weave = nt.nodes.new("ShaderNodeTexWave")
    weave.wave_type = "BANDS"
    weave.inputs["Scale"].default_value = 2 * math.pi / (10 * 3.0)
    nt.links.new(px_coords(nt, math.pi / 4), weave.inputs["Vector"])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.06
    nt.links.new(weave.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Base Color"].default_value = tuple(c * shade for c in lin(MADDER)[:3]) + (1,)
    b.inputs["Roughness"].default_value = 0.8
    b.inputs["Sheen Weight"].default_value = 0.3
    return m


def solid(name, hexv, rough, metal=0.0, coat=0.0, grain=0.0):
    """Enamel (coat), brass (metal) or stone (rough, a faint grain)."""
    m, nt, b = nodes_material(name)
    b.inputs["Base Color"].default_value = lin(hexv)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Coat Roughness"].default_value = 0.08
    if grain:
        noise = nt.nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 0.25
        nt.links.new(px_coords(nt), noise.inputs["Vector"])
        bump = nt.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = grain
        nt.links.new(noise.outputs["Fac"], bump.inputs["Height"])
        nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    return m


def scale_mat(m, k):
    """Multiplies a material's base colours (the Principled input, or every stop of the ramp that feeds it) by k per channel."""
    for n in m.node_tree.nodes:
        if n.type == "BSDF_PRINCIPLED" and not n.inputs["Base Color"].is_linked:
            c = n.inputs["Base Color"].default_value
            n.inputs["Base Color"].default_value = (min(1, c[0] * k[0]), min(1, c[1] * k[1]), min(1, c[2] * k[2]), 1)
        if n.type == "VALTORGB":
            for e in n.color_ramp.elements:
                c = e.color
                e.color = (min(1, c[0] * k[0]), min(1, c[1] * k[1]), min(1, c[2] * k[2]), 1)


def rrect(x0, y0, x1, y1, r, n=10):
    """A rounded rectangle, anticlockwise from its bottom-left corner."""
    pts = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def circle(cx, cy, r, n=64):
    return [(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n)) for k in range(n)]


class Frame:
    """One texture: w x h px; plates are filled 2D curves (an outline and any holes), extruded and bevelled, facing the camera."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.objs = []

    def plate(self, name, outlines, extrude, bevel, z, mat):
        ppu = RR.R.PX_PER_UNIT
        cu = bpy.data.curves.new(name, "CURVE")
        cu.dimensions = "2D"
        cu.fill_mode = "BOTH"
        for pts in outlines:
            sp = cu.splines.new("POLY")
            sp.points.add(len(pts) - 1)
            for p, (x, y) in zip(sp.points, pts):
                p.co = ((x - self.w / 2) / ppu, (y - self.h / 2) / ppu, 0, 1)
            sp.use_cyclic_u = True
        cu.offset = -bevel / ppu
        cu.extrude = extrude / ppu
        cu.bevel_depth = bevel / ppu
        cu.bevel_resolution = 4
        ob = bpy.data.objects.new(name, cu)
        bpy.context.scene.collection.objects.link(ob)
        ob.data.materials.append(mat)
        ob.matrix_world = cam.matrix_world.to_3x3().to_4x4() @ RR.Matrix.Translation((0, 0, z / ppu))
        self.objs.append(ob)

    def render(self, name, slice_, face_box, tune=(), post=None):
        """Renders; with tune (materials) the face is brought to TARGET[name]: measured, the materials' base colours scaled in
        linear light by target / measured, rendered again (at most 4 passes, until every channel is within 3 of 255)."""
        ppu = RR.R.PX_PER_UNIT
        sc.render.resolution_x, sc.render.resolution_y = self.w, self.h
        cam.data.ortho_scale = max(self.w, self.h) / ppu
        cam.location = cam.matrix_world.to_3x3() @ Vector((0, 0, 10))
        bpy.context.view_layer.update()
        path = os.path.join(OUT, name + ".png")
        sc.render.filepath = path
        for attempt in range(4):   # three passes of base colour, then a grade
            bpy.ops.render.render(write_still=True)
            if post:
                post(path)
            got = face(path, face_box)
            want = TARGET.get(name)
            if not tune or want is None:
                break
            g, t = lin(int(got[1:], 16)), lin(want)
            if max(abs(int(got[1 + 2 * i:3 + 2 * i], 16) - ((want >> (16 - 8 * i)) & 255)) for i in range(3)) <= 3:
                break
            if attempt == 3:
                grade(path, face_box, want)   # what AgX can't reach (its gamut keeps deep and cream faces greyer): an image grade
                got = face(path, face_box)
                break
            for m in tune:
                scale_mat(m, [min(3.0, max(0.33, t[i] / max(g[i], 1e-4))) for i in range(3)])
        for o in self.objs:
            bpy.data.objects.remove(o)
        rows.append({"name": name, "w": self.w, "h": self.h, "slice": list(slice_), "look": "material", "face": got})
        print("face", name, got, "target", "#%06X" % TARGET[name] if name in TARGET else "-")


def load(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)   # 8-bit PNG: the stored sRGB values, rows bottom-up
    return img, a


def face(path, box):
    """The mean colour of the opaque pixels in box (x0, y0, x1, y1, px from bottom-left): the face text sits on."""
    img, a = load(path)
    x0, y0, x1, y1 = box
    region = a[y0:y1, x0:x1]
    solid_px = region[region[..., 3] > 0.99][:, :3]
    bpy.data.images.remove(img)
    rgb = np.round(solid_px.mean(axis=0) * 255).astype(int)
    return "#%02X%02X%02X" % tuple(rgb)


def to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def grade(path, box, want):
    """Multiplies every pixel, in linear light and per channel, so the face's mean becomes want; alpha is untouched."""
    img, a = load(path)
    x0, y0, x1, y1 = box
    region = a[y0:y1, x0:x1]
    mean = to_lin(region[region[..., 3] > 0.99][:, :3]).mean(axis=0)
    target = np.array(lin(want)[:3])
    a[..., :3] = to_srgb(to_lin(a[..., :3]) * (target / np.maximum(mean, 1e-5)))
    img.pixels[:] = a.ravel()
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def make_seamless(path):
    """Paper that tiles: the render rolled by half and blended in towards the edges (the roll's own seam sits in the middle,
    where the original wins)."""
    img, a = load(path)
    h, w = a.shape[:2]
    rolled = np.roll(np.roll(a, h // 2, axis=0), w // 2, axis=1)
    yy, xx = np.mgrid[0:h, 0:w]
    edge = np.minimum(np.minimum(xx, w - 1 - xx) / (w / 2), np.minimum(yy, h - 1 - yy) / (h / 2))
    k = np.clip(edge * 2.0, 0, 1)[..., None]   # 0 at the edges (all roll), 1 from a quarter in (all original)
    out = a * k + rolled * (1 - k)
    out[..., 3] = 1.0
    img.pixels[:] = out.ravel()
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


# ---------------------------------------------------------------- the frames

def timber_frame(name, size, band, stud, radius):
    """Four mitred bars round a hole, a dark lip where the paper meets them, a brass stud on each mitre."""
    f = Frame(size, size)
    m = 2
    o0, o1 = m, size - m
    i0, i1 = m + band, size - m - band
    bars = {
        "top": ([(o0, o1), (i0, i1), (i1, i1), (o1, o1)], False),
        "bottom": ([(o0, o0), (o1, o0), (i1, i0), (i0, i0)], False),
        "left": ([(o0, o0), (i0, i0), (i0, i1), (o0, o1)], True),
        "right": ([(o1, o0), (o1, o1), (i1, i1), (i1, i0)], True),
    }
    for side, (pts, vertical) in bars.items():
        if side == "top":   # anticlockwise
            pts = list(reversed(pts))
        f.plate(side, [pts], 10, 5, 0, mats["wood_v" if vertical else "wood_h"])
    lip = 4
    f.plate("lip", [rrect(i0 - 1, i0 - 1, i1 + 1, i1 + 1, 2), list(reversed(rrect(i0 + lip, i0 + lip, i1 - lip, i1 - lip, 2)))], 1, 0.5, -3,
            mats["lip"])
    c = m + band / 2
    for x, y in ((c, c), (size - c, c), (c, size - c), (size - c, size - c)):
        f.plate("stud", [circle(x, y, stud, 32)], 3, stud * 0.7, 10, mats["brass"])
    s = m + band + 10   # the corner square (bar ends, mitre and stud) and a little paper-side margin stay unstretched
    f.render(name, (s, s, s, s), (m + 4, size // 3, m + band - 4, size * 2 // 3), tune=[mats["wood_h"], mats["wood_v"]])
    _ = radius


def paper_face():
    f = Frame(512, 512)
    f.plate("paper", [rrect(-8, -8, 520, 520, 1)], 1, 0, 0, mats["paper"])
    f.render("paper_face", (0, 0, 0, 0), (0, 0, 512, 512), tune=[mats["paper"]], post=make_seamless)


def ribbon():
    f = Frame(512, 152)
    for flip in (False, True):   # the tails, folded behind the band, notched, a shade darker
        tail = [(4, 22), (60, 22), (60, 142), (4, 142), (26, 82)]
        fold = [(40, 10), (60, 22), (40, 22)]
        if flip:
            tail = [(512 - x, y) for x, y in reversed(tail)]
            fold = [(512 - x, y) for x, y in reversed(fold)]
        f.plate("tail", [tail], 4, 3, -10, mats["cloth_back"])
        f.plate("fold", [fold], 2, 1, -4, mats["cloth_fold"])
    f.plate("cloth", [[(40, 10), (472, 10), (472, 130), (40, 130)]], 6, 4, 0, mats["cloth"])
    for y in (22, 118):   # the zari line, stitched along each edge
        f.plate("zari", [rrect(48, y - 2, 464, y + 2, 1.9, 2)], 1.5, 1.0, 12, mats["zari"])
    f.render("ribbon", (64, 0, 64, 0), (120, 36, 392, 104), tune=[mats["cloth"], mats["cloth_back"]])


def raised(name, face_mat, lip_mat, w=384, h=192, r=52, lip=18, slice_=(60, 56, 60, 76)):
    """A button face standing on its darker lip: today's 4-unit edge and 9-unit bottom, now a solid piece."""
    f = Frame(w, h)
    f.plate("lip", [rrect(4, 4, w - 4, h - 4 - lip, r)], 8, 6, -8, lip_mat)
    f.plate("face", [rrect(4, 4 + lip, w - 4, h - 4, r - 2)], 10, 9, 0, face_mat)
    f.render(name, slice_, (w // 3, h // 2, w * 2 // 3, h - 30), tune=[face_mat, lip_mat])


def sunk(name, face_mat, w=384, h=192, r=52, slice_=(60, 56, 60, 76)):
    """A dim tab: the face sits low, no lip below it."""
    f = Frame(w, h)
    f.plate("face", [rrect(4, 4 + 9, w - 4, h - 4 - 9, r - 2)], 4, 4, -6, face_mat)
    f.render(name, slice_, (w // 3, h // 2 - 20, w * 2 // 3, h // 2 + 20), tune=[face_mat])


def disc(name, enamel):
    f = Frame(320, 320)
    f.plate("rim", [circle(160, 160, 156), list(reversed(circle(160, 160, 138)))], 10, 7, 0, mats["brass"])
    f.plate("face", [circle(160, 160, 140)], 8, 10, -3, mats[enamel])
    f.render(name, (0, 0, 0, 0), (110, 110, 210, 210), tune=[mats[enamel]])


def badge():
    f = Frame(160, 128)
    f.plate("rim", [rrect(4, 4, 156, 124, 60)], 6, 5, 0, mats["cream"])
    f.plate("face", [rrect(12, 12, 148, 116, 52)], 8, 9, 3, mats["badge"])
    f.render("badge", (64, 0, 64, 0), (56, 40, 104, 88), tune=[mats["badge"]])


def help_ring():
    f = Frame(192, 192)
    f.plate("ring", [circle(96, 96, 92), list(reversed(circle(96, 96, 74)))], 9, 6, 0, mats["brass"])
    f.plate("face", [circle(96, 96, 76)], 4, 6, -4, mats["ring_face"])
    f.render("help_ring", (0, 0, 0, 0), (66, 66, 126, 126), tune=[mats["ring_face"]])


sc, cam = RR.start()
# The map's sun and sky, unchanged. A card faces the camera, so the sun meets it at a slant: the camera's exposure (not a light)
# is raised so paper can read as cream paper rather than grey.
sc.view_settings.exposure = 0.65
for o in list(bpy.data.objects):
    if o.type == "MESH":
        bpy.data.objects.remove(o)
bpy.context.view_layer.update()
os.makedirs(OUT, exist_ok=True)
mats = {
    "wood_h": wood("wood_h", WOOD_LIGHT, WOOD_DARK, False),
    "wood_v": wood("wood_v", WOOD_LIGHT, WOOD_DARK, True),
    "lip": solid("lip", 0x3A2410, 0.7),
    "brass": solid("brass", BRASS, 0.32, metal=0.9),
    "paper": paper("paper"),
    "cloth": cloth("cloth"),
    "cloth_back": cloth("cloth_back", 0.78),
    "cloth_fold": cloth("cloth_fold", 0.45),
    "zari": solid("zari", ZARI, 0.35, metal=0.8),
    "stone": solid("stone", STONE, 0.85, grain=0.15),
    "stone_lip": solid("stone_lip", 0x8A8372, 0.85),
    "secondary": solid("secondary", SECONDARY, 0.35, metal=0.55, coat=0.3),
    "secondary_lip": solid("secondary_lip", 0x8A5E22, 0.45, metal=0.5),
    "pill": wood("pill", PILL_LIGHT, PILL_DARK, False),
    "pill_lip": solid("pill_lip", 0x22140A, 0.6),
    "tab_on": wood("tab_on", WOOD_LIGHT, WOOD_DARK, False),
    "tab_on_lip": solid("tab_on_lip", 0x3A2410, 0.6),
    "tab_off": wood("tab_off", TAB_OFF_LIGHT, TAB_OFF_DARK, False, rough=0.75),
}
for k, v in ENAMEL.items():
    mats[k] = solid(k, v, 0.3, coat=0.3)
mats["badge"] = solid("badge", ENAMEL["red"], 0.3, coat=0.3)
mats["ring_face"] = solid("ring_face", ENAMEL["cream"], 0.3, coat=0.3)
for k in ("primary", "danger"):
    mats[k + "_lip"] = solid(k + "_lip", {"primary": 0x1E4A0C, "danger": 0x6A160C}[k], 0.4, coat=0.4)

rows = []
timber_frame("sheet_frame", 512, 36, 9, 8)
timber_frame("card_frame", 384, 28, 7, 8)
paper_face()
ribbon()
raised("button_primary", mats["primary"], mats["primary_lip"])
raised("button_secondary", mats["secondary"], mats["secondary_lip"])
raised("button_danger", mats["danger"], mats["danger_lip"])
raised("button_disabled", mats["stone"], mats["stone_lip"])
raised("pill", mats["pill"], mats["pill_lip"], w=256, h=160, r=44, lip=14, slice_=(52, 52, 52, 52))
disc("disc", "sand")
disc("disc_red", "red")
disc("disc_green", "green")
badge()
raised("tab_on", mats["tab_on"], mats["tab_on_lip"])
sunk("tab_off", mats["tab_off"])
help_ring()

path = os.path.join(OUT, "ui-skin.json")
data = {}
if os.path.exists(path):
    with open(path) as f:
        data = json.load(f)
data["unitPx"] = 2
data["frames"] = rows
with open(path, "w") as f:
    json.dump(data, f, indent=1)
    f.write("\n")
print("rendered", [(r["name"], r["face"]) for r in rows])
