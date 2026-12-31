namespace Gamebox.Hidden.Rules;

public enum TapResult { Nothing, Paused, Found, Oddity, Opened, Cat, Close, Missed } // Paused = after too many wrong taps

// What the next visit of a scene is, for the card before it. New = this kind, or an evening, comes for the first time.
public record VisitPlan(string Scene, WishKind Kind, string Arrangement, bool Evening, bool Tutorial, bool Double, bool NewKind, bool NewEvening);

// The lost property office. Each action changes the state at once and adds what happened to Events.
// Time in a visit comes only from Tick, so whoever opens a window stops calling it. The clock is for the day.
public partial class HiddenGame
{
    readonly HiddenConfig _cfg;
    readonly SceneData[] _scenes;
    readonly HiddenState _state;
    readonly IPurse _purse;
    readonly IRefill _sniffs;
    readonly Func<DateTime> _now;
    readonly Action _changed;

    // now = the phone's own time, not UTC: a day begins at midnight.
    public HiddenGame(HiddenConfig cfg, SceneData[] scenes, HiddenState state, IPurse purse, IRefill sniffs, Func<DateTime> now, uint seed, Action? changed = null)
    {
        (_cfg, _scenes, _state, _purse, _sniffs, _now, _changed) = (cfg, scenes, state, purse, sniffs, now, changed ?? (() => { }));
        _wait = new float[cfg.Slots];
        state.Version = HiddenState.Current;
        if (state.Random == 0) state.Random = Math.Max(1, seed);
        foreach (var scene in scenes)
            if (!state.Scenes.Any(s => s.Name == scene.name)) state.Scenes.Add(new SceneState { Name = scene.name });
        if (!CanGoOn(state.Visit)) state.Visit = new Visit();
        NewDay();
    }

    public HiddenConfig Config => _cfg;
    public IReadOnlyList<SceneData> Scenes => _scenes;
    public List<HiddenEvent> Events { get; } = []; // the reader clears it
    public int Coins => _purse.Coins;
    public int Sniffs => _sniffs.Count;
    public string LastScene => _state.LastScene != "" ? _state.LastScene : _scenes[0].name;

    // ---- Progress. A scene is named by its file.

    public SceneData SceneOf(string scene)
    {
        foreach (var s in _scenes)
            if (s.name == scene) return s;
        throw new ArgumentException($"There is no scene {scene}");
    }

    SceneState StateOf(string scene)
    {
        foreach (var s in _state.Scenes)
            if (s.Name == scene) return s;
        throw new ArgumentException($"There is no scene {scene}");
    }

    public int StarsOf(string scene) => StateOf(scene).Stars;
    public int RankOf(string scene) => _cfg.RankFor(StateOf(scene).Stars);
    public int? NextRankStars(string scene) => RankOf(scene) < _cfg.RankStars.Length ? _cfg.RankStars[RankOf(scene)] : null;
    public int RepairsOf(string scene) => StateOf(scene).Repairs;
    public int RushBest(string scene) => StateOf(scene).RushBest;
    public IReadOnlyList<string> Oddities(string scene) => StateOf(scene).Oddities;
    public bool HasOddity(string scene, string thing) => StateOf(scene).Oddities.Contains(thing);

    public bool IsOpen(string scene)
    {
        int i = Array.IndexOf(_scenes, SceneOf(scene));
        return i == 0 || AllScenes || RankOf(_scenes[i - 1].name) >= _cfg.NextSceneRank;
    }

    public bool IsRepaired(string scene, string repair)
    {
        int i = Array.IndexOf(SceneOf(scene).repairs, repair);
        return i >= 0 && i < StateOf(scene).Repairs;
    }

    // Null = all are done.
    public (string Name, int Price)? NextRepair(string scene)
    {
        int done = StateOf(scene).Repairs, i = Array.IndexOf(_scenes, SceneOf(scene));
        var names = SceneOf(scene).repairs;
        var prices = _cfg.Prices[Math.Min(i, _cfg.Prices.Length - 1)].Repairs;
        return done < names.Length ? (names[done], prices[Math.Min(done, prices.Length - 1)]) : null;
    }

    // False = the scene is closed, all is repaired, or there are too few coins.
    public bool TryRepair(string scene)
    {
        if (!IsOpen(scene) || NextRepair(scene) is not { } next || !_purse.TrySpend(next.Price, "a repair")) return false;
        Repair(scene, next.Name, next.Price);
        return true;
    }

