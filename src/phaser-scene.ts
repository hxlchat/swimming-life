import Phaser from 'phaser';
import {WIDTH,HEIGHT,UNIT,project,unproject,treeStage} from './contracts';
import type {GameData,CoreEngine,ScenePort,GameState,Point,PlayerMotion} from './contracts';
const assets={house:'buildings/cottage',well:'buildings/well-v2',fence:'buildings/fence',hero:'characters/villager',sprout:'trees/sprout',sapling:'trees/sapling',mature:'trees/mature',ancient:'trees/ancient',seed:'items/seed',grass:'textures/grass',stone:'textures/stone',water:'icons/water',far:'backgrounds/far-valley'};
const assetURL=(p:string)=>new URL('assets/'+p+'.webp',document.baseURI).href;
const directions=["south","southwest","west","northwest","north","northeast","east","southeast"];
type Sprite=Phaser.GameObjects.Image;
const rgb=(s:string)=>Phaser.Display.Color.HexStringToColor(s).color;
export async function createPhaserScene(host:HTMLElement,D:GameData,E:CoreEngine,onProgress:(n:number)=>void):Promise<ScenePort>{
 return new Promise((resolve,reject)=>{
  let game:Phaser.Game|undefined,settled=false;
  const fail=(err:unknown)=>{if(settled)return;settled=true;clearTimeout(timer);game?.destroy(true);reject(err)};
  const timer=window.setTimeout(()=>fail(new Error('Phaser initialization timed out')),15000);
  class Village extends Phaser.Scene{
   player!:Sprite;tree!:Sprite;plot!:Phaser.GameObjects.Ellipse;ground!:Sprite;shadow!:Phaser.GameObjects.Ellipse;treeName!:Phaser.GameObjects.Text;sky!:Sprite;
   mobs: {body:Phaser.GameObjects.Container;hp:Phaser.GameObjects.Rectangle;name:Phaser.GameObjects.Text;ring:Phaser.GameObjects.Ellipse}[]=[];
   walkDir=0;walkPhase=0;cam:Point={x:-3,z:0};elapsed=0;lastWorld=-1;lastHeight=-1;ready=false;
   constructor(){super('Village')}
   preload(){this.load.on('progress',(p:number)=>onProgress(p));this.load.on('loaderror',(file:Phaser.Loader.File)=>fail(new Error('Asset missing: '+file.key)));for(const [key,path] of Object.entries(assets))this.load.image(key,assetURL(path));for(const dir of directions)this.load.spritesheet("walk-"+dir,assetURL("characters/walk-"+dir),{frameWidth:128,frameHeight:128})}
   text(x:number,y:number,label:string,color='#fce7ae'){return this.add.text(x,y,label,{fontFamily:'system-ui, sans-serif',fontSize:'20px',fontStyle:'bold',color,stroke:'#1a251d',strokeThickness:5,align:'center'}).setOrigin(.5,1).setDepth(5000)}
   place(key:string,x:number,z:number,height:number){const p=project({x,z}),im=this.add.image(p.x,p.y,key).setOrigin(.5,1);this.size(im,height);im.setDepth(p.y);return im}
   size(im:Sprite,height:number){const h=height*UNIT;im.setDisplaySize(h*im.width/im.height,h)}
   create(){if(settled)return;try{
    // Landscape is not a baked UI. The generated textures and sprites are independent.
    const sky=document.createElement('canvas');sky.width=1920;sky.height=1080;const cx=sky.getContext('2d')!;const g=cx.createLinearGradient(0,0,0,1080);g.addColorStop(0,'#75b8de');g.addColorStop(.45,'#d5e5d6');g.addColorStop(1,'#496b45');cx.fillStyle=g;cx.fillRect(0,0,1920,1080);this.textures.addCanvas('sky-layer',sky);this.sky=this.add.image(0,0,'sky-layer').setOrigin(0).setScrollFactor(0).setDepth(-10000);const distant=this.add.image(-100,0,'far').setOrigin(0).setScrollFactor(.035).setDepth(-9999);distant.setDisplaySize(2120,2120*distant.height/distant.width);
    // Pre-render terrain only, not actors or interface; every object stays independently depth sorted.
    const canvas=document.createElement('canvas');canvas.width=2700;canvas.height=1600;const c=canvas.getContext('2d')!,ox=1350,oy=500;
    const stone=this.textures.get('stone').getSourceImage() as CanvasImageSource,grass=this.textures.get('grass').getSourceImage() as CanvasImageSource;
    for(let x=-14;x<15;x++)for(let z=-10;z<20;z++){const p=project({x,z}),a=project({x:x+1,z}),b=project({x,z:z+1}),path=Math.abs(x)<=1||Math.abs(z-1)<=1||Math.abs(z-7)<=1;c.save();c.setTransform(a.x-p.x,a.y-p.y,b.x-p.x,b.y-p.y,p.x+ox,p.y+oy);c.drawImage(path?stone:grass,0,0,1.012,1.012);c.restore()}
    this.textures.addCanvas('terrain',canvas);this.ground=this.add.image(-ox,-oy,'terrain').setOrigin(0).setDepth(-9000);
    for(const [x,z] of [[-6,-2],[1,-3],[-8,3]])this.place('house',x,z,4.8);
    for(const [x,z] of [[-5,3],[-1,-3],[5,-2]])this.place('fence',x,z,1.4);
    this.place('well',2,0,3.4);const wp=project(D.sites.well);this.text(wp.x,wp.y-3.5*UNIT,'水井 · 取水','#b9efff');
    for(let i=0;i<7;i++)this.place('mature',i%2?-9:8,i*2-3,3.8);
    const tp=project(D.sites.tree);this.plot=this.add.ellipse(tp.x,tp.y,UNIT*1.2,UNIT*.5,0x694a32).setDepth(tp.y-.5);this.tree=this.place('seed',D.sites.tree.x,D.sites.tree.z,.45);this.treeName=this.text(tp.x,tp.y-UNIT,'种植点');
    for(const [i,z] of D.zones.entries()){const p=project(z),boss=i===3,sz=boss?85:35;const ring=this.add.ellipse(p.x,p.y,UNIT*2.6,UNIT*1.1,0xd5ba65,.18).setDepth(p.y-.2);const body=this.add.container(p.x,p.y).setDepth(p.y);const torso=this.add.ellipse(0,-sz*.85,sz*.9,sz*1.5,boss?0x75617c:0x89664e);const head=this.add.circle(0,-sz*1.65,sz*.27,0xc4a384);body.add([torso,head]);const hp=this.add.rectangle(p.x,p.y-sz*2.1,sz*1.2,6,0xd75e58).setDepth(4500);const name=this.text(p.x,p.y-sz*2.2,z.name);this.mobs.push({body,hp,name,ring})}
    this.shadow=this.add.ellipse(0,0,UNIT*.64,UNIT*.28,0x142c21,.38);this.player=this.place('hero',-3,0,1.65);this.cameras.main.centerOn(project(this.cam).x,project(this.cam).y);this.ready=true;settled=true;clearTimeout(timer);onProgress(1);resolve(this.port());
   }catch(e){fail(e)}}
   port():ScenePort{return {draw:(s,dt,moving,attacking,motion)=>this.renderState(s,dt,moving,attacking,motion),float:(x,z,t,c)=>this.floating(x,z,t,c),drop:(x,z,from)=>this.water(x,z,from),pick:(x,y)=>this.pickWorld(x,y),pickSite:(x,y)=>this.siteAt(x,y),resize:()=>{}}}
   renderState(s:GameState,dt:number,moving:boolean,attacking:boolean,motion?:PlayerMotion){if(!this.ready)return;this.elapsed+=dt;const p=project(s.position);this.cam.x+=(s.position.x-this.cam.x)*Math.min(1,dt*3);this.cam.z+=(s.position.z-this.cam.z)*Math.min(1,dt*3);const cp=project(this.cam),camera=this.cameras.main;camera.setZoom(Math.max(.7,1-Math.log1p(s.tree)*.035));camera.centerOn(cp.x,cp.y);
    if(motion?.moving){const angle=Math.atan2((motion.dx+motion.dz)*.42,(motion.dx-motion.dz)*.87);const octant=Math.round(angle/(Math.PI/4));this.walkDir=(6+octant+8)%8;this.walkPhase+=Math.hypot(motion.dx,motion.dz)*3.125}else this.walkPhase=0;this.player.setTexture("walk-"+directions[this.walkDir],Math.floor(this.walkPhase)%8).setDisplaySize(1.75*UNIT,1.75*UNIT).setPosition(p.x,p.y-UNIT*.03).setDepth(p.y).setAngle(0);this.shadow.setPosition(p.x,p.y).setDepth(p.y-.1);
    if(s.w!==this.lastWorld){this.lastWorld=s.w;this.ground.setTint(s.w===0?0xffffff:rgb(D.worlds[s.w].ground));camera.setBackgroundColor(D.worlds[s.w].sky)}
    const st=treeStage(s.tree),tp=project(D.sites.tree);this.tree.setVisible(s.planted);if(this.tree.texture.key!==st.key)this.tree.setTexture(st.key);this.size(this.tree,st.height);this.tree.setAngle(Math.sin(this.elapsed*1.4)*.5);this.treeName.setPosition(tp.x,tp.y-(s.planted?st.height*UNIT:UNIT)-8).setText(s.planted?`${E.stage(s)} · ${s.tree.toFixed(2)}m`:'种植点');
    for(const [i,m] of this.mobs.entries()){const ok=E.available(s,i),e=s.enemy?.i===i?s.enemy:null;m.body.setVisible(ok);m.hp.setVisible(ok).setScale(e?Math.max(0,e.hp/e.max):1,1);m.name.setVisible(ok||s.tree>=2).setText((ok?'':'未解锁 · ')+D.zones[i].name+(e?.windup?' · 重击预警':''));m.ring.setVisible(ok||s.tree>=2).setFillStyle(e?.windup?0xe0523d:0xd5ba65,e?.windup ? .5 : ok ? .18 : .08)}
   }
   floating(x:number,z:number,value:string,color:string){const p=project({x,z}),t=this.text(p.x,p.y-UNIT*1.6,value,color);this.tweens.add({targets:t,y:t.y-55,alpha:0,duration:1100,onComplete:()=>t.destroy()})}
   water(x:number,z:number,from?:Point){const end=project({x,z}),start=project(from??{x,z});for(let i=0;i<5;i++){const d=this.add.image(start.x,start.y-UNIT*.7,'water').setDisplaySize(11,16).setDepth(6000).setAlpha(.9);this.tweens.add({targets:d,x:end.x,y:end.y,delay:i*30,duration:420,ease:'Sine.In',alpha:.4,onComplete:()=>d.destroy()})}const ripple=this.add.ellipse(end.x,end.y,14,7,0x7cd7ed,.2).setStrokeStyle(2,0xa5edff,.8).setDepth(end.y+.2);this.tweens.add({targets:ripple,scale:3,alpha:0,delay:400,duration:450,onComplete:()=>ripple.destroy()})}
   pickWorld(x:number,y:number):Point{const h=host.getBoundingClientRect(),r=game!.canvas.getBoundingClientRect(),localX=(x+h.left-r.left)*WIDTH/r.width,localY=(y+h.top-r.top)*HEIGHT/r.height;const p=this.cameras.main.getWorldPoint(localX,localY);return unproject(p.x,p.y)}
   siteAt(x:number,y:number):string|null{const p=this.pickWorld(x,y);for(const [id,site] of Object.entries(D.sites))if(Math.hypot(p.x-site.x,p.z-site.z)<=site.radius)return id;return null}
  }
  try{game=new Phaser.Game({type:Phaser.WEBGL,parent:host,width:WIDTH,height:HEIGHT,backgroundColor:'#6b9375',render:{antialias:true,pixelArt:false},scale:{mode:Phaser.Scale.FIT,autoCenter:Phaser.Scale.CENTER_BOTH,width:WIDTH,height:HEIGHT},scene:[Village],banner:false})}catch(e){fail(e)}
 });
}
