"""Run: blender -b -t 2 -P measure_rafal_clearance.py -- Rafal.glb.
Counts overlapping evaluated triangle pairs, not visual proof of every frame.
"""
import bpy,sys,json
from mathutils.bvhtree import BVHTree
from mathutils import Vector
p=sys.argv[-1];bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=p)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
body=next(o for o in bpy.data.objects if o.name=='Casual2_Body')
legs=next(o for o in bpy.data.objects if o.name=='Casual2_Legs')
for t in arm.animation_data.nla_tracks:t.mute=True
def geom(o):
 ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();me.calc_loop_triangles();V=[ev.matrix_world@v.co for v in me.vertices];T=[(tuple(t.vertices),me.polygons[t.polygon_index].material_index) for t in me.loop_triangles];ev.to_mesh_clear();return V,T
for action in bpy.data.actions:
 arm.animation_data.action=action
 out=[]
 for frame in [0,8,16,24,32]:
  if frame>action.frame_range[1]:continue
  bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
  v,t=geom(body);lv,lt=geom(legs);shirt=[t for t,m in t if m==0];skin=[t for t,m in t if m==1]
  hs=BVHTree.FromPolygons(v,skin,all_triangles=True);hc=BVHTree.FromPolygons(v,shirt,all_triangles=True);hp=BVHTree.FromPolygons(lv,[t for t,m in lt],all_triangles=True)
  out.append((frame,len(hs.overlap(hc)),len(hp.overlap(hc)),len(hp.overlap(hs))))
 print(action.name,out)
