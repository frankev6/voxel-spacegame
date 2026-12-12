"""SPEC-94. A matched Drywake pair. Run through Blender 5.2 in background mode.

blender -b --factory-startup --python-exit-code 1 -P ArtSource/Wasteland/treatments/study.py -- ink
Repeat with --chase for the second camera. Add --draft for previews.
For the second round use moon (Midnight Run), noir (outlined Midnight Run),
enamel (ink on worn steel), or rally, lagoon and flare (daylight inks).
For the selected look, render enamel, sundown and midnight in order.
Use cycle for a 49-frame lighting study at 1024 x 600 (5 frames with --draft).
Add --save-scene to an approved still for a Blender scene and JSON settings instead of a PNG.
The original pixel-art study remains available as pixels.
"""

from pathlib import Path
import sys, math, time
from argparse import ArgumentParser

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder))
sys.path.insert(0, str(folder.parent / "r2"))
start = time.time()
cli = ArgumentParser(description=__doc__)
cli.add_argument(
    "mode",
    choices=[
        "ink",
        "cel",
        "patina",
        "gouache",
        "pixels",
        "moon",
        "noir",
        "enamel",
        "sundown",
        "midnight",
        "cycle",
        "rally",
        "lagoon",
        "flare",
    ],
)
cli.add_argument("--save-scene", action="store_true")
cli.add_argument("--chase", action="store_true")
cli.add_argument("--draft", action="store_true")
cli.add_argument("--output", type=Path, default=folder.parents[2] / "Logs/wld/treatments")
args = cli.parse_args(sys.argv[sys.argv.index("--") + 1 :])
mode = args.mode
if args.save_scene and (args.draft or mode not in ("enamel", "sundown", "midnight")):
    cli.error("--save-scene needs a full-resolution enamel, sundown or midnight shot")
final = not args.draft
chasing = args.chase
args.output.mkdir(exist_ok=True, parents=True)
target = args.output / ((mode if final else mode + "-test") + ("-chase" if chasing else "") + ".png")
# The r2 art scripts expect the drawing vocabulary in Blender's __main__ module.
sys.argv = ["blender", "--", "study", str(target)]
import studio as st
from studio import *  # noqa: F403
import kits, crew, strata, desert


def road(x, y):
    return (
        0.018 * sin(2.7 * x + 2 * y) * sin(y + 0.4 * x)
        + 0.009 * sin(8 * y + 0.4 * x)
        + (0.54 * sin(x * 0.4 + y * 0.44) + 0.21 * cos(y * 0.73 - x * 0.54))
        * min(1, max(0, math.hypot(x, y) - 4) * 0.23) ** 2
        + max(0, y - 4) * 0.063
        + 0.055 * max(0, abs(x) - 5) ** 1.35
    )


