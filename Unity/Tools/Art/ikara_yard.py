"""Original models in metres for Adventure 3D. No external files.
From the repository root: blender -b -t 3 -P Unity/Tools/Art/ikara_yard.py
"""
from math import sin, cos, pi
from pathlib import Path
import sys
import bpy

sys.dont_write_bytecode=True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from streetscape import Model, MATS

for name, rgb, metal, rough in [
    ('Oak', (.56, .335, .176), .02, .72), ('Pine', (.73, .5, .28), .01, .66),
    ('Ink', (.083, .115, .145), .2, .53), ('Enamel', (.105, .365, .346), .28, .39),
    ('Steel', (.5, .565, .58), .65, .35), ('Rust', (.74, .19, .092), .21, .53),
    ('Ivory', (.965, .866, .66), 0, .66), ('Brass', (.87, .57, .22), .62, .39),
    ('Plume', (.41, .47, .55), 0, .84), ('Jade', (.103, .346, .335), .26, .48),
    ('Neck', (.215, .219, .343), .07, .64), ('Brick', (.505, .27, .186), .01, .89),
    ('Glass', (.238, .43, .52), .27, .25), ('Trim', (.257, .321, .335), .36, .51)
]:
    m = bpy.data.materials.new('Ikara'+name)
    m.diffuse_color = tuple(v**2.2 for v in rgb)+(1,)
    m.metallic, m.roughness = metal, rough
    MATS[name] = m


def xy_plate(m, mat, x, y, z, width, height, depth, cut):
    w, h = width/2, height/2
    pts = [(-w+cut, -h), (w-cut, -h), (w, -h+cut), (w, h-cut),
           (w-cut, h), (-w+cut, h), (-w, h-cut), (-w, -h+cut)]
    m.rings(mat, [[(x+a*s, y+b*s, z+d*depth) for a,b in pts]
                  for d,s in [(-.5,.97),(-.39,1),(.39,1),(.5,.97)]], False)


def clock():
    m = Model()
    for r, low, high, mat in [(.156,0,.048,'Ink'),(.139,.048,.091,'Enamel'),(.094,.091,.143,'Brass'),
                              (.053,.143,.833,'Enamel'),(.069,.698,.743,'Brass'),(.084,.744,.814,'Ink')]:
        m.tube(mat,(0,low,0),(0,high,0),r,16)
    m.tube('Ink',(0,1.07,-.086),(0,1.07,.086),.294,40)
    for side in (-1,1):
        def disc(mat, r, a, b):
            m.tube(mat,(0,1.07,side*a),(0,1.07,side*b),r,40 if r>.1 else 12)
        disc('Enamel',.28,.086,.102)
        disc('Brass',.258,.102,.11)
        disc('Ivory',.242,.11,.115)
        # 19:10 as seen from either pavement. The hour hand advances by 5°.
        for k in range(60):
            a = pi*k/30
            def mark(r, depth):
                return (-side*r*sin(a),1.07+r*cos(a),side*depth)
            major = k%5==0
            m.tube('Ink',mark(.181 if major else .207,.118),mark(.225,.118),.008 if major else .003,5)
        for degrees, length, thick, z in [(215,.14,.016,.133),(60,.188,.009,.147)]:
            a = degrees*pi/180
            m.tube('Ink',mark(-.026,z),mark(length,z),thick,8)
        disc('Rust',.023,.119,.162)
    m.finish('YardClock')


def crate():
    m = Model()
    for x in (-.318,.318):
        for z in (-.177,.177):
            m.box('Ink',(x,.327,z),(.047,.654,.044))
            m.box('Steel',(x,.024,z),(.064,.048,.064))
        m.box('Ink',(x,.137,0),(.059,.033,.39))
    for j in range(4):
        m.box('Pine' if j%2 else 'Oak',(0,.674,-.1665+j*.111),(.75,.052,.109))
    m.box('Ink',(0,.602,0),(.697,.088,.404))
    for z in (-.213,.213):
        xy_plate(m,'Enamel',0,.592,z,.535,.096,.035,.015)
        m.box('Brass',(0,.589,z*1.14),(.136,.014,.025))
        for x in (-.186,.186):
            m.tube('Brass',(x,.59,z),(x,.59,z*1.105),.012,8)
    # Slatted produce box with old bottles, below the list.
    for i in range(3):
        for z in (-.155,.155):
            m.box('Oak' if i==1 else 'Pine',(-.045,.197+i*.076,z),(.478,.062,.025))
        for x in (-.274,.184):
            m.box('Oak',(x,.197+i*.076,0),(.026,.062,.295))
    for i in range(4):
        x=-.19+i*.096
        for r,y,h,mat in [(.04,.188,.391,'Enamel'),(.018,.39,.449,'Enamel'),(.022,.449,.463,'Rust')]:
            m.tube(mat,(x,y,.046),(x,h,.046),r,10)
    m.box('Oak',(-.045,.162,0),(.48,.029,.328))
    m.finish('YardStand')


