"""Shared workshop inventory, three specialist examples and individual component plates."""
from __main__ import *
import fleet
from kits import assembly, lampbar, block, casing
from salvage import pad

frost='+66ddfa'
violet='+b988ff'
inkblue='344858'
ochre='bc6a28'


def traction(s=1,narrow=False):
    r=.5 if narrow else .875
    t=.187 if narrow else .357
    def disc(x,y,d,c,n=48):
        rod((s*x,0,0),(s*y,0,0),r*d,c,n)
    disc(-t*.77,t*.77,.93,tyre)
    disc(-t*.91,t*.91,.876,rubber)
    disc(-t,t,.698,tyre)
    for i in range(42 if narrow else 22):
        with at(rot=(i*2*pi/(42 if narrow else 22),0,0)):
            if narrow:
                box((0,0,r*.955),(t*1.59,.046,.043),rubber,.006,(0,0,.23))
                box((s*t*.87,0,r*.81),(.029,.031,.107),tyre,.004,(.35,0,0))
            else:
                for side in [-1,1]:
                    box((side*t*.468,.07,r*.932),(t,.145,.119),rubber,.016,(.27,0,.29*side))
                    box((side*t*.889,.121,r*.834),(.111,.183,.184),tyre,.012,(.36,0,0))
                    box((side*t*.875,.136,r*.859),(.07,.047,.119),rubber,.009,(.241,0,0))
                    box((side*t*.69,-.033,r*.922),(.152,.033,.061),tyre,.006,(0,0,.29*side))
    disc(t*.94,t+.012,.58,iron)
    disc(t+.012,t+.015,.516,soot)
    for rad,c,w in [(.681,tyre,.016),(.564,steel,.023),(.525,paint,.016),(.272,brass,.017)]:
        ring((s*(t+.014),0,0),(1,0,0),r*rad,w,c,48)
    for i in range(12):
        with at(rot=(i*pi/6,0,0)):
            box((s*(t+.022),0,r*.382),(.039,r*.117,r*.279),nick if narrow else trim,.009,(.218,0,0))
            rod((s*(t+.016),0,.567*r),(s*(t+.043),0,.567*r),.018 if not narrow else .011,nick,6)
            if i%3==0:
                box((s*(t+.036),0,.434*r),(.018,.043,.095),accent,.005,(.218,0,0))
    disc(t+.013,t+.042,.244,steel,12)
    disc(t+.042,t+.046,.162,paint,12)
    disc(t+.046,t+.051,.092,iron,8)


def jump_jet(on=False):
    for a,b,ra,rb,c in [(-.46,-.127,.353,.216,iron),(-.122,.173,.218,.276,steel),
                         (.173,.366,.286,.294,trim),(.358,.418,.311,.292,iron)]:
        rod((0,0,a),(0,0,b),ra,c,48,rb)
    for z,r,c in [(-.438,.354,steel),(-.376,.326,brass),(-.13,.221,nick),(.213,.297,trim),
                  (.373,.296,accent),(.422,.25,beacon),(.08,.266,brass)]:
        ring((0,0,z),up,r,.018,c)
    for j in range(16):
        with at(rot=(0,0,j*pi/8)):
            box((0,.275,.147),(.073,.085,.379),paint if j%4 else accent,.011,(-.059,0,0))
            box((0,.293,-.278),(.038,.049,.329),steel,.007,(.381,0,0))
            box((0,.161,.408),(.043,.194,.046),nick,.004,(0,0,.281))
            rod((0,.269,.408),(0,.269,.444),.014,brass,8)
    rod((0,0,.413),(0,0,.474),.113,trim,24,.051)
    rod((0,0,-.466),(0,0,-.463),.287,soot,40)
    ring((0,0,-.477),up,.215,.026,frost)
    if on:
        for r,h,c in [(.226,.93,frost),(.117,1.278,light)]:
            rod((0,0,-.457),(0,0,-.457-h),r,c,24,.014)
        for j in range(121):
            box((rand(-.172,.172),rand(-.167,.167),rand(-2.381,-.63)),
                (.014,.014,rand(.02,.123)),pick([frost,light,spark]))


def sprint():
    box((0,-.291,0),(.451,.377,.374),trim,.035)
    for s in [-1,1]:
        with at((s*.113,.055,0)):
            rod((0,-.492,0),(0,.382,0),.104,iron,24)
            for j in range(8):
                y=-.113+j*.062
                ring((0,y,0),(0,1,0),.109,.013,brass if j in (2,4,6) else steel,20)
            rod((0,.358,0),(0,.481,0),.124,trim,24,.11)
            ring((0,.484,0),(0,1,0),.084,.016,dial)
            rod((0,.482,0),(0,.493,0),.04,beacon,20)
        box((s*.136,-.083,.117),(.132,.607,.097),paint,.019)
        hose([(s*.154,-.387,.189),(s*.141,-.24,.211),(s*.159,.157,.154)],.016,brass)
    for y in [-.302,-.167,.14,.342]:
        box((0,y,-.121),(.472,.061,.086),steel,.006)


