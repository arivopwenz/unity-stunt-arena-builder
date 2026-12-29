import numpy as np, math
from math import pi,sin,cos
import bpy,bmesh
from mathutils import Matrix,Vector
MODS={}
class MB:
    def __init__(s): s.V=[];s.F=[];s.U=[];s.M=[];s.S=[];s.slots=[]
    def slot(s,m):
        if m not in s.slots:s.slots.append(m)
        return s.slots.index(m)
    def add(s,V,F,U,m,smooth=False,X=None):
        """U: list per face of per-corner uv. m: slot name or list"""
        o=len(s.V)
        if X is not None:V=[tuple(X@Vector(v)) for v in V]
        flip=X is not None and X.determinant()<0
        s.V+= [tuple(v) for v in V]
        for i,f in enumerate(F):
            u=list(U[i]);f=list(f)
            if flip:f=f[::-1];u=u[::-1]
            s.F.append([o+k for k in f]);s.U.append(u);s.M.append(s.slot(m if isinstance(m,str) else m[i]));s.S.append(smooth)
    def box(s,c,sz,m,b=.08,t=4,X=None,seg=1):
        bm=bmesh.new();bmesh.ops.create_cube(bm,size=1)
        for v in bm.verts:v.co=Vector((v.co.x*sz[0],v.co.y*sz[1],v.co.z*sz[2]))
        b=min(b,min(sz)*.3)
        if b>0:bmesh.ops.bevel(bm,geom=bm.edges[:],offset=b,segments=seg,affect='EDGES',profile=.5)
        T=Matrix.Translation(c);T=X@T if X is not None else T
        V=[tuple(v.co) for v in bm.verts];F=[];U=[]
        for f in bm.faces:
            F.append([v.index for v in f.verts]);U.append(cube_uv([v.co for v in f.verts],f.normal,t))
        bm.verts.index_update();bm.free();s.add(V,F,U,m,False,T)
    def cyl(s,p0,p1,r,m,r1=None,n=16,caps=True,t=4,capm=None,smooth=True):
        p0=Vector(p0);p1=Vector(p1);r1=r if r1 is None else r1
        d=p1-p0;L=d.length;q=d.to_track_quat('Z','Y').to_matrix().to_4x4();X=Matrix.Translation(p0)@q
        V=[];F=[];U=[];c=2*pi*max(r,r1);ur=max(1,round(c/t))
        for i in range(n):
            a=2*pi*i/n;V+=[(r*cos(a),r*sin(a),0),(r1*cos(a),r1*sin(a),L)]
        for i in range(n):
            j=(i+1)%n;F.append((2*i,2*j,2*j+1,2*i+1));U.append([(i/n*ur,0),((i+1)/n*ur,0),((i+1)/n*ur,L/t),(i/n*ur,L/t)])
        s.add(V,F,U,m,smooth,X)
        if caps:
            for k,R in((0,r),(1,r1)):
                if R<1e-4:continue
                W=[(R*cos(2*pi*i/n),R*sin(2*pi*i/n),L*k) for i in range(n)];f=list(range(n))
                if k==0:f=f[::-1]
                s.add(W,[f],[[(W[i][0]/t+.5,W[i][1]/t+.5) for i in f]],capm or m,False,X)
    def ball(s,c,r,m,nu=24,nv=14,sc=(1,1,1),X=None):
        V=[];F=[];U=[]
        for j in range(nv+1):
            th=pi*j/nv
            for i in range(nu+1):
                a=2*pi*i/nu;V.append((c[0]+r*sc[0]*sin(th)*cos(a),c[1]+r*sc[1]*sin(th)*sin(a),c[2]+r*sc[2]*cos(th)))
        for j in range(nv):
            for i in range(nu):
                a=j*(nu+1)+i;q=[a,a+nu+1,a+nu+2,a+1];uv=[(i/nu,1-j/nv),(i/nu,1-(j+1)/nv),((i+1)/nu,1-(j+1)/nv),((i+1)/nu,1-j/nv)]
                if j==0:q.pop(3);uv.pop(3)
                elif j==nv-1:q.pop(1);uv.pop(1)
                F.append(q);U.append(uv)
        s.add(V,F,U,m,True,X)
    def sweep(s,P,R,N,prof,vt=4,closed=False,smooth=False):
        """prof: list of (x0,z0,x1,z1,slot,u0,u1) segments, path arrays P,R(right),N(up)"""
        P=[Vector(p) for p in P];R=[Vector(r) for r in R];N=[Vector(n) for n in N]
        L=[0]
        for a,b in zip(P,P[1:]):L.append(L[-1]+(b-a).length)
        k=max(1,round(L[-1]/vt))/L[-1]
        for x0,z0,x1,z1,m,u0,u1 in prof:
            V=[];F=[];U=[]
            for p,r,n in zip(P,R,N):V+=[p+r*x0+n*z0,p+r*x1+n*z1]
            for i in range(len(P)-1):
                F.append((2*i,2*i+1,2*i+3,2*i+2));U.append([(u0,L[i]*k),(u1,L[i]*k),(u1,L[i+1]*k),(u0,L[i+1]*k)])
            s.add(V,F,U,m,smooth)
    def torus(s,c,R,r,m,axis='Y',n=40,k=12,a0=0,a1=2*pi,mats=None):
        X=Matrix.Translation(c)
        if axis=='Y':X=X@Matrix.Rotation(pi/2,4,'X')
        if axis=='X':X=X@Matrix.Rotation(pi/2,4,'Y')
        V=[];F=[];U=[];M=[]
        for i in range(n+1):
            a=a0+(a1-a0)*i/n
            for j in range(k):
                b=2*pi*j/k;V.append(((R+r*cos(b))*cos(a),(R+r*cos(b))*sin(a),r*sin(b)))
        for i in range(n):
            for j in range(k):
                q=(j+1)%k;F.append((i*k+j,(i+1)*k+j,(i+1)*k+q,i*k+q));U.append([(i/n*8,j/k),((i+1)/n*8,j/k),((i+1)/n*8,(j+1)/k),(i/n*8,(j+1)/k)])
                M.append(mats[int(i/n*len(mats)*2)%len(mats)] if mats else m)
        s.add(V,F,U,M,True,X)
    def quad(s,c,w,l,m,rot=0,uv=(0,0,1,1),X=None):
        T=Matrix.Translation(c)@Matrix.Rotation(rot,4,'Z');T=X@T if X is not None else T
        a,b,c_,d=uv
        s.add([(-w/2,-l/2,0),(w/2,-l/2,0),(w/2,l/2,0),(-w/2,l/2,0)],[(0,1,2,3)],[[(a,b),(c_,b),(c_,d),(a,d)]],m,False,T)
    def mesh(s,name):
        me=bpy.data.meshes.new(name);me.from_pydata(s.V,[],s.F);uv=me.uv_layers.new(name='UVMap')
        uv.data.foreach_set('uv',np.array([c for f in s.U for c in f],dtype=np.float32).ravel())
        me.polygons.foreach_set('material_index',s.M);me.polygons.foreach_set('use_smooth',s.S)
        for q in s.slots:
            me.materials.append(bpy.data.materials.get('SLOT_'+q) or bpy.data.materials.new('SLOT_'+q))
        me.validate();me.update();me['slots']=s.slots;return me
