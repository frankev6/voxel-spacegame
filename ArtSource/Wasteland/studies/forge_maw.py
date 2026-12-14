"""Forge, from the diver's approach. Export the sleeping pose. tools/pv forge_maw open=1"""
from math import cos, sin, pi
from random import Random

from studio import at, mesh, part, socket
from pilots import stroke, oval

DESIGN = {'open': 0.0}
VIEWS = [((0,-93,2),(0,0,4),29), ((-4,-37,1),(0,0,3),20), ((2,23,0),(0,0,1),15)]
SUN = (-.47,-.82,.67)
SKY = ('512634','0e1835','ffbf72')
FOG = 158
INK, SHALE, BLUE, SEA, NACRE = '@170e26','@31213d','@293652','@316777','@72c6ab'
WINE, RUSSET, RED, ORANGE, ROSE = '@591632','@8a2833','@c44632','@ed7135','@e65c53'
OCHRE, SAND, BONE, TIP = '@b2552c','@e49a54','@ffce89','@fff1c5'
FIRE, GOLD, COLD = '@+ff4119','@+ffb436','@+51eedb'
BOTH = (-1,1)


def bite(j):
    # Forge.Seam / Bite at world column -j. The hinge moves each half 15 m.
    return (2.15*cos(j*.25) - .56*sin(j*1.92),
            2.64 + 1.24*cos(j*2.81) + 2*(abs(j)/16)**3 + (3.1 if abs(j) in (8,12) else 0))


def gum(s):
    # Cross-section traced from the closing seam out over the lip and back
    # under the palate. The camera sees the reverse after being swallowed.
    layers = [(3,.0,WINE),(1,1.45,RUSSET),(.2,2.25,ROSE),(-.7,3.33,WINE),
              (-.1,6.8,RUSSET),(.5,12,WINE),(2,24,SHALE),(9,28,SHALE),
              (10,13,WINE),(8.5,8,RUSSET),(8,4,WINE),(7,3,ROSE),(6,.1,WINE),(3,0,WINE)]
    verts = []
    for y,z,_ in layers:
        for i in range(81):
            j = (i-40)*.5
            f = abs(j/20)
            verts.append((j*1.25,y+.68*sin(j*1.7)*min(1,z/4)+1.1*f*f,
                          bite(j)[0] + s*(z*(1-.32*f*f)-.52)))
    for k,(_,_,shade) in enumerate(layers[:-1]):
        # On the front the upper uses X cross Z (toward camera).
        faces=[(i,i+1,i+82,i+81)[::s] for i in range(k*81,k*81+80)]
        mesh(verts,faces,shade)


def jaws(s,rng):
    gum(s)
    for j in range(-16,17):
        x = j*1.25
        z,length = bite(j)
        f = abs(j)/16
        y = -.79 - s*.97 + .62*f*f + .41*cos(j*1.31)
        curl = -.035*x + rng.uniform(-.28,.28)
        spread = .25*(1-s) + .19*sin(j*2.414)
        # Colour and blade camber change along a single unbroken tooth.
        w = .48+.19*length/5 + rng.uniform(-.09,.09)
        stroke([(x, y+1.4, z+s*5.5, w*1.36,1.28),
                (x, y-.15, z+s*3.2, w,1.02),
                (x+spread*.5, y-.39, z+s*.91,w*.73,.72),
                (x+spread+curl*.4,y-.33,z-s*length*.6,w*.45,.41),
                (x+spread+curl,y+.65,z-s*length,.045,.06)],OCHRE,n=13,samples=3,
               bands=((.67,SAND),(1,RUSSET),(1.33,SAND),(2,BONE),(3,TIP)))
        # Short inward-facing hooks, visible from the sealed side.
        stroke([(x,6.9,z+s*4,.92),(x,8.1,z+s*2.5,.6),
                (x+.3,8.2,z+s*.86,.32),(x+.35,7.2,z-s*length*.51,.04)],RED,
               n=9,samples=3,bands=((1,SAND),(2,BONE)))
        for inside in (False,True):
            dy, k = (7.66,1) if inside else (y,-1)
            # Muscular flutes around the roots, each terminating in a warm pit.
            h = rng.uniform(6.2,11.5)
            stroke([(x,dy-k*1.11,z+s*h,.88,1.6),(x,dy+k*.33,z+s*5.8,.85,1.31),
                    (x,dy+k*.7,z+s*3.96,.55,.78),(x+.14,dy+k*.49,z+s*3.17,.12,.15)],
                   RUSSET,n=10,samples=3,bands=((.67,RED),(1.33,WINE),(1.67,ROSE),(2.33,ORANGE)))
            if j%2==0:
                oval((x,dy+k*1.46,z+s*4.54),(.18,.18,.31),FIRE if j%4 else GOLD,n=8)
    for t in BOTH:
        for i in range(8):
            x = (i+.5)*2.69
            z = bite(x/1.25*t)[0]
            y = -2.67-.78*s + .32*sin(i*2)
            h = 18+3*cos(i*.612)-.48*i
            # Overlapping cheek scutes sweep toward the centre of the mouth.
            stroke([(t*(x+2.26),3,z+s*(h+6),2.9,3.3),
                    (t*(x+1.65),y+2,z+s*h,2.72,2.9),
                    (t*x,y+.34,z+s*(7.93+1.32*sin(i)),1.83,1.91),
                    (t*(x-.65),y-.4,z+s*(5.8+1.04*sin(i)),.24,.52)],
                   SHALE,n=14,samples=4,bands=((.5,BLUE),(.75,WINE),(1,RUSSET),(2,RED),
                                            (2.25,ORANGE),(2.5,SAND)))
            stroke([(t*(x+1.26),y-.77,z+s*(h-2),.12),
                    (t*(x+.45),y-1.73,z+s*10.3,.48,.26),
                    (t*(x-.43),y-1.56,z+s*(7.45+.91*sin(i)),.045)],OCHRE,
                   n=9,samples=4,bands=((.75,ORANGE),(1.5,BONE)))
            # Rows of soft palate chevrons seen on the return swim.
            stroke([(t*(x+3),7.58,z+s*17,2.59),(t*x,9.21,z+s*10,1.74),
                    (t*(x-1.3),8.74,z+s*5,.25)],WINE,n=12,samples=4,
                   bands=((.75,RUSSET),(1.25,RED),(1.75,ROSE)))
            for k in range(3):
                oval((t*(x-.43*k),10.81-.37*k,z+s*(10-k)),(.16,.27,.3-.055*k),
                     GOLD if k==0 else FIRE,n=8)


