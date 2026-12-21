using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Salesforce.GSAR.Core
{
    public enum SessionStatus { Ready, Active, Stabilized, Failed, Stopped }
    public enum TriggerKind { Tick, Action, Always }
    public enum Comparison { Equal, LessThan, LessThanOrEqual, GreaterThan, GreaterThanOrEqual }
    public enum EffectKind { Add, Set, ClampMinimum, ClampMaximum, SetStatus, Emit }
    public enum EventKind { Lifecycle, Action, StateChange, Message }
    public enum CriterionKind { VariableAtMost, VariableAtLeast, ActionPerformed, ActionWithin, ActionBefore, Stabilized }

    [Serializable]
    public sealed class ActionDefinition
    {
        [JsonProperty("id")] public string Id = string.Empty;
        [JsonProperty("title")] public string Title = string.Empty;
        [JsonProperty("intentHints")] public List<string> IntentHints = new List<string>();
        [JsonProperty("requiresConfirmation")] public bool RequiresConfirmation;
    }

    [Serializable]
    public sealed class TriggerDefinition
    {
        [JsonProperty("kind")] public TriggerKind Kind;
        [JsonProperty("actionId")] public string ActionId;
    }

    [Serializable]
    public sealed class ConditionDefinition
    {
        [JsonProperty("variable")] public string Variable = string.Empty;
        [JsonProperty("comparison")] public Comparison Comparison;
        [JsonProperty("value")] public double Value;
    }

    [Serializable]
    public sealed class EffectDefinition
    {
        [JsonProperty("kind")] public EffectKind Kind;
        [JsonProperty("variable")] public string Variable;
        [JsonProperty("value")] public double? Value;
        [JsonProperty("status")] public SessionStatus? Status;
        [JsonProperty("message")] public string Message;
    }

    [Serializable]
    public sealed class RuleDefinition
    {
        [JsonProperty("id")] public string Id = string.Empty;
        [JsonProperty("trigger")] public TriggerDefinition Trigger = new TriggerDefinition();
        [JsonProperty("requiredStatus")] public SessionStatus? RequiredStatus;
        [JsonProperty("conditions")] public List<ConditionDefinition> Conditions = new List<ConditionDefinition>();
        [JsonProperty("effects")] public List<EffectDefinition> Effects = new List<EffectDefinition>();
        [JsonProperty("once")] public bool Once;
        [JsonProperty("priority")] public int Priority;
    }

    [Serializable]
    public sealed class CriterionDefinition
    {
        [JsonProperty("id")] public string Id = string.Empty;
        [JsonProperty("title")] public string Title = string.Empty;
        [JsonProperty("kind")] public CriterionKind Kind;
        [JsonProperty("weight")] public double Weight;
        [JsonProperty("critical")] public bool Critical;
        [JsonProperty("variable")] public string Variable;
        [JsonProperty("threshold")] public double? Threshold;
        [JsonProperty("actionId")] public string ActionId;
        [JsonProperty("otherActionId")] public string OtherActionId;
        [JsonProperty("evidence")] public string Evidence;
    }

    [Serializable]
    public sealed class ScenarioDefinition
    {
        [JsonProperty("schemaVersion")] public int SchemaVersion;
        [JsonProperty("id")] public string Id = string.Empty;
        [JsonProperty("version")] public int Version;
        [JsonProperty("title")] public string Title = string.Empty;
        [JsonProperty("initialVariables")] public Dictionary<string, double> InitialVariables = new Dictionary<string, double>();
        [JsonProperty("actions")] public List<ActionDefinition> Actions = new List<ActionDefinition>();
        [JsonProperty("rules")] public List<RuleDefinition> Rules = new List<RuleDefinition>();
        [JsonProperty("evaluation")] public List<CriterionDefinition> Evaluation = new List<CriterionDefinition>();
        [JsonProperty("criticalFailureScoreCap")] public int CriticalFailureScoreCap = 59;
    }

    [Serializable]
    public sealed class TimelineEvent
    {
        public double Time;
        public EventKind Kind;
        public string Identifier = string.Empty;
        public string Message = string.Empty;
        public Dictionary<string, double> Variables = new Dictionary<string, double>();
    }

    [Serializable]
    public sealed class SimulationState
    {
        public SessionStatus Status = SessionStatus.Ready;
        public double ElapsedTime;
        public Dictionary<string, double> Variables = new Dictionary<string, double>();
        public List<TimelineEvent> Timeline = new List<TimelineEvent>();
    }

    [Serializable]
    public sealed class CriterionResult
    {
        public string Id = string.Empty;
        public string Title = string.Empty;
        public bool Passed;
        public bool Critical;
        public double EarnedWeight;
        public double PossibleWeight;
        public string Explanation = string.Empty;
        public string Evidence;
    }

    [Serializable]
    public sealed class DebriefResult
    {
        public int Score;
        public bool CriticalFailureApplied;
        public List<CriterionResult> Criteria = new List<CriterionResult>();
        public SimulationState FinalState = new SimulationState();
    }
}
