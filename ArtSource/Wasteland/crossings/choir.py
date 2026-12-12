"""The Bone Choir. A call through a saltback fossil beyond the wind bowl."""
from __main__ import *
import numpy as np
mode = ['enamel','sundown','nocturne']
haze = [163,110,177]
bone, root, ivory = 'f8dc9f','ba7552','ffe9bb'


def sand(x,y):
    w = min(1,max(0,(math.hypot(x,y)-3)*.135))
    return w*(1.16*sin(.17*x+.08*y)+1.9*sin(.134*y+.002*x*x)+.65*cos(.029*x*y)+.032*abs(x))


def dune(ground, night=False):
    desert.drift(ground)
    for i in range(1750):
        x,y=rand(-24,24),rand(-5,55)
        r=rand(.025,.16) if abs(x)>3 else rand(.015,.06)
        box((x,y,ground(x,y)+.01),(r*1.7,r,r*.7),pick([desert.ochre,desert.deep,rust,desert.pale]),0,(0,.14,x))
    for i in range(570):
        x,y=rand(-26,26),rand(0,54)
        z=ground(x,y)+rand(.11,5.6)
        r=rand(.012,.055)
        box((x,y,z),(3*r,r,r),pick([desert.ochre,desert.pale,beacon if night else spark]),0,(0,-.24,.3))
    for j in range(15):
        x,y=(-1)**j*rand(33,77),rand(34,110)
        strata.butte(x,y,-5,rand(11,30),rand(15,40))
    for x in range(-80,90,21):
        strata.butte(x,117,-7,rand(20,34),rand(12,30))


def rib(s,k,h,dx):
    # The marrow is continuous across the volume. Each arch sweeps away from the vertebral row.
    p=.25 if k<4 else .42
    (x,y,z),corner=strata.grid([h*.52,5,h*.63],p)
    a=z/h+.4
    f=.13+.505*np.sqrt(np.clip(1-((a-.362)/.56)**2,.0,1.0))-.19*a
    radius=.047+.031*np.cos(a*4.2)+.040*np.exp(-((a-.28)/.135)**2)
    radius+=.027*np.exp(-((a-.83)/.12)**2)
    field=(((x/h+.4)-f)**2*.42+((y+(a-.5)*4.)/h)**2)**.5
    wear=.003*np.cos(z*5.3)+.003*np.sin(y*4.2+x*1.84)
    occ=(field<radius+wear)&(a<.932-.015*np.sin(x*.4)-.006*y)
    with at((dx+s*.40*h,9+k*5.8,h*.4),(0,0,0 if s>0 else pi)):
        strata.surface(occ,p,corner,bone if k%3 else ivory)


def marker(x,y,z,h):
    box((x,y,z+h*.5),(.23,.24,h),iron)
    for k in range(7):
        box((x,y,z+k*.23),(.33,.32,.218),paint if k%3 else accent)
    box((x,y,z+h-.71),(.55,.46,1.64),paint,.03)
    box((x,y-.25,z+h-.71),(.43,.09,1.37),iron)
    for k in range(4):
        box((x,y-.31,z+h-.29-.26*k),(.28,.086,.146),beacon if k==0 else nick)
    for s in [-1,1]:
        beam((x,y,z+1.6),(x+s*.72,y,z),.095,brass)


def approach():
    dune(sand)
    for k in range(12):
        dx=3*sin(.42*k)
        for s in [-1,1]:
            h=(18+7*sin(k*.42))*(1+rand(-.13,.16))
            if (k,s) in [(2,1),(4,-1),(7,-1)]: h=rand(6,11)
            if k in (1,5,8): h+=4
            rib(s,k,h,dx)
        # Remnants of the bone ridge protrude along one side of the track.
        with at((dx-5.8,9+5.8*k,sand(dx-5.8,9+5.8*k)-.69),(0,.3,.08)):
            for j in range(8):
                box((0,.4*j-1.6,0),(3.1-.8*cos(j),.4,3.6-.72*cos(j)),bone)
            box((-1.7,0,.54),(1,1,3.5),root,.05,(0,-.47,0))
    for j in range(7):
        x,y=5.4+sin(j)*1.1,4+8*j
        h=5+rand(-1,1)
        marker(x,y,sand(x,y)-.32,h)
        tip=(x,y,sand(x,y)+h-.28)
        if j:
            cable(prev,tip,1.7,.048)
            cable(V(prev)-up*.49,V(tip)-up*.49,1.33,.032)
        prev=tip
    for s in [-1,1]:
        for j in range(74):
            y=j*.18-4
            x=-1.16+1.24*s+.008*y**2
            box((x,y,sand(x,y)+.025),(.32,.04,.052),desert.deep,0,(0,.05,s*.12))
    keel((-1.16,.4,0),pi-.12)
    return (3.06,-11.9,3.78),(-.7,13.6,6.77),18.6


