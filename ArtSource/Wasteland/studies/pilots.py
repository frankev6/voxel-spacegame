"""Pilot silhouettes in motion and at the wheel. Preview with tools/pv pilots --variant 0, 1 or 2."""
from math import cos, pi, sin
from random import Random

from studio import (V, at, beam, box, rod, hose, ring, bolts, brass, paint, trim,
                    accent, iron, steel, light, nick, soot, scenery, part, socket)
from mechanics import shell, joint, black, ivory
import crew
import strata

SUN = (-.39, -.85, .84)
SKY = ('ffc99e', '287ac9', 'ffe2b7')
FOG = 17
VIEWS = []
SKIN, INDIGO, GOLD, RED, GLOW = '64312e', '2e3049', 'f6a82d', 'c33d27', '+65ffff'
MARINE, PALE, TEAL = '18576b', '9dcaaa', '3fbdb3'
RUBY, PLUM, ROSE = 'bd335b', '532745', 'e86d77'
SIDES = (-1, 1)


def stage(i):
    rng = Random(37)
    palette = (('ad825d','9b6745','e3b686'), ('99644a','bf8c5a','82563b'),
               ('42696e','749a9c','527a83'))[i]
    box((0,0,-.12),(120,120,.238),palette[0])
    for j in range(480):
        a,b = rng.uniform(-4,4),rng.uniform(-2,8)
        w = rng.uniform(.01,.135)
        box((a,b,0),(w,.6*w,w*.46),rng.choice(palette),0,(0,0,b))
    for s in SIDES:
        for j in range(4):
            y = 12 + j*3 + s
            strata.butte(s*rng.uniform(6.1,9.1),y,-.6,rng.uniform(3.9,6.5),rng.uniform(3,8))
    if i==0:
        for j in range(117):
            k=rng.random()
            h=rng.uniform(.18,.57)*k**2
            x=rng.uniform(-.55,-.069)+k*.628
            y=rng.uniform(-.46,.61)+k*.42
            w=rng.uniform(.003,.028)
            box((x,y,h),(1.3*w,w,.78*w),rng.choice(palette),.003,(h*15,x*8,y*23))
    if i==2:
        for s in SIDES:
            for j in range(35):
                x,y=s*rng.uniform(2.58,6.31),rng.uniform(2.1,8)
                length=rng.uniform(.13,.82)
                for n in range(4):
                    w=rng.uniform(.024,.123)
                    a=(x+n*.074,y,-.039)
                    b=(x+.192*cos(j+n)+n*.074,y+.17*sin(j),length*rng.uniform(.61,1))
                    beam(a,b,w,rng.choice((MARINE,TEAL,'193637')),w*.29,.0021)
                    if j%5==0:
                        shell(b,(w,w,w),GOLD)
        for j in range(135):
            a,b = rng.uniform(-5,5),rng.uniform(-1,4)
            box((a,b,.018),(rng.uniform(.06,.5),.018,.008),rng.choice((TEAL,PALE,'337599')))
    for j in range(3):
        strata.butte(-6+j*6,21+j*3,-1,7,3.7+j%2)


