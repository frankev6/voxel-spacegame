"""Drywake route plates. Distances in metres. The truck moves towards -Y."""
from math import pi, cos, sin, radians
from mathutils import Vector as V


def truck():
    box((0,0,3.269),(6.6,24.6,2.47),ink,.186)
    for y in (-9,-3,3,9):
        rod((-4.8,y,2.53),(4.8,y,2.53),.51,iron)
        for s in [-1,1]:
            tire(s*4.194,y,2.492,2.49,s,.714,rust)
            box((s*3.63,y,5.227),(2.907,5.653,.436),iron,.074)
            for j in range(4):
                box((s*5.07,y-2.16+1.383*j,5.256),(.188,1.297,.397),gold if j==0 else bone,.034)
    for i in range(-8,9):
        for j in range(-3,4):
            box((j*1.5,i*1.5,5.672),(1.478,1.48,.446),pick([steel,iron,iron]),.024)
    for s in [-1,1]:
        for i in range(13):
            y=i*2-12
            if y in (8,10):
                box((s*5.2,y,5.928),(.168,1.9,.061),blue)
                continue
            box((s*5.093,y,6.372),(.19,1.887,.961),rust if i%3 else bone,.033)
            box((s*5.197,y,6.411),(.041,.568,.097),fire)
            rod((s*5.093,y-1,6.949),(s*5.093,y+1,6.949),.067,gold)
        # Finned condenser and its three service bridges.
        rod((s*1.85,-4.8,8),(s*1.85,5.4,8),1.831,cream,16)
        for y in [-4.84,-2.38,.097,2.62,5.108]:
            rod((s*1.85,y,8),(s*1.85,y+.319,8),1.923,rust,16)
            box((s*1.86,y,6.42),(3.669,.38,1.184),ink,.048)
        rod((s*1.85,5.4,8),(s*1.85,5.594,8),1.558,iron,16)
        for x in range(-3,4):
            box((s*1.85+x*.302,5.629,8),(.17,.14,2.917-abs(x)*.31),steel,.013)
        for z in range(3):
            box((s*2.807,12.347,3+z*.365),(1.071,.253,.2),tail,.029)
        for y in [-5,3]:
            flag(s*4.9,y,6.994,5.799,red,4.33)
        for y in [-6,-5.26]:
            rod((s*3.606,y,5.906),(s*3.606,y,12.097),.281,iron)
            for j in range(4):
                rod((s*3.606,y,10.9+j*.309),(s*3.606,y,11.055+j*.309),.295,gold)
    # Curved tow apron, ribs, recovery rail and external access ladders.
    for s in [-1,1]:
        for i in range(8):
            x=s*(.28+i*.484)
            y=-13.32+.124*i
            box((x,y,3.617),(.429,.651,3.583),iron if i!=6 else rust,.063,(-.284,0,0))
            box((x,y-.42,4.386),(.382,.235,.167),light,.021)
        for i in range(9):
            y=-11.832+i*.61
            beam((s*4.524,y,6.067),(s*3.751,y+.531,11.052),.159,steel)
        for i in range(17):
            box((s*3.572,-5.985,6+i*.306),(.91,.247,.125),gold)
        for x in [3.09,4.037]:
            rod((s*x,-5.98,5.925),(s*x,-5.98,11.24),.072,iron)
        beam((s*4.42,-12.44,5.934),(s*3.994,-11.59,11.253),.23,iron)
    # Bridge and navigation tower.
    for j in range(3):
        box((0,-9.31,6.732+1.755*j),(8.79-.52*j,5.67-.56*j,1.712),[rust,iron,bone][j],.134)
        for i in range(8):
            box((i*.923-3.22,-12.163+.27*j,7.042+1.755*j),(.814,.11,.263),light if j!=1 else ink)
        for s in [-1,1]:
            for i in range(4):
                box((s*(4.39-j*.26),-10.88+i,7.23+1.703*j),(.084,.885,.311),light if j==2 else ink)
    box((0,-9.45,11.164),(8.652,5.292,.343),rust,.08)
    for j in range(5):
        box((0,-9.5,11.94+j),(1.53-.17*j,1.53-.17*j,.983),iron if j%2 else bone,.044)
    flag(0,-9.5,16.393,1.955,orange,6.842)
    for y in [-11.5,-8.304]:
        rod((-4.181,y,11.42),(4.181,y,11.42),.086,gold)
    # The pair of teal fan cassettes sits just above the cargo elevator.
    for s in [-1,1]:
        box((s*1.44,8.854,6.373),(2.602,3.404,.918),rust,.097)
        for y in [7.779,9.934]:
            with at((s*1.44,y,7.332),scale=2.18):
                booster((0,0,0))
        for y in [7.045,10.612]:
            box((s*1.44,y,6.977),(2.385,.147,.259),blue)
    for i in range(10):
        box((0,12.577,2.714+i*.344),(1.982,.322,.143),gold if i%3==0 else steel)


