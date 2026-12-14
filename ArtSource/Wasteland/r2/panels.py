"""Weathered plates on the local -Y face. Keep each seed local to its panel."""
from random import Random
from studio import at, box, rod, beam, iron, rust, steel, nick


def fracture(center, width, height, seed, depth=.14):
    """Peel a torn panel back and leave strands hanging in its opening."""
    rng = Random(seed)
    with at(center):
        for i in range(6):
            x = (i-2.5)*width/6
            top = (x,0,height*.5)
            end = (x,-rng.uniform(.1,.48)*width,rng.uniform(-.44,.35)*height)
            beam(top, end, width*.15, rng.choice([nick,steel,rust]), depth)
            if i%2:
                rod(end, (x+depth,end[1],-height*rng.uniform(.5,1.7)), .14*depth, iron, 6)


def cladding(origin, size, grid, colors, seed, damage=None, depth=.14):
    """Grid around a local centre, optionally cut out cells using damage(col,row)."""
    w,h = size
    cols,rows = grid
    dx,dz = w/cols,h/rows
    with at(origin):
        for j in range(rows):
            for i in range(cols):
                key = seed+1009*j+i
                rng = Random(key)
                pos = ((i+.5)*dx-w/2,0,(j+.5)*dz-h/2)
                if damage and damage(i,j):
                    fracture(pos,dx,dz,key,depth)
                    continue
                with at(pos):
                    box((0,0,0),(dx*.96,depth,dz*.97),rng.choice(colors))
                    for _ in range(rng.randrange(1,6)):
                        length = rng.uniform(.05,.67)**2*dz
                        box((rng.uniform(-.46,.46)*dx,-depth*.53,(dz-length)*.49),
                            (rng.uniform(.01,.095)*dx,depth*.2,length),rng.choice([nick,rust]))
                    for side in (-1,1):
                        box((side*.37*dx,-depth*.54,-dz*.36),(.19*dx,depth*.32,.045*dz),iron)
