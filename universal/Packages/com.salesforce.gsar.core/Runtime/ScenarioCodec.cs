using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Salesforce.GSAR.Core
{
    public sealed class ScenarioValidationException : Exception
    {
        public ScenarioValidationException(string message) : base(message) { }
    }

    public static class ScenarioCodec
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            NullValueHandling = NullValueHandling.Include,
            Converters = new List<JsonConverter> { new StringEnumConverter() }
        };

        public static ScenarioDefinition Decode(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ScenarioValidationException("Scenario JSON is empty.");

            ScenarioDefinition scenario;
            try
            {
                scenario = JsonConvert.DeserializeObject<ScenarioDefinition>(json, Settings);
            }
            catch (JsonException error)
            {
                throw new ScenarioValidationException("Scenario JSON is invalid: " + error.Message);
            }

            if (scenario == null)
                throw new ScenarioValidationException("Scenario JSON did not produce a scenario.");

            Validate(scenario);
            return scenario;
        }

        public static void Validate(ScenarioDefinition scenario)
        {
            if (scenario.SchemaVersion != 1)
                throw new ScenarioValidationException("Unsupported schema version: " + scenario.SchemaVersion);
            if (string.IsNullOrWhiteSpace(scenario.Id))
                throw new ScenarioValidationException("Scenario id is required.");
            if (scenario.Version < 1)
                throw new ScenarioValidationException("Scenario version must be at least 1.");
            if (scenario.CriticalFailureScoreCap < 0 || scenario.CriticalFailureScoreCap > 100)
                throw new ScenarioValidationException("Critical failure score cap must be between 0 and 100.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var actionIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (var action in scenario.Actions)
            {
                RequireUnique(ids, action.Id, "action");
                actionIds.Add(action.Id);
            }

            foreach (var rule in scenario.Rules)
            {
                RequireUnique(ids, rule.Id, "rule");
                if (rule.Trigger == null)
                    throw new ScenarioValidationException("Rule " + rule.Id + " is missing a trigger.");
                if (rule.Trigger.Kind == TriggerKind.Action && !actionIds.Contains(rule.Trigger.ActionId ?? string.Empty))
                    throw new ScenarioValidationException("Rule " + rule.Id + " references an unknown action.");
                if (rule.Effects == null || rule.Effects.Count == 0)
                    throw new ScenarioValidationException("Rule " + rule.Id + " must contain at least one effect.");
            }

            foreach (var criterion in scenario.Evaluation)
            {
                RequireUnique(ids, criterion.Id, "criterion");
                if (criterion.Weight <= 0)
                    throw new ScenarioValidationException("Criterion " + criterion.Id + " has an invalid weight.");
                if (!string.IsNullOrEmpty(criterion.ActionId) && !actionIds.Contains(criterion.ActionId))
                    throw new ScenarioValidationException("Criterion " + criterion.Id + " references an unknown action.");
                if (!string.IsNullOrEmpty(criterion.OtherActionId) && !actionIds.Contains(criterion.OtherActionId))
                    throw new ScenarioValidationException("Criterion " + criterion.Id + " references an unknown comparison action.");
            }
        }

        private static void RequireUnique(HashSet<string> ids, string id, string type)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ScenarioValidationException("A " + type + " id is required.");
            if (!ids.Add(id))
                throw new ScenarioValidationException("Duplicate id: " + id);
        }
    }
}
