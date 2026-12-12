"""Bake the original Drywake geometry to an indexed runtime mesh library in Blender."""
import sys
import struct
import json
from pathlib import Path

destination = Path(sys.argv[sys.argv.index('--') + 1])
art = Path(__file__).resolve().parent
sys.path.insert(0, str(art))
# The art modules use the Blender entry point as their shared drawing namespace.
sys.argv = ['blender', '--', 'drive', str(destination)]
from studio import *
import layout
import kits
import crew
import garage_fleet
import bmesh

# Mesh RGB stays in display space. Ochre decodes once on the GPU and uses
# the independent surface byte for glass, enamel, exposed metal and lamps.
settings = art.parents[2] / 'docs/design/wasteland/approved/settings/enamel.json'
palette = {v['key']: v['hex'] for v in json.loads(settings.read_text())['palette'].values()}
library = {}
data = bytearray()

def write_mesh(key, rolled=True):
    """Each vertex is signed millimetres, snorm8 normal, RGB, surface and three pad bytes."""
    vertices = {}
    indices = []
    start = len(data)
    for (pigment, bevel), (verts, faces) in parts.items():
        col = palette.get(pigment, pigment)
        surface = 1 if pigment.startswith('+') or pigment in (beacon, dial) else 2 if pigment == paint else 3 if pigment == glass else 4 if pigment in (nick, steel, brass) else 0
        color = bytes.fromhex(col.lstrip('+'))
        raw = bpy.data.meshes.new('Drywake')
        raw.from_pydata(verts, [], faces)
        if rolled and bevel >= .009:
            bm = bmesh.new()
            bm.from_mesh(raw)
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
            bm.to_mesh(raw)
            bm.free()
        raw.update()
        raw.calc_loop_triangles()
        for t in raw.loop_triangles:
            n = tuple(round(k*127) for k in t.normal)
            for i in t.vertices:
                p = tuple(round(k*1000) for k in raw.vertices[i].co)
                v = struct.pack('<3h3b3sB3x', *p, *n, color, surface)
                if v not in vertices:
                    vertices[v] = len(vertices)
                    data.extend(v)
                indices.append(vertices[v])
        bpy.data.meshes.remove(raw)
    assert vertices, key
    library[key] = [start, len(vertices), len(indices)]
    data.extend(struct.pack('<%dI' % len(indices), *indices))
    parts.clear()
    print(key, len(vertices), len(indices)//3, flush=True)

for i in range(6):
    for k in range(2):
        kits.block(k,i)
        write_mesh(str(i + 9*k))
        kits.block(k,i,far=True)
        write_mesh('far' + str(i+9*k), False)
wheel()
write_mesh('6')
with at((0,0,-.75)):
    chair()
write_mesh('7')
jet(active=False)
write_mesh('8')
garage_fleet.bake(write_mesh)
crew.suit(emit=write_mesh)
plans = garage_fleet.plans()
for plan in plans:
    layout.validate(plan)
metadata = dict(meshes=library, plans=plans)
destination.with_suffix('.json').write_text(json.dumps(metadata, separators=(',',':')))
destination.write_bytes(data)
print('Mesh library',len(data),'bytes')
