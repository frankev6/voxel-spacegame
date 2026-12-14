"""Blender side of run.py --recipe. Build once, then move only the camera."""
from pathlib import Path
import runpy
import subprocess
import sys
import time

here = Path(__file__).resolve().parent
source, dest, renderer, variant, started, *numbers = sys.argv[sys.argv.index('--')+1:]
sys.path[:0] = [str(here), str(here.parent/'treatments'), str(Path(source).parent)]
sys.argv = ['blender', '--', 'study', dest]
import studio as st
from studio import *  # r2 parts import the drawing functions from __main__
import kits, crew, strata, desert
import daylight, looks, surfaces, graph as g
import metal


def elapsed():
    return f'{time.time()-float(started):.3f}s'


def material(key):
    if key.startswith('+'):
        st.theme[key] = key[1:]
    mat = surfaces.physical(key, daylight.enamel)
    color = int(st.theme[key].lstrip('+'), 16)
    if st.theme[key].startswith('+'):
        color |= 1 << 24
        mat.node_tree.nodes['Emission'].inputs['Strength'].default_value = 7
    group = 0
    if key in looks.sand or key in looks.rocks:
        group = 1
    elif key in (paint, trim, iron, rust, steel, accent, crew.ivory):
        group = 2
    paints[mat.name] = (color, group)
    return mat


def frame(view):
    eye, aim, lens = study['VIEWS'][view-1]
    cam = sc.camera
    cam.location = eye
    cam.rotation_euler = (V(aim)-V(eye)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = lens
    sc.view_layers[0].update()
    return V(aim)


def cycles():
    gpu = 'METAL' if sys.platform == 'darwin' else 'OPTIX'
    worker = runpy.run_path(str(here.parents[2]/'tools/drywake-blender-preview.py'))
    try:
        print(worker['select_gpu'](bpy, gpu))
        sc.cycles.device = 'GPU'
    except (RuntimeError, TypeError, ValueError) as exc:
        print('FALLBACK', gpu, exc, 'using Cycles CPU')
        gpu = sc.cycles.device = 'CPU'
    sc.render.use_persistent_data = len(views) > 1
    for i in views:
        frame(i)
        path = Path(dest)/f'cycles-{i}.png'
        sc.render.filepath = str(path)
        if 'FINISHED' not in bpy.ops.render.render(write_still=True) or not path.is_file():
            raise RuntimeError(f'Cycles failed for view {i}')
        print('DRAFT Cycles', gpu, elapsed(), path, flush=True)


def grade():
    passes = g.compositor(sc)
    raw, z = passes['Image'], passes['Depth']
    grain, dots = daylight.paper(raw, False)
    shade = g.inv(g.remap(g.lum(raw), .009, .19))
    col = g.plus(raw, '1a2042', g.mul(.17, shade))
    col = g.mix(col, '131732', g.mul(g.mul(shade, dots), .13))
    ink = g.mul(g.contours(passes, False), g.sub(.66, g.mul(.40, g.remap(z, 6, 32))))
    col = g.mix(col, '10132a', ink)
    # The compositor blends in linear light. Keep foreground enamel out of the haze.
    mist = g.mul(g.gt(1599, z), g.power(g.remap(z, fog*.12, fog*1.94), 1.76))
    col = g.mix(col, sky[0], mist)
    g.out(g.glow(g.prod(col, g.add(.952, g.mul(grain, .096))), .17, .15, 1.21))


st.setup((0, -8, 3), (0, 0, 2), mist=1)  # Skip the studio turntable floor.
sc = st.scene
looks.remove_lights(sc)
study = runpy.run_path(source)
direct = set(sc.objects) != {sc.camera}
views = list(map(int, numbers))
if max(views) > len(study['VIEWS']):
    raise ValueError(f"{source} has only {len(study['VIEWS'])} views")
sky = study.get('SKY', ('ffc39c', '287ac9', 'ffe2b7'))
fog = study.get('FOG', 85)
sun = V(study.get('SUN', (-.55, -.7, .8))).normalized()
looks.sky(sc, *sky, 'fff2db', 'a3caff', .76, where=sun, disc=2.5)
lamp(sun, sky[2], 5.1, .045)
lamp((-sun.x, -sun.y, .38), '88c8ff', 1.6, .15)
sc.camera.data.clip_start = .031
sc.view_settings.view_transform = 'Khronos PBR Neutral'
sc.view_settings.look = 'None'
sc.view_settings.exposure = -.26
sc.render.resolution_x, sc.render.resolution_y = metal.width, metal.height
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.compression = 10
sc.cycles.samples, sc.cycles.max_bounces = 4, 3
layer = sc.view_layers[0]
layer.use_pass_z = layer.use_pass_normal = layer.use_pass_emit = True
grade()


def lights():
    return [(tuple(o.rotation_euler), o.data.energy, tuple(o.data.color), o.data.angle, o.hide_render)
            for o in sc.objects if o.type == 'LIGHT' and o.data.type == 'SUN']


original = set(sc.objects), lights()
print('Ready for modeling', elapsed(), flush=True)
study['build'](int(variant))
print('Built recipe', elapsed(), flush=True)
direct |= (set(sc.objects), lights()) != original
paints = {}
looks.model(sc, material)
print('Assembled stage', elapsed(), flush=True)
if renderer != 'cycles':
    try:
        if study.get('CYCLES_ONLY') or direct:
            raise RuntimeError(study.get('CYCLES_ONLY') or 'custom Blender objects or lights')
        lens = sc.camera.data
        if (lens.type != 'PERSP' or lens.sensor_fit == 'VERTICAL' or lens.shift_x or lens.shift_y
                or lens.dof.use_dof or sc.camera.constraints or sc.camera.parent):
            raise RuntimeError('custom Blender camera')
        cameras = []
        for i in views:
            aim = frame(i)
            cameras.append(metal.camera(sc.camera, aim, sun, sky, fog))
        paths = [Path(dest)/f'fast-{i}.png' for i in views]
        metal.render(cameras, paints, paths)
        for path in paths:
            print('DRAFT Metal', elapsed(), path, flush=True)
    except (OSError, RuntimeError, subprocess.SubprocessError) as error:
        print('FALLBACK', error, 'using Cycles')
        renderer = 'cycles'
if renderer != 'fast':
    cycles()
