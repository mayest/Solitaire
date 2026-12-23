import Foundation
import Rules

struct FreeCellDeal: Decodable {
  let deal: Int
  let columns: [[Int]]
}

// Resolve the shared example from this source file so Checks can run from any directory.
let sharedDeal = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
  .appending(path: "../../../Shared/freecell-1.json").standardizedFileURL
let example = try JSONDecoder().decode(FreeCellDeal.self, from: Data(contentsOf: sharedDeal))
let dealt = FreeCell(deal: example.deal).columns.map { $0.map(\.id) }
precondition(example.deal == 1 && dealt == example.columns, "Shared FreeCell deal #1 changed")
print("Verified the shared FreeCell deal #1.")

for i in 1...1000 {
  let b = FreeCell(deal: i)
  precondition(b == FreeCell(deal: i))
  precondition(b.columns.map(\.count) == [7, 7, 7, 7, 6, 6, 6, 6])
  precondition(Set(b.columns.flatMap { $0 }).count == 52)
}
var b = FreeCell(deal: 1)
b.columns = [
  [Card(6), Card(18), Card(4)], [Card(20)], [], [Card(0)], [Card(1)], [Card(2)], [Card(3)],
  [Card(5)],
]
b.cells = [Card(9), Card(10), Card(11), nil]
precondition(b.run(.column(0)) == 3)
precondition(!b.allows(Move(.column(0), 3, .column(2))))
precondition(!b.allows(Move(.column(0), 1, .column(1))))
precondition(!b.allows(Move(.column(0), 1, .home(0))))
precondition(b.play(Move(.column(0), 3, .column(1))))
precondition(b.play(Move(.column(3), 1, .home(0))))
precondition(!b.play(Move(.home(0), 1, .cell(3))))
b = FreeCell(deal: 1)
b.columns =
  (0..<4).map { suit in (0..<13).reversed().map { Card(suit * 13 + $0) } } + [[], [], [], []]
precondition(b.finish?.won == true)
var session = Session(123)
session.start(2)
precondition(session.history.isEmpty)
let initial = session.board
precondition(session.play(initial.moves.first!))
let after = session.board
session.undo()
precondition(session.board == initial)
session = try JSONDecoder().decode(Session.self, from: JSONEncoder().encode(session))
session.redo()
precondition(session.board == after)
session.seconds = 73
session.start(3)
precondition(
  session.history.count == 1 && !session.history[0].won && session.history[0].seconds == 73)
precondition(session.moves == 0 && !session.canUndo)
print("Passed 1,000 shuffles, legal moves, capacity, finish, history and restoration checks.")

for i in 1...1000 {
  let k = Klondike(deal: i)
  precondition(k == Klondike(deal: i))
  precondition(k.columns.map(\.count) == Array(1...7) && k.hidden == Array(0..<7))
  precondition(k.stock.count == 24 && Set(k.columns.flatMap { $0 } + k.stock).count == 52)
  precondition((0..<7).allSatisfy { k.run(.column($0)) == 1 })
}
var practice = Session(157036, kind: .klondike)
precondition(!practice.automatic)
guard case .klondike(let original) = practice.board else { fatalError() }
precondition(original.columns.map { $0.last!.name } == ["J♠", "6♦", "5♦", "K♠", "10♥", "5♠", "A♦"])
precondition(!practice.play(Move(.column(6), 2, .home(2))))
precondition(practice.play(Move(.column(6), 1, .home(2))))
precondition(practice.play(Move(.column(4), 1, .column(0))))
precondition(practice.play(Move(.column(5), 1, .column(1))))
guard case .klondike(let flipped) = practice.board else { fatalError() }
precondition(flipped.hidden == [0, 1, 2, 3, 3, 4, 5] && flipped.run(.column(1)) == 2)
for _ in 0..<24 { precondition(practice.play(.draw)) }
guard case .klondike(let empty) = practice.board else { fatalError() }
precondition(empty.stock.isEmpty && empty.waste == Array(original.stock.reversed()))
precondition(practice.play(.draw) && practice.board == .klondike(flipped))
practice.undo()
practice = try JSONDecoder().decode(Session.self, from: JSONEncoder().encode(practice))
precondition(practice.board == .klondike(empty))
practice.redo()
precondition(practice.board == .klondike(flipped))
practice.start(50)
precondition(
  practice.board.kind == .klondike && practice.history.count == 1 && !practice.history[0].won)
