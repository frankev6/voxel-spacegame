"""Drywake concept plates. Blender 5.2, no imported geometry, textures or fonts.

If the shape you need is missing, make the tool for it. Write a local Python
helper or call mesh() directly alongside the existing parts. See PREVIZ.md.
"""
import math
import random
import sys
from collections import defaultdict
from contextlib import contextmanager
from math import sin, cos, pi, radians as deg
from pathlib import Path

import bpy
from mathutils import Euler, Matrix, Vector as V

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'docs/design/wasteland/img'
sys.path.insert(0,str(Path(__file__).parent))
import grid
import frames
import routes
import volume
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
draft = '--draft' in args
rng = random.Random(27)
pick, rand = rng.choice, rng.uniform
ink, black, tread, iron, steel, chrome = '15212d','090f18','232733','354453','667580','a5afb0'
cream, bone, gold, red, orange, teal = 'fff0ce','d1bc96','ffb21a','cc3421','ff4b0b','008b8b'
ice, rust, clay, shade = '85ecdf','98402a','df7940','622e38'
light, blue, tail, fire = '+fff2b7','+43fffc','+ff2604','+ff8a13'
up = V((0,0,1))
axes = Matrix.Identity(4)
parts = defaultdict(lambda: ([], []))


@contextmanager
def at(p=(0,0,0), rot=(0,0,0), scale=1):
    global axes
    prev = axes
    axes = prev @ Matrix.Translation(p) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Scale(scale,4)
    try:
        yield
    finally:
        axes = prev


def mesh(verts, faces, color, bevel=0):
    v,f = parts[(color,bevel)]
    start = len(v)
    v.extend(axes @ V(x) for x in verts)
    f.extend(tuple(start+i for i in face) for face in faces)
    if volume.capture is not None:
        volume.capture.add(frames.group,v[start:],faces,color)


