# Langit, lantai, aspal, tepi, dan medan tiap tema. Jalankan di latar belakang: beberapa menit.
# python tekstur.py [sky_neon sky_lava ... permukaan medan]  ->  keluar/Tekstur/<Tema>/*.jpg
import numpy as np, math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from numba import njit, prange
from scipy.ndimage import gaussian_filter
rs=np.random.RandomState(3); PERM=np.concatenate([rs.permutation(256)]*3).astype(np.int32)
@njit(parallel=True,fastmath=True,cache=True)
def nois3(x,y,z,P,per):
    n=x.size; o=np.empty(n,np.float32)
    for i in prange(n):
        xi=math.floor(x[i]); yi=math.floor(y[i]); zi=math.floor(z[i]); fx=x[i]-xi; fy=y[i]-yi; fz=z[i]-zi
        u=fx*fx*fx*(fx*(fx*6-15)+10); v=fy*fy*fy*(fy*(fy*6-15)+10); w=fz*fz*fz*(fz*(fz*6-15)+10); t=0.
        for a in range(2):
            for b in range(2):
                for c in range(2):
                    X=int(xi)+a; Y=int(yi)+b; Z=int(zi)+c
                    if per>0: X%=per; Y%=per
                    h=P[P[P[X&255]+(Y&255)]+(Z&255)]&15
                    gx=fx-a; gy=fy-b; gz=fz-c; p=gx if h<8 else gy; q=gy if h<4 else (gx if h==12 or h==14 else gz)
                    g=(p if h&1==0 else -p)+(q if h&2==0 else -q)
                    t+=g*(u if a else 1-u)*(v if b else 1-v)*(w if c else 1-w)
        o[i]=t
    return o
def fbm(X,Y,Z,okt=6,gain=.5,per=0,punggung=False):
    s=X.shape; x=X.ravel().astype(np.float32);y=Y.ravel().astype(np.float32);z=Z.ravel().astype(np.float32); t=np.zeros(x.size,np.float32);a=1.;f=1;n=0
    for o in range(okt):
        v=nois3(x*f,y*f,z*f+o*17.3,PERM,per*f); v=1-np.abs(v)*2 if punggung else v; t+=a*v; n+=a; a*=gain; f*=2
    return (t/n).reshape(s)
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def L(a,b,t): return a+(b-a)*t[...,None]
C=lambda h: np.array([int(h[i:i+2],16)/255 for i in(0,2,4)],np.float32)
def simpan(a,p,q=90): os.makedirs(os.path.dirname(p),exist_ok=True); Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(p,quality=q)
W,H=4096,2048
def bola():
    u=(np.arange(W)+.5)/W*2*np.pi; v=(0.5-(np.arange(H)+.5)/H)*np.pi; U,V=np.meshgrid(u,v); return np.cos(V)*np.cos(U),np.sin(V),np.cos(V)*np.sin(U),U,V
