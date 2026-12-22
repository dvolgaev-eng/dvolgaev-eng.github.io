using System;
using System.Collections.Generic;
using System.Linq;

namespace Salesforce.GSAR.Core
{
    public sealed class OperationalScenarioException : Exception
    {
        public OperationalScenarioException(string message) : base(message) { }
    }

    /// <summary>
    /// Coordinates a deterministic simulation with a data-driven sequence of operational
    /// injects. The simulation remains authoritative for state and scoring. This layer
    /// controls what information is revealed, what actions are currently available, and
    /// when the training situation changes.
    /// </summary>
    public sealed class OperationalScenarioSession
    {
        public ScenarioDefinition Scenario { get; }
        public OperationalScenarioPack Content { get; }
        public SimulationRun Run { get; }
        public OperationalInjectDefinition ActiveInject { get; private set; }
        public bool IsStarted { get; private set; }
        public bool IsContentComplete => IsStarted && ActiveInject == null &&
                                         _results.Count >= Content.Injects.Count;

        public IReadOnlyList<OperationalDecision> Decisions => _decisions.AsReadOnly();
        public IReadOnlyList<OperationalInjectResult> InjectResults => _results.AsReadOnly();
        public IReadOnlyList<OperationalSessionEvent> Events => _events.AsReadOnly();

        public event Action<OperationalInjectDefinition> InjectActivated;
        public event Action<OperationalInjectResult> InjectCompleted;
        public event Action<OperationalDecision> DecisionRecorded;

        private readonly List<OperationalDecision> _decisions = new List<OperationalDecision>();
        private readonly List<OperationalInjectResult> _results = new List<OperationalInjectResult>();
        private readonly List<OperationalSessionEvent> _events = new List<OperationalSessionEvent>();
        private readonly HashSet<string> _activatedInjectIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, OperationalInjectResult> _resultByInjectId =
            new Dictionary<string, OperationalInjectResult>(StringComparer.Ordinal);
        private OperationalInjectResult _activeResult;

        public OperationalScenarioSession(
            ScenarioDefinition scenario,
            OperationalScenarioPack content)
        {
            Scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
            Content = content ?? throw new ArgumentNullException(nameof(content));
            ScenarioCodec.Validate(Scenario);
            OperationalContentCodec.Validate(Content, Scenario);
            Run = new SimulationRun(Scenario);
        }

        public void Start()
        {
            if (IsStarted)
                throw new OperationalScenarioException("The operational session has already started.");

            Run.Start();
            IsStarted = true;
            RecordEvent("session.started", null, null, "Operational session started.");
            ActivateNextEligibleInject(null);
        }

        public void Advance(double durationSeconds)
        {
            EnsureStarted();
            if (durationSeconds < 0)
                throw new OperationalScenarioException("Duration cannot be negative.");

            if (Run.Engine.State.Status == SessionStatus.Active && durationSeconds > 0)
                Run.Advance(durationSeconds);

            if (ActiveInject != null &&
                ActiveInject.DecisionWindowSeconds.HasValue &&
                _activeResult != null &&
                Run.Engine.State.ElapsedTime - _activeResult.ActivatedAt >=
                ActiveInject.DecisionWindowSeconds.Value)
            {
                HandleTimeout();
            }

            if (ActiveInject == null && Run.Engine.State.Status == SessionStatus.Active)
                ActivateNextEligibleInject(null);
        }

