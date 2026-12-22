import Foundation

public enum SessionStatus: String, Codable, Sendable { case ready, active, stabilized, failed, stopped }
public enum TriggerKind: String, Codable, Sendable { case tick, action, always }
public enum Comparison: String, Codable, Sendable { case equal, lessThan, lessThanOrEqual, greaterThan, greaterThanOrEqual }
public enum EffectKind: String, Codable, Sendable { case add, set, clampMinimum, clampMaximum, setStatus, emit }
public enum EventKind: String, Codable, Sendable { case lifecycle, action, stateChange, message }
public enum CriterionKind: String, Codable, Sendable { case variableAtMost, variableAtLeast, actionPerformed, actionWithin, actionBefore, stabilized }

public struct ActionDefinition: Codable, Equatable, Sendable {
    public let id: String
    public let title: String
    public let intentHints: [String]
    public let requiresConfirmation: Bool
    public init(id: String, title: String, intentHints: [String] = [], requiresConfirmation: Bool = false) {
        self.id = id; self.title = title; self.intentHints = intentHints; self.requiresConfirmation = requiresConfirmation
    }
}

public struct Trigger: Codable, Equatable, Sendable {
    public let kind: TriggerKind
    public let actionID: String?
    public init(kind: TriggerKind, actionID: String? = nil) { self.kind = kind; self.actionID = actionID }
}

public struct Condition: Codable, Equatable, Sendable {
    public let variable: String
    public let comparison: Comparison
    public let value: Double
    public init(variable: String, comparison: Comparison, value: Double) {
        self.variable = variable; self.comparison = comparison; self.value = value
    }
}

public struct Effect: Codable, Equatable, Sendable {
    public let kind: EffectKind
    public let variable: String?
    public let value: Double?
    public let status: SessionStatus?
    public let message: String?
    public init(kind: EffectKind, variable: String? = nil, value: Double? = nil, status: SessionStatus? = nil, message: String? = nil) {
        self.kind = kind; self.variable = variable; self.value = value; self.status = status; self.message = message
    }
}

public struct Rule: Codable, Equatable, Sendable {
    public let id: String
    public let trigger: Trigger
    public let requiredStatus: SessionStatus?
    public let conditions: [Condition]
    public let effects: [Effect]
    public let once: Bool
    public let priority: Int
    public init(id: String, trigger: Trigger, requiredStatus: SessionStatus? = nil, conditions: [Condition] = [], effects: [Effect], once: Bool = false, priority: Int = 0) {
        self.id = id; self.trigger = trigger; self.requiredStatus = requiredStatus; self.conditions = conditions; self.effects = effects; self.once = once; self.priority = priority
    }
}

public struct Criterion: Codable, Equatable, Sendable {
    public let id: String
    public let title: String
    public let kind: CriterionKind
    public let weight: Double
    public let critical: Bool
    public let variable: String?
    public let threshold: Double?
    public let actionID: String?
    public let otherActionID: String?
    public let evidence: String?
}

public struct Scenario: Codable, Equatable, Sendable {
    public let schemaVersion: Int
    public let id: String
    public let version: Int
    public let title: String
    public let initialVariables: [String: Double]
    public let actions: [ActionDefinition]
    public let rules: [Rule]
    public let evaluation: [Criterion]
    public let criticalFailureScoreCap: Int
}

public struct TimelineEvent: Codable, Equatable, Sendable {
    public let time: TimeInterval
    public let kind: EventKind
    public let identifier: String
    public let message: String
    public let variables: [String: Double]
}

public struct SimulationState: Codable, Equatable, Sendable {
    public var status: SessionStatus
    public var elapsedTime: TimeInterval
    public var variables: [String: Double]
    public var timeline: [TimelineEvent]
}

public struct CriterionResult: Codable, Equatable, Sendable {
    public let id: String
    public let title: String
    public let passed: Bool
    public let critical: Bool
    public let earnedWeight: Double
    public let possibleWeight: Double
    public let explanation: String
    public let evidence: String?
}

