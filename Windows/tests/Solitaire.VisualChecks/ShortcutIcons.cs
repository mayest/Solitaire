using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Solitaire.Wpf;

sealed partial class VisualChecks
{
    // Packaging only. The running app always uses its embedded Royal Siam icon.
    static void ExportIcons(string folder)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];
        foreach (var deck in Deck.BuiltIn.Where(d => d.Illustrated && d != Deck.Siam))
        {
            var path = Path.Combine(folder, deck.Title + ".ico");
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)sizes.Length);
            // ICO directory entries are 16 bytes each. A dimension of zero means 256.
            int offset = 6 + sizes.Length * 16;
            var frames = new List<byte[]>();
            foreach (int size in sizes)
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(DrawCourt(deck, size)));
                using var stream = new MemoryStream();
                encoder.Save(stream);
                var bytes = stream.ToArray();
                frames.Add(bytes);
                writer.Write((byte)(size % 256));
                writer.Write((byte)(size % 256));
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(bytes.Length);
                writer.Write(offset);
                offset += bytes.Length;
            }
            foreach (var frame in frames) writer.Write(frame);
        }
        var files = Directory.GetFiles(folder, "*.ico");
        Check(files.Length == 13, "Expected twelve courts and Original Solitaire");
        foreach (var path in files)
        {
            using var input = File.OpenRead(path);
            var icon = new IconBitmapDecoder(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            Check(icon.Frames.All(f => f.PixelWidth == f.PixelHeight), path);
            if (Path.GetFileName(path) != "Original Solitaire.ico")
                Check(icon.Frames.Select(f => f.PixelWidth).Order().SequenceEqual(sizes), path);
        }
        Console.WriteLine("Validated 13 Windows shortcut icons.");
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
