"""Orison at ebb, The Tide Choir. The oldest crowns face the incoming swell.

The first breath rings through the perforated lips. A red valve folds out of
each pipe as the last water finds its way back to the violet sea.
"""
from math import cos, sin, pi, sqrt
from random import Random

from studio import at, beam, box, mesh, rod, V
import crew

VIEWS = [
    ((6, -14, 7.4), (.4, 24, 7.35), 26),
    ((-4, 10, 3.1), (4, 23, 7.8), 20),
    ((-22, -7, 20), (5, 35, 4.45), 26),
]
SUN = (-.68, -.55, .77)
SKY = ('ffc5a5', '4265ad', 'fff3c1')
FOG = 83
TAU = 2*pi
ROCK = ('252639', '363047', '36334e', '484666', '47415b', '2d364c')
CRUST = ('82839a', '766782', '89748a', '9e8294', '736986')
ROAD = ('b39090', 'b8979d', 'c6a199', 'b0989c', 'ad9397')
TIDE = ('463888', '504291', '56429b', '5d4ca1', '57509b')
GLOW = '+75fff1'
WINE, PITH, RED, HOT, PEACH, BONE = '3a1939', '852446', 'd12b42', 'ff5933', 'ff9a61', 'ffe3a3'


def pipe(points, widths, color, sides=8, flat=1):
    """Sweep a hollow ribbon or a solid quill through a chain of centres."""
    p = list(map(V, points))
    knots, faces = [], []
    right = V((1, 0, 0))
    for i, centre in enumerate(p):
        d = (p[min(i+1, len(p)-1)] - p[max(i-1, 0)]).normalized()
        across = d.cross(right)
        if across.length < .001:
            across = d.cross(V((0, 1, 0)))
        across.normalize()
        right = across.cross(d).normalized()
        for j in range(sides):
            a = TAU*j/sides
            knots.append(centre + widths[i]*(cos(a)*right + sin(a)*flat*across))
            if i:
                u, v = (i-1)*sides+j, (i-1)*sides+(j+1)%sides
                faces.append((u, v, v+sides, u+sides))
    faces.extend([tuple(reversed(range(sides))), tuple(range(len(knots)-sides, len(knots)))])
    mesh(knots, faces, color)


