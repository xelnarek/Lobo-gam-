import test from 'node:test';
import assert from 'node:assert/strict';
import { waitForRealMovement } from './smoke-progress.mjs';

function fixture(coordinates) {
  let index=0,clock=0;
  return {sample:async()=>({x:coordinates[Math.min(index,coordinates.length-1)],z:-31.78,modal:'0',focused:true}),
    sleep:async ms=>{clock+=ms;index++},now:()=>clock,log:()=>{}};
}
test('slow but continuous real movement reaches the same coordinate target',async()=>{
  const trail=Array.from({length:51},(_,i)=>-i*.08);
  const x=await waitForRealMovement({...fixture(trail),target:-3.85});
  assert.ok(x < -3.85);
});
test('a stuck player fails before the outer deadline',async()=>{
  const f=fixture([0,0,0,0]);
  await assert.rejects(waitForRealMovement({...f,target:-3.85}),/stalled/);
  assert.ok(f.now()<45000);
});
test('small oscillations cannot keep a blocked movement alive',async()=>{
  await assert.rejects(waitForRealMovement({...fixture([0,-.02,.01,-.02,0]),target:-3.85}),/stalled/);
});
test('invalid or modal state is rejected instead of hiding input failures',async()=>{
  await assert.rejects(waitForRealMovement({...fixture([0]),sample:async()=>({x:NaN,modal:'0',focused:true}),target:-3.85}),/invalid/);
  await assert.rejects(waitForRealMovement({...fixture([0]),sample:async()=>({x:0,modal:'1',focused:true}),target:-3.85}),/modal/);
});
