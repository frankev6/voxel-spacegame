"""Alternate anatomies of the Forge. Draw from reveals.py inside Blender."""
from __main__ import *

# Glazed red chitin, flexible dark tissue, keratin, receding rows of sensory
# pores. Match the rolled rims of the suit without putting a suit on the animal.
oxide, maroon, flex, bone, lip = '913321', '481a23', '23162a', 'e7d3a3', 'af6843'
pearl, hot, gold, pit = 'ffeab9', '+ff3a0b', '+ff8e32', '100f20'
rim = '754236'


def squircle(v, e):
    return math.copysign(abs(v)**e, v)


def horn(points, widths, c, ratio=.75, exponent=.58, sides=16, axis=(0,1,0)):
    # A continuous tapered sweep with a rounded rectangular section. Carry
    # the frame forward to keep the inner and outer ridges from twisting.
    points = list(map(V, points))
    verts, faces = [], []
    side = V(axis)
    for i,(p,w) in enumerate(zip(points,widths)):
        tangent=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
        if abs(tangent.dot(side))>.995:
            side=tangent.orthogonal()
        normal=tangent.cross(side).normalized()
        side=normal.cross(tangent).normalized()
        for j in range(sides):
            a=j*2*pi/sides
            verts.append(p+w*(side*ratio*squircle(cos(a),exponent)+normal*squircle(sin(a),exponent)))
            if i:
                k=(i-1)*sides+j
                n=(i-1)*sides+(j+1)%sides
                faces.append((k,n,n+sides,k+sides))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple(range(len(verts)-sides,len(verts))))
    mesh(verts,faces,c)


def arc(p,b,q,r,c,tip=.018,flat=.76,e=.54,n=15,axis=(0,1,0)):
    p,b,q=map(V,(p,b,q))
    curve=[]; radii=[]
    for i in range(n+1):
        a=i/n
        curve.append(p.lerp(b,a).lerp(b.lerp(q,a),a))
        radii.append(tip+(r-tip)*(1-a**1.45))
    horn(curve,radii,c,flat,e,16,axis)


def hide_surface(key):
    m=surface(key)
    if key not in (bone,lip,oxide,maroon,flex,rim,pit):
        return m
    t=m.node_tree
    g.tuse(t)
    bsdf=t.nodes.get('Principled BSDF')
    base=bsdf.inputs["Base Color"]
    p=g.node("NewGeometry").outputs["Position"]
    # Scale wear with the organism. Coarse iron glaze breaks along growth
    # lines, baring flecks of the lighter mineral underneath.
    crust=g.noise(g.vmul(p,(.89,1.45,1.81)),.67,5)
    grain=g.noise(p,4.65,4)
    scratches=g.noise(g.vmul(p,(.75,.93,8.49)),1.31,3)
    mask=g.add(g.mul(grain,.43),g.add(g.mul(crust,.29),g.mul(scratches,.28)))
    col=g.prod(base.links[0].from_socket,g.ramp(mask,[(.32,'3a3244'),(.44,'756370'),(.48,'b8b6bb'),(.56,'fff6e6')]))
    mark=g.remap(mask,.585,.602)
    col=g.mix(col,'74462b' if key==bone else 'b97951',g.mul(mark,.66))
    col=g.mix(col,'27202e',g.mul(g.remap(g.add(g.mul(crust,.55),g.mul(grain,.45)),.59,.637),.68))
    g.feed(g.mix(base.links[0].from_socket,col,.74),base)
    bump=g.node("Bump")
    g.feed(.31,bump.inputs['Strength'])
    g.feed(.17,bump.inputs['Distance'])
    g.feed(mask,bump.inputs['Height'])
    g.feed(bump.outputs[0],bsdf.inputs["Normal"])
    g.feed(.28,bsdf.inputs['Metallic'])
    return m


def dome(p,size,c,rot=(0,0,0),e=.34):
    # Helmet-like continuous volume with a soft return at the lip.
    w,d,h=(x*.5 for x in size)
    with at(p,rot):
        a=[-pi/2+.025+(pi-.05)*i/16 for i in range(17)]
        horn([(0,d*squircle(sin(t),e),0) for t in a],
             [w*cos(t)**e for t in a],c,h/w,e,24,(0,0,1))


