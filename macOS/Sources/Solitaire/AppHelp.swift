import AppKit
import Carbon
import Rules
import SwiftUI

extension Kind {
  var helpPage: String { rawValue.lowercased().replacingOccurrences(of: " ", with: "") }
}

@MainActor enum AppHelp {
  private static var registered = false

  static func open(_ topic: String) {
    let app = Bundle.main
    guard let folder = app.object(forInfoDictionaryKey: "CFBundleHelpBookFolder") as? String,
      let url = app.resourceURL?.appendingPathComponent(folder),
      let book = Bundle(url: url), let id = book.bundleIdentifier,
      let page = book.url(forResource: topic, withExtension: "html")
    else { return failure() }

    if !registered {
      LSRegisterURL(app.bundleURL as CFURL, true)
      guard AHRegisterHelpBookWithURL(app.bundleURL as CFURL) == noErr else { return failure() }
      registered = true
    }
    if AHGotoPage(id as CFString, page.lastPathComponent as CFString, nil) != noErr {
      failure()
    }
  }

  private static func failure() {
    let alert = NSAlert()
    alert.messageText = "Solitaire Help couldn’t open."
    alert.informativeText =
      "Open the complete Solitaire app in Applications to use its bundled Help book."
    alert.runModal()
  }
}

struct HelpButton: View {
  let page: String
  let title: String
  var body: some View {
    Button {
      AppHelp.open(page)
    } label: {
      Image(systemName: "questionmark.circle").font(.title3)
    }.buttonStyle(.borderless).accessibilityLabel("Help for " + title).help("Help for " + title)
  }
}
