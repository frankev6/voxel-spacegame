"""Last Tide | Orison. The sea rose faster than the evacuation timetable."""
from math import pi, sin, cos, sqrt
from random import Random

from studio import at, box, beam, mesh, rod
import crew
import choir

# The lower tide mark on the ship repeats on the submerged boarding bridges.
VIEWS = [((-53, -113, 9.45), (-8, 0, 37), 23.6),
         ((46, -76, 23), (-6, 0, 29), 25),
         ((36.6, -24.54, 3.09), (30.58, -21.79, 2.87), 21)]
SUN = (-.93, -.22, .44)
SKY = ('ffba86', '455578', 'ffe8ba')
FOG = 212
shell, salt, tin = 'dbc69c', 'fff1ca', 'a49078'
iron, coal, patina, alloy = '253648', '181833', '447c85', '7ca6ac'
rust, orange, red, stripe = '764031', 'ee542a', 'a44029', 'df9f47'
rock = ('413552', '524564', '383451', '655478', '635479')
bloom = ('682440', 'b52b37', 'd6372c', '932230', 'e85035')
blue, wake = '+76fff4', '8bf1de'
rng = Random()
pick, rand = rng.choice, rng.uniform


def drum(z, top, r, c, end=None, n=56):
    rod((0, 0, z), (0, 0, top), r, c, n, end)


def truss(a, b, w, c, cross=False):
    beam(a, b, w, c)
    if cross:
        beam((a[0], a[1], b[2]), (b[0], b[1], a[2]), w*.68, iron)


def hose(a, b, sag, thick, c):
    p = a
    for i in range(1, 19):
        t = i / 18
        x, y, z = (u*(1-t) + v*t for u, v in zip(a, b))
        q = (x, y, z-4*sag*t*(1-t))
        rod(p, q, thick, c, 7)
        p = q


def skirt(profile, depth, c):
    # Extruded stepped fin, profile wound counterclockwise in local XZ.
    n = len(profile)
    vs = [(x, y, z) for y in (-depth, depth) for x, z in profile]
    fs = [tuple(range(n)), tuple(reversed(range(n, 2*n)))]
    fs.extend((i, i+n, (i+1)%n+n, (i+1)%n) for i in range(n))
    mesh(vs, fs, c)


def weather(r, bottom, top, count, colors):
    for _ in range(count):
        with at(rot=(0, 0, rand(0, 2*pi))):
            length = rand(.12, .35)**2 * (top-bottom)*2
            z = rand(bottom+length, top)
            box((r-.015, 0, z-.5*length), (.055, rand(.07, .4), length), pick(colors))


def plating(z, height, r, c, width, depth=.17):
    # Thin ceramic with a rolled fastener and a salt line down its trailing edge.
    box((r, 0, z), (depth, width, height), c)
    if rand(0, 1) < .63:
        mark = pick((rust, '603c39', '987059', tin))
        box((r+depth*.5, width*.31, z+height*.4), (.053, .19, .18), mark)
        size = height*rand(.24, .83)
        box((r+depth*.5, width*.31, z+height*.4-size*.5), (.039, rand(.054, .17), size), mark)


def fracture():
    drum(20, 49, 7.61, '302535')
    for i in range(32):
        with at(rot=(0, 0, -1.98+i*pi/16)):
            box((7.86, 0, 34), (.38, .16, 28), alloy)
            for j in range(7):
                z = 22+j*4
                missing = ((i-j) % 32 in (30, 31, 0, 1, 2) and j in (2, 3, 4, 5)
                           or (i-2*j) % 32 in (15, 16) or (i+j) % 17 == 3)
                if missing:
                    for k in (-.6, -.11, .47):
                        box((7.76, k, z), (.18, rand(.08, .36), 3.95), pick((rust, iron, patina)))
                    box((7.97, 0, z-1.71), (.39, 1.71, .37), tin)
                    if i%2==1:
                        beam((8, -.76, z-1.62), (8, .76, z+1.92), .14, patina)
                    if (i+j)%4 == 0:
                        box((8.01, .23, z+.3), (.23, .6, .14), blue)
                    if (i+j)%3==0:
                        with at((8.13, 0, z+1.9), (0, -.72, .11)):
                            plating(-1.4, 2.8, 0, tin, 1.5)
                else:
                    plating(z, 3.93, 8.09, pick((shell, shell, shell, 'd4b589', tin, 'bc9f81')), 1.56)
    for z in (24, 32, 36, 44, 48):
        drum(z-.17, z+.12, 7.97, rust)
    # Split-open inspection gallery. Suspended looms pull away from the shell.
    for i in range(9):
        hose((1+i*.47, -8.52, 43.7), (rand(5, 10), -7.63, rand(27, 37)),
             rand(2, 8), rand(.068, .16), pick((coal, iron, rust)))


