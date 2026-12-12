"""WLD-020. The same four quays left high as the sinkhole emptied."""
from __main__ import *

mode='grotto'
haze=[178,99,68]
brick='963d28'
copper='d97639'
rock='485761'
chalk='cbd2b8'
ink='132335'
wood='945235'
umber='5a3629'
teal='236671'
blue='284359'


def haul(x,y,z,len_,heading,col=teal):
    # The same lap-strake workboat appears behind the seawall, packed with soil.
    with at((x,y,z),(0,0,heading),len_/10):
        for i in range(-10,10):
            width=1.72-max(0,abs(i+.5)-5)*.27
            lift=.15*max(0,abs(i+.5)-6)
            box((i*.5+.25,0,lift+.14),(.5,width*1.26,.38),umber)
            for s in [-1,1]:
                for j in range(5):
                    box((i*.5+.25,s*(width*(.61+.097*j)),lift+.31+j*.25),
                        (.5,.32,.27),[rust,col,col,accent,col][j])
                box((i*.5+.25,s*width,lift+1.51),(.5,.34,.13),wood)
        for i in (-3,-1.3,.5,2.3):
            box((i,0,1.08),(.44,2.8,.16),wood)
            box((i,0,.88),(.22,2.8,.26),iron)
        for i in [-4.9,4.9]:
            box((i,0,1.16),(.25,.67,1.69),col)
        for i in [-2,2]:
            beam((i-1,-1.3,1.48),(i+1,1.2,1.48),.11,brass)
            box((i+1.12,1.36,1.5),(.68,.24,.09),accent,0,(0,0,.88))


