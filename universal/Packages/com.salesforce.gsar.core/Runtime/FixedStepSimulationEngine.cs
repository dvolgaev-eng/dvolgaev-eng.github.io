using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Salesforce.GSAR.Core
{
    /// <summary>
    /// Production-oriented simulation engine for real-time mobile rendering loops.
    /// Wall-clock time may be advanced at any frame rate, while tick rules are
    /// evaluated at a deterministic fixed cadence.
    /// </summary>
    public sealed class FixedStepSimulationEngine
    {
        public ScenarioDefinition Scenario { get; }
        public SimulationState State { get; }
        public double TickIntervalSeconds { get; }

        private readonly HashSet<string> _firedRuleIds = new HashSet<string>(StringComparer.Ordinal);
        private double _secondsUntilNextTick;

        public FixedStepSimulationEngine(ScenarioDefinition scenario, double tickIntervalSeconds = 1.0)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            if (tickIntervalSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(tickIntervalSeconds));

            ScenarioCodec.Validate(scenario);
            Scenario = scenario;
            TickIntervalSeconds = tickIntervalSeconds;
            _secondsUntilNextTick = tickIntervalSeconds;

            State = new SimulationState
            {
                Status = SessionStatus.Ready,
                Variables = new Dictionary<string, double>(scenario.InitialVariables, StringComparer.Ordinal)
            };
        }

        public void Start()
        {
            if (State.Status != SessionStatus.Ready)
                throw new SimulationException("The simulation has already started.");

            State.Status = SessionStatus.Active;
            State.Variables["elapsedTime"] = 0;
            Record(EventKind.Lifecycle, "simulation.started", "Simulation started.");
            Settle();
        }

        public void Stop(string reason = "Stopped by operator")
        {
            if (State.Status == SessionStatus.Stopped) return;
            State.Status = SessionStatus.Stopped;
            Record(
                EventKind.Lifecycle,
                "simulation.stopped",
                string.IsNullOrWhiteSpace(reason) ? "Stopped by operator." : reason);
        }

        /// <summary>
        /// Advances exact wall-clock time. Tick rules run only when a fixed tick
        /// boundary is crossed, making outcomes independent of rendered frame rate.
        /// </summary>
        public void Advance(double durationSeconds)
        {
            if (durationSeconds < 0) throw new SimulationException("Duration cannot be negative.");
            EnsureActive();
            if (durationSeconds == 0) return;

            const double epsilon = 0.0000001;
            var remaining = durationSeconds;

            while (remaining > epsilon && State.Status == SessionStatus.Active)
            {
                var step = Math.Min(remaining, _secondsUntilNextTick);
                State.ElapsedTime += step;
                State.Variables["elapsedTime"] = State.ElapsedTime;
                remaining -= step;
                _secondsUntilNextTick -= step;

                if (_secondsUntilNextTick > epsilon)
                    continue;

                _secondsUntilNextTick += TickIntervalSeconds;
                ApplyRules(TriggerKind.Tick, null);
                Settle();
            }
        }

        public void Perform(string actionId, string source = "touch")
        {
            EnsureActive();
            if (!Scenario.Actions.Any(action => string.Equals(action.Id, actionId, StringComparison.Ordinal)))
                throw new SimulationException("Unknown action: " + actionId);

            Record(
                EventKind.Action,
                actionId,
                "Action via " + (string.IsNullOrWhiteSpace(source) ? "unknown" : source) + ": " + actionId);

            ApplyRules(TriggerKind.Action, actionId);
            Settle();
        }

        private void EnsureActive()
        {
            if (State.Status != SessionStatus.Active)
                throw new SimulationException("The simulation is not active.");
        }

        private void Settle()
        {
            for (var pass = 0; pass < 20; pass++)
            {
                if (!ApplyRules(TriggerKind.Always, null)) return;
            }

            throw new SimulationException("Always-rules did not settle after 20 passes.");
        }

        private bool ApplyRules(TriggerKind kind, string actionId)
        {
            var applied = false;

            foreach (var rule in Scenario.Rules
                         .Where(rule => Matches(rule.Trigger, kind, actionId))
                         .OrderByDescending(rule => rule.Priority))
            {
                if (rule.Once && _firedRuleIds.Contains(rule.Id)) continue;
                if (rule.RequiredStatus.HasValue && State.Status != rule.RequiredStatus.Value) continue;
                if (rule.Conditions != null && !rule.Conditions.All(Passes)) continue;

                ApplyEffects(rule);
                if (rule.Once) _firedRuleIds.Add(rule.Id);
                applied = true;
            }

            return applied;
        }

        private static bool Matches(TriggerDefinition trigger, TriggerKind kind, string actionId)
        {
            if (trigger == null || trigger.Kind != kind) return false;
            return kind != TriggerKind.Action ||
                   string.Equals(trigger.ActionId, actionId, StringComparison.Ordinal);
        }

        private bool Passes(ConditionDefinition condition)
        {
            var current = Read(condition.Variable);

            switch (condition.Comparison)
            {
                case Comparison.Equal:
                    return Math.Abs(current - condition.Value) < 0.000001;
                case Comparison.LessThan:
                    return current < condition.Value;
                case Comparison.LessThanOrEqual:
                    return current <= condition.Value;
                case Comparison.GreaterThan:
                    return current > condition.Value;
                case Comparison.GreaterThanOrEqual:
                    return current >= condition.Value;
                default:
                    throw new SimulationException("Unsupported comparison: " + condition.Comparison);
            }
        }

        private void ApplyEffects(RuleDefinition rule)
        {
            foreach (var effect in rule.Effects)
            {
                switch (effect.Kind)
                {
                    case EffectKind.Add:
                        RequireVariableAndValue(effect, rule.Id);
                        Write(effect.Variable, Read(effect.Variable) + effect.Value.Value, rule.Id);
                        break;
                    case EffectKind.Set:
                        RequireVariableAndValue(effect, rule.Id);
                        Write(effect.Variable, effect.Value.Value, rule.Id);
                        break;
                    case EffectKind.ClampMinimum:
                        RequireVariableAndValue(effect, rule.Id);
                        Write(effect.Variable, Math.Max(Read(effect.Variable), effect.Value.Value), rule.Id);
                        break;
                    case EffectKind.ClampMaximum:
                        RequireVariableAndValue(effect, rule.Id);
                        Write(effect.Variable, Math.Min(Read(effect.Variable), effect.Value.Value), rule.Id);
                        break;
                    case EffectKind.SetStatus:
                        if (!effect.Status.HasValue)
                            throw new SimulationException("Rule " + rule.Id + " has a malformed status effect.");
                        State.Status = effect.Status.Value;
                        Record(EventKind.Lifecycle, rule.Id, "Status changed to " + State.Status + ".");
                        break;
                    case EffectKind.Emit:
                        Record(EventKind.Message, rule.Id, effect.Message ?? rule.Id);
                        break;
                    default:
                        throw new SimulationException("Unsupported effect type in rule " + rule.Id + ".");
                }
            }
        }

        private static void RequireVariableAndValue(EffectDefinition effect, string ruleId)
        {
            if (string.IsNullOrWhiteSpace(effect.Variable) || !effect.Value.HasValue)
                throw new SimulationException("Rule " + ruleId + " has a malformed variable effect.");
        }

        private double Read(string key)
        {
            double value;
            return !string.IsNullOrWhiteSpace(key) && State.Variables.TryGetValue(key, out value)
                ? value
                : 0;
        }

        private void Write(string key, double value, string ruleId)
        {
            State.Variables[key] = value;
            Record(
                EventKind.StateChange,
                ruleId,
                key + "=" + value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private void Record(EventKind kind, string identifier, string message)
        {
            State.Timeline.Add(new TimelineEvent
            {
                Time = State.ElapsedTime,
                Kind = kind,
                Identifier = identifier ?? string.Empty,
                Message = message ?? string.Empty,
                Variables = new Dictionary<string, double>(State.Variables, StringComparer.Ordinal)
            });
        }
    }
}
