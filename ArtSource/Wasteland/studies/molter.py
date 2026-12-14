"""The Museum of Previous Selves. Preview tools/pv molter walk=0 --views 1 2."""
from math import sin, cos, pi
from random import Random
from contextlib import nullcontext
from studio import V, at, part, socket, mesh, beam, box, rod, brass, light, steel, iron, paint, trim
from pilots import stroke, oval, lock
import merchant
import molter_grotto as grotto

DESIGN = {'walk': 0.0}
VIEWS = [((-.329,-5.712,.428),(-.069,-.775,1.973),17.94),
         ((-.376,-21.817,.472),(.054,-9.36,3.207),16.55),
         ((2.18,-4.257,.44),(-.399,-.888,1.714),19.2),
         ((.066,-2.281,.436),(.1,-10,1.796),18.4)]
SUN = (-.594,-.791,.997)
SKY = ('489bb9','246d97','ffe8be')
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


def lens(side, x, y, z, size, aperture, warm, index):
    # Nested cups follow the curve of the brow. The pupil slides under the lids.
    eye=2*index+int(side>0)
    # Keep the socket full-sized through a blink. Only the soft iris and
    # its two rims squeeze shut inside the cup.
    centre,rotation=(side*x,y,z),(0,-.18*side,.125*x*side)
    with at(centre,rotation,size):
        oval((0,.14,0),(1.19,.69,1.06),MID,n=20)
        oval((0,0,0),(1.12,.57,.95),DARK,n=20)
    with at(centre,rotation,size), part(f'eye{eye}'):
        oval((0,-.26,0),(.99,.38,.87),'bf411e' if warm else VEIL,n=24)
        oval((0,-.38,0),(.896,.306,.77),'+cc4309' if warm else '+2094ac',n=28)
        oval((0,-.496,-.035),(.724,.211,.657),'+e77e19' if warm else COLD,n=28)
        for j in range(36):
            t=j*2*pi/36
            r=.62+.087*sin(j*5)
            rod((r*cos(t),-.637,r*.88*sin(t)),(.91*cos(t),-.488,.79*sin(t)),
                .016 if j%3 else .029,OCHRE if warm else TIDE,5,.009)
        u=.366*DESIGN['walk']-.108*side
        pupil=(u,-.711+.12*u*u,-.112+.128*DESIGN['walk'])
        with part(f'pupil{eye}',pupil), at(pupil,(0,-.302,0)):
            oval((0,0,0),(.335,.085,.625),'+ffae39' if warm else COLD,n=18)
            oval((0,-.049,0),(.245,.086,.599),DARK,n=20)
            oval((.117,-.128,.219),(.073,.023,.095),light,n=10)
            oval((.038,-.142,.067),(.024,.014,.032),light,n=8)
            oval((-.119,-.123,-.279),(.031,.017,.104),GOLD,n=8)
        for s in BOTH:
            # Brow and cheek meet at both corners, protecting the lens.
            h=s*aperture-.061
            stroke([(-1.27,-.19,-.089,.093),(-.79,-.606,.79*h,.223,.19),
                    (-.046,-.698,h,.251,.254),(.77,-.59,.88*h,.243,.208),
                    (1.281,-.15,.059,.066)],TIDE,(0,0,1),n=14,samples=5,
                   bands=((.6,VEIL),(1.2,JADE),(1.6,TIDE),(2.4,VEIL),(3,MID)))
            stroke([(-1.14,-.465,-.061,.018),(-.73,-.872,.78*h,.064),
                    (-.02,-.957,h,.066),(.76,-.859,.86*h,.05),
                    (1.15,-.383,.089,.014)],PEARL if s<0 else BONE,n=8,samples=4)


def nacre(p,rot,width,height,lean,old=False,light=None):
    # Fluted mantle plate. Both faces, the chipped rim and the midrib share
    # one profile so the pearl stays attached around the curled outer edge.
    def shell(u,t,back=0):
        belly=sin(pi*(.16+.79*t))
        edge=1-u*u
        x=width*(u*(.22+.78*belly)+lean*t*t)
        z=height*t*(1-.144*u*u+.031*cos(3*pi*u))
        y=width*(.326*u*u+.176*t*t-.39*belly-.073*edge*cos(3*pi*u)+back*(.12+.26*edge*belly))
        return x,y,z

    with at(p,rot):
        palette=(MID,'20466a','1e6485',VEIL,'65c5b5','9ef5c7',PEARL,BONE)
        if old:
            palette=(DARK,MID,'463361','714876','af695d',BONE,PEARL,GOLD)
        rows=(0,.18,.331,.477,.544,.612,.684,.762,.823,.931,1)
        verts=[]
        groups={}
        n=16
        def index(i,j,back=0):
            return (back*len(rows)+j)*(n+1)+i
        for b in (0,1):
            for j,t in enumerate(rows):
                for i in range(n+1):
                    verts.append(shell(2*i/n-1,t,b))
                    if not i or not j:
                        continue
                    q=index(i-1,j-1,b)
                    face=(q,q+1,q+n+2,q+n+1)
                    c=palette[(0,1,2,3,2,3,4,5,6,7)[j-1]]
                    groups.setdefault((TIDE if not old else MID) if b else c,[]).append(face[::-1] if b else face)
        edge=[index(i,0) for i in range(n)]+[index(n,j) for j in range(len(rows)-1)]
        edge+=[index(i,len(rows)-1) for i in range(n,0,-1)]+[index(0,j) for j in range(len(rows)-1,0,-1)]
        d=index(0,0,1)
        groups.setdefault(BONE,[]).extend((a,a+d,b+d,b) for a,b in zip(edge,edge[1:]+edge[:1]))
        for color,faces in groups.items():
            mesh(verts,faces,color)
        # Bands of pin-sized mineral inclusions follow the growth edge.
        if width<.4 and height>.6:
            for i in range(5):
                u=(i-2)*.337
                r=width*(.039 if i%2 else .027)
                oval(shell(u,.677+.026*cos(5*u)),(r,r*1.19,r*1.54),PEARL if i else JADE,n=8)
        for u in (-.66,0,.66):
            stroke([(*shell(u,t),width*w) for t,w in ((.06,.018),(.32,.06),(.57,.043),(.89,.009))],
                   VEIL if u else BONE,n=7,samples=3,bands=((2,JADE if u else PEARL),))
        if light:
            light.crown(shell,width,height,lean,old)