def horn(points, width, cool=False):
    # A bone spur grows out of a fluted cuff in four distinct bands.
    base,shaft,edge = (BLUE,SEA,NACRE) if cool else (WINE,OCHRE,SAND)
    stroke([(*p,r*width,.74*r*width) for p,r in zip(points,(.64,1,.7,.29,.01))],
           base,n=20,samples=5,bands=((.8,SHALE),(1,shaft),(1.4,base),(1.6,shaft),
                                      (1.8,edge),(2.2,BONE),(3.2,TIP)))


def flank(t,rng):
    # The heavy hinge overlaps the mobile jaw. Basalt plates peel up into
    # curled smokestacks over the eye line and spurs under the chin.
    with part('mantle'+str(t)):
        oval((t*29,7,0),(10.4,12.5,27.5),SHALE,(0,-t*.05,0),n=26)
        stroke([(t*25,7,-23,1),(t*25,1,-13,6.1,6.6),(t*24,1,2,4.2,7.6),
                (t*27,2,15,7.77,9.6),(t*32,7,26,5),(t*38,6,32,.5)],
               WINE,n=22,samples=4,bands=((.75,RUSSET),(1.75,SHALE),(2.25,BLUE),(3.5,SEA)))
        # Black synovial cleft at each corner of the bite.
        for i in range(6):
            stroke([(t*22.8,-.5,-11+i*.34,.81),(t*(20.62+.6*i),-4.34-.57*i,-5.3,.98,1.7),
                    (t*(20.45+.73*i),-4.52-.45*i,1+i*.53,.89,1.4),
                    (t*(23+i),-4,6+i,.22)],WINE if i%2 else RUSSET,
                   n=11,samples=3,bands=((1.33,RED if i%2 else ORANGE),(1.67,WINE)))
        for i in range(5):
            h = 13.48+3.19*i
            stroke([(t*(14.67+i),2,h+1,4.33),(t*22,-4.6,h,4.2,2.95),
                    (t*32,-5.33+.45*i,h+4.1,3.55,2.9),(t*(41-.87*i),-.24,h+11,.1)],
                   SHALE,(0,0,1),n=17,samples=4,
                   bands=((.5,WINE),(.75,RUSSET),(1.25,RED),(1.5,ORANGE),(1.75,SHALE),(2,BLUE),(2.5,SEA)))
        horn([(t*24,2,-14),(t*32,-5,-10),(t*37,-11,-1),
              (t*34.25,-13,4.8),(t*29.1,-14,6.1)],4.28)
        horn([(t*27,3,-14),(t*30,-6,-13),(t*31,-10,-8.32),
              (t*29,-12,-4.91),(t*25.47,-13.3,-3.11)],2.76,True)
        horn([(t*27,6,20),(t*30,-1,27),(t*28,-5,36),
              (t*22.34,-7.1,41),(t*14.44,-6.3,41.94)],4.07,True)
        for i in range(6):
            h=-9-i*2.9
            stroke([(t*22,4,h+8,2.8),(t*26,-3.8,h+.8,3.57,4.3),
                    (t*33,-2.8,h-2,2.8),(t*(41-i),2,h+.49*i,.08)],RUSSET,
                   (0,0,1),n=15,samples=3,bands=((1,RED),(1.33,SAND),(1.67,SHALE),(2,BLUE),(2.67,SEA)))
        for i in range(5):
            x=21.66+i*.68
            h=-8.1-i*.82
            stroke([(t*x,-4.06,h,1.03),(t*(x-1.5),-7.8,h-3,.76),
                    (t*(x-2),-9.31,h-8,.44),(t*(x+1),-7.2,h-14,.27),
                    (t*(x+5),-9,h-21+2*sin(i),.048)],RUSSET,n=11,samples=4,
                   bands=((.75,ORANGE),(1,SAND),(1.25,WINE),(1.75,BLUE),(3.5,GOLD)))
        # Arched orbital rim and a row of thermal pits recessed underneath.
        stroke([(t*15.9,-3.9,5.5,.15),(t*19,-7.3,8.8,1.91,1.61),
                (t*24.3,-9.51,12.13,2.41,2.3),(t*30,-8.85,14.81,1.56),
                (t*35,-6.88,21.47,.02)],SHALE,(0,0,1),n=18,samples=5,
               bands=((.8,BLUE),(2,SEA),(2.4,NACRE),(2.6,SAND),(3.4,BONE)))
        for i in range(6):
            x=18.4+i*2.32
            z=9.68+i*1.42
            y=-8.26-1.4*sin(i*.64)
            horn([(t*x,y+2,z-1),(t*x,y-.29,z+.37),(t*(x-.53),y-1.72,z+2.6),
                  (t*(x+.34),y-1.94,z+4.07),(t*(x+1.72),y-1.25,z+5.32)],1.29,i%2==0)
        for i in range(16):
            x=20+i*.56
            z=3.83+.25*i+.014*i*i
            r=rng.uniform(.18,.43)
            oval((t*x,-8.2,z),(.57,.48,.55),INK,n=10)
            oval((t*x,-8.62,z),(r,.19,r),COLD if i%4==0 else FIRE,n=8)
    # Each light contracts behind its own slit during sleep.
    for i,(x,y,h,r) in enumerate(((20.6,-8.18,6.99,2.25),(24.56,-9.37,9.42,1.73),
                                   (27.46,-9.17,11.45,1.25),(29.53,-8.71,13.01,.87))):
        centre = (t*x,y,h)
        with part('socket%d_%d'%(t,i),centre), at(centre,(0,-t*.5,0),r):
            oval((0,.43,0),(1.48,1.54,1.28),SHALE,n=16)
            oval((0,-.33,0),(1.25,.81,.91),INK,n=18)
            for s in BOTH:
                stroke([(-1.26,-.28,0,.019),(-.8,-.84,s*.61,.157),(.03,-1.05,s*.8,.176),
                        (.73,-.92,s*.64,.183),(1.27,-.37,.02,.047)],RED if s>0 else SEA,
                       (0,0,1),n=9,samples=3,bands=((1.66,SAND if s>0 else NACRE),))
        with part('iris%d_%d'%(t,i),centre), at(centre,(0,-t*.5,0),r):
            oval((0,-.91,0),(.97,.62,.71),ORANGE,n=18)
            oval((0,-1.19,0),(.78,.41,.663),GOLD,n=18)
            oval((-.04*t,-1.53,0),(.2,.14,.65),INK,n=14)
            oval((.24,-1.61,.23),(.12,.09,.088),COLD,n=8)
    with part('gill'+str(t),(t*25,0,0)):
        for i in range(14):
            a=i/13
            x=44.5+8.7*sin(pi*a)+1.22*cos(i*1.41)
            z=-23+45*a
            stroke([(t*28,4,.57*z,1.56,3.36),(t*34,-1,.74*z,1.92,4.7),
                    (t*(x-7),-.94+sin(i),z-1,1.84,3.84),(t*x,5,z*1.48,.045,.26)],
                   WINE,(0,0,1),n=14,samples=4,
                   bands=((.75,RED),(1,ORANGE),(1.25,RUSSET),(1.5,SHALE),(2,BLUE),(2.5,SEA)))
            for k in range(4):
                oval((t*(35.44+k*1.68),-5.53+k*.54,.78*z-.35+k*.067*z),
                     (.46-k*.08,.26,.35-k*.048),FIRE if k<2 else GOLD,n=8)


