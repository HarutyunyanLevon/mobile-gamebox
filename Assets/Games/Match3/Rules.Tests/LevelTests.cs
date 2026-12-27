namespace Gamebox.Match3.Rules.Tests;

public class LevelTests
{
    static readonly GameConfig Cfg = new();
    static readonly Dictionary<string, PieceType> Types = TestBoards.Types;
    static readonly string Empty = Grid();

    // The rows given, then empty ones.
    static string Grid(params string[] rows) => string.Join("\n", rows.Concat(Enumerable.Repeat("........", 8 - rows.Length)));
    static Amount[] Amounts(params (string Piece, int Count)[] all) => [.. all.Select(a => new Amount { Piece = a.Piece, Count = a.Count })];
    static Level Create(LevelData data) => Level.Create(data, Cfg, Types);
    static string Error(LevelData data) => Assert.Throws<InvalidDataException>(() => Create(data)).Message;

    static readonly LevelData Good = new()
    {
        Name = "Test level", Shows = ["ice", "box"], Goals = Amounts(("ice", 2), ("box", 1)), Spawn = Amounts(("gem", 3), ("stone", 1)),
        Bottom = "........\n........\n........\n........\n........\n........\n........\nJ......J",
        Main = "B......G\n........\n........\n...*....\n........\n........\n........\n.......T",
        Cover = Grid("II......"),
    };

    [Test]
    public void EverythingIsRead()
    {
        var level = Create(Good);
        Assert.Equal("Test level", level.Name);
        Assert.Equal([TestBoards.Ice, TestBoards.Box], level.Shows);
        Assert.Equal([(TestBoards.Ice, 2), (TestBoards.Box, 1)], level.Goals);
        Assert.Equal([(TestBoards.Gem, 3), (TestBoards.Stone, 1)], level.Spawn);

        var b = new GameSession(Cfg, new Random(1), TestBoards.Types, level).Sim.Board;
        Assert.Equal((TestBoards.Box, TestBoards.Gem, TestBoards.Bomb, TestBoards.Stone), (b[0, 0]!.Type, b[0, 7]!.Type, b[3, 3]!.Type, b[7, 7]!.Type));
        Assert.Equal([new(0, 0), new(0, 1)], b.Cells.Where(c => b[c, Layer.Cover]?.Type == TestBoards.Ice));
        Assert.Equal([new(7, 0), new(7, 7)], b.Cells.Where(c => b[c, Layer.Bottom]?.Type == TestBoards.Jelly));
        Assert.All(b.Cells, c => Assert.Equal(b[c]!.Type.HasColor, b[c]!.Color != null));
        Assert.Equal(61, b.Cells.Count(c => b[c]!.Type == TestBoards.Gem));
    }

    [Test]
    public void OnlyTheNameIsNeeded()
    {
        var level = Create(new() { Name = "Plain" });
        Assert.Equal([(TestBoards.Gem, 1)], level.Spawn);
        Assert.Empty(level.Shows);
        Assert.Empty(level.Goals);
        Assert.Empty(level.Layout);
        Assert.Contains("Name: is missing", Error(new()));
    }

    [TestCase("snow", 2, "Goals: unknown piece 'snow'")]
    [TestCase("ice", -1, "Goals: -1 ice is too few")]
    [TestCase("ice", 3, "Goals: 3 ice wanted, but the level has 2")]
    [TestCase("slime", 1, "Goals: 1 slime wanted, but the level has 0")]
    [TestCase("slime", Level.All, "Goals: all needs slime in the level and none falling in")]
    [TestCase("stone", Level.All, "Goals: all needs stone in the level and none falling in")]
    [TestCase("cake", 1, "Goals: 1 cake wanted, but the level has 0")]
    [TestCase("box", 1, "Goals: box is there twice")]
    public void BadGoalIsRejected(string piece, int count, string error) =>
        Assert.Equal($"Level 'Test level', {error}", Error(Good with { Goals = Amounts(("box", 1), (piece, count)) }));

