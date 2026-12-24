import { archiveRoute, shouldUseArchive } from '../../src/lib/archive-engine';

export interface GameWorkerOptions {
  appSecret?: string;
  rateLimit: (request: Request) => Promise<Response | null>;
}

const MAX_BODY_BYTES = 65536;
const supported = new Set(['gm/catalog','gm/intro','gm/twist','gm/finale','gm/unseal','gm/recover','gm/interrogate-check','gm/solo-verify']);
const json = (body:unknown,status=200) => Response.json(body,{status,headers:{'Cache-Control':'private, no-store'}});

function encryptionReady(secret?:string):boolean {
  const value=secret?.trim() || '';
  // Workers supplies the secret to node:crypto's compatibility process.env.
  // Never mutate process.env from a request, or accept a build placeholder.
  return value.length>=32 && !/^(replace_with_|ci-only|my_|changeme|secret|test)/i.test(value)
    && process.env.APP_SECRET?.trim()===value;
}

export function redirectUnityRequest(request:Request):Response|null {
  if(request.method!=='GET' && request.method!=='HEAD')return null;
  const url = new URL(request.url);
  if(url.pathname==='/' && url.searchParams.get('client')==='web')return null;
  if(url.pathname!=='/' && url.pathname!=='/unity' && url.pathname!=='/unity/')return null;
  url.pathname='/unity/index.html';
  return new Response(null,{status:302,headers:{Location:url.toString(),'Cache-Control':'no-store'}});
}

export async function handleGameRequest(request:Request,options:GameWorkerOptions):Promise<Response> {
  const url=new URL(request.url);
  const route=url.pathname.replace(/^\/api\//,'');
  const read=request.method==='GET';
  if(route==='health'){
    if(!read)return json({error:'Method not allowed'},405);
    const ready=encryptionReady(options.appSecret);
    return json({ok:ready,service:'lobo-api',engine:'cloudflare-archive',archiveReady:ready,encryptionConfigured:ready,aiGeneration:false,ttsConfigured:false,legacyBackend:'separate'},ready?200:503);
  }
  if(route==='tts'||route==='gm/portrait')return json({error:'Płatna generacja jest wyłączona. Korzystaj z napisów i grafiki z archiwum.'},503);
  if(!supported.has(route))return json({error:'Nieznana funkcja akt.'},404);
  if(read ? route!=='gm/catalog' : request.method!=='POST'||route==='gm/catalog')return json({error:'Method not allowed'},405);
  const origin=request.headers.get('origin');
  if(request.headers.get('sec-fetch-site')==='cross-site'||(origin&&origin!==url.origin))return json({error:'Żądanie spoza adresu gry.'},403);
  let body:unknown;
  if(!read){
    if(request.headers.get('content-type')?.split(';')[0].trim()!=='application/json')return json({error:'Wymagany JSON.'},415);
    if(Number(request.headers.get('content-length')||0)>MAX_BODY_BYTES)return json({error:'Zbyt duże akta.'},413);
    try{
      const raw=await request.text();
      if(new TextEncoder().encode(raw).byteLength>MAX_BODY_BYTES)return json({error:'Zbyt duże akta.'},413);
      body=JSON.parse(raw);
    }catch{return json({error:'Nieprawidłowy JSON.'},400);}
    if(!encryptionReady(options.appSecret))return json({error:'Klucz archiwum Cloudflare nie jest skonfigurowany.'},503);
    if(!shouldUseArchive(route,body))return json({error:'Ta zapisana sprawa należy do poprzedniej centrali. Zapis pozostaje na urządzeniu.'},409);
    const limited=await options.rateLimit(request);
    if(limited)return limited;
  }
  const response=await archiveRoute(route,body,request.headers.get('authorization'));
  return json(response.body,response.status);
}