def ridge():
    with part('carapace'):
        oval((0,7,27.4),(29,8.1,11.65),BLUE,n=28)
        oval((0,8,-25),(29,7,9.84),SHALE,n=26)
        for i in range(-6,7):
            x=i*3.13
            h=45-.032*x*x+1.21*cos(3*i)
            stroke([(x,3,23,3.5),(x,-1,33-.017*x*x,2.7),
                    (.88*x,1,h-3,1.29),(.78*x,3,h,1.6)],
                   SHALE,n=17,samples=3,bands=((1,BLUE),(1.33,SEA),(1.67,SHALE),(2.33,RED),(2.67,ORANGE)))
            oval((.78*x,3,h),(1.19,1.28,.61),FIRE,n=12)
            socket('vent'+str(i+6),(.78*x,3,h))
        for t in BOTH:
            for i in range(4):
                x=4+4.36*i
                horn([(t*x,0,27),(t*x,-4,31),(t*(x-2),-8.4,36-i),
                      (t*(x-1),-10,41-2*i),(t*(x+3),-9.5,45-2*i)],2.66,True)


def build(variant=0):
    rng=Random(416)
    for s in BOTH:
        with at((0,0,s*15*DESIGN['open'])), part('upper' if s>0 else 'lower'):
            jaws(s,rng)
        flank(s,rng)
    ridge()
