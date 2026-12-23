import XCTest

@MainActor final class SolitaireUITests: XCTestCase {
  let app = XCUIApplication()
  override func setUp() async throws {
    continueAfterFailure = false
    app.launchArguments = ["--playtest"]
    if name.contains("testVictoryReduced") { app.launchArguments.append("--test-reduced-victory") }
    if name.contains("testVictory") {
      app.launchEnvironment["SOLITAIRE_TEST_DEALS"] = try victoryDeals()
    }
    app.launch()
  }

  func capture(_ label: String) {
    let shot = XCTAttachment(screenshot: XCUIScreen.main.screenshot())
    shot.name = label
    shot.lifetime = .keepAlways
    add(shot)
  }

  func tap(_ label: String, file: StaticString = #filePath, line: UInt = #line) {
    let button = app.buttons[label].firstMatch
    XCTAssertTrue(
      button.exists || button.waitForExistence(timeout: 4), label, file: file, line: line)
    button.tap()
  }

  func testOnlineHelpLinks() {
    tap("How to play")
    let back = app.navigationBars.buttons.firstMatch
    XCTAssertTrue(back.waitForExistence(timeout: 4))
    back.tap()
    let search = app.searchFields.firstMatch
    XCTAssertTrue(search.waitForExistence(timeout: 4))
    search.tap()
    search.typeText("Privacy")
    for label in ["Website", "Support", "Privacy Policy"] {
      let link = app.descendants(matching: .any)[label].firstMatch
      XCTAssertTrue(link.waitForExistence(timeout: 4), label)
      XCTAssertTrue(link.isHittable, label)
    }
  }

  func testCelebrationHelp() {
    tap("How to play")
    let back = app.navigationBars.buttons.firstMatch
    XCTAssertTrue(back.waitForExistence(timeout: 4))
    back.tap()
    let search = app.searchFields.firstMatch
    XCTAssertTrue(search.waitForExistence(timeout: 4))
    search.tap()
    search.typeText("Reduce Motion")
    tap("Victory celebrations and Reduce Motion")
    XCTAssertTrue(app.staticTexts["Bouncing cards"].waitForExistence(timeout: 4))
    XCTAssertTrue(app.staticTexts["A gentler celebration"].exists)
    XCTAssertTrue(app.staticTexts["Change the animation"].exists)
    capture("Celebrations")
  }

  func testLibraryAndPanels() {
    XCUIDevice.shared.orientation = .landscapeLeft
    tap("Game Library")
    XCTAssertTrue(app.buttons["FreeCell"].waitForExistence(timeout: 4))
    capture("Library")
    tap("FreeCell")
    XCTAssertTrue(app.staticTexts["FREE CELLS"].waitForExistence(timeout: 4))
    capture("Table")
    tap("Card Designs")
    tap("Next faces")
    tap("Next faces")
    tap("Next backs")
    capture("Designs")
    tap("Restore Defaults")
    tap("Done")
    tap("Statistics")
    XCTAssertTrue(app.buttons["Done"].waitForExistence(timeout: 4))
    capture("Statistics")
    tap("Done")
    tap("How to play")
    XCTAssertTrue(app.navigationBars["FreeCell"].waitForExistence(timeout: 4))
    capture("Rules")
    tap("Done")
    XCUIDevice.shared.orientation = .portrait
    tap("Game Library")
    tap("Spider")
    XCTAssertTrue(app.staticTexts["Spider"].waitForExistence(timeout: 4))
    capture("Spider")
    tap("Show Me How to Play")
    tap("Next")
    capture("Lesson")
    tap("Previous")
    tap("Exit Tutorial")
    app.terminate()
    app.launch()
    XCTAssertTrue(app.staticTexts["Spider"].waitForExistence(timeout: 4))
  }

