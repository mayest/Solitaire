using System.Text.Json;
namespace Solitaire.Core;

public sealed record Result(Guid Id, DateTimeOffset Finished, int Deal, int Suits, bool Won, int Seconds, int Moves, int Hints, int Undos);
public sealed class Session
{
    public int Schema { get; set; } = 1; public int Deal
    {
        get; set;
    }
    public Board Board { get; set; } = new(); public bool Cleared
    {
        get; set;
    }
    public bool Automatic
    {
        get; set;
    }
    public int Seconds
    {
        get; set;
    }
    public int Moves
    {
        get; set;
    }
    public int Hints
    {
        get; set;
    }
    public int Undos
    {
        get; set;
    }
    public List<Board> Past { get; set; } = []; public List<Board> Future { get; set; } = []; public List<Result> History { get; set; } = [];
    public bool Active => !Cleared && Moves > 0 && !Board.Won; public bool CanUndo => !Cleared && !Board.Won && Past.Count > 0; public bool CanRedo => !Cleared && !Board.Won && Future.Count > 0;
    public static Session Create(Kind kind, int deal, int suits = 1) => new() { Deal = deal, Board = Board.Deal(kind, deal, suits), Automatic = kind == Kind.FreeCell };
    internal Session WithoutHistory()
    {
        var copy = (Session)MemberwiseClone();
        copy.History = [];
        return copy;
    }

    void Record()
    {
        History.Add(new(Guid.NewGuid(), DateTimeOffset.Now, Deal, Board.Suits, Board.Won, Seconds, Moves, Hints, Undos));
        Past.Clear();
        Future.Clear();
    }
    public bool Play(Move move)
    {
        if (Cleared || Board.Won || !Board.Allows(move))
            return false;
        var old = Board.Copy();
        Board.Play(move);
        Past.Add(old);
        Future.Clear();
        Moves++;
        if (Automatic && move.From.Zone != Zone.Home)
            Board.CollectSafe();
        if (Board.Won)
            Record();
        return true;
    }
    public void Undo()
    {
        if (!CanUndo)
            return;
        Future.Add(Board.Copy());
        Board = Past[^1];
        Past.RemoveAt(Past.Count - 1);
        Undos++;
    }
    public void Redo()
    {
        if (!CanRedo)
            return;
        Past.Add(Board.Copy());
        Board = Future[^1];
        Future.RemoveAt(Future.Count - 1);
    }
    public void End()
    {
        if (Cleared)
            return;
        if (Active)
            Record();
        Cleared = true;
        Past.Clear();
        Future.Clear();
    }
    public void Start(int deal, int? suits = null)
    {
        var k = Board.Kind;
        int s = suits ?? Board.Suits;
        End();
        Deal = deal;
        Board = Board.Deal(k, deal, s);
        Cleared = false;
        Seconds = Moves = Hints = Undos = 0;
        Past.Clear();
        Future.Clear();
    }
    public bool Finish()
    {
        if (Cleared || Board.Finish() is not Board b)
            return false;
        Board = b;
        Moves++;
        Record();
        return true;
    }
    public static string Encode(Session s) => JsonSerializer.Serialize(s); public static Session Decode(string json) => JsonSerializer.Deserialize<Session>(json) ?? throw new InvalidDataException("Empty session");
}
public sealed class Store(string root, bool playtest = false)
{
    readonly HashSet<Kind> blocked = []; public string Error { get; private set; } = "";
    public string FileFor(Kind kind) => Path.Combine(root, kind.ToString(), playtest ? "playtest.json" : "session.json");
    public Session? Load(Kind kind)
    {
        string file = FileFor(kind);
        if (!File.Exists(file))
            return null;
        try
        {
            var s = Session.Decode(File.ReadAllText(file));
            if (s.Schema != 1 || s.Board.Kind != kind || s.Board.Columns.Count != (s.Board.Peaks ? 28 : kind == Kind.FreeCell ? 8 : kind is Kind.Spider or Kind.FortyThieves ? 10 : 7) || s.Board.Hidden.Length != s.Board.Columns.Count)
                throw new InvalidDataException("Invalid board");
            s.Board.Validate();
            foreach (var snapshot in s.Past.Concat(s.Future))
            {
                if (snapshot.Kind != kind)
                    throw new InvalidDataException("Wrong snapshot kind");
                snapshot.Validate();
            }
            if (s.Deal < 1 || s.Deal > 999999 || s.Seconds < 0 || s.Moves < 0 || s.Hints < 0 || s.Undos < 0)
                throw new InvalidDataException("Invalid session counters");
            return s;
        }
        catch (Exception e) { blocked.Add(kind); Error = "Saved game unreadable. Saving disabled to protect the original. " + e.Message; return null; }
    }
    public bool ClearHistory(Session session)
    {
        // No live state is changed until the atomic replacement has succeeded.
        if (!Save(session.WithoutHistory())) return false;
        session.History.Clear();
        return true;
    }

    public bool Save(Session s)
    {
        if (blocked.Contains(s.Board.Kind))
        {
            Error = "Saved game unreadable. Saving disabled to protect the original.";
            return false;
        }
        try
        {
            string f = FileFor(s.Board.Kind);
            Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            File.WriteAllText(f + ".tmp", Session.Encode(s));
            File.Move(f + ".tmp", f, true);
            Error = "";
            return true;
        }
        catch (Exception e) { Error = "Could not save game. " + e.Message; return false; }
    }
}
public sealed record Metrics(int Wins, int Losses, string Rate, string Current, int Best, int? Fastest, int? Average, int? Fewest, int Total)
{
    public static Metrics From(IEnumerable<Result> input)
    {
        var rows = input.OrderBy(r => r.Finished).ToList();
        var wins = rows.Where(r => r.Won).ToList();
        int best = 0, run = 0;
        foreach (var r in rows)
        {
            run = r.Won ? run + 1 : 0;
            best = Math.Max(best, run);
        }
        int streak = rows.Count == 0 ? 0 : rows.AsEnumerable().Reverse().TakeWhile(r => r.Won == rows[^1].Won).Count();
        return new(wins.Count, rows.Count - wins.Count, rows.Count == 0 ? "—" : $"{100.0 * wins.Count / rows.Count:F1}%", rows.Count == 0 ? "—" : $"{streak} {(rows[^1].Won ? "W" : "L")}", best, wins.Count == 0 ? null : wins.Min(r => r.Seconds), wins.Count == 0 ? null : wins.Sum(r => r.Seconds) / wins.Count, wins.Count == 0 ? null : wins.Min(r => r.Moves), rows.Sum(r => r.Seconds));
    }
}
