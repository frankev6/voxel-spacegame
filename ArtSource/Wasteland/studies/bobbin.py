"""BOBBIN. A cable swift that folds its roller arms down to run aground."""
from math import pi
from random import Random
from studio import V, part, socket, scenery
import crimp
from mechanics import shell, limb, joint, forge, black, ivory
from studio import at, beam, box, rod, paint, trim, steel, iron, nick, brass, beacon, hose

DESIGN = {'span': .52, 'reach': .55, 'length': .76}
VIEWS = [((1.55,-3.31,1.93),(-.042,0,.88),46),
         ((-1.41,-2.26,2.25),(0,0,.81),33),
         ((2.98,-2.31,1.66),(.02,0,.81),44)]
SUN = (-.36,-.72,.92)
SKY = ('ffd39a','427ada','ffebc8')
FOG = 16


def rim():
    # Raised lips guide a taut 44 mm line on the rubber tread.
    joint((0,0,0),.12,ivory,.068)
    for s in (-1,1):
        for pos,span,r,c in ((.03,.031,.16,paint),(.061,.01,.135,iron),
                             (.071,.01,.124,ivory),(.081,.008,.095,steel)):
            rod((0,s*pos,0),(0,s*(pos+span),0),r,c,40)
        joint((0,s*.124,0),.071,paint,.028)
        for i in range(12):
            with at(rot=(0,i*pi/6,0)):
                box((0,s*.085,.096),(.016,.012,.048),iron,.002)
                rod((0,s*.081,.115),(0,s*.088,.115),.007,brass,8)


def guard():
    forge(0,[(.18,.028,.016,.083),(.142,.125,.016,.082),(.05,.184,.019,.082),
             (-.078,.179,.021,.082),(-.184,.094,.025,.066)],trim)
    for i in (-1,1):
        # The guards are anchored to the stationary axle outside the spinning rim.
        beam((0,i*.107,.04),(-.062,i*.087,.18),.024,trim,.012,.002)
        box((i*.035,0,.2),(.018,.161,.01),ivory,.002)


def mask():
    shell((.025,0,.024),(.345,.387,.32),ivory)
    shell((.085,0,.009),(.278,.41,.18),black)
    # A fine split in the long mandible strips a wire sheath.
    forge(0,[(.18,.045,.043,.093),(.29,.02,.032,.071),(.394,-.054,.009,.02)],brass)
    forge(0,[(.18,-.032,.03,.078),(.28,-.034,.023,.06),(.34,-.046,.008,.02)],iron)
    joint((.036,0,-.011),.073,steel,.203)
    shell((.052,0,.124),(.359,.431,.132),paint)
    box((.071,0,.19),(.207,.055,.006),ivory)
    for s in (-1,1):
        with at((.161,s*.2,.016),(0,0,-s*.14)):
            box((0,0,0),(.108,.018,.051),beacon,.005)
            for i in (-.038,-.023):
                box((i,s*.01,0),(.006,.003,.056),black)
            for i in range(3):
                box((i*.014+.006,s*.009,-.041),(.01,.006,.007),ivory)
            box((.061,0,.007),(.011,.012,.045),beacon,.003)
        for i in range(4):
            box((i*.028+.013,s*.215,.117),(.014,.014,.05),iron,.003,(0,-.26,0))
        box((.094,s*.197,-.076),(.054,.021,.017),steel,.002)
        forge(s*.164,[(-.039,.135,.043,.027),(-.133,.17,.032,.027),
                      (-.25,.256,.007,.015)],ivory)
        rod((.084,s*.071,.188),(.084,s*.071,.198),.012,nick,8)


def vanes():
    # The tail forks into two separate ranks of sprung, folded plates.
    joint((0,0,0),.099,paint,.127)
    for s in (-1,1):
        for j,c in enumerate((steel,ivory,paint)):
            w = .56-.09*j
            with at((0,s*(.09+j*.05),.04*j-.06),(0,(j-1)*.23,s*.12)):
                forge(0,[(.03,.016,.061,.034),(-.24,0,.051,.033),(-w,.015,.025,.025)],c)
                box((.04-w,0,.016),(.038,.058,.068),trim,.004)
                rod((-.22,-.036,0),(-.22,.036,0),.015,brass,10)


