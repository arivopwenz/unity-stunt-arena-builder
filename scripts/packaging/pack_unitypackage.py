import os,tarfile,io,hashlib,time
tex='''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 10
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
  isReadable: 0
  maxTextureSize: 4096
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  compressionQuality: 50
  spriteMode: 0
  alphaUsage: 1
  alphaIsTransparency: 0
  textureType: 0
  textureShape: 1
  userData: 
'''
def imp(p,d):
    if d:return 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
    e=p.rsplit('.',1)[-1]
    return tex if e in('png','hdr') else {'cs':'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n','shader':'ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n','asmdef':'AssemblyDefinitionImporter:\n  externalObjects: {}\n','txt':'TextScriptImporter:\n  externalObjects: {}\n'}[e]
R='U/';out='out/Paket.unitypackage';os.makedirs(os.path.dirname(out),exist_ok=True);items=[]
for d,ds,fs in os.walk('U/Assets'):
    if d!='U/Assets':items.append((d,True))
    items+=[(os.path.join(d,f),False) for f in fs]
with tarfile.open(out,'w:gz') as t:
    def add(n,b):
        i=tarfile.TarInfo(n);i.size=len(b);i.mtime=int(time.time());i.mode=0o644;t.addfile(i,io.BytesIO(b))
    for p,d in sorted(items):
        a=os.path.relpath(p,R);g=hashlib.md5(('paket:'+a).encode()).hexdigest()
        add(g+'/pathname',a.encode());add(g+'/asset.meta',(f'fileFormatVersion: 2\nguid: {g}\n'+imp(p,d)).encode())
        if not d:add(g+'/asset',open(p,'rb').read())
print(len(items),os.path.getsize(out)/1e6)
