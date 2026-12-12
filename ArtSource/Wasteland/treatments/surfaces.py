"""Material wear, directional gouache and indexed night lighting."""

import bpy
import studio as s
from studio import (
    lamp,
    area,
    spark,
    beacon,
    dial,
    trim,
    paint,
    accent,
    steel,
    nick,
    rust,
    iron,
    glass,
    brass,
    rgb,
    V,
)
from graph import (
    add,
    amin,
    compositor,
    contours,
    coords,
    div,
    feed,
    frac,
    glow,
    gt,
    inv,
    lum,
    mag,
    mix,
    mul,
    node,
    noise,
    op,
    out,
    plus,
    power,
    prod,
    ramp,
    remap,
    spl,
    sq,
    sub,
    tuse,
    vdot,
    vec,
    vmul,
    vop,
)
from looks import rocks, sand, crew, model, newmat, palette, sky, remove_lights

gun = palette("""C1421E EFDDCD 879896 19262B 53606A CAB99B A9713F 863513 141B1E 212223 080F13 163341 3A3934 482A22 E8DCC1 C8240D 372A29
  804F34 936346 674C3A F8A05B
  A27751 A46840 914E34 532F24 EAA567 745142 643820
  FFE3A5 FF2514 FFA634 85EDFF FFAA5F""")
gouache = palette("""1E8993 FFF3AA 566D78 18253B 266576 C2D0AD E98A4C 96363C 221E36 34334E 151C34 163D60 444866 6C4948 FFF6DC FF3C16 3C2745
  A45555 C56848 472E59 FFCE80
  F0AA67 E67D46 B64342 693449 FFD37E A05256 993E3F
  FFFEC5 F43E25 FEAC31 38FFFF FFD28E""")
arcade = palette("""D22363 EFE6AE 516293 191E39 535B86 7DF2F6 FC6F45 993252 211738 373467 0E1122 135586 253B66 622A48 FCE9BE FF2C4F 312A52
  635389 464773 443257 9FAACC
  7473A8 755487 563C6B 494261 8F87AC 39518B 513978
  FFF9DE FF2452 FF633A 00EBFB FF5E3A""")


def physical(key, colors=gun):
    orig = s.fog
    s.fog = 0
    s.theme[key] = colors.get(key, s.theme.get(key, key))
    if key.startswith("+") or key in (beacon, dial):
        s.theme[key] = "+" + s.theme[key]
    m = s.material(key)
    s.fog = orig
    t = m.node_tree
    tuse(t)
    shader = t.nodes.get("Principled BSDF")
    if key.startswith("+") or key in (beacon, dial):
        t.nodes.get("Emission").inputs["Strength"].default_value = 18 if key != spark else 5.4
        return m
    g = node("NewGeometry")
    p = g.outputs["Position"]
    x, y, z = spl(p)
    norm = g.outputs["Normal"]
    albedo = shader.inputs["Base Color"]
    if not albedo.links:
        return m
    base = albedo.links[0].from_socket
    if key not in rocks:
        streak = noise(vmul(p, (8, 7, 1)), 3.5, 5)
        peel = noise(p, 41, 4)
        patch = add(mul(noise(p, 3.2, 5), 0.48), add(mul(peel, 0.29), mul(streak, 0.23)))
        if key in (paint, trim, iron, rust, steel, accent, crew.ivory):
            # Narrow chips at casting edges and dragged streaks of oxide.
            exposed = remap(add(patch, mul(g.outputs["Pointiness"], 0.173)), 0.676, 0.713)
            patina = mix("2c2323", "ce7c35", remap(noise(p, 16, 3), 0.35, 0.74))
            base = mix(base, patina, mul(0.86, exposed))
            scratch = remap(noise(vmul(p, (2, 1, 36)), 4.85, 4), 0.692, 0.729)
            base = mix(base, "dbcbad", mul(scratch, 0.51))
        if key not in sand:
            dust = mul(
                add(0.25, mul(vdot(norm, (0, 0, 1)), 0.14)), inv(remap(add(z, mul(streak, 0.6)), 0.23, 0.9))
            )
            base = mix(base, "b18863", mul(dust, remap(peel, 0.26, 0.65)))
        if key == glass:
            shader.inputs["Metallic"].default_value = 0.71
            feed(0.143, shader.inputs["Roughness"])
            base = mix("071922", "7e9a98", mul(0.12, patch))
        if key == sand[0]:
            vein = noise(vmul(p, (1.0, 5.0, 0.24)), 0.68, 4)
            base = mix(base, "463d36", mul(remap(vein, 0.31, 0.65), 0.54))
    feed(base, albedo)
    return m


