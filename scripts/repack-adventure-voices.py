"""Repack exact existing OGG bytes plus approved AI Voice Generator takes.
Run only after actual audio download and listening; takes.json contains verified OGG paths.
This script writes a new staging directory, never follows the old media symlink.
"""
import base64, hashlib, json, shutil, subprocess
from pathlib import Path
import argparse

parser=argparse.ArgumentParser()
parser.add_argument('--source',type=Path,required=True)
parser.add_argument('--takes',type=Path,required=True)
parser.add_argument('--output',type=Path,required=True)
args=parser.parse_args()
source=args.source.resolve()
output=args.output
assert not output.exists() and not output.is_symlink(), 'Output must be a new directory'
assert source!=output.resolve()
index=json.loads((source/'index.json').read_text())
standalone=json.loads((source/'credits.json').read_text())
meta=json.loads((source/'packed-credits.json').read_text())
packs=meta.get('packs',[meta['pack']])
original={}
for name in packs:
    data=(source/name).read_bytes()
    assert hashlib.sha256(data).hexdigest().startswith(name.removeprefix('adventure-voice-pack-').removesuffix('.json'))
    pack=json.loads(data)
    assert not (set(original)&set(pack))
    original.update(pack)
assert not (set(index)&set(original))
old_total=len(index)+len(original)
before={line:hashlib.sha256((source/name).read_bytes()).hexdigest() for line,name in index.items()}
before.update({line:hashlib.sha256(base64.b64decode(ogg)).hexdigest() for line,ogg in original.items()})
entries={x['line']:x.copy() for x in meta['clips']}
assert set(entries)==set(original)
for line,c in entries.items():
    assert c['sha256']==before[line]
new=dict(original); changed=set(); added=set()
for take in json.loads(args.takes.read_text()):
    line=take['line']; data=Path(take['path']).read_bytes()
    assert take['generator']=='AI Voice Generator' and take['voice'] and take['speaker'] and take['source']
    assert 1000<=len(data)<=1024*1024 and data.startswith(b'OggS')
    assert line not in added and line not in changed, 'Duplicate new recording'
    if line in index: raise ValueError('This batch replaces packed clips only')
    if line in original:
        assert take.get('replaceSha256')==before[line], 'Unexpected replacement'
        changed.add(line)
    else:
        assert not take.get('replaceSha256')
        added.add(line)
    duration=float(subprocess.check_output(['ffprobe','-v','error','-show_entries','format=duration','-of','default=noprint_wrappers=1:nokey=1',take['path']]))
    new[line]=base64.b64encode(data).decode('ascii')
    entries[line]={**{k:take[k] for k in ('speaker','line','voice','generator','source')},'duration':duration,'sha256':hashlib.sha256(data).hexdigest()}
    if 'segments' in take: entries[line]['segments']=take['segments']
# The first two-pack release moved one standalone file byte-identically to
# stay within the WebGL file count. Future recording batches must retain that
# move rather than removing an already packed key.
move='Bombel, masz minutkę?'
moved_file=None
moved_data_sha='77b90f83dad5ea89cb7182d7b5169b71533ff22d7fc6c6a9b4f435192b24e9fe'
if move in index:
    moved_file=index.pop(move)
    data=(source/moved_file).read_bytes()
    assert hashlib.sha256(data).hexdigest()==moved_data_sha
    credit=next(c for c in standalone['clips'] if c['line']==move)
    new[move]=base64.b64encode(data).decode('ascii')
    duration=float(subprocess.check_output(['ffprobe','-v','error','-show_entries','format=duration','-of','default=noprint_wrappers=1:nokey=1',str(source/moved_file)]))
    entries[move]={**{k:credit[k] for k in ('speaker','line','voice','sha256')},'generator':standalone['generator'],'duration':duration}
else:
    assert before[move]==moved_data_sha and move in original
# Remove only stale credit entries whose original recording has already
# been verified byte-identical in the pack; never drop an indexed credit.
for c in standalone['clips']:
    if c['line'] not in index:
        assert c['line'] in new
        assert hashlib.sha256(base64.b64decode(new[c['line']])).hexdigest()==c['sha256']
standalone['clips']=[c for c in standalone['clips'] if c['line'] in index]
assert {c['line'] for c in standalone['clips']}==set(index)
serialize=lambda d: json.dumps(d,ensure_ascii=False,separators=(',',':')).encode()
batch=[{}]
for key,clip in new.items():
    batch[-1][key]=clip
    if len(serialize(batch[-1]))>4*1024*1024-1024:
        del batch[-1][key]
        batch.append({key:clip})
if len(batch)==1:
    batch.append({move:batch[0].pop(move)})
assert 2<=len(batch)<=4 and all(b and len(serialize(b))<4*1024*1024 for b in batch)
after={line:before[line] for line in index}
after.update({line:hashlib.sha256(base64.b64decode(ogg)).hexdigest() for line,ogg in new.items()})
assert len(after)==old_total+len(added)
assert set(before)<=set(after)
assert all(after[line]==sha for line,sha in before.items() if line not in changed)
shutil.copytree(source,output)
for name in packs:(output/name).unlink()
if moved_file: (output/moved_file).unlink()
names=[]
for b in batch:
    data=serialize(b);packname='adventure-voice-pack-'+hashlib.sha256(data).hexdigest()[:12]+'.json'
    (output/packname).write_bytes(data);names.append(packname)
names.sort()
meta['pack']=names[0];meta['packs']=names;meta['clips']=list(entries.values())
write=lambda name,obj:(output/name).write_text(json.dumps(obj,ensure_ascii=False,indent=2)+'\n')
write('index.json',index);write('credits.json',standalone);write('packed-credits.json',meta)
print(json.dumps({'oldTotal':old_total,'total':len(after),'added':sorted(added),'replaced':sorted(changed),'moved':move if moved_file else None,'packs':[(name,(output/name).stat().st_size) for name in names]},ensure_ascii=False,indent=2))