def garage():
    # Origin is the driveway centre. Local X runs along the door, Z into the workshop.
    m=Model()
    for s in (-1,1):
        x=s*1.692
        m.box('Ink',(x,1.147,0),(.18,2.294,.245))
        m.box('Enamel',(x,1.135,-.128),(.137,2.27,.048))
        for k in range(8):
            m.box('Brass' if k%2==0 else 'Ink',(x,.11+.125*k,-.158),(.125,.124,.019))
        m.tube('Steel',(s*1.569,.035,-.086),(s*1.569,2.269,-.086),.018,8)
        m.box('Trim',(s*1.467,2.51,1.271),(.043,.061,2.61))
        for z in (.324,1.6,2.48):
            m.box('Steel',(s*1.467,2.552,z),(.044,.109,.051))
        # Side walls are no longer blank slabs.
        for z in (.21,1.87,3.54):
            m.box('Trim',(s*1.9,1.32,z),(.056,2.59,.097))
        for j in range(5):
            for k in range(9):
                z=.125+.408*k+.185*(j%2)
                m.box('Brick' if (j*9+k)%3 else 'Oak',(1.917,.055+.111*j,z),(.041,.105,.398))
        m.tube('Steel',(s*1.936,2.647,.016),(s*1.936,2.647,3.78),.056,10)
    m.box('Ink',(0,2.439,0),(3.86,.383,.252))
    xy_plate(m,'Enamel',0,2.438,-.15,2.19,.333,.077,.05)
    for s in (-1,1):
        m.tube('Steel',(s*.985,2.438,-.199),(s*.985,2.438,-.184),.027,8)
        for i in range(4):
            m.box('Steel',(s*1.39,2.313+.066*i,-.156),(.387,.029,.057))
    m.box('Trim',(0,2.735,-.1),(4.14,.176,.46))
    m.box('Rust',(0,2.742,-.337),(4.14,.089,.033))
    m.box('Ink',(0,2.645,-.275),(1.72,.092,.169))
    m.box('Ink',(0,.018,.02),(3.21,.036,.325))
    for j in range(5):
        m.box('Steel',(0,.039,-.105+j*.063),(3.185,.009,.016))
    # Steel-framed side transom, vent louvres and service pipe.
    for k in range(4):
        m.box('Glass',(1.914,1.881,.66+.323*k),(.035,.491,.306))
    for y in (1.603,2.159):
        m.box('Ink',(1.948,y,1.145),(.1,.078,1.414))
    for j in range(5):
        m.box('Trim',(1.938,1.88,.5+.323*j),(.073,.52,.039))
    for j in range(7):
        m.box('Ink',(1.924,1.56+.083*j,2.823),(.067,.043,.746))
    m.tube('Steel',(1.965,.167,3.394),(1.965,2.628,3.394),.055,12)
    m.finish('GarageTrim')
    m=Model()
    xy_plate(m,'Enamel',0,0,0,3.2,.309,.087,.017)
    for x in (-1.168,-.389,.389,1.168):
        xy_plate(m,'Trim',x,0,-.045,.733,.225,.025,.035)
        xy_plate(m,'Enamel',x,0,-.059,.665,.162,.022,.021)
    for x in (-1.545,1.545):
        m.tube('Steel',(x,0,-.04),(x,0,-.074),.021,8)
    m.finish('RollingLeaf')
    m=Model()
    xy_plate(m,'Ink',0,0,0,.395,.213,.477,.026)
    xy_plate(m,'Rust',0,.064,0,.403,.076,.492,.022)
    xy_plate(m,'Trim',0,0,-.254,.258,.186,.035,.023)
    for x in (-.082,-.027,.027,.082):
        for y in (-.056,-.005,.046):
            xy_plate(m,'Ivory',x,y,-.28,.039,.037,.021,.005)
    for s in (-1,1):
        m.box('Brass',(s*.16,-.003,-.249),(.031,.077,.022))
        m.tube('Steel',(s*.095,.102,0),(s*.095,.158,0),.011,8)
    m.tube('Ink',(-.11,.158,0),(.11,.158,0),.015,10)
    m.finish('LockBox')


