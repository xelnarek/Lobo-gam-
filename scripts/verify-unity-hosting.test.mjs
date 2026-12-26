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
 assert.match(home,/FilmLiftAndPlace\(carry,table,put,1\.27f\)/);assert.match(films,/FilmLiftAndPlace\(held,new Vector3\(\.79f,1\.08f,1\.46f\)/);
 assert.match(home,/new Vector3\(-1\.9f,0,-1\.03f\)/);assert.match(home,/ApplyEstateMaterialDetail\(material,color,kind\)/);
 assert.match(home,/FilmBevelMesh\(\)/);assert.match(home,/RecalculateTangents\(\)/);assert.match(home,/FilmCameraObstacle\(name,scale\)/);
 assert.match(motion,/Mathf\.MoveTowards\(_reachWeight,_reachReleasing\?0f:1f/);assert.match(motion,/Quaternion\.Slerp\(upper,Quaternion\.FromToRotation/);
 assert.match(shell,/if\(actorGap>1\.55f\)/);assert.match(shell,/NightVoice\(lines\[beat\],bombel\)/);
});
