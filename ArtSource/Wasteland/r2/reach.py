"""Three cuts of the Belfry outpost and an identical view through three storms."""
from __main__ import *
from kits import assembly,keel,lampbar
from crew import suit
from layout import house

def cliff(x,y,z,r,depth=80,small=False):
    # Cluster columns into ledges, then cut through the same rock beds horizontally.
    for i in range(9 if small else 28):
        u,v=rand(-1,1),rand(-1,1)
        X,Y=round((x+u*r)*2)*.5,round((y+v*r)*2)*.5
        W,D=(round(rand(.29,.91)*r*2)*.5 for j in range(2))
        Z=round(z+(1-u*u-v*v)*r*rand(.6,2.4))
        box((X,Y,Z-depth*.5),(W,D,depth),pick(['stone','rock','basalt','shale']))
        if not small:
            for j in range(4):
                h=pick([.5,1,2])
                box((X,Y,Z-rand(.5,23)-h/2),(W+.5,D+.5,h),pick(['stone','rock','shale']))
            for j in range(5):
                box((X+rand(-W/2,W/2),Y+rand(-D/2,D/2),Z),
                    (rand(.5,W),rand(.5,D),rand(.5,2)),pick(['rock','basalt','shale']))


def ladder(x,y,z,h):
    for s in [-1,1]:
        rod((x+.332*s,y,z),(x+.332*s,y,z+h+.413),.043,accent)
    for j in range(int(h/.31)+1):
        rod((x-.338,y,z+j*.31),(x+.338,y,z+j*.31),.029,nick)


def turbine(radius):
    # A dead tidal wheel, girders interrupted where the rim has come away.
    for j in range(64):
        if 26<=j<=29:
            continue
        a=j*pi/32
        with at(rot=(0,a,0)):
            box((0,0,radius),(radius*.097,2.07,radius*.094),trim if j%4 else paint,.047)
            for s in [-1,1]:
                box((0,s*1.053,radius),(radius*.094,.192,radius*.033),steel,.022)
                if j%4==0:
                    box((0,s*1.17,radius),(.457,.137,.22),dial)
    for j in range(9):
        if j==4:
            continue
        with at(rot=(0,j*pi*2/9,0)):
            for b in range(6):
                if j in (2,7) and b>1:
                    continue
                box((radius*b*.025,0,(.195+b*.141)*radius),
                    ((.067+b*.028)*radius,.951,radius*.15),rust if b<2 else steel,
                    .041,(0,.19,.32))
    rod((0,-1.528,0),(0,1.53,0),radius*.17,iron,32)
    for t in [-1,1]:
        rod((0,t*1.53,0),(0,t*1.953,0),radius*.134,paint,32)
        ring((0,t*1.968,0),(0,1,0),radius*.11,.14,brass)


def span(x,y,z,n,turn=0,broken=True):
    with at((x,y,z),(0,0,turn)):
        for i in range(n):
            a=6*i
            if i in (3,4) and broken:
                continue
            box((a,0,0),(5.971,4.5,.65),'shale',.047)
            for s in [-1,1]:
                box((a,2.071*s,-.58),(5.968,.252,.776),steel)
                box((a,2.071*s,.644),(5.984,.237,.71),trim)
                for j in range(3):
                    box((a-2+j*2,2.204*s,.58),(.69,.055,.167),accent)
            if i%3==0 or i==5:
                for s in [-1,1]:
                    box((a,s*1.38,-28.6),(1.86,1.3,56),'stone')
                    beam((a,s*1.38,-6),(a+2.764,s*1.38,-.686),.606,trim)
                box((a,0,-8),(2.318,4.435,1.223),rust)
        for s in [-1,1]:
            cable((-3,s*2.1,-.63),(6*n-3,s*2.1,-.63),9.3,.104)


