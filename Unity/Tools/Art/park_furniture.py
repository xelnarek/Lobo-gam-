"""Original estate retail frontage and park furniture in real metre scale.
Run from repo root: blender -b -t 3 -P Unity/Tools/Art/park_furniture.py
No external assets or textures. Existing Unity hitboxes are intentionally untouched.
"""
import bpy
import bmesh
import math
import os
import numpy as np
from mathutils import Vector, Matrix

bpy.ops.wm.read_factory_settings(use_empty=True)
MATS={}
def material(name,col,metal=0,rough=.7):
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple(c**2.2 for c in col)+(1,)
    m.metallic=metal;m.roughness=rough
    MATS[name]=m
    return m

for row in [
    ('ShopAluminium',(.47,.52,.56),.48,.46),
    ('ShopDarkSeal',(.16,.18,.19),.04,.78),
    ('ShopRed',(.67,.14,.08),.02,.52),
    ('ShopCream',(.79,.74,.58),.02,.74),
    ('ShopGlass',(.23,.36,.45),.02,.35),
    ('PlayBlue',(.24,.48,.62),.03,.49),
    ('PlayOrange',(.86,.43,.13),.02,.55),
    ('PlayCream',(.94,.78,.34),0,.62),
    ('PlaySteel',(.47,.50,.53),.52,.47),
    ('PlayDark',(.18,.22,.23),.02,.77),
    ('PlayRubber',(.16,.17,.18),0,.84),
    ('FountainStone',(.47,.49,.43),0,.86),
    ('FountainInset',(.32,.35,.32),0,.88),
    ('FountainBrass',(.53,.43,.25),.56,.52),
    ('ParkWater',(.23,.43,.45),.07,.26),
    ('FountainStream',(.60,.76,.80),.025,.28),
    ('ToyEye',(.075,.085,.09),0,.45),
]:
    material(*row)

def point(p):
    x,y,z=p
    return Vector((-x,-z,y))

