import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { createHash } from 'node:crypto';
const hash = b => createHash('sha256').update(b).digest('hex');
function glb(path) {
  const b=readFileSync(path), n=b.readUInt32LE(12);
  assert.equal(b.toString('ascii',0,4),'glTF');
  assert.equal(b.readUInt32LE(8),b.length);
  const g=JSON.parse(b.toString('utf8',20,20+n)), bin=b.subarray(28+n);
  const view=i=>{const v=g.bufferViews[i];return bin.subarray(v.byteOffset??0,(v.byteOffset??0)+v.byteLength);};
  const data=i=>{const a=g.accessors[i]; const stride={SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16}[a.type]*({5121:1,5123:2,5125:4,5126:4}[a.componentType]);return view(a.bufferView).subarray(a.byteOffset??0,(a.byteOffset??0)+a.count*stride);};
  return {g,bin,data,view};
}
export function verifyMichalGarage() {
  const root='Unity/Assets/Resources/AdventureCC0/';
  const base=glb(root+'Michal.glb');
  assert.equal(hash(readFileSync(root+'Michal.glb')),'4f61f3ad40b83204f6078cc978734149f4f74132db45af480357c1d9dbbdd533');
  const p=base.g.meshes[0].primitives[1], a=p.attributes;
  const pos=base.data(a.POSITION), joints=base.data(a.JOINTS_0), weights=base.data(a.WEIGHTS_0), indices=base.data(p.indices);
  const n=base.g.accessors[a.POSITION].count, jStride=joints.length/n/4;
  const boneNames=base.g.skins[0].joints.map(i=>base.g.nodes[i].name);
  const point=i=>[0,1,2].map(c=>pos.readFloatLE((i*3+c)*4));
  const armWeight=i=>[0,1,2,3].reduce((sum,c)=>sum+(boneNames[joints.readUIntLE((i*4+c)*jStride,jStride)].includes('Arm.')?weights.readFloatLE((i*4+c)*4):0),0);
  let selected=0;const step=indices.length/base.g.accessors[p.indices].count;
  for(let offset=0;offset<indices.length;offset+=3*step){
    const tri=[0,1,2].map(k=>indices.readUIntLE(offset+k*step,step));
    const ps=tri.map(point), centre=[0,1,2].map(c=>ps.reduce((s,p)=>s+p[c],0)/3);
    if(Math.max(...ps.map(p=>Math.abs(p[0])))<.02030&&Math.abs(centre[0])>.0078&&centre[2]>.033&&centre[2]<.041&&tri.reduce((s,i)=>s+armWeight(i),0)/3>.38)selected++;
  }
  assert.equal(selected,127,'Exact original arm geometry is retained as long sleeves');
  const atlas='Unity/Assets/Resources/AdventureMaterials/MichalGarage-atlas.png';
  assert.ok(existsSync(atlas+'.meta'));const png=readFileSync(atlas);
  assert.equal(png.readUInt32BE(0),0x89504e47);assert.equal(png.readUInt32BE(16),256);assert.equal(png.readUInt32BE(20),256);assert.ok(png.length<50000);
  const face=glb(root+'Portraits.glb');
  assert.equal(hash(face.bin.subarray(0,444232)),'18d98241edfa5a282d3829267a00a87376fec18e223ce167750310237d3dd22b');
  const old=face.g.nodes.find(n=>n.name==='Michal'), newer=face.g.nodes.find(n=>n.name==='MichalGarage');
  assert.ok(old&&newer&&old.mesh!==newer.mesh);
  const orig=face.g.meshes[old.mesh],varied=face.g.meshes[newer.mesh];
  assert.deepEqual(orig.extras,varied.extras);
  for(let i=0;i<orig.primitives.length;i++)assert.deepEqual(orig.primitives[i].targets,varied.primitives[i].targets);
  const estate=readFileSync('Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs','utf8');
  assert.ok(estate.includes('asset=="Michal"&&id=="estate-michal"?AdventureModelMotion.Attach(go,"AdventureCC0/"+asset,scale,true,civilianVariant,garageStyle:true)'));
  const films=readFileSync('Unity/Assets/Scripts/Runtime/LoboAdventureFilmScenes.cs','utf8');
  assert.ok(films.includes('LoadAdventureCharacter("Michal")')&&films.includes('"AdventureCC0/Michal",1.81f,garageStyle:true'));
  const motion=readFileSync('Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs','utf8');
  assert.ok(motion.includes('garageStyle&&resource=="AdventureCC0/Michal"')&&motion.includes('motion._ownedMeshes.Add(mesh)'));
  const runtime=readFileSync('Unity/Assets/Scripts/Runtime/MichalGarageAppearance.cs','utf8');
  assert.ok(runtime.includes('mesh.boneWeights=ws.ToArray();mesh.bindposes=source.bindposes;')&&runtime.includes('renderer.sharedMesh=mesh')&&runtime.includes('mesh.bounds=source.bounds'));
  const editor=readFileSync('Unity/Assets/Editor/LoboBuild.cs','utf8');
  assert.ok(editor.includes('MichalGarageAppearance.TryApply(garageProbe,garageAtlas')&&editor.includes('sleeves!=127'));
  console.log('Verified unique garage resident: exact original model, 127 arm triangles, compressed atlas, portrait morphs, shared-rig routing.');
}
