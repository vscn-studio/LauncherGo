// The 2D page remains the source of account, coordinate and marker policy.
// GPU state is isolated here and released when switching back to 2D.
const bridge = window.ServerMapSceneBridge;
if (bridge) boot().catch(error => console.error('ServerMap 3D initialization:', error));

async function boot() {
  const zh = () => bridge.language() === 'zh';
  const text = (cn, en) => zh() ? cn : en;
  const api = `${bridge.api}/3d`;
  const storeKey = `servermap-scene:${location.host}${bridge.api}`;
  const preference = {
    get() { try { return localStorage.getItem(storeKey); } catch { return null; } },
    set(value) { try { localStorage.setItem(storeKey, value); } catch {} }
  };
  const toggle = document.createElement('button'); toggle.id = 'sceneToggle'; toggle.textContent = '3D'; toggle.hidden = true;
  const host = document.createElement('div'); host.id = 'sceneView'; host.hidden = true;
  const labels = document.createElement('div'); labels.id = 'sceneLabels'; host.append(labels);
  const panel = document.createElement('section'); panel.id = 'scenePanel'; panel.hidden = true;
  panel.innerHTML = `<div class="scene-row"><strong>3D</strong><button id="sceneMode" type="button"></button><label><span id="sceneSpeedLabel"></span> <input id="sceneSpeed" type="range" min="4" max="128" value="24"></label></div>
    <div id="sceneMessage" role="status"></div><form id="sceneJump" class="scene-row"><label>X <input name="x" type="number" required></label><label>Y <input name="y" type="number" required></label><label>Z <input name="z" type="number" required></label><button type="submit">↗</button></form>
    <details><summary id="sceneHelpLabel"></summary><p id="sceneHelp"></p></details>
    <details id="sceneAdmin" hidden><summary id="sceneDebugLabel"></summary><div class="scene-row"><button data-action="save"></button><button data-action="rebuild"></button><button data-action="pregenerate"></button><button data-action="assets"></button></div><pre id="sceneDebug"></pre></details>`;
  document.body.append(host, panel, toggle);
  const sceneRow=document.createElement('li');sceneRow.id='sceneRenderer';sceneRow.hidden=true;sceneRow.textContent=text('3D 立体地图','3D map');document.querySelector('#renderers')?.prepend(sceneRow);
  const message = panel.querySelector('#sceneMessage'), debug = panel.querySelector('#sceneDebug');
  const modeButton = panel.querySelector('#sceneMode'), jump = panel.querySelector('#sceneJump');
  panel.querySelector('#sceneSpeedLabel').textContent = text('速度', 'Speed');
  panel.querySelector('#sceneHelpLabel').textContent = text('操作说明', 'Controls');
  panel.querySelector('#sceneDebugLabel').textContent = text('管理员调试', 'Administrator diagnostics');
  panel.querySelector('#sceneHelp').textContent = text('拖动旋转，滚轮缩放。飞行模式：按住右键观察，WASD 移动，Q/E 降低/升高，Shift 加速。X/Z 为相对出生点坐标。复杂地图工具请切回 2D。', 'Drag to orbit; scroll to zoom. Flight: hold right mouse to look, WASD to move, Q/E down/up, Shift to accelerate. X/Z are relative to spawn. Use 2D for advanced map tools.');
  const buttonNames = { save: ['保存并刷新', 'Save & refresh'], rebuild: ['重建视野', 'Rebuild view'], pregenerate: ['预生成视野', 'Pre-generate view'], assets: ['重新采集', 'Recapture assets'] };
  for (const button of panel.querySelectorAll('[data-action]')) button.textContent = text(...buttonNames[button.dataset.action]);
  let THREE, OrbitControls, GLTFLoader, renderer, camera, controls, scene, celestial;
  let active = false, activating = false, flight = false, looking = false, height = 1024, generation = 0, initialized = false;
  let anchor = { x: 0, y: 0, z: 0 }, lastManifest = 0, lastMarkers = 0, manifestBusy = false, inFlight = 0;
  let manifestController, markerController, nextPoll = 0, frameTime = performance.now(), frames = 0, fps = 0, fpsTime = frameTime;
  let chunks = new Map(), wanted = new Map(), keys = new Set(), fetches = new Set(), textureCache = new Map(), textureLoads = new Map();
  let ambient = .28, environment = null, celestialMoonPhase = NaN;
  const lightMaterials = new Set();
  const markerHeights=new Map();
  let markerData = [], syncingMap = false, failure = '', stateCounts = {}, authKey = '';
  const mobile = matchMedia('(pointer:coarse)').matches;
  const radius = mobile ? 64 : 128, concurrency = 2, memoryBudget = (mobile ? 96 : 256) * 1024 * 1024;
  let downloadRetryAt = 0;
  const absolute = () => camera ? { x: camera.position.x + anchor.x, y: camera.position.y + anchor.y, z: camera.position.z + anchor.z } : { x: 0, y: 0, z: 0 };
  const center = () => flight ? absolute() : { x: controls.target.x + anchor.x, y: controls.target.y + anchor.y, z: controls.target.z + anchor.z };
  const query = () => { const p = center(); return new URLSearchParams({ x: Math.round(p.x), y: Math.max(0, Math.min(height - 1, Math.round(p.y))), z: Math.round(p.z), radius, hideRegions: bridge.hideRegions() ? 1 : 0 }); };
  const request = async (url, options = {}) => {
    const response = await fetch(url, { cache: 'no-store', ...options });
    if (!response.ok) { const error = Error(`${response.status} ${await response.text()}`); error.status = response.status; throw error; }
    return response;
  };
  function discTexture(kind, phase = 0) {
    const canvas = document.createElement('canvas'); canvas.width = canvas.height = 128;
    const ctx = canvas.getContext('2d'); const center = 64;
    const gradient = ctx.createRadialGradient(center, center, 8, center, center, 62);
    if (kind === 'sun') { gradient.addColorStop(0, 'rgba(255,250,205,1)'); gradient.addColorStop(.55, 'rgba(255,211,92,.96)'); gradient.addColorStop(1, 'rgba(255,180,40,0)'); }
    else { gradient.addColorStop(0, 'rgba(242,245,255,1)'); gradient.addColorStop(.72, 'rgba(189,204,235,.96)'); gradient.addColorStop(1, 'rgba(130,155,205,0)'); }
    ctx.fillStyle = gradient; ctx.fillRect(0, 0, 128, 128);
    if (kind === 'moon') {
      // A soft dark overlay approximates the phase while preserving a single
      // cached texture per environment update.
      const amount = Math.max(0, Math.min(1, Number(phase) / 8));
      ctx.globalCompositeOperation = 'source-atop'; ctx.fillStyle = 'rgba(12,20,42,.88)';
      ctx.beginPath(); ctx.ellipse(64 + (amount - .5) * 95, 64, 52, 58, 0, 0, Math.PI * 2); ctx.fill(); ctx.globalCompositeOperation = 'source-over';
    }
    const texture = new THREE.CanvasTexture(canvas); texture.colorSpace = THREE.SRGBColorSpace; return texture;
  }
  function setupEnvironment() {
    if (!THREE || !scene) return;
    celestial?.traverse(object => { object.material?.map?.dispose?.(); object.geometry?.dispose?.(); });
    if (celestial) scene.remove(celestial);
    celestial = new THREE.Group(); celestial.renderOrder = -10;
    const sun = new THREE.Sprite(new THREE.SpriteMaterial({ map: discTexture('sun'), transparent: true, depthWrite: false, depthTest: false }));
    sun.scale.setScalar(22); sun.userData.kind = 'sun'; celestial.add(sun);
    const moon = new THREE.Sprite(new THREE.SpriteMaterial({ map: discTexture('moon', environment?.moon?.phase || 0), transparent: true, depthWrite: false, depthTest: false }));
    moon.scale.setScalar(14); moon.userData.kind = 'moon'; celestial.add(moon); celestialMoonPhase = Number(environment?.moon?.phase || 0);
    const stars = new THREE.BufferGeometry(); const positions = new Float32Array(420 * 3); const random = (() => { let n = 0x5eeda11; return () => ((n = Math.imul(1664525, n) + 1013904223) >>> 0) / 4294967296; })();
    for (let i = 0; i < 420; i++) { const y = random() * 2 - 1, a = random() * Math.PI * 2, r = Math.sqrt(1 - y * y); positions[i * 3] = Math.cos(a) * r * 480; positions[i * 3 + 1] = y * 480; positions[i * 3 + 2] = Math.sin(a) * r * 480; }
    stars.setAttribute('position', new THREE.BufferAttribute(positions, 3));
    const starPoints = new THREE.Points(stars, new THREE.PointsMaterial({ color: 0xffffff, size: 1.7, sizeAttenuation: false, transparent: true, depthWrite: false, depthTest: false, opacity: Number(environment?.sky?.stars ?? 1) }));
    starPoints.userData.kind = 'stars'; celestial.add(starPoints); scene.add(celestial);
    updateEnvironment();
  }
  function updateEnvironment() {
    if (!THREE || !scene || !celestial) return;
    const sun = environment?.sun || { x: .4, y: .8, z: .25 }, moon = environment?.moon || { x: -.4, y: -.8, z: -.25 };
    const sunDirection = new THREE.Vector3(Number(sun.x) || .4, Number(sun.y) || .8, Number(sun.z) || .25).normalize();
    const moonDirection = new THREE.Vector3(Number(moon.x) || -.4, Number(moon.y) || -.8, Number(moon.z) || -.25).normalize();
    celestial.position.copy(camera.position); celestial.children.find(x => x.userData.kind === 'sun')?.position.copy(sunDirection).multiplyScalar(420);
    celestial.children.find(x => x.userData.kind === 'moon')?.position.copy(moonDirection).multiplyScalar(420);
    const stars = celestial.children.find(x => x.userData.kind === 'stars'); if (stars?.material) stars.material.opacity = Number(environment?.sky?.stars ?? 1);
    const phase = Number(environment?.moon?.phase || 0), moonSprite = celestial.children.find(x => x.userData.kind === 'moon');
    if (moonSprite?.material && Number.isFinite(phase) && Math.abs(phase - celestialMoonPhase) > .08) { moonSprite.material.map?.dispose?.(); moonSprite.material.map = discTexture('moon', phase); moonSprite.material.needsUpdate = true; celestialMoonPhase = phase; }
    const day = environment?.sky?.day || '#a8bfd0'; scene.background = new THREE.Color(day); scene.fog = new THREE.Fog(day, radius * .75, radius * 1.75);
    for (const uniforms of lightMaterials) { uniforms.sceneSunDirection.value.copy(sunDirection); uniforms.sceneMoonLight.value = Math.max(0, Number(environment?.moon?.brightness || 0)); }
  }
  function disposeTexture(texture){texture.dispose();texture.image?.close?.();}
  function release(entry) {
    scene?.remove(entry.object);
    entry.object.traverse(object => {
      object.geometry?.dispose();
      for (const material of Array.isArray(object.material) ? object.material : object.material ? [object.material] : []) material.dispose();
    });
  }
  function clear() {
    generation++; manifestController?.abort(); markerController?.abort(); manifestBusy = false;
    for (const controller of fetches) controller.abort(); fetches.clear();
    for (const entry of chunks.values()) release(entry); chunks.clear(); wanted.clear();
    for (const texture of textureCache.values()) disposeTexture(texture); textureCache.clear(); textureLoads.clear();
    markerData = []; labels.replaceChildren(); markerHeights.clear(); nextPoll = 0;
  }
  function textureBytes() { let total = 0; for (const t of textureCache.values()) total += (t.image?.width || 0) * (t.image?.height || 0) * 4; return total; }
  function prune() {
    const used = new Set(); for (const e of chunks.values()) for (const key of e.textures) used.add(key);
    for (const [key, texture] of textureCache) if (!used.has(key) && inFlight===0) { disposeTexture(texture); textureCache.delete(key); }
    let total = [...chunks.values()].reduce((sum, entry) => sum + entry.bytes, 0) + textureBytes();
    const p = center();
    for (const [key, entry] of [...chunks].sort((a,b) => distance(b[1].item,p)-distance(a[1].item,p))) {
      if (wanted.has(key) && total <= memoryBudget) continue;
      release(entry); chunks.delete(key); total -= entry.bytes; retryAfter.set(key,performance.now()+10000);
    }
  }
  const distance = (item, p) => Math.hypot(item.x*32+16-p.x, item.y*32+16-p.y, item.z*32+16-p.z);
  function rebase() {
    if (Math.hypot(camera.position.x, camera.position.z) < 512) return;
    const offset = new THREE.Vector3(Math.floor(camera.position.x/32)*32, 0, Math.floor(camera.position.z/32)*32);
    anchor.x += offset.x; anchor.z += offset.z; camera.position.sub(offset); controls.target.sub(offset);
    for (const entry of chunks.values()) entry.object.position.sub(offset);
  }
  async function moveTo(x, z, requestedY) {
    if (!active || !Number.isFinite(x+z)) return;
    const epoch = generation;
    let y = requestedY;
    if (!Number.isFinite(y)) {
      try { y = (await (await request(`${bridge.api}/height?x=${x}&z=${z}`)).json()).y; }
      catch { y = Math.min(height-1, height/2); }
    }
    if (!active || epoch !== generation) return;
    y = Math.max(0,Math.min(height-1,y));
    controls.target.set(x-anchor.x,y-anchor.y,z-anchor.z);
    camera.position.set(x-anchor.x+(flight?0:35),y-anchor.y+(flight?8:45),z-anchor.z+(flight?0:35));
    camera.lookAt(controls.target); controls.update(); rebase(); nextPoll = 0;
    const spawn = bridge.spawn(); jump.elements.x.value = Math.round(x-spawn.x); jump.elements.y.value = Math.round(y); jump.elements.z.value = Math.round(z-spawn.z);
  }
  async function enable(persist = true) {
    if (active || activating) return;
    activating = true; toggle.disabled = true;
    try {
      const settings = await (await request(`${bridge.api}/settings`)).json();
      height = Math.max(32, Number(settings.sceneHeight || 256));
      ambient = Math.max(0, Math.min(1, Number(settings.sceneAmbientLight ?? .28))); environment = settings.environment || environment;
      if (!settings.enable3d) throw Error(text('服务端未开启 3D', '3D is disabled on this server'));
      if (!THREE) {
        [THREE, { OrbitControls }, { GLTFLoader }] = await Promise.all([
          import('../vendor/three/build/three.module.js'), import('../vendor/three/examples/jsm/controls/OrbitControls.js'), import('../vendor/three/examples/jsm/loaders/GLTFLoader.js')]);
      }
      renderer = new THREE.WebGLRenderer({ antialias: !mobile, alpha: false }); renderer.setPixelRatio(Math.min(devicePixelRatio, mobile?1.5:2));
      renderer.setSize(innerWidth,innerHeight); renderer.outputColorSpace = THREE.SRGBColorSpace;
      host.prepend(renderer.domElement); renderer.domElement.addEventListener('webglcontextlost', event => { event.preventDefault(); disable(text('WebGL 上下文丢失，已切回 2D', 'WebGL context lost; switched to 2D')); });
      scene = new THREE.Scene();
      camera = new THREE.PerspectiveCamera(65,innerWidth/innerHeight,.1,1024);
      controls = new OrbitControls(camera,renderer.domElement); controls.enableDamping = true; controls.maxDistance = radius; controls.minDistance = 1;
      setupEnvironment();
      controls.addEventListener('change', () => { lastManifest = Math.min(lastManifest,performance.now()-1000); });
      const c = bridge.center(); anchor = {x:Math.floor(c.x/32)*32,y:0,z:Math.floor(c.z/32)*32};
      document.querySelectorAll('#renderers li').forEach(row=>row.classList.toggle('active',row===sceneRow));
      panel.dataset.failed='false';
      active = true; host.hidden = panel.hidden = false; document.body.classList.add('scene-active'); toggle.textContent = '2D'; failure = '';
      modeButton.textContent = text('切换飞行', 'Fly'); flight = false; controls.enabled = true;
      installPointer(renderer.domElement);
      await moveTo(c.x,c.z); if (persist) preference.set('3d');
      renderer.setAnimationLoop(frame);
    } catch (error) { disable(text('3D 启动失败，已切回 2D：', '3D unavailable; switched to 2D: ')+error.message); }
    finally { activating = false; toggle.disabled = false; }
  }
  function disable(reason = '') {
    if (active) { const p=center(); syncingMap=true; bridge.setCenter(p.x,p.z); syncingMap=false; }
    active = false; keys.clear(); clear(); lightMaterials.clear(); celestial?.traverse(object => { object.material?.map?.dispose?.(); object.material?.dispose?.(); object.geometry?.dispose?.(); }); celestial = null; controls?.dispose(); renderer?.setAnimationLoop(null); renderer?.dispose(); renderer?.domElement.remove(); renderer=null;
    document.body.classList.remove('scene-active'); host.hidden = true; panel.hidden = !reason; toggle.textContent = '3D';
    document.querySelectorAll('#renderers li').forEach(row=>row.classList.toggle('active',row.dataset.renderer===bridge.renderer()));
    panel.dataset.failed=reason?'true':'false';
    if (reason) message.textContent = reason;
  }
  sceneRow.onclick=()=>enable();
  toggle.onclick = () => { if (active) { disable(); preference.set('2d'); } else enable(); };
  modeButton.onclick = () => {
    flight = !flight; controls.enabled = !flight; modeButton.textContent = flight ? text('切换环绕','Orbit') : text('切换飞行','Fly');
    if (!flight) { const direction=new THREE.Vector3();camera.getWorldDirection(direction);controls.target.copy(camera.position).addScaledVector(direction,24);controls.update(); }
  };
  jump.onsubmit = event => { event.preventDefault();const spawn=bridge.spawn();moveTo(Number(jump.elements.x.value)+spawn.x,Number(jump.elements.z.value)+spawn.z,Number(jump.elements.y.value)); };
  function installPointer(canvas) {
    canvas.oncontextmenu = event => event.preventDefault();
    canvas.addEventListener('pointerdown',event=>{if(flight&&(event.button===2||event.pointerType==='touch')){looking=true;canvas.setPointerCapture(event.pointerId);}});
    canvas.addEventListener('pointerup',()=>looking=false);canvas.addEventListener('lostpointercapture',()=>looking=false);
    canvas.addEventListener('pointermove',event=>{
      if(!flight||!looking)return;
      const rotation=new THREE.Euler().setFromQuaternion(camera.quaternion,'YXZ');rotation.y-=event.movementX*.003;rotation.x=Math.max(-1.55,Math.min(1.55,rotation.x-event.movementY*.003));camera.quaternion.setFromEuler(rotation);
    });
  }
  document.addEventListener('keydown',event=>{if(active&&flight&&!event.target.closest('input,textarea,select,[contenteditable],dialog')){keys.add(event.code);if(['KeyW','KeyA','KeyS','KeyD','KeyQ','KeyE'].includes(event.code))event.preventDefault();}});
  document.addEventListener('keyup',event=>keys.delete(event.code));window.addEventListener('blur',()=>keys.clear());
  const touch=document.createElement('div');touch.id='sceneTouch';
  for(const [label,key] of [['↑','KeyE'],['▲','KeyW'],['↓','KeyQ'],['◀','KeyA'],['▼','KeyS'],['▶','KeyD']]){const b=document.createElement('button');b.textContent=label;b.onpointerdown=event=>{event.preventDefault();keys.add(key);b.setPointerCapture(event.pointerId);};b.onpointerup=b.onlostpointercapture=()=>keys.delete(key);touch.append(b);}host.append(touch);
  window.addEventListener('resize',()=>{if(!active)return;camera.aspect=innerWidth/innerHeight;camera.updateProjectionMatrix();renderer.setSize(innerWidth,innerHeight);});
  for(const button of panel.querySelectorAll('[data-action]'))button.onclick=async()=>{
    button.disabled=true;try{await request(`${api}/admin/${button.dataset.action}?${query()}`,{method:'POST',headers:{'X-ServerMap-Request':'1'}});message.textContent=text('请求已提交，等待更新。','Request submitted; waiting for updates.');nextPoll=0;}catch(error){message.textContent=error.message;}finally{button.disabled=false;}
  };
  async function manifest(now) {
    if(manifestBusy||now<nextPoll)return;manifestBusy=true;lastManifest=now;nextPoll=now+2000;
    const epoch=generation;const controller=new AbortController();manifestController=controller;
    try{
      const data=await(await request(`${api}/manifest?${query()}`,{signal:controller.signal})).json();
      if(epoch!==generation||!active)return;height=data.height; if(data.environment){environment=data.environment;updateEnvironment();}
      wanted=new Map(data.items.map(item=>[`${item.x}_${item.y}_${item.z}`,item]));stateCounts={};
      for(const item of wanted.values())stateCounts[item.state]=(stateCounts[item.state]||0)+1;
      for(const [key,entry]of chunks)if(!wanted.has(key)||wanted.get(key).state==='empty'){release(entry);chunks.delete(key);}
      failure='';prune();pump();
    }catch(error){if(error.name!=='AbortError')failure=error.message;}
    finally{if(epoch===generation)manifestBusy=false;}
  }
  const loading=new Set(), retryAfter=new Map();
  function pump(){
    if(!active||performance.now()<downloadRetryAt)return;const p=center();
    const frustum=new THREE.Frustum().setFromProjectionMatrix(new THREE.Matrix4().multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse));
    const candidates=[...wanted].filter(([key,item])=>item.version&&item.state!=='empty'&&chunks.get(key)?.item.version!==item.version&&!loading.has(key)&&(retryAfter.get(key)||0)<performance.now());
    candidates.sort((a,b)=>{
      const visible=item=>frustum.intersectsSphere(new THREE.Sphere(new THREE.Vector3(item.x*32+16-anchor.x,item.y*32+16-anchor.y,item.z*32+16-anchor.z),28));
      return Number(visible(b[1]))-Number(visible(a[1]))||distance(a[1],p)-distance(b[1],p);
    });
    for(const [key,item]of candidates){if(inFlight>=concurrency)break;loadChunk(key,item);}
  }
  async function loadChunk(key,item){
    inFlight++;loading.add(key);const epoch=generation;const controller=new AbortController();fetches.add(controller);
    try{
      const response=await request(`${api}/chunks/${key}.glb?v=${item.version}&hideRegions=${bridge.hideRegions()?1:0}`,{signal:controller.signal});
      if(response.status===202)throw Error('Mesh pending');const bytes=await response.arrayBuffer();
      const loader=new GLTFLoader();
      loader.register(parser=>({name:'ServerMapSharedTextures',loadTexture(index){
        const definition=parser.json.textures[index],identity=definition.name||`${item.material}:${index}`;
        if(epoch===generation&&textureCache.has(identity))return Promise.resolve(textureCache.get(identity));
        if(epoch===generation&&textureLoads.has(identity))return textureLoads.get(identity);
        const task=parser.loadTexture(index).then(texture=>{if(epoch===generation&&texture){texture.generateMipmaps=false;textureCache.set(identity,texture);}return texture;}).finally(()=>{if(epoch===generation)textureLoads.delete(identity);});
        if(epoch===generation)textureLoads.set(identity,task);return task;
      }}));
      const gltf=await loader.parseAsync(bytes,location.origin+location.pathname.replace(/[^/]*$/,''));
      let size=0;const used=new Set();
      gltf.scene.traverse(object=>{
        if(object.geometry)for(const a of Object.values(object.geometry.attributes))size+=a.array.byteLength;
        if(object.geometry?.index)size+=object.geometry.index.array.byteLength;
        for(const material of Array.isArray(object.material)?object.material:object.material?[object.material]:[]){
          if(material.map){const identity=material.map.name||`${item.material}:${material.map.image?.width}:${material.map.image?.height}`;used.add(identity);
            if(epoch===generation&&textureCache.has(identity)){const shared=textureCache.get(identity);if(material.map!==shared)disposeTexture(material.map);material.map=shared;}else if(epoch===generation){material.map.generateMipmaps=false;textureCache.set(identity,material.map);}else disposeTexture(material.map);}
          if(material.transparent)material.depthWrite=false;
          if(object.geometry?.hasAttribute('_light')){
            material.vertexColors=false;
            material.onBeforeCompile=shader=>{
              shader.uniforms.sceneAmbient={value:ambient}; shader.uniforms.sceneSunDirection={value:new THREE.Vector3(.4,.8,.25)}; shader.uniforms.sceneMoonLight={value:0};
              lightMaterials.add(shader.uniforms);
              shader.vertexShader=shader.vertexShader.replace('#include <common>','#include <common>\nattribute vec4 _light; varying vec4 sceneLight; varying vec3 sceneNormal;').replace('#include <begin_vertex>','#include <begin_vertex>\nsceneLight=_light;sceneNormal=normal;');
              shader.fragmentShader=shader.fragmentShader.replace('#include <common>','#include <common>\nuniform float sceneAmbient; uniform vec3 sceneSunDirection; uniform float sceneMoonLight; varying vec4 sceneLight; varying vec3 sceneNormal;').replace('#include <color_fragment>','float sunDiffuse=max(0.0,dot(normalize(sceneNormal),normalize(sceneSunDirection))); float nightLight=sceneMoonLight*max(0.0,dot(normalize(sceneNormal),normalize(-sceneSunDirection))); diffuseColor.rgb *= clamp(sceneLight.rgb + vec3(max(sceneAmbient,sceneLight.a*(0.28+0.72*sunDiffuse)+nightLight*.12)),0.0,1.0);');
            };
            material.customProgramCacheKey=()=> 'servermap-scene-light-2';
          }
        }
      });
      const entry={item,object:gltf.scene,bytes:size,textures:used};
      if(epoch!==generation||!active||wanted.get(key)?.version!==item.version){release(entry);return;}
      if(chunks.has(key))release(chunks.get(key));entry.object.position.set(item.x*32-anchor.x,item.y*32-anchor.y,item.z*32-anchor.z);scene.add(entry.object);chunks.set(key,entry);failure='';prune();
    }catch(error){if(error.name!=='AbortError'){retryAfter.set(key,performance.now()+5000);if(error.status===429)downloadRetryAt=performance.now()+1500;else if(error.status!==409)failure=error.message;}}
    finally{fetches.delete(controller);loading.delete(key);inFlight--;if(active)prune();pump();}
  }
  async function markers(now){
    lastMarkers=now;const epoch=generation;const p=center();const bbox=[p.x-radius,p.z-radius,p.x+radius,p.z+radius].join(',');
    markerController?.abort();const controller=new AbortController();markerController=controller;
    try{
      const collections=await Promise.all(['players','spawn','pois'].filter(name=>bridge.layerVisible(name)).map(async name=>({name,data:await(await request(`${bridge.api}/layers/${name}?bbox=${bbox}`,{signal:controller.signal})).json()})));
      if(epoch!==generation||!active)return;labels.replaceChildren();markerData=[];
      for(const {name,data}of collections)for(const feature of (data.features||[])){
        if(feature.geometry?.type!=='Point')continue;const c=feature.geometry.coordinates;const props=feature.properties||{};
        const x=Number(c[0]),z=Number(c[1]),heightKey=`${x},${z}`,needsHeight=props.y==null&&c.length<3,y=Number(props.y??c[2]??markerHeights.get(heightKey)??p.y)+3;if(!Number.isFinite(x+y+z))continue;
        const label=document.createElement('span');label.className='scene-label';label.textContent=props.name||props.title||name;labels.append(label);markerData.push({x,y,z,label,heightKey,needsHeight});
      }
      await Promise.all(markerData.filter(m=>m.needsHeight&&!markerHeights.has(m.heightKey)).slice(0,8).map(async marker=>{try{const h=await(await request(`${bridge.api}/height?x=${marker.x}&z=${marker.z}`,{signal:controller.signal})).json();if(epoch===generation&&Number.isFinite(h.y)){if(markerHeights.size>2048)markerHeights.clear();markerHeights.set(marker.heightKey,h.y);marker.y=h.y+3;}}catch{}}));
      if(bridge.auth().admin){const status=await(await request(`${api}/status`,{signal:controller.signal})).json();if(epoch===generation)debug.textContent=JSON.stringify(status,null,2);}
    }catch(error){if(error.name!=='AbortError')console.debug('3D markers',error.message);}
  }
  function frame(now){
    if(!active)return;const dt=Math.min(.05,(now-frameTime)/1000);frameTime=now; updateEnvironment();
    const currentAuth=JSON.stringify(bridge.auth());if(authKey!==currentAuth){authKey=currentAuth;clear();}
    panel.querySelector('#sceneAdmin').hidden=!bridge.auth().admin;touch.hidden=!flight;
    if(flight){const forward=new THREE.Vector3();camera.getWorldDirection(forward);const right=new THREE.Vector3().crossVectors(forward,camera.up).normalize();const delta=new THREE.Vector3();
      delta.addScaledVector(forward,Number(keys.has('KeyW'))-Number(keys.has('KeyS')));delta.addScaledVector(right,Number(keys.has('KeyD'))-Number(keys.has('KeyA')));delta.y+=Number(keys.has('KeyE'))-Number(keys.has('KeyQ'));
      if(delta.lengthSq())camera.position.addScaledVector(delta.normalize(),dt*Number(panel.querySelector('#sceneSpeed').value)*(keys.has('ShiftLeft')?4:1));
      camera.position.y=Math.max(1,Math.min(height+128,camera.position.y));
    }else controls.update();
    rebase();camera.updateMatrixWorld();
    if(!document.hidden){manifest(now);if(now-lastMarkers>3000)markers(now);pump();renderer.render(scene,camera);}
    if(now-fpsTime>=1000){fps=Math.round(frames*1000/(now-fpsTime));frames=0;fpsTime=now;
      const waitingAssets=stateCounts['waiting-assets']>0?text('\n正在等待客户端材质或模型；黑色区域是缺失贴图。请让装有新版地图模组的管理员客户端保持在线，采集完成后自动更新。','\nWaiting for client textures or models; black areas have missing textures. Keep an administrator client with the updated map mod online; the scene updates after capture.') : '';
      const p=absolute(),spawn=bridge.spawn();message.textContent=`X ${Math.round(p.x-spawn.x)} · Y ${Math.round(p.y)} · Z ${Math.round(p.z-spawn.z)}\n${fps} FPS · ${renderer.info.render.triangles.toLocaleString()} △ · ${Math.round((textureBytes()+[...chunks.values()].reduce((s,e)=>s+e.bytes,0))/1048576)} MiB\n${text('区块','Chunks')}: ${chunks.size} · ${Object.entries(stateCounts).map(([k,v])=>`${k}:${v}`).join(' ')}${waitingAssets}${failure?'\n'+failure:''}`;}
    frames++;
    for(const marker of markerData){const point=new THREE.Vector3(marker.x-anchor.x,marker.y-anchor.y,marker.z-anchor.z).project(camera);marker.label.hidden=point.z< -1||point.z>1||Math.abs(point.x)>1||Math.abs(point.y)>1;marker.label.style.left=`${(point.x+1)*innerWidth/2}px`;marker.label.style.top=`${(1-point.y)*innerHeight/2}px`;}
  }
  bridge.events.addEventListener('scene',()=>nextPoll=0);
  bridge.events.addEventListener('scene-config',event=>{const data=JSON.parse(event.data);toggle.hidden=sceneRow.hidden=!data.enabled;if(!data.enabled&&active)disable(text('服务端已关闭 3D，已切回 2D','Server disabled 3D; switched to 2D'));});
  for(const event of ['visibility','regions','exploration','settings'])bridge.events.addEventListener(event,()=>{if(active)clear();});
  bridge.events.addEventListener('error',()=>{if(active)clear();});
  window.addEventListener('servermap-privacy',()=>{if(active)clear();});
  bridge.onMove(()=>{if(active&&!syncingMap){const p=bridge.center();moveTo(p.x,p.z);}});
  for(const element of document.querySelectorAll('#renderers li[data-renderer]'))element.addEventListener('click',()=>{if(active){disable();preference.set('2d');}});
  const start=async()=>{
    if(initialized||!bridge.ready())return;initialized=true;
    try{const settings=await(await request(`${bridge.api}/settings`)).json();if(!settings.enable3d)return;toggle.hidden=sceneRow.hidden=false;
      const explicit=new URLSearchParams(location.search).get('view');const choice=explicit==='2d'||explicit==='3d'?explicit:preference.get()||'3d';
      if(choice==='3d')await enable(!explicit);
    }catch(error){console.debug('3D settings',error.message);}
  };
  const readyTimer=setInterval(()=>{if(bridge.ready()){clearInterval(readyTimer);start();}},250);start();
}
