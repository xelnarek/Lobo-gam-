"""Original low-cost Polish housing-estate vehicle models.

Generate from repository root with Blender 4.3:
  blender -b -t 4 -P Unity/Tools/Art/streetscape.py
Coordinates are in metres, following the estate's existing collider envelope.
Each vehicle is one static mesh, a few material groups, no new textures.
"""
import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

bpy.ops.wm.read_factory_settings(use_empty=True)
PALETTE = {
    # Paint is the only slot tinted at runtime.
    'StreetPaint': ((.27,.39,.45),.12,.42),
    'StreetGlass': ((.16,.22,.28),.05,.23),
    'StreetRubber': ((.13,.14,.15),0,.87),
    'StreetSteel': ((.50,.54,.56),.65,.43),
    'StreetTrim': ((.18,.19,.20),.12,.66),
    'StreetAmber': ((.73,.30,.055),.02,.37),
    'StreetRed': ((.49,.045,.02),.02,.35),
    'StreetIvory': ((.71,.70,.61),0,.52),
}
MATS={}
for name,(color,metal,rough) in PALETTE.items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple(c**2.2 for c in color)+(1,)
    m.metallic=metal
    m.roughness=rough
    MATS[name]=m

def pt(p):
    x,y,z=p
    return Vector((-x,-z,y))

class Model:
    def __init__(self):
        self.bm=bmesh.new()
        self.slots=[]
    def mat(self,n):
        if MATS[n] not in self.slots: self.slots.append(MATS[n])
        return self.slots.index(MATS[n])
    def faces(self,verts,faces,mat,smooth=False):
        v=[self.bm.verts.new(pt(p)) for p in verts]
        idx=self.mat(mat)
        for f in faces:
            face=self.bm.faces.new([v[i] for i in f])
            face.material_index=idx
            face.smooth=smooth
        return v
    def box(self,m,p,d,rot=0):
        v=bmesh.ops.create_cube(self.bm,size=1)['verts']
        trans=Matrix.Translation(pt(p)) @ Matrix.Rotation(rot,4,'Z') @ Matrix.Diagonal((d[0],d[2],d[1],1))
        bmesh.ops.transform(self.bm,verts=v,matrix=trans)
        idx=self.mat(m)
        for f in {f for u in v for f in u.link_faces}: f.material_index=idx
    def tube(self,m,a,b,r,n=10):
        a,b=pt(a),pt(b)
        delta=b-a
        trans=Matrix.Translation((a+b)*.5)@delta.to_track_quat('Z','Y').to_matrix().to_4x4()
        v=bmesh.ops.create_cone(self.bm,cap_ends=True,segments=n,radius1=r,radius2=r,depth=delta.length,matrix=trans)['verts']
        idx=self.mat(m)
        for f in {f for u in v for f in u.link_faces}:
            f.material_index=idx
            f.smooth=len(f.verts)==4
    def rings(self,mat,rings,smooth=True,closed=True):
        """Longitudinal/profile loft; recalc normals after closed volume built."""
        n=len(rings[0]); nring=len(rings)
        faces=[]
        for i in range(nring-1):
            for j in range(n): faces.append((i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n))
        if closed:
            faces += [tuple(reversed(range(n))),tuple((nring-1)*n+i for i in range(n))]
        self.faces([p for ring in rings for p in ring],faces,mat,smooth)
    def plate(self,m,corners,normal,offset=.003):
        # A slim closed pane laid on a surface; no alpha sorting, no z-fight.
        v=[Vector(p) for p in corners]; n=Vector(normal).normalized()
        a=[tuple(p+n*offset) for p in v]
        b=[tuple(p+n*(offset+.003)) for p in v]
        self.rings(m,[a,b],False)
    def finish(self,name):
        bmesh.ops.recalc_face_normals(self.bm,faces=list(self.bm.faces))
        mesh=bpy.data.meshes.new(name)
        for mat in self.slots:mesh.materials.append(mat)
        self.bm.normal_update(); self.bm.to_mesh(mesh); self.bm.free()
        obj=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(obj)
        return obj

