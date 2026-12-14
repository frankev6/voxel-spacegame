"""Rock and living nacre around the six discarded shells. Dimensions in game metres."""
from math import sin, cos, pi
from random import Random
from studio import at, box
from pilots import stroke

# Thin active edge, spots, lilac root and the shadow between two laminations.
SEA, ICE, IRIS = '~38fbd4:9852ff', '~bcffe9:72deff', '~56bbdf:d566ff'
ROOT, TEAL, INDIGO, OXIDE = '373064', '246082', '182041', '80506b'
ROCK = ('26233e','26334c','293d56','304763','383655','383049','46405e')
SIDES = (-1,1)


def shelf(x,d):
    """Undercut only the end of the lane. MarketWalk samples the same ledges."""
    side=abs(x+1.62*sin(d*.21))
    back=d+17+1.66*cos(x*.31)
    lip=15+.014*x*x+.14*x+2.72*sin(x*.34)+1.26*cos(.78*x)-d
    fissure=1.51*cos(.28*x+.15*d)+.93*sin(.71*d-.24*x)
    soffit=29-.017*x*x+fissure
    base=0 if side>=24 or back<0 else soffit
    # A high western crag gives way to two broken shelves. The overhang
    # projects farther over one bank, with scree only at the far edges.
    ridge=max(0,15-.97*abs(x-13)-.87*abs(d+1))
    peak=max(0,10-1.32*abs(x+17)-abs(d+8))
    cap=34+.091*x-.008*x*x+ridge+peak+fissure
    fall=max(0,side-25,-back-2,(side-back-22)*.73)
    top=cap-1.86*fall-2.8*max(0,d-31)
    if lip<0:
        if base>0:
            return 0,0
        top-=6-1.96*lip
    return round(4*base)/4,round(4*max(0,top))/4


def basalt(rng):
    # An eroded bluff. Irregular courses still share a level at a fracture.
    # Cool igneous undersides give way to sun-baked ochre at the exposed rim.
    beds=('433449','594355','614354','804d48','945849','754755','54435e',
          '685169','925854','b06854','ca8060','d4936a')
    for d in range(-43,41,2):
        for x in range(-47,48,2):
            lo,hi=shelf(x,d)
            if hi<=lo:
                continue
            foot=lo or -.67
            color=ROCK[rng.randrange(5)]
            box((x,-d,(foot+hi)*.5),(2.016,2.017,hi-foot),color)
            # Do not skin a buried face. Give exposed cliffs a sloping seam,
            # overhanging ledges and broken individual blocks at the edge.
            cut=min(shelf(x+dx,d+dz)[1] for dx,dz in ((2,0),(-2,0),(0,2),(0,-2)))
            z=max(foot,cut-.2)
            while z<hi-.05:
                rise=min(hi-z,rng.uniform(.78,2.46))
                w=rng.uniform(2.12,2.81)
                band=int(z*.52+.067*d+.09*x+1.15*sin(x*.22))
                c=beds[band%len(beds)] if z>14 or abs(x)>25 or d< -17 else color
                box((x,-d,z+rise*.5),(w,w*.97,rise+.09),c)
                if rng.random()<.34:
                    box((x+.15,-d+.097,z+rise*.33),(w+.28,w+.14,.237),beds[(band+2)%len(beds)])
                z+=rise
            if lo>0:
                box((x,-d,lo+.21),(2.11,2.12,rng.uniform(.57,1.7)),rng.choice(ROCK))
            cap=beds[int(hi*.42+.07*x+.091*d)%len(beds)]
            box((x,-d,hi-.27),(2.12,2.11,.65),cap)
            if rng.random()<.48:
                box((x+.19,-d+.17,hi),(1.46,1.37,rng.uniform(.21,.71)),cap)
    # The sand remains exposed between the four free-standing shells.
    for j in range(23):
        d=-15+j*1.84
        w=24-max(0,d-11)*1.33
        box((0,-d,-.115),(w*2,1.89,.269+.014*sin(j)),ROCK[j%3])
        for side in SIDES:
            for k in range(5):
                x=side*rng.uniform(3.7,w)
                box((x,-d,rng.uniform(-.15,-.07)),(rng.uniform(.5,3.1),rng.uniform(.6,2.39),.36),
                    rng.choice(ROCK))


def pendant(x,y,z,length,width,s):
    # Three unequal lobes around the seed, each rooted in its stem.
    with at((x,y,z),(0,.071*s,0)):
        stroke([(0,0,.4,.126),(.27*s,.09,-.34*length,.065),
                (-.07*s,.16,-.77*length,.041),(0,0,-length,.077)],
               TEAL,n=7,samples=3,bands=((.7,SEA),(1.66,IRIS),(2.66,ICE)))
        with at((0,0,-length),scale=width):
            stroke([(0,0,.46,.18),(0,0,-.31,.54),(-.02,0,-1.05,.49),
                    (.13,0,-1.76,.039)],SEA,n=11,samples=3,bands=((.68,ICE),(2,IRIS)))
            for i in range(3):
                with at(rot=(0,0,i*2*pi/3)):
                    stroke([(0,0,.56,.113),(.59,.15,-.21,.31,.14),
                            (.664,.22,-.88,.24,.114),(.31,.46,-1.43+.16*i,.012)],
                           ROOT,(0,1,0),n=8,samples=3,bands=((.67,TEAL),(1.66,SEA),(2,ROOT)))


