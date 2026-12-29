using System.Diagnostics;
using Gamebox.Tiles.Rules;

// Makes and checks the levels of the tile game with its real rules. Start it anywhere in the project, after every change of the rules:
//   dotnet run -c Release --project Tools/Tiles/Levels -- check           all levels and letters, about a minute; fails if one can't be won or is off its target
//   ... -- route [from [to]]    new blockers, kinds, tangle, seeds and star scores for these levels, about 11 minutes for all 30
//   ... -- letters [from [to]]  the same for the letters of the day, about 8 minutes
// A blocker that a person moved in an asset stays until "route" runs again. The columns are average/careless/careful robot, in percent, for each seed.
const int Tuning = 200, Exact = 1200; // games of a robot
const int Placements = 16, SeedsToTry = 120;
const double Near = 0.05, ExactlyNear = 0.02; // to the target, the second for hard levels
const double KindEnough = 0.3; // for the careless robot
const double MostWayOut = 0.2; // of the average robot's games
const int AlmostHidden = 18; // percent of a pile that may show less than a quarter
var many = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 4) };
var cfg = new TilesConfig();
var watch = Stopwatch.StartNew();
bool good = true;

switch (args.FirstOrDefault())
{
    case "route":
        foreach (int n in Chosen(1, Plan.Route.Length))
        {
            Assets.Save(n, MakeLevel(n));
            Report($"{n,2}", Assets.Level(n), Plan.Route[n - 1].Target);
        }
        Assets.Link();
        break;
    case "letters":
        Assets.Save(MakeLetters());
        Assets.Link();
        break;
    case "check-letters":
        CheckLetters();
        break;
    case "check":
        var levels = Assets.Route();
        for (int n = 1; n <= levels.Length; n++)
        {
            Report($"{n,2}", levels[n - 1], Plan.Route[n - 1].Target);
            CheckLayout($"level {n}", levels[n - 1], n);
            if (Plan.Route[n - 1] == FirstWithStrings() && !HasFreeString(levels[n - 1])) Console.WriteLine(Bad($"level {n}: no string is free at the start"));
        }
        CheckLetters();
        break;
    default:
        Console.WriteLine("route [from [to]] | letters [from [to]] | check | check-letters");
        return 2;
}
Console.WriteLine($"{watch.Elapsed.TotalSeconds:0} s{(good ? "" : ", NOT GOOD")}");
return good ? 0 : 1;

// From the command line, or all.
IEnumerable<int> Chosen(int first, int count)
{
    int from = args.Length > 1 ? int.Parse(args[1]) : first, to = args.Length > 2 ? int.Parse(args[2]) : args.Length > 1 ? from : first + count - 1;
    return Enumerable.Range(from, to - from + 1);
}

// --- playing

double Share(int count, Func<int, bool> happens)
{
    int n = 0;
    Parallel.For(0, count, many, i => { if (happens(i)) Interlocked.Increment(ref n); });
    return n / (double)count;
}

TilesGame Play(TileLevel level, Pile pile, TilesState dealt, Robot robot, int player)
{
    var game = new TilesGame(cfg, level, dealt.Copy(), pile);
    for (var random = new Random(player + 77777); game.Result == Result.Playing;)
        if (!game.Tap(robot.Choose(game, random))) throw new InvalidOperationException("The robot tapped a tile that is not free");
    return game;
}

TilesState Deal(TileLevel level, Pile pile, uint seed)
{
    var state = new TilesState();
    _ = new TilesGame(cfg, level, state, pile, seed);
    return state;
}

bool WinsInOrder(TileLevel level, Pile pile, TilesState dealt)
{
    var game = new TilesGame(cfg, level, dealt.Copy(), pile);
    return dealt.Order.All(game.Tap) && game.Result == Result.Won;
}

// One deal, many players.
double Wins(TileLevel level, uint seed, Robot robot, int games, int first = 0)
{
    var pile = new Pile(level.Spots);
    var dealt = Deal(level, pile, seed);
    return Share(games, i => Play(level, pile, dealt, robot, first + i).Result == Result.Won);
}

// Another deal for each player.
double WinsAll(TileLevel level, Robot robot, int games)
{
    var pile = new Pile(level.Spots);
    return Share(games, i => Play(level, pile, Deal(level, pile, SeedNumber(i + 1)), robot, i).Result == Result.Won);
}

