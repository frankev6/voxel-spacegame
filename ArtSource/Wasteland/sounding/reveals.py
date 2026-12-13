"""Sounding Lake | exploratory scale plates. Blender 5.2, no imported art."""
from pathlib import Path
import sys, math
here = Path(__file__).resolve().parent
out = here.parents[2] / 'Logs/lake/creature-studies'
out.mkdir(exist_ok=True,parents=True)
shots = sys.argv[sys.argv.index('--')+1:]
save_scenes = '--save-scenes' in shots
if save_scenes:
    shots.remove('--save-scenes')
sys.argv = ['blender','--','study',str(out)]
sys.path[:0] = [str(here),str(here.parent/'r2'),str(here.parent/'treatments')]
import studio as st
from studio import *
import crew, kits, strata, desert, looks, daylight, surfaces
import graph as g
from surfaces import practical

coal, shale, slate, tarn = '101628','243147','38495a','41635e'
shell, verdigris, ocher, oxid = 'ffdea4','67c6b7','db8643','a6342c'
cyan, amber, coral = '+43eedd','+ff9b28','+ff3115'
rock = [shale,shale,coal,slate,tarn]


def blockwall(x,y,z,w,d,h,flip=1):
    for j in range(14):
        size=rand(.62,1.1)
        dz=(j+.4)*h/14
        box((x+rand(-.09,.09)*w,y+rand(-.09,.09)*d,z+flip*dz),
            (w*size,d*(1.55-size*.62),h*rand(.081,.17)),pick(rock))
        for k in range(5):
            box((x+rand(-.44,.44)*w,y-d*(.81-size*.31),z+flip*dz+rand(-.025,.025)*h),
                (w*rand(.1,.38),d*rand(.07,.21),h*rand(.014,.061)),pick(rock))


def school(x,y,z,n,spread=1):
    for i in range(n):
        dx=rand(-9,9)*spread
        f=1-abs(dx/(11*spread))
        pos=x+dx,y+rand(-5,5),z+2*sin(.34*dx)+rand(-3,3)*f
        k=rand(.41,1.45)
        with at(pos,(0,-.54*cos(dx*.34),.1),k):
            box((0,0,0),(1,.15,.32),coal)
            box((-.43,0,.11),(.31,.24,.18),tarn)
            box((.21,-.084,0),(.22,.05,.07),cyan if i%6==0 else ocher)
            for s in (-1,1):
                beam((-.38,0,0),(-.82,0,s*.28),.11,shale)


def ledge(eye,aim,name,near):
    # Frame the scale figure with the same broken basalt in each proposal.
    d=V(aim)-V(eye)
    angle=math.atan2(d.x,d.y)
    with at(eye,(0,0,-angle),1 if near else 1.42):
        ground=6*d.z/d.xy.length-1.55
        for s in (-1,1):
            for j in range(14):
                x=rand(6,19)
                y=rand(4,22)
                blockwall(s*(x+.6*y),y,ground-25,rand(3,9),rand(3,9),rand(13,32))
        for j in range(32):
            blockwall(rand(-6,-.1),rand(2,6),ground-5,1.8,3,rand(4.15,4.9))
        box((-2,5.7,ground-.54),(4,2.4,1.04),slate)
        with at((-2,6,ground),(0,0,pi+.34),1 if near else .67):
            crew.suit()
        for j in range(52):
            x,y=rand(-5,-.3),rand(4,7)
            size=rand(.04,.26)
            box((x,y,ground),(size,.72*size,size*.66),pick(rock))
        for j in range(150):
            x,y=rand(-5,-3),rand(4,7)
            h=rand(.16,1.18)
            beam((x,y,ground-.26),(x+.32*h,y,ground+h),.055,pick([oxid,tarn,verdigris]))
            if j%7==0:
                box((x+.32*h,y,ground+h),(.047,.11,.075),cyan)
        for j in range(32):
            a=rand(0,1)
            r=rand(.009,.032)
            box((-2+rand(-.33,.33)+a*.25,6,ground+(1.84 if near else 1.19)+a*2),(r,r,r),pick([verdigris,shell,cyan]))
        for i in range(530):
            y=rand(2,70)
            z=rand(-.47,.65)*y+ground
            r=rand(.00037,.00148)*y
            box((rand(-1,1)*y,y,z),(r,r,r),pick([cyan,slate,verdigris,shell,shell]))
    practical(V(eye)+V((-2,4,ground+2)),'ffad73',135,1.4)


def surface(key):
    if key.startswith('+') and key not in daylight.enamel:
        st.theme[key]=key[1:]
    return surfaces.physical(key,daylight.enamel)


