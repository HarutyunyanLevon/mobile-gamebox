using System.Numerics;

namespace Gamebox.Match3.Rules;

// One half of a rocket (spec 19-21). Pos/Dir in cells (X = col, Y = row). hit = shared by all that were launched together, so that they hit a piece once.
public class Destroyer(Cell from, Vector2 dir, int id, HashSet<Piece> hit)
{
    public readonly Cell From = from;
    public readonly Vector2 Dir = dir;
    public readonly int Id = id; // of the Launched it comes from
    public float Dist { get; internal set; } // cells flown, below 0 while it pulls back
    internal int Done;
    internal readonly HashSet<Piece> Hit = hit;
    public Vector2 Pos => new Vector2(From.Col, From.Row) + Dir * Dist;
}
