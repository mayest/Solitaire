using Solitaire.Core;
using Xunit;
public class SnapshotTests
{
    [Fact]
    public void NestedPilesNeverAlias()
    {
        foreach (var k in Enum.GetValues<Kind>())
        {
            var b = Board.Deal(k, 1);
            var copy = b.Copy();
            copy.Columns[0].Clear();
            copy.Stock.Clear();
            copy.Hidden[0] = 99;
            Assert.NotEmpty(b.Columns[0]);
            Assert.NotEqual(99, b.Hidden[0]);
            var session = Session.Create(k, 1);
            var before = Session.Encode(session);
            var move = session.Board.Moves()[0];
            Assert.True(session.Play(move));
            session.Board.Columns[0].Add(999);
            Assert.DoesNotContain(999, session.Past[0].Columns[0]);
            Assert.NotEqual(before, Session.Encode(session));
        }
    }
    [Fact]
    public void AllFoundationFamiliesFinishOnce()
    {
        foreach (var k in new[] { Kind.FreeCell, Kind.Klondike, Kind.Yukon, Kind.FortyThieves })
        {
            var s = Session.Create(k, 1);
            var b = s.Board;
            b.Stock.Clear();
            b.Waste.Clear();
            b.Columns.ForEach(p => p.Clear());
            b.Hidden = new int[b.Columns.Count];
            for (int i = 0; i < b.Homes.Count; i++)
            {
                b.Homes[i] = Enumerable.Range(0, 12).Select(r => i * 13 + r).ToList();
                b.Columns[i] = [i * 13 + 12];
            }
            Assert.NotNull(b.Finish());
            Assert.True(s.Finish());
            Assert.True(b != s.Board);
            Assert.Single(s.History);
            Assert.False(s.Finish());
            s.End();
            Assert.Single(s.History);
            s.Start(4);
            Assert.Single(s.History);
            Assert.False(s.Board.Won);
        }
    }
}