def tool_rack():
    m=Model()
    for x in (-.81,.81):
        for z in (-.16,.16):
            m.box('Ink',(x,1.04,z),(.041,2.08,.04))
    for j in range(5):
        h=.089+.463*j
        m.box('Oak',(0,h-.024,0),(1.72,.048,.394))
        m.box('Enamel',(0,h-.016,-.197),(1.72,.051,.023))
        for x in (-.66,.35):
            m.box('Ivory',(x,h-.017,-.212),(.144,.034,.007))
        if j==0:
            # Three spare wheels standing on their treads.
            for x in (-.56,-.11,.34):
                m.tube('Ink',(x,h+.191,-.104),(x,h+.191,.066),.191,20)
                m.tube('Steel',(x,h+.191,-.112),(x,h+.191,-.104),.124,16)
                m.tube('Ink',(x,h+.191,-.117),(x,h+.191,-.112),.047,10)
                for k in range(5):
                    a=k*2*pi/5
                    u,v=x+.085*sin(a),h+.191+.085*cos(a)
                    m.tube('Ink',(u,v,-.118),(u,v,-.111),.023,7)
        if j in (1,4):
            for i in range(3):
                x=-.506+.493*i
                height=.281+.051*((i+j)%3)
                m.box('Pine',(x,h+height/2,.01),(.477,height,.331))
                m.box('Oak',(x,h+height/2,-.16),(.055,height,.018))
                m.box('Ivory',(x+.121,h+.113,-.165),(.14,.08,.008))
                m.box('Ink',(x+.122,h+.12,-.171),(.094,.014,.006))
        if j==2:
            for i in range(7):
                x=-.646+i*.212
                top=h+.223+.061*(i%3)
                m.tube(('Rust','Steel','Enamel')[i%3],(x,h,-.052),(x,top,-.052),.093,12)
                m.tube('Ivory',(x,h+.065,-.052),(x,h+.132,-.052),.094,12)
                m.tube('Ink',(x,top,-.052),(x,top+.018,-.052),.097,12)
        if j==3:
            for i in range(8):
                x=-.677+.192*i
                m.box('Enamel' if i%2 else 'Rust',(x,h+.157,.02),(.178,.314,.32))
                m.box('Ink',(x,h+.315,.02),(.183,.016,.321))
                m.box('Ivory',(x,h+.17,-.144),(.086,.045,.009))
                m.box('Steel',(x,h+.096,-.153),(.089,.019,.027))
    m.finish('ToolRack')


def bird():
    # Hinged neck, feet, tail fan, barred remiges. Wings pivot at shoulders.
    def oval(m,mat,c,r,n=10):
        x,y,z=c
        rx,ry,rz=r
        m.rings(mat,[[(x+rx*cos(a)*cos(b),y+ry*sin(a),z+rz*cos(a)*sin(b))
                     for b in [j*2*pi/n for j in range(n)]] for a in (-1.42,-.8,0,.8,1.42)])
    m=Model()
    m.rings('Plume',[[(rx*cos(j*pi/6),cy+ry*sin(j*pi/6),z) for j in range(12)]
                     for z,cy,rx,ry in [(-.138,.134,.021,.022),(-.082,.139,.058,.052),
                     (.012,.128,.077,.077),(.072,.138,.07,.07),(.111,.162,.046,.048),(.124,.163,.019,.02)]])
    for i in range(-2,3):
        m.plate('Neck',[(i*.01-.017,.161,-.059),(i*.01+.017,.161,-.059),
                       (i*.021+.012,.103,-.187+.004*abs(i)),(i*.021-.012,.103,-.187+.004*abs(i))],(0,1,0))
    for side in (-1,1):
        x=.032*side
        m.tube('Rust',(x,.013,.012),(x,.076,-.02),.008,6)
        for k in (-1,0,1):
            m.tube('Rust',(x,.012,.012),(x+k*.02,.008,.049-abs(k)*.009),.004,5)
    m.finish('PigeonBody')
    m=Model()
    m.rings('Jade',[[(rx*cos(j*pi/6),y,z+rx*sin(j*pi/6)) for j in range(12)]
                     for y,rx,z in [(-.02,.054,0),(.028,.052,.006),(.071,.034,.024)]])
    oval(m,'Neck',(0,.088,.034),(.051,.055,.057),12)
    m.rings('Ink',[[(r*cos(j*pi/4),y+r*.6*sin(j*pi/4),z) for j in range(8)]
                    for z,y,r in [(.077,.079,.023),(.106,.076,.018),(.137,.063,.003)]])
    oval(m,'Ivory',(0,.089,.092),(.013,.009,.017),8)
    for s in (-1,1):
        oval(m,'Brass',(.047*s,.099,.051),(.006,.011,.011),8)
        oval(m,'Ink',(.051*s,.099,.053),(.004,.006,.006),6)
    m.finish('PigeonHead')
    m=Model()
    oval(m,'Rust',(0,.022,.005),(.063,.02,.062))
    m.plate('Rust',[(.037,.033,.001),(.066,.03,.021),(.113,-.043,-.063),(.077,-.051,-.063)],(1,0,0))
    m.finish('InspectorScarf')
    for s,name in [(-1,'PigeonL'),(1,'PigeonR')]:
        m=Model()
        m.rings('Plume',[[(s*x,y+ry*cos(j*pi/4),z+rz*sin(j*pi/4)) for j in range(8)]
                 for x,y,z,ry,rz in [(-.012,0,0,.013,.058),(.056,.013,0,.021,.081),
                                       (.113,.009,-.018,.012,.064),(.166,.001,-.034,.007,.041)]])
        for i in range(6):
            z=-.083+i*.019
            end=.165+.047*sin((i+1)*pi/8)+i*.003
            m.plate('Neck',[(s*.111,.007,z),(s*.111,.007,z+.021),
                    (s*end,.001,z-.014),(s*(end-.018),.001,z-.032)],(0,1,0))
        for x in (.064,.087):
            m.plate('Neck',[(s*x,.03,-.057),(s*(x+.009),.028,-.057),
                (s*(x+.025),.029,.025),(s*(x+.013),.032,.036)],(0,1,0))
        m.finish(name)


