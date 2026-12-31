namespace Gamebox.Hidden.Rules.Tests;

public class HintTests
{
    Station _s = null!;
    HiddenGame Game => _s.Game;

    [SetUp] public void Open() => _s = new Station();

    [Test]
    public void ASniffGoesForTheOldestWishAndThenLetsItHop()
    {
        _s.WithWishes("t0", "t3", "t6", "t9", "t12");
        _s.Tap("t0");
        _s.Wait(1);
        Game.Sniff();
        Game.Sniff();
        var hints = _s.Events<Hinted>().Select(h => (h.Hint.Thing, h.Hint.Hop, h.SniffsLeft));
        Assert.That(hints, Is.EqualTo(new[] { ("t3", false, 1), ("t3", true, 0) }), "t12 came later, into the first slot");
        Assert.That(Game.Sniff(), Is.False);
    }

    [Test]
    public void ASniffGoesForTheChosenWish()
    {
        _s.WithWishes("t0", "t3", "t6", "t9");
        Game.Choose(2);
        Game.Sniff();
        Assert.That(_s.Events<Hinted>().Single().Hint.Thing, Is.EqualTo("t6"));
        _s.Tap("t6");
        Assert.That(Game.Chosen, Is.EqualTo(-1));
        Game.Choose(1);
        Game.Choose(1);
        Assert.That(Game.Chosen, Is.EqualTo(-1), "the second time takes it back");
    }

    [Test]
    public void TheCircleHoldsTheThingButIsNotCentredOnIt()
    {
        _s.WithWishes("t0", "t3");
        Game.EndlessSniffs = true;
        for (int i = 0; i < 100; i++) Game.Sniff();
        var off = _s.Events<Hinted>().Select(h => Vector2.Distance(h.Hint.Middle, _s.LayerOf("t0").Middle)).ToArray();
        Assert.That(_s.Events<Hinted>()[0].Hint.Radius, Is.EqualTo(512).Within(0.1), "90 dp");
        Assert.That(off.Max(), Is.InRange(200, 256.1));
        Assert.That(Game.Sniffs, Is.EqualTo(2));
    }

    [Test]
    public void AThingInAClosedPartIsHintedAtThePart()
    {
        _s.WithWishes("t33", "t0");
        Game.Sniff();
        var hint = _s.Events<Hinted>()[0].Hint;
        Assert.That((hint.Part, hint.Middle), Is.EqualTo(("drawer", new Vector2(300, 2100))));
        Game.OpenParts();
        Game.Sniff();
        Assert.That(_s.Events<Hinted>()[1].Hint.Part, Is.Empty);
    }

    [Test]
    public void SniffsComeBackWithPlayUpToTwo()
    {
        _s.WithWishes("t0", "t3");
        Game.Sniff();
        Game.Sniff();
        _s.Wait(44.9);
        Assert.That(Game.Sniffs, Is.Zero);
        _s.Wait(0.2);
        Assert.That(Game.Sniffs, Is.EqualTo(1));
        _s.Wait(200);
        Assert.That(Game.Sniffs, Is.EqualTo(2));
        Game.Sniff();
        _s.Wait(40);
        Assert.That(Game.Sniffs, Is.EqualTo(1), "a full dog saves nothing up");
    }

    [Test]
    public void HelpComesByItself()
    {
        _s.WithWishes("t1", "t2", "t3", "t4");
        void At(double seconds, int wags, int helps)
        {
            _s.Wait(seconds - _s.Visit.Seconds);
            Assert.That((_s.Events<DogWagged>().Length, _s.Events<HelpGiven>().Length), Is.EqualTo((wags, helps)), $"after {seconds} s");
        }
        At(24.8, 0, 0); At(25.2, 1, 0); At(39.8, 1, 0); At(40.2, 1, 1); At(59.8, 1, 1); At(60.2, 1, 2); At(200, 1, 2);
        var hints = _s.Events<HelpGiven>().Select(h => (h.Hint.Thing, h.Hint.Hop));
        Assert.That(hints, Is.EqualTo(new[] { ("t3", false), ("t3", true) }), "the easiest one");
        _s.Tap("t3");
        Assert.That((_s.Visit.Points, _s.Visit.Combo), Is.EqualTo((100, 0)));
        _s.Wait(26);
        Assert.That(_s.Events<DogWagged>().Length, Is.EqualTo(2), "a find starts the wait again");
    }

    [Test]
    public void APartHopsAndOpeningItStartsTheWaitForHelpAgain()
    {
        _s.WithWishes("t33");
        _s.Wait(61);
        Assert.That(_s.Events<HelpGiven>().Select(h => (h.Hint.Part, h.Hint.Hop)), Is.EqualTo(new[] { ("drawer", false), ("drawer", true) }));

        Game.Events.Clear();
        _s.TapAt(new(300, 2100));
        _s.Wait(39);
        Assert.That(_s.Events<HelpGiven>(), Is.Empty);
        _s.Wait(22);
        Assert.That(_s.Events<HelpGiven>().Select(h => (h.Hint.Part, h.Hint.Hop)), Is.EqualTo(new[] { ("", false), ("", true) }));
        _s.Find(_s.Shown[0]);
        Assert.That(_s.Events<Found>().Single().Seconds, Is.EqualTo(122).Within(0.1), "the time since the last find goes on");
    }

    [Test]
    public void AComingSniffIsSaved()
    {
        Game.Start(Station.Office);
        Game.Sniff();
        int before = _s.Changes;
        _s.Wait(10);
        Assert.That(_s.Changes - before, Is.InRange(9, 11), "its time once a second");
        _s.Wait(36);
        Assert.That(Game.Sniffs, Is.EqualTo(_s.Sniffs.Max));
        before = _s.Changes;
        _s.Wait(3);
        Assert.That(_s.Changes, Is.EqualTo(before), "nothing changes at rest");
    }

