"""The Museum of Previous Selves. Preview tools/pv molter walk=0 --views 1 2."""
from math import sin, cos, pi
from random import Random
from studio import V, at, beam, box, rod, brass, light, steel, iron, paint, trim
from pilots import stroke, oval, lock
import merchant

DESIGN = {'walk': 0.0}
VIEWS = [((-.369,-5.251,.376),(-.069,-.775,1.891),18.2),
         ((-.662,-20.391,.427),(.108,-9.36,1.934),17.3)]
SUN = (-.021,-.981,.063)
SKY = ('257389','13233c','ffd596')
FOG = 30
DARK, MID, TIDE, VEIL, JADE = '161432','2d2040','165476','4796a4','7ce8c5'
WINE, RASPBERRY, FLESH, OCHRE = '68234f','a23a5d','ff7f53','cb6f21'
BONE, PEARL, GOLD, VIOLET, SHALE = 'eeb67d','ffedce','ffb543','71508d','29394d'
EMBER, GLINT, COLD = '+ff672a','+ffd965','+72fff9'
BOTH = (-1,1)


def scale_ring(p,size,c,turn=0):
    # Sloped nacre on old growth, with a thin opaline lip after each growth spurt.
    with at(p,(0,turn,0),size):
        stroke([(0,.17,-.7,.24,.212),(-.021,.081,-.39,.594,.353),
                (-.19,-.022,.018,.738,.504),(-.14,.073,.119,.719,.423),
                (.02,.145,.476,.267,.238)],c,n=19,samples=4,
               bands=((1.75,TIDE),(2,VEIL),(2.25,JADE),(2.5,PEARL),(3,VIOLET)))


def lens(p,r,roll,k):
    # Only the dark cells slide along the optical troughs.
    u = DESIGN['walk']
    # The oldest apertures have closed. Only a glint fits through most of the row.
    open_height=(.03,.396,.08,.594,.493,.091,.537,.023)[k]
    warm=k in (3,4,5)
    with at(p,(.276,roll,0),r):
        oval((0,0,0),(1.21,.57,1),DARK,n=16)
        oval((0,-.233,-.041),(1.117,.351,.841),OCHRE,n=16)
        oval((0,-.359,-.096),(1.046,.256,.766),'e25023' if warm else TIDE,n=26)
        oval((0,-.447,-.128),(.981,.191,.682),'+c54012' if warm else '+112659',n=24)
        oval((0,-.516,-.165),(.867,.147,.614),'+f17c19' if warm else '+2a7d91',n=26)
        oval((0,-.556,-.241),(.737,.136,.489),'+ffa82e' if warm else '+81b9c0',n=24)
        for j in range(29):
            t=j*2*pi/29
            rx=.793+.101*sin(j*5)
            a=(rx*cos(t),-.59,-.141+.699*rx*sin(t))
            b=(1.019*cos(t),-.487,-.111+.716*sin(t))
            rod(a,b,.017 if j%3 else .031,GOLD if warm else VEIL,5,.009)
        with at((.533*u-.119*p[0],-.682,-.286+.116*u),(.15,-.266,0)):
            oval((0,.014,0),(.404,.074,.528),'+fbb650' if warm else COLD,n=22)
            oval((0,0,0),(.324,.095,.484),DARK,n=20)
            oval((.102,-.093,.206),(.044,.026,.066),light,n=10)
            oval((-.034,-.106,-.117),(.057,.021,.217),light if warm else COLD,n=12)
        for s in BOTH:
            # The bright cell slips behind two offset lamellae.
            h=-.221+s*(.416+open_height*.64)
            offset=-.173*cos(k*2)
            stroke([(-1.583,-.061,h+.076,.039,.052),(-.866,-.826,h+offset,.393,.221),
                    (.092,-1.019,h,.453,.249),(.859,-.904,h-offset,.312,.21),
                    (1.582,-.416,h-.191,.026,.026)],
                   VIOLET,(0,0,1),n=14,samples=4,bands=((.75,TIDE),(1,MID),(1.5,TIDE),
                       (2.25,VEIL),(2.75,JADE),(3,VIOLET),(3.5,MID)))
            stroke([(-1.336,-.323,h+.028,.033),(-.804,-1.033,h+offset-s*.21,.074),
                    (.092,-1.204,h-s*.249,.064),(.894,-1.065,h-offset-s*.144,.042),
                    (1.503,-.516,h-.232,.015)],PEARL if s<0 else JADE,n=8,samples=4)
        stroke([(-1.341,-.267,-.089,.013),(-.504,-.584,-.768,.123),
                (.529,-.611,-.714,.084),(1.287,-.417,-.088,.021)],WINE,n=10,samples=4)
        stroke([(-1.36,-.301,-.021,.016),(-.606,-.448,.629,.141),
                (.306,-.446,.673,.191),(1.416,-.121,.221,.039)],TIDE,n=10,samples=3)


