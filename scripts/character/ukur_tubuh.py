"""Ukur ketebalan tubuh tiap karakter untuk kolider ragdoll.
python3 ukur_tubuh.py Nama=karakter.blend Nama2=karakter2.blend   -> ukuran_tubuh.json"""
import bpy,json,sys,numpy as np
NAME=dict(a.split("=",1) for a in sys.argv[1:])
R={}
for n,k in NAME.items():
    bpy.ops.wm.open_mainfile(filepath=k)
    ar=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];o=[x for x in bpy.data.objects if x.type=='MESH' and 'Accessory' not in x.name][0]
    B=ar.data.bones;gn=[g.name for g in o.vertex_groups]
    V=np.array([v.co for v in o.data.vertices]);D=[gn[max(v.groups,key=lambda g:g.weight).group] if len(v.groups) else '' for v in o.data.vertices]
    D=np.array(D);p=lambda b:np.array(B[b].head_local)
    def pts(*bs):return V[np.isin(D,bs)]
    def rad(a,b,bs,q=62):
        P=pts(*bs);A,C=p(a),p(b);d=C-A;L=np.linalg.norm(d);d/=L
        if len(P)<8:return .06
        t=(P-A)@d;m=(t>.15*L)&(t<.85*L);P=P[m] if m.sum()>8 else P;t=(P-A)@d
        return float(np.percentile(np.linalg.norm(P-A-np.outer(t,d),axis=1),q))
    def box(bs):
        P=pts(*bs);lo,hi=np.percentile(P,4,axis=0),np.percentile(P,96,axis=0);return lo,hi
    H=float(V[:,2].max());h=pts('Head');hc=h.mean(0);hr=float(np.percentile(np.linalg.norm(h-hc,axis=1),60)) if len(h)>5 else .12
    e=dict(tinggi=round(H,3),kepala=round(hr,3),kepalaY=round(float(hc[2]),3),kepalaZ=round(float(-hc[1]),3))
    e['lengan']=round((rad('LeftArm','LeftForeArm',['LeftArm'])+rad('RightArm','RightForeArm',['RightArm']))/2,3)
    e['siku']=round((rad('LeftForeArm','LeftHand',['LeftForeArm'])+rad('RightForeArm','RightHand',['RightForeArm']))/2,3)
    e['paha']=round(rad('LeftUpLeg','LeftLeg',['LeftUpLeg']),3);e['betis']=round(rad('LeftLeg','LeftFoot',['LeftLeg']),3)
    for nm,bs in(('pinggul',['Hips','Spine']),('dada',['Spine1','Spine2','LeftShoulder','RightShoulder'])):
        lo,hi=box(bs) if len(pts(*bs))>8 else (np.array([-.15,-.1,p('Hips')[2]-.1]),np.array([.15,.1,p('Hips')[2]+.1]))
        e[nm]=[round(float(x),3) for x in(max(abs(lo[0]),abs(hi[0]))*2,hi[2]-lo[2],hi[1]-lo[1],(lo[2]+hi[2])/2,-(lo[1]+hi[1])/2)]  # lebar,tinggi,tebal,pusatY,pusatZ(unity)
    R[n]=e;print(n,e)
json.dump(dict(karakter=[dict(nama=k,**v) for k,v in R.items()]),open('ukuran_tubuh.json','w'),indent=1)
