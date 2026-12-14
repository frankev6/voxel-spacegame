"""Drywake III. Shared look development, material layers and camera rigs."""
import math
from math import pi, cos, sin, radians
from pathlib import Path
import random
import sys

here = Path(__file__).resolve().parent
if 'bpy' in sys.modules or __name__ == '__main__':
    # Historic plates and explicit Cycles passes keep their Blender setup.
    import bpy
    from contextlib import nullcontext
    from mathutils import Vector as V, Euler
    sys.path[:0] = [str(here),str(here.parent)]
    name, output = sys.argv[sys.argv.index('--')+1:][:2]
    draft = '--draft' in sys.argv
    sys.argv = sys.argv[:sys.argv.index('--')]
    from render import box, beam, at, mesh, rod, parts, node, lamp, rgb
    import render

    def part(name, pivot=(0,0,0)):
        return nullcontext()

    def socket(name, center=(0,0,0)):
        pass

    def fitting(*args, **kwargs):
        pass

    def scenery():
        return nullcontext()
else:
    from shapes import V, Euler, at, mesh, rod, box, beam
    from model import part, socket, scenery, fitting

rng = random.Random(1173)
rand, pick = rng.uniform, rng.choice
# Material names stay fixed across swatches. No geometry varies with paint.
paint, accent, trim, glass, dial, beacon = 'coat','mark','trim','glass','dial','beacon'
iron, nick, steel, brass, rust = '172026','918c7c','464f51','ac7941','743320'
soot, tyre, rubber, cloth, hide = '090d10','1c2021','292c2b','47453c','69422b'
light, tail, spark = '+ffedbe','+ff3815','+ffad42'
looks = {
    'oxide': ('a23c1e','e1bc72','514d41','143038','+ffad4b','+bbecdc','ffc481','677891','cf9564','393939'),
    'fjord': ('2b536b','bbc8bc','22333a','14212a','+93effa','+ecfc61','daeaff','8b9cc5','7b96ae','232f46'),
    'bruise': ('541d29','d06932','28252a','24181d','+ff5120','+f7ecdc','ff9760','98778b','a86864','26192f')
}
theme = {}
fog = 0
up = V((0,0,1))


def ramp(t, inp, stops):
    n = node(t, 'ValToRGB')
    for i, (pos, value) in enumerate(stops):
        e = n.color_ramp.elements[i] if i<2 else n.color_ramp.elements.new(pos)
        e.position = pos
        e.color = value
    t.links.new(inp, n.inputs[0])
    return n.outputs[0]


def material(key):
    c = theme.get(key,key)
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    t = m.node_tree
    link = t.links.new
    shader = t.nodes.get('Principled BSDF')
    if c.startswith('+'):
        shader = node(t,'Emission',Color=rgb(c[1:]),Strength=5 if key!=light else 8)
    elif key in ('9b6745','e3b686','ad825d','574843'):
        from strata import mineral
        mineral(t,shader,node(t,'NewGeometry').outputs['Position'],rgb(c))
    else:
        # World-scale wear. A dragged low-frequency stain, fine pitting and
        # sparse chips reveal the darker primer beneath enamel.
        ground = key in ('stone','rock','silt','basalt','snow','shale','floor')
        fabric = key in (cloth,hide,rubber,tyre)
        metal = key in (steel,iron,brass,nick,trim)
        coord = node(t,'NewGeometry').outputs['Position']
        def noise(size,fine,stretch=None):
            n = node(t,'TexNoise',Scale=size,Detail=fine,Roughness=.72)
            v = coord
            if stretch:
                vec = node(t,'VectorMath')
                vec.operation='MULTIPLY'
                vec.inputs[1].default_value=stretch
                link(coord,vec.inputs[0])
                v=vec.outputs[0]
            link(v,n.inputs['Vector'])
            return n.outputs['Fac']
        def mix(a,b,fac,operation='MIX'):
            n=node(t,'MixRGB')
            n.blend_type=operation
            for i,v in enumerate((fac,a,b)):
                if isinstance(v,(float,tuple)):
                    n.inputs[i].default_value=v
                else:
                    link(v,n.inputs[i])
            return n.outputs[0]
        base=rgb(c)
        def tint(k):
            return tuple(x*k for x in base[:3])+(1,)
        stain=noise(.53 if ground else 3.7,6,(1,1,4.6) if ground else (4.2,3.4,.54))
        fleck=noise(3.51 if ground else 25,6)
        grain=noise(36 if ground else 236,3)
        chip=mix(stain,fleck,.72)
        worn=ramp(t,chip,[(.29,tint(.21)),(.41,tint(.61)),(.55,tint(1.11)),(.7,tint(1.51))])
        if key in (paint,accent,trim,steel,rust,brass,iron,nick):
            scar=ramp(t,chip,[(.56,(0,0,0,1)),(.581,(1,1,1,1))])
            exposed=mix(rgb('170e0a'),rgb('7e6140' if not metal else '99917d'),grain)
            worn=mix(worn,exposed,scar)
        if key==glass:
            shader.inputs['Specular IOR Level'].default_value=.09
            worn=mix(worn,rgb('1c3740'),.56)
        link(mix(worn,grain,.25,'MULTIPLY'),shader.inputs['Base Color'])
        bump=node(t,'Bump',Strength=.11 if key==glass else .37,
                  Distance=.034 if ground else .0007 if key==glass else .0025)
        link(mix(fleck,grain,.32),bump.inputs['Height'])
        link(bump.outputs['Normal'],shader.inputs['Normal'])
        shader.inputs['Metallic'].default_value=.76 if metal else .31 if key in (paint,accent) else .04
        rough=.34 if key==glass else .38 if metal else .72 if ground or fabric else .53
        link(ramp(t,stain,[(.23,(rough*.6,)*3+(1,)),(.75,(rough*1.34,)*3+(1,))]),shader.inputs['Roughness'])
    if fog:
        depth=node(t,'MapRange')
        depth.inputs[1].default_value=8
        depth.inputs[2].default_value=fog
        depth.inputs[4].default_value=.94
        link(node(t,'CameraData').outputs['View Distance'],depth.inputs[0])
        haze=node(t,'MixShader')
        link(depth.outputs[0],haze.inputs[0])
        link(shader.outputs[0],haze.inputs[1])
        link(node(t,'Emission',Color=rgb(theme['haze']),Strength=.84).outputs[0],haze.inputs[2])
        shader=haze
    link(shader.outputs[0],t.nodes.get('Material Output').inputs[0])
    return m


