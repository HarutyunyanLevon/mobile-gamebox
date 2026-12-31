namespace Gamebox.Hidden.Rules;

// The visit on the screen.
public partial class HiddenGame
{
    Visit? _visit;
    SceneData _scene = null!; // of the visit
    bool _over, _touched;
    readonly float[] _wait; // seconds until a slot takes its next wish
    readonly List<float> _misses = [];
    float _bar, _quiet, _lost; // seconds: since the combo bar was full, since the last find, since the last find or opened part
    int _chosen, _helped; // slots, -1 = none
    Lesson? _lesson;

    public Visit? Visit => _visit; // also when it is over, until Leave or the next one
    public bool IsPlaying => _visit != null && !_over;
    public float ComboBar => _visit is { Combo: > 0 } ? 1 - _bar / _cfg.ComboSeconds : 0; // 1 = full
    public float PauseLeft => _visit?.Pause ?? 0;
    public int Chosen => _chosen;
    public float RushLeft => _visit is { Rush: true } v ? Math.Max(0, _cfg.RushSeconds - v.Seconds) : 0;

    // Null = the slot is empty for the moment, or for good.
    public Wish? WishAt(int slot)
    {
        if (_visit == null) return null;
        foreach (var w in _visit.Wishes)
            if (w.Slot == slot && !w.Found) return w;
        return null;
    }

    public string OwnerOf(Wish wish) => _visit!.Passengers[wish.Owner];

    // By the model, for a normal player who looks only for this.
    public float ModelSeconds(Wish wish)
    {
        if (_visit is not { } v || TargetOf(wish) is not { } layer) return 0;
        int known = StateOf(v.Scene).Played.Where(p => p.Arrangement == v.Arrangement).Sum(p => p.Count);
        return _cfg.SecondsFor(layer) * (_cfg.RuleOf(v.Kind)?.Slower ?? 1) * (v.Evening ? _cfg.ModelEvening : 1)
            * Math.Max(_cfg.ModelKnownLeast, MathF.Pow(_cfg.ModelKnown, known));
    }

    // The layer to find for a wish, also in a closed part.
    public LayerData? TargetOf(Wish wish) => _visit is { } v ? TargetIn(v.Scene, v.Arrangement, v.Kind, wish.Thing, v.Found) : null;

    void Enter(Visit visit)
    {
        (_visit, _scene, _over, _touched, _lesson) = (visit, SceneOf(visit.Scene), false, false, null);
        (_bar, _quiet, _lost, _chosen, _helped) = (0, 0, 0, -1, -1);
        _misses.Clear();
        Array.Clear(_wait, 0, _wait.Length);
        foreach (var w in visit.Wishes)
        {
            if (w.Found || w.Slot < 0) continue;
            if (w.Slot >= _cfg.Slots) w.Slot = -1; // there were more
            else Show(w, w.Slot);
        }
        FillSlots();
        _changed();
    }

    void Show(Wish wish, int slot)
    {
        wish.Slot = slot;
        if (_visit!.Tutorial && _lesson != wish.Lesson)
        {
            _lesson = wish.Lesson;
            Events.Add(new LessonStarted(wish.Lesson));
        }
        Events.Add(new WishShown(slot, wish));
    }

    void FillSlots()
    {
        for (int slot = 0; slot < _wait.Length; slot++)
        {
            if (_wait[slot] > 0 || WishAt(slot) != null) continue;
            if (NextWish() is not { } wish) return;
            Show(wish, slot);
        }
    }

    Wish? NextWish()
    {
        Wish? open = null;
        foreach (var w in _visit!.Wishes)
        {
            if (w.Found) continue;
            open ??= w;
            if (w.Slot < 0) return w.Lesson == open.Lesson ? w : null; // a lesson waits for the one before
        }
        return _visit.Rush ? RushWish() : null;
    }

