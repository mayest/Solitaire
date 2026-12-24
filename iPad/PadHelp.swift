import Rules
import SwiftUI

struct HelpButton: View {
  let page: String
  let title: String
  @State private var presented = false
  var body: some View {
    Button {
      presented = true
    } label: {
      Image(systemName: "questionmark.circle").frame(width: 44, height: 44)
    }.accessibilityLabel("Help for " + title)
      .sheet(isPresented: $presented) { PadHelp(page: page) }
  }
}

extension Kind {
  var topic: String { rawValue.lowercased().replacingOccurrences(of: " ", with: "") }
}

private struct Topic: Decodable, Identifiable {
  struct Paragraph: Decodable {
    let heading, text: String
    let items: [String]?
    let link: URL?
    init(_ heading: String, _ text: String, link: URL? = nil) {
      self.heading = heading
      self.text = text
      self.link = link
      items = nil
    }
  }
  let id, title: String
  var sections: [Paragraph]

  static func load() throws -> [Self] {
    guard let url = Bundle.main.url(forResource: "topics", withExtension: "json") else {
      throw CocoaError(.fileNoSuchFile)
    }
    var text = try String(contentsOf: url, encoding: .utf8)
    for (token, value) in [
      ("{Select}", "Tap"), ("{select}", "tap"), ("{Double}", "Double-tap"),
      ("{double}", "double-tap"), ("Quit Solitaire", "Leave Solitaire"),
      ("quit Solitaire", "leave Solitaire"), ("Quit and pick up", "Leave and pick up"),
      ("quit without", "leave without"), ("when you quit", "when you leave the app"),
      ("before quitting", "before closing the app"),
    ] {
      text = text.replacingOccurrences(of: token, with: value)
    }
    var topics = try JSONDecoder().decode([Self].self, from: Data(text.utf8))
    let review = Paragraph(
      "App Store", "Rate or review Tim’s Royal Solitaire on the App Store",
      link: URL(string: "https://apps.apple.com/app/id6851447066?action=write-review"))
    if let i = topics.firstIndex(where: { $0.id == "start" }) {
      topics[i].sections.insert(
        Paragraph(
          "Find your way around",
          "Tap the grid to switch games. Tap the arrow beside New Deal for a numbered deal, a restart or game options. Tap the question mark for the current rules, then use Solitaire Help to browse or search all topics. Turn your iPad sideways for wider cards or upright for more room between rows."
        ), at: 1)
      topics[i].sections.append(
        Paragraph(
          "Celebrate a win",
          "All eight games celebrate a win before showing your result. See Victory celebrations and Reduce Motion in the Help index to learn how your iPad settings change the animation."
        ))
      topics[i].sections.append(review)
    }
    topics.append(
      Topic(
        id: "celebrations", title: "Victory celebrations and Reduce Motion",
        sections: [
          Paragraph(
            "Bouncing cards",
            "With Reduce Motion off, all eight games celebrate a win with the same eight-second cascade of bouncing cards as Solitaire on Mac. On iPad, the result appears after the cascade. Tap Skip Cascade to see your result right away."
          ),
          Paragraph(
            "A gentler celebration",
            "With Reduce Motion on, the cards fade into place one after another without bouncing or spinning. Either way, your win is already recorded and the clock has stopped."
          ),
          Paragraph(
            "Change the animation",
            "On your iPad, open Settings → Accessibility → Motion → Reduce Motion. Turn it off for bouncing cards or on for the gentler celebration. This setting affects other apps too. The change applies to your next win. Reopening a finished deal shows the result without repeating the celebration."
          ),
        ]))
    if let i = topics.firstIndex(where: { $0.id == "statistics" }) {
      topics[i].sections.append(
        Paragraph(
          "Leaving the table",
          "The clock stops while a panel is open or Solitaire is in the background. If you pause the game first, it stays paused until you return and tap Resume or the app is relaunched."
        ))
    }
    topics.append(
      Topic(
        id: "keys", title: "Keyboard shortcuts",
        sections: [
          Paragraph(
            "With an external keyboard",
            "These shortcuts work at the game table. You can also use the touch controls below."),
          Paragraph(
            "⌘L · Game Library", "Tap the grid. Use ⌘1 through ⌘8 to switch games in library order."
          ),
          Paragraph(
            "⇧⌘T · Show Me How to Play", "Tap the graduation cap to start a guided walkthrough."),
          Paragraph(
            "⌘N · New Deal", "Tap New Deal. Use its arrow to choose a deal (⌘D) or restart (⌘R)."),
          Paragraph(
            "⌘Z · Undo     ⇧⌘Z · Redo", "Tap the curved arrows to step backward or forward."),
          Paragraph("⇧⌘H · Hint", "Tap the lightbulb to cycle through suggestions."),
          Paragraph("⌘P · Pause or resume", "Tap the pause or play button below the cards."),
          Paragraph(
            "⌘I · Statistics     ⇧⌘, · Card Designs",
            "Tap the bar chart for results or the palette to change decks."),
        ]))
    let license =
      Bundle.main.url(forResource: "LICENSE", withExtension: nil)
      .flatMap { try? String(contentsOf: $0, encoding: .utf8) } ?? ""
    let version = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? ""
    topics.append(
      Topic(
        id: "about", title: "About Solitaire",
        sections: [
          Paragraph(
            "Solitaire for iPad · " + version,
            "Eight solitaire games by Tim Mayes. Your saved deals, preferences and statistics stay on this iPad."
          ),
          review,
          Paragraph("MIT License", license),
        ]))
    return topics
  }
}

