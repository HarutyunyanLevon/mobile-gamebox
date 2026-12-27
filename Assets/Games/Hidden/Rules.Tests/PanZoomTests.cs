namespace Gamebox.Hidden.Rules.Tests;

public class PanZoomTests
{
    readonly HiddenConfig _cfg = new();
    PanZoom _view = null!;
    Fingers _fingers = null!;

    [SetUp] public void Open() => Use(new(360, 540));

    void Use(Vector2 size)
    {
        _view = new PanZoom(_cfg, new Station().Scenes[0]);
        _view.Resize(size);
        _fingers = new Fingers(_cfg, _view);
    }

    static void Same(Vector2 a, Vector2 b, float within = 0.5f) => Assert.That(Vector2.Distance(a, b), Is.LessThan(within), $"{a} and {b}");

    void NoEmptyEdge()
    {
        var (a, b) = (_view.ToScene(Vector2.Zero), _view.ToScene(_view.View));
        Assert.That(a.X >= -0.1f && a.Y >= -0.1f && b.X <= 4096.1f && b.Y <= 3072.1f, $"{a} to {b}");
    }

    [Test]
    public void ItOpensInTheMiddleAtTheWidest()
    {
        Assert.That(_view.PxPerDp, Is.EqualTo(4096 / 720f).Within(0.001));
        Same(_view.ToScene(new(180, 270)), new(2048, 1536));
        Same(_view.ToView(_view.ToScene(new(12, 34))), new(12, 34), 0.01f);
    }

    [Test]
    public void NoEmptyEdgeAtAnyZoomAndScreen([Values(360, 480, 800, 1300)] int width, [Values(300, 410, 540, 1000)] int height)
    {
        Use(new(width, height));
        foreach (float zoom in new[] { 1, 1.3f, 5, 0.1f })
        {
            _view.Pinch(new(20, 30), new(20, 30), zoom);
            foreach (var by in new Vector2[] { new(9999, 0), new(0, 9999), new(-9999, 0), new(0, -9999) }) { _view.Drag(by); NoEmptyEdge(); }
            Assert.That(_view.Zoom, Is.InRange(1, 2.5f));
        }
        _view.Resize(new(height, width));
        NoEmptyEdge();
    }

    [Test]
    public void ADragMovesTheSceneWithTheFinger()
    {
        var held = _view.ToScene(new(100, 100));
        _view.Drag(new(40, 0));
        Same(_view.ToScene(new(140, 100)), held);
    }

    [Test]
    public void APinchKeepsWhatIsBetweenTheFingers()
    {
        var held = _view.ToScene(new(200, 250));
        _view.Pinch(new(200, 250), new(170, 260), 1.8f);
        Assert.That(_view.Zoom, Is.EqualTo(1.8f).Within(0.001));
        Same(_view.ToScene(new(170, 260)), held);
    }

    [Test]
    public void InTheEveningEveryEdgeComesToTheMiddle([Values(1f, 2.5f)] float zoom)
    {
        _view.Evening = true;
        _view.Pinch(new(180, 270), new(180, 270), zoom);
        _view.Drag(new(9999, 9999));
        Same(_view.Middle, Vector2.Zero);
        _view.Drag(new(-99999, -99999));
        Same(_view.Middle, new(4096, 3072));
        _view.Evening = false;
        NoEmptyEdge();
    }

    [Test]
    public void AGlideRunsOutTheSameAtEveryFrameRate()
    {
        Vector2 End(float dt)
        {
            Use(new(360, 540));
            _view.Glide(new(600, 0));
            int ticks = 0;
            while (_view.Tick(dt)) Assert.That(++ticks, Is.LessThan(1000));
            return _view.Middle;
        }
        Same(End(1 / 30f), End(1 / 120f), 5);
        Assert.That(2048 - End(1 / 60f).X, Is.EqualTo(600 / 6 * 4096 / 720f).Within(12));
        _view.Glide(new(9000, 0));
        for (int i = 0; i < 200; i++) _view.Tick(0.016f);
        NoEmptyEdge();
        Assert.That(_view.Tick(0.016f), Is.False);
    }