    // Never ends: when all are found, the things come back.
    Wish? RushWish()
    {
        var v = _visit!;
        var all = Candidates(v.Scene, v.Arrangement, v.Kind).FindAll(c => !v.Wishes.Any(w => !w.Found && w.Thing == c.Thing));
        var left = all.FindAll(c => !v.Found.Contains(c.Thing));
        if (left.Count == 0) { v.Found.Clear(); left = all; }
        if (left.Count == 0) return null;
        var mix = _cfg.MixFor(RankOf(v.Scene));
        int roll = Roll(v, mix.Count);
        var difficulty = roll < mix.Easy ? Difficulty.Easy : roll < mix.Easy + mix.Middle ? Difficulty.Middle : Difficulty.Hard;
        if (left.Exists(c => c.Difficulty == difficulty)) left.RemoveAll(c => c.Difficulty != difficulty);
        var wish = new Wish { Thing = left[Roll(v, left.Count)].Thing, Owner = Roll(v, v.Passengers.Count) };
        v.Wishes.RemoveAll(w => w.Found);
        v.Wishes.Add(wish);
        return wish;
    }

    // Once per frame of play: not while a window is open.
    public void Tick(float dt)
    {
        if (!IsPlaying || (_visit!.Rush && !_touched)) return;
        var v = _visit;
        v.Seconds += dt;
        if (v.Rush && v.Seconds >= _cfg.RushSeconds) { FinishRush(v); return; }
        v.Pause = Math.Max(0, v.Pause - dt);

        _bar += dt;
        while (_bar >= _cfg.ComboSeconds)
        {
            _bar -= _cfg.ComboSeconds;
            SetCombo(v.Combo - 1);
        }

        if (v.Sniffs < _cfg.Sniffs)
        {
            int second = (int)v.SniffWait;
            v.SniffWait += dt;
            if ((int)v.SniffWait != second) _changed();
        }
        while (v.SniffWait >= _cfg.SniffSeconds)
        {
            v.SniffWait = v.Sniffs + 1 < _cfg.Sniffs ? v.SniffWait - _cfg.SniffSeconds : 0;
            Events.Add(new SniffCame(++v.Sniffs));
            _changed();
        }

        for (int i = 0; i < _wait.Length; i++) _wait[i] = Math.Max(0, _wait[i] - dt);
        FillSlots();

        float before = _lost;
        _quiet += dt;
        _lost += dt;
        bool Passed(float seconds) => before < seconds && _lost >= seconds;
        if (Passed(_cfg.WagSeconds)) Events.Add(new DogWagged());
        if (Passed(_cfg.HelpSeconds)) Help(_helped = EasiestSlot(), hop: false);
        if (Passed(_cfg.HopSeconds)) Help(_helped, hop: true);
    }

    void SetCombo(int combo)
    {
        combo = Math.Clamp(combo, 0, _cfg.MaxCombo);
        if (combo == _visit!.Combo) return;
        _visit.Combo = combo;
        Events.Add(new ComboChanged(combo));
    }

    // ---- Taps

    // Any finger on the scene: starts the clock of a rush hour.
    public void Touch() => _touched = true;

    // pxPerDp = pixels of the scene for each dp of the screen, at the zoom of now.
    public TapResult Tap(Vector2 at, float pxPerDp)
    {
        if (!IsPlaying) return TapResult.Nothing;
        Touch();
        var v = _visit!;
        if (v.Pause > 0) return TapResult.Paused;
        var layers = _scene.layers;

        for (int i = layers.Length - 1; i >= 0; i--)
            if (layers[i].HasThing && layers[i].Contains(at) && WantedBy(layers[i]) is { } wish) return Find(wish, layers[i], pxPerDp);

        for (int i = layers.Length - 1; i >= 0; i--)
            if (layers[i].HasThing && layers[i].Contains(at) && IsShown(layers[i]) && _scene.ThingOf(layers[i].thing) is { oddity: true } odd) return TakeOddity(v, odd);

        foreach (var part in _scene.parts)
        {
            if (!part.Contains(at, v.Arrangement) || v.Open.Contains(part.name)) continue;
            return part.name == _cfg.CatPart ? Stroke(v) : Open(v, part.name);
        }

        LayerData? near = null;
        float nearest = _cfg.ReachDp * pxPerDp;
        for (int i = layers.Length - 1; i >= 0; i--)
        {
            if (!layers[i].HasThing || WantedBy(layers[i]) == null) continue;
            float distance = layers[i].DistanceTo(at);
            if (distance > nearest || (distance == nearest && near != null)) continue;
            (near, nearest) = (layers[i], distance);
        }
        if (near != null) return Find(WantedBy(near)!, near, pxPerDp);

        for (int i = layers.Length - 1; i >= 0; i--)
            if (layers[i].HasThing && layers[i].Contains(at) && IsShown(layers[i]) && AlikeOf(layers[i]) is { } mine)
            {
                var (thing, wanted) = (_scene.ThingOf(layers[i].thing)!, _scene.ThingOf(mine.Thing)!);
                string trait = wanted.traits?.FirstOrDefault(t => !(thing.traits ?? []).Contains(t)) ?? wanted.colour ?? "";
                Events.Add(new CloseMiss(thing.name, mine.Slot, OwnerOf(mine), trait, at));
                Miss(v);
                return TapResult.Close;
            }

        Events.Add(new Missed(at));
        Miss(v);
        return TapResult.Missed;
    }

