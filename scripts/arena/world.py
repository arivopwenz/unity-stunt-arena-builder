import numpy as np, bpy, math
from scipy.ndimage import gaussian_filter, map_coordinates, zoom, distance_transform_edt
from PIL import Image
from kit import MB
from mathutils import Matrix
S=4608;G=481;CX,CY=800,500;X0,Y0=CX-S/2,CY-S/2
def fbm(N,oct,seed,f0=2,ridge=False,gain=.5):
    r=np.random.default_rng(seed);o=np.zeros((N,N));a=1;t=0
    yy,xx=np.mgrid[0:N,0:N]/(N-1)
    for k in range(oct):
        n=f0*2**k;g=r.normal(size=(n+4,n+4))*.55
        v=map_coordinates(g,[yy*n+1,xx*n+1],order=3,mode='nearest')
        if ridge:v=1-2*np.abs(np.clip(v,-1,1))
        o+=a*v;t+=a;a*=gain
    return o/t
def ss(a,b,x):t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
N=1921
X,Y=np.meshgrid(X0+np.linspace(0,S,N),Y0+np.linspace(0,S,N))
n1=fbm(N,6,1,3);rg=fbm(N,8,2,5,True,.52);n3=fbm(N,7,3,10)
d=X-(235+90*np.sin(Y/330+.6)+45*np.sin(Y/131)+300*n1+110*n3)
north=(Y-(1330+260*n1+.12*X));d=np.where(True,np.log(np.exp(np.clip(d/60,-30,30))+np.exp(np.clip(north/60,-30,30)))*60,0)
land=ss(0,70,d)*3.2+ss(50,420,d)*(20+16*n3)+ss(330,820,d)*(45+55*np.clip(n1+.4,0,2))
mt=ss(480,1350,d)*(np.clip(rg*.75+.62,0,3)**1.5)*470
H=np.where(d>0,land+mt+ss(200,600,d)*rg*24,-38*ss(0,420,-d)-1.2*ss(0,25,-d))
for ix,iy,r,h in((-420,560,70,42),(-560,220,45,24),(-330,900,95,60),(-700,850,130,95),(-620,-420,85,50),(120,-560,34,15)):
    q=np.hypot(X-ix,Y-iy)*np.clip(1+1.7*n3+1.3*n1,.62,1.6)/r;q=np.maximum(q,0);H=np.maximum(H,(h*(1.05-q**1.6)*(1+.45*rg)-2*(q>1)*(q-1)*20))
# town flat
TX,TY=590,250
tw=(1-ss(200,330,np.hypot((X-TX)*.85,(Y-TY)*.72)))*(d>60);H=H*(1-tw)+(9+(X-TX)*.012)*tw
H=gaussian_filter(H,.8)
def h_at(x,y):return map_coordinates(H,[[(y-Y0)/S*(N-1)],[(x-X0)/S*(N-1)]],order=1,mode='nearest')[0]
def _strip(q0,M,OUT,Hb,sl,n,f,b,t,dd,cav,rel):
    yy,xx=np.mgrid[q0:q0+512,0:M]/(M-1);wx=X0+xx*S;wy=Y0+yy*S
    C=lambda *c:np.array(c)
    mix=lambda a,b,t:a*(1-t[...,None])+b*t[...,None]
    grass=mix(C(.33,.47,.14),C(.55,.56,.25),ss(-.25,.45,n));grass=grass*(1+.16*b+.05*f)[...,None]
    forest=C(.15,.25,.10)*(1+.4*b+.10*f)[...,None]
    fm=ss(.02,.18,n+.45*b)*ss(14,40,Hb)*(1-ss(.55,.85,sl));c=mix(grass,forest,fm)
    strat=np.sin(Hb*.16+7*n+2*b)*.5+.5
    rock=mix(C(.50,.43,.36),C(.59,.52,.43),strat*.6+.2)*(1+.22*b+.08*f)[...,None]
    c=mix(c,rock,ss(.62,1.05,sl+.22*b));c=mix(c,C(.60,.56,.47)*(1+.2*b)[...,None],ss(330,520,Hb+80*n)*.55)
    # fields
    a=.35;fx=(wx*math.cos(a)+wy*math.sin(a));fy=(-wx*math.sin(a)+wy*math.cos(a));ix=np.floor(fx/95).astype(int);iy=np.floor(fy/70).astype(int)
    pal=np.array([[.62,.56,.28],[.36,.47,.17],[.50,.40,.24],[.46,.55,.22],[.70,.64,.38]]);k=(ix*7+iy*13+ix*iy)%5
    rows=.92+.08*np.sin(fx*1.9);edge=np.minimum(np.abs((fx/95)%1-.5)*-95+47.5,np.abs((fy/70)%1-.5)*-70+35);e=np.clip(edge/3,0,1)
    fc=pal[k]*(rows*(1+.10*b))[...,None]*(.65+.35*e)[...,None]
    reg=ss(700,760,wx)*0+((np.hypot((wx-560)/330,(wy-850)/260)<1)|(np.hypot((wx-560)/300,(wy+420)/300)<1))
    c=mix(c,fc,reg*(1-ss(.16,.26,sl))*ss(6,9,Hb))
    # sand
    c=mix(C(.86,.77,.57)*(1+.05*f+.05*b)[...,None],c,ss(3.4,6.5,Hb+1.5*b));c=mix(C(.60,.52,.37)[None,None]*np.ones_like(c),c,ss(.1,1.3,Hb));
    # town roads and lots
    u=(wx-TX);v=(wy-TY);rd=lambda q,p:np.abs((q/p+.5)%1-.5)*p
    r=np.minimum(rd(u,62),rd(v,84));inn=(t>.8)&(sl<.25)
    c=mix(c,C(.55,.56,.50)*(1+.08*b)[...,None],inn*.75);c=np.where((inn&(r<7))[...,None],.66,c);c=np.where((inn&(r<5))[...,None],.27+.02*f[...,None],c);c=np.where((inn&(r<.6))[...,None],.85,c)
    # coastal highway
    hw=np.abs(dd-95);on=(Hb>2.5)&(sl<.6);c=np.where((on&(hw<8))[...,None],.6,c);c=np.where((on&(hw<6))[...,None],.25,c);c=np.where((on&(hw<.7))[...,None],np.array([.9,.75,.2]),c)
    # shading: cavity
    c*=((1-cav*1.1)*(1+rel*(.10+.34*ss(.45,.9,sl))))[...,None]
    c=np.where((Hb<0)[...,None],mix(C(.55,.52,.36),C(.05,.28,.36),ss(0,9,-Hb)),c)
    OUT[q0:q0+512]=(np.clip(c,0,1)*255).astype(np.uint8)
