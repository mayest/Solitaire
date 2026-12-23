import Rules
import SwiftUI

private var doubleTapInterval: TimeInterval {
  #if os(iOS)
    return 0.45
  #else
    return NSEvent.doubleClickInterval
  #endif
}

extension String {
  var inputText: String {
    #if os(iOS)
      replacingOccurrences(of: "Click", with: "Tap").replacingOccurrences(of: "click", with: "tap")
    #else
      self
    #endif
  }
}

func duration(_ seconds: Int) -> String {
  String(format: "%d:%02d", seconds / 60, seconds % 60)
}
struct Pick: Equatable {
  let place: Place
  let n: Int
}

@MainActor final class Game: ObservableObject {
  @Published var session = Session()
  @Published var selected: Pick?
  @Published var hintTarget: Place?
  @Published var message = ""
  enum Pending {
    case deal(Int, SpiderSuits?)
    case end
  }
  @Published var pending: Pending?
  private(set) var previous: Board?
  private(set) var turn = 0
  @Published var library = false
  @Published var choose = false
  @Published var celebrating = false
  @Published var error = ""
  @Published var paused = false
  private var lastClick: (Pick, TimeInterval)?
  private var hintIndex = 0
  private let testing = CommandLine.arguments.contains("--playtest")
  private var preference: String { testing ? "testKind" : "lastKind" }
  @Published private var inactive = [Kind: Session]()
  private var pausedGames = Set<Kind>()
  private var unreadable = Set<Kind>()
  @Published var tutorialGame: Game?
  @Published var lessonError = false
  private(set) var tutorial: Tutorial?
  @Published private(set) var step = 0
  @Published var demonstrating = false
  @Published var autoplay = false
  var expected: Move? {
    guard let tutorial, tutorial.moves.indices.contains(step) else { return nil }
    return tutorial.moves[step]
  }
  var board: Board { tutorial?.frames[step] ?? session.board }