var k = Klondike(deal: 1)
k.hidden = Array(repeating: 0, count: 7)
k.columns = [[Card(12), Card(24)], [], [Card(10)], [Card(13)], [Card(1)], [], []]
precondition(!k.play(Move(.column(0), 1, .column(1))))
precondition(k.play(Move(.column(0), 2, .column(1))))
precondition(k.play(Move(.column(2), 1, .column(1))))
precondition(k.play(Move(.column(3), 1, .home(1))))
precondition(k.play(Move(.home(1), 1, .column(4))))
k.stock = []
k.waste = [Card(51)]
k.columns = Array(repeating: [], count: 7)
k.homes = [13, 13, 13, 12]
precondition(Board.klondike(k).finish?.won == true)
precondition(k.play(Move(.waste, 1, .home(3))) && k.won)
print(
  "Passed 1,000 Klondike deals, walkthrough, turns, recycling, runs, kings, foundations, history and finish."
)
for i in 0..<8 {
  precondition(Board.freeCell(FreeCell(deal: 891250)).hiddenCount(.column(i)) == 0)
  if i < 7 { precondition(Board.klondike(original).hiddenCount(.column(i)) == i) }
}
print("Verified all FreeCell cards are face up and Klondike covers its hidden cards.")

for kind in Kind.allCases {
  var test = Session(157036, kind: kind)
  test.end()
  precondition(test.isEmpty && !test.active && test.history.isEmpty)
  precondition(!test.play(test.board.moves[0]))
  test.start(157036)
  precondition(test.play(test.board.moves[0]))
  test.seconds = 45
  test.undo()
  test.end()
  test.end()
  test = try JSONDecoder().decode(Session.self, from: JSONEncoder().encode(test))
  precondition(test.isEmpty && !test.canUndo && !test.canRedo && !test.active)
  precondition(test.history.count == 1 && !test.history[0].won && test.history[0].seconds == 45)
  test.start(6)
  precondition(!test.isEmpty && test.history.count == 1 && test.moves == 0 && test.seconds == 0)
}
print("Verified End Game, empty tables, loss accounting and relaunch for all eight variants.")