bool NeedsWayOut(TilesGame game) => game.Events.Exists(e => e.Kind == TilesEventKind.WayOut);
static uint SeedNumber(int n) => (uint)n * 2654435761; // any number does but 0

// --- making

TileLevel MakeLevel(int number)
{
    var plan = Plan.Route[number - 1];
    TileLevel Placed(int v) => Place(plan.Spots(), plan, new Random(100 * number + v));
    var best = plan.Blockers == 0 ? Placed(0) : Enumerable.Range(0, Placements).Select(Placed).Select(l =>
    {
        (l.Kinds, l.Tangle) = (Math.Min(12, l.Spots.Length / 3 - 1), 0.5f);
        var pile = new Pile(l.Spots);
        return (Level: l, Stuck: Share(120, i => NeedsWayOut(Play(l, pile, Deal(l, pile, SeedNumber(i + 1)), Robot.Average, i))));
    }).MinBy(x => x.Stuck).Level;
    double target = plan.Target / 100.0;
    bool hard = number % cfg.HardEvery == 0;
    best.Kinds = FewestKinds(best, target, MostKinds(number, best));
    // A relaxed level is kind to a careless player too: fewer kinds and more tangled ones, as long as the average robot stays near its target.
    TileLevel? chosen = null;
    double kindest = -1;
    for (int kinds = best.Kinds; kinds > Math.Max(3, best.Kinds - 5) && kindest < KindEnough; kinds--)
    {
        var level = new TileLevel { Spots = best.Spots, Gold = best.Gold, Kinds = kinds };
        TuneTangle(level, target);
        ChooseSeeds(level, target, 3, number, hard ? ExactlyNear : Near);
        double careless = Wins(level, level.Seeds[0], Robot.Careless, 400, 9000), off = Math.Abs(Wins(level, level.Seeds[0], Robot.Average, Exact, 9000) - target);
        if (chosen == null || (off <= Near && careless > kindest)) (chosen, kindest) = (level, careless);
        if (hard) break;
    }
    return chosen!;
}

int MostKinds(int number, TileLevel level)
{
    int most = level.Spots.Length / 3 - (level.Gold ? 1 : 0);
    while (true)
        try { for (uint s = 1; s < 50; s++) cfg.ChoosePictures(number, most, s); return most; }
        catch (InvalidDataException) { most--; }
}

// Only on tiles that show a quarter. At the start enough tiles stay free, most of them without a blocker.
TileLevel Place(TileSpot[] spots, Plan plan, Random random)
{
    const int freeWithout = 4, freeAtAll = 6;
    for (int tries = 0; tries < 1000; tries++)
    {
        var level = new TileLevel { Spots = (TileSpot[])spots.Clone(), Gold = plan.Gold };
        var pile = new Pile(level.Spots);
        var s = level.Spots;
        int[] Mixed(Func<int, bool> fits)
        {
            var list = Enumerable.Range(0, s.Length).Where(i => s[i].Blocker == Blocker.None && pile.IsSeen(i, default) && fits(i)).ToArray();
            random.Shuffle(list);
            return list;
        }
        var left = (Seals: plan.Seals, Strings: plan.Strings, Envelopes: plan.Envelopes, Ink: plan.Ink);
        foreach (int i in Mixed(i => pile.Beside(i).Count >= 2))
            if (left.Seals > 0 && !Enumerable.Range(0, s.Length).Any(j => s[j].Blocker == Blocker.Seal && pile.Beside(i).Has(j))) (s[i].Blocker, left.Seals) = (Blocker.Seal, left.Seals - 1);
        foreach (int i in Mixed(_ => true))
        {
            if (left.Strings == 0 || s[i].Blocker != Blocker.None) continue;
            int j = Mixed(j => s[j].Layer == s[i].Layer && Math.Abs(s[i].X - s[j].X) + Math.Abs(s[i].Y - s[j].Y) == Pile.TileSize).FirstOrDefault(-1);
            if (j < 0) continue;
            (s[i].Blocker, s[j].Blocker, s[i].Pair, s[j].Pair) = (Blocker.String, Blocker.String, left.Strings, left.Strings);
            left.Strings--;
        }
        foreach (int i in Mixed(i => !pile.IsUncovered(i, default)))
            if (left.Envelopes > 0) (s[i].Blocker, left.Envelopes) = (Blocker.Envelope, left.Envelopes - 1);
        foreach (int i in Mixed(_ => true))
            if (left.Ink > 0) (s[i].Blocker, s[i].Wet, left.Ink) = (Blocker.Ink, left.Ink % 2 == 0, left.Ink - 1);
        if (left != default) continue;
        var (free, without) = FreeAtStart(level);
        if (free >= freeAtAll && without >= freeWithout && (plan != FirstWithStrings() || HasFreeString(level))) return level;
    }
    throw new InvalidOperationException($"No room for all blockers of {plan.Name}");
}

