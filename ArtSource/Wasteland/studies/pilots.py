"""Pilot silhouettes in motion and at the wheel. Preview with tools/pv pilots --variant 0, 1 or 2."""
from math import cos, pi, sin
from random import Random

from studio import (V, at, mesh, beam, box, rod, hose, ring, bolts, brass, paint, trim,
                    accent, iron, steel, light, nick, soot, scenery, part, socket)
from mechanics import shell, joint, black, ivory
import crew
import strata

SUN = (-.39, -.85, .84)
SKY = ('ffc99e', '287ac9', 'ffe2b7')
FOG = 17
VIEWS = []
SKIN, INDIGO, GOLD, RED, GLOW = '64312e', '2e3049', 'f6a82d', 'c33d27', '+65ffff'
MARINE, PALE, TEAL = '18576b', '9dcaaa', '3fbdb3'
RUBY, PLUM, ROSE = 'bd335b', '532745', 'e86d77'
SIDES = (-1, 1)


def stage(i):
    rng = Random(37)
    palette = (('ad825d','9b6745','e3b686'), ('99644a','bf8c5a','82563b'),
               ('42696e','749a9c','527a83'))[i]
    box((0,0,-.12),(120,120,.238),palette[0])
    for j in range(480):
        a,b = rng.uniform(-4,4),rng.uniform(-2,8)
        w = rng.uniform(.01,.135)
        box((a,b,0),(w,.6*w,w*.46),rng.choice(palette),0,(0,0,b))
    for s in SIDES:
        for j in range(4):
            y = 12 + j*3 + s
            strata.butte(s*rng.uniform(6.1,9.1),y,-.6,rng.uniform(3.9,6.5),rng.uniform(3,8))
    if i==0:
        for j in range(117):
            k=rng.random()
            h=rng.uniform(.18,.57)*k**2
            x=rng.uniform(-.55,-.069)+k*.628
            y=rng.uniform(-.46,.61)+k*.42
            w=rng.uniform(.003,.028)
            box((x,y,h),(1.3*w,w,.78*w),rng.choice(palette),.003,(h*15,x*8,y*23))
    if i==2:
        for s in SIDES:
            for j in range(35):
                x,y=s*rng.uniform(2.58,6.31),rng.uniform(2.1,8)
                length=rng.uniform(.13,.82)
                for n in range(4):
                    w=rng.uniform(.024,.123)
                    a=(x+n*.074,y,-.039)
                    b=(x+.192*cos(j+n)+n*.074,y+.17*sin(j),length*rng.uniform(.61,1))
                    beam(a,b,w,rng.choice((MARINE,TEAL,'193637')),w*.29,.0021)
                    if j%5==0:
                        shell(b,(w,w,w),GOLD)
        for j in range(135):
            a,b = rng.uniform(-5,5),rng.uniform(-1,4)
            box((a,b,.018),(rng.uniform(.06,.5),.018,.008),rng.choice((TEAL,PALE,'337599')))
    for j in range(3):
        strata.butte(-6+j*6,21+j*3,-1,7,3.7+j%2)


def controls():
    # One open saddle and a split back, leaving the actual pack behind the seat.
    shell((0,-.18,.1),(.99,1.31,.21),black)
    for s in SIDES:
        box((s*.432,-.183,.191),(.091,1.166,.153),trim,.012)
        bolts((s*.432,-.704,.268),(s*.432,.32,.268),7,.018,brass)
        beam((s*.32,-.61,.221),(s*.32,-.61,.76),.086,iron,.1,.014)
        box((s*.306,-.61,.723),(.213,.203,.16),paint,.032)
        box((s*.306,-.714,.723),(.138,.024,.077),iron,.006)
        box((s*.306,-.727,.723),(.107,.012,.033),GLOW,.004)
        rod((s*.263,-.57,.71),(s*.263,-.484,.823),.046,brass,16)
        rod((s*.263,-.484,.782),(s*.263,-.484,.925),.038,black,16)
        box((s*.301,-.19,.391),(.109,.693,.296),paint,.042)
        box((s*.351,-.176,.374),(.032,.571,.211),iron,.022)
        for j in range(6):
            box((s*.372,-.351+j*.071,.368),(.033,.032,.143),brass if j==1 else steel,.006,(.39,0,0))
        with at((s*.363,.138,.39),(0,0,pi/2)):
            joint((0,0,0),.11,accent,.041)
        box((s*.295,.193,.496),(.097,.089,.438),trim,.015,(-.17,0,0))
        beam((s*.31,-.1,.53),(s*.31,.172,.715),.052,steel,.05,.006)
        box((s*.16,-.643,.278),(.241,.257,.095),steel,.012,(.31,0,0))
    box((0,.014,.294),(.61,.657,.236),black,.04)
    for j in range(5):
        box((0,-.195+.104*j,.417),(.49,.1,.11),'713e2b',.017)
    box((0,.205,.58),(.551,.13,.321),black,.043)
    box((0,-.653,.621),(.476,.215,.18),trim,.017)
    for j in (-1,0,1):
        box((j*.134,-.644,.737),(.115,.109,.05),black,.005)
        box((j*.134,-.644,.765),(.078,.077,.009),GLOW if j else GOLD)


