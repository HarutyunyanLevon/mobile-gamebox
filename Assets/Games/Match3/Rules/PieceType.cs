using System.Numerics;

namespace Gamebox.Match3.Rules;

public enum Layer { Bottom, Main, Cover }

public enum Effect { None, LineH, LineV, Bomb, Color, Fly, Paint }

public enum Act { None, Spread, Recolor }

// What hits a piece: a match on it, a match beside it, a bonus, the Main piece above it dying.
public enum Cause { Match, Near, Bonus, Above }

// Edited in the Inspector: Unity needs public fields.
[Serializable]
public record PieceType
{
    public string Id = "";
    public char Symbol; // in the grids of levels
    public Layer Layer = Layer.Main;
    public int Width = 1, Height = 1, Hp = 1;
    public bool CanFall, CanSwap, CanMatch, HasColor;
    public bool CanBlock; // nothing falls through its cell; a cover also holds the piece under it
    public bool HitByMatch, HitByNear, HitByBonus, HitByAbove;
    public Effect Effect;
    public bool FiresOnSwap; // also when tapped
    public Act Act;
    public float ActSeconds; // between two turns when time is the limit, 0 = never
    public int ActMoves; // the same when moves are
    public bool Collect; // leaves the board from the bottom row
    public float DropChance; // of a new bonus when it dies, 0-1

    public bool HitBy(Cause cause) => cause switch
    {
        Cause.Match => HitByMatch,
        Cause.Near => HitByNear,
        Cause.Bonus => HitByBonus,
        _ => HitByAbove,
    };

    // It fires when tapped or swapped; two of them that combine make a combo.
    public bool IsBonus => FiresOnSwap && Effect != Effect.None;
    public bool Combines => IsBonus && Effect != Effect.Paint;
    public bool IsRocket => Effect is Effect.LineH or Effect.LineV;

    // An ordinary candy, which can turn into a bonus.
    public bool IsPlain => this is { Layer: Layer.Main, HasColor: true, CanMatch: true, Effect: Effect.None, Act: Act.None, IsLarge: false };

    public bool IsLarge => Width > 1 || Height > 1;

    // The cells it covers with its top-left one here, and the middle of them (X = col, Y = row).
    public IEnumerable<Cell> CellsFrom(Cell at) => from r in Enumerable.Range(0, Height) from c in Enumerable.Range(0, Width) select new Cell(at.Row + r, at.Col + c);
    public Vector2 Middle(Cell at) => new(at.Col + (Width - 1) / 2f, at.Row + (Height - 1) / 2f);
}

public static class PieceTypes
{
    public const char NoPiece = '.'; // an empty place in the grids of levels

    public static Dictionary<string, PieceType> Table(IEnumerable<PieceType> all)
    {
        var types = new Dictionary<string, PieceType>();
        foreach (var type in all)
        {
            if (type.Id == "") throw Bad(nameof(type.Id), "is missing");
            if (char.IsWhiteSpace(type.Symbol) || type.Symbol is NoPiece or '\0') throw Bad(nameof(type.Symbol), $"cannot be '{type.Symbol}'");
            if (types.Values.Any(t => t.Symbol == type.Symbol)) throw Bad(nameof(type.Symbol), $"'{type.Symbol}' is taken");
            if (type.Width < 1 || type.Height < 1 || type.Hp < 1) throw Bad("Width, Height and Hp", "must be at least 1");
            if (!(type.ActSeconds >= 0) || type.ActMoves < 0) throw Bad("ActSeconds and ActMoves", "cannot be negative");
            if (type.DropChance is not (>= 0 and <= 1)) throw Bad(nameof(type.DropChance), "must be 0 to 1");
            if (!types.TryAdd(type.Id, type)) throw Bad(nameof(type.Id), "is taken");

            InvalidDataException Bad(string field, string problem) => new($"Piece '{type.Id}': {field} {problem}");
        }
        return types;
    }
}