def trailbike():
    for y,r in [(-.923,.502),(.862,.548)]:
        for s in [-1,1]:
            tire(0,y,r,r,s,.583,teal)
            beam((s*.187,y,r),(s*.152,y*.62,1.158 if y<0 else .748),.077,steel)
        box((0,y*.878,r*1.981),(.392,.554,.107),cream,.022,(.29 if y<0 else -.27,0,0))
    box((0,0,.57),(.44,1.09,.35),ink,.034)
    box((0,-.25,.9),(.488,.676,.39),teal,.057,(.261,0,0))
    box((0,.33,.929),(.396,.787,.184),tread,.036,(-.124,0,0))
    for s in [-1,1]:
        box((s*.236,-.225,.856),(.044,.45,.142),cream,.013,(.245,0,0))
        rod((s*.235,-.15,.52),(s*.327,.83,.862),.077,iron,9)
        rod((0,-.549,1.191),(s*.398,-.391,1.271),.037,black)
        box((s*.348,-.433,1.302),(.211,.105,.092),orange,.016)
    box((0,-.637,1.162),(.387,.242,.367),teal,.027,(.295,0,0))
    box((0,-.762,1.133),(.277,.038,.112),light,.008,(.295,0,0))
    flag(-.18,.58,1.035,.894,orange,.688)


def ride(name):
    if name=='ride':
        setup((6.1,10.08,4.287),(3.55,-4.44,2.26),27,roll=-3)
        basin()
        gate(*horizon(-7,89),9,19,0)
        with at((-3,-22,0)):
            truck()
            wake(4,11,.92,False)
            wake(-4,11,.87,False)
        with at((4,.12,.014),(0,0,-.153)):
            frames.build(globals(),'spar')
            pilot((.338,.01,.82),cream)
            pilot((-.338,.01,.82),orange)
            wake(-1.22,1.98,.43,False)
            wake(1.22,1.98,.33,False)
    elif name=='board':
        setup((12.4,11.31,8.824),(4.372,6.411,5.973),28,roll=-7)
        basin()
        gate(*horizon(-13,92),9,19,-1.1)
        truck()
        with at((8.223,7.141,5.59),(.043,-.32,-1.242)):
            diver('jets',True)
        with at((9.5,5.8,0)):
            frames.build(globals(),'spar')
            pilot((.338,.01,.82),cream)
            wake(1.09,2,.72)
    elif name=='deck':
        setup((4.52,12.291,7.489),(1.554,8.677,7.29),22)
        basin()
        truck()
        with at((-2.87,10.605,5.912),(0,0,1.23)):
            diver(paint=teal)
    elif name=='rig':
        setup((27,-16,14),(0,0,8.1),ortho=41,mood='bay')
        box((0,0,-.061),(600,600,.12),'45535a')
        truck()
        with at((7,0,0)):
            frames.build(globals())
        with at((8,-4,0)):
            diver()
    elif name=='bike':
        setup((4.626,-5,2.46),(0,0,.951),ortho=4.201,mood='bay')
        box((0,0,-.061),(500,500,.12),'45535a')
        trailbike()
    shoot(name,1800,1012)


def stage(api,name):
    globals().update({k:v for k,v in api.items() if not k.startswith('_') and k!='stage'})
    if name in ('ride','board','deck','rig','bike'):
        ride(name)
    else:
        world(name)


def cliff(x,y,h,r,snow=False):
    for i in range(13):
        d=h*(1-i/16)
        a=i*2.4
        k=r*(.37 if i else .77)
        b=x+r*.77*cos(a)*(i!=0)
        c=y+r*.77*sin(a)*(i!=0)
        col=pick(['243442','4d5b68','6b7a82','41515b'] if snow else ['324647','37514c','233c3c'])
        rod((b,c,-10),(b+h*.103,c,d),k*1.47,col,7,k)
        if snow:
            rod((b+h*.103,c,d-.22),(b+h*.103,c,d+.91),k*1.05,'e2eff6',7,k*.824)


def tree(x,y,z,r):
    rod((x,y,z),(x,y,z+r),.044*r,shade,7)
    for j in range(3):
        rod((x,y,z+r*(.14+j*.21)),(x,y,z+r*(.733+j*.21)),r*(.25-j*.039),
            ['123438','255453','357268'][j],7,.04)


