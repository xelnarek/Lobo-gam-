import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,readdirSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {runInNewContext} from 'node:vm';
const source=readFileSync(new URL('../Unity/Assets/Editor/PlayerVoice.js.txt',import.meta.url),'utf8');
function fixture(extra={}){
 const played=[],spoken=[];const synth={getVoices:()=>[{lang:'pl-PL',localService:true}],speak(u){spoken.push(u);u.onstart?.()},cancel(){},resume(){}};
 const window={loboAdventureRecordings:{'Witaj Asiu':'adventure-voice-0123456789ab.ogg'},loboAdventureVoiceCommit:'a'.repeat(40),speechSynthesis:synth,SpeechSynthesisUtterance:function(t){this.text=t},Audio:class{constructor(url){this.url=url;played.push(this)}play(){this.onplaying?.();return Promise.resolve()}pause(){this.paused=true}removeAttribute(){}load(){}},addEventListener(){},setTimeout(){return 1},clearTimeout(){},...extra};
 runInNewContext(source,{window}); return {window,played,spoken};
}
test('prepared Polish recording takes priority, uses version-pinned local audio and cancels without device synthesis',()=>{const f=fixture();f.window.loboSpeakPolish('Witaj Asiu',.7,1.1,false);assert.equal(f.played.length,1);assert.equal(f.played[0].url,'Build/adventure-voice-0123456789ab.ogg?v='+'a'.repeat(40));assert.equal(f.played[0].volume,.7);assert.equal(f.played[0].playbackRate,1.1);assert.equal(f.spoken.length,0);assert.equal(f.window.loboPolishVoiceStatus(false),4);f.window.loboSpeakPolish('',1,1,false);assert.equal(f.played[0].paused,true)});
test('missing recording uses local Polish fallback; late failure from a cancelled audio does not speak',()=>{const f=fixture();f.window.loboSpeakPolish('Witaj Asiu',1,1,false);const old=f.played[0];f.window.loboSpeakPolish('Inna kwestia',1,1,false);old?.onerror?.();assert.equal(f.spoken.length,1);assert.equal(f.spoken[0].text,'Inna kwestia')});

const bundle=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
test('all indexed Adventure voice files are local, exact content-addressed OGGs and include the new resident dialogue',()=>{
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 assert.ok(Object.keys(index).length>=120);
 const clips=readdirSync(bundle).filter(n=>n.endsWith('.ogg'));
 for(const [text,filename] of Object.entries(index)){
  assert.ok(text.trim());assert.match(filename,/^adventure-voice-[a-f0-9]{12}\.ogg$/);
  const data=readFileSync(new URL(filename,bundle));assert.equal(data.subarray(0,4).toString(),'OggS');
  assert.equal(createHash('sha256').update(data).digest('hex').slice(0,12),filename.slice(16,28));
 }
 assert.equal(new Set(Object.values(index)).size,clips.length);
 assert.ok(index['I wymyśliłeś?']);
 assert.ok(index['Wrocław: człowiek wybiera tramwaj, a tramwaj wybiera człowieka.']);
});

