using System;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PinFootball.Runtime.Backend
{
    // Thin client for Firebase Cloud Functions v2 callable endpoints. We avoid importing the
    // Firebase Functions Unity SDK (extra DLL surface) and speak the documented wire format
    // directly with UnityWebRequest.
    //
    // Wire format:
    //   POST https://REGION-PROJECT.cloudfunctions.net/FUNCTION_NAME
    //   Authorization: Bearer <Firebase ID token>
    //   Content-Type: application/json
    //   Body: { "data": <payload> }
    //
    //   Success: 200, body = { "result": <payload> }
    //   Error:   non-2xx, body = { "error": { "status": "...", "message": "..." } }
    public sealed class CallableFunctionsClient
    {
        private const float TimeoutSeconds = 20f;

        public async Task<string> InvokeAsync(string functionName, string jsonPayload)
        {
            if (string.IsNullOrEmpty(functionName))
                throw new ArgumentException("functionName must not be empty.", nameof(functionName));
            if (!BackendConfig.IsConfigured)
                throw new InvalidOperationException("BackendConfig.FirebaseProjectId is not set.");

            string idToken = await FetchIdTokenAsync();
            if (string.IsNullOrEmpty(idToken))
                throw new InvalidOperationException("Firebase user is not signed in; cannot call backend.");

            string url = BackendConfig.BuildCallableUrl(functionName);
            string body = string.IsNullOrEmpty(jsonPayload) ? "{\"data\":{}}" : $"{{\"data\":{jsonPayload}}}";

            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + idToken);
                request.timeout = (int)TimeoutSeconds;

                UnityWebRequestAsyncOperation op = request.SendWebRequest();
                while (!op.isDone)
                    await Task.Yield();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string errorBody = request.downloadHandler?.text ?? string.Empty;
                    throw new Exception($"CallableFunctionsClient: {functionName} failed ({request.responseCode}): {request.error} body={errorBody}");
                }

                return request.downloadHandler.text;
            }
        }

        private static async Task<string> FetchIdTokenAsync()
        {
            // Pull the token via reflection so this assembly does not need a hard reference to
            // Firebase.Auth. AuthManager (PinFootball.Runtime.Auth) does the strong-typed work; we
            // just borrow the user object it cached.
            Type authType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(asm => asm.GetType("Firebase.Auth.FirebaseAuth", false))
                .FirstOrDefault(t => t != null);
            if (authType == null) return null;

            PropertyInfo defaultInstanceProp = authType.GetProperty("DefaultInstance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            object auth = defaultInstanceProp?.GetValue(null);
            if (auth == null) return null;

            PropertyInfo currentUserProp = authType.GetProperty("CurrentUser", BindingFlags.Public | BindingFlags.Instance);
            object user = currentUserProp?.GetValue(auth);
            if (user == null) return null;

            MethodInfo tokenMethod = user.GetType().GetMethod("TokenAsync", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(bool) }, null);
            object taskObj = tokenMethod?.Invoke(user, new object[] { false });
            if (taskObj is not Task<string> tokenTask) return null;

            try
            {
                return await tokenTask;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"CallableFunctionsClient: TokenAsync threw: {ex.GetBaseException().Message}");
                return null;
            }
        }
    }
}
