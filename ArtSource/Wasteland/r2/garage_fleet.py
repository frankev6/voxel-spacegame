"""Switchyard motor pool. Positive Y is aft in the book, negative Z in Unity.

All measurements are in 25 cm cells. Every replacement, including the big
bogies, uses the same indivisible clearance box as its garage counterpart.
The drawing functions stay importable without Blender for plan validation.
"""
import fleet
import layout


# Keep the volume III part numbers so the bench and the player agree.
sizes = fleet.dims + [(6, 16, 16)]
supports = (6, 15, 16, 24, 25)


def spar():
    """Narrow spine, hip rails, overhead crossmember. No hood over the axles."""
    plan = []
    put = fleet.place(plan)
    for y in range(-8, 8, 4):
        put(14, -2, y, 2, c='trim')
    for x in (-4, 2):
        for y in (-9, -3, 3):
            put(12, x, y, 2, c='mark')
        for y in (-9, 3):
            put(6, -6 if x < 0 else 4, y, 0)
        put(8, x, 6, 4, c='trim')
    for x in (-3, 2):
        put(13, x, 1, 4, c='mark')
        put(9, x, 1, 8)
    for x in (-3, 0):
        put(11, x, 1, 9, c='mark')
        put(11, x, -11, 3, c='mark')
    put(7, -1, -2, 3)
    put(1, -1, -6, 3, c='trim')
    put(3, -1, -10, 4)
    put(22, -2, 3, 3, c='trim')
    return plan


def mantle():
    """Three articulated axles under staggered shingle plates and a low cab."""
    plan = []
    put = fleet.place(plan)
    for x in (-4, 0):
        for y in range(-12, 12, 4):
            put(5, x, y, 3, c='trim')
        for y in (-8, -4):
            put(14, x, y, 10, c='trim')
        for y in (0, 4, 8):
            put(14, x, y, 4, c='trim')
            put(5, x, y, 5)
    for x in (-3, 0):
        put(7, x, -6, 4)
        put(2, x, -13, 4, c='mark')
    for x in (-4, -2, 0, 2):
        put(3, x, -11, 4)
        put(3, x, 8, 6, 2, 'trim')
    for x, sill in ((-6, -4), (4, 2)):
        for y in (-11, -3, 5):
            put(6, x, y, 0)
        for y in range(-12, 12, 4):
            put(3, x, y, 7, 2, 'mark' if y == -8 else 'coat')
            if y >= 0:
                put(3, sill, y, 8, 2, 'trim')
        for y in (-7, -3):
            post = -4 if x < 0 else 3
            for z in (4, 7):
                put(4, post, y, z, c='trim')
        for y in (-11, -10):
            put(0, -4 if x < 0 else 3, y, 6)
        for y in range(0, 8, 2):
            for z in (6, 7):
                put(10, sill, y, z, c='trim')
    put(22, -2, 1, 6)
    return plan


def trail_bike(late):
    """The Needle has an exposed tail. Vandal stretches the frame under twin jets."""
    plan = []
    put = fleet.place(plan)
    head = -4 if late else -2
    put(16, -1, head - 4, 0)
    put(6 if late else 16, -1, 2, 0)
    for y in range(head, 2, 2):
        put(10, -1, y, 1, c='trim')
        put(1, -1, y, 2)
    put(23, -1, -1, 3)
    if late:
        put(1, -1, -3, 3, c='mark')
        put(10, -1, -3, 4, c='trim')
        put(3, -1, -6, 5)
        for x in (-3, 1):
            put(3, x, 0, 2, 2, 'trim')
            put(11, x, 1, 4, 1, 'mark')
            put(18, x, 4, 3, c='coat')
            put(11, x, 4, 5, 1, 'trim')
    else:
        put(11, -1, -4, 5, 1, 'mark')
        put(0, -1, -2, 3)
        put(0, 0, -2, 3)
        put(9, -1, -2, 4, c='trim')
        put(9, 0, -2, 4, c='trim')
        # Twin rails hang a short brake lamp over the rear tyre.
        for x in (-2, 1):
            put(13, x, 1, 1, c='trim')
            put(9, x, 1, 5)
            put(9, x, 2, 5)
        put(10, -1, 2, 5, c='trim')
    return plan


