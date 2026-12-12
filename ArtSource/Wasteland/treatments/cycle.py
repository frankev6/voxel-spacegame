"""Time-lapse for the approved day and night looks. Build the meshes and materials once."""

import bpy
from mathutils import Vector

from daylight import after_dark, day_print, enamel_model, light_metal, night_print, sunset
from graph import mix, node, out
from looks import remove_lights, sky
from studio import rgb


def ease(x):
    t = max(0.0, min(1.0, x))
    return t * t * (3 - 2 * t)


def sequence(sc, path, chasing, final):
    remove_lights(sc)
    layer = sc.view_layers[0]
    layer.use_pass_z = layer.use_pass_normal = layer.use_pass_emit = True
    enamel_model(sc, False)
    sc.render.resolution_x, sc.render.resolution_y = 1024, 600
    sc.render.use_persistent_data = True
    sc.cycles.samples = 4
    sc.cycles.max_bounces = 2
    sc.cycles.use_animated_seed = False
    path = path.with_suffix("")
    path.mkdir(exist_ok=True)
    # One live render layer. Grade the changing illumination differently as
    # the sun disappears, preserving the same albedo at every time of day.
    r, night = night_print(sc, False)
    dusk_mix = node("Value").outputs[0]
    night_mix = node("Value").outputs[0]
    day = day_print(r, False, mix("ffbc88", "ff7852", dusk_mix))
    out(mix(day, night, night_mix))

    rigs = []
    for rig in (light_metal, sunset, after_dark):
        existing = set(sc.objects)
        rig(sc, chasing)
        lights = [(o, o.data.energy) for o in sc.objects if o.type == "LIGHT" and o not in existing]
        rigs.append(lights)
    sun = next(o for o, energy in rigs[0] if o.data.type == "SUN" and energy > 5)
    # Only one sun casts the travelling shadow. Rotate it and hand off
    # ambient light, the rim and the running lights between the three rigs.
    setting = next(o for o, energy in rigs[1] if o.data.type == "SUN" and energy > 5)
    steps = 48 if final else 4
    for i in range(steps + 1):
        t = i / steps
        dusk = ease(t / 0.42)
        dark = ease((t - 0.42) / 0.56)
        weights = (1 - dusk, dusk - dark, dark)
        dusk_mix.default_value = dusk
        night_mix.default_value = ease((t - 0.52) / 0.38)
        sc.view_settings.exposure = -0.33 * (1.0 - night_mix.default_value)
        for lamps, weight in zip(rigs, weights):
            for lamp, energy in lamps:
                lamp.data.energy = energy * weight
        setting.data.energy = 0
        sun.data.energy = (5.5 + dusk * 2.3) * (1 - ease((t - 0.42) / 0.19))
        sun.data.color = Vector(rgb("ffdfa9")[:3]).lerp(Vector(rgb("ff8039")[:3]), dusk)
        direction = Vector((-0.77, -0.45, 0.78)).lerp(Vector((-0.74, 0.65, 0.175)), dusk)
        sink = ease((t - 0.42) / 0.19)
        rise = ease((t - 0.57) / 0.43)
        direction.z -= sink * 0.17
        sun.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()

        def tint(*codes):
            # Interpolate sky colours in display space for the warm afterglow.
            return tuple(
                sum(w * rgb(c)[j] ** (1 / 2.2) for c, w in zip(codes, weights)) ** 2.2 for j in range(3)
            ) + (1,)

        moon = t > 0.6
        disc = (
            (0.087, 1, 0.081 + 0.094 * rise)
            if moon
            else (-0.165 + dusk * 0.052, 1, 0.153 - 0.047 * dusk - 0.18 * sink)
        )
        sky(
            sc,
            tint("a5f1eb", "ff6b29", "4e498f"),
            tint("1c79c9", "282266", "090b32"),
            tuple(k * rise for k in rgb("a4ffff")) if moon else tuple(k * (1 - sink) for k in rgb("fff5af")),
            tint("fff4da", "f97058", "161439"),
            tint("a9cfff", "8a94ef", "707fd6"),
            0.81 - 0.17 * dusk - 0.36 * dark,
            disc=1.6 if moon else 2.5 + 1.5 * dusk,
            where=disc,
            rad=0.032 if moon else 0.060 + dusk * 0.02,
            night=rise,
        )
        sc.render.filepath = str(path / f"{i:03}.png")
        bpy.ops.render.render(write_still=True)
