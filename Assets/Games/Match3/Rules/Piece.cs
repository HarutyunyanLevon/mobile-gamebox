using System.Numerics;

namespace Gamebox.Match3.Rules;

public class Piece(PieceType type, PieceColor? color = null)
{
    public PieceType Type { get; } = type;
    PieceColor? _color = color;
    public PieceColor? Color { get => Type.HasColor ? _color : null; set => _color = value; }
    public PieceState State = PieceState.Idle;
    public Vector2 Offset; // visual drift from its cell, in cells (X = col, Y = row)
    public float Progress; // 0..1 of the current Swapping/Dying/Shuffling/Cracked/Growing animation, 0 otherwise; below 0 = Dying waits for what it fires
    public float Velocity; // fall speed, cells/s
    public int Hp = type.Hp;
}
