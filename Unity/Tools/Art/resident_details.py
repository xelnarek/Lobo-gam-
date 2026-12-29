"""Original joint-local resident accessories, metres; preserve all character rigs."""
from pathlib import Path
import math,sys
import bpy
import bmesh
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from streetscape import Model,MATS
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for name,c,m,r in [
 ('ResidentFrame',(.19,.16,.13),.50,.38),('ResidentMetal',(.55,.53,.45),.65,.42),
 ('ResidentRubber',(.09,.11,.14),.0,.82),('ResidentTrim',(.18,.37,.45),.04,.55),
 ('ResidentCloth',(.36,.34,.30),0,.87),('ResidentSeam',(.21,.21,.18),0,.92),
 ('ResidentWicker',(.62,.43,.24),0,.8),('ResidentWickerDark',(.42,.28,.14),0,.85),
 ('ResidentLining',(.26,.26,.23),0,.91)
]:
 mat=bpy.data.materials.new(name);mat.diffuse_color=tuple(x**2.2 for x in c)+(1,);mat.metallic=m;mat.roughness=r;MATS[name]=mat
FR,ME,RU,TR,CL,SE,WI,WD,LI=['Resident'+n for n in ('Frame','Metal','Rubber','Trim','Cloth','Seam','Wicker','WickerDark','Lining')]

def ringtube(model,mat,points,r,n=7):
 for a,b in zip(points,points[1:]+points[:1]): model.tube(mat,a,b,r,n)

def glasses():
 m=Model()
 for side in (-1,1):
  x=side*.035
  # The lens region remains open; a real rounded rim, twist hinge and temple.
  pts=[(x+.032*math.copysign(abs(math.cos(a))**.62,math.cos(a)),.024*math.copysign(abs(math.sin(a))**.62,math.sin(a)),0)
       for a in [i*math.tau/24 for i in range(24)]]
  ringtube(m,FR,pts,.0024,7)
  m.tube(ME,(side*.066,.005,0),(side*.075,.005,0),.003,9)
  coords=[(side*.075,.005,0),(side*.078,.005,-.018),(side*.081,.001,-.059),(side*.075,-.014,-.088)]
  for a,b in zip(coords,coords[1:]):m.tube(FR,a,b,.0025,8)
 m.tube(ME,(-.006,.010,0),(.006,.010,0),.0025,8)
 m.tube(ME,(-.008,.007,0),(-.003,.010,0),.0022,8)
 m.tube(ME,(.008,.007,0),(.003,.010,0),.0022,8)
 m.finish('ResidentGlasses')

def headphones():
 m=Model()
 for side in (-1,1):
  # Layered padding, enamel shell, visible adjustment rail.
  for a,b,r,mat in [(side*.086,side*.102,.032,RU),(side*.102,side*.121,.037,TR),(side*.121,side*.129,.031,RU)]:
   m.tube(mat,(a,.056,0),(b,.056,0),r,24)
  m.tube(ME,(side*.123,.085,0),(side*.107,.123,0),.006,9)
  m.tube(RU,(side*.107,.123,0),(side*.092,.145,0),.009,10)
 # True curved headband fitted to the same metre offset as the current head accessories.
 pts=[(.107*math.cos(i*math.pi/28),.061+.116*math.sin(i*math.pi/28),0) for i in range(29)]
 for a,b in zip(pts,pts[1:]):m.tube(RU,a,b,.010,9)
 pts=[(.100*math.cos(i*math.pi/28),.061+.106*math.sin(i*math.pi/28),0) for i in range(29)]
 for a,b in zip(pts,pts[1:]):m.tube(TR,a,b,.005,7)
 m.finish('ResidentHeadphones')

def cap(flat=False):
 m=Model()
 def ring(y,rx,rz,front=0):
  return [(rx*math.cos(i*math.tau/40),y,front+rz*math.sin(i*math.tau/40)) for i in range(40)]
 profile= [( .081,.095,.102,0),(.094,.112,.116,0),(.113,.114,.117,0)]
 if flat:profile +=[(.134,.124,.119,.012),(.158,.116,.109,.019),(.169,.071,.068,.025),(.172,.015,.013,.028)]
 else:profile +=[(.143,.112,.113,0),(.181,.092,.099,0),(.205,.062,.074,0),(.219,.014,.017,0)]
 m.rings(CL,[ring(*r) for r in profile],True)
 m.rings(SE,[ring(.083,.098,.105),ring(.090,.114,.119),ring(.111,.115,.120)],True)
 for j in range(40):
  a=j*math.tau/40;x=.1135*math.cos(a);z=.1185*math.sin(a)
  m.tube(SE,(x,.092,z),(x*.998,.108,z*.998),.0014,5)
 if flat:
  rows=[]
  for t in (0,.25,.5,.75,1):
   row=[]
   for i in range(21):
    a=math.pi*i/20;row.append((.092*math.cos(a),.106-.013*t,.027+.072*(.8+t*.9)*math.sin(a)))
   rows.append(row+[(x,y-.006,z) for x,y,z in reversed(row)])
  m.rings(SE,rows,False)
 m.finish('ResidentFlatCap' if flat else 'ResidentBeanie')

def basket():
 m=Model()
 # Oval bottom and open, slightly tapered woven sides. No opaque box.
 def pt(a,y,rx,rz):return (rx*math.cos(a),y,rz*math.sin(a))
 for y,rx,rz in [(-.075,.064,.089),(-.05,.075,.105),(-.026,.080,.110),(0,.085,.114),(.028,.090,.119),(.056,.093,.122)]:
  pts=[pt(i*math.tau/32,y,rx,rz) for i in range(32)]
  ringtube(m,WI if y<.05 else WD,pts,.006,6)
 for i in range(32):
  a=i*math.tau/32
  m.tube(WD,pt(a,-.075,.064,.089),pt(a,.056,.093,.122),.0036,6)
 for j in range(9):
  x=(j-4)*.014;z=.088*math.sqrt(max(0,1-(x/.067)**2))
  m.tube(WI,(x,-.078,-z),(x,-.078,z),.006,6)
 # Wrapped handle arcs across the narrow axis; made from a real bent rod.
 pts=[(.093*math.cos(i*math.pi/24),.056+.128*math.sin(i*math.pi/24),.015) for i in range(25)]
 for a,b in zip(pts,pts[1:]):m.tube(WD,a,b,.0075,8)
 m.finish('ResidentBasket')

glasses();headphones();cap();cap(True);basket()
total=0
for obj in bpy.context.scene.objects:
 obj.data.calc_loop_triangles();tris=len(obj.data.loop_triangles);total+=tris;print(obj.name,tris)
assert total<22000,total
bpy.ops.export_scene.gltf(filepath=str(Path('Unity/Assets/Resources/AdventureCC0/ResidentDetails.glb').resolve()),export_apply=True,export_animations=False,export_yup=True)
print('Resident details triangles',total)
