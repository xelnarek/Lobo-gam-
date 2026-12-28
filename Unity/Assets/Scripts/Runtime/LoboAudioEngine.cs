using System;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // Procedural audio synthesizer using AudioClip.Create (100% WebGL compatible, zero external files).
    public sealed class LoboAudioEngine : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioClip _heartbeatClip;
        private AudioClip _typeClip;
        private AudioClip _stampClip;
        private AudioClip _paperClip;
        private AudioClip _pinClip;
        private AudioClip _gavelClip;
        private AudioClip _alertClip;
        private AudioClip _knocking,_tideClip;
        private AudioSource _tideSource;
        private AudioSource _location;
        private AudioSource _adventureFoley;
        private readonly AudioClip[] _adventureSteps=new AudioClip[4];
        private AudioClip _adventurePet,_adventureFlutter;
        private int _adventureStepIndex;
        private float _nextAdventureFlutter;
        public bool AdventureSfxReady=>_initialized&&_audioUnlocked&&_sfxEnabled&&_sfxVolume>0f;


        private bool _sfxEnabled = true;
        private float _sfxVolume = 0.72f;
        private int _heat = 20;
        private float _nextHeartbeat;
        private bool _initialized;
        private bool _audioUnlocked;

        private const int SampleRate = 22050;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            try
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.loop = false;
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;

                _heartbeatClip = BuildHeartbeatClip();
                _typeClip = BuildTypeClip();
                _stampClip = BuildStampClip();
                _paperClip = BuildPaperClip();
                _pinClip = BuildPinClip();
                _gavelClip = BuildGavelClip();
                _alertClip = BuildAlertClip();
                var source=new GameObject("LOBO / Studio B / wall");
                source.transform.SetParent(transform,false);
                _location=source.AddComponent<AudioSource>();
                _location.playOnAwake=false;
                _location.spatialBlend=.85f;
                _location.dopplerLevel=0;
                _location.minDistance=5;
                _location.maxDistance=20;
                _knocking=KnockSequence();
            }
            catch (Exception error)
            {
                Debug.LogWarning("Procedural audio unavailable: " + error.Message);
            }
        }

        public void Configure(bool sfxEnabled, float sfxVolume, int heat)
        {
            _sfxEnabled = sfxEnabled;
            _sfxVolume = Mathf.Clamp01(sfxVolume);
            if(_tideSource!=null){
                _tideSource.volume=_sfxVolume*.67f;
                if(!sfxEnabled)_tideSource.Stop();
            }
            if(!AdventureSfxReady&&_adventureFoley!=null)_adventureFoley.Stop();
            _heat = Mathf.Clamp(heat, 0, 100);
        }

        private void Update()
        {
            if (!_initialized || !_audioUnlocked || !_sfxEnabled || _heartbeatClip == null) return;
            float bpm = LoboClientRules.HeartbeatBpm(_heat);
            if (bpm <= 0f) return;
            if (Time.unscaledTime >= _nextHeartbeat)
            {
                float interval = Mathf.Max(0.45f, 60f / bpm);
                _nextHeartbeat = Time.unscaledTime + interval;
                float gain = Mathf.Lerp(0.18f, 0.45f, Mathf.InverseLerp(45f, 98f, _heat));
                PlayClip(_heartbeatClip, gain);
            }
        }

        // Unity WebGL requires an explicit user gesture before starting audio.
        public void UnlockOnUserGesture()
        {
            if (!_initialized) Initialize();
            _audioUnlocked = true;
        }

        public void StopAll()
        {
            if (_sfxSource != null && _sfxSource.isPlaying) _sfxSource.Stop();
            if(_location!=null)_location.Stop();
            if(_tideSource!=null)_tideSource.Stop();
            if(_adventureFoley!=null)_adventureFoley.Stop();
        }

        private void OnDisable()
        {
            StopAll();
        }

        public void PlayTypewriter() => PlayClip(_typeClip, 0.22f);
        public void PlayStamp() => PlayClip(_stampClip, 0.55f);
        private AudioClip _lineHiss,_lineMotor;
        public void PlayLine000Noise(bool motor)
        {
            if(!AdventureSfxReady)return;
            var clip=motor?_lineMotor:_lineHiss;
            if(clip==null){
                const int hz=16000;
                int count=motor?hz*2:hz/3;
                var samples=new float[count];var rng=new System.Random(217);
                float low=0,phase=0;
                for(int i=0;i<count;i++){
                    float u=i/(float)count;
                    float hiss=(float)rng.NextDouble()*2-1;
                    low+=.1f*(hiss-low);
                    phase+=2*Mathf.PI*(88-47*u)/hz;
                    float body=motor?.34f*Mathf.Sin(phase)+.15f*Mathf.Sin(phase*2f)+low*.62f:
                        (hiss-low)*(.33f+.19f*Mathf.Sin(53*u));
                    samples[i]=body*Mathf.Clamp01(u*16)*Mathf.Clamp01((1-u)*3);
                }
                clip=AudioClip.Create(motor?"000 / diesel":"000 / szum",count,1,hz,false);
                clip.SetData(samples,0);
                if(motor)_lineMotor=clip;else _lineHiss=clip;
            }
            PlayClip(clip,motor?.47f:.32f);
        }

        public void PlayPaperFlip() => PlayClip(_paperClip, 0.34f);
        public void PlayPin() => PlayClip(_pinClip, 0.38f);
        public void PlayGavel() => PlayClip(_gavelClip, 0.58f);
        public void PlayAlert() => PlayClip(_alertClip, 0.44f);

        private void PlayClip(AudioClip clip, float gain)
        {
            if (!_audioUnlocked || !_sfxEnabled || _sfxSource == null || clip == null) return;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(gain * _sfxVolume));
        }

        private bool AdventureFoleyReady()
        {
            if(!AdventureSfxReady)return false;
            if(_adventureFoley==null){
                _adventureFoley=gameObject.AddComponent<AudioSource>();
                _adventureFoley.playOnAwake=false;_adventureFoley.loop=false;_adventureFoley.spatialBlend=0f;
            }
            return true;
        }

        public void PlayAdventureStep(bool soft,bool sprint,bool speech)
        {
            if(!AdventureFoleyReady()||_adventureFoley.isPlaying)return;
            int index=(soft?2:0)+(_adventureStepIndex++&1);
            if(_adventureSteps[index]==null)_adventureSteps[index]=BuildAdventureFoley(index);
            _adventureFoley.PlayOneShot(_adventureSteps[index],_sfxVolume*(sprint?.26f:.19f)*(speech?.35f:1f));
        }

        public void PlayAdventurePet()
        {
            if(!AdventureFoleyReady()||_adventureFoley.isPlaying)return;
            if(_adventurePet==null)_adventurePet=BuildAdventureFoley(4);
            _adventureFoley.PlayOneShot(_adventurePet,_sfxVolume*.16f);
        }

        public void PlayAdventurePigeonFlutter()
        {
            if(Time.unscaledTime<_nextAdventureFlutter||!AdventureFoleyReady()||_adventureFoley.isPlaying)return;
            _nextAdventureFlutter=Time.unscaledTime+2.6f;
            if(_adventureFlutter==null)_adventureFlutter=BuildAdventureFoley(5);
            _adventureFoley.PlayOneShot(_adventureFlutter,_sfxVolume*.20f);
        }

        // Short original non-musical foley, generated lazily in RAM from seeded noise.
        private static AudioClip BuildAdventureFoley(int kind)
        {
            float duration=kind<4?.19f:kind==4?.31f:.49f;
            var samples=new float[Mathf.RoundToInt(SampleRate*duration)];
            var random=new System.Random(6809+kind*121);
            float low=0,air=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)SampleRate;
                float white=(float)random.NextDouble()*2f-1f;
                low+=(white-low)*.065f;air+=(white-air)*.43f;
                float v;
                if(kind<4){
                    bool soft=kind>=2;
                    float strike=Mathf.Min(1,t*180f)*Mathf.Exp(-t*(soft?21f:29f));
                    float toe=Mathf.Max(0,t-.061f);
                    float scuff=Mathf.Min(1,toe*100f)*Mathf.Exp(-toe*34f);
                    v=strike*(.44f*low+.24f*air+(!soft?.15f*white:0))+
                      scuff*(soft?.35f:.23f)*(air-low);
                }else if(kind==4){
                    v=.55f*(air-low)*Mathf.Pow(Mathf.Sin(Mathf.PI*t/duration),2)*(.62f+.38f*Mathf.Sin(t*49f));
                }else{
                    float flap=0;
                    for(int n=0;n<3;n++){
                        float age=t-n*.14f;
                        if(age>=0f&&age<.13f)flap+=Mathf.Sin(Mathf.PI*age/.13f);
                    }
                    v=flap*(.43f*(air-low)+.16f*white+.13f*low);
                }
                samples[i]=Mathf.Clamp(v*Mathf.Clamp01((duration-t)*130f),-1f,1f);
            }
            var clip=AudioClip.Create("LOBO / ambient foley "+kind,samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);return clip;
        }

        public void PlayTide()
        {
            if(!_audioUnlocked||!_sfxEnabled||_sfxVolume<=0||_sfxSource==null)return;
            if(_tideSource==null){
                _tideSource=gameObject.AddComponent<AudioSource>();
                _tideSource.playOnAwake=false;_tideSource.loop=false;_tideSource.spatialBlend=0;
            }
            if(_tideClip==null)_tideClip=BuildTideClip();
            _tideSource.clip=_tideClip;_tideSource.volume=_sfxVolume*.67f;_tideSource.Play();
        }

        // A draining pipe, filtered surf and three impacts with short wall echoes.
        // Generated once in memory, no network fetch or WebGL data asset.
        private static AudioClip BuildTideClip(){
            var samples=new float[SampleRate*4];
            var random=new System.Random(1515);
            float low=0,air=0,phase=0;
            const float tau=2*Mathf.PI;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)SampleRate;
                float noise=(float)random.NextDouble()*2-1;
                low+=(noise-low)*.028f;air+=(noise-air)*.26f;
                phase+=tau*(89-10*t+2*Mathf.Sin(3.2f*t))/SampleRate;
                float swell=Mathf.Sin(Mathf.PI*t/4);
                float y=swell*(.16f*Mathf.Sin(phase)+.093f*Mathf.Sin(phase*2.015f)+.53f*low+.11f*air);
                for(int n=0;n<3;n++){
                    float age=t-(.78f+n*.84f);
                    if(age<0||age>.72f)continue;
                    float strike=Mathf.Min(1,age*480)*Mathf.Exp(-age*8);
                    y+=strike*(.32f*Mathf.Sin(tau*(173-n*14)*age)+.17f*Mathf.Sin(tau*433*age)+.18f*air);
                    if(i>=3528&&age>.16f)y+=samples[i-3528]*.19f;
                }
                samples[i]=Mathf.Clamp(y,-.85f,.85f);
            }
            var clip=AudioClip.Create("Ikara 15 / Zaległy przypływ",samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);return clip;
        }

        public void Knock(Vector3 position)
        {
            if(!_audioUnlocked || !_sfxEnabled || _location==null || _knocking==null)return;
            _location.transform.position=position;
            _location.PlayOneShot(_knocking,_sfxVolume);
        }

        private static AudioClip KnockSequence()
        {
            var samples=new float[SampleRate*2];
            var noise=new System.Random(271);
            foreach(float onset in new[]{.08f,.37f,1.12f})
            {
                int first=(int)(onset*SampleRate);
                for(int n=0;n<SampleRate/3;n++)
                {
                    float t=n/(float)SampleRate;
                    float impact=(float)(noise.NextDouble()-.5)*Mathf.Exp(-t*150);
                    float plate=Mathf.Sin(874*t)*.58f+Mathf.Sin(2630*t)*.18f;
                    samples[first+n]+=impact*.42f+plate*Mathf.Exp(-t*21);
                }
            }
            var clip=AudioClip.Create("LOBO / Chłodnia B",samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        private static AudioClip BuildHeartbeatClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.42f);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float beat1 = t < 0.14f ? Mathf.Exp(-t * 28f) * Mathf.Sin(2f * Mathf.PI * 52f * t) : 0f;
                float beat2 = (t > 0.18f && t < 0.36f)
                    ? Mathf.Exp(-(t - 0.18f) * 32f) * Mathf.Sin(2f * Mathf.PI * 46f * (t - 0.18f)) * 0.72f
                    : 0f;
                data[i] = Mathf.Clamp((beat1 + beat2) * 0.9f, -1f, 1f);
            }
            var clip = AudioClip.Create("LOBO Heartbeat", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildTypeClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.045f);
            var data = new float[length];
            var rng = new System.Random(101);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 140f);
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.65f + Mathf.Sin(2f * Mathf.PI * 980f * t) * 0.35f;
                data[i] = click * env * 0.55f;
            }
            var clip = AudioClip.Create("LOBO Type", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildStampClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.22f);
            var data = new float[length];
            var rng = new System.Random(202);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float thud = Mathf.Exp(-t * 22f) * Mathf.Sin(2f * Mathf.PI * (120f - t * 220f) * t);
                float slap = Mathf.Exp(-t * 65f) * (float)(rng.NextDouble() * 2.0 - 1.0) * 0.55f;
                data[i] = Mathf.Clamp((thud * 0.8f + slap) * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("LOBO Stamp", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildPaperClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.16f);
            var data = new float[length];
            var rng = new System.Random(303);
            float prev = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                float env = Mathf.Sin(t * Mathf.PI);
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = w - prev * 0.65f;
                prev = w;
                data[i] = Mathf.Clamp(hp * env * 0.35f, -0.8f, 0.8f);
            }
            var clip = AudioClip.Create("LOBO Paper", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildPinClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.11f);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 48f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 2140f * t) * 0.4f) * env * 0.42f;
            }
            var clip = AudioClip.Create("LOBO Pin", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildGavelClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.36f);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 14f);
                float body = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.3f;
                data[i] = Mathf.Clamp(body * env * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("LOBO Gavel", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildAlertClip()
        {
            int length = Mathf.RoundToInt(SampleRate * 0.32f);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float freq = t < 0.16f ? 620f : 440f;
                float env = Mathf.Exp(-((t % 0.16f) * 14f));
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            }
            var clip = AudioClip.Create("LOBO Alert", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
