"""
US-281 (spec 032 §3.13): the guide arrow and the three markers as material pieces facing the screen, in the realistic scene's light.

  mark_arrow     the first session's guide arrow: the old outline (SpriteBank.GuideArrow's 64 x 84 polygon) as bevelled gold on a cream
                 rim, its pivot at the tip, drawn 0.11 units wide (was 0.20; the owner, 2026-12-02: small, must not obstruct)
  marker_ready   a green enamel disc with a white tick       } on a cream rim, about 0.17 units across (was a 0.35-wide balloon),
  marker_spoil   an amber disc with a white "!"             } standing on its bottom edge (pivot 0.5, 0) where the old balloon's
  marker_pest    a red disc with a white beetle              } stand stood (Preview 35, option A)

Each piece is modelled in frame pixels at 8x (1,056 px a unit) and rendered at its size in the game, so the game draws it at scale 1.

Run headless from the repository root:
    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P tools/blender/real_marks.py
FTC_ART_OUT sends the files somewhere else (a preview).
"""
import importlib.util
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = [a for a in sys.argv if a != "--"]   # render_real reads its own names after "--": none here
_spec = importlib.util.spec_from_file_location("render_real", os.path.join(HERE, "render_real.py"))
RR = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(RR)

import bpy
from mathutils import Vector

PPU_GAME = 1056
CREAM, WHITE, GOLD = 0xFFF3CF, 0xFFFDF6, 0xD08A00   # gold deeper than the old 0xFAC233: AgX pales bright colours (three trials)
FACE = {"ready": 0x2F7F24, "spoil": 0xD07A00, "pest": 0xB0321F}   # deeper than they look, for the same reason

ARROW = [(32, 4), (60, 40), (43, 40), (43, 80), (21, 80), (21, 40), (4, 40)]   # SpriteBank.GuideArrow's polygon at 1x, y up, anticlockwise
ARROW_SIZE = (116, 152)   # the 512 x 672 model drawn at about 0.23 of it: 0.11 x 0.14 units


def material(name, hexv, rough, metal=0.0, coat=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = RR.R.srgb(hexv)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Coat Roughness"].default_value = 0.1
    return m


def circle(cx, cy, r, n=48):
    return [(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n)) for k in range(n)]


def ccw(pts):
    a = sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts)))
    return pts if a > 0 else list(reversed(pts))


def grown(points, r, steps=8):
    """The outline (anticlockwise) grown by r with round outer corners, as a round pen along each edge would draw it."""
    n = len(points)
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(points[i - 1]), Vector(points[i]), Vector(points[(i + 1) % n])
        d0, d1 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n0, n1 = Vector((d0.y, -d0.x)), Vector((d1.y, -d1.x))   # outward for an anticlockwise outline
        cross = d0.x * d1.y - d0.y * d1.x
        if cross > 1e-6:      # an outer corner: an arc from one edge's normal to the next
            a0, a1 = math.atan2(n0.y, n0.x), math.atan2(n1.y, n1.x)
            while a1 < a0:
                a1 += 2 * math.pi
            for k in range(steps + 1):
                a = a0 + (a1 - a0) * k / steps
                out.append((p1.x + r * math.cos(a), p1.y + r * math.sin(a)))
        elif cross < -1e-6:   # an inner corner: where the two offset edges cross
            q0, q1 = p0 + n0 * r, p1 + n1 * r
            t = ((q1 - q0).x * d1.y - (q1 - q0).y * d1.x) / cross
            c = q0 + d0 * t
            out.append((c.x, c.y))
        else:
            out.append(tuple(p1 + n0 * r))
    return out


