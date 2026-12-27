using System.Text;

namespace Gamebox.Match3.Rules;

// The kinds of entries in the match-3 log.
public static class LogFlag
{
    public const string None = "", Board = Log.BoardFlag, Swaps = "Swaps", Matches = "Matches", Bonuses = "Bonuses";
    public static readonly string[] All = [Swaps, Matches, Bonuses, Board];
}

public class GameLog : Log
{
    public void Board(Board board) => Info(BoardText(board), LogFlag.Board);

    public string Export(GameSession session, int seed) => string.Join('\n', [
        $"Level: {session.Level.Name}",
        FormattableString.Invariant($"Seed: {seed}"),
        FormattableString.Invariant($"Score: {session.Score}"),
        FormattableString.Invariant($"Time left: {session.TimeLeft:0.00}"),
        $"Moves left: {session.MovesLeft}",
        "Board:", BoardText(session.Sim.Board), "",
        .. Lines, ""]);

    // Logs the events of the last tick: call once after each session.Tick.
    public void Read(GameSession session)
    {
        Time = session.Elapsed;
        foreach (var e in session.Sim.Events)
            switch (e)
            {
                case Swapped s: Info($"Swapped {At(s.A)} with {At(s.B)}", LogFlag.Swaps, s.A, s.B); break;
                case SwappedBack s: Info($"Swapped back {At(s.A)} with {At(s.B)}: no match", LogFlag.Swaps, s.A, s.B); break;
                case Matched m:
                    foreach (var (color, cells, _) in m.Groups)
                        Info($"Matched {color?.ToString() ?? "uncoloured"} x{m.Chain}: {string.Join(' ', cells.Select(At))}", LogFlag.Matches, [.. cells]);
                    break;
                case Damaged d: Info($"Damaged {d.Type.Id} at {At(d.Cell)}: {d.Hp} hp left", LogFlag.Matches, d.Cell); break;
                case Collected c: Info($"Collected {c.Type.Id} at {At(c.Cell)}", LogFlag.Matches, c.Cell); break;
                case Spread s: Info($"{s.Eaten.Color} candy at {At(s.To)} taken over from {At(s.From)}", LogFlag.Matches, s.From, s.To); break;
                case Recolored r: Info($"{At(r.Cell)} turned {r.Color}", LogFlag.Matches, r.Cell); break;
                case Created c: Info($"Created {c.Type.Effect} at {At(c.Cell)}", LogFlag.Bonuses, c.Cell); break;
                case Dropped d: Info($"Dropped {d.Type.Id} at {At(d.Cell)}", LogFlag.Bonuses, d.Cell); break;
                case Fired f: Info($"Fired {f.Effect} at {At(f.Cell)}", LogFlag.Bonuses, f.Cell); break;
                case ComboStarted c: Info($"Combo {c.Dragged.Effect} with {c.Other.Effect} at {At(c.At)}", LogFlag.Bonuses, c.At, c.From); break;
                case Transformed t: Info($"{At(t.Cell)} turned into {t.Type.Effect}", LogFlag.Bonuses, t.Cell); break;
                case FinaleStarted f: Info($"Finale: {f.Count} bonuses", LogFlag.Bonuses); break;
                case FinaleBonus f: Info($"Finale {f.Index + 1}/{f.Count}: {f.Type.Effect} at {At(f.Cell)}", LogFlag.Bonuses, f.Cell); break;
                case Painted p: Info($"Painted {p.Color}: {string.Join(' ', p.Cells.Select(At))}", LogFlag.Bonuses, [.. p.Cells]); break;
                case Zapped z:
                    var hit = new Cell((int)MathF.Round(z.At.Y), (int)MathF.Round(z.At.X));
                    Info($"Zapped {z.Color} at {At(hit)}", LogFlag.Bonuses, hit);
                    break;
                case GoalReached g: Info($"Goal reached: {g.Type.Id}"); break;
                case ReshuffleStarted { Requested: true }: Info("Reshuffling (debug)"); break;
                case ReshuffleStarted: Warning("No moves left: reshuffling"); break;
                case NoMoves: Warning("No moves left, and a reshuffle cannot make one"); break;
            }
    }

    // Call once when the game is over: End can come between two ticks.
    public void End(GameSession session) => Info(session.Result switch
    {
        Result.Won => "Level complete",
        Result.Lost => $"Level lost, still needed: {string.Join(", ", session.GoalsLeft.Where(g => g.Left > 0).Select(g => $"{g.Type.Id} {g.Left}"))}",
        _ => "Game over",
    });

    static string BoardText(Board board)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < board.Size; r++)
        {
            if (r > 0) sb.Append('\n');
            for (int c = 0; c < board.Size; c++)
            {
                if (c > 0) sb.Append(' ');
                sb.Append(board[r, c] is { } p ? $"{p.Color?.ToString()[0] ?? '#'}{Mark(p.Type)}" : ". ");
            }
        }
        return sb.ToString();
    }

    static char Mark(PieceType type) => type is { Effect: Effect.None, Act: Act.None, CanMatch: true } ? ' ' : type.Symbol;
}