def marsh():
    box((0,0,-.31),(600,600,.54),'19767b')
    for i in range(29):
        x,y=horizon(rand(-84,84),rand(43,149))
        cliff(x,y,rand(16,48),rand(5,14))
    for i in range(380):
        x,y=horizon(rand(-29,29),rand(2,59))
        box((x,y,-.032),(.015+rand(.0,.7),rand(.06,.414),.01),pick(['46b3a4','72d1b8','1d535c','8bc8c4']))
    for i in range(46):
        d=rand(6,68)
        u=pick([-1,1])*rand(.2,.7)
        x,y=horizon(d*u,d)
        rod((x,y,-.74),(x,y,.451),2.034,'28493c',9,1.518)
        for j in range(4):
            tree(x+rand(-1,1),y+rand(-1,1),.45,rand(1.3,6))
        for j in range(20):
            x1,y1=x+rand(-2,2),y+rand(-2,2)
            beam((x1,y1,0),(x1+.21,y1,rand(.62,1.9)),.109,pick(['439566','a0b65f','e3b449']))
    for j in range(150):
        x,y=horizon(rand(-24,24),rand(2,56))
        box((x,y,rand(.22,7.83)),(.03,.03,.06),pick([light,ice,gold]))


def rail(a,b,h=.96):
    a,b=V(a),V(b)
    n=math.ceil((b-a).length/1.57)
    for i in range(n+1):
        p=a.lerp(b,i/n)
        rod(p,p+up*h,.049,iron)
    for height in [h*.416,h]:
        rod(a+up*height,b+up*height,.051,gold)


