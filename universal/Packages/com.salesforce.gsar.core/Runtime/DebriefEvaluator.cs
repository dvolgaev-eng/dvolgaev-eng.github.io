using System;
using System.Collections.Generic;
using System.Linq;

namespace Salesforce.GSAR.Core
{
    public static class DebriefEvaluator
    {
        public static DebriefResult Evaluate(ScenarioDefinition scenario, SimulationState state)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            if (state == null) throw new ArgumentNullException(nameof(state));

            var results = scenario.Evaluation
                .Select(criterion => EvaluateCriterion(criterion, state))
                .ToList();

            var possible = results.Sum(result => result.PossibleWeight);
            var earned = results.Sum(result => result.EarnedWeight);
            var rawScore = possible <= 0
                ? 0
                : (int)Math.Round(earned / possible * 100.0, MidpointRounding.AwayFromZero);

            var criticalFailure = results.Any(result => result.Critical && !result.Passed);
            var score = criticalFailure
                ? Math.Min(rawScore, scenario.CriticalFailureScoreCap)
                : rawScore;

            return new DebriefResult
            {
                Score = Math.Max(0, Math.Min(100, score)),
                CriticalFailureApplied = criticalFailure,
                Criteria = results,
                FinalState = CloneState(state)
            };
        }

        private static CriterionResult EvaluateCriterion(CriterionDefinition criterion, SimulationState state)
        {
            bool passed;
            string explanation;

            switch (criterion.Kind)
            {
                case CriterionKind.VariableAtMost:
                {
                    var value = GetVariable(state, criterion.Variable);
                    var threshold = criterion.Threshold ?? 0;
                    passed = value <= threshold;
                    explanation = "Final value " + Format(value) + "; target <= " + Format(threshold) + ".";
                    break;
                }
                case CriterionKind.VariableAtLeast:
                {
                    var value = GetVariable(state, criterion.Variable);
                    var threshold = criterion.Threshold ?? 0;
                    passed = value >= threshold;
                    explanation = "Final value " + Format(value) + "; target >= " + Format(threshold) + ".";
                    break;
                }
                case CriterionKind.ActionPerformed:
                {
                    var time = FindActionTime(state, criterion.ActionId);
                    passed = time.HasValue;
                    explanation = passed
                        ? "Required action performed at " + Format(time.Value) + "s."
                        : "Required action was not performed.";
                    break;
                }
                case CriterionKind.ActionWithin:
                {
                    var time = FindActionTime(state, criterion.ActionId);
                    var threshold = criterion.Threshold ?? 0;
                    passed = time.HasValue && time.Value <= threshold;
                    explanation = time.HasValue
                        ? "Action at " + Format(time.Value) + "s; target <= " + Format(threshold) + "s."
                        : "Action missing; target <= " + Format(threshold) + "s.";
                    break;
                }
                case CriterionKind.ActionBefore:
                {
                    var first = FindActionTime(state, criterion.ActionId);
                    var second = FindActionTime(state, criterion.OtherActionId);
                    passed = first.HasValue && second.HasValue && first.Value <= second.Value;
                    explanation = BuildOrderExplanation(first, second, criterion.ActionId, criterion.OtherActionId);
                    break;
                }
                case CriterionKind.Stabilized:
                    passed = state.Status == SessionStatus.Stabilized;
                    explanation = "Final status: " + state.Status + ".";
                    break;
                default:
                    throw new SimulationException("Unsupported evaluation criterion: " + criterion.Kind);
            }

            return new CriterionResult
            {
                Id = criterion.Id,
                Title = criterion.Title,
                Passed = passed,
                Critical = criterion.Critical,
                EarnedWeight = passed ? criterion.Weight : 0,
                PossibleWeight = criterion.Weight,
                Explanation = explanation,
                Evidence = criterion.Evidence
            };
        }

        private static string BuildOrderExplanation(double? first, double? second, string firstId, string secondId)
        {
            if (!first.HasValue && !second.HasValue)
                return "Neither " + firstId + " nor " + secondId + " was performed.";
            if (!first.HasValue)
                return firstId + " was missing; " + secondId + " occurred at " + Format(second.Value) + "s.";
            if (!second.HasValue)
                return secondId + " was missing; order could not be demonstrated.";
            return firstId + " at " + Format(first.Value) + "s; " + secondId + " at " + Format(second.Value) + "s.";
        }

        private static double? FindActionTime(SimulationState state, string actionId)
        {
            if (string.IsNullOrWhiteSpace(actionId)) return null;
            var item = state.Timeline.FirstOrDefault(evt =>
                evt.Kind == EventKind.Action &&
                string.Equals(evt.Identifier, actionId, StringComparison.Ordinal));
            return item == null ? (double?)null : item.Time;
        }

        private static double GetVariable(SimulationState state, string key)
        {
            double value;
            return !string.IsNullOrWhiteSpace(key) && state.Variables.TryGetValue(key, out value)
                ? value
                : 0;
        }

        private static SimulationState CloneState(SimulationState state)
        {
            return new SimulationState
            {
                Status = state.Status,
                ElapsedTime = state.ElapsedTime,
                Variables = new Dictionary<string, double>(state.Variables, StringComparer.Ordinal),
                Timeline = state.Timeline.Select(evt => new TimelineEvent
                {
                    Time = evt.Time,
                    Kind = evt.Kind,
                    Identifier = evt.Identifier,
                    Message = evt.Message,
                    Variables = new Dictionary<string, double>(evt.Variables, StringComparer.Ordinal)
                }).ToList()
            };
        }

        private static string Format(double value)
        {
            return value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
