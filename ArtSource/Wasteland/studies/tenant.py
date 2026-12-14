"""The Tenant, a colony growing through a walking ruin. Walk the client past the sensory cluster."""
from math import sin, cos, pi
from random import Random
import numpy as np
from studio import at, mesh, box, beam, V, rod, ring, cable, brass, steel, trim, light
import merchant as m
import strata, kits

DESIGN={'walk':0.0}
VIEWS=[((-.921,-4.23,.361),(.021,.127,1.638),19.5),
       ((-19.45,-28.89,3.31),(.17,-1.063,3.677),23)]
SKY=('ff995e','302e59','ffddb1')
SUN=(-.814,-.621,.362)
FOG=64
COPPER,STONE,SAND='99603c','577480','ce9863'
NIGHT,BLUE='0f1425','1c394b'
SKIN,RAW,VEIN='33122c','9f2e45','56203f'
GLOW,HOT,PEARL='+43ffdd','+ff702b','+ffdf91'


def surface(g,c):
    length,n,_=g.shape
    faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(length-1) for j in range(n)]
    mesh(g.reshape(-1,3),faces,c)


def pearl(p,r,c,n=18):
    a,b=np.mgrid[-pi/2:pi/2:13j,:n]
    b*=2*pi/n
    surface(np.stack((np.cos(a)*np.cos(b),np.cos(a)*np.sin(b),np.sin(a)),axis=2)*r+p,c)


def root(path,c=SKIN,flat=1,n=10,steps=5):
    p=np.array([path[0],*path,path[-1]])
    a,b,d,e=(p[i:i+len(path)-1,None,:] for i in range(4))
    t=np.arange(steps)[None,:,None]/steps
    arc=b+.5*t*(d-a+t*(2*a-5*b+4*d-e+t*(-a+3*b-3*d+e)))
    vals=np.vstack((arc.reshape(-1,4),p[-1]))
    axis=np.gradient(vals[:,:3],axis=0)
    axis/=np.maximum(.00001,np.linalg.norm(axis,axis=1,keepdims=True))
    normal=np.cross(axis,(.03,1,.05))
    normal/=np.maximum(.00001,np.linalg.norm(normal,axis=1,keepdims=True))
    tangent=np.cross(axis,normal)
    angle=np.arange(n)[None,:,None]*2*pi/n
    ribs=normal[:,None,:]*np.cos(angle)+tangent[:,None,:]*np.sin(angle)*flat
    surface(vals[:,None,:3]+ribs*np.maximum(.0001,vals[:,None,3:]),c)


def aperture(x,y,z,length):
    # Soft vertical cavities open in succession, following the client.
    # The bright core swings inside a fixed, dark recess.
    w=DESIGN['walk']
    align=np.exp(-((x+.091-.942*w)/.406)**2)
    tone=f'+ff{int(91+135*align):02x}{int(27+156*align):02x}'
    with at((x,y,z),(.452,.278*x,.086*x)):
        for sign in (-1,1):
            for j in range(3):
                a=sign*(.091+.028*j)
                root([(sign*.015,.196,.681*length,.081),(a,.073,.332*length,.079),
                      (a*1.332,-.037,-.104*length,.072),(a*.816,-.036,-.386*length,.051),
                      (0,.128,-.674*length,.017)],('aa3647','6b1838','3a1233')[j])
        pearl((0,-.031,0),(.129,.117,.567*length),NIGHT)
        for sign in (-1,1):
            a=sign*(.042+.037*align)
            root([(0,-.104,.492*length,.003),(a,-.137,.218*length,.017),
                  (a,-.169,-.17*length,.023),(0,-.128,-.456*length,.004)],
                 tone)
        tx=.052*w-.019*x
        h=-.226+.119*align
        root([(tx,-.183,(h+.172)*length,.003),(tx,-.209,h*length,.019+.041*align),
              (tx,-.186,(h-.193)*length,.002)],tone)
        for j in range(8):
            t=(j-4)*.086
            dx=.155+.021*cos(t*7)
            pearl((dx,-.107,t*length),(.019,.017,.016),HOT if j%3==0 else COPPER,8)