def finish(w=1700,h=1080):
    mats={}
    for (c,b),(v,f) in parts.items():
        data=bpy.data.meshes.new(c)
        data.from_pydata(v,[],f)
        data.update()
        o=bpy.data.objects.new(c,data)
        scene.collection.objects.link(o)
        for mat in ([c,nick] if c in (paint,accent,trim,iron,rust,steel) else [c]):
            if mat not in mats:
                mats[mat]=material(mat)
            data.materials.append(mats[mat])
        if c=='glass':
            o.visible_glossy=False
        if b:
            mod=o.modifiers.new('Rolled edge','BEVEL')
            mod.segments=3 if b>=.012 else 2
            mod.width=b
            mod.harden_normals=True
            if len(data.materials)>1 and b<=.016:
                mod.material=1
            o.modifiers.new('Plate normals','WEIGHTED_NORMAL')
    r=scene.render
    r.resolution_x=w
    r.resolution_y=h
    r.resolution_percentage=50 if draft else 100
    r.image_settings.file_format='JPEG'
    r.image_settings.quality=96
    r.filepath=output
    bpy.ops.render.render(write_still=True)


def area(p,aim,power,size,c):
    lampdata=bpy.data.lights.new('Soft box','AREA')
    lampdata.energy=power
    lampdata.color=rgb(c)[:3]
    lampdata.shape='DISK'
    lampdata.size=size
    obj=bpy.data.objects.new('Soft box',lampdata)
    scene.collection.objects.link(obj)
    obj.location=p
    obj.rotation_euler=(V(aim)-V(p)).to_track_quat('-Z','Y').to_euler()


def setup(eye,aim,lens=47,ortho=0,look='oxide',mist=0,roll=0,size=1):
    global scene,fog
    fog=mist
    main,mark,band,visor,power,jet,key,fill,air,sky=looks[look]
    theme.update(coat=main,mark=mark,trim=band,glass=visor,dial=power,beacon=jet,
                 stone='645b4d',rock='625347',silt='856549',basalt='393a39',
                 snow='c2c6be',shale='4b4843',floor='32383b',haze=air)
    render.setup(eye,aim,lens,ortho,'bay',roll)
    scene=render.scene
    scene.cycles.samples=4 if draft else 14
    scene.cycles.max_bounces=4
    scene.view_settings.exposure=.18
    for obj in list(scene.objects):
        if obj.type=='LIGHT':
            bpy.data.objects.remove(obj,do_unlink=True)
    t=scene.world.node_tree
    t.nodes.clear()
    link=t.links.new
    bg=node(t,'Background',Color=rgb(fill),Strength=.67 if mist else .36)
    ray=node(t,'LightPath')
    m=node(t,'MixShader')
    link(ray.outputs['Is Camera Ray'],m.inputs[0])
    link(bg.outputs[0],m.inputs[1])
    z=node(t,'SeparateXYZ')
    link(node(t,'TexCoord').outputs['Normal'],z.inputs[0])
    val=node(t,'Math')
    val.operation='ABSOLUTE'
    link(z.outputs['Z'],val.inputs[0])
    horizon=node(t,'Background',Strength=1.06)
    link(ramp(t,val.outputs[0],[(0,rgb(air)),(.44,rgb(sky))]),horizon.inputs[0])
    link(horizon.outputs[0],m.inputs[2])
    link(m.outputs[0],node(t,'OutputWorld').inputs[0])
    if mist:
        lamp((-.68,-.63,.57),key,6.2,.078)
        lamp((.63,.91,.12),fill,2.17,.16)
    else:
        for pos,energy,span,color in [((-3.9,-3.75,7.2),1420,4,'ffdfbe'),
            ((4.1,2.5,4.9),1260,3.25,'bfdeff'),((2.8,-4,2.1),331,4.1,'c7dcff'),
            ((-3,5,1.6),870,2.7,key)]:
            area(V(aim)+V(pos)*size,aim,energy*size*size,span*size,color)
        box((0,0,-.086),(450,450,.162),'floor')
    rng.seed(373)


