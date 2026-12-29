import bpy,numpy as np,math,sys
from math import pi,sin,cos
from mathutils import Matrix,Vector
sys.path.insert(0,'../arena')
from kit import MB,TR,RX,RY,RZ
from scipy.interpolate import make_interp_spline
FA=(0,-.72,.305);RA=(0,.70,.325);HEAD=(0,-.40,.95)
GRIP=(.325,-.395,.905);PEG=(.255,.36,.415);SEAT=(0,.30,.835)
def spl(P,n,axis=0):
    P=np.asarray(P,float);k=min(3,P.shape[axis]-1);t=np.linspace(0,1,P.shape[axis]);return make_interp_spline(t,P,k=k,axis=axis)
class Surf:
    def __init__(s,C):s.C=np.asarray(C,float);s.a=spl(s.C,0,0)
    def __call__(s,u,v):
        R=s.a(u);k=min(3,R.shape[0]-1);return make_interp_spline(np.linspace(0,1,R.shape[0]),R,k=k,axis=0)(v)
    def grid(s,U,V):
        A=s.a(U);k=min(3,A.shape[1]-1);return make_interp_spline(np.linspace(0,1,A.shape[1]),A,k=k,axis=1)(V) # (nu,nv,3)
def sym(row):  # row given from +x side to centre -> full row left..right
    row=[tuple(p) for p in row];return row+[(-p[0],p[1],p[2]) for p in row[-2::-1]]
def uvp(p,slot):
    if slot.startswith('Paint'):return ((p[1]+1.05)/2.1,p[2]/1.2)
    return (p[1]*3+p[0]*1.5,p[2]*3)
def patch(m,S,slot,nu=28,nv=22,th=.006,mir=False,hole=None,inner=None,flip=False,rect=None,off=0,edge=None):
    """rect = 4 param corners (u,v) for overlays"""
    U=np.linspace(0,1,nu+1);V=np.linspace(0,1,nv+1)
    if rect is None:G=S.grid(U,V);PU,PV=np.meshgrid(U,V,indexing='ij')
    else:
        a,b,c,d=[np.array(q,float) for q in rect];uu,vv=np.meshgrid(U,V,indexing='ij');Q=((1-uu)*(1-vv))[...,None]*a+(uu*(1-vv))[...,None]*b+(uu*vv)[...,None]*c+((1-uu)*vv)[...,None]*d
        PU,PV=Q[...,0],Q[...,1];G=np.array([[S(PU[i,j],PV[i,j]) for j in range(nv+1)] for i in range(nu+1)])
    du=np.gradient(G,axis=0);dv=np.gradient(G,axis=1);N=np.cross(du,dv);N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-9)
    if flip:N=-N
    G=G+N*off
    keep=np.ones((nu,nv),bool)
    if hole:
        for i in range(nu):
            for j in range(nv):keep[i,j]=not hole((PU[i,j]+PU[i+1,j+1])/2,(PV[i,j]+PV[i+1,j+1])/2)
    idx=np.arange((nu+1)*(nv+1)).reshape(nu+1,nv+1);A=G.reshape(-1,3);B=(G-N*th).reshape(-1,3)
    for sx in((1,-1) if mir else (1,)):
        fl=(sx<0)!=flip;sc=np.array([sx,1,1])
        FO=[];FI=[];FE=[]
        for i in range(nu):
            for j in range(nv):
                if not keep[i,j]:continue
                q=(idx[i,j],idx[i+1,j],idx[i+1,j+1],idx[i,j+1]);FO.append(q if not fl else q[::-1]);FI.append(q[::-1] if not fl else q)
                for (di,dj),(p0,p1) in(((-1,0),(q[3],q[0])),((1,0),(q[1],q[2])),((0,-1),(q[0],q[1])),((0,1),(q[2],q[3]))):
                    a_,b_=i+di,j+dj
                    if not(0<=a_<nu and 0<=b_<nv) or not keep[a_,b_]:FE.append((p0,p1))
        n=len(A);P=A*sc;Q=B*sc
        m.add(P,FO,[[uvp(P[k],slot) for k in f] for f in FO],slot,True)
        m.add(Q,FI,[[uvp(Q[k],'x') for k in f] for f in FI],inner or 'Black',True)
        W=np.vstack([P,Q]);E=[((a,b,b+n,a+n) if fl else (b,a,a+n,b+n)) for a,b in FE];m.add(W,E,[[uvp(W[k],slot) for k in f] for f in E],edge or slot,False)
