"""Local growth and scatter. Keep the biology and the map in the shot."""
from random import Random
from studio import V, rod


def spine(curve, radius, color, steps=16, sides=8):
    """Taper along curve(t). Return (t, centre) samples for attached growth."""
    if steps < 1:
        raise ValueError('A spine needs at least one segment')
    knots = [(i / steps, V(curve(i / steps))) for i in range(steps + 1)]
    for (t, a), (u, b) in zip(knots, knots[1:]):
        rod(a, b, radius(t), color, sides, radius(u))
    return knots


def scatter(seed, attempts, bounds, ground, *, path=None, clearance=0, altitude=None):
    """Yield (location, rng) for accepted sites. path(y) is the route centre x.
    Changing a plant or rejecting a site leaves other candidates intact.
    """
    x0, x1, y0, y1 = bounds
    locations = Random(seed)
    for _ in range(attempts):
        x, y = locations.uniform(x0, x1), locations.uniform(y0, y1)
        local = locations.getrandbits(64)
        if path is not None and abs(x - path(y)) < clearance:
            continue
        z = ground(x, y)
        if altitude is None or altitude[0] <= z <= altitude[1]:
            yield V((x, y, z)), Random(local)
