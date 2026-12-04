"""Run against a locally served /fps-preview/. Fixtures exist only in Playwright."""
import argparse
import json
from math import atan2, hypot, isclose
from pathlib import Path

from playwright.sync_api import sync_playwright

parser = argparse.ArgumentParser()
parser.add_argument('--url', default='http://127.0.0.1:3000/fps-preview/')
parser.add_argument('--screenshots', type=Path, required=True)
parser.add_argument('--software', action='store_true', help='Use the compatibility renderer')
args = parser.parse_args()
args.screenshots.mkdir(parents=True, exist_ok=True)

save_key = 'endless-seed-fps-planting-v1'
thresholds = [0, .1, .5, 2, 5, 20, 55, 100]
anchor = 'window.addEventListener("pagehide",persistPlanting);'
fixtures = '''
window.growthQA = {
  pose(x,z,a,b) {
    if(blocked(x,z))throw Error('Camera fixture intersects a collider: '+x+','+z);
    pos={x,z};yaw=a;pitch=b;eyeY=ForestGeometry.height(x,z)+eyeHeight;lastPickAt=-Infinity;
  },
  inspect() {
    const model=V.groups.models[shownStage];
    return {stage:shownStage, height:model.height, parts:model.parts, blend:plantBlend};
  },
  applySave(save) {
    localStorage.setItem(SAVE_KEY,JSON.stringify(save));
    planting=loadPlanting();
    shownStage=previousStage=stageIndex();transitionStart=-Infinity;plantBlend=1;
    showMound=!!planting.plant;showWet=false;
    syncHeld();heldLabel();lastPickAt=-Infinity;
  },
  blocked, advance,
  pick(eye,dir) {return interaction.pick(eye,dir)},
  previewPour() {
    const {eye,dir}=cameraRay(), aim=interaction.trace(eye,dir);
    if(!aim)return null;
    const origin=spoutWorld(eye,dir,.48);
    const hit=interaction.trace(origin,u(s(aim.point,origin)));
    return {aim:aim.target?.id, impact:hit?.point, index:hit?.index, valid:isWaterableBase(hit)};
  }
};
'''

