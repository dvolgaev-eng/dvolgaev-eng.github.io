using System;
using System.Collections.Generic;
using System.Linq;

namespace Salesforce.GSAR.Core
{
    public enum RunCommandKind
    {
        Start,
        Advance,
        Perform,
        Stop
    }

    [Serializable]
    public sealed class RunCommand
    {
        public RunCommandKind Kind;
        public double DurationSeconds;
        public string ActionId;
        public string Source;
        public string Reason;

        public static RunCommand Start()
        {
            return new RunCommand { Kind = RunCommandKind.Start };
        }

        public static RunCommand Advance(double durationSeconds)
        {
            return new RunCommand { Kind = RunCommandKind.Advance, DurationSeconds = durationSeconds };
        }

        public static RunCommand Perform(string actionId, string source = "touch")
        {
            return new RunCommand
            {
                Kind = RunCommandKind.Perform,
                ActionId = actionId,
                Source = source
            };
        }

        public static RunCommand Stop(string reason = "Stopped by operator")
        {
            return new RunCommand { Kind = RunCommandKind.Stop, Reason = reason };
        }
    }

    [Serializable]
    public sealed class WhatIfComparison
    {
        public DebriefResult Baseline;
        public DebriefResult Alternative;
        public Dictionary<string, double> VariableDelta = new Dictionary<string, double>();
        public int ScoreDelta;
    }

    public sealed class SimulationRun
    {
        public ScenarioDefinition Scenario { get; }
        public SimulationEngine Engine { get; private set; }
        public IReadOnlyList<RunCommand> Commands => _commands.AsReadOnly();

        private readonly List<RunCommand> _commands = new List<RunCommand>();

        public SimulationRun(ScenarioDefinition scenario)
        {
            Scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
            Engine = new SimulationEngine(scenario);
        }

        public void Start()
        {
            Execute(RunCommand.Start(), true);
        }

        public void Advance(double durationSeconds)
        {
            Execute(RunCommand.Advance(durationSeconds), true);
        }

        public void Perform(string actionId, string source = "touch")
        {
            Execute(RunCommand.Perform(actionId, source), true);
        }

        public void Stop(string reason = "Stopped by operator")
        {
            Execute(RunCommand.Stop(reason), true);
        }

        public SimulationRun Replay()
        {
            return ReplayTo(_commands.Count);
        }

        public SimulationRun ReplayTo(int commandCount)
        {
            if (commandCount < 0 || commandCount > _commands.Count)
                throw new ArgumentOutOfRangeException(nameof(commandCount));

            var replay = new SimulationRun(Scenario);
            for (var index = 0; index < commandCount; index++)
                replay.Execute(Clone(_commands[index]), true);
            return replay;
        }

        public SimulationRun ForkAt(int commandCount, IEnumerable<RunCommand> alternativeTail)
        {
            var fork = ReplayTo(commandCount);
            if (alternativeTail == null) return fork;

            foreach (var command in alternativeTail)
                fork.Execute(Clone(command), true);
            return fork;
        }

        public WhatIfComparison CompareWhatIf(int branchCommandIndex, IEnumerable<RunCommand> alternativeTail)
        {
            var baseline = DebriefEvaluator.Evaluate(Scenario, Engine.State);
            var alternativeRun = ForkAt(branchCommandIndex, alternativeTail);
            var alternative = DebriefEvaluator.Evaluate(Scenario, alternativeRun.Engine.State);

            var keys = new HashSet<string>(Engine.State.Variables.Keys, StringComparer.Ordinal);
            keys.UnionWith(alternativeRun.Engine.State.Variables.Keys);
            var delta = keys.ToDictionary(
                key => key,
                key => Read(alternativeRun.Engine.State, key) - Read(Engine.State, key),
                StringComparer.Ordinal);

            return new WhatIfComparison
            {
                Baseline = baseline,
                Alternative = alternative,
                VariableDelta = delta,
                ScoreDelta = alternative.Score - baseline.Score
            };
        }

        private void Execute(RunCommand command, bool record)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));

            switch (command.Kind)
            {
                case RunCommandKind.Start:
                    Engine.Start();
                    break;
                case RunCommandKind.Advance:
                    Engine.Advance(command.DurationSeconds);
                    break;
                case RunCommandKind.Perform:
                    Engine.Perform(command.ActionId, command.Source);
                    break;
                case RunCommandKind.Stop:
                    Engine.Stop(command.Reason);
                    break;
                default:
                    throw new SimulationException("Unsupported run command: " + command.Kind);
            }

            if (record) _commands.Add(Clone(command));
        }

        private static RunCommand Clone(RunCommand command)
        {
            return new RunCommand
            {
                Kind = command.Kind,
                DurationSeconds = command.DurationSeconds,
                ActionId = command.ActionId,
                Source = command.Source,
                Reason = command.Reason
            };
        }

        private static double Read(SimulationState state, string key)
        {
            double value;
            return state.Variables.TryGetValue(key, out value) ? value : 0;
        }
    }
}
