using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Salesforce.GSAR.Core
{
    public enum PromptType
    {
        OpenOperationalAssessment,
        Prioritization,
        DynamicInject,
        CommunicationSimulation,
        AmbiguityAndClarification,
        DelayConsequence,
        MultiIncidentCommand,
        WhatIf
    }

    public enum InjectOutcome
    {
        Active,
        Resolved,
        TimedOut,
        Skipped
    }

    public enum DecisionClassification
    {
        Expected,
        Unsafe,
        Neutral
    }

    [Serializable]
    public sealed class LocalizedText
    {
        [JsonProperty("en")] public string English = string.Empty;
        [JsonProperty("he")] public string Hebrew = string.Empty;

        public string Resolve(string language)
        {
            if (string.Equals(language, "he", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(Hebrew))
                return Hebrew;

            return !string.IsNullOrWhiteSpace(English) ? English : Hebrew;
        }
    }

    [Serializable]
    public sealed class VariableRequirement
    {
        [JsonProperty("variable")] public string Variable = string.Empty;
        [JsonProperty("comparison")] public Comparison Comparison;
        [JsonProperty("value")] public double Value;
    }

    [Serializable]
    public sealed class InjectActivationDefinition
    {
        [JsonProperty("afterInjectId")] public string AfterInjectId;
        [JsonProperty("minimumScenarioTime")] public double? MinimumScenarioTime;
        [JsonProperty("afterActionId")] public string AfterActionId;
        [JsonProperty("variables")] public List<VariableRequirement> Variables = new List<VariableRequirement>();
    }

    [Serializable]
    public sealed class OperationalPromptDefinition
    {
        [JsonProperty("type")] public PromptType Type;
        [JsonProperty("text")] public LocalizedText Text = new LocalizedText();
        [JsonProperty("communicationTarget")] public string CommunicationTarget;
        [JsonProperty("expectedIntentIds")] public List<string> ExpectedIntentIds = new List<string>();
        [JsonProperty("unsafeIntentIds")] public List<string> UnsafeIntentIds = new List<string>();
        [JsonProperty("assessmentDimensions")] public List<string> AssessmentDimensions = new List<string>();
    }

    [Serializable]
    public sealed class OperationalInjectDefinition
    {
        [JsonProperty("id")] public string Id = string.Empty;
        [JsonProperty("sequence")] public int Sequence;
        [JsonProperty("title")] public LocalizedText Title = new LocalizedText();
        [JsonProperty("activation")] public InjectActivationDefinition Activation = new InjectActivationDefinition();
        [JsonProperty("observation")] public LocalizedText Observation = new LocalizedText();
        [JsonProperty("actorDialogue")] public List<LocalizedText> ActorDialogue = new List<LocalizedText>();
        [JsonProperty("hiddenFacts")] public List<LocalizedText> HiddenFacts = new List<LocalizedText>();
        [JsonProperty("revealOnActionIds")] public List<string> RevealOnActionIds = new List<string>();
        [JsonProperty("prompt")] public OperationalPromptDefinition Prompt = new OperationalPromptDefinition();
        [JsonProperty("availableActionIds")] public List<string> AvailableActionIds = new List<string>();
        [JsonProperty("expectedActionIds")] public List<string> ExpectedActionIds = new List<string>();
        [JsonProperty("unsafeActionIds")] public List<string> UnsafeActionIds = new List<string>();
        [JsonProperty("minimumDecisions")] public int MinimumDecisions = 1;
        [JsonProperty("advanceOnActionIds")] public List<string> AdvanceOnActionIds = new List<string>();
        [JsonProperty("decisionWindowSeconds")] public double? DecisionWindowSeconds;
        [JsonProperty("timeoutActionId")] public string TimeoutActionId;
        [JsonProperty("nextInjectId")] public string NextInjectId;
    }

    [Serializable]
    public sealed class OperationalScenarioPack
    {
        [JsonProperty("schemaVersion")] public int SchemaVersion;
        [JsonProperty("id")] public string Id = string.Empty;
        [JsonProperty("version")] public int Version;
        [JsonProperty("simulationScenarioId")] public string SimulationScenarioId = string.Empty;
        [JsonProperty("protocolVersion")] public string ProtocolVersion = string.Empty;
        [JsonProperty("approvalStatus")] public string ApprovalStatus = "development";
        [JsonProperty("title")] public LocalizedText Title = new LocalizedText();
        [JsonProperty("learningObjectives")] public List<LocalizedText> LearningObjectives = new List<LocalizedText>();
        [JsonProperty("initialObservation")] public LocalizedText InitialObservation = new LocalizedText();
        [JsonProperty("alwaysAvailableActionIds")] public List<string> AlwaysAvailableActionIds = new List<string>();
        [JsonProperty("prohibitedActionIds")] public List<string> ProhibitedActionIds = new List<string>();
        [JsonProperty("communicationTargets")] public List<string> CommunicationTargets = new List<string>();
        [JsonProperty("evidenceReferences")] public List<string> EvidenceReferences = new List<string>();
        [JsonProperty("injects")] public List<OperationalInjectDefinition> Injects = new List<OperationalInjectDefinition>();
    }

    [Serializable]
    public sealed class OperationalDecision
    {
        public double Time;
        public string InjectId = string.Empty;
        public string ActionId = string.Empty;
        public string Source = string.Empty;
        public DecisionClassification Classification;
    }

    [Serializable]
    public sealed class OperationalInjectResult
    {
        public string InjectId = string.Empty;
        public double ActivatedAt;
        public double? CompletedAt;
        public InjectOutcome Outcome;
        public List<string> PerformedActionIds = new List<string>();
        public List<string> RevealedFacts = new List<string>();
    }

    [Serializable]
    public sealed class OperationalSessionEvent
    {
        public double Time;
        public string Kind = string.Empty;
        public string InjectId = string.Empty;
        public string ActionId = string.Empty;
        public string Message = string.Empty;
    }
}
