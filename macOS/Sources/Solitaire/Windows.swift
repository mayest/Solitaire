import Rules
import SwiftUI

struct Stats: View {
  @ObservedObject var game: Game
  @State private var selection: Kind?
  @State private var confirming: Kind?
  @State private var failed = false
  @State private var suitFilter: SpiderSuits?
  var body: some View {
    let shown = selection ?? game.kind
    let history = game.history(for: shown)
    let rows = history.filter {
      shown != .spider || suitFilter == nil || $0.suits == suitFilter
    }
    let wins = rows.filter(\.won)
    let streak = rows.reversed().prefix { $0.won == rows.last?.won }.count
    let best = rows.split { !$0.won }.map(\.count).max() ?? 0
    VStack(alignment: .leading, spacing: 16) {
      HStack {
        HelpButton(page: "statistics", title: "Statistics")
        Text("Statistics").font(.system(size: 28, design: .serif))
        Spacer()
        Picker("Game", selection: Binding(get: { shown }, set: { selection = $0 })) {
          ForEach(Kind.allCases, id: \.self) { Text($0.rawValue).tag($0) }
        }.labelsHidden().pickerStyle(.menu).frame(width: 190)
      }.onChange(of: game.kind) { selection = nil }.onAppear { selection = nil }
      if shown == .spider {
        Picker("Spider results", selection: $suitFilter) {
          Text("All").tag(SpiderSuits?.none)
          ForEach(SpiderSuits.allCases, id: \.self) { Text($0.label).tag(Optional($0)) }
        }.pickerStyle(.segmented)
      }
      HStack {
        metric("Wins", String(wins.count))
        metric("Losses", String(rows.count - wins.count))
        metric(
          "Win rate",
          rows.isEmpty
            ? "—" : String(format: "%.1f%%", 100 * Double(wins.count) / Double(rows.count)))
        metric("Current streak", rows.isEmpty ? "—" : "\(streak) " + (rows.last!.won ? "W" : "L"))
        metric("Best streak", "\(best) W")
      }
      HStack {
        metric("Fastest win", wins.map(\.seconds).min().map(duration) ?? "—")
        metric(
          "Average win",
          wins.isEmpty ? "—" : duration(wins.map(\.seconds).reduce(0, +) / wins.count))
        metric("Fewest moves", wins.map(\.moves).min().map(String.init) ?? "—")
        metric("Total time", duration(rows.map(\.seconds).reduce(0, +)))
      }
      TableViewHistory(rows: Array(rows.reversed()))
      HStack {
        Text("\(rows.count) \(rows.count == 1 ? "result" : "results")").foregroundStyle(.secondary)
        Spacer()
        Button(shown == .spider ? "Clear All Spider History…" : "Clear \(shown.rawValue) History…")
        { confirming = shown }
        .disabled(history.isEmpty)
      }
    }.padding(20).frame(minWidth: 630, minHeight: 410)
      .alert(
        "Clear \(confirming?.rawValue ?? "") history and statistics?",
        isPresented: Binding(get: { confirming != nil }, set: { if !$0 { confirming = nil } }),
        presenting: confirming
      ) { target in
        Button("Cancel", role: .cancel) {}
        Button("Clear History", role: .destructive) {
          do { try game.clearHistory(for: target) } catch { failed = true }
        }
      } message: { target in
        let count = game.history(for: target).count
        let scope = target == .spider ? " across all Spider suit counts" : ""
        Text(
          "This permanently deletes \(count) finished \(target.rawValue) \(count == 1 ? "result" : "results")\(scope). Your current deal and all other games will stay unchanged."
        )
      }
      .alert("Couldn’t save the change. Your history is unchanged.", isPresented: $failed) {
        Button("OK") {}
      }
  }
  func metric(_ title: String, _ value: String) -> some View {
    VStack(alignment: .leading, spacing: 4) {
      Text(title).foregroundStyle(.secondary).font(.caption)
      Text(value).font(.title2).monospacedDigit()
    }.frame(maxWidth: .infinity, alignment: .leading)
  }
}

private struct TableViewHistory: View {
  let rows: [ResultRow]
  var body: some View {
    SwiftUI.Table(rows) {
      TableColumn("Finished") { Text($0.date.formatted(date: .numeric, time: .shortened)) }.width(
        min: 142)
      TableColumn("Deal") { row in
        VStack(alignment: .leading) {
          Text(String(row.deal))
          if let suits = row.suits { Text(suits.label).font(.caption).foregroundStyle(.secondary) }
        }
      }
      TableColumn("Result") {
        Text($0.won ? "Won" : "Lost").foregroundStyle($0.won ? Color.green : .secondary)
      }
      TableColumn("Time") { Text(duration($0.seconds)) }
      TableColumn("Moves") { Text(String($0.moves)) }
      TableColumn("Hints") { Text(String($0.hints)) }
      TableColumn("Undos") { Text(String($0.undos)) }
    }.overlay {
      if rows.isEmpty { Text("Finished games will appear here.").foregroundStyle(.secondary) }
    }
  }
}
