import Combine
import Rules
import SwiftUI

@main struct SolitairePad: App {
  @StateObject private var game = makeGame()

  @MainActor private static func makeGame() -> Game {
    #if targetEnvironment(simulator)
      // UI tests supply synthetic one-move sessions, never the player's actual saves.
      if CommandLine.arguments.contains("--playtest"),
        let data = ProcessInfo.processInfo.environment["SOLITAIRE_TEST_DEALS"]?.data(using: .utf8),
        let sessions = try? JSONDecoder().decode([Session].self, from: data)
      {
        let folder = URL.temporaryDirectory.appending(path: UUID().uuidString)
        for session in sessions {
          let game = Game(storage: folder, initialKind: session.board.kind)
          game.session = session
          game.save()
        }
        return Game(storage: folder, initialKind: .freeCell)
      }
    #endif
    return Game()
  }
  @Environment(\.scenePhase) private var phase
  private var decks = DeckPreferences()
  @State private var panel: Panel?
  private var atTable: Bool {
    game.tutorialGame == nil && !game.library && !game.choose && game.pending == nil && panel == nil
  }

  var body: some Scene {
    WindowGroup {
      Group {
        if let practice = game.tutorialGame, let lesson = practice.tutorial {
          FittedPanel(width: 710, height: 605) {
            TutorialView(game: practice, lesson: lesson) { game.tutorialGame = nil }
          }
        } else {
          PadTable(game: game, panel: $panel)
        }
      }
      .background(Color.night.ignoresSafeArea())
      .environment(\.faceDeck, decks.face).environment(\.backDeck, decks.back)
      .environment(\.thaiDigits, decks.thai)
      .preferredColorScheme(.dark).tint(.gold)
      .onChange(of: phase) { if phase != .active { game.save() } }
      .onChange(of: game.session.automatic) { game.save() }
      .alert("Couldn’t load this tutorial", isPresented: $game.lessonError) {
        Button("OK") {}
      } message: {
        Text("Your own deal is unchanged.")
      }
    }
    .commands {
      CommandMenu("Game") {
        Button("Choose Deal…") { game.choose = true }.keyboardShortcut("d").disabled(!atTable)
        Button("Restart Deal") { game.request(game.session.deal) }
          .keyboardShortcut("r").disabled(!atTable || game.session.isEmpty)
        Divider()
        ForEach(Array(Kind.allCases.enumerated()), id: \.offset) { index, kind in
          Button(kind.rawValue) { game.switchTo(kind) }
            .keyboardShortcut(KeyEquivalent(Character(String(index + 1)))).disabled(!atTable)
        }
      }
    }
  }
}

private enum Panel: String, Identifiable {
  case stats, designs, help
  var id: String { rawValue }
}

// Full-sized controls on iPad. Fit wide panels into smaller multitasking windows.
private struct FittedPanel<Content: View>: View {
  let width, height: CGFloat
  var expand = true
  @ViewBuilder var content: () -> Content
  var body: some View {
    GeometryReader { geometry in
      let size = geometry.size
      let scale = min(1, size.width / width, size.height / height)
      content()
        .frame(
          width: expand ? size.width / scale : width, height: expand ? size.height / scale : height
        )
        .scaleEffect(scale).position(x: size.width / 2, y: size.height / 2)
    }
  }
}

private struct PadTable: View {
  @ObservedObject var game: Game
  @Environment(\.scenePhase) private var phase
  @Binding var panel: Panel?
  @State private var number = ""
  @State private var suits = SpiderSuits.one
  @State private var chosen: Int?
  private let tick = Timer.publish(every: 1, on: .main, in: .common).autoconnect()

