"""
US-282 (spec 032 §3.14): the last old map pictures, realistic: a fire's flames (8 frames that loop), its smoke, and the two signs.

Built at the old models' places and measures (render.py's model_fire_flames, model_fire_smoke, model_sign, model_sign_locked), so each
picture keeps today's frame and anchor (AC-1); the flames' frames are all held to `fire_flames`'s frame.

  fire_flames_0..7  tongues of fire, glowing (emission, no light cast), their edges broken by a noise that goes round a circle once in the
                    8 frames, so the loop closes; the tongues' height and lean breathe with it
  fire_smoke        dark smoke rising off a burning roof, soft volumes like the chimneys' (real_business.smoke)
  sign_sale         a weathered plank board on a post, a gold coin painted on it
  sign_locked       the same board with a brass padlock hanging on a nail

Used by render_real.py.
"""
import math

import bpy
from mathutils import Matrix, Vector

R = S = A = G = F = B = None

FLAME_FRAMES = 8   # spec 032 §3.14: played at 10 a second (Sim.View FireFlicker)

# (cx, w, h, lean) of each tongue, as render.py's flame_parts: the two behind, then the big one in front
TONGUES = ((-0.065, 0.05, 0.15, -0.012), (0.065, 0.046, 0.13, 0.012), (0.0, 0.07, 0.24, 0.006))
FIRES = ((0.0, 2.2), (-0.2, 1.4))   # (x, size) of the two fires on a roof, as model_fire_flames


def flame_material(name, frame, seed, height):
    """Glowing fire: emission over transparency, no light cast. A tongue is opaque and hottest low in its heart (how squarely a point
    faces the camera), deep orange-red at its rim, and breaks into wisps toward its tip; the wisps come from a noise whose sample point
    goes round a circle once in FLAME_FRAMES frames, so frame 8 is frame 0."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    n = nt.nodes.new

    def op(kind, a, b=None, clamp=False):
        node = n("ShaderNodeMath")
        node.operation = kind
        node.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                node.inputs[i].default_value = v
            else:
                nt.links.new(v, node.inputs[i])
        return node.outputs[0]

    out, mix, clear, glow = n("ShaderNodeOutputMaterial"), n("ShaderNodeMixShader"), n("ShaderNodeBsdfTransparent"), n("ShaderNodeEmission")
    facing = n("ShaderNodeLayerWeight")
    facing.inputs["Blend"].default_value = 0.5
    co, sep = n("ShaderNodeTexCoord"), n("ShaderNodeSeparateXYZ")
    nt.links.new(co.outputs["Object"], sep.inputs["Vector"])
    phase = 2 * math.pi * frame / FLAME_FRAMES
    shift = n("ShaderNodeVectorMath")
    shift.operation = "ADD"
    shift.inputs[1].default_value = (0.35 * math.cos(phase) + seed, 0.0, 0.35 * math.sin(phase))   # round a circle: frame 8 is frame 0
    nt.links.new(co.outputs["Object"], shift.inputs[0])
    noise = n("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 14.0
    noise.inputs["Detail"].default_value = 3.0
    noise.inputs["Roughness"].default_value = 0.5
    nt.links.new(shift.outputs["Vector"], noise.inputs["Vector"])

    heart = op("SUBTRACT", 1.0, facing.outputs["Facing"])          # 0 at the rim, 1 facing the camera
    hgt = op("DIVIDE", sep.outputs["Z"], height, clamp=True)        # 0 at the base, 1 at the tip
    body = op("MULTIPLY", heart, 1.7, clamp=True)                   # opaque inside a soft rim
    wisp = n("ShaderNodeMapRange")
    wisp.inputs["From Min"].default_value, wisp.inputs["From Max"].default_value = 0.38, 0.58
    nt.links.new(noise.outputs["Fac"], wisp.inputs["Value"])
    tip = op("POWER", hgt, 2.5)
    torn = op("ADD", op("MULTIPLY", wisp.outputs["Result"], tip), op("SUBTRACT", 1.0, tip))   # whole low down, torn by the noise near the tip
    base = op("DIVIDE", hgt, 0.10, clamp=True)                       # the round bottom melts into what burns
    alpha = op("MULTIPLY", op("MULTIPLY", op("MULTIPLY", body, torn), op("SUBTRACT", 1.08, op("POWER", hgt, 2.0))), base, clamp=True)
    heat = op("ADD", op("MULTIPLY", heart, op("SUBTRACT", 1.0, op("MULTIPLY", hgt, 0.85))), op("MULTIPLY", op("SUBTRACT", noise.outputs["Fac"], 0.5), 0.35), clamp=True)
    ramp = n("ShaderNodeValToRGB")
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.0, (0.40, 0.02, 0.0, 1)
    els[1].position, els[1].color = 1.0, (1.0, 0.86, 0.45, 1)
    for pos, col in ((0.25, (0.85, 0.10, 0.0, 1)), (0.5, (1.0, 0.30, 0.0, 1)), (0.75, (1.0, 0.55, 0.05, 1))):
        e = els.new(pos)
        e.color = col
    nt.links.new(heat, ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], glow.inputs["Color"])
    glow.inputs["Strength"].default_value = 1.0
    nt.links.new(alpha, mix.inputs["Fac"])
    nt.links.new(clear.outputs["BSDF"], mix.inputs[1])
    nt.links.new(glow.outputs["Emission"], mix.inputs[2])
    nt.links.new(mix.outputs["Shader"], out.inputs["Surface"])
    return m


def tongue(name, x, w, h, lean, m, phase=0.0, lick=0.0):
    """One tongue of flame standing on z = 0: a rounded base and a long taper leaning `lean` at its tip; its object origin at the base,
    so the material's height runs from 0 up."""
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=1.0)
    for v in bm.verts:
        t = (v.co.z + 1.0) / 2.0                                   # 0 at the bottom pole, 1 at the tip
        r = (w / 2) * 2.8 * math.sqrt(t) * (1.0 - t) ** 1.2         # a teardrop: widest a third of the way up
        k = math.hypot(v.co.x, v.co.y)
        ux, uy = (v.co.x / k, v.co.y / k) if k > 1e-6 else (0.0, 0.0)
        sway = lick * w * t ** 1.5 * math.sin(t * 6.5 + phase)     # the tongue licks: an S that travels up it frame by frame
        v.co.x, v.co.y, v.co.z = ux * r + lean * t * t + sway, uy * r * 0.55, t * h
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(m)
    ob.location = (x, 0, 0)
    return ob


