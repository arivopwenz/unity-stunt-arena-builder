# Patung seluruh badan dari karaktermu sendiri: pose dipasang ke tulang, di-bake, lalu dipangkas ke sekitar 8.000 segitiga.
# KARAKTER=/jalur/Characters/ python patung.py [nama ...]. Baris KEPALA yang dicetak diisikan ke TitikKepala di BangunPeta.cs.
import bpy,sys,math,os
from mathutils import Vector,Matrix,Quaternion
U=os.environ.get('KARAKTER','Characters/')   # <U>/<nama>/<nama>.fbx milikmu sendiri
# arah tulang dalam ruang karakter: x = kiri karakter, depan = -y, atas = z (Blender)
def D(k,d,a): return Vector((k,-d,a)).normalized()   # k: ke luar, d: depan, a: atas
P={
 'Karakter2':dict(L=(D(.9,.25,-.35),D(.35,.75,.55)),R=(D(.9,.25,-.35),D(.35,.75,.55)),pL=(D(.38,.25,-.9),D(.12,-.1,-1)),pR=(D(.38,.25,-.9),D(.12,-.1,-1)),dada=14,kepala=-26),
 'Karakter10':dict(L=(D(1,.05,.1),D(-.15,.05,1)),R=(D(1,.05,.1),D(-.15,.05,1)),pL=(D(.3,.1,-1),D(.1,-.05,-1)),pR=(D(.3,.1,-1),D(.1,-.05,-1)),dada=-4,kepala=0),
 'Karakter3':dict(L=(D(.55,-.1,-.85),D(.3,.2,-.95)),R=(D(.2,.25,1),D(.02,.15,1)),pL=(D(.12,0,-1),D(.05,-.15,-1)),pR=(D(.2,.35,-.9),D(.1,-.35,-1)),dada=-8,kepala=-16),
 'Karakter4':dict(L=(D(.75,-.1,-.7),D(-.75,.25,-.45)),R=(D(.75,-.1,-.7),D(-.75,.25,-.45)),pL=(D(.3,0,-1),D(.1,0,-1)),pR=(D(.3,0,-1),D(.1,0,-1)),dada=-5,kepala=4),
 'Karakter5':dict(L=(D(.55,.5,-.7),D(-.55,.8,.1)),R=(D(.9,.2,.1),D(-.75,.25,.7)),pL=(D(.25,.1,-1),D(.05,-.1,-1)),pR=(D(.25,-.1,-1),D(.1,-.05,-1)),dada=-4,kepala=-3),
 'Karakter6':dict(L=(D(.35,.8,.45),D(.0,.35,1)),R=(D(.5,-.1,-.9),D(.25,.15,-1)),pL=(D(.3,.1,-1),D(.1,-.05,-1)),pR=(D(.3,-.05,-1),D(.1,0,-1)),dada=-4,kepala=-4),
 'Karakter7':dict(L=(D(.45,.85,-.1),D(.2,.9,.45)),R=(D(.55,.8,.1),D(.15,.85,.55)),pL=(D(.4,.5,-.85),D(.1,-.35,-1)),pR=(D(.4,.35,-.9),D(.1,-.3,-1)),dada=18,kepala=-22),
 'Karakter8':dict(L=(D(1,.1,.15),D(.85,.25,.55)),R=(D(1,.1,.15),D(.85,.25,.55)),pL=(D(.2,.1,-1),D(.1,-.1,-1)),pR=(D(.18,-.05,-1),D(.15,0,-1)),dada=-10,kepala=-18),
 'Karakter1':dict(L=(D(.5,.8,-.2),D(.05,1,.25)),R=(D(.9,-.25,.3),D(.7,-.2,.75)),pL=(D(.75,.75,-.35),D(.05,-.35,-1)),pR=(D(.8,.35,-.55),D(.3,-.55,-.85)),dada=22,kepala=-20),
 'Karakter9':dict(L=(D(.55,-.05,-.85),D(.15,.35,-.95)),R=(D(.35,.95,.1),D(.0,1,.12)),pL=(D(.2,.05,-1),D(.05,-.05,-1)),pR=(D(.22,-.05,-1),D(.05,0,-1)),dada=-2,kepala=2),
}
def jalan(n):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f'{U}{n}/{n}.fbx',use_anim=False)
    rig=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; ms=[o for o in bpy.data.objects if o.type=='MESH']
    rig.animation_data_clear()
    for pb in rig.pose.bones: pb.matrix_basis=Matrix()
    bpy.context.view_layer.update()
    pb=rig.pose.bones; A=rig.matrix_world
    # arah kiri/depan karakter dari tulang
    kiri=((A@pb['LeftArm'].head)-(A@pb['RightArm'].head)); kiri.z=0; kiri.normalize(); dpn=kiri.cross(Vector((0,0,1))).normalized()
    def ruang(v,s): return (kiri*(v.x*s)+dpn*(-v.y)+Vector((0,0,1))*v.z).normalized()
    def putar(nama,R):
        b=pb[nama]; M=A@b.matrix; h=M.to_translation(); M2=Matrix.Translation(h)@R.to_matrix().to_4x4()@Matrix.Translation(-h)@M
        b.matrix=A.inverted()@M2; bpy.context.view_layer.update()
    def arah(a,b,t):
        d=((A@pb[b].head)-(A@pb[a].head)).normalized(); putar(a,d.rotation_difference(t))
    q=P[n]
    for s in ('Spine','Spine1'): putar(s,Quaternion(kiri,math.radians(q['dada']/2)))
    putar('Head',Quaternion(kiri,math.radians(q['kepala'])))
    for sd,s in (('Left',1),('Right',-1)):
        k=sd[0]
        arah(sd+'Arm',sd+'ForeArm',ruang(q[k][0],s)); arah(sd+'ForeArm',sd+'Hand',ruang(q[k][1],s))
        t0=(A@pb[sd+'ToeBase'].head)-(A@pb[sd+'Foot'].head)
        arah(sd+'UpLeg',sd+'Leg',ruang(q['p'+k][0],s)); arah(sd+'Leg',sd+'Foot',ruang(q['p'+k][1],s))
        t1=(A@pb[sd+'ToeBase'].head)-(A@pb[sd+'Foot'].head); putar(sd+'Foot',t1.rotation_difference(t0))
        if n in('Karakter10','Karakter3','Karakter5','Karakter6','Karakter9','Karakter4'):
            for f in ('Index','Middle','Ring','Pinky'):
                if n=='Karakter9' and sd=='Right' and f=='Index': continue
                for j in (1,2,3):
                    nm=f'{sd}Hand{f}{j}'
                    if nm in pb and nm in rig.pose.bones:
                        ax=(A@pb[sd+'Hand'].matrix).to_3x3()
                        pass
    kp=(A@pb['Head'].head)*.35+(A@pb['Head'].tail)*.65
    for o in ms:
        o.data=o.data.copy()
        for m in list(o.modifiers):
            if m.type=='ARMATURE': m.object=rig
        tujuan=5200 if 'Accessory' not in o.name else 2600
        np=len(o.data.polygons); tri=sum(len(p.vertices)-2 for p in o.data.polygons)
        if tri>tujuan:
            d=o.modifiers.new('d','DECIMATE'); d.ratio=tujuan/tri; d.use_collapse_triangulate=True
        dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg)
        me.transform(o.matrix_world); x=bpy.data.objects.new(o.name+'_P',me); bpy.context.collection.objects.link(x)
    for o in ms: bpy.data.objects.remove(o)
    bpy.data.objects.remove(rig)
    bpy.ops.object.select_all(action='SELECT'); ob=[o for o in bpy.data.objects if o.type=='MESH']; bpy.context.view_layer.objects.active=ob[0]; bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name='Patung_'+n
    o.data.shade_smooth() if hasattr(o.data,'shade_smooth') else None
    zs=[v.co.z for v in o.data.vertices]; xs=[v.co.x for v in o.data.vertices]; ys=[v.co.y for v in o.data.vertices]
    TT=Matrix.Translation((-(min(xs)+max(xs))/2,-(min(ys)+max(ys))/2,-min(zs))); o.data.transform(TT); kp=TT@kp
    # hadap: depan karakter ke -Y blender (= +Z Unity)
    ang=math.atan2(dpn.x,-dpn.y); o.data.transform(Matrix.Rotation(-ang,4,'Z')); o.data.update(); kp=Matrix.Rotation(-ang,4,'Z')@kp; print('KEPALA',n,round(-kp.x,3),round(kp.z,3),round(-kp.y,3),round(o.dimensions.z,3))
    print(n,'tri',sum(len(p.vertices)-2 for p in o.data.polygons),'dim',[round(v,2) for v in o.dimensions],'mat',len(o.data.materials),'depan',dpn[:])
    bpy.ops.export_scene.fbx(filepath=f'keluar/Patung/Patung_{n}.fbx',use_selection=False,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
for n in sys.argv[1:]: jalan(n)
