using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Lobo.UnityRuntime
{
    // Baked non-legacy GLTF clips imported in the Editor. No network or controller
    // dependency when a WebGL player runs. The graph lives only in this chapter.
    public sealed class AdventureModelMotion : MonoBehaviour
    {
        private AnimationClip[] _clips;
        private PlayableGraph _graph;
        private AnimationClipPlayable _play;
        private AnimationClip _current;
        private Animator _animator;
        private Animation _legacy;
        private float _oneShotUntil;
        private bool _loop;
        private Transform _rightArm,_rightFore;
        private Quaternion _armBase,_foreBase;
        private float _swingStart=-100f;
        private bool _armOverride;

        public static AdventureModelMotion Attach(GameObject wrapper,string resource)
        {
            var motion=wrapper.AddComponent<AdventureModelMotion>();
            motion._clips=Resources.LoadAll<AnimationClip>(resource);
            var model=wrapper.transform.GetChild(0).gameObject;
            motion._animator=model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            motion._animator.applyRootMotion=false;
            motion._legacy=model.GetComponentInChildren<Animation>();
            foreach(var bone in model.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name.EndsWith("RightArm",StringComparison.OrdinalIgnoreCase))motion._rightArm=bone;
                if(bone.name.EndsWith("RightForeArm",StringComparison.OrdinalIgnoreCase))motion._rightFore=bone;
            }
            if(motion._rightArm!=null)motion._armBase=motion._rightArm.localRotation;
            if(motion._rightFore!=null)motion._foreBase=motion._rightFore.localRotation;
            motion.Locomotion("idle");
            return motion;
        }

        private AnimationClip Find(string id)
        {
            if(_clips==null)return null;
            foreach(var clip in _clips)
            {
                string n=clip.name.ToLowerInvariant();
                if(n==id || n.EndsWith("|"+id) || n.StartsWith(id+"_") || n.EndsWith("_"+id))return clip;
            }
            return null;
        }
        public void Locomotion(string id)
        {
            if(Time.unscaledTime<_oneShotUntil)return;
            Play(id,true);
        }
        public void OneShot(string id,float seconds)
        {
            _oneShotUntil=Time.unscaledTime+seconds;
            if(id=="punch" && Find(id)==null)
            {
                _swingStart=Time.unscaledTime;
                _armOverride=true;
                return;
            }
            Play(id,false);
        }
        private void Play(string id,bool loop)
        {
            var clip=Find(id);
            if(clip==null)
            {
                // In the supplied realistic human model idle is a relaxed walk
                // frame held still, rather than a looping walk while stationary.
                if(id=="idle" && Find("walk") is AnimationClip walk)
                {
                    if(_current==walk && !_loop)return;
                    Select(walk,false);if(_graph.IsValid())_play.SetSpeed(0);
                }
                return;
            }
            if(clip==_current && loop==_loop)return;
            Select(clip,loop);
        }
        private void Select(AnimationClip clip,bool loop)
        {
            if(_graph.IsValid())_graph.Destroy();
            _current=clip;_loop=loop;
            if(clip.legacy)
            {
                if(_legacy!=null){_legacy.wrapMode=loop?WrapMode.Loop:WrapMode.Once;_legacy.Play(clip.name);}
                return;
            }
            _graph=PlayableGraph.Create("LOBO adventure movement");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output=AnimationPlayableOutput.Create(_graph,"Character",_animator);
            _play=AnimationClipPlayable.Create(_graph,clip);
            _play.SetApplyFootIK(false);
            output.SetSourcePlayable(_play);
            _graph.Play();
        }
        private void LateUpdate()
        {
            if(_loop && _graph.IsValid() && _current!=null && _current.length>.01f && _play.GetTime()>=_current.length)
                _play.SetTime(_play.GetTime()%_current.length);
            if(!_armOverride)return;
            float t=(Time.unscaledTime-_swingStart)/.4f;
            if(t>=1){_armOverride=false;return;}
            float swing=Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
            if(_rightArm!=null)_rightArm.localRotation=_armBase*Quaternion.Euler(-65*swing,0,-30*swing);
            if(_rightFore!=null)_rightFore.localRotation=_foreBase*Quaternion.Euler(-65*swing,0,0);
        }
        private void OnDestroy(){if(_graph.IsValid())_graph.Destroy();}
    }
}
