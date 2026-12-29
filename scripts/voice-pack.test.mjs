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

const packedFiles=readdirSync(bundle).filter(n=>/^adventure-voice-pack-[a-f0-9]{12}\.json$/.test(n)).sort();
function readPacked(){
 const result=Object.create(null);
 for(const name of packedFiles){const part=JSON.parse(readFileSync(new URL(name,bundle),'utf8'));for(const [line,clip] of Object.entries(part)){assert.ok(!Object.hasOwn(result,line),'Duplicate packed line: '+line);result[line]=clip;}}
 return result;
}
test('new AI voice lines are bundled with content hashes, no extra WebGL data or duplicates',()=>{
 assert.ok(packedFiles.length>=1&&packedFiles.length<=4);
 for(const name of packedFiles){const data=readFileSync(new URL(name,bundle));assert.ok(data.length<4*1024*1024);assert.ok(createHash('sha256').update(data).digest('hex').startsWith(name.match(/pack-([a-f0-9]{12})/)[1]));}
 const pack=readPacked(),index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 assert.deepEqual((credits.packs??[credits.pack]).sort(),packedFiles);assert.equal(credits.generator,'AI Voice Generator');assert.equal(Object.keys(pack).length,credits.clips.length);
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
 const pack=readPacked();f.window.loboSpeakPolish(Object.keys(pack)[0],1,1,false);f.window.loboSpeakPolish('',1,1,false);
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
  const lines=credits.clips.filter(c=>c.speaker===speaker&&(method.includes(c.line)||comedy.includes(c.line)));assert.equal(lines.length,4);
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
 assert.equal(added.filter(c=>c.speaker==='Asia'&&c.voice==='clear').length,13);
 assert.ok(added.some(c=>c.speaker==='estate-halina'&&c.voice==='delicate'&&c.line.includes('fryzjerem')));
 assert.ok(added.some(c=>c.speaker==='estate-watch'&&c.voice==='deep'&&c.line.includes('Na wodę')));
});

// Moving a single existing clip into the pack frees one archive entry for the original prologue without dropping audio.
test('original dialogue is preserved byte for byte while adding a second video',()=>{
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const pack=readPacked();
 assert.ok(!Object.hasOwn(index,'Gramy kolejny numer?'));
 assert.equal(createHash('sha256').update(Buffer.from(pack['Gramy kolejny numer?'],'base64')).digest('hex').slice(0,12),'b75bc8d574a2');
 if(packedFiles.length>=2){assert.ok(!Object.hasOwn(index,'Bombel, masz minutkę?'));assert.equal(createHash('sha256').update(Buffer.from(pack['Bombel, masz minutkę?'],'base64')).digest('hex'),'77b90f83dad5ea89cb7182d7b5169b71533ff22d7fc6c6a9b4f435192b24e9fe');}
 assert.ok(Object.keys(index).length+Object.keys(pack).length>=230);
});

// Film captions must resolve to prerecorded audio, with each recorded clip fitting its visual beat.
test('all new cinematic lines resolve to recorded speech with enough time before the next shot',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const indexedCredits=JSON.parse(readFileSync(new URL('credits.json',bundle),'utf8'));
 const filmCredit=line=>credits.clips.find(x=>x.line===line)||indexedCredits.clips.find(x=>x.line===line);
 const pack=readPacked();
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n+'.cs',import.meta.url),'utf8');
 const shell=runtime('LoboAdventure3D'),films=runtime('LoboAdventureFilmScenes'),home=runtime('LoboAdventureHome');
 const array=(s,n)=>s.match(new RegExp('\\b'+n+'\\s*=\\s*\\{([\\s\\S]*?)\\};'))[1];
 const lines=(s,n)=>[...array(s,n).matchAll(/"([^"\n]+)"/g)].map(m=>m[1]);
 const ticks=(s,n)=>[...array(s,n).matchAll(/\d+(?:\.\d+)?f?/g)].map(m=>Number(m[0].replace('f','')));
 const homeLines=[...home.match(/private string HomeFinaleLine\([^]*?\n        private readonly float/)[0].matchAll(/"([^"\n]+)"/g)].map(m=>m[1]);
 const groups=[['reunion',lines(shell,'Reunion')],['home',homeLines],['garage',lines(films,'GarageFilmLines')],['witness',lines(films,'WitnessReels')],['bombel',lines(films,'BombelFilmLines')],['cinema',lines(films,'CinemaFilmLines')]];
 for(const [scene,dialogue] of groups)for(const line of dialogue){assert.ok(Object.hasOwn(pack,line)||Object.hasOwn(index,line),scene+' missing voice: '+line);const c=filmCredit(line);assert.ok(c&&c.duration>0,'Missing measured duration: '+line);assert.equal(c.generator,'AI Voice Generator','Film voice must be AI Voice Generator: '+line);}
 const check=(dialogue,timing)=>{assert.equal(timing.length,dialogue.length+1);for(let i=0;i<dialogue.length;i++){const c=filmCredit(dialogue[i]);assert.ok(timing[i+1]-timing[i]>=c.duration+.25,'Audio cut off: '+c.line)}};
 check(groups[0][1],ticks(shell,'ReunionFilmTimes'));check(groups[2][1],ticks(films,'GarageFilmTimes'));check(groups[4][1],ticks(films,'BombelFilmTimes'));for(const ending of lines(films,'CinemaEndingLines')){assert.ok(Object.hasOwn(pack,ending));assert.equal(filmCredit(ending)?.generator,'AI Voice Generator');check([...groups[5][1],ending],ticks(films,'CinemaFilmTimes'));}
 const witnessTimes=[...array(films,'WitnessFilmTimes').matchAll(/new\[\]\{([^}]+)\}/g)].map(m=>[...m[1].matchAll(/\d+(?:\.\d+)?f?/g)].map(x=>Number(x[0].replace('f',''))));assert.equal(witnessTimes.length,3);for(let i=0;i<3;i++)check(groups[3][1].slice(3*i,3*i+3),witnessTimes[i]);
 const homeTimes=ticks(home,'HomeFinaleVoiceDurations');const max=(xs)=>Math.max(...xs.map(line=>filmCredit(line).duration));const homeBeats=[[homeLines[0]],[homeLines[1]],homeLines.slice(2,5),[homeLines[5]],homeLines.slice(6)];for(let i=0;i<5;i++)assert.ok(homeTimes[i]+.85>=max(homeBeats[i])+.25,'Home beat can truncate speech');
 const filmKeys=new Set(groups.flatMap(g=>g[1]));
 assert.ok([...filmKeys].every(line=>filmCredit(line)?.generator==='AI Voice Generator'));
 assert.equal(groups[4][1].length,6);
 groups[4][1].forEach((line,i)=>assert.equal(filmCredit(line).voice,i%2===0?'clear':'normal'));
 assert.ok(Object.keys(index).length+Object.keys(pack).length >=301,'Preserve 291 recordings and add five distinct Bombel and five Ranch keys');

});


