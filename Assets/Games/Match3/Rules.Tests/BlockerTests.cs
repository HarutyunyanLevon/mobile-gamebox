using Gamebox.Match3.Rules;

namespace Gamebox.Match3.Rules.Tests;

// Hits by cause, layer and hp: ice, box, jelly, stone.
public class BlockerTests
{
    static readonly GameConfig Cfg = new();
    const float Dt = 0.01f;


    static List<SimEvent> Run(Simulation s, float seconds)
    {
        var events = new List<SimEvent>();
        for (float t = 0; t < seconds; t += Dt) { s.Tick(Dt); events.AddRange(s.Events); }
        return events;
    }

    static Piece Put(Board b, PieceType type, int r, int c, PieceColor? color = null) => b[new Cell(r, c), type.Layer] = new Piece(type, color);

    static int Kills(IEnumerable<SimEvent> events, PieceType type) => events.Count(e => e is Killed k && k.Type == type);

    // Row 0 matches its first three and the bomb at (1, 4) fires: (0, 1) is matched, (1, 1) is beside the match, (1, 3) is only in the blast.
    [TestCase(Layer.Cover, 0, 1, Cause.Match)]
    [TestCase(Layer.Cover, 1, 1, Cause.Near)]
    [TestCase(Layer.Cover, 1, 3, Cause.Bonus)]
    [TestCase(Layer.Main, 0, 1, Cause.Match)]
    [TestCase(Layer.Main, 1, 1, Cause.Near)]
    [TestCase(Layer.Main, 1, 3, Cause.Bonus)]
    [TestCase(Layer.Bottom, 0, 1, Cause.Above)]
    [TestCase(Layer.Bottom, 1, 1, Cause.Near)]
    [TestCase(Layer.Bottom, 1, 3, Cause.Above)]
    public void EachCauseHitsOnlyTypesWithItsFlag(Layer layer, int r, int c, Cause cause)
    {
        foreach (var flag in Missing.Values<Cause>())
        {
            if (layer == Layer.Cover && flag == Cause.Above) continue; // nothing is above a cover
            var type = new PieceType { Id = "test", Symbol = 'X', Layer = layer, Hp = 3, CanMatch = true, HasColor = true, HitByMatch = flag == Cause.Match, HitByNear = flag == Cause.Near, HitByBonus = flag == Cause.Bonus, HitByAbove = flag == Cause.Above };
            var b = TestBoards.Full("RRR");
            Put(b, TestBoards.Bomb, 1, 4);
            // Off the matched cell its colour must not match anything.
            Put(b, type, r, c, r == 0 ? PieceColor.Red : PieceColor.Green);
            var hits = Run(TestBoards.Sim(b).Fire(1, 4), c == 3 ? Cfg.Bonuses.BombDelay + 0.02f : Dt).OfType<Damaged>();
            Assert.Equal(flag == cause ? [new Damaged(new(r, c), type, 2)] : [], hits);
        }
    }

    [Test]
    public void IceTakesTheMatchAndItsCandySurvives()
    {
        var b = TestBoards.Full("RRR");
        Piece ice = Put(b, TestBoards.Ice, 0, 1), candy = b[0, 1]!;
        var g = new GameSession(Cfg, TestBoards.Sim(b), TestBoards.Plain);
        g.Tick(Dt);
        Assert.Equal(20, g.Score);
        Assert.Contains(new Damaged(new(0, 1), TestBoards.Ice, 1), g.Sim.Events);
        Assert.Equal(PieceState.Idle, candy.State);
        Run(g.Sim, Cfg.Movement.DeathTime);
        Assert.Same(candy, b[0, 1]);
        Assert.Same(ice, b[new Cell(0, 1), Layer.Cover]);
        Assert.Equal(PieceState.Idle, ice.State);
    }

    [Test]
    public void BonusUnderIceDoesNotFire()
    {
        var b = TestBoards.Full("RRR");
        Put(b, TestBoards.Bomb, 0, 5);
        Put(b, TestBoards.Bomb, 0, 6);
        Put(b, TestBoards.Ice, 0, 5);
        var s = TestBoards.Sim(b);
        Assert.False(s.TryFire(new(0, 5)));
        Assert.Single(Run(s.Fire(0, 6), Cfg.Bonuses.BombDelay + 0.1f).OfType<Fired>()); // its blast hits only the ice
    }

