"""The Last Crossing. A whole block of miners' homes on one travelling gantry."""
from __main__ import *
import random as _random

mode = 'sundown'
R = _random.Random(829)
clay, sea, milk, ochre, petrol = 'd5552e', '3896a1', 'ffeab0', 'eba631', '254157'
sprig, jade, red = 'a6b44d', '407769', 'cb3b20'
wall = ('9b6745','ad825d','574843')


def rail(a,b,h=.87):
    p,q = V(a),V(b)
    n = max(1,round((q-p).length/1.41))
    for i in range(n+1):
        k = p.lerp(q,i/n)
        box(k+up*h*.5,(.066,.066,h),steel)
        box(k+up*.115,(.112,.11,.23),rust)
    for z,w,c in [(h,.075,ochre),(.44*h,.041,iron)]:
        beam(p+up*z,q+up*z,w,c)


def tower(x,y,z=0):
    with at((x,y,z)):
        for k in range(7):
            for i in [-1,1]:
                for j in [-1,1]:
                    box((i*.4,j*.43,k*2+1),(.14,.16,2),steel)
                beam((-.4,i*.43,k*2),(.4,i*.43,k*2+2),.087,iron)
                beam((.4,i*.43,k*2),(-.4,i*.43,k*2+2),.087,trim)
                beam((i*.4,-.43,k*2),(i*.4,.43,k*2+2),.092,trim)
            box((0,0,k*2),(1.18,1.26,.18),iron)
            if k in (0,1,6):
                box((0,0,k*2+1),(1,1.05,1.75),paint,.046)
                box((0,0,k*2+.45),(1.03,1.08,.23),accent)
        for i in [-1,1]:
            box((0,i*.55,14),(1.87,.81,.73),iron,.045)
            box((0,i*.55,14.13),(1.94,.47,.34),paint,.042)
            box((0,i*.57,14.73),(.28,.29,.26),tail)
            rod((i*.63,-1,14.48),(i*.63,1,14.48),.21,nick)
        for i in range(29):
            box((0,-.523,i*.46+.3),(.5,.06,.055),brass)
        for i in [-1,1]:
            box((i*.23,-.52,6.85),(.038,.043,13.6),ochre)


def garden(x,y,z):
    box((x,y,z+.19),(.93,.51,.38),petrol,.02)
    box((x,y,z+.35),(.98,.58,.08),rust)
    box((x,y,z+.395),(.88,.5,.05),soot)
    for _ in range(25):
        u,v=R.uniform(-.42,.42),R.uniform(-.2,.2)
        beam((x+u,y+v,z+.38),(x+1.4*u,y+1.8*v,z+R.uniform(.62,1.15)),
             R.uniform(.059,.162),R.choice([sprig,jade,sea]),.051)
    for _ in range(5):
        box((x+R.uniform(-.44,.44),y+R.uniform(-.2,.2),z+R.uniform(.65,.83)),(.11,.09,.1),red)


def window(x,y,z,w,h,on):
    with at((x,y,z)):
        box((0,.018,0),(w+.22,.16,h+.26),iron,.013)
        for i in range(3):
            u = (i-1)*w/3
            box((u,-.073,0),(w/3-.044,.06,h),spark if on and i!=2 else glass)
            if i==2 or not on:
                box((u,-.11,.08),(w/3-.04,.02,h-.26),petrol)
            for j in range(R.randrange(1,4)):
                box((u,-.135,h/2-.076-j*.092),(w/3-.01,.09,.07),rust)
        box((0,-.133,.19),(w,.046,.048),iron)
        for i in [-1,1]:
            box((0,-.125,i*(h/2+.065)),(w+.34,.285,.104),milk if i<0 else trim,.012)


