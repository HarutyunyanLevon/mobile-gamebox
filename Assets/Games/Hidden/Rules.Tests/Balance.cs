using System.Runtime.CompilerServices;

namespace Gamebox.Hidden.Rules.Tests;

// What one visit was, for the numbers.
record VisitResult(int Day, WishKind Kind, string Arrangement, bool Evening, bool Tutorial, int Stars, int Coins, double Seconds, double FirstFind, double LongestWait, int Misses, int Calms, Difficulty[] Asked, int Rank, int Repairs, bool New);

// Plays the office for days in no time: some visits a day, repairs as soon as there are coins for them.
class Balance : IPurse
{
    public const float Step = 0.1f;

    readonly Robot _robot;
    DateTime _time = new(2026, 1, 10, 8, 0, 0);

    public int Coins { get; set; } = 200;
    public HiddenGame Game { get; }
    public List<VisitResult> Visits { get; } = [];
    public List<int> RushFinds { get; } = [];
    public Dictionary<string, int> TimesAsked { get; } = [];
    public string Office => Game.Scenes[0].name;
    public double Played => Visits.Sum(v => v.Seconds) / 60; // minutes

    public Balance(HiddenConfig cfg, SceneData scene, uint seed, float slowness = 1, float misses = 0.1f)
    {
        Game = new HiddenGame(cfg, [scene], new HiddenState(), this, new Refill(new RefillData(), 2, TimeSpan.FromSeconds(45), utcNow: null, () => { }), () => _time, seed);
        _robot = new Robot(Game, seed) { Slowness = slowness, Misses = misses };
    }

    // A copy of what Tools/HiddenObject makes. After a new export copy it again: out/office/scene.json.
    public static SceneData Scene([CallerFilePath] string here = "") => SceneTests.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "office.json")), strict: false);

    public void Add(int coins, string reason) => Coins += coins;
    public bool TryTakeBack(int coins, string reason) => TrySpend(coins, reason);
    public bool TrySpend(int coins, string reason) { if (Coins < coins) return false; Coins -= coins; return true; }

    public Balance Play(int days, int visitsADay)
    {
        for (int day = 0; day < days; day++, _time = _time.AddDays(1))
        {
            for (int i = 0; i < visitsADay; i++) PlayVisit(day, _robot.Step);
            if (Game.CanRush(Office)) PlayRush(_robot.Step);
        }
        return this;
    }

    // tap = the place that is tapped now, or null.
    public VisitResult PlayVisit(int day, Func<float, Vector2?> tap, double longest = 3600)
    {
        Assert.That(Game.Start(Office));
        var visit = Game.Visit!;
        var asked = visit.Wishes.Select(w => Game.Config.DifficultyOf(Game.TargetOf(w)!)).ToArray();
        foreach (var w in visit.Wishes) TimesAsked[w.Thing] = TimesAsked.GetValueOrDefault(w.Thing) + 1;
        double first = 0, wait = 0;
        int stars = 0, coins = 0, misses = 0;
        bool isNew = !Visits.Any(v => v.Kind == visit.Kind) || !Visits.Any(v => v.Arrangement == visit.Arrangement) || (visit.Evening && !Visits.Any(v => v.Evening));
        while (Game.IsPlaying && visit.Seconds < longest)
        {
            Game.Tick(Step);
            if (tap(Step) is { } at) Game.Tap(at, Game.Scenes[0].PxPerDp);
            foreach (var e in Game.Events)
            {
                if (e is Found f) { if (first == 0) first = f.Seconds; wait = Math.Max(wait, f.Seconds); }
                if (e is Missed or CloseMiss) misses++;
                if (e is VisitFinished v) { stars = v.Stars; coins += v.Coins; }
                if (e is RankUp r) { coins += r.Coins; isNew = true; }
            }
            Game.Events.Clear();
        }
        while (Game.TryRepair(Office)) isNew = true;
        int repairs = Game.Scenes[0].repairs.Count(r => Game.IsRepaired(Office, r));
        Visits.Add(new(day, visit.Kind, visit.Arrangement, visit.Evening, visit.Tutorial, stars, coins, visit.Seconds, first, wait, misses, visit.Calms, asked, Game.RankOf(Office), repairs, isNew));
        Game.Leave();
        Game.Events.Clear();
        return Visits[^1];
    }

    public int PlayRush(Func<float, Vector2?> tap)
    {
        Assert.That(Game.StartRush(Office));
        Game.Touch();
        while (Game.IsPlaying)
        {
            Game.Tick(Step);
            if (tap(Step) is { } at) Game.Tap(at, Game.Scenes[0].PxPerDp);
        }
        RushFinds.Add(Game.Visit!.Finds);
        Game.Leave();
        Game.Events.Clear();
        return RushFinds[^1];
    }

    // The number of the visit that brought it, from 1. 0 = never.
    public int VisitOf(Predicate<VisitResult> has) => Visits.FindIndex(has) + 1;

    // ---- Players that don't look. Each taps once every so many seconds.

    // Anywhere.
    public Func<float, Vector2?> RandomTaps(float every, int seed)
    {
        var random = new Random(seed);
        return Every(every, () => new((float)random.NextDouble() * Game.Scenes[0].Size.X, (float)random.NextDouble() * Game.Scenes[0].Size.Y));
    }

    // Row by row, so close that nothing slips through, first all parts.
    public Func<float, Vector2?> NetTaps(float every, float dp = 45)
    {
        var scene = Game.Scenes[0];
        float step = dp * scene.PxPerDp;
        var net = scene.parts.Select(p => p.Middle).ToList();
        for (float y = step / 2; y < scene.Size.Y; y += step)
            for (float x = step / 2; x < scene.Size.X; x += step) net.Add(new(x, y));
        int next = 0;
        return Every(every, () => net[next++ % net.Count]);
    }

    // Everything that could be asked for, one after the other, without a look at the list.
    public Func<float, Vector2?> ThingTaps(float every)
    {
        int next = 0;
        return Every(every, () =>
        {
            foreach (var p in Game.Scenes[0].parts) if (p.name != Game.Config.CatPart && !Game.Visit!.Open.Contains(p.name)) return p.Middle;
            var things = Game.Scenes[0].layers.Where(l => l.HasThing && Game.IsShown(l)).ToArray();
            return things[next++ % things.Length].Middle;
        });
    }

    Func<float, Vector2?> Every(float seconds, Func<Vector2> place)
    {
        float wait = 0;
        return dt =>
        {
            if ((wait += dt) < seconds || Game.PauseLeft > 0) return null;
            wait = 0;
            return place();
        };
    }
}
