"""The Inverted. A counterweight city suspended from the body of its trader.
tools/pv inverted walk=0 --views 1 2
Walk is the customer's lateral position from -1 to 1. Approach opens the
face and lowers the selected tray from 0 to 1, independent of gaze.
The counter and racks use the same 0.265 model scale as the Diver.
"""
from functools import lru_cache
from math import cos, sin, pi, sqrt
from random import Random

import numpy as np
from studio import at, box, mesh, rod, ring, part, scenery, iron, steel, brass, light
import merchant as shop

DESIGN = {'walk':0.0, 'approach':1.0}
VIEWS = [((-.92,-5.49,.32),(-.11,-.17,2.114),18.22),
         ((22,-90,8),(0,5,33),20)]
SKY = ('ff8c78','342a71','a37785')
SUN = (-.6,-.86,.76)
FOG = 111
INK, MID, DEEP = '261331','563159','28234e'
PEARL, JADE, DAWN, ROSE = 'ffe6ac','22898b','ff7844','af2851'
CREST, TEAL, GLINT = '71d7ba','13586a','+72ffe4'
BONE, GOLD, INNER = 'fff2cf','f7b456','782349'
GLOW = '+ffc244'
SIDES = (-1,1)

@lru_cache(maxsize=None)
def loops(n,m):
    return tuple((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)
                 for i in range(m-1) for j in range(n))


def loft(path, widths, depths, color, n=12):
    """Sweep a shaped, elliptical profile around a brush stroke in the XZ plane."""
    path = np.asarray(path)
    axis = np.gradient(path,axis=0)
    axis /= np.maximum(np.linalg.norm(axis,axis=1,keepdims=True),1.e-8)
    across = np.column_stack((-axis[:,2],np.zeros(len(path)),axis[:,0]))
    across /= np.maximum(np.linalg.norm(across,axis=1,keepdims=True),1.e-8)
    v = np.cross(axis,across)
    a = np.arange(n)*(2*pi/n)
    r = across*np.asarray(widths)[:,None]
    s = v*np.asarray(depths)[:,None]
    verts = path[:,None,:]+r[:,None,:]*np.cos(a)[None,:,None]+s[:,None,:]*np.sin(a)[None,:,None]
    mesh(verts.reshape(-1,3), loops(n,len(path)), color)


def brush(a,b,c,w,color,h=None,n=9,k=7):
    """Quadratic centre, pointed end and a soft shoulder."""
    t = np.linspace(0,1,k)
    pts = np.column_stack(((1-t)**2,2*t*(1-t),t*t)) @ [a,b,c]
    r = np.sqrt(np.maximum(np.sin(t*pi),0))*(1.37-.85*t)
    loft(pts,r*w,r*(w if h is None else h),color,n)


def line(a,b,c,w,color):
    t = np.linspace(0,1,10)
    pts = np.column_stack(((1-t)**2,2*t*(1-t),t*t)) @ [a,b,c]
    r = w*(1-.78*t)
    loft(pts,r,r,color,8)


