using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

public class GameSessionTests
{
    [Test]
    public void StartsAt60WithFullMatchlessBoard()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        Assert.Equal(60f, s.TimeLeft);
        Assert.False(s.IsOver);
        for (int r = 0; r < TestBoards.Size; r++)
            for (int c = 0; c < TestBoards.Size; c++)
                Assert.NotNull(s.Sim.Board[r, c]);
        Assert.Empty(Matcher.FindRuns(s.Sim.Board));
    }

    [Test]
    public void StartsWithTheChosenLimitsElseTheBaseOnes()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        Assert.Equal((60f, 30, 60f, 30), (s.Time, s.Moves, s.TimeLeft, s.MovesLeft));
        s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain, 90, 15);
        Assert.Equal((90f, 15, 90f, 15), (s.Time, s.Moves, s.TimeLeft, s.MovesLeft));
    }

    [Test]
    public void Ticking60sEndsTheGameAndFreezesIt()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        for (int i = 0; i < 120; i++) s.Tick(0.5f);
        Assert.True(s.IsOver);
        Assert.Equal(0f, s.TimeLeft);

        var (a, b) = Matcher.FindMove(s.Sim.Board)!.Value;
        Assert.False(s.TryMove(a, b));
        var before = s.Sim.Board[a];
        int score = s.Score;
        s.Tick(1f);
        Assert.Same(before, s.Sim.Board[a]);
        Assert.Equal(score, s.Score);
        Assert.Equal(0f, s.TimeLeft);
    }

    // What was set off in the last moment is played to its end and counts, as with the last move.
    [TestCase(Limit.Time, true), TestCase(Limit.Time, false), TestCase(Limit.Moves, true), TestCase(Limit.Moves, false)]
    public void ALastComboStillCounts(Limit limit, bool goals)
    {
        var b = TestBoards.Full();
        b[7, 7] = new Piece(TestBoards.Stone);
        (b[0, 0], b[0, 1]) = (new Piece(TestBoards.ColorBall), new Piece(TestBoards.ColorBall));
        var level = goals ? TestBoards.Plain with { Goals = [(TestBoards.Stone, 1)] } : TestBoards.Plain;
        var s = new GameSession(new GameConfig(), TestBoards.Sim(b), level, 0.2f, 1) { Limit = limit };
        Assert.True(s.TrySwap(new(0, 0), new(0, 1)));
        while (s.TakesInput) s.Tick(1 / 240f);
        Assert.Equal((0f, false), (limit == Limit.Time ? s.TimeLeft : s.MovesLeft, s.IsOver));
        Assert.False(s.TrySmash(new(3, 3)));
        for (int i = 0; i < 240 * 30 && !s.IsOver; i++) s.Tick(1 / 240f);
        Assert.Equal((goals ? Result.Won : Result.Finished, true), (s.Result, s.Sim.AllIdle()));
        Assert.True(s.Score >= 640);
    }

    // A board without moves is not reshuffled any more, unless the game goes on.
    [Test]
    public void AtZeroNoReshuffleStarts()
    {
        var s = new GameSession(new GameConfig(), TestBoards.Sim(TestBoards.Dead()), TestBoards.Plain with { Goals = [(TestBoards.Stone, 1)] }, 1 / 240f);
        s.Tick(1 / 240f);
        Assert.Equal((Result.Lost, false, true), (s.Result, s.Sim.Reshuffling, s.CanExtend));
        s.Extend(10, 5);
        s.Tick(1 / 240f);
        Assert.True(s.Sim.Reshuffling);
    }

    [Test]
    public void DestroyAllScoresEveryPiece()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.DestroyAll();
        Assert.Equal(0, s.Score);
        s.Tick(0.01f);
        Assert.Equal(640, s.Score);
    }

    [Test]
    public void EndStopsTheGameAtOnceAndKeepsTheTimePlayed()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.Tick(0.25f);
        var (a, b) = Matcher.FindMove(s.Sim.Board)!.Value;
        s.DestroyAll(); // still pending when the game ends
        s.End();
        Assert.True(s.IsOver);
        Assert.False(s.TryMove(a, b));
        s.DestroyAll();
        s.Tick(1f);
        Assert.Equal(0, s.Score);
        Assert.Equal(PieceState.Idle, s.Sim.Board[a]!.State);
        Assert.Equal(0.25f, s.Elapsed);
    }

    [Test]
    public void ReshuffleStopsTheTimer()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.Tick(0.25f);
        s.TryReshuffle();
        s.Tick(0.25f); // starts it
        Assert.True(s.Sim.Reshuffling);
        while (s.Sim.Reshuffling)
        {
            s.Tick(0.01f);
            Assert.Equal(0.5f, s.Elapsed);
        }
        s.Tick(0.25f);
        Assert.Equal(0.75f, s.Elapsed);
        Assert.Equal(59.25f, s.TimeLeft);
    }

    [Test]
    public void EndWorksDuringAReshuffleAndNoneStartsWhenOver()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.TryReshuffle();
        s.Tick(0.01f);
        Assert.True(s.Sim.Reshuffling);
        s.End();
        Assert.True(s.IsOver);

        s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        s.End();
        s.TryReshuffle();
        s.Tick(0.01f);
        s.Sim.Tick(0.01f); // not even a pending request
        Assert.False(s.Sim.Reshuffling);
    }

    // A whole game at a debug speed, 60 frames/s, with a swap on every 60th step.
    static (int Steps, int Score, string Board) Play(float speed)
    {
        var cfg = new GameConfig();
        var s = new GameSession(cfg, new Random(1), TestBoards.Types, TestBoards.Plain);
        int step = 0;
        while (!s.IsOver)
            for (int n = s.Steps(1 / 60f * speed); n > 0 && !s.IsOver; n--)
            {
                if (step++ % 60 == 0 && Matcher.FindMove(s.Sim.Board) is var (a, b)) s.TryMove(a, b);
                s.Tick(1f / cfg.Game.StepsPerSecond);
            }
        var log = new GameLog();
        log.Board(s.Sim.Board);
        return (step, s.Score, log.Visible.Single().Text);
    }

    [Test]
    public void SameSeedAndSwapsGiveTheSameGameAtAnySpeed()
    {
        var normal = Play(1);
        Assert.True(normal.Score > 0);
        Assert.Equal(normal, Play(1 / 3f));
        Assert.Equal(normal, Play(8 / 4f));
    }

    [Test]
    public void ClassicPlaysAsRecorded()
    {
        string board = string.Join('\n',
            [
                "Y  B  G  R  Y  R  G  P ",
                "P  R  Y  G  G  P  Y  R ",
                "Y  R  Y  R  B  Y  R  Y ",
                "Y  P  B  B  Y  Y  B  Y ",
                "R  G  P  B  G  R  G  G ",
                "B  Y  P  R  P  #F R  R ",
                "G  B  Y  P  Y  #F P  G ",
                "G  Y  R  G  G  R  R  B ",
            ]);
        Assert.Equal((14788, 101360, board), Play(1));
    }

    [Test]
    public void StepsLoseNoTime()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain);
        var rng = new Random(1);
        double time = 0;
        int steps = 0;
        for (int i = 0; i < 10_000; i++)
        {
            float frame = rng.NextSingle() * 0.03f; // many are shorter than one step
            time += frame;
            steps += s.Steps(frame);
            Assert.InRange(time * 240 - steps, -0.001, 1.001);
        }
    }

    [Test]
    public void AStoppedClockGoesOnLater()
    {
        var s = new GameSession(new GameConfig(), new Random(1), TestBoards.Types, TestBoards.Plain) { ClockStopped = true };
        s.Tick(0.25f);
        Assert.Equal(60f, s.TimeLeft);
        s.ClockStopped = false;
        s.Tick(0.25f);
        Assert.Equal(59.75f, s.TimeLeft);
    }
}