def siphon(rng, hero, open_lip):
    # A weight-bearing hook of fused hoses. Each hose splits into a root just
    # below high water. The nacre bands record that line even at low tide.
    def spine(t):
        return V((-2.5*sin(t*4.7)-.6*t, 2.4*sin(t*pi), -.6+11.1*t))
    steps = 22 if hero else 13
    scales = Random(620)
    for i in range(9):
        a = i*TAU/9
        section, sizes = [], []
        for j in range(steps+1):
            t = j/steps
            f = a+.97*sin(t*3)
            radius = .83+.47*t+4.8*(1-t)**12+.28*sin(t*13)
            section.append(spine(t) + V((cos(f)*radius, sin(f)*radius, .15*sin(a))))
            sizes.append(.44+.14*sin(3*t)**2+.28*t**6+.046*cos(j*2.1+i))
        pipe(section, sizes, (PITH, '632243', '50304b', WINE)[i%4])
        if hero:
            for j in range(1, steps, 2):
                rod(section[j], section[j].lerp(section[j+1], .19),
                    sizes[j]*1.045, '47bcb6' if j == 3 else PITH, 9)
            # Shingled scales split apart down the growth seam. Some have
            # lost their red enamel, exposing brine-filled pores below.
            for j in range(1, steps):
                base, end = section[j], section[j+1]
                radius = sizes[j]
                up = (end-base).normalized()
                out = (base-spine(j/steps)).normalized()
                across = up.cross(out).normalized()
                normal = across.cross(up).normalized()
                for side in (-1,1):
                    p = base + normal*(radius*.97) + across*(side*radius*.27)
                    q = p+up*scales.uniform(.21,.49)+across*(side*.115)+normal*.09
                    tip = q+normal*.08+up*.14
                    shade = scales.choice((PITH, '972b42', '70233c', RED, 'b73744'))
                    beam(p,q,.215,shade,.11)
                    beam(q,tip,.148,PEACH if j%5==0 else HOT,.059)
                    if scales.random()<.32:
                        beam(p,p+normal*.093,.071,GLOW if j%3==0 else BONE)
    # Bell plane tipped toward the ocean. Long dorsal lobes and small bottom
    # teeth give a broken horseshoe of light around the resonant cavity.
    with at(spine(1), (1.00, 0, 0)):
        count = 15
        def whorl(a, t):
            f = a + .42*(1-t)**2
            high = (.5+.5*sin(a))**2
            ridge = .5+.5*cos(count*a)
            stretch = .29 + .71*open_lip
            r = .71 + t*stretch*(3.28 + high*1.01 + .82*ridge*t**4)
            depth = -1.94 + t**.58*2.65 + 1.12*t**5 + .36*ridge*t**1.5
            return V((cos(f)*r*1.16, sin(f)*r, depth + (1-open_lip)*2.7*t*t))
        n = count*(8 if hero else 4)
        # The walls are pleats, alternating dark ribs, luminous wet flesh
        # and a sharply contrasting rolled rim.
        grades = (WINE, PITH, RED, HOT, RED, HOT, PEACH, BONE)
        for j, c in enumerate(grades):
            for i in range(n):
                a, b = i*TAU/n, (i+1)*TAU/n
                lo, hi = (j/8)**1.4, ((j+1)/8)**1.4
                tint = (WINE if j<5 else RED) if cos(count*(a+b)*.5)<-.66 else c
                mesh([whorl(a,lo), whorl(a,hi), whorl(b,hi), whorl(b,lo)], [(0,1,2,3)], tint)
        rod((0,0,-2.34),(0,0,-1.85), .75, '150e26', 28)
        for i in range(count):
            a = i*TAU/count
            along = V((cos(a),sin(a),0))
            side = V((-sin(a),cos(a),0))
            up = V((0,0,1))
            lobe = whorl(a,1)
            h = (.5+.5*sin(a))**1.6
            length = (.95 + 2.25*h)*rng.uniform(.82,1.17)
            # Each rib continues past the lip, curls back and splits into
            # two points. Porcelain windows show the air rising in the pipe.
            rib = [whorl(a,t/9) + up*.08 for t in range(10)]
            pipe(rib, [.065+.138*t/9 for t in range(10)], PEACH if i%3 else BONE, 6)
            shoot = [lobe + along*(length*sin(1.93*t)) + side*(t*t*.87)
                     + up*(.14+length*(t*.55-t*t*1.35)) for t in [j/10 for j in range(11)]]
            pipe(shoot, [.27+.19*sin(pi*j/10)-.235*(j/10)**3 for j in range(11)],
                 HOT if i%3 else RED, 8)
            if hero:
                pipe([p + up*(.21*(1-j/9)) - side*.15 for j,p in enumerate(shoot[:9])],
                     [.092]*8+[.02], PEACH, 5)
                for j in (1,3,5):
                    p = shoot[j]+up*.3
                    rod(p,p+up*.08,.14,WINE,10)
                    rod(p+up*.081,p+up*.096,.087,GLOW,9)
                for j in range(12):
                    t = scales.uniform(.32,.98)
                    f = a + scales.choice((-.088,.076))*scales.uniform(.6,1.6)
                    p = whorl(f,t) + up*.066
                    q = whorl(f,t+.043) + up*.066
                    beam(p,q,scales.uniform(.025,.082),scales.choice((BONE,PEACH,PITH)),.026)
            tip = whorl(a,.34)
            rod(tip-up*.01,tip+up*.31,.143,WINE,9)
            rod(tip+up*.311,tip+up*.32,.103,GLOW,9)
            # Overflow comb. Thin threads of brine hang vertically in world
            # space even where the lower edge points toward the camera.
            if sin(a)<-.17:
                down = V((0,-sin(1.),-cos(1.)))
                for j in range(4 if hero else 2):
                    p = shoot[3]+side*(j-1.5)*.14
                    q = p+down*rng.uniform(1.9,4.6)*open_lip
                    rod(p,q,.048, '56b1cf' if j%2 else '+72e2ff', 5, .014)
                    for k in range(3):
                        r = q + down*rng.uniform(.16,1.4)*open_lip
                        rod(r,r+down*.14,.035,GLOW,5)
        # Nested hollow reeds prevent a single radial pupil.
        for i in range(7):
            a = TAU*i/7
            p = V((cos(a)*.44,sin(a)*.44,-1.85))
            q = p+V((.19*cos(a),.19*sin(a),2.97+.36*cos(3*a)))
            rod(p,q,.16,PEACH,9,.23)
            rod(q,q+V((0,0,.03)),.175,WINE,9)
            rod(q+V((0,0,.031)),q+V((0,0,.04)),.093,GLOW,8)


