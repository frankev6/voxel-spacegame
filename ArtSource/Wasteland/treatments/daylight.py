"""Second ink study. Cast and printed variants share the same two cameras."""

from functools import partial
from graph import (
    add,
    compositor,
    contours,
    coords,
    cosn,
    div,
    glow,
    gt,
    inv,
    lum,
    mix,
    mul,
    noise,
    out,
    plus,
    power,
    prod,
    ramp,
    remap,
    sinn,
    spl,
    sub,
)
from looks import model, modeltoon, palette, remove_lights, sky
from studio import area, lamp
from surfaces import physical


enamel = palette("""FF4019 FFF0BC 4C93A4 35415A 78A3BB FFD794 FEA932 A93219 303144 4A434E 171825 134787 385064 7A3D2B FFEBBC FB2B22 432B3A
  DC6931 F9AC56 774146 FFEABF
  FFBD70 FF9735 D55C38 85332F FFD775 BB6746 B9402A
  FFF1C0 FF1722 FFC438 50FFFF FFD66F""")


def light_metal(sc, chasing):
    sky(
        sc,
        "a5f1eb",
        "1c79c9",
        "fff5af",
        "fff4da",
        "a9cfff",
        0.81,
        disc=2.5,
        where=(-0.165, 1, 0.153),
        rad=0.060,
        block=True,
    )
    lamp((-0.77, -0.45, 0.78), "ffdfa9", 5.5, 0.034)
    lamp((0.56, 0.78, 0.45), "ffb746", 2.25, 0.11)
    area((4.3, -2.87, 4.64), (1.61, 0.43, 1.3), 622, 3.6, "81d6ff")
    area((-3.6, -1.47, 3.66), (-1.82, -1.64, 1.5), 225, 3.5, "ffce9e")
    if chasing:
        area((-2.1, 1.1, 9.6), (-6.7, 6.0, 3.0), 2513, 5.4, "a8e7ff")


def enamel_model(sc, final):
    sc.cycles.samples = 24 if final else 6
    sc.cycles.max_bounces = 3
    sc.view_settings.view_transform = "Khronos PBR Neutral"
    sc.view_settings.look = "None"
    sc.view_settings.exposure = -0.22
    model(sc, partial(physical, colors=enamel))


def paper(image, final):
    xy = coords(image)
    x, y, _ = spl(xy)
    scale = 2.0 if final else 1.0
    x, y = div(x, scale), div(y, scale)
    grain = noise(xy, 0.86 / scale, 1)
    screen = add(sinn(add(mul(x, 1.19), mul(y, 0.49))), cosn(sub(mul(y, 1.19), mul(x, 0.49))))
    dots = remap(add(screen, mul(sub(grain, 0.5), 0.43)), 1.15, 1.61)
    return grain, dots


def illustrate(sc, name, final, chasing):
    remove_lights(sc)
    layer = sc.view_layers[0]
    layer.use_pass_z = layer.use_pass_normal = layer.use_pass_emit = True
    if name in ("enamel", "sundown", "midnight"):
        if name == "enamel":
            light_metal(sc, chasing)
        elif name == "sundown":
            sunset(sc, chasing)
        else:
            after_dark(sc, chasing)
        enamel_model(sc, final)
        if name == "midnight":
            _, color = night_print(sc, final)
        else:
            color = day_print(compositor(sc), final, "ff7852" if name == "sundown" else "ffbc88")
        out(color)
    else:
        printed(sc, name, final)


def day_print(r, final, haze):
    image, depth = r["Image"], r["Depth"]
    grain, dots = paper(image, final)
    # Keep the casting wear in the sun and let the print show in shadow.
    shadow = inv(remap(lum(image), 0.03, 0.36))
    color = plus(image, "282580", mul(shadow, 0.23))
    color = mix(color, "251b42", mul(mul(dots, shadow), 0.4))
    color = mix(color, "171226", mul(contours(r, final), 0.982))
    far = power(remap(depth, 13.4, 72), 0.82)
    fog = mul(far, gt(211, depth))
    color = mix(color, haze, mul(fog, 0.72))
    color = prod(color, add(0.89, mul(grain, 0.22)))
    color = glow(color, 0.14, 0.23, 1.96)
    return color


# Keep the three ink studies identical in geometry, print scale and edge
# treatment. Specify shadow and sky independently of the material colours.
rally = palette("""FF3312 FFF6C9 84C2D7 3F4D72 94B4D7 FFF1CB FFB729 D83F21 35365A 554067 201934 175887 466282 985440 FFFDEA FF321B 413048
  E86831 FFA537 9A3850 FFF4AE
  FFCF77 FFB447 ED6325 9E5350 FFF7BB D9893A D24428
  FFFFF1 FF3629 FFED85 00FFFA FFFE94""")
