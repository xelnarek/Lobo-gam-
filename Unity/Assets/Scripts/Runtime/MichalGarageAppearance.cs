using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // One instance-local mesh, never another serialized rig/animation prefab.
    // The source is the existing CC0 actor; raw positions are in its pinned bind space.
    public static class MichalGarageAppearance
    {
        private static float Smooth(float a,float b,float value){var t=Mathf.Clamp01((value-a)/(b-a));return t*t*(3-2*t);}
        private static Vector2 Tile(float u,float v,int x,int y)=>new Vector2((x+1+126*Mathf.Clamp01(u))/256f,1f-(y+1+126*Mathf.Clamp01(v))/256f);
        private static float Angle(Vector3 p,float yOffset)=>.5f+Mathf.Abs(Mathf.Atan2(p.x,-(p.y-yOffset)))/(2*Mathf.PI);
        private static Vector2 SkinUv(Vector3 p)=>p.z<.0406f?Tile(.5f,.96f,0,0):Tile(Angle(p,.0002f),Mathf.Clamp((.0475f-p.z)/.007f*.82f,0,.81f),0,0);
        private static Vector2 HairUv(Vector3 p)=>Tile(Angle(p,.0002f),(.0485f-p.z)/.0052f,128,0);
        private static Vector2 ShirtUv(Vector3 p)=>Tile(Angle(p,0),(.0408f-p.z)/.016f,0,128);
        private static Vector2 SleeveUv(Vector3 p)=>Tile(.19f+.13f*Mathf.Sin(p.y*880),Mathf.Clamp((.0203f-Mathf.Abs(p.x))/.015f,.19f,.91f),0,128);
        private static int Slot(Material[] materials,string name){for(int i=0;i<materials.Length;i++)if(materials[i]!=null&&string.Equals(materials[i].name,name,StringComparison.OrdinalIgnoreCase))return i;return -1;}
        private static float ArmWeight(BoneWeight w,bool[] arm)
        {
            return (arm[w.boneIndex0]?w.weight0:0)+(arm[w.boneIndex1]?w.weight1:0)+(arm[w.boneIndex2]?w.weight2:0)+(arm[w.boneIndex3]?w.weight3:0);
        }
        public static bool TryApply(GameObject model,Texture2D atlas,out Mesh created,out Material styled,out int sleeveTriangles)
        {
            created=null;styled=null;sleeveTriangles=0;
            if(model==null||atlas==null||atlas.width!=256||atlas.height!=256)return false;
            var shader=Shader.Find("Standard");if(shader==null)return false;
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var source=renderer.sharedMesh;var materials=renderer.sharedMaterials;
                if(source==null||!source.isReadable||source.blendShapeCount!=0||source.subMeshCount!=materials.Length)continue;
                int shirt=Slot(materials,"Shirt"),skin=Slot(materials,"Skin"),hair=Slot(materials,"Hair");
                if(shirt<0||skin<0||hair<0)continue;
                var positions=source.vertices;var normals=source.normals;var weights=source.boneWeights;var uv=source.uv;
                var tangents=source.tangents;var colors=source.colors32;
                var bones=renderer.bones;var arm=new bool[bones.Length];
                for(int i=0;i<arm.Length;i++)arm[i]=bones[i]!=null&&bones[i].name.Contains("Arm.");
                if(positions.Length!=weights.Length||positions.Length!=normals.Length||arm.Length==0)continue;
                // The original glTF bind coordinates use centimetre-scaled Z up;
                // its mesh transform rotates Z up into the game world. Refuse an
                // incompatible source rather than corrupting any other character.
                if(source.bounds.max.z<.047f||source.bounds.max.z>.050f||source.bounds.size.x<.050f||source.bounds.size.x>.055f){Debug.LogWarning("Garage rig bounds: "+source.bounds);continue;}
                var vs=new List<Vector3>(positions);var ns=new List<Vector3>(normals);var ws=new List<BoneWeight>(weights);
                var us=new List<Vector2>(uv.Length==positions.Length?uv:new Vector2[positions.Length]);
                var ts=tangents.Length==positions.Length?new List<Vector4>(tangents):null;
                var cs=colors.Length==positions.Length?new List<Color32>(colors):null;
                var indices=new List<int[]>(materials.Length);
                for(int i=0;i<materials.Length;i++)indices.Add(source.GetTriangles(i));
                foreach(var k in indices[shirt])us[k]=ShirtUv(positions[k]);
                foreach(var k in indices[skin])us[k]=SkinUv(positions[k]);
                foreach(var k in indices[hair]){
                    var p=positions[k];us[k]=HairUv(p);
                    float edge=Smooth(.00165f,.0025f,Mathf.Abs(p.x))*(1-Smooth(.04545f,.0466f,p.z));
                    p.x*=1-.042f*edge;
                    p.y=.00034f+(p.y-.00034f)*(1-.018f*(1-Smooth(.0452f,.0464f,p.z)));
                    vs[k]=p;
                }
                var sleeves=new List<int>();var exposed=new List<int>();var remap=new Dictionary<int,int>();
                var skinIndices=indices[skin];
                for(int i=0;i<skinIndices.Length;i+=3){
                    int a=skinIndices[i],b=skinIndices[i+1],c=skinIndices[i+2];
                    var p=positions[a];var q=positions[b];var r=positions[c];var centre=(p+q+r)/3f;
                    float max= Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(q.x),Mathf.Abs(r.x));
                    bool sleeve=max<.02030f&&Mathf.Abs(centre.x)>.0078f&&centre.z>.033f&&centre.z<.041f&&
                        (ArmWeight(weights[a],arm)+ArmWeight(weights[b],arm)+ArmWeight(weights[c],arm))/3f>.38f;
                    if(!sleeve){exposed.Add(a);exposed.Add(b);exposed.Add(c);continue;}
                    foreach(int k in new[]{a,b,c}){
                        if(!remap.TryGetValue(k,out int mapped)){
                            mapped=vs.Count;remap.Add(k,mapped);vs.Add(positions[k]);ns.Add(normals[k]);ws.Add(weights[k]);us.Add(SleeveUv(positions[k]));if(ts!=null)ts.Add(tangents[k]);if(cs!=null)cs.Add(colors[k]);
                        }
                        sleeves.Add(mapped);
                    }
                }
                if(sleeves.Count/3!=127){Debug.LogWarning("Garage rig sleeve triangles: "+sleeves.Count/3);continue;}
                indices[skin]=exposed.ToArray();
                var shirtIndices=new List<int>(indices[shirt]);shirtIndices.AddRange(sleeves);indices[shirt]=shirtIndices.ToArray();
                var mesh=new Mesh{name="LOBO / Michał od garażu / local mesh",indexFormat=source.indexFormat};
                mesh.SetVertices(vs);mesh.SetNormals(ns);mesh.SetUVs(0,us);if(ts!=null)mesh.SetTangents(ts);if(cs!=null)mesh.SetColors(cs);mesh.boneWeights=ws.ToArray();mesh.bindposes=source.bindposes;
                mesh.subMeshCount=indices.Count;
                for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i,false);
                mesh.bounds=source.bounds;
                var mat=new Material(shader){name="GarageStyle",mainTexture=atlas,color=Color.white};
                mat.SetFloat("_Metallic",0);mat.SetFloat("_Glossiness",.12f);
                materials[skin]=mat;materials[shirt]=mat;materials[hair]=mat;
                renderer.sharedMesh=mesh;renderer.sharedMaterials=materials;
                created=mesh;styled=mat;sleeveTriangles=sleeves.Count/3;return true;
            }
            return false;
        }
    }
}