def launch():
    # Ceramic body, recessed black observatory band and tall brass lightning tip.
    drum(12, 20, 9.4, iron, 8.2)
    fracture()
    drum(49, 55, 8.25, rust, 7.3)
    drum(55, 59, 7.25, iron)
    drum(59, 65, 7.1, salt, 6.9)
    for a, b, r, s, c in [(65, 69, 6.9, 6.4, salt), (69, 73, 6.4, 5.5, shell),
                           (73, 77, 5.5, 4, shell), (77, 80, 4, 2.3, red),
                           (80, 83, 2.3, .45, orange), (83, 88, .32, .065, stripe)]:
        drum(a, b, r, c, s)
    for z, r, c, h in [(18, 8.8, rust, .8), (24, 8.25, tin, .4), (37, 8.29, patina, .22),
                        (47, 8.27, red, .55), (49, 8.35, orange, .3), (54.7, 7.6, stripe, .3),
                        (59, 7.39, shell, .6), (64, 7.2, tin, .2), (69, 6.54, red, .35)]:
        drum(z, z+h, r, c)
    for i in range(32):
        with at(rot=(0, 0, i*pi/16)):
            box((7.24, 0, 57.3), (.38, 1.14, 1.51), coal)
            box((7.44, 0, 57.47), (.09, .91, .63), blue if i in (20, 21, 25) else patina)
            box((7.34, 0, 55.61), (.42, 1.15, .26), alloy)
            if i % 4 == 0:
                box((8.16, 0, 33.3), (.46, .8, 27), tin)
                box((8.42, 0, 34), (.09, .18, 25), rust)
                for z in (25, 32, 37, 46):
                    box((8.46, 0, z), (.23, 1.08, .49), patina)
            box((8.1, 0, 21.75), (.49, .62, 4.4), iron if i%3 else tin)
            box((7.08, 0, 61), (.36, .45, 1.5), red if i%4 else tin)
    # Oxidation from the split seams follows the curvature of the nose.
    for i in range(170):
        with at(rot=(0, 0, rand(0, 2*pi))):
            lo, hi, outer, inner = pick(((65, 69, 6.9, 6.4), (69, 73, 6.4, 5.5),
                                         (73, 77, 5.5, 4), (49, 55, 8.25, 7.3)))
            f = rand(.08, 1)
            beam((inner, 0, hi), (inner+f*(outer-inner), 0, hi-f*(hi-lo)),
                 rand(.06, .31), pick((rust, '9b6a50', tin, 'd5af81')), .086)
    # Open diamond insignia with the lower point washed away.
    with at(rot=(0, 0, -2.14)):
        for i in range(7):
            for side in (-1, 1):
                with at(rot=(0, 0, side*(3-abs(i-3))*.082)):
                    box((8.24, 0, 39.2+i*.87), (.12, .67, .89), rust if i else tin)
    for j in range(4):
        with at(rot=(0, 0, j*pi/2-1.19)):
            skirt([(7, 11), (17, 7), (17, 14), (14, 21), (12, 22), (8, 31)], 1.05, red)
            skirt([(14, 8), (17.3, 6), (17.3, 13.9), (14, 19)], 1.18, rust)
            box((16.4, 0, 6.3), (3.3, 3, .87), iron)
            with at((9.64, 0, 0)):
                drum(9, 14, 3.1, iron, 1.85, 36)
                drum(14, 17, 2.2, patina, 3.48, 36)
                drum(17, 33, 3.35, '583232' if j else coal, n=36)
                if j:
                    drum(33, 37, 3.5, tin, 3, 36)
                    drum(37, 42, 3, shell, .7, 36)
                    drum(42, 43, .7, rust, .09, 36)
                else:
                    drum(33, 36, 2.58, iron, 1.36)
                    drum(36, 36.6, 1.32, stripe)
                    for t in range(12):
                        with at((0, 0, 34), (0, rand(-.16, .16), t*pi/6)):
                            box((3, 0, 0), (.13, .47, rand(1, 8)), pick((iron, rust)))
                for t in range(18):
                    with at(rot=(0, 0, t*pi/9)):
                        for k in range(4):
                            if not j and 10<t<17 and k>0:
                                continue
                            plating(19+k*4, 3.89, 3.39, pick((rust, red, '9b513b', '89332a', tin)), 1.17)
                for z, c in [(10, patina), (16.9, stripe), (18, iron), (29, salt),
                             (31, tin), (32.5, iron)]:
                    drum(z, z+.45, 3.6 if z>11 else 3.12, c, n=36)
                weather(3.48, 18, 32, 72, (rust, 'a04f37', tin))
                for i in range(12):
                    with at(rot=(0, 0, i*pi/6)):
                        box((3.45, 0, 20.3), (.25, .46, 3.3), iron)
                        box((3.43, 0, 26.2), (.29, .29, 7), tin if i%3 else red)


