// Optional targeted test of an exact built Unity player. No network or provider calls;
// fixtures seed only the initial local save, then touch the real game and inspect actual audio events.
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { createReadStream, statSync, readFileSync, mkdirSync, existsSync } from 'node:fs';
import { resolve, extname, sep } from 'node:path';
import { createRequire } from 'node:module';
const require=createRequire(import.meta.url);
const { chromium }=require(process.env.LOBO_PLAYWRIGHT_MODULE || 'playwright-core');
const root=resolve(process.env.LOBO_PUBLIC_DIR || 'public');
const shots=resolve(process.env.LOBO_FILM_SHOTS||'/tmp/lobo-film-qa');
mkdirSync(shots,{recursive:true});
const types={'.html':'text/html','.js':'application/javascript','.wasm':'application/wasm','.data':'application/octet-stream','.css':'text/css','.json':'application/json','.jpg':'image/jpeg','.png':'image/png','.mp4':'video/mp4','.ogg':'audio/ogg'};
const server=createServer((req,res)=>{
 const pathname=new URL(req.url,'http://localhost').pathname;
 if(pathname==='/fixture'){res.writeHead(200,{'Content-Type':'text/html'});res.end('<!doctype html><title>Isolated Unity test fixture</title>');return;}
 const file=resolve(root,'.'+pathname);
 try {
  if(!file.startsWith(root+sep)||!statSync(file).isFile())throw Error('not found');
  const size=statSync(file).size,type=types[extname(file)]||'application/octet-stream';
  const range=extname(file)==='.mp4'&&/^bytes=(\d+)-(\d*)$/.exec(req.headers.range||'');
  if(range){const start=Number(range[1]),end=range[2]?Math.min(Number(range[2]),size-1):size-1;
   if(start>=size||end<start){res.writeHead(416,{'Content-Range':'bytes */'+size});res.end();return;}
   res.writeHead(206,{'Content-Type':type,'Accept-Ranges':'bytes','Content-Range':`bytes ${start}-${end}/${size}`,'Content-Length':end-start+1});createReadStream(file,{start,end}).pipe(res);
  }else{res.writeHead(200,{'Content-Type':type,'Content-Length':size,'Cache-Control':'no-store','Accept-Ranges':'bytes'});createReadStream(file).pipe(res);}
 }catch{res.writeHead(404);res.end();}
});
const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name+'.cs',import.meta.url),'utf8');
const filmSource=runtime('LoboAdventureFilmScenes'),shell=runtime('LoboAdventure3D'),home=runtime('LoboAdventureHome');
function lines(src,name){const m=src.match(new RegExp('\\b'+name+'\\s*=\\s*\\{([\\s\\S]*?)\\};'));assert.ok(m,name);return [...m[1].matchAll(/"([^"\n]+)"/g)].map(x=>x[1]);}
const witness=lines(filmSource,'WitnessReels');
const cases={
 ranch:{x:23.3,z:-92.35,yaw:0,target:'estate-ranch-rafal',film:'Ranch',lines:lines(runtime('LoboAdventureRanch'),'RanchLines')},
 collision:{x:5.6,z:-39.65,yaw:180},
 social:{x:-1.6,z:-24.3,yaw:180},
 shop:{x:4.05,z:-27.45,target:'estate-shop',film:'Witness',mask:4,lines:witness.slice(0,3)},
 watch:{x:-3.9,z:-21.2,target:'estate-watch',film:'Witness',mask:8,lines:witness.slice(3,6)},
 neighbor:{x:-6.5,z:-39.25,target:'estate-neighbor',film:'Witness',mask:16,lines:witness.slice(6,9)},
 garage:{x:6.6,z:-61.6,target:'estate-michal',film:'GarageFlashback',mask:32,lines:lines(filmSource,'GarageFilmLines')},
 bombel:{x:-10,z:-47.1,target:'estate-bombel',film:'BombelBriefing',mask:2,lines:lines(filmSource,'BombelFilmLines')},
 cinema:{x:8,z:-155.3,target:'estate-cine-show',film:'Cinema',mask:0,lines:lines(filmSource,'CinemaFilmLines'),extra:{cinemaBits:7}},
 mushroom:{x:1.0,z:-28.35,yaw:146,target:'estate-whistler',film:'Whistler',lines:lines(shell,'Philosophy')},
 memory:{x:-5.7,z:-25.5,yaw:0,target:'estate-scent',film:'HomeMemory',lines:lines(home,'HomeMemoryLines')},
 ending:{x:0,z:41.5,yaw:0,target:'office-piotr',film:'Reunion',lines:lines(shell,'Reunion')}
};
const kind=process.env.LOBO_FILM_CASE||'bombel',spec=cases[kind];assert.ok(spec,kind);
const ending=Number(process.env.LOBO_ENDING||'1');assert.ok(ending>=1&&ending<=3);
let browser;
await new Promise(r=>server.listen(0,'127.0.0.1',r));
try{
 browser=await chromium.launch({executablePath:process.env.LOBO_CHROME_PATH||'google-chrome',headless:true,args:['--no-sandbox','--disable-dev-shm-usage','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
 const context=await browser.newContext({viewport:{width:390,height:844},deviceScaleFactor:1,isMobile:true,hasTouch:true,userAgent:'Mozilla/5.0 (Linux; Android 14; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/151.0.0.0 Mobile Safari/537.36'});
 const origin=`http://127.0.0.1:${server.address().port}`;
 let page=await context.newPage();
 const errors=[];
 function monitor(){page.on('pageerror',e=>errors.push(String(e)));}
 monitor();
 const data=()=>page.evaluate(()=>Object.fromEntries(Object.entries(document.documentElement.dataset).filter(([k])=>k.startsWith('loboAdventure')||k.startsWith('loboEstate')||k==='loboScene')));
 const scene=v=>page.waitForFunction(v=>document.documentElement.dataset.loboScene===v,v,{timeout:150000});
 const film=v=>page.waitForFunction(v=>document.documentElement.dataset.loboAdventureFilm===v,v,{timeout:180000});
 const modal=v=>page.waitForFunction(v=>document.documentElement.dataset.loboAdventureModal===v,v,{timeout:25000});
 const tap=async(prefix='loboVisible')=>{
  await page.waitForFunction(k=>{const d=document.documentElement.dataset;return Number(d[k+'X'])>0&&Number(d[k+'X'])<1&&Number(d[k+'Y'])>0&&Number(d[k+'Y'])<1},prefix,{timeout:25000});
  const p=await page.evaluate(k=>{const d=document.documentElement.dataset,r=document.querySelector('#unity-canvas').getBoundingClientRect();return {x:r.left+r.width*Number(d[k+'X']),y:r.top+r.height*Number(d[k+'Y'])}},prefix);
  console.log('tap',prefix,p);await page.touchscreen.tap(p.x,p.y);
 };
 // For the Unity canvas's ending controls, use coordinates checked in the actual
 // screenshot. Keep the browser alive so a reviewer can provide the observed point.
 async function checkedCoords(env,key){
  const file=resolve(shots,'ending'+ending+'-'+key+'.json');
  for(let i=0;i<240&&!process.env[env]&&!existsSync(file);i++)await new Promise(r=>setTimeout(r,500));
  const coords=JSON.parse(process.env[env]||(existsSync(file)?readFileSync(file,'utf8'):'[]'));
  assert.ok(Array.isArray(coords)&&coords.length===2&&coords.every(Number.isFinite)&&coords[0]>0&&coords[0]<390&&coords[1]>0&&coords[1]<844,'Supply verified coordinates: '+file);
  return coords;
 }
 const snap=async n=>{await page.screenshot({path:resolve(shots,kind+(kind==='ending'?ending:'')+'-'+n+'.png'),scale:'css'});console.log('FRAME',kind,n);};
 const menuRequests=[];page.on('request',req=>menuRequests.push(req.url()));
 await page.goto(origin+'/unity/index.html?mode=adventure',{timeout:120000});
 await scene('adventure-menu');
 if(process.env.LOBO_TRAILER_PROBE==='1'){
  await snap('menu');
  const file=resolve(shots,'trailer-button.json');
  for(let i=0;i<240&&!process.env.LOBO_TRAILER_COORDS&&!existsSync(file);i++)await new Promise(r=>setTimeout(r,500));
  const coords=JSON.parse(process.env.LOBO_TRAILER_COORDS||(existsSync(file)?readFileSync(file,'utf8'):'[]'));
  assert.ok(Array.isArray(coords)&&coords.length===2&&coords.every(Number.isFinite)&&coords[0]>0&&coords[0]<390&&coords[1]>0&&coords[1]<844,'Supply verified trailer button coordinates: '+file);
  await page.touchscreen.tap(...coords);await scene('adventure-intro');
  await page.waitForFunction(()=>document.documentElement.dataset.loboIntroPrepared==='1'&&Number(document.documentElement.dataset.loboIntroSeconds)>4.1,null,{timeout:35000});
  assert.ok(menuRequests.some(u=>/\/adventure-trailer-[a-f0-9]{12}\.mp4(?:\?|$)/.test(u)),'Actual menu trailer required');
  assert.ok(!menuRequests.some(u=>u.includes('/adventure-intro-9736b60e03ee.mp4')),'Menu must not load original prologue');
  await snap('trailer-mobile');await tap();await scene('adventure-menu');menuRequests.length=0;
 }
 await tap('loboAdventureStart');await scene('adventure-intro');
 if(process.env.LOBO_TRAILER_PROBE==='1'){
  await page.waitForFunction(()=>document.documentElement.dataset.loboIntroPrepared==='1'&&Number(document.documentElement.dataset.loboIntroSeconds)>.1,null,{timeout:35000});
  assert.ok(menuRequests.some(u=>u.includes('/adventure-intro-9736b60e03ee.mp4')),'New game must load exact original prologue');
  assert.ok(!menuRequests.some(u=>/\/adventure-trailer-[a-f0-9]{12}\.mp4(?:\?|$)/.test(u)));
  await snap('original-prologue');console.log('TRAILER PASSED actual menu film separate from original new game');
 }
 await tap();await scene('adventure-active');await tap('loboAdventureExit');await scene('production-selector');await page.waitForTimeout(1000);
 await page.close();page=await context.newPage();await page.goto(origin+'/fixture');
 const fixture={version:1,estateInitialized:true,estateSolved:false,estateClues:15,health:100,playerY:0,playerYaw:spec.yaw??180,playerX:spec.x,playerZ:spec.z,...spec.extra};
 if(kind==='ending')Object.assign(fixture,{estateSolved:true,estateClues:31,entryOpened:true,fuseCollected:true,powerRestored:true,maintenanceLogCollected:true,cassetteCollected:true,radioTuned:true,archiveOpened:true,completed:true,combatInitialized:true,defeatedMask:3,finaleStarted:true,finaleClues:7,finaleGateOpened:true,parcelChoice:ending===3?1:0,foundWinder:ending===3,clockRunning:ending===3,garageUnlocked:ending===3});
 const seed=await page.evaluate(async fixture=>{
  const db=await new Promise((ok,no)=>{const r=indexedDB.open('/idbfs');r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});
  const keys=await new Promise((ok,no)=>{const r=db.transaction('FILE_DATA','readonly').objectStore('FILE_DATA').getAllKeys();r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});
  const key=keys.find(k=>String(k).endsWith('/PlayerPrefs'));if(!key)throw Error('real local PlayerPrefs missing');
  const old=await new Promise((ok,no)=>{const r=db.transaction('FILE_DATA','readonly').objectStore('FILE_DATA').get(key);r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});
  const hdr=Uint8Array.from([85,110,105,116,121,80,114,102,0,0,1,0,0,0,16,0,17,...new TextEncoder().encode('lobo.adventure.v1'),128,0,0,0,0]);
  const json=new TextEncoder().encode(JSON.stringify(fixture));new DataView(hdr.buffer).setUint32(hdr.length-4,json.length,true);
  const contents=new Uint8Array(hdr.length+json.length);contents.set(hdr);contents.set(json,hdr.length);
  await new Promise((ok,no)=>{const tx=db.transaction('FILE_DATA','readwrite');tx.oncomplete=ok;tx.onerror=()=>no(tx.error);tx.objectStore('FILE_DATA').put({...old,contents,timestamp:new Date()},key)});
  db.close();return {key,bytes:contents.length};
 },fixture);console.log('SEED',seed);
 await page.close();page=await context.newPage();monitor();
 await page.addInitScript(({slow,delay})=>{
  const Native=window.Audio;window.__filmPlayed=[];window.__filmEnded=[];window.__deviceSpoken=[];window.__audioTrace=[];
  window.Audio=function(...args){
   const a=new Native(...args),url=args[0];
   if(typeof url==='string'&&(url.startsWith('data:audio/ogg;base64,')||url.startsWith('Build/adventure-voice-'))){
    a.addEventListener('playing',()=>{window.__filmPlayed.push(url);window.__audioTrace.push({url,event:'playing',at:performance.now(),rate:a.playbackRate})});
    a.addEventListener('ended',()=>{window.__filmEnded.push(url);window.__audioTrace.push({url,event:'ended',at:performance.now(),rate:a.playbackRate})});
    // Targeted social-audio QA: slow actual HTML media, as if a player chose
    // .75x or playback buffers. Do not alter the game progression or events.
    if(slow||delay){const play=a.play.bind(a);
     a.play=()=>{if(slow)a.playbackRate=.75;return delay?new Promise((resolve,reject)=>setTimeout(()=>play().then(resolve,reject),delay)):play()};
    }
   }
   return a
  };
  window.Audio.prototype=Native.prototype;const synth=window.speechSynthesis;if(synth){const original=synth.speak.bind(synth);synth.speak=u=>{window.__deviceSpoken.push(u.text);return original(u);};}
 },{slow:kind==='social',delay:Number(process.env.LOBO_FILM_AUDIO_DELAY_MS||0)});
 await page.goto(origin+'/unity/index.html?mode=adventure',{timeout:120000});await scene('adventure-menu');await tap('loboAdventureResume');await scene('adventure-active');
 await page.waitForFunction(()=>Number.isFinite(Number(document.documentElement.dataset.loboAdventurePlayerZ)),null,{timeout:20000});console.log('RESUME',await data());
 const cdp=await page.context().newCDPSession(page);
 const stick=kind=>page.evaluate(k=>{const d=document.documentElement.dataset,r=document.querySelector('#unity-canvas').getBoundingClientRect();return {x:r.left+r.width*Number(d['loboAdventure'+k+'X']),y:r.top+r.height*Number(d['loboAdventure'+k+'Y']),radius:r.width*Number(d['loboAdventure'+k+'Radius'])};},kind);
 const drive=async(kind,dx,dy,ms)=>{
  await page.waitForFunction(k=>Number(document.documentElement.dataset['loboAdventure'+k+'Radius'])>0,kind,{timeout:15000});
  const pad=await stick(kind);await cdp.send('Input.dispatchTouchEvent',{type:'touchStart',touchPoints:[{x:pad.x,y:pad.y}]});
  try{await cdp.send('Input.dispatchTouchEvent',{type:'touchMove',touchPoints:[{x:pad.x+dx*pad.radius*.80,y:pad.y+dy*pad.radius*.80}]});await page.waitForTimeout(ms);}
  finally{await cdp.send('Input.dispatchTouchEvent',{type:'touchEnd',touchPoints:[]});}await page.waitForTimeout(300);
 };
 const norm=a=>((a+180)%360+360)%360-180;
 const pos=async()=>{const d=await data();return {x:Number(d.loboAdventurePlayerX),z:Number(d.loboAdventurePlayerZ),yaw:Number(d.loboAdventureYaw)};};
 async function moveTo(x,z){for(let i=0;i<32;i++){const q=await pos(),dx=x-q.x,dz=z-q.z,len=Math.hypot(dx,dz);if(len<.38)return;const rad=q.yaw*Math.PI/180;await drive('Move',(Math.cos(rad)*dx-Math.sin(rad)*dz)/len,-(Math.sin(rad)*dx+Math.cos(rad)*dz)/len,Math.max(100,Math.min(700,len*280)));}throw Error('movement blocked');}
 async function lookAt(x,z){for(let i=0;i<16;i++){const q=await pos(),delta=norm(Math.atan2(x-q.x,z-q.z)*180/Math.PI-q.yaw);if(Math.abs(delta)<13)return;await drive('Look',Math.sign(delta),0,Math.max(80,Math.min(650,Math.abs(delta)*12)));}throw Error('cannot face target');}
 if(kind==='social'){
  const source=runtime('LoboAdventureSocialLife');
  const candidates=[...source.matchAll(/\{"(estate-[^"]+|office-[^"]+)","([^"]+)","([^"]+)","([^"]+)"\}/g)].filter(m=>[m[1],m[2]].includes('estate-halina')&&[m[1],m[2]].includes('estate-watch')).map(m=>[m[3],m[4]]);
  const pairs=await page.evaluate(async data=>{
   const names=window.loboAdventurePackedFiles||[window.loboAdventurePackedFile];
   const packed=Object.assign({},...await Promise.all(names.map(async n=>(await fetch('Build/'+n+'?v='+window.loboAdventureVoiceCommit)).json())));
   return data.map(lines=>({lines,urls:lines.map(line=>{const f=window.loboAdventureRecordings[line];return f?'Build/'+f+'?v='+window.loboAdventureVoiceCommit:packed[line]?'data:audio/ogg;base64,'+packed[line]:null})})).filter(p=>p.urls.every(Boolean));
  },candidates);
  assert.ok(pairs.length,'No complete Halina/Wiesiek recorded conversation');
  const played=await page.waitForFunction(pairs=>{
   const t=window.__audioTrace;
   for(const p of pairs){const a=t.findIndex(e=>e.url===p.urls[0]&&e.event==='playing'),b=t.findIndex((e,i)=>i>a&&e.url===p.urls[0]&&e.event==='ended');
    const c=t.findIndex((e,i)=>i>a&&e.url===p.urls[1]&&e.event==='playing'),d=t.findIndex((e,i)=>i>c&&e.url===p.urls[1]&&e.event==='ended');
    if(a>=0&&b>a&&c>b&&d>c)return {lines:p.lines,leadEnd:t[b].at,replyStart:t[c].at,rate:t[a].rate,allEnded:true};
   }return false;
  },pairs,{timeout:135000,polling:350});
  const result=await played.jsonValue();console.log('SOCIAL AUDIO',result);
  assert.equal(result.rate,.75);assert.equal(result.allEnded,true);assert.ok(result.replyStart>=result.leadEnd);
  assert.equal(await page.evaluate(()=>window.__deviceSpoken.length),0,'device speech substituted recording');
  await snap('after-exchange');assert.deepEqual(errors,[],'unhandled page errors');console.log('SOCIAL PASSED real recorded conversation at .75x without interruption');
 }else if(kind==='collision'){
  const initial=await pos();assert.ok(Math.abs(initial.x-5.6)<.25&&Math.abs(initial.z+39.65)<.35,'fixture displaced');
  await snap('before');let samples=[];
  for(let i=0;i<8;i++){await drive('Move',0,-1,240);samples.push(await pos());}
  console.log('COLLISION_DIRECT',initial,samples);await snap('after-direct');
  const moved=initial.z-Math.min(...samples.map(q=>q.z));
  const baseline=process.env.LOBO_COLLISION_BASELINE==='1';
  if(baseline){assert.ok(samples.some(q=>Math.abs(q.x-5.6)<.48&&q.z<-40.75&&q.z>-41.75),'baseline did not reproduce penetration');}
  else{
   assert.ok(moved>.20,'player did not actually walk toward the planter');
   assert.ok(samples.every(q=>q.z>=-40.52),'player penetrated planter');
   const blocked=await pos();await moveTo(7.05,blocked.z);await moveTo(7.05,-42.25);
   const bypass=await pos();assert.ok(bypass.z<-41.8&&bypass.x>6.6,'bypass path blocked');await snap('bypass');
  }
  assert.deepEqual(errors,[],'unhandled page errors');console.log('COLLISION PASSED',baseline?'reproduced old bug':'blocked solid planter and preserved bypass');
 }else{
 if(kind==='mushroom'){await moveTo(1.3,-29.3);await lookAt(2.4,-30.45);}
 if(kind==='memory'){
  await tap('loboAdventureGuide');await page.waitForFunction(()=>document.documentElement.dataset.loboAdventureDogScent==='estate-scent',null,{timeout:15000});
  await moveTo(-5.7,-24.3);await lookAt(-5.4,-22.8);await page.waitForFunction(()=>{const d=document.documentElement.dataset;return Math.hypot(Number(d.loboAdventureDogX)-220+5.4,Number(d.loboAdventureDogZ)+22.8)<2.2},null,{timeout:20000});
 }
 await page.waitForFunction(v=>document.documentElement.dataset.loboAdventureFocus===v,spec.target,{timeout:20000});
 const urls=async dialogue=>page.evaluate(async lines=>{
  const names=window.loboAdventurePackedFiles||[window.loboAdventurePackedFile];
  const map=Object.assign({},...await Promise.all(names.map(async n=>(await fetch('Build/'+n+'?v='+window.loboAdventureVoiceCommit)).json())));
  return lines.map(line=>{const file=window.loboAdventureRecordings[line];if(!file&&!map[line])throw Error('Missing audio: '+line);return file?'Build/'+file+'?v='+window.loboAdventureVoiceCommit:'data:audio/ogg;base64,'+map[line];});
 },dialogue);
 async function observe(dialogue,type,section,action){
  const u=await urls(dialogue);await action();await film(type);
  if(process.env.LOBO_SKIP_FILM==='1'){await page.waitForFunction(url=>window.__filmPlayed.includes(url),u[0],{timeout:30000});await tap('loboAdventureFilmSkip');await film('None');console.log('SKIPPED',section);return;}
  for(let i=0;i<u.length;i++){await page.waitForFunction(url=>window.__filmPlayed.includes(url),u[i],{timeout:120000});await page.waitForTimeout(420);await snap(section+'-beat-'+(i+1));}
  await film('None');
  const results=await page.evaluate(urls=>urls.map(url=>({played:window.__filmPlayed.includes(url),ended:window.__filmEnded.includes(url)})),u);
  console.log('ACTUAL AUDIO',dialogue.map((line,i)=>({line,...results[i]})));
  assert.ok(results.every(x=>x.played&&x.ended),'missing or cut-off audio');
  assert.equal(await page.evaluate(lines=>window.__deviceSpoken.filter(x=>lines.includes(x)).length,dialogue),0,'device speech substituted actual recording');
 }
 await observe(spec.lines,spec.film,'main',()=>tap('loboAdventureInteract'));
 if(kind==='ending'){
  await modal('1');await snap('choice');
  const raw=home.match(/private string HomeFinaleLine\([^]*?\n        private readonly float/)[0];const all=[...raw.matchAll(/"([^"\n]+)"/g)].map(m=>m[1]);
  const epilogue=[all[0],all[1],all[ending===3?2:ending===1?3:4],all[5],all[ending===3?6:ending===1?7:8]];
  await observe(epilogue,'HomeFinale','home',async()=>{
   if(ending===1)await tap('loboAdventureAnswer');
   else{const [x,y]=await checkedCoords('LOBO_ENDING_CHOICE','choice');await page.touchscreen.tap(x,y);}
   // Choosing a response opens the two-phase review; do not mistake selection
   // for committing the ending. The second exposed Answer is ZATWIERDŹ.
   await page.waitForFunction(()=>Number(document.documentElement.dataset.loboAdventureUndoX)>0,{},{timeout:20000});
   await tap('loboAdventureAnswer');
  });
  await snap('epilogue');
  const [x,y]=await checkedCoords('LOBO_ENDING_EXIT','exit');await page.touchscreen.tap(x,y);
 }else if(!['cinema','memory','mushroom'].includes(kind)){
  await modal('1');await snap('dialog');await tap('loboAdventureClose');await modal('0');
  if(kind!=='neighbor'){await page.waitForFunction(v=>document.documentElement.dataset.loboAdventureFocus===v,spec.target,{timeout:10000});await tap('loboAdventureInteract');await modal('1');await film('None');await tap('loboAdventureClose');await modal('0');}
 }
 if(kind==='memory'){
  await page.waitForFunction(()=>document.documentElement.dataset.loboEstateClues==='31'&&document.documentElement.dataset.loboAdventureDogScent==='',null,{timeout:20000});
  await moveTo(-3.5,-25.5);await page.waitForFunction(()=>{const d=document.documentElement.dataset;return Math.hypot(Number(d.loboAdventureDogX)-220-Number(d.loboAdventurePlayerX),Number(d.loboAdventureDogZ)-Number(d.loboAdventurePlayerZ))<2.1},null,{timeout:20000});
 }
 if(kind!=='ending')await tap('loboAdventureExit');
 await scene('production-selector');await page.waitForTimeout(1000);await page.close();page=await context.newPage();await page.goto(origin+'/fixture');
 const saved=await page.evaluate(async()=>{const db=await new Promise((ok,no)=>{const r=indexedDB.open('/idbfs');r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});const keys=await new Promise((ok,no)=>{const r=db.transaction('FILE_DATA','readonly').objectStore('FILE_DATA').getAllKeys();r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});const key=keys.find(k=>String(k).endsWith('/PlayerPrefs'));const old=await new Promise((ok,no)=>{const r=db.transaction('FILE_DATA','readonly').objectStore('FILE_DATA').get(key);r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error)});db.close();const raw=new TextDecoder().decode(old.contents);const match=raw.match(/\{[^{}]*"playerZ"[^{}]*\}/);return match?JSON.parse(match[0]):raw.slice(0,800);});
 if(kind==='ending'){assert.equal(saved.estateClues,31);assert.equal(saved.finaleEnding,ending);assert.equal(saved.homeFinaleSeen,true);assert.equal(saved.metPiotr,true);}
 else if(kind==='memory'){assert.equal(saved.estateClues,31);assert.equal(saved.trackingList,false);assert.equal(saved.homeMemorySeen,true);}
 else if(kind==='ranch'){assert.equal(saved.ranchMet,true);assert.equal(saved.ranchClues??0,0);}
 else if(spec.mask!==undefined){assert.equal(saved.estateClues,15);assert.equal(saved.neighborhoodClues,0);assert.equal(saved.garageUnlocked,false);assert.equal(saved.characterFilmMask??0,spec.mask);if(kind==='cinema')assert.equal(saved.cinemaShown,true);}
 assert.deepEqual(errors,[],'unhandled page errors');console.log('AFTER',saved);console.log('FILM PASSED',kind);
 }
}finally{await browser?.close();server.close();}
