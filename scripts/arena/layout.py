import math,json
HEX=lambda h:[int(h[i:i+2],16)/255 for i in(0,2,4)]
PAL=dict(Orange='FF9A0A',White='F4F1EA',Pink='FF2FA8',Blue='0C6CF2',Cyan='12C9E8',Green='21C44A',Yellow='FFD412',Red='EE1C24',Purple='7A2BE0',Teal='0FB59A',Black='17181C',Lime='A5E31B')
MAT={}
def M(n,tex=None,nrm=None,col='FFFFFF',met=0,smo=.4,mode='opaque',em=0,ds=False,ns=1.):
    MAT[n]=dict(tex=tex,nrm=nrm,color=HEX(col) if isinstance(col,str) else col,metallic=met,smoothness=smo,mode=mode,emission=em,doubleSided=ds,normalScale=ns)
for k,c in PAL.items():
    M('Deck_'+k,'T_Deck_A','T_Deck_N',c,.0,.52);M('Plastic_'+k,'T_Plastic_A','T_Plastic_N',c,0,.72)
    M('Glow_'+k,None,None,c,0,.5,em=2.2);M('Perf_'+k,'T_Perf_A','T_Perf_N',c,.1,.55,'cutout',ds=True);M('Corr_'+k,'T_Corrugated_A','T_Corrugated_N',c,.1,.4);M('Glass_'+k,'T_Glass_A',None,c,0,.92,'transparent')
M('Steel','T_Plastic_A','T_Plastic_N','8C939C',.75,.55);M('Hazard','T_Hazard_A',None,smo=.45);M('Checker','T_Checker_A',None,smo=.4,ds=True);M('Rainbow','T_Rainbow_A','T_Plastic_N',smo=.6)
M('CurbRed','T_CurbRed_A',None,smo=.5);M('CurbBlue','T_CurbBlue_A',None,smo=.5);M('Asphalt','T_Asphalt_A','T_Asphalt_N',smo=.25);M('Concrete','T_Concrete_A','T_Concrete_N',smo=.2)
M('Wood','T_Wood_A','T_Wood_N',smo=.25);M('Rubber','T_Rubber_A',None,smo=.3);M('Soccer','T_Soccer_A',None,smo=.6);M('BannerStart','T_BannerStart',None,smo=.4);M('BannerFinish','T_BannerFinish',None,smo=.4)
M('Mouth',None,None,'B3122E',0,.55);M('Leaf',None,None,'4C9A2A',0,.3,ds=True);M('Tree','T_Concrete_A',None,'4F7F2C',0,.1);M('Pine','T_Concrete_A',None,'2C5B2A',0,.1);M('Roof','T_Corrugated_A','T_Corrugated_N','B5533A',0,.2)
for i in range(4):M(f'Facade{i}',f'T_Facade{i}_A',None,smo=.45)
M('Terrain','T_Terrain',None,smo=.05)
for d in('BullseyeBlue','BullseyeRed','Helipad','Chevron','Slot','Numbers'):M('Decal_'+d,'D_'+d,None,smo=.4,mode='cutout')
M('Decal_ChevronYellow','D_Chevron',None,'FFD412',em=.8,mode='cutout')
DEF=dict(Main='Deck_White',Accent='Plastic_Orange',Steel='Steel',Glow='Glow_Cyan',Curb='CurbRed',Perf='Perf_Blue',Corr='Corr_Blue',White='Plastic_White',Black='Plastic_Black',Glass='Glass_Cyan',Decal='Decal_Chevron',Tongue='Plastic_Pink')
def res(slot,mp):
    v=mp.get(slot) or DEF.get(slot) or slot
    assert v in MAT,(slot,v);return v
INST=[];MARK=[]
class Sec:
    def __init__(s,x,y,z,h=0):s.p=(x,y,z);s.h=math.radians(h)
    def w(s,x,y,z=0):c,q=math.cos(s.h),math.sin(s.h);return(s.p[0]+x*c-y*q,s.p[1]+x*q+y*c,s.p[2]+z)
    def put(s,mod,x=0,y=0,z=0,rz=0,sc=1,rx=0,ry=0,anim=None,grp='Arena',**mp):
        INST.append(dict(mod=mod,pos=s.w(x,y,z),rot=(math.radians(rx),math.radians(ry),s.h+math.radians(rz)),scale=sc,map=mp,anim=anim,group=grp))
    def mark(s,name,x,y,z=1,rz=0):MARK.append(dict(name=name,pos=s.w(x,y,z),rz=s.h+math.radians(rz)))
