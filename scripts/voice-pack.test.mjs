import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,readdirSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {runInNewContext} from 'node:vm';
const source=readFileSync(new URL('../Unity/Assets/Editor/PlayerVoice.js.txt',import.meta.url),'utf8');
function fixture(){
 const played=[],spoken=[];const synth={getVoices:()=>[{lang:'pl-PL',localService:true}],speak(u){spoken.push(u);u.onstart?.()},cancel(){},resume(){}};
 const window={loboAdventureRecordings:{'Witaj Asiu':'adventure-voice-0123456789ab.ogg'},loboAdventureVoiceCommit:'a'.repeat(40),speechSynthesis:synth,SpeechSynthesisUtterance:function(t){this.text=t},Audio:class{constructor(url){this.url=url;played.push(this)}play(){this.onplaying?.();return Promise.resolve()}pause(){this.paused=true}removeAttribute(){}load(){}},addEventListener(){},setTimeout(){return 1},clearTimeout(){}};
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
