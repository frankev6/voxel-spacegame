"""Mechanical studies in local metres. Combine freely with mesh(), beam() and at()."""
from contextlib import nullcontext
from math import hypot
from studio import V, part
from studio import beam, brass, iron, mesh, nick, paint, rod, rubber, steel

ivory, black = 'ffebbc', '10162a'


class Mounts:
    """Signed fractions of the local half-extents. Front is -Y. Use inside the same at()."""
    def __init__(self, center, size):
        self.center = V(center)
        self.half = V(size) * .5
        self.left, self.right = self.point(-1,0,0), self.point(1,0,0)
        self.front, self.back = self.point(0,-1,0), self.point(0,1,0)
        self.bottom, self.top = self.point(0,0,-1), self.point(0,0,1)

    def point(self, x, y, z):
        return self.center + self.half * V((x,y,z))


def shell(center, size, color=paint, bevel=None):
    """Clipped armor with a rolled shoulder and a flat top for fittings."""
    m = Mounts(center, size)
    ring = ((-.73,-1),(.73,-1),(1,-.66),(1,.66),(.73,1),(-.73,1),(-1,.66),(-1,-.66))
    bands = [(-1,.79),(-.59,1),(.45,1),(.8,.92),(1,.76)]
    verts = [m.point(x*r,y*r,z) for z,r in bands for x,y in ring]
    faces = [tuple(reversed(range(8))),tuple(range(len(verts)-8,len(verts)))]
    for i in range(len(verts)-8):
        j = i+1 if i%8 < 7 else i-7
        faces.append((i,j,j+8,i+8))
    mesh(verts, faces, color, min(size)*.044 if bevel is None else bevel)
    return m


def pivot(x, y, z, r, depth, case=ivory):
    """Through pin with a sunken hexagonal drive on either side."""
    rod((x,y-depth,z), (x,y+depth,z), r, rubber, 32)
    for s in (-1, 1):
        pos = depth
        for radius, length, material, count in (
                (.93,.13,case,32), (.72,.046,nick,32), (.61,.06,iron,24),
                (.37,.11,brass,6), (.18,.02,black,6)):
            end = pos + r*length
            rod((x,y+pos*s,z), (x,y+end*s,z), r*radius, material, count)
            pos = end


def forge(y, stations, material, edge=.003):
    """Swept, clipped rectangular section along a bent forging in the XZ plane."""
    vertices, faces = [], []
    for i, (x,z,w,d) in enumerate(stations):
        a = stations[max(i-1,0)]
        b = stations[min(i+1,len(stations)-1)]
        dx, dz = b[0]-a[0], b[1]-a[1]
        k = w / hypot(dx,dz)
        for u,v in ((-.72,-1),(.72,-1),(1,-.6),(1,.6),(.72,1),(-.72,1),(-1,.6),(-1,-.6)):
            vertices.append((x+u*k*dz, y+v*d, z-u*k*dx))
        if i:
            for j in range(8):
                p, q = 8*(i-1)+j, 8*(i-1)+(j+1)%8
                faces.append((p,q,q+8,p+8))
    end = len(vertices)
    faces.extend((tuple(range(7,-1,-1)), tuple(range(end-8,end))))
    mesh(vertices,faces,material,edge)


def joint(center, radius, color=steel, depth=None):
    """Bearing centered on a local Y axle."""
    pivot(*center, radius, radius if depth is None else depth, color)


def limb(hip, knee, tip, radius=.06, color=paint, *, lower=None):
    """Pinned upper arm and twin telescopic rods between supplied joint centers."""
    a,b,c = map(V, (hip,knee,tip))
    r = radius
    mid = b.lerp(c,.57)
    beam(a,b,r*1.18,steel,r*1.34,.11*r)
    beam(a.lerp(b,.22),a.lerp(b,.7),r*1.48,color,r*1.48,.15*r)
    joint(a, r, steel)
    joint(b, r, color)
    with part(lower,b) if lower else nullcontext():
        beam(b,mid,r*1.24,color,r*1.02,.12*r)
        beam(mid,c,r*.68,iron,r*.77,.07*r)
        side = (c-b).normalized().cross(V((1,0,0)))
        if side.length < .1:
            side = (c-b).normalized().cross(V((0,0,1)))
        for sign in (-1,1):
            v = side.normalized() * (.68*sign*r)
            rod(b+v, c+v, .14*r, nick, 12)
            rod(b+v, mid+v, .23*r, iron, 12)
        joint(c, r*.72, iron, r*.93)
