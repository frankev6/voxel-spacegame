"""Sample convex parts on a 1/16 metre lattice. Bake the actual occupied cells for the page."""
import base64
import json
import numpy as np

RATE = 16
capture = None


class Volume:
    def __init__(self):
        self.cells = {}
        self.placements = []
        self.palette = []

    def add(self, label, verts, faces, color):
        if not label:
            return
        v = np.array([tuple(p) for p in verts])*RATE
        center = v.mean(axis=0)
        # Face normals are oriented outward. Ignore zero-area faces at cone tips.
        triangles = v[np.array([list(f[:3]) for f in faces])]
        a,b,c = triangles.transpose(1,0,2)
        normal = np.cross(b-a,c-a)
        normal *= np.sign(((a-center)*normal).sum(axis=1))[:,None]
        distance = (a*normal).sum(axis=1)
        # Include thin metal passing close to the cell centre. A seam is cosmetic.
        lo = np.floor(v.min(axis=0)).astype(int)
        hi = np.ceil(v.max(axis=0)).astype(int)
        grid = np.indices(np.maximum(1,hi-lo)).reshape(3,-1).T + lo
        points = grid+.5
        keep = np.ones(len(points),dtype=bool)
        for n,d in zip(normal,distance):
            keep &= (points*n).sum(axis=1) <= d+.32*np.abs(n).sum()
        if label not in self.placements:
            self.placements.append(label)
        if color not in self.palette:
            self.palette.append(color)
        code = (self.placements.index(label),self.palette.index(color))
        for p in grid[keep]:
            self.cells[tuple(int(i) for i in p)] = code

    def export(self):
        # XYZ plus placement and material, packed for a single offline script.
        raw=bytearray()
        for (x,y,z),(part,color) in sorted(self.cells.items()):
            raw.extend((x+128,y+128,z+128,part,color))
        return dict(names=self.placements,colors=self.palette,cells=base64.b64encode(raw).decode())


def export(path,frames,api):
    global capture
    models={}
    for name in ('keel','spar','mantle'):
        capture=Volume()
        frames.build(api,name)
        models[name]=capture.export()
        print(name,len(capture.cells),'occupied',len(capture.placements),'placements')
        api['parts'].clear()
    capture=None
    path.write_text('// Baked with ArtSource/Wasteland/volume.py\nconst fleet='+json.dumps(models,separators=(',',':'))+';\n')
