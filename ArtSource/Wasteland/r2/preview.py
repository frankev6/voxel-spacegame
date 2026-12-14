"""Python and optional Blender study runner. Build once, then move only the camera."""
from contextlib import suppress
import hashlib
import json
import os
from pathlib import Path
import runpy
import subprocess
import sys
import time
import traceback

here = Path(__file__).resolve().parent
source, dest, renderer, variant, started, *numbers = sys.argv[sys.argv.index('--')+1:]
options = json.loads(numbers[-1]) if '--pv' in numbers else {}
if options:
    numbers = numbers[:-2]
folder = Path(dest)
watch = options.get('watch', 0)
settings = options.get('pairs', [{}])
# A disposable copy can still import shared study pieces. Its local edits take precedence.
sys.path[:0] = [str(here), str(here.parent/'treatments'), str(Path(source).parent), str(here.parent/'studies')]
standalone = '--standalone' in sys.argv
sys.argv = ['blender', '--', 'study', dest]
if standalone:
    import numpy  # Reuse the installed packages' bytecode before reading local helpers.
    # A same-size helper edited twice in a second can otherwise have stale .pyc.
    sys.pycache_prefix = str(folder/'bytecode')
    sys.dont_write_bytecode = True
import studio as st
from studio import *  # r2 parts import the drawing functions from __main__
import kits, crew, strata, desert
if standalone:
    import model, transfer
else:
    import daylight, looks, surfaces, graph as g
import metal
import numpy as np
import variations

if options:
    metal.width, metal.height = 1280, 720
views = list(map(int, numbers))
process = None
reusable = False
dependencies = [options[key] for key in ('trace','snapshot') if options.get(key)]
if standalone:
    dependencies.append(model._settings)
    if not options.get('export_only'):
        dependencies.extend([metal.here/'draft.mm',metal.here/'draft.metal'])
helpers = {str(path):Path(path).stat().st_mtime_ns for path in dependencies}
helper_roots = tuple(str(p) + os.sep for p in (here.parent, Path(source).parent))
base_theme = {}
last_grade = None
motion = {}


def elapsed():
    return f'{time.time()-float(started):.3f}s'


def material(key):
    if fast_only:
        # Bevels still need material slots. Skip the Cycles node trees on this path.
        mat = bpy.data.materials.new(key)
        value = daylight.enamel.get(key, st.theme.get(key, key))
    else:
        if key.startswith('+'):
            st.theme[key] = key[1:]
        mat = surfaces.physical(key, daylight.enamel)
        value = st.theme[key]
        if value.startswith('+'):
            mat.node_tree.nodes['Emission'].inputs['Strength'].default_value = 7
    color = int(value.lstrip('+'), 16)
    if value.startswith('+') or key in (beacon, dial):
        color |= 1 << 24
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


def lights():
    return [(tuple(o.rotation_euler), o.data.energy, tuple(o.data.color), o.data.angle, o.hide_render)
            for o in sc.objects if o.type == 'LIGHT' and o.data.type == 'SUN']


def remember_imports():
    # A failed recipe can leave a successfully imported helper in sys.modules.
    # Preserve the first observed revision, even before any frame is ready.
    for module in list(sys.modules.values()):
        file = str(getattr(module, '__file__', ''))
        if file.endswith('.py') and file.startswith(helper_roots) and file not in helpers:
            try:
                helpers[file] = Path(file).stat().st_mtime_ns
            except FileNotFoundError:
                helpers[file] = -1


def stale_inputs():
    return any(not Path(p).is_file() or Path(p).stat().st_mtime_ns != stamp
               for p,stamp in helpers.items())


