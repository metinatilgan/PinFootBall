using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace PinFootball.Editor
{
    public static class IOSBuild
    {
        private const string DefaultOutputPath = "Builds/iOS";
        private const string DefaultBundleIdentifier = "com.metinatilgan.pinfootball";
        private const string DefaultVersion = "0.1.0";
        private const string DefaultBuildNumber = "1";
        private const string MinimumIosVersion = "15.0";

        public static void Build()
        {
            string outputPath = GetCommandLineArg("-outputPath", DefaultOutputPath);
            string bundleId = GetCommandLineArg("-bundleId", GetEnvironment("PINFOOTBALL_BUNDLE_ID", DefaultBundleIdentifier));
            string version = GetCommandLineArg("-appVersion", GetEnvironment("PINFOOTBALL_VERSION", DefaultVersion));
            string buildNumber = GetCommandLineArg("-buildNumber", GetEnvironment("PINFOOTBALL_BUILD_NUMBER", DefaultBuildNumber));
            string appleTeamId = GetCommandLineArg("-appleTeamId", GetEnvironment("PINFOOTBALL_APPLE_TEAM_ID", string.Empty));

            ConfigurePlayerSettings(bundleId, version, buildNumber, appleTeamId);

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");
            }

            bool appendToExistingProject = File.Exists(Path.Combine(outputPath, "Unity-iPhone.xcodeproj", "project.pbxproj"));
            Directory.CreateDirectory(outputPath);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.iOS,
                options = appendToExistingProject
                    ? BuildOptions.AcceptExternalModificationsToPlayer
                    : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"iOS build finished with {summary.result}. " +
                $"Errors: {summary.totalErrors}, Warnings: {summary.totalWarnings}, " +
                $"Output: {Path.GetFullPath(outputPath)}");

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"iOS build failed: {summary.result}");
            }

            PatchGeneratedXcodeProject(outputPath);
            PatchFirebaseGoogleServiceInfo(outputPath);
            RemoveFirebaseSwiftPackageReferences(outputPath);
            PatchAppIconSet(outputPath);
            PatchAppleSignInCapability(outputPath);
            PatchInfoPlistPrivacyKeys(outputPath);
            WritePodfile(outputPath);
        }

        private const string AppleSignInEntitlementsFile = "PinFootball.entitlements";
        private const string TrackingUsageDescription =
            "We use this to deliver relevant ads that support free updates and new content.";

        private static void PatchInfoPlistPrivacyKeys(string outputPath)
        {
            string plistPath = Path.Combine(outputPath, "Info.plist");
            if (!File.Exists(plistPath))
            {
                Debug.LogWarning($"Info.plist not found for privacy patch: {plistPath}");
                return;
            }

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            bool changed = false;
            PlistElement existing = plist.root.values.TryGetValue("NSUserTrackingUsageDescription", out PlistElement element) ? element : null;
            if (existing == null || existing.AsString() != TrackingUsageDescription)
            {
                plist.root.SetString("NSUserTrackingUsageDescription", TrackingUsageDescription);
                changed = true;
            }

            if (changed)
            {
                plist.WriteToFile(plistPath);
                Debug.Log("Patched Info.plist with NSUserTrackingUsageDescription for ATT prompt.");
            }
        }

        private static void PatchAppleSignInCapability(string outputPath)
        {
            string projectPath = Path.Combine(outputPath, "Unity-iPhone.xcodeproj", "project.pbxproj");
            if (!File.Exists(projectPath))
            {
                Debug.LogWarning($"Xcode project file not found for Apple Sign-In patch: {projectPath}");
                return;
            }

            var project = new PBXProject();
            project.ReadFromFile(projectPath);

            string mainTargetGuid = project.GetUnityMainTargetGuid();
            string frameworkTargetGuid = project.GetUnityFrameworkTargetGuid();

            project.AddFrameworkToProject(mainTargetGuid, "AuthenticationServices.framework", false);
            if (!string.IsNullOrEmpty(frameworkTargetGuid))
                project.AddFrameworkToProject(frameworkTargetGuid, "AuthenticationServices.framework", false);

            string entitlementsRelative = AppleSignInEntitlementsFile;
            string entitlementsAbsolute = Path.Combine(outputPath, entitlementsRelative);
            WriteAppleSignInEntitlements(entitlementsAbsolute);

            var capabilityManager = new ProjectCapabilityManager(projectPath, entitlementsRelative, null, mainTargetGuid);
            capabilityManager.AddSignInWithApple();
            capabilityManager.WriteToFile();

            project.ReadFromFile(projectPath);
            string fileGuid = project.FindFileGuidByProjectPath(entitlementsRelative);
            if (string.IsNullOrEmpty(fileGuid))
                fileGuid = project.AddFile(entitlementsRelative, entitlementsRelative);

            project.AddFileToBuild(mainTargetGuid, fileGuid);
            project.WriteToFile(projectPath);
            Debug.Log("Added Sign In with Apple capability and AuthenticationServices.framework to the Xcode project.");
        }

        private static void WriteAppleSignInEntitlements(string entitlementsPath)
        {
            const string content =
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
                "<plist version=\"1.0\">\n" +
                "<dict>\n" +
                "\t<key>com.apple.developer.applesignin</key>\n" +
                "\t<array>\n" +
                "\t\t<string>Default</string>\n" +
                "\t</array>\n" +
                "</dict>\n" +
                "</plist>\n";

            if (File.Exists(entitlementsPath) && File.ReadAllText(entitlementsPath) == content)
                return;

            File.WriteAllText(entitlementsPath, content);
        }

        private static void ConfigurePlayerSettings(string bundleId, string version, string buildNumber, string appleTeamId)
        {
            PlayerSettings.companyName = "Metin Atilgan";
            PlayerSettings.productName = "PinFootBall";
            PlayerSettings.bundleVersion = version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, bundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetOSVersionString = MinimumIosVersion;
            PlayerSettings.iOS.buildNumber = buildNumber;
            PlayerSettings.iOS.requiresPersistentWiFi = false;
            PlayerSettings.iOS.requiresFullScreen = true;

            if (!string.IsNullOrWhiteSpace(appleTeamId))
            {
                PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                PlayerSettings.iOS.appleDeveloperTeamID = appleTeamId;
            }
        }

        private static string GetCommandLineArg(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return fallback;
        }

        private static string GetEnvironment(string name, string fallback)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static void PatchGeneratedXcodeProject(string outputPath)
        {
            string projectPath = Path.Combine(outputPath, "Unity-iPhone.xcodeproj", "project.pbxproj");
            if (!File.Exists(projectPath))
            {
                Debug.LogWarning($"Xcode project file not found for post-process patch: {projectPath}");
                return;
            }

            string project = File.ReadAllText(projectPath);
            string patched = project
                .Replace(
                    "ln -sF \\\"$PROJECT_DIR/Il2CppOutputProject\\\" \\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate\\\"",
                    "ln -sF \\\"$PROJECT_DIR/Il2CppOutputProject\\\" \\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate/\\\"")
                .Replace(
                    "ln -sF \\\"$PROJECT_DIR/Libraries\\\" \\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate\\\"",
                    "ln -sF \\\"$PROJECT_DIR/Libraries\\\" \\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate/\\\"");

            patched = DeduplicateBuildPhaseReferences(patched);

            if (patched == project)
            {
                Debug.Log("No generated Xcode project patch was needed.");
                return;
            }

            File.WriteAllText(projectPath, patched);
            Debug.Log("Patched generated Xcode project for command line builds.");
        }

        private static void PatchFirebaseGoogleServiceInfo(string outputPath)
        {
            const string googleServiceFile = "GoogleService-Info.plist";
            string sourcePath = Path.Combine(Application.dataPath, googleServiceFile);
            if (!File.Exists(sourcePath))
            {
                Debug.LogWarning($"{googleServiceFile} was not found in Assets; Firebase iOS runtime configuration will be missing.");
                return;
            }

            string projectPath = Path.Combine(outputPath, "Unity-iPhone.xcodeproj", "project.pbxproj");
            if (!File.Exists(projectPath))
            {
                Debug.LogWarning($"Xcode project file not found for Firebase plist patch: {projectPath}");
                return;
            }

            string destinationPath = Path.Combine(outputPath, googleServiceFile);
            File.Copy(sourcePath, destinationPath, true);

            var project = new PBXProject();
            project.ReadFromFile(projectPath);

            string mainTargetGuid = project.GetUnityMainTargetGuid();
            string fileGuid = project.FindFileGuidByProjectPath(googleServiceFile);
            if (string.IsNullOrEmpty(fileGuid))
                fileGuid = project.AddFile(googleServiceFile, googleServiceFile);

            project.AddFileToBuild(mainTargetGuid, fileGuid);
            project.WriteToFile(projectPath);
            Debug.Log($"Added {googleServiceFile} to the Unity-iPhone target resources.");
        }

        private static void RemoveFirebaseSwiftPackageReferences(string outputPath)
        {
            string projectPath = Path.Combine(outputPath, "Unity-iPhone.xcodeproj", "project.pbxproj");
            if (!File.Exists(projectPath))
                return;

            string project = File.ReadAllText(projectPath);
            string patched = project;

            patched = Regex.Replace(
                patched,
                @"(?ms)^\s*[A-F0-9]{24} /\* Firebase(?:Core|Auth) in Frameworks \*/ = \{isa = PBXBuildFile; productRef = [A-F0-9]{24} /\* Firebase(?:Core|Auth) \*/; \};\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?m)^\s*[A-F0-9]{24} /\* Firebase(?:Core|Auth) in Frameworks \*/,\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?m)^\s*[A-F0-9]{24} /\* Firebase(?:Core|Auth) \*/,\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?m)^\s*[A-F0-9]{24} /\* XCRemoteSwiftPackageReference ""firebase-ios-sdk"" \*/,\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?ms)^\s*[A-F0-9]{24} /\* XCRemoteSwiftPackageReference ""firebase-ios-sdk"" \*/ = \{.*?^\s*\};\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?ms)^\s*[A-F0-9]{24} /\* Firebase(?:Core|Auth) \*/ = \{\s*\n\s*isa = XCSwiftPackageProductDependency;.*?^\s*\};\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?ms)^/\* Begin XCRemoteSwiftPackageReference section \*/.*?^/\* End XCRemoteSwiftPackageReference section \*/\r?\n",
                string.Empty);
            patched = Regex.Replace(
                patched,
                @"(?ms)^/\* Begin XCSwiftPackageProductDependency section \*/.*?^/\* End XCSwiftPackageProductDependency section \*/\r?\n",
                string.Empty);

            if (patched == project)
                return;

            File.WriteAllText(projectPath, patched);
            Debug.Log("Removed Firebase Swift Package references from the generated Xcode project; CocoaPods remains the Firebase integration path.");
        }

        private static string DeduplicateBuildPhaseReferences(string project)
        {
            return Regex.Replace(
                project,
                @"buildPhases = \(\n(?<body>.*?)\n\t\t\t\);",
                match =>
                {
                    string body = match.Groups["body"].Value;
                    string[] lines = body.Split(new[] { '\n' }, StringSplitOptions.None);
                    var seen = new HashSet<string>();
                    var kept = new List<string>();

                    foreach (string line in lines)
                    {
                        Match idMatch = Regex.Match(line, @"^\s*([A-F0-9]{24}) /\*");
                        if (idMatch.Success && !seen.Add(idMatch.Groups[1].Value))
                            continue;

                        kept.Add(line);
                    }

                    return "buildPhases = (\n" + string.Join("\n", kept) + "\n\t\t\t);";
                },
                RegexOptions.Singleline);
        }

        private static void PatchAppIconSet(string outputPath)
        {
            string iconSetPath = Path.Combine(outputPath, "Unity-iPhone", "Images.xcassets", "AppIcon.appiconset");
            string contentsPath = Path.Combine(iconSetPath, "Contents.json");
            if (!File.Exists(contentsPath))
            {
                Debug.LogWarning($"AppIcon Contents.json not found: {contentsPath}");
                return;
            }

            Directory.CreateDirectory(iconSetPath);
            string iconFileName = "Icon-AppStore-1024.png";
            string iconPath = Path.Combine(iconSetPath, iconFileName);
            WriteGeneratedAppIcon(iconPath);

            string contents = File.ReadAllText(contentsPath);
            if (contents.Contains("\"idiom\" : \"ios-marketing\""))
            {
                Debug.Log("App Store icon entry already exists.");
                return;
            }

            string marketingIconEntry =
                "\t\t{\n" +
                $"\t\t\t\"filename\" : \"{iconFileName}\",\n" +
                "\t\t\t\"idiom\" : \"ios-marketing\",\n" +
                "\t\t\t\"scale\" : \"1x\",\n" +
                "\t\t\t\"size\" : \"1024x1024\"\n" +
                "\t\t}";

            contents = contents.Replace("\n\t]", ",\n" + marketingIconEntry + "\n\t]");
            File.WriteAllText(contentsPath, contents);
            Debug.Log("Added generated 1024x1024 App Store icon to Xcode asset catalog.");
        }

        private static void WriteGeneratedAppIcon(string iconPath)
        {
            const int size = 1024;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float v = y / (float)(size - 1);
                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float vignette = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 1.35f);

                    byte wood = (byte)Mathf.Lerp(92, 148, vignette);
                    Color32 color = new Color32((byte)(wood + 12), (byte)(wood * 0.62f), (byte)(wood * 0.28f), 255);

                    bool onField = Mathf.Abs(dx) < 0.36f && Mathf.Abs(dy) < 0.55f;
                    if (onField)
                    {
                        color = new Color32(34, (byte)Mathf.Lerp(112, 166, vignette), 82, 255);
                    }

                    bool line =
                        (Mathf.Abs(dx) < 0.006f && Mathf.Abs(dy) < 0.53f) ||
                        (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 0.18f) < 0.006f) ||
                        (Mathf.Abs(dx) < 0.34f && Mathf.Abs(Mathf.Abs(dy) - 0.53f) < 0.006f);
                    if (line)
                    {
                        color = new Color32(232, 232, 212, 255);
                    }

                    float coinDistance = Mathf.Sqrt(dx * dx + (dy * 1.05f) * (dy * 1.05f));
                    if (coinDistance < 0.135f)
                    {
                        float shine = Mathf.Clamp01(1f - coinDistance / 0.135f);
                        color = new Color32(
                            (byte)Mathf.Lerp(188, 252, shine),
                            (byte)Mathf.Lerp(132, 218, shine),
                            (byte)Mathf.Lerp(48, 96, shine),
                            255);
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(iconPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void WritePodfile(string outputPath)
        {
            string podfilePath = Path.Combine(outputPath, "Podfile");
            string podfile = File.Exists(podfilePath) ? File.ReadAllText(podfilePath) : string.Empty;
            if (string.IsNullOrWhiteSpace(podfile))
            {
                podfile = @"platform :ios, '15.0'
source 'https://cdn.cocoapods.org/'
install! 'cocoapods', :warn_for_unused_master_specs_repo => false

target 'UnityFramework' do
end

target 'Unity-iPhone' do
end
";
            }

            podfile = EnsurePodfileHeader(podfile);
            podfile = EnsureTarget(podfile, "UnityFramework");
            podfile = EnsureTarget(podfile, "Unity-iPhone");
            // LevelPlay (formerly ironSource) replaced the standalone UnityAds pod once we migrated off
            // `com.unity.ads`. The LevelPlay Unity package ships an EDM4U dependency XML that will
            // generate the IronSourceSDK pod into the same Podfile during the iOS build; we only
            // strip the legacy UnityAds line here to keep older Podfiles from leaving it behind.
            podfile = RemoveLegacyUnityAdsPod(podfile);
            foreach (string firebasePodLine in GetFirebaseIosPodLines())
                podfile = EnsurePodInTarget(podfile, "UnityFramework", firebasePodLine);
            File.WriteAllText(podfilePath, podfile);
            Debug.Log($"Wrote CocoaPods Podfile without removing existing pods: {podfilePath}");
        }

        private static IEnumerable<string> GetFirebaseIosPodLines()
        {
            string firebaseEditorPath = Path.Combine(Application.dataPath, "Firebase", "Editor");
            if (!Directory.Exists(firebaseEditorPath))
                yield break;

            var seenPods = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dependencyPath in Directory.GetFiles(firebaseEditorPath, "*Dependencies.xml"))
            {
                XDocument document;
                try
                {
                    document = XDocument.Load(dependencyPath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Could not parse Firebase dependency file {dependencyPath}: {ex.Message}");
                    continue;
                }

                foreach (XElement pod in document.Descendants("iosPod"))
                {
                    string name = pod.Attribute("name")?.Value;
                    if (string.IsNullOrWhiteSpace(name) || !seenPods.Add(name))
                        continue;

                    string version = pod.Attribute("version")?.Value;
                    yield return string.IsNullOrWhiteSpace(version)
                        ? $"  pod '{name}'"
                        : $"  pod '{name}', '{version}'";
                }
            }
        }

        private static string EnsurePodfileHeader(string podfile)
        {
            podfile = Regex.Replace(
                podfile,
                @"^\s*source\s+['""]https://github\.com/CocoaPods/Specs['""]\s*\r?\n",
                string.Empty,
                RegexOptions.Multiline);

            if (Regex.IsMatch(podfile, @"platform\s+:ios,\s*'[^']+'"))
            {
                podfile = new Regex(@"platform\s+:ios,\s*'[^']+'").Replace(podfile, "platform :ios, '15.0'", 1);
            }
            else
            {
                podfile = "platform :ios, '15.0'\n" + podfile.TrimStart();
            }

            if (!podfile.Contains("source 'https://cdn.cocoapods.org/'"))
                podfile = podfile.Replace("platform :ios, '15.0'", "platform :ios, '15.0'\nsource 'https://cdn.cocoapods.org/'");

            if (!podfile.Contains("install! 'cocoapods'"))
                podfile = podfile.Replace(
                    "source 'https://cdn.cocoapods.org/'",
                    "source 'https://cdn.cocoapods.org/'\ninstall! 'cocoapods', :warn_for_unused_master_specs_repo => false");

            return podfile;
        }

        private static string EnsureTarget(string podfile, string targetName)
        {
            if (Regex.IsMatch(podfile, $@"target\s+'{Regex.Escape(targetName)}'\s+do"))
                return podfile;

            return podfile.TrimEnd() + $"\n\ntarget '{targetName}' do\nend\n";
        }

        private static string RemoveLegacyUnityAdsPod(string podfile)
        {
            return Regex.Replace(podfile, @"(?m)^\s*pod\s+'UnityAds'.*\r?\n", string.Empty);
        }

        private static string EnsurePodInTarget(string podfile, string targetName, string podLine)
        {
            string pattern = $@"target\s+'{Regex.Escape(targetName)}'\s+do(?<body>.*?)\nend";
            Match target = Regex.Match(podfile, pattern, RegexOptions.Singleline);
            if (!target.Success)
                return podfile;

            string podName = GetPodName(podLine);
            if (!string.IsNullOrEmpty(podName) && Regex.IsMatch(target.Groups["body"].Value, $@"pod\s+['""]{Regex.Escape(podName)}['""]"))
                return podfile;

            return Regex.Replace(
                podfile,
                pattern,
                match => match.Value.Replace("\nend", "\n" + podLine + "\nend"),
                RegexOptions.Singleline);
        }

        private static string GetPodName(string podLine)
        {
            Match match = Regex.Match(podLine, @"pod\s+['""](?<name>[^'""]+)['""]");
            return match.Success ? match.Groups["name"].Value : string.Empty;
        }
    }
}