def controls():
    # One open saddle and a split back, leaving the actual pack behind the seat.
    shell((0,-.18,.1),(.99,1.31,.21),black)
    for s in SIDES:
        box((s*.432,-.183,.191),(.091,1.166,.153),trim,.012)
        bolts((s*.432,-.704,.268),(s*.432,.32,.268),7,.018,brass)
        beam((s*.32,-.61,.221),(s*.32,-.61,.76),.086,iron,.1,.014)
        box((s*.306,-.61,.723),(.213,.203,.16),paint,.032)
        box((s*.306,-.714,.723),(.138,.024,.077),iron,.006)
        box((s*.306,-.727,.723),(.107,.012,.033),GLOW,.004)
        rod((s*.263,-.57,.71),(s*.263,-.484,.823),.046,brass,16)
        rod((s*.263,-.484,.782),(s*.263,-.484,.925),.038,black,16)
        box((s*.301,-.19,.391),(.109,.693,.296),paint,.042)
        box((s*.351,-.176,.374),(.032,.571,.211),iron,.022)
        for j in range(6):
            box((s*.372,-.351+j*.071,.368),(.033,.032,.143),brass if j==1 else steel,.006,(.39,0,0))
        with at((s*.363,.138,.39),(0,0,pi/2)):
            joint((0,0,0),.11,accent,.041)
        box((s*.295,.193,.496),(.097,.089,.438),trim,.015,(-.17,0,0))
        beam((s*.31,-.1,.53),(s*.31,.172,.715),.052,steel,.05,.006)
        box((s*.16,-.643,.278),(.241,.257,.095),steel,.012,(.31,0,0))
    box((0,.014,.294),(.61,.657,.236),black,.04)
    for j in range(5):
        box((0,-.195+.104*j,.417),(.49,.1,.11),'713e2b',.017)
    box((0,.205,.58),(.551,.13,.321),black,.043)
    box((0,-.653,.621),(.476,.215,.18),trim,.017)
    for j in (-1,0,1):
        box((j*.134,-.644,.737),(.115,.109,.05),black,.005)
        box((j*.134,-.644,.765),(.078,.077,.009),GLOW if j else GOLD)


def pack(at_point,nozzle,turn=0):
    with at(at_point,(turn,0,0)):
        with part('pack'):
            crew.pack(0)
            for side in SIDES:
                x = side*.25
                nozzle(side)
                socket('relic_top_'+str(side),(x,0,.265))
                socket('relic_rear_'+str(side),(x,.255,0))
                for z in (-.142,.126):
                    box((side*.49,0,z),(.052,.25,.043),ivory,.007)
                box((side*.509,0,-.006),(.018,.225,.176),iron,.005)
                for t in (-1,0,1):
                    box((side*.521,t*.057,0),(.014,.029,.13),GLOW if t==-1 else steel,.003,(.19,0,0))


def focus(p,r,col=GLOW):
    with at(p,scale=r):
        rod((0,.69,0),(0,-.25,0),1,black,24)
        ring((0,-.231,0),(0,1,0),.927,.089,brass,24)
        rod((0,-.24,0),(0,-.27,0),.771,col,24)
        rod((-.141,-.27,0),(-.141,-.317,0),.418,soot,24)
        rod((.053,-.32,.237),(.053,-.336,.237),.159,light,16)


def cuff(a,b,w,col):
    a,b = V(a),V(b)
    beam(a,b,w,col,w*1.13,w*.18)
    for t,c in ((.13,black),(.19,brass),(.75,black),(.82,ivory)):
        beam(a.lerp(b,t),a.lerp(b,t+.06),w*1.074,c,w*1.199,w*.1)


def paw(p,s,grip=False):
    with at(p,rot=(.96 if grip else 0,0,.147*s),scale=.77 if grip else 1):
        shell((0,0,0),(.208,.269,.128),black)
        shell((0,-.028,.042),(.185,.194,.118),paint)
        for j in (-1,0,1):
            y = -.14+.023*abs(j)
            box((j*.069,y,-.023),(.061,.148,.087),ivory,.016)
            box((j*.069,y-.078,-.043),(.04,.038,.042),black,.008)