def revolve(m,prof,slot,c=(0,0,0),n=64,uv=(1,1),smooth=True,a0=0,a1=2*pi):
    """prof: (r,x) list, axis = X"""
    V=[];F=[];U=[];k=len(prof);cl=abs(a1-a0-2*pi)<1e-6
    for i in range(n+1):
        a=a0+(a1-a0)*i/n
        for r,x in prof:V.append((c[0]+x,c[1]+r*cos(a),c[2]+r*sin(a)))
    for i in range(n):
        for j in range(k-1):
            q=(i*k+j,(i+1)*k+j,(i+1)*k+j+1,i*k+j+1);F.append(q);U.append([(i/n*uv[0],j/(k-1)*uv[1]),((i+1)/n*uv[0],j/(k-1)*uv[1]),((i+1)/n*uv[0],(j+1)/(k-1)*uv[1]),(i/n*uv[0],(j+1)/(k-1)*uv[1])])
    m.add(V,F,U,slot,smooth)
def tube(m,pts,r,slot,n=12,k=24,r1=None,flat=1.,caps=True,t=.25):
    pts=np.array(pts,float);S=spl(pts,0);T=np.linspace(0,1,k+1) if len(pts)>2 else np.linspace(0,1,2);C=S(T);r1=r if r1 is None else r1
    D=np.gradient(C,axis=0) if len(C)>2 else np.array([C[1]-C[0]]*2);D/=np.linalg.norm(D,axis=1,keepdims=True);ref=np.array([1.,0,0]) if abs(D[0][0])<.9 else np.array([0,0,1.]);V=[];F=[];U=[];L=0
    for i,(c,d) in enumerate(zip(C,D)):
        a=np.cross(d,ref) if i==0 else pa-d*(pa@d);a/=np.linalg.norm(a);pa=a;b=np.cross(d,a);R=r+(r1-r)*i/(len(C)-1)
        if i:L+=np.linalg.norm(C[i]-C[i-1])
        for j in range(n):q=2*pi*j/n;V.append(c+a*R*cos(q)+b*R*flat*sin(q));
    for i in range(len(C)-1):
        for j in range(n):
            q=(j+1)%n;F.append((i*n+j,i*n+q,(i+1)*n+q,(i+1)*n+j));U.append([(j/n,i*t),((j+1)/n,i*t),((j+1)/n,i*t+t),(j/n,i*t+t)])
    if caps:F+=[tuple(range(n))[::-1],tuple(range((len(C)-1)*n,len(C)*n))];U+=[[(0,0)]*n]*2
    m.add(V,F,U,slot,True)
