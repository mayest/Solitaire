import Rules
import SwiftUI

#if os(iOS)
  private let dragThreshold: CGFloat = 9
#else
  private let dragThreshold: CGFloat = 4
#endif

private struct Layout {
  let w, h, gap, top: CGFloat
  let size: CGSize
  let places: [Place]
  let columns: CGFloat
  init(_ size: CGSize, _ kind: Kind) {
    switch kind {
    case .pyramid, .triPeaks:
      places = []
      columns = 1
    case .freeCell:
      places = FreeCell.targets
      columns = 8
    case .yukon, .fortyThieves, .golf:
      let variant: ColumnGame.Variant =
        kind == .yukon ? .yukon : (kind == .golf ? .golf : .fortyThieves)
      places = variant.places
      columns = CGFloat(variant.width)
    case .klondike:
      places = Klondike.targets
      columns = 7
    case .spider:
      places = [.stock] + (0..<8).map(Place.home) + Spider.lanes
      columns = 10
    }
    self.size = size
    gap = max(8, size.width * 0.012)
    w = min(
      (size.width - (columns - 1) * gap) / columns, size.height / (kind == .yukon ? 5.6 : 4.5), 160)
    h = w * 1.38
    top = h + 52
  }
  func origin(_ p: Place) -> CGPoint {
    let index: Int
    switch p {
    case .stock: index = 0
    case .waste: index = 1
    case .cell(let i): index = i
    case .home(let i): index = i + Int(columns) - (columns == 10 ? 8 : 4)
    case .column(let i):
      return CGPoint(
        x: (size.width - columns * w - (columns - 1) * gap) / 2 + CGFloat(i) * (w + gap), y: top)
    }
    return CGPoint(
      x: (size.width - columns * w - (columns - 1) * gap) / 2 + CGFloat(index) * (w + gap), y: 22)
  }
  func step(_ count: Int) -> CGFloat {
    #if os(iOS)
      let spacing = size.height > size.width ? min(0.74 * w, 62) : w * 0.35
    #else
      let spacing = w * 0.32
    #endif
    return min(spacing, (size.height - top - h) / CGFloat(max(1, count - 1)))
  }
  func target(_ point: CGPoint) -> Place? {
    places.first { p in
      let o = origin(p)
      return point.x >= o.x - gap / 2 && point.x < o.x + w + gap / 2
        && (o.y == top ? point.y >= top - 15 : point.y < top - 15)
    }
  }
}
struct Table: View {
  @Environment(\.thaiDigits) private var thaiDigits
  @Environment(\.faceDeck) private var deck
  @ObservedObject var game: Game
  @State private var drag: Pick?
  @State private var translation = CGSize.zero
  @State private var hover: Place?
  @Environment(\.accessibilityReduceMotion) var reduce
  var body: some View {
    GeometryReader { proxy in
      let layout = Layout(proxy.size, game.kind)
      ZStack(alignment: .topLeading) {
        Color.clear
        if case .peaks(let b) = game.board { PeaksTable(game: game, board: b) }
        if game.kind == .yukon {
          tip("Move any face-up card", "The cards below travel with it.", layout, center: 1)
        } else if game.kind == .golf, let top = game.board.stack(.waste).last {
          let choices = [top.rank - 1, top.rank + 1].filter { (1...13).contains($0) }.map {
            deck.index(for: Card($0 - 1), thai: thaiDigits)
          }
          tip(
            "Play " + choices.joined(separator: " or "),
            "Click a bottom card of any suit.".inputText, layout,
            center: 4)
        }
        ForEach(layout.places, id: \.self) { p in
          pile(p, layout).offset(x: layout.origin(p).x, y: layout.origin(p).y)
            .zIndex(drag?.place == p ? 5 : (p == .waste ? 1 : 0))
        }
        if game.demonstrating, !reduce, let m = game.expected, !game.kind.isPeaks, m != .draw {
          let cards = game.board.stack(m.from)
          let dest = game.board.stack(m.to)
          let step = layout.step(cards.count)
          let start = layout.origin(m.from)
          let end = layout.origin(m.to)
          let offset: CGFloat = {
            guard case .column = m.to else { return 0 }
            return CGFloat(dest.count) * layout.step(dest.count + m.count)
          }()
          LessonFlight(
            start: CGPoint(
              x: start.x + layout.w / 2,
              y: start.y + layout.h / 2 + CGFloat(cards.count - m.count) * step),
            end: CGPoint(x: end.x + layout.w / 2, y: end.y + layout.h / 2 + offset),
            cards: Array(cards.suffix(m.count)), width: layout.w, step: step
          ).zIndex(7)
        }
        #if os(iOS)
          if game.celebrating && game.board.won {
            PadVictory(game: game)
              .frame(width: proxy.size.width, height: proxy.size.height).zIndex(8)
          }
        #else
          if game.celebrating && !reduce {
            Cascade().zIndex(2).task {
              try? await Task.sleep(for: .seconds(8))
              if !Task.isCancelled { game.celebrating = false }
            }
          }
        #endif
        if game.paused || showWinPanel {
          VStack(spacing: 16) {
            Image(systemName: game.paused ? "pause.circle" : "trophy.fill").font(.largeTitle)
              .foregroundStyle(Color.gold)
            Text(game.paused ? "Game paused" : "Beautifully played!").font(
              .system(size: 32, design: .serif))
            Text(
              (game.session.moves == 1 ? "1 move" : "\(game.session.moves) moves") + "   ·   "
                + duration(game.session.seconds)
            ).monospacedDigit()
            Button(game.paused ? "Resume" : "New Deal") {
              if game.paused { game.paused = false } else { game.request() }
            }.controlSize(.large).buttonStyle(.borderedProminent).tint(.teal)
          }.padding(32).background(.regularMaterial, in: RoundedRectangle(cornerRadius: 22))
            .zIndex(3).shadow(radius: 20).position(
              x: proxy.size.width / 2, y: proxy.size.height / 2)
        }
      }
      .coordinateSpace(name: "felt")
      .onChange(of: proxy.size) { reset() }
      .onChange(of: game.step) { reset() }
      .onChange(of: game.session.deal) { reset() }
    }
  }
  private var showWinPanel: Bool {
    #if os(iOS)
      game.board.won && !game.celebrating
    #else
      game.board.won
    #endif
  }

