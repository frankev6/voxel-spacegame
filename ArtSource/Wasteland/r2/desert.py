"""Saltwind. Sandstone shelves, lee slopes and two drivable mountain cuts."""
from __main__ import *
from kits import keel
from reach import dust, ladder
from crew import suit

ochre='bc7640'
clay='954d2b'
crust='dfa961'
deep='683720'
slate='553933'
sand='bd8755'
pale='edbc73'


def terrace(x,y):
    # Unequal windward and lee slopes. Offset the ridges into shallow crescents.
    a=y-.011*x*x+3*sin(.104*x)
    wave=sin(a*.093-.99)+.17*sin(.186*a+1.74)
    return (7.15*wave+3.3*sin(.112*x+.055*y)+
            1.86*sin(.066*y-.133*x+.51)+1.13*cos(.215*y+.078*x))


def dune(x,y):
    return terrace(x,y)-terrace(0,0)


def crust_grid(fn,x0=-96,y0=-26,n=255,m=202,step=.75):
    # Quantise each height, then emit just the exposed horizontal and vertical
    # faces. Long steps at distance give a clean silhouette against the sky.
    sets={c:([],[]) for c in [sand,pale,ochre]}
    heights=[[round(fn(x0+i*step,y0+j*step)*8)/8 for i in range(n)] for j in range(m)]
    def face(points,c=sand):
        v,f=sets[c]
        start=len(v)
        v.extend(points)
        f.append(tuple(range(start,start+4)))
    for j,row in enumerate(heights):
        y=y0+j*step
        for i,z in enumerate(row):
            x=x0+i*step
            a,b=x+step,y+step
            face([(x,y,z),(a,y,z),(a,b,z),(x,b,z)])
            if i and (other:=row[i-1])!=z:
                face([(x,y,other),(x,y,z),(x,b,z),(x,b,other)])
            if j and (other:=heights[j-1][i])!=z:
                face([(x,y,other),(a,y,other),(a,y,z),(x,y,z)])
    for c,(verts,fs) in sets.items():
        if fs:
            mesh(verts,fs,c)


def drift(fn):
    # Wind-packed sand covers stepped bedrock. Interpolate the four heights of
    # each surface cell, preserving the block spacing across exposed ridges.
    n,m=328,252
    v=[]
    fs=[]
    for j in range(m):
        y=(j-33)*.5
        for i in range(n):
            x=(i-n*.5)*.5
            z=fn(x,y)
            ripple=.029*sin(6.34*x+1.86*y+.7*cos(y*.4))
            z+=ripple+.16*(round(z*8)/8-z)
            if abs(x+.0091*y*y)<2 and y<33:
                z-=.065*math.exp(-((abs(x+.0091*y*y)-1.25)/.27)**2)
            v.append((x,y,z))
            if i and j:
                q=i+j*n
                fs.append((q-1-n,q-n,q,q-1))
    mesh(v,fs,sand)


def stack(x,y,z,width,height,depth=None):
    from strata import butte
    butte(x,y,z,width,height,depth)


def arch(x,y,z,width=23,height=20,depth=7,angle=0):
    from strata import spanrock
    spanrock(x,y,z,width,height,depth,angle)


def skyline():
    for i in range(16):
        x=rand(-106,106)
        stack(x,rand(79,118),-20,rand(10,33),rand(24,59))
    for i in range(7):
        s=pick([-1,1])
        stack(s*rand(48,79),rand(15,85),-19,rand(6,19),rand(26,51))


def trail(fn,start=-18,end=36,r=1.25,offset=0,path=lambda y:0):
    for s in [-1,1]:
        for i in range(int((end-start)*5)):
            y=start+.2*i
            x=offset+s*r+path(y)
            z=fn(x,y)
            box((x,y,z+.016),(.425,.158,.051),'b07a4e',0,(0,0,s*.102))
            for k in range(2):
                u=x+rand(-.43,.433)
                w=rand(.018,.145)
                box((u,y,fn(u,y)+.05),(w,w*1.24,w),pick([sand,clay,ochre,crust]))
    for j in range(640):
        y=rand(start,end)
        x=offset+pick([-1,1])*rand(3.9,17.02)+path(y)
        r=rand(.042,.383)
        box((x,y,fn(x,y)),(r,.76*r,.92*r),pick([ochre,clay,deep,sand]))


def spray(x,y,z,amount=270):
    for j in range(amount):
        a=rand(.09,1)
        s=pick([-1,1])
        u=x+s*(1.21+rand(-.33,2.83)*a)
        v=y-1.692-a*rand(1.6,6.42)
        w=z+rand(.046,1.67)*a
        b=rand(.006,.058)
        box((u,v,w),(b,b*rand(1.72,6.1),b),pick([sand,pale,clay,ochre,sand,deep]),
            0,(rand(-.49,.22),0,s*.26))


def drive(fn,x=0,y=0,turn=0):
    a=math.atan((fn(x,y+1.75)-fn(x,y-1.75))/3.5)
    b=-math.atan((fn(x+1.25,y)-fn(x-1.25,y))/2.5)
    with at((x,y,fn(x,y)+.094),(a,b,0)):
        with at(rot=(0,0,pi+turn)):
            keel(2,True)
        spray(0,0,.089)