public struct Debrief: Codable, Equatable, Sendable {
    public let score: Int
    public let criticalFailureApplied: Bool
    public let criteria: [CriterionResult]
    public let finalState: SimulationState
}

public enum ScenarioError: Error, Equatable, Sendable {
    case unsupportedSchemaVersion(Int), duplicateID(String), invalidWeight(String)
}

public enum ScenarioCodec {
    public static func decode(_ data: Data) throws -> Scenario {
        let scenario = try JSONDecoder().decode(Scenario.self, from: data)
        try validate(scenario)
        return scenario
    }
    public static func validate(_ scenario: Scenario) throws {
        guard scenario.schemaVersion == 1 else { throw ScenarioError.unsupportedSchemaVersion(scenario.schemaVersion) }
        var ids = Set<String>()
        for id in scenario.actions.map(\.id) + scenario.rules.map(\.id) + scenario.evaluation.map(\.id) {
            guard ids.insert(id).inserted else { throw ScenarioError.duplicateID(id) }
        }
        for item in scenario.evaluation where item.weight <= 0 { throw ScenarioError.invalidWeight(item.id) }
    }
}

public enum EngineError: Error, Equatable, Sendable {
    case alreadyStarted, notActive, unknownAction(String), invalidDuration, malformedEffect(String), ruleLoop
}

public struct SimulationEngine: Sendable {
    public let scenario: Scenario
    public private(set) var state: SimulationState
    private var fired = Set<String>()

    public init(scenario: Scenario) {
        self.scenario = scenario
        self.state = SimulationState(status: .ready, elapsedTime: 0, variables: scenario.initialVariables, timeline: [])
    }

    public mutating func start() throws {
        guard state.status == .ready else { throw EngineError.alreadyStarted }
        state.status = .active
        record(.lifecycle, "simulation.started", "Simulation started")
        try settle()
    }

    public mutating func stop(reason: String = "Stopped by operator") {
        state.status = .stopped
        record(.lifecycle, "simulation.stopped", reason)
    }

    public mutating func advance(by duration: TimeInterval) throws {
        guard duration >= 0 else { throw EngineError.invalidDuration }
        guard state.status == .active else { throw EngineError.notActive }
        var left = duration
        while left > 0, state.status == .active {
            let step = min(1, left)
            state.elapsedTime += step
            state.variables["elapsedTime"] = state.elapsedTime
            _ = try apply(trigger: Trigger(kind: .tick))
            try settle()
            left -= step
        }
    }

    public mutating func perform(actionID: String, source: String = "touch") throws {
        guard state.status == .active else { throw EngineError.notActive }
        guard scenario.actions.contains(where: { $0.id == actionID }) else { throw EngineError.unknownAction(actionID) }
        record(.action, actionID, "Action via \(source): \(actionID)")
        _ = try apply(trigger: Trigger(kind: .action, actionID: actionID))
        try settle()
    }

    private mutating func settle() throws {
        for _ in 0..<20 {
            if try !apply(trigger: Trigger(kind: .always)) { return }
        }
        throw EngineError.ruleLoop
    }

    @discardableResult
    private mutating func apply(trigger: Trigger) throws -> Bool {
        let rules = scenario.rules.filter { matches($0.trigger, trigger) }.sorted { $0.priority > $1.priority }
        var applied = false
        for rule in rules {
            if rule.once && fired.contains(rule.id) { continue }
            if let required = rule.requiredStatus, state.status != required { continue }
            if !rule.conditions.allSatisfy(pass) { continue }
            try apply(rule.effects, ruleID: rule.id)
            if rule.once { fired.insert(rule.id) }
            applied = true
        }
        return applied
    }

    private func matches(_ lhs: Trigger, _ rhs: Trigger) -> Bool {
        lhs.kind == rhs.kind && (lhs.kind != .action || lhs.actionID == rhs.actionID)
    }

    private func pass(_ condition: Condition) -> Bool {
        let current = state.variables[condition.variable, default: 0]
        switch condition.comparison {
        case .equal: return current == condition.value
        case .lessThan: return current < condition.value
        case .lessThanOrEqual: return current <= condition.value
        case .greaterThan: return current > condition.value
        case .greaterThanOrEqual: return current >= condition.value
        }
    }

