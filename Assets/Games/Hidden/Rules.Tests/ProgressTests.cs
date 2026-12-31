namespace Gamebox.Hidden.Rules.Tests;

public class ProgressTests
{
    Station _s = null!;
    HiddenGame Game => _s.Game;

    [SetUp] public void Open() => _s = new Station();

    [Test]
    public void TheDefaultsAreValid() => Assert.DoesNotThrow(_s.Cfg.Validate);

    [TestCase(2), TestCase(3), TestCase(4), TestCase(5)]
    public void RanksComeFromStars(int rank)
    {
        int stars = _s.Cfg.RankStars[rank - 1];
        Assert.That((_s.Cfg.RankFor(stars - 1), _s.Cfg.RankFor(stars)), Is.EqualTo((rank - 1, rank)));
        Assert.That((_s.Cfg.RankFor(0), _s.Cfg.RankFor(999)), Is.EqualTo((1, 5)));
    }

    [Test]
    public void ARankPaysAndIsTold()
    {
        _s.PlayVisit();
        var up = _s.Events<RankUp>().Single();
        Assert.That((up.Rank, up.Coins, _s.Coins), Is.EqualTo((2, 50, 200 + 60 + 50)));
        Assert.That(Game.NextRankStars(Station.Office), Is.EqualTo(_s.Cfg.RankStars[2]));
    }

    [Test]
    public void RankThreeOpensTheNextScene()
    {
        _s.WithRank(2);
        Assert.That((Game.IsOpen(Station.Office), Game.IsOpen(Station.Carriage), Game.Start(Station.Carriage), Game.CanRush(Station.Office)), Is.EqualTo((true, false, false, false)));
        _s.WithRank(3);
        Assert.That(Game.Start(Station.Carriage));
    }

    [Test]
    public void KindsAndArrangementsTakeTurnsAmongWhatIsOpen()
    {
        int[] kinds = [0, 1, 2, 3, 4], arrangements = [0, 1, 2, 2, 3];
        for (int rank = 1; rank <= 4; rank++)
        {
            _s = new Station();
            _s.WithRank(rank);
            _s.Cfg.RankStars = [.. _s.Cfg.RankStars.Select((r, i) => i < rank ? r : 99999)]; // stays there
            var visits = Enumerable.Range(0, 48).Select(_ => _s.PlayVisit()).ToList();
            if (rank > 1) Assert.That(visits.Zip(visits.Skip(1), (a, b) => a.Kind != b.Kind), Is.All.True);
            if (rank is 2 or 4) Assert.That(visits[0].Arrangement, Is.Not.EqualTo(visits[1].Arrangement), "another kind comes in another arrangement");
            var played = visits.GroupBy(v => (v.Kind, v.Arrangement)).ToList();
            Assert.That(played.Count, Is.EqualTo(kinds[rank] * arrangements[rank]), "every kind in every arrangement");
            Assert.That(played.Max(g => g.Count()) - played.Min(g => g.Count()), Is.LessThanOrEqualTo(1));
        }
    }

    [Test]
    public void BreakingOffBringsTheSameKindAgain()
    {
        _s.WithRank(4);
        for (int i = 0; i < 5; i++)
        {
            var plan = Game.Plan(Station.Office);
            Game.Start(Station.Office);
            Assert.That((_s.Visit.Kind, _s.Visit.Arrangement), Is.EqualTo((plan.Kind, plan.Arrangement)));
            Game.BreakOff();
            Assert.That(Game.Plan(Station.Office), Is.EqualTo(plan));
        }
    }

    [Test]
    public void AKindWithTooFewThingsIsLeftOut()
    {
        foreach (var t in _s.Scenes[0].things) t.clue = "";
        _s.WithRank(3);
        Assert.That(Enumerable.Range(0, 6).Select(_ => _s.PlayVisit().Kind), Has.None.EqualTo(WishKind.Descriptions));
    }

    [Test]
    public void EveryThirdVisitIsInTheEveningOnceTheLampsAreRepaired()
    {
        _s.Coins = 1000;
        Game.TryRepair(Station.Office);
        Assert.That(Game.Plan(Station.Office).Evening, Is.False);
        Game.TryRepair(Station.Office);
        Assert.That((Game.Plan(Station.Office).Evening, Game.Plan(Station.Office).NewEvening), Is.EqualTo((true, true)));
        Assert.That(Enumerable.Range(0, 7).Select(_ => _s.PlayVisit().Evening), Is.EqualTo(new[] { true, false, false, true, false, false, true }));
        Assert.That(Game.Plan(Station.Office).NewEvening, Is.False);
    }

    [Test]
    public void AVisitFromBeforeTheLampsDoesNotTakeTheFirstEvening()
    {
        Game.Start(Station.Office);
        Game.Leave();
        Game.RepairFree(Station.Office);
        Game.RepairFree(Station.Office);
        Assert.That(_s.PlayVisit().Evening, Is.False);
        Assert.That(_s.PlayVisit().Evening);
    }