def build(shot):
    return [approach, throat, answer][shot-1]()


def horn(p, yaw, scale):
    # Riveted stave horns. A little air slot and flutter tube in a larger copper mouth.
    with at(p,(.14,.02,yaw),scale):
        for i in range(22):
            t=2*pi*i/22
            with at((0,0,0),(0,t,0)):
                for j in range(11):
                    u=j/11
                    r=.57+2.57*(1-u)**3
                    n=.57+2.57*(1-u-1/11)**3
                    beam((0,j*.52,r),(0,(j+1)*.52,n),.295*r,
                         (rust if i%5==0 else 'b96425') if j<6 else trim,.155,.015)
                box((0,-.01,3.16),(.885,.345,.255),brass,.03)
                box((0,-.20,3.16),(.072,.03,.083),iron)
                if i%2: box((0,-.23,3.16),(.44,.041,.08),light)
        for y in [0,1.06,3.1,4.5,5.61]:
            ring((0,y,0),(0,1,0),.68+2.57*(1-y/5.72)**3,.09,iron,32)
        rod((0,5.46,0),(0,12,0),.49,iron,20)
        for y in [6,7,9]:
            rod((0,y,0),(0,y+.29,0),.68,paint,20)
        rod((0,3.2,0),(0,3.4,0),.84,soot,24)
        for y in [2.04,2.85]:
            ring((0,y,0),(0,1,0),.66,.045,beacon,24)
        for i in range(-3,4):
            box((i*.15,2.99,0),(.05,.04,1.28),steel)
        for s in [-1,1]:
            cable((s*2.73,.05,1.6),(s*3.1,1.8,14),.48,.068,steel)


def bridge(x,y,z,w,length):
    for i in range(int(length*2)):
        t=y+i*.5
        box((x,t,z-.118),(w,.484,.215),trim if i%5 else steel,.018)
        for s in [-1,1]:
            box((x+s*(w/2-.19),t,z),(.26,.481,.052),accent if i%5<3 else paint)
            if i%5==2:
                box((x+s*(w/2-.395),t,z),(.061,.33,.071),light)
    for s in [-1,1]:
        beam((x+s*w/2,y,z-.32),(x+s*w/2,y+length,z-.32),.27,iron)
        for i in range(int(length/2)):
            t=y+2*i
            beam((x+s*w/2,t,z-.25),(x+s*w/2,t+1,z-1.18),.12,rust)
            beam((x+s*w/2,t+1,z-1.18),(x+s*w/2,t+2,z-.25),.12,brass)
        beam((x+s*w/2,y,z-1.18),(x+s*w/2,y+length,z-1.18),.21,steel)


