namespace Gamebox.Match3.Rules.Tests;

public class GameConfigTests
{
    [Test]
    public void TheDefaultsAreValid() => new GameConfig().Validate();

    static readonly GameConfig[] Bad =
    [
        new() { Colors = 4 }, new() { Colors = 6 }, new() { MinMoves = 0 }, new() { MinMoves = 9 }, new() { StepsPerSecond = 0 },
        new() { Moves = 0 }, new() { Duration = 0 }, new() { Duration = -5 }, new() { Duration = float.NaN },
    ];

    [TestCaseSource(nameof(Bad))]
    public void BadValueIsRejected(GameConfig cfg) => Assert.Contains(" must be ", Assert.Throws<InvalidDataException>(cfg.Validate).Message);
}

public class PieceTypesTests
{
    [Test]
    public void AGoodTableIsReadById() => Assert.Equal(TestBoards.Types, PieceTypes.Table(TestBoards.Types.Values));

    static readonly PieceType Good = new() { Id = "good", Symbol = 'X' };
    static readonly PieceType[] Bad =
    [
        Good with { Id = "" }, Good with { Id = "gem" }, Good with { Symbol = 'G' }, Good with { Symbol = '.' }, Good with { Symbol = ' ' }, Good with { Symbol = '\0' },
        Good with { Width = 0 }, Good with { Height = 0 }, Good with { Hp = 0 }, Good with { ActSeconds = -1 }, Good with { ActSeconds = float.NaN }, Good with { ActMoves = -1 },
        Good with { DropChance = 1.1f }, Good with { DropChance = float.NaN },
    ];

    [TestCaseSource(nameof(Bad))]
    public void BadPieceIsRejected(PieceType bad)
    {
        PieceTypes.Table([TestBoards.Gem, Good]);
        Assert.StartsWith($"Piece '{bad.Id}': ", Assert.Throws<InvalidDataException>(() => PieceTypes.Table([TestBoards.Gem, bad])).Message);
    }
}

public class BoardTests
{
    static readonly Cell C = new(0, 0);

    [Test]
    public void TopPrefersCoverThenMainThenNull()
    {
        var b = new Board(TestBoards.Size);
        Assert.Null(b.Top(C));
        var main = new Piece(TestBoards.Gem, PieceColor.Red);
        b[C] = main;
        Assert.Same(main, b.Top(C));
        Assert.Same(main, b[C, Layer.Main]);
        var cover = new Piece(TestBoards.Gem, null);
        b[C, Layer.Cover] = cover;
        Assert.Same(cover, b.Top(C));
    }

    [Test]
    public void SessionBoardSizeComesFromConfig()
    {
        var s = new GameSession(new GameConfig { BoardSize = 6, Colors = 5 }, new Random(1), TestBoards.Types, TestBoards.Plain);
        Assert.Equal(6, s.Sim.Board.Size);
        Assert.False(s.Sim.Board.InBounds(new(6, 0)));
    }
}