def swivel(echo=False):
    # Build a single preview mesh from the two pieces animated in the player.
    swivel_base(echo)
    swivel_head(echo)


def swivel_base(echo):
    c=violet if echo else frost
    for z,r,tint in [(-.455,.45,trim),(-.384,.398,iron),(-.313,.368,brass),(-.258,.331,steel)]:
        rod((0,0,z),(0,0,z+.079),r,tint,40)
    for j in range(16):
        with at(rot=(0,0,j*pi/8)):
            box((0,.41,-.347),(.083,.084,.093),nick if j%4 else c,.012)


def swivel_head(echo):
    c=violet if echo else frost
    box((0,.107,-.069),(.627,.541,.249),iron,.048)
    for s in [-1,1]:
        box((s*.324,.038,.018),(.177,.657,.393),paint,.024)
        for j in range(5):
            box((s*.409,-.14+j*.095,.038),(.029,.04,.177),trim,.007,(-.29,0,0))
        port=(s*.312,-.21,.068)
        rod(port,(s*.312,-.369,.068),.086,trim,24)
        ring((s*.312,-.363,.068),(0,1,0),.061,.01,accent)
    if echo:
        for i in range(3):
            with at((0,-.16,.107),(.35,i*pi/3,0)):
                ring((0,0,0),(1,0,0),.278,.018,c,28)
        box((0,-.164,.128),(.214,.214,.214),c,.009,(.45,.72,.23))
    else:
        ring((0,-.052,.139),(0,1,.16),.304,.049,steel)
        ring((0,-.052,.139),(0,1,.16),.235,.013,c)
        for j in range(6):
            with at((0,-.052,.139),(0,j*pi/3,0)):
                box((0,0,.268),(.095,.172,.113),trim,.011)
                box((0,-.081,.268),(.066,.022,.034),beacon)
        for j in range(3):
            box((0,-.078-j*.078,.127),(.173,.047,.17),frost,.009,(0,.765,0))
    for s in [-1,1]:
        cable((s*.229,.278,.169),(s*.429,.262,-.2),.112,.022,brass)


def fork():
    box((0,.136,0),(.458,.431,.348),iron,.036)
    box((0,.19,.147),(.414,.217,.111),paint,.013)
    for s in [-1,1]:
        box((s*.18,-.123,0),(.121,.491,.296),trim,.021,(0,0,s*.09))
        box((s*.12,-.171,.087),(.037,.368,.053),violet,.006)
        for j in range(4):
            box((s*.18,-.266+j*.097,.139),(.142,.053,.052),brass,.009,(0,.29*s,0))
    box((0,-.131,.004),(.112,.113,.111),violet,.009,(.117,.772,0))


def case():
    casing(.951,.96,.697,trim,.038,.085)
    for s in [-1,1]:
        for j in range(6):
            box((s*.479,-.357+j*.146,-.013),(.033,.051,.559),steel,.009)
        box((0,s*.477,.006),(.597,.033,.286),paint,.008)
        box((0,s*.495,.016),(.24,.018,.063),accent,.004)
        box((0,s*.348,0),(.99,.094,.747),iron,.012)
        box((0,s*.348,.367),(.164,.143,.047),brass,.011)
        bolts((s*.37,-.32,.351),(s*.37,.32,.351),5,.013,steel)
    box((0,0,.353),(.617,.444,.027),steel,.011)
    box((0,0,.372),(.489,.157,.021),iron,.01)


def saddle():
    box((0,0,-.09),(.367,.719,.207),iron,.039)
    for j in range(7):
        box((0,-.249+.076*j,.043),(.391,.077,.189),hide,.018)
    box((0,.251,.095),(.442,.176,.296),rubber,.042,(-.23,0,0))


def component(i,s=1,on=False):
    if i==15 or i==16:
        traction(s,i==16)
    elif i==17:
        jump_jet(on)
    elif i==18:
        sprint()
    elif i==19:
        swivel()
    elif i==20:
        with at(scale=.734):
            swivel(True)
    elif i==21:
        fork()
    elif i==22:
        case()
    elif i==23:
        saddle()
    elif i==24:
        with at((0,0,-.073)):
            pad()
    else:
        raise ValueError(i)


