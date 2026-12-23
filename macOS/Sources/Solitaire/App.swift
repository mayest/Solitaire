import Combine
import Rules
import SwiftUI

@main struct SolitaireApp: App {
  private var decks = DeckPreferences()
  @StateObject private var game = Game()
  @Environment(\.openWindow) var open
  var body: some Scene {
    Window("Solitaire", id: "game") {
      Group {
        if let practice = game.tutorialGame, let lesson = practice.tutorial {
          TutorialView(game: practice, lesson: lesson) { game.tutorialGame = nil }
        } else {
          MainView(game: game)
        }
      }.environment(\.faceDeck, decks.face).environment(\.backDeck, decks.back)
        .environment(\.thaiDigits, decks.thai)
        .alert("Couldn’t load this tutorial", isPresented: $game.lessonError) {
          Button("OK") {}
        } message: {
          Text("Check that the app includes the shared lesson files. Your game is unchanged.")
        }
    }.defaultSize(width: 1090, height: 805)
      .windowStyle(.hiddenTitleBar)
      .commands {
        CommandGroup(replacing: .appInfo) {
          Button("About Solitaire") { AboutSolitaire.show() }.disabled(game.tutorialGame != nil)
        }
        CommandGroup(replacing: .newItem) {
          Group {
            Button("New Deal") { game.request() }.keyboardShortcut("n")
            Button("Choose Deal…") { game.choose = true }.keyboardShortcut("d")
            Button("Restart Deal") { game.request(game.session.deal) }.keyboardShortcut("r")
          }.disabled(game.tutorialGame != nil)
        }
        CommandGroup(replacing: .undoRedo) {
          Group {
            Button("Undo") { game.undo() }.keyboardShortcut("z").disabled(
              !game.session.canUndo || game.paused)
            Button("Redo") { game.redo() }.keyboardShortcut("z", modifiers: [.command, .shift])
              .disabled(!game.session.canRedo || game.paused)
          }.disabled(game.tutorialGame != nil)
        }
        CommandMenu("Game") {
          Button("Card Designs…") { open(id: "designs") }.keyboardShortcut(
            ",", modifiers: [.command, .shift])
          Group {
            Button("Game Library") { game.library = true }.keyboardShortcut("l")
            Button("FreeCell") { game.switchTo(.freeCell) }.keyboardShortcut("1")
            Button("Klondike") { game.switchTo(.klondike) }.keyboardShortcut("2")
            Button("Spider") { game.switchTo(.spider) }.keyboardShortcut("3")
            Button("Pyramid") { game.switchTo(.pyramid) }.keyboardShortcut("4")
            Button("TriPeaks") { game.switchTo(.triPeaks) }.keyboardShortcut("5")
            Button("Yukon") { game.switchTo(.yukon) }.keyboardShortcut("6")
            Button("Forty Thieves") { game.switchTo(.fortyThieves) }.keyboardShortcut("7")
            Button("Golf") { game.switchTo(.golf) }.keyboardShortcut("8")
            Divider()
            Button("End Game") { game.requestEnd() }.disabled(game.session.isEmpty)
            Divider()
            Button("Hint") { game.hint() }.keyboardShortcut("h", modifiers: [.command, .shift])
              .disabled(game.blocked)
            Button(game.paused ? "Resume" : "Pause") { game.paused.toggle() }.keyboardShortcut("p")
              .disabled(!game.session.active)
            if game.kind == .spider {
              Menu("New Spider Deal") {
                ForEach(SpiderSuits.allCases, id: \.self) { mode in
                  Button(mode.label) { game.request(suits: mode) }
                }
              }
            } else if game.kind.hasFoundations {
              Toggle("Auto-move safe cards", isOn: $game.session.automatic)
            }
            Divider()
            Button("Statistics") { open(id: "stats") }.keyboardShortcut("i")
          }.disabled(game.tutorialGame != nil)
        }
        CommandGroup(replacing: .help) {
          Button("Show Me How to Play") { game.teach(game.kind) }.keyboardShortcut(
            "t", modifiers: [.command, .shift]
          ).disabled(game.tutorialGame != nil)
          Button("Solitaire Help") { AppHelp.open("index") }.keyboardShortcut("?")
        }
      }
    Window("Card Designs", id: "designs") { CardDesigns() }.windowResizability(
      .contentSize)
    Window("Solitaire Statistics", id: "stats") { Stats(game: game) }.defaultSize(
      width: 690, height: 490)
  }
}

