"""Buat NPC ringan dari karakter lengkap: poligon dipangkas, semua material dipanggang ke satu tekstur, jari digabung.
python3 npc_ringan.py karakter.blend Nama_NPC 5200 3300   (target poligon badan, aksesori). Hasil di ./out"""
import bpy,sys,os,math
import warnings;warnings.filterwarnings('ignore')
k,N,nb,na=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]);S=1024;os.makedirs("out",exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=k)
ar=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];ms=[o for o in bpy.data.objects if o.type=='MESH']
ar.data.pose_position='REST'
sel=lambda *o:(bpy.ops.object.select_all(action='DESELECT'),[x.select_set(True) for x in o],setattr(bpy.context.view_layer.objects,'active',o[-1]))
lows=[]
for o in ms:
    c=o.copy();c.data=o.data.copy();bpy.context.scene.collection.objects.link(c);sel(c)
    t=na if 'Accessory' in o.name else nb;tri=sum(len(p.vertices)-2 for p in c.data.polygons)
    [c.modifiers.remove(m) for m in list(c.modifiers)]
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=.0006);bpy.ops.object.mode_set(mode='OBJECT')
    tri=sum(len(p.vertices)-2 for p in c.data.polygons)
    if tri>t:
        d=c.modifiers.new('d','DECIMATE');d.ratio=t/tri;d.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier='d')
    lows.append(c)
sel(*lows);bpy.ops.object.join();lo=bpy.context.view_layer.objects.active;lo.name=lo.data.name=N
while lo.data.uv_layers:lo.data.uv_layers.remove(lo.data.uv_layers[0])
lo.data.uv_layers.new(name='UVMap')
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.004);bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.shade_smooth()
for m in bpy.data.materials:
    for n in (m.node_tree.nodes if m.node_tree else []):
        if n.type=='BSDF_PRINCIPLED':
            i=n.inputs['Metallic']
            for l in list(i.links):m.node_tree.links.remove(l)
            i.default_value=0
lo.data.materials.clear();M=bpy.data.materials.new(N);M.use_nodes=True;lo.data.materials.append(M)
for p in lo.data.polygons:p.material_index=0
nt=M.node_tree;im={}
def img(n,nc):
    i=bpy.data.images.new(n,S,S,alpha=False);i.colorspace_settings.name='Non-Color' if nc else 'sRGB';x=nt.nodes.new('ShaderNodeTexImage');x.image=i;return i,x
B,xb=img(N+'_Base',0);R,xr=img(N+'_Normal',1)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.samples=4
hi=ms;[setattr(o,'hide_render',False) for o in hi]
sel(*hi,lo);bk=sc.render.bake;bk.use_selected_to_active=True;bk.cage_extrusion=.03;bk.max_ray_distance=.09;bk.margin=6
nt.nodes.active=xb;bk.use_pass_direct=False;bk.use_pass_indirect=False;bk.use_pass_color=True;bpy.ops.object.bake(type='DIFFUSE')
nt.nodes.active=xr;bpy.ops.object.bake(type='NORMAL')
for i,n in((B,'_Base.jpg'),(R,'_Normal.jpg')):i.file_format='JPEG';i.filepath_raw=f'out/{N}{n}';sc.render.image_settings.quality=92;i.save()
# jari digabung ke telapak
V={g.name:g for g in lo.vertex_groups}
fing=[b.name for b in ar.data.bones if 'Hand' in b.name and b.name not in('LeftHand','RightHand')]
for f in fing:
    if f in V:
        h=('Left' if f.startswith('Left') else 'Right')+'Hand';gi=V[f].index
        for v in lo.data.vertices:
            for g in v.groups:
                if g.group==gi and g.weight>0:lo.vertex_groups[h].add([v.index],g.weight,'ADD')
for f in fing:
    if f in lo.vertex_groups:lo.vertex_groups.remove(lo.vertex_groups[f])
sel(ar);bpy.ops.object.mode_set(mode='EDIT')
for f in fing:ar.data.edit_bones.remove(ar.data.edit_bones[f])
bpy.ops.object.mode_set(mode='OBJECT')
[bpy.data.objects.remove(o) for o in ms]
sel(lo);bpy.ops.object.vertex_group_limit_total(limit=4) if len(lo.vertex_groups) else 0
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
lo.parent=ar;m=lo.modifiers.new('Armature','ARMATURE');m.object=ar
# LOD jauh: pose Idle frame 0, sedikit poligon
ar.data.pose_position='POSE';ar.animation_data.action=bpy.data.actions['Idle'];sc.frame_set(0)
for a in list(bpy.data.actions):
    if a.name not in('Idle','Walk','Wave'):bpy.data.actions.remove(a)
for a in bpy.data.actions:
    for la in a.layers:
        for st in la.strips:
            for cb in st.channelbags:
                for fc in list(cb.fcurves):
                    if any('"'+f+'"' in fc.data_path for f in fing):cb.fcurves.remove(fc)
bpy.context.view_layer.update()
far=lo.copy();far.data=lo.data.copy();sc.collection.objects.link(far);sel(far);bpy.ops.object.modifier_apply(modifier='Armature');far.parent=None
d=far.modifiers.new('d','DECIMATE');d.ratio=1700/len(far.data.polygons);bpy.ops.object.modifier_apply(modifier='d');far.name=far.data.name=N+'_Jauh'
kw=dict(use_selection=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,mesh_smooth_type='OFF',path_mode='STRIP')
sel(far);bpy.ops.export_scene.fbx(filepath=f'out/{N}_Jauh.fbx',object_types={'MESH'},bake_space_transform=True,bake_anim=False,**kw)
bpy.data.objects.remove(far);sc.render.fps=30
sel(lo,ar);bpy.ops.export_scene.fbx(filepath=f'out/{N}.fbx',object_types={'ARMATURE','MESH'},primary_bone_axis='Y',secondary_bone_axis='X',use_mesh_modifiers=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.0,**kw)
print('NPC',N,len(lo.data.polygons),len(lo.data.vertices),len(ar.data.bones))
# preview
nt.links.new(xb.outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color']);nm=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(xr.outputs[0],nm.inputs['Color']);nt.links.new(nm.outputs[0],nt.nodes['Principled BSDF'].inputs['Normal'])
from mathutils import Vector
sc.world=sc.world or bpy.data.worlds.new('w');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.7,.8,1,1)
l=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));l.data.energy=3;l.rotation_euler=(.8,.2,-.5);sc.collection.objects.link(l)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(c);c.location=(1.6,-5.2,1.7);c.rotation_euler=(Vector((0,0,1.25))-c.location).to_track_quat('-Z','Y').to_euler();c.data.lens=50;sc.camera=c
sc.cycles.samples=16;sc.render.resolution_x=sc.render.resolution_y=560;sc.render.filepath=os.path.abspath(f'out/{N}_preview.png');bpy.ops.render.render(write_still=True)
