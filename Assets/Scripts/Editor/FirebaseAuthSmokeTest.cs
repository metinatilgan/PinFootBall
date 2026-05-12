using System;
using System.Threading;
using System.Threading.Tasks;
using PinFootball.Runtime.Auth;
using UnityEditor;
using UnityEngine;

namespace PinFootball.Editor
{
    public static class FirebaseAuthSmokeTest
    {
        private const string CustomTokenEnvVar = "FIREBASE_AUTH_CUSTOM_TOKEN";
        private const string CustomTokenCliArg = "-firebaseCustomToken";
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(45);
        private static readonly TimeSpan BatchTimeout = TimeSpan.FromSeconds(90);

        [MenuItem("PinFootball/Firebase/Smoke Test Anonymous Sign-In")]
        public static async void SignInAnonymouslyFromMenu()
        {
            try
            {
                await SignInAnonymouslyAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError(ex);
            }
        }

        [MenuItem("PinFootball/Firebase/Smoke Test Custom Token Sign-In")]
        public static async void SignInWithCustomTokenFromMenu()
        {
            try
            {
                string token = FindCustomToken();
                if (string.IsNullOrEmpty(token))
                    throw new InvalidOperationException(
                        $"No custom token supplied. Set env var {CustomTokenEnvVar} or pass {CustomTokenCliArg} <value> in batch mode.");

                await SignInWithCustomTokenAsync(token);
            }
            catch (Exception ex)
            {
                Debug.LogError(ex);
            }
        }

        public static async Task SignInAnonymouslyAsync()
        {
            FirebaseSetupValidator.Validate();

            var provider = new FirebaseAuthProvider();
            try
            {
                AuthResult result = await Race(provider.SignInAnonymouslyAsync(), Timeout, "Firebase anonymous sign-in");
                if (!result.Success)
                    throw new InvalidOperationException($"Firebase anonymous sign-in failed: {result.Error}");

                if (!result.User.IsAnonymous)
                    throw new InvalidOperationException("Firebase sign-in succeeded, but the returned user is not anonymous.");

                Debug.Log($"Firebase anonymous sign-in succeeded. Provider={result.User.Provider}, UserId={MaskUserId(result.User.UserId)}");

                AuthResult deleteResult = await Race(provider.DeleteAccountAsync(), Timeout, "Firebase delete-account");
                if (!deleteResult.Success)
                    throw new InvalidOperationException($"Firebase delete-account failed: {deleteResult.Error}");

                Debug.Log("Firebase anonymous account deleted after smoke test.");
            }
            finally
            {
                provider.SignOut();
                provider.Dispose();
            }
        }

        public static async Task SignInWithCustomTokenAsync(string customToken)
        {
            if (string.IsNullOrEmpty(customToken))
                throw new ArgumentException("customToken must not be empty.", nameof(customToken));

            FirebaseSetupValidator.Validate();

            var provider = new FirebaseAuthProvider();
            try
            {
                AuthResult result = await Race(provider.SignInWithCustomTokenAsync(customToken), Timeout, "Firebase custom-token sign-in");
                if (!result.Success)
                    throw new InvalidOperationException($"Firebase custom-token sign-in failed: {result.Error}");

                if (result.User.IsAnonymous)
                    throw new InvalidOperationException("Custom-token sign-in succeeded, but the user is marked anonymous.");

                Debug.Log($"Firebase custom-token sign-in succeeded. Provider={result.User.Provider}, UserId={MaskUserId(result.User.UserId)}");
            }
            finally
            {
                provider.SignOut();
                provider.Dispose();
            }
        }

        // Batch entry points (-executeMethod) — Unity blocks here until the task resolves. EditorApplication.update
        // still fires between Thread.Sleep ticks in batch mode, so the FirebaseEditorDispatcher keeps pumping
        // native callbacks and the awaited continuation resumes.
        public static void SignInAnonymously()
        {
            BlockingRun(SignInAnonymouslyAsync(), BatchTimeout, "Firebase anonymous sign-in (batch)");
        }

        public static void SignInWithCustomToken(string customToken)
        {
            BlockingRun(SignInWithCustomTokenAsync(customToken), BatchTimeout, "Firebase custom-token sign-in (batch)");
        }

        private static void BlockingRun(Task task, TimeSpan timeout, string description)
        {
            DateTime deadline = DateTime.UtcNow + timeout;
            while (!task.IsCompleted)
            {
                if (DateTime.UtcNow >= deadline)
                    throw new TimeoutException($"{description} did not finish within {timeout.TotalSeconds:0} seconds.");
                Thread.Sleep(50);
            }

            task.GetAwaiter().GetResult();
        }

        private static async Task<AuthResult> Race(Task<AuthResult> task, TimeSpan timeout, string description)
        {
            using (var cts = new CancellationTokenSource())
            {
                Task delay = Task.Delay(timeout, cts.Token);
                Task winner = await Task.WhenAny(task, delay);
                if (winner == delay)
                    throw new TimeoutException($"{description} did not finish within {timeout.TotalSeconds:0} seconds.");
                cts.Cancel();
                return await task;
            }
        }

        private static string FindCustomToken()
        {
            string fromEnv = Environment.GetEnvironmentVariable(CustomTokenEnvVar);
            if (!string.IsNullOrEmpty(fromEnv))
                return fromEnv;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], CustomTokenCliArg, StringComparison.Ordinal))
                    return args[i + 1];
            }

            return null;
        }

        private static string MaskUserId(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return "(empty)";

            if (userId.Length <= 8)
                return $"{userId.Length} chars";

            return $"{userId.Substring(0, 4)}...{userId.Substring(userId.Length - 4, 4)}";
        }
    }
}