def tendon(a,b,r,c=flex):
    a,b=V(a),V(b)
    rod(a,b,r*.83,c,20)
    for j in range(6):
        k=j/6
        rod(a.lerp(b,k),a.lerp(b,k+.12),r*(.92+.09*sin(k*pi)),c if j%2 else maroon,24)


def colony(p,r,n=12):
    # Tiny calcareous tube colonies take shelter in the seam. Keep open
    # mouths dark so the secondary detail never competes with the gaze.
    for i in range(n):
        k=rand(.12,.37)*r
        a=V(p)+V((rand(-r,r),0,rand(-.46,.46)*r))
        b=a+V((rand(-.31,.31),-1.73,rand(-.49,.49)))*k
        rod(a,b,k,pick([lip,rim,bone]),9,.71*k)
        rod(b,b+V((0,-.04*k,0)),.53*k,flex,10)


def pore(p,r,glow=gold):
    # The Diver's circular helmet ports suggested an orbit inside two
    # continuous rims. A shaded lid leaves only a slit exposed.
    with at(p):
        for i in range(13):
            a=2*pi*i/13
            box((r*1.16*cos(a),-.20*r,r*1.16*sin(a)),(.22*r,.20*r,.18*r),rim,.018,(0,-a,0))
        for y,rad,col in [(0,1.28,maroon),(-.19,1.14,lip),(-.31,1.04,pit),(-.47,.81,glass)]:
            rod((0,y*r,0),(0,(y-.2)*r,0),r*rad,col,28,r*(rad-.09))
        dome((0,-.69*r,0),(1.04*r,.30*r,.56*r),glow,e=.47)
        dome((0,-.83*r,0),(.28*r,.12*r,.63*r),pit,e=.76)


def stack(x,y,z,w,h,bend=0):
    # Fused siphons with annular lips, a hollow, glowing throat and flutes.
    with at((x,y,z),(0,bend,0)):
        rod((0,0,-1),(0,0,h),w,maroon,24,w*.64)
        for j in range(6):
            a=j/6
            rod((0,0,a*h),(0,0,(a+.135)*h),(1.14-.43*a)*w,oxide if j%3 else rim,24,(1.19-.43*a)*w)
        rod((0,0,h*.95),(0,0,h*1.02),w*.80,lip,28,w*.9)
        rod((0,0,h*1.02),(0,0,h*1.024),w*.72,pit,28)
        ring((0,0,h*1.026),up,.52*w,.051*w,hot,20)
        for j in range(7):
            a=j*2*pi/7
            arc((w*cos(a),w*sin(a),.06*h),(1.23*w*cos(a),1.23*w*sin(a),.72*h),
                (w*.67*cos(a),w*.67*sin(a),h*.92),.135*w,lip,.035*w)
        for j in range(12):
            u=rand(.2,6)
            r=rand(.04,.18)
            box((rand(-1,1)*w+u*.2,rand(-1,1)*w,h+u),(r,r,2*r),pick([hot,oxide,lip]),.012)


def legs(spread=1,high=1):
    for s in [-1,1]:
        for i in range(3):
            a=V((12*s,5-i*7,11))
            b=V((s*(18+4*i)*spread,3-i*7,(18-3*i)*high))
            c=V((s*(24+4*i)*spread,-3-i*8,-2))
            tendon(a,b,3.43)
            tendon(b,b.lerp(c,.45),2.88)
            with at(b,(.12,.25*s,0)):
                dome((0,0,0),(8.1,7.7,8.7),flex)
                box((0,-.6,1.35),(8.45,7.95,6.6),oxide,1.85)
                box((0,-4.33,1.4),(5.86,1.16,3.1),maroon,.53)
                for j in range(3):
                    box((j*1.27-1.27,-4.88,1.36),(.53,.42,1.87),lip,.18,(0,.21*s,0))
            arc(b.lerp(c,.19),b.lerp(c,.52)+V((s*3,-2,0)),c,3.73,oxide,.72,.90)
            arc(b.lerp(c,.24)+V((0,-2.41,0)),b.lerp(c,.5)+V((s*3,-5,0)),c+V((0,-1.33,0)),2.11,lip)
            for j in range(3):
                p=b.lerp(c,.21+.12*j)+V((s*2.61,-.7,0))
                arc(p,p+V((s*3.53,-1,-.33)),p+V((s*4.72,-3.26,1.21)),.91,bone)