D=lambda c:'Deck_'+c
P=lambda c:'Plastic_'+c
C6=['Red','Orange','Yellow','Green','Cyan','Purple','Pink','Blue']
spin=lambda ax,v:dict(type='spin',axis=ax,speed=v)
swing=lambda ax,a,t,ph=0:dict(type='swing',axis=ax,angle=a,period=t,phase=ph)
move=lambda ax,a,t,ph=0:dict(type='move',axis=ax,angle=a,period=t,phase=ph)
def balls(s,pts,sc=.6):
    for x,y in pts:s.put('SoccerBall',x,y,0,sc=sc,anim=dict(type='physics'),grp='Props')
# 1 START
g='01_Start';s=Sec(0,-35,150)
s.put('Platform_80x70',Main=D('Orange'),Accent=P('White'),grp=g);s.put('Arch_Start',0,30,Main=P('Red'),grp=g);s.put('Decal_Line',0,24,sc=1.5,grp=g)
for i in range(8):
    x=-24.5+7*i;s.put('Decal_Slot',x,8,Decal='Decal_Slot',grp=g);s.put(f'Decal_Num{i+1}',x,8,Decal='Decal_Numbers',grp=g);s.mark(f'Spawn_{i+1}',x,8)
for i in range(12):s.put('ColorSlab',-33+6*i,-32.5,rz=180,Main=D(C6[i%8]),Glow='Glow_White',grp=g)
for q in(-1,1):s.put('Bleachers',q*36.5,-8,rz=-90*q,Main=P('Blue'),Accent=P('Yellow'),grp=g,sc=.8) if 0 else None
for k,(x,y,z,r) in enumerate(((-34,-18,0,8),(-31,-17.5,0,3),(-32.5,-18,2.95,6),(34,-20,0,-7),(31,-20,0,0),(32.6,-20,2.95,-3),(34,-12,0,85))):s.put('Container',x,y,z,rz=r,sc=1.0,Corr='Corr_'+C6[(k*3)%8],Main=P(C6[(k*3)%8]),grp=g)
for q in(-1,1):
    for y in(-20,6,30):s.put('LightPole',q*37.5,y,.4,rz=90*q,grp=g)
    for y in range(4):s.put('TyreStack',q*(12+2.6*y),32,Accent=P('White' if y%2 else 'Red'),grp=g)
# 2 BEAM + sweepers
g='02_Beam';s=Sec(0,0,150);s.put('Track_Beam_80',Main=D('Yellow'),grp=g)
for i,y in enumerate((20,42,64)):
    s.put('Sweeper_Base',7.2 if i%2 else -7.2,y,-.6,grp=g);s.put('Sweeper_Arm',7.2 if i%2 else -7.2,y,1.7,rz=35*i+10,Accent=P(C6[i*2]),anim=spin('z',70*(-1)**i),grp=g)
# 3 PLAZA spiked logs
g='03_LogPlaza';s=Sec(0,105,150);s.put('Platform_60x50',Main=D('White'),Accent=P('Purple'),Glow='Glow_Pink',grp=g)
for i,(x,y) in enumerate(((-12,-10),(12,3))):s.put('SpikeLog_Stand',x,y,3.6,grp=g);s.put('SpikeLog',x,y,3.6,Accent=P('Pink' if i else 'Red'),anim=spin('x',110*(-1)**i),grp=g)
for i in range(9):s.put('ColorSlab',-28.4,-22+5.4*i,rz=90,sc=.55,Main=D(C6[i%8]),Glow='Glow_White',grp=g)
for i,(x,y) in enumerate(((20,-14),(24,-8),(16,-18),(-20,12),(-16,18),(5,17),(-5,17))):s.put('Bumper',x,y,sc=.9,Main=P('White'),Accent=P(C6[i%8]),Glow='Glow_'+C6[(i+3)%8],grp=g)
s.put('Boost',0,20,Decal='Decal_ChevronYellow',grp=g)
# 4 MEGA RAMP
g='04_MegaRamp';s=Sec(0,130,150);s.put('MegaRamp_Perf',Perf='Perf_Blue',Curb='CurbBlue',Accent=P('White'),grp=g)
for i in range(4):
    t=(i+.7)/4.4;zz=-55*t*t*(3-2*t)
    for q in(-1,1):s.put('Balloon',q*(34+7*i),120*t,zz+22,sc=.8,Main=P(C6[(i*2+(q>0))%8]),Accent=P(C6[(i*2+3)%8]),grp='Sky',anim=move('z',2.5,7+i,i*.21))