def cube_uv(co,n,t):
    a=max(range(3),key=lambda i:abs(n[i]))
    if a==2:return [(c.x/t,c.y/t) for c in co]
    if a==0:return [(c.y/t,c.z/t) for c in co]
    return [(c.x/t,c.z/t) for c in co]
def mod(f):MODS[f.__name__]=f;return f
def build(name):
    m=MB();MODS[name](m);return m.mesh(name)
def RX(a):return Matrix.Rotation(a,4,'X')
def RY(a):return Matrix.Rotation(a,4,'Y')
def RZ(a):return Matrix.Rotation(a,4,'Z')
def TR(*a):return Matrix.Translation(a)
def beam_truss(m,p0,p1,s=1.2,r=.09,slot='Steel'):
    p0=Vector(p0);p1=Vector(p1);d=(p1-p0);L=d.length;q=d.to_track_quat('Z','Y').to_matrix()
    c=[q@Vector((a*s/2,b*s/2,0)) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))];n=max(1,round(L/s/1.2));e=d/n
    for k in c:m.cyl(p0+k,p1+k,r,slot,n=6)
    for i in range(n):
        for k in range(4):m.cyl(p0+c[k]+e*i,p0+c[(k+1)%4]+e*(i+1),r*.6,slot,n=5,caps=False)
# ---------------- platforms
def platform(m,w,l):
    m.box((0,0,-.9),(w,l,1.8),'Main',.15,8)
    b=.9
    for sx in(-1,1):
        m.box((sx*(w/2-b/2),0,.18),(b,l,.5),'Accent',.12,4)
        m.box((sx*(w/2+.12),0,-.9),(.25,l-2,.45),'Glow',.05,4)
    for sy in(-1,1):m.box((0,sy*(l/2+.12),-.9),(w-2,.25,.45),'Glow',.05,4)
    for x in np.linspace(-w/2+3,w/2-3,max(2,int(w/12)+1)):m.box((x,0,-2.5),(.8,l-3,1.4),'Steel',.06,4)
    for y in np.linspace(-l/2+3,l/2-3,max(2,int(l/12)+1)):m.box((0,y,-3.4),(w-3,.6,.8),'Steel',.06,4)
    for sx in(-1,1):
        for sy in(-1,1):
            m.box((sx*(w/2-.9),sy*(l/2-.9),.55),(1.8,1.8,1.3),'Hazard',.12,3)
            m.cyl((sx*(w/2-4),sy*(l/2-4),-3),(sx*(w/2-4),sy*(l/2-4),-6.5),1.6,'Steel',1.1,20)
            m.cyl((sx*(w/2-4),sy*(l/2-4),-6.5),(sx*(w/2-4),sy*(l/2-4),-6.8),.95,'Glow',.8,20)
