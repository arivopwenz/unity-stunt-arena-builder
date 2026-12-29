import bpy,sys,math,os,numpy as np
from mathutils import Matrix,Euler,Vector
import kit,world,layout as L
def lin(c):return [x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in c]
def img(n,data=False):
    p=os.path.abspath(f'tex/{n}.png');p=p if os.path.exists(p) else p[:-3]+'jpg'
    i=bpy.data.images.load(p,check_existing=True)
    if data:i.colorspace_settings.name='Non-Color'
    return i
def mat(n,d):
    m=bpy.data.materials.new(n);m.use_nodes=True;t=m.node_tree;b=t.nodes['Principled BSDF'];k=t.links.new;c=(*lin(d['color']),1)
    b.inputs['Metallic'].default_value=d['metallic'];b.inputs['Roughness'].default_value=1-d['smoothness'];b.inputs['Base Color'].default_value=c
    if d['tex']:
        i=t.nodes.new('ShaderNodeTexImage');i.image=img(d['tex']);x=t.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1;x.inputs[7].default_value=c;k(i.outputs[0],x.inputs[6]);k(x.outputs[2],b.inputs['Base Color'])
        if d['mode']!='opaque':
            if d['mode']=='cutout':
                g=t.nodes.new('ShaderNodeMath');g.operation='GREATER_THAN';g.inputs[1].default_value=.5;k(i.outputs[1],g.inputs[0]);k(g.outputs[0],b.inputs['Alpha'])
            else:k(i.outputs[1],b.inputs['Alpha'])
        if d['emission']:k(x.outputs[2],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=d['emission']
    elif d['emission']:b.inputs['Emission Color'].default_value=c;b.inputs['Emission Strength'].default_value=d['emission']
    if d['nrm']:
        i=t.nodes.new('ShaderNodeTexImage');i.image=img(d['nrm'],True);q=t.nodes.new('ShaderNodeNormalMap');k(i.outputs[0],q.inputs[1]);k(q.outputs[0],b.inputs['Normal'])
    return m
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def assign(o,mp,MATS):
    for i,s in enumerate(o.data['slots']):o.material_slots[i].link='OBJECT';o.material_slots[i].material=MATS[L.res(s,mp)]
def build_all(with_world=True):
    reset();sc=bpy.context.scene;MATS={k:mat(k,v) for k,v in L.MAT.items()};ME={k:kit.build(k) for k in kit.MODS}
    def add(me,mp,mx):
        o=bpy.data.objects.new(me.name,me);sc.collection.objects.link(o);o.matrix_world=mx;assign(o,mp,MATS);return o
    for i in L.INST:add(ME[i['mod']],i['map'],Matrix.Translation(i['pos'])@Euler(i['rot'],'XYZ').to_matrix().to_4x4()@Matrix.Scale(i['scale'],4))
    W=[]
    if with_world:
        W=world.terrain()+world.town();f,p=world.forest();W+=f
        for me in W:add(me,{},Matrix())
        for x,y,z,s,r in p:add(ME['Palm'],{},Matrix.Translation((x,y,z))@Matrix.Rotation(r,4,'Z')@Matrix.Scale(s,4))
    return sc,MATS,ME,W
def water(sc):
    me=bpy.data.meshes.new('Water');a=9000;me.from_pydata([(-a,-a,0),(a,-a,0),(a,a,0),(-a,a,0)],[],[(0,1,2,3)]);o=bpy.data.objects.new('Water',me);sc.collection.objects.link(o)
    m=bpy.data.materials.new('Water');m.use_nodes=True;t=m.node_tree;b=t.nodes['Principled BSDF'];k=t.links.new;N=t.nodes.new
    g=N('ShaderNodeNewGeometry');s=N('ShaderNodeVectorMath');s.operation='SUBTRACT';s.inputs[1].default_value=(world.X0,world.Y0,0);q=N('ShaderNodeVectorMath');q.operation='SCALE';q.inputs[3].default_value=1/world.S;k(g.outputs[0],s.inputs[0]);k(s.outputs[0],q.inputs[0])
    i=N('ShaderNodeTexImage');i.image=img('T_WaterMask',True);i.extension='CLIP';k(q.outputs[0],i.inputs[0]);r=N('ShaderNodeSeparateColor');k(i.outputs[0],r.inputs[0])
    x=N('ShaderNodeMix');x.data_type='RGBA';x.inputs[6].default_value=(.006,.15,.30,1);x.inputs[7].default_value=(.05,.60,.56,1);k(r.outputs[0],x.inputs[0])
    y=N('ShaderNodeMix');y.data_type='RGBA';y.inputs[7].default_value=(.85,.95,.95,1);k(x.outputs[2],y.inputs[6]);k(r.outputs[1],y.inputs[0]);k(y.outputs[2],b.inputs['Base Color'])
    b.inputs['Roughness'].default_value=.12;b.inputs['IOR'].default_value=1.33
    prev=None
    for sc_,st in((1/90,.35),(1/23,.30)):
        q2=N('ShaderNodeVectorMath');q2.operation='SCALE';q2.inputs[3].default_value=sc_;k(g.outputs[0],q2.inputs[0]);j=N('ShaderNodeTexImage');j.image=img('T_Water_N',True);k(q2.outputs[0],j.inputs[0]);n=N('ShaderNodeNormalMap');n.inputs[0].default_value=st;k(j.outputs[0],n.inputs[1])
        if prev:
            v=N('ShaderNodeVectorMath');k(prev.outputs[0],v.inputs[0]);k(n.outputs[0],v.inputs[1]);z=N('ShaderNodeVectorMath');z.operation='NORMALIZE';k(v.outputs[0],z.inputs[0]);k(z.outputs[0],b.inputs['Normal'])
        prev=n
    me.materials.append(m)
SUN=Vector((.52,.50,-.69)).normalized()
def light(sc):
    l=bpy.data.lights.new('Sun','SUN');l.energy=4.9;l.angle=.012;l.color=(1,.95,.86);o=bpy.data.objects.new('Sun',l);sc.collection.objects.link(o);o.rotation_euler=SUN.to_track_quat('-Z','Y').to_euler()
    w=bpy.data.worlds.new('W');sc.world=w;w.use_nodes=True;t=w.node_tree;e=t.nodes.new('ShaderNodeTexEnvironment');e.image=img('T_Sky');b=t.nodes['Background'];b.inputs[1].default_value=.95;t.links.new(e.outputs[0],b.inputs[0])
def setup(sc,w=1280,h=720,spp=40):
    sc.render.engine='CYCLES';c=sc.cycles;c.samples=spp;c.use_denoising=True;c.max_bounces=6;c.diffuse_bounces=2;c.glossy_bounces=2;c.transparent_max_bounces=16;c.use_adaptive_sampling=True;c.adaptive_threshold=.03
    sc.render.resolution_x=w;sc.render.resolution_y=h;sc.view_settings.view_transform='Standard';sc.view_settings.look='None';sc.view_settings.exposure=-.12;sc.render.use_persistent_data=True;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=93
    vl=sc.view_layers[0];vl.use_pass_mist=True;sc.world.mist_settings.start=300;sc.world.mist_settings.depth=5000
def cam(sc,p,t,f=24):
    d=bpy.data.cameras.new('C');d.lens=f;d.clip_end=20000;d.clip_start=.2;o=bpy.data.objects.new('C',d);sc.collection.objects.link(o);o.location=p;o.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler();sc.camera=o