  func testTouchMoves() {
    XCUIDevice.shared.orientation = .landscapeLeft
    tap("Game Library")
    tap("FreeCell")
    tap("Show Me How to Play")
    let ace = app.otherElements["A♥"].firstMatch
    XCTAssertTrue(ace.waitForExistence(timeout: 4))
    let home = app.staticTexts["♥"].firstMatch
    XCTAssertTrue(home.exists)
    ace.press(forDuration: 0.2, thenDragTo: home)
    XCTAssertTrue(app.staticTexts["Follow the ace"].waitForExistence(timeout: 4))
    app.otherElements["2♥"].firstMatch.doubleTap()
    XCTAssertTrue(app.staticTexts["STEP 3 OF 14"].waitForExistence(timeout: 4))
    tap("Exit Tutorial")
    tap("Game Library")
    tap("Golf")
    tap("Show Me How to Play")
    let queen = app.otherElements["Q♣"].firstMatch
    XCTAssertTrue(queen.waitForExistence(timeout: 4))
    queen.tap()
    XCTAssertTrue(app.staticTexts["Turn around"].waitForExistence(timeout: 4))
    tap("Exit Tutorial")
  }

  func testSavedGame() {
    XCUIDevice.shared.orientation = .landscapeLeft
    tap("Game Library")
    tap("Golf")
    tap("Deal options")
    tap("Choose Deal…")
    let field = app.textFields.firstMatch
    XCTAssertTrue(field.waitForExistence(timeout: 4))
    field.tap()
    field.typeText("8")
    tap("Deal")
    if app.buttons["End and Deal"].waitForExistence(timeout: 2) { tap("End and Deal") }
    let queen = app.otherElements["Q♣"].firstMatch
    XCTAssertTrue(queen.waitForExistence(timeout: 4))
    queen.tap()
    XCTAssertTrue(app.staticTexts["1 move"].waitForExistence(timeout: 4))
    app.terminate()
    app.launch()
    XCTAssertTrue(app.staticTexts["1 move"].waitForExistence(timeout: 4))
    tap("Undo")
    XCTAssertTrue(app.buttons["Redo"].isEnabled)
    tap("Redo")
    tap("Pause")
    XCTAssertTrue(app.staticTexts["Game paused"].waitForExistence(timeout: 4))
    tap("Resume")
  }

  func testKeyboard() {
    XCUIDevice.shared.orientation = .landscapeLeft
    app.typeKey("l", modifierFlags: .command)
    XCTAssertTrue(app.buttons["Klondike"].waitForExistence(timeout: 4))
    tap("Klondike")
    XCTAssertTrue(app.staticTexts["Klondike"].waitForExistence(timeout: 4))
    app.typeKey("8", modifierFlags: .command)
    XCTAssertTrue(app.staticTexts["Golf"].waitForExistence(timeout: 4))
    app.typeKey("d", modifierFlags: .command)
    XCTAssertTrue(app.textFields.firstMatch.waitForExistence(timeout: 4))
    tap("Cancel")
    XCTAssertTrue(app.textFields.firstMatch.waitForNonExistence(timeout: 4))
    app.typeKey("t", modifierFlags: [.shift, .command])
    XCTAssertTrue(app.buttons["Exit Tutorial"].waitForExistence(timeout: 4))
    tap("Exit Tutorial")
  }

  func testOtherWalkthroughs() {
    XCUIDevice.shared.orientation = .landscapeLeft
    for game in ["Klondike", "Pyramid", "TriPeaks", "Yukon", "Forty Thieves"] {
      tap("Game Library")
      tap(game)
      tap("Show Me How to Play")
      XCTAssertTrue(app.buttons["Next"].waitForExistence(timeout: 4))
      capture(game)
      tap("Next")
      XCTAssertTrue(app.buttons["Previous"].isEnabled)
      tap("Exit Tutorial")
    }
  }