MOTION = {'spin': (.6,True), 'fold': (1.4,False)}
arms = {}


def poses(name,t):
    import numpy as np
    from poses import rotor, slide, two_link
    if name == 'spin':
        angle = np.interp(t*6,range(7),[0,7,15,22,11,3,0])
        return {'wheel_'+side:rotor((0,1,0),angle) for side in 'LR'}
    # Draw the body up toward the cable or crouch on the ground. The rollers
    # travel along their contact line. Every pin follows the actual built limb.
    progress = .5-.5*np.cos(2*pi*np.interp(t,[0,.4,1],[0,.5,1]))
    grounded = arms['L_front'][2][2] < .5
    lift = (-.11 if grounded else .24)*progress
    output = dict(body=slide((0,0,1),lift))
    for tag,(base,knee,tip) in arms.items():
        side = tag[0]
        dx = (-1 if side=='L' else 1)*(.06 if grounded else .10)*progress
        move = V((dx,0,-lift))
        upper,lower,miss = two_link(base,knee,tip,tip+move)
        if miss > 1e-5:
            raise ValueError(f'{tag} misses axle by {miss*1000:.1f} mm')
        output['arm_'+tag] = upper
        output['rod_'+tag] = lower
        if tag.endswith('_front'):
            carrier = slide((dx,0,-lift),move.length) if move.length else np.eye(4)
            output['guard_'+side] = carrier
            output['wheel_'+side] = carrier @ rotor((0,1,0),np.degrees(dx/.16))
    return output


def swift(loaded=False,ground=False):
    arms.clear()
    span, reach, length = DESIGN['span'], DESIGN['reach'], DESIGN['length']
    body = shell((0,0,.57),(length,.42,.32))
    with at(body.top):
        socket("cargo",(0,0,.09))
        box((0,0,.027),(.283,.293,.059),iron,.012)
        crimp.fitting(loaded,(0,0,.09))
    with at(body.right), part("head"):
        mask()
    with at(body.left), part("tail"):
        vanes()
    if loaded and reach < .53:
        raise ValueError("The cable needs reach >= .53 to clear the fitted reel")
    axle = .16 if ground else .71+reach
    if not ground:
        with scenery():
            rod((-25,0,axle-.142),(25,0,axle-.142),.022,iron,24)
            # Painted distance bands flash under the pulley every metre.
            for x in (-2,-1,1,2):
                for j in range(3):
                    a = x+j*.042
                    rod((a,0,axle-.142),(a+.023,0,axle-.142),.023,ivory if j==1 else paint,20)
    for side in (-1,1):
        x = side*span
        end = 'L' if side<0 else 'R'
        with at((x,0,axle)):
            with part('guard_'+end):
                guard()
            with part('wheel_'+end):
                rim()
        for s in (-1,1):
            hip = body.point(side*.5,s,0)
            knee = (x*.78,s*.25,.34 if ground else .92)
            tag = end+('_front' if s<0 else '_back')
            tip = (x,s*.125,axle)
            arms[tag] = hip,knee,tip
            with part('arm_'+tag,hip):
                limb(hip,knee,tip,.061,paint if side<0 else ivory,lower='rod_'+tag)
            hose([hip, (x*.5,s*.258,.481), (x*.35,s*.223,.446),
                  (.02,s*.153,.475)],.014,black)
    for s in (-1,1):
        shell((0,.203*s,.56),(.248,.095,.211),trim)
        for i in range(-3,4):
            box((.026*i,s*.25,.566),(.015,.017,.102),iron,.002,(0,.29,0))
        box((0,.25*s,.524),(.16,.012,.009),brass,.002)
    shell((0,0,.422),(.495,.352,.134),iron)


def build(variant=0):
    if variant == 2:
        VIEWS[:] = [((1.5,-3.1,1.49),(-.042,0,.44),48),
                    ((-1.65,-2.55,1.98),(0,0,.44),43),
                    ((2.68,-2.23,1.26),(0,0,.46),45)]
        crimp.shore()
        with part("body"):
            swift(ground=True)
    else:
        with at(rot=(0,.125,0)), part("body"):
            swift(loaded=variant == 1)
        if variant == 3:
            return
        with at((.58,.38,-2.88),(0,0,-.09),1.36):
            crimp.tide(Random(87))