const packedFiles=readdirSync(bundle).filter(n=>/^adventure-voice-pack-[a-f0-9]{12}\.json$/.test(n));
test('new AI voice lines are bundled with content hashes, no extra WebGL data or duplicates',()=>{
 assert.equal(packedFiles.length,1);
 const data=readFileSync(new URL(packedFiles[0],bundle));
 assert.ok(data.length<4*1024*1024);assert.ok(createHash('sha256').update(data).digest('hex').startsWith(packedFiles[0].match(/pack-([a-f0-9]{12})/)[1]));
 const pack=JSON.parse(data),index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 assert.equal(credits.pack,packedFiles[0]);assert.equal(credits.generator,'AI Voice Generator');assert.equal(Object.keys(pack).length,credits.clips.length);
 for(const c of credits.clips){assert.ok(!Object.hasOwn(index,c.line));const ogg=Buffer.from(pack[c.line],'base64');assert.equal(ogg.subarray(0,4).toString(),'OggS');assert.equal(createHash('sha256').update(ogg).digest('hex'),c.sha256)}
 assert.ok(Object.hasOwn(pack,'Bączek kręci się na placu przed kościołem.'));
 assert.ok(Object.hasOwn(pack,'Czerwony telefon został na klatce 7C.'));
 assert.ok(Object.hasOwn(pack,'Powrót do przeszłości. Wystarczy wejść do windy i nacisnąć guzik z napisem „remont 1994”.'));
 assert.ok(Object.keys(pack).some(t=>t.includes('Legnickiej')));assert.ok(Object.keys(pack).some(t=>t.includes('studzienki')||t.includes('wynurzenie')));
});
test('packed dialogue fetch is version-pinned; previously recorded voice and missing-line fallback remain',async()=>{
 const file=packedFiles[0],pack=JSON.parse(readFileSync(new URL(file,bundle),'utf8')),line=Object.keys(pack)[0];
 const seen=[];const f=fixture({loboAdventurePackedFile:file,fetch:async url=>{seen.push(url);return {ok:true,json:async()=>pack}}});
 await new Promise(resolve=>setImmediate(resolve));f.window.loboSpeakPolish(line,.8,1,false);
 assert.equal(seen[0],'Build/'+file+'?v='+'a'.repeat(40));assert.equal(f.played[0].url,'data:audio/ogg;base64,'+pack[line]);assert.equal(f.spoken.length,0);
 f.window.loboSpeakPolish('Witaj Asiu',1,1,false);assert.equal(f.played.length,2);
 f.window.loboSpeakPolish('Nieznana kwestia',1,1,false);assert.equal(f.spoken.at(-1).text,'Nieznana kwestia');
});
test('late packed voice does not play after cancellation',async()=>{
 let resolvePack;const f=fixture({loboAdventurePackedFile:packedFiles[0],fetch:()=>new Promise(r=>resolvePack=r)});
 const pack=JSON.parse(readFileSync(new URL(packedFiles[0],bundle),'utf8'));f.window.loboSpeakPolish(Object.keys(pack)[0],1,1,false);f.window.loboSpeakPolish('',1,1,false);
 resolvePack({ok:true,json:async()=>pack});await new Promise(r=>setImmediate(r));assert.equal(f.played.length,0);assert.equal(f.spoken.length,0);
});

// Witness dialogue choices cannot drift from the content-addressed recordings.
test('Sabat witnesses have distinct voices and all progress replies have recorded audio',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
 const comedy=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureComedy.cs',import.meta.url),'utf8');
 assert.match(comedy,/SetAdventureStatus\(LoboAdventureRules\.RecordCovenWitness\(p,witness\)\)/);
 const method=rules.match(/public static string RecordCovenWitness\([^]*?\n        public static bool JudgeCoven/)[0];
 const variants=Array.from(method.matchAll(/"([^"\n]+)"/g),m=>m[1]);
 assert.equal(variants.length,6);assert.equal(new Set(variants).size,6);
 const styles={Wanda:'fancy',Bronka:'crisp',Lidka:'delicate'};
 for(const [speaker,voice] of Object.entries(styles)){
  const lines=credits.clips.filter(c=>c.speaker===speaker);assert.equal(lines.length,4);
  assert.ok(lines.every(c=>c.voice===voice&& (method.includes(c.line)||comedy.includes(c.line))));
  assert.equal(lines.filter(c=>variants.includes(c.line)).length,2);
 }
 const judge=credits.clips.filter(c=>c.speaker==='Sabat — moderator');assert.equal(judge.length,3);
 assert.ok(judge.every(c=>c.voice==='clear'&&(rules.includes(c.line)||comedy.includes(c.line))));
});

test('ambient life rotates the actual resolved lines and preserves speaker pairing',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 assert.match(social,/LocalExchange\(ResidentPairs\[i,0\],ResidentPairs\[i,1\],ref first,ref reply\)/);
 assert.match(social,/!CanSpeakAmbient\(first,now\)\|\|!CanSpeakAmbient\(reply,now\)/);
 assert.match(social,/CanSpeakAmbient\(aside,now\)/);
 assert.match(social,/_ambientLastPlayed\.Clear\(\)/);
 assert.match(social,/if\(p\.metPiotr\).*?\n/s);
 const added=credits.clips.filter(c=>['Asia','estate-halina','estate-watch'].includes(c.speaker)&&social.includes(c.line));
 assert.equal(added.filter(c=>c.speaker==='Asia'&&c.voice==='clear').length,4);
 assert.ok(added.some(c=>c.speaker==='estate-halina'&&c.voice==='delicate'&&c.line.includes('fryzjerem')));
 assert.ok(added.some(c=>c.speaker==='estate-watch'&&c.voice==='deep'&&c.line.includes('Na wodę')));
});