  private func victoryDeals() throws -> String {
    func card(_ id: Int) -> [String: Int] { ["id": id] }
    func columns(_ count: Int, _ last: Int) -> [String: Any] {
      [
        "columns": [[card(last)]] + Array(repeating: [], count: count - 1),
        "hidden": Array(repeating: 0, count: count), "stock": [], "waste": [],
      ]
    }
    func foundationDeal(_ variant: String, _ count: Int) -> [String: Any] {
      var b = columns(count == 8 ? 10 : 7, count * 13 - 1)
      b["variant"] = variant
      b["foundations"] = (0..<count).map { i in
        (0..<(i == count - 1 ? 12 : 13)).map { card(13 * i + $0) }
      }
      return b
    }
    func peak(_ pyramid: Bool) -> [String: Any] {
      var cards = [[String: Int]?](repeating: nil, count: 28)
      cards[0] = card(12)
      return ["pyramid": pyramid, "pass": 1, "tableau": cards, "stock": [], "waste": [card(11)]]
    }
    var free = columns(8, 51)
    free["cells"] = Array(repeating: NSNull(), count: 4)
    free["homes"] = [13, 13, 13, 12]
    var klondike = columns(7, 51)
    klondike["homes"] = [13, 13, 13, 12]
    var spider = columns(10, 0)
    spider["suits"] = 1
    spider["completed"] = (1...7).map { card(52 * $0 + 12) }
    spider["columns"] = [(1...12).reversed().map(card), [card(0)]] + Array(repeating: [], count: 8)
    var golf = columns(7, 12)
    golf["variant"] = "golf"
    golf["foundations"] = []
    golf["waste"] = [card(11)]
    let boards = [
      free, klondike, spider, peak(true), peak(false), foundationDeal("yukon", 4),
      foundationDeal("fortyThieves", 8), golf,
    ]
    let sessions: [[String: Any]] = boards.map {
      [
        "board": $0, "seconds": 125, "deal": 42, "moves": 51, "hints": 0, "undos": 0, "history": [],
        "automatic": false, "past": [], "future": [],
      ]
    }
    return String(decoding: try JSONSerialization.data(withJSONObject: sessions), as: UTF8.self)
  }

  func testVictory() {
    XCUIDevice.shared.orientation = .landscapeLeft
    for game in [
      "FreeCell", "Klondike", "Yukon", "Forty Thieves", "Spider", "Golf", "Pyramid", "TriPeaks",
    ] {
      if game != "FreeCell" {
        tap("Game Library")
        tap(game)
      }
      switch game {
      case "Spider":
        app.otherElements["A♠"].firstMatch.doubleTap()
      case "Golf", "Pyramid", "TriPeaks":
        app.otherElements["K♠"].firstMatch.tap()
      default:
        tap("Finish Game")
      }
      XCTAssertTrue(app.buttons["Skip Cascade"].waitForExistence(timeout: 4), game)
      capture(game + "Win")
      XCTAssertFalse(app.staticTexts["Beautifully played!"].exists)
      if game != "FreeCell" { tap("Skip Cascade") }
      XCTAssertTrue(app.staticTexts["Beautifully played!"].waitForExistence(timeout: 10))
    }
    tap("Game Library")
    tap("FreeCell")
    XCTAssertTrue(app.staticTexts["Beautifully played!"].waitForExistence(timeout: 4))
    XCTAssertFalse(app.buttons["Skip Cascade"].exists)
    tap("Statistics")
    XCTAssertTrue(app.staticTexts["1 result"].waitForExistence(timeout: 4))
  }

  func testVictoryReducedMotion() {
    XCUIDevice.shared.orientation = .portrait
    let king = app.otherElements["K♣"].firstMatch
    XCTAssertTrue(king.waitForExistence(timeout: 4))
    king.doubleTap()
    XCTAssertTrue(app.buttons["Skip Cascade"].waitForExistence(timeout: 3))
    capture("GentleWin")
    XCTAssertTrue(app.staticTexts["Beautifully played!"].waitForExistence(timeout: 6))
  }
}
