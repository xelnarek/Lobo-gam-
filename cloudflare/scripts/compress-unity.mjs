// Workers Static Assets allows 25 MiB per file. Keep Unity's original URLs and
// manifest checksums while storing oversized WASM and DATA payloads as Brotli.
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
const root='public/unity',max=25*1024*1024;
const files=[];
function walk(dir){for(const e of fs.readdirSync(dir,{withFileTypes:true})){
  const file=path.join(dir,e.name);if(e.isDirectory())walk(file);else files.push(file);
}}
walk(root);
let count=0;
for(const file of files){
  if(file.endsWith('.wasm') || file.endsWith('.data')){
    const original=fs.readFileSync(file);
    const compressed=zlib.brotliCompressSync(original,{params:{[zlib.constants.BROTLI_PARAM_QUALITY]:9}});
    if(compressed.length>max)throw Error('Compressed asset exceeds Workers limit: '+file);
    fs.writeFileSync(file+'.br',compressed);fs.unlinkSync(file);count++;
    console.log('Brotli asset:',file,original.length,'→',compressed.length);
  }else if(fs.statSync(file).size>max) throw Error('Static asset exceeds Workers limit: '+file);
}
if(count===0)throw Error('Missing Unity WebAssembly.');
