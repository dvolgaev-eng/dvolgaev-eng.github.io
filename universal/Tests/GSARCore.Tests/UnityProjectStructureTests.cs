using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace GSARCore.Tests
{
    [TestFixture]
    public sealed class UnityProjectStructureTests
    {
        private static string RepositoryRoot => FindRepositoryRoot();

        [Test]
        public void Unity_Project_Is_Pinned_To_The_Expected_Editor()
        {
            var versionPath = Path.Combine(
                RepositoryRoot,
                "universal",
                "UnityProject",
                "ProjectSettings",
                "ProjectVersion.txt");

            Assert.That(File.Exists(versionPath), Is.True, "Unity ProjectVersion.txt is missing.");
            var version = File.ReadAllText(versionPath);
            Assert.That(version, Does.Contain("6000.7.0f1"));
        }

        [Test]
        public void Unity_Manifest_Contains_Universal_AR_Providers()
        {
            var manifestPath = Path.Combine(
                RepositoryRoot,
                "universal",
                "UnityProject",
                "Packages",
                "manifest.json");

            var manifest = JObject.Parse(File.ReadAllText(manifestPath));
            var dependencies = manifest["dependencies"] as JObject;
            Assert.That(dependencies, Is.Not.Null);

            var requiredPackages = new Dictionary<string, string>
            {
                ["com.salesforce.gsar.core"] = "file:../../Packages/com.salesforce.gsar.core",
                ["com.unity.xr.arfoundation"] = "6.4.1",
                ["com.unity.xr.arkit"] = "6.4.1",
                ["com.unity.xr.arcore"] = "6.4.1",
                ["com.unity.xr.core-utils"] = "2.5.2",
                ["com.unity.xr.management"] = "4.5.3"
            };

            foreach (var package in requiredPackages)
            {
                Assert.That(
                    dependencies[package.Key]?.Value<string>(),
                    Is.EqualTo(package.Value),
                    "Unexpected or missing Unity package: " + package.Key);
            }
        }

        [Test]
        public void Unity_Scenario_Copy_Matches_The_Authoritative_Core_Sample()
        {
            var coreScenarioPath = Path.Combine(
                RepositoryRoot,
                "universal",
                "Packages",
                "com.salesforce.gsar.core",
                "Samples~",
                "Scenarios",
                "fire_office_v1.json");
            var unityScenarioPath = Path.Combine(
                RepositoryRoot,
                "universal",
                "UnityProject",
                "Assets",
                "GSAR",
                "Resources",
                "Scenarios",
                "fire_office_v1.json");

            var coreScenario = JToken.Parse(File.ReadAllText(coreScenarioPath));
            var unityScenario = JToken.Parse(File.ReadAllText(unityScenarioPath));

            Assert.That(
                JToken.DeepEquals(coreScenario, unityScenario),
                Is.True,
                "The Unity Resources scenario has drifted from the authoritative core sample.");
        }

        [Test]
        public void Required_Unity_Runtime_And_Editor_Files_Are_Present()
        {
            var requiredFiles = new[]
            {
                "universal/UnityProject/Assets/GSAR/Runtime/ARPatrolController.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/ARCapabilityReporter.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/FireVisualController.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/MotionSafetyGate.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/TrainingPrototypeHUD.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/VoiceIntentBridge.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/VoiceIntentDebugPanel.cs",
                "universal/UnityProject/Assets/GSAR/Runtime/Salesforce.GSAR.Unity.asmdef",
                "universal/UnityProject/Assets/GSAR/Editor/GSARPrototypeSceneTools.cs",
                "universal/UnityProject/Assets/GSAR/Editor/GSARBuildReadiness.cs",
                "universal/UnityProject/Assets/GSAR/Editor/Salesforce.GSAR.Editor.asmdef"
            };

            foreach (var relativePath in requiredFiles)
            {
                Assert.That(
                    File.Exists(Path.Combine(RepositoryRoot, relativePath.Replace('/', Path.DirectorySeparatorChar))),
                    Is.True,
                    "Missing Unity project file: " + relativePath);
            }
        }

        [Test]
        public void Unity_Assembly_Definitions_Reference_The_Required_Modules()
        {
            var runtimeAsmdefPath = Path.Combine(
                RepositoryRoot,
                "universal",
                "UnityProject",
                "Assets",
                "GSAR",
                "Runtime",
                "Salesforce.GSAR.Unity.asmdef");
            var editorAsmdefPath = Path.Combine(
                RepositoryRoot,
                "universal",
                "UnityProject",
                "Assets",
                "GSAR",
                "Editor",
                "Salesforce.GSAR.Editor.asmdef");

            var runtime = JObject.Parse(File.ReadAllText(runtimeAsmdefPath));
            var editor = JObject.Parse(File.ReadAllText(editorAsmdefPath));
            var runtimeReferences = runtime["references"]?.ToObject<List<string>>() ?? new List<string>();
            var editorPlatforms = editor["includePlatforms"]?.ToObject<List<string>>() ?? new List<string>();

            foreach (var requiredReference in new[]
                     {
                         "Salesforce.GSAR.Core",
                         "Unity.XR.ARFoundation",
                         "Unity.XR.ARSubsystems"
                     })
            {
                Assert.That(
                    runtimeReferences,
                    Does.Contain(requiredReference),
                    "Missing runtime assembly reference: " + requiredReference);
            }

            Assert.That(editorPlatforms, Does.Contain("Editor"));
        }

        [Test]
        public void Patrol_Controller_Requires_A_Real_Tracked_Anchor_On_Device()
        {
            var controller = ReadProjectFile(
                "universal/UnityProject/Assets/GSAR/Runtime/ARPatrolController.cs");

            Assert.That(controller, Does.Contain("TryAddAnchorAsync"));
            Assert.That(controller, Does.Not.Contain("AttachAnchor("));
            Assert.That(controller, Does.Not.Contain("AddComponent<ARAnchor>()"));
            Assert.That(controller, Does.Contain("GSAR Editor Preview Anchor (Not Tracked)"));
            Assert.That(controller, Does.Contain("#if UNITY_EDITOR"));
        }

        [Test]
        public void Voice_Bridge_Preserves_The_Confirmation_Boundary()
        {
            var bridge = ReadProjectFile(
                "universal/UnityProject/Assets/GSAR/Runtime/VoiceIntentBridge.cs");

            Assert.That(bridge, Does.Contain("IntentResolutionStatus.ConfirmationRequired"));
            Assert.That(bridge, Does.Contain("HasPendingConfirmation"));
            Assert.That(bridge, Does.Contain("ConfirmPendingAction"));
            Assert.That(bridge, Does.Contain("voice-confirmed"));
            Assert.That(bridge, Does.Contain("controller.Phase != PatrolPhase.ActiveIncident"));
            Assert.That(bridge, Does.Not.Contain("PerformAction(LastResolution.Best.ActionId, \"voice-confirmed\")"));
        }

        [Test]
        public void Voice_Debug_Panel_Is_Not_Compiled_Into_A_Production_Player_UI()
        {
            var panel = ReadProjectFile(
                "universal/UnityProject/Assets/GSAR/Runtime/VoiceIntentDebugPanel.cs");

            Assert.That(panel, Does.Contain("#if !UNITY_EDITOR && !DEVELOPMENT_BUILD"));
            Assert.That(panel, Does.Contain("return;"));
            Assert.That(panel, Does.Contain("Submit final transcript"));
        }

        [Test]
        public void Scene_Tool_Adds_And_Validates_The_Voice_Components()
        {
            var sceneTools = ReadProjectFile(
                "universal/UnityProject/Assets/GSAR/Editor/GSARPrototypeSceneTools.cs");

            Assert.That(sceneTools, Does.Contain("EnsureComponent<VoiceIntentBridge>"));
            Assert.That(sceneTools, Does.Contain("EnsureComponent<VoiceIntentDebugPanel>"));
            Assert.That(sceneTools, Does.Contain("Require<VoiceIntentBridge>"));
            Assert.That(sceneTools, Does.Contain("Require<VoiceIntentDebugPanel>"));
            Assert.That(sceneTools, Does.Contain("voiceBridge.Configure(patrolController)"));
            Assert.That(sceneTools, Does.Contain("GSARBuildReadiness.AddPrototypeSceneToBuildSettings"));
        }

        [Test]
        public void Build_Readiness_Prepares_NonSecret_Settings_Without_Guessing_Identity()
        {
            var readiness = ReadProjectFile(
                "universal/UnityProject/Assets/GSAR/Editor/GSARBuildReadiness.cs");

            Assert.That(readiness, Does.Contain("Prepare Prototype Build"));
            Assert.That(readiness, Does.Contain("Validate Build Readiness"));
            Assert.That(readiness, Does.Contain("AddPrototypeSceneToBuildSettings"));
            Assert.That(readiness, Does.Contain("cameraUsageDescription"));
            Assert.That(readiness, Does.Contain("ScriptingImplementation.IL2CPP"));
            Assert.That(readiness, Does.Contain("AndroidArchitecture.ARM64"));
            Assert.That(readiness, Does.Contain("appleDeveloperTeamID"));
            Assert.That(readiness, Does.Contain("Confirm ARKit for iOS and ARCore for Android"));
            Assert.That(readiness, Does.Not.Contain("SetApplicationIdentifier"));
            Assert.That(readiness, Does.Not.Contain("appleDeveloperTeamID ="));
        }

        private static string ReadProjectFile(string relativePath)
        {
            var path = Path.Combine(
                RepositoryRoot,
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            return File.ReadAllText(path);
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (directory != null)
            {
                var marker = Path.Combine(
                    directory.FullName,
                    "universal",
                    "UnityProject",
                    "Packages",
                    "manifest.json");

                if (File.Exists(marker))
                    return directory.FullName;

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException(
                "Could not locate the repository root from " + TestContext.CurrentContext.TestDirectory + ".");
        }
    }
}
