import Foundation

extension Place {
  public var isFoundation: Bool {
    if case .home = self { return true }
    return false
  }
}
extension Move {
  public static let draw = Move(.stock, 1, .waste)
}

public struct Klondike: SolitaireRules, Equatable, Codable {
  public var columns = [[Card]](repeating: [], count: 7)
  public var hidden = Array(0..<7)
  public var stock = [Card]()
  public var waste = [Card]()
  public var homes = [Int](repeating: 0, count: 4)
  public var score: Int { homes.reduce(0, +) }
  public var won: Bool { score == 52 }
  public static let targets =
    [Place.stock, .waste] + (0..<4).map(Place.home) + (0..<7).map(Place.column)
  public init(deal: Int) {
    stock = FreeCell.deck(deal)
    for row in 0..<7 {
      for col in row..<7 { columns[col].append(stock.removeLast()) }
    }
  }
  public func stack(_ p: Place) -> [Card] {
    switch p {
    case .column(let i): return columns[i]
    case .home(let i): return homes[i] > 0 ? [Card(13 * i + homes[i] - 1)] : []
    case .waste: return Array(waste.suffix(1))
    case .stock, .cell: return []
    }
  }
  public func run(_ p: Place) -> Int {
    if case .column(let i) = p { return columns[i].count - hidden[i] }
    return stack(p).count
  }
  public func allows(_ m: Move) -> Bool {
    if m == .draw { return !stock.isEmpty || !waste.isEmpty }
    guard m.from != m.to, m.count > 0, m.count <= run(m.from),
      let card = stack(m.from).suffix(m.count).first
    else { return false }
    switch m.to {
    case .column(let i): return columns[i].last.map { card.fits($0) } ?? (card.rank == 13)
    case .home(let i): return m.count == 1 && card.suit == i && homes[i] + 1 == card.rank
    default: return false
    }
  }
  @discardableResult public mutating func play(_ m: Move) -> Bool {
    guard allows(m) else { return false }
    if m == .draw {
      if let next = stock.popLast() {
        waste.append(next)
      } else {
        stock = waste.reversed()
        waste.removeAll()
      }
      return true
    }
    let cards = stack(m.from).suffix(m.count)
    switch m.from {
    case .column(let i):
      columns[i].removeLast(m.count)
      if hidden[i] == columns[i].count && hidden[i] > 0 { hidden[i] -= 1 }
    case .home(let i): homes[i] -= 1
    case .waste: waste.removeLast()
    default: return false
    }
    switch m.to {
    case .column(let i): columns[i].append(contentsOf: cards)
    case .home(let i): homes[i] += 1
    default: return false
    }
    return true
  }
  public var moves: [Move] {
    var result = [Move]()
    for p in Self.targets where run(p) > 0 {
      for n in 1...run(p) {
        for to in Self.targets {
          let m = Move(p, n, to)
          guard allows(m) else { continue }
          if case .column = p, case .column = to, stack(to).isEmpty, n == stack(p).count {
            continue
          }
          result.append(m)
        }
      }
    }
    if allows(.draw) { result.append(.draw) }
    return result.sorted { priority($0) > priority($1) }
  }
  private func priority(_ m: Move) -> Int {
    if m.from.isFoundation { return 0 }
    if case .column(let i) = m.from, hidden[i] > 0 && m.count == run(m.from) { return 5 }
    if m.to.isFoundation { return 4 }
    if m.from == .waste { return 3 }
    return m == .draw ? 1 : 2
  }
  public mutating func collectSafe() {
    while let move = Self.targets.compactMap({ p -> Move? in
      guard !p.isFoundation, let c = stack(p).last, homes[c.suit] + 1 == c.rank,
        c.rank <= 2
          || homes.indices.allSatisfy({ Card($0 * 13).red == c.red || homes[$0] >= c.rank - 1 })
      else { return nil }
      return Move(p, 1, .home(c.suit))
    }).first { play(move) }
  }
}