    [Test]
    public void ARepairThatTakesAWantedThingAwayEndsTheSavedVisit()
    {
        _s.WithWishes("t0", "t3");
        var layer = _s.LayerOf("t3");
        Game.Leave();
        Game.RepairFree(Station.Office);
        Assert.That(Game.Saved, Is.Not.Null);
        (layer.repair, layer.done) = ("lamps", false);
        Game.RepairFree(Station.Office);
        Assert.That(Game.Saved, Is.Null);
    }

    [Test]
    public void RepairsAreBoughtInOrder()
    {
        int[] prices = _s.Cfg.Prices[0].Repairs;
        _s.Coins = prices[0] + prices[1] + 5;
        Assert.That(Game.NextRepair(Station.Office), Is.EqualTo(("wardrobe", prices[0])));
        Assert.That(Game.TryRepair(Station.Office));
        Assert.That((_s.Coins, Game.IsRepaired(Station.Office, "wardrobe"), Game.IsRepaired(Station.Office, "lamps")), Is.EqualTo((prices[1] + 5, true, false)));
        Assert.That(Game.TryRepair(Station.Office));
        Assert.That(Game.TryRepair(Station.Office), Is.False, "5 coins");
        _s.Coins = 5000;
        Assert.That(Game.TryRepair(Station.Carriage), Is.False, "a closed scene");
        Assert.That(Game.TryRepair(Station.Office));
        Assert.That((Game.NextRepair(Station.Office), Game.TryRepair(Station.Office), _s.Coins), Is.EqualTo((((string, int)?)null, false, 5000 - prices[2])));
        _s.Reopen();
        Assert.That(Game.IsRepaired(Station.Office, "clock"));
        Assert.That(Game.NextRepair(Station.Carriage), Is.EqualTo(("wardrobe", _s.Cfg.Prices[1].Repairs[0])));
    }

    [Test]
    public void ThreeVisitsADayPayDouble()
    {
        bool Double() { _s.PlayVisit(); return _s.Events<VisitFinished>().Last().Double; }
        Assert.That((Double(), Double(), Double(), Double()), Is.EqualTo((true, true, true, false)));
        Assert.That(_s.Events<VisitFinished>().Last().Coins, Is.EqualTo(30));
        _s.Time = _s.Time.AddDays(-3);
        _s.Reopen();
        Assert.That(Game.DoublesLeft, Is.Zero, "the clock was set back");
        _s.Time = _s.Time.AddDays(3).AddHours(11.9);
        Assert.That(Game.DoublesLeft, Is.Zero, "the same day");
        _s.Time = _s.Time.AddHours(0.2);
        Assert.That(Game.DoublesLeft, Is.EqualTo(3));
        Assert.That(Double());
    }

    [Test]
    public void RushHourCountsFindsAgainstTheClock()
    {
        _s.WithRank(4);
        Assert.That(Game.StartRush(Station.Office));
        _s.Wait(100);
        Assert.That(Game.RushLeft, Is.EqualTo(90), "it waits for the first touch");
        Game.Touch();
        for (int i = 0; i < 80; i++) { _s.Wait(1); _s.Find(_s.Shown[0]); }
        Assert.That(Game.IsPlaying);
        _s.Wait(11);
        var end = _s.Events<RushFinished>().Single();
        Assert.That((end.Finds, end.Coins, end.Best, _s.Coins), Is.EqualTo((80, 160, true, 360)), "more finds than there are things");
        Assert.That((Game.RushBest(Station.Office), Game.RushPays, Game.StarsOf(Station.Office)), Is.EqualTo((80, false, _s.Cfg.RankStars[3])));

        Game.StartRush(Station.Office);
        _s.Find(_s.Shown[0]);
        _s.Wait(91);
        end = _s.Events<RushFinished>().Last();
        Assert.That((end.Finds, end.Coins, end.Best, Game.RushBest(Station.Office)), Is.EqualTo((1, 0, false, 80)));
        _s.Time = _s.Time.AddDays(1);
        Assert.That(Game.RushPays);
    }

    [Test]
    public void AKilledRushHourIsLostButNotItsPaymentNorTheSavedVisit()
    {
        _s.WithRank(4);
        Game.Start(Station.Office);
        _s.Find(_s.Shown[0]);
        Game.StartRush(Station.Office);
        Assert.That(_s.Shown.Length, Is.EqualTo(4));
        _s.Find(_s.Shown[0]);
        _s.TapAt(new(1600, 2550));
        Assert.That(_s.Coins, Is.EqualTo(200), "the cat pays only in visits");
        _s.Reopen();
        Assert.That((Game.RushPays, Game.Visit, Game.Saved!.Finds, Game.Saved.Rush), Is.EqualTo((true, (Visit?)null, 1, false)));
    }

