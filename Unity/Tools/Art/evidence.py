"""Original LOBO evidence models. Metres in Unity axes. Blender 4.3:
blender -b -t 2 --python-exit-code 1 -P Unity/Tools/Art/evidence.py
Run evidence_atlas.mjs separately for the companion print sheet.
"""
import sys
from pathlib import Path
from math import sin, cos, pi, tau, atan2
import bpy
import bmesh
sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from streetscape import Model, MATS, rectangular_ring

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for key in range(32):
    MATS[key] = bpy.data.materials.new('Slot'+str(key))
surface=bpy.data.materials.new('Evidence')
surface.diffuse_color=(1,1,1,1)
total=0

def finish(m,name,mapping):
    """Collapse all patches to one material and one mesh. V starts at the bottom."""
    global total
    obj=m.finish(name)
    mesh=obj.data
    uv=mesh.uv_layers.new(name='Evidence')
    for f in mesh.polygons:
        slot=int(mesh.materials[f.material_index].name[4:])
        for index in f.loop_indices:
            x,z,y=mesh.vertices[mesh.loops[index].vertex_index].co
            if slot<16:
                u,v=3+(slot+.5)/16,.9375
            else:
                tile,s,t=mapping(slot-16,-x,y,-z,f)
                assert -.001<=s<=1.001 and -.001<=t<=1.001,(name,slot,s,t)
                u=tile%4+.014+.972*s
                # Tile 15 holds the list reverse below the 32px paint strip.
                v=.027+.78*t if tile==15 else 3-tile//4+.027+.946*t
            uv.data[index].uv=(u/4,v/4)
        f.material_index=0
    mesh.materials.clear()
    mesh.materials.append(surface)
    mesh.calc_loop_triangles()
    total+=len(mesh.loop_triangles)
    assert len(mesh.loop_triangles)<3400
    print(name,len(mesh.loop_triangles))

def paper(index,width,depth,base):
    m=Model()
    # Longitudinal folds, curled edges and a clipped corner. Thin closed sheet.
    rows=[]
    for t in (0,.055,.34,.51,.77,.94,1):
        p=[]
        for s in (0,.05,.22,.47,.51,.74,.92,1):
            u=s if s!=1 or t<.95 else .972
            rise=.009*(abs(2*s-1)**5)+.004*sin(10*s+3*t)+.002*abs(2*t-1)
            p.append(((u-.5)*width,base+rise,(t-.5)*depth))
        rows.append(p+[(x,y-.002,z) for x,y,z in reversed(p)])
    m.rings(16,rows,False)
    bmesh.ops.recalc_face_normals(m.bm,faces=list(m.bm.faces))
    for face in m.bm.faces:
        face.normal_update()
        if index==0 and face.normal.z<-.5:face.material_index=m.mat(17)
        elif face.normal.z<.5:face.material_index=m.mat(7)
    if index<6:
        # Bent copper staple with its return on the back of the sheet.
        x,z=-width*.44,depth*.34
        pts=[(x+.016,base+.009,z),(x+.016,base+.01,z+.025),(x+.013,base+.011,z+.033),
             (x+.004,base+.011,z+.033),(x,base+.011,z+.028),(x,base+.01,z-.023),
             (x-.004,base+.009,z-.028),(x-.013,base+.009,z-.028),(x-.016,base+.009,z-.023),
             (x-.016,base+.01,z+.051),(x-.016,base-.009,z+.051),(x-.016,base-.009,z)]
        for a,b in zip(pts,pts[1:]):m.tube(12,a,b,.0016,7)
    finish(m,['ShoppingList','Notice1','Notice2','Notice3','Notice4','Notice5','Receipt'][index],
           lambda k,x,y,z,f:(15 if k else index,x/width+.5,.5-z/depth if k else .5+z/depth))

def turned(m,mat,profile,n=28,x=0,z=0):
    m.rings(mat,[[(x+sin(tau*i/n)*r,y,z-cos(tau*i/n)*r) for i in range(n)] for r,y in profile])