// Additional previously unvoiced investigation and ambient dialogue, exact runtime keys.
test('key investigation responses and resident exchanges use local recordings',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const pack=readPacked();
 const expected=[{"line":"Na kamerze wyszedłem młodziej o pięć minut. Żona kazała mi ją powiesić w łazience.","source":"LoboAdventureEstate.cs","speaker":"Pan Wiesiek, dozorca"},{"line":"Sąsiad: parter to plus, piąte piętro to minus. W windzie mówię tylko co trzeci wyraz, bo ściany mają Bluetooth. Zrozumie mnie pani za siedem remontów.","source":"LoboEstateScenery.cs","speaker":"Sąsiad z góry"},{"line":"Pomagał wyjąć kwit z odkurzacza. Wziął oryginał. Kopię schowałem, bo znam życie i system reklamacji.","source":"LoboEstateScenery.cs","speaker":"Michał"},{"line":"Cały blok odzyskał godzinę. Piotr wrócił do domu.","source":"LoboAdventureFinale.cs","speaker":"narrator"},{"line":"W środku godziny zabrane lokatorom. Oddamy wszystkim, jeśli naprawisz zegar u Michała. Albo bon na drzemkę tylko dla ciebie.","source":"LoboAdventureSocialLife.cs","speaker":"Zenek / zwroty"},{"line":"Przespałaś zebranie. Jednogłośnie wybrano cię na prezesa.","source":"LoboAdventureSocialLife.cs","speaker":"Zenek / zwroty"},{"line":"Mechanizm działa. W urzędzie zażądaj zwrotu.","source":"LoboAdventureSocialLife.cs","speaker":"Zenek / zwroty"},{"line":"Zenek: kluczyk wypadł mi na północnym skraju parku, na wschód od alei.","source":"LoboAdventureSocialLife.cs","speaker":"Zenek / zwroty"},{"line":"Nagranie pokazuje 19:15. Przywróć faktyczną godzinę przejścia Piotra.","source":"LoboAdventureSocialLife.cs","speaker":"Zegar potrąceń"},{"line":"Urząd naliczył odsetki od spóźnienia. Odejmij błąd kamery.","source":"LoboAdventureSocialLife.cs","speaker":"Zegar potrąceń"},{"line":"Zegar wskazuje szafkę Zenka na zachodzie, przy garażach.","source":"LoboAdventureSocialLife.cs","speaker":"Zegar potrąceń"},{"line":"Zegar działa. Michał daje gwarancję do wczoraj.","source":"LoboAdventureSocialLife.cs","speaker":"Zegar potrąceń"},{"line":"Pani Halino, chleb mam krojony.","source":"LoboAdventureSocialLife.cs","speaker":"Pani Bułeczka"},{"line":"To ja poproszę środkową kromkę. Resztę już wczoraj kupiłam.","source":"LoboAdventureSocialLife.cs","speaker":"Pani Halina"},{"line":"Kto zabrał ostatni koszyk?","source":"LoboAdventureSocialLife.cs","speaker":"Pani Bułeczka"},{"line":"Zarząd. Sprawdza, czy da się go wynająć jako kawalerkę.","source":"LoboAdventureSocialLife.cs","speaker":"Pan Wiesiek, dozorca"},{"line":"Cicho! Słyszysz ten pisk? Moja czapeczka z folii łapie głos Piotra prosto z podziemia! Sprawdź przystanek Linii 000 i parującą studzienkę — tam są dwie anomalie!","source":"LoboAdventureQuests.cs","speaker":"Dziadek Zdzisław"},{"line":"Zdzisław: „Tak właśnie mówiła komisja! I co? Zaginął wam Piotr!”","source":"LoboAdventureQuests.cs","speaker":"Dziadek Zdzisław"},{"line":"Zbadaj rozkład na przystanku Linii 000 oraz parującą studzienkę.","source":"LoboAdventureQuests.cs","speaker":"Dziadek Zdzisław"},{"line":"Zdzisiu, co ci różdżka pokazuje?","source":"LoboAdventureSocialLife.cs","speaker":"Bombel"},{"line":"Pół litra czystej. Albo ci rura w kieszeni pękła.","source":"LoboAdventureSocialLife.cs","speaker":"Dziadek Zdzisław"}];
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');const resources=rules.match(/public static string AdventureNarrationResource\([^]*?\n        };\n/)[0];for(const row of expected)assert.ok(!resources.includes('\"'+row.line+'\"=>'), 'Already has Unity Resources recording: '+row.line);
 const restored=new Map([["Pomagał wyjąć kwit z odkurzacza. Wziął oryginał. Kopię schowałem, bo znam życie i system reklamacji.", "deep"], ["Cały blok odzyskał godzinę. Piotr wrócił do domu.", "deep"], ["W środku godziny zabrane lokatorom. Oddamy wszystkim, jeśli naprawisz zegar u Michała. Albo bon na drzemkę tylko dla ciebie.", "deep"], ["Przespałaś zebranie. Jednogłośnie wybrano cię na prezesa.", "deep"], ["Mechanizm działa. W urzędzie zażądaj zwrotu.", "deep"], ["Pani Halino, chleb mam krojony.", "clear"], ["To ja poproszę środkową kromkę. Resztę już wczoraj kupiłam.", "delicate"], ["Kto zabrał ostatni koszyk?", "clear"], ["Zarząd. Sprawdza, czy da się go wynająć jako kawalerkę.", "deep"], ["Cicho! Słyszysz ten pisk? Moja czapeczka z folii łapie głos Piotra prosto z podziemia! Sprawdź przystanek Linii 000 i parującą studzienkę — tam są dwie anomalie!", "deep"], ["Zdzisław: „Tak właśnie mówiła komisja! I co? Zaginął wam Piotr!”", "deep"], ["Zbadaj rozkład na przystanku Linii 000 oraz parującą studzienkę.", "deep"], ["Zdzisiu, co ci różdżka pokazuje?", "normal"]]);
 for(const row of expected){const src=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+row.source,import.meta.url),'utf8');assert.ok(src.includes(row.line),'Stale runtime key: '+row.line);assert.ok(Object.hasOwn(pack,row.line),'Unrecorded: '+row.line);const c=credits.clips.find(x=>x.line===row.line);assert.equal(c?.generator,restored.has(row.line)?'AI Voice Generator':'Piper TTS');if(restored.has(row.line))assert.equal(c?.voice,restored.get(row.line));assert.equal(c?.speaker,row.speaker);assert.ok(c?.duration>0);}
 assert.equal(expected.length,21);
});

test('recorded-only NPC dialogue never substitutes a device voice',async()=>{
 const f=fixture();f.window.loboSpeakPolish('Witaj Asiu',1,1,false,true);assert.equal(f.played.length,1);
 f.played[0].onerror();assert.equal(f.spoken.length,0);
 f.window.loboSpeakPolish('Brakujący głos Marka',1,1,true,true);assert.equal(f.spoken.length,0);
 const delayed=fixture({loboAdventurePackedFile:packedFiles[0],fetch:async()=>({ok:true,json:async()=>({})})});
 delayed.window.loboSpeakPolish('Brak w paczce',1,1,true,true);
 await new Promise(resolve=>setImmediate(resolve));assert.equal(delayed.spoken.length,0);
});