def living_relic(p,w,col=EMBER):
    with at(p,scale=w):
        # Captive seed, with six filaments boring through a brass lock.
        oval((0,0,.224),(.307,.313,.683),col,n=12)
        for k in range(6):
            with at(rot=(0,0,pi*k/3)):
                stroke([(0,0,-.273,.056),(0,.296,.032,.119),
                        (.182,.294,.587,.052),(.092,.059,1.212+.25*sin(k),.004)],
                       WINE if k%2 else VEIL,n=8,samples=2,bands=((2.5,PEARL),))
        for z,r,c in ((-.419,.332,iron),(-.301,.374,brass),(-.194,.317,steel)):
            rod((0,0,z),(0,0,z+.117),r,c,12)
        box((0,-.333,-.242),(.19,.11,.158),GOLD,.024)


def feeder(knots,size):
    # Overlapping chitin lips slide over a continuous strand of muscle.
    n=len(knots)-1
    widths=[size*(1-.84*i/n) for i in range(n+1)]
    stroke([(*p,w) for p,w in zip(knots,widths)],RASPBERRY,n=15,samples=4)
    for j,(a,b) in enumerate(zip(knots,knots[1:])):
        a,b=V(a),V(b)
        v=b-a
        w=widths[j]
        stroke([(*a.lerp(b,f),w*r,w*r*.829) for f,r in
                ((-.09,1.291),(.152,1.453),(.487,1.221),(.924,.693))],
               MID,n=18,samples=6,bands=((.333,VIOLET),(.5,TIDE),(.83,VEIL),(1.16,TIDE),
                   (1.5,MID),(1.667,TIDE),(2,VEIL),(2.16,JADE),(2.33,BONE),(2.667,MID)))
        unit=V(v).normalized()
        tangent=unit.cross(V((0,-1,.019))).normalized()
        normal=tangent.cross(unit)
        for k in range(5):
            t=.49+(k*.044)
            ridge=[]
            for i in range(8):
                angle=i*.328-1.099
                width=w*(1.211-.052*k)
                pt=a+t*v
                p0=pt+normal*width*cos(angle)+tangent*width*sin(angle)
                ridge.append((*p0,w*.031))
            stroke(ridge,JADE if k==0 else VEIL,n=6,samples=1)
        for k in range(5):
            t=.036+.171*k
            r=.093*w
            oval(a.lerp(b,t)+V((.021*w,-w*(1.249-.513*t),0)),(r,r,r*1.549),COLD if k==0 else GOLD,n=8)
        for s in BOTH:
            stroke([(*(a.lerp(b,t)+V((0,-w*u,s*.467*w))),.078*w)
                    for t,u in ((-.055,.8),(.174,1.221),(.551,1.025),(.936,.669))],
                   JADE if s==1 else BONE,n=7,samples=2)
        lock(a.lerp(b,.09),a+V((w*.71,-w*1.4,w*1.8))-.09*v,w*.406,
             BONE,bow=(0,-.026,0),bands=((1.5,GOLD),))
    with at(knots[-1],scale=size):
        for k in range(3):
            with at(rot=(0,0,2*pi*k/3)):
                stroke([(0,0,0,.162),(-.448,-.284,-.343,.127),(-.574,-.146,-.819,.094),
                        (-.314,.063,-1.22,.012)],JADE,n=9,samples=3,bands=((1.67,PEARL),))