def build(variant=0):
    rng = Random(6047)
    pick, rand = rng.choice, rng.uniform
    # A shallow violet flood with travelling bars of reflected light.
    level = 2.71 if variant else 0.
    box((0,95,level-.35),(450,300,.7),'534691')
    def ripple(x,y,z,w,d,tint):
        z += level
        mesh([(x-w,y-d,z),(x+w,y-d,z),(x+w,y+d,z),(x-w,y+d,z)],
             [(0,1,2,3)],tint)
    for _ in range(3450):
        x, y = rand(-46,55), rand(-3,83)
        ripple(x,y,rand(.01,.036),rand(.14,2.53),rand(.026,.29),
               pick(TIDE if rng.random()<.79 else ('9e92cf','97cee0','877bc9')))
    # A belt of pearl foam marks the refill line of every siphon.
    for x,y,s in [(7.8,23,1),(-12,30,.73),(14,45,.85),(-26,29,1.25),
                  (8.1,8.4,.38),(-8,9,.36)]:
        for i in range(79):
            a = TAU*i/79
            for j in range(4):
                r = s*((5.6,6.4,7.4,9.2)[j]+.31*cos(6*a)+rand(-.14,.14))
                px, py = x+r*cos(a), y+r*sin(a)
                ripple(px,py,rand(.04,.056),s*rand(.25,.82),s*rand(.11,.27),
                       pick(('4268a7','4172ac','4099ba','6879af')))
                if rng.random()<.76:
                    ripple(px,py,rand(.06,.083),s*rand(.08,.53),rand(.018,.075),
                           pick(('86ced5','a9e6ed','b0dbe5',GLOW)))
    for _ in range(860):
        ripple(rand(-20,28),rand(-2,24),.085,rand(.023,.39),rand(.012,.053),
               pick(('ffcfbc','cbc8ff','8ebcf3','a0d4ee')))
    # At ebb the retreating water leaves a ribbon of pale salt that can be
    # followed into the big arch. Keep a clear vehicle width across the top.
    def road(y):
        return -1-4*sin((y-5)*.172)+1.8*cos((y+8)*.1)
    def deck(y):
        return 1.16+.65*cos((y-4)*.175)+.28*sin(y*.31)+.035*y
    for i in range(137):
        y = -8+.68*i
        x, z = road(y), round(deck(y)*12)/12
        for j in range(-5,6):
            edge = abs(j)==5
            h = z-rand(.04,.29) if edge else z
            box((x+.62*j,y,h/2-.34),(.64,.714,h+.68),pick(CRUST if edge else ROAD))
        for side in (-1,1):
            for j in range(2):
                w = rand(.65,1.05)
                h = max(.13,z*(1-.25*j)+rand(-.6,.15))
                p = (x+side*(3.42+j*.78),y)
                box((*p,h/2-.17),(w,.76,h+.34),pick(ROCK))
                box((*p,h),(w+.028,.77,rand(.07,.24)),pick(CRUST))
                if j and y<47:
                    for k in range(3):
                        box((p[0]+side*.51,y+rand(-.29,.29),h*rand(.22,.87)),
                            (rand(.16,.42),rand(.16,.47),rand(.09,.27)),pick(CRUST+ROCK))
            for _ in range(5):
                w = rand(.03,.25)
                box((x+side*rand(.8,2.7), y+rand(-.26,.26), z+.03),
                    (w,w*.7,w*.49),pick(CRUST+ROAD))
    with at((road(5.6)-.84,5.6,round(deck(5.6)*12)/12), (0,0,pi-.2)):
        crew.suit()
    # Organ basalt with divergent column heights. A bleached high-water
    # seam, wet violet bottoms and cooler upper crust repeat across islands.
    def island(x,y,rx,ry,height,step):
        for i in range(-int(rx/step),int(rx/step)+1):
            for j in range(-int(ry/step),int(ry/step)+1):
                d = (i*step/rx)**2+(j*step/ry)**2
                if d>rand(.87,1.12): continue
                px, py = x+i*step,y+j*step
                z = max(.25,height*(.16+.84*max(0,1-d)**.58)*rand(.72,1.06))
                w = step*rand(.98,1.07)
                box((px,py,z*.5-.21),(w,w,z+.42),pick(ROCK))
                box((px,py,z),(w+.021,w+.021,rand(.1,.35)),pick(CRUST))
                if d>.55 and z>1.35:
                    box((px,py,1.11),(w+.046,w+.046,rand(.04,.36)),pick(('509496','477880','679a9e')))
                if z>2 and d>.3:
                    # Fissures follow related planes across neighbouring
                    # columns. Shorter teeth crumble away along the shore.
                    band = 1.1+.37*sin(px*.51)+.22*sin(py*.81)
                    for k in range(1, 7):
                        hh = band + k*max(1.08, height*.133) + .18*cos(i+j)
                        if hh>z: break
                        lip = rand(.09,.37)
                        box((px,py,hh),(w+lip,w+lip,rand(.24,.73)),pick(ROCK))
                        if rng.random()<.48:
                            box((px+rand(-.32,.32),py-w*.56,hh+.34),
                                (rand(.23,.69),.25,rand(.09,.48)),pick(CRUST))
                    if d>.67:
                        for k in range(3):
                            h = rand(.13,1.62)
                            box((px+rand(-.47,.47),py-w*.58,z-h/2),
                                (w*rand(.12,.46),.32,h),pick(CRUST+ROCK))
    for x,y,rx,ry,h,s in [
        (-19,11,5,7,5,.88),(-37,21,9,10,18,1.58),(23,5,5,4,2.8,.93),
        (30,32,6,12,7,1.34),(-22,44,7,6,9,1.57),(-37,56,8,11,27,1.9),
        (42,67,8,16,22,2.1),(-21,73,9,11,19,1.91),(27,84,9,11,14,2.18)]:
        island(x,y,rx,ry,h,s)
    # Broken offshore stacks leave a clear eastern horizon.
    for i in range(41):
        x = 5*(i-17)
        if -18<x<9 or 36<x<74: continue
        z = rand(6,17)+22*max(0,cos(i*.68))
        y = rand(109,164)
        for j in range(11):
            h = z*rand(.51,1.13)
            box((x+rand(-5,5),y+rand(-7,7),h/2-.6),
                (rand(1.9,4.8),rand(2.6,5),h+1.2),pick(ROCK))
    # Successive petrified siphons. The last arches lean over a lagoon.
    # Parts of the lower lip have fallen away. Brine pours off the scars.
    for k in range(3):
        for i in range(-31,32):
            a = i/31
            z = (23-3*k)*sqrt(1.013-a*a)*(1-.38*a)+.67*cos(i*.54)
            w = 1.08+abs(a)**7*2.6
            x,y = -5+a*18+k*2.9, 73+5*k+sin(a*2)*3
            h = 2.27+rand(.4,1.91)+6*abs(a)**6
            box((x,y,z),(w,3.22,h),pick(ROCK))
            box((x,y,z+h*.5),(w,3.4,rand(.16,1.17)),pick(CRUST))
            for _ in range(3):
                box((x+rand(-.55,.55),y-1.7,z+rand(-1.65,.73)),
                    (rand(.41,.81),.73,rand(.26,1.18)),pick(ROCK+CRUST))
            if k==0 and i in (-19,-18,-15,-10,14,15):
                for _ in range(5):
                    box((x+rand(-.49,.49),y+rand(-1.4,0),z*.47),
                        (rand(.09,.21),.13,z*.96),pick(('79e0dc','7394be','a4c6e6')))
    # Salt-fruit. Clumps gather along the last splash line.
    for _ in range(124):
        y = rand(-1,46)
        x = road(y)+pick((-1,1))*rand(3.68,6.8)
        h = rand(.39,1.78)
        for j in range(8):
            a = j*2.4
            p = V((x,y,-.1))
            q = p+V((cos(a)*.62,sin(a)*.62,h*rand(.56,1.7)))
            beam(p,q,.17,pick((RED,WINE,HOT)))
            box(q,(.17,.17,.33),pick((HOT,PEACH,RED,GLOW)))
    for i,(x,y,s,turn) in enumerate([
        (7.8,23,1,-.28),(-12,30,.73,.76),(-26,29,1.25,.95),
        (22,51,.36,-1.33),(14,45,.85,-.98),(-15,58,.43,.7),
        (8.1,8.4,.21,-.74),(-8,9,.16,.75),(58,79,1.48,-.92)]):
        with at((x,y,0),(0,0,turn),s):
            siphon(rng, i<2, .08 if variant else 1)
