#!/usr/bin/env python3
"""Den and heist design (2026-11-10): block-out renders of the den options, the den's upgrade tiers, the Hearth, the heist
station options and the magnet tow, for the owner's review (docs/design/den-heist/den-heist.md).

Block-out only, in the NOCTURNE look-dev rig (ld_scenes / ld_world / ld_mats): structures are boxes, cylinders and rings
with deck windows, nav lights and work lamps; the hero ship in the tow shot is the look book's NOCTURNE light design.
Everything is procedural (no imported art, no AI images).

Run:  python3 ArtSource/DenHeist/den_heist_render.py [shot,shot,...] [--draft]
Out:  docs/design/den-heist/img/<shot>.jpg
Shots: den_a den_b den_c den_a_t1 den_a_t2 den_a_t3 hearth heist_a heist_b heist_c tow
"""
import math
import os
import random
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
BLENDER = "/Applications/Blender.app/Contents/MacOS/Blender"
OUT = os.path.join(ROOT, "docs", "design", "den-heist", "img")
SHOTS = ["den_a", "den_b", "den_c", "den_a_t1", "den_a_t2", "den_a_t3", "hearth", "heist_a", "heist_b", "heist_c", "tow"]


# ======================================================================================================================
# Inside Blender
# ======================================================================================================================
def blender_main(shot, draft):
    import bpy
    from mathutils import Matrix, Vector
    sys.path.insert(0, os.path.join(ROOT, "ArtSource", "LookDev"))
    import ld_mats
    import ld_scenes
    import ld_world
    from ld_mats import G, lin, new_mat, finish
    from ld_styles import STYLES

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    S = dict(STYLES["nocturne"])
    S["_key"] = "nocturne"
    ld_scenes.setup_render(S, scene, draft)
    scene.render.resolution_x, scene.render.resolution_y = (1280, 720) if draft else (1920, 1080)
    scene.eevee.taa_render_samples = 16 if draft else 48
    ld_world.setup_world(S, scene)
    mats = ld_mats.make_materials(S)
    rig = ld_world.setup_lights(S, scene)
    sd = ld_world.sun_dir(S)
    rng = random.Random(7)

    # ------------------------------------------------------------------------------------------------ materials
    def flat(name, hexcol, rough=0.5, metal=0.3, emit=None):
        return ld_mats.flat_material(S, name, hexcol, rough, metal, emit=emit)

    def holo(name, hexcol, strength):
        m = new_mat(name)
        g = G(m.node_tree)
        lw = g.n("ShaderNodeLayerWeight", Blend=0.35)
        edge = g.math("ADD", g.math("MULTIPLY", g.math("SUBTRACT", 1.0, g.out(lw, "Facing")), 0.9), 0.15)
        em = g.n("ShaderNodeEmission")
        g.set(em.inputs[0], lin(hexcol))
        g.set(em.inputs[1], g.math("MULTIPLY", edge, strength))
        tr = g.n("ShaderNodeBsdfTransparent")
        add = g.n("ShaderNodeAddShader")
        g.set(add.inputs[0], em.outputs[0])
        g.set(add.inputs[1], tr.outputs[0])
        return finish(g, add.outputs[0], m, blended=True)

    def big_panel(tag, hexcol, scale):
        return ld_mats.panel_material(S, tag, hexcol, name=f"big_{tag}_{hexcol}_{scale}", scale=scale)

    M = dict(mats)
    M.update({
        "hullB": big_panel("hull", "#6A6C66", 6.0), "hull2B": big_panel("hull2", "#A89060", 6.0),
        "armorB": big_panel("armor", "#575A52", 6.0), "trimB": flat("trimB", "#34362F", 0.5, 0.55),
        "rust": big_panel("hull2", "#6A3A26", 6.0), "burnt": flat("burnt", "#2A2622", 0.7, 0.4),
        "ice": flat("ice", "#B8C4CC", 0.35, 0.0), "rock": flat("rock", "#4A4842", 0.85, 0.0),
        "obsidian": flat("obsidian", "#141B26", 0.18, 0.7), "pearl": flat("pearl", "#D8DEE6", 0.22, 0.1),
        "jade": flat("jade", "#1F5A44", 0.3, 0.2), "jade2": flat("jade2", "#3E8A66", 0.35, 0.1),
        "gold": flat("goldB", "#B08A3A", 0.25, 0.95), "bone": flat("bone", "#C9BFA6", 0.5, 0.0),
        "deck": big_panel("armor", "#3A3C38", 3.0), "cable": flat("cable", "#6A665B", 0.3, 0.9),
        "band": flat("band", "#9A968C", 0.25, 0.95),
        "l_sodium": flat("l_sodium", "#FFAE4A", 0.4, 0.0, emit=("#FFAE4A", 14)),
        "l_amber": flat("l_amber", "#FFB347", 0.4, 0.0, emit=("#FFB347", 18)),
        "l_ice": flat("l_ice", "#9FD8FF", 0.4, 0.0, emit=("#9FD8FF", 16)),
        "l_lime": flat("l_lime", "#9DFF3C", 0.4, 0.0, emit=("#9DFF3C", 12)),
        "l_teal": flat("l_teal", "#2EC4B6", 0.4, 0.0, emit=("#2EC4B6", 14)),
        "l_red": flat("l_red", "#FF2410", 0.4, 0.0, emit=("#FF2410", 30)),
        "l_white": flat("l_white", "#FFF1D6", 0.4, 0.0, emit=("#FFF1D6", 26)),
        "l_ember": flat("l_ember", "#FF6A2A", 0.4, 0.0, emit=("#FF6A2A", 24)),
        "l_engine": flat("l_engine", "#BFD6FF", 0.3, 0.0, emit=("#BFD6FF", 20)),
        "l_dim": flat("l_dim", "#FFAE4A", 0.4, 0.0, emit=("#FFAE4A", 2.5)),
        "holo": holo("holo", "#2EC4B6", 6.0), "holo_amber": holo("holo_amber", "#FFD24A", 6.0),
        "holo_red": holo("holo_red", "#FF463C", 8.0), "holo_cone": holo("holo_cone", "#FF463C", 0.45),
        "holo_faint": holo("holo_faint", "#9FD8FF", 3.0), "holo_ice": holo("holo_ice", "#9FD8FF", 3.5),
        "gate_glow": holo("gate_glow", "#A8CCFF", 2.5), "gate_dark": flat("gate_dark", "#20242A", 0.6, 0.6),
    })

    # ------------------------------------------------------------------------------------------------ geometry
    class Kit:
        """Accumulates triangles per material, flushed as one object per material."""

        def __init__(self, name):
            self.name, self.parts = name, {}

        def _add(self, mat, verts, faces):
            v, f = self.parts.setdefault(mat, ([], []))
            o = len(v)
            v.extend(verts)
            f.extend([tuple(i + o for i in face) for face in faces])

        def box(self, mat, c, size, R=None):
            hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
            pts = [Vector((sx * hx, sy * hy, sz * hz)) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
            if R is not None:
                pts = [R @ p for p in pts]
            c = Vector(c)
            faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
            self._add(mat, [tuple(c + p) for p in pts], faces)

        def seg(self, mat, a, b, w, h=None, up=(0, 0, 1)):
            """A box from a to b with cross-section w x h."""
            a, b = Vector(a), Vector(b)
            d = b - a
            L = d.length
            if L < 1e-6:
                return
            fwd = d / L
            u = Vector(up)
            if abs(fwd.dot(u)) > 0.95:
                u = Vector((1, 0, 0))
            side = fwd.cross(u).normalized()
            upv = side.cross(fwd).normalized()
            R = Matrix((side, fwd, upv)).transposed()
            self.box(mat, (a + b) / 2, (w, L, h if h is not None else w), R)

        def cyl(self, mat, c, r, h, n=24, R=None, r2=None, cap=True):
            r2 = r if r2 is None else r2
            c = Vector(c)
            v, f = [], []
            for i in range(n):
                a = 2 * math.pi * i / n
                for z, rr in ((-h / 2, r), (h / 2, r2)):
                    p = Vector((math.cos(a) * rr, math.sin(a) * rr, z))
                    v.append(tuple(c + (R @ p if R else p)))
            for i in range(n):
                j = (i + 1) % n
                f.append((2 * i, 2 * j, 2 * j + 1, 2 * i + 1))
            if cap:
                f.append(tuple(2 * i for i in range(n))[::-1])
                f.append(tuple(2 * i + 1 for i in range(n)))
            self._add(mat, v, f)

        def torus(self, mat, c, R0, r, n=96, m=12, R=None, arc=(0.0, 360.0), flat_k=1.0):
            c = Vector(c)
            a0, a1 = math.radians(arc[0]), math.radians(arc[1])
            full = abs(arc[1] - arc[0]) >= 359.9
            nn = n if full else n + 1
            v, f = [], []
            for i in range(nn):
                a = a0 + (a1 - a0) * i / n
                ca, sa = math.cos(a), math.sin(a)
                for j in range(m):
                    b = 2 * math.pi * j / m
                    rr = R0 + r * math.cos(b)
                    p = Vector((ca * rr, sa * rr, r * math.sin(b) * flat_k))
                    v.append(tuple(c + (R @ p if R else p)))
            for i in range(n):
                i2 = (i + 1) % nn if full else i + 1
                for j in range(m):
                    j2 = (j + 1) % m
                    f.append((i * m + j, i2 * m + j, i2 * m + j2, i * m + j2))
            self._add(mat, v, f)

        def sphere(self, mat, c, r, n=24, m=12, squash=(1, 1, 1), noise=0.0, seed=0):
            c = Vector(c)
            rr = random.Random(seed)
            v, f = [], []
            for j in range(m + 1):
                t = math.pi * j / m
                for i in range(n):
                    a = 2 * math.pi * i / n
                    k = 1.0 + (rr.uniform(-noise, noise) if 0 < j < m else 0.0)
                    v.append(tuple(c + Vector((math.sin(t) * math.cos(a) * r * squash[0] * k,
                                               math.sin(t) * math.sin(a) * r * squash[1] * k, math.cos(t) * r * squash[2] * k))))
            for j in range(m):
                for i in range(n):
                    i2 = (i + 1) % n
                    f.append((j * n + i, j * n + i2, (j + 1) * n + i2, (j + 1) * n + i))
            self._add(mat, v, f)

        def flush(self):
            root = bpy.data.objects.new(self.name, None)
            scene.collection.objects.link(root)
            for mat, (v, f) in self.parts.items():
                me = bpy.data.meshes.new(f"{self.name}_{mat}")
                me.from_pydata(v, [], f)
                me.validate()
                me.materials.append(M[mat])
                for p in me.polygons:
                    p.use_smooth = False
                ob = bpy.data.objects.new(f"{self.name}_{mat}", me)
                scene.collection.objects.link(ob)
                ob.parent = root
            return root

    def Rz(deg):
        return Matrix.Rotation(math.radians(deg), 3, "Z")

    def Rx(deg):
        return Matrix.Rotation(math.radians(deg), 3, "X")

    def Ry(deg):
        return Matrix.Rotation(math.radians(deg), 3, "Y")

    def lamp(loc, col, energy, size=4.0):
        h = col.lstrip("#")
        rgb = tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
        ld_scenes.point_light(scene, f"lamp{len(bpy.data.lights)}", loc, rgb, energy, size)

    def windows(K, x0, x1, y, z0, z1, face_x=None, face_y=None, step=3.0, density=0.45, mat="window", seed=0, axis="x"):
        """Deck-row slit windows on a vertical face. axis 'x': the face spans x0..x1 at y=face; 'y': spans y."""
        r = random.Random(seed)
        z = z0 + 2
        while z < z1 - 2:
            t = x0 + r.uniform(0, 6)
            while t < x1 - 4:
                L = r.uniform(4, 16)
                if r.random() < density:
                    if axis == "x":
                        K.box(mat, (t + L / 2, y, z), (L, 0.6, 0.9))
                    else:
                        K.box(mat, (y, t + L / 2, z), (0.6, L, 0.9))
                t += L + r.uniform(1, 8)
            z += step * r.choice((1, 1, 2, 3))

    def nav(K, c, mat="l_red", s=2.5):
        K.box(mat, c, (s, s, s))

    def simple_ship(K, c, L, heading=0.0, livery="hull", W=None, engines=True, lit=True, pitch=0.0):
        """A block-out ship: hull, dorsal block, engine glow; heading in degrees about Z (0 = +Y)."""
        W = W or L * 0.38
        R = Rz(heading) @ Rx(pitch)
        c = Vector(c)
        K.box(livery, c, (W, L, L * 0.18), R)
        K.box("armor", c + R @ Vector((0, -L * 0.1, L * 0.14)), (W * 0.55, L * 0.5, L * 0.12), R)
        K.box("trim", c + R @ Vector((0, L * 0.42, -L * 0.02)), (W * 0.6, L * 0.2, L * 0.12), R)
        for sx in (-1, 1):
            K.box("hull2", c + R @ Vector((sx * W * 0.55, -L * 0.18, 0)), (W * 0.22, L * 0.45, L * 0.14), R)
            if engines:
                K.box("l_engine", c + R @ Vector((sx * W * 0.55, -L * 0.42, 0)), (W * 0.16, L * 0.03, L * 0.1), R)
        if lit:
            K.box("l_red", c + R @ Vector((-W * 0.68, -L * 0.1, 0)), (0.8, 0.8, 0.8), R)
            K.box("l_lime", c + R @ Vector((W * 0.68, -L * 0.1, 0)), (0.8, 0.8, 0.8), R)
            K.box("window", c + R @ Vector((0, L * 0.3, L * 0.05)), (W * 0.4, 0.4, L * 0.04), R)

    def gate(K, c, R0, lit=True, facing=0.0, tilt=90.0):
        R = Rz(facing) @ Rx(tilt)
        K.torus("armorB" if lit else "gate_dark", c, R0, R0 * 0.07, n=96, m=10, R=R)
        n = 12
        for i in range(n):
            a = 2 * math.pi * i / n
            p = Vector(c) + R @ Vector((math.cos(a) * R0, math.sin(a) * R0, 0))
            K.box("trimB", p, (R0 * 0.16, R0 * 0.16, R0 * 0.22), R @ Matrix.Rotation(a, 3, "Z"))
            K.box("l_white" if lit else "l_dim", Vector(c) + R @ Vector((math.cos(a) * R0 * 0.9, math.sin(a) * R0 * 0.9, 0)),
                  (2.5, 2.5, 2.5))
        if lit:
            K.torus("gate_glow", c, R0 * 0.88, R0 * 0.025, n=96, m=8, R=R)

    def stars_backdrop_planet(loc, radius, kind=None):
        P = dict(S["planet"])
        if kind:
            P["kind"] = kind
        ld_world.planet(S, "planet", radius, loc, P, sd)

    def planet_in_view(side=-0.4, down=-0.32, dist=24000, radius=7000, kind=None):
        """A backdrop planet placed relative to the current camera view."""
        mw = cam.matrix_world
        fwd = -(mw.to_3x3() @ Vector((0, 0, 1)))
        right = mw.to_3x3() @ Vector((1, 0, 0))
        up = mw.to_3x3() @ Vector((0, 1, 0))
        loc = mw.translation + fwd * dist + right * (side * dist) + up * (down * dist)
        stars_backdrop_planet(tuple(loc), radius, kind)

    def rocks(K, centre, n, spread, rmin, rmax, mat="rock", seed=3, flat=0.35):
        r = random.Random(seed)
        for i in range(n):
            p = Vector(centre) + Vector((r.uniform(-spread, spread), r.uniform(-spread, spread), r.uniform(-spread, spread) * flat))
            K.sphere(mat, p, r.uniform(rmin, rmax), n=9, m=6, noise=0.25, seed=i + seed,
                     squash=(r.uniform(0.7, 1.2), r.uniform(0.7, 1.2), r.uniform(0.6, 1.0)))

    cam = ld_scenes.make_camera(scene)

    # ================================================================================================ the dens
    def den_lantern(tier):
        """Option A: THE LANTERN, a gutted carrier the crew brings back to life. Bow +Y, starboard +X."""
        K = Kit("lantern")
        L, W, H = 820.0, 170.0, 120.0
        r = random.Random(11)
        # the spine: segments that hunch toward the middle; a broken bow on tiers 1-2
        segs = 16
        HY0, HY1 = -160.0, 120.0
        for i in range(segs):
            y0 = -L / 2 + i * L / segs
            y1 = y0 + L / segs - 3
            t = (y0 + y1) / 2 / (L / 2)
            hh = H * (0.78 + 0.22 * math.cos(t * 1.4))
            ww = W * (0.84 + 0.16 * math.cos(t * 1.1))
            broken = tier < 3 and i >= segs - 3
            if broken:
                # torn plates and bare ribs
                for k in range(5):
                    if r.random() < 0.55:
                        K.box("hullB", (r.uniform(-ww / 3, ww / 3), (y0 + y1) / 2 + r.uniform(-10, 10), r.uniform(-hh / 3, hh / 3)),
                              (ww * r.uniform(0.2, 0.45), (y1 - y0) * r.uniform(0.4, 0.9), hh * r.uniform(0.15, 0.35)))
                for sx in (-1, 1):
                    K.seg("trimB", (sx * ww / 2, (y0 + y1) / 2, -hh / 2), (sx * ww / 2, (y0 + y1) / 2, hh / 2), 5)
                K.seg("trimB", (-ww / 2, (y0 + y1) / 2, hh / 2), (ww / 2, (y0 + y1) / 2, hh / 2), 5)
                continue
            open_side = y1 > HY0 and y0 < HY1
            if open_side:
                xin = W / 2 - 64
                K.box("hullB", ((-ww / 2 + xin) / 2, (y0 + y1) / 2, 0), (xin + ww / 2, y1 - y0, hh))
                K.box("hullB", (0, (y0 + y1) / 2, hh / 2 - 9), (ww, y1 - y0, 18))
                K.box("hullB", (0, (y0 + y1) / 2, -hh / 2 + 6), (ww, y1 - y0, 12))
            else:
                K.box("hullB", (0, (y0 + y1) / 2, 0), (ww, y1 - y0, hh))
            K.box("armorB", (0, (y0 + y1) / 2, hh / 2 + 6), (ww * 0.7, y1 - y0 - 6, 12))
            K.box("trimB", (0, y1 + 1.5, 0), (ww + 8, 3, hh + 8))           # ribs
            lit_frac = 0.6 * ({1: 0.12, 2: 0.4, 3: 0.75}[tier] if abs(t) > 0.1 else {1: 0.35, 2: 0.6, 3: 0.85}[tier])
            for sx in ((-1,) if open_side else (-1, 1)):
                windows(K, y0 + 4, y1 - 4, sx * (ww / 2 + 0.4), -hh / 2 + 8, hh / 2 - 8, density=lit_frac, seed=i * 7 + sx,
                        axis="y")
        # a flight-deck overhang along the top, an engine block at the stern (dead until tier 3)
        K.box("armorB", (8, -60, H / 2 + 14), (W + 40, L * 0.62, 6))
        for k in range(10):
            K.box("l_amber" if tier >= 2 else "l_dim", (W / 2 + 26, -60 - L * 0.3 + k * L * 0.066, H / 2 + 14), (2, 6, 2))
        for sx in (-1, 0, 1):
            K.cyl("trimB", (sx * 50, -L / 2 - 30, 0), 26, 40, n=20, R=Rx(90))
            K.cyl("l_engine" if tier >= 3 else "burnt", (sx * 50, -L / 2 - 51, 0), 20, 2, n=20, R=Rx(90))
        # the island (bridge tower) aft, sponsons along the flanks, a keel fin
        K.box("armorB", (-W * 0.22, -L * 0.3, H / 2 + 45), (40, 110, 90))
        K.box("hullB", (-W * 0.22, -L * 0.3, H / 2 + 100), (30, 70, 30))
        windows(K, -L * 0.3 - 50, -L * 0.3 + 50, -W * 0.22 + 20.4, H / 2 + 10, H / 2 + 88, density={1: 0.15, 2: 0.5, 3: 0.8}[tier], seed=5, axis="y")
        K.seg("trimB", (-W * 0.22, -L * 0.3, H / 2 + 115), (-W * 0.22, -L * 0.3, H / 2 + 190), 3)
        nav(K, (-W * 0.22, -L * 0.3, H / 2 + 192), "l_red", 4)
        for sx in (-1, 1):
            for k in range(3):
                K.box("armorB", (sx * (W / 2 + 14), -L * 0.25 + k * 150, -H * 0.2), (28, 110, 50))
        K.box("burnt", (0, -40, -H / 2 - 20), (30, L * 0.7, 40))
        if tier >= 3:
            # the bow rebuilt: a fresh armoured prow with scaffold
            K.box("armorB", (0, L / 2 + 30, -8), (W * 0.62, 80, H * 0.62))
            K.box("hull2B", (0, L / 2 + 75, -14), (W * 0.36, 40, H * 0.38))
            for k in range(6):
                K.seg("trimB", (-W / 2, L / 2 - 120 + k * 22, H / 2 + 10), (W / 2, L / 2 - 120 + k * 22, H / 2 + 10), 2)
        # the Hearth: the hangar hall opens to starboard (+X); lit interior, ships nose-in round the table
        hy0, hy1 = -160.0, 120.0
        K.box("interior", (W / 2 - 64, (hy0 + hy1) / 2, -4), (2, hy1 - hy0, 76))
        K.box("deck", (W / 2 - 30, (hy0 + hy1) / 2, -42), (70, hy1 - hy0 + 8, 4))
        for k in range(8):
            yy = hy0 + 8 + k * (hy1 - hy0 - 16) / 7
            K.box("trimB", (W / 2 + 1, yy, -4), (4, 4, 80))
        for k in range(12):
            K.box("l_sodium", (W / 2 - 40 + (k % 2) * 16, hy0 + 14 + k * 21, 30), (6, 2, 1))
        K.cyl("trimB", (W / 2 - 34, -20, -36), 16, 6, n=32)
        K.cyl("holo", (W / 2 - 34, -20, -18), 15, 26, n=48, r2=20, cap=False)
        K.sphere("holo_amber", (W / 2 - 34, -20, -12), 7, n=16, m=8)
        berths = {1: 2, 2: 4, 3: 6}[tier]
        for b in range(6):
            yy = hy0 + 30 + b * (hy1 - hy0 - 60) / 5
            if b < berths:
                simple_ship(K, (W / 2 - 18, yy, -30), 34, heading=-90 + (0 if yy > -20 else 0), livery=["hull", "hull2", "armor"][b % 3])
                K.box("l_amber", (W / 2 + 4, yy, -40), (6, 6, 1))
            else:
                K.box("l_dim", (W / 2 + 4, yy, -40), (6, 6, 1))
        lamp((W / 2 - 30, -20, 0), "#FFAE4A", 1.5e6 * (0.6 + 0.2 * tier), 30)
        # the hangar mouth: amber edge lights round the opening
        for yy in (hy0, hy1):
            K.box("l_amber", (W / 2 + 1, yy, -4), (2, 2, 78))
        for zz in (-42, 34):
            K.box("l_amber", (W / 2 + 1, (hy0 + hy1) / 2, zz), (2, hy1 - hy0, 2))
        lamp((W / 2 - 34, -20, -10), "#2EC4B6", 2e6, 12)
        # the breaker yard at the stern: a cradle with cutting arms holding a towed wreck
        sy = -L / 2 - 150
        arms = {1: 1, 2: 2, 3: 4}[tier]
        K.box("trimB", (0, -L / 2 - 40, 0), (40, 80, 40))
        K.box("armorB", (0, sy, -70), (180, 120, 14))
        for k in range(arms):
            a = [0, 180, 90, 270][k]
            p = Vector((math.cos(math.radians(a)) * 95, sy + math.sin(math.radians(a)) * 70, -40))
            q = Vector((math.cos(math.radians(a)) * 40, sy + math.sin(math.radians(a)) * 25, 10))
            K.seg("hull2B", p, q, 10)
            K.seg("l_ember", q, Vector((0, sy, 0)) + (q - Vector((0, sy, 0))) * 0.3, 0.8)
            lamp(tuple(q), "#FF6A2A", 6e5, 3)
        K.box("rust", (0, sy, 0), (70, 46, 34), Rz(22) @ Rx(12))
        K.box("burnt", (10, sy + 12, 16), (36, 20, 18), Rz(-8))
        for k in range(18):
            K.box("l_ember", (r.uniform(-30, 30), sy + r.uniform(-20, 20), r.uniform(-12, 22)), (r.uniform(0.6, 2), 0.6, 0.6))
        # the trade spar (tier 2+) with a merchant hauler moored
        if tier >= 2:
            K.seg("trimB", (0, 160, H / 2 + 10), (0, 160, H / 2 + 220), 10)
            K.seg("trimB", (-90, 160, H / 2 + 180), (90, 160, H / 2 + 180), 7)
            simple_ship(K, (-60, 160, H / 2 + 150), 90, heading=0, livery="hull2", engines=False)
            nav(K, (0, 160, H / 2 + 225), "l_white")
            if tier >= 3:
                simple_ship(K, (60, 160, H / 2 + 150), 70, heading=180, livery="armor", engines=False)
        # foundry stacks (tier 3): radiators and a glowing smelter
        if tier >= 3:
            for k in range(4):
                K.box("hull2B", (-W / 2 - 12, -260 + k * 50, 20), (8, 30, 110))
                K.box("l_ember", (-W / 2 - 17, -260 + k * 50, 20), (1, 24, 100))
        # nav lights along the hull
        for k in range(10):
            nav(K, (-W / 2, -L / 2 + k * L / 9, H / 2), "l_red")
            nav(K, (W / 2, -L / 2 + k * L / 9, H / 2), "l_lime")
        # the gates ahead of the bow; how many burn depends on the tier
        gates = [((-420, L / 2 + 900, 40), 130), ((260, L / 2 + 1150, -60), 110), ((700, L / 2 + 700, 120), 95)]
        for gi, (gc, gr) in enumerate(gates):
            gate(K, gc, gr, lit=gi < tier, facing=10 - gi * 25)
        # traffic and visitors
        if tier >= 2:
            for k in range(2 + tier):
                simple_ship(K, (r.uniform(-300, 400), r.uniform(200, 900), r.uniform(-60, 120)), r.uniform(26, 50),
                            heading=r.uniform(-30, 30), livery=r.choice(["hull", "hull2"]))
        return K.flush()

    def den_roost():
        """Option B: THE ROOST, a lattice frame built out over an ice moonlet."""
        K = Kit("roost")
        K.sphere("ice", (0, 0, -120), 330, n=48, m=24, noise=0.06, seed=4, squash=(1, 0.92, 0.8))
        rocks(K, (0, 0, -120), 40, 260, 10, 40, mat="ice", seed=9, flat=0.6)
        cell = 70
        for ix in range(-3, 4):
            for iy in range(-2, 3):
                for iz in range(0, 3):
                    if abs(ix) + abs(iy) + iz > 6:
                        continue
                    c = Vector((ix * cell, iy * cell, 140 + iz * cell))
                    for d in ((cell, 0, 0), (0, cell, 0), (0, 0, cell)):
                        K.seg("trimB", c, c + Vector(d), 4)
                    if (ix + iy + iz) % 3 == 0:
                        K.box(random.choice(["hullB", "hull2B", "armorB"]), c + Vector((cell / 2, cell / 2, cell / 2)), (cell * 0.8, cell * 0.8, cell * 0.6))
                        windows(K, c.x + 6, c.x + cell - 6, c.y + cell * 0.1 - 0.5, c.z + 12, c.z + cell * 0.7, density=0.5, seed=ix * 31 + iy * 7 + iz)
        for k in range(6):
            a = math.radians(30 + k * 60)
            base = Vector((math.cos(a) * 230, math.sin(a) * 180, 200))
            tip = base + Vector((math.cos(a) * 120, math.sin(a) * 120, 0))
            K.seg("armorB", base, tip, 12, 6)
            K.box("deck", tip, (50, 50, 4))
            if k < 4:
                simple_ship(K, tip + Vector((0, 0, 14)), 34, heading=math.degrees(-a) + 90, livery=["hull", "hull2", "armor", "hull"][k])
            K.box("l_amber", tip + Vector((0, 0, 3)), (8, 8, 1))
        K.cyl("trimB", (0, 0, 380), 30, 8, n=24)
        K.cyl("holo", (0, 0, 400), 28, 30, n=40, r2=36, cap=False)
        for k in range(5):
            K.box("hull2B", (-260 + k * 30, -230, 160), (20, 20, 70))
            K.box("l_ember", (-260 + k * 30, -241, 160), (14, 1, 60))
        gate(K, (-200, 900, 260), 120, lit=True, facing=15)
        lamp((0, 0, 420), "#2EC4B6", 3e6, 20)
        lamp((150, 0, 300), "#FFAE4A", 6e6, 40)
        return K.flush()

    def den_wheel():
        """Option C: THE WHEEL, a ring den round an ancient gate; berths on the rim face the gate."""
        K = Kit("wheel")
        R = Rx(78)
        K.torus("bone", (0, 0, 0), 150, 22, n=64, m=10, R=R)
        K.torus("gate_glow", (0, 0, 0), 132, 4, n=64, m=8, R=R)
        for i in range(40):
            a = 2 * math.pi * i / 40
            K.box("hullB", R @ Vector((math.cos(a) * 470, math.sin(a) * 470, 0)), (70, 52, 40), R @ Matrix.Rotation(a, 3, "Z"))
            if i % 2 == 0:
                K.box("window", R @ Vector((math.cos(a) * 444, math.sin(a) * 444, 0)), (2, 40, 6), R @ Matrix.Rotation(a, 3, "Z"))
        K.torus("trimB", (0, 0, 0), 470, 8, n=96, m=8, R=R)
        for k in range(6):
            a = 2 * math.pi * k / 6
            K.seg("trimB", R @ Vector((math.cos(a) * 175, math.sin(a) * 175, 0)), R @ Vector((math.cos(a) * 440, math.sin(a) * 440, 0)), 10)
        for k in range(8):
            a = 2 * math.pi * (k + 0.5) / 8
            p = R @ Vector((math.cos(a) * 400, math.sin(a) * 400, 30))
            if k < 4:
                simple_ship(K, tuple(p), 30, heading=math.degrees(a) + 90, livery=["hull", "hull2", "armor", "hull"][k], pitch=0)
        lamp((0, -200, 200), "#A8CCFF", 4e6, 40)
        return K.flush()

    # ================================================================================================ the Hearth
    def hearth():
        K = Kit("hearth")
        Lh, Wh, Hh = 200.0, 120.0, 46.0
        K.box("deck", (0, 0, -2), (Wh, Lh, 4))
        K.box("interior", (0, 0, Hh + 2), (Wh, Lh, 4))
        for sx in (-1, 1):
            K.box("interior", (sx * Wh / 2, 0, Hh / 2), (4, Lh, Hh))
        K.box("interior", (0, Lh / 2, Hh / 2), (Wh, 4, Hh))
        for k in range(14):
            y = -Lh / 2 + 10 + k * (Lh - 20) / 13
            for sx in (-1, 1):
                K.box("trimB", (sx * (Wh / 2 - 3), y, Hh / 2), (4, 3, Hh))
            K.box("trimB", (0, y, Hh - 2), (Wh, 3, 3))
            K.box("l_sodium", (0, y, Hh - 4), (24, 1.2, 0.6))
        # deck markings
        for k in range(24):
            a = 2 * math.pi * k / 24
            K.box("l_amber", (math.cos(a) * 36, math.sin(a) * 36, 0.2), (2.5, 0.6, 0.3), Rz(math.degrees(a) + 90))
        # the table and the board
        K.cyl("trimB", (0, 0, 3), 14, 6, n=40)
        K.cyl("armorB", (0, 0, 7), 16, 2, n=40)
        # the hologram: the heist station in miniature, and job cards around it
        K.cyl("holo_ice", (0, 0, 22), 1.2, 22, n=12)
        for z, rr in ((16, 6), (22, 8), (27, 5)):
            K.torus("holo_ice", (0, 0, z), rr, 0.3, n=48, m=6)
        K.sphere("holo_amber", (0, 0, 22), 1.6, n=12, m=6)
        for k in range(5):
            a = math.radians(-60 + k * 30)
            K.box("holo_amber" if k == 2 else "holo", (math.cos(a + 1.57) * 22, math.sin(a + 1.57) * 22, 30),
                  (9, 0.2, 6), Rz(math.degrees(a)))
        # four berths nose-in round the table: three crews home (look-book NOCTURNE ships), one open with its beacon lit
        import ld_ships
        D = dict(ld_ships.DESIGNS["nocturne"])
        ships = [(-40, 34, "light", True), (40, 34, "heavy", True), (-40, -34, "light", True), (40, -34, None, False)]
        for i, (x, y, key, occ) in enumerate(ships):
            a = math.degrees(math.atan2(-y, -x))
            if occ:
                rt, sz = ld_scenes.build_ship(D[key](), S, mats, ld_scenes.Things(), f"berth{i}", plumes=False)
                rt.location = (x, y, 7)
                rt.rotation_euler = (0, 0, math.radians(a - 90))
            K.box("l_amber" if occ else "l_dim", (x * 1.12, y * 1.12, 0.3), (16, 16, 0.3), Rz(a))
        K.box("l_white", (40 * 1.3, -34 * 1.3, 10), (1.2, 1.2, 18))
        lamp((0, 0, 30), "#2EC4B6", 6e4, 4)
        lamp((0, 0, 60), "#FFAE4A", 2e5, 40)
        for x, y, _, occ in ships:
            lamp((x, y, 30), "#FFAE4A" if occ else "#FFF1D6", 6e4 if occ else 3e4, 8)
        # the hangar mouth glimpses space
        K.box("l_white", (0, -Lh / 2, Hh * 0.2), (Wh * 0.8, 0.5, 0.6))
        return K.flush()

    # ================================================================================================ heist stations
    def reliquary(cutaway=False):
        """Option A: THE RELIQUARY (Vestari), a vertical spindle; three choir rings turn at their own rates."""
        K = Kit("reliquary")
        Hh = 1100.0
        K.cyl("obsidian", (0, 0, 0), 38, Hh, n=24)
        for z, rr, h in ((-420, 90, 80), (-150, 120, 70), (0, 150, 120), (180, 110, 60), (430, 80, 70)):
            K.cyl("obsidian", (0, 0, z), rr, h, n=32, r2=rr * 0.75)
            K.cyl("pearl", (0, 0, z + h / 2 + 2), rr * 0.75, 4, n=32)
            for k in range(16):
                a = 2 * math.pi * k / 16
                K.box("l_ice", (math.cos(a) * (rr + 0.5), math.sin(a) * (rr + 0.5), z), (2, 2, h * 0.6), Rz(math.degrees(a)))
        # the vault (sphere at the core)
        K.sphere("pearl", (0, 0, 0), 70, n=32, m=16)
        # choir rings with gaps
        for z, R0, gap0, tilt in ((-250, 260, 40, 0), (90, 330, 160, 0), (320, 230, 270, 0)):
            for a0 in range(0, 360, 60):
                if gap0 <= a0 < gap0 + 60:
                    continue
                K.torus("pearl", (0, 0, z), R0, 10, n=24, m=8, arc=(a0 + 3, a0 + 57), flat_k=2.2)
                K.torus("l_ice", (0, 0, z + 22), R0, 1.2, n=24, m=4, arc=(a0 + 3, a0 + 57))
            for k in range(4):
                a = math.radians(gap0 + 120 + k * 60)
                K.seg("obsidian", (math.cos(a) * 40, math.sin(a) * 40, z), (math.cos(a) * R0, math.sin(a) * R0, z), 6)
        # sensor eyes: translucent cones sweeping
        for z, a in ((-250, 30), (90, 200), (320, 300), (520, 120)):
            p = Vector((math.cos(math.radians(a)) * 60, math.sin(math.radians(a)) * 60, z))
            d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), -0.25)).normalized()
            Rr = d.to_track_quat("Z", "Y").to_matrix()
            K.cyl("holo_cone", p + d * 160, 2, 320, n=24, R=Rr, r2=120, cap=False)
            K.sphere("l_red", p, 6, n=10, m=6)
        # the crown vents and the pilgrim dock
        for k in range(6):
            a = 2 * math.pi * k / 6
            K.seg("obsidian", (0, 0, Hh / 2 - 40), (math.cos(a) * 120, math.sin(a) * 120, Hh / 2 + 80), 12)
            K.box("l_ice", (math.cos(a) * 120, math.sin(a) * 120, Hh / 2 + 80), (6, 6, 6))
        for k in range(3):
            a = 2 * math.pi * k / 3
            tip = Vector((math.cos(a) * 200, math.sin(a) * 200, -Hh / 2 + 40))
            K.seg("obsidian", (0, 0, -Hh / 2 + 60), tip, 14)
            K.box("pearl", tip, (40, 40, 6))
            simple_ship(K, tip + Vector((0, 0, -14)), 28, heading=math.degrees(a), livery="armor")
        # pickets and patrols
        for k in range(5):
            a = 2 * math.pi * k / 5 + 0.3
            K.sphere("obsidian", (math.cos(a) * 900, math.sin(a) * 900, -100 + k * 60), 12, n=12, m=6)
            for RR in (Rx(90), Ry(90), Matrix.Identity(3)):
                K.torus("holo_faint", (math.cos(a) * 900, math.sin(a) * 900, -100 + k * 60), 140, 0.8, n=64, m=4, R=RR)
            K.box("l_ice", (math.cos(a) * 900, math.sin(a) * 900, -88 + k * 60), (4, 4, 4))
        for k in range(2):
            simple_ship(K, (-500 + k * 30, -300, 200 + k * 12), 26, heading=60, livery="armor")
        rocks(K, (0, 0, -300), 120, 1600, 6, 30, mat="ice", seed=21, flat=0.15)
        lamp((0, 0, 0), "#9FD8FF", 1e7, 50)
        lamp((0, -400, 600), "#9FD8FF", 6e6, 80)
        return K.flush()

    def counting_house():
        """Option B: THE COUNTING-HOUSE (Triple Alliance), a stepped jade bipyramid with customs lanes."""
        K = Kit("counting")
        for k in range(7):
            s = 520 - k * 66
            K.box("jade", (0, 0, k * 46), (s, s, 40))
            K.box("jade", (0, 0, -k * 46 - 46), (s, s, 40))
            K.box("gold", (0, 0, k * 46 + 21), (s - 20, s - 20, 2))
            for sx in (-1, 1):
                windows(K, -s / 2 + 8, s / 2 - 8, sx * (s / 2 + 0.4), k * 46 - 18, k * 46 + 18, density=0.6, seed=k * 3 + sx)
                windows(K, -s / 2 + 8, s / 2 - 8, sx * (s / 2 + 0.4), -k * 46 - 64, -k * 46 - 28, density=0.6, seed=k * 5 + sx, axis="y")
        K.box("jade2", (0, 0, 7 * 46), (60, 60, 120))
        K.box("l_lime", (0, 0, 7 * 46 + 62), (10, 10, 4))
        for k in range(4):
            a = math.radians(k * 90)
            p = Vector((math.cos(a) * 330, math.sin(a) * 330, 0))
            K.seg("jade2", Vector((math.cos(a) * 250, math.sin(a) * 250, 0)), p, 30, 20)
            gate(K, p + Vector((math.cos(a) * 60, math.sin(a) * 60, 0)), 50, lit=True, facing=math.degrees(a) + 90)
        r = random.Random(5)
        for lane in range(4):
            a = math.radians(lane * 90)
            for j in range(7):
                d = 450 + j * 140
                simple_ship(K, (math.cos(a) * d + r.uniform(-20, 20), math.sin(a) * d + r.uniform(-20, 20), r.uniform(-15, 15)),
                            r.uniform(30, 90), heading=math.degrees(a) + 90 + (180 if j % 2 else 0), livery=r.choice(["hull", "hull2", "armor"]))
                K.box("l_lime", (math.cos(a) * d, math.sin(a) * d, -40), (3, 3, 3))
        for k in range(8):
            K.sphere("armor", (r.uniform(-600, 600), r.uniform(-600, 600), r.uniform(100, 300)), 8, n=10, m=5)
        lamp((0, 0, 500), "#9DFF3C", 6e6, 80)
        return K.flush()

    def tithe_barge():
        """Option C: THE TITHE BARGE (Khuchad Clan), a 1.4 km barge under way with its escort."""
        K = Kit("barge")
        L = 1400.0
        K.box("rust", (0, 0, 0), (110, L, 60))
        K.box("burnt", (0, 0, -40), (80, L * 0.95, 30))
        for k in range(18):
            y = -L / 2 + 60 + k * (L - 120) / 17
            for sx in (-1, 1):
                K.box(random.choice(["c_cargo", "hull2B", "rust"]), (sx * 82, y, 10), (50, 60, 50))
            K.box("trimB", (0, y, 34), (120, 6, 8))
        K.box("armorB", (0, 60, 60), (90, 120, 70))
        K.box("l_amber", (0, 60, 96), (40, 60, 2))
        K.box("armorB", (0, L / 2 - 80, 50), (70, 120, 80))
        windows(K, -35, 35, L / 2 - 20 + 0.5, 20, 85, density=0.7, seed=2)
        for k in range(6):
            x = -45 + k * 18
            K.cyl("trimB", (x, -L / 2 - 20, 0), 12, 40, n=16, R=Rx(90))
            K.cyl("plume", (x, -L / 2 - 140, 0), 10, 220, n=16, R=Rx(90), r2=2, cap=False)
            K.box("l_engine", (x, -L / 2 - 41, 0), (18, 1, 18))
        r = random.Random(8)
        for k in range(9):
            simple_ship(K, (r.choice([-1, 1]) * r.uniform(120, 300), r.uniform(-500, 600), r.uniform(-60, 100)), r.uniform(22, 40),
                        heading=0, livery="rust")
        for k in range(24):
            nav(K, ((-55 if k % 2 else 55), -L / 2 + k * L / 23, 32), "l_red" if k % 2 else "l_ember")
        lamp((0, 60, 140), "#FFB347", 3e6, 50)
        return K.flush()

    # ================================================================================================ the tow
    def tow_scene():
        """Leaving the Reliquary: a ship hauls the wrapped Pearl on its magnet cable; the Pearl swings wide on the turn."""
        K = Kit("tow")
        import ld_ships
        root, size = ld_scenes.build_ship(ld_ships.DESIGNS["nocturne"][0][1](), S, mats, ld_scenes.Things(), "hero")
        print("HERO size", tuple(size))
        Ls = size.y
        root.rotation_euler = (0, math.radians(-6), math.radians(-72))
        root.location = (0, 0, 0)
        bpy.context.view_layer.update()
        fwd = root.matrix_world.to_3x3() @ Vector((0, 1, 0))
        mag = Vector(root.location) - fwd * (Ls * 0.5 + 0.6)
        K.box("trimB", mag + fwd * 0.6, (1.6, 1.6, 1.6))
        K.sphere("l_teal", mag, 0.7, n=12, m=6)
        pearl = mag - fwd * (Ls * 2.2) + Vector((0, Ls * 0.9, -Ls * 0.25))
        rp = Ls * 0.42
        n = 22
        prev = mag
        end = pearl + (mag - pearl).normalized() * (rp * 1.08)
        for i in range(1, n + 1):
            t = i / n
            p = mag.lerp(end, t) + Vector((0, 0, -math.sin(t * math.pi) * Ls * 0.06))
            K.seg("cable", prev, p, max(0.18, Ls * 0.012))
            prev = p
        K.sphere("pearl", pearl, rp, n=40, m=20)
        K.sphere("holo_ice", pearl, rp * 1.03, n=40, m=20)
        ax = (mag - pearl).normalized()
        Ra = ax.to_track_quat("Z", "Y").to_matrix()
        for k in range(6):
            K.torus("band", pearl, rp * 1.04, rp * 0.05, n=48, m=6, R=Ra @ Rz(k * 30) @ Rx(90))
        K.torus("band", pearl, rp * 1.04, rp * 0.06, n=48, m=6, R=Ra)
        K.cyl("band", pearl + ax * rp * 1.06, rp * 0.18, rp * 0.2, n=12, R=Ra)
        # the tattletale: the Pearl's tamper ring flares (it grazed a rock a moment ago)
        K.torus("holo_red", pearl, rp * 1.5, rp * 0.03, n=64, m=6, R=Ra @ Rx(90))
        K.torus("holo_cone", pearl, rp * 2.2, rp * 0.02, n=64, m=6, R=Ra @ Rx(90))
        # ice rocks drifting by, one just grazed
        rocks(K, pearl + Vector((Ls * 3, Ls * 4, -Ls)), 26, Ls * 6, Ls * 0.1, Ls * 0.5, mat="ice", seed=12, flat=0.5)
        K.sphere("ice", pearl + Vector((-rp * 1.6, rp * 0.6, -rp * 0.8)), rp * 0.4, n=9, m=6, noise=0.25, seed=40)
        lamp(tuple(pearl + Vector((0, 0, rp * 2))), "#9FD8FF", 2e3 * Ls, rp)
        lamp(tuple(mag), "#2EC4B6", 3e2 * Ls, 0.5)
        return K.flush(), Ls, pearl

    # ================================================================================================ shots
    t0 = time.time()
    out = os.path.join(OUT, shot + ".jpg")
    if shot.startswith("den_a"):
        tier = {"den_a": 3, "den_a_t1": 1, "den_a_t2": 2, "den_a_t3": 3}[shot]
        den_lantern(tier)
        if shot == "den_a":
            ld_scenes.aim(cam, (760, 420, 150), (30, -90, -20), fov_v=46)
        else:
            ld_scenes.aim(cam, (820, -640, 300), (0, 40, -10), fov_v=50)
        bpy.context.view_layer.update()
        planet_in_view()
    elif shot == "den_b":
        den_roost()
        ld_scenes.aim(cam, (1100, -1200, 700), (0, 0, 120), fov_v=40)
        bpy.context.view_layer.update()
        planet_in_view()
    elif shot == "den_c":
        den_wheel()
        ld_scenes.aim(cam, (1200, -1150, 650), (0, 0, 0), fov_v=42)
        bpy.context.view_layer.update()
        planet_in_view()
    elif shot == "hearth":
        hearth()
        ld_scenes.aim(cam, (44, -84, 26), (-4, 4, 8), fov_v=56)
        scene.view_settings.exposure = -0.2
    elif shot == "heist_a":
        reliquary()
        ld_scenes.aim(cam, (1250, -1150, 250), (0, 0, 60), fov_v=46)
        bpy.context.view_layer.update()
        planet_in_view(kind='giant')
    elif shot == "heist_b":
        counting_house()
        ld_scenes.aim(cam, (1500, -1550, 800), (0, 0, 40), fov_v=42)
        bpy.context.view_layer.update()
        planet_in_view()
    elif shot == "heist_c":
        tithe_barge()
        ld_scenes.aim(cam, (1300, 900, 450), (0, -60, 0), fov_v=42)
        bpy.context.view_layer.update()
        planet_in_view()
    elif shot == "tow":
        _, Ls, pearl = tow_scene()
        rel = reliquary()
        rel.location = (-900, 2600, -300)
        mid = Vector((0, 0, 0)).lerp(pearl, 0.5)
        ld_scenes.aim(cam, tuple(mid + Vector((Ls * 0.6, -Ls * 3.6, Ls * 1.3))), tuple(mid + Vector((0, 0, -Ls * 0.1))), fov_v=40)
        bpy.context.view_layer.update()
        planet_in_view(kind="giant", side=0.35, down=-0.25)
    os.makedirs(OUT, exist_ok=True)
    ld_scenes.render(scene, out)
    print(f"DENHEIST done {shot} in {time.time() - t0:.1f}s")


# ======================================================================================================================
# Driver
# ======================================================================================================================
def main():
    if "--blender" in sys.argv:
        argv = sys.argv[sys.argv.index("--") + 1:]
        blender_main(argv[1], "--draft" in argv)
        return
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    draft = "--draft" in sys.argv
    shots = args[0].split(",") if args else SHOTS
    log_dir = os.path.join(ROOT, "Logs", "tools")
    os.makedirs(log_dir, exist_ok=True)
    for s in shots:
        log = os.path.join(log_dir, f"denheist-{s}.log")
        t0 = time.time()
        cmd = [BLENDER, "-b", "--factory-startup", "--python", os.path.abspath(__file__), "--", "--blender", s]
        if draft:
            cmd.append("--draft")
        with open(log, "w") as fh:
            subprocess.call(cmd, stdout=fh, stderr=subprocess.STDOUT)
        txt = open(log).read()
        ok = "DENHEIST done" in txt
        print(f"{s}: {'ok' if ok else 'FAILED'} {time.time() - t0:.0f}s log={log}", flush=True)
        if not ok:
            print("\n".join([l for l in txt.splitlines() if "Error" in l or "Traceback" in l or "line " in l][-12:]), flush=True)


if __name__ == "__main__":
    main()
