import Foundation
import Testing
@testable import GSARCore

private func fireScenario() throws -> Scenario {
    let root = URL(fileURLWithPath: #filePath)
        .deletingLastPathComponent()
        .deletingLastPathComponent()
        .deletingLastPathComponent()
    return try ScenarioCodec.decode(
        Data(contentsOf: root.appendingPathComponent("Scenarios/fire_v1.json"))
    )
}

@Test("Scenario JSON validates")
func validates() throws {
    let scenario = try fireScenario()
    #expect(scenario.actions.count == 7)
    #expect(scenario.rules.count >= 10)
}

@Test("Incident evolves without a response")
func evolves() throws {
    var engine = SimulationEngine(scenario: try fireScenario())
    try engine.start()
    try engine.advance(by: 10)
    #expect(engine.state.variables["fireIntensity", default: 0] > 25)
    #expect(engine.state.variables["smokeDensity", default: 0] > 16)
    #expect(engine.state.status == .active)
}

@Test("Safe sequence stabilizes the incident")
func safeSequence() throws {
    let scenario = try fireScenario()
    var engine = SimulationEngine(scenario: scenario)
    try engine.start()
    try engine.advance(by: 4)
    for action in [
        "observe",
        "raiseAlarm",
        "isolateArea",
        "startEvacuation",
        "startEvacuation",
        "callResponders",
        "useExtinguisher"
    ] {
        try engine.perform(actionID: action, source: "test")
    }
    #expect(engine.state.status == .stabilized)
    let result = DebriefEvaluator.evaluate(scenario: scenario, state: engine.state)
    #expect(result.score >= 90)
    #expect(!result.criticalFailureApplied)
}

@Test("Unsafe door action worsens multiple variables")
func unsafeDoor() throws {
    var engine = SimulationEngine(scenario: try fireScenario())
    try engine.start()
    let fire = engine.state.variables["fireIntensity", default: 0]
    let smoke = engine.state.variables["smokeDensity", default: 0]
    let risk = engine.state.variables["victimRisk", default: 0]
    try engine.perform(actionID: "openDoor")
    #expect(engine.state.variables["fireIntensity", default: 0] == fire + 20)
    #expect(engine.state.variables["smokeDensity", default: 0] == smoke + 15)
    #expect(engine.state.variables["victimRisk", default: 0] == risk + 20)
}

@Test("Critical omission caps the score")
func scoreCap() throws {
    let scenario = try fireScenario()
    var engine = SimulationEngine(scenario: scenario)
    try engine.start()
    for action in [
        "observe",
        "isolateArea",
        "startEvacuation",
        "callResponders",
        "useExtinguisher"
    ] {
        try engine.perform(actionID: action)
    }
    let result = DebriefEvaluator.evaluate(scenario: scenario, state: engine.state)
    #expect(result.criticalFailureApplied)
    #expect(result.score <= scenario.criticalFailureScoreCap)
}
