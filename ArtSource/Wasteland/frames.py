"""Three alternatives to placing individual hull cubes. Geometry in metres, +Y aft."""
from contextlib import contextmanager
import math
from math import pi, sin, cos
from mathutils import Vector as V

# Each prefab is tagged as a placement. An exploded view moves the whole piece.
group=None
spread=0
cut=False
cream='edddba'
alloy='86857a'
dark='252f36'
gun='454b4f'
rubber='121619'
oxide='ae361f'
signal='f64812'
bone='b2ab92'
yellow='e69b14'
green='426c61'
glass='102731'
warm='+ffdf80'
white='+e4fafb'


@contextmanager
def module(name,offset=(0,0,0)):
    global group
    last=group
    group=name
    with at(V(offset)*spread):
        yield
    group=last


def shell(rows,c,edge=.012):
    # A convex armour panel defined by keel, shoulder and crown at each station.
    verts=[]
    for y,x,w,b,h,k in rows:
        verts.extend([(x-w,y,b),(x+w,y,b),(x+w,y,h-k),(x+w-k,y,h),
                      (x-w+k,y,h),(x-w,y,h-k)])
    f=[tuple(range(6)),tuple(reversed(range(len(verts)-6,len(verts))))]
    for i in range(0,len(verts)-6,6):
        for j in range(6):
            n=(j+1)%6
            f.append((i+j,i+j+6,i+n+6,i+n))
    mesh(verts,f,c,edge)


def shock(a,b):
    v=V(b)-V(a)
    rod(a,b,.06,alloy)
    rod(a,V(a)+v*.57,.09,rubber)
    for k in range(8):
        rod(V(a)+v*k*.073,V(a)+v*(k*.073+.032),.115,yellow)


def undercarriage(style,dye):
    with module('Chassis'):
        for x in [-.44,.44]:
            box((x,0,.535),(.19,4.47,.248),dark,.03)
        for j in range(8):
            box((0,-1.96+j*.56,.592),(1.457,.492,.191),gun,.026)
        shell([(-2.48,0,.51,.515,.656,.041),(-1.93,0,.742,.353,.72,.053)],alloy)
        for s in [-1,1]:
            rod((s*.74,-1.14,.516),(s*.74,1.139,.516),.082,dark,8)
    train = [(-1.63,.708),(1.59,.788)] if style!='mantle' else [(-1.71,.68),(.174,.67),(1.637,.67)]
    for i,(y,r) in enumerate(train):
        for s in [-1,1]:
            with module(('Left' if s==-1 else 'Right')+' wheel '+str(i+1),(s*1.02,0,-.17)):
                for a in [-1,1]:
                    beam((s*.5,y+.37*a,.456),(s*1.245,y,.597),.113,alloy,.094,.014)
                    rod((s*.526,y+.223*a,.77),(s*1.22,y,.693),.044,gun)
                rod((s*.52,y,.7),(s*1.23,y,.7),.136,gun)
                shock((s*.726,y,1.281),(s*1.055,y,.547))
                tire(s*1.199,y,r,r,s,.68,dye)
                for j in range(16):
                    with at((s*1.199,y,r),(j*pi/8,0,0)):
                        box((s*.348*r,0,r*.622),(.031,.032,.086),alloy if j%5==0 else gun)
                        box((s*.401*r,0,r*.778),(.021,.043,.075),dark,0,(.27,0,0))


def cabin(style):
    for s in [-1,1]:
        with module('Driver' if s>0 else 'Passenger',(s*.22,0,.59)):
            seat((s*.347,.037,.69))
    with module('Roll cage',(0,0,1.567)):
        for s in [-1,1]:
            pts=[(s*.764,-1.21,1.064),(s*.627,-.368,1.929),(s*.626,.636,1.957),(s*.774,1.56,1.082)]
            for a,b in zip(pts,pts[1:]):
                rod(a,b,.064,dark,8)
            rod(pts[2],(s*.732,.52,.646),.068,gun)
            rod((s*.692,.64,1.88),(-s*.621,.667,1.126),.038,gun)
            box((s*.87,-.64,1.422),(.231,.145,.113),dark,.023)
            rod((s*.69,-.64,1.36),(s*.889,-.644,1.422),.033,gun)
        box((0,-.369,1.914),(1.309,.116,.119),dark,.021)
        if style!='spar':
            shell([(-1.159,0,.697,1.12,1.246,.06),(-.381,0,.578,1.155,1.894,.096)],glass)
            for s in [-1,1]:
                mesh([(s*.736,-1.08,1.171),(s*.608,-.32,1.874),(s*.609,.591,1.903),(s*.727,.57,1.182)],[(0,1,2,3)],glass)
                beam((s*.72,-.056,1.213),(s*.614,.138,1.911),.062,gun)
            rod((0,-1.091,1.262),(0,-.345,1.933),.028,gun)
        else:
            rod((0,-1.186,1.15),(0,-.372,1.915),.034,gun)
    with module('Roof rack',(0,.14,2.04)):
        if style=='spar':
            for i in range(5):
                box((0,-.278+i*.185,1.977),(1.346,.109,.065),gun,.01)
        else:
            shell([(-.498,0,.688,1.926,2.019,.024),(.779,0,.694,1.948,2.103,.041)],cream if style=='keel' else green)
            box((0,.209,2.073),(.716,.824,.124),dark,.021)
            for i in range(5):
                box((0,-.098+i*.131,2.146),(.639,.052,.045),gun,.006)
        box((0,-.418,2.036),(1.109,.149,.151),rubber,.022)
        for i in range(9):
            box((i*.117-.468,-.494,2.046),(.094,.022,.076),white if i%4 else warm,.004)