  var body: some View {
    GeometryReader { proxy in
      let compact = proxy.size.width < 920
      VStack(spacing: 0) {
        header(compact: compact)
        if game.session.isEmpty {
          VStack(spacing: 18) {
            Image(systemName: "suit.spade.fill").font(.system(size: 48)).foregroundStyle(Color.gold)
            Text(game.kind.rawValue).font(.largeTitle)
            Button("New Deal") { game.request() }.buttonStyle(.borderedProminent).tint(.teal)
            Button("Choose Deal…") { game.choose = true }
            if !game.error.isEmpty { Text(game.error).foregroundStyle(.orange) }
          }.frame(maxWidth: .infinity, maxHeight: .infinity)
        } else {
          Table(game: game).id(game.kind)
            .padding(.horizontal, compact ? 12 : 22).padding(.vertical, 14)
          footer(compact: compact)
        }
      }
      .background(
        RadialGradient(
          colors: [.tealFelt, .night], center: .center, startRadius: 40,
          endRadius: max(proxy.size.width, proxy.size.height) * 0.82
        ).ignoresSafeArea())
    }
    .onReceive(tick) { _ in
      guard phase == .active, panel == nil, game.tutorialGame == nil, !game.library,
        !game.choose, game.pending == nil, !game.paused, game.session.active
      else { return }
      game.session.seconds += 1
      if game.session.seconds % 10 == 0 { game.save() }
    }
    .fullScreenCover(isPresented: $game.library) { PadLibrary(game: game) }
    .fullScreenCover(item: $panel) { item in
      ZStack {
        Color.black.opacity(0.48).ignoresSafeArea()
        switch item {
        case .designs:
          FittedPanel(width: 712, height: 540, expand: false) {
            CardDesigns().clipShape(RoundedRectangle(cornerRadius: 24))
          }
        case .stats:
          FittedPanel(width: 820, height: 610, expand: false) {
            VStack(spacing: 0) {
              Stats(game: game)
              Button("Done") { panel = nil }.buttonStyle(.bordered).padding(.bottom)
            }.background(Color.night, in: RoundedRectangle(cornerRadius: 24))
          }
        case .help: PadHelp(page: game.kind.topic)
        }
      }.presentationBackground(.ultraThinMaterial)
    }
    .onChange(of: game.choose) {
      if game.choose {
        number = ""
        suits = game.board.suits ?? .one
      }
    }
    .sheet(
      isPresented: $game.choose,
      onDismiss: {
        if let chosen {
          self.chosen = nil
          game.request(chosen, suits: game.kind == .spider ? suits : nil)
        }
      }
    ) {
      NavigationStack {
        Form {
          TextField("Deal number (1–999999)", text: $number).keyboardType(.numberPad)
          if game.kind == .spider {
            Picker("Difficulty", selection: $suits) {
              ForEach(SpiderSuits.allCases, id: \.self) { Text($0.label).tag($0) }
            }.pickerStyle(.segmented)
          }
        }.navigationTitle("Choose a " + game.kind.rawValue + " deal").navigationBarTitleDisplayMode(
          .inline
        )
        .toolbar {
          ToolbarItem(placement: .cancellationAction) { Button("Cancel") { game.choose = false } }
          ToolbarItem(placement: .confirmationAction) {
            Button("Deal") {
              chosen = Int(number)
              game.choose = false
            }
            .disabled(!(1...999999).contains(Int(number) ?? 0))
          }
        }
      }.presentationDetents([.medium])
    }
    .alert(
      "End this game?",
      isPresented: Binding(
        get: { game.pending != nil },
        set: { if !$0 { game.pending = nil } }), presenting: game.pending
    ) { action in
      Button("Cancel", role: .cancel) {}
      switch action {
      case .end: Button("End Game", role: .destructive) { game.end() }
      case .deal(let n, let mode):
        Button("End and Deal", role: .destructive) { game.start(n, suits: mode) }
      }
    } message: { action in
      switch action {
      case .end:
        Text(
          "This records a loss and clears the table. To keep your deal, cancel and leave Solitaire."
        )
      case .deal: Text("This records a loss and starts another game.")
      }
    }
  }

  private func icon(_ name: String, _ symbol: String, action: @escaping () -> Void) -> some View {
    Button(action: action) {
      Image(systemName: symbol).frame(width: 44, height: 44).contentShape(Rectangle())
    }.accessibilityLabel(name)
  }

  private func header(compact: Bool) -> some View {
    ViewThatFits(in: .horizontal) {
      HStack(spacing: 4) {
        title(compact)
        Spacer(minLength: 4)
        actions
        Divider().frame(height: 23).padding(.horizontal, 5)
        extras
        deals
      }
      VStack(spacing: 0) {
        HStack {
          title(true)
          Spacer()
          deals
        }
        HStack(spacing: 0) {
          actions
          Spacer()
          extras
        }
      }
    }.buttonStyle(.plain).font(.system(size: 18, weight: .medium))
      .padding(.horizontal, compact ? 10 : 22).padding(.vertical, 6)
      .background(Color.night)
  }