    void Repair(string scene, string repair, int price)
    {
        StateOf(scene).Repairs++;
        if (!CanGoOn(_state.Visit)) _state.Visit = new Visit(); // something it asks for lay where the repair is
        Events.Add(new Repaired(scene, repair, price));
        _changed();
    }

    public int DoublesLeft { get { NewDay(); return Math.Max(0, _cfg.DoubleVisits - _state.VisitsToday); } }
    public bool RushPays { get { NewDay(); return !_state.RushPaid; } }
    public bool CanRush(string scene) => IsOpen(scene) && RankOf(scene) >= _cfg.RushFromRank;

    // Only a later day is a new one, so setting the clock back brings nothing.
    void NewDay()
    {
        int today = (int)(_now().Ticks / TimeSpan.TicksPerDay);
        if (today <= _state.Day) return;
        (_state.Day, _state.VisitsToday, _state.RushPaid) = (today, 0, false);
    }

    // ---- Visits

    public Visit? Saved => _state.Visit.Scene != "" ? _state.Visit : null; // for "Go on"

    // Goes on with the saved visit of this scene or begins a new one. That ends a saved visit of another scene, so ask before.
    public bool Start(string scene)
    {
        if (!IsOpen(scene)) return false;
        if (_state.Visit.Scene != scene) _state.Visit = NewVisit(Plan(scene), Roll(ref _state.Random));
        else GiveSniffsBack();
        _state.LastScene = scene;
        Enter(_state.Visit);
        return true;
    }

    public bool StartRush(string scene)
    {
        if (!CanRush(scene)) return false;
        uint seed = Roll(ref _state.Random);
        var open = Arrangements(scene);
        var visit = new Visit { Scene = scene, Rush = true, Seed = seed, Random = seed };
        visit.Arrangement = open[Roll(visit, open.Length)];
        visit.Passengers.AddRange(_cfg.Passengers.Take(_cfg.PassengersPerVisit));
        if (Saved != null && _state.KeptSniffs < 0) (_state.KeptSniffs, _state.KeptWait) = (_sniffs.Count, (float)_sniffs.Next.TotalSeconds);
        _sniffs.Set(_sniffs.Max, "a rush");
        Enter(visit);
        return true;
    }

    // The dog is full, and nothing is kept for an older visit.
    void FillSniffs(string reason)
    {
        _state.KeptSniffs = -1;
        _sniffs.Set(_sniffs.Max, reason);
    }

    // What the saved visit had before a rush hour, with the part of the wait that had passed.
    void GiveSniffsBack()
    {
        if (_state.KeptSniffs < 0) return;
        int kept = _state.KeptSniffs;
        FillSniffs("the end of a rush"); // so that the wait begins anew
        _sniffs.Set(kept, "a visit that goes on");
        _sniffs.Step((float)_sniffs.Next.TotalSeconds - _state.KeptWait);
    }

    // A normal visit stays saved, a rush hour is lost.
    public void Leave() => (_visit, _over) = (null, false);

    bool CanGoOn(Visit v)
    {
        if (v.Scene == "" || Array.Find(_scenes, s => s.name == v.Scene) is not { } scene) return false;
        return scene.arrangements.Contains(v.Arrangement) && scene.VersionOf(v.Arrangement) == v.Version && v.Passengers.Count > 0
            && v.Wishes.Any(w => !w.Found) && v.Wishes.All(w => w.Found ? scene.ThingOf(w.Thing) != null : TargetIn(v.Scene, v.Arrangement, v.Kind, w.Thing, v.Found) != null);
    }

    string[] Arrangements(string scene) =>
        [.. SceneOf(scene).arrangements.Where((_, i) => RankOf(scene) >= _cfg.ArrangementRanks[Math.Min(i, _cfg.ArrangementRanks.Length - 1)])];

