using System;
using System.Collections.Generic;
using Salesforce.GSAR.Core;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Salesforce.GSAR.Unity
{
    public enum PatrolPhase
    {
        Idle,
        Scanning,
        WaitingForSafeStop,
        ActiveIncident,
        Debrief,
        Stopped,
        Unsupported,
        Error
    }

    /// <summary>
    /// First end-to-end Random Patrol controller.
    ///
    /// There is intentionally no scan button. During patrol the controller continuously
    /// looks for a suitable real-world surface. When the randomized trigger time arrives,
    /// it waits until the motion safety gate reports that the phone is stable, then creates
    /// a provider-tracked anchor and starts the incident automatically.
    /// </summary>
    public sealed class ARPatrolController : MonoBehaviour
    {
        [Header("AR scene references")]
        [SerializeField] private Camera arCamera;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARAnchorManager anchorManager;
        [SerializeField] private MotionSafetyGate motionSafetyGate;

        [Header("Scenario")]
        [SerializeField] private TextAsset scenarioJson;
        [SerializeField] private string scenarioResourcePath = "Scenarios/fire_office_v1";
        [SerializeField] private FireVisualController fireVisualPrefab;

        [Header("Random Patrol")]
        [SerializeField, Min(1f)] private float minimumTriggerDelay = 8f;
        [SerializeField, Min(1f)] private float maximumTriggerDelay = 18f;
        [SerializeField] private Vector2 screenPlacementPoint = new Vector2(0.5f, 0.58f);
        [SerializeField] private bool allowFeaturePointFallback = true;
        [SerializeField] private bool allowEditorFallback = true;

        public PatrolPhase Phase { get; private set; } = PatrolPhase.Idle;
        public string StatusMessage { get; private set; } = "Ready";
        public SimulationState CurrentState => _run?.Engine.State;
        public DebriefResult LastDebrief { get; private set; }
        public IReadOnlyList<ActionDefinition> AvailableActions => _scenario?.Actions;
        public bool HasCandidateSurface => _hasCandidate;
        public bool IsPlacementInProgress => _placementInProgress;
        public float TriggerProgress => _triggerDelay <= 0f
            ? 1f
            : Mathf.Clamp01((Time.unscaledTime - _patrolStartedAt) / _triggerDelay);

        public event Action<PatrolPhase> PhaseChanged;
        public event Action<string> StatusChanged;
        public event Action<SimulationState> StateChanged;
        public event Action<DebriefResult> DebriefReady;

        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

        private ScenarioDefinition _scenario;
        private SimulationRun _run;
        private ARAnchor _incidentAnchor;
        private GameObject _incidentRoot;
        private FireVisualController _fireVisual;
        private ARRaycastHit _candidateHit;
        private Pose _candidatePose;
        private bool _hasCandidate;
        private bool _placementInProgress;
        private int _placementGeneration;
        private float _patrolStartedAt;
        private float _triggerDelay;

        private void Awake()
        {
            ResolveReferences();
            LoadScenario();
        }

        private void Update()
        {
            if (Phase == PatrolPhase.Scanning || Phase == PatrolPhase.WaitingForSafeStop)
                UpdateCandidateSurface();

            switch (Phase)
            {
                case PatrolPhase.Scanning:
                    UpdateScanningPhase();
                    break;
                case PatrolPhase.WaitingForSafeStop:
                    UpdateSafeStopPhase();
                    break;
                case PatrolPhase.ActiveIncident:
                    UpdateActiveIncident();
                    break;
            }
        }

        public void Configure(
            Camera camera,
            ARRaycastManager raycasts,
            ARPlaneManager planes,
            ARAnchorManager anchors,
            MotionSafetyGate safetyGate)
        {
            arCamera = camera;
            raycastManager = raycasts;
            planeManager = planes;
            anchorManager = anchors;
            motionSafetyGate = safetyGate;
            ResolveReferences();
        }

        public void StartRandomPatrol()
        {
            ResolveReferences();
            LoadScenario();
            CancelPendingPlacement();
            DestroyIncidentContent();
            LastDebrief = null;
            _run = null;
            _hasCandidate = false;

            if (_scenario == null)
            {
                SetPhase(PatrolPhase.Error, "Scenario could not be loaded.");
                return;
            }

            if (ARSession.state == ARSessionState.Unsupported)
            {
                SetPhase(PatrolPhase.Unsupported, "Spatial AR is not supported on this device.");
                return;
            }

            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                SetPhase(PatrolPhase.Unsupported, "AR services must be installed or updated before training can start.");
                return;
            }

            if (motionSafetyGate != null)
                motionSafetyGate.ResetGate();

            _patrolStartedAt = Time.unscaledTime;
            _triggerDelay = UnityEngine.Random.Range(
                Mathf.Min(minimumTriggerDelay, maximumTriggerDelay),
                Mathf.Max(minimumTriggerDelay, maximumTriggerDelay));

            SetPhase(PatrolPhase.Scanning, "Patrol active. Scanning automatically for a safe incident surface.");
        }

        public void PerformAction(string actionId, string source = "touch")
        {
            if (Phase != PatrolPhase.ActiveIncident || _run == null)
                return;

            try
            {
                _run.Perform(actionId, source);
                ApplySimulationState();

                if (_run.Engine.State.Status != SessionStatus.Active)
                    CompleteIncident();
            }
            catch (Exception error)
            {
                SetPhase(PatrolPhase.Error, error.Message);
            }
        }

        public void FinishIncident()
        {
            if (Phase == PatrolPhase.ActiveIncident && _run != null)
                CompleteIncident();
        }

        public void EmergencyStop()
        {
            CancelPendingPlacement();

            if (_run != null && _run.Engine.State.Status == SessionStatus.Active)
                _run.Stop("Emergency stop selected by trainee.");

            DestroyIncidentContent();
            SetPhase(PatrolPhase.Stopped, "Training stopped immediately.");
        }

        public void ReturnToIdle()
        {
            CancelPendingPlacement();
            DestroyIncidentContent();
            _run = null;
            LastDebrief = null;
            SetPhase(PatrolPhase.Idle, "Ready");
        }

        private void UpdateScanningPhase()
        {
            if (ARSession.state == ARSessionState.Unsupported)
            {
                SetPhase(PatrolPhase.Unsupported, "Spatial AR is not supported on this device.");
                return;
            }

            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                SetPhase(PatrolPhase.Unsupported, "AR services must be installed or updated before training can start.");
                return;
            }

            if (Time.unscaledTime - _patrolStartedAt < _triggerDelay)
                return;

            if (!_hasCandidate)
            {
                SetStatus("Event selected. Waiting for a suitable detected surface.");
                return;
            }

            if (motionSafetyGate != null)
                motionSafetyGate.ResetGate();

            Handheld.Vibrate();
            SetPhase(
                PatrolPhase.WaitingForSafeStop,
                "Training event detected. Stop in a safe place; the incident will start automatically.");
        }

        private void UpdateSafeStopPhase()
        {
            if (_placementInProgress)
                return;

            if (!_hasCandidate)
            {
                SetStatus("Hold the phone toward a clear floor or tabletop surface.");
                return;
            }

            if (motionSafetyGate != null && !motionSafetyGate.IsStable)
            {
                SetStatus("Stop walking and hold the phone steady.");
                return;
            }

            BeginIncidentAtCandidate();
        }

        private void UpdateActiveIncident()
        {
            if (_run == null)
                return;

            try
            {
                _run.Advance(Time.unscaledDeltaTime);
                ApplySimulationState();

                if (_run.Engine.State.Status != SessionStatus.Active)
                    CompleteIncident();
            }
            catch (Exception error)
            {
                SetPhase(PatrolPhase.Error, error.Message);
            }
        }

        private void UpdateCandidateSurface()
        {
            if (_placementInProgress)
                return;

            _hasCandidate = false;

            if (raycastManager != null && arCamera != null)
            {
                var point = new Vector2(
                    Screen.width * Mathf.Clamp01(screenPlacementPoint.x),
                    Screen.height * Mathf.Clamp01(screenPlacementPoint.y));

                var mask = TrackableType.PlaneWithinPolygon;
                if (allowFeaturePointFallback)
                    mask |= TrackableType.FeaturePoint;

                Hits.Clear();
                if (raycastManager.Raycast(point, Hits, mask) && Hits.Count > 0)
                {
                    _candidateHit = Hits[0];
                    _candidatePose = _candidateHit.pose;
                    _hasCandidate = true;
                    return;
                }
            }

#if UNITY_EDITOR
            if (allowEditorFallback && arCamera != null)
            {
                var forward = arCamera.transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.01f)
                    forward = Vector3.forward;
                forward.Normalize();

                var position = arCamera.transform.position + forward * 1.5f;
                position.y = Mathf.Max(0f, arCamera.transform.position.y - 1.2f);
                _candidatePose = new Pose(position, Quaternion.LookRotation(forward, Vector3.up));
                _hasCandidate = true;
            }
