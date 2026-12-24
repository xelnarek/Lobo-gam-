import { test } from 'node:test';
import assert from 'node:assert/strict';
import { handleGameRequest, redirectUnityRequest } from './game-handler';

const secret='local-archive-test-fixture-0123456789abcdef';
process.env.APP_SECRET=secret;
const host='https://lobo-preview.example';
const settings={theme:'custom',mode:'solo_action',apiUsage:'ultra'};
const request=(path:string,method='GET',body?:unknown,headers:Record<string,string>={})=>new Request(host+path,{method,headers:{'content-type':'application/json',...headers},body:body===undefined?undefined:JSON.stringify(body)});
const serve=(r:Request,appSecret=secret)=>handleGameRequest(r,{appSecret,rateLimit:async()=>null});

test('root and Unity aliases preserve room query and select actual entry point',()=>{
  assert.equal(redirectUnityRequest(request('/?room=ABCDE'))?.headers.get('location'),host+'/unity/index.html?room=ABCDE');
  assert.equal(redirectUnityRequest(request('/unity'))?.headers.get('location'),host+'/unity/index.html');
  assert.equal(redirectUnityRequest(request('/unity/'))?.headers.get('location'),host+'/unity/index.html');
  assert.equal(redirectUnityRequest(request('/?client=web')),null);
  assert.equal(redirectUnityRequest(request('/api/health')),null);
});
test('health validates runtime encryption secret and declares no paid AI',async()=>{
  const ready=await serve(request('/api/health'));
  assert.equal(ready.status,200);assert.equal((await ready.json()).aiGeneration,false);
  const placeholder=await serve(request('/api/health'),'ci-only-not-a-production-secret');
  assert.equal(placeholder.status,503);assert.equal((await placeholder.json()).encryptionConfigured,false);
});
test('real archive engine serves catalog and solo complete path without external AI',async()=>{
  const cat=await serve(request('/api/gm/catalog'));assert.equal(cat.status,200);
  assert.ok((await cat.json()).cases.length>=36);
  const response=await serve(request('/api/gm/intro','POST',{settings,presetId:'case-custom-01',players:[]}));
  assert.equal(response.status,200);const intro=await response.json();assert.ok(intro.gameId.startsWith('va-'));
  const twist=await serve(request('/api/gm/twist','POST',{type:'interrogate',gameId:intro.gameId,solutionBlob:intro.solutionBlob,settings,caseTitle:intro.title,npcId:'npc-anna',question:'Co widziałaś?'}));
  assert.equal(twist.status,200);assert.ok((await twist.json()).npcAnswer);
  const finale=await serve(request('/api/gm/finale','POST',{gameId:intro.gameId,solutionBlob:intro.solutionBlob,settings,caseTitle:intro.title,verdict:{actionScore:200}}));
  assert.equal(finale.status,200);assert.equal(typeof (await finale.json()).won,'boolean');
});
test('legacy saves and paid routes never forward; invalid methods and cross-site rejected',async()=>{
  assert.equal((await serve(request('/api/tts','POST',{}))).status,503);
  assert.equal((await serve(request('/api/gm/portrait','POST',{}))).status,503);
  assert.equal((await serve(request('/api/gm/finale','POST',{gameId:'old'}))).status,409);
  assert.equal((await serve(request('/api/gm/finale'))).status,405);
  assert.equal((await serve(request('/api/gm/intro','POST',{}, {origin:'https://other.example'}))).status,403);
  assert.equal((await serve(request('/api/gm/intro','POST',{settings,presetId:'case-custom-01'}, {'content-type':'text/plain'}))).status,415);
});
