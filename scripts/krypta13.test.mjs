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