  private func tip(_ title: String, _ detail: String, _ layout: Layout, center: Int) -> some View {
    VStack(spacing: 7) {
      Text(title).font(.system(size: layout.w * 0.23, design: .serif)).foregroundStyle(Color.gold)
      Text(detail).font(.system(size: layout.w * 0.14)).foregroundStyle(.white.opacity(0.8))
    }.position(x: layout.origin(.column(center)).x + layout.w / 2, y: 22 + layout.h / 2)
      .allowsHitTesting(false)
  }
  func reset() {
    drag = nil
    translation = .zero
    hover = nil
  }
  @ViewBuilder
  private func face(_ card: Card, at p: Place, layout: Layout) -> some View {
    if !reduce, let before = game.previous,
      p == .waste, before.stock.last == card, game.board.stock.count + 1 == before.stock.count
    {
      CardReveal(
        card: card,
        start: CGSize(width: layout.origin(.stock).x - layout.origin(.waste).x, height: 0),
        underneath: before.stack(.waste).last
      ).id(game.turn)
    } else if !reduce, case .spider(let before) = game.previous,
      case .spider(let current) = game.board,
      case .column(let i) = p, before.stock.count == current.stock.count + 10,
      before.stock[before.stock.count - 1 - i] == card
    {
      CardReveal(card: card, start: CGSize(width: 0, height: -layout.w * 0.26), underneath: nil).id(
        game.turn)
    } else if !reduce, let before = game.previous, case .column = p,
      before.hiddenCount(p) > game.board.hiddenCount(p),
      before.stack(p).prefix(before.hiddenCount(p)).contains(card)
    {
      let shift =
        (layout.step(before.stack(p).count) - layout.step(game.board.stack(p).count))
        * CGFloat(game.board.hiddenCount(p))
      CardReveal(card: card, start: CGSize(width: 0, height: shift), underneath: nil).id(game.turn)
    } else {
      Face(card: card)
    }
  }
  private func destination(_ pick: Pick, _ value: DragGesture.Value, _ layout: Layout) -> Place? {
    func frame(_ place: Place, count: Int = 1) -> CGRect {
      let n = game.board.stack(place).count
      let y = CGFloat(max(0, n - count)) * layout.step(n)
      return CGRect(origin: layout.origin(place), size: CGSize(width: layout.w, height: layout.h))
        .offsetBy(dx: 0, dy: y)
    }
    let first = frame(pick.place, count: pick.n)
    return DropTarget.resolve(
      pointer: value.location, translation: value.translation,
      lead: CGPoint(x: first.midX, y: first.midY), width: layout.w,
      source: pick.place, direct: layout.target(value.location), places: layout.places,
      frame: { frame($0) }, legal: { game.accepts(pick, at: $0) })
  }

