namespace Gamebox.Tiles.Rules.Tests;

// The examples of the design, docs/gamedev/games/tiles.md, section 2.
public class BlockerTests
{
    const int Gold = TileLevel.GoldKind;

    static TileSpot[] Tied(int layer = 0) => [new(0, 0, layer, Blocker.String, 1), new(2, 0, layer, Blocker.String, 1)];

    // --- wax seal

    // The seal lies on 0 between the tulip 1 and the key 2.
    static Table Sealed() => Table.Apart([new(2, 0, 0, Blocker.Seal), new(0, 0, 0), new(4, 1, 3)], 5, 0, 1, 0, 0, 5, 5, 1, 1, 2, 2, 2);

    [Test]
    public void ASealBreaksWhenATileBesideItClears()
    {
        var t = Sealed();
        Assert.That(t.Game.OpensSeal(1) && t.Game.OpensSeal(2), "on another layer too");
        Assert.That(t.Game.OpensSeal(3), Is.False);
        Assert.That(t.Game.Tap(0), Is.False);
        Assert.That(t.Game.Events, Is.EqualTo(new TilesEvent[] { new(TilesEventKind.Refused, 0, Value: (int)Blocker.Seal), new(TilesEventKind.Holds, 1, 0), new(TilesEventKind.Holds, 2, 0) }));
        t.Tap(9, 10, 11);
        Assert.That(t.Game.IsFree(0), Is.False, "a clear from elsewhere");
        t.Tap(1, 3);
        Assert.That(t.Game.IsFree(0), Is.False, "it only waits on the shelf");
        t.Game.Events.Clear();
        t.Tap(4);
        Assert.That(t.Game.IsFree(0), "the key is still there");
        Assert.That(t.Told(TilesEventKind.SealBroken), Is.EqualTo(new[] { new TilesEvent(TilesEventKind.SealBroken, 0, 1) }));
        Assert.That(t.Game.OpensSeal(2), Is.False, "no wax without a seal");
        t.Reopen();
        t.Tap(0);
    }

    [Test]
    public void ASealBreaksWithNeighboursOnTheShelfAndCanBeCovered()
    {
        var t = Sealed().Tap(1, 2, 7, 8);
        Assert.That(t.Game.IsFree(0));

        t = Table.Apart([new(2, 0, 0, Blocker.Seal), new(0, 0, 0), new(3, 0, 1)], 5, 0, 1, 0, 0, 5, 5, 1, 1).Tap(1, 3, 4);
        Assert.That((t.Game.BlockerOn(0), t.Game.IsFree(0)), Is.EqualTo((Blocker.None, false)), "broken, but covered");
        t.Tap(2, 0);
    }

    // --- string

    [Test]
    public void AStringTakesBothAndLosesOnlyAfterBoth()
    {
        // one slot left: AA BB C D
        int[] shelf = [0, 0, 1, 1, 2, 3], rest = [0, 1, 2, 2, 3, 3, 4, 4, 5, 5];
        Table Try(int first, int second, int[] tray, int tapped)
        {
            var t = Table.Apart(Tied(), [first, second, .. tray, .. rest]).Tap(Enumerable.Range(2, tray.Length).ToArray());
            Assert.That(t.Game.Tray.Count, Is.EqualTo(6));
            t.Game.Events.Clear();
            return t.Tap(tapped);
        }
        foreach (int tapped in new[] { 0, 1 })
        {
            var t = Try(0, 4, shelf, tapped);
            Assert.That((t.Game.Result, t.Game.Tray.Count), Is.EqualTo((Result.Playing, 5)), "A + E and E + A");
            Assert.That(t.Told(TilesEventKind.StringCut).Single(), Is.EqualTo(new TilesEvent(TilesEventKind.StringCut, tapped, 1 - tapped)));
            Assert.That(t.Told(TilesEventKind.Took).Select(e => e.Tile), Is.EqualTo(new[] { tapped, 1 - tapped }), "the tapped one first");
            Assert.That(t.Game.Taps, Is.EqualTo(7), "one tap");
        }
        var lost = Try(4, 5, shelf, 0);
        Assert.That((lost.Game.Result, lost.Game.Tray.Count), Is.EqualTo((Result.Lost, 8)));
        Assert.That(lost.Game.Continue());
        Assert.That(lost.Game.Tray.Count, Is.EqualTo(5), "8 - 3");
        var alive = Try(0, 0, [0, 1, 1, 2, 3, 4], 0);
        Assert.That((alive.Game.Result, alive.Game.Tray.Count), Is.EqualTo((Result.Playing, 5)), "A + A");
    }

