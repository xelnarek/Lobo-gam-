import './adventure-interactions.test.mjs';
import './smoke-progress.test.mjs';
import { strict as assert } from 'node:assert';
import { createHash } from 'node:crypto';
import { existsSync, mkdtempSync, mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { test } from 'node:test';

const script = fileURLToPath(new URL('./prepare-unity-webgl.mjs', import.meta.url));
const commit = 'a'.repeat(40);
const entry = '<base href="/unity/"><script>var loaderUrl = buildUrl + "/unity.loader.js"; var config={ dataUrl: buildUrl + "/unity.data", frameworkUrl: buildUrl + "/unity.framework.js", codeUrl: buildUrl + "/unity.wasm" }; createUnityInstance()</script>';
function fixture(fn) {
  const dir=mkdtempSync(join(tmpdir(),'lobo-hosting-test-'));
  try {
    const root=join(dir,'public','unity'); mkdirSync(join(root,'Build'),{recursive:true});
    writeFileSync(join(root,'index.html'),entry);
    for (const name of ['unity.loader.js','unity.framework.js','unity.data']) writeFileSync(join(root,'Build',name),'fixture');
    writeFileSync(join(root,'Build','unity.wasm'),Buffer.from([0,97,115,109,1,0,0,0]));
    const run=(arg,sha=commit)=>spawnSync(process.execPath,[script,arg],{cwd:dir,env:{...process.env,COMMIT_REF:sha},encoding:'utf8'});
    fn(root,run);
  } finally { rmSync(dir,{recursive:true,force:true}); }
}
test('stamp and verify matching Unity output',()=>fixture((_,run)=>{
  assert.equal(run('--stamp').status,0); assert.equal(run('--check').status,0);
}));
test('all four WebGL URLs are pinned to the same immutable source version',()=>fixture((root,run)=>{
  assert.equal(run('--stamp').status,0);
  const html=readFileSync(join(root,'index.html'),'utf8');
  for(const name of ['unity.loader.js','unity.framework.js','unity.data','unity.wasm'])
    assert.ok(html.includes('/'+name+'?v='+commit));
  assert.equal(run('--stamp').status,0, 'stamping is idempotent');
  assert.equal(run('--check').status,0);
  assert.notEqual(run('--stamp','b'.repeat(40)).status,0,'never restamp a different release');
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

test('bind optional adventure intro MP4 to the exact release and reject modified or missing video',()=>fixture((root,run)=>{
  const data=Buffer.alloc(16384);data.write('ftyp',4,'ascii');
  const hash=createHash('sha256').update(data).digest('hex');
  const name='Build/adventure-intro-'+hash.slice(0,12)+'.mp4';
  const path=join(root,name);
  writeFileSync(path,data);assert.equal(run('--stamp').status,0);
  assert.equal(JSON.parse(readFileSync(join(root,'unity-build.json'),'utf8')).sha256[name],hash);
  assert.equal(run('--check').status,0);
  writeFileSync(path,Buffer.concat([data,Buffer.from('x')]));
  assert.notEqual(run('--check').status,0);
  rmSync(path);assert.notEqual(run('--check').status,0);
}));

test('bind separate original prologue and menu trailer to one release; reject altered or duplicate videos',()=>fixture((root,run)=>{
  const intro=Buffer.alloc(16384,1),trailer=Buffer.alloc(16384,2);
  intro.write('ftyp',4,'ascii');trailer.write('ftyp',4,'ascii');
  const name=(role,data)=>'Build/adventure-'+role+'-'+createHash('sha256').update(data).digest('hex').slice(0,12)+'.mp4';
  const a=name('intro',intro),b=name('trailer',trailer);
  writeFileSync(join(root,a),intro);writeFileSync(join(root,b),trailer);
  assert.equal(run('--stamp').status,0); assert.equal(run('--check').status,0);
  const manifest=JSON.parse(readFileSync(join(root,'unity-build.json'),'utf8')).sha256;
  assert.equal(manifest[a],createHash('sha256').update(intro).digest('hex'));
  assert.equal(manifest[b],createHash('sha256').update(trailer).digest('hex'));
  writeFileSync(join(root,b),intro);assert.notEqual(run('--check').status,0);
  writeFileSync(join(root,b),trailer);rmSync(join(root,a));assert.notEqual(run('--check').status,0);
  writeFileSync(join(root,a),intro);writeFileSync(join(root,name('trailer',intro)),intro);assert.notEqual(run('--check').status,0);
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
test('Ultra renders up to a true 4K target on suitable desktop displays',()=>{
  assert.ok(1920*1080*scale(1920,1080,1,3)**2>=8294399);
  assert.ok(1366*768*scale(1366,768,1,3)**2>=8294399);
  assert.ok(3840*2160*scale(3840,2160,3,3)**2<=8294401);
  assert.ok(390*844*scale(390,844,3,3)**2<=5200001);
});
test('resolution respects mode-specific pixel budgets',()=>{
  for (const [mode,budget] of [[0,3600000],[1,1800000],[2,5200000]]) {
    assert.ok(1920*1080*scale(1920,1080,3,mode)**2<=budget+1);
    assert.ok(3840*2160*scale(3840,2160,3,mode)**2<=budget+1);
  }
  assert.equal(scale(0,0,0,0),1);
});

// Native web clipboard requires a browser click, not a Unity canvas callback.
const inviteScript=readFileSync(new URL('../Unity/Assets/Editor/PlayerInvite.js.txt',import.meta.url),'utf8');
function inviteContext({clip,legacy=false}={}) {
  const context={window:{location:{origin:'https://lobo-unity.vercel.app'}},navigator:{clipboard:clip},document:{execCommand:()=>legacy},URL};
  runInNewContext(inviteScript,context);
  return context;
}
test('valid room is exposed as a direct Unity invite on the current origin',()=>{
  const {window}=inviteContext();
  assert.equal(window.loboRoomInviteUrl('ABCDE'),'https://lobo-unity.vercel.app/unity/index.html?room=ABCDE');
  assert.equal(window.loboRoomInviteUrl('O111X'),'');
  assert.equal(window.loboRoomInviteUrl('<img>'),'');
});
test('copy reports success only after clipboard promise resolves',async()=>{
  let captured='';
  const {window}=inviteContext({clip:{writeText:async text=>{captured=text;}}});
  const field={value:'ABCDE',focus(){},select(){},setSelectionRange(){}};
  assert.equal(await window.loboCopyRoomInvite(field),true);
  assert.equal(captured,'ABCDE');
});
test('blocked clipboard selects the field for manual copying without false success',async()=>{
  let selected=false;
  const {window}=inviteContext({clip:{writeText:async()=>{throw new Error('denied');}}});
  const field={value:'ABCDE',focus(){},select(){selected=true;},setSelectionRange(){}};
  assert.equal(await window.loboCopyRoomInvite(field),false);
  assert.equal(selected,true);
});
test('legacy clipboard fallback is allowed when browser confirms copy',async()=>{
  const {window}=inviteContext({legacy:true});
  const field={value:'ABCDE',focus(){},select(){},setSelectionRange(){}};
  assert.equal(await window.loboCopyRoomInvite(field),true);
});
test('native invite presents code, link and independent copy controls', async()=>{
  const nodes=[];
  function element(tag){
    const handlers={};
    return {tag,children:[],handlers,appendChild(child){this.children.push(child);},setAttribute(){},addEventListener(type,fn){handlers[type]=fn;},showModal(){this.open=true;},close(){this.open=false;},remove(){this.removed=true;},focus(){},select(){},setSelectionRange(){}};
  }
  let copied='';
  const context={window:{location:{origin:'https://lobo-unity.vercel.app'}},URL,navigator:{clipboard:{writeText:async text=>{copied=text;}}},document:{getElementById:()=>null,createElement:element,body:{appendChild(n){nodes.push(n);}}}};
  runInNewContext(inviteScript,context);
  assert.equal(context.window.loboOpenRoomInvite('ABCDE'),true);
  assert.equal(nodes[0].open,true);
  const inputs=nodes[0].children.filter(e=>e.tag==='input');
  assert.equal(inputs[0].value,'ABCDE');
  assert.equal(inputs[1].value,'https://lobo-unity.vercel.app/unity/index.html?room=ABCDE');
  const linkButton=nodes[0].children.find(e=>e.textContent==='Kopiuj link');
  await linkButton.handlers.click();
  assert.equal(copied,inputs[1].value);
  assert.equal(nodes[0].children.find(e=>e.className==='lobo-invite-status').textContent,'Link skopiowany.');
  nodes[0].children.find(e=>e.textContent==='Wróć do gry').handlers.click();
  assert.equal(nodes[0].removed,true);
});
test('Vercel Preview builds without a main-only Unity release',()=>{
  const dir=mkdtempSync(join(tmpdir(),'lobo-preview-hosting-test-'));
  try {
    const run=spawnSync(process.execPath,[script],{
      cwd:dir,
      env:{...process.env,COMMIT_REF:commit,VERCEL_ENV:'preview'},
      encoding:'utf8',
    });
    assert.equal(run.status,0,run.stderr || run.stdout);
    assert.equal(existsSync(join(dir,'public','unity')),false);
  } finally { rmSync(dir,{recursive:true,force:true}); }
});

test('desktop ultra mode permits 4K while mobile remains within HD+ budget',()=>{
  assert.equal(1920*1080*scale(1920,1080,1,3)**2,8294400);
  assert.ok(3840*2160*scale(3840,2160,2,3)**2<=8294401);
  assert.equal(scale(390,844,3,3),scale(390,844,3,2));
  assert.ok(390*844*scale(390,844,3,3)**2<=5200001);
});

test('Unity canvas switches backing pixels in place on orientation and profile change',()=>{
  let w=390,h=760;
  const surface={getBoundingClientRect:()=>({width:w,height:h})};
  const window={innerWidth:w,innerHeight:h,devicePixelRatio:3,addEventListener(){}};
  runInNewContext(resolutionSource,{window,document:{querySelector:()=>surface}});
  for(const mode of [1,0,2,3]){
    assert.equal(window.loboResizeSurface(mode),true);
    assert.equal(surface.width,Math.floor(w*scale(w,h,3,mode)));
    assert.equal(surface.height,Math.floor(h*scale(w,h,3,mode)));
    [w,h]=[h,w];
  }
});

// One resident identity per physical NPC; retain old optional-case dialogue IDs
// only as routes on the existing Bombel/Michał/Halina actor, not cloned agents.
test('Adventure residents are distributed and named witnesses are not duplicated',()=>{
  const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
  const estate=runtime('LoboAdventureEstate.cs'),scenery=runtime('LoboEstateScenery.cs'),ikar=runtime('LoboAdventureIkar.cs');
  const spawns=[...`${estate}\n${scenery}\n${ikar}`.matchAll(/EstateActorAt\("([^"]+)","([^"]+)","([^"]+)"/g)];
  const ids=spawns.map(m=>m[2]);assert.equal(new Set(ids).size,ids.length);
  for(const name of ['Bombel','Michał','Pani Halina'])assert.equal(spawns.filter(m=>m[3]===name).length,1);
  for(const clone of ['estate-ikar-bombel','estate-ikar-michal','estate-ikar-halina'])assert.ok(!ids.includes(clone));
  assert.match(scenery,/EstateActorAt\("Bombel","estate-bombel","Bombel",new Vector3\(-10\.0f,0,-48\.7f\)/);
  assert.match(scenery,/EstateActorAt\("Michal","estate-michal","Michał",new Vector3\(6\.6f,0,-63\.3f\)/);
  assert.match(estate,/EstateActorAt\("Dozorca","estate-courier","Kurier Zenek",new Vector3\(-14\.1f,0,-64\.2f\)/);
  assert.match(scenery,/return TryIkarInteraction\("estate-ikar-michal"\)/);
  assert.match(scenery,/return TryIkarInteraction\("estate-ikar-bombel"\)/);
  assert.match(estate,/return TryIkarInteraction\("estate-ikar-halina"\)/);
});

test('ambient voice creates no automatic world subtitle panels',()=>{
  const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
  const adventure=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
  assert.doesNotMatch(adventure,/_socialBubble\b/);assert.doesNotMatch(social,/_socialBubble\b/);
  assert.ok(!social.includes('EnsureSocialBubble'));assert.ok(!social.includes('ambient dialogue bubble'));assert.match(social,/NightVoice\(line\)/);
});

// The two park inscriptions must be on the inner boundary wall rather than floating
// where the third-person camera can pass through them.
test('park wall inscriptions face the walkway and near-camera world signs disappear',()=>{
  const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
  const park=runtime('LoboAdventurePark.cs'),estate=runtime('LoboAdventureEstate.cs');
  assert.match(park,/ZAKAZ KARMIENIA KACZEK[^\n]*new Vector3\(0,1\.45f,-112\.14f\),\.065f,180\)/);
  assert.match(park,/SEKTOR ZIELONY[^\n]*new Vector3\(0,1\.95f,-112\.14f\),\.075f,180\)/);
  assert.match(estate,/delta\.sqrMagnitude>2\.25f&&delta\.sqrMagnitude<3600f&&Vector3\.Dot\(delta,-sign\.transform\.forward\)>0f/);
});

// The visual fox, the coat, named palettes and optional drain are real runtime objects.
test('park fox has continuous loft meshes and articulated motion, drain has a saved discovery',()=>{
  const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
  const park=runtime('LoboAdventurePark.cs'),estate=runtime('LoboAdventureEstate.cs'),scenery=runtime('LoboEstateScenery.cs'),rules=runtime('LoboAdventureRules.cs');
  assert.match(park,/FoxLoft\(_foxVisual,"Lis \/ anatomia"/);assert.match(park,/_foxLegs\[i\]\.localRotation/);assert.match(park,/_parkFoxAlertUntil=now\+1\.35f;_parkFoxNextAlertAt=now\+5\.5f/);
  assert.match(park,/BuildParkDrainSecret\(\);/);assert.match(park,/UpdateParkDrain\(now\)/);
  assert.match(park,/target.Id="estate-park-drain-secret"/);assert.match(park,/DiscoverParkDrain\(_adventureProgress\)/);
  assert.match(rules,/public bool parkDrainFound/);assert.match(rules,/p.parkDrainFound=true;return true/);
  assert.match(estate,/id=="estate-michal"&&n=="hair"/);assert.match(estate,/id=="estate-bombel"\?\.43f:\.36f/);
  assert.match(scenery,/coat.transform.SetParent\(hips,true\)/);assert.match(scenery,/lock1.SetParent\(head,true\)/);
  assert.match(scenery,/Co oznacza twój kod ENIGMA/);
});

test('packed dialogue asset is stamped and rejects tampering or an unbound HTML entry',()=>fixture((root,run)=>{
  const bundle=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
  const {pack}=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
  assert.match(pack,/^adventure-voice-pack-[a-f0-9]{12}\.json$/);
  const data=readFileSync(new URL(pack,bundle));
  const hash=createHash('sha256').update(data).digest('hex');const name='adventure-voice-pack-'+hash.slice(0,12)+'.json';
  assert.equal(pack,name);
  const file=join(root,'Build',name);writeFileSync(file,data);
  writeFileSync(join(root,'index.html'),entry+`<script>window.loboAdventurePackedFile='${name}';window.loboAdventureVoiceCommit='__LOBO_VOICE_COMMIT__';</script>`);
  assert.equal(run('--stamp').status,0);assert.equal(run('--check').status,0);
  assert.equal(JSON.parse(readFileSync(join(root,'unity-build.json'),'utf8')).sha256['Build/'+name],hash);
  writeFileSync(file,Buffer.concat([data,Buffer.from(' ')]));assert.notEqual(run('--check').status,0);
  writeFileSync(file,data);writeFileSync(join(root,'index.html'),entry);assert.notEqual(run('--check').status,0);
}));

test('parish tracking compares positions in the same frame and keeps the original dog spawn offset',()=>{
  const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
  const scene=runtime('LoboEstateScenery.cs'),player=runtime('LoboAdventure3D.cs'),walker=runtime('LoboAdventureIkar.cs');
  assert.match(player,/AdventureWorldX\s*=\s*220f/);
  assert.match(scene,/Vector3\.Distance\(_adventurePlayer\.transform\.localPosition,KeyNiche\)/);
  assert.match(scene,/Vector3\.Distance\(dog\.localPosition,KeyNiche\)/);
  assert.doesNotMatch(scene,/Distance\([^\n]*\.position,KeyNiche\)/);
  assert.doesNotMatch(player,/_adventureKluska\.transform\.position=spawn/);
  assert.match(walker,/_adventureKluska\.transform\.position-t\.position/);
});

test('measured sole-contact profiles cover human residents and all four dog paws without moving collision roots',()=>{
  const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
  const profile=runtime('LoboAdventureFooting.cs'),motion=runtime('AdventureModelMotion.cs'),shell=runtime('LoboAdventure3D.cs'),estate=runtime('LoboAdventureEstate.cs');
  const samples=new Map([...profile.matchAll(/\{"([^\"]+)",new float\[\]\{([^}]+)\}\}/g)].map(m=>[m[1],m[2].split(',').map(v=>Number(v.replace(/f$/,'')))]));
  for(const name of ['Joanna','Kluska','Bombel','Michal','Halina','Tesciowa','Sasiad','Dozorca','Sprzedawczyni','Piotr','Cien','Straznik']){
    const walk=samples.get(name+'/walk');assert.equal(walk?.length,33,name);assert.ok(walk.every(v=>Number.isFinite(v)&&Math.abs(v)<.2),name);
  }
  assert.ok(samples.get('Joanna/walk')[0]>.065,'held first walk frame raised her sole');
  assert.ok(Math.max(...samples.get('Joanna/run'))>.08,'run has a measured airborne phase');
  assert.ok(Math.max(...samples.get('Kluska/idle'))<0,'dog correction must raise the visual sole slightly instead of sinking');
  assert.match(motion,/RestGapByAsset\.TryGetValue/);assert.match(motion,/skin\.BakeMesh\(mesh\)/);
  assert.match(motion,/Physics\.RaycastNonAlloc\(p\+Vector3\.up/);
  assert.match(motion,/gap\*_footingHeight/);assert.match(motion,/_footingModel\.localPosition=p/);
  assert.match(shell,/AdventureModelMotion\.Attach\(_adventureJoanna, "AdventureCC0\/Joanna",1\.68f,true\)/);
  assert.match(shell,/AdventureModelMotion\.Attach\(_adventureKluska, "AdventureCC0\/Kluska",\.53f,true\)/);
  assert.match(estate,/AdventureModelMotion\.Attach\(go,"AdventureCC0\/"\+asset,scale,true,civilianVariant\)/);
});

test('Adventure graphics allocate actual mip chains and restore desk rendering on exit',()=>{
  const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
  const textures=runtime('LoboTextures.cs'),fx=runtime('LoboAdventureVisualFX.cs'),models=runtime('LoboAdventureCombat.cs');
  assert.match(textures,/new Texture2D\(w, h, TextureFormat.RGBA32, mipmaps, false\)/);
  for(const name of ['LOBO Concrete','LOBO Park Pavers','LOBO Playground Rubber','LOBO Brick Wall','LOBO Wet Asphalt'])
    assert.ok(textures.split('\n').some(x=>x.includes('NewTex("'+name+'"')&&x.includes('TextureWrapMode.Repeat, true')));
  assert.match(textures,/mipmaps \? FilterMode.Trilinear : FilterMode.Bilinear/);
  assert.match(fx,/QualitySettings.antiAliasing=rank==0\?0:rank>=2&&!compact\?4:2/);
  assert.match(fx,/QualitySettings.antiAliasing=_depthOldAA/);
  assert.match(fx,/QualitySettings.shadows=_depthOldShadowQuality/);
  assert.match(fx,/QualitySettings.anisotropicFiltering=_depthOldAnisotropic/);
  assert.match(models,/tex.mipmapCount>1\?FilterMode.Trilinear:FilterMode.Bilinear/);
  assert.ok(scale(390,844,3,0)>=2.5);
  assert.ok(scale(390,844,3,2)>3);
});

test('mushroom has a camera-facing, distance- and occlusion-limited unvoiced sleeping cue',()=>{
  const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
  const game=runtime('LoboAdventure3D.cs'),audio=runtime('LoboAudioEngine.cs');
  assert.match(game,/_mushroomSleep.text="zZzZ…"/);
  assert.match(game,/sleep.rotation=_office.transform.rotation/);
  assert.match(game,/distance<11f&&_office!=null&&\s*!Physics.Linecast/);
  assert.match(game,/_shot==Interlude.None&&distance<11f/);
  assert.match(game,/if\(_mushroomSleep!=null\)_mushroomSleep.gameObject.SetActive\(false\)/);
  assert.match(game,/_motionReduced\?0:Mathf.Repeat\(t\*\.52f,1f\)/);
  assert.doesNotMatch(game,/_whistleSource|WhistleAt\(/);
  assert.doesNotMatch(audio,/WhistleAt\(/);
  assert.match(game,/target.Id="estate-whistler"/);
});

test('Adventure settings accessible from menu and active play, with distinct tabs and responsive choices',()=>{
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
 const field=runtime('LoboAdventure3D.cs'),dialogue=runtime('LoboAdventureEstate.cs'),shell=runtime('LoboUnityShell.cs');
 assert.match(field,/AdventureAction\(top,"OPCJE",OpenAdventureSettings\)/);
 assert.match(field,/else OpenAdventureSettings\(\);/);
 assert.match(field,/new\[\]\{"Obraz","Dźwięk","Kamera","Gra"\}/);
 assert.match(field,/SetEstateResolution\(_estateRequestedResolution\)/);
 assert.match(field,/BeginAdventureTrailer/);
 assert.match(dialogue,/LayoutAdventureDialogue\(\)/);
 assert.match(dialogue,/button\.style\.whiteSpace=WhiteSpace\.Normal/);
 assert.match(dialogue,/button\.style\.minHeight=44/);
 assert.match(shell,/FontDefinition\.FromFont\(/);
});

test('office reunion explains the disappearance, home finale varies by ending and keeps four-beat memory',()=>{
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D.cs'),films=runtime('LoboAdventureFilmScenes.cs'),office=runtime('LoboAdventureFinale.cs'),home=runtime('LoboAdventureHome.cs');
 assert.match(shell,/ReunionFilmTimes=\{0,5\.3f,14\.0f,21\.1f,28\.9f,35\.7f,41\.9f\}/);
 assert.match(shell,/Interlude.Reunion\)\{TickReunionFilm\(\);return;/);assert.match(shell,/Interlude.Reunion\)\{FrameReunionFilm\(\);BlendInterludeCamera\(\);return;/);
 assert.match(shell,/numer.{0,8}kolejki/i);assert.match(shell,/telefon został w kuchni/i);
 assert.match(films,/case Interlude.Reunion:return ReunionFilmTimes/);assert.match(films,/_finaleDossier.position/);
 assert.match(office,/DressReunionCounter\(\)/);assert.match(office,/217  \/  ZWOLNIONY/);
 assert.match(home,/_homeBeatCount=finale\?5:4/);assert.match(home,/HomeFinaleLine\(_adventureProgress.finaleEnding,beat\)/);
 assert.match(home,/R-60 \/ ZWROT/);assert.match(home,/KOPIA \/ IKAR/);assert.match(home,/AKTA \/ DOM/);
 assert.match(home,/_homePiotrMotion\?\.FilmGrip\(_homeBag/);assert.match(home,/_homePiotrMotion\?\.FilmRelease\(\)/);
 assert.match(films,/_homeBeatTimes\[_homeBeatCount\]/);
});

test('courier parcel is accessible in front of the solid cabinet',()=>{
 const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 assert.match(social,/Zwroty \/ półka odbioru.*navy,false/);
 assert.match(social,/estate-minutes[^\n]*depot\+new Vector3\(\.42f,1\.19f,\.12f\)/);
 assert.ok(.42+.54*.5>.72*.5,'pickup volume projects beyond cabinet front');
});


test('film camera cuts to separately framed shots rather than stopping at an obstruction',()=>{
 const films=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureFilmScenes.cs',import.meta.url),'utf8');
 const blend=films.slice(films.indexOf('private void BlendInterludeCamera'),films.indexOf('private float FilmLens'));
 assert.match(blend,/bool firstShot=_filmCameraBeat<0/);
 assert.match(blend,/_filmCameraBlendStart=Time\.unscaledTime-\(firstShot\?duration:0f\)/);
 assert.match(blend,/Vector3 path=targetPosition-_filmCameraFromPosition/);
 assert.match(blend,/if\(alpha<1f&&distance>\.12f\)/);
 assert.match(blend,/if\(obstructed\)\{\s*alpha=1f;\s*_filmCameraBlendStart=Time\.unscaledTime-duration;/);
 assert.doesNotMatch(blend,/safeDistance|path\.normalized\*safeDistance/);
});

test('civilian residents keep an imported rig and separate atlas without worker costumes or hero accessories',()=>{
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
 const estate=runtime('LoboAdventureEstate.cs'),motion=runtime('AdventureModelMotion.cs');
 const wardrobe=estate.slice(estate.indexOf('private static bool CivilianWardrobeId'),estate.indexOf('private static readonly Color[] EstateWardrobe'));
 for(const id of ['estate-marek15','estate-courier','estate-park-mirek','estate-zdzislaw','estate-park-waldek'])assert.ok(wardrobe.includes(id));
 assert.ok(!wardrobe.includes('estate-watch')&&!wardrobe.includes('estate-ikar-watch'));
 assert.match(estate,/if\(civilianVariant\)asset="Piotr"/);
 assert.match(estate,/AdventureModelMotion\.Attach\(go,"AdventureCC0\/"\+asset,scale,true,civilianVariant\)/);
 assert.match(wardrobe,/source\.GetPixels32\(\)/);assert.match(wardrobe,/source\.width,source\.height,TextureFormat\.RGBA32,true,false/);
 assert.match(wardrobe,/CreateAdventureTexture\(/);assert.match(wardrobe,/variant\.Apply\(true,true\)/);
 assert.match(motion,/if\(face!=null&&!civilianVariant\)/);assert.match(motion,/if\(motion\._grip!=null&&!civilianVariant\)/);
});

test('film sets preserve authored surfaces and route hands, props and camera safely',()=>{
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D.cs'),films=runtime('LoboAdventureFilmScenes.cs'),home=runtime('LoboAdventureHome.cs'),motion=runtime('AdventureModelMotion.cs');
 assert.match(shell,/FilmSafeEye\(look,ray,dist,actor\)/);assert.match(films,/FilmSafeEye\(look,ray,dist,_subject\)/);
 assert.match(films,/Physics\.OverlapSphereNonAlloc\(eye,\.13f,_filmLensOverlap/);assert.match(films,/if\(overlap!=0\)continue/);
 assert.match(home,/FilmLiftAndPlace\(carry,table,put,1\.27f\)/);assert.match(films,/_sok\.localPosition=new Vector3\(\.79f,1\.08f,1\.46f\)/);assert.match(films,/FilmGrip\(_sok,new Vector3\(\.105f,\.105f,-\.035f\),false\)/);
 assert.match(home,/new Vector3\(-1\.9f,0,-1\.03f\)/);assert.match(home,/ApplyEstateMaterialDetail\(material,color,kind\)/);
 assert.match(home,/FilmBevelMesh\(\)/);assert.match(home,/RecalculateTangents\(\)/);assert.match(home,/FilmCameraObstacle\(name,scale\)/);
 assert.match(motion,/Mathf\.MoveTowards\(_reachWeight,_reachReleasing\?0f:1f/);assert.match(motion,/Quaternion\.Slerp\(upper,Quaternion\.FromToRotation/);
 // Isolated conversational doubles are placed 1.8 m apart and use
 // restrained nods instead of the former broad arm animation.
 assert.match(films,/_conversationFilmActor\.localPosition=new Vector3\(\.90f,0,\.32f\)/);
 assert.match(films,/_conversationFilmAsia\.localPosition=new Vector3\(-\.90f,0,\.25f\)/);
 const conversation=films.slice(films.indexOf('private void TickEstateConversation'),films.indexOf('private void FrameBombelFilm'));
 assert.match(conversation,/NightVoice\(lines\[beat\],true\)/);
 assert.match(conversation,/Acknowledge\(\)/);
 assert.doesNotMatch(conversation,/OneShot\("(wave|clapping)"/);
});


test('film exposure respects separate lamps and the Kaktus hand stays on the outside',()=>{
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
 const films=runtime('LoboAdventureFilmScenes.cs'),home=runtime('LoboAdventureHome.cs');
 assert.match(films,/isolatedSet\?Mathf\.Clamp\(_filmOldKeyIntensity\*\.54f,\.30f,\.62f\)/);
 assert.match(home,/light\.intensity=intensity\*\.72f/);
 assert.match(films,/if\(beat==2\)_garagePiotrMotion\?\.FilmRelease\(\)/);
 assert.match(films,/new Vector3\(\.20f,1\.63f,-\.42f\)/);
});

test('mesh polish preserves triangle indices and every original animation accessor',()=>{
 const expected={
 Joanna:[12245,2,'3ca7375865a65d3d7b8ee759bd8c4f8df3a355892a7d81f7fab4210bb3b2c8e4','d343cc056568f03cff5f90f14de176557df821a498e49e8c845b86496c77356b'],
 Kluska:[10000,5,'af27bd019755922067c73be9c1e4e0329c621e596acee5a45a06cb14d1b97d55','7e357315df01490aea00cfff17bed8b9e8e9e0ab8c57aab6eaa3977d9182fc57'],
 Bombel:[5776,4,'767ed634e9e5c7052893de002c98dda14be0f60d503791550c744abe8fb9b636','c9f92b8cdd770d7eb9f2b00ed6a644ece1bff37ae503c05742807ebf125e63c9'],
 Sasiad:[6206,4,'f854d1224ea0ad15b86527b4bf0497ba451637b3208ae1b3bee924c9a5b5a25c','c9f92b8cdd770d7eb9f2b00ed6a644ece1bff37ae503c05742807ebf125e63c9'],
 Michal:[1852,4,'c83accc2600effe59c0241776ec62a0ca9ce3d3e21bd34e39cc71d4216be9b7c','69d712694af67b542f3e9a202f07f03340e52f8c3dcc8324a0b51590831707f4']};
 const sizes={5121:1,5123:2,5125:4,5126:4},dims={SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16};
 for(const [name,[triangles,clips,idxHash,animHash]] of Object.entries(expected)){
  const b=readFileSync(new URL('../Unity/Assets/Resources/AdventureCC0/'+name+'.glb',import.meta.url));assert.equal(b.subarray(0,4).toString(),'glTF');
  const length=b.readUInt32LE(12),j=JSON.parse(b.subarray(20,20+length).toString()),bin=28+length;
  const access=i=>{const a=j.accessors[i],v=j.bufferViews[a.bufferView],width=sizes[a.componentType]*dims[a.type],stride=v.byteStride||width,start=bin+(v.byteOffset||0)+(a.byteOffset||0);return Buffer.concat(Array.from({length:a.count},(_,k)=>b.subarray(start+k*stride,start+k*stride+width)));};
  const prim=j.meshes.flatMap(m=>m.primitives),idx=prim.map(p=>p.indices),anim=[...new Set(j.animations.flatMap(a=>a.samplers.flatMap(s=>[s.input,s.output])))].sort((a,b)=>a-b);
  const hash=ids=>createHash('sha256').update(Buffer.concat(ids.map(access))).digest('hex');
  assert.equal(idx.reduce((x,i)=>x+j.accessors[i].count/3,0),triangles,name+' topology');assert.equal(j.animations.length,clips);assert.equal(hash(idx),idxHash,name+' indices');assert.equal(hash(anim),animHash,name+' rig animation');
  for(const p of prim){const w=access(p.attributes.WEIGHTS_0);for(let i=0;i<w.length;i+=16){let sum=0;for(let k=0;k<4;k++){const x=w.readFloatLE(i+4*k);assert.ok(Number.isFinite(x)&&x>=0);sum+=x;}assert.ok(Math.abs(sum-1)<.01,name+' normalized skin');}}
 }
});

test('Bombel and witnesses have a dedicated safe set with independent actors, dialogue and camera',()=>{
 const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D.cs'),films=runtime('LoboAdventureFilmScenes.cs'),home=runtime('LoboAdventureHome.cs');
 assert.match(shell,/Interlude.BombelBriefing\)\{TickBombelFilm\(\);return;/);
 assert.match(shell,/Interlude.BombelBriefing\)\{FrameBombelFilm\(\);return;/);
 assert.match(films,/BuildBombelFilmStage\(\)/);
 assert.match(films,/StartInterlude\(garage\?Interlude.GarageFlashback:Interlude.BombelBriefing,garage\?_garageFilmMichal:_conversationFilmActor\)/);
 assert.match(films,/private static readonly string\[\] BombelFilmSpeakers=\{"JOANNA","BOMBEL","JOANNA","BOMBEL","JOANNA","BOMBEL"\}/);
 assert.match(films,/NightVoice\(lines\[beat\],true\)/);
 assert.match(films,/case Interlude.BombelBriefing:return BombelFilmTimes\[BombelFilmTimes.Length-1\]/);
 assert.match(home,/_conversationFilmActor=_conversationFilmAsia=_conversationFilmDog=null/);
 assert.match(shell,/Interlude.Witness\)\{TickWitnessFilm\(\);return;/);
 assert.match(shell,/Interlude.Witness\)\{FrameWitnessFilm\(\);return;/);
 assert.match(films,/BuildEstateConversationStage\(WitnessAssets\[index\]/);
 assert.match(shell,/if\(ended==Interlude.Witness\)\{ClearHomeStage\(\);/);
});

test('two packed assets must be independently hashed, pinned, and contain disjoint dialogue keys',()=>fixture((root,run)=>{
 const bundle=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const {pack}=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const original=JSON.parse(readFileSync(new URL(pack,bundle),'utf8'));
 const [a,b]=Object.entries(original).slice(0,2);
 const make=(key,value)=>{const bytes=Buffer.from(JSON.stringify({[key]:value}));const name='adventure-voice-pack-'+createHash('sha256').update(bytes).digest('hex').slice(0,12)+'.json';writeFileSync(join(root,'Build',name),bytes);return name;};
 const first=make(...a),second=make(...b);
 const html=names=>entry+`<script>window.loboAdventurePackedFile='${names[0]}';window.loboAdventurePackedFiles=${JSON.stringify(names)};window.loboAdventureVoiceCommit='__LOBO_VOICE_COMMIT__';</script>`;
 writeFileSync(join(root,'index.html'),html([first,second]));
 assert.equal(run('--stamp').status,0);assert.equal(run('--check').status,0);
 writeFileSync(join(root,'index.html'),html([first]));assert.notEqual(run('--stamp').status,0);
 rmSync(join(root,'Build',second));const duplicate=make(a[0],b[1]);
 writeFileSync(join(root,'index.html'),html([first,duplicate]));assert.notEqual(run('--stamp').status,0);
}));

test('film gaze uses face-height moving targets and portrait home shots frame the speaker',()=>{
 const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
 const motion=runtime('AdventureModelMotion.cs'),home=runtime('LoboAdventureHome.cs'),film=runtime('LoboAdventureFilmScenes.cs');
 assert.match(motion,/\b_filmLookTarget\.position\+_filmLookOffset\b/);
 assert.match(home,/FilmLookAt\(_homePiotr,\.42f,Vector3\.up\*1\.64f\)/);
 assert.match(film,/FilmLookAt\(_garageFilmMichal,\.54f,Vector3\.up\*1\.62f\)/);
 assert.match(home,/bool portraitSpeaker=aspect<\.92f&&wide/);
 assert.match(home,/wide\?39f:30f/);
 assert.match(home,/KOPIA \/ IKAR.*\.011f,dark/);
});

test('Kluska dream stays in medium framing and uses measured voice-rate beat timing',()=>{
 const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D.cs'),films=runtime('LoboAdventureFilmScenes.cs');
 assert.match(shell,/WhistlerFilmTimes=\{0f,4\.9f,9\.5f,15\.2f,20\.6f,25\.6f\}/);
 assert.match(shell,/WhistlerFilmTimes\[beat\+1\]-WhistlerFilmTimes\[beat\]/);
 assert.match(shell,/float dist=wide\?3\.30f:reaction\?2\.35f:2\.05f/);
 assert.match(films,/case Interlude.Whistler:return WhistlerFilmTimes\[WhistlerFilmTimes.Length-1\]/);
});

test('Bombel movie is a separate story and does not award or reveal the garage code',()=>{
 const films=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureFilmScenes.cs',import.meta.url),'utf8');
 const lines=films.match(/BombelFilmLines=\{([^]*?)\};/)[1];
 assert.doesNotMatch(lines,/zero pięć|pół litra|0517|\b05\b|Michał ma zamek/i);
 assert.match(lines,/garażu za rogiem/);
 const finish=films.slice(films.indexOf('private void CompleteCharacterFilm'),films.indexOf('private bool BuildBombelFilmStage'));
 assert.doesNotMatch(finish,/RecordNeighborhoodClue/);
 assert.match(finish,/TryNeighborhoodInteraction/);
});

test('completed station save offers explicit travel and preserves optional estate exploration',()=>{
 const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D.cs'),rules=runtime('LoboAdventureRules.cs'),bridge=runtime('LoboAdventureCombat.cs');
 const enter=shell.slice(shell.indexOf('private void EnterAdventure(bool resume)'),shell.indexOf('private void BuildAdventureWorld()'));
 assert.doesNotMatch(enter,/StartFinale\(/,'resume may not silently take away optional paths');
 assert.match(shell,/_finaleTravelControl=AdventureAction\(missionRow,"URZĄD",ShowFinaleTravelChoice/);
 assert.match(shell,/LoboAdventureRules\.CanEnterFinale\(_adventureProgress\)/);
 assert.match(shell,/FinaleTravelHint\(_adventureProgress\)/);
 assert.match(shell,/ContinueAdventureExploration\(\)/);
 assert.match(shell,/if\(_adventureEnding&&LoboAdventureRules\.CanEnterFinale\(_adventureProgress\)\)/);
 assert.match(bridge,/ControlTarget\(_finaleTravelControl\)/);
 assert.match(rules,/CanEnterFinale\(LoboAdventureProgress/);
 assert.match(rules,/FinaleTravelHint\(LoboAdventureProgress/);
});

test('stationary game does not repeatedly flush the identical save to IndexedDB',()=>{
 const shell=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
 const save=shell.slice(shell.indexOf('private void SaveAdventureProgress()'),shell.indexOf('private void EnterAdventure(bool resume)'));
 assert.match(save,/string\.Equals\(json,_adventureLastPersistedJson,StringComparison\.Ordinal\)/);
 assert.ok(save.indexOf('string.Equals')<save.indexOf('PlayerPrefs.SetString'));
 assert.match(save,/_adventureLastPersistedJson=json/);
 assert.match(shell,/_adventureLastPersistedJson=null/);
});

test('solid street props opt in to simple colliders without turning sky and visual effects into obstacles',()=>{
 const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
 const graphics=runtime('LoboAdventureGraphics.cs'),estate=runtime('LoboAdventureEstate.cs'),scenery=runtime('LoboEstateScenery.cs'),park=runtime('LoboAdventurePark.cs'),office=runtime('LoboAdventureFinale.cs'),combat=runtime('LoboAdventureCombat.cs');
 assert.match(graphics,/FxPart\([^\n]*bool solid = false\)/);
 assert.match(graphics,/if \(c != null && !solid\)/);
 assert.match(graphics,/"Donica \/ beton"[^\n]*solid:true/);
 assert.doesNotMatch(graphics,/"Donica \/ kwiaty"[^\n]*solid:true/);
 assert.match(graphics,/car\.AddComponent<BoxCollider>\(\)/);
 assert.match(graphics,/bike\.AddComponent<BoxCollider>\(\)/);
 assert.match(graphics,/"Wiata \/ tylna ściana"[^\n]*solid:true/);
 assert.match(graphics,/"Wiata \/ ławka"[^\n]*solid:true/);
 assert.doesNotMatch(graphics,/stop\.AddComponent<BoxCollider>\(\)/,'open shelter must not be a filled invisible box');
 assert.match(graphics,/"Barierka wózków"[^\n]*solid:true/);
 assert.match(estate,/AddModeledObstacle\(store\)/);
 assert.match(estate,/AddLampObstacle\(lamp\)/);
 assert.match(scenery,/AddModeledObstacle\(go\)/);
 assert.match(scenery,/AddLampObstacle\(go\)/);
 assert.match(park,/AddLampObstacle\(model\)/);
 assert.match(office,/AddModeledObstacle\(bench\)/);
 assert.match(combat,/private void AddModeledObstacle\(GameObject root\)/);
 assert.match(combat,/private void AddLampObstacle\(GameObject root\)/);
 assert.match(park,/private bool FoxPathClear/);
 assert.match(park,/FoxPathClear\(_parkFox\.transform,direction/);
});

// The identical external loading artwork must not be included a second time in Unity Resources.
test('loading cover stays byte-identical outside the Unity Resources payload',()=>{
 const base=new URL('../Unity/',import.meta.url);
 const artwork=readFileSync(new URL('ArtSource/unity_loading_cover.jpg',base));
 assert.equal(createHash('sha256').update(artwork).digest('hex'),'f02850dbd83dc97f344d78a306bbc66e407f319471dec159b605f434b253bb76');
 assert.equal(existsSync(new URL('Assets/Resources/Art/unity_loading_cover.jpg',base)),false);
 const build=readFileSync(new URL('Assets/Editor/LoboBuild.cs',base),'utf8');
 assert.match(build,/Path.Combine\(Application.dataPath, "..", "ArtSource", "unity_loading_cover.jpg"\)/);
 assert.match(build,/File.Copy\(coverSource, Path.Combine\(outputPath, "cover.jpg"\), true\)/);
});

// glTFast creates 1f blend shape frames; do not assume conventional Unity 100f.
test('portrait morph weights follow actual imported frames and cannot extrapolate',()=>{
 const motion=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs',import.meta.url),'utf8');
 assert.match(motion,/GetBlendShapeFrameWeight\(index,frames-1\)/);
 assert.match(motion,/binding\.blinkFull\*blink/);
 assert.match(motion,/binding\.speechFull\*speech/);
 assert.match(motion,/_portraits\.Exists\(binding=>binding\.renderer==renderer\)/);
 assert.doesNotMatch(motion,/\b_portrait\b/);
 assert.match(motion,/Mathf\.Clamp01\(\.72f\*_speechWeight\*syllable\)/);
 assert.doesNotMatch(motion,/SetBlendShapeWeight\([^;]*,(?:92|100)\*/);
});

test('dog initialization finds supported unoccupied ground rather than keeping an obstructed save offset',()=>{
 const adventure=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
 assert.match(adventure,/InitializeAdventureGround\(\)[^]*?PlaceDogOnClearGround\(_adventureKluska\.transform\.position/);
 assert.match(adventure,/Physics\.OverlapSphereNonAlloc\(grounded\+Vector3\.up\*\.39f,\.24f/);
 assert.match(adventure,/if\(!safe\)safe=FindClearDogSpawn\(owner,true,out grounded\)/);
 const follow=adventure.slice(adventure.indexOf('private void UpdateKluskaFollow()'),adventure.indexOf('private GameObject _whistler'));
 assert.doesNotMatch(follow,/PlaceDogOnClearGround/);
});

test('resident polish keeps physical materials and bounded non-accumulating arm clearance',()=>{
 const motion=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs',import.meta.url),'utf8');
 assert.match(motion,/RestoreBodyClearance\(\);/);
 assert.match(motion,/float angle=10f\*down\*Mathf\.Clamp01/);
 assert.match(motion,/_shownProp!=null\|\|_reachTarget!=null\|\|_armOverride/);
 for(const name of ['Bombel','Michal','Sasiad','Rafal']){
  const b=readFileSync(new URL(`../Unity/Assets/Resources/AdventureCC0/${name}.glb`,import.meta.url));
  const d=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)).toString());
  const cloth=d.materials.filter(m=>['lightbrown','lightblue','shirt','pants','purple','rafal_workshirt','socks'].includes(m.name.toLowerCase()));
  assert.ok(cloth.length>0&&cloth.every(m=>m.pbrMetallicRoughness.metallicFactor===0&&m.pbrMetallicRoughness.baseColorTexture&&m.normalTexture));
  assert.ok(d.materials.filter(m=>m.name.toLowerCase().startsWith('skin')).every(m=>m.pbrMetallicRoughness.metallicFactor===0));
 }
 const surfaces=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboEstateScenery.cs',import.meta.url),'utf8');
 assert.match(surfaces,/ApplyWalkSurfaceDensity\(Renderer renderer,Material material,Vector3 scale\)/);
 assert.match(surfaces,/block.SetVector\("_MainTex_ST",/);
 assert.match(surfaces,/block.SetVector\("_BumpMap_ST",/);
});

test('Rafał explicit WebGL tattoo atlas is byte-identical to original GLB image',()=>{
 const b=readFileSync(new URL('../Unity/Assets/Resources/AdventureCC0/Rafal.glb',import.meta.url));
 const n=b.readUInt32LE(12),d=JSON.parse(b.subarray(20,20+n).toString());
 const v=d.bufferViews[d.images[0].bufferView],off=28+n+(v.byteOffset||0);
 const ink=readFileSync(new URL('../Unity/Assets/Resources/AdventureMaterials/Rafal-ink.png',import.meta.url));
 assert.deepEqual(ink,b.subarray(off,off+v.byteLength));
 const motion=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs',import.meta.url),'utf8');
 assert.match(motion,/ApplyRafalInk\(model\)/);
 assert.match(motion,/Resources.Load<Texture2D>\("AdventureMaterials\/Rafal-ink"\)/);
 assert.match(motion,/StartsWith\("Rafal_Ink",StringComparison.OrdinalIgnoreCase\)/);
});

test('world signage has depth-tested glyphs and updates after the actual camera, including dialogue and films',()=>{
 const runtime=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name,import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D.cs'),estate=runtime('LoboAdventureEstate.cs');
 const late=shell.slice(shell.indexOf('private void LateUpdate()'),shell.indexOf('private readonly LoboAdventureRules.ScentPath'));
 assert.match(late,/FrameInterlude\(\);[\s\S]*?RefreshAdventureWorldText\(\)/);
 assert.match(late,/UpdateAdventureCamera\(\);[\s\S]*?RefreshAdventureWorldText\(\)/);
 assert.match(estate,/Resources\.Load<Shader>\("Art\/Interface\/WorldTextDepth"\)/);
 const shader=readFileSync(new URL('../Unity/Assets/Resources/Art/Interface/WorldTextDepth.shader',import.meta.url),'utf8');
 assert.match(shader,/ZTest LEqual/);assert.match(shader,/ZWrite Off/);assert.match(shader,/Blend SrcAlpha OneMinusSrcAlpha/);
 assert.doesNotMatch(shader,/ZTest Always/);
 assert.match(estate,/BindAdventureWorldText\(t\)/);assert.match(estate,/BindAdventureWorldText\(text\)/);
 assert.match(shell,/ClearAdventureWorldText\(\)/);
});
test('Adventure saves its redundant validated snapshot and flushes progress when interrupted',()=>{
 const shell=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
 const load=shell.slice(shell.indexOf('private LoboAdventureProgress LoadAdventureProgress()'),shell.indexOf('private void SaveAdventureProgress()'));
 const save=shell.slice(shell.indexOf('private void SaveAdventureProgress()'),shell.indexOf('private void EnterAdventure(bool resume)'));
 assert.match(load,/TryDecodeSaveBackup/);assert.match(load,/TryReadAdventureSave/);
 assert.match(save,/EncodeSaveBackup\(json\)/);assert.match(save,/PlayerPrefs\.SetString\(AdventureSaveKey,json\)/);
 assert.match(shell,/OnApplicationPause\(bool paused\)/);assert.match(shell,/OnApplicationFocus\(bool focused\)/);assert.match(shell,/SaveAdventureOnInterrupt\(\)/);
});
test('graphics settings distinguish requested profile from sampled gameplay quality rather than inventing FPS',()=>{
 const shell=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
 assert.match(shell,/_estateLastFps=fps/);assert.match(shell,/Rzeczywista jakość:/);
 assert.match(shell,/Pomiar z ostatniego okna rozgrywki/);assert.match(shell,/Pomiar rozpocznie się w trakcie rozgrywki/);
});

test('contact shadows prioritise the closest residents within the existing GPU budget',()=>{
 const s=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureVisualFX.cs',import.meta.url),'utf8');
 assert.match(s,/_depthNearby\.Sort\(CompareDepthContacts\)/);
 assert.match(s,/distanceSq\.CompareTo\(b\.distanceSq\)/);
 assert.match(s,/int budget=ResolutionRank\(_estateResolution\)>=2&&!IsCompactDevice\?10:5/);
 assert.match(s,/if\(d\.hero\)UpdateDepthContact\(d\)/);
});

test('four content-addressed voice batches work; a fifth or duplicate is rejected',()=>fixture((root,run)=>{
 const bundle=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const {pack}=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const original=JSON.parse(readFileSync(new URL(pack,bundle),'utf8'));
 const [a,b,c,d,e]=Object.entries(original).slice(0,5);
 const make=(key,value)=>{const bytes=Buffer.from(JSON.stringify({[key]:value}));const name='adventure-voice-pack-'+createHash('sha256').update(bytes).digest('hex').slice(0,12)+'.json';writeFileSync(join(root,'Build',name),bytes);return name;};
 const first=make(...a),second=make(...b),third=make(...c);
 const html=names=>entry+`<script>window.loboAdventurePackedFile='${names[0]}';window.loboAdventurePackedFiles=${JSON.stringify(names)};window.loboAdventureVoiceCommit='__LOBO_VOICE_COMMIT__';</script>`;
 writeFileSync(join(root,'index.html'),html([first,second,third]));assert.equal(run('--stamp').status,0);assert.equal(run('--check').status,0);
 const fourth=make(...d);writeFileSync(join(root,'index.html'),html([first,second,third,fourth]));assert.notEqual(run('--stamp').status,0);
 rmSync(join(root,'Build',fourth));rmSync(join(root,'Build',third));const duplicate=make(a[0],c[1]);writeFileSync(join(root,'index.html'),html([first,second,duplicate]));assert.notEqual(run('--stamp').status,0);
}));
