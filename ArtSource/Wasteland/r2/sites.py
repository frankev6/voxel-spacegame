"""Co-op route plates. Both sites have a shared exterior and a second eye line."""
from __main__ import *
from kits import keel, block
from reach import dust, ladder
from desert import stack, skyline, arch, drift, trail, spray, clay, ochre, sand, slate
from expedition import rig, component, jump_jet, case, swivel
from crew import suit


def girder(a,b,depth=.56):
    length=(V(b)-V(a)).length
    with at(a,(V(b)-V(a)).to_track_quat('Y','Z').to_euler()):
        for s in [-1,1]:
            for t in [-1,1]:
                box((s*depth*.5,length/2,t*depth*.5),(.11,length,.12),steel,.008)
        n=round(length/(depth*1.41))
        for j in range(n):
            y=length*j/n
            for s in [-1,1]:
                x=s*.5*depth
                dz=.5*depth*(-1 if j%2 else 1)
                beam((x,y,dz),(x,y+length/n,-dz),.086,paint)
            box((0,y,0),(depth+.14,.102,depth+.14),iron)


def cradle(opened=False):
    for s in [-1,1]:
        for t in [-1,1]:
            girder((s*2.3,t*1.59,.32),(s*2.3,t*1.59,3.079),.229)
            rod((s*2.3,t*1.59,3.08),(s*.633,t*.82,5.116),.048,steel)
        girder((-2.366,s*1.591,.135),(2.366,s*1.591,.135),.315)
        girder((-2.366,s*1.591,3.19),(2.366,s*1.591,3.19),.315)
        box((s*2.318,0,1.547),(.238,2.946,2.729),paint,.022)
        for j in range(8):
            box((s*2.442,-1.268+j*.353,1.689),(.133,.113,2.499),trim)
        box((0,s*.813,5.1),(1.657,.44,.334),paint,.032)
        box((0,s*1.774,3.235),(.89,.068,.108),dial)
        if s==1 or not opened:
            for j in range(11):
                box(((j-5)*.376,s*1.49,1.648),(.358,.183,2.627),trim if j%3 else paint)
    for x in range(9):
        box(((x-4)*.51,0,.208),(.501,3.284,.18),steel)
    for x in [-1.48,1.48]:
        with at((x,.221,.662)):
            case()
        with at((x,.256,1.406)):
            case()
    for x in [-.54,.54]:
        with at((x,.153,.486)):
            block(0,2,trim)
        with at((x,.153,1.092)):
            jump_jet()
    if opened:
        area((0,-.43,2.843),(0,.061,.7),89,2.1,'ffd997')


def flats(x,y):
    return 1.42*sin(.13*x+.177*y)+.76*cos(.229*x-.103*y)-.57+max(0,(abs(x)-8)*.35)


