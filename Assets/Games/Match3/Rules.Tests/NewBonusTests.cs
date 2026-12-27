using System.Numerics;
using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

// Butterfly, Paint and Colour ball, and what drops. Combos: ComboTests.
public class NewBonusTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 1f / 240;
    static readonly PieceType Ball = TestBoards.ColorBall, Butterfly = TestBoards.Butterfly, Paint = TestBoards.Paint;

    static Simulation Sim(Board b, int seed = 1, Dictionary<string, PieceType>? types = null) => new(b, new Random(seed), Cfg, types ?? TestBoards.Types, TestBoards.Plain.Spawn);

    static Piece Put(Board b, PieceType type, int r, int c, PieceColor? color = null) => b[new Cell(r, c), type.Layer] = new Piece(type, type.HasColor ? color : null);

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

    static Board WithButterfly()
    {
        var b = TestBoards.Full("RRR");
        Put(b, Butterfly, 0, 1);
        return b;
    }

    static Simulation Fly(Board b, int seed = 1) => Sim(b, seed).Fire(0, 1);

    static Action<Simulation> Wants(params PieceType[] types) => s => s.Wanted = t => types.Any(w => w.Id == t.Id);

    // --- Butterfly ---

    [TestCase("stone")] // on every layer, and what nothing but a bonus can hit
    [TestCase("box")]
    [TestCase("ice")]
    [TestCase("jelly")]
    public void AButterflyHitsWhatTheGoalNeedsOnce(string id)
    {
        var type = TestBoards.Types[id] with { Hp = 2 };
        for (int seed = 0; seed < 10; seed++)
        {
            var b = WithButterfly();
            var goal = Put(b, type, 6, 5);
            if (type.Layer == Layer.Bottom) goal.Hp = 1;
            var s = Fly(b, seed);
            Wants(type)(s);
            s.Tick(Dt);
            Assert.Contains(s.Events, e => e is Fired { Effect: Effect.Fly, Color: null, By: FiredBy.Tap } f && f.Cell == new Cell(0, 1));
            Assert.InRange(Vector2.Distance(new(1, 0), Assert.Single(s.Flyers).Pos), 0, 1.01f * Cfg.Bonuses.FlySpeed * Dt);
            Assert.False(s.AllIdle());
            float flight = MathF.Sqrt(16 + 36) / Cfg.Bonuses.FlySpeed;
            Assert.DoesNotContain(Run(s, flight - 0.03f), AtGoal);
            var events = Run(s, 0.06f).Where(AtGoal);
            Assert.Empty(s.Flyers);
            if (type.Layer == Layer.Bottom) Assert.Equal(2, events.Count()); // the candy and the jelly
            else Assert.Equal([new Damaged(new(6, 5), type, 1)], events);
        }
        static bool AtGoal(SimEvent e) => e is Damaged { Cell: { Row: 6, Col: 5 } } or Killed { Cell: { Row: 6, Col: 5 } };
    }

    [Test]
    public void AGoalUnderIceIsReachedThroughTheIce()
    {
        var b = WithButterfly();
        Put(b, TestBoards.Stone, 6, 5);
        Put(b, TestBoards.Ice, 6, 5);
        var s = Fly(b);
        Wants(TestBoards.Stone)(s);
        Assert.Equal([new Damaged(new(6, 5), TestBoards.Ice, 1)], Settle(s).OfType<Damaged>());
    }

    [TestCase("cherry")] // no bonus can hit it
    [TestCase("stone")] // reached: no goal needs it
    public void WithoutAGoalToHitItTakesARandomCandy(string id)
    {
        var targets = new HashSet<Cell>();
        for (int seed = 0; seed < 20; seed++)
        {
            var b = WithButterfly();
            Put(b, TestBoards.Types[id], 2, 5);
            var s = Fly(b, seed);
            if (id == "cherry") Wants(TestBoards.Cherry)(s);
            var kill = Settle(s).OfType<Killed>().ElementAt(1);
            Assert.NotNull(kill.Color);
            targets.Add(kill.Cell);
        }
        Assert.InRange(targets.Count, 10, 20);
    }

    [Test]
    public void TwoButterfliesTakeDifferentTargets()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var b = WithButterfly();
            Put(b, Butterfly, 0, 0);
            foreach (var c in new[] { 4, 6 }) Put(b, TestBoards.Stone, 6, c);
            var s = Fly(b, seed).Fire(0, 0);
            Wants(TestBoards.Stone)(s);
            Assert.Equal([4, 6], Run(s, 1.5f).OfType<Killed>().Where(k => k.Type == TestBoards.Stone).Select(k => k.Cell.Col).OrderBy(x => x));
        }
    }

    [Test]
    public void ALostTargetIsReplacedOnTheWay()
    {
        var b = WithButterfly();
        Put(b, TestBoards.Stone, 6, 5);
        var s = Fly(b);
        Wants(TestBoards.Stone, TestBoards.Box)(s);
        Run(s, 0.2f);
        var before = Assert.Single(s.Flyers).Pos;
        b[6, 5] = null;
        Put(b, TestBoards.Box, 7, 0);
        s.Tick(Dt);
        Assert.InRange(Vector2.Distance(before, Assert.Single(s.Flyers).Pos), 0, 2 * Cfg.Bonuses.FlySpeed * Dt); // turns, no jump
        Assert.Contains(new Damaged(new(7, 0), TestBoards.Box, 1), Run(s, 1.5f));
    }

    [Test]
    public void ItFollowsAFallingTarget()
    {
        var b = WithButterfly();
        Put(b, TestBoards.Stone, 1, 6);
        for (int r = 2; r < 8; r++) b[r, 6] = null;
        var s = Fly(b);
        Wants(TestBoards.Stone)(s);
        Assert.Single(Settle(s).OfType<Killed>(), k => k.Type == TestBoards.Stone);
    }

    [Test]
    public void WithNothingToHitItLeaves()
    {
        var b = new Board(TestBoards.Size);
        foreach (var c in b.Cells) b[c] = new Piece(TestBoards.Cherry with { Collect = false });
        for (int c = 0; c < 3; c++) Put(b, Butterfly, 5, c, PieceColor.Red);
        var s = new Simulation(b, new Random(1), Cfg, TestBoards.Types, [(TestBoards.Cherry with { Collect = false }, 1)]).Fire(5, 0).Fire(5, 1).Fire(5, 2);
        Assert.Equal(3, Settle(s).Count(e => e is Killed));
        Assert.Empty(s.Flyers);
    }

    [Test]
    public void ItsHitFiresOtherBonuses()
    {
        var b = WithButterfly();
        Put(b, TestBoards.Bomb, 6, 5);
        var s = Fly(b);
        Wants(TestBoards.Bomb)(s);
        Assert.Contains(Settle(s), e => e is Exploded x && x.Cell == new Cell(6, 5) && x.Radius == Cfg.Bonuses.BombRadius);
    }

    // --- Paint ---

    [Test]
    public void PaintColoursThe3x3AroundIt()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, Paint, 7, 1, PieceColor.Red);
        Put(b, TestBoards.Stone, 6, 0);
        Put(b, TestBoards.Chameleon, 6, 2, PieceColor.Green);
        Put(b, TestBoards.Ice, 6, 1);
        var (held, chameleon, far) = (b[6, 1]!.Color, b[6, 2]!, b[6, 3]!.Color);
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Contains(s.Events, e => e is Fired { Effect: Effect.Paint, Color: PieceColor.Red, By: FiredBy.Match } f && f.Cell == new Cell(7, 1));
        Assert.Equal(PieceColor.Green, chameleon.Color);
        s.Tick(Dt);
        var splash = Assert.Single(s.Events.OfType<Painted>());
        Assert.Equal((new Cell(7, 1), PieceColor.Red), (splash.Cell, splash.Color));
        Assert.Equal([new(6, 2)], splash.Cells); // not the dying ones, the stone or the iced one
        Assert.Equal((held, PieceColor.Red, far), (b[6, 1]!.Color, chameleon.Color, b[6, 3]!.Color));
    }

    [Test]
    public void FallingCandiesArePaintedToo()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, Paint, 7, 1, PieceColor.Red);
        b[6, 3] = b[5, 3] = null; // another column: only its drawn place counts
        var falling = b[4, 3]!;
        var s = Sim(b);
        b[7, 3] = null;
        falling.Color = PieceColor.Green;
        s.Tick(Dt);
        Assert.Equal((PieceState.Falling, PieceColor.Green), (falling.State, falling.Color));

        b = TestBoards.Full("", "", "", "", "", "", "RRR");
        Put(b, Paint, 6, 1, PieceColor.Red);
        var near = b[7, 2] = new Piece(TestBoards.Gem, PieceColor.Green) { State = PieceState.Falling, Offset = new(0, -0.3f) };
        s = Sim(b);
        s.Tick(Dt);
        s.Tick(Dt);
        Assert.Equal((PieceState.Falling, PieceColor.Red), (near.State, near.Color));
    }

    [Test]
    public void PaintMakesMatchesAndNeverChangesAnotherMatchOfTheSameTick()
    {
        var b = TestBoards.Full("RRR", "BBB");
        Put(b, Paint, 0, 1, PieceColor.Red);
        var s = Sim(b);
        s.Tick(Dt);
        Assert.Equal([PieceColor.Red, PieceColor.Blue], s.Events.OfType<Matched>().Single().Groups.Select(g => g.Color!.Value).OrderBy(x => x));

        b = TestBoards.Full("", "", "", "", "", "", "GYP", "RRR");
        Put(b, Paint, 7, 1, PieceColor.Red);
        s = Sim(b);
        var matches = Run(s, 3 * Dt).OfType<Matched>().ToList();
        Assert.Equal(2, matches.Count);
        Assert.Equal((PieceColor.Red, 2), (matches[1].Groups.Single().Color!.Value, matches[1].Chain));
    }

    // --- Colour ball ---

    static readonly Cell A = new(3, 3), B = new(3, 4);
    static readonly float BallTime = Cfg.Bonuses.ColorCharge + Cfg.Bonuses.ColorTime + Cfg.Bonuses.ColorHold;

    static List<SimEvent> SwapBall(Simulation s)
    {
        Assert.True(s.TrySwap(A, B));
        return Run(s, Cfg.Movement.SwapTime + BallTime + 3 * Dt);
    }

    static Cell[] Of(Board b, PieceColor color) => [.. b.Cells.Where(c => b[c]!.Color == color)];

    [Test]
    public void ASwappedBallDestroysTheColour()
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        Put(b, Paint, 0, 0, PieceColor.Yellow);
        var partner = Put(b, TestBoards.Gem, 3, 4, PieceColor.Yellow);
        int yellow = Of(b, PieceColor.Yellow).Length;
        var session = new GameSession(Cfg, Sim(b), TestBoards.Plain) { Limit = Limit.Moves };
        Assert.True(session.TrySwap(A, B));
        var events = new List<SimEvent>();
        for (float t = 0; t < Cfg.Movement.SwapTime + BallTime + 3 * Dt; t += Dt) { session.Tick(Dt); events.AddRange(session.Sim.Events); }
        Assert.Contains(new Swapped(A, B), events);
        Assert.Equal(Cfg.Game.Moves - 1, session.MovesLeft);
        Assert.Contains(events, e => e is Killed k && k.Type == Ball && k.Cell == B);
        Assert.Equal(yellow, events.Count(e => e is Zapped { Color: PieceColor.Yellow }));
        Assert.DoesNotContain(events, e => e is Zapped { Color: not PieceColor.Yellow });
        Assert.True(events.OfType<Killed>().First(k => k.Color != null).Cell.IsAdjacent(B)); // the nearest go first
        Assert.Equal(PieceState.Dying, partner.State);
        Assert.Contains(events, e => e is Fired { Effect: Effect.Paint, By: FiredBy.Hit });
    }

    [Test]
    public void IceTakesTheHitOfAColourBall()
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        var iced = Put(b, TestBoards.Gem, 6, 6, b[3, 4]!.Color);
        Put(b, TestBoards.Ice, 6, 6);
        Assert.Equal([new Damaged(new(6, 6), TestBoards.Ice, 1)], SwapBall(Sim(b)).OfType<Damaged>());
        Assert.Same(iced, b[6, 6]);
    }

    [Test]
    public void TwoBallsHitTheWholeBoardOnce()
    {
        var b = TestBoards.Full();
        Put(b, Ball, 3, 3);
        Put(b, Ball, 3, 4);
        Put(b, TestBoards.Ice, 6, 6);
        Put(b, TestBoards.Box, 7, 0);
        var candies = TestBoards.Pieces(b).Where(p => p!.Color != null).ToList();
        var s = Sim(b);
        var events = SwapBall(s);
        Assert.Equal(2, events.Count(e => e is Killed k && k.Type == Ball));
        Assert.Equal([new Damaged(new(6, 6), TestBoards.Ice, 1), new Damaged(new(7, 0), TestBoards.Box, 1)], events.OfType<Damaged>());
        Assert.Single(events, e => e is Exploded { Strength: 6 });
        Assert.Single(candies, p => p!.State != PieceState.Dying && TestBoards.Contains(b, p)); // the iced one
        Settle(s);
    }

    [TestCase("cherry", PieceColor.Yellow)] // no colour: the most common one
    [TestCase("gem", PieceColor.Red)]
    public void ASwappedBallTakesTheColourOfItsPartner(string other, PieceColor wanted)
    {
        var b = MostlyYellow();
        Put(b, Ball, 3, 3);
        Put(b, TestBoards.Types[other], 3, 4, PieceColor.Red);
        var events = SwapBall(Sim(b));
        Assert.Contains(new Swapped(A, B), events);
        Assert.Equal(wanted, Assert.Single(events.OfType<Zapped>().Select(z => z.Color).Distinct()));
    }

    static Board MostlyYellow()
    {
        var b = TestBoards.Full("RRR"); // the rest is yellow and purple
        foreach (var (r, c) in new[] { (6, 7), (4, 5), (2, 7), (6, 3) }) b[r, c]!.Color = PieceColor.Green;
        return b;
    }

    [TestCase(false), TestCase(true)]
    public void ATappedOrHitBallTakesTheMostCommonColour(bool hit)
    {
        var b = MostlyYellow();
        Put(b, Ball, 4, 1);
        Put(b, TestBoards.LineV, 0, 1);
        var s = Sim(b).Fire(hit ? 0 : 4, 1);
        Assert.Equal(PieceColor.Yellow, Assert.Single(Run(s, 0.3f + BallTime).OfType<Zapped>().Select(z => z.Color).Distinct()));
    }

    // A reshuffle asked for where only a ball can be used finds no match to plant: the pieces still move and the game goes on.
    [Test]
    public void ABallKeepsTheGameGoing()
    {
        var b = new Board(TestBoards.Size);
        foreach (var c in b.Cells) b[c] = new Piece(TestBoards.Box);
        Put(b, Ball, 0, 0);
        Put(b, TestBoards.Gem, 0, 1, PieceColor.Red);
        var s = Sim(b);
        s.TryReshuffle();
        Run(s, Cfg.Movement.ReshuffleTextTime + Cfg.Movement.ReshuffleSlideTime + 0.1f);
        Assert.Equal((false, false), (s.IsStuck, s.Reshuffling));
        Assert.NotNull(Matcher.FindMove(b));
    }

    // --- Fired by a swap ---

    [TestCase("line_h")]
    [TestCase("bomb")]
    [TestCase("butterfly")]
    [TestCase("paint")]
    public void AnyBonusCanFireOnSwap(string id)
    {
        var types = new Dictionary<string, PieceType>(TestBoards.Types) { [id] = TestBoards.Types[id] with { FiresOnSwap = true } };
        var b = TestBoards.Full();
        Put(b, types[id], 3, 3, PieceColor.Red);
        var s = Sim(b, types: types);
        Assert.True(s.TrySwap(A, B));
        var events = Settle(s);
        Assert.Contains(new Swapped(A, B), events);
        Assert.Single(events, e => e is Fired { By: FiredBy.Swap } f && f.Effect == types[id].Effect && f.Cell == B);
    }

    [Test]
    public void APieceThatFiresOnSwapStillTakesPartInItsMatch()
    {
        var types = new Dictionary<string, PieceType>(TestBoards.Types) { ["paint"] = Paint with { FiresOnSwap = true } };
        var b = TestBoards.Full("RRG", "BBR");
        Put(b, types["paint"], 1, 2, PieceColor.Red);
        var s = Sim(b, types: types);
        s.TrySwap(new(0, 2), new(1, 2));
        var events = Run(s, Cfg.Movement.SwapTime + Dt);
        Assert.Equal(3, events.OfType<Matched>().First().Groups.Single().Cells.Count); // the paint may make another
        Assert.Single(events.OfType<Fired>());
    }

    [Test]
    public void FiringNothingIsNoReasonToStay()
    {
        var types = new Dictionary<string, PieceType>(TestBoards.Types) { ["gem"] = TestBoards.Types["gem"] with { FiresOnSwap = true } };
        var b = TestBoards.Dead();
        foreach (var c in b.Cells) b[c] = new Piece(types["gem"], b[c]!.Color);
        Assert.Null(Matcher.FindMove(b));
        var s = Sim(b, types: types);
        s.TrySwap(A, B);
        Assert.Contains(new SwappedBack(A, B), Run(s, 2 * Cfg.Movement.SwapTime + 2 * Dt));
    }

    // --- Drops ---

    // A box with 1 hp beside 3 reds.
    static Board BoxBeside(params string[] rows)
    {
        var b = TestBoards.Full(rows);
        Put(b, TestBoards.Box with { Hp = 1, DropChance = 1 }, 1, 1);
        return b;
    }

    [Test]
    public void ABrokenBoxLeavesABonusInItsCell()
    {
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 100; seed++)
        {
            var b = BoxBeside("RRR");
            var s = Sim(b, seed);
            var events = Run(s, Cfg.Movement.DeathTime - Dt);
            Assert.DoesNotContain(events, e => e is Dropped);
            events = Run(s, 3 * Dt);
            var type = Assert.Single(events.OfType<Dropped>()).Type;
            Assert.Equal((type, PieceState.Growing), (b[1, 1]!.Type, b[1, 1]!.State));
            Assert.Equal(type.HasColor, b[1, 1]!.Color != null);
            seen.Add(type.Id);
        }
        Assert.Equal(Cfg.Bonuses.Drops.Select(d => d.Piece).OrderBy(x => x), seen.OrderBy(x => x));
    }

    [Test]
    public void ADroppedBonusMakesNoReadyMatch()
    {
        for (int seed = 0; seed < 100; seed++)
        {
            var b = TestBoards.Full("RGB", "", "BGR"); // any colour of the cells around it could match
            foreach (var (r, c) in new[] { (1, 0), (2, 0) }) b[r, c]!.Color = PieceColor.Blue;
            Put(b, TestBoards.Box with { DropChance = 1 }, 1, 1);
            b[1, 1]!.State = PieceState.Dying;
            var s = new Simulation(b, new Random(seed), Cfg with { Bonuses = new() { Drops = [new() { Piece = "paint" }] } }, TestBoards.Types, TestBoards.Plain.Spawn);
            Assert.Empty(Matcher.FindRuns(b));
            var events = Run(s, Cfg.Movement.DeathTime + Cfg.Movement.GrowTime + 3 * Dt);
            Assert.Contains(events, e => e is Dropped);
            Assert.DoesNotContain(events, e => e is Matched);
        }
    }

    [TestCase("bomb")]
    [TestCase("line_v")]
    [TestCase("line_h")]
    [TestCase("color_ball")]
    public void WhatBreaksTheBoxSparesTheDrop(string id)
    {
        var b = TestBoards.Full("RRR");
        Put(b, TestBoards.Box with { Hp = 1, DropChance = 1, HitByNear = false }, id == "line_h" ? 0 : 1, id == "line_h" ? 4 : 1);
        Put(b, TestBoards.Types[id], 0, 1);
        if (id == "color_ball") Put(b, Ball, 0, 0); // two of them
        var s = new Simulation(b, new Random(1), Cfg with { Bonuses = new() { Drops = [new() { Piece = "butterfly" }] } }, TestBoards.Types, TestBoards.Plain.Spawn);
        if (id == "color_ball") Assert.True(s.TrySwap(new(0, 1), new(0, 0)));
        else s.Fire(0, 1);
        Run(s, Cfg.Movement.SwapTime);
        for (int i = 0; i < 240 && !s.Events.Exists(e => e is Dropped); i++) s.Tick(Dt);
        var at = Assert.Single(s.Events.OfType<Dropped>()).Cell;
        var drop = b[at]!;
        Assert.Equal(Butterfly, drop.Type);
        Run(s, 0.1f);
        Assert.NotEqual(PieceState.Dying, drop.State);
    }

    // A falling piece that drops something leaves it where it was drawn.
    [Test]
    public void ADropFallsOnFromWhereThePieceDied()
    {
        var b = TestBoards.Full();
        var stone = Put(b, TestBoards.Stone with { DropChance = 1 }, 7, 0);
        (stone.State, stone.Offset) = (PieceState.Dying, new(0, -2.2f));
        for (int r = 4; r < 7; r++) b[r, 0] = null;
        var s = Sim(b);
        while (!s.Events.Exists(e => e is Dropped)) s.Tick(Dt);
        Assert.Equal(new Cell(5, 0), s.Events.OfType<Dropped>().Single().Cell);
        Assert.InRange(b[7, 0]!.Offset.Y, -2.2f, -2.1f);
        Settle(s);
    }

    // --- Long cascades ---

    static Simulation Cascade(int chain, int bonus)
    {
        var b = TestBoards.Full("RRR");
        var s = new Simulation(b, new Random(3), Cfg with { Bonuses = new() { ChainBonus = bonus }, Score = new() { MaxMultiplier = 5 } }, TestBoards.Types, TestBoards.Plain.Spawn);
        for (int i = 1; i < chain; i++) // each of these matches comes while the last one is still dying
        {
            s.Tick(Dt);
            Assert.Equal(i, s.Chain);
            Assert.DoesNotContain(s.Events, e => e is Dropped);
            for (int c = 0; c < 3; c++) s.Board[i, c] = new Piece(TestBoards.Gem, PieceColor.Blue);
        }
        return s;
    }

    [Test]
    public void ALongCascadeTurnsOneCandyIntoABonusOnce()
    {
        var s = Cascade(5, 5);
        s.Tick(Dt);
        var drop = Assert.Single(s.Events.OfType<Dropped>());
        Assert.Contains(drop.Type.Id, Cfg.Bonuses.Drops.Select(d => d.Piece));
        Assert.Equal(PieceState.Growing, s.Board[drop.Cell]!.State);
        for (int c = 0; c < 3; c++) s.Board[6, c] = new Piece(TestBoards.Gem, PieceColor.Blue); // x5 again, the highest
        s.Tick(Dt);
        Assert.Contains(s.Events, e => e is Matched { Chain: 5 });
        Assert.DoesNotContain(s.Events, e => e is Dropped);
    }

    [Test]
    public void ALongCascadeCanLeaveNothing()
    {
        var s = Cascade(5, 0);
        s.Tick(Dt);
        Assert.Equal(5, s.Chain);
        Assert.DoesNotContain(s.Events, e => e is Dropped);
    }
}