def bolts(p,q,n,r=.012,c=nick,axis=(0,0,1)):
    for i in range(n):
        a=V(p).lerp(V(q),i/max(n-1,1))
        rod(a,a+V(axis)*r*.76,r,c,6)


def hose(points,r,c=iron,n=10):
    for a,b in zip(points,points[1:]):
        rod(a,b,r,c,n)


def cable(a,b,drop,r=.018,c=iron):
    hose([V(a).lerp(V(b),j/16)-up*(drop*sin(pi*j/16)) for j in range(17)],r,c)


def ring(p,axis,r,wire,c,n=40):
    q=V(axis).to_track_quat('Z','Y')
    hose([V(p)+q@V((cos(i*2*pi/n)*r,sin(i*2*pi/n)*r,0)) for i in range(n+1)],wire,c,8)


def spring(a,b,r):
    v=V(b)-V(a)
    q=v.to_track_quat('Z','Y')
    rod(a,b,r*.45,nick,24)
    rod(a,V(a)+v*.44,r*.68,rubber,24)
    hose([V(a)+v*(.084+i*.004)+q@V((r*cos(i*pi/12),r*sin(i*pi/12),0))
          for i in range(193)],.159*r,accent)
    for f in [0,.848]:
        rod(V(a)+v*f,V(a)+v*(f+.085),r*1.28,steel,20)


def wheel(s=1,detail=True):
    # A 2 x 6 x 6 functional block. The lugs stop just inside the six-cell diameter.
    def disc(a,b,r,c,n=56):
        rod((a*s,0,0),(b*s,0,0),r,c,n)
    disc(-.208,.208,.684,tyre)
    disc(-.228,.228,.621,rubber)
    disc(.225,.234,.589,tyre)
    disc(.233,.238,.401,iron)
    disc(.236,.239,.342,soot)
    for i in range(40 if detail else 24):
        with at(rot=(2*pi*i/(40 if detail else 24),0,0)):
            for j in [-1,1]:
                box((j*.109,-.013*j,.704),(.227,.083 if detail else .121,.081),rubber,.009,(0,0,.266*j))
                box((j*.206,.018*j,.661),(.052,.064,.109),tyre,.006,(.31,0,0))
                if detail:
                    box((j*.088,.005*j,.745),(.043,.049,.006),tyre,0,(0,0,.266*j))
            if detail:
                box((s*.231,0,.563),(.006,.043 if i%4==0 else .013,.047),tyre)
    for r,w,c in [(.565,.006,rubber),(.497,.004,rubber),(.427,.008,iron),(.371,.023,paint),(.317,.009,steel)]:
        ring((.233*s,0,0),(1,0,0),r,w,c,48)
    for i in range(12):
        with at(rot=(i*pi/6,0,0)):
            box((s*.244,0,.219),(.046,.046,.213),steel,.009,(.276,0,0))
            for r in [.115,.37]:
                rod((.243*s,0,r),(.274*s,0,r),.014 if r>.3 else .017,nick,6)
            if detail:
                for j in range(3):
                    box((s*.236,-.065+j*.023,.469),(.005,.014,.038),rubber if i%4 else steel)
    disc(.241,.28,.142,iron,24)
    disc(.28,.295,.088,brass,12)
    disc(.295,.303,.068,steel,12)
    disc(.303,.312,.035,soot,8)