class Model:
    def __init__(self):self.bm=bmesh.new();self.slots=[]
    def mat(self,name):
        m=MATS[name]
        if m not in self.slots:self.slots.append(m)
        return self.slots.index(m)
    def faces(self,verts,faces,mat,smooth=False,uv=None):
        v=[self.bm.verts.new(point(p)) for p in verts]
        idx=self.mat(mat);layer=self.bm.loops.layers.uv.verify() if uv is not None else None
        for f in faces:
            face=self.bm.faces.new([v[i] for i in f]);face.material_index=idx;face.smooth=smooth
            if layer:
                for loop,j in zip(face.loops,f):loop[layer].uv=uv[j]
        return v
    def box(self,m,p,d,rot=0):
        v=bmesh.ops.create_cube(self.bm,size=1)['verts']
        trans=Matrix.Translation(point(p))@Matrix.Rotation(rot,4,'Z')@Matrix.Diagonal((d[0],d[2],d[1],1))
        bmesh.ops.transform(self.bm,verts=v,matrix=trans);idx=self.mat(m)
        for f in {f for u in v for f in u.link_faces}:f.material_index=idx
    def pipe(self,m,a,b,r,n=10):
        a,b=point(a),point(b);delta=b-a
        trans=Matrix.Translation((a+b)*.5)@delta.to_track_quat('Z','Y').to_matrix().to_4x4()
        v=bmesh.ops.create_cone(self.bm,cap_ends=True,segments=n,radius1=r,radius2=r,depth=delta.length,matrix=trans)['verts']
        idx=self.mat(m)
        for f in {f for u in v for f in u.link_faces}:f.material_index=idx;f.smooth=len(f.verts)==4
    def rings(self,mat,rings,smooth=True,closed=True):
        n=len(rings[0]);count=len(rings);faces=[]
        for i in range(count-1):
            for j in range(n):faces.append((i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n))
        if closed:faces += [tuple(reversed(range(n))),tuple((count-1)*n+i for i in range(n))]
        self.faces([p for ring in rings for p in ring],faces,mat,smooth)
    def sweep(self,mat,coords,r,n=8):
        pts=[Vector(p) for p in coords];rings=[]
        for i,p in enumerate(pts):
            t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            a=t.cross(Vector((0,1,0)))
            if a.length<.05:a=t.cross(Vector((0,0,1)))
            a.normalize();b=t.cross(a).normalized()
            rings.append([tuple(p+r*(math.cos(k*math.tau/n)*a+math.sin(k*math.tau/n)*b)) for k in range(n)])
        self.rings(mat,rings)
    def ellipsoid(self,m,p,d,segments=12,rings=8):
        v=bmesh.ops.create_uvsphere(self.bm,u_segments=segments,v_segments=rings,radius=.5)['verts']
        trans=Matrix.Translation(point(p))@Matrix.Diagonal((d[0],d[2],d[1],1))
        bmesh.ops.transform(self.bm,verts=v,matrix=trans);idx=self.mat(m)
        for f in {f for u in v for f in u.link_faces}:f.material_index=idx;f.smooth=True
    def lathe(self,m,profile,n=40):
        self.rings(m,[[(r*math.cos(j*math.tau/n),y,r*math.sin(j*math.tau/n)) for j in range(n)] for r,y in profile],True,False)
        # closed radial profile has first=last; avoid duplicated open seam with weld.
    def disk(self,m,y,r,n=44):
        # UV mapped circular surface; no physics or transparent depth sorting.
        v=[(0,y,0)]+[(r*math.cos(a*math.tau/n),y,r*math.sin(a*math.tau/n)) for a in range(n)]
        uv=[(.5,.5)]+[(.5+.5*math.cos(a*math.tau/n),.5+.5*math.sin(a*math.tau/n)) for a in range(n)]
        self.faces(v,[(0,1+(i+1)%n,1+i) for i in range(n)],m,False,uv)
    def finish(self,name):
        bmesh.ops.remove_doubles(self.bm,verts=list(self.bm.verts),dist=.000001)
        bmesh.ops.recalc_face_normals(self.bm,faces=list(self.bm.faces)); self.bm.normal_update()
        # recalc normals can arbitrarily flip disconnected flat glass quads.
        # The retail front faces Blender +Y (glTF -Z), so enforce that once
        # after recalc before exporting to the single-sided Unity shader.
        if 'ShopGlass' in [m.name for m in self.slots]:
            idx=next(i for i,m in enumerate(self.slots) if m.name=='ShopGlass')
            outward=[f for f in self.bm.faces if f.material_index==idx and f.normal.y<0]
            if outward:bmesh.ops.reverse_faces(self.bm,faces=outward);self.bm.normal_update()
        # A tangent basis is needed on the water disk even though its ripple
        # material is assigned by Unity after import. Give the otherwise flat-
        # shaded faces valid projected coordinates too, then triangulate.
        uv=self.bm.loops.layers.uv.active
        if uv is not None:
            for face in self.bm.faces:
                coords=[tuple(loop[uv].uv) for loop in face.loops]
                if len(set(coords))>1:continue
                axis=max(range(3),key=lambda j:abs(face.normal[j]))
                axes=[i for i in range(3) if i!=axis]
                for loop in face.loops:loop[uv].uv=(loop.vert.co[axes[0]],loop.vert.co[axes[1]])
            bmesh.ops.triangulate(self.bm,faces=list(self.bm.faces))
        mesh=bpy.data.meshes.new(name)
        for m in self.slots:mesh.materials.append(m)
        self.bm.to_mesh(mesh);self.bm.free()
        obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
        return obj

