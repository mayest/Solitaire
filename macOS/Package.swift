// swift-tools-version: 5.9
import PackageDescription
let package = Package(name: "Solitaire", platforms: [.macOS(.v14), .iOS(.v17)],
  products: [.library(name: "Rules", targets: ["Rules"])], targets: [
    .target(name: "Rules"),
    .executableTarget(name: "Solitaire", dependencies: ["Rules"]),
    .executableTarget(name: "Checks", dependencies: ["Rules"]),
    .testTarget(name: "SolitaireTests", dependencies: ["Solitaire", "Rules"])
])
