import Foundation

/// Rows and covering relationships for the two 28-card layouts.
/// Horizontal coordinates are in half-card intervals.
public struct PeakSlot {
  public let x, row: Int
  public let covers: [Int]
  static func layout(_ rows: [[Int]]) -> [PeakSlot] {
    var slots = [PeakSlot]()
    for (row, xs) in rows.enumerated() {
      let next = slots.count + xs.count
      for x in xs {
        let children =
          row + 1 == rows.count
          ? []
          : rows[row + 1].indices.compactMap {
            abs(rows[row + 1][$0] - x) == 1 ? next + $0 : nil
          }
        slots.append(PeakSlot(x: x, row: row, covers: children))
      }
    }
    return slots
  }
  static let pyramid = layout((0...6).map { r in (0...r).map { 6 - r + 2 * $0 } })
  static let triPeaks = layout([
    [3, 9, 15], [2, 4, 8, 10, 14, 16], (0..<9).map { 2 * $0 + 1 }, (0..<10).map { 2 * $0 },
  ])
}

public struct Peaks: Codable, Equatable, SolitaireRules {
  public let pyramid: Bool
  public var tableau: [Card?]
  public var stock: [Card]
  public var waste: [Card] = []
  public var pass = 1
  public var slots: [PeakSlot] { pyramid ? PeakSlot.pyramid : PeakSlot.triPeaks }
  public var score: Int { tableau.filter { $0 == nil }.count }
  public var won: Bool { score == 28 }

  public init(deal: Int) { self.init(deal: deal, pyramid: true) }
  public init(deal: Int, pyramid: Bool) {
    self.pyramid = pyramid
    let deck = FreeCell.deck(deal)
    tableau = deck.prefix(28).map { $0 }
    stock = deck.dropFirst(28).reversed()
    if !pyramid { waste.append(stock.removeLast()) }
  }
  public func exposed(_ i: Int) -> Bool {
    tableau.indices.contains(i) && tableau[i] != nil
      && slots[i].covers.allSatisfy { tableau[$0] == nil }
  }
  public func card(_ p: Place) -> Card? {
    if case .column(let i) = p, tableau.indices.contains(i) { return tableau[i] }
    return p == .waste ? waste.last : nil
  }
  public func stack(_ p: Place) -> [Card] { card(p).map { [$0] } ?? [] }
  public func run(_ p: Place) -> Int {
    if case .column(let i) = p { return exposed(i) ? 1 : 0 }
    return p == .waste && pyramid && !waste.isEmpty ? 1 : 0
  }
  public func allows(_ m: Move) -> Bool {
    guard !won else { return false }
    if m == .draw { return !stock.isEmpty || (pyramid && pass < 3 && !waste.isEmpty) }
    guard m.count == 1, run(m.from) == 1, let a = card(m.from) else { return false }
    if pyramid {
      if m.to == m.from { return a.rank == 13 }
      guard run(m.to) == 1, let b = card(m.to) else { return false }
      return a.rank + b.rank == 13
    }
    guard m.to == .waste, let b = waste.last else { return false }
    let difference = abs(a.rank - b.rank)
    return difference == 1 || difference == 12
  }
  public var moves: [Move] {
    let sources = tableau.indices.filter(exposed).map(Place.column)
    var result = [Move]()
    if pyramid {
      let all = sources + [.waste]
      for (i, p) in all.enumerated() {
        for q in all[i...] {
          let m = Move(p, 1, q)
          if allows(m) { result.append(m) }
        }
      }
    } else {
      result = sources.map { Move($0, 1, .waste) }.filter(allows)
    }
    if allows(.draw) { result.append(.draw) }
    return result
  }
  private mutating func remove(_ p: Place) {
    if case .column(let i) = p { tableau[i] = nil } else if p == .waste { waste.removeLast() }
  }
  @discardableResult public mutating func play(_ m: Move) -> Bool {
    guard allows(m) else { return false }
    if m == .draw {
      if let c = stock.popLast() {
        waste.append(c)
      } else {
        stock = waste.reversed()
        waste.removeAll()
        pass += 1
      }
    } else {
      if !pyramid, let c = card(m.from) { waste.append(c) }
      remove(m.from)
      if pyramid && m.from != m.to { remove(m.to) }
    }
    return true
  }
  public mutating func collectSafe() {}
}
