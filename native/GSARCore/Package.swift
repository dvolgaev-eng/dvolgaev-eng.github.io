// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "GSARCore",
    platforms: [
        .iOS(.v17),
        .macOS(.v14)
    ],
    products: [
        .library(name: "GSARCore", targets: ["GSARCore"])
    ],
    targets: [
        .target(name: "GSARCore"),
        .testTarget(name: "GSARCoreTests", dependencies: ["GSARCore"])
    ]
)
