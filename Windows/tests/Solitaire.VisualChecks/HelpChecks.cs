using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Solitaire.Core;
using Solitaire.Wpf;

sealed partial class VisualChecks
{
    async Task CheckHelp(string profile)
    {
        var window = new MainWindow(profile);
        window.Show();
        window.Auxiliary(true);
        await Task.Delay(250);
        var help = Windows.OfType<Window>().Single(w => w.Title == "Tim’s Royal Solitaire Help");
        ComboBox[] Selectors() => Descendants(help).OfType<ComboBox>().ToArray();
        string Text()
        {
            help.UpdateLayout();
            var doc = Descendants(help).OfType<FlowDocumentScrollViewer>().Single().Document;
            var text = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
            Check(!new[] { "{", "}", "⌘", "My Image", "Choose Image", "custom back" }.Any(t => text.Contains(t, StringComparison.OrdinalIgnoreCase)), text);
            return text;
        }
        foreach (var kind in Enum.GetValues<Kind>())
        {
            Selectors()[0].SelectedValue = kind;
            string text = Text();
            Check(text.Contains("Playing " + Tutorial.Name(kind)) && text.Contains("guided, step-by-step") &&
                text.Contains("statistics") && text.Length > 700, kind + " Help");
        }
        Check(window.Session.Board.Kind == Kind.FreeCell, "Help changed the game");
        var selector = Selectors()[1];
        Check(selector.Items.Count == 9, "Help page count");
        for (int i = 0; i < selector.Items.Count; i++)
        {
            selector.SelectedIndex = i;
            string text = Text();
            string title = (string)selector.SelectedItem;
            Check(text.Contains(HelpGuide.ReviewRequest) == (title == "Getting started"), "review invitation placement");
            if (title == "Card designs")
            {
                Check(text.Contains("Change Icon") && !text.Contains("Match current card design"), "shortcut instructions");
                Check(Deck.BuiltIn.All(d => text.Contains(d.Title)), "missing deck");
                Capture((FrameworkElement)VisualTreeHelper.GetChild(help, 0), "DesignGuide");
            }
            if (title == "Keyboard Shortcuts")
            {
                Check(text.Contains("Ctrl+Shift+Comma") && text.Contains("Ctrl+8") && text.Contains("F1"), "Windows keys");
                Capture((FrameworkElement)VisualTreeHelper.GetChild(help, 0), "Keyboard");
            }
        }
        help.Width = help.MinWidth;
        help.Height = help.MinHeight;
        window.Switch(Kind.Klondike);
        await Task.Delay(200);
        Check(Text().Contains("157036") && Text().Contains("Double-click"), "context or gestures");
        Capture((FrameworkElement)VisualTreeHelper.GetChild(help, 0), "NarrowGuide");
        Check(window.Session.Seconds == 0, "unplayed clock");
        window.Play(Move.Draw);
        await Task.Delay(2400);
        Check(window.Session.Seconds > 0, "clock with Help active");
        window.TogglePause();
        var saved = Session.Encode(window.Session);
        window.Close();
        var restored = new MainWindow(profile);
        Check(Session.Encode(restored.Session) == saved && !restored.Blocked, "paused save and reopen");
        int seconds = restored.Session.Seconds;
        restored.Show();
        await Task.Delay(2500);
        Check(restored.Session.Seconds > seconds, "clock resume without another move");
        restored.Close();
        Console.WriteLine("All game and general pages, shortcut guide, deck list, Help clock, autosave and resume passed.");
    }
}