def chair():
    # Service rail, worn pads, perforated side braces and a four-point harness.
    for s in [-1,1]:
        x=s*.192
        box((x,0,.058),(.083,.712,.106),iron,.012)
        box((x,0,.105),(.054,.674,.035),nick,.006)
        for j in range(6):
            box((x,-.219+j*.082,.12),(.059,.023,.01),soot)
    box((0,0,.159),(.58,.636,.116),steel,.023)
    for i in range(6):
        box((0,-.236+i*.087,.247),(.384,.084,.114),hide,.022)
    with at((0,.218,.268),(-.154,0,0)):
        box((0,.055,.383),(.557,.124,.888),iron,.049)
        for j in range(7):
            box((0,-.016,.079+j*.102),(.413,.126,.095),cloth,.024)
            for s in [-1,1]:
                box((s*.144,-.083,.079+j*.102),(.006,.007,.069),hide)
        for s in [-1,1]:
            box((s*.24,-.033,.439),(.109,.255,.71),hide,.037)
            box((s*.3,-.025,.331),(.023,.232,.61),trim,.01)
            bolts((s*.313,-.102,.086),(s*.313,-.102,.563),6,.016,nick,(s,0,0))
            box((s*.126,-.093,.67),(.114,.044,.08),soot,.009)
            beam((s*.126,-.121,.669),(s*.059,-.267,.085),.064,paint,.036,.005)
            box((s*.1,-.177,.423),(.081,.046,.055),steel,.006)
        box((0,.006,.884),(.414,.19,.247),rubber,.042)
        box((0,-.085,.883),(.354,.063,.132),hide,.018)
    for s in [-1,1]:
        box((s*.24,0,.284),(.103,.608,.184),rubber,.044)
        beam((s*.26,-.094,.355),(s*.06,-.059,.334),.071,paint,.028)
        rod((s*.25,.218,.203),(s*.345,.218,.203),.08,steel,26)
        rod((s*.345,.218,.203),(s*.36,.218,.203),.058,brass,12)
    box((0,-.042,.338),(.137,.128,.066),steel,.016)
    box((0,-.05,.375),(.077,.066,.015),accent)


def jet(active=True):
    # +Y exhaust. Service panels, clamps, veins and an inset hot throat.
    box((0,-.28,0),(.478,.187,.48),trim,.016)
    rod((0,-.21,0),(0,.32,0),.215,iron,48)
    for y in [-.215,-.089,.046,.198,.322]:
        rod((0,y,0),(0,y+.029,0),.238,steel,48)
        ring((0,y+.026,0),(0,1,0),.224,.006,brass,32)
    for i in range(16):
        with at(rot=(0,i*pi/8,0)):
            box((0,-.084,.207),(.064,.24,.042),paint if i%4 else brass,.007)
            box((0,.252,.194),(.066,.241,.039),trim,.006,(-.149,0,0))
            box((0,.346,.171),(.051,.092,.02),nick,.004,(-.149,0,0))
            rod((0,.345,.218),(0,.36,.218),.011,nick,6)
    rod((0,.347,0),(0,.35,0),.184,soot,48)
    ring((0,.36,0),(0,1,0),.133,.012,beacon if active else brass)
    for i in range(12):
        with at(rot=(0,i*pi/6,0)):
            box((0,.358,.086),(.022,.009,.078),brass,.002,(0,.25,0))
    rod((0,.352,0),(0,.373,0),.051,dial if active else iron,24,.026)
    for s in [-1,1]:
        hose([(s*.174,-.278,.177),(s*.193,-.094,.218),(s*.187,.094,.176)],.016,brass)


if __name__=='__main__':
    if name in ('wheel','seat','jet'):
        setup((3.6,4.26,2.98),(0,0,{'wheel':.72,'seat':.596,'jet':.272}[name]),
              ortho={'wheel':2.03,'seat':1.73,'jet':1.24}[name],size=.47)
        if name=='wheel':
            with at((0,0,.748)):
                wheel()
        elif name=='seat':
            with at(rot=(0,0,pi)):
                chair()
        else:
            with at((0,0,.259)):
                jet()
        finish(1120,940)
    if name.startswith(('kit-','tray-')):
        import kits
        kits.shot(name)
    if name.startswith('pack') or name in ('caisson','rook','diver'):
        import crew
        crew.shot(name)
    if name.startswith(('storm-','base','summit')):
        import reach
        reach.shot(name)
    if name in ('needle','vandal','float','disc','breaker','leap'):
        import salvage
        salvage.shot(name)
    if name=='overlook':
        import reach
        reach.overlook()
    if name in ('aim','fit'):
        import reach
        reach.fitting(name=='fit')
    if name in ('climb','arch','bore','launch'):
        import desert
        desert.shot(name)
    if name.startswith('part-') or name in ('ballast','kite','splinter'):
        import expedition
        expedition.shot(name)
    if name.startswith(('yard','flood')) or name=='crossing':
        import sites
        sites.shot(name)
    if name.startswith('cut-'):
        import strata
        strata.breach(int(name[-1]))