def tail(style,fit):
    with module('Power unit',(0,1.309,.607)):
        shell([(.618,0,.729,.647,1.315,.113),(2.249,0,.763,.615,1.176,.123)],dark)
        for i in range(8):
            box((0,.819+.148*i,1.332-.012*i),(1.177,.081,.085),alloy,.009,(-.31,0,0))
        for s in [-1,1]:
            for i in range(2):
                a=(s*.77,1.09+.259*i,1.073)
                b=(s*.81,1.44+.259*i,1.771+.19*i)
                rod(a,b,.085,gun)
                rod(b,V(b)+V((0,.041,.09)),.09,rubber)
        box((0,2.311,.691),(1.74,.169,.21),gun,.031)
        for s in [-1,1]:
            box((s*.618,2.395,.745),(.398,.054,.069),'+ff2909',.009)
    for s in [-1,1]:
        with module('Port rack' if s==-1 else 'Starboard rack',(s*.37,1.677,1.234)):
            with at((s*.336,1.881,1.517),scale=1.21):
                if fit=='lift':
                    booster((0,0,0))
                else:
                    cage((0,0,0),yellow if s==1 else alloy)
    with module('Whip',(-.454,.7,1.7)):
        flag(-.695,.644,1.136,1.876,signal,.974)


def keel():
    with module('Prow',(0,-1.133,.352)):
        shell([(-2.44,0,.787,.58,.916,.105),(-1.929,0,.836,.494,1.051,.117)],dark)
        for i in range(11):
            box((i*.072-.36,-2.453,.755),(.038,.023,.206),gun)
        for s in [-1,1]:
            box((s*.59,-2.429,.772),(.316,.085,.142),rubber,.009)
            box((s*.591,-2.481,.79),(.263,.01,.048),white)
            box((s*.591,-2.474,.723),(.127,.019,.018),warm)
            beam((s*.19,-2.49,.529),(s*.83,-2.306,.547),.099,alloy)
            box((s*.32,-2.505,.518),(.114,.092,.136),oxide,.014)
    for s in [-1,1]:
        with module('Cowl '+str(s),(s*.32,-.622,.905)):
            shell([(-2.43,s*.389,.378,.859,.957,.061),(-1.123,s*.401,.39,.745,1.288,.116)],signal if s==1 else cream)
            for j in range(4):
                box((s*.447,-1.678+j*.117,1.151+j*.029),(.306,.064,.029),dark,.004,(.274,0,0))
        with module('Sill '+str(s),(s*.96,0,.5)):
            shell([(-1.079,s*.708,.181,.534,1.205,.068),(.73,s*.716,.205,.562,1.397,.109)],signal)
            box((s*.921,-.301,.981),(.019,.726,.439),cream,.009)
            box((s*.932,-.275,.977),(.021,.611,.368),dark,.008)
            number((s*.948,-.26,.991),.063,s)
            for i in range(4):
                box((s*.935,.183+i*.099,1.017),(.066,.052,.373),gun,.008,(-.289,0,0))
            rod((s*.946,-.872,.585),(s*.946,.879,.586),.059,gun)
        for j,(y,h) in enumerate([(-1.63,1.501),(1.59,1.668)]):
            if cut and s==1 and j==0:
                continue
            with module(('Front' if not j else 'Rear')+' wing '+str(s),(s*.842,(-1 if j==0 else 1)*.299,1.051)):
                for t in [-1,1]:
                    beam((s*.654,y+t*.394,1.04),(s*1.043,y+t*.38,h-.069),.099,gun)
                for k in range(-1,2):
                    col=signal if k!=1 else (cream if j==0 else dark)
                    box((s*1.129,y+k*.527,h-abs(k)*.147),(.692,.585,.119),col,.025,(-k*.534,0,0))
                    box((s*1.435,y+k*.527,h-abs(k)*.147+.063),(.047,.553,.019),dark,.005,(-k*.534,0,0))
                for t in [-1,1]:
                    for k in [-1,1]:
                        box((s*1.124+k*.233,y+t*.188,h+.062),(.026,.049,.015),gun)
                box((s*1.102,y-.778,h-.258),(.389,.059,.079),warm if j==0 else rubber,.014)
    with module('Hood intake',(0,-.348,1.3)):
        shell([(-2.147,0,.149,.874,1.042,.037),(-1.238,0,.244,1.11,1.367,.061)],gun)
        for j in range(6):
            box((0,-1.952+j*.107,1.116+j*.038),(.294,.059,.043),dark,.007,(.33,0,0))


