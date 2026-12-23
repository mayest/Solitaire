import Foundation

public struct Card: Codable, Hashable, Identifiable {
  public let id: Int
  public init(_ id: Int) { self.id = id }
  public var rank: Int { id % 13 + 1 }
  public var suit: Int { (id / 13) % 4 }
  public var red: Bool { suit == 1 || suit == 2 }
  public var symbol: String { ["♠", "♥", "♦", "♣"][suit] }
  public var label: String {
    ["A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K"][rank - 1]
  }
  public var name: String { label + symbol }
  func fits(_ lower: Card) -> Bool { red != lower.red && rank + 1 == lower.rank }
}

public enum Place: Codable, Hashable {
  case stock, waste
  case column(Int)
  case cell(Int)
  case home(Int)
  public var title: String {
    switch self {
    case .stock: return "stock"
    case .waste: return "waste"
    case .column(let i): return "column \(i+1)"
    case .cell(let i): return "cell \(i+1)"
    case .home(let i): return ["♠", "♥", "♦", "♣"][i % 4] + " foundation"
    }
  }
}
public struct Move: Hashable {
  public let from: Place
  public let count: Int
  public let to: Place
  public init(_ from: Place, _ count: Int, _ to: Place) {
    self.from = from
    self.count = count
    self.to = to
  }
}

public protocol SolitaireRules {
  var score: Int { get }
  func stack(_ p: Place) -> [Card]
  func run(_ p: Place) -> Int
  func allows(_ m: Move) -> Bool
  mutating func collectSafe()
  init(deal: Int)
  var won: Bool { get }
  var moves: [Move] { get }
  mutating func play(_ action: Move) -> Bool
}

public struct FreeCell: Codable, Equatable, SolitaireRules {
  public var columns = [[Card]](repeating: [], count: 8)
  public var cells = [Card?](repeating: nil, count: 4)
  public var homes = [Int](repeating: 0, count: 4)
  public var score: Int { homes.reduce(0, +) }
  public var won: Bool { score == 52 }

  public init(deal: Int) {
    for (i, card) in Self.deck(deal).enumerated() { columns[i % 8].append(card) }
  }
  static func deck(_ deal: Int, cards: [Card] = (0..<52).map(Card.init)) -> [Card] {
    var state = UInt64(deal)
    var deck = cards
    return cards.indices.map { _ in
      state = state &* 6_364_136_223_846_793_005 &+ 1_442_695_040_888_963_407
      let index = Int((state >> 32) % UInt64(deck.count))
      return deck.remove(at: index)
    }
  }

  public func stack(_ p: Place) -> [Card] {
    switch p {
    case .stock, .waste: return []
    case .column(let i): return columns[i]
    case .cell(let i): return [cells[i]].compactMap { $0 }
    case .home(let i): return homes[i] == 0 ? [] : [Card(i * 13 + homes[i] - 1)]
    }
  }
  public func run(_ p: Place) -> Int {
    if case .home = p { return 0 }
    let cards = stack(p)
    guard var last = cards.last else { return 0 }
    var n = 1
    for card in cards.dropLast().reversed() {
      guard last.fits(card) else { break }
      last = card
      n += 1
    }
    return n
  }
  public func capacity(to p: Place) -> Int {
    let spaces = columns.indices.filter { columns[$0].isEmpty && p != .column($0) }.count
    return (1 + cells.filter { $0 == nil }.count) << spaces
  }
  public func allows(_ m: Move) -> Bool {
    guard m.from != m.to, m.count > 0, m.count <= run(m.from),
      let card = stack(m.from).suffix(m.count).first
    else { return false }
    switch m.to {
    case .stock, .waste: return false
    case .cell(let i): return m.count == 1 && cells[i] == nil
    case .home(let i): return m.count == 1 && card.suit == i && card.rank == homes[i] + 1
    case .column(let i):
      return (columns[i].last.map { card.fits($0) } ?? true) && m.count <= capacity(to: m.to)
    }
  }
  @discardableResult public mutating func play(_ m: Move) -> Bool {
    guard allows(m) else { return false }
    let cards = stack(m.from).suffix(m.count)
    switch m.from {
    case .stock, .waste: return false
    case .cell(let i): cells[i] = nil
    case .column(let i): columns[i].removeLast(m.count)
    case .home: return false
    }
    switch m.to {
    case .stock, .waste: return false
    case .cell(let i): cells[i] = cards.first
    case .column(let i): columns[i].append(contentsOf: cards)
    case .home(let i): homes[i] += 1
    }
    return true
  }
  public static let sources = (0..<8).map(Place.column) + (0..<4).map(Place.cell)
  public static let targets = sources + (0..<4).map(Place.home)
  public func options(_ p: Place, _ n: Int) -> [Move] {
    Self.targets.map { Move(p, n, $0) }.filter(allows)
  }
  public var moves: [Move] {
    var result = [Move]()
    for p in Self.sources {
      for n in 0..<run(p) {
        result += options(p, n + 1).filter { m in
          switch m.to {
          case .stock, .waste: return false
          case .home: return true
          case .cell: if case .cell = p { return false }
          case .column(let i):
            if columns[i].isEmpty, case .column = p, m.count == stack(p).count { return false }
          }
          return true
        }
      }
    }
    return result.sorted { priority($0) > priority($1) }
  }
  private func priority(_ m: Move) -> Int {
    switch m.to {
    case .stock, .waste: return 0
    case .home: return 100
    case .column(let i): return (columns[i].isEmpty ? 20 : 40) + m.count
    case .cell: return 0
    }
  }
  public mutating func collectSafe() {
    while let move = Self.sources.compactMap({ p -> Move? in
      guard let c = stack(p).last, c.rank == homes[c.suit] + 1,
        c.rank <= 2
          || homes.indices.allSatisfy({ Card($0 * 13).red == c.red || homes[$0] >= c.rank - 1 })
      else { return nil }
      return Move(p, 1, .home(c.suit))
    }).first {
      play(move)
    }
  }
  public var finish: Self? {
    var board = self
    board.collectSafe()
    return board.won && !won ? board : nil
  }
}
