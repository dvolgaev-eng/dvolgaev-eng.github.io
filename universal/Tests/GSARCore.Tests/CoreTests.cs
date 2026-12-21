using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Salesforce.GSAR.Core;

namespace GSARCore.Tests
{
    [TestFixture]
    public sealed class CoreTests
    {
        private static ScenarioDefinition LoadScenario()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "fire_office_v1.json");
            return ScenarioCodec.Decode(File.ReadAllText(path));
        }

        [Test]
        public void Scenario_Loads_And_Validates()
        {
            var scenario = LoadScenario();

            Assert.That(scenario.Id, Is.EqualTo("fire.office.small.v1"));
            Assert.That(scenario.Actions, Has.Count.EqualTo(7));
            Assert.That(scenario.Rules.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(scenario.Evaluation, Has.Count.EqualTo(8));
        }

        [Test]
        public void Incident_Evolves_Without_A_Response()
        {
            var run = new SimulationRun(LoadScenario());
            run.Start();
            run.Advance(10);

            Assert.That(run.Engine.State.Variables["fireIntensity"], Is.GreaterThan(25));
            Assert.That(run.Engine.State.Variables["smokeDensity"], Is.GreaterThan(16));
            Assert.That(run.Engine.State.Status, Is.EqualTo(SessionStatus.Active));
        }

        [Test]
        public void Safe_Sequence_Stabilizes_And_Scores_High()
        {
            var scenario = LoadScenario();
            var run = new SimulationRun(scenario);
            run.Start();
            run.Advance(4);
            run.Perform("observe", "test");
            run.Perform("raiseAlarm", "test");
            run.Perform("isolateArea", "test");
            run.Perform("startEvacuation", "test");
            run.Perform("startEvacuation", "test");
            run.Perform("callResponders", "test");
            run.Perform("useExtinguisher", "test");

            var debrief = DebriefEvaluator.Evaluate(scenario, run.Engine.State);

            Assert.That(run.Engine.State.Status, Is.EqualTo(SessionStatus.Stabilized));
            Assert.That(debrief.Score, Is.GreaterThanOrEqualTo(90));
            Assert.That(debrief.CriticalFailureApplied, Is.False);
        }

        [Test]
        public void Unsafe_Door_Action_Worsens_Multiple_Variables()
        {
            var run = new SimulationRun(LoadScenario());
            run.Start();

            var fire = run.Engine.State.Variables["fireIntensity"];
            var smoke = run.Engine.State.Variables["smokeDensity"];
            var risk = run.Engine.State.Variables["victimRisk"];

            run.Perform("openDoor", "test");

            Assert.That(run.Engine.State.Variables["fireIntensity"], Is.EqualTo(fire + 20).Within(0.0001));
            Assert.That(run.Engine.State.Variables["smokeDensity"], Is.EqualTo(smoke + 15).Within(0.0001));
            Assert.That(run.Engine.State.Variables["victimRisk"], Is.EqualTo(risk + 20).Within(0.0001));
        }

        [Test]
        public void Critical_Omission_Caps_The_Score()
        {
            var scenario = LoadScenario();
            var run = new SimulationRun(scenario);
            run.Start();
            run.Perform("observe");
            run.Perform("isolateArea");
            run.Perform("startEvacuation");
            run.Perform("callResponders");
            run.Perform("useExtinguisher");

            var debrief = DebriefEvaluator.Evaluate(scenario, run.Engine.State);

            Assert.That(debrief.CriticalFailureApplied, Is.True);
            Assert.That(debrief.Score, Is.LessThanOrEqualTo(scenario.CriticalFailureScoreCap));
        }

        [Test]
        public void Replay_Is_Deterministic()
        {
            var run = new SimulationRun(LoadScenario());
            run.Start();
            run.Advance(3.5);
            run.Perform("observe", "voice");
            run.Advance(2.25);
            run.Perform("raiseAlarm", "touch");

            var replay = run.Replay();

            Assert.That(replay.Engine.State.Status, Is.EqualTo(run.Engine.State.Status));
            Assert.That(replay.Engine.State.ElapsedTime, Is.EqualTo(run.Engine.State.ElapsedTime).Within(0.0001));
            Assert.That(replay.Engine.State.Variables, Is.EquivalentTo(run.Engine.State.Variables));
            Assert.That(replay.Engine.State.Timeline.Count, Is.EqualTo(run.Engine.State.Timeline.Count));
        }

        [Test]
        public void What_If_Branch_Shows_A_Safer_Alternative()
        {
            var scenario = LoadScenario();
            var baseline = new SimulationRun(scenario);
            baseline.Start();
            baseline.Advance(5);
            baseline.Perform("openDoor");
            baseline.Advance(8);

            var alternative = new List<RunCommand>
            {
                RunCommand.Perform("observe", "what-if"),
                RunCommand.Perform("raiseAlarm", "what-if"),
                RunCommand.Perform("isolateArea", "what-if"),
                RunCommand.Perform("startEvacuation", "what-if"),
                RunCommand.Perform("startEvacuation", "what-if"),
                RunCommand.Perform("callResponders", "what-if"),
                RunCommand.Perform("useExtinguisher", "what-if")
            };

            var comparison = baseline.CompareWhatIf(2, alternative);

            Assert.That(comparison.ScoreDelta, Is.GreaterThan(0));
            Assert.That(comparison.VariableDelta["fireIntensity"], Is.LessThan(0));
            Assert.That(comparison.VariableDelta["victimRisk"], Is.LessThan(0));
            Assert.That(comparison.Alternative.FinalState.Status, Is.EqualTo(SessionStatus.Stabilized));
        }

        [Test]
        public void Unknown_Action_Is_Rejected()
        {
            var run = new SimulationRun(LoadScenario());
            run.Start();

            Assert.Throws<SimulationException>(() => run.Perform("not-a-real-action"));
        }
    }
}