# A little scene painted in the shop's opaque warm window, not a photograph.
# Products are deliberately anonymous, in silhouette above shadowed shelves.
def shop_texture():
    W,H=256,128
    y,x=np.indices((H,W));u=x/(W-1);v=y/(H-1)
    rng=np.random.default_rng(118)
    # Bottom shadow and warm light under the ceiling; built-in glass tint.
    glow=np.exp(-((u-.39)/.64)**2)*(.30+.48*v)
    a=np.stack([.15+.43*glow,.17+.30*glow,.17+.13*glow],axis=-1).astype(np.float32)
    def rect(x0,y0,x1,y1,color):a[max(y0,0):min(y1,H),max(x0,0):min(x1,W)]=color
    for z in range(3):
        shelf=17+z*28
        # Horizontal back wall and shelf thickness, slight varied perspective.
        rect(0,shelf-3,W,shelf+1,(.13,.14,.135))
        rect(0,shelf+1,W,shelf+3,(.29,.245,.17))
        for xx in range(8,W-10,15):
            width=int(rng.integers(8,13));height=int(rng.integers(10,21))
            color=np.array([.30,.27,.15])+rng.uniform(-.10,.13,3)
            if (xx+z)%4==0:color=np.array([.45,.21,.16])
            rect(xx,shelf+3,xx+width,shelf+3+height,color)
            rect(xx+2,shelf+5,xx+width-1,shelf+9,np.clip(color+.095,0,1))
            rect(xx,shelf+3+height-2,xx+width,shelf+3+height,np.clip(color+.07,0,1))
    rect(5,104,W-6,109,(.35,.31,.16))
    rect(10,111,W-11,114,(.72,.60,.34))
    # Reflected night sky, oblique glass gleam. A dark inner surround frames the display.
    reflect=np.exp(-((u+.32*v-.45)/.055)**2)*.10+np.exp(-((u+.31*v-.90)/.035)**2)*.08
    a+=reflect[:,:,None]*np.array([.55,.91,1.15])
    a*=np.minimum(1,np.minimum.reduce([u*12,(1-u)*12,v*12,(1-v)*12])+.36)[:,:,None]
    a+=rng.uniform(-.018,.018,(H,W,1))
    # Image linear floats: convert the intended sRGB palette to linear.
    rgba=np.ones((H,W,4),dtype=np.float32);rgba[:,:,:3]=np.clip(a,0,1)**2.2
    im=bpy.data.images.new('LOBO / sklep, oryginalna witryna',W,H,alpha=False)
    im.pixels.foreach_set(rgba.ravel());im.pack()
    # Unity's WebGL glTF material has rendered this textured slot white.
    # Keep one original PNG, directly bound by the runtime Unity shader;
    # no duplicate texture payload in the imported GLB.
    path=os.path.abspath('Unity/Assets/Resources/AdventureMaterials/ShopGlass.png')
    with open(path,'wb') as f:f.write(im.packed_file.data)
    m=MATS['ShopGlass'];m.diffuse_color=(.048,.09,.13,1);m.roughness=.44;m.metallic=.03

def front_pane(model,x,y,w,h,depth=-.083):
    verts=[(x-w/2,y-h/2,depth),(x+w/2,y-h/2,depth),(x+w/2,y+h/2,depth),(x-w/2,y+h/2,depth)]
    model.faces(verts,[(3,2,1,0)],'ShopGlass',False,[(0,0),(1,0),(1,1),(0,1)])
    # Gasket in the inner frames, then brushed aluminium outer frame.
    for sign in (-1,1):
        model.box('ShopDarkSeal',(x+sign*(w/2+.011),y,depth-.008),(.025,h+.05,.028))
        model.box('ShopDarkSeal',(x,y+sign*(h/2+.011),depth-.008),(w+.05,.025,.028))
        model.box('ShopAluminium',(x+sign*(w/2+.038),y,depth-.015),(.055,h+.11,.055))
        model.box('ShopAluminium',(x,y+sign*(h/2+.038),depth-.015),(w+.11,.055,.055))

def storefront():
    m=Model()
    front_pane(m,.45,1.46,2.1,1.46)
    m.box('ShopAluminium',(.45,1.46,-.103),(.058,1.46,.065))
    # Door is shut and not a new interactable. Use existing decorative envelope.
    front_pane(m,-1.2,1.18,.85,2.11,-.086)
    m.box('ShopAluminium',(-1.2,1.27,-.128),(.85,.055,.07))
    for yy in (1.14,1.42):m.pipe('ShopAluminium',(-.87,yy,-.17),(-.87,yy,-.12),.012,8)
    m.pipe('ShopAluminium',(-.87,1.14,-.17),(-.87,1.42,-.17),.019,8)
    # Steel drip edge, cream fascia and recessed base.
    m.box('ShopAluminium',(0,3.10,-.09),(3.66,.08,.23))
    m.box('ShopRed',(0,2.44,-.095),(3.68,.065,.22))
    m.box('ShopCream',(.47,.63,-.082),(2.14,.11,.08))
    m.box('ShopDarkSeal',(.46,.20,-.075),(2.18,.21,.047))
    for xx in (-1.79,-.67,1.78):m.box('ShopCream',(xx,1.39,-.06),(.075,2.63,.085))
    # Thin pressed corner pieces and ventilation louvers below display.
    for k in range(4):m.box('ShopDarkSeal',(1.31,.25+k*.033,-.107),(.34,.012,.021))
    return m.finish('RetailFront')