@mod
def Platform_80x70(m):platform(m,80,70)
@mod
def Platform_60x50(m):platform(m,60,50)
@mod
def Platform_30x30(m):platform(m,30,30)
@mod
def Plank_12x9(m):
    m.box((0,0,-.6),(12,9,1.2),'Main',.25,8,seg=2);m.box((0,0,-1.4),(9,6,.6),'Steel',.1)
    m.cyl((0,0,-1.6),(0,0,-2.8),1.3,'Steel',.8,16);m.cyl((0,0,-2.8),(0,0,-3),.7,'Glow',.6,16)
    for s in(-1,1):m.box((s*5.8,0,.12),(.4,9,.3),'Accent',.08)
# ---------------- tracks
def frames(P,up=None):
    P=[Vector(p) for p in P];T=[]
    for i in range(len(P)):T.append((P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized())
    R=[];N=[]
    for i,t in enumerate(T):
        u=Vector(up[i]) if up is not None else Vector((0,0,1));r=t.cross(u).normalized();R.append(r);N.append(r.cross(t).normalized())
    return R,N
def track(m,P,w,up=None,surf='Main',ut=8,vt=8,curb='Curb',curbw=1.4,th=1.0,ribs=6,norm=False,rail=False,bot=None):
    R,N=frames(P,up);h=w/2
    u=(0,1) if norm else (-h/ut,h/ut)
    m.sweep(P,R,N,[(-h,0,h,0,surf,*u)],vt)
    if bot!='none':m.sweep(P,R,N,[(h,-th,-h,-th,bot or surf,*u)],vt)
    c=curbw;H=.38
    for q in(-1,1):
        a,b=q*h,q*(h+c)
        if q>0:pr=[(a,0,a,H,curb,0,.1),(a,H,b,H,curb,.1,.9),(b,H,b,-th,curb,0,.3),(b,-th,a,-th,'Steel',0,.3)]
        else:pr=[(a,H,a,0,curb,0,.1),(b,H,a,H,curb,.1,.9),(b,-th,b,H,curb,0,.3),(a,-th,b,-th,'Steel',0,.3)]
        m.sweep(P,R,N,pr,4)
    # end caps
    for i,fl in((0,1),(-1,0)):
        p,r,n=Vector(P[i]),R[i],N[i];e=h+c
        V=[p-r*e,p+r*e,p+r*e-n*th,p-r*e-n*th]
        for q0,q1 in((-e,-h),(h,e)):
            m.add([p+r*q0+n*H,p+r*q1+n*H,p+r*q1,p+r*q0],[(0,3,2,1) if fl else (0,1,2,3)],[[(0,0),(1,0),(1,.2),(0,.2)]],'Steel')
        m.add(V,[(0,3,2,1) if fl else (0,1,2,3)],[[(0,0),(1,0),(1,.2),(0,.2)]],'Steel')
    L=0;nx=ribs/2
    for i in range(1,len(P)):
        L+=(Vector(P[i])-Vector(P[i-1])).length
        if L>=nx:
            nx+=ribs;p,r,n=Vector(P[i]),R[i],N[i];t=n.cross(r)
            X=Matrix((r,t,n)).transposed().to_4x4();X.translation=p-n*(th+.35)
            m.box((0,0,0),(w+2*c+.6,.7,.7),'Steel',.06,4,X)
            if rail:
                for q in(-1,1):m.box((q*(h+c+.1),0,th+1.0),(.25,.25,2.6),'Steel',.03,4,X)
    if rail:
        for q in(-1,1):
            for z in(1.0,1.9):m.sweep(P,R,N,[(q*(h+c+.1)+a*.12,z+b*.12,q*(h+c+.1)+a2*.12,z+b2*.12,'Glow' if z>1.5 else 'Steel',0,.1) for a,b,a2,b2 in((-1,1,1,1),(1,1,1,-1),(1,-1,-1,-1),(-1,-1,-1,1))],4)
def line(l,n):return [(0,l*i/n,0) for i in range(n+1)]
@mod
def Track_Beam_80(m):track(m,line(80,20),8,rail=False)
@mod
def Track_Runway_100(m):
    track(m,line(100,25),22,rail=True)
def slope(L,H,n=40):
    P=[]
    for i in range(n+1):
        t=i/n;s=t*t*(3-2*t);P.append((0,L*t,-H*s))
    return P
@mod
def MegaRamp_Perf(m):   # 120 long, drops 55
    P=slope(120,55);track(m,P,30,surf='Perf',ut=4,vt=4,rail=True,bot='none',ribs=7.5,th=.5)
    R,N=frames(P)
    for x in(-10,0,10):m.sweep(P,R,N,[(x-.35,.06,x+.35,.06,'Accent',0,.2)],4)
    m.sweep(P,R,N,[(x+a,-1.6,x+b,-1.6,'Steel',0,.3) for x in(-12,0,12) for a,b in((.5,-.5),)]+[(x+q*.5,-.5 if q>0 else -1.6,x+q*.5,-1.6 if q>0 else -.5,'Steel',0,.3) for x in(-12,0,12) for q in(-1,1)],4)
@mod
def WaterSlide(m):      # 190 long, drops 32
    P=slope(190,32,50);track(m,P,18,surf='Main',rail=False,norm=False)
    R,N=frames(P);m.sweep(P,R,N,[(a,.05,b,.05,'Glow',0,.2) for a,b in((-6,-5.4),(5.4,6))],4)
@mod
def Loop_R22(m):
    P=[(0,-28+28*i/6,0) for i in range(6)];up=[(0,0,1)]*6;n=72;rr=22;sh=15
    for i in range(n+1):
        t=2*pi*i/n;P.append((sh*(i/n),rr*sin(t),rr*(1-cos(t))));up.append((0,-sin(t),cos(t)))
    for i in range(1,7):P.append((sh,28*i/6,0));up.append((0,0,1))
    track(m,P,10,up,'Rainbow',norm=True,vt=6,ribs=5,curbw=.9)
    for x in(-7.6,sh+7.6):
        for y in(-24.5,24.5):beam_truss(m,(x,y*.98,-4),(x,y*.98,24),1.6)
        beam_truss(m,(x,-24.5,24),(x,24.5,24),1.6)
@mod
def Curve_R60_180(m):   # turns left 180
    n=60;P=[];up=[]
    for i in range(n+1):
        a=pi*i/n;P.append((-60+60*cos(a),60*sin(a),0));b=.20*sin(a);up.append((-sin(b)*cos(a),-sin(b)*sin(a),cos(b)))
    track(m,P,20,up,'Main',rail=True)
@mod
def Spiral_R30(m):      # 2 turns left, drops 42
    n=140;P=[];up=[]
    for i in range(n+1):
        a=4*pi*i/n;s=min(1,min(i,n-i)/14);P.append((-30+30*cos(a),30*sin(a),-42*i/n));b=.22*s;up.append((-sin(b)*cos(a),-sin(b)*sin(a),cos(b)))
    track(m,P,12,up,'Rainbow',norm=True,vt=6,ribs=6,rail=True)
    beam_truss(m,(-30,0,-60),(-30,0,16),5,.28);m.ball((-30,0,18.5),3.4,'Glow')
    for k in range(9):
        a=4*pi*(k+.5)/9;z=-42*(k+.5)/9-1.6;m.cyl((-30+2.4*cos(a),2.4*sin(a),z-3),(-30+24*cos(a),24*sin(a),z),.45,'Steel',n=8)
@mod
def Tube_100(m):
    L=100;r=10;n=28;V=[];F=[];U=[];k=25
    for j in range(k+1):
        for i in range(n+1):
            a=2*pi*i/n;V.append((r*sin(a),L*j/k,r-r*cos(a)-1.2))
    for j in range(k):
        for i in range(n):
            a=j*(n+1)+i;F.append((a,a+1,a+n+2,a+n+1));U.append([(i/n*16,j*1.),((i+1)/n*16,j*1.),((i+1)/n*16,j+1.),(i/n*16,j+1.)])
    m.add(V,F,U,'Perf',True)
    for i in range(9):m.torus((0,L*i/8,r-1.2),r+.35,.55 if i%8 else 1.1,'Accent' if i%2==0 else 'Main',n=40,k=10)
    for a in range(8):
        t=2*pi*(a+.5)/8;m.cyl((sin(t)*(r+.3),0,r-1.2-cos(t)*(r+.3)),(sin(t)*(r+.3),L,r-1.2-cos(t)*(r+.3)),.22,'Glow' if a%2 else 'Steel',n=8)
    m.box((0,L/2,-.55),(9,L,.7),'Main',.05,8);
    for s in(-1,1):m.box((s*4.8,L/2,-.15),(.5,L,.35),'Curb',.05,4)
@mod
def RingGate_R15(m):
    m.torus((0,0,9),15,1.5,'Main',n=56,k=14);m.torus((0,0,9),13.3,.35,'Glow',n=56,k=8);m.torus((0,0,9),16.8,.35,'Accent',n=56,k=8)
    for a in range(16):
        t=2*pi*a/16;p=(cos(t)*15,0,9+sin(t)*15);m.box((0,0,0),(1.2,3.5,1.2),'Accent',.15,4,TR(*p)@RY(-t))
# ---------------- obstacles
@mod
def Sweeper_Base(m):
    m.cyl((0,0,0),(0,0,.7),2.2,'Hazard',1.9,32);m.cyl((0,0,.7),(0,0,3.4),.8,'Steel',.7,24);m.ball((0,0,3.5),.9,'Glow')
@mod
def Sweeper_Arm(m):
    m.cyl((-9,0,0),(9,0,0),.35,'Steel',n=12);m.cyl((0,0,-.6),(0,0,.6),1.1,'Accent',n=24)
    for s in(-1,1):
        m.cyl((s*2.2,0,0),(s*9.5,0,0),.75,'Hazard',n=20,t=3);m.ball((s*9.6,0,0),1.05,'Accent')
@mod
def SpikeLog(m):
    m.cyl((-10,0,0),(10,0,0),1.7,'Wood',n=28,t=4)
    for x in(-10,-5,0,5,10):m.cyl((x-.3,0,0),(x+.3,0,0),1.85,'Steel',n=28)
    for i in range(13):
        for k in range(6):
            a=2*pi*(k+.5*(i%2))/6;x=-9+1.5*i
            if min(abs(x-q) for q in(-10,-5,0,5,10))<.45:continue
            m.cyl((x,1.6*cos(a),1.6*sin(a)),(x,3*cos(a),3*sin(a)),.36,'Accent',0,10)
@mod
def SpikeLog_Stand(m):
    for s in(-1,1):
        for q in(-1,1):m.cyl((s*11.2,q*2.6,-3.6),(s*11.2,0,0),.32,'Steel',n=10)
        m.cyl((s*10.6,0,0),(s*11.8,0,0),.9,'Hazard',n=20,t=2);m.box((s*11.2,0,-3.6),(1.2,6.4,.4),'Steel')
@mod
def Pendulum_Frame(m):
    for s in(-1,1):
        beam_truss(m,(s*14.5,-5,0),(s*14.5,0,22),1.3);beam_truss(m,(s*14.5,5,0),(s*14.5,0,22),1.3);m.box((s*14.5,0,.3),(3,14,.7),'Hazard',.1,3)
    beam_truss(m,(-15,0,22),(15,0,22),1.6);m.box((0,0,22),(3,2.4,2.4),'Accent',.2)
@mod
def Pendulum_Ball(m):
    for i in range(16):m.torus((0,0,-1-i*.95),.55,.16,'Steel','Y' if i%2 else 'X',12,6)
    m.ball((0,0,-18.4),2.7,'Main',28,18)
    g=(1+5**.5)/2
    for a in(-1,1):
        for b in(-g,g):
            for p in((0,a,b),(a,b,0),(b,0,a)):
                v=Vector(p).normalized();c=Vector((0,0,-18.4));m.cyl(c+v*2.5,c+v*4,.55,'Steel',0,12)
@mod
def Hammer(m):
    m.cyl((0,0,0),(0,0,-15),.55,'Hazard',n=16,t=3);m.cyl((-3.8,0,-16),(3.8,0,-16),2.5,'Main',n=32)
    for s in(-1,1):m.cyl((s*3.4,0,-16),(s*4.5,0,-16),2.9,'Accent',n=32)
    m.cyl((0,-1,0),(0,1,0),1.1,'Steel',n=20)
@mod
def Windmill_Tower(m):
    m.cyl((0,0,0),(0,0,46),2.1,'Main',1.1,28,t=8);m.box((0,.8,46.8),(3,7,3),'Main',.6,4,seg=3);m.cyl((0,0,0),(0,0,1),3,'Hazard',n=28)
@mod
def Windmill_Blades(m):
    m.ball((0,-.4,0),1.7,'Accent')
    for k in range(3):
        X=RY(2*pi*k/3);V=[];sec=[(1,.9,.7),(5,2.2,.55),(14,1.5,.35),(24,.5,.12)];F=[];U=[]
        for z,w,t in sec:
            tw=.5*(1-z/24);c,s=cos(tw),sin(tw)
            for a,b in((-w*.35,0),(0,t/2),(w*.65,0),(0,-t/2)):V.append((a*c-b*s,a*s+b*c,z))
        for i in range(3):
            for j in range(4):q=(j+1)%4;F.append((i*4+j,i*4+q,i*4+4+q,i*4+4+j)[::-1]);U.append([(0,0),(0,1),(1,1),(1,0)])
        F.append((12,13,14,15)[::-1]);U.append([(0,0)]*4);m.add(V,F,U,['Main']*8+['Accent']*5,True,X)
@mod
def Crusher(m):
    m.box((0,0,3),(6,6,6),'Main',.3,6,seg=2);m.box((0,0,.25),(6.3,6.3,.7),'Hazard',.1,3);m.box((0,0,5.8),(6.3,6.3,.6),'Hazard',.1,3)
@mod
def Bumper(m):
    m.cyl((0,0,0),(0,0,1.2),2.2,'Accent',2.2,32);m.torus((0,0,1.5),2.0,.65,'Main','Z',36,12);m.cyl((0,0,1.2),(0,0,2.2),1.8,'Accent',1.2,32);m.ball((0,0,2.2),1.15,'Glow',sc=(1,1,.5))
@mod
def ColorSlab(m):m.box((0,0,14),(5,1.6,28),'Main',.2,8,seg=2);m.box((0,0,.5),(5.6,2.4,1),'Steel',.1);m.box((0,-.85,14),(.4,.1,26),'Glow',.02)
@mod
def Container(m):
    m.box((0,0,1.45),(2.5,6.1,2.6),'Corr',.02,2.5)
    for a in(-1,1):
        for b in(-1,1):m.box((a*1.25,b*3.05,1.45),(.2,.2,2.9),'Main',.02);m.box((a*1.25,0,1.45+b*1.4),(.2,6.2,.16),'Main',.02);m.box((0,a*3.05,1.45+b*1.4),(2.6,.2,.16),'Main',.02)
    for x in(-.7,-.25,.25,.7):m.cyl((x,-3.12,.2),(x,-3.12,2.7),.035,'Steel',n=6)
@mod
def Kicker(m):
    n=14;L=18;H=7;P=[(0,L*i/n,H*(i/n)**1.8) for i in range(n+1)];R,N=frames(P);w=7
    m.sweep(P,R,N,[(-w,0,w,0,'Main',-w/8,w/8)],8)
    for s in(-1,1):
        V=[];F=[];U=[]
        for p in P:V+=[(s*w,p[1],p[2]),(s*w,p[1],-.1)]
        for i in range(n):
            q=(2*i,2*i+1,2*i+3,2*i+2);F.append(q[::-1] if s<0 else q);uv=[(V[k][1]/3,V[k][2]/3) for k in F[-1]];U.append(uv)
        m.add(V,F,U,'Hazard')
        m.sweep(P,R,N,[(s*w-.35,.3,s*w+.35,.3,'Accent',0,.2),(s*w+.35,.3,s*w+.35,-.2,'Accent',0,.2),(s*w-.35,-.2,s*w-.35,.3,'Accent',0,.2)],4)
    m.add([(-w,L,H),(w,L,H),(w,L,-.1),(-w,L,-.1)],[(0,1,2,3)],[[(0,2),(3,2),(3,0),(0,0)]],'Steel')
    for x in(-4,0,4):
        p0,p1=P[4],P[10];a=math.atan2(p1[2]-p0[2],p1[1]-p0[1]);m.sweep(P[3:12],R[3:12],N[3:12],[(x-1.4,.06,x+1.4,.06,'Decal',0,1)],9)
def arch(m,ban):
    for s in(-1,1):
        beam_truss(m,(s*17,0,0),(s*17,0,17),2,.14);m.box((s*17,0,.4),(4,4,.9),'Hazard',.1,3)
        m.cyl((s*17,0,17),(s*17,0,23),.12,'Steel',n=8)
        n=8;P=[(s*17+3.6*i/n,.5*sin(i*.9)*i/n,21.4) for i in range(n+1)];V=[];F=[];U=[]
        for i,p in enumerate(P):V+=[(p[0],p[1],p[2]-1.1),(p[0],p[1],p[2]+1.1)]
        for i in range(n):F.append((2*i,2*i+2,2*i+3,2*i+1));U.append([(i/n*.5,0),((i+1)/n*.5,0),((i+1)/n*.5,.25),(i/n*.5,.25)])
        m.add(V,F,U,'Checker')
    beam_truss(m,(-17,0,17),(17,0,17),2,.14);m.box((0,0,14.6),(30,.8,7),'Main',.15)
    for sy in(-1,1):
        X=TR(0,sy*.43,14.6)@RZ(0 if sy<0 else pi)@RX(pi/2);m.quad((0,0,0),29,6.6,ban,X=X)
    for x in np.linspace(-14,14,8):m.box((x,-1.3,18.2),(1,.5,.8),'Steel',.05);m.box((x,-1.6,18.2),(.8,.12,.6),'Glow',.02)
@mod
def Arch_Start(m):arch(m,'BannerStart')
@mod
def Arch_Finish(m):arch(m,'BannerFinish')
@mod
def Bleachers(m):
    for i in range(7):
        m.box((0,i*1.6,.45+i*.9),(24,1.6,.9+i*.02),'Concrete',.04)
        for k in range(16):m.box((-11.2+k*1.5,i*1.6+.25,1.15+i*.9),(1.0,.8,.5),'Main' if (k//4)%2 else 'Accent',.12)
    for x in(-11.5,0,11.5):m.cyl((x,11.4,0),(x,11.4,13),.2,'Steel',n=8);m.cyl((x,11.4,13),(x,1,12),.15,'Steel',n=8)
    m.box((0,0,0),(25,12.5,.3),'Main',.05,X=TR(0,5.7,12.9)@RX(.095));
    m.box((0,11.3,4),(24,.2,8),'Accent',.03)
@mod
def SoccerBall(m):m.ball((0,0,3),3,'Soccer',40,24)
@mod
def Cone(m):
    m.box((0,0,.08),(1.1,1.1,.16),'Accent',.04);m.cyl((0,0,.15),(0,0,1.6),.42,'Accent',.08,20,t=2);m.cyl((0,0,.62),(0,0,1.0),.31,'White',.22,20);
@mod
def Barrier(m):
    pr=[(-.6,0),(-.6,.25),(-.25,.6),(-.15,1.4),(.15,1.4),(.25,.6),(.6,.25),(.6,0)]
    for i in range(7):
        (a,b),(c,d)=pr[i],pr[i+1];m.add([(-2,a,b),(2,a,b),(2,c,d),(-2,c,d)],[(0,1,2,3)],[[(0,b),(1,b),(1,d),(0,d)]],'Main' if i%2 else 'Accent')
    for s in(-1,1):f=[(s*2,a,b) for a,b in pr];m.add(f,[list(range(8)) if s<0 else list(range(8))[::-1]],[[(0,0)]*8],'Accent')
@mod
def TyreStack(m):
    for i in range(4):m.torus((0,0,.38+i*.7),.85,.38,'Rubber' if i%2==0 else 'Accent','Z',22,10)
@mod
def GlassCube(m):m.box((0,0,3),(6,6,6),'Glass',.15,6)
@mod
def LightPole(m):
    m.cyl((0,0,0),(0,0,12),.22,'Steel',.14,10);m.box((0,0,.3),(1,1,.6),'Hazard',.06,2)
    m.cyl((0,0,12),(0,-3,12.6),.12,'Steel',n=8);m.box((0,-3,12.5),(1,1.8,.35),'Steel',.08);m.box((0,-3,12.28),(.8,1.5,.12),'Glow',.02)
@mod
def Podium(m):
    for x,h,s in((0,4,'Accent'),(-6,2.8,'Main'),(6,2,'Main')):m.box((x,0,h/2),(5.8,6,h),s,.15);m.box((x,-3.05,h-.3),(5,.12,.25),'Glow',.02)
@mod
def Balloon(m):
    V=[];F=[];U=[];M=[];n=24;pr=[(1.6,-9),(3.4,-6.5),(6,-2.5),(7.6,1),(7.9,4),(6.9,7),(4.6,9.2),(1.8,10.2),(0.05,10.4)]
    for r,z in pr:
        for i in range(n):a=2*pi*i/n;V.append((r*cos(a),r*sin(a),z))
    for j in range(len(pr)-1):
        for i in range(n):q=(i+1)%n;F.append((j*n+i,j*n+q,j*n+n+q,j*n+n+i));U.append([(i/n*8,j),((i+1)/n*8,j),((i+1)/n*8,j+1),(i/n*8,j+1)]);M.append(['Main','Accent','White'][(i//2)%3])
    m.add(V,F,U,M,True);m.box((0,0,-13.4),(2.4,2.4,1.9),'Wood',.15,2)
    for a in(-1,1):
        for b in(-1,1):m.cyl((a*1.1,b*1.1,-12.5),(a*1.1,b*1.1,-8.9),.04,'Steel',n=5)
@mod
def GiantDuck(m):
    m.ball((0,2,7),9,'Main',40,24,(1,1.35,.8));m.ball((0,-6.5,17),6,'Main',36,22)
    m.ball((0,13.5,11),3.4,'Main',24,14,(1,1.3,.8),TR(0,13.5,11)@RX(.6)@TR(0,-13.5,-11))
    m.ball((0,-12.6,16),2.6,'Accent',28,14,(1.25,1.15,.36));m.ball((0,-12,15.2),2.2,'Accent',28,14,(1.1,1,.3))
    for s in(-1,1):
        m.ball((s*8.6,3,8),4.4,'Main',24,16,(.35,1.35,.75));m.ball((s*3.2,-11,19),1.15,'White',20,12);m.ball((s*3.5,-11.85,19.1),.68,'Black',18,10);m.ball((s*3.3,-12.4,19.45),.22,'White',10,8)
@mod
def SharkGate(m):
    # original giant toy shark: drive in through the mouth (-Y) and out the back (+Y)
    n=36
    def half(ys,ra,rb,off,ang,hinge,up,inner):
        V=[];F=[];U=[];M=[];k=18
        for y,a,b in zip(ys,ra,rb):
            for i in range(k+1):
                p=pi*i/k;x=a*cos(p);z=b*sin(p)*(1 if up else -1)
                dy=y-hinge;c,s=cos(ang),sin(ang);V.append((x,hinge+dy*c-z*s*(1),off+z*c+dy*s))
        for j in range(len(ys)-1):
            for i in range(k):
                q=[j*(k+1)+i,j*(k+1)+i+1,(j+1)*(k+1)+i+1,(j+1)*(k+1)+i];uv=[(i/k*4,j*.5),((i+1)/k*4,j*.5),((i+1)/k*4,j*.5+.5),(i/k*4,j*.5+.5)]
                f=(up!=inner)!=(ys[-1]<ys[0])
                if f:q=q[::-1];uv=uv[::-1]
                F.append(q);U.append(uv);M.append('Mouth' if inner else ('Main' if up else 'White'))
        m.add(V,F,U,M,True);return V,k
    zc=9
    by=np.linspace(0,34,12);sh=np.sqrt(np.clip(1-(by/60)**2,0,1))
    for up in(True,False):
        half(by,13*sh,(15 if up else 10.4)*sh,zc,0,0,up,False);half(by,11.6*sh,(13.6 if up else 9.6)*sh,zc,0,0,up,True)
    t=np.linspace(0,1,12)
    for up,L,ang in((True,24,-.50),(False,17,.60)):
        a=np.sqrt(np.clip(1-t**2.4,0,1));A=13*a+.02;B=(15 if up else 10.4)*np.sqrt(np.clip(1-t**2.0,0,1))*(1-.25*t)+.02
        o,k=half(-L*t,A,B,zc,ang,0,up,False);i_,k=half(-L*t*.93,A*.88,B*.86,zc,ang,0,up,True)
        # gum rim + teeth on both edges
        for e in(0,k):
            po=[Vector(o[j*(k+1)+e]) for j in range(12)];pi_=[Vector(i_[j*(k+1)+e]) for j in range(12)];V=[];F=[];U=[]
            for a_,b_ in zip(po,pi_):V+=[a_,b_]
            for j in range(11):q=(2*j,2*j+1,2*j+3,2*j+2);F.append(q if (e==0)==up else q[::-1]);U.append([(0,0)]*4)
            m.add(V,F,U,'Mouth')
            c=[(a_+b_)/2 for a_,b_ in zip(po,pi_)];Ls=[0]
            for a_,b_ in zip(c,c[1:]):Ls.append(Ls[-1]+(b_-a_).length)
            d=1.5
            while d<Ls[-1]-.3:
                j=max(q for q in range(11) if Ls[q]<=d);f=(d-Ls[j])/(Ls[j+1]-Ls[j]);p=c[j].lerp(c[j+1],f)
                if not up and abs(p.x)<6.8:break
                m.cyl(p,p+Vector((0,-.3,-3.2 if up else 2.4)),.95,'White',0,10);d+=2.3
    for q in(-1,1):
        X=TR(q*11.0,-5.5,21.8);m.ball((0,0,0),2.5,'White',24,16,(.6,1,1),X);m.ball((q*.75,-.6,.1),1.7,'Black',20,14,(.6,1,1),X);m.ball((q*1.55,-1.2,.8),.5,'White',10,8,(.6,1,1),X)
        m.box((0,0,0),(1.2,6,1.1),'Accent',.4,4,TR(q*11.2,-5.5,24.8)@RX(.30)@RY(q*.3),seg=2)
        for g in range(3):m.box((q*(12.6-.25*g),8+3*g,11),(.8,.7,7.5),'Accent',.25)
        V=[(q*12,14,6),(q*12,24,6),(q*27,29,0),(q*25,25.5,0),(q*12,19,7.6)];m.add(V,[(0,4,3),(4,1,2),(4,2,3),(0,3,2),(0,2,1)] if q<0 else [(3,4,0),(2,1,4),(3,2,4),(2,3,0),(1,2,0)],[[(0,0),(1,0),(1,1)]]*5,'Main')
    V=[(-.9,8,23),(.9,8,23),(.9,24,21),(-.9,24,21),(0,23,36),(0,25.5,35)];m.add(V,[(0,1,4),(1,2,5,4),(2,3,5),(3,0,4,5)],[[(0,0),(1,0),(1,1)],[(0,0),(1,0),(1,1),(0,1)],[(0,0),(1,0),(1,1)],[(0,0),(1,0),(1,1),(0,1)]],'Main')
    m.box((0,8,-.3),(13,54,1),'Tongue',.3,8,seg=2)
@mod
def Boost(m):m.quad((0,0,.07),9,9,'Decal');
@mod
def Decal_Round(m):m.quad((0,0,.07),16,16,'Decal')
@mod
def Decal_Slot(m):m.quad((0,0,.07),6,10,'Decal')
@mod
def Decal_Line(m):m.quad((0,0,.06),20,4,'Checker',uv=(0,0,2.5,.5))
for _i in range(8):
    def _f(m,i=_i):m.quad((0,0,.08),3,3.6,'Decal',uv=(i%4/4,.5-.5*(i//4),i%4/4+.25,1-.5*(i//4)))
    MODS['Decal_Num%d'%(_i+1)]=_f
@mod
def Palm(m):
    p=Vector((0,0,-.4))
    for i in range(8):q=Vector((.16*i*i/8*1.6,0,(i+1)*1.25-.4));m.cyl(p,q,.42-.025*i,'Wood',.36-.025*i,9,t=2);p=q
    for k in range(11):
        a=2*pi*k/11+.2*(k%2);L=5.2-(k%3)*.5;V=[];F=[];U=[]
        for i in range(7):
            t=i/6;x=L*t;z=1.5*sin(t*2.2)-2.6*t*t+(.25 if k%2 else 0);w=.75*sin(pi*(.12+.86*t))
            V+=[(x,-w,z-.35*w),(x,0,z),(x,w,z-.35*w)]
        for i in range(6):
            for j in(0,1):b=3*i+j;F.append((b,b+3,b+4,b+1));U.append([(j*.5,i/6),(j*.5,(i+1)/6),(j*.5+.5,(i+1)/6),(j*.5+.5,i/6)])
        m.add(V,F,U,'Leaf',False,Matrix.Translation(p)@RZ(a))
@mod
def Buoy(m):
    m.cyl((0,0,-.6),(0,0,.9),1.5,'Main',1.3,20);m.cyl((0,0,.9),(0,0,4.2),.9,'White',.25,12);m.ball((0,0,4.5),.45,'Glow',12,8)