        public OperationalDecision PerformAction(
            string actionId,
            string source = "touch")
        {
            EnsureStarted();
            if (Run.Engine.State.Status != SessionStatus.Active)
                throw new OperationalScenarioException("The simulation is not active.");
            if (ActiveInject == null)
                throw new OperationalScenarioException("There is no active operational inject.");
            if (string.IsNullOrWhiteSpace(actionId))
                throw new OperationalScenarioException("Action id is required.");
            if (Content.ProhibitedActionIds.Contains(actionId, StringComparer.Ordinal))
                throw new OperationalScenarioException(
                    "Action " + actionId + " is prohibited by the operational content pack.");
            if (!GetAvailableActionIds().Contains(actionId, StringComparer.Ordinal))
                throw new OperationalScenarioException(
                    "Action " + actionId + " is not available during inject " + ActiveInject.Id + ".");

            var classification = Classify(ActiveInject, actionId);
            Run.Perform(actionId, source);

            var decision = new OperationalDecision
            {
                Time = Run.Engine.State.ElapsedTime,
                InjectId = ActiveInject.Id,
                ActionId = actionId,
                Source = string.IsNullOrWhiteSpace(source) ? "unknown" : source,
                Classification = classification
            };
            _decisions.Add(decision);
            _activeResult.PerformedActionIds.Add(actionId);
            RevealFacts(actionId);
            RecordEvent(
                "decision.recorded",
                ActiveInject.Id,
                actionId,
                "Decision classified as " + classification + ".");
            DecisionRecorded?.Invoke(decision);

            if (ShouldCompleteActiveInject(actionId))
                CompleteActiveInject(InjectOutcome.Resolved);

            return decision;
        }

