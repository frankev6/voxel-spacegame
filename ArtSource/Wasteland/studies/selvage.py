"""Selvage. A pass through a forest that combs the wind for airborne minerals."""
from math import sin, cos, pi
from random import Random
from studio import part, at, box, beam, rod, V
from habitat import scatter, spine
import kits

VIEWS = [
    ((3.1, -15, 3.95), (0, 22, 7.75), 23),
    ((-3, 13, 2), (4, 29, 9), 18),
    ((21, -16, 17), (-3, 30, 7), 30),
]
DESIGN = {'wind': .95, 'reach': 1.17, 'bloom': 1.18, 'rise': 6.}
SUN = (-.84, -.34, .54)
SKY = ('bee7cd', '5364c0', 'ffebbb')
FOG = 78
INK, JADE, MINT, PEARL = '192740', '087078', '24dbc4', 'c6ffcf'
GOLD, RED, LEMON = 'ff9721', 'e44517', '+ffd852'
ROCK = ('193349', '213650', '2c415c', '30395d')
MOSS = ('197275', '258583', '378a82', '499677')


def loom(seed=1, detail=False):
    rng = Random(seed)
    wind, reach = DESIGN['wind'], DESIGN['reach']*rng.uniform(.8,1.1)
    bend = rng.uniform(1.42,1.94)
    def crook(t):
        return V((-2.3*sin(pi*t)+7.8*t**3*reach, .7*sin(6*t), 14.4*sin(t*bend)))
    ribs = spine(crook, lambda t: .09+.62*(1-t)+1.28*(1-t)**8, INK, 25)
    # Cords that start as separate roots braid under the comb.
    for i in range(8 if detail else 4):
        def tendril(t):
            a = 2.4*i+3.7*t
            return crook(t)+V((cos(a),sin(a),-.1))*(.59-.51*t+4.1*(1-t)**12)
        spine(tendril,lambda t:.38-.33*t,(JADE,'19465e',INK)[i%3],22,6)
    for i, (t, p) in enumerate(ribs[8:]):
        w = max(.01,sin(pi*(t-.29)/.73))**.6
        for side in (-1,1):
            # A pleated, translucent-looking web. Pale tips flex with the wind.
            a = p + V((-1.7*w, side*1.5*w, 1.95*w))
            b = a + V((-.9+wind, side*.6, rng.uniform(.5,1.8)))*w
            rod(p, a, .45*w, JADE, 9, .24*w)
            rod(a, b, .25*w, MINT, 7, .014)
            if detail:
                rod(a.lerp(b,.69),b,.075*w,PEARL,6,.006)
                for j in range(3):
                    q = a.lerp(p, .24*j)
                    rod(q,q+V((.66,.2*side,-.32)),.081,MINT,6,.002)
        if i < 5 or rng.random() < .19:
            continue
        drop = rng.uniform(2.1,6.4)
        q = p + V((wind*.35, .2, -drop))
        rod(p,q,.056,JADE,7,.024)
        # Amber traps. A row of pearl vents splits the ripe one lengthwise.
        with at(q, (0,-wind*.14,0), w*DESIGN['bloom']*rng.uniform(.65,1.34)):
            rod((0,0,.4),(0,0,0),.025,RED,10,.41)
            rod((0,0,0),(0,0,-.78),.41,GOLD,10,.29)
            rod((0,0,-.78),(0,0,-1.8),.29,RED,10,.012)
            if detail:
                for j in range(7):
                    with at(rot=(0,0,j*2*pi/7)):
                        rod((0,.22,.23),(0,.47,-.1),.091,'fb5426',7,.043)
                        rod((0,.44,-.1),(0,.28,-.91),.08,LEMON,7,.011)
                        rod((0,.28,-.91),(0,.16,-1.62),.043,GOLD,6,.009)


def path(y):
    return 5*sin(.125*y)


def elevation(x, y):
    ridge = .5+.5*cos(min(pi, abs(y-58)*.094))
    return ridge * DESIGN['rise'] * max(0, min(1, 2-abs(x-path(y))*.15))


def build(variant=0):
    if variant == 1:
        # Work on the hero plant in isolation. Use the same geometry as the pass.
        VIEWS[:] = [((8,-27,10),(2,0,7.5),26),((-16,-16,14),(1,0,8),23)]
        with part("loom"):
            loom(41, True)
        box((0,0,-.3), (10,8,.6), ROCK[1])
        return
    for i, (x,y,r,s) in enumerate([
            (-9,13,-.22,.91),(11,20,3.5,1.26),(-34,36,2.88,1.22),
            (-15,49,.95,.91),(19,42,2.1,1.46),(12,69,-.73,1.2)]):
        with at((x,y,0), (0,0,r), s):
            if i==0:
                with part("loom"):
                    loom(41, True)
            else:
                loom(41+i, i<5)
    with at((path(1),1,0), (0,0,-.48)):
        kits.keel(2)
    field()