def mask(light=None):
    # Keep the sensory band low enough to see from the counter. Its far end
    # curls away from the customer, leaving room for the presenting claw.
    with at((-.26,-1.054,2.005),(.334,.312,0)):
        stroke([(-1.71,.54,.06,.102,.164),(-1.19,.273,.084,.558,.623),
                (0,.128,.129,.756,.64),(1.12,.304,.066,.578,.551),
                (1.58,.543,.171,.129,.106)],TIDE,(0,0,1),n=28)
        stroke([(-1.59,.182,.19,.078),(-.945,-.177,.048,.25),
                (0,-.259,.01,.393),(.946,-.163,.085,.247),
                (1.507,.154,.176,.08)],DARK,(0,0,1),n=24)
        # Paired fans open outwards. The younger shell is still jade at the base.
        for s in BOTH:
            for j,(x,h,r) in enumerate(((1.13,1.12,1.17),(.97,1.39,.82),(.773,1.46,.49),(.434,1.19,.28))):
                hinge=(s*x,-.201+.034*j,.23)
                with part(f'fan{2*(3-j)+int(s>0)}',hinge):
                    nacre(hinge,(.277,s*r,-.195*s),.381,h+.11*s,.33*s,old=j==0,light=light)
            for j in range(4):
                x=.288+.324*j
                nacre((s*x,-.497+.119*j,.371-.021*j),(.231,s*(.34+.16*j),.07*s),
                      .271-.021*j,.71+.106*sin(3*j+1.5),s*.19,light=light)
            for j in range(3):
                # Paired chin tusks tucked into deep red collars.
                with at((s*(.313+.403*j),-.305+.116*j,-.297+.094*j),(0,-.207*s*j,0),1-.13*j):
                    stroke([(0,.27,.22,.197),(.02,-.063,-.093,.226),
                            (.058*s,-.196,-.248,.143),(.017*s,-.317,-.481,.072),
                            (-.096*s,-.392,-.592,.006)],WINE,n=17,samples=5,
                           bands=((.8,'b33d48'),(1.4,FLESH),(1.8,OCHRE),(2,BONE),(2.8,PEARL)))
                    for k in range(3):
                        oval(((.029+.047*k)*s,-.27+.017*k,-.097-.015*k),
                             (.015,.019,.017),BONE if k else GOLD,n=8)
                    stroke([(-.07*s,-.242,-.05,.015),(.026*s,-.308,-.179,.042),
                            (.039*s,-.337,-.32,.01)],GOLD,n=8,samples=3)
            lens(s,.359,-.471,0,.302,.679,True,0)
            lens(s,.892,-.357,.027,.182,.625,False,1)
            lens(s,1.248,-.11,.084,.157,.432,False,2)
            lens(s,1.502,.057,.189,.126,.231,False,3)
            # The brow sweeps up and away instead of following the shell behind.
            stroke([(s*.011,-.504,.28,.066),(s*.33,-.632,.423,.144,.137),
                    (s*.775,-.516,.363,.119,.174),(s*1.261,-.211,.424,.14,.113),
                    (s*1.866,.02,.833,.015)],BONE,(0,0,1),n=16,samples=5,
                   bands=((.6,PEARL),(1.4,BONE),(2,GOLD),(2.4,FLESH),(3,BONE),(3.4,PEARL)))
            stroke([(s*.093,-.643,.32,.016),(s*.414,-.755,.427,.029),
                    (s*.896,-.601,.356,.02),(s*1.32,-.306,.475,.031),
                    (s*1.83,-.005,.813,.006)],PEARL,n=9,samples=4,bands=((1.5,GOLD),(2.75,BONE)))
            for k in range(5):
                x=.737+.124*k
                oval((s*x,-.691+.065*k,.348+.003*k*k),(.032,.027,.029),
                     GLINT if k==0 else DARK,n=10)
        nacre((0,-.517,.282),(.29,0,0),.347,1.316,.115,old=True,light=light)
        stroke([(0,-.407,1.031,.013),(.031,-.702,.686,.105),
                (0,-.819,.328,.115),(-.025,-.813,.054,.026)],OCHRE,n=14,samples=4,
               bands=((.75,GOLD),(1.5,PEARL),(2.25,BONE)))
        # Parted clusters of pliant corals. The longest curls frame
        # the dark underjaw instead of hiding it under a row of spikes.
        for s in BOTH:
            for j in range(5):
                x=.279+.209*j
                h=.807+.145*sin(j*2.29)+.067*s
                reach=.225+.154*j
                # The long fringe on the ribbed cheek curls out past its gills.
                curl=(0,0,-6,-24,-27)[j] if s>0 else 0
                with at((s*x,-.032+.049*j,-.334+.054*j),(curl*pi/180,0,0)), part(f'feeler{2*j+int(s>0)}'):
                    stroke([(0,.234,.41,.164),(.033*s,-.075,.014,.148),
                            (s*reach*.6,-.209,-.464*h,.106),(s*reach,-.17,-.838*h,.058),
                            (s*(reach-.261),-.077,-h,.008)],WINE,n=14,samples=5,
                           bands=((.8,RASPBERRY),(1.6,'de4850'),(2.4,FLESH),(3.2,GOLD),(3.8,BONE)))
                    stroke([(s*.059,-.195,-.03,.011),(s*reach*.6,-.313,-.464*h,.024),
                            (s*reach,-.224,-.838*h,.013),(s*(reach-.261),-.084,-h,.003)],
                           FLESH,n=7,samples=3,bands=((1.333,BONE),))
            with at((s*1.27,.093,-.04),(-17*pi/180 if s>0 else 0,0,0)), part(f'lure{int(s>0)}'):
                for k in range(3):
                    with at((s*(-.09+.084*k),0,-.083+.062*k)):
                        tip=(s*(.148+.235*k),-.434,-.853+.126*k)
                        stroke([(0,.26,.26,.043),(s*.43,-.091,.02,.067),
                                (s*(.632+.149*k),-.29,-.446+.117*k,.032),
                                (*tip,.01)],WINE,n=10,samples=5,bands=((1,RASPBERRY),(1.6,FLESH),(2.4,BONE)))
                        oval(tip,(.039,.033,.059),GLINT,n=10)


