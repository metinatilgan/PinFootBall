using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace PinFootball.Editor
{
    public static class FirebaseSetupValidator
    {
        private const string ConfigFileName = "GoogleService-Info.plist";

        [MenuItem("PinFootball/Firebase/Validate Setup")]
        public static void ValidateFromMenu()
        {
            bool valid = ValidateSetup(logSuccess: true);
            if (!valid)
                Debug.LogWarning("Firebase setup is incomplete. See warnings above.");
        }

        public static void Validate()
        {
            if (!ValidateSetup(logSuccess: true))
                throw new InvalidOperationException("Firebase setup validation failed.");
        }

        private static bool ValidateSetup(bool logSuccess)
        {
            bool valid = true;
            string configPath = FindFirebaseConfig();

            if (string.IsNullOrEmpty(configPath))
            {
                Debug.LogWarning("Firebase config not found. Add Assets/GoogleService-Info.plist after registering the iOS app in Firebase.");
                valid = false;
            }
            else
            {
                valid &= ValidateBundleId(configPath);
            }

            if (!IsFirebaseAuthSdkPresent())
            {
                Debug.LogWarning("FirebaseAuth Unity SDK is not imported. Import FirebaseAuth.unitypackage from the Firebase Unity SDK.");
                valid = false;
            }

            Version minimum = new Version(15, 0);
            Version target = ParseVersion(PlayerSettings.iOS.targetOSVersionString);
            if (target < minimum)
            {
                Debug.LogWarning($"Firebase requires iOS {minimum} or newer. Current iOS target is {PlayerSettings.iOS.targetOSVersionString}.");
                valid = false;
            }

            if (valid && logSuccess)
                Debug.Log("Firebase setup looks ready for iOS anonymous sign-in.");

            return valid;
        }

        private static string FindFirebaseConfig()
        {
            string[] matches = Directory.GetFiles("Assets", ConfigFileName, SearchOption.AllDirectories);
            return matches.FirstOrDefault();
        }

        private static bool ValidateBundleId(string configPath)
        {
            var plist = new PlistDocument();
            plist.ReadFromFile(configPath);
            string firebaseBundleId = plist.root.values.TryGetValue("BUNDLE_ID", out PlistElement element)
                ? element.AsString()
                : string.Empty;
            string playerBundleId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);

            if (string.IsNullOrWhiteSpace(firebaseBundleId))
            {
                Debug.LogWarning($"{configPath} does not contain BUNDLE_ID.");
                return false;
            }

            if (!string.Equals(firebaseBundleId, playerBundleId, StringComparison.Ordinal))
            {
                Debug.LogWarning($"Firebase BUNDLE_ID ({firebaseBundleId}) does not match Unity iOS Bundle Identifier ({playerBundleId}).");
                return false;
            }

            return true;
        }

        private static bool IsFirebaseAuthSdkPresent()
        {
            return AppDomain.CurrentDomain
                .GetAssemblies()
                .Any(assembly => assembly.GetType("Firebase.Auth.FirebaseAuth", false) != null);
        }

        private static Version ParseVersion(string value)
        {
            return Version.TryParse(value, out Version version) ? version : new Version(0, 0);
        }
    }
}
