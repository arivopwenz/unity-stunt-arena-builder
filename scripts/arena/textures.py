import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, map_coordinates
rng=np.random.default_rng(7)
T='tex/'
BF='/usr/share/fonts/truetype/google-fonts/Poppins-Bold.ttf'
def save(n,a,alpha=None):
    a=np.clip(a,0,1)
    if a.ndim==2:a=np.repeat(a[...,None],3,2)
    if alpha is not None:a=np.dstack([a,np.clip(alpha,0,1)])
    Image.fromarray((a*255+.5).astype(np.uint8)).save(T+n+'.png')
def normal(n,h,s):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*s; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*s
    N=np.dstack([-dx,dy,np.ones_like(h)]);N/=np.linalg.norm(N,axis=2,keepdims=True);save(n,N*.5+.5)
def noise(N,beta,seed=0,lo=1):
    r=np.random.default_rng(seed);f=np.fft.fftfreq(N)*N
    k=np.hypot(*np.meshgrid(f,f));k[0,0]=1
    sp=np.fft.fft2(r.normal(size=(N,N)))*np.where(k>=lo,k**(-beta),0);sp[0,0]=0
    a=np.fft.ifft2(sp).real;a-=a.mean();return a/a.std()
N=1024
y,x=np.mgrid[0:N,0:N]/N
grime=noise(N,1.6,1);fine=noise(N,.6,2,30)
def grid(n,w,soft=1.2):
    fx=np.abs(((x*n+.5)%1)-.5)/n*N;fy=np.abs(((y*n+.5)%1)-.5)/n*N
    d=np.minimum(fx,fy);return np.clip((d-w)/soft,0,1)
def bolts(n,off,r):
    X=(x*n)%1/n*N;Y=(y*n)%1/n*N;P=N/n;h=np.zeros_like(x)
    for a in(off,P-off):
        for b in(off,P-off):h=np.maximum(h,np.clip((r-np.hypot(X-a,Y-b))/2,0,1))
    return h
# deck: painted steel panels
g=grid(4,2.5);b=bolts(4,17,6)
sub=grid(8,.8)*.35+.65
pid=((x*4).astype(int)*3+(y*4).astype(int)*5)%7/7
save('T_Deck_A',(.90+.022*grime+.012*fine+.035*(pid-.5))*(.55+.45*g)*(.93+.07*sub)-.10*np.clip(gaussian_filter(b,3)-b,0,1)+.04*b)
normal('T_Deck_N',g*1.0+sub*.35+b*.9+.012*gaussian_filter(fine,1),1.6)
# plastic / smooth
save('T_Plastic_A',.95+.012*grime);normal('T_Plastic_N',gaussian_filter(fine,2,mode='wrap')*.1+grime*.05,.6)
# perforated
n=8;hx=(x*n)%1;hy=(y*n)%1
def hole(X,Y):return np.hypot(X-.5,Y-.5)
d=np.minimum(hole(hx,hy),hole((hx+.5)%1,(hy+.5)%1))*N/n
al=np.clip((d-29)/1.5+.5,0,1)
rim=np.clip(1-np.abs(d-34)/5,0,1)
save('T_Perf_A',.88+.02*grime+.12*rim,al);normal('T_Perf_N',gaussian_filter(rim,1.2),2.5)
# curb (v = 1 per tile -> 2 stripes)
s=np.clip((np.abs(((y+.25)%1)-.5)-.25)*N/2+.5,0,1)[...,None]
for nm,c in(('Red',(.86,.03,.04)),('Blue',(.03,.25,.85))):
    save('T_Curb%s_A'%nm,(s*np.array([.95,.95,.95])+(1-s)*np.array(c))*(1+.02*grime[...,None]))