def jackal(seated):
    # Running spine tilts up on the saddle. The lower forelegs fold to the grips.
    hip = (0,.025,.63) if seated else (0,.446,.804)
    chest = (0,-.14,1.016) if seated else (0,-.21,.899)
    neck = (0,-.244,1.247) if seated else (0,-.405,1.042)
    shell(hip,(.422,.421,.344),SKIN)
    cuff(hip,chest,.284,black)
    shell(chest,(.472,.482,.405),RED)
    shell(neck,(.352,.328,.299),ivory)
    pack((0,.438,1.049) if seated else (0,.174,1.097),kicker,0 if seated else -.65)
    for s in SIDES:
        front=(s*.238,chest[1],chest[2])
        rear=(s*.193,hip[1],hip[2])
        if seated:
            wrists=((s*.38,-.221,.761),(s*.261,-.482,.845))
            ankles=((s*.185,-.384,.562),(s*.159,-.593,.373))
        elif s==-1:
            wrists=((-.254,-.53,.627),(-.343,-.927,.399))
            ankles=((-.21,.493,.427),(-.214,.891,.174))
        else:
            wrists=((.27,-.089,.556),(.267,-.425,.08))
            ankles=((.206,.089,.629),(.182,.167,.199))
        for a,(k,b),hand in ((front,wrists,True),(rear,ankles,False)):
            cuff(a,k,.144 if hand else .18,RED)
            with at(k,(0,0,pi/2)):
                joint((0,0,0),.096,ivory,.076)
            cuff(k,b,.106,INDIGO)
            paw(b,s,seated and hand)
            shell(a,(.196,.252,.235),ivory if hand else RED)
            with at(a,(0,0,pi/2)):
                joint((0,-s*.083,0),.055,brass,.023)
    with at(V(neck)+V((0,-.11,.117)),(.101,.04,.268 if not seated else .023)):
        shell((0,0,0),(.449,.476,.379),'ce5421')
        shell((0,-.102,-.003),(.49,.331,.251),black)
        shell((0,-.272,-.119),(.32,.28,.184),ivory)
        shell((0,-.392,-.086),(.204,.127,.115),black)
        for s in SIDES:
            with at((s*.19,-.19,-.039),(0,0,.62*s)):
                focus((0,0,0),.049,GOLD)
            beam((.091*s,-.393,-.134),(.139*s,-.438,-.255),.06,brass,.044,.01)
            for t in range(3):
                box((s*.039,-.46,-.062-.018*t),(.046,.019,.008),nick,.003)
            with at((s*.156,.09,.04),(-.82,s*.83,.09*s)):
                for idx in range(6):
                    box((0,0,.059*idx),(.115-.009*idx,.108,.082),SKIN if idx<4 else 'ed981d',.012)
                    box((0,-.057,.059*idx),(.058,.016,.026),ivory if idx%2 else black,.003)
        for s in SIDES:
            with at((s*.168,-.254,.029),(.09,-s*.183,s*.285)):
                focus((0,0,0),.071)
                beam((-s*.059,-.019,.035),(s*.071,-.019,.084),.056,SKIN,.078,.012)
            shell((s*.178,-.223,-.101),(.071,.218,.108),ivory)
            for j in range(3):
                box((s*.218,-.245+j*.047,-.075),(.022,.021,.059),black,.005,(-.23,0,0))
            with at((s*.174,.036,.1),(-.229 if seated else -.569,s*.351,.17*s)):
                for j in range(8):
                    w=.168-.013*j
                    box((0,.014*j,.042+j*.055),(w,.108,.09),RED if j<6 else black,.017)
                    box((0,-.053+.014*j,.054+j*.055),(w*.48,.031,.058),GOLD if j<5 else ivory,.003)
                joint((0,-.059,.032),.052,brass,.028)
            # Split cheek vanes.
            for j in range(2):
                a=(s*.205,-.02,-.048-j*.073)
                b=(s*(.374-.042*j),.302,-.027-j*.115)
                beam(a,b,.081,ivory,.071,.011)
        with at((0,-.192,.145),(.26,0,0)):
            shell((0,0,0),(.179,.156,.157),SKIN)
            focus((0,-.084,.009),.066,'+ff8c1a')
        for j in range(4):
            box((0,-.109+j*.059,.212),(.111,.034,.048-j*.004),black,.009)
        for s in SIDES:
            hose([(s*.162,-.231,-.103),(s*.262,-.153,-.21),(s*.257,.015,-.213),
                  (s*.221,.097,-.114)],.022,iron,10)
            for j in range(3):
                box((s*.262,-.088+j*.042,-.214),(.041,.013,.04),brass,.003)
    if not seated:
        p=V(hip)
        for j in range(10):
            q=V((0,.619+j*.078,.808+.083*sin(.6*j)+.024*j))
            beam(p,q,.123-j*.006,RED if j%4 else ivory,.093,.011)
            p=q