# 5 RUNWAY bullseye
g='05_Runway';s=Sec(0,275,92);s.put('Track_Runway_100',Main='Asphalt',Curb='CurbBlue',grp=g)
for i,y in enumerate((14,38,62)):s.put('Decal_Round',0,y,sc=1.05,Decal='Decal_BullseyeBlue' if i%2==0 else 'Decal_BullseyeRed',grp=g)
balls(s,[(-8+2.7*i,80+(i%2)*3) for i in range(7)])
for i in range(4):s.put('Cone',-9.5,10+22*i,Accent=P('Orange'),anim=dict(type='physics'),grp='Props');s.put('Cone',9.5,20+22*i,Accent=P('Orange'),anim=dict(type='physics'),grp='Props')
# 6 PENDULUM
g='06_Pendulum';s=Sec(0,400,92);s.put('Platform_60x50',Main=D('Cyan'),Accent=P('Yellow'),Glow='Glow_Yellow',grp=g)
for i,y in enumerate((-13,3)):
    s.put('Pendulum_Frame',0,y,Accent=P('Red'),grp=g);s.put('Pendulum_Ball',0,y,21.6,Main=P('Red' if i else 'Purple'),anim=swing('y',48,3.4,i*.35),ry=[-30,24][i],grp=g)
for q in(-1,1):
    s.put('Hammer',q*24,-6,20,Main=P('Green'),Accent=P('Yellow'),ry=q*18,anim=swing('y',40,2.8,.25*(q+1)),grp=g);s.put('Windmill_Tower',q*24,2.8,-23.6,Main=P('White'),grp=g,sc=.93)
    for i in range(3):s.put('Barrier',q*(9+4.6*i),20,Main=P('Red'),Accent=P('White'),grp=g)
# 7 LOOP
g='07_Loop';s=Sec(0,453,92);s.put('Loop_R22',grp=g);s.put('Boost',0,-22,sc=.9,Decal='Decal_ChevronYellow',grp=g)
# 8 PLANKS
g='08_Planks';s=Sec(15,481,92)
for i in range(9):s.put('Plank_12x9',[0,5,-3,-7,0,6,2,-4,0][i],9+13*i,-1.1*i,rz=[0,8,-6,0,10,-8,0,6,0][i],Main=D(C6[i%8]),Accent=P('White'),anim=move('z' if i%3 else 'x',1.2 if i%3 else 3,4+i%3,i*.13) if i%2 else None,grp=g)
# 9 HELIPLAZA
g='09_HeliPlaza';s=Sec(15,628,82);s.put('Platform_60x50',Main=D('Pink'),Accent=P('White'),Glow='Glow_Purple',grp=g)
for i,(x,y) in enumerate(((-19,-12),(19,-12),(-19,12),(19,12))):s.put('Decal_Round',x,y,Decal='Decal_Helipad',grp=g);s.mark(f'Heli_{i+1}',x,y)
s.put('Decal_Round',0,0,sc=.8,Decal='Decal_BullseyeRed',grp=g)
for q in(-1,1):
    a=Sec(15+q*56,628,74) if q>0 else Sec(-41,640,74)
    if q>0:a.put('Platform_30x30',Main=D('White'),Accent=P('Cyan'),grp=g);a.put('Windmill_Tower',Main=P('White'),grp=g);a.put('Windmill_Blades',0,-3.5,46.8,ry=20,Main=P('White'),Accent=P('Red'),anim=spin('y',50),grp=g)
# 10 CURVE
g='10_Curve';s=Sec(15,653,82);s.put('Curve_R60_180',Main='Asphalt',grp=g)
for i in range(5):
    a=math.pi*(i+.5)/5;s.put('GlassCube',-60+88*math.cos(a),88*math.sin(a),4+6*(i%2),rz=20*i,rx=15*i,Glass='Glass_'+C6[(i*3)%8],anim=spin('z',25),grp='Sky')
# 11 TUBE
g='11_Tube';s=Sec(-105,653,82,180);s.put('Tube_100',Perf='Perf_Pink',Main=D('White'),Accent=P('Purple'),Glow='Glow_Cyan',grp=g)
# 12 SHARK
g='12_SharkGate';s=Sec(-105,528,82,180);s.put('Platform_60x50',Main=D('Teal'),Accent=P('Orange'),Glow='Glow_Orange',grp=g)
s.put('SharkGate',0,4,.2,sc=.78,Main=P('Blue'),Accent=P('Orange'),grp=g)
for q in(-1,1):
    for i in range(5):s.put('TyreStack',q*(16+2.6*i),-22,Accent=P('Yellow' if i%2 else 'White'),grp=g)
    for i in range(3):s.put('GlassCube',q*24,-8+9*i,sc=.9,Glass='Glass_'+C6[(i*2+(q>0))%8],grp=g)
