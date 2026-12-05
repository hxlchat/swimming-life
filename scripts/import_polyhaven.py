#!/usr/bin/env python3
"""Import verified Poly Haven PBR maps into an offline first-person preview."""
import argparse, base64, hashlib, io, json, math, os, re, sys, urllib.request
from pathlib import Path
from urllib.parse import urlparse
from PIL import Image

AGENT = 'EndlessSeed-swimming-life-asset-import/1.0'
ASSETS = {1:'leafy_grass', 2:'dirt_floor', 4:'mossy_rock', 8:'bark_brown_01'}
LICENSE = 'https://polyhaven.com/license'
LIMIT = 32 * 1024 * 1024

def get(url, limit=LIMIT):
    if urlparse(url).scheme != 'https' or urlparse(url).hostname not in {'api.polyhaven.com','dl.polyhaven.org'}:
        raise ValueError('Unexpected source host: '+url)
    req = urllib.request.Request(url, headers={'User-Agent': AGENT})
    with urllib.request.urlopen(req, timeout=35) as response:
        if urlparse(response.geturl()).hostname not in {'api.polyhaven.com','dl.polyhaven.org'}:
            raise ValueError('Unexpected redirect')
        data = response.read(limit+1)
    if len(data)>limit: raise ValueError('Download exceeds limit')
    return data

def select(files, names):
    keys = {str(key).casefold(): key for key in files}
    for alias in names:
        name = keys.get(alias.casefold(), alias)
        formats = files.get(name,{}).get('1k',{})
        for ext in ('png','jpg','jpeg'):
            entry = formats.get(ext)
            if isinstance(entry,dict) and all(k in entry for k in ('url','size','md5')):
                return name,ext,entry
    return None

def load_maps(asset, root):
    files = json.loads(get('https://api.polyhaven.com/files/'+asset, 4*1024*1024))
    maps, records = {}, []
    specs = {'color':('diffuse','diff','color','albedo'),'normal':('nor_gl','normal_gl'),'rough':('rough','roughness'),'ao':('ao','ambient_occlusion'),'height':('disp','displacement','height')}
    for kind, names in specs.items():
        found = select(files,names)
        if not found:
            if kind in ('color','normal','rough'): raise ValueError('Required map missing: '+kind+'; available keys: '+', '.join(files.keys()))
            continue
        name,ext,entry = found
        path=root/asset/(kind+'.'+ext)
        expected=int(entry['size'])
        if expected<1 or expected>LIMIT: raise ValueError('Invalid map size')
        data=path.read_bytes() if path.is_file() and path.stat().st_size==expected else b''
        if len(data)!=expected or hashlib.md5(data).hexdigest()!=entry['md5']:
            data=get(entry['url'])
        if len(data)!=expected or hashlib.md5(data).hexdigest()!=entry['md5']:
            raise ValueError('Source checksum/size mismatch: '+kind)
        with Image.open(io.BytesIO(data)) as im:
            im.load()
            if im.width!=1024 or im.height!=1024: raise ValueError('Expected 1K square map')
            maps[kind]=im.convert('RGB' if kind in ('color','normal') else 'L')
            dimensions=[im.width,im.height]
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_bytes(data)
        records.append({'map':kind,'url':entry['url'],'path':str(path),'bytes':len(data),'resolution':dimensions,'sha256':hashlib.sha256(data).hexdigest()})
    return maps,records

def pack(maps,size,wet=False):
    def pixels(kind,default,mode):
        if kind not in maps: return [default]*(size*size)
        return list(maps[kind].convert(mode).resize((size,size),Image.Resampling.LANCZOS).getdata())
    rgb=pixels('color',(0,0,0),'RGB'); normals=pixels('normal',(128,128,255),'RGB')
    rough=pixels('rough',220,'L'); ao=pixels('ao',255,'L'); height=pixels('height',128,'L')
    color,surface,normal=bytearray(),bytearray(),bytearray()
    for i,c in enumerate(rgb):
        color.extend([*(round(v*.79) for v in c),255] if wet else [*c,255])
        surface.extend((200,round(rough[i]*.65) if wet else rough[i],ao[i],0))
        # OpenGL +Y normal maps; normalize after resampling.
        v=[n/127.5-1 for n in normals[i]]; length=math.sqrt(sum(n*n for n in v))
        if length<1e-5: v=[0,0,1]; length=1
        normal.extend([*(max(0,min(255,round((n/length+1)*127.5))) for n in v),height[i]])
    return {k:base64.b64encode(v).decode('ascii') for k,v in [('color',color),('surface',surface),('normal',normal)]}

# Exact-match patches intentionally fail on unexpected source revisions.
def once(s,old,new):
    if s.count(old)!=1: raise ValueError('Source anchor changed: '+old[:90])
    return s.replace(old,new,1)

