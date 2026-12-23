import Rules
import SwiftUI

extension Color {
  static let gold = Color(red: 1, green: 0.82, blue: 0.5)
  static let night = Color(red: 0.035, green: 0.135, blue: 0.15)
  static let tealFelt = Color(red: 0.055, green: 0.34, blue: 0.305)
  static let ink = Color(red: 0.075, green: 0.145, blue: 0.225)
  static let ruby = Color(red: 0.79, green: 0.115, blue: 0.22)
}
struct Face: View {
  @Environment(\.thaiDigits) private var thaiDigits
  @Environment(\.faceDeck) private var deck
  let card: Card
  var strip: CGFloat? = nil
  var body: some View {
    Canvas { ctx, size in
      ctx.scaleBy(x: size.width / 100, y: size.height / 138)
      let color: Color = card.red ? .ruby : (deck == .classic ? .ink : .black)
      let rank = deck.index(for: card, thai: thaiDigits)
      let design: Font.Design = deck.royal ? .serif : (deck == .modern ? .default : .rounded)
      func type(_ text: String, _ x: CGFloat, _ y: CGFloat, _ scale: CGFloat, _ shade: Color) {
        ctx.draw(
          Text(text).font(
            .system(size: scale, weight: deck == .modern ? .heavy : .semibold, design: design)
          )
          .foregroundStyle(shade), at: CGPoint(x: x, y: y))
      }
      func corner() {
        let thai = thaiDigits && deck == .siam && (2...10).contains(card.rank)
        let large = deck == .modern
        let size: CGFloat = large ? 26 : (thai && card.rank == 10 ? 20 : 23)
        type(rank, large || thai ? 19 : 16, 14, size, color)
        let x: CGFloat = card.rank == 10 ? 43 : 38
        type(card.symbol, x + (large || thai ? 5 : 0), 14, large ? 24 : 21, color)
      }
      if let strip {
        let factor = min(1, strip * 100 / size.width / 27)
        ctx.scaleBy(x: factor, y: factor)
        corner()
        return
      }
      for _ in 0..<2 {
        corner()
        ctx.translateBy(x: 100, y: 138)
        ctx.rotate(by: .degrees(180))
      }
      if deck == .modern {
        type(rank, 50, 54, 48, color)
        type(card.symbol, 50, 91, 28, color)
        return
      }
      if let art = deck.panels {
        let gold = Color(red: 0.77, green: 0.49, blue: 0.1)
        let frame = CGRect(x: 3, y: 3, width: 94, height: 132)
        ctx.stroke(Path(roundedRect: frame, cornerRadius: 6), with: .color(gold), lineWidth: 0.8)
        for _ in 0..<2 {
          type("— ✦ —", 76, 15, 9, gold)
          ctx.translateBy(x: 100, y: 138)
          ctx.rotate(by: .degrees(180))
        }
        if card.rank > 10 {
          let portrait = CGRect(x: 21, y: 24, width: 58, height: 90)
          ctx.draw(art[13 - card.rank], in: portrait)
          ctx.stroke(Path(portrait), with: .color(gold), lineWidth: 0.8)
          return
        }
        if card.rank == 1 {
          ctx.draw(art[3], in: CGRect(x: 17, y: 27, width: 66, height: 84))
          return
        }
        if [2, 4, 6].contains(card.rank) {
          let largeElephant = card.rank == 4 && deck == .siam
          let width: CGFloat = largeElephant ? 38 : 24
          let height: CGFloat = largeElephant ? 52 : 34
          ctx.draw(
            art[3], in: CGRect(x: 50 - width / 2, y: 69 - height / 2, width: width, height: height))
        }
      }
      if card.rank == 1 {
        type(card.symbol, 50, 68, 68, color)
        type("✦", 50, 69, 17, .gold)
      } else if card.rank > 10 {
        let rect = CGRect(x: 17, y: 30, width: 66, height: 78)
        ctx.fill(Path(roundedRect: rect, cornerRadius: 7), with: .color(color.opacity(0.09)))
        ctx.stroke(
          Path(roundedRect: rect.insetBy(dx: 3, dy: 3), cornerRadius: 5),
          with: .color(.orange.opacity(0.55)), lineWidth: 1)
        type(["♞", "♛", "♚"][card.rank - 11], 50, 62, 53, color)
        type("✦   " + card.symbol + "   ✦", 50, 92, 13, color)
      } else {
        let n = card.rank
        let rows: [CGFloat] = n < 6 ? [41, 97] : n < 9 ? [39, 69, 99] : [36, 58, 80, 102]
        for y in rows {
          for x: CGFloat in (n < 4 ? [50] : [28, 72]) {
            type(card.symbol, x, y, n < 6 ? 29 : 23, color)
          }
        }
        if [3, 5, 9].contains(n) { type(card.symbol, 50, 69, 23, color) }
        if [7, 8, 10].contains(n) { type(card.symbol, 50, 52, 22, color) }
        if [8, 10].contains(n) { type(card.symbol, 50, 86, 22, color) }
      }
    }
    .background(
      LinearGradient(
        colors: deck.royal
          ? [Color(red: 1, green: 0.957, blue: 0.84), Color(red: 1, green: 0.945, blue: 0.81)]
          : deck == .modern
            ? [.white, .white] : [.white, Color(red: 1, green: 0.982, blue: 0.938)],
        startPoint: .top,
        endPoint: .bottomTrailing)
    )
    .clipShape(RoundedRectangle(cornerRadius: 8))
    .overlay(RoundedRectangle(cornerRadius: 8).stroke(.black.opacity(0.24), lineWidth: 0.7))
    .shadow(color: .black.opacity(0.24), radius: 2, y: 2)
    .accessibilityLabel(card.name)
  }
}