(int Free, int Without) FreeAtStart(TileLevel level)
{
    var free = FreeTiles(level);
    return (free.Length, free.Count(i => level.Spots[i].Blocker == Blocker.None));
}

int[] FreeTiles(TileLevel level)
{
    var pile = new Pile(level.Spots);
    var game = new TilesGame(cfg, level, new TilesState { Random = 1, Pile = pile.Id, Kinds = new int[pile.Count], Places = new Place[pile.Count] }, pile);
    return Enumerable.Range(0, pile.Count).Where(game.IsFree).ToArray();
}

// The lesson about strings waits for a pair that can be taken, so its level begins with one.
static Plan FirstWithStrings() => Plan.Route.First(p => p.Strings > 0);
bool HasFreeString(TileLevel level) => FreeTiles(level).Any(i => level.Spots[i].Blocker == Blocker.String);

// That can be as hard as wanted.
int FewestKinds(TileLevel level, double target, int most)
{
    int low = 4, high = most;
    for (level.Tangle = 0.9f; low < high;)
    {
        level.Kinds = (low + high) / 2;
        if (WinsAll(level, Robot.Average, Tuning) <= target) high = level.Kinds;
        else low = level.Kinds + 1;
    }
    return low;
}

void TuneTangle(TileLevel level, double target)
{
    float from = 0, to = 1;
    for (int i = 0; i < 6; i++)
    {
        level.Tangle = (from + to) / 2;
        if (WinsAll(level, Robot.Average, Tuning) > target) from = level.Tangle;
        else to = level.Tangle;
    }
    level.Tangle = MathF.Round((from + to) / 2, 2);
}

// First one near the target, then the kindest ones. Of those near the target the one that is kindest to the careless robot.
void ChooseSeeds(TileLevel level, double target, int count, int number, double near)
{
    var pile = new Pile(level.Spots);
    var tried = new List<(uint Seed, double Wins)>();
    // level 1 begins with three tulips
    bool Teaches(TilesState dealt, uint seed) => number != 1 || Enumerable.Range(0, pile.Count).Where(i => pile.IsUncovered(i, default)).GroupBy(i => dealt.Kinds[i])
        .Any(g => g.Count() >= 3 && cfg.ChoosePictures(number, level.Kinds, seed)[g.Key] == 0);
    // a small pile is seldom hard: then it takes more of them
    bool Enough() => tried.Count >= SeedsToTry && (tried.Count(t => Math.Abs(t.Wins - target) <= near) >= SeedsToTry / 8 || tried.Count >= 5 * SeedsToTry);
    for (int n = 1; !Enough() && n < 100 * SeedsToTry; n++)
    {
        uint seed = SeedNumber(n);
        var dealt = Deal(level, pile, seed);
        if (!Teaches(dealt, seed) || !WinsInOrder(level, pile, dealt)) continue;
        double wins = Wins(level, seed, Robot.Average, 60);
        if (wins < target - 3 * Near) continue;
        if (Share(6, i => Play(level, pile, dealt, Robot.Careful, i).Result == Result.Won) < 1) continue;
        if (Share(60, i => NeedsWayOut(Play(level, pile, dealt, Robot.Average, i))) >= MostWayOut) continue;
        tried.Add((seed, wins));
    }
    uint first = tried.OrderBy(t => Math.Abs(t.Wins - target)).Take(SeedsToTry / 3)
        .Select(t => (t.Seed, Off: Math.Abs(Wins(level, t.Seed, Robot.Average, Exact, 1000) - target), Careless: Wins(level, t.Seed, Robot.Careless, 300)))
        .OrderBy(t => t.Off > near ? t.Off : 0).ThenByDescending(t => t.Careless).First().Seed;
    var kind = tried.Where(t => t.Seed != first).OrderByDescending(t => t.Wins).Take(SeedsToTry / 3)
        .OrderByDescending(t => Wins(level, t.Seed, Robot.Careless, 200) + Wins(level, t.Seed, Robot.Average, 200, 500)).Select(t => t.Seed);
    level.Seeds = [first, .. kind.Take(count - 1).Reverse()];

    var won = new List<int>();
    var deal = Deal(level, pile, first);
    Parallel.For(0, Exact, many, i => { if (Play(level, pile, deal, Robot.Average, i) is { Result: Result.Won } g) lock (won) won.Add(g.Score); });
    won.Sort();
    int Score(double part) => (int)Math.Round(won[(int)((won.Count - 1) * part)] / 100.0) * 100;
    level.TwoStars = Score(0.5);
    level.ThreeStars = Math.Max(level.TwoStars + 100, Score(0.8));
}

