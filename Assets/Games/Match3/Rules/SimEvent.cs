using System.Numerics;

namespace Gamebox.Match3.Rules;

// What killed a piece. Fired: it went off by itself. Combo: used up in one.
public enum Source { Match, Above, Blast, Rocket, Zap, Butterfly, Hammer, Fired, Combo, Collect, Cheat }

// And from where (X = col, Y = row): the middle of the match or blast, the start of the rocket, the colour ball, the cell where the combo fires.
public readonly record struct Blow(Source Source, Vector2 From);

// Why a bonus fired. Match is only for paint. Butterfly: carried and dropped by one. ColorBall, Finale: turned from a candy by them.
public enum FiredBy { Tap, Swap, Match, Hit, Butterfly, ColorBall, Finale }

// The cell of a piece larger than one is its top-left one. Id = the same for everything that one fired bonus or combo does.
public abstract record SimEvent
{
    internal bool IsMove => this is Swapped or Fired { By: FiredBy.Tap };
}

public record Matched(List<(PieceColor? Color, List<Cell> Cells, int Kills)> Groups, int Chain) : SimEvent; // Kills = how many Killed the group caused: the last ones of the tick, group by group
public record Destroyed(Cell Cell) : SimEvent;
public record Landed(Cell Cell) : SimEvent;
public record Created(Cell Cell, PieceType Type, List<Cell> From) : SimEvent; // From = the matched cells it is made of
public record Dropped(Cell Cell, PieceType Type) : SimEvent;
public record Damaged(Cell Cell, PieceType Type, int Hp) : SimEvent;
public record Killed(Cell Cell, PieceType Type, PieceColor? Color, int Chain, Blow Blow) : SimEvent; // a piece started dying drawn in Cell; scores
public record Collected(Cell Cell, PieceType Type, PieceColor? Color, int Chain, Blow Blow) : Killed(Cell, Type, Color, Chain, Blow); // not destroyed: it leaves from the bottom row
public record Spread(Cell From, Cell To, Piece Eaten) : SimEvent; // a new piece like the one in From grows in To, in place of Eaten
public record Recolored(Cell Cell, PieceColor Color) : SimEvent;
public record Swapped(Cell A, Cell B) : SimEvent;
public record SwappedBack(Cell A, Cell B) : SimEvent;

public record Fired(Cell Cell, Effect Effect, PieceColor? Color, FiredBy By, int Id) : SimEvent; // a single bonus; Color only of paint
public record ComboStarted(Cell At, Cell From, PieceType Dragged, PieceType Other, int Id) : SimEvent; // Dragged came from From to At. The effect follows after MergeTime
public record Launched(Cell Cell, bool Row, bool Column, int Reach, int Id) : SimEvent; // rockets leave along the row, the column or both, and Reach more on each side
public record Exploded(Cell Cell, int Radius, int Strength, int Id) : SimEvent; // hits the square around Cell now
public record Zapped(Cell From, Vector2 At, PieceColor? Color, int Id) : SimEvent; // a colour ball fired from From reached a candy drawn at At (X = col, Y = row)
public record Transformed(Cell Cell, PieceType Type, int Id) : SimEvent; // the candy a colour ball just zapped is this bonus now
public record Painted(Cell Cell, PieceColor Color, List<Cell> Cells) : SimEvent;

public record ReshuffleStarted(bool Requested) : SimEvent; // not requested: no moves were left
public record GoalReached(PieceType Type) : SimEvent;
public record NoMoves : SimEvent;
public record FinaleStarted(int Count) : SimEvent; // how many bonuses the left over moves or time give
public record FinaleBonus(Cell Cell, PieceType Type, int Index, int Count) : SimEvent; // a candy turned into one; they go off in the same order, as Fired by Finale
public record FinaleEnded : SimEvent;