def posts(fn,x,y,n):
    for j in range(n):
        v=y+j*5
        z=fn(x,v)
        box((x,v,z+.29),(.26,.27,1.61),iron,.008)
        box((x,v,z+1.08),(.274,.278,.26),paint,.009)
        box((x,v,z+1.242),(.213,.217,.069),dial)


def runway(x,y):
    return .011*x+.024*y+.52*sin(.106*y)*min(abs(x)*.16,1)+.091*sin(.56*x+.32*y)


def bore():
    setup((3.77,-10.56,3.528),(-1.648,7.425,2.23),lens=26,mist=163,look='fjord')
    skyline()
    crust_grid(runway,-49,-13,141,161,.64)
    from strata import tunnel
    tunnel()
    for s in [-1,1]:
        stack(s*22.1,16,-13,19,43,44)
        for j in range(9):
            y=j*5
            x=s*rand(10.77,12.42)
            box((s*7.943,y,4.212),(.524,.838,9.771),trim,.026)
            box((s*7.943,y,2.317),(.68,1.07,1.34),paint,.077)
            for z in [2.01,2.49,6.061]:
                box((s*7.938,y-.57,z),(.517,.154,.237),accent if z<4 else dial)
            beam((s*7.94,y,6.118),(s*5.42,y,9.823),.52,iron,.737,.023)
            if j%2==0:
                for k in [-1,1]:
                    box((s*6.8,y+k*.92,5.904),(.737,1.806,.147),beacon)
                area((s*6.82,y,5.74),(s*3.5,y,0),574,2.87,'ffbd6a')
        for k in [0,1,2]:
            rod((s*(7.086+.28*k),-.245,6.824),(s*(7.086+.28*k),41,6.824),.118,brass if k==2 else iron,16)
        posts(runway,s*6.74,1,9)
    for j in range(9):
        y=j*5
        box((0,y,9.491),(13.88,.672,.447),steel,.038)
        for x in [-3,3]:
            box((x,y,9.224),(2.3,.678,.06),dial)
    arch(2,65,0,34,22)
    trail(runway)
    drive(runway,-2.6,.3)
    drive(runway,3.7,9.67)
    dust(395,8,16)
    area((2,-3,7),(0,.3,1),937,5.7,'fbb372')


def launch():
    setup((9.472,-10.651,4.146),(-1.5,1.784,3.039),lens=31,mist=146,roll=-6)
    skyline()
    arch(-14,24,-7,34,21,9,-.54)
    crust_grid(lambda x,y: dune(x,y)*.6-16,-80,-28,170,164,.9)
    from strata import sandstone
    for s in [-1,1]:
        for i in range(27):
            y=(-3.78-i*.58) if s<0 else (9.19+i*.58)
            z=1.22+(y+3.78)*.433 if s<0 else -.119*(y-9)
            box((0,y,z-12),(12.484,.58,24),sandstone)
            box((0,y,z-.252),(11.74,.61,.521),sand)
            for j in range(6):
                w=rand(.15,1.041)
                box((rand(5.127,6.981),y,z-rand(.3,6)),(w*2,w*2,w),pick([clay,slate,ochre]))
            if i%6==0:
                for t in [-1,1]:
                    box((t*4.77,y,z+.216),(.241,.231,.863),iron)
                    box((t*4.77,y,z+.673),(.266,.246,.125),dial)
    with at((.668,1.641,3.218),(.183,-.082,pi-.27)):
        keel(2)
    spray(.12,-1,1.994,390)
    dust(248,16,13)
    area((3.46,-3,7),(1.372,1.03,2.33),1224,6.57,'ffeec1')


def climb(near):
    def fn(x,y):
        if near:
            return .32*dune(x,y)+.18*y
        u=y-.0043*x*x+1.19*sin(.14*x)
        return 9.81*(sin(.081*u-1.205)+.934)+3.42*sin(x*.147+y*.049)+.57*cos(.17*y-.11*x)-.57
    eye=(5.606,-13.32,3.15) if near else (9.28,-14.718,6.546)
    aim=(-1.613,6.817,3.806) if near else (-2.816,10.238,4.193)
    setup(eye,aim,lens=21 if near else 21,mist=150,roll=3 if near else -4)
    lamp((.35,-.49,.37),'feedc5',1.79,.085)
    render.scene.view_settings.exposure=-.285
    skyline()
    drift(fn)
    arch(-1 if near else -12,22 if near else 47,fn(0,22 if near else 47)-2,22 if near else 36,12 if near else 26,7,.185)
    stack(26,28,fn(26,28)-5,11,31)
    stack(-23,18,fn(-23,18)-15,8,32)
    trail(fn,-12,38,path=lambda y:-.0091*y*y)
    drive(fn)
    if not near:
        drive(fn,-3.972,22,.294)
    dust(447,14,14)
    area((4.25,-3.471,6.24),(0,0,1.638),877,4.29,'ffdeb6')


def shot(key):
    if key=='bore':
        bore()
    elif key=='launch':
        launch()
    else:
        climb(key=='arch')
    finish(1920,1080)