def living_relic(p,w,col=EMBER,growth=.68,opens=False):
    with at(p,scale=w):
        # Captive seed, with six filaments boring through a brass lock.
        oval((0,0,.224),(.311,.32,.584),col,n=12)
        for k in range(6):
            with at(rot=(0,0,pi*k/3)), part(f'petal{k}',(0,0,-.273)) if opens else nullcontext():
                stroke([(0,0,-.273,.056),(0,.296,.032,.119),
                        (.182,.299,.587,.052),(.092,.062+growth**3*.27,.766+growth*(.407+.16*sin(k)),.004)],
                       WINE if k%2 else VEIL,n=10,samples=4,bands=((1.5,TIDE),(2,JADE),(2.5,PEARL)))
        for z,r,c in ((-.419,.332,iron),(-.301,.374,brass),(-.194,.317,steel)):
            rod((0,0,z),(0,0,z+.117),r,c,12)
        if w>.3:
            for j in range(8):
                with at(rot=(0,0,j*pi/4)):
                    box((0,-.333,-.242),(.169,.118,.176),OCHRE,.018)
                    box((0,-.397,-.231),(.072,.019,.04),col,.004)
                    stroke([(0,-.336,-.131,.013),(-.056,-.3,.095,.026),
                            (.028,-.314,.357,.017),(.133,-.234,.485,.005)],
                           BONE,n=7,samples=3,bands=((1.33,PEARL),))
        else:
            box((0,-.333,-.242),(.19,.11,.158),GOLD,.024)


def feeder(knots,size,light=None,start=0,end=None):
    # Overlapping chitin lips slide over a continuous strand of muscle.
    n=len(knots)-1
    widths=[size*(1-.75*i/n) for i in range(n+1)]
    # Each hinged section owns the muscle up to the next overlapping cuff.
    if end is None:
        end=n
    stroke([(*knots[i],widths[i]) for i in range(start,end+1)],RASPBERRY,n=15,samples=4)
    for j in range(start,end):
        a,b=knots[j:j+2]
        a,b=V(a),V(b)
        v=b-a
        w=widths[j]
        unit=v.normalized()
        tangent=unit.cross(V((0,-1,.019))).normalized()
        normal=tangent.cross(unit)
        # Use one ellipse and one segment frame for shell, stripes and ports.
        # World-aligned rings lift off as the wrist turns toward the customer.
        profile=((-.09,1.291),(.152,1.453),(.487,1.221),(.924,.693))
        flat=.829
        stroke([(*a.lerp(b,f),w*r,w*r*flat) for f,r in profile],
               TIDE,normal,n=18,samples=6,bands=((.333,VEIL),(.5,JADE),(.83,VEIL),(1.16,TIDE),
                   (1.5,MID),(1.667,TIDE),(2,BONE),(2.16,PEARL),(2.33,BONE),(2.667,OCHRE)))

        def surface(t,r,angle):
            return a+t*v+(normal*cos(angle)+tangent*(flat*sin(angle)))*(w*r*.988)
        for k in range(3):
            t=.487+k*.064
            radius=1.221-k*.078
            stroke([(*surface(t,radius,(i-3)*pi/9),w*.038) for i in range(7)],
                   JADE if k==0 else VEIL,n=6,samples=1)
        for k,(t,radius) in enumerate(profile):
            r=.083*w
            oval(surface(t,radius,0),(r,r,r*1.2),COLD if k==1 else GOLD,n=8)
        for s in BOTH:
            stroke([(*surface(t,r,s*pi/9),w*.049) for t,r in profile],
                   JADE if s==1 else BONE,n=7,samples=6)
        if light:
            light.limb(surface,w,j)
        lock(a.lerp(b,.09),a+V((w*.71,-w*1.4,w*1.8))-.09*v,w*.406,
             BONE,bow=(0,-.026,0),bands=((1.5,GOLD),))
    if end<n:
        return
    with at(knots[-1],scale=size):
        for k in range(3):
            with at(rot=(0,0,2*pi*k/3)):
                stroke([(0,0,0,.162),(-.448,-.284,-.343,.127),(-.574,-.146,-.819,.094),
                        (-.314,.063,-1.22,.012)],JADE,n=9,samples=3,bands=((1.67,PEARL),))


