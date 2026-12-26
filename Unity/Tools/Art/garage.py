"""Original LOBO set. Run from repository root with Blender 4.3 -b -t 4 -P Unity/Tools/Art/garage.py."""
import bpy, bmesh, math, random, os
from mathutils import Matrix, Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = random.Random(217)
palette = {
    'oak': ('804a2a',0), 'box':('ba854b',0), 'paper':('e4d3a9',0),
    'tyre':('21222a',0), 'iron':('425464',.56), 'zinc':('adb5ab',.68),
    'enamel':('147475',.24), 'red':('a33323',.2), 'brass':('e18b3b',.48),
    'glass':('337949',.15), 'lemon':('efc862',0)
}
mats = {}
for k,(c,metal) in palette.items():
    m=bpy.data.materials.new(k)
    m.diffuse_color=tuple((int(c[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
    m.metallic=metal
    m.roughness=.38 if metal else .71
    mats[k]=m

# Unity XYZ to Blender. The GLTF importer converts handedness by mirroring X.
def point(x,y,z):
    return Vector((-x,-z,y))

def begin():
    global bm, slots
    bm=bmesh.new()
    slots=[]

def part(c,p,d,kind='box',rot=0,n=12):
    mat=mats[c]
    if mat not in slots: slots.append(mat)
    if kind=='box':
        v=bmesh.ops.create_cube(bm,size=1)['verts']
    else:
        v=bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=.5,radius2=.5,depth=1)['verts']
    matx=Matrix.Translation(point(*p)) @ Matrix.Rotation(rot,4,'Y') @ Matrix.Diagonal((d[0],d[2],d[1],1))
    bmesh.ops.transform(bm,verts=v,matrix=matx)
    for f in {f for u in v for f in u.link_faces}:
        f.material_index=slots.index(mat)
        f.smooth=kind!='box' and len(f.verts)==4

def cyl(c,x,y,z,r,h,n=10):
    part(c,(x,y,z),(r,h,r),'cyl',n=n)

def tube(c,a,b,r,n=7):
    start,end=point(*a),point(*b)
    delta=end-start
    if mats[c] not in slots: slots.append(mats[c])
    matx=Matrix.Translation((start+end)*.5) @ delta.to_track_quat('Z','Y').to_matrix().to_4x4()
    v=bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r,depth=delta.length,matrix=matx)['verts']
    for f in {f for u in v for f in u.link_faces}: f.material_index=slots.index(mats[c])

def finish(name,bevel=0):
    mesh=bpy.data.meshes.new(name)
    for mat in slots: mesh.materials.append(mat)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    if bevel:
        mod=obj.modifiers.new('Rolled edges','BEVEL')
        mod.width=bevel
        mod.segments=1
        mod.limit_method='ANGLE'
        mod.angle_limit=.78

def carton(x,y,z,w,h,d):
    part('box',(x,y+h/2,z),(w,h,d))
    part('oak',(x,y+h/2,z-d*.5-.002),(.065,h,.004))
    part('paper',(x+w*.25,y+h*.54,z-d*.5-.004),(.115,.065,.005),rot=rng.uniform(-.17,.17))
    part('oak',(x,y+h+.002,z),(.066,.004,d))

begin()
for x in [-2.49,2.38]:
    for s in [-.59,.59]:
        for z in [1.32,2.14]:
            part('iron',(x+s,1.58,z),(.046,3.16,.045))
    for j in range(5):
        h=.19+.62*j
        part('oak',(x,h-.035,1.73),(1.29,.07,.87))
        if (j==1 and x<0) or j==3:
            for i in range(6):
                a=x-.49+i*.19
                r=rng.uniform(.22,.40)
                cyl(rng.choice(['enamel','red','iron','glass']),a,h+r*.5,1.49,.167,r)
                cyl('paper',a,h+r*.47,1.49,.17,.086)
                cyl('zinc',a,h+r,1.49,.176,.027)
        elif j==2:
            for i in range(4):
                a=x-.43+i*.28
                part('tyre',(a,h+.18,1.61),(.25,.36,.48))
                part('brass',(a,h+.23,1.36),(.146,.075,.026))
                part('zinc',(a,h+.1,1.36),(.1,.025,.048))
        else:
            for a in [x-.29,x+.29]: carton(a,h,1.65,.54,rng.uniform(.29,.57),.48)
for side in [-1,1]:
    for i in range(4):
        x,z=2.44*side,.61
        y=.11+i*.224
        cyl('tyre',x,y,z,.82,.215,20)
        for t in [-.06,.06]: cyl('iron',x,y+t,z,.825,.015,20)
        cyl('zinc',x,y+.108,z,.44,.017,16)
    for i in range(3): carton(2.62*side,i*.39,-.32,.68,.39,.66)
    for i in range(4):
        tube('iron',(2.98*side,0,.03+i*.14),(2.81*side,2.51+.18*i,.2+i*.14),.052)
part('oak',(-.08,2.71,2.03),(3.45,.09,.48))
for i in range(6): carton(-1.45+i*.54,2.76,2.02,.52,rng.uniform(.26,.55),.45)
# Ladder, spare fan belt and a wall of odd-sized spanners.
for x in [1.35,1.7]: tube('zinc',(x,0,1.07),(x,2.94,1.83),.036)
for i in range(9):
    y=.22+i*.3
    tube('iron',(1.35,y,1.07+y*.259),(1.7,y,1.07+y*.259),.023)
for i in range(4):
    x=.79+i*.145
    tube('zinc',(x,1.74,2.2),(x,2.21-.05*i,2.2),.019)
    for s in [-1,1]: tube('zinc',(x,1.74,2.2),(x+s*.046,1.68,2.2),.014)
for i in range(4):
    carton(-1.21,.23*i,1.76,.66,.223,.48)
for x in [-.4,.16,.71]:
    cyl('red',x,.26,1.73,.45,.52)
    cyl('zinc',x,.51,1.73,.46,.04)
finish('Storage')
begin()
# Bakelite canister, chrome seams, hose, wheels, cord and open motor well.
for i in [-1,1]:
    for j in [-1,1]:
        tube('tyre',(.117*i,.05,.083*j),(.152*i,.05,.083*j),.049,12)
for c,h,r,w in [('iron',.088,.34,.048),('enamel',.193,.335,.175),('zinc',.29,.35,.024),
                ('enamel',.317,.321,.035),('tyre',.339,.26,.014),('brass',.35,.20,.012),('tyre',.358,.18,.01)]:
    cyl(c,0,h,0,r,w,24)
for i in [-1,1]:
    part('brass',(.15*i,.252,-.06),(.033,.098,.047))
tube('zinc',(0,.17,-.135),(0,.17,-.225),.06,16)
def hose(i):
    t=i/22
    return (.46*t,.17-.49*t+.11*math.sin(6.28*t),-.22-.115*math.sin(3.14*t))
for i in range(22): tube('tyre' if i%2 else 'iron',hose(i),hose(i+1),.039,9)
tube('zinc',hose(22),(.6,-.65,-.136),.031)
part('tyre',(.6,-.665,-.136),(.28,.067,.117))
finish('Vacuum')
begin()
for c,y,r,h in [('iron',.025,.136,.05),('brass',.09,.125,.095),('zinc',.148,.15,.035),('iron',.18,.09,.034),('brass',.21,.03,.044)]:
    cyl(c,0,y,0,r,h,12)
for i in range(14):
    a=math.tau*i/14
    cyl('red',.061*math.cos(a),.09,.061*math.sin(a),.022,.08,6)
finish('Motor')
begin()
for c,y,r,h in [('glass',.076,.077,.152),('lemon',.075,.079,.077),('glass',.157,.061,.024),
                ('glass',.186,.032,.048),('red',.213,.037,.023)]:
    cyl(c,0,y,0,r,h,12)
finish('Kaktus',.002)
bpy.ops.export_scene.gltf(filepath=os.path.abspath('Unity/Assets/Resources/AdventureCC0/GarageSet.glb'),
                          export_apply=True,export_animations=False,export_yup=True)