def gorge():
    box((0,0,-53),(470,470,2),'basalt')
    for i in range(24):
        a=i*pi/12
        r=rand(75,119)
        cliff(r*cos(a),r*sin(a),rand(6,48),rand(9,22),143,True)
    for x,y,z,r in [(-52,12,12,8),(-38,-19,18,7),(18,46,11,7),(49,7,32,12),
                    (-22,50,4,11),(-32,30,-4,7),(6,65,38,9),(-15,9,-27,6)]:
        cliff(x,y,z,r,128)
    for x,y,z in [(-41,34,12),(6,57,24),(-41,-22,19)]:
        with at((x,y,z),(0,0,.57)):
            turbine(16)
    span(-42,21,5,11,.16)
    span(-41,7,-14,9,-.28,False)
    for i in range(7):
        x=-33+5*i
        h=rand(7,26)
        box((x,31,h-8),(1.5,2.3,17),steel)
        box((x,31,h),(.958,1.2,2.77),paint)
        box((x,31,h+1.431),(.354,.489,.198),tail)
        cable((x,31,h),(-42,18,14),7,.064)
    # Carry the lines over the boarding path for the deck views.
    anchor=9 if name.startswith(('base','storm-','summit')) else 22
    cable((-15,28,19),(12,2,anchor),5,.053)
    cable((-15,28,19),(11,3,anchor),5.72,.044)


def dust(amount=420,x=12,y=17):
    for j in range(amount):
        p=(rand(-x,x),rand(-y,y),rand(.01,6.76))
        w=rand(.006,.039)
        box(p,(w*rand(1,3.6),w,w),pick(['silt','silt','stone','shale',spark if j%11==0 else 'rock']),0,(0,-.24,.32))


def road(width=7,dist=19):
    box((0,0,-18),(width*2,dist*2,35.975),'shale')
    for i in range(2*dist):
        y=-dist+i
        for s in [-1,1]:
            box((s*(width+.19),y,-18),(rand(.67,2.94),1,36+rand(-.47,.47)),pick(['stone','basalt','rock']))
            box((s*width,y,-rand(1.48,12)),(2.63,1,.5),'basalt')
        if i%4!=0:
            box((width*.63,y,.003),(.103,.977,.009),accent)
    for j in range(1600):
        x,y=rand(-width,width),rand(-dist,dist)
        w=rand(.02,.14) if abs(x)<width*.76 else rand(.053,.57)
        box((x,y,0),(w,w*rand(.49,2),w*rand(.21,.98)),pick(['basalt','stone','shale','silt']))
    for j in range(81):
        y=rand(-dist,dist)
        for s in [-1,1]:
            box((s*1.245+rand(-.19,.19),y,.001),(rand(.019,.078),rand(.138,1.35),.004),
                pick(['basalt','stone','shale']))
    for j in range(-dist+1,dist,4):
        with at((-width+.17,j,.086)):
            box((0,0,.32),(.32,.32,.927),iron,.031)
            box((0,0,.61),(.36,.33,.198),paint,.022)
            box((0,0,.723),(.248,.214,.051),dial)