    [TestCase("snow", 1, "Spawn: unknown piece 'snow'")]
    [TestCase("stone", 0, "Spawn: 0 stone is too few")]
    [TestCase("box", 1, "Spawn: box cannot fall in")]
    [TestCase("ice", 1, "Spawn: ice cannot fall in")]
    [TestCase("gem", 1, "Spawn: gem is there twice")]
    public void BadSpawnIsRejected(string piece, int count, string error) =>
        Assert.Equal($"Level 'Test level', {error}", Error(Good with { Spawn = Amounts(("gem", 1), (piece, count)) }));

    [Test]
    public void BadShowsIsRejected() => Assert.Contains("Shows: unknown piece 'snow'", Error(Good with { Shows = ["snow"] }));

    [TestCase("..?.....", "Main row 1: unknown symbol '?'")]
    [TestCase("..I.....", "Main row 1: ice belongs to Cover")]
    [TestCase("..CC....", "Main row 1: cake at column 3 needs 'C' in 2x2 cells")]
    [TestCase(".......C/.......C", "Main row 1: cake at column 8 needs 'C' in 2x2 cells")]
    [TestCase("......../......../......../......../......../......../......../CC......", "Main row 8: cake at column 1 needs 'C' in 2x2 cells")]
    [TestCase("CCC...../CC......", "Main row 1: cake at column 3 needs 'C' in 2x2 cells")]
    [TestCase(".CC...../CCC...../CC......", "Main row 2: cake at column 1 needs 'C' in 2x2 cells")] // one cell belongs to the first
    [TestCase(".......", "Main row 1: needs 8 cells, not 7")]
    [TestCase(".........", "Main row 1: needs 8 cells, not 9")]
    public void BadGridIsRejected(string rows, string error) =>
        Assert.Equal($"Level 'x', {error}", Error(new() { Name = "x", Main = Grid(rows.Split('/')) }));

    [Test]
    public void AGridHasAllRowsAndTheRightLayer()
    {
        Assert.Contains("Main: needs 8 rows, not 9", Error(new() { Name = "x", Main = Empty + "\n........" }));
        Assert.Contains("Main: needs 8 rows, not 1", Error(new() { Name = "x", Main = "........" }));
        Assert.Contains("Cover row 1: gem belongs to Main", Error(new() { Name = "x", Cover = Grid("..G.....") }));
        Assert.Empty(Create(new() { Name = "x", Main = "\r\n" + Empty.Replace("\n", "\r\n") + "\r\n" }).Layout); // as a Windows editor saves it
    }

    [Test]
    public void LargePiecesFillTheirCellsAndCountOnce()
    {
        var wide = new PieceType { Id = "wide", Symbol = 'X', Width = 3, Height = 2 };
        var data = new LevelData
        {
            Name = "x", Goals = Amounts(("cake", 3), ("gem", 46)), Spawn = Amounts(("stone", 1)),
            Main = "CCCC....\nCCCC....\nCC......\nCC......\n........\n........\n.....XXX\n.....XXX",
        };
        var level = Level.Create(data, Cfg, new Dictionary<string, PieceType>(Types) { ["wide"] = wide });
        Assert.Equal([(new(0, 0), TestBoards.Cake), (new(0, 2), TestBoards.Cake), (new(2, 0), TestBoards.Cake), (new(6, 5), wide)], level.Layout);
        var session = new GameSession(Cfg, new Random(1), TestBoards.Types, level);
        TestBoards.AssertWhole(session.Sim.Board);
        Assert.Equal(46, TestBoards.Pieces(session.Sim.Board).Count(p => p!.Type == TestBoards.Gem));
        Error(new() { Name = "x", Goals = Amounts(("gem", 61)), Spawn = Amounts(("stone", 1)), Main = Grid("CC......", "CC......") });
        session = new GameSession(Cfg, new Random(1), TestBoards.Types, level with { Goals = [(TestBoards.Cake, Level.All)] });
        Assert.Equal(3, session.GoalsLeft.Single().Left);
    }

