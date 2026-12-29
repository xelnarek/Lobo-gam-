import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=n=>readFileSync(new URL('../Unity/Assets/Scripts/Runtime/'+n,import.meta.url),'utf8');
test('Krypta has its own persistent investigation and cannot use the shelf as a shortcut',()=>{
 const rules=read('LoboAdventureRules.cs');
 assert.match(rules,/public bool kryptaStarted,kryptaOpen,kryptaArchive/);
 assert.match(rules,/case-krypta/);
 assert.match(read('LoboAdventureMapRules.cs'),/new Place\("krypta"/);
 assert.match(read('LoboAdventureShelter.cs'),/KryptaShelfHint/);
});
test('Krypta witnesses have room apart from fixed residents; device labels face the player',()=>{
 const bunker=read('LoboAdventureKrypta.cs'),old=read('LoboEstateScenery.cs');
 const v=(source,id)=>{let r=source.match(new RegExp('"'+id+'"[^;]*new Vector3\\(([-.0-9]+)f?,0,([-.0-9]+)f?\\)'));assert.ok(r,id);return [Number(r[1]),Number(r[2])];};
 const a=v(bunker,'estate-krypta-witness0'),b=v(old,'estate-bombel');
 assert.ok(Math.hypot(a[0]-b[0],a[1]-b[1])>=2.6,'Leokadia and Bombel overlap');
 assert.match(bunker,/EstateSign\(\(n\+1\)\.ToString\(\),new Vector3\(x,1\.91f,-154\.84f\),\.14f,0\)/);
});
test('Krypta quality pack has seven actual authored mesh nodes and preserved interaction proxies',()=>{
 const source=read('LoboAdventureKrypta.cs');
 const file=readFileSync(new URL('../Unity/Assets/Resources/AdventureCC0/KryptaProps.glb',import.meta.url));
 const len=file.readUInt32LE(12);const gltf=JSON.parse(file.subarray(20,20+len).toString());
 assert.equal(gltf.nodes.filter(n=>Number.isInteger(n.mesh)).length,7);
 assert.ok(file.length<800*1024);
 assert.match(source,/rackProxy.GetComponent<Renderer>\(\).enabled=false/);
 assert.match(source,/BatchKryptaArt\(details,"KryptaRack"/);
 assert.match(source,/if\(!filter.sharedMesh.isReadable\)return KryptaArt/);
 assert.match(source,/_kryptaDoor.SetActive\(!p.kryptaOpen\)/);
 for(const id of ['KryptaConcrete','KryptaFloor'])assert.ok(readFileSync(new URL('../Unity/Assets/Resources/AdventureMaterials/'+id+'.jpg',import.meta.url)).length>1000);
});
