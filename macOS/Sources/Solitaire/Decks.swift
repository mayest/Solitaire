import ImageIO
import Rules
import SwiftUI

enum Deck: String, CaseIterable {
  case classic, modern, siam, english
  case versailles, russia, egypt, china, japan, india, ottoman, scotland, persia, austria

  var title: String {
    switch self {
    case .classic: "Classic"
    case .modern: "Modern"
    case .siam: "Royal Siam"
    case .english: "English Court"
    case .versailles: "Versailles"
    case .russia: "Imperial Russia"
    case .egypt: "Ancient Egypt"
    case .china: "Imperial China"
    case .japan: "Imperial Japan"
    case .india: "Mughal India"
    case .ottoman: "Ottoman Empire"
    case .scotland: "Royal Scotland"
    case .persia: "Ancient Persia"
    case .austria: "Habsburg Austria"
    }
  }

  var royal: Bool { self != .classic && self != .modern }

  func index(for card: Card, thai: Bool) -> String {
    guard self == .siam && thai else { return card.label }
    return ["A", "๒", "๓", "๔", "๕", "๖", "๗", "๘", "๙", "๑๐", "J", "Q", "K"][card.rank - 1]
  }

  // Each atlas has five panels. Skip the thin dividers at the panel boundaries.
  private final class Artwork {
    let panels: [Image]
    init(_ panels: [Image]) { self.panels = panels }
  }
  // Load only the selected artwork. Keep recent choices for quick browsing.
  private static let cache: NSCache<NSString, Artwork> = {
    let cache = NSCache<NSString, Artwork>()
    cache.countLimit = 4
    return cache
  }()

  var panels: [Image]? {
    guard royal else { return nil }
    let key = rawValue as NSString
    if let cached = Self.cache.object(forKey: key) { return cached.panels }
    #if BUNDLED_LESSONS
      guard
        let url = Bundle.main.url(
          forResource: rawValue, withExtension: "png", subdirectory: "Decks")
      else { return nil }
    #else
      let url = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
        .appending(path: "../../../Shared/Decks/\(rawValue).png").standardizedFileURL
    #endif
    guard let data = CGImageSourceCreateWithURL(url as CFURL, nil),
      let source = CGImageSourceCreateImageAtIndex(data, 0, nil)
    else { return nil }
    guard source.width == 2172, source.height == 724 else { return nil }
    let edges: [Int]
    switch self {
    case .ottoman: edges = [0, 403, 856, 1303, 1765, 2172]
    case .japan: edges = [0, 434, 869, 1303, 1745, 2172]
    case .austria: edges = [0, 434, 869, 1301, 1736, 2172]
    case .scotland: edges = [0, 434, 869, 1304, 1740, 2172]
    default: edges = [0, 434, 869, 1303, 1738, 2172]
    }
    let panels = zip(edges, edges.dropFirst()).compactMap { left, right -> Image? in
      let rect = CGRect(x: left + 3, y: 2, width: right - left - 6, height: 720)
      guard let crop = source.cropping(to: rect) else {
        return nil
      }
      return Image(decorative: crop, scale: 1).interpolation(.high)
    }
    guard panels.count == 5 else { return nil }
    Self.cache.setObject(Artwork(panels), forKey: key)
    return panels
  }
}

private struct FaceKey: EnvironmentKey { static let defaultValue = Deck.classic }
private struct BackKey: EnvironmentKey { static let defaultValue = Deck.classic }

private struct ThaiKey: EnvironmentKey { static let defaultValue = true }

extension EnvironmentValues {
  var thaiDigits: Bool {
    get { self[ThaiKey.self] }
    set { self[ThaiKey.self] = newValue }
  }
  var faceDeck: Deck {
    get { self[FaceKey.self] }
    set { self[FaceKey.self] = newValue }
  }
  var backDeck: Deck {
    get { self[BackKey.self] }
    set { self[BackKey.self] = newValue }
  }
}