def lerp3(a,b,t):return tuple(a[i]+(b[i]-a[i])*t for i in range(3))
def wheel(m,R,W,rear):
    rr=R-.105;p=[(rr,-W*.40),(rr+.02,-W*.47),(rr+.055,-W*.5)];n=11
    for i in range(1,n):
        a=pi*i/n;p.append((rr+.05+(R-rr-.05)*sin(a)**(.72),-W*.5*cos(a)))
    p+=[(rr+.055,W*.5),(rr+.02,W*.47),(rr,W*.40)];revolve(m,p,'Tyre',n=72,uv=(14,1))
    w=W*.42;revolve(m,[(rr+.006,-w),(rr+.012,-w-.004),(rr+.016,-w+.004)],'Accent',n=72)
    revolve(m,[(rr-.03,-w*.75),(rr-.012,-w*.98),(rr+.006,-w),(rr+.006,-w+.01)],'Rim',n=72);revolve(m,[(rr+.006,w-.01),(rr+.006,w),(rr-.012,w*.98),(rr-.03,w*.75)],'Rim',n=72)
    revolve(m,[(rr+.012,w+.004),(rr+.006,w),(rr-.006,w-.002)],'Accent',n=72);revolve(m,[(rr-.012,w*.97),(rr-.03,w*.75),(rr-.034,0),(rr-.03,-w*.75),(rr-.012,-w*.97)],'Rim',n=72)
    revolve(m,[(0,-w*.72),(.034,-w*.72),(.045,-w*.6),(.045,w*.6),(.034,w*.72),(0,w*.72)],'Rim',n=32);revolve(m,[(0,-w*.95),(.017,-w*.95),(.017,w*.95),(0,w*.95)],'Metal',n=20)
    for s in range(5):
        for q in(-1,1):
            a0=2*pi*s/5+q*.16;a1=2*pi*s/5+q*.30;V=[];F=[];U=[]
            for r,a,hw,hx in((.036,a0,.020,w*.50),(.12,(a0*1.3+a1*.7)/2,.0125,w*.34),(rr-.022,a1,.0135,w*.62)):
                c=(r*cos(a),r*sin(a));t=(-sin(a),cos(a))
                for x,k in((-hx,-1),(-hx,1),(hx,1),(hx,-1)):V.append((x,c[0]+t[0]*hw*k,c[1]+t[1]*hw*k))
            for i in range(2):
                for j in range(4):k=(j+1)%4;F.append((i*4+j,i*4+4+j,i*4+4+k,i*4+k));U.append([(0,0),(0,1),(1,1),(1,0)])
            m.add(V,F,U,'Rim')
    dr=(.162,.105) if not rear else (.112,.07)
    for x in((-w-.022,w+.022) if not rear else (-w-.016,)):
        revolve(m,[(dr[1],x-.0025),(dr[0],x-.0025),(dr[0],x+.0025),(dr[1],x+.0025),(dr[1],x-.0025)],'Metal',n=60,smooth=False)
        for i in range(20):
            for r in(.4,.72):a=2*pi*(i+r*.7)/20;rad=dr[1]+(dr[0]-dr[1])*r;m.cyl((x-.0032,rad*cos(a),rad*sin(a)),(x+.0032,rad*cos(a),rad*sin(a)),.0052,'Black',n=7,smooth=False)
        for i in range(6):a=2*pi*i/6;b=a+.25;m.cyl((x,.04*cos(a),.04*sin(a)),(x,(dr[1]+.006)*cos(b),(dr[1]+.006)*sin(b)),.007,'Gold',n=6)
    if rear:
        x=w+.014;revolve(m,[(.03,x-.004),(.098,x-.004),(.098,x+.004),(.03,x+.004)],'Gold',n=44,smooth=False)
def flames(m,R,W):
    # two flared fire rings and a crown strip; u wraps round the wheel, v goes outwards
    for x0,x1,r0,r1,n in((W*.46,W*.62,R*.80,R*1.42,72),(-W*.46,-W*.62,R*.80,R*1.42,72),(W*.16,W*.05,R*.97,R*1.52,72),(-W*.16,-W*.05,R*.97,R*1.52,72)):
        revolve(m,[(r0,x0),((r0+r1)/2,(x0+x1)/2),(r1,x1)],'Flame',n=n,uv=(5,1))