def molter():
    # The centre of mass lives well to the right of the sensory ridge.
    stroke([(2.15,1.23,-.53,1.47,.962),(1.76,.474,.571,1.222,1.071),
            (1.186,.309,2.147,1.493,1.257),(.051,.117,3.049,1.504,1.156),
            (-1.139,.094,3.476,.988,.831),(-1.893,.617,4.427,.222,.251)],
           MID,n=30)
    # Ribbed abalone growth splays over the creature's heavy right-hand lobe.
    for j in range(15):
        t=j/14
        x=.517+.906*sin(pi*.978*t)
        z=.367+2.02*t
        y=-.844-.181*sin(t*pi)
        stroke([(x-.214,y-.021,z-.12,.043,.039),(x+.144,y-.177,z+.023,.147,.168),
                (x+.669,y-.084,z+.372,.217,.213),(x+1.142,y+.164,z+.643,.174,.114),
                (x+1.451,y+.793,z+1.063+.113*sin(j),.052,.041),
                (x+1.386,y+.811,z+1.217+.132*sin(j),.007,.006)],
               VIOLET,(0,0,1),n=15,samples=5,bands=((.41,MID),(.81,TIDE),(1.21,VEIL),
               (1.61,TIDE),(2,VIOLET),(2.41,VEIL),(3,JADE),(3.61,PEARL),(4,GOLD)))
        stroke([(x-.214,y-.032,z-.113,.013),(x+.174,y-.359,z-.016,.024),
                (x+.673,y-.301,z+.349,.019),(x+1.169,y+.062,z+.681,.009)],
               JADE,n=8,samples=3)
        for k in range(4):
            oval((x+.096+.063*k,y-.334,z-.006+.037*k),(.015,.029,.019),
                 COLD if k==1 else BONE,n=8)
    for j in range(12):
        t=j/11
        x=.376+.36*t
        z=.487+1.438*t
        stroke([(x,-1.107,z,.038),(x+.228,-1.239,z+.111,.123,.102),
                (x+.673,-1.208,z+.333,.067,.099),(x+1.212,-.769,z+.756,.015,.019)],
               VIOLET,(0,0,1),n=14,samples=5,bands=((.8,'9072ae'),(1.21,TIDE),(1.8,VEIL),(2.4,JADE)))
        for k in range(3):
            oval((x+.18+.066*k,-1.331,z+.131+.037*k),(.008,.012,.009),JADE,n=8)
    for j in range(9):
        t=j/8
        with at((1.89-1.453*t,.367,.411+2.529*t),(0,-.24-.363*t,0),1.126+.115*sin(4*t)):
            scale_ring((0,.111,0),1.751,MID if j%2 else TIDE)
    # Uneven basalt spires steepen towards the newest, thinnest edge.
    for j in range(15):
        t=j/14
        a=(-1.338+3.083*t,.268,3.427-.697*t)
        b=(-2.806+5.617*t,.043+1.313*t,
           3.611+1.789*sin(3.66*t)+.123*sin(18*t))
        lock(a,b,.446-.11*t,MID,(-.217,-.198,.216),flat=.89,
             bands=((1,TIDE),(1.6,VIOLET),(2,VEIL),(2.5,JADE)))
    # Suspended, exposed mantle under a slanting ridge.
    stroke([(-1.716,.077,3.638,.211),(-1.125,-.568,3.019,.849),
            (-.326,-.566,2.211,.871),(.466,-.363,1.872,.537),(.961,.131,1.943,.204)],
           WINE,across=(0,1,0),n=26)
    for i in range(17):
        t=i/16
        x=-1.492+1.941*t
        stride=.951+.192*sin(i*2.192)+.063*sin(.773*i)
        shift=.104*cos(i*.863)
        z=2.911-1.243*t+.039*sin(5*t)
        stroke([(x,-.799,z+.11,.159),(x-.071,-1.45,z-.127,.136),
                (x-.196+shift,-1.462+shift,z-.613*stride-.127*sin(6*t),.089),
                (x-.408+shift*1.786,-1.394+shift,z-.92*stride-.197*sin(5*t)-.093*sin(i),.012)],
               FLESH,n=18,samples=6,bands=((.83,'db5551'),(1.16,'ab3751'),(1.33,RASPBERRY),
                   (1.66,WINE),(2,'9c3a56'),(2.33,'d0564b'),(2.66,FLESH),(2.83,GOLD)))
        for j in range(4):
            p=(x-.076-.013*j,-1.638+.009*j,z-.198-.063*j)
            oval(p,(.014+.002*j,.029,.028),GOLD if j else EMBER,n=8)
        stroke([(x-.061,-1.421,z-.071,.024),(x-.117,-1.639,z-.169,.026),
                (x-.198+shift,-1.562+shift,z-.613*stride-.126*sin(6*t),.021),
                (x-.398+shift*1.719,-1.406+shift,z-.89*stride-.19*sin(5*t)-.093*sin(i),.004)],
               FLESH,n=8,samples=4,bands=((1.25,'f9714b'),(1.75,'b6475d'),(2.25,GOLD)))
        if not i%2:
            w=.016+.008*cos(i)
            h=1.097+.113*sin(4*t)+.21*sin(i)
            stroke([(x-.127,-1.421,z-.346,.028),(x-.295,-1.641,z-.696,.019),
                    (x-.477+shift,-1.625,z-h,.019),(x-.602,-1.207,z-h+.13,.005)],FLESH,n=8,samples=3,bands=((1.67,GOLD),))
            oval((x-.477+shift,-1.625,z-h),(w,w,w*1.52),GLINT,n=8)
    # Soft tendons spring from beneath the crust.
    for k in range(8):
        x=-1.57+.142*k
        z=2.872-.068*k
        stroke([(x,-1.207,z-.197,.018),(x-.326,-1.433,z-.43,.034),
                (x-.649-.229*cos(.166*k),-1.603,z-.563-.056*k,.018),
                (x-.796,-1.719,z-.694-.047*k,.011),(x-.848,-1.64,z-.757-.046*k,.004)],
               RASPBERRY,n=7,samples=3,bands=((1,FLESH),(2.33,BONE)))
        oval((x-.799,-1.719,z-.694-.047*k),(.017,.014,.021),GLINT,n=8)
    for j in range(13):
        t=j/12
        x=-1.857+2.912*t
        z=3.178-1.507*t
        y=-1.476+.061*cos(j)
        stroke([(x,y+.232,z+.326,.046),(x-.126,y,z+.043,.171,.122),
                (x-.217,y-.184,z-.121,.092,.083),
                (x-.34,y-.178,z-.261-.132*cos(j*2),.011)],
               VIOLET,(1,0,0),n=15,samples=4,bands=((1.25,TIDE),(1.75,VEIL),(2.25,JADE),(2.75,PEARL)))
        stroke([(x-.101,y-.127,z+.068,.014),(x-.136,y-.184,z-.043,.018),
                (x-.231,y-.258,z-.167,.011),(x-.34,y-.189,z-.261-.132*cos(j*2),.003)],
               JADE,n=7,samples=3,bands=((1,VEIL),(2,PEARL)))
        for v in range(3):
            oval((x-.076-v*.022,y-.179-v*.012,z+.056-v*.043),(.009,.011,.012),BONE,n=8)
    for k in range(17):
        t=k/16
        x=-1.498+2.738*t
        z=3.766-1.52*t
        y=-1.023+.068*cos(k*1.06)
        stroke([(x,y,z-.187,.071),(x-.248,y-.157,z+.148,.156),
                (x-.329,y-.193,z+.293+.127*sin(k*.784),.077),
                (x-.493,y-.069,z+.461+.166*sin(k*.787),.002)],
               TIDE,n=11,samples=4,bands=((1,VEIL),(1.5,VIOLET),(1.75,JADE),(2,PEARL),(2.75,GOLD)))
    for i in range(8):
        x=-1.496+.334*i
        z=3.361-.183*i-.115*sin(.4*i)
        lens((x,-1.579-.008*sin(.354*i),z-.035),(.086,.144,.183,.214,.197,.161,.143,.098)[i],.438,i)
    stroke([(-1.746,-1.339,3.552,.081),(-1.011,-1.353,3.017,.213),(-.481,-1.349,2.697,.253),
            (.384,-1.337,2.236,.218),(1.003,-1.304,2.011,.083)],DARK,n=24)
    for i in range(9):
        t=i/8
        x=-1.657+2.693*t
        z=3.782-1.483*t
        with at((x,-1.081,z),(.133,.599,.035),.737+.294*sin(pi*t)):
            stroke([(0,-.563,-.113,.091,.043),(.071,-.27,.041,.298,.191),
                    (-.079,.016,.389,.291,.372),(-.107,.366,.626,.21,.217),
                    (-.428,.373,1.086+.274*sin(i),.011,.007)],
                   MID, n=18,samples=6,bands=((.166,JADE),(.333,VEIL),(.833,TIDE),
                      (1.33,VIOLET),(1.66,TIDE),(2,MID),(2.33,VEIL),(2.66,JADE),(3,PEARL)))
            stroke([(0,-.579,-.123,.021),(.062,-.459,.178,.026),(-.081,-.306,.448,.036),
                    (-.112,.167,.688,.011)],JADE,n=8,samples=3)
            for j in range(4):
                with at((-.034+.055*j,-.486+.055*j,.066+.081*j),(.19,-.069,0)):
                    oval((0,0,0),(.021,.019,.035),COLD if j==0 else JADE,n=8)
            for off in BOTH:
                stroke([(.034*off,-.549,.073,.013),(.142*off,-.473,.226,.034),
                        (.145*off,-.422,.356,.017),(.012*off,-.303,.596,.006)],
                       BONE if off==1 else JADE,n=8,samples=4)
    # Mineral seams lead out towards the crown.
    for j in range(19):
        t=j/18
        x=-1.569+2.644*t
        z=3.729-1.478*t+.044*cos(2*j)
        length=.22+.147*sin(1.63*j)
        stroke([(x-.115,-1.36,z+.091,.019),(x+.027,-1.438,z+.213,.031),
                (x+.163,-1.409,z+length+.122,.018),(x+.189,-1.38,z+length+.181,.006)],
               TIDE,n=8,samples=3,bands=((.667,VEIL),(1.333,JADE),(1.667,'9aded1'),(2.333,PEARL)))
    feeder([(1.716,-.006,2.277),(2.372,-.546,2.834),(2.704,-1.246,2.417),
            (2.627,-1.535,1.632),(1.983,-1.706,1.096),(1.156,-1.705,.986),
            (.837,-1.674,.843)],.208)
    living_relic((.837,-1.685,.597),.188,COLD)
    feeder([(-1.196,-.124,2.413),(-2.349,-.46,2.838),(-2.811,-1.027,2.326),
            (-2.578,-1.313,1.479),(-1.965,-1.572,1.263),(-1.412,-1.627,.874),
            (-1.531,-1.695,.932)],.214)
    living_relic((-1.531,-1.692,.682),.243,EMBER)
    feeder([(.42,-.236,1.961),(.361,-.786,1.456),(-.066,-1.116,1.212),
            (-.71,-1.279,1.29),(-1.083,-1.51,.924),(-.949,-1.631,.701)],.147)


