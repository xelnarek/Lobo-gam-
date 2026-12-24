import { strict as assert } from 'node:assert';
import { mkdtempSync, mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { test } from 'node:test';

const script = fileURLToPath(new URL('./prepare-unity-webgl.mjs', import.meta.url));
const commit = 'a'.repeat(40);
function fixture(fn) {
  const dir=mkdtempSync(join(tmpdir(),'lobo-hosting-test-'));
  try {
    const root=join(dir,'public','unity'); mkdirSync(join(root,'Build'),{recursive:true});
    writeFileSync(join(root,'index.html'),'<base href="/unity/"><script>createUnityInstance()</script>');
    for (const name of ['unity.loader.js','unity.framework.js','unity.data']) writeFileSync(join(root,'Build',name),'fixture');
    writeFileSync(join(root,'Build','unity.wasm'),Buffer.from([0,97,115,109,1,0,0,0]));
    const run=(arg,sha=commit)=>spawnSync(process.execPath,[script,arg],{cwd:dir,env:{...process.env,COMMIT_REF:sha},encoding:'utf8'});
    fn(root,run);
  } finally { rmSync(dir,{recursive:true,force:true}); }
}
test('stamp and verify matching Unity output',()=>fixture((_,run)=>{
  assert.equal(run('--stamp').status,0); assert.equal(run('--check').status,0);
}));
test('reject a stale or wrong commit',()=>fixture((_,run)=>{
  assert.equal(run('--stamp').status,0); assert.notEqual(run('--check','b'.repeat(40)).status,0);
}));
test('reject altered or missing player data',()=>fixture((root,run)=>{
  assert.equal(run('--stamp').status,0); writeFileSync(join(root,'Build','unity.data'),'altered');
  assert.notEqual(run('--check').status,0); rmSync(join(root,'Build','unity.wasm'));
  assert.notEqual(run('--check').status,0);
}));
test('reject fake WebAssembly and wrong base routing',()=>fixture((root,run)=>{
  writeFileSync(join(root,'Build','unity.wasm'),'not wasm'); assert.notEqual(run('--stamp').status,0);
  writeFileSync(join(root,'Build','unity.wasm'),Buffer.from([0,97,115,109,1,0,0,0]));
  writeFileSync(join(root,'index.html'),'<base href="/"><script>createUnityInstance()</script>');
  assert.notEqual(run('--stamp').status,0);
}));
test('bind the loading cover to the verified release',()=>fixture((root,run)=>{
  const cover=join(root,'cover.jpg');
  writeFileSync(cover,'original');
  assert.equal(run('--stamp').status,0);
  assert.equal(run('--check').status,0);
  writeFileSync(cover,'modified');
  assert.notEqual(run('--check').status,0);
  rmSync(cover);
  assert.notEqual(run('--check').status,0);
}));

// Resolution policy is shared verbatim with the generated WebGL entry page.
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
const resolutionSource=readFileSync(new URL('../Unity/Assets/Editor/PlayerResolution.js.txt',import.meta.url),'utf8');
const resolutionCtx={};
runInNewContext(resolutionSource,resolutionCtx);
const scale=resolutionCtx.loboComputeScale;
test('high-density phone uses a sharper automatic render target',()=>{
  assert.ok(scale(390,844,3,0)>=2);
});
test('resolution choices offer performance and sharper output',()=>{
  assert.ok(scale(390,844,3,1)<scale(390,844,3,0));
  assert.ok(scale(390,844,3,2)>scale(390,844,3,0));
  assert.ok(scale(1920,1080,1,2)>1);
});
test('resolution respects mode-specific pixel budgets',()=>{
  for (const [mode,budget] of [[0,3600000],[1,1800000],[2,5200000]]) {
    assert.ok(1920*1080*scale(1920,1080,3,mode)**2<=budget+1);
    assert.ok(3840*2160*scale(3840,2160,3,mode)**2<=budget+1);
  }
  assert.equal(scale(0,0,0,0),1);
});