    [Test]
    public void TheButtonSwitchesBetweenWidestAndTwice()
    {
        _view.SwitchZoom();
        Assert.That(_view.IsClose);
        while (_view.Tick(0.016f)) { }
        Assert.That(_view.Zoom, Is.EqualTo(2));
        Same(_view.Middle, new(2048, 1536));
        _view.Drag(new(9999, 9999));
        _view.SwitchZoom();
        while (_view.Tick(0.016f)) NoEmptyEdge();
        Assert.That((_view.Zoom, _view.IsClose), Is.EqualTo((1f, false)));
    }

    [Test]
    public void OnlyAShortTouchInPlaceIsATap()
    {
        bool Touch(float move, float seconds)
        {
            _fingers.Down(1, new(100, 100), 5);
            _fingers.Move(1, new(100 + move / 2, 100), 5 + seconds / 2);
            return _fingers.Up(1, new(100 + move, 100), 5 + seconds);
        }
        Assert.That((Touch(0, 0.1f), Touch(9, 0.39f), Touch(11, 0.1f), Touch(0, 0.41f)), Is.EqualTo((true, true, false, false)));
        _fingers.Down(1, new(100, 100), 5);
        _fingers.Move(1, new(130, 100), 5.1f);
        Assert.That(_fingers.Up(1, new(100, 100), 5.2f), Is.False, "there and back is no tap");
    }

    [Test]
    public void ASmallMoveOfATapDoesNotMoveTheScene()
    {
        _fingers.Down(1, new(100, 100), 0);
        _fingers.Move(1, new(106, 100), 0.1f);
        Assert.That(_fingers.Up(1, new(106, 100), 0.2f));
        Same(_view.Middle, new(2048, 1536), 0.001f);
    }

    [Test]
    public void ASwipeThatEndsInItsFirstFrameStillMovesAndGlides()
    {
        var held = _view.ToScene(new(100, 100));
        _fingers.Down(1, new(100, 100), 0);
        Assert.That(_fingers.Up(1, new(160, 100), 0.06f), Is.False);
        Same(_view.ToScene(new(160, 100)), held);
        Assert.That(_view.Tick(0.016f), "it glides");
        _fingers.Down(2, new(100, 100), 1);
        Assert.That(_view.Tick(0.016f), Is.False, "a finger stops it");
    }

    [Test]
    public void AFingerThatRestsBeforeItLeavesDoesNotGlide()
    {
        _fingers.Down(1, new(100, 100), 0);
        for (int i = 1; i <= 10; i++) _fingers.Move(1, new(100 + 10 * i, 100), i * 0.016f);
        _fingers.Up(1, new(200, 100), 1.5f);
        Assert.That(_view.Tick(0.016f), Is.False);
    }

    [Test]
    public void TwoFingersPinchAndNeverTap()
    {
        _fingers.Down(1, new(100, 200), 0);
        _fingers.Down(2, new(200, 200), 0.05f);
        _fingers.Down(3, new(10, 10), 0.05f);
        var held = _view.ToScene(new(150, 200));
        _fingers.Move(3, new(300, 300), 0.06f);
        _fingers.Move(1, new(50, 200), 0.1f);
        _fingers.Move(2, new(250, 200), 0.1f);
        Assert.That(_view.Zoom, Is.EqualTo(2).Within(0.001));
        Same(_view.ToScene(new(150, 200)), held);
        Assert.That(_fingers.Up(1, new(50, 200), 0.15f), Is.False);
        var one = _view.ToScene(new(250, 200));
        _fingers.Move(2, new(230, 200), 0.2f);
        Same(_view.ToScene(new(230, 200)), one);
        Assert.That(_fingers.Up(2, new(230, 200), 0.25f), Is.False);
    }
}
