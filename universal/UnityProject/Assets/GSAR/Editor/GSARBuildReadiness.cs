using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Salesforce.GSAR.Unity.Editor
{
    /// <summary>
    /// Prepares and validates the non-secret Unity settings required before the first
    /// iOS or Android export. Signing identities, enterprise bundle identifiers, and XR
    /// provider selection remain explicit operator decisions and are never guessed.
    /// </summary>
    public static class GSARBuildReadiness
    {
        public const string PrototypeScenePath = "Assets/GSAR/Scenes/GSAR_Prototype.unity";

        private const string ProductName = "GS&S AR Patrol";
        private const string PrototypeVersion = "0.1.0";
        private const string CameraUsageDescription =
            "Camera access is required to place simulated training incidents in the surrounding environment.";

        [MenuItem("GS&S AR Patrol/Prepare Prototype Build", priority = 20)]
        public static void PreparePrototypeBuild()
        {
            var changed = false;

            if (AddPrototypeSceneToBuildSettings())
                changed = true;

            if (!string.Equals(PlayerSettings.productName, ProductName, StringComparison.Ordinal))
            {
                PlayerSettings.productName = ProductName;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
            {
                PlayerSettings.bundleVersion = PrototypeVersion;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(PlayerSettings.iOS.cameraUsageDescription))
            {
                PlayerSettings.iOS.cameraUsageDescription = CameraUsageDescription;
                changed = true;
            }

            if (PlayerSettings.GetArchitecture(NamedBuildTarget.iOS) != 1)
            {
                PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1);
                changed = true;
            }

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS) != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
                changed = true;
            }

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                changed = true;
            }

            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            {
                PlayerSettings.Android.targetArchitectures |= AndroidArchitecture.ARM64;
                changed = true;
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("GS&S AR Patrol prototype build settings were prepared.");
            }
            else
            {
                Debug.Log("GS&S AR Patrol prototype build settings were already prepared.");
            }

            LogReport(EvaluateReadiness());
        }

        [MenuItem("GS&S AR Patrol/Validate Build Readiness", priority = 21)]
        public static void ValidateBuildReadiness()
        {
            LogReport(EvaluateReadiness());
        }

        public static bool AddPrototypeSceneToBuildSettings()
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(PrototypeScenePath);
            if (sceneAsset == null)
            {
                Debug.LogWarning(
                    "The prototype scene does not exist yet. Run GS&S AR Patrol > Create or Repair Prototype Scene first.");
                return false;
            }

            var currentScenes = EditorBuildSettings.scenes ?? Array.Empty<EditorBuildSettingsScene>();
            var alreadyFirstAndEnabled = currentScenes.Length > 0 &&
                                         currentScenes[0].enabled &&
                                         string.Equals(
                                             currentScenes[0].path,
                                             PrototypeScenePath,
                                             StringComparison.Ordinal);

            if (alreadyFirstAndEnabled &&
                currentScenes.Skip(1).All(scene =>
                    !string.Equals(scene.path, PrototypeScenePath, StringComparison.Ordinal)))
            {
                return false;
            }

            var scenes = currentScenes
                .Where(scene => !string.Equals(
                    scene.path,
                    PrototypeScenePath,
                    StringComparison.Ordinal))
                .ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(PrototypeScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            return true;
        }

        private static BuildReadinessReport EvaluateReadiness()
        {
            var report = new BuildReadinessReport();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PrototypeScenePath) == null)
                report.Errors.Add("Prototype scene is missing: " + PrototypeScenePath);

            var sceneEnabled = (EditorBuildSettings.scenes ?? Array.Empty<EditorBuildSettingsScene>())
                .Any(scene => scene.enabled &&
                              string.Equals(scene.path, PrototypeScenePath, StringComparison.Ordinal));
            if (!sceneEnabled)
                report.Errors.Add("Prototype scene is not enabled in the active Build Profile scene list.");

            if (string.IsNullOrWhiteSpace(PlayerSettings.iOS.cameraUsageDescription))
                report.Errors.Add("The iOS camera usage description is empty.");

            if (string.IsNullOrWhiteSpace(PlayerSettings.productName))
                report.Errors.Add("The product name is empty.");

            ValidateIdentifier(
                report,
                "iOS",
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS));
            ValidateIdentifier(
                report,
                "Android",
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));

            if (PlayerSettings.GetArchitecture(NamedBuildTarget.iOS) != 1)
                report.Errors.Add("The iOS target architecture is not ARM64.");

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS) != ScriptingImplementation.IL2CPP)
                report.Errors.Add("The iOS scripting backend is not IL2CPP.");

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                report.Errors.Add("The Android scripting backend is not IL2CPP.");

            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
                report.Errors.Add("Android ARM64 architecture is not enabled.");

            if (string.IsNullOrWhiteSpace(PlayerSettings.iOS.appleDeveloperTeamID))
            {
                report.Warnings.Add(
                    "Apple Developer Team ID is not configured. Xcode signing must be configured before installing on an iPhone.");
            }

            report.Warnings.Add(
                "Confirm ARKit for iOS and ARCore for Android under Project Settings > XR Plug-in Management before export.");
            report.Warnings.Add(
                "A green readiness report does not replace Unity compilation or physical-device AR, thermal, privacy, and tracking tests.");

            return report;
        }

        private static void ValidateIdentifier(
            BuildReadinessReport report,
            string platform,
            string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
            {
                report.Errors.Add(platform + " application identifier is empty.");
                return;
            }

            if (identifier.IndexOf("defaultcompany", StringComparison.OrdinalIgnoreCase) >= 0 ||
                identifier.IndexOf("company.product", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                report.Errors.Add(
                    platform + " application identifier still uses a Unity default value: " + identifier);
            }
        }

        private static void LogReport(BuildReadinessReport report)
        {
            foreach (var error in report.Errors)
                Debug.LogError("GSAR BUILD BLOCKER: " + error);

            foreach (var warning in report.Warnings)
                Debug.LogWarning("GSAR BUILD CHECK: " + warning);

            if (report.Errors.Count == 0)
            {
                Debug.Log(
                    "GS&S AR Patrol build readiness passed with " + report.Warnings.Count +
                    " warning(s). The project is ready for a platform export attempt.");
            }
            else
            {
                Debug.LogError(
                    "GS&S AR Patrol build readiness failed with " + report.Errors.Count +
                    " blocker(s) and " + report.Warnings.Count + " warning(s).");
            }
        }

        private sealed class BuildReadinessReport
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Warnings = new List<string>();
        }
    }
}