def rig(key,far=False,active=False):
    p=dict(fleet.templates())[key]
    assembly(0,[entry for entry in p if entry[0]<15],far)
    for i,x,y,z,w,d,h,q,c in p:
        if i<15:
            continue
        with at(((x+w*.5)*.25,(y+d*.5)*.25,(z+h*.5)*.25),(0,0,q*pi/2)):
            component(i,-1 if x<-1 else 1,active)
    if key=='ballast':
        for s in [-1,1]:
            for y in [-2.125,-.125,1.875]:
                rod((s*.786,y,.884),(s*1.361,y,.888),.154,iron,20)
                spring((s*1.034,y+.27,.896),(s*.97,y-.32,1.749),.097)
            box((s*.477,-2.476,2.076),(.856,.087,.921),glass,.018,(-.272,0,0))
            for j in range(3):
                box((s*.479,-2.585+j*.041,1.863+j*.164),(.851,.091,.055),steel,.009)
            box((s*.953,-1.734,2.052),(.094,.744,.734),glass,.015)
            beam((s*.888,-2.639,1.563),(s*.901,-2.28,2.654),.107,iron,.113,.013)
            box((s*.471,-2.289,2.639),(.915,.247,.166),paint,.019)
            box((s*.731,-3.233,1.671),(.478,.413,.281),trim,.021)
            with at((s*.731,-3.421,1.691)):
                lampbar()
            with at((s*1.324,-3.051,1.841)):
                lampbar()
            for j in range(2):
                y=-.776+j*.297
                rod((s*1.047,y,1.812),(s*1.047,y,2.979),.102,steel,24)
                for k in range(4):
                    ring((s*1.047,y,2.596+k*.101),up,.104,.017,brass,24)
                rod((s*1.047,y,2.975),(s*1.047,y,2.989),.077,soot,20)
            cable((s*1.487,-1.089,2),(s*1.437,.914,2),.321,.029,iron)
            for j in range(4):
                rod((s*.96,-2.149,1.133+j*.176),(s*1.031,-1.361,1.133+j*.176),.048,steel,12)
            ring((s*.61,-3.767,1.038),(1,0,0),.104,.03,brass)
        for j in range(9):
            box(((j-4)*.102,-3.254,1.429),(.052,.113,.313),iron,.008,(0,.13,0))
    elif key=='kite':
        for s in [-1,1]:
            for y in [-1.5,1.5]:
                rod((s*.37,y,.75),(s*.86,y,.75),.104,iron,20)
                spring((s*.736,y,.777),(s*.48,y+.4,1.298),.055)
            hose([(s*.41,-1.249,1.1),(s*.421,-.433,2.226),(s*.417,.137,2.239),
                  (s*.461,.688,1.197)],.045,paint,16)
            hose([(s*.402,-1.017,1.329),(s*.93,-.69,1.772),(s*1.378,-.158,1.285)],.046,brass)
            for y in [-.41,.18]:
                beam((s*.681,y,1.463),(s*1.415,y,1.123),.104,iron,.132,.011)
            with at((s*1.293,-.126,1.623),(.19,-s*.31,pi/2)):
                block(1,2,paint)
            with at((s*.224,-2.264,.898),scale=.797):
                lampbar()
            cable((s*.47,1.262,1.426),(s*1.414,.174,1.339),-.254,.032,brass)
            box((s*.727,1.492,1.526),(.451,.966,.138),paint,.021,(-.11,0,0))
        box((0,-.866,1.651),(.829,.065,1.275),glass,.016,(-.628,0,0))
        box((0,-.593,2.243),(.916,.215,.123),accent,.011)
    else:
        for s in [-1,1]:
            spring((s*.249,-2,.5),(s*.24,-1.217,1.378),.053)
            beam((s*.236,-.55,.457),(s*.524,1.224,.48),.068,steel,.116,.013)
            rod((s*.424,1.273,.512),(s*.7,1.269,.508),.075,brass,16)
            cable((s*.235,-1.121,1.098),(s*.608,.425,.759),.337,.021,brass)
            rod((0,-.534,1.177),(s*.452,-.414,1.293),.035,steel,16)
            rod((s*.362,-.442,1.287),(s*.513,-.389,1.304),.043,tyre,16)
        with at((0,-1.646,1.185),scale=.847):
            lampbar()
        box((0,-.702,1.448),(.427,.073,.418),glass,.019,(-.417,0,0))


def shot(key):
    if key.startswith('part-'):
        t=int(key.split('-')[1])
        w,d,h=fleet.dims[t]
        setup((3.2,3.83 if t in (15,16,18) else -4.33,2.972),(0,0,h*.125),
              ortho=max(w,d,h)*.36,size=.538)
        with at((0,0,h*.125)):
            component(t)
        finish(1000,840)
    else:
        eye,aim,lens={'ballast':((8.677,-8.43,5.357),(0,-.333,1.614),46),
                      'kite':((5.66,-7.842,4.83),(0,-.164,1.133),53),
                      'splinter':((6.68,-4.83,3.318),(0,-.307,.783),56)}[key]
        setup(eye,aim,lens=lens,size=1.43 if key=='ballast' else 1.21)
        if key=='ballast':
            theme.update(coat='9f512a',mark='e6c891',trim='374648')
        elif key=='kite':
            theme.update(coat='d0a256',mark='a43c23',trim='28404a')
        else:
            theme.update(coat='841f15',mark='dba951',trim='334849')
        rig(key)
        finish(1632,1080)
