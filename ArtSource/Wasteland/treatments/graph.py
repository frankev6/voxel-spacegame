"""Blender 5.2 nodes shared by the material and compositor graphs."""

import bpy
from studio import rgb


def tuse(t):
    global tree
    tree = t


def node(name):
    return tree.nodes.new(("CompositorNode" + name[1:]) if name.startswith("@") else "ShaderNode" + name)


def feed(a, s):
    if isinstance(a, bpy.types.NodeSocket):
        tree.links.new(a, s)
    elif isinstance(a, str) and s.type == "RGBA":
        s.default_value = rgb(a)
    elif isinstance(a, (float, int)) and s.type == "RGBA":
        s.default_value = (a, a, a, 1.0)
    elif isinstance(a, (float, int)) and s.type == "VECTOR":
        s.default_value = (a, a, a)
    else:
        s.default_value = a


def op(code, *args):
    n = node("Math")
    n.operation = code
    for i, a in enumerate(args):
        feed(a, n.inputs[i])
    return n.outputs[0]


def add(a, b):
    return op("ADD", a, b)


def sub(a, b):
    return op("SUBTRACT", a, b)


def mul(a, b):
    return op("MULTIPLY", a, b)


def div(a, b):
    return op("DIVIDE", a, b)


def frac(a):
    return op("FRACT", a)


def amin(a, b):
    return op("MINIMUM", a, b)


def amax(a, b):
    return op("MAXIMUM", a, b)


def mag(a):
    return op("ABSOLUTE", a)


def sq(a):
    return mul(a, a)


def inv(a):
    return sub(1.0, a)


def power(a, e):
    return op("POWER", a, e)


def cosn(a):
    return op("COSINE", a)


def sinn(a):
    return op("SINE", a)


def gt(a, b):
    return op("GREATER_THAN", a, b)


def sat(a):
    return amin(1.0, amax(a, 0.0))


def remap(a, lo, hi):
    return sat(div(sub(a, lo), hi - lo))


def vop(code, *args):
    n = node("VectorMath")
    n.operation = code
    for i, a in enumerate(args):
        feed(a, n.inputs[i])
    return n.outputs[1 if code in ("DOT_PRODUCT", "DISTANCE", "LENGTH") else 0]


def vadd(a, b):
    return vop("ADD", a, b)


def vmul(a, b):
    return vop("MULTIPLY", a, b)


def vdot(a, b):
    return vop("DOT_PRODUCT", a, b)


def spl(a):
    n = node("SeparateXYZ")
    feed(a, n.inputs[0])
    return n.outputs[0], n.outputs[1], n.outputs[2]


def vec(*args):
    n = node("CombineXYZ")
    for i, a in enumerate(args):
        feed(a, n.inputs[i])
    return n.outputs[0]


def mix(a, b, f=0.5, mode="MIX"):
    n = node("Mix")
    n.data_type = "RGBA"
    n.blend_type = mode
    feed(f, n.inputs[0])
    feed(a, n.inputs[6])
    feed(b, n.inputs[7])
    return n.outputs[2]


def prod(a, b, f=1.0):
    return mix(a, b, f, "MULTIPLY")


def plus(a, b, f=1.0):
    return mix(a, b, f, "ADD")


def ramp(x, points, interp="LINEAR"):
    n = node("ValToRGB")
    n.color_ramp.interpolation = interp
    for i, (p, c) in enumerate(points):
        e = n.color_ramp.elements[i] if i < 2 else n.color_ramp.elements.new(p)
        e.position = p
        e.color = rgb(c) if isinstance(c, str) else ((c, c, c, 1.0) if isinstance(c, (float, int)) else c)
    feed(x, n.inputs[0])
    return n.outputs[0]


def noise(p, scale=1, d=3, r=0.65, kind=0):
    n = node("TexNoise")
    for name, a in zip(["Vector", "Scale", "Detail", "Roughness"], [p, scale, d, r]):
        feed(a, n.inputs[name])
    return n.outputs[kind]


def lum(a):
    n = node("@RGBToBW")
    feed(a, n.inputs[0])
    return n.outputs[0]


def blur(a, r):
    n = node("@Blur")
    feed(a, n.inputs[0])
    feed((r, r), n.inputs[1])
    return n.outputs[0]


def edge(a):
    n = node("@Filter")
    feed(a, n.inputs[0])
    feed("Sobel", n.inputs["Type"])
    return lum(n.outputs[0])


def dilate(a, r=1):
    n = node("@DilateErode")
    feed(a, n.inputs[0])
    feed(r, n.inputs["Size"])
    return n.outputs[0]


def glow(a, strength=0.3, size=0.19, level=0.95):
    n = node("@Glare")
    feed("Fog Glow", n.inputs["Type"])
    feed("High", n.inputs["Quality"])
    feed(strength, n.inputs["Strength"])
    feed(size, n.inputs["Size"])
    feed(level, n.inputs["Threshold"])
    feed(a, n.inputs[0])
    return n.outputs[0]


def compositor(s):
    t = bpy.data.node_groups.new("Finishing", "CompositorNodeTree")
    s.compositing_node_group = t
    tuse(t)
    t.interface.new_socket(name="Image", in_out="OUTPUT", socket_type="NodeSocketColor")
    rl = node("@RLayers")
    return rl.outputs


def out(result):
    n = tree.nodes.new("NodeGroupOutput")
    n.is_active_output = True
    feed(result, n.inputs[0])


def coords(img, space="Pixel"):
    c = node("@ImageCoordinates")
    feed(img, c.inputs["Image"])
    return c.outputs[space]


def contours(passes, final):
    """Print thick silhouettes outside the forms and finer marks on material folds."""
    depth = amin(passes["Depth"], 80)
    # Remove single flecks of airborne grit from the depth mask before
    # expanding the outline. They stay luminous in the underlying image.
    radius = 2 if final else 1
    # Wide pen only touches solid masses. The narrow pen still follows
    # cables, scarf tips and flying material without boxing in each spark.
    solid = dilate(depth, 3 * radius)
    near = dilate(solid, -5 * radius)
    profile = remap(sub(depth, near), 0.69, 2.85)
    fine = amax(mul(remap(edge(passes["Normal"]), 0.63, 2.84), 0.58), mul(remap(edge(depth), 0.3, 1.29), 0.79))
    ink = mul(amax(profile, fine), sub(1.0, mul(remap(near, 14, 47), 0.88)))
    # Let lights and the jet plume burn through, including their penumbra.
    emit = remap(lum(passes["Emission"]), 0.3, 1.1)
    radiance = blur(dilate(emit, radius), radius * 2)
    return mul(blur(ink, 1.25 if final else 1), inv(mul(radiance, 0.93)))
