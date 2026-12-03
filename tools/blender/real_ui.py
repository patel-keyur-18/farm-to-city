"""
US-284 (spec 033 §3.1, ADR 0200): the UI's one rendered piece, the madder ribbon behind a sheet's title, in the realistic map's light
(Cycles, AgX, the sun at 60 degrees, sky fill, no outline), facing the camera. Everything else in the UI is today's glossy look drawn in
code, recoloured (the owner, 2026-12-03, Preview 38 option A: the material frames of Preview 37 were not taken).

  ribbon   madder cloth (face #8F2B1E, a cream title 7.0:1) with notched tails folded behind and a gold zari line along each edge;
           a 9-slice [64, 0, 64, 0] drawn at 2 texture pixels a UI unit (unitySliceScale 0.5), 76 units tall

Its face colour is tuned to the target and measured from the render into ui-skin.json (`face`), so the contrast test reads what is drawn.

Run headless from the repository root:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/real_ui.py
FTC_ART_OUT sends the file somewhere else (a preview).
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

# Base colours are set deeper than the measured face they give: AgX pales and the sky tints (measured, then tuned and graded).
MADDER, ZARI = 0x7E2216, 0xE8C450
TARGET = {"ribbon": 0x8F2B1E}   # the face the title sits on (sRGB)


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


# ---------------------------------------------------------------- the frames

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


sc, cam = RR.start()
# The map's sun and sky, unchanged. A flat piece faces the camera, so the sun meets it at a slant: the camera's exposure (not a light)
# is raised a little.
sc.view_settings.exposure = 0.65
for o in list(bpy.data.objects):
    if o.type == "MESH":
        bpy.data.objects.remove(o)
bpy.context.view_layer.update()
os.makedirs(OUT, exist_ok=True)
mats = {
    "cloth": cloth("cloth"),
    "cloth_back": cloth("cloth_back", 0.78),
    "cloth_fold": cloth("cloth_fold", 0.45),
    "zari": solid("zari", ZARI, 0.35, metal=0.8),
}
rows = []
ribbon()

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