test('cellar opening and complete first answer are AI Voice Generator recordings, no wrong-speaker fallback',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const scenery=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboEstateScenery.cs',import.meta.url),'utf8');
 const marek=credits.clips.filter(c=>c.speaker==='Pan Marek (tata Asi)');assert.equal(marek.length,7);
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
 const tide=rules.match(/const string TideClue="([^"]+)"/)[1];
 assert.ok(marek.every(c=>c.generator==='AI Voice Generator'&&c.voice==='deep'&&(
    scenery.includes(c.line)||
    (c.line==='Marek: Numery są nad zaworami. '+tide&&scenery.includes('"Numery są nad zaworami. "+LoboAdventureRules.TideClue'))||
    (c.line==='Marek: Ta figurka mówi twoim głosem, Asiu. Przeczytaj, co dziadek wydrapał pod kamieniem.'&&scenery.includes(c.line.slice(7)))
 )));
 const mixed=credits.clips.filter(c=>c.speaker==='Asia + Pan Marek (tata Asi)'||c.speaker==='Głos z rur + Pan Marek (tata Asi)');
 assert.equal(mixed.length,2);for(const c of mixed){assert.equal(c.generator,'AI Voice Generator');assert.equal(c.voice,'clear+deep');assert.ok(scenery.includes(c.line));assert.equal(c.segments.length,2);assert.deepEqual(c.segments.map(x=>x.voice),['clear','deep']);assert.ok(c.segments.every(x=>x.text&&x.source.startsWith('https://www.aidocmaker.com/g0/audio?name=')));}

 assert.equal([...scenery.matchAll(/recordedOnly:true/g)].length,3);
});

test('two pinned dialogue packs remain independently available when one request fails',async()=>{
 const names=['adventure-voice-pack-111111111111.json','adventure-voice-pack-222222222222.json'];
 const real=JSON.parse(readFileSync(new URL(packedFiles[0],bundle),'utf8'));
 const keys=Object.keys(real).slice(0,2);const seen=[];
 const f=fixture({loboAdventurePackedFiles:names,fetch:async url=>{
   seen.push(url);const n=names.findIndex(x=>url.includes(x));return {ok:true,json:async()=>({[keys[n]]:real[keys[n]]})};
 }});
 await new Promise(r=>setImmediate(r));
 f.window.loboSpeakPolish(keys[0],1,1,false,true);
 f.window.loboSpeakPolish(keys[1],1,1,false,true);
 assert.equal(f.played.length,2);
 assert.deepEqual(seen,names.map(n=>'Build/'+n+'?v='+'a'.repeat(40)));
 const partial=fixture({loboAdventurePackedFiles:names,fetch:async url=>url.includes(names[0])?{ok:true,json:async()=>({[keys[0]]:real[keys[0]]})}:{ok:false}});
 await new Promise(r=>setImmediate(r));partial.window.loboSpeakPolish(keys[0],1,1,false,true);
 assert.equal(partial.played.length,1);assert.equal(partial.spoken.length,0);
});

// The new Ranch scene must not use a device voice or guessed timing.
test('Rafał cinematic has five exact AI recordings and timing fits every line',()=>{
 const src=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRanch.cs',import.meta.url),'utf8');
 const lines=Array.from(src.match(/RanchLines\s*=\s*\{([\s\S]*?)\};/)[1].matchAll(/"([^"\n]+)"/g),m=>m[1]);
 const times=Array.from(src.match(/RanchFilmTimes\s*=\s*\{([\s\S]*?)\};/)[1].matchAll(/([\d.]+)f/g),m=>Number(m[1]));
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const pack=readPacked();
 assert.equal(lines.length,5);assert.equal(times.length,6);
 for(let i=0;i<lines.length;i++){const c=credits.clips.find(x=>x.line===lines[i]);assert.ok(c&&pack[lines[i]]);assert.equal(c.generator,'AI Voice Generator');assert.equal(c.voice,i%2===0?'deep':'clear');assert.ok(times[i+1]-times[i]>=c.duration+.25);}
 assert.match(src,/NightVoice\(RanchLines\[beat\],true\)/);
});

// New local conversations keep exact runtime keys and the actor's established voice.
test('complete Halina/Wiesiek and Michal/Zenek pairs have AI recordings',()=>{
 const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const standalone=JSON.parse(readFileSync(new URL('credits.json',bundle),'utf8'));
 const pack=readPacked();
 const pairs=[
  ['Pani Halina','delicate','Panie Wiesiu, mam nagranie sprawcy. Wynosi gruz do papieru.'],
  ['Pan Wiesiek, dozorca','deep','To ja, pani Halino. W kartonach był regulamin segregacji.'],
  ['Michał','deep','Zenek, silnik do odkurzacza przyszedł?'],
  ['Kurier Zenek','deep','Tak. Jak tylko go rozpakowałem, wciągnął potwierdzenie odbioru.']
 ];
 for(const [speaker,voice,line] of pairs){const c=credits.clips.find(c=>c.line===line);assert.ok(social.includes(line)&&Object.hasOwn(pack,line));assert.equal(c?.speaker,speaker);assert.equal(c?.voice,voice);assert.equal(c?.generator,'AI Voice Generator');assert.ok(c.duration>0)}
 assert.deepEqual(new Set(standalone.clips.map(c=>c.line)),new Set(Object.keys(index)));
 assert.ok(Object.keys(index).length+Object.keys(pack).length>=308);
});