lagoon = palette("""06EDC7 FFD231 148FAD 344061 7AB1CF FFEEE2 FFB223 F13D12 332B58 615680 101734 194996 35577B 86364D FFF4DB FF3A2E 142C4F
  DE544E FF7C4E 7C3861 FEE693
  FFB276 FF7B52 A94255 732E55 FFF090 CA4C52 A0323B
  FFFFCE FF276C FFA123 44FFFD FFDA71""")
flare = palette("""FFAF10 FFF1A8 4D79E1 34337E 838DEF 9DFBF5 FC5828 E72148 383265 5356A6 28163D 2638A0 494485 A02455 FFF6C9 FF5031 3F2558
  A34071 FF5A53 7F3676 FFDC8D
  FB8647 DF5641 DE3066 7C3277 FFE66A C34360 B92760
  FFFDDD FF2E2E FF7737 42FFFF FFB22B""")


def printed(sc, name, final):
    if name == "rally":
        colors, skyset = rally, ("82EAE8", "0068BD", "FFF197", "FFF9D9")
        shadow, middle, bounce, pen, dusk = "A29BE4", "F9C598", "273993", "1B1835", "FFB352"
        where, size = (-0.175, 1, 0.15), 0.058
    elif name == "lagoon":
        colors, skyset = lagoon, ("74FFDE", "008290", "fff181", "FFF4DE")
        shadow, middle, bounce, pen, dusk = "919FF4", "FFBDC8", "443292", "19163F", "FFD58E"
        where, size = (0.023, 1, 0.15), 0.054
    else:
        colors, skyset = flare, ("FF9747", "731288", "FFFEC2", "FF6849")
        shadow, middle, bounce, pen, dusk = "8B88E9", "FFADBF", "5B16A3", "25164D", "FF774C"
        where, size = (-0.209, 1, 0.132), 0.097
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    sc.view_settings.exposure = 0
    sc.cycles.max_bounces = 1
    sc.cycles.diffuse_bounces = 0
    sc.cycles.use_denoising = False
    layer = sc.view_layers[0]
    layer.use_pass_diffuse_direct = layer.use_pass_diffuse_color = layer.use_pass_environment = True
    lamp((-0.57, -0.69, 0.71), "ffffff", 4.15, 0.014)
    sky(sc, *skyset, "ffffff", 0, disc=1.48, where=where, rad=size, block=True)
    model(sc, partial(modeltoon, colors=colors), False)
    r = compositor(sc)
    depth, image = r["Depth"], r["Image"]
    grain, dots = paper(image, final)
    direct = lum(r["Diffuse Direct"])
    wash = mul(sub(grain, 0.5), 0.115)
    value = add(direct, wash)
    tone = ramp(value, [(0, shadow), (0.16, middle), (0.475, "fff1cb"), (0.81, "fffffa")], "CONSTANT")
    pigment = r["Diffuse Color"]
    color = prod(pigment, tone)
    # Reflected sky in the shaded truss and tyre sidewalls. Keep the ink
    # separate so the colour lift never washes out the block boundaries.
    shade = inv(remap(direct, 0.1, 0.71))
    color = plus(color, bounce, mul(shade, 0.096))
    color = prod(color, 1.025)
    color = mix(color, pen, mul(mul(dots, shade), 0.44))
    color = plus(color, r["Emission"])
    color = mix(color, pen, mul(power(contours(r, final), 0.56), 0.999))
    haze = power(remap(depth, 14, 75), 0.87)
    color = mix(color, dusk, mul(haze, 0.84))
    color = mix(color, r["Environment"], gt(depth, 180))
    distant = mul(remap(depth, 15, 34), inv(remap(lum(color), 0.38, 0.96)))
    color = mix(color, pen, mul(mul(dots, distant), 0.24))
    color = prod(color, add(0.884, mul(grain, 0.236)))
    out(glow(color, 0.11, 0.21, 1.2))


