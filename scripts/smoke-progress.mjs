// Browser smoke must prove the same physical displacement, even on a slow
// software renderer. An idle/blocked character still fails promptly.
export async function waitForRealMovement({sample,sleep,now=()=>performance.now(),log=console.log,target}) {
  const started=now();
  let best=Infinity, lastProgress=started, lastSample;
  while(now()-started<45000){
    const s=await sample();lastSample=s;
    if(!Number.isFinite(s.x))throw Error('invalid player coordinate: '+JSON.stringify(s));
    if(s.modal!=='0')throw Error('movement occluded by modal: '+JSON.stringify(s));
    if(s.x<target){log('Real movement reached',s);return s.x;}
    if(best-s.x>=.06){best=s.x;lastProgress=now();log('Real movement advancing',s);}
    if(now()-lastProgress>=12000)throw Error('real movement stalled: '+JSON.stringify(s));
    await sleep(500);
  }
  throw Error('real movement exceeded 45s: '+JSON.stringify(lastSample));
}
