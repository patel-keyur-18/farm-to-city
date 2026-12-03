"""
US-281 (spec 032 §3.13): the map's flat marks, rendered once at 8x (1,056 px a unit) in place of SpriteBank's runtime Painter at 132.

Every acre mark is the acre's old 140 x 74 layout at 8x (1120 x 592), pivot centre, so its world size, pivot and the hatch's UVs stay:
  mark_oval   the contact oval (old `contactShadow`, 132 x 66): one smooth fade in place of four stepped rings
  mark_ring   the selection ring: a thin feathered cream line on the acre's edge (Preview 35, option A); the game pulses and tints it
  mark_lit    the lit acre: a white glow from the edge in, a soft edge line and a faint wash (option A); the game tints it green
  mark_smoke  the kiln's smoke acres: a smoky grey veil and a soft red line in their own colours, never tinted (option A)
  mark_hatch  the overlay's smoke hatch: a smoky red-grey veil and a red glow inside the edge (option B)
The guide arrow and the three markers are Blender renders: real_marks.py.

Plain Python with Pillow, from the repository root:
    python3 tools/blender/marks.py
FTC_ART_OUT sends the files somewhere else (a preview).
"""
import json
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get("FTC_ART_OUT") or os.path.join(HERE, "..", "..", "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender")
PPU = 132 * 8          # the redesign's 8x (spec 032 §3.2)

W, H = 1120, 592       # the acre's 140 x 74 frame at 8x
CX, CY = 560, 296
HW, HH = 528, 264      # the acre's half width and height at 8x (old diamond (4..136, 4..70))
DIAMOND = [(CX, CY - HH), (CX + HW, CY), (CX, CY + HH), (CX - HW, CY)]

OVAL_CENTRE = 0.36     # the oval's opacity at its middle (the old four rings stacked to 0.27)
OVAL_POWER = 1.0       # opacity = centre x (1 - r^2)^power: no rings, no edge; 1.0 keeps the old oval's weight (0.18 against 0.20)
SHADE = (26, 31, 13)   # Painter.Shadow's colour (0.1, 0.12, 0.05)

CREAM = (255, 248, 228)
SMOKE_GREY, SMOKE_RED = (104, 92, 88), (206, 58, 38)
HATCH_VEIL, HATCH_RED = (146, 70, 60), (190, 50, 34)


def inset(k):
    return [(CX + (x - CX) * k, CY + (y - CY) * k) for x, y in DIAMOND]


def mask_poly(pts, ss=2):
    m = Image.new("L", (W * ss, H * ss), 0)
    ImageDraw.Draw(m).polygon([(x * ss, y * ss) for x, y in pts], fill=255)
    return m.resize((W, H), Image.LANCZOS)


def mask_line(pts, width, ss=2):
    """A closed round-pen line along pts, supersampled."""
    m = Image.new("L", (W * ss, H * ss), 0)
    d = ImageDraw.Draw(m)
    p = [(x * ss, y * ss) for x, y in pts] + [(pts[0][0] * ss, pts[0][1] * ss)]
    d.line(p, fill=255, width=max(1, int(width * ss)), joint="curve")
    r = width * ss / 2
    for x, y in p:
        d.ellipse((x - r, y - r, x + r, y + r), fill=255)
    return m.resize((W, H), Image.LANCZOS)


def scale(m, k):
    return m.point(lambda v: int(v * k))


def add(*ms):
    out = ms[0]
    for m in ms[1:]:
        out = ImageChops.add(out, m)
    return out


def rgba(alpha, rgb):
    im = Image.new("RGBA", (W, H), rgb + (0,))
    im.putalpha(alpha)
    return im


