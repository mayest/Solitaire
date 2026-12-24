using System.Windows;
using System.Windows.Controls;
using Solitaire.Core;
using Solitaire.Wpf;

sealed partial class VisualChecks
{
    // Opt-in interactive test. Only send keys while the synthetic window has focus.
    async Task CheckKeys(string profile)
    {
        var w = new MainWindow(profile);
        w.Show();
        var viewport = (Grid)w.Content;
        var table = Descendants(viewport).OfType<TableSurface>().Single();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        async Task Press(string keys)
        {
            w.Activate();
            table.Focus();
            await Task.Delay(150);
            Check(w.IsActive && table.IsKeyboardFocusWithin, "Test window lost focus before " + keys);
            shell.SendKeys(keys);
            await Task.Delay(300);
        }
        async Task Open(string keys, string title)
        {
            await Press(keys);
            var dialog = Windows.Cast<Window>().SingleOrDefault(x => x.IsVisible && x.Title == title);
            Check(dialog != null, keys + " failed to open " + title);
            dialog!.Close();
            await Task.Delay(120);
        }
        await Open("{F1}", "Tim’s Royal Solitaire Help");
        await Open("^l", "Game Library");
        await Open("^d", "Choose a deal");
        await Open("^i", "Tim’s Royal Solitaire Statistics");
        await Open("^+,", "Card Designs");
        await Press("^+t");
        Check(View(viewport).Practice.Board.Kind == Kind.FreeCell, "tutorial");
        Check(w.IsActive, "Lost tutorial focus");
        shell.SendKeys("{ESC}");
        await Task.Delay(300);
        Check(!viewport.Children.OfType<TutorialView>().Any(), "exit tutorial");
        for (int i = 8; i >= 1; i--)
        {
            await Press("^" + i);
            Check((int)w.Session.Board.Kind == i - 1, "game " + i);
        }
        Console.WriteLine("Help, Library, Choose Deal, Statistics, Designs, walkthrough, Escape and all game keys passed");
        await Press("^6");
        int column = table.Targets.Keys.ToList().IndexOf(new Place(Zone.Column, 2));
        for (int i = 0; i < column; i++) await Press("{RIGHT}");
        await Press("{UP}");
        await Press(" ");
        Check(table.Selected?.Count == 2, "increase moving group");
        await Press("{ESC}");
        await Press("{DOWN}");
        await Press(" ");
        Check(table.Selected?.Count == 1, "decrease moving group");
        await Press("{ESC}");
        for (int i = 0; i < column; i++) await Press("{LEFT}");
        await Press("^1");
        await Press("{RIGHT}");
        await Press("{LEFT}");
        await Press(" ");
        Check(table.Selected?.Place == new Place(Zone.Column, 0), "table navigation");
        await Press("{ESC}");
        Check(table.Selected == null, "clear selection");
        await Press("{ENTER}");
        Check(w.Session.CanUndo, "Enter");
        foreach (var redo in new[] { "^y", "^+z" })
        {
            await Press("^z");
            Check(w.Session.CanRedo, "undo");
            await Press(redo);
            Check(!w.Session.CanRedo && w.Session.CanUndo, redo);
        }
        await Press("^p");
        Check(w.Blocked, "pause");
        await Press("^p");
        Check(!w.Blocked, "resume");
        await Press("^+h");
        Check(w.Session.Hints == 1, "hint");
        await Open("^r", "End and deal?");
        await Open("^n", "End and deal?");
        var expected = w.Session;
        await Press("%{F4}");
        Check(!w.IsVisible, "quit");
        var restored = new MainWindow(profile);
        Check(Session.Encode(restored.Session) == Session.Encode(expected), "save on exit");
        restored.Close();
        Console.WriteLine("Table keys, Undo, both Redo keys, Pause, Hint, Restart, New Deal and Alt+F4 save passed");
    }
}