def coin():
    m=Model()
    turned(m,10,[(.128,-.079),(.139,-.075),(.139,-.057),(.128,-.053)],48)
    for i in range(56):
        a=tau*i/56
        m.tube(11,(.137*sin(a),-.075,.137*cos(a)),(.137*sin(a),-.057,.137*cos(a)),.0033,5)
    turned(m,16,[(.129,-.054),(.129,-.051)],48)
    turned(m,16,[(.129,-.08),(.129,-.078)],48)
    finish(m,'Coin',lambda k,x,y,z,f:(11,.50+x/.546,.50+z/.27))

def stamp():
    m=Model()
    turned(m,0,[(.129,-.15),(.135,-.147),(.135,-.13)],32)
    turned(m,4,[(.139,-.13),(.15,-.119),(.15,-.099),(.135,-.092),(.075,-.089),
                (.041,-.056),(.036,.015),(.054,.045),(.073,.066),(.077,.086),(.068,.102),(.045,.109)],32)
    turned(m,11,[(.049,-.068),(.049,-.046),(.044,-.039)])
    m.box(14,(0,.012,-.084),(.213,.011,.103))
    m.box(16,(0,.019,-.084),(.209,.005,.099))
    finish(m,'CoffeeSeal',lambda k,x,y,z,f:(10,.5+x/.209,.5+(z+.084)/.099))

def tin(i):
    m=Model()
    turned(m,12,[(.133,-.16),(.15,-.153),(.15,-.14),(.144,-.132),(.144,.134),(.15,.14),(.15,.154),(.137,.16)],32)
    for y in (-.123,.123):
        turned(m,1,[(.144,y-.005),(.148,y-.002),(.148,y+.002),(.144,y+.005)],32)
    for r,y in [(.126,.161),(.115,.164),(.079,.167)]:
        turned(m,1 if r==.115 else 12,[(r,.158),(r,y)],32)
    turned(m,0,[(.028,.168),(.028,.171)],16,z=.027)
    for j in range(16):
        def point(a):return (.024*sin(a),.177,-.019+.049*cos(a))
        m.tube(1,point(tau*j/16),point(tau*(j+1)/16),.006,6)
    turned(m,16,[(.145,-.113),(.145,.113)],40)
    for face in m.bm.faces:
        if len(face.verts)==40:face.material_index=m.mat(12)
    def label(k,x,y,z,f):
        a=atan2(x,-z)
        if abs(a)>pi-.001:a=pi if f.center.x<0 else -pi
        return (12+i,.5+a/tau,.5+y/.226)
    finish(m,'Ration'+str(i+1),label)

def scarf():
    m=Model()
    for layer in range(2):
        rings=[]
        for i in range(25):
            s=i/24
            x=(s-.5)*.573+.03*layer
            def pos(t,h):
                return (x,-.088+layer*.069+.022*sin(20*s+2*t)+.014*cos(9*t+5*s)+h,
                        (t-.5)*.29+.026*sin(7*s)+.06*layer-.03)
            rings.append([pos(j/10,.02) for j in range(11)]+[pos(j/10,-.019) for j in reversed(range(11))])
            if i==(0 if layer==0 else 24):
                for j in range(19):
                    a,b,c=pos(j/19,0)
                    d=2*layer-1
                    m.tube(8 if j%4 else 1,(a,b,c),(a+d*(.046+.009*cos(j)),b-.016,c+.013*sin(j)),.005,6)
        m.rings(16+layer,rings)
    def cloth(k,x,y,z,f):
        s=(x-.03*k)/.573+.5
        t=(z-.026*sin(7*s)-.06*k+.03)/.29+.5
        return 8,s,t
    finish(m,'Scarf',cloth)

