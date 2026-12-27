// Launch the real WebGL player in Chromium, not just validate artifact bytes.
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { createReadStream, statSync } from 'node:fs';
import { resolve, extname, sep } from 'node:path';
import { createRequire } from 'node:module';
import { waitForRealMovement } from './smoke-progress.mjs';
const require=createRequire(import.meta.url);
const { chromium }=require(process.env.LOBO_PLAYWRIGHT_MODULE || 'playwright-core');
const root=resolve(process.env.LOBO_PUBLIC_DIR || 'public');
const types={'.html':'text/html','.js':'application/javascript','.wasm':'application/wasm','.data':'application/octet-stream','.css':'text/css','.json':'application/json','.jpg':'image/jpeg','.png':'image/png','.mp4':'video/mp4'};
const server=createServer((req,res)=>{
  const pathname=new URL(req.url,'http://localhost').pathname;
  if(pathname==='/fixture'&&process.env.LOBO_BACKUP_PROBE==='1'){res.writeHead(200,{'Content-Type':'text/html'});res.end('<!doctype html><title>Local save test</title>');return;}
  const file=resolve(root,'.'+pathname);
  try {
    if(!file.startsWith(root+sep)||!statSync(file).isFile())throw Error('not found');
    const size=statSync(file).size;
    const type=types[extname(file)]||'application/octet-stream';
    const match=extname(file)==='.mp4'&&/^bytes=(\d+)-(\d*)$/.exec(req.headers.range||'');
    if(match){const start=Number(match[1]),end=match[2]?Math.min(Number(match[2]),size-1):size-1;
      if(start>=size||end<start){res.writeHead(416,{'Content-Range':'bytes */'+size});res.end();return;}
      res.writeHead(206,{'Content-Type':type,'Accept-Ranges':'bytes','Content-Range':`bytes ${start}-${end}/${size}`,'Content-Length':end-start+1});createReadStream(file,{start,end}).pipe(res);
    }else{res.writeHead(200,{'Content-Type':type,'Content-Length':size,'Cache-Control':'no-store','Accept-Ranges':'bytes'});createReadStream(file).pipe(res);}
  } catch { res.writeHead(404);res.end(); }
});
await new Promise(r=>server.listen(0,'127.0.0.1',r));
let browser;
try {
  browser=await chromium.launch({executablePath:process.env.LOBO_CHROME_PATH||'google-chrome',headless:true,
    args:['--no-sandbox','--disable-dev-shm-usage','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
  const page=await browser.newPage({viewport:{width:1000,height:700}});
  const errors=[];
  page.on('pageerror',e=>errors.push(String(e)));
  page.on('dialog',async d=>{errors.push(d.message());await d.dismiss();});
  const requested=[];
  page.on('request',req=>{if(req.url().includes('/unity/Build/'))requested.push(req.url());});
  await page.goto(`http://127.0.0.1:${server.address().port}/unity/index.html`,{timeout:120000});
  await page.waitForFunction(()=>document.documentElement.dataset.loboReady==='true'||document.documentElement.dataset.loboFailed==='true',{},{timeout:180000});
  assert.equal(await page.locator('html').getAttribute('data-lobo-ready'),'true','Unity must actually initialize');
  const commit=process.env.GITHUB_SHA;
  if(commit)for(const path of ['unity.loader.js','unity.framework.js','unity.data','unity.wasm'])assert.ok(requested.some(u=>u.includes(path+'?v='+commit)),`Player requested mixed version: ${path}`);
  // createUnityInstance can resolve while the splash is still visible. Wait
  // for the actual Unity UI to publish a laid-out local solo control.
  const scene=async name=>page.waitForFunction(value=>document.documentElement.dataset.loboScene===value||document.documentElement.dataset.loboFailed==='true',name,{timeout:180000});
  const clickVisible=async(prefix='loboVisible')=>{
    await page.waitForFunction(key=>{
      const d=document.documentElement.dataset;const x=Number(d[key+'X']),y=Number(d[key+'Y']);
      const c=document.querySelector('#unity-canvas')?.getBoundingClientRect();
      return c&&c.width>0&&c.height>0&&Number.isFinite(x)&&Number.isFinite(y)&&x>0&&x<1&&y>0&&y<1;
    },prefix,{timeout:30000});
    const coords=await page.evaluate(key=>{
      const d=document.documentElement.dataset;
      const c=document.querySelector('#unity-canvas').getBoundingClientRect();
      return {x:c.left+Number(d[key+'X'])*c.width,y:c.top+Number(d[key+'Y'])*c.height};
    },prefix);
    console.log('Clicking laid-out Unity control at',coords.x,coords.y);
    assert.ok(Number.isFinite(coords.x)&&Number.isFinite(coords.y),'Unity control coordinates must be finite');
    await page.mouse.click(coords.x,coords.y);
  };
  await scene('production-selector');
  await page.screenshot({path:'/tmp/lobo-adventure-selector.png',timeout:60000});
  await clickVisible('loboAdventure');await scene('adventure-menu');
  await clickVisible('loboAdventureStart');await scene('adventure-intro');
  await page.waitForFunction(()=>document.documentElement.dataset.loboIntroPrepared==='1'&&Number(document.documentElement.dataset.loboIntroSeconds)>0.1,{},{timeout:20000});
  assert.ok(requested.some(u=>u.includes('/adventure-intro-9736b60e03ee.mp4')),'New game must request the original portrait prologue');
  assert.ok(!requested.some(u=>/\/adventure-trailer-[a-f0-9]{12}\.mp4(?:\?|$)/.test(u)),'Menu trailer must not play automatically for a new game');
  await page.screenshot({path:'/tmp/lobo-adventure-intro.png',timeout:60000});
  await clickVisible();await scene('adventure-active');
  console.log('Intro video actually prepared and advanced in Unity WebGL; skip opens adventure.');
  assert.equal(await page.locator('html').getAttribute('data-lobo-adventure-models'),'2','both 3D characters must be skinned');
  await page.waitForFunction(()=>{const d=document.documentElement.dataset;return Number(d.loboAdventureMissionBottom)<.24&&Number(d.loboAdventurePromptTop)>.65&&d.loboAdventureCombat==='0';},{},{timeout:20000});
  await page.screenshot({path:'/tmp/lobo-adventure-estate.png',timeout:60000});
  const startZ=Number(await page.locator('html').getAttribute('data-lobo-adventure-player-z'));
  assert.ok(Number.isFinite(startZ)&&Math.abs(startZ+33.3)<2,'new adventure must start near the shopping list, not the sky dome boundary');
  // Actual input, not synthetic save changes: atlas must pause movement and
  // accept an optional objective district pin on both viewport orientations.
  await clickVisible('loboAdventureMap');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureAtlas==='1'&&document.documentElement.dataset.loboAdventureModal==='1',{},{timeout:15000});
  await clickVisible('loboAdventureMapObjective');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureMapSelection==='estate',{},{timeout:15000});
  await page.screenshot({path:'/tmp/lobo-adventure-map-landscape.png',timeout:60000});
  await page.keyboard.down('w');await page.waitForTimeout(600);await page.keyboard.up('w');
  assert.ok(Math.abs(Number(await page.locator('html').getAttribute('data-lobo-adventure-player-z'))-startZ)<.08,'Atlas must freeze player movement');
  assert.equal(await page.locator('html').getAttribute('data-lobo-estate-clues'),'0','Atlas objective selection cannot award clues');
  await page.setViewportSize({width:390,height:844});
  await page.waitForTimeout(900);
  await page.screenshot({path:'/tmp/lobo-adventure-map-portrait.png',timeout:60000});
  await clickVisible('loboAdventureMapClear');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureMapSelection==='',{},{timeout:15000});
  await clickVisible('loboAdventureMapClose');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureAtlas==='0'&&document.documentElement.dataset.loboAdventureModal==='0',{},{timeout:15000});
  await page.setViewportSize({width:1000,height:700});
  await page.keyboard.press('m');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureAtlas==='1',{},{timeout:15000});
  await clickVisible('loboAdventureMapObjective');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureMapSelection==='estate',{},{timeout:15000});
  await page.keyboard.press('Escape');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureAtlas==='0'&&document.documentElement.dataset.loboAdventureModal==='0',{},{timeout:15000});
  console.log('Actual atlas: optional objective pin, portrait/landscape, movement paused, no awarded clues, keyboard map/escape.');
  await page.keyboard.down('w');
  try {
    await page.waitForFunction(z=>Math.abs(Number(document.documentElement.dataset.loboAdventurePlayerZ)-z)>.35,startZ,{timeout:15000});
    const positionAfterStart=await page.evaluate(()=>{const d=document.documentElement.dataset;return {x:Number(d.loboAdventurePlayerX),y:Number(d.loboAdventurePlayerY),z:Number(d.loboAdventurePlayerZ),focus:d.loboAdventureFocus};});
    console.log('Adventure start position after input:',positionAfterStart);
    assert.ok(Number.isFinite(positionAfterStart.y)&&positionAfterStart.y>-.6,'player must remain above the walkable floor after intro');
    await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureFocus==='estate-list',{},{timeout:20000});
  } finally {await page.keyboard.up('w');}
  await page.keyboard.press('e');
  await page.waitForFunction(()=>(Number(document.documentElement.dataset.loboEstateClues)&1)===1,{},{timeout:15000});
  await page.screenshot({path:'/tmp/lobo-adventure-clue.png',timeout:60000});
  await page.keyboard.press('i');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='1',{},{timeout:15000});
  await page.screenshot({path:'/tmp/lobo-adventure-bag.png',timeout:60000});
  await page.keyboard.press('i');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='0',{},{timeout:15000});
  await page.keyboard.press('j');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='1',{},{timeout:15000});
  await page.screenshot({path:'/tmp/lobo-adventure-open-cases.png',timeout:60000});
  await page.keyboard.press('j');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='0'&&document.documentElement.dataset.loboAdventureMapSelection==='estate',{},{timeout:15000});
  console.log('Actual Adventure 3D: opening and closing J preserves the tracked district.');
  await page.keyboard.press('k');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='1',{},{timeout:15000});
  await page.screenshot({path:'/tmp/lobo-adventure-commands.png',timeout:60000});
  console.log('Actual Adventure 3D: keyboard switches from bag to dog commands.');
  await page.keyboard.press('Escape');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='0',{},{timeout:15000});
  await page.keyboard.down('a');
  try{await waitForRealMovement({target:-3.85,sleep:ms=>page.waitForTimeout(ms),
    sample:()=>page.evaluate(()=>{const d=document.documentElement.dataset;return {x:Number(d.loboAdventurePlayerX),z:Number(d.loboAdventurePlayerZ),modal:d.loboAdventureModal,focus:d.loboAdventureFocus,visibility:document.visibilityState};})});}
  finally{await page.keyboard.up('a');}
  await page.keyboard.down('w');
  try{await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureFocus==='estate-halina',{},{timeout:20000});}
  finally{await page.keyboard.up('w');}
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureAction==='ROZMAWIAJ',{},{timeout:10000});
  await clickVisible('loboAdventureInteract');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='1',{},{timeout:15000});
  await clickVisible('loboAdventureAnswer');
  await clickVisible('loboAdventureUndo');
  await page.waitForFunction(()=>Number(document.documentElement.dataset.loboAdventureUndoX)<0,{},{timeout:10000});
  if(await page.evaluate(()=>Number(document.documentElement.dataset.loboEstateClues)&2))throw new Error('Cancel committed Halina clue');
  await clickVisible('loboAdventureAnswer');
  await page.waitForFunction(()=>Number(document.documentElement.dataset.loboAdventureUndoX)>0,{},{timeout:10000});
  await clickVisible('loboAdventureAnswer');
  await page.waitForFunction(()=>(Number(document.documentElement.dataset.loboEstateClues)&2)===2,{},{timeout:15000});
  await page.screenshot({path:'/tmp/lobo-adventure-dialogue.png',timeout:60000});
  await page.keyboard.press('Escape');
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='0',{},{timeout:15000});

  await clickVisible('loboAdventureExit');await scene('production-selector');
  if(process.env.LOBO_BACKUP_PROBE==='1'){
    // Real local save already holds both collected clues. Deliberately corrupt
    // only its primary JSON in this isolated Chromium profile, never a user save.
    const origin=`http://127.0.0.1:${server.address().port}`;
    await page.waitForTimeout(1000);await page.goto(origin+'/fixture');
    const changed=await page.evaluate(async()=>{
      const db=await new Promise((ok,no)=>{const r=indexedDB.open('/idbfs');r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});
      try{
        const keys=await new Promise((ok,no)=>{const r=db.transaction('FILE_DATA','readonly').objectStore('FILE_DATA').getAllKeys();r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});
        const key=keys.find(k=>String(k).endsWith('/PlayerPrefs'));if(!key)throw Error('real local PlayerPrefs missing');
        const old=await new Promise((ok,no)=>{const r=db.transaction('FILE_DATA','readonly').objectStore('FILE_DATA').get(key);r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});
        const bytes=new Uint8Array(old.contents),text=new TextDecoder().decode(bytes);
        if(!text.includes('lobo.adventure.v1.backup')||!text.includes('LB1:'))throw Error('backup missing in actual saved PlayerPrefs');
        const target=new TextEncoder().encode('{"version":1');let index=-1;
        for(let i=0;i<bytes.length-target.length;i++)if(target.every((b,j)=>bytes[i+j]===b)){if(index!==-1)throw Error('ambiguous primary snapshot');index=i;}
        if(index<0)throw Error('primary JSON missing');bytes[index]=33;
        await new Promise((ok,no)=>{const tx=db.transaction('FILE_DATA','readwrite');tx.objectStore('FILE_DATA').put({...old,contents:bytes},key);tx.oncomplete=ok;tx.onerror=()=>no(tx.error)});
        return true;
      }finally{db.close();}
    });assert.equal(changed,true);
    await page.goto(origin+'/unity/index.html',{timeout:120000});await scene('production-selector');
  }
  await clickVisible('loboAdventure');await scene('adventure-menu');
  await clickVisible('loboAdventureResume');await scene('adventure-active');
  await page.waitForFunction(()=>{const d=document.documentElement.dataset;return (Number(d.loboEstateClues)&3)===3 && Number(d.loboAdventurePlayerX)<-3;},{},{timeout:20000});
  await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureMapSelection==='estate',{},{timeout:15000});
  await clickVisible('loboAdventureExit');await scene('production-selector');
  console.log('Actual Adventure 3D: resume restores both clues and witness position.');
  console.log('Actual atlas: the tracked objective also survives resume.');
  if(process.env.LOBO_BACKUP_PROBE==='1')console.log('BACKUP PASSED: both actual clues restored after corruption of primary JSON.');
  console.log('Actual Adventure 3D: both rigged characters, keyboard movement, return to selector successful');
  await clickVisible();await scene('night-home');
  assert.equal(await page.locator('html').getAttribute('data-lobo-scene'),'night-home','actual home scene must render');
  assert.equal(await page.locator('html').getAttribute('data-lobo-mascot-visible'),'1','real capybara portrait loaded in menu');
  await clickVisible('loboHomeToggle');await scene('night-home-collapsed');
  assert.equal(await page.locator('html').getAttribute('data-lobo-mascot-visible'),'0','mascot must collapse with menu');
  await clickVisible('loboHomeToggle');await scene('night-home');
  const settingsPage=async n=>page.waitForFunction(value=>document.documentElement.dataset.loboScene==='night-settings'&&document.documentElement.dataset.loboControlPage===String(value),n,{timeout:90000});
  await clickVisible('loboSettings');await settingsPage(0);
  await clickVisible('loboAudio');await settingsPage(1);
  await clickVisible('loboVoiceTest');
  await page.waitForFunction(()=>document.documentElement.dataset.loboPreparedVoice==='playing',{},{timeout:30000});
  console.log('Prepared Polish Unity AudioClip actively playing after a real click');
  await page.setViewportSize({width:390,height:844});
  await page.waitForFunction(()=>Number(document.documentElement.dataset.loboControlAspect)<.8,{},{timeout:90000});
  await page.screenshot({path:'/tmp/lobo-settings-portrait.png',timeout:60000});
  await clickVisible('loboData');await settingsPage(3);
  await page.setViewportSize({width:844,height:390});
  await page.waitForFunction(()=>Number(document.documentElement.dataset.loboControlAspect)>1.8,{},{timeout:90000});
  await clickVisible('loboBack');await scene('night-home');
  await page.setViewportSize({width:1366,height:768});
  await page.waitForFunction(()=>Math.abs(Number(document.documentElement.dataset.loboSettingsAspect)-1366/768)<.08,{},{timeout:90000});
  await clickVisible();await scene('night-desk-0');
  assert.equal(await page.locator('html').getAttribute('data-lobo-scene'),'night-desk-0','new game must open Studio B');
  await clickVisible();await scene('night-detail-0');
  assert.equal(await page.locator('html').getAttribute('data-lobo-scene'),'night-detail-0','clicking actual recorder must open its unique inspector');
  assert.equal(await page.locator('html').getAttribute('data-lobo-failed'),null,'Unity failed after initialization');
  assert.deepEqual(errors,[],'Unity startup raised errors');
  await page.setViewportSize({width:390,height:844});
  await page.waitForTimeout(3000);
  assert.equal(await page.locator('html').getAttribute('data-lobo-failed'),null,'Portrait resize triggered a runtime failure');
  assert.deepEqual(errors,[],'Portrait resize raised errors');
  await page.screenshot({path:process.env.LOBO_SMOKE_SCREENSHOT||'/tmp/lobo-startup.png',timeout:60000});
  console.log('Actual Chromium WebGL: settings, audio/data tabs, portrait resize, new game and recorder successful; no exception dialogs or page errors.');
  await page.close();
  // Fresh touch profile: real Android viewport and no inherited desktop saves.
  const touch=await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true,deviceScaleFactor:1,userAgent:'Mozilla/5.0 (Linux; Android 14; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/151.0.0.0 Mobile Safari/537.36'});
  const touchErrors=[];
  touch.on('pageerror',e=>touchErrors.push(String(e)));
  touch.on('dialog',async d=>{touchErrors.push(d.message());await d.dismiss();});
  await touch.goto(`http://127.0.0.1:${server.address().port}/unity/index.html?mode=adventure`,{timeout:120000});
  const waitTouch=async name=>touch.waitForFunction(value=>document.documentElement.dataset.loboScene===value,name,{timeout:180000});
  const tap=async(prefix='loboVisible')=>{
    await touch.waitForFunction(key=>{
      const d=document.documentElement.dataset,x=Number(d[key+'X']),y=Number(d[key+'Y']);
      return x>0&&x<1&&y>0&&y<1;
    },prefix,{timeout:90000});
    const p=await touch.evaluate(key=>{
      const d=document.documentElement.dataset,r=document.querySelector('#unity-canvas').getBoundingClientRect();
      return {x:r.left+r.width*Number(d[key+'X']),y:r.top+r.height*Number(d[key+'Y'])};
    },prefix);
    await touch.touchscreen.tap(p.x,p.y);
  };
  await waitTouch('adventure-menu'); // direct link must open only the independent product
  await tap('loboAdventureStart');await waitTouch('adventure-intro');
  await tap();await waitTouch('adventure-active');
  await touch.waitForFunction(()=>{const d=document.documentElement.dataset;return Number(d.loboAdventureExitX)>0&&Number(d.loboAdventureExitX)<1&&Number(d.loboAdventureExitY)>0&&Number(d.loboAdventureExitY)<1;},{},{timeout:20000});
  await touch.waitForFunction(()=>document.documentElement.dataset.loboAdventureTouch==='1'&&Number(document.documentElement.dataset.loboAdventureMoveRadius)>0,{},{timeout:20000});
  await touch.waitForFunction(()=>{const d=document.documentElement.dataset;return Number(d.loboAdventureMissionBottom)<.24&&Number(d.loboAdventurePromptTop)>.65&&d.loboAdventureCombat==='0'&&Number(d.loboAdventureTaskX)>0;},{},{timeout:20000});
  await tap('loboAdventureTask');
  await touch.waitForFunction(()=>document.documentElement.dataset.loboAdventureTaskExpanded==='0'&&Number(document.documentElement.dataset.loboAdventureMissionBottom)<.18,{},{timeout:15000});
  await tap('loboAdventureTask');
  await touch.waitForFunction(()=>document.documentElement.dataset.loboAdventureTaskExpanded==='1',{},{timeout:15000});

  const cdp=await touch.context().newCDPSession(touch);
  const stick=async kind=>touch.evaluate(k=>{
    const d=document.documentElement.dataset,r=document.querySelector('#unity-canvas').getBoundingClientRect();
    return {x:r.left+r.width*Number(d['loboAdventure'+k+'X']),y:r.top+r.height*Number(d['loboAdventure'+k+'Y']),radius:r.width*Number(d['loboAdventure'+k+'Radius'])};
  },kind);
  const movePad=await stick('Move');
  const before=Number(await touch.locator('html').getAttribute('data-lobo-adventure-player-z'));
  await cdp.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x:movePad.x,y:movePad.y}]});
  try {
    await cdp.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:movePad.x,y:movePad.y-movePad.radius*.85}]});
    await touch.waitForFunction(z=>Number(document.documentElement.dataset.loboAdventurePlayerZ)>z+.25,before,{timeout:15000});
  } finally {await cdp.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});}
  await touch.waitForTimeout(600);
  const stationary=Number(await touch.locator('html').getAttribute('data-lobo-adventure-player-z'));
  await touch.waitForTimeout(500);
  assert.ok(Math.abs(Number(await touch.locator('html').getAttribute('data-lobo-adventure-player-z'))-stationary)<.12,'released joystick must stop movement');
  await touch.waitForFunction(()=>{const d=document.documentElement.dataset;return d.loboAdventureFocus==='estate-list'&&Number(d.loboAdventureInteractX)>0&&d.loboAdventureAction==='ZBADAJ';},{},{timeout:20000});
  await tap('loboAdventureInteract');
  await touch.waitForFunction(()=>(Number(document.documentElement.dataset.loboEstateClues)&1)===1,{},{timeout:15000});
  const walkTouch=async(dx,dy,condition)=>{
    const pad=await stick('Move');
    await cdp.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x:pad.x,y:pad.y}]});
    try{
      await cdp.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:pad.x+dx*pad.radius*.80,y:pad.y+dy*pad.radius*.80}]});
      await touch.waitForFunction(condition,{},{timeout:20000});
    }finally{await cdp.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});}
  };
  await walkTouch(-1,0,()=>Number(document.documentElement.dataset.loboAdventurePlayerX)<-3.85);
  await walkTouch(0,-1,()=>document.documentElement.dataset.loboAdventureFocus==='estate-halina');
  await tap('loboAdventureInteract');
  await touch.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='1',{},{timeout:15000});
  await tap('loboAdventureAnswer');
  await touch.waitForFunction(()=>Number(document.documentElement.dataset.loboAdventureUndoX)>0,{},{timeout:10000});
  await tap('loboAdventureUndo');
  await touch.waitForFunction(()=>Number(document.documentElement.dataset.loboAdventureUndoX)<0,{},{timeout:10000});
  if(await touch.evaluate(()=>Number(document.documentElement.dataset.loboEstateClues)&2))throw new Error('Touch cancel committed Halina clue');
  await tap('loboAdventureAnswer');
  await touch.waitForFunction(()=>Number(document.documentElement.dataset.loboAdventureUndoX)>0,{},{timeout:10000});
  await tap('loboAdventureAnswer');
  await touch.waitForFunction(()=>(Number(document.documentElement.dataset.loboEstateClues)&2)===2,{},{timeout:15000});
  await touch.screenshot({path:'/tmp/lobo-adventure-mobile-dialogue.png',timeout:60000});
  await tap('loboAdventureClose');
  await touch.waitForFunction(()=>document.documentElement.dataset.loboAdventureModal==='0'&&Number(document.documentElement.dataset.loboAdventureMoveRadius)>0,{},{timeout:15000});
  const lookPad=await stick('Look'),yaw=Number(await touch.locator('html').getAttribute('data-lobo-adventure-yaw'));
  await cdp.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x:lookPad.x,y:lookPad.y}]});
  try{
    await cdp.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:lookPad.x+lookPad.radius*.8,y:lookPad.y}]});
    await touch.waitForFunction(v=>Math.abs(Number(document.documentElement.dataset.loboAdventureYaw)-v)>3,yaw,{timeout:15000});
  }finally{await cdp.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});}
  await touch.screenshot({path:'/tmp/lobo-adventure-mobile-portrait.png',timeout:60000});
  await touch.setViewportSize({width:844,height:390});
  await touch.waitForFunction(()=>{const r=document.querySelector('#unity-canvas').getBoundingClientRect();const d=document.documentElement.dataset;return r.width>r.height&&Number(d.loboAdventureTouchAspect)>1.5&&Number(d.loboAdventureMoveY)>.5&&Number(d.loboAdventureMoveY)<1;},{},{timeout:30000});
  await touch.screenshot({path:'/tmp/lobo-adventure-mobile-landscape.png',timeout:60000});
  await touch.setViewportSize({width:390,height:844});
  await touch.waitForFunction(()=>{const r=document.querySelector('#unity-canvas').getBoundingClientRect();return r.height>r.width&&Number(document.documentElement.dataset.loboAdventureTouchAspect)<.8;},{},{timeout:20000});
  await tap('loboAdventureExit');await waitTouch('production-selector');
  await tap();await waitTouch('night-home');
  await tap('loboHomeToggle');await waitTouch('night-home-collapsed');
  assert.equal(await touch.locator('html').getAttribute('data-lobo-mascot-visible'),'0');
  await tap('loboHomeToggle');await waitTouch('night-home');
  assert.equal(await touch.locator('html').getAttribute('data-lobo-mascot-visible'),'1');
  await tap();
  // The desk header must publish independently of prop layout, even before a rotation.
  await touch.waitForFunction(()=>document.documentElement.dataset.loboDeskCollapsed==='0'&&Number(document.documentElement.dataset.loboDeskToggleX)>0,{},{timeout:90000});
  await tap('loboDeskToggle');
  await touch.waitForFunction(()=>document.documentElement.dataset.loboDeskCollapsed==='1',{},{timeout:90000});
  await touch.setViewportSize({width:844,height:390});
  await touch.waitForFunction(()=>Number(document.documentElement.dataset.loboDeskAspect)>1.8,{},{timeout:90000});
  await waitTouch('night-desk-0');await tap();await waitTouch('night-detail-0');
  assert.deepEqual(touchErrors,[],'Android touch and rotation raised runtime errors');
  console.log('Android touch: collapse/restore home and desk, rotate, tap physical recorder passed.');
} finally { await browser?.close(); await new Promise(r=>server.close(r)); }
