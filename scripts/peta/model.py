# Model hiasan lima map: gedung, gunung, istana, permen, stasiun, gapura, tiang, alas platform.
# python model.py  ->  keluar/Model/<Tema>/*.fbx  (salin ke Assets/StuntPeta/<Tema>/Model)
import bpy,bmesh,math,random,sys,os
from mathutils import Vector,Matrix,noise
R=random.Random(7)
class M:
    """kumpulan potongan jadi satu objek, tiap potongan punya nama material"""
    def __init__(s,n): s.n=n; s.v=[]; s.f=[]; s.m=[]; s.uv=[]; s.mats=[]; s.halus=[]
    def tambah(s,verts,faces,mat,T=None,halus=False,uv=None):
        if mat not in s.mats: s.mats.append(mat)
        k=s.mats.index(mat); b=len(s.v)
        for p in verts: s.v.append((T@Vector(p)) if T else Vector(p))
        for i,f in enumerate(faces): s.f.append([b+j for j in f]); s.m.append(k); s.halus.append(halus); s.uv.append(uv[i] if uv else None)
    def bm(s,bm,mat,T=None,halus=False):
        bm.verts.index_update(); s.tambah([v.co.copy() for v in bm.verts],[[v.index for v in f.verts] for f in bm.faces],mat,T,halus); bm.free()
    # ---- bentuk dasar
    def kotak(s,c,u,mat,rot=0,lancip=1.0,T=None,uvs=None):
        x,y,z=u[0]/2,u[1]/2,u[2]/2; q=lancip
        V=[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x*q,-y*q,z),(x*q,-y*q,z),(x*q,y*q,z),(-x*q,y*q,z)]
        F=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
        uv=None
        if uvs: w=uvs; uv=[[(0,0)]*4,[(0,0)]*4]+[[(0,0),(a/w,0),(a/w,u[2]/w),(0,u[2]/w)] for a in (u[0],u[1],u[0],u[1])]
        s.tambah(V,F,mat,(T or Matrix())@Matrix.Translation(c)@Matrix.Rotation(rot,4,'Z'),False,uv)
    def bubut(s,prof,mat,n=16,c=(0,0,0),T=None,halus=True,tutup=True,putar=0):
        V=[];F=[]
        for r,z in prof:
            for i in range(n):
                a=2*math.pi*i/n+putar; V.append((r*math.cos(a),r*math.sin(a),z))
        for j in range(len(prof)-1):
            for i in range(n):
                k=(i+1)%n; F.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
        if tutup:
            if prof[0][0]>1e-4: F.append(tuple(reversed(range(n))))
            if prof[-1][0]>1e-4: F.append(tuple((len(prof)-1)*n+i for i in range(n)))
        s.tambah(V,F,mat,(T or Matrix())@Matrix.Translation(c),halus)
    def pipa(s,pts,r,mat,n=8,selang=None,halus=True,T=None,tutup=True):
        """tabung sepanjang titik; r angka atau fungsi(t); selang=(mat2,jumlah) belang spiral"""
        pts=[Vector(p) for p in pts]
        if selang: pts=[pts[i].lerp(pts[i+1],k/3) for i in range(len(pts)-1) for k in range(3)]+[pts[-1]]
        N=len(pts); V=[];F=[];F2=[]; up=Vector((0,0,1)); pr=None
        for i,p in enumerate(pts):
            t=(pts[min(i+1,N-1)]-pts[max(i-1,0)]).normalized()
            if pr is None: pr=t.cross(up) if abs(t.z)<.95 else t.cross(Vector((0,1,0)))
            pr=(pr-t*pr.dot(t)).normalized(); bi=t.cross(pr); rr=r(i/(N-1)) if callable(r) else r
            for k in range(n): a=2*math.pi*k/n; V.append(p+(pr*math.cos(a)+bi*math.sin(a))*rr)
        for i in range(N-1):
            for k in range(n):
                q=(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k)
                (F2 if selang and ((k/n+i*selang[1]/(N-1))%1)<.5 else F).append(q)
        if tutup: F.append(tuple(reversed(range(n)))); F.append(tuple((N-1)*n+k for k in range(n)))
        s.tambah(V,F,mat,T,halus)
        if F2: s.tambah(V,F2,selang[0],T,halus)
    def torus(s,R0,r,mat,n=32,m=8,T=None,a0=0,a1=2*math.pi,mat2=None,belang=0):
        pts=[(R0*math.cos(a0+(a1-a0)*i/n),0,R0*math.sin(a0+(a1-a0)*i/n)) for i in range(n+1)]
        V=[];F=[];F2=[]
        for i in range(n+1):
            a=a0+(a1-a0)*i/n
            for k in range(m): b=2*math.pi*k/m; q=R0+r*math.cos(b); V.append((q*math.cos(a),r*math.sin(b),q*math.sin(a)))
        for i in range(n):
            for k in range(m):
                q=(i*m+k,(i+1)*m+k,(i+1)*m+(k+1)%m,i*m+(k+1)%m); (F2 if belang and int(i*belang/n)%2 else F).append(q)
        s.tambah(V,F,mat,T,True)
        if F2: s.tambah(V,F2,mat2,T,True)
    def bola(s,c,r,mat,sub=2,kasar=0,frek=1,skala=(1,1,1),halus=True,T=None,seed=0,uv=False):
        b=bmesh.new(); bmesh.ops.create_icosphere(b,subdivisions=sub,radius=1)
        for v in b.verts:
            p=v.co.copy()
            if kasar: p*=1+kasar*noise.fractal(p*frek+Vector((seed*3.1,seed*1.7,seed)),1.0,2.0,3)
            v.co=Vector((p.x*skala[0],p.y*skala[1],p.z*skala[2]))*r
        s.bm(b,mat,(T or Matrix())@Matrix.Translation(c),halus)
    def kristal(s,c,r,t,mat,miring=(0,0),n=6,T=None):
        rot=Matrix.Rotation(miring[0],4,'X')@Matrix.Rotation(miring[1],4,'Y')
        s.bubut([(r*.75,0),(r,t*.25),(r*.82,t*.72),(0.001,t)],mat,n,(0,0,0),(T or Matrix())@Matrix.Translation(c)@rot,False,True,R.random())
    def simpan(s,folder):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        me=bpy.data.meshes.new(s.n); me.from_pydata(s.v,[],s.f); uvl=me.uv_layers.new(name='UVMap')
        for i,p in enumerate(me.polygons):
            p.material_index=s.m[i]; p.use_smooth=s.halus[i]; nn=p.normal
            for j,l in enumerate(p.loop_indices):
                if s.uv[i]: uvl.data[l].uv=s.uv[i][j]
                else:
                    q=me.vertices[me.loops[l].vertex_index].co; a=max(range(3),key=lambda k:abs(nn[k])); uvl.data[l].uv=((q.y,q.z) if a==0 else (q.x,q.z) if a==1 else (q.x,q.y))
        for m in s.mats: me.materials.append(bpy.data.materials.new(m))
        b=bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b,faces=b.faces); b.to_mesh(me); b.free(); me.update()
        o=bpy.data.objects.new(s.n,me); bpy.context.scene.collection.objects.link(o)
        os.makedirs(f'keluar/Model/{folder}',exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=f'keluar/Model/{folder}/{s.n}.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
        os.makedirs('prev',exist_ok=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f'prev/{folder}_{s.n}.blend'))
        print(folder,s.n,'tri',sum(len(f)-2 for f in s.f),'mat',s.mats,'dim',[round(x,1) for x in o.dimensions])
