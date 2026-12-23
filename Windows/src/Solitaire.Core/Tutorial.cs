using System.Text.Json;

namespace Solitaire.Core;

public sealed class Tutorial
{
    public sealed record Step(string Title, string Action, string Why, string Source, string Target, int Count);
    sealed record Script(string Game, int Deal, int? Suits, string Goal, string Summary, Step[] Steps);

    public string Goal { get; }
    public string Summary { get; }
    public int Deal { get; }
    public IReadOnlyList<Step> Steps { get; }
    public IReadOnlyList<Board> Frames { get; }
    public IReadOnlyList<Move> Moves { get; }

    public static string Name(Kind kind) => kind == Kind.FortyThieves ? "Forty Thieves" : kind.ToString();

    public static Tutorial Load(Kind kind, string? directory = null) =>
        new(kind, File.ReadAllBytes(Path.Combine(directory ?? Path.Combine(AppContext.BaseDirectory, "Tutorials"), kind + ".json")));

    public Tutorial(Kind kind, ReadOnlySpan<byte> json)
    {
        var script = JsonSerializer.Deserialize<Script>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        if (script == null || script.Game != Name(kind) || script.Deal is < 1 or > 999999 ||
            script.Suits != (kind == Kind.Spider ? 1 : (int?)null) || script.Steps is not { Length: > 0 } ||
            string.IsNullOrWhiteSpace(script.Goal) || string.IsNullOrWhiteSpace(script.Summary))
            throw new InvalidDataException("Invalid tutorial header.");

        Deal = script.Deal;
        Goal = script.Goal;
        Summary = script.Summary;
        Steps = script.Steps;
        var board = Board.Deal(kind, Deal, script.Suits ?? 1);
        var frames = new List<Board> { board.Copy() };
        var moves = new List<Move>();
        foreach (var step in Steps)
        {
            if (step == null || string.IsNullOrWhiteSpace(step.Title) || string.IsNullOrWhiteSpace(step.Action) ||
                string.IsNullOrWhiteSpace(step.Why))
                throw new InvalidDataException("Missing tutorial instructions.");
            var move = new Move(Parse(step.Source), step.Count, Parse(step.Target));
            // Validate by enumeration before indexing any pile with data from the file.
            if (!board.Moves().Contains(move) || !board.Play(move))
                throw new InvalidDataException($"Illegal move in step {frames.Count}.");
            moves.Add(move);
            frames.Add(board.Copy());
        }
        Moves = moves;
        Frames = frames;
    }

    static Place Parse(string code)
    {
        if (code == "s") return new(Zone.Stock);
        if (code == "w") return new(Zone.Waste);
        if (code is not { Length: 2 or 3 } || !int.TryParse(code.AsSpan(1), out int n) || n <= 0 || code[1..] != n.ToString())
            throw new InvalidDataException("Invalid location.");
        return new(code[0] switch
        {
            'c' => Zone.Column, 'h' => Zone.Home, 'f' => Zone.Cell,
            _ => throw new InvalidDataException("Unknown pile.")
        }, n - 1);
    }
}

public sealed class Practice(Tutorial lesson)
{
    public Tutorial Lesson => lesson;
    public int Index { get; private set; }
    public Board Board => lesson.Frames[Index];
    public Move? Expected => Index < lesson.Moves.Count ? lesson.Moves[Index] : null;
    public string Feedback { get; private set; } = "";
    Place? first;

    public void Seek(int index)
    {
        if (index < 0 || index >= lesson.Frames.Count) return;
        Index = index;
        Feedback = "";
        first = null;
    }

    public bool Matches(Move move) => Expected is Move m && (move == m ||
        (Board.Kind == Kind.Pyramid && m != Move.Draw && move == new Move(m.To, 1, m.From)));

    public void TryMove(Move move)
    {
        if (Expected == null) return;
        if (Matches(move))
            Seek(Index + 1);
        else
        {
            first = null;
            Feedback = Board.Allows(move) ? "That works too. Follow the gold outline for this lesson."
                : "Try the highlighted move. Show Me will demonstrate it.";
        }
    }

    public void Retry()
    {
        first = null;
        Feedback = "Look for the gold outline or choose Show Me.";
    }

    public void Click(Place place, int count, bool twice)
    {
        if (Expected is not Move m) return;
        if (place.Zone == Zone.Stock) { TryMove(Move.Draw); return; }
        bool source = place == m.From && count == m.Count;
        if (Board.Kind == Kind.Pyramid && m != Move.Draw && m.From != m.To && (source || place == m.To))
        {
            if (first != null && first != place) TryMove(m);
            else
            {
                first = place;
                Feedback = "Now click the other highlighted card to make 13.";
            }
            return;
        }
        if (m != Move.Draw && source)
        {
            if (Board.Kind is Kind.Golf or Kind.TriPeaks || m.From == m.To || twice) TryMove(m);
            else Feedback = "Now click the highlighted destination.";
        }
        else if (m != Move.Draw && place == m.To && Board.Kind is not (Kind.TriPeaks or Kind.Golf))
            TryMove(m);
        else Retry();
    }
}