def shared(code, values, output, content):
    global process
    model.reset()
    seed = 1173
    st.rng.seed(seed)
    recipe = {'__file__': source, '__name__': '<run_path>'}
    exec(code, recipe)
    remember_imports()
    variations.apply(recipe.get('DESIGN', {}), values)
    recipe['build'](int(variant))
    only = options.get('export_only')
    target = options.get('unity')
    start = time.perf_counter()
    chunks = list(model.batches(subject_only=only))
    if target:
        data = transfer.encode(chunks)
    if options.get('inspect'):
        import fit
        chunks = fit.inspect(recipe, options, chunks)
    if not only:
        if options.get('poses'):
            if options.get('trace'):
                import trial
                # Match the exporter before loading review-only helpers.
                options['sourceSha256'] = trial.source_digest(trial._inputs(Path(source)))
                options['modelSha256'] = hashlib.sha256(transfer.encode(chunks)).hexdigest()
            import pose_review
            if watch and process is None:
                process = metal.host()
            pixels, details = pose_review.review(recipe, chunks, views[0], options, output, process)
            motion.update(details)
            return 'Metal', pixels
        sky = recipe.get('SKY', ('ffc39c', '287ac9', 'ffe2b7'))
        sun = V(recipe.get('SUN', (-.55, -.7, .8))).normalized()
        cameras = []
        if max(views) > len(recipe['VIEWS']):
            raise ValueError(f"{source} has only {len(recipe['VIEWS'])} views")
        for i in views:
            eye, aim, focal = recipe['VIEWS'][i-1]
            delta = V(aim)-V(eye)
            x,y,_ = delta.to_track_quat('-Z','Y').T
            cameras.append(metal.lens(eye, delta.normalized(), x, y, delta.length, focal,
                                      sun, sky, recipe.get('FOG', 85)))
        paths = [output/f'fast-{i}.png' for i in views]
        if (watch or len(settings)>1) and process is None:
            process = metal.host()
        raw = metal.draw(cameras, b''.join(model.metal_mesh(chunks)), paths, process, start)
        for path in paths:
            print('DRAFT Metal', elapsed(), path, flush=True)
    if target:
        import trial
        if stale_inputs():
            raise ValueError('A helper changed. Restart the watch.')
        trial.publish(target, data, recipe, int(variant), seed, content)
        print('DRAFT Unity', elapsed(), target, flush=True)
    if not only:
        return 'Metal', raw


def shoot(code, values, output, content):
    global sc, study, dest, sky, fog, paints, fast_only, process, reusable, last_grade
    dest = str(output)
    output.mkdir(exist_ok=True)
    if standalone:
        return shared(code, values, output, content)
    if reusable:
        # Only a clean fast pass can reuse the empty stage. Never retain the model.
        reusable = False
        bpy.data.batch_remove([o for o in sc.objects if o != sc.camera] +
                              list(bpy.data.meshes) + list(bpy.data.materials) +
                              list(bpy.data.lights))
        parts.clear()
        st.render.rng.seed(27)
        sc.camera.data.lens = 47
    else:
        st.theme.clear()
        st.setup((0, -8, 3), (0, 0, 2), mist=1)
        sc = st.scene
        base_theme.clear()
        base_theme.update(st.theme)
        last_grade = None
    st.theme.clear()
    st.theme.update(base_theme)
    looks.remove_lights(sc)
    st.rng.seed(1173)
    study = {'__file__': source, '__name__': '<run_path>'}
    exec(code, study)
    variations.apply(study.get('DESIGN', {}), values)
    direct = set(sc.objects) != {sc.camera}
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
    if last_grade != (sky[0], fog):
        if sc.compositing_node_group:
            bpy.data.node_groups.remove(sc.compositing_node_group)
        grade()
        last_grade = (sky[0], fog)

    original = set(sc.objects), lights()
    print('Ready for modeling', elapsed(), flush=True)
    study['build'](int(variant))
    print('Built recipe', elapsed(), flush=True)
    direct |= (set(sc.objects), lights()) != original
    paints = {}
    fast_only = renderer == 'fast' and not (direct or study.get('CYCLES_ONLY'))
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
            if (watch or len(settings)>1) and process is None:
                process = metal.host()
            raw = metal.render(cameras, paints, paths, process)
            reusable = bool(watch and fast_only)
            for path in paths:
                print('DRAFT Metal', elapsed(), path, flush=True)
        except (OSError, RuntimeError, subprocess.SubprocessError) as error:
            print('FALLBACK', error, 'using Cycles')
            if fast_only:
                fast_only = False
                for mat in list(paints):
                    bpy.data.materials[mat].user_remap(material(mat))
            cycles()
            return 'Cycles', None
    if renderer != 'fast':
        cycles()
    if renderer == 'cycles':
        return 'Cycles', None
    return ('Metal+Cycles' if renderer == 'both' else 'Metal'), raw


