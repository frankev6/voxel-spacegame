"""Living shell studies. tools/pv molter_light --variant 1 --views 1 2 3

0 is the original. 1–3 keep the same clay and still light. Only the viewer moves.
The paired colours are a Metal study. The market and field guide use molter.py.
"""
from math import sin, cos, pi, radians
from random import Random
from studio import mesh
from pilots import oval, stroke
import molter
from molter import SUN, SKY, FOG


def orbit(deg):
    a=radians(deg)
    return ((-.119+5.03*sin(a),-.91-5.03*cos(a),.528),(-.119,-.91,1.956),19.62)


VIEWS=[orbit(a) for a in (-36,0,36)]+[orbit(i*2) for i in range(-18,19)]


def light(pair, power=1):
    def value(c):
        return bytes(min(255,round(x*power)) for x in bytes.fromhex(c)).hex()
    return '~'+value(pair[0])+':'+value(pair[1])


def point(shell,u,t,depth=.007):
    x,y,z=shell(u,t)
    return x,y-depth,z


def vein(shell,knots,w,pair):
    stroke([(*point(shell,u,t),w*r) for u,t,r in knots],light(pair,.53),n=7,samples=4,
           bands=((.75,light(pair)),(1.33,light(pair,1.27)),(2,light(pair,.83))))


class Tideglass:
    """A capillary splits from the growth ridge on each living plate."""
    cool=('37ffcb','984bff')
    white=('9bffe7','65baff')

    def crown(self,shell,w,h,lean,old):
        if old and h<1.2:
            return
        for s in (-1,1):
            vein(shell,[(s*.08,.294,.16),(s*.27,.51,1.24),(s*.591,.697,.86),(s*.66,.903,.02)],
                 .038*w,self.cool)
            for j in range(3):
                r=w*(.041-.009*j)
                oval(point(shell,s*(.284+.095*j),.678+.064*j),(r,r,r*1.34),light(self.white),n=8)

    def rib(self,j,x,y,z):
        # Leave a few interruptions in the line where the shell has split.
        if j%5==4:
            return
        stroke([(x+.015,y-.306,z-.06,.004),(x+.192,y-.361,z-.006,.033),
                (x+.672,y-.307,z+.36,.026),(x+1.19,y+.032,z+.689,.003)],
               light(self.cool,.46),n=10,samples=5,
               bands=((.6,light(self.cool,.91)),(1,light(self.white)),(1.4,light(self.cool)),
                      (2.4,light(self.cool,.69))))
    def gill(self,j,x,z):
        stroke([(x+.024,-1.156,z-.007,.003),(x+.152,-1.335,z+.08,.018+.003*sin(1.6*j)),
                (x+.432,-1.357,z+.203,.019),(x+.703,-1.302,z+.349,.004)],
               light(self.cool,.43),n=9,samples=4,bands=((.5,light(self.white)),(1,light(self.cool)),
                   (2,light(self.cool,.56))))
    def limb(self,surface,w,j):
        for s in (-1,1):
            stroke([(*surface(t,r,s*.67),w*k) for t,r,k in
                    ((-.04,1.37,.012),(.148,1.46,.067),(.407,1.32,.048),(.611,1.07,.006))],
                   light(self.cool,.46),n=8,samples=4,bands=((.75,light(self.cool)),(2,light(self.white,.73))))