def growth(x, y, z, scale, fall=False):
    # Wind-raked mats and pendulous roots from a mature siphon.
    with at((x, y, z), (0, 0, rand(-.45, .45)), scale):
        if fall:
            if rand(0, 1) < .38:
                return
            for _ in range(4):
                a = rand(-.63, .63)
                t = rand(.44, 2.94)
                box((a, 0, 0), (.39, .51, .28), pick(bloom[:3]))
                beam((a, 0, 0), (a+.12, -.23, -t), .096, pick(bloom[:3]))
        else:
            box((0, 0, .03), (1.53, .94, .18), pick(('51253e', '67354b', rock[1])))
            for i in range(4):
                a, t = rand(-.67, .67), rand(.29, 1.31)
                beam((a, 0, .03), (a+.32, -.12, .33*t), .19, pick(bloom), .34)
                if t>.91:
                    beam((a+.32, -.12, .33*t), (a+.61, -.12, .24), .089, pick(bloom))


def tower(x, y, count, hand):
    with at((x, y, 0)):
        box((0, 0, 1.4), (13, 14, 8), rock[1])
        for i in range(count):
            # Upper stages folded back against the last intact landing.
            with at((0, 0, 47), (0, -.49 if i>=7 else 0, 0)):
                z = -42 + i*6
                top = i == count-1
                for a in range(4):
                    with at(rot=(0, 0, a*pi/2)):
                        box((4, 4, z+3), (.78, .78, 6), rust if i%4 else patina)
                        box((4, 0, z), (1, 9, .71), iron)
                        box((4.5, 0, z+.21), (.19, 9, .22), stripe if i%3==0 else rust)
                        if not top or a!=2:
                            truss((4, -4, z), (4, 4, z+6), .42, patina, True)
                        if i%4==1:
                            box((4.46, 0, z+3), (.2, 5.6, 4.6), rust if a%2 else patina)
                            for k in range(5):
                                box((4.61, k-2, z+3), (.19, .15, 4), iron)
                if i%3==2 or top:
                    box((0, 0, z+5.9), (11, 11, .46), rust)
                    for _ in range(5):
                        growth(rand(-5, 5), -5.43, z+5.9, rand(.43, 1.65), True)
                if i in (2, 5, 8):
                    length = abs(x)-6 if i==8 else 10 if i==2 else 7
                    with at((hand*4, 0, z+.55), (0, -.28 if i==5 else 0, 0)):
                        box((hand*length/2, 0, 0), (length, 4, .69), alloy)
                        for side in (-2, 2):
                            beam((0, side, 2.6), (hand*length, side, 2.6), .34, rust)
                            for t in range(0, length-1, 2):
                                truss((hand*t, side, 0), (hand*(t+2), side, 2.6), .22, iron, True)
            if top:
                with at((0, 0, 47), (0, -.49 if count>=7 else 0, 0)):
                    for j in range(3):
                        p = (j*2-2, 1, -42+count*6)
                        rod(p, (p[0], 1, p[2]+6+j*3), .17, iron)
                        box((p[0], 1, p[2]+6+j*3), (.32, .32, .52), orange)
        h = 47+(count-7)*5.29 if count>=7 else 5+count*6
        shift = -11 if count>=7 else 0
        for a in range(6):
            u = shift+rand(-4.1, 1)
            v = -4.2+rand(-.83, .53)
            hose((u, v, h-1), (u+rand(1, 4), v-2.2, h-rand(12, 24)), 3.8, .135, coal)
        for t in (-1, 0, 1):
            hose((shift, -4.42+t*.28, h), (hand*14, -3+t, h*.6), 13+2*t, .22, iron)
        for i in range(8):
            box((-hand*4, -3+i*.86, 10), (.66, .79, 19), pick((rust, patina, alloy)))


