"""
US-373 (ADR 0388, Preview 104): the town's street lamp, as along any Indian village road: a grey concrete pole with a steel arm and a flat LED head.

  street_lamp_x, street_lamp_xb   the arm towards the map's +x (lower right) and -x (upper left)
  street_lamp_y, street_lamp_yb   the arm towards +y (upper right) and -y (lower left)
Their light at night is the map's own (MapPresenter.Lamps), not part of the picture. Each is framed to itself.
"""
from mathutils import Matrix, Vector

R = S = A = G = F = B = None   # set by install()

TALL, REACH = 0.235, 0.062     # a little under a house's roof; the head hangs over the verge, not the lane


def lamp(dx, dy):
    steel = B.mat("lampSteel", 0x8F979C, rough=0.4, metal=0.75, grain=0.08, scale=160.0)
    head = B.mat("lampHead", 0x3E454B, rough=0.45, metal=0.5)
    glass = B.mat("lampGlass", 0xF4EFD6, rough=0.25, coat=0.5)
    o = [R.cylinder("pole", 0.0082, 0.0055, TALL, (0, 0, TALL / 2), F.concrete(0), segs=12, smooth=True, outline=False),
         R.cylinder("foot", 0.0150, 0.0125, 0.010, (0, 0, 0.005), F.concrete(1), segs=12, smooth=True, outline=False),
         B.box("fuseBox", (0.013, 0.013, 0.020), (-dx * 0.009 - dy * 0.004, -dy * 0.009 + dx * 0.004, 0.075), steel, bevel=0.0015)]
    at = Vector((0, 0, TALL - 0.014))
    for k in range(5):          # the arm rises and levels out
        t = (k + 1) / 5
        to = Vector((dx * REACH * t, dy * REACH * t, TALL - 0.014 + 0.024 * (1 - (1 - t) ** 2)))
        o.append(F.rod("arm%d" % k, at, to, 0.0032, steel, segs=8))
        at = to
    long, wide = 0.040, 0.016
    size = (long, wide, 0.0060) if dx else (wide, long, 0.0060)
    o.append(B.box("head", size, (at.x + dx * 0.014, at.y + dy * 0.014, at.z), head, bevel=0.0020))
    o.append(B.box("glass", (size[0] * 0.8, size[1] * 0.8, 0.0024), (at.x + dx * 0.014, at.y + dy * 0.014, at.z - 0.0036), glass))
    return R.group(o, scale=1.0)


def install(render, samples, animals, ground, farm, business):
    """Returns the builders by name."""
    global R, S, A, G, F, B
    R, S, A, G, F, B = render, samples, animals, ground, farm, business
    return {"street_lamp_x": lambda: lamp(1, 0), "street_lamp_xb": lambda: lamp(-1, 0), "street_lamp_y": lambda: lamp(0, 1), "street_lamp_yb": lambda: lamp(0, -1)}
