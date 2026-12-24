import {appendFileSync,readFileSync} from "node:fs";
const {NETLIFY_AUTH_TOKEN:token,GITHUB_REPOSITORY_ID:id,GITHUB_OUTPUT:output} = process.env;
if (!token?.trim()) throw Error("Set NETLIFY_AUTH_TOKEN in Settings → Secrets and variables → Actions → Repository secrets");
if (!/^\d+$/.test(id)) throw Error("Missing repository ID");
async function api(path,method="GET",body) {
  const r = await fetch("https://api.netlify.com/api/v1/"+path,{
    method, redirect:"error", headers:{Authorization:"Bearer "+token,"Content-Type":"application/json"},
    body:JSON.stringify(body)
  });
  if (!r.ok) throw Error("Netlify "+method+" "+path.split("/")[0]+" HTTP "+r.status);
  return r.status===204 ? null : r.json();
}
const name="lobo-gam-"+id;
const sites=await api("sites?filter=all&name="+name);
const site=sites.find(s=>s.name===name) ?? await api("sites","POST",{name});
if(site.name!==name || !site.account_id || !site.id || site.build_settings?.repo_url)
  throw Error("Expected dedicated Netlify site");
appendFileSync(output,"site="+site.id+"\nurl=https://"+name+".netlify.app\n");
console.log("Site: https://"+name+".netlify.app");
const config=JSON.parse(readFileSync("firebase-applet-config.json","utf8"));
const vars={};
for(const key of ["GEMINI_API_KEY","GEMINI_MODEL","GEMINI_TTS_MODEL","OPENAI_API_KEY","OPENAI_MODEL","AI_PROVIDER","APP_SECRET","SQL_HOST","SQL_PORT","SQL_DB_NAME","SQL_USER","SQL_PASSWORD","SQL_SSL","UPSTASH_REDIS_REST_URL","UPSTASH_REDIS_REST_TOKEN"]) {
  if(process.env[key]) vars[key]=process.env[key];
}
for(const field of ["projectId","apiKey","authDomain","appId","storageBucket","messagingSenderId","databaseId"]) {
  const key="NEXT_PUBLIC_FIREBASE_"+field.replace(/[A-Z]/g,c=>"_"+c).toUpperCase();
  vars[key]=process.env[key] || config[field] || (field==="databaseId" ? "ai-studio-lobogame-62531563-a326-4b04-b2c9-73a20b56b9e3" : "");
}
const path="accounts/"+site.account_id+"/env";
const query="?site_id="+site.id;
const existing=await api(path+query);
if(!vars.APP_SECRET && !existing.some(v=>v.key==="APP_SECRET")) throw Error("Missing APP_SECRET");
const create=[];
for(const [key,value] of Object.entries(vars)) {
  const entry={key,values:[{context:"all",value}]};
  if(existing.some(v=>v.key===key)) await api(path+"/"+key+query,"PUT",entry);
  else create.push(entry);
}
if(create.length) await api(path+query,"POST",create);
console.log("Configured environment variable count:",Object.keys(vars).length);
