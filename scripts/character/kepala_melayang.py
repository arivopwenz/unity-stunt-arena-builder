"""Ambil kepala dari karakter milikmu sendiri menjadi mesh tertutup untuk kepala raksasa yang melayang.
Pakai: python3 kepala_melayang.py karakter.blend Head Kepala_Karakter1 [tinggi_potong_leher_m]
Butuh: armature humanoid, mesh berbobot ke tulang kepala. Hasil: out/<nama>.fbx"""
import bpy,bmesh,sys,os
from mathutils import Vector,Matrix

def tutup_lubang(me,batas=.5):
    """Kipas dari tepi terbuka ke satu titik di bawahnya, supaya leher tidak bolong saat dilihat dari bawah."""
    b=bmesh.new();b.from_mesh(me);bmesh.ops.remove_doubles(b,verts=b.verts,dist=1e-5)   # tepi UV harus menyatu dulu
    xs=[v.co.x for v in b.verts];zs=[v.co.z for v in b.verts];lebar=max(xs)-min(xs);z0,z1=min(zs),max(zs)
    tepi=[e for e in b.edges if e.is_boundary];uv=b.loops.layers.uv.active;tetangga={};sudah=set();n=0
    for e in tepi:
        for v in e.verts:tetangga.setdefault(v,[]).append(e)
    for e in tepi:
        if e in sudah:continue
        antre=[e];sudah.add(e);g=[]
        while antre:
            q=antre.pop();g.append(q)
            for v in q.verts:
                for w in tetangga[v]:
                    if w not in sudah:sudah.add(w);antre.append(w)
        P=[v.co for q in g for v in q.verts];z=sum(p.z for p in P)/len(P)
        if max(p.x for p in P)-min(p.x for p in P)<.3*lebar or z>z0+(z1-z0)*batas:continue   # hanya lubang leher, bukan mata/mulut
        c=b.verts.new((sum(p.x for p in P)/len(P),sum(p.y for p in P)/len(P),z-.05*lebar));n+=1
        for q in g:
            l=q.link_loops[0];l2=l.link_loop_next;m=l.face.material_index
            uvs=(l2[uv].uv.copy(),l[uv].uv.copy()) if uv else None
            try:f=b.faces.new((l2.vert,l.vert,c))
            except ValueError:continue
            f.material_index=m;f.smooth=True
            if uv:
                for lp,u in zip(f.loops,(*uvs,(uvs[0]+uvs[1])/2)):lp[uv].uv=u
    b.to_mesh(me);b.free();return n

if __name__=='__main__':
    berkas,tulang,nama=sys.argv[1:4];potong=float(sys.argv[4]) if len(sys.argv)>4 else None
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(berkas));L=[]
    for o in [o for o in bpy.data.objects if o.type=='MESH']:
        g=[x.name for x in o.vertex_groups]
        ikut=[bool(v.groups) and g[max(v.groups,key=lambda q:q.weight).group] in(tulang,'Neck') for v in o.data.vertices]
        if not any(ikut):continue
        me=o.data.copy();c=bpy.data.objects.new(nama,me);bpy.context.scene.collection.objects.link(c)
        b=bmesh.new();b.from_mesh(me);b.verts.ensure_lookup_table()
        bmesh.ops.delete(b,geom=[v for v in b.verts if not ikut[v.index]],context='VERTS')
        if potong is not None:bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=(0,0,potong),plane_no=(0,0,1),clear_inner=True)
        b.to_mesh(me);b.free();L.append(c)
    bpy.ops.object.select_all(action='DESELECT')
    for o in L:o.select_set(True)
    bpy.context.view_layer.objects.active=L[0]
    if len(L)>1:bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active;o.vertex_groups.clear();print('lubang ditutup:',tutup_lubang(o.data))
    P=[v.co for v in o.data.vertices];lo=[min(p[a] for p in P) for a in range(3)];hi=[max(p[a] for p in P) for a in range(3)]
    o.data.transform(Matrix.Translation(Vector((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2]))));os.makedirs('out',exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=f'out/{nama}.fbx',use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,path_mode='STRIP')