def bilinear(q,u,v):
    # q order: lower-left, lower-right, upper-right, upper-left
    a,b,c,d=map(Vector,q)
    return tuple(a.lerp(b,u).lerp(d.lerp(c,u),v))

def window(model,q,normal,u0=.06,u1=.94,v0=.12,v1=.90):
    model.plate('StreetGlass',[bilinear(q,u,v) for u,v in [(u0,v0),(u1,v0),(u1,v1),(u0,v1)]],normal)

def rectangular_ring(w,y,zlo,zhi,chamfer=.06):
    # An eight-cornered x-z perimeter (no coincident faces).
    c=min(w*.2,(zhi-zlo)*.2,chamfer)
    return [(-w+c,y,zlo), (w-c,y,zlo),(w,y,zlo+c),(w,y,zhi-c),
            (w-c,y,zhi),(-w+c,y,zhi),(-w,y,zhi-c),(-w,y,zlo+c)]

def wheel(model,x,y,z,side,r=.29,width=.17):
    # Rounded shoulders, cylindrical tread and visible rim recess.
    def ring(ax,rr):
        return [(x+ax,y+rr*math.cos(a*math.tau/24),z+rr*math.sin(a*math.tau/24)) for a in range(24)]
    model.rings('StreetRubber',[ring(dx,rr) for dx,rr in
                 [(-width/2,.84*r),(-width*.40,.98*r),(-width*.22,r),
                  (width*.22,r),(width*.40,.98*r),(width/2,.84*r)]])
    # Wheel face outside the tyre wall; one brake/hub and five cast spokes.
    face=x+side*(width*.52)
    model.tube('StreetTrim',(face-side*.008,y,z),(face+side*.006,y,z),r*.64,20)
    model.tube('StreetSteel',(face+side*.004,y,z),(face+side*.014,y,z),r*.25,16)
    for i in range(5):
        a=i*math.tau/5
        a1=(face+side*.014,y+math.cos(a)*r*.23,z+math.sin(a)*r*.23)
        b1=(face+side*.014,y+math.cos(a)*r*.57,z+math.sin(a)*r*.57)
        model.tube('StreetSteel',a1,b1,r*.057,6)
    # Nut detail, visible at conversational distances.
    model.tube('StreetSteel',(face+side*.014,y,z),(face+side*.021,y,z),r*.10,6)