def integrate(html,payload):
    if not payload['layers']: raise ValueError('No professional layers; refusing empty preview')
    if payload['size'] not in (128,256,512): raise ValueError('Invalid atlas size')
    data=json.dumps(payload,separators=(',',':')).replace('<','\\u003c')
    html=once(html,'const S=128,layers=MATERIALS.length,','const professional='+data+';const S=professional.size,layers=MATERIALS.length,')
    html=once(html,' const cpuDetail=new Float32Array(area*layers)', ''' const professionalColor=new Uint8Array(tex.length),professionalMean=Array(layers).fill(null);
 for(const layer of professional.layers){const {id}=layer;if(![1,2,4,8,12].includes(id)||professionalMean[id])throw Error('Invalid professional material ID');let offset=id*area*4;const decode=key=>Uint8Array.from(atob(layer[key]),c=>c.charCodeAt(0));const surface=decode('surface'),normals=decode('normal'),color=decode('color');if([surface,normals,color].some(a=>a.length!==area*4))throw Error('Invalid professional material length');tex.set(surface,offset);normal.set(normals,offset);professionalColor.set(color,offset);let mean=[0,0,0];for(let k=0;k<color.length;k+=4)for(let j=0;j<3;j++)mean[j]+=color[k+j]/255;professionalMean[id]=mean.map(v=>Math.max(.02,v/area));}
 document.documentElement.dataset.proArtLayers=professional.layers.map(l=>l.id).join(',');
 const cpuDetail=new Float32Array(area*layers)''')
    html=once(html,'return {tex,normal,ids,S,layers,cpuDetail,cpuShine};','return {tex,normal,ids,S,layers,cpuDetail,cpuShine,professionalColor,professionalMean};')
    html=once(html,'uniform sampler2DArray normalMap;uniform sampler2D shadowMap;','uniform sampler2DArray normalMap;uniform sampler2DArray professionalColorMap;uniform sampler2D shadowMap;')
    html=once(html,'vec3 base=pow(clamp(C*(surf.r*1.275),0.,1.),vec3(2.2));','vec4 authored=texture(professionalColorMap,vec3(uv*scale,M));vec3 base=pow(clamp(mix(C*(surf.r*1.275),authored.rgb,authored.a),0.,1.),vec3(2.2));')
    html=once(html,'normalMap=uploadMaterialArray(gl.TEXTURE2,ART.normal);gl.activeTexture(gl.TEXTURE0);','normalMap=uploadMaterialArray(gl.TEXTURE2,ART.normal),professionalColorMap=uploadMaterialArray(gl.TEXTURE4,ART.professionalColor);gl.activeTexture(gl.TEXTURE0);')
    html=once(html,"gl.uniform1i(gl.getUniformLocation(p,'normalMap'),2);","gl.uniform1i(gl.getUniformLocation(p,'normalMap'),2);gl.uniform1i(gl.getUniformLocation(p,'professionalColorMap'),4);")
    html=once(html,'C[i+j]*(amb+[.60,.52,.39][j]*nd+[.46,.19,.04][j]*fire)','(ART.professionalMean[ART.ids[i/3]]?.[j]??C[i+j])*(amb+[.60,.52,.39][j]*nd+[.46,.19,.04][j]*fire)')
    html=once(html,'D[k]=D[k]*detail+shine;D[k+1]=D[k+1]*detail+shine;D[k+2]=D[k+2]*detail+shine;','for(let j=0;j<3;j++){let mean=ART.professionalMean[m],tint=mean?1+(ART.professionalColor[idx*4+j]/255/mean[j]-1)*fade:1;D[k+j]=D[k+j]*detail*tint+shine;}')
    return html

def main():
    p=argparse.ArgumentParser();p.add_argument('--root',type=Path,default=Path(__file__).resolve().parents[1]);p.add_argument('--size',type=int,choices=(128,256,512),default=256);args=p.parse_args()
    root=args.root.resolve(); source=root/'fps-preview/index.html'; folder=root/'fps-preview/pro-art/source'; output=root/'fps-preview/pro-art-preview.html'
    payload={'size':args.size,'layers':[]}; records=[]; failures=[]
    for layer,asset in ASSETS.items():
        try:
            maps,rec=load_maps(asset,folder); payload['layers'].append({'id':layer,**pack(maps,args.size)})
            if layer==2: payload['layers'].append({'id':12,**pack(maps,args.size,True)})
            for r in rec: r['path']=str(Path(r['path']).relative_to(root))
            records.append({'asset':asset,'license':'CC0','license_url':LICENSE,'asset_url':'https://polyhaven.com/a/'+asset,'layers':[2,12] if layer==2 else [layer],'maps':rec})
        except Exception as e: failures.append({'asset':asset,'error':str(e)}); print(asset+': '+str(e),file=sys.stderr)
    if not records: raise SystemExit('No verified asset downloaded. Original game unchanged.')
    rendered=integrate(source.read_text(encoding='utf-8'),payload)
    manifest={'atlas_resolution':args.size,'assets':records,'failures':failures,'visual_validation':'pending','preview':str(output.relative_to(root))}
    tmp=output.with_suffix('.tmp');tmp.write_text(rendered,encoding='utf-8');os.replace(tmp,output)
    (output.parent/'pro-art-import.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print('Generated',output,'with',len(payload['layers']),'layers. Visual validation required.')
    if failures: return 2
    return 0

if __name__=='__main__': sys.exit(main())
