namespace Gamebox.Hidden.Rules.Tests;

public class VisitTests
{
    Station _s = null!;
    HiddenGame Game => _s.Game;

    [SetUp] public void Open() => _s = new Station();

    [Test]
    public void TheWorkedExampleOfTheDesign()
    {
        Game.Start(Station.Office);
        int[] seconds = [4, 6, 5, 13, 7, 8, 24, 5, 9, 22, 6, 11], sums = [100, 300, 600, 900, 1300, 1800, 1900, 2400, 2900, 3300, 3800, 4300], combos = [1, 2, 3, 3, 4, 5, 4, 5, 5, 4, 5, 5];
        for (int i = 0; i < 12; i++)
        {
            var wish = _s.Shown[0];
            if (i == 6)
            {
                _s.Wait(18);
                Game.Sniff();
                wish = Game.WishAt(_s.Events<Hinted>().Single().Hint.Slot)!;
                _s.Wait(6);
            }
            else _s.Wait(seconds[i]);
            _s.Find(wish);
            Assert.That((_s.Visit.Points, _s.Visit.Combo), Is.EqualTo((sums[i], combos[i])), $"find {i + 1}");
        }
        var end = _s.Events<VisitFinished>().Single();
        Assert.That((end.Stars, end.Coins, end.Double, _s.Coins), Is.EqualTo((2, 50, true, 250)));
        Assert.That(end.Visit.Seconds, Is.EqualTo(120).Within(0.1));
    }

    [Test]
    public void TheMostIsFiveThousandPoints()
    {
        Assert.That(_s.PlayVisit().Points, Is.EqualTo(5000));
        Assert.That(_s.Events<VisitFinished>().Single().Stars, Is.EqualTo(3));
    }

    [TestCase(2999, 1), TestCase(3000, 2), TestCase(4499, 2), TestCase(4500, 3)]
    public void StarsComeFromPoints(int points, int stars) => Assert.That(_s.Cfg.StarsFor(points), Is.EqualTo(stars));

    [Test]
    public void TheComboFallsOneStepEachTenSeconds()
    {
        _s.WithWishes("t0", "t3", "t6", "t9");
        foreach (string t in new[] { "t0", "t3", "t6" }) _s.Tap(t);
        _s.Wait(9.9);
        Assert.That(_s.Visit.Combo, Is.EqualTo(3));
        Assert.That(Game.ComboBar, Is.EqualTo(0.01f).Within(0.006f));
        _s.Wait(0.2);
        Assert.That(_s.Visit.Combo, Is.EqualTo(2));
        Game.Tick(60);
        Assert.That((_s.Visit.Combo, Game.ComboBar), Is.EqualTo((0, 0f)));
    }

    [Test]
    public void TheNextWishComesIntoTheSameSlotAndTheOthersStay()
    {
        Game.Start(Station.Office);
        var before = _s.Shown;
        Assert.That(before.Length, Is.EqualTo(4));
        _s.Find(before[2]);
        _s.Wait(0.5);
        Assert.That(Game.WishAt(2), Is.Null);
        _s.Wait(0.15);
        Assert.That(Game.WishAt(2), Is.SameAs(_s.Visit.Wishes[4]));
        foreach (int i in new[] { 0, 1, 3 }) Assert.That(Game.WishAt(i), Is.SameAs(before[i]));
    }

    [Test]
    public void ThreePassengersWithFourThingsLeaveWhenTheyHaveAll()
    {
        var visit = _s.PlayVisit();
        Assert.That(visit.Passengers.Distinct().Count(), Is.EqualTo(3));
        Assert.That(visit.Wishes.GroupBy(w => w.Owner).Select(g => g.Count()), Is.EqualTo(new[] { 4, 4, 4 }));
        Assert.That(_s.Events<PassengerDone>().Select(p => p.Name), Is.EquivalentTo(visit.Passengers));
        var last = Game.Events.Skip(Game.Events.FindLastIndex(e => e is Found)).Select(e => e.GetType()).Where(t => t != typeof(ComboChanged));
        Assert.That(last, Is.EqualTo(new[] { typeof(Found), typeof(PassengerDone), typeof(VisitFinished), typeof(RankUp) }));
    }

