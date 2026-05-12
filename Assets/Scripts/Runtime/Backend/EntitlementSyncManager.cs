using System;
using System.Threading.Tasks;
using PinFootball.Runtime.Auth;
using UnityEngine;

namespace PinFootball.Runtime.Backend
{
    // Bridges the auth lifecycle and the backend entitlement store. Every time the user transitions
    // into SignedIn we pull their entitlement map and apply it locally — that's how a fresh install
    // on a new device automatically re-enables Remove Ads after the user signs in (especially after
    // a future Apple Sign-In link, since the same Firebase UID returns).
    public class EntitlementSyncManager : MonoBehaviour
    {
        public static EntitlementSyncManager Instance { get; private set; }

        private AuthManager _authManager;
        private string _lastSyncedUserId = string.Empty;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            // AuthManager may have signed the user in before our Awake; pull entitlements if so.
            TrySubscribe();
            TryInitialSync();
        }

        private void OnDisable()
        {
            if (_authManager != null)
                _authManager.OnAuthChanged -= HandleAuthChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void TrySubscribe()
        {
            if (_authManager != null) return;
            _authManager = AuthManager.Instance;
            if (_authManager != null)
                _authManager.OnAuthChanged += HandleAuthChanged;
        }

        private void TryInitialSync()
        {
            if (_authManager == null) return;
            if (_authManager.State == AuthState.SignedIn && !string.IsNullOrEmpty(_authManager.CurrentUser.UserId))
                _ = SyncAsync(_authManager.CurrentUser.UserId);
        }

        private void HandleAuthChanged(AuthState state, AuthUser user)
        {
            if (state != AuthState.SignedIn || string.IsNullOrEmpty(user.UserId))
            {
                _lastSyncedUserId = string.Empty;
                return;
            }

            // The same user can fire SignedIn multiple times (e.g. Firebase StateChanged after a
            // token refresh). Skip the redundant sync.
            if (_lastSyncedUserId == user.UserId)
                return;

            _ = SyncAsync(user.UserId);
        }

        private async Task SyncAsync(string userId)
        {
            if (!_authManager.IsFirebaseBacked)
                return; // Local guest fallback has nothing to restore.

            try
            {
                EntitlementSnapshot snapshot = await EntitlementSync.FetchEntitlementsAsync();
                _lastSyncedUserId = userId;
                if (snapshot != null && snapshot.Entitlements.Count > 0)
                    Debug.Log($"EntitlementSyncManager: applied {snapshot.Entitlements.Count} entitlement(s) for {userId}.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"EntitlementSyncManager: sync failed for {userId}: {ex.GetBaseException().Message}");
            }
        }
    }
}
