using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Solitaire.Wpf;

internal sealed record IconChoice(string Key, string Title)
{
    internal static readonly IconChoice[] All =
    [
        .. Deck.BuiltIn.Where(d => d.Illustrated).Select(d => new IconChoice(d.Key, d.Title)),
        new("original", "Original Solitaire"),
        new("match", "Match current card design")
    ];

    internal static string Resolve(Design design) => design.AppIcon == "match"
        ? design.Faces.Illustrated ? design.Faces.Key : "original"
        : design.AppIcon;
}

internal static class AppIcons
{
    // All requests run on the WPF dispatcher. Cache only final pixels, never sheet crops.
    static readonly Dictionary<(string, int), BitmapSource> cache = new();

    internal static BitmapSource Get(string key, int size)
    {
        if (cache.TryGetValue((key, size), out var icon)) return icon;
        if (key is "siam" or "original")
        {
            var file = key == "siam" ? "Solitaire" : "Original";
            var uri = new Uri($"pack://application:,,,/Solitaire;component/{file}.ico");
            var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            icon = decoder.Frames.OrderBy(f => f.PixelWidth < size).ThenBy(f => Math.Abs(f.PixelWidth - size)).First();
        }
        else
        {
            var deck = Deck.BuiltIn.Single(d => d.Key == key && d.Illustrated);
            icon = DrawCourt(deck, size);
        }
        icon.Freeze();
        return cache[(key, size)] = icon;
    }

    static BitmapSource DrawCourt(Deck deck, int size)
    {
        var tile = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(tile, BitmapScalingMode.HighQuality);
        using (var dc = tile.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(size / 256.0, size / 256.0));
            var teal = new LinearGradientBrush(Color.FromRgb(17, 132, 116), Color.FromRgb(3, 35, 47), 77);
            dc.DrawRoundedRectangle(teal, null, new Rect(18, 18, 220, 220), 49, 49);
            Card(dc, deck.Panel(0), true);
            Card(dc, deck.Panel(1), false);
            dc.Pop();
        }
        var result = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        result.Render(tile);
        return result;
    }

    // Coordinates in the approved 256px tile. Rotate about each card's centre.
    static void Card(DrawingContext dc, BitmapSource portrait, bool king)
    {
        dc.PushTransform(new TranslateTransform(king ? 93 : 163, 128));
        dc.PushTransform(new RotateTransform(king ? -12 : 12));
        dc.PushTransform(new TranslateTransform(-52, -75));
        for (int i = 5; i >= 1; i--)
            dc.DrawRoundedRectangle(TableSurface.Brush("#19000000"), null,
                new Rect(-i, 4-i, 104+2*i, 150+2*i), 9+i, 9+i);
        var gold = new Pen(TableSurface.Brush("#BC761B"), 1);
        dc.DrawRoundedRectangle(TableSurface.Brush("#FFFAEB"), gold, new Rect(0,0,104,150), 9,9);
        dc.DrawRoundedRectangle(null, gold, new Rect(4,4,96,142), 6,6);
        var art = new Rect(33,6,65,138);
        dc.PushClip(new RectangleGeometry(art,4,4));
        if (king) dc.PushTransform(new ScaleTransform(-1, 1, 65.5, 0));
        double width = portrait.PixelWidth * art.Height / portrait.PixelHeight;
        dc.DrawImage(portrait, new Rect(65.5-width/2,6,width,art.Height));
        if (king) dc.Pop();
        dc.Pop();
        dc.DrawRoundedRectangle(null, gold, art,4,4);
        var ink = TableSurface.Brush(king ? "#042C39" : "#CA0626");
        void Label(string text, string font, double top, double em)
        {
            var label = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily(font), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                em, ink, 1);
            dc.DrawText(label, new Point(19-label.Width/2, top));
        }
        Label(king ? "K" : "Q", "Georgia", 7, 24);
        Label(king ? "♠" : "♥", "Segoe UI Symbol", 31, 24);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }
}