Tr=Matrix.Translation; Ro=Matrix.Rotation; pi=math.pi
def busur(w,h,n=24,z0=0):  # lengkung gapura dari kiri ke kanan
    return [(-w*math.cos(pi*i/n),0,z0+h*math.sin(pi*i/n)**.8) for i in range(n+1)]
def batang(a,b,n): return [Vector(a).lerp(Vector(b),i/n) for i in range(n+1)]
# ============================================================ NEON
def neon():
    for idx,(w,d,h,c) in enumerate([(26,22,150,'NeonA'),(34,26,105,'NeonB'),(20,20,210,'NeonC')]):
        m=M(f'Gedung_{"ABC"[idx]}'); z=0
        for k,(q,t) in enumerate([(1,.55),(.78,.3),(.55,.15)]):
            hh=h*t; m.kotak((0,0,z+hh/2),(w*q,d*q,hh),'Jendela',uvs=32)
            for sx in(-1,1):
                for sy in(-1,1): m.kotak((sx*w*q/2,sy*d*q/2,z+hh/2),(.9,.9,hh),c if k%2==0 else 'NeonB')
            m.kotak((0,0,z+hh),(w*q+1.6,d*q+1.6,1.2),c); z+=hh
        m.pipa([(0,0,z),(0,0,z+h*.18)],lambda t:.8*(1-t)+.1,'Logam',6); m.bola((0,0,z+h*.18),1.6,'NeonA',1)
        m.kotak((0,-d/2-.9,h*.33),(w*.7,.8,h*.2),'Layar',uvs=None); m.kotak((w/2+.9,0,h*.22),(.8,d*.6,h*.26),'Layar2')
        m.simpan('Neon')
    m=M('Menara'); m.bubut([(14,0),(9,30),(5,80),(4,130),(9,140),(13,146),(13,150),(8,156),(2,164),(.4,215)],'LogamGelap',20)
    for z,r in((40,15),(70,13),(100,12),(147,16)): m.torus(r,.8,'NeonA' if z%20 else 'NeonB',40,6,Tr((0,0,z))@Ro(pi/2,4,'X'))
    for i in range(8): a=i*pi/4; m.pipa([(13.8*math.cos(a)*(1-t*.72),13.8*math.sin(a)*(1-t*.72),t*130) for t in(0,.25,.6,1)],.5,'NeonC',5)
    m.simpan('Neon')
    m=M('Gapura')
    hexa=[(-15.5,0,0),(-18,0,11),(-11,0,21),(11,0,21),(18,0,11),(15.5,0,0)]
    for i in range(5): m.pipa([hexa[i],hexa[i+1]],1.3,'LogamGelap',6,halus=False)
    for off,c in((1.5,'NeonA'),(-1.5,'NeonB')):
        for i in range(5): m.pipa([Vector(hexa[i])+Vector((0,off,0)),Vector(hexa[i+1])+Vector((0,off,0))],.38,c,6)
    m.kotak((0,0,23.5),(15,1,4),'Layar'); 
    for p in hexa: m.bola(p,1.9,'Logam',1,halus=False)
    m.simpan('Neon')
    m=M('Tiang'); m.bubut([(.7,0),(.45,.5),(.22,1),(.2,5.2)],'LogamGelap',8); m.torus(.75,.13,'NeonA',20,6,Tr((0,0,5.6))); m.torus(.45,.1,'NeonB',16,6,Tr((0,0,5.6))@Ro(pi/2,4,'Z')); m.kotak((0,0,2.8),(.12,.5,3.4),'NeonC'); m.simpan('Neon')
    m=M('Bawah')  # di bawah panggung, ukuran dasar 1x1, tinggi 1
    m.kotak((0,0,-.10),(.96,.96,.2),'LogamGelap',lancip=1/.9)
    for z,q in((-.24,.8),(-.36,.62),(-.48,.46)): m.kotak((0,0,z),(q,q,.085),'LogamGelap'); m.kotak((0,0,z+.05),(q*1.02,q*1.02,.012),'NeonA' if z>-.3 else 'NeonB')
    m.kotak((0,0,-.76),(.2,.2,.5),'Jendela',uvs=.3)
    for sx in(-1,1):
        for sy in(-1,1): m.kotak((sx*.1,sy*.1,-.76),(.012,.012,.5),'NeonC')
    m.simpan('Neon')
    m=M('Terbang')  # kapal iklan
    m.bola((0,0,0),1,'LogamGelap',2,skala=(4,11,4)); m.kotak((4,0,0),(.5,13,5),'Layar'); m.kotak((-4,0,0),(.5,13,5),'Layar2'); m.torus(4.3,.3,'NeonA',28,6); m.torus(3.2,.3,'NeonB',28,6,Tr((0,6,0))); m.torus(3.2,.3,'NeonC',28,6,Tr((0,-6,0)))
    m.kotak((0,9.5,0),(8,2,.4),'NeonB'); m.kotak((0,9.5,2),(.4,2.4,5),'NeonA'); m.kotak((0,0,-4.2),(1.8,5,1.3),'Jendela',uvs=6); m.simpan('Neon')
    m=M('Pohon')  # palem hologram
    m.pipa([(0,0,0),(.3,0,3),(.9,0,6),(1.6,0,8.6)],lambda t:.32-.14*t,'NeonB',5)
    for i in range(7): a=i*2*pi/7; m.pipa([(1.6+q*math.cos(a),q*math.sin(a),8.6+1.5*q*.5-.19*q*q) for q in(0,1.3,2.6,3.9)],lambda t:.3*(1-t)+.05,'NeonD',4)
    m.simpan('Neon')
    m=M('Apung'); m.kristal((0,0,-1.5),1.1,3,'NeonA',n=4); m.torus(1.9,.16,'NeonB',20,5,Ro(pi/2,4,'X')); m.simpan('Neon')
