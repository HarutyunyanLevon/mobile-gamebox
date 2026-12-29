namespace Gamebox.Tiles.Rules.Tests;

public class TilesGameTests
{
    static readonly int[] Eight = [.. Enumerable.Range(0, 24).Select(i => i % 8)];

    [Test]
    public void ATileSitsBesideItsKindAndThreeClear()
    {
        var t = Table.Row(0, 1, 0, 0, 1, 2, 1, 2, 2).Tap(0, 1, 2);
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 0, 0, 1 }));
        t.Game.Events.Clear();
        t.Tap(3);
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 1 }));
        Assert.That(t.Game.Events, Is.EqualTo(new[] { new TilesEvent(TilesEventKind.Took, 3, Value: 4), new TilesEvent(TilesEventKind.Cleared, 0, 2, 3, 1) }));
        Assert.That(t.Game.Tap(3), Is.False, "it is gone");
        Assert.That(t.Game.Tap(1), Is.False, "it is in the tray");
        t.Tap(4, 5, 6, 7, 8);
        Assert.That(t.Game.Result, Is.EqualTo(Result.Won));
    }

    [Test]
    public void TheSeventhTileLosesUnlessItClears()
    {
        var t = Table.Row(Eight).Tap(0, 1, 2, 3, 4, 5);
        Assert.That(t.Game.Result, Is.EqualTo(Result.Playing));
        t.Tap(6);
        Assert.That(t.Game.Result, Is.EqualTo(Result.Lost));
        Assert.That(t.Game.Tap(7) || t.Game.Undo() || t.Game.TakeOut() || t.Game.Shuffle() || t.Game.Magnet(), Is.False, "it is over");

        t = Table.Row(Eight).Tap(0, 8, 1, 2, 3, 4, 16);
        Assert.That((t.Game.Result, t.Game.Tray.Count), Is.EqualTo((Result.Playing, 4)));
    }

    [Test]
    public void ContinueMakesRoomAlsoInASmallerTray()
    {
        var t = Table.Row(Eight).Tap(0, 1, 2, 3, 4, 5, 6);
        Assert.That(t.Game.Continue());
        Assert.That((t.Game.Result, t.Game.Tray.Count, t.Game.Out.Count), Is.EqualTo((Result.Playing, 4, 3)));
        t.Tap(t.State.Order);
        Assert.That(t.Game.Result, Is.EqualTo(Result.Won), "its new faces can be won");

        t = Table.Row(Eight).Tap(0, 1, 2, 3, 4, 5, 6);
        t.Game.Continue();
        t.Game.Lose();
        Assert.That((t.Game.Result, t.Game.CanContinue, t.Game.Continue()), Is.EqualTo((Result.Lost, false, false)), "once");

        t = Table.Row(Eight).Tap(0, 1, 2, 3, 4, 5);
        t.Cfg = new() { Slots = 3, TakeOut = 1, ContinueKeeps = 2 };
        t.Reopen();
        Assert.That(t.Game.Result, Is.EqualTo(Result.Lost));
        Assert.That(t.Game.Continue());
        Assert.That((t.Game.Result, t.Game.Tray.Count), Is.EqualTo((Result.Playing, 2)));
    }

    [Test]
    public void UndoPutsTheLastTileBackWhereItWas()
    {
        var t = Table.Row(Eight);
        Assert.That(t.Game.Undo(), Is.False);
        string start = t.Look;
        t.Tap(0, 1);
        Assert.That(t.Game.Undo() && t.Game.Undo());
        Assert.That(t.Look, Is.EqualTo(start.Replace("|0|0|0|0|", "|0|0|0|2|")), "but for the boosters used");

        t.Tap(0, 1, 2, 3);
        Assert.That(t.Game.TakeOut());
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 3 }));
        Assert.That(t.Game.Out, Is.EqualTo(new[] { 0, 1, 2 }));
        t.Tap(1);
        Assert.That(t.Game.Undo());
        Assert.That(t.Game.PlaceOf(1), Is.EqualTo(Place.Out));
        Assert.That(t.Game.Undo());
        Assert.That(t.Game.PlaceOf(3), Is.EqualTo(Place.Pile));
        Assert.That(t.Game.Undo(), Is.False, "tiles that were taken out stay out");
    }

    [Test]
    public void UndoSkipsWhatIsCleared()
    {
        var t = Table.Row(0, 1, 0, 0, 1, 1).Tap(1, 0, 2, 3);
        Assert.That(t.Game.Undo());
        Assert.That(t.Game.PlaceOf(1), Is.EqualTo(Place.Pile));
        Assert.That((t.Game.Tray.Count, t.Game.Left), Is.EqualTo((0, 3)));
    }

    [Test]
    public void ACoveredTileIsRefusedUntilItIsFree()
    {
        var t = new Table(Table.Pyramid());
        int top = t.Game.Pile.DrawOrder[^1];
        int under = Enumerable.Range(0, 30).First(i => t.Game.Pile.CoveredBy(i).Has(top) && t.Game.Pile.Spots[i].Layer == 2);
        Assert.That(Enumerable.Range(0, 30).Count(t.Game.IsFree), Is.EqualTo(1));
        Assert.That(t.Game.Tap(under), Is.False);
        Assert.That(t.Game.Events, Is.EqualTo(new[] { new TilesEvent(TilesEventKind.Refused, under), new TilesEvent(TilesEventKind.Holds, top, under) }));
        t.Tap(top);
        Assert.That(t.Game.IsFree(under));
        t.Game.Undo();
        Assert.That(t.Game.IsFree(under), Is.False);
    }

    [Test]
    public void AFingerBesideAFreeTileStillTakesIt()
    {
        var t = new Table(Table.Pyramid()); // the top one is at 3..5
        int top = t.Game.Pile.DrawOrder[^1];
        Assert.That(t.Game.TileAt(4, 4, 0), Is.EqualTo(top));
        Assert.That(t.Game.TileAt(5.2f, 4, 0.3f), Is.EqualTo(top), "over a covered one");
        int covered = t.Game.TileAt(5.2f, 4, 0.1f);
        Assert.That(covered, Is.GreaterThanOrEqualTo(0).And.Not.EqualTo(top));
        Assert.That(t.Game.Pile.Spots[covered].Layer, Is.EqualTo(2), "the highest one there");
        Assert.That(t.Game.TileAt(-1, -1, 0.3f), Is.EqualTo(-1));
        t.Tap(top);
        Assert.That(t.Game.TileAt(4, 4, 0), Is.Not.EqualTo(top));
        t.Game.TakeOut();
        Assert.That(t.Game.TileAt(4, 4, 0, default(Bits).With(top)), Is.EqualTo(top), "beside the pile, but still seen in it");
        var row = Table.Row(0, 0, 0);
        Assert.That(row.Game.TileAt(2.1f, 1, 0.5f), Is.EqualTo(1), "the one that is hit goes before its neighbour");
    }

    [Test]
    public void TheMagnetClearsATripleFromAnywhere()
    {
        var t = new Table(Table.Pyramid());
        Assert.That(t.Game.Magnet());
        Assert.That((t.Game.Left, t.Game.Tray.Count), Is.EqualTo((27, 0)));
        t = Table.Row(Eight).Tap(0, 1, 9, 2);
        Assert.That(t.Game.Magnet());
        Assert.That(t.TrayKinds, Is.EqualTo(new[] { 0, 2 }), "what it holds most of");
    }

    [Test]
    public void ASavedGameGoesOnTheSame()
    {
        var (one, two) = (new Table(Table.Blocked(Table.Hill(), 3)), new Table(Table.Blocked(Table.Hill(), 3)));
        one.Level.Gold = two.Level.Gold = true;
        var random = new Random(5);
        for (int step = 0; one.Game.Result == Result.Playing; step++)
        {
            foreach (var t in new[] { one, two })
                if (step % 9 == 4) t.Game.Undo();
                else if (step % 13 == 6) t.Game.Shuffle();
                else if (step == 10) t.Game.TakeOut();
            int tile = Robot.Careful.Choose(one.Game, random);
            one.Tap(tile);
            two.Tap(tile);
            two.Reopen();
            Assert.That(two.Look, Is.EqualTo(one.Look), $"step {step}");
        }
    }

    [Test]
    public void AnotherLayoutStartsAnew()
    {
        var t = new Table(Table.Pyramid());
        t.Tap(t.Solution()[0]);
        int changes = t.Changes;
        t.Reopen();
        Assert.That((t.Game.Left, t.Changes), Is.EqualTo((29, changes)));
        t.Level.Spots[0].X -= 1;
        t.Reopen();
        Assert.That((t.Game.Left, t.Game.Tray.Count), Is.EqualTo((30, 0)));
    }

    [Test]
    public void CheatsReachBothEnds()
    {
        var t = new Table(Table.Hill());
        t.Game.Lose();
        Assert.That(t.Game.Result, Is.EqualTo(Result.Lost));
        t.Game.Continue();
        t.Game.Win();
        Assert.That(t.Game.Result, Is.EqualTo(Result.Won));
    }

    [Test]
    public void AFrameMakesNoGarbage()
    {
        var game = new Table(Table.Blocked(Table.Hill(), 3)).Game;
        int Frame()
        {
            int n = 0;
            for (int i = 0; i < game.Pile.Count; i++) if (game.IsFree(i) || game.IsClosed(i) || game.IsWet(i) || game.OpensSeal(i) || game.BlockerOn(i) == Blocker.Seal) n += game.PictureOf(i);
            return n + game.TileAt(5, 5, 0.3f) + (int)game.Result + game.Express + game.Stars;
        }
        Frame();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) Frame();
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }
}
