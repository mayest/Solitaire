import Rules
import SwiftUI
import XCTest

@testable import Solitaire

final class DeckTests: XCTestCase {
  func testRetiredBackPreservesFaces() throws {
    // SwiftPM runs this in the test runner's preferences domain.
    try XCTSkipIf(Bundle.main.bundleIdentifier == "com.tim.solitaire.freecell")
    let defaults = UserDefaults.standard
    let oldFace = defaults.object(forKey: "cardFace")
    let oldBack = defaults.object(forKey: "cardBack")
    defer {
      defaults.set(oldFace, forKey: "cardFace")
      defaults.set(oldBack, forKey: "cardBack")
    }
    defaults.set(Deck.siam.rawValue, forKey: "cardFace")
    defaults.set("photo", forKey: "cardBack")
    let migrated = DeckPreferences()
    XCTAssertEqual(migrated.face, .siam)
    XCTAssertEqual(migrated.back, .classic)
    XCTAssertNil(defaults.object(forKey: "cardBack"))
    for deck in Deck.allCases {
      defaults.set(deck.rawValue, forKey: "cardBack")
      XCTAssertEqual(DeckPreferences().back, deck)
    }
  }

  func testEveryGameHasHelp() throws {
    struct Topic: Decodable { let id: String }
    let root = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
      .appendingPathComponent("../../../Shared/Help/topics.json").standardizedFileURL
    let topics = try JSONDecoder().decode([Topic].self, from: Data(contentsOf: root))
    for kind in Kind.allCases {
      XCTAssertEqual(topics.filter { $0.id == kind.helpPage }.count, 1)
    }
  }

  func testRoyalSiamIsTheOnlyDeckWithAlternateDigits() {
    for deck in Deck.allCases {
      for id in 0..<52 {
        let card = Card(id)
        XCTAssertEqual(deck.index(for: card, thai: false), card.label)
        let expected = ["A", "๒", "๓", "๔", "๕", "๖", "๗", "๘", "๙", "๑๐", "J", "Q", "K"]
        XCTAssertEqual(
          deck.index(for: card, thai: true),
          deck == .siam ? expected[card.rank - 1] : card.label)
      }
    }
  }

  @MainActor
  func testDeckArtwork() throws {
    let decks = Deck.allCases
    XCTAssertEqual(decks.count, 14)
    XCTAssertEqual(Set(decks.map(\.title)).count, decks.count)
    for deck in decks where deck.royal {
      XCTAssertEqual(deck.panels?.count, 5, deck.title)
    }
    // Optional visual reference rendered with the same views as the game.
    guard let path = ProcessInfo.processInfo.environment["SOLITAIRE_DECK_PREVIEW"] else { return }
    let grid = Grid(horizontalSpacing: 24, verticalSpacing: 14) {
      ForEach(0..<(decks.count / 2), id: \.self) { row in
        GridRow {
          ForEach(0..<2) { column in
            let deck = decks[row * 2 + column]
            VStack(alignment: .leading) {
              Text(deck.title).font(.headline).foregroundStyle(Color.gold)
              HStack(spacing: 6) {
                ForEach([12, 24, 49, 29, 0], id: \.self) { id in
                  Face(card: Card(id)).frame(width: 78, height: 108)
                }
                CardBack().frame(width: 78, height: 108)
              }.environment(\.faceDeck, deck).environment(\.backDeck, deck)
            }
          }
        }
      }
    }.padding(20).background(Color.night)
    let renderer = ImageRenderer(content: grid)
    let image = try XCTUnwrap(renderer.cgImage)
    let png = try XCTUnwrap(
      NSBitmapImageRep(cgImage: image).representation(using: .png, properties: [:]))
    try png.write(to: URL(fileURLWithPath: path))
  }
}