    // Turns move on only when a visit is finished, so breaking one off does not bring another kind.
    public VisitPlan Plan(string scene)
    {
        var state = StateOf(scene);
        if (IsTutorial(scene)) return new(scene, WishKind.Pictures, SceneOf(scene).arrangements[0], false, true, false, false, false);
        int Times(WishKind? kind, string arrangement) => state.Played.Where(p => p.Arrangement == arrangement && (kind == null || p.Kind == kind)).Sum(p => p.Count);

        var open = Arrangements(scene);
        var kinds = _cfg.Kinds.Where(k => k.FromRank <= RankOf(scene)).Select(k => k.Kind).OrderBy(k => k)
            .Where(k => k == WishKind.Pictures || open.All(a => Candidates(scene, a, k).Count >= _cfg.MixFor(RankOf(scene)).Count)).ToList();
        var kind = state.Played.Count == 0 || !kinds.Any(k => k > state.LastKind) ? kinds[0] : kinds.First(k => k > state.LastKind);
        // The least played with this kind: taking turns alone would tie each kind to one arrangement.
        string arrangement = open.OrderBy(a => Times(kind, a)).ThenBy(a => Times(null, a)).First();
        bool evening = IsEveningNext(state);
        return new(scene, kind, arrangement, evening, false, DoublesLeft > 0,
            !_state.Scenes.Any(s => s.Played.Any(p => p.Kind == kind)), evening && _state.Scenes.All(s => s.SinceLamps == 0));
    }

    bool IsTutorial(string scene) => !_state.TutorialDone && scene == _scenes[0].name && _cfg.Tutorial.Length > 0
        && _cfg.Tutorial.All(l => TargetIn(scene, _scenes[0].arrangements[0], WishKind.Pictures, l.Thing, []) != null);

    // The first visit after the repair is one: the player has just paid for it.
    bool IsEveningNext(SceneState state) => IsRepaired(state.Name, _cfg.EveningRepair) && state.SinceLamps % _cfg.EveningEvery == 0;

    Visit NewVisit(VisitPlan plan, uint seed)
    {
        FillSniffs("a new visit");
        seed = Math.Max(1, seed);
        var v = new Visit
        {
            Scene = plan.Scene, Arrangement = plan.Arrangement, Version = SceneOf(plan.Scene).VersionOf(plan.Arrangement),
            Kind = plan.Kind, Evening = plan.Evening, Tutorial = plan.Tutorial, Seed = seed, Random = seed,
        };
        var passengers = _cfg.Passengers.ToList();
        if (!plan.Tutorial) Shuffle(v, passengers);
        v.Passengers.AddRange(passengers.Take(_cfg.PassengersPerVisit));
        if (plan.Tutorial) foreach (var l in _cfg.Tutorial.OrderBy(l => l.Lesson)) v.Wishes.Add(new Wish { Thing = l.Thing, Lesson = l.Lesson });
        else foreach (string thing in Pick(v)) v.Wishes.Add(new Wish { Thing = thing });
        for (int i = 0; i < v.Wishes.Count; i++) v.Wishes[i].Owner = i * v.Passengers.Count / v.Wishes.Count;
        return v;
    }

    record struct Candidate(string Thing, float Seconds, Difficulty Difficulty, bool Again);

    // What can be asked for, with words and outlines one for each word. Again = it was asked for in the last visit.
    List<Candidate> Candidates(string sceneName, string arrangement, WishKind kind)
    {
        var (scene, asked, found) = (SceneOf(sceneName), StateOf(sceneName).Asked, new List<Candidate>());
        foreach (var layer in scene.layers)
        {
            if (!layer.HasThing || !IsPlaced(sceneName, arrangement, layer) || scene.ThingOf(layer.thing) is not { oddity: false } thing) continue;
            if (!string.IsNullOrEmpty(layer.inside) && RankOf(sceneName) < _cfg.InsideFromRank) continue;
            if (kind == WishKind.Descriptions && string.IsNullOrEmpty(thing.clue)) continue;
            var difficulty = _cfg.DifficultyOf(layer);
            if (difficulty == Difficulty.TooHard) continue;
            float seconds = _cfg.SecondsFor(layer);
            bool again = asked.Any(a => Answers(scene, kind, a, thing));
            int same = found.FindIndex(c => Answers(scene, kind, c.Thing, thing));
            if (same < 0) found.Add(new(thing.name, seconds, difficulty, again));
            else if (seconds < found[same].Seconds) found[same] = new(thing.name, seconds, difficulty, again);
        }
        return found;
    }