def molter(light=None):
    # The plinth, stock and previous shells are separate from the living animal.
    with part('mantle',(1.46,.42,.19)):
        carapace(light)
        # Layered throat between the mantle and the mobile mask. The broad rear
        # flanges stay embedded when the throat telescopes towards a visitor.
        with part('throat',(-.15,-.51,2.22)):
            stroke([(.19,.093,2.41,.77,.74),(-.12,-.581,2.265,.847,.724),
                    (-.194,-1.21,2.179,.66,.478),(-.26,-1.689,2.109,.514,.386)],
                   MID,(1,0,0),n=26,samples=5,bands=((1.12,TIDE),(1.51,VIOLET),(2.61,DARK)))
            for j in range(5):
                with at((-.184-.016*j,-.727-.153*j,2.22-.018*j),(.116,.159,0)):
                    oval((0,0,0),(.839-.058*j,.219,.635-.047*j),TIDE if j%2 else MID,n=24)
        with at((-.057,-.432,.135)), part('face',(-.26,-.91,2.005)):
            mask(light)
            siphon()
        arms(light)


def carapace(light):
    # The centre of mass lives well to the right of the sensory ridge.
    stroke([(2.15,1.23,-.53,1.47,.962),(1.76,.474,.571,1.222,1.071),
            (1.186,.461,2.147,1.463,1.231),(.051,.281,3.049,1.421,1.131),
            (-1.139,.094,3.476,.988,.831),(-1.893,.617,4.427,.222,.251)],
           MID,n=48,samples=9)
    # Overlapping scutes on the nape. These continue over the hump so the
    # crown and abalone are joined even when seen from a pack above him.
    for j in range(10):
        t=j/9
        x=-1.81+2.62*t
        bend=.24*sin(3*t+.09)
        h=3.64-.84*t
        edge=-.86+.41*(1-t)**5
        stroke([(x+.25,edge+.417,h-.52,.091,.08),
                (x+.04,edge-.017,h-.166,.262,.121),
                (x-.07,edge-.038,h+.264,.241,.136),
                (x-bend,edge+.163,h+.643,.326,.143),
                (x-.219,edge+.654,h+1.24,.219,.139),
                (x-.181,edge+1.63,h+1.05,.041,.029)],
               TIDE,n=16,samples=5,bands=((.62,MID),(1.22,'343663'),(2.21,TIDE),
               (2.64,VEIL),(3.24,JADE),(3.62,VEIL),(4,VIOLET),(4.6,MID)))
        stroke([(x+.122,edge-.076,h-.29,.004),(x+.023,edge-.15,h-.047,.027),
                (x-.093,edge-.167,h+.217,.023),(x-bend,edge+.018,h+.656,.034),
                (x-.234,edge+.543,h+1.163,.003)],
               grotto.IRIS,n=8,samples=5,bands=((1.2,grotto.SEA),(2.8,grotto.ICE),(3.6,grotto.SEA)))
        for i in range(3):
            oval((x+.101-.026*i,edge-.149,h+.009+.089*i),
                 (.014,.017,.027),JADE if i==0 else grotto.ICE,n=8)
    # Ribbed abalone growth splays over the creature's heavy right-hand lobe.
    # Keep overlapping plates together in small banks. Their hinge is at
    # the buried end. Open an arc for the temple near the top of each bank.
    for bank in range(5):
        with part(f'rib{bank}',(1.87,.264,.94+.38*bank)):
            for j in range(3*bank,3*bank+3):
                rib(j,light)
    for bank in range(6):
        with part(f'gill{bank}',(1.78,-.73,.97+.24*bank)):
            for j in (2*bank,2*bank+1):
                gill(j,light)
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


def rib(j,light):
    t=j/14
    x=.643+.806*sin(pi*.978*t)+.47*t*t
    z=.367+2.02*t
    y=-.707-.123*sin(t*pi)+.382*t*t
    stroke([(x-.214,y-.021,z-.12,.043,.039),(x+.144,y-.177,z+.023,.147,.168),
            (x+.669,y-.084,z+.372,.217,.213),(x+1.142,y+.164,z+.643,.174,.114),
            (x+1.451,y+.793,z+1.063+.113*sin(j),.052,.041),
            (x+1.386,y+.811,z+1.217+.132*sin(j),.007,.006)],
           VIOLET,(0,0,1),n=15,samples=5,bands=((.41,MID),(.81,TIDE),(1.21,VEIL),
           (1.61,TIDE),(2,VIOLET),(2.41,VEIL),(3,JADE),(3.61,PEARL),(4,GOLD)))
    if light:
        light.rib(j,x,y,z)
    stroke([(x-.214,y-.032,z-.113,.013),(x+.174,y-.359,z-.016,.024),
            (x+.673,y-.301,z+.349,.019),(x+1.169,y+.062,z+.681,.009)],
           JADE,n=8,samples=3)
    for k in range(4):
        oval((x+.096+.063*k,y-.334,z-.006+.037*k),(.015,.029,.019),
             COLD if k==1 else BONE,n=8)


