"""Level ten bike, salvaged lift deck and the Breakwater's eight-wheel overhaul."""
from __main__ import *
from kits import block, lampbar, keel, casing
from crew import suit
from reach import gorge, road, dust, ladder

def bike(late):
    a=1.26 if late else .962
    for s in [-1,1]:
        scale=(.95 if s>0 else .764) if late else .682
        with at((0,s*a,.746*scale),scale=scale):
            wheel()
            with at(rot=(0,0,pi)):
                rod((.201,0,0),(.239,0,0),.36,steel,40)
                rod((.233,0,0),(.291,0,0),.23,iron,24)
                ring((.268,0,0),(1,0,0),.322,.027,brass)
        for u in [-1,1]:
            x=u*.265
            if s<0:
                spring((x,-a,.746*scale),(x,-.577,1.477),.061)
                rod((x,-a,.746*scale),(x,-.856,.962),.069,steel)
                hose([(x,-.58,1.411),(x*1.36,-.73,1.35),(x*1.65,-.58,1.44)],.023,iron)
                rod((x*1.641,-.59,1.44),(x*2.06,-.561,1.421),.037,tyre,20)
                box((x*1.86,-.616,1.4),(.178,.042,.135),trim,.016)
            else:
                beam((x,a,.746*scale),(x,-.12,.447),.103,steel,.147,.013)
                beam((x,a,.746*scale),(x,.02,.91),.079,trim,.075,.009)
                spring((x,a,.746*scale),(x,.3,1.088),.064)
                box((x*1.13,-.076,.465),(.206,.132,.051),steel,.006)
            rod((x*.88,s*a,.746*scale),(x*1.318,s*a,.746*scale),.063,brass,12)
    for s in [-1,1]:
        beam((s*.129,-.578,1.3),(s*.126,-.206,.375),.098,paint,.087,.008)
        beam((s*.184,-.604,1.228),(s*.19,.522,1.049),.091,paint,.096,.009)
        rod((0,-.168,.72),(s*.26,-.168,.72),.239,iron,32)
        ring((s*.261,-.168,.72),(1,0,0),.199,.019,brass)
        for j in range(7):
            box((s*.26,-.168,.613+.029*j),(.056,.243,.015),steel,.003)
        for j in range(3):
            hose([(s*.234,-.341,.753-.071*j),(s*.293,-.431,.55-.054*j),
                  (s*.316,-.152,.507-.05*j),(s*.332,.436,.686-.06*j)],.026,brass,14)
        if late:
            with at((s*.387,.877,1.24),(.31,0,0)):
                jet()
            with at((s*.381,.184,.79),(.423,0,0),.688):
                jet()
            with at((s*.27,-.368,1.041),(-.24,0,.08*s),.708):
                block(0,3,paint)
            for j in range(3):
                with at((s*.32,.751+j*.243,1.52+j*.048),(.24,-s*.42,0),.68):
                    block(2,1,accent if j==1 else trim)
            cable((s*.372,-.23,.91),(s*.396,.913,1.143),.374,.021,iron)
            cable((s*.371,-.251,.864),(s*.391,.886,1.094),.389,.017,rust)
    with at((0,-.447,1.14),(.13,0,0),.825):
        block(2 if late else 0,3)
    box((0,.096,1.128),(.406,.582,.18),hide,.056)
    for j in range(6):
        box((0,-.109+.067*j,1.201),(.372,.023,.038),web,.008)
    with at((0,-.796,1.38),scale=.893):
        lampbar()
    if late:
        box((0,-.622,1.514),(.373,.08,.408),glass,.024,(-.613,0,0))
        with at((0,-1.18,1.188),(.27,0,0),.708):
            block(2,3,paint)
        with at((0,1.181,1.492),(.15,0,0)):
            block(0,2,trim)
        box((0,1.453,1.53),(.517,.069,.057),tail,.008)
    else:
        box((0,.708,1.169),(.364,.51,.136),paint,.026)
        box((0,.972,1.192),(.268,.04,.054),tail)
        with at((0,-1.082,1.087),(.12,0,0),.66):
            block(0,1,trim)


web='322c27'


