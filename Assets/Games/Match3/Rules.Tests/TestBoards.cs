using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

static class TestBoards
{
    public static readonly int Size = new GameRules().BoardSize;
    public static readonly PieceType Gem = new() { Id = "gem", Symbol = 'G', CanFall = true, CanSwap = true, CanMatch = true, HasColor = true, HitByMatch = true, HitByBonus = true };
    public static readonly PieceType Bomb = new() { Id = "bomb", Symbol = '*', CanFall = true, CanSwap = true, HitByBonus = true, Effect = Effect.Bomb, FiresOnSwap = true };
    public static readonly PieceType LineH = Bomb with { Id = "line_h", Symbol = '-', Effect = Effect.LineH };
    public static readonly PieceType LineV = Bomb with { Id = "line_v", Symbol = '|', Effect = Effect.LineV };
    public static readonly PieceType ColorBall = Bomb with { Id = "color_ball", Symbol = 'O', Effect = Effect.Color };
    public static readonly PieceType Butterfly = Bomb with { Id = "butterfly", Symbol = 'F', Effect = Effect.Fly };
    public static readonly PieceType Ice = new() { Id = "ice", Symbol = 'I', Layer = Layer.Cover, Hp = 2, CanBlock = true, HitByMatch = true, HitByBonus = true };
    public static readonly PieceType Box = new() { Id = "box", Symbol = 'B', Hp = 2, CanBlock = true, HitByNear = true, HitByBonus = true, DropChance = 0.3f };
    public static readonly PieceType Jelly = new() { Id = "jelly", Symbol = 'J', Layer = Layer.Bottom, HitByAbove = true };
    public static readonly PieceType Stone = new() { Id = "stone", Symbol = 'T', CanFall = true, HitByBonus = true };
    public static readonly PieceType Slime = new() { Id = "slime", Symbol = 'S', CanBlock = true, HitByNear = true, HitByBonus = true, Act = Act.Spread, ActSeconds = 4, ActMoves = 1 };
    public static readonly PieceType Cherry = new() { Id = "cherry", Symbol = 'H', CanFall = true, CanSwap = true, Collect = true };
    public static readonly PieceType Chameleon = Gem with { Id = "chameleon", Symbol = 'M', Act = Act.Recolor, ActSeconds = 3, ActMoves = 1 };
    public static readonly PieceType Paint = Gem with { Id = "paint", Symbol = 'P', Effect = Effect.Paint };
    public static readonly PieceType Cake = new() { Id = "cake", Symbol = 'C', Width = 2, Height = 2, Hp = 8, CanBlock = true, HitByNear = true, HitByBonus = true, DropChance = 1 };
    public static readonly PieceType Wafer = new() { Id = "wafer", Symbol = 'W', Width = 2, Hp = 2, CanFall = true, HitByNear = true, HitByBonus = true };
    public static readonly Dictionary<string, PieceType> Types = new[] { Gem, LineH, LineV, Bomb, Ice, Box, Jelly, Stone, Slime, Cherry, Chameleon, ColorBall, Butterfly, Paint, Cake, Wafer }.ToDictionary(t => t.Id);
    public static readonly Level Plain = new("Plain", [(Gem, 1)]);

    public static Simulation Sim(Board b) => new(b, new Random(1), new GameConfig(), Types, Plain.Spawn);

    // A tap on the bonus: it fires in the first tick.
    public static Simulation Fire(this Simulation s, int r, int c)
    {
        Assert.True(s.TryFire(new(r, c)));
        return s;
    }

    // Rows of letters R G B Y P; lowercase = falling piece, '.' = empty. Missing rows/cols stay empty.
    public static Board Parse(params string[] rows)
    {
        var board = new Board(Size);
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
            {
                char ch = rows[r][c];
                if (ch == '.') continue;
                var color = char.ToUpper(ch) switch
                {
                    'R' => PieceColor.Red, 'G' => PieceColor.Green, 'B' => PieceColor.Blue,
                    'Y' => PieceColor.Yellow, 'P' => PieceColor.Purple,
                    _ => throw new ArgumentException($"bad char '{ch}'"),
                };
                board[r, c] = new Piece(Gem, color) { State = char.IsLower(ch) ? PieceState.Falling : PieceState.Idle };
            }
        return board;
    }

    // Parse, then fill every empty cell with a Y/P checker (or the next colour that makes no run), so the board is full and still.
    public static Board Full(params string[] rows)
    {
        var board = Parse(rows);
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                if (board[r, c] == null)
                    for (int k = 0; k < 5; k++)
                    {
                        board[r, c] = new Piece(Gem, (PieceColor)((k + 3 + (r + c) % 2) % 5)); // Y/P checker first
                        if (!Matcher.FindRuns(board).Any(run => run.Cells.Contains(new(r, c)))) break;
                    }
        return board;
    }

    // Each colour a knight's move away from the next of it: no runs, no squares and no moves.
    public static Board Dead() => Parse("RGBYPRGB", "BYPRGBYP", "PRGBYPRG", "GBYPRGBY", "YPRGBYPR", "RGBYPRGB", "BYPRGBYP", "PRGBYPRG");

    public static IEnumerable<Piece?> Pieces(Board board) =>
        from r in Enumerable.Range(0, board.Size) from c in Enumerable.Range(0, board.Size) select board[r, c];

    // Every piece is in exactly the cells it covers, and nowhere twice.
    public static void AssertWhole(Board board)
    {
        foreach (var layer in Missing.Values<Layer>())
        {
            var seen = new HashSet<Piece>();
            int covered = 0;
            foreach (var (at, p) in board.Pieces(layer))
            {
                if (!seen.Add(p)) Assert.Fail($"{p.Type.Id} is at {at} and in another place too");
                foreach (var c in p.Type.CellsFrom(at))
                    if (board[c, layer] != p) Assert.Fail($"{p.Type.Id} at {at} misses {c}");
                covered += p.Type.Width * p.Type.Height;
            }
            Assert.Equal(board.Cells.Count(c => board[c, layer] != null), covered);
        }
    }

    public static bool Contains(Board board, Piece piece) => Pieces(board).Contains(piece);
}