    [Test]
    public void TheMixOfDifficultiesWithEasyWishesAtBothEnds([Values(1, 3)] int rank)
    {
        _s.WithRank(rank);
        for (uint seed = 1; seed < 200; seed++)
        {
            Game.StartAs(Station.Office, WishKind.Pictures, "A", false, seed);
            var levels = _s.Visit.Wishes.Select(w => _s.Cfg.DifficultyOf(_s.LayerOf(w.Thing))).ToArray();
            int[] counts = [levels.Count(l => l == Difficulty.Easy), levels.Count(l => l == Difficulty.Middle), levels.Count(l => l == Difficulty.Hard)];
            Assert.That(counts, Is.EqualTo(rank == 1 ? new[] { 5, 5, 2 } : new[] { 4, 5, 3 }));
            Assert.That(levels.Take(2).Concat(levels.TakeLast(2)), Is.All.EqualTo(Difficulty.Easy));
            Assert.That(levels.Take(4), Has.None.EqualTo(Difficulty.Hard), "the first find comes soon");
        }
    }

    [Test]
    public void TooFewOfOneDifficultyAreFilledUp()
    {
        foreach (var l in _s.Scenes[0].layers.Where(l => l.thing is not ("t0" or "t3"))) l.dp = Math.Min(l.dp, 25);
        Game.Start(Station.Office);
        Assert.That(_s.Visit.Wishes.Count, Is.EqualTo(12));
        Assert.That(_s.Visit.Wishes.TakeLast(2).Select(w => w.Thing), Is.EquivalentTo(new[] { "t0", "t3" }), "the end matters more than the start");
    }

    [Test]
    public void NoThingAnswersTwoWishes([Values] WishKind kind)
    {
        _s.WithRank(4);
        for (uint seed = 1; seed < 100; seed++)
        {
            Game.StartAs(Station.Office, kind, seed: seed);
            Assert.That(_s.Visit.Wishes.Count, Is.EqualTo(12));
            var things = _s.Visit.Wishes.Select(w => _s.Scenes[0].ThingOf(w.Thing)!).ToArray();
            Assert.That(things.Select(t => kind is WishKind.Words or WishKind.Outlines ? t.title : t.name), Is.Unique);
        }
    }

    [Test]
    public void AThingIsNotAskedForTwiceInARow()
    {
        for (int i = 0; i < 20; i++)
        {
            var last = Game.Visit?.Wishes.Select(w => w.Thing).ToList() ?? [];
            Game.StartAs(Station.Office, WishKind.Pictures, "A", false);
            // 10 easy and more middle things for 5 of each: enough others. (Hard ones too.)
            Assert.That(_s.Visit.Wishes.Select(w => w.Thing).Intersect(last), Is.Empty);
            Game.FinishNow();
        }
    }

    [Test]
    public void WhatIsTooHardClosedOrNotRepairedIsNotAskedFor()
    {
        foreach (var l in _s.Scenes[0].layers.Where(l => l.thing == "t0")) l.dp = 5;
        var asked = new HashSet<string>();
        void Ask() { for (uint seed = 1; seed < 200; seed++) { Game.StartAs(Station.Office, WishKind.Pictures, "A", false, seed); asked.UnionWith(_s.Visit.Wishes.Select(w => w.Thing)); } }
        Ask();
        Assert.That(asked, Has.Count.EqualTo(36 - 4));
        Assert.That(asked.Intersect(new[] { "t0", "t32", "t33", "t35", "fish" }), Is.Empty);
        _s.WithRank(2);
        Game.RepairFree(Station.Office);
        Ask();
        Assert.That(asked, Has.Count.EqualTo(35));
    }

    [Test]
    public void TheSameSeedBringsTheSameVisit()
    {
        Game.Start(Station.Office);
        string Look() => string.Join(",", _s.Visit.Wishes.Select(w => w.Thing).Concat(_s.Visit.Passengers));
        string first = Look();
        Game.StartAs(Station.Office, seed: _s.Visit.Seed + 1);
        Assert.That(Look(), Is.Not.EqualTo(first));
        Game.StartAs(Station.Office, seed: _s.Visit.Seed - 1);
        Assert.That(Look(), Is.EqualTo(first));
    }

