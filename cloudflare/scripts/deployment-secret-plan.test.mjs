import test from "node:test";
import assert from "node:assert/strict";
import {planSecret} from "./deployment-secret-plan.mjs";

const key = "a".repeat(43);
const absent = {status:404};
const empty = {result:[{success:true,results:[{has_records:0}]}]};
const fresh = (p) => p.endsWith("/secrets") ? absent : p.includes("/workers/workers") ? {result:[]} : empty;
const plan = (read,supplied) => planSecret({read,supplied,createKey:()=>key});
test("preserves existing encrypted binding without reading or overwriting",async()=>{
  assert.deepEqual(await plan(async()=>({status:200,result:[{name:"APP_SECRET",type:"secret_text"}]}),"different".repeat(8)),{mode:"preserve",secrets:{}});
});
test("uses a supplied stable key only if binding absent",async()=>{
  assert.deepEqual(await plan(async()=>absent,key),{mode:"supplied",secrets:{APP_SECRET:key}});
  await assert.rejects(plan(async()=>absent,"short"),/invalid/);
});
test("initializes only a new Worker and verified empty isolated D1",async()=>{
  assert.deepEqual(await plan(fresh),{mode:"initialize",secrets:{APP_SECRET:key}});
});
test("blocks replacing missing key on previously deployed Worker",async()=>{
  await assert.rejects(plan(async(p)=>p.endsWith("/secrets")?{status:200,result:[]}:{result:[{name:"lobo-preview",deployed_on:"2026-12-24"}]}),/Restore/);
});
test("blocks initialization on populated or unreadable D1",async()=>{
  await assert.rejects(plan(async(p)=>p.endsWith("/query")?{result:[{success:true,results:[{has_records:1}]}]}:fresh(p)),/empty/);
  await assert.rejects(plan(async(p)=>p.endsWith("/query")?{result:[]}:fresh(p)),/empty/);
});
test("fails closed on permission errors",async()=>{
  await assert.rejects(plan(async()=>{throw Error("HTTP 403")}),/403/);
});

import {normalizeCloudflareToken} from "./cloudflare-token.mjs";
test("normalizes pasted API token without reading unrelated secrets",()=>{
  const legacy="X".repeat(40), pref="cfut_"+"Z".repeat(48), account="cfat_"+"Q".repeat(48);
  for(const [raw,expected] of [[legacy,legacy],[" \r\n"+pref+"\n",pref],['curl --header "Authorization: Bearer '+pref+'"\n',pref],['CLOUDFLARE_API_TOKEN="'+legacy+'"\r\n',legacy],["Token created\n"+account+"\nExample command",account],["Bearer "+pref+"\nBearer "+pref,pref]]) assert.equal(normalizeCloudflareToken(raw),expected);
  for(const bad of ["","cfk_"+"a".repeat(50),pref+"\n"+account,"Bearer "+legacy+"\nBearer "+"Y".repeat(40)]) assert.throws(()=>normalizeCloudflareToken(bad),/one scoped API token/);
});
