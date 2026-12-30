# teriakan vokal sintetis (sumber glotal + formant), bukan rekaman siapa pun
import numpy as np
from scipy.io import wavfile
from scipy.signal import lfilter
SR=44100
def res(x,f,b):
    r=np.exp(-np.pi*b/SR);w=2*np.pi*f/SR;return lfilter([1-2*r*np.cos(w)+r*r],[1,-2*r*np.cos(w),r*r],x)
def teriak(nama,f0,k,dur,seed):
    R=np.random.default_rng(seed);t=np.arange(int(SR*dur))/SR;u=t/dur
    f=f0*(1+.55*np.exp(-((u-.16)/.14)**2)+.12*np.exp(-u*3)-.42*np.clip(u-.35,0,1)**1.2)
    vib=np.sin(2*np.pi*5.8*t+1.5*np.sin(2*np.pi*.9*t))*np.clip(u*3,0,1);jit=np.interp(t,np.linspace(0,dur,int(dur*60)),R.standard_normal(int(dur*60)))
    f*=1+.028*vib+.010*jit;ph=np.cumsum(f)/SR;p=ph%1
    g=np.where(p<.62,np.sin(np.pi*p/.62)**2,0);s=np.diff(g,prepend=0);s/=abs(s).max()
    s=s*(1+.10*jit)+R.standard_normal(len(t))*(.035+.09*g)*(1+1.5*np.clip(u-.6,0,1))
    s+=.25*np.where((ph/2)%1<.5,1,-1)*s*np.clip(np.sin(2*np.pi*1.3*t),0,1)      # serak
    o=np.zeros_like(s)
    for F,B,A in((780,95,1.),(1230,120,.75),(2650,170,.42),(3500,230,.28),(4600,320,.14)):o+=A*res(s,F*k,B)
    o=np.tanh(o/abs(o).max()*2.6);e=np.clip(t/.035,0,1)*np.clip((dur-t)/.45,0,1)**1.4
    o*=e*(.75+.25*np.exp(-((u-.2)/.25)**2));d=int(.11*SR);q=np.concatenate([o,np.zeros(SR//2)])
    for n,a in((1,.22),(2,.10),(3,.05)):q[n*d:n*d+len(o)]+=a*o[:len(q)-n*d]
    q=q/abs(q).max()*.92;wavfile.write(f'Audio/{nama}.wav',SR,(q*32767).astype(np.int16));print(nama,round(len(q)/SR,2),'rms',round(q.std(),3))
teriak('Teriak_Tinggi',330,1.12,1.9,3);teriak('Teriak_Sedang',235,1.0,2.0,4);teriak('Teriak_Berat',150,.84,2.1,5)
