namespace Gamebox.Hidden.Rules.Tests;

public class TapTests
{
    Station _s = null!;
    HiddenGame Game => _s.Game;

    [SetUp] public void Open() => _s = new Station();

    LayerData Move(string thing, float x, float y)
    {
        var layer = _s.LayerOf(thing);
        (layer.x, layer.y) = (x, y);
        return layer;
    }

    [Test]
    public void AWantedThingIsFoundAndLeavesTheScene()
    {
        _s.WithWishes("t0", "t3", "t6");
        Assert.That(_s.Tap("t0"), Is.EqualTo(TapResult.Found));
        Assert.That(Game.IsShown(_s.LayerOf("t0")), Is.False);
        Assert.That(_s.Tap("t0"), Is.EqualTo(TapResult.Missed));
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Found), "the next tap works at once");
    }

    [Test]
    public void OnlyWishesOnTheListCount()
    {
        _s.WithWishes("t0", "t3", "t6", "t9", "t24");
        Assert.That(_s.Tap("t24"), Is.EqualTo(TapResult.Missed), "still waits");
        _s.Tap("t0");
        _s.Wait(1);
        Assert.That(_s.Tap("t24"), Is.EqualTo(TapResult.Found));
    }

    [Test]
    public void TheFrontMostWantedThingIsFoundFirst()
    {
        _s.WithWishes("t0", "t3");
        var place = _s.LayerOf("t0").Middle;
        Move("t3", _s.LayerOf("t0").x, _s.LayerOf("t0").y);
        _s.TapAt(place);
        Assert.That(_s.Visit.Found, Is.EqualTo(new[] { "t3" }));
    }

    [Test]
    public void AWantedThingBeforeAPartBeforeAThingBeside()
    {
        _s.WithWishes("t0", "t3");
        Move("t0", 720, 2050); // on the closed trunk
        Move("t3", 1010, 2050); // 10 px beside it
        Assert.That(_s.TapAt(new(995, 2100)), Is.EqualTo(TapResult.Opened), "the trunk is under the finger, the thing only near");
        Assert.That(_s.TapAt(new(995, 2100)), Is.EqualTo(TapResult.Found));
        _s.WithWishes("t0", "t3");
        Assert.That(_s.TapAt(new(750, 2100)), Is.EqualTo(TapResult.Found));
        Assert.That(_s.Visit.Open, Is.Empty);
    }

    [Test]
    public void AThingBesideTheFingerBeforeALookAlikeUnderIt()
    {
        _s.WithWishes("t0");
        var alike = _s.LayerOf("t1");
        Move("t0", alike.x + 110, alike.y);
        Assert.That(_s.TapAt(alike.Middle), Is.EqualTo(TapResult.Found));
    }

    [Test]
    public void TheReachIsTwelveDpOnTheScreen()
    {
        _s.WithWishes("t0", "t3");
        var layer = _s.LayerOf("t0");
        var edge = new Vector2(layer.x + layer.w, layer.y + 50);
        Assert.That(_s.TapAt(edge + new Vector2(12.2f * Station.Wide, 0)), Is.EqualTo(TapResult.Missed));
        Assert.That(_s.TapAt(edge + new Vector2(11.8f * Station.Wide, 0), Station.Wide / 2), Is.EqualTo(TapResult.Missed), "closer, so fewer pixels");
        Assert.That(_s.TapAt(edge + new Vector2(11.8f * Station.Wide, 0)), Is.EqualTo(TapResult.Found));
    }

    [Test]
    public void TheNearestThingBesideTheFingerIsFound()
    {
        _s.WithWishes("t0", "t3");
        Move("t3", 1000, 1500);
        Move("t0", 1140, 1500);
        _s.TapAt(new(1125, 1550));
        Assert.That(_s.Visit.Found, Is.EqualTo(new[] { "t0" }), "15 px beside it, 25 beside the other");
    }

    [Test]
    public void OutlinesDecideNotTheRectangle()
    {
        var ring = new LayerData { x = 0, y = 0, w = 100, h = 100, outlines = [new() { points = [0, 0, 100, 0, 100, 100, 0, 100] }, new() { points = [30, 30, 70, 30, 70, 70, 30, 70] }] };
        Assert.That(ring.Contains(new(10, 50)));
        Assert.That(ring.Contains(new(50, 50)), Is.False, "a hole");
        Assert.That(ring.DistanceTo(new(50, 45)), Is.EqualTo(15).Within(0.01));
        Assert.That(ring.DistanceTo(new(130, 140)), Is.EqualTo(50).Within(0.01));
        var triangle = new LayerData { x = 0, y = 0, w = 100, h = 100, outlines = [new() { points = [0, 0, 100, 0, 0, 100] }] };
        Assert.That((triangle.Contains(new(20, 20)), triangle.Contains(new(80, 80))), Is.EqualTo((true, false)));
    }

    [Test]
    public void ALookAlikeSaysWhatIsMissingAndCountsAsAMiss()
    {
        _s.WithWishes("t2");
        Assert.That(_s.Tap("t1"), Is.EqualTo(TapResult.Close));
        var close = _s.Events<CloseMiss>().Single();
        Assert.That((close.Thing, close.Slot, close.Name, close.Trait), Is.EqualTo(("t1", 0, _s.Visit.Passengers[0], "a wooden handle")));
        Assert.That(_s.Tap("t4"), Is.EqualTo(TapResult.Missed), "another family");
        for (int i = 0; i < 2; i++) _s.Tap("t1");
        Assert.That(_s.Events<Calmed>().Length, Is.EqualTo(1));
    }

    [Test]
    public void WithWordsAnyOfTheFamilyCounts()
    {
        _s.WithWishes("t0");
        _s.Visit.Kind = WishKind.Words;
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Found));
        _s.WithWishes("t0");
        _s.Visit.Kind = WishKind.Descriptions;
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Close));
        _s.Visit.Kind = WishKind.Outlines;
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Found));
    }

    [Test]
    public void ThingsInAClosedPartCannotBeTapped()
    {
        _s.WithWishes("t33", "t0");
        Assert.That(_s.TapAt(_s.LayerOf("t33").Middle), Is.EqualTo(TapResult.Opened));
        Assert.That(_s.Visit.Found, Is.Empty);
        Assert.That(_s.TapAt(_s.LayerOf("t33").Middle), Is.EqualTo(TapResult.Found));
        Assert.That(_s.TapAt(new(480, 2180)), Is.EqualTo(TapResult.Missed), "open stays open");
    }

    [Test]
    public void LayersShowByPartRepairAndArrangement()
    {
        _s.WithWishes("t0");
        bool Shows(string file) => Game.IsShown(_s.Scenes[0].layers.First(l => l.file == file));
        Assert.That((Shows("back"), Shows("A_t1"), Shows("B_t1"), Shows("drawer_closed"), Shows("drawer_open"), Shows("wardrobe_done"), Shows("A_t35")), Is.EqualTo((true, true, false, true, false, false, false)));
        Game.OpenParts();
        Game.RepairFree(Station.Office);
        Assert.That((Shows("drawer_closed"), Shows("drawer_open"), Shows("wardrobe_done"), Shows("A_t35")), Is.EqualTo((false, true, true, true)));
    }

    [Test]
    public void TheCatPaysOnceForEachFinishedVisit()
    {
        _s.WithWishes("t0", "t3");
        var cat = new Vector2(1600, 2550);
        Assert.That((_s.TapAt(cat), _s.TapAt(cat)), Is.EqualTo((TapResult.Cat, TapResult.Cat)));
        Assert.That(_s.Coins, Is.EqualTo(205));
        Game.BreakOff();
        _s.WithWishes("t0", "t3");
        _s.TapAt(cat);
        Assert.That(_s.Coins, Is.EqualTo(205), "breaking off does not bring it back");
        Game.FinishNow();
        _s.WithWishes("t0", "t3");
        int before = _s.Coins;
        _s.TapAt(cat);
        Assert.That(_s.Coins, Is.EqualTo(before + 5));
    }

    [Test]
    public void AnOddityIsFoundOnce()
    {
        _s.WithWishes("t0");
        Assert.That(_s.Tap("fish"), Is.EqualTo(TapResult.Oddity));
        Assert.That((_s.Coins, Game.Oddities(Station.Office).Single()), Is.EqualTo((225, "fish")));
        _s.WithWishes("t0");
        Assert.That(_s.Tap("fish"), Is.EqualTo(TapResult.Missed), "it stands on the shelf now");
    }

    [Test]
    public void SingleMissesCostNothing()
    {
        _s.WithWishes("t0", "t3", "t6");
        _s.Cfg.ComboSeconds = 99;
        _s.Tap("t0");
        for (int i = 0; i < 8; i++) { _s.Miss(); _s.Wait(_s.Cfg.SpamSeconds / (_s.Cfg.SpamMisses - 1) + 0.1); }
        Assert.That((_s.Visit.Points, _s.Visit.Combo, _s.Events<Calmed>().Length), Is.EqualTo((100, 1, 0)));
    }

    [Test]
    public void FourQuickMissesStopTheTapsLongerEachTime()
    {
        _s.WithWishes("t0", "t3", "t6");
        _s.Tap("t0");
        foreach (float pause in new[] { 2f, 3, 4, 4 })
        {
            for (int i = 0; i < 4; i++) { Assert.That(_s.Miss(), Is.EqualTo(TapResult.Missed)); _s.Wait(0.5); }
            Assert.That(_s.Events<Calmed>().Last().Seconds, Is.EqualTo(pause));
            Assert.That(_s.Visit.Combo, Is.Zero);
            _s.Wait(pause - 0.6);
            Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Paused));
            _s.Wait(0.2);
        }
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Found));
    }

    [Test]
    public void LeavingDoesNotEndThePause()
    {
        _s.WithWishes("t0", "t3", "t6");
        for (int i = 0; i < 4; i++) _s.Miss();
        _s.Wait(0.5);
        _s.Game.Leave();
        _s.Reopen();
        Assert.That(_s.Game.Start(Station.Office));
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Paused));
        _s.Wait(2);
        Assert.That(_s.Tap("t3"), Is.EqualTo(TapResult.Found));
    }

    [Test]
    public void TappingANetTakesOverFourMinutes()
    {
        _s.WithWishes("t0");
        (_s.Cfg.HelpSeconds, _s.Cfg.HopSeconds) = (9999, 9999);
        for (int taps = 0; taps < 200; _s.Wait(0.25)) if (_s.Miss() != TapResult.Paused) taps++;
        Assert.That(_s.Visit.Seconds, Is.GreaterThan(240));
    }
}