    // The wish on the list that a layer in the picture answers.
    Wish? WantedBy(LayerData layer)
    {
        if (!IsShown(layer) || _scene.ThingOf(layer.thing) is not { oddity: false } thing) return null;
        foreach (var w in _visit!.Wishes)
            if (w.Slot >= 0 && !w.Found && Answers(_scene, _visit.Kind, w.Thing, thing)) return w;
        return null;
    }

    // The wish on the list whose thing looks like this one.
    Wish? AlikeOf(LayerData layer)
    {
        if (_scene.ThingOf(layer.thing) is not { } thing) return null;
        foreach (var w in _visit!.Wishes)
            if (w.Slot >= 0 && !w.Found && _scene.ThingOf(w.Thing)!.IsAlike(thing)) return w;
        return null;
    }

    TapResult Find(Wish wish, LayerData layer, float pxPerDp)
    {
        var v = _visit!;
        float model = ModelSeconds(wish), seconds = _quiet;
        bool own = wish.Help == 0 && !v.Tutorial;
        int combo = own ? Math.Min(_cfg.MaxCombo, v.Combo + 1) : v.Combo;
        int points = own ? _cfg.PointsPerCombo * combo : _cfg.HelpedPoints;
        wish.Found = true;
        v.Found.Add(layer.thing);
        v.Finds++;
        v.Points += points;
        (_bar, _quiet, _lost, _helped) = (0, 0, 0, -1);
        if (_chosen == wish.Slot) _chosen = -1;
        if (v.Tutorial) Array.Fill(_wait, _cfg.SlotPause);
        else _wait[wish.Slot] = _cfg.SlotPause;

        Events.Add(new Found(wish.Slot, wish, layer.thing, layer.Middle, points, combo, seconds, model, _scene.PxPerDp / pxPerDp));
        SetCombo(combo);
        if (!v.Rush)
        {
            if (v.Wishes.TrueForAll(w => w.Owner != wish.Owner || w.Found)) Events.Add(new PassengerDone(wish.Owner, OwnerOf(wish)));
            if (v.Wishes.TrueForAll(w => w.Found)) Finish(v);
        }
        _changed();
        return TapResult.Found;
    }

    TapResult Open(Visit v, string part)
    {
        v.Open.Add(part);
        (_lost, _helped) = (0, -1); // there is something new to look at
        Events.Add(new Opened(part));
        _changed();
        return TapResult.Opened;
    }

    TapResult Stroke(Visit v)
    {
        var state = StateOf(v.Scene);
        int coins = v.Rush || state.CatPaid ? 0 : _cfg.CatCoins;
        if (coins > 0)
        {
            state.CatPaid = true;
            _purse.Add(coins, "the cat");
            _changed();
        }
        Events.Add(new CatFound(coins));
        return TapResult.Cat;
    }

    TapResult TakeOddity(Visit v, ThingData thing)
    {
        StateOf(v.Scene).Oddities.Add(thing.name);
        _purse.Add(_cfg.OddityCoins, "an oddity");
        Events.Add(new OddityFound(thing.name, _cfg.OddityCoins));
        _changed();
        return TapResult.Oddity;
    }

    void Miss(Visit v)
    {
        if (v.Tutorial) return;
        _misses.RemoveAll(at => at < v.Seconds - _cfg.SpamSeconds);
        _misses.Add(v.Seconds);
        if (_misses.Count < _cfg.SpamMisses) return;
        _misses.Clear();
        v.Pause = Math.Min(_cfg.SpamPauseMost, _cfg.SpamPause + _cfg.SpamPauseMore * v.Calms++);
        Events.Add(new Calmed(OldestSlot() is var slot && WishAt(slot) is { } wish ? OwnerOf(wish) : v.Passengers[0], v.Pause));
        SetCombo(0);
        _changed();
    }

    // ---- Hints