def mouth(width=9, gape=3.2, z=9, y=-21, number=18, whiskers=True):
    # The warm inner comb is visible in the negative space between two
    # staggered rows of blunt enamel. Each root grows out of the gum.
    with at((0,y,z)):
        dome((0,1.7,0),(width*2.25,5,gape*2.66),pit)
        dome((0,-.73,0),(width*1.97,1.64,gape*1.93),maroon)
        for i in range(24):
            a=(i+.5)/12-1
            box((a*width,-1.67+1.13*a*a,0),(.175,.29,(1-.38*a*a)*gape*1.54),hot,.13,(0,.11*a,0))
        dome((0,1.72,-gape-1.11),(width*2.45,8,5.53),maroon)
        dome((0,-.57,-gape-1.14),(width*2.24,4.9,4.11),oxide)
        for s in (-1,1):
            pts=[]
            for i in range(25):
                u=(i-12)/12
                pts.append((width*u,-2.32+2*u*u,s*gape*(1-.37*u*u)))
            horn(pts,[1.09-.33*abs(i-12)/12 for i in range(25)],lip if s==1 else rim,1.1)
            for i in range(number):
                f=(i+(.26 if s>0 else .74))*2/number-1
                x=f*width
                a=V((x,-2.24+1.98*f*f,s*gape*(1-.32*f*f)))
                lng=(.68+.22*cos(i*1.74)+.32*abs(f))*gape
                arc(a,a+V((-.09*x,-1.51,-s*lng*.33)),
                    a+V((-.063*x,-.72,-s*lng)),.67*width/number,bone if i%4 else lip,.072,.95)
        for s in [-1,1]:
            for j in range(3 if whiskers else 0):
                arc((s*(width-1+j),0,-1),(s*(width+2+j),-4,-1-j),
                    (s*(width+3+j),-10,-8+j),.52-j*.062,maroon)
        for j in range(-4,5):
            box((j*1.11,-3,-gape-1.31),(.65,.36,1.16),lip,.17,(0,j*.054,0))


def kiln():
    # Horseshoe crab. One continuous brow bridges the sockets, the jaw
    # hinges outside the mouth and folds beneath the crown.
    legs()
    dome((0,3,12),(39,38,22),maroon)
    for i in range(3):
        dome((0,7-6*i,17.2+i*.32),(39-1.8*i,19,15.3),oxide,(.17,0,0))
    for j in range(7):
        stack((j-3)*4,2+3*abs(j-3),22,2.2,17-1.9*abs(j-3),(j-3)*.13)
    dome((0,-12,15),(36,21,16),flex)
    dome((0,-14,15.87),(34,17.7,12),maroon)
    dome((0,-17.8,15.5),(31,11.1,7.8),pit)
    dome((0,-13.25,20),(37,20,10),oxide,(.09,0,0))
    dome((0,-14.31,19),(37.16,19.7,4.2),lip,(.11,0,0))
    dome((0,-14.61,19.83),(36.9,20.1,4.68),oxide,(.105,0,0))
    mouth(10,3.08,9.73,-21,15)
    for s in [-1,1]:
        with at((s*9.5,-24.14,19.52),(0,0,s*.048)):
            box((0,0,0),(11.16,1.3,3.21),maroon,.64)
            box((0,-.51,.15),(10.58,1.08,2.74),oxide,.47)
            for j in range(5):
                x=s*(1.79+j*.62)
                box((x,-1.04,.14),(.34,.21,1.54),rim,.06,(0,.32*s,0))
                box((x,-1.14,.17),(.17,.13,1.19),flex,.04,(0,.32*s,0))
            colony((-s*2.45,-.98,-.8),1.24)
        for j in range(4):
            a=V((s*(12.1+j*.53),-19.57,17.8))
            arc(a,a+V((s*5,-4,3+j*.26)),a+V((s*9,-1,6+j*1.44)),.91,rim if j%2 else oxide)
        # A folded cap and its recessed organ sit in the same relationship
        # as the Diver's shoulder, visor gasket and temple.
        dome((s*13.83,-15,12),(9,15,13),rim,(0,s*.30,s*.21))
        dome((s*15,-15.8,13),(8.42,14.3,13),oxide,(0,s*.30,s*.21))
        with at((s*13.44,-22,11.7),(0,0,s*.23)):
            pore((0,0,0),2.08,hot)
            arc((-s*.44,-1,-4.6),(s*6,-8,1),(-s*1.73,-9,13.6),2.41,bone,.046,.81)
            arc((s*1.2,-1,-4.6),(s*7,-6,-.65),(s*6.2,-7,5.34),1.34,lip)
        for j in range(3):
            pore((s*(5.92+j*2.36),-23.42+.12*j,15.45+.33*j),1.14-j*.21,amber)
        for j in range(4):
            arc((s*(9+j*2.2),-13,21.3),(s*(13+j*3),-14,23.9),
                (s*(15+j*3.7),-6,24.55+j*1.24),1.72,lip if j==3 else oxide)
        for j in range(6):
            a=V((s*14,-17,8-j*.41))
            arc(a,a+V((s*(6+j),-9,1)),a+V((s*(8+2*j),-9,-4+j*1.2)),.46,lip,.033,.65)
        colony((s*6.73,-23.49,5.55),1.11,14)
    dome((0,-22,16.64),(8.13,4.4,5.04),oxide)
    for s in (-1,1):
        for j in range(3):
            box((s*(1.04+j*.86),-24.11,16.62),(.49,.55,1.78),flex,.18,(0,.22*s,0))


