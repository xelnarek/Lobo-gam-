"""Validate the exported prop set without loading Blender or an Editor."""
import json
from pathlib import Path
import struct

root=Path(__file__).resolve().parents[2]/'Assets/Resources'
data=(root/'AdventureCC0/Evidence.glb').read_bytes()
assert data[:4]==b'glTF' and len(data)<800*1024
n=struct.unpack_from('<I',data,12)[0]
model=json.loads(data[20:20+n])
atlas=(root/'AdventureMaterials/Evidence.png').read_bytes()
assert struct.unpack_from('>II',atlas,16)==(2048,1024)
assert not model.get('images') and not model.get('animations')
expected={'ShoppingList':0,'Receipt':6,'Tape':7,'Scarf':8,'BreadBag':9,
          'CoffeeSeal':10,'Coin':11,'Fuse':15}
expected.update({'Notice'+str(i):i for i in range(1,6)})
expected.update({'Ration'+str(i):11+i for i in range(1,4)})
assert len(model['nodes'])==len(expected)
total=0
for node in model['nodes']:
    name=node['name']
    tile=expected.pop(name)
    mesh,=model['meshes'][node['mesh']]['primitives']
    tris=model['accessors'][mesh['indices']]['count']//3
    assert 20<tris<3400,name
    total+=tris
    def floats(attribute,fmt):
        a=model['accessors'][mesh['attributes'][attribute]]
        view=model['bufferViews'][a['bufferView']]
        assert a['componentType']==5126 and 'byteStride' not in view
        start=28+n+view.get('byteOffset',0)+a.get('byteOffset',0)
        return list(struct.iter_unpack(fmt,data[start:start+a['count']*struct.calcsize(fmt)]))
    normals=floats('NORMAL','<fff')
    uvs=floats('TEXCOORD_0','<ff')
    assert all(0<u<1 and 0<v<1 for u,v in uvs),name
    patch=[i for i,(u,v) in enumerate(uvs) if int(4*v)*4+int(4*u)==tile]
    assert len(patch)>=4,name
    if name.startswith('Notice') or name in ('ShoppingList','Receipt'):
        assert all(normals[i][1]>.8 for i in patch),name
        pos=floats('POSITION','<fff')
        # glTFast mirrors X on import. The left edge must carry the left side of the print.
        assert uvs[min(patch,key=lambda i:pos[i][0])][0]>uvs[max(patch,key=lambda i:pos[i][0])][0]
    if name=='ShoppingList':
        reverse=[i for i,(u,v) in enumerate(uvs) if u>.75 and v>.79]
        assert len(reverse)>=4 and all(normals[i][1]<-.8 for i in reverse)
        assert uvs[min(reverse,key=lambda i:pos[i][0])][0]>uvs[max(reverse,key=lambda i:pos[i][0])][0]
        assert uvs[min(reverse,key=lambda i:pos[i][2])][1]<uvs[max(reverse,key=lambda i:pos[i][2])][1]
assert total<21000 and not expected
print(len(model['nodes']),'single-draw meshes,',total,'triangles, 2048 × 1024 atlas')