# ============================================================ LAVA
def lava():
    m=M('Gunung'); n=40; prof=[(100,0),(74,18),(52,44),(34,78),(23,108),(19,120)]; V=[];F=[]
    for j,(r,z) in enumerate(prof):
        for i in range(n):
            a=2*pi*i/n; w=1+.16*noise.fractal(Vector((math.cos(a)*2.2,math.sin(a)*2.2,z*.03)),1,2,3)+.05*math.cos(9*a); V.append((r*w*math.cos(a),r*w*math.sin(a),z+(4*noise.noise(Vector((a*3,z,1))) if j else 0)))
    for j in range(len(prof)-1):
        for i in range(n): k=(i+1)%n; F.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
    m.tambah(V,F,'Batu',halus=False); m.bubut([(18.6,119),(15,112),(.01,111)],'Lava',24,tutup=False)
    for a0 in(.4,2.3,4.0,5.3):
        P=[];
        for j,(r,z) in enumerate(reversed(prof)): a=a0+.12*math.sin(j*1.7+a0); w=1+.16*noise.fractal(Vector((math.cos(a)*2.2,math.sin(a)*2.2,z*.03)),1,2,3)+.05*math.cos(9*a); P.append((r*w*math.cos(a),r*w*math.sin(a),z+.5))
        m.pipa(P,lambda t:2.2+4*t,'Lava',6)
    for i in range(6): m.bola((R.uniform(-9,9),R.uniform(-9,9),132+i*9),8+i*3.4,'Asap',2,.28,1.4,seed=i)
    m.simpan('Lava')
    for nm,sd in(('Runcing_A',1),('Runcing_B',5)):
        m=M(nm); q=random.Random(sd)
        for i in range(8):
            a=i*2*pi/8+q.random(); r=0 if i==0 else q.uniform(6,15); t=(60 if i==0 else q.uniform(16,38)); b=(9 if i==0 else q.uniform(3.5,6.5)); mr=Ro(q.uniform(-.1,.1)-.014*r*math.sin(a),4,'X')@Ro(.014*r*math.cos(a),4,'Y')
            m.bubut([(b*1.25,0),(b,t*.2),(b*.66,t*.5),(b*.36,t*.8),(.01,t)],'Batu',6,T=Tr((r*math.cos(a),r*math.sin(a),0))@mr,halus=False,putar=q.random()*3)
            if i%2==0: m.bubut([(b*1.28,t*.05),(b*1.3,t*.08)],'Lava',6,T=Tr((r*math.cos(a),r*math.sin(a),0))@mr,halus=False,tutup=False)
        m.simpan('Lava')
    m=M('Tengkorak') # tengkorak naga raksasa
    m.bola((0,2,9),9,'Tulang',3,.06,2,(1,1.15,.9)); m.bola((0,-10,5.5),6,'Tulang',2,.05,2,(.95,1.6,.75)); m.bola((0,-9,.2),5,'Tulang',2,.05,2,(.95,1.6,.4))
    for sx in(-1,1):
        m.bola((sx*4.6,-5.4,11),2.5,'Lava',2); m.torus(3,.9,'Tulang',16,6,Tr((sx*4.6,-5,11))@Ro(sx*.45,4,'Z')); m.bola((sx*2,-18.8,8),.9,'Lava',1)
        m.pipa([(sx*6,6,15),(sx*12,10,22),(sx*17,9,31),(sx*16,4,40)],lambda t:2.2*(1-t)+.1,'Tanduk',7); m.pipa([(sx*8,7,10),(sx*15,12,12),(sx*21,12,18)],lambda t:1.6*(1-t)+.1,'Tanduk',7)
        for k in range(7): m.bubut([(.7,0),(.01,-3.2)],'Tulang',5,(sx*(4.6-k*.25),-5-k*2,3.6)); m.bubut([(.55,0),(.01,2.4)],'Tulang',5,(sx*(4.2-k*.2),-5.8-k*2,1.4))
    m.simpan('Lava')
    m=M('Gapura')  # dua baris tulang iga naga
    for y in(-3,0,3):
        for sx in(-1,1): m.pipa([(sx*16,y,-1),(sx*19,y,7),(sx*17,y,15),(sx*10,y,21),(sx*2.5,y,23.4)],lambda t:1.5*(1-t)+.45,'Tulang',7)
    m.pipa([(0,-6,23),(0,0,24),(0,6,23)],1.5,'Tulang',7)
    for y in(-4.5,-1.5,1.5,4.5): m.bubut([(1,0),(.01,4)],'Tanduk',5,(0,y,24.6))
    for sx in(-1,1): m.bola((sx*16.5,0,0),4.6,'Batu',2,.25,1.5,(1,1.3,.8),False,seed=sx); m.bola((sx*16.5,0,3.4),1.8,'Lava',2)
    m.simpan('Lava')
    m=M('Tiang'); m.bubut([(.7,0),(.5,.4),(.34,1.2),(.4,3),(.95,3.5),(1.05,4.1),(.8,4.1)],'Batu',7,halus=False)
    for a,t,r in((0,2.4,.62),(2,1.7,.42),(4,1.5,.4)): m.bubut([(r*.6,0),(r,t*.25),(r*.6,t*.6),(.01,t)],'Api',6,(.25*math.cos(a)*(r<.5),.25*math.sin(a)*(r<.5),3.9))
    m.simpan('Lava')
    m=M('Bawah'); n=28; V=[];F=[]; prof=[(.56,0),(.55,-.1),(.47,-.25),(.36,-.45),(.24,-.68),(.1,-.9),(.02,-1)]
    for j,(r,z) in enumerate(prof):
        for i in range(n):
            a=2*pi*i/n; kot=min(1/max(abs(math.cos(a)),1e-3),1/max(abs(math.sin(a)),1e-3)) if j<2 else 1+.15*math.cos(4*(a-pi/4)); rr=(r*kot*.89 if j<2 else r*kot)*(1+(.18 if j>1 else 0)*noise.fractal(Vector((math.cos(a)*2,math.sin(a)*2,z*4)),1,2,3)); V.append((rr*math.cos(a),rr*math.sin(a),z))
    for j in range(len(prof)-1):
        for i in range(n): k=(i+1)%n; F.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
    m.tambah(V,F,'Batu',halus=False); m.bubut([(.53,-.11),(.535,-.125)],'Lava',28,tutup=False); m.simpan('Lava')
    m=M('Terbang'); m.bola((0,0,0),7,'Batu',2,.3,1.3,halus=False); m.bola((0,0,0),6.35,'Lava',2)
    for i in range(12): a=i*pi/6; m.bola((12*math.cos(a),12*math.sin(a),R.uniform(-1.5,1.5)),R.uniform(.7,1.7),'Batu',1,.3,2,halus=False,seed=i)
    m.simpan('Lava')
    m=M('Pohon'); m.pipa([(0,0,0),(.2,0,2.4),(-.2,.3,4.8),(.3,.2,7)],lambda t:.5-.36*t,'Arang',6,halus=False)
    for a,z,l in((0,3,2.6),(1.5,3.9,2.3),(3,2.7,2.9),(4.3,4.6,2.1),(5.4,5.2,1.9)): m.pipa([(0,0,z),(l*.5*math.cos(a),l*.5*math.sin(a),z+.7),(l*math.cos(a),l*math.sin(a),z+2.3)],lambda t:.2*(1-t)+.03,'Arang',4,halus=False); m.bola((l*math.cos(a),l*math.sin(a),z+2.4),.28,'Api',1)
    m.simpan('Lava')
    m=M('Apung'); m.bola((0,0,0),1.5,'Batu',1,.3,2,halus=False); m.bola((0,0,0),1.34,'Lava',1); m.simpan('Lava')