def noise(seed, cells, octaves=3):
    """Soft value noise (0-255): small seeded random grids blown up smoothly and summed."""
    rnd = random.Random(seed)
    acc = Image.new("L", (W, H), 0)
    amp, total, layers = 1.0, 0.0, []
    for o in range(octaves):
        cw, ch = cells[0] * 2 ** o, cells[1] * 2 ** o
        g = Image.new("L", (cw, ch))
        g.putdata([rnd.randint(0, 255) for _ in range(cw * ch)])
        layers.append((g.resize((W, H), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6)), amp))
        total += amp
        amp *= 0.5
    for g, a in layers:
        acc = ImageChops.add(acc, g.point(lambda v, a=a: int(v * a / total)))
    return acc


def rim_glow(reach, strength):
    """A glow inside the acre, brightest at its edge and gone about `reach` px in."""
    g = mask_line(DIAMOND, 6).filter(ImageFilter.GaussianBlur(reach / 2.2))
    g = g.point(lambda v: min(255, int(v * strength)))
    return ImageChops.multiply(g, mask_poly(DIAMOND))


def veil():
    """A smoky veil over the acre, fading at its edge and only a little uneven."""
    soft = mask_poly(inset(0.93)).filter(ImageFilter.GaussianBlur(22))
    return ImageChops.multiply(soft, noise(7, (8, 5)).point(lambda v: 170 + v // 3))


def row(name):
    return {"name": name, "w": W, "h": H, "pivotX": 0.5, "pivotY": 0.5, "ppu": PPU}


def save(name, im):
    im.save(os.path.join(OUT, name + ".png"))
    return row(name)


def oval():
    """The contact oval, 132 x 66 at 1x: one smooth fade from the middle to nothing at the old outer ring (60 x 30)."""
    w, h = 132 * 8, 66 * 8
    cx, cy, rx, ry = w / 2, h / 2, 60 * 8, 30 * 8
    img = Image.new("RGBA", (w, h), SHADE + (0,))
    alpha = []
    for y in range(h):
        dy = (y + 0.5 - cy) / ry
        for x in range(w):
            dx = (x + 0.5 - cx) / rx
            q = 1.0 - (dx * dx + dy * dy)
            alpha.append(round(255 * OVAL_CENTRE * q ** OVAL_POWER) if q > 0 else 0)
    a = Image.new("L", (w, h))
    a.putdata(alpha)
    img.putalpha(a)
    img.save(os.path.join(OUT, "mark_oval.png"))
    return {"name": "mark_oval", "w": w, "h": h, "pivotX": 0.5, "pivotY": 0.5, "ppu": PPU}


def ring():
    line = mask_line(DIAMOND, 10).filter(ImageFilter.GaussianBlur(5))
    return save("mark_ring", rgba(scale(line, 0.70), CREAM))


def lit():
    edge = scale(mask_line(DIAMOND, 14).filter(ImageFilter.GaussianBlur(5)), 0.95)
    return save("mark_lit", rgba(add(rim_glow(110, 4.5), edge, scale(mask_poly(DIAMOND), 0.16)), (255, 255, 255)))


def smoke():
    red = mask_line(DIAMOND, 16).filter(ImageFilter.GaussianBlur(5))
    return save("mark_smoke", Image.alpha_composite(rgba(scale(veil(), 0.62), SMOKE_GREY), rgba(red, SMOKE_RED)))


def hatch():
    return save("mark_hatch", Image.alpha_composite(rgba(scale(veil(), 0.72), HATCH_VEIL), rgba(rim_glow(100, 3.5), HATCH_RED)))


def main():
    os.makedirs(OUT, exist_ok=True)
    rows = [oval(), ring(), lit(), smoke(), hatch()]
    path = os.path.join(OUT, "sprites.json")
    if os.path.exists(path):
        with open(path) as f:
            data = json.load(f)
        byname = {s["name"]: s for s in data["sprites"]}
        for r in rows:
            byname[r["name"]] = r
        data["sprites"] = [byname[k] for k in sorted(byname)]
        with open(path, "w") as f:
            json.dump(data, f, indent=1)
            f.write("\n")
    for r in rows:
        print("drew", r)


if __name__ == "__main__":
    main()
