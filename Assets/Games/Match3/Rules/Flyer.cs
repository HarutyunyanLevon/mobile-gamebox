using System.Numerics;

namespace Gamebox.Match3.Rules;

// A fired butterfly on its way. Pos in cells (X = col, Y = row).
public class Flyer(Vector2 pos, int id, PieceType? cargo = null)
{
    public Vector2 Pos { get; internal set; } = pos;
    public Vector2 Way { get; internal set; }
    public readonly int Id = id; // of the Fired or ComboStarted it comes from
    public readonly PieceType? Cargo = cargo; // the bonus it carries, which fires where it arrives
    internal Piece? Target;
    internal bool Leaving; // found nothing to hit
}
