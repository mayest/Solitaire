import Foundation

/// A lesson is a replay of legal moves. Only board values are retained, never a player's Session.
public struct Tutorial {
  public struct Step: Decodable {
    public let title, action, why: String
    let source, target: String
    let count: Int
  }
  private struct File: Decodable {
    let game, goal, summary: String
    let deal: Int
    let suits: Int?
    let steps: [Step]
  }
  public let goal, summary: String
  public let deal: Int
  public let steps: [Step]
  public let moves: [Move]
  public let frames: [Board]

  public static func load(_ kind: Kind, directory: URL? = nil) throws -> Tutorial {
    let name = kind.rawValue.replacingOccurrences(of: " ", with: "") + ".json"
    let folder: URL
    if let directory {
      folder = directory
    } else if Bundle.main.bundleURL.pathExtension == "app" {
      guard let resources = Bundle.main.resourceURL else { throw CocoaError(.fileNoSuchFile) }
      folder = resources.appending(path: "Tutorials")
    } else {
      #if BUNDLED_LESSONS
        throw CocoaError(.fileNoSuchFile)
      #else
        // SwiftPM development builds run directly from the source checkout.
        folder =
          URL(fileURLWithPath: #filePath).deletingLastPathComponent()
          .appending(path: "../../../Shared/Tutorials").standardizedFileURL
      #endif
    }
    return try Tutorial(kind, data: Data(contentsOf: folder.appending(path: name)))
  }

  public init(_ kind: Kind, data: Data) throws {
    let file = try JSONDecoder().decode(File.self, from: data)
    let invalid = CocoaError(.fileReadCorruptFile)
    guard file.game == kind.rawValue, (1...999999).contains(file.deal),
      !file.steps.isEmpty, file.suits == (kind == .spider ? 1 : nil)
    else { throw invalid }
    goal = file.goal
    summary = file.summary
    deal = file.deal
    steps = file.steps
    var board = Board(kind, file.deal)
    var boards = [board]
    var script = [Move]()
    func place(_ code: String) throws -> Place {
      if code == "w" { return .waste }
      if code == "s" { return .stock }
      guard let number = Int(code.dropFirst()), number > 0 else { throw invalid }
      switch code.first {
      case "c": return .column(number - 1)
      case "h": return .home(number - 1)
      case "f": return .cell(number - 1)
      default: throw invalid
      }
    }
    for step in file.steps {
      let move = try Move(place(step.source), step.count, place(step.target))
      // Check against enumerated moves before using any external index.
      guard board.moves.contains(move), board.play(move) else { throw invalid }
      script.append(move)
      boards.append(board)
    }
    moves = script
    frames = boards
  }
}