def home(x,y,z,c,n,sign=1):
    # 5 × 4 m trailers stand on half-metre floor beams. Front y is negative.
    with at((x,y,z),(0,0,0 if sign==1 else pi)):
        for floor in range(n):
            with at((0,0,floor*3)):
                box((0,0,1.5),(4.82,3.72,2.86),c,.038)
                for i in [-1,1]:
                    for j in [-1,1]:
                        box((i*2.36,j*1.86,1.5),(.17,.19,2.94),iron)
                        box((i*2.36,j*1.86,.42),(.22,.22,.17),accent)
                    box((0,i*1.87,.25),(4.8,.08,.48),steel)
                    box((0,i*1.9,2.55),(4.8,.09,.19),milk)
                    for k in range(12):
                        box((i*2.415,(k-5.5)*.302,1.46),(.055,.053,2.68),steel if k%4==0 else c)
                    with at((i*2.4,0,1.5),(0,0,i*pi/2)):
                        window(0,0,.17,1.45,.87,R.random()>.61)
                box((0,0,2.945),(5.12,4.05,.167),iron,.018)
                box((0,0,3.04),(5,4,.055),nick)
                for i in (-1,1):
                    for k in range(5):
                        box(((k-2)*.84,i*1.87,1.44),(.036,.053,2.72),iron)
                window(.85,-1.915,1.56,1.89,1.24,R.random()>.39)
                with at((0,0,0),(0,0,pi)):
                    window(-.82,-1.92,1.55,1.58,1.13,R.random()>.49)
                    for a in range(6):
                        box((1.35,-1.94,1.02+a*.155),(.92,.15,.093),petrol)
                    box((.09,-1.93,.62),(1.38,.087,.103),ochre)
                    if floor:
                        box((0,-2.39,.018),(4.8,1.025,.16),iron)
                        rail((-2.31,-2.85,.03),(2.31,-2.85,.03))
                        garden(.48,-2.32,.11)
                box((-1.49,-1.96,1.18),(1.26,.16,2.36),iron)
                box((-1.49,-2.06,1.12),(1.08,.067,2.14),trim if c==clay else paint,.018)
                box((-1.49,-2.11,1.68),(.74,.048,.58),glass)
                box((-1.1,-2.133,.98),(.048,.067,.47),nick)
                box((-1.56,-2.08,2.42),(.61,.15,.09),light)
                box((-1.44,-2.18,.083),(1.44,.72,.17),steel)
                for a in range(9):
                    box((-.52+a*.318,-2.325,2.45),(.317,1.11,.065),milk if a%3==1 else c,.0,(.23,0,0))
                    box((-.52+a*.318,-2.85,2.24),(.317,.045,.23),milk if a%3==1 else c)
                if floor:
                    box((0,-2.34,-.05),(4.61,1.01,.17),iron)
                    rail((-2.23,-2.81,0),(2.23,-2.81,0))
                if R.random()>.21:
                    garden(1.34,-2.19,.07)
                for i in range(5):
                    box((1.1+i*.15,1.93,1.04),(.093,.18,1.41),iron)
        # A gable built in 1/4 metre steps, tough enough to travel.
        for i in range(10):
            size=5-i*.5
            box((0,0,n*3+.125+i*.1875),(size,3.72,.19),c)
            for d in [-1,1]:
                box((d*(size/2-.043),0,n*3+.167+i*.1875),(.36,4.19,.195),petrol if c!=petrol else red,.011)
        for i in [-1,1]:
            beam((i*2.59,-2.086,n*3+.11),(0,-2.086,n*3+1.989),.126,ochre)
            box((0,i*1.91,n*3+.64),(.66,.075,.54),iron)
            box((0,i*1.97,n*3+.64),(.47,.05,.39),spark)
        pipe=R.choice([-1,1])*1.19
        for h,r,col in [(2.5,.13,steel),(2.96,.091,iron)]:
            rod((pipe,.59,n*3+.8),(pipe,.59,n*3+h),r,col)
        box((pipe,.59,n*3+2.79),(.36,.37,.14),paint)