def water():
    box((0, 5, -1), (700, 700, 2), '267981')
    for _ in range(1350):
        # Flat glints break into shorter streaks against the base of a wall.
        x, y = rand(-74, 80), rand(-121, 44)
        width = rand(.18, 2.7)
        box((x, y, rand(.006, .029)), (width, rand(.037, .2), .015),
            pick(('428e93', '4e959f', '31848c', '2b727e', wake)), rot=(0, 0, -.32))
    # Broken reflected colour under the ship, with short inshore chop.
    for i in range(220):
        t = rand(0, 1)
        box((-14*t+rand(-8, 8), -13-23*t, .041), (rand(.29, 2.6), rand(.13, .64), .019),
            pick(('3b697b', '406174', '7d6061', '5e5b6a')), rot=(0, 0, -.32))


def reef(x, y, height, size, density):
    # Patches of different grain sizes run down to the high-water line.
    with at((x, y, 0), (0, 0, rand(-.5, .5))):
        for i in range(-4, 5):
            for j in range(-3, 4):
                edge = sqrt((i/4)**2 + (j/3.3)**2)
                if edge > rand(.89, 1.23):
                    continue
                h = max(.065, round((height*(1-edge*.83) + rand(-.4, .4))*4)/4)
                p, q = i*size, j*size
                box((p, q, h*.5-.4), (size+.015, size+.015, h+.8), pick(rock))
                if h < .68:
                    box((p, q, .065), (size+.32, size+.23, .046), pick(('65ccc0', '4eb6b4')))
                for _ in range(2):
                    a, b = p+rand(-.47, .47)*size, q+rand(-.45, .45)*size
                    box((a, b, h), (size*rand(.33, .71), size*rand(.19, .46), rand(.06, .49)),
                        pick(bloom) if rand(0, 1)<density else pick(rock))
                if rand(0, 1) < density*.69:
                    growth(p, q, h, rand(.37, 1.65))


def fossil(x, y, h, w):
    # Uneven, wind-fractured buttresses. Break up the high rectangular skyline.
    with at((x, y, 0), (0, 0, rand(-.63, .59))):
        for i in range(-4, 5):
            u = i*w*.13
            height = h*(1-.14*abs(i))*rand(.71, 1.25)
            v = rand(-w*.29, w*.29)
            for j in range(8):
                a = j/8
                rx = w*(.32-.14*a)
                box((u-.25*height*a, v, (a+.054)*height),
                    (rx, w*(.91-.62*a), .166*height), pick(rock))
                if j%2==0:
                    box((u-.25*height*a, v-w*(.4-.3*a), (a+.044)*height),
                        (rx*1.14, w*.22, .064*height), pick(rock))
        for _ in range(24):
            u, r = rand(-w*.6, w*.6), rand(1, 3.5)
            box((u, -w*.45, r*.87), (r, r*.81, r*2.5), pick(rock))