    [Test]
    public void SavingInTheMiddleOfAVisit()
    {
        _s.WithRank(2);
        Game.StartAs(Station.Office, WishKind.Words, "B", false);
        Game.OpenParts();
        for (int i = 0; i < 3; i++) { _s.Wait(2); _s.Find(_s.Shown[1]); }
        Game.Sniff();
        _s.Wait(8);
        var before = _s.Visit;
        var shown = _s.Shown.Select(w => (w.Slot, w.Thing, w.Owner, w.Help)).ToArray();
        _s.Reopen();
        Assert.That(Game.Visit, Is.Null);
        Assert.That(Game.Saved!.Finds, Is.EqualTo(3));
        Assert.That(Game.Start(Station.Office));
        var v = _s.Visit;
        Assert.That(v, Is.Not.SameAs(before));
        Assert.That((v.Kind, v.Arrangement, v.Points, v.Combo, Game.Sniffs, v.Seed, v.Random), Is.EqualTo((WishKind.Words, "B", 600, 3, 1, before.Seed, before.Random)));
        Assert.That(v.Open, Is.EqualTo(before.Open));
        Assert.That(v.Found, Is.EqualTo(before.Found));
        Assert.That(v.Passengers, Is.EqualTo(before.Passengers));
        Assert.That(_s.Shown.Select(w => (w.Slot, w.Thing, w.Owner, w.Help)), Is.EqualTo(shown));
        Assert.That(_s.Events<WishShown>().Length, Is.EqualTo(shown.Length));
        Assert.That(Game.ComboBar, Is.EqualTo(1), "it starts full");
        while (Game.IsPlaying) { _s.Wait(1); _s.Find(_s.Shown[0]); }
        Assert.That(_s.Visit.Wishes, Has.All.Matches<Wish>(w => w.Found));
        _s.Reopen();
        Assert.That((Game.Saved, Game.StarsOf(Station.Office)), Is.EqualTo(((Visit?)null, 6)));
    }

    [Test]
    public void AFinishedVisitIsPaidBeforeAnyoneReadsTheEvents()
    {
        Game.Start(Station.Office);
        Game.FinishNow();
        int coins = _s.Coins;
        _s.Reopen();
        Assert.That(Game.Saved, Is.Null);
        Game.Start(Station.Office);
        Assert.That((_s.Coins, _s.Visit.Finds), Is.EqualTo((coins, 0)));
    }

    [Test]
    public void ASavedVisitWhoseThingsMovedBeginsAgain()
    {
        Game.Start(Station.Office);
        _s.Find(_s.Shown[0]);
        _s.Scenes[0].layers.First(l => l.file == "B_t4").x += 1;
        _s.Reopen();
        Assert.That(Game.Saved, Is.Not.Null, "another arrangement");
        _s.Scenes[0].layers.First(l => l.file == "A_t4").x += 1;
        _s.Reopen();
        Assert.That(Game.Saved, Is.Null);
        Game.Start(Station.Office);
        Assert.That((_s.Visit.Finds, _s.Visit.Points, _s.Visit.Arrangement, _s.Coins), Is.EqualTo((0, 0, "A", 200)));
    }

    [Test]
    public void ASaveWithAnUnknownSceneOrFewerSlotsStillOpens()
    {
        Game.Start(Station.Office);
        _s.Cfg.Slots = 2;
        _s.Reopen();
        Game.Start(Station.Office);
        Assert.That(_s.Shown.Length, Is.EqualTo(2));
        while (Game.IsPlaying) { _s.Wait(1); _s.Find(_s.Shown[0]); }
        Game.Start(Station.Office);
        _s.State.Visit.Scene = "attic";
        _s.Reopen();
        Assert.That(Game.Saved, Is.Null);
    }

    [Test]
    public void LeavingKeepsTheVisitAndAnotherSceneEndsIt()
    {
        _s.WithRank(3);
        Game.Start(Station.Office);
        _s.Find(_s.Shown[0]);
        Game.Leave();
        Assert.That((Game.IsPlaying, _s.Miss(), Game.Sniff()), Is.EqualTo((false, TapResult.Nothing, false)));
        Game.Start(Station.Office);
        Assert.That(_s.Visit.Finds, Is.EqualTo(1));
        Game.Start(Station.Carriage);
        Assert.That((Game.Saved!.Scene, Game.LastScene), Is.EqualTo((Station.Carriage, Station.Carriage)));
    }

    [Test]
    public void ATickAtRestMakesNoGarbage()
    {
        _s.WithWishes("t0", "t3", "t6");
        _s.Wait(1);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 500; i++) Game.Tick(0.016f);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }
}