  private func title(_ compact: Bool) -> some View {
    HStack(spacing: 12) {
      Button {
        game.library = true
      } label: {
        HStack {
          Image(systemName: "square.grid.2x2.fill")
          if !compact { Text("Game Library").font(.subheadline.bold()) }
        }.padding(.horizontal, compact ? 12 : 16).frame(height: 44)
          .background(.white.opacity(0.09), in: Capsule()).foregroundStyle(Color.gold)
      }.accessibilityLabel("Game Library").keyboardShortcut("l")
      VStack(alignment: .leading, spacing: 1) {
        Text(game.kind.rawValue).font(.system(size: 22, weight: .medium, design: .serif))
        Text(
          game.session.isEmpty
            ? "NO ACTIVE DEAL"
            : "DEAL #" + String(game.session.deal)
              + (game.board.suits.map { " · " + $0.label.uppercased() } ?? "")
        )
        .font(.caption2.bold()).tracking(1).foregroundStyle(Color.gold)
      }
    }.fixedSize()
  }

  private var actions: some View {
    Group {
      icon("Undo", "arrow.uturn.backward", action: game.undo).keyboardShortcut("z").disabled(
        !game.session.canUndo || game.paused)
      icon("Redo", "arrow.uturn.forward", action: game.redo).keyboardShortcut(
        "z", modifiers: [.command, .shift]
      ).disabled(!game.session.canRedo || game.paused)
      icon("Hint", "lightbulb", action: game.hint).keyboardShortcut(
        "h", modifiers: [.command, .shift]
      ).disabled(game.blocked)
    }
  }
  private var extras: some View {
    Group {
      icon("Statistics", "chart.bar") { panel = .stats }.keyboardShortcut("i")
      icon("Card Designs", "paintpalette") { panel = .designs }.keyboardShortcut(
        ",", modifiers: [.command, .shift])
      icon("Show Me How to Play", "graduationcap") { game.teach(game.kind) }.keyboardShortcut(
        "t", modifiers: [.command, .shift])
      icon("How to play", "questionmark.circle") { panel = .help }
    }
  }
  private var deals: some View {
    HStack(spacing: 0) {
      Button("New Deal") { game.request() }.keyboardShortcut("n")
        .font(.subheadline.bold()).padding(.leading, 16).frame(height: 44)
      Menu {
        Button("Choose Deal…") { game.choose = true }
        Button("Restart Deal") { game.request(game.session.deal) }.disabled(
          game.session.isEmpty)
        if game.kind == .spider {
          Menu("New Spider Deal") {
            ForEach(SpiderSuits.allCases, id: \.self) { mode in
              Button(mode.label) { game.request(suits: mode) }
            }
          }
        } else if game.kind.hasFoundations {
          Toggle("Auto-move safe cards", isOn: $game.session.automatic)
        }
      } label: {
        Image(systemName: "chevron.down").font(.subheadline.bold()).frame(width: 44, height: 44)
      }.accessibilityLabel("Deal options")
    }.fixedSize().background(.white.opacity(0.13), in: Capsule())
  }

  private func footer(compact: Bool) -> some View {
    HStack(spacing: compact ? 8 : 16) {
      icon(game.paused ? "Resume" : "Pause", game.paused ? "play.fill" : "pause.fill") {
        game.paused.toggle()
      }
      .keyboardShortcut("p").disabled(!game.session.active)
      Button {
        game.requestEnd()
      } label: {
        Label("End Game", systemImage: "stop.circle").frame(minHeight: 44)
      }
      Divider().frame(height: 20)
      Text(duration(game.session.seconds)).monospacedDigit()
      Text(game.session.moves == 1 ? "1 move" : "\(game.session.moves) moves")
      Spacer(minLength: 0)
      if !game.error.isEmpty {
        Text(game.error).foregroundStyle(.orange)
      } else if !game.blocked && game.board.finish != nil {
        Button("Finish Game") {
          game.session.finish()
          game.changed()
        }.foregroundStyle(Color.gold)
      } else {
        Text(game.message.inputText).foregroundStyle(Color.gold).minimumScaleFactor(0.8)
      }
      Spacer(minLength: 0)
      if !compact {
        ProgressView(value: Double(game.board.score), total: Double(game.kind.goal)).tint(
          Color.gold
        ).frame(width: 90)
      }
      Text("\(game.board.score) / \(game.kind.goal)").monospacedDigit()
    }.buttonStyle(.plain).font(compact ? .footnote : .callout)
      .padding(.horizontal, compact ? 10 : 22).padding(.vertical, 4).background(
        Color.night.opacity(0.7))
  }
}

