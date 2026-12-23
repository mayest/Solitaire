import AppKit

let folder = URL(fileURLWithPath: ".build/Solitaire.iconset")
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
for base in [16, 32, 128, 256, 512] {
  for scale in 1...2 {
    let n = base * scale
    let bitmap = NSBitmapImageRep(
      bitmapDataPlanes: nil, pixelsWide: n, pixelsHigh: n, bitsPerSample: 8, samplesPerPixel: 4,
      hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
    let c = NSGraphicsContext.current!.cgContext
    c.scaleBy(x: CGFloat(n) / 1024, y: CGFloat(n) / 1024)
    let shape = NSBezierPath(
      roundedRect: NSRect(x: 72, y: 72, width: 880, height: 880), xRadius: 196, yRadius: 196)
    NSGradient(
      starting: NSColor(red: 0.05, green: 0.48, blue: 0.41, alpha: 1),
      ending: NSColor(red: 0.02, green: 0.12, blue: 0.16, alpha: 1))!.draw(in: shape, angle: -80)
    for side in [-1, 1] {
      c.saveGState()
      c.translateBy(x: 512 + CGFloat(side) * 88, y: 512)
      c.rotate(by: CGFloat(-side) * 0.22)
      c.setShadow(
        offset: CGSize(width: 0, height: -10), blur: 28,
        color: NSColor.black.withAlphaComponent(0.35).cgColor)
      (side == 1 ? NSColor.white : NSColor(red: 1, green: 0.8, blue: 0.46, alpha: 1)).setFill()
      NSBezierPath(
        roundedRect: NSRect(x: -209, y: -292, width: 418, height: 584), xRadius: 39, yRadius: 39
      ).fill()
      c.setShadow(offset: .zero, blur: 0, color: nil)
      let s: NSString = side == 1 ? "♠" : "♥"
      let style: [NSAttributedString.Key: Any] = [
        .font: NSFont.systemFont(ofSize: 380),
        .foregroundColor: side == 1
          ? NSColor(red: 0.03, green: 0.17, blue: 0.21, alpha: 1) : NSColor.systemRed,
      ]
      let size = s.size(withAttributes: style)
      s.draw(at: NSPoint(x: -size.width / 2, y: -size.height / 2), withAttributes: style)
      c.restoreGState()
    }
    NSGraphicsContext.current = nil
    let suffix = scale == 1 ? "" : "@2x"
    try bitmap.representation(using: .png, properties: [:])!.write(
      to: folder.appendingPathComponent("icon_\(base)x\(base)\(suffix).png"))
  }
}
