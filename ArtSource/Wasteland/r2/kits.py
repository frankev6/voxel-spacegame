"""Construction studies. Local origin is the middle of the reserved footprint."""
from __main__ import *
import layout


def casing(w,d,h,c,b=.026,cut=.06,rise=0):
    # Clipped corners; a batter has an inclined top but a level sill.
    X,Y=w/2,d/2
    pts=[(-X+cut,-Y),(X-cut,-Y),(X,-Y+cut),(X,Y-cut),
         (X-cut,Y),(-X+cut,Y),(-X,Y-cut),(-X,-Y+cut)]
    verts=[(x,y,h/2-rise*(.5-y/d) if i else -h/2) for i in (0,1) for x,y in pts]
    mesh(verts,[tuple(reversed(range(8))),tuple(range(8,16))]+
         [(i,(i+1)%8,8+(i+1)%8,8+i) for i in range(8)],c,b)


def foundry(i,w,d,h,c,far):
    incline=.317 if i==3 else 0
    casing(w-.008,d-.008,h-.025,c,.016,.049,incline)
    if far:
        box((0,-d/2,.026),(w*.57,.012,.021),steel)
        return
    with at((0,0,h/2-.011-incline/2),(math.atan(incline/d),0,0)):
        casing(w-.103,d-.094,.021,trim if i!=5 else c,.007,.031)
        for s in [-1,1]:
            bolts((s*(w/2-.079),-.5*d+.085,.012),(s*(w/2-.079),d/2-.085,.012),
                  2 if d<.7 else 4,.017,steel)
        if i in (2,3,5):
            for j in range(4):
                y=(j-1.5)*.048
                box((0,y,.011),(w*.41,.032,.004),soot)
                box((0,y+.009,.014),(w*.414,.017,.012),nick,.003)
        if i==3:
            box((0,-d*.342,.013),(w*.72,.076,.006),accent)
    for s in [-1,1]:
        for vert in [False,True]:
            with at(rot=(0,0,(pi/2 if vert else 0)+(pi if s<0 else 0))):
                a,b=(d,w) if vert else (w,d)
                if i==3 and (s>0 or vert):
                    continue
                box((0,-b/2,-.012),(a*.63,.012,h*.34),iron,.004)
                box((0,-b/2-.005,-.008),(a*.54,.016,h*.193),c,.003)
                bolts((-a*.214,-b/2-.014,-.01),(a*.214,-b/2-.014,-.01),2,.013,nick,(0,-1,0))
                if a>=.5:
                    box((a*.34,-b/2,.042),(.052,.009,.074),accent if c!=accent else paint,.002)


def trestle(i,w,d,h,c,far):
    x,y,z=w/2-.032,d/2-.032,h/2-.032
    for s in [-1,1]:
        for t in [-1,1]:
            box((s*x,t*y,0),(.053,.053,h-.02),steel,.006)
            box((0,s*y,t*z),(w-.025,.057,.049),c,.007)
            box((s*x,0,t*z),(.057,d-.025,.049),c,.007)
            if not far:
                for u in [-1,1]:
                    box((s*x,t*y,u*z),(.066,.066,.066),trim,.008)
                    rod((s*(x+.032),t*y,u*z),(s*(x+.043),t*y,u*z),.02,brass,6)
        for start,finish in [((-x,s*y,-z),(x,s*y,z)),((s*x,-y,-z),(s*x,y,z))]:
            rod(start,finish,.027,c if i!=3 else steel,12)
        rod((-x,-y,s*z),(x,y,s*z),.021,steel)
        if i==3:
            rod((s*x,0,-z),(s*x,0,z),.031,paint)
            rod((s*x,-y,z),(s*x,0,-z),.03,accent)
            rod((s*x,0,-z),(s*x,y,z),.03,accent)
        if not far:
            cable((-x,s*y,z),(x,s*y,z),z*.94,.01,brass)
    if i in (1,2,5):
        for j in range(8 if i!=5 else 16):
            dy=(d-.06)/(8 if i!=5 else 16)
            box((0,-y+(j+.5)*dy,z),(w*.89,dy*.52,.026),steel if i==5 else c,.004)


def moult(i,w,d,h,c,far):
    # Arched skins joined on a low, narrow rail. Each scute has its own lip.
    x,y,z=w/2,d/2,h/2
    box((0,0,-.63*z),(.52*w,d-.012,.66*z),iron,.014)
    slices=8 if far else 16
    def point(a,t,lift=0):
        f=(a-.5)*2
        height=1-f*f*.83
        profile=(.39+.61*t) if i==3 else (1-.27*(t-.75)**2)
        return (f*x*(.75+.236*t),-y+t*(d-.014)+(.044 if i else .022)*(1-t)*f*f,
                -z*.6+1.55*z*profile*height+lift)
    n=1 if i==0 else 3 if i in (3,5) else 2
    for j in range(n):
        a=j/n
        b=(j+1)/n
        verts=[]
        for k in range(slices+1):
            for t,u in [(a,0),(b,-.042),(b,-.085),(a,-.034)]:
                verts.append(point(k/slices,t,u))
        fs=[(0,1,2,3),tuple(reversed(range(4*slices,4*slices+4)))]
        for k in range(slices):
            for l in range(4):
                p,q=k*4+l,k*4+(l+1)%4
                fs.append((p,p+4,q+4,q))
        mesh(verts,fs,c if j or i!=5 else trim,.005)
        hose([point(k/slices,a,.001) for k in range(slices+1)],.011,
             accent if j==0 and i in (3,2) else nick,6)
        if not far:
            for u in [.14,.86]:
                rod(point(u,a+.04),point(u,a+.04,.014),.013,brass,8)
    if not far:
        for f in [-1,1]:
            rod((x*f*.57,y*.84,-.73*z),(x*f*.57,-y*.87,-.73*z),.031,brass,16)