def dock():
    gate(0,3.34,8.62,11.79)
    for x in [-8,8]:
        for y in [-3,3]:
            box((x,y,1.09),(.64,.64,8.57),rust,.039)
            beam((x,y,.12),(x*.446,y,4.127),.434,steel)
    # Suspended ferry landing. Lower ramps and upper member walkways are continuous.
    for i in range(-6,7):
        for j in range(-3,4):
            box((i*1.488,j*1.48,3.97),(1.463,1.446,.289),pick([iron,steel,'706b56']),.016)
    for s in [-1,1]:
        rail((s*9.43,-4.96,4.114),(s*9.43,4.97,4.114))
        rail((s*9.43,-5.03,4.114),(s*3.4,-5.03,4.114))
        for y in [-4.55,4.45]:
            rod((s*9.293,y,3.925),(s*7,3.26,17.92),.083,iron)
        for j in range(16):
            box((s*2.901,-5.23-j*.905,4.008-j*.241),(.187,.981,.123),gold,0,(.256,0,0))
    box((0,-12.18,2.01),(6.08,15.105,.47),iron,0,(.257,0,0))
    with at((-.61,-1.39,4.126),(0,0,-.19)):
        frames.build(globals(),'keel','lift')
    with at((2.93,-2.51,4.126),(0,0,.66)):
        trailbike()
    with at((3.71,-.55,4.126),(0,0,-.74)):
        diver(paint=teal)
    for s in [-1,1]:
        for i in range(6):
            with at((s*(6.923+i%3*.571),-3.215,4.356+i//3*.498)):
                cage((0,0,0),pick([teal,iron,gold]))
    for j in range(2):
        box((-4.11,2.68,5.48+j*2.87),(8.32,4.113,2.71),teal if j else rust,.108)
        for i in range(8):
            box((-7.646+i*.956,.599,5.664+j*2.84),(.733,.14,1.052),ink)
            box((-7.646+i*.956,.513,5.869+j*2.84),(.692,.052,.377),light)
        box((-4.11,2.47,6.9+j*2.87),(9.12,5.617,.253),bone,.046)
    box((-4.04,-.754,7.03),(8.883,2.443,.256),iron)
    rail((-8.32,-1.88,7.158),(.313,-1.88,7.158))
    box((-3.69,-.915,9.413),(9.333,3.28,.142),orange,0,(.235,0,0))
    for i in range(15):
        box((4.808-i*.319,.016,4.254+i*.197),(.377,1.737,.17),steel)
    rail((4.876,.883,4.315),(.177,.883,7.201))
    for x in [5.744,8.302]:
        box((x,2.087,8.8),(.463,.421,9.38),gold,.034)
    for h in [8.44,10.837,13.02]:
        beam((5.744,2.087,h-2.425),(8.302,2.087,h),.19,iron)
        beam((5.744,2.087,h),(8.302,2.087,h-2.425),.19,iron)
    box((4.206,2.087,13.371),(11.911,.87,.65),gold)
    for x in [-1.259,1.647]:
        rod((x,2.087,13.068),(x,2.087,10.801),.052,ink)
    cage((1.647,2.087,10.59),orange)
    # Beacon and hanging power drops.
    rod((-6,2,9.946),(-6,2,14.36),1.075,bone,12,.76)
    rod((-6,2,14.36),(-6,2,15.54),.799,light,12)
    rod((-6,2,15.54),(-6,2,16.69),1.376,rust,12,.116)
    for x in [-8.242,8.334,0]:
        flag(x,2.101,10 if x<0 else 13.685,2.686,red,2.681)
    for i in range(28):
        x=-8.7+i*.624
        z=10.832-2.558*cos(x*.178)
        rod((x,-2,z),(x+.624,-2,10.832-2.558*cos((x+.624)*.178)),.027,black)
        rod((x,-2,z-.137),(x,-2,z),.071,light,8)


def world(name):
    if name=='pass':
        setup((7,-10.1,4.951),(-1.342,1.411,2.22),27,roll=-6,mood='alpine')
        for i in range(46):
            d=rand(34,171)
            u=rand(-.92,.92)
            cliff(*horizon(d*u,d),rand(19,65)*max(.18,abs(u)*2.2),rand(6,14),True)
        for i in range(31):
            x,y= -9.65+i*.621,11+i*.513
            box((x,y,-1.142+i*.297),(1.34,4.903,.527),steel,0,(0,-.357,.657))
            if i%5==0:
                box((x,y,-18.628+i*.296),(1.098,1.184,34.9),iron)
                flag(x,y,-.822+i*.296,3,orange,1.78)
        for j in range(160):
            x,y=rand(-17,17),rand(-9,6)
            h=rand(-.64,.062) if abs(x)<2 else rand(-.214,1.722)
            box((x,y,h-2),(1.928,2.797,3.833),pick([iron,steel,'dfe8e9','a3b4b9']),.041,(rand(-.14,.14),rand(-.24,.24),rand(0,3)))
        box((0,-2,-.63),(5.284,17.13,1.162),'87949a')
        with at((0,0,.317),(.103,-.182,.15)):
            frames.build(globals(),'mantle')
        for j in range(600):
            x,y=horizon(rand(-9,9),rand(2,30))
            box((x,y,rand(.114,14)),(.021,.023,.084),cream,0,(.39,.866,0))
    elif name=='fen':
        setup((4.1,-8,3.36),(-.76,2,2.084),28,mood='fen')
        marsh()
        gate(*horizon(-9,57),4,11,.375)
        for j in range(-6,17):
            box((0,j*1.702,.038),(3.577,1.654,.329),steel,.039,(.016,.04*sin(j),0))
            for s in [-1,1]:
                box((s*1.62,j*1.702,.267),(.114,1.671,.109),gold)
                if j%3==0:
                    flag(s*1.632,j*1.702,.294,1.523,orange,.632)
        for i in range(8):
            x=6.952
            y=1+i*6
            box((x,y,4.263),(1.79,1.621,10.637),iron,.074)
            box((x,y,9.475),(4.899,5.791,.756),steel,.095)
            rail((x-2.264,y-2.731,9.877),(x-2.264,y+2.731,9.877))
        with at((1.08,.876,.206),(0,0,.24)):
            trailbike()
        with at((-.666,-.519,.206),(0,0,3.22)):
            diver()
    else:
        if name=='home':
            setup((17,-32,15.812),(0,0,9.89),30,mood='fen')
        elif name=='roof':
            setup((-8.824,-1.67,9.99),(-1,-13.413,6.148),25,mood='fen')
        else:
            setup((2.33,4.47,2.096),(.233,1.427,1.351),26,mood='fen')
        marsh()
        if name!='build':
            dock()
        else:
            box((0,0,-.196),(16,14,.378),iron)
            for i in range(-6,7):
                box((i,0,.004),(.967,13.862,.017),steel)
            for s in [-1,1]:
                box((s*1.803,0,.021),(.107,13.862,.018),gold)
                box((s*4,0,3.428),(.331,.43,7.084),rust)
                rail((s*6.1,-6.42,0),(s*6.1,6.42,0))
                flag(s*3.476,-4.45,0,4,orange,2.4)
            frames.build(globals(),'keel','lift')
            with at((-2.344,.198,0),(0,0,1.347)):
                diver(paint=teal)
            lamp((-.7,.7,.8),'bef1ff',2.244)
        if name=='roof':
            gate(*horizon(-1,54),6,10,.3)
            box((-6.691,-3.672,6.971),(4.378,3.4,.232),steel)
            with at((-6.255,-4.568,7.089), (0,0,.638)):
                diver()
        if name=='build':
            # Wrist terminal and a loose fan held up against the socket.
            with at((2.33,4.47,2.096),(1.37,0,2.54)):
                with at((.35,-.221,-.618),(.016,.246,-.24),.388):
                    beam((0,0,.08),(.677,-.37,1.28),.335,orange,edge=.037)
                    box((0,0,-.103),(.373,.334,.297),ink,.045)
                    with at((0,.139,-.457),(1.571,0,0)):
                        booster((0,0,0))
            for i in range(64):
                box((rand(-1.388,-.939),rand(.18,.678),rand(.42,1.76)),(.011,.013,.046),fire,0,(.4,rand(-.64,.18),0))
    shoot(name,1920,1024)