def weather(scene):
    t = scene.world.node_tree
    t.nodes.clear()
    tuse(t)
    c = vmul(node("TexCoord").outputs["Normal"], -1.0)
    x, y, z = spl(c)
    v = noise(vmul(c, (1.0, 2.3, 4)), 4.7, 7)
    cont = add(z, mul(sub(v, 0.51), 0.31))
    color = ramp(
        remap(cont, -0.02, 0.241),
        [(0, "ffce83"), (0.34, "db9460"), (0.46, "6c747b"), (0.75, "223745"), (1, "132234")],
    )
    dist = vop("DISTANCE", c, tuple(V((-0.16, 1.0, 0.112)).normalized()))
    bright = mul(inv(remap(cont, 0.084, 0.16)), power(inv(remap(dist, 0, 0.324)), 2.4))
    color = plus(prod(color, add(0.65, v)), "ffc26b", mul(bright, 9.3))
    a = node("Background")
    feed(color, a.inputs[0])
    feed(2.0, a.inputs[1])
    b = node("Background")
    feed("86aecc", b.inputs[0])
    feed(0.68, b.inputs[1])
    n = node("MixShader")
    feed(node("LightPath").outputs["Is Camera Ray"], n.inputs[0])
    feed(b.outputs[0], n.inputs[1])
    feed(a.outputs[0], n.inputs[2])
    feed(n.outputs[0], node("OutputWorld").inputs[0])


def practical(pos, color, strength, size):
    d = bpy.data.lights.new("Lens", "POINT")
    d.energy = strength
    d.color = rgb(color)[:3]
    d.shadow_soft_size = size
    a = bpy.data.objects.new("Lens", d)
    s.scene.collection.objects.link(a)
    a.location = pos


def street(scene, chasing):
    weather(scene)
    if chasing:
        area((-2.2, 3.0, 6.0), (-7.0, 7.0, 4.0), 1473, 4.53, "f7c185")
        area((1.0, -0.97, 5.65), (-1.18, 3.0, 4.0), 677, 4.44, "fec67e")
        area((1.0, 14.0, 16.0), (7.0, 17.0, 6.0), 23312, 17.0, "ffd997")
    lamp((-0.69, 0.31, 0.47), "ffb875", 6.74, 0.075)
    area((-2.6, -3.7, 5.51), (-0.7, -0.61, 0.89), 443, 3.6, "fce0be")
    area((4.5, -2.8, 3.1), (1.61, 0.43, 1.3), 536, 3.9, "bedafa")
    area((3.6, 4.2, 4.4), (0.94, 0.45, 1.55), 913, 2.87, "ffc373")
    area((-3.81, 0.5, 2.65), (-2.21, -1.677, 1.35), 405, 2.6, "ff9866")
    practical((-2.15, -1.998, 1.706), "36e6ff", 0.8, 0.05)
    scene.cycles.samples = (13 if chasing else 24) if final else 5
    scene.cycles.max_bounces = 4
    scene.view_settings.exposure = -0.46
    model(scene, physical)
    scene.view_layers[0].use_pass_z = True
    r = compositor(scene)
    depth = r["Depth"]
    col = r["Image"]
    f = power(remap(depth, 10.27, 61.0), 0.89)
    pixel = coords(r["Image"], "Normalized")
    x, y, _ = spl(pixel)
    wind = noise(vmul(pixel, (1.35, 4.75, 1.0)), 4.0, 5)
    atmosphere = mix("9d7d68", "fbbb81", remap(wind, 0.23, 0.97))
    fade = mul(f, mul(gt(222.0, depth), add(0.293, mul(0.41, wind))))
    col = mix(col, atmosphere, mul(fade, 0.65 if chasing else 1.0))
    radius = add(sq(sub(x, 0.5)), sq(sub(y, 0.5)))
    col = prod(col, sub(1.1, mul(radius, 0.72)))
    col = glow(col, 0.42, 0.49, 1.6)
    col = glow(col, 0.33, 0.19, 2.0)
    grain = noise(coords(r["Image"]), 1.0, 1)
    col = prod(col, add(0.834, mul(0.325, grain)))
    out(col)


