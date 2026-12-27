using System.Numerics;

namespace Gamebox.Match3.Rules.Tests;

// Two bonuses swapped with each other, and how single ones fire.
public class ComboTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 1f / 240;
    static readonly Cell From = new(4, 3), At = new(4, 4); // the first is dragged onto the second

    static Piece Put(Board b, string id, int r, int c) => b[new Cell(r, c), TestBoards.Types[id].Layer] = new Piece(TestBoards.Types[id]);

    static Simulation Sim(Board b, int seed = 1) => new(b, new Random(seed), Cfg, TestBoards.Types, TestBoards.Plain.Spawn);

    static List<SimEvent> Run(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt) { s.Tick(Dt); events.AddRange(s.Events); }
        return events;
    }

    static List<SimEvent> Settle(Simulation s)
    {
        var events = new List<SimEvent>();
        for (int i = 0; i < 240 * 30; i++)
        {
            s.Tick(Dt);
            events.AddRange(s.Events);
            if (s.AllIdle() && !s.Reshuffling) return events;
        }
        Assert.Fail("board never settled");
        return events;
    }

    static (Simulation Sim, Board Board) Pair(string dragged, string other, int seed = 1, Cell? from = null, Cell? at = null)
    {
        var (a, b) = (from ?? From, at ?? At);
        var board = TestBoards.Full();
        Put(board, dragged, a.Row, a.Col);
        Put(board, other, b.Row, b.Col);
        return (Sim(board, seed), board);
    }

    static void Swap(Simulation s, Cell? from = null, Cell? at = null) => Assert.True(s.TrySwap(from ?? From, at ?? At));

    // The cells hit until the effect is over, before anything new lands; the two used up are among them.
    static HashSet<Cell> Hits(List<SimEvent> events) => [.. events.OfType<Killed>().Select(k => k.Cell), .. events.OfType<Damaged>().Select(d => d.Cell)];

    static HashSet<Cell> Cells(Func<Cell, bool> which) => [.. new Board(TestBoards.Size).Cells.Where(which)];

    static readonly float Flight = Cfg.Movement.SwapTime + Cfg.Combos.MergeTime + Cfg.Bonuses.RocketDelay + (TestBoards.Size + 1) / Cfg.Bonuses.RocketSpeed;

    // --- Every combo ---

    [TestCase("line_h", "line_v"), TestCase("line_h", "line_h"), TestCase("line_v", "line_v")]
    public void TwoRocketsClearARowAndAColumn(string a, string b)
    {
        var (s, _) = Pair(a, b);
        Swap(s);
        var events = Run(s, Flight);
        // The column falls while the last cells are hit, so what is hit may come from another row, but never from another column.
        var hits = Hits(events.TakeWhile(e => e is not Landed).ToList());
        hits.Remove(From); // used up, in the row anyway
        Assert.True(hits.IsSubsetOf(Cells(c => c.Row == At.Row || c.Col == At.Col)));
        Assert.True(Cells(c => c.Row == At.Row && c != From).IsSubsetOf(hits));
        Assert.True(Cells(c => c.Col == At.Col).IsSubsetOf(hits));
        var launched = Assert.Single(events.OfType<Launched>());
        Assert.Equal((At, true, true, 0), (launched.Cell, launched.Row, launched.Column, launched.Reach));
    }

    [TestCase("line_h", "bomb"), TestCase("bomb", "line_v")]
    public void ARocketAndABombClearThreeRowsAndThreeColumns(string a, string b)
    {
        var (s, _) = Pair(a, b);
        Swap(s);
        var events = Run(s, Flight);
        var hits = Hits(events.TakeWhile(e => e is not Landed).ToList());
        Assert.Equal(Cells(c => Math.Abs(c.Row - At.Row) <= 1 || Math.Abs(c.Col - At.Col) <= 1), hits);
        Assert.Equal(1, Assert.Single(events.OfType<Launched>()).Reach);
        Assert.DoesNotContain(events, e => e is Fired);
    }

    [TestCase(4, 3, 4, 4), TestCase(0, 1, 0, 0), TestCase(6, 7, 7, 7)]
    public void TwoBombsClear9x9(int r1, int c1, int r2, int c2)
    {
        Cell from = new(r1, c1), at = new(r2, c2);
        var (s, _) = Pair("bomb", "bomb", 1, from, at);
        Swap(s, from, at);
        var events = Run(s, Cfg.Movement.SwapTime + Cfg.Combos.MergeTime + 3 * Dt);
        Assert.Equal(Cells(c => Math.Abs(c.Row - at.Row) <= 4 && Math.Abs(c.Col - at.Col) <= 4), Hits(events));
        var blast = Assert.Single(events.OfType<Exploded>());
        Assert.Equal((at, 4, Cfg.Combos.Strength), (blast.Cell, blast.Radius, blast.Strength));
    }

    [TestCase("butterfly", "bomb"), TestCase("line_h", "butterfly"), TestCase("butterfly", "line_v")]
    public void AButterflyCarriesTheOther(string a, string b)
    {
        var (s, board) = Pair(a, b);
        Put(board, "stone", 7, 0);
        s.Wanted = t => t.Id == "stone";
        Swap(s);
        var events = new List<SimEvent>();
        for (int i = 0; i < 240 && !events.Exists(e => e is Fired); i++)
        {
            Assert.All(s.Flyers, f => Assert.Equal(a == "butterfly" ? b : a, f.Cargo!.Id));
            s.Tick(Dt);
            events.AddRange(s.Events);
        }
        Assert.Contains(events, e => e is Killed { Type.Id: "stone", Blow.Source: Source.Butterfly });
        var fired = Assert.Single(events.OfType<Fired>());
        Assert.Equal((new Cell(7, 0), TestBoards.Types[a == "butterfly" ? b : a].Effect, FiredBy.Butterfly), (fired.Cell, fired.Effect, fired.By));
        Settle(s);
    }

    [Test]
    public void TwoButterfliesMakeThreeWithTargetsOfTheirOwn()
    {
        for (int seed = 0; seed < 10; seed++)
        {
            var (s, board) = Pair("butterfly", "butterfly", seed);
            foreach (int c in new[] { 0, 2, 7 }) Put(board, "stone", 7, c);
            s.Wanted = t => t.Id == "stone";
            Swap(s);
            Run(s, Cfg.Movement.SwapTime + Cfg.Combos.MergeTime + 2 * Dt);
            Assert.Equal(3, s.Flyers.Count);
            var hits = Run(s, 1.2f).OfType<Killed>().Where(k => k.Blow.Source == Source.Butterfly).ToList();
            Assert.Equal([0, 2, 7], hits.Where(k => k.Type.Id == "stone").Select(k => k.Cell.Col).OrderBy(c => c));
            Assert.Equal(3, hits.Count);
        }
    }

    [TestCase("color_ball", "line_h"), TestCase("line_v", "color_ball"), TestCase("color_ball", "bomb"), TestCase("butterfly", "color_ball")]
    public void ABallTurnsTheMostCommonColourIntoTheOther(string a, string b)
    {
        var (s, board) = Pair(a, b);
        foreach (var (r, c) in new[] { (6, 7), (4, 7), (2, 7), (6, 3) }) board[r, c]!.Color = PieceColor.Green; // so yellow is ahead of purple
        var iced = new Cell(0, 0);
        Assert.Equal(PieceColor.Yellow, board[iced]!.Color);
        Put(board, "ice", 0, 0);
        int yellow = board.Cells.Count(c => board[c]!.Color == PieceColor.Yellow);
        var wanted = TestBoards.Types[a == "color_ball" ? b : a];
        Swap(s);
        var events = Settle(s);
        var turned = events.OfType<Transformed>().ToList();
        Assert.Equal(yellow - 1, turned.Count);
        Assert.All(turned, t => Assert.True(wanted.IsRocket ? t.Type.IsRocket : t.Type == wanted));
        if (wanted.IsRocket) Assert.Equal(2, turned.Select(t => t.Type).Distinct().Count()); // both directions
        Assert.Contains(new Damaged(iced, TestBoards.Ice, 1), events); // under ice it is only hit
        int last = events.FindLastIndex(e => e is Transformed);
        Assert.DoesNotContain(events.Take(last), e => e is Fired); // all turn first
        Assert.Contains(events, e => e is Fired { By: FiredBy.ColorBall });
    }

    [Test]
    public void TwoBallsHitEverythingOnce()
    {
        var (s, board) = Pair("color_ball", "color_ball");
        var box = Put(board, "box", 0, 0);
        var cake = Put(board, "cake", 6, 6);
        var ice = Put(board, "ice", 2, 2);
        var bomb = Put(board, "bomb", 0, 7);
        Swap(s);
        var events = Run(s, Cfg.Movement.SwapTime + Cfg.Combos.MergeTime + 3 * Dt);
        Assert.Equal((1, 7, 1), (box.Hp, cake.Hp, ice.Hp));
        Assert.Equal(PieceState.Dying, bomb.State);
        Assert.Equal(64 - 1 - 4 - 1, events.OfType<Killed>().Count()); // all but the box, the cake and the iced candy
        Assert.Contains(events, e => e is Exploded x && x.Strength == Cfg.Combos.BoardStrength && x.Cell == At);
        Settle(s);
    }

    // --- What all combos share ---

    static readonly string[] Ids = ["line_h", "line_v", "bomb", "butterfly", "color_ball"];

    static IEnumerable<TestCaseData> EveryPair() => from a in Ids from b in Ids select new TestCaseData(a, b);

    [TestCaseSource(nameof(EveryPair))]
    public void ItStartsBeforeItsEffectAndUsesBothUp(string a, string b)
    {
        foreach (var (from, at) in new[] { (From, At), (new Cell(0, 0), new Cell(1, 0)), (new Cell(7, 7), new Cell(7, 6)), (new Cell(0, 7), new Cell(0, 6)) })
        {
            var (s, board) = Pair(a, b, 1, from, at);
            Swap(s, from, at);
            var events = Run(s, Cfg.Movement.SwapTime + Cfg.Combos.MergeTime - 2 * Dt);
            var started = Assert.Single(events.OfType<ComboStarted>());
            Assert.Equal((at, from, a, b), (started.At, started.From, started.Dragged.Id, started.Other.Id));
            Assert.Equal([a, b], events.OfType<Killed>().Select(k => k.Type.Id)); // the dragged one first
            Assert.All(events.OfType<Killed>(), k => Assert.Equal(new Blow(Source.Combo, new(at.Col, at.Row)), k.Blow));
            Assert.DoesNotContain(events, e => e is Launched or Exploded or Transformed or Zapped or Fired);
            Assert.Empty(s.Flyers);
            Settle(s);
            Assert.DoesNotContain(null, TestBoards.Pieces(board));
        }
    }

    [Test]
    public void ACostsOneMove()
    {
        var (s, _) = Pair("bomb", "bomb");
        var g = new GameSession(Cfg, s, TestBoards.Plain) { Limit = Limit.Moves };
        Assert.True(g.TrySwap(From, At));
        for (int i = 0; i < 400; i++) g.Tick(Dt);
        Assert.Equal(Cfg.Game.Moves - 1, g.MovesLeft);
    }

    [Test]
    public void ItHitsBlockersOnceAndFiresOtherBonuses()
    {
        var (s, board) = Pair("line_h", "bomb");
        var box = Put(board, "box", 4, 7);
        var ice = Put(board, "ice", 3, 0);
        var candy = board[3, 0];
        var cake = Put(board, "cake", 0, 3); // columns 3 and 4 of the beam
        Put(board, "bomb", 5, 7);
        Swap(s);
        var events = Run(s, Flight);
        Assert.Equal((1, 1, 7), (box.Hp + (events.Exists(e => e is Exploded) ? 1 : 0), ice.Hp, cake.Hp));
        Assert.Same(candy, board[3, 0]);
        Assert.Contains(events, e => e is Fired { Effect: Effect.Bomb, By: FiredBy.Hit } f && f.Cell == new Cell(5, 7));
        Settle(s);
    }

    [Test]
    public void AHeldBonusMakesNoCombo()
    {
        var (s, board) = Pair("bomb", "bomb");
        Put(board, "ice", 4, 4);
        Assert.False(s.TrySwap(From, At));
    }

    [Test]
    public void PaintMakesNoCombo()
    {
        var (s, board) = Pair("bomb", "bomb");
        board[At] = new Piece(TestBoards.Paint, PieceColor.Red);
        Swap(s);
        var events = Run(s, Cfg.Movement.SwapTime + 2 * Dt);
        Assert.DoesNotContain(events, e => e is ComboStarted);
        Assert.Contains(events, e => e is Fired { Effect: Effect.Bomb, By: FiredBy.Swap } f && f.Cell == At);
    }

    // --- Single bonuses ---

    [Test]
    public void ASwappedBonusFiresInItsNewCellAndTheCandysMatchCounts()
    {
        var b = TestBoards.Full("RR.R", "", "");
        Put(b, "bomb", 0, 2);
        b[1, 2] = new Piece(TestBoards.Gem, PieceColor.Red);
        var s = Sim(b);
        Assert.True(s.TrySwap(new(0, 2), new(1, 2)));
        var events = Run(s, Cfg.Movement.SwapTime + 2 * Dt);
        Assert.Contains(events, e => e is Fired { By: FiredBy.Swap } f && f.Cell == new Cell(1, 2));
        Assert.Contains(events, e => e is Matched m && m.Groups[0].Cells.Count == 4);
        var created = Assert.Single(events.OfType<Created>());
        Assert.Equal((new Cell(0, 2), "line_v"), (created.Cell, created.Type.Id));
        Assert.Equal(4, created.From.Count);
    }

    [Test]
    public void ATapCostsAMoveAndTheLastOneIsEnough()
    {
        var b = TestBoards.Full();
        Put(b, "bomb", 1, 1);
        Put(b, "bomb", 6, 6);
        var g = new GameSession(Cfg, Sim(b), TestBoards.Plain, moves: 1) { Limit = Limit.Moves };
        Assert.False(g.TryFire(new(3, 3))); // a candy
        Assert.True(g.TryFire(new(1, 1)));
        Assert.False(g.TryFire(new(1, 1)));
        Assert.False(g.TryFire(new(6, 6))); // the only move is taken
        Assert.False(g.TrySwap(new(6, 6), new(6, 5)));
        g.Tick(Dt);
        Assert.Equal((0, 0), (g.MovesLeft, g.Sim.MovesInFlight));
        for (int i = 0; i < 6000 && !g.IsOver; i++) g.Tick(Dt);
        Assert.Equal((Result.Finished, 0), (g.Result, g.MovesLeft));
    }

    [Test]
    public void ATappedBonusCannotBeSwappedAndASwappedOneNotTapped()
    {
        var (s, _) = Pair("bomb", "bomb");
        s.Fire(4, 4);
        Assert.False(s.TrySwap(From, At));
        (s, _) = Pair("bomb", "bomb");
        Swap(s);
        Assert.False(s.TryFire(At));
    }

    // The swap is paid for, so a bonus whose partner is destroyed on the way fires all the same.
    [Test]
    public void ABonusFiresWhenItsSwapIsCutShort()
    {
        var b = TestBoards.Full();
        Put(b, "line_h", 4, 3);
        var s = Sim(b);
        Swap(s);
        s.Tick(Dt);
        s.TrySmash(At);
        s.TrySmash(From);
        var events = Run(s, 0.1f);
        Assert.Single(events.OfType<Swapped>());
        Assert.Single(events.OfType<Fired>());
    }

    [Test]
    public void BonusesSetEachOtherOff()
    {
        var b = TestBoards.Full();
        Put(b, "line_h", 3, 0);
        Put(b, "line_v", 3, 5);
        Put(b, "bomb", 6, 5);
        Put(b, "butterfly", 6, 7);
        Put(b, "color_ball", 5, 6);
        var s = Sim(b).Fire(3, 0);
        var fired = Settle(s).OfType<Fired>().ToList();
        Assert.Equal((Effect.LineH, FiredBy.Tap), (fired[0].Effect, fired[0].By));
        Assert.All(new[] { Effect.LineV, Effect.Bomb, Effect.Fly, Effect.Color }, e => Assert.Contains(fired, f => f.Effect == e && f.By == FiredBy.Hit));
        Assert.Equal(fired.Count, fired.Select(f => f.Id).Distinct().Count());
    }

    [Test]
    public void EveryDeathSaysWhatCausedItAndFromWhere()
    {
        Blow Of(string bonus, Cell at)
        {
            var b = TestBoards.Full();
            Put(b, bonus, 3, 3);
            return Run(Sim(b).Fire(3, 3), 0.5f).OfType<Killed>().First(k => k.Cell == at).Blow;
        }
        Assert.Equal(new Blow(Source.Fired, new(3, 3)), Of("bomb", new(3, 3)));
        Assert.Equal(new Blow(Source.Blast, new(3, 3)), Of("bomb", new(5, 5)));
        Assert.Equal(new Blow(Source.Rocket, new(3, 3)), Of("line_h", new(3, 7)));
        var s = Sim(TestBoards.Full("RRR"));
        s.Tick(Dt);
        Assert.All(s.Events.OfType<Killed>(), k => Assert.Equal(new Blow(Source.Match, new(1, 0)), k.Blow));
    }

    // Some thousand random moves over every kind of bonus and blocker: it always settles, with no holes, and the moves add up.
    [TestCase(1), TestCase(2), TestCase(3), TestCase(4)]
    public void RandomPlayAlwaysSettles(int seed)
    {
        const float step = 1 / 60f;
        var rng = new Random(seed);
        var combos = new HashSet<(string, string)>();
        string[] bonuses = [.. Ids, "paint"];
        for (int game = 0; game < 5; game++)
        {
            var b = GeneratorTests.Layout(rng, 0.02, TestBoards.Box, TestBoards.Stone, TestBoards.Ice, TestBoards.Jelly, TestBoards.Slime, TestBoards.Cherry, TestBoards.Cake, TestBoards.Wafer);
            try { Generator.Fill(b, rng, Cfg, TestBoards.Gem); }
            catch (InvalidOperationException) { continue; }
            var g = new GameSession(Cfg, Sim(b, rng.Next()), TestBoards.Plain, moves: 100_000) { Limit = Limit.Moves };
            g.Sim.Wanted = t => t.Id is "jelly" or "ice";
            int moves = 0, sure = 0; // a swap of candies can still come back
            for (int move = 0; move < 100 && !g.IsOver; move++)
            {
                for (int i = 0; i < 2; i++)
                {
                    var type = TestBoards.Types[bonuses[rng.Next(bonuses.Length)]];
                    g.Sim.Place(new(rng.Next(8), rng.Next(8)), type, type.HasColor ? (PieceColor)rng.Next(5) : null);
                }
                for (int i = 0; i < 3; i++)
                {
                    var at = new Cell(rng.Next(8), rng.Next(8));
                    var to = rng.Next(3) switch { 0 => at, 1 => at with { Row = at.Row + 1 }, _ => at with { Col = at.Col + 1 } };
                    bool legal = Matcher.IsMove(b, at, to), fires = legal && (b[at]!.Type.IsBonus || b[to]!.Type.IsBonus);
                    if (legal && g.TryMove(at, to)) (moves, sure) = (moves + 1, fires ? sure + 1 : sure);
                    for (int t = rng.Next(1, 20); t > 0; t--) Tick(); // sometimes in the middle of the last one
                }
                if (move % 4 != 0) continue;
                int ticks = 0;
                do { Tick(); Assert.True(++ticks < 60 * 40, "never settles"); } while (!g.IsOver && (!g.Sim.AllIdle() || g.Sim.Reshuffling));
                if (g.IsOver) break;
                Assert.Empty(g.Sim.Destroyers);
                Assert.Empty(g.Sim.Flyers);
                Assert.Empty(Matcher.FindRuns(b));
                Assert.All(b.Cells, c => Assert.True(b[c] != null || Under(c), $"hole at {c}"));
                Assert.InRange(100_000 - g.MovesLeft, sure, moves);
                Assert.Equal(0, g.Sim.MovesInFlight);
            }

            void Tick()
            {
                g.Tick(step);
                TestBoards.AssertWhole(b);
                foreach (var e in g.Sim.Events)
                    if (e is ComboStarted c) combos.Add((c.Dragged.Id, c.Other.Id));
            }

            bool Under(Cell c) => b[c, Layer.Cover] != null;
        }
        Assert.True(combos.Count > 5, $"{combos.Count} combos");
    }
}