with sync_playwright() as playwright:
    launch_args = ['--no-sandbox']
    launch_args += ['--disable-gpu', '--disable-webgl'] if args.software else [
        '--use-angle=swiftshader', '--enable-unsafe-swiftshader',
    ]
    browser = playwright.chromium.launch(executable_path='/usr/bin/chromium', args=launch_args)
    context = browser.new_context(viewport={'width': 960, 'height': 540})
    page = context.new_page()
    page.set_default_timeout(90000)
    errors = []
    page.on('pageerror', lambda error: errors.append(str(error)))

    def instrument(route):
        response = route.fetch()
        html = response.text()
        assert html.count(anchor) == 1
        route.fulfill(response=response, body=html.replace(anchor, fixtures + anchor))

    page.route(args.url, instrument)
    page.goto(args.url)
    page.wait_for_function('window.sceneStatus')
    expected_renderer = 'CPU 3D compatibility' if args.software else 'WebGL2'
    assert page.evaluate('sceneStatus.renderer') == expected_renderer

    def aim(x, z, tx, ty, tz):
        y = page.evaluate('([x,z]) => ForestGeometry.height(x,z) + 1.65', [x, z])
        pose = [x, z, atan2(tx-x, z-tz), atan2(ty-y, hypot(tx-x, tz-z))]
        page.evaluate('pose=>growthQA.pose(...pose)', pose)

    def snap(name):
        page.screenshot(path=args.screenshots / f'{name}.png')

    def snapshot():
        return page.evaluate('sceneStatus.planting')

    def load(save):
        page.evaluate('save=>growthQA.applySave(save)', save)
        page.wait_for_function('growth=>sceneStatus.planting.economy.tree===growth', arg=save['economy']['tree'])

    save = snapshot()
    save['seed'] = 0
    save['equipped'] = 'starter-can'
    save['camera'] = None
    save['plant'] = {'id':'mystery-seed', 'plot':'plot', 'stage':'buried', 'growth':0, 'x':3.6, 'z':-.5}
    save['economy']['planted'] = True

    ground = page.evaluate('ForestGeometry.height(3.6,-.5)')
    for index, threshold in enumerate(thresholds):
        save['economy']['tree'] = save['plant']['growth'] = threshold
        load(save)
        model = page.evaluate('growthQA.inspect()')
        assert model['stage'] == index and model['parts']['stem']['end'] > model['parts']['stem']['start']
        if index < 3:
            aim(3.6,.85,3.6,ground+[.08,.15,.54][index],-.5)
        elif index < 5:
            aim(2.2,4.0,3.6,ground+[1.4,2.8][index-3],-.5)
        else:
            aim(-.2,5.8,3.6,[6.0,12.0,17.0][index-5],-.5)
        snap(f'{index:02d}-stage')
        assert page.evaluate('sceneStatus.eyeHeight===1.65 && sceneStatus.error===0')
        assert page.evaluate('!growthQA.blocked(-4.37,3.35) && !growthQA.blocked(-3.28,-2.38) && !growthQA.blocked(1.45,-1.4)')
        assert page.evaluate('growthQA.blocked(3.6,-.5)') == (index > 0)
        persisted = page.evaluate('key=>JSON.parse(localStorage.getItem(key))', save_key)
        assert isclose(persisted['economy']['tree'], threshold)
        print(f'PASS stage {index}: {model["height"]} m, doorways, plot collision and save', flush=True)

    # Common location and fixed orientation for direct world-scale comparison.
    for index in [1, 4, 7]:
        save['economy']['tree'] = save['plant']['growth'] = thresholds[index]
        load(save)
        aim(-.65,6.3,1.2,3.2,-.5)
        snap(f'scale-{index}')

    page.set_viewport_size({'width': 640, 'height': 360})

    # Cross a threshold via the normal first-person left-mouse pour path.
    save['economy']['tree'] = save['plant']['growth'] = .08
    save['economy']['water'] = 1
    load(save)
    page.locator('#enter').click()
    page.wait_for_function('sceneStatus.locked')
    page.mouse.move(320,180)
    aim(3.6,1,3.6,ground+.06,-.5)
    page.mouse.down()
    page.wait_for_function('sceneStatus.planting.economy.water===0')
    page.mouse.up()
    assert isclose(snapshot()['economy']['tree'], .105)
    assert page.evaluate('growthQA.inspect().stage') == 1
    page.wait_for_function('growthQA.inspect().blend===1')
    print('PASS live threshold crossing at .105 m', flush=True)
    assert snapshot()['economy']['r']['xp'] == 1

    # On the largest plant, aim at the low stem from outside its collision radius.
    save['economy']['tree'] = save['plant']['growth'] = 100
    save['economy']['water'] = 0
    load(save)
    well_y = page.evaluate('ForestGeometry.height(1.45,-3.45)') + .85
    aim(1.45,-1.4,1.45,well_y,-3)
    page.wait_for_function('sceneStatus.focus?.id==="well"')
    page.keyboard.press('e')
    page.wait_for_function('sceneStatus.planting.economy.water===1')
    aim(3.6,2.8,3.6,ground+.46,-.5)
    impact = page.evaluate('growthQA.previewPour()')
    assert impact and impact['valid'], impact
    page.mouse.down()
    page.wait_for_function('sceneStatus.planting.economy.water===0')
    page.mouse.up()
    assert isclose(snapshot()['economy']['tree'],100.025)
    page.reload()
    page.wait_for_function('window.sceneStatus')
    assert isclose(snapshot()['economy']['tree'], 100.025)
    assert snapshot()['economy']['r']['xp'] == 1
    intervals = page.evaluate("""async () => {
      const times = [];
      await new Promise(resolve => {
        function sample(time) {
          times.push(time);
          if (times.length < 13) requestAnimationFrame(sample);
          else resolve();
        }
        requestAnimationFrame(sample);
      });
      return times.slice(1).map((time,index) => time-times[index]);
    }""")
    print(f'{expected_renderer} final-stage frame interval median: {sorted(intervals)[len(intervals)//2]:.1f} ms', flush=True)
    assert not errors, errors
    print('PASS live threshold crossing, final-stage well and watering, and WebGL error checks', flush=True)