def spar():
    with module('Winch',(0,-1,0)):
        box((0,-2.289,.773),(1.302,.263,.387),dark,.045)
        rod((-.376,-2.42,.782),(.376,-2.42,.782),.119,alloy)
        for i in range(17):
            rod((-.246+i*.031,-2.42,.782),(-.221+i*.031,-2.42,.782),.129,gun)
        box((.196,-2.56,.753),(.077,.054,.178),oxide,.013)
    for s in [-1,1]:
        with module('Space frame '+str(s),(s*.846,0,.7)):
            pts=[(s*.593,-2.417,.64),(s*.76,-1.643,1.357),(s*.748,-1.027,1.27),(s*.87,-.437,.649),
                 (s*.879,.496,1.284),(s*.776,1.569,1.461),(s*.691,2.22,.672)]
            for a,b in zip(pts,pts[1:]):
                rod(a,b,.079,yellow,8)
            for i in (1,2,4,5):
                rod(pts[i],(s*.65,pts[i][1],.536),.051,gun)
                rod(pts[i],(-s*.75,pts[i][1],pts[i][2]),.043,gun)
            shock((s*.759,-1.228,1.573),(s*1.151,-1.449,.624))
            box((s*.61,-2.155,1.033),(.33,.208,.233),yellow,.044)
            for j in [-1,1]:
                rod((s*.61+j*.075,-2.257,1.038),(s*.61+j*.075,-2.286,1.038),.061,white,8)
            rod((s*.752,-.516,.752),(s*.752,.537,.752),.174,oxide)
            for y in [-.345,.394]:
                rod((s*.752,y,.752),(s*.752,y+.079,.752),.19,alloy)
            beam((s*.754,.43,1.29),(s*.641,1.983,2.074),.094,yellow)
            beam((s*.641,1.983,2.074),(s*.588,2.158,1.01),.086,dark)
        with module('Radiator '+str(s),(s*.404,-.664,.756)):
            box((s*.31,-1.652,.955),(.549,1.23,.346),gun,.029,(.24,0,0))
            for j in range(8):
                box((s*.31,-2.071+j*.121,1.039+j*.029),(.441,.068,.116),alloy,.009,(.24,0,0))


def mantle():
    with module('Plough',(0,-1.159,.1)):
        for s in [-1,1]:
            shell([(-2.675,s*.645,.638,.413,.891,.086),(-2.34,s*.705,.702,.457,1.285,.095)],gun)
            for j in range(6):
                box((s*(.171+j*.187),-2.702,.68),(.115,.076,.434),alloy,.013,(-.21,0,0))
    for s in [-1,1]:
        for j in range(7):
            side='Left' if s<0 else 'Right'
            with module(f'{side} shingle {j+1}',(s*1.262,(j-3)*.143,.63)):
                y=-2.136+j*.674
                shell([(y-.334,s*1.073,.472,1.384,1.723,.111),
                       (y+.323,s*1.073,.472,1.384,1.885,.128)],green if j!=4 else yellow)
                box((s*1.547,y,1.536),(.019,.493,.052),dark)
                for i in range(3):
                    box((s*1.115,y-.122+.108*i,1.781+.026*i),(.449,.047,.062),dark,.008,(.239,0,0))
        with module('Headlamp '+str(s),(s*1.262,-.52,.63)):
            box((s*1.156,-2.482,1.495),(.576,.042,.105),white,.012)
            for j in range(3):
                box((s*.692,-1.92+j*.291,1.224),(.387,.127,.279),bone,.017,(-.21,0,0))
    with module('Armoured brow',(0,-.843,1.36)):
        shell([(-2.568,0,.699,.749,1.236,.114),(-1.16,0,.704,.651,1.435,.079)],green)
        for i in range(9):
            box((0,-2.396+i*.127,1.284+i*.018),(.771,.068,.071),dark,.009,(.14,0,0))
        box((0,-2.569,1.068),(.821,.065,.067),warm)


def build(api,style='keel',fit='',exploded=0,damage=False):
    global spread,cut
    for key in ('at','mesh','box','beam','rod','tire','seat','flag','number','cage','booster'):
        globals()[key]=api[key]
    spread=exploded
    cut=damage
    undercarriage(style,{'keel':signal,'spar':yellow,'mantle':alloy}[style])
    cabin(style)
    tail(style,fit)
    {'keel':keel,'spar':spar,'mantle':mantle}[style]()
