import {writeFileSync, appendFileSync} from "node:fs";
import {randomBytes} from "node:crypto";
import {planSecret} from "./deployment-secret-plan.mjs";
import {normalizeCloudflareToken} from "./cloudflare-token.mjs";

const token = normalizeCloudflareToken(process.env.CLOUDFLARE_API_TOKEN);
// Mask the extracted token separately, in case the repository secret was a multi-line command.
process.stdout.write("::add-mask::"+token+"\n");
appendFileSync(process.env.GITHUB_ENV,"CLOUDFLARE_API_TOKEN="+token+"\n");
const account="7e76c8c356171d811d9eee0bf97694b0";
async function read(path, body, allowNotFound=false) {
  const response = await fetch("https://api.cloudflare.com/client/v4/accounts/"+account+path, {
    method: body ? "POST" : "GET",
    headers: {Authorization:"Bearer "+token, "Content-Type":"application/json"},
    body: body ? JSON.stringify(body) : undefined,
    signal: AbortSignal.timeout(20000), redirect:"error"
  });
  const result=await response.json();
  if (allowNotFound && response.status===404 && result.success===false) return {status:404};
  if (!response.ok || result.success!==true) throw new Error("Cloudflare preflight failed (HTTP "+response.status+"), no secret changed");
  return {status:response.status,result:result.result};
}
const plan=await planSecret({read,supplied:process.env.APP_SECRET,createKey:()=>randomBytes(32).toString("base64url")});
if (plan.mode==="initialize") process.stdout.write("::add-mask::"+plan.secrets.APP_SECRET+"\n");
writeFileSync(".secrets.json",JSON.stringify(plan.secrets),{mode:0o600,flag:"wx"});
appendFileSync(process.env.GITHUB_OUTPUT,"ready=true\n");
console.log("Cloudflare key preparation: "+plan.mode+". No secret value printed.");
