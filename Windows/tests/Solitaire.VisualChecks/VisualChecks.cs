using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Solitaire.Core;
using Solitaire.Wpf;

sealed partial class VisualChecks : Application
{
    [STAThread]
    static int Main(string[] args)
    {
        var app = new VisualChecks();
        app.Resources.Source = new Uri("pack://application:,,,/Tim’s Royal Solitaire;component/Styles.xaml");
        return app.Run();
    }

    string? output;
    protected override async void OnStartup(StartupEventArgs e)
    {
        try
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            output = e.Args.FirstOrDefault(a => !a.StartsWith("--"));
            if (output != null) Directory.CreateDirectory(output);
            if (e.Args.Contains("--export-icons"))
            {
                ExportIcons(output ?? throw new ArgumentException("Specify the Icons output folder."));
                Shutdown(0);
                return;
            }
            var profile = Directory.CreateTempSubdirectory("SolitaireReview-");
            if (e.Args.Contains("--help-checks") || e.Args.Contains("--keyboard"))
            {
                if (e.Args.Contains("--keyboard")) await CheckKeys(profile.FullName);
                else await CheckHelp(profile.FullName);
                profile.Delete(true);
                Shutdown(0);
                return;
            }
            if (e.Args.Contains("--designs"))
            {
                await CheckDesigns(profile.FullName);
                profile.Delete(true);
                Shutdown(0);
                return;
            }
            CheckDropDistances();
            var window = new MainWindow(profile.FullName);
            var viewport = (Grid)window.Content;
            var table = Descendants(viewport).OfType<TableSurface>().Single();
            Console.WriteLine($"Desktop {SystemParameters.WorkArea}, motion {SystemParameters.ClientAreaAnimation}");
            var about = new AboutWindow();
            about.Show();
            await Task.Delay(250);
            Check(about.VersionLabel.Text.Contains(typeof(AboutWindow).Assembly.GetName().Version!.ToString(3)), "About version");
            Check(about.ReviewText.Text == HelpGuide.ReviewRequest && about.ReviewText.IsVisible, "About review invitation");
            Check(about.LicenseText.Text.Contains("Permission is hereby granted"), "About license");
            Capture((FrameworkElement)about.Content, "About");
            Descendants(about).OfType<Expander>().Single().IsExpanded = true;
            await Task.Delay(250);
            Capture((FrameworkElement)about.Content, "AboutLicense");
            about.Close();
            window.Content = null;
            viewport.Background = window.Background;
            TextElement.SetForeground(viewport, window.Foreground);
            TextElement.SetFontSize(viewport, window.FontSize);
            if (!e.Args.Contains("--tutorials")) CheckScaling(window, viewport, table);
            if (!e.Args.Contains("--live-only")) CheckTutorialScaling(window, viewport);
            VisualTreeHelper.SetRootDpi(viewport, new(1, 1));
            window.Content = viewport;
            window.Switch(Kind.FreeCell);
            window.Show();
            await Task.Delay(400);
            CheckHistoryWindow(window, profile.FullName);
            CheckConfirmations(window);
            window.WindowState = WindowState.Maximized;
            await Task.Delay(400);
            Capture(viewport, "Maximized");
            window.WindowState = WindowState.Normal;
            await Task.Delay(300);
            if (!e.Args.Contains("--tutorials")) await CheckWins(window, viewport, table);
            await CheckPractice(window, viewport, profile.FullName);
            Console.WriteLine("Visual checks passed.");
            profile.Delete(true);
            Shutdown(0);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            Shutdown(1);
        }
    }

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var d in Descendants(child)) yield return d;
        }
    }

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    void Capture(FrameworkElement root, string name)
    {
        var dpi = VisualTreeHelper.GetDpi(root);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX),
            (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bitmap.Render(root);
        if (output == null) return;
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(output, name + ".png"));
        png.Save(file);
    }

    void CheckConfirmations(MainWindow owner)
    {
        owner.Session.Start(1);
        owner.Session.Moves = 1;
        owner.Refresh();
        foreach (bool end in new[] { true, false })
        foreach (bool accept in new[] { false, true })
        {
            var review = Dispatcher.InvokeAsync(() =>
            {
                var dialog = owner.OwnedWindows.Cast<Window>().Single(w => w.IsVisible);
                try
                {
                    var panel = (StackPanel)dialog.Content;
                    var buttons = panel.Children.OfType<Button>().ToArray();
                    Check(buttons.Length == 2, "Expected two confirmation choices");
                    foreach (double scale in new[] { 1, 1.25, 1.5, 2 })
                    {
                        // Exercise content growth even when the monitor DPI is fixed.
                        panel.LayoutTransform = new ScaleTransform(scale, scale);
                        dialog.Width = 410 * scale;
                        dialog.UpdateLayout();
                        foreach (var button in buttons)
                        {
                            var bottom = button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight - 3), dialog);
                            Check(dialog.InputHitTest(bottom) is DependencyObject hit && (hit == button || button.IsAncestorOf(hit)),
                                $"Clipped {button.Content} at {scale}");
                        }
                        if (!accept && scale == 1) Capture((FrameworkElement)VisualTreeHelper.GetChild(dialog, 0), end ? "EndGame" : "EndAndDeal");
                    }
                    var choice = buttons[accept ? 1 : 0];
                    ((System.Windows.Input.RoutedCommand)choice.Command).Execute(null, choice);
                }
                finally
                {
                    if (dialog.IsVisible) dialog.Close();
                }
            }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            bool result = owner.Confirm(end);
            review.Task.GetAwaiter().GetResult();
            Check(result == accept, "Unexpected confirmation result");
        }
        Console.WriteLine("End Game and End and Deal layout and responses passed.");
    }

    void CheckScaling(MainWindow window, Grid viewport, TableSurface table)
    {
        foreach (double scale in new[] { 1, 1.25, 1.5, 2 })
        {
            VisualTreeHelper.SetRootDpi(viewport, new(scale, scale));
            foreach (var size in new[] { new Size(1090,805), new Size(850,650), new Size(1920/scale, 1000/scale) })
            foreach (var kind in Enum.GetValues<Kind>())
            {
                window.Switch(kind);
                viewport.Measure(size);
                viewport.Arrange(new Rect(size));
                viewport.UpdateLayout();
                string name = $"{kind}-{scale*100}-{(int)size.Width}";
                Capture(viewport, name);
                if (kind == Kind.FreeCell) CheckFreeCellSnap(viewport, table, name);
                Check(VisualTreeHelper.GetDpi(table).DpiScaleX == scale, name + " DPI");
                Check(table.Targets.Count > 0 && table.Targets.Values.All(r => new Rect(table.RenderSize).Contains(r)), name + " bounds");
                foreach (var button in Descendants(viewport).OfType<Button>().Where(b => b.Visibility == Visibility.Visible))
                {
                    var bounds = button.TransformToAncestor(viewport).TransformBounds(new Rect(button.RenderSize));
                    Check(bounds.Width > 0 && new Rect(size).Contains(bounds), name + " " + button.Content);
                }
            }
            Console.WriteLine($"{scale:P0} passed for 8 games at 3 sizes");
        }
    }

    static int Images(Drawing drawing) => drawing switch
    {
        ImageDrawing => 1,
        DrawingGroup group => group.Children.Sum(Images),
        _ => 0
    };

    async Task CheckWins(MainWindow window, Grid viewport, TableSurface table)
    {
        void Prepare()
        {
            var s = window.Session;
            s.Start(1);
            foreach (var col in s.Board.Columns) col.Clear();
            for (int i = 0; i < 4; i++)
            {
                s.Board.Homes[i].AddRange(Enumerable.Range(i * 13, 12));
                s.Board.Columns[i].Add(i * 13 + 12);
            }
            s.Moves = 48;
            window.Refresh();
            viewport.UpdateLayout();
        }
        void Click(string caption)
        {
            var button = Descendants(viewport).OfType<Button>().Last(b => b.Content as string == caption && b.IsVisible);
            Check(button.IsEnabled, caption + " button disabled");
            ((System.Windows.Input.RoutedCommand)button.Command).Execute(null, button);
        }
        table.MotionPreference = () => true;
        Prepare();
        Click("Finish Game");
        await Task.Delay(1400);
        Check(window.Session.Board.Won && table.Animating, "Finish Game cascade");
        window.Designs.Select(new(Deck.BuiltIn[4],Deck.Modern));
        viewport.UpdateLayout();
        Capture(viewport, "Cascade");
        Check(Images(VisualTreeHelper.GetDrawing(table)!) > 8, "missing cascade trails");
        await Task.Delay(4000);
        Check(table.Animating, "early cancellation");
        Capture(viewport, "Trails");
        await Task.Delay(3000);
        Check(!table.Animating && window.Blocked, "cascade expiration");
        Capture(viewport, "Won");
        Check(Images(VisualTreeHelper.GetDrawing(table)!) == 4, "only illustrated foundation kings should remain");
        window.Designs.Select(Design.Default);
        Click("New Deal");
        Check(!window.Blocked, "dismissal");
        Prepare();
        var col = table.Targets[new(Zone.Column)];
        var home = table.Targets[new(Zone.Home)];
        Check(table.BeginPress(new(col.X + col.Width / 2, col.Y + 65), 1), "king pickup");
        var drop = new Point(home.X + home.Width * .75, home.Y + 80);
        table.DragTo(drop);
        viewport.UpdateLayout();
        Capture(viewport, "Drag");
        // The last pointer event is inside the near-miss radius, outside the foundation.
        table.ReleaseAt(new Point(drop.X, home.Bottom + Math.Min(27, home.Width * .18)));
        await Task.Delay(650);
        Check(window.Session.Board.Won && table.Animating, "manual move with safe collection");
        Click("New Deal");
        Check(!table.Animating && !window.Blocked, "new deal during celebration");
        table.MotionPreference = () => false;
        Prepare();
        Click("Finish Game");
        await Task.Delay(200);
        Check(!table.Animating && window.Session.Board.Won, "reduced motion");
        Capture(viewport, "Reduced");
        Console.WriteLine("Finish, timing, dismissal, manual move and reduced motion passed");
    }
}
