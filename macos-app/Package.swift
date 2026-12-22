// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "AmharicKeyboard",
    platforms: [
        .macOS(.v13)
    ],
    products: [
        .library(
            name: "AmharicKeyboardCore",
            targets: ["AmharicKeyboardCore"]
        ),
        .executable(
            name: "AmharicKeyboard",
            targets: ["AmharicKeyboardApp"]
        )
    ],
    targets: [
        .target(
            name: "AmharicKeyboardCore",
            resources: [
                .process("Resources/phonetic_mappings.json")
            ]
        ),
        .executableTarget(
            name: "AmharicKeyboardApp",
            dependencies: ["AmharicKeyboardCore"]
        ),
        .testTarget(
            name: "AmharicKeyboardCoreTests",
            dependencies: ["AmharicKeyboardCore"]
        )
    ]
)