def throat():
    # Thick occipital vault, a pair of high apertures and a blocked air passage.
    p=.39
    (x,y,z),corner=strata.grid([25,22,21],p)
    f=(x/23)**2+(y/20)**2+(z/19)**2
    v=((np.abs(x)-9)/6.9)**2+((z-5)/7.9)**2
    occ=(f<1.03)&(f>.805+.018*np.sin(x*.97+y*.23)+.02*np.cos(z*.83))&((v>1)|(y<4))
    occ &= ((np.abs(x)>4)|(z>1)|(y<5))
    with at((0,1,1)):
        strata.surface(occ,p,corner,bone)
    for i in range(13):
        k=i-6
        x=k*3.12
        h=2+rand(.4,5)+.51*abs(x)
        strata.butte(x,13+rand(1,4),-16,7,h,5,strata.ironstone)
    for i in range(15):
        x,y=rand(-35,30),rand(42,84)
        strata.butte(x,y,-18,rand(9,22),rand(18,33))
    for i in range(6):
        x=-2+i*.9
        rod((x,10,-11),(x,10,2+sin(i*2)),.34,trim,16)
        box((x,10,-6),(.78,.8,1.1),rust)
    for x in [-10,-3,10,13]:
        for d in [-1,1]:
            beam((x,9+d*2,-16),(x,9+d*2,12),.36,iron)
        for j in range(-5,4):
            beam((x,7,j*3),(x,11,3*j+3),.21,paint)
            beam((x,11,j*3),(x,7,3*j+3),.21,steel)
        cable((x,7,10),(x+7,7,11),3.5,.068,iron)
    for j in range(6):
        cable((-19,-4,9+j*.67),(15,6,12+j*.86),2+j*.88,.05,iron)
    horn((5.6,3.4,4.45),-.37,1.37)
    horn((-.8,6,.55),.17,1)
    horn((-6,6.8,4.2),.38,.71)
    bridge(-3.4,-12,-1,3.6,13)
    bridge(-4.3,3,1.75,2.1,12)
    bridge(3,1,-2.1,2.26,12)
    with at((0,3,-2.1),(0,0,pi/2)):
        bridge(0,-11,0,2,21)
    for s in [-1,1]:
        x=-3.4+s*1.65
        marker(x,-.06,-1,1.7)
        cable((x,-9,.96),(x,-.06,.58),.7,.026)
        hose([(x,-9,-.69),(x,-.18,-.69),(x,.86,-1.17),(x,1.1,-3),(x-.43,5,-3)],.126,brass)
    diver((-3.5,-1,-.99),-2.78)
    for i in range(315):
        x,y,z=rand(-8,14),rand(-2,13),rand(-6,13)
        r=rand(.008,.033)
        box((x,y,z),(r,r*1.5,r),pick([spark,bone,rust]))
    area((-4,-6,8),(0,0,1),3200,8,'ffbb6c')
    area((2,-4,7),(5,3,4),1150,7,'ffb354')
    area((-8,1,7),(-4,-2,0),1300,5,'72efff')
    practical((-4,-4,2),'ffeee0',190,.54)
    practical((0,6,-6),'21baff',2250,2)
    return (-5.68,-8.5,1.64),(1.52,4,3.0),17.6


def swimmer(pos, size, yaw, tilt):
    # Each animal has a wide hammer-shaped brow and twin swept steering lobes.
    # Hollow channels along the lower jaw share the rhythm of the three horns.
    with at(pos,(0,tilt,yaw),size):
        p = .29
        (x,y,z),corner=strata.grid([38,18,16],p)
        t=np.clip((x+30)/60,0,1)
        zc=2.3*np.sin(t*pi*1.5)-t**6*3
        rx=np.clip((1-t)**.98*1.18,0,1)*np.sqrt(np.clip(1-((t-.27)/.32)**2,0,1))
        width=(9.4*(1-t)**1.33+1.35)*np.sqrt(np.clip(1-((np.minimum(t,.15)-.15)/.15)**2,0,1))
        radius=(7.5*(1-t)**1.2+1.14)*np.sqrt(np.clip(1-((np.minimum(t,.21)-.21)/.21)**2,0,1))
        body=((np.abs(y)/(width+.01))**2.5+np.abs((z-zc)/(radius+.01))**2.5)<1
        fluke=(np.abs(x-28-.85*np.abs(y))<4*(1-np.abs(y)/10.4))&(np.abs(z-zc-.15*np.abs(y))<.91)
        body=(body&(x>-30)&(x<30))|fluke
        strata.surface(body,p,corner,'244861')
        for k in range(12):
            u=k/12
            x=-19+45*u
            t=(x+30)/60
            z=2.3*sin(t*pi*1.5)-t**6*3
            h=7.5*(1-t)**1.2+1.14
            w=9.4*(1-t)**1.33+1.35
            for s in [-1,1]:
                # Broken arcs of chevron light in the ridges.
                for i in range(10):
                    v=i/10
                    a=(v-.44)*1.42
                    r=1.02
                    xx=x+1.81*(v-.25)
                    yy=s*(w*(1-abs(a)**2.5)**.4*r+.06)
                    zz=z+h*a
                    c=beacon if i in (3,4,6) and k%3!=2 else '518597'
                    box((xx,yy,zz),(.34,.46,.24+h*.106),c,.03,(0,.18,.23*s))
                for j in range(4):
                    xx=x+rand(-1.2,1.2)
                    box((xx,s*(w-.07),z-rand(.12,.39)*h),(.171,.56,.15),beacon)
            # A knuckled dorsal spine slopes back to meet the waterline.
            for j in range(5):
                box((x+j*.48,0,z+h+.32*j),(.65,2.7-.41*j,1.1+j*.15),'356076' if j<4 else 'd8995a')
        for side in (-1,1):
            # The propulsive blades sweep back down into the displaced sand.
            for i in range(40):
                u=i/40
                xx=-11+16*u+6*u**2
                yy=side*(5+u*13)
                zz=1-17*u+8*u*u
                w=11.5*(1-u)**.84
                box((xx,yy,zz),(w,.8,2.21-1.8*u), '2e6374' if i%6 else '488d92',0,(0,.19,.0))
                box((xx-w*.5,yy,zz+w*.093),(.32,.81,.83),bone)
                box((xx-w*.5-.135,yy,zz+w*.093),(.21,.8,.38),beacon if i%5<2 else root)
            for i in range(22):
                x=-29+i*.55
                d=math.sqrt(max(.01,1-((min(x,-21)+21)/8.4)**2))
                y=side*(8.2-.131*i)*d
                z=-.43+.11*i
                box((x,y,z),(1.15,1.31,.71),iron)
                box((x,y,z+.56),(.95,1.69,.36),bone)
                box((x,y,z-.78),(1.03,1.66,.66),brass)
                box((x,y,z-.08),(.55,1.6,.125),spark)
            for i in range(3):
                x,y,z=-21+i*1.56,side*(8.96-.18*i),2.95+.4*i
                rod((x,y-side*1.6,z),(x,y,z),1.03-.213*i,soot,16)
                rod((x,y,z),(x,y+side*.32,z),.68-.155*i,beacon,16)
            for i in range(6):
                path=[]
                for j in range(26):
                    t=j/25
                    path.append((-28+i*.85+13*t*t,side*(4+.65*i+3*t),-.6-7*t-3*sin(3*t)+.45*i))
                hose(path,.127,brass)
                for j in range(4,25,4):
                    rod(path[j],path[j+1],.136,spark,8)
        # Head spines all fork at the same angle as the ribs at the entrance.
        for s in [-1,1]:
            for i in range(29):
                u=i/29
                x=-24+11*u
                y=s*(4.9+3*u)
                z=5.1+8.2*u-2*u**2
                box((x,y,z),(2.5-1.82*u,1.62-u,1.7-u),bone if i>16 else '577a7d')
                if i%5<=1: box((x,y+s*(.68-.38*u),z),(.71,.43,.69),beacon)


