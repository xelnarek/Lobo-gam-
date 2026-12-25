// Executed by .NET only. Adapt Unity coroutine IO to local Firebase emulators.
// No production fallback. The game client's Firestore URLs, JSON and parsing run unchanged.
using System.Text.Json;

namespace UnityEngine
{
    public class MonoBehaviour {}
    public static class Mathf { public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b); }
    public static class Random { public static int Range(int a,int b)=>System.Random.Shared.Next(a,b); }
    public static class JsonUtility
    {
        private static readonly JsonSerializerOptions Options=new(){IncludeFields=true};
        public static string ToJson(object x)=>JsonSerializer.Serialize(x,Options);
        public static T FromJson<T>(string text)=>JsonSerializer.Deserialize<T>(text,Options);
    }
}

namespace UnityEngine.Networking
{
    public record UploadHandlerRaw(byte[] Bytes);
    public class DownloadHandlerBuffer { public string text; }
    public sealed class UnityWebRequest : IDisposable
    {
        public const string kHttpVerbPOST="POST";
        private static readonly HttpClient Http=new(new HttpClientHandler{AllowAutoRedirect=false});
        public static string EscapeURL(string text)=>Uri.EscapeDataString(text);
        public static UnityWebRequest Get(string url)=>new(url,"GET");
        public enum Result {Success, Failure}
        public Result result;
        public DownloadHandlerBuffer downloadHandler=new();
        public UploadHandlerRaw uploadHandler;
        public long responseCode;
        public int timeout;
        public string error;
        private readonly HttpRequestMessage request;
        private string contentType="application/json";
        public UnityWebRequest(string url,string method)
        {
            var uri=new Uri(url);
            string baseUrl=uri.Host switch
            {
                "identitytoolkit.googleapis.com"=>"http://127.0.0.1:9296/identitytoolkit.googleapis.com",
                "securetoken.googleapis.com"=>"http://127.0.0.1:9296/securetoken.googleapis.com",
                "firestore.googleapis.com"=>"http://127.0.0.1:8286",
                _=>throw new InvalidOperationException()
            };
            request=new(new HttpMethod(method),baseUrl+uri.PathAndQuery);
        }
        public void SetRequestHeader(string key,string value)
        {
            if(key=="Content-Type")contentType=value;else request.Headers.Add(key,value);
        }
        public object SendWebRequest()
        {
            if(uploadHandler!=null)
            {
                request.Content=new ByteArrayContent(uploadHandler.Bytes);
                request.Content.Headers.ContentType=new(contentType);
            }
            using var cancel=new CancellationTokenSource(TimeSpan.FromSeconds(timeout));
            using var resp=Http.Send(request,cancel.Token);
            responseCode=(int)resp.StatusCode;
            downloadHandler.text=resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            result=resp.IsSuccessStatusCode?Result.Success:Result.Failure;
            return null;
        }
        public void Dispose()=>request.Dispose();
    }
}
