namespace Gamebox.Match3.Rules;

public record Run(List<Cell> Cells, bool IsHorizontal, bool IsSquare = false);

public static class Matcher
{
    public const int MinRun = 3; // spec 7: 3+ in a row
    static readonly Layer[] Layers = Missing.Values<Layer>();

    // Runs of MinRun+ idle matchable pieces, by colour whatever the type, else by type; crossing runs share a cell. Plus 2x2 squares.
    // Runs every step, so it makes a list only for a real run.
    public static IReadOnlyList<Run> FindRuns(Board board)
    {
        List<Run>? runs = null;
        for (int i = 0; i < board.Size; i++)
        {
            Scan(board, ref runs, i, true);
            Scan(board, ref runs, i, false);
        }
        for (int r = 0; r < board.Size - 1; r++)
            for (int c = 0; c < board.Size - 1; c++)
            {
                var at = new Cell(r, c);
                if (Color(board, at) is { } color && Color(board, new(r, c + 1)) == color && Color(board, new(r + 1, c)) == color && Color(board, new(r + 1, c + 1)) == color)
                    (runs ??= []).Add(new Run([.. Square(at)], false, true));
            }
        return runs ?? (IReadOnlyList<Run>)Array.Empty<Run>();
    }

    internal static Cell[] Square(Cell at) => [at, new(at.Row, at.Col + 1), new(at.Row + 1, at.Col), new(at.Row + 1, at.Col + 1)];

    static PieceColor? Color(Board board, Cell at) => Key(board, at)?.Item2;

    // What it matches with: its colour, or its type if it has none. Null if it matches nothing now.
    static (PieceType?, PieceColor?)? Key(Board board, Cell at) =>
        board.InBounds(at) && board[at] is { State: PieceState.Idle, Type: { CanMatch: true, IsLarge: false } } p ? (p.Color != null ? null : p.Type, p.Color) : null;

    // Runs sharing a cell (so the same colour) form one group, e.g. an L or T.
    internal static List<List<Run>> Groups(IReadOnlyList<Run> runs)
    {
        var groups = new List<List<Run>>();
        foreach (var run in runs)
        {
            var g = new List<Run> { run };
            foreach (var o in groups.Where(o => o.Any(x => x.Cells.Intersect(run.Cells).Any())).ToList())
            {
                g.AddRange(o);
                groups.Remove(o);
            }
            groups.Add(g);
        }
        return groups;
    }

    // A bonus at rest that nothing holds: a tap fires it.
    public static bool CanFire(Board board, Cell at) => board.InBounds(at) && board[at] is { State: PieceState.Idle, Type.IsBonus: true } && board.CanSwap(at);

    // First adjacent swap (right or down) that makes a match, else a bonus to tap: then both cells are its own. Null if there is none.
    public static (Cell, Cell)? FindMove(Board board)
    {
        for (int r = 0; r < board.Size; r++)
            for (int c = 0; c < board.Size; c++)
                foreach (var b in new[] { new Cell(r, c + 1), new Cell(r + 1, c) })
                    if (MakesMatch(board, new(r, c), b)) return (new(r, c), b);
        foreach (var at in board.Cells)
            if (CanFire(board, at)) return (at, at);
        return null;
    }

    // Whether swapping them would make a match or fire a bonus; for the same cell twice, whether a tap would.
    public static bool IsMove(Board board, Cell a, Cell b) =>
        a == b ? CanFire(board, a) : MakesMatch(board, a, b) || (Free(board, a) && Free(board, b) && (board[a]!.Type.IsBonus || board[b]!.Type.IsBonus));

    static bool Free(Board board, Cell at) => board.InBounds(at) && board.CanSwap(at);

    // Whether swapping them would create a match that hits something.
    static bool MakesMatch(Board board, Cell a, Cell b)
    {
        if (!Free(board, a) || !Free(board, b)) return false;
        (board[a], board[b]) = (board[b], board[a]);
        bool match = FindRuns(board).Any(run => (run.Cells.Contains(a) || run.Cells.Contains(b)) && run.Cells.Any(at => Layers.Any(l => board[at, l] is { Type.HitByMatch: true })));
        (board[a], board[b]) = (board[b], board[a]);
        return match;
    }

    static void Scan(Board board, ref List<Run>? runs, int line, bool horizontal)
    {
        int start = 0;
        (PieceType?, PieceColor?)? key = null;
        for (int j = 0; j <= board.Size; j++)
        {
            var k = Key(board, At(line, j, horizontal));
            if (k != null && k == key) continue;
            if (key != null && j - start >= MinRun)
            {
                var cells = new List<Cell>();
                for (int i = start; i < j; i++) cells.Add(At(line, i, horizontal));
                (runs ??= []).Add(new Run(cells, horizontal));
            }
            (start, key) = (j, k);
        }
    }

    static Cell At(int line, int j, bool horizontal) => horizontal ? new(line, j) : new(j, line);
}