def bellows():
    # Hangs high over its support legs. A vertical maw splits the throat.
    # The two inflated branchial chambers empty into paired siphon horns.
    legs(.84,1.33)
    dome((0,3,16),(31,34,27),maroon)
    dome((0,-9,15),(24,22,29),flex)
    for s in [-1,1]:
        with at((s*12,-8,16),(.14,.23*s,.21*s)):
            dome((0,0,0),(13,21,23),maroon,e=.75)
            for j in range(7):
                u=(j-3)/3.
                r=math.sqrt(1-.52*u*u)
                dome((0,-1,u*8),(13*r,21*r,3.45),rim,e=.73)
                dome((0,-1.5,u*8+.2),(13.35*r,20.8*r,2.1),oxide,e=.72)
                for k in range(3):
                    h=(k-1)*1.61
                    dome((h,-1.49-10.39*r+.09*h*h,u*8+.37),(1.21,.37,.61),
                         gold if (j+k*3)%5==2 else lip,e=.54)
            dome((0,-2,9.82),(14.8,19,9.1),oxide,(.26,.19*s,0))
            dome((0,-3,9.03),(15.4,18.2,4.72),lip,(.26,.19*s,0))
            for j in range(3):
                stack(s*(1.53-j*2.64),j*3-4,11,2.41-.19*j,9.72-2*j,.17*s)
            for j in range(5):
                box(((j-2)*1.48,-11.7,10.33),(.83,1.2,3.44),maroon,.32,(.31,s*.21,0))
                box(((j-2)*1.48,-12.23,10.35),(.38,.34,2.68),rim,.11,(.31,s*.21,0))
            colony((1,-11.67,8.21),1.97)
        # Hinge unfolds like the two halves of a feeding basket.
        a=V((s*8,-16,20))
        tendon(a,(s*12,-19,11),2.63)
        arc(a,(s*17,-24,7),(s*5,-29,1),3.52,oxide,.8)
        arc((s*10,-19,13),(s*14,-28,4),(s*.13,-34,9),2.11,bone)
        for i in range(5):
            a=V((s*(8+i*.58),-16,9-i*.73))
            horn([a,a+V((s*1,-5,-1)),a+V((s*1,-8,-3)),
                  a+V((s*(4+i),-11,-6)),a+V((s*(7+i),-14,-3.4+i*.6))],
                 [.46,.39,.29,.15,.031],lip if i==0 else maroon)
    with at((0,-20,13),(0,pi/2,0)):
        mouth(8.3,3.58,0,0,13,False)
    dome((0,-17,24),(15.6,12,11.2),oxide,(-.21,0,0))
    dome((0,-19.6,23),(14.3,9.56,8.73),pit,(-.12,0,0))
    dome((0,-18.96,26.2),(15.7,12.74,5.4),lip,(-.13,0,0))
    dome((0,-19.12,27.1),(15.74,12.79,5.1),oxide,(-.13,0,0))
    for s in (-1,1):
        for j in range(4):
            pore((s*(2.42+j*.75),-24.85+.23*j,23.2-j*1.77),1.27-.24*j)
        arc((s*4,-15,25.1),(s*8.7,-13,31.94),(s*2,-14,36.4),2.49,bone)
        arc((s*5,-16,24.8),(s*10.2,-15,30.18),(s*7,-18,33.4),1.49,lip)
        for j in range(5):
            a=V((s*(8+j*1.72),-11,20+j*.52))
            arc(a,a+V((s*(3+j*.73),-2,1)),a+V((s*(6+j*.8),-3,5+j)),1.2,oxide)
        arc((s*4,-13,21.66),(s*.88,-29,18.5),(s*1.75,-28,13.11),.67,lip,.04)
        colony((s*5.64,-24.17,24.92),1.16,17)
    with at((0,-25.27,26.31)):
        box((0,0,0),(7.21,1.39,2.87),maroon,.43)
        for i in range(-3,4):
            box((i*.92,-.78,.11),(.54,.65,1.64),lip,.11,(.19,-i*.07,0))


