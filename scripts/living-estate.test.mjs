import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
test('nearby residents yield instead of freezing and use a stable diagonal detour',()=>{
 const source=read('LoboAdventureIkar.cs');assert.match(source,/ResidentYield\(/);assert.match(source,/ResidentDwell\(/);assert.match(source,/delta.normalized\+side\*\.85f/);
 assert.doesNotMatch(source,/if\(distanceSq<6\.25f\)/);
});
test('resident detail props use authored five-part GLB rather than opaque primitive glasses or baskets',()=>{
 const b=readFileSync(new URL('../Unity/Assets/Resources/AdventureCC0/ResidentDetails.glb',import.meta.url));
 const m=JSON.parse(b.subarray(20,20+b.readUInt32LE(12)).toString());
 assert.equal(m.nodes.filter(n=>Number.isInteger(n.mesh)).length,5);
 assert.ok(b.length<700*1024);
 const source=read('AdventureModelMotion.cs');assert.match(source,/WearResidentArt\(head,"ResidentGlasses"/);assert.match(source,/WearResidentArt\(hand,"ResidentBasket"/);
 assert.match(source,/WearResidentArt\(_head,"ResidentHeadphones"/);
});
test('five new resident conversations are fully recorded in the existing catalog',()=>{
 const root=new URL('../Unity/Media/AdventureVoices/',import.meta.url);
 const catalog=JSON.parse(readFileSync(new URL('packed-credits.json',root),'utf8'));
 const lines=[
  'Pani Halino, podobno na Gądowie ma być monitoring.','A co, mam już nie wychodzić na balkon?',
  'Na tej działce jest żyła wodna.','To mój sąsiad z góry. Włączył pralkę.',
  'Mam kupon na drugie śniadanie.','Niech pani najpierw sprawdzi, czy wydają pierwsze.',
  'Panie Waldku, to jest moja siatka!','To czemu są w niej moje paragony?',
  'W protokole wpisuję, że wszyscy obecni?','Tylko ci nad ziemią. Inaczej znowu nie będzie kworum.'
 ];
 const clips=lines.map(line=>catalog.clips.find(c=>c.line===line));
 const social=read('LoboAdventureSocialLife.cs');
 const styles=['deep','delicate','deep','crisp','fancy','crisp','crisp','deep','fancy','crisp'];
 assert.equal(clips.length,10);
 assert.equal(new Set(clips.map(c=>c.line)).size,10);
 const packs=catalog.packs.map(p=>JSON.parse(readFileSync(new URL(p,root),'utf8')));
 for(let i=0;i<clips.length;i++){const c=clips[i];assert.equal(c.voice,styles[i]);assert.equal(c.generator,'AI Voice Generator');assert.equal(packs.filter(p=>p[c.line]).length,1);assert.ok(social.includes(c.line));}
 for(let i=0;i<clips.length;i+=2)assert.ok(social.includes('"'+clips[i].line+'","'+clips[i+1].line+'"'));
});
test('park scuffle residents stand clear of the solid fountain basin and each other',()=>{
 const park=read('LoboAdventurePark.cs'),comedy=read('LoboAdventureComedy.cs');
 const basin=park.match(/"Fontanna \/ misa",new Vector3\(([-.0-9]+)f,[-.0-9]+f,([-.0-9]+)f\),\s*new Vector3\(([-.0-9]+)f/);
 assert.ok(basin);const [cx,cz,r]=[+basin[1],+basin[2],+basin[3]/2];
 const point=id=>{const m=comedy.match(new RegExp(id+'=new Vector3\\(([-.0-9]+)f,0,([-.0-9]+)f\\)'));assert.ok(m,id);return [+m[1],+m[2]];};
 const a=point('FightAHome'),b=point('FightBHome');
 for(const [x,z] of [a,b])assert.ok(Math.hypot(x-cx,z-cz)>=r+.70,'resident overlaps basin or animation clearance');
 assert.ok(Math.hypot(a[0]-b[0],a[1]-b[1])>=1.2);
});
