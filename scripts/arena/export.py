import scene as S,kit,world,layout as L,bpy,json,shutil,glob,os
from mathutils import Matrix,Euler,Vector
R='U/Assets/StuntArena/';bpy.ops.wm.read_factory_settings(use_empty=True)
M=Matrix(((-1,0,0),(0,0,1),(0,-1,0)));f3=lambda v:[round(float(x),5) for x in v]
def exp(me):
    for i,s in enumerate(me['slots']):me.materials[i]=bpy.data.materials.get(s) or bpy.data.materials.new(s)
    o=bpy.data.objects.new(me.name,me);bpy.context.scene.collection.objects.link(o)
    for q in bpy.context.selected_objects:q.select_set(False)
    o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=R+f'Models/{me.name}.fbx',use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='OFF',use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    c=[v.co for v in me.vertices];lo=[min(v[a] for v in c) for a in range(3)];hi=[max(v[a] for v in c) for a in range(3)]
    ce=M@Vector([(a+b)/2 for a,b in zip(lo,hi)]);sz=[hi[0]-lo[0],hi[2]-lo[2],hi[1]-lo[1]];bpy.data.objects.remove(o)
    return dict(name=me.name,center=f3(ce),size=f3(sz),slots=me['slots'],defaults=[L.res(s,{}) for s in me['slots']])
mods=[exp(kit.build(k)) for k in kit.MODS]
W=world.terrain()+world.town();F,palms=world.forest();W+=F;mods+=[exp(m) for m in W]
sl={m['name']:m['slots'] for m in mods};NOCOL={'Balloon','Palm','Decal_Round','Decal_Slot','Decal_Line','Boost'}
def inst(mod,pos,rot,sc,mp,anim,grp):
    mt=M@rot@M.transposed();q=mt.to_quaternion();a=anim or {}
    ax=M@Vector({'x':(1,0,0),'y':(0,1,0),'z':(0,0,1)}[a.get('axis','z')])
    nc=mod in NOCOL or mod.startswith(('Decal','Forest'))
    return dict(mod=mod,group=grp,pos=f3(M@Vector(pos)),rot=[round(x,6) for x in(q.x,q.y,q.z,q.w)],scale=round(sc,4),mats=[L.res(s,mp) for s in sl[mod]],anim=a.get('type',''),axis=f3(ax),speed=float(-a.get('speed',0) if a.get('type')=='spin' else 0),angle=float(a.get('angle',0)),period=float(a.get('period',1)),phase=float(a.get('phase',0)),collider=not nc)
I=[]
for i in L.INST:
    r=list(i['rot'])
    if (i['anim'] or {}).get('type')=='swing':r[1]=0
    I.append(inst(i['mod'],i['pos'],Euler(r,'XYZ').to_matrix(),i['scale'],i['map'],i['anim'],i['group']))
for m in W:I.append(inst(m.name,(0,0,0),Matrix.Identity(3),1,{},None,'World'))
for x,y,z,s,r in palms:I.append(inst('Palm',(x,y,z),Matrix.Rotation(r,3,'Z'),s,{},None,'World_Palms'))
w=lambda p:f3((p[0],p[2],p[1]))
CAM=[((-30,-95,178),(5,40,145)),((-26,-20,163),(0,60,148)),((22,70,164),(0,110,150)),((26,128,164),(0,190,130)),((-24,215,132),(0,300,94)),((14,330,106),(0,400,96)),((-34,420,118),(14,470,108)),((44,500,122),(10,470,112)),((44,560,104),(15,625,84)),((30,680,112),(-45,712,84)),((-150,690,108),(-104,600,88)),((-150,560,104),(-105,525,90)),((-165,470,96),(-80,420,62)),((-140,330,52),(-105,240,16)),((-128,200,24),(-104,120,10)),((-150,90,26),(-105,20,8)),((-150,25,24),(-105,-45,6)),((-60,-110,30),(-105,-40,8)),((-330,-60,170),(-30,330,70)),((-420,-190,300),(10,360,60))]
D=dict(materials=[dict(name=k,tex=v['tex'] or '',nrm=v['nrm'] or '',color=v['color']+[1.],metallic=float(v['metallic']),smoothness=float(v['smoothness']),mode=v['mode'],emission=float(v['emission']),doubleSided=v['doubleSided']) for k,v in L.MAT.items()],modules=mods,instances=I,
 markers=[dict(name=m['name'],pos=w(m['pos']),yaw=round(-m['rz']*57.29578,3)) for m in L.MARK],cam=[dict(pos=w(a),look=w(b)) for a,b in CAM],terrainOrigin=[world.X0,world.Y0,world.S])
json.dump(D,open(R+'Data/arena_layout.json','w'),separators=(',',':'))
for p in glob.glob('tex/*'):
    if 'Foam' not in p:shutil.copy(p,R+'Textures/')
print(len(mods),len(I),len(L.MAT))
# ---- verify an exported file: apply the importer's X flip and compare with the expected bounds
from io_scene_fbx import parse_fbx
for n in('Kicker','SharkGate'):
    root,_=parse_fbx.parse(R+f'Models/{n}.fbx');g={e.id:e for e in root.elems}
    unit=[p.props for e in g[b'GlobalSettings'].elems for p in e.elems if p.props[0]==b'UnitScaleFactor'][0][4]
    for e in g[b'Objects'].elems:
        if e.id==b'Geometry':
            v=[x for x in e.elems if x.id==b'Vertices'][0].props[0];P=[(-v[i]*unit/100,v[i+1]*unit/100,v[i+2]*unit/100) for i in range(0,len(v),3)]
            lo=[min(p[a] for p in P) for a in range(3)];hi=[max(p[a] for p in P) for a in range(3)];print(n,unit,'got',f3([(a+b)/2 for a,b in zip(lo,hi)]),f3([b-a for a,b in zip(lo,hi)]))
        if e.id==b'Model':print([(p.props[0],p.props[4:]) for x in e.elems if x.id==b'Properties70' for p in x.elems if b'Lcl' in p.props[0]])
    print(' exp',[(m['center'],m['size']) for m in mods if m['name']==n])
