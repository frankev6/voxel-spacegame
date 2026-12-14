"""Bake the original Drywake geometry to an indexed runtime mesh library from the shared geometry."""
import sys
import struct
import json
from pathlib import Path

destination = Path(sys.argv[sys.argv.index('--') + 1])
art = Path(__file__).resolve().parent
sys.path.insert(0, str(art))
# The art modules use the entry point as their shared drawing namespace.
sys.argv = ['blender', '--', 'drive', str(destination)]
from studio import *
import layout
import kits
import crew
import garage_fleet

library = {}
data = bytearray()
if 'bpy' not in sys.modules:
    import model, transfer
    model.reset()

    def write_mesh(key, rolled=True):
        chunks = [(color, verts) for _, color, verts in model.batches(stock=True, rolled=rolled)]
        n, m, raw = transfer.indexed(chunks)
        library[key] = [len(data), n, m]
        data.extend(raw)
        model.clear_geometry()
        print(key, n, m//3, flush=True)
else:
    # Only for reproducing the original bake with Blender.
    import bmesh

    # Mesh RGB stays in display space. Ochre decodes once on the GPU and uses
    # the independent surface byte for glass, enamel, exposed metal and lamps.
    settings = art.parents[2] / 'docs/design/wasteland/approved/settings/enamel.json'
    palette = {v['key']: v['hex'] for v in json.loads(settings.read_text())['palette'].values()}
    # Treatment scenes index their worn bevels as a second, exposed nickel
    # material. Keep that distinction when the player recolours a fitted plate.
    nickel = bytes.fromhex(palette[nick])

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
                exposed = bevel <= .016 and pigment in (paint, accent, trim, steel, iron, rust)
                bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1,
                                affect='EDGES', clamp_overlap=True, material=1 if exposed else -1)
                bm.to_mesh(raw)
                bm.free()
            raw.update()
            raw.calc_loop_triangles()
            for t in raw.loop_triangles:
                exposed = raw.polygons[t.polygon_index].material_index == 1
                n = tuple(round(k*127) for k in t.normal)
                for i in t.vertices:
                    p = tuple(round(k*1000) for k in raw.vertices[i].co)
                    v = struct.pack('<3h3b3sB3x', *p, *n, nickel if exposed else color, 4 if exposed else surface)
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
garage_fleet.wheel_trim()
write_mesh('6')
with at((0,0,-.75)):
    chair()
write_mesh('7')
jet(active=False)
write_mesh('8')
garage_fleet.bake(write_mesh)

