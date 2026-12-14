"""The Counterweight. The cable still goes up. The station slid down it."""
from math import pi, sin, cos
from studio import Euler, part, socket
from random import Random
from studio import at, beam, box, rod, steel, paint, trim, brass, nick, beacon, iron, V
from mechanics import shell, joint, ivory
from umbilical import hose
from panels import cladding

DESIGN = dict(tilt=.234, lift=37., reach=34., drop=18.)
VIEWS = [((6,-94,5),(0,0,28),19.5),((-74,-108,71),(0,0,26),21),
         ((-37,-48,20),(-22,-4,15),31)]
SKY = ('b2e3dd','2761a3','fff0ae')
SUN = (-.84,-.61,.62)
FOG = 203
ink, gold = '1b243e','fb9920'


def station():
    w = DESIGN['reach']
    for s in (-1,1):
        for x in (1,2,3):
            rod((s*x,0,-112),(s*x,0,190),.35,ink,12)
        with at((s*7,0,0)):
            shell((0,0,0),(7,14,50),ivory)
            shell((0,0,0),(7.3,14.5,26),paint)
            cladding((0,-6.94,0),(6.2,31),(3,13),[ivory,trim,steel],32)
            for z in [-19,-16,16,19]:
                box((0,-6.21,z),(5,1,2),ink)
                for j in range(6):
                    box((j*.71-1.78,-6.8,z),(.53,.3,1.4),beacon if j==3 else brass)
            for p in (-1,1):
                with at((0,-6.33,21.5*p)):
                    for j in range(4):
                        box((j*1.28-1.9,0,0),(.82,.39,2),gold if j%2 else ink,0,(0,.32,0))
            for x in (-4,4):
                rod((x,-1,-24),(x,-1,25),.37,ink)
        with at((s*9,0,0),(0,s*.81,0)):
            shell((0,0,w/2),(9,13,w),gold)
            shell((0,0,w*.93),(10,14,14),paint)
            cladding((0,-6.47,w*.48),(7,w*.6),(4,11),[gold,'eeb24c','a43b1a'],22+s,
                     lambda i,j: s<0 and i+j>10)
            for x in (-4.6,4.6):
                rod((x,-3,-3),(x,-3,w+4),.56,steel)
                for z in range(4,31,4):
                    box((x,-3,z),(1.45,2,1),ink)
            joint((0,-6,w*.93),3.3,ivory)
            if s==1:
                for i in range(3):
                    box((i*1.25-1.25,-2,w+8),(1,1,11-i*3),steel)
            else:
                for i in range(4):
                    hose((i,1,w),(i,-4,w-5),(i+2)*1.6,.16,ink)
        with at((s*9,0,0),(0,-s*.91,0)):
            if s>0:
                shell((0,0,-w/3),(7,10,w*.78),ink)
                shell((0,0,-w*.68),(8,11,15),ivory)
                cladding((0,-5.51,-w*.68),(5,11),(2,6),[ivory,'d7dcab'],13)
                for y in (-2,2):
                    rod((0,y,-w*.84),(0,y,-w*1.01),2,ink,16,1.2)
            else:
                shell((0,0,-6),(7,9,13),iron)
                cladding((0,-4.51,-9),(6,8),(5,4),[gold,steel],91,lambda i,j:j<(i%3)+1)
                for x in range(-3,4):
                    rod((x,-2,0),(x,.37*x,-14-2*(x%3)),.32,nick)
            for x in (-2,2):
                rod((x,-5,(-.64 if s>0 else -.38)*w),(x,-5,0),.68,steel)
        # Remnants of a second ring and its tension lines.
        for y in (3,5):
            beam((s*9,y,18),(s*30,y,19),1,steel)
            for i in range(8):
                beam((s*(9+i*2.6),y,18),(s*(11+i*2.5),y,11+i),.35,steel)
            hose((s*3,y,58),(s*30,y,20),10,.19,ink)
            hose((s*30,y,19),(s*24,y,-14),5,.19,ink)
    shell((0,0,0),(29,17,13),ink)
    cladding((0,-8.5,0),(24,10),(10,6),[paint,'bd321b','dd5032'],2,
             lambda i,j: i>7 and i+j<12)
    shell((0,-9,0),(15,5,7),ivory)
    for i in range(-6,7):
        box((i,-11.58,.15),(.83,.5,2.8),ink)
        box((i,-11.84,.24),(.62,.08,.28),beacon if i%4 else gold)
    for s in [-1,1]:
        joint((s*12,-7,0),3.4,trim)
        for i in range(5):
            hose((s*(9+i),-3,0),(s*(14+i),-1,-12),i*2+5,.12,ink)


MOTION = {'lift': (2., True)}
SPANS = {'cable_L': ('hook', 'sling_L'), 'cable_R': ('hook', 'sling_R')}
SLING = Euler((0,-.36,.1))


def poses(name, t):
    from poses import slide
    # The cab is tilted. Pay out the line vertically in the station frame.
    down = SLING.to_matrix().T @ V((0,0,-1))
    return {'cab': slide(down, DESIGN['drop']*.5*(1-cos(2*pi*t)), limits=(0,32))}


