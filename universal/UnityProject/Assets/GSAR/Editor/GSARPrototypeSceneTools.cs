using System;
using System.IO;
using Salesforce.GSAR.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Salesforce.GSAR.Unity.Editor
{
    public static class GSARPrototypeSceneTools
    {
        private const string ScenePath = "Assets/GSAR/Scenes/GSAR_Prototype.unity";

        [MenuItem("GS&S AR Patrol/Create or Repair Prototype Scene", priority = 1)]
        public static void CreateOrRepairPrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!HasUsefulSceneContent())
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var session = Find<ARSession>();
            if (session == null)
            {
                if (!EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session"))
                    throw new InvalidOperationException(
                        "Unity could not create an AR Session. Confirm that AR Foundation is installed and create GameObject > XR > AR Session manually.");
                session = Find<ARSession>();
            }

            var camera = Camera.main;
            if (camera == null || Find<ARRaycastManager>() == null)
            {
                EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)");
                camera = Camera.main;
            }

            if (session == null)
                throw new InvalidOperationException("AR Session is missing after scene setup.");
            if (camera == null)
                throw new InvalidOperationException(
                    "Main Camera is missing. Create GameObject > XR > XR Origin (Mobile AR), then run this command again.");

            camera.tag = "MainCamera";
            EnsureComponent<ARCameraManager>(camera.gameObject);
            EnsureComponent<ARCameraBackground>(camera.gameObject);
            EnsureComponent<AudioListener>(camera.gameObject);

            var originRoot = ResolveOriginRoot(camera.transform);
            var planeManager = EnsureComponent<ARPlaneManager>(originRoot);
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
            var raycastManager = EnsureComponent<ARRaycastManager>(originRoot);
            var anchorManager = EnsureComponent<ARAnchorManager>(originRoot);
            EnsureComponent<AROcclusionManager>(originRoot);
            EnsureComponent<ARPointCloudManager>(originRoot);

            var systems = GameObject.Find("GSAR Systems");
            if (systems == null)
                systems = new GameObject("GSAR Systems");

            var safetyGate = EnsureComponent<MotionSafetyGate>(systems);
            EnsureComponent<ARCapabilityReporter>(systems);
            var patrolController = EnsureComponent<ARPatrolController>(systems);
            EnsureComponent<TrainingPrototypeHUD>(systems);
            var voiceBridge = EnsureComponent<VoiceIntentBridge>(systems);
            EnsureComponent<VoiceIntentDebugPanel>(systems);

            patrolController.Configure(camera, raycastManager, planeManager, anchorManager, safetyGate);
            voiceBridge.Configure(patrolController);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/GSAR/Scenes");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath))
                throw new InvalidOperationException("Unity could not save the prototype scene at " + ScenePath);

            GSARBuildReadiness.AddPrototypeSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = systems;

            var result = ValidateCurrentScene(false);
            if (result.ErrorCount == 0)
            {
                Debug.Log(
                    "GS&S AR Patrol prototype scene created successfully at " + ScenePath +
                    ". Next: run GS&S AR Patrol > Prepare Prototype Build, enable ARKit and ARCore, and make a physical-device build.");
            }
            else
            {
                Debug.LogWarning(
                    "Prototype scene was created, but validation found " + result.ErrorCount +
                    " blocking issue(s). Run GS&S AR Patrol > Validate Current Scene.");
            }
        }

        [MenuItem("GS&S AR Patrol/Validate Current Scene", priority = 2)]
        public static void ValidateCurrentSceneMenu()
        {
            var result = ValidateCurrentScene(true);
            if (result.ErrorCount == 0)
            {
                Debug.Log(
                    "GS&S AR Patrol scene validation passed with " + result.WarningCount + " warning(s). " +
                    "A physical iOS or Android build is still required to validate tracking, anchoring, depth, thermal behavior, and privacy.");
            }
            else
            {
                Debug.LogError(
                    "GS&S AR Patrol scene validation failed with " + result.ErrorCount + " error(s) and " +
                    result.WarningCount + " warning(s).");
            }
        }

        private static ValidationResult ValidateCurrentScene(bool writeDetails)
        {
            var result = new ValidationResult();

            Require<ARSession>(result, "AR Session", writeDetails);
            Require<Camera>(result, "Main Camera", writeDetails, component => ((Camera)component).CompareTag("MainCamera"));
            Require<ARCameraManager>(result, "AR Camera Manager", writeDetails);
            Require<ARCameraBackground>(result, "AR Camera Background", writeDetails);
            Require<ARPlaneManager>(result, "AR Plane Manager", writeDetails);
            Require<ARRaycastManager>(result, "AR Raycast Manager", writeDetails);
            Require<ARAnchorManager>(result, "AR Anchor Manager", writeDetails);
            Require<MotionSafetyGate>(result, "Motion Safety Gate", writeDetails);
            Require<ARPatrolController>(result, "AR Patrol Controller", writeDetails);
            Require<TrainingPrototypeHUD>(result, "Training Prototype HUD", writeDetails);
            Require<ARCapabilityReporter>(result, "AR Capability Reporter", writeDetails);
            Require<VoiceIntentBridge>(result, "Voice Intent Bridge", writeDetails);
            Require<VoiceIntentDebugPanel>(result, "Voice Intent Debug Panel", writeDetails);

            WarnIfMissing<AROcclusionManager>(result, "AR Occlusion Manager", writeDetails);
            WarnIfMissing<ARPointCloudManager>(result, "AR Point Cloud Manager", writeDetails);

            var scenario = Resources.Load<TextAsset>("Scenarios/fire_office_v1");
            if (scenario == null)
            {
                result.ErrorCount++;
                if (writeDetails)
                    Debug.LogError("Missing Resources/Scenarios/fire_office_v1.json.");
            }

            return result;
        }

        private static void Require<T>(
            ValidationResult result,
            string label,
            bool writeDetails,
            Func<Component, bool> additionalCheck = null)
            where T : Component
        {
            var component = Find<T>();
            var valid = component != null && (additionalCheck == null || additionalCheck(component));
            if (valid) return;

            result.ErrorCount++;
            if (writeDetails)
                Debug.LogError(label + " is missing or invalid.");
        }

        private static void WarnIfMissing<T>(ValidationResult result, string label, bool writeDetails)
            where T : Component
        {
            if (Find<T>() != null) return;
            result.WarningCount++;
            if (writeDetails)
                Debug.LogWarning(label + " is missing. The app can run, but capability-specific behavior may be reduced.");
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            var component = target.GetComponent<T>();
            if (component == null)
                component = Undo.AddComponent<T>(target);
            return component;
        }

        private static GameObject ResolveOriginRoot(Transform cameraTransform)
        {
            var current = cameraTransform;
            while (current.parent != null)
            {
                current = current.parent;
                if (current.name.IndexOf("XR Origin", StringComparison.OrdinalIgnoreCase) >= 0)
                    return current.gameObject;
            }

            return cameraTransform.root.gameObject;
        }

        private static T Find<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        }

        private static bool HasUsefulSceneContent()
        {
            return SceneManager.GetActiveScene().rootCount > 0;
        }

        private sealed class ValidationResult
        {
            public int ErrorCount;
            public int WarningCount;
        }
    }
}