  private func pile(_ p: Place, _ layout: Layout) -> some View {
    let cards = game.board.stack(p)
    let hidden = game.board.hiddenCount(p)
    let stock = game.board.stock.count / (game.kind == .spider ? 10 : 1)
    let step = layout.step(cards.count)
    let pick = drag ?? game.selected
    let valid = pick.map { game.accepts($0, at: p) } ?? false
    let bright = valid && (drag == nil ? game.hintTarget == p : hover == p)
    let outline = RoundedRectangle(cornerRadius: 9)
    return ZStack(alignment: .topLeading) {
      outline.fill(.black.opacity(0.11))
        .overlay(
          outline.stroke(.white.opacity(0.25), style: StrokeStyle(lineWidth: 1, dash: [5, 4]))
        )
        .overlay {
          if case .home(let i) = p, game.kind == .spider {
            Text("K–A").font(.system(size: layout.w * 0.27, design: .serif)).foregroundStyle(
              .white.opacity(0.25)
            )
            .accessibilityLabel("Completed run slot \(i+1)")
          } else if case .home(let i) = p {
            Text(Card(i * 13).symbol).font(.system(size: layout.w * 0.46)).foregroundStyle(
              .white.opacity(0.24))
          } else if p == .stock {
            if stock > 0 {
              CardBack()
            } else if game.board.allows(.draw) {
              Image(systemName: "arrow.clockwise").font(.largeTitle).foregroundStyle(Color.gold)
            }
          } else if case .column = p, game.kind == .klondike || game.kind == .yukon {
            Text("K").font(.system(size: layout.w * 0.33, design: .serif)).foregroundStyle(
              .white.opacity(0.21))
          } else if case .cell = p {
            Image(systemName: "plus").font(.title2).foregroundStyle(.white.opacity(0.25))
          }
        }.frame(width: layout.w, height: layout.h)
      if p == .stock && game.hintTarget == .stock {
        outline.stroke(Color.gold, lineWidth: 4).frame(width: layout.w, height: layout.h)
      }
      ForEach(cards.indices, id: \.self) { i in
        let moving = drag?.place == p && i >= cards.count - (drag?.n ?? 0)
        let chosen = pick?.place == p && i >= cards.count - (pick?.n ?? 0)
        let exposed =
          i == cards.count - 1 || (drag?.place == p && i == cards.count - (drag?.n ?? 0) - 1)
        Group {
          if case .column = p, i < hidden {
            CardBack()
          } else {
            if exposed {
              face(cards[i], at: p, layout: layout)
            } else {
              Face(card: cards[i], strip: step)
            }
          }
        }.frame(width: layout.w, height: layout.h)
          .overlay(outline.stroke(chosen ? Color.gold : .clear, lineWidth: 4))
          .offset(y: step * CGFloat(i))
          .offset(moving ? translation : .zero)
      }
      if valid {
        outline.stroke(bright ? Color.gold : .mint.opacity(0.85), lineWidth: bright ? 5 : 2)
          .frame(width: layout.w, height: layout.h).offset(
            y: step * CGFloat(max(0, cards.count - 1)))
      }
    }
    .frame(
      width: layout.w, height: layout.h + step * CGFloat(max(0, cards.count - 1)),
      alignment: .topLeading
    )
    .contentShape(Rectangle())
    .gesture(
      DragGesture(minimumDistance: 0, coordinateSpace: .named("felt"))
        .onChanged { value in
          guard !game.blocked,
            drag != nil || hypot(value.translation.width, value.translation.height) > dragThreshold
          else {
            return
          }
          if drag == nil {
            let index = max(0, Int((value.startLocation.y - layout.origin(p).y) / step))
            let n = max(1, cards.count - index)
            guard n <= game.board.run(p) else { return }
            if game.tutorial == nil { game.clear() } else { game.autoplay = false }
            drag = Pick(place: p, n: n)
          }
          translation = value.translation
          hover = drag.flatMap { destination($0, value, layout) }
        }
        .onEnded { value in
          defer { reset() }
          if let drag {
            if !game.blocked,
              let dest = destination(drag, value, layout) ?? layout.target(value.location),
              dest != p
            {
              game.move(drag, dest)
            }
          } else if hypot(value.translation.width, value.translation.height) <= dragThreshold {
            let index = max(0, Int((value.startLocation.y - layout.origin(p).y) / step))
            game.click(Pick(place: p, n: cards.isEmpty ? 0 : max(1, cards.count - index)))
          }
        }
    )
    #if os(iOS)
      .simultaneousGesture(TapGesture(count: 2).onEnded { game.confirmDoubleTap(at: p) })
    #endif
    .overlay(alignment: .top) {
      if p == .stock || p == .waste {
        Text(
          game.kind == .spider ? "ROWS · \(stock)" : (p == .stock ? "STOCK · \(stock)" : "WASTE")
        ).font(.system(size: 10, weight: .bold))
          .tracking(1.5).foregroundStyle(.white.opacity(0.8)).fixedSize().offset(y: -20)
      } else if p == .cell(0) || p == .home(0) {
        Text(
          game.kind == .spider ? "COMPLETED RUNS" : (p == .cell(0) ? "FREE CELLS" : "FOUNDATIONS")
        ).font(.system(size: 10, weight: .bold))
          .tracking(1.8)
          .foregroundStyle(.white.opacity(0.7)).fixedSize().offset(y: -20)
      }
    }
  }
}
