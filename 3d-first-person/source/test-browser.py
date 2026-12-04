from playwright.sync_api import sync_playwright
from pathlib import Path
p=Path('/mnt/data/endless-seed-first-person.html')
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',headless=True,args=['--no-sandbox','--disable-gpu'])
 page=b.new_page(viewport={'width':1920,'height':1080},device_scale_factor=1);errors=[];page.on('pageerror',lambda e:errors.append(str(e)))
 page.set_content(p.read_text());page.wait_for_function('window.sceneStatus && sceneStatus.triangles>0',timeout=20000);page.screenshot(path='/mnt/data/first-person-ground.png',timeout=15000)
 start=page.evaluate('sceneStatus.position[2]');page.keyboard.down('w');page.wait_for_timeout(700);page.keyboard.up('w');page.wait_for_timeout(250);assert page.evaluate('sceneStatus.position[2]')<start-.1
 page.mouse.move(960,540);page.mouse.down();page.mouse.move(960,850);page.mouse.up();page.wait_for_timeout(250);assert page.evaluate('sceneStatus.pitch')<-.2;page.screenshot(path='/mnt/data/first-person-look-down.png',timeout=15000)
 page.mouse.move(960,540);page.mouse.down();page.mouse.move(960,90);page.mouse.up();page.wait_for_timeout(250);assert page.evaluate('sceneStatus.pitch')>.2;page.screenshot(path='/mnt/data/first-person-look-up.png',timeout=15000)
 page.evaluate("document.exitPointerLock();document.getElementById('reset').click()") ;page.wait_for_timeout(400);assert abs(page.evaluate('sceneStatus.position[2]')-5.8)<.01
 assert not errors,errors;print('PASS browser: movement, mouse pitch up/down, reset, no page errors',flush=True);b.close()
