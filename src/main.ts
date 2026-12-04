import type {GameData,CoreEngine,ScenePort} from './contracts';
declare const DATA:GameData;declare const ENGINE:CoreEngine;
const label=document.getElementById('boot-label')!;const progress=document.getElementById('boot-bar') as HTMLProgressElement;
const host=document.getElementById('scene')!;
function script(name:string):Promise<void>{return new Promise((resolve,reject)=>{const el=document.createElement('script');el.src=new URL(name,document.baseURI).href+'?v=seed061';el.onload=()=>resolve();el.onerror=()=>reject(new Error('无法加载 '+name));document.body.append(el)})}
async function boot(){
 for(const name of ['data.js','engine.js','guide.js','visual.js'])await script(name);
 label.textContent='正在加载 WebGL 渲染器与村庄素材…';
 try{const {createPhaserScene}=await import('./phaser-scene');const port=await createPhaserScene(host,DATA,ENGINE,p=>progress.value=p);Object.assign(window,{createScene:()=>port});document.documentElement.dataset.renderer='phaser-webgl';}
 catch(error){console.warn('WebGL initialization failed, using legacy Canvas',error);label.textContent='WebGL 不可用，切换兼容模式';const canvas=document.createElement('canvas');canvas.id='scene';canvas.setAttribute('aria-label','等距世界探索场景');host.replaceWith(canvas);await script('scene.js');document.documentElement.dataset.renderer='canvas-fallback';}
 await script('app.js');await script('fullscreen.js');document.getElementById('boot-progress')?.remove();
}
boot().catch(e=>{label.textContent='游戏加载失败：'+String(e);console.error(e)});
