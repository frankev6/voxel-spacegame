"""Pressure workwear, shared two-bay pack and four independent hardpoints."""
from __main__ import *

ivory,red,webbing,coat='c5b799','95250d','332925','414742'


def buckle(a,b,w=.048):
    beam(a,b,w,webbing,.023,.004)
    beam(V(a).lerp(V(b),.39),V(a).lerp(V(b),.49),w+.008,nick,.029,.004)


def port(p,axis,r):
    v=V(axis)
    for lo,hi,rad,c in [(0,.016,1,steel),(.016,.02,.77,soot),(.02,.021,.45,beacon)]:
        rod(V(p)+v*lo,V(p)+v*hi,r*rad,c,24)


def suit(kind='diver',burn=False,mask=0,emit=None,*,seated=False,side_step=None,plume=None):
    # Optional review poses use the same suit pieces as the original bake.
    phase = 3*pi*side_step if side_step is not None else 0
    big=kind=='caisson'
    scout=kind=='rook'
    m=1.22 if big else .85 if scout else 1
    jacket=trim if big else coat if scout else paint
    plate=brass if big else steel if scout else ivory
    for s in [-1,1]:
        hip=(s*.119*m,0,.893)
        knee=(s*.141*m,-.105+s*.118,.546)
        foot=(s*.173*m,s*.155,.153)
        if burn:
            knee=(s*.19,-.093+s*.257,.578)
            foot=(s*.263,.285+s*.185,.351)
        if seated:
            knee=(s*.151,-.356,.964)
            foot=(s*.161,-.544,.80)
        if side_step is not None:
            lift=max(0,s*sin(phase))
            foot=(s*(.191+.108*cos(phase)),s*.065,.153+.102*lift)
            knee=(s*(.166+.063*cos(phase)),-.103-.102*lift,.524+.042*lift)
        for a,b,w,c in [(hip,knee,.208,cloth),(knee,foot,.178,webbing)]:
            beam(a,b,w*m,c,w,.037)
            for f in [.12,.74,.82]:
                beam(V(a).lerp(V(b),f),V(a).lerp(V(b),f+.069),w*m+.012,
                     jacket if f>.8 else rubber,w+.011,.014)
            if emit: emit(('thigh' if a==hip else 'shin') + str(s))
        with at(foot,(.5 if burn else 0,0,s*.19)):
            box((0,-.033,-.043),(.213*m,.346,.149),webbing,.037)
            box((0,-.059,-.104),(.227*m,.374,.065),rubber,.017)
            for j in range(7):
                box((0,-.218+j*.053,-.135),(.224*m,.037,.035),tyre,.004)
            box((0,-.178,-.016),(.22*m,.119,.12),steel,.02)
            box((0,-.05,.077),(.192*m,.222,.171),hide,.024)
            for j in range(4):
                box((0,-.157,.028+j*.034),(.148,.019,.016),webbing,.003)
            box((0,-.033,.143),(.204*m,.24,.042),plate,.01)
        if emit: emit('boot'+str(s))
        with at(knee):
            box((0,-.04,0),(.207*m,.206,.214),rubber,.04)
            box((0,-.134,0),(.181*m,.066,.176),plate,.029)
            box((0,-.167,0),(.138*m,.013,.063),trim,.005)
            for j in [-1,1]:
                rod((j*.063*m,-.165,.052),(j*.063*m,-.177,.052),.01,steel,6)
        box((s*.217*m,.019,.787),(.088,.215,.205),hide,.019)
        box((s*.226*m,.018,.84),(.094,.226,.071),cloth,.009)
        if emit: emit('knee'+str(s))
    box((0,0,.929),(.444*m,.308,.229),cloth,.043)
    if emit: emit('pelvis')
    box((0,0,1.209),(.455*m,.359,.398),jacket,.054)
    box((0,0,1.017),(.476*m,.364,.099),webbing,.015)
    for i in range(-2,3):
        box((i*.092*m,-.193,1.003),(.085*m,.072,.093),brass if i==0 else hide,.009)
        box((i*.092*m,-.232,1.023),(.074*m,.015,.028),steel,.004)
    box((0,-.16,1.248),(.386*m,.093,.263),plate,.032)
    box((0,-.21,1.243),(.219,.039,.144),iron,.009)
    for j in range(4):
        box((-.065+j*.044,-.234,1.263),(.031,.009,.052),beacon if j<2 else steel,.004)
    bolts((-.084,-.232,1.201),(.084,-.232,1.201),4,.01,nick,(0,-1,0))
    if emit: emit('chest')
    for s in [-1,1]:
        buckle((s*.158*m,-.212,1.078),(s*.174*m,-.199,1.426))
        if emit: emit('strap'+str(s))
        shoulder=(s*.298*m,0,1.342)
        elbow=(s*.351*m,.02,1.053)
        hand=(s*.405*m,-.137,.854)
        if burn:
            elbow=(s*.51,-.15,1.224)
            hand=(s*.506,-.439,1.273)
        if seated:
            elbow=(s*.342,-.229,1.088)
            hand=(s*.267,-.488,1.183)
        if side_step is not None:
            elbow=(s*.357,-.03+.066*s*cos(phase),1.092)
            hand=(s*.433,-.204+s*.124*cos(phase),.898)
        if scout and s>0:
            elbow=(.338,-.132,1.086)
            hand=(.185,-.295,1.307)
        beam(shoulder,elbow,.166*m,jacket,.193,.032)
        if emit: emit('arm'+str(s))
        beam(elbow,hand,.153*m,cloth,.169,.031)
        for j in range(5):
            a=.34+.089*j
            beam(V(elbow).lerp(V(hand),a),V(elbow).lerp(V(hand),a+.059),.17*m,
                 plate if j in (0,4) else hide,.187,.009)
        if emit: emit('sleeve'+str(s))
        with at(shoulder,(0,s*.17,0)):
            box((0,0,0),(.207*m,.305,.203*m),plate if not scout else coat,.046)
            box((s*(.097*m),0,0),(.042,.223,.12),trim,.013)
            for j in range(3):
                box((s*(.097*m+.02),-.044+j*.047,.006),(.009,.02,.075),accent,0,(.21,0,0))
        if emit: emit('cap'+str(s))
        with at(hand,(-.23,0,s*.13)):
            box((0,0,-.022),(.111*m,.135,.141),webbing,.023)
            for j in range(4):
                box((0,-.055+j*.036,-.092),(.114*m,.032,.084),rubber,.009)
            box((-s*.051,-.061,-.039),(.054,.069,.109),hide,.014)
        if emit: emit('glove'+str(s))
        if big:
            hose([(s*.233,.325,1.27),(s*.365,.206,1.233),(s*.391,-.043,1.02),
                  (s*.284,-.243,1.009),(s*.124,-.256,1.18)],.032,iron)
    box((0,0,1.415),(.482*m,.409,.107),red if kind=='diver' else iron,.027)
    if emit: emit('collar')
    if big:
        rod((0,-.017,1.425),(0,-.017,1.772),.239,brass,40,.212)
        rod((0,-.017,1.77),(0,-.017,1.862),.213,trim,40,.15)
        for z,r in [(1.435,.244),(1.459,.232),(1.756,.221),(1.84,.175)]:
            ring((0,-.017,z),up,r,.014,nick)
        rod((0,-.165,1.62),(0,-.269,1.62),.172,steel,48)
        rod((0,-.269,1.62),(0,-.275,1.62),.15,glass,48)
        ring((0,-.278,1.62),(0,1,0),.156,.017,brass)
        for j in [-1,0,1]:
            rod((j*.065,-.289,1.493),(j*.065,-.289,1.748),.009,iron)
            box((j*.069,-.278,1.651),(.044,.007,.017),dial)
        for s in [-1,1]:
            port((s*.223,-.037,1.625),(s,0,0),.067)
            box((s*.281,.22,1.54),(.119,.139,.427),brass,.033)
    elif scout:
        # Split wind coat and a deep cowl over a three-lens surveying mask.
        for j in range(-4,5):
            a=.53*j
            beam((.184*sin(a),.156*cos(a),1.226),
                 (.369*sin(a),.332*cos(a)+.099,.419+abs(j)*.072),
                 .183,coat if j%2 else '383d38',.098,.013)
        for j in range(7):
            box((0,-.01-j*.026,1.631-j*.005),(.475-j*.016,.197,.477-j*.013),
                coat if j%2 else cloth,.072,(-.16,0,0))
        box((0,-.262,1.624),(.305,.06,.306),soot,.042)
        for j in [-1,0,1]:
            port((j*.091,-.302,1.641+(j==0)*.047),(0,-1,0),.059 if j==0 else .037)
        for j in range(5):
            box((0,-.301,1.573-j*.018),(.113-j*.012,.037,.011),steel,.003)
        for j in range(3):
            box((0,-.081,1.42+j*.045),(.573-j*.041,.523,.103),coat,.042,(0,.21-j*.179,0))
        for s in [-1,1]:
            rod((s*.279,.216,1.296),(s*.35,.251,1.869+.167*s),.012,steel)
    else:
        with at((0,-.046,1.656),(-.43 if side_step is not None else 0,0,-.08)):
            box((0,0,0),(.415,.425,.397),ivory,.075)
            box((0,-.131,.013),(.432,.208,.24),iron,.061)
            box((0,-.196,.012),(.389,.116,.184),glass,.044)
            box((0,-.17,.141),(.433,.205,.04),ivory,.014)
            box((0,-.254,.045),(.276,.008,.016),beacon,.003)
            for s in [-1,1]:
                port((s*.209,.015,0),(s,0,0),.099)
                rod((s*.126,-.168,-.118),(s*.126,-.235,-.118),.051,steel,24)
                port((s*.126,-.236,-.118),(0,-1,0),.043)
                box((s*.119,-.013,.197),(.029,.248,.007),red,.003)
                for j in range(3):
                    box((s*.182,-.251,.01-j*.019),(.028,.009,.011),dial)
            for j in range(5):
                box((-.054+j*.027,-.219,-.145),(.016,.029,.069),iron,.004)
        if emit: emit('helmet')
        for j in range(2):
            a=(-.16,0,1.45)
            for i in range(10):
                if seated:
                    b=(-.31-i*.038,.071+i*.049,1.492+sin(i*.76+j)*.024-i*.004)
                else:
                    b=(-.334-i*.063,.113+i*.106,1.524+sin(i*1.03+j)*.027-i*(.017 if burn else .046+j*.026))
                beam(a,b,.117 if j==0 else .065,red,.018,.004)
                a=b
    if emit: emit('scarf')
    with at((0,.334,1.222)):
        pack(mask,burn and plume is None)
        if burn and plume is not None:
            for x in (-.25,.25):
                plume(x)
    if emit: emit("pack")