def pinion(a,b,w,c):
    root,tip=V(a),V(b)
    beam(root,tip,w,black,w*.441,w*.131)
    beam(root.lerp(tip,.039),root.lerp(tip,.68),w*1.054,c,w*.465,w*.107)
    beam(root.lerp(tip,.72),root.lerp(tip,.796),w*1.033,ivory,w*.493,w*.099)
    beam(root.lerp(tip,.87),tip,w*.813,c,w*.532,w*.086)


def kestrel(seated):
    # Long vanes fan sideways to bleed altitude. Each rake folds in two, either side of the pack.
    core=V((0,-.04,.825 if seated else 1.189))
    with at(core):
        shell((0,0,-.024),(.426,.471,.491),MARINE)
        shell((0,-.149,.041),(.413,.318,.412),ivory)
        for j in range(4):
            box((0,-.239-j*.011,-.152+j*.064),(.254+j*.08,.111,.082),TEAL,.02)
        pack((0,.452,.223) if seated else (0,.277,.199),duct,0 if seated else -.625)
        if seated:
            cuff((0,-.154,.058),(0,-.289,.402),.224,ivory)
        # Raptor mask with a keel and twin pit receptors.
        with at((0,-.342,.468 if seated else .174),(.071,0,.844 if seated else .179)):
            shell((0,0,0),(.572,.449,.394),MARINE)
            shell((0,-.167,.031),(.593,.319,.259),black)
            for s in SIDES:
                with at((s*.18,-.322,.044),(0,0,.203*s)):
                    focus((0,0,0),.094,GOLD)
                    beam((-.112*s,-.039,.048),(.13*s,.014,.132),.072,ivory,.107,.021)
                for j in range(3):
                    pinion((s*(.117+j*.046),-.141,.112),
                           (s*(.37+j*.056),.224,.394-j*.11),.082,TEAL if j else GOLD)
                for j in range(3):
                    pinion((s*.24,-.154,.013-j*.053),(s*(.385-j*.038),.075,.009-j*.107),.079,ivory)
                shell((s*.101,-.297,-.068),(.101,.123,.114),GOLD)
            for j in range(6):
                shell((0,-.301-.03*j,.023-.026*j-j*j*.0034),
                      (.162-.018*j,.14,.125-.007*j),GOLD if j<4 else 'c57113')
            for j in range(4):
                box((0,-.16+.086*j,.188+j*.011),(.111,.087,.078),GOLD if j==0 else TEAL,.012)
        for s in SIDES:
            # The thumb stays free of the feathers and reaches the steering grips.
            a=(s*.179,-.147,.11)
            b=(s*.298,-.216,-.103) if seated else (s*.347,-.06,-.21)
            q=(s*.26,-.443,.016) if seated else (s*.286,-.195,-.299)
            cuff(a,b,.096,MARINE)
            cuff(b,q,.084,TEAL)
            paw(q,s,True)
            hip=(s*.111,.034,-.11)
            knee=(s*.177,-.306,-.246) if seated else (s*.161,.173,-.391)
            ankle=(s*.161,-.532,-.442) if seated else (s*.225,.537,-.339)
            cuff(hip,knee,.142,MARINE)
            cuff(knee,ankle,.091,black)
            shell(knee,(.136,.178,.157),ivory)
            with at(ankle,(0 if seated else -1.38,0,0)):
                for j in (-1,0,1):
                    pinion((0,0,0),(j*.08,-.137,-.081),.052,GOLD)
            # The two spars pivot around the elbow when folded.
            a=(s*.152,-.114,.148)
            b=(s*.394,-.06,.511) if seated else (s*.713,-.266,.234)
            q=(s*.414,.056,-.135) if seated else (s*1.215,-.089,.097)
            cuff(a,b,.122,MARINE)
            cuff(b,q,.096,TEAL)
            joint(b,.081,brass,.056)
            joint(q,.059,ivory,.05)
            for j in range(9):
                t=j/8
                root=V(a).lerp(V(b),2*t) if t<.5 else V(b).lerp(V(q),2*t-1)
                if seated:
                    tip=(s*(.329+.096*t),-.056+.151*t,.763-.161*t)
                else:
                    tip=(s*(.413+1.166*t),.712+.176*t,-.336+.49*t-.287*sin(t*pi))
                if not seated:
                    a1=root.lerp(V(tip),.179)+V((0,0,.023))
                    b1=root.lerp(V(tip),.91)+V((0,0,.023))
                    rod(a1,b1,.016,GOLD if j in (3,4) else steel,10)
                pinion(root,tip,.11 if seated else .157, (MARINE,TEAL,TEAL,MARINE,GOLD,ivory,TEAL,MARINE,TEAL)[j])
                pinion(root+V((0,-.042,.027)),V(root).lerp(V(tip),.431)+V((0,-.071,.047)),
                       .096 if seated else .135,ivory if j in (0,3,4) else MARINE)
            if not seated:
                for j in range(4):
                    pinion(V(q)+V((-.082*s*j,.041*j,0)),(s*(1.65-.07*j),.067+.103*j,.177-.088*j),
                           .086,ivory if j==0 else GOLD if j==1 else MARINE)
                    pinion((s*.082,.097,-.074),(s*(.198+j*.085),.985-j*.119,-.398-j*.063),.116,TEAL)