def bag():
    m=Model()
    def sides(y,w,d,a):
        return [(-w,y,-d),(w,y,-d),(w-a,y,0),(w,y,d),(-w,y,d),(-w+a,y,0)]
    m.rings(5,[sides(-.24,.19,.114,.008),sides(-.198,.209,.133,.003),sides(.151,.198,.108,.045),sides(.236,.209,.106,.064)],False)
    m.rings(2,[sides(.236,.207,.104,.063),sides(.238,.202,.101,.063)],False)
    for s in (-1,1):
        for j in range(22):
            def grip(a):return (.114*cos(a),.21+.161*sin(a),s*(.109+.012*sin(a)))
            m.tube(6,grip(pi*j/22),grip(pi*(j+1)/22),.008,7)
        for x in (-.11,.11):m.tube(4,(x,.209,s*.101),(x,.209,s*.115),.016,12)
        m.rings(16 if s<0 else 17,[
            [(x,y,s*(.137-.0716*(y+.198)+d)) for x,d in ((-.185,0),(.185,0),(.185,-.004),(-.185,-.004))]
            for y in (-.0695,.1215)],False)
    for y in (-.168,-.151):m.box(15,(0,y,-.134),(.4,.007,.004))
    finish(m,'BreadBag',lambda k,x,y,z,f:(9,.5+x*(1-2*k)/.37,.5+(y-.026)/.191))

def tape():
    m=Model()
    m.rings(0,[rectangular_ring(w,y,-d,d,.021) for y,w,d in
        [(-.066,.294,.174),(-.06,.308,.187),(-.029,.308,.187),(-.026,.304,.184),(-.022,.308,.187),(.011,.308,.187),(.017,.30,.18)]],False)
    m.box(16,(0,.019,.106),(.529,.005,.119))
    m.box(12,(0,.019,-.043),(.51,.004,.161))
    m.box(2,(0,.023,-.043),(.407,.005,.141))
    for x in (-.134,.134):
        for mat,r,h in [(0,.07,.027),(1,.054,.03),(0,.035,.034)]:
            turned(m,mat,[(r,h-.004),(r,h)],28,x,-.043)
        for j in range(6):
            a=tau*j/6
            m.tube(7,(x+.025*sin(a),.035,-.043+.025*cos(a)),(x+.042*sin(a),.035,-.043+.042*cos(a)),.006,6)
    for x in (-.28,.28):
        for z in (-.157,.157):
            m.tube(12,(x,.016,z),(x,.022,z),.012,10)
            m.box(0,(x,.023,z),(.018,.002,.003))
    for x in (-.155,-.077,0,.077,.155):m.box(12,(x,-.027,-.188),(.052,.031,.003))
    finish(m,'Tape',lambda k,x,y,z,f:(7,.5+x/.529,.5+(z-.106)/.119))

def fuse():
    m=Model()
    turned(m,13,[(.079,-.121),(.095,-.097),(.102,-.052),(.103,.015),(.118,.042),(.119,.079),(.092,.086)])
    for i in range(6):
        y=-.12+i*.017
        turned(m,10,[(.102,y),(.111,y+.006),(.102,y+.014)])
    turned(m,11,[(.074,.085),(.074,.10),(.061,.108)])
    turned(m,3,[(.041,.103),(.041,.114)])
    for i in range(24):
        a=tau*i/24
        x,z=.118*sin(a),.118*cos(a)
        m.tube(1,(x,.043,z),(x,.078,z),.005,6)
    finish(m,'Fuse',None)

for i in range(7):
    paper(i,*((.45,.28,-.01) if i==0 else (.26,.15,-.052) if i==6 else (.32,.23,-.063)))
for i in range(3):tin(i)
bag()
coin()
stamp()
tape()
fuse()
scarf()
print('Total triangles',total)
bpy.ops.export_scene.gltf(filepath=str(Path('Unity/Assets/Resources/AdventureCC0/Evidence.glb').resolve()),
                          export_apply=True,export_animations=False,export_yup=True)