def platform():
    # A deep Warren truss carries the entire street, apart from the outer porches.
    box((0,0,-.48),(30,13,.76),iron)
    for i in range(30):
        x=i-14.5
        for j in [-1,0,1]:
            box((x,j*4.25,-.057),(.986,4.23,.1),R.choice([steel,petrol,steel,nick]))
        for s in (-1,1):
            box((x,s*6.5,-.46),(.989,.23,.7),ochre if i%4==0 else paint,.012)
            box((x,s*6.65,-.52),(.69,.055,.15),iron)
            if i%3==0:
                box((x,s*6.7,-.52),(.48,.032,.082),beacon)
            box((x,s*1.47,.009),(.71,.092,.026),accent)
    for y in [-6.2,-1.8,1.8,6.2]:
        for z in (-1,-3.5):
            box((0,y,z),(30,.43,.41),trim)
        for i in range(15):
            x=-15+2*i
            beam((x,y,-1 if i%2 else -3.5),(x+2,y,-3.5 if i%2 else -1),.34,steel)
            box((x,y,-2.13),(.19,.22,2.34),iron)
        for x in (-12,-3,3,12):
            box((x,y,-3.8),(3.82,.66,.53),rust)
            box((x,y,-4.14),(2.94,.56,.21),ochre)
    for x in (-14.5,-10,-5,0,5,10,14.5):
        box((x,0,-3.56),(.39,13,.38),steel)
        box((x,0,-1.69),(1.42,11,1.61),petrol)
    for x in (-13,13):
        for y in (-5.4,5.4):
            tower(x,y)
            for j in (-1,1):
                beam((x,y,11.5),(x+j*1.9,y,-.2),.15,iron)
                beam((x,y,9.8),(x+j*1.6,y,-.2),.15,iron)
    for i,(c,n) in enumerate([(milk,1),(sea,2),(clay,1),(ochre,2),(petrol,1)]):
        x=(i-2)*5.23
        if i!=2:
            home(x,-4,0,c,n,-1)
        home(x,4,0,[clay,milk,sea,clay,ochre][i],[2,1,2,1,2][i])
    for x in [-7.75,7.75]:
        for y in [-5.4,5.4]:
            cable((x,y,7.8),(x,0,5.7),.7,.025)
            rod((x,y,0),(x,y,8),.089,steel)
        rod((x,-5.4,6.5),(x,5.4,6.5),.049,iron)
    for d in [-1,1]:
        rail((-14.9,6.36*d,0),(-2.4,6.36*d,0))
        rail((2.4,6.36*d,0),(14.9,6.36*d,0))


def gorge():
    for x,y,w,h in [(-46,28,26,89),(38,20,18,80),(-33,69,18,76),(34,55,15,86),
                    (-22,97,14,63),(18,111,26,69),(-49,72,20,84),(66,91,25,80)]:
        strata.butte(x,y,-67,w,h)
    box((0,0,-66),(280,310,1),'9b6745')


def ropes(y):
    for x in (-13,13):
        for i in (-1,1):
            rod((x+.53*i,-30,11.5),(x+.53*i,90,11.5),.145,iron)
        rod((x,-30,10.7),(x,90,10.7),.129,steel)
        cable((x,-25,14),(x,y-5.4,11.91),1.43,.057)
        cable((x,y+5.4,11.91),(x,90,14),1.41,.057)


