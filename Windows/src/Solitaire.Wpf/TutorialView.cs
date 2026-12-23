using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Solitaire.Core;

namespace Solitaire.Wpf;

internal sealed class TutorialView : Grid
{
    static readonly Brush Gold = TableSurface.Brush("#FFD180");
    static readonly Brush Night = TableSurface.Brush("#092226");
    static readonly Brush Teal = TableSurface.Brush("#08766D");
    readonly TextBlock number = new() { FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Gold, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock title = new() { FontFamily = new("Georgia"), FontSize = 20, Margin = new(10,0,0,0) };
    readonly TextBlock note = new() { Foreground = Brushes.Silver, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock action = new() { FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Gold, Margin = new(0,6,0,6), TextWrapping = TextWrapping.Wrap };
    readonly TextBlock why = new() { FontSize = 14, MinHeight = 36, TextWrapping = TextWrapping.Wrap };
    readonly ProgressBar progress = new() { Height = 5, Foreground = Gold, Background = TableSurface.Brush("#284247"), Margin = new(12,0,12,0) };
    readonly Button previous, auto, show, next, back;
    CancellationTokenSource? playback;
    bool automatic;
    internal bool Demonstrating { get; private set; }
    internal Practice Practice { get; }
    internal TableSurface Table { get; }

    static Button Control(string label, Action run)
    {
        var button = new Button { Content = label, VerticalAlignment = VerticalAlignment.Center };
        button.Click += (_, _) => run();
        return button;
    }

    internal TutorialView(MainWindow owner, Tutorial lesson)
    {
        Practice = new(lesson);
        Table = new() { Host = owner, TutorialView = this };
        var kind = Practice.Board.Kind;
        RowDefinitions.Add(new() { Height = new GridLength(69) });
        RowDefinitions.Add(new());
        RowDefinitions.Add(new() { Height = GridLength.Auto });

        var header = new DockPanel { Margin = new(26,0,23,0), VerticalAlignment = VerticalAlignment.Center };
        var exit = Control("Exit Tutorial", owner.ExitTutorial);
        var reset = Control("Start Over", () => Navigate(0));
        DockPanel.SetDock(exit, Dock.Right);
        DockPanel.SetDock(reset, Dock.Right);
        header.Children.Add(exit);
        header.Children.Add(reset);
        header.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M0,8 L15,1 30,8 15,15 Z M6,13 L15,17 24,13 24,19 Q15,25 6,19 Z M2,9 L4,9 4,23 2,23 Z"),
            Fill = Gold, VerticalAlignment = VerticalAlignment.Center, Margin = new(0,0,16,0)
        });
        var names = new StackPanel();
        names.Children.Add(new TextBlock { Text = MainWindow.Name(kind), FontSize = 23, FontFamily = new("Georgia") });
        names.Children.Add(new TextBlock { Text = $"TUTORIAL   ·   DEAL #{lesson.Deal}" + (kind == Kind.Spider ? "   ·   1 SUIT" : ""),
            FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Gold });
        header.Children.Add(names);
        Children.Add(new Border { Background = Night, Child = header });
        SetRow(Table, 1);
        Children.Add(Table);

        var footer = new StackPanel { Margin = new(26,12,26,10) };
        var heading = new DockPanel();
        DockPanel.SetDock(note, Dock.Right);
        heading.Children.Add(note);
        heading.Children.Add(number);
        heading.Children.Add(title);
        footer.Children.Add(heading);
        footer.Children.Add(action);
        footer.Children.Add(why);
        var controls = new DockPanel { Margin = new(0,5,0,0) };
        previous = Control("‹  Previous", () => Navigate(Practice.Index - 1));
        auto = Control("Auto Play", () => Play(true));
        show = Control("Show Me", () => Play(false));
        show.Background = Teal;
        next = Control("Next", () => Navigate(Practice.Index + 1));
        back = Control("Return to Game", owner.ExitTutorial);
        back.Background = Teal;
        controls.Children.Add(previous);
        foreach (var button in new[] { back, next, show, auto })
        {
            DockPanel.SetDock(button, Dock.Right);
            controls.Children.Add(button);
        }
        controls.Children.Add(progress);
        footer.Children.Add(controls);
        var panel = new Border { Background = Night, Child = footer };
        SetRow(panel, 2);
        Children.Add(panel);
        Update();

    }

    void Update()
    {
        var lesson = Practice.Lesson;
        int i = Practice.Index;
        bool done = Practice.Expected == null;
        number.Text = done ? "✓  Lesson complete" : $"STEP {i+1} OF {lesson.Steps.Count}";
        number.FontSize = done ? 18 : 11;
        title.Text = done ? "" : lesson.Steps[i].Title;
        note.Text = i == 0 ? "Practice only · No stats" : "";
        action.Text = done ? lesson.Summary : lesson.Steps[i].Action;
        why.Text = done ? "Your original game is waiting for you." :
            Practice.Feedback.Length > 0 ? Practice.Feedback : (i == 0 ? lesson.Goal + " " : "") + lesson.Steps[i].Why;
        progress.Maximum = lesson.Steps.Count;
        progress.Value = i;
        previous.IsEnabled = i > 0;
        show.IsEnabled = next.IsEnabled = !Demonstrating;
        auto.Content = automatic ? "Pause" : "Auto Play";
        auto.Visibility = show.Visibility = next.Visibility = done ? Visibility.Collapsed : Visibility.Visible;
        back.Visibility = done ? Visibility.Visible : Visibility.Collapsed;
        Table.Selected = null;
        Table.HintTarget = null;
        if (Practice.Expected is Move m)
        {
            if (m != Move.Draw) Table.Selected = (m.From, m.Count);
            Table.HintTarget = m == Move.Draw ? m.From : m.To;
        }
        Table.InvalidateVisual();
    }

    internal void Stop()
    {
        if (playback == null) return;
        playback.Cancel();
        playback.Dispose();
        playback = null;
        automatic = Demonstrating = false;
        Table.Clear();
        Update();
    }

    void Change(Action change)
    {
        var before = Practice.Board;
        int index = Practice.Index;
        change();
        Table.Clear();
        if (Practice.Index == index + 1) Table.AnimateFrom(before);
        Update();
    }

    internal void Navigate(int index)
    {
        Stop();
        Change(() => Practice.Seek(index));
    }

    internal void Click(Place place, int count, bool twice)
    {
        if (Demonstrating) return;
        Stop();
        Change(() => Practice.Click(place, count, twice));
    }

    internal void Retry() => Change(Practice.Retry);

    internal void TryDrop(Move move)
    {
        if (Demonstrating) return;
        Stop();
        Change(() => Practice.TryMove(move));
    }

    async void Play(bool continuous)
    {
        bool pause = continuous && automatic;
        Stop();
        if (pause || Practice.Expected == null) return;
        automatic = continuous;
        playback = new();
        var token = playback.Token;
        Practice.Seek(Practice.Index);
        Update();
        try
        {
            do
            {
                if (continuous)
                    await Task.Delay(Practice.Index == 0 ? 9000 : 6000, token);
                token.ThrowIfCancellationRequested();
                Demonstrating = true;
                Table.Clear();
                Update();
                bool motion = Table.MotionPreference();
                if (motion && Practice.Expected != Move.Draw) Table.StartFlight();
                await Task.Delay(motion ? 1050 : 300, token);
                token.ThrowIfCancellationRequested();
                Demonstrating = false;
                Change(() => Practice.Seek(Practice.Index + 1));
            } while (continuous && Practice.Expected != null);
            playback.Dispose();
            playback = null;
            automatic = false;
            Update();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
