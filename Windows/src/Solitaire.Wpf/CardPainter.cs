using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Solitaire.Core;

namespace Solitaire.Wpf;

// All surfaces use the same 100 × 138 drawing space, independent of game geometry.
internal static class CardPainter
{
    static readonly Brush Ink = TableSurface.Brush("#13253A"), Ruby = TableSurface.Brush("#C91D38"),
        Gold = TableSurface.Brush("#FFD180"), Trim = TableSurface.Brush("#C47D1A");
    static readonly Rect Face = new(0,0,100,138);
    static readonly Brush Ivory = Gradient("#FFF4D6","#FFF1CF");
    static readonly Brush Paper = Gradient("#FFFFFF","#FFFAEF");
    static readonly Brush Blue = Gradient("#2E4F85","#13253A");
    static readonly Brush Violet = Gradient("#5856D6","#AF52DE","#FF2D55");
    static readonly Typeface Serif = new("Georgia Bold"), Regular = new("Segoe UI Semibold"),
        Heavy = new("Segoe UI Black"), Thai = new("Leelawadee UI Bold"), Symbols = new("Segoe UI Symbol");

    static Brush Gradient(params string[] colors)
    {
        var b = new LinearGradientBrush { StartPoint = new(0,0), EndPoint = new(1,1) };
        for (int i = 0; i < colors.Length; i++)
            b.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(colors[i]), (double)i / (colors.Length-1)));
        b.Freeze();
        return b;
    }

    static void Label(DrawingContext d, double dpi, string label, double x, double y, double size, Brush ink, Typeface type)
    {
        var f = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, type, size, ink, dpi);
        d.DrawText(f, new(x - f.Width / 2, y - f.Height / 2));
    }

    internal static void Draw(DrawingContext d, Visual visual, CardDesigns designs, int id, Rect r, bool back = false,
        bool strip = false, double step = 0, bool compact = false)
    {
        double dpi = VisualTreeHelper.GetDpi(visual).PixelsPerDip;
        d.DrawRoundedRectangle(TableSurface.Brush("#33000000"), null, new(r.X,r.Y+2,r.Width,r.Height),8,8);
        d.PushTransform(new TranslateTransform(r.X,r.Y));
        d.PushTransform(new ScaleTransform(r.Width / 100,r.Height / 138));
        d.PushClip(new RectangleGeometry(Face,8,8));
        if (back) Back(d, designs, dpi);
        else Front(d, designs.Current, new Card(id), dpi, strip, step * 100 / r.Width, compact);
        d.Pop();
        d.DrawRoundedRectangle(null, new Pen(TableSurface.Brush("#44000000"),.7), Face,8,8);
        d.Pop();
        d.Pop();
    }

    static void Back(DrawingContext d, CardDesigns designs, double dpi)
    {
        var deck = designs.Current.Backs;
        if (deck.Illustrated) d.DrawImage(deck.Panel(4), Face);
        else if (deck == Deck.Modern)
        {
            d.DrawRectangle(Violet,null,Face);
            d.PushTransform(new RotateTransform(45,50,69));
            var pen = new Pen(TableSurface.Brush("#9EFFFFFF"),100.0/55);
            for (int i = 1; i <= 12; i++)
            {
                double radius = i * 100.0 / 14;
                d.DrawRectangle(null,pen,new(50-radius,69-radius,2*radius,2*radius));
            }
            d.Pop();
        }
        else
        {
            d.DrawRectangle(Blue,null,Face);
            var pen = new Pen(TableSurface.Brush("#44FFFFFF"),.7);
            for (int row = 0; row < 11; row++)
                for (int col = 0; col < 8; col++)
                {
                    double x = col * 100.0 / 7 + (row % 2) * 100.0 / 14, y = row * 100.0 / 7, a = 6.2;
                    var g = new StreamGeometry();
                    using (var ctx = g.Open())
                    {
                        ctx.BeginFigure(new(x-a,y),false,true);
                        ctx.LineTo(new(x,y-a),true,false);
                        ctx.LineTo(new(x+a,y),true,false);
                        ctx.LineTo(new(x,y+a),true,false);
                    }
                    d.DrawGeometry(null,pen,g);
                }
            d.DrawEllipse(Ink,new Pen(Gold,1),new(50,69),24,24);
            Label(d,dpi,"♠",50,68,32,Gold,Symbols);
        }
        d.DrawRoundedRectangle(null,new Pen(Brushes.White,3),new(1.5,1.5,97,135),7,7);
    }

    static void Front(DrawingContext d, Design selection, Card c, double dpi, bool strip, double step, bool compact)
    {
        var deck = selection.Faces;
        bool modern = deck == Deck.Modern, royal = deck.Illustrated;
        bool thai = deck == Deck.Siam && selection.Thai && c.Rank is >= 2 and <= 10;
        string rank = selection.Rank(c);
        var ink = c.Red ? Ruby : deck == Deck.Classic ? Ink : Brushes.Black;
        var font = thai ? Thai : royal ? Serif : modern ? Heavy : Regular;
        d.DrawRectangle(royal ? Ivory : modern ? Brushes.White : Paper,null,Face);

        void Pip(double x, double y, double size) => Label(d,dpi,c.Symbol,x,y,size,ink,Symbols);
        void Corner()
        {
            Label(d,dpi,rank,modern || thai || c.Rank == 10 ? 19 : 16,14,modern ? (c.Rank == 10 ? 23 : 26) : c.Rank == 10 ? 20 : 23,ink,font);
            Pip(c.Rank == 10 ? 48 : modern || thai ? 43 : 38,14,modern ? 24 : 21);
        }
        if (strip)
        {
            if (compact) Label(d,dpi,rank+c.Symbol,50,step/2,step*.88,ink,font);
            else
            {
                double s = Math.Min(1, step / 27);
                d.PushTransform(new ScaleTransform(s,s));
                Corner();
                d.Pop();
            }
            return;
        }
        for (int i = 0; i < 2; i++)
        {
            if (i == 1) d.PushTransform(new RotateTransform(180,50,69));
            Corner();
            if (royal) Label(d,dpi,"— ✦ —",76,15,9,Trim,Regular);
            if (i == 1) d.Pop();
        }
        if (modern)
        {
            Label(d,dpi,rank,50,54,48,ink,Heavy);
            Pip(50,91,28);
            return;
        }
        if (royal)
        {
            var rule = new Pen(Trim,.8);
            d.DrawRoundedRectangle(null,rule,new(3,3,94,132),6,6);
            if (c.Rank > 10)
            {
                var portrait = new Rect(21,24,58,90);
                d.DrawImage(deck.Panel(13-c.Rank),portrait);
                d.DrawRectangle(null,rule,portrait);
                return;
            }
            if (c.Rank == 1) { d.DrawImage(deck.Panel(3),new(17,27,66,84)); return; }
            if (c.Rank is 2 or 4 or 6)
                d.DrawImage(deck.Panel(3),c.Rank == 4 && deck == Deck.Siam ? new(31,43,38,52) : new(38,52,24,34));
        }
        if (c.Rank == 1)
        {
            Pip(50,68,70);
            Label(d,dpi,"✦",50,69,17,Gold,Symbols);
        }
        else if (c.Rank > 10)
        {
            d.DrawRoundedRectangle(TableSurface.Brush(c.Red ? "#18C91D38" : "#1813253A"),null,new(17,30,66,78),7,7);
            d.DrawRoundedRectangle(null,new Pen(TableSurface.Brush("#E6AC7A"),.7),new(20,33,60,72),5,5);
            Label(d,dpi,new[] { "♞","♛","♚" }[c.Rank-11],50,62,53,ink,Regular);
            Label(d,dpi,"✦   "+c.Symbol+"   ✦",50,92,13,ink,Symbols);
        }
        else
        {
            double[] rows = c.Rank < 6 ? [41,97] : c.Rank < 9 ? [39,69,99] : [36,58,80,102];
            foreach (double y in rows)
                foreach (double x in c.Rank < 4 ? new double[] { 50 } : new double[] { 28,72 })
                    Pip(x,y,c.Rank < 6 ? 29 : 23);
            if (c.Rank is 3 or 5 or 9) Pip(50,69,23);
            if (c.Rank is 7 or 8 or 10) Pip(50,52,22);
            if (c.Rank is 8 or 10) Pip(50,86,22);
        }
    }
}
