"""Mesh and sky assembly, ink contours and cel lighting."""

import bpy
from mathutils import Vector as V
import studio as s, strata, desert, crew
from graph import (
    add,
    amax,
    amin,
    compositor,
    coords,
    cosn,
    dilate,
    div,
    edge,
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
    out,
    plus,
    power,
    prod,
    ramp,
    remap,
    sat,
    sinn,
    spl,
    sq,
    sub,
    tuse,
    vadd,
    vdot,
    vmul,
    vop,
)
from studio import (
    parts,
    iron,
    paint,
    trim,
    light,
    tail,
    dial,
    beacon,
    accent,
    nick,
    glass,
    brass,
    steel,
    rust,
    tyre,
    soot,
    cloth,
    rubber,
    hide,
    lamp,
    spark,
)

rocks = [strata.sandstone, strata.capstone, strata.ironstone, strata.heart]
sand = [desert.sand, desert.ochre, desert.clay, desert.deep, desert.pale, "b07a4e", "643c29"]
allkeys = (
    [
        paint,
        accent,
        trim,
        iron,
        steel,
        nick,
        brass,
        rust,
        tyre,
        rubber,
        soot,
        glass,
        cloth,
        hide,
        crew.ivory,
        crew.red,
        crew.webbing,
    ]
    + rocks
    + sand
    + [light, tail, dial, beacon, spark]
)


def palette(codes):
    values = codes.split()
    assert len(allkeys) == len(values), (len(allkeys), len(values))
    return dict(zip(allkeys, values))


ink = palette("""E93614 F2DA9F 90A4A1 413F47 8E918D E5CEA5 E39839 A53825 444048 625B55 1B161B 4A5256 8B7761 9C644C FFF3D3 E42916 45393B
  C5693F E29055 573D39 FFE4AA
  F6DAA9 C98851 C06B3C 714838 FAECA5 B47844 9C452B
  FFFBCF FF4324 FFCF5A FFEAB5 FFF2AC""")
cel = palette("""FF9422 FFF0CF 417B91 19284D 628399 D7F3FF FFA635 D04739 1C2142 354169 101733 244377 304A61 874849 FFF5DA FF2E30 2F2443
  C34137 F46931 722F52 FFF2C0
  FFA13E FF7839 D85138 9A3A3C FFE882 BD6251 9F4164
  FFFDE1 FF3C57 FFDA78 25FCFF FFF8BA""")


def remove_lights(scene):
    for o in list(scene.objects):
        if o.type == "LIGHT":
            bpy.data.objects.remove(o, do_unlink=True)


def model(scene, matfunc, rolled=True):
    mats = {}
    for (col, b), (v, f) in parts.items():
        data = bpy.data.meshes.new(col)
        data.from_pydata(v, [], f)
        data.update()
        o = bpy.data.objects.new(col, data)
        scene.collection.objects.link(o)
        for mat in [col, nick] if col in (paint, accent, trim, iron, rust, steel) else [col]:
            if mat not in mats:
                mats[mat] = matfunc(mat)
            data.materials.append(mats[mat])
        if col == glass:
            o.visible_glossy = False
        if col == desert.sand and len(v) > 20000:
            for p in data.polygons:
                if p.index < 82077:
                    p.use_smooth = True
        if b and (rolled or b > 0.006):
            mod = o.modifiers.new("Edge", "BEVEL")
            mod.segments = (3 if b >= 0.012 else 2) if rolled else 1
            mod.width = b
            mod.harden_normals = True
            if len(data.materials) > 1 and b <= 0.016:
                mod.material = 1
            o.modifiers.new("Normals", "WEIGHTED_NORMAL")


def newmat(key):
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    t = m.node_tree
    tuse(t)
    return m, t.nodes.get("Material Output"), t.nodes.get("Principled BSDF")