    [Test]
    public void TheWaitForASniffGoesOnAfterClosingTheApp()
    {
        Game.Start(Station.Office);
        Game.Sniff();
        _s.Wait(30);
        _s.Reopen();
        _s.Time = _s.Time.AddHours(5);
        Assert.That(Game.Sniffs, Is.EqualTo(1), "only play counts");
        Game.Start(Station.Office);
        _s.Wait(14.9);
        Assert.That(Game.Sniffs, Is.EqualTo(1));
        _s.Wait(0.2);
        Assert.That((Game.Sniffs, _s.Events<SniffCame>().Single().Sniffs), Is.EqualTo((2, 2)));
    }

    [Test]
    public void EveryVisitBeginsWithAFullDogButOneThatGoesOn()
    {
        _s.WithRank(4);
        Game.Start(Station.Office);
        Game.Sniff();
        Game.Sniff();
        _s.Wait(50);
        Game.Leave();
        Assert.That(Game.Sniffs, Is.EqualTo(1));
        Game.Start(Station.Office);
        Assert.That(Game.Sniffs, Is.EqualTo(1), "it goes on");
        Game.Start(Station.Carriage);
        Assert.That(Game.Sniffs, Is.EqualTo(2), "a new one");
    }

    // The rush hour has a full dog of its own, also when it is played twice or the app is closed in it.
    [Test]
    public void ARushHourChangesNothingForTheSavedVisit()
    {
        _s.WithRank(4);
        Game.Start(Station.Office);
        Game.Sniff();
        _s.Wait(30);
        for (int i = 0; i < 2; i++)
        {
            Assert.That(Game.StartRush(Station.Office));
            Assert.That(Game.Sniffs, Is.EqualTo(2));
            Game.Touch();
            Game.Sniff();
            Game.Sniff();
            _s.Wait(5);
            _s.Reopen();
        }
        Game.Start(Station.Office);
        Assert.That(Game.Sniffs, Is.EqualTo(1));
        _s.Wait(14.8);
        Assert.That(Game.Sniffs, Is.EqualTo(1));
        _s.Wait(0.4);
        Assert.That(Game.Sniffs, Is.EqualTo(2));
        Game.Sniff();
        Game.Leave();
        Game.Start(Station.Office);
        Assert.That(Game.Sniffs, Is.EqualTo(1), "given back once");
    }

    [Test]
    public void AHelpedFindKeepsTheComboAndFillsItsBar()
    {
        _s.WithWishes("t0", "t3", "t6");
        _s.Tap("t0");
        _s.Tap("t3");
        _s.Wait(8);
        Game.Sniff();
        Assert.That(Game.ComboBar, Is.EqualTo(1));
        _s.Wait(8);
        _s.Tap("t6");
        Assert.That((_s.Visit.Combo, _s.Visit.Points), Is.EqualTo((2, 400)));
    }

    [Test]
    public void TheModelFollowsTheFormula()
    {
        var cfg = _s.Cfg;
        var layer = new LayerData { dp = 30, visible = 0.8f, contrast = 0.3f };
        Assert.That(cfg.SecondsFor(layer), Is.EqualTo(10).Within(0.001));
        (layer.dp, layer.visible, layer.contrast, layer.alike) = (15, 0.4f, 0.075f, 2);
        Assert.That(cfg.SecondsFor(layer), Is.EqualTo(10 * 2 * 2 * 2 * 1.4).Within(0.01));
        _s.WithRank(4);
        Game.StartAs(Station.Office, WishKind.Descriptions, "A", true);
        var wish = _s.Shown[0];
        float first = _s.Cfg.SecondsFor(Game.TargetOf(wish)!) * 1.5f * 1.3f;
        Assert.That(Game.ModelSeconds(wish), Is.EqualTo(first).Within(0.01));
        _s.State.Scenes[0].Played.Add(new() { Arrangement = "A", Count = 2 });
        Assert.That(Game.ModelSeconds(wish), Is.EqualTo(first * 0.81f).Within(0.01));
        _s.State.Scenes[0].Played[0].Count = 50;
        Assert.That(Game.ModelSeconds(wish), Is.EqualTo(first * 0.6f).Within(0.01));
    }

    [Test]
    public void TheLogTellsWhatHappened()
    {
        var log = new HiddenLog();
        _s.WithWishes("t0", "t2");
        _s.Wait(6.2);
        _s.Tap("t0");
        _s.Miss();
        _s.Tap("t1");
        Game.Sniff();
        Game.FinishNow();
        log.Read(Game);
        var lines = log.Visible.Select(e => e.Text).ToArray();
        Assert.That(lines[0], Is.EqualTo($"found t0 ({_s.Visit.Passengers[0]}) 6.2 s, model 5.0 s, zoom 1.0, combo 1, +100"));
        Assert.That(_s.Scenes[0].layers[log.Visible.First().Cells[0].Row].file, Is.EqualTo("A_t0"));
        Assert.That(lines, Does.Contain("miss at 3900,1500").And.Contain("sniff for t2, 1 left"));
        Assert.That(lines, Has.Some.StartsWith($"visit office A pictures day seed {_s.Visit.Seed}: 6 s, 200, 1 stars, +40 (double)"));
        log.List(Game);
        Assert.That(log.Visible.Last().Text, Does.Contain("x t2"));
        Assert.That(log.Export(Game), Does.Contain("Coins: "));
    }
}