    // What falls in, is made by matches or drops, or spreads can come again.
    [TestCase("gem")]
    [TestCase("stone")]
    [TestCase("line_h")]
    [TestCase("butterfly")]
    [TestCase("slime")]
    public void AGoalCanWantMoreThanTheLayoutHas(string piece) =>
        Assert.Equal(500, Create(Good with { Goals = Amounts((piece, 500)), Main = Grid("......S.") }).Goals.Single().Wanted);

    [Test]
    public void PaintCanOnlyBeAGoalWhereItFallsIn()
    {
        var data = new LevelData { Name = "x", Goals = Amounts(("paint", 6)) };
        Assert.Contains("6 paint wanted", Error(data));
        Assert.Equal(6, Create(data with { Spawn = Amounts(("gem", 9), ("paint", 1)) }).Goals.Single().Wanted);
    }

    [TestCase("snow")]
    [TestCase("ice")]
    public void BadDropsStopTheGame(string id)
    {
        Amount[] bad = [new() { Piece = id }];
        foreach (var cfg in new[] { Cfg with { Bonuses = new() { Drops = bad } }, Cfg with { Finale = new() { Gives = bad } } })
            Assert.Contains($"'{id}'", Assert.Throws<InvalidDataException>(() => new GameSession(cfg, new Random(1), TestBoards.Types, TestBoards.Plain)).Message);
    }

    [Test]
    public void AGoalCanBeAllOfAPiece() =>
        Assert.Equal([(TestBoards.Ice, Level.All)], Create(Good with { Goals = Amounts(("ice", Level.All)) }).Goals);

    [Test]
    public void RandomCandiesCountForAGoalWhenNoneFallIn()
    {
        LevelData Data(int gems) => new() { Name = "x", Goals = Amounts(("gem", gems)), Spawn = Amounts(("stone", 1)) };
        Assert.Equal(64, Create(Data(64)).Goals.Single().Wanted);
        Error(Data(65));
    }

    [Test]
    public void ColouredLayoutPiecesMakeNoReadyMatch()
    {
        var level = Create(new() { Name = "x", Main = string.Join("\n", Enumerable.Repeat("GGPG.GGG", 8)) });
        for (int seed = 0; seed < 200; seed++)
        {
            var b = new Board(Cfg.Game.BoardSize);
            foreach (var (cell, type) in level.Layout) b[cell] = new Piece(type);
            try { Generator.Fill(b, new Random(seed), Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; } // no move by chance: nothing could be planted
            Assert.All(b.Cells, c => Assert.NotNull(b[c]!.Color));
            Assert.Empty(Matcher.FindRuns(b));
        }
    }

    [Test]
    public void SpawnWeightsAreRespected()
    {
        var rng = new Random(1);
        int stones = Enumerable.Range(0, 10_000).Count(_ => Generator.Next(rng, Cfg.Game.Colors, [(TestBoards.Gem, 3), (TestBoards.Stone, 1)]).Type == TestBoards.Stone);
        Assert.InRange(stones, 2300, 2700);
    }

    [Test]
    public void TheLevelDecidesWhatFallsIn()
    {
        var s = new GameSession(Cfg, new Random(1), TestBoards.Types, TestBoards.Plain with { Spawn = [(TestBoards.Stone, 1)] });
        s.DestroyAll();
        for (int i = 0; i < 300; i++) s.Tick(0.01f);
        Assert.All(TestBoards.Pieces(s.Sim.Board), p => Assert.Equal((TestBoards.Stone, null), (p!.Type, p.Color)));
    }
}

public class LimitAndGoalTests
{
    const float Dt = 0.01f;
    static readonly GameConfig Cfg = new();
    static readonly Cell A = new(0, 2), B = new(1, 2); // swapping them lines up 3 reds on Easy
    static Board Easy() => TestBoards.Full("RRG", "BBR");