# hazard
s=np.clip((np.abs(((x*4+y*4)%1)-.5)-.25)*N/8+.5,0,1)[...,None]
save('T_Hazard_A',(s*np.array([1,.78,.02])+(1-s)*np.array([.06,.06,.07]))*(1+.02*grime[...,None]))
# checker
c=((x*8).astype(int)+(y*8).astype(int))%2
save('T_Checker_A',(.05+.90*c)*(1+.02*grime))
# rainbow bands along u
cols=np.array([[.93,.07,.10],[1,.42,.02],[1,.83,.03],[.10,.75,.18],[.02,.62,.95],[.13,.20,.85],[.60,.12,.85]])
i=np.minimum((x*7).astype(int),6);e=np.abs(((x*7+.5)%1)-.5)*N/7
save('T_Rainbow_A',cols[i]*np.clip(.6+e/8,.6,1)[...,None]*(1+.02*grime[...,None]))
# asphalt
a=noise(N,.35,5,20);save('T_Asphalt_A',.24+.035*a+.02*grime);normal('T_Asphalt_N',gaussian_filter(a,1,mode='wrap'),.35)
# concrete
save('T_Concrete_A',.72+.045*grime+.02*fine-.18*(1-grid(2,1.5)));normal('T_Concrete_N',grid(2,1.5)+.05*fine,1)
# corrugated
h=np.clip(np.sin(x*2*np.pi*16)*1.6,-1,1);save('T_Corrugated_A',.86+.07*h+.03*grime);normal('T_Corrugated_N',h,5)
# wood
gr=map_coordinates(noise(N,1.1,9),[(y*N*.04)%N,(x*N*1.0+6*gaussian_filter(grime,20,mode='wrap'))%N],order=1,mode='wrap')
pl=np.abs(((x*4+.5)%1)-.5)*N/4;w=.62+.10*gr
save('T_Wood_A',np.dstack([w,w*.68,w*.42])*np.clip(.4+pl/6,.4,1)[...,None]);normal('T_Wood_N',np.clip(pl/5,0,1)+.12*gr,2)
# glass block
e=np.minimum(np.minimum(x,1-x),np.minimum(y,1-y));r=np.clip((.06-e)*60,0,1)
save('T_Glass_A',np.ones_like(x),.42+.5*r+.10*np.clip(1-np.abs(x-y-.12)*14,0,1))
# rubber tyres
save('T_Rubber_A',.10+.01*grime)
# facade
for k,(base,win) in enumerate([((.86,.80,.70),(.16,.25,.34)),((.75,.42,.30),(.15,.2,.26)),((.88,.90,.92),(.12,.30,.42)),((.55,.62,.68),(.10,.22,.32))]):
    im=np.ones((N,N,3))*np.array(base);im*=(1+.03*grime)[...,None]
    fx=(x*8)%1;fy=(y*8)%1;m=(fx>.22)&(fx<.78)&(fy>.2)&(fy<.8);fr=(fx>.18)&(fx<.82)&(fy>.16)&(fy<.84)
    v=rng.random((8,8))[(y*8).astype(int),(x*8).astype(int)]
    im[fr]=np.array(base)*.62;im[m]=(np.array(win)*(.6+v[...,None]*1.3)+.12*(1-fy[...,None]))[m]
    im[m&(np.abs(fx-.5)<.02)]=np.array(base)*.7;im[(fy>.95)]*=.8
    save('T_Facade%d_A'%k,im)
# decals ------------------------------------------------------------
yy,xx=np.mgrid[0:N,0:N];R=np.hypot(xx-N/2+.5,yy-N/2+.5)/(N/2)
def ring(cs):
    im=np.zeros((N,N,3));k=np.minimum((R*len(cs)).astype(int),len(cs)-1);im=np.array(cs)[k];return gaussian_filter(im,(.8,.8,0))
A=np.clip((.985-R)*N/3,0,1)
W=(.96,.96,.96)
save('D_BullseyeBlue',ring([(.95,.1,.1),W,(.05,.35,.9),W,(.05,.35,.9)]),A)
save('D_BullseyeRed',ring([(1,.8,.05),W,(.9,.06,.08),W,(.9,.06,.08)]),A)
def draw(fn,name,w=N,h=N,bg=(0,0,0,0)):
    im=Image.new('RGBA',(w*2,h*2),bg);fn(ImageDraw.Draw(im),w*2,h*2);im.resize((w,h),Image.LANCZOS).save(T+name+'.png')
def txt(d,s,W,H,sz,fill,stroke=0,sf=None,dy=0):
    d.text((W/2,H/2+dy),s,font=ImageFont.truetype(BF,sz),anchor='mm',fill=fill,stroke_width=stroke,stroke_fill=sf)
def heli(d,W_,H):
    d.ellipse((20,20,W_-20,H-20),fill=(20,60,190,255));d.ellipse((70,70,W_-70,H-70),fill=(255,255,255,255));d.ellipse((120,120,W_-120,H-120),fill=(235,40,130,255))
    for q in((560,460,760,1590),(1290,460,1490,1590),(700,930,1350,1120)):d.rectangle(q,fill='white')