def tenant():
    # A blind vault hangs through the span. Ribs peel apart near the floor.
    pearl((.12,.238,3.167),(1.482,1.083,1.391),SKIN,26)
    for j in range(-4,5):
        x=.297*j
        h=1.31-.099*abs(j)+.102*sin(j)
        z=2.051+.123*abs(j)+.093*sin(j+.41)
        y=-1.006+.231*abs(x)
        root([(x*1.711,.461,4.283,.268),(x*1.213,-.557,3.27,.266),
              (x,y+.387,z,.301),(x*.927,y+.022,z-h*.524,.139),
              (x*.796,y+.006,z-h*.774,.033)],'6f1939')
        aperture(x,y,z,h)
        for side in (-1,1):
            root([(x*1.569,.149,4.416,.129),(x*1.304,-.779,3.287,.146),
                  (x+.116*side,y+.106,z+h*.289,.079),
                  (x+.117*side,y-.065,z-h*.279,.023)],RAW)
    for s in (-1,1):
        for j in range(10):
            x=1.41+j*.171
            root([(s*.381,.514,2.61+.112*j,.247),(s*1.291,-.23,3.128+.046*j,.176),
                  (s*x,-.617,2.531+.159*j,.153),
                  (s*2.133,-.667,.843+.039*j,.057)],
                 ('621832',RAW,SKIN)[j%3])
        for j in range(5):
            x=s*(1.306+.161*j)
            root([(x,-.281,3.81,.091),(s*1.593,-.73,3.167,.079),
                  (x,-.904,2.618,.051),(s*.878,-1.287,1.56,.032),
                  (s*.51,-1.343,1.121+.117*j,.008)],'b93342')
    for j in range(11):
        x=(j-5)*.063
        root([(x,-.289,1.997,.064),(x+.173,-.556,1.373,.048),
              (x+.121,-.938,1.028+.109*sin(j),.022),
              (x-.092,-1.189,.916+.102*sin(j),.006)],RAW)
        pearl((x-.092,-1.189,.916+.102*sin(j)),(.015,.015,.033),PEARL,8)


def market():
    box((0,.047,.351),(4.615,1.379,.701),BLUE,.096)
    m.fascia((0,-.633,.731),4.827,COPPER,HOT)
    m.seller((.066,-.954,.022),1.747,brass,0)
    for j in range(-6,7):
        x=j*.55
        h=2.331+.234*sin(j*4)
        box((x,2.629,h*.5),(.535,.469,h),NIGHT,.047)
        for i in range(4):
            box((x,2.372,.791+.271*i),(.414,.047,.063),brass)
        if j%2==0:
            box((x,2.322,1.376),(.044,.039,1.176),HOT)
        root([(x,2.414,3.71,.183),(x+.286,1.756,2.179,.178),(x-.033,1.76,1.164,.126)],SKIN)
    for s in (-1,1):
        with at((s*2.33,-.163,.023),(0,0,-s*.534)):
            box((0,0,1.096),(1.127,1.05,2.192),NIGHT,.053)
            for i in range(4):
                z=.091+i*.532
                m.fascia((0,-.534,z),1.176,brass,HOT)
                if (i+s)%3:
                    m.packs((-.386,-.611,z+.098),4,COPPER,trim)
                else:
                    for j in range(5):
                        m.bottle((-.411+.215*j,-.686,z+.097),.391,brass if j%2 else '5c98a3')
            for t in (-.579,.579):
                box((t,-.591,1.248),(.093,.099,2.376),COPPER,.012)
            m.canopy((0,-.511,2.23),1.476,.837,'853338',COPPER)
        for j in range(4):
            x=s*(.96+j*.213)
            m.radiator((x,-.769,.074),brass,.208)
            m.bottle((x,-.774,.317),.381,trim if j%2 else COPPER)
        m.packs((s*1.512-.276,-1.142,.008),3,trim,brass)
        m.wire((s*2.49,-1.729,2.315),(s*1.377,-.289,2.949),.579,HOT)
        for j in range(6):
            x=(1.491+j*.185)*s
            root([(x,-.145,2.903,.087),(x,-.666,1.922,.102),
                  (x+.232*s,-.882,.798,.069),(x,-1.037,.702,.009)],SKIN)
            root([(x,-.149,2.917,.031),(x,-.778,1.922,.024),
                  (x+.232*s,-.961,.798,.021),(x,-1.067,.702,.009)],RAW)
        for i in range(6):
            x=s*(.612+i*.133)
            cable((x,-.689,.764),(x+s*.416,-1.157,.201),.096,.011,COPPER)
        root([(s*1.726,-.212,2.197,.094),(s*1.314,-.718,1.386,.081),(s*1.056,-.899,.813,.106),
              (s*.697,-1.126,.702,.054),(s*.337,-1.229,.393,.026)],RAW)
        for j in range(7):
            x=s*(.774+.133*j)
            y=-1.09+.016*j
            box((x,y,.066),(.111,.121,.084),brass,.007)
        beam((s*1.981,-1.351,.483),(s*2.076,-.618,.546),.046,brass)
        with at((s*1.981,-1.351,.382),(0,.188*s,.176*s)):
            box((0,0,0),(.414,.091,.516),NIGHT,.026)
            box((0,-.057,0),(.361,.032,.451),COPPER,.012)
            for j in range(4):
                box((.104-.067*j,-.076,.025),(.023,.022,.292-.039*j),PEARL)

        m.tasklamp((s*.707,-.728,.529),.44,HOT)
    with at((-.296,-1.966,0),scale=.882):
        m.customer(1.363*DESIGN['walk'],0,0,step=DESIGN['walk'])


