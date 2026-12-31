# suara raksasa dan teriakan pendek sintetis (sumber glotal + formant), bukan rekaman siapa pun
import numpy as np,os
from scipy.io import wavfile
from scipy.signal import lfilter,butter,sosfilt
SR=44100
def res(x,f,b):
    r=np.exp(-np.pi*b/SR);w=2*np.pi*f/SR;return lfilter([1-2*r*np.cos(w)+r*r],[1,-2*r*np.cos(w),r*r],x)
def simpan(n,o,ruang=.22,pk=.92,ekor=.6):
    d=int(.083*SR);q=np.concatenate([o,np.zeros(int(SR*ekor))])
    for i,a in((1,ruang),(2.3,ruang*.6),(3.9,ruang*.35),(6.1,ruang*.2)):
        k=int(i*d);m=min(len(o),len(q)-k);q[k:k+m]+=a*o[:m]
    q=q/abs(q).max()*pk;os.makedirs('sfx',exist_ok=True);wavfile.write(f'sfx/{n}.wav',SR,(q*32767).astype('<i2'));print(n,round(len(q)/SR,2),'rms',round(float(np.sqrt((q**2).mean())),3))
def suara(f,dur,seed,formant,napas,serak,sub=0.,geram=0.):
    """f: fungsi pitch(u). formant: [(titik awal,tengah,akhir),lebar,gain]"""
    R=np.random.default_rng(seed);t=np.arange(int(SR*dur))/SR;u=t/dur
    jit=np.interp(t,np.linspace(0,dur,max(4,int(dur*70))),R.standard_normal(max(4,int(dur*70))))
    F=f(u)*(1+.022*jit*(1+2*serak));ph=np.cumsum(F)/SR;p=ph%1
    g=np.where(p<.58,np.sin(np.pi*p/.58)**2,0);s=np.diff(g,prepend=0);s/=abs(s).max()
    amp=1+serak*.7*np.interp(t,np.linspace(0,dur,int(dur*95)),R.standard_normal(int(dur*95)))
    s=s*amp
    if sub:s+=sub*np.interp((ph/2)%1,[0,.3,.6,1],[1,-.2,-1,1])*.6+sub*.6*np.interp((ph/3)%1,[0,.5,1],[1,-1,1])*.4
    if geram:s*=1-geram*(.5+.5*np.sign(np.sin(2*np.pi*(27+5*jit)*t)))*.7
    s+=R.standard_normal(len(t))*napas*(.4+g)
    o=np.zeros_like(s);B=256;n=len(s)//B+1
    for (a,b,c),bw,A in formant:
        # formant bergerak: campur tiga filter tetap
        w=np.interp(u,[0,.5,1],[0,1,2]);k=A
        o+=k*(res(s,a,bw)*np.clip(1-w,0,1)+res(s,b,bw)*np.clip(1-abs(w-1),0,1)+res(s,c,bw)*np.clip(w-1,0,1))
    return o,t,u
def env(t,dur,a,r):return np.clip(t/a,0,1)**.7*np.clip((dur-t)/r,0,1)**1.3
def roar(n,f0,k,dur,seed,puncak,napas,serak,sub,geram,hp,drive,layer=0):
    f=lambda u:f0*(.72+.55*np.exp(-((u-.22)/.20)**2)+puncak*np.exp(-((u-.4)/.18)**2)-.28*np.clip(u-.6,0,1))
    fm=[((420*k,760*k,430*k),110,1.),((900*k,1250*k,820*k),150,.8),((2300*k,2700*k,2200*k),260,.40),((3400*k,3600*k,3300*k),350,.25)]
    o,t,u=suara(f,dur,seed,fm,napas,serak,sub,geram);o/=abs(o).max()
    if layer:
        o2,_,_=suara(lambda u:f(u)*layer,dur,seed+9,[((x*1.35,y*1.4,z*1.3),b,a) for (x,y,z),b,a in fm],napas*1.6,serak,0,geram*.6);o=o+.55*o2/abs(o2).max()
    R=np.random.default_rng(seed+3);b=sosfilt(butter(2,[45,170],'band',fs=SR,output='sos'),R.standard_normal(len(t)));b/=abs(b).max()
    o=np.tanh(o*drive)*env(t,dur,.10,dur*.38)+.38*b*env(t,dur,.05,dur*.5)
    o=sosfilt(butter(2,hp,'high',fs=SR,output='sos'),o);simpan(n,o,.32,.95,1.0)
roar('Roar_Karakter2',88,.80,2.5,1,.35,.05,.42,.55,.35,38,3.2)
roar('Roar_Karakter6',74,.74,2.7,5,.22,.04,.34,.65,.25,34,2.8)
roar('Roar_Karakter7',118,1.02,2.6,8,.75,.12,.65,.45,.55,60,3.6,layer=2.52)
A=lambda k:[((700*k,820*k,640*k),95,1.),((1180*k,1260*k,1050*k),120,.78),((2550*k,2700*k,2450*k),180,.42),((3500*k,3600*k,3400*k),240,.26)]
O=lambda k:[((520*k,640*k,430*k),90,1.),((900*k,1080*k,780*k),110,.8),((2450*k,2500*k,2350*k),180,.32)]
E_=lambda k:[((560*k,740*k,500*k),90,1.),((1750*k,1500*k,1300*k),130,.75),((2600*k,2650*k,2500*k),190,.45)]
def orang(n,f0,k,dur,seed,bentuk,fm,serak):
    o,t,u=suara(lambda u:f0*bentuk(u),dur,seed,fm(k),.055,serak);o=np.tanh(o/abs(o).max()*2.4)*env(t,dur,.02,dur*.45)
    simpan(n,sosfilt(butter(2,90,'high',fs=SR,output='sos'),o),.16,.9,.45)
naik=lambda u:.95+.75*np.exp(-((u-.22)/.2)**2)-.35*np.clip(u-.4,0,1)
turun=lambda u:1.55-.85*u**.8
pekik=lambda u:1.2+.6*np.exp(-((u-.35)/.28)**2)+.06*np.sin(u*38)
goyang=lambda u:1.3+.28*np.sin(u*20)*np.clip(u*3,0,1)-.4*u
hentak=lambda u:1.35*np.exp(-u*1.3)+.25
for i,(f0,k,d,b,fm,s) in enumerate([(175,1.,.95,naik,A,.12),(150,.95,.55,hentak,O,.2),(215,1.06,1.15,pekik,A,.16),(135,.9,.8,turun,A,.22),(190,1.02,1.3,goyang,A,.14),(160,.97,.6,naik,E_,.18),(125,.88,.9,hentak,A,.26),(205,1.04,.7,turun,O,.14)],1):orang(f'Kaget_{i}',f0,k,d,20+i,b,fm,s)