    private mutating func apply(_ effects: [Effect], ruleID: String) throws {
        for effect in effects {
            switch effect.kind {
            case .add:
                guard let key = effect.variable, let value = effect.value else { throw EngineError.malformedEffect(ruleID) }
                state.variables[key, default: 0] += value; record(.stateChange, ruleID, "\(key)=\(state.variables[key, default: 0])")
            case .set:
                guard let key = effect.variable, let value = effect.value else { throw EngineError.malformedEffect(ruleID) }
                state.variables[key] = value; record(.stateChange, ruleID, "\(key)=\(value)")
            case .clampMinimum:
                guard let key = effect.variable, let value = effect.value else { throw EngineError.malformedEffect(ruleID) }
                state.variables[key] = max(state.variables[key, default: 0], value)
            case .clampMaximum:
                guard let key = effect.variable, let value = effect.value else { throw EngineError.malformedEffect(ruleID) }
                state.variables[key] = min(state.variables[key, default: 0], value)
            case .setStatus:
                guard let status = effect.status else { throw EngineError.malformedEffect(ruleID) }
                state.status = status; record(.lifecycle, ruleID, "Status changed to \(status.rawValue)")
            case .emit:
                record(.message, ruleID, effect.message ?? ruleID)
            }
        }
    }

    private mutating func record(_ kind: EventKind, _ id: String, _ message: String) {
        state.timeline.append(TimelineEvent(time: state.elapsedTime, kind: kind, identifier: id, message: message, variables: state.variables))
    }
}

public enum DebriefEvaluator {
    public static func evaluate(scenario: Scenario, state: SimulationState) -> Debrief {
        let results = scenario.evaluation.map { evaluate($0, state) }
        let possible = results.reduce(0) { $0 + $1.possibleWeight }
        let earned = results.reduce(0) { $0 + $1.earnedWeight }
        let raw = possible == 0 ? 0 : Int((earned / possible * 100).rounded())
        let critical = results.contains { $0.critical && !$0.passed }
        return Debrief(score: max(0, min(100, critical ? min(raw, scenario.criticalFailureScoreCap) : raw)), criticalFailureApplied: critical, criteria: results, finalState: state)
    }

    private static func actionTime(_ id: String?, _ state: SimulationState) -> TimeInterval? {
        guard let id else { return nil }
        return state.timeline.first { $0.kind == .action && $0.identifier == id }?.time
    }

    private static func evaluate(_ c: Criterion, _ state: SimulationState) -> CriterionResult {
        let result: (Bool, String)
        switch c.kind {
        case .variableAtMost:
            let v = state.variables[c.variable ?? "", default: 0], t = c.threshold ?? 0
            result = (v <= t, "Final value \(v); target ≤ \(t).")
        case .variableAtLeast:
            let v = state.variables[c.variable ?? "", default: 0], t = c.threshold ?? 0
            result = (v >= t, "Final value \(v); target ≥ \(t).")
        case .actionPerformed:
            let ok = actionTime(c.actionID, state) != nil
            result = (ok, ok ? "Required action performed." : "Required action missing.")
        case .actionWithin:
            let t = c.threshold ?? 0, when = actionTime(c.actionID, state)
            result = (when.map { $0 <= t } ?? false, when.map { "Action at \($0)s; target ≤ \(t)s." } ?? "Action missing; target ≤ \(t)s.")
        case .actionBefore:
            let a = actionTime(c.actionID, state), b = actionTime(c.otherActionID, state)
            result = (a != nil && b != nil && a! <= b!, "Required action order evaluated from timeline.")
        case .stabilized:
            result = (state.status == .stabilized, "Final status: \(state.status.rawValue).")
        }
        return CriterionResult(id: c.id, title: c.title, passed: result.0, critical: c.critical, earnedWeight: result.0 ? c.weight : 0, possibleWeight: c.weight, explanation: result.1, evidence: c.evidence)
    }
}
