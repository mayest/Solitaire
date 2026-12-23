import Rules
import XCTest

@testable import Solitaire

final class InteractionTests: XCTestCase {
  func testNearbyDrops() {
    let source = Place.column(0)
    let left = Place.column(1)
    let right = Place.column(2)
    func drop(
      _ x: CGFloat, _ y: CGFloat = 150, leadX: CGFloat = 0, dx: CGFloat = 100,
      direct: Place? = nil, legal: [Place] = [.column(1)]
    ) -> Place? {
      DropTarget.resolve(
        pointer: CGPoint(x: x, y: y), translation: CGSize(width: dx, height: 0),
        lead: CGPoint(x: leadX, y: 150), width: 100, source: source, direct: direct,
        places: [source, left, right],
        frame: { CGRect(x: $0 == left ? 200 : 310, y: 100, width: 100, height: 138) },
        legal: { legal.contains($0) })
    }
    XCTAssertEqual(drop(175), left)
    XCTAssertNil(drop(174))
    XCTAssertNil(drop(180, 80))
    XCTAssertEqual(drop(180, 85), left)
    XCTAssertEqual(drop(162, leadX: 105), left)
    XCTAssertNil(drop(159, leadX: 105))
    XCTAssertNil(drop(190, dx: 8))
    XCTAssertNil(drop(190, legal: [source]))
    XCTAssertEqual(drop(320, direct: right), left)
    XCTAssertEqual(drop(320, direct: right, legal: [left, right]), right)
    XCTAssertEqual(drop(306, legal: [left, right]), right)
    XCTAssertEqual(drop(230, 700, direct: left), left)
    XCTAssertNil(drop(180, 700))
  }

  @MainActor
  func testClearingSelectedGamePersistsWithoutResettingPlay() throws {
    let folder = URL.temporaryDirectory.appending(path: UUID().uuidString)
    defer { try? FileManager.default.removeItem(at: folder) }
    for kind in [Kind.spider, .freeCell, .klondike] {
      let game = Game(storage: folder, initialKind: kind)
      for mode in SpiderSuits.allCases {
        game.session.start(1, suits: mode)
        XCTAssertTrue(game.session.play(try XCTUnwrap(game.board.moves.first)))
        game.session.end()
      }
      game.session.start(2)
      for _ in 0..<2 {
        XCTAssertTrue(game.session.play(try XCTUnwrap(game.board.moves.first)))
      }
      game.session.undo()
      game.session.seconds = 135
      game.save()
    }
    let game = Game(storage: folder, initialKind: .freeCell)
    let before = game.board
    XCTAssertEqual(game.history(for: .spider).count, 3)
    try game.clearHistory(for: .spider)
    XCTAssertEqual(game.history(for: .freeCell).count, 3)
    try game.clearHistory(for: .freeCell)
    XCTAssertEqual(game.board, before)
    for kind in [Kind.spider, .freeCell, .klondike] {
      let restored = Game(storage: folder, initialKind: kind)
      XCTAssertEqual(restored.session.history.count, kind == .klondike ? 3 : 0)
      XCTAssertEqual(restored.session.seconds, 135)
      XCTAssertEqual(restored.session.deal, 2)
      XCTAssertTrue(restored.session.canUndo && restored.session.canRedo)
    }
  }
}
