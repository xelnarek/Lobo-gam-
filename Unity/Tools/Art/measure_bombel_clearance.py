import bpy,sys,json
from mathutils.bvhtree import BVHTree
from mathutils import Vector,Matrix
import math
p=sys.argv[-1]; correction="--correct" in sys.argv;bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=p)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); body=next(o for o in bpy.data.objects if o.name=='Casual2_Body');legs=next(o for o in bpy.data.objects if o.name=='Casual2_Legs');
print('materials',[(i,m.name) for i,m in enumerate(body.data.materials)])
for track in arm.animation_data.nla_tracks:track.mute=True

def geom(o):
 ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); mesh=ev.to_mesh(); mesh.calc_loop_triangles();vs=[ev.matrix_world@v.co for v in mesh.vertices];tri=[(tuple(t.vertices),mesh.polygons[t.polygon_index].material_index) for t in mesh.loop_triangles];ev.to_mesh_clear();return vs,tri
for act in bpy.data.actions:
 arm.animation_data.action=act
 out=[]
 for frame in [0,8,16,24,32]:
  if frame>act.frame_range[1]:continue
  bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
  # Same conditional arm correction planned for Unity: only low upper arms,
  # rotate away from torso using world forward (Blender Y axis).
  for side in ((-1,1) if correction else ()):
   suffix='L' if side>0 else 'R';pa=arm.pose.bones['UpperArm.'+suffix];elbow=arm.pose.bones['LowerArm.'+suffix]
   shoulder=arm.matrix_world@pa.head;ep=arm.matrix_world@elbow.head;direction=(ep-shoulder).normalized()
   down=max(0,min(1,(-direction.z-.45)/.45));outward=direction.x*side
   amount=10*down*max(0,min(1,(.74-outward)/.44))
   rot=Matrix.Rotation(math.radians(-side*amount),4,'Y'); world=arm.matrix_world@pa.matrix; q=world.translation.copy();world=Matrix.Translation(q)@rot@Matrix.Translation(-q)@world;pa.matrix=arm.matrix_world.inverted()@world
  bpy.context.view_layer.update();bv,bt=geom(body);lv,lt=geom(legs)
  skin=[idx for idx,m in enumerate(body.data.materials) if 'skin' in m.name.lower()];
  if not skin:print('no skin');break
  hand=[t for t,m in bt if m in skin and max(v.z for v in [bv[i] for i in t])<1.4]
  # Look specifically at the hand/pants intersection using full evaluated geometry.
  dress=[t for t,m in bt if m not in skin]; pants=[tuple(i+len(bv) for i in t) for t,m in lt]
  if not hand: print('no hand',min(v.z for v in bv),max(v.z for v in bv));break
  h=BVHTree.FromPolygons(bv,hand,all_triangles=True); c=BVHTree.FromPolygons(bv+lv,dress+pants,all_triangles=True)
  hits=h.overlap(c);out.append((frame,len(hits)))
 print(act.name,out)
