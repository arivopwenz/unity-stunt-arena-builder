import numpy as np,cv2
from scipy.ndimage import map_coordinates,gaussian_filter
W,H=4096,2048;R=np.random.default_rng(7)
def noise(n,b,s,lo):
    r=np.random.default_rng(s);f=np.fft.fftfreq(n)*n;k=np.hypot(f[:,None],f[None]);a=np.where(k<lo,0,np.maximum(k,1)**-b)
    x=np.fft.ifft2(a*np.exp(2j*np.pi*r.random((n,n)))).real;return ((x-x.mean())/x.std()).astype(np.float32)
n1=noise(2048,1.9,41,3);n2=noise(2048,1.35,42,24)
v,u=np.mgrid[0:H,0:W].astype(np.float32);el=(.5-(v+.5)/H)*np.pi;az=(.5-(u+.5)/W)*2*np.pi   # sama dengan Skybox/Panoramic
D=np.stack([np.cos(el)*np.cos(az),np.sin(el),np.cos(el)*np.sin(az)],-1)
S=np.array([-.52,.69,-.50]);S/=np.linalg.norm(S);mu=(D@S).astype(np.float32)
e=np.clip(D[...,1],0,1)[...,None]
zen=np.array([.045,.17,.52]);hor=np.array([.50,.72,.95])
sky=hor*(1-e**.45)+zen*e**.45
g=np.clip(mu,0,1)[...,None];warm=np.array([1.,.9,.72])
sky=sky+warm*(.35*g**8+.9*g**64+3.*g**700)
sky=np.where(D[...,1:2]<0,hor*.55*np.clip(1+D[...,1:2]*1.2,.25,1),sky)
h=1/np.maximum(D[...,1]+.09,.03);X=D[...,0]*h*230+200;Y=D[...,2]*h*230+900
def dens(ox,oy):
    a=map_coordinates(n1,[(Y+oy)%2048,(X+ox)%2048],order=1,mode='wrap');b=map_coordinates(n2,[(Y+oy)*1.0%2048,(X+ox)%2048],order=1,mode='wrap')
    t=np.clip((a+.34*b-.55)/1.0,0,1.6);return t
d=dens(0,0);L=S[[0,2]]/np.hypot(S[0],S[2]);sh=0
for k in range(1,9): sh=sh+dens(L[0]*k*7,L[1]*k*7)*(1.15-k*.1)
T=np.exp(-.42*sh);fade=np.clip((el-.02)/.13,0,1);al=(1-np.exp(-3.4*d))*fade
ph=.75+2.6*np.clip(mu,0,1)**14*np.exp(-1.6*d)
col=(T*ph)[...,None]*np.array([1.75,1.66,1.52])+(.42+.18*np.exp(-d))[...,None]*np.array([.62,.75,.95])
hz=np.exp(-np.clip(el,0,1)*6)[...,None]*.55;col=col*(1-hz)+hor*hz
sky=sky*(1-al[...,None])+col*al[...,None]
sun=np.clip((mu-np.cos(.0125))/(np.cos(.0095)-np.cos(.0125)),0,1)[...,None];sky=sky+sun*(1-al[...,None])*warm*260
sky=np.maximum(sky,0).astype(np.float32)
cv2.imwrite('U/Assets/StuntGrafik/Textures/Sky_HDR.hdr',sky[...,::-1])
w=np.cos(el)[...,None];c=np.minimum(sky,6)
for n,m in(('sky',el>.35),('eq',abs(el)<.35),('gnd',el<-.35)):print(n,(c*w*m[...,None]).sum((0,1))/(w*m[...,None]).sum())
def aces(x):return np.clip(x*(2.51*x+.03)/(x*(2.43*x+.59)+.14),0,1)**(1/2.2)
p=aces(sky*.75);cv2.imwrite('sky_prev.jpg',cv2.resize((p[...,::-1]*255).astype(np.uint8),(1600,800),interpolation=cv2.INTER_AREA))
# normal mikro
q=noise(1024,1.2,5,16)*.6+gaussian_filter(R.random((1024,1024)),(0.6,9),mode='wrap')*8;gx=np.roll(q,-1,1)-np.roll(q,1,1);gy=np.roll(q,-1,0)-np.roll(q,1,0)
N=np.stack([-gx*.10,gy*.10,np.ones_like(q)],-1);N/=np.linalg.norm(N,axis=-1,keepdims=True)
cv2.imwrite('U/Assets/StuntGrafik/Textures/T_Micro_N.png',((N*.5+.5)*255).astype(np.uint8)[...,::-1])
yy,xx=np.mgrid[-1:1:128j,-1:1:128j];a=np.clip(1-np.hypot(xx,yy),0,1)**2;cv2.imwrite('U/Assets/StuntGrafik/Textures/T_Soft.png',np.dstack([np.full((128,128,3),255.),a*255]).astype(np.uint8))