        public IReadOnlyList<string> GetAvailableActionIds()
        {
            if (ActiveInject == null)
                return Array.Empty<string>();

            return Content.AlwaysAvailableActionIds
                .Concat(ActiveInject.AvailableActionIds)
                .Where(actionId =>
                    !string.IsNullOrWhiteSpace(actionId) &&
                    !Content.ProhibitedActionIds.Contains(actionId, StringComparer.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .ToList()
                .AsReadOnly();
        }

        public IReadOnlyList<string> GetRevealedFacts(string language = "en")
        {
            if (_activeResult == null)
                return Array.Empty<string>();

            return _activeResult.RevealedFacts.AsReadOnly();
        }

        public DebriefResult BuildDebrief()
        {
            EnsureStarted();
            return DebriefEvaluator.Evaluate(Scenario, Run.Engine.State);
        }

        private void HandleTimeout()
        {
            if (ActiveInject == null || _activeResult == null)
                return;

            var timedOutInject = ActiveInject;
            if (!string.IsNullOrWhiteSpace(timedOutInject.TimeoutActionId) &&
                Run.Engine.State.Status == SessionStatus.Active)
            {
                Run.Perform(timedOutInject.TimeoutActionId, "operational-timeout");
                RecordEvent(
                    "inject.timeout.effect",
                    timedOutInject.Id,
                    timedOutInject.TimeoutActionId,
                    "Timeout action applied.");
            }

            CompleteActiveInject(InjectOutcome.TimedOut);
        }

        private void CompleteActiveInject(InjectOutcome outcome)
        {
            if (ActiveInject == null || _activeResult == null)
                return;

            var completedInject = ActiveInject;
            var completedResult = _activeResult;
            completedResult.CompletedAt = Run.Engine.State.ElapsedTime;
            completedResult.Outcome = outcome;
            RecordEvent(
                "inject.completed",
                completedInject.Id,
                null,
                "Inject completed with outcome " + outcome + ".");

            ActiveInject = null;
            _activeResult = null;
            InjectCompleted?.Invoke(completedResult);

            if (Run.Engine.State.Status == SessionStatus.Active)
                ActivateNextEligibleInject(completedInject.NextInjectId);
        }

        private void ActivateNextEligibleInject(string preferredInjectId)
        {
            OperationalInjectDefinition next = null;

            if (!string.IsNullOrWhiteSpace(preferredInjectId))
            {
                next = Content.Injects.FirstOrDefault(inject =>
                    string.Equals(inject.Id, preferredInjectId, StringComparison.Ordinal));
                if (next != null && !IsEligible(next))
                    next = null;
            }

            if (next == null)
            {
                next = Content.Injects
                    .Where(inject => !_activatedInjectIds.Contains(inject.Id))
                    .OrderBy(inject => inject.Sequence)
                    .FirstOrDefault(IsEligible);
            }

            if (next == null)
            {
                RecordEvent(
                    "content.waiting",
                    null,
                    null,
                    "No operational inject is currently eligible.");
                return;
            }

            ActiveInject = next;
            _activatedInjectIds.Add(next.Id);
            _activeResult = new OperationalInjectResult
            {
                InjectId = next.Id,
                ActivatedAt = Run.Engine.State.ElapsedTime,
                Outcome = InjectOutcome.Active
            };
            _results.Add(_activeResult);
            _resultByInjectId[next.Id] = _activeResult;
            RecordEvent("inject.activated", next.Id, null, next.Observation.Resolve("en"));
            InjectActivated?.Invoke(next);
        }

        private bool IsEligible(OperationalInjectDefinition inject)
        {
            if (inject == null || _activatedInjectIds.Contains(inject.Id))
                return false;

            var activation = inject.Activation ?? new InjectActivationDefinition();

            if (!string.IsNullOrWhiteSpace(activation.AfterInjectId))
            {
                OperationalInjectResult prior;
                if (!_resultByInjectId.TryGetValue(activation.AfterInjectId, out prior) ||
                    prior.Outcome == InjectOutcome.Active)
                    return false;
            }

            if (activation.MinimumScenarioTime.HasValue &&
                Run.Engine.State.ElapsedTime < activation.MinimumScenarioTime.Value)
                return false;

            if (!string.IsNullOrWhiteSpace(activation.AfterActionId) &&
                !_decisions.Any(decision =>
                    string.Equals(
                        decision.ActionId,
                        activation.AfterActionId,
                        StringComparison.Ordinal)))
                return false;

            return activation.Variables == null ||
                   activation.Variables.All(PassesVariableRequirement);
        }

        private bool PassesVariableRequirement(VariableRequirement requirement)
        {
            double current;
            if (!Run.Engine.State.Variables.TryGetValue(requirement.Variable, out current))
                current = 0;

            switch (requirement.Comparison)
            {
                case Comparison.Equal: return Math.Abs(current - requirement.Value) < 0.000001;
                case Comparison.LessThan: return current < requirement.Value;
                case Comparison.LessThanOrEqual: return current <= requirement.Value;
                case Comparison.GreaterThan: return current > requirement.Value;
                case Comparison.GreaterThanOrEqual: return current >= requirement.Value;
                default: throw new OperationalScenarioException(
                    "Unsupported variable comparison: " + requirement.Comparison);
            }
        }

        private bool ShouldCompleteActiveInject(string latestActionId)
        {
            if (ActiveInject == null || _activeResult == null)
                return false;

            if (_activeResult.PerformedActionIds.Count < ActiveInject.MinimumDecisions)
                return false;

            return ActiveInject.AdvanceOnActionIds.Count == 0 ||
                   ActiveInject.AdvanceOnActionIds.Contains(
                       latestActionId,
                       StringComparer.Ordinal);
        }

        private void RevealFacts(string actionId)
        {
            if (ActiveInject == null || _activeResult == null ||
                !ActiveInject.RevealOnActionIds.Contains(actionId, StringComparer.Ordinal))
                return;

            foreach (var fact in ActiveInject.HiddenFacts)
            {
                var resolved = fact.Resolve("en");
                if (!string.IsNullOrWhiteSpace(resolved) &&
                    !_activeResult.RevealedFacts.Contains(resolved, StringComparer.Ordinal))
                {
                    _activeResult.RevealedFacts.Add(resolved);
                    RecordEvent("fact.revealed", ActiveInject.Id, actionId, resolved);
                }
            }
        }

        private static DecisionClassification Classify(
            OperationalInjectDefinition inject,
            string actionId)
        {
            if (inject.UnsafeActionIds.Contains(actionId, StringComparer.Ordinal) ||
                inject.Prompt.UnsafeIntentIds.Contains(actionId, StringComparer.Ordinal))
                return DecisionClassification.Unsafe;

            if (inject.ExpectedActionIds.Contains(actionId, StringComparer.Ordinal) ||
                inject.Prompt.ExpectedIntentIds.Contains(actionId, StringComparer.Ordinal))
                return DecisionClassification.Expected;

            return DecisionClassification.Neutral;
        }

        private void RecordEvent(
            string kind,
            string injectId,
            string actionId,
            string message)
        {
            _events.Add(new OperationalSessionEvent
            {
                Time = Run.Engine.State.ElapsedTime,
                Kind = kind ?? string.Empty,
                InjectId = injectId ?? string.Empty,
                ActionId = actionId ?? string.Empty,
                Message = message ?? string.Empty
            });
        }

        private void EnsureStarted()
        {
            if (!IsStarted)
                throw new OperationalScenarioException(
                    "The operational session has not started.");
        }
    }
}
