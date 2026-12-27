namespace Gamebox.Hidden.Rules;

// Plays with the model of the time to find a thing (docs/gamedev/games/hidden-object.md, 7). For the balance test and autoplay.
// It sniffs by itself but does not tap: whoever calls Step taps the place it returns.
public class Robot
{
    const float MoveSeconds = 1.5f; // from seeing a thing to tapping it
    const float CircleSeconds = 2; // to find it in the circle of a hint, or when it hops

    readonly HiddenGame _game;
    readonly Random _random;
    readonly Dictionary<Wish, float> _seconds = []; // the model is slow to ask in each frame
    LayerData? _seen;
    float _move;

    public float Slowness = 1; // times the model: 0.7 = quick, 1.6 = slow
    public float Misses = 0.1f; // the chance to tap something wrong first
    public float SniffAfter = 25; // seconds without a find

    float _quiet;
    int _finds;

    public Robot(HiddenGame game, uint seed) => (_game, _random) = (game, new Random((int)(seed & int.MaxValue)));

    // Call it after each Tick, with the same dt. The place it taps now, in pixels of the scene, or null.
    public Vector2? Step(float dt)
    {
        if (!_game.IsPlaying || _game.Visit is not { } visit) { (_seen, _quiet) = (null, 0); return null; }
        if (visit.Finds != _finds)
        {
            (_finds, _quiet) = (visit.Finds, 0);
            _seconds.Clear();
        }
        _quiet += dt;
        var scene = _game.SceneOf(visit.Scene);
        if (_seen != null)
        {
            if ((_move -= dt) > 0 || _game.PauseLeft > 0) return null;
            var (seen, wrong) = (_seen, _random.NextDouble() < Misses);
            // Something wrong first, or the part it lies in: then it needs another tap.
            _move = MoveSeconds;
            if (wrong) return WrongPlace(scene, seen);
            if (!_game.IsShown(seen) && scene.PartOf(seen.inside) is { } part && !visit.Open.Contains(part.name)) return part.Middle;
            _seen = null;
            return PlaceOn(seen);
        }

        // By chance, so that time already spent changes nothing: n things at once are found sqrt(n) times as quickly as one.
        var wishes = Enumerable.Range(0, _game.Config.Slots).Select(_game.WishAt).OfType<Wish>().ToArray();
        double roll = _random.NextDouble() * Math.Sqrt(wishes.Length);
        foreach (var wish in wishes)
        {
            if (!_seconds.TryGetValue(wish, out float seconds)) _seconds[wish] = seconds = _game.ModelSeconds(wish);
            if (wish.Help > 0) seconds = Math.Min(seconds, CircleSeconds);
            if ((roll -= dt / (seconds * Slowness)) >= 0) continue;
            (_seen, _move) = (_game.TargetOf(wish), MoveSeconds);
            return null;
        }
        if (_quiet >= SniffAfter && visit.Sniffs > 0 && wishes.All(w => w.Help == 0)) _game.Sniff();
        return null;
    }

    // The middle can be a hole in the picture: then the nearest corner of its outline.
    static Vector2 PlaceOn(LayerData l) => l.Contains(l.Middle) ? l.Middle
        : l.outlines.SelectMany(o => Enumerable.Range(0, o.points.Length / 2).Select(i => new Vector2(o.points[2 * i], o.points[2 * i + 1]))).OrderBy(p => Vector2.Distance(p, l.Middle)).First();

    // One that looks like it, else a place beside it.
    Vector2 WrongPlace(SceneData scene, LayerData seen)
    {
        var mine = scene.ThingOf(seen.thing)!;
        var alike = scene.layers.Where(l => l.HasThing && l != seen && _game.IsShown(l) && scene.ThingOf(l.thing)!.IsAlike(mine)).ToArray();
        return alike.Length > 0 ? PlaceOn(alike[_random.Next(alike.Length)]) : seen.Middle + new Vector2(seen.w + 40 * scene.PxPerDp, 0);
    }
}