def slide():
    m=Model()
    # Four round posts, pitched deck, slatted safety floor and railing.
    for x in (-.65,.65):
        for z in (-.38,.35):
            m.pipe('PlayBlue',(x,.02,z),(x,1.72,z),.063,10)
            m.pipe('PlayDark',(x,.015,z),(x,.08,z),.106,12)
        m.pipe('PlaySteel',(x,1.70,-.47),(x,1.70,.47),.035,10)
        m.pipe('PlaySteel',(x,1.70,-.47),(x,1.96,-.47),.030,10)
        m.pipe('PlaySteel',(x,1.70,.47),(x,1.94,.47),.030,10)
        m.pipe('PlayOrange',(x,1.96,-.47),(x,1.94,.47),.040,10)
        for z in (-.37,.31):m.ellipsoid('PlayCream',(x,1.73,z),(.14,.08,.14))
    for i in range(7):
        m.box('PlayBlue',(0,1.49,-.40+.14*i),(1.38,.115,.122))
    # Ladder rails and true rounded treads behind the tower.
    for x in (-.46,.46):
        m.pipe('PlayOrange',(x,.08,-.62),(x,1.46,-.47),.034,9)
        m.pipe('PlayOrange',(x,1.46,-.47),(x,1.94,-.47),.034,9)
    for i in range(6):
        y=.26+i*.222;z=-.62+.15*y/1.46
        m.pipe('PlaySteel',(-.43,y,z),(.43,y,z),.026,10)
    # One connected curved slide surface, with shaped channel rather than
    # a rotated metal cube. Cross section is a shallow U with rolled edges.
    curve=[(z,y) for z,y in ((.37,1.55),(.64,1.44),(.92,1.20),(1.20,.95),(1.48,.68),(1.76,.46),(2.05,.29),(2.33,.23),(2.57,.23))]
    rings=[]
    profile=[(-.51,.18),(-.50,.048),(-.46,0),(-.33,-.022),(0,-.038),(.33,-.022),(.46,0),(.50,.048),(.51,.18),
             (.53,.17),(.52,.018),(.48,-.035),(0,-.063),(-.48,-.035),(-.52,.018),(-.53,.17)]
    for z,y in curve:rings.append([(x,y+dy,z) for x,dy in profile])
    m.rings('PlaySteel',rings)
    for side in (-1,1):
        m.sweep('PlayOrange',[(side*.515,y+.18,z) for z,y in curve],.037,8)
    # Landing braces protect the flared bottom and stay in the original plan.
    for x in (-.42,.42):
        m.pipe('PlayBlue',(x,.03,2.30),(x,.24,2.30),.028,9)
    return m.finish('ParkSlide')

def rider():
    m=Model()
    # Sprężynowiec: moulded orange horse silhouette, seat, handles and coil.
    rings=[];stations=[(-.32,.56,.07,.09),(-.22,.55,.13,.14),(-.04,.56,.18,.15),(.16,.56,.14,.15),(.29,.57,.07,.09)]
    for z,y,rx,ry in stations:
        rings.append([(math.cos(j*math.tau/16)*rx,y+math.sin(j*math.tau/16)*ry,z) for j in range(16)])
    m.rings('PlayOrange',rings)
    # Raised toy neck/head and moulded rounded ears.
    m.ellipsoid('PlayOrange',(0,.72,.24),(.22,.38,.19))
    m.ellipsoid('PlayCream',(0,.84,.30),(.24,.22,.32))
    for side in (-1,1):
        m.ellipsoid('PlayOrange',(side*.075,.95,.25),(.065,.15,.07))
        m.ellipsoid('ToyEye',(side*.114,.87,.32),(.03,.033,.033),10,6)
    m.ellipsoid('PlayDark',(0,.69,-.075),(.30,.10,.29))
    m.pipe('PlaySteel',(-.21,.77,.24),(.21,.77,.24),.023)
    for side in (-1,1):
        m.pipe('PlayRubber',(side*.13,.77,.24),(side*.23,.77,.24),.026)
    m.pipe('PlaySteel',(-.22,.47,.12),(.22,.47,.12),.023)
    for side in (-1,1):m.pipe('PlayRubber',(side*.13,.47,.12),(side*.235,.47,.12),.026)
    pts=[]
    for i in range(56):
        t=i/55;a=t*math.tau*5
        pts.append((.087*math.cos(a),.09+.35*t,.087*math.sin(a)))
    m.sweep('PlaySteel',pts,.017,6)
    m.pipe('PlayDark',(0,.012,0),(0,.055,0),.14,16)
    return m.finish('ParkSpringRider')