  // A practice controller never loads, saves or switches the player's sessions.
  private init(practice: Tutorial) {
    tutorial = practice
    cue()
  }
  func teach(_ kind: Kind) {
    guard tutorialGame == nil, tutorial == nil, pending == nil, !choose else { return }
    library = false
    do { tutorialGame = Game(practice: try Tutorial.load(kind)) } catch { lessonError = true }
  }
  func seek(_ index: Int) {
    guard let tutorial, tutorial.frames.indices.contains(index) else { return }
    previous = index == step + 1 ? board : nil
    turn += 1
    step = index
    demonstrating = false
    if expected == nil { autoplay = false }
    cue()
  }
  private func cue() {
    clear()
    guard let m = expected else { return }
    if m == .draw {
      hintTarget = .stock
    } else {
      selected = Pick(place: m.from, n: m.count)
      hintTarget = m.to
    }
  }
  private func tryStep(_ move: Move) {
    guard let m = expected else { return }
    autoplay = false
    let reverse = kind == .pyramid && move == Move(m.to, 1, m.from)
    if move == m || reverse {
      seek(step + 1)
    } else {
      cue()
      message =
        board.allows(move)
        ? "That works too. Follow the gold outline for this lesson."
        : "Try the highlighted move. Show Me will demonstrate it."
    }
  }
  private func practiceClick(_ p: Pick) {
    guard let m = expected else { return }
    autoplay = false
    if p.place == .stock {
      tryStep(.draw)
      return
    }
    let source = Pick(place: m.from, n: m.count)
    if kind == .pyramid && m != .draw && m.from != m.to && (p.place == m.from || p.place == m.to) {
      if let last = lastClick, last.0 != p {
        tryStep(m)
      } else {
        selected = p
        hintTarget = p.place == m.from ? m.to : m.from
        lastClick = (p, ProcessInfo.processInfo.systemUptime)
        message = "Now click the other highlighted card to make 13."
      }
      return
    }
    if m != .draw && p == source {
      if kind == .triPeaks || kind == .golf || m.from == m.to
        || selected == source && lastClick?.0 == p
          && ProcessInfo.processInfo.systemUptime - (lastClick?.1 ?? 0)
            <= doubleTapInterval
      {
        tryStep(m)
      } else {
        cue()
        lastClick = (p, ProcessInfo.processInfo.systemUptime)
        message = "Now click the highlighted destination."
      }
    } else if m != .draw && p.place == m.to && kind != .triPeaks && kind != .golf {
      tryStep(m)
    } else {
      cue()
      message = "Look for the gold outline or choose Show Me."
    }
  }
  var kind: Kind { board.kind }
  var blocked: Bool {
    tutorialGame != nil || demonstrating || paused || board.won || session.isEmpty
      || (tutorial != nil && expected == nil)
  }
  private var storage = URL.applicationSupportDirectory
  private func file(_ kind: Kind) -> URL {
    storage.appending(
      path: "Solitaire.\(kind.rawValue)/" + (testing ? "playtest.json" : "session.json"))
  }
  init(storage: URL = .applicationSupportDirectory, initialKind: Kind? = nil) {
    self.storage = storage
    for k in Kind.allCases {
      let url = file(k)
      guard FileManager.default.fileExists(atPath: url.path) else { continue }
      do {
        let saved = try JSONDecoder().decode(Session.self, from: Data(contentsOf: url))
        guard saved.board.kind == k else { throw CocoaError(.fileReadCorruptFile) }
        inactive[k] = saved
      } catch { unreadable.insert(k) }
    }
    let initial =
      Kind(rawValue: UserDefaults.standard.string(forKey: preference) ?? "") ?? .freeCell
    activate(initialKind ?? initial)
  }
  private func activate(_ k: Kind) {
    clear()
    hintIndex = 0
    celebrating = false
    previous = nil
    paused = pausedGames.contains(k)
    session =
      inactive.removeValue(forKey: k)
      ?? (k == .freeCell || k == .klondike
        ? Session(kind: k) : Session(k == .golf ? 8 : (k == .fortyThieves ? 2 : 1), kind: k))
    error =
      unreadable.contains(k)
      ? "Saved game unreadable. Saving disabled to protect the original." : ""
  }
  func switchTo(_ k: Kind) {
    guard tutorial == nil, tutorialGame == nil, kind != k, pending == nil, !choose else { return }
    save()
    if !error.isEmpty && !unreadable.contains(kind) { return }
    inactive[kind] = session
    if paused { pausedGames.insert(kind) } else { pausedGames.remove(kind) }
    activate(k)
    UserDefaults.standard.set(k.rawValue, forKey: preference)
    save()
  }
  func status(for k: Kind) -> String {
    guard let s = (k == kind ? session : inactive[k]), !s.isEmpty else { return "No active deal" }
    if s.board.won { return "Won · #\(s.deal)" }
    return s.active ? "In progress · #\(s.deal)" : "Ready · #\(s.deal)"
  }
  func history(for k: Kind) -> [ResultRow] {
    k == kind ? session.history : inactive[k]?.history ?? []
  }
  private func write(_ value: Session) throws {
    let url = file(value.board.kind)
    try FileManager.default.createDirectory(
      at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
    try JSONEncoder().encode(value).write(to: url, options: .atomic)
  }

  func clearHistory(for target: Kind) throws {
    guard tutorial == nil, !unreadable.contains(target),
      var updated = target == kind ? session : inactive[target]
    else {
      throw CocoaError(.fileReadCorruptFile)
    }
    updated.clearHistory()
    // Publish only after the selected session has been saved successfully.
    try write(updated)
    if target == kind {
      session = updated
      error = ""
    } else {
      inactive[target] = updated
    }
  }

  func save() {
    guard tutorial == nil, !unreadable.contains(kind) else { return }
    do {
      try write(session)
      error = ""
    } catch { self.error = "Couldn’t save game. " + error.localizedDescription }
  }
  func clear() {
    selected = nil
    hintTarget = nil
    message = ""
    lastClick = nil
  }
  func request(_ number: Int = Int.random(in: 1...999999), suits: SpiderSuits? = nil) {
    if session.active { pending = .deal(number, suits) } else { start(number, suits: suits) }
  }
  func requestEnd() {
    guard !session.isEmpty else { return }
    if session.active { pending = .end } else { end() }
  }
  func end() {
    session.end()
    previous = nil
    paused = false
    celebrating = false
    clear()
    save()
  }
  func start(_ number: Int, suits: SpiderSuits? = nil) {
    session.start(number, suits: suits)
    paused = false
    celebrating = false
    changed()
  }
  func changed(from old: Board? = nil) {
    turn += 1
    previous = old
    clear()
    hintIndex = 0
    if board.won {
      celebrating = true
    } else if board.moves.isEmpty {
      message = "No moves left. Undo or start a new deal."
    }
    save()
  }
  func undo() {
    if session.canUndo && !paused {
      session.undo()
      changed()
    }
  }
  func redo() {
    if session.canRedo && !paused {
      let old = board
      session.redo()
      changed(from: old)
    }
  }
  func hint() {
    guard !blocked else { return }
    clear()
    let moves = board.moves
    guard !moves.isEmpty else {
      message = "No moves left. Try Undo."
      return
    }
    let m = moves[hintIndex % moves.count]
    hintIndex += 1
    session.hint()
    save()
    if case .peaks(let b) = board {
      if m == .draw {
        hintTarget = .stock
        message = b.stock.isEmpty ? "Recycle the waste." : "Draw from the stock."
      } else if let a = b.card(m.from), let other = b.card(m.to) {
        selected = Pick(place: m.from, n: 1)
        hintTarget = m.to
        if !b.pyramid {
          message = "Play \(a.name) on \(other.name)."
        } else if m.from == m.to {
          message = "Remove the \(a.name)."
        } else {
          message = "Pair \(a.name) with \(other.name)."
        }
      }
      return
    }
    if m == .draw, kind == .spider {
      message = "Click the stock to deal one card per column."
      hintTarget = .stock
      return
    }
    if m == .draw, case .klondike(let b) = board {
      message =
        b.stock.isEmpty
        ? "Click the stock to recycle the waste." : "Click the stock to draw a card."
      hintTarget = .stock
      return
    }
    if m == .draw {
      message = "Draw from the stock."
      hintTarget = .stock
      return
    }
    selected = Pick(place: m.from, n: m.count)
    hintTarget = m.to
    let card = board.stack(m.from).suffix(m.count).first!
    message =
      "Move \(card.name)\(m.count > 1 ? (kind == .yukon ? " and the cards below it" : " and its run") : "") to \(m.to.title)"
  }
  func move(_ p: Pick, _ to: Place) {
    guard !blocked else { return }
    if tutorial != nil {
      tryStep(Move(p.place, p.n, to))
      return
    }
    let old = board
    if session.play(Move(p.place, p.n, to)) {
      changed(from: old)
    } else {
      clear()
      message =
        p.n > board.capacity(to: to)
        ? "Only \(board.capacity(to:to)) cards can move there together."
        : "That move isn’t available."
    }
  }
  #if os(iOS)
    // A zero-distance drag can receive only the first touch of a double tap.
    // A completed move clears lastClick, so never play a third tap on the next card.
    func confirmDoubleTap(at place: Place) {
      guard let (pick, time) = lastClick, pick.place == place, kind != .pyramid,
        ProcessInfo.processInfo.systemUptime - time <= doubleTapInterval
      else { return }
      click(pick)
    }
  #endif

  func click(_ p: Pick) {
    guard !blocked else { return }
    if tutorial != nil {
      practiceClick(p)
      return
    }
    if kind == .golf && p.place != .stock {
      clear()
      guard case .column = p.place else { return }
      if board.allows(Move(p.place, p.n, .waste)) {
        move(p, .waste)
      } else {
        message = "Play an exposed card one rank higher or lower."
      }
      return
    }
    if p.place == .stock {
      let old = board
      if session.play(.draw) {
        changed(from: old)
      } else {
        clear()
        if case .spider(let b) = board {
          message =
            b.stock.isEmpty ? "No more rows to deal." : "Fill every empty column before dealing."
        } else {
          message =
            kind == .golf || kind == .fortyThieves ? "No more draws." : "No stock or waste left."
        }
      }
      return
    }
    if case .peaks(let b) = board {
      let lastHint = hintTarget != nil
      let prior = selected
      clear()
      guard b.run(p.place) > 0, let card = b.card(p.place) else {
        if p.place != .waste { message = "Uncover this card first." }
        return
      }
      if !b.pyramid {
        if b.allows(Move(p.place, 1, .waste)) {
          move(p, .waste)
        } else {
          message = "Play one rank higher or lower."
        }
      } else if card.rank == 13 {
        move(p, p.place)
      } else if let prior, b.allows(Move(prior.place, 1, p.place)) {
        move(prior, p.place)
      } else if prior != p || lastHint {
        selected = p
        message = "Find a " + Card(12 - card.rank).label + " to make 13."
      }
      return
    }
    let now = ProcessInfo.processInfo.systemUptime
    if let lastClick, lastClick.0 == p, now - lastClick.1 <= doubleTapInterval {
      clear()
      let options = board.options(p.place, p.n)
      let best =
        options.first {
          if case .home = $0.to { return true }
          return false
        }
        ?? options.first {
          if case .column = $0.to { return !board.stack($0.to).isEmpty }
          return false
        }
        ?? options.first {
          if case .cell = $0.to, case .column = p.place { return true }
          return false
        }
        ?? options.first {
          if case .column = $0.to { return true }
          return false
        }
      if let best { move(p, best.to) } else { message = "No destination for that card." }
      return
    }
    if let s = selected, s.place != p.place, board.allows(Move(s.place, s.n, p.place)) {
      move(s, p.place)
      return
    }
    let old = selected
    clear()
    guard p.n > 0, p.n <= board.run(p.place) else {
      if case .column = p.place, p.n > 0 {
        if kind == .fortyThieves {
          message = "Move only the bottom card of a column."
          return
        }
        if kind == .yukon {
          message = "Choose a face-up card."
          return
        }
        message =
          kind == .spider
          ? "Choose a face-up run in one suit, descending by one."
          : "Choose a descending run in alternating colors."
      }
      return
    }
    if old != p { selected = p }
    lastClick = (p, now)
  }
}
