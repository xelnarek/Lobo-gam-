using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Lobo.UnityRuntime
{
    [Serializable]
    internal sealed class LoboTtsRequest
    {
        public string text;
        public string narrator = "noir";
        public float rate = 1f;
    }

    /// <summary>
    /// Plays server-generated Polish Gemini TTS audio. The API key remains
    /// on the Next.js server; Unity receives only a WAV response.
    /// </summary>
    public sealed class LoboTtsClient : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _activeClip;
        private bool _ownsActiveClip;
        private int _generation;

        public bool PreparedPlaybackActive => _source!=null && _activeClip!=null && !_ownsActiveClip && _source.isPlaying;
        public bool PreparedNarrationAvailable => Resources.Load<TextAsset>("Narration/index") != null;
        private bool TryGetPrepared(string resourceKey,string expectedText,out AudioClip clip)
        {
            clip=null;
            if(string.IsNullOrEmpty(resourceKey)||string.IsNullOrWhiteSpace(expectedText))return false;
            TextAsset transcript=Resources.Load<TextAsset>(resourceKey+"_text");
            if(transcript==null || !string.Equals(transcript.text.Trim(),expectedText.Trim(),StringComparison.Ordinal))return false;
            clip=Resources.Load<AudioClip>(resourceKey);
            return clip!=null && clip.samples>0;
        }

        public bool HasPreparedClip(string resourceKey,string expectedText)
            => TryGetPrepared(resourceKey,expectedText,out _);

        public bool TryPlayPreparedClip(string resourceKey,string expectedText,float volume,float rate)
        {
            if(_source==null || !TryGetPrepared(resourceKey,expectedText,out AudioClip clip))return false;
            Stop();
            _source.volume=Mathf.Clamp01(volume);
            _source.pitch=Mathf.Clamp(rate,.75f,1.35f);
            _activeClip=clip;
            _ownsActiveClip=false;
            _source.clip=clip;
            _source.Play();
            return true;
        }

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.9f;
        }

        public IEnumerator Speak(
            string apiBaseUrl,
            string text,
            string narrator,
            float rate,
            float volume,
            Action<string> onError = null)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;
            Stop();
            int generation = _generation;
            string safeText = text.Trim();
            if (safeText.Length > 2400) safeText = safeText.Substring(0, 2400);

            string url = new Uri(new Uri(apiBaseUrl), "api/tts").ToString();
            var payload = new LoboTtsRequest
            {
                text = safeText,
                narrator = string.IsNullOrWhiteSpace(narrator) ? "noir" : narrator,
                rate = Mathf.Clamp(rate, 0.75f, 1.35f)
            };
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerAudioClip(url, AudioType.WAV);
                request.timeout = 45;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "audio/wav");

                yield return request.SendWebRequest();

                if (generation != _generation) yield break;
                if (request.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke("Lektor AI: " + request.responseCode + " " + request.error);
                    yield break;
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
                if (clip == null || clip.samples <= 0)
                {
                    onError?.Invoke("Lektor AI zwrócił pusty plik audio.");
                    yield break;
                }

                _source.volume = Mathf.Clamp01(volume);
                _source.pitch = 1f;
                _activeClip = clip;
                _ownsActiveClip = true;
                _source.clip = clip;
                _source.Play();
            }
        }

        public void ApplyPlaybackSettings(float volume,float rate)
        {
            if(_source==null)return;
            _source.volume=Mathf.Clamp01(volume);
            if(_activeClip!=null && !_ownsActiveClip)_source.pitch=Mathf.Clamp(rate,.75f,1.35f);
        }

        private void OnDestroy() { Stop(); }

        public void Stop()
        {
            ++_generation; // a delayed network response cannot play after a later action or mute
            if (_source != null) { _source.Stop(); _source.clip = null; }
            if (_activeClip != null && _ownsActiveClip) Destroy(_activeClip);
            _activeClip = null;
            _ownsActiveClip = false;
        }
    }
}