    static GameSession Session(Board b, Limit limit, int moves = 25, float time = 60, params (PieceType, int)[] goals) =>
        new(Cfg, new Simulation(b, new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn),
            TestBoards.Plain with { Goals = goals }, time, moves) { Limit = limit };

    static void Run(GameSession s, float seconds) { for (float t = 0; t < seconds; t += Dt) s.Tick(Dt); }

    static void Finish(GameSession s)
    {
        for (int i = 0; i < 6000 && !s.IsOver; i++) s.Tick(Dt);
        Assert.True(s.IsOver);
    }

    [Test]
    public void OnlyASwapThatStaysCostsAMove()
    {
        var s = Session(Easy(), Limit.Moves, 5);
        Assert.True(s.TrySwap(new(7, 0), new(7, 1)));
        Run(s, 2 * Cfg.Movement.SwapTime + 2 * Dt);
        Assert.Equal((5, 0), (s.MovesLeft, s.Score));
        Assert.True(s.TrySwap(A, B));
        Run(s, Cfg.Movement.SwapTime + 2 * Dt);
        Assert.Equal(4, s.MovesLeft);
        Assert.Equal(60, s.TimeLeft); // the clock does not run
        Assert.True(s.Elapsed > 0);
    }

    [Test]
    public void ASwapCutShortByADeathStaysAndCosts()
    {
        var s = Session(Easy(), Limit.Moves, 5);
        s.TrySwap(A, B);
        s.Tick(Dt);
        s.DestroyAll();
        s.Tick(Dt);
        Assert.Equal((4, 0), (s.MovesLeft, s.Sim.MovesInFlight));

        s = Session(Easy(), Limit.Moves, 5);
        s.TrySwap(new(7, 0), new(7, 1));
        Run(s, Cfg.Movement.SwapTime + 3 * Dt); // on the way back
        s.DestroyAll();
        s.Tick(Dt);
        Assert.Equal((5, 0), (s.MovesLeft, s.Sim.MovesInFlight));
    }

    [TestCase(Limit.Moves, 1, false)]
    [TestCase(Limit.Moves, 2, true)]
    [TestCase(Limit.Time, 1, true)]
    public void MovesInFlightNeedAMoveEach(Limit limit, int moves, bool second)
    {
        var s = Session(Easy(), limit, moves);
        Assert.True(s.TrySwap(A, B));
        Assert.Equal(second, s.TrySwap(new(7, 0), new(7, 1)));
    }

    // Column 1: three reds clear, then the green above them lands beside two more.
    static Board Cascade() => TestBoards.Full("", "", "", "", "G", "R", "R", "GRG");

    [TestCase(6, Result.Won)]
    [TestCase(5000, Result.Lost)]
    [TestCase(0, Result.Finished)]
    public void TheLastMovesCascadeCounts(int wanted, Result result)
    {
        var b = Cascade();
        var s = Session(b, Limit.Moves, 1, goals: wanted == 0 ? [] : [(TestBoards.Gem, wanted)]);
        Assert.True(s.TrySwap(new(7, 0), new(7, 1)));
        Run(s, Cfg.Movement.SwapTime + 2 * Dt);
        Assert.Equal((0, 30, false), (s.MovesLeft, s.Score, s.IsOver));
        Assert.False(s.TakesInput);
        Finish(s);
        Assert.Equal(result, s.Result);
        Assert.True(s.Score >= 90);
        Assert.True(s.Sim.AllIdle());
    }