for mode in SpiderSuits.allCases {
  for deal in 1...300 {
    let b = Spider(deal: deal, suits: mode)
    precondition(b == Spider(deal: deal, suits: mode))
    let cards = b.columns.flatMap { $0 } + b.stock
    precondition(Set(cards).count == 104 && b.stock.count == 50)
    precondition(b.columns.map(\.count) == [6, 6, 6, 6, 5, 5, 5, 5, 5, 5])
    precondition(Spider.lanes.allSatisfy { b.run($0) == 1 })
    precondition(Set(cards.map(\.suit)).count == mode.rawValue)
    precondition(
      Dictionary(grouping: cards, by: \.name).values.allSatisfy { $0.count == 8 / mode.rawValue })
  }
  var rows = Spider(deal: 1, suits: mode)
  for n in 1...5 {
    let old = rows
    precondition(rows.play(.draw))
    precondition(rows.stock.count == 50 - n * 10)
    for i in 0..<10 { precondition(rows.columns[i].last == old.stock[old.stock.count - i - 1]) }
  }
  precondition(!rows.play(.draw))
}
var tutorial = Session(1, kind: .spider)
let openBoard = tutorial.board
precondition(!tutorial.play(Move(.column(4), 2, .column(1))))
precondition(tutorial.play(Move(.column(4), 1, .column(1))))
precondition(tutorial.play(Move(.column(1), 2, .column(2))))
precondition(tutorial.play(Move(.column(2), 3, .column(5))))
precondition(tutorial.board.stack(.column(5)).suffix(4).map(\.rank) == [8, 7, 6, 5])
precondition(Spider.lanes.map { tutorial.board.hiddenCount($0) }.reduce(0, +) == 41)
for _ in 0..<3 { tutorial.undo() }
precondition(tutorial.board == openBoard)
tutorial = try JSONDecoder().decode(Session.self, from: JSONEncoder().encode(tutorial))
tutorial.redo()
precondition(tutorial.board.run(.column(1)) == 2)
tutorial.start(2, suits: .two)
precondition(tutorial.history.last?.suits == .one && tutorial.board.suits == .two)
precondition(tutorial.play(.draw))
tutorial.start(3, suits: .four)
precondition(tutorial.history.last?.suits == .two && tutorial.board.suits == .four)
var mixed = Spider(deal: 1, suits: .two)
mixed.hidden = Array(repeating: 0, count: 10)
mixed.columns = [[Card(5)], [Card(17)], [Card(6)]] + Array(repeating: [], count: 7)
precondition(!mixed.play(.draw))
precondition(mixed.play(Move(.column(1), 1, .column(0))))
precondition(!mixed.play(Move(.column(0), 2, .column(2))))
precondition(mixed.play(Move(.column(0), 1, .column(9))))
var lastRun = Spider(deal: 1)
lastRun.completed = (1...7).map { Card(52 * $0 + 12) }
lastRun.stock = []
lastRun.columns = [(1...12).reversed().map(Card.init), [Card(0)]] + Array(repeating: [], count: 8)
lastRun.hidden = Array(repeating: 0, count: 10)
precondition(lastRun.play(Move(.column(1), 1, .column(0))))
precondition(lastRun.won && lastRun.score == 8 && lastRun.columns.allSatisfy(\.isEmpty))
print(
  "Passed 900 Spider deals, practice sequence, stock, mixed suits, undo, save, difficulty records and win."
)

for pyramid in [true, false] {
  for deal in 1...500 {
    let b = Peaks(deal: deal, pyramid: pyramid)
    precondition(Set(b.tableau.compactMap { $0 } + b.stock + b.waste).count == 52)
    precondition(b == Peaks(deal: deal, pyramid: pyramid))
    precondition(b.tableau.indices.filter(b.exposed).count == (pyramid ? 7 : 10))
    precondition(b.slots.dropLast(pyramid ? 7 : 10).allSatisfy { $0.covers.count == 2 })
    precondition(!b.allows(Move(.column(0), 1, .waste)))
  }
}
var pairs = Peaks(deal: 1)
precondition(!pairs.allows(Move(.column(21), 1, .column(22))))
precondition(pairs.play(Move(.column(27), 1, .column(21))))
precondition(!pairs.exposed(18))
precondition(pairs.play(Move(.column(24), 1, .column(25))) && pairs.exposed(18))
let deck = pairs.stock
for pass in 1...3 {
  for _ in 0..<24 { precondition(pairs.play(.draw)) }
  precondition(pairs.stock.isEmpty && pairs.pass == pass)
  if pass < 3 { precondition(pairs.play(.draw) && pairs.stock == deck) }
}
precondition(!pairs.play(.draw))
var peaks = Peaks(deal: 1, pyramid: false)
peaks.waste = [Card(12)]
peaks.tableau[27] = Card(0)
precondition(peaks.play(Move(.column(27), 1, .waste)))
peaks.tableau[26] = Card(25)
precondition(peaks.play(Move(.column(26), 1, .waste)))
while peaks.play(.draw) {}
precondition(peaks.stock.isEmpty && !peaks.allows(.draw))

