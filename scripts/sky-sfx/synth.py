import numpy as np
from scipy.io import wavfile
from scipy.signal import butter,sosfilt
SR=44100;R=np.random.default_rng(11)
def T(d):return np.arange(int(SR*d))/SR
def save(n,x,pk=.9,fade=True):
    x=np.asarray(x,float);x=x-x.mean()
    if fade:
        k=min(200,len(x)//8);x[:k]*=np.linspace(0,1,k);k2=min(2200,len(x)//4);x[-k2:]*=np.linspace(1,0,k2)
    x=x/abs(x).max()*pk;wavfile.write(f'A/Audio/{n}.wav',SR,(x*32767).astype(np.int16))
def bp(x,lo,hi,o=2):
    if lo<=0:s=butter(o,hi,'low',fs=SR,output='sos')
    elif hi>=SR/2:s=butter(o,lo,'high',fs=SR,output='sos')
    else:s=butter(o,[lo,hi],'band',fs=SR,output='sos')
    return sosfilt(s,x)
def cnoise(n,f):   # noise berulang mulus; f(freq)->gain
    F=np.fft.rfftfreq(n,1/SR);X=np.fft.rfft(R.standard_normal(n))*f(F);x=np.fft.irfft(X,n);return x/x.std()
def g(F,c,w):return np.exp(-(np.log2(np.maximum(F,1)/c)/w)**2)
def sweep(a,b,t,c=1.):f=a*(b/a)**((t/t[-1])**c);return np.sin(2*np.pi*np.cumsum(f)/SR)
# ---- mesin 4 silinder: pulsa pembakaran -> resonansi knalpot (melingkar, loop mulus)
def engine(fire,res,noise,drive,d=2.):
    n=int(SR*d);cyc=int(round(fire/4*d));ph=np.arange(n)*cyc*4/n;x=np.zeros(n)
    k=np.floor(ph).astype(int);fr=ph-k;amp=np.array([1,.86,.95,.80])[k%4]*(1+.05*R.standard_normal(cyc*4+1)[k])
    x=amp*(np.exp(-fr*7)*np.sin(2*np.pi*fr*1.15)-.35*np.exp(-fr*3)*np.sin(2*np.pi*fr*2.3))
    x+=noise*cnoise(n,lambda F:g(F,2200,1.4))*np.exp(-fr*5)*.25
    F=np.fft.rfftfreq(n,1/SR);H=sum(a*g(F,c,w) for c,w,a in res)+.12;x=np.fft.irfft(np.fft.rfft(x)*H,n);x/=x.std()
    return np.tanh(x*drive)+.25*np.tanh(x*drive*3)
save('Mesin_Idle',engine(52,[(95,.6,1.4),(210,.5,1.),(640,.6,.4)],.8,.7),.8,False)
save('Mesin_Rendah',engine(120,[(150,.7,1.3),(420,.6,1.),(1300,.7,.5)],.9,.9),.85,False)
save('Mesin_Tinggi',engine(330,[(330,.7,1.1),(900,.7,1.1),(2600,.8,.7)],1.1,1.1),.85,False)
t=T(1.5);s=bp(R.standard_normal(len(t)),300,2500)*(np.sin(2*np.pi*13*t)>0)*(t<.55)*.5;s+=np.sin(2*np.pi*210*t)*(t<.55)*.12
r=np.clip((t-.5)/.12,0,1)*np.exp(-np.clip(t-.75,0,9)*2.6);f=40+170*np.exp(-((t-.72)/.18)**2);p=np.cumsum(f)/SR;fr=p%1
save('Mesin_Nyala',s+np.tanh(3*bp(np.exp(-fr*6)*np.sin(2*np.pi*fr*1.2),60,1800))*r*1.6)
# ---- gerak
t=T(1.3);e=np.clip(t/.07,0,1)*np.exp(-np.clip(t-.12,0,9)*3.2);n=R.standard_normal(len(t))
w=sum(bp(n,lo,lo*2.4)*np.exp(-((t-.12-i*.09)/.22)**2) for i,lo in enumerate((3200,1800,900,450)))
save('Boost',e*(1.1*w/abs(w).max()+.45*sweep(170,880,t,.5)+.22*sweep(340,1760,t,.5))+.7*np.sin(2*np.pi*np.cumsum(38+70*np.exp(-t*9))/SR)*np.exp(-t*4))
n=int(SR*2);x=cnoise(n,lambda F:g(F,1500,.5)+.8*g(F,2700,.25));ph=np.arange(n)/n
save('Ban_Decit',x*(1+.5*np.sin(2*np.pi*ph*46)+.3*np.sin(2*np.pi*ph*61))+.8*np.sin(2*np.pi*ph*1840+2*np.sin(2*np.pi*ph*14)),.6,False)
t=T(.6);save('Mendarat',1.2*np.sin(2*np.pi*np.cumsum(45+85*np.exp(-t*28))/SR)*np.exp(-t*9)+.5*bp(R.standard_normal(len(t)),200,1800)*np.exp(-t*26)+.25*np.sin(2*np.pi*310*t)*np.exp(-t*30))
t=T(1.6);x=bp(R.standard_normal(len(t)),80,6000)*np.exp(-t*8)*1.2+np.sin(2*np.pi*np.cumsum(40+90*np.exp(-t*20))/SR)*np.exp(-t*7)
for i in range(16):
    f=R.uniform(420,5200);a=R.uniform(0,.35);u=np.clip(t-a,0,9);x+=.22*np.sin(2*np.pi*f*u)*np.exp(-u*R.uniform(6,16))*(t>a)
save('Tabrakan',np.tanh(x*1.4))
t=T(.7);save('Pantul_Balon',np.sin(2*np.pi*np.cumsum(190+150*np.exp(-t*7)+42*np.sin(2*np.pi*11*t)*np.exp(-t*4))/SR)*np.exp(-t*5.5)+.4*bp(R.standard_normal(len(t)),100,700)*np.exp(-t*30))
t=T(1.8);x=0
for i,f in enumerate((783.99,987.77,1174.66,1567.98)):
    a=i*.075;u=np.clip(t-a,0,9);x=x+(t>=a)*np.exp(-u*3.4)*(np.sin(2*np.pi*f*u)+.4*np.sin(2*np.pi*2.756*f*u)*np.exp(-u*6)+.2*np.sin(2*np.pi*5.4*f*u)*np.exp(-u*12))
save('Cincin',x,.7)
t=T(2.2);n=R.standard_normal(len(t));x=bp(n,250,5000)*np.clip(t/.015,0,1)*(np.exp(-t*3.6)+.35*np.exp(-((t-.45)/.25)**2))+1.1*np.sin(2*np.pi*np.cumsum(50+60*np.exp(-t*12))/SR)*np.exp(-t*6)
for i in range(40):
    a=R.uniform(.25,1.7);u=np.clip(t-a,0,9);f=R.uniform(600,2400);x+=.14*(t>a)*np.sin(2*np.pi*(f*u+f*2.2*u*u))*np.exp(-u*40)
save('Cebur_Air',x)
t=T(.9);x=np.exp(-t*60)*R.standard_normal(len(t))*1.5+np.sin(2*np.pi*np.cumsum(120+300*np.exp(-t*40))/SR)*np.exp(-t*22)
x+=bp(R.standard_normal(len(t))*(R.random(len(t))>.985)*4,2500,12000)*np.exp(-np.clip(t-.08,0,9)*4)*(t>.08);save('Konfeti',x)
t=T(.35);save('Standar_Motor',sum(np.sin(2*np.pi*f*t)*np.exp(-t*d)*a for f,d,a in((1150,34,1),(2730,48,.7),(4180,60,.5),(310,28,.8)))+.6*np.exp(-t*220)*R.standard_normal(len(t)))
t=T(.22);save('Langkah',bp(R.standard_normal(len(t)),120,1500)*np.exp(-t*38)+.9*np.sin(2*np.pi*95*t)*np.exp(-t*32),.7)
t=T(.75);x=bp(R.standard_normal(len(t)),350,2600)*(np.exp(-((t-.16)/.07)**2)+.8*np.exp(-((t-.43)/.09)**2));save('Naik_Motor',x+.35*np.sin(2*np.pi*80*t)*np.exp(-((t-.45)/.05)**2),.6)
# ---- hitung mundur
t=T(.28);save('Hitung',(np.sin(2*np.pi*660*t)+.25*np.sin(2*np.pi*1320*t))*np.exp(-np.clip(t-.13,0,9)*24),.6)
t=T(.95);save('Hitung_Go',(np.sin(2*np.pi*1320*t)+.35*np.sin(2*np.pi*1980*t)+.2*np.sin(2*np.pi*2640*t))*np.exp(-np.clip(t-.35,0,9)*7),.7)
# ---- latar berulang
n=int(SR*6);ph=np.arange(n)/n
save('Angin',cnoise(n,lambda F:g(F,420,1.5))*(1+.35*np.sin(2*np.pi*ph*2)+.2*np.sin(2*np.pi*ph*5+1)),.6,False)
n=int(SR*9);ph=np.arange(n)/n
save('Laut',cnoise(n,lambda F:g(F,700,2.))*(.35+.65*np.sin(np.pi*ph*2)**2)+.5*cnoise(n,lambda F:g(F,160,1.2)),.5,False)
n=int(SR*2);ph=np.arange(n)/n
save('Putar_Rintangan',cnoise(n,lambda F:g(F,260,.9))*(.45+.55*np.sin(np.pi*ph*3)**4)+.35*np.sin(2*np.pi*ph*156)+.18*np.sin(2*np.pi*ph*312),.7,False)
