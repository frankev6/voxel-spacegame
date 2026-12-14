"""Mac stills and rigid poses. Send the shared mesh only once per request."""
import os
from pathlib import Path
import struct
import subprocess
import sys
from time import perf_counter
import zlib

import numpy as np

here = Path(__file__).resolve().parent
width, height = 768, 450


def executable():
    if sys.platform != "darwin":
        raise RuntimeError("the native preview needs macOS")
    source = here / "draft.mm"
    cache = here.parents[3] / "Logs/wld/metal"
    cache.mkdir(parents=True, exist_ok=True)
    binary = cache / "draft"
    if not binary.exists() or source.stat().st_mtime_ns > binary.stat().st_mtime_ns:
        start = perf_counter()
        tmp = binary.with_suffix(f".{os.getpid()}")
        try:
            subprocess.run(["clang++", "-std=c++17", "-O2", "-fobjc-arc", "-framework", "Foundation",
                            "-framework", "Metal", str(source), "-o", str(tmp)], check=True, timeout=45)
            tmp.replace(binary)
        finally:
            tmp.unlink(missing_ok=True)
        print(f"Compiled Metal host in {perf_counter()-start:.3f}s")
    return binary


def rgb(code):
    return [x / 255 for x in bytes.fromhex(code)]


def camera(cam, aim, sun, sky, fog):
    x, y, z = cam.matrix_world.to_3x3().transposed()
    return lens(cam.location, -z, x, y, (cam.location - aim).length, cam.data.lens,
                sun, sky, fog, cam.data.clip_start, cam.data.sensor_width)


def lens(eye, forward, x, y, distance, focal, sun, sky, fog, near=.031, sensor=36):
    def axes(v):
        return v[0], v[2], -v[1]

    focus = max(distance * 1.25, distance * 36 / focal)
    return struct.pack("<32f", *axes(eye), focus, *axes(forward), near,
                       *axes(x), focal * width / sensor, *axes(y), fog,
                       *axes(sun), 1, *rgb(sky[0]), width, *rgb(sky[1]), height,
                       *rgb(sky[2]), distance)


def array(items, field, dtype, size=1):
    buf = np.empty(len(items) * size, dtype)
    items.foreach_get(field, buf)
    return buf.reshape(-1, size) if size > 1 else buf


def geometry(paints):
    import bpy
    # Evaluate once after the Blender bevels and alternate edge materials.
    for instance in bpy.context.evaluated_depsgraph_get().object_instances:
        obj = instance.object
        if obj.hide_render or not instance.show_self or obj.type in ("CAMERA", "LIGHT", "EMPTY"):
            continue
        if obj.type != "MESH":
            raise RuntimeError(f"{obj.type} requires Cycles")
        mesh = obj.data
        mesh.calc_loop_triangles()
        faces = mesh.loop_triangles
        if not faces:
            continue
        colors = np.asarray([paints[m.name] for m in mesh.materials], dtype=np.uint32)
        verts = array(mesh.vertices, "co", np.float32, 3)
        matrix = np.array(instance.matrix_world, dtype=np.float32)
        verts = (verts @ matrix[:3, :3].T + matrix[:3, 3])[:, [0, 2, 1]]
        verts[:, 2] *= -1
        triangles = array(faces, "vertices", np.int32, 3)
        buf = np.empty((len(faces), 11), dtype=np.float32)
        for i in range(3):
            buf[:, i*4:i*4+3] = verts[triangles[:, i]]
        surface = colors[array(faces, "material_index", np.int32)]
        buf.view(np.uint32)[:, 3] = surface[:, 0]
        buf.view(np.uint32)[:, 7] = surface[:, 1]
        yield buf.tobytes()


def png(data, w, h, compression=1):
    def chunk(kind, blob):
        return struct.pack(">I", len(blob)) + kind + blob + struct.pack(">I", zlib.crc32(kind + blob))

    header = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    rows = b"".join(b"\0" + data[i:i+w*3] for i in range(0, len(data), w*3))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) +
            chunk(b"IDAT", zlib.compress(rows, compression)) + chunk(b"IEND", b""))


def host():
    return subprocess.Popen([str(executable()), *(['720p'] if height == 720 else [])],
                            cwd=here, stdin=subprocess.PIPE, stdout=subprocess.PIPE)


def render(cameras, paints, paths, process=None):
    start = perf_counter()
    mesh = b"".join(geometry(paints))
    return draw(cameras, mesh, paths, process, start)


def draw(cameras, mesh, paths, process, start, poses=None, step=1):
    if not mesh:
        raise RuntimeError("no triangles")
    if poses is None:
        poses = np.tile(np.eye(4), (len(cameras),1,1,1))
    if not 1 <= len(cameras) <= 144 or len(poses) != len(cameras) or poses.shape[2:] != (4,4):
        raise ValueError('Each frame requires one camera and a transform table')
    if step not in (1,4) or (step != 1 and (height != 720 or paths)):
        raise ValueError('Only a motion sheet can request reduced frames')
    header = struct.pack("<IIII", len(cameras), len(mesh)//44, poses.shape[1], step)
    prefix = header + b"".join(cameras) + poses.astype('<f4').swapaxes(-1,-2).tobytes()
    print(f"Exported {len(mesh)//44} triangles in {perf_counter()-start:.3f}s")
    size = width * height * 3 // step**2
    if process is None:
        with host() as once:
            try:
                raw, _ = once.communicate(prefix + mesh, timeout=45)
            except BaseException:
                once.kill()
                raise
            if once.returncode:
                raise RuntimeError('Metal host failed')
    else:
        process.stdin.write(prefix)
        process.stdin.write(mesh)
        process.stdin.flush()
        raw = process.stdout.read(size * len(cameras))
    if len(raw) != size * len(cameras):
        raise RuntimeError("incomplete RGB readback")
    for i, path in enumerate(paths):
        path.write_bytes(png(raw[i*size:(i+1)*size], width, height, 0 if process else 1))
    return raw
