using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

public class MoveFinderTests
{
    [Test]
    public void FindsHorizontalMove()
    {
        var board = TestBoards.Parse("RRGR");
        Assert.Equal((new Cell(0, 2), new Cell(0, 3)), Matcher.FindMove(board));
    }

    [Test]
    public void FindsVerticalMove()
    {
        var board = TestBoards.Parse("R", "R", "G", "R");
        Assert.Equal((new Cell(2, 0), new Cell(3, 0)), Matcher.FindMove(board));
    }

    [Test]
    public void NoMove_ReturnsNull_AndLeavesBoardIntact()
    {
        var board = TestBoards.Parse("RGBY", "BYRG", "RGBY", "BYRG");
        var before = board[0, 0];
        Assert.Null(Matcher.FindMove(board));
        Assert.Same(before, board[0, 0]);
    }

    static Board With(Board board, PieceType type, int r, int c)
    {
        board[new Cell(r, c), type.Layer] = new Piece(type);
        return board;
    }

    [TestCase("ice", 0, 0, true)]  // held, but only a part of the match
    [TestCase("ice", 0, 2, false)] // the gap
    [TestCase("ice", 0, 3, false)] // the mover
    [TestCase("box", 0, 2, false)]
    [TestCase("stone", 0, 2, false)]
    [TestCase("jelly", 0, 2, true)]
    public void OnlyFreePiecesMove(string type, int r, int c, bool move) =>
        Assert.Equal(move, Matcher.FindMove(With(TestBoards.Parse("RRGR"), TestBoards.Types[type], r, c)) != null);

    [Test]
    public void AMoveMustHitSomething()
    {
        var board = TestBoards.Parse("RRGR");
        var hard = TestBoards.Gem with { HitByMatch = false };
        foreach (int c in new[] { 0, 1, 3 }) board[0, c] = new Piece(hard, PieceColor.Red);
        Assert.Null(Matcher.FindMove(board));
        Assert.NotNull(Matcher.FindMove(With(board, TestBoards.Ice, 0, 0)));
    }

    [Test]
    public void AMoveIsOneOnlyWhileItMatches()
    {
        var b = TestBoards.Full("RRG", "BBR");
        Assert.True(Matcher.IsMove(b, new(0, 2), new(1, 2)));
        b[1, 2]!.Color = PieceColor.Purple;
        Assert.False(Matcher.IsMove(b, new(0, 2), new(1, 2)));
        Assert.False(Matcher.IsMove(b, new(0, 7), new(0, 8)));
    }

    [TestCase("bomb", true), TestCase("line_h", true), TestCase("line_v", true), TestCase("butterfly", true), TestCase("color_ball", true), TestCase("paint", false)]
    public void AFreeBonusIsAMove(string id, bool move)
    {
        Cell at = new(3, 3), beside = new(3, 4);
        var b = TestBoards.Dead();
        Assert.Null(Matcher.FindMove(b));
        b[at] = new Piece(TestBoards.Types[id], id == "paint" ? b[at]!.Color : null);
        Assert.Equal(move ? (at, at) : null, Matcher.FindMove(b));
        Assert.Equal((move, move), (Matcher.IsMove(b, at, at), Matcher.IsMove(b, beside, at)));
        With(b, TestBoards.Ice, 3, 3);
        Assert.Null(Matcher.FindMove(b));
    }

    [Test]
    public void AMatchIsFoundBeforeABonus()
    {
        var b = With(TestBoards.Parse("", "RRGR"), TestBoards.Bomb, 0, 0);
        Assert.Equal((new Cell(1, 2), new Cell(1, 3)), Matcher.FindMove(b));
    }
}
