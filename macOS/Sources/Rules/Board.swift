import Foundation

public enum Kind: String, CaseIterable {
  case freeCell = "FreeCell"
  case klondike = "Klondike"
  case spider = "Spider"
  case pyramid = "Pyramid"
  case triPeaks = "TriPeaks"
  case yukon = "Yukon"
  case fortyThieves = "Forty Thieves"
  case golf = "Golf"
  public var isPeaks: Bool { self == .pyramid || self == .triPeaks }
  public var goal: Int {
    switch self {
    case .pyramid, .triPeaks: return 28
    case .spider: return 8
    case .golf: return 35
    case .fortyThieves: return 104
    default: return 52
    }
  }
  public var hasFoundations: Bool { self != .spider && !isPeaks && self != .golf }
}

public enum Board: Codable, Equatable {
  case freeCell(FreeCell)
  case klondike(Klondike)
  case spider(Spider)
  case peaks(Peaks)
  case columns(ColumnGame)
  init(_ kind: Kind, _ deal: Int, suits: SpiderSuits = .one) {
    switch kind {
    case .yukon: self = .columns(ColumnGame(deal: deal, variant: .yukon))
    case .fortyThieves: self = .columns(ColumnGame(deal: deal, variant: .fortyThieves))
    case .golf: self = .columns(ColumnGame(deal: deal, variant: .golf))
    case .pyramid, .triPeaks: self = .peaks(Peaks(deal: deal, pyramid: kind == .pyramid))
    case .freeCell: self = .freeCell(FreeCell(deal: deal))
    case .klondike: self = .klondike(Klondike(deal: deal))
    case .spider: self = .spider(Spider(deal: deal, suits: suits))
    }
  }
  public var stock: [Card] {
    switch self {
    case .columns(let b): return b.stock
    case .klondike(let b): return b.stock
    case .spider(let b): return b.stock
    case .peaks(let b): return b.stock
    case .freeCell: return []
    }
  }
  public var suits: SpiderSuits? {
    if case .spider(let b) = self { return b.suits }
    return nil
  }
  // Keep the original untagged FreeCell save format, including undo snapshots.
  public init(from decoder: Decoder) throws {
    let c = try decoder.singleValueContainer()
    if let b = try? c.decode(ColumnGame.self) {
      self = .columns(b)
    } else if let b = try? c.decode(Peaks.self) {
      self = .peaks(b)
    } else if let b = try? c.decode(Spider.self) {
      self = .spider(b)
    } else if let b = try? c.decode(FreeCell.self) {
      self = .freeCell(b)
    } else {
      self = .klondike(try c.decode(Klondike.self))
    }
  }
  public func encode(to encoder: Encoder) throws {
    switch self {
    case .columns(let b): try b.encode(to: encoder)
    case .peaks(let b): try b.encode(to: encoder)
    case .freeCell(let b): try b.encode(to: encoder)
    case .spider(let b): try b.encode(to: encoder)
    case .klondike(let b): try b.encode(to: encoder)
    }
  }
  public var kind: Kind {
    if case .columns(let b) = self { return b.variant.kind }
    if case .peaks(let b) = self { return b.pyramid ? .pyramid : .triPeaks }
    if case .freeCell = self { return .freeCell }
    if case .spider = self { return .spider }
    return .klondike
  }
  private var rules: any SolitaireRules {
    switch self {
    case .columns(let b): return b
    case .peaks(let b): return b
    case .freeCell(let b): return b
    case .spider(let b): return b
    case .klondike(let b): return b
    }
  }
  public func hiddenCount(_ p: Place) -> Int {
    guard case .column(let i) = p else { return 0 }
    switch self {
    case .columns(let b): return b.hidden[i]
    case .freeCell, .peaks: return 0
    case .klondike(let b): return b.hidden[i]
    case .spider(let b): return b.hidden[i]
    }
  }
  public var score: Int { rules.score }
  public var won: Bool { rules.won }
  public var moves: [Move] { rules.moves }
  public func stack(_ p: Place) -> [Card] { rules.stack(p) }
  public func allows(_ m: Move) -> Bool { rules.allows(m) }
  public func run(_ p: Place) -> Int { rules.run(p) }
  public func capacity(to p: Place) -> Int {
    if case .freeCell(let b) = self { return b.capacity(to: p) }
    return kind == .yukon ? 52 : 13
  }
  public func options(_ p: Place, _ n: Int) -> [Move] {
    if case .peaks(let b) = self {
      return (b.tableau.indices.map(Place.column) + [.waste]).map { Move(p, n, $0) }.filter(
        b.allows)
    }
    if case .spider(let b) = self { return b.moves.filter { $0.from == p && $0.count == n } }
    if case .columns(let b) = self { return b.variant.places.map { Move(p, n, $0) }.filter(allows) }
    let places = kind == .freeCell ? FreeCell.targets : Klondike.targets
    return places.map { Move(p, n, $0) }.filter(allows)
  }
  mutating func play(_ m: Move) -> Bool {
    switch self {
    case .columns(var b):
      guard b.play(m) else { return false }
      self = .columns(b)
    case .peaks(var b):
      guard b.play(m) else { return false }
      self = .peaks(b)
    case .spider(var b):
      guard b.play(m) else { return false }
      self = .spider(b)
    case .freeCell(var b):
      guard b.play(m) else { return false }
      self = .freeCell(b)
    case .klondike(var b):
      guard b.play(m) else { return false }
      self = .klondike(b)
    }
    return true
  }
  mutating func collectSafe() {
    switch self {
    case .columns(var b):
      b.collectSafe()
      self = .columns(b)
    case .spider, .peaks: break  // Completed runs are mandatory and handled in play.
    case .freeCell(var b):
      b.collectSafe()
      self = .freeCell(b)
    case .klondike(var b):
      b.collectSafe()
      self = .klondike(b)
    }
  }
  public var finish: Self? {
    if case .columns(let b) = self { return b.finish.map(Board.columns) }
    if kind == .spider || kind.isPeaks { return nil }
    if case .klondike(let b) = self, !b.stock.isEmpty || b.hidden.contains(where: { $0 > 0 }) {
      return nil
    }
    var result = self
    result.collectSafe()
    return result.won && !won ? result : nil
  }
}
