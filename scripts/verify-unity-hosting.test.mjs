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