def manta():
    # A ray's raised leading edges are recessed breathing chambers.
    # The slim, underslung head has a second pair of crushing jaws.
    dome((0,6,11),(29,54,19),maroon)
    for j in range(4):
        dome((0,6*j,18-j),(25-3*j,12,10),oxide,(-.22,0,0))
        stack(0,j*6,21-j,2.72-.34*j,13-j*1.31)
    for s in [-1,1]:
        wing=[(s*x,y,z) for x,y,z in [
            (5,-7,14),(10,-7,15),(14,-8,16.7),(20,-6.5,19),
            (25,-3,21),(31,1,22),(37,7,22),(41,18,24)]]
        for dz,dy,r,c in [(-2.68,2,.84,lip),(-1,0,1,flex),(1.48,.46,1.04,oxide)]:
            horn([(x,y+dy,z+dz) for x,y,z in wing],
                 [i*r for i in (8,8,7.2,6,4.8,3.2,1.7,.19)],c,1.8,.42,24)
        for j in range(9):
            k=j/9
            x=10.8+k*19
            y=-21.52+13.45*k**1.64
            z=15.11+7.4*k
            arc((s*x,y+1.6,z+3),(s*(x+.7),y-3,z-.1),(s*(x+3),y-1,z-5.9+k*3.3),
                1.38*(1-.32*k),lip if j in (0,1,8) else maroon,.37,1.18)
            arc((s*x,y,z+1),(s*(x+.65),y-3.24,z-.4),(s*(x+3.2),y-.9,z-3.9+k*3.3),
                .24,hot,.055,1.33)
            p=V((s*(11+j*2.24),2+j,16+j*.45))
            arc(p,p+V((s*4,10,-7)),p+V((s*7,18,-19+j*.63)),2.8-j*.15,maroon)
        for j in range(3):
            stack(s*(15+3*j),-5+2*j,20+j,1.63,6.5+2*j,.31*s)
        colony((s*15,-22.97,16.73),1.46,23)
        for j in range(5):
            x=15+j*3
            arc((s*x,-14+j*1.84,19),(s*(x+3),-9,27),(s*(x+6),1,30-j*.34),1.71,oxide)
        # The distal fins turn down to meet the sediment.
        arc((s*16,-4,15),(s*32,-9,10),(s*27,-21,-3),4.26,maroon,.82,1.16)
        arc((s*17,-8,14),(s*34,-12,9),(s*27,-22,-3),2.87,lip,.09,.91)
        for j in range(5):
            a=V((s*(21+j),-10,11-j*1.43))
            arc(a,a+V((s*8,-2,-1)),a+V((s*(10-.84*j),-8,-3)),1.4,oxide)
    dome((0,-14,12.7),(25,17,16),flex)
    mouth(8.77,3.15,9.65,-21,18,False)
    dome((0,-15.6,16.6),(24.83,15.31,7.7),maroon)
    dome((0,-16.2,16.3),(23.17,14.99,5.32),pit)
    for s in [-1,1]:
        with at((s*6.43,-17,18),(0,-s*.20,-s*.091)):
            box((0,0,0),(13.71,14.47,5.63),oxide,1.23)
            box((0,-6.6,-1.67),(13.44,1.85,1.68),lip,.54)
            box((0,-6.1,-2.93),(11.76,2.71,1.52),flex,.48)
            for j in range(4):
                box((s*(1.43*j-2),-7.49,-2.84),(1.11,.34,.38),gold,.13)
            for j in range(3):
                box((s*(2.73+j*1.04),-7.26,.56),(.54,.83,2.6),maroon,.14,(0,-s*.38,0))
        a=V((s*10.3,-18,8.16))
        tendon(a,(s*15,-23,11),3.5)
        dome((s*13,-21,9),(9.41,9.63,8.64),oxide,(.11,-s*.3,s*.19))
        pore((s*13,-25.8,9),1.76,hot)
        arc((s*13,-21,8),(s*11,-32,-2),(s*.72,-34,6.6),2.42,bone,.15,.84)
        arc((s*16,-19,10),(s*23,-25,5),(s*21,-34,13),2.71,lip,.12,.67)
        for j in range(4):
            a=V((s*(7.4+j*1.12),-20,6+j*.53))
            arc(a,a+V((s*6,-5,-6)),a+V((s*(11+j*1.82),-8,-3+j*.9)),.60,maroon,.06)
        arc((s*4,-11,19),(s*7,-18,24),(s*1.81,-27,21.96),2.15,oxide,.03,1.72)
    for i in range(-2,3):
        dome((i*1.24,-22.71,16.61),(.86,3.2,5.18-abs(i)*.67),rim)