struct Cascade: View {
  @State private var start = Date()
  var body: some View {
    TimelineView(.animation) { tick in
      Canvas { context, size in
        let time = tick.date.timeIntervalSince(start)
        for i in 0..<52 {
          let age = time - Double(i) * 0.091
          guard age >= 0, age < 4, let face = context.resolveSymbol(id: i) else { continue }
          let speed = 0.29 + Double(i % 7) * 0.036
          let floor = size.height - 68
          for j in (0...7).reversed() {
            let t = age - Double(j) * 0.022
            guard t >= 0 else { continue }
            let x = size.width * (0.58 + Double(i % 4) * 0.118 - speed * t)
            let bounce = abs(cos(t * (3.4 + Double(i % 5) * 0.2))) * exp(-t * 0.74)
            let y = floor - (floor - 84) * bounce
            var draw = context
            draw.opacity = j == 0 ? 1 : (8 - Double(j)) * 0.075
            draw.translateBy(x: x, y: y)
            draw.rotate(by: .degrees(t * Double(i % 2 == 0 ? 70 : -70)))
            draw.draw(face, at: .zero)
          }
        }
      } symbols: {
        ForEach(0..<52, id: \.self) { i in
          Face(card: Card(i % 4 * 13 + 12 - i / 4)).frame(width: 86, height: 119).tag(i)
        }
      }
    }
    .allowsHitTesting(false)
  }
}

struct CardBack: View {
  @Environment(\.backDeck) private var deck
  var body: some View {
    Group {
      if let art = deck.panels {
        art[4].resizable()
      } else if deck == .modern {
        Canvas { ctx, size in
          let w = size.width
          ctx.translateBy(x: w / 2, y: size.height / 2)
          ctx.rotate(by: .degrees(45))
          for i in 1...12 {
            let r = CGFloat(i) * w / 14
            ctx.stroke(
              Path(CGRect(x: -r, y: -r, width: 2 * r, height: 2 * r)),
              with: .color(.white.opacity(0.62)), lineWidth: w / 55)
          }
        }.background(
          LinearGradient(
            colors: [.indigo, .purple, .pink], startPoint: .topLeading, endPoint: .bottomTrailing))
      } else {
        classic
      }
    }
    .clipShape(RoundedRectangle(cornerRadius: 8))
    .overlay(RoundedRectangle(cornerRadius: 8).strokeBorder(.white, lineWidth: 3))
    .shadow(color: .black.opacity(0.3), radius: 2, y: 2)
    .accessibilityElement(children: .ignore)
    .accessibilityLabel("Face-down card")
  }

  private var classic: some View {
    Canvas { ctx, size in
      let step = size.width / 7
      for row in 0...10 {
        for col in 0...7 {
          let x = CGFloat(col) * step + (row % 2 == 0 ? 0 : step / 2)
          let y = CGFloat(row) * step
          let r = step * 0.44
          var path = Path()
          path.move(to: CGPoint(x: x - r, y: y))
          path.addLine(to: CGPoint(x: x, y: y - r))
          path.addLine(to: CGPoint(x: x + r, y: y))
          path.addLine(to: CGPoint(x: x, y: y + r))
          path.closeSubpath()
          ctx.stroke(path, with: .color(.white.opacity(0.18)), lineWidth: 1)
        }
      }
    }
    .background(
      LinearGradient(
        colors: [Color(red: 0.18, green: 0.31, blue: 0.52), .ink], startPoint: .topLeading,
        endPoint: .bottomTrailing)
    )
    .overlay {
      Image(systemName: "suit.spade.fill").font(.title).foregroundStyle(Color.gold).padding(10)
        .background(Color.ink, in: Circle()).overlay(Circle().stroke(Color.gold, lineWidth: 1))
    }

  }
}

// Switch artwork edge-on so neither surface is ever seen mirrored.
private struct TurningCard: View, Animatable {
  let card: Card
  let start: CGSize
  var progress: Double
  var animatableData: Double {
    get { progress }
    set { progress = newValue }
  }
  var body: some View {
    let lift = sin(.pi * progress)
    let back = progress < 0.5
    ZStack {
      if back { CardBack() } else { Face(card: card) }
    }
    .brightness(-0.12 * lift)
    .rotation3DEffect(
      .degrees(180 * (back ? progress : progress - 1)),
      axis: (x: 0, y: 1, z: 0), perspective: 0.45
    )
    .scaleEffect(1 + 0.04 * lift)
    .shadow(color: .black.opacity(0.3 * lift), radius: 9 * lift, y: 8 * lift)
    .offset(x: start.width * (1 - progress), y: start.height * (1 - progress) - 8 * lift)
  }
}

struct CardReveal: View {
  let card: Card
  let start: CGSize
  let underneath: Card?
  @State private var started = false
  @State private var done = false
  var body: some View {
    ZStack {
      if done {
        Face(card: card)
      } else {
        if let underneath { Face(card: underneath) }
        TurningCard(card: card, start: start, progress: started ? 1 : 0)
      }
    }.onAppear {
      withAnimation(.easeInOut(duration: start.width == 0 ? 0.30 : 0.34)) {
        started = true
      } completion: {
        done = true
      }
    }
  }
}
