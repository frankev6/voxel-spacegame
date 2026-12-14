"""The Many. One nervous system trades through every booth in a sunken exchange."""
from math import sin, cos, pi, atan2
from random import Random
from studio import at, box, beam, rod, hose, ring, brass, iron, nick, paint, up, trim
from pilots import stroke, oval
import merchant

VIEWS = [((.91,-4.72,.62),(0,-.33,1.49),20),
         ((8.2,-12.4,11.65),(.4,1.7,1.9),23)]
SUN=(-.5,-.46,.91)
SKY=('86465b','381f51','ffe7bf')
FOG=24
DESIGN={'walk':0.}
bone,root,wine,pearl,coal='eedcb4','8d1736','481530','fff3d1','241828'
gold,vein,juice,spark='cf7752','cb394b','+ff612c','+69fff3'


def receptor(x,y,z,r):
    u=DESIGN['walk']
    with at((x,y,z),(.6,-.64,0),r):
        oval((0,0,0),(1.21,.72,1.1),wine,n=16)
        oval((0,-.41,0),(1.13,.54,.672),spark,n=16)
        oval((u*.64-.124,-.89,-.14+u*u*.076),(.297,.18,.446),coal,n=14)
        oval((u*.64,-1.05,-.032),(.1,.08,.125),pearl,n=10)


def listener(detailed, look=0):
    # A muscular ascending double helix pulled apart by an asymmetrical porcelain blade.
    for i,s in enumerate((-1,1)):
        path=[(s*.38,.04,.12,.28),(-s*.18,-s*.15,.76,.19),
              (s*.197,.14,1.42,.167),(s*.365,-.062,1.803,.11),(.28,-.111,2.45,.14)]
        if not detailed:
            for a,b in zip(path,path[1:]):
                rod(a[:3],b[:3],a[3],root,7,b[3])
            continue
        stroke(path,wine,n=18)
        for k in range(6):
            f=k*.042-.113
            stroke([(x+f,y-r*.86,z,.022 if j else .064) for j,(x,y,z,r) in enumerate(path)],
                   (root,vein,gold)[k%3],n=8)
        for j in range(6):
            z=.49+j*.15
            stroke([(s*.2,.06,z,.038),(s*(.45-.024*j),-.22,z+.25,.088,.053),
                    (s*.19,-.38,z+.518,.032),(s*.04,-.415,z+.472,.003)],
                   bone,n=12,bands=[(2,gold)])
    if not detailed:
        for i in range(3):
            a=(-.49+.19*i,-.11,1.47+.13*i)
            b=(.48+.07*i,-.06,2.64+.2*i)
            rod(a,b,.183,bone if i!=1 else wine,7,.037)
            socket=-.35+.236*i
            rod((socket,-.104,1.71+i*.18),(socket+look,-.38,1.67+i*.18),.087,wine,6)
            rod((socket+look,-.38,1.67+i*.18),(socket+look,-.43,1.65+i*.18),.059,spark,6)
            rod((socket,-.12,1.5),(socket-.35,-.24,2.25+i*.19),.091,'ca937f',7,.001)
        return
    # Twist at the neck. The tendons stay rooted at the counter.
    u=DESIGN['walk']
    with at((0,0,1.64),(0,.085*u,.258*u)):
        with at((0,0,-1.64)):
            crown()
    tendons()


def crown():
    # Offset shields separate along their sutures to reveal the line of sensory pits.
    stroke([(-.571,-.23,1.31,.042),(-.281,-.021,1.78,.344,.309),
            (.273,-.04,2.321,.402,.31),(.682,.036,2.701,.216),(.91,.091,2.865,.012)],wine)
    for i in range(8):
        x=-.53+.147*i
        z=1.593+.145*i
        w=1-.018*(i-3)**2
        stroke([(x-.174,-.475,z-.323,.011),(x-.144,-.45,z-.11,.108*w,.075),
                (x+.054,-.317,z+.01,.147*w,.096),(x+.29,-.078,z+.06,.086*w),
                (x+.458,.133,z+.381,.009)],bone if i%3 else 'c8896b',
               n=16,bands=[(2.4,pearl),(3.45,gold)])
        stroke([(x-.27,-.3,z+.106,.016),(x-.47,-.23,z+.293,.143*w,.104),
                (x-.484,.013,z+.68,.083*w),(x-.297,.283,z+.869,.006)],bone,
               n=16,bands=[(1.2,pearl),(2.18,gold)])
        receptor(x-.239,-.455,z+.013,.069+.014*(i%3))
        for j in range(4):
            a=x-.27-j*.042
            b=z+.09
            stroke([(a,-.246,b,.021),(a-.238,-.241,b+.313,.024),
                    (a-.476,.022,b+.557+.03*j,.012),(a-.814,.35,b+.499+.066*j,.003)],vein,n=6)


def tendons():
    for s in (-1,1):
        for j in range(4):
            h=j*.146
            stroke([(.1,.1,1.81,.083),(.71*s,-.09,2.1+h,.056),
                    (s*(1.12+.079*j),-.25,1.782+h,.027),(s*(1.13+.113*j),-.57,1+h,.006)],
                   gold if j==0 else vein,n=9)
        # Long tendons work both sides of the counter at once.
        for j in range(3):
            x=(.52+.125*j)*s
            stroke([(s*.17,.048,1.103,.087),(.678*s,.017,1.55+j*.14,.047),
                    (s*(.893+.071*j),-.513,1.296,.033),(x,-.789,.847,.025),
                    (x-s*.091,-.855,.874,.002)],(root,vein,gold)[j],n=10)