# ============================================================ ES
def es():
    for nm,sd in(('Gunung_A',2),('Gunung_B',9)):
        m=M(nm); q=random.Random(sd)
        for i,(x,y,r,t) in enumerate([(0,0,34,84),(26,8,22,46),(-25,12,24,54),(6,-24,20,38),(-12,-20,16,30)]):
            n=9; pr=[(r*1.1,-6),(r,t*.1),(r*.74,t*.38),(r*.5,t*.66),(r*.2,t*.9),(.01,t)]; V=[];F=[]; U=[]
            for j,(a0,z) in enumerate(pr):
                for k in range(n): a=2*pi*k/n+j*.16+sd; w=1+.3*noise.noise(Vector((a*2,j*1.3,i+sd))); V.append((x+a0*w*math.cos(a),y+a0*w*math.sin(a),z+(t*.05*noise.noise(Vector((k,j,sd))) if 0<j<5 else 0)))
            for j in range(5):
                for k in range(n): l=(k+1)%n; f=(j*n+k,j*n+l,(j+1)*n+l,(j+1)*n+k); (U if j>=3 or (j==2 and k%3==0) else F).append(f)
            m.tambah(V,F,'Es'); m.tambah(V,U,'Salju')
        m.simpan('Es')
    m=M('Kristal'); q=random.Random(4)
    for i in range(11): a=i*2*pi/10+q.random()*.4; r=0 if i==0 else q.uniform(5,11); t=46 if i==0 else q.uniform(12,30); m.kristal((r*math.cos(a),r*math.sin(a),-1),5.2 if i==0 else q.uniform(1.8,3.4),t,'Kristal' if i%3 else 'KristalB',(-.05*r*math.sin(a),.05*r*math.cos(a)))
    m.bola((0,0,0),14,'Salju',2,.12,1.5,(1,1,.22)); m.simpan('Es')
    m=M('Istana')
    def menara(x,y,r,t,at): m.bubut([(r*1.15,0),(r,3),(r*.92,t*.94),(r*1.3,t*.97),(r*1.3,t+2)],'Es',10,(x,y,0),halus=False); m.bubut([(r*1.45,t+2),(r*.8,t+at*.45),(.01,t+at)],'KristalB',10,(x,y,0),halus=False); m.bubut([(r*1.33,t+1.6),(r*1.5,t+2.3),(r*1.2,t+2.9)],'Salju',10,(x,y,0)); [m.kotak((x+r*1.0*math.cos(a),y+r*1.0*math.sin(a),t*.6),(1.1,1.1,4),'CahayaEs',a) for a in(0,1.57,3.14,4.71)]
    menara(0,0,11,62,34)
    for x,y in((-24,-18),(24,-18),(-24,18),(24,18)): menara(x,y,6.5,38,22)
    for x,y,t in((-12,-8,50),(12,-8,50),(0,14,54)): menara(x,y,3.6,t,15)
    for c,u in(((0,-18,10),(42,4,20)),((0,18,10),(42,4,20)),((-24,0,10),(4,30,20)),((24,0,10),(4,30,20))): m.kotak(c,u,'Es'); m.kotak((c[0],c[1],20.6),(u[0],u[1]+1,1.4),'Salju')
    m.kotak((0,-20.3,6),(8,1,12),'CahayaEs'); m.simpan('Es')
    m=M('Gapura'); P=[(-16*math.cos(pi*i/22)*1.05,0,23*math.sin(pi*i/22)**.75) for i in range(23)]; m.pipa(P,lambda t:2+1.2*abs(2*t-1),'Es',7,halus=False); m.pipa([(p[0]*1.02,0,p[2]+1.5) for p in P[4:19]],lambda t:.4+1.5*math.sin(pi*t),'Salju',7)
    for i in range(3,20):
        p=P[i]; t=R.uniform(1.4,4.2); m.bubut([(.6,0),(.01,-t)],'Kristal',5,(p[0]*.95,R.uniform(-.6,.6),p[2]-1.2),halus=False)
    for sx in(-1,1): [m.kristal((sx*17+R.uniform(-3,3),R.uniform(-3,3),-1),R.uniform(.9,1.7),R.uniform(5,11),'KristalB' if k%2 else 'Kristal',(R.uniform(-.3,.3),sx*R.uniform(0,.35))) for k in range(6)]; m.bola((sx*17,0,0),5,'Salju',2,.1,2,(1,1,.35))
    m.simpan('Es')
    m=M('Tiang'); m.bubut([(.75,0),(.4,.5),(.34,3.4),(.7,3.8)],'Es',6,halus=False); m.kristal((0,0,3.7),.55,2,'CahayaEs'); m.bola((0,0,.1),1.1,'Salju',1,.1,2,(1,1,.4)); m.torus(.75,.12,'Salju',14,5,Tr((0,0,3.8))@Ro(pi/2,4,'X')); m.simpan('Es')
    m=M('Bawah'); q=random.Random(3); m.kotak((0,0,-.05),(1.05,1.05,.1),'Salju',lancip=1/1.05); m.kotak((0,0,-.14),(.98,.98,.1),'Es',lancip=1/.93)
    for i in range(34): x,y=q.uniform(-.44,.44),q.uniform(-.44,.44); t=.85*(1-1.15*max(abs(x),abs(y)))*q.uniform(.6,1)+.08; r=.05+.09*t; m.bubut([(r,-.16),(r*.72,-.16-t*.4),(.002,-.16-t)],'Es' if i%3 else 'KristalB',6,(x,y,0),halus=False,putar=q.random())
    m.simpan('Es')
    m=M('Terbang') # kepingan salju raksasa
    for i in range(6):
        a=i*pi/3; T=Ro(a,4,'Y'); m.pipa([(0,0,0),(0,0,11)],.55,'Kristal',6,T=T,halus=False)
        for z,l in((4,3.4),(7,2.8),(9.4,1.5)):
            for sx in(-1,1): m.pipa([(0,0,z),(sx*l*.8,0,z+l*.75)],.38,'Kristal',5,T=T,halus=False)
        m.bola((0,0,11.2),.9,'CahayaEs',1,T=T)
    m.bola((0,0,0),1.8,'CahayaEs',1); m.simpan('Es')
    m=M('Pohon'); m.bubut([(.34,0),(.28,1.6)],'Kayu',6)
    for z,r,t in((1.3,2.5,3),(3.1,2,2.8),(4.9,1.45,2.6),(6.6,.95,2.3)): m.bubut([(r,z),(.05,z+t)],'Cemara',9,halus=False); m.bubut([(r*.78,z+t*.26),(r*.4,z+t*.66),(.02,z+t*1.04)],'Salju',9,halus=False)
    m.simpan('Es')
    m=M('Apung'); m.kristal((0,0,-1.9),1,3.8,'KristalB'); m.simpan('Es')
