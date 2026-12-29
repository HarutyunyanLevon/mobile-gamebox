namespace Gamebox.Tiles.Rules;

public enum Result { Playing, Won, Lost }

public enum TilesEventKind { Took, Cleared, Undone, PutOut, Shuffled, Refused }

// Something that happened to a tile. Only Cleared has three, Shuffled has none.
public readonly record struct TilesEvent(TilesEventKind Kind, int Tile = -1, int Second = -1, int Third = -1);

// A pile of tiles and a tray. Each action changes the state at once and adds what happened to Events.
public partial class TilesGame
{
    public const int Triple = 3;

    readonly TilesConfig _cfg;
    readonly TileLevel _level;
    readonly TilesState _state;
    readonly Action _changed;
    Bits _gone; // from the pile

    // seed is only for a state that is new, or was dealt for another layout.
    public TilesGame(TilesConfig cfg, TileLevel level, TilesState state, uint seed, Action? changed = null)
    {
        (_cfg, _level, _state, _changed) = (cfg, level, state, changed ?? (() => { }));
        Pile = new Pile(level.Spots);
        if (state.Random == 0 || state.Pile != Pile.Id) Start(seed);
        for (int i = 0; i < Pile.Count; i++)
        {
            if (state.Places[i] != Place.Pile) _gone = _gone.With(i);
            if (state.Places[i] is Place.Pile or Place.Out) Left++;
        }
    }

    public Pile Pile { get; }
    public List<TilesEvent> Events { get; } = []; // the reader clears it
    public uint Seed => _state.Seed;
    public int Slots => _cfg.Slots;
    public int Left { get; private set; } // tiles that are not taken yet
    public IReadOnlyList<int> Tray => _state.Tray; // equal kinds side by side
    public IReadOnlyList<int> Out => _state.Out;
    public int KindOf(int tile) => _state.Kinds[tile];
    public Place PlaceOf(int tile) => _state.Places[tile];
    public Result Result => Left == 0 ? Result.Won : _state.Tray.Count >= _cfg.Slots ? Result.Lost : Result.Playing;

    // Blockers: a tile that is frozen, chained and so on says no here, and what opens it is counted in Tap.
    public bool IsFree(int tile) => _state.Places[tile] == Place.Out || Pile.IsFree(tile, _gone);
    public bool IsSeen(int tile) => _state.Places[tile] == Place.Out || Pile.IsSeen(tile, _gone);

    void Start(uint seed)
    {
        _state.Seed = _state.Random = seed == 0 ? 1 : seed;
        _state.Pile = Pile.Id;
        _state.Kinds = Dealer.Deal(_level, Pile, _cfg.Slots, ref _state.Random).Kinds;
        _state.Places = new Place[Pile.Count];
        _state.Tray.Clear(); _state.Out.Clear(); _state.Takes.Clear();
        _changed();
    }

    // The tile of the pile under a finger, in half tiles, or -1. A free one within slack goes before a covered one that is hit.
    public int TileAt(float x, float y, float slack)
    {
        int hit = -1, near = -1;
        float nearest = slack;
        for (int i = Pile.Count - 1; i >= 0; i--)
        {
            int tile = Pile.DrawOrder[i];
            if (_state.Places[tile] != Place.Pile) continue;
            var spot = Pile.Spots[tile];
            float away = Math.Max(Math.Max(spot.X - x, x - spot.X - Pile.TileSize), Math.Max(spot.Y - y, y - spot.Y - Pile.TileSize));
            if (away <= 0 && hit < 0)
            {
                if (IsFree(tile)) return tile;
                hit = tile;
            }
            else if (away > 0 && away <= nearest && IsFree(tile)) (near, nearest) = (tile, away);
        }
        return near >= 0 ? near : hit;
    }

    public bool Tap(int tile)
    {
        if (Result != Result.Playing || _state.Places[tile] is Place.Tray or Place.Gone) return false;
        if (!IsFree(tile))
        {
            Events.Add(new(TilesEventKind.Refused, tile));
            return false;
        }
        MoveToTray(tile);
        _changed();
        return true;
    }

