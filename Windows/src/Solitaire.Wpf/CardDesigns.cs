using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;
using Solitaire.Core;

namespace Solitaire.Wpf;

internal sealed record Deck(string Key, string Title)
{
    internal static readonly Deck Classic = new("classic", "Classic");
    internal static readonly Deck Modern = new("modern", "Modern");
    internal static readonly Deck Siam = new("siam", "Royal Siam");
    internal static readonly Deck[] BuiltIn =
    [
        Classic, Modern, Siam, new("english", "English Court"), new("versailles", "Versailles"),
        new("russia", "Imperial Russia"), new("egypt", "Ancient Egypt"), new("china", "Imperial China"),
        new("japan", "Imperial Japan"), new("india", "Mughal India"), new("ottoman", "Ottoman Empire"),
        new("scotland", "Royal Scotland"), new("persia", "Ancient Persia"), new("austria", "Habsburg Austria")
    ];
    internal bool Illustrated => this != Classic && this != Modern;

    // The JPEGs contain K, Q, J, ace emblem and back, separated by narrow dividers.
    static readonly Dictionary<string, BitmapSource[]> cache = new();
    static readonly LinkedList<string> recent = new();
    internal BitmapSource Panel(int index)
    {
        recent.Remove(Key);
        if (!cache.TryGetValue(Key, out var panels))
        {
            int[] edges = Key switch
            {
                "ottoman" => [0,403,856,1303,1765,2172],
                "japan" => [0,434,869,1303,1745,2172],
                "austria" => [0,434,869,1301,1736,2172],
                "scotland" => [0,434,869,1304,1740,2172],
                _ => [0,434,869,1303,1738,2172]
            };
            var uri = new Uri($"pack://application:,,,/Solitaire;component/Decks/{Key}.jpg");
            using var stream = Application.GetResourceStream(uri).Stream;
            var sheet = BitmapFrame.Create(stream, BitmapCreateOptions.IgnoreImageCache, BitmapCacheOption.OnLoad);
            if (sheet.PixelWidth != 2172 || sheet.PixelHeight != 724) throw new InvalidDataException("Invalid deck dimensions.");
            panels = new BitmapSource[5];
            for (int i = 0; i < panels.Length; i++)
            {
                var area = new Int32Rect(edges[i] + 3, 2, edges[i+1] - edges[i] - 6, 720);
                panels[i] = new CroppedBitmap(sheet, area);
                panels[i].Freeze();
            }
            if (cache.Count == 4)
            {
                cache.Remove(recent.First!.Value);
                recent.RemoveFirst();
            }
            cache.Add(Key, panels);
        }
        recent.AddLast(Key);
        return panels[index];
    }
}

internal sealed record Design(Deck Faces, Deck Backs, bool Thai = true, string AppIcon = "siam")
{
    internal static readonly Design Default = new(Deck.Classic, Deck.Classic);
    static readonly string[] thaiRanks = ["A","๒","๓","๔","๕","๖","๗","๘","๙","๑๐","J","Q","K"];
    internal string Rank(Card card) => Faces == Deck.Siam && Thai ? thaiRanks[card.Rank - 1] : card.Label;
    internal string GolfPrompt(int rank) => "Play " + string.Join(" or ",
        new[] { rank - 1, rank + 1 }.Where(r => r is >= 1 and <= 13).Select(r => Rank(new Card(r - 1))));
}

// One store per player profile, never serialized into a Session.
internal sealed class CardDesigns
{
    readonly string preferences;
    internal Design Current { get; private set; } = Design.Default;
    internal event Action? Changed;

    internal CardDesigns(string folder)
    {
        preferences = Path.Combine(folder, "card-designs.json");
        if (!File.Exists(preferences)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(preferences));
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return;
            Deck Read(string name)
            {
                if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String) return Deck.Classic;
                return Deck.BuiltIn.FirstOrDefault(d => d.Key == value.GetString()) ?? Deck.Classic;
            }
            string? key = root.TryGetProperty("appIcon", out var icon) && icon.ValueKind == JsonValueKind.String
                ? icon.GetString() : null;
            string choice = IconChoice.All.FirstOrDefault(c => c.Key == key)?.Key ?? Design.Default.AppIcon;
            Current = new(Read("cardFace"), Read("cardBack"), !root.TryGetProperty("thaiDigits", out var t) || t.ValueKind != JsonValueKind.False, choice);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
    }

    static void Atomic(string path, Action<Stream> write)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) write(file);
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    void Persist(Design d) => Atomic(preferences, stream => JsonSerializer.Serialize(stream,
        new { cardFace = d.Faces.Key, cardBack = d.Backs.Key, thaiDigits = d.Thai, appIcon = d.AppIcon }));

    internal void Select(Design design)
    {
        if (design == Current) return;
        Persist(design);
        Current = design;
        Changed?.Invoke();
    }
}
