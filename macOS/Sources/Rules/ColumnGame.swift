import Foundation

/// The tableau and foundations store physical cards so both copies in
/// Forty Thieves retain their identity across moves and undo snapshots.
public struct ColumnGame: Codable, Equatable, SolitaireRules {
  public enum Variant: String, Codable, CaseIterable {
    case yukon, fortyThieves, golf
    public var kind: Kind {
      switch self {
      case .yukon: return .yukon
      case .fortyThieves: return .fortyThieves
      case .golf: return .golf
      }
    }
    public var width: Int { self == .fortyThieves ? 10 : 7 }
    public var foundationCount: Int { self == .golf ? 0 : (self == .fortyThieves ? 8 : 4) }
    public var places: [Place] {
      let draw: [Place] = self == .yukon ? [] : [.stock, .waste]
      return draw + (0..<foundationCount).map(Place.home) + (0..<width).map(Place.column)
    }
  }
  public let variant: Variant
  public var columns: [[Card]]
  public var hidden: [Int]
  public var stock: [Card]
  public var waste: [Card] = []
  public var foundations: [[Card]]
  public var score: Int {
    if variant == .golf { return 35 - columns.reduce(0) { $0 + $1.count } }
    return foundations.reduce(0) { $0 + $1.count }
  }
  public var won: Bool { score == variant.kind.goal }
  public init(deal: Int) { self.init(deal: deal, variant: .yukon) }
  public init(deal: Int, variant: Variant) {
    self.variant = variant
    columns = Array(repeating: [], count: variant.width)
    hidden = Array(repeating: 0, count: variant.width)
    foundations = Array(repeating: [], count: variant.foundationCount)
    let size = variant == .fortyThieves ? 104 : 52
    stock = FreeCell.deck(deal, cards: (0..<size).map(Card.init))
    if variant == .yukon {
      hidden = Array(0..<7)
      for r in 0..<7 {
        for c in r..<7 { columns[c].append(stock.removeLast()) }
      }
      for _ in 0..<4 {
        for c in 1..<7 { columns[c].append(stock.removeLast()) }
      }
    } else {
      for i in 0..<(variant == .golf ? 35 : 40) {
        columns[i % variant.width].append(stock.removeLast())
      }
      if variant == .golf { waste.append(stock.removeLast()) }
    }
  }
  public func stack(_ p: Place) -> [Card] {
    switch p {
    case .column(let i): return columns[i]
    case .home(let i): return Array(foundations[i].suffix(1))
    case .waste: return Array(waste.suffix(1))
    default: return []
    }
  }
  public func run(_ p: Place) -> Int {
    switch p {
    case .column(let i) where columns.indices.contains(i):
      return variant == .yukon ? columns[i].count - hidden[i] : min(1, columns[i].count)
    case .waste where variant == .fortyThieves && !waste.isEmpty: return 1
    default: return 0
    }
  }
  public func allows(_ m: Move) -> Bool {
    if m == .draw { return !won && !stock.isEmpty }
    guard m.from != m.to, m.count > 0, m.count <= run(m.from),
      let card = stack(m.from).suffix(m.count).first
    else { return false }
    if variant == .golf {
      guard m.to == .waste, let top = waste.last else { return false }
      return abs(card.rank - top.rank) == 1
    }
    switch m.to {
    case .home(let i) where foundations.indices.contains(i):
      return m.count == 1 && card.suit == i % 4 && card.rank == foundations[i].count + 1
    case .column(let i) where columns.indices.contains(i):
      guard let top = columns[i].last else { return variant == .fortyThieves || card.rank == 13 }
      if variant == .yukon { return card.fits(top) }
      return top.suit == card.suit && top.rank == card.rank + 1
    default: return false
    }
  }
  @discardableResult public mutating func play(_ m: Move) -> Bool {
    guard allows(m) else { return false }
    if m == .draw {
      waste.append(stock.removeLast())
      return true
    }
    let cards = stack(m.from).suffix(m.count)
    if case .column(let i) = m.from {
      columns[i].removeLast(m.count)
      if hidden[i] > 0 && hidden[i] == columns[i].count { hidden[i] -= 1 }
    } else {
      waste.removeLast()
    }
    switch m.to {
    case .column(let i): columns[i].append(contentsOf: cards)
    case .home(let i): foundations[i].append(contentsOf: cards)
    case .waste: waste.append(contentsOf: cards)
    default: return false
    }
    return true
  }
  public var moves: [Move] {
    var result = [Move]()
    let places = variant.places
    for p in places {
      for n in 0..<run(p) {
        for to in places {
          let move = Move(p, n + 1, to)
          guard allows(move) else { continue }
          if case .column = p, case .column(let i) = to, columns[i].isEmpty, n + 1 == stack(p).count
          {
            continue
          }
          result.append(move)
        }
      }
    }
    if allows(.draw) { result.append(.draw) }
    return result.sorted { priority($0) > priority($1) }
  }
  private func priority(_ m: Move) -> Int {
    if m.to.isFoundation { return 6 }
    if case .column(let i) = m.from, m.count == run(m.from) && hidden[i] > 0 { return 5 }
    if m.from == .waste { return 4 }
    if m == .draw { return 0 }
    return stack(m.to).isEmpty ? 1 : 2
  }
  public mutating func collectSafe() {
    guard variant != .golf else { return }
    let sources = columns.indices.map(Place.column) + [.waste]
    while let move = sources.compactMap({ p -> Move? in
      guard let card = stack(p).last else { return nil }
      // In Forty Thieves a second copy of the next lower rank may still need this card.
      let safe = foundations.indices.allSatisfy { i in
        let needed = variant == .yukon ? Card(i * 13).red != card.red : i % 4 == card.suit
        return !needed || foundations[i].count >= card.rank - 1
      }
      guard safe || (variant == .yukon && card.rank <= 2) else { return nil }
      return foundations.indices.map { Move(p, 1, .home($0)) }.first(where: allows)
    }).first { play(move) }
  }
  public var finish: Self? {
    guard !won, variant != .golf, stock.isEmpty, !hidden.contains(where: { $0 > 0 }) else {
      return nil
    }
    var copy = self
    while let move = copy.moves.first(where: { $0.to.isFoundation }) { copy.play(move) }
    return copy.won ? copy : nil
  }
}