def sky(
    scene,
    horizon,
    zenith,
    sun,
    cloud,
    amb,
    energy=0.55,
    disc=1.0,
    where=(-0.045, 1, 0.145),
    rad=0.047,
    block=False,
    night=False,
):
    t = scene.world.node_tree
    t.nodes.clear()
    tuse(t)
    coord = vmul(node("TexCoord").outputs["Normal"], -1.0)
    x, y, z = spl(coord)
    skycol = mix(horizon, zenith, remap(z, 0.0, 0.24))
    coord2 = vadd(vmul(coord, (4.0, 1.0, 13.0)), (0.1, 19, 1))
    n = noise(coord2, 1.7, 5)
    cloudamount = mul(remap(n, 0.51, 0.515 if block else 0.72), remap(z, 0.015, 0.115))
    if cloud:
        skycol = mix(skycol, cloud, cloudamount)
    dist = vop("DISTANCE", coord, tuple(V(where).normalized()))
    blob = mul(inv(remap(dist, rad * 0.989, rad * 1.015)), disc)
    skycol = plus(skycol, sun, blob)
    skycol = plus(skycol, sun, mul(power(inv(remap(dist, 0, 0.26)), 3), 0.58))
    if night:
        star = gt(noise(vmul(coord, 500), 1, 0), 0.799)
        skycol = plus(skycol, "a2eeff", star if night is True else mul(star, night))
    h = node("Background")
    feed(skycol, h.inputs[0])
    w = node("Background")
    feed(amb, w.inputs[0])
    feed(energy, w.inputs[1])
    j = node("MixShader")
    feed(node("LightPath").outputs["Is Camera Ray"], j.inputs[0])
    feed(w.outputs[0], j.inputs[1])
    feed(h.outputs[0], j.inputs[2])
    feed(j.outputs[0], node("OutputWorld").inputs["Surface"])


def modeltoon(key, colors=None):
    m, o, _ = newmat(key)
    colors = colors or (ink if mode == "ink" else cel)
    color = colors.get(key, s.theme.get(key, key)).lstrip("+")
    if key.startswith("+") or key in ("dial", "beacon"):
        sh = node("Emission")
        feed(color, sh.inputs["Color"])
        feed(2.75 if mode == "cel" else 1.4, sh.inputs["Strength"])
    else:
        sh = node("BsdfDiffuse")
        g = node("NewGeometry")
        normal = g.outputs["Normal"]
        p = g.outputs["Position"]
        x, y, z = spl(p)
        if key in rocks:
            beds = noise(vmul(p, (0.24, 0.24, 2.1)), 1.5, 3)
            tip = gt(beds, 0.56)
            color = mix(color, colors[rocks[1]], mul(tip, 0.71))
            color = prod(color, 0.39, gt(0.377, beds))
        if key in (trim, iron, steel, paint, accent, crew.ivory, rubber, nick, rust):
            scar = gt(noise(vmul(p, (1.0, 1.0, 1.95)), 24, 3), 0.735 if mode == "cel" else 0.682)
            color = mix(
                color, "4b2f28" if key in (paint, accent, crew.ivory) else colors[nick], mul(scar, 0.84)
            )
        if key in sand or key in rocks:
            color = prod(color, 0.78, gt(noise(p, 3, 4), 0.583))
        if key == desert.sand:
            g1 = add(sq(div(sub(x, 0.82), 2.92)), sq(div(y, 2.42)))
            g2 = add(sq(div(add(x, 2.26), 0.67)), sq(div(add(y, 1.68), 0.48)))
            under = remap(amin(g1, g2), 0.43, 1.21)
            color = prod(color, add(0.34, mul(under, 0.66)))
        if key == glass:
            val = frac(add(mul(2.0, z), mul(0.9, x)))
            shine = add(gt(val, 0.845), mul(gt(val, 0.942), 0.23))
            color = mix(color, "80D6FB" if mode == "cel" else "eddab5", mul(shine, 0.82))
        feed(color, sh.inputs[0])
    feed(sh.outputs[0], o.inputs["Surface"])
    return m