// Moving a single existing clip into the pack frees one archive entry for the original prologue without dropping audio.
test('original dialogue is preserved byte for byte while adding a second video',()=>{
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const pack=JSON.parse(readFileSync(new URL(packedFiles[0],bundle),'utf8'));
 assert.ok(!Object.hasOwn(index,'Gramy kolejny numer?'));
 assert.equal(createHash('sha256').update(Buffer.from(pack['Gramy kolejny numer?'],'base64')).digest('hex').slice(0,12),'b75bc8d574a2');
 assert.ok(Object.keys(index).length+Object.keys(pack).length>=230);
});

// Film captions must resolve to prerecorded audio, with each recorded clip fitting its visual beat.
test('all new cinematic lines resolve to recorded speech with enough time before the next shot',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const pack=JSON.parse(readFileSync(new URL(packedFiles[0],bundle),'utf8'));
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n+'.cs',import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D'),films=runtime('LoboAdventureFilmScenes'),home=runtime('LoboAdventureHome');
 const array=(s,n)=>s.match(new RegExp('\\b'+n+'\\s*=\\s*\\{([\\s\\S]*?)\\};'))[1];
 const lines=(s,n)=>[...array(s,n).matchAll(/"([^"\n]+)"/g)].map(m=>m[1]);
 const ticks=(s,n)=>[...array(s,n).matchAll(/\d+(?:\.\d+)?f?/g)].map(m=>Number(m[0].replace('f','')));
 const homeLines=[...home.match(/private string HomeFinaleLine\([^]*?\n        private readonly float/)[0].matchAll(/"([^"\n]+)"/g)].map(m=>m[1]);
 const groups=[['reunion',lines(shell,'Reunion')],['home',homeLines],['garage',lines(films,'GarageFilmLines')],['witness',lines(films,'WitnessReels')],['bombel',lines(films,'BombelFilmLines')],['cinema',lines(films,'CinemaFilmLines')]];
 for(const [scene,dialogue] of groups)for(const line of dialogue){assert.ok(Object.hasOwn(pack,line)||Object.hasOwn(index,line),scene+' missing voice: '+line);const c=credits.clips.find(x=>x.line===line);assert.ok(c&&c.duration>0,'Missing measured duration: '+line);assert.ok(['AI Voice Generator','Piper TTS'].includes(c.generator),'Missing audio origin: '+line);}
 const check=(dialogue,timing)=>{assert.equal(timing.length,dialogue.length+1);for(let i=0;i<dialogue.length;i++){const c=credits.clips.find(x=>x.line===dialogue[i]);assert.ok(timing[i+1]-timing[i]>=c.duration+.25,'Audio cut off: '+c.line)}};
 check(groups[0][1],ticks(shell,'ReunionFilmTimes'));check(groups[2][1],ticks(films,'GarageFilmTimes'));check(groups[4][1],ticks(films,'BombelFilmTimes'));check(groups[5][1],ticks(films,'CinemaFilmTimes'));
 const witnessTimes=[...array(films,'WitnessFilmTimes').matchAll(/new\[\]\{([^}]+)\}/g)].map(m=>[...m[1].matchAll(/\d+(?:\.\d+)?f?/g)].map(x=>Number(x[0].replace('f',''))));assert.equal(witnessTimes.length,3);for(let i=0;i<3;i++)check(groups[3][1].slice(3*i,3*i+3),witnessTimes[i]);
 const homeTimes=ticks(home,'HomeFinaleVoiceDurations');const max=(xs)=>Math.max(...xs.map(line=>credits.clips.find(x=>x.line===line).duration));const homeBeats=[[homeLines[0]],[homeLines[1]],homeLines.slice(2,5),[homeLines[5]],homeLines.slice(6)];for(let i=0;i<5;i++)assert.ok(homeTimes[i]+.85>=max(homeBeats[i])+.25,'Home beat can truncate speech');
 const added=credits.clips.filter(c=>c.generator==='Piper TTS');assert.equal(added.length,16);assert.ok(added.every(c=>/^pl_PL-(gosia|darkman|mc_speech)-medium$/.test(c.model)&&c.license==='CC0'));
 assert.equal(credits.clips.filter(c=>c.generator==='AI Voice Generator').length,22);
 assert.equal(Object.keys(index).length+Object.keys(pack).length,268);
});