def box(p, size, color, edge=0, rot=None):
    x,y,z = (i/2 for i in size)
    verts = [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),
             (-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
    fs = [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    if rot:
        with at(p,rot):
            mesh(verts,fs,color,edge)
    else:
        mesh([V(p)+V(q) for q in verts],fs,color,edge)


def rod(a,b,r,color,n=10,end=None):
    a,b = V(a),V(b)
    q = (b-a).to_track_quat('Z','Y')
    verts = [p+q@V((radius*cos(i*2*pi/n),radius*sin(i*2*pi/n),0))
             for p,radius in [(a,r),(b,r if end is None else end)] for i in range(n)]
    fs = [tuple(reversed(range(n))),tuple(range(n,n*2))]
    fs.extend((i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n))
    mesh(verts,fs,color)


def beam(a,b,w,c,h=None,edge=0):
    d = V(b)-V(a)
    box((V(a)+V(b))*.5,(w,h or w,d.length),c,edge,d.to_track_quat('Z','Y').to_euler())


def flag(x,y,z,h,cloth=orange,span=1):
    rod((x,y,z),(x,y,z+h),.021*span,iron)
    rod((x,y,z+h),(x,y,z+h+.04*span),.04*span,fire)
    for k,(length,col) in enumerate([(1.04,cloth),(.64,cream)]):
        for i in range(6):
            def fold(j,b):
                return (x+.1*span*sin(j*1.7),y+length*span*j/6,z+h+span*(.06*cos(j)-.23*k-.17*b*(1-j*.13)))
            mesh([fold(i,0),fold(i+1,0),fold(i+1,1),fold(i,1)],[(0,1,2,3)],col)


def number(p,scale,side=1):
    # Masked paint, cut from a 3 by 5 stencil.
    with at(p,scale=scale):
        for i,row in enumerate(['1110111','0010001','1110010','1000010','1110010']):
            for j,v in enumerate(row):
                if v=='1':
                    box((0,side*(j-3+(2-i)*.22),2-i),(.1,1.02,1.02),cream)


def tire(x,y,z,r,s,width=.77,paint=orange):
    with at((x,y,z),scale=r):
        w = width*.5
        def disc(lo,hi,radius,c,n=32):
            rod((s*lo,0,0),(s*hi,0,0),radius,c,n)
        disc(-w,w,.91,black)
        for i in range(28):
            with at(rot=(i*2*pi/28,0,0)):
                for j in (-1,1):
                    box((j*w*.52,.032*j,.926),(w*1.08,.16,.125),tread,.012,(0,0,-j*.19))
                    box((j*w,.03*j,.827),(.085,.14,.20),tread,.012,(.19,0,0))
        disc(w,w+.012,.74,tread)
        disc(w+.012,w+.024,.66,black)
        disc(w+.024,w+.045,.568,paint,24)
        disc(w+.045,w+.048,.50,steel,24)
        disc(w+.048,w+.052,.464,ink,24)
        for i in range(8):
            with at(rot=(i*pi/4,0,0)):
                box((s*(w+.06),0,.318),(.044,.102,.34),iron,.013,(.23,0,0))
                box((s*(w+.07),0,.532),(.033,.036,.036),cream)
                box((s*(w+.02),0,.696),(.016,.112,.018),bone if i<3 else iron)
        disc(w+.05,w+.119,.226,black,8)
        disc(w+.119,w+.142,.182,paint,8)
        disc(w+.142,w+.15,.095,chrome,8)


def seat(p):
    with at(p):
        box((0,0,.09),(.53,.52,.18),black,.04)
        box((0,.26,.44),(.55,.17,.82),ink,.06,(-.13,0,0))
        box((0,.32,.88),(.39,.19,.21),tread,.037)
        for s in (-1,1):
            box((s*.17,.16,.5),(.08,.08,.6),red,.015,(-.13,0,0))
            box((s*.25,.24,.53),(.08,.16,.68),steel,.015,(-.13,0,0))


def head(p,c):
    with at(p):
        box((0,0,0),(.415,.417,.404),c,.072)
        box((0,-.145,.004),(.445,.193,.215),black,.04)
        box((0,-.234,.005),(.352,.035,.128),'105063',.013)
        box((-.037,-.255,.032),(.259,.009,.019),ice)
        box((.07,-.256,.016),(.092,.008,.015),teal)
        box((0,-.141,.137),(.472,.29,.057),c,.015)
        box((0,-.181,-.121),(.18,.15,.08),ink,.019)
        for s in (-1,1):
            box((s*.198,.01,0),(.062,.158,.205),iron,.015)
            box((s*.23,.01,0),(.02,.073,.126),gold,.006)
        box((-.102,.016,.2),(.067,.278,.008),orange)
        box((0,.209,.01),(.202,.023,.04),ink)
        box((0,.222,.01),(.144,.012,.017),blue)


def pilot(p,c):
    with at(p):
        box((0,0,.37),(.5,.3,.6),iron,.079)
        for s in (-1,1):
            beam((s*.27,0,.57),(s*.3,-.19,.31),.157,c,edge=.03)
            beam((s*.3,-.19,.31),(s*.18,-.43,.49),.138,ink,edge=.02)
        box((0,0,.645),(.44,.378,.14),red,.032)
        head((0,-.06,.895),c)


def booster(p,paint=teal):
    with at(p):
        box((0,0,0),(.48,.68,.46),paint,.042)
        box((0,-.26,0),(.492,.126,.47),bone,.02)
        for y in [.16,.27,.38]:
            rod((0,y,0),(0,y+.122,0),.226,iron,8,.183)
        rod((0,.492,0),(0,.508,0),.147,blue,10)
        for i in range(4):
            box((0,-.115+.07*i,.231),(.31,.042,.028),black,.006)


def cage(p,paint=gold):
    with at(p):
        box((0,0,0),(.449,.456,.455),paint,.027)
        for s in (-1,1):
            for t in (-1,1):
                box((.207*s,0,.207*t),(.08,.497,.08),iron,.009)
                box((.207*s,.207*t,0),(.07,.07,.468),iron,.009)
            box((0,.228*s,.03),(.3,.018,.127),ink)
            box((0,.24*s,.03),(.173,.016,.035),cream)
        box((0,0,.227),(.32,.07,.034),ink)


def plate(c):
    box((0,0,0),(.482,.482,.482),c,.016)
    for j in [-1,1]:
        for k in [-1,1]:
            for s in [-1,1]:
                box((s*.242,.178*j,.178*k),(.009,.027,.027),steel)
            box((.178*j,.178*k,.242),(.028,.028,.009),iron)


def slope(c,kind):
    # SPEC-04 §4.2. Two sloped planes meet at a hip. A 1:2 ramp is a single placement.
    a=.241
    b=.491 if kind=='ramp' else a
    v=[(-a,-b,-a),(a,-b,-a),(a,b,-a),(-a,b,-a),(-a,b,a)]
    if kind=='hip':
        f=[(3,2,1,0),(0,1,4),(1,2,4),(2,3,4),(3,0,4)]
    else:
        v.append((a,b,a))
        f=[(3,2,1,0),(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4)]
    mesh(v,f,c,.009)
    if kind=='ramp':
        # The parting line marks the two damage cells.
        box((0,-.003,.006),(.477,.016,.008),iron,0,(.456,0,0))


def block(kind,c,side=1):
    if kind in ('slope','hip','ramp'):
        slope(c,kind)
    elif kind=='brace':
        for s in [-1,1]:
            for t in [-1,1]:
                box((s*.202,t*.202,0),(.074,.074,.477),c,.009)
                box((s*.202,0,t*.202),(.074,.477,.074),c,.009)
                box((0,s*.202,t*.202),(.477,.074,.074),c,.009)
            beam((s*.206,-.19,-.18),(s*.206,.19,.18),.056,c)
    elif kind=='box':
        cage((0,0,0),c)
    elif kind=='turret':
        turret((0,0,-.23))
    elif kind=='seat':
        with at((0,-.091,-.481),scale=.86):
            seat((0,0,0))
        box((0,.36,-.38),(.42,.237,.186),iron,.014)
    elif kind=='mast':
        box((0,0,-.189),(.434,.444,.098),black,.009)
        flag(0,0,-.168,.511,c,.62)
    elif kind=='jet':
        with at((0,-.05,0),scale=.58):
            booster((0,0,0),c)
        box((0,-.069,-.174),(.47,.34,.118),steel,.015)
    elif kind=='wheel':
        tire(0,0,0,.749,side,.54,c)
    elif kind=='bike':
        for s in [-1,1]:
            tire(0,0,0,.496,s,.694,c)
    elif kind=='saddle':
        box((0,0,-.06),(.442,.482,.289),ink,.035)
    elif kind in ('bar','fork'):
        beam((0,.077,-.24),(0,-.077,.21),.186,c)
        if kind=='bar':
            box((0,0,.115),(.649,.081,.089),ink,.013)
            box((0,-.08,-.044),(.36,.19,.168),light,.019)
    elif kind=='engine':
        box((0,0,0),(.463,.973,.433),iron,.027)
        for i in range(6):
            box((0,-.386+i*.152,.215),(.435,.074,.065),c,.008)
        for s in [-1,1]:
            rod((s*.163,-.426,.125),(s*.163,.446,.125),.081,steel)
    elif kind in ('lamp','stop','vent','core'):
        plate(c)
        if kind=='vent':
            for i in range(5):
                box((i*.078-.156,0,.242),(.051,.323,.02),black)
                box((i*.078-.156,-.242,0),(.051,.017,.324),black)
        else:
            s=1 if kind=='stop' else -1
            box((0,.239*s,0),(.419,.018,.32),ink,.009)
            for i in [-1,0,1]:
                box((i*.118,.25*s,0),(.092,.019,.192),tail if s==1 else light,.006)
    else:
        plate(c)


def vehicle(refit='stock',driver=True,paint=orange,stage=4):
    rows=grid.plan(refit)
    grid.check(rows)
    for row in rows:
        kind,x,y,z,dye,q=row
        w,d,h=grid.size(row)
        layer=1 if kind=='wheel' else 0 if z==1 else 2 if z==2 else 3
        if stage<layer:
            continue
        p=((x+w/2)*.5,(y+d/2)*.5,(z+h/2)*.5)
        c=paint if dye=='car' else grid.DYES[dye]
        with at(p,(0,0,q*pi/2)):
            block(kind,c,1 if x>=0 else -1)
            if kind=='cube' and x in (-2,1) and y in (0,1) and z==2:
                s=1 if x==1 else -1
                for i in range(3):
                    box((s*.242,-.096+i*.092,0),(.012,.048,.28),cream if y==0 else iron,0,(-.28,0,0))
            if kind=='seat' and driver and x==0:
                with at((0,-.109,-.346),scale=.88):
                    pilot((0,0,0),cream)
            if kind=='cube' and x in (-2,1) and y==-1 and z==2:
                s=1 if x==1 else -1
                box((s*.241,0,0),(.012,.409,.316),ink)
                number((s*.249,0,0),.047,s)


# Camera-space haze keeps terrain legible beyond a kilometre without a volume cube.
def rgb(c):
    return tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)


def node(tree,kind,**values):
    n = tree.nodes.new('ShaderNode'+kind)
    for key,value in values.items():
        n.inputs[key].default_value = value
    return n


def material(c):
    m = bpy.data.materials.new(c)
    m.use_nodes = True
    t = m.node_tree
    link = t.links.new
    shader = t.nodes.get('Principled BSDF')
    if c.startswith('+'):
        shader = node(t,'Emission',Color=rgb(c[1:]),Strength=4)
    else:
        tint = rgb(c)
        shader.inputs['Base Color'].default_value = tint
        shader.inputs['Roughness'].default_value = .66
        if c in (iron,steel,chrome):
            shader.inputs['Metallic'].default_value = .56
        elif c in [sand,clay,rust,cream,orange,teal,'edddba','f64812','426c61','454b4f','e69b14']:
            tex = node(t,'TexNoise',Scale=1.45 if c==sand else 13,Detail=6,Roughness=.76)
            link(node(t,'NewGeometry').outputs['Position'],tex.inputs['Vector'])
            ramp = node(t,'ValToRGB')
            for e,fac,pos in zip(ramp.color_ramp.elements,[.41,1.15],[.31,.63]):
                e.position=pos
                e.color=tuple(k*fac for k in tint[:3])+(1,)
            link(tex.outputs['Fac'],ramp.inputs[0])
            link(ramp.outputs[0],shader.inputs['Base Color'])
    out = t.nodes.get('Material Output')
    if mist:
        depth=node(t,'MapRange')
        depth.inputs[1].default_value=6
        depth.inputs[2].default_value=mist
        depth.inputs[4].default_value=.96
        link(node(t,'CameraData').outputs['View Distance'],depth.inputs[0])
        mix=node(t,'MixShader')
        link(depth.outputs[0],mix.inputs[0])
        link(shader.outputs[0],mix.inputs[1])
        link(node(t,'Emission',Color=rgb(haze),Strength=1.45).outputs[0],mix.inputs[2])
        shader=mix
    link(shader.outputs[0],out.inputs[0])
    return m


def finish():
    mats = {}
    for (c,b),(verts,faces) in parts.items():
        mesh_data=bpy.data.meshes.new(c)
        mesh_data.from_pydata(verts,[],faces)
        mesh_data.update()
        obj = bpy.data.objects.new(c,mesh_data)
        scene.collection.objects.link(obj)
        if c not in mats:
            mats[c]=material(c)
        obj.data.materials.append(mats[c])
        if b:
            bevel=obj.modifiers.new('Cut edges','BEVEL')
            bevel.width=b
            bevel.segments=1
            bevel.harden_normals=True
            obj.modifiers.new('Plate normals','WEIGHTED_NORMAL')


def lamp(vec,c,power,angle=.13):
    lamp=bpy.data.lights.new('Key','SUN')
    lamp.energy=power
    lamp.color=rgb(c)[:3]
    lamp.angle=angle
    obj=bpy.data.objects.new('Sun',lamp)
    scene.collection.objects.link(obj)
    obj.rotation_euler=(-V(vec)).to_track_quat('-Z','Y').to_euler()


def setup(eye,target,lens=38,ortho=0,mood='salt',roll=0):
    global scene,cam,sand,haze,mist,forward,right,sky
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rng.seed(27)
    parts.clear()
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.cycles.samples=3 if draft else 12
    scene.cycles.max_bounces=3
    scene.cycles.use_denoising=True
    scene.render.threads_mode='FIXED'
    scene.render.threads=6
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - High Contrast'
    data=bpy.data.cameras.new('Lens')
    cam=bpy.data.objects.new('Plate',data)
    scene.collection.objects.link(cam)
    scene.camera=cam
    cam.location=eye
    cam.rotation_euler=((V(target)-V(eye)).to_track_quat('-Z','Y') @ Euler((0,0,deg(roll))).to_quaternion()).to_euler()
    data.lens=lens
    data.clip_end=1600
    if ortho:
        data.type='ORTHO'
        data.ortho_scale=ortho
    forward=V((target[0]-eye[0],target[1]-eye[1],0)).normalized()
    right=forward.cross(up)
    sand,haze,sky,mist='e19b58','ffd695','047493',216
    sunlight,fill,strength,ambient='ffe0ab','bddffd',6,.84
    if mood=='night':
        sand,haze,sky='596078','595796','100a30'
        sunlight,fill,strength,ambient='98cafb','6b78a8',1.6,.31
    if mood=='storm':
        sand,haze,sky='be6734','ff6619','8f2011'
        sunlight,fill,strength,ambient='ffae62','e1a682',5.1,.54
        mist=72
    if mood=='fen':
        sand,haze,sky,mist='35717c','afddc8','096479',181
        sunlight,fill,strength,ambient='ffd399','aacee7',5,.6
    if mood=='alpine':
        sand,haze,sky,mist='83919a','bddaf5','3556a3',124
        sunlight,fill,strength,ambient='ffdfc2','96bcee',5,.71
    if mood=='bay':
        sand,mist='45535a',0
        sunlight,fill,strength,ambient='fff0db','bedfff',4.7,.51
    if mood=='studio':
        sand,mist='b4aa98',0
        sunlight,fill,strength,ambient='ffe9c6','d3e6ff',4.1,.76
    lamp((.61,-.76,.83),sunlight,strength,.11)
    lamp((-.6,1,.42),'ffbc6e' if mood!='night' else '59beff',strength*.69)
    world=scene.world=bpy.data.worlds.new('Air')
    world.use_nodes=True
    t=world.node_tree
    link=t.links.new
    z=node(t,'SeparateXYZ')
    link(node(t,'TexCoord').outputs['Normal'],z.inputs[0])
    ramp=node(t,'ValToRGB')
    for e,c,pos in zip(ramp.color_ramp.elements,[haze,sky],[.0,.34]):
        e.color=rgb(c)
        e.position=pos
    absolute=node(t,'Math')
    absolute.operation='ABSOLUTE'
    link(z.outputs['Z'],absolute.inputs[0])
    link(absolute.outputs[0],ramp.inputs[0])
    m=node(t,'MixShader')
    link(node(t,'LightPath').outputs['Is Camera Ray'],m.inputs[0])
    link(node(t,'Background',Color=rgb(fill),Strength=ambient).outputs[0],m.inputs[1])
    bg=node(t,'Background',Strength=1.09)
    link(ramp.outputs[0],bg.inputs[0])
    link(bg.outputs[0],m.inputs[2])
    link(m.outputs[0],t.nodes.get('World Output').inputs[0])


def shoot(name,w=1800,h=960):
    finish()
    r=scene.render
    r.resolution_x=w
    r.resolution_y=h
    r.resolution_percentage=48 if draft else 100
    r.image_settings.file_format='JPEG'
    r.image_settings.quality=94
    r.filepath=str((ROOT/'Logs/wld' if draft else OUT)/(name+'.jpg'))
    bpy.ops.render.render(write_still=True)


def gate(x,y,z,r,rot=0):
    # Tide turbine shroud. A continuous stair of service plates runs up the rim.
    with at((x,y,z),(0,0,rot),r):
        for i in range(56):
            with at(rot=(0,i*2*pi/56,0)):
                box((0,0,1),(.116,.188,.089),iron)
                box((0,-.107,1),(.102,.052,.064),bone if i%7 else orange)
                box((0,0,.931),(.106,.138,.034),ink)
                if i%4==0:
                    box((0,-.012,.979),(.034,.285,.218),rust)
                    box((0,-.159,.988),(.023,.021,.068),light)
                if i%7==2:
                    box((0,0,.847),(.027,.062,.15),iron)
        for s in [-1,1]:
            beam((s*.78,0,-.556),(s*1.33,0,-2),.157,iron,.242)
            beam((s*.88,0,-.566),(s*1.44,0,-2),.04,cream,.257)


def mesa(x,y,r,h):
    with at((x,y,-1)):
        k=rand(.3,.9)
        for i in range(10):
            z=h*i/10
            next_r=r*(1-(i+1)*.043)
            rod((0,0,z),(0,0,z+h*.103),r*(1-i*.043)+rand(0,r*.03),
                pick([rust,clay,shade,'b05531','b05531']) if i!=9 else bone,9,next_r)
        for i in range(8):
            a=i*pi/4
            box((r*.64*cos(a),r*.64*sin(a),h*k/2),(r*.34,r*.39,h*k*rand(.77,1.35)),rust,0,(0,rand(-.12,.12),a))


def horizon(dx,d):
    return (cam.location+forward*d+right*dx).xy


def basin():
    box((0,0,-.36),(900,900,.7),sand)
    for i in range(36):
        d=rand(50,165)
        u=rand(-.92,.92)
        mesa(*horizon(u*d,d),rand(4,12),rand(6,27)*min(1,abs(u)*1.72+.018)*(.44 if u<0 else 1))
    for i in range(560):
        p=horizon(rand(-42,42),rand(1,68))
        r=rand(.034,.38)
        box((*p,0),(r,r*rand(1,3),r*rand(.09,.49)),pick([rust,bone,clay,sand]),0,(.1,.3,rand(0,3)))
    for i in range(114):
        x,y=horizon(rand(-19,19),rand(2,39))
        box((x,y,.002),(rand(.014,.09),rand(.6,3.5),.01),pick([bone,clay,'faca87']),0,(0,0,-.082))


def wake(x,y,r=1,plume=True):
    for i in range(680):
        d=rand(.14,10)
        p=(x+rand(-1,1)*(.22+d*.22)*r,y+d*r,rand(.05,.26+d*.33)*r)
        a=r*rand(.009,.064)*(1+d*.063)
        box(p,(a,.035+a*rand(1,4),a),pick([clay,bone,cream,rust,gold,iron]),0,(rand(-.4,.4),rand(0,4),rand(-.29,.29)))
    for i in range(105 if plume else 0):
        d=rand(.2,15)
        radius=(.12+d*.2)*r*rand(.22,.88)
        x1=x+rand(-1,1)*d*.18*r
        y1=y+d*r
        z1=rand(.0,.23)*d*r
        rod((x1,y1,z1-radius),(x1,y1,z1+radius),radius,pick([clay,'f5b567','eb924a',sand]),7,radius*.43)


def cover(name):
    mode={'sirocco':'storm','sound':'night'}.get(name,'salt')
    setup((5.65,-8.6,2.54),(-1.49,-1.28,2.70),31,mood=mode,roll=-4)
    basin()
    gate(*horizon(-14.5,66),5.45,11.8,.44)
    for i in range(5):
        x,y=horizon((.49-i*.094)*(34+i*7),34+i*7)
        box((x,y,4),(.85,1,9),rust)
        box((x,y,8.1),(4,1,.54),ink)
        flag(x,y,8.5,4,orange,3)
        if i:
            for offset in [-1.5,1.5]:
                for j in range(10):
                    def point(k):
                        return (x+offset+(px-x)*k/10,y+(py-y)*k/10,8-1.7*sin(pi*k/10))
                    rod(point(j),point(j+1),.048,black,5)
        px,py=x,y
    for s in [-1,1]:
        wake(1.2*s,1.43,1.3)
        for k in range(2):
            box((s*1.17+.26*k-.13,13,.007),(.124,24,.015),rust)
    with at((0,0,.29),(-.117,-.069,-.19)):
        frames.build(globals(), {'salt':'keel','storm':'spar','night':'mantle'}[mode])
    shoot(name,2160,1160)


def pack(p,load='',burn=False):
    with at(p):
        box((0,0,0),(.992,.376,.426),ink,.045)
        box((0,.092,0),(.94,.257,.3),teal,.021)
        for s in [-1,1]:
            x=s*.25
            box((x,.215,0),(.469,.061,.38),bone,.02)
            box((x,.251,0),(.38,.033,.265),black,.01)
            box((x,.271,0),(.28,.02,.061),blue)
            for j in [-1,1]:
                box((x+j*.205,.25,.165),(.038,.029,.032),steel)
            box((s*.463,0,0),(.082,.401,.367),orange,.012)
            rod((x,0,-.19),(x,0,-.291),.121,steel,8,.157)
            rod((x,0,-.29),(x,0,-.302),.132,blue,8)
            if burn:
                rod((x,0,-.28),(x,0,-1.2),.118,blue,7,.009)
                for i in range(27):
                    a,b=rand(-.1,.1),rand(-.12,.12)
                    box((x+a,b,rand(-1.57,-.39)),(.016,.015,rand(.03,.18)),pick([light,blue]))
            if load=='jets' or (load=='mix' and s==-1):
                with at((x,.469,0),(deg(-90),0,0),.84):
                    booster((0,0,0))
            if load=='cargo' or (load=='mix' and s==1):
                cage((x,.518,0))
            if load=='sentry' and s==1:
                turret((x,.474,-.192))
        box((0,.26,.008),(.061,.044,.365),orange,.006)


def turret(p):
    with at(p):
        box((0,0,.068),(.46,.455,.126),iron,.016)
        rod((0,0,.092),(0,0,.209),.19,black,12)
        box((0,0,.272),(.378,.384,.221),red,.052)
        box((0,.176,.298),(.222,.085,.134),ink,.031)
        box((0,.226,.298),(.129,.016,.074),fire,.007)
        for s in [-1,1]:
            rod((s*.14,.04,.227),(s*.17,.26,.266),.05,steel,8)


def diver(load='',jet=False,paint=orange):
    # 1.84 m from sole to helmet. The long, split scarf shows relative air speed.
    for s in (-1,1):
        hip=(s*.128,0,.904)
        knee=(s*.167,-.119+s*.065,.527)
        foot=(s*.204,s*.112,.152)
        if jet:
            knee=(s*.185,.034+s*.236,.614 if s<0 else .507)
            foot=(s*.28,.413+s*.184,.316 if s<0 else .27)
        beam(hip,knee,.229,iron,.24,.03)
        beam(knee,foot,.185,black,.19,.024)
        box(knee,(.214,.234,.184),ink,.03)
        box((knee[0],knee[1]-.116,knee[2]),(.185,.076,.178),cream,.026)
        with at(foot,(.44 if jet else 0,0,s*.12)):
            box((0,0,.068),(.194,.205,.26),iron,.02)
            box((0,-.026,.153),(.212,.21,.044),gold,.008)
            box((0,-.053,-.046),(.24,.377,.16),black,.032)
            box((0,-.053,-.12),(.246,.38,.061),ink,.012)
        box((s*.25,.011,.78),(.089,.228,.214),bone,.013)
    box((0,0,.914),(.468,.338,.211),ink,.039)
    box((0,0,1.185),(.483,.364,.449),paint,.043)
    box((0,-.169,1.235),(.438,.106,.277),cream,.038)
    box((0,-.225,1.236),(.222,.033,.143),ink,.009)
    for i in range(3):
        box((-.065+i*.062,-.246,1.247),(.035,.012,.064),blue if i<2 else steel)
    box((0,0,1.004),(.533,.388,.132),black,.021)
    for i in [-2,-1,0,1,2]:
        box((i*.094,-.194,.988),(.076,.083,.113),bone if i==0 else steel,.009)
    for s in (-1,1):
        beam((s*.185,-.208,1.069),(s*.182,-.195,1.422),.057,ink)
        arm=(s*.301,0,1.351)
        elbow=(s*.38,.012,1.049)
        hand=(s*.422,-.151,.845)
        if jet:
            elbow=(s*.549,-.067,1.185+s*.132)
            hand=(s*.764,-.236,1.068+s*.33)
        beam(arm,elbow,.17,ink,.164,.017)
        box(arm,(.215,.347,.222),paint,.037,(0,-s*.138,0))
        box((s*.4,-.01,1.351),(.032,.193,.082),cream,.01)
        beam(elbow,hand,.179,cream if s==1 else paint,.184,.02)
        box(hand,(.177,.204,.158),black,.027)
    pack((0,.327,1.209),load,jet)
    box((0,-.042,1.432),(.48,.438,.13),red,.035)
    head((0,-.059,1.657),cream)
    for j in range(2):
        a=(-.159,0,1.464)
        for i in range(8):
            b=(-.235-.066*i,.15+i*(.19 if jet else .113),1.448+sin(i*1.02+j)*.078-i*(.03 if jet else .065+j*.025))
            beam(a,b,.113 if not j else .07,red if not j else orange,.027)
            a=b


def studio(name):
    if name.startswith('pack'):
        setup((3.1,5,2.498),(0,.202,.95),ortho=2.48,mood='studio')
        diver(name[4:])
    elif name=='crew':
        setup((2.79,-6,2.37),(0,0,.97),ortho=3.95,mood='studio')
        for i in [-1,1]:
            with at((i*.75,i*.38,0),(0,0,.1 if i==-1 else 3.22)):
                diver(paint=orange if i==-1 else teal)
    elif name=='needle':
        setup((4,-6,2.63),(0,0,.839),ortho=4.87,mood='studio')
        vehicle('needle',False)
    else:
        setup((6.7,6.1 if name in ('stock','lift') else -7.1,5.832),(0,0,1.214),ortho=7.81,mood='studio')
        vehicle('stock' if name.startswith('step') else name,False,stage=int(name[-1]) if name.startswith('step') else 4)
    box((0,0,-.061),(500,500,.12),sand)
    shoot(name,1260,1120 if name.startswith('pack') else 840)


def choice(name):
    style=name.split('-')[0]
    explode='split' in name
    setup((7.32,-8.76,4.93),(0,0,2.04 if explode else 1.21),ortho=10.93 if explode else 7.69,mood='bay')
    if name.endswith('-aft'):
        cam.location=(6.832,8.66,5.161)
        cam.rotation_euler=(V((0,0,1.241))-cam.location).to_track_quat('-Z','Y').to_euler()
    frames.build(globals(),style,fit='lift' if name.endswith('-aft') else '',exploded=.9 if explode else 0)
    box((0,0,-.286 if explode else -.062),(150,150,.12),sand)
    shoot(name,1600,1032)


def sample(name):
    setup((3.4,4.52,3.07),(0,0,.418 if name in ('seat','wheel') else .203),
          ortho=1.93 if name in ('seat','wheel') else 1.32,mood='bay')
    box((0,0,-.062),(50,50,.12),'45535a')
    if name=='seat':
        with at(rot=(0,0,pi)):
            seat((0,0,0))
    if name=='wheel':
        tire(0,0,.521,.52,1,.661)
    if name=='fan':
        booster((0,0,.24))
    if name=='cargo':
        cage((0,0,.25))
    if name=='pulse':
        with at(scale=1.35):
            turret((0,0,0))
    if name=='magnet':
        box((0,-.11,.23),(.636,.443,.427),iron,.043)
        for s in [-1,1]:
            box((s*.237,.121,.247),(.161,.432,.496),teal,.025)
            box((s*.237,.332,.246),(.165,.071,.452),blue,.01)
        rod((-.202,.07,.23),(.202,.07,.23),.18,black)
        for j in range(9):
            rod((-.166+.041*j,.07,.23),(-.141+.041*j,.07,.23),.188,steel)
    shoot(name,720,592)


for shot in args:
    if shot in ('seat','wheel','fan','cargo','pulse','magnet'):
        sample(shot)
    if shot in ('ride','board','deck','rig','bike','home','build','fen','pass','roof'):
        routes.stage(globals(),shot)
    if shot=='volumes':
        volume.export(OUT.parent/'fleet.js',frames,globals())
    if shot.split('-')[0] in ('keel','spar','mantle'):
        choice(shot)
    if shot in ('cover','sirocco','sound'):
        cover(shot)
    if shot in ('step0','step1','step2','step3','climber','stock','lift','wreck','crew','needle','pack','packjets','packcargo','packmix','packsentry'):
        studio(shot)