def canopy(rng):
    # Uneven curtains of hanging spawn. Veins run up from the wall, split
    # between the ribs, then branch into a hanging cluster above the aisle.
    for j in range(6):
        d=13.6-5.2*j
        r,h=24,28
        for s in SIDES:
            k=2*j+s
            reach=.93+.38*cos(3.71*k)
            run=2.8*sin(2.153*k)
            knots=[]
            for i in range(10):
                u=i/9
                a=reach*u
                x=s*((r-1.24)*cos(a))
                z=h*(.34+.64*sin(a))-.87*u
                y=-d+run*u+.83*sin(4*u+k)
                knots.append((x,y,z))
            # The root disappears back into the stone of the brow.
            x,y,z=knots[0]
            knots.insert(0,(s*26,y,z-1.82))
            stroke([(*p,.65-.57*i/10) for i,p in enumerate(knots)],ROOT,(0,1,0),n=11,samples=3,
                   bands=((1.33,INDIGO),(4,TEAL),(7,ROOT)))
            stroke([(x-.32*s*(1-i/10),y-.27*(1-i/10),z-.246,.107-.006*i)
                    for i,(x,y,z) in enumerate(knots)],IRIS,n=7,samples=3,bands=((3,SEA),(7,ICE)))
            for i in (4,7,9):
                x,y,z=knots[i]
                for t in range(2+(i==9)):
                    off=t*.34
                    pendant(x+off*s,y+off*.53,z+.11,rng.uniform(1.4,5.73),
                            rng.uniform(.19,.49),s)


def chamber(plate):
    # A spiral fracture through a huge older shell set into the rear wall.
    # A dark centre behind the eyes, bright growing edges out at the sides.
    for i in range(26):
        t=i/25
        a=.025+t*3.09
        x,z=cos(a),sin(a)
        stretch=1.86+1.54*sin(13*a+.12)
        stroke([(6*x,11,2+9*z,.99),(14*x-2*z,10.3,1.8+15*z,2.13),
                (19*x-2*z,9,2+21*z,1.68),((23+stretch)*x,11,2+(26+stretch)*z,.08)],
               INDIGO,(0,1,0),n=13,samples=4,bands=((1,ROOT),(2,TEAL)))
        stroke([(12*x-2*z,8.44,2+14*z,.031),(16*x-2*z,7.91,2+17*z,.256),
                (19*x-2*z,7.28,2+21*z,.17),((23+stretch)*x,10.6,2+(26+stretch)*z,.013)],
               IRIS,n=8,samples=4,bands=((1,SEA),(2.5,ICE)))
        plate((18*x-2*z,8,2+20*z),(-.24,pi/2-a,.08),
              1.55+sin(4*a)**2,5.6+stretch,.63,old=i%5==1)
    for j in range(4):
        knots=[]
        for i in range(23):
            a=.023+i*.14
            r=17.4+1.79*j+.9*sin(3*a+.6*j)
            knots.append((r*cos(a),6.18+.6*j+.57*sin(a*5),1+(r+2)*sin(a),.61+.17*cos(9*a)))
        stroke(knots,('28304e','413665','21466a','244562')[j],(0,1,0),n=13,samples=3)
        stroke([(x,y-w,z,w*.16) for x,y,z,w in knots],IRIS if j%2 else SEA,n=7,samples=3)


def reef(plate):
    # Mineral fans follow faults, never a continuous frame around the entrance.
    for x,d,count,w,yaw in ((16,5,6,3.1,.32),(-19,-11,4,2.87,-.97),
                            (-29,13,5,2.22,-1.4),(29,23,5,2.96,.45),
                            (9,-23,6,2.84,2.68),(-24,-19,3,2.78,-2.37)):
        for j in range(count):
            u=(j-.5*(count-1))
            px=2*round((x+u*3.15*cos(yaw)-1)/2)+1
            depth=2*round((d-u*3.15*sin(yaw)-1)/2)+1
            base=shelf(px,depth)[1]
            if base<3:
                continue
            size=w*(3.65+.86*cos(j*2.57)-.31*abs(u))
            with at((px,-depth,base-2.05),(0,0,yaw)):
                plate((0,0,0),(.35,.29*u-.34,.04),w,size,-.45,old=j%4==0)
                plate((0,-.74,.35),(.97,.21*u,.11),w*.71,.71*size,.31)
                stroke([(0,-.65,.32,.04),(.08,-1.44,2.2,.149),
                        (u*.21,-2.1,.53*size,.013)],SEA,n=7,samples=3)


def cavern(plate):
    rng=Random(37917)
    with at(scale=.265):
        basalt(rng)
        chamber(plate)
        canopy(rng)
        reef(plate)