def publish(info):
    tmp = folder/'status.tmp'
    tmp.write_text(json.dumps(info))
    tmp.replace(folder/'status.json')


def read_cycles(out):
    # Use the actual display pixels. Do not apply a second colour transform.
    frames = []
    for view in views:
        image = bpy.data.images.load(str(out/f'cycles-{view}.png'), check_existing=False)
        try:
            image.colorspace_settings.name = 'Non-Color'
            buf = np.empty(len(image.pixels), np.float32)
            image.pixels.foreach_get(buf)
            rgb = buf.reshape(720,1280,4)[::-1,:,:3]
            frames.append(np.rint(rgb*255).astype('u1'))
        finally:
            bpy.data.images.remove(image)
    return np.stack(frames)


def take(content):
    sig = dict(source=source, hash=hashlib.sha256(content).hexdigest())
    publish(dict(sig, error='Rendering'))
    (folder/'peek.png').unlink(missing_ok=True)
    if watch:
        for base in (folder, folder/'A', folder/'B', folder/'C'):
            for view in views:
                for engine in ('fast', 'cycles'):
                    (base/f'{engine}-{view}.png').unlink(missing_ok=True)
    try:
        code = compile(content, source, 'exec')
        strips, engines = [], []
        for i, values in enumerate(settings):
            out = folder/chr(65+i) if len(settings) > 1 else folder
            print('Controls', out.name, values, flush=True)
            engine, raw = shoot(code, values, out, content)
            engines.append(engine)
            if motion:
                strips.append(raw)
                continue
            rgb = read_cycles(out) if raw is None else np.frombuffer(raw, 'u1').reshape(-1,720,1280,3)
            # Views down, experiments across. Average rather than alias fine lines.
            step = 2 if len(views)*len(settings) == 1 else 4
            tiles = rgb.reshape(-1,step,1280//step,step,3)
            strips.append(tiles.mean(axis=(1,3), dtype=np.float32).astype('u1'))
        sheet = np.concatenate(strips, axis=1)
        h, w = sheet.shape[:2]
        path = folder/'peek.png'
        path.write_bytes(metal.png(sheet.tobytes(), w, h, 0 if watch else 1))
        remember_imports()
        if stale_inputs():
            raise ValueError('A helper changed. Restart the watch.')
        result = dict(sig, renderer='/'.join(dict.fromkeys(engines)), image=path.name,
                      seconds=round(time.time()-float(started), 4), settings=settings, helpers=helpers, **motion)
        publish(result)
        print('READY', elapsed(), path, flush=True)
    except Exception as exc:
        remember_imports()
        publish(dict(sig, helpers=helpers, error=f'{type(exc).__name__}: {exc}'))
        if not watch:
            raise
        traceback.print_exc()


if not options or options.get('export_only'):
    content = Path(source).read_bytes()
    shoot(compile(content, source, 'exec'), settings[0], folder, content)
else:
    # Only run the trusted recipe on save. Never execute adjacent files just because they changed.
    limit = time.monotonic() + watch
    last = None
    stamp = None
    try:
        while True:
            try:
                stat = Path(source).stat()
                revision = stat.st_mtime_ns, stat.st_size, stat.st_ino
                content = Path(source).read_bytes() if stamp != revision else None
                stamp = revision
            except FileNotFoundError:
                if not watch:
                    raise
                content = None
            if content is not None and content != last:
                if last is not None:
                    started = time.time()
                last = content
                if stale_inputs():
                    publish(dict(source=source, hash=hashlib.sha256(content).hexdigest(),
                                 error='A helper changed. Restart the watch.'))
                    break
                take(content)
            if not watch or time.monotonic() >= limit or (folder/'stop').exists():
                break
            time.sleep(.008)
    finally:
        if process is not None:
            with suppress(BrokenPipeError):
                process.stdin.close()
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
                raise