    [Test]
    public void AStringNeedsBothEndsUncovered()
    {
        var t = Table.Apart([.. Tied(), new(3, 0, 1)], 0, 1, 2, 0, 0, 1, 1, 2, 2);
        Assert.That(t.Game.Tap(0), Is.False);
        Assert.That(t.Told(TilesEventKind.Holds).Single(), Is.EqualTo(new TilesEvent(TilesEventKind.Holds, 1, 0)));
        t.Tap(2, 0);
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 2, 0, 1 }));
    }

    [Test]
    public void UndoGivesBackAWholeTap()
    {
        var t = Table.Apart(Tied(), 0, 1, 0, 0, 1, 1).Tap(0);
        Assert.That(t.Game.Undo());
        Assert.That((t.Game.Tray.Count, t.Game.Left, t.Game.BlockerOn(1)), Is.EqualTo((0, 6, Blocker.String)));

        // one half has cleared: the other goes back alone and is a normal tile
        t.Tap(2, 3, 0);
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 1 }));
        Assert.That(t.Game.Undo());
        Assert.That((t.Game.PlaceOf(1), t.Game.BlockerOn(1)), Is.EqualTo((Place.Pile, Blocker.None)));
        t.Tap(1, 4, 5);
        Assert.That(t.Game.Result, Is.EqualTo(Result.Won));
    }

    [Test]
    public void AMagnetCutsAString()
    {
        var t = Table.Apart([.. Tied(), new(3, 0, 1)], 0, 1, 2, 0, 0, 1, 1, 2, 2).Tap(3);
        t.Game.Events.Clear();
        t.Game.Magnet();
        Assert.That(t.Told(TilesEventKind.StringCut).Single(), Is.EqualTo(new TilesEvent(TilesEventKind.StringCut, 0, 1)));
        Assert.That((t.Game.PlaceOf(0), t.Game.BlockerOn(1)), Is.EqualTo((Place.Gone, Blocker.None)));
        t.Tap(2, 1);
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 2, 1 }));
    }

    // --- envelope

    [Test]
    public void AnEnvelopeOpensWhenNothingCoversIt()
    {
        var t = Table.Apart([new(0, 0, 0, Blocker.Envelope), new(1, 0, 1)], 0, 1, 0, 0, 1, 1);
        Assert.That((t.Game.IsClosed(0), t.Game.IsSeen(0)), Is.EqualTo((true, false)), "half of it shows, but not its face");
        t.Tap(1);
        Assert.That((t.Game.IsClosed(0), t.Game.IsSeen(0), t.Game.IsFree(0)), Is.EqualTo((false, true, true)));
        Assert.That(t.Told(TilesEventKind.EnvelopeOpened).Single().Tile, Is.Zero);
        t.Game.Events.Clear();
        t.Game.Undo();
        Assert.That(t.Game.IsClosed(0), "covered again");
        Assert.That(t.Told(TilesEventKind.EnvelopeClosed).Single().Tile, Is.Zero);
        t.Tap(2);
        t.Game.Events.Clear();
        t.Game.Magnet();
        Assert.That(t.Told(TilesEventKind.EnvelopeOpened).Single().Tile, Is.Zero, "a magnet opens it in flight");
    }

    [Test]
    public void ARobotDoesNotSeeIntoAnEnvelope()
    {
        // two of a kind on the shelf, and the third in an envelope: the careful robot can't know, and takes its time
        int Choice(int inside) => Robot.Careful.Choose(Table.Apart([new(0, 0, 0, Blocker.Envelope), new(1, 0, 1), new(6, 0, 0)], inside, 1, 2, 0, 0, 1, 1, 2, 2).Tap(3, 4).Game, new(1));
        Assert.That(Choice(0), Is.EqualTo(Choice(3)));
    }

    // --- wet ink

    static Table Inked(bool wet = true) => Table.Apart([new(0, 0, 0, Blocker.Ink, wet: wet), new(0, 4, 0, Blocker.Ink, wet: !wet), new(1, 4, 1)], 0, 1, 2, 0, 0, 1, 1, 2, 2);

    [Test]
    public void EveryTapTurnsAllInk()
    {
        var t = Inked();
        Assert.That((t.Game.IsWet(0), t.Game.IsWet(1)), Is.EqualTo((true, false)));
        Assert.That(t.Game.Tap(0), Is.False);
        Assert.That((t.Game.IsWet(0), t.Told(TilesEventKind.Refused).Single().Value), Is.EqualTo((true, (int)Blocker.Ink)), "a refused tap turns nothing");
        t.Tap(3);
        Assert.That((t.Game.IsWet(0), t.Game.IsWet(1)), Is.EqualTo((false, true)), "covered ones too");
        Assert.That((t.Told(TilesEventKind.InkDried).Single().Tile, t.Told(TilesEventKind.InkWetted).Single().Tile), Is.EqualTo((0, 1)));
        t.Game.TakeOut();
        t.Game.Shuffle();
        t.Game.Magnet();
        Assert.That(t.Game.IsWet(0), Is.False, "boosters turn nothing");
        t.Tap(t.Game.Out.Count > 0 ? t.Game.Out[0] : Enumerable.Range(1, 8).First(t.Game.IsFree));
        Assert.That(t.Game.PlaceOf(0) == Place.Gone || t.Game.IsWet(0), "a tap beside the pile does");
    }

    [Test]
    public void UndoTurnsInkBackOnce()
    {
        var t = Inked().Tap(3, 0);
        Assert.That(t.Game.Undo());
        Assert.That((t.Game.IsWet(0), t.Game.IsFree(0)), Is.EqualTo((false, true)), "dry, as it was");

        // three taps of a clear come in between: it comes back wet
        t = Inked().Tap(3, 0, 2, 7, 8);
        Assert.That(t.Game.Undo());
        Assert.That((t.Game.PlaceOf(0), t.Game.IsWet(0)), Is.EqualTo((Place.Pile, true)));
        t.Tap(4);
        Assert.That(t.Game.IsFree(0), "one more tap dries it");
    }

    // --- the way out

    [Test]
    public void WhenNothingIsFreeTheBlockersComeOff()
    {
        var t = Table.Apart([new(0, 0, 0, Blocker.Ink, wet: false), new(6, 0, 0, Blocker.Seal), new(8, 0, 0, Blocker.Ink, wet: false)], 0, 0, 0);
        Assert.That(t.Told(TilesEventKind.WayOut), Is.Empty);
        t.Tap(0);
        Assert.That(t.Told(TilesEventKind.WayOut).Length, Is.EqualTo(1), "wet, and sealed by a wet one");
        Assert.That(t.Game.IsFree(1) && t.Game.IsFree(2));
        t.Reopen();
        Assert.That(t.Game.IsFree(1) && t.Game.IsFree(2), "for good");
        t.Tap(1, 2);
        Assert.That(t.Game.Result, Is.EqualTo(Result.Won));
    }

    // --- gold and couriers

    // Shelf: rose rose | key | bee, and a free bee in the pile. Covered: more of each than the shelf lacks.
    [Test]
    public void CouriersBringWhatTheShelfLacks()
    {
        const int rose = 0, key = 1, bee = 2, cover = 3;
        TileSpot[] pile = [new(0, 0, 0), new(4, 0, 0, Blocker.Envelope), new(8, 0, 0), new(1, 0, 1), new(5, 0, 1), new(9, 0, 1), new(20, 0, 0), new(21, 0, 1), new(24, 0, 0), new(25, 0, 1)];
        var t = Table.Apart(pile, rose, key, key, cover, cover, cover, bee, 4, rose, 4, rose, rose, key, bee, bee, Gold, Gold, Gold, 4, 4, 4).Tap(10, 11, 12, 13, 15, 16);
        t.Game.Events.Clear();
        t.Tap(17);
        Assert.That(t.Told(TilesEventKind.Courier).Select(e => (e.Tile, e.Value)), Is.EqualTo(new[] { (0, 0), (1, 1), (2, 2) }));
        Assert.That(t.Game.Out, Is.EqualTo(new[] { 0, 1, 2 }), "beside the pile, never on the shelf");
        Assert.That(t.Told(TilesEventKind.EnvelopeOpened).Single().Tile, Is.EqualTo(1));
        Assert.That((t.Game.Left, t.Game.Tray.Count), Is.EqualTo((14, 4)));
        t.Tap(0, 2, 1, 14, 7, 6);
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void CouriersWithAnEmptyShelfBringOneKind()
    {
        // 0 is the highest covered one without a blocker; 1 and 2 are of its kind, 3 is higher but sealed
        TileSpot[] pile = [new(0, 0, 1), new(4, 0, 0), new(8, 0, 0), new(12, 0, 2, Blocker.Seal), new(1, 0, 2), new(5, 0, 1), new(9, 0, 1), new(11, 0, 3), new(14, 0, 2), new(18, 0, 0), new(19, 0, 1)];
        int[] kinds = [0, 0, 0, 1, 2, 2, 2, 1, 1, 0, 2, Gold, Gold, Gold];
        var t = Table.Apart(pile, [.. kinds, 3]).Tap(11, 12, 13);
        Assert.That(t.Told(TilesEventKind.Courier).Select(e => e.Tile), Is.EqualTo(new[] { 0, 1, 2 }));

        // and two when one of them is free already
        pile[2] = new(30, 0, 0);
        t = Table.Apart(pile, [.. kinds, 3]).Tap(11, 12, 13);
        Assert.That(t.Told(TilesEventKind.Courier).Select(e => e.Tile), Is.EqualTo(new[] { 0, 1 }), "9 stays");
    }

    // --- Express and score

    [Test]
    public void ClearsCloseTogetherAreExpress()
    {
        // clears at taps 5, 7, 8, 12, 14
        var t = Table.Row(0, 1, 1, 2, 0, 0, 3, 1, 2, 2, 3, 4, 5, 4, 5, 4, 5, 3).Tap(0, 1, 2, 4, 5);
        Assert.That((t.Game.Score, t.Game.Express), Is.EqualTo((100, 1)));
        t.Tap(3, 7);
        Assert.That((t.Game.Score, t.Game.Express), Is.EqualTo((300, 2)));
        t = Table.Row(0, 0, 1, 1, 0, 2, 1, 2, 2, 3, 3, 4, 4, 5, 5, 3, 4, 5);
        t.Tap(2, 3, 0, 1, 4).Tap(5, 6); // 5 and 7
        t.Tap(7); // 8: a second of its kind
        Assert.That(t.Game.Score, Is.EqualTo(300));
        t.Tap(8); // 9
        Assert.That(t.Game.Score, Is.EqualTo(600));
        t.Tap(9, 10, 11);
        Assert.That(t.Game.Express, Is.Zero, "three taps later the next one starts again");
        t.Tap(15);
        Assert.That(t.Game.Score, Is.EqualTo(700));
        t.Tap(12, 16);
        Assert.That((t.Game.Score, t.Game.Express), Is.EqualTo((900, 2)));
    }

    [Test]
    public void PointsStopAtFiveAndTheMagnetKeepsExpress()
    {
        var t = Table.Row([.. Enumerable.Range(0, 24).Select(i => i / 3)]);
        t.State.Express = 6;
        t.Tap(0, 1);
        t.Game.Magnet();
        Assert.That((t.Game.Score, t.Game.Express), Is.EqualTo((100, 0)));
        t.State.SinceClear = 0;
        t.Game.Magnet();
        Assert.That((t.Game.Score, t.Game.Express), Is.EqualTo((200, 6)));
        t.Tap(6, 9);
        t.Game.Undo();
        Assert.That(t.State.SinceClear, Is.EqualTo(1), "undo takes one tap off the window");
        t.State.SinceClear = 0;
        t.Tap(7, 8);
        Assert.That((t.Game.Score, t.Game.Express), Is.EqualTo((700, 7)), "at most x5");
        Assert.That(new TileLevel { TwoStars = 700, ThreeStars = 800 }.StarsFor(t.Game.Score), Is.EqualTo(2));
    }

    // --- everything at once

    [Test]
    public void ARandomPlayerIsNeverStuck()
    {
        int wayOut = 0, won = 0, unhelped = 0;
        for (int seed = 1; seed <= 200; seed++)
        {
            var level = Table.Blocked(seed % 3 == 0 ? Table.Pyramid(4) : Table.Hill(5 + seed % 15), seed);
            level.Gold = seed % 2 == 0;
            var t = new Table(level, (uint)seed * 7919);
            var random = new Random(seed);
            for (int step = 0; step < 400 && t.Game.Result != Result.Won; step++)
            {
                var game = t.Game;
                int n = game.Pile.Count;
                if (game.Result == Result.Lost)
                {
                    int faces = Shuffles(t);
                    if (!game.Continue()) break;
                    if (Shuffles(t) == faces) unhelped++;
                    Assert.That((game.Result, game.Tray.Count), Is.EqualTo((Result.Playing, Math.Min(game.Tray.Count, 5))));
                }
                var free = Enumerable.Range(0, n).Where(game.IsFree).ToArray();
                Assert.That(free, Is.Not.Empty, $"seed {seed}, step {step}");
                switch (random.Next(14))
                {
                    case 0: game.Undo(); break;
                    case 1: game.Magnet(); break;
                    case 2: game.TakeOut(); break;
                    case 3: game.Shuffle(); break;
                    case 4: Assert.That(Enumerable.Range(0, n).Where(i => !game.IsFree(i)).All(i => !game.Tap(i))); break;
                    default: Assert.That(game.Tap(free[random.Next(free.Length)])); break;
                }
                wayOut += t.Told(TilesEventKind.WayOut).Length;
                game.Events.Clear();
                Check(t);
                if (step % 5 != 0) continue;
                string look = t.Look;
                t.Reopen();
                Assert.That(t.Look, Is.EqualTo(look), $"seed {seed}, step {step}");
            }
            if (t.Game.Result == Result.Won) won++;
        }
        TestContext.WriteLine($"{wayOut} ways out, {won} won, {unhelped} continues without new faces");
        Assert.That((wayOut > 10, won > 40, unhelped), Is.EqualTo((true, true, 0)));
    }

    static int Shuffles(Table t) => t.Told(TilesEventKind.Shuffled).Length;

    static void Check(Table t)
    {
        var (game, s) = (t.Game, t.State);
        int[] all = [.. Enumerable.Range(0, game.Pile.Count)];
        Assert.That(all.Where(i => s.Places[i] == Place.Tray), Is.EquivalentTo(s.Tray));
        Assert.That(all.Where(i => s.Places[i] == Place.Out), Is.EquivalentTo(s.Out));
        Assert.That(game.Left, Is.EqualTo(all.Count(i => s.Places[i] is Place.Pile or Place.Out)));
        Assert.That(game.ToDeliver, Is.EqualTo(all.Count(i => s.Places[i] != Place.Gone)));
        Assert.That(all.GroupBy(game.KindOf).All(g => g.Count() % 3 == 0), "kinds come in threes");
        Assert.That(all.Where(i => s.Places[i] == Place.Gone).GroupBy(game.KindOf).All(g => g.Count() % 3 == 0), "and go in threes");
        Assert.That(s.Tray.GroupBy(game.KindOf).All(g => g.Count() < 3 && s.Tray.FindLastIndex(i => game.KindOf(i) == g.Key) - s.Tray.FindIndex(i => game.KindOf(i) == g.Key) == g.Count() - 1), "side by side");
        Assert.That(s.Takes.Select(x => x.Tile), Is.SubsetOf(s.Tray));
        Assert.That(s.Takes.All(x => x.Tap <= s.Taps) && s.Takes.Zip(s.Takes.Skip(1), (a, b) => a.Tap <= b.Tap).All(ok => ok), "in order");
        Assert.That(s.Opened, Is.Unique);
        Assert.That(all.Where(i => game.IsWet(i) || game.IsClosed(i)).Any(game.IsFree), Is.False);
    }
}
