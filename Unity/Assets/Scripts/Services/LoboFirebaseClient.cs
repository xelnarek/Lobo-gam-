using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Lobo.UnityRuntime
{
    [Serializable]
    public sealed class LoboFirebasePublicConfig
    {
        public string projectId;
        public string appId;
        public string apiKey;
        public string authDomain;
        public string storageBucket;
        public string messagingSenderId;
    }

    [Serializable]
    internal sealed class FirebaseAnonymousRequest
    {
        public bool returnSecureToken = true;
    }

    [Serializable]
    internal sealed class FirebaseAnonymousResponse
    {
        public string localId;
        public string idToken;
        public string refreshToken;
        public string expiresIn;
    }

    public sealed class LoboFirebaseIdentity
    {
        public string Uid { get; private set; }
        public string IdToken { get; private set; }

        public LoboFirebaseIdentity(string uid, string idToken)
        {
            Uid = uid;
            IdToken = idToken;
        }
    }

    /// <summary>
    /// Firebase Identity Toolkit REST sign-in for local Pass & Play seats.
    /// The API key is the public Firebase web-app key, not an admin secret.
    /// Every seat gets its own anonymous identity so the existing server can
    /// authorize unsealing only that seat's own sealed role.
    /// </summary>
    public sealed class LoboFirebaseClient : MonoBehaviour
    {
        private const string SignUpEndpoint = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=";
        private LoboFirebasePublicConfig _config;

        public bool IsConfigured
        {
            get { return _config != null && !string.IsNullOrEmpty(_config.apiKey); }
        }

        public void Configure(LoboFirebasePublicConfig config)
        {
            _config = config;
        }

        public System.Collections.IEnumerator SignInAnonymously(
            Action<LoboFirebaseIdentity> onSuccess,
            Action<string> onError)
        {
            if (!IsConfigured)
            {
                onError?.Invoke("Brak publicznej konfiguracji Firebase.");
                yield break;
            }

            string url = SignUpEndpoint + UnityWebRequest.EscapeURL(_config.apiKey);
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new FirebaseAnonymousRequest()));

            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 20;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string detail = request.downloadHandler != null ? request.downloadHandler.text : request.error;
                    onError?.Invoke("Firebase Auth " + request.responseCode + ": " + detail);
                    yield break;
                }

                FirebaseAnonymousResponse response =
                    JsonUtility.FromJson<FirebaseAnonymousResponse>(request.downloadHandler.text);

                if (response == null ||
                    string.IsNullOrEmpty(response.localId) ||
                    string.IsNullOrEmpty(response.idToken))
                {
                    onError?.Invoke("Firebase zwrócił niekompletną sesję anonimową.");
                    yield break;
                }

                onSuccess?.Invoke(new LoboFirebaseIdentity(response.localId, response.idToken));
            }
        }
    }
}
