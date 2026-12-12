"""Openable Cycles scenes and numeric reference settings for SPEC-94 §5.4."""

import json
from math import atan, degrees
from collections import defaultdict

import bpy
from daylight import enamel
from looks import allkeys
from studio import rgb


def arrange(tree):
    """Lay out the generated shader graphs in columns without changing any links."""
    upstream = defaultdict(list)
    for link in tree.links:
        upstream[link.to_node].append(link.from_node)
    depth = {}

    def visit(n, d):
        if d <= depth.get(n, -1):
            return
        depth[n] = d
        for prev in upstream[n]:
            visit(prev, d + 1)

    for n in tree.nodes:
        if not n.outputs:
            visit(n, 0)
        n.select = False
    y = defaultdict(int)
    for n, d in depth.items():
        n.location = (-355 * d, y[d])
        active = sum(s.enabled and not s.hide for s in list(n.inputs) + list(n.outputs))
        y[d] -= max(440, 235 + 40 * active, 1090 if n.type == "BSDF_PRINCIPLED" else 0)
    for n in tree.nodes:
        if n not in depth:
            n.location = (380, y[-1])
            y[-1] -= 1200


def matrix(m):
    return [list(row) for row in m]


def settings(sc, mode, chase):
    camera = sc.camera
    render = sc.render
    proj = camera.calc_matrix_camera(
        bpy.context.evaluated_depsgraph_get(), x=render.resolution_x, y=render.resolution_y
    )
    names = """paint accent trim iron steel nick brass rust tyre rubber soot glass cloth hide
        suitIvory scarfRed webbing sandstone capstone ironstone heart sand ochre clay deep pale
        tracks rubble light tail dial beacon spark""".split()
    assert len(names) == len(allkeys)
    palette = {
        name: {"key": key, "hex": enamel[key], "linearRGB": rgb(enamel[key])[:3]}
        for name, key in zip(names, allkeys)
    }
    lights = []
    for obj in sc.objects:
        if obj.type != "LIGHT":
            continue
        d = obj.data
        item = dict(
            name=obj.name,
            type=d.type,
            energy=d.energy,
            linearRGB=list(d.color),
            matrixWorld=matrix(obj.matrix_world),
        )
        if d.type == "SUN":
            item["angleRadians"] = d.angle
        elif d.type == "AREA":
            item.update(shape=d.shape, size=d.size)
        else:
            item["radius"] = d.shadow_soft_size
        lights.append(item)
    return dict(
        blender=bpy.app.version_string,
        mode=mode,
        shot="chase" if chase else "hero",
        coordinates="Blender metres, Z up. Row-ordered local-to-world matrices. Camera looks down local -Z with +Y up.",
        camera=dict(
            matrixWorld=matrix(camera.matrix_world),
            lensMM=camera.data.lens,
            sensorWidthMM=camera.data.sensor_width,
            sensorFit=camera.data.sensor_fit,
            horizontalFovDeg=degrees(2 * atan(1 / proj[0][0])),
            verticalFovDeg=degrees(2 * atan(1 / proj[1][1])),
            near=camera.data.clip_start,
            far=camera.data.clip_end,
        ),
        render=dict(
            engine=render.engine,
            size=[render.resolution_x, render.resolution_y],
            samples=sc.cycles.samples,
            bounces=sc.cycles.max_bounces,
            denoise=sc.cycles.use_denoising,
            view=sc.view_settings.view_transform,
            look=sc.view_settings.look,
            exposure=sc.view_settings.exposure,
            gamma=sc.view_settings.gamma,
        ),
        lights=lights,
        palette=palette,
        materials=sorted({m.name for o in sc.objects if o.type == "MESH" for m in o.data.materials}),
    )


def save(sc, path, mode, chase):
    bpy.context.view_layer.update()
    data = settings(sc, mode, chase)
    for mat in bpy.data.materials:
        if mat.node_tree:
            arrange(mat.node_tree)
    arrange(sc.world.node_tree)
    arrange(sc.compositing_node_group)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_perspective = "CAMERA"
                area.spaces.active.overlay.show_overlays = False
    # Keep reference images safe if an artist renders from the saved file.
    sc.render.filepath = "//renders/" + path.name
    bpy.context.preferences.filepaths.save_version = 0
    path.with_suffix(".json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    result = bpy.ops.wm.save_as_mainfile(filepath=str(path.with_suffix(".blend")), compress=True)
    if "FINISHED" not in result:
        raise RuntimeError(f"Could not save {path.stem}")
