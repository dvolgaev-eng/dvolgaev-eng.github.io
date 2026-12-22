using System;
using System.IO;
using NUnit.Framework;
using Salesforce.GSAR.Core;

namespace GSARCore.Tests
{
    [TestFixture]
    public sealed class FrameRateTests
    {
        private static ScenarioDefinition LoadScenario()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "fire_office_v1.json");
            return ScenarioCodec.Decode(File.ReadAllText(path));
        }

        [Test]
        public void One_Large_Advance_Matches_Many_Frame_Advances()
        {
            var scenario = LoadScenario();
            var largeStep = new SimulationRun(scenario);
            var frameSteps = new SimulationRun(scenario);
            largeStep.Start();
            frameSteps.Start();

            largeStep.Advance(10.0);
            for (var frame = 0; frame < 600; frame++)
                frameSteps.Advance(1.0 / 60.0);

            Assert.That(frameSteps.Engine.State.ElapsedTime,
                Is.EqualTo(largeStep.Engine.State.ElapsedTime).Within(0.000001));
            Assert.That(frameSteps.Engine.State.Variables["fireIntensity"],
                Is.EqualTo(largeStep.Engine.State.Variables["fireIntensity"]).Within(0.000001));
            Assert.That(frameSteps.Engine.State.Variables["smokeDensity"],
                Is.EqualTo(largeStep.Engine.State.Variables["smokeDensity"]).Within(0.000001));
            Assert.That(frameSteps.Engine.State.Variables["victimRisk"],
                Is.EqualTo(largeStep.Engine.State.Variables["victimRisk"]).Within(0.000001));
        }

        [Test]
        public void Subsecond_Advance_Updates_Elapsed_Time_But_Not_Tick_Rules()
        {
            var run = new SimulationRun(LoadScenario());
            run.Start();

            var initialFire = run.Engine.State.Variables["fireIntensity"];
            run.Advance(0.4);

            Assert.That(run.Engine.State.ElapsedTime, Is.EqualTo(0.4).Within(0.000001));
            Assert.That(run.Engine.State.Variables["elapsedTime"], Is.EqualTo(0.4).Within(0.000001));
            Assert.That(run.Engine.State.Variables["fireIntensity"], Is.EqualTo(initialFire).Within(0.000001));

            run.Advance(0.6);
            Assert.That(run.Engine.State.Variables["fireIntensity"], Is.GreaterThan(initialFire));
        }
    }
}