struct DeckPreferences: DynamicProperty {
  private static let prefix = CommandLine.arguments.contains("--playtest") ? "playtest." : ""
  init() {
    let key = Self.prefix + "cardBack"
    if let saved = UserDefaults.standard.string(forKey: key), Deck(rawValue: saved) == nil {
      UserDefaults.standard.removeObject(forKey: key)
    }
  }
  @AppStorage(prefix + "thaiDigits") var thai = true
  @AppStorage(prefix + "cardFace") var face = Deck.classic
  @AppStorage(prefix + "cardBack") var back = Deck.classic
}

struct CardDesigns: View {
  @Environment(\.dismiss) private var dismiss
  private var decks = DeckPreferences()
  var body: some View {
    VStack(alignment: .leading, spacing: 18) {
      HStack {
        Text("Card Designs").font(.system(size: 30, design: .serif))
        Spacer()
        HelpButton(page: "designs", title: "Card Designs")
      }
      HStack(alignment: .bottom, spacing: 12) {
        ForEach([12, 24, 49, 29], id: \.self) { id in
          Face(card: Card(id)).frame(width: 92, height: 127)
        }
        ZStack(alignment: .top) {
          ForEach(0..<3) { i in
            Face(card: Card([9, 21, 0][i]), strip: i == 2 ? nil : 24)
              .frame(width: 92, height: 127).offset(y: CGFloat(i * 24))
          }
        }.frame(height: 175, alignment: .top)
        CardBack().frame(width: 92, height: 127)
      }.padding(18).background(Color.tealFelt, in: RoundedRectangle(cornerRadius: 14))
        .environment(\.faceDeck, decks.face).environment(\.backDeck, decks.back)
        .environment(\.thaiDigits, decks.thai)
      row("Faces", decks.$face)
      if decks.face == .siam {
        Picker("Royal Siam ranks", selection: decks.$thai) {
          Text("Thai  ๒–๑๐").tag(true)
          Text("Standard  2–10").tag(false)
        }.pickerStyle(.segmented).frame(width: 390)
      }
      row("Backs", decks.$back)
      HStack {
        Button("Restore Defaults") {
          decks.thai = true
          decks.face = .classic
          decks.back = .classic
        }
        Button("Match Back to Faces") { decks.back = decks.face }.disabled(decks.face == decks.back)
        Spacer()
        Button("Done") { dismiss() }.keyboardShortcut(.defaultAction)
      }.controlSize(.large)
        #if os(iOS)
          .buttonStyle(.bordered)
        #endif
    }.frame(width: 648).padding(24).background(Color.night).preferredColorScheme(.dark)
      .focusEffectDisabled()
  }

  private func row(_ name: String, _ selection: Binding<Deck>)
    -> some View
  {
    let choices = Deck.allCases
    let current = choices.firstIndex(of: selection.wrappedValue) ?? 0
    return HStack(spacing: 12) {
      Text(name).fontWeight(.semibold).frame(width: 54, alignment: .leading)
      Button {
        selection.wrappedValue = choices[(current + choices.count - 1) % choices.count]
      } label: {
        Image(systemName: "chevron.left")
          #if os(iOS)
            .frame(width: 44, height: 44).contentShape(Rectangle())
          #endif
      }
      .accessibilityLabel("Previous " + name.lowercased())
      Picker(name, selection: selection) {
        ForEach(choices, id: \.self) { deck in
          Text(deck.title).tag(deck)
        }
      }.labelsHidden().pickerStyle(.menu).frame(maxWidth: .infinity)
      Button {
        selection.wrappedValue = choices[(current + 1) % choices.count]
      } label: {
        Image(systemName: "chevron.right")
          #if os(iOS)
            .frame(width: 44, height: 44).contentShape(Rectangle())
          #endif
      }
      .accessibilityLabel("Next " + name.lowercased())
      Text("\(current + 1) of \(choices.count)").monospacedDigit()
        .foregroundStyle(.secondary).frame(width: 68)
    }.controlSize(.large)
  }
}
