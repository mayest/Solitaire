using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Solitaire.Core;

namespace Solitaire.Wpf;

internal static class HelpGuide
{
    internal const string ReviewRequest = "Enjoying Tim’s Royal Solitaire? If you installed it from the Microsoft Store, please consider leaving a rating or review on its Store page.";

    sealed record Section(string Heading, string Text, string[]? Items = null);
    sealed record Topic(string Id, string Title, Section[] Sections);

    static readonly Topic[] Topics = Load();
    static readonly Topic Shortcuts = new("keys", "Keyboard Shortcuts",
    [
        new("From the main window", "Return to the table before using these shortcuts. During a walkthrough, press Escape to return to your deal.",
            ["F1 — Help for the current game", "Ctrl+Shift+T — Show Me How to Play",
             "Ctrl+L — Game Library", "Ctrl+I — Statistics", "Ctrl+Shift+Comma — Card Designs",
             "Alt+F4 — Save and exit Tim’s Royal Solitaire"]),
        new("Playing a deal", "Use the Options arrow beside New Deal for more choices.",
            ["Ctrl+N — New Deal", "Ctrl+D — Choose Deal", "Ctrl+R — Restart Deal",
             "Ctrl+Z — Undo", "Ctrl+Shift+Z or Ctrl+Y — Redo", "Ctrl+Shift+H — Cycle through hints",
             "Ctrl+P — Pause or resume", "Escape — Clear a selection or exit a tutorial"]),
        new("Switch games", "Use the number keys above the letters.",
            Enum.GetValues<Kind>().Select(k => $"Ctrl+{(int)k + 1} — {MainWindow.Name(k)}").ToArray()),
        new("Playing with the keyboard", "With the table focused, use Left and Right to change piles. Use Up and Down to adjust the number of cards. Space selects a card or destination. Enter tries a double-click.")
    ]);

    static Topic[] Load()
    {
        using var stream = typeof(HelpGuide).Assembly.GetManifestResourceStream("Solitaire.HelpTopics")!;
        return JsonSerializer.Deserialize<Topic[]>(stream, JsonSerializerOptions.Web)!;
    }

    internal static void AddTo(DockPanel dock, Kind game)
    {
        var games = Enum.GetNames<Kind>().Select(n => n.ToLowerInvariant()).ToHashSet();
        var current = Topics.Single(t => t.Id == game.ToString().ToLowerInvariant());
        var pages = Topics.Where(t => !games.Contains(t.Id)).Prepend(current).Append(Shortcuts).ToArray();
        var selector = new ComboBox
        {
            ItemsSource = pages.Select(t => t == current ? "Game rules and strategies" : t.Title).ToArray(),
            SelectedIndex = 0, Margin = new(0, 0, 0, 8)
        };
        AutomationProperties.SetName(selector, "Help topic");
        DockPanel.SetDock(selector, Dock.Top);
        dock.Children.Add(selector);
        void ShowPage()
        {
            var topic = pages[selector.SelectedIndex];
            var doc = new FlowDocument { TextAlignment = TextAlignment.Left, PagePadding = new(8), FontFamily = new("Segoe UI"), FontSize = 14, Foreground = TextElement.GetForeground(dock) };
            doc.Blocks.Add(new Paragraph(new Run(topic == current ? "♠ Playing " + current.Title : topic.Title))
                { FontFamily = new("Georgia"), FontSize = 28, Margin = new(0, 0, 0, 10) });
            void ParagraphText(string text) => doc.Blocks.Add(new Paragraph(new Run(text)) { Margin = new(0, 0, 0, 8) });
            if (topic == current)
            {
                ParagraphText("Choose Show Me How to Play for a guided, step-by-step walkthrough. Practice leaves your statistics unchanged. Numbered examples played with Choose Deal count as regular games.");
            }
            if (topic.Id == "library")
                ParagraphText("Click the Options arrow beside New Deal for Choose Deal (Ctrl+D), Restart Deal (Ctrl+R) and Spider difficulty settings.");
            if (topic.Id == "designs")
            {
                ParagraphText("Press Ctrl+Shift+Comma or click Card Designs beside Statistics.");
                var icons = System.IO.Path.Combine(AppContext.BaseDirectory, "Icons");
                ParagraphText("The app always uses Royal Siam for its windows. The Windows installer includes 13 optional shortcut icons.");
                ParagraphText($"To customize a desktop shortcut, right-click it and choose Properties → Shortcut → Change Icon → Browse. Choose an .ico file in {icons}, then select Open, OK and Apply. Start and taskbar pins may keep Royal Siam even after repinning.");
            }
            if (topic.Id == "statistics") ParagraphText("Press Ctrl+I to open Statistics. The clock keeps running while Help, Statistics or Card Designs is active, unless the table is paused or minimized.");
            if (topic.Id == "start") ParagraphText("Tim’s Royal Solitaire saves locally after moves and when you close the main window (Alt+F4). Open Game Library (Ctrl+L) to resume another game.");
            foreach (var section in topic.Sections)
            {
                doc.Blocks.Add(new Paragraph(new Run(WindowsText(section.Heading))) { FontWeight = FontWeights.Bold, Margin = new(0, 10, 0, 5) });
                ParagraphText(WindowsText(section.Text));
                if (section.Items == null) continue;
                var list = new List { MarkerStyle = TextMarkerStyle.Disc, Padding = new(24, 0, 0, 0), Margin = new(0) };
                foreach (var item in section.Items)
                    list.ListItems.Add(new ListItem(new Paragraph(new Run(WindowsText(item))) { Margin = new(0, 0, 0, 4) }));
                doc.Blocks.Add(list);
            }
            if (topic.Id == "start") ParagraphText(ReviewRequest);
            if (dock.Children[^1] is FlowDocumentScrollViewer old) dock.Children.Remove(old);
            dock.Children.Add(new FlowDocumentScrollViewer { Document = doc, IsToolBarVisible = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }
        selector.SelectionChanged += (_, _) => ShowPage();
        ShowPage();
    }

    static string WindowsText(string text) => text.Replace("Solitaire", "Tim’s Royal Solitaire")
        .Replace("{Select}", "Click").Replace("{select}", "click")
        .Replace("{Double}", "Double-click").Replace("{double}", "double-click")
        .Replace("select All.", "select All suits.")
        .Replace("Auto-move safe cards", "Auto-move safe cards in the Options menu")
        .Replace("Use New Spider Deal", "Use New Spider Deal in the Options menu");
}
