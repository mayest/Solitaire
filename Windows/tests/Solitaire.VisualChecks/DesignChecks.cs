using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Solitaire.Core;
using Solitaire.Wpf;

sealed partial class VisualChecks
{
    // Same sequence, dimensions and background as the Mac reference gallery.
    sealed class Gallery(CardDesigns store) : FrameworkElement
    {
        protected override void OnRender(DrawingContext d)
        {
            d.DrawRectangle(TableSurface.Brush("#092226"), null, new Rect(RenderSize));
            for (int i = 0; i < Deck.BuiltIn.Length; i++)
            {
                var deck = Deck.BuiltIn[i];
                store.Select(new(deck,deck));
                double x = 20 + (i%2)*522, y = 20 + (i/2)*152;
                d.DrawText(new FormattedText(deck.Title,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Bold"),13,TableSurface.Brush("#FFD180"),VisualTreeHelper.GetDpi(this).PixelsPerDip),new(x,y));
                int[] ids = [12,24,49,29,0,0];
                for (int k = 0; k < ids.Length; k++)
                    CardPainter.Draw(d,this,store,ids[k],new(x+84*k,y+30,78,108),back: k==5);
            }
        }
    }

    async Task CheckDesigns(string profile)
    {
        var gallery = new Gallery(new CardDesigns(Path.Combine(profile,"gallery")));
        RenderOptions.SetBitmapScalingMode(gallery, BitmapScalingMode.HighQuality);
        foreach (double dpi in new double[] { 1,1.5,2 })
        {
            VisualTreeHelper.SetRootDpi(gallery,new(dpi,dpi));
            gallery.InvalidateVisual();
            gallery.Measure(new(1060,1090));
            gallery.Arrange(new(0,0,1060,1090));
            gallery.UpdateLayout();
            Capture(gallery,$"Decks-{dpi*100}");
        }
        var w = new MainWindow(profile);
        var viewport = (Grid)w.Content;
        viewport.Background = w.Background;
        var table = Descendants(viewport).OfType<TableSurface>().Single();
        var store = w.Designs;
        string folder = Path.Combine(profile,"PlaytestDesigns");
        var preview = new DeckPreview(store);
        int pairs = 0;
        foreach (var deck in Deck.BuiltIn)
        {
            if (deck.Illustrated)
                for (int i = 0; i < 5; i++) Check(deck.Panel(i).IsFrozen && deck.Panel(i).PixelHeight == 720,deck.Key);
            foreach (var back in Deck.BuiltIn)
            {
                var pair = new Design(deck,back);
                var session = Session.Encode(w.Session);
                store.Select(pair);
                Check(session == Session.Encode(w.Session), "design changed session");
                w.Switch((Kind)(pairs%8));
                Check(store.Current == pair && new CardDesigns(folder).Current == pair, "pair reload");
                preview.InvalidateVisual();
                preview.Measure(new(648,211));
                preview.Arrange(new(0,0,648,211));
                preview.UpdateLayout();
                var frame = new RenderTargetBitmap(648,211,96,96,PixelFormats.Pbgra32);
                frame.Render(preview);
                pairs++;
            }
        }
        Check(pairs == 196, "combination count");
        Console.WriteLine("Rendered and reloaded 196 combinations across game switches");
        store.Select(new(Deck.Siam,Deck.BuiltIn[7]));
        w.Switch(Kind.Golf);
        foreach (var m in Tutorial.Load(Kind.Golf).Moves.Take(4)) w.Play(m);
        var game = Session.Encode(w.Session);
        var nine = new Card(w.Session.Board.Waste[^1]);
        Check(nine.Rank == 9 && store.Current.GolfPrompt(nine.Rank) == "Play ๘ or ๑๐","Thai Golf");
        w.Show();
        await Task.Delay(400);
        Capture(viewport,"GolfThai");
        w.ShowDesigns();
        w.ShowDesigns();
        await Task.Delay(400);
        var picker = Windows.OfType<DesignWindow>().Single();
        Check(store.Current.Thai && store.Current.Faces == Deck.Siam, "Siam default");
        Check(store.Current.Rank(new Card(9)) == "๑๐" && store.Current.Rank(new Card(1)) == "๒", "Thai indices");
        Capture((FrameworkElement)picker.Content,"Picker");
        CheckIcons(w, picker, folder);
        store.Select(store.Current with { Thai = false });
        Check(store.Current.GolfPrompt(nine.Rank) == "Play 8 or 10","Standard Golf");
        Check(new CardDesigns(folder).Current == store.Current,"standard ranks retained");
        viewport.UpdateLayout();
        Capture(viewport,"GolfStandard");
        var comparison = Session.Decode(game);
        comparison.Seconds = w.Session.Seconds;
        Check(Session.Encode(w.Session) == Session.Encode(comparison),"live design switch changed game");
        await Task.Delay(2200);
        Check(w.Session.Seconds > 0,"clock paused in designs window");
        w.Session.Undo();
        store.Select(new(Deck.Modern,Deck.BuiltIn[8]));
        w.Session.Redo();
        Check(w.Session.Moves == 4 && w.Session.Board.Waste[^1] == nine.Id, "undo/redo");
        w.Width = w.MinWidth;
        w.Height = w.MinHeight;
        w.Switch(Kind.Spider);
        await Task.Delay(350);
        Capture(viewport,"SpiderModern");
        store.Select(new(Deck.Siam,Deck.Siam));
        viewport.UpdateLayout();
        Capture(viewport,"SpiderThai");
        store.Select(new(Deck.Siam,Deck.BuiltIn[3],false));
        viewport.UpdateLayout();
        Capture(viewport,"SpiderStandard");
        w.Switch(Kind.Klondike);
        table.MotionPreference = () => true;
        w.Play(Move.Draw);
        await Task.Delay(90);
        Check(table.Animating, "stock flip");
        Capture(viewport,"Flip");
        w.Teach(Kind.Yukon);
        var tutorial = View(viewport);
        tutorial.Navigate(8);
        store.Select(new(Deck.BuiltIn[9],Deck.Modern));
        viewport.UpdateLayout();
        Capture(viewport,"YukonGroup");
        Check(tutorial.Practice.Index == 8,"practice position");
        w.ExitTutorial();
        CheckRetiredPreference(profile);
        var menus = Descendants(picker).OfType<ComboBox>().ToArray();
        Check(menus.Length == 3 && menus.Take(2).All(menu => menu.Items.Cast<Deck>().SequenceEqual(Deck.BuiltIn)), "14 built-in options");
        Check(!Descendants(picker).OfType<Button>().Any(b => b.Content?.ToString()?.Contains("Image") == true), "image controls");
        Check(w.Session.Board.Kind == Kind.Klondike, "design changed active game");
        picker.Close();
        w.Close();
        Console.WriteLine("Design checks passed.");
    }

    void CheckIcons(MainWindow window, DesignWindow picker, string folder)
    {
        var store = window.Designs;
        var original = store.Current;
        var menu = Descendants(picker).OfType<ComboBox>().Single(c => c.ItemsSource == IconChoice.All);
        Check(menu.Items.Count == 14 && menu.SelectedIndex == 0 && original.AppIcon == "siam", "default icon");
        var sheet = new WrapPanel { Width = 600, Background = Brushes.White };
        window.Auxiliary(true);
        var help = Windows.OfType<Window>().Single(w => w.Title == "Solitaire Help");
        var icons = new HashSet<ImageSource>();
        foreach (var choice in IconChoice.All.Where(i => i.Key != "match"))
        {
            menu.SelectedItem = choice;
            Check(store.Current == (original with { AppIcon = choice.Key }), "icon overwrote card choices");
            var fixedIcon = window.Icon;
            Check(icons.Add(fixedIcon) && picker.Icon == fixedIcon && help.Icon == fixedIcon, "live window icons");
            store.Select(store.Current with { Faces = Deck.Modern });
            Check(window.Icon == fixedIcon && new CardDesigns(folder).Current == store.Current, "fixed icon persistence");
            store.Select(store.Current with { Faces = original.Faces });
            foreach (int size in new[] { 64,80,96,128 })
            {
                var bitmap = AppIcons.Get(choice.Key, size);
                Check(bitmap.IsFrozen && bitmap == AppIcons.Get(choice.Key, size), "DPI icon cache");
            }
            sheet.Children.Add(new Image { Width = 150, Height = 150, Source = AppIcons.Get(choice.Key, 256) });
        }
        help.Close();
        sheet.Measure(new(600,600));
        sheet.Arrange(new(0,0,600,600));
        sheet.UpdateLayout();
        Capture(sheet, "AppIcons");
        menu.SelectedValue = "match";
        foreach (var deck in Deck.BuiltIn)
        {
            store.Select(store.Current with { Faces = deck });
            var icon = window.Icon;
            int size = (int)Math.Round(64 * VisualTreeHelper.GetDpi(window).DpiScaleX);
            Check(icon == AppIcons.Get(deck.Illustrated ? deck.Key : "original", size), "match " + deck.Key);
            store.Select(store.Current with { Backs = deck, Thai = !store.Current.Thai });
            Check(window.Icon == icon && new CardDesigns(folder).Current == store.Current, "independent back and numeral");
        }
        var restart = new MainWindow(Path.GetDirectoryName(folder)!);
        Check(IconChoice.Resolve(restart.Designs.Current) == "austria" &&
            restart.Icon == AppIcons.Get("austria", (int)Math.Round(64 * VisualTreeHelper.GetDpi(restart).DpiScaleX)), "matching after relaunch");
        restart.Close();
        store.Select(original);
        Console.WriteLine("Fixed and matching icons, window updates, scaling, cache and restart passed.");
    }

    static void CheckRetiredPreference(string profile)
    {
        var folder = Directory.CreateDirectory(Path.Combine(profile, "migration")).FullName;
        string image = Path.Combine(folder, "custom-back.png");
        string settings = Path.Combine(folder, "card-designs.json");
        byte[] original = [1, 3, 5, 7];
        foreach (bool present in new[] { false, true })
        {
            if (present) File.WriteAllBytes(image, original);
            using (var locked = present ? File.Open(image, FileMode.Open, FileAccess.Read, FileShare.None) : null)
            {
                foreach (string back in new[] { "photo", "unknown" })
                {
                    File.WriteAllText(settings, System.Text.Json.JsonSerializer.Serialize(
                        new { cardFace = "siam", cardBack = back, thaiDigits = false }));
                    var expected = new Design(Deck.Siam, Deck.Classic, false);
                    var store = new CardDesigns(folder);
                    Check(store.Current == expected && new CardDesigns(folder).Current == expected, "legacy back fallback");
                    store.Select(expected with { Backs = Deck.Modern });
                    Check(new CardDesigns(folder).Current == (expected with { Backs = Deck.Modern }), "built-in replacement");
                }
            }
            Check(present ? original.SequenceEqual(File.ReadAllBytes(image)) : !File.Exists(image), "legacy file changed");
        }
        File.WriteAllText(settings, """{"cardFace":"japan","cardBack":"modern","thaiDigits":false,"appIcon":"invalid"}""");
        Check(new CardDesigns(folder).Current == new Design(Deck.BuiltIn.Single(d => d.Key == "japan"), Deck.Modern, false),
            "unknown icon fallback");
        Console.WriteLine("Retired and unknown backs, face and numeral retention, and untouched legacy file passed.");
    }
}