    // In the order they are shown. All slots start with the easiest, so the first find comes soon, but some easy ones are kept for the end.
    List<string> Pick(Visit v)
    {
        var left = Candidates(v.Scene, v.Arrangement, v.Kind);
        var mix = _cfg.MixFor(RankOf(v.Scene));
        int[] missing = [mix.Easy, mix.Middle, mix.Hard];
        var picked = new List<Candidate>();
        bool Take(int difficulty)
        {
            var fitting = left.FindAll(c => (int)c.Difficulty == difficulty);
            if (fitting.Any(c => !c.Again)) fitting.RemoveAll(c => c.Again);
            if (fitting.Count == 0) return false;
            picked.Add(fitting[Roll(v, fitting.Count)]);
            left.Remove(picked[^1]);
            return true;
        }
        for (int d = 0; d < missing.Length; d++)
            while (missing[d] > 0 && Take(d)) missing[d]--;
        // Too few of one difficulty: the nearest instead.
        for (int d = 0; d < missing.Length; d++)
            foreach (int other in Enumerable.Range(0, missing.Length).OrderBy(o => Math.Abs(o - d)))
                while (missing[d] > 0 && Take(other)) missing[d]--;

        var things = picked.OrderBy(c => c.Seconds).Select(c => c.Thing).ToList();
        int ends = Math.Min(_cfg.EasyEnds, things.Count / 2);
        // With too few easy ones the end matters more than the start.
        var last = things.Skip(picked.Count(c => c.Difficulty == Difficulty.Easy) < 2 * ends ? 0 : ends).Take(ends).ToList();
        var others = things.Except(last).ToList();
        var later = others.Skip(_cfg.Slots).ToList();
        Shuffle(v, later);
        return [.. others.Take(_cfg.Slots), .. later, .. last];
    }

    // ---- What lies where

    static bool Answers(SceneData scene, WishKind kind, string wished, ThingData thing) =>
        kind is WishKind.Words or WishKind.Outlines ? scene.ThingOf(wished) is { } asked && asked.SameWord(thing) : wished == thing.name;

    bool IsPlaced(string scene, string arrangement, LayerData layer) =>
        layer.IsIn(arrangement) && (string.IsNullOrEmpty(layer.needs) || IsRepaired(scene, layer.needs))
        && (string.IsNullOrEmpty(layer.repair) || IsRepaired(scene, layer.repair) == layer.done);

    // The easiest thing that fits a wish, also in a closed part.
    LayerData? TargetIn(string sceneName, string arrangement, WishKind kind, string wished, List<string> gone)
    {
        var scene = SceneOf(sceneName);
        LayerData? best = null;
        foreach (var layer in scene.layers)
            if (layer.HasThing && !gone.Contains(layer.thing) && IsPlaced(sceneName, arrangement, layer) && scene.ThingOf(layer.thing) is { oddity: false } thing
                && Answers(scene, kind, wished, thing) && (best == null || _cfg.SecondsFor(layer) < _cfg.SecondsFor(best))) best = layer;
        return best;
    }

    // Whether a layer of the visit's scene is in the picture now.
    public bool IsShown(LayerData layer)
    {
        if (_visit is not { } v) return false;
        return IsPlaced(v.Scene, v.Arrangement, layer)
            && (string.IsNullOrEmpty(layer.inside) || v.Open.Contains(layer.inside))
            && (string.IsNullOrEmpty(layer.part) || v.Open.Contains(layer.part) == layer.open)
            && !(layer.HasThing && (v.Found.Contains(layer.thing) || StateOf(v.Scene).Oddities.Contains(layer.thing)));
    }

    // Whether it is in the picture while nobody plays: the first arrangement, untouched. For a look at a repair.
    public bool IsShownAtRest(string scene, LayerData layer) => IsPlaced(scene, SceneOf(scene).arrangements[0], layer)
        && string.IsNullOrEmpty(layer.inside) && (string.IsNullOrEmpty(layer.part) || !layer.open) && !(layer.HasThing && StateOf(scene).Oddities.Contains(layer.thing));

    // ---- Numbers by chance. Xorshift: its state is one number that can be saved.

    static uint Roll(ref uint random)
    {
        uint x = random;
        x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        return random = x;
    }

    static int Roll(Visit v, int below) => (int)(Roll(ref v.Random) % (uint)below);

    static void Shuffle(Visit v, List<string> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Roll(v, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