def flames(frame):
    """The two fires of model_fire_flames, their tongues side by side across the screen (the camera's right, on the ground) and thin
    toward the camera, so each tongue shows its face."""
    cam = bpy.context.scene.camera
    bpy.context.view_layer.update()
    right = cam.matrix_world.to_3x3() @ Vector((1, 0, 0))
    right.z = 0
    right.normalize()
    toward = Vector((-right.y, right.x, 0))
    if (cam.matrix_world.to_3x3() @ Vector((0, 0, 1))).dot(toward) < 0:
        toward = -toward
    turn = Matrix((right, toward, (0, 0, 1))).transposed().to_4x4()
    o = []
    phase = 2 * math.pi * frame / FLAME_FRAMES
    for fi, (fx, k) in enumerate(FIRES):
        for i, (cx, w, h, lean) in enumerate(TONGUES):
            beat = math.sin(phase + 1.7 * i + 2.3 * fi)
            # each tongue and two small licks at its shoulders
            for j, (dx, kw, kh, out) in enumerate(((0.0, 1.0, 1.0, 0.0), (-0.30, 0.45, 0.6, -0.25), (0.30, 0.42, 0.52, 0.25))):
                hh = h * k * kh * 0.86 * (1.0 + (0.08 if j == 0 else 0.2) * math.sin(phase + 1.7 * i + 2.3 * fi + 2.1 * j))   # the tallest beat stays inside the frame, so all 8 share one
                ww = w * k * kw * (1.0 - 0.05 * beat)
                ll = (lean + out * w * 0.5 + 0.012 * math.sin(phase * 2 + i + j)) * k
                m = flame_material("flame%d_%d_%d_%d" % (fi, i, j, frame), frame, 3.1 * i + 7.7 * fi + 1.3 * j, hh)
                t = tongue("tongue%d_%d_%d" % (fi, i, j), 0.0, ww, hh, ll, m, phase + 1.9 * i + 2.7 * fi + 1.1 * j, 0.5 if j == 0 else 0.7)
                t.matrix_world = (Matrix.Translation(right * (fx + cx * k + dx * w * k) * R.BUILDING_SCALE + toward * (0.004 * (2 - i) + 0.03 * fi - 0.002 * j) * R.BUILDING_SCALE)
                                  @ turn @ Matrix.Diagonal((R.BUILDING_SCALE,) * 3 + (1,)))
                o.append(t)
    bpy.context.scene.view_settings.view_transform = "Standard"   # fire is its own light: AgX would pale its orange to peach
    return o


