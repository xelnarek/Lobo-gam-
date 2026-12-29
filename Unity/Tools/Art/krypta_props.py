"""Original 1980s Polish civil-defense fittings. Unity metres, one mesh per prop.
Run from repo root: blender -b -t 3 --python-exit-code 1 -P Unity/Tools/Art/krypta_props.py
Visual meshes never supply gameplay collision.
"""
from pathlib import Path
import math, sys
import bpy
import bmesh
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from streetscape import Model,MATS,rectangular_ring
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for key,color,metal,rough in [
    ('KryptaEnamel',(.25,.37,.31),.15,.66),('KryptaSteel',(.47,.49,.45),.57,.48),
    ('KryptaIron',(.18,.22,.21),.23,.7),('KryptaRubber',(.09,.12,.105),0,.87),
    ('KryptaBrass',(.72,.55,.29),.57,.58),('KryptaRed',(.55,.17,.10),.12,.62),
    ('KryptaCream',(.79,.74,.58),0,.76),('KryptaPaper',(.91,.85,.67),0,.9),
    ('KryptaWood',(.37,.25,.16),0,.76),('KryptaGlass',(.36,.52,.48),.06,.28),
    ('KryptaBlue',(.28,.39,.45),.03,.72),('KryptaGreen',(.31,.44,.28),.04,.68),
]:
    mat=bpy.data.materials.new(key);mat.diffuse_color=tuple(x**2.2 for x in color)+(1,)
    mat.metallic=metal;mat.roughness=rough;MATS[key]=mat
EN,ST,IR,RU,BR,RE,CR,PA,WO,GL,BL,GR=[f'Krypta{x}' for x in ['Enamel','Steel','Iron','Rubber','Brass','Red','Cream','Paper','Wood','Glass','Blue','Green']]

def bevelbox(m,material,p,d,c=.018):
    x,y,z=p; w,h,dep=d; c=min(c,w*.17,dep*.17,h*.21)
    # 8-sided horizontal edge ring and softly stepped caps. Real bevel geometry.
    rings=[]
    for yy,ww,dd in [(-h/2,w/2-c,dep/2-c),(-h/2+c,w/2,dep/2),(h/2-c,w/2,dep/2),(h/2,w/2-c,dep/2-c)]:
        rings.append([(x+a,y+yy,z+b) for a,_,b in rectangular_ring(ww,0,-dd,dd,c)])
    m.rings(material,rings,False)

def bolt(m,x,y,z,r=.018):
    m.tube(ST,(x,y,z+.008),(x,y,z-.008),r,6)
    m.box(IR,(x,y,z-.010),(r*1.16,.004,.004))

def dial(m,x,y,z,r=.16):
    m.tube(IR,(x,y,z+.024),(x,y,z-.016),r,24)
    m.tube(BR,(x,y,z-.020),(x,y,z-.040),r*.92,28)
    m.tube(CR,(x,y,z-.041),(x,y,z-.048),r*.82,32)
    for i in range(13):
        a=(-125+250*i/12)*math.pi/180
        u,v=math.sin(a),math.cos(a)
        m.tube(IR,(x+u*r*.59,y+v*r*.59,z-.050),(x+u*r*.77,y+v*r*.77,z-.050),.0025,5)
    m.tube(RE,(x,y,z-.055),(x+r*.48,y+r*.48,z-.055),.005,6)
    m.tube(BR,(x,y,z-.047),(x,y,z-.063),r*.085,12)

def hatch():
    m=Model();bevelbox(m,IR,(0,0,0),(3.08,2.52,.17),.042)
    bevelbox(m,EN,(0,0,-.078),(2.92,2.39,.12),.028)
    bevelbox(m,RE,(0,.02,-.149),(2.91,.73,.027),.012)
    for y in (-.90,-.55,.65,.95):
        bevelbox(m,ST,(0,y,-.149),(2.73,.085,.081),.022)
    for x in (-1.30,1.30):
        for y in (-1.08,-.63,.66,1.07):bolt(m,x,y,-.16,.026)
    for y in (-.85,.88):
        m.tube(IR,(-1.46,y-.15,-.14),(-1.46,y+.15,-.14),.078,16)
        m.tube(ST,(-1.46,y-.17,-.14),(-1.46,y+.17,-.14),.033,16)
    # Actual circular handwheel with bent cast spokes.
    x,y,z=.96,.04,-.23;r=.22
    for i in range(32):
        a=i*math.tau/32;b=(i+1)*math.tau/32
        m.tube(BR,(x+r*math.cos(a),y+r*math.sin(a),z),(x+r*math.cos(b),y+r*math.sin(b),z),.022,8)
    for i in range(5):
        a=i*math.tau/5;m.tube(ST,(x,y,z),(x+r*.87*math.cos(a),y+r*.87*math.sin(a),z),.016,8)
    m.tube(IR,(x,y,-.14),(x,y,z-.035),.056,16)
    m.finish('KryptaHatch')

def intercom():
    m=Model();bevelbox(m,IR,(0,0,0),(.43,.69,.12),.026);bevelbox(m,EN,(0,0,-.07),(.38,.64,.036),.015)
    bevelbox(m,RU,(0,.121,-.091),(.31,.29,.018),.016)
    for i in range(8):
        bevelbox(m,ST,(0,.016+i*.032,-.110),(.267,.009,.012),.003)
    for x in (-.16,.16):
        for y in (-.28,.28):bolt(m,x,y,-.091,.011)
    bevelbox(m,CR,(-.05,-.135,-.108),(.24,.07,.018),.008)
    m.tube(BR,(.09,-.235,-.092),(.09,-.235,-.13),.052,20)
    m.tube(RE,(.09,-.235,-.13),(.09,-.235,-.144),.040,20)
    m.finish('KryptaIntercom')