def gill(j,light):
    t=j/11
    x=.42+.375*t+.49*t*t
    z=.487+1.213*t
    with at((0,.226+.34*t*t,0)):
        stroke([(x,-1.107,z,.038),(x+.228,-1.239,z+.111,.123,.102),
                (x+.673,-1.208,z+.333,.067,.099),(x+1.212,-.769,z+.756,.015,.019)],
               VIOLET,(0,0,1),n=14,samples=5,bands=((.8,'9072ae'),(1.21,TIDE),(1.8,VEIL),(2.4,JADE)))
        if light:
            light.gill(j,x,z)
        for k in range(3):
            oval((x+.18+.066*k,-1.331,z+.131+.037*k),(.008,.012,.009),JADE,n=8)


def siphon():
    # Both ends are sockets. The curved strand stretches between the throat
    # and the brass ferrule as the other hand turns the blue seed.
    with part('cord',(-.476,-1.039,1.83)):
        stroke([(-.476,-1.039,1.83,.098),(-.585,-1.176,1.309,.068),
                (-.625,-1.416,.793,.048),(-.827,-1.621,.506,.039),
                (-1.053,-1.687,.498,.029)],WINE,n=14,samples=6,
               bands=((.83,RASPBERRY),(1.5,FLESH),(2.66,GOLD)))
        stroke([(-.59,-1.235,1.295,.01),(-.658,-1.509,.721,.012),
                (-.84,-1.667,.539,.012),(-1.053,-1.722,.498,.007)],EMBER,n=7,samples=5)
        socket('tap',(-1.053,-1.687,.498))


def arms(light):
    # One arm tends the second tray. The outside elbow of the presenting
    # arm rises free of the body. Its three fingers cup a living seed by its cap.
    arm=[(1.716,-.006,2.277),(2.42,-.456,2.826),(3.15,-.767,2.42),
         (3.214,-1.047,1.926),(2.783,-1.27,1.57),(2.122,-1.449,1.446),
         (1.87,-1.61,1.169)]
    with part('amberShoulder',arm[0]):
        feeder(arm,.24,light,end=3)
        with part('offer',arm[3]):
            feeder(arm,.24,light,start=3,end=5)
            with part('wrist',arm[5]):
                feeder(arm,.24,light,start=5)
                with part('seed',arm[6]):
                    living_relic((1.87,-1.61,.903),.271,EMBER,opens=True)

    # Lower the wrist and curl the hand around the front of the jaw.
    blue=[(-1.356,-.065,2.482),(-2.525,-.449,2.977),(-3.191,-.762,2.624),
          (-3.236,-1.018,1.786),(-2.733,-1.441,1.273),(-2.025,-1.788,1.148),
          (-1.437,-2.057,1.141),(-1.108,-2.138,1.125)]
    with part('blueShoulder',blue[0]):
        feeder(blue,.303,light,end=3)
        with part('blueElbow',blue[3]):
            feeder(blue,.303,light,start=3,end=5)
            with part('blueWrist',blue[5]):
                feeder(blue,.303,light,start=5)
                with at((-.17,-.292,.03)):
                    for s in BOTH:
                        stroke([(-.94,-1.849,1.136,.033),(-.94+s*.147,-1.87,1.006,.069,.051),
                                (-.94+s*.183,-1.913,.871,.038),(-.94+s*.139,-1.96,.795,.006)],
                               TIDE,n=11,samples=4,bands=((.75,VEIL),(1.5,JADE),(2,BONE),(2.5,PEARL)))
                    living_relic((-.94,-1.846,.718),.372,COLD,1)
                    socket('ferrule',(-.94,-1.827,.603))

    small=[(1.262,-.50,1.691),(1.994,-.913,1.33),(2.216,-1.185,.876),
           (1.851,-1.475,.824),(1.49,-1.504,.716)]
    with part('sorter',small[0]):
        feeder(small,.147,light,end=2)
        with part('hand',small[2]):
            feeder(small,.147,light,start=2)
            socket('fingertip',small[-1])


def counter():
    for j in range(4):
        x=2.928+j*.117
        width=.376-.052*j
        stroke([(-x,-.322,.186+j*.132,width,.16),(-1.767,-1.187,.057+j*.107,width,.086),
                (-.526,-1.357,.044+j*.084,width,.089),(.763,-1.338,.041+j*.085,width,.102),
                (2.164,-.987,.153+j*.171,width,.131),(x,.227,.33+j*.297,width,.174)],
               (MID,VIOLET,OCHRE,BONE)[j],across=(0,1,0),n=16)
    for s in BOTH:
        for j in range(2):
            living_relic((s*(1.358+.249*j),-1.294,.444+.044*j),.152+.043*j,
                         EMBER if j else COLD)
        merchant.crate((s*1.856,-1.458,.021),.371,paint)
        merchant.bottle((s*1.539,-1.532,.005),.23,trim)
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
    merchant.seller((-.309,-1.553,.015),1.237,trim,2)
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
        # Armoured feet fix the till and the two arms of the counter to the sand.
        for j in range(3):
            x=.809+j*.582
            with at((s*x,-1.519+.144*x,0),(0,0,.151*s)):
                stroke([(0,.078,-.081,.163),(0,0,.039,.18),
                        (-s*.053,.012,.186,.118),(0,.153,.361,.06)],
                       TIDE,n=13,samples=4,bands=((.75,VEIL),(1,JADE),(1.25,VEIL),(2,TIDE)))
                box((0,-.144,.089),(.146,.061,.078),brass,.013)
                box((0,-.178,.09),(.067,.012,.028),BONE,.003)
        for j in range(11):
            x=.941+.112*j
            y=-1.739+.195*(x-.773)
            z=.002
            rod((s*x,y,z),(s*x,y,z+.016*(j%4+1)),.036,brass if j%4 else BONE,8)