def counter():
    for j in range(4):
        x=2.928+j*.117
        width=.376-.052*j
        stroke([(-x,-.322,.186+j*.132,width,.16),(-1.767,-1.187,.057+j*.107,width,.086),
                (-.526,-1.357,.044+j*.084,width,.089),(.763,-1.338,.041+j*.085,width,.102),
                (2.164,-.987,.153+j*.171,width,.131),(x,.227,.33+j*.297,width,.174)],
               (MID,VIOLET,OCHRE,BONE)[j],across=(0,1,0),n=16)
    for s in BOTH:
        for j in range(5):
            living_relic((s*(.386+.308*j),-1.361+.046*j,.393+.023*j),
                         .145+.048*cos(5*j),EMBER if j%2 else COLD)
        merchant.crate((s*1.856,-1.458,.021),.371,paint)
        for j in range(3):
            merchant.bottle((s*(.898+.225*j),-1.735,.005),.219+.083*sin(2*j+s),trim if j else paint)
        for j in range(13):
            x=.769+.093*j
            y=-1.672+.144*x
            t=.081*cos(j*.396)+.241
            stroke([(s*x,y+.079,.381,.023),(s*x,y,.307,.039),(s*x,y-.016,t-.118,.032),
                    (s*(x-.041),y-.016,t-.172,.004)],VEIL,n=8,samples=3,
                    bands=((1.33,TIDE),(2.33,JADE)))
            if j%3==0:
                oval((s*x,y-.053,.296),(.014,.012,.014),GLINT,n=8)
        merchant.packs((s*2.491-.26,-1.063,.003),3,paint,trim)
    merchant.seller((0,-1.521,.015),1.323,trim,2)
    for s in BOTH:
        with at((s*2.144,-.927,.762),(0,0,-.403*s)):
            # Two shelves soldered between the fossil tines, including a raised vial rack.
            stroke([(-s*.358,-.069,-.213,.068,.099),(-s*.184,-.063,-.032,.203,.061),
                    (s*.18,-.097,-.045,.217,.048),(s*.761,.012,-.124,.086,.052)],
                   TIDE,(0,1,0),n=12)
            box((s*.191,-.063,-.033),(.765,.399,.063),BONE,.012)
            box((s*.469,.018,.311),(.754,.331,.067),VEIL,.012)
            for x in (.183,.795):
                beam((s*x,.116,-.155),(s*x,.116,.306),.052,brass,.041,.007)
            for j in range(7):
                box((s*(.174+.09*j),-.149,.318),(.058,.018,.014),GOLD if j%4 else GLINT,.003)
            merchant.radiator((0,-.089,0),paint if s>0 else trim,.266)
            merchant.crate((s*.266,.032,.001),.211,steel)
            living_relic((s*.276,.018,.415),.161,EMBER)
            for j in range(4):
                merchant.bottle((s*(.445+.103*j),.066,.349),.239,trim if j%2 else paint)
        stroke([(s*2.663,-.531,.738,.066,.091),(s*2.419,-.878,.918,.114,.071),
                (s*2.037,-1.097,.717,.203,.057),(s*1.817,-1.103,.543,.044,.053)],
               VEIL,across=(0,1,0),n=12)
        for j in range(21):
            x=.941+.062*j
            y=-1.739+.195*(x-.773)
            z=.002
            rod((s*x,y,z),(s*x,y,z+.016*(j%4+1)),.036,brass if j%4 else BONE,8)