def arrival():
    gorge()
    with at((4,0,0)): ropes(25)
    for u in (-9,17):
        with at((u,90,-4.3),scale=1.15):
            tower(0,0)
        strata.butte(u,95,-59,17,57)
        box((u,90,-6),(4.2,11,4),iron)
        box((u,90,-4),(6.6,11,.8),ochre)
        for j in (-1,1):
            box((u+j*.53,90,11.5),(.95,4,1.4),iron)
            box((u+j*.53,90,11.5),(.26,4.1,.64),tail)
    with at((4,25,-3),(0,0,.0)):
        platform()
        clothes()
    # Launch lip. Bolt eyes and cast bumpers share the landing hardware.
    box((0,-8,-14),(17,18,27.5),'ad825d')
    for i in range(17):
        xx=i-8
        box((xx,-7,-.16),(.992,16,.32),'ad825d')
        for k in range(4):
            box((xx,-1.62-1.5*k,.01),(.977,1.485,.058),steel,.01)
        box((xx,.57,-.034),(.98,1.16,.33),iron,.025)
        box((xx,.77,.141),(.89,.41,.048),accent if i%3==1 else ochre)
        if i%4==2:
            box((xx,1,.23),(.82,.57,.38),paint,.041)
            box((xx,1.31,.24),(.57,.089,.13),light)
    for x in [-5.5,4.95]:
        for i in range(3):
            box((x,-.57-i*1.49,.052),(.16,1.23,.052),accent)
    keel((.03,-1.96,.043),pi-.47)
    diver((-2.54,-.09,.03),pi-.17)
    area((-3,-4,6),(1,0,1),660,4,"fa9b69")
    return (-6.79,-5.76,4.75),(1.04,24,.16),17


def build(shot):
    R.seed(829)
    return [arrival,lane,dock][shot-1]()