def cradle(pos,scale,s,key,idx):
    # Each ossified socket holds something small enough for the Diver to carry.
    with at(pos,rot=(0,.111*s,-.66*s),scale=scale):
        oval((0,.135,.038),(.883,.479,.734),MID,n=16)
        oval((0,-.112,.031),(.697,.317,.571),DARK,n=14)
        for n,(r,w,c) in enumerate(((.857,.127,TIDE),(.773,.099,VEIL),(.695,.046,BONE))):
            stroke([(.981*r*cos(t),-.279-.044*n,.816*r*sin(t),w*(1+.283*cos(5*t)))
                    for t in (j*pi/8 for j in range(17))],c,(0,1,0),n=8,samples=2)
        stroke([(-.806,-.316,-.026,.097,.078),(-.51,-.493,-.321,.31,.056),
                (.016,-.499,-.417,.42,.083),(.533,-.511,-.32,.31,.049),
                (.727,-.303,.133,.09,.073)],BONE,(0,1,0),n=10,samples=3)
        if key is None:
            growth=idx/5
            living_relic((0,-.564,-.135),.534,('+b93412',EMBER,'+ffb637',GLINT,'+95efd6',COLD)[idx],growth)
            for k in range(4):
                with at((0,-.564,-.26),(0,0,pi*k/2)):
                    stroke([(0,0,-.11,.125),(.047,-.184,.116,.14),(.02,-.206-growth*.09,.19,.098),
                            (0,-.07-.417*growth,.557-growth*.261,.007)],
                           TIDE,n=10,samples=3,bands=((1,VEIL),(1.667,JADE),(2.333,PEARL)))
        elif key==0:
            merchant.crate((0,-.578,-.323),.723,paint)
        elif key==1:
            merchant.radiator((0,-.53,-.28),trim,.604)
        else:
            for j in (-1,0,1):
                merchant.bottle((.239*j,-.521,-.231),.444+.349*(j==0),paint if j==0 else trim)
        box((.421,-.563,-.473),(.258,.082,.193),brass,.018,(0,-.212,0))
        box((.416,-.618,-.461),(.136,.059,.033),GLINT,.012,(0,-.212,0))


def exhibit(idx,depth,radius,side):
    # Shells get bigger. The things a customer can take always stay in reach.
    # A cheek bone curls in to meet the same brass plug seen in the living claw.
    s=side
    x=s*(1.42+.128*sin(2*idx+s))
    y=depth-.267*radius
    h=.441+.047*cos(idx)+(.051 if s==1 else 0)
    for j in range(2):
        stroke([(s*radius*.94,depth,.59*radius,.07*radius),
                (s*radius*.88,depth-.116*radius,.167*radius,.133*radius),
                (x+s*.309,y+.194,.14+j*.158,.214-j*.11),
                (x+.072*s,y+.158,h-.117+j*.162,.086),
                (x-.183*s,y+.092,h+.124*j,.031)],TIDE,(0,1,0),n=13,samples=4,
               bands=((.5,MID),(1,TIDE),(1.75,VEIL),(2,JADE),(2.5,BONE),(3,PEARL)))
    seed=s==(1 if idx%2 else -1)
    cradle((x,y,h),.418,s,None if seed else (0,2,1,0,1,2)[idx],idx)
    # Count the brass teeth on the sill to tell the order of the shells.
    with at((x,y,h),(0,.111*s,-.66*s)):
        for j in range(idx+1):
            u=-.128+.047*j
            box((u,-.369,-.194+.02*(u/.128)**2),(.027,.039,.051),GOLD,.004)