class Piece:
    """One sprite: w x h frame px at 8x, pivot normalised; plates are filled 2D curves, extruded and bevelled, facing the camera."""

    def __init__(self, w, h, px, py):
        self.w, self.h, self.px, self.py = w, h, px, py
        self.objs = []

    def plate(self, name, pts, extrude, bevel, z, mat, grow=0):
        ppu = RR.R.PX_PER_UNIT
        shape = grown(ccw(pts), grow) if grow else ccw(pts)
        cu = bpy.data.curves.new(name, "CURVE")
        cu.dimensions = "2D"
        cu.fill_mode = "BOTH"
        sp = cu.splines.new("POLY")
        sp.points.add(len(shape) - 1)
        for p, (x, y) in zip(sp.points, shape):
            p.co = ((x - self.w / 2) / ppu, (y - self.h / 2) / ppu, 0, 1)
        sp.use_cyclic_u = True
        cu.offset = -bevel / ppu     # Blender grows the outline by the bevel: take it back so the silhouette stays
        cu.extrude = extrude / ppu
        cu.bevel_depth = bevel / ppu
        cu.bevel_resolution = 4
        ob = bpy.data.objects.new(name, cu)
        bpy.context.scene.collection.objects.link(ob)
        ob.data.materials.append(mat)
        ob.matrix_world = cam.matrix_world.to_3x3().to_4x4() @ RR.Matrix.Translation((0, 0, z / ppu))
        self.objs.append(ob)

    def render(self, name, size=None):
        """Renders the frame; size draws the same frame at fewer pixels (the piece smaller in the game)."""
        ppu = RR.R.PX_PER_UNIT
        w, h = size or (self.w, self.h)
        sc.render.resolution_x, sc.render.resolution_y = w, h
        cam.data.ortho_scale = max(self.w, self.h) / ppu
        cam.location = cam.matrix_world.to_3x3() @ Vector((0, 0, 10))
        bpy.context.view_layer.update()
        sc.render.filepath = os.path.join(OUT, name + ".png")
        bpy.ops.render.render(write_still=True)
        for o in self.objs:
            bpy.data.objects.remove(o)
        rows[name] = {"name": name, "w": w, "h": h, "pivotX": self.px, "pivotY": self.py, "ppu": PPU_GAME}


def icon(kind, cx, cy, s):
    """The marker's sign as filled outlines of size s around (cx, cy): a tick, an exclamation mark, a beetle."""
    if kind == "ready":
        pts = [(-0.42, 0.02), (-0.24, 0.20), (-0.10, 0.04), (0.28, 0.44), (0.46, 0.27), (-0.10, -0.32)]
        return [[(cx + x * s, cy + y * s) for x, y in pts]]
    if kind == "spoil":
        bar = [(-0.10, -0.05), (0.10, -0.05), (0.13, 0.46), (-0.13, 0.46)]
        return [[(cx + x * s, cy + y * s) for x, y in bar], circle(cx, cy - 0.30 * s, 0.12 * s, 24)]
    body = [(cx + 0.30 * s * math.cos(a), cy - 0.06 * s + 0.36 * s * math.sin(a)) for a in [2 * math.pi * k / 32 for k in range(32)]]
    head = circle(cx, cy + 0.36 * s, 0.15 * s, 20)
    legs = []
    for side in (-1, 1):
        for j, y in enumerate((0.14, -0.06, -0.26)):
            x0, x1 = side * 0.24, side * 0.46
            y1 = y + (0.10 if j == 0 else -0.08 if j == 2 else 0.0)
            pts = [(x0, y - 0.035), (x1, y1 - 0.035), (x1, y1 + 0.035), (x0, y + 0.035)]
            legs.append([(cx + x * s, cy + y * s) for x, y in pts])
    return [body, head] + legs


def marker(kind):
    p = Piece(208, 208, 0.5, 0.0)
    p.plate("rim", circle(104, 104, 82), 8, 6, -12, mats["cream"], grow=10)
    p.plate("face", circle(104, 104, 82), 10, 10, 0, mats[kind])
    for i, part in enumerate(icon(kind, 104, 104, 112)):
        p.plate("sign%d" % i, part, 6, 3, 12, mats["white"])
    p.render("marker_" + kind)


def arrow():
    p = Piece(64 * 8, 84 * 8, 0.5, 0.0)
    outline = [(x * 8, y * 8) for x, y in ARROW]
    p.plate("rim", outline, 6, 5, -18, mats["cream"], grow=3.2 * 8)   # the old 3.2 px white rim
    p.plate("gold", outline, 8, 16, 0, mats["gold"])
    p.render("mark_arrow", ARROW_SIZE)


sc, cam = RR.start()
for o in list(bpy.data.objects):
    if o.type == "MESH":
        bpy.data.objects.remove(o)
bpy.context.view_layer.update()   # the camera's matrix is stale until the scene updates
OUT = os.environ.get("FTC_ART_OUT") or RR.OUT
mats = {"cream": material("cream", CREAM, 0.5, coat=0.2), "white": material("white", WHITE, 0.4, coat=0.3), "gold": material("gold", GOLD, 0.35, 0.6, 0.3)}
for k, v in FACE.items():
    mats[k] = material(k, v, 0.35, coat=0.5)
rows = {}
for k in FACE:
    marker(k)
arrow()
path = os.path.join(OUT, "sprites.json")
if os.path.exists(path):
    with open(path) as f:
        data = json.load(f)
    byname = {s["name"]: s for s in data["sprites"]}
    byname.update(rows)
    data["sprites"] = [byname[k] for k in sorted(byname)]
    with open(path, "w") as f:
        json.dump(data, f, indent=1)
        f.write("\n")
print("rendered", sorted(rows))
