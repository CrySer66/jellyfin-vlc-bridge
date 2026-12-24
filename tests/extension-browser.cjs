// Optional local integration test. Runs only against fixtures in a temporary
// Chromium profile. The native host and Jellyfin are simulated, not registered.
const assert = require('node:assert/strict');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const { chromium } = require('playwright');

async function run() {
  const browser = await chromium.launch({ channel: 'chrome', headless: true });
  try {
    const page = await browser.newPage({ viewport: { width: 1100, height: 780 } });
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    page.setDefaultTimeout(4000);
    const file = p => pathToFileURL(path.resolve(__dirname, p)).href;
    const button = page.locator('#jellyfin-vlc-bridge-button');
    const launch = page.locator('.jellyfin-vlc-dialog__launch');
    const plays = () => page.evaluate(() => fixtureMessages.filter(m => m.type === 'play'));
    async function open(query) {
      await page.goto(file('extension-fixture.html') + '?id=one&' + query);
      await page.locator('#jellyfin-vlc-bridge-button[data-state="ready"]').waitFor();
    }
    await open('type=Movie');
    await button.click();
    await launch.waitFor();
    assert.equal((await plays()).length, 0);
    await launch.click();
    assert.equal((await plays()).length, 1);

    await open('type=Movie&quick=1');
    await button.evaluate(el => el.click());
    assert.equal((await plays()).length, 0);
    await button.dblclick();
    await page.locator('[data-state=success]').waitFor();
    assert.equal((await plays()).length, 1);
    assert.equal((await plays())[0].startMode, 'resume');
    assert.equal(await launch.count(), 0);

    await open('type=Movie&quick=1&remember=true');
    await button.click({ modifiers:['Shift'] });
    await launch.waitFor();
    assert.equal((await plays()).length, 0);
    await page.keyboard.press('Escape');
    assert.equal(await launch.count(), 0);

    await open('type=Movie&quick=1&versions=1');
    await button.click();
    await page.locator('.jellyfin-vlc-dialog__source-select').selectOption('uhd');
    assert.equal((await plays()).length, 0);
    await launch.click();
    assert.equal((await plays())[0].mediaSourceId, 'uhd');

    await open('type=Series&quick=1');
    await button.click();
    await launch.waitFor();
    assert.equal((await plays()).length, 0);
    await open('type=Series&quick=1&remember=true');
    await button.click();
    await page.locator('[data-state=success]').waitFor();
    assert.equal((await plays())[0].scope, 'all');
    assert.equal((await plays())[0].startMode, 'restart');

    await open('type=Movie&quick=1&delay=440');
    await button.click();
    await page.evaluate(() => { location.hash = '#/details?id=other'; });
    await page.locator('[data-item-id=other]').waitFor();
    await page.waitForTimeout(500);
    assert.equal((await plays()).length, 0);

    await open('type=Movie&quick=1&error=server_timeout&retryOnce=1');
    await button.click();
    await page.getByRole('alert').waitFor();
    assert.equal(await launch.isDisabled(), true);
    await page.locator('.jellyfin-vlc-dialog__retry').click();
    await launch.click();
    assert.equal((await plays()).length, 1);

    await open('type=Movie&quick=1&playError=source_changed');
    await button.click();
    await page.getByRole('alert').waitFor();
    assert.equal((await plays()).length, 1);
    await page.locator('.jellyfin-vlc-dialog__retry').click();
    await page.locator('.jellyfin-vlc-dialog__launch:enabled').waitFor();
    assert.equal((await plays()).length, 1);
    await open('type=Movie&legacy=1');
    await button.click();
    await launch.click();
    assert.equal((await plays()).length, 1);

    for (const language of ['fr','en','es']) {
      const messages = require('../browser-extension/_locales/' + language + '/messages.json');
      const popup = await browser.newPage({ viewport: { width:384, height:600 } });
      popup.on('pageerror', e => errors.push(e.message));
      await popup.addInitScript(({messages,language}) => {
        globalThis.chrome = {
          i18n: { getUILanguage: () => language, getMessage: (k,x) => messages[k]?.message.replace('$VERSION$',x).replace('$1',x) },
          runtime:{
            getManifest: () => ({ version:'1.12.0' }),
            sendMessage(request, cb) {
              cb({ ok:true, response: { bridgeVersion:'1.24.0', jellyfinConnected:true,
                vlcReady:true, supportsPlaybackTest:true, quickPlay:request.quickPlay || false } });
            }
          }
        };
      }, {messages,language});
      await popup.goto(file('../browser-extension/popup.html'));
      await popup.locator('#quick').check({timeout:3000});
      assert.equal(await popup.locator('#status-detail').textContent(), messages.quickPlayReady.message);
      await popup.locator('#sample').click();
      assert.equal(await popup.locator('#status-detail').textContent(), messages.testSuccess.message);
      assert.ok(await popup.evaluate(() => document.documentElement.scrollWidth <= 384 &&
        document.querySelector('#sample').getBoundingClientRect().bottom <= 600));
      if (process.env.BRIDGE_PREVIEW_DIR) await popup.screenshot({
        path:path.join(process.env.BRIDGE_PREVIEW_DIR, language + '-popup.png'), fullPage:true
      });
      await popup.close();
    }
    assert.deepEqual(errors, []);
    console.log('OK Chrome: options, single click, double click, Shift, versions, series, navigation, retry, legacy and three languages.');
  } finally { await browser.close(); }
}
run().catch(error => { console.error(error); process.exitCode = 1; });
