using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AOT;

namespace PinFootball.Runtime.Auth
{
    public static class AppleSignInBridge
    {
        public readonly struct AppleCredential
        {
            public AppleCredential(string idToken, string rawNonce)
            {
                IdToken = idToken;
                RawNonce = rawNonce;
            }

            public string IdToken { get; }
            public string RawNonce { get; }
        }

        private delegate void NativeCallback(int requestId, IntPtr idTokenPtr, IntPtr rawNoncePtr, IntPtr errorPtr);

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "PinFootball_AppleSignIn_Request")]
        private static extern void NativeRequest(int requestId, string hashedNonce, string rawNonce, NativeCallback callback);
#endif

        private static readonly ConcurrentDictionary<int, TaskCompletionSource<AppleCredential>> Pending =
            new ConcurrentDictionary<int, TaskCompletionSource<AppleCredential>>();

        private static int _nextRequestId;

        public static Task<AppleCredential> RequestAsync()
        {
#if UNITY_IOS && !UNITY_EDITOR
            int id = Interlocked.Increment(ref _nextRequestId);
            var tcs = new TaskCompletionSource<AppleCredential>();
            if (!Pending.TryAdd(id, tcs))
                return Task.FromException<AppleCredential>(new InvalidOperationException("Apple Sign-In request id collision."));

            string rawNonce = GenerateRawNonce();
            string hashedNonce = Sha256Hex(rawNonce);
            NativeRequest(id, hashedNonce, rawNonce, HandleNativeCallback);
            return tcs.Task;
#else
            return Task.FromException<AppleCredential>(
                new PlatformNotSupportedException("Apple Sign-In is only available in iOS device builds."));
#endif
        }

        [MonoPInvokeCallback(typeof(NativeCallback))]
        private static void HandleNativeCallback(int requestId, IntPtr idTokenPtr, IntPtr rawNoncePtr, IntPtr errorPtr)
        {
            if (!Pending.TryRemove(requestId, out TaskCompletionSource<AppleCredential> tcs))
                return;

            string error = PtrToString(errorPtr);
            if (!string.IsNullOrEmpty(error))
            {
                tcs.TrySetException(new Exception(error));
                return;
            }

            string idToken = PtrToString(idTokenPtr);
            string rawNonce = PtrToString(rawNoncePtr);

            if (string.IsNullOrEmpty(idToken))
            {
                tcs.TrySetException(new Exception("Apple Sign-In returned no identity token."));
                return;
            }

            tcs.TrySetResult(new AppleCredential(idToken, rawNonce ?? string.Empty));
        }

        private static string PtrToString(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return null;
            return Marshal.PtrToStringAnsi(ptr);
        }

        private static string GenerateRawNonce()
        {
            byte[] bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(bytes);

            return Convert.ToBase64String(bytes)
                .Replace("=", string.Empty)
                .Replace("+", "-")
                .Replace("/", "_");
        }

        private static string Sha256Hex(string raw)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