def pad():
    rod((0,0,.07),(0,0,.181),.468,iron,48)
    for r,w,c,z in [(.538,.077,trim,.062),(.489,.044,brass,0),
                    (.43,.024,beacon,.17),(.274,.046,steel,.166),(.391,.021,dial,-.054)]:
        ring((0,0,z),up,r,w,c,48)
    for j in range(16):
        with at(rot=(0,0,j*pi/8)):
            box((0,.541,.13),(.181,.224,.189),paint if j%4 else accent,.016)
            box((0,.544,.22),(.068,.171,.039),steel,.005)
            rod((0,.537,.237),(0,.537,.258),.021,nick,6)
            box((0,.328,.182),(.041,.128,.054),brass,.003,(0,0,.256))
            box((0,.609,-.014),(.129,.07,.053),beacon)
    rod((0,0,.168),(0,0,.268),.187,iron,24,.137)
    ring((0,0,.24),up,.139,.013,beacon)


def skiff():
    for x in [-.5,.5]:
        for y in [-1,0,1]:
            with at((x,y,.847)):
                block(0,5,trim)
        with at((x,-1.861,.984),(.13,0,0)):
            block(0,3)
        with at((x,-2.35,1.147),scale=.923):
            lampbar()
        with at((x,1.24,1.336),scale=1.21):
            jet()
        with at((x,-.218,.961)):
            chair()
        s=1 if x>0 else -1
        for y in [-1.527,1.34]:
            beam((x,0,.823),(s*1.268,y,.783),.25,iron,.235,.021)
            with at((s*1.244,y,.722)):
                pad()
            cable((x,y*.653,1),(s*1.247,y,.958),-.213,.041,brass)
            area((s*1.236,y,.378),(s*1.216,y,0),25,.86,'65fff4')
        hose([(x*1.72,-1.431,1.06),(x*1.49,-.196,2.034),(x*1.46,.47,2.05),
             (x*1.736,1.333,1.07)],.052,steel)
        with at((x*2.01,.039,1.126),(.26,s*.487,pi)):
            block(0,3)
        for j in range(3):
            with at((x*1.633,1.12+.219*j,1.677+.122*j),(.39,s*.552,0)):
                block(2,1)
    for j in [-1,1]:
        box((j*.361,-.787,1.638),(.684,.057,1.327),glass,.016,(-.895,0,.069*j))
        with at((j*.411,.078,2.102)):
            block(0,2)
    for j in range(175):
        a=rand(0,2*pi)
        box((cos(a)*rand(1.158,2.09),sin(a)*rand(1.51,2.26),rand(.018,.402)),
            (.014,.014,rand(.019,.078)),pick([nick,steel,'stone',beacon]),0,(0,a,0))