def cradle(pos,scale,s,key):
    # Each ossified socket holds something small enough for the Diver to carry.
    with at(pos,rot=(0,.111*s,-.984*s),scale=scale):
        oval((0,.135,.038),(.883,.479,.734),MID,n=16)
        oval((0,-.112,.031),(.697,.317,.571),DARK,n=14)
        for n,(r,w,c) in enumerate(((.857,.127,TIDE),(.773,.099,VEIL),(.695,.046,BONE))):
            stroke([(.981*r*cos(t),-.279-.044*n,.816*r*sin(t),w*(1+.283*cos(5*t)))
                    for t in (j*pi/8 for j in range(17))],c,(0,1,0),n=8,samples=2)
        stroke([(-.806,-.316,-.026,.097,.078),(-.51,-.493,-.321,.31,.056),
                (.016,-.499,-.417,.42,.083),(.533,-.511,-.32,.31,.049),
                (.727,-.303,.133,.09,.073)],BONE,(0,1,0),n=10,samples=3)
        if key%4==0:
            merchant.crate((0,-.578,-.323),.723,paint)
        elif key%4==1:
            merchant.radiator((0,-.53,-.28),trim,.604)
        elif key%4==2:
            for j in (-1,0,1):
                merchant.bottle((.239*j,-.474,-.231),.444+.349*(j==0),paint if j==0 else trim)
        else:
            living_relic((0,-.564,-.103),.489,COLD if key%3==0 else EMBER)
        for j in range(3):
            oval((-.146+j*.146,-.922,-.386+.019*(j-1)**2),(.038,.047,.036),
                 GLINT if key%2 else COLD,n=8)
        box((.421,-.563,-.473),(.258,.082,.193),brass,.018,(0,-.212,0))
        box((.416,-.618,-.461),(.136,.059,.033),GLINT,.012,(0,-.212,0))