def workwear(key):
    """Hardware stays with the original moving sleeve, helmet or kneepad."""
    if key == 'helmet':
        with at((0,-.046,1.656),(0,0,-.08)):
            # A cool laminated mask, twin breathing couplers and rim screws.
            box((0,-.242,.012),(.374,.028,.152),'101c39',.013)
            box((0,-.257,.045),(.279,.007,.019),beacon,.003)
            for s in (-1,1):
                ring((s*.126,-.247,-.118),(0,1,0),.05,.007,nick,24)
                ring((s*.226,.015,0),(1,0,0),.085,.009,iron,24)
                for z in (.096,-.069):
                    rod((s*.183,-.226,z),(s*.183,-.242,z),.008,brass,6)
                for j in range(3):
                    box((s*.174,-.258,.008-j*.022),(.025,.008,.01),dial)
                # Machined ports have a dark gasket, a nickel throat and
                # a bright, recessed blue centre in the approved mask.
                ring((s*.126,-.254,-.118),(0,1,0),.036,.006,steel,18)
                rod((s*.126,-.251,-.118),(s*.126,-.265,-.118),.022,beacon,18)
            for j in range(5):
                box((-.051+j*.025,-.238,-.145),(.008,.014,.062),nick)
            box((0,-.273,.132),(.349,.009,.008),steel)
            for x,w in ((-.119,.032),(-.081,.019),(.091,.046)):
                box((x,-.274,.149),(w,.009,.009),'a98c73',0,(0,-.086,0))
            for x,z in ((-.072,.177),(-.064,.17),(.127,.175)):
                box((x,-.201,z),(.033,.006,.006),steel,0,(0,-.47,0))
    elif key == 'chest':
        for s in (-1,1):
            box((s*.153,-.219,1.103),(.072,.034,.068),steel,.008)
            box((s*.153,-.239,1.103),(.048,.012,.025),iron)
            rod((s*.134,-.21,1.332),(s*.134,-.223,1.332),.01,nick,6)
        for j in range(4):
            box((-.084+j*.056,-.242,1.193),(.032,.015,.013),brass)
        # A pair of worn keeper straps on the belt.
        for s in (-1,1):
            box((s*.102,-.233,1.009),(.016,.009,.056),nick)
            for z in (1.144,1.307):
                rod((s*.147,-.205,z),(s*.147,-.218,z),.012,iron,6)
    elif key.startswith('cap'):
        s = -1 if key.endswith('-1') else 1
        with at((s*.298,0,1.342),(0,s*.17,0)):
            for x,z,length in ((-.042,.028,.039),(-.026,.003,.064),(-.021,-.018,.037)):
                box((s*x,-.154,z),(length,.005,.009),steel,0,(0,-.5*s,0))
            rod((s*.051,-.149,-.03),(s*.051,-.16,-.03),.013,brass,6)
            for i in range(3):
                box((s*(.046-i*.018),-.154,.016),(.009,.006,.066),brass,0,(0,-s*.14,0))
    elif key.startswith('boot'):
        s = -1 if key.endswith('-1') else 1
        with at((s*.173,s*.155,.153),(0,0,s*.19)):
            # The toe plate sits above the rubber sole, so the detail
            # follows foot placement without changing the contact height.
            box((0,-.237,-.049),(.166,.009,.02),iron)
            for x in (-.067,.067):
                rod((x,-.231,-.011),(x,-.247,-.011),.01,nick,6)
            box((s*.024,-.235,.031),(.086,.009,.011),accent,0,(0,s*.14,0))
    elif key.startswith('knee'):
        s = -1 if key.endswith('-1') else 1
        with at((s*.141,-.105+s*.118,.546)):
            for x in (-.053,.053):
                rod((x,-.173,0),(x,-.186,0),.012,iron,6)
            box((s*.019,-.171,-.052),(.047,.009,.01),nick,0,(0,-.31,0))
    elif key == 'scarf':
        # Fold the two existing tails back on themselves. A crease along
        # their edges keeps the silhouette legible as they turn into the wind.
        for layer in range(2):
            a = V((-.16,0,1.45))
            for j in range(10):
                b = V((-.334-j*.063, .113+j*.106,
                       1.524+sin(j*1.03+layer)*.027-j*(.046+layer*.026)))
                down = V((.009, .006, -.084 if layer == 0 else -.052))
                seam = V((-.006, .008, .014))
                for front, back, color in ((a,b,crew.red),(b,a,crew.red)):
                    mesh([front,back,back+down,front+down],[(0,1,2,3)],color)
                beam(a+down,b+down,.011,'752128',.013)
                beam(a+seam,b+seam,.009,'d64627',.012)
                a = b
    elif key == 'pack':
        for s in (-1,1):
            for x in (.068,.432):
                for z in (1.116,1.324):
                    rod((x*s,.564,z),(x*s,.58,z),.012,brass,6)
            box((s*.25,.538,1.069),(.299,.022,.019),accent)
            cable((s*.433,.467,1.053),(s*.22,.45,.979),.068,.012,iron)
    write_mesh(key)


crew.suit(emit=workwear)
plans = garage_fleet.plans()
for plan in plans:
    layout.validate(plan)
metadata = dict(meshes=library, plans=plans)
destination.with_suffix('.json').write_text(json.dumps(metadata, separators=(',',':')))
destination.write_bytes(data)
print('Mesh library',len(data),'bytes')
