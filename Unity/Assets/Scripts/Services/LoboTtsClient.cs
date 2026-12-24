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
                _source.Stop();
                _source.PlayOneShot(clip);
            }
        }

        public void Stop()
        {
            if (_source != null) _source.Stop();
        }
    }
}