def husk(idx,depth,radius):
    with at((0,depth,0),scale=radius):
        # The leaning keel stays. The empty arches gradually change handedness.
        tilt=.106*sin(idx*1.23)
        spine=[(-1.119,.092,-.039,.23),(-1.001,.102,.296,.157),
               (-1.121,.066,.93,.19),(-.854+tilt,.033,1.216,.124),
               (-.449+tilt,.087,1.458+.109*cos(idx),.226),(-.124+tilt,.127,1.417,.139),
               (.189,.093,1.342+tilt,.153),(.611,.337,1.118,.119),(.761,.31,.684,.218),
               (.934,.33,.253,.113),(1.058,.181,-.105,.258)]
        for j in range(4):
            y=j*(.13+.052*cos(idx))
            with at((0,y,0)):
                stroke([(x+(.071 if j==1 else .023)*sin(z*7),u,z+.064*j,w*.934,w)
                        for x,u,z,w in spine],(TIDE,VIOLET,MID,SHALE)[j],(0,1,0),n=12,samples=4)
        for k in range(4):
            stroke([(x*(1-.017*k),u-w-.006-.009*sin(j),z-.031*k,w*(.187-.022*k))
                    for j,(x,u,z,w) in enumerate(spine)],(VIOLET,VEIL,BONE,PEARL)[k],
                   (0,1,0),n=7,samples=4)
        # Remnants of the sensory organs form a hollow sequence over the doorway.
        for j in range(9):
            t=j/8
            x=-.672+1.174*t+tilt
            z=1.379-.249*t+.079*sin(t*pi)
            w=.039+.063*sin(t*pi)
            with at((x,-.071,z),(0,.232,0),w):
                oval((0,0,0),(1.311,1,1.263),TIDE,n=10)
                oval((0,-.652,.021),(.839,.433,.891),DARK,n=10)
                if (idx+j)%4==1:
                    oval((0,-.951,.049),(.413,.217,.376),GLINT,n=8)
                else:
                    oval((0,-.981,-.419),(.49,.124,.063),BONE,n=8)
            if j%2==0:
                age=.119+.127*cos(j+idx)
                stroke([(x,-.028,z-.033,.048),(x-.047,-.012,z-.103,.036),
                        (x-.082,-.058,z-.131-age,.021),(x-.189,-.083,z-.199-age,.003)],
                       TIDE,n=7,samples=2,bands=((.5,VEIL),(1,JADE),(2,BONE)))
        for s in BOTH:
            for j in range(6):
                x=s*(.877+.048*j-.107*s)
                z=.06+.155*j
                stroke([(x-.016*s,-.012,z-.088,.022),(x,.047,z,.103),
                        (x-.103*s,.131,z+.119,.076),(x-.137*s,.624,z+.404,.014)],
                       MID,n=8,samples=3,bands=((.67,VEIL),(1.33,VIOLET),(2,TIDE),(2.67,JADE)))
            for j in range(3):
                x=s*(.837+.098*cos(j)-.113*s)
                z=.167+j*.271+.072*sin(idx+s)
                cradle((x,.047,z),.177,s,idx*2+j+s)
            # Suspended stem filaments line the side aisle.
            for k in range(7):
                x=s*(.669+.046*sin(k*1.171)-.137*s)
                z=.826+.13*sin(.341*k)
                h=.032+.269*(.5+.5*cos(k*3.8+idx))
                y=.335+.048*k
                stroke([(x+s*.096,y,z+.239,.007),(x+.008*s,y+.011,z+.101,.011),
                        (x,y,z-h+.061,.004),(x,y,z-h,.007)],TIDE,n=6,samples=3)
                oval((x,y,z-h),(.018,.019,.032),'+ab3111' if k%2 else '+e97721',n=10)
                oval((x,y-.004,z-h-.008),(.012,.016,.025),EMBER if k%2 else GLINT,n=10)
                oval((x,y-.011,z-h-.033),(.005,.006,.009),light,n=6)


