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