def mechanism():
    pivot = V((0,0,DESIGN['lift']))
    turn = Euler((0,DESIGN['tilt'],.06))
    anchor = V((-20,-3,-9))
    hook = pivot + turn.to_matrix() @ anchor
    ends = [("L", V((-1,0,0))), ("R", V((1,0,0)))]
    with at(pivot,turn), part("lift"):
        station()
        socket("sling",anchor)
        for tag, offset in ends:
            socket("sling_"+tag, anchor + turn.to_matrix().T @ offset)
    # One last car suspended from the sheared arm.
    center = hook + V((0,-1,-15))
    pin = V((0,0,5))
    with at(center,SLING), part("cab"):
        socket("hook",pin)
        shell((0,0,0),(10,7,5.8),paint)
        cladding((0,-3.58,-.4),(7,3),(6,2),[gold,ivory],77)
        for i in range(-3,4):
            box((i,-3.6,1.22),(.85,.34,1.35),ink)
            box((i,-3.8,1.22),(.67,.08,.58),beacon if i<1 else trim)
        box((0,0,-3),(7,5,1),iron)
        for s in (-1,1):
            beam((s*3,0,2.5),pin,.38,steel)
    with part("cables", hook):
        for tag, offset in ends:
            with part("cable_"+tag, hook):
                hose(center + SLING.to_matrix() @ pin,hook+offset,.12,.17,ink)


def build(variant=0):
    with part("station"):
        mechanism()
    if variant != 1:
        bridge()
        ravine()


def bridge():
    import kits, crew
    box((0,-40,-2.3),(11,79,4),ink)
    for i in range(27):
        y = -79+3*i
        with at((0,y,0)):
            for j in range(-2,3):
                if i==26 and j>0:
                    continue
                box((j*2,0,-.2),(1.974,2.91,.4),nick if abs(j)>1 else steel,.04)
                if i%2:
                    box((j*2,0,.02),(.074,2,.04),ivory)
            for s in (-1,1):
                box((5.26*s,0,.2),(.61,2.96,.9),gold if i%3==0 else iron)
                if not i%3:
                    box((5.26*s,0,1.2),(.71,.76,1.9),iron)
                    box((5.26*s,0,2.1),(.66,.69,.26),beacon)
                    beam((5*s,0,-1),(5*s,9,-6),.46,paint)
    for s in (-1,1):
        for i in range(8):
            a = -79+i*9
            hose((5.26*s,a,1.65),(5.26*s,a+9,1.65),.76,.042,ink)
        beam((2.9*s,-79,.04),(2.9*s,-2,.04),.12,ivory)
        for i in range(15):
            for j in range(4):
                box((s*(3.33+j*.33),-78+i*5,.054),(.19,1.61,.04),gold,0,(0,0,-.44*s))
    with at((1,-66,.03),(0,0,.29)):
        kits.keel(2)
    with at((-2,-67,.03),(0,0,pi)):
        crew.suit()


def ravine():
    import selvage
    rng = Random(231)
    pick, r = rng.choice, rng.uniform
    box((0,0,-56),(400,410,2),'14647a')
    for i in range(32):
        x,y,z = r(-90,90),r(120,190),r(12,92)
        for _ in range(7):
            box((x+r(-6,6),y+r(-6,6),z-r(50,80)),(14,14,100),pick(selvage.ROCK))
    for i in range(105):
        side = pick([-1,1])
        x,y = r(29,94)*side,r(-43,120)
        z = r(14,48) if y>10 else r(-13,10)
        for j in range(16):
            w = r(4,12)
            a,b,c = x+r(-9,9),y+r(-9,9),z-r(0,11)
            box((a,b,c-42),(w,w,84),pick(selvage.ROCK))
            box((a,b,c),(w+.21,w+.21,.87),pick(selvage.MOSS))
            for k in range(3):
                d = r(.1,1)
                box((a,b,c-8*k-2),(w+d,w+d,d*2),pick(selvage.ROCK))
    for x,y,z,scale in [(-19,-64,-6,.91),(22,-51,-8,1.02),(-35,-8,6,1.19),(42,8,10,1.4)]:
        box((x,y,z-31),(9,11,62),pick(selvage.ROCK))
        with at((x,y,z),(0,0,pi if x>0 else 0),scale):
            selvage.loom(abs(x))
    for j in range(285):
        a = r(-1,1)
        x,y = r(-21,21), r(-64,0)
        z = 4+3*sin(x*.2)+a*3
        with at((x,y,z),(a,1.3*a,x)):
            box((0,0,0),(.054,.04,.21),selvage.LEMON if j%4 else ivory)
    for s in (-1,1):
        for i in range(3):
            z = DESIGN['lift']-10
            hose((7*s+i-3,0,z),(s*43,13,-4),11+i*1.4,.118,ink)
        for j in range(24):
            x,y = r(24,48)*s,r(-29,52)
            h = r(-8,13)
            for _ in range(14):
                w = r(1,4)
                a,b,c = x+r(-4,4),y+r(-5,5),h+r(-5,5)
                box((a,b,c-26),(w,w,52),pick(selvage.ROCK))
                box((a,b,c),(w+.39,w+.26,.73),pick(selvage.MOSS))
            if j%5==0:
                with at((x,y,h),(0,0,r(-3,3)),r(.45,.97)):
                    selvage.loom(42+j)
