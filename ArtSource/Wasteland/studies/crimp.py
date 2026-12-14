"""CRIMP. A walking dive tender that hooks a tide crack to brace a winch load.

The heavy jaw is also the outrigger. Its opposite hand picks through the wrack.
Dimensions in metres. The exposed shoe accepts one 250 mm instrument cassette.
"""
from math import cos, hypot, pi, sin
from random import Random

import choir
from studio import at, beam, box, brass, hose, iron, mesh, nick, paint, rod, rubber, steel, trim

VIEWS = [
    ((1.05, -3.29, 1.25), (-.078, -.06, .51), 40),
    ((1.25, 1.69, 3.11), (-.064, .0, .446), 32),
    ((-1.72, -2.05, 1.44), (-.052, 0, .59), 37),
]
SUN = (-.48, -.76, .82)
SKY = ('ffceb4', '4265ad', 'fff3ce')
FOG = 17
ivory, coral, black, cyan, amber = 'ffebbc', 'bd241b', '10162a', '+50ffff', '+ff9c39'


def pivot(x, y, z, r, depth, case=ivory):
    """Through pin with a sunken hexagonal drive on either side."""
    rod((x,y-depth,z), (x,y+depth,z), r, rubber, 32)
    for s in (-1, 1):
        pos = depth
        for radius, length, material, count in (
                (.93,.13,case,32), (.72,.046,nick,32), (.61,.06,iron,24),
                (.37,.11,brass,6), (.18,.02,black,6)):
            end = pos + r*length
            rod((x,y+pos*s,z), (x,y+end*s,z), r*radius, material, count)
            pos = end


def forge(y, stations, material, edge=.003):
    """Swept, clipped rectangular section along a bent forging in the XZ plane."""
    vertices, faces = [], []
    for i, (x,z,w,d) in enumerate(stations):
        a = stations[max(i-1,0)]
        b = stations[min(i+1,len(stations)-1)]
        dx, dz = b[0]-a[0], b[1]-a[1]
        k = w / hypot(dx,dz)
        for u,v in ((-.72,-1),(.72,-1),(1,-.6),(1,.6),(.72,1),(-.72,1),(-1,.6),(-1,-.6)):
            vertices.append((x+u*k*dz, y+v*d, z-u*k*dx))
        if i:
            for j in range(8):
                p, q = 8*(i-1)+j, 8*(i-1)+(j+1)%8
                faces.append((p,q,q+8,p+8))
    end = len(vertices)
    faces.extend((tuple(range(7,-1,-1)), tuple(range(end-8,end))))
    mesh(vertices,faces,material,edge)


def anchor():
    # Crescent shell sits outside the load path. The red cheek leaves the
    # inner rack exposed, so the throat reads even against dark water.
    y = -.103
    beam((-.20,y,.44), (-.537,y,.622), .105, steel, .123, .011)
    beam((-.21,y,.486), (-.422,y,.667), .085, ivory, .09, .012)
    rod((-.26,y-.046,.397),(-.48,y-.046,.546),.027,brass,20)
    pivot(-.227,y,.477,.085,.098,paint)
    forge(y,[(-.48,.592,.092,.078),(-.688,.628,.137,.094),(-.822,.784,.138,.096),
             (-.858,.966,.117,.078),(-.797,1.126,.094,.062),
             (-.651,1.22,.064,.042),(-.483,1.25,.02,.021)],steel)
    outer = [(-.53,.585,.097,.102),(-.723,.65,.136,.114),(-.852,.798,.134,.12),
             (-.886,.962,.121,.098),(-.822,1.131,.093,.078),
             (-.681,1.225,.064,.058),(-.556,1.248,.031,.044)]
    forge(y,outer,paint,.008)
    forge(y,[(-.707,1.214,.067,.061),(-.62,1.247,.054,.055),
             (-.494,1.253,.026,.038),(-.439,1.227,.007,.018)],ivory)
    forge(y,[(-.85,1.052,.132,.102),(-.828,1.112,.115,.091)],ivory)
    forge(y,[(-.87,1.005,.132,.107),(-.862,1.027,.132,.104)],ivory)
    for s in (-1,1):
        forge(y+s*.114,[(-.57,.584,.032,.007),(-.722,.679,.047,.008),
                        (-.819,.811,.041,.008),(-.845,.931,.029,.005)],coral)
        for j in range(5):
            x, z = -.698-j*.033, .662+j*.043
            box((x,y+s*.124,z),(.052,.009,.019),iron,.002,(0,-.35,0))
        for x,z in [(-.759,.744),(-.818,.951),(-.62,.57),(-.931,.801)]:
            rod((x,y+s*.1,z),(x,y+s*.125,z),.009,nick,8)
    for x,z,angle in ((-.721,.777,.59),(-.753,.873,.22),(-.752,.963,-.18),(-.718,1.05,-.55)):
        box((x,y,z),(.084,.106,.034),nick,.004,(0,angle,0))
    # Independent opposing finger and its visible hydraulic drive.
    forge(y,[(-.513,.605,.077,.085),(-.389,.764,.067,.064),
             (-.356,.929,.046,.055),(-.404,1.047,.016,.037)],ivory,.005)
    forge(y,[(-.363,.907,.051,.056),(-.379,.999,.04,.049),
             (-.439,1.068,.007,.026)],iron)
    for z in (.795,.864,.928):
        box((-.425,y,z),(.064,.082,.022),brass,.003,(0,-.34,0))
    rod((-.665,y,.625),(-.438,y,.777),.023,iron,16)
    rod((-.546,y,.703),(-.412,y,.795),.014,nick,16)
    pivot(-.51,y,.606,.136,.13)
    for s in (-1,1):
        for j in range(7):
            a = (j-3)*.28
            box((-.51+.109*sin(a),y+s*.149,.606+.109*cos(a)),
                (.021,.006,.012),cyan if j<3 else iron,.001,(0,a,0))