test('church promenade greetings and both quest-state reply variants have distinct AI recordings',()=>{
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureIkar.cs',import.meta.url),'utf8');
 const block=source.match(/private bool TryPromenade\(string id\)\{[\s\S]*?private void UpdateIkarResidents/)[0];
 const irena=source.match(/if\(_adventureProgress\.tramBellStage==2\)\{[\s\S]*?if\(_adventureProgress\.parishEvidence!=0\)/)[0];
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const pack=readPacked();
 const speakers=[['Krzysiek','normal'],['Jola','fancy'],['Marian','deep'],['Radek','crisp']];
 const groups=[...block.matchAll(/i switch\{([\s\S]*?)\}/g)].map(m=>[...m[1].matchAll(/(?:[0-2]|_)=>"([^"\n]+)"/g)].map(x=>x[1]));
 assert.equal(groups.length,5,'one greeting plus four reply groups');
 const lines=[];
 for(const group of groups){
   assert.equal(group.length,4);
   for(let i=0;i<4;i++){
     const [speaker,voice]=speakers[i],line=group[i];
     const records=credits.filter(c=>c.line===line);
     assert.equal(records.length,1,speaker+' must have a unique recording for '+line);
     const c=records[0];assert.equal(c.speaker,speaker);assert.equal(c.voice,voice);
     assert.equal(c.generator,'AI Voice Generator');assert.ok(c.duration>1&&c.duration<15);
     assert.ok(Object.hasOwn(pack,line));lines.push(line);
   }
 }
 assert.equal(new Set(lines).size,20);
 assert.match(block,/p\.covenVerdict==1\?i switch\{/);
 assert.match(block,/p\.parishDecision!=0\?i switch\{/);
 assert.match(block,/recordedOnly:true/);
 assert.match(irena,/recordedOnly:true/);
 assert.match(irena,/LoboAdventureRules\.AdvanceBell\(_adventureProgress,3\)/);
 const irenaLines=credits.filter(c=>c.speaker==='Irena'&&irena.includes('"'+c.line+'"'));
 assert.equal(irenaLines.length,4,'greeting, bell explanation and both clock-key branches');
 for(const c of irenaLines){assert.equal(c.voice,'delicate');assert.equal(c.generator,'AI Voice Generator');assert.ok(c.duration>1&&c.duration<15);assert.ok(Object.hasOwn(pack,c.line));}
 assert.match(irena,/_adventureProgress\.foundWinder\?/);
});

test('all sixteen authored walking quips can use recorded speech without system voices',()=>{
 const src=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 const lines=[...src.match(/JoannaQuips=\{([\s\S]*?)\};/)[1].matchAll(/"([^"\n]+)"/g)].map(x=>x[1]);
 assert.equal(lines.length,16);
 const pack=readPacked(),index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 for(const line of lines)assert.ok(Object.hasOwn(pack,line)||Object.hasOwn(index,line),'Missing walk quip: '+line);
 for(const line of lines.slice(0,3)){
  const c=credits.find(c=>c.line===line);
  assert.equal(c?.speaker,'Asia');assert.equal(c?.voice,'clear');assert.equal(c?.generator,'AI Voice Generator');
  assert.ok(c.duration>1&&c.duration<15);
 }
 assert.match(src,/TryShowAmbientLine\(listener,line,4\.6f,true\)/);
 assert.match(src,/NightVoice\(line,true\)/);
});

test('contextual Joanna commentary covers each area and both post-finale alternatives',()=>{
 const src=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 const block=src.match(/if\(p.metPiotr\)\{\s*\/\/ Never talk[\s\S]*?if\(line.Length==0\)/)[0];
 const lines=[...new Set([...block.matchAll(/"([^"\n]+)"/g)].map(x=>x[1]).filter(x=>x.length>25))];
 assert.equal(lines.length,7);
 const pack=readPacked(),index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 for(const line of lines){
  assert.ok(Object.hasOwn(pack,line)||Object.hasOwn(index,line),line);
  if(!line.startsWith('Piotr odnaleziony')){
   const c=credits.find(c=>c.line===line);
   assert.equal(c?.speaker,'Asia');assert.equal(c?.voice,'clear');assert.equal(c?.generator,'AI Voice Generator');
  }
 }
 assert.match(block,/if\(dog&&!p\.dogStay&&!p\.dogCarrying/);
});

test('both reachable Mirek/Radek and Leon/Marek exchanges have complete distinct AI voice pairs',()=>{
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const pairs=[
  ['estate-park-mirek','estate-park-michal',['Mirek','deep','Radek, kto dzwonił na mszę?'],['Radek','crisp','Automat. Jak człowiek dzwoni, ksiądz odbiera.']],
  ['estate-park-leon','estate-park-marek',['Leon','deep','Jak nazwiemy naszą trasę koncertową?'],['Marek','normal','Od śmietnika do śmietnika. Będzie można oddać bilet z butelkami.']]
 ];
 for(const [a,b,lead,reply] of pairs){
  assert.ok(source.includes(JSON.stringify([a,b,lead[2],reply[2]]).replace('[','{').replace(']','}')));
  assert.notEqual(lead[1],reply[1]);
  for(const [speaker,voice,line] of [lead,reply]){
   const c=credits.find(c=>c.line===line);
   assert.ok(Object.hasOwn(pack,line));assert.equal(c?.speaker,speaker);assert.equal(c?.voice,voice);assert.equal(c?.generator,'AI Voice Generator');assert.ok(c.duration>1&&c.duration<15);
  }
 }
});

test('Cthulhu door has three exact recorded-only cues and Marek direct replies speak, not only toast',()=>{
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboEstateScenery.cs',import.meta.url),'utf8');
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const tenant=source.match(/if\(id=="estate-tenant15"\)\{([\s\S]*?)if\(id=="estate-stone15"\)/)[1];
 const lines=[
  ['Cthulhu','crisp','Tu Cthulhu. Ktoś z góry od tysiąca lat przesuwa krzesło. Czy mogę złożyć skargę?'],
  ['Cthulhu','crisp','Cthulhu: Na dnie oceanu noc trwa od początku świata.'],
  ['Cthulhu','crisp','Cthulhu: Ostatni raz wyszedłem na ląd w kredzie. Jeszcze ten sam zarząd?'],
  ['Pan Marek (tata Asi)','deep','Marek: Od wczoraj sucho. Tylko co rano ten kamień jest o piętro wyżej.'],
  ['Pan Marek (tata Asi)','deep','Marek: Dzwonił Cthulhu. Pytał, czy od macki też liczą za śmieci.']
 ];
 for(const [speaker,voice,line] of lines){
  assert.ok(source.includes('"'+line+'"'));
  const c=credits.find(c=>c.line===line);
  assert.ok(Object.hasOwn(pack,line));assert.equal(c?.speaker,speaker);assert.equal(c?.voice,voice);assert.equal(c?.generator,'AI Voice Generator');assert.ok(c.duration>1&&c.duration<15);
 }
 assert.match(tenant,/recordedOnly:true/);
 const hook=source.match(/private void SpeakMarekTideReply\(string line\)\{([\s\S]*?)\n        \}/)[1];
 assert.match(hook,/CancelAmbientConversation\(\);[\s\S]*?SetAdventureStatus\(line\);[\s\S]*?NightVoice\(line,true\);/);
 const marek=source.match(/private void AskMarekAboutTide\(\)\{([\s\S]*?)\/\/ Soft tentacle/)[1];
 assert.match(marek,/SpeakMarekTideReply\(p.tideEnding==1\?/);
 assert.match(marek,/SpeakMarekTideReply\("Marek: "\+\(p.tideInscription\?/);
 assert.match(marek,/LoboAdventureRules.FinishTide\(p,choice\+1\)/);
 const hints=[
  'Marek: Numery są nad zaworami. Najpierw ostatnia komórka. Potem ta najbliżej schodów. Na końcu ta pomiędzy nimi.',
  'Marek: Ta figurka mówi twoim głosem, Asiu. Przeczytaj, co dziadek wydrapał pod kamieniem.'
 ];
 for(const line of hints){
  const c=credits.find(c=>c.line===line);
  assert.ok(Object.hasOwn(pack,line));assert.equal(c?.speaker,'Pan Marek (tata Asi)');assert.equal(c?.voice,'deep');assert.equal(c?.generator,'AI Voice Generator');assert.ok(c?.duration>1&&c.duration<15);
 }
 // If a recording becomes unavailable, never fall through to a system voice.
 const f=fixture();f.window.loboSpeakPolish('Marek: Ta figurka mówi twoim głosem, Asiu. Przeczytaj, co dziadek wydrapał pod kamieniem.',1,1,false,true);assert.equal(f.spoken.length,0);
});

test('a fast voice pack plays while the other pack is still loading',async()=>{
 const names=['adventure-voice-pack-111111111111.json','adventure-voice-pack-222222222222.json'];
 const real=readPacked(),keys=Object.keys(real).slice(0,3);
 let finishSlow;
 const f=fixture({loboAdventurePackedFiles:names,fetch:url=>url.includes(names[0])?
  new Promise(r=>finishSlow=r):Promise.resolve({ok:true,json:async()=>({[keys[1]]:real[keys[1]],[keys[2]]:real[keys[2]]})})});
 f.window.loboSpeakPolish(keys[1],1,1,false,true);
 await new Promise(r=>setImmediate(r));
 assert.equal(f.window.loboHasAdventureRecording(keys[1]),true);
 assert.equal(f.played.length,1);assert.equal(f.window.loboPolishVoiceStatus(false),4);
 f.played[0].onended();assert.equal(f.window.loboPolishVoiceStatus(false),6);
 f.window.loboSpeakPolish(keys[0],1,1,false,true);
 f.window.loboSpeakPolish('',1,1,false);
 finishSlow({ok:true,json:async()=>({[keys[0]]:real[keys[0]]})});
 await new Promise(r=>setImmediate(r));
 assert.equal(f.played.length,1,'cancelled speech must not play late');
 f.window.loboSpeakPolish(keys[0],1,1,false,true);
 assert.equal(f.played.length,2);assert.equal(f.spoken.length,0);
});


test('Rafał, Ada and Mirek have exact AI recordings for the new dialogue branches',()=>{
 const ranch=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRanch.cs',import.meta.url),'utf8');
 const ikar=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureIkar.cs',import.meta.url),'utf8');
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const expected=[
  [
    "Rafał",
    "deep",
    "Piotr to mój kumpel. Wpadł po jajka, wyszedł jako świadek zamachu na pieczęć rancza."
  ],
  [
    "Rafał",
    "deep",
    "No właśnie. Też mi to powiedział. Znamy się od podstawówki, a zawsze wyłapie jakąś lukę w biznesplanie."
  ],
  [
    "Rafał",
    "deep",
    "Z czasów gildii. Wtedy broniłem twierdzy. Teraz bronię marchwi przed własnym elektoratem."
  ],
  [
    "Rafał",
    "deep",
    "Sznurek przeszedł pod płotem. Kto zabrał pieczęć? I kto ma teraz prowadzić ranczo?"
  ],
  [
    "Rafał",
    "deep",
    "A kopyta w co włożył? W kapcie? Spójrz na błoto przy koniach."
  ],
  [
    "Rafał",
    "deep",
    "Odzyskałem urząd! Piotr zostawił kopię kwitu u Michała. Niech żyje wolna zagroda!"
  ],
  [
    "Rafał",
    "deep",
    "Kapibara wygrała stosunkiem ośmiu głosów do jednej plwociny. Piotr zostawił kopię kwitu u Michała."
  ],
  [
    "Ada",
    "clear",
    "Widziałam dziś pana Jurka na pętli. Wreszcie ktoś we Wrocławiu trzyma się rozkładu."
  ],
  [
    "Ada",
    "clear",
    "Na tej alejce zadzwonił tramwaj. Odruchowo skasowałam bilet. Asiu, tu od wojny nie ma torów."
  ],
  [
    "Ada",
    "clear",
    "Idź główną aleją na Bulwar. Za przerwą w murze zobaczysz podwórko Piotra."
  ],
  [
    "Ada",
    "clear",
    "Tak. Zwrócą mi cztery pięćdziesiąt, jak podam numer boczny drzewa."
  ],
  [
    "Ada",
    "clear",
    "Mirek już mi puścił nagranie. Dwa razy dzyń, raz hau. Irena zna ten kurs."
  ],
  [
    "Ada",
    "clear",
    "Mirek nagrywa spacery, bo mu żona nie wierzy. Ten w turkusowych słuchawkach. Zapytaj go o ostatni kurs."
  ],
  [
    "Mirek",
    "deep",
    "Żona dała mi krokomierz. Przypiąłem go psu. Wczoraj lekarz pogratulował mi kondycji i spytał, czemu o trzeciej w nocy gonię listonosza."
  ],
  [
    "Mirek",
    "deep",
    "Najpierw zapytaj Adę, co tu wczoraj jeździło. Potem ci puszczę. Nie chcę sugerować zeznań."
  ],
  [
    "Mirek",
    "deep",
    "Słyszysz? Dwa dzwonki. Szczeknięcie było na żywo. Irena wie, kto tu jeździ po zmroku."
  ]
];
 for(const [speaker,voice,line] of expected){
  assert.ok((speaker==='Rafał'?ranch:ikar).includes(JSON.stringify(line)),line);
  assert.ok(Object.hasOwn(pack,line),line);
  const c=credits.find(c=>c.line===line);
  assert.equal(c?.speaker,speaker);assert.equal(c?.voice,voice);assert.equal(c?.generator,'AI Voice Generator');
  assert.ok(c.duration>1&&c.duration<15);
 }
});

test('all 15 remaining Mirek, Grażyna and Damian lines are actual distinct AI Voice Generator recordings',()=>{
 const lines=[["Mirek","Dwa dzwonki, potem szczeknięcie. Irena z parku zna ten sygnał. Mówi, że to ostatni kurs.","deep"],["Mirek","Już masz kluczyk. Teraz ona szuka mojej kanapki.","deep"],["Mirek","Zenek zgubił coś w trawie przy wschodniej alejce. Od strony garaży, tam gdzie zawraca.","deep"],["Grażyna","Piotr walczył tu o ostatni słoik ogórków, jakby to była niepodległość! Widziałam, gdzie zostawił karteczkę… ale najpierw pomóż mi znaleźć moją złotówkę do wózka. Bez niej nie wejdę w alejkę!","fancy"],["Grażyna","Grażyna: „Bez wózka? A jak ja będę wyglądać jak ekspertka od zakupów?!","fancy"],["Grażyna","Grażyna: „Złotówka musi leżeć koło wózków. Otwórz torbę i puść Kluskę na trop!”","fancy"],["Grażyna","Jest moja złota jedynka! Dobrze, szybki test dla detektywki: jaki jest najlepszy dzień na promocję na karpia?","fancy"],["Grażyna","Grażyna: „Pudło! Spróbuj z bardziej realistycznym podejściem!”","fancy"],["Grażyna","Grażyna: „Jak znajdziesz promocję na czas, daj znać pierwsza!”","fancy"],["Damian","Cześć! 24 złote za kubeczek. Piotr wziął „espresso z nadzieją na punktualność” i zostawił kartę z 9/10 pieczątkami. Brakująca spadła przy kiosku w parku!","crisp"],["Damian","Damian: „To nie jest kawa, to doświadczenie egzystencjalne w kartoniku.”","crisp"],["Damian","Damian: „Pieczątka leży obok kiosku w parku. Bez niej nie ma dziesiątego stempla!”","crisp"],["Damian","Masz pieczątkę! Ostatnie pytanie z karty lojalnościowej: co jest najważniejsze w nocnym śledztwie?","crisp"],["Damian","Damian: „Eee, nie, to tylko na zebraniu zarządu.”","crisp"],["Damian","Damian: „Piotr dostał podwójne espresso i dużo otuchy. Bez mleka krowiego, wiadomo.”","crisp"]];
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 for(const [speaker,line,voice] of lines){
  assert.ok(Object.hasOwn(pack,line),'Missing recording: '+line);
  const c=credits.find(c=>c.line===line);
  assert.equal(c?.speaker,speaker);assert.equal(c?.voice,voice);assert.equal(c?.generator,'AI Voice Generator');
  assert.match(c.source,/^https:\/\/www\.aidocmaker\.com\/g0\/audio\?name=[a-f0-9]{32}$/);
 }
 assert.equal(new Set(lines.map(([,line])=>credits.find(c=>c.line===line).sha256)).size,lines.length);
});

test('park residents have distinct exact AI recordings in the gameplay lines',()=>{
 const comedy=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureComedy.cs',import.meta.url),'utf8');
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const expected=[
  [
    "Roman „Wizjer”",
    "crisp",
    "Asia, ścisz psa. Rozpracowuję człowieka, który co rano wychodzi w dwóch różnych skarpetach."
  ],
  [
    "Roman „Wizjer”",
    "crisp",
    "Trzydzieści lat w dochodzeniówce. Teraz siedzę w oknie i wreszcie mam wgląd w całość."
  ],
  [
    "Roman „Wizjer”",
    "crisp",
    "Roman: Matka. Mieszka naprzeciwko. Wczoraj zażądała, żebym się cieplej ubrał. Morsem. Roletą."
  ],
  [
    "Roman „Wizjer”",
    "crisp",
    "Roman: Dwa krótkie, długa, dwa krótkie. Znowu nie założyłem czapki."
  ],
  [
    "Roman „Wizjer”",
    "crisp",
    "Roman: Odwracam ją, jak przychodzi rachunek za ogrzewanie. Wtedy da się na niego patrzeć."
  ],
  [
    "Roman „Wizjer”",
    "crisp",
    "Roman: Teścia z jamnikiem. Od kwadransa udają, że to drugi chce jeszcze pospacerować."
  ],
  [
    "Roman „Wizjer”",
    "crisp",
    "Roman: Zachodnia ławka przed wyjściem na cmentarz. Trzy złote paski, jak na dresie jego świadka ze ślubu."
  ],
  [
    "Lutek „Lewarek”",
    "deep",
    "Moja! Jak ci się odwdzięczyć? Mam wolne ręce, a każda po kursie BHP."
  ],
  [
    "Lutek „Lewarek”",
    "deep",
    "Wniosłem wersalkę na ósme. Wracam, a po kreatynie ani śladu. Po człowieku, co miał trzymać drzwi, też."
  ],
  [
    "Lutek „Lewarek”",
    "deep",
    "Wiesz, co jest cięższe od wersalki? Druga połowa wersalki. Sąsiad sobie przypomniał, że to narożnik."
  ],
  [
    "Lutek „Lewarek”",
    "deep",
    "Lutek: Na klatę dwie stówy. Na klatkę trzy, bo schody kręcone."
  ],
  [
    "Lutek „Lewarek”",
    "deep",
    "Lutek: Znoszenie. Najpierw zakupów, potem uwag pani Ireny."
  ],
  [
    "Lutek „Lewarek”",
    "deep",
    "Lutek: Podnoszenie na duchu. Dzisiaj dwie serie po dziesięciu lokatorów."
  ]
];
 for(const [speaker,voice,line] of expected){
  assert.ok(comedy.includes(JSON.stringify(line)),line);
  assert.ok(Object.hasOwn(pack,line),'Missing recorded line: '+line);
  const c=credits.find(c=>c.line===line);
  assert.equal(c?.speaker,speaker);assert.equal(c?.voice,voice);assert.equal(c?.generator,'AI Voice Generator');assert.ok(c?.duration>1&&c.duration<15);
 }
 assert.equal(credits.filter(c=>c.speaker==='Roman „Wizjer”').length,7);
 assert.equal(credits.filter(c=>c.speaker==='Lutek „Lewarek”').length,6);
});

test('three independent voice packs remain accessible while both older packs are pending, without system fallback',async()=>{
 const names=['adventure-voice-pack-111111111111.json','adventure-voice-pack-222222222222.json','adventure-voice-pack-333333333333.json'];
 const real=readPacked(),keys=Object.keys(real).slice(0,3),resolvers=[];
 const f=fixture({loboAdventurePackedFiles:names,fetch:url=>url.includes(names[2])?Promise.resolve({ok:true,json:async()=>({[keys[2]]:real[keys[2]]})}):new Promise(r=>resolvers.push(r))});
 f.window.loboSpeakPolish(keys[2],1,1,false,true);
 await new Promise(r=>setImmediate(r));
 assert.equal(resolvers.length,2);assert.equal(f.played.length,1);assert.equal(f.spoken.length,0);
 f.played[0].onended();assert.equal(f.window.loboPolishVoiceStatus(false),6);
 f.window.loboSpeakPolish(keys[0],1,1,false,true);f.window.loboSpeakPolish('',1,1,false);
 resolvers.forEach((resolve,i)=>resolve({ok:true,json:async()=>({[keys[i]]:real[keys[i]]})}));
 await new Promise(r=>setImmediate(r));assert.equal(f.played.length,1);
 for(const key of keys.slice(0,2))f.window.loboSpeakPolish(key,1,1,false,true);
 assert.equal(f.played.length,3);assert.equal(f.spoken.length,0);
});

test('Zdzisław three radio mystery replies have original Deep AI recordings and exact keys',()=>{
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const lines=[
  'Zdzisław: „Sprawdź przystanek i parującą studzienkę — brakuje jeszcze danych do mapy!”',
  'Zdzisław wręcza mapę żył wodnych: „O 19:16 ze studzienki szedł sygnał 98,4 MHz. To Martwa Antena przyciągnęła Piotra!”',
  'Zdzisław: „Pamiętaj: 98,4 MHz! I nie zdejmuj folii na przeciągu!”'
 ];
 for(const line of lines){
  assert.ok(Object.hasOwn(pack,line),'Missing recorded line: '+line);
  const c=credits.find(c=>c.line===line);
  assert.equal(c?.speaker,'Dziadek Zdzisław');assert.equal(c?.voice,'deep');assert.equal(c?.generator,'AI Voice Generator');
  assert.match(c.source,/^https:\/\/www\.aidocmaker\.com\/g0\/audio\?name=[a-f0-9]{32}$/);
  assert.ok(c.duration>2&&c.duration<15);
 }
 assert.equal(new Set(lines.map(line=>credits.find(c=>c.line===line).sha256)).size,lines.length);
});

test('all ten original Goblin lines are preloaded byte-identically instead of individual network requests',()=>{
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 const original={"Mam dyżur do zmierzchu. Po godzinach zbieram kapsle, drobne i niezatwierdzone wnioski.": "8cc6ca53a9e5dcb0762d449bf10bba11dd20106b9045d344f4e58b024eff7f0d", "Nie jestem dzieckiem, tylko konsultantem do spraw dziecięcych. Mam siedem lat... w dokumentach. Proszę nie patrzeć na uszy.": "e584cc4cd9368bf441be340235c8ee9f7d240eb781455f66a8263bf61d0f0393", "Dobra, dobra. Ślady były moje. Nie jestem dzieckiem — jestem goblinem. Pilnuję piaskownicy, bo w regulaminie jest punkt o istotach podziemnych. Nikt go nie czytał.": "0cbe19b046bc801356942780a553c69181d5111754a2409fa23b94a8ded1c57e", "Goblin: pod ławką przy stawie mieszka krasnal. Nie lubi, gdy mówi się na niego dekoracja.": "75579f3c74079d3fcb77f10050f87597ad50942dd3d0d66bd29775898a3b424b", "Goblin: można, ale trzeba wypełnić formularz odpoczynku.": "ec176a396f1d2541ea8dcbf8c20444290e2d6c8f7ad4e31ba14d1b68aab3db9b", "Mały: odbiór był w 1998 roku. Protokół podpisała osoba, której nie ma w rejestrze.": "2e29bab3dfa92ef1ab8f06bd6247192418195be52b4561fb9d3ae5598c7815c5", "Mały: rodzice są w pracy. Oboje od 300 lat.": "9fb20a49551a1805fc26ad0db6fe9350e5b6c376861cdbb2c39c08fed1f1cd0f", "Mały: to czapka. Czapka ma uszy. Proszę nie dotykać.": "913d939a5824b3a103c891ecdcec4a3519e70e56c554ec9612476a45a30a46c1", "Goblin: odpowiedź niezgodna z rzeczywistością. Proszę wrócić po przeczytaniu śladów.": "65729305484f767d3110d1f4d37354091c19eb63c35993c40e81d83a2f1e26a2", "Goblin przyznaje się do prawdziwej postaci. W nagrodę pokazuje skrót przez plac zabaw.": "70ccf7e6ce3640c4382e063dbd4a5fbc76089631b0123aaa4eaf5542b3715d5c"};
 for(const [line,sha] of Object.entries(original)){
  assert.ok(Object.hasOwn(pack,line),'Missing Goblin: '+line);
  assert.ok(!Object.hasOwn(index,line),'No independent audio fetch: '+line);
  const c=credits.find(c=>c.line===line);
  assert.equal(c?.voice,'normal');assert.equal(c?.generator,'AI Voice Generator');
  assert.equal(createHash('sha256').update(Buffer.from(pack[line],'base64')).digest('hex'),sha);
  assert.equal(c.sha256,sha);
 }
 assert.equal(Object.keys(original).length,10);
});

test('Skarb państwa plays five complete recorded beats, including the final reaction',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureDeposit.cs',import.meta.url),'utf8');
 const lines=[...source.match(/DepositLines=\{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
 const times=source.match(/DepositTimes=\{([^}]+)\}/)[1].split(',').map(s=>parseFloat(s));
 const pack=readPacked();
 assert.equal(lines.length,5);assert.equal(times.length,lines.length+1);
 for(const [i,line] of lines.entries()){
   const clip=credits.clips.find(c=>c.line===line);
   assert.ok(pack[line]&&clip?.duration>0,line);
   assert.ok(times[i+1]-times[i]>=clip.duration+.25,line);
 }
});

test('Lista płac fits both presidents and four shared shots',()=>{
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRanchOffice.cs',import.meta.url),'utf8');
 const lines=[...source.match(/PayrollLines=\{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
 const times=source.match(/PayrollTimes=\{([^}]+)\}/)[1].split(',').map(s=>parseFloat(s));
 const pack=readPacked();
 assert.equal(lines.length,6);assert.equal(times.length,6);
 for(const [i,line] of lines.entries()){
   const clip=credits.clips.find(c=>c.line===line);
   const beat=Math.max(0,i-1);
   assert.ok(pack[line]&&clip?.duration>0,line);
   assert.equal(clip.speaker,beat%2===0?'Rafał':'Joanna');
   assert.ok(times[beat+1]-times[beat]>=clip.duration+.25,line);
 }
});

test('Ranch field observations, gossip and both verdict reactions use exact recorded voices',()=>{
 const ranch=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRanch.cs',import.meta.url),'utf8');
 const office=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRanchOffice.cs',import.meta.url),'utf8');
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
 const getLines=(s,name)=>[...s.match(new RegExp(name+'\\s*=\\s*\\{([^}]+)\\}'))[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
 const observations=getLines(rules,'RanchFindings'),gossip=getLines(office,'RanchGossip');
 const reactions=['Rafał: Znów tu rządzę. Króliki odwołały się do Strasburga.','Rafał: Pani prezes zjadła protokół. Pierwsze zebranie bez poprawek.'];
 assert.equal(observations.length,4);assert.equal(gossip.length,4);
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const expected=[...observations,...gossip,...reactions];
 for(const [i,line] of expected.entries()){
  const clip=credits.find(c=>c.line===line);
  assert.ok(pack[line]&&clip?.duration>0,line);
  assert.equal(clip.generator,'AI Voice Generator');
  assert.equal(clip.voice,i<8?'clear':'deep');
  assert.equal(clip.speaker,i<8?'Joanna':'Rafał');
 }
 assert.match(ranch,/RanchSpokenStatus\(p\.ranchVerdict!=0\?RanchGossip\[pen\]:LoboAdventureRules\.RanchFindings\[pen\]\)/);
 assert.match(ranch,/RanchSpokenStatus\(LoboAdventureRules\.RanchFindings\[pen\]\)/);
 assert.match(ranch,/RanchSpokenStatus\(p\.ranchVerdict==1\?"Rafał: Znów/);
 assert.match(ranch,/NightVoice\(line,true\)/);
});

test('Krypta 13 uses seven complete clips, including the closing punchline',()=>{
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureShelter.cs',import.meta.url),'utf8');
 const lines=[...source.match(/ShelterLines=\{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
 const times=source.match(/ShelterTimes=\{([^}]+)\}/)[1].split(',').map(s=>parseFloat(s));
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 assert.equal(lines.length,7);assert.equal(times.length,8);
 for(const [i,line] of lines.entries()){
   const clip=credits.clips.find(c=>c.line===line);
   assert.ok(pack[line]&&clip?.duration>0,line);
   assert.ok(times[i+1]-times[i]>=clip.duration+.25,line);
 }
});

test('Expanded Krypta 13 has all fourteen distinct AI recordings and room for every cinematic beat',()=>{
 const source=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureKrypta.cs',import.meta.url),'utf8');
 const lines=(group)=>[...source.match(new RegExp(group+'=\\{([^}]+)\\}'))[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
 const groups=['KryptaIntroLines','KryptaExchangeLines','KryptaWitnessLines','KryptaChoices','KryptaEndLines'];
 const all=[...groups.flatMap(lines),source.match(/KryptaCouncilLine="([^"]+)"/)[1]];
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8'));
 assert.equal(new Set(all).size,14);
 for(const line of all){const c=credits.clips.find(x=>x.line===line);assert.ok(pack[line]&&c?.duration>0,line);assert.equal(c.generator,'AI Voice Generator');}
 for(const name of ['Intro','Exchange']){
  const beats=lines('Krypta'+name+'Lines'),times=source.match(new RegExp('Krypta'+name+'Times=\\{([^}]+)\\}'))[1].split(',').map(parseFloat);
  assert.equal(times.length,beats.length+1);
  beats.forEach((line,i)=>assert.ok(times[i+1]-times[i]>=credits.clips.find(c=>c.line===line).duration+.25,line));
 }
});

test('Jarek has consistent generic male AI recordings for every reachable human dialogue branch',()=>{
 const pack=readPacked(),credits=JSON.parse(readFileSync(new URL('packed-credits.json',bundle),'utf8')).clips;
 const jarek=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureJarek.cs',import.meta.url),'utf8');
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
 const lines=[
  'Siemano, Soprano! Ktoś ukradł ciszę na Ikarze. Najpierw zniknęła, potem przyszło rozliczenie za trzy megawaty spokoju.',
  'Raz kupiłem tak stare bułki, że włożone do tostera odtworzyły hejnał z osiemdziesiątego siódmego. Na fakturze wpisano instrument dęty.',
  'Mam trzy czujniki. A przy rurach, B przy wejściu do parku, C przy zachodniej alejce. Kluska znajdzie wskaźnik na ostatnim. Zapisz kolejność znaków i wróć do mojego rejestratora.',
  'Moje słuchawki są białe, bo od dwóch lat nie zapłaciłem za kolor. Pokaż, który odgłos udało się złapać.',
  'Wyszło szyfrowanie ciszy. Ktoś skopiował ten sam odgłos do trzech głośników, żeby naliczyć trzy opłaty. Kluska wywęszyła prowizję.',
  'Cisza odzyskana. Teraz sąsiedzi kłócą się, komu przypadnie. Za ścianą!',
  'Certyfikat ciszy • wydano w trzech egzemplarzach, żadnego nie wolno czytać na głos.',
  'Szukałem Piotra od paru dni, żeby oddać mu miernik. Po czym usłyszałem jego głos. Był u Michała w garażu. Trzeba kapucyna.',
  'Mam tylko wspomnienie sprzed dzisiejszego zniknięcia. Najpierw popytaj świadków, żebyśmy nie pogubili chronologii.',
  'Zbadaj punkt A przy zachodniej alejce Bulwaru, na wysokości tabliczki ECHO RUR.',
  'Zbadaj punkt B przy wschodnim wejściu do parku, na boku alei.',
  'Podejdź z Kluską do punktu C przy zachodniej ścieżce poprzecznej parku.'
 ];
 for(const line of lines)assert.ok(jarek.includes(line)||rules.includes(line),line);
 assert.match(rules,/Wróć do rejestratora obok Jarka\. Z notatek ułóż kolejność trzech symboli\. "\+Math\.Max\(0,Math\.Min\(3,p\.jarekSequence\)\)\+"\/3\."/);
 for(let n=0;n<3;n++)lines.push('Wróć do rejestratora obok Jarka. Z notatek ułóż kolejność trzech symboli. '+n+'/3.');
 const clips=credits.filter(c=>c.speaker==='Jarek / Dekoder');
 assert.equal(clips.length,15);
 assert.equal(new Set(clips.map(c=>c.sha256)).size,15);
 assert.equal(new Set(clips.map(c=>c.source)).size,15);
 for(const line of lines){
  const c=clips.find(c=>c.line===line);assert.ok(c,line);
  assert.equal(c.generator,'AI Voice Generator');assert.equal(c.voice,'normal');assert.ok(c.duration>2&&c.duration<15);
  assert.match(c.source,/^https:\/\/www\.aidocmaker\.com\/g0\/audio\?name=[a-f0-9]+$/);
  assert.ok(Object.hasOwn(pack,line),line);
 }
 assert.equal((jarek.match(/recordedOnly:true\);/g)||[]).length,4);
 assert.match(jarek,/recordedOnly:true,voiceGreeting:false/);
 const index=JSON.parse(readFileSync(new URL('index.json',bundle),'utf8'));
 assert.ok(Object.keys(index).length+Object.keys(pack).length>=521);
});

test('fourth independently fetched voice pack plays during older slow packs and never falls back to system speech',async()=>{
 const names=['adventure-voice-pack-111111111111.json','adventure-voice-pack-222222222222.json','adventure-voice-pack-333333333333.json','adventure-voice-pack-444444444444.json'];
 const real=readPacked(),keys=Object.keys(real).slice(0,3);keys.push('Siemano, Soprano! Ktoś ukradł ciszę na Ikarze. Najpierw zniknęła, potem przyszło rozliczenie za trzy megawaty spokoju.');
 const resolvers=[],f=fixture({loboAdventurePackedFiles:names,fetch:url=>url.includes(names[3])?Promise.resolve({ok:true,json:async()=>({[keys[3]]:real[keys[3]]})}):new Promise(r=>resolvers.push(r))});
 f.window.loboSpeakPolish(keys[3],1,1,false,true);await new Promise(r=>setImmediate(r));
 assert.equal(resolvers.length,3);assert.equal(f.played.length,1);assert.equal(f.spoken.length,0);
 f.played[0].onended();assert.equal(f.window.loboPolishVoiceStatus(false),6);
 for(let i=0;i<3;i++)resolvers[i]({ok:true,json:async()=>({[keys[i]]:real[keys[i]]})});
 await new Promise(r=>setImmediate(r));for(const key of keys.slice(0,3))f.window.loboSpeakPolish(key,1,1,false,true);
 assert.equal(f.played.length,4);assert.equal(f.spoken.length,0);
});