def frame(shot):
    from forge import bodies, stage
    if shot.rstrip('2') in bodies:
        stage(shot)
        return
    name=shot.rstrip('2')
    near=shot.endswith('2')
    eye,aim,lens={
        'sounder':((0,-13,4),(0,48,13),24),
        'sounder2':((-16,8,9),(0,52,14),20),
        'shroud':((1,-20,2),(0,55,19),22),
        'shroud2':((-11,14,4),(2,51,18),21),
        'forge':((-8,-19,3),(0,46,15),22),
        'forge2':((5,13,7),(-8,47,12),21)
    }[shot]
    sky,fog,rim={'sounder':('010717','084965','78ebef'),
                 'shroud':('060b27','362665','87a9ff'),
                 'forge':('161025','722334','ff9353')}[name]
    st.setup(eye,aim,lens=lens,mist=170)
    sc=st.scene
    looks.remove_lights(sc)
    looks.sky(sc,fog,sky,rim,None,'89bef0',.34,1,(.1,.6,1),.018)
    lamp((-.65,-.63,.8),rim,2.15,.16)
    lamp((.43,-.54,-.31),'6ba7ff',.94,.19)
    habitat(name)
    {'sounder':sounder,'shroud':shroud,'forge':forge}[name]()
    if not near:
        ledge(eye,aim,name,near)
    else:
        v=(V(aim)-V(eye)).normalized()
        right=v.cross(V((0,0,1))).normalized()
        p=V(eye)+v*9-right*3.2-V((0,0,1.55))
        with at(p,(-.58,0,pi+math.atan2(-v.x,v.y)-.18)):
            crew.suit()
            for j in range(160):
                a=rand(0,1)
                scale=rand(.009,.035)
                box((pick([-.25,.25])+rand(-.4,.4)*a,.34+rand(-.16,.16)*a,.86-2.23*a),
                    (scale,scale,scale),pick([cyan,verdigris,shell]))
        practical(p+V((0,-2,1)),'ffc174',145,2)
    expose(sc,shot,fog,rim,near)


def expose(sc,shot,fog,rim,near,rolled=False,material=surface):
    looks.model(sc,material,rolled)
    sc.camera.data.clip_end=500
    layer=sc.view_layers[0]
    layer.use_pass_z=layer.use_pass_normal=layer.use_pass_emit=True
    sc.cycles.samples,sc.cycles.max_bounces=(7 if rolled else 5),2
    sc.view_settings.view_transform='Khronos PBR Neutral'
    sc.view_settings.look='None'
    sc.view_settings.exposure=-.46 if rolled else -.22
    if rolled:
        for o in sc.objects:
            if o.type=='MESH' and not o.modifiers:
                o.data.set_sharp_from_angle(angle=.62)
                o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons))
    r=g.compositor(sc)
    image,depth=r['Image'],r['Depth']
    grain,dots=daylight.paper(image,False)
    shade=g.inv(g.remap(g.lum(image),.04,.29))
    col=g.mix(image,'0b1431',g.mul(g.mul(dots,shade),.24))
    col=g.mix(col,'080e23',g.mul(g.contours(r,False),.86))
    far=g.power(g.remap(depth,6,122 if not near else 86),1.58)
    col=g.mix(col,fog,g.mul(.88,far))
    x,y,_=g.spl(g.coords(image))
    ray=g.add(g.mul(x,.018),g.mul(y,-.009))
    shaft=g.power(g.sat(g.add(.34,g.add(g.mul(.43,g.sinn(ray)),g.mul(.23,g.sinn(g.mul(3.6,ray)))))),4.)
    col=g.plus(col,rim,g.mul(g.mul(shaft,g.remap(depth,4,64)),g.mul(.069,g.remap(y,0,540))))
    col=g.prod(col,g.add(.921,g.mul(grain,.157)))
    g.out(g.glow(col,.3,.22,1.18))
    sc.render.resolution_x,sc.render.resolution_y,sc.render.resolution_percentage=(1280,720,100) if rolled else (960,540,100)
    sc.render.image_settings.file_format='JPEG'
    sc.render.image_settings.quality=94
    sc.render.filepath=str(out/(shot+'.jpg'))
    if save_scenes:
        sc.render.filepath='//'+shot+'.jpg'
        bpy.ops.wm.save_as_mainfile(filepath=str(out/(shot+'.blend')),compress=True)
        sc.render.filepath=str(out/(shot+'.jpg'))
    bpy.ops.render.render(write_still=True)