def leg(s, row):
    # Knees run outboard. Each pair has two telescoping shins and a split shoe.
    y = row*.178
    hip = (s*.184, y, .369)
    knee = (s*(.528-abs(row)*.108), row*.359, .36+row*.042+(s*.027))
    foot = (s*(.698-abs(row)*.151), row*.533-.025, .058)
    x,y,z = knee
    beam(hip,knee,.074,iron,.092,.008)
    beam((hip[0],hip[1],hip[2]+.044),(x,y,z+.047),.082,ivory,.048,.008)
    pivot(*hip,.063,.062,steel)
    pivot(*knee,.062,.057,paint)
    mid = tuple(.45*a+.55*b for a,b in zip(knee,foot))
    beam(knee,mid,.093,paint,.073,.011)
    beam(mid,foot,.047,steel,.052,.004)
    for offset in (-.045,.045):
        p = (x,y+offset,z)
        q = (foot[0],foot[1]+offset,foot[2])
        rod(p,q,.012,nick,12)
        rod(p,(mid[0],mid[1]+offset,mid[2]),.019,iron,14)
    beam((x,y-.056,z),(mid[0],mid[1]-.056,mid[2]),.018,ivory,.012,.002)
    pivot(*foot,.042,.052,iron)
    x,y,z = foot
    for t in (-1,1):
        tip = (x+s*.074,y+t*.063,.015)
        beam((x,y+t*.025,z),tip,.034,ivory,.033,.005)
        box(tip,(.079,.047,.03),rubber,.005,(0,0,t*s*.29))


def head():
    # One continuous diving mask. A raised brow and a broken luminous arc
    # let the eye line be read beside the much larger circular arm bearing.
    with at((.046,-.227,.482),(.055,0,.118)):
        box((0,0,0),(.419,.235,.25),ivory,.049)
        box((0,-.078,0),(.392,.124,.199),iron,.034)
        box((0,-.109,0),(.362,.101,.171),black,.031)
        box((0,-.163,.013),(.191,.012,.038),cyan,.006)
        for s in (-1,1):
            box((.118*s,-.161,.025),(.064,.012,.037),cyan,.006,(0,-s*.39,0))
            box((.154*s,-.157,.046),(.009,.013,.019),cyan,.002)
            box((.163*s,-.134,-.076),(.055,.084,.064),ivory,.01,(0,s*.45,0))
            rod((s*.196,-.028,0),(s*.225,-.028,0),.079,steel,28)
            rod((s*.225,-.028,0),(s*.236,-.028,0),.061,paint,24)
            rod((s*.236,-.028,0),(s*.241,-.028,0),.036,iron,12)
            for i in range(3):
                box((s*(.081+i*.017),-.162,-.047),(.009,.009,.012),trim)
        box((0,-.069,.109),(.387,.217,.05),paint,.019)
        box((.084,-.074,.136),(.051,.179,.006),ivory,.002)
        box((0,-.086,-.107),(.216,.124,.078),steel,.014)
        for j in range(-3,4):
            box((j*.023,-.149,-.107),(.012,.009,.041),black,.002)
        pivot(.122,-.125,.098,.033,.055,brass)