def undertow():
    """Outboard discs, tied into the central catamaran on four outriggers."""
    plan = []
    put = fleet.place(plan)
    for x, pad in ((-4, -9), (0, 3)):
        for y in (-8, -4, 0, 4):
            put(14, x, y, 4, c='trim')
        for y in (-9, 3):
            put(24, pad, y, 2)
            put(12, -7 if pad < 0 else 1, y + 2, 5, 1, 'mark')
        put(3, -3 if x < 0 else 1, -11, 5)
        put(7, -3 if x < 0 else 0, -2, 5)
        put(8, -4 if x < 0 else 2, 5, 7)
        put(11, -6 if x < 0 else 4, 5, 7, 1, 'mark')
        put(3, -5 if x < 0 else 3, -3, 5, 2)
    put(5, -2, 1, 5)
    return plan


def breakwater():
    """Two bogies each side, a full-width boarding gap, open rear load deck."""
    plan = []
    put = fleet.place(plan)
    for x in range(-10, 10, 4):
        for y in range(-42, 42, 4):
            put(5, x, y, 16, c='trim' if x in (-10, 6) else 'coat')
    for x, rail in ((-16, -10), (10, 8)):
        for y in range(-6, 6, 2):
            for a in (0, 3):
                put(2, x + a, y, 16, c='mark' if y in (-6, 4) else 'trim')
        for y in range(-38, 40, 6):
            put(12, rail, y, 14, c='trim')
        for y in (-41, -23, 7, 25):
            plan.append([25, x, y, 0, *sizes[25], 0, 'trim'])
            for n in range(4):
                for a in (0, 2, 4):
                    put(3, x + a, y + n * 4, 17, 2, 'mark' if n == 1 else 'trim')
            if y < 0:
                put(3, rail, y + 6, 17, c='trim')
            for z in range(10, 14, 2):
                put(12, rail, y + 5, z, c='trim')
        # Expose diagonal bracing between cast stakes. The centre aisle
        # remains open all the way from the freight bed to the cab seats.
        for y in range(3, 39, 6):
            for z in (17, 19, 21, 23):
                if z in (19, 21) and (y // 6) % 2:
                    put(3, rail, y, z, 2, 'coat')
                    put(10, rail, y + 4, z, c='trim')
                    put(10, rail, y + 4, z + 1, c='trim')
                else:
                    put(12, rail, y, z, c='mark' if z == 23 else 'trim')
        # Running gear is visible between the side lockers. Pair each axle
        # with a hanging service case and a replaceable longitudinal beam.
        storage = -8 if x < 0 else 4
        for y in range(-38, 42, 4):
            put(22, storage, y, 13, c='trim' if y % 12 != 2 else 'coat')
        for y in range(-38, 40, 6):
            put(12, -8 if x < 0 else 6, y, 11, c='trim')
        # Shoulder towers carry the heat exchangers just aft of the cab.
        for z in (17, 20, 23):
            put(22, -10 if x < 0 else 6, -22, z, c='trim' if z != 20 else 'coat')
        for z in (17, 20, 23):
            put(4, rail, -24, z, c='trim')
        for y in (-37, -33, -29):
            put(3, -8 if x < 0 else 6, y, 17, 2)
        for y in (-37, -30):
            for z in (19, 22):
                put(4, -8 if x < 0 else 7, y, z, c='trim')
        for y in (-40, -26):
            for z in range(17, 25, 4):
                put(13, rail, y, z)
        for y in range(-40, -24, 4):
            put(14, -10 if rail < 0 else 6, y, 25, c='trim')
    # A braced belly and the stepped wave-breaker extend below the front
    # axle line. Keep a real cavity below the load deck between the bogies.
    for x in range(-10, 10, 4):
        for y in (-46, -42):
            for z in (11, 12, 13, 14, 15):
                put(5 if y == -42 else 14, x, y, z, c='trim')
    for x in range(-10, 10, 2):
        put(3, x, -47, 9, c='mark' if x in (-10, 8) else 'trim')
        put(3, x, -46, 16)
    for x in (-6, -2, 2):
        for y in range(-40, -24, 4):
            put(5, x, y, 25)
        put(22, x, -42, 17, c='trim')
    # The hazard-striped stern in the approved chase is a physical bulkhead.
    # Keep the loading gap amidships and the upper deck accessible from it.
    for z in range(17, 27):
        for x in (-10, -7, -4, -1, 1, 4, 7):
            put(1 if x == -1 else 2, x, 40, z, c='coat' if abs(x + 1) >= 7 else 'trim')
    for z in range(8, 13):
        for x in ((-8, -4, 0, 4) if z < 11 else (-4, 0)):
            put(5, x, 38, z, c='trim')
    for x in (-3, 0):
        put(7, x, -36, 17)
    return plan


def plans():
    ballast, kite, splinter = fleet.ballast(), fleet.kite(), fleet.splinter()
    # The raised guard bracket occupies Echo's old socket. Move Echo onto
    # the cab roof, where its view also clears the forward crossbar.
    echo = next(p for p in kite if p[0] == 20)
    echo[1:4] = [-1, -3, 10]
    for x in (-2, 0):
        fleet.place(kite)(10, x, -9, 5, c='trim')
        fleet.place(kite)(10, x, -9, 6, c='mark')
    # Replace the overhanging aft slab with a flush brake light bracket.
    splinter.remove(next(p for p in splinter if p[0] == 2 and p[2] == 3))
    fleet.place(splinter)(1, -1, 3, 5)
    for x in (-1, 0):
        fleet.place(splinter)(9, x, 3, 4, c='trim')
    # Lift the guards a cell above the rotating tread. In the presentation
    # studies they sat flush on the parked tyres and had no bump travel.
    keel = layout.blend(layout.keel(0))
    # Bridge the central grating to each roll hoop with breakable shoulders.
    # The seat reserves a full six cells of headroom under both roof halves.
    for x in (-4, 2):
        for y in (-2, 0):
            fleet.place(keel)(1, x, y, 9)
    for plan, height, limit in ((keel, 6, 4), (ballast, 7, 4), (kite, 6, 2), (splinter, 4, 1)):
        for part in plan:
            i, x, _, z, w = part[:5]
            if i in (2, 11) and z == height and (x >= limit or x + w <= -limit):
                part[3] += 1
    for x in (-4, 3):
        for y in (-8, 5):
            fleet.place(keel)(9, x, y, 7, c='mark')
        for y in (-2, 6):
            fleet.place(ballast)(9, x, y, 8, c='trim')
    for x in (-2, 1):
        for y in (-8, 4):
            fleet.place(kite)(9, x, y, 7, c='mark')
    return [keel, spar(), mantle(), ballast, kite,
            splinter, trail_bike(False), trail_bike(True), undertow(), breakwater()]


def wheel_trim(detail=True):
    """Machined rims and moulded markings, in the spinning wheel's own space."""
    from math import pi, cos, sin
    from studio import accent, at, box, iron, mesh, nick, rod, steel

    # Faceted concentric shoulders catch the low light. Build the annuli
    # directly so each ridge costs two triangles per segment and side.
    def lip(x, radius, width, rise, face, back):
        for k, pigment in enumerate((face, back)):
            vertices = []
            for i in range(48):
                theta = i * pi / 24
                for j in (k, k+1):
                    r = radius + width*(j-1)
                    vertices.append((x + (rise if j == 1 else 0), r*cos(theta), r*sin(theta)))
            mesh(vertices, [(a,a+1,(a+3)%96,(a+2)%96) for a in range(0,96,2)], pigment)
    lip(.234, .587, .009, .005, '5a5362', iron)
    lip(.234, .508, .006, .005, '57505a', '242336')
    lip(.238, .402, .009, .012, '595364', iron)
    lip(.239, .326, .009, .011, nick, steel)
    lip(.280, .103, .010, .008, nick, steel)
    for i in range(12):
        with at(rot=(i*pi/6,0,0)):
            # One bare edge on each pressed spoke, recessed bolt seats and
            # a pin on each nut make the wheel readable through the dust.
            with at((.244,0,.219),(.276,0,0)):
                box((.022,.012,0),(.006,.012,.187),nick)
            rod((.266,0,.116),(.284,0,.116),.014,nick,6)
            rod((.270,0,.37),(.279,0,.37),.012,accent,6)
    # Five mould index marks from the parked study. The ink turns with the
    # contact patch. Neither the marks nor the scuffs extend the tyre radius.
    for a in (0,.114,.19,2.43,2.56):
        with at(rot=(a,0,0)):
            box((.237,0,.533),(.008,.018,.043),accent)
    count = 40 if detail else 24
    for i in range(count):
        with at(rot=(2*pi*i/count,0,0)):
            for side in (-1,1):
                # Chipped leading edge and a shorter bruise on alternating
                # blocks, seated just inside the two rows of raised lugs.
                with at((side*.109,-.013*side,.704),(0,0,.266*side)):
                    length=.065+.014*((i*7+side)%8)
                    box((.019*side,-.025 if detail else -.046,.038),
                        (length,.014,.008),'82645a' if (i+side)%7==0 else '655659')
                    if i%3==1:
                        box((.052*side,.014,.038),(.028,.023,.008),'342d39')
            if i%5==2:
                box((.237,0,.561),(.008,.032,.026),'706568')


def keel_guard():
    from studio import box, brass, iron, nick, paint, rod, steel, trim
    # Lower bearing rails visually frame the wheel. The crowns and the grating
    # remain above full bump. The front guard and its lip share one owner.
    crown = ((0,0,-.074), (.736,.496,.102))
    plates = [('crown', *crown)]
    box(*crown, paint, .019)
    box((0,0,-.024), (.652,.418,.028), trim, .009)
    for side in (-1,1):
        rail = ((0, side*.261, -.161), (.735,.034,.206))
        plates.append(('lip_in' if side > 0 else 'lip_out', *rail))
        box(*rail, paint, .011)
        box((0, side*.281, -.173), (.443,.017,.084), iron, .006)
        box((0, side*.292, -.173), (.372,.011,.042), paint, .003)
        for x in (-.267,.267):
            rod((x,side*.253,-.165),(x,side*.288,-.165),.023,brass,6)
        # Keep a short rolled metal edge on the bottom of the cast lip.
        box((0,side*.277,-.253),(.684,.014,.016),nick)
        for x, length in ((-.276,.067),(-.207,.024),(.234,.109)):
            box((x,side*.279,-.093),(length,.006,.011),steel,0,(0,.16,0))
    return plates


def keel_truss():
    from studio import box, brass, iron, nick, paint, rod, steel
    # A bridge section keeps every transverse rail over the swept tread.
    # Only the outboard flanges descend below the crown of the tyre.
    for side in (-1, 1):
        y = side*.267
        for z in (-.228, -.036):
            box((0,y,z),(.731,.054,.048),paint,.006)
        for x in (-.341,.341):
            box((x,y,-.132),(.061,.053,.237),steel,.007)
            for z in (-.227,-.036):
                rod((x,y,z),(x,side*.309,z),.022,brass,6)
        rod((-.333,y,-.221),(.333,y,-.037),.024,paint,12)
        rod((-.333,y,-.037),(.333,y,-.221),.017,steel,10)
        box((side*.342,0,-.048),(.053,.512,.064),iron,.006)
        rod((-.326,side*.235,-.065),(.326,-side*.235,-.065),.019,steel,10)
    for i in range(9):
        box(((i-4)*.074,0,-.022),(.045,.517,.032),paint,.004)
    for side in (-1,1):
        for z in (-.226,-.037):
            box((0,side*.294,z+.017),(.607,.012,.011),nick)


def keel_joint():
    from studio import beam, box, brass, iron, nick, paint, rod, steel, trim
    for side in (-1,1):
        box((side*.084,0,-.086), (.047,.234,.09), steel, .009)
        rod((side*.114,0,-.084),(side*.135,0,-.084),.022,brass,6)
    box((0,0,-.045),(.222,.061,.027),paint,.005)
    # The visible shock end is lower than the keeper. A cast clevis and
    # backing plate connect both ends of the eye to the sloping bodywork.
    box((0,0,-.481),(.217,.275,.253),trim,.017)
    box((0,0,-.567),(.238,.32,.078),iron,.011)
    rod((-.121,0,-.432),(.121,0,-.432),.074,steel,16)
    for side in (-1,1):
        beam((side*.067,0,-.354),(side*.067,side*.172,-.563),
             .061,steel,.086,.009)
        rod((side*.113,0,-.432),(side*.133,0,-.432),.046,brass,6)
        rod((0,side*.08,-.437),(0,side*.159,-.437),.087,iron,16)
        rod((0,side*.149,-.437),(0,side*.168,-.437),.065,nick,16)


def guard_lip():
    from studio import accent, box, iron, paint, steel
    box((0,-.37,-.157),(.495,.035,.216),paint,.011)
    box((0,-.382,-.259),(.485,.029,.025),steel)
    for side in (-1,1):
        box((side*.211,-.389,-.157),(.036,.017,.206),accent,.005)
        for y in (-.169,-.101):
            box((side*.273,y,-.159),(.015,.035,.174),accent,.005,(.24,0,0))
    for j in range(5):
        box((.03+j*.031,-.393,-.156),(.013,.02,.074),iron,.003,(0,.37,0))
    for x in (-.123,-.071):
        box((x,-.392,-.156),(.028,.024,.136),accent,.003,(0,-.28,0))


def bake(write_mesh):
    """Export individual units. GarageView keeps each trim item on its owner."""
    import expedition
    import kits
    from math import cos, sin, pi
    from studio import (accent, at, beacon, beam, box, brass, cable, dial, glass, hose, rust,
                        iron, mesh, nick, paint, ring, rod, rubber, soot, spring,
                        steel, tail, trim, wheel)

    for part in range(15, 25):
        expedition.component(part)
        write_mesh(str(part))
    # The preview mesh and the two articulated sections share an origin.
    for part, scale in ((19, 1), (20, .734)):
        with at(scale=scale):
            expedition.swivel_base(part == 20)
            write_mesh(str(part) + 'Base')
            expedition.swivel_head(part == 20)
            write_mesh(str(part) + 'Head')
    with at(scale=2.67):
        wheel(detail=False)
        wheel_trim(False)
        ring((.254, 0, 0), (1, 0, 0), .371, .021, 'de3918', 48)
        for i in range(12):
            with at(rot=(i * .5235987756, 0, 0)):
                rod((.254,0,.37),(.277,0,.37),.017,brass,6)
    write_mesh('25', False)

    # Axis +Z in Blender becomes +Y on the Unity telescoping links.
    spring((0, 0, 0), (0, 0, 1), .067)
    write_mesh('coil')
    rod((0, 0, 0), (0, 0, .67), .075, iron, 16)
    rod((0, 0, .62), (0, 0, 1), .052, steel, 16)
    for z in (.12, .18, .6, .95):
        rod((0, 0, z), (0, 0, z + .05), .085, brass, 16)
    write_mesh('strut')

    # Put the grip centres at the mesh origin in Y and Z. Both the visible
    # controls and the pilot's hands follow the same anchor and steering.
    for saddle in (False, True):
        if saddle:
            rod((0, -.13, -.28), (0, -.13, -.06), .051, steel, 20)
            for side in (-1, 1):
                hose([(0, -.13, -.06), (side * .15, -.13, -.06),
                      (side * .262, -.095, .01), (side * .34, 0, 0)], .032, iron)
                rod((side * .301, 0, 0), (side * .477, 0, 0), .034, rubber, 20)
                rod((side * .458, 0, 0), (side * .482, 0, 0), .037, brass, 20)
                box((side * .297, 0, .012), (.068, .09, .076), trim, .008)
                box((side * .302, -.01, .058), (.04, .036, .027), dial, .005)
                cable((side * .29, -.054, .01), (0, -.206, -.227), .06, .011, brass)
        else:
            ring((0, 0, 0), (0, 1, .55), .19, .023, rubber)
            for side in (-1, 1):
                rod((0, 0, 0), (side * .19, 0, 0), .023, steel)
                rod((0, 0, 0), (side * .08, .075, -.15), .017, brass)
            box((0, 0, 0), (.159, .073, .096), iron, .018)
            box((0, .032, .004), (.083, .012, .029), paint)
            rod((0, 0, 0), (0, -.176, -.102), .036, steel)
        write_mesh('bars' if saddle else 'tiller')

    # Instrument pod shared by both cockpits. The voltmeter and arc of amber
    # hash marks face the driver, with clear forward glass above them.
    with at((0, -.201, -.016), (-.48, 0, 0)):
        box((0, 0, 0), (.45, .157, .186), iron, .024)
        box((0, .077, 0), (.4, .016, .149), soot, .008)
        for x in (-.125, .113):
            ring((x, .086, 0), (0, 1, 0), .052, .004, nick, 24)
            rod((x, .094, 0), (x + .031, .094, .02), .004, dial)
        for i in range(7):
            box((-.056 + i * .016, .087, -.014), (.008, .01, .064),
                beacon if i < 4 else brass)
    write_mesh('pod')

    # Air-cooled gearbox on the centreline. Read the fins and service loops
    # through either side of Needle's short frame.
    for s in (-1, 1):
        rod((0, 0, 0), (.285 * s, 0, 0), .188, iron, 24)
        ring((s * .285, 0, 0), (1, 0, 0), .176, .017, brass, 24)
        for j in range(6):
            box((s * .285, 0, -.081 + j * .032), (.063, .246, .014), steel, .004)
        for j in range(3):
            hose([(s * .26, -.139, .065 - .056 * j),
                  (s * .314, -.264, -.035 - .036 * j),
                  (s * .327, -.136, -.199 - .024 * j),
                  (s * .301, .36, -.081 - .038 * j)], .019, brass)
        box((s * .333, .11, -.19), (.174, .113, .042), nick, .006)
    write_mesh('gearbox')
    kits.lampbar()
    write_mesh('lamp')
    box((0, 0, 0), (.404, .128, .116), iron, .013)
    for x in (-.129, 0, .129):
        box((x, .066, 0), (.12, .024, .077), tail, .008)
    write_mesh('tail')

    # Keel uses the same service fittings as the approved study. Break them
    # into local groups so removing a plate also removes its attached details.
    box((0, -.021, -.121), (.484, .109, .237), iron, .02)
    for j in range(7):
        box(((j - 3)*.061, -.077, -.123), (.029, .046, .154), steel, .004, (0,.17,0))
    write_mesh('intake')
    box((0, -.028, -.014), (.53, .071, .182), paint, .013)
    for x in (-.092, .092):
        rod((x, -.017, -.043), (x, -.129, -.043), .065, steel, 16)
        ring((x, -.137, -.117), (1,0,0), .08, .022, paint, 20)
        rod((x-.033, -.135, -.043), (x+.033, -.135, -.043), .027, brass, 8)
    for x in (-.218, .218):
        box((x, -.07, -.011), (.027, .022, .139), accent, .005)
    write_mesh('recovery')
    # The socket faces forward. Loop back along the outside of the door
    # between the two posts, leaving the sill and running board clear.
    for x in (-.045, .045):
        cable((x, 1.25, .096), (x, -.34, .08), .43, .031, iron)
        cable((x, 1.28, .056), (x, -.31, .054), .535, .021, rust)
        for y in (1.24, -.31):
            rod((x, y, .115), (x, y, -.004), .052, brass, 10)
            box((x, y, .045), (.087, .136, .052), steel, .009)
    write_mesh('hoses')
    for y in (.076,.249):
        rod((0, y, -.16), (0, y, .655), .072, trim, 18)
        for z in (.23,.612):
            rod((0, y, z), (0, y, z+.066), .077, steel, 18)
        rod((0, y, .679), (0, y, .685), .053, soot, 18)
    write_mesh('snorkels')
    # Open roll hoop with twin side cables.
    # One mesh per side, leaving the edge between the seats free of pillars.
    hose([(0, -1.012, .035), (0, -.409, .987), (0, .394, .987),
          (0, .963, .043)], .047, iron, 16)
    rod((0, .376, .99), (0, .445, .096), .044, steel, 16)
    for y in (-.35, -.28, .23):
        rod((0, y, .99), (0, y + .045, .99), .055, accent)
    cable((0, -.831, .25), (0, .738, .243), .179, .018, brass)
    write_mesh('hoop')
    # The Keel's laminated screen follows the slope of the paired hoop uprights.
    # A tapered glint, brass seam and inset bead read through the low sun.
    with at(rot=(-.565, 0, 0)):
        box((0, 0, 0), (1.556, .041, .946), iron, .014)
        box((0, -.018, 0), (1.473, .019, .891), glass, .009)
        for side in (-1, 1):
            box((side * .771, -.02, 0), (.102, .116, 1.057), trim, .017)
            box((side * .737, -.082, 0), (.014, .009, .976), accent)
            for z in (-.409, .409):
                rod((side*.772, -.076, z), (side*.772, -.091, z), .023, brass, 6)
        for z in (-.438, .438):
            box((0, -.035, z), (1.466, .028, .034), rubber, .005)
        mesh([(-.093, -.033, -.329), (-.023, -.033, -.329), (.061, -.033, .357)],
             [(0, 1, 2)], '92ddec')
        mesh([(.057, -.029, -.354), (.079, -.029, -.354), (.087, -.029, -.08)],
             [(0, 1, 2)], '407b9d')
    write_mesh('screen')

    # Short pressed roof shoulders butt against the central grating.
    box((0, 0, -.061), (.506, .495, .126), paint, .021)
    box((0, 0, -.116), (.455, .43, .047), iron, .009)
    for x in (-.178, .178):
        for y in (-.169, .169):
            rod((x,y,-.004), (x,y,.008), .016, brass, 6)
    write_mesh('keelRoof')

    keel_guard()
    write_mesh('keelGuard')
    keel_truss()
    write_mesh('keelTruss')
    keel_joint()
    write_mesh('keelJoint')
    guard_lip()
    write_mesh('guardLip')

    # The hood scoop sits parallel to the sloped castings. Recessed vanes
    # and a dark lower edge keep it visible from the driver's seat.
    with at((0,0,.111),(.295,0,0)):
        box((0,0,.018),(.442,.66,.112),trim,.024)
        box((0,-.323,.021),(.377,.041,.081),iron,.009)
        for z in (.008,.038):
            box((0,-.346,z),(.338,.008,.013),steel)
        for side in (-1,1):
            box((side*.194,0,.076),(.012,.547,.007),nick)
            box((side*.235,0,-.032),(.082,.61,.036),iron,.008)
        # Pressed lip and a shallow ridge over the intake mouth.
        box((0,-.332,.061),(.366,.034,.012),nick)
        for side in (-1,1):
            box((side*.159,-.002,.075),(.023,.429,.009),steel)
            for y in (-.241,.248):
                rod((side*.157,y,.07),(side*.157,y,.084),.013,brass,6)
    write_mesh('bonnet')
    # Low, slotted hot-side cover and paired brass return lines.
    for side in (-1,1):
        for n in range(4):
            y = -.477+n*.224
            box((side*.299, y, .036),(.332,.099,.106),iron,.012,(.38,0,0))
            box((side*.299, y+.036,.093),(.332,.021,.018),steel,.004)
        hose([(side*.445,-.49,.031),(side*.408,-.41,.161),
              (side*.404,.783,.166),(side*.454,.853,.057)],.019,brass)
    write_mesh('radiator')

    # The flexible loops hang in front of the split apron, clear of the
    # two banks of bogies. The running lights are recessed in armoured slots.
    for side in (-1,1):
        box((side*1.126,.043,.373),(2.249,.146,1.916),iron,.033)
        box((side*1.128,.122,.38),(2.16,.048,1.76),'24253a',.017)
        box((side*1.724,.155,1.088),(1.034,.102,.216),soot,.019)
        for j in range(4):
            box((side*(1.384+.228*j),.218,1.088),(.207,.067,.123),tail,.011)
        for j in range(6):
            x = side*(.375+j*.333)
            box((x,.164,-.236),(.174,.05,.44),accent,.012,(0,-.368,0))
        for x in (.147,1.099,2.106):
            for z in (.812,-.421):
                rod((side*x,.14,z),(side*x,.164,z),.024,steel,6)
        cable((side*2.167,.257,1.589),(side*.303,.266,1.544),.534,.052,soot)
        for x,z in ((.303,1.544),(2.167,1.589)):
            box((side*x,.125,z),(.164,.243,.22),steel,.014)
            rod((side*x,.21,z),(side*x,.297,z),.076,iron,12)
            rod((side*x,.28,z),(side*x,.31,z),.041,brass,6)
    write_mesh('apron')

    for n in range(7):
        box((0, (n - 3) * .127, 0), (.443, .139, .052),
            trim if n % 3 else paint, .011, (.38, 0, 0))
    write_mesh('louvres')
    for s in (-1, 1):
        rod((s * .33, 0, 0), (s * .33, 0, .993), .086, iron, 20)
        for z in (.33, .58, .86):
            ring((s * .33, 0, z), (0, 0, 1), .087, .011, brass, 20)
        rod((s * .33, 0, .966), (s * .33, 0, .995), .098, steel, 20)
        rod((s * .33, 0, .995), (s * .33, 0, .997), .066, soot, 20)
    write_mesh('stacks')
    rod((-.411, 0, 0), (.411, 0, 0), .125, steel, 24)
    for n in range(18):
        ring((-.313 + .036 * n, 0, 0), (1, 0, 0), .142, .019, brass, 18)
    for s in (-1, 1):
        rod((s * .325, 0, 0), (s * .385, 0, 0), .209, iron, 24)
        box((s * .413, 0, 0), (.052, .36, .31), paint, .018)
    write_mesh('winch')

    # The stern relief follows the approved chase hatch, compressed in
    # depth against the existing rear wall. A rotary collar overlaps the
    # shutter blades. Each vent and its lamp bank stay on a separate post.
    box((0,.055,0),(2.434,.154,2.442),iron,.039)
    for j in range(8):
        z=(j-3.5)*.261
        box((0,.141,z),(2.306,.052,.224),trim,.018)
        box((0,.17,z-.083),(2.297,.038,.032),steel)
    for sx in (-1,1):
        rod((sx*1.219,.101,-1.178),(sx*1.219,.101,1.187),.068,iron,14)
        for sz in (-1,1):
            beam((sx*.578,.19,sz*.411),(sx*1.108,.19,sz*1.167),
                 .143,accent,.166,.022)
            for x,z in ((.641,.503),(1.051,1.082)):
                rod((sx*x,.235,sz*z),(sx*x,.288,sz*z),.032,steel,6)
    rod((0,.132,0),(0,.264,0),.768,iron,20)
    for radius,wire,finish in ((.694,.041,steel),(.592,.055,paint),
                               (.469,.051,nick),(.294,.038,accent)):
        ring((0,.277,0),(0,1,0),radius,wire,finish,24)
    for i in range(10):
        x,z=.589*cos(i*pi/5),.589*sin(i*pi/5)
        rod((x,.247,z),(x,.349,z),.053,brass,8)
    rod((0,.26,0),(0,.291,0),.218,beacon,20)
    write_mesh('hatch')

    # Local +X is outboard on either mirrored post.
    box((-.267,.071,.12),(1.17,.198,2.342),paint,.058)
    box((-.254,.174,.12),(.969,.122,1.922),iron,.043)
    for j in range(7):
        box((-.253,.263,.12+(j-3)*.252),(.831,.139,.124),nick,.021,(-.37,0,0))
    for j in range(3):
        box((.219,.253,.12+(j-1)*.617),(.093,.117,.485),tail,.016)
    for z in (-.932,1.178):
        for x in (-.707,.158):
            rod((x,.151,z),(x,.194,z),.033,steel,6)
    # Service stacks rise behind the two rear corners.
    rod((-.164,-.67,-.62),(-.164,-.67,1.887),.115,iron,20)
    for z in (.38,.95,1.66,1.879):
        rod((-.164,-.67,z),(-.164,-.67,z+.087),.133,steel,20)
    rod((-.164,-.67,1.962),(-.164,-.67,1.975),.084,soot,20)
    write_mesh('vents')
    for j in range(6):
        box(((j-2.5)*.237,0,0),(.138,.049,.373),accent,.012,(0,-.37,0))
    write_mesh('chevron')
    for j in range(3):
        rod((0,-.75,(j-1)*.418),(0,.75,(j-1)*.418),.143,rust,16)
    # Keep clamps and handrails with each six-cell truss section so a
    # missing section leaves a complete gap in the service lines.
    for j in range(3):
        ring((0, .319, (j - 1) * .418), (0, 1, 0), .145, .024, iron, 16)
        for x in (-.148,.148):
            box((x,.319,(j-1)*.418),(.079,.097,.119),steel,.012)
            rod((x,.319,(j-1)*.418),(x*1.31,.319,(j-1)*.418),.037,nick,6)
    rod((0, .319, -.418), (0, .319, 1.021), .046, iron, 12)
    rod((0, -.75, 1.021), (0, .75, 1.021), .035, iron, 12)
    for x in (-.158, .158):
        beam((x,-.56,-.617),(x,.457,.658),.072,iron,.085,.009)
        rod((x,-.6,.651),(x,.595,.651),.039,steel,10)
        for z in (-.55,.538):
            rod((x,.323,z),(x*1.23,.323,z),.062,brass,6)
    write_mesh('pipes')

    # A visible pulse and charge scale at the actual nozzle. Never bake a
    # permanent flame into a parked or damaged fitting.
    for r, h, color in ((.169, .478, dial), (.099, .721, beacon)):
        rod((0, 0, 0), (0, h, 0), r, color, 16, .009)
    write_mesh('flare')
    box((0, 0, 0), (.144, .034, .037), beacon, .005)
    write_mesh('charge')


if __name__ == '__main__':
    for index, plan in enumerate(plans()):
        print(index, len(plan), layout.validate(plan))
        for block in plan:
            i, x, y, z, w, d, h, q, _ = block
            a, b, c = sizes[i]
            assert (w, d, h) == ((b, a, c) if q % 2 else (a, b, c))
            if i in supports or i in (7, 8, 17, 18, 22, 23):
                layout.validate([p for p in plan if p != block])