# Metres above the deep floor. The body of the vault extends up beyond
# this enclosed lower gallery. No sunlight, only bioluminescence.
def habitat(name):
    for j in range(62):
        y=rand(8,112)
        x=rand(-95,95)
        blockwall(x,y,-14,rand(7,29),rand(9,29),rand(5,14))
        blockwall(x,y,64,rand(8,28),rand(8,24),rand(7,22),-1)
    for s in [-1,1]:
        for j in range(19):
            y=rand(12,99)
            x=s*rand(30,74)
            blockwall(x,y,-19,rand(5,17),rand(6,16),rand(14,41))
            blockwall(x,y,63,rand(5,17),rand(6,16),rand(18,31),-1)
        for j in range(27):
            x=s*rand(6,17)
            y=rand(7,23)
            blockwall(x,y,-12,rand(1,4),rand(2,6),rand(8,16))
            blockwall(x,y,35,rand(1,4),rand(2,4),rand(7,15),-1)
    for j in range(160):
        x,y=rand(-62,62),rand(16,100)
        h=rand(3,16)
        box((x,y,53-h*.5),(rand(.2,2),rand(.5,2),h),pick(rock))
    for j in range(180):
        x,y=rand(-22,22),rand(6,42)
        h=rand(2,7)
        c=amber if name=='forge' else cyan
        box((x,y,h-5),(.19,.16,h*.32),pick([tarn,slate,shell,c]))
    practical((0,25,6),'559ade',7500,9)


def barb(a,b,r,c,curve=(0,0,0),n=8):
    a,b,curve=V(a),V(b),V(curve)
    last=a
    for j in range(n):
        f=(j+1)/n
        p=a.lerp(b,f)+curve*sin(f*pi)
        beam(last,p,r*(1-j/n)**.84,c)
        last=p


def lobe(p,w,d,h,color):
    # Stepped cross sections give thick shell with an irregular contour.
    for j in range(-6,7):
        f=j/6.6
        s=(1-f*f)**.55
        box(V(p)+V((0,d*.5*f,0)),(w*s,d/12,h*s),color)
        box(V(p)+V((0,d*.5*f,0)),(w*.79*s,d/12,h*1.25*s),color)


def sounder():
    scale,shadow,hide,blood='385765','192031','294053','760d2d'
    with at((4,52,15),(0,0,-.81)):
        for j in range(88):
            f=j/88
            w=9*(1-f)**.68
            p=V((-50*f*f,j*.79,14*sin(f*5.7)))
            box(p,(w*1.85,1.6,w*1.41),hide)
            box(p,(w*1.39,1.9,w*1.88),shadow)
            for s in (-1,1):
                with at(p,(0,0,f*.9)):
                    for k in range(4):
                        a=(.3+k*.48)
                        box((s*w*sin(a),0,w*cos(a)),(.47*w,1.15,1.6),
                            pick([scale,hide,tarn,shadow]),0,(.31,s*a,0))
                    if j%3==0:
                        barb((w*.82*s,0,w*.43),(w*1.45*s,w*1.3,w*1.65),w*.19,slate)
                    if j%2==0:
                        box((s*w,0,0),(.72,.32,w*.56),coral if j%4 else amber)
                    if j<21:
                        barb((s*w*.65,0,-2),(s*(22-j*.65),14,-11+j*.34),1.54,scale,(s*3,0,-2))
            barb(p+V((0,0,w*.82)),p+V((0,w,.98*w+6*w/9)),w*.22,scale)
        # Open shear jaws, with two rows of inward-curved mineral cutters.
        for j in range(42):
            f=j/41
            y=-f*23
            width=9.23-5.4*f**1.9
            high=4+3.21*sin(pi*f)-2.6*f
            low=-4.18-8*f+.52*sin(f*pi)
            roof=.92+2*(1-f)
            chin=-1.5-8*f
            box((0,y,high),(2*width,.83,2*(high-roof)),hide)
            box((0,y,high+1.6),(1.47*width,.83,2*(high-roof)),scale)
            box((0,y,roof), (2*width,.83,.66),blood)
            box((0,y,low),(1.92*width,.82,2*(chin-low)),shadow)
            box((0,y,chin),(1.7*width,.83,.52),blood)
            for s in (-1,1):
                for k in range(4):
                    z=roof+(high-roof)*(.18+.42*k)
                    x=width+.53*sin(1.26*k)
                    box((s*x,y,z),(1.52,.72,(high-roof)*.5+.31),pick([hide,shadow,scale,tarn]),0,(.16,0,.19*s))
                box((s*width*.9,y,low),(1.48,.72,3.4),pick([scale,hide,shadow]))
                if j%2 and j>6:
                    d=rand(1.3,3.5)*(1 if j<37 else 1.48)
                    barb((s*width*.94,y,roof),(s*width*.82,y+1,roof-d),.69,shell,(s*.4,-.39,0))
                    barb((s*width*.84,y,chin),(s*width*.81,y+.26,chin+d*.69),.51,'ffc497')
                if j%4==0:
                    box((s*width*.89,y,low+.75),(1.92,.46,.39),coral)
        lobe((0,-3,.2),16,11,11,blood)
        for i in range(-6,7):
            for s in (-1,1):
                barb((i*.62,-23,1.7 if s>0 else -9.7),
                     (i*.61,-23.3,1.7-rand(2,4.8) if s>0 else -9.7+rand(1.4,3.1)),.54,shell,(0,-.64,0))
        for s in [-1,1]:
            # Back-swept polar crests, small hunting eyes and hot lateral slits.
            for j in range(4):
                x=s*(8-j*.4)
                barb((x,-7+j,7),(s*(14-j*.61),9+j,18-j*.21),2.37,scale,(s*2,0,2))
                barb((x,-7+j,7.9),(s*(14-j*.61),8+j,18.7-j*.21),.39,shell,(s*2,0,2))
            for k in range(80):
                f=rand(.02,.9)
                x=9.3-5.1*f*f
                z=6+2.11*sin(f*pi)-3.31*f+rand(-3,2)
                box((s*x,-f*23,z),(.63,.67,.51),pick([shadow,slate,tarn,scale]))
            for j in range(6):
                p=V((s*(9.4-j*.159),-6-j*.88,6.2-.39*j))
                lobe(p,1.65,1.9,1.71,coal)
                lobe(p+V((s*.87,-.26,0)),.62,.45,.63,amber)
            for j in range(7):
                a=V((9.2*s,-j*.69,1))
                barb(a,a+V((s*(2+.59*j),8,-7-j)),1.3,oxid,(s*2,0,0))
                barb(a+V((s*.45,0,0)),a+V((s*(2.6+.59*j),8,-7-j)),.31,coral,(s*2,0,0))
    practical((-8,42,12),'ff381a',5500,3)
    practical((-6,29,25),'63e7ff',17600,7)
    practical((20,40,30),'4ee9ff',55000,9)
    school(15,30,8,53,.72)


