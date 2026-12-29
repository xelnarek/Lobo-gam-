import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const load=name=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+name+'.cs',import.meta.url),'utf8');

test('ambient fallback uses original complete pair only and retries last pair after cooldown',()=>{
 const s=load('LoboAdventureSocialLife');
 assert.match(s,/pass<2/);
 assert.match(s,/pass==0\?i==_lastSocialExchange:i!=_lastSocialExchange/);
 assert.match(s,/LocalExchange[\s\S]*?first=ResidentPairs\[i,2\];reply=ResidentPairs\[i,3\];[\s\S]*?if\(!CanSpeakAmbient\(first,now\)\|\|!CanSpeakAmbient\(reply,now\)\)continue;/);
 assert.match(s,/if\(!TryShowAmbientLine\(one,first,seconds,true\)\)continue;[\s\S]*?_ambientLastPlayed\[first\]=now/);
 assert.match(s,/if\(!TryShowAmbientLine\(_socialReplySpeaker,_socialReplyLine,seconds,true\)\)[\s\S]*?_ambientLastPlayed\[_socialReplyLine\]=now/);
 assert.match(s,/SpeakFor\(AmbientSpeechPlaying\(\)\?\.15f:0f\)/);
});

test('foley follows real grounded displacement, and pet/random bark share cooldown and mute',()=>{
 const world=load('LoboAdventure3D'),rules=load('LoboAdventureRules'),social=load('LoboAdventureSocialLife'),quests=load('LoboAdventureQuests'),audio=load('LoboAudioEngine');
 assert.match(world,/UpdateAdventureFootsteps\(displacement.magnitude,step,_adventureController.isGrounded\)/);
 assert.match(rules,/!grounded[\s\S]*?distance>1.25f[\s\S]*?walked=0;return false/);
 assert.match(rules,/walked\+=distance;[\s\S]*?if\(walked<stride\)return false/);
 assert.match(quests,/CanHear\(_adventurePlayer.transform,_adventureKluska.transform,4.2f\)/);
 assert.match(quests,/Time.unscaledTime<_adventureNextPetAt/);
 assert.match(social,/now<_dogBarkCooldownUntil/);
 assert.match(social,/AmbientSpeechBusy\(\)\)return false/);
 assert.match(audio,/AdventureSfxReady=>_initialized&&_audioUnlocked&&_sfxEnabled&&_sfxVolume>0f/);
 assert.match(audio,/speech\?\.35f:1f/);
 assert.match(quests,/if\(scatterSound\)_audio\?\.PlayAdventurePigeonFlutter\(\)/);
});