def answer():
    def coast(x,y):
        return 4.21*sin(.11*y+.035*x)+.78*sin(.177*x-.0006*y*y)+.78*cos(.42*y+.012*x)
    dune(coast,True)
    # Rise above the blowhole onto the exposed lip of a bone.
    for j in range(29):
        for k in range(20):
            x,y=j*.54-12,k*.53-9
            h=round(3.1-.107*abs(x+2.4)-.12*abs(y+.8)-.18*(x+3)**2-.35*max(0,y)**2)*.5
            box((x,y,h+4.7),(.54,.53,6.6),bone if j%5 else ivory)
    for j in range(24):
        beam((-3.86,-7+.333*j,9.73),(-1.71,-7+.333*j,9.73),.318,steel if j%3 else trim,.16)
    for s in [-1,1]:
        box((-2.78+s*1.13,-3,9.8),(.16,8.24,.19),paint)
        for k in range(6):
            box((-2.78+s*1.13,.89-1.5*k,9.91),(.097,.333,.06),spark)
    diver((-2.87,.01,9.87),pi-.54)
    area((-4,-2.84,13),(-2.56,0,10.8),405,4,'fea052')
    practical((-2.49,.53,12.6),'52deff',88,.23)
    swimmer((5,44,16),1.12,.2,.246)
    swimmer((-19,32,6.3),.42,-.06,-.09)
    for i in range(2300):
        x=rand(-39,41)
        y=rand(26,55)
        r=rand(.052,.31)
        z=rand(.0,1)*(8+5*sin(.249*x))*rand(.1,1)
        box((x,y,z),(2*r,r,r),pick([desert.ochre,'b35a53',desert.pale,'ff8661',spark if i%22==0 else rust]),0,(0,.34,.14))
    for i in range(4):
        practical((-21+i*13,31,4),'ff6e2c',3100,5.4)
    area((-15,24,9),(1,42,16),14850,22,'ff934d')
    area((-11,41,45),(1,42,16),21350,24,'5befff')
    return (.43,-7.53,12.57),(2,35,14.83),20.8