def bank():
    # Deep violet column beds leave a clear sky through the slot behind the ship.
    for sign in (-1, 1):
        for i in range(9):
            fossil(sign*rand(95, 119), -95+25*i, rand(39, 93), rand(16, 32))
        for i in range(6):
            fossil(sign*(32+18*i), rand(81, 168), 18+i*rand(7, 19), rand(19, 35))
    for x, y, h, w in [(-72, -52, 14, 16), (79, 3, 13, 17),
                        (44, 31, 18, 16), (-53, -2, 17, 13), (-61, 26, 32, 23)]:
        fossil(x, y, h*1.54, w*1.32)
    for x, y, h, size, density in [
            (-59, -89, 6, 2.7, .63), (-31, -95, 4.2, 2.1, .78), (-31, -88, 3, 1.97, .5),
            (-55, -74, 7, 3.8, .65), (-19, -74, 3.6, 2.4, .5), (-4, -62, 4.4, 3.6, .72),
            (-41, -47, 5, 3.6, .44), (-49, -27, 11, 2.8, .58), (-41, -10, 8, 3.1, .32),
            (30, -44, 3, 1.85, .61), (54, -40, 7, 3.6, .54), (30, -4, 6, 2.8, .57),
            (49, 5, 9, 3.5, .51), (14, 24, 5, 4.4, .53), (-10, 23, 5, 4, .65)]:
        reef(x, y, h, size, density)


def steps(x, y, z, length, n):
    for i in range(n):
        box((x, y+length*i, z+i*.23), (3.2, length+.03, .31), tin if i%6 else stripe)
    for side in (-1, 1):
        for rise in (0, 1.13):
            beam((x+side*1.52, y, z+rise),
                 (x+side*1.52, y+n*length, z+rise+n*.23), .15, rust)
        for i in range(0, n, 4):
            box((x+side*1.52, y+length*i, z+.52+i*.23), (.12, .12, 1.2), patina)


def dock():
    # A central void underneath the launch table opens straight to the tide.
    for j in range(12):
        with at(rot=(0, 0, j*pi/6)):
            box((13.6, 0, 5.1), (9.6, 7.5, 1.4), patina)
            box((16.3, 0, 6.05), (3.7, 8.9, .55), tin)
            for i in range(6):
                box((18.45, i*1.16-3, 5.44), (.16, .55, .51), stripe if i%2 else iron)
            if j%3!=2:
                box((14.5, 0, .83), (4.3, 4, 7.14), iron)
                beam((14, 0, 1), (10.1, 0, 11.5), 1.9, rust)
                beam((17.1, 0, 5.5), (10.8, 0, 14), 1.5, patina)
                box((11.3, 0, 11.5), (4, 3.3, 2.4), rust)
                box((11.3, 0, 13), (3.9, 3.3, .67), stripe)
                for s in (-1, 1):
                    rod((12.3, s*1.06, 12), (12.3, s*1.06, 9.7), .37, alloy)
            if j%2:
                for _ in range(6):
                    growth(18.46, rand(-2.9, 2.9), 5.6, rand(.47, 1.55), True)
    # Bent bridge introduces a high alternative to the flooded trench.
    with at((25, 0, 14), (0, 0, .06)):
        for s in (-2, 2):
            beam((s, 0, 0), (s, -18, -11.7), .48, iron)
            for i in range(6):
                a = (s, -3*i, -1.95*i)
                b = (s, -3*i-3, -1.95*i+.23)
                beam(a, b, .31, rust)
                beam(a, (s, a[1], a[2]+2), .24, rust)
                if i<4:
                    beam((s, a[1], a[2]+2), b, .27, patina)
        for i in range(24):
            if i!=14:
                box((0, -i*.75, -i*.4875), (4, .91, .26), tin, rot=(.575, 0, 0))
    tower(-23, 4, 11, 1)
    tower(22, 2, 6, -1)
    for s in (-1, 1):
        hose((-34, 1+s*.5, 67), (-8, -1, 49+s), 4+s, .24, rust if s==1 else coal)
        hose((22, 3+s, 39), (8, 1+s, 31), 7+s, .28, coal)
        hose((22, 4+s, 38), (44, 6+s, 8), 12+s, .18, iron)
    # Fallen section points at the upper access bridge.
    with at((-31, 2, 6), (0, 0, .68)):
        for s in (-2, 2):
            beam((s, 0, 0), (s, -19, -8), .5, patina)
            beam((s, 0, 5), (s, -19, -3), .64, rust)
            for i in range(5):
                beam((s, -4*i, -1.6*i), (s, -4*i-4, -1.6*i+3.4), .61, rust)
                beam((s, -4*i, -1.6*i+5), (s, -4*i-4, -1.6*i-1.6), .41, alloy)
                beam((-2, -4*i, -1.6*i+5), (2, -4*i, -1.6*i+5), .6, patina)