def fitting(loaded):
    # The fitting is centred on the horizontal back, forward of the cable reel.
    with at((0,.087,.623)):
        box((0,0,-.022),(.25,.25,.044),steel,.006)
        box((0,0,.001),(.225,.225,.009),black,.004)
        for s in (-1,1):
            box((s*.114,0,.012),(.022,.24,.024),brass,.003)
            box((0,s*.105,.007),(.207,.021,.009),ivory,.002)
            box((s*.064,0,.008),(.021,.158,.008),nick,.001)
            box((s*.126,0,-.006),(.01,.087,.02),cyan,.002)
        if not loaded:
            return
        # A removable titanium cable reel with the free end parked in its cleat.
        box((0,0,.042),(.2,.225,.061),ivory,.007)
        rod((-.1,0,.147),(.1,0,.147),.075,iron,32)
        for j in range(13):
            x = (j-6)*.012
            rod((x-.005,0,.147),(x+.005,0,.147),.081,brass,36)
        for s in (-1,1):
            box((s*.103,0,.108),(.027,.107,.128),steel,.009)
            for x,d,r,m in ((.076,.02,.102,paint),(.095,.013,.087,ivory),
                            (.108,.007,.072,iron),(.114,.007,.037,nick)):
                rod((s*x,0,.147),(s*(x+d),0,.147),r,m,36)
            for j in range(6):
                with at((0,0,.147),(j*pi/3,0,0)):
                    box((s*.117,0,.054),(.007,.022,.043),paint,.002)
        hose([(.054,0,.225),(.04,.078,.219),(0,.117,.173),(0,.117,.069)],.007,brass)
        box((0,.112,.059),(.101,.026,.029),paint,.005)


def runner(loaded):
    for s in (-1,1):
        for row in (-1,0,1):
            leg(s,row)
    box((0,.035,.395),(.462,.497,.173),iron,.039)
    box((0,.073,.506),(.504,.414,.161),paint,.034)
    box((0,.067,.576),(.338,.336,.058),ivory,.017)
    for s in (-1,1):
        for j in range(5):
            box((s*.241,.011+j*.047,.512),(.045,.022,.109),coral,.005,(.23,0,0))
        box((s*.176,.261,.472),(.082,.077,.206),trim,.013)
        box((s*.176,.304,.496),(.049,.009,.022),amber,.002)
        hose([(s*.199,.197,.492),(s*.206,.303,.391),(s*.113,.325,.352),
              (s*.059,.273,.411)],.018,black,16)
    head()
    fitting(loaded)
    anchor()
    # A raised picking arm carries a living salt fruit by the thin stalk.
    beam((.217,-.114,.475),(.427,-.149,.579),.086,steel,.09,.009)
    pivot(.274,-.128,.508,.065,.061,paint)
    beam((.429,-.15,.579),(.607,-.247,.676),.063,ivory,.066,.008)
    rod((.394,-.19,.594),(.591,-.272,.709),.014,brass,12)
    pivot(.429,-.15,.579,.057,.055,ivory)
    pivot(.607,-.247,.676,.057,.054,paint)
    with at((.607,-.247,.676),(0,-.32,-.31)):
        for s in (-1,1):
            forge(0,[(0,0,.029,.035),(.082,s*.06,.032,.035),
                     (.123,s*.061,.021,.029),(.175,s*.016,.011,.02)],paint if s>0 else ivory)
        rod((.158,0,.0),(.243,0,0),.006,choir.WINE)
        for i in range(7):
            a = 2*pi*i/7
            tip = (.264+.026*cos(2*a),.046*sin(a),.046*cos(a))
            rod((.22,0,0),tip,.013,choir.HOT,8,.005)
            rod(tip,(tip[0]+.022,tip[1],tip[2]),.008,choir.GLOW,8)


def tide(rng):
    # Stepped bands of nacre. Keep the far channel clear through the big jaw.
    rand, pick = rng.uniform, rng.choice
    box((0,17,-.265),(175,155,.106),'34238b')
    for _ in range(1240):
        x,y = rand(-7,6),rand(-4,11)
        c = pick(choir.TIDE+('3c6cb6','3553a0','37409d','3e64b6'))
        if rng.random()<.15:
            c = pick(('878de4','58cdd9','b8ccff','73adc9'))
        box((x,y,rand(-.212,-.2)),(rand(.088,.8),rand(.008,.059),.005),c,0,(0,0,.31))
    # Horizontal glints collect beside the exposed rock shelves.
    for k in range(88):
        a = k*2.4
        r = rand(1.18,1.88)
        x,y = r*cos(a),r*sin(a)
        for j in range(4):
            box((x+rand(-.095,.095),y+.023*j,-.196), (rand(.027,.134),.015,.005),
                pick(('52b9ce','6ed2d7','debde5')),0,(0,0,.32))
    for x,y,w,h in [(-4.47,2.2,1.08,.67),(-6,4.21,1.22,.48),(.97,5.9,1.11,.41),
                    (2.85,5.7,1.88,1.41),(-1.56,10.4,1.46,.39),(-1.42,2.96,.55,.17)]:
        step = w*.19
        for i in range(-5,6):
            for j in range(-3,4):
                d = 1-(i*.19)**2-(j*.32)**2
                if d<0:
                    continue
                p,q = x+i*step,y+j*step
                z = h*round(d*rand(3,6))/5-.159
                box((p,q,z*.5-.14),(step,step,z+.28),pick(choir.ROCK))
                box((p,q,z),(step*1.02,step*1.01,.042),pick(choir.CRUST))
                if z>.038:
                    box((p,q,-.018),(step*1.03,step*1.03,.045),'5e9ca5')
    for x,y,z,scale,turn in [(.83,5.87,.168,.087,-.57),(-5.81,4.27,.125,.072,.71),
                              (-1.69,10.4,.18,.052,.91)]:
        with at((x,y,z),(0,0,turn),scale):
            choir.siphon(rng,False,1)