def base(phase):
    gorge()
    cliff(4,12,-12,7)
    road(6,9)
    with at((-2,8,8),(0,0,.34)):
        turbine(12)
    assembly(0,house(0,phase),True)

    for x in [-1.793,1.793]:
        box((x,.04,.303),(.164,3.64,.019),accent)
        box((x,-3.579,.12),(.36,1.358,.153),trim,.012,(.192,0,0))
    with at((-.021,-.23,.26)):
        keel(0,True)
    for x in [-2.621,1.52]:
        box((x,2.119,1.45),(.176,.134,1.9),steel)
        box((x,2.119,2.252),(.128,.212,.65),dial)
    for x in [-3,-1,0,1]:
        box((x,-2.067,2.861),(.719,.125,.07),light)
    ladder(-3.468,-2.188,.257,3.084)
    for x in [-2.26,2.26]:
        box((x,-2.09,1.432),(.253,.116,2.3),trim,.018)
        for j in range(10):
            box((x,-2.16,.39+j*.221),(.207,.029,.062),accent,0,(0,.37,0))
        box((x,-2.154,2.622),(.195,.112,.149),dial)
    if phase:
        for y in [.47,.78]:
            hose([(.137,y,3.056),(.137,y,4.931),(-.378,y,5.48),(-1.13,y,5.48)],.112,rust,16)
            for j in range(5):
                ring((.137,y,3.14+.415*j),up,.112,.018,nick,16)
        ladder(-.627,-.711,3,2.529)
        for x in [-3.087,-1.06]:
            box((x,-.091,4.041),(1.47,.043,1.246),glass)
            box((x,-.136,4.612),(1.196,.04,.04),dial)
        for x in [-3.18,-.787]:
            rod((x,1.613,5.15),(x,1.613,7.742),.073,steel)
            box((x,1.631,7.78),(.142,.149,.18),tail)
            cable((x,1.613,7.546),(3.812,9.126,11.486),2.7,.034)
        for j in range(5):
            box((-2.2+j*.402,1.4,5.6),(.29,.816,.56),trim,.028)
        if phase==1:
            with at((2.08,.811,3),(0,0,-.62)):
                suit('rook')
    for x in [-4.61,4.88]:
        for j in range(3):
            with at((x,.735,j*.47)):
                box((0,0,.229),(.71,.883,.442),trim if j==1 else paint,.023)
                for t in [-1,1]:
                    box((t*.224,0,.229),(.054,.898,.464),steel,.01)
    for y in [2.58,-1.23]:
        rod((-4.58,y,-.19),(-4.58,y,6.816),.094,iron)
        box((-4.58,y,6.817),(.19,.193,.103),dial)
        cable((-4.58,y,6.736),(-15,9,12),2.92,.039)
        cable((-4.58,y,6.386),(-15,9,12),4.195,.024)
    if phase==2:
        for j in range(89):
            x,y,z=rand(2.61,5.234),rand(-3.217,.781),rand(.242,3.163)
            w=rand(.054,.25)
            box((x,y,z),(w,w*.82,w*.95),pick([rust,iron,steel,trim]),.005,(z,x,y))
        for j in range(130):
            x,y,z=rand(2.817,5.285),rand(-2.712,.291),rand(.262,3.893)
            box((x,y,z),(.019,.019,rand(.019,.184)),pick([spark,tail]),0,(0,.832,-.22))
    with at((-2.735,-2.635,.254),(0,0,.633)):
        suit()
    dust(235)
    area((0,-1.653,1.7),(0,1.628,1),192,2.2,'fdaa48')


def shot(key):
    if key=='summit':
        setup((5.847,-6.96,4.07),(-4.75,.941,-1.431),lens=31,mist=124,look='oxide',roll=-4)
        gorge()
        span(-36,-4,-6,7,.29)
        cliff(-12,14,-12,5,80)
        for j in range(12):
            for t in range(14):
                x,y=1+j*.75,-9+t*.9
                z=-.24*(max(0,t-10)+max(0,1-j))
                box((x,y,z-19),(.75,.9,38),pick(['shale','basalt','rock']))
                for m in range(4):
                    w=rand(.021,.176)
                    box((x+rand(-.32,.32),y+rand(-.389,.389),z),(w,w*.84,w*.48),'stone')
        with at((1.531,-.807,.023),(0,0,-2.503)):
            suit('diver',False,6)
        for s in [-1,1]:
            cable((1.612,1.23+s*1.17,.12),(-12,17,-5.12),3,.048,steel)
        dust(619,11,11)
        area((4,-3,5),(1,-1,1),580,3.2,'ffda9e')
        finish(2112,1136)
    elif key.startswith('base'):
        setup((10.68,-15.86,7.912),(0,.45,2.523),lens=44,mist=145,look='fjord')
        base(int(key[-1]))
        finish(1680,1090)
    else:
        look=key.split('-')[1]
        setup((5.62,-7.52,2.66),(-1.046,-.26,1.242),lens=37,mist=108,look=look,roll=-3)
        gorge()
        road(4,11)
        keel(0)
        with at((-2.837,-2.756,.023),(0,0,.94)):
            suit()
        dust(644,8,9)
        area((2.3,-4.21,5.318),(0,-.56,1.382),548,4.47,looks[look][6])
        finish(1920,1080)