def pack(at_point,nozzle,turn=0):
    with at(at_point,(turn,0,0)):
        with part('pack'):
            crew.pack(0)
            for side in SIDES:
                x = side*.25
                nozzle(side)
                socket('relic_top_'+str(side),(x,0,.265))
                socket('relic_rear_'+str(side),(x,.255,0))
                for z in (-.142,.126):
                    box((side*.49,0,z),(.052,.25,.043),ivory,.007)
                box((side*.509,0,-.006),(.018,.225,.176),iron,.005)
                for t in (-1,0,1):
                    box((side*.521,t*.057,0),(.014,.029,.13),GLOW if t==-1 else steel,.003,(.19,0,0))



def stroke(knots, color, across=(1,0,0), n=24, samples=6, bands=()):
    """Loft an oval brush down a hand-posed spine. Each knot sets centre and two radii."""
    import numpy as np
    k = np.array([(*p, p[3]) if len(p)==4 else p for p in knots])
    ts = np.arange(samples)[None,:,None]/samples
    a,b,c,d = (np.pad(k, ((1,1),(0,0)), mode="edge")[i:i+len(k)-1,None] for i in range(4))
    path = b + .5*ts*((c-a)+ts*((2*a-5*b+4*c-d)+ts*(-a+3*b-3*c+d)))
    path = np.vstack((path.reshape((-1,5)), k[-1]))
    # Parallel transport keeps a curled tip flat where the limb turns.
    direction = np.gradient(path[:,:3],axis=0)
    direction /= np.linalg.norm(direction,axis=1)[:,None]
    u, v = V(across), []
    angle = np.arange(n)*(2*pi/n)
    for (x,y,z,w,h),t in zip(path,direction):
        if abs(t @ u)>.999:
            u = V((0,0,1) if abs(t[2])<.8 else (1,0,0))
        u = (u - t*(u@t)).normalized()
        v.append((x,y,z)+np.outer(np.cos(angle)*max(.001,w),u)+
                 np.outer(np.sin(angle)*max(.001,h),V(t).cross(u)))
    faces = {color:[tuple(reversed(range(n))), tuple(range((len(path)-1)*n,len(path)*n))]}
    for j in range(len(path)-1):
        shade = color
        for start,paint_color in bands:
            if j >= start*samples:
                shade = paint_color
        fs=faces.setdefault(shade,[])
        for i in range(n):
            p=j*n+i
            q=j*n+(i+1)%n
            fs.append((p,q,q+n,p+n))
    for shade,fs in faces.items():
        mesh(np.concatenate(v),fs,shade)