def shroud():
    # A single cuttlefish head above long feeding veils. The spreading
    # fans are lined with individual feather scales over a dark membrane.
    pearl,plum,reed='f4dcca','461739','74415d'
    with at((1,53,21),(0,.03,.14)):
        lobe((0,4,1),15,14,18,plum)
        for j in range(46):
            f=j/45
            z=-11+22*f
            w=2+6*(sin(pi*f)**.81)
            box((0,-2-3*sin(pi*f),z),(w*1.64,6,.67),coal)
            for s in (-1,1):
                x=s*w*.79
                box((x,-4,z),(w*.39,5,.76),reed)
                mask=1-abs(.62-f)
                x*=mask
                box((x,-7-.68*sin(f*5),z),(w*.57,2,.63),pick([shell,pearl,'d7a799']))
                if 6<=j<=27:
                    barb((x,-8,z),(x*.36,-10,z-1.6),rand(.29,.6),pearl)
                if j%4==0:
                    box((x*.77,-8.91,z),(.5,.31,.25),cyan)
        for s in [-1,1]:
            # Black cheek cavities and offset clusters of tiny pin lights.
            lobe((s*3.6,-8.2,3.2),4.6,3.5,4.1,coal)
            for k in range(5):
                x=s*(2.4+.56*k)
                lobe((x,-9.9,3.3+.42*k),.32,.65,.97,cyan)
            for k in range(7):
                barb((s*(k+.32),-6,7),(s*(6+k*1.8),-4,rand(12,22)),1.5,pearl,(-s*3,2,1))
            for i in range(52):
                f=i/51
                x=(33-19*f+6*sin(4*f)+rand(-1.6,1.6))*s
                y=6+6*cos(6*f)
                z=22-f*49
                p=V((3*s,1,6-13*f))
                tip=V((x,y,z))
                bend=V((s*5,-8,2))
                for k in range(17):
                    a=k/17
                    b=a+.065
                    u=p.lerp(tip,a)+sin(a*pi)*bend
                    v=p.lerp(tip,b)+sin(b*pi)*bend
                    w=1.75-.92*a
                    c=plum if i%4 else reed
                    if k>13: c=pearl if i%2 else 'bb759a'
                    if k==11+round(sin(f*9)): c='cc4d61'
                    beam(u,v,w,c)
                    if i%4==0:
                        beam(u+V((0,-.93,0)),v+V((0,-.93,0)),.39,pearl)
                        if k%3==0: box(u+V((0,-1.24,0)),(.29,.23,.35),cyan)
            for j in range(24):
                p=V((s*(2+.36*j),-1+rand(-2,2),-3))
                l=rand(9,19)
                for k in range(24):
                    a=k/24
                    q=p+V((.77*sin(a*6+j*.21)*s,-.44,-l/24))
                    beam(p,q,.89-.71*a,plum if j%4 else pearl)
                    if k%4==0: box(q+V((0,-.48,0)),(.16,.19,.19),cyan)
                    p=q
            for i in range(3):
                barb((s*2,2,-3),(s*(9+i*7),-16,-19+i*6),1.23,pearl,(s*(6+i*2),0,-7),29)
    practical((0,25,23),'9caaff',37000,12)
    practical((0,34,12),'ff345d',6400,4)
    school(20,29,7,45,.75)


