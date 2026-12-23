using System.Text.Json;
using Solitaire.Core;
using Xunit;
public class ParityTests
{
    static Place C(int i) => new(Zone.Column, i); static Place H(int i) => new(Zone.Home, i);
    static string Snapshot(Board b) => JsonSerializer.Serialize(b);
    static Kind Parse(string name) => Enum.Parse<Kind>(name.Replace(" ", ""));
    [Fact]
    public void TenReferenceOpenings()
    {
        foreach (var f in JsonDocument.Parse(File.ReadAllText("Fixtures/openings.json")).RootElement.EnumerateArray())
        {
            var k = Parse(f.GetProperty("game").GetString()!);
            var b = Board.Deal(k, f.GetProperty("deal").GetInt32(), f.TryGetProperty("suits", out var s) ? s.GetInt32() : 1);
            Assert.Equal(f.GetProperty("columns").GetRawText().Replace(" ", "").Replace("\n", "").Replace("\r", ""), JsonSerializer.Serialize(b.Columns));
            Assert.Equal(f.GetProperty("stock").EnumerateArray().Select(x => x.GetInt32()), b.Stock);
            Assert.Equal(f.GetProperty("waste").EnumerateArray().Select(x => x.GetInt32()), b.Waste);
            if (f.TryGetProperty("hidden", out var h))
                Assert.Equal(h.EnumerateArray().Select(x => x.GetInt32()), b.Hidden);
            if (f.TryGetProperty("coveredSlots", out var covered))
                Assert.Equal(covered.EnumerateArray().Select(x => x.GetInt32()), Enumerable.Range(0, 28).Where(i => !b.Exposed(i)));
        }
    }
    [Fact]
    public void ThreeWinningReplays()
    {
        foreach (var f in JsonDocument.Parse(File.ReadAllText("Fixtures/solutions.json")).RootElement.EnumerateArray())
        {
            var k = Parse(f.GetProperty("game").GetString()!);
            var s = Session.Create(k, f.GetProperty("deal").GetInt32());
            int turns = 0;
            foreach (var step in f.GetProperty("steps").EnumerateArray())
            {
                int a = step[0].GetInt32(), d = step[1].GetInt32();
                var m = a == -1 ? Move.Draw : new Move(a == 28 ? new(Zone.Waste) : C(a), 1, d == 28 ? new(Zone.Waste) : C(d));
                string before = Snapshot(s.Board);
                Assert.True(s.Board.Allows(m));
                Assert.True(s.Play(m));
                turns++;
                if (!s.Board.Won)
                {
                    string after = Snapshot(s.Board);
                    s.Undo();
                    Assert.Equal(before, Snapshot(s.Board));
                    s = Session.Decode(Session.Encode(s));
                    s.Redo();
                    Assert.Equal(after, Snapshot(s.Board));
                }
            }
            Assert.True(s.Board.Won);
            Assert.Equal(k == Kind.Pyramid ? 60 : k == Kind.TriPeaks ? 49 : 50, turns);
            Assert.Equal(turns, s.Moves);
            Assert.Single(s.History);
            s.End();
            Assert.Single(s.History);
        }
    }
    [Fact]
    public void DealsConservePhysicalCards()
    {
        foreach (var k in Enum.GetValues<Kind>())
            foreach (int suits in k == Kind.Spider ? new[] { 1, 2, 4 } : new[] { 1 })
                for (int seed = 1; seed <= 300; seed++)
                {
                    var b = Board.Deal(k, seed, suits);
                    Assert.Equal(Snapshot(b), Snapshot(Board.Deal(k, seed, suits)));
                    var cards = b.Columns.SelectMany(x => x).Concat(b.Stock).Concat(b.Waste).ToArray();
                    Assert.Equal(k is Kind.Spider or Kind.FortyThieves ? 104 : 52, cards.Length);
                    Assert.Equal(cards.Length, cards.Distinct().Count());
                    foreach (var m in b.Moves())
                    {
                        var copy = b.Copy();
                        Assert.True(copy.Play(m));
                        if (!b.Peaks && b.Kind != Kind.Spider)
                            Assert.Equal(cards.Order(), copy.Cells.SelectMany(x => x).Concat(copy.Columns.SelectMany(x => x).Concat(copy.Stock).Concat(copy.Waste).Concat(copy.Homes.SelectMany(x => x))).Order());
                    }
                }
    }
    [Fact]
    public void EveryGameLifecycleAndIsolation()
    {
        foreach (var k in Enum.GetValues<Kind>())
        {
            var s = Session.Create(k, 157036);
            s.End();
            Assert.Empty(s.History);
            Assert.True(s.Cleared);
            s.Start(157036);
            var before = Snapshot(s.Board);
            Assert.True(s.Play(s.Board.Moves()[0]));
            s.Seconds = 45;
            s.Undo();
            Assert.Equal(before, Snapshot(s.Board));
            string json = Session.Encode(s);
            Assert.False(s.Play(new(C(0), 999, C(1))));
            Assert.Equal(json, Session.Encode(s));
            s = Session.Decode(json);
            Assert.True(s.CanRedo);
            s.Redo();
            s.Undo();
            s.End();
            s.End();
            Assert.Single(s.History);
            Assert.False(s.History[0].Won);
            s = Session.Decode(Session.Encode(s));
            Assert.True(s.Cleared);
            s.Start(6);
            Assert.Single(s.History);
            Assert.Equal(0, s.Moves);
            Assert.False(s.CanRedo);
        }
    }
    [Fact]
    public void FreeCellCapacityAndFinish()
    {
        var b = Board.Deal(Kind.FreeCell, 1);
        b.Columns = [[6, 18, 4], [20], [], [0], [1], [2], [3], [5]];
        b.Cells = [[9], [10], [11], []];
        Assert.Equal(3, b.Run(C(0)));
        Assert.False(b.Play(new(C(0), 3, C(2))));
        Assert.True(b.Play(new(C(0), 3, C(1))));
        Assert.True(b.Play(new(C(3), 1, H(0))));
        Assert.False(b.Play(new(H(0), 1, new(Zone.Cell, 3))));
        b = Board.Deal(Kind.FreeCell, 1);
        b.Columns = Enumerable.Range(0, 4).Select(s => Enumerable.Range(0, 13).Reverse().Select(r => s * 13 + r).ToList()).Concat(Enumerable.Range(0, 4).Select(_ => new List<int>())).ToList();
        Assert.True(b.Finish()!.Won);
    }
    [Fact]
    public void KlondikeWalkthroughAndRecycle()
    {
        var s = Session.Create(Kind.Klondike, 157036);
        Assert.True(s.Play(new(C(6), 1, H(2))));
        Assert.True(s.Play(new(C(4), 1, C(0))));
        Assert.True(s.Play(new(C(5), 1, C(1))));
        Assert.Equal(new[] { 0, 1, 2, 3, 3, 4, 5 }, s.Board.Hidden);
        string before = Snapshot(s.Board);
        for (int i = 0; i < 24; i++)
            Assert.True(s.Play(Move.Draw));
        Assert.True(s.Play(Move.Draw));
        Assert.Equal(before, Snapshot(s.Board));
        var b = s.Board;
        b.Columns = [[12, 24], [], [10], [13], [1], [], []];
        b.Hidden = new int[7];
        b.Homes = Enumerable.Range(0, 4).Select(_ => new List<int>()).ToList();
        Assert.False(b.Play(new(C(0), 1, C(1))));
        Assert.True(b.Play(new(C(0), 2, C(1))));
        Assert.True(b.Play(new(C(3), 1, H(1))));
        Assert.True(b.Play(new(H(1), 1, C(4))));
    }
    [Fact]
    public void SpiderWalkthroughMixedAndFinalRun()
    {
        var b = Board.Deal(Kind.Spider, 1);
        Assert.True(b.Play(new(C(4), 1, C(1))));
        Assert.True(b.Play(new(C(1), 2, C(2))));
        Assert.True(b.Play(new(C(2), 3, C(5))));
        Assert.Equal(41, b.Hidden.Sum());
        b.Columns = [[5], [17], [6], [], [], [], [], [], [], []];
        b.Hidden = new int[10];
        Assert.False(b.Play(Move.Draw));
        Assert.True(b.Play(new(C(1), 1, C(0))));
        Assert.False(b.Play(new(C(0), 2, C(2))));
        b.Completed = Enumerable.Range(1, 7).Select(i => 52 * i + 12).ToList();
        b.Columns = [Enumerable.Range(1, 12).Reverse().ToList(), [0], [], [], [], [], [], [], [], []];
        Assert.True(b.Play(new(C(1), 1, C(0))));
        Assert.True(b.Won);
    }
    [Fact]
    public void PeaksPassAndWrapping()
    {
        var b = Board.Deal(Kind.Pyramid, 1);
        for (int pass = 1; pass <= 3; pass++)
        {
            for (int i = 0; i < 24; i++)
                Assert.True(b.Play(Move.Draw));
            Assert.Equal(pass, b.Pass);
            Assert.Equal(pass < 3, b.Play(Move.Draw));
        }
        b = Board.Deal(Kind.TriPeaks, 1);
        b.Waste = [12];
        b.Columns[27] = [0];
        Assert.True(b.Play(new(C(27), 1, new(Zone.Waste))));
        b.Columns[26] = [25];
        Assert.True(b.Play(new(C(26), 1, new(Zone.Waste))));
    }
    [Fact]
    public void YukonThievesGolfEdges()
    {
        var b = Board.Deal(Kind.Yukon, 1);
        Assert.True(b.Play(new(C(2), 5, C(0))));
        Assert.Equal(1, b.Hidden[2]);
        Assert.True(b.Play(new(C(0), 1, H(3))));
        b = Board.Deal(Kind.FortyThieves, 2);
        Assert.True(b.Play(new(C(0), 1, H(2))));
        Assert.True(b.Play(new(C(5), 1, H(3))));
        Assert.True(b.Play(new(C(8), 1, C(6))));
        Assert.True(b.Play(Move.Draw));
        Assert.Equal("10♣", new Card(b.Waste[^1]).ToString());
        b.Columns[0] = [0, 52];
        Assert.False(b.Play(new(C(0), 2, C(1))));
        Assert.True(b.Play(new(C(0), 1, H(4))));
        Assert.False(b.Play(new(C(0), 1, H(4))));
        Assert.True(b.Play(new(C(0), 1, H(0))));
        b = Board.Deal(Kind.Golf, 8);
        b.Waste = [12];
        b.Columns[0] = [0];
        Assert.False(b.Play(new(C(0), 1, new(Zone.Waste))));
        b.Columns[0] = [11];
        Assert.True(b.Play(new(C(0), 1, new(Zone.Waste))));
    }
    [Fact]
    public void PersistenceProtectsOriginalAndSeparatesPlaytest()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var store = new Store(root);
            var s = Session.Create(Kind.FreeCell, 1);
            Assert.True(store.Save(s));
            var test = new Store(root, true);
            Assert.Null(test.Load(Kind.FreeCell));
            Assert.True(test.Save(Session.Create(Kind.FreeCell, 2)));
            Assert.Equal(1, store.Load(Kind.FreeCell)!.Deal);
            File.WriteAllText(store.FileFor(Kind.FreeCell), "broken");
            Assert.Null(store.Load(Kind.FreeCell));
            Assert.False(store.Save(s));
            Assert.Equal("broken", File.ReadAllText(store.FileFor(Kind.FreeCell)));
            File.WriteAllText(store.FileFor(Kind.FreeCell), Session.Encode(Session.Create(Kind.Golf, 8)));
            Assert.Null(new Store(root).Load(Kind.FreeCell));
            var fail = new Store(Path.Combine(root, "file"));
            File.WriteAllText(Path.Combine(root, "file"), "x");
            Assert.False(fail.Save(s));
        }
        finally { Directory.Delete(root, true); }
    }
    [Fact]
    public void StatisticsExample()
    {
        var rows = new[] { (true, 90, 40), (true, 61, 50), (false, 20, 12), (false, 15, 7) }.Select((x, i) => new Result(Guid.NewGuid(), DateTimeOffset.UnixEpoch.AddSeconds(i), 1, 1, x.Item1, x.Item2, x.Item3, 0, 0));
        var m = Metrics.From(rows);
        Assert.Equal(new Metrics(2, 2, "50.0%", "2 L", 2, 61, 75, 40, 186), m);
    }
}
