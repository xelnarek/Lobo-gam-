import './voice-pack.test.mjs';
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {runInNewContext} from 'node:vm';
const source=readFileSync(new URL('../Unity/Assets/Editor/PlayerVoice.js.txt',import.meta.url),'utf8');
function fixture(voices=[]){
  const listeners={},spoken=[],timers=new Map();let seq=0;
  const synth={voices,getVoices(){return this.voices},addEventListener(n,f){listeners[n]=f},cancel(){},speak(u){spoken.push(u);u.onstart?.()},resume(){}};
  const window={speechSynthesis:synth,SpeechSynthesisUtterance:function(t){this.text=t},setTimeout:f=>{timers.set(++seq,f);return seq},clearTimeout:id=>timers.delete(id),addEventListener(n,f){listeners[n]=f}};
  runInNewContext(source,{window});return {window,synth,spoken,listeners,timers};
}
const local={lang:'pl-PL',localService:true,name:'Polski'}, remote={lang:'pl-PL',localService:false,name:'Sieciowy'}, english={lang:'en-US',localService:true};
test('local Polish always preferred; status confirms speech began',()=>{const f=fixture([remote,english,local]);f.window.loboSpeakPolish('Test głosu',.8,.9,true);assert.equal(f.spoken.length,1);assert.equal(f.spoken[0].voice,local);assert.equal(f.window.loboPolishVoiceStatus(true),4);f.spoken[0].onend();assert.equal(f.window.loboPolishVoiceStatus(true),6)});
test('network Polish requires affirmative player setting, never English fallback',()=>{const f=fixture([remote,english]);f.window.loboSpeakPolish('Test',1,1,false);assert.equal(f.spoken.length,0);assert.equal(f.window.loboPolishVoiceStatus(false),3);f.window.loboSpeakPolish('Test',1,1,true);assert.equal(f.spoken[0].voice,remote)});
test('delayed voices are used after voiceschanged; cancellation discards queued narration',()=>{const f=fixture();f.window.loboSpeakPolish('Pierwszy',1,1,false);f.synth.voices=[local];f.listeners.voiceschanged();assert.equal(f.spoken[0].text,'Pierwszy');f.synth.voices=[];f.window.loboSpeakPolish('Prywatny',1,1,false);f.window.loboSpeakPolish('',1,1,false);f.synth.voices=[local];f.listeners.voiceschanged();assert.equal(f.spoken.length,1)});
test('playback error is not reported as success',()=>{const f=fixture([local]);f.window.loboSpeakPolish('Test',1,1,false);f.spoken[0].onerror({error:'not-allowed'});assert.equal(f.window.loboPolishVoiceStatus(false),7)});

test('new prepared case voices exactly match canonical archive narration',()=>{
  for(const [id,file] of [['case-prl-01','fallback-cases-a.ts'],['case-classic-01','fallback-cases-a.ts'],['case-scifi-02','fallback-cases-extra-b.ts']]){
    const source=readFileSync(new URL('../src/lib/'+file,import.meta.url),'utf8');
    const start=source.indexOf("id: '"+id+"'");
    assert.ok(start>=0);
    const narration=source.slice(start,source.indexOf('    plan:',start)).match(/narration: '([^']+)'/)[1];
    const path='../Unity/Assets/Resources/Narration/'+id+'/intro';
    assert.equal(readFileSync(new URL(path+'_text.txt',import.meta.url),'utf8').trim(),narration);
    assert.equal(readFileSync(new URL(path+'.ogg',import.meta.url)).subarray(0,4).toString(),'OggS');
  }
});