def car(name,w,length,height,van=False):
    m=Model(); wheel_z=length*.31; r=.29 if not van else .30; wy=r
    # Longitudinal lower shell with actual open wheel arches. Lower side
    # follows wheel radius + 3 cm; separate interior sill stays low.
    zs={-length*.5,-length*.475,-length*.45,-length*.12,0,length*.12,length*.45,length*.475,length*.5}
    for center in (-wheel_z,wheel_z):
        for off in (-.35,-.28,-.20,-.11,0,.11,.20,.28,.35):
            zs.add(center+off)
    rings=[]
    for z in sorted(zs):
        f=abs(z)/(length*.5)
        taper=1 if f<.77 else 1-.17*((f-.77)/.23)**2
        half=w*.5*taper
        top=(.95 if van else .91)-(.10 if van else .12)*max(0,(f-.64)/.36)**2
        dz=min(abs(z-wheel_z),abs(z+wheel_z))
        edge=max(.29,wy+math.sqrt(max(0,(r+.035)**2-dz*dz))) if dz<r+.035 else .29
        # The arch cutout extends across the outboard skin, not the inner underbody.
        cross=[(-half*.72,.25),(-half*.87,edge),(-half,edge+.025),(-half,top-.10),
               (-half*.91,top-.025),(-half*.70,top), (half*.70,top),
               (half*.91,top-.025),(half,top-.10),(half,edge+.025),(half*.87,edge),(half*.72,.25)]
        rings.append([(x,y,z) for x,y in cross])
    m.rings('StreetPaint',rings)
    # Sedan cabin with angled windshield, narrowing roof and rear glass.
    if not van:
        base_y=.875; roof_y=height-.045
        zrear=-length*.29; zfront=length*.26
        top_rear=-length*.18;top_front=length*.12
        lower=w*.435;upper=w*.35
        rl=(-lower,base_y,zrear); rr=(lower,base_y,zrear)
        fl=(-lower,base_y,zfront); fr=(lower,base_y,zfront)
        rlt=(-upper,roof_y,top_rear);rrt=(upper,roof_y,top_rear)
        flt=(-upper,roof_y,top_front);frt=(upper,roof_y,top_front)
        m.rings('StreetPaint',[[rl,rr,fr,fl],[rlt,rrt,frt,flt]],False)
        # Recessed-looking panes, real sloping planes and painted B-pillars.
        window(m,[fl,fr,frt,flt],(0,.35,1))
        window(m,[rr,rl,rlt,rrt],(0,.28,-1),.1,.90,.15,.86)
        for side in (-1,1):
            lower_rear=(side*lower,base_y,zrear);lower_front=(side*lower,base_y,zfront)
            toprear=(side*upper,roof_y,top_rear);topfront=(side*upper,roof_y,top_front)
            sideq=[lower_rear,lower_front,topfront,toprear]
            window(m,sideq,(side,.23,0),.065,.47,.12,.87)
            window(m,sideq,(side,.23,0),.52,.94,.12,.87)
        # Thin rounded roof cap, leaving visible frame under the lip.
        m.rings('StreetPaint',[rectangular_ring(upper*.98,roof_y,top_rear,top_front,.10),
                              rectangular_ring(upper*.89,height-.012,top_rear+.07,top_front-.06,.10)])
    else:
        # Rounded cargo box with rear doors and separate short front cabin.
        base_y=.89; roof=height-.025
        cargo_half=w*.473; zrear=-length*.46; zfront=length*.14
        m.rings('StreetPaint',[rectangular_ring(cargo_half*.97,base_y,zrear,zfront,.055),
            rectangular_ring(cargo_half,base_y+.11,zrear,zfront,.065),
            rectangular_ring(cargo_half,roof-.09,zrear,zfront,.065),
            rectangular_ring(cargo_half*.92,roof,zrear+.045,zfront-.045,.07)])
        # Front passenger cab shares roof but slopes down toward the bonnet.
        lower=w*.436;upper=w*.38; cb=length*.47; cf=length*.33; back=zfront-.035
        r0=(-lower,base_y,back); r1=(lower,base_y,back); f0=(-lower,base_y,cb); f1=(lower,base_y,cb)
        tr0=(-upper,roof-.02,back);tr1=(upper,roof-.02,back); tf0=(-upper,roof-.12,cf);tf1=(upper,roof-.12,cf)
        m.rings('StreetPaint',[[r0,r1,f1,f0],[tr0,tr1,tf1,tf0]],False)
        window(m,[f0,f1,tf1,tf0],(0,.6,1),.07,.93,.35,.82)
        for side in (-1,1):
            q=[(side*lower,base_y,back),(side*lower,base_y,cb),(side*upper,roof-.12,cf),(side*upper,roof-.02,back)]
            window(m,q,(side,.1,0),.11,.90,.3,.85)
            # Pressed panel line and loading door, not a featureless cube.
            xx=side*(cargo_half+.002)
            for yy in (1.00,1.66):
                m.box('StreetTrim',(xx,yy,(zrear+zfront)*.5),(.006,.009,(zfront-zrear)*.87))
            for zz in (zrear+.12,zfront-.12):
                m.box('StreetTrim',(xx,1.33,zz),(.006,.65,.009))
        m.box('StreetTrim',(0,1.35,zrear-.008),(.014,.83,.008))
    # Wheel geometry remains inside exact original collider envelope.
    tire_x=w*.5-.045
    for side in (-1,1):
        for z in (-wheel_z,wheel_z):wheel(m,side*tire_x,wy+.005,z,side,r)
        # Wing mirror, body trim, door handles.
        mz=length*(.23 if not van else .31)
        my=1.07 if not van else 1.31
        m.tube('StreetTrim',(side*w*.43,my,mz),(side*w*.48,my+.015,mz),.018,6)
        m.box('StreetTrim',(side*w*.502,my+.016,mz),(.075,.067,.105))
        m.box('StreetSteel',(side*w*.535,my+.016,mz-.018),(.006,.042,.053))
        for dz in ((-.055,.15) if not van else (.22,)):
            # Handles are slightly proud of paint, within its collider margin.
            m.box('StreetTrim',(side*w*.503,.82,mz-length*dz),(.015,.024,.10))
            seamz=mz-length*dz-.11
            if abs(seamz)<length*.45:
                m.box('StreetTrim',(side*w*.501,.59,seamz),(.010,.31,.009))
        # Headlight / rear lens and amber indicator on tapered shell front/rear.
        for rear in (False,True):
            zz=(-1 if rear else 1)*(length*.5+.002)
            mx=side*w*.29
            mat='StreetRed' if rear else 'StreetIvory'
            m.box(mat,(mx,.68,zz),(w*.24,.12,.045))
            m.box('StreetAmber',(side*w*.39,.63,zz),(w*.075,.065,.045))
    # Corner bumpers, radiator grille, slim grille bars, plate without real registration.
    for sign in (-1,1):
        zz=sign*(length*.5-.018)
        m.rings('StreetTrim',[rectangular_ring(w*.42,.31,zz-.07,zz+.07,.04),
                              rectangular_ring(w*.448,.36,zz-.08,zz+.08,.045),
                              rectangular_ring(w*.42,.43,zz-.06,zz+.06,.04)])
        m.box('StreetIvory',(0,.49,sign*(length*.502)),(.33,.087,.028))
    m.box('StreetTrim',(0,.68,length*.501),(w*.34,.13,.033))
    for k in range(3):m.box('StreetSteel',(0,.641+k*.035,length*.515),(w*.31,.009,.012))
    return m.finish(name)