def clothes():
    # Each house uses different stitched panels. Some are still on the line.
    for i,x in enumerate([-10.5,-5.25,.2,4.55,9.1]):
        def sag(t):
            return V((x+.64*t-.27,3.4*(t-.5),4.52-.93*sin(t*pi)+.28*t))
        hose([sag(j/20) for j in range(21)],.017,iron)
        for u in (0,1):
            beam(sag(u),sag(u)+V((0,.28*(2*u-1),0)),.08,iron)
        for j in range(4):
            h=[.72,.98,.61,.85][(j+i)%4]
            c=[sea,milk,red,ochre,milk][(i*3+j)%5]
            w=.42 if j%2 else .56
            t=.18+j*.216
            p=sag(t)
            # A shirt with a neck and sleeves, or a salt-marked drying sheet.
            with at(p,(.015,(-.12,.09,.16)[i%3],-.198)):
                box((0,0,-h/2),(.034,w,h),c,.012)
                box((.002,0,-h+.084),(.05,w,.052),trim if c==milk else milk)
                if j%3:
                    for q in [-1,1]:
                        box((0,q*w*.59,-.134),(.052,w*.34,.24),c,.008,(-.28*q,0,0))
                for q in [-1,1]:
                    beam((0,q*w*.38,-.07),V((.001,q*w*.38,.072))+up*(sag(t+q*.056).z-p.z),.041,brass)
        cable((x+.24,-2.1,3.36),(x+.04,2.1,3.66),.39,.013,iron)
        for j in range(5):
            t=(j+1)/6
            v=V((x+.24-.2*t,-2.1+t*4.2,3.36+.3*t-.39*sin(t*pi)))
            rod(v,v-.125*up,.04,iron,8)
            box(v-.176*up,(.081,.085,.104),spark if j%2 else light,.018)
    for base in [-8.5]:
        for i in range(6):
            xx=base+.43*i
            for yy in ([-.25,.25] if i in [1,4] else [0]):
                for d in [-1,1]:
                    box((xx+d*.2,yy,.017),(.028,.41,.017),milk)
                    box((xx,yy+.2*d,.017),(.41,.028,.017),milk)
                for k in range(i+1):
                    box((xx+.094*(k//3-.5),yy+.08*(k%3-1),.021),(.045,.049,.017),ochre)
    for s,x in [(-1,-5),(1,-4),(1,2),(-1,6)]:
        garden(x,s*1.59,.11)
        for u in [-1,1]:
            box((x+.36*u,s*1.59,.09),(.12,.45,.18),steel)


def lane():
    gorge()
    strata.butte(56,4,-53,15,58)
    ropes(0)
    platform()
    clothes()
    diver((-8.64,-.61,.016),pi/2-.13)
    for x in [-7.14,-1,6]:
        area((x,-.65,3.3),(x,1.84,.5),174,2.6,'ff9653')
    area((-10,.8,3.2),(-8.6,-.6,.9),167,1.72,'78bbff')
    return (-12,.12,1.82),(2,.66,1.84),18


def mural(side):
    # The two pieces belong to separate decks. One rolls out with the school.
    x=side*1.69
    box((x,0,1.24),(3.34,.18,2.48),iron,.036)
    box((x,-.11,1.235),(3.28,.07,2.39),petrol,.017)
    for k in (0,1):
        box((x,-.16,.086+2.27*k),(3.27,.136,.13),ochre)
    for j in (side*.137,side*3.222):
        box((j,-.16,1.24),(.12,.14,2.37),trim)
        bolts((j,-.23,.12),(j,-.23,2.34),8,.034,nick,(0,-1,0))
        box((j,-.017,.137),(.28,.59,.23),iron)
        box((j,-.329,.146),(.163,.04,.037),beacon)
    for j in range(16):
        box((side*(.27+.181*j),-.154,1.17),(.175,.025,2.18),sea)
    # Faded sun and rays behind the mountain.
    if side<0:
        x=-1.93
        rod((x,-.17,1.69),(x,-.178,1.69),.31,ochre,18)
        for i in range(13):
            a=pi*2*i/13
            beam((x+.345*cos(a),-.178,1.69+.345*sin(a)),(x+.49*cos(a),-.178,1.69+.49*sin(a)),.04,milk)
    else:
        for x,z,r in [(.94,1.9,.41),(2.37,1.52,.51),(1.34,1.66,.26)]:
            box((x,-.172,z),(r,.018,.083),accent)
            box((x-.04,-.177,z+.067),(.49*r,.019,.079),accent)
    def height(x):
        return max(.35,2.16-.7*abs(x),1.28-.7*abs(x-2),1.04-.68*abs(x+2.72))
    for j in range(59):
        x=side*(.065+.0525*j)
        z=round(height(x)*19)/19
        c=rust if side>0 else red
        box((x,-.204,(z+.16)/2),(.053,.026,z-.16),c)
        snow=.08+.044*cos(11*x)+.1*(.53+.47*sin(6*x))
        box((x,-.22,z-snow*.5),(.052,.021,snow),milk)
        hill=.41+.23*sin(1.62*x+.61)**2+.054*sin(6*x)
        box((x,-.238,(.17+hill)*.5),(.053,.026,hill-.17),jade)
    for x in [.59,1.39,2.48]:
        size=R.uniform(.74,1.07)
        with at((x*side,-.287,.263),(0,0,.05),size):
            box((0,0,.176),(.45,.022,.35),milk)
            for j in (-1,1):
                beam((0,-.025,.56),(j*.29,-.025,.34),.068,ochre)
            box((-.1,-.028,.113),(.118,.018,.226),petrol)
            box((.1,-.023,.209),(.105,.035,.105),petrol)
            box((.115,-.013,.503),(.056,.046,.147),milk)


def sockets():
    # Voids left by the dwellings. Lower lip ties directly into a berth catwalk.
    for level in range(4):
        z=level*10.0-2.5
        left=-1-level//2
        right=4-level//2
        for i in range(left,right+1):
            x=i*7.25
            h=6.12
            if (level,i) in ((1,2),(2,-1)):
                home(x,.97,z,milk if level==1 else clay,2)
            box((x,6.9,z+4.98),(7.245,1.8,10),wall[(level+i)%3])
            box((x,5.934,z+2.91),(5.65,.12,5.78),soot)
            for u in range(-6,7):
                rise=(6-abs(u))*.355
                box((x+.424*u,5.9,z+5.78+rise*.5),(.44,.174,rise+.085),soot)
            for s in [-1,1]:
                for j in range(15):
                    y=R.uniform(1.87,3.06)
                    box((x+s*3.25,y,z+.33+.667*j),(R.choice([.94,1,1.13,1.31]),7,.688),R.choice(wall[:2]))
                for j in range(10):
                    box((x+s*2.54,3.32,z+j*.67-.21),(.166,5,.23),rust)
                box((x+s*2.41,1.37,z+3.07),(.2,.31,6.18),steel)
                for u in range(3):
                    box((x+s*2.41,1.17,z+1.68+.54*u),(.101,.19,.32),spark)
                beam((x+s*2.49,.1,z+5.6),(x,.1,z+7.6),.133,ochre)
                box((x+s*2.46,.99,z+.53),(.52,1.13,.89),ochre)
                box((x+s*2.46,.41,z+.64),(.36,.038,.13),spark)
                beam((x+s*2.56,1.17,z+6.04),(x,1.17,z+8.1),.21,rust)
                beam((x+s*2.53,.87,z+6.12),(x,.87,z+8.18),.111,ochre)
                box((x+s*2.16,3.6,z+.11),(.21,7.02,.27),steel)
                for j in range(5):
                    rise=j*.39
                    bottom=z+6+rise
                    box((x+s*(2.25-.5*j),2.95,bottom+(z+9.84-bottom)/2),(.505,5.5,z+9.84-bottom),R.choice(wall[:2]))
            box((x,2.61,z-.27),(7.25,7.5,.49),iron)
            box((x,-1.18,z-.26),(7.19,.28,.23),trim)
            for u in range(8):
                box((x-3+u*.84,-1.3,z-.08),(.72,.73,.12),ochre if u%3==0 else steel)
            if i%2==level%2:
                rail((x-3.43,-1.3,z),(x-.6,-1.3,z))
            if i!=right:
                cable((x,0,z+6.29),(x+7.25,0,z+6.2),R.uniform(.21,1.33),.056)
    for x,y,w,h in [(-22,6,15,70),(-33,12,18,91),(35,7,20,77),(48,17,20,91)]:
        strata.butte(x,y,-48,w,h)


def dock():
    # The mural is two half-length crash screens at the meeting of the roofs.
    box((-4.18,-1,-.62),(8.3,14,1.09),iron)
    box((4.18,-1,-.62),(8.3,14,1.09),trim)
    for s in [-1,1]:
        for i in range(8):
            x=s*(.53+i)
            for j in range(9):
                box((x,5.4-j*1.49,-.044),(.976,1.47,.092),steel if s<0 else nick)
            if i==0:
                for j in range(17):
                    box((s*.191,-6.6+j*.72,.024),(.227,.54,.05),accent if j%3 else ochre)
            if i==3:
                for j in range(4):
                    box((x,-1.57*j-1.04,.023),(.14,1.25,.033),ochre)
        rail((s*3.62,.12,.017),(s*7.93,.12,.017))
        mural(s)
    with at((0,12,-6)):
        sockets()
    for x in [-12,12]:
        for i in (0,1):
            rod((x+i*.57,-39,8),(x+i*.57,14,8),.118,iron)
    for i in [-1,1]:
        rod((i*.73,-1.7,0),(i*.73,-1.7,.175),.119,paint,16)
        rod((i*.73,-1.7,.153),(i*.73,-1.7,.182),.127,iron,16)
        rod((i*.73,-1.7,.175),(i*.73,-1.7,.196),.088,accent)
    diver((-3.25,-2.53,.017),pi*.8)
    area((-1.5,-4.3,5),(-1,0,1.2),660,5.2,'ffe3ad')
    area((-5.68,5.6,15),(5,13,7),3000,12,'ff8957')
    return (-.19,-7.56,1.57),(.05,7.1,4.04),18.5
