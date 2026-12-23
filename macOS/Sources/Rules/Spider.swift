import Foundation

public enum SpiderSuits: Int, Codable, CaseIterable {
  case one = 1
  case two = 2
  case four = 4
  public var label: String { self == .one ? "1 suit" : "\(rawValue) suits" }
}

public struct Spider: SolitaireRules, Codable, Equatable {
  public static let lanes = (0..<10).map(Place.column)
  public let suits: SpiderSuits
  public var columns = [[Card]](repeating: [], count: 10)
  public var hidden = [5, 5, 5, 5, 4, 4, 4, 4, 4, 4]
  public var stock: [Card]
  public var completed = [Card]()
  public var score: Int { completed.count }
  public var won: Bool { score == 8 }
  public init(deal: Int) { self.init(deal: deal, suits: .one) }
  public init(deal: Int, suits: SpiderSuits) {
    self.suits = suits
    // Higher multiples of 52 distinguish identical faces in different packs.
    let deck = (0..<104).map { i -> Card in
      let pack = i / 13
      return Card((pack / suits.rawValue) * 52 + (pack % suits.rawValue) * 13 + i % 13)
    }
    stock = FreeCell.deck(deal, cards: deck)
    for i in 0..<54 { columns[i % 10].append(stock.removeLast()) }
  }
  public func stack(_ p: Place) -> [Card] {
    switch p {
    case .column(let i): return columns[i]
    case .home(let i) where completed.indices.contains(i): return [completed[i]]
    default: return []
    }
  }
  public func run(_ p: Place) -> Int {
    guard case .column(let i) = p, var top = columns[i].last else { return 0 }
    var n = 1
    for c in columns[i].dropFirst(hidden[i]).dropLast().reversed() {
      guard c.suit == top.suit, c.rank == top.rank + 1 else { break }
      n += 1
      top = c
    }
    return n
  }
  public func allows(_ m: Move) -> Bool {
    if m == .draw { return stock.count >= 10 && !columns.contains(where: \.isEmpty) }
    guard case .column(let i) = m.from, case .column(let j) = m.to, i != j,
      m.count > 0, m.count <= run(m.from)
    else { return false }
    guard let target = columns[j].last else { return true }
    return columns[i][columns[i].count - m.count].rank + 1 == target.rank
  }
  @discardableResult public mutating func play(_ m: Move) -> Bool {
    guard allows(m) else { return false }
    if m == .draw {
      for i in columns.indices { columns[i].append(stock.removeLast()) }
    } else if case .column(let i) = m.from, case .column(let j) = m.to {
      let cards = columns[i].suffix(m.count)
      columns[i].removeLast(m.count)
      columns[j].append(contentsOf: cards)
    }
    collectSafe()
    return true
  }
  public mutating func collectSafe() {
    for i in columns.indices {
      while true {
        if hidden[i] > 0 && columns[i].count == hidden[i] { hidden[i] -= 1 }
        guard run(.column(i)) == 13 else { break }
        completed.append(columns[i][columns[i].count - 13])
        columns[i].removeLast(13)
      }
    }
  }
  public var moves: [Move] {
    var result = [(move: Move, priority: Int)]()
    for i in columns.indices {
      let from = Place.column(i)
      for n in 0..<run(from) {
        let count = n + 1
        let start = columns[i].count - count
        let first = columns[i][start]
        for j in columns.indices where i != j {
          let m = Move(from, count, .column(j))
          guard allows(m) else { continue }
          if columns[j].isEmpty && start == 0 { continue }
          let suited = columns[j].last?.suit == first.suit
          let completes = suited && run(m.to) + count == 13
          let reveals = start == hidden[i] && start > 0
          let splits = count < run(from)
          let priority =
            (completes ? 100 : 0) + (reveals ? 40 : 0) + (suited ? 20 : 0)
            + (start == 0 ? 10 : 0) - (splits ? 25 : 0)
          result.append((m, priority))
        }
      }
    }
    if allows(.draw) { result.append((.draw, -1)) }
    return result.sorted { $0.priority > $1.priority }.map(\.move)
  }
}