def torus(model,mat,x,y,z,r,minor,n=30,segments=8):
    verts=[];faces=[]
    for i in range(n):
        a=i*math.tau/n
        for j in range(segments):
            b=j*math.tau/segments
            rr=r+minor*math.cos(b)
            verts.append((x+math.cos(a)*rr,y+math.sin(a)*rr,z+minor*math.sin(b)))
    for i in range(n):
        for j in range(segments):
            faces.append((i*segments+j, i*segments+(j+1)%segments, ((i+1)%n)*segments+(j+1)%segments, ((i+1)%n)*segments+j))
    model.faces(verts,faces,mat,True)

def bike():
    m=Model(); rear=(-.45,.31,0);front=(.45,.31,0)
    for x,y,z in (rear,front):
        torus(m,'StreetRubber',x,y,z,.281,.029,32,8)
        torus(m,'StreetSteel',x,y,z,.252,.011,32,5)
        m.tube('StreetSteel',(x,y,-.041),(x,y,.041),.029,10)
        # Alternate spoke offsets, genuine open wheels, no opaque discs.
        for k in range(12):
            a=k*math.tau/12
            m.tube('StreetSteel',(x,y,(-1)**k*.030),(x+.251*math.cos(a),y+.251*math.sin(a),0),.0035,5)
    saddle=(-.23,.77,0);head=(.24,.75,0);bb=(-.13,.37,0)
    m.tube('StreetPaint',bb,saddle,.025)
    m.tube('StreetPaint',saddle,head,.023)
    m.tube('StreetPaint',head,bb,.032)
    for side in (-1,1):
        offset=side*.035
        m.tube('StreetPaint',(rear[0],rear[1],offset),(-.13,.37,offset),.012,8)
        m.tube('StreetPaint',(rear[0],rear[1],offset),saddle,.012,8)
        m.tube('StreetPaint',(front[0],front[1],offset),(.27,.65,offset),.015,8)
        m.tube('StreetSteel',(.27,.65,offset),head,.017,8)
    m.tube('StreetSteel',saddle,(-.23,.815,0),.016,10)
    m.rings('StreetRubber',[rectangular_ring(.083,.805,-.085,.085,.040),rectangular_ring(.10,.838,-.095,.095,.044)],False)
    # rectangular_ring above has x centred at zero; shift seat to its seatpost.
    # Shift the last 16 vertices rather than moving the whole bicycle.
    m.bm.verts.ensure_lookup_table()
    for v in list(m.bm.verts)[-16:]:v.co.x+=.23
    m.tube('StreetSteel',head,(.30,.825,0),.014,8)
    m.tube('StreetSteel',(.30,.825,-.17),(.30,.825,.17),.014,8)
    for side in (-1,1):
        m.tube('StreetRubber',(.30,.825,side*.12),(.30,.825,side*.205),.019,8)
    # Chainring, crank and pedals.
    torus(m,'StreetSteel',bb[0],bb[1],.047,.062,.007,18,6)
    m.tube('StreetSteel',(bb[0],bb[1],-.07),(bb[0],bb[1],.07),.011,8)
    for side in (-1,1):
        m.tube('StreetSteel',(bb[0],bb[1],side*.064),(bb[0]+side*.07,bb[1]-.03,side*.07),.009,6)
        m.box('StreetRubber',(bb[0]+side*.07,bb[1]-.03,side*.095),(.064,.017,.05))
    for yy in (.285,.396):m.tube('StreetTrim',(-.45,yy,.045),(bb[0],yy+.015,.045),.004,6)
    return m.finish('StreetBike')