    [Test]
    public void WinningStopsInputAndClockAndEndsAtRest()
    {
        // The goal is reached just before time runs out; the board needs longer to settle.
        var s = Session(Easy(), Limit.Time, time: Cfg.Movement.SwapTime + 5 * Dt, goals: (TestBoards.Gem, 3));
        s.TrySwap(A, B);
        while (!s.Sim.Events.Contains(new GoalReached(TestBoards.Gem))) s.Tick(Dt);
        Assert.Equal([(TestBoards.Gem, 0)], s.GoalsLeft);
        float left = s.TimeLeft;
        Assert.True(left > 0);
        Assert.Equal(Result.None, s.Result);
        Assert.False(s.TrySwap(new(7, 0), new(7, 1)));
        Finish(s);
        Assert.Equal((Result.Won, left), (s.Result, s.TimeLeft));
        Assert.True(s.Sim.AllIdle());
    }

    [Test]
    public void AllGoalsAreNeeded()
    {
        var b = Easy();
        b[new Cell(0, 0), Layer.Cover] = new Piece(TestBoards.Ice);
        var s = Session(b, Limit.Time, goals: [(TestBoards.Gem, 2), (TestBoards.Ice, 1)]);
        s.TrySwap(A, B);
        Run(s, 0.3f);
        Assert.Equal([(TestBoards.Gem, 0), (TestBoards.Ice, 1)], s.GoalsLeft);
        Assert.True(s.TakesInput);
        s.End();
        Assert.Equal(Result.Lost, s.Result);
    }

    [Test]
    public void BonusKillsCountForTheGoal()
    {
        var b = TestBoards.Full("RRR");
        b[0, 1] = new Piece(TestBoards.Bomb);
        b[1, 1] = new Piece(TestBoards.Stone);
        var s = Session(b, Limit.Time, goals: [(TestBoards.Stone, 1), (TestBoards.Bomb, 1)]);
        Assert.True(s.TryFire(new(0, 1)));
        Finish(s);
        Assert.Equal(Result.Won, s.Result);
    }

    [Test]
    public void RunningOutOfTimeLosesOnlyWithOpenGoals()
    {
        var s = Session(Easy(), Limit.Time, goals: (TestBoards.Gem, 3));
        s.Tick(60);
        Assert.Equal(Result.Lost, s.Result);
        s = Session(Easy(), Limit.Time);
        s.Tick(60);
        Assert.Equal(Result.Finished, s.Result);
    }

    [Test]
    public void AStuckBoardLosesWithOpenGoals()
    {
        var b = TestBoards.Dead();
        foreach (var c in b.Cells.Where(c => c.Row > 1 || c.Col > 1)) b[c] = new Piece(TestBoards.Box);
        var s = Session(b, Limit.Moves, goals: (TestBoards.Box, 1));
        Finish(s);
        Assert.Equal((Result.Lost, true), (s.Result, s.Sim.IsStuck));
    }

    [Test]
    public void NoReshuffleStartsWhenTheGameIsEnding()
    {
        var sim = new Simulation(TestBoards.Dead(), new Random(1), Cfg, TestBoards.Types, TestBoards.Plain.Spawn) { Ending = true };
        sim.Tick(Dt);
        Assert.Empty(sim.Events);
        Assert.True(sim.AllIdle());
    }

    [Test]
    public void TheLimitCanChangeInTheMiddle()
    {
        var s = Session(Easy(), Limit.Time, 1);
        s.TrySwap(A, B);
        Run(s, 1);
        Assert.Equal(0, s.MovesLeft); // counted, but no limit
        Assert.True(s.TakesInput);
        s.Limit = Limit.Moves; // already used up
        Assert.False(s.TakesInput);
        Finish(s);
        Assert.Equal(Result.Finished, s.Result);
        Assert.True(s.Sim.AllIdle());

        s = Session(Easy(), Limit.Moves, time: 2);
        Run(s, 3);
        Assert.Equal((2, false), (s.TimeLeft, s.IsOver));
        s.Limit = Limit.Time;
        Run(s, 1);
        Assert.InRange(s.TimeLeft, 0.9f, 1.1f);
        Run(s, 1.1f);
        Assert.True(s.IsOver);
    }
}