def oval(p,r,c,rot=(0,0,0),n=30):
    x,y,z=r
    with at(p,rot):
        stroke([(0,0,z*sin(i*pi/n),x*cos(i*pi/n),y*cos(i*pi/n)) for i in range(-n//2,n//2+1)],
               c,n=n,samples=1)


def lock(a,b,w,c,bow=(0,0,0),across=(1,0,0),flat=.48,bands=()):
    # A loose lock of fur, plume, or fin with a heavy root and a drawn tip.
    a,b,bow = V(a),V(b),V(bow)
    stroke([(*a.lerp(b,t)+bow*sin(pi*t),w*f,w*f*flat)
            for t,f in ((0,.4),(.31,1),(.68,.72),(1,.02))],c,across,n=20,samples=5,bands=bands)


def eye(p,r,iris,slant,slit=.61):
    # The lower crescent stays bright. A long upper lid changes the expression.
    with at(p,(0,-slant,0),r):
        oval((0,0,0),(1.14,.57,1),black)
        oval((0,-.27,-.04),(1,.49,.88),iris)
        oval((0,-.65,-.21),(.73,.155,.56),GLOW if iris==TEAL else 'ffd562')
        oval((-.05,-.739,.053),(slit,.215,.689),'141229')
        oval((.18,-.922,.344),(.177,.065,.185),light,n=10)
        oval((-.223,-.94,-.28),(.077,.052,.077),ivory,n=10)
        stroke([(-1.42,-.22,.14,.019),(-.78,-.55,.55,.116),(.16,-.51,.79,.083),
                (.93,-.446,.536,.092),(1.51,-.111,.374,.017)],black,(0,0,1))


FIRE, DUSK, SAND = 'ee6828', '342039', 'ffba5c'


def paw(p,s,grip=False):
    with at(p,rot=(1.02 if grip else 0,0,.132*s),scale=.68 if grip else 1):
        oval((0,0,.011),(.113,.129,.085),DUSK)
        for j in (-1,0,1):
            with at((j*.068,-.111+.025*abs(j),-.021),(0,0,.177*j)):
                oval((0,0,0),(.052,.091,.056),ivory if not grip else SAND)
                lock((0,-.053,.006),(0,-.122,-.044),.027,black,bow=(0,0,.022))


def jackal(seated):
    # Hips lead the spring. Opposite forepaw carries the weight of the landing.
    hip = (0,.025,.63) if seated else (0,.49,.871)
    chest = (0,-.14,1.016) if seated else (0,-.24,.814)
    neck = (0,-.244,1.247) if seated else (0,-.416,1.053)
    stroke([(*hip,.136,.171),(*V(hip).lerp(V(chest),.36),.184,.149),
            (*chest,.277,.285),(*neck,.146,.126)],RED,n=28)
    oval(hip,(.233,.242,.198),SKIN)
    pack((0,.438,1.049) if seated else (0,.174,1.097),kicker,0 if seated else -.65)
    for s in SIDES:
        fore=(s*.209,chest[1],chest[2])
        rear=(s*.177,hip[1],hip[2])
        if seated:
            wrists=((s*.38,-.214,.752),(s*.261,-.482,.845))
            ankles=((s*.18,-.359,.561),(s*.159,-.621,.382))
        elif s==-1:
            wrists=((-.263,-.593,.558),(-.372,-1.015,.364))
            ankles=((-.21,.468,.443),(-.212,.968,.225))
        else:
            wrists=((.287,-.121,.507),(.281,-.439,.078))
            ankles=((.207,.084,.537),(.193,.217,.086))
        for a,(k,b),hand in ((fore,wrists,True),(rear,ankles,False)):
            mid=V(a).lerp(V(k),.35)
            heel=V(k).lerp(V(b),.58)+V((0,.037 if hand else .114,.039))
            stroke([(*a,.096,.138),(*mid,.121 if hand else .151,.144 if hand else .197),
                    (*k,.079,.099),(*heel,.055,.069),(*b,.059,.053)],
                   FIRE if hand else RED,bands=((1.67,SKIN),(2.33,DUSK)))
            paw(b,s,seated and hand)
            lock((*mid[:1],mid.y+.081,mid.z+.014),V(k)+V((s*.036,.167,.014)),.074,RED)
            lock((a[0]+s*.07,a[1]-.028,a[2]),V(k)+V((s*.079,-.052,.092)),.052,
                 SAND,(s*.021,-.051,0),across=(0,1,0))
            for t in (.76,.82):
                stroke([(*heel.lerp(V(b),f),.059,.068) for f in (t-.42,t-.35)],brass,n=10)
        for j in range(3):
            lock((s*.111,neck[1]-.032,neck[2]),(s*(.179-.066*j),chest[1]-.15,
                 chest[2]-.104+j*.052),.096,ivory if j else SAND,bow=(0,-.171,0))
    with at(V(neck)+V((0,-.11,.113)),(.054,-.095,.311 if not seated else .023)):
        oval((0,0,.007),(.257,.24,.233),FIRE)
        oval((0,-.037,-.042),(.273,.223,.166),DUSK)
        oval((0,-.199,-.139),(.145,.195,.073),SKIN,(-.156,0,0))
        oval((0,-.229,-.11),(.151,.166,.063),black)
        for s in SIDES:
            with at((s*.161,-.198,.034),(0,0,.432*s)):
                eye((0,0,0),.081,TEAL,.37*s)
                lock((-.101*s,-.021,.027),(.154*s,.026,.168),.056,SKIN,
                     (.026*s,-.062,.021),across=(0,0,1))
                lock((-.096*s,-.01,.057),(.146*s,.048,.19),.028,SAND,
                     (.029*s,-.058,.02),across=(0,0,1))
            for j in range(3):
                lock((s*.109,-.164,-.096+j*.033),(s*(.291+j*.067),.159+j*.034,
                     -.203+j*.115),.084,ivory if j<2 else SAND,(s*.039,-.038,-.018),
                     across=(0,0,1),flat=.75)
            with at((s*.149,.018,.112),(-.263-.357*(not seated),s*.411,.21*s)):
                # Back-swept ears, one pricked, one raked. The inner plane is pink.
                h=.551+s*.059
                stroke([(0,0,0,.084,.088),(0,.016,.18,.127,.062),
                         (.044*s,.068,.382,.092,.061),(.028*s,.142,h,.004,.002)],
                       FIRE,bands=((1.67,DUSK),))
                lock((0,-.079,.016),(.03*s,.108,h-.074),.093,'7c283c',(0,-.053,0),flat=.22)
                lock((0,-.098,.058),(.057*s,-.013,.307),.053,'ff9954',(0,-.028,0))
                lock((-.02*s,-.099,.03),(-.061*s,-.033,.213),.039,ivory)
                if s>0:
                    ring((s*.103,-.059,.199),(0,0,1),.038,.012,brass,16)
            oval((s*.055,-.265,-.071),(.108,.139,.075),ivory)
            lock((s*.084,-.362,-.089),(s*.116,-.391,-.203),.029,ivory,(s*.013,-.019,0))
            for j in range(3):
                oval((s*(.121+.011*j),-.336+.019*j,-.062-.011*(j%2)),(.01,.008,.009),SKIN,n=8)
        oval((0,-.362,-.035),(.096,.081,.06),black)
        oval((0,-.411,-.01),(.041,.024,.012),'616177')
        lock((0,-.191,.082),(0,.267,.303),.117,RED,bow=(.011,-.058,.084))
        lock((0,-.196,.095),(.068,.118,.327),.071,SAND,bow=(.015,-.04,.042))
        with at((0,-.204,.143),(.338,0,0)):
            ring((0,0,0),(0,1,0),.052,.012,brass,20)
            oval((0,0,0),(.041,.026,.046),'+ff8c1a')
    if not seated:
        stroke([(*hip,.104),(-.061,.746,.704,.083),(-.041,1.11,.674,.112),
                (-.163,1.336,.917,.144),(-.383,1.343,1.297,.144),(-.531,1.088,1.562,.003)],
               RED,bands=((2.32,DUSK),(3.67,ivory)))
        for j in range(3):
            lock((-.172,1.326,.913+j*.077),(-.301-.069*j,1.436-j*.103,1.114+j*.133),
                 .083,FIRE if j==0 else ivory,(0,.006,.066))



MINT, AZURE, REEF = 'a9f5d7','197284','153855'


def talon(p,s,grip=False):
    with at(p,(.78 if grip else -.89,0,.132*s)):
        oval((0,0,0),(.064,.085,.045),GOLD)
        for j in (-1,0,1):
            stroke([(j*.024,-.012,.003,.029),(j*.044,-.098,.018,.024),
                    (j*.058,-.132,-.026,.019),(j*.063,-.112,-.077,.002)],
                   GOLD,n=8,bands=((1.67,DUSK),))


def kestrel(seated):
    core=V((0,-.04,.825 if seated else 1.189))
    with at(core):
        oval((0,.02,-.054),(.247,.338,.292),REEF)
        oval((0,-.159,.021),(.246,.25,.281),ivory)
        pack((0,.452,.223) if seated else (0,.277,.219),duct,0 if seated else -.625)
        if seated:
            stroke([(0,-.154,.036,.201),(0,-.213,.241,.144),(0,-.291,.477,.159)],ivory)
        for s in SIDES:
            for j in range(3):
                lock((s*.195,-.213,.082-j*.069),(.012*s,-.354,-.034-j*.073),
                     .066,TEAL if j!=1 else MARINE,(.011*s,-.06,0),across=(0,0,1))
        with at((0,-.363,.468 if seated else .203),(.021,.049 if seated else .248,.93 if seated else .135)):
            oval((0,0,.008),(.291,.259,.248),AZURE)
            for s in SIDES:
                oval((s*.136,-.121,-.024),(.164,.159,.177),ivory)
                oval((s*.158,-.177,.041),(.166,.139,.161),REEF)
                with at((s*.151,-.262,.043),(0,0,.194*s)):
                    eye((0,0,0),.127,'f28820',s*.166,.637)
                    lock((-.122*s,-.026,.039),(.222*s,.056,.232),.062,ivory,
                         (.038*s,-.04,.019),across=(0,0,1),flat=.91)
                    lock((-.114*s,-.006,.094),(.214*s,.117,.292),.038,GOLD,
                         (.022*s,-.018,.017),across=(0,0,1))
                for j in range(4):
                    lock((s*(.066+j*.051),-.104,.151-j*.024),
                         (s*(.281+j*.085),.242,.447-j*.118+s*.03),.085,
                         (GOLD,MINT,TEAL,AZURE)[j],(.063*s,-.087,0),
                         across=(1,0,-s*.56),bands=((2.5,ivory),))
                    lock((s*.227,-.188,.039-j*.04),(s*(.443-j*.044),.041,.073-j*.11),
                         .069,ivory if j%2==0 else MINT,(s*.036,-.019,-.031),across=(0,0,1))
                for j in range(3):
                    lock((s*.112,-.266,-.056),(s*(.119+j*.051),-.254,-.142+.013*j),
                         .019,REEF,(0,-.028,0))
            # A broken gold blaze leads to the raptor's hooked upper mandible.
            lock((0,-.273,.081),(-.081,.156,.461),.073,TEAL,(.041,-.077,.038))
            lock((0,-.258,.068),(.041,.112,.388),.048,SAND,(0,-.081,.061))
            stroke([(0,-.194,-.09,.089,.042),(0,-.328,-.127,.077,.051),
                    (0,-.405,-.104,.006,.009)],'ae4a18')
            stroke([(0,-.204,.025,.079,.067),(0,-.31,.026,.092,.091),
                    (0,-.417,-.052,.059,.056),(0,-.428,-.141,.025,.035),
                    (0,-.386,-.215,.002,.002)],GOLD,bands=((2.34,'cb5914'),))
            for s in SIDES:
                oval((s*.054,-.368,.031),(.013,.018,.014),DUSK,n=8)
        for s in SIDES:
            a=(s*.179,-.147,.11)
            b=(s*.298,-.216,-.103) if seated else (s*.342,-.087,-.172)
            q=(s*.26,-.443,.016) if seated else (s*.26,-.183,-.353+.072*s)
            stroke([(*a,.061),(*b,.071),(*q,.034)],AZURE,bands=((1.32,REEF),))
            talon(q,s,True)
            hip=(s*.111,.034,-.11)
            knee=(s*.177,-.306,-.246) if seated else (s*.161,.173,-.324)
            ankle=(s*.161,-.532,-.442) if seated else (s*.225,.537,-.339)
            stroke([(*hip,.118),(*knee,.072),(*ankle,.034)],REEF,bands=((1.32,GOLD),))
            talon(ankle,s,seated)
            if not seated:
                for j in range(4):
                    lock((s*.082,.097,-.084),(s*(.141+j*.127),1.18-j*.091,-.371-j*.069),
                         .116,AZURE if j%2 else REEF,(.019*s,0,-.068),bands=((2,TEAL),(2.5,ivory)))
            # The wrist turns above the pack. Three overlapping rows form a single flexible wing.
            a=(s*.152,-.101,.135)
            b=(s*.367,-.039,.509) if seated else (s*.701,-.268,.361)
            q=(s*.399,.087,-.124) if seated else (s*1.217,-.146,.24)
            stroke([(*a,.112,.14),(*b,.125,.093),(*q,.076,.043)],AZURE,(0,1,0))
            for j in range(11):
                t=j/10
                root=V(a).lerp(V(b),2*t) if t<.5 else V(b).lerp(V(q),2*t-1)
                if seated:
                    tip=V((s*(.332+.116*t),-.081+.21*t,.74-.251*t+.071*sin(pi*t)))
                    across=(0,1,0)
                    bow=(s*.041,-.078,0)
                else:
                    tip=V((s*(.411+1.371*t),1.032-.665*t*t,-.44+.653*t-.207*sin(t*pi)+.083*s))
                    across=(1,0,0)
                    bow=(s*.043,.059,-.105)
                lock(root,tip,.093 if seated else .161,REEF if j%2 else MARINE,bow,across,
                     flat=.29,bands=((1.5,AZURE if j%2 else TEAL),(2,ivory if j in (3,4,8) else TEAL),
                                      (2.5,REEF)))
                if seated:
                    continue
                for row in range(2):
                    p=root+V((.009*s,-.096-.046*row,-.038-.028*row))
                    end=root.lerp(tip,.87-.367*row)+V((0,-.091,-.063))
                    col=(TEAL,MINT,AZURE,ivory,GOLD,GOLD,TEAL,MINT,TEAL,AZURE,REEF)[j]
                    lock(p,end,.104+.027*(1-row),col if row==0 else AZURE,
                         (s*.037,-.073,-.183),across,flat=.47,
                         bands=((1.5,TEAL if row==1 else col),))
            if not seated:
                for j in range(5):
                    lock(V(q)+V((-.057*s*j,.027*j,0)),
                         (s*(1.671-.044*j),-.116+.098*j,.483-.107*j),
                         .079,(ivory,GOLD,TEAL,AZURE,MINT)[j],(0,-.074,-.116),across=(0,0,1))



CORAL, CRANBERRY, LILAC = 'ff9785','872453','d99aca'


def feeler(path,r):
    # Nine successive suckers peak just before the bend, then trail away at the curl.
    points=[]
    for i,p in enumerate(path):
        t=i/(len(path)-1)
        w=r*(1-.867*t+.103*sin(2*pi*t))
        points.append((*p,w))
    stroke(points,RUBY,n=24,samples=6)
    for i,(a,b) in enumerate(zip(points,points[1:])):
        for t in (0,.5):
            if i==0 or i>len(points)-3:
                continue
            p=V(a[:3]).lerp(V(b[:3]),t)
            w=a[3]*(1-t)+b[3]*t
            p+=V((0,-.913*w,-.161*w))
            oval(p,(.36*w,.184*w,.35*w),CORAL,n=10)
            oval(p+V((.012*w,-.174*w,.016*w)),(.196*w,.041*w,.186*w),PLUM,n=8)
    tip=V(points[-1][:3])
    oval(tip,(.021,.024,.018),GLOW,n=10)


def brine(seated):
    # With the arms tucked, the mantle tips toward the wheel. In the water the fins unfurl.
    with at((0,-.101,.948) if seated else (0,0,.897)):
        pack((0,.56,.141),siphon,0 if seated else -.21)
        with at(rot=(.071 if seated else -.118,.081 if seated else -.151,0)):
            stroke([(0,-.036,-.299,.128,.174),(0,-.066,-.165,.318,.269),
                    (0,-.024,.047,.352,.352),(0,.014,.297,.311,.309),
                    (.008,.113,.538,.223,.233),(.053,.284,.694,.109,.121),
                    (.118,.369,.719,.014,.01)],CRANBERRY,n=32,samples=6,
                   bands=((1,RUBY),(3.67,CRANBERRY),(4.67,PLUM)))
            for s in SIDES:
                for j in range(4):
                    t=j/3
                    lock((s*(.056+.07*j),-.303+.037*j,.096),
                         (s*(.161+.112*j),.13+.047*j,.912-.098*j+.053*s),
                         .059,ROSE if j%2 else RUBY,(s*.044,-.064,.095),
                         flat=.83,bands=((1.5,CRANBERRY),(2,PLUM),(2.5,GOLD)))
                    lock((s*(.051+.076*j),-.33+.034*j,.117),
                         (s*(.132+.108*j),.019+.015*j,.715-.087*j+.053*s),
                         .024,CORAL,(s*.047,-.065,.085))
                for j in range(8):
                    a=j/7
                    x=.244+.074*sin(a*pi)
                    base=(s*x,.067,.018+.349*a)
                    # Gills flare into long scalloped fins, folding clear of the pump inlet.
                    target=(s*(x+(.136 if seated else .418)+.04*sin(j*1.32)),
                            .211+.137*a,-.148+.767*a+.074*s)
                    lock(base,target,.077,ROSE if j%3 else RUBY,(0,-.073,.037),across=(0,0,1),
                         flat=.383,bands=((1.5,CRANBERRY),(2,PLUM),(2.5,TEAL)))
                for j in range(5):
                    lock((s*.267,-.157,.035-.049*j),
                         (s*(.556+.076*sin(j*.877)),-.134,.113-.126*j+.047*s),
                         .068,TEAL,(s*.051,-.079,-.031),across=(0,0,1),bands=((2,MINT),))
                for j in range(6):
                    t=j/6
                    oval((s*(.055+.064*t),-.366+.099*t,.113+.289*t),
                         (.013+.005*(j%2),.019,.023),GLOW,n=10)
                with at((s*.208,-.269,.007+.019*s),(-.12,-.132*s,.275*s+(.308 if seated else 0))):
                    oval((0,0,-.021),(.205,.18,.205),PLUM)
                    oval((0,-.065,.003),(.191,.153,.169),MARINE)
                    eye((0,-.113,0),.151,TEAL,-.112*s,.498)
                    lock((s*.212,-.031,.077),(-s*.136,-.107,.131+.04*s),
                         .064,RUBY,(-.076*s,-.088,.065),across=(0,0,1),flat=.92)
                    for j in range(3):
                        oval((s*(.141-.042*j),-.177-.016*j,.151+.019*j),
                             (.024-.004*j,.019,.024),SAND,n=10)
            oval((0,-.302,-.153),(.119,.11,.083),ROSE)
            oval((0,-.397,-.156),(.056,.024,.042),PLUM)
            oval((0,-.411,-.168),(.034,.017,.014),CORAL)
        for s in SIDES:
            if seated:
                feeler([(s*.185,-.06,-.175),(s*.351,-.092,-.224),(s*.407,-.197,-.241),
                        (s*.394,-.339,-.124),(s*.265,-.408,-.098),(s*.205,-.432,-.044),
                        (s*.195,-.393,-.02),(s*.237,-.349,-.082)],.086)
                for j in range(2):
                    points=[(s*(.093+j*.088),-.026,-.254)]
                    for k in range(13):
                        a=-pi*.5+k*.536
                        r=.235-k*.013
                        points.append((s*(.104+j*.122),-.254+r*sin(a)-j*.036,-.375+r*cos(a)))
                    feeler(points,.084)
            else:
                for j in range(3):
                    pts=[(s*(.12+j*.061),-.106+j*.097,-.195)]
                    if j==0:
                        pts.extend([(s*.287,-.301,-.333),(s*.413,-.467,-.431),
                                    (s*.61,-.523,-.409+.173*s)])
                        for k in range(13):
                            a=-pi*.51+k*.538
                            r=.283-k*.016
                            pts.append((s*(.751+r*cos(a)),-.55+.088*cos(a),
                                        .219*s-.188+r*sin(a)))
                    else:
                        for k in range(9):
                            t=k/8
                            x=.134+.272*(j-1)+.311*t-.096*sin(pi*t+.216*s)
                            y=(j-1)*.82*t-.497*t+.165*s
                            z=-.214-.626*sin(t*pi*.546)+.085*(j-1)
                            pts.append((s*x,y,z))
                        x,y,z=pts[-1]
                        for k in range(6):
                            a=k*.647
                            pts.append((x+s*(.061+.152*sin(a)),y+.058*k,z+.129*(1-cos(a))))
                    feeler(pts,.096 if j==0 else .117)


def shroud(pos,w,skin,light_color,cut,rot=(0,0,0)):
    # Radial vanes are fixed to the inlet, leaving the rotor visible behind them.
    with at(pos,rot,w):
        for y,depth,r,col in ((-.135,.19,.115,steel),(-.12,.081,.124,skin),(-.025,.092,.13,skin),
                              (.057,.034,.113,brass),(.091,.012,.101,black)):
            rod((0,y,0),(0,y+depth,0),r,col,24)
        ring((0,.111,0),(0,1,0),.085,.011,light_color,28)
        for j in range(cut):
            with at(rot=(0,j*2*pi/cut,0)):
                box((0,.117,.044),(.028,.029,.067),nick,.005,(0,.321,0))
                box((0,-.079,.124),(.023,.061,.028),iron,.004)
        rod((0,.107,0),(0,.148,0),.035,skin,16)
        rod((0,.149,0),(0,.151,0),.018,light_color,12)


def kicker(s):
    # Offset thrust rails sit beside the rear legs.
    with at((s*.522,0,0)):
        shell((s*.067,.079,-.081),(.202,.414,.29),iron)
        for j in (-1,1):
            shroud((s*.115,.219,j*.105-.044),.786,paint,'+ffb341',8,(-.121,0,0))
        box((s*.132,.052,.129),(.159,.369,.065),paint,.016)
        for j in range(4):
            box((s*.144,-.072+j*.057,.168),(.105,.033,.031),ivory if j==1 else brass,.004)
        for j in (-1,0,1):
            box((s*.193,.012,-.063+j*.066),(.091,.257,.038),RED if j else GOLD,.007)
        box((s*.163,-.078,-.231),(.091,.071,.109),steel,.015)


def duct(s):
    # Ducted impellers are hinged around the wing's root.
    with at((s*.514,0,0)):
        box((s*.059,.001,0),(.129,.217,.281),black,.012)
        shroud((s*.122,.034,.021),1.33,MARINE,'+ffb133',12,(0,0,-s*1.33))
        for j in (-1,1):
            box((s*.139,.027,j*.182),(.227,.307,.052),TEAL,.011)
            box((s*.167,.113,j*.207),(.136,.039,.017),GOLD,.005)
            beam((s*.143,.141,j*.186),(s*.142,.349,j*.266),.074,ivory,.043,.009)
            box((s*.145,.333,j*.261),(.083,.073,.067),GOLD,.009)


def siphon(s):
    # Copper plumbing and flared impellers work as water scoops.
    with at((s*.518,0,0)):
        hose([(s*.003,-.082,.117),(s*.119,-.082,.097),
              (s*.168,-.055,-.058),(s*.165,.133,-.123)],.071,brass,16)
        hose([(s*.042,.034,.079),(s*.124,.107,.132),(s*.196,.247,.088),
              (s*.202,.268,-.051)],.029,TEAL,14)
        shroud((s*.163,.181,-.124),1.176,TEAL,GLOW,7,(-.233,0,0))
        for j in range(4):
            x=s*(.212+.033*sin(j*.97))
            box((x,.045+j*.059,-.169),(.108,.042,.203),MARINE,.012,(.12,.18*s,0))
        ring((s*.163,.267,-.139),(0,1,-.22),.149,.013,brass)


def build(variant=0):
    if variant not in (0,1,2):
        raise ValueError("Pick a pilot variant from 0 through 2")
    i = variant
    with scenery():
        stage(i)
    actor = (jackal,kestrel,brine)[i]
    with at((-.476 if i==1 else -.714 if i==2 else -.679,-.18,0),
            (.228,-.392,-.172) if i==1 else (0,0,-.23 if i==2 else -.88)):
        actor(False)
    with scenery(), at((1.531 if i==1 else 1.24 if i==2 else 1.181,.241,0),(0,0,-2.289 if i==0 else -2.092)):
        controls()
        actor(True)
    VIEWS[:] = [((0,-6.6,2.3),(0,0,1.076 if i==1 else .942),42 if i==1 else 48 if i==2 else 51)]
