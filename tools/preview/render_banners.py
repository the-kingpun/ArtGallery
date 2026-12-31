"""Renders the banners that this project's Program.cs wrote. Needs Blender's bpy package.

Usage: python3 render_banners.py <folder> raw                             first: the pictures that Program.cs reads
       python3 render_banners.py <folder> <pixels> <icon|view> <name>...  then, for each <style>_<wall|pole>_<blank|image>

"view" also moves the cloth the way the game's shader does in a strong wind.
"""
import math
import os
import sys

import numpy as np
from PIL import Image

A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'assets', '')
D = sys.argv[1]
STYLES = ('classic', 'straight', 'tattered', 'swallowtail')

if sys.argv[2] == 'raw':
    for s in STYLES:
        folds = Image.open(A + 'banner_' + s + '.png').convert('RGBA')
        # Unity counts rows from the bottom.
        open(os.path.join(D, 'folds_%s.raw' % s), 'wb').write(np.asarray(folds)[::-1].tobytes())
        open(os.path.join(D, 'trim_%s.raw' % s), 'wb').write(np.asarray(Image.open(A + 'trim_' + s + '.png').convert('RGBA'))[::-1].tobytes())
        art = os.path.join(D, 'art_%s.png' % s)
        if os.path.exists(art):
            size = (folds.width * 2, folds.height * 2)
            open(os.path.join(D, 'art_%s.raw' % s), 'wb').write(np.asarray(Image.open(art).convert('RGBA').resize(size, Image.LANCZOS))[::-1].tobytes())
    sys.exit()

import bpy
from mathutils import Vector


def ripple(v, hang, time=31.0, wind=.8):
    """The part of the game's shader that moves the cloth, with the numbers of its banner material."""
    speed, distance = 50, .5
    f = speed * (wind * .5 + .5) * time / 20
    long = math.sin(v[1] * 10 + v[0] * 10 + f * .61234)
    x = math.sin(v[1] * 10 + v[0] * 10 + f) * long * distance * wind * .1
    y = math.sin(v[0] * 10 + v[2] * 10 + f) * distance * wind * .05
    z = math.sin(v[1] * 10 + v[2] * 10 + f) * long * distance * wind * .1
    return [v[0] + x * hang, v[1] + y * hang, v[2] + z * hang]


def material(name, image, gloss, metal, cut=False):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bs = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage')
    t.image = image
    nt.links.new(t.outputs[0], bs.inputs['Base Color'])
    if cut:
        c = nt.nodes.new('ShaderNodeMath')
        c.operation = 'GREATER_THAN'
        c.inputs[1].default_value = .5
        nt.links.new(t.outputs[1], c.inputs[0])
        nt.links.new(c.outputs[0], bs.inputs['Alpha'])
    bs.inputs['Roughness'].default_value = 1 - gloss
    bs.inputs['Metallic'].default_value = metal
    return m


def run(name, res, icon):
    style, stand, kind = name.split('_')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    lines = iter(open(os.path.join(D, 'banner_%s_%s.txt' % (style, stand))).read().split('\n'))
    W, H, rx, ry, rz, beam = map(float, next(lines).split())
    raw = np.fromfile(os.path.join(D, '%s_%s.raw' % (kind, style)), 'uint8')
    k = 1 if kind == 'blank' else 2
    h = 1024 * k
    w = len(raw) // 4 // h
    Image.fromarray(raw.reshape(h, w, 4)[::-1], 'RGBA').save(os.path.join(D, 'cloth_' + name + '.png'))
    cloth = bpy.data.images.load(os.path.join(D, 'cloth_' + name + '.png'), check_existing=False)
    cloth.alpha_mode = 'CHANNEL_PACKED'
    gold = material('gold', bpy.data.images.load(A + 'gold.png'), .5, .35)
    dark = material('dark', bpy.data.images.load(A + 'dark.png'), .3, 0)
    low, high = [1e9] * 3, [-1e9] * 3
    for part, mats in (('body', [gold, dark]), ('cloth', [material('cloth', cloth, 0, 0, True)]), ('clasps', [gold])):
        n, t = map(int, next(lines).split())
        V = [list(map(float, next(lines).split())) for _ in range(n)]
        T = [list(map(int, next(lines).split())) for _ in range(t)]
        if not n:
            continue
        P = []
        for v in V:
            p = v[:3]
            if part != 'body':
                p = ripple(p, v[8]) if not icon else p
                p = [p[0] + rx, p[1] + ry, p[2] + rz]
            P.append(p)
            low = [min(a, b) for a, b in zip(low, p)]
            high = [max(a, b) for a, b in zip(high, p)]
        me = bpy.data.meshes.new(part)
        me.from_pydata([(p[0], p[2], p[1]) for p in P], [], [(q[0], q[2], q[1]) for q in T])
        uv = me.uv_layers.new()
        for l in me.loops:
            uv.data[l.index].uv = V[l.vertex_index][6:8]
        for i, p in enumerate(me.polygons):
            p.material_index = T[i][3]
            p.use_smooth = True
        if part == 'body' or icon:
            me.normals_split_custom_set_from_vertices([Vector((v[3], v[5], v[4])).normalized() for v in V])
        for m in mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(part, me)
        sc.collection.objects.link(ob)
    if beam:
        bpy.ops.mesh.primitive_cube_add(size=1, location=(rx, rz, ry), scale=(1.41, .2, .2))
        bpy.context.object.data.materials.append(material('beam', bpy.data.images.load(A + 'weathered.png'), .1, 0))
        low, high = [min(low[0], -.7), low[1], low[2]], [max(high[0], .7), max(high[1], ry + .1), high[2]]
    co = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    sc.collection.objects.link(co)
    sc.camera = co
    d = Vector((0, -1, 0)) if icon else Vector((.45, -1, .12)).normalized()
    if len(sys.argv) > 4 and sys.argv[3] == 'back':
        d = Vector((.4, 1, .1)).normalized()
    middle = Vector((0, 0, (low[1] + high[1]) / 2))
    S = max(high[1] - low[1], high[0] - low[0])
    co.location = middle + d * 10
    co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    co.data.type = 'ORTHO'
    co.data.ortho_scale = S * 1.05
    for loc, e in (((-2, -3, 3), 2.6), ((3, -2, .5), .5), ((1, 3, 2), 1.2)):
        s = bpy.data.lights.new('s', 'SUN')
        s.energy = e
        s.angle = .15
        so = bpy.data.objects.new('s', s)
        sc.collection.objects.link(so)
        so.rotation_euler = (-Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    world = bpy.data.worlds.new('w')
    sc.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (.8, .85, .95, 1)
    world.node_tree.nodes['Background'].inputs[1].default_value = .55
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 12
    sc.cycles.use_denoising = False
    sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.view_settings.view_transform = 'Standard'
    sc.render.filepath = os.path.join(D, name + '.png')
    bpy.ops.render.render(write_still=True)


for name in sys.argv[4:]:
    run(name, int(sys.argv[2]), sys.argv[3] == 'icon')
