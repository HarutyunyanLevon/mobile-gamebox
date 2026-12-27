using System.Numerics;

namespace Gamebox.Match3.Rules;

// Pieces sliding into each other's cells, and back if nothing matches (spec 10).
class Swaps(Board board, GameConfig cfg, List<SimEvent> events)
{
    class Swap(Cell a, Cell b)
    {
        public readonly Cell A = a, B = b;
        public float T;
        public bool Returning;
    }

    public int Count => _swaps.Count;
    public IReadOnlyList<Cell> Moved => _moved; // pairs of cells a player swap moved a piece into, resolved this tick (spec 16, 24)
    public List<Piece> CutShort { get; } = []; // bonuses whose partner was destroyed on the way: the swap costs a move, so they fire
    readonly List<Swap> _swaps = [];
    readonly List<Cell> _moved = [];

    public bool TryStart(Cell a, Cell b)
    {
        if (!board.InBounds(a) || !board.InBounds(b) || !a.IsAdjacent(b)) return false;
        if (!Free(a) || !Free(b)) return false;
        var s = new Swap(a, b);
        Exchange(s);
        _swaps.Add(s);
        return true;
    }

    bool Free(Cell c) => board[c] is { State: PieceState.Idle } && board.CanSwap(c);

    public void Tick(float dt)
    {
        _moved.Clear();
        if (_swaps.Count == 0) return;
        foreach (var s in _swaps.ToList())
        {
            s.T += dt;
            float k = Math.Max(0, 1 - s.T / cfg.Movement.SwapTime);
            board[s.A]!.Offset = Delta(s.A, s.B) * k;
            board[s.B]!.Offset = Delta(s.B, s.A) * k;
            board[s.A]!.Progress = board[s.B]!.Progress = 1 - k;
            if (s.T < cfg.Movement.SwapTime) continue;

            board[s.A]!.State = board[s.B]!.State = PieceState.Idle;
            board[s.A]!.Progress = board[s.B]!.Progress = 0;
            if (!s.Returning && !board[s.A]!.Type.IsBonus && !board[s.B]!.Type.IsBonus && !Matcher.FindRuns(board).Any(r => r.Cells.Contains(s.A) || r.Cells.Contains(s.B)))
            {
                s.Returning = true;
                s.T = 0;
                Exchange(s);
            }
            else
            {
                if (!s.Returning) _moved.AddRange([s.A, s.B]);
                events.Add(s.Returning ? new SwappedBack(s.A, s.B) : new Swapped(s.A, s.B));
                _swaps.Remove(s);
            }
        }
    }

    // A piece of the swap is being destroyed: the other one stays in its new cell, so the swap counts.
    public void Cancel(Cell at)
    {
        foreach (var s in _swaps.Where(s => s.A == at || s.B == at).ToList())
        {
            _swaps.Remove(s);
            var other = board[s.A == at ? s.B : s.A]!; // shortcut: the partner snaps to its cell
            if (!s.Returning)
            {
                events.Add(new Swapped(s.A, s.B));
                if (other.Type.IsBonus) CutShort.Add(other);
            }
            other.State = PieceState.Idle;
            other.Offset = Vector2.Zero;
            other.Progress = 0;
        }
    }

    void Exchange(Swap s)
    {
        (board[s.A], board[s.B]) = (board[s.B], board[s.A]);
        foreach (var (at, from) in new[] { (s.A, s.B), (s.B, s.A) })
        {
            board[at]!.State = PieceState.Swapping;
            board[at]!.Offset = Delta(at, from);
        }
    }

    static Vector2 Delta(Cell at, Cell from) => new(from.Col - at.Col, from.Row - at.Row);
}
