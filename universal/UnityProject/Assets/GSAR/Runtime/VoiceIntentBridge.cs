using System;
using Salesforce.GSAR.Core;
using UnityEngine;

namespace Salesforce.GSAR.Unity
{
    /// <summary>
    /// Safe bridge between a speech-to-text provider and the authoritative simulation.
    ///
    /// This component does not record audio or choose a cloud speech service. A platform
    /// adapter supplies a final transcript through SubmitTranscript. The bridge resolves
    /// the transcript locally, refuses low-confidence or ambiguous commands, and requires
    /// explicit confirmation for scenario actions marked as critical.
    /// </summary>
    public sealed class VoiceIntentBridge : MonoBehaviour
    {
        [SerializeField] private ARPatrolController controller;
        [SerializeField, Range(0f, 1f)] private float minimumConfidence = 0.52f;
        [SerializeField, Range(0f, 1f)] private float ambiguityMargin = 0.08f;
        [SerializeField, Min(1)] private int maximumAlternatives = 3;

        public string LastTranscript { get; private set; } = string.Empty;
        public string LastPrompt { get; private set; } = string.Empty;
        public IntentResolution LastResolution { get; private set; }
        public bool HasPendingConfirmation => !string.IsNullOrWhiteSpace(_pendingActionId);
        public string PendingActionTitle => _pendingActionTitle;

        public event Action<IntentResolution> ResolutionChanged;
        public event Action<string> PromptChanged;

        private IntentMatcher _matcher;
        private ARPatrolController _subscribedController;
        private string _pendingActionId = string.Empty;
        private string _pendingActionTitle = string.Empty;

        private void Awake()
        {
            ResolveReferences();
            RebuildMatcher();
        }

        private void OnEnable()
        {
            ResolveReferences();
            RebuildMatcher();
            SubscribeToController();
        }

        private void OnDisable()
        {
            UnsubscribeFromController();
            ClearPendingConfirmation();
        }

        private void OnValidate()
        {
            minimumConfidence = Mathf.Clamp01(minimumConfidence);
            ambiguityMargin = Mathf.Clamp01(ambiguityMargin);
            maximumAlternatives = Mathf.Max(1, maximumAlternatives);

            if (Application.isPlaying)
                RebuildMatcher();
        }

        public void Configure(ARPatrolController patrolController)
        {
            if (controller == patrolController)
                return;

            UnsubscribeFromController();
            controller = patrolController;
            if (isActiveAndEnabled)
                SubscribeToController();
        }

        /// <summary>
        /// Accepts a final speech transcript. Partial streaming transcripts should not be
        /// submitted because critical actions may require a stable confirmation prompt.
        /// </summary>
        public IntentResolution SubmitTranscript(string transcript)
        {
            ResolveReferences();
            if (_matcher == null)
                RebuildMatcher();

            LastTranscript = transcript ?? string.Empty;
            ClearPendingConfirmation();

            if (controller == null)
                return PublishBlockedResolution("Voice control is unavailable because the patrol controller is missing.");

            if (controller.Phase != PatrolPhase.ActiveIncident)
                return PublishBlockedResolution("Voice actions are available only while a training incident is active.");

            var actions = controller.AvailableActions;
            if (actions == null || actions.Count == 0)
                return PublishBlockedResolution("The active scenario has no voice-enabled actions.");

            LastResolution = _matcher.Resolve(LastTranscript, actions);

            switch (LastResolution.Status)
            {
                case IntentResolutionStatus.Matched:
                    if (LastResolution.CanExecuteImmediately && LastResolution.Best != null)
                    {
                        controller.PerformAction(LastResolution.Best.ActionId, "voice");
                        SetPrompt("Voice action executed: " + LastResolution.Best.ActionTitle + ".");
                    }
                    else
                    {
                        SetPrompt("The command was recognized but cannot be executed safely.");
                    }
                    break;

                case IntentResolutionStatus.ConfirmationRequired:
                    if (LastResolution.Best != null)
                    {
                        _pendingActionId = LastResolution.Best.ActionId;
                        _pendingActionTitle = LastResolution.Best.ActionTitle;
                    }
                    SetPrompt(LastResolution.ClarificationPrompt);
                    break;

                case IntentResolutionStatus.Ambiguous:
                case IntentResolutionStatus.NoMatch:
                default:
                    SetPrompt(LastResolution.ClarificationPrompt);
                    break;
            }

            ResolutionChanged?.Invoke(LastResolution);
            return LastResolution;
        }

        public bool ConfirmPendingAction()
        {
            if (!HasPendingConfirmation)
            {
                SetPrompt("There is no pending voice action to confirm.");
                return false;
            }

            if (controller == null || controller.Phase != PatrolPhase.ActiveIncident)
            {
                ClearPendingConfirmation();
                SetPrompt("The pending action was cancelled because the incident is no longer active.");
                return false;
            }

            var actionId = _pendingActionId;
            var actionTitle = _pendingActionTitle;
            ClearPendingConfirmation();
            controller.PerformAction(actionId, "voice-confirmed");
            SetPrompt("Confirmed voice action executed: " + actionTitle + ".");
            return true;
        }

        public void CancelPendingAction()
        {
            if (!HasPendingConfirmation)
                return;

            var title = _pendingActionTitle;
            ClearPendingConfirmation();
            SetPrompt("Voice action cancelled: " + title + ".");
        }

        public void ClearSessionFeedback()
        {
            LastTranscript = string.Empty;
            LastResolution = null;
            ClearPendingConfirmation();
            SetPrompt(string.Empty);
        }

        private IntentResolution PublishBlockedResolution(string prompt)
        {
            LastResolution = new IntentResolution
            {
                Status = IntentResolutionStatus.NoMatch,
                OriginalText = LastTranscript,
                NormalizedText = IntentMatcher.Normalize(LastTranscript),
                ClarificationPrompt = prompt
            };

            SetPrompt(prompt);
            ResolutionChanged?.Invoke(LastResolution);
            return LastResolution;
        }

        private void ResolveReferences()
        {
            if (controller == null)
                controller = FindFirstObjectByType<ARPatrolController>();
        }

        private void RebuildMatcher()
        {
            _matcher = new IntentMatcher(
                minimumConfidence,
                ambiguityMargin,
                maximumAlternatives);
        }

        private void SubscribeToController()
        {
            if (controller == null || _subscribedController == controller)
                return;

            UnsubscribeFromController();
            controller.PhaseChanged += OnPatrolPhaseChanged;
            _subscribedController = controller;
        }

        private void UnsubscribeFromController()
        {
            if (_subscribedController == null)
                return;

            _subscribedController.PhaseChanged -= OnPatrolPhaseChanged;
            _subscribedController = null;
        }

        private void OnPatrolPhaseChanged(PatrolPhase phase)
        {
            if (phase == PatrolPhase.ActiveIncident)
                return;

            ClearPendingConfirmation();
        }

        private void ClearPendingConfirmation()
        {
            _pendingActionId = string.Empty;
            _pendingActionTitle = string.Empty;
        }

        private void SetPrompt(string prompt)
        {
            LastPrompt = prompt ?? string.Empty;
            PromptChanged?.Invoke(LastPrompt);
        }
    }
}