def toon(scene):
    remove_lights(scene)
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0
    scene.cycles.max_bounces = 1
    scene.cycles.diffuse_bounces = 0
    scene.cycles.use_denoising = False
    l = scene.view_layers[0]
    l.use_pass_z = l.use_pass_normal = l.use_pass_diffuse_direct = l.use_pass_diffuse_color = (
        l.use_pass_emit
    ) = l.use_pass_environment = True
    lamp((-0.57, -0.69, 0.71), "ffffff", 4.15, 0.014)
    if mode == "ink":
        sky(
            scene,
            "ffe4a7",
            "e8632f",
            "fffad5",
            "f8dea3",
            "26201c",
            0,
            disc=1.36,
            where=(-0.184, 1, 0.15),
            rad=0.066,
            block=True,
        )
    else:
        sky(
            scene,
            "58caeb",
            "0d50bf",
            "fffec9",
            "fff6ee",
            "243d55",
            0,
            disc=2,
            where=(-0.035, 1, 0.167),
            rad=0.031,
            block=True,
        )
    model(scene, modeltoon, False)
    r = compositor(scene)
    depth = r["Depth"]
    normal = r["Normal"]
    direct = lum(r["Diffuse Direct"])
    pigment = r["Diffuse Color"]
    px = coords(r["Image"])
    x, y, z = spl(px)
    dpi = 2.0 if final else 1.0
    x = div(x, dpi)
    y = div(y, dpi)
    if mode == "ink":
        n = noise(px, 1.0 / dpi, 1)
        printing = add(mul(0.48, sub(n, 0.5)), mul(0.35, sub(noise(px, 0.14 / dpi, 4), 0.5)))
        v = add(direct, printing)
        tone = ramp(
            v,
            [(0, "8f7982"), (0.12, "ad7e64"), (0.46, "f6c87e"), (0.72, "fff6d6"), (0.99, "fffffa")],
            "CONSTANT",
        )
        col = prod(pigment, tone)
        col = mix("17141c", col, remap(lum(col), 0.003, 0.039))
        # A two-angle screen and broken cross strokes only in the midtones.
        dotpat = add(sinn(add(mul(x, 1.21), mul(y, 0.53))), cosn(sub(mul(y, 1.21), mul(x, 0.53))))
        pen = gt(add(dotpat, mul(n, 1.34)), 2.1)
        h = gt(add(sinn(add(mul(add(y, mul(x, 0.59)), 2.12), mul(n, 1.11))), printing), 0.71)
        inkmark = mul(
            remap(lum(col), 0.007, 0.041),
            mul(inv(remap(direct, 0.46, 0.86)), amax(mul(0.71, pen), mul(0.52, h))),
        )
        col = mix(col, "241c1f", inkmark)
        halftone = gt(dotpat, add(1.21, mul(sub(n, 0.5), 0.78)))
        col = mix(col, "110f14", mul(mul(halftone, 0.31), inv(remap(lum(col), 0.054, 0.62))))
        col = plus(col, r["Emission"])
        # Heavier ink where the surface ends, fine lines for engineering details.
        ned = edge(normal)
        ded = edge(amin(75, depth))
        line = amax(mul(remap(ned, 0.57, 1.93), 0.77), remap(ded, 0.18, 0.93))
        profile = remap(ded, 2.5, 8.0)
        profile = dilate(profile, 2 if final else 1)
        line = amax(line, profile)
        col = mix(col, "191620", mul(line, sub(0.985, mul(n, 0.076))))
        fog = power(remap(depth, 14.0, 80.0), 0.83)
        col = mix(col, "ffce78", fog)
        col = mix(col, "732618", mul(fog, mul(0.39, pen)))
        col = mix(col, r["Environment"], gt(depth, 180))
        col = prod(col, add(0.74, mul(n, 0.39)))
        col = mix(
            col,
            "251923",
            mul(0.235, mul(remap(depth, 16, 29), mul(gt(dotpat, 1.39), remap(lum(col), 0.08, 0.37)))),
        )
    else:
        fill = ramp(direct, [(0, "8492dd"), (0.17, "deb6d7"), (0.54, "ffdfbe"), (0.84, "ffe6b3")], "CONSTANT")
        col = prod(pigment, fill)
        shade = gt(0.09, direct)
        col = plus(col, "39205c", mul(shade, 0.17))
        glint = power(sat(inv(mag(vdot(normal, (0, -0.99, 0.02))))), 8.0)
        col = plus(col, "ffe997", mul(glint, mul(gt(direct, 0.54), 0.62)))
        col = plus(col, r["Emission"])
        col = mix(col, "f9b18c", power(remap(depth, 12, 94), 0.9))
        col = mix(col, r["Environment"], gt(depth, 180))
        col = glow(col, 0.32, 0.18, 1.25)
    out(col)


def finish(sc, style, isfinal, path, chasing, *, save_scene=False):
    global mode, final
    mode = style
    final = isfinal
    sc.render.resolution_x = 2048 if final else 1024
    sc.render.resolution_y = 1200 if final else 600
    sc.render.resolution_percentage = 100
    if chasing and final and mode in ("ink", "cel", "patina", "gouache"):
        sc.render.resolution_x = 1664
        sc.render.resolution_y = 975
    sc.cycles.samples = 16 if final else 4
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGB"
    sc.render.image_settings.compression = 30
    sc.render.filepath = str(path)
    if mode == "cycle":
        from cycle import sequence

        sequence(sc, path, chasing, final)
        return
    if mode in ("ink", "cel"):
        toon(sc)
    elif mode in ("midnight", "sundown", "enamel", "rally", "lagoon", "flare"):
        from daylight import illustrate

        illustrate(sc, mode, final, chasing)
    else:
        import surfaces

        surfaces.main(sc, mode, final, chasing)
    if save_scene:
        from handoff import save

        save(sc, path, style, chasing)
    else:
        bpy.ops.render.render(write_still=True)