def shore():
    rng = Random(417)
    rand = rng.uniform
    # Flooded basalt columns. Small pools form where a column is missing.
    tide(Random(834))
    for i in range(-8,9):
        for j in range(-8,9):
            x,y = .309*i, .357*(j+.5*(i%2))
            r = hypot(x,y)
            if r > 1.8+rand(-.48,.26) and r<2.5:
                continue
            top = -.001 if r<.86 else rand(-.23,.038)-max(0,r-1.4)*.136
            if top < -.26:
                continue
            with at((x,y,top)):
                for size,z,h,c in ((.205,-.206,.322,'273347'),(.202,-.044,.034,'475163'),
                                   (.199,-.014,.028,rng.choice(('664e72','67557e','605278','655c8a')))):
                    rod((0,0,z-h*.5),(0,0,z+h*.5),size,c,6)
                for k in range(12):
                    px,py = rand(-.121,.121),rand(-.121,.121)
                    box((px,py,.001),(rand(.008,.046),rand(.003,.015),rand(.002,.009)),
                        rng.choice(('283344','85857a','69717b','30394a')),0,(0,0,.32))
                if .87<r<1.67 and rand(0,1)<.55 and (x<.22 or y>-.26):
                    for k in range(9):
                        a,b,h = rand(-.085,.085),rand(-.07,.07),rand(.02,.066)
                        rod((a,b,0),(a,b,h),h*.54,'de9960',9,h*.33)
                        rod((a,b,h),(a,b,h+.004),h*.31,'ffe5b4',9)
                        rod((a,b,h+.004),(a,b,h+.005),h*.19,'853c3f',9)
                    for k in range(7):
                        a,b,h = rand(-.1,.1),rand(-.08,.08),rand(.058,.19)
                        tip = (a+.4*h,b,h)
                        beam((a,b,0),tip,.019,'8c352b',.007)
                        rod(tip,(tip[0]+.009,b,h+.024),.013,'ff7835',10,.003)


def build(variant=0):
    if variant != 2:
        shore()
        runner(variant == 1)
        return

    # The split roll hoop carries a slotted saddle. The cable stays reachable.
    import kits
    VIEWS[:] = [((5.06, -8.37, 3.62), (0, -.23, 1.82), 34),
                ((1.36, -3.07, 3.86), (-.06, .0, 2.93), 31),
                ((-5, 6.28, 4.48), (0, 0, 1.82), 29)]
    tide(Random(834))
    rng = Random(449)
    for y in range(-19, 14):
        for x in range(-6, 7):
            h = -.012 if abs(x)<4 else rng.uniform(-.17, .024)
            box((x*.62, y*.66, h-.29), (.618, .658, .58), rng.choice(choir.ROCK))
            if abs(x)==4:
                box((x*.62, y*.66, h+.024), (.59,.64,.046), rng.choice(choir.CRUST))
                for i in range(3):
                    a = (x*.62+rng.uniform(-.24,.24), y*.66, h)
                    b = (a[0]+.069,a[1]+.057,h+rng.uniform(.12,.38))
                    beam(a, b, .047, choir.RED)
                    box(b, (.07,.07,.13), rng.choice((choir.HOT,choir.PEACH,cyan)))
            elif abs(x)<4:
                for i in range(8):
                    box((x*.62+rng.uniform(-.3,.3),y*.66+rng.uniform(-.3,.3),h),
                        (rng.uniform(.01,.12),.029,.016), rng.choice(choir.CRUST))
    for s in [-1,1]:
        for i in range(43):
            box((s*1.22,.15*i+1.85,-.009),(.38,.081,.017),iron,rot=(0,0,.21*s))
        with at((s*9.7,4.3,0), (0,0,-s*.75), .32):
            choir.siphon(rng, False, 1)
    kits.keel(2)
    for y in (-.34, .43):
        box((0,y,2.39), (1.77,.106,.081), steel, .008)
        for s in (-1,1):
            box((s*.73,y,2.446), (.18,.12,.04), brass,.007)
    for i in range(-3, 4):
        box((i*.24,0,2.47), (.216,1.38,.08), trim if abs(i)==3 else iron, .012)
    with at((0,0,2.51)):
        runner(True)