bodies={'manta':manta, 'bellows':bellows, 'kiln':kiln}


def stage(shot):
    near=shot.endswith('2')
    name=shot.rstrip('2')
    eye,aim,lens=((-26,11,14),(-6,34,13),24) if near else ((-17,-26,9),(0,41,15),26)
    st.setup(eye,aim,lens=lens,mist=170)
    sc=st.scene
    looks.remove_lights(sc)
    fog='5b172a'
    looks.sky(sc,fog,'160e24','c22c28',None,'89bef0',.31,1,(.1,.6,1),.018)
    lamp((-.65,-.63,.8),'ff8355',1.87,.21)
    lamp((.43,-.54,-.31),'649aff',.86,.19)
    for s in [-1,1]:
        for j in range(15):
            y=rand(0,103)
            x=s*rand(36,54)
            blockwall(x,y,-12,rand(6,15),rand(6,13),rand(23,56))
            blockwall(x,y,63,rand(6,15),rand(6,13),rand(20,34),-1)
    for j in range(80):
        x,y=rand(-42,42),rand(8,108)
        blockwall(x,y,-11,rand(6,18),rand(8,18),rand(8,13))
        blockwall(x,y,62,rand(5,15),rand(7,15),rand(8,16),-1)
    for i in range(680):
        a=rand(.016,.11)
        box((rand(-42,42),rand(3,53),rand(1,42)),(a,a,a*1.21),pick([rim,lip,coral,slate]))
    with at((0,55,0),(0,0,.14)):
        bodies[name]()
    area((-26,5,38),(0,33,11),51500,22,'ffbe9d')
    area((28,24,29),(0,34,15),52000,15,'75c3ff')
    area((5,72,42),(0,36,17),151000,18,'ff462c')
    practical((0,28,8),'ff3d0c',17800,5)
    st.rng.seed(182)
    school(17,19,15,43,.53)
    v=(V(aim)-V(eye)).normalized()
    right=v.cross(V((0,0,1))).normalized()
    p=V(eye)+v*8.7-right*(2.96 if near else 3.41)-V((0,0,2.16))
    with at(p,(-.44,0,pi+math.atan2(-v.x,v.y)-.21)):
        crew.suit()
        for j in range(97):
            a=rand(0,1)
            size=rand(.009,.035)
            box((pick([-.25,.25])+rand(-.4,.4)*a,.34+rand(-.16,.16)*a,.86-2.23*a),
                (size,size,size),pick([cyan,verdigris,shell]))
    practical(p+V((0,-2,1)),'ffc174',115,2)
    expose(sc,shot,fog,'ff8051',near,True,hide_surface)
