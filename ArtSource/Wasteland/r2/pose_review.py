"""Use one rest mesh and one camera to inspect a pose sequence."""
from pathlib import Path
import subprocess
import tempfile
from time import perf_counter

import numpy as np
import metal
import model
from studio import V


def prepare(chunks, samples):
    # Static geometry takes slot zero. Matrices act on authored world points at rest.
    owners = {'': 0}
    matrices, bounds = [np.tile(np.eye(4), (len(samples),1,1))], []
    groups = {}
    for part, _, points in chunks:
        if part:
            groups.setdefault(part, []).append(points)
    for key, vertices in groups.items():
        poses = np.array([s['matrices'][key] if key not in s['hidden'] else np.zeros((4,4))
                          for s in samples])
        if np.allclose(poses, np.eye(4), rtol=0, atol=1e-12):
            continue
        owners[key] = len(matrices)
        matrices.append(poses)
        # Preserve the authored crop of the set. Only pull back to clear a moving part.
        points = np.concatenate(vertices).reshape(-1,3)
        corners = np.array(np.meshgrid(*zip(points.min(0),points.max(0)))).reshape(3,-1)
        visible = poses[poses[:,3,3] != 0]
        swept = visible[:,:3,:3] @ corners + visible[:,:3,3:]
        bounds.append(swept.transpose(0,2,1).reshape(-1,3))
    basis = np.array(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
    table = basis @ np.stack(matrices,axis=1) @ basis.T
    if not np.isfinite(table).all():
        raise ValueError('Non-finite pose')
    mesh = b''.join(model.metal_mesh(chunks, owners))
    return mesh, table, np.vstack(bounds) if bounds else np.empty((0,3))


def camera(recipe, view, bounds):
    if view > len(recipe['VIEWS']):
        raise ValueError(f"Study has only {len(recipe['VIEWS'])} views")
    eye, aim, focal = recipe['VIEWS'][view-1]
    delta = V(aim)-V(eye)
    x, y, _ = delta.to_track_quat('-Z','Y').T
    forward = delta.normalized()
    # Project every moving bound onto the same 36 mm horizontal gate with a 4% margin.
    u, v, depth = np.einsum('ij,kj->ki', bounds-aim, np.array([x,y,forward]))
    across = np.maximum(abs(u), abs(v)*16/9)
    distance = np.max(across*focal/(18*.92) - depth + .031, initial=delta.length)
    eye = V(aim)-forward*distance
    sun = V(recipe.get('SUN',(-.55,-.7,.8))).normalized()
    sky = recipe.get('SKY',('ffc39c','287ac9','ffe2b7'))
    return metal.lens(eye, forward, x, y, distance, focal, sun, sky, recipe.get('FOG',85)), list(eye)


def review(recipe, chunks, view, options, output, process):
    from poses import sequence
    start = perf_counter()
    name, index, movie = options['poses'], options['frame'], options['movie']
    if movie and name in recipe.get('MOTION', {}) and recipe['MOTION'][name][0] > 6:
        raise ValueError('Keep motion reviews within 6 seconds')
    if options.get('trace'):
        import trace_pose
        samples, selected = trace_pose.read(options['trace'],options['modelSha256'],options['sourceSha256'])
    else:
        samples = sequence(recipe, name, fps=24 if movie else None)
    count = len(samples)
    if not count or movie and count > 144:
        raise ValueError('Expected a pose or up to 6 seconds at 24 fps')
    if count == 1 and index is None and not movie:
        index = 1
    if index and not 1 <= index <= count:
        raise ValueError(f'Choose a frame from 1 to {count}')
    mesh, table, bounds = prepare(chunks, samples)
    cam, eye = camera(recipe, view, bounds)
    if index:
        chosen = [index-1]
    elif options.get('trace') and len(selected)==6:
        chosen = selected
    elif movie:
        chosen = list(range(count))
    else:
        chosen = np.rint(np.linspace(0,count-1,6)).astype(int).tolist()
    labels = [dict(index=i+1,time=samples[i]['time'],label=samples[i]['label']) for i in chosen]
    if options.get('trace'):
        print('TRACE', ', '.join(f"#{p['index']} {p['label']}" for p in labels))
    poses = table[chosen]
    cameras = [cam]*len(chosen)
    if movie:
        with tempfile.TemporaryDirectory(dir=output) as tmp:
            paths = [Path(tmp)/f'pose{i}.png' for i in chosen]
            raw = metal.draw(cameras, mesh, paths, process, start, poses=poses)[:720*1280*3]
            job = Path(__file__).resolve().parents[3]/'tools/drywake-film.swift'
            subprocess.run(['swift',str(job),tmp,'pose','24'], check=True, timeout=130)
            (Path(tmp)/'pose.mp4').replace(output/'motion.mp4')
    else:
        raw = metal.draw(cameras, mesh, [], process, start, poses=poses, step=1 if index else 4)
    pixels = np.frombuffer(raw, 'u1')
    if movie or index:
        pixels = pixels.reshape(720,1280,3)
    else:
        pixels = pixels.reshape(2,3,180,320,3).transpose(0,2,1,3,4).reshape(360,960,3)
    details = dict(poses=labels, geometryBytes=len(mesh), matrixBytes=poses.size*4, view=view, eye=eye)
    if movie:
        details.update(movie='motion.mp4', fps=24, secondsEncoded=count/24)
    print('DRAFT Metal', name, len(chosen), 'poses', round(perf_counter()-start,3), 's', flush=True)
    return pixels, details