def main(sc, md, f, chasing):
    global mode, final
    mode = md
    final = f
    remove_lights(sc)
    if mode == "patina":
        street(sc, chasing)
    if mode == "gouache":
        painted(sc)
    if mode in ("pixels", "moon", "noir"):
        retro(sc, chasing)


def brushed(key):
    m, o, sh = newmat(key)
    color = gouache.get(key, s.theme.get(key, key)).lstrip("+")
    if key.startswith("+") or key in (beacon, dial):
        sh = node("Emission")
        feed(color, sh.inputs[0])
        feed(4.1, sh.inputs[1])
    else:
        g = node("NewGeometry")
        p = g.outputs["Position"]
        normal = g.outputs["Normal"]
        x, y, z = spl(p)
        landscape = key in sand or key in rocks
        d = 2.1 if landscape else 7.6
        shape = noise(p, d * 0.44, 2)
        st = vec(
            add(x, mul(y, 0.61)),
            add(add(z, mul(0.28, y)), mul(0.63, shape)),
            add(mul(x, 0.45), add(y, mul(z, 1.1))),
        )
        paint1 = noise(vmul(st, (1.0, 4.0, 0.67)), d, 1)
        paint2 = noise(vmul(st, (0.62, 9.0, 1.4)), d * 1.8, 1)
        weight = add(mul(paint1, 0.71), mul(0.29, paint2))
        base = prod(
            color, ramp(weight, [(0, 0.44), (0.37, 0.68), (0.48, 1.03), (0.56, 1.31), (0.63, 1.8)], "CONSTANT")
        )
        warmth = mix(
            "925785", "ff9831", remap(add(mul(vdot(normal, (-0.7, 0.05, 0.72)), 0.5), 0.51), 0.13, 0.81)
        )
        base = mix(base, warmth, mul(0.24, gt(paint1, 0.567)))
        base = mix(base, "b8eeee", mul(0.085, gt(paint2, 0.62)))
        if key in (paint, trim, glass):
            base = mix(base, "68ffe0", mul(0.51, gt(weight, 0.636)))
        if key in (nick, crew.ivory):
            base = plus(base, "ffc373", mul(0.26, paint2))
        feed(base, sh.inputs["Base Color"])
        feed(0.92, sh.inputs["Roughness"])
        feed(0.18, sh.inputs["Specular IOR Level"])
        if key in (iron, steel, glass, trim):
            feed(0.27, sh.inputs["Metallic"])
            feed(0.42, sh.inputs["Roughness"])
    feed(sh.outputs[0], o.inputs["Surface"])
    return m


def painted(scene):
    sky(
        scene,
        "ffb636",
        "c64161",
        "ffed98",
        "feb03b",
        "b795eb",
        0.74,
        disc=2.17,
        where=(0.119, 1, 0.127),
        rad=0.073,
    )
    lamp((0.73, 0.3, 0.418), "ffad59", 9.32, 0.12)
    lamp((-0.68, -0.53, 0.48), "cfbfed", 2.1, 0.16)
    area((-3.2, -2.9, 4.5), (-0.24, 0, 0.7), 416, 4.1, "ffe1a0")
    area((1.5, 4.1, 5.5), (0.27, 0.33, 1.14), 1092, 3.2, "ff7633")
    scene.cycles.samples = 12 if final else 5
    scene.cycles.max_bounces = 2
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = -0.22
    model(scene, brushed)
    scene.view_layers[0].use_pass_z = True
    r = compositor(scene)
    depth = r["Depth"]
    c = r["Image"]
    pix = coords(c)
    uv = coords(c, "Normalized")
    x, y, z = spl(uv)
    scl = 2 if final else 1
    n = noise(vmul(pix, (0.061 / scl, 0.083 / scl, 1)), 1.0, 2)
    p = vec(mul(x, 36), add(mul(y, 74), mul(x, 43)), add(n, mul(x, 16)))
    brush = noise(p, 1, 2, 0.63)
    f = mul(gt(212, depth), power(remap(depth, 12, 69), 0.71))
    haze = mix("e45954", "fe9e63", add(mul(0.42, brush), mul(0.55, inv(x))))
    c = mix(c, haze, mul(f, 0.93))
    light = lum(c)
    c = plus(c, "46245a", mul(inv(remap(light, 0, 0.28)), 0.55))
    # Palette knife islands and longer directional strokes, plus the tooth of the dry paint.
    ku = node("@Kuwahara")
    feed(c, ku.inputs[0])
    feed(3.22 * scl, ku.inputs["Size"])
    feed(2, ku.inputs["Uniformity"])
    feed(1.0, ku.inputs["Eccentricity"])
    feed(0.91, ku.inputs["Sharpness"])
    island = ku.outputs[0]
    c = mix(c, island, add(0.71, mul(brush, 0.28)))
    disp = node("@Displace")
    feed(c, disp.inputs[0])
    feed(vec(mul(sub(brush, 0.5), scl * 4.14), mul(sub(n, 0.5), scl * 3.8), 0.0), disp.inputs[1])
    feed("Extend", disp.inputs[3])
    feed("Extend", disp.inputs[4])
    c = disp.outputs[0]
    dry = noise(vmul(p, (1, 3.5, 1)), 1.22, 1.3)
    flick = prod(c, add(0.54, mul(0.94, dry)))
    c = mix(c, flick, add(0.17, mul(brush, 0.78)))
    c = prod(c, add(0.81, mul(0.38, noise(pix, 0.73, 1))))
    c = glow(c, 0.17, 0.29, 0.86)
    out(c)


