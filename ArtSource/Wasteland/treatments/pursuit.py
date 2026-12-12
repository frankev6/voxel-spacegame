"""The second camera. A transfer onto the Breakwater at the pass."""

from studio import *
import studio as st
import desert, strata, crew, kits
import salvage


def ground(x, y):
    u = max(y - 12, 0.0)
    bend = max(0.0, abs(x + 2) - 9)
    return (
        0.00155 * bend * bend * max(0.0, 27.0 + 17 * cos(0.23 * y + 0.02 * x))
        + max(-1.13, -0.01 * max(0.0, y - 3) ** 1.44)
        + 0.88 * (1 - cos(0.176 * u))
        + 3.26 * min(u / 64, 1.0) * (sin(0.16 * x + 0.081 * y) + 0.48 * sin(0.33 * y + 0.1 * x))
    )


def chase():
    st.setup((1.04, -10.51, 4.22), (-1.11, 5.9, 1.92), lens=23.5, mist=120, roll=-2.6)
    desert.drift(ground)
    strata.spanrock(-1.5, 38.5, -1.73, 27.4, 14.8, 8.61, -0.05)
    for x, y, w, h in [
        (14, 27, 9, 20),
        (-21, 18, 14, 22),
        (15, 12, 11, 16),
        (-13, 49, 8, 31),
        (17, 77, 7, 27),
        (-14, 76, 7, 20),
        (-27, 64, 23, 18),
        (-16, 41, 8, 34),
        (19, 79, 10, 29),
        (16.8, 40, 14, 32),
        (10.9, 44, 5, 23),
    ]:
        strata.butte(x, y, -5, w, h)
    with at((0.41, -0.62, 0.028), (0, 0.014, pi - 0.206)):
        kits.keel(2)
        # Driver viewed through the rear of the cage.
        box((-0.367, -0.111, 1.904), (0.444, 0.487, 0.353), crew.ivory, 0.066)
        for x in [-0.36, -0.49]:
            box((x, -0.109, 2.084), (0.064, 0.243, 0.021), crew.red, 0.003)
        for d in [-1, 1]:
            box((d * 0.726, 2.482, 1.407), (0.4, 0.083, 0.088), iron, 0.007)
            box((d * 0.726, 2.53, 1.408), (0.368, 0.017, 0.051), tail)
    for sign in (-1, 1):
        for j in range(54):
            y = -8 + 0.121 * j
            x = sign * 1.26 + 0.42 + 0.185 * y + 0.015 * y * y
            box((x, y, 0.017), (0.426, 0.065, 0.028), "b07a4e", 0, (0, 0, 0.104 * sign - 0.21 - 0.031 * y))
    for j in range(1050):
        y = rand(-8, 31)
        x = rand(-14, 14)
        r = rand(0.019, 0.095) if abs(x) < 4.6 else rand(0.038, 0.287)
        if -12 < x < -2.8 and y > 0:
            r *= 0.22
        box(
            (x, y, ground(x, y)),
            (r, r * 1.28, r * 0.93),
            pick(["63392a", desert.ochre, desert.clay, desert.sand, desert.deep]),
        )
    with at((-7.5, 14.253, 0.18), (-0.021, 0, pi - 0.069)):
        salvage.hauler()
        # Recovery hatch, cable drum, warning chevrons, tie downs and service lighting.
        box((0, 10.49, 5.75), (4.87, 0.243, 2.738), steel, 0.049)
        box((0, 10.69, 5.75), (2.41, 0.219, 2.477), iron, 0.047)
        for j in range(8):
            box((0, 10.812, 4.84 + 0.259 * j), (2.31, 0.066, 0.217), trim, 0.019)
            box((0, 10.864, 4.77 + 0.259 * j), (2.29, 0.07, 0.037), steel)
        for side in [-1, 1]:
            box((side * 1.852, 10.74, 5.735), (1.149, 0.33, 2.414), paint, 0.08)
            box((side * 1.852, 10.91, 5.735), (0.951, 0.112, 1.863), iron, 0.052)
            for j in range(7):
                box((side * 1.859, 11.01, 4.953 + j * 0.25), (0.824, 0.146, 0.126), nick, 0.028, (-0.37, 0, 0))
            for j in range(3):
                box((side * 2.333, 10.994, 5.131 + j * 0.61), (0.091, 0.12, 0.49), tail, 0.017)
            beam((side * 0.733, 10.95, 5.308), (side * 1.262, 10.95, 4.374), 0.135, accent, 0.179, 0.021)
            beam((side * 0.74, 10.95, 6.225), (side * 1.185, 10.95, 7.103), 0.135, accent, 0.175, 0.022)
            rod((side * 1.31, 10.92, 4.381), (side * 1.31, 10.92, 7.341), 0.068, iron, 14)
            for x in [0.55, 1.63]:
                box((side * x, 10.76, 7.061), (0.979, 0.271, 0.151), iron, 0.012)
                for i in range(4):
                    box((side * (x - 0.27 + 0.18 * i), 10.913, 7.055), (0.116, 0.04, 0.088), dial)
            cable((side * 2.317, 10.99, 4.538), (side * 0.351, 10.965, 4.41), 0.564, 0.057, soot)
        rod((0, 10.898, 5.751), (0, 11.193, 5.751), 0.798, iron, 16)
        for r, w, c in [
            (0.723, 0.043, steel),
            (0.626, 0.053, paint),
            (0.491, 0.054, nick),
            (0.3, 0.038, accent),
        ]:
            ring((0, 11.224, 5.751), (0, 1, 0), r, w, c, 24)
        for i in range(10):
            a = 2 * pi * i / 10
            x = 0.617 * cos(a)
            z = 5.751 + 0.617 * sin(a)
            rod((x, 11.201, z), (x, 11.287, z), 0.055, brass, 8)
        rod((0, 11.23, 5.751), (0, 11.237, 5.751), 0.223, beacon, 12)
        for d in [-1, 1]:
            box((d * 1.866, 10.57, 3.807), (1.035, 0.07, 0.28), iron)
            for j in range(4):
                box((d * (1.5 + 0.241 * j), 10.644, 3.818), (0.188, 0.14, 0.139), tail)
            for j in range(6):
                box((d * (0.38 + 0.353 * j), 10.58, 2.388), (0.189, 0.09, 0.502), accent, 0, (0, 0.379, 0))
            for z in [6.91, 5.1, 2.17]:
                box((d * 2.26, 10.401, z), (0.176, 0.168, 0.17), dial)
    # A jump from the roof into the gap behind the deck
    with at((0.182, 2.148, 3.652), (0.38, -0.34, pi + 0.79)):
        crew.suit("diver", True)
        for x in [-0.25, 0.25]:
            for j in range(16):
                h = 0.911 - j * 0.052
                w = 0.064 - 0.003 * j
                box((x, 0.36, h), (w, w, 0.074), beacon if j < 8 else light)
            for j in range(46):
                v = rand(0.01, 0.04)
                box(
                    (x + rand(-0.13, 0.13), rand(0.27, 0.48), rand(-0.44, 0.934)),
                    (v, v, rand(0.047, 0.15)),
                    pick([spark, dial, light]),
                )

    for j in range(5):
        y = 6.1 + j * 6.61
        x = 5.12 + 0.36 * j
        z = ground(x, y)
        with at((x, y, z), (0, 0.12, 0)):
            box((0, 0, 0.779), (0.314, 0.383, 2.47), iron)
            box((0, 0, 1.11), (0.373, 0.39, 0.32), paint)
            box((0, 0, 1.68), (0.229, 0.408, 0.664), light)
            for d in (-1, 1):
                box((0, -0.239, 0.77 + d * 0.115), (0.4, 0.029, 0.134), accent, 0, (0, 0.52 * d, 0))

    def shower(x, y, r, sz, n):
        for j in range(n):
            d = rand(0.11, 1.0)
            a = pick([-1, 1])
            z = rand(0.014, 1.64) * d * sz
            px = x + a * (r + rand(-0.24, 1.89) * d * sz)
            py = y - rand(1.5, 5.65) * d * sz
            if py < -7.12:
                continue
            w = rand(0.005, 0.046) * sz
            box(
                (px, py, z),
                (w, w * rand(1.67, 6.0), w),
                pick(
                    [desert.clay, desert.deep, desert.pale, desert.sand, spark if j % 9 == 0 else desert.ochre]
                ),
                0,
                (rand(-0.61, 0.21), 0, a * 0.31),
            )

    shower(0.05, -2.32, 1.27, 0.858, 320)
    shower(-8.04, 4.93, 3.02, 1.196, 482)
    area((2, -4, 7), (0, 0, 1.52), 622, 3.21, "ffdab3")