struct MainView: View {
  @ObservedObject var game: Game
  @Environment(\.openWindow) var open
  @State private var number = ""
  @State private var suits = SpiderSuits.one
  let tick = Timer.publish(every: 1, on: .main, in: .common).autoconnect()
  var body: some View {
    VStack(spacing: 0) {
      HStack(spacing: 11) {
        Button {
          game.library = true
        } label: {
          Label("Game Library", systemImage: "square.grid.2x2.fill")
            .foregroundStyle(Color.gold).padding(.horizontal, 12).padding(.vertical, 8)
            .background(.white.opacity(0.09), in: Capsule())
        }.help("Game Library (⌘L)")
        VStack(alignment: .leading, spacing: 1) {
          Text(game.kind.rawValue).font(.system(size: 23, weight: .medium, design: .serif))
          Text(
            game.session.isEmpty
              ? "NO ACTIVE DEAL"
              : "DEAL #\(String(game.session.deal))"
                + (game.board.suits.map { "  ·  " + $0.label.uppercased() } ?? "")
          )
          .tracking(1.2).font(.caption2).foregroundStyle(
            Color.gold)
        }
        Spacer()
        Button {
          game.undo()
        } label: {
          Image(systemName: "arrow.uturn.backward")
        }.disabled(!game.session.canUndo || game.paused).help("Undo (⌘Z)")
        Button {
          game.redo()
        } label: {
          Image(systemName: "arrow.uturn.forward")
        }.disabled(!game.session.canRedo || game.paused).help("Redo (⇧⌘Z)")
        Button {
          game.hint()
        } label: {
          Label("Hint", systemImage: "lightbulb")
        }.focusable(false).disabled(game.blocked)
        Divider().frame(height: 24)
        Button {
          open(id: "stats")
        } label: {
          Label("Statistics", systemImage: "chart.bar")
        }
        Button {
          open(id: "designs")
        } label: {
          Image(systemName: "paintpalette")
        }.accessibilityLabel("Card Designs").help("Card Designs (⇧⌘,)")
        Button {
          AppHelp.open(game.kind.helpPage)
        } label: {
          Image(systemName: "questionmark.circle")
        }.help("How to play")
        Menu {
          Button("New Deal") { game.request() }
          Button("Restart Deal") { game.request(game.session.deal) }
          Button("Choose Deal…") { game.choose = true }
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
          Text("New Deal")
        } primaryAction: {
          game.request()
        }
        .menuStyle(.borderlessButton).fixedSize()
        .padding(.horizontal, 13).padding(.vertical, 8).background(
          .white.opacity(0.14), in: Capsule())
      }.focusEffectDisabled().buttonStyle(.plain).font(.system(size: 15, weight: .medium))
        .padding(.horizontal, 26).padding(.top, 19).padding(.bottom, 15).background(Color.night)
      if game.session.isEmpty {
        VStack(spacing: 18) {
          Image(systemName: "suit.spade.fill").font(.system(size: 48)).foregroundStyle(Color.gold)
          Text(game.kind.rawValue).font(.system(size: 34, design: .serif))
          Button("New Deal") { game.request() }.buttonStyle(.borderedProminent).controlSize(.large)
            .tint(.teal)
          Button("Choose Deal…") { game.choose = true }.buttonStyle(.plain)
          if !game.error.isEmpty { Text(game.error).foregroundStyle(.orange) }
        }.frame(maxWidth: .infinity, maxHeight: .infinity)
      } else {
        Table(game: game).id(game.kind).padding(.horizontal, 24).padding(.vertical, 18)
        HStack(spacing: 16) {
          Button {
            game.paused.toggle()
          } label: {
            Image(systemName: game.paused ? "play.fill" : "pause.fill")
          }
          .buttonStyle(.plain).disabled(!game.session.active).help("Pause or resume (⌘P)")
          Button {
            game.requestEnd()
          } label: {
            Label("End Game", systemImage: "stop.circle")
          }.buttonStyle(.plain).help("Clear the table without starting another deal")
          Divider().frame(height: 18)
          Text(duration(game.session.seconds)).monospacedDigit()
          Text(game.session.moves == 1 ? "1 move" : "\(game.session.moves) moves")
          Spacer()
          if !game.error.isEmpty {
            Text(game.error).foregroundStyle(.orange)
          } else if !game.blocked && game.board.finish != nil {
            Button("Finish Game") {
              game.session.finish()
              game.changed()
            }
          } else {
            Text(game.message).foregroundStyle(Color.gold)
          }
          Spacer()
          ProgressView(value: Double(game.board.score), total: Double(game.kind.goal)).tint(
            Color.gold
          ).frame(width: 90)
          Text(
            game.kind == .spider
              ? "\(game.board.score) / 8 runs" : "\(game.board.score) / \(game.kind.goal)"
          )
          .monospacedDigit()
        }.padding(.horizontal, 26).frame(height: 46).background(Color.night.opacity(0.7))
      }
    }
    .background(
      RadialGradient(colors: [.tealFelt, .night], center: .center, startRadius: 40, endRadius: 850)
        .ignoresSafeArea()
    )
    .focusEffectDisabled()
    .preferredColorScheme(.dark).frame(minWidth: 850, minHeight: 650)
    .onReceive(tick) { _ in
      if NSApp.modalWindow == nil && game.tutorialGame == nil && game.session.active && !game.paused
        && NSApp.isActive
        && game.pending == nil
        && !game.choose && !game.library
        && NSApp.windows.contains(where: {
          $0.title == "Solitaire" && $0.isVisible && !$0.isMiniaturized
        })
      {
        game.session.seconds += 1
        if game.session.seconds % 10 == 0 { game.save() }
      }
    }
    .onChange(of: game.session.automatic) { game.save() }
    .onReceive(NotificationCenter.default.publisher(for: NSApplication.willTerminateNotification)) {
      _ in game.save()
    }
    .onDisappear { game.save() }
    .onExitCommand { game.clear() }
    .alert(
      "End this game?",
      isPresented: Binding(get: { game.pending != nil }, set: { if !$0 { game.pending = nil } }),
      presenting: game.pending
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
          "This will record a loss and clear the table. To keep this deal for later, cancel and quit Solitaire instead."
        )
      case .deal: Text("This will record a loss and start another game.")
      }
    }
    .sheet(isPresented: $game.library) { GameLibrary(game: game) }
    .sheet(isPresented: $game.choose) {
      VStack(alignment: .leading, spacing: 15) {
        Text("Choose a \(game.kind.rawValue) deal").font(.title2)
        if game.kind == .spider {
          Picker("Difficulty", selection: $suits) {
            ForEach(SpiderSuits.allCases, id: \.self) { Text($0.label).tag($0) }
          }.pickerStyle(.segmented).labelsHidden().onAppear { suits = game.board.suits ?? .one }
        }
        TextField("1–999999", text: $number)
        HStack {
          Spacer()
          Button("Cancel") { game.choose = false }.keyboardShortcut(.cancelAction)
          Button("Deal") {
            game.choose = false
            if let n = Int(number) { game.request(n, suits: game.kind == .spider ? suits : nil) }
          }.keyboardShortcut(.defaultAction).disabled(!(1...999999).contains(Int(number) ?? 0))
        }
      }.padding(25).frame(width: 320)
    }
  }
}