def oval(p,size,color,angle=0,n=22):
    x,y,z = size
    a = np.linspace(-pi/2,pi/2,n//2+1)
    t = np.cos(a)
    with at(p,(0,angle,0)):
        loft(np.column_stack((t*0,t*0,np.sin(a)*z)),t*x,t*y,color,n)


def tube(points,w,col,n=7):
    widths = np.broadcast_to(w,len(points))
    loft(points,widths,widths,col,n)


def membrane(s,j):
    # Folded inner lips rise to reveal a descending ribbon of photoreceptors.
    # The colour at each fold simulates depth beneath a film of fluid.
    def p(t,u):
        a = .29 + u*1.33 + .47*t + .01*j
        z = 1.13+j*.16 + (4.31-.16*j)*t + (.25+u*.50)*sin(2*t*pi+.38*s+.63*j)*sin(pi*t)
        keel = .70+j*.435
        r = (.20+abs(sin(pi*t))**.74)*keel*(.89+.125*sin(9*t+u*5))
        r += .16*u*sin(3*pi*t+u*5)
        x = r*sin(a)+(.17+.25*j)*sin(t*pi)+.193*j+.072
        fold = (1-DESIGN['approach'])*(1-u)**2
        return (s*x*(1-fold)+.29*cos(z*1.68),-.06-.93*r*cos(a)+.29*t+.14*j-.31*fold,z)
    colors = [(PEARL,DAWN,ROSE,INNER,MID,INK,DEEP),
              (GLINT,CREST,JADE,TEAL,'244062','303265',MID),
              (GOLD,DAWN,ROSE,'82274a','512348',MID,DEEP)]
    widths = (0,.022,.067,.15,.26,.5,.77,1)
    for k,col in enumerate(colors[j]):
        pts = [p(i/48,u) for u in widths[k:k+2] for i in range(49)]
        faces = [(i,i+49,i+50,i+1) for i in range(48)]
        mesh(pts,faces if s==1 else [f[::-1] for f in faces],col)
    for u in [0,.156,.51,.92]:
        tube([p(i/48,u) for i in range(49)],.036 if u==0 else .017,
             colors[j][0 if not u else 1])
    # Fine branch vessels sit above the film. The sacs travel at different
    # phases along the folds as the trader wakes up.
    for k in range(5):
        phase = DESIGN['approach'] + .19*j
        t = .085+k*.161+.052*phase
        u = .209+.106*cos(k*2.41)
        x,y,z = p(t,u)
        w=.038+.031*(1+cos(j*6+k*1.56))
        oval((x,y-.042,z),(w,.044,1.66*w),colors[j][1],.17*s,n=12)
        oval((x-.013,y-.084,z+.033),(.022,.018,.035),GLINT if j==1 else GLOW,n=10)
        for q in SIDES:
            line((x,y-.041,z),p(t+.047*q,u+.068),p(t+.102*q,u+.14),.014,colors[j][2])
    for k in range(14):
        t = (k+.35)/14
        p0 = p(t,.017)
        p1 = p(t+.041,.121)
        p2 = p(t+.045,.34)
        line(p0,p1,p2,.032,colors[j][1])
        if k%4==0:
            oval(p(t,.109),(.045,.052,.067),GLINT if j==1 else GLOW,n=10)


def organ(i,x,y,z,r,walk):
    # A fleet of independent lenses, low against the membrane, coordinated
    # on the visitor. Their movement extends beyond the angle of the sac.
    with at((x,y,z),(.572,-.17*sin(i*2),.15*cos(i)),r):
        oval((0,0,0),(1.08,.84,1.26),INK,n=32)
        oval((0,-.235,0),(.985,.737,1.154),INNER,n=32)
        oval((0,-.49,0),(.972,.674,1.082),ROSE,n=32)
        oval((0,-.73,0),(.858,.546,.886),'ff9024',n=32)
        # Irregular folds on the lens cap, warm towards the exposed surface.
        for s in SIDES:
            for j in range(4):
                a = .705+.151*j
                brush((-.108*s,-.441,1.171),(a*s,-.968,1.057+.018*j),
                      (s*(.735+.067*j),-.744,-.441+.29*j),.087+.023*j,
                      (GOLD,DAWN,ROSE,INNER)[j],.124)
                brush((s*.018,-.374,-1.227),(a*s,-.644,-1.209),
                      (s*(.726+.066*j),-.689,-.23-.109*j),.097,
                      (GOLD,ROSE,MID,DEEP)[j],.125)
            line((s*.87,-.76,.43),(s*.748,-.94,.754),(s*.086,-.696,1.17),.032,light)
        oval((0,-.906,-.122),(.788,.437,.702),'+ff6944',n=25)
        dx = .34*walk-.21*x
        with at((dx,-1.272+.155*abs(dx),-.206),(.13,0,dx*.56)),part('lens_'+str(i)):
            oval((0,0,0),(.442,.159,.583),GOLD,n=22)
            oval((0,-.048,-.037),(.358,.172,.528),INK,n=22)
            brush((0,-.203,.391),(.112,-.295,-.12),(-.03,-.217,-.421),.061,GLINT,.031,10,13)
            oval((-.142,-.206,.123),(.078,.029,.086),light,n=10)
        for j in range(3):
            a = .55+j*.34
            oval((cos(a),-.515,sin(a)*1.12),(.05,.08,.085),GLOW,n=10)


def face(walk):
    for s in SIDES:
        for j in range(3):
            membrane(s,j)
    brush((-.19,.11,.874),(-.23,.54,3.1),(.32,1.06,6.57),1.041,INK,.61,38,34)
    organs=[(-.034,-.481,1.318,.146),(-.12,-.628,1.763,.21),(-.245,-.768,2.412,.352),
            (.041,-.688,3.144,.259),(.283,-.483,3.689,.191),(.168,-.12,4.192,.128)]
    for i,(x,y,z,r) in enumerate(organs):
        open_amount = DESIGN['approach']**(.8+.37*abs(i-2))
        organ(i,x,y+.69*(1-open_amount),2.41+(z-2.41)*open_amount,r*(.28+.72*open_amount),walk)
    # A twisting, bioluminescent exoskeleton extends from the mouth of the organ.
    for s in SIDES:
        for j in range(8):
            a = .35+j*.59
            x = .3*cos(a*1.56)+s*(.35+sin(j*.48)*.74)
            y = -.087+.2*j
            brush((x*.6,.19,4.92),(x*1.86,.08+.31*j,2.67+j*.24),
                  (x*1.58+.25*s,.31+.38*j,1.21+j*.13),
                  .121+sin(j*.39)*.136,TEAL if j%2==1 else MID,.207,n=17,k=22)


def pediment():
    # A fractured shelf rising clear of its shadow. The main body feeds
    # from its underside and braids through the suspended floors.
    rng = Random(2244)
    for i in range(240):
        a = i*2.39
        r = 32*sqrt(rng.random())
        x,y = cos(a)*r,sin(a)*r*.72+5
        z = 56+rng.uniform(-3.8,2.4)+r*.14
        h = rng.uniform(4,13)
        for j in range(3):
            d = rng.uniform(2.6,6.7)
            b = d*(1-.31*j)
            box((x,y,z+h*.43-j*1.4),(b,b*.94,h*.84),rng.choice(('574843','9b6745','ad825d','673840')),0,(0,0,a*.054))
    for i in range(90):
        x,y = rng.uniform(-37,37),rng.uniform(-13,28)
        z = rng.uniform(52,69)
        w = rng.uniform(.16,1.25)
        box((x,y,z),(w,.9*w,w*1.55),'9b6745',.04,(.3,.14,x))
    for j in range(7):
        a = 2*pi*j/7
        def origin(t):
            b = a+t*4.51
            r = 1.11+4.09*t+3.17*sin(pi*t)**2+9*t**5
            return (r*cos(b)+3.83*sin(2*pi*t),2.11+3.06*t+r*.71*sin(b),3+t*58)
        t = np.linspace(0,1,48)
        pts = [origin(v) for v in t]
        w = (.34+2.098*t+1.56*np.sin(t*3*pi)**2)
        loft(pts,w,w,TEAL if j%3==0 else MID if j%3==1 else INNER,18)
        for k in range(23):
            x,y,z=origin((k+.5+.72*DESIGN['approach'])/24)
            oval((x,y-w[k*2],z),(.28+.021*k,.49,.66+.022*k),DAWN if j%2 else CREST,.1,n=17)
        tube([(x,y-e,z) for (x,y,z),e in zip(pts,w)],.11,GLOW if j%2 else GLINT)
        # Broad sails pulse around the organs on the suspended trunk.
        def flap(u,v):
            x,y,z = origin(.16+.778*u)
            a = j*2*pi/7+3.64*u
            r = 1.23+(1.18+2.76*abs(sin(3.8*pi*u)))*v
            return (x+r*cos(a),y+r*sin(a)-1.31,z+(1.1+sin(14*u))*v)
        for k,c in enumerate((MID,TEAL,JADE,CREST) if j%2==0 else (INNER,ROSE,DAWN,GOLD)):
            edges=(0,.57,.84,.95,1)
            verts = [flap(i/82,v) for v in edges[k:k+2] for i in range(83)]
            mesh(verts,[(i,i+83,i+84,i+1) for i in range(82)],c)
        for k in range(18):
            line(flap(.05*k,.18),flap(.05*k+.013,.51),flap(.05*k+.040,1),.071,c)


def build(variant=0):
    walk = DESIGN['walk']
    if variant != 0 or not -1 <= walk <= 1 or not 0 <= DESIGN['approach'] <= 1:
        raise ValueError('Use variant 0, walk between -1 and 1, and approach between 0 and 1')
    with scenery():
        landscape()
        pediment()
        crags()
        market()
        shop.customer(1.26*walk,-2.18,step=walk)
    with part('mantle'):
        face(walk)



def braid(x,y,z,h,w,c):
    # Pigment changes along each tether and swells near the load.
    a = x*3.1-y
    d = lambda t: (x+.18*sin(a+t*9)*t,y+.26*cos(a+5*t)*t,z+h*t)
    tube([d(t/10) for t in range(11)],w*np.array([2.45,1.05,.92,.67,.65,.67,.7,.87,1.23,1.39,1.66]),c,6)
    for j in range(2):
        t = .16+j*.58+.097*sin(x*3+y*8)
        px,py,pz=d(t)
        rod((px,py,pz),(px,py,pz+.12),w*1.82,GLOW if c==MID else GLINT,7)


def carrier(x,y,z,d,r,kind,high=False):
    with at((x,y,z),(0,0,r),d):
        col = ('cc4e26','25779b','bd8174',TEAL,'f39d34')[kind]
        key = GLOW if kind%2==0 else GLINT
        box((0,0,0),(2,.92,.15),INK,.021 if high else 0)
        box((0,0,.055),(2.05,.97,.072),col)
        box((0,-.482,-.064),(.73,.021,.059),key)
        for s in SIDES:
            for q in SIDES:
                rod((s*.94,q*.414,.055),(s*.68,0,1.39),.023,MID,7)
            braid(s*.68,0,1.39,(63-z)/d,.035,MID if kind%2 else TEAL)
            box((s*.91,-.416,.017),(.152,.134,.24),GOLD)
            if high:
                ring((s*.68,0,1.396),(0,1,0),.08,.013,GOLD,15)
                for n in range(5):
                    box((s*(.492+.069*n),-.492,-.042),(.031,.021,.077),brass,0,(0,.58,0))
        for k in range(3):
            a=(k-1)*.545
            b=.49-.06*sin(k*27)
            height=.54 if k!=1 else .823
            if high:
                if kind==0:
                    shop.crate((a,0,.097),b,col if k%2 else steel,r*.19)
                    if k==1:
                        shop.crate((a,.02,.49),b*.77,brass)
                elif kind==1:
                    shop.radiator((a,0,.097),steel if k!=1 else col,b*.911)
                    if k==1:
                        shop.bottle((a,.04,.65),.342,ROSE)
                else:
                    shop.bottle((a,.078,.097),height*1.2,col)
                    ring((a,.078,.264),(0,0,1),.22*height*1.2,.012,key,12)
            else:
                if kind in (0,1):
                    rod((a,0,.095),(a,0,height+.095),b*.45,col,8)
                    rod((a,0,height+.095),(a,0,height+.127),b*.49,BONE,8)
                else:
                    box((a,0,.092+height/2),(b,b,height),col)
                    box((a,-b*.51,.1+height/2),(.09,.02,.83*height),brass if k==1 else steel)
                    box((a,-b*.51,.1+.77*height),(.221,.02,.062),PEARL)


def offer():
    # The selected carrier floats clear of the ground, available from either side.
    rise = 1-DESIGN['approach']
    lift = rise*rise*5.88
    y_offer = -.96-.98*min(1,rise*2.2)
    with at((1.67*rise,y_offer,.164+lift)):
        box((0,0,0),(3.34,.759,.142),INK,.023)
        for s in SIDES:
            box((0,.331*s,.045),(3.35,.067,.091),brass,.006)
            box((0,.352*s,-.026),(3.28,.036,.039),TEAL,.006)
            for j in range(2):
                x,y = s*1.594,(j-.5)*.641
                cord=[(x,y,.042),(s*1.78,.19+.41*j,1.41),(s*2.79,1+j,3.52),(s*3.62,2+j,8.75)]
                tube(cord,[.032,.021,.038,.061],MID,10)
                braid(*cord[-1],53-lift,.053,TEAL)
                box((x,y,.046),(.147,.16,.27),brass,.022)
                ring((x,y,.206),(0,1,0),.078,.016,GLINT,18)
            shop.crate((.625*s,.071,.083),.455,TEAL,.1*s)
            shop.crate((1.031*s,.09,.083),.29,INNER,.12*s)
            for j in range(3):
                shop.bottle((s*(1.02+j*.14),-.194,.091),.249+.064*cos(j),ROSE if j!=1 else steel)
            for j in range(5):
                box((s*(.4+.216*j),-.386,.036),(.144,.068,.104),steel,.008)
                box((s*(.4+.216*j),-.428,.029),(.116,.028,.028),GLINT)
        box((0,-.073,.159),(.655,.518,.201),iron,.024)
        for z in (.074,.262):
            box((0,-.062,z),(.691,.536,.048),brass,.007)
        box((0,-.346,.168),(.298,.039,.053),GLINT,.007)
        for i in range(2):
            ring((0,-.062,.297+i*.031),(0,0,1),.196-.043*i,.014,GLOW if i==1 else GOLD)
        with at((0,-.066,.549),(.22,.75,.18)):
            box((0,0,0),(.244,.244,.244),PEARL,.025)
            for s in SIDES:
                box((0,.124*s,0),(.216,.037,.21),INNER,.008)
                shop.disk((0,-.153,0),.082,GLINT,.017)
                for q in SIDES:
                    box((.107*s,0,.107*q),(.054,.26,.054),GOLD,.009)
    for i in range(12):
        h=.101+i*.022
        box((1.67*rise+.219*sin(i*1.42),y_offer-.04+.146*cos(i*.68),.381+h+lift),(.016,.019,.023),GLINT if i%3 else GLOW)


def market():
    rng = Random(523)
    # 216 distinct trays in the far stacks, arranged in bays clear of the
    # grounded centre and the shadow of the main feeding column.
    for s in SIDES:
        for i in range(6):
            x = s*(7.9+i*3.22)
            for j in range(6):
                y = -6.9+j*4.41
                for k in range(3):
                    z = rng.uniform(3,13)+15.91*k
                    carrier(x+rng.uniform(-.48,.48),y+.81*k,z,rng.uniform(.87,1.417),
                            rng.uniform(-.44,.44),rng.randrange(5))
        for j in range(12):
            x,y = s*(3.93+(j%3)*1.79),1.89+(j%4)*2
            carrier(x,y,.84+j*1.22,.811,.25*s*sin(j),j%5)
        for j,(x,y,z,d) in enumerate([(2.43,-.6,.43,.651),(3.5,.52,1.55,.79),(3.652,1.91,3.12,.716),
                                        (5.51,.68,2.78,.622),(6,2.45,.94,1.0),(4.6,5.11,5.77,1.55)]):
            carrier(s*x,y,z+.13*s*j,d,s*.18,(j+(1 if s<0 else 0))%3,True)
    offer()


def landscape():
    rng = Random(758)
    # Keep the landing clear and give a sharp rim to the edge of the bluff.
    box((0,0,-.269),(166,166,.504),'ad825d')
    for j in range(257):
        w=rng.uniform(.014,.093)
        box((rng.uniform(-5,5),rng.uniform(-4,4),-.013),(w,.831*w,.484*w),
            rng.choice(('9b6745','574843','e3b686')),0,(0,0,j))
    for i in range(25):
        a=i*2.41
        x,y=79*cos(a),13+57*sin(a)
        if y < 4 or abs(x)<25:
            continue
        h = rng.uniform(5,33)
        for k in range(22):
            t=rng.uniform(-1,1)
            b=rng.uniform(2.9,7.6)
            d=h*(1-.7*t*t)*.79
            box((x+9*t,y+rng.random()*7,.41*d),(b,b*1.56,d),'9b6745')
            box((x+9*t,y+rng.random()*7,.89*d),(b*.87,b*1.54,.234*d),'ad825d')
    for j in range(400):
        x,y,z=rng.uniform(-8,8),rng.uniform(-1.4,8),rng.uniform(.52,9)
        w=rng.uniform(.002,.011)
        box((x,y,z),(w,w,w*1.71),rng.choice((GLOW,PEARL,GLINT)),0,(x,y,z))


def crags():
    rng = Random(8218)
    for i in range(63):
        a=i*2.4
        x,y=cos(a)*30,sin(a)*20+5
        if x*x+y*y<18:
            continue
        h=rng.uniform(4,14)
        z=63-h*.5+2.83*sin(a*3)
        for j in range(7):
            d=rng.uniform(1.53,3.37)
            box((x+rng.uniform(-2,2),y+rng.uniform(-2,2),z+j*.307),
                (d,d*1.361,h*.79),rng.choice(('853d48','bd8755','683720','574843')),0,(0,0,a*.25))
        # Exposed mineral lodes continue below each floating plate.
        for j in range(3):
            b = rng.uniform(.242,.867)
            box((x+rng.uniform(-1.36,1.36),y,z-h*.49-.57),
                (b,b*1.3,2.456*b),rng.choice((TEAL,MID,'683720')),0,(.07,.09*sin(a),.53))
    for i in range(320):
        a=i*2.399963
        x,y=cos(a)*rng.uniform(30,44),sin(a)*rng.uniform(16,21)+4
        z=rng.uniform(53,70)+4*sin(a*3)
        w=rng.uniform(.14,.702)*(1+1.39*sin(a)**2)
        box((x,y,z),(w*1.16,w,1.4*w),rng.choice(('9b6745','574843','683720')),
            0,(.17*sin(a),.28*cos(a),a))
    # Two remote pieces of the splintered escarpment still hover out of reach.
    for s in SIDES:
        for i in range(3):
            u=1 if i==0 else .44
            px,py,pz=(62+i*23)*s,16+i*33,46-10*i+.37*s
            for j in range(21):
                t=rng.uniform(-1,1)
                x=px+t*12*u
                y=py+rng.uniform(-4.31,4.31)
                z=pz+1.028*sin(t*4.2)
                w,h=rng.uniform(2.16,4.56)*u,(5.47-3.41*t*t)*u
                box((x,y,z),(w,w*1.5,h),'9b6745')
                box((x,y,z-1.93*u),(w*.63,w*.73,h*.74),'574843')
                for k in range(4):
                    v=rng.uniform(.27,.79)
                    box((x+v*cos(j)*w,y-v*w,z+h*(k*.24-.5)),
                        (w*v,w*1.077*v,.398*h),'ad825d' if k%2 else '683720')
                if j%2==1:
                    box((x+v,y-w*.63,z-h*1.5),(v,v,1.2*v),'574843',0,(.16,.19,j))
    # Buried benches of paler material stand clear of the dark foreground.
    for s in SIDES:
        for i in range(37):
            x,y = s*rng.uniform(32,68),rng.uniform(-24,76)
            h=rng.uniform(3,14)
            width=rng.uniform(3,10)
            for j in range(5):
                box((x,y,h*j/5),(width*(1.12-.094*j),width*(1.114-.078*j),h*.329),
                    rng.choice(('683720','574843','9b6745','ad825d')))
        # Bright grit blowing off the crest.
        for j in range(360):
            x= rng.uniform(1.91,29)
            y= rng.uniform(-49,-22)
            z=rng.uniform(-.07,.38)+.134*x+.562*sin(x*3)
            w=rng.uniform(.01,.053)
            box((x*s,y,z),(w*.37,w,w),GLOW if j%4==0 else GOLD)
    # A broken platform in the lower foreground anchors the scale of the pit.
    for s in SIDES:
        for i in range(87):
            t=rng.random()
            x=s*(11+18*t)
            y=-42+19.1*t+sin(i*3.46)*6
            z=rng.uniform(-2.24,-.57)+2.2*t
            box((x,y,z),(rng.uniform(.742,2.64),rng.uniform(2.06,6.28),2.4),
                rng.choice(('683720','9b6745','574843')))