#endif
        }

        private async void BeginIncidentAtCandidate()
        {
            if (_placementInProgress || !_hasCandidate || _scenario == null)
                return;

            _placementInProgress = true;
            var generation = ++_placementGeneration;
            var placementPose = _candidatePose;
            SetStatus("Creating a tracked spatial anchor. Keep the phone steady.");
            DestroyIncidentContent();

            ARAnchor createdAnchor = null;
            GameObject editorPreviewRoot = null;

            try
            {
                if (anchorManager != null && anchorManager.isActiveAndEnabled)
                {
                    var result = await anchorManager.TryAddAnchorAsync(placementPose);
                    if (result.status.IsSuccess())
                        createdAnchor = result.value;
                }

#if UNITY_EDITOR
                if (createdAnchor == null && allowEditorFallback)
                    editorPreviewRoot = CreateEditorPreviewRoot(placementPose);
#endif

                if (this == null || !isActiveAndEnabled || generation != _placementGeneration)
                {
                    DestroyPlacementResult(createdAnchor, editorPreviewRoot);
                    return;
                }

                _placementInProgress = false;

                if (createdAnchor == null && editorPreviewRoot == null)
                {
                    SetPhase(
                        PatrolPhase.Error,
                        "The device could not create a tracked AR anchor. Move the camera toward a clear detected surface and start a new patrol.");
                    return;
                }

                _incidentAnchor = createdAnchor;
                _incidentRoot = createdAnchor != null
                    ? createdAnchor.gameObject
                    : editorPreviewRoot;

                CreateIncidentVisual(_incidentRoot.transform);

                _run = new SimulationRun(_scenario);
                _run.Start();
                ApplySimulationState();
                SetPhase(PatrolPhase.ActiveIncident, "Incident active. The simulation continues even without a response.");
            }
            catch (Exception error)
            {
                DestroyPlacementResult(createdAnchor, editorPreviewRoot);

                if (this == null || generation != _placementGeneration)
                    return;

                _placementInProgress = false;
                SetPhase(PatrolPhase.Error, "Spatial anchor creation failed: " + error.Message);
            }
        }

        private void CreateIncidentVisual(Transform incidentParent)
        {
            if (incidentParent == null)
                throw new SimulationException("Incident parent is missing after anchor creation.");

            if (fireVisualPrefab != null)
            {
                _fireVisual = Instantiate(fireVisualPrefab, incidentParent);
                _fireVisual.transform.localPosition = Vector3.zero;
                _fireVisual.transform.localRotation = Quaternion.identity;
                return;
            }

            var visualObject = new GameObject("Dynamic Fire Visual");
            visualObject.transform.SetParent(incidentParent, false);
            _fireVisual = visualObject.AddComponent<FireVisualController>();
        }

