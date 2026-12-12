"""WLD-020 concept plates. Blender 5.2, see the adjacent README."""
from pathlib import Path
import sys, math, importlib
here = Path(__file__).resolve().parent
dest = here.parents[2] / "docs/design/wasteland/crossings"
dest.mkdir(parents=True, exist_ok=True)
place, *shots = sys.argv[sys.argv.index('--')+1:]
sys.path[:0] = [str(here), str(here.parent/'r2'), str(here.parent/'treatments')]
sys.argv = ['blender', '--', 'study', str(dest)]
import studio as st
from studio import *
import kits, crew, strata, desert
import looks, daylight, graph as g, surfaces
from surfaces import practical


def diver(p, yaw=pi, burn=False):
    with at(p, (0,0,yaw)):
        crew.suit(burn=burn)


def keel(p, yaw=pi):
    with at(p, (0,0,yaw)):
        kits.keel(2)


def water(x, y, z, width, depth):
    box((x,y,z-.15), (width,depth,.30), '087f89')


def surface(key):
    if key.startswith('+') and key not in daylight.enamel:
        st.theme[key] = key[1:]
    mat = surfaces.physical(key, daylight.enamel)
    if key == '087f89':
        t = mat.node_tree
        bs = t.nodes.get("Principled BSDF")
        bs.inputs['Metallic'].default_value = .49
        for k in ('Roughness','Normal'):
            t.links.remove(bs.inputs[k].links[0])
        bs.inputs['Roughness'].default_value = .16
        g.tuse(t)
        waves = g.noise(g.vmul(g.node('NewGeometry').outputs['Position'], (.54, 3, .5)), 1.84, 4)
        bump = g.node('Bump')
        g.feed(waves, bump.inputs['Height'])
        g.feed(.21, bump.inputs['Strength'])
        g.feed(.1, bump.inputs['Distance'])
        g.feed(bump.outputs['Normal'], bs.inputs['Normal'])
    return mat


def stage(sc, mood):
    looks.remove_lights(sc)
    if mood == 'sundown':
        looks.sky(sc,'ff732c','332767','ffedab','f0674e','a8a8ed',.74,4,(-.17,1,.13),.081)
        lamp((-.74,.65,.21),'ff8a42',7.9,.074)
        lamp((.24,-.60,.39),'b6afff',1.23,.15)
    elif mood == 'grotto':
        looks.sky(sc,'baffff','57c9ef','fff9d1','e5ffff','91e4ff',.86,3,(.08,.17,1),.09)
        lamp((-.15,-.22,1),'fff0bd',6.4,.06)
        lamp((.7,-.49,.24),'77d4ff',.73,.18)
    elif mood == 'nocturne':
        looks.sky(sc,'95426b','111045','f8ffff',None,'9fafff',.50,3,(-.22,1,.2),.077,night=1.5)
        lamp((-.61,.47,.38),'76cfff',3.75,.05)
        lamp((.36,-.76,.17),'ff7553',1.45,.08)
    else:
        daylight.light_metal(sc, False)


def grade(sc, mood, distance):
    # Longer views than the vehicle studies. Leave a half-tone on nearby shadows.
    fog = {'sundown':'ec704c', 'grotto':'3e9caa', 'nocturne':'354ea2'}.get(mood, 'ffb77c')
    r = g.compositor(sc)
    image, depth = r['Image'], r['Depth']
    grain, dots = daylight.paper(image, False)
    shade = g.inv(g.remap(g.lum(image),.03,.35))
    col = g.plus(image,'232064',g.mul(.23,shade))
    col = g.mix(col,'231c40',g.mul(g.mul(dots,shade),.21))
    col = g.mix(col,'100f2a',g.mul(g.contours(r,False),.78))
    far = g.mul(g.gt(1400,depth),g.power(g.remap(depth,8,distance),.85))
    col = g.mix(col,fog,g.mul(.80,far))
    col = g.prod(col,g.add(.922,g.mul(grain,.156)))
    g.out(g.glow(col,.24,.19,1.32))


module = importlib.import_module(place)
for shot in map(int, shots or [1,2,3]):
    st.setup((0,-8,3),(0,0,2),mist=125)
    sc = st.scene
    mood = module.mode if isinstance(module.mode,str) else module.mode[shot-1]
    stage(sc,mood)
    eye, aim, lens = module.build(shot)
    cam = sc.camera
    cam.location = eye
    cam.rotation_euler = (V(aim)-V(eye)).to_track_quat('-Z','Y').to_euler()
    cam.data.lens, cam.data.clip_start = lens, .045
    layer = sc.view_layers[0]
    layer.use_pass_z = layer.use_pass_normal = layer.use_pass_emit = True
    sc.cycles.samples, sc.cycles.max_bounces = 6, 3
    sc.view_settings.view_transform = 'Khronos PBR Neutral'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = -.18
    sc.render.threads = 5
    looks.model(sc,surface,False)
    grade(sc,mood,getattr(module,'haze',[160,118,92])[shot-1])
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1152,648,100
    sc.render.image_settings.file_format='JPEG'
    sc.render.image_settings.quality=94
    sc.render.filepath=str(dest / f'{place}{shot}.jpg')
    print('SHOT',place,shot,sc.render.filepath,flush=True)
    bpy.ops.render.render(write_still=True)