def country():
    desert.drift(road)
    strata.spanrock(-8.9, 24, -1.35, 15.9, 7.2, 4.8, 0.19)
    for x, y, w, h in [
        (-16, 19, 6, 10),
        (15, 25, 9, 14),
        (14.9, 29, 9, 12),
        (1.7, 42, 6, 8),
        (-8.5, 57, 4, 11),
        (-12, 65, 8, 7),
        (-27, 64, 23, 18),
        (-16, 46, 8, 9),
        (16, 79, 10, 21),
        (-1, 79, 8, 13),
        (7.8, 40, 5, 12),
        (10.9, 44, 7, 15),
    ]:
        strata.butte(x, y, -4, w, h)
    # A severed power line still marks the service road
    for j, (x, y, h) in enumerate([(6.26, 7, 4.73), (-2.29, 14, 5.46), (-3, 28, 4.2)]):
        z = road(x, y) - 0.1
        with at((x, y, z), (0, 0.1, 0)):
            for sign in [-1, 1]:
                beam((sign * 0.22, 0, 0), (sign * 0.085, 0, h), 0.088, steel, 0.12)
            for a in range(6):
                l = 0.22 - 0.021 * a
                beam((-l * (-1) ** a, 0, 0.68 * a), (l * (-1) ** a, 0, 0.68 * (a + 1)), 0.043, rust)
            for k in [0, 0.56]:
                box((0, 0, h - k), (1.47, 0.18, 0.117), iron)
                for side in [-1, 1]:
                    for sk in range(5):
                        box(
                            (side * 0.587, 0, h + 0.085 + 0.052 * sk - k),
                            (0.099 if sk % 2 else 0.159, 0.148, 0.05),
                            nick if sk % 2 else iron,
                        )
            for k in range(5):
                box((0, 0, k * 0.27 + 0.35), (0.48 - 0.05 * k, 0.396, 0.254), paint if k % 2 else accent, 0.01)
            box((0, -0.12, 2.61), (0.31, 0.112, 0.91), steel)
            box((0, -0.184, 2.61), (0.148, 0.04, 0.731), dial)
        if j < 2:
            for n in range(3):
                side = [0.58, 0.58, -0.58][n]
                with at((side, 0, -0.54 * (n == 1))):
                    cable(
                        (x + 0.47, y, h + z + 0.24),
                        [(-1.84, 14, road(-2.29, 14) + 5.55), (-2.55, 28, road(-3, 28) + 4.26)][j],
                        drop=0.94 + 0.32 * n,
                        r=0.022,
                        c=iron,
                    )
    for k in range(3):
        cable(
            (6.26 + [-0.12, 1, 1][k], 7, 4.84 + road(6.26, 7) - 0.56 * (k == 2)),
            (9.0 + 0.62 * k, -4, 5.45),
            1.42 - 0.21 * k,
            0.025,
            iron,
        )
    # Rubble shelves, wind scour and two impressions of the same 25cm part.
    for j in range(1920):
        y = rand(-6.6, 19)
        x = rand(-12, 12)
        n = 0.5 + 0.5 * sin(3 * x + y * 1.837)
        r = rand(0.014, 0.103) * (0.44 + n)
        if abs(x) > (3.4 + (y + 2) * 0.19) and j % 3 == 0:
            r *= rand(1.21, 4.5)
        if abs(x) < 3.45 and abs(y) < 3:
            r *= 0.34
        box(
            (x, y, road(x, y) - 0.062 * r),
            (r * 1.18, r, r * 0.87),
            pick([desert.deep, desert.ochre, desert.clay, desert.sand, "643c29"]),
            0,
            (0, 0, rand(-0.15, 0.15)),
        )
    for k in range(211):
        y = -6 + k * 0.116
        for p in [-1.27, 1.27]:
            x = -2.1 - 0.26 * y - 0.0012 * y * y + p
            if y < -0.4 and p < 0:
                continue
            box((x, y, road(x, y) + 0.012), (0.366, 0.054, 0.016), "b07a4e", 0, (0, 0, 0.28 + 0.004 * y))
    for i in range(571):
        x = rand(-8, 8)
        y = rand(-2.72, 14)
        z = rand(0.22, 7.81)
        if y < 1 and abs(x) < 3.5:
            continue
        w = rand(0.005, 0.021)
        box(
            (x, y, z),
            (w * rand(1, 3.4), w, w),
            pick([desert.pale, desert.pale, "7a3926", spark, desert.clay]),
            0,
            (0, -0.164, 0.112),
        )


def hero():
    with at((1.036, 0.13, 0.001), (0, 0, -0.81)):
        kits.keel(2)
        # Cantilever mounts sit just clear of the two steering wheels.
        for side in [-1, 1]:
            for u in [-1.47, -1.92]:
                beam((side * 0.8, u, 1.24), (side * 1.15, u, 1.548), 0.096, steel, 0.135, 0.006)
            box((side * 1.21, -1.782, 1.503), (0.147, 1.34, 0.051), iron, 0.01)
            for n in range(3):
                box(
                    (side * 1.504, -2.348 + 0.065 * n, 1.638),
                    (0.008, 0.028, 0.144),
                    accent,
                    0.002,
                    (0.42, 0, 0),
                )
            box((side * 1.508, -1.972, 1.635), (0.013, 0.172, 0.062), iron, 0.002)
            for j in range(2):
                box((side * 1.517, -2.01 + 0.056 * j, 1.631), (0.008, 0.014, 0.032), nick)
            for a in [0, 0.114, 0.19, 2.43, 2.56]:
                with at((side * 1.25, -1.75, 0.75), (a, 0, 0)):
                    box((side * 0.236, 0, 0.525), (0.006, 0.019, 0.042), accent)

    with at((-2.26, -1.675, 0.004), (0, 0, 0.61)):
        crew.suit()
    area((2.3, -4.21, 5.318), (0, -0.56, 1.382), 500, 4.47, "ffe1b7")


if chasing:
    import pursuit

    pursuit.chase()
    scene = st.scene
else:
    st.setup((0, -10, 1.82), (0, 0, 1.51), lens=39.8, mist=98)
    scene = st.scene
    scene.render.threads = 8
    scene.camera.data.clip_start = 0.05
    country()
    hero()
print("GEOMETRY BUILT", len(parts), time.time() - start, flush=True)
from looks import finish

finish(scene, mode, final, target, chasing, save_scene=args.save_scene)
print("SECONDS", time.time() - start, flush=True)