draw(heli,'D_Helipad')
def chev(d,W_,H):
    for k in range(3):
        y0=120+k*580;d.polygon([(200,y0+500),(W_/2,y0),(W_-200,y0+500),(W_-200,y0+760),(W_/2,y0+260),(200,y0+760)],fill=(255,255,255,255))
draw(chev,'D_Chevron')
def ban(col,t):
    def f(d,W_,H):
        d.rectangle((0,0,W_,H),fill=col);n=32;s=W_/n
        for i in range(n):
            for j in range(2):
                q=(255,255,255) if (i+j)%2 else (15,15,20)
                d.rectangle((i*s,j*s,i*s+s,j*s+s),fill=q);d.rectangle((i*s,H-2*s+j*s,i*s+s,H-s+j*s),fill=q)
        txt(d,t,W_,H,480,'white',16,(10,15,40))
    return f
draw(ban((235,50,20,255),'START'),'T_BannerStart',2048,512,(0,0,0,255));draw(ban((20,70,215,255),'FINISH'),'T_BannerFinish',2048,512,(0,0,0,255))
def slot(d,W_,H):
    d.rounded_rectangle((60,60,W_-60,H-60),120,outline='white',width=60)
draw(slot,'D_Slot')
def num(d,W_,H):
    for i in range(8):
        X=(i%4)*W_/4;Y=(i//4)*H/2;d.text((X+W_/8,Y+H/4),str(i+1),font=ImageFont.truetype(BF,430),anchor='mm',fill='white')
draw(num,'D_Numbers')
# soccer ball equirect
H,Wd=512,1024;v,u=np.mgrid[0:H,0:Wd];th=(v+.5)/H*np.pi;ph=(u+.5)/Wd*2*np.pi
D=np.stack([np.sin(th)*np.cos(ph),np.sin(th)*np.sin(ph),np.cos(th)],-1)
g=(1+5**.5)/2;ico=np.array([p for a in(-1,1) for b in(-g,g) for p in((0,a,b),(a,b,0),(b,0,a))]);ico/=np.linalg.norm(ico[0])
fc=[]
import itertools
for t in itertools.combinations(range(12),3):
    if all(ico[a]@ico[b]>.4 for a,b in itertools.combinations(t,2)):c=ico[list(t)].sum(0);fc.append(c/np.linalg.norm(c))
C=np.vstack([ico*1.0,np.array(fc)*1.0]);w=np.r_[np.full(12,-.021),np.zeros(20)]
S=D@C.T+w;o=np.sort(S,-1);seam=np.clip((o[...,-1]-o[...,-2])/.012,0,1);blk=S.argmax(-1)<12
save('T_Soccer_A',np.where(blk,.05,.95)*(.25+.75*seam))
# water normal
a=noise(N,1.55,21,3);b=noise(N,1.9,22,2);normal('T_Water_N',a*.5+b*.6,3.2)
save('T_Foam_A',np.clip(noise(N,.9,31,5)*.4+.35,0,1))
# sky panorama
H,Wd=2048,4096;v,u=np.mgrid[0:H,0:Wd].astype(np.float32);el=(.5-(v+.5)/H)*np.pi;az=(u+.5)/Wd*2*np.pi
e=np.clip(el/(np.pi/2),0,1)[...,None]
sky=np.array([.62,.80,.95])*(1-e**.42)+np.array([.06,.27,.68])*e**.42
sky=np.where(el[...,None]<0,np.array([.50,.70,.84]),sky)
n1=noise(2048,1.75,41,2);n2=noise(2048,1.15,42,12)
def cl(sc,ox,oy,h=1.):
    r=h/np.maximum(np.sin(np.maximum(el,.012))+.10,.02)
    X=(np.cos(az)*np.cos(el)*r*sc+ox)%2048;Y=(np.sin(az)*np.cos(el)*r*sc+oy)%2048
    return map_coordinates(n1,[Y,X],order=1,mode='wrap')+.33*map_coordinates(n2,[Y,X],order=1,mode='wrap')
d0=cl(210,100,300);d1=cl(210,100+14*np.cos(.9),300+14*np.sin(.9))
den=np.clip((d0-.62)/.75,0,1);den=den*den*(3-2*den);fade=np.clip(el/.10,0,1)
lit=np.clip(.86+.30*(d0-d1),.62,1.0);col=lit[...,None]*np.array([1,1,1])+(1-lit[...,None])*np.array([.55,.66,.80])
al=(den*fade*.93)[...,None];sky=sky*(1-al)+col*al
Image.fromarray((np.clip(sky,0,1)*255).astype(np.uint8)).save(T+'T_Sky.png')
