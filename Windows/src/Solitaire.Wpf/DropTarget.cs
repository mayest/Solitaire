using System.Windows;
using Solitaire.Core;

namespace Solitaire.Wpf;

internal static class DropTarget
{
    // All coordinates are local to the table, in device-independent units.
    internal static Place? Resolve(Point pointer, Vector translation, Rect lead, Place source,
        Place? direct, IEnumerable<Place> places, Func<Place, Rect> frame, Func<Place, bool> legal)
    {
        if (direct is Place hit && hit != source && legal(hit)) return hit;
        if (translation.Length < lead.Width * .25) return null;

        var center = new Point(lead.X + lead.Width / 2, lead.Y + lead.Height / 2) + translation;
        Place? best = null;
        var score = (double.PositiveInfinity, double.PositiveInfinity);
        foreach (var place in places)
        {
            if (place == source || !legal(place)) continue;
            var rect = frame(place);
            var midpoint = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
            var delta = pointer - midpoint;
            double distance = new Vector(Math.Max(0, Math.Abs(delta.X) - rect.Width / 2),
                Math.Max(0, Math.Abs(delta.Y) - rect.Height / 2)).Length;
            bool inside = center.X >= rect.Left && center.X < rect.Right &&
                          center.Y >= rect.Top && center.Y < rect.Bottom;
            double radius = inside ? Math.Min(lead.Width * .40, 44) : Math.Min(lead.Width * .25, 28);
            var candidate = (distance, (center - midpoint).Length);
            if (distance > radius || candidate.CompareTo(score) >= 0) continue;
            best = place;
            score = candidate;
        }
        return best;
    }
}