def case(x, y, z, opened=False):
    with at((x, y, z)):
        box((0, 0, .17), (1.64, 1.13, .35), iron)
        for side in (-1, 1):
            box((.77*side, 0, .44), (.14, 1.17, .74), rust)
            box((0, side*.5, .43), (1.5, .14, .64), tin)
        for x in (-.68, -.43, .43, .68):
            box((x, 0, .41), (.086, 1.21, .77), iron)
            box((x, -.63, .47), (.15, .074, .25), rust)
            box((x, -.69, .51), (.113, .066, .092), stripe)
        # Quarantine stamp inset into each case.
        box((0, -.59, .44), (.7, .057, .43), coal)
        for i in range(-2, 3):
            for side in (-1, 1):
                box((side*(2-abs(i))*.07, -.625, .44+i*.07), (.078, .049, .066),
                    '+ff8a39' if opened else orange)
        with at((0, .61, .81), (-1.85 if opened else 0, 0, 0)):
            box((0, -.61, 0), (1.71, 1.23, .137), patina)
            box((0, -.61, -.075), (1.54, 1.03, .073), iron)
            for u in (-.63, .63):
                box((u, -.61, -.12), (.075, .96, .051), stripe)
        if opened:
            # One specimen drawer still has power.
            for s in (-1, 1):
                box((s*.68,0,.81), (.13, .97, .04), '+ffba5c')
                box((s*.33,-.651,.44), (.045, .02, .26), blue)
            # The small specimen is still growing through its transport foam.
            with at((0, 0, .74), (0, .04, .34), .155):
                choir.siphon(Random(77), False, 1)
            for i in range(14):
                a = i*2*pi/14
                width = rand(.02, .08)
                v = cos(a)
                u = sin(a)
                choir.pipe([(0, 0, 1.12), (v*.44, u*.55, .89), (v*1.1, u*.89, .78),
                            (v*1.2, u*1.22, .24), (v*1.5, u*1.48, .08)],
                           [width*2, width*1.4, width, width*.83, width*.5], pick(bloom[:3]))