struct PadHelp: View {
  @Environment(\.dismiss) private var dismiss
  @State private var search = ""
  @State private var path: [String]
  private static let topics = (try? Topic.load()) ?? []
  init(page: String) { _path = State(initialValue: page.isEmpty ? [] : [page]) }

  private var websiteLinks: some View {
    Group {
      Link("Website", destination: URL(string: "https://mayest.github.io/Solitaire/")!)
      Link("Support", destination: URL(string: "https://mayest.github.io/Solitaire/support.html")!)
      Link("Privacy Policy", destination: URL(string: "https://mayest.github.io/Solitaire/privacy.html")!)
    }
  }

  private var done: some ToolbarContent {
    ToolbarItem(placement: .confirmationAction) { Button("Done") { dismiss() } }
  }
  var body: some View {
    NavigationStack(path: $path) {
      List {
        ForEach(["Learn to play", "Game rules and strategies", "Using Solitaire"], id: \.self) {
          group in
          let matches = Self.topics.filter { topic in
            let category =
              Kind.allCases.contains { $0.topic == topic.id }
              ? "Game rules and strategies"
              : ["start", "library", "tutorials", "strategy"].contains(topic.id)
                ? "Learn to play" : "Using Solitaire"
            return category == group
              && (search.isEmpty || topic.title.localizedCaseInsensitiveContains(search)
                || topic.sections.contains {
                  ([$0.heading, $0.text] + ($0.items ?? [])).joined(separator: " ")
                    .localizedCaseInsensitiveContains(search)
                })
          }
          if !matches.isEmpty {
            Section(group) {
              ForEach(matches) { topic in NavigationLink(topic.title, value: topic.id) }
            }
          }
        }
        if search.isEmpty || "Website Support Privacy Policy".localizedCaseInsensitiveContains(search) {
          Section("Online") { websiteLinks }
        }
      }
      .overlay { if Self.topics.isEmpty { Text("Couldn’t load the guide.") } }
      .searchable(text: $search, prompt: "Search rules, tips and designs")
      .navigationTitle("Solitaire Help").toolbar { done }
      .navigationDestination(for: String.self) { id in
        if let topic = Self.topics.first(where: { $0.id == id }) {
          ScrollView {
            VStack(alignment: .leading, spacing: 20) {
              if id == "about" { websiteLinks }
              ForEach(topic.sections.indices, id: \.self) { i in
                let section = topic.sections[i]
                VStack(alignment: .leading, spacing: 6) {
                  Text(section.heading).font(.title3.bold()).foregroundStyle(Color.gold)
                  if let link = section.link {
                    Link(section.text, destination: link).foregroundStyle(.mint)
                  } else {
                    Text(section.text).lineSpacing(3)
                  }
                  if let items = section.items {
                    LazyVGrid(columns: [GridItem(.adaptive(minimum: 175), alignment: .leading)]) {
                      ForEach(items, id: \.self) { Text("• " + $0) }
                    }
                  }
                }
              }
              Button("All Help topics") { path = [] }
            }.frame(maxWidth: .infinity, alignment: .leading).padding(24).textSelection(.enabled)
          }.navigationTitle(topic.title).toolbar { done }
        }
      }
    }.tint(.gold).preferredColorScheme(.dark)
  }
}
