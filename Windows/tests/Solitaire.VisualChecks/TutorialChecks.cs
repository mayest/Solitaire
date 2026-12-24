using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using Solitaire.Core;
using Solitaire.Wpf;

sealed partial class VisualChecks
{
    static TutorialView View(Grid viewport) => viewport.Children.OfType<TutorialView>().Single();

    void CheckTutorialScaling(MainWindow window, Grid viewport)
    {
        foreach (double scale in new[] { 1, 1.5, 2 })
        foreach (var size in new[] { new Size(1090,805), new Size(850,650) })
        {
            foreach (var kind in Enum.GetValues<Kind>())
            {
                VisualTreeHelper.SetRootDpi(viewport, new(1, 1));
                window.Teach(kind);
                VisualTreeHelper.SetRootDpi(viewport, new(scale, scale));
                var v = View(viewport);
                v.Table.MotionPreference = () => false;
                for (int i = 0; i <= v.Practice.Lesson.Moves.Count; i++)
                {
                    v.Navigate(i);
                    viewport.Measure(size);
                    viewport.Arrange(new Rect(size));
                    viewport.UpdateLayout();
                    string name = $"Lesson-{kind}-{i}-{scale*100}-{size.Width}";
                    if (i == 0 || (kind == Kind.Yukon && i == 8) || (kind == Kind.Klondike && i == 6))
                        Capture(viewport, name);
                    Check(VisualTreeHelper.GetDpi(v.Table).DpiScaleX == scale, name + " DPI");
                    Check(v.Table.Targets.Count > 0 && v.Table.Targets.Values.All(r => new Rect(v.Table.RenderSize).Contains(r)), name + " piles");
                    foreach (var button in Descendants(v).OfType<Button>().Where(b => b.Visibility == Visibility.Visible))
                    {
                        var rect = button.TransformToAncestor(v).TransformBounds(new Rect(button.RenderSize));
                        var board = v.Table.TransformToAncestor(v).TransformBounds(new Rect(v.Table.RenderSize));
                        Check(rect.Width > 0 && new Rect(size).Contains(rect) && !rect.IntersectsWith(board), name + " " + button.Content);
                    }
                    CheckLessonDrop(v, name);
                }
                if (scale == 1 && size.Width == 850)
                {
                    v.Navigate(0);
                    for (int i = 0; i < v.Practice.Lesson.Moves.Count; i++)
                    {
                        viewport.UpdateLayout();
                        var move = v.Practice.Lesson.Moves[i];
                        v.Table.AccessibleClick(move.From, move.Count);
                        if (v.Practice.Index == i) v.Table.AccessibleClick(move.To, 1);
                        Check(v.Practice.Index == i + 1, $"Input {kind} step {i+1}");
                    }
                    Check(v.Table.InputBlocked, "input after completion");
                }
                window.ExitTutorial();
            }
            Console.WriteLine($"100 tutorial positions passed at {scale:P0}, {size}");
        }
    }

    static void Invoke(DependencyObject root, string name)
    {
        var button = Descendants(root).OfType<Button>().Single(b => b.IsVisible &&
            (b.Content as string == name || (b.Content is not string && AutomationProperties.GetName(b) == name)));
        Check(button.IsEnabled, name + " disabled");
        ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
    }

    async Task CheckPractice(MainWindow w, Grid viewport, string profile)
    {
        async Task Press(string name)
        {
            Invoke(View(viewport), name);
            await Task.Delay(120);
        }
        async Task RoundTrip()
        {
            string snapshot = Session.Encode(w.Session);
            w.Teach(Kind.Klondike);
            await Task.Delay(120);
            await Press("Next");
            await Press("Exit Tutorial");
            Check(Session.Encode(w.Session) == snapshot, "parked session changed");
        }

        if (w.Session.Board.Won) await RoundTrip();
        w.Switch(Kind.Golf);
        foreach (var m in Tutorial.Load(Kind.Golf).Moves.Take(4)) w.Play(m);
        var s = w.Session;
        Check(s.Moves == 4 && s.Board.Score == 4 && new Card(s.Board.Waste[^1]).ToString() == "9♣" && s.CanUndo, "Golf setup");
        w.TogglePause();
        await RoundTrip();
        Check(w.Blocked, "pause lost");
        w.TogglePause();
        var original = Session.Encode(s);
        var launch = ChooseTutorial();
        w.Library();
        await launch;
        await Task.Delay(250);
        var view = View(viewport);
        Check(view.Practice.Board.Kind == Kind.Yukon, "wrong library game");
        view.Table.MotionPreference = () => true;
        await Press("Show Me");
        await Task.Delay(300);
        Check(view.Demonstrating && view.Practice.Index == 0, "flight");
        Capture(viewport, "Lesson-Flight");
        await Task.Delay(850);
        Check(view.Practice.Index == 1, "demonstration");
        await Press("‹  Previous");
        await Press("Auto Play");
        await Task.Delay(10400);
        Check(view.Practice.Index == 1, "opening delay");
        await Task.Delay(7150);
        Check(view.Practice.Index == 2, "later delay");
        await Press("Pause");
        Check(!view.Demonstrating, "pause");
        await Press("Start Over");
        await Press("Show Me");
        Check(Session.Encode(w.Session) == original, $"Golf changed in practice (clock {s.Seconds})");
        await Press("Exit Tutorial");
        Check(Session.Encode(w.Session) == original, "Golf changed on return");
        await Task.Delay(1100);
        Check(view.Practice.Index == 0, "exit during flight");
        Check(w.Session.CanUndo && w.Session == s, "lost undo");
        w.Auxiliary(true);
        await Task.Delay(200);
        Invoke(Windows.OfType<Window>().Single(x => x.Title == "Tim’s Royal Solitaire Help"), "Show Me How to Play");
        await Task.Delay(250);
        Check(View(viewport).Practice.Board.Kind == Kind.Golf, "Help");
        var golf = View(viewport);
        golf.Table.MotionPreference = () => false;
        await Press("Show Me");
        Check(!golf.Table.Animating, "reduced motion flight");
        await Task.Delay(400);
        Check(golf.Practice.Index == 1, "reduced motion");
        golf.Navigate(golf.Practice.Lesson.Moves.Count);
        await Task.Delay(150);
        await Press("Return to Game");
        w.Switch(Kind.Yukon);
        w.Session.End();
        w.Refresh();
        await RoundTrip();
        Check(w.Session.Cleared, "cleared board lost");
        w.Switch(Kind.Golf);
        original = Session.Encode(s);
        w.Teach(Kind.Spider);
        await Task.Delay(100);
        await Press("Auto Play");
        w.Close();
        var reopened = new MainWindow(profile);
        Check(Session.Encode(reopened.Session) == original, "practice leaked on relaunch");
        reopened.Close();
        Console.WriteLine("Library, Help, navigation, playback, cancellation, parked sessions and relaunch passed.");

        async Task ChooseTutorial()
        {
            await Task.Delay(450);
            var library = Windows.OfType<Window>().Single(x => x.Title == "Game Library");
            try
            {
                Invoke(library, "Show Me How to Play");
                await Task.Delay(250);
                Invoke(library, "Back to Games");
                await Task.Delay(150);
                Invoke(library, "Show Me How to Play");
                await Task.Delay(150);
                Invoke(library, "Start tutorial Yukon");
            }
            catch { library.Close(); throw; }
        }
    }
}
