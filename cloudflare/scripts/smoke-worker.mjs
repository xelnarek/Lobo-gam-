// Exercise the *built* Worker in an isolated local Cloudflare runtime.
// No production secrets, network AI calls, Firebase login or remote D1 data.
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
import crypto from 'node:crypto';
import { brotliDecompressSync } from 'node:zlib';
import { Miniflare } from 'miniflare';

const output=path.resolve('.cloudflare/output/v1/workers/default');
const config=JSON.parse(await fs.readFile(path.join(output,'worker.config.json'),'utf8'));
const expected=process.env.UNITY_SOURCE_SHA;
assert.match(expected||'',/^[a-f0-9]{40}$/i);
const testSecret='local-smoke-fixture-'+crypto.randomBytes(24).toString('hex');
const bundle=path.join(output,'bundle');
const modules={};
async function readModules(dir){
  for(const entry of await fs.readdir(dir,{withFileTypes:true})){
    const absolute=path.join(dir,entry.name);
    if(entry.isDirectory()){await readModules(absolute);continue;}
    const relative=path.relative(bundle,absolute).split(path.sep).join('/');
    const declared=config.manifest.modules[relative]?.type;
    const type=declared||({'.js':'esm','.mjs':'esm','.cjs':'cjs','.wasm':'wasm','.json':'json','.map':'sourcemap'}[path.extname(relative)]);
    if(!type || type==='sourcemap')continue;
    const buffer=await fs.readFile(absolute);
    modules[relative]={type,contents:['wasm','data'].includes(type)?new Uint8Array(buffer):buffer.toString('utf8')};
  }
}
await readModules(bundle);
assert.ok(modules[config.manifest.mainModule]);
const app=new Miniflare({
  telemetry:{enabled:false},enableDevRegistry:false,
  workers:[{
    config:{
      name:'lobo-smoke',
      compatibilityDate:config.compatibilityDate,
      compatibilityFlags:['nodejs_compat'],
      manifest:{mainModule:config.manifest.mainModule,modulesRoot:bundle,modules},
      assets:{directory:path.join(output,'assets'),hasUserWorker:true,htmlHandling:'none',notFoundHandling:'none',runWorkerFirst:true},
      env:{
        ASSETS:{type:'assets'},
        APP_SECRET:{type:'text',value:testSecret},
        DB:{type:'d1',id:crypto.randomUUID(),name:'lobo-smoke-local'},
      }
    },
    dev:{outboundService:{type:'fetcher',handler:()=>new Response('External network blocked by smoke test',{status:503})}},
  }],
});
const origin='https://lobo-smoke.local';
const req=(pathname,init)=>app.dispatchFetch(origin+pathname,{redirect:'manual',...init});
const post=(pathname,body)=>req(pathname,{method:'POST',headers:{'content-type':'application/json',origin},body:JSON.stringify(body)});
try{
  const db=await app.getD1Database('DB');
  for(const name of ['0001_archive.sql','0002_rate_limit.sql']){
    const sql=await fs.readFile(path.join('cloudflare/migrations',name),'utf8');
    for(const stmt of sql.split(';').map(s=>s.trim()).filter(Boolean))await db.prepare(stmt).run();
  }
  const redirect=await req('/?room=ABCDE');
  assert.equal(redirect.status,302);
  assert.equal(new URL(redirect.headers.get('location')).pathname,'/unity/index.html');
  assert.equal(new URL(redirect.headers.get('location')).searchParams.get('room'),'ABCDE');
  const index=await req('/unity/index.html');
  assert.equal(index.status,200);assert.match(index.headers.get('cache-control'),/no-store/);
  const html=await index.text();assert.match(html,/<base href="\/unity\/">/);
  if(!/^refs\/heads\/cloudflare-preview/.test(process.env.GITHUB_REF||'')) for(const name of ['unity.loader.js','unity.framework.js','unity.data','unity.wasm']) assert.ok(html.includes('/'+name+'?v='+expected));
  const stamp=await req('/unity/unity-build.json');assert.equal(stamp.status,200);
  const manifest=await stamp.json();assert.equal(manifest.commit,expected);
  const immutable='public, max-age=31536000, immutable';
  for(const name of ['unity.loader.js','unity.framework.js','unity.data']){
    const pinned=await req('/unity/Build/'+name+'?v='+expected);
    assert.equal(pinned.status,200,'pinned '+name+' must be served');
    assert.equal(pinned.headers.get('cache-control'),immutable,'pinned '+name+' must be immutable');
    const legacy=await req('/unity/Build/'+name);
    assert.equal(legacy.status,200,'legacy '+name+' must remain available');
    assert.match(legacy.headers.get('cache-control'),/no-store/,'legacy '+name+' must not be cached');
    const stale=await req('/unity/Build/'+name+'?v='+'0'.repeat(40));
    assert.equal(stale.status,409,'stale '+name+' must be rejected');
    assert.match(stale.headers.get('cache-control'),/no-store/);
  }
  const missing=await req('/unity/Build/missing.js?v='+expected);
  assert.equal(missing.status,404);
  assert.match(missing.headers.get('cache-control'),/no-store/,'missing assets must not be cached as immutable');
  const stale=await req('/unity/Build/unity.wasm?v='+'0'.repeat(40));assert.equal(stale.status,409);assert.match(stale.headers.get('cache-control'),/no-store/);
  for(const name of ['unity.data','unity.wasm']){
    const response=await req('/unity/Build/'+name+'?v='+expected,{headers:{'accept-encoding':'br'}});
    assert.equal(response.status,200,name+' must be served from its compressed asset');
    assert.equal(response.headers.get('content-type'),name.endsWith('.wasm')?'application/wasm':'application/octet-stream');
    assert.equal(response.headers.get('cache-control'),immutable);
    const encoded=Buffer.from(await response.arrayBuffer());
    let decoded;
    try{decoded=brotliDecompressSync(encoded);}catch{decoded=encoded;}
    assert.equal(crypto.createHash('sha256').update(decoded).digest('hex'),manifest.sha256['Build/'+name],name+' must decode to the exact manifest bytes');
    assert.ok(response.headers.get('content-encoding')==='br'||crypto.createHash('sha256').update(encoded).digest('hex')===manifest.sha256['Build/'+name],name+' must be transparently Brotli-encoded or runtime-decoded');
    if(name==='unity.wasm')assert.ok(decoded.subarray(0,4).equals(Buffer.from([0,97,115,109])),'decoded WebAssembly magic must be valid');
  }
  const health=await req('/api/health');assert.equal(health.status,200);
  const h=await health.json();assert.equal(h.engine,'cloudflare-archive');assert.equal(h.aiGeneration,false);assert.equal(h.archiveReady,true);
  const catalog=await req('/api/gm/catalog');assert.equal(catalog.status,200);
  assert.ok((await catalog.json()).cases.length>=36);
  const settings={mode:'solo_action',theme:'custom',apiUsage:'ultra'};
  const started=await post('/api/gm/intro',{settings,presetId:'case-custom-01',players:[]});
  assert.equal(started.status,200);const intro=await started.json();
  assert.ok(intro.gameId.startsWith('va-'));
  const answered=await post('/api/gm/twist',{type:'interrogate',gameId:intro.gameId,solutionBlob:intro.solutionBlob,settings,caseTitle:intro.title,npcId:'npc-anna',question:'Co widziałaś?'});
  assert.equal(answered.status,200);assert.ok((await answered.json()).npcAnswer);
  const finale=await post('/api/gm/finale',{gameId:intro.gameId,solutionBlob:intro.solutionBlob,settings,caseTitle:intro.title,verdict:{actionScore:200,nerves:20,suspicion:20}});
  assert.equal(finale.status,200);assert.equal(typeof (await finale.json()).won,'boolean');
  const leaderboard=await req('/api/archive?scope=leaderboard');assert.equal(leaderboard.status,200);assert.ok(Array.isArray((await leaderboard.json()).leaderboard));
  assert.equal((await post('/api/tts',{text:'test'})).status,503);
  console.log('Built Worker smoke passed: exact Unity stamp, decoded WASM checksum, deterministic intro/witness/finale, local D1 leaderboard, paid TTS disabled.');
} finally {
  await app.dispose();
}