// Complete the opening deals. -1 draws or recycles, 28 is the waste.
func checkSolution(_ kind: Kind, _ steps: [(Int, Int)], deal: Int = 1) throws {
  var s = Session(deal, kind: kind)
  func place(_ i: Int) -> Place { i == 28 ? .waste : .column(i) }
  for (a, b) in steps {
    let m = a == -1 ? Move.draw : Move(place(a), 1, place(b))
    let prior = s.board
    precondition(s.board.moves.contains(m) && s.play(m))
    if !s.board.won {
      let after = s.board
      s.undo()
      precondition(s.board == prior)
      s = try JSONDecoder().decode(Session.self, from: JSONEncoder().encode(s))
      s.redo()
      precondition(s.board == after && s.board.kind == kind)
    }
  }
  precondition(
    s.board.score == kind.goal && s.board.won && s.history.count == 1 && s.history[0].won)
  s.end()
  precondition(s.history.count == 1)
}
try checkSolution(
  .pyramid,
  [
    (21, 27), (24, 25), (18, 18), (26, 26), (-1, -1), (19, 28), (13, 23), (17, 22), (12, 20),
    (16, 16), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (15, 28), (-1, -1), (8, 28), (-1, -1),
    (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1),
    (-1, -1), (11, 28), (-1, -1), (-1, -1), (-1, -1), (10, 28), (6, 14), (7, 9), (3, 5), (-1, -1),
    (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1), (-1, -1),
    (-1, -1), (-1, -1), (-1, -1), (-1, -1), (4, 28), (1, 1), (-1, -1), (2, 28), (-1, -1), (-1, -1),
    (-1, -1), (-1, -1), (-1, -1), (0, 28),
  ])
try checkSolution(
  .triPeaks,
  [
    (27, 28), (24, 28), (-1, -1), (21, 28), (19, 28), (22, 28), (20, 28), (-1, -1), (11, 28),
    (18, 28), (-1, -1), (-1, -1), (12, 28), (10, 28), (4, 28), (26, 28), (-1, -1), (17, 28),
    (-1, -1), (9, 28), (25, 28), (3, 28), (-1, -1), (15, 28), (-1, -1), (-1, -1), (0, 28), (-1, -1),
    (-1, -1), (16, 28), (8, 28), (-1, -1), (23, 28), (13, 28), (-1, -1), (5, 28), (-1, -1), (7, 28),
    (-1, -1), (-1, -1), (-1, -1), (-1, -1), (2, 28), (-1, -1), (14, 28), (-1, -1), (-1, -1),
    (6, 28), (1, 28),
  ])
print("Passed 1,000 Pyramid and TriPeaks deals and both complete opening solutions.")

for variant in ColumnGame.Variant.allCases {
  for deal in 1...300 {
    let b = ColumnGame(deal: deal, variant: variant)
    let cards = b.columns.flatMap { $0 } + b.stock + b.waste
    let count = variant == .fortyThieves ? 104 : 52
    precondition(cards.count == count && Set(cards.map(\.id)) == Set(0..<count))
    precondition(b == ColumnGame(deal: deal, variant: variant) && b.score == 0)
    for m in b.moves {
      var copy = b
      precondition(copy.play(m) && copy != b)
      let after =
        copy.columns.flatMap { $0 } + copy.stock + copy.waste + copy.foundations.flatMap { $0 }
      precondition(after.count == count && Set(after) == Set(cards))
    }
  }
}

var yukon = ColumnGame(deal: 1, variant: .yukon)
precondition(yukon.columns.map(\.count) == [1, 6, 7, 8, 9, 10, 11] && yukon.hidden == Array(0...6))
precondition(!yukon.allows(.draw) && yukon.run(.column(2)) == 5)
precondition(!yukon.allows(Move(.column(2), 6, .column(0))))
precondition(yukon.play(Move(.column(2), 5, .column(0))))
precondition(
  yukon.hidden[2] == 1 && yukon.columns[0].map(\.name) == ["8♦", "7♠", "J♦", "K♥", "2♠", "A♣"])
precondition(yukon.play(Move(.column(0), 1, .home(3))))
yukon.columns[1] = []
yukon.hidden[1] = 0
precondition(!yukon.allows(Move(.column(0), 1, .column(1))))
precondition(yukon.play(Move(.column(0), 2, .column(1))))