def hauler():
    # The whole side stays low between the two bogies to leave a boarding pocket.
    box((0,0,2.968),(5.16,21.067,2.13),iron,.109)
    for x in range(-2,3):
        for y in range(-10,11):
            with at((x,y,4.12)):
                block(0,5,trim if x%2 else steel,True)
    for s in [-1,1]:
        for y in [-8.324,-3.719,3.713,8.324]:
            with at((s*3.089,y,2.014),scale=2.687):
                wheel(s,False)
            rod((0,y,2.014),(s*2.98,y,2.014),.439,steel,24)
            for dy in [-1.36,1.36]:
                spring((s*2.429,y,2.014),(s*2.86,y+dy,4.08),.231)
            for j in range(4):
                with at((s*3.038,y-1.5+j,4.289),scale=1.833):
                    block(0,1,trim if j!=1 else paint)
            box((s*3.916,y,4.422),(.05,3.53,.14),iron)
            for j in range(9):
                box((s*3.955,y-1.552+j*.39,4.422),(.046,.182,.113),accent,0,(.47,0,0))
        for x in [.63,1.741,2.824]:
            with at((s*x,-10.483,2.14),(.126,0,0),2.14):
                block(0,3,iron)
            with at((s*x,-11.312,3.168),scale=1.881):
                lampbar()
            beam((s*x,-11.739,1.31),(s*x,-10.403,4.51),.277,steel,.467,.036)
        for j in range(5):
            with at((s*2.291,-9.684+.861*j,5.105),(0,.25*s,0),1.638):
                block(0,1,trim)
        for y in [-4.93,-4.296,6.546]:
            rod((s*2.626,y,3.26),(s*2.626,y,8.471),.229,iron,32)
            rod((s*2.626,y,8.411),(s*2.626,y,8.597),.25,steel,32)
            for j in range(8):
                ring((s*2.626,y,5.289+j*.361),up,.242,.027,rust,16)
        for y in range(1,10):
            x=s*2.372
            box((x,y,5.643),(.356,.812,2.26),trim if y%3 else paint,.033)
            beam((s*2.694,y-.549,4.589),(s*2.813,y+.549,6.731),.181,iron)
            box((s*2.652,y,6.807),(.148,.841,.151),accent if y%2 else steel)
        for j in range(3):
            rod((s*2.826,.689,5.247+j*.397),(s*2.826,9.744,5.247+j*.397),.147,rust,20)
        cable((s*3.056,-5.276,5.616),(s*3.084,5.794,6.747),2.377,.057,steel)
        for y in [-1.343,.636]:
            rod((s*2.742,y,1.562),(s*2.742,y,4.981),.084,accent)
        with at((s*2.83,-.386,0),(0,0,pi/2*s)):
            ladder(0,0,1.419,3.465)
        for y in range(5):
            box((s*2.818,y*2+1,7.25),(.099,.108,1.136),iron)
        rod((s*2.818,.74,7.748),(s*2.818,9.322,7.748),.051,steel)
    for y in [-10.759,-10.101]:
        for j in range(6):
            box((0,y,2.243+j*.351),(6.458,.481,.288),iron,.039)
    for x in range(-3,4):
        box((x,-11.544,1.186),(.957,.554,1.621),trim,.064,(-.319,0,0))
        box((x,-11.839,.696),(.772,.312,.292),rust,.034)
        bolts((x-.28,-11.991,.699),(x+.28,-11.991,.699),3,.055,nick,(0,-1,0))
    box((0,-7.579,5.326),(4.926,5.176,2.861),trim,.228)
    for x in [-1.557,0,1.557]:
        box((x,-10.192,5.978),(1.467,.254,.816),iron,.052,(-.141,0,0))
        box((x,-10.328,6.089),(1.269,.074,.404),glass,.029,(-.141,0,0))
        box((x,-10.382,6.198),(1.112,.041,.062),dial)
        for j in range(3):
            box((x,-10.258,4.689+.29*j),(1.437,.243,.21),steel,.033,(-.201,0,0))
    for x in range(-2,3):
        box((x,-9.14,6.859),(.985,3.237,.381),paint if abs(x)==2 else iron,.038)
        with at((x,-10.639,6.932),scale=1.16):
            lampbar()
    for y in [2.483,5.677,8.868]:
        box((0,y,5.782),(4.871,3.028,2.772),iron,.149)
        for x in range(-2,3):
            box((x,y,7.189),(.946,3.041,.177),steel,.023)
        with at((0,y,7.229)):
            pad()
    for x in [-1.687,1.687]:
        ladder(x,-5.015,4.21,2.71)
    for j in range(14):
        x=-2.861+j*.427
        cable((x,-10.818,3.637),(x+.872,-11.654,1.231),.54,.034,iron)


def shot(key):
    if key in ('needle','vandal'):
        setup((6.51,-3.146,2.73),(0,0,.951 if key=='vandal' else .759),
              lens=54 if key=='vandal' else 65,look='oxide',size=1)
        bike(key=='vandal')
        finish(1520,964)
    elif key=='float':
        setup((5.764,-7.623,3.974),(0,.051,1.134),lens=46,look='fjord',size=1.37)
        skiff()
        finish(1520,964)
    elif key=='disc':
        setup((1.47,-2.61,2.779),(0,0,.195),ortho=1.735,look='fjord',size=.52)
        with at((0,0,.111)):
            pad()
        finish(1120,940)
    else:
        low=key=='breaker'
        setup((16.988,-22.571,3.569) if low else (12.539,12.857,12.79),
              (0,-2.972,3.676) if low else (.111,-.185,3.834),lens=32 if low else 31,
              mist=188 if low else 146,look='bruise' if low else 'fjord',roll=-4 if low else 6)
        gorge()
        road(9,25)
        hauler()
        with at((6.472,-3.081,0)):
            keel(0,True)
        with at((4.811,1.021,4.596),(0,-.21,-1.129)):
            suit('diver',True,2)
        dust(1067,11,13)
        area((9,-15,12),(0,-2,2.2),5990,9,'ffdda7' if low else 'dbefff')
        finish(1920,1136)
