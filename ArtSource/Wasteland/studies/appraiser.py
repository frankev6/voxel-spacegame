"""The Appraiser. Spaced mantle bones and shelves of falling stock. tools/pv appraiser --views 1 2"""
from math import sin, cos, pi
from random import Random
from studio import at, beam, box, rod, ring, hose, iron, brass, paint, steel, up, trim, wheel
from pilots import stroke, oval
from mechanics import shell
import merchant
import kits

DESIGN={'walk':0.0}
VIEWS=[((-.609,-5.326,.397),(0,0,2.116),19.1),
       ((2.32,-8.51,5.18),(.3,.2,.97),17.8)]
SKY=('4378a2','12123d','fcd290')
SUN=(-.56,-.8,.74)
FOG=21
ink,blue,indigo,silk='171333','275c92','36305d','a4d5e3'
bronze,ivory,maroon='d68544','ffe1a2','632552'
aqua,heat,white='+4dffff','+ff7c28','+ffefb9'


def measure():
    # This whole sensory organ hangs over the edge of the sale dais.
    # Its inner lip is punctured by two rows of independently focused lenses.
    sway=DESIGN['walk']
    for s in (-1,1):
        for i in range(5):
            pts=[(0,.1,.091*i,.143,.22),(.58*s,-.012,.112*i,.172,.19),
                 (1.116*s,-.082,.23+.137*i,.186,.246),(1.562*s,-.001,.712+.158*i,.122,.213),
                 ((1.831-.071*i)*s,.149,1.492+.053*i,.025,.03),
                 ((1.755-.104*i)*s,.229,1.691+.109*i,.003,.004)]
            stroke(pts,(bronze,blue,indigo,ink,silk)[i],across=(0,0,1),n=20,samples=6,
                   bands=[(3.4,ivory if i%2==0 else blue),(4.2,bronze)])
        for j in range(14):
            u=(j+.46)/14
            p=(1.746*sin(u*1.225)*s,-.199-.115*sin(u*pi),.22+u**2.5*.962+.086*sin(u*11))
            h=.76+.25*cos(1.391*j)*s
            with at(p,(.45,-s*u**1.4*.9,.085*s),1-.359*u):
                # Socket, pearlescent lid and a travelling dark pupil.
                oval((0,0,0),(.125,.097,.246*h),ink,n=16)
                oval((0,-.052,0),(.108,.081,.191*h),bronze,n=16)
                oval((0,-.094,0),(.089,.058,.16*h),'+f2ab45' if j%4==0 else aqua,n=14)
                q=.055*sway-s*u*.016
                oval((q,-.145,-.037),(.034,.031,.102*h),ink,n=12)
                oval((q+.009,-.175,-.021),(.01,.009,.018),white,n=8)
                rod((0,.031,.205),(0,-.016,.41+.388*sin(u*pi)+.24*h),.043,bronze,8,.004)
                rod((0,-.02,-.14),(0,.03,-.206-.13*sin(u*pi)),.022,ivory,8,.002)
        for i in range(7):
            x=s*(.113+i*.179)
            h=.86+.045*i+.34*cos(.79*i+.65*s)
            stroke([(x,-.14,.182+x*x*.114,.053),(x*1.06,-.267,.023+x*x*.123,.079),
                    (x*.933,-.303,-.18+x*x*.142,.059),
                    (x*.621,-.369,-h*.65+x*x*.231,.007)],ink, n=12,
                    bands=[(1.4,indigo),(2.13,blue),(2.7,ivory)])
        # Floating wafer-thin maxillae flare down over empty space.
        for i in range(9):
            k=i/8
            with at((s*(.19+.99*k),.05,.04+.238*k*k),(0,-.42*s,0)):
                stroke([(0,.06,.056,.082),(.068*s,.07,-.24,.084,.048),
                        (-.051*s,.117,-.412-.221*k,.057,.023),
                        (-.18*s,-.039,-.513-.451*k,.003)],blue if i%2 else ink,
                       n=10,samples=3,bands=[(1.37,silk),(2.42,bronze)])
    for j in range(5):
        with at((.018*sin(j*1.06),.05,.78+.136*j),(0,.78,.1*j)):
            box((0,0,0),(.092,.091,.092),heat if j==0 else ivory,.015)