#if UNITY_EDITOR
        private static GameObject CreateEditorPreviewRoot(Pose pose)
        {
            var previewRoot = new GameObject("GSAR Editor Preview Anchor (Not Tracked)");
            previewRoot.transform.SetPositionAndRotation(pose.position, pose.rotation);
            return previewRoot;
        }
#endif

        private static void DestroyPlacementResult(ARAnchor anchor, GameObject previewRoot)
        {
            if (anchor != null)
                Destroy(anchor.gameObject);
            else if (previewRoot != null)
                Destroy(previewRoot);
        }

        private void CompleteIncident()
        {
            if (_run == null || _scenario == null)
                return;

            LastDebrief = DebriefEvaluator.Evaluate(_scenario, _run.Engine.State);
            SetPhase(PatrolPhase.Debrief, "Incident complete. Review the decision timeline and score explanation.");
            DebriefReady?.Invoke(LastDebrief);
        }

        private void ApplySimulationState()
        {
            var state = _run?.Engine.State;
            if (state == null)
                return;

            if (_fireVisual != null)
                _fireVisual.ApplyState(state);

            StateChanged?.Invoke(state);
        }

        private void ResolveReferences()
        {
            if (arCamera == null)
                arCamera = Camera.main;
            if (raycastManager == null)
                raycastManager = FindFirstObjectByType<ARRaycastManager>();
            if (planeManager == null)
                planeManager = FindFirstObjectByType<ARPlaneManager>();
            if (anchorManager == null)
                anchorManager = FindFirstObjectByType<ARAnchorManager>();
            if (motionSafetyGate == null)
                motionSafetyGate = FindFirstObjectByType<MotionSafetyGate>();
        }

        private void LoadScenario()
        {
            if (_scenario != null)
                return;

            var source = scenarioJson;
            if (source == null && !string.IsNullOrWhiteSpace(scenarioResourcePath))
                source = Resources.Load<TextAsset>(scenarioResourcePath);

            if (source == null)
            {
                SetStatus("Scenario JSON was not found at Resources/" + scenarioResourcePath + ".");
                return;
            }

            try
            {
                _scenario = ScenarioCodec.Decode(source.text);
            }
            catch (Exception error)
            {
                SetStatus("Scenario validation failed: " + error.Message);
            }
        }

        private void CancelPendingPlacement()
        {
            _placementGeneration++;
            _placementInProgress = false;
        }

        private void DestroyIncidentContent()
        {
            if (_incidentRoot != null)
                Destroy(_incidentRoot);
            else if (_incidentAnchor != null)
                Destroy(_incidentAnchor.gameObject);
            else if (_fireVisual != null)
                Destroy(_fireVisual.gameObject);

            _incidentAnchor = null;
            _incidentRoot = null;
            _fireVisual = null;
        }

        private void SetPhase(PatrolPhase phase, string message)
        {
            Phase = phase;
            SetStatus(message);
            PhaseChanged?.Invoke(phase);
        }

        private void SetStatus(string message)
        {
            StatusMessage = message ?? string.Empty;
            StatusChanged?.Invoke(StatusMessage);
        }

        private void OnDisable()
        {
            CancelPendingPlacement();

            if (Phase == PatrolPhase.ActiveIncident && _run != null && _run.Engine.State.Status == SessionStatus.Active)
                _run.Stop("Controller disabled.");
        }
    }
}