def forge():
    # A benthic ambush predator with a bulldozer lower jaw. Deep armour
    # carries an entire colony of tube worms around its breathing chimneys.
    rust,ochre,iron,ember='892531','da6b2a','322735','ffac39'
    with at((1,56,1),(0,0,.31)):
        lobe((0,5,13),42,44,21,iron)
        for j in range(330):
            x=rand(-18,18)
            y=rand(-12,23)
            r=(x*x+(y-5)**2)**.5
            if r>19: continue
            h=25-.027*r*r+rand(-1,2)
            box((x,y,h-4),(rand(3,7),rand(3,7),8),pick([rust,iron,oxid,shale]))
            if j%4:
                barb((x,y,h-1),(x*1.2,y+4,h+rand(4,9)),1.72,pick([ocher,oxid,rust]))
            else:
                height=rand(3,16)
                for k in range(12):
                    a=k/12
                    w=rand(2,2.72)*(1-a*.52)
                    box((x,y+.25*k,h+height*a-1),(w,w,2.2),pick([iron,shale,rust]))
                box((x,y+2.8,h+height-.7),(1,1,.61),amber)
                for k in range(22):
                    r=rand(.09,.34)
                    box((x+rand(-1,1),y+2.84+rand(-1,1),h+height+rand(0,6)),(r,r,r),pick([amber,oxid,coal]))
        for s in [-1,1]:
            for i in range(4):
                y=14-i*9
                joint=V((s*(21+i*1.9),y-3,15-i))
                foot=V((s*(26+i*.8),y-11,-3))
                barb((s*14,y,10),joint,8,rust,(s*1,0,4))
                barb(joint,foot,7,iron,(s*3,-3,0))
                for j in range(6):
                    p=joint.lerp(foot,j/6)
                    barb(p,p+V((s*(5-j*.44),-4,4)),2.3,ochre)
                lobe(joint,8,8,6,rust)
            lobe((s*10,-10,14),16,22,14,rust)
            for j in range(11):
                x=s*(5+j*.98)
                z=16+3.1*sin(j*.31)
                barb((x,-19,z),(x*1.66,-15,z+7),2.27,oxid,(0,-1.3,0))
                lobe((x,-20,z-2.05),1.7,2.1,2.21,iron)
                lobe((x,-21.16,z-2),.59,.55,1.19,amber)
                barb((x,-18,8),(x*1.52,-28,rand(5,9)),1.6,ochre,(s*1,0,1))
            barb((s*11,-19,8),(s*7,-27,24),4.2,shell,(s*2,-3,0),22)
            barb((s*13,-16,10),(s*28,-18,33),2.7,oxid,(s*5,-6,0),23)
        lobe((0,-16,8),24,14,11,coal)
        lobe((0,-19,5),32,12,7,rust)
        for j in range(-19,20):
            f=j/19
            y=-23+3*f*f
            x=f*10
            a=12+3*(1-f*f)
            box((x,y,10.3),(.72,2.81,5.2),coal)
            box((x,y-1.34,10.3),(.24,.36,rand(1.6,3.4)),coral if j%3 else oxid)
            barb((x,y-1,a),(x*.89,y-2.6,a-rand(2,4.6)),.51,shell)
            barb((x,y-1.48,6.93),(x*.94,y-3,rand(8.5,11.2)),.48,ember)
            box((x,y-1.5,4),(.52,1.33,rand(3,6)),pick([iron,oxid,rust]))
            box((x,y-1,15.3),(.61,2,rand(1.1,4.6)),pick([iron,rust,ochre]))
    practical((0,27,7),'ff691e',14000,6)
    practical((-8,30,25),'59d2ff',29600,12)
    school(-17,20,15,47,.61)


for shot in shots:
    frame(shot)