def anatomy():
    with at((-.074,-.139,3.107),(.127,.227,-.185)):
        measure()
    for j in range(9):
        with at((.14*sin(j*.734),.454,.832+j*.215),(.22,0,.74*j)):
            stroke([(-.04,0,0,.03),(.427,-.129,.084,.106),(.821,-.076,.36,.057),
                    (1.26,.123,.89,.002)],blue,across=(0,0,1),n=14,
                   bands=[(.94,indigo),(1.43,bronze),(2.11,silk)])
    # No joints across the column. Pale unsupported slivers frame the force in the gaps.
    for i in range(7):
        t=i/6
        x,y,z=.34*sin(4.93*t),.276+.221*cos(4.93*t),.759+2.002*t
        h=.124+.066*t**2
        with at((x,y,z),(.04*cos(i),.22*sin(i+1),.66*i)):
            oval((0,0,0),(.148+.057*t,.106,h),ink,n=20)
            for s in (-1,1):
                stroke([(0,-.11,.01,.021),(s*.152,-.06,-.07,.046),
                        (.19*s,.072,.029,.038),(.12*s,.28,.19,.004)],bronze,n=14,bands=[(1.37,ivory)])
        if i<6:
            oval((.34*sin((t+.086)*4.93),y,z+.171),(.023,.023,.032),aqua,n=10)
    # Each orbiting digit is a different size. A gap separates it from the torso.
    for s in (-1,1):
        for i in range(3):
            p=(-2.29,0,1.91) if s<0 else (1.38,-.451,1.1)
            f=i*.105
            with at(p,(.19,.11*s,.02),1 if s==1 else 1.24):
                stroke([(s*.31,.433,.594+f,.013),(.373*s,.197,.221+f,.067,.107),
                        (s*.452,-.149,-.126+f,.073,.115),(.224*s,-.374,-.295+f,.047,.061),
                        (-.116*s,-.279,-.129+f,.003)],indigo,n=16,
                       bands=[(.56,bronze),(.79,ink),(2.1,silk),(3.1,ivory)])
        for i in range(5):
            x=(.838+.56*i)*s
            z=2.48-.08*i+sin(.97*i)*.251
            with at((x,.25+.13*i,z),(.42,.64*s,.52),1-.083*i):
                shell((0,0,0),(.51,.24,.31),blue)
                shell((0,0,.109),(.54,.244,.102),ivory)
                box((0,-.126,.02),(.162,.044,.052),aqua)
        for i in range(3):
            ring((1.381*s,-.355,1.426),(.2*s,0,1),.261+.085*i,.007,aqua if i==1 else bronze,40)
    with at((1.38,-.391,1.464),(.46,0,.58),.45):
        kits.block(1,1)


def balance():
    # Personal effects are weighed here, whole machines in the higher field.
    for j in range(3):
        w=1.84-.203*j
        shell((0,-.602,.144+j*.165),(w,.65,.14),[ink,blue,ivory][j])
        for i in range(-4,5):
            box((i*.129,-.946,.145+j*.165),(.079,.016,.052),aqua if i==j else bronze,.004)
    for s in (-1,1):
        for j in range(3):
            x=s*(.796+.274*j)
            z=.559+.076*j
            rod((x,-.51,0),(x,-.51,z),.134,blue,10,.084)
            rod((x,-.51,z),(x,-.51,z+.076),.132,bronze,14,.171)
            rod((x,-.51,z+.076),(x,-.51,z+.101),.131,aqua,12)
            with at((x,-.51,z+.246),(.35,.2*s,.45*j),.174):
                kits.block(0,1,brass if j==2 else trim,True)
    for j in range(7):
        x=(j-3)*.146
        rod((x,-.642,.536),(x,-.642,.621+.042*cos(j)),.032,brass,8)
        rod((x,-.642,.622+.042*cos(j)),(x,-.642,.704+.042*cos(j)),.019,heat,8)
    for n in range(4):
        ring((0,0,.012),up,1.29+n*.119,.018,ink if n%2 else bronze,64)
    merchant.customer(DESIGN['walk']*1.04,-1.98,step=DESIGN['walk'])