def block(k,i,c=paint,far=False):
    w,d,h=[v*.25 for v in layout.sizes[k][i]]
    [foundry,trestle,moult][k](i,w,d,h,c,far)


def assembly(k,plan,far=False):
    for i,x,y,z,w,d,h,q,c in plan:
        with at(((x+w/2)*.25,(y+d/2)*.25,(z+h/2)*.25),(0,0,q*pi/2)):
            if i==6:
                wheel(-1 if x<0 else 1,not far)
            elif i==7:
                with at((0,0,-h*.125)):
                    chair()
            elif i==8:
                jet()
            else:
                block(k,i,c,far)


def lampbar(w=.48):
    box((0,0,0),(w,.119,.178),iron,.023)
    box((0,-.056,.004),(w*.81,.02,.109),soot,.009)
    for i in range(5):
        x=(i-2)*w*.148
        box((x,-.071,0),(w*.118,.019,.057),light if i!=4 else dial,.007)
    for j in [-1,1]:
        box((j*w*.44,-.031,0),(.02,.125,.144),steel,.004)


def keel(k,far=False,missing=None):
    plan=layout.keel(k)
    assembly(k,[p for p in plan if tuple(p[1:4])!=missing],far)
    for s in [-1,1]:
        for y in [-1.75,1.75]:
            rod((s*.67,y,.69),(s*1.24,y,.75),.13,iron,20)
            spring((s*1.1,y,.71),(s*.84,y-.31,1.33),.069)
            beam((s*.7,y-.34,.531),(s*1.138,y,.64),.067,steel)
        # Connecting ribs are integrated into the cockpit module.
        hose([(s*.84,-1.24,1.36),(s*.74,-.32,2.237),(s*.75,.55,2.252),
              (s*.833,1.18,1.461)],.058,iron if k!=1 else paint,16)
        rod((s*.817,.407,1.25),(s*.741,.446,2.234),.052,steel,16)
        if k!=1:
            rod((s*.72,-.362,2.19),(s*.779,-.447,2.11),.077,steel,16)
        if k!=1:
            beam((s*.839,-.916,1.66),(s*.739,-.391,2.165),.106,trim,.132,.012)
        if k==0:
            box((s*.748,-.02,2.296),(.531,1.043,.112),paint,.023)
        cable((s*1.002,.75,1.34),(s*1.012,-.84,1.2),.43,.024,blackwire)
        cable((s*1.026,.78,1.308),(s*1.013,-.775,1.19),.54,.019,rust)
        with at((s*.687,-2.387,1.187)):
            lampbar()
        for x in [.46,.63]:
            rod((s*x,-2.73,.775),(s*x,-2.823,.775),.067,steel,16)
            ring((s*x,-2.858,.717),(1,0,0),.076,.021,paint,20)
        with at((s*.606,-.453,2.314),scale=.66):
            lampbar()
        box((s*.921,-.011,.797),(.096,1.423,.083),steel,.008)
        for n in range(4):
            y=1.052+n*.229
            box((s*.303,y,1.28),(.333,.094,.105),iron,.016,(.38,0,0))
        # Return line from boost bank and interruption marks on the roll hoop.
        hose([(s*.87,2.471,1.02),(s*.972,2.528,1.36),(s*.928,2.17,1.512)],.026,brass)
        for y in [.58,.775]:
            rod((s*.95,y,1.16),(s*.967,y,1.918),.071,trim,20)
            rod((s*.967,y,1.911),(s*.967,y,1.979),.077,steel,20)
            rod((s*.967,y,1.978),(s*.967,y,1.981),.051,soot,20)
    for y,z in [(-.353,2.213),(.447,2.184)]:
        rod((-.79,y,z),(.79,y,z),.045,iron)
    box((0,-.69,1.297),(1.626,.396,.27),iron,.024)
    if k==0:
        for side in [-1,1]:
            box((side*.362,-.665,1.887),(.693,.026,.881),glass,.009,(-.755,0,.109*side))
            rod((side*.474,-.991,1.603),(side*.119,-.885,1.686),.016,iron)
            rod((side*.087,-.921,1.622),(side*.224,-.743,1.786),.011,steel)
        beam((0,-1.007,1.526),(0,-.366,2.2),.06,steel)
        box((0,-1.658,1.386),(.383,.65,.092),trim,.029,(-.276,0,0))
    if k==2:
        for s in [-1,1]:
            for j in range(4):
                with at((s*1.21,-.58+j*.36,1.14+.082*j),(-.14,-s*.71,0)):
                    block(2,1,paint)
    for s in [-1,1]:
        box((s*.294,-.61,1.48),(.492,.186,.169),steel,.024)
    ring((.364,-.488,1.406),(0,1,.55),.168,.022,rubber)
    box((0,-2.437,.735),(.866,.541,.24),iron,.024)
    for n in range(10):
        box(((n-4.5)*.068,-2.725,.696),(.039,.09,.163),steel,.005,(0,.17,0))


blackwire='0d1113'


def shot(key):
    mode,key=key.split('-')
    k=layout.kits.index(key)
    if mode=='kit':
        setup((5.23,-8.15,4.59),(0,-.104,1.126),lens=53,size=1.36)
        keel(k)
        finish(1600,1090)
    else:
        setup((3.3,-6.51,5.72),(0,0,.223),ortho=4.19,size=.88)
        for i in range(6):
            with at((((i%3)-1)*1.088,(i//3-.5)*1.387,layout.sizes[k][i][2]*.125)):
                block(k,i)
        finish(1350,990)