# ============================================================ PERMEN
def permen():
    def spiral(m,R0,T,a='PermenA',b='Putih',lk=5,tb=2.4):
        n=72; mr=9; V=[];Fa=[];Fb=[]
        for sd in(0,1):
            for j in range(mr+1):
                r=R0*j/mr; y=(1 if sd else -1)*tb*(1-(j/mr)**4)**.5*1.0
                for i in range(n): an=2*pi*i/n; V.append((r*math.cos(an),y,r*math.sin(an)))
        for sd in(0,1):
            for j in range(mr):
                for i in range(n): k=(i+1)%n; o=sd*(mr+1)*n; f=(o+j*n+i,o+j*n+k,o+(j+1)*n+k,o+(j+1)*n+i); (Fa if ((i/n*lk+j/mr*1.6)%1)<.5 else Fb).append(f)
        m.tambah(V,Fa,a,T,True); m.tambah(V,Fb,b,T,True)
    for nm,w in(('Lolipop_A','PermenA'),('Lolipop_B','PermenB'),('Lolipop_C','PermenC')):
        m=M(nm); m.pipa([(0,0,-2),(0,0,62)],1.5,'Putih',10); spiral(m,22,Tr((0,0,78)),w); m.torus(22,1.2,w,48,6,Tr((0,0,78)))
        for sx in(-1,1): m.bubut([(.3,0),(5,7),(.2,4)],'PermenD',8,T=Tr((0,-1.6,54))@Ro(sx*pi/2,4,'Y')); 
        m.bola((0,-1.8,54),2,'PermenD',1); m.simpan('Permen')
    m=M('Tongkat'); P=[(0,0,z) for z in range(0,61,4)]+[(12-12*math.cos(a),0,60+12*math.sin(a)) for a in [pi*i/10 for i in range(1,11)]]+[(24,0,54)]; m.pipa(P,3.4,'Putih',12,('PermenA',9)); m.simpan('Permen')
    m=M('Donat'); m.torus(10,4.6,'Kue',40,12,Ro(pi/2,4,'X')); V=[];F=[]; n=48;mm=7
    for i in range(n+1):
        a=2*pi*i/n
        for k in range(mm): b=-.25+ (pi+.5)*k/(mm-1); rr=4.95+(.0); tp=(.35*math.sin(a*7)+.2*math.sin(a*11)) if k in(0,mm-1) else 0; b+= (-tp if k==0 else tp if k==mm-1 else 0); q=10+rr*math.cos(b); V.append((q*math.cos(a),q*math.sin(a),rr*math.sin(b)))
    for i in range(n):
        for k in range(mm-1): F.append((i*mm+k,(i+1)*mm+k,(i+1)*mm+k+1,i*mm+k+1))
    m.tambah(V,F,'Krim',halus=True)
    for i in range(46): a=R.random()*2*pi; b=R.uniform(.5,2.6); q=10+5.05*math.cos(b); m.kotak((0,0,0),(.45,1.7,.45),('PermenA','PermenB','PermenC','PermenD','Putih')[i%5],T=Tr((q*math.cos(a),q*math.sin(a),5.05*math.sin(b)))@Ro(R.random()*3,4,'Z'))
    m.simpan('Permen')
    m=M('EsKrim'); m.bubut([(.3,-40),(13,2),(14.5,3),(14.5,5)],'Wafel',18); 
    for c,r,w in(((0,0,11),15,'Krim'),((-4,0,29),12.5,'PermenC'),((3,2,43),10,'KrimB')): m.bola(c,r,w,3,.07,2.2); m.torus(r*.86,r*.16,w,24,6,Tr((c[0],c[1],c[2]-r*.5))@Ro(pi/2,4,'X'))
    m.bola((3,2,54.5),3,'PermenA',2); m.pipa([(3,2,57),(4,2,60),(6.5,2,62)],.35,'Kue',5); m.pipa([(8,-3,40),(17,-7,62)],1.5,'Wafel',8); m.simpan('Permen')
    m=M('Kue')
    z=0
    for r,t,w in((34,18,'KueA'),(25,16,'Krim'),(16,14,'KueB')):
        m.bubut([(r,z),(r,z+t),(r*.985,z+t+1),(0.01,z+t+1)],w,36); V=[];F=[];n=72
        for i in range(n): a=2*pi*i/n; dr=3+3.4*abs(math.sin(a*6))+1.2*math.sin(a*5); V+= [((r+.9)*math.cos(a),(r+.9)*math.sin(a),z+t-dr),((r+1.1)*math.cos(a),(r+1.1)*math.sin(a),z+t+.4),((r-2)*math.cos(a),(r-2)*math.sin(a),z+t+1.8)]
        for i in range(n): k=(i+1)%n; F+=[(i*3,k*3,k*3+1,i*3+1),(i*3+1,k*3+1,k*3+2,i*3+2)]
        m.tambah(V,F,'Putih',halus=True)
        for i in range(14): a=2*pi*i/14; m.bola(((r-3)*math.cos(a),(r-3)*math.sin(a),z+t+3),1.9,('PermenA','PermenB','PermenC','PermenD')[i%4],1)
        z+=t+1
    for i in range(5): a=2*pi*i/5; m.pipa([(8*math.cos(a),8*math.sin(a),z),(8*math.cos(a),8*math.sin(a),z+11)],.9,'Putih',8,('PermenB',4)); m.bubut([(.5,0),(1.1,1.2),(.01,3.6)],'Api',6,(8*math.cos(a),8*math.sin(a),z+11.5))
    m.simpan('Permen')
    m=M('Gapura'); P=[(-16,0,z) for z in(0,3,6,9)]+[(-16*math.cos(pi*i/20),0,9+14*math.sin(pi*i/20)) for i in range(1,20)]+[(16,0,z) for z in(9,6,3,0)]; m.pipa(P,1.9,'Putih',12,('PermenA',12)); P2=[(p[0]*.86,2.4,p[2]*.92) for p in P]; m.pipa(P2,1.1,'Putih',10,('PermenB',14))
    spiral(m,5,Tr((0,-1.5,25)),'PermenC',tb=1.3)
    for sx in(-1,1): m.bola((sx*16,0,1),4,'PermenD',2,skala=(1,1,.9)); m.bola((sx*20.5,1,.6),2.6,'PermenB',2); m.bola((sx*12.9,-2.4,.3),1.9,'PermenC',2)
    m.simpan('Permen')
    m=M('Tiang'); P=[(0,0,z*.5) for z in range(0,8)]+[(.9-.9*math.cos(a),0,3.5+.9*math.sin(a)) for a in [pi*i/7 for i in range(1,8)]]; m.pipa(P,.34,'Putih',8,('PermenA',6)); m.bola((0,0,.15),.9,'PermenC',1,skala=(1,1,.6)); m.simpan('Permen')
    m=M('Bawah')
    for z0,z1,q,w in((0,-.16,1.04,'Krim'),(-.16,-.34,.95,'KueA'),(-.34,-.4,.97,'Putih'),(-.4,-.58,.8,'KueB'),(-.58,-.63,.82,'PermenB'),(-.63,-.8,.56,'KueA'),(-.8,-.84,.58,'Putih'),(-.84,-1,.3,'KueB')): m.kotak((0,0,(z0+z1)/2),(q,q,z0-z1),w)
    for i in range(40):
        t=(i%10+.5)/10-.5; sd=i//10; x,y=((t,-.52),(.52,t),(t,.52),(-.52,t))[sd]; l=R.uniform(.05,.17); m.bubut([(.036,-.1),(.038,-.16-l),(.02,-.19-l),(.001,-.2-l)],'Krim',6,(x,y,0))
    m.simpan('Permen')
    m=M('Terbang'); m.bola((0,0,0),6,'PermenB',2,skala=(1,1,.8)); 
    for sx in(-1,1): m.bubut([(.6,0),(4.4,6),(3.6,6.6),(.2,3)],'PermenB',9,T=Tr((sx*5.2,0,0))@Ro(sx*pi/2,4,'Y'),halus=False)
    for z in(-2.4,0,2.4): m.torus(5.9*(1-(z/5.6)**2)**.5+.05,.42,'Putih',30,5,Tr((0,0,z))@Ro(pi/2,4,'X'))
    m.simpan('Permen')
    m=M('Pohon'); m.pipa([(0,0,0),(0,0,4.6)],.3,'Putih',7,('PermenB',5))
    for c,r in(((0,0,6.3),2.1),((1.5,.3,5.4),1.4),((-1.4,-.5,5.5),1.5),((.2,-1.2,7.3),1.3),((-.3,1.3,5.6),1.4)): m.bola(c,r,'Kapas',2,.12,2)
    m.simpan('Permen')
    m=M('Apung'); m.bola((0,0,0),1.5,'PermenA',2); m.torus(1.52,.2,'Putih',20,5); m.simpan('Permen')
