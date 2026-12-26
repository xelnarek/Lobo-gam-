"""Blender 4.3: generate rig-local costume and facial details from LOBO rest poses.
Run in repository root. Part names identify their mount in AdventureModelMotion.
"""
import bpy,bmesh,json,struct,numpy as np,os
from mathutils import Matrix,Vector
from math import sin,cos,pi
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
root='Unity/Assets/Resources/AdventureCC0/'
def actor(name,joint):
    global bm,bind,tree
    f=open(root+name+'.glb','rb').read()
    size=struct.unpack_from('<I',f,12)[0]
    doc=json.loads(f[20:20+size])
    def read(i,n):
        a=doc['accessors'][i];v=doc['bufferViews'][a['bufferView']]
        return np.frombuffer(f,{5126:'<f4',5123:'<u2',5125:'<u4'}[a['componentType']],a['count']*n,
          offset=28+size+v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
    skin=doc['skins'][0]
    k=[doc['nodes'][i]['name'] for i in skin['joints']].index(joint)
    bind=Matrix.Rotation(pi/2,4,'X') @ Matrix(read(skin['inverseBindMatrices'],16)[k].reshape(4,4).T.tolist())
    p=doc['meshes'][0]['primitives'][0]
    tree=BVHTree.FromPolygons(read(p['attributes']['POSITION'],3).tolist(),read(p['indices'],1).reshape(-1,3).tolist(),all_triangles=True)
    bm=bmesh.new()
def finish(name):
    bm.transform(bind);bm.normal_update()
    mesh=bpy.data.meshes.new(name)
    for m in palette: mesh.materials.append(m)
    bm.to_mesh(mesh);bm.free()
    bpy.context.collection.objects.link(bpy.data.objects.new(name,mesh))
def dot(p,r,tint,angle=0):
    m=Matrix.Translation(p) @ Matrix.Rotation(angle,4,'Y') @ Matrix.Diagonal((*r,1))
    verts=bmesh.ops.create_uvsphere(bm,u_segments=12,v_segments=8,radius=1,matrix=m)['verts']
    for f in {f for v in verts for f in v.link_faces}:f.material_index=tint;f.smooth=True
def strip(rows,tint):
    rings=[[bm.verts.new(p) for p in row] for row in rows]
    for j,(a,b) in enumerate(zip(rings,rings[1:])):
        for i in range(len(a)):
            f=bm.faces.new((a[i-1],a[i],b[i],b[i-1]))
            f.smooth=True;f.material_index=tint(j,i) if callable(tint) else tint
def surface(x,y):
    return tree.ray_cast(Vector((x,y,1)),Vector((0,0,-1)))[0].z
palette=[]
for label,color,metal,rough in [
    ('Petrol',(.012,.19,.235),0,.76),('Indigo',(.009,.02,.055),0,.9),
    ('Lagoon',(.044,.44,.47),0,.69),('Sterling',(.68,.72,.74),.78,.27),
    ('Coffee',(.039,.015,.01),0,.29),('Amber',(.32,.123,.02),0,.28),
    ('Pupil',(.005,.003,.003),0,.21),('Glint',(.96,.91,.74),0,.18),
    ('Sable',(.42,.19,.047),0,.87)]:
    mat=bpy.data.materials.new(label);mat.diffuse_color=(*color,1);mat.metallic=metal
    mat.roughness=rough;mat.use_backface_culling=False;palette.append(mat)
actor('Joanna','Spine02')
# Bias-cut cowl, dark lining and a narrow woven selvedge.
def weave(i,j):
    t=j/12;a=2*pi*(i/56+t*.046)
    radius=.087+.079*t+.003*sin(5*a+11*t)+.005*sin(21*t)
    return (radius*sin(a),1.326-.087*t-.062*t*max(0,cos(a))+.008*sin(a*3+4*t),
            -.029+(.101+.071*t+.005*cos(21*t))*cos(a))
strip([[weave(i,j) for i in range(56)] for j in range(13)],
      lambda j,i:2 if j in (1,10) else 0 if (i+j//2)%7 in (0,1,2) else 1)
finish('AsiaCowl')
actor('Piotr','Spine02')
# Flattened alternating silver links draped across the T-shirt.
def chain(t):
    x=.104*sin(t)
    y=1.439-.084*max(0,cos(t))**1.5
    z=-.014+.103*cos(t)
    if cos(t)>.09:z=max(z,surface(x,y)+.005)
    return Vector((x,y,z))
for i in range(68):
    t=i*2*pi/68
    v=chain(t);u=(chain(t+.035)-chain(t-.035)).normalized()
    w=u.cross(Vector((0,1,0))).normalized()
    n=w.cross(u)
    axis=(n+w*(1 if i%2 else -1)).normalized()
    normal=u.cross(axis)
    def link(j,k):
        a=j*2*pi/10;b=k*pi/2
        return v+u*(.0066*cos(a))+axis*(.0038*sin(a))+.0015*(cos(b)*(u*cos(a)+axis*sin(a))+sin(b)*normal)
    strip([[link(j,k) for k in range(4)] for j in range(11)],3)
finish('PiotrChain')
actor('Kluska','head')
for sign in (-1,1):
    x=.044*sign;y=.641;z=surface(x,y)
    def eye(dx,dy,dz,r,c):
        dot((x+sign*dx,y+dy,z+dz),r,c,sign*.28)
    eye(0,0,-.002,(.012,.0088,.009),4)
    eye(0,0,.004,(.0076,.007,.0048),5)
    eye(0,.0003,.007,(.0048,.0052,.003),6)
    eye(-.003,.0034,.0095,(.0016,)*3,7)
    for i in range(5):
        u=(.035+i*.004)*sign;v=.658+.004*sin(i*.88)
        dot((u,v,surface(u,v)-.0018),(.005,.005,.0046),8,sign*.3)
dot((0,.603,.560),(.023,.014,.009),4)
for sign in (-1,1):dot((.011*sign,.604,.567),(.005,.0035,.002),6)
finish('KluskaEyes')
bpy.ops.export_scene.gltf(filepath=os.path.abspath(root+'CastDetails.glb'),export_animations=False)