    [Test]
    public void IceNeedsTwoMatches()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, TestBoards.Ice, 7, 1);
        var candy = b[7, 1]!;
        var s = TestBoards.Sim(b);
        Assert.Equal(0, Kills(Run(s, Cfg.Movement.DeathTime / 2), TestBoards.Ice));
        Run(s, Cfg.Movement.DeathTime);
        b[7, 0] = new Piece(TestBoards.Gem, PieceColor.Red);
        b[7, 2] = new Piece(TestBoards.Gem, PieceColor.Red);
        var events = Run(s, Dt);
        Assert.Equal(1, Kills(events, TestBoards.Ice));
        Assert.Equal(PieceState.Idle, candy.State);
        Run(s, Cfg.Movement.DeathTime + Dt);
        Assert.Null(b[new Cell(7, 1), Layer.Cover]);
        Assert.Same(candy, b[7, 1]);
    }

    [Test]
    public void AllIcedRunIsHitOncePerDeathTimeThenMatches()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        for (int c = 0; c < 3; c++) Put(b, TestBoards.Ice, 7, c);
        var s = TestBoards.Sim(b);
        var passes = new List<(float Time, int Chain)>();
        int hits = 0, broken = 0;
        for (int i = 1; passes.Count < 3 && i < 200; i++)
        {
            s.Tick(Dt);
            hits += s.Events.OfType<Damaged>().Count();
            broken += Kills(s.Events, TestBoards.Ice);
            if (s.Events.OfType<Matched>().SingleOrDefault() is { } m) passes.Add((i * Dt, m.Chain));
            else Assert.DoesNotContain(s.Events, e => e is Killed or Damaged);
        }
        Assert.Equal([1, 2, 3], passes.Select(p => p.Chain)); // cracks, breaks, then the candies match
        Assert.All(passes.Zip(passes.Skip(1)), p => Assert.InRange(p.Second.Time - p.First.Time, Cfg.Movement.DeathTime - 0.001f, Cfg.Movement.DeathTime + 2 * Dt));
        Assert.Equal((3, 3), (hits, broken));
        Assert.All(new[] { 0, 1, 2 }, c => Assert.Equal(PieceState.Dying, b[7, c]!.State));
    }

    [TestCase("RRR", "RB", "R")] // an L around the box: two matched cells touch it
    [TestCase("..R", ".BR", "RRR")]
    public void BoxIsHitOncePerMatch(params string[] rows)
    {
        var b = TestBoards.Full(rows);
        var box = Put(b, TestBoards.Box, 1, 1);
        var s = TestBoards.Sim(b);
        s.Tick(Dt);
        Assert.Equal(new Damaged(new(1, 1), TestBoards.Box, 1), Assert.Single(s.Events.OfType<Damaged>(), d => d.Cell == new Cell(1, 1)));
        Assert.Equal((1, PieceState.Idle), (box.Hp, box.State));
    }

    [Test]
    public void TwoMatchesBesideABoxBreakItAndItScores()
    {
        var b = TestBoards.Full("RRR", "", "BBB");
        Put(b, TestBoards.Box, 1, 1);
        var g = new GameSession(Cfg, TestBoards.Sim(b), TestBoards.Plain);
        g.Tick(Dt);
        Assert.Equal(1, Kills(g.Sim.Events, TestBoards.Box));
        Assert.Equal(70, g.Score);
    }

    [Test]
    public void StoneDiesOnlyToBonuses()
    {
        var plain = TestBoards.Full("RRR", "", "BBB");
        Put(plain, TestBoards.Stone, 1, 1);
        Assert.Equal(0, Kills(Run(TestBoards.Sim(plain), Cfg.Movement.DeathTime), TestBoards.Stone));

        foreach (var bonus in new[] { TestBoards.Bomb, TestBoards.LineV })
        {
            var b = TestBoards.Full("RRR");
            Put(b, bonus, 0, 1, PieceColor.Red);
            Put(b, TestBoards.Stone, 1, 1);
            Assert.Equal(1, Kills(Run(TestBoards.Sim(b).Fire(0, 1), Cfg.Bonuses.BombDelay + 0.02f), TestBoards.Stone));
        }
    }

    const float PastRow3 = 0.28f; // a destroyer from row 7 has passed row 2, and nothing falls yet

    [TestCase("box")]
    [TestCase("ice")]
    public void UpwardDestroyerHitsEachPieceOnce(string type) // it also looks at the cell behind it
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, TestBoards.LineV, 7, 1);
        var piece = Put(b, TestBoards.Types[type], 3, 1);
        Piece candy = b[3, 1]!;
        Run(TestBoards.Sim(b).Fire(7, 1), PastRow3);
        Assert.Equal(1, piece.Hp);
        Assert.Same(candy, b[3, 1]);
    }

    [Test]
    public void BreakingIceStillProtectsItsCandyFromTheSameFlight()
    {
        var b = TestBoards.Full("", "", "", "", "", "", "", "RRR");
        Put(b, TestBoards.LineV, 7, 1);
        Put(b, TestBoards.Ice, 3, 1).Hp = 1;
        Piece candy = b[3, 1]!;
        Assert.Equal(1, Kills(Run(TestBoards.Sim(b).Fire(7, 1), PastRow3), TestBoards.Ice));
        Assert.Equal(PieceState.Idle, candy.State);
    }

    [Test]
    public void JellyGoesWhenItsCandyDies()
    {
        var b = TestBoards.Full("RRR");
        Put(b, TestBoards.Bomb, 1, 3);
        Put(b, TestBoards.Jelly, 0, 0);
        Put(b, TestBoards.Jelly, 0, 2);
        Put(b, TestBoards.Ice, 0, 2); // its candy survives the match
        Put(b, TestBoards.Jelly, 1, 1);
        Put(b, TestBoards.Jelly, 4, 4);
        var s = TestBoards.Sim(b).Fire(1, 3);
        s.Tick(Dt);
        Assert.Equal([new Cell(0, 0)], JellyCells());
        var later = Run(s, Cfg.Bonuses.BombDelay + 0.02f);
        Assert.Contains(later, e => e is Killed k && k.Type == TestBoards.Jelly && k.Cell == new Cell(1, 1));
        Run(s, Cfg.Movement.DeathTime + Dt);
        Assert.Null(b[new Cell(0, 0), Layer.Bottom]);
        Assert.Null(b[new Cell(1, 1), Layer.Bottom]);
        Assert.NotNull(b[new Cell(4, 4), Layer.Bottom]);

        IEnumerable<Cell> JellyCells() => s.Events.OfType<Killed>().Where(k => k.Type == TestBoards.Jelly).Select(k => k.Cell);
    }

    [TestCase(new[] { "RRRR" }, new[] { 0 }, 0, 1, "line_v")]               // lowest-then-leftmost is iced: the next one
    [TestCase(new[] { "RRR", "R", "R" }, new[] { 0 }, 2, 0, "bomb")]        // the crossing is iced
    [TestCase(new[] { "RRRR" }, new[] { 0, 1, 2, 3 }, -1, -1, null)]        // no candy died
    public void MatchBonusGoesToADestroyedCandy(string[] rows, int[] iced, int r, int c, string? type)
    {
        var b = TestBoards.Full(rows);
        foreach (int col in iced) Put(b, TestBoards.Ice, 0, col);
        var s = TestBoards.Sim(b);
        s.Tick(Dt);
        Assert.Equal<IEnumerable<(Cell, PieceType)>>(type == null ? [] : [(new Cell(r, c), TestBoards.Types[type])], s.Events.OfType<Created>().Select(e => (e.Cell, e.Type)));
    }

    [Test]
    public void IcedCandyCannotBeSwapped()
    {
        var b = TestBoards.Full("RRG", "BBR");
        Put(b, TestBoards.Ice, 0, 2);
        Assert.False(TestBoards.Sim(b).TrySwap(new(0, 2), new(1, 2)));
        Assert.False(TestBoards.Sim(b).TrySwap(new(1, 2), new(0, 2)));
        b[new Cell(0, 2), Layer.Cover] = null;
        Assert.True(TestBoards.Sim(b).TrySwap(new(0, 2), new(1, 2)));
    }

    [Test]
    public void BoardIsNotAtRestWhileALayerDies()
    {
        var b = TestBoards.Full("RRG", "BBR");
        Put(b, TestBoards.Ice, 5, 5).State = PieceState.Dying;
        Put(b, TestBoards.Jelly, 4, 4).State = PieceState.Dying;
        var s = TestBoards.Sim(b);
        s.TryReshuffle();
        Assert.Equal(2, Run(s, Cfg.Movement.DeathTime - Dt).Concat(Run(s, 2 * Dt)).OfType<Destroyed>().Count());
        Assert.True(s.Reshuffling); // waited for them
        Assert.Null(b[new Cell(5, 5), Layer.Cover]);
        Assert.Null(b[new Cell(4, 4), Layer.Bottom]);
    }

    [Test]
    public void DestroyAllClearsEveryLayer()
    {
        var b = TestBoards.Full();
        Put(b, TestBoards.Ice, 1, 1);
        Put(b, TestBoards.Jelly, 1, 1);
        Put(b, TestBoards.Jelly, 2, 2).Hp = 5;
        Put(b, TestBoards.Box with { DropChance = 0 }, 3, 3);
        Put(b, TestBoards.Stone, 4, 4);
        var s = TestBoards.Sim(b);
        s.DestroyAll();
        s.Tick(Dt);
        Assert.Equal(64 + 3, s.Events.OfType<Killed>().Count());
        Run(s, Cfg.Movement.DeathTime + Dt);
        Assert.All(b.Cells, c => Assert.True(b[c, Layer.Cover] == null && b[c, Layer.Bottom] == null && b[c]?.Type == TestBoards.Gem));
    }
}