def yard(high):
    eye=(6.378,-4.839,13.518) if high else (14.512,-22.751,6.917)
    aim=(-1.547,3.472,10.057) if high else (-2.531,6.397,6.987)
    setup(eye,aim,lens=28 if high else 30,mist=161,look='oxide',roll=3 if high else -3)
    skyline()
    drift(flats)
    stack(-21,12,-3,11,33,15)
    stack(22,11,-5,13,39,18)
    arch(3,42,2,38,20,11,.35)
    for x in [-14,12]:
        for y in [3,7]:
            girder((x,y,-1),(x,y,19),1.04)
            box((x,y,19.41),(1.333,1.332,.864),paint)
            box((x,y,19.915),(.467,.47,.165),tail)
        for z in range(3,20,4):
            girder((x,2.993,z),(x,7.08,z))
        ladder(x+.261,2.308,.243,18.8)
        for t in [-1,1]:
            cable((x,5,18.241),(x*1.478,13+t*14,flats(x*1.478,13+t*14)),.321,.072)
    for y in [3,7]:
        girder((-16,y,18.72),(14,y,18.72),1.212)
        for j in range(8):
            cable((-14,y,18.047),(12,y,18.047),.18*j+.464,.052,iron)
    for x,z in [(-9,6.7),(-1.5,9.1),(6.241,4.73)]:
        for s in [-1,1]:
            rod((x,5+s*.81,z+5.063),(x,5+s*1.98,18.5),.074,iron,12)
        with at((x,5,z),(0,.01 if x<0 else .124,0)):
            cradle(x==-1.5)
    for x in [-12,-9,-6,-3]:
        with at((x,1.78,9.18)):
            for i in range(3):
                with at((i-1,0,0)):
                    block(1,5,trim,True)
            for s in [-1,1]:
                rod((0,s*.484,0),(0,s*.484,.884),.028,steel)
    for y in [1.38,2.18]:
        rod((-13.54,y,8.986),(-1.513,y,8.986),.098,steel)
        cable((-12,y,10.19),(-3,y,10.19),.433,.041,brass)
    with at((-3.213,1.783,9.287),(0,0,-2.34)):
        suit('rook')
    with at((.551,1.319,8.148),(.132,0,-2.752)):
        suit('diver',True,4)
    with at((-1.434,-3.671,flats(-1.434,-3.671)+.091),(.025,-.154,-.93)):
        rig('ballast',True)
    cable((-.34,-3,1.735),(-10,3,6.673),.91,.064,accent)
    for j in range(7):
        x,y=rand(3.817,8.486),rand(-1.341,2.986)
        with at((x,y,flats(x,y)+.361)):
            case()
    dust(778,17,13)
    area((5,-3,11),(-1,4,7),2389,7.8,'ffdbab')


