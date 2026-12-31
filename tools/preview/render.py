"""Renders the models that this project's Program.cs wrote. Needs Blender's bpy package.

Usage: python3 render.py <folder> <pixels> <icon|view|back> <name>...   A name is a style and the number of a size, as in oval0.
The images are written beside the models. "icon" looks straight at the front, or from the side at desktop frames.
For theatre signs, MARQUEE=<step>,<light|blue>,<board|art>,<day|night> in the environment sets the lights and the picture.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'assets', '')
D = sys.argv[1]
STEP, LIGHT, SHOWS, TIME = os.environ.get('MARQUEE', '0,light,board,day').split(',')

def raw(name):
    """A picture from Program.cs as a Blender image."""
    im = bpy.data.images.new(name, 192, 128)
    im.pixels = [b / 255 for b in open(os.path.join(D, name + '.raw'), 'rb').read()]
    im.pack()
    return im

def run(name,out,res,icon,back,view=(0.25,0.15)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene
    L=open(os.path.join(D, name + '.txt')).read().split('\n')
    fin=[f.split(':') for f in L[0].split()]
    W,H,ph,B,bh,*desk=map(float,L[1].split())
    n=int(L[2])
    V=[list(map(float,l.split())) for l in L[3:3+n]]
    T=[list(map(int,l.split())) for l in L[3+n:] if l]
    # art.png in the same folder is the picture. Unity x,y,z -> Blender x,z,y (viewed from -y); this swap flips handedness exactly like Unity
    me=bpy.data.meshes.new('b')
    me.from_pydata([(v[0],v[2],v[1]) for v in V],[],[(t[0],t[2],t[1]) for t in T])
    uv=me.uv_layers.new()
    for l in me.loops: uv.data[l.index].uv=V[l.vertex_index][6:8]
    for i,p in enumerate(me.polygons):
        p.material_index=T[i][3]
        p.use_smooth=True
    me.normals_split_custom_set_from_vertices([Vector((v[3],v[5],v[4])).normalized() for v in V])
    ob=bpy.data.objects.new('b',me)
    sc.collection.objects.link(ob)
    for f in fin:
        m=bpy.data.materials.new(f[0])
        m.use_nodes=True
        nt=m.node_tree
        bs=nt.nodes['Principled BSDF']
        t=nt.nodes.new('ShaderNodeTexImage')
        t.image=raw('bulbs') if f[0]=='bulbs' else bpy.data.images.load(A+f[0]+'.png')
        if f[0]=='bulbs':
            e=nt.nodes.new('ShaderNodeTexImage')
            e.image=raw('bulbs_'+LIGHT)
            move=nt.nodes.new('ShaderNodeMapping')
            move.inputs['Location'].default_value=(int(STEP)/3,0,0)
            nt.links.new(nt.nodes.new('ShaderNodeTexCoord').outputs['UV'],move.inputs['Vector'])
            for x in (t,e): nt.links.new(move.outputs[0],x.inputs['Vector'])
            nt.links.new(e.outputs[0],bs.inputs['Emission Color'])
            bs.inputs['Emission Strength'].default_value=2.2
        nt.links.new(t.outputs[0],bs.inputs['Base Color'])
        bs.inputs['Roughness'].default_value=1-float(f[1])
        bs.inputs['Metallic'].default_value=float(f[2])
        me.materials.append(m)
    pm=bpy.data.meshes.new('p')
    y=bh-ph
    pm.from_pydata([(-W/2,y,-H/2),(W/2,y,-H/2),(W/2,y,H/2),(-W/2,y,H/2)],[],[(0,1,2,3)])
    u=pm.uv_layers.new()
    sign=any(f[0]=='bulbs' for f in fin)
    board=sign and SHOWS=='board'
    rows=round(H/.2) if board else 1
    for i,c in enumerate([(0,0),(1,0),(1,1),(0,1)]): u.data[i].uv=(c[0],c[1]*rows)
    po=bpy.data.objects.new('p',pm)
    sc.collection.objects.link(po)
    m=bpy.data.materials.new('pic')
    m.use_nodes=True
    nt=m.node_tree
    bs=nt.nodes['Principled BSDF']
    bs.inputs['Roughness'].default_value=.9
    t=nt.nodes.new('ShaderNodeTexImage')
    t.image=bpy.data.images.load(A+'marquee_board.png' if board else os.path.join(D, 'art.png'))
    nt.links.new(t.outputs[0],bs.inputs['Base Color'])
    pm.materials.append(m)
    cam=bpy.data.cameras.new('c')
    co=bpy.data.objects.new('c',cam)
    sc.collection.objects.link(co)
    sc.camera=co
    S=max(W,H)+2*B
    mid=Vector((0,0,0))
    if desk:
        y,z,sx,sy,scale,lean=desk
        for o in (ob,po):
            o.location=(0,z,y)
            o.rotation_euler=(-math.radians(lean),0,0)
            o.scale=(scale,)*3
        S=max(sx,sy)*1.12
        mid=Vector((0,0,sy/2))
        if icon: view=(1.15,0.3)
    d=Vector((0,-1,0)) if icon and not desk else Vector((view[0],1 if back else -1,view[1])).normalized()
    co.location=mid+d*S*3
    co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
    cam.type='ORTHO'
    cam.ortho_scale=S*1.04
    for loc,e in (((-2,-3,3),2.6),((3,-2,.5),.5)):
        s=bpy.data.lights.new('s','SUN')
        s.energy=e
        s.angle=.15
        so=bpy.data.objects.new('s',s)
        sc.collection.objects.link(so)
        so.rotation_euler=(-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    if sign and TIME=='night':
        for o in sc.collection.objects:
            if o.type=='LIGHT': o.data.energy*=.02
        p=bpy.data.lights.new('p','POINT')
        p.energy=28
        p.color=(1,.58,.16) if LIGHT=='light' else (.045,.26,1)
        o=bpy.data.objects.new('p',p)
        o.location=(0,-.5-.25*max(W,H),0)
        sc.collection.objects.link(o)
    w=bpy.data.worlds.new('w')
    sc.world=w
    w.use_nodes=True
    w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.85,.95,1)
    w.node_tree.nodes['Background'].inputs[1].default_value=.03 if sign and TIME=='night' else .55
    sc.render.engine='CYCLES'
    sc.cycles.samples=12
    sc.cycles.use_denoising=False
    sc.render.film_transparent=True
    sc.render.resolution_x=sc.render.resolution_y=res
    sc.view_settings.view_transform='Standard'
    sc.render.filepath=out
    bpy.ops.render.render(write_still=True)
for name in sys.argv[4:]:
    run(name, os.path.join(D, name + '.png'), int(sys.argv[2]), sys.argv[3] == 'icon', sys.argv[3] == 'back', *([(0.8,0.35)] if sys.argv[3] == 'back' else []))