def path():
    rng=Random(2939)
    # The exposed spine polishes to pearl where generations of customers have walked.
    for j in range(53):
        y=-21+j*.358
        w=.719+.166*cos(j*.23)
        shift=.18*sin(j*.28)
        if y>-2.5:
            continue
        stroke([(shift-1.29*w,y+.176,.007,.202,.05),(shift-.65*w,y,.022,.199,.037),
                (shift,y-.062,.018,.19,.041),(shift+.676*w,y-.016,.013,.188,.036),
                (shift+1.274*w,y+.156,.008,.201,.052)],SHALE if j%2 else '355167',
               across=(0,1,0),n=7,samples=2)
        for s in BOTH:
            x=s*.813*w+shift
            stroke([(x+.059*s,y-.13,.024,.031),(x,y,.038,.056),
                    (x+.042*s,y+.136,.029,.031)],VEIL if j%3 else GOLD,n=7,samples=2)
            if j%3==0:
                oval((x,y,.091),(.031,.044,.009),GLINT,n=8)
            if j%3==0 and y<-4.466:
                x=s*(w+.49)+shift
                h=rng.uniform(.09,.227)
                lock((x,y,.018),(x+.112*s,y+.147,h),.073,TIDE,
                     across=(0,1,0),flat=.68,bands=((1,VEIL),(1.5,BONE)))
    for i in range(1120):
        y=rng.uniform(-24,7)
        x=rng.uniform(-5.3,5.3)
        if y<-3.2 and abs(x)<.877:
            continue
        r=rng.uniform(.009,.092)
        box((x,y,0),(r,.861*r,.431*r),rng.choice((SHALE,'543b5a','6b7687',VIOLET)),0,(0,0,i))
    for i in range(402):
        y=rng.uniform(-20,-.218)
        x=rng.uniform(-3.41,3.41)
        z=rng.uniform(.05,4.42)
        if abs(x)<1.399 and y>-6.496:
            continue
        w=rng.uniform(.002,.011)
        oval((x,y,z),(w,w,w*1.689),rng.choice((EMBER,JADE,BONE,COLD)),n=6)


