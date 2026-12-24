using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Solitaire.Core;
namespace Solitaire.Wpf;

public sealed class MainWindow : Window
{
    readonly Dictionary<Kind, Session> sessions = []; readonly HashSet<Kind> pauses = []; readonly HashSet<Kind> visited = []; readonly Store store; readonly string preference; readonly TableSurface table; readonly Grid root = new(), tableArea = new(); readonly TextBlock title = new(), deal = new(), clock = new(), score = new(), message = new(); readonly Button undo, redo, pause, hint; readonly Button finish; readonly ProgressBar progress = new() { Width = 90, Height = 5, Foreground = TableSurface.Brush("#FFD180"), Background = TableSurface.Brush("#284247") };
    internal CardDesigns Designs { get; }
    DesignWindow? designWindow;
    Window? help, stats; Kind kind; int hintIndex; bool modal; readonly PlayClock playClock = new();
    public Session Session => sessions[kind]; public bool Blocked => tutorial != null || modal || pauses.Contains(kind) || Session.Cleared || Session.Board.Won;
    public new static string Name(Kind k) => Tutorial.Name(k); public static string Time(int s) => $"{s / 60}:{s % 60:00}";
    public MainWindow() : this(null) { }
    internal MainWindow(string? reviewDirectory)
    {
        bool visualReview = reviewDirectory != null || Environment.GetCommandLineArgs().Contains("--visual-review");
        bool testing = visualReview || Environment.GetCommandLineArgs().Contains("--playtest");
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Solitaire");
        if (visualReview)
            path = reviewDirectory ?? Path.Combine(path, "SyntheticReview");
        Designs = new CardDesigns(testing ? Path.Combine(path, "PlaytestDesigns") : path);
        store = new(path, testing);
        preference = Path.Combine(path, testing ? "playtest-kind.txt" : "last-kind.txt");
        foreach (var k in Enum.GetValues<Kind>())
        {
            var loaded = store.Load(k);
            if (loaded != null)
                visited.Add(k);
            sessions[k] = loaded ?? Session.Create(k, k is Kind.FreeCell or Kind.Klondike ? testing ? (k == Kind.FreeCell ? 1 : 157036) : Random.Shared.Next(1, 1000000) : k == Kind.Golf ? 8 : k == Kind.FortyThieves ? 2 : 1);
        }
        if (visualReview)
            foreach (var session in sessions.Values.Where(s => !visited.Contains(s.Board.Kind) && s.History.Count == 0))
            {
                var examples = new[] { (true, 90, 40), (true, 61, 50), (false, 20, 12), (false, 15, 7) };
                for (int i = 0; i < examples.Length; i++)
                {
                    var row = examples[i];
                    session.History.Add(new Result(Guid.Parse($"00000000-0000-0000-0000-{i + 1:000000000000}"), DateTimeOffset.UnixEpoch.AddDays(i), session.Deal, session.Board.Suits, row.Item1, row.Item2, row.Item3, 0, 0));
                }
            }
        if (File.Exists(preference) && Enum.TryParse<Kind>(File.ReadAllText(preference), out var saved))
            kind = saved;
        void RefreshIcon()
        {
            int size = (int)Math.Round(64 * VisualTreeHelper.GetDpi(this).DpiScaleX);
            Icon = AppIcons.Get(IconChoice.Resolve(Designs.Current), size);
        }
        RefreshIcon();
        SourceInitialized += (_, _) => RefreshIcon();
        DpiChanged += (_, _) => RefreshIcon();
        Designs.Changed += RefreshIcon;
        visited.Add(kind);
        Title = visualReview ? "Solitaire · Synthetic review" : "Solitaire";
        Width = 1106;
        Height = 844;
        MinWidth = Math.Min(866, SystemParameters.WorkArea.Width);
        MaxWidth = SystemParameters.WorkArea.Width;
        MinHeight = Math.Min(689, SystemParameters.WorkArea.Height);
        MaxHeight = SystemParameters.WorkArea.Height;
        if (visualReview && Environment.GetCommandLineArgs().Contains("--review-minimum"))
        {
            Width = MinWidth;
            Height = MinHeight;
        }
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new RadialGradientBrush(Color.FromRgb(14, 87, 78), Color.FromRgb(9, 34, 38)) { RadiusX = .85, RadiusY = 1.2 };
        Foreground = TableSurface.Brush("#F4F1E9");
        FontFamily = new("Segoe UI");
        FontSize = 13;
        // Keep the whole board and footer reachable on short, high-DPI desktops.

        viewport.Children.Add(root);
        Content = viewport;
        viewport.SizeChanged += (_, e) =>
        {
            double scale = Math.Min(e.NewSize.Width / 850, e.NewSize.Height / 650);
            root.LayoutTransform = scale is > 0 and < 1 ? new ScaleTransform(scale, scale) : Transform.Identity;
        };
        root.RowDefinitions.Add(new()
        {
            Height = new GridLength(78)
        });
        root.RowDefinitions.Add(new());
        root.RowDefinitions.Add(new()
        {
            Height = new GridLength(46)
        });
        var header = new DockPanel { LastChildFill = true, Background = TableSurface.Brush("#092226") };
        var headerBox = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Stretch };
        header.Width = 1090;
        header.Height = 78;
        headerBox.Child = header;
        root.Children.Add(new Border { Background = TableSurface.Brush("#092226") });
        root.Children.Add(headerBox);
        root.SizeChanged += (_, _) => header.Width = Math.Max(1090, root.ActualWidth);
        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new(23, 0, 0, 0) };
        DockPanel.SetDock(left, Dock.Left);
        header.Children.Add(left);
        left.Children.Add(Button("▦  Game Library", Library, "Ctrl+L"));
        var names = new StackPanel { Margin = new(9, 0, 0, 0) };
        title.FontFamily = new("Georgia");
        title.FontSize = 23;
        deal.FontSize = 10;
        deal.Foreground = TableSurface.Brush("#FFD180");
        names.Children.Add(title);
        names.Children.Add(deal);
        left.Children.Add(names);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 23, 0) };
        header.Children.Add(right);
        undo = Button("↶", () => { Session.Undo(); Changed(); }, "Ctrl+Z");
        redo = Button("↷", () => { Session.Redo(); Changed(); }, "Ctrl+Shift+Z / Ctrl+Y");
        hint = Button("♧  Hint", Hint, "Ctrl+Shift+H");
        right.Children.Add(undo);
        right.Children.Add(redo);
        right.Children.Add(hint);
        right.Children.Add(Button("▥  Statistics", () => Auxiliary(false), "Ctrl+I"));
        var palette = Button("Card Designs", ShowDesigns, "Card Designs (Ctrl+Shift+,)");
        palette.Content = new System.Windows.Shapes.Path
        {
            Width = 18, Height = 18, Stretch = Stretch.Uniform, Fill = Foreground,
            Data = Geometry.Parse("F0 M12 1 C-2 1 -3 23 12 23 C17 23 10 16 17 16 C27 16 24 1 12 1 Z M5 12 a1.7 1.7 0 1 0 3.4 0 a1.7 1.7 0 1 0 -3.4 0 M8 7 a1.7 1.7 0 1 0 3.4 0 a1.7 1.7 0 1 0 -3.4 0 M14 7 a1.7 1.7 0 1 0 3.4 0 a1.7 1.7 0 1 0 -3.4 0 M17 11 a1.7 1.7 0 1 0 3.4 0 a1.7 1.7 0 1 0 -3.4 0")
        };
        right.Children.Add(palette);
        right.Children.Add(Button("Help", () => Auxiliary(true), "F1"));
        right.Children.Add(Button("New Deal", () => NewDeal(), "Ctrl+N"));
        var more = Button("⌄", () => { }, "Options");
        System.Windows.Automation.AutomationProperties.SetName(more, "Options");
        more.Click += (_, _) => { var menu = new ContextMenu(); void Item(string text, Action action) { var item = new MenuItem { Header = text }; item.Click += (_, _) => action(); menu.Items.Add(item); } Item("Choose Deal…   Ctrl+D", Choose); Item("Restart Deal   Ctrl+R", () => NewDeal(Session.Deal)); Item("End Game", End); if (kind == Kind.Spider) foreach (int n in new[] { 1, 2, 4 }) { int suits = n; Item($"New Spider Deal · {n} suit(s)", () => NewDeal(null, suits)); } else if (Session.Board.Homes.Count > 0) Item((Session.Automatic ? "✓ " : "") + "Auto-move safe cards", () => { Session.Automatic = !Session.Automatic; Save(); }); menu.Items.Add(new Separator()); Item("Card Designs…   Ctrl+Shift+,", ShowDesigns); Item("About Solitaire…", () => About(this)); Item("Exit and save   Alt+F4", Close); menu.PlacementTarget = more; menu.IsOpen = true; };
        right.Children.Add(more);
        Grid.SetRow(tableArea, 1);
        root.Children.Add(tableArea);
        table = new()
        {
            Host = this
        };
        tableArea.Children.Add(table);
        Designs.Changed += () =>
        {
            table.RefreshDesign();
            tutorial?.Table.RefreshDesign();
        };
        var footer = new DockPanel { Background = TableSurface.Brush("#C0092226"), Margin = new(0) };
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);
        var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new(20, 0, 0, 0) };
        DockPanel.SetDock(controls, Dock.Left);
        footer.Children.Add(controls);
        pause = Button("Ⅱ", TogglePause, "Ctrl+P");
        controls.Children.Add(pause);
        controls.Children.Add(Button("⊙  End Game", End, "End Game"));
        clock.Margin = new(12, 0, 0, 0);
        clock.VerticalAlignment = VerticalAlignment.Center;
        controls.Children.Add(clock);
        var end = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new(10, 0, 26, 0) };
        DockPanel.SetDock(end, Dock.Right);
        end.Children.Add(progress);
        score.Margin = new(16, 0, 0, 0);
        end.Children.Add(score);
        footer.Children.Add(end);
        finish = Button("Finish Game", () =>
        {
            var before = Session.Board;
            if (!Blocked && Session.Finish())
                Changed(before);
        });
        DockPanel.SetDock(finish, Dock.Right);
        footer.Children.Add(finish);
        message.VerticalAlignment = VerticalAlignment.Center;
        message.HorizontalAlignment = HorizontalAlignment.Center;
        message.Foreground = TableSurface.Brush("#FFD180");
        message.TextWrapping = TextWrapping.Wrap;
        footer.Children.Add(message);
        Bind(Choose, Key.D, ModifierKeys.Control);
        Bind(() => NewDeal(Session.Deal), Key.R, ModifierKeys.Control);
        Bind(() => Teach(kind), Key.T, ModifierKeys.Control | ModifierKeys.Shift);
        PreviewKeyDown += Keys;
        Deactivated += (_, _) => tutorial?.Stop();
        Closing += (_, _) => { tutorial?.Stop(); Save(); help?.Close(); stats?.Close(); designWindow?.Close(); };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        Closed += (_, _) => timer.Stop();
        timer.Tick += (_, _) => { if (tutorial != null) return; if (playClock.Tick(Session, DateTimeOffset.UtcNow, !Blocked && WindowState != WindowState.Minimized && Application.Current.Windows.Cast<Window>().Any(w => w.IsActive)) && Session.Seconds % 10 == 0) Save(); Refresh(false); };
        timer.Start();
        Refresh();
    }
    Button Button(string text, Action action, string tooltip = "")
    {
        var command = new RoutedUICommand(text, Guid.NewGuid().ToString("N"), typeof(MainWindow));
        var button = new Button { Content = text, ToolTip = tooltip == "" ? text : tooltip, VerticalAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(button, text);
        button.CommandBindings.Add(new CommandBinding(command, (_, e) => { action(); e.Handled = true; }, (_, e) =>
        {
            e.CanExecute = tutorial == null && (text switch
            {
                "↶" => Session.CanUndo && !pauses.Contains(kind),
                "↷" => Session.CanRedo && !pauses.Contains(kind),
                "♧  Hint" => !Blocked,
                "Ⅱ" => Session.Active,
                _ => true
            });
        }));
        button.Command = command;
        if (tooltip.StartsWith("Ctrl+") || tooltip == "F1")
            CommandBindings.Add(button.CommandBindings[0]);
        foreach (var gesture in tooltip.Split(" / "))
        {
            try
            {
                if (new KeyGestureConverter().ConvertFromInvariantString(gesture) is KeyGesture key)
                    InputBindings.Add(new KeyBinding(command, key));
            }
            catch (NotSupportedException) { }
            catch (ArgumentException) { }
        }
        return button;
    }
    void Bind(Action action, Key key, ModifierKeys modifiers)
    {
        var command = new RoutedUICommand();
        CommandBindings.Add(new CommandBinding(command, (_, _) => action(), (_, e) => e.CanExecute = !modal && tutorial == null));
        InputBindings.Add(new KeyBinding(command, key, modifiers));
    }
    public void Status(string text) => message.Text = store.Error.Length > 0 ? store.Error : text;
    void Save()
    {
        store.Save(Session);
        message.Text = store.Error;
    }
    public void Play(Move m)
    {
        if (Blocked)
            return;
        var old = Session.Board.Copy();
        if (Session.Play(m))
            Changed(old);
        else
        {
            message.Text = "That move isn’t available.";
            table.Selected = null;
            table.InvalidateVisual();
        }
    }
    void Changed(Board? old = null)
    {
        hintIndex = 0;
        table.Clear();
        if (old != null)
            table.AnimateFrom(old);
        Save();
        Refresh();
        if (stats != null)
            UpdateAux(stats, false, stats.Tag is ValueTuple<Kind, int> selection ? selection.Item1 : kind, stats.Tag is ValueTuple<Kind, int> filter ? filter.Item2 : 0);
    }
    internal void Refresh(bool overlay = true)
    {
        finish.Visibility = !Blocked && Session.Board.Finish() != null ? Visibility.Visible : Visibility.Collapsed;
        title.Text = Name(kind);
        deal.Text = Session.Cleared ? "NO ACTIVE DEAL" : $"DEAL #{Session.Deal}" + (kind == Kind.Spider ? $"  ·  {Session.Board.Suits} {(Session.Board.Suits == 1 ? "SUIT" : "SUITS")}" : "");
        undo.IsEnabled = Session.CanUndo && !pauses.Contains(kind);
        redo.IsEnabled = Session.CanRedo && !pauses.Contains(kind);
        hint.IsEnabled = !Blocked;
        pause.IsEnabled = Session.Active;
        pause.Content = pauses.Contains(kind) ? "▶" : "Ⅱ";
        clock.Text = $"{Time(Session.Seconds)}    {Session.Moves} {(Session.Moves == 1 ? "move" : "moves")}";
        score.Text = $"{Session.Board.Score} / {Session.Board.Goal}";
        progress.Maximum = Session.Board.Goal;
        progress.Value = Session.Cleared ? 0 : Session.Board.Score;
        if (overlay)
        {
            table.InvalidateVisual();
            while (tableArea.Children.Count > 1)
                tableArea.Children.RemoveAt(1);
            if (Session.Cleared || pauses.Contains(kind) || Session.Board.Won)
            {
                var panel = new StackPanel { Margin = new(32) };
                var border = new Border { Background = TableSurface.Brush("#F01C3031"), CornerRadius = new(20), Child = panel, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                panel.Children.Add(new TextBlock { Text = pauses.Contains(kind) ? "Ⅱ" : Session.Board.Won ? "♛" : "♠", FontSize = 36, Foreground = TableSurface.Brush("#FFD180"), HorizontalAlignment = HorizontalAlignment.Center });
                panel.Children.Add(new TextBlock { Text = pauses.Contains(kind) ? "Game paused" : Session.Board.Won ? "Beautifully played!" : Name(kind), FontFamily = new("Georgia"), FontSize = 30, Margin = new(0, 12, 0, 12) });
                if (!Session.Cleared)
                    panel.Children.Add(new TextBlock { Text = $"{Session.Moves} {(Session.Moves == 1 ? "move" : "moves")}   ·   {Time(Session.Seconds)}", HorizontalAlignment = HorizontalAlignment.Center });
                var primary = Button(pauses.Contains(kind) ? "Resume" : "New Deal", () => { if (pauses.Contains(kind)) TogglePause(); else NewDeal(); });
                primary.Background = TableSurface.Brush("#08766D");
                panel.Children.Add(primary);
                if (Session.Cleared)
                    panel.Children.Add(Button("Choose Deal…", Choose));
                tableArea.Children.Add(border);
            }
        }
    }
    internal void TogglePause()
    {
        if (!Session.Active)
            return;
        if (!pauses.Remove(kind))
            pauses.Add(kind);
        table.Clear();
        Refresh();
    }
    internal bool Confirm(bool end)
    {
        if (!Session.Active)
            return true;
        modal = true;
        var w = Dialog(end ? "End this game?" : "End and deal?", 410);
        var p = (StackPanel)w.Content;
        p.Children.Add(new TextBlock { Text = end ? "This will record a loss and clear the table. Quitting saves progress instead." : "This will record a loss and start another game.", TextWrapping = TextWrapping.Wrap, Margin = new(0, 12, 0, 16) });
        p.Children.Add(Button("Cancel", () => w.DialogResult = false));
        p.Children.Add(Button(end ? "End Game" : "End and Deal", () => w.DialogResult = true));
        bool yes = w.ShowDialog() == true;
        modal = false;
        return yes;
    }
    void NewDeal(int? number = null, int? suits = null)
    {
        if (!Confirm(false))
            return;
        Session.Start(number ?? Random.Shared.Next(1, 1000000), suits);
        pauses.Remove(kind);
        Changed();
    }
    void End()
    {
        if (!Confirm(true))
            return;
        Session.End();
        pauses.Remove(kind);
        Changed();
    }
    Window Dialog(string title, int width, double height = double.NaN)
    {
        var w = new Window { Title = title, Owner = this, Icon = Icon, Width = width, Height = height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = TableSurface.Brush("#092226"), Foreground = Foreground };
        if (double.IsNaN(height))
            w.SizeToContent = SizeToContent.Height;
        var p = new StackPanel { Margin = new(24) };
        p.Children.Add(new TextBlock { Text = title, FontFamily = new("Georgia"), FontSize = 23 });
        w.Content = p;
        w.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) w.DialogResult = false; };
        return w;
    }
    void Choose()
    {
        modal = true;
        var w = Dialog("Choose a deal", 360, kind == Kind.Spider ? 270 : 220);
        var p = (StackPanel)w.Content;
        var field = new TextBox { Text = Session.Deal.ToString(), Margin = new(0, 15, 0, 10), FontSize = 20 };
        p.Children.Add(field);
        var suitPicker = new ComboBox { ItemsSource = new[] { 1, 2, 4 }, SelectedItem = Session.Board.Suits, Margin = new(0, 0, 0, 12) };
        if (kind == Kind.Spider)
            p.Children.Add(suitPicker);
        var button = Button("Deal", () => { if (int.TryParse(field.Text, out int n) && n >= 1 && n <= 999999) w.DialogResult = true; });
        p.Children.Add(button);
        field.TextChanged += (_, _) => button.IsEnabled = int.TryParse(field.Text, out int n) && n >= 1 && n <= 999999;
        field.SelectAll();
        w.Loaded += (_, _) => field.Focus();
        bool yes = w.ShowDialog() == true;
        modal = false;
        if (yes)
            NewDeal(int.Parse(field.Text), kind == Kind.Spider ? (int)suitPicker.SelectedItem : null);
    }
    internal void Switch(Kind k)
    {
        if (tutorial != null || k == kind)
            return;
        Save();
        kind = k;
        visited.Add(k);
        table.Clear();
        hintIndex = 0;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(preference)!);
            File.WriteAllText(preference, kind.ToString());
        }
        catch (Exception e) { message.Text = e.Message; }
        Save();
        Refresh();
        if (help != null)
            UpdateAux(help, true, k);
        if (stats != null)
            UpdateAux(stats, false, k);
    }
    void Hint()
    {
        if (Blocked)
            return;
        var moves = Session.Board.Moves();
        if (moves.Count == 0)
        {
            Status("No moves left. Try Undo or New Deal.");
            return;
        }
        var m = moves[hintIndex++ % moves.Count];
        Session.Hints++;
        Save();
        table.Selected = m == Move.Draw ? null : (m.From, m.Count);
        table.HintTarget = m == Move.Draw ? new(Zone.Stock) : m.To;
        message.Text = store.Error.Length > 0 ? store.Error : m == Move.Draw ? "Draw from the stock." : $"Move {new Card(Session.Board.Stack(m.From)[^m.Count])} to {m.To}.";
        table.InvalidateVisual();
    }
    readonly Grid viewport = new();
    TutorialView? tutorial;
    internal void Teach(Kind selected)
    {
        if (modal || tutorial != null) return;
        Tutorial lesson;
        try { lesson = Tutorial.Load(selected); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            MessageBox.Show(this, $"The {Name(selected)} tutorial is missing or invalid. Reinstall Solitaire to restore the lesson. Your game is unchanged.",
                "Cannot open tutorial", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        playClock.Reset();
        tutorial = new(this, lesson);
        tutorial.SetBinding(LayoutTransformProperty, new System.Windows.Data.Binding("LayoutTransform") { Source = root });
        root.Visibility = Visibility.Collapsed;
        viewport.Children.Add(tutorial);
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        tutorial.Table.Focus();
    }

    internal void ExitTutorial()
    {
        if (tutorial == null) return;
        tutorial.Stop();
        viewport.Children.Remove(tutorial);
        tutorial = null;
        root.Visibility = Visibility.Visible;
        playClock.Reset();
        table.Focus();
        CommandManager.InvalidateRequerySuggested();
    }

    internal void ShowDesigns()
    {
        if (designWindow == null)
        {
            designWindow = new DesignWindow(Designs) { Owner = this };
            BindIcon(designWindow);
            designWindow.Closed += (_, _) => designWindow = null;
            designWindow.Show();
        }
        if (designWindow.WindowState == WindowState.Minimized) designWindow.WindowState = WindowState.Normal;
        designWindow.Activate();
    }

    void Keys(object sender, KeyEventArgs e)
    {
        if (!modal && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.OemComma)
        {
            ShowDesigns();
            e.Handled = true;
            return;
        }
        if (tutorial != null)
        {
            if (e.Key == Key.Escape) ExitTutorial();
            e.Handled = e.Key == Key.Escape || Keyboard.Modifiers.HasFlag(ModifierKeys.Control) || e.Key == Key.F1;
            return;
        }
        if (e.Key == Key.Escape)
        {
            table.Clear();
            e.Handled = true;
            return;
        }
        if (!modal && Keyboard.Modifiers == ModifierKeys.Control && e.Key >= Key.D1 && e.Key <= Key.D8)
        {
            Switch((Kind)(e.Key - Key.D1));
            e.Handled = true;
        }
    }
    internal void Library()
    {
        modal = true;
        var w = Dialog("Game Library", 880, 535);
        w.ResizeMode = ResizeMode.CanResize;
        var p = (StackPanel)w.Content;
        w.Content = null;
        w.MaxWidth = SystemParameters.WorkArea.Width;
        w.MaxHeight = SystemParameters.WorkArea.Height;
        w.Content = new Viewbox { StretchDirection = StretchDirection.DownOnly, Child = p };
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Rows = 2, Margin = new(0, 15, 0, 0) };
        bool teaching = false;
        Kind? chosen = null;
        var heading = (TextBlock)p.Children[0];
        p.Children.Remove(heading);
        var row = new DockPanel();
        var toggle = new Button { VerticalAlignment = VerticalAlignment.Center };
        toggle.Click += (_, _) => { teaching = !teaching; Populate(); };
        DockPanel.SetDock(toggle, Dock.Right);
        row.Children.Add(toggle);
        row.Children.Add(heading);
        p.Children.Add(row);
        p.Children.Add(grid);
        void Populate()
        {
            heading.Text = teaching ? "Choose a Tutorial" : "Game Library";
            toggle.Content = teaching ? "Back to Games" : "Show Me How to Play";
            System.Windows.Automation.AutomationProperties.SetName(toggle, (string)toggle.Content);
            grid.Children.Clear();
            foreach (var k in Enum.GetValues<Kind>())
            {
                var session = sessions[k];
                var tile = new StackPanel { Width = 170 };
                tile.Children.Add(new MiniTable(k));
                tile.Children.Add(new TextBlock { Text = Name(k) + (teaching ? "    ▷" : $"    Ctrl+{(int)k + 1}"), FontFamily = new("Georgia"), FontSize = 16, Margin = new(0, 8, 0, 5) });
                tile.Children.Add(new TextBlock { Text = teaching ? "Start tutorial" : session.Cleared || !visited.Contains(k) ? "No active deal" : $"{(session.Board.Won ? "Won" : session.Active ? "In progress" : "Ready")} · #{session.Deal}", Foreground = TableSurface.Brush("#FFD180") });
                tile.Children.Add(new TextBlock { Text = new[] { "Intermediate", "Easy to medium", "Easy to hard", "Easy to medium", "Easy", "Intermediate", "Hard", "Easy" }[(int)k] + " · " + (teaching ? "Practice" : session.History.Count == 0 ? "No results" : Metrics.From(session.History).Rate), FontSize = 10, Margin = new(0, 6, 0, 0) });
                var button = Button((teaching ? "Start tutorial " : "") + Name(k), () => { chosen = k; w.Close(); });
                button.Content = tile;
                button.Margin = new(5);
                if (k == kind)
                {
                    button.BorderBrush = TableSurface.Brush("#FFD180");
                    button.BorderThickness = new(1.5);
                }
                grid.Children.Add(button);
            }
        }
        Populate();
        w.ShowDialog();
        modal = false;
        if (chosen is Kind choice)
        {
            if (teaching) Teach(choice);
            else Switch(choice);
        }
        Refresh(false);
    }
    void About(Window owner)
    {
        if (modal || tutorial != null) return;
        modal = true;
        try { new AboutWindow { Owner = owner, Icon = Icon }.ShowDialog(); }
        finally { modal = false; playClock.Reset(); }
    }

    void BindIcon(Window window) => window.SetBinding(IconProperty,
        new System.Windows.Data.Binding(nameof(Icon)) { Source = this, Mode = System.Windows.Data.BindingMode.OneWay });

    internal void Auxiliary(bool guide)
    {
        var existing = guide ? help : stats;
        if (existing != null)
        {
            UpdateAux(existing, guide, kind);
            existing.Activate();
            return;
        }
        var w = new Window { Title = guide ? "Solitaire Help" : "Solitaire Statistics", Width = guide ? 600 : 690, Height = guide ? 670 : 490, MinWidth = guide ? 490 : 630, MinHeight = guide ? 380 : 410, Background = TableSurface.Brush("#303030"), Foreground = Foreground };
        BindIcon(w);
        if (guide)
            help = w;
        else
            stats = w;
        w.Closed += (_, _) => { if (guide) help = null; else stats = null; };
        UpdateAux(w, guide, kind);
        w.Show();
    }
    void ClearHistory(Window owner, Kind selected, int suits)
    {
        var session = sessions[selected];
        int count = session.History.Count;
        if (count == 0 || tutorial != null || modal) return;
        string name = Name(selected);
        string scope = selected == Kind.Spider
            ? " This includes all three difficulties (1, 2 and 4 suits), regardless of the filter." : "";
        var dialog = Dialog($"Clear {name} history and statistics?", 480);
        dialog.Owner = owner;
        var panel = (StackPanel)dialog.Content;
        ((TextBlock)panel.Children[0]).TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(new TextBlock
        {
            Text = $"This permanently deletes {count} finished {name} {(count == 1 ? "result" : "results")}.{scope} " +
                "Your current deal and all other games will stay unchanged.",
            TextWrapping = TextWrapping.Wrap, Margin = new(0, 12, 0, 16)
        });
        var cancel = Button("Cancel", () => dialog.DialogResult = false);
        cancel.IsDefault = true;
        cancel.IsCancel = true;
        panel.Children.Add(cancel);
        panel.Children.Add(Button("Clear History", () => dialog.DialogResult = true));
        dialog.Loaded += (_, _) => cancel.Focus();
        modal = true;
        try
        {
            if (dialog.ShowDialog() != true) return;
            if (!store.ClearHistory(session))
            {
                MessageBox.Show(owner, "Couldn’t save the change. Your history is unchanged.",
                    "Clear History", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            // Game Library is modal and reads these same sessions every time it opens.
            UpdateAux(owner, false, selected, suits);
        }
        finally { modal = false; }
    }

    static Style HistoryHeaderStyle()
    {
        var style = new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
        style.Setters.Add(new Setter(Control.BackgroundProperty, TableSurface.Brush("#202020")));
        style.Setters.Add(new Setter(Control.ForegroundProperty, TableSurface.Brush("#F4F1E9")));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, TableSurface.Brush("#444444")));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 1, 0)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 6, 10, 6)));
        return style;
    }
    void UpdateAux(Window w, bool guide, Kind selected, int suits = 0)
    {
        w.Tag = (selected, suits);
        var dock = new DockPanel { Margin = new(20) };
        w.Content = dock;
        var picker = new ComboBox { ItemsSource = Enum.GetValues<Kind>().Select(k => new KeyValuePair<Kind, string>(k, Name(k))), DisplayMemberPath = "Value", SelectedValuePath = "Key", SelectedValue = selected, Width = 190, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 0, 16) };
        var auxiliaryHeader = new DockPanel { Margin = new(0, 0, 0, 16) };
        DockPanel.SetDock(auxiliaryHeader, Dock.Top);
        dock.Children.Add(auxiliaryHeader);
        picker.Margin = new(0);
        if (!guide)
        {
            DockPanel.SetDock(picker, Dock.Right);
            auxiliaryHeader.Children.Add(picker);
            auxiliaryHeader.Children.Add(new TextBlock { Text = "Statistics", FontFamily = new("Georgia"), FontSize = 28 });
        }
        else
        {
            picker.Width = 165;
            System.Windows.Automation.AutomationProperties.SetName(picker, "Help game");
            var about = Button("About", () => About(w), "About Solitaire");
            DockPanel.SetDock(about, Dock.Right);
            auxiliaryHeader.Children.Add(about);
            var teach = Button("Show Me How to Play", () => { w.Close(); Teach(selected); });
            DockPanel.SetDock(teach, Dock.Right);
            auxiliaryHeader.Children.Add(teach);
            auxiliaryHeader.Children.Add(picker);
        }
        picker.SelectionChanged += (_, _) => UpdateAux(w, guide, (Kind)picker.SelectedValue, suits);
        if (guide)
        {
            HelpGuide.AddTo(dock, selected);
            return;
        }
        if (selected == Kind.Spider)
        {
            var filter = new ComboBox { ItemsSource = new[] { "All suits", "1 suit", "2 suits", "4 suits" }, SelectedIndex = suits == 0 ? 0 : suits == 1 ? 1 : suits == 2 ? 2 : 3, Margin = new(0, 0, 0, 12) };
            DockPanel.SetDock(filter, Dock.Top);
            dock.Children.Add(filter);
            filter.SelectionChanged += (_, _) => UpdateAux(w, false, selected, new[] { 0, 1, 2, 4 }[filter.SelectedIndex]);
        }
        var rows = sessions[selected].History.Where(r => selected != Kind.Spider || suits == 0 || r.Suits == suits).ToList();
        var footer = new DockPanel { Margin = new(0, 12, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);
        var clear = Button(selected == Kind.Spider ? "Clear All Spider History…" : $"Clear {Name(selected)} History…",
            () => ClearHistory(w, selected, suits));
        clear.IsEnabled = sessions[selected].History.Count > 0;
        DockPanel.SetDock(clear, Dock.Right);
        footer.Children.Add(clear);
        footer.Children.Add(new TextBlock
        {
            Text = $"{rows.Count} {(rows.Count == 1 ? "result" : "results")}",
            VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.LightGray
        });
        var m = Metrics.From(rows);
        var metrics = new StackPanel { Margin = new(0, 0, 0, 15) };
        var firstMetrics = new System.Windows.Controls.Primitives.UniformGrid { Columns = 5 };
        var secondMetrics = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4 };
        metrics.Children.Add(firstMetrics);
        metrics.Children.Add(secondMetrics);
        DockPanel.SetDock(metrics, Dock.Top);
        dock.Children.Add(metrics);
        string[] labels = ["Wins", "Losses", "Win rate", "Current streak", "Best streak", "Fastest win", "Average win", "Fewest moves", "Total time"];
        string[] values = [m.Wins.ToString(), m.Losses.ToString(), m.Rate, m.Current, $"{m.Best} W", m.Fastest.HasValue ? Time(m.Fastest.Value) : "—", m.Average.HasValue ? Time(m.Average.Value) : "—", m.Fewest?.ToString() ?? "—", Time(m.Total)];
        for (int i = 0; i < labels.Length; i++)
        {
            var p = new StackPanel { Margin = new(2, 4, 0, 4) };
            p.Children.Add(new TextBlock { Text = labels[i], FontSize = 11, Foreground = Brushes.LightGray });
            p.Children.Add(new TextBlock { Text = values[i], FontSize = 22 });
            (i < 5 ? firstMetrics : secondMetrics).Children.Add(p);
        }
        if (rows.Count == 0)
            dock.Children.Add(new TextBlock { Text = sessions[selected].History.Count == 0
                ? "Finished games will appear here." : "No results match this suit filter.", Margin = new(0, 25, 0, 0) });
        else
            dock.Children.Add(new DataGrid { Background = TableSurface.Brush("#202020"), RowBackground = TableSurface.Brush("#202020"), AlternatingRowBackground = TableSurface.Brush("#292929"), GridLinesVisibility = DataGridGridLinesVisibility.None, HeadersVisibility = DataGridHeadersVisibility.Column, BorderThickness = new(0), RowHeight = 28, ColumnHeaderStyle = HistoryHeaderStyle(), IsReadOnly = true, AutoGenerateColumns = true, Foreground = TableSurface.Brush("#F4F1E9"), ItemsSource = rows.AsEnumerable().Reverse().Select(r => new { Finished = r.Finished.LocalDateTime.ToString("g"), r.Deal, Result = r.Won ? "Won" : "Lost", Time = Time(r.Seconds), r.Moves, r.Hints, r.Undos }), HorizontalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
public sealed class MiniTable(Kind kind) : FrameworkElement
{
    protected override Size MeasureOverride(Size available) => new(170, 80);
    protected override void OnRender(DrawingContext d)
    {
        var colors = new[] { "#0E574E", "#244585", "#752640", "#875229", "#453887", "#215C75", "#703663", "#36662E" };
        d.DrawRoundedRectangle(TableSurface.Brush(colors[(int)kind]), null, new(0, 0, 170, 80), 5, 5);
        d.PushTransform(new ScaleTransform(170.0 / 228, 80.0 / 106));
        void Mini(double x, double y, double width, int index, bool back, bool covered)
        {
            var rect = new Rect(x - width / 2, y, width, width * 1.38);
            d.DrawRoundedRectangle(back ? TableSurface.Brush("#13253A") : Brushes.Ivory, new Pen(back ? Brushes.LightGray : Brushes.Gray, .7), rect, 2, 2);
            if (back)
            {
                rect.Inflate(-2, -2);
                d.DrawRoundedRectangle(null, new Pen(TableSurface.Brush("#AAFFD180"), .6), rect, 1, 1);
            }
            else
            {
                var c = new Card((index * 17 + 2) % 52);
                var text = new System.Windows.Media.FormattedText(c.Symbol, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Symbol"), covered ? 8 : width * .61, c.Red ? TableSurface.Brush("#C91D38") : TableSurface.Brush("#13253A"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
                d.DrawText(text, new Point(x - text.Width / 2, y + (covered ? 0 : width * .18)));
            }
        }
        var b = Board.Deal(kind, 1);
        if (b.Peaks)
        {
            var slots = b.Slots();
            double width = kind == Kind.Pyramid ? 19 : 18;
            for (int i = 0; i < slots.Count; i++)
            {
                var p = slots[i];
                Mini(114 + (p.X - (kind == Kind.Pyramid ? 6 : 9)) * (width + 2) / 2, 12 + p.Row * (kind == Kind.Pyramid ? 9 : 18), width, i, kind == Kind.TriPeaks && !b.Exposed(i), !b.Exposed(i));
            }
        }
        else
        {
            int n = b.Columns.Count;
            double width = 196.0 / n - 3;
            for (int i = 0; i < n; i++)
            {
                int depth = kind == Kind.Yukon ? (i == 0 ? 0 : i + 4) : kind == Kind.FortyThieves ? 3 : kind == Kind.Golf ? 4 : kind == Kind.Klondike ? i : i < 4 ? 5 : 4;
                int hidden = kind == Kind.Yukon ? i : kind is Kind.Klondike or Kind.Spider ? depth : 0;
                for (int j = 0; j <= depth; j++)
                    Mini(114 + (i - (n - 1) / 2.0) * (width + 3), (kind == Kind.FortyThieves ? 24 : 13) + j * (kind == Kind.Yukon ? 5.8 : 9), width, i + j * 2, j < hidden, j < depth);
            }
        }
        d.Pop();
    }
}
