using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Solitaire.Core;
using Solitaire.Wpf;

sealed partial class VisualChecks
{
    static void CheckDropDistances()
    {
        Place source = new(Zone.Column), left = new(Zone.Column, 1), right = new(Zone.Column, 2);
        Place? Drop(double x, double y = 150, double leadX = 0, double dx = 100,
            Place? direct = null, bool both = false, double width = 100) =>
            DropTarget.Resolve(new(x, y), new(dx, 0), new(leadX - width / 2, 81, width, 138),
                source, direct, [source, left, right],
                p => new(p == left ? 200 : 310, 100, width, 138), p => both || p != right);
        Check(Drop(175) == left && Drop(174) == null, "25 DIP boundary");
        Check(Drop(180, 80) == null && Drop(180, 85) == left, "diagonal");
        Check(Drop(162, leadX: 105) == left && Drop(159, leadX: 105) == null, "grab offset");
        Check(Drop(190, dx: 8) == null && Drop(190, dx: 25) == left, "drag threshold");
        Check(Drop(320, direct: right) == left && Drop(320, direct: right, both: true) == right, "direct priority");
        Check(Drop(306, both: true) == right && Drop(305, leadX: 220, both: true) == right, "nearest");
        Check(Drop(305, leadX: 205, both: true) == left, "stable order");
        Check(Drop(230, 700, direct: left) == left && Drop(180, 700) == null, "extended column");
        Check(Drop(171, width: 160) == null && Drop(155, leadX: 105, width: 160) == null, "radius caps");
        Check(Drop(320, direct: source, both: true) == right, "ignore source");
    }

    void CheckFreeCellSnap(Grid viewport, TableSurface table, string name)
    {
        var lead = table.Outline(new(Zone.Column, 7));
        Place cell = new(Zone.Cell, 1);
        var slot = table.Outline(cell);
        Check(table.BeginPress(new(lead.X + lead.Width / 2, lead.Y + 2), 1), name + " pickup");
        var near = new Point(slot.X + slot.Width / 2, slot.Bottom + Math.Min(28, slot.Width * .25) - .1);
        table.DragTo(near);
        viewport.UpdateLayout();
        Check(table.ResolveDrop(near) == cell, name + " free cell snap");
        Check(table.ResolveDrop(new(near.X, slot.Bottom + slot.Width * .3)) == null, name + " overshoot");
        Capture(viewport, "Snap-" + name);
        table.Clear();
    }

    void CheckLessonDrop(TutorialView view, string name)
    {
        var practice = view.Practice;
        if (practice.Expected is not Move move || move == Move.Draw || move.From == move.To) return;
        var table = view.Table;
        int index = practice.Index;
        if (practice.Board.Kind == Kind.Pyramid) move = new(move.To, 1, move.From);
        var lead = table.LeadFrame(move.From, move.Count);
        var dest = table.Outline(move.To);
        var press = new Point(lead.X + lead.Width / 2, lead.Top + (practice.Board.Peaks ? lead.Height * .8 : 1));
        var near = new Point(dest.Left - .18 * dest.Width, dest.Y + dest.Height / 2);
        Check(table.BeginPress(press, 1), name + " pickup");
        table.DragTo(near);
        Check(table.ResolveDrop(near) == move.To, name + " snap " + move);
        table.ReleaseAt(near);
        Check(practice.Index == index + 1, name + " release");
    }

    void CheckHistoryWindow(MainWindow window, string profile)
    {
        window.Auxiliary(false);
        var stats = Windows.Cast<Window>().Single(w => w.Title == "Tim’s Royal Solitaire Statistics");
        stats.UpdateLayout();
        var store = new Store(profile, true);
        var active = window.Session;
        string initial = Session.Encode(active);
        ComboBox Picker() => Descendants(stats).OfType<ComboBox>().First();
        Picker().SelectedValue = Kind.Spider;
        stats.UpdateLayout();
        Descendants(stats).OfType<ComboBox>().Last().SelectedIndex = 3;
        stats.UpdateLayout();
        Button Clear() => Descendants(stats).OfType<Button>().Single(b => b.Content is string s && s.StartsWith("Clear "));
        void Execute(Button b) => ((RoutedCommand)b.Command).Execute(null, b);
        void Confirm(bool accept, string game)
        {
            var check = Dispatcher.InvokeAsync(() =>
            {
                var dialog = stats.OwnedWindows.Cast<Window>().Single(w => w.IsVisible);
                try
                {
                    var choices = Descendants(dialog).OfType<Button>().ToArray();
                    Check(choices[0].IsDefault && choices[0].IsCancel, "default to cancel");
                    string text = ((TextBlock)((StackPanel)dialog.Content).Children[1]).Text;
                    Check(text.Contains($"4 finished {game} results") && text.Contains("permanently"), text);
                    if (game == "Spider") Check(text.Contains("1, 2 and 4"), "all difficulties");
                    Capture((FrameworkElement)System.Windows.Media.VisualTreeHelper.GetChild(dialog, 0), "Clear" + game);
                    Execute(choices[accept ? 1 : 0]);
                }
                finally { if (dialog.IsVisible) dialog.Close(); }
            }, DispatcherPriority.ApplicationIdle);
            Execute(Clear());
            check.Task.GetAwaiter().GetResult();
            stats.UpdateLayout();
        }
        Check(Clear().IsEnabled && (string)Clear().Content == "Clear All Spider History…", "filtered clear");
        Capture((FrameworkElement)System.Windows.Media.VisualTreeHelper.GetChild(stats, 0), "FilteredSpider");
        Confirm(false, "Spider");
        Check(Clear().IsEnabled, "cancel");
        Confirm(true, "Spider");
        Check(!Clear().IsEnabled && store.Load(Kind.Spider)?.History.Count == 0, "inactive clear");
        Check(Session.Encode(active) == initial, "active game changed");
        Picker().SelectedValue = Kind.FreeCell;
        stats.UpdateLayout();
        Confirm(true, "FreeCell");
        Check(!Clear().IsEnabled && active.History.Count == 0 && store.Load(Kind.FreeCell)?.History.Count == 0, "active clear");
        stats.Close();
        var libraryCheck = Dispatcher.InvokeAsync(() =>
        {
            var library = window.OwnedWindows.Cast<Window>().Single(w => w.Title == "Game Library");
            try
            {
                Check(Descendants(library).OfType<TextBlock>().Count(t => t.Text.EndsWith("No results")) == 2,
                    "Library must reflect exactly two cleared games");
            }
            finally { library.Close(); }
        }, DispatcherPriority.ApplicationIdle);
        window.Library();
        libraryCheck.Task.GetAwaiter().GetResult();
        Console.WriteLine("Filtered Spider, cancel, active and inactive resets passed.");
    }
}
