using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NutriPlateAR.Editor
{
    public static class NutriPlateBuildScript
    {
        public static readonly string OutputDirectory = @"F:\Download\NutriPlateAR\NutriPlateAR_Builds";
        public static readonly string OutputApkPath = Path.Combine(OutputDirectory, "NutriPlateAR.apk");

        [MenuItem("NutriPlate AR/Configure Android Settings")]
        public static void ConfigureAndroidSettings()
        {
            Debug.Log("[NutriPlateBuild] Configuring Android Player settings...");

            // Switch active target to Android
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            // Orientations: Landscape only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Application ID & Package
            PlayerSettings.companyName = "DefaultCompany";
            PlayerSettings.productName = "NutriPlateAR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nutriplate.nutriplatear");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            // SDK & Architecture
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);

            // Paths for SDK, NDK, JDK in EditorPrefs
            string sdkPath = @"F:\Unity\Installs\6000.5.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK";
            string ndkPath = @"F:\Unity\Installs\6000.5.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\NDK";
            string jdkPath = @"F:\Unity\Installs\6000.5.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK";

            EditorPrefs.SetString("AndroidSdkRoot", sdkPath);
            EditorPrefs.SetString("AndroidNdkRootR27c", ndkPath);
            EditorPrefs.SetString("AndroidNdkRoot", ndkPath);
            EditorPrefs.SetString("JdkPath", jdkPath);

            // Configure Scenes in Build
            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
            };
            EditorBuildSettings.scenes = scenes;

            Debug.Log("[NutriPlateBuild] Android settings successfully configured.");
        }

        [MenuItem("NutriPlate AR/Build Android APK")]
        public static void BuildAndroidAPK()
        {
            ConfigureAndroidSettings();

            if (!Directory.Exists(OutputDirectory))
            {
                Directory.CreateDirectory(OutputDirectory);
            }

            Debug.Log($"[NutriPlateBuild] Starting Android APK build to: {OutputApkPath}");

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = OutputApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NutriPlateBuild] BUILD SUCCEEDED! APK created: {OutputApkPath} ({summary.totalSize / (1024 * 1024)} MB)");
            }
            else if (summary.result == BuildResult.Failed)
            {
                Debug.LogError($"[NutriPlateBuild] BUILD FAILED! Errors: {summary.totalErrors}");
                foreach (var step in report.steps)
                {
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Error || msg.type == LogType.Exception)
                        {
                            Debug.LogError($"[NutriPlateBuild Error] {msg.content}");
                        }
                    }
                }
            }
        }
    }
}