def arcade():
    box((0,.3,-.354),(12.8,10.2,.694),BLUE,.081)
    for i in range(-8,9):
        x=.659*i
        box((x,.3,-.038),(.653,10.2,.075),steel,.005)
    for k in range(5):
        y=-3.927+k*2.087
        for s in (-1,1):
            x=3.61*s
            box((x,y,2.044),(.66,.754,4.108),STONE,.076)
            for u in (-1,1):
                box((x+.292*u,y-.419,2.023),(.13,.187,4.134),COPPER,.021)
            for z in (.134,.578,3.048,3.816):
                box((x,y,z),(1.105,1.189,.201),brass,.024)
            beam((x,y,2.332),(s*1.557,y,4.018),.406,SAND,.559,.033)
            beam((x,y,2.641),(s*2.083,y,4.024),.228,COPPER)
            root([(x,y+.27,.216,.121),(x-s*.269,y-.475,1.476,.23),
                  (x-s*.562,y,2.573,.149),(s*2.329,y-.377,3.702,.106)],SKIN)
        box((0,y,4.111),(9.864,.75,.356),BLUE,.047)
    for s in (-1,1):
        for i in range(4):
            y=-3.168+i*2.134
            box((4.781*s,y,1.824),(1.016,1.97,3.829),STONE,.037)
            for j in range(3):
                box((s*4.251,y-.58+.451*j,1.994),(.064,.227,2.114),NIGHT)
        for j in range(3):
            x=s*(.911+j*.771)
            box((x,.326,4.062),(.419,10.416,.349),COPPER,.023)
    box((0,.346,4.514),(13.305,10.485,.773),STONE,.132)