test('Adventure: five exact prepared Polish clips',()=>{
  const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
  for(const [name,id] of [['BreadAsiaLine','bread_asia'],['BreadShopLine','bread_shop'],['BreadWatchLine','bread_watch'],['FieldMenuLine','field_menu'],['FieldMoralLine','field_moral']]){
    const line=rules.match(new RegExp('const string '+name+'="([^"]*)"'))?.[1];
    assert.ok(line,'missing canonical transcript '+name);
    const path='../Unity/Assets/Resources/Narration/Adventure/'+id;
    assert.equal(readFileSync(new URL(path+'_text.txt',import.meta.url),'utf8').trim(),line);
    const data=readFileSync(new URL(path+'.ogg',import.meta.url));
    assert.equal(data.subarray(0,4).toString(),'OggS');
    assert.ok(data.length>1000&&data.length<100000,'small local speech clip');
  }
});

test('Adventure: previews remain manually readable when Polish audio is disabled',()=>{
  const entry=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
  const journal=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs',import.meta.url),'utf8');
  const intro=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureIntro.cs',import.meta.url),'utf8');
  assert.match(entry,/CoverButton\(actions,"FILM WSTĘPNY",BeginAdventureTrailer\)/);
  assert.match(entry,/ShowAdventureIntro\(true\)/);
  assert.match(intro,/v\.SetDirectAudioMute\(0,mute\)/);
  assert.match(intro,/IntroCaptions\[beat\]/);
  assert.match(intro,/_adventureIntroPreview&&\(_settings\.subtitlesOnly/);
  assert.match(intro,/string movie=preview\?AdventureTrailerFile:AdventureIntroFile/);
  assert.match(intro,/if\(preview\)ShowAdventureMenu\(\);else EnterAdventure\(false\)/);
  assert.doesNotMatch(entry,/NightVoice\(NarrationAllowed\(\)\?LoboAdventureRules\.FieldMenuLine/);
  assert.match(journal,/scroll\.contentContainer\.Insert\(0,moralText\)/);
  assert.match(journal,/NightVoice\(NarrationAllowed\(\)\?LoboAdventureRules\.FieldMoralLine:""\)/);
  assert.doesNotMatch(journal,/moral\.SetEnabled\(NarrationAllowed\(\)\)/);
});

// The production Adventure must never substitute local device speech for a missing recording.
test('Adventure dialogue uses prepared recordings rather than resident device speech',()=>{
 const src=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboNightView.cs',import.meta.url),'utf8');
 assert.match(src,/bool adventure=_adventureActive\|\|\(_screen\?\.StartsWith\("adventure",StringComparison\.Ordinal\)\?\?false\)/);
 assert.match(src,/recordedOnly\|=adventure;/);
 assert.match(src,/recordedOnly\?2:/);
 assert.match(src,/LoboDeviceVoice\(line,_narrationVolume,_settings\.speechRate,recordedOnly\?2:/);
 assert.doesNotMatch(src,/DialogueVoice|voiceSlot|profile\.pitch/);
 assert.doesNotMatch(source,/voiceSlot|item\.slot|item\.pitch/);
 const estate=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs',import.meta.url),'utf8');
 assert.match(estate,/NightVoice\(line,recordedOnly\)/);
 assert.match(estate,/NightVoice\(response,recordedOnly\)/);
 const f=fixture([local]);
 f.window.loboSpeakPolish('Brak nagrania w Adventure',1,1,false,true);
 assert.equal(f.spoken.length,0);
});

test('ambient Adventure dialogue uses the two-argument recorded-only voice bridge',()=>{
 const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 const ambient=social.slice(social.indexOf('private void ShowAmbientLine('),social.indexOf('private void EnsureKluskaBark('));
 assert.match(ambient,/NightVoice\(line,true\);/);
 assert.equal((ambient.match(/NightVoice\(/g)||[]).length,1);
});

test('all Adventure social speech stays on the recorded-only bridge including mailboxes',()=>{
 const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 assert.match(social,/if\(!_settings.subtitlesOnly\)NightVoice\(line,true\);/);
 assert.doesNotMatch(social,/NightVoice\([^;\n]*,[^;\n]*,[^;\n]*\)/);
});

test('ambient availability probe is side-effect-free and only accepts a known prepared recording',async()=>{
 const sha='a'.repeat(40),packName='adventure-voice-pack-0123456789ab.json';
 let resolvePack,plays=0,spoken=0;
 const window={loboAdventureVoiceCommit:sha,loboAdventureRecordings:{'Witaj':'adventure-voice-0123456789ab.ogg','Zły':'bad.ogg'},
   loboAdventurePackedFile:packName,fetch:()=>new Promise(r=>resolvePack=r),Audio:class{constructor(){plays++}},
   speechSynthesis:{getVoices:()=>[],cancel(){},speak(){spoken++}},SpeechSynthesisUtterance:function(){},addEventListener(){},setTimeout(){},clearTimeout(){}};
 runInNewContext(source,{window});
 assert.equal(window.loboHasAdventureRecording('Witaj'),true);
 assert.equal(window.loboHasAdventureRecording('Zły'),false);
 assert.equal(window.loboHasAdventureRecording('W paczce'),false);
 resolvePack({ok:true,json:async()=>({'W paczce':'T2dnUwAAAA==','Zły pakiet':'no'})});
 await new Promise(resolve=>setImmediate(resolve));
 assert.equal(window.loboHasAdventureRecording('W paczce'),true);
 assert.equal(window.loboHasAdventureRecording('Zły pakiet'),false);
 assert.equal(window.loboHasAdventureRecording('Nieznana'),false);
 assert.equal(plays+spoken,0);
});
test('resident dialogue waits for actual audio ending before replying, does not schedule missing pairs, and releases old prop',()=>{
 const social=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureSocialLife.cs',import.meta.url),'utf8');
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
 assert.match(social,/AmbientLineAvailable\(line\)/);
 assert.match(social,/LoboAdventureHasRecording\(line\)==1/);
 assert.match(social,/LoboAdventureRules\.AmbientTurnReady\(now,_socialReplyAt,busy\)/);
 assert.match(social,/_socialLeadMotion\?\.FinishExchange\(\);[\s\S]*?ActExchange\(ResidentPairs\[_lastSocialExchange,1\]/);
 assert.match(social,/LoboAdventureRules\.AmbientTurnReady\(now,_conversationUntil,busy\)/);
 assert.match(social,/IsChildOf\(a\).*IsChildOf\(b\)/);
 assert.match(rules,/prepared\|\|browserState==1\|\|browserState==4/);
 assert.match(rules,/now>=earliest&&!voiceBusy/);
});

test('all in-game interludes share a playback-aware visual clock instead of cutting delayed narration',()=>{
 const s=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
 for(const scene of ['Whistler','Reunion','HomeMemory','HomeFinale','GarageFlashback','BombelBriefing','Cinema','Witness','Ranch'])assert.ok(s.includes('Interlude.'+scene+'=>'));
 assert.match(s,/AmbientSpeechBusy\(\)/);
 assert.match(s,/LoboAdventureRules\.HoldFilmForVoice\(_filmTime,next,boundary,margin\)/);
 assert.match(s,/_filmVoiceWaitUntil=Time\.unscaledTime\+12f/);
 assert.match(s,/else NightVoice\(\)/);
});

test('film mouth animation follows actual playback rather than buffered/ended audio',()=>{
 const s=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventure3D.cs',import.meta.url),'utf8');
 assert.match(s,/DeviceVoiceStatus\(\)==4/);
 assert.match(s,/_filmSpeakerMotion\.SpeakFor\(playing\?\.15f:0f\)/);
 assert.match(s,/SetFilmSpeaker\(null,0\);_shot=Interlude\.None/);
});

test('Line 000: spoken beats and ticket responses resolve to exact recorded keys',()=>{
  const base=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
  const credits=JSON.parse(readFileSync(new URL('packed-credits.json',base),'utf8'));
  const keys=new Map(credits.clips.map(c=>[c.line,c]));
  const film=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureLine000.cs',import.meta.url),'utf8');
  const quest=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureQuests.cs',import.meta.url),'utf8');
  const phrases=[...film.match(/Line000Lines=\{([\s\S]*?)\};/)[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
  const times=film.match(/Line000Times=\{([^}]+)\}/)[1].split(',').map(s=>parseFloat(s));
  assert.equal(phrases.length,5);
  for(let i=0;i<phrases.length;i++){
    const clip=keys.get(phrases[i]);
    assert.ok(clip,'Missing recorded cinematic beat '+phrases[i]);
    assert.ok(times[i+1]-times[i]>=clip.duration+.25,'Cinematic beat has insufficient time '+phrases[i]);
  }
  assert.match(film,/NightVoice\(Line000Lines\[beat\],true\)/);
  const ticket=quest.slice(quest.indexOf('if(p.line000Ticket&&p.zdzislawStarted'),quest.indexOf('if (p.zdzislawDone)'));
  const lines=[
    'Ten krzywy ząbek na bilecie… Mój. W osiemdziesiątym piątym byłem tu kontrolerem.',
    'Wpisali „pilne” zamiast „planowane”. Kierowca ruszył. Naczelnik do dziś czeka na zgodę, żeby go zatrzymać.',
    'Pani Genia. Pochowaliśmy ją w maju, ale w kadrach urlop ma dopiero od lipca.',
    'Sprawdź parującą studzienkę. Odjazdy nadają górą, a przyjazdy kanalizacją.',
    'Zdzisław: „Pamiętaj: 98,4 MHz! I nie zdejmuj folii na przeciągu!”'
  ];
  for(const line of lines){assert.ok(ticket.includes('"'+line+'"'),'Ticket dialogue key: '+line);assert.ok(keys.has(line),'Missing recorded reply '+line);}
});

test('Cinema 7C: both film endings have a recorded fourth beat and the full runtime catalog is playable',()=>{
 const base=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',base),'utf8'));
 const clips=new Map(credits.clips.map(c=>[c.line,c]));
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n+'.cs',import.meta.url),'utf8');
 const film=runtime('LoboAdventureFilmScenes'),projection=runtime('LoboAdventureProjection'),social=runtime('LoboAdventureSocialLife'),estate=runtime('LoboAdventureEstate'),rules=runtime('LoboAdventureRules');
 const endings=['Piotr chciał odzyskać dwie godziny. Kasjerka spytała, czy ma drobniej.','Kluska zjadła wezwanie. Pierwsze odwołanie ustne, które urząd przyjął bez koperty.'];
 const times=film.match(/CinemaFilmTimes=\{([^}]+)\}/)[1].split(',').map(parseFloat);
 assert.equal(times.length,5,'four recorded beats plus end');
 assert.equal(times[3],15.2);
 for(const line of endings){assert.ok(film.includes(line));assert.equal(clips.get(line)?.generator,'AI Voice Generator');assert.ok(times[4]-times[3]>=clips.get(line).duration+.54);}
 assert.match(film,/NightVoice\(line,true\)/);
 assert.doesNotMatch(projection,/_subtitle\.text=/);
 const notes=[...rules.match(/CinemaNotes=\{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(x=>x[1]);
 for(const line of [...notes,'Czego jeszcze brakuje?','Po co wam te rzeczy?','Podłącz telefon. Chcę zobaczyć kwit Piotra.','Zakręć bączkiem. Niech Kluska załatwi sprawę.','Polu, dlaczego na komedii nikt się nie śmieje?','Bo puściłeś zapis zebrania. Połowa sali się rozpoznała.','Polu, widziałaś? Kluska została do końca napisów!','Felku, siedziałeś na jej smyczy.']){
   assert.equal(clips.get(line)?.generator,'AI Voice Generator','Unrecorded '+line);
 }
 assert.match(social,/NightVoice\(LoboAdventureRules\.CinemaNotes\[i\],true\)/);
 assert.match(social,/true,voiceChoices:true/);
 assert.match(estate,/NightVoice\(choices\[choice\],true\)/);
 assert.match(estate,/AmbientSpeechBusy\(\).*Time\.unscaledTime/);
});

test('Klatka 4: recorded witnesses, switchboard and outcomes use exact keys, not device voices',()=>{
 const base=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const packed=JSON.parse(readFileSync(new URL('packed-credits.json',base),'utf8'));
 const solo=JSON.parse(readFileSync(new URL('credits.json',base),'utf8'));
 const clips=new Map([...packed.clips,...solo.clips].map(c=>[c.line,c]));
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n+'.cs',import.meta.url),'utf8');
 const estate=runtime('LoboAdventureEstate'),rules=runtime('LoboAdventureRules'),quests=runtime('LoboAdventureQuests');
 const lines=[
  "Z mojego. Najpierw 9, na końcu 6. Mąka na klawiszach. Środkowy wylizał jamnik. Od roku pracuje u nas w kontroli jakości.",
  "Trzy cyfry. W środku dwójka. Domofon czwórki nagrywa całą centralę. Miał nagrywać tylko włamywaczy, ale trzeba by ich najpierw zameldować.",
  "Piotr zostawił telefon w domu. Z czego dzwonił?",
  "Powiększ pan kadr. Jaki numer wybrał Piotr?",
  "Tu agent z siódmego. Piotr prosił o dyskrecję. Nadaję z balkonu, bo w kuchni nie ma zasięgu.",
  "Dyspozytornia linii 000. Piotr zostawił u nas parasol. Autobus jeszcze nie przyjechał, ale parasol już dwa razy.",
  "Schron trzynasty. Konserwy na Ikarze to tylko podsłuch. Wezwania zostawiamy przy wiacie 000.",
  "Kolejka 217. Pan Piotr jest pierwszy. Przed nim jeszcze tylko pan, który tu stał.",
  "Nie znaleziono lokatora. Mieszkanie po podziale na mikrokawalerki ma teraz numery od 404a do 404ż.",
  "19:08. Zegarynka mówi „dziewiętnasta osiem”. Minutę później znowu to samo. Potem szept: „Panie Piotrze, do stacji. Oni mi każą tę samą minutę czytać od marca”.",
  "Halina przez radiowęzeł: „Odwołuję romans. Piotr ma drugą, owszem. Zmianę. Ratuje panią z zegarynki”.",
  "Kopia dla Piotra. Na klatce cisza. Halina dla niepoznaki podsłuchuje przez wizjer sąsiadki."
];
 for(const key of lines){
  assert.ok(estate.includes(key)||rules.includes(key),'Missing source key: '+key);
  assert.equal(clips.get(key)?.generator,'AI Voice Generator','Unrecorded '+key);
  assert.ok(clips.get(key).duration>0);
 }
 assert.match(estate,/voiceSelectedChoice:choice=>calls&&choice==3/);
 assert.match(estate,/voiceSelectedChoice:choice=>calls&&choice==4/);
 assert.match(estate,/bool speakChoice=voiceChoices\|\|/);
 assert.match(quests,/string response=LoboAdventureRules\.DialExchange\(p,digits\);\s*line\.text=response;\s*NightVoice\(response,true\);/);
 assert.match(quests,/"ODTWÓRZ NAGRANIE",\(\)=>NightVoice\(LoboAdventureRules\.CallRecording,true\)/);
 assert.match(quests,/recordedOnly:true,voiceGreeting:false/);
});

test('Halina case reactions are accessible in both districts and use one exact recorded key',()=>{
 const base=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const credits=JSON.parse(readFileSync(new URL('packed-credits.json',base),'utf8'));
 const clips=new Map(credits.clips.map(c=>[c.line,c]));
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n+'.cs',import.meta.url),'utf8');
 const estate=runtime('LoboAdventureEstate'),ikar=runtime('LoboAdventureIkar'),rules=runtime('LoboAdventureRules');
 for(const line of [
  "Powiedział do słuchawki: „Kochana, wyciągnę cię stamtąd”. A potem słyszę trzy piknięcia. Kochana pewnie na kasie.",
  "Puściłam sprostowanie. Z piątego już dzwonili, że szkoda, bo się przywiązali do tej drugiej.",
  "Ja nic nie wiem. Ale gdybym wiedziała, to w zaufaniu powiedziałabym pani, że nic nie wiem."
]){
   assert.ok(rules.includes(line));
   assert.equal(clips.get(line)?.generator,'AI Voice Generator');
   assert.equal(clips.get(line)?.voice,'delicate');
 }
 assert.match(estate,/string rumor=LoboAdventureRules\.CallsHalinaResponse\(p\);/);
 const bulwar=ikar.slice(ikar.indexOf('case "estate-ikar-halina":'),ikar.indexOf('case "estate-ikar-shop":'));
 assert.match(bulwar,/string rumor=LoboAdventureRules\.CallsHalinaResponse\(_adventureProgress\);/);
 assert.match(bulwar,/string\.IsNullOrEmpty\(rumor\)/);
 assert.match(bulwar,/Co pani wie o zaginionej kopercie/);
 assert.match(bulwar,/Czy zebranie już się odbyło/);
 assert.match(bulwar,/A co mówią na klatce/);
 assert.match(bulwar,/if\(choice==2\)\{SetAdventureStatus\(LoboAdventureRules\.CallsHalinaResponse\(_adventureProgress\)\);return false;\}/);
});

test('three complete Wiesiek and Halina call-case conversations and Joanna question use exact original AI recordings',()=>{
 const base=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const solo=JSON.parse(readFileSync(new URL('credits.json',base),'utf8'));
 const packed=JSON.parse(readFileSync(new URL('packed-credits.json',base),'utf8'));
 const index=JSON.parse(readFileSync(new URL('index.json',base),'utf8'));
 const runtime=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n+'.cs',import.meta.url),'utf8');
 const social=runtime('LoboAdventureSocialLife'),estate=runtime('LoboAdventureEstate'),ikar=runtime('LoboAdventureIkar');
 const pairs=[
  ['Skąd pani wie, że Piotr dzwonił do kobiety?','Bo jak dzwoni do pana, to zaczyna od „Wiesiek, tylko się nie denerwuj”.'],
  ['Halino, czemu po tym sprostowaniu ludzie nadal mówią, że Piotr ma drugą?','Bo przy słowie „zmianę” przyjechała śmieciarka.'],
  ['Pani Halino, przecież nic nie nadawali.','I właśnie tę ciszę, Wiesiu, mam nagraną.']
 ];
 const clips=new Map(solo.clips.map(c=>[c.line,c]));
 const check=(line,voice)=>{
  const c=clips.get(line);
  assert.equal(c?.generator,'AI Voice Generator'); assert.equal(c?.voice,voice);
  assert.ok(c.duration>0); assert.match(c.source,/^https:\/\/www\.aidocmaker\.com\/g0\/audio\?name=[a-f0-9]+$/);
  assert.equal(index[line],c.file); assert.ok(!packed.clips.some(p=>p.line===line));
  assert.equal(createHash('sha256').update(readFileSync(new URL(c.file,base))).digest('hex'),c.sha256);
 };
 for(const [lead,reply] of pairs){assert.ok(social.includes(lead)&&social.includes(reply));check(lead,'deep');check(reply,'delicate');}
 assert.equal(new Set(pairs.flat().map(line=>clips.get(line).sha256)).size,6);
 check('A co mówią na klatce?','clear');
 const original=estate.slice(estate.indexOf('if(id=="estate-halina")'),estate.indexOf('else if(id=="estate-shop")'));
 const bulwar=ikar.slice(ikar.indexOf('case "estate-ikar-halina":'),ikar.indexOf('case "estate-ikar-shop":'));
 assert.match(original,/voiceSelectedChoice:choice=>choice==1/);
 assert.match(bulwar,/voiceSelectedChoice:choice=>choice==2/);
 assert.ok(Object.keys(index).length+packed.clips.length>=506);
});