    [Test]
    public void TheFirstVisitIsTheTutorial()
    {
        _s.Cfg.Tutorial = Station.Lessons;
        Assert.That(Game.Plan(Station.Office).Tutorial);
        Game.Start(Station.Office);
        var v = _s.Visit;
        Assert.That((v.Wishes.Count, v.Passengers[0], v.Arrangement), Is.EqualTo((8, "Rosa", "A")));
        foreach (var lesson in Station.Lessons.GroupBy(l => l.Lesson))
        {
            Assert.That(_s.Events<LessonStarted>().Last().Lesson, Is.EqualTo(lesson.Key));
            Assert.That(_s.Shown.Select(w => w.Thing), Is.EqualTo(lesson.Select(l => l.Thing)));
            for (int i = 0; i < 9; i++) _s.Miss();
            if (lesson.Key == Lesson.Dog) for (int i = 0; i < 5; i++) Assert.That(Game.Sniff());
            foreach (var wish in _s.Shown) _s.Find(wish);
            if (Game.IsPlaying) Assert.That(_s.Shown, Is.Empty);
            _s.Wait(0.7);
        }
        Assert.That(_s.Events<LessonStarted>().Length, Is.EqualTo(6));
        Assert.That((_s.Events<Calmed>().Length, _s.Events<ComboChanged>().Length, Game.Sniffs), Is.EqualTo((0, 0, 2)));
        var end = _s.Events<VisitFinished>().Single();
        Assert.That((end.Stars, end.Coins, Game.DoublesLeft), Is.EqualTo((3, 50, 3)));
        _s.Reopen();
        Assert.That(Game.Plan(Station.Office).Tutorial, Is.False);
    }

    [Test]
    public void ATutorialGoesOnWhereItWasLeft()
    {
        _s.Cfg.Tutorial = Station.Lessons;
        Game.Start(Station.Office);
        _s.Find(_s.Shown[0]);
        _s.Wait(1);
        _s.Find(_s.Shown[0]);
        _s.Reopen();
        Game.Start(Station.Office);
        Assert.That((_s.Visit.Tutorial, _s.Shown.Single().Thing, _s.Events<LessonStarted>().Single().Lesson), Is.EqualTo((true, "t6", Lesson.Look)));
    }

    [Test]
    public void ATutorialWhoseThingsAreMissingIsLeftOut()
    {
        _s.Cfg.Tutorial = [new() { Thing = "t99" }];
        Assert.That(Game.Plan(Station.Office).Tutorial, Is.False);
    }

    [Test]
    public void ASkippedTutorialMakesTheFirstVisitANormalOne()
    {
        _s.Cfg.Tutorial = Station.Lessons;
        Game.Start(Station.Office);
        Assert.That((Game.SkipTutorial(), _s.Visit.Tutorial), Is.EqualTo((false, true)), "not while it is played");
        Game.Leave();
        Assert.That(Game.SkipTutorial());
        Assert.That((Game.Saved, Game.Plan(Station.Office).Tutorial, Game.SkipTutorial()), Is.EqualTo(((Visit?)null, false, false)));
        Game.Start(Station.Office);
        Assert.That((_s.Visit.Tutorial, _s.Visit.Wishes.Count), Is.EqualTo((false, 12)));
        _s.Reopen();
        Assert.That(Game.Saved!.Tutorial, Is.False);
    }

    [Test]
    public void MoreSniffsGoOverTheMost()
    {
        Game.Start(Station.Office);
        _s.Sniffs.Add(5);
        _s.Wait(50);
        Assert.That(Game.Sniffs, Is.EqualTo(_s.Sniffs.Max + 5));
        Game.Sniff();
        Assert.That(Game.Sniffs, Is.EqualTo(_s.Sniffs.Max + 4));
    }

    [Test]
    public void ALoadedVisitBringsItsScene()
    {
        Game.AllScenes = true;
        Game.Start(Station.Carriage);
        string saved = Station.ToJson(_s.Visit);
        Game.Start(Station.Office);
        Game.Sniff();
        Assert.That(Game.Load(Station.FromJson<Visit>(saved)));
        Assert.That((Game.Visit!.Scene, Game.LastScene, Game.Sniffs), Is.EqualTo((Station.Carriage, Station.Carriage, 2)), "with a full dog");
    }

    [Test]
    public void TheCheatsWork()
    {
        Game.Start(Station.Office);
        for (int i = 0; i < 30; i++)
        {
            string before = Game.WishAt(1)!.Thing;
            Assert.That(Game.SwapWish(1));
            Assert.That(Game.WishAt(1)!.Thing, Is.Not.EqualTo(before));
            Assert.That(_s.Visit.Wishes.Select(w => w.Thing), Is.Unique);
        }
        string saved = Station.ToJson(_s.Visit);
        Game.FindWish(1);
        Assert.That(_s.Visit.Finds, Is.EqualTo(1));
        Assert.That(Game.Load(Station.FromJson<Visit>(saved)));
        Assert.That(_s.Visit.Finds, Is.Zero);
        Game.FinishNow();
        Assert.That(_s.Events<VisitFinished>().Length, Is.EqualTo(1));
        Game.ResetDay();
        Assert.That(Game.DoublesLeft, Is.EqualTo(3));
        Game.AllScenes = true;
        Assert.That(Game.Start(Station.Carriage));
    }
}