def museum(*, staged=True):
    if staged:
        box((0,0,-.161),(81,74,.318),SHALE)
    for i in range(6):
        husk(i,-18.292+2.434*i,1.899+.51*i)
    path()
    # Hollow growth behind the last discarded shell.
    if staged:
        box((0,11,3),(47,1.45,96),'134461')
    for j in range(10):
        h=.264*j
        stroke([(-6.312,3.387,.283,.262),(-4.088-h,4.13,4.11+h,.397),
                (-3.341,3.923,6.164+h,.239),(-.419,4.292,7.508+h,.553),
                (2.619,4.381,6.796+h,.612),(4.834+h,4.161,4.177+h,.613),
                (6.314,3.961,-.116,.291)],(TIDE,SHALE,MID,VEIL,SHALE)[j%5],
               n=12,samples=4)
    for side in BOTH:
        for k in range(6):
            z=.131+k*.937
            x=side*5.111
            stroke([(x,2.137,z-.757,.123),(x*.911,2.537,z-.115,.237),
                    (x*.531,2.627,z+.817,.121),(x*.168,2.914,z+1.41,.023)],
                   SHALE,n=12,samples=4,bands=((1.25,TIDE),(2,VEIL),(2.75,JADE)))
    for side in BOTH:
        for j in range(19):
            x=side*(1.265+.157*j)
            y=4.166+.412*sin(j*.637)
            z=3.923+.86*cos(j*.531)
            stroke([(x*.43,y,6.001+.337*sin(j*.48),.005),(x+.101*side,y+.731,5.349,.012),
                    (x+.311*side,y+.73,z,.016),(x+.272*side,y+.669,z-.345,.005)],
                   TIDE,n=7,samples=3)
            oval((x+.31*side,y+.73,z),(.031,.029,.076),COLD if j%4 else GLINT,n=8)
    for side in BOTH:
        for j in range(10):
            z=.151+j*.479
            x=side*(4.847-.163*j)
            stroke([(x,1.24,z-.441,.062),(.872*x,1.396,z-.201,.167),
                    (.717*x,1.763,z+.023,.016),(.663*x,2.017,z-.017,.002)],
                   TIDE,(0,0,1),n=12,samples=3,bands=((1.67,VEIL),(2,JADE),(2.67,PEARL)))
    for age in range(4):
        # Sinuous, empty channels in the next-to-last husk trace the same bend as the living back.
        with at((0,2.501,.143),scale=5.4):
            h=age*.059
            stroke([(-.981,-.015,.021,.005),(-.854,-.051,.588,.013),
                    (-.711,-.137,.854+h,.017),(-.53,-.11,1.154+h,.023),
                    (-.166,-.086,1.159+h,.026),(.367,-.142,.911+h,.031),
                    (.642,-.027,.583+h,.021),(.765,-.032,.314,.024),(.793,.033,.031,.008)],
                   (VEIL,JADE,VIOLET,TIDE)[age],n=12,samples=4)
    for k in range(17):
        t=k/16
        x=-3.63+7.469*t
        z=6.132-.782*t+.514*sin(t*pi+.537)-.25*cos(3*t)
        r=.109+.115*sin(t*pi)
        oval((x,1.937,z),(r*1.12,r*.87,r*1.03),TIDE,n=12)
        oval((x,1.836,z),(r*.72,r*.824,r*.731),DARK,n=10)
        lock((x,1.763,z-.051),(x-.361,1.621,z-.63-.287*cos(k)),r*.269,
             VEIL,(.099,-.082,0),bands=((1,TIDE),(2.25,JADE)))
    for i in range(3):
        with at((0,2.23+.7*i,0),rot=(0,-.036*i,0),scale=5.946+.376*i):
            stroke([(-1.113,.109,-.058,.153),(-.84,.064,.476,.168),
                    (-.637,.011,.811,.091),(-.471,.014,1.131,.164),(-.211,.113,1.257,.168),
                    (.131,.044,1.101,.175),(.718,.136,.714,.143),(.84,.121,.286,.098),
                    (.919,.328,-.248,.136)],(TIDE,VIOLET,MID)[i],n=14,samples=3)
            for j in range(17):
                x=-.764+.084*j
                z=.784+.259*cos(x*3.3)-x*.166
                stroke([(x,.037,z+.224,.066),(x-.047,.055,z+.128,.041),
                        (x-.167,.079,z-.12-.247*sin(j*.831),.014),
                        (x-.119,.148,z-.171-.238*sin(j*.831),.001)],VEIL,n=8,samples=3,
                       bands=((1,TIDE),(2,JADE),(2.34,MID)))
    for s in BOTH:
        if staged:
            box((s*11,-4,3),(1.1,33,96),DARK)
        for j in range(16):
            x=s*(.74+.55*j)
            y=6.105+.94*cos(j*1.43)
            h=4.9+2.883*sin(j+4*s)
            stroke([(x,y,-1,1.04),(x-.49,y+.318,h*.321,.809),(x+1.677,y+.107,h,.35),
                    (x+.618,y-1,h+2.076,.011)],'17203a' if j%3 else TIDE,n=10,samples=4)
            for k in range(4):
                p=(x+.06*k,y-1,.16+.41*k+.318*sin(j))
                oval(p,(.014+.011*k,.038,.026+.012*k),COLD,n=8)
            if j<8:
                x=s*(5.71+.897*cos(2.1*j))
                y=-1.371-j*2.548
                stroke([(x,y,-.591,1.714),(x+.391,y,1.114,.91),(x-.89,y+.847,3.029,1.016),
                        (x-1.37*s,y+.493,6.317,.028)],SHALE,n=11,samples=4)


def build(variant=0):
    museum()
    molter()
    counter()
    merchant.customer(1.07*DESIGN['walk'],-2.174,.003,step=DESIGN['walk'])