def fountain():
    m=Model()
    # Actual hollow stone basin. The base is fluted, with a rounded rim and
    # interior descending to the flat water surface.
    profile=[(.82,.025),(.99,.06),(1.09,.13),(1.15,.22),(1.13,.55),(1.17,.62),(1.19,.67),(1.19,.75),
             (1.14,.79),(1.035,.79),(.99,.75),(.98,.68),(.96,.57),(.89,.46),(.82,.38),(.03,.34),
             (.03,.025),(.82,.025)]
    # Bring the new rim up to the exact old visible collider height.
    profile=[(r,y+.15*max(0,min(1,(y-.18)/.42))) for r,y in profile]
    m.lathe('FountainStone',profile,32)
    # Dark horizontal stone joints and recessed vertical seams around the bowl.
    for y,r in ((.15,1.087),(.682,1.135),(.796,1.184)):
        pts=[(r*math.cos(i*math.tau/40),y,r*math.sin(i*math.tau/40)) for i in range(41)]
        m.sweep('FountainInset',pts,.009,4)
    for i in range(16):
        a=i*math.tau/16
        m.pipe('FountainInset',(1.12*math.cos(a),.22,1.12*math.sin(a)),(1.13*math.cos(a),.68,1.13*math.sin(a)),.008,5)
    m.disk('ParkWater',.815,.989,32)
    # Sculpted octagonal central pillar and bronze nozzle.
    central=[(.39,.48),(.34,.59),(.29,.62),(.20,.75),(.16,.94),(.18,1.04),(.25,1.09),(.30,1.12),
             (.33,1.16),(.30,1.20),(.08,1.20),(.06,1.24),(.02,1.24),(.02,.48),(.39,.48)]
    m.lathe('FountainStone',[(r,y+.11) for r,y in central],20)
    m.pipe('FountainBrass',(0,1.29,0),(0,1.38,0),.046,16)
    m.pipe('FountainBrass',(0,1.35,0),(0,1.395,0),.064,16)
    # Small water streams from nozzle into shallow basin, slim curved and static;
    # dynamic ripples below are supplied by runtime material.
    for i in range(4):
        a=i*math.tau/4
        points=[(.65*t*math.cos(a),1.38+.10*math.sin(math.pi*t)-.565*t*t,.65*t*math.sin(a)) for t in (j/12 for j in range(13))]
        m.sweep('FountainStream',points,.008,5)
    # Blank brass repair-number plate; the existing clue prompt gives the number.
    m.box('FountainBrass',(0,.61,1.148),(.29,.16,.026))
    for xx in (-.113,.113):m.ellipsoid('FountainInset',(xx,.61,1.168),(.022,.022,.015),8,5)
    return m.finish('ParkFountain')

shop_texture()
models=[storefront(),slide(),rider(),fountain()]
output=os.path.abspath('Unity/Assets/Resources/AdventureCC0/ParkFurniture.glb')
bpy.ops.export_scene.gltf(filepath=output,export_yup=True,export_apply=True,export_animations=False,export_tangents=True)
for obj in models:
    mesh=obj.data;mesh.calc_loop_triangles()
    print(obj.name,len(mesh.vertices),'vertices',len(mesh.loop_triangles),'triangles',len(mesh.materials),'slots')
