namespace Gamebox.Match3.Rules.Tests;

public class BoosterTests
{
    const float Dt = 0.01f;
    static readonly GameConfig Cfg = new();

    static GameSession Session(Board b, Limit limit = Limit.Moves, int moves = 1, float time = 60, params (PieceType, int)[] goals) =>
        new(Cfg, new Simulation(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn), TestBoards.Plain with { Goals = goals }, time, moves) { Limit = limit };

    [Test]
    public void AHammerHitsTheTopPieceOnceAndCostsNoMove()
    {
        var b = TestBoards.Full();
        var ice = b[new Cell(7, 0), Layer.Cover] = new Piece(TestBoards.Ice);
        var under = b[7, 0];
        var s = Session(b);
        Assert.True(s.TrySmash(new(7, 0)));
        s.Tick(Dt);
        Assert.Equal((1, 1), (ice!.Hp, s.MovesLeft));
        Assert.Same(under, b[7, 0]);
        Assert.True(s.TrySmash(new(3, 3)));
        s.Tick(Dt);
        Assert.Equal(PieceState.Dying, b[3, 3]!.State);
        Assert.Equal(Cfg.Score.PointsPerPiece, s.Score);
    }

    [Test]
    public void AHammerIsNotWastedOnWhatItCannotHit()
    {
        var b = TestBoards.Full();
        b[0, 0] = new Piece(TestBoards.Cherry);
        var s = Session(b);
        Assert.False(s.TrySmash(new(0, 0)));
        s.TrySmash(new(3, 3));
        s.Tick(Dt);
        Assert.False(s.TrySmash(new(3, 3))); // dying
        s.End();
        Assert.False(s.TrySmash(new(5, 5)));
    }

    [TestCase(Limit.Moves)]
    [TestCase(Limit.Time)]
    public void ALostGameGoesOnWithMore(Limit limit)
    {
        var s = Session(TestBoards.Full("RRG", "BBR"), limit, moves: 1, time: 1, goals: (TestBoards.Gem, 5000));
        s.TrySwap(new(0, 2), new(1, 2));
        for (int i = 0; i < 6000 && !s.IsOver; i++) s.Tick(Dt);
        Assert.Equal((Result.Lost, true), (s.Result, s.Sim.AllIdle())); // nothing is half gone when it goes on
        Assert.True(s.CanExtend);
        s.Extend(10, 5);
        Assert.Equal((Result.None, true), (s.Result, s.TakesInput));
        s.Tick(Dt);
        Assert.False(s.IsOver);
        Assert.True(limit == Limit.Moves ? s.MovesLeft == 5 : s.TimeLeft > 9);
    }

    [Test]
    public void AWonGameCannotGoOn()
    {
        var s = Session(TestBoards.Full(), goals: (TestBoards.Gem, 1));
        s.TrySmash(new(3, 3));
        for (int i = 0; i < 6000 && !s.IsOver; i++) s.Tick(Dt);
        Assert.Equal((Result.Won, false), (s.Result, s.CanExtend));
        s.Extend(10, 5);
        Assert.Equal(Result.Won, s.Result);
    }

    [Test]
    public void AHammerHitsACandyWhereItIsDrawnAndNotWhereItFallsTo()
    {
        var b = TestBoards.Full();
        for (int r = 0; r < 7; r++) b[r, 0] = null;
        var falling = b[7, 0]!;
        (falling.State, falling.Offset) = (PieceState.Falling, new(0, -3));
        var s = Session(b);
        Assert.False(s.TrySmash(new(7, 0)));
        Assert.True(s.TrySmash(new(4, 0)));
        s.Tick(Dt);
        Assert.Equal(PieceState.Dying, falling.State);
    }

    [Test]
    public void AShuffleIsRefusedWhileOneWaitsOrRuns()
    {
        var s = Session(TestBoards.Full("RRG", "BBR"), moves: 5);
        s.TrySwap(new(0, 2), new(1, 2));
        Assert.True(s.TryReshuffle());
        Assert.False(s.TryReshuffle());
        int started = 0;
        for (int i = 0; i < 6000 && started == 0; i++)
        {
            s.Tick(Dt);
            started += s.Sim.Events.Count(e => e is ReshuffleStarted { Requested: true });
        }
        Assert.Equal((1, true), (started, s.Sim.Reshuffling));
        Assert.False(s.TryReshuffle());
        while (s.Sim.Reshuffling) s.Tick(Dt);
        Assert.True(s.TryReshuffle());
    }

    // So that a shuffle charged for at its start costs nothing then.
    [Test]
    public void AShuffleThatWaitsAtTheEndStartsOnlyIfTheGameGoesOn()
    {
        var s = Session(TestBoards.Full("RRG", "BBR"), goals: (TestBoards.Gem, 5000));
        s.TrySwap(new(0, 2), new(1, 2));
        Assert.True(s.TryReshuffle());
        while (!s.IsOver)
        {
            s.Tick(Dt);
            Assert.DoesNotContain(s.Sim.Events, e => e is ReshuffleStarted);
        }
        s.Extend(10, 5);
        s.Tick(Dt);
        Assert.True(s.Sim.Reshuffling);
    }
}
