using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

// 2x2 squares and the Butterfly they make.
public class SquareTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;

    static Board Full(params string[] rows) => TestBoards.Full(rows);

    static List<SimEvent> Run(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt) { s.Tick(Dt); events.AddRange(s.Events); }
        return events;
    }

    [Test]
    public void ASquareIsFound()
    {
        var run = Assert.Single(Matcher.FindRuns(TestBoards.Parse("GRRG", "BRRB")));
        Assert.True(run.IsSquare);
        Assert.Equal([new(0, 1), new(0, 2), new(1, 1), new(1, 2)], run.Cells);
    }

    [Test]
    public void OnlyIdleMatchableCandiesOfOneColourMakeASquare()
    {
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RR", "Rr")));
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RR", "RG")));
        Assert.Empty(Matcher.FindRuns(TestBoards.Parse("RR", "R."))); // the edges too
        var b = TestBoards.Parse("RR", "RR");
        b[0, 0] = new Piece(TestBoards.Paint, PieceColor.Red);
        Assert.Single(Matcher.FindRuns(b));
        b[0, 0] = new Piece(TestBoards.ColorBall);
        Assert.Empty(Matcher.FindRuns(b));
        foreach (var c in b.Cells) b[c] = c.Row < 2 && c.Col < 2 ? new Piece(TestBoards.Stone with { CanMatch = true }) : null;
        Assert.Empty(Matcher.FindRuns(b)); // no colour
    }

    [Test]
    public void ASwapThatMakesOnlyASquareStaysAndLeavesAButterflyWhereItWasMoved()
    {
        var b = Full("RRG", "RGR");
        var s = TestBoards.Sim(b);
        Assert.True(s.TrySwap(new(1, 1), new(1, 2)));
        var events = Run(s, 2 * Cfg.Movement.SwapTime + 2 * Dt);
        Assert.Contains(new Swapped(new(1, 1), new(1, 2)), events);
        var created = Assert.Single(events.OfType<Created>());
        Assert.Equal((new Cell(1, 1), TestBoards.Butterfly), (created.Cell, created.Type));
        Assert.Equal([new(0, 0), new(0, 1), new(1, 0), new(1, 1)], created.From.OrderBy(c => c.Row).ThenBy(c => c.Col));
        Assert.Equal(4, events.Count(e => e is Killed));
        Assert.Equal((TestBoards.Butterfly, (PieceColor?)null), (b[1, 1]!.Type, b[1, 1]!.Color));
    }

    [Test]
    public void ASquareCountsAsAPossibleMove()
    {
        var b = TestBoards.Parse("RRG", "RGR");
        b[new Cell(0, 1), Layer.Cover] = new Piece(TestBoards.Ice); // or there would be runs to make
        b[0, 2] = new Piece(TestBoards.Box);
        Assert.Equal((new Cell(1, 1), new Cell(1, 2)), Matcher.FindMove(b));
    }

    // Without a swap the bonus goes to the crossing, else to the lowest-then-leftmost destroyed candy.
    [TestCase(new[] { "RR", "RR" }, 1, 0, "butterfly")]
    [TestCase(new[] { "RRR", "RRG" }, 1, 0, "butterfly")]         // a run of 3 alone makes nothing
    [TestCase(new[] { "RRR", "RRR" }, 1, 0, "butterfly")]         // two squares and two runs: one bonus
    [TestCase(new[] { "RRRR", "RRG" }, 1, 0, "line_v")]           // Rocket over Butterfly
    [TestCase(new[] { "RR", "RR", "RG", "RG" }, 3, 0, "line_h")]
    [TestCase(new[] { "RRRRR", "RRG" }, 1, 0, "color_ball")]      // Ball over both
    [TestCase(new[] { "RRRRR", "R", "R" }, 0, 0, "color_ball")]   // and over a crossing
    [TestCase(new[] { "RRRR", "R", "R" }, 0, 0, "bomb")]          // Bomb over Rocket
    [TestCase(new[] { "RRRR" }, 0, 0, "line_v")]
    [TestCase(new[] { "RRRRRR" }, 0, 0, "color_ball")]
    [TestCase(new[] { "RRR", "RRG", "RGG" }, 0, 0, "bomb")]       // a crossing
    public void TheStrongestBonusWins(string[] rows, int r, int c, string type)
    {
        var s = TestBoards.Sim(Full(rows));
        s.Tick(Dt);
        var m = Assert.Single(s.Events.OfType<Matched>());
        int cells = rows.Sum(row => row.Count(x => x == 'R'));
        var (color, matched, kills) = Assert.Single(m.Groups);
        Assert.Equal((PieceColor.Red, cells, cells), (color!.Value, matched.Count, kills));
        Assert.Equal([(new Cell(r, c), TestBoards.Types[type])], s.Events.OfType<Created>().Select(e => (e.Cell, e.Type)));
    }

    [Test]
    public void TheButterflyGoesToADestroyedCandy()
    {
        var b = Full("RR", "RR");
        b[new Cell(1, 0), Layer.Cover] = new Piece(TestBoards.Ice);
        var s = TestBoards.Sim(b);
        s.Tick(Dt);
        Assert.Equal([(new Cell(1, 1), TestBoards.Butterfly)], s.Events.OfType<Created>().Select(e => (e.Cell, e.Type)));
        Assert.Equal(3, s.Events.Count(e => e is Killed));
    }

    [Test]
    public void ASquareHitsItsNeighbours()
    {
        var b = Full("RR", "RR");
        b[0, 2] = new Piece(TestBoards.Box);
        b[2, 0] = new Piece(TestBoards.Box);
        var s = TestBoards.Sim(b);
        s.Tick(Dt);
        Assert.Equal([new(0, 2), new(2, 0)], s.Events.OfType<Damaged>().Select(d => d.Cell));
    }
}
