namespace Gamebox.Hidden.Rules;

// What only cheats use. To save and load one visit, keep a copy of Visit and give it to Load.
public partial class HiddenGame
{
    public bool EndlessSniffs { get; set; }
    public bool AllScenes { get; set; } // are open

    // A new visit as asked, null = as planned. The same seed brings the same visit until one is finished.
    public void StartAs(string scene, WishKind? kind = null, string? arrangement = null, bool? evening = null, uint? seed = null)
    {
        var plan = Plan(scene);
        plan = plan with { Kind = kind ?? plan.Kind, Arrangement = arrangement ?? plan.Arrangement, Evening = evening ?? plan.Evening, Tutorial = false };
        _state.Visit = NewVisit(plan, seed ?? Roll(ref _state.Random));
        _state.TutorialDone = true;
        _state.LastScene = scene;
        Enter(_state.Visit);
    }

    public bool Load(Visit visit)
    {
        if (!CanGoOn(visit)) return false;
        _state.Visit = visit;
        _state.LastScene = visit.Scene;
        Enter(visit);
        return true;
    }

    public void BreakOff()
    {
        Leave();
        _state.Visit = new Visit();
        _changed();
    }

    // The first visit is a normal one. A tutorial that was begun is gone, but not while it is played. False = there was nothing to skip.
    public bool SkipTutorial()
    {
        if (_state.TutorialDone || IsPlaying) return false;
        _state.TutorialDone = true;
        if (_state.Visit.Tutorial) _state.Visit = new Visit();
        _changed();
        return true;
    }

    // Also more than he can hold.
    public bool AddSniffs(int count)
    {
        if (!IsPlaying) return false;
        _visit!.Sniffs += count;
        _changed();
        return true;
    }

    public void FindWish(int slot)
    {
        if (!IsPlaying || WishAt(slot) is not { } wish || TargetOf(wish) is not { } layer) return;
        if (!string.IsNullOrEmpty(layer.inside) && !_visit!.Open.Contains(layer.inside)) Open(_visit, layer.inside);
        Find(wish, layer, _scene.PxPerDp);
    }

    public void FindNext() { if (IsPlaying) FindWish(OldestSlot()); }

    public void FinishNow()
    {
        if (!IsPlaying) return;
        if (_visit!.Rush) { FinishRush(_visit); return; }
        while (IsPlaying)
        {
            Array.Clear(_wait, 0, _wait.Length);
            FillSlots();
            FindNext();
        }
    }

    // False = nothing else is left.
    public bool SwapWish(int slot)
    {
        if (!IsPlaying || WishAt(slot) is not { } wish) return false;
        var v = _visit!;
        var others = Candidates(v.Scene, v.Arrangement, v.Kind)
            .FindAll(c => !v.Found.Contains(c.Thing) && !v.Wishes.Any(w => Answers(_scene, v.Kind, w.Thing, _scene.ThingOf(c.Thing)!)));
        if (others.Count == 0) return false;
        (wish.Thing, wish.Help) = (others[Roll(v, others.Count)].Thing, 0);
        Events.Add(new WishShown(slot, wish));
        _changed();
        return true;
    }

    public void SetEvening(bool on) { if (_visit is { } v) { v.Evening = on; _changed(); } }

    public void OpenParts()
    {
        if (!IsPlaying) return;
        foreach (var part in _scene.parts)
            if (part.name != _cfg.CatPart && !_visit!.Open.Contains(part.name)) Open(_visit, part.name);
    }

    public void AddRank(string scene)
    {
        if (NextRankStars(scene) is not { } stars) return;
        StateOf(scene).Stars = stars;
        Events.Add(new RankUp(scene, RankOf(scene), 0));
        _changed();
    }

    public void RepairFree(string scene) { if (NextRepair(scene) is { } next) Repair(scene, next.Name, 0); }

    public void ForgetOddities()
    {
        foreach (var s in _state.Scenes) s.Oddities.Clear();
        _changed();
    }

    public void ResetDay()
    {
        (_state.VisitsToday, _state.RushPaid) = (0, false);
        _changed();
    }
}
