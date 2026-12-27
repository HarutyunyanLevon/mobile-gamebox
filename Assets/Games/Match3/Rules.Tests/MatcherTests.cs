using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

public class MatcherTests
{
    [Test]
    public void RowRun()
    {
        var runs = Matcher.FindRuns(TestBoards.Parse("GRRRB"));
        var run = Assert.Single(runs);
        Assert.True(run.IsHorizontal);
        Assert.Equal([new(0, 1), new(0, 2), new(0, 3)], run.Cells);
    }

    [Test]
    public void OnlyPaintOfTheBonusesMatches()
    {
        var board = TestBoards.Parse("GRRRB");
        board[0, 2] = new Piece(TestBoards.Paint, PieceColor.Red);
        Assert.Equal([new(0, 1), new(0, 2), new(0, 3)], Assert.Single(Matcher.FindRuns(board)).Cells);
        foreach (var bonus in TestBoards.Types.Values.Where(t => t.IsBonus))
        {
            for (int c = 0; c < 5; c++) board[0, c] = new Piece(bonus);
            Assert.Empty(Matcher.FindRuns(board));
        }
    }

    [Test]
    public void ColumnRun()
    {
        var runs = Matcher.FindRuns(TestBoards.Parse("B", "B", "B", "G"));
        var run = Assert.Single(runs);
        Assert.False(run.IsHorizontal);
        Assert.Equal([new(0, 0), new(1, 0), new(2, 0)], run.Cells);
    }

    [Test]
    public void CrossSharesCell()
    {
        var runs = Matcher.FindRuns(TestBoards.Parse(".Y.", "YYY", ".Y."));
        Assert.Equal(2, runs.Count);
        Assert.Equal(5, runs.SelectMany(r => r.Cells).Distinct().Count());
    }

    [Test]
    public void RunOfFiveIsOneRun()
    {
        var run = Assert.Single(Matcher.FindRuns(TestBoards.Parse("PPPPP")));
        Assert.Equal(5, run.Cells.Count);
    }

    [Test]
    public void MovingPiecesAndGapsBreakRuns()
    {
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RRrRR", "GG.GG")));
    }

    [Test]
    public void NoMatches()
    {
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RRGGB", "GBRYP")));
    }
}