def overlook():
    setup((14.2,-6.65,13.07),(-11.917,14.728,-3.2),lens=26,mist=124,look='fjord',roll=3)
    gorge()
    span(-38,1,-4,9,.118)
    with at((-3.7,5.02,-3.64),(0,0,1.689)):
        keel(0,True)
    with at((-14.2,22.67,16),(0,0,.336)):
        turbine(11)
    for y in range(7):
        for x in range(8):
            box((12+x,-5+y,-17),(1,1,53.5),'shale' if x%4 else 'basalt')
    for j in range(9):
        box((12,1-j,9.756),(1,.918,.041),trim,.012)
    with at((12.41,-2.35,9.803),(0,0,-2.12)):
        suit('rook')
    for x,y,z in [(11.721,1.254,10.438),(15.463,.973,9.747)]:
        box((x,y,9.36),(.258,.314,2.564),iron)
        cable((x,y,z),(-9,24,3),2.386,.034)
    area((15,-6,13),(12,-2,11),577,3,'ffbc74')
    dust(555,22,14)
    finish(2056,1096)


def fitting(fitted):
    # Eye height in the work bay. Actual 3 x 2 slab from the comparison.
    eye=V((2.933,-3.519,1.985))
    aim=V((1.25,-2.125,1.625))
    setup(eye,aim,lens=30,mist=93,look='oxide')
    gorge()
    assembly(0,house(0),True)
    road(6,9)
    keel(0,missing=None if fitted else (4,-10,6))
    for j in [-3,-2,2,3]:
        box((j,-1.23,2.724),(.166,1.283,.046),light)
        box((j,.51,2.724),(.166,1.283,.046),light)
    area((1.71,-3.04,2.611),(1,-1.663,.82),151,1.743,'c0edff')
    area((-1.64,-1.761,2.649),(1,-1.38,1.43),106,1.34,'ffae4f')
    area((2.91,1.671,2.488),(1,-1.38,1.12),168,1.672,'ffac43')
    with at((2.465,-.195,.249),(0,0,-.35)):
        suit('caisson')
    if not fitted:
        for i in range(3):
            for a in [-1,1]:
                for b in [-1,1]:
                    start=[1.25,-2.125,1.625]
                    span=[.5,.75,.25]
                    start[(i+1)%3]+=a*span[(i+1)%3]/2
                    start[(i+2)%3]+=b*span[(i+2)%3]/2
                    start[i]-=span[i]/2
                    end=start.copy()
                    end[i]+=span[i]
                    rod(start,end,.006,beacon,8)
        for y in [-2.25,-2]:
            rod((1,y,1.75),(1.5,y,1.75),.002,beacon,6)
        rod((1.25,-2.5,1.75),(1.25,-1.75,1.75),.002,beacon,6)
    # Left hand carrying a spare key. The block is fixed to the view frame.
    with at(eye,render.cam.rotation_euler):
        with at((-.231,-.159,-.562),(.328,-.421,.142),.748):
            from kits import block
            block(0,0,trim)
            box((0,-.151,.033),(.186,.102,.241),rubber,.025)
            for j in range(4):
                box((-.079+j*.049,-.084,.137),(.046,.098,.068),hide,.013)
            box((.124,-.048,.05),(.06,.149,.107),rubber,.019)
            box((0,-.234,.226),(.217,.229,.267),paint,.029,(-.318,0,0))
    finish(1760,988)