// Piles of levels 6 to 25, all pictures, gold and up to three seals.
TileLetter[] MakeLetters()
{
    var route = Assets.Route();
    var letters = args.Length > 1 ? Assets.Letters() : new TileLetter[Plan.Letters];
    foreach (int day in Chosen(0, Plan.Letters))
    {
        int pile = 6 + day * 7 % 20; // each about three times, neighbours far apart
        double target = Plan.LetterTargets[day % 7] / 100.0;
        TileLevel level;
        while (true)
        {
            var plan = Plan.Route[pile - 1] with { Gold = true, Seals = day % 4, Strings = 0, Envelopes = 0, Ink = 0 };
            level = Place(plan.Spots(), plan, new Random(5000 + day));
            level.Kinds = FewestKinds(level, target, MostKinds(Plan.Route.Length, level));
            TuneTangle(level, target);
            if (WinsAll(level, Robot.Average, Tuning) <= target + Near) break;
            pile = 6 + (pile - 5) % 20; // this one can't be so hard: the next one
        }
        ChooseSeeds(level, target, 1, Plan.Route.Length, Near);
        letters[day] = new()
        {
            Pile = pile, Seals = [.. Enumerable.Range(0, level.Spots.Length).Where(i => level.Spots[i].Blocker == Blocker.Seal)],
            Kinds = level.Kinds, Tangle = level.Tangle, Seed = level.Seeds[0], TwoStars = level.TwoStars, ThreeStars = level.ThreeStars,
        };
        Report($"letter {day,2}, pile {pile,2}", letters[day].On(route), Plan.LetterTargets[day % 7]);
    }
    return letters;
}

// --- checking

void Report(string name, TileLevel level, int target)
{
    level.Validate();
    var pile = new Pile(level.Spots);
    var line = $"{name} {level.Spots.Length,3} tiles K{level.Kinds,-2} T{level.Tangle:0.00} target {target}:";
    for (int i = 0; i < level.Seeds.Length; i++)
    {
        uint seed = level.Seeds[i];
        double average = Wins(level, seed, Robot.Average, 400, 3000), careless = Wins(level, seed, Robot.Careless, 400, 3000), careful = Wins(level, seed, Robot.Careful, 12, 3000);
        line += $" {average * 100:0}/{careless * 100:0}/{careful * 100:0}";
        if (!WinsInOrder(level, pile, Deal(level, pile, seed))) line += Bad("cannot win in its order");
        if (i == 0 && Math.Abs(average * 100 - target) > 8) line += Bad("off target");
        if (careful < 1) line += Bad("careful lost");
    }
    Console.WriteLine($"{line} stars {level.TwoStars}/{level.ThreeStars}");
}

void CheckLayout(string name, TileLevel level, int number)
{
    var pile = new Pile(level.Spots);
    var (free, without) = FreeAtStart(level);
    int hidden = Enumerable.Range(0, pile.Count).Count(i => !pile.IsSeen(i, default));
    if (free < 6 || without < 4) Console.WriteLine(Bad($"{name}: only {free} free at the start, {without} without a blocker"));
    if (hidden * 100 > AlmostHidden * pile.Count) Console.WriteLine(Bad($"{name}: {hidden} hidden"));
    foreach (uint seed in level.Seeds) cfg.ChoosePictures(number, level.Kinds, seed);
}

void CheckLetters()
{
    var route = Assets.Route();
    var letters = Assets.Letters();
    for (int day = 0; day < letters.Length; day++)
    {
        var level = letters[day].On(route);
        Report($"letter {day,2}, pile {letters[day].Pile,2}", level, Plan.LetterTargets[day % 7]);
        CheckLayout($"letter {day}", level, route.Length);
    }
}

string Bad(string why)
{
    good = false;
    return $" <- {why}!";
}
