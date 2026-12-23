namespace Solitaire.Core;

public enum Kind
{
    FreeCell, Klondike, Spider, Pyramid, TriPeaks, Yukon, FortyThieves, Golf
}
public enum Zone
{
    Stock, Waste, Home, Column, Cell
}
public readonly record struct Place(Zone Zone, int Index = 0)
{
    public override string ToString() => Zone == Zone.Home ? new[] { "♠", "♥", "♦", "♣" }[Index % 4] + " foundation" : Zone is Zone.Stock or Zone.Waste ? Zone.ToString().ToLower() : $"{Zone.ToString().ToLower()} {Index + 1}";
}
public readonly record struct Move(Place From, int Count, Place To)
{
    public static Move Draw => new(new(Zone.Stock), 1, new(Zone.Waste));
}
public readonly record struct Card(int Id)
{
    public int Rank => Id % 13 + 1; public int Suit => Id / 13 % 4; public bool Red => Suit is 1 or 2;
    public string Symbol => new[] { "♠", "♥", "♦", "♣" }[Suit]; public string Label => new[] { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" }[Rank - 1];
    public bool Fits(Card lower) => Red != lower.Red && Rank + 1 == lower.Rank; public override string ToString() => Label + Symbol;
}
public sealed class Board
{
    public Kind Kind
    {
        get; set;
    }
    public int Suits { get; set; } = 1;
    public List<List<int>> Columns { get; set; } = []; public int[] Hidden { get; set; } = [];
    public List<List<int>> Homes { get; set; } = []; public List<List<int>> Cells { get; set; } = [];
    public List<int> Stock { get; set; } = []; public List<int> Waste { get; set; } = []; public List<int> Completed { get; set; } = []; public int Pass { get; set; } = 1;
    public bool Peaks => Kind is Kind.Pyramid or Kind.TriPeaks;
    public int Goal => Kind switch { Kind.Pyramid or Kind.TriPeaks => 28, Kind.Spider => 8, Kind.Golf => 35, Kind.FortyThieves => 104, _ => 52 };
    public int Score => Peaks ? Columns.Count(x => x.Count == 0) : Kind == Kind.Golf ? 35 - Columns.Sum(x => x.Count) : Kind == Kind.Spider ? Completed.Count : Homes.Sum(x => x.Count);
    public bool Won => Score == Goal;
    public static int[] Shuffle(int deal, IEnumerable<int> ids)
    {
        var pool = ids.ToList();
        var r = new int[pool.Count];
        ulong s = (ulong)deal;
        for (int i = 0; i < r.Length; i++)
        {
            s = unchecked(s * 6364136223846793005UL + 1442695040888963407UL);
            int j = (int)((s >> 32) % (ulong)pool.Count);
            r[i] = pool[j];
            pool.RemoveAt(j);
        }
        return r;
    }
    public static Board Deal(Kind k, int deal, int suits = 1)
    {
        if (deal < 1 || deal > 999999 || !(suits is 1 or 2 or 4))
            throw new ArgumentOutOfRangeException(nameof(deal));
        var b = new Board { Kind = k, Suits = suits };
        int n = k == Kind.FreeCell ? 8 : k is Kind.Spider or Kind.FortyThieves ? 10 : 7;
        b.Columns = Enumerable.Range(0, b.Peaks ? 28 : n).Select(_ => new List<int>()).ToList();
        b.Hidden = new int[b.Columns.Count];
        b.Cells = Enumerable.Range(0, k == Kind.FreeCell ? 4 : 0).Select(_ => new List<int>()).ToList();
        b.Homes = Enumerable.Range(0, k == Kind.FortyThieves ? 8 : k is Kind.Spider or Kind.Pyramid or Kind.TriPeaks or Kind.Golf ? 0 : 4).Select(_ => new List<int>()).ToList();
        var ids = Enumerable.Range(0, k is Kind.Spider or Kind.FortyThieves ? 104 : 52).Select(i => k == Kind.Spider ? (i / 13 / suits) * 52 + (i / 13 % suits) * 13 + i % 13 : i);
        b.Stock = Shuffle(deal, ids).ToList();
        if (k == Kind.FreeCell)
        {
            for (int i = 0; i < 52; i++)
                b.Columns[i % 8].Add(b.Stock[i]);
            b.Stock.Clear();
        }
        else if (b.Peaks)
        {
            for (int i = 0; i < 28; i++)
                b.Columns[i].Add(b.Stock[i]);
            b.Stock = b.Stock.Skip(28).Reverse().ToList();
            if (k == Kind.TriPeaks)
                b.Waste.Add(Pop(b.Stock));
        }
        else if (k is Kind.Klondike or Kind.Yukon)
        {
            b.Hidden = Enumerable.Range(0, 7).ToArray();
            for (int r = 0; r < 7; r++)
                for (int c = r; c < 7; c++)
                    b.Columns[c].Add(Pop(b.Stock));
            if (k == Kind.Yukon)
                for (int r = 0; r < 4; r++)
                    for (int c = 1; c < 7; c++)
                        b.Columns[c].Add(Pop(b.Stock));
        }
        else
        {
            int count = k == Kind.Spider ? 54 : k == Kind.Golf ? 35 : 40;
            for (int i = 0; i < count; i++)
                b.Columns[i % n].Add(Pop(b.Stock));
            if (k == Kind.Spider)
                b.Hidden = [5, 5, 5, 5, 4, 4, 4, 4, 4, 4];
            if (k == Kind.Golf)
                b.Waste.Add(Pop(b.Stock));
        }
        return b;
    }
    static int Pop(List<int> p)
    {
        int x = p[^1];
        p.RemoveAt(p.Count - 1);
        return x;
    }
    public void Validate()
    {
        int count = Peaks ? 28 : Kind == Kind.FreeCell ? 8 : Kind is Kind.Spider or Kind.FortyThieves ? 10 : 7;
        if (Columns.Count != count || Hidden.Length != count || Hidden.Where((n, i) => n < 0 || n > Columns[i].Count).Any() || Homes.Count != (Kind == Kind.FortyThieves ? 8 : Kind is Kind.Spider or Kind.Pyramid or Kind.TriPeaks or Kind.Golf ? 0 : 4) || Cells.Count != (Kind == Kind.FreeCell ? 4 : 0) || Cells.Any(c => c.Count > 1) || Homes.Any(c => c.Count > 13) || !(Suits is 1 or 2 or 4) || Pass < 1 || Pass > 3)
            throw new InvalidDataException("Invalid saved board structure");
        var ids = Columns.SelectMany(p => p).Concat(Stock).Concat(Waste).Concat(Homes.SelectMany(p => p)).Concat(Cells.SelectMany(p => p)).Concat(Completed).ToList();
        if (ids.Any(id => id < 0 || id > (Kind == Kind.Spider ? 415 : Kind == Kind.FortyThieves ? 103 : 51)) || ids.Distinct().Count() != ids.Count)
            throw new InvalidDataException("Invalid physical cards");
    }
    public Board Copy() => new() { Kind = Kind, Suits = Suits, Columns = Columns.Select(p => p.ToList()).ToList(), Hidden = (int[])Hidden.Clone(), Homes = Homes.Select(p => p.ToList()).ToList(), Cells = Cells.Select(p => p.ToList()).ToList(), Stock = Stock.ToList(), Waste = Waste.ToList(), Completed = Completed.ToList(), Pass = Pass };
    public List<int> Stack(Place p) => p.Zone switch { Zone.Column => Columns[p.Index], Zone.Cell => Cells[p.Index], Zone.Home => Homes.Count > p.Index ? Homes[p.Index] : Completed.Skip(p.Index).Take(1).ToList(), Zone.Waste => Waste.TakeLast(1).ToList(), _ => [] };
    List<int> Mutable(Place p) => p.Zone switch { Zone.Column => Columns[p.Index], Zone.Cell => Cells[p.Index], Zone.Home => Homes[p.Index], Zone.Waste => Waste, _ => Stock };
    public List<(int X, int Row)> Slots()
    {
        var r = new List<(int, int)>();
        if (Kind == Kind.Pyramid)
        {
            for (int row = 0; row < 7; row++)
                for (int j = 0; j <= row; j++)
                    r.Add((6 - row + 2 * j, row));
        }
        else
        {
            int[][] rows = [[3, 9, 15], [2, 4, 8, 10, 14, 16], Enumerable.Range(0, 9).Select(i => 2 * i + 1).ToArray(), Enumerable.Range(0, 10).Select(i => 2 * i).ToArray()];
            for (int row = 0; row < 4; row++)
                foreach (int x in rows[row])
                    r.Add((x, row));
        }
        return r;
    }
    public bool Exposed(int i)
    {
        var s = Slots();
        return Columns[i].Count > 0 && !s.Where((p, j) => p.Row == s[i].Row + 1 && Math.Abs(p.X - s[i].X) == 1 && Columns[j].Count > 0).Any();
    }
    public int Run(Place p)
    {
        var a = Stack(p);
        if (a.Count == 0)
            return 0;
        if (Peaks)
            return p.Zone == Zone.Column ? (Exposed(p.Index) ? 1 : 0) : p.Zone == Zone.Waste && Kind == Kind.Pyramid ? 1 : 0;
        if (p.Zone == Zone.Home)
            return Kind == Kind.Klondike ? 1 : 0;
        if (p.Zone == Zone.Waste)
            return Kind is Kind.Klondike or Kind.FortyThieves ? 1 : 0;
        if (p.Zone == Zone.Cell)
            return 1;
        if (p.Zone != Zone.Column)
            return 0;
        int visible = a.Count - Hidden[p.Index];
        if (Kind is Kind.Klondike or Kind.Yukon)
            return visible;
        if (Kind is Kind.Golf or Kind.FortyThieves)
            return 1;
        int n = 1;
        while (n < visible)
        {
            var c = new Card(a[a.Count - n]);
            var l = new Card(a[a.Count - n - 1]);
            if (Kind == Kind.Spider ? c.Suit != l.Suit || c.Rank + 1 != l.Rank : !c.Fits(l))
                break;
            n++;
        }
        return n;
    }
    public int Capacity(Place to) => (1 + Cells.Count(p => p.Count == 0)) << Columns.Where((p, i) => p.Count == 0 && to != new Place(Zone.Column, i)).Count();
    public bool Valid(Place p) => p.Index >= 0 && (p.Zone switch { Zone.Column => p.Index < Columns.Count, Zone.Cell => p.Index < Cells.Count, Zone.Home => p.Index < (Kind == Kind.Spider ? 8 : Homes.Count), Zone.Stock or Zone.Waste => p.Index == 0, _ => false });
    public bool Allows(Move m)
    {
        if (!Valid(m.From) || !Valid(m.To))
            return false;
        if (Won)
            return false;
        if (m == Move.Draw)
            return Kind switch
            {
                Kind.Spider => Stock.Count >= 10 && Columns.All(p => p.Count > 0),
                Kind.Klondike => Stock.Count + Waste.Count > 0,
                Kind.Pyramid => Stock.Count > 0 || Pass < 3 && Waste.Count > 0,
                Kind.TriPeaks or Kind.Golf or Kind.FortyThieves => Stock.Count > 0,
                _ => false
            };
        if (m.Count <= 0 || m.Count > Run(m.From))
            return false;
        var c = new Card(Stack(m.From)[^m.Count]);
        if (Peaks)
        {
            if (Kind == Kind.Pyramid)
                return m.Count == 1 && (m.To == m.From ? c.Rank == 13 : Run(m.To) == 1 && c.Rank + new Card(Stack(m.To)[^1]).Rank == 13);
            return m.To.Zone == Zone.Waste && Waste.Count > 0 && Math.Abs(c.Rank - new Card(Waste[^1]).Rank) is 1 or 12;
        }
        if (m.From == m.To)
            return false;
        if (Kind == Kind.Golf)
            return m.To.Zone == Zone.Waste && Waste.Count > 0 && Math.Abs(c.Rank - new Card(Waste[^1]).Rank) == 1;
        if (m.To.Zone == Zone.Home)
            return Kind != Kind.Spider && m.Count == 1 && c.Suit == m.To.Index % 4 && c.Rank == Homes[m.To.Index].Count + 1;
        if (m.To.Zone == Zone.Cell)
            return Kind == Kind.FreeCell && m.Count == 1 && Cells[m.To.Index].Count == 0;
        if (m.To.Zone != Zone.Column)
            return false;
        var target = Columns[m.To.Index];
        if (Kind == Kind.FreeCell && m.Count > Capacity(m.To))
            return false;
        if (target.Count == 0)
            return Kind is Kind.FreeCell or Kind.Spider or Kind.FortyThieves || c.Rank == 13;
        var l = new Card(target[^1]);
        return Kind == Kind.Spider ? c.Rank + 1 == l.Rank : Kind == Kind.FortyThieves ? c.Suit == l.Suit && c.Rank + 1 == l.Rank : c.Fits(l);
    }
    public bool Play(Move m)
    {
        if (!Allows(m))
            return false;
        if (m == Move.Draw)
        {
            if (Kind == Kind.Spider)
            {
                foreach (var p in Columns)
                    p.Add(Pop(Stock));
                Settle();
            }
            else if (Stock.Count > 0)
                Waste.Add(Pop(Stock));
            else
            {
                Stock = Waste.AsEnumerable().Reverse().ToList();
                Waste.Clear();
                if (Kind == Kind.Pyramid)
                    Pass++;
            }
            return true;
        }
        var source = Mutable(m.From);
        var cards = source.TakeLast(m.Count).ToList();
        source.RemoveRange(source.Count - m.Count, m.Count);
        if (Peaks && Kind == Kind.Pyramid)
        {
            if (m.To != m.From)
            {
                var other = Mutable(m.To);
                other.RemoveAt(other.Count - 1);
            }
        }
        else
            Mutable(m.To).AddRange(cards);
        if (m.From.Zone == Zone.Column && Hidden[m.From.Index] > 0 && Hidden[m.From.Index] == source.Count)
            Hidden[m.From.Index]--;
        if (Kind == Kind.Spider)
            Settle();
        return true;
    }
    void Settle()
    {
        for (int i = 0; i < Columns.Count; i++)
        {
            while (true)
            {
                var a = Columns[i];
                if (Hidden[i] > 0 && a.Count == Hidden[i])
                    Hidden[i]--;
                if (Run(new(Zone.Column, i)) != 13)
                    break;
                Completed.Add(a[^13]);
                a.RemoveRange(a.Count - 13, 13);
            }
        }
    }
    public List<Place> Places() => Kind == Kind.FreeCell ? Enumerable.Range(0, 8).Select(i => new Place(Zone.Column, i)).Concat(Enumerable.Range(0, 4).Select(i => new Place(Zone.Cell, i))).Concat(Enumerable.Range(0, 4).Select(i => new Place(Zone.Home, i))).ToList() : new[] { new Place(Zone.Stock), new Place(Zone.Waste) }.Concat(Enumerable.Range(0, Homes.Count).Select(i => new Place(Zone.Home, i))).Concat(Enumerable.Range(0, Columns.Count).Select(i => new Place(Zone.Column, i))).ToList();
    public List<Move> Options(Place p, int n) => Places().Select(to => new Move(p, n, to)).Where(Allows).ToList();
    public List<Move> Moves()
    {
        var result = new List<Move>();
        if (Peaks)
        {
            var all = Enumerable.Range(0, 28).Where(Exposed).Select(i => new Place(Zone.Column, i)).ToList();
            if (Kind == Kind.Pyramid)
            {
                all.Add(new(Zone.Waste));
                for (int i = 0; i < all.Count; i++)
                    foreach (var q in all.Skip(i))
                    {
                        var m = new Move(all[i], 1, q);
                        if (Allows(m))
                            result.Add(m);
                    }
            }
            else
                foreach (var p in all)
                {
                    var m = new Move(p, 1, new(Zone.Waste));
                    if (Allows(m))
                        result.Add(m);
                }
        }
        else
            foreach (var p in Places())
                for (int n = 1; n <= Run(p); n++)
                    foreach (var m in Options(p, n))
                    {
                        if (m.To.Zone == Zone.Column && Stack(m.To).Count == 0 && p.Zone == Zone.Column && n == Stack(p).Count)
                            continue;
                        if (Kind == Kind.FreeCell && p.Zone == Zone.Cell && m.To.Zone == Zone.Cell)
                            continue;
                        result.Add(m);
                    }
        if (Allows(Move.Draw))
            result.Add(Move.Draw);
        return Peaks ? result : result.OrderByDescending(Priority).ToList();
    }
    int Priority(Move m)
    {
        if (Kind == Kind.FreeCell)
            return m.To.Zone == Zone.Home ? 100 : m.To.Zone == Zone.Column ? (Stack(m.To).Count == 0 ? 20 : 40) + m.Count : 0;
        if (Kind == Kind.Spider)
        {
            if (m == Move.Draw)
                return -1;
            int start = Stack(m.From).Count - m.Count;
            bool suited = Stack(m.To).Count > 0 && new Card(Stack(m.To)[^1]).Suit == new Card(Stack(m.From)[start]).Suit;
            return (suited && Run(m.To) + m.Count == 13 ? 100 : 0) + (start == Hidden[m.From.Index] && start > 0 ? 40 : 0) + (suited ? 20 : 0) + (start == 0 ? 10 : 0) - (m.Count < Run(m.From) ? 25 : 0);
        }
        if (Kind == Kind.Klondike)
        {
            if (m.From.Zone == Zone.Home)
                return 0;
            if (m.From.Zone == Zone.Column && Hidden[m.From.Index] > 0 && m.Count == Run(m.From))
                return 5;
            return m.To.Zone == Zone.Home ? 4 : m.From.Zone == Zone.Waste ? 3 : m == Move.Draw ? 1 : 2;
        }
        return m.To.Zone == Zone.Home ? 6 : m.From.Zone == Zone.Column && Hidden[m.From.Index] > 0 && m.Count == Run(m.From) ? 5 : m.From.Zone == Zone.Waste ? 4 : m == Move.Draw ? 0 : Stack(m.To).Count == 0 ? 1 : 2;
    }
    public void CollectSafe()
    {
        if (Homes.Count == 0)
            return;
        while (true)
        {
            Move? found = null;
            var sources = Kind == Kind.FreeCell || Kind == Kind.Klondike ? Places() : Enumerable.Range(0, Columns.Count).Select(i => new Place(Zone.Column, i)).Append(new(Zone.Waste));
            foreach (var p in sources)
            {
                if (p.Zone == Zone.Home || Stack(p).Count == 0)
                    continue;
                var c = new Card(Stack(p)[^1]);
                bool safe = Kind == Kind.FortyThieves ? Homes.Where((h, i) => i % 4 == c.Suit).All(h => h.Count >= c.Rank - 1) : c.Rank <= 2 || Homes.Where((h, i) => new Card(i * 13).Red != c.Red).All(h => h.Count >= c.Rank - 1);
                if (!safe)
                    continue;
                found = Options(p, 1).Where(m => m.To.Zone == Zone.Home).Select(m => (Move?)m).FirstOrDefault();
                if (found != null)
                    break;
            }
            if (found is not Move move)
                break;
            Play(move);
        }
    }
    public Board? Finish()
    {
        if (Won || Homes.Count == 0 || Kind != Kind.FreeCell && (Stock.Count > 0 || Hidden.Any(i => i > 0)))
            return null;
        var copy = Copy();
        if (Kind is Kind.FreeCell or Kind.Klondike)
            copy.CollectSafe();
        else
            while (copy.Moves().FirstOrDefault(m => m.To.Zone == Zone.Home) is var m && m.Count > 0)
                copy.Play(m);
        return copy.Won ? copy : null;
    }
}
