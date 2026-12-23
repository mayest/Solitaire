import Foundation

public struct ResultRow: Codable, Identifiable {
  public let id: UUID
  public let date: Date
  public let deal, seconds, moves, hints, undos: Int
  public let won: Bool
  public let suits: SpiderSuits?
}

public struct Session: Codable {
  public private(set) var deal: Int
  public private(set) var board: Board
  public private(set) var history = [ResultRow]()
  public private(set) var moves = 0, hints = 0, undos = 0
  public var seconds = 0
  public var automatic = true
  private var past = [Board](), future = [Board]()
  // Older saves have no cleared flag and represent a deal on the table.
  private var cleared: Bool?
  public var isEmpty: Bool { cleared == true }
  public var active: Bool { !isEmpty && moves > 0 && !board.won }
  public var canUndo: Bool { !past.isEmpty && !board.won }
  public var canRedo: Bool { !future.isEmpty && !board.won }
  public init(_ number: Int = Int.random(in: 1...999999), kind: Kind = .freeCell) {
    deal = number
    board = Board(kind, number)
    automatic = kind == .freeCell
  }
  public mutating func clearHistory() {
    history.removeAll()
  }
  mutating func record() {
    history.append(
      ResultRow(
        id: UUID(), date: Date(), deal: deal, seconds: seconds,
        moves: moves, hints: hints, undos: undos, won: board.won, suits: board.suits))
    past.removeAll()
    future.removeAll()
  }
  public mutating func end() {
    guard !isEmpty else { return }
    if active { record() }
    cleared = true
    past.removeAll()
    future.removeAll()
  }
  public mutating func start(_ number: Int, suits: SpiderSuits? = nil) {
    end()
    cleared = nil
    deal = number
    board = Board(board.kind, number, suits: suits ?? board.suits ?? .one)
    moves = 0
    hints = 0
    undos = 0
    seconds = 0
    past.removeAll()
    future.removeAll()
  }
  public mutating func hint() { if !isEmpty && !board.won { hints += 1 } }
  public mutating func undo() {
    guard canUndo, let b = past.popLast() else { return }
    future.append(board)
    board = b
    undos += 1
  }
  public mutating func redo() {
    guard canRedo, let b = future.popLast() else { return }
    past.append(board)
    board = b
  }
  @discardableResult public mutating func play(_ move: Move) -> Bool {
    let old = board
    guard !isEmpty, board.play(move) else { return false }
    past.append(old)
    future.removeAll()
    moves += 1
    if automatic, !move.from.isFoundation { board.collectSafe() }
    if board.won { record() }
    return true
  }
  public mutating func finish() {
    guard !isEmpty, let final = board.finish else { return }
    board = final
    moves += 1
    record()
  }
}
