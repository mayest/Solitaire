using Solitaire.Core;
using Xunit;

public sealed class HistoryTests : IDisposable
{
    readonly DirectoryInfo profile = Directory.CreateTempSubdirectory("SolitaireHistory-");
    public void Dispose() => profile.Delete(true);

    static Session Played(Kind kind)
    {
        var s = Session.Create(kind, 1);
        foreach (int suits in new[] { 1, 2, 4 })
        {
            s.Start(1, kind == Kind.Spider ? suits : 1);
            Assert.True(s.Play(s.Board.Moves().First()));
            s.End();
        }
        s.Start(2);
        for (int i = 0; i < 2; i++) Assert.True(s.Play(s.Board.Moves().First()));
        s.Undo();
        s.Seconds = 135;
        s.Hints = 7;
        return s;
    }

    [Fact]
    public void ClearOnlyFinishedResultsAndRestoreEntireDeal()
    {
        var store = new Store(profile.FullName);
        var games = new[] { Kind.FreeCell, Kind.Spider, Kind.Klondike }.ToDictionary(k => k, Played);
        foreach (var s in games.Values) Assert.True(store.Save(s));
        var before = games.ToDictionary(e => e.Key, e => Session.Decode(Session.Encode(e.Value)));
        Assert.Equal(new[] { 1, 2, 4 }, games[Kind.Spider].History.Select(r => r.Suits));
        foreach (var k in new[] { Kind.Spider, Kind.FreeCell })
        {
            Assert.True(store.ClearHistory(games[k]));
            before[k].History.Clear();
            foreach (var (kind, expected) in before)
            {
                var restored = new Store(profile.FullName).Load(kind)!;
                Assert.Equal(Session.Encode(expected), Session.Encode(games[kind]));
                Assert.Equal(Session.Encode(expected), Session.Encode(restored));
                Assert.True(restored.CanUndo && restored.CanRedo);
            }
        }
    }

    [Fact]
    public void SaveFailureAndUnreadableOriginalPreserveHistory()
    {
        var store = new Store(profile.FullName);
        var s = Played(Kind.Spider);
        Assert.True(store.Save(s));
        string file = store.FileFor(Kind.Spider);
        var before = File.ReadAllText(file);
        Directory.CreateDirectory(file + ".tmp");
        Assert.False(store.ClearHistory(s));
        Assert.Equal(before, Session.Encode(s));
        Assert.Equal(before, File.ReadAllText(file));
        Directory.Delete(file + ".tmp");
        File.WriteAllText(file, "unreadable");
        Assert.Null(store.Load(Kind.Spider));
        Assert.False(store.ClearHistory(s));
        Assert.Equal("unreadable", File.ReadAllText(file));
        Assert.Equal(before, Session.Encode(s));
    }
}