g='13_Beam2';s=Sec(-105,503,82,180);s.put('Track_Beam_80',Main=D('Lime'),Curb='CurbBlue',grp=g)
for i,y in enumerate((22,40,58)):
    s.put('Crusher',0,y,2.2+[0,3,1][i],sc=.72,Main=P(C6[i*2+1]),anim=move('x',7,3.2,i*.33),grp=g)
# 14 SPIRAL
s=Sec(-105,423,82,180);s.put('Spiral_R30',Glow='Glow_Yellow',grp='14_Spiral')
# 15 WATER SLIDE
g='15_Slide';s=Sec(-105,423,40,180);s.put('WaterSlide',Main=D('Cyan'),Curb='CurbBlue',Glow='Glow_White',grp=g)
# 16 DOCK
g='16_Dock';s=Sec(-105,198,8,180);s.put('Platform_80x70',Main=D('White'),Accent=P('Blue'),grp=g)
for i in range(6):x=[-33,-25,-17,17,25,33][i];s.put('Decal_Slot',x,14,sc=1.15,Decal='Decal_Slot',grp=g);s.put(f'Decal_Num{i+1}',x,14,Decal='Decal_Numbers',grp=g);s.mark(f'Boat_{i+1}',x,14)
s.put('Bleachers',-32,-14,rz=90,Main=P('Blue'),Accent=P('Yellow'),grp=g);s.put('Bleachers',32,-14,rz=-90,Main=P('Red'),Accent=P('White'),grp=g)
s.put('Decal_Round',0,-8,Decal='Decal_BullseyeBlue',grp=g)
# 17 RING RUN
g='17_RingRun';s=Sec(-105,163,8,180);s.put('Track_Runway_100',Main='Rainbow',Curb='CurbRed',grp=g)
for i in range(7):s.put('RingGate_R15',0,8+15*i,-8,sc=1.4,Main=P(C6[i]),Accent=P('White'),Glow='Glow_'+C6[(i+2)%8],grp=g)
s.put('Kicker',0,82,sc=1,Main=D('Orange'),Accent=P('White'),Decal='Decal_Chevron',grp=g)
# 18 FINISH
g='18_Finish';s=Sec(-105,-12,4,180)
s.put('Platform_80x70',Main=D('Orange'),Accent=P('White'),Glow='Glow_Yellow',grp=g);s.put('Arch_Finish',0,-14,Main=P('Blue'),grp=g);s.put('Decal_Line',0,-14,sc=1.5,grp=g)
for q in(-1,1):
    s.put('Arch_Finish',q*27.5,-14,sc=.55,Main=P('Blue'),grp=g);s.put('Bleachers',q*28,10,rz=-90*q,Main=P('Pink'),Accent=P('White'),grp=g)
    for i in range(3):s.put('TyreStack',q*(8+2.6*i),32,Accent=P('Red'),grp=g)
s.put('Podium',0,24,rz=0,Main=P('White'),Accent=P('Yellow'),Glow='Glow_Pink',grp=g);s.put('Decal_Round',0,6,sc=1.2,Decal='Decal_BullseyeRed',grp=g)
s.mark('Finish',0,0)
# sea dressing
s=Sec(0,0,0);g='Sea'
for x,y,r,k,c in((-215,60,-60,1.2,'Yellow'),(-190,330,-120,.9,'Pink'),(40,60,30,1,'Cyan')):s.put('GiantDuck',x,y,-1.5,rz=r,sc=k,Main=P(c),Accent=P('Orange'),anim=move('z',.6,5,.2),grp=g)
for i in range(16):s.put('Buoy',-105+(28 if i%2 else -28),150-(i//2)*18,0,Main=P('Red' if i%2 else 'Green'),anim=move('z',.3,3,i*.1),grp=g)
for i,(x,y,z) in enumerate(((110,40,175),(150,240,140),(-190,480,130),(170,520,120),(-240,200,95),(-60,760,130),(90,-60,205))):s.put('Balloon',x,y,z,sc=1.5,rz=40*i,Main=P(C6[i%8]),Accent=P(C6[(i+4)%8]),anim=move('z',3,9,i*.17),grp='Sky')
for i in range(5):s.put('Windmill_Tower',-330-30*i,300+110*i,-3,sc=1.5,Main=P('White'),grp=g);s.put('Windmill_Blades',-330-30*i,300+110*i-5.3,67.2,sc=1.5,ry=33*i,Main=P('White'),Accent=P('Red'),anim=spin('y',30),grp=g)