def fire_smoke():
    """Dark smoke off a burning roof: soft volumes rising and spreading, as the old three puffs stood."""
    return B.smoke("fireSmoke", (0.0, 0.0, 0.0), R.BUILDING_SCALE,
                   ((0.0, 0.06, 0.05), (0.02, 0.13, 0.065), (0.05, 0.21, 0.08), (0.02, 0.29, 0.08), (-0.02, 0.345, 0.06)), 0.30, 38.0, 5)


def board(o, face_hex):
    """A weathered post and a board of two planks, as model_sign: post 0.22 high, board 0.13 x 0.09 at 0.17."""
    post = F.wood(1)
    o.append(B.box("post", (0.016, 0.016, 0.23), (0, 0, 0.105), post, bevel=0.002))
    for k, (dz, hexv) in enumerate(((0.0225, face_hex), (-0.0225, face_hex - 0x0A0A08))):
        o.append(B.box("plank%d" % k, (0.13, 0.012, 0.043), (0, -0.012, 0.17 + dz), B.mat("signPlank%d" % k, hexv, rough=0.85, grain=0.35, scale=70.0), bevel=0.0025))
    for x in (-0.05, 0.05):   # nails
        for dz in (0.0225, -0.0225):
            o.append(B.cyl("nail", 0.0022, 0.0022, 0.002, (x, -0.0185, 0.17 + dz), B.mat("nail", 0x3A3632, rough=0.6, metal=0.6), segs=8, rot=B.lie("y")))


def sign_sale():
    o = []
    board(o, 0xB39668)
    ring, coin = B.mat("coinPaintDark", 0xB07A10, rough=0.55, grain=0.12, scale=120.0), B.mat("coinPaint", 0xE2AE2A, rough=0.5, grain=0.12, scale=120.0)
    o.append(B.cyl("coin", 0.027, 0.027, 0.0012, (0, -0.0186, 0.17), ring, segs=32, rot=B.lie("y")))
    o.append(B.cyl("coinFace", 0.0215, 0.0215, 0.0014, (0, -0.0190, 0.17), coin, segs=32, rot=B.lie("y")))
    o.append(B.cyl("coinHeart", 0.012, 0.012, 0.0016, (0, -0.0193, 0.17), ring, segs=24, rot=B.lie("y")))
    return R.group(o, rot_z=math.radians(45), scale=R.BUILDING_SCALE)


def sign_locked():
    o = []
    board(o, 0xA58F6C)
    brass, steel = B.brass(), B.steel()
    o.append(B.box("lockBody", (0.036, 0.011, 0.03), (0, -0.0235, 0.158), brass, bevel=0.004))
    for k in range(25):   # the shackle: a steel arch of round bar over the body
        a = math.pi * k / 24
        o.append(B.ball("shackle%d" % k, 0.0024, (0.0105 * math.cos(a), -0.0235, 0.172 + 0.0105 * math.sin(a)), steel, segs=10, rings=6))
    for x in (-0.0105, 0.0105):
        o.append(B.cyl("shackleLeg", 0.0024, 0.0024, 0.006, (x, -0.0235, 0.171), steel, segs=10))
    o.append(B.cyl("keyhole", 0.0035, 0.0035, 0.0015, (0, -0.0295, 0.161), B.mat("keyhole", 0x1E1812, rough=0.9), segs=10, rot=B.lie("y")))
    o.append(B.cyl("hangNail", 0.0024, 0.0024, 0.006, (0, -0.0185, 0.188), B.mat("nail", 0x3A3632, rough=0.6, metal=0.6), segs=8, rot=B.lie("y")))
    return R.group(o, rot_z=math.radians(45), scale=R.BUILDING_SCALE)


def install(render, samples, animals, ground, farm, business):
    """Returns (sprites, bases): the builders by name, and for each the recorded picture whose frame it is held to."""
    global R, S, A, G, F, B
    R, S, A, G, F, B = render, samples, animals, ground, farm, business
    sprites = {"fire_smoke": fire_smoke, "sign_sale": sign_sale, "sign_locked": sign_locked}
    for f in range(FLAME_FRAMES):
        sprites["fire_flames_%d" % f] = (lambda f=f: lambda: flames(f))()
    bases = {name: name for name in sprites}
    for f in range(FLAME_FRAMES):
        bases["fire_flames_%d" % f] = "fire_flames"
    return sprites, bases