def cabinet():
    m=Model();bevelbox(m,EN,(0,0,0),(4.13,2.18,.88),.035)
    bevelbox(m,IR,(0,.05,-.46),(3.94,1.95,.095),.027)
    for x in (-1.15,0,1.15):
        bevelbox(m,ST,(x,.16,-.51),(1.05,1.54,.065),.020)
        bevelbox(m,EN,(x,.16,-.553),(.95,1.42,.032),.016)
        # Upper dials sit beside each labelled numbered circuit, not over switch target.
        dial(m,x+.27,.56,-.575,.126)
        for i in range(5):
            a=x-.37+i*.185
            m.tube(IR,(a,-.54,-.58),(a,-.54,-.63),.041,12)
            m.tube(BR,(a,-.54,-.631),(a,-.54,-.651),.024,12)
        for sx in (-.46,.46):
            for sy in (-.49,.79):bolt(m,x+sx,sy,-.58,.017)
    for i in range(8):
        bevelbox(m,RE,(-1.76+i*.5,.92,-.50),(.37,.045,.045),.009)
    # Cable conduit and cable glands along the bottom of the cabinet.
    for x in (-1.55,-.77,0,.77,1.55):
        m.tube(ST,(x,-.90,-.16),(x,-1.08,-.16),.055,12)
    m.finish('KryptaCabinet')

def relay():
    m=Model();bevelbox(m,RE,(0,0,0),(.51,.42,.18),.035)
    bevelbox(m,IR,(0,0,-.099),(.425,.335,.04),.024)
    bevelbox(m,BR,(0,0,-.128),(.24,.28,.045),.024)
    bevelbox(m,ST,(0,.035,-.171),(.12,.17,.07),.022)
    for x in (-.19,.19):
        for y in (-.14,.14):bolt(m,x,y,-.13,.017)
    m.finish('KryptaRelay')

def rack():
    m=Model()
    for x in (-.39,.39):
        for z in (-.35,.35):
            bevelbox(m,IR,(x,0,z),(.055,2.18,.055),.007)
    for y in (-.83,-.35,.13,.61,1.07):
        bevelbox(m,ST,(0,y,0),(.84,.055,.79),.009)
        bevelbox(m,EN,(0,y,-.37),(.80,.078,.045),.008)
    for row in range(4):
        y=-.83+row*.48
        for n in range(4):
            x=-.285+n*.188; h=.29+((row+n)%3)*.035
            color=[GR,WO,RE,BL][(n+row)%4]
            bevelbox(m,color,(x,y+.035+h/2,.016),(.145,h,.54),.008)
            bevelbox(m,PA,(x,y+.035+h*.56,-.261),(.112,.090,.006),.008)
            m.tube(IR,(x,y+.11,-.263),(x,y+.11,-.278),.016,12)
            for u in (-1,1):
                m.box(CR,(x+u*.026,y+.035+h*.57,-.266),(.034,.009,.004))
    m.finish('KryptaRack')

def table():
    m=Model();bevelbox(m,WO,(0,.36,0),(3.4,.09,1.65),.034)
    for s in (-1,1):
        for t in (-1,1):
            bevelbox(m,IR,(s*1.48,-.005,t*.63),(.092,.73,.092),.016)
            bevelbox(m,RU,(s*1.48,-.386,t*.63),(.118,.05,.118),.008)
    for z in (-.62,.62):bevelbox(m,EN,(0,.25,z),(3.07,.15,.062),.012)
    for x in (-1.45,1.45):bevelbox(m,EN,(x,.25,0),(.062,.15,1.3),.012)
    m.finish('KryptaTable')

def phone():
    m=Model();bevelbox(m,RU,(0,.075,0),(.36,.15,.29),.036)
    bevelbox(m,EN,(0,.155,0),(.32,.08,.23),.022)
    # Rotary dial and repeated round finger holes with actual layered geometry.
    m.tube(BR,(0,.19,-.025),(0,.213,-.025),.094,32)
    m.tube(IR,(0,.213,-.025),(0,.221,-.025),.079,32)
    for i in range(10):
        a=i*math.tau/10; x=.061*math.sin(a);z=-.025+.061*math.cos(a)
        m.tube(CR,(x,.222,z),(x,.228,z),.015,12)
        m.tube(RU,(x,.228,z),(x,.233,z),.009,10)
    m.tube(CR,(0,.223,-.025),(0,.232,-.025),.036,20)
    bevelbox(m,IR,(0,.222,.102),(.30,.075,.07),.021)
    for x in (-.13,.13):bevelbox(m,RU,(x,.228,.102),(.10,.10,.10),.025)
    # spiral cable: a visible coiled handset lead.
    for i in range(28):
        def p(j):return (.19+.006*math.cos(j*math.pi/3),.055+ .006*math.sin(j*math.pi/3),.11-j*.007)
        m.tube(RU,p(i),p(i+1),.005,5)
    m.finish('KryptaPhone')

for builder in (hatch,intercom,cabinet,relay,rack,table,phone):builder()
total=0
for obj in bpy.context.scene.objects:
    if obj.type!='MESH':continue
    obj.data.calc_loop_triangles();n=len(obj.data.loop_triangles);total+=n;print(obj.name,n)
assert total<24000,total
bpy.ops.export_scene.gltf(filepath=str(Path('Unity/Assets/Resources/AdventureCC0/KryptaProps.glb').resolve()),
                          export_apply=True,export_animations=False,export_yup=True)
print('Krypta triangles:',total)
