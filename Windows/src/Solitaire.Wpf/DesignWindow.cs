using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Solitaire.Wpf;

internal sealed class DeckPreview : FrameworkElement
{
    readonly CardDesigns designs;
    internal DeckPreview(CardDesigns designs)
    {
        this.designs = designs;
        Width = 648;
        Height = 211;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        AutomationProperties.SetName(this, "King, queen, jack, four, overlapping ten, nine and ace, and card back");
    }
    protected override void OnRender(DrawingContext d)
    {
        d.DrawRoundedRectangle(TableSurface.Brush("#0E574E"), null, new Rect(RenderSize), 14, 14);
        int[] cards = [12,24,49,29,9,21,0];
        for (int i = 0; i < cards.Length; i++)
            CardPainter.Draw(d,this,designs,cards[i],new(18+104*Math.Min(i,4), i < 4 ? 66 : 18+24*(i-4),92,127),
                strip: i is 4 or 5, step: 24);
        CardPainter.Draw(d,this,designs,0,new(538,66,92,127),back: true);
    }
}

internal sealed class DesignWindow : Window
{
    readonly CardDesigns designs;
    readonly DeckPreview preview;
    readonly ComboBox faces = new(), backs = new(), icons = new();
    readonly TextBlock faceCount = new(), backCount = new(), iconCount = new();
    readonly Image iconPreview = new() { Width = 48, Height = 48, Margin = new(0,0,6,0) };
    readonly StackPanel numerals = new() { Orientation = Orientation.Horizontal, Margin = new(0,12,0,0) };
    readonly RadioButton thai = new(), standard = new();
    readonly Button match;
    bool updating;

    internal DesignWindow(CardDesigns designs)
    {
        this.designs = designs;
        Title = "Card Designs";
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.CanMinimize;
        Width = Math.Min(730, SystemParameters.WorkArea.Width);
        MaxHeight = SystemParameters.WorkArea.Height;
        Background = TableSurface.Brush("#092226");
        Foreground = TableSurface.Brush("#F4F1E9");
        FontSize = 14;
        var panel = new StackPanel { Margin = new(24,20,24,20), Width = 648 };
        Content = new ScrollViewer
        {
            Background = Background, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new Viewbox { Child = panel, StretchDirection = StretchDirection.DownOnly }
        };
        panel.Children.Add(new TextBlock { Text = Title, FontFamily = new("Georgia"), FontSize = 30 });
        preview = new(designs) { Margin = new(0,16,0,4) };
        panel.Children.Add(preview);
        panel.Children.Add(Row("Faces", faces, faceCount));
        numerals.Children.Add(new TextBlock { Text = "Royal Siam ranks", Margin = new(0,0,18,0) });
        thai.Content = "Thai  ๒–๑๐";
        standard.Content = "Standard  2–10";
        foreach (var option in new[] { thai, standard })
        {
            option.Foreground = Foreground;
            option.VerticalContentAlignment = VerticalAlignment.Center;
            option.Margin = new(0,0,18,0);
            option.Click += (_, _) => Apply(designs.Current with { Thai = option == thai });
            numerals.Children.Add(option);
        }
        panel.Children.Add(numerals);
        panel.Children.Add(Row("Backs", backs, backCount));

        panel.Children.Add(Row("App Icon", icons, iconCount));
        icons.ItemsSource = IconChoice.All;
        icons.SelectedValuePath = nameof(IconChoice.Key);
        icons.SelectionChanged += (_, _) =>
        {
            if (!updating && icons.SelectedItem is IconChoice choice)
                Apply(designs.Current with { AppIcon = choice.Key });
        };
        var actions = new DockPanel { LastChildFill = false, Margin = new(0,14,0,0) };
        panel.Children.Add(new Border { Margin = new(0,16,0,0), BorderBrush = TableSurface.Brush("#355155"), BorderThickness = new(0,1,0,0), Child = actions });
        actions.Children.Add(ActionButton("Restore Defaults", () => Apply(Design.Default)));
        match = ActionButton("Match Back to Faces", () => Apply(designs.Current with { Backs = designs.Current.Faces }));
        actions.Children.Add(match);
        var done = ActionButton("Done", Close);
        done.Background = TableSurface.Brush("#08766D");
        done.MinWidth = 90;
        done.IsDefault = true;
        DockPanel.SetDock(done,Dock.Right);
        actions.Children.Add(done);

        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        designs.Changed += Refresh;
        Closed += (_, _) => designs.Changed -= Refresh;
        Refresh();
    }

    static Button ActionButton(string label, Action action)
    {
        var button = new Button { Content = label };
        button.Click += (_, _) => action();
        return button;
    }

    DockPanel Row(string name, ComboBox picker, TextBlock count)
    {
        var row = new DockPanel { Margin = new(0,12,0,0) };
        row.Children.Add(new TextBlock { Text = name, Width = 72, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        if (picker == icons)
        {
            RenderOptions.SetBitmapScalingMode(iconPreview, BitmapScalingMode.HighQuality);
            row.Children.Add(iconPreview);
        }
        count.Width = 68;
        count.TextAlignment = TextAlignment.Right;
        count.Foreground = Brushes.Silver;
        count.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(count,Dock.Right);
        row.Children.Add(count);
        foreach (int delta in new[] { -1,1 })
        {
            var arrow = ActionButton(delta < 0 ? "❮" : "❯", () =>
                picker.SelectedIndex = (picker.SelectedIndex + delta + picker.Items.Count) % picker.Items.Count);
            string label = (delta < 0 ? "Previous " : "Next ") + name.ToLowerInvariant();
            arrow.ToolTip = label;
            AutomationProperties.SetName(arrow,label);
            DockPanel.SetDock(arrow,delta < 0 ? Dock.Left : Dock.Right);
            row.Children.Add(arrow);
        }
        picker.DisplayMemberPath = nameof(Deck.Title);
        picker.Margin = new(8,3,8,3);
        picker.Padding = new(10,5,10,5);
        picker.VerticalContentAlignment = VerticalAlignment.Center;
        AutomationProperties.SetName(picker,name);
        if (picker != icons) picker.SelectionChanged += (_, _) =>
        {
            if (updating || picker.SelectedItem is not Deck deck) return;
            Apply(picker == faces ? designs.Current with { Faces = deck } : designs.Current with { Backs = deck });
        };
        row.Children.Add(picker);
        return row;
    }

    void Refresh()
    {
        updating = true;
        var selected = designs.Current;
        faces.ItemsSource = Deck.BuiltIn;
        backs.ItemsSource = Deck.BuiltIn;
        icons.SelectedValue = selected.AppIcon;
        iconCount.Text = $"{icons.SelectedIndex + 1} of {icons.Items.Count}";
        iconPreview.Source = AppIcons.Get(IconChoice.Resolve(selected), 128);
        faces.SelectedItem = selected.Faces;
        backs.SelectedItem = selected.Backs;
        faceCount.Text = $"{faces.SelectedIndex + 1} of {faces.Items.Count}";
        backCount.Text = $"{backs.SelectedIndex + 1} of {backs.Items.Count}";
        numerals.Visibility = selected.Faces == Deck.Siam ? Visibility.Visible : Visibility.Collapsed;
        thai.IsChecked = selected.Thai;
        standard.IsChecked = !selected.Thai;
        match.IsEnabled = selected.Faces != selected.Backs;
        preview.InvalidateVisual();
        updating = false;
    }

    void Apply(Design selection)
    {
        try { designs.Select(selection); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Refresh();
            MessageBox.Show(this,"Couldn’t save the selection. Check available disk space and permissions and try again.",Title);
        }
    }
}
