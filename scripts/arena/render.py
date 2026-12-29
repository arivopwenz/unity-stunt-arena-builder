import sys,scene as S,bpy,time
from views import V
w,h,spp=map(int,sys.argv[1:4]);names=sys.argv[4:] or list(V)
sc,*_=S.build_all();S.water(sc);S.light(sc);S.setup(sc,w,h,spp);print('BUILT',sum(len(o.data.polygons) for o in sc.objects if o.type=='MESH'),flush=True)
for m in bpy.data.materials:
    if not m.node_tree or 'Principled BSDF' not in m.node_tree.nodes:continue
    t=m.node_tree;N=t.nodes.new;o=t.nodes['Material Output'];c=N('ShaderNodeCameraData');a=N('ShaderNodeMath');a.operation='MULTIPLY';a.inputs[1].default_value=-1/7500;e=N('ShaderNodeMath');e.operation='EXPONENT';f=N('ShaderNodeMath');f.operation='SUBTRACT';f.inputs[0].default_value=1
    lp=N('ShaderNodeLightPath');g=N('ShaderNodeMath');g.operation='MULTIPLY';h_=N('ShaderNodeEmission');h_.inputs[0].default_value=(.42,.64,.86,1);x=N('ShaderNodeMixShader');k=t.links.new
    if m.name.startswith(('Glass','Decal','Perf')):continue
    k(c.outputs['View Distance'],a.inputs[0]);k(a.outputs[0],e.inputs[0]);k(e.outputs[0],f.inputs[1]);k(f.outputs[0],g.inputs[0]);k(lp.outputs['Is Camera Ray'],g.inputs[1]);k(g.outputs[0],x.inputs[0]);k(t.nodes['Principled BSDF'].outputs[0],x.inputs[1]);k(h_.outputs[0],x.inputs[2]);k(x.outputs[0],o.inputs[0])
for n in names:
    t=time.time();S.cam(sc,*V[n]);sc.render.filepath=f'out/{n}';bpy.ops.render.render(write_still=True);print(n,round(time.time()-t),flush=True)
