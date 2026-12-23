import Foundation
import Rules

// Preserve direct drops. For near misses, measure against the visible outline,
// never the long invisible hit area below a tableau column.
enum DropTarget {
  static func resolve(
    pointer: CGPoint, translation: CGSize, lead: CGPoint, width: CGFloat,
    source: Place, direct: Place?, places: [Place],
    frame: (Place) -> CGRect, legal: (Place) -> Bool
  ) -> Place? {
    if let direct, direct != source, legal(direct) { return direct }
    guard hypot(translation.width, translation.height) >= width * 0.25 else { return nil }
    let center = CGPoint(x: lead.x + translation.width, y: lead.y + translation.height)
    var best: (place: Place, distance: CGFloat, centerDistance: CGFloat)?
    for place in places where place != source && legal(place) {
      let rect = frame(place)
      let dx = max(0, abs(pointer.x - rect.midX) - rect.width / 2)
      let dy = max(0, abs(pointer.y - rect.midY) - rect.height / 2)
      let distance = hypot(dx, dy)
      let radius = rect.contains(center) ? min(width * 0.40, 44) : min(width * 0.25, 28)
      guard distance <= radius else { continue }
      let centerDistance = hypot(center.x - rect.midX, center.y - rect.midY)
      if let best, (best.distance, best.centerDistance) <= (distance, centerDistance) { continue }
      best = (place, distance, centerDistance)
    }
    return best?.place
  }
}

extension Game {
  func accepts(_ pick: Pick, at destination: Place) -> Bool {
    let move = Move(pick.place, pick.n, destination)
    if let expected, move != expected {
      guard kind == .pyramid, move == Move(expected.to, 1, expected.from) else { return false }
    }
    return board.allows(move)
  }
}
