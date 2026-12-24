import AppKit

let source = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
  .appendingPathComponent("Royal-Siam-KQ.png")
let data = try Data(contentsOf: source)
guard let image = NSImage(data: data), let rep = image.representations.first,
  rep.pixelsWide == 1024, rep.pixelsHigh == 1024
else { fatalError("Expected the 1024 × 1024 Royal Siam icon") }

let folder = URL(fileURLWithPath: ".build/Solitaire.iconset")
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
for base in [16, 32, 128, 256, 512] {
  for scale in 1...2 {
    let n = base * scale
    let suffix = scale == 1 ? "" : "@2x"
    let url = folder.appendingPathComponent("icon_\(base)x\(base)\(suffix).png")
    if n == 1024 {
      try data.write(to: url)
      continue
    }
    let bitmap = NSBitmapImageRep(
      bitmapDataPlanes: nil, pixelsWide: n, pixelsHigh: n, bitsPerSample: 8, samplesPerPixel: 4,
      hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
    NSGraphicsContext.current!.cgContext.interpolationQuality = .high
    image.draw(in: NSRect(x: 0, y: 0, width: n, height: n))
    NSGraphicsContext.current = nil
    try bitmap.representation(using: .png, properties: [:])!.write(to: url)
  }
}