def arcade_mat(key):
    m, o, sh = newmat(key)
    c = arcade.get(key, s.theme.get(key, key)).lstrip("+")
    if key.startswith("+") or key in (beacon, dial):
        sh = node("Emission")
        feed(c, sh.inputs[0])
        feed(9.3 if key != spark else 2.8, sh.inputs[1])
    else:
        g = node("NewGeometry")
        p = g.outputs["Position"]
        z = spl(p)[2]
        factor = 2.0 if key in rocks else 5.0 if key in sand else 73.0
        if mode == "pixels":
            pc = vmul(vop("FLOOR", vmul(p, factor)), 1.0 / factor)
            t = noise(vmul(pc, (1.0, 1.0, 3.0)), factor * 0.21, 1)
            c = prod(c, ramp(t, [(0, 0.36), (0.33, 0.69), (0.5, 1.0), (0.69, 1.63)], "CONSTANT"))
        else:
            t = noise(vmul(p, (1.0, 1.0, 4.5)), factor * 0.24, 4)
            c = prod(c, ramp(t, [(0.24, 0.43), (0.396, 0.75), (0.57, 0.98), (0.68, 1.32)]))
            if key in (steel, iron, paint, accent, trim):
                flake = remap(add(mul(g.outputs["Pointiness"], 0.18), noise(p, 23, 3)), 0.736, 0.789)
                c = mix(c, "aab5bd", mul(0.58, flake))
        feed(c, sh.inputs["Base Color"])
        feed(0.54 if key in sand + rocks else 0.42, sh.inputs["Roughness"])
        if key in (iron, steel, glass, paint, accent):
            feed(0.46, sh.inputs["Metallic"])
        if key in (crew.red, rust, brass):
            feed("eb4021", sh.inputs["Emission Color"])
            feed(0.34 if key == crew.red else 0.086, sh.inputs["Emission Strength"])
        if key == glass:
            feed("189bbe", sh.inputs["Emission Color"])
            feed(0.13, sh.inputs["Emission Strength"])
    feed(sh.outputs[0], o.inputs[0])
    return m


def moonlight(scene):
    sky(
        scene,
        "4e498f",
        "090b32",
        "a4ffff",
        "161439",
        "707fd6",
        0.28,
        disc=1.6,
        where=(0.087, 1, 0.175),
        rad=0.032,
        night=True,
    )
    lamp((0.61, 0.35, 0.53), "44fff9", 2.35, 0.035)
    lamp((-0.32, -0.633, 0.34), "cbbbff", 1.04, 0.14)
    area((3, 1.6, 3.72), (1.0, 0.0, 1), 374, 3.8, "29fff2")
    area((-3.8, -1.8, 2.71), (-1.17, -1.87, 1.13), 217, 3.6, "ec3254")
    area((1.65, -3.91, 3.04), (0, 0, 1.2), 182, 3.7, "ff4567")
    area((4.8, 1.2, 3.1), (1.0, 0.0, 1), 241, 1.58, "19D4FF")
    practical((-2.32, -1.61, 0.31), "fe3448", 12, 0.21)
    practical((-1.06, -1.45, 0.95), "ff7d18", 16, 0.29)
    practical((0.17, -2.16, 0.83), "ff7119", 22, 0.31)
    practical((1.35, -0.41, 0.52), "36c3ff", 33, 0.27)
    practical((6.29, 7, 2.6), "ff6344", 175, 0.22)
    practical((-2.28, 13.78, 3.0), "ff6344", 176, 0.31)


