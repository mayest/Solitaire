using Solitaire.Core;
using Xunit;
public class PrivacyTests
{
    [Fact]
    public void SyntheticSaveResumeRetainsStatsAndUndoWithoutTouchingNormalData()
    {
        string root = Path.Combine(Path.GetTempPath(), "SolitairePrivacy-" + Guid.NewGuid());
        try
        {
            var normal = new Store(root);
            var baseline = Session.Create(Kind.FreeCell, 50);
            Assert.True(normal.Save(baseline));
            var before = File.ReadAllBytes(normal.FileFor(Kind.FreeCell));
            var review = new Store(Path.Combine(root, "SyntheticReview"), true);
            var s = Session.Create(Kind.Golf, 8);
            var data = new[] { (true, 90, 40), (true, 61, 50), (false, 20, 12), (false, 15, 7) };
            for (int i = 0; i < data.Length; i++)
            {
                var r = data[i];
                s.History.Add(new(Guid.NewGuid(), DateTimeOffset.UnixEpoch.AddDays(i), 8, 1, r.Item1, r.Item2, r.Item3, 0, 0));
            }
            Assert.True(s.Play(new(new(Zone.Column, 4), 1, new(Zone.Waste))));
            s.Undo();
            Assert.True(review.Save(s));
            var loaded = review.Load(Kind.Golf)!;
            Assert.True(loaded.CanRedo);
            loaded.Redo();
            Assert.Equal(1, loaded.Board.Score);
            Assert.Equal(new Metrics(2, 2, "50.0%", "2 L", 2, 61, 75, 40, 186), Metrics.From(loaded.History));
            Assert.Equal(before, File.ReadAllBytes(normal.FileFor(Kind.FreeCell)));
            Assert.StartsWith(Path.GetFullPath(Path.Combine(root, "SyntheticReview")), Path.GetFullPath(review.FileFor(Kind.Golf)));
        }
        finally { Directory.Delete(root, true); }
    }
}