def pack(mask,burn=False):
    box((0,0,0),(.99,.361,.467),iron,.032)
    for j in range(2):
        s=1 if j==0 else -1
        x=s*.25
        box((x,0,0),(.476,.388,.45),paint,.02)
        for rear in [0,1]:
            bit=j+2*rear
            with at((x,.189*rear,.222*(1-rear)),(-pi/2*rear,0,0)):
                box((0,0,0),(.428,.326,.041),steel,.009)
                box((0,0,.021),(.334,.261,.03),iron,.009)
                for sign in [-1,1]:
                    box((sign*.185,0,.04),(.03,.222,.049),accent,.006)
                for a in range(4):
                    box((-.104+.048*a,0,.04),(.023,.117,.009),beacon if a<=bit else trim)
                if mask&(1<<bit):
                    if bit==0:
                        with at((0,0,.303),(pi/2,0,0),.76):
                            jet()
                    elif bit==1:
                        box((0,0,.14),(.316,.252,.174),steel,.025)
                        for t in [-1,1]:
                            rod((t*.073,0,.198),(t*.091,0,.503),.014,nick)
                            port((t*.091,0,.503),up,.035)
                    elif bit==2:
                        box((0,0,.26),(.438,.395,.401),trim,.021)
                        for t in [-1,1]:
                            box((t*.132,0,.271),(.049,.413,.411),brass,.005)
                        box((0,0,.465),(.18,.137,.027),paint,.01)
                    else:
                        rod((0,0,.035),(0,0,.329),.159,iron,32)
                        for z in range(7):
                            ring((0,0,.089+z*.042),up,.157,.018,brass)
                        ring((0,0,.33),up,.126,.012,dial)
        with at((x,0,-.2),(-pi/2,0,0),.544):
            jet()
        if burn:
            rod((x,0,-.393),(x,0,-1.063),.074,beacon,16,.005)
            for j in range(23):
                box((x+rand(-.11,.11),rand(-.08,.08),rand(-1.56,-.43)),(.013,.015,rand(.018,.154)),spark)
    for s in [-1,1]:
        rod((s*.48,0,-.16),(s*.48,0,.169),.045,steel,16)


def shot(name):
    if name.startswith('pack'):
        setup((.86,3.4,3.21),(0,.399,1.365),ortho=2.083,size=.48)
        suit('diver',False,int(name[4:]))
        render.scene.cycles.samples=4 if draft else 9
        finish(900,712)
    else:
        setup((2.62,-6.87,2.223),(0,.014,1.016),ortho=2.538,size=.62)
        with at(rot=(0,0,.127)):
            suit(name)
        finish(1000,1270)
