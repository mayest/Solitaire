using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Solitaire.Core;
namespace Solitaire.Wpf;

public sealed class TableSurface : FrameworkElement
{
    public MainWindow Host = null!; public (Place Place, int Count)? Selected; public Place? HintTarget; public Move? HintMove;
    internal TutorialView? TutorialView { get; init; }
    internal Board Board => TutorialView?.Practice.Board ?? Host.Session.Board;
    internal bool Cleared => TutorialView == null && Host.Session.Cleared;
    internal bool InputBlocked => TutorialView is { } view ? view.Demonstrating || view.Practice.Expected == null : Host.Blocked;
    record Tile(Place Place, int Index, int Id, Rect Rect, bool Back, bool Strip, double Step);
    readonly List<Tile> tiles = []; readonly Dictionary<Place, Rect> targets = [], outlines = [];
    (Place Place, int Count)? pressed; Point start, current; bool dragging; int clicks; double cw, ch;
    static readonly Brush Gold = Brush("#FFD180"), Ink = Brush("#13253A");
    public static Brush Brush(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;
    public TableSurface()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        Focusable = true;
        ClipToBounds = true;
        Unloaded += (_, _) => StopEffects();
        MouseLeftButtonDown += Down;
        MouseMove += MovePointer;
        MouseLeftButtonUp += Up;
        LostMouseCapture += (_, _) => { pressed = null; dragging = false; InvalidateVisual(); };
    }
    public void Clear()
    {
        lastClicked = null;
        StopEffects();
        Selected = null;
        HintTarget = null;
        HintMove = null;
        pressed = null;
        dragging = false;
        ReleaseMouseCapture();
        InvalidateVisual();
    }
    void Text(DrawingContext d, string text, double x, double y, double size, Brush brush, bool serif = false, bool center = false)
    {
        var f = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(new FontFamily(serif ? "Georgia" : "Segoe UI"), FontStyles.Normal, serif ? FontWeights.Normal : FontWeights.SemiBold, FontStretches.Normal), size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        d.DrawText(f, new Point(center ? x - f.Width / 2 : x, y));
    }
    protected override void OnRender(DrawingContext d)
    {
        base.OnRender(d);
        d.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        tiles.Clear();
        targets.Clear();
        outlines.Clear();
        var b = Board;
        if (Cleared)
            return;
        double W = Math.Max(1, ActualWidth - 48), H = Math.Max(1, ActualHeight - 36);
        int C = b.Columns.Count;
        double gap = Math.Max(8, .012 * W), left, top;
        if (b.Peaks)
        {
            cw = Math.Min(146, Math.Min(W / (b.Kind == Kind.Pyramid ? 7.5 : 10.6), (H - 34) / (b.Kind == Kind.Pyramid ? 6 : 5)));
            ch = cw * 1.38;
            var slots = b.Slots();
            for (int i = 0; i < 28; i++)
            {
                var p = new Place(Zone.Column, i);
                var r = new Rect(24 + W / 2 + (slots[i].X - (b.Kind == Kind.Pyramid ? 6 : 9)) * .53 * cw - cw / 2, 18 + slots[i].Row * (b.Kind == Kind.Pyramid ? .54 : .74) * cw, cw, ch);
                outlines[p] = targets[p] = r;
                foreach (int id in b.Columns[i])
                    tiles.Add(new(p, 0, id, r, b.Kind == Kind.TriPeaks && !b.Exposed(i), !b.Exposed(i), cw * .54));
            }
            foreach (var z in new[] { Zone.Stock, Zone.Waste })
            {
                var p = new Place(z);
                var r = new Rect(24 + W / 2 + (z == Zone.Stock ? -.59 : .59) * cw - cw / 2, 18 + H - ch, cw, ch);
                outlines[p] = targets[p] = r;
                Slot(d, p, r, "");
                Text(d, z == Zone.Stock ? $"STOCK · {b.Stock.Count}" : "WASTE", z == Zone.Stock ? r.X - 105 : r.Right + 18, r.Y + ch / 2 - 15, 12, Brush("#B4CBC7"));
                if (z == Zone.Stock)
                    Text(d, b.Kind == Kind.Pyramid ? $"Pass {b.Pass} of 3" : "Draw one", r.X - 105, r.Y + ch / 2 + 6, 11, Brush("#B4CBC7"));
                if (z == Zone.Waste && b.Waste.Count > 0)
                    tiles.Add(new(p, 0, b.Waste[^1], r, false, false, 0));
            }
        }
        else
        {
            cw = Math.Min(160, Math.Min((W - (C - 1) * gap) / C, H / (b.Kind == Kind.Yukon ? 5.6 : 4.5)));
            ch = 1.38 * cw;
            left = 24 + (W - C * cw - (C - 1) * gap) / 2;
            top = 18 + ch + 52;
            var places = b.Places().Where(p => p.Zone != Zone.Stock && p.Zone != Zone.Waste || b.Kind != Kind.Yukon && b.Kind != Kind.FreeCell).ToList();
            if (b.Kind == Kind.Spider)
            {
                places.RemoveAll(p => p.Zone == Zone.Waste);
                places.AddRange(Enumerable.Range(0, 8).Select(i => new Place(Zone.Home, i)));
            }
            foreach (var p in places)
            {
                int i = p.Zone == Zone.Column ? p.Index : p.Zone == Zone.Cell ? p.Index : p.Zone == Zone.Home ? p.Index + C - (C == 10 ? 8 : 4) : p.Zone == Zone.Stock ? 0 : 1;
                var a = b.Stack(p);
                double step = p.Zone == Zone.Column ? Math.Max(0, Math.Min(.32 * cw, (18 + H - top - ch) / Math.Max(1, a.Count - 1))) : 0;
                var r = new Rect(left + i * (cw + gap), p.Zone == Zone.Column ? top : 40, cw, ch);
                outlines[p] = new Rect(r.X, r.Y + Math.Max(0, a.Count - 1) * step, cw, ch);
                targets[p] = p.Zone == Zone.Column ? new Rect(r.X - gap / 2, top - 15, cw + gap, Math.Max(ch, 18 + H - top + 15)) : r;
                Slot(d, p, r, p.Zone == Zone.Stock ? $"{(b.Kind == Kind.Spider ? "ROWS" : "STOCK")} · {b.Stock.Count / (b.Kind == Kind.Spider ? 10 : 1)}" : p.Zone == Zone.Waste ? "WASTE" : p == new Place(Zone.Cell, 0) ? "FREE CELLS" : p == new Place(Zone.Home, 0) ? b.Kind == Kind.Spider ? "COMPLETED RUNS" : "FOUNDATIONS" : "");
                for (int j = p.Zone == Zone.Home ? Math.Max(0, a.Count - 1) : 0; j < a.Count; j++)
                {
                    var cardRect = new Rect(r.X, r.Y + j * step, cw, ch);
                    tiles.Add(new(p, j, a[j], cardRect, p.Zone == Zone.Column && j < b.Hidden[p.Index], j < a.Count - 1, step));
                }
            }
            if (b.Kind == Kind.Yukon)
            {
                Text(d, "Move any face-up card", left + 1.5 * (cw + gap), 80, 19, Gold, true, true);
                Text(d, "The cards below travel with it.", left + 1.5 * (cw + gap), 109, 12, Brush("#CCD8D4"), center: true);
            }
            if (b.Kind == Kind.Golf && b.Waste.Count > 0)
            {
                Text(d, "Click a bottom card of any suit.", left + 4.5 * (cw + gap), 124, 13, Brush("#CCD8D4"), center: true);
                int rank = new Card(b.Waste[^1]).Rank;
                Text(d, Host.Designs.Current.GolfPrompt(rank), left + 4.5 * (cw + gap), 90, 24, Gold, true, true);
            }
        }
        var moving = tiles.Where(t => dragging && pressed is { } p && t.Place == p.Place && t.Index >= b.Stack(t.Place).Count - p.Count).ToList();
        foreach (var t in tiles.Except(moving))
            DrawTile(d, t, false);
        if (keyboardNavigation && IsKeyboardFocusWithin && targets.Count > 0)
        {
            var entry = targets.ElementAt(Math.Clamp(keyboardPlace, 0, targets.Count - 1));
            var rect = entry.Value;
            rect.Height = Math.Min(ch, rect.Height);
            d.DrawRoundedRectangle(null, new Pen(Gold, 2) { DashStyle = DashStyles.Dot }, rect, 8, 8);
        }
        var pick = dragging ? pressed : Selected;
        var highlight = dragging ? ResolveDrop(current) : HintTarget;
        if (pick is { } sel)
            foreach (var (p, outline) in outlines)
            {
                if ((!dragging || sel.Place != p) && Accepts(new(sel.Place, sel.Count, p)))
                {
                    bool hot = highlight == p;
                    d.DrawRoundedRectangle(null, new Pen(hot ? Gold : Brush("#72DCC0"), hot ? 5 : 2), outline, 8, 8);
                }
            }
        if (!dragging && HintTarget is { } ht && targets.TryGetValue(ht, out var hr) && ht.Zone == Zone.Stock)
            d.DrawRoundedRectangle(null, new Pen(Gold, 4), hr, 8, 8);
        // As on Mac, the dragged pile obscures the destination stroke.
        foreach (var t in moving)
            DrawTile(d, t, true);
        DrawCascade(d);
        if (flight) DrawFlight(d);
    }
    void Slot(DrawingContext d, Place p, Rect r, string label)
    {
        d.DrawRoundedRectangle(Brush("#18000000"), new Pen(Brush("#557875"), .7) { DashStyle = DashStyles.Dash }, r, 8, 8);
        if (label != "")
            Text(d, label, r.X + 5, r.Y - 20, 10, Brush("#B4CBC7"));
        var b = Board;
        string mark = p.Zone == Zone.Home ? b.Kind == Kind.Spider ? "K–A" : new Card(p.Index % 4 * 13).Symbol : p.Zone == Zone.Cell ? "+" : p.Zone == Zone.Column && (b.Kind is Kind.Klondike or Kind.Yukon) ? "K" : "";
        Text(d, mark, r.X + r.Width / 2, r.Y + r.Height * .33, r.Width * (b.Kind == Kind.Spider ? .27 : .4), Brush("#4D7771"), center: true);
        if (p.Zone == Zone.Stock && b.Stock.Count > 0)
            CardArt(d, 0, r, true, false, 0);
        else if (p.Zone == Zone.Stock && b.Allows(Core.Move.Draw))
            Text(d, "↻", r.X + r.Width / 2, r.Y + r.Height * .35, 32, Gold, center: true);
    }
    void DrawTile(DrawingContext d, Tile t, bool moving)
    {
        Rect r = t.Rect;
        if (moving)
            r.Offset(current.X - start.X, current.Y - start.Y);
        bool strip = t.Strip && !moving;
        if (dragging && pressed is { } priorPick && t.Place == priorPick.Place && t.Index == Board.Stack(t.Place).Count - priorPick.Count - 1)
            strip = false;
        double elapsed = effectClock.Elapsed.TotalSeconds;
        double duration = t.Place.Zone == Zone.Waste ? .34 : .30;
        bool flip = previous != null && !t.Back && !strip && elapsed < duration && Revealed(t);
        if (flip && MotionEnabled)
        {
            double p = Math.Clamp(elapsed / duration, 0, 1);
            p = p * p * (3 - 2 * p);
            double lift = Math.Sin(Math.PI * p);
            Rect turning = r;
            turning.Y -= 8 * lift;
            if (t.Place.Zone == Zone.Waste && previous!.Stock.Count > Board.Stock.Count)
            {
                turning.X -= cw * 1.1 * (1 - p);
                if (previous.Waste.Count > 0)
                    CardArt(d, previous.Waste[^1], r, false, false, 0);
            }
            d.PushTransform(new ScaleTransform(Math.Max(.001, Math.Abs(Math.Cos(Math.PI * p))) * (1 + .04 * lift), 1 + .04 * lift, turning.X + turning.Width / 2, turning.Y + turning.Height / 2));
            CardArt(d, t.Id, turning, p < .5, false, 0);
            d.Pop();
        }
        else
            CardArt(d, t.Id, r, t.Back, strip, t.Step);
        if (Board.Kind == Kind.Pyramid && t.Place.Zone == Zone.Column && !Board.Exposed(t.Place.Index))
            d.DrawRoundedRectangle(Brush("#22000000"), null, r, 8, 8);
        var pick = dragging ? pressed : Selected;
        if (pick is { } s && s.Place == t.Place && t.Index >= Board.Stack(t.Place).Count - s.Count)
            d.DrawRoundedRectangle(null, new Pen(Gold, TutorialView != null && t.Step is > 0 and < 14 ? 1.5 : 4), r, 8, 8);
    }
    void CardArt(DrawingContext d, int id, Rect r, bool back, bool strip, double step) =>
        CardPainter.Draw(d, this, Host.Designs, id, r, back, strip, step, TutorialView != null && step is > 0 and < 14);