def departures():
    # Reverse view through the ruined departure hall towards the launch feet.
    with at((30, -21, 0), (0, 0, pi/4)):
        box((0, 0, .27), (25, 9, 1.75), patina)
        for i in range(24):
            box((i-11.5, 0, 1.16), (.98, 8.95, .055), pick((alloy, tin, '768388')))
            box((i-11.5, -4.14, 1.2), (.74, .17, .08), stripe)
            box((i-11.5, -4.53, .91), (.81, .12, .23), iron)
        for i in range(-5, 6):
            if i%2==0:
                for side in (-1, 1):
                    if i==0:
                        continue
                    box((2*i, 4*side, 3.3), (.34, .35, 5.1), iron)
                    box((2*i, 4*side, 1.91), (.55, .52, 1.53), rust)
                    box((2*i, 4*side, 2.11), (.63, .56, .27), tin)
                    beam((2*i, 4*side, 4), (2*i, 1.65*side, 5.82), .28, rust)
            for j in range(2):
                x = i*1.74+j*.87
                if i in (1, -3):
                    continue
                c = pick((tin, red, patina))
                with at((x, 2.43, 1.21), (0, rand(-.08, .08), 0)):
                    box((0, 0, .4), (.81, .68, .17), c)
                    box((0, .34, .83), (.76, .18, .96), c, rot=(-.13, 0, 0))
                    box((0, .26, 1.24), (.63, .12, .088), tin)
                    box((0, 0, .22), (.16, .42, .38), iron)
                    box((.38, 0, .61), (.064, .72, .097), iron)
        for i in range(-6, 6):
            if i not in (0, 1):
                box((2*i, 0, 5.92), (1.96, 9, .4), pick((patina, rust, tin)))
                box((2*i, 0, 5.62), (.22, 9, .43), iron)
            if i in (-1, 0, 2):
                hose((2*i, -4, 5.52), (2*i-2, -1, 5.82), 1.67, .048, iron)
        for v in (-4, 4):
            beam((-11, v, 5.76), (11, v, 5.76), .35, iron)
        for i in range(31):
            growth(rand(-7, 9), -4.16, 5.83, rand(.31, .83), True)
        # The emergency strip runs on along the baggage return.
        box((.1,-4.56,5.51), (4.8,1.18,.23), iron)
        box((.1,-4.56,5.37), (4.52,1.05,.07), '+ffdfad')
        for x in (-5, -2.5, 2.5, 5):
            box((x,-1.99,1.48), (1.4,.09,.049), blue)
        # Empty platform sign. The matching diamond returns on all three cases.
        box((-3.5, .2, 4.33), (4, .42, 1.43), rust)
        box((-3.5, -.035, 4.33), (3.86, .066, 1.31), coal)
        for i in (-1, 1):
            box((-3.5+i*1.41, .19, 5.31), (.08, .22, 1.17), iron)
        for i in range(5):
            for side in (-1, 1):
                box((-4.77+side*(2-abs(i-2))*.173, -.09, 4+i*.17), (.17, .09, .17), stripe)
            for j in range(15):
                if rand(0, 1)<.69:
                    box((-4+j*.155, -.09, 4+i*.17), (.113, .075, .097), blue if i==4 else tin)
        for i in range(-7, 9):
            box((i, -1.29, 1.32), (.95, 1.49, .21), iron)
            box((i, -1.29, 1.45), (.84, 1.46, .1), alloy)
        for x in (-6, -4.1, 3.3, 5.42):
            case(x, -1.29, 1.5)
        case(.64, -2.43, 1.21, True)
        with at((-1.14, -2.94, 1.21), (0, 0, 1.84)):
            crew.suit()
        for i in range(35):
            x, y = rand(-4, 5), rand(-4.37, -.45)
            box((x, y, 1.22), (rand(.08, .27), rand(.071, .31), .044), pick((iron, tin, salt)),
                rot=(0, 0, rand(0, 3)))


