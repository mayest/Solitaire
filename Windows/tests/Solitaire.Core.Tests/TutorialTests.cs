using System.Text.Json;
using System.Text.Json.Nodes;
using Solitaire.Core;
using Xunit;

public class TutorialTests
{
    [Fact]
    public void AllScriptsReplayAndReverseIndependently()
    {
        int[] lengths = [14,11,13,10,10,10,13,11];
        int total = 0;
        foreach (var kind in Enum.GetValues<Kind>())
        {
            var lesson = Tutorial.Load(kind);
            var p = new Practice(lesson);
            var s = Session.Create(kind, lesson.Deal);
            s.Automatic = false;
            Assert.Equal(lengths[(int)kind], lesson.Moves.Count);
            var piles = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (var b in lesson.Frames)
            {
                foreach (var list in b.Columns.Concat(b.Homes).Concat(b.Cells).Append(b.Stock).Append(b.Waste).Append(b.Completed))
                    Assert.True(piles.Add(list));
                Assert.True(piles.Add(b.Hidden));
            }
            foreach (var move in lesson.Moves)
            {
                var step = lesson.Steps[p.Index];
                if (move != Move.Draw)
                    Assert.Contains(new Card(p.Board.Stack(move.From)[^move.Count]).ToString(), step.Action);
                else if (kind != Kind.Spider)
                    Assert.Contains(new Card(p.Board.Stock[^1]).ToString(), step.Action);
                Assert.Equal(JsonSerializer.Serialize(s.Board), JsonSerializer.Serialize(p.Board));
                Assert.True(s.Play(move));
                if (kind == Kind.Pyramid && move.From != move.To && move != Move.Draw)
                {
                    foreach (var reversed in new[] { false, true })
                    {
                        int i = p.Index;
                        p.Click(reversed ? move.To : move.From, 1, false);
                        Assert.Equal(i, p.Index);
                        p.Click(reversed ? move.From : move.To, 1, false);
                        Assert.Equal(i+1, p.Index);
                        p.Seek(i);
                    }
                    p.TryMove(new(move.To, 1, move.From));
                }
                else p.TryMove(move);
                Assert.Equal(JsonSerializer.Serialize(s.Board), JsonSerializer.Serialize(p.Board));
                total++;
            }
            Assert.Null(p.Expected);
            Assert.Empty(s.History);
            while (p.Index > 0)
            {
                s.Undo();
                p.Seek(p.Index - 1);
                Assert.Equal(JsonSerializer.Serialize(s.Board), JsonSerializer.Serialize(p.Board));
            }
            if (kind == Kind.Klondike) Assert.Equal(5, lesson.Frames[1].Hidden[6]);
            if (kind == Kind.Spider) Assert.Equal(40, lesson.Frames[^1].Stock.Count);
        }
        Assert.Equal(92, total);
    }

    [Fact]
    public void WrongMovesAndCorruptFilesCannotAdvance()
    {
        var p = new Practice(Tutorial.Load(Kind.FreeCell));
        p.TryMove(Move.Draw);
        p.TryMove(p.Board.Moves().First(m => m != p.Expected));
        Assert.Equal(0, p.Index);
        Assert.NotEmpty(p.Feedback);
        var path = Path.Combine(AppContext.BaseDirectory, "Tutorials", "FreeCell.json");
        var json = JsonNode.Parse(File.ReadAllBytes(path))!;
        Assert.Throws<InvalidDataException>(() => new Tutorial(Kind.Golf, JsonSerializer.SerializeToUtf8Bytes(json)));
        Assert.Throws<JsonException>(() => new Tutorial(Kind.FreeCell, "{"u8));
        foreach (string code in new[] { "c99", "f0", "x1", "c1" })
        {
            json["steps"]![0]!["source"] = code;
            Assert.Throws<InvalidDataException>(() => new Tutorial(Kind.FreeCell, JsonSerializer.SerializeToUtf8Bytes(json)));
        }
    }
}
