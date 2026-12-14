"""Run with Blender -b --factory-startup --python-exit-code 1 -P this_file.py."""
from math import pi
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.argv = ['blender', '--', 'study', '']
from studio import at, box, iron, parts, steel, V
from mechanics import limb, shell
from panels import cladding
from habitat import scatter


def vertices(color):
    return [v for (key, _), (verts, _) in parts.items() if key == color for v in verts]


# Mark the right socket on a turned, scaled shell. Its world position follows width.
for width in (2, 4):
    parts.clear()
    with at((10,11,13), (0,0,pi/2), 2):
        body = shell((0,0,0), (width,6,8))
        assert body.top == V((0,0,4)) and body.front == V((0,-3,0))
        assert body.point(-1,.5,0) == V((-width/2,1.5,0))
        box(body.right, (.1,.1,.1), 'marker')
        limb(body.right, (4,0,2), (5,0,1), color='arm')
    center = sum(vertices('marker'), V((0,0,0))) / 8
    assert (center - V((10,11+width,13))).length < .0001
    for color, location in [(steel,center), ('arm',V((10,19,17))), (iron,V((10,21,15)))]:
        assert any((v-location).length < .25 for v in vertices(color)), color


def facade(damage=None):
    parts.clear()
    cladding((0,0,0), (6,3), (2,1), ['plate'], 49, damage)
    return [tuple(v) for v in vertices('plate')]


intact = facade()
split = facade(lambda i,j: i == 0)
assert len(intact) == 16 and split == intact[8:]  # other plate stays in place
assert any(v.y < -.4 for verts,_ in parts.values() for v in verts)  # peeled outward


def sites(**filters):
    return [(tuple(p), rng.random()) for p,rng in
            scatter(17, 100, (-3,3,-2,2), lambda x,y: y, **filters)]


all_sites = sites()
kept = sites(path=lambda y: y/2, clearance=.7, altitude=(-1,1))
assert 0 < len(kept) < len(all_sites)
assert kept == [(p,r) for p,r in all_sites if abs(p[0]-p[1]/2) >= .7 and -1 <= p[2] <= 1]
print('Mounts, local pose, linkage, torn plates and deterministic scatter passed.')