def causeway():
    # The lower, dark enamel tide line suggests how far this entire walk floods.
    with at(rot=(0, 0, -.438)):
        for i in range(27):
            y = -122 + i*4
            x = -2.25 + 1.88*cos((i-2)*.29)
            for lane in range(-2, 3):
                if (lane == 2 and 10<i<15) or (lane==-2 and 15<i<18):
                    continue
                u = x+lane*2
                box((u, y, 4.16), (1.97, 3.93, .55), pick(('686267', patina, tin, '608089')))
                if abs(lane)==2:
                    for k in range(4):
                        box((u+lane*.33, y+k-1.5, 4.469), (.6, .93, .09), stripe if k%2 else iron)
                    if i in (0, 7, 9, 15, 20, 25):
                        box((u, y, 5.16), (.4, .48, 1.62), rust)
                        box((u, y, 6), (.4, .46, .23), blue if i in (7, 20) else tin)
                elif abs(lane)==1:
                    box((u-lane*.25, y, 4.456), (.16, 3.98, .07), iron)
                    box((u-lane*.5, y, 4.46), (.14, 3.38, .068), salt)
                    box((u-lane*.24, y-1.61, 4.51), (.43, .32, .07), rust)
                if rand(0, 1)<.44:
                    for _ in range(3):
                        box((u+rand(-1, 1), y+rand(-1, 1), 4.45),
                            (rand(.05, .38), rand(.17, .94), .04), pick((rust, alloy, tin)))
            box((x, y, 3.42), (8.1, 4.8, .91), iron)
            if i%2==0:
                box((x, y, .82), (6, 1.84, 5.1), rock[1])
                for side in (-1, 1):
                    beam((x+side*2.6, y, .2), (x+side*4.8, y, 3.65), .6, rust)
                    box((x+side*4.84, y, 3.58), (.65, 1.13, 1.64), patina)
                    box((x+side*4.84, y, 4.34), (.66, 1.18, .36), red)
            for side in (-1, 1):
                if (i+side)%7 in (0, 1):
                    for t in range(5):
                        u = x+side*rand(4.24, 4.87)
                        scale = rand(.34, 1.18) * (.62 if i in (4, 5, 6, 7) else 1)
                        growth(u, y+rand(-1.86, 1.86), 4.39, scale)
                if i%9==0:
                    for j in range(9):
                        growth(x+side*4.93, y+rand(-1.5, 1.5), 4.3, rand(.6, 1.5), True)
        for s in (-1, 1):
            for x, y in [(-9, -102), (-8, -82), (-9, -69), (-7, -55)]:
                x = x + s*.21
                rod((x, y, 3.21), (x, y+21, 3.21), .26, patina)
                for j in range(5):
                    rod((x, y+j*4, 3.21), (x, y+j*4+.27, 3.21), .31, rust)
            for i in range(12):
                x, y = -1+s*5, -106+i*7
                if i%5 in (0, 2, 4):
                    box((x, y, 5.14), (.2, .19, 1.63), rust)
                    beam((x, y, 5.87), (x, y+5, 5.87-.39*(i%2)), .091, tin)
        steps(-.7, -21.2, 4.33, .52, 9)
        # Flood depth gauges. The sea has erased the bottom two numbers.
        for x, y, h in ((-10.5, -103, 7.34), (5.4, -84, 6.7), (-7.32, -51, 9.4), (5.4, -26, 7.6)):
            box((x, y, h/2), (1, 1.36, h), rust)
            box((x, y, h*.35), (1.4, 1.5, h*.31), iron)
            for i in range(8):
                box((x-.16, y-.718, h-i*.37), (.92 if i%2==0 else .47, .14, .13), salt)
            box((x, y, h), (1.84, 2.15, .37), red)
            box((x, y, h+.26), (.41, .43, .36), orange)
            for t in range(7):
                growth(x+rand(-.94, .94), y-.98, h, rand(.37, 1.38), True)
        # A small baggage conveyor, still full of cases sorted by destination.
        box((-6.9, -90, 4.69), (2.04, 11, .39), iron)
        for i in range(14):
            x, y = -6.9+rand(-.32, .32), -94.7+i*.73
            h = rand(.34, .84)
            box((x, y, 4.86+h/2), (1.09, .68, h), pick((rust, red, tin, patina)))
            for side in (-.32, .32):
                box((x+side, y, 4.86+h/2), (.073, .69, h+.02), coal)
            box((x-.1, y-.36, 5.03), (.28, .061, .14), salt)
            if i%3==2:
                growth(x, y, 4.86+h, rand(.31, .55))
        with at((-2.68, -93.5, 4.47), (0, 0, pi-.15)):
            crew.suit()


def build(variant=0):
    rng.seed(73014+variant)
    water()
    with at(rot=(0, -.078, 0)):
        launch()
    dock()
    with at((24, 2, 22), (.02, .31, -.35), 3.38):
        choir.siphon(Random(5002), False, 1)
    for i in range(14):
        a = pi*2*i/14
        x, y = cos(a), sin(a)
        choir.pipe([(24+4*x, 2+4*y, 29), (24+8*x, 2+8*y, 23),
                    (24+14*x, 2+12*y, 21), (24+16*x, 2+15*y, 12),
                    (24+14*x, 2+16*y, 4), (24+19*x, 2+22*y, -.62)],
                   [1.24, 1.29, .97, .83, .76, .42], pick(('442542', '683447', '883839')))
    for i in range(6):
        hose((-20, -4+i*.6, 54+i), (-11, -6, 41+i), 3+i*2, .21, iron)
    for i in range(21):
        x = rand(-35, -22)
        y = rand(-14, -9)
        beam((x, y, .15), (x+rand(-8, 8), y+rand(-3, 3), rand(2, 13)), .55, pick((rust, iron)))
    departures()
    causeway()
    bank()