def sample(scale,c):
    # The same live shape on the tray and inside the translucent cage.
    with at(scale=scale):
        for s in (-1,1):
            stroke([(0,0,0,.028),(.076*s,0,.141,.085,.044),
                    (.046*s,.035,.249,.056),(-s*.063,.012,.32,.002)],c,n=8,samples=2)
        for k in range(4):
            ring((0,0,.067+.067*k),up,.148-.011*k,.009,brass,12)
        rod((0,0,.064),(0,0,.228),.028,spark if c==root else juice,8)
        for s in (-1,1):
            rod((s*.16,0,0),(s*.106,0,.356),.014,nick,6)
        rod((0,0,0),(0,0,.06),.182,coal,20,.146)
        rod((0,0,.344),(0,0,.377),.122,brass,16)


def exchange(customer_x,customer_y):
    listener(True)
    for i in range(-8,9):
        t=i*.109
        x,y=1.634*sin(t),.721-1.633*cos(t)
        with at((x,y,0),(0,0,t)):
            box((0,0,.286),(.176,.442,.565),wine,.016)
            box((0,0,.506),(.169,.48,.169),gold,.011)
            box((0,0,.59),(.184,.51,.047),coal,.011)
            for j in range(3):
                box((0,-.228,.116+j*.103),(.156,.041,.068),brass if j==1 else root,.014)
                box((0,-.253,.116+j*.103),(.083,.029,.02),juice,.003)
            if i%2==0:
                with at((0,0,.623)):
                    sample(.74+abs(i)*.04,['328b87',root,'eb9747'][i%3])
    for s in (-1,1):
        for j in range(3):
            with at((s*(1.29+j*.213),-.31+j*.24,.024)):
                rod((0,0,0),(0,0,.78+j*.179),.139,coal,12,.227)
                with at((0,0,.78+j*.179)):
                    sample(1.41,('f69142',vein,'639486')[j])
    merchant.customer(customer_x,customer_y,step=DESIGN['walk'])


def build(variant=0):
    rng=Random(1913)
    rod((0,0,-1),(0,0,0),5.64,coal,96)
    for i in range(7):
        ring((0,0,.004),up,1.68+i*.466,.023 if i%3 else .039,(gold,root,wine)[i%3],80)
    for j in range(137):
        a=rng.uniform(0,6.28)
        r=rng.uniform(1.96,5.22)
        box((r*cos(a),r*sin(a),.002),(.034,rng.uniform(.06,.31),.01),gold if j%4 else juice,0,(0,0,a))
    for j in range(12):
        # Veins fan out to the galleries from the root under the counter.
        a=.24+j*2*pi/12
        if cos(a)>.57:
            continue
        for k in (-1,1):
            with at(rot=(0,0,a)):
                stroke([(0,-.06,.78,.075),(.12*k,-.7,.12,.091),(.23*k,-1.49,.082,.054),
                        (-.14*k,-2.43,.07,.046),(-.46*k,-4.44,.037,.031),(0,-5.62,.32,.016)],root if k==1 else gold,n=8)
    customer_x,customer_y=1.06*DESIGN['walk'],-2.035
    exchange(customer_x,customer_y)
    for tier in range(7):
        r,z=5.7+1.97*tier,.15+1.38*tier
        count=24+8*tier
        for j in range(count):
            a=2*pi*j/count
            w=2*pi*r/count
            with at((r*sin(a),-r*cos(a),0),(0,0,a+pi)):
                # Four open aisles cut all the way up to the lip.
                if j%(count//4)==0:
                    for k in range(8):
                        box((0,k*.249,z-.101+.173*k),(w+.082,.261,.26),'6b3e41',.008)
                        box((0,k*.249-.118,z+.023+.173*k),(w,.036,.023),brass)
                    continue
                box((0,.677,z-.351),(w*1.21,2.067,1.096),wine)
                box((0,.59,z+.269),(w*1.148,1.85,.21),['95635a','734959','996759'][j%3],.018)
                box((0,-.375,z+.352),(w*1.046,.11,.062),gold)
                box((0,-.34,z+.71),(w*.989,.36,.601),coal,.04)
                for k in (-1,0,1):
                    c=('b9464e','d48156','9b5263')[(j//5+tier)%3]
                    box((w*.307*k,-.53,z+.702),(.313,.056,.477),root)
                    box((w*.307*k,-.567,z+.743),(.152,.036,.039),c)
                    rod((k*.36,-.337,z+1),(k*.36,-.337,z+1.216),.117,gold,6,.056)
                    rod((k*.36,-.337,z+1.23),(k*.36,-.337,z+1.34),.074,c,6)
                # Each body turns on the same signal towards the shopper below.
                right=-customer_x*cos(a)-customer_y*sin(a)
                forward=r+.32-customer_x*sin(a)+customer_y*cos(a)
                with at((0,.32,z+.382),(.19,0,atan2(right,forward)),.657):
                    listener(False,-.112*DESIGN['walk']*cos(a))
                if j%4==2:
                    rod((0,.84,z),(0,.84,z+2.633),.116,brass,8,.073)
                    rod((0,.84,z+2.633),(0,.84,z+2.923),.153,juice,8,.04)
        ring((0,0,z+.248),up,r-.467,.036,root,96)
    for i in range(38):
        a=2*pi*i/38
        with at((19.5*sin(a),19.5*cos(a),0),(0,0,-a)):
            h=10.21+rng.random()*3.71
            box((0,.2,h/2),(3.28,2,h),'4a2a45')
            for j in range(4):
                h1=h+rng.uniform(-.3,2)
                box((j*.87-1.4,-.126,h1/2),(.68,1.2,h1),'8b5551')
            if i%2==1:
                for k in (-1,1):
                    stroke([(k*1.53,0,h-3,.263),(k*.59,-.011,h,.271),
                            (k*.86,-.46,h+3.73,.174),(k*1.684,-1.02,h+4.94,.021)],bone,
                           n=8,samples=3)