    // The wish that the next sniff goes for. The same one again, or -1, takes it back.
    public void Choose(int slot) => _chosen = slot == _chosen || WishAt(slot) == null ? -1 : slot;

    // False = there is no sniff left, or nothing to look for.
    public bool Sniff()
    {
        if (!IsPlaying) return false;
        var v = _visit!;
        int slot = _chosen >= 0 ? _chosen : OldestSlot();
        if (WishAt(slot) is not { } wish) return false;
        if (!v.Tutorial && !EndlessSniffs)
        {
            if (v.Sniffs == 0) return false;
            v.Sniffs--;
        }
        Events.Add(new Hinted(HintFor(wish, hop: wish.Help > 0), v.Sniffs));
        _changed();
        return true;
    }

    int OldestSlot()
    {
        foreach (var w in _visit!.Wishes)
            if (w.Slot >= 0 && !w.Found) return w.Slot;
        return -1;
    }

    int EasiestSlot()
    {
        var shown = _visit!.Wishes.Where(w => w.Slot >= 0 && !w.Found).ToList();
        return shown.Count == 0 ? -1 : shown.OrderBy(ModelSeconds).First().Slot;
    }

    void Help(int slot, bool hop)
    {
        if (WishAt(slot) is not { } wish) return;
        Events.Add(new HelpGiven(HintFor(wish, hop)));
        _changed();
    }

    // Help fills the combo bar when it comes, so nobody loses a step while following it.
    Hint HintFor(Wish wish, bool hop)
    {
        wish.Help++;
        _bar = 0;
        var v = _visit!;
        var layer = TargetOf(wish)!;
        float radius = _cfg.CircleDp * _scene.PxPerDp;
        if (!string.IsNullOrEmpty(layer.inside) && !v.Open.Contains(layer.inside) && _scene.PartOf(layer.inside) is { } part)
            return new(wish.Slot, layer.thing, part.name, part.Middle, Math.Max(radius, Math.Max(part.w, part.h) / 2), hop);
        float angle = Roll(v, 360) * MathF.PI / 180, off = radius * _cfg.CircleOff * Roll(v, 101) / 100;
        return new(wish.Slot, layer.thing, "", layer.Middle + off * new Vector2(MathF.Cos(angle), MathF.Sin(angle)), radius, hop);
    }

    // ---- Ends

    void Finish(Visit v)
    {
        var state = StateOf(v.Scene);
        int stars = v.Tutorial ? _cfg.TutorialStars : _cfg.StarsFor(v.Points), rank = RankOf(v.Scene);
        bool twice = !v.Tutorial && DoublesLeft > 0;
        int coins = v.Tutorial ? _cfg.TutorialCoins : (_cfg.VisitCoins + _cfg.StarCoins * stars) * (twice ? 2 : 1);
        if (v.Tutorial) _state.TutorialDone = true;
        else _state.VisitsToday++;

        // A visit from before the lamps does not take the first evening away.
        if (IsRepaired(v.Scene, _cfg.EveningRepair) && (v.Evening || !IsEveningNext(state))) state.SinceLamps++;
        state.Stars += stars;
        state.LastKind = v.Kind;
        state.Asked = [.. v.Wishes.Select(w => w.Thing)];
        state.CatPaid = false;
        var played = state.Played.Find(p => p.Kind == v.Kind && p.Arrangement == v.Arrangement);
        if (played == null) state.Played.Add(played = new Played { Kind = v.Kind, Arrangement = v.Arrangement });
        played.Count++;
        _state.Visit = new Visit();
        _over = true;

        int ranks = RankOf(v.Scene) - rank;
        _purse.Add(coins + ranks * _cfg.RankCoins, "a visit");
        Events.Add(new VisitFinished(v, stars, coins, twice));
        for (int i = 1; i <= ranks; i++) Events.Add(new RankUp(v.Scene, rank + i, _cfg.RankCoins));
    }

    void FinishRush(Visit v)
    {
        var state = StateOf(v.Scene);
        bool best = v.Finds > state.RushBest;
        int coins = RushPays ? v.Finds * _cfg.RushCoins : 0;
        if (best) state.RushBest = v.Finds;
        if (coins > 0)
        {
            _state.RushPaid = true;
            _purse.Add(coins, "a rush");
        }
        _over = true;
        Events.Add(new RushFinished(v.Scene, v.Finds, coins, best));
        _changed();
    }
}
