using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using AOT;

namespace PinFootball.Runtime.Privacy
{
    // Mirrors Apple's ATTrackingManagerAuthorizationStatus enum so the C# side can switch on it.
    public enum TrackingStatus
    {
        NotDetermined = 0,
        Restricted = 1,
        Denied = 2,
        Authorized = 3,
    }

    // Wraps the ATTrackingManager iOS APIs behind a Task-based interface. Non-iOS callers and the
    // Unity editor short-circuit to `Authorized` so the rest of the codebase doesn't have to branch.
    public static class AppTrackingTransparency
    {
        private delegate void NativeATTCallback(int requestId, int status);

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "PinFootball_ATT_Status")]
        private static extern int NativeStatus();

        [DllImport("__Internal", EntryPoint = "PinFootball_ATT_Request")]
        private static extern void NativeRequest(int requestId, NativeATTCallback callback);
#endif

        private static readonly ConcurrentDictionary<int, TaskCompletionSource<TrackingStatus>> Pending =
            new ConcurrentDictionary<int, TaskCompletionSource<TrackingStatus>>();

        private static int _nextRequestId;

        public static TrackingStatus CurrentStatus
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return (TrackingStatus)NativeStatus();
#else
                return TrackingStatus.Authorized;
#endif
            }
        }

        public static Task<TrackingStatus> RequestAsync()
        {
#if UNITY_IOS && !UNITY_EDITOR
            int id = Interlocked.Increment(ref _nextRequestId);
            var tcs = new TaskCompletionSource<TrackingStatus>();
            if (!Pending.TryAdd(id, tcs))
                return Task.FromResult(TrackingStatus.NotDetermined);

            try
            {
                NativeRequest(id, HandleNativeCallback);
            }
            catch (Exception)
            {
                Pending.TryRemove(id, out _);
                throw;
            }

            return tcs.Task;
#else
            return Task.FromResult(TrackingStatus.Authorized);
#endif
        }

        [MonoPInvokeCallback(typeof(NativeATTCallback))]
        private static void HandleNativeCallback(int requestId, int status)
        {
            if (Pending.TryRemove(requestId, out TaskCompletionSource<TrackingStatus> tcs))
                tcs.TrySetResult((TrackingStatus)status);
        }
    }
}