def bake():
    M=4096;F=np.float32;Z=lambda q,k:zoom(q.astype(F),k,order=1)
    Hb_=Z(H,M/N);gy,gx=np.gradient(gaussian_filter(Hb_,1),F(S/M));sl_=np.hypot(gx,gy);del gx,gy
    n_=Z(fbm(1024,8,11,8),4);f_=gaussian_filter(np.random.default_rng(5).normal(size=(M,M)).astype(F),.8)*1.5;b_=Z(fbm(2048,7,12,30,gain=.7),2)
    t_=Z(tw,M/N);dd_=Z(np.clip(d,-500,2000),M/N);gy,gx=np.gradient(gaussian_filter(b_,.7));rel_=np.clip((gx+gy)*3.2,-1,1);cav_=np.clip((gaussian_filter(Hb_,14)-Hb_)/22,-.35,.35);OUT=np.zeros((M,M,3),np.uint8)
    for q0 in range(0,M,512):
        _strip(q0,M,OUT,*[k[q0:q0+512] for k in(Hb_,sl_,n_,f_,b_,t_,dd_,cav_,rel_)])
    Image.fromarray(OUT[::-1]).save('tex/T_Terrain.jpg',quality=93)
    # water depth map: r = shallow factor, g = foam near shore
    W=2048;hw=zoom(H,W/N,order=1);sh=np.exp(-np.clip(-hw,0,60)/7.);dist=distance_transform_edt(hw<0)*S/W;fo=np.exp(-dist/7)
    Image.fromarray((np.dstack([sh,fo,np.zeros_like(sh)])[::-1]*255).astype(np.uint8)).save('tex/T_WaterMask.png')
def terrain():
    st=(N-1)//(G-1);h=H[::st,::st];out=[];n=4;c=(G-1)//n;gy,gx=np.gradient(h,S/(G-1))
    for a in range(n):
        for b in range(n):
            s=h[a*c:a*c+c+1,b*c:b*c+c+1]
            if s.max()<-6:continue
            yy,xx=np.mgrid[a*c:a*c+c+1,b*c:b*c+c+1];V=np.stack([X0+xx/(G-1)*S,Y0+yy/(G-1)*S,s],-1).reshape(-1,3)
            i=np.arange((c+1)*(c+1)).reshape(c+1,c+1);F=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1).reshape(-1,4)
            me=bpy.data.meshes.new(f'Terrain_{a}{b}');me.vertices.add(len(V));me.vertices.foreach_set('co',V.astype(np.float32).ravel())
            me.loops.add(F.size);me.loops.foreach_set('vertex_index',F.ravel().astype(np.int32));me.polygons.add(len(F));me.polygons.foreach_set('loop_start',np.arange(0,F.size,4,dtype=np.int32))
            me.update(calc_edges=True)
            uv=me.uv_layers.new(name='UVMap');U=np.stack([xx/(G-1),yy/(G-1)],-1).reshape(-1,2)[F.ravel()];uv.data.foreach_set('uv',U.astype(np.float32).ravel())
            me.polygons.foreach_set('use_smooth',np.ones(len(F),bool));me.materials.append(bpy.data.materials.new('SLOT_Terrain'));me['slots']=['Terrain'];me.validate();out.append(me)
    return out