def numeral(n,x,y,z,h,c=accent):
    shape=['','010110010010111','111001111100111','111001111001111','101101111001001'][n]
    for k,v in enumerate(shape):
        if v=='1':
            box((x+(k%3-1)*h,y,z+(2-k//3)*h),(h,.07,h),c)


def cliff(r,h,d):
    # Erosional shelves and white salt horizons over four former water levels.
    for k in range(-4,h,2):
        z=k+1
        for i in range(112):
            a=(i+.5)*pi/56
            rad=r+3.5*sin(4*a)+1.55*cos(11*a)+1.2*sin(k*.48)+1.2*sin(k*.26+6*a)
            if z>h*.78: rad-=((z-h*.78)*.94)
            with at((rad*cos(a),rad*sin(a),z),(0,0,a)):
                box((5,0,0),(11,6,2.18),pick([blue,rock,rock,'566975','647c79']))
                for j in range(2):
                    hz=rand(.3,1.52)
                    box((-.88,rand(-1.5,1.5),rand(-.6,.6)),(rand(1,3),rand(1,4.7),hz),pick([rock,blue,'47666d','667783']))
                if k in (0,20,40,60):
                    box((-1.22,0,-.8),(1.5,6,.55),chalk)
                    box((-1.4,0,.1),(1,6,.22),'a69578')
    for _ in range(310):
        a=rand(.1,2*pi)
        rad=rand(r-19,r-4)
        x,y=rad*cos(a),rad*sin(a)
        box((x,y,-1.1),(rand(2,6),rand(2,6),rand(1,8)),rock)


def helix():
    # One continuous steel descent. Warm reflectors trace the inner lip.
    def station(i,s=0,h=0):
        a=-pi/2+.05*i
        return V(((55+s)*cos(a),(55+s)*sin(a),63-i*.485+h))
    for i in range(128):
        a=-pi/2+.05*(i+.5)
        with at(station(i+.5,0,-.55),(0,.175,a+pi/2)):
            box((0,0,0),(2.84,9.5,1.08),blue)
            box((0,0,.53),(3.1,9.3,.12),steel)
            box((0,4.33,.62),(3,.32,.12),accent)
            box((0,-4.3,.83),(3.12,.8,.55),iron)
            if i%3==1:
                box((0,3.9,1.06),(.32,.35,1.34),brick)
                box((0,3.9,1.69),(.39,.4,.27),spark)
        if i%4==0:
            beam(station(i,-4,-1),station(i,10,-8),.76,iron)
            beam(station(i,2,-2),station(i,10,-9),.65,teal)
            beam(station(i,5,0),station(i,5,-14),.58,steel)


def gauge():
    with at((5.5,18,0),(0,0,.15)):
        box((0,0,34),(9,9,76),ink)
        for j in [-1,1]:
            box((j*4.5,-3.8,36),(1.5,3.5,78),blue)
            box((j*4.65,-5.5,36),(.44,.33,75),steel)
            box((j*3.68,-5.02,36),(.32,.28,74),accent)
            box((j*4.18,-5.56,68),(.24,.17,10),spark)
        for i in range(4):
            z=61-i*20
            box((0,-4.71,z+1.7),(7,.76,19.5),brick if i%2 else paint)
            numeral(i+1,-.65,-5.18,z+3.45,1.43)
            for j in range(-7,12):
                w=2.3 if j%5==0 else 1.1
                box((3.46-w*.5,-5.15,z+j),(w,.26,.3),accent)
            box((0,-5.13,z-2),(6.8,.2,.25),spark)
            for t in (-2.5,2.5):
                for r in (-7,-3,3,7):
                    box((t,-5.24,z+r),(.225,.155,.21),brass)
            for s in [-1,1]:
                box((5*s,-1,z-1.22),(3.6,8,.65),teal)
                for t in range(4):
                    box((6.65*s,-3.7+t*2,z),(.2,.17,2.2),brass)
                box((6.65*s,-1,z+1),(.2,7.5,.2),brass)
        box((0,0,72.3),(13.5,10.5,.9),steel)
        box((0,0,74),(8.5,5,3),iron)
        box((0,-2.6,74),(7.6,.25,1),light)
        for i in range(-3,4):
            box((i,-2.8,74),(.18,.28,1.4),blue)
        box((0,0,75.84),(10,6.9,.61),brick)
        for i in [-1,1]:
            beam((i*2.4,0,75),(i*.2,0,84),.28,teal)
            rod((i*.25,0,84),(i*.25,0,88),.24,iron)
            box((i*.25,0,88),(.63,.63,.8),tail)
        for j in range(15):
            box((0,-6.7,-.6+j*.15),(16-j*.18,6.8-j*.13,.18),rock)


def quay(level,angle,crane):
    # Piles support the jetties and the bottom hung from the preceding town.
    z=61-20*level
    with at((0,0,z),(0,0,angle-pi/2)):
        for i in range(-2,3):
            x=i*8.1
            reach=rand(17,25)
            box((x,52-reach*.5,-.8),(8,reach,1.58),blue)
            box((x,52-reach*.5,.035),(8,reach,.09),pick([steel,teal,umber]))
            box((x,52-reach,-.2),(8,.3,.24),accent)
            for s in [-1,1]:
                y=52-reach+s*.37
                beam((x+s*3.4,y,1.3),(x+s*3.4,y,-10),.69,wood)
                beam((x+s*3.4,y,-8.3),(x+s*3.4,y+12,-1.14),.53,iron)
                box((x+s*3.4,y,1.3),(.7,.7,.28),spark)
            for sign in (-1,1):
                beam((x+3.3*sign,52-reach,-8),(x+3.3*sign,53,-4),.39,ink)
                beam((x+3.3*sign,52-reach,-8),(x+3.3*sign,53,-13),.34,brick)
                beam((x+3.3*sign,52-reach,-8),(x+3.3*sign,52-reach,-14),.45,umber)
            box((x,60,-1.5),(7.95,21,2.6),rock)
            for y in (40,51):
                for a in (1,-1):
                    beam((x+a*3.4,y,.33),(x+a*3.4,y,-20),.63,blue)
                    beam((x+a*3.4,y,-3),(x-a*3.4,y,-12),.33,teal)
            height=pick([4,7,10])
            box((x,45,height/2),(7.88,8,height),pick([teal,brick,blue,umber]))
            box((x,44.8,height),(8.24,8.85,.42),steel)
            for j in range(height//3):
                box((x,40.96,2.2+3*j),(7.53,.13,1.58),glass)
                for k in range(-2,3):
                    if rand(0,1)>.42:
                        box((x+k*1.46,40.8,2.2+3*j),(.93,.08,1.17),pick([spark,light,brass]))
                box((x,40.5,3.2+3*j),(7.87,2,.31),ink)
            if i%2:
                box((x,44,height+1.4),(4.65,4,2.7),brick)
                box((x,44,height+2.95),(5.15,4.51,.35),steel)
                rod((x+1,44,height),(x+1,44,height+5),.29,iron)
            else:
                rod((x+2,38,0),(x+2,38,8),.2,iron)
                box((x+2,38,8),(.4,.4,.8),light)
        if crane:
            with at((11,35,.2)):
                for s in [-1,1]:
                    beam((s*2,0,0),(s*.64,0,14),.51,copper)
                    beam((s*.64,0,14),(s*.64,-19,10),.38,steel)
                    beam((s*.64,4,10),(s*.64,-19,10),.42,copper)
                    for i in range(6):
                        beam((s*.64,-3*i,10),(s*.64,-3*i,14-.64*i),.31,iron)
                    rod((s*.61,-18,10),(s*.61,-18,-3.8),.065,iron)
                box((0,0,8),(3.75,3.22,3),brick)
                box((0,-1.7,8.38),(3,.36,1),glass)
                box((0,0,14.2),(1.75,1.8,.32),spark)
                haul(0,-18,-4.42,11,0,brick)
        if level==1 and angle>4: return
        for i in range(3):
            haul(-14+8*i,25+rand(-1,1),.8,7.7,.25*i,teal if i%2 else copper)
            for s in [-1,1]:
                beam((-14+8*i+2*s,22,.7),(-14+8*i+2*s,33,.7),.44,wood)


def basin():
    water(0,0,.05,160,160)
    cliff(69,100,0)
    helix()
    for i,a in enumerate([.43,1.96,.91,2.03]):
        quay(i,a,i in [0,2])
        quay(i,a+pi*.9,i in [0,2])
    gauge()
    for a in [-.25,.64,1.4,2.4]:
        cable((5.5,18,76),(62*cos(a),62*sin(a),81),12,.088,iron)
    area((37,-7,66),(64,8,28),59000,22,'ffcf88')
    area((-32,-8,57),(-59,2,32),39000,23,'91eaff')
    area((-12,-13,72),(5.5,18,35),37000,28,'fff3d7')
    area((0,0,23),(0,0,0),23000,32,'45ffff')


def arrival():
    basin()
    box((-1,-59,61.3),(23,13,3.5),ink)
    for i in range(-10,11):
        box((i,-59,63.06),(.976,13,.15),steel if i%4 else trim)
        box((i,-52.51,63.11),(.98,.32,.066),brick if i%2 else accent)
    for i in (-8,8):
        beam((i,-56,61),(i,-56,75),.6,teal)
        box((i,-56,66),(.85,1.35,.26),accent)
        box((i,-55.31,66.51),(.33,.24,.9),spark)
        beam((i,-56,73),(i*.49,-56,76),.5,blue)
        cable((i,-56,69),(i*5,-39,76),5,.04)
        for j in range(3):
            box((i*.8,-55,63.48+1.25*j),(.12,5,.18),iron)
    for i in [-6,-5,-4,3,4,5,6]:
        for j in [-57,-54]:
            box((i,j,63.18),(.12,1.7,.05),accent)
    keel((-3.27,-55.18,63.14),2.31)
    diver((.18,-53.25,63.15),2.55)
    area((-.66,-56,72),(-2,-54,65),2450,7,'ffd581')
    return (2.5,-62.85,74.2),(-.1,7,32),14.9


def build(shot):
    rng.seed(538)
    return [arrival,lowquay,orchard][shot-1]()


def pipe(start,end,r,col=copper,lit=False):
    a,b=V(start),V(end)
    size=(b-a).length
    axis=(b-a).normalized()
    rod(a,b,r,col,20)
    count=max(1,int(size/(r*12)))
    for i in range(count+1):
        p=a.lerp(b,i/count)
        rod(p-axis*r*.28,p+axis*r*.28,r*1.28,steel,16)
        rod(p-axis*r*.1,p+axis*r*.1,r*1.32,accent if not lit else spark,16)


def walk(x,y,z,n):
    for i in range(n):
        box((x,y+.26*i,z-.08),(3+rand(-.15,.12),.248,.16),pick([wood,umber,wood]))
        for s in [-1,1]:
            xx=x+s*1.24
            box((xx,y+.26*i,z+.01),(.063,.061,.02),nick)
            if i%8==0:
                box((xx,y+.26*i,z-1),(.21,.25,3.4),iron)
                box((xx,y+.26*i,z+.52),(.24,.28,.14),accent)
                box((xx,y+.26*i,z-1.17),(.26,2.08,.25),iron)
                if i%16==0: box((xx,y+.26*i,z+.71),(.2,.23,.07),spark)


def lowquay():
    basin()
    walk(-1.7,-11,.73,18)
    walk(1.7,3.7,.77,28)
    # A line leaves the bulkhead, then takes a turn the trunk doesn't.
    for n in range(3):
        x=6.5+n*2.33
        pipe((x,-12,1.13),(x,9.65,1.13),.82,teal)
        pipe((x,9.65,.33),(x,9.65,13.5),.83,teal)
        pipe((x,9.65,13.5),(x,17.1,13.5),.84,teal)
        for y in (-4.7,2.2,7.3):
            box((x,y,.17),(2.34,.46,2.24),brick)
        for i in range(12):
            box((x-1.1,9.04,i+.62),(.34,.23,.17),steel)
    pipe((5.64,-12,1.75),(5.64,.5,1.75),.13,brass)
    pipe((5.64,.5,1.75),(3.99,.5,1.75),.15,copper)
    pipe((4,.5,1.75),(4,5.4,1.75),.15,copper,True)
    pipe((4,5.4,1.75),(4,5.4,5.75),.15,copper,True)
    pipe((4,5.4,5.75),(6.5,5.4,5.75),.15,copper)
    pipe((6.5,5.4,5.75),(6.5,5.4,2),.15,copper)
    for i in range(9):
        box((4.32,5.4,1.9+.42*i),(.09,.4,.09),iron)
    pipe((3.16,3,1.77),(4,3,1.77),.11,copper)
    pipe((3.25,3,1.77),(3.25,3,1.03),.12,copper)
    for i in range(40):
        box((3.25+rand(-.07,.07),3+rand(-.055,.055),rand(.16,1.01)),(.024,.024,rand(.03,.08)),beacon if i%5==0 else trim)
    for i in (0,1,2):
        ring((3.25,3,.07),up,.21+.26*i,.012,beacon if i==0 else trim)
    for i in range(7):
        x=-9.2-i*2.08
        box((x,11,1.25),(2.12,11,.48),steel)
        for y in [6.5,15]:
            box((x,y,1),(.42,.42,4.3),wood)
            box((x,y,2.6),(.52,.52,.24),accent)
            box((x,y,3.24),(.51,.51,.31),spark)
    haul(-8,2.48,.04,9,.9,brick)
    haul(-11,-3,.18,9,.03,blue)
    for i in (-1,1):
        cable((-8+3*i,2+3*i,.85),(-9.2,6.5,2.7),.33,.044)
    for i in range(22):
        x=rand(-6.5,2)
        y=rand(-4,6)
        box((x,y,.12),(rand(.1,.4),rand(.1,.4),rand(.07,.28)),pick([chalk,teal,blue]))
    for i in range(3):
        sprout(3,3.61+i*.3,.7)
    for i in range(20):
        box((rand(2.54,3.34),rand(2.6,3.67),.12),(rand(.2,.36),rand(.2,.46),rand(.11,.21)),pick([teal,rock]))
    diver((-.31,-3.42,2.27),2.21,True)
    practical((-.31,-4.02,2.38),'24e7ff',93,.5)
    practical((3.5,3.04,2.13),'ff9922',334,1)
    area((-4,-9,8),(-1,-4,2),1450,5,'ffcc87')
    area((-.1,4.6,8),(5,10,4),1390,6,'ff8331')
    return (2.94,-10.2,3.6),(1.69,14,4.73),23.3


leaf=['143d36','1d6552','2d883e','8ba632','abcb35','ffd752']
def sprout(x,y,z):
    for i in range(7):
        a=i*2*pi/7
        p=(x+rand(.08,.27)*cos(a),y+rand(.08,.27)*sin(a),z+rand(.15,.48))
        beam((x,y,z),p,.06,pick(leaf[1:4]),.036)


def fruit_tree(x,y,z,size):
    with at((x,y,z),(0,0,rand(-1,1)),size):
        beam((0,0,-.25),(.19,0,1.18),.47,umber)
        beam((.19,0,1.08),(-.07,.1,2.25),.3,wood)
        for i in range(8):
            a=i*2.41
            start=(.16,0,1.3+.135*i)
            k=rand(.72,1.43)
            end=(k*cos(a),k*sin(a),rand(2.5,3.2)+i*.19)
            joint=(end[0]*.77,end[1]*.57,start[2]+.55)
            beam(start,joint,.21,umber)
            beam(joint,end,.16,wood)
            for j in range(13):
                u,v=rand(-.92,.92),rand(-.86,.86)
                h=rand(-.45,.78)
                bx,by,bz=end[0]+u,end[1]+v,end[2]+h
                shade=int(min(5,max(0,2.4+2.42*h+rand(-.95,.95))))
                box((bx,by,bz),(rand(.43,1),rand(.38,1),rand(.32,.7)),leaf[shade])
                for _ in range(3):
                    box((bx+rand(-.48,.48),by+rand(-.48,.48),bz+rand(-.31,.31)),
                        (.23,.21,.14),leaf[min(5,shade+1)],0,(rand(-.5,.5),.2,u))
                if h<-.1:
                    rod((bx,by,bz),(bx,by,bz-.45),.022,wood,5)
                    box((bx,by,bz-.43),(.225,.24,.25),pick(['ff8c20','ff6217','ffc631',spark]),.045)


def nursery(x,y,z,h,turn):
    with at((x,y,z),(0,0,turn),h):
        haul(0,0,0,10,0,teal)
        box((0,0,1.22),(7.68,2.22,.19),umber)
        for i in range(60):
            a,b=rand(-3.74,3.74),rand(-1,1)
            box((a,b,1.31),(.36,.42,.15),pick(leaf[:3]))
            if i%4==0: sprout(a,b,1.36)
        fruit_tree(-1.31,0,1.33,1.09)
        fruit_tree(2.14,0,1.31,.69)
        for s in [-1,1]:
            box((s*2,0,-.06),(.43,3.5,.41),wood)
            for t in [-1,1]:
                box((s*2,t,-1.55),(.32,.32,3.14),wood)
        pipe((-3.5,-1.18,1.4),(3.5,-1.18,1.4),.067,copper,True)


def orchard():
    # The diverted line has been hand-patched down the generations.
    water(0,0,-.18,55,55)
    for i in range(56):
        a=2*pi*i/56
        for k in range(-2,24):
            r=21+sin(k*.91+3*a)+cos(5*a)*2-max(0,(k-12)*.9)
            x,y=round(r*cos(a)),round(r*sin(a))
            box((x,y,k),(5,5,1.07),pick([rock,blue,'6b6250','4f6567']))
            for j in range(3):
                box((x+rand(-3,3),y+rand(-3,3),k),(rand(.7,2),rand(.5,2.05),rand(.24,1.1)),pick(['40584b',rock,blue]))
        if i%2:
            for j in range(14):
                box((x+sin(a)*.22,y-.46,22-j*.64),(rand(.35,.66),.3,.7),pick(leaf[0:4]))
    walk(-1,-11,.44,44)
    walk(1.2,-.71,.44,43)
    for x,y,s,t in [(-5.8,2,1.18,.48),(5.5,.93,1.05,-.79),(1,12.1,1.38,.04),
                    (-10,9,.95,-.7),(10.7,7,1.21,.5),(-9,-6,1,.3),(7.3,-6,.8,-.2)]:
        nursery(x,y,.09,s,t)
    for j in range(6):
        with at((0,0,4+j*.9),(0,0,j*1.865)):
            box((.8,15.1,.1),(12.6,4.7,.48),blue)
            beam((-5.2,14,-6),(-5.22,14,3.4),.55,iron)
            beam((5.2,14,-6),(5.2,14,3),.55,iron)
            cable((-5.22,14,2.9),(5.25,14,2.9),.52,.052)
            for x in range(-4,5,2):
                box((x,14,2.31+.032*x*x),(.2,.2,.39),spark)
            nursery(.6,15,.64,.96,0)
    for side in (-1,1):
        x=-1+side*1.41
        pipe((x,-11,.97),(x,-.12,.97),.069,copper,True)
        pipe((x,-.12,.97),(x+side*2.22,1,1.64),.07,copper)
    for i in range(250):
        p=(rand(-10,10),rand(-6,13),rand(.38,15))
        box(p,(.022,.033,.029),pick([spark,dial,accent]))
    # Copper training hoops, hang lamps and tiny pollinators in the roof shaft.
    for i in range(2):
        cable((-12,5,12-i*2),(12,8,13-i*2),3.5,.036,umber)
        for j in range(-5,6):
            k=(j+6)/12
            v=V((-12,5,12-i*2)).lerp(V((12,8,13-i*2)),k)-up*(3.5*sin(k*pi))
            box(v-up*.16,(.19,.19,.32),spark)
            box(v-up*.02,(.26,.26,.09),iron)
    diver((-.98,-3.5,.445),2.64)
    area((-1,0,12),(0,4,0),4300,9,'ffb04b')
    area((3,8,5),(0,1,2),1560,5,'ffbe64')
    area((-4,-6,5),(-1,-4,1),530,3,'ffc170')
    for a,b in [(-5,1),(5,2),(1,11),(-7,12),(11,7)]:
        practical((a,b,3.8),'ff9421',410,1.8)
    return (1.3,-9.65,2.91),(0,5,2.94),21.4
