const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const os = require('node:os');
const { execFileSync } = require('node:child_process');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');
const webRoot = path.resolve(__dirname, '../LauncherGo.ServerMapHost/WebRoot');

async function main() {
  const temporary = await fs.mkdtemp(path.join(os.tmpdir(), 'servermap-scene-browser-'));
  const fixture = path.join(temporary, 'scene.glb');
  execFileSync('dotnet', ['test', 'LauncherGo.Tests/LauncherGo.Tests.csproj', '--no-restore', '--filter', 'FullyQualifiedName~SceneMeshTests', '-v:q'], {
    cwd: path.resolve(__dirname, '..'), env: { ...process.env, SERVERMAP_SCENE_FIXTURE: fixture }, stdio: 'pipe'
  });
  const glb = await fs.readFile(fixture);
  const browser = await chromium.launch({ headless: true, args: ['--enable-unsafe-swiftshader'] });
  try {
    for (const mobile of [false, true]) {
      const page = await browser.newPage({ viewport: mobile ? { width: 390, height: 844 } : { width: 1280, height: 800 }, hasTouch: mobile, isMobile: mobile });
      let visible = true, requests = 0, atlasRequests = 0, generation = 'one', chunkState = 'waiting-assets'; const errors = [];
      page.on('pageerror', error => errors.push(error.message));
      page.on('console', message=>{if(/Shader Error|VALIDATE_STATUS|GL_INVALID/.test(message.text()))errors.push(message.text());});
      await page.addInitScript(() => { window.EventSource = class extends EventTarget { constructor() { super(); window.testEvents = this; } close() {} }; });
      await page.route('http://scene.test/**', async route => {
        const url = new URL(route.request().url());
        const json = value => route.fulfill({ json: value });
        if (url.pathname === '/api/v1/settings') return json({ enable3d: true, enable2d: true, sceneProtocol: 1 });
        if (url.pathname === '/api/v1/3d/manifest') return json({ protocol: 1, height: 256, items: visible ? [{ x: -1, y: 2, z: -2, state: chunkState, version: generation, material: 'abcd1234', triangles: 2 }] : [] });
        if (url.pathname.endsWith('.glb')) { requests++; return route.fulfill({ body: glb, contentType: 'model/gltf-binary' }); }
        if (url.pathname.endsWith('/atlas.png')) {atlasRequests++;return route.fulfill({ path: path.join(webRoot, 'assets/icons/spawn.png'), contentType: 'image/png' });}
        if (url.pathname === '/api/v1/map/metadata') return json({ maxZoom: 12, maxZoomOut: 8, spawn: { x: -32, z: -64 }, center: { x: -32, z: -64 }, colormapReady: true, tileVersion: 'test', colorVersion: 'test' });
        if (url.pathname === '/api/v1/height') return json({ x: -32, y: 64, z: -64 });
        if (url.pathname === '/api/v1/layers/manifest') return json({ layers: [{ id: 'spawn', visible: true }, { id: 'pois', visible: true }] });
        if (url.pathname.startsWith('/api/v1/layers/')) return json({ type: 'FeatureCollection', features: visible && url.pathname.endsWith('/pois') ? [{ type: 'Feature', geometry: { type: 'Point', coordinates: [-32, -64] }, properties: { name: 'Scene landmark', y: 65 } }] : [] });
        if (url.pathname === '/api/v1/auth/me') return json({ authenticated: false });
        if (url.pathname === '/api/v1/announcement') return json({ html: '' });
        if (url.pathname === '/api/v1/render-progress') return json({ phase: 'idle' });
        if (url.pathname.startsWith('/api/v1/tiles/')) return route.fulfill({ path: path.join(webRoot, 'assets/icons/spawn.png'), contentType: 'image/png' });
        if (url.pathname.startsWith('/api/')) return json([]);
        const relative = url.pathname === '/' ? 'index.html' : decodeURIComponent(url.pathname.slice(1));
        const file = path.join(webRoot, relative);
        const type = file.endsWith('.js') ? 'text/javascript' : file.endsWith('.css') ? 'text/css' : file.endsWith('.html') ? 'text/html' : file.endsWith('.png') ? 'image/png' : 'image/svg+xml';
        try { return await route.fulfill({ body: await fs.readFile(file), contentType: type }); }
        catch { return route.fulfill({ status: 404 }); }
      });
      await page.goto('http://scene.test/');
      await page.waitForSelector('body.scene-active');
      await page.waitForFunction(() => /Chunks: 1|区块: 1/.test(document.querySelector('#sceneMessage').textContent));
      assert(requests > 0, 'Browser must load the C# GLB fixture');
      await page.waitForFunction(() => /正在等待客户端材质|Waiting for client textures/.test(document.querySelector('#sceneMessage').textContent));
      await page.waitForSelector('#sceneLabels .scene-label');
      if(process.env.SERVERMAP_SCENE_SCREENSHOTS){await fs.mkdir(process.env.SERVERMAP_SCENE_SCREENSHOTS,{recursive:true});await page.screenshot({path:path.join(process.env.SERVERMAP_SCENE_SCREENSHOTS,mobile?'mobile.png':'desktop.png')});}
      await page.locator('#sceneMode').click();
      if (mobile) await page.waitForSelector('#sceneTouch:not([hidden])');
      else { await page.keyboard.down('KeyW'); await page.waitForTimeout(150); await page.keyboard.up('KeyW'); }
      await page.locator('#sceneToggle').click();
      assert.equal(await page.locator('body.scene-active').count(), 0);
      await page.reload();
      await page.waitForSelector('#sceneToggle:not([hidden])');
      assert.equal(await page.locator('body.scene-active').count(), 0, 'Explicit 2D preference must survive reload');
      await page.goto('http://scene.test/?view=3d');
      await page.waitForSelector('body.scene-active');
      await page.waitForFunction(() => /Chunks: 1|区块: 1/.test(document.querySelector('#sceneMessage').textContent));
      const before = requests, texturesBefore = atlasRequests; generation = 'two'; chunkState = 'ready';
      await page.evaluate(() => window.testEvents.dispatchEvent(new Event('scene')));
      await page.waitForFunction(() => /Chunks: 1|区块: 1/.test(document.querySelector('#sceneMessage').textContent));
      await page.waitForTimeout(1000); assert(requests > before, 'Changed mesh must reload');assert.equal(atlasRequests,texturesBefore,'Mesh replacement must reuse the shared atlas');
      await page.waitForFunction(() => !/正在等待客户端材质|Waiting for client textures/.test(document.querySelector('#sceneMessage').textContent));
      visible = false;
      await page.evaluate(() => window.testEvents.dispatchEvent(new Event('visibility')));
      await page.waitForFunction(() => /Chunks: 0|区块: 0/.test(document.querySelector('#sceneMessage').textContent));
      assert.equal(await page.locator('#sceneLabels .scene-label').count(), 0, 'Revoked markers must be cleared');
      await page.addInitScript(() => { const original=HTMLCanvasElement.prototype.getContext;HTMLCanvasElement.prototype.getContext=function(type,...args){return type.startsWith('webgl')?null:original.call(this,type,...args);}; });
      await page.reload();
      await page.waitForFunction(() => /3D 启动失败|3D unavailable/.test(document.querySelector('#sceneMessage')?.textContent||''));
      assert.equal(await page.locator('body.scene-active').count(),0,'WebGL failure must fall back to 2D');
      assert.deepEqual(errors, []);
      await page.close();
    }
    console.log('3D browser checks passed: real GLB, desktop/mobile, default mode, flight, 2D preference, URL override, mesh updates, privacy reset.');
  } finally { await browser.close(); await fs.rm(temporary, { recursive: true, force: true }); }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
