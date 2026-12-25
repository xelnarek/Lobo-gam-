// Launch the real WebGL player in Chromium, not just validate artifact bytes.
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { createReadStream, statSync } from 'node:fs';
import { resolve, extname, sep } from 'node:path';
import { createRequire } from 'node:module';
const require=createRequire(import.meta.url);
const { chromium }=require(process.env.LOBO_PLAYWRIGHT_MODULE || 'playwright-core');
const root=resolve(process.env.LOBO_PUBLIC_DIR || 'public');
const types={'.html':'text/html','.js':'application/javascript','.wasm':'application/wasm','.data':'application/octet-stream','.css':'text/css','.json':'application/json','.jpg':'image/jpeg','.png':'image/png'};
const server=createServer((req,res)=>{
  const pathname=new URL(req.url,'http://localhost').pathname;
  const file=resolve(root,'.'+pathname);
  try {
    if(!file.startsWith(root+sep)||!statSync(file).isFile())throw Error('not found');
    res.writeHead(200,{'Content-Type':types[extname(file)]||'application/octet-stream','Cache-Control':'no-store'});
    createReadStream(file).pipe(res);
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
  const clickVisible=async()=>{
    await page.waitForFunction(()=>{
      const d=document.documentElement.dataset;const x=Number(d.loboVisibleX),y=Number(d.loboVisibleY);
      const c=document.querySelector('#unity-canvas')?.getBoundingClientRect();
      return c&&c.width>0&&c.height>0&&Number.isFinite(x)&&Number.isFinite(y)&&x>0&&x<1&&y>0&&y<1;
    },{},{timeout:30000});
    const coords=await page.evaluate(()=>{
      const d=document.documentElement.dataset;
      const c=document.querySelector('#unity-canvas').getBoundingClientRect();
      return {x:c.left+Number(d.loboVisibleX)*c.width,y:c.top+Number(d.loboVisibleY)*c.height};
    });
    console.log('Clicking laid-out Unity control at',coords.x,coords.y);
    assert.ok(Number.isFinite(coords.x)&&Number.isFinite(coords.y),'Unity control coordinates must be finite');
    await page.mouse.click(coords.x,coords.y);
  };
  await scene('night-home');
  assert.equal(await page.locator('html').getAttribute('data-lobo-scene'),'night-home','actual home scene must render');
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
  console.log('Actual Chromium WebGL: home, new game and recorder inspection successful; no exception dialogs or page errors.');
} finally { await browser?.close(); await new Promise(r=>server.close(r)); }
