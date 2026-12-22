using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Salesforce.GSAR.Core;

namespace GSARCore.Tests
{
    [TestFixture]
    public sealed class IntentMatcherTests
    {
        private static ScenarioDefinition LoadScenario()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "fire_office_v1.json");
            return ScenarioCodec.Decode(File.ReadAllText(path));
        }

        [Test]
        public void English_NonCritical_Intent_Can_Be_Proposed_Immediately()
        {
            var scenario = LoadScenario();
            var matcher = new IntentMatcher();

            var result = matcher.Resolve("I assess the scene", scenario.Actions);

            Assert.That(result.Status, Is.EqualTo(IntentResolutionStatus.Matched));
            Assert.That(result.Best.ActionId, Is.EqualTo("observe"));
            Assert.That(result.Best.Confidence, Is.GreaterThanOrEqualTo(0.9));
            Assert.That(result.CanExecuteImmediately, Is.True);
        }

        [Test]
        public void Hebrew_Critical_Intent_Requires_Confirmation()
        {
            var scenario = LoadScenario();
            var matcher = new IntentMatcher();

            var result = matcher.Resolve("אני מבודד את האזור עכשיו", scenario.Actions);

            Assert.That(result.Status, Is.EqualTo(IntentResolutionStatus.ConfirmationRequired));
            Assert.That(result.Best.ActionId, Is.EqualTo("isolateArea"));
            Assert.That(result.Best.RequiresConfirmation, Is.True);
            Assert.That(result.CanExecuteImmediately, Is.False);
            Assert.That(result.ClarificationPrompt, Does.Contain("Isolate the area"));
        }

        [Test]
        public void Unknown_Wording_Does_Not_Guess_An_Action()
        {
            var matcher = new IntentMatcher();
            var result = matcher.Resolve(
                "purple mountain unrelated statement",
                LoadScenario().Actions);

            Assert.That(result.Status, Is.EqualTo(IntentResolutionStatus.NoMatch));
            Assert.That(result.Best, Is.Null);
            Assert.That(result.CanExecuteImmediately, Is.False);
            Assert.That(result.ClarificationPrompt, Is.Not.Empty);
        }

        [Test]
        public void Similar_High_Confidence_Candidates_Are_Marked_Ambiguous()
        {
            var actions = new List<ActionDefinition>
            {
                new ActionDefinition
                {
                    Id = "callSecurity",
                    Title = "Call security",
                    IntentHints = new List<string> { "call for help" },
                    RequiresConfirmation = true
                },
                new ActionDefinition
                {
                    Id = "callMedical",
                    Title = "Call medical responders",
                    IntentHints = new List<string> { "call for help" },
                    RequiresConfirmation = true
                }
            };
            var matcher = new IntentMatcher();

            var result = matcher.Resolve("call for help", actions);

            Assert.That(result.Status, Is.EqualTo(IntentResolutionStatus.Ambiguous));
            Assert.That(result.Best, Is.Not.Null);
            Assert.That(result.Alternatives, Is.Not.Empty);
            Assert.That(result.CanExecuteImmediately, Is.False);
            Assert.That(result.ClarificationPrompt, Does.Contain("or"));
        }

        [Test]
        public void Normalization_Removes_Punctuation_And_Diacritics()
        {
            var normalized = IntentMatcher.Normalize("  ÉVACUATION, NOW!  ");

            Assert.That(normalized, Is.EqualTo("evacuation now"));
        }
    }
}