private struct PadLibrary: View {
  @ObservedObject var game: Game
  @State private var teaching = false
  var body: some View {
    GeometryReader { geo in
      let count = geo.size.width > 890 ? 4 : geo.size.width > 470 ? 2 : 1
      ScrollView {
        VStack(spacing: 22) {
          HStack {
            Text(teaching ? "Choose a Tutorial" : "Game Library").font(
              .system(size: 30, design: .serif))
            Spacer()
            HelpButton(page: teaching ? "tutorials" : "library", title: "Library")
            Button("Done") { game.library = false }.keyboardShortcut(.cancelAction).frame(
              height: 44)
          }
          Picker("Mode", selection: $teaching) {
            Text("Play").tag(false)
            Text("Show Me How to Play").tag(true)
          }.pickerStyle(.segmented).frame(maxWidth: 440)
          LazyVGrid(
            columns: Array(repeating: GridItem(.flexible(), spacing: 16), count: count), spacing: 16
          ) {
            ForEach(Kind.allCases, id: \.self) { kind in tile(kind) }
          }
        }.padding(24).frame(maxWidth: count == 4 ? 1120 : 640, minHeight: geo.size.height)
          .frame(maxWidth: .infinity)
      }
    }.background(Color.night.ignoresSafeArea())
  }

  private func tile(_ kind: Kind) -> some View {
    let rows = game.history(for: kind)
    let rate =
      rows.isEmpty
      ? "No results"
      : String(format: "%.1f%% wins", 100 * Double(rows.filter(\.won).count) / Double(rows.count))
    return Button {
      game.library = false
      if teaching { game.teach(kind) } else { game.switchTo(kind) }
    } label: {
      VStack(alignment: .leading, spacing: 0) {
        MiniTable(kind: kind).aspectRatio(2.35, contentMode: .fit)
          .background(
            LinearGradient(
              colors: [kind.felt, kind.felt.opacity(0.45)], startPoint: .topLeading,
              endPoint: .bottomTrailing))
        VStack(alignment: .leading, spacing: 6) {
          HStack {
            Text(kind.rawValue).font(.system(size: 21, weight: .medium, design: .serif))
            Spacer()
            Image(
              systemName: teaching
                ? "graduationcap" : (game.kind == kind ? "checkmark.circle.fill" : "chevron.right")
            ).foregroundStyle(Color.gold)
          }
          Text(teaching ? "Start tutorial" : game.status(for: kind)).font(.subheadline)
            .foregroundStyle(Color.gold)
          HStack {
            Text(kind.level)
            Spacer()
            if !teaching { Text(rate) }
          }.font(.caption).foregroundStyle(.secondary)
        }.padding(13).lineLimit(1).minimumScaleFactor(0.75)
      }.background(.white.opacity(0.07)).clipShape(RoundedRectangle(cornerRadius: 16))
        .overlay(
          RoundedRectangle(cornerRadius: 16).stroke(
            game.kind == kind ? Color.gold : .white.opacity(0.15), lineWidth: 1.5))
    }.buttonStyle(.plain).accessibilityIdentifier(kind.rawValue)
  }
}

/// Give the celebration the entire table before presenting the final score.
struct PadVictory: View {
  @ObservedObject var game: Game
  @Environment(\.accessibilityReduceMotion) private var reduceMotion
  @State private var revealed = 0

  private var gentle: Bool {
    #if targetEnvironment(simulator)
      if CommandLine.arguments.contains("--test-reduced-victory") { return true }
    #endif
    return reduceMotion
  }

  var body: some View {
    ZStack(alignment: .topLeading) {
      if gentle {
        // Reveal cards in place, without rapid movement or rotation.
        GeometryReader { geometry in
          let size = geometry.size
          let w = min(118, size.width / 6, size.height / 3.5)
          let gap = w * 1.13
          ForEach(0..<12, id: \.self) { i in
            Face(card: Card((i % 4) * 13 + 12 - i / 4))
              .frame(width: w, height: w * 1.38)
              .position(
                x: size.width / 2 + (CGFloat(i % 4) - 1.5) * gap,
                y: size.height / 2 + (CGFloat(i / 4) - 1) * w * 0.54
              )
              .opacity(i < revealed ? 1 : 0)
              .animation(.easeIn(duration: 0.22), value: revealed)
          }
        }.allowsHitTesting(false).accessibilityHidden(true)
      } else {
        Cascade().accessibilityHidden(true)
      }
      Button("Skip Cascade") { game.celebrating = false }
        .buttonStyle(.bordered).controlSize(.large)
        .background(Color.night.opacity(0.92), in: Capsule())
    }
    .task(id: gentle) {
      do {
        if gentle {
          for count in 1...12 {
            revealed = count
            try await Task.sleep(for: .milliseconds(155))
          }
          try await Task.sleep(for: .milliseconds(1300))
        } else {
          try await Task.sleep(for: .seconds(8))
        }
        try Task.checkCancellation()
        game.celebrating = false
      } catch { return }
    }
  }
}