def feeler(path,w,grip):
    n=len(path)-1
    for i in range(n):
        a,b=V(path[i]),V(path[i+1])
        r=w*(1-.659*i/n)
        beam(a,b,r,PLUM,r*.96,r*.29)
        shell(a,(r*1.081,r*1.084,r*1.091),RUBY)
        beam(a.lerp(b,.038),a.lerp(b,.685),r*1.082,ROSE if i%3==0 else RUBY,r*1.069,r*.149)
        if i%2==1:
            p=a.lerp(b,.38)
            beam(a.lerp(b,.709),a.lerp(b,.839),r*1.091,brass if i in (1,3) else PALE,r*1.081,r*.136)
            with at(p):
                rod((0,0,0),(0,-.55*r,-.121*r),r*.311,brass if grip else PALE,16)
                rod((0,-.555*r,-.121*r),(0,-.59*r,-.121*r),r*.18,black,16)
        if i+1==n:
            shell(b,(r,r,r),GLOW)


def brine(seated):
    # Gripping arms handle fine controls. Four propulsion arms curl under the mantle.
    with at((0,-.101,.948) if seated else (0,0,.896)):
        pack((0,.56,.141),siphon,0 if seated else -.21)
        shell((0,0,-.132),(.584,.526,.569),PLUM)
        # Folded mantle plates. Each step tips back toward the dorsal ridge.
        for j in range(6):
            w=.698-.012*j*j
            shell((0,.021*j,.026+j*.117),(w,.689-.041*j,.262-j*.016),
                  (RUBY,ROSE,RUBY,PLUM,MARINE,PLUM)[j])
            for s in SIDES:
                box((s*w*.26,-.348+.042*j,.045+j*.114),(.043,.106,.106),
                    brass if j==5 else PLUM,.013,(.28,0,0))
                box((s*w*.26,-.405+.042*j,.064+j*.114),(.024,.026,.021),GLOW,.005)
        for j in range(4):
            with at((0,.052+j*.062,.683),(.225,0,0)):
                box((0,0,0),(.271,.066,.058),brass if j in (0,3) else MARINE,.013)
                box((0,0,.034),(.106,.026,.033),GLOW if j==0 else TEAL,.003)
        for s in SIDES:
            for j in range(3):
                with at((s*(.125+.073*j),-.173,.49-j*.059),(-.159,.538*s,s*.23)):
                    box((0,0,0),(.064,.134,.439-j*.053),ROSE,.011)
                    box((0,-.031,.126),(.064,.07,.123),PLUM,.008)
                    box((0,-.023,.194),(.071,.123,.041),GOLD,.008)
        for s in SIDES:
            # Two lateral swimming fins and rows of exposed filtering slits.
            for j in range(5):
                x=.291-.006*j
                a=(s*x,.089,.134+.056*j)
                b=(s*(x+(.09 if seated else .383)+.042*cos(j*.728)),
                   .212+.056*j,.175*(j-.494))
                pinion(a,b,.084,ROSE if j%2 else RUBY)
                box((s*(x-.037),-.186+.023*j,.226+.061*j),(.026,.242-.015*j,.024),
                    PALE if j%2 else PLUM,.006,(.28,.1,.69*s))
            # Two copper rimmed variable apertures.
            with at((s*.243,-.28,.015),(-.11,-.154*s,.295*s+(.678 if seated else 0))):
                shell((0,0,0),(.32,.303,.322),MARINE)
                focus((0,-.127,0),.131)
                shell((0,-.119,.138),(.314,.169,.092),PLUM)
                for k in range(3):
                    box((-.074+k*.076,-.193,.173),(.039,.071,.025),brass,.005)
                ring((0,-.147,0),(0,1,0),.146,.014,brass,24)
                for j in range(5):
                    a=pi*(j+2)/4
                    rod((.139*cos(a),-.144,.139*sin(a)),(.139*cos(a),-.171,.139*sin(a)),.012,nick,6)
            for j in range(3):
                pinion((s*.281,-.127,.038-.049*j),
                       (s*(.471+.044*j),-.105,.02-.114*j),.063,TEAL)
            if seated:
                feeler([(s*.185,-.06,-.175),(s*.351,-.092,-.224),(s*.407,-.197,-.241),
                        (s*.394,-.339,-.124),(s*.265,-.408,-.098),(s*.205,-.432,-.044),
                        (s*.195,-.393,-.02),(s*.237,-.349,-.082)],.142,True)
                for j in range(2):
                    points=[(s*(.093+j*.088),-.026,-.254)]
                    for k in range(13):
                        a=-pi*.5+k*.536
                        r=.235-k*.013
                        points.append((s*(.104+j*.122),-.254+r*sin(a)-j*.036,-.375+r*cos(a)))
                    feeler(points,.132,False)
            else:
                for j in range(3):
                    pts=[(s*(.12+j*.061),-.106+j*.097,-.195)]
                    if j==0:
                        pts.extend([(s*.287,-.301,-.297),(s*.421,-.473,-.403),(s*.612,-.534,-.381)])
                        for k in range(11):
                            a=-pi*.58+k*.537
                            r=.227-k*.014
                            pts.append((s*(.786+r*sin(a)),-.56+.099*cos(a),.098*s-.199+r*cos(a)))
                    else:
                        for k in range(12):
                            t=k/11
                            a=1.5*pi*t
                            x=.189+(j-1)*.185+.26*t+.082*sin(a+.138*s)
                            y=(j-1)*.796*t-.44*t+.1*s
                            z=-.214-.615*sin(t*pi*.644)+.111*(j-1)
                            pts.append((s*x,y,z))
                        for k in range(4):
                            x,y,z=pts[-1]
                            pts.append((x+s*.045,y+.063,.01+z+.021*k))
                    feeler(pts,.158 if j==0 else .176,False)
        for s in SIDES:
            hose([(s*.111,-.343,-.196),(s*.166,-.412,-.268),(s*.252,-.35,-.281),
                  (s*.292,-.211,-.195)],.032,black)
            for j in range(3):
                box((s*(.173+.024*j),-.407+.015*j,-.267-.006*j),(.014,.075,.07),nick,.006)
            for j in range(3):
                box((s*.058,-.357,.021+j*.044),(.024,.03,.029),brass,.004)
        shell((0,-.282,-.182),(.273,.203,.164),ivory)
        shell((0,-.354,-.166),(.221,.123,.094),black)
        for j in range(-2,3):
            box((j*.036,-.417,-.167),(.017,.032,.062),brass,.005)