def body(m):
    # side fairing -----------------------------------------------------------
    SF=Surf([[(.115,-.865,.905),(.165,-.87,.83),(.178,-.815,.725),(.172,-.675,.605),(.162,-.52,.45),(.15,-.415,.305),(.09,-.37,.185)],
             [(.155,-.75,.955),(.212,-.735,.87),(.236,-.665,.745),(.226,-.54,.605),(.206,-.415,.445),(.184,-.325,.29),(.105,-.285,.165)],
             [(.185,-.57,.965),(.243,-.555,.875),(.266,-.50,.745),(.25,-.395,.595),(.226,-.285,.43),(.20,-.20,.275),(.112,-.16,.155)],
             [(.196,-.40,.935),(.246,-.385,.855),(.268,-.335,.725),(.254,-.245,.58),(.23,-.13,.42),(.20,-.045,.275),(.112,.0,.155)],
             [(.182,-.27,.875),(.22,-.265,.805),(.238,-.215,.695),(.232,-.125,.555),(.214,.01,.41),(.184,.125,.275),(.10,.21,.17)]])
    hole=lambda u,v:(.55<u<.86 and .375+.10*(u-.55)<v<.565+.02*(u-.55)) or (.22<u<.46 and .30<v<.355)
    patch(m,SF,'Paint',56,56,.007,True,hole,flip=True)
    for r in(((.03,.02),(.97,.05),(.93,.13),(.05,.12)),):patch(m,SF,'Paint2',40,4,.008,True,rect=r,off=.006,flip=True)
    patch(m,SF,'Paint2',36,6,.009,True,rect=((.06,.60),(.90,.585),(.97,.655),(.12,.70)),off=.008,flip=True)
    patch(m,SF,'Accent',30,2,.004,True,rect=((.06,.715),(.97,.67),(.97,.685),(.06,.735)),off=.004,flip=True)
    patch(m,SF,'Carbon',24,4,.006,True,rect=((.50,.345),(.92,.375),(.90,.40),(.53,.375)),off=.012,flip=True)
    # belly
    patch(m,Surf([sym([(.09,-.37,.185),(.05,-.385,.165),(0,-.39,.16)]),sym([(.105,-.285,.165),(.06,-.285,.14),(0,-.285,.132)]),sym([(.112,-.08,.155),(.06,-.08,.13),(0,-.08,.122)]),sym([(.10,.21,.17),(.06,.23,.145),(0,.24,.138)])]),'Paint2',20,14,.006,flip=False)
    # nose, headlights, screen
    NO=Surf([sym([(.158,-.835,.685),(.07,-.905,.67),(0,-.925,.665)]),sym([(.186,-.835,.755),(.085,-.945,.75),(0,-.968,.745)]),sym([(.182,-.835,.835),(.085,-.925,.85),(0,-.948,.855)]),sym([(.150,-.815,.912),(.068,-.862,.932),(0,-.87,.938)]),sym([(.152,-.755,.952),(.085,-.775,.985),(0,-.782,.993)])])
    patch(m,NO,'Paint',34,40,.007,flip=False)
    for a in(1,-1):
        f=lambda v:v if a>0 else 1-v
        q=[(.18,f(.06)),(.30,f(.40)),(.47,f(.42)),(.52,f(.04))]
        o=(lambda r:[r[0],r[3],r[2],r[1]]) if a>0 else (lambda r:[r[1],r[2],r[3],r[0]])
        patch(m,NO,'Black',14,14,.004,rect=o(q),off=.004)
        for e0,e1 in((.10,.30),(.58,.80)):patch(m,NO,'Light',4,14,.004,rect=o([(.20+.30*e0,f(.09)),(.31+.15*e0,f(.375)),(.31+.15*e1,f(.38)),(.20+.30*e1,f(.08))]),off=.0085)
    patch(m,NO,'Black',6,14,.004,rect=((.62,.36),(.62,.64),(.50,.60),(.50,.40)),off=.004)
    SC=Surf([sym([(.152,-.76,.952),(.085,-.78,.985),(0,-.787,.993)]),sym([(.166,-.63,1.01),(.095,-.675,1.065),(0,-.69,1.083)]),sym([(.115,-.485,1.095),(.065,-.50,1.135),(0,-.505,1.148)])])
    patch(m,SC,'Glass',20,24,.004,inner='Glass')
    m.box((0,-.60,.985),(.17,.05,.085),'Black',.012,.2,TR(0,0,0));m.box((0,-.573,.99),(.14,.008,.062),'Screen',.003,.2)
    # tank
    T=Surf([sym([(.09,-.365,.86),(.115,-.375,.93),(.07,-.385,.985),(0,-.39,.998)]),sym([(.15,-.24,.80),(.19,-.24,.92),(.118,-.24,1.028),(0,-.24,1.052)]),sym([(.152,-.08,.785),(.192,-.08,.905),(.122,-.08,1.022),(0,-.08,1.05)]),sym([(.115,.06,.78),(.142,.06,.87),(.088,.06,.962),(0,.06,.985)]),sym([(.085,.16,.79),(.098,.165,.825),(.06,.17,.868),(0,.17,.88)])])
    patch(m,T,'Paint',30,40,.008,flip=False);patch(m,T,'Paint2',28,6,.004,rect=((.10,.44),(.98,.42),(.98,.58),(.10,.56)),off=.004);patch(m,T,'Rubber',10,8,.006,rect=((.60,.435),(.92,.43),(.92,.57),(.60,.565)),off=.010)
    m.cyl((0,-.22,1.05),(0,-.22,1.062),.034,'Metal',n=24);m.cyl((0,-.22,1.06),(0,-.22,1.066),.022,'Black',n=20)
    for i in range(6):a=2*pi*i/6;m.cyl((.029*cos(a),-.22+.029*sin(a),1.06),(.029*cos(a),-.22+.029*sin(a),1.0655),.0035,'Black',n=6)
    # seat + tail
    patch(m,Surf([sym([(.082,.135,.80),(.078,.14,.85),(0,.14,.862)]),sym([(.138,.25,.785),(.122,.25,.825),(0,.25,.833)]),sym([(.160,.42,.79),(.138,.42,.828),(0,.42,.833)]),sym([(.150,.51,.825),(.125,.515,.868),(0,.52,.88)])]),'Seat',22,26,.03,flip=False)
    TS=Surf([[(.095,.10,.62),(.122,.10,.71),(.115,.11,.80)],[(.115,.31,.67),(.158,.31,.745),(.150,.31,.80)],[(.118,.52,.765),(.168,.52,.83),(.146,.52,.888)],[(.098,.72,.85),(.138,.72,.902),(.118,.72,.948)],[(.058,.89,.922),(.086,.89,.955),(.070,.89,.985)],[(.012,1.0,.985),(.022,1.0,1.0),(.014,1.0,1.012)]])
    patch(m,TS,'Paint',44,14,.007,True,flip=False,hole=lambda u,v:.46<u<.66 and .34<v<.62);patch(m,TS,'Paint2',34,3,.005,True,flip=False,rect=((.05,.70),(.92,.66),(.92,.92),(.05,.94)),off=.004)
    patch(m,Surf([sym([(.146,.51,.872),(.085,.51,.925),(0,.51,.938)]),sym([(.130,.64,.922),(.073,.64,.972),(0,.64,.985)]),sym([(.100,.80,.962),(.055,.80,1.002),(0,.80,1.012)]),sym([(.016,1.0,1.008),(.009,1.0,1.016),(0,1.0,1.018)])]),'Paint',26,22,.007,flip=False)
    patch(m,Surf([sym([(.095,.12,.63),(.05,.12,.61),(0,.12,.605)]),sym([(.118,.50,.765),(.06,.50,.74),(0,.50,.735)]),sym([(.012,1.0,.985),(.006,1.0,.98),(0,1.0,.98)])]),'Black',16,10,.004)
    m.box((0,.985,.985),(.10,.022,.022),'TailLight',.006,.2,TR(0,0,0));
    for s in(-1,1):m.box((s*.10,.90,.90),(.07,.018,.018),'Signal',.005,.2);m.box((s*.055,.90,.905),(.05,.01,.01),'Black',.002)
    # mudguard arm behind the tail
    tube(m,[(0,.86,.93),(0,.98,.86),(0,1.06,.73)],.012,'Black',k=10);m.box((0,1.065,.70),(.15,.006,.10),'Carbon',.004,.2,TR(0,1.065,.70)@RX(-.35)@TR(0,-1.065,-.70))
    # twin exhausts under the tail
    for s in(-1,1):
        tube(m,[(s*.05,-.18,.30),(s*.085,.05,.25),(s*.10,.26,.36),(s*.085,.40,.62),(s*.068,.50,.745)],.024,'Header',k=30);a=Vector((s*.068,.47,.722));b=Vector((s*.070,.945,.90))
        m.cyl(a,a.lerp(b,.12),.030,'Metal',.052,28);m.cyl(a.lerp(b,.12),a.lerp(b,.90),.052,'Can',.052,28,t=.2);m.cyl(a.lerp(b,.90),b,.054,'Carbon',.048,28);m.cyl(b,b+(b-a)*.018,.044,'Metal',.040,28);m.cyl(b+(b-a)*.012,b+(b-a)*.0195,.033,'Black',n=24)
        for t_ in(.30,.68):m.cyl(a.lerp(b,t_),a.lerp(b,t_+.02),.0545,'Metal',n=28)
    for i in range(4):x=-.09+.06*i;tube(m,[(x,-.235,.44),(x*1.05,-.31,.36),(x*.9,-.25,.24),(x*.5,-.12,.22)],.0165,'Header',k=16)
    # engine / frame
    m.box((0,.0,.38),(.27,.36,.24),'Engine',.03,.3,seg=2);m.box((0,-.13,.52),(.30,.20,.20),'Engine',.02,.3,TR(0,-.13,.52)@RX(-.45)@TR(0,.13,-.52));m.box((0,.14,.50),(.22,.16,.16),'Engine',.03,.3,seg=2)
    for k in range(7):m.box((0,-.13,.52),(.315,.215,.006),'Metal',.001,.3,TR(0,-.13,.52)@RX(-.45)@TR(0,.13,-.52+(-.075+.025*k)))
    for s in(-1,1):
        for y,z,r in((-.05,.35,.085),(.13,.39,.068),(.05,.50,.04)):
            m.cyl((s*.13,y,z),(s*.172,y,z),r,'Engine',r*.93,32);m.cyl((s*.172,y,z),(s*.178,y,z),r*.62,'Gold' if r>.06 else 'Metal',n=28)
            for i in range(6):a=2*pi*i/6;m.cyl((s*.168,y+r*.80*cos(a),z+r*.80*sin(a)),(s*.177,y+r*.80*cos(a),z+r*.80*sin(a)),.006,'Metal',n=6)
        V=[(s*.055,-.42,.90),(s*.13,-.22,.77),(s*.155,.0,.66),(s*.14,.17,.52),(s*.13,.20,.40)];tube(m,V,.036,'Frame',n=10,k=24,flat=.45,r1=.042)
        tube(m,[(s*.10,.12,.72),(s*.09,.40,.78),(s*.05,.80,.93)],.014,'Frame',k=12)
        tube(m,[(s*.105,.19,.45),(s*.135,.40,.43),(s*.138,.58,.36),(s*.135,.72,.325)],.042,'Frame',n=12,k=22,flat=.42,r1=.026);m.cyl((s*.118,.70,.325),(s*.155,.70,.325),.020,'Metal',n=16);m.cyl((s*.155,.70,.325),(s*.163,.70,.325),.026,'Accent',n=24)
        # rearsets
        x,y,z=PEG;m.box((s*.165,.29,.47),(.014,.13,.15),'Metal',.006,.2,TR(s*.165,.29,.47)@RX(.5)@TR(-s*.165,-.29,-.47));m.cyl((s*.17,y,z),(s*(x+.055),y,z),.0125,'Metal',.011,14);m.cyl((s*(x-.045),y,z),(s*(x+.05),y,z),.0155,'Rubber',n=10,smooth=False);m.box((s*.178,.40,.46),(.008,.10,.09),'Carbon',.02,.2)
        tube(m,[(s*.18,.33,.415),(s*.20,.24,.40),(s*.20,.17,.41)],.007,'Metal',k=8);m.cyl((s*.19,.17,.41),(s*.235,.17,.41),.008,'Rubber',n=8)
    m.cyl((-.13,.20,.45),(.13,.20,.45),.022,'Metal',n=20)
    # rear shock
    a,b=Vector((0,.20,.68)),Vector((0,.30,.42));m.cyl(a,b,.014,'Metal',n=12);n=90;tube(m,[tuple(a.lerp(b,.1+.8*i/n)+Vector((.030*cos(i*.45),.030*sin(i*.45)*.9,.030*sin(i*.45)*.43))) for i in range(0,n+1,2)],.0065,'Accent',n=8,k=180)
    # chain
    x=.105;c0,r0=(.17,.44),.036;c1,r1=(.70,.325),.098;P=[]
    ang=math.atan2(c1[1]-c0[1],c1[0]-c0[0]);d=math.hypot(c1[0]-c0[0],c1[1]-c0[1]);be=math.asin((r1-r0)/d)
    for i in range(13):a=ang+pi/2+be+(pi-2*be)*i/12;P.append((x,c0[0]+r0*cos(a),c0[1]+r0*sin(a)))
    for i in range(25):a=ang-pi/2-be+(pi+2*be)*i/24;P.append((x,c1[0]+r1*cos(a),c1[1]+r1*sin(a)))
    P.append(P[0])
    for p,q in zip(P,P[1:]):
        v=Vector(q)-Vector(p);k=max(1,round(v.length/.016))
        for i in range(k):m.box((0,0,0),(.011,.012,.013),'Chain',.002,.1,TR(*(Vector(p).lerp(Vector(q),(i+.5)/k)))@RX(math.atan2(v.z,v.y)))
    # radiator, hugger, mirrors
    m.box((0,-.36,.50),(.30,.03,.30),'Radiator',.006,.12,TR(0,-.36,.50)@RX(-.3)@TR(0,.36,-.50))
    HG=Surf([[(-.085,.70+.36*cos(a),.325+.36*sin(a)),(-.10,.70+.375*cos(a),.325+.375*sin(a)),(0,.70+.385*cos(a),.325+.385*sin(a)),(.10,.70+.375*cos(a),.325+.375*sin(a)),(.085,.70+.36*cos(a),.325+.36*sin(a))] for a in np.linspace(1.25,2.75,7)]);patch(m,HG,'Carbon',24,12,.005,flip=False)
    for s in(-1,1):tube(m,[(s*.16,-.70,.95),(s*.235,-.67,1.01),(s*.30,-.645,1.035)],.0085,'Black',k=8);m.ball((s*.335,-.645,1.045),.05,'Paint',22,12,(1.1,.45,.62));m.ball((s*.335,-.631,1.045),.045,'Metal',20,10,(1.08,.30,.58))
