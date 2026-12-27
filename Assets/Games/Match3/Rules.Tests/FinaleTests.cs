namespace Gamebox.Match3.Rules.Tests;

// What is left when the goals are reached turns into bonuses.
public class FinaleTests
{
    static readonly GameConfig Cfg = new();
    static readonly float Dt = 1f / Cfg.Game.StepsPerSecond;

    // The hammer hits the one stone that is wanted, so the goal is reached with everything left.
    static GameSession Won(Limit limit, int moves = 30, float time = 60, Board? board = null)
    {
        var b = board ?? TestBoards.Full();
        b[7, 7] = new Piece(TestBoards.Stone);
        var s = new GameSession(Cfg, TestBoards.Sim(b), TestBoards.Plain with { Goals = [(TestBoards.Stone, 1)] }, time, moves) { Limit = limit };
        Assert.False(s.IsWon);
        Assert.True(s.TrySmash(new(7, 7)));
        s.Tick(Dt);
        Assert.Equal((true, Result.None, false, false), (s.IsWon, s.Result, s.InFinale, s.CanExtend));
        return s;
    }

    static List<SimEvent> Finish(GameSession s)
    {
        var events = new List<SimEvent>();
        for (int i = 0; i < 240 * 30 && !s.IsOver; i++) { s.Tick(Dt); events.AddRange(s.Sim.Events); }
        Assert.Equal((Result.Won, true), (s.Result, s.IsWon));
        return events;
    }

    [Test]
    public void EachMoveLeftIsABonus()
    {
        var s = Won(Limit.Moves, 4);
        int before = s.Score;
        var events = Finish(s);
        Assert.Equal(4, Assert.Single(events.OfType<FinaleStarted>()).Count);
        var given = events.OfType<FinaleBonus>().ToList();
        Assert.Equal([(0, 4), (1, 4), (2, 4), (3, 4)], given.Select(f => (f.Index, f.Count)));
        Assert.All(given, f => Assert.Contains(f.Type.Id, Cfg.Finale.Gives.Select(g => g.Piece)));
        Assert.Contains(events, e => e is Fired { By: FiredBy.Finale });
        Assert.IsType<FinaleEnded>(events.Last());
        Assert.Equal(0, s.MovesLeft);
        Assert.True(s.Score > before);
        Assert.True(s.Sim.AllIdle());
        Assert.True(events.FindIndex(e => e is FinaleStarted) < events.FindIndex(e => e is FinaleBonus));
    }

    [TestCase(23f, 4), TestCase(60f, 10)]
    public void EachSecondsPerBonusLeftIsOne(float time, int count)
    {
        var s = Won(Limit.Time, time: time);
        var events = Finish(s);
        Assert.Equal(count, events.OfType<FinaleBonus>().Count());
        Assert.Equal(time - Dt - count * Cfg.Finale.SecondsPerBonus, s.TimeLeft, 0.001f);
    }

    [Test]
    public void NeverMoreThanTheHighestNumberAndInAboutFourSeconds()
    {
        var s = Won(Limit.Moves);
        for (int i = 0; i < 2000 && !s.InFinale; i++) s.Tick(Dt);
        int fired = 0, last = 0;
        for (int i = 0; i < 240 * 30 && !s.IsOver; i++)
        {
            s.Tick(Dt);
            if (s.Sim.Events.Exists(e => e is Fired { By: FiredBy.Finale })) (fired, last) = (fired + 1, i);
        }
        Assert.Equal(Cfg.Game.Moves - Cfg.Finale.MaxBonuses, s.MovesLeft);
        Assert.InRange(last * Dt, 0, 4);
        Assert.InRange(fired, 1, Cfg.Finale.MaxBonuses); // some are set off by others
    }

    [TestCase(Limit.Moves), TestCase(Limit.Time)]
    public void NothingLeftIsNoFinale(Limit limit)
    {
        var b = TestBoards.Full();
        b[7, 7] = new Piece(TestBoards.Stone);
        b[0, 0] = new Piece(TestBoards.LineV);
        b[7, 0] = new Piece(TestBoards.LineH);
        var s = new GameSession(Cfg, TestBoards.Sim(b), TestBoards.Plain with { Goals = [(TestBoards.Stone, 1)] }, 4, 1) { Limit = limit }; // less than one bonus is worth
        Assert.True(s.TryFire(new(7, 0)));
        var events = Finish(s);
        Assert.DoesNotContain(events, e => e is FinaleStarted or FinaleBonus or FinaleEnded);
    }

    [Test]
    public void WithoutAPlainCandyItEndsAtOnce()
    {
        var b = new Board(TestBoards.Size);
        foreach (var c in b.Cells) b[c] = new Piece(TestBoards.Box);
        b[7, 6] = new Piece(TestBoards.Bomb);
        var s = Won(Limit.Moves, board: b);
        b[7, 7] = new Piece(TestBoards.Box);
        Assert.DoesNotContain(Finish(s), e => e is FinaleStarted);
    }

    [TestCase(0), TestCase(100), TestCase(400), TestCase(600)]
    public void SkippingGivesTheSameScore(int ticks)
    {
        var watched = Won(Limit.Moves);
        Finish(watched);
        var skipped = Won(Limit.Moves);
        for (int i = 0; i < ticks; i++) skipped.Tick(Dt);
        skipped.SkipFinale();
        Assert.Equal((Result.Won, watched.Score, watched.MovesLeft), (skipped.Result, skipped.Score, skipped.MovesLeft));
    }

    [Test]
    public void NothingIsSkippedWhileTheGoalsAreOpen()
    {
        var s = new GameSession(Cfg, TestBoards.Sim(TestBoards.Full()), TestBoards.Plain with { Goals = [(TestBoards.Stone, 1)] });
        s.SkipFinale();
        Assert.Equal((Result.None, 0f), (s.Result, s.Elapsed));
    }

    [Test]
    public void ThePlayerCannotMoveMeanwhile()
    {
        var s = Won(Limit.Moves);
        while (!s.InFinale) s.Tick(Dt);
        Assert.False(s.TakesInput);
        Assert.False(s.TrySwap(new(3, 3), new(3, 4)));
        s.End();
        Assert.Equal(Result.Won, s.Result);
    }

    // A game saved before bonuses lost their colour.
    [Test]
    public void AnOldSaveWithColouredBonusesLoads()
    {
        var b = TestBoards.Full();
        b[3, 3] = new Piece(TestBoards.Bomb);
        var save = new GameSession(Cfg, TestBoards.Sim(b), TestBoards.Plain).Save(1);
        foreach (var e in save.Pieces) if (e.Piece == "bomb") e.Color = 2;
        var loaded = GameSession.Load(save, Cfg, TestBoards.Types, TestBoards.Plain).Sim.Board;
        Assert.Equal((TestBoards.Bomb, (PieceColor?)null), (loaded[3, 3]!.Type, loaded[3, 3]!.Color));
    }
}