def field():
    rng = Random(27)
    pick, r = rng.choice, rng.uniform
    # Frayed shelf, with two pale ruts winding through the moss.
    box((0,70,-1.1),(210,182,1.91),MOSS[0])
    for i in range(-29,195):
        y = .53*i
        for j in range(-10,11):
            x = path(y) + j*.54
            edge = abs(j)>6
            z = elevation(x,y)+(-.039 if j in (-2,2) else r(-.03,.012))
            color = pick(('ae9c80','c5b7a0','c2b69b')) if not edge else pick(MOSS)
            box((x,y,z/2-.25),(.57,.57,z+.5),color)
            if j in (-2,2):
                box((x,y,z+.01),(.34,.44,.036),'967d6e',rot=(0,0,-.52*cos(y*.125)))
            if edge:
                w = r(.1,.43)
                box((x,y,z),(w,.39,r(.12,.41)),pick(ROCK+MOSS))
    for p,local in scatter(72,1400,(-9,10,-7,40),elevation):
        if abs(p.x-path(p.y)) < 4:
            w = local.uniform(.035,.163)
            p.z += local.uniform(.01,.05)
            box(p,(w,w*.78,w*.44),local.choice(('907168','a49071','dbcab3')))
    # Beds of shale thrust through with ancient mineralised roots.
    for k in range(62):
        y = r(4,126)
        x = pick([-1,1])*r(18,58) if y<70 else r(-86,83)
        if y<111 and abs(x)<16: continue
        h = r(6,36) if y>46 else r(2,8)
        for _ in range(20):
            a,b = r(-5,5),r(-6,6)
            z = h*max(.07,1.1-.022*(a*a+b*b))*r(.66,1.04)
            w = r(1.7,3.8)
            box((x+a,y+b,z*.5-.2),(w,w,z+.4),pick(ROCK))
            for j in range(1,int(z*.34)):
                box((x+a,y+b,j*2.9),(w+.44,w+.36,r(.2,1)),pick(ROCK))
            box((x+a,y+b,z),(w+.27,w+.22,.57),pick(MOSS))
    # The field folds into stepped mats by the roots. Bare patches let the
    # side paths read as gaps even when the spore wave is passing through.
    for p, local in scatter(82,225,(-22,22,0,75), elevation, path=path, clearance=6.5):
        h = local.uniform(.35,2.5)
        for j in range(8):
            a = j*2.4
            q = p+V((cos(a)*1.43,sin(a),-.14))
            z = h*local.uniform(.33,1.14) + q.z
            q.z = -.14
            box(q+V((0,0,z/2)), (1.5,1.4,z),local.choice(ROCK))
            box(q+V((0,0,z)), (1.61,1.51,.36),local.choice(MOSS))
            for _ in range(4):
                stem = q+V((local.uniform(-.65,.65),-.78,z))
                beam(stem,stem+V((0,0,-local.uniform(.21,.87))),.124,local.choice(MOSS))
                box(stem,(.23,.19,.48),local.choice(MOSS))
            for _ in range(3):
                bud = q+V((local.uniform(-.61,.61),local.uniform(-.61,.61),z+.15))
                beam(bud,bud+V((.33,0,local.uniform(.15,.58))),.122,local.choice((JADE,MINT,'7fd38c')))

    for p,rng in scatter(81, 650, (-26,26,-5,46), elevation, path=path, clearance=4.16, altitude=(0,.09)):
        p.z -= .16
        h = rng.uniform(.26,1.15)
        for j in range(6):
            a = j*2.4
            q = p+V((.15+cos(a)*.39,sin(a)*.37,h*rng.uniform(.58,1.34)))
            beam(p,q,.14,rng.choice(MOSS))
            beam(q,q+V((.31,0,.23)),.113,JADE if j else MINT)
        if rng.random()<.29:
            q = p+V((.35,0,h*1.49))
            beam(p,q,.053,INK)
            for j in range(5):
                a = j*2.4
                beam(q,q+V((cos(a)*.26,sin(a)*.26,.23)),.17,RED if j else GOLD)
    # The wind catches the two foil fins as an amber pod comes apart.
    for x,y,z in [(-3,14,6.4),(3,19,8.4),(7,22,5),(-11,12,3)]:
        for j in range(47):
            a = r(-1,1)
            with at((x+a*5,y+r(-2,2),z-sin(a*3)*1.26+r(-1,1)),(r(-1,1),a,r(-2,2)),r(.22,1.12)):
                box((0,0,0),(.11,.06,.084),LEMON)
                for s in (-1,1):
                    beam((0,0,0),(.16,.14*s,.074),.055,GOLD)
