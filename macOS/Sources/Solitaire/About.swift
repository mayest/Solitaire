import AppKit
import SwiftUI

struct AboutSolitaire: View {
  @State private var expanded = false
  private let version: String
  private let license: String

  init() {
    #if BUNDLED_LESSONS
      let resources = Bundle.main
      version = resources.infoDictionary?["CFBundleShortVersionString"] as? String ?? "Development"
      let file = resources.url(forResource: "LICENSE", withExtension: nil)
    #else
      // SwiftPM can run the executable directly without a packaged app.
      let root = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
        .appending(path: "../../../").standardizedFileURL
      let info = try? PropertyListDecoder().decode(
        [String: String].self,
        from: Data(contentsOf: root.appending(path: "macOS/scripts/Info.plist")))
      version = info?["CFBundleShortVersionString"] ?? "Development"
      let file: URL? = root.appending(path: "LICENSE")
    #endif
    let text = file.flatMap { try? String(contentsOf: $0, encoding: .utf8) }
    license =
      text?.trimmingCharacters(in: .whitespacesAndNewlines)
      .components(separatedBy: "\n\n").map { $0.replacingOccurrences(of: "\n", with: " ") }
      .joined(separator: "\n\n") ?? "The license is available in the GitHub repository."
  }

  var body: some View {
    VStack(alignment: .leading, spacing: 14) {
      HStack(spacing: 16) {
        Image(nsImage: NSApp.applicationIconImage).resizable().frame(width: 72, height: 72)
          .accessibilityHidden(true)
        VStack(alignment: .leading, spacing: 4) {
          Text("Solitaire").font(.system(size: 31, design: .serif))
          Text("Version \(version) for macOS").fontWeight(.semibold).foregroundStyle(Color.gold)
        }
      }
      Group {
        if expanded {
          ScrollView {
            Text(license).font(.system(size: 13)).lineSpacing(2).textSelection(.enabled)
              .frame(maxWidth: .infinity, alignment: .leading).padding(12)
          }.background(.white.opacity(0.06), in: RoundedRectangle(cornerRadius: 8))
        } else {
          VStack(alignment: .leading, spacing: 6) {
            Text("© 2026 Tim Mayes")
            Text("Solitaire is distributed under the MIT License.")
            HStack(spacing: 16) {
              Link("Website", destination: URL(string: "https://mayest.github.io/Solitaire/")!)
              Link("Support", destination: URL(string: "https://mayest.github.io/Solitaire/support.html")!)
              Link("Privacy Policy", destination: URL(string: "https://mayest.github.io/Solitaire/privacy.html")!)
            }.foregroundStyle(.mint)
            Link(
              "github.com/mayest/Solitaire",
              destination: URL(string: "https://github.com/mayest/Solitaire")!
            )
            .foregroundStyle(.mint)
            Link(
              "Rate or review Tim’s Royal Solitaire on the Mac App Store",
              destination: URL(string: "https://apps.apple.com/app/id6851447066?action=write-review")!
            )
            .font(.system(size: 13)).foregroundStyle(.mint)
            .fixedSize(horizontal: false, vertical: true)
          }
        }
      }.frame(maxWidth: .infinity, minHeight: 150, maxHeight: 150, alignment: .leading)
      HStack {
        Button(expanded ? "Back to About" : "MIT License") { expanded.toggle() }
          .controlSize(.large)
        Spacer()
        Button {
          NSApp.stopModal()
        } label: {
          Text("Close").frame(minWidth: 70)
        }
        .keyboardShortcut(.defaultAction).controlSize(.large).buttonStyle(.borderedProminent).tint(
          .teal)
      }
    }.font(.system(size: 14)).padding(26).frame(width: 440)
      .background(Color.night).preferredColorScheme(.dark).focusEffectDisabled()
  }

  @MainActor static func show() {
    guard NSApp.modalWindow == nil else { return }
    let panel = AboutPanel(contentViewController: NSHostingController(rootView: AboutSolitaire()))
    panel.title = "About Solitaire"
    panel.styleMask = [.titled, .closable]
    panel.isReleasedWhenClosed = false
    panel.appearance = NSAppearance(named: .darkAqua)
    panel.center()
    NSApp.runModal(for: panel)
    panel.orderOut(nil)
  }
}

private final class AboutPanel: NSPanel {
  override func cancelOperation(_ sender: Any?) { NSApp.stopModal() }
  override func close() {
    if NSApp.modalWindow === self { NSApp.stopModal() }
    super.close()
  }
}
