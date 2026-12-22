using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Salesforce.GSAR.Core
{
    public sealed class OperationalContentValidationException : Exception
    {
        public OperationalContentValidationException(string message) : base(message) { }
    }

    public static class OperationalContentCodec
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            NullValueHandling = NullValueHandling.Include,
            Converters = new List<JsonConverter> { new StringEnumConverter() }
        };

        public static OperationalScenarioPack Decode(string json, ScenarioDefinition simulationScenario)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new OperationalContentValidationException("Operational content JSON is empty.");

            OperationalScenarioPack pack;
            try
            {
                pack = JsonConvert.DeserializeObject<OperationalScenarioPack>(json, Settings);
            }
            catch (JsonException error)
            {
                throw new OperationalContentValidationException(
                    "Operational content JSON is invalid: " + error.Message);
            }

            if (pack == null)
                throw new OperationalContentValidationException(
                    "Operational content JSON did not produce a content pack.");

            Validate(pack, simulationScenario);
            return pack;
        }

        public static void Validate(
            OperationalScenarioPack pack,
            ScenarioDefinition simulationScenario)
        {
            if (pack == null) throw new ArgumentNullException(nameof(pack));
            if (simulationScenario == null) throw new ArgumentNullException(nameof(simulationScenario));

            if (pack.SchemaVersion != 1)
                throw new OperationalContentValidationException(
                    "Unsupported operational content schema version: " + pack.SchemaVersion);
            if (string.IsNullOrWhiteSpace(pack.Id))
                throw new OperationalContentValidationException("Operational content id is required.");
            if (pack.Version < 1)
                throw new OperationalContentValidationException(
                    "Operational content version must be at least 1.");
            if (!string.Equals(
                    pack.SimulationScenarioId,
                    simulationScenario.Id,
                    StringComparison.Ordinal))
            {
                throw new OperationalContentValidationException(
                    "Operational pack references simulation scenario '" +
                    pack.SimulationScenarioId + "' but received '" +
                    simulationScenario.Id + "'.");
            }

            var actionIds = new HashSet<string>(
                simulationScenario.Actions.Select(action => action.Id),
                StringComparer.Ordinal);
            var injectIds = new HashSet<string>(StringComparer.Ordinal);
            var sequences = new HashSet<int>();

            ValidateActionReferences(
                actionIds,
                pack.AlwaysAvailableActionIds,
                "alwaysAvailableActionIds");
            ValidateActionReferences(
                actionIds,
                pack.ProhibitedActionIds,
                "prohibitedActionIds");

            foreach (var inject in pack.Injects)
            {
                if (inject == null)
                    throw new OperationalContentValidationException(
                        "Operational content contains a null inject.");
                if (string.IsNullOrWhiteSpace(inject.Id))
                    throw new OperationalContentValidationException("Every inject requires an id.");
                if (!injectIds.Add(inject.Id))
                    throw new OperationalContentValidationException(
                        "Duplicate inject id: " + inject.Id);
                if (!sequences.Add(inject.Sequence))
                    throw new OperationalContentValidationException(
                        "Duplicate inject sequence: " + inject.Sequence);
                if (inject.MinimumDecisions < 0)
                    throw new OperationalContentValidationException(
                        "Inject " + inject.Id + " has a negative minimumDecisions value.");
                if (inject.DecisionWindowSeconds.HasValue &&
                    inject.DecisionWindowSeconds.Value <= 0)
                {
                    throw new OperationalContentValidationException(
                        "Inject " + inject.Id + " has an invalid decision window.");
                }

                ValidateActionReferences(actionIds, inject.AvailableActionIds, inject.Id + ".availableActionIds");
                ValidateActionReferences(actionIds, inject.ExpectedActionIds, inject.Id + ".expectedActionIds");
                ValidateActionReferences(actionIds, inject.UnsafeActionIds, inject.Id + ".unsafeActionIds");
                ValidateActionReferences(actionIds, inject.AdvanceOnActionIds, inject.Id + ".advanceOnActionIds");
                ValidateActionReferences(actionIds, inject.RevealOnActionIds, inject.Id + ".revealOnActionIds");
                ValidateActionReferences(actionIds, inject.Prompt?.ExpectedIntentIds, inject.Id + ".prompt.expectedIntentIds");
                ValidateActionReferences(actionIds, inject.Prompt?.UnsafeIntentIds, inject.Id + ".prompt.unsafeIntentIds");

                if (!string.IsNullOrWhiteSpace(inject.TimeoutActionId) &&
                    !actionIds.Contains(inject.TimeoutActionId))
                {
                    throw new OperationalContentValidationException(
                        "Inject " + inject.Id + " references unknown timeout action " +
                        inject.TimeoutActionId + ".");
                }

                if (!string.IsNullOrWhiteSpace(inject.Activation?.AfterActionId) &&
                    !actionIds.Contains(inject.Activation.AfterActionId))
                {
                    throw new OperationalContentValidationException(
                        "Inject " + inject.Id + " references unknown activation action " +
                        inject.Activation.AfterActionId + ".");
                }
            }

            foreach (var inject in pack.Injects)
            {
                ValidateInjectReference(inject.Id, inject.Activation?.AfterInjectId, injectIds, "activation.afterInjectId");
                ValidateInjectReference(inject.Id, inject.NextInjectId, injectIds, "nextInjectId");

                if (inject.ExpectedActionIds.Intersect(inject.UnsafeActionIds, StringComparer.Ordinal).Any())
                {
                    throw new OperationalContentValidationException(
                        "Inject " + inject.Id +
                        " marks the same action as both expected and unsafe.");
                }
            }

            if (pack.Injects.Count == 0)
                throw new OperationalContentValidationException(
                    "Operational content must contain at least one inject.");
        }

        private static void ValidateActionReferences(
            HashSet<string> validActionIds,
            IEnumerable<string> referencedActionIds,
            string field)
        {
            if (referencedActionIds == null) return;

            foreach (var actionId in referencedActionIds)
            {
                if (string.IsNullOrWhiteSpace(actionId))
                    throw new OperationalContentValidationException(
                        field + " contains an empty action id.");
                if (!validActionIds.Contains(actionId))
                    throw new OperationalContentValidationException(
                        field + " references unknown action " + actionId + ".");
            }
        }

        private static void ValidateInjectReference(
            string injectId,
            string referencedInjectId,
            HashSet<string> injectIds,
            string field)
        {
            if (string.IsNullOrWhiteSpace(referencedInjectId)) return;
            if (string.Equals(injectId, referencedInjectId, StringComparison.Ordinal))
                throw new OperationalContentValidationException(
                    "Inject " + injectId + " cannot reference itself in " + field + ".");
            if (!injectIds.Contains(referencedInjectId))
                throw new OperationalContentValidationException(
                    "Inject " + injectId + " references unknown inject " +
                    referencedInjectId + " in " + field + ".");
        }
    }
}