var thieves = ColumnGame(deal: 2, variant: .fortyThieves)
precondition(thieves.columns.map(\.count) == Array(repeating: 4, count: 10))
precondition(thieves.play(Move(.column(0), 1, .home(2))))
precondition(thieves.play(Move(.column(5), 1, .home(3))))
precondition(thieves.play(Move(.column(8), 1, .column(6))))
precondition(thieves.play(.draw) && thieves.waste.last?.name == "10♣")
for _ in 1...63 { precondition(thieves.play(.draw)) }
precondition(!thieves.play(.draw) && thieves.waste.count == 64)
thieves.columns[0] = [Card(0), Card(52)]
thieves.columns[1] = []
precondition(!thieves.play(Move(.column(0), 2, .column(1))))
precondition(thieves.play(Move(.column(0), 1, .home(4))))
precondition(!thieves.play(Move(.column(0), 1, .home(4))))
precondition(thieves.play(Move(.column(0), 1, .home(0))))
precondition(thieves.play(Move(.waste, 1, .column(1))) && thieves.waste.count == 63)
thieves.columns[0] = [Card(1)]
thieves.columns[1] = [Card(41)]
precondition(!thieves.play(Move(.column(0), 1, .column(1))))
for variant in [ColumnGame.Variant.yukon, .fortyThieves] {
  var b = ColumnGame(deal: 1, variant: variant)
  b.stock = []
  b.columns = Array(repeating: [], count: variant.width)
  b.hidden = Array(repeating: 0, count: variant.width)
  for i in b.foundations.indices {
    b.foundations[i] = (0..<12).map { Card(i * 13 + $0) }
    b.columns[i] = [Card(i * 13 + 12)]
  }
  precondition(b.finish?.won == true)
  b.collectSafe()
  precondition(b.won && b.score == variant.kind.goal && b.finish == nil)
}

var golf = ColumnGame(deal: 8, variant: .golf)
precondition(golf.stock.count == 16 && golf.waste.last?.name == "J♦")
precondition(golf.columns.map(\.count) == Array(repeating: 5, count: 7))
for _ in 1...16 { precondition(golf.play(.draw)) }
precondition(!golf.play(.draw))
golf.waste = [Card(12)]
golf.columns[0] = [Card(0)]
precondition(!golf.play(Move(.column(0), 1, .waste)))
golf.columns[0] = [Card(11)]
precondition(golf.play(Move(.column(0), 1, .waste)))
let golfSteps = [
  4, 1, 4, 4, -1, -1, 3, 1, 5, 2, 6, -1, 2, -1, 0, 0, 0, 3, 5, 0, 3, 5, -1, 1, 0, 6, 2, 2, 4, -1, 3,
  3, 5, -1, 4, -1, 2, 5, 6, 6, -1, -1, -1, -1, -1, -1, 6, 1, -1, 1,
]
try checkSolution(.golf, golfSteps.map { ($0, 28) }, deal: 8)
print(
  "Passed 900 Yukon, Forty Thieves and Golf deals, walkthroughs, foundation finishes and the full Golf #8 solution."
)

let lessonsFolder = ProcessInfo.processInfo.environment["SOLITAIRE_LESSONS"].map {
  URL(fileURLWithPath: $0)
}
for kind in Kind.allCases {
  let lesson = try Tutorial.load(kind, directory: lessonsFolder)
  var practice = Session(lesson.deal, kind: kind)
  practice.automatic = false
  precondition(lesson.steps.count >= 10 && lesson.frames.count == lesson.moves.count + 1)
  for (index, move) in lesson.moves.enumerated() {
    let step = lesson.steps[index]
    precondition(!step.why.isEmpty && !step.title.isEmpty && practice.board == lesson.frames[index])
    if move != .draw {
      let face = practice.board.stack(move.from).suffix(move.count).first!
      precondition(step.action.contains(face.name))
    }
    precondition(practice.play(move) && practice.board == lesson.frames[index + 1])
  }
  for frame in lesson.frames.dropLast().reversed() {
    practice.undo()
    precondition(practice.board == frame)
  }
  precondition(practice.history.isEmpty)
  print(
    "Verified \(kind.rawValue) tutorial, \(lesson.moves.count) moves and all previous positions.")
}
