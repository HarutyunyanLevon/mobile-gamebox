namespace Gamebox.Tiles.Rules.Tests;

public class DealerTests
{
    [Test]
    public void EveryDealCanBeWonInItsOwnOrder()
    {
        foreach (var make in new Func<int, float, TileLevel>[] { Table.Pyramid, Table.Hill })
            foreach (int kinds in new[] { 1, 5, 10 })
                foreach (float tangle in new[] { 0, 0.5f, 1 })
                    for (uint seed = 1; seed <= 30; seed++)
                    {
                        var t = new Table(make(kinds, tangle), seed * 7919);
                        t.Level.Validate();
                        Assert.That(t.Game.Pile.DrawOrder.GroupBy(t.Game.KindOf).Count(g => g.Count() % 3 == 0), Is.EqualTo(kinds), "kinds come in threes");
                        t.Tap(t.Solution());
                        Assert.That(t.Game.Result, Is.EqualTo(Result.Won));
                    }
    }

    // A few deals find no way to win: the level tool refuses such seeds.
    [Test]
    public void DealsWithBlockersAndCouriersCanBeWon()
    {
        int bad = 0, couriers = 0;
        for (int seed = 1; seed <= 400; seed++)
        {
            var t = new Table(Table.Blocked(Table.Hill(5 + seed % 15, seed % 5 / 4f), seed), (uint)seed * 7919);
            t.Level.Gold = seed % 2 == 0;
            int[] gold = [.. Enumerable.Range(0, t.Game.Pile.Count).Where(i => t.Game.KindOf(i) == TileLevel.GoldKind)];
            Assert.That(gold.Length, Is.EqualTo(t.Level.Gold ? 3 : 0));
            if (!t.State.Order.All(t.Game.Tap) || t.Game.Result != Result.Won) { bad++; continue; }
            couriers += t.Told(TilesEventKind.Courier).Length;
        }
        TestContext.WriteLine($"{bad} bad, {couriers} couriers");
        Assert.That(bad, Is.LessThan(8));
        Assert.That(couriers, Is.GreaterThan(100));
    }

    [Test]
    public void TheSameSeedIsTheSameGame()
    {
        var (one, two, other) = (new Table(Table.Hill(), 77), new Table(Table.Hill(), 77), new Table(Table.Hill(), 78));
        foreach (var t in new[] { one, two, other }) Assert.That(t.Game.Seed, Is.EqualTo(t.Seed));
        Assert.That(one.State.Kinds, Is.EqualTo(two.State.Kinds));
        Assert.That(one.State.Kinds, Is.Not.EqualTo(other.State.Kinds));
        foreach (var t in new[] { one, two }) { t.Tap(t.Solution()[0]); t.Game.Shuffle(); }
        Assert.That(one.Look, Is.EqualTo(two.Look));
    }

    // From all kinds of bad positions: a random player taps, takes out and then shuffles.
    [Test]
    public void AShuffledGameCanBeWon()
    {
        int refused = 0, shuffled = 0;
        for (int seed = 1; seed <= 300; seed++)
        {
            var t = new Table(Table.Pyramid(10, seed % 3 / 2f), (uint)seed * 7919);
            if (seed % 2 == 0) Table.Blocked(t.Level, seed);
            var random = new Random(seed);
            for (int i = random.Next(1, 20); i > 0 && t.Game.Result == Result.Playing; i--)
            {
                var free = Enumerable.Range(0, 30).Where(n => t.Game.PlaceOf(n) is Place.Pile or Place.Out && t.Game.IsFree(n)).ToArray();
                t.Tap(free[random.Next(free.Length)]);
                if (i % 7 == 0) t.Game.TakeOut();
            }
            if (t.Game.Result != Result.Playing) continue;
            var faces = t.State.Kinds.OrderBy(k => k).ToArray();
            string before = string.Join(",", t.State.Kinds);
            if (t.Game.Shuffle())
            {
                shuffled++;
                Assert.That(t.State.Kinds.OrderBy(k => k), Is.EqualTo(faces), "the same faces");
                if (seed % 2 == 1) Assert.That(Solver.CanWin(t.Game), Is.True, $"seed {seed}");
                t.Tap(t.State.Order);
                Assert.That(t.Game.Result, Is.EqualTo(Result.Won), $"seed {seed}");
                continue;
            }
            refused++;
            Assert.That(string.Join(",", t.State.Kinds), Is.EqualTo(before));
            if (seed % 2 == 1) Assert.That(t.TrayKinds.Distinct().Count(), Is.EqualTo(t.Game.Slots - 1), "six single tiles: nothing helps");
        }
        Assert.That((shuffled > 100, refused > 0), Is.EqualTo((true, true)), $"{shuffled} shuffled, {refused} refused");
    }

    // Without peeping a careful player wins most, and one who hardly looks loses a hard level.
    [Test]
    public void BetterRobotsWinMore()
    {
        int Wins(Robot robot) => Enumerable.Range(1, 40).AsParallel().Count(seed =>
        {
            var game = new Table(Table.Hill(), (uint)seed * 7919).Game;
            for (var random = new Random(seed); game.Result == Result.Playing;) game.Tap(robot.Choose(game, random));
            return game.Result == Result.Won;
        });
        int careless = Wins(Robot.Careless), average = Wins(Robot.Average), careful = Wins(Robot.Careful);
        TestContext.WriteLine($"of 40: {careless}, {average}, {careful}");
        Assert.That(careful, Is.GreaterThan(35));
        Assert.That(average, Is.InRange(careless + 1, careful));
    }

    [Test]
    public void ABadLevelSaysSo()
    {
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0), new(1, 0, 0), new(4, 0, 0)]), "overlap");
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0)]), "no triple");
        Assert.Throws<InvalidDataException>(() => Table.Pyramid(11).Validate(), "too many kinds");
        var level = Table.Pyramid();
        level.Seeds = [];
        Assert.Throws<InvalidDataException>(level.Validate);
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0, Blocker.Seal), new(5, 0, 0), new(8, 0, 0)]), "a seal alone");
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0, Blocker.String), new(3, 0, 0, Blocker.String), new(8, 0, 0)]), "a string between tiles that do not touch");
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0, Blocker.String), new(2, 0, 0), new(8, 0, 0)]), "a string with one end");
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0, Blocker.String), new(2, 0, 0, Blocker.String), new(4, 0, 0, Blocker.String)]), "a string with three ends");
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0, Blocker.Envelope), new(5, 0, 0), new(8, 0, 0)]), "an envelope that is open");
        Assert.Throws<InvalidDataException>(() => new Pile([new(0, 0, 0, Blocker.Envelope), new(0, 0, 1), new(8, 0, 0)]), "an envelope that nobody sees");
    }
}