def shroud(pos,w,skin,light_color,cut,rot=(0,0,0)):
    # Radial vanes are fixed to the inlet, leaving the rotor visible behind them.
    with at(pos,rot,w):
        for y,depth,r,col in ((-.135,.19,.115,steel),(-.12,.081,.124,skin),(-.025,.092,.13,skin),
                              (.057,.034,.113,brass),(.091,.012,.101,black)):
            rod((0,y,0),(0,y+depth,0),r,col,24)
        ring((0,.111,0),(0,1,0),.085,.011,light_color,28)
        for j in range(cut):
            with at(rot=(0,j*2*pi/cut,0)):
                box((0,.117,.044),(.028,.029,.067),nick,.005,(0,.321,0))
                box((0,-.079,.124),(.023,.061,.028),iron,.004)
        rod((0,.107,0),(0,.148,0),.035,skin,16)
        rod((0,.149,0),(0,.151,0),.018,light_color,12)


def kicker(s):
    # Offset thrust rails sit beside the rear legs.
    with at((s*.522,0,0)):
        shell((s*.067,.079,-.081),(.202,.414,.29),iron)
        for j in (-1,1):
            shroud((s*.115,.219,j*.105-.044),.786,paint,'+ffb341',8,(-.121,0,0))
        box((s*.132,.052,.129),(.159,.369,.065),paint,.016)
        for j in range(4):
            box((s*.144,-.072+j*.057,.168),(.105,.033,.031),ivory if j==1 else brass,.004)
        for j in (-1,0,1):
            box((s*.193,.012,-.063+j*.066),(.091,.257,.038),RED if j else GOLD,.007)
        box((s*.163,-.078,-.231),(.091,.071,.109),steel,.015)


