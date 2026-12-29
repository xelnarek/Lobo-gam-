"""Asset-only validation: metre scale, triangle and transfer budgets, material completeness."""
import json,struct
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[2]/'Assets/Resources'
b=(root/'AdventureCC0/KryptaProps.glb').read_bytes()
assert b[:4]==b'glTF' and len(b)<800*1024
n=struct.unpack_from('<I',b,12)[0];model=json.loads(b[20:20+n])
expected={'KryptaHatch':(3.2,2.6,.4),'KryptaIntercom':(.46,.72,.24),'KryptaCabinet':(4.2,2.25,1.2),'KryptaRelay':(.6,.5,.34),
          'KryptaRack':(.86,2.25,.84),'KryptaTable':(3.45,.85,1.7),'KryptaPhone':(.45,.32,.34)}
total=0
for node in model['nodes']:
    name=node['name'];sizes=expected.pop(name)
    prim=model['meshes'][node['mesh']]['primitives']
    assert len(prim)>=3
    for p in prim:assert 'material' in p and 'NORMAL' in p['attributes']
    total+=sum(model['accessors'][p['indices']]['count']//3 for p in prim)
    for i,limit in enumerate(sizes):
        maximum=max(model['accessors'][p['attributes']['POSITION']]['max'][i] for p in prim)
        minimum=min(model['accessors'][p['attributes']['POSITION']]['min'][i] for p in prim)
        assert .05<maximum-minimum<=limit+.001,(name,i,maximum-minimum,limit)
assert not expected and total<18000 and not model.get('animations')
for name in ['KryptaConcrete','KryptaFloor']:
    im=Image.open(root/'AdventureMaterials'/f'{name}.jpg');assert im.size==(1024,1024)
print(f'7 props, {total} triangles, {len(b)} bytes, two 1024 px surfaces, all dimensions verified')
