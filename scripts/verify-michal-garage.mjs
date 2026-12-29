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
  const base=glb(root+'Michal.glb'), model=glb(root+'MichalGarage.glb');
  assert.equal(hash(readFileSync(root+'Michal.glb')),'4f61f3ad40b83204f6078cc978734149f4f74132db45af480357c1d9dbbdd533');
  assert.ok(existsSync(root+'MichalGarage.glb.meta'));
  assert.ok(model.bin.subarray(0,base.bin.length).equals(base.bin),'Original rig/animation data must survive');
  for(const key of ['nodes','skins','animations'])assert.deepEqual(model.g[key],base.g[key]);
  for(const key of ['bufferViews','accessors'])assert.deepEqual(model.g[key].slice(0,base.g[key].length),base.g[key]);
  const p=base.g.meshes[0].primitives, q=model.g.meshes[0].primitives;
  assert.equal(q.length,p.length+1);
  assert.equal(model.g.materials[q[0].material].name,'GarageFleece');
  assert.equal(model.g.materials[q[6].material].name,'GarageFleece');
  assert.equal(model.g.materials[q[1].material].name,'GarageSkin');
  assert.equal(model.g.materials[q[5].material].name,'GarageHair');
  assert.equal(model.g.accessors[q[1].indices].count+model.g.accessors[q[6].indices].count,base.g.accessors[p[1].indices].count);
  // Compare triangles by exact position and skin weights, including split sleeve.
  const triangles=(m,primitive)=>{
    const a=primitive.attributes, i=m.data(primitive.indices), k=m.g.accessors[primitive.indices].componentType;
    const pos=m.data(a.POSITION),j=m.data(a.JOINTS_0),w=m.data(a.WEIGHTS_0),n=m.data(a.NORMAL);
    const count=m.g.accessors[a.POSITION].count, width=j.length/count, step=k===5125?4:k===5123?2:1;
    const get=i0=>Buffer.concat([pos.subarray(i0*12,i0*12+12),n.subarray(i0*12,i0*12+12),j.subarray(i0*width,(i0+1)*width),w.subarray(i0*16,i0*16+16)]);
    const out=[];
    for(let o=0;o<i.length;o+=step*3){const v=[0,1,2].map(t=>i.readUIntLE(o+t*step,step));
      assert.ok(v.every(v=>v<count));out.push(hash(Buffer.concat(v.map(get))));}
    return out;
  };
  assert.deepEqual([...triangles(model,q[1]),...triangles(model,q[6])].sort(),triangles(base,p[1]).sort());
  for(const j of [2,3,4])assert.deepEqual(q[j],p[j],'Unaffected body primitives must remain exact');
  const hair=model.g.accessors[q[5].attributes.POSITION],h0=base.g.accessors[p[5].attributes.POSITION];
  assert.ok(Math.abs(hair.max[2]-h0.max[2])<1e-8,'Head height must remain exact');
  for(const [index,image] of model.g.images.slice(-3).entries()){
    const png=model.view(image.bufferView);assert.equal(png.readUInt32BE(0),0x89504e47);
    const size=index===0?256:128;
    assert.equal(png.readUInt32BE(16),size);assert.equal(png.readUInt32BE(20),size);
  }
  const face=glb(root+'Portraits.glb');
  assert.equal(hash(face.bin.subarray(0,444232)),'18d98241edfa5a282d3829267a00a87376fec18e223ce167750310237d3dd22b');
  const old=face.g.nodes.find(n=>n.name==='Michal'), newer=face.g.nodes.find(n=>n.name==='MichalGarage');
  assert.ok(old&&newer&&old.mesh!==newer.mesh);
  const a=face.g.meshes[old.mesh],b=face.g.meshes[newer.mesh];
  assert.deepEqual(a.extras,b.extras);
  for(let i=0;i<a.primitives.length;i++)assert.deepEqual(a.primitives[i].targets,b.primitives[i].targets,'Original mouth/blink morph must survive');
  const estate=readFileSync('Unity/Assets/Scripts/Runtime/LoboAdventureEstate.cs','utf8');
  assert.ok(estate.includes('if(asset=="Michal"&&id=="estate-michal")asset="MichalGarage";'));
  const films=readFileSync('Unity/Assets/Scripts/Runtime/LoboAdventureFilmScenes.cs','utf8');
  assert.ok(films.includes('LoadAdventureCharacter("MichalGarage")'));
  assert.ok(films.includes('"AdventureCC0/MichalGarage",1.81f'));
  const motion=readFileSync('Unity/Assets/Scripts/Runtime/AdventureModelMotion.cs','utf8');
  assert.ok(motion.includes('resource=="AdventureCC0/MichalGarage"?"AdventureCC0/Michal":resource'));
  console.log('Verified unique garage resident: original geometry, skinning, animation, textures, morphs, routing and grounding.');
}