def park_gym():
    # The number of brass bands is a clue, readable from either side.
    for count in (1,2,3):
        m=Model()
        def layer(mat, y, top, radius):
            m.tube(mat,(0,y,0),(0,top,0),radius,14)
        layer('Ink',0,.024,.135)
        layer('Enamel',.024,.314,.144)
        layer('Ink',.314,.346,.12)
        layer('Rust',.346,.391,.133)
        layer('Ivory',.385,.397,.106)
        for i in range(count):
            y=.155+(i-(count-1)*.5)*.069
            layer('Brass',y,y+.035,.148)
        m.finish('GymTin'+str(count))
    m=Model()
    m.tube('Steel',(-.81,.229,0),(.81,.229,0),.023,10)
    for side in (-1,1):
        for x,end,r,mat in [(.21,.35,.027,'Trim'),(.433,.494,.048,'Brass'),
                            (.50,.58,.227,'Ink'),(.58,.65,.186,'Enamel'),
                            (.65,.698,.132,'Rust'),(.698,.757,.059,'Steel')]:
            m.tube(mat,(x*side,.229,0),(end*side,.229,0),r,14 if r>.1 else 8)
    m.finish('GymBar')


park_gym()
clock()
crate()
garage()
tool_rack()
bird()
# One indexed material per animated part. Seven door leaves and the flock
# share a single 10-texel palette in the player, with no imported image.
swatches=['Ink','Enamel','Steel','Trim','Plume','Neck','Jade','Rust',
          'Ivory','Brass']
palette=bpy.data.materials.new('IkaraSwatches')
total=0
for obj in bpy.context.scene.objects:
    mesh=obj.data
    # Box projection for brushed hardware and timber, in metres.
    uv=mesh.uv_layers.new(name='Surface')
    indexed=obj.name.startswith(("Pigeon","Gym")) or obj.name=="RollingLeaf"
    for poly in mesh.polygons:
        face=max(range(3),key=lambda i: abs(poly.normal[i]))
        u,v=((1,2),(0,2),(0,1))[face]
        for i in poly.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co
            if indexed:
                index=swatches.index(mesh.materials[poly.material_index].name[5:])
                uv.data[i].uv=((index+.5)/len(swatches),.5)
            else:
                uv.data[i].uv=(p[u],p[v])
        if indexed:
            poly.material_index=0
    if indexed:
        mesh.materials.clear()
        mesh.materials.append(palette)
    mesh.calc_loop_triangles()
    total+=len(mesh.loop_triangles)
    print(obj.name,len(mesh.loop_triangles),'triangles')
assert total<15000
bpy.ops.export_scene.gltf(filepath=str(Path('Unity/Assets/Resources/AdventureCC0/IkaraYard.glb').resolve()),
                          export_apply=True, export_animations=False, export_yup=True)
