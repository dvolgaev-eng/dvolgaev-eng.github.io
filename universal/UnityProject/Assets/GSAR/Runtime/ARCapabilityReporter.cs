using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Salesforce.GSAR.Unity
{
    public enum ARCapabilityTier
    {
        Unknown,
        Unsupported,
        StandardSpatialAR,
        AdvancedSpatialAR
    }

    [Serializable]
    public sealed class ARCapabilitySnapshot
    {
        public ARCapabilityTier Tier;
        public string Platform = string.Empty;
        public string DeviceModel = string.Empty;
        public string OperatingSystem = string.Empty;
        public ARSessionState SessionState;
        public bool SpatialARAvailable;
        public bool EnvironmentDepthSupported;
        public bool OcclusionManagerPresent;
        public bool MeshManagerPresent;
        public bool GyroscopeSupported;
        public int SystemMemoryMb;
        public int GraphicsMemoryMb;
        public string Summary = string.Empty;
    }

    /// <summary>
    /// Reports only capabilities that can be determined at runtime. It does not infer
    /// advanced AR support from the device name. Depth support can remain Unknown until
    /// the provider finishes initializing, so this component refreshes the profile while
    /// the session starts.
    /// </summary>
    public sealed class ARCapabilityReporter : MonoBehaviour
    {
        [SerializeField] private AROcclusionManager occlusionManager;
        [SerializeField] private ARMeshManager meshManager;
        [SerializeField, Min(0.1f)] private float refreshIntervalSeconds = 0.75f;

        public ARCapabilitySnapshot Current { get; private set; } = new ARCapabilitySnapshot();
        public event Action<ARCapabilitySnapshot> CapabilityChanged;

        private Coroutine _refreshRoutine;

        private void Awake()
        {
            ResolveReferences();
            RefreshSnapshot();
        }

        private void OnEnable()
        {
            ARSession.stateChanged += OnSessionStateChanged;
            _refreshRoutine = StartCoroutine(CheckAvailabilityAndRefresh());
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= OnSessionStateChanged;
            if (_refreshRoutine != null)
                StopCoroutine(_refreshRoutine);
            _refreshRoutine = null;
        }

        public void RefreshNow()
        {
            ResolveReferences();
            RefreshSnapshot();
        }

        private IEnumerator CheckAvailabilityAndRefresh()
        {
            if (ARSession.state == ARSessionState.None ||
                ARSession.state == ARSessionState.CheckingAvailability)
            {
                yield return ARSession.CheckAvailability();
            }

            while (enabled)
            {
                RefreshSnapshot();
                yield return new WaitForSecondsRealtime(refreshIntervalSeconds);
            }
        }

        private void OnSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            RefreshSnapshot();
        }

        private void ResolveReferences()
        {
            if (occlusionManager == null)
                occlusionManager = FindFirstObjectByType<AROcclusionManager>();
            if (meshManager == null)
                meshManager = FindFirstObjectByType<ARMeshManager>();
        }

        private void RefreshSnapshot()
        {
            var state = ARSession.state;
            var spatialAvailable = state != ARSessionState.Unsupported &&
                                   state != ARSessionState.NeedsInstall;

            var depthSupported = false;
            if (occlusionManager != null && occlusionManager.descriptor != null)
            {
                depthSupported = occlusionManager.descriptor.environmentDepthImageSupported == Supported.Supported;
            }

            var tier = ARCapabilityTier.Unknown;
            if (state == ARSessionState.Unsupported || state == ARSessionState.NeedsInstall)
                tier = ARCapabilityTier.Unsupported;
            else if (state == ARSessionState.Ready ||
                     state == ARSessionState.SessionInitializing ||
                     state == ARSessionState.SessionTracking)
                tier = depthSupported
                    ? ARCapabilityTier.AdvancedSpatialAR
                    : ARCapabilityTier.StandardSpatialAR;

            var next = new ARCapabilitySnapshot
            {
                Tier = tier,
                Platform = Application.platform.ToString(),
                DeviceModel = SystemInfo.deviceModel,
                OperatingSystem = SystemInfo.operatingSystem,
                SessionState = state,
                SpatialARAvailable = spatialAvailable,
                EnvironmentDepthSupported = depthSupported,
                OcclusionManagerPresent = occlusionManager != null,
                MeshManagerPresent = meshManager != null,
                GyroscopeSupported = SystemInfo.supportsGyroscope,
                SystemMemoryMb = SystemInfo.systemMemorySize,
                GraphicsMemoryMb = SystemInfo.graphicsMemorySize
            };

            next.Summary = BuildSummary(next);
            if (Equivalent(Current, next))
                return;

            Current = next;
            CapabilityChanged?.Invoke(Current);
        }

        private static string BuildSummary(ARCapabilitySnapshot snapshot)
        {
            switch (snapshot.Tier)
            {
                case ARCapabilityTier.Unsupported:
                    return "Spatial AR is unavailable. Use the clearly labeled limited training mode.";
                case ARCapabilityTier.AdvancedSpatialAR:
                    return "Advanced spatial AR is available, including environment depth support.";
                case ARCapabilityTier.StandardSpatialAR:
                    return "Standard spatial AR is available. Depth-dependent effects will use fallbacks.";
                default:
                    return "Checking AR capabilities.";
            }
        }

        private static bool Equivalent(ARCapabilitySnapshot left, ARCapabilitySnapshot right)
        {
            if (left == null || right == null) return false;
            return left.Tier == right.Tier &&
                   left.SessionState == right.SessionState &&
                   left.EnvironmentDepthSupported == right.EnvironmentDepthSupported &&
                   left.OcclusionManagerPresent == right.OcclusionManagerPresent &&
                   left.MeshManagerPresent == right.MeshManagerPresent &&
                   left.GyroscopeSupported == right.GyroscopeSupported;
        }
    }
}