class Firefly:
    """Colonies of light organs grow in uneven groups around the feeding limbs."""
    amber=('ff328f','ffe65c')
    hot=('ff8951','86ffdb')

    def __init__(self):
        self.rng=Random(566)

    def pore(self,p,r,aspect=1):
        pair=self.hot if self.rng.random()>.74 else self.amber
        x,y,z=p
        oval(p,(r,r*.78,r*aspect),light(pair,self.rng.uniform(.76,1.16)),n=10)
        if r>.024:
            oval((x,y-.673*r,z+.084*r),(.59*r,.24*r,.65*r*aspect),light(self.hot,1.16),n=8)
    def crown(self,shell,w,h,lean,old):
        if h<.9:
            return
        # Big organs sit in the deepest channel, satellites follow their own grooves.
        for i in range(10):
            t=.23+.06*i
            u=.41*sin(6*t+lean*4)
            r=w*(.041+.071*sin(pi*i/9)**3)
            self.pore(point(shell,u,t),r,1.28)
            if i%2:
                self.pore(point(shell,u-.246,t-.029),w*.036)
                self.pore(point(shell,u+.268,t+.02),w*.022)
    def rib(self,j,x,y,z):
        for k in range(7):
            t=(k+self.rng.random()*.55)/7
            self.pore((x+.179+.56*t,y-.357+.038*t,z+.029+.37*t+.032*sin(k+2*j)),
                      .013+.033*self.rng.random()**2)
    def gill(self,j,x,z):
        for k in range(5):
            t=(k+.33*self.rng.random())/5
            self.pore((x+.132+.398*t,-1.338,z+.093+.158*t+.04*sin(j*.93+k)),
                      .011+.023*self.rng.random(),1.5)
    def limb(self,surface,w,j):
        for i in range(12):
            a=-1.35+.229*i
            t=.18+.086*sin(3*a+j)
            self.pore(surface(t,1.452,a),(.057+.118*self.rng.random())*w)
            if i%2==1:
                self.pore(surface(.365,1.354,a),w*.058)


class Silk:
    """A luminous folded film under the broad scutes and the cheek fans."""
    silk=('ff5e97','18ddfc')
    pearl=('ac7fff','73ffe5')

    def crown(self,shell,w,h,lean,old):
        # Tapered windows let light from the underlayer escape through each flute.
        for lobe in (-1,1):
            rings=[]
            count=17
            for i in range(count):
                t=i/(count-1)
                v=.246+.653*t
                r=.025+.289*sin(pi*t)**.76
                base=.281+.205*t+.067*sin(5*t+lean*3)
                for k in range(6):
                    u=lobe*(base+r*(k*.4-1))
                    rings.append(point(shell,u,v,.016))
            for k,power in enumerate((.35,.64,1.07,.68,.32)):
                faces=[]
                for i in range(count-1):
                    a=i*6+k
                    f=(a,a+1,a+7,a+6)
                    faces.append(f if lobe>0 else f[::-1])
                mesh(rings,faces,light(self.silk if k!=2 or old else self.pearl,power))
    def rib(self,j,x,y,z):
        if j<2:
            return
        w=.048+.019*sin(j*.719)
        stroke([(x+.087,y-.288,z-.024,.006),(x+.253,y-.347,z+.028,w,.022),
                (x+.684,y-.293,z+.368,.045,.018),(x+1.159,y+.027,z+.649,.004)],
               light(self.silk,.47),(0,0,1),n=10,samples=4,
               bands=((.5,light(self.pearl,.73)),(1.25,light(self.silk,.78)),(2,light(self.silk,.46))))
    def gill(self,j,x,z):
        stroke([(x+.054,-1.212,z,.008),(x+.231,-1.333,z+.115,.055,.027),
                (x+.438,-1.318,z+.205,.04,.018),(x+.649,-1.291,z+.32,.005)],
               light(self.silk,.55),(0,0,1),n=11,samples=4,
               bands=((.75,light(self.silk,.9)),(1.25,light(self.pearl,.75)),(2,light(self.silk,.44))))
    def limb(self,surface,w,j):
        if j>3:
            return
        stroke([(*surface(.418,1.307,(i-5)*.253),w*(.011+.102*sin(i*pi/10))) for i in range(11)],
               light(self.silk,.57),n=9,samples=2,bands=((3,light(self.pearl,.84)),(7,light(self.silk,.71))))


def build(variant=0):
    molter.museum()
    molter.molter((None,Tideglass(),Firefly(),Silk())[variant])
    molter.counter()
    molter.merchant.customer(0,-2.174,.003,step=0)
