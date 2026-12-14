"""Rock and living nacre around the six discarded shells. Dimensions in game metres."""
from math import sin, cos, sqrt, pi, ceil
from random import Random
from studio import at, box
from pilots import stroke

# Thin active edge, spots, lilac root and the shadow between two laminations.
SEA, ICE, IRIS = '~38fbd4:9852ff', '~bcffe9:72deff', '~56bbdf:d566ff'
ROOT, TEAL, INDIGO, OXIDE = '373064', '246082', '182041', '80506b'
ROCK = ('26233e','26334c','293d56','304763','383655','383049','46405e')
SIDES = (-1,1)


def section(d):
    # Same section as MarketWalk.MolterCave. Place blocks either side of
    # this surface so the irregular rock edges overlap at the shoulders.
    t=max(0,min(1,(68-d)/49))
    t=t*t*(3-2*t)
    return 15+10*t,20+11*t


def arch(x,r,h):
    return h*(.32+.68*sqrt(max(0,1-(x/r)**2))) if x<r else -.43


def basalt(rng):
    # A bed thick enough to climb on. Course lengths change with the bedding.
    d=-18
    while d<71:
        span=min(71-d,rng.choice((1.25,1.5,1.75,2,2.5)))
        mid=d+span*.5
        r,h=section(mid)
        x=-r-2
        bed=rng.randrange(5)
        while x<r+2:
            w=min(r+2-x,rng.choice((.75,1,1.25,1.5,1.75)))
            cx=x+.5*w
            lo=arch(abs(cx),r,h) if d>=-16 else -.43
            hi=arch(abs(cx),r+2,h+4)
            lo=round((lo-rng.random()*.48)*4)/4
            hi=round(hi*4)/4
            color=ROCK[(bed+int(2*sin(.45*cx)+rng.random()*3))%7]
            box((cx,-mid,(hi+lo)*.5),(w+.046,span+.07,hi-lo),color)
            if lo>1 and rng.random()<.54:
                box((cx,-mid,lo),(.88*w,span*rng.uniform(.34,.84),rng.uniform(.17,.95)),
                    rng.choice(ROCK))
            if rng.random()<.61:
                box((cx,-mid,hi),(.95*w,span*.84,rng.uniform(.18,.99)),rng.choice(ROCK))
            x+=w
        for side in SIDES:
            # Break up the vertical cut faces on both sides of the vault.
            for outside in (False,True):
                y=-.36
                while y<.32*h:
                    size=rng.uniform(.58,1.89)
                    x=side*(r+(1.94 if outside else .13)+rng.uniform(-.33,.31))
                    box((x,-mid,y+.5*size),(rng.uniform(.77,2.12),span+.13,size+.05),rng.choice(ROCK))
                    y+=size
                if outside:
                    for j in range(4):
                        high=rng.uniform(2,9)/(1+.43*j)
                        box((side*(r+2+j*1.38),-mid,high*.5-.63),
                            (2.26,span+rng.random(),high),rng.choice(ROCK))
        d+=span
    # Chipped columns on the back and on the broken rock lip of the entrance.
    for d,r,h in ((-18,27,35),(71,17,24)):
        for i in range(-r,r):
            hi=arch(abs(i+.5),r,h)
            lo=arch(abs(i+.5),r-2,h-4) if d>0 else -.5
            while lo<hi:
                rise=min(hi-lo,rng.uniform(.59,2.23))
                box((i+.5,-d,lo+.5*rise),(1.02,rng.uniform(.4,2.73),rise+.08),rng.choice(ROCK))
                lo+=rise
    # A dark floor under the spine, below the walk surface and flush with sand.
    for j in range(47):
        d=-15+j*1.84
        r,_=section(d)
        box((0,-d,-.115),(r*2,1.89,.269+.014*sin(j)),ROCK[j%3])
        for side in SIDES:
            for k in range(5):
                x=side*rng.uniform(3.7,r)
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
    for j in range(12):
        d=67-6.62*j
        r,h=section(d)
        for s in SIDES:
            k=2*j+s
            reach=.93+.38*cos(3.71*k)
            run=2.8*sin(2.153*k)
            knots=[]
            for i in range(10):
                u=i/9
                a=reach*u
                x=s*((r-1.24)*cos(a))
                z=h*(.32+.68*sin(a))-.76*u
                y=-d+run*u+.83*sin(4*u+k)
                knots.append((x,y,z))
            stroke([(*p,.65-.57*i/9) for i,p in enumerate(knots)],ROOT,(0,1,0),n=11,samples=3,
                   bands=((1.33,INDIGO),(4,TEAL),(7,ROOT)))
            stroke([(x-.32*s*(1-i/9),y-.27*(1-i/10),z-.246,.107-.006*i)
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
    # Branching exposed mineral fans on the two desert faces. No smooth dome.
    for d in (70.8,-17.9):
        r,h=section(d)
        for i in range(17):
            a=.024+i*(pi-.048)/16
            x,z=cos(a)*r,(.32+.68*sin(a))*h
            with at((x,-d,z),(0,0,pi if d<0 else 0)):
                turn=(pi/2-a)*(1 if d>=0 else -1)
                length=5+2.3*sin(i*1.93)+4*sin(a)**5
                plate((0,0,0),(-.19,turn,.06),1.76,length,.46,old=i%5==0)
                for s in SIDES:
                    stroke([(0,-.21,0,.04),(.83*s+sin(turn)*1.2,-.66,.97,.17),
                            (sin(turn)*length*.68+.33*s,-.11,cos(turn)*length*.68,.04)],
                           SEA,n=7,samples=3)
    # Flared, overlapping shields over the exposed ribs. They stop short
    # of the dorsal path. Silica needles break through on only one side.
    for s in SIDES:
        for j in range(10):
            d=65-j*8.6+1.72*s
            r,h=section(d)
            angle=.45+.14*sin(1.72*j+s)
            x=s*(r+1.51)*cos(angle)
            z=(h+4)*(.32+.68*sin(angle))-.93
            with at((x,-d,z),(.0,s*(.39+.21*sin(j)),s*pi*.5)):
                size=10+6.5*sin(j*.62+s)**2+10*(s<0 and j in (2,3,7))
                plate((0,0,0),(.46*s,0,0),5.1,size,-.47*s,old=j%4==1)
                plate((2,.22,1),(.85*s,.24*s,0),3.21,size*.73,.49*s)
            for k in range(3):
                # Start in the weathered slope and curl back over the roof.
                a=.72+k*.28
                x=s*(r+2)*cos(a)
                z=(h+4)*(.32+.68*sin(a))
                w=2.7+.67*cos(j)
                with at((x,-d,z),(.0,.0,s*1.57)):
                    plate((0,0,-1),(.45*s,-.7,.0),w,5+3*cos(j*.71)+1.93*k,.71,
                          old=k==0 and j%3==0)
            x=s*(r+3)
            plate((x,-d,4),(-.81*s,-.26,1.57*s),3.4,14+5*cos(j*4+s),.39)
        # Splayed cheek plates shelter the entrance. A matching broken
        # rosette continues down the scree on the far side of the chamber.
        for j in range(7):
            plate((s*(16.65+j*1.14),-70+j*1.04,3.62+.7*j),
                  (.21,s*(.21+j*.13),-.37*s),3.4,20-1.27*j+3.6*sin(j),-.33*s,old=j%3==2)
            plate((s*(1+j*3.43),21+.47*j,15-1.01*j),
                  (-.34,-s*(.16+.09*j),pi),4.77,24+5*cos(j*1.8)-j,.32,old=j%4==1)


def outcrops(rng):
    # MarketWalk samples the same two-metre ledges around the outside.
    # Each face carries a thin, offset seam under the cap of blue basalt.
    for d in range(-41,71,2):
        r,h=section(d)
        for i in range(-45,46,2):
            if d>=-18 and abs(i)<ceil(r)+2:
                continue
            run=sqrt(max(0,abs(i)-r+5)**2+max(0,-d-9)**2)
            lip=26+3.1*sin(.41*i+.21*d)+2.35*cos(.37*d-.62*i)
            rise=round(4*h*(.95+.19*cos(i*.33+d*.18))*max(0,1-run/lip))/4
            if rise<=0:
                continue
            box((i,-d,.5*rise-.5),(2.04,2.04,rise+1),rng.choice(ROCK))
            for j in range(3):
                z=rise*(.96-.32*j)
                w=rng.uniform(2.14,2.57)
                box((i,-d,z-.28),(w,w,rng.uniform(.24,.68)),
                    rng.choice(('673a4b','78504a','75506a','405874','3c4562')))
            box((i,-d,rise-.18),(1.91,1.92,.48),rng.choice(('354773','41617c','56466d')))


def cavern(plate):
    rng=Random(37917)
    with at(scale=.265):
        basalt(rng)
        chamber(plate)
        canopy(rng)
        reef(plate)
        outcrops(rng)