def steer(m):
    ax=Vector(FA)-Vector(HEAD);ax.normalize();H=Vector(HEAD);A=Vector(FA)
    for s in(-1,1):
        o=Vector((s*.104,0,0));t=H+o+ax*-.03;b=A+o;m.cyl(t,t.lerp(b,.60),.0285,'Gold',n=24);m.cyl(t.lerp(b,.55),b+ax*.0,.0215,'Metal',n=20);m.cyl(t.lerp(b,.58),t.lerp(b,.62),.031,'Black',n=24);m.cyl(t.lerp(b,.84),b+ax*.035,.030,'Black',.028,20);m.cyl(b+Vector((-s*.028,0,0)),b+Vector((s*.034,0,0)),.024,'Metal',n=18);m.cyl(t-ax*.008,t,.022,'Accent',n=18)
        c=A+Vector((s*.082,.135,.075));m.box(tuple(c),(.034,.055,.115),'Accent',.012,.2,TR(*c)@RX(.5)@TR(*-c),seg=2)
        g=Vector((s*GRIP[0],GRIP[1],GRIP[2]));r=Vector((s*.118,-.435,.915));d=(g-r).normalized();m.cyl(r,g+d*.075,.0115,'Black',n=14);m.cyl(g-d*.068,g+d*.068,.0178,'Rubber',n=18,t=.03);m.cyl(g+d*.068,g+d*.092,.0185,'Accent',.015,18);m.cyl(g-d*.075,g-d*.066,.024,'Black',n=18);m.cyl(r-Vector((0,0,.03)),r+Vector((0,0,.02)),.036,'Black',n=20)
        k=g-d*.085;tube(m,[tuple(k+Vector((0,-.012,0))),tuple(k+Vector((s*.03,-.05,-.006))),tuple(g+d*.03+Vector((0,-.062,-.012))),tuple(g+d*.075+Vector((0,-.055,-.012)))],.0055,'Metal',k=14,n=8,flat=1.5);m.box(tuple(k),(.034,.034,.034),'Black',.008,.1);m.cyl(k+Vector((0,-.03,.01)),k+Vector((0,-.03,.045)),.013,'Black',n=14)
    for z in(0,.60*.28):p=H+ax*(z-.012);m.box(tuple(p),(.27,.075,.026),'Frame',.012,.2,TR(*p)@RX(-.46)@TR(*-p),seg=2)
    m.cyl(H-ax*.03,H+ax*.20,.026,'Frame',n=20)
    FF=Surf([[(-.074,FA[1]+.325*cos(a),FA[2]+.325*sin(a)),(-.078,FA[1]+.350*cos(a),FA[2]+.350*sin(a)),(0,FA[1]+.368*cos(a),FA[2]+.368*sin(a)),(.078,FA[1]+.350*cos(a),FA[2]+.350*sin(a)),(.074,FA[1]+.325*cos(a),FA[2]+.325*sin(a))] for a in np.linspace(.25,2.45,9)]);patch(m,FF,'Paint',34,14,.005,flip=False)
    for s in(-1,1):m.box((s*.088,-.665,.50),(.018,.10,.15),'Paint2',.02,.2,TR(s*.088,-.665,.50)@RX(-.46)@TR(-s*.088,.665,-.50),seg=2)
def stand(m):
    # pivot at (.13,.12,.30): drawn folded out to the left
    tube(m,[(.13,.12,.30),(.21,.13,.15),(.262,.14,.012)],.0115,'Metal',k=8);m.box((.270,.14,.008),(.075,.06,.012),'Metal',.004,.2);m.box((.13,.12,.30),(.04,.05,.05),'Metal',.008,.2)
PARTS={}
def parts():
    P={}
    for n,f,piv in(('Body',body,(0,0,0)),('Steer',steer,(0,0,0)),('Stand',stand,(0,0,0))):m=MB();f(m);P[n]=m
    m=MB();wheel(m,.305,.125,False);P['FrontWheel']=m;m=MB();wheel(m,.325,.205,True);P['RearWheel']=m
    m=MB();flames(m,.305,.125);P['FrontFlame']=m;m=MB();flames(m,.325,.205);P['RearFlame']=m
    out={}
    for n,m in P.items():
        me=m.mesh('Bike_'+n);
        import bmesh
        bm=bmesh.new();bm.from_mesh(me);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00004);bm.to_mesh(me);bm.free();me.set_sharp_from_angle(angle=math.radians(38));me['slots']=m.slots;out[n]=me
    return out
