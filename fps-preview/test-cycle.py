from playwright.sync_api import sync_playwright
from pathlib import Path
import math,json
html=Path('/mnt/data/seed-cycle-work/fps-preview/index.html').read_text();a='window.addEventListener("pagehide",persistPlanting);'
html=html.replace(a,'''window.__testPose=(x,z,a,b)=>{pos={x,z};yaw=a;pitch=b;eyeY=ForestGeometry.height(x,z)+eyeHeight;keys.clear();lastPickAt=-Infinity};window.__testBlocked=blocked;window.__testRay=()=>{let {eye,dir}=cameraRay();let origin=spoutWorld(eye,dir,.48),aim=interaction.trace(eye,dir),t=aim?.point||eye.map((a,i)=>a+dir[i]*2.5);return {aim:aim?.target?.id,point:aim?.point,origin,hit:interaction.trace(origin,u(s(t,origin)))} };'''+a)
with sync_playwright() as p:
 b=p.chromium.launch(executable_path='/usr/bin/chromium',headless=True,args=['--no-sandbox','--disable-gpu','--disable-dev-shm-usage']);page=b.new_page(viewport={'width':640,'height':360});errors=[];page.on('pageerror',lambda e:errors.append(str(e)))
 def start(saved=[]):
  page.evaluate("saved=>{window.__saveMap=new Map(saved);Object.defineProperty(window,'localStorage',{configurable:true,value:{getItem:k=>__saveMap.get(k)??null,setItem:(k,v)=>__saveMap.set(k,String(v)),removeItem:k=>__saveMap.delete(k)}})}",saved);page.set_content(html,timeout=45000);page.wait_for_function('window.sceneStatus',timeout=45000)
 def st():return page.evaluate('sceneStatus.planting')
 def stat():return page.evaluate('sceneStatus')
 def ground(x,z):return page.evaluate('([x,z])=>ForestGeometry.height(x,z)',[x,z])
 def aim(x,z,tx,ty,tz):
  y=ground(x,z)+1.65;a=math.atan2(tx-x,z-tz);pitch=math.atan2(ty-y,math.hypot(tx-x,tz-z));page.evaluate('a=>__testPose(...a)',[x,z,a,pitch]);page.wait_for_function('([x,z])=>Math.abs(sceneStatus.position.x-x)<.01 && Math.abs(sceneStatus.position.z-z)<.01',arg=[x,z],timeout=30000);page.wait_for_timeout(180)
 def lock():page.locator('#enter').click();page.wait_for_function('sceneStatus.locked',timeout=10000)
 def snap(name):page.screenshot(path='/mnt/data/seed-cycle-'+name+'.png',timeout=30000)
 def focus():return stat()['focus']
 def water():return st()['economy']['water']
 def fill(n):
  for _ in range(n):
   w=water();page.keyboard.press('e');page.wait_for_function('w=>sceneStatus.planting.economy.water>w',arg=w,timeout=15000)
 def pour(n):
  w=water();page.mouse.down();page.wait_for_function('w=>sceneStatus.planting.economy.water<=w',arg=w-n,timeout=35000);page.mouse.up();page.wait_for_timeout(150)
 start();print('START',stat()['renderer'],errors,flush=True);assert st()['seed']==1 and st()['plant'] is None;lock();page.mouse.move(320,180);snap('initial');z=stat()['position']['z'];page.keyboard.down('w');page.wait_for_timeout(1300);page.keyboard.up('w');assert stat()['position']['z']<z;assert stat()['speed']==3.2;print('PASS WASD',flush=True)
 aim(0,5.5,3.6,ground(3.6,-.5),-.5);page.keyboard.press('e');assert st()['seed']==1
 aim(3.6,1.0,3.6,ground(3.6,-.5),-.5);assert focus()['id']=='plot';page.keyboard.press('e');page.wait_for_function('sceneStatus.planting.seed===0',timeout=15000);assert st()['economy']['r']['xp']==0;page.wait_for_timeout(800);snap('can');print('PASS plant/equip',flush=True)
 aim(1.45,-1.4,1.45,ground(1.45,-3.45)+.85,-3.0);print('well focus',focus(),flush=True);assert focus()['id']=='well'
 page.keyboard.press('q');page.wait_for_function('sceneStatus.planting.equipped===null');page.keyboard.press('e');page.wait_for_timeout(900);assert water()==0;page.keyboard.press('q');page.wait_for_function('sceneStatus.planting.equipped==="starter-can"');page.keyboard.press('e');page.wait_for_function('sceneStatus.filling');aim(1.45,-1.4,1.45,10,-3);page.wait_for_function('!sceneStatus.filling');assert water()==0
 aim(1.45,-1.4,1.45,ground(1.45,-3.45)+.85,-3.0);fill(4);assert water()==4;assert st()['economy']['r']['xp']==0;page.keyboard.press('e');page.wait_for_timeout(800);assert water()==4;snap('well');print('PASS stow/cancel/full/fill',flush=True)
 aim(3.6,1.0,3.6,ground(3.6,-.5)+.06,-.5);print('ray',page.evaluate('__testRay()'),flush=True);assert focus()['id']=='plot';pour(4);e=st()['economy'];print('after pour',e['tree'],e['r']['xp'],flush=True);assert abs(e['tree']-.1)<1e-9 and e['r']['xp']==4;assert st()['plant']['stage']=='嫩芽';snap('sprout');print('PASS 4 drops sprout',flush=True)
 aim(1.45,-1.4,1.45,ground(1.45,-3.45)+.85,-3.0);fill(2);aim(3.6,1.0,3.6,10,-.5);pour(1);assert water()==1 and st()['economy']['r']['xp']==4;print('PASS invalid pour',flush=True)
 aim(3.6,1.0,3.6,ground(3.6,-.5)+.06,-.5);page.mouse.down();page.wait_for_timeout(50);page.mouse.up();assert water()==1;pour(1);assert st()['economy']['r']['xp']==5;assert abs(st()['economy']['tree']-.125)<1e-8;print('PASS repeat cycle/fast click',flush=True)
 page.wait_for_timeout(1200);save=page.evaluate('Array.from(__saveMap.entries())');before=st();page.goto('about:blank');start(save);after=st();assert after['economy']['r']==before['economy']['r'] and after['economy']['tree']==before['economy']['tree'] and after['economy']['water']==0 and after['seed']==0 and after['equipped']=='starter-can';assert abs(stat()['position']['x']-3.6)<.01 and abs(stat()['position']['z']-1)<.01;snap('restored');assert not errors,errors;print('PASS reload resources/pose/stage',flush=True)
 page.goto('about:blank');start([['endless-seed-fps-planting-v1',json.dumps({'version':1,'seed':0,'plant':{'id':'mystery-seed','plot':'plot','stage':'buried','growth':0,'x':3.6,'z':-.5}})]]);assert st()['seed']==0 and st()['economy']['tree']==0 and st()['equipped']=='starter-can';assert page.evaluate('__testBlocked(-3.8,1.8) && __testBlocked(1.45,-3.45)');assert not errors,errors;print('PASS v1 migration/collision bounds; no page errors',flush=True);b.close()