def town():
    r=np.random.default_rng(3);ms=[MB() for _ in range(4)]
    for ix in range(-5,6):
        for iy in range(-4,5):
            for qx in(-1,1):
                for qy in(-1,0,1):
                    x=TX+(ix+.5)*62+qx*14;y=TY+(iy+.5)*84+qy*24
                    X_=int((x-X0)/S*(N-1));Y_=int((y-Y0)/S*(N-1))
                    if tw[Y_,X_]<.7 or r.random()<.10:continue
                    c=math.exp(-((x-TX)**2+(y-TY)**2)/140**2);w,l=r.uniform(15,22),r.uniform(14,20);k=int(r.integers(4));m=ms[(ix+5)//6*2+(iy+4)//5]
                    hh=max(3.2*round((r.uniform(7,14)+c*r.uniform(10,75))/3.2),6.4);z=h_at(x,y)-1
                    if hh<13:
                        m.box((x,y,z+hh/2),(w,l,hh),f'Facade{k}',0,25.6);rh=4;V=[(x-w/2-.8,y-l/2-.8,z+hh),(x+w/2+.8,y-l/2-.8,z+hh),(x+w/2+.8,y+l/2+.8,z+hh),(x-w/2-.8,y+l/2+.8,z+hh),(x,y-l/2-.8,z+hh+rh),(x,y+l/2+.8,z+hh+rh)]
                        m.add(V,[(0,1,4),(1,2,5,4),(2,3,5),(3,0,4,5),(3,2,1,0)],[[(0,0)]*3,[(0,0),(2,0),(2,1),(0,1)],[(0,0)]*3,[(0,0),(2,0),(2,1),(0,1)],[(0,0)]*4],'Roof')
                    else:
                        m.box((x,y,z+hh/2),(w,l,hh),f'Facade{k}',0,25.6);m.box((x,y,z+hh+.4),(w+.6,l+.6,.9),'Concrete',0,6)
                        for _ in range(3):m.box((x+r.uniform(-5,5),y+r.uniform(-5,5),z+hh+1.6),(r.uniform(2,4),r.uniform(2,4),2),'Steel',0,4)
                        if hh>50:m.box((x,y,z+hh+5),(w*.6,l*.6,9),f'Facade{k}',0,25.6);m.cyl((x,y,z+hh+9),(x,y,z+hh+24),.35,'Steel',.05,6)
    return [m.mesh(f'Town_{i}') for i,m in enumerate(ms)]
def tree(m,x,y,z,s,kind,r):
    # displaced icosphere-ish clumps
    m.cyl((x,y,z-1),(x,y,z+4*s),.35*s,'Wood',.22*s,5,False)
    if kind:
        for i,(a,b,c) in enumerate(((2.6,1.6,4.6),(2.0,4.2,7),(1.35,6.8,9.4))):m.cyl((x,y,z+b*s),(x,y,z+c*s+1.2*s),a*s,'Pine',0.02,7,True,3,smooth=False)
    else:
        for i in range(3):
            q=r.uniform(-1.3,1.3,3)*s;m.ball((x+q[0],y+q[1],z+5.4*s+q[2]*.6),2.4*s*r.uniform(.8,1.1),'Tree',7,5,(1,1,.85))
def forest():
    r=np.random.default_rng(8);ms=[MB() for _ in range(4)];n=0;P=[]
    gy,gx=np.gradient(H,S/(N-1));sl=np.hypot(gx,gy);dn=fbm(N,6,12,9)
    while n<2600:
        x=r.uniform(150,1500);y=r.uniform(-900,1900);i,j=int((y-Y0)/S*(N-1)),int((x-X0)/S*(N-1));h=H[i,j]
        if h<5 or h>230 or sl[i,j]>.65 or tw[i,j]>.4 or abs(d[i,j]-95)<16 or r.random()>.12+ss(-.05,.25,dn[i,j]):continue
        if 6<abs((x-560)/330)**2+0 :continue
        k=(0 if y<450 else 1)+(0 if x<650 else 2);tree(ms[k],x,y,h,r.uniform(.8,1.7),h>70 or r.random()<.25,r);n+=1
    for ix,iy in((-420,560),(-330,900),(-700,850),(-620,-420)):
        for _ in range(45):
            x,y=ix+r.normal()*32,iy+r.normal()*32;h=h_at(x,y)
            if h>4:tree(ms[1],x,y,h,r.uniform(.8,1.5),False,r)
    palms=[]
    while len(palms)<150:
        y=r.uniform(-500,900);x=r.uniform(120,480);h=h_at(x,y)
        if 1.8<h<5.5 and all((x-a)**2+(y-b)**2>60 for a,b,*_ in palms):palms.append((x,y,h,r.uniform(.9,1.5),r.uniform(0,6.28)))
    return [m.mesh(f'Forest_{i}') for i,m in enumerate(ms) if m.V],palms