test('direct Grażyna and Damian reminders and completed responses speak exact recorded dialogue once, without narrating rewards',()=>{
 const s=load('LoboAdventureQuests');
 const direct=["Grażyna: „Złotówka musi leżeć koło wózków. Otwórz torbę i puść Kluskę na trop!”","Grażyna: „Jak znajdziesz promocję na czas, daj znać pierwsza!”","Damian: „Pieczątka leży obok kiosku w parku. Bez niej nie ma dziesiątego stempla!”","Damian: „Piotr dostał podwójne espresso i dużo otuchy. Bez mleka krowiego, wiadomo.”"];
 for(const line of direct){
  assert.ok(s.includes('SpeakQuestResidentReply("'+line+'");'),'Silent direct response: '+line);
  assert.equal(s.split('SpeakQuestResidentReply("'+line+'");').length,2);
 }
 const helper=s.slice(s.indexOf('private void SpeakQuestResidentReply('),s.indexOf('private bool TryNewWroclawInteraction('));
 assert.match(helper,/CancelAmbientConversation\(\);[\s\S]*?SetAdventureStatus\(line\);[\s\S]*?NightVoice\(line,true\);/);
 assert.equal((helper.match(/NightVoice\(/g)||[]).length,1);
 assert.doesNotMatch(s,/SpeakQuestResidentReply\("(Szukaj|Otrzymano|Złota Karta)/);
});

test('Zdzisław incomplete, completed and repeat responses speak once without reading puzzle status labels',()=>{
 const s=load('LoboAdventureQuests');
 const begin=s.indexOf('case "estate-zdzislaw":'),end=s.indexOf('case "estate-bus-stop":',begin);
 assert.ok(begin>=0&&end>begin);
 const quest=s.slice(begin,end);
 for(const line of [
  'Zdzisław: „Sprawdź przystanek i parującą studzienkę — brakuje jeszcze danych do mapy!”',
  'Zdzisław wręcza mapę żył wodnych: „O 19:16 ze studzienki szedł sygnał 98,4 MHz. To Martwa Antena przyciągnęła Piotra!”',
  'Zdzisław: „Pamiętaj: 98,4 MHz! I nie zdejmuj folii na przeciągu!”'
 ]) assert.equal(quest.split('SpeakQuestResidentReply("'+line+'");').length,2,'Silent or repeated reply: '+line);
 assert.match(quest,/CompleteZdzislawQuest\(p\);\s*_audio\?\.PlayStamp\(\);\s*SpeakQuestResidentReply\(/);
});

test('park ground, safety mat and promenade meet without coplanar overlap',()=>{
 const park=load('LoboAdventurePark'),estate=load('LoboEstateScenery');
 const shape=(source,name)=>{
  const escaped=name.replace(/[.*+?^${}()|[\]\\]/g,'\\$&');
  const match=source.match(new RegExp('"'+escaped+'"\\s*,\\s*new Vector3\\(([^)]*)\\),\\s*new Vector3\\(([^)]*)\\)'));
  assert.ok(match,'Missing slab '+name);
  const nums=v=>v.split(',').map(x=>parseFloat(x));
  const [x,y,z]=nums(match[1]),[w,h,d]=nums(match[2]);
  return {x1:x-w/2,x2:x+w/2,z1:z-d/2,z2:z+d/2,top:y+h/2};
 };
 const g=shape(park,'Park osiedlowy / podłoże'),path=shape(park,'Park / aleja z płyt'),mat=shape(park,'Plac zabaw / mata bezpieczna'),yard=shape(estate,'Bulwar Ikara / nowe podwórze'),walk=shape(estate,'Bulwar Ikara / chodnik');
 const equal=(a,b)=>assert.ok(Math.abs(a-b)<.00001,`${a} != ${b}`);
 equal(g.z2,yard.z1);equal(g.z1,-112.5);equal(path.z2,walk.z1);
 equal(path.x1,mat.x2);equal(path.top,mat.top);
 const crossWest=shape(park,'Park / ścieżka poprzeczna zachód'),crossEast=shape(park,'Park / ścieżka poprzeczna wschód');
 equal(crossWest.x2,path.x1);equal(crossEast.x1,path.x2);equal(crossWest.top,path.top);equal(crossEast.top,path.top);
});

test('Goblin action is labelled a conversation rather than an investigation',()=>{
 const scene=load('LoboAdventure3D');
 assert.match(scene,/bool talk=best!=null&&\(_estateActors.ContainsKey\(best.Id\)\|\|best.Id=="estate-park-goblin"\)/);
});

test('Joanna notebook displays distinct live clue, task and secret lists without rewriting the save',()=>{
 const estate=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs',import.meta.url),'utf8');
 const rules=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureRules.cs',import.meta.url),'utf8');
 const atlas=readFileSync(new URL('../Unity/Assets/Scripts/Runtime/LoboAdventureMapRules.cs',import.meta.url),'utf8');
 const view=estate.slice(estate.indexOf('private void OpenAdventureJournal(bool'),estate.indexOf('private void OpenEstateDialogue'));
 for(const tab of ['TORBA','TROPY','ZADANIA','SEKRETY','WRÓĆ'])assert.ok(view.includes('FieldMenuButton(row,"'+tab+'"'));
 for(const fn of ['MainClueRows','TaskRows','SecretRows','DwarfRows','JournalEntries'])assert.ok(view.includes('LoboAdventureRules.'+fn+'('),fn);
 assert.match(view,/FitJournal\(\)/);
 assert.match(view,/foreach\(var tab in new\[\]\{bag,notes,stats,secrets,close\}\)/);
 assert.match(atlas,/foreach\(var id in LoboAdventureRules\.SideCaseIds\(\)\)/);
 assert.match(rules,/public static int DiscoveryCount=>SecretRows\(null\)\.Length/);
});
