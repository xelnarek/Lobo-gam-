"""Blender 4.3. Fit separate facial geometry to the existing GLB rigs in bind space.
Run from repo root. Leave all source meshes, skin weights and animation clips intact.
"""
import json, struct, os, bpy, bmesh, numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
root='Unity/Assets/Resources/AdventureCC0/'
# Left/right eye landmarks on a 260 px, 395 mm (normalized to 1.76 m)
# orthographic portrait, camera centre 177 mm below the highest vertex.
landmarks={
    'Michal':(103,156,104,104),'Bombel':(99,161,115,115),'Sasiad':(101,158,121,121),
    'Piotr':(108,150,102,102),'Joanna':(109,158,158,161),
    'Halina':(104,156,164,164),'Dozorca':(109,151,126,126),
    'Sprzedawczyni':(105,151,136,129),'Tesciowa':(102,151,106,108)
}
palette=[]
for label,color in [('Iris',(.025,.046,.054)),('Pearl',(.82,.77,.66)),('Umber',(.092,.04,.027)),('Lip',(.245,.085,.064))]:
    mat=bpy.data.materials.new(label)
    mat.diffuse_color=(*color,1)
    mat.roughness=.38 if label=='Iris' else .74
    palette.append(mat)

def generate(name,eyes):
    binary=open(root+name+'.glb','rb').read()
    size=struct.unpack_from('<I',binary,12)[0]
    doc=json.loads(binary[20:20+size])
    def values(idx):
        acc=doc['accessors'][idx]
        view=doc['bufferViews'][acc['bufferView']]
        cols={'MAT4':16,'VEC3':3,'SCALAR':1}[acc['type']]
        offset=28+size+view.get('byteOffset',0)+acc.get('byteOffset',0)
        return np.frombuffer(binary,{5126:'<f4',5123:'<u2',5125:'<u4'}[acc['componentType']],acc['count']*cols,offset).reshape(-1,cols)
    idx=next((i for i,m in enumerate(doc['meshes']) if 'Head' in m['name']),0)
    node=next(x for x in doc['nodes'] if x.get('mesh')==idx)
    skin=doc['skins'][node['skin']]
    head=next(i for i,j in enumerate(skin['joints']) if doc['nodes'][j]['name']=='Head')
    bind=Matrix(values(skin['inverseBindMatrices'])[head].reshape(4,4).T.tolist())
    block=name in ('Michal','Sasiad','Bombel')
    # Model vertex coordinates -> glTF Y-up, +Z in front.
    turn=Matrix.Rotation(-np.pi/2,4,'X') if block else Matrix.Identity(4)
    points,faces=[],[]
    for p in doc['meshes'][idx]['primitives']:
        triangles=values(p['indices']).reshape(-1,3)
        coords=values(p['attributes']['POSITION'])
        faces.extend((triangles+len(points)).tolist())
        points.extend((coords @ np.array(turn)[:3,:3].T).tolist())
    tree=BVHTree.FromPolygons(points,faces,all_triangles=True)
    top=max(p[1] for p in points)
    px=top/1.76*.395/260
    bm=bmesh.new()
    def oval(u,v,w,h,depth,tint,raise_by=0,tilt=0):
        pos=Vector(((u-130)*px,top-(v-13.5)*px,top))
        # Eye sockets on the scanned meshes contain open triangles. Take the
        # nearest facial surface across the patch instead of hitting the skull.
        depths=[]
        for i in (-3,0,3):
            for j in (-3,0,3):
                ray=tree.ray_cast(pos+Vector((i*px,j*px,0)),Vector((0,0,-1)))[0]
                if ray is not None: depths.append(ray.z)
        hit=pos.copy()
        hit.z=float(np.percentile(depths,80))+(raise_by+(0 if block else 1.1))*px
        matrix=Matrix.Translation(hit) @ Matrix.Rotation(tilt,4,'Z') @ Matrix.Diagonal((px*w,px*h,px*depth,1))
        verts=bmesh.ops.create_uvsphere(bm,u_segments=8,v_segments=5,radius=1,matrix=matrix)['verts']
        for f in {f for vtx in verts for f in vtx.link_faces}:
            f.material_index=tint
            f.smooth=True
    for side,x,y in [(-1,eyes[0],eyes[2]),(1,eyes[1],eyes[3])]:
        r=1.28 if block else 1
        oval(x,y,10*r,4.7*r,6.6*r,1,-2*r)
        oval(x,y,4.9*r,4.9*r,3.8*r,0,2.4*r)
        oval(x-1.6*r,y-1.4*r,1.34*r,1.34*r,1.35*r,1,6*r)
        if name not in ('Bombel','Sasiad'):
            oval(x,y-10,11*r,1.7*r,4,2,-1,-side*.12)
    if block:
        y=146 if name=='Michal' else 150 if name=='Bombel' else 151
        for sign in [-1,1]:
            oval(130+sign*7,y,9,1.7,3,2,0,sign*.15)
        oval(130,y+3,10,1.8,2,3)
        if name=='Bombel':
            for sign in [-1,1]: oval(130+sign*11,y-6,13,4,6,2,0,-sign*.26)
    bm.transform(Matrix.Rotation(np.pi/2,4,'X') @ bind @ turn.inverted())
    bm.normal_update()
    mesh=bpy.data.meshes.new(name)
    for m in palette: mesh.materials.append(m)
    bm.to_mesh(mesh)
    bm.free()
    bpy.context.collection.objects.link(bpy.data.objects.new(name,mesh))

for name,eyes in landmarks.items(): generate(name,eyes)
bpy.ops.export_scene.gltf(filepath=os.path.abspath(root+'Portraits.glb'),export_animations=False,export_yup=True)