X,Y,Z,U,V=bola()
def bintang(a,n,seed,maks=1.,warna=None):
    r=np.random.RandomState(seed); 
    for i in range(n):
        v=math.asin(r.uniform(-.2 if warna is None else -1,1)); y=int((.5-v/np.pi)*H); x=r.randint(0,W); k=r.rand()**6*maks; c=np.array([1,.9+.1*r.rand(),.8+.2*r.rand()]) if r.rand()<.5 else np.array([.75,.85,1]); s=1 if k<.35 else 2 if k<.75 else 3; lx=max(1,int(s/max(.25,math.cos(v))))
        a[max(0,y-s//2):y+(s+1)//2, max(0,x-lx//2):x+(lx+1)//2]+=c*(.35+k)
def arah(az,el): return np.array([math.cos(el)*math.cos(az),math.sin(el),math.cos(el)*math.sin(az)])
def sudut(d): return np.arccos(np.clip(X*d[0]+Y*d[1]+Z*d[2],-1,1))
def gunung(tinggi,frek,seed,okt=6): # siluet: tinggi sudut tiap azimut
    u=(np.arange(W)+.5)/W*2*np.pi; n=fbm(np.cos(u)*frek,np.sin(u)*frek,np.full(W,seed*1.),okt,.52,punggung=True); return (n-n.min())/(n.max()-n.min())*tinggi
K='keluar/Tekstur/'
def planet(a,d,r,f,tepi=None):
    """gambar cakram berbayang pada arah d"""
    s=sudut(d); m=s<r*1.02; up=np.array([0,1,0.]); e1=np.cross(up,d); e1/=np.linalg.norm(e1); e2=np.cross(d,e1)
    px=(X*e1[0]+Y*e1[1]+Z*e1[2])/math.sin(r); py=(X*e2[0]+Y*e2[1]+Z*e2[2])/math.sin(r); q=np.sqrt(np.clip(1-px**2-py**2,0,1)); col=f(px,py,q); al=ss(r*1.004,r*.99,s)
    a[:]=a*(1-al[...,None])+col*al[...,None]
    if tepi is not None: a+=tepi*(np.exp(-np.clip(s-r,0,9)/(r*.16))*(s>r*.99)*.55)[...,None]
    return s,px,py
# ------------------------------------------------------------ langit
def sky_neon():
    t=np.clip(V/(np.pi/2),0,1); a=L(C('3b0f63'),C('05051c'),t**.45); a+=C('ff2f9e')*(.55*np.exp(-np.clip(V,0,9)/.16))[...,None]; a+=C('18b6ff')*(.28*np.exp(-np.clip(V,0,9)/.07)*(1+np.sin(U*2+1)))[...,None]
    bintang(a,2600,1); n=fbm(X*2.2,Y*5,Z*2.2,7); aw=ss(.02,.42,n)*ss(.02,.25,V)*(1-ss(.9,1.4,V)); w=L(C('2a0d55'),C('c4308f'),np.clip(.5+fbm(X*3,Y*7+1,Z*3,5)*1.4,0,1)*np.exp(-np.clip(V,0,9)*1.4)); a=a*(1-.75*aw[...,None])+w*(.75*aw)[...,None]
    d=arah(1.35,.42)
    def f(px,py,q): k=.62+.38*q; c=fbm(px*3+5,py*3,q*3,6); z=np.clip(.62+c*.9,0,1); return L(C('5a5fd6'),C('ffd7f6'),z)*(k*1.05)[...,None]
    s,px,py=planet(a,d,.20,f,C('b78bff')); rr=np.hypot(px,py*3.2+px*.5); cin=(ss(1.35,1.4,rr)*ss(1.95,1.9,rr))*(.6+.4*np.sin(rr*50)); dep=~((np.hypot(px,py)<1)&(py>-px*.15)); a+=C('3ce0ff')*(cin*dep*.7*(s<.5))[...,None]
    # siluet kota menyala
    r=np.random.RandomState(8)
    for lap,(hm,c,cw) in enumerate([(.15,C('1b0b3c'),.55),(.10,C('0b0722'),1.)]):
        x=0
        while x<W:
            w=r.randint(18,64); h=int((.25+.75*r.rand()**2)*hm/np.pi*H); y=H//2-h; a[y:H//2+6,x:x+w]=c*(1 if lap else .9)
            for yy in range(y+4,H//2-2,7):
                for xx in range(x+3,min(W,x+w)-3,6):
                    if r.rand()<.42: a[yy:yy+3,xx:xx+2]=[C('ffd27a'),C('5ff2ff'),C('ff5fc4'),C('ffffff')][r.randint(4)]*cw*(.5+.5*r.rand())
            if r.rand()<.3: a[y-1:y+1,x:x+w]=C('39f3ff') if r.rand()<.5 else C('ff3fb4')
            x+=w+r.randint(0,10)
    a[H//2+4:]=C('12062c'); simpan(a,K+'Neon/Langit.jpg',88)
def sky_lava():
    t=np.clip(V/(np.pi/2),0,1); a=L(C('b8340c'),C('1a0a0c'),t**.42); a+=C('ff9a2a')*(.55*np.exp(-np.clip(V,0,9)/.09))[...,None]
    n=fbm(X*1.7,Y*4.2,Z*1.7,7); n2=fbm(X*1.7+.06,Y*4.2+.16,Z*1.7+.03,7); aw=ss(-.16,.26,n); sinar=np.clip((n-n2)*3.4+.35,0,1); w=L(C('1d1012'),C('ff6a1c'),sinar*np.exp(-np.clip(V,0,9)*1.5)); w=w*.75+.06*C('ffb07a'); a=a*(1-.88*aw[...,None])+w*(.88*aw)[...,None]
    d=arah(3.9,.33); s=sudut(d); a+=C('ffcf7a')*(1.2*ss(.075,.066,s)+.35*np.exp(-s/.13))[...,None]
    for lap,(t0,fr,c) in enumerate([(.20,2.2,C('4a1a12')),(.12,3.3,C('1c0c0c'))]):
        g=gunung(t0,fr,lap+3); m=ss(0,.0025,g[None]-V)*(V>-.03); a=a*(1-m[...,None])+c*m[...,None]
        if lap==0:
            for az in(.8,2.4,4.7,5.7):
                dx=(U-az+np.pi)%(2*np.pi)-np.pi; h=.235; lb=.012+.33*np.clip((h-V)/h,0,1)**1.35; k=ss(0,.004,lb-np.abs(dx))*(V<h)*(V>-.02); a=a*(1-k[...,None])+C('351310')*k[...,None]
                al=np.exp(-((dx-.02*np.sin(V*60+az))/(.004+.01*np.clip(1-V/h,0,1)))**2)*(V<h)*(V>0); a+=C('ff7a1a')*(al*1.1)[...,None]; gl=np.exp(-((dx/.1)**2+((V-h)/.07)**2)); a+=C('ff6a10')*(gl*.9)[...,None]
                as_=ss(-.2,.3,fbm(X*5+az,Y*5,Z*5,6)+.45-np.abs(dx-.35*(V-h)*(V>h))/(.03+.45*np.clip(V-h,0,9)))*(V>h-.01)*np.exp(-np.clip(V-h,0,9)*2.2); a=a*(1-.85*as_[...,None])+L(C('2a1618'),C('b04418'),np.exp(-np.clip(V-h,0,9)*9))*(.85*as_)[...,None]
    a[V<-.02]=C('5a1a0a'); simpan(a,K+'Lava/Langit.jpg',88)
def sky_es():
    t=np.clip(V/(np.pi/2),0,1); a=L(C('ffd9c9'),C('7fa9ea'),ss(0,.42,t)); a=a*(1-ss(.3,1,t)[...,None])+C('3a5fc0')*ss(.3,1,t)[...,None]
    a+=C('ffb3c8')*(.22*np.exp(-np.clip(V,0,9)/.12))[...,None]; b=np.zeros_like(a); bintang(b,1100,5,.8); a+=b*(ss(.5,1.1,V)*.7)[...,None]
    for j,(az0,el0,c1,c2,am) in enumerate([(0,.62,'22ff8a','6a3bff',.10),(1.9,.85,'2affc0','ff4fd0',.12),(4,.72,'3dff7a','c04bff',.11)]):
        pusat=el0+am*np.sin(U*3+j*2)+.06*np.sin(U*7+j)+.10*fbm(np.cos(U)*2+j,np.sin(U)*2,V*0+j,4); h=V-pusat; tir=.55+.9*fbm(np.cos(U)*26,np.sin(U)*26,V*.6+j,3); k=np.where(h>0,np.exp(-h/.30),np.exp(h/.018))*np.clip(tir,0,1.4)*(.55+.45*np.sin(U*2+j*2)); a+=L(C(c1),C(c2),np.clip(h/.42,0,1))*(np.clip(k,0,1)*.46)[...,None]-C('3a5fc0')*(np.clip(k,0,1)*.20)[...,None]
    n=fbm(X*1.5,Y*9,Z*1.5,7); aw=ss(.08,.42,n)*ss(.03,.1,V)*(1-ss(.35,.6,V)); a=a*(1-.6*aw[...,None])+C('ffffff')*(.6*aw)[...,None]
    d=arah(3.9,.28); s=sudut(d); a+=C('fff2d0')*(1.1*ss(.05,.042,s)+.5*np.exp(-s/.16))[...,None]
    for lap,(t0,fr,c,c2) in enumerate([(.22,1.9,C('b7cdf2'),C('ffffff')),(.14,3.1,C('86a9dd'),C('f4faff'))]):
        g=gunung(t0,fr,lap+6); m=ss(0,.002,g[None]-V)*(V>-.03); tp=np.clip((V/np.maximum(g[None],1e-3)-.35)/.3+fbm(X*26,Y*26,Z*26,4)*1.3,0,1); a=a*(1-m[...,None])+L(c,c2,tp)*m[...,None]
    a[V<-.02]=C('d3e6fb'); simpan(a,K+'Es/Langit.jpg',90)
def sky_permen():
    t=np.clip(V/(np.pi/2),0,1); a=L(C('ffe3ec'),C('8fd8ff'),ss(0,.5,t)); a=a*(1-ss(.35,1,t)[...,None])+C('7fb0ff')*ss(.35,1,t)[...,None]
    s=sudut(arah(1.2,-.12)); pal=['ff6b81','ffab5e','ffe873','86ef9a','6fcdf7','a78bfa']
    for i,c in enumerate(pal): r=.92-i*.034; k=ss(r-.019,r-.010,s)*ss(r+.019,r+.010,s); a=a*(1-.62*k[...,None])+C(c)*(.62*k)[...,None]
    r=np.random.RandomState(12); al=np.zeros((H,W),np.float32); sh=np.zeros((H,W),np.float32)
    for g in range(40):
        az=r.rand()*6.28; el=r.uniform(.06,.62)**1.1; sz=r.uniform(.07,.23)*(1.2-el); dk=np.zeros((H,W),np.float32)
        for k in range(9):
            o=(k-4)/4; cx=az+o*sz*1.9/math.cos(el); rr=sz*(1-.55*abs(o))*r.uniform(.75,1.1); cy=el+rr*.45
            dx=((U-cx+np.pi)%(2*np.pi)-np.pi)*np.cos(V); dd=np.hypot(dx,V-cy)/rr; e=ss(1.,.9,dd+.0); e*=ss(el-.006,el+.006,V); nl=np.clip(1-dd,0,1)**.5*.4+np.clip((V-cy)/rr*.5+.55,0,1)*.6; up=e>dk; sh=np.where(e>.5,np.maximum(sh*(al<.5),nl),sh); dk=np.maximum(dk,e)
        al=np.maximum(al,dk)
    al=gaussian_filter(al,1.6); sh=gaussian_filter(sh,5); aw=L(C('ffb3d4'),C('ffffff'),np.clip(sh*1.25,0,1)); a=a*(1-al[...,None])+aw*al[...,None]
    d=arah(3.9,.75); q=sudut(d); a+=C('fff3c4')*(1.*ss(.06,.052,q)+.3*np.exp(-q/.2))[...,None]
    for lap,(t0,fr,c,ct) in enumerate([(.13,1.1,C('b6e6c8'),C('ffffff')),(.085,1.7,C('ffb6cf'),C('ffffff'))]):
        u=(np.arange(W)+.5)/W*2*np.pi; g=fbm(np.cos(u)*fr*2,np.sin(u)*fr*2,np.full(W,lap+2.),2,.4); g=(g-g.min())/(g.max()-g.min())*t0+.012; m=ss(0,.002,g[None]-V)*(V>-.03); bl=((np.sin(U*(40-lap*10)+V*50)>.2)*.25); a=a*(1-m[...,None])+L(c,ct,bl)*m[...,None]
    a[V<-.02]=C('ffd3e2'); simpan(a,K+'Permen/Langit.jpg',90)
def sky_galaksi():
    a=np.zeros((H,W,3),np.float32)+C('04040f'); bintang(a,9000,2,1,1)
    nb=arah(1.1,.5); pita=X*.25+Y*.85+Z*.46; gal=np.exp(-(pita/.2)**2)
    wx=fbm(X*2,Y*2,Z*2,5); n1=fbm(X*2.4+wx,Y*2.4,Z*2.4+wx,8); n2=fbm(X*3+4+wx,Y*3,Z*3,8); n3=fbm(X*5,Y*5+3,Z*5,7,punggung=True)
    for c,m in((C('7a2bd6'),ss(-.1,.5,n1)*.85),(C('ff3f8e'),ss(.05,.5,n2)*.7),(C('17c7d4'),ss(.12,.5,n1*.5-n2*.7)*.75),(C('ff9a3d'),ss(.25,.55,n2+n1*.5)*.8)): a+=c*(m*(.28+.9*gal))[...,None]
    a*=(1-.55*ss(.72,.95,n3)*gal)[...,None]; b=np.zeros_like(a); bintang(b,16000,9,.5,1); a+=b*gal[...,None]; a+=C('ffe3c0')*(gal**4*.12)[...,None]
    def gas(px,py,q): l=np.clip(px*-.55+py*.45+q*.72,0,1)**.8; bd=fbm(px*.6+2,py*7+.35*fbm(px*3,py*3,q*3,4),q*.6,5); c=L(C('c9683a'),C('ffe0ae'),np.clip(.5+bd*1.5,0,1)); return c*(.05+1.05*l)[...,None]
    d=arah(2.55,.36); s,px,py=planet(a,d,.30,gas,C('ffb070')); rr=np.hypot(px*.94+py*.34,(py*.94-px*.34)*4.2); k=(ss(1.3,1.34,rr)*ss(2.15,2.1,rr))*(.55+.45*np.sin(rr*34+np.sin(rr*90)))*(1-.9*((rr>1.72)&(rr<1.78))); dep=~((np.hypot(px,py)<1)&((py*.94-px*.34)>0)); k=k*dep*(s<1); a=a*(1-.8*k[...,None])+C('f3d6ae')*(k*.85)[...,None]
    def biru(px,py,q): l=np.clip(px*-.55+py*.45+q*.72,0,1)**.8; la=ss(.02,.1,fbm(px*1.8,py*1.8,q*1.8+3,7)); aw=ss(.1,.4,fbm(px*2.5,py*4,q*2.5+8,7)); c=L(C('1454c4'),C('3fae6a'),la); c=c*(1-aw[...,None])+aw[...,None]; return c*(.04+1.1*l)[...,None]
    planet(a,arah(5.5,.22),.13,biru,C('6fc3ff'))
    def merah(px,py,q): l=np.clip(px*-.55+py*.45+q*.72,0,1); return L(C('5b2a78'),C('e08bd0'),np.clip(.5+fbm(px*3,py*3,q*3+5,7)*1.3,0,1))*(.05+1.05*l)[...,None]
    planet(a,arah(.25,.62),.07,merah,C('d08bff')); simpan(a,K+'Galaksi/Langit.jpg',90)
# ------------------------------------------------------------ permukaan (1024, berulang)
N=1024; gx,gy=np.meshgrid((np.arange(N)+.5)/N,(np.arange(N)+.5)/N)
def tn(f,okt=5,z=0,p=False,g=.5): return fbm(gx*f,gy*f,np.zeros_like(gx)+z,okt,g,f,p)
def voro(k,seed):
    r=np.random.RandomState(seed); P=(np.stack(np.meshgrid(np.arange(k),np.arange(k)),-1).reshape(-1,2)+r.rand(k*k,2))/k; d1=np.full((N,N),9.);d2=np.full((N,N),9.);idx=np.zeros((N,N),int)
    for i,p in enumerate(P):
        dx=np.abs(gx-p[0]);dx=np.minimum(dx,1-dx);dy=np.abs(gy-p[1]);dy=np.minimum(dy,1-dy);d=np.hypot(dx,dy); m=d<d1; d2=np.where(m,d1,np.minimum(d2,d)); idx=np.where(m,i,idx); d1=np.where(m,d,d1)
    return d1*k,d2*k,idx
def normal(h,k):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k; n=np.stack([-dx,dy,np.ones_like(h)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); return n*.5+.5
def abu(h): return np.repeat(h[...,None],3,-1)
def petak(k): # jarak ke garis petak
    fx=np.abs((gx*k)%1-.5); fy=np.abs((gy*k)%1-.5); return .5-np.maximum(fx,fy)
def belang(c1,c2,k=8,d=0): m=((gx*k+gy*d)%1)<.5; return np.where(m[...,None],c1,c2)
def permukaan():
    # NEON: panel gelap dengan garis sirkuit
    g=petak(4); n=tn(6,5); h=.80+.10*n-.35*(g<.012); simpan(abu(np.clip(h,0,1)),K+'Neon/Lantai_A.jpg'); ln=np.exp(-((g-.0)/.010)**2)+.7*np.exp(-((g-.085)/.004)**2)
    r=np.random.RandomState(4); im=Image.new('L',(N,N)); dr=ImageDraw.Draw(im)
    for i in range(34):
        x,y=r.randint(0,16)*64+32,r.randint(0,16)*64+32
        for k in range(r.randint(2,5)): dx,dy=[(1,0),(0,1),(-1,0),(0,-1)][r.randint(4)]; l=r.randint(1,3)*64; dr.line([x,y,x+dx*l,y+dy*l],fill=150,width=5); x+=dx*l;y+=dy*l
        dr.ellipse([x-9,y-9,x+9,y+9],fill=255)
    sir=np.asarray(im)/255.*(g>.1); em=np.clip(ln+.55*sir,0,1); simpan(abu(em),K+'Neon/Lantai_E.jpg'); simpan(normal(-.5*(g<.012)+.15*n,3),K+'Neon/Lantai_N.png')
    simpan(abu(np.clip(.16+.05*tn(16,5),0,1)),K+'Neon/Aspal_A.jpg'); simpan(abu(np.clip(np.exp(-((petak(2))/.007)**2)+.6*(np.abs(gx-.5)<.006)*((gy*8)%1<.6),0,1)),K+'Neon/Aspal_E.jpg')
    c=[C(x) for x in('ff1f8f','b52bff','5a3bff','1f8bff','17e8ff','18ffb0','f4ff3a')]; i=np.clip((gx*7).astype(int),0,6); pal=np.array(c)[i]; gar=np.abs((gx*7)%1-.5)>.46; ch=(((gy*6+np.abs(((gx*7)%1)-.5)*1.2)%1)<.16); simpan(pal*(.16+.9*gar+.55*ch)[...,None],K+'Neon/Pelangi_A.jpg')
    b=((gy*4)%1)<.5; simpan(np.where(b[...,None],C('12122a'),C('ff2fa0')),K+'Neon/Tepi1_A.jpg'); simpan(np.where(b[...,None],C('12122a'),C('1fe3ff')),K+'Neon/Tepi2_A.jpg')
    r=np.random.RandomState(6); q=np.zeros((N,N,3),np.float32)+C('0a0a1e')
    for y in range(32):
        for x in range(16):
            if r.rand()<.58: q[y*32+7:y*32+25,x*64+8:x*64+56]=[C('ffcf7a'),C('fff0c8'),C('4fe9ff'),C('ff63c0'),C('9b7bff')][r.choice(5,p=[.34,.2,.22,.12,.12])]*(.35+.65*r.rand())
    simpan(q,K+'Neon/Jendela.jpg')
    for nm,c1,c2,tx in(('Layar','1020a0','18e0ff','STUNT'),('Layar2','a0104a','ffb01f','HERO')):
        m=L(C(c1),C(c2),gy)*(.75+.25*((gy*64)%1<.5))[...,None]; im=Image.fromarray((np.clip(m,0,1)*255).astype(np.uint8)); dr=ImageDraw.Draw(im); F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',230); w=dr.textlength(tx,font=F); dr.text(((N-w)/2,360),tx,font=F,fill=(255,255,255)); [dr.polygon([(80+k*130,760),(160+k*130,830),(80+k*130,900),(120+k*130,830)],fill=(255,255,255)) for k in range(7)]; im.save(K+f'Neon/{nm}.jpg',quality=90)
    # LAVA: lempeng basal, retakan menyala
    d1,d2,ix=voro(5,2); wr=.10*tn(8,4,3); e=d2-d1+wr; ret=np.exp(-(np.clip(e,0,9)/.055)**2); n=tn(8,6); acak=np.random.RandomState(1).rand(25)[ix]; h=np.clip(.62+.22*n+.18*acak-.5*ret,0,1); simpan(abu(h),K+'Lava/Lantai_A.jpg'); hs=ss(-.1,.35,tn(3,3,9)+.1); em=ret*hs; simpan(np.clip(C('ff5a10')*(em*1.2)[...,None]+C('ffd060')*(em**5)[...,None],0,1),K+'Lava/Lantai_E.jpg'); simpan(normal(gaussian_filter(h,1.2,mode='wrap')*1.0-ret*.5,7),K+'Lava/Lantai_N.png')
    d1,d2,_=voro(9,7); e=d2-d1+.1*tn(10,4); re=np.exp(-(np.clip(e,0,9)/.05)**2)*ss(0,.3,tn(3,3,2)); simpan(abu(np.clip(.15+.09*tn(20,5)-.05*re,0,1))*C('ffe3d6'),K+'Lava/Aspal_A.jpg'); simpan(C('ff4a0c')*re[...,None],K+'Lava/Aspal_E.jpg')
    c=[C(x) for x in('3a0a06','8a1606','d23a08','ff7a12','ffc33a','ff7a12','8a1606')]; w=np.clip(gx*7+.35*tn(7,4),0,6.99).astype(int); simpan(np.array(c)[w]*(.82+.3*tn(12,5))[...,None],K+'Lava/Pelangi_A.jpg')
    simpan(np.where(b[...,None],C('1a1414'),C('ff6a10'))*(.9+.3*tn(14,4))[...,None],K+'Lava/Tepi1_A.jpg'); simpan(np.where(b[...,None],C('241a18'),C('c8140c'))*(.9+.3*tn(14,4))[...,None],K+'Lava/Tepi2_A.jpg')
    # ES: bongkah es dengan retakan putih dan salju
    d1,d2,ix=voro(4,5); e=d2-d1+.05*tn(9,4); ret=np.exp(-(np.clip(e,0,9)/.03)**2); hal=ss(.55,.9,tn(5,6,4,True)); sj=ss(.05,.35,tn(4,5,6)); h=np.clip(.78+.10*tn(6,5)+.05*np.random.RandomState(2).rand(16)[ix]+.25*ret-.06*hal+.18*sj,0,1); simpan(abu(h),K+'Es/Lantai_A.jpg'); simpan(normal(gaussian_filter(sj*.6-ret*.3+.25*tn(10,5),1.5,mode='wrap'),5),K+'Es/Lantai_N.png')
    k=ss(.0,.35,tn(4,6,1)); simpan(L(C('6f9fd0'),C('f2f8ff'),k)*(.93+.14*tn(24,4))[...,None],K+'Es/Aspal_A.jpg')
    c=[C(x) for x in('6b5bff','4f8dff','45c6ff','7ff0ff','d8fbff','b9c6ff','d79bff')]; simpan(np.array(c)[i]*(.90+.25*tn(6,6,3))[...,None]+(.25*ss(.72,.95,tn(6,6,8,True)))[...,None],K+'Es/Pelangi_A.jpg')
    simpan(np.where(b[...,None],C('ffffff'),C('2f8fe8')),K+'Es/Tepi1_A.jpg'); simpan(np.where(b[...,None],C('ffffff'),C('8a6bff')),K+'Es/Tepi2_A.jpg')
    # PERMEN: wafer, meses, permen belang
    g=petak(8); wf=np.clip(.94-.20*np.exp(-(g/.035)**2)+.05*tn(8,4),0,1); im=Image.new('RGB',(N,N),(0,0,0)); ms=Image.new('L',(N,N)); dr=ImageDraw.Draw(im); dm=ImageDraw.Draw(ms); r=np.random.RandomState(5)
    for q in range(260):
        x,y,an=r.randint(0,N),r.randint(0,N),r.rand()*3.14; l=15; cc=[(255,70,110),(80,200,255),(255,215,60),(140,235,130),(190,120,255),(255,255,255)][r.randint(6)]
        for ox in(-N,0,N):
            for oy in(-N,0,N): p=[x+ox-l*math.cos(an),y+oy-l*math.sin(an),x+ox+l*math.cos(an),y+oy+l*math.sin(an)]; dr.line(p,fill=cc,width=9); dm.line(p,fill=255,width=9)
    im=np.asarray(im)/255.; ms=np.asarray(ms.filter(ImageFilter.GaussianBlur(.8)))[...,None]/255.; simpan(abu(wf)*(1-ms)+im*ms,K+'Permen/Lantai_A.jpg'); simpan(normal(gaussian_filter(-.6*np.exp(-(g/.035)**2)+ms[...,0]*.5,1.2,mode='wrap'),4),K+'Permen/Lantai_N.png')
    sw=(np.sin(gx*2*np.pi*3+1.2*np.sin(gy*2*np.pi*2))>0); ck=C('5b3018')*(1+.22*tn(12,5))[...,None]; simpan(ck*(1-ms*.9)+im*ms*.9,K+'Permen/Aspal_A.jpg')
    c=[C(x) for x in('ff8fa3','ffc48c','fff2a8','b8f2b0','a5e3ff','c9b6ff','ffb3e6')]; simpan(np.array(c)[i]*(1-.12*(np.abs((gx*7)%1-.5)>.47))[...,None],K+'Permen/Pelangi_A.jpg')
    bl=((gx*2+gy*4)%1<.5); simpan(np.where(bl[...,None],C('ffffff'),C('ff2f55')),K+'Permen/Tepi1_A.jpg'); simpan(np.where(bl[...,None],C('ffffff'),C('35c3ff')),K+'Permen/Tepi2_A.jpg')
    simpan(np.where((((gx+gy)*8%1<.1)|((gx-gy)*8%1<.1))[...,None],C('a8692c'),C('e9b565'))*(.95+.1*tn(10,4))[...,None],K+'Permen/Wafel.jpg')
    # GALAKSI: panel lambung kapal
    im=Image.new('L',(N,N),210); dr=ImageDraw.Draw(im); em=Image.new('L',(N,N)); de=ImageDraw.Draw(em); r=np.random.RandomState(11)
    def bagi(x,y,w,h,k):
        if k==0 or min(w,h)<90: 
            dr.rectangle([x,y,x+w-1,y+h-1],fill=int(r.uniform(175,238)),outline=70,width=3)
            for px,py in((x+11,y+11),(x+w-12,y+11),(x+11,y+h-12),(x+w-12,y+h-12)): dr.ellipse([px-3,py-3,px+3,py+3],fill=120)
            if r.rand()<.3: [dr.line([x+24,y+h*q/7,x+w-24,y+h*q/7],fill=105,width=4) for q in range(2,6)]
            if r.rand()<.34: de.rectangle([x+20,y+h-28,x+w-20,y+h-21],fill=255)
            return
        if w>h*r.uniform(.6,1.5): a=int(w*r.choice([.34,.5,.62])); bagi(x,y,a,h,k-1); bagi(x+a,y,w-a,h,k-1)
        else: a=int(h*r.choice([.34,.5,.62])); bagi(x,y,w,a,k-1); bagi(x,y+a,w,h-a,k-1)
    bagi(0,0,N,N,5); h=np.asarray(im)/255.; simpan(abu(np.clip(h*(1+.10*tn(10,5)),0,1)),K+'Galaksi/Lantai_A.jpg'); simpan(abu(np.asarray(em)/255.),K+'Galaksi/Lantai_E.jpg'); simpan(normal(gaussian_filter(h,1.,mode='wrap'),2.2),K+'Galaksi/Lantai_N.png')
    g=petak(3); simpan(abu(np.clip(.22+.04*tn(16,4)-.08*(g<.02),0,1))*C('dfe6ff'),K+'Galaksi/Aspal_A.jpg'); ch=((gy*4+np.abs(gx-.5)*3)%1<.14)*(np.abs(gx-.5)<.2); simpan(abu(ch*.9),K+'Galaksi/Aspal_E.jpg')
    c=[C(x) for x in('1b1464','3a1fa8','7a2bd6','d63bb8','ff7a59','ffc24a','2be0d0')]; st=np.random.RandomState(3).rand(N,N)>.9975; simpan(np.array(c)[i]*(.72+.7*tn(5,6,2))[...,None]+(gaussian_filter(st.astype(float),.9)*4)[...,None],K+'Galaksi/Pelangi_A.jpg')
    simpan(np.where(b[...,None],C('e9edf5'),C('ff7a1a')),K+'Galaksi/Tepi1_A.jpg'); simpan(np.where(b[...,None],C('e9edf5'),C('2b49ff')),K+'Galaksi/Tepi2_A.jpg')
    for nm,c1,c2,f in(('PlanetA','b5552a','ffd9a0',1),('PlanetB','1a4fb8','d8f3ff',0),('PlanetC','4a1f78','f09ae0',1)): t=np.clip(.5+1.3*(fbm(gx*2,gy*(9 if f else 3)+.3*tn(4,4),np.zeros_like(gx)+ord(nm[-1]),7)),0,1); simpan(L(C(c1),C(c2),t),K+f'Galaksi/{nm}.jpg')
    g=petak(8); simpan(np.where((g<.05)[...,None],C('9fb4d8'),L(C('0b1c66'),C('2343b8'),gy*8%1)),K+'Galaksi/PanelSurya.jpg')
    # detail patung (dipakai triplanar)
    n=tn(5,7); d1,d2,_=voro(4,9); e=d2-d1+.16*tn(7,5); rt=np.exp(-(np.clip(e,0,9)/.06)**2); simpan(abu(np.clip(.5+.5*n-.35*rt,0,1)),K+'Lava/Patung_A.jpg'); simpan(np.clip(C('ff5510')*(rt*1.1)[...,None]+C('ffd060')*(rt**6)[...,None],0,1),K+'Lava/Patung_E.jpg')
    rt=ss(.80,.97,tn(5,7,3,True)); simpan(np.clip(abu(.66+.25*tn(4,6,2))+rt[...,None]*.5,0,1),K+'Es/Patung_A.jpg')
def medan():
    T=np.asarray(Image.open(os.environ.get('MEDAN','../../unity/StuntArena/Textures/T_Terrain.jpg')).resize((3072,3072),Image.LANCZOS),np.float32)/255.; l=T@np.array([.3,.59,.11],np.float32); hij=np.clip((T[...,1]-(T[...,0]+T[...,2])/2)*5,0,1); pas=ss(.55,.75,l)*ss(.1,.25,T[...,0]-T[...,2])
    n=3072; yy,xx=np.meshgrid((np.arange(n)+.5)/n,(np.arange(n)+.5)/n,indexing='ij'); f=lambda k,z,p=False: fbm(xx*k,yy*k,np.zeros_like(xx)+z,6,.5,0,p)
    ld=np.clip((l-.12)/.6,0,1)
    g=np.minimum(np.abs((xx*128)%1-.5),np.abs((yy*128)%1-.5)); gr=np.exp(-((g)/.035)**2); a=L(C('0a0820'),C('33206a'),ld**1.2); a+=(C('19c8ff')*.5)*(gr*ss(.3,.8,f(7,1)+.55))[...,None]+(C('ff2f9e')*.45)*(gr*ss(.45,.8,f(5,4)+.3))[...,None]; simpan(a,K+'Neon/Medan.jpg',86)
    r=f(40,2,True); al=ss(.84,.93,r)*ss(.38,.62,f(6,3)+.5); a=L(C('120c0c'),C('5a4640'),ld**1.3); a=a*(1-al[...,None])+np.clip(C('ff5a12')*1.1,0,1)*al[...,None]; simpan(a,K+'Lava/Medan.jpg',86)
    a=L(C('7f9cc4'),C('ffffff'),np.clip(ld*1.5+.25*hij+.1*f(30,5),0,1)); simpan(a,K+'Es/Medan.jpg',86)
    bl=((xx*90+2*f(12,1))%1)<.5; a=L(C('ff9fc4'),C('fff0f5'),np.clip(ld*1.2+.1*f(20,1),0,1)); mt=L(C('9fe8c6'),C('d8ffe9'),np.clip(ld+.2,0,1)); a=a*(1-hij[...,None])+mt*hij[...,None]; a=a*(1-.10*bl[...,None]); simpan(a,K+'Permen/Medan.jpg',86)
if __name__=='__main__':
    for f in (sys.argv[1:] or ['sky_neon','sky_lava','sky_es','sky_permen','sky_galaksi','permukaan','medan']): globals()[f](); print(f,flush=True)
    th=['Neon','Lava','Es','Permen','Galaksi']; im=Image.new('RGB',(2048,1024*2+0))
    for i,t in enumerate(th):
        p=K+t+'/Langit.jpg'
        if os.path.exists(p): im.paste(Image.open(p).resize((1024,512)),((i%2)*1024,(i//2)*512))
    im.save('pratinjau_langit.jpg',quality=82)