def outside(*, staged=True):
    if staged:
        rng=Random(487)
        box((0,0,-4.82),(160,160,.386),'ad825d')
        for j in range(187):
            a,b=rng.uniform(-16,16),rng.uniform(-19,-4)
            if abs(a)>3:
                r=rng.uniform(.046,.469)
                box((a,b,-4.602),(r,.71*r,.628*r),'9b6745',.013,(0,0,b))
        strata.butte(21,-4,-4.722,10,9.537)
        strata.butte(27,-8,-4.722,8,14.289)
        for i in range(10):
            strata.butte(rng.choice((-1,1))*rng.uniform(18,47),rng.uniform(10,42),-5,rng.uniform(5,17),rng.uniform(7,23))
    for s in (-1,1):
        for j in range(3):
            y=-3.952+j*3.977
            a=(s*5.993,y,1.89)
            b=(s*(8.611+.661*sin(y)),y-.977,1.991+j*.418)
            c=(s*(9.313+.915*cos(j)),y-1.484,-2.311)
            d=(s*(10.114+.039*j),y-2.711,-4.366)
            for start,end in zip((a,b,c),(b,c,d)):
                beam(start,end,1.162,BLUE,.978,.118)
                for u in (-.391,.391):
                    beam(V(start)+V((u,-.553,0)),V(end)+V((u,-.553,0)),.237,COPPER)
                box(start,(1.334,1.232,1.376),SAND,.132)
            box(d,(2.243,2.307,.594),STONE,.114)
            root([(*a,.691),(*b,.573),(c[0]-.66*s,c[1]-.379,c[2],.343),(*d,.079)],SKIN)
    # Broken reliquary inside a pair of towering counter-rotated vaults.
    pearl((-.41,.39,6.626),(5.714,4.721,3.737),SKIN,32)
    pearl((1.413,1.241,9.018),(3.269,3.382,3.111),VEIN,32)
    for j in range(39):
        a=2*pi*j/39
        x,y=cos(a),sin(a)
        height=4.41 if y<-.831 else 2.844
        root([(7.44*x,5.184*y,height,.146),(5.932*x,4.839*y,5.144,.519),
              (4.403*x+.736,3.917*y+.394,8.662,.527),
              (3.606*x+.986,2.887*y+1.191,11.146,.349),
              (1.473*x+1.848,1.325*y+.772,12.323,.091)],
             (SKIN,VEIN,'77273e','51132b')[j%4])
    for s in (-1,1):
        for j in range(5):
            y=-4.027+j*2.014
            h=10.78+1.061*j+.55*s
            a=(6.19*s,y,4.391)
            b=(6.687*s,y,7.242+j*.407)
            c=((4.679-.23*j)*s,y+.137,h-.948)
            d=((1.931-.316*j)*s,y+.413,h)
            for k,(p,q) in enumerate(zip((a,b,c),(b,c,d))):
                beam(p,q,1.041,BLUE,.687,.069)
                for u in (-.281,.281):
                    beam(V(p)+V((u,-.359,0)),V(q)+V((u,-.359,0)),.148,SAND,.185,.027)
                box(p,(1.161,1.193,.73),STONE,.062)
                for z in (-.31,.31):
                    box(V(p)+V((0,0,z)),(1.247,1.238,.113),brass)
            for i in range(3):
                x=c[0]+s*(.214*i-.166)
                z=c[2]+(.793+.48*j)*(.691+i*.167)
                beam(c,(x,y,z),.236,SAND)
                box((x,y,z),(.221,.29,.411),COPPER)
            if j%2:
                cable(c,(0,y,8.771),1.408,.104,SKIN)
            if j<4:
                for z in (.216,.647):
                    beam((s*6.486,y,4.689+z),(s*6.486,y+2.014,4.686+z),.304,COPPER)
        for i in range(12):
            x=s*(3.18+.302*i)
            z=4.14+.691*sin(i)
            root([(x*.829,-3.516,6.181,.366),(x,-4.968,z+.719,.354),
                  (x+.251,-5.289,z-.118,.227),(x-.016,-4.917,z-1.916,.056)],
                 RAW if i%4==0 else SKIN)
        for j in range(5):
            x=s*(2.23+.896*j)
            m.fascia((x,-4.991,-.12),.883,COPPER,HOT)
            m.fascia((x,-4.962,4.416),.883,COPPER,HOT)
    for s in (-1,1):
        for j in range(3):
            y=-3.952+j*3.977
            x=s*(8.611+.661*sin(y))
            z=1.991+j*.418
            for i in range(4):
                box((x,y-1.639,z+.382-i*.264),(.914,.144,.119),COPPER,.017)
                box((x,y-1.721,z+.382-i*.264),(.652,.071,.048),HOT if i==2 else BLUE)
            cable((s*6.054,y-.671,2.371),(x,y-1.291,z+.371),1.661,.093,SKIN)
            for i in range(5):
                t=i*.13+.176
                a=V((x,y-.977,z))
                b=V((s*(9.313+.915*cos(j)),y-1.484,-2.311))
                beam(a.lerp(b,t),a.lerp(b,t+.043),1.238,SAND if i%2 else COPPER,1.072)
        for j in range(4):
            x=s*(.491+j*.537)
            h=6.237+.913*j
            beam((x,-4.769,4.671),(x*1.632,-4.424,h),.179,brass)
            beam((x*1.632,-4.424,h),(x*1.276,-3.307,h+.887),.162,STONE)
            beam((x,-4.963,4.81),(x*1.632,-4.561,h),.077,HOT)
    for j in range(23):
        y=-4.76-.487*j
        z=-.415*.487*j
        box((0,y,z),(4.26,.431,.068),BLUE,.016,(.399,0,0))
        for s in (-1,1):
            box((s*1.934,y,z+.061),(.221,.197,.091),HOT if j%3==0 else COPPER,.016)
    for s in (-1,1):
        for i in range(6):
            x=s*(.301+i*.198)
            root([(x*1.901,-3.871,8.232,.131),(x*.747,-4.994,6.288,.081),
                  (x*1.821,-5.072,4.792,.034)],RAW)
        for i in range(7):
            y=-4.315+i*1.444
            box((s*6.416,y,-.286),(.164,1.317,.461),COPPER,.023)
            for j in range(5):
                box((s*6.501,y-.466+.232*j,-.269),(.074,.126,.286),NIGHT,.017)
        for j in range(3):
            x=s*(2.37+.479*j)
            root([(x,-1.268,-.384,.191),(x*.716,-3.14,-1.793,.129),
                  (x*.479,-1.371,-2.672,.079),(x*.291,.699,-1.681,.031)],SKIN)
    if staged:
        with at((-.39,-12.186,-3.021),(-.394,0,pi),.279):
            kits.keel(2,far=True)
    beam((0,-4.727,-.186),(0,-15.672,-4.821),4.364,steel,.319)
    for s in (-1,1):
        beam((s*2.203,-4.691,0),(s*2.203,-15.69,-4.62),.217,brass)


def build(variant=0):
    arcade()
    outside()
    tenant()
    market()