def husk(idx,depth,radius):
    with at((0,depth,0),scale=radius):
        tilt=.115*sin(idx*1.23)
        spine=[(-1.119,.092,-.039,.23),(-1.001,.102,.296,.157),
               (-1.121,.066,.93,.19),(-.854+tilt,.033,1.216,.124),
               (-.449+tilt,.087,1.458+.109*cos(idx),.226),(-.124+tilt,.127,1.417,.139),
               (.189,.093,1.342+tilt,.153),(.611,.337,1.118,.119),(.79,.31,.684,.218),
               (.934,.33,.253,.113),(1.058,.181,-.105,.258)]
        # Growth lines wrap the back of each arch too. A young shell near
        # the trader still has its blue edge. Older ones bleach to ivory.
        for j in range(3):
            y=j*(.117+.031*cos(idx))
            with at((0,y,0)):
                stroke([(x+(.051 if j==1 else .023)*sin(z*7),u,z+.059*j,w*.934,w)
                        for x,u,z,w in spine],(TIDE,MID,'316d82')[j],(0,1,0),n=15,samples=4)
        for k,color in enumerate((VIOLET,grotto.SEA,BONE if idx<4 else JADE,PEARL)):
            stroke([(x*(1-.019*k),u-w-.006-.009*sin(j),z-.029*k,w*(.238-.028*k))
                    for j,(x,u,z,w) in enumerate(spine)],color,(0,1,0),n=9,samples=4)
        for k,color in enumerate((VEIL,grotto.IRIS,BONE)):
            stroke([(x*(1-.019*k),u+.203+.062*cos(idx)+w,z+.119-.039*k,w*(.211-.021*k))
                    for x,u,z,w in spine],color,(0,1,0),n=8,samples=4)
        # The old shells keep their chemistry, even on the side facing
        # the exit. A capillary runs along each arch and into the teeth.
        for back in BOTH:
            offset=.203+.062*cos(idx) if back>0 else 0
            def lip(x,y,z,w):
                return x*.977,y+back*(w*1.195+.011)+offset,z-.059+(.08 if back>0 else 0)
            stroke([(*lip(x,y,z,w),.013+.041*w) for x,y,z,w in spine],
                   grotto.IRIS if back>0 else grotto.SEA,(0,1,0),n=8,samples=5,
                   bands=((1, grotto.ICE),(2,grotto.SEA),(4,grotto.IRIS),
                          (6,grotto.SEA),(8,grotto.ICE),(9,grotto.IRIS)))
            for j,p in enumerate(spine[1:-1]):
                x,y,z=lip(*p)
                for k in range(3):
                    oval((x+.039*(k-1),y,z+.044),(.013,.029,.018),
                         grotto.ICE if k==1 else grotto.SEA,n=8)
        # The channels under the arch can be read from ground level.
        for s in BOTH:
            points=[]
            for x,y,z,w in spine:
                points.append((x*.845,y+.105*s,z-w*.86,.019+.011*cos(4*z)))
            stroke(points,grotto.IRIS,(0,1,0),n=9,samples=4,
                   bands=((1,grotto.SEA),(3,grotto.ICE),(4,grotto.SEA),(7,grotto.IRIS)))
        # The third molt lost part of the jaw. Even the surviving cups carry
        # uneven chips where the claws pried loose.
        for j in range(7):
            u=(j-3)/3
            x=-.193+.596*u+tilt
            z=1.298-.139*u+.061*(1-u*u)
            w=.043+.067*(1-u*u)
            if idx==2 and 1<=j<=3:
                with at((x,-.056,z+.003),(0,.215,0),w):
                    stroke([(-1,-.45,.189,.031),(-.481,-.721,-.134,.151),
                            (.205,-.659,-.206,.091),(.746,-.534,-.101,.024)],
                           OCHRE,n=9,samples=3,bands=((1.333,BONE),(2,PEARL)))
                continue
            if idx>1 or j!=(idx+1)*2:
                nacre((x,.018,z+.04),(-.39,.998*u+.135,0),.122,
                      .276+.13*(1-u*u)+.061*sin(2*j+idx),.21*u,old=idx<3)
            with at((x,-.096,z),(0,.215,0),w):
                oval((0,0,0),(1.222,.886,1.01),VEIL,n=14)
                # Recessed gill slits with scalloped rims, no blank black bead.
                stroke([(-.92,-.42,.07,.039,.05),(-.61,-.556,.107,.48,.41),
                        (.045,-.622,.093,.661,.47),(.612,-.534,.16,.47,.42),
                        (.94,-.394,.071,.046,.031)],TIDE,(0,0,1),n=19,samples=4,
                       bands=((1,grotto.INDIGO),(1.5,VIOLET),(2.5,grotto.INDIGO),(3,TIDE)))
                for slit in range(4):
                    u=(slit-1.5)*.306
                    stroke([(u-.058,-.86,.541,.023),(u,-1.08,.203,.061),
                            (u+.143,-1.073,-.019,.047),(u+.203,-.856,-.371,.008)],
                           grotto.SEA if slit%2 else grotto.ICE,n=8,samples=3)
                stroke([(-1,-.51,.191,.013),(-.687,-.933,-.411,.145),
                        (.028,-.941,-.572,.119),(.798,-.857,-.393,.095),
                        (.969,-.564,.101,.018)],BONE,n=8,samples=3)
            if j%2==0 and idx+j!=4:
                age=.11+.119*cos(j+idx)
                stroke([(x,-.047,z-.056,.05),(x-.047,-.071,z-.126,.042),
                        (x-.067,-.091,z-.152-age,.028),(x-.16,-.089,z-.191-age,.003)],
                       TIDE,n=10,samples=3,bands=((.667,VEIL),(1,JADE),(2,BONE),(2.334,PEARL)))
        for s in BOTH:
            for j in range(5):
                x=s*(.964+.038*j-.107*s)
                z=.076+.191*j
                stroke([(x-.016*s,-.012,z-.088,.022),(x,.047,z,.122),
                        (x-.103*s,.181,z+.119,.086),(x-.137*s,.512,z+.32,.009)],
                       MID,n=12,samples=3,bands=((.667,VEIL),(1.33,VIOLET),(2,TIDE),(2.67,JADE)))
            # In the high sockets only the dried roots of the lamp remain.
            x=s*(.889-.116*s)
            z=.72+.077*sin(idx+s)
            with at((x,-.074,z),(0,s*.271,-s*.441)):
                oval((0,.073,0),(.199,.142,.218),VEIL,n=14)
                oval((0,.032,0),(.185,.122,.182),MID,n=12)
                oval((0,-.025,0),(.136,.099,.141),TIDE,n=22)
                for j in range(4):
                    u=(j-1.5)*.047
                    stroke([(u-.021,-.063,.113,.003),(u,-.122,.053,.009),
                            (u+.029,-.127,-.028,.008),(u+.027,-.093,-.084,.002)],
                           grotto.IRIS if j%2 else grotto.SEA,n=7,samples=4)
                stroke([(-.193,-.064,.031,.011),(-.133,-.095,.124,.022),
                        (-.002,-.101,.162,.029),(.104,-.094,.118,.016),
                        (.172,-.069,.068,.004)],BONE,n=8,samples=3,bands=((2,GOLD),))
                for j in range(3):
                    h=.151+.19*(.5+.5*cos(j*3.8+idx))
                    xx=.084*(j-1)+.016*cos(idx*2+j)
                    stroke([(0,-.111,.057,.021),(xx,-.152,.019,.015),
                            (xx+.023*(j-1),-.176,-h*.41,.008),
                            (xx+.014,-.158,-h+.061,.006),(xx,-.162,-h,.009)],
                           OCHRE,n=7,samples=3,bands=((1,grotto.SEA),(1.667,grotto.ICE)))
                    stroke([(xx,-.162,-h+.074,.008),(xx,-.162,-h+.024,.026),
                            (xx,-.162,-h,.031),(xx,-.162,-h-.036,.008)],
                           TIDE,n=11,samples=3,bands=((.667,BONE),(1.33,FLESH)))
                    oval((xx,-.162,-h),(.023,.027,.051),FLESH,n=12)
                    oval((xx,-.181,-h-.018),(.016,.016,.033),grotto.ICE if j==1 else grotto.IRIS,n=10)
    for s in BOTH:
        exhibit(idx,depth,radius,s)