    internal void RefreshDesign()
    {
        cascadeFaces.Clear();
        InvalidateVisual();
    }

    internal Func<bool> MotionPreference { get; set; } = () => SystemParameters.ClientAreaAnimation;
    bool MotionEnabled => MotionPreference();
    internal bool Animating => effectClock.IsRunning;
    internal IReadOnlyDictionary<Place, Rect> Targets => targets;
    Board? previous;
    readonly System.Diagnostics.Stopwatch effectClock = new();
    readonly Dictionary<int, ImageSource> cascadeFaces = new();
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        cascadeFaces.Clear();
        InvalidateVisual();
    }
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new TablePeer(this);
    public void AccessibleClick(Place place, int count)
    {
        if (!InputBlocked)
        {
            Click((place, count), 1);
            InvalidateVisual();
        }
    }
    public void AnimateFrom(Board old)
    {
        StopEffects();
        if (!MotionEnabled)
            return;
        previous = old;
        effectClock.Restart();
        CompositionTarget.Rendering += Frame;
    }
    bool flight;
    internal void StartFlight()
    {
        StopEffects();
        flight = true;
        effectClock.Restart();
        CompositionTarget.Rendering += Frame;
    }

    void DrawFlight(DrawingContext d)
    {
        if (TutorialView?.Practice.Expected is not Move m || !MotionEnabled) return;
        var pile = Board.Stack(m.From);
        var lead = tiles.Single(t => t.Place == m.From && t.Index == pile.Count - m.Count);
        var dest = targets[m.To];
        var startPoint = new Point(lead.Rect.X + cw / 2, lead.Rect.Y + ch / 2);
        var end = new Point(dest.X + dest.Width / 2, dest.Y + ch / 2);
        double endStep = lead.Step;
        if (m.To.Zone == Zone.Column && !Board.Peaks)
        {
            int n = Board.Stack(m.To).Count;
            double step = Math.Min(cw * .32, (dest.Height - 15 - ch) / Math.Max(1, n + m.Count - 1));
            end.Y += 15 + step * n;
            endStep = step;
        }
        var delta = end - startPoint;
        double p = Math.Min(1, effectClock.Elapsed.TotalMilliseconds / 850);
        p *= p * (3 - 2 * p);
        bool king = m.From == m.To;
        if (!king)
            d.DrawLine(new Pen(Gold, 3) { DashStyle = new DashStyle(new double[] { 2, 2 }, 0) }, startPoint, end);
        var point = startPoint + delta * p;
        double spacing = lead.Step + (endStep - lead.Step) * p;
        d.PushOpacity(king ? 1 - p : 1);
        double zoom = king ? 1 + .1 * p : 1.02;
        d.PushTransform(new ScaleTransform(zoom, zoom, point.X, point.Y));
        for (int i = 0; i < m.Count; i++)
        {
            var rect = new Rect(point.X - cw / 2, point.Y - ch / 2 + i * spacing, cw, ch);
            CardArt(d, pile[pile.Count - m.Count + i], rect, false, i < m.Count - 1, spacing);
            d.DrawRoundedRectangle(null, new Pen(Gold, 2), rect, 8, 8);
        }
        d.Pop();
        d.Pop();
        if (king) return;
        var mid = startPoint + delta * .5;
        d.PushTransform(new TranslateTransform(mid.X, mid.Y));
        d.PushTransform(new RotateTransform(Math.Atan2(delta.Y, delta.X) * 180 / Math.PI));
        d.DrawEllipse(Gold, null, new(), 13, 13);
        var pen = new Pen(Ink, 2.5);
        d.DrawLine(pen, new(-7, 0), new(7, 0));
        d.DrawLine(pen, new(0, -6), new(7, 0));
        d.DrawLine(pen, new(0, 6), new(7, 0));
        d.Pop();
        d.Pop();
    }

    void StopEffects()
    {
        flight = false;
        if (effectClock.IsRunning)
            CompositionTarget.Rendering -= Frame;
        effectClock.Reset();
        previous = null;
        cascadeFaces.Clear();
    }
    void Frame(object? s, EventArgs e)
    {
        if (!flight && (!MotionEnabled ||
            effectClock.Elapsed.TotalSeconds >= (Board.Won ? 8 : .34)))
            StopEffects();
        InvalidateVisual();
    }
    bool Revealed(Tile t)
    {
        var b = Board;
        if (t.Place.Zone == Zone.Waste)
            return previous!.Stock.Count > b.Stock.Count && previous.Stock.Count > 0 && previous.Stock[^1] == t.Id;
        if (t.Place.Zone != Zone.Column)
            return false;
        if (b.Peaks)
            return !previous!.Exposed(t.Place.Index) && b.Exposed(t.Place.Index);
        if (b.Kind == Kind.Spider && previous!.Stock.Count == b.Stock.Count + 10)
            return previous.Stock.Contains(t.Id);
        return previous!.Columns[t.Place.Index].Take(previous.Hidden[t.Place.Index]).Contains(t.Id);
    }
    // Rasterize each face once at the current DPI for all eight trail samples.
    ImageSource CascadeFace(int id)
    {
        if (cascadeFaces.TryGetValue(id, out var face))
            return face;
        var dpi = VisualTreeHelper.GetDpi(this);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
            CardArt(context, id, new(0, 0, 86, 119), false, false, 0);
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)Math.Ceiling(86 * dpi.DpiScaleX), (int)Math.Ceiling(119 * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return cascadeFaces[id] = bitmap;
    }
    void DrawCascade(DrawingContext d)
    {
        if (!effectClock.IsRunning || !Board.Won || !MotionEnabled)
            return;
        double time = effectClock.Elapsed.TotalSeconds;
        for (int i = 0; i < 52; i++)
        {
            double age = time - i * .091;
            if (age < 0 || age >= 4)
                continue;
            double speed = .29 + (i % 7) * .036, floor = ActualHeight - 68;
            var face = CascadeFace(i % 4 * 13 + 12 - i / 4);
            var home = new Place(Zone.Home, i % 4);
            double originX = ActualWidth * (.58 + (i % 4) * .118), originY = 84;
            if (Board.Kind == Kind.FreeCell && targets.TryGetValue(home, out var pile))
            {
                originX = pile.X + pile.Width / 2;
                originY = pile.Y + pile.Height / 2;
            }
            for (int j = 7; j >= 0; j--)
            {
                double t = age - j * .022;
                if (t < 0)
                    continue;
                double x = originX - ActualWidth * speed * t, bounce = Math.Abs(Math.Cos(t * (3.4 + (i % 5) * .2))) * Math.Exp(-t * .74), y = floor - (floor - originY) * bounce;
                d.PushOpacity(j == 0 ? 1 : (8 - j) * .075);
                d.PushTransform(new RotateTransform(t * (i % 2 == 0 ? 70 : -70), x, y));
                if (x > -74)
                    d.DrawImage(face, new Rect(x - 43, y - 59.5, 86, 119));
                d.Pop();
                d.Pop();
            }
        }
    }
    (Place Place, int Count)? lastClicked;
    int keyboardPlace, keyboardCount = 1;
    bool keyboardNavigation;
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (InputBlocked)
            return;
        var places = targets.Keys.ToList();
        if (places.Count == 0)
            return;
        keyboardPlace = Math.Clamp(keyboardPlace, 0, places.Count - 1);
        if (e.Key is Key.Left or Key.Right)
        {
            keyboardPlace = (keyboardPlace + (e.Key == Key.Right ? 1 : places.Count - 1)) % places.Count;
            keyboardCount = 1;
        }
        else if (e.Key is Key.Up or Key.Down)
            keyboardCount = Math.Clamp(keyboardCount + (e.Key == Key.Up ? 1 : -1), 1, Math.Max(1, Board.Run(places[keyboardPlace])));
        else if (e.Key is Key.Space or Key.Enter)
            Click((places[keyboardPlace], Board.Stack(places[keyboardPlace]).Count == 0 ? 0 : keyboardCount), e.Key == Key.Enter ? 3 : 1);
        else
            return;
        keyboardNavigation = true;
        e.Handled = true;
        InvalidateVisual();
    }
    bool Accepts(Move move) => (TutorialView?.Practice.Matches(move) ?? true) && Board.Allows(move);

    internal Rect Outline(Place place) => outlines[place];
    internal Rect LeadFrame(Place place, int count)
    {
        int index = Board.Stack(place).Count - count;
        return tiles.First(t => t.Place == place && t.Index == index).Rect;
    }

    internal Place? ResolveDrop(Point pointer)
    {
        if (!dragging || pressed is not { } pick || InputBlocked || !outlines.ContainsKey(pick.Place)) return null;
        var places = Board.Peaks
            ? outlines.Keys.Where(p => p.Zone == Zone.Column).Reverse().Append(new Place(Zone.Waste))
            : outlines.Keys.AsEnumerable();
        return DropTarget.Resolve(pointer, pointer - start, LeadFrame(pick.Place, pick.Count),
            pick.Place, Target(pointer), places, Outline, to => Accepts(new(pick.Place, pick.Count, to)));
    }

    Place? Target(Point point)
    {
        if (Board.Peaks)
        {
            var t = tiles.LastOrDefault(t => t.Rect.Contains(point));
            if (t != null)
                return t.Place;
        }
        return targets.Where(t => t.Value.Contains(point)).Select(t => (Place?)t.Key).FirstOrDefault();
    }
    void Down(object s, MouseButtonEventArgs e)
    {
        if (InputBlocked)
            return;
        keyboardNavigation = false;
        Focus();
        if (BeginPress(e.GetPosition(this), e.ClickCount))
        {
            CaptureMouse();
            e.Handled = true;
        }
    }
    internal bool BeginPress(Point point, int clickCount)
    {
        TutorialView?.Stop();
        start = current = point;
        clicks = clickCount;
        var p = Target(start);
        if (p == null)
        {
            TutorialView?.Retry();
            return false;
        }
        var b = Board;
        var hit = tiles.LastOrDefault(t => t.Place == p && t.Rect.Contains(start));
        int n = hit == null ? 0 : b.Stack(p.Value).Count - hit.Index;
        pressed = (p.Value, n);
        return true;
    }
    void MovePointer(object s, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragTo(e.GetPosition(this));
    }
    internal void DragTo(Point point)
    {
        if (pressed is not { } p)
            return;
        current = point;
        if ((current - start).Length > (Board.Peaks ? 5 : 4) && p.Count > 0 && p.Count <= Board.Run(p.Place))
        {
            dragging = true;
            if (TutorialView == null)
            {
                Selected = null;
                lastClicked = p;
                HintTarget = null;
            }
        }
        InvalidateVisual();
    }
    void Up(object s, MouseButtonEventArgs e) => ReleaseAt(e.GetPosition(this));
    internal void ReleaseAt(Point point)
    {
        if (pressed is not { } p)
            return;
        bool wasDragging = dragging;
        var destination = wasDragging ? ResolveDrop(point) ?? Target(point) : null;
        pressed = null;
        dragging = false;
        ReleaseMouseCapture();
        if (wasDragging)
        {
            if (destination is { } to && to != p.Place && !InputBlocked)
            {
                var move = new Move(p.Place, p.Count, to);
                if (TutorialView != null) TutorialView.TryDrop(move);
                else Host.Play(move);
            }
            else TutorialView?.Retry();
        }
        else if ((point - start).Length <= (Board.Peaks ? 5 : 4))
            Click(p, clicks);
        else TutorialView?.Retry();
        InvalidateVisual();
    }
    void Click((Place Place, int Count) p, int clicks)
    {
        if (TutorialView != null)
        {
            TutorialView.Click(p.Place, p.Count, clicks >= 2);
            return;
        }
        var b = Board;
        if (p.Place.Zone == Zone.Stock)
        {
            Host.Play(Core.Move.Draw);
            return;
        }
        if (b.Kind is Kind.TriPeaks or Kind.Golf)
        {
            Host.Play(new(p.Place, p.Count, new(Zone.Waste)));
            return;
        }
        if (b.Kind == Kind.Pyramid)
        {
            if (b.Run(p.Place) == 0)
                return;
            if (new Card(b.Stack(p.Place)[^1]).Rank == 13)
            {
                Host.Play(new(p.Place, 1, p.Place));
                return;
            }
            if (Selected is { } prev && b.Allows(new(prev.Place, 1, p.Place)))
            {
                Host.Play(new(prev.Place, 1, p.Place));
                return;
            }
            Selected = Selected == p ? null : p;
            if (Selected != null)
                Host.Status("Find a " + new Card(12 - new Card(b.Stack(p.Place)[^1]).Rank).Label + " to make 13.");
            return;
        }
        if (clicks == 3 || clicks == 2 && lastClicked == p)
        {
            var options = b.Options(p.Place, p.Count);
            var best = options.OrderBy(m => m.To.Zone == Zone.Home ? 0 : m.To.Zone == Zone.Column && b.Stack(m.To).Count > 0 ? 1 : m.To.Zone == Zone.Cell ? 2 : 3).FirstOrDefault();
            if (best.Count > 0)
                Host.Play(best);
            return;
        }
        if (Selected is { } selected && selected.Place != p.Place && b.Allows(new(selected.Place, selected.Count, p.Place)))
        {
            Host.Play(new(selected.Place, selected.Count, p.Place));
            return;
        }
        Selected = p.Count > 0 && p.Count <= b.Run(p.Place) && Selected != p ? p : null;
        lastClicked = p;
        HintTarget = null;
    }
}
