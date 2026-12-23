import Rules
import SwiftUI

private struct PeaksLayout {
  let size: CGSize
  let width: CGFloat
  let step: CGFloat
  let board: Peaks
  var height: CGFloat { width * 1.38 }
  init(size: CGSize, board: Peaks) {
    self.board = board
    self.size = size
    width = min(
      146, size.width / (board.pyramid ? 7.5 : 10.6),
      (size.height - 34) / (board.pyramid ? 6.0 : 5.0))
    step = width * (board.pyramid ? 0.54 : 0.74)
  }
  func center(_ p: Place) -> CGPoint {
    if case .column(let i) = p {
      let slot = board.slots[i]
      return CGPoint(
        x: size.width / 2 + CGFloat(slot.x - (board.pyramid ? 6 : 9)) * width * 0.53,
        y: height / 2 + CGFloat(slot.row) * step)
    }
    return CGPoint(
      x: size.width / 2 + (p == .stock ? -0.59 : 0.59) * width, y: size.height - height / 2)
  }
  func target(at point: CGPoint) -> Place? {
    (board.tableau.indices.reversed().map(Place.column) + [.waste]).first {
      let c = center($0)
      return board.card($0) != nil && abs(c.x - point.x) < width / 2
        && abs(c.y - point.y) < height / 2
    }
  }
}

struct PeaksTable: View {
  @ObservedObject var game: Game
  let board: Peaks
  @Environment(\.accessibilityReduceMotion) var reduce
  @State private var dragging: Place?
  @State private var hover: Place?
  @State private var offset = CGSize.zero
  var body: some View {
    GeometryReader { proxy in
      let layout = PeaksLayout(size: proxy.size, board: board)
      ZStack(alignment: .topLeading) {
        Color.clear
        HStack(spacing: layout.width * 0.18) {
          VStack(alignment: .trailing, spacing: 5) {
            Text("STOCK · \(board.stock.count)").tracking(1.3).bold()
            Text(board.pyramid ? "Pass \(board.pass) of 3" : "Draw one")
          }.frame(maxWidth: .infinity, alignment: .trailing)
          Button {
            game.click(Pick(place: .stock, n: 1))
          } label: {
            if !board.stock.isEmpty {
              CardBack().frame(width: layout.width, height: layout.height)
            } else {
              slot(layout, board.allows(.draw) ? "arrow.clockwise" : "minus")
            }
          }.buttonStyle(.plain).disabled(game.blocked || !board.allows(.draw))
            .overlay(border(game.hintTarget == .stock ? .gold : .clear))
            .accessibilityLabel(board.stock.isEmpty ? "Recycle stock" : "Draw a card")
          slot(layout, "rectangle.portrait")
          VStack(alignment: .leading, spacing: 5) {
            Text("WASTE").tracking(1.3).bold()
            Text(board.pyramid ? "Pair to 13" : "One higher or lower")
          }.frame(maxWidth: .infinity, alignment: .leading)
        }.font(.callout).foregroundStyle(.white.opacity(0.78))
          .frame(width: proxy.size.width, height: layout.height)
          .offset(y: proxy.size.height - layout.height)
        ForEach(board.tableau.indices.map(Place.column) + [.waste], id: \.self) { p in
          if let card = board.card(p) {
            tile(card, p, layout)
              .position(layout.center(p))
              .offset(dragging == p ? offset : .zero)
              .zIndex(dragging == p ? 1 : 0)
          }
        }
        if game.demonstrating, !reduce, let m = game.expected, m != .draw,
          let card = board.card(m.from)
        {
          LessonFlight(
            start: layout.center(m.from), end: layout.center(m.to), cards: [card],
            width: layout.width, step: layout.step
          ).zIndex(3)
        }
      }.coordinateSpace(name: "peaks").onChange(of: proxy.size) {
        dragging = nil
        hover = nil
        offset = .zero
      }.onChange(of: game.step) {
        dragging = nil
        hover = nil
        offset = .zero
      }
    }
  }
  func border(_ color: Color) -> some View {
    RoundedRectangle(cornerRadius: 8).stroke(color, lineWidth: 3)
  }
  private func slot(_ layout: PeaksLayout, _ icon: String) -> some View {
    RoundedRectangle(cornerRadius: 8).fill(.black.opacity(0.14))
      .overlay(
        RoundedRectangle(cornerRadius: 8).stroke(
          .white.opacity(0.28), style: StrokeStyle(lineWidth: 1, dash: [4, 4]))
      )
      .overlay(Image(systemName: icon).font(.title2).foregroundStyle(.secondary))
      .frame(width: layout.width, height: layout.height)
  }
  @ViewBuilder private func artwork(_ card: Card, _ p: Place, _ layout: PeaksLayout) -> some View {
    if case .column(let i) = p, !board.exposed(i) {
      if board.pyramid {
        Face(card: card, strip: layout.step).brightness(-0.13)
      } else {
        CardBack()
      }
    } else if !reduce, case .peaks(let old) = game.previous, p == .waste, old.stock.last == card {
      CardReveal(
        card: card, start: CGSize(width: -layout.width * 1.18, height: 0),
        underneath: old.waste.last
      ).id(game.turn)
    } else if !reduce, !board.pyramid, case .column(let i) = p,
      case .peaks(let old) = game.previous, !old.exposed(i)
    {
      CardReveal(card: card, start: .zero, underneath: nil).id(game.turn)
    } else {
      Face(card: card)
    }
  }
  private func destination(_ p: Place, _ value: DragGesture.Value, _ layout: PeaksLayout) -> Place?
  {
    let pick = Pick(place: p, n: 1)
    return DropTarget.resolve(
      pointer: value.location, translation: value.translation, lead: layout.center(p),
      width: layout.width, source: p, direct: layout.target(at: value.location),
      places: board.tableau.indices.reversed().map(Place.column) + [.waste],
      frame: { place in
        let c = layout.center(place)
        return CGRect(
          x: c.x - layout.width / 2, y: c.y - layout.height / 2,
          width: layout.width, height: layout.height)
      }, legal: { game.accepts(pick, at: $0) })
  }

  private func tile(_ card: Card, _ p: Place, _ layout: PeaksLayout) -> some View {
    let source = dragging ?? game.selected?.place
    let match = source.map { game.accepts(Pick(place: $0, n: 1), at: p) } ?? false
    let color: Color =
      source == p || (dragging == nil ? game.hintTarget == p : hover == p)
      ? .gold : (match ? .mint : .clear)
    return artwork(card, p, layout).frame(width: layout.width, height: layout.height)
      .overlay(border(color)).contentShape(Rectangle())
      .gesture(
        DragGesture(minimumDistance: 0, coordinateSpace: .named("peaks"))
          .onChanged { value in
            guard !game.blocked, board.run(p) > 0,
              dragging != nil || hypot(value.translation.width, value.translation.height) > 5
            else { return }
            if dragging == nil {
              if game.tutorial == nil { game.clear() } else { game.autoplay = false }
              dragging = p
            }
            offset = value.translation
            hover = destination(p, value, layout)
          }.onEnded { value in
            defer {
              dragging = nil
              hover = nil
              offset = .zero
            }
            let pick = Pick(place: p, n: 1)
            if dragging != nil {
              if let to = destination(p, value, layout) ?? layout.target(at: value.location),
                to != p
              {
                game.move(pick, to)
              }
            } else {
              game.click(pick)
            }
          })
  }
}
