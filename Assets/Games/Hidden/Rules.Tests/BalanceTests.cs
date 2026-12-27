namespace Gamebox.Hidden.Rules.Tests;

// The targets of docs/gamedev/games/hidden-object.md, 7, for the real office. The times to find are a model, so the ranges are wide.
public class BalanceTests
{
    static readonly SceneData Scene = Balance.Scene();
    static readonly HiddenConfig Cfg = WithTutorial();

    // Until the content has its own: the easiest things of the first arrangement.
    static HiddenConfig WithTutorial()
    {
        var cfg = new HiddenConfig();
        if (cfg.Tutorial.Length > 0) return cfg;
        Lesson[] lessons = [Lesson.First, Lesson.Look, Lesson.Look, Lesson.Drag, Lesson.Zoom, Lesson.Part, Lesson.Dog, Lesson.Dog];
        var easy = Scene.layers.Where(l => l.HasThing && l.arrangement == Scene.arrangements[0] && string.IsNullOrEmpty(l.needs) && !Scene.ThingOf(l.thing)!.oddity).OrderBy(cfg.SecondsFor);
        cfg.Tutorial = [.. easy.Zip(lessons, (l, lesson) => new LessonWish { Thing = l.thing, Lesson = lesson })];
        return cfg;
    }

    static Balance[] Play(float slowness, float misses, int visitsADay) =>
        [.. Enumerable.Range(1, 40).AsParallel().Select(i => new Balance(Cfg, Scene, (uint)i * 7919, slowness, misses).Play(4, visitsADay))];

    static double Part(IEnumerable<VisitResult> visits, Func<VisitResult, bool> has) => visits.Average(v => has(v) ? 1.0 : 0);
    static double Middle(IEnumerable<double> of) => of.OrderBy(x => x).ElementAt(of.Count() / 2);

    // Quick, normal and slow, with 3-star shares for the first 20 visits.
    [TestCase(0.7f, 0.05f, 8, 0.6, 0.9), TestCase(1f, 0.1f, 5, 0.4, 0.65), TestCase(1.6f, 0.3f, 5, 0.05, 0.3)]
    public void PlayersMeetTheTargets(float slowness, float misses, int visitsADay, double leastThree, double mostThree)
    {
        var runs = Play(slowness, misses, visitsADay);
        var visits = runs.SelectMany(r => r.Visits.Where(v => !v.Tutorial).Take(20)).ToList();
        Assert.That(Part(visits, v => v.Stars == 3), Is.InRange(leastThree, mostThree), "visits with 3 stars");
        Assert.That(Part(visits, v => v.LongestWait > 40), Is.LessThan(0.1), "visits with 40 s without a find");
        Assert.That(Middle(visits.Select(v => v.FirstFind)), Is.LessThan(5 * Math.Max(1, slowness)), "seconds to the first find");
        Assert.That(Part(visits, v => v.Calms > 0), Is.LessThan(0.15), "visits in which a player who looks is taken for one who doesn't");
        Assert.That(runs.Max(r => r.VisitOf(v => v.Repairs > 0)), Is.InRange(1, 2), "visit of the first repair");
        Assert.That(Middle(runs.Select(r => (double)r.VisitOf(v => v.Rank == Cfg.RankStars.Length))), Is.InRange(9, 22), "visits until the office is mastered");
        foreach (var r in runs)
        {
            int quiet = 0, longest = 0;
            foreach (var v in r.Visits.Take(r.Visits.FindLastIndex(v => v.New) + 1)) longest = Math.Max(longest, quiet = v.New ? 0 : quiet + 1);
            Assert.That(longest, Is.LessThan(8), "visits in a row that bring nothing new");
        }
    }

    [Test]
    public void AMonthSpreadsEverythingEvenly()
    {
        var run = new Balance(Cfg, Scene, 7).Play(30, 5);
        var visits = run.Visits.Skip(20).ToList();
        var played = visits.GroupBy(v => (v.Kind, v.Arrangement)).Select(g => g.Count()).ToList();
        Assert.That(played.Count, Is.EqualTo(Cfg.Kinds.Length * Scene.arrangements.Length));
        Assert.That(played.Max() - played.Min(), Is.LessThanOrEqualTo(3));
        Assert.That(Part(visits, v => v.Evening), Is.InRange(0.3, 0.37));
        var mix = Cfg.MixFor(Cfg.RankStars.Length);
        Assert.That(visits.Average(v => v.Asked.Count(d => d == Difficulty.Easy)), Is.EqualTo(mix.Easy).Within(0.3));
        Assert.That(visits.Average(v => v.Asked.Count(d => d == Difficulty.Hard)), Is.EqualTo(mix.Hard).Within(0.3));
        foreach (var thing in Scene.things.Where(t => !t.oddity)) Assert.That(run.TimesAsked.ContainsKey(thing.name), $"{thing.name} is asked for");
        Assert.That(run.RushFinds.Average(), Is.InRange(12, 20), "finds in a rush hour");
    }

    // Tapping without looking brings one star and takes far longer than a slow player needs.
    [TestCase(0.2f, true), TestCase(1.1f, true), TestCase(0.3f, false)]
    public void TappingEverywhereDoesNotPay(float every, bool net)
    {
        var visits = Enumerable.Range(1, 12).AsParallel().Select(i =>
        {
            var b = new Balance(new HiddenConfig(), Scene, (uint)i * 7919);
            return b.PlayVisit(0, net ? b.NetTaps(every) : b.RandomTaps(every, i));
        }).ToList();
        Assert.That(visits.Select(v => v.Stars), Is.All.EqualTo(1));
        Assert.That(visits.Average(v => v.Seconds), Is.GreaterThan(240));
    }

    // A steady tap on each thing in turn, without a look at the list.
    [TestCase(1.1f), TestCase(1.8f)]
    public void TappingAllThingsInTurnDoesNotBringThreeStars(float every)
    {
        var visits = Enumerable.Range(1, 24).AsParallel().Select(i =>
        {
            var b = new Balance(new HiddenConfig(), Scene, (uint)i * 7919);
            return b.PlayVisit(0, b.ThingTaps(every));
        }).ToList();
        Assert.That(Part(visits, v => v.Stars == 3), Is.LessThan(0.1));
    }
}
