import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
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
