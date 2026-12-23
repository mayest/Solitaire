import Rules
import SwiftUI

struct TutorialView: View {
  @ObservedObject var game: Game
  let lesson: Tutorial
  let exit: () -> Void
  @Environment(\.accessibilityReduceMotion) private var reduce
  @Environment(\.scenePhase) private var phase

  var body: some View {
    let done = game.expected == nil
    VStack(spacing: 0) {
      HStack(spacing: 14) {
        Image(systemName: "graduationcap.fill").foregroundStyle(Color.gold).font(.title)
        VStack(alignment: .leading, spacing: 2) {
          Text(game.kind.rawValue).font(.system(size: 23, design: .serif))
          Text(
            "TUTORIAL   ·   DEAL #\(String(lesson.deal))"
              + (game.kind == .spider ? "   ·   1 SUIT" : "")
          ).font(.caption.bold()).tracking(1).foregroundStyle(Color.gold)
        }
        Spacer()
        HelpButton(page: "tutorials", title: "Tutorials")
        Button("Start Over") {
          game.autoplay = false
          game.seek(0)
        }
        Button("Exit Tutorial", action: exit).keyboardShortcut(.cancelAction).controlSize(.large)
      }.padding(.horizontal, 26).padding(.vertical, 12).background(Color.night)
      Table(game: game).padding(.horizontal, 24).padding(.vertical, 14)
      VStack(alignment: .leading, spacing: 8) {
        if done {
          Label("Lesson complete", systemImage: "checkmark.circle.fill").font(.title2)
            .foregroundStyle(Color.gold)
          Text(lesson.summary.inputText)
          Text("Your original game is waiting for you.").foregroundStyle(.secondary)
        } else {
          let step = lesson.steps[game.step]
          HStack {
            Text("STEP \(game.step+1) OF \(lesson.steps.count)").font(.caption.bold()).tracking(1)
              .foregroundStyle(Color.gold)
            Text(step.title).font(.system(size: 20, design: .serif))
            Spacer()
            if game.step == 0 { Text("Practice only · No stats").foregroundStyle(.secondary) }
          }
          Text(step.action.inputText).font(.system(size: 16, weight: .semibold)).foregroundStyle(
            Color.gold)
          Text(
            game.message.isEmpty
              ? (game.step == 0 ? lesson.goal.inputText + " " : "") + step.why.inputText
              : game.message.inputText
          )
          .font(.system(size: 14)).foregroundStyle(.white.opacity(0.89)).fixedSize(
            horizontal: false, vertical: true
          ).frame(minHeight: 36, alignment: .topLeading)
        }
        HStack(spacing: 12) {
          Button {
            game.autoplay = false
            game.seek(game.step - 1)
          } label: {
            Label("Previous", systemImage: "chevron.left")
          }
          .disabled(game.step == 0)
          ProgressView(value: Double(game.step), total: Double(lesson.steps.count)).tint(Color.gold)
          if done {
            Button("Return to Game", action: exit).buttonStyle(.borderedProminent).tint(.teal)
          } else {
            Button {
              game.message = ""
              game.autoplay.toggle()
              game.demonstrating = false
            } label: {
              Label(
                game.autoplay ? "Pause" : "Auto Play",
                systemImage: game.autoplay ? "pause.fill" : "play.fill")
            }
            Button {
              game.autoplay = false
              game.message = ""
              game.demonstrating = true
            } label: {
              Label("Show Me", systemImage: "hand.point.up.left.fill")
            }
            .buttonStyle(.borderedProminent).tint(.teal).disabled(game.demonstrating)
            Button("Next") {
              game.autoplay = false
              game.seek(game.step + 1)
            }.disabled(game.demonstrating)
          }
        }.controlSize(.large)
      }.padding(.horizontal, 26).padding(.vertical, 14).background(Color.night)
    }
    .background(
      RadialGradient(colors: [.tealFelt, .night], center: .center, startRadius: 40, endRadius: 850)
    )
    .preferredColorScheme(.dark).focusEffectDisabled()
    #if os(macOS)
      .frame(minWidth: 850, minHeight: 650)
    #endif
    .onChange(of: phase) {
      if phase != .active {
        game.autoplay = false
        game.demonstrating = false
      }
    }
    .task(id: Playback(index: game.step, auto: game.autoplay, show: game.demonstrating)) {
      guard !done else { return }
      do {
        if game.demonstrating {
          try await Task.sleep(for: .milliseconds(reduce ? 300 : 1050))
          try Task.checkCancellation()
          game.seek(game.step + 1)
        } else if game.autoplay {
          try await Task.sleep(for: .seconds(game.step == 0 ? 9 : 6))
          try Task.checkCancellation()
          game.message = ""
          game.demonstrating = true
        }
      } catch {}
    }
  }
  private struct Playback: Equatable {
    let index: Int
    let auto, show: Bool
  }
}

/// The demonstration is only a drawing. Commit the next validated frame after the flight.
struct LessonFlight: View {
  let start, end: CGPoint
  let cards: [Card]
  let width, step: CGFloat
  @State private var progress: CGFloat = 0
  var body: some View {
    ZStack(alignment: .topLeading) {
      Path { path in
        path.move(to: start)
        path.addLine(to: end)
      }.stroke(Color.gold, style: StrokeStyle(lineWidth: 3, dash: [6, 6]))
      ForEach(cards.indices, id: \.self) { i in
        Face(card: cards[i], strip: i == cards.count - 1 ? nil : step)
          .frame(width: width, height: width * 1.38)
          .overlay(RoundedRectangle(cornerRadius: 8).stroke(Color.gold, lineWidth: 2))
          .scaleEffect(start == end ? 1 + 0.1 * progress : 1.02)
          .opacity(start == end ? 1 - progress : 1)
          .position(
            x: start.x + (end.x - start.x) * progress,
            y: start.y + (end.y - start.y) * progress + CGFloat(i) * step)
      }
      if start != end {
        Image(systemName: "arrow.right.circle.fill").font(.title).foregroundStyle(
          Color.night, Color.gold
        )
        .rotationEffect(.radians(atan2(end.y - start.y, end.x - start.x)))
        .position(x: (start.x + end.x) / 2, y: (start.y + end.y) / 2)
      }
    }.allowsHitTesting(false).accessibilityHidden(true)
      .onAppear { withAnimation(.easeInOut(duration: 0.85)) { progress = 1 } }
  }
}