# ============================================================ GALAKSI
def galaksi():
    for nm,w,c in(('Planet_A','PlanetA',1),('Planet_B','PlanetB',0),('Planet_C','PlanetC',1)):
        m=M(nm); m.bola((0,0,0),40,w,4)
        if c:
            T=Ro(.42,4,'X')@Ro(.2,4,'Y')
            for a,b,w2 in((50,60,'CincinA'),(62,70,'CincinB'),(72,75,'CincinA')):
                n=72; V=[];F=[]
                for i in range(n): an=2*pi*i/n; V+=[(a*math.cos(an),a*math.sin(an),.25),(b*math.cos(an),b*math.sin(an),.25),(b*math.cos(an),b*math.sin(an),-.25),(a*math.cos(an),a*math.sin(an),-.25)]
                for i in range(n): k=(i+1)%n; F+=[(i*4,k*4,k*4+1,i*4+1),(i*4+2,k*4+2,k*4+3,i*4+3)]
                m.tambah(V,F,w2,T)
        m.simpan('Galaksi')
    m=M('Asteroid'); m.bola((0,0,0),9,'Batu',3,.42,1.1,(1.3,1,.85),False); [m.kristal((R.uniform(-5,5),R.uniform(-4,4),5.5),1.1,R.uniform(4,8),'KristalG',(R.uniform(-.5,.5),R.uniform(-.5,.5))) for k in range(6)]; m.simpan('Galaksi')
    m=M('Stasiun'); m.torus(46,4.6,'Lambung',56,10,Ro(pi/2,4,'X')); m.torus(46,1,'NeonA',56,5,Tr((0,0,4.8))@Ro(pi/2,4,'X')); m.torus(46,1,'NeonA',56,5,Tr((0,0,-4.8))@Ro(pi/2,4,'X')); m.bubut([(2,-26),(8,-20),(11,-8),(11,8),(7,18),(3,24),(.6,42)],'Lambung',20); m.torus(11.4,.7,'NeonB',30,5,Ro(pi/2,4,'X'))
    for i in range(6): a=i*pi/3; m.pipa([(9*math.cos(a),9*math.sin(a),0),(44*math.cos(a),44*math.sin(a),0)],1.7,'LogamGelap',8); m.kotak((0,0,0),(13,7,11),'Lambung',T=Ro(a+pi/6,4,'Z')@Tr((46,0,0))); m.kotak((0,0,0),(7.4,7.3,3),'Jendela',T=Ro(a+pi/6,4,'Z')@Tr((46,0,2)),uvs=6)
    for s0 in(-1,1): m.kotak((s0*25,0,-22),(34,11,.6),'PanelSurya'); 
    m.simpan('Galaksi')
    m=M('Roket'); m.bubut([(5,0),(7,6),(8.4,20),(8,38),(5.6,54),(2.4,64),(.1,70)],'Lambung',20); m.bubut([(8.46,20),(8.5,24)],'NeonB',20,tutup=False); m.bubut([(5.7,53.5),(2.45,64),(.1,70.3)],'PermenR',20); m.bubut([(3.4,-4),(4.6,0)],'LogamGelap',14); m.bubut([(.1,-24),(2.6,-10),(3.2,-4)],'Semburan',12)
    for i in range(4): m.tambah([(7,-.5,2),(7,-.5,20),(17,-.5,-6),(15,-.5,-9),(7,.5,2),(7,.5,20),(17,.5,-6),(15,.5,-9)],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],'PermenR',Ro(i*pi/2+.6,4,'Z'))
    m.bola((0,-7.7,32),2.6,'Jendela',2); m.torus(2.8,.55,'LogamGelap',20,6,Tr((0,-8,32))); m.simpan('Galaksi')
    m=M('Gapura'); m.torus(19,1.9,'Lambung',40,8,Tr((0,0,7))); m.torus(17.2,.5,'NeonA',40,6,Tr((0,0,7))); m.torus(20.8,.45,'NeonB',40,6,Tr((0,0,7)))
    for i in range(10): a=2*pi*i/10+pi/10; m.kotak((0,0,0),(5,5,4),'LogamGelap',T=Tr((0,0,7))@Ro(-a,4,'Y')@Tr((19.6,0,0))); m.kotak((0,0,0),(1.2,5.4,1.6),'NeonB',T=Tr((0,0,7))@Ro(-a,4,'Y')@Tr((21.8,0,0)))
    m.simpan('Galaksi')
    m=M('Tiang'); m.bubut([(.8,0),(.6,.3),(.3,.6),(.26,3.6),(.5,4),(.5,4.3)],'Lambung',8); m.bola((0,0,5.1),.55,'NeonA',2); m.torus(.9,.08,'NeonB',20,5,Tr((0,0,5.1))@Ro(1.1,4,'X')); m.simpan('Galaksi')
    m=M('Bawah'); m.kotak((0,0,-.08),(1.02,1.02,.16),'Lambung',lancip=1/1.02); m.kotak((0,0,-.17),(.96,.96,.03),'NeonA'); m.kotak((0,0,-.28),(.86,.86,.2),'LogamGelap',lancip=1/.8); m.kotak((0,0,-.44),(.6,.6,.14),'Lambung',lancip=1/.78)
    for x in(-.28,.28):
        for y in(-.28,.28): m.bubut([(.1,-.36),(.085,-.5),(.15,-.66)],'LogamGelap',14,(x,y,0),tutup=False); m.bubut([(.13,-.62),(.1,-.75),(.002,-1)],'Semburan',12,(x,y,0))
    m.simpan('Galaksi')
    m=M('Terbang'); m.bubut([(.1,-2.4),(5,-1.8),(11,0),(5.4,1.8),(3.6,2.2)],'Lambung',28); m.bola((0,0,2),3.7,'KacaUfo',2,skala=(1,1,.85)); m.torus(8.4,.35,'NeonA',36,5,Tr((0,0,1.1))@Ro(pi/2,4,'X'))
    for i in range(10): a=i*pi/5; m.bola((9.6*math.cos(a),9.6*math.sin(a),-.5),.55,'NeonB',1)
    m.bubut([(1.6,-2.3),(5.5,-16)],'Sinar',16,tutup=False); m.simpan('Galaksi')
    m=M('Pohon'); m.pipa([(0,0,0),(.3,0,2),(0,.3,4.4)],lambda t:.34-.16*t,'Alien',6); m.bola((0,.3,5.4),1.7,'KristalG',2,.1,2,(1,1,.72))
    for a,z in((0,2),(2.1,2.9),(4.2,1.6)): m.pipa([(0,0,z),(1.2*math.cos(a),1.2*math.sin(a),z+.5),(1.7*math.cos(a),1.7*math.sin(a),z+1.5)],.14,'Alien',5); m.bola((1.7*math.cos(a),1.7*math.sin(a),z+1.9),.6,'NeonB',1)
    m.simpan('Galaksi')
    m=M('Apung'); m.kotak((0,0,0),(1.6,1.6,2.2),'Lambung'); m.kotak((3,0,0),(3.6,1.8,.12),'PanelSurya'); m.kotak((-3,0,0),(3.6,1.8,.12),'PanelSurya'); m.bubut([(.2,1.1),(1.2,1.9)],'LogamGelap',12,tutup=False); m.bola((0,0,2.1),.25,'NeonA',1); m.simpan('Galaksi')
for f in (neon,lava,es,permen,galaksi):
    if len(sys.argv)<2 or f.__name__ in sys.argv[1:]: f()