def after_dark(sc, chasing):
    from surfaces import moonlight, practical

    moonlight(sc)
    # Warm pool from the running lights and a cool rim from the far side.
    practical((-1.25, -1.3, 0.88), "ff4b1c", 35, 0.32)
    practical((2.2, -0.22, 1.0), "55dfff", 72, 0.63)
    practical((1.3, -2.12, 0.74), "ff452e", 21, 0.14)
    area((0.9, 3.02, 4.71), (0.96, 0.64, 1.34), 423, 1.8, "34faff")
    area((-1.17, -3.96, 3.64), (-2.26, -1.6, 1.65), 85, 2.7, "fffcec")
    area((-4.2, 0.6, 2.75), (-2.15, -1.7, 1.4), 192, 1.65, "1396ff")
    area((-3.03, -3.55, 0.6), (-2.25, -1.61, 1.2), 23, 2.02, "ff6228")
    area((-1.8, -4.8, 3.7), (0, 0, 1.2), 153, 3.7, "d4d8ff")
    area((4.1, -2.6, 4.7), (1, 0, 1.1), 177, 4.5, "61aeff")
    if chasing:
        area((-2.1, 1.1, 9.6), (-6.7, 6.0, 3.0), 1115, 4.51, "29eaff")
        area((-2.4, 4.8, 2.3), (-7, 5, 2.05), 232, 4.15, "ff6e4d")
        area((1.8, 8.55, 10.21), (0, 3, 4), 637, 4.01, "60ecff")


def night_print(sc, final):
    from looks import rocks, sand
    from surfaces import indexed_colors
    from graph import blur, node, feed

    # The cobalt print is for the valley. Don't force scarlet and cream
    # through the old orange ramp or turn the blue steel purple.
    terrain = set(rocks + sand + ["63392a"])
    for obj in sc.objects:
        if obj.type == "MESH":
            obj.pass_index = int(obj.data.materials[0].name not in terrain)
    sc.view_layers[0].use_pass_object_index = True
    sc.view_layers[0].use_pass_diffuse_direct = True
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.exposure = 0
    r = compositor(sc)
    image, depth = r["Image"], r["Depth"]
    grain, dots = paper(image, final)
    fog = mul(gt(245, depth), power(remap(depth, 14, 79), 0.92))
    # Reuse the direct pass for the sand to keep orange sand scattering
    # from overwriting the blue pool of light under the car.
    filter_light = node("@Denoise")
    feed(r["Diffuse Direct"], filter_light.inputs["Image"])
    light = filter_light.outputs[0]
    valley = mix(prod(light, "655e91"), prod(image, "6360df"), 0.41)
    sky_and_valley = mix(valley, "4769a9", mul(fog, 1.17))
    sky_and_valley = mix(sky_and_valley, image, gt(depth, 245))
    sky_and_valley = glow(sky_and_valley, 0.45, 0.14, 0.86)
    sky_and_valley = glow(sky_and_valley, 0.16, 0.38, 1.55)
    world = indexed_colors(sky_and_valley, final)
    shadow = inv(remap(lum(image), 0.01, 0.22))
    lit = prod(image, mix("a8c8ff", "e1eeff", remap(lum(image), 0.01, 0.22)))
    punch = add(0.245, mul(remap(lum(image), 0.015, 0.31), 0.847))
    painted = plus(prod(lit, punch), "171757", mul(shadow, 0.37))
    painted = prod(painted, inv(mul(0.42, remap(lum(image), 0.43, 1.21))))
    painted = mix(painted, "0e0d2d", mul(mul(dots, shadow), 0.28))
    painted = mix(painted, "4769a9", mul(fog, 1.17))
    painted = prod(painted, add(0.93, mul(grain, 0.14)))
    color = mix(world, painted, blur(r["Object Index"], 1.5))
    color = mix(color, "06051d", contours(r, final))
    return r, glow(color, 0.275, 0.21, 1.4)


def sunset(sc, chasing):
    sky(
        sc,
        "ff6b29",
        "282266",
        "fff6af",
        "f97058",
        "8a94ef",
        0.64,
        disc=4,
        where=(-0.113, 1, 0.106),
        rad=0.080,
        block=False,
    )
    lamp((-0.74, 0.65, 0.175), "ff8039", 7.8, 0.074)
    lamp((0.24, -0.60, 0.39), "9699fa", 1.07, 0.15)
    area((1.18, -4.3, 3.2), (0.2, 0.4, 0.9), 424, 4.8, "ffd2a6")
    area((-3.98, 0, 3.21), (-1.89, -1.4, 1.3), 352, 3.1, "ff914b")
    area((4.1, -2.8, 4.5), (1.56, 0.35, 1.2), 345, 4.3, "84c5ff")
    if chasing:
        area((-2.1, 1.1, 9.6), (-6.7, 6.0, 3.0), 1598, 5.4, "efb992")