def duct(s):
    # Ducted impellers are hinged around the wing's root.
    with at((s*.514,0,0)):
        box((s*.059,.001,0),(.129,.217,.281),black,.012)
        shroud((s*.122,.034,.021),1.33,MARINE,'+ffb133',12,(0,0,-s*1.33))
        for j in (-1,1):
            box((s*.139,.027,j*.182),(.227,.307,.052),TEAL,.011)
            box((s*.167,.113,j*.207),(.136,.039,.017),GOLD,.005)
            beam((s*.143,.141,j*.186),(s*.142,.349,j*.266),.074,ivory,.043,.009)
            box((s*.145,.333,j*.261),(.083,.073,.067),GOLD,.009)


def siphon(s):
    # Copper plumbing and flared impellers work as water scoops.
    with at((s*.518,0,0)):
        hose([(s*.003,-.082,.117),(s*.119,-.082,.097),
              (s*.168,-.055,-.058),(s*.165,.133,-.123)],.071,brass,16)
        hose([(s*.042,.034,.079),(s*.124,.107,.132),(s*.196,.247,.088),
              (s*.202,.268,-.051)],.029,TEAL,14)
        shroud((s*.163,.181,-.124),1.176,TEAL,GLOW,7,(-.233,0,0))
        for j in range(4):
            x=s*(.212+.033*sin(j*.97))
            box((x,.045+j*.059,-.169),(.108,.042,.203),MARINE,.012,(.12,.18*s,0))
        ring((s*.163,.267,-.139),(0,1,-.22),.149,.013,brass)


def build(variant=0):
    if variant not in (0,1,2):
        raise ValueError("Pick a pilot variant from 0 through 2")
    i = variant
    with scenery():
        stage(i)
    actor = (jackal,kestrel,brine)[i]
    with at((-.547 if i==1 else -.65,-.18,0),
            (.103,-.414,-.222) if i==1 else (0,0,-.23 if i==2 else -.88)):
        actor(False)
    with scenery(), at((1.531 if i==1 else 1.181,.241,0),(0,0,-2.289 if i==0 else -2.092)):
        controls()
        actor(True)
    VIEWS[:] = [((0,-6.6,2.3),(0,0,1.076 if i==1 else .942),44 if i==1 else 51)]
