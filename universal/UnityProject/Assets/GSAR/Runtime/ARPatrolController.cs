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
    /// it waits until the motion safety gate reports that the phone is stable, then places
    /// and starts the incident automatically.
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
        private FireVisualController _fireVisual;
        private ARRaycastHit _candidateHit;
        private Pose _candidatePose;
        private bool _hasCandidate;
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
            CleanupIncident();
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
            if (_run != null && _run.Engine.State.Status == SessionStatus.Active)
                _run.Stop("Emergency stop selected by trainee.");

            CleanupIncident();
            SetPhase(PatrolPhase.Stopped, "Training stopped immediately.");
        }

        public void ReturnToIdle()
        {
            CleanupIncident();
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

        private void BeginIncidentAtCandidate()
        {
            if (!_hasCandidate || _scenario == null)
                return;

            CleanupIncident();
            _incidentAnchor = CreateAnchor(_candidateHit, _candidatePose);
            var incidentParent = _incidentAnchor != null
                ? _incidentAnchor.transform
                : CreateFallbackAnchor(_candidatePose).transform;

            if (fireVisualPrefab != null)
            {
                _fireVisual = Instantiate(fireVisualPrefab, incidentParent);
                _fireVisual.transform.localPosition = Vector3.zero;
                _fireVisual.transform.localRotation = Quaternion.identity;
            }
            else
            {
                var visualObject = new GameObject("Dynamic Fire Visual");
                visualObject.transform.SetParent(incidentParent, false);
                _fireVisual = visualObject.AddComponent<FireVisualController>();
            }

            _run = new SimulationRun(_scenario);
            _run.Start();
            ApplySimulationState();
            SetPhase(PatrolPhase.ActiveIncident, "Incident active. The simulation continues even without a response.");
        }

        private ARAnchor CreateAnchor(ARRaycastHit hit, Pose pose)
        {
            if (anchorManager != null && planeManager != null)
            {
                var plane = planeManager.GetPlane(hit.trackableId);
                if (plane != null)
                {
#pragma warning disable CS0618
                    var attached = anchorManager.AttachAnchor(plane, pose);
#pragma warning restore CS0618
                    if (attached != null)
                        return attached;
                }
            }

            return CreateFallbackAnchor(pose);
        }

        private static ARAnchor CreateFallbackAnchor(Pose pose)
        {
            var anchorObject = new GameObject("GSAR Incident Anchor");
            anchorObject.transform.SetPositionAndRotation(pose.position, pose.rotation);
            return anchorObject.AddComponent<ARAnchor>();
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

        private void CleanupIncident()
        {
            if (_incidentAnchor != null)
                Destroy(_incidentAnchor.gameObject);
            else if (_fireVisual != null)
                Destroy(_fireVisual.gameObject);

            _incidentAnchor = null;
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
            if (Phase == PatrolPhase.ActiveIncident && _run != null && _run.Engine.State.Status == SessionStatus.Active)
                _run.Stop("Controller disabled.");
        }
    }
}