def dumpster():
    m=Model()
    m.rings('StreetPaint',[rectangular_ring(.30,.08,-.28,.28,.045),rectangular_ring(.33,.16,-.31,.31,.045),
                           rectangular_ring(.375,1.00,-.35,.35,.040),rectangular_ring(.38,1.07,-.35,.35,.04)])
    m.rings('StreetTrim',[rectangular_ring(.395,1.055,-.375,.345,.04),rectangular_ring(.395,1.09,-.375,.345,.045),
                          rectangular_ring(.34,1.16,-.32,.30,.07)])
    for i in range(4):
        x=-.23+i*.15
        m.box('StreetTrim',(x,1.164,-.01),(.026,.012,.40))
    for side in (-1,1):
        m.box('StreetTrim',(side*.381,.86,-.04),(.028,.07,.17))
        m.tube('StreetSteel',(side*.28,.14,-.27),(side*.28,.14,.27),.027,8)
        for z in (-.22,.22):
            m.tube('StreetRubber',(side*.26,.105,z),(side*.33,.105,z),.075,12)
        # moulded side reinforcing ridges and lid hinge
        for z in (-.18,0,.18):
            m.box('StreetPaint',(side*.366,.56,z),(.026,.62,.045))
    m.box('StreetIvory',(0,.70,.351),(.26,.17,.007))
    return m.finish('StreetDumpster')

if __name__ == "__main__":
    cars=[car('StreetCar',1.56,3.55,1.42),car('StreetVan',1.72,4.35,1.90,True),bike(),dumpster()]
    out=os.path.abspath('Unity/Assets/Resources/AdventureCC0/Streetscape.glb')
    bpy.ops.export_scene.gltf(filepath=out, export_apply=True, export_animations=False, export_yup=True)
    for obj in cars:
        mesh=obj.data;mesh.calc_loop_triangles()
        print(obj.name,len(mesh.vertices),'vertices',len(mesh.loop_triangles),'triangles',len(mesh.materials),'slots')
