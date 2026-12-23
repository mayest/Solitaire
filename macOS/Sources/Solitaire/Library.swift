import Rules
import SwiftUI

extension Kind {
  var level: String {
    switch self {
    case .freeCell: return "Intermediate"
    case .klondike, .pyramid: return "Easy to medium"
    case .spider: return "Easy to hard"
    case .triPeaks, .golf: return "Easy"
    case .yukon: return "Intermediate"
    case .fortyThieves: return "Hard"
    }
  }
  var felt: Color {
    switch self {
    case .freeCell: return .tealFelt
    case .klondike: return Color(red: 0.14, green: 0.27, blue: 0.52)
    case .spider: return Color(red: 0.46, green: 0.15, blue: 0.25)
    case .pyramid: return Color(red: 0.53, green: 0.32, blue: 0.16)
    case .yukon: return Color(red: 0.13, green: 0.36, blue: 0.46)
    case .fortyThieves: return Color(red: 0.44, green: 0.21, blue: 0.39)
    case .golf: return Color(red: 0.21, green: 0.40, blue: 0.18)
    case .triPeaks: return Color(red: 0.27, green: 0.22, blue: 0.53)
    }
  }
}

#if os(macOS)
struct GameLibrary: View {
  @ObservedObject var game: Game
  @State private var teaching = false
  @State private var hovered: Kind?
  var body: some View {
    VStack(spacing: 14) {
      HStack {
        Text(teaching ? "Choose a Tutorial" : "Game Library").font(
          .system(size: 29, design: .serif))
        Spacer()
        HelpButton(
          page: teaching ? "tutorials" : "library", title: teaching ? "Tutorials" : "Game Library")
        Button {
          teaching.toggle()
        } label: {
          Label(
            teaching ? "Back to Games" : "Show Me How to Play",
            systemImage: teaching ? "arrow.left" : "graduationcap")
        }.controlSize(.large).focusable(false)
        Button {
          game.library = false
        } label: {
          Image(systemName: "xmark.circle.fill").font(.title2).foregroundStyle(.secondary)
        }.buttonStyle(.plain).focusable(false).accessibilityLabel("Close").keyboardShortcut(
          .cancelAction)
      }
      HStack(spacing: 14) {
        tile(.freeCell)
        tile(.klondike)
        tile(.spider)
        tile(.pyramid)
      }
      HStack(spacing: 14) {
        tile(.triPeaks)
        tile(.yukon)
        tile(.fortyThieves)
        tile(.golf)
      }
    }.padding(24).background(Color.night).preferredColorScheme(.dark).focusEffectDisabled()
  }
  private func tile(_ kind: Kind) -> some View {
    let rows = game.history(for: kind)
    let rate =
      rows.isEmpty
      ? "No results"
      : String(format: "%.1f%% wins", 100 * Double(rows.filter(\.won).count) / Double(rows.count))
    let number = (Kind.allCases.firstIndex(of: kind) ?? 0) + 1
    return Button {
      game.library = false
      if teaching { game.teach(kind) } else { game.switchTo(kind) }
    } label: {
      VStack(alignment: .leading, spacing: 0) {
        MiniTable(kind: kind).frame(width: 188, height: 88)
          .background(
            LinearGradient(
              colors: [kind.felt, kind.felt.opacity(0.50)], startPoint: .topLeading,
              endPoint: .bottomTrailing))
        VStack(alignment: .leading, spacing: 6) {
          HStack {
            Text(kind.rawValue).font(.system(size: 18, weight: .medium, design: .serif))
            Spacer()
            Text(teaching ? "▷" : "⌘\(number)").font(.caption).foregroundStyle(.secondary)
          }
          Text(teaching ? "Start tutorial" : game.status(for: kind)).foregroundStyle(Color.gold)
            .font(.callout)
          HStack {
            Text(kind.level)
            Spacer()
            Text(teaching ? "Practice" : rate)
          }.lineLimit(1).minimumScaleFactor(0.8).font(.caption).foregroundStyle(.white.opacity(0.8))
        }.padding(12)
      }.frame(width: 188).background(.white.opacity(hovered == kind ? 0.14 : 0.065))
        .clipShape(RoundedRectangle(cornerRadius: 14))
        .overlay(
          RoundedRectangle(cornerRadius: 14).stroke(
            game.kind == kind ? Color.gold : .white.opacity(hovered == kind ? 0.6 : 0.14),
            lineWidth: 1.5)
        )
        .contentShape(Rectangle())
    }.buttonStyle(.plain).onHover { hovered = $0 ? kind : nil }
  }
}

#endif

struct MiniTable: View {
  let kind: Kind
  var body: some View {
    Canvas { ctx, size in
      ctx.scaleBy(x: size.width / 228, y: size.height / 106)
      func mini(
        _ x: Double, _ y: Double, _ w: Double, _ index: Int, _ back: Bool = false,
        covered: Bool = false
      ) {
        let rect = CGRect(x: x - w / 2, y: y, width: w, height: w * 1.38)
        let path = Path(roundedRect: rect, cornerRadius: 2)
        ctx.fill(path, with: .color(back ? .ink : .white))
        ctx.stroke(
          path, with: .color(back ? .white.opacity(0.72) : .black.opacity(0.35)), lineWidth: 0.7)
        if back {
          ctx.stroke(
            Path(roundedRect: rect.insetBy(dx: 2, dy: 2), cornerRadius: 1),
            with: .color(.gold.opacity(0.62)), lineWidth: 0.6)
        } else {
          let card = Card((index * 17 + 2) % 52)
          ctx.draw(
            Text(card.symbol).font(.system(size: covered ? 8 : w * 0.61)).foregroundStyle(
              card.red ? Color.ruby : .ink), at: CGPoint(x: x, y: y + (covered ? 4.5 : w * 0.65)))
        }
      }
      if kind.isPeaks {
        let b = Peaks(deal: 1, pyramid: kind == .pyramid)
        let w: Double = b.pyramid ? 19 : 18
        for (i, s) in b.slots.enumerated() {
          let x = 114 + Double(s.x - (b.pyramid ? 6 : 9)) * (w + 2) / 2
          mini(
            x, 12 + Double(s.row) * (b.pyramid ? 9 : 18), w, i, !b.pyramid && !b.exposed(i),
            covered: !b.exposed(i))
        }
      } else {
        let count = kind == .spider || kind == .fortyThieves ? 10 : (kind == .freeCell ? 8 : 7)
        let w = 196.0 / Double(count) - 3
        for i in 0..<count {
          let x = 114 + (Double(i) - Double(count - 1) / 2) * (w + 3)
          let depth: Int
          switch kind {
          case .yukon: depth = i == 0 ? 0 : i + 4
          case .fortyThieves: depth = 3
          case .golf: depth = 4
          case .klondike: depth = i
          default: depth = i < 4 ? 5 : 4
          }
          let hidden = kind == .yukon ? i : (kind == .klondike || kind == .spider ? depth : 0)
          for j in 0...depth {
            mini(
              x, (kind == .fortyThieves ? 24 : 13) + Double(j) * (kind == .yukon ? 5.8 : 9), w,
              i + j * 2, j < hidden,
              covered: j < depth)
          }
        }
      }
    }.accessibilityHidden(true)
  }
}