def excavation():
    # An excavated geode. The ramp is the only remaining connection with the rim.
    rng=Random(33)
    rod((0,0,-.521),(0,0,0),3.93,ink,64,3.391)
    rod((0,0,-.13),(0,0,-.006),3.5,indigo,64,3.46)
    for j in range(8):
        ring((0,0,.006),up,2.026+.177*j,.026 if j%4 else .012,blue if j%3 else silk,80)
    for i in range(8):
        with at(rot=(0,0,i*pi/4)):
            for k in range(6):
                box((0,2.08+k*.198,.012),(.071,.138,.021),bronze if k%3 else aqua)
    for t in range(34):
        y=-2.901-.488*t
        z=max(0,(t-4)*.141)
        box((0,y,z-.109),(2.23,.574,.203),indigo,.033,(-.281 if t>4 else 0,0,0))
        for s in (-1,1):
            box((s*1.081,y,z+.01),(.136,.526,.132),bronze if t%3 else silk,.007)
            box((s*1.081,y,z+.09),(.064,.119,.027),aqua)
    for i in range(110):
        a=i*2*pi/110
        if abs(a-pi)<.134 or (abs(a-pi)<.83 and i%3==0):
            continue
        r=12.42+rng.uniform(-.48,.48)
        with at((sin(a)*r,cos(a)*r,0),(0,0,-a)):
            for v in range(13):
                angle=(v-7)*.156
                depth=10.7*(1-cos(angle))
                z=10.7*sin(angle)
                # leave the rim open
                if abs(a-pi)<1.1 and v>7:
                    continue
                if v>10 and i%7>1:
                    continue
                box((0,-depth,z),(.876,1.25+rng.uniform(-.46,.46),1.771),
                    rng.choice(['14233d','1e3752','194060','254564']),.028,(angle,0,0))
                for ix in range(3):
                    box((ix*.277-.284,-depth-rng.uniform(.58,1.11),z+rng.uniform(-.6,.63)),(.283,.43,.241+rng.uniform(.15,.95)),
                        rng.choice((ink,indigo,'194060','1e3752')),.012,(angle,0,0))
                if rng.random()<.143:
                    box((0,-depth-.838,z),(.466,.139,.053),aqua,0,(angle,0,0))
    rod((0,0,-13),(0,0,-11.1),15,ink,64)
    # The inspection lane is kept clear of the permanent collection.
    for i in range(698):
        a=rng.random()*2*pi
        r=rng.uniform(5.2,10.58)
        x,y,z=sin(a)*r,cos(a)*r,rng.uniform(-7,8.47)
        if y<0 and -5.34<x<7.14 and z>-.88:
            continue
        w=rng.uniform(.068,.56)
        with at((x,y,z),(a*.4,-a,.32*z),w):
            if i%5==0:
                kits.block(i%2,2,paint if i%4 else brass,True)
            elif i%23==1:
                wheel(detail=False)
            else:
                box((0,0,0),(.96,.49,.83),rng.choice((blue,bronze,iron,silk,steel,indigo)),.056)
                box((0,0,.42),(.59,.29,.091),ivory if i%3 else aqua)
            for j in range(3):
                box((rng.uniform(-1,1),.15,j*.434+.64),(.065,.064,.093),aqua if i%4 else bronze)
    for i in range(8):
        with at((0,1.847,-1.96),(.257,-.19,0)):
            ring((0,0,i*.063),up,7.1+.08*i,.009,aqua if i%4==0 else bronze,148)
    # Processions of graded stock spiral up to the lip.
    for i in range(750):
        a=i*.051
        x,y=cos(a)*(6.3+1.75*sin(a*.51)),sin(a)*(6.3+1.75*sin(a*.51))
        z=i*.02-6.45
        if y<0 and -4<x<7.14 and z>-.83: continue
        k=rng.uniform(.089,.256)
        with at((x,y,z),(.37,a*.57,a),k):
            box((0,0,0),(.93,1,.76),steel if i%3 else indigo,.068)
            box((0,0,.327),(.85,1.04,.17),brass)
            box((.472,0,.15),(.03,.47,.118),aqua)
    for i in range(5):
        with at((.08,0,-2.046),(.09,-.178+.021*i,0)):
            ring((0,0,i*.103),up,5.72+.242*i,.033,aqua if i==2 else bronze,128)


def build(variant=0):
    excavation()
    anatomy()
    balance()
    with at((-2.331,-.229,1.016),(.387,.04,-.977),.341):
        kits.keel(2,True)
        for s in (-1,1):
            for y in (-1.75,1.75):
                with at((1.406*s,y,.72)):
                    wheel(s,False)
