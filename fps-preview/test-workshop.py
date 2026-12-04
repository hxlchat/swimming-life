from playwright.sync_api import sync_playwright
from pathlib import Path
import math,json
html=Path(__file__).with_name('index.html').read_text();a='window.addEventListener("pagehide",persistPlanting);'
html=html.replace(a,'''window.__testPose=(x,z,a,b)=>{pos={x,z};yaw=a;pitch=b;eyeY=ForestGeometry.height(x,z)+eyeHeight;keys.clear();lastPickAt=-Infinity};window.__testBlocked=blocked;window.__testAdvance=advance;window.__testStats=()=>activeStats(planting);window.__testJournal=()=>journalKind;window.__testModel=()=>TOOLS[planting.tool.id].model;window.__testInside=()=>[inHouse(),inForge()];window.__testSave=()=>persistPlanting();'''+a)
with sync_playwright() as p:
 b=p.chromium.launch(executable_path='/usr/bin/chromium',headless=True,args=['--no-sandbox','--disable-gpu','--disable-dev-shm-usage']);page=b.new_page(viewport={'width':640,'height':360});errors=[];page.on('pageerror',lambda e:(errors.append(str(e)),print('PAGEERROR',e,flush=True)))
 def start(saved=[]):
  page.evaluate("saved=>{window.__saveMap=new Map(saved);Object.defineProperty(window,'localStorage',{configurable:true,value:{getItem:k=>__saveMap.get(k)??null,setItem:(k,v)=>__saveMap.set(k,String(v)),removeItem:k=>__saveMap.delete(k)}})}",saved);page.set_content(html,timeout=45000);page.wait_for_function('window.sceneStatus',timeout=45000)
 def st():return page.evaluate('sceneStatus.planting')
 def stat():return page.evaluate('sceneStatus')
 def ground(x,z):return page.evaluate('([x,z])=>ForestGeometry.height(x,z)',[x,z])
 def aim(x,z,tx,ty,tz):
  y=ground(x,z)+1.65;a=math.atan2(tx-x,z-tz);pitch=math.atan2(ty-y,math.hypot(tx-x,tz-z));page.evaluate('a=>__testPose(...a)',[x,z,a,pitch]);page.wait_for_function('([x,z])=>Math.abs(sceneStatus.position.x-x)<.01 && Math.abs(sceneStatus.position.z-z)<.01',arg=[x,z],timeout=30000);page.wait_for_timeout(150)
 def lock():
  page.locator('#enter').click();page.wait_for_function('sceneStatus.locked',timeout=10000)
 def snap(name):page.screenshot(path='/mnt/data/seed-workshop-'+name+'.png',timeout=30000)
 def focus():return stat()['focus']
 def water():return st()['economy']['water']
 def xp():return st()['economy']['r']['xp']
 def fill(n):
  for _ in range(n):
   w=water();page.keyboard.press('e');page.wait_for_function('w=>sceneStatus.planting.economy.water>w',arg=w,timeout=15000)
 def pour(n):
  w=water();page.mouse.down();page.wait_for_function('w=>sceneStatus.planting.economy.water<=w',arg=w-n,timeout=35000);page.mouse.up();page.wait_for_timeout(120)
 def well():aim(1.45,-1.4,1.45,ground(1.45,-3.45)+.85,-3.0);assert focus()['id']=='well',focus()
 def plot():aim(3.6,1.0,3.6,ground(3.6,-.5)+.06,-.5);assert focus()['id']=='plot',focus()
 def close():page.locator('#journal .close').click();lock();page.mouse.move(320,180)
 def openForge():
  aim(-3.28,-2.38,-3.28,ground(-3.28,-3.18)+1.18,-3.02);print('forge focus',focus(),page.evaluate('__testInside()'),flush=True);assert focus()['id']=='forge' and page.evaluate('__testInside()[1]');page.keyboard.press('e');page.wait_for_function('__testJournal()==="forge"');page.wait_for_timeout(250)
 def openRack():
  aim(-4.37,2.15,-4.72,ground(-4.72,.69)+1.08,.69);print('rack focus',focus(),page.evaluate('__testInside()'),flush=True);assert focus()['id']=='rack' and page.evaluate('__testInside()[0]');page.keyboard.press('e');page.wait_for_function('__testJournal()==="rack"');page.wait_for_timeout(200)
 start();assert st()['seed']==1;lock();page.mouse.move(320,180);snap('initial');plot();page.keyboard.press('e');page.wait_for_function('sceneStatus.planting.seed===0');assert xp()==0;print('PASS plant',flush=True)
 # Live full loop on original rates, repeated 18 valid drops to pay skill and tool.
 for n in [4,4,4,4,2]:
  well();fill(n);plot();pour(n);print('earned',xp(),flush=True)
 assert xp()==18 and abs(st()['economy']['tree']-.45)<1e-9;print('PASS live water loop 18 drops',flush=True)
 page.keyboard.press('k');page.wait_for_function('__testJournal()==="skills"');snap('skills');page.locator('#journal .line').filter(has_text='根须吸水').get_by_role('button').click();page.wait_for_function('sceneStatus.planting.economy.skills.rootswater===1');assert xp()==8 and abs(page.evaluate('__testStats().growth')-.0375)<1e-9;print('PASS personal skill',flush=True);close()
 # Entrance collision integration with real collision/movement function in isolated harness.
 aim(-4.37,4.0,-4.37,1,2);page.evaluate('__testAdvance(0,-1.75)');page.wait_for_function('sceneStatus.position.z<2.4');assert page.evaluate('__testInside()[0]');assert page.evaluate('__testBlocked(-5.6,2) && !__testBlocked(-4.37,3.35)');snap('interior');openRack();snap('rack');close();print('PASS doorway and rack',flush=True)
 openForge();snap('shop');page.locator('#journal .line').filter(has_text='木桶（带浇水嘴）').get_by_role('button',name='购买 8 经验').click();page.wait_for_function('!!sceneStatus.planting.inventory.bucket');assert xp()==0 and page.evaluate('__testStats().waterPerClick')==1;page.locator('#journal .line').filter(has_text='木桶（带浇水嘴）').get_by_role('button',name='装备',exact=True).click();page.wait_for_function('sceneStatus.planting.equipped==="bucket"');assert page.evaluate('__testStats().waterPerClick')==3 and page.evaluate('__testModel()')=='wood';print('PASS purchase/equip, no stacked stats',flush=True);close();snap('wood-can')
 well();fill(1);assert water()==3;plot();pour(3);assert xp()==3 and abs(st()['economy']['tree']-.5625)<1e-8;print('PASS new tool and growth to seedling',flush=True);snap('seedling')
 page.evaluate('__testSave()');saved=page.evaluate('Array.from(__saveMap.entries())');old=st();page.goto('about:blank');start(saved);assert st()['economy']['r']==old['economy']['r'] and st()['economy']['tree']==old['economy']['tree'] and st()['inventory']==old['inventory'] and st()['equipped']=='bucket' and st()['economy']['skills']['rootswater']==1;assert water()==0;print('PASS save/restore skills inventory and growth',flush=True)
 # Separate QA fixture exercises expensive tool upgrade and iron change without altering production state.
 for k,v in saved:
  o=json.loads(v);o['economy']['r']['xp']=100;fixture=[[k,json.dumps(o)]]
 page.goto('about:blank');start(fixture);lock();page.mouse.move(320,180);openForge();page.locator('#journal .line').filter(has_text='木桶（带浇水嘴）').get_by_role('button',name='强化 Lv.0 · 10 XP').click();page.wait_for_function('sceneStatus.planting.inventory.bucket.upgrade===1');assert xp()==90 and page.evaluate('__testStats().waterPerClick')==5;page.locator('#journal .line').filter(has_text='铁制浇水壶').get_by_role('button',name='购买 24 经验').click();page.wait_for_function('!!sceneStatus.planting.inventory.wateringCan');assert xp()==66;page.locator('#journal .line').filter(has_text='铁制浇水壶').get_by_role('button',name='装备',exact=True).click();page.wait_for_function('sceneStatus.planting.equipped==="wateringCan"');assert page.evaluate('__testStats().waterPerClick')==1 and abs(page.evaluate('__testStats().growth')-.04625)<1e-9;close();snap('iron-can');assert not errors,errors;print('PASS isolated upgrade/iron replacement, no page errors',flush=True);b.close()