    // Beside its own kind, and three of a kind clear: so a tile that fills the tray lives if it clears.
    void MoveToTray(int tile)
    {
        var tray = _state.Tray;
        _state.Takes.Add(new Take { Tile = tile, FromOut = _state.Out.Remove(tile) });
        (_state.Places[tile], _gone) = (Place.Tray, _gone.With(tile));
        Left--;
        int at = tray.Count;
        while (at > 0 && KindOf(tray[at - 1]) != KindOf(tile)) at--;
        if (at == 0) at = tray.Count;
        tray.Insert(at, tile);
        Events.Add(new(TilesEventKind.Took, tile));

        int first = at - Triple + 1;
        if (first < 0 || KindOf(tray[first]) != KindOf(tile)) return;
        Events.Add(new(TilesEventKind.Cleared, tray[first], tray[first + 1], tray[first + 2]));
        for (int i = first; i <= at; i++)
        {
            _state.Places[tray[i]] = Place.Gone;
            Forget(tray[i]);
        }
        tray.RemoveRange(first, Triple);
    }

    void Forget(int tile)
    {
        for (int i = _state.Takes.Count - 1; i >= 0; i--)
            if (_state.Takes[i].Tile == tile) _state.Takes.RemoveAt(i);
    }

    // The last taken tile that is still in the tray goes back to where it was.
    public bool Undo()
    {
        if (Result != Result.Playing || _state.Takes.Count == 0) return false;
        var (tile, fromOut) = (_state.Takes[^1].Tile, _state.Takes[^1].FromOut);
        _state.Takes.RemoveAt(_state.Takes.Count - 1);
        _state.Tray.Remove(tile);
        if (fromOut) PutOut(tile);
        else (_state.Places[tile], _gone) = (Place.Pile, _gone.Without(tile));
        Left++;
        Events.Add(new(TilesEventKind.Undone, tile));
        _changed();
        return true;
    }

    void PutOut(int tile)
    {
        _state.Out.Add(tile);
        _state.Places[tile] = Place.Out;
    }

    // The first tiles of the tray go beside the pile.
    public bool TakeOut() => Result == Result.Playing && Empty();

    // The same after a loss.
    public bool Continue() => Result == Result.Lost && Empty();

    bool Empty()
    {
        if (_state.Tray.Count == 0) return false;
        int count = Math.Max(_cfg.TakeOut, _state.Tray.Count - _cfg.Slots + 1); // more if a new config made the tray smaller
        for (; count > 0 && _state.Tray.Count > 0; count--)
        {
            int tile = _state.Tray[0];
            _state.Tray.RemoveAt(0);
            Forget(tile);
            PutOut(tile);
            Left++;
            Events.Add(new(TilesEventKind.PutOut, tile));
        }
        _changed();
        return true;
    }

    // The tiles that are left change faces so that the level can be won from here.
    // False = nothing could: the tray is one tile from full and holds no pair.
    public bool Shuffle()
    {
        if (Result != Result.Playing) return false;
        var gone = _gone;
        foreach (int tile in _state.Out) gone = gone.Without(tile); // as if they still lay in the pile: harder than it is
        if (Dealer.DealAgain(Pile, gone, _state.Kinds, _state.Tray.ConvertAll(KindOf), _level.Tangle, _cfg.Slots, ref _state.Random) == null) return false;
        Events.Add(new(TilesEventKind.Shuffled));
        _changed();
        return true;
    }

    // Completes the triple that the tray holds most of, or the first free tile's, with tiles from anywhere in the pile.
    public bool Magnet()
    {
        if (Result != Result.Playing) return false;
        var (kind, held) = (-1, 0);
        for (int i = 0, run = 0; i < _state.Tray.Count; i++)
        {
            run = i > 0 && KindOf(_state.Tray[i]) == KindOf(_state.Tray[i - 1]) ? run + 1 : 1;
            if (run > held) (kind, held) = (KindOf(_state.Tray[i]), run);
        }
        for (int i = 0; kind < 0; i++) if (IsFree(i)) kind = KindOf(i);
        for (int i = Pile.Count - 1; i >= 0 && held < Triple; i--) // from the top
        {
            int tile = Pile.DrawOrder[i];
            if (KindOf(tile) != kind || _state.Places[tile] is Place.Tray or Place.Gone) continue;
            MoveToTray(tile);
            held++;
        }
        _changed();
        return true;
    }
}