def retro(scene, chasing):
    moonlight(scene)
    legacy = mode == "pixels"
    scene.cycles.samples = (8 if legacy else 18) if final else 5
    scene.cycles.max_bounces = 2
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0
    scene.view_layers[0].use_pass_z = True
    if chasing and not legacy:
        area((-2.1, 1.1, 9.6), (-6.7, 6.0, 3.0), 1115, 4.51, "29eaff")
        area((-2.4, 4.8, 2.3), (-7, 5, 2.05), 232, 4.15, "ff6e4d")
        area((1.8, 8.55, 10.21), (0, 3, 4), 637, 4.01, "60ecff")
    scene.view_layers[0].use_pass_normal = mode == "noir"
    scene.view_layers[0].use_pass_emit = mode == "noir"
    model(scene, arcade_mat, not legacy)
    r = compositor(scene)
    depth = r["Depth"]
    c = r["Image"]
    f = mul(gt(245, depth), power(remap(depth, 14, 79), 0.92))
    c = mix(c, "4769a9", mul(f, 1.17))
    c = glow(c, 0.45, 0.14, 0.86)
    c = glow(c, 0.16, 0.38, 1.55)
    result = indexed_colors(c, final, legacy)
    if mode == "noir":
        result = mix(result, "06051d", contours(r, final))
    out(result)


def indexed_colors(c, final, legacy=False):
    # The first study used a 512x300 colour buffer. The new night
    # treatments keep both geometry and shading at full film resolution.
    block = 1
    if legacy:
        block = 4 if final else 2
        pix = node("@Pixelate")
        feed(c, pix.inputs["Color"])
        feed(block, pix.inputs["Size"])
        c = pix.outputs[0]
    x, y, _ = spl(coords(c))
    x = op("FLOOR", div(x, block))
    y = op("FLOOR", div(y, block))

    def dither(x, y):
        a = gt(frac(mul(x, 0.5)), 0.24)
        b = gt(frac(mul(y, 0.5)), 0.24)
        return add(mul(2, mag(sub(a, b))), b)

    bayer = add(mul(4, dither(x, y)), dither(op("FLOOR", mul(x, 0.5)), op("FLOOR", mul(y, 0.5))))
    jitter = mul(sub(div(bayer, 15), 0.5), 0.082 if legacy else 0.02)
    red, green, blue = spl(c)
    if legacy:
        hot = gt(red, mul(1.41, blue))
        frost = gt(green, mul(0.76, blue))
        violet = gt(red, mul(0.52, blue))
    else:
        denom = add(blue, 0.0005)
        hot = remap(div(red, denom), 1.18, 1.58)
        frost = remap(div(green, denom), 0.715, 0.82)
        violet = remap(div(red, denom), 0.458, 0.62)
    brightness = add(power(amin(lum(c), 1.0), 0.42), jitter)

    def index(inx, codes):
        colors = codes.split()
        stops = list(zip([0.0, 0.116, 0.181, 0.259, 0.34, 0.43, 0.55, 0.71, 0.853], colors))
        if legacy:
            return ramp(inx, stops, "CONSTANT")
        # Reserve a narrow transition at each step. A one-pixel change no longer
        # makes a smooth shadow jump all the way to its next palette colour.
        softened = [stops[0]]
        for (_, prior), (level, colour) in zip(stops, stops[1:]):
            softened.extend([(level - 0.026, prior), (level + 0.026, colour)])
        return ramp(inx, softened)

    cool = index(brightness, "0b0a22 161536 22214e 2f336d 425698 4b80bd 7caedc b2dff6 fefcdd")
    rose = index(brightness, "0b0a22 1b1134 352148 5d3465 904878 cd6681 f6978a ffd398 fffdd8")
    orange = index(
        add(power(amin(mul(red, 0.66), 1.0), 0.42), jitter),
        "10091c 24142d 531637 8c2241 b92b42 f54743 ff7351 ffbb64 fff7b3",
    )
    mint = index(brightness, "0b0a22 141333 1f2e55 20557b 238899 29b4bb 61ebdc b8fff2 ffffe1")
    result = mix(mix(mix(cool, rose, violet), mint, frost), orange, hot)
    return mix(result, "fffae4", gt(lum(c), 1.45))
