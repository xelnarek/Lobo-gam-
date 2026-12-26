import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { existsSync, lstatSync, mkdtempSync, mkdirSync, readFileSync, readdirSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';

const files = ['index.html', 'Build/unity.loader.js', 'Build/unity.framework.js', 'Build/unity.data', 'Build/unity.wasm'];
const root = resolve('public/unity');
const manifestName = 'unity-build.json';
const buildNames = files.slice(1).map(file=>file.slice('Build'.length));
// An isolated preview can inspect the historical baseline, but main never bypasses pinned URLs.
const legacyPreview = process.argv.includes('--check') && /^refs\/heads\/cloudflare-preview/.test(process.env.GITHUB_REF || '') && process.env.LOBO_LEGACY_PREVIEW==='1';
const commit = (process.env.COMMIT_REF || process.env.GITHUB_SHA || process.env.VERCEL_GIT_COMMIT_SHA || execFileSync('git', ['rev-parse', 'HEAD'], {encoding:'utf8'})).trim().toLowerCase();
if (!/^[a-f0-9]{40}$/.test(commit)) throw Error('A full Git commit SHA is required for a Unity deployment');
const hash = data => createHash('sha256').update(data).digest('hex');
function regular(path) {
  const stat = lstatSync(path);
  if (!stat.isFile() || stat.size === 0 || stat.isSymbolicLink()) throw Error('Missing or invalid Unity file: '+path);
}
function inspect(directory) {
  const result = {};
  const videoNames = readdirSync(join(directory,'Build')).filter(n=>/^adventure-(?:intro|trailer)-[a-f0-9]{12}\.mp4$/.test(n));
  for(const role of ['intro','trailer'])if(videoNames.filter(n=>n.startsWith('adventure-'+role+'-')).length>1)throw Error('Multiple adventure '+role+' videos in a release');
  if(videoNames.some(n=>n.startsWith('adventure-trailer-'))&&!videoNames.some(n=>n.startsWith('adventure-intro-')))throw Error('Missing adventure prologue for trailer release');
  const voices=readdirSync(join(directory,'Build')).filter(n=>/^adventure-voice-[a-f0-9]{12}\.ogg$/.test(n));
  const voicePacks=readdirSync(join(directory,'Build')).filter(n=>/^adventure-voice-pack-[a-f0-9]{12}\.json$/.test(n));
  if(voicePacks.length>2)throw Error('Too many packed voice batches');
  const packedKeys=new Set();
  const packedFiles=voicePacks.map(n=>'Build/'+n);
  const media=videoNames.map(n=>'Build/'+n);
  const voiceFiles=voices.map(n=>'Build/'+n);
  for (const file of [...files,...(existsSync(join(directory,'cover.jpg')) ? ['cover.jpg'] : []),...media,...voiceFiles,...packedFiles]) {
    const path = join(directory,file); regular(path);
    const data=readFileSync(path);
    if(media.includes(file)){
      if(data.length<10000 || data.length>8*1024*1024 || data.subarray(4,8).toString('ascii')!=='ftyp')throw Error('Invalid adventure intro MP4');
      const prefix=file.match(/(?:intro|trailer)-([a-f0-9]{12})/)[1];
      if(!hash(data).startsWith(prefix))throw Error('Adventure video filename hash mismatch');
    }
    if(voiceFiles.includes(file)){
      if(data.length<1000||data.length>1024*1024||data.subarray(0,4).toString('ascii')!=='OggS')throw Error('Invalid voice clip: '+file);
      if(!hash(data).startsWith(file.match(/voice-([a-f0-9]{12})/)[1]))throw Error('Voice filename hash mismatch: '+file);
    }
    if(packedFiles.includes(file)){
      if(data.length<1000||data.length>4*1024*1024||!hash(data).startsWith(file.match(/pack-([a-f0-9]{12})/)[1]))throw Error('Invalid packed voice asset: '+file);
      const pack=JSON.parse(data.toString('utf8'));
      if(!pack||Array.isArray(pack)||typeof pack!=='object'||!Object.keys(pack).length||Object.keys(pack).length>300)throw Error('Invalid packed voice map');
      for(const [line,clip] of Object.entries(pack)){
        if(packedKeys.has(line))throw Error('Duplicate packed dialogue key: '+line);
        packedKeys.add(line);
        if(!line.trim()||typeof clip!=='string'||!/^T2dnUw[A-Za-z0-9+/=]+$/.test(clip)||clip.length>1400000)throw Error('Invalid packed voice entry');
        const bytes=Buffer.from(clip,'base64');
        if(bytes.length<1000||bytes.length>1024*1024||bytes.toString('base64')!==clip||bytes.subarray(0,4).toString('ascii')!=='OggS')throw Error('Invalid packed OGG');
      }
    }
    result[file] = hash(data);
  }
  const html = readFileSync(join(directory,'index.html'),'utf8');
  if((voices.length||voicePacks.length)&&!html.includes(`loboAdventureVoiceCommit='${commit}'`))throw Error('Unpinned adventure voice pack');
  if(voices.length){
    const encoded=html.match(/loboAdventureRecordings=JSON\.parse\(new TextDecoder\(\)\.decode\(Uint8Array\.from\(atob\('([A-Za-z0-9+/=]+)'\)/)?.[1];
    if(!encoded)throw Error('Missing adventure voice index');
    const index=JSON.parse(Buffer.from(encoded,'base64').toString('utf8'));
    if(!Object.keys(index).length||Object.keys(index).some(line=>!line.trim()||!voices.includes(index[line])||packedKeys.has(line))||voices.some(v=>!Object.values(index).includes(v)))throw Error('Adventure voice index / bundle mismatch');
  }
  if(voicePacks.length){
    const multi=html.match(/loboAdventurePackedFiles=(\[[^\]\n]*\])/);
    let pinned;
    if(multi){pinned=JSON.parse(multi[1]);}
    else{pinned=[html.match(/loboAdventurePackedFile='([^']+)'/)?.[1]];}
    if(!Array.isArray(pinned)||pinned.length!==voicePacks.length||new Set(pinned).size!==pinned.length||
       pinned.some(name=>!voicePacks.includes(name)))throw Error('Unpinned packed adventure voices');
  }
  const wasm = readFileSync(join(directory,'Build/unity.wasm'));
  if (!html.includes('<base href="/unity/">') || !html.includes('createUnityInstance')) throw Error('Invalid Unity WebGL entry page');
  for(const name of buildNames) if(!legacyPreview && !html.includes(`"${name}?v=${commit}"`)) throw Error('Unpinned Unity URL: '+name);
  if (!wasm.subarray(0,4).equals(Buffer.from([0,97,115,109]))) throw Error('Invalid WebAssembly header');
  return result;
}
function verify(directory) {
  const manifestPath = join(directory,manifestName); regular(manifestPath);
  const manifest = JSON.parse(readFileSync(manifestPath,'utf8'));
  if (manifest.commit !== commit) throw Error('Unity was built from a different commit');
  const actual = inspect(directory);
  if (actual['cover.jpg'] !== manifest.sha256?.['cover.jpg']) throw Error('Unity cover checksum mismatch');
  for (const file of Object.keys(actual)) if (manifest.sha256?.[file] !== actual[file]) throw Error('Unity checksum mismatch: '+file);
  for (const file of Object.keys(manifest.sha256||{})) if (!(file in actual)) throw Error('Missing Unity manifest member: '+file);
  console.log('Verified Unity WebGL for '+commit);
}
async function fetchBounded(url,max) {
  const attempts = 90;
  const retryable = new Set([404,429,500,502,503,504]);
  for (let attempt = 1; attempt <= attempts; attempt += 1) {
    let response;
    try {
      response = await fetch(url,{signal:AbortSignal.timeout(60000)});
    } catch (error) {
      if (attempt === attempts) throw Error('Unity release download failed after '+attempts+' attempts: '+error.message);
      console.log('Unity release is not reachable yet; retry '+attempt+'/'+attempts+' in 10 seconds.');
      await new Promise(resolve => setTimeout(resolve,10000));
      continue;
    }
    if (!response.ok) {
      if (!retryable.has(response.status)) throw Error('Required verified Unity release request failed: HTTP '+response.status);
      if (attempt === attempts) throw Error('Required verified Unity release is still unavailable after '+attempts+' attempts: HTTP '+response.status);
      console.log('Unity release asset is not ready yet (HTTP '+response.status+'); retry '+attempt+'/'+attempts+' in 10 seconds.');
      await new Promise(resolve => setTimeout(resolve,10000));
      continue;
    }
    const declared = Number(response.headers.get('content-length'));
    if (declared > max) throw Error('Unity download exceeds limit');
    const data = Buffer.from(await response.arrayBuffer());
    if (data.length > max) throw Error('Unity download exceeds limit');
    return data;
  }
  throw Error('Unity release download exhausted its retry budget');
}
if (process.argv.includes('--stamp')) {
  const entry=join(root,'index.html');
  // Each HTML release must request a unique URL for the loader, data, framework
  // and WASM, including Unity's own IndexedDB cache key. Never restamp old bytes.
  let html=readFileSync(entry,'utf8');
  if(!html.includes('<base href="/unity/">') || !html.includes('createUnityInstance')) throw Error('Invalid Unity WebGL entry page');
  const rawWasm=readFileSync(join(root,'Build/unity.wasm'));
  if(!rawWasm.subarray(0,4).equals(Buffer.from([0,97,115,109]))) throw Error('Invalid WebAssembly header');
  if(existsSync(join(root,manifestName))) {
    verify(root);
  } else {
    for(const name of buildNames) {
      const original=`"${name}"`;
      if(!html.includes(original)) throw Error('Missing unstamped Unity URL: '+name);
      html=html.replace(original,`"${name}?v=${commit}"`);
    }
    html=html.replaceAll('__LOBO_VOICE_COMMIT__',commit);
    writeFileSync(entry,html);
  }
  writeFileSync(join(root,manifestName),JSON.stringify({commit,sha256:inspect(root)},null,2)+'\n');
  verify(root);
} else if (process.argv.includes('--check') || existsSync(root)) {
  // An existing directory is never silently replaced or passed through stale.
  verify(root);
} else if (process.env.VERCEL_ENV === 'preview') {
  // Pull-request previews do not publish commit-specific Unity releases.
  // Keep the web/API preview buildable without pretending it contains the player.
  console.log('Skipping Unity player download for Vercel Preview; the immutable player is published from main only.');
} else {
  // Vercel Git builds do not receive the GitHub Actions artifact. Wait for and
  // fetch the immutable, commit-specific release created after the Unity build.
  const base = `https://github.com/xelnarek/Lobo-gam-/releases/download/unity-webgl-${commit}/`;
  const [zip,checksum] = await Promise.all([
    fetchBounded(base+'LOBO-Unity-WebGL.zip',64*1024*1024),
    fetchBounded(base+'LOBO-Unity-WebGL.sha256',1024),
  ]);
  const expected = checksum.toString('utf8').trim().split(/\s+/)[0];
  if (!/^[a-f0-9]{64}$/.test(expected) || hash(zip) !== expected) throw Error('Downloaded Unity archive checksum mismatch');
  mkdirSync(dirname(root),{recursive:true});
  const temp=mkdtempSync(join(dirname(root),'.unity-stage-'));
  try {
    const archive=join(temp,'player.zip'), stage=join(temp,'player');
    writeFileSync(archive,zip); mkdirSync(stage);
    const members=execFileSync('unzip',['-Z1',archive],{encoding:'utf8'}).trim().split('\n');
    // Unity build uses only root index/manifest and single-level asset directories.
    if (!members.length || members.length > 200 || members.some(n=>!(/^(?:index\.html|cover\.jpg|unity-build\.json|(?:Build|TemplateData)\/(?:[A-Za-z0-9_.-]+)?)$/.test(n)) || n.includes('..'))) throw Error('Unexpected Unity archive entries');
    const listing=execFileSync('zipinfo',['-l',archive],{encoding:'utf8'});
    if (listing.split('\n').some(line=>/^l[rwx-]/.test(line))) throw Error('Symlinks are forbidden in Unity archives');
    execFileSync('unzip',['-q',archive,'-d',stage]);
    verify(stage);
    renameSync(stage,root);
  } finally { rmSync(temp,{recursive:true,force:true}); }
}