def reservoir(wet):
    setup((8.917,-13.921,8.456) if not wet else (-2.542,-7.971,4.887),
          (-1.735,2.381,1.346) if not wet else (.992,.548,3.163),lens=28 if wet else 27,
          look='fjord',mist=116,roll=-3)
    # Below the overflow line. The gallery tallies are visible in both stages.
    for s in [-1,1]:
        for i in range(9):
            y=-13+i*4
            stack(15*s,y,-12,6.4,32,5)
            box((s*11,y,2.427),(1.143,2.343,24),iron)
            for z in range(-6,12,3):
                box((s*10.47,y,z),(.739,2.479,1.362),trim)
                box((s*10.073,y,z+.432),(.087,1.614,.27),paint)
            if i%2==0:
                beam((s*11.1,y,7),(s*8,y,14),1.04,steel)
                girder((-11,y,13.72),(11,y,13.72),.786)
            if i in [1,3,5,7]:
                box((s*9.977,y,6.623),(.184,1.173,.241),dial)
                area((s*9.59,y,6.527),(s*6.4,y,0),452,2.5,'ff9b4b')
    for j in range(7):
        stack(-12+4*j,17,-12,6,28,6)
        rod(((j-3)*3.3,14,10.92),((j-3)*3.3,11,10.92),1.41,steel,40)
        rod(((j-3)*3.3,10.981,10.92),((j-3)*3.3,10.97,10.92),1.19,soot,32)
    for s in [-1,1]:
        box((s*5.714,8.44,.717),(2.518,2.378,19.311),trim,.085)
        for z in range(8):
            box((s*5.714,7.203,z-1.54),(2.387,.264,.241),accent if z%2 else iron,.017)
        ladder(s*5.73,6.877,-3.542,13.42)
        for y in [-9,7]:
            cable((s*9.362,y,13.794),(s*4.754,6.931,7.028),1.026,.067)
        for x in [6.828,8.479]:
            beam((s*x,-8.51,-.887),(s*x,7.48,5.971),.304,iron,.41)
        for y in [-8,-4,0,4]:
            beam((s*7.657,y,-8),(s*7.657,y,-.74+(y+8)*.428),.42,steel)
        for j in range(16):
            box((s*7.652,-8+j,-.237+j*.428),(2.389,1.001,.409),steel,.014)
            box((s*6.446,-8+j,-.172+j*.428),(.124,.857,.089),beacon if j%2 else accent)
        for j in range(3):
            x=s*(3.9+j*.376)
            rod((x,-14,10.817),(x,13,10.817),.169,steel if j<2 else brass,24)
    for x in [-4,4]:
        for j in range(6):
            box((x,-4.212+j*2,1.69),(1.829,1.96,.247),trim,.027)
            for t in [-1,1]:
                box((x+.799*t,-4.212+j*2,1.83),(.081,1.42,.046),accent)
        for y in [-4,0,4]:
            box((x,y,-2.634),(.403,.577,8.482),iron)
        for s in [-1,1]:
            rod((x+s*.791,-6,-7),(x+s*.791,-6,5.491),.089,steel)
    girder((-7.116,7.853,6.129),(7.116,7.853,6.129),.484)
    for j in range(14):
        box((-6.5+j,7.81,6.479),(.969,2.67,.214),iron)
    box((0,7.63,3.589),(5.852,2.142,5.136),steel,.044)
    for j in range(15):
        box(((j-7)*.355,6.458,3.603),(.292,.478,4.971),trim if j%2 else iron,.026)
    box((0,6.195,5.844),(4.709,.16,.184),dial)
    # Split lift. Changing the level floats both players into different routes.
    level=1.109 if wet else -3.861
    for j in range(56):
        for i in range(31):
            x=-11+i*.728
            y=-17+.592*j
            z=level+.057*sin(x*3+y*4)+.024*sin(y*9.231)
            box((x,y,z),(.733,.6,.172),'174856')
            if rand(0,1)>.873:
                box((x,y,z+.089),(rand(.049,.513),.041,.019),'79bcb8' if j%7 else beacon)
    for j in range(3):
        x=(j-1)*3.3
        for i in range(44):
            u=x+rand(-.728,.728)
            y=10.65+rand(-.771,.345)
            z=rand(level+.11,10.54)
            box((u,y,z),(rand(.032,.175),.054,rand(.463,1.896)),pick(['4a8389','498d99','88aaa8',beacon if i%11==0 else '6f8c88']))
    for x in [-1,0,1]:
        for y in [-1,0,1]:
            with at((x,y,level+.275)):
                block(1,5,paint)
    with at((-.437,-.121,level+.389),(0,0,.63)):
        suit('diver')
    with at((4.197,-.321,1.808),(0,0,-.68)):
        suit('caisson')
    with at((4,1.276,2.174)):
        case()
    with at((4,1.264,2.96)):
        swivel(True)
    area((0,-3,8),(0,0,1),2441,6.8,'a4dcff')
    area((2.41,4.51,3.66),(1.88,6.427,1.17),1287,4.2,'ffab4d')
    area((0,-9,3.75),(-.42,.32,.01),713,6.9,'ffa755')
    dust(715,12,12)


def crossing():
    setup((-8.62,-11.166,4.138),(.79,1.051,3.48),lens=30,look='oxide',mist=186,roll=4)
    drift(flats)
    skyline()
    arch(14.37,21,1,31,14,6,.353)
    with at((-.47,-.942,3.25),(-.031,.181,-.346)):
        rig('kite',active=True)
    with at((6.079,.187,flats(6.079,.187)+.168),(.19,-.091,-.313)):
        rig('splinter')
    with at((-.331,10.193,flats(-.331,10.193)+.126),(.16,-.118,-.313)):
        rig('ballast',True)
    spray(1.51,4.383,.874,301)
    dust(432,13,12)
    area((-5,-6,9),(0,0,2),1459,7.941,'ffecce')


def shot(key):
    if key=='crossing':
        crossing()
    elif key.startswith('yard'):
        yard(key.endswith('2'))
    else:
        reservoir(key.endswith('2'))
    finish(1880,1052)