def vault():
    grotto.cavern(nacre)
    for s in BOTH:
        for k in range(6):
            # Shed forelimbs fork outward into the sand. Exposed ridges get
            # shorter toward the entrance where the oldest shell has split.
            x=s*(4.67+.432*cos(k*2+s))
            y=-1.42-k*3.18
            h=2.88+.67*sin(2*k+s)
            with at((x,y,0),(0,0,-s*(.37+.24*cos(k)))):
                stroke([(-.57*s,0,-.21,.754,.843),(.072*s,.21,.24,.971,.724),
                        (.831*s,.267,.43*h,.734,.526),(1.031*s,.573,.728*h,.481,.344),
                        (.311*s,.813,h,.021,.031)],MID,n=21,samples=5,
                       bands=((.6,TIDE),(1.2,VEIL),(1.4,TIDE),(2.6,VIOLET),(2.8,BONE),(3.2,PEARL)))
                for j in range(4):
                    nacre((s*(.128+.202*j),-.303,.1+.214*j),
                          (-.314,s*(1.339-.276*j),.07*s),.584-.046*j,
                          h*(.54+.147*sin(k+j+1)),.281*s,old=j==1)
                stroke([(-.872*s,-.454,.038,.042),(-.186*s,-.606,.527,.083),
                        (.39*s,-.223,.519*h,.095),(.731*s,.267,.714*h,.066),
                        (.32*s,.807,h,.012)],BONE,n=10,samples=4,bands=((1.5,JADE),(2.75,PEARL)))
                for j in range(3):
                    stroke([(-.071*s,-.34,.231,.19),(-.34*s,-.522-j*.212,.478,.187),
                            (-.712*s,-.633-j*.209,.247,.074),(-.922*s,-.677-j*.23,.007,.012)],
                           TIDE,n=12,samples=4,bands=((.75,VEIL),(1.75,JADE),(2,BONE)))



def path():
    rng=Random(2939)
    # The exposed spine polishes to pearl where generations of customers have walked.
    for j in range(53):
        y=-21+j*.358
        w=.773+.07*cos(j*.23)
        shift=.088*sin(j*.28)
        if y>-2.5:
            continue
        stroke([(shift-1.29*w,y+.176,.007,.202,.05),(shift-.65*w,y,.022,.199,.037),
                (shift,y-.062,.018,.19,.041),(shift+.676*w,y-.016,.013,.188,.036),
                (shift+1.274*w,y+.156,.008,.201,.052)],'426077' if j%2 else '4c7183',
               across=(0,1,0),n=7,samples=2)
        for s in BOTH:
            x=s*.813*w+shift
            stroke([(x+.059*s,y-.13,.024,.031),(x,y,.038,.056),
                    (x+.042*s,y+.136,.029,.031)],VEIL if j%3 else GOLD,n=7,samples=2)
            if j%3==0:
                oval((x,y,.091),(.031,.044,.009),grotto.ICE,n=8)
            if j%2==0 and y<-3.21:
                stroke([(x+.021*s,y+.038,.054,.041),(x+.239*s,y+.081,.063,.056),
                        (x+.399*s,y+.146,.034,.032),(x+.503*s,y+.24,.006,.006)],
                       grotto.IRIS,n=8,samples=3,bands=((1,grotto.SEA),(1.667,grotto.ICE)))
    for i in range(347):
        y=rng.uniform(-24,7)
        x=rng.uniform(-5.3,5.3)
        if y<-3.2 and abs(x)<.877:
            continue
        r=rng.uniform(.009,.092)
        box((x,y,0),(r,.861*r,.431*r),rng.choice((SHALE,'543b5a','6b7687',VIOLET)),0,(0,0,i))
    for i in range(130):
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
    vault()


def build(variant=0):
    museum()
    molter()
    counter()
    merchant.customer(1.07*DESIGN['walk'],-2.174,.003,step=DESIGN['walk'])
