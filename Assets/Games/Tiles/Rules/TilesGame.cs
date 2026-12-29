namespace Gamebox.Tiles.Rules;

public enum Result { Playing, Won, Lost }

public enum TilesEventKind
{
    Took, // Tile, Value = tiles in the tray with it
    Cleared, // three tiles, Value = Express, 0 = by a magnet
    Undone, PutOut, // Tile
    Shuffled,
    Refused, // Tile, Value = the Blocker that holds it, None = it is covered
    Holds, // Tile holds Second back, after Refused
    SealBroken, // Tile, Second = the cleared one beside it, -1 = by a magnet or the way out
    StringCut, // both ends; a tapped one comes first, and both Took follow
    EnvelopeOpened, EnvelopeClosed, InkDried, InkWetted, // Tile
    Courier, // Tile goes beside the pile, Value = 0, 1, 2
    WayOut, // nothing was free: the blockers that come off follow
    Won, Lost,
}

// Something that happened, in the order it happened.
public readonly record struct TilesEvent(TilesEventKind Kind, int Tile = -1, int Second = -1, int Third = -1, int Value = 0);

// A pile of tiles and a tray. Each action changes the state at once and adds what happened to Events.
public partial class TilesGame
{
    public const int Triple = 3;

    readonly TilesConfig _cfg;
    readonly TilesState _state;
    readonly Action _changed;
    TileLevel _level;
    Bits _gone; // from the pile
    Bits _open; // blockers that are off for good
    Bits _shut; // envelopes, as last told

    // seed is only for a state that is new, or was dealt for another layout.
    public TilesGame(TilesConfig cfg, TileLevel level, TilesState state, uint seed, Action? changed = null) : this(cfg, level, state, new Pile(level.Spots), seed, changed) { }

    internal TilesGame(TilesConfig cfg, TileLevel level, TilesState state, Pile pile, uint seed = 1, Action? changed = null)
    {
        (_cfg, _level, _state, Pile, _changed) = (cfg, level, state, pile, changed ?? (() => { }));
        if (!state.IsDealt || state.Pile != Pile.Id) Start(seed);
        for (int i = 0; i < Pile.Count; i++)
        {
            if (state.Places[i] != Place.Pile) _gone = _gone.With(i);
            if (state.Places[i] is Place.Pile or Place.Out) Left++;
        }
        foreach (int tile in state.Opened) _open = _open.With(tile);
        for (int i = 0; i < Pile.Count; i++) if (IsClosed(i)) _shut = _shut.With(i);
        FindWayOut();
    }

    public Pile Pile { get; private set; }
    public List<TilesEvent> Events { get; } = []; // the reader clears it
    public uint Seed => _state.Seed;
    public int Slots => _cfg.Slots;
    public int Left { get; private set; } // tiles that are not taken yet
    public int ToDeliver => Left + _state.Tray.Count; // not cleared yet
    public IReadOnlyList<int> Tray => _state.Tray; // equal kinds side by side
    public IReadOnlyList<int> Out => _state.Out;
    public int Taps => _state.Taps;
    public int Score => _state.Score;
    public int Stars => _level.StarsFor(Score); // if it is won now
    public int Express => _state.SinceClear < _cfg.ExpressWindow ? _state.Express : 0; // 0 = the next clear starts at 1
    public int Boosters => _state.Boosters; // used
    public int FreeTakeOuts => _state.FreeTakeOuts; // spent before those the player owns
    public bool CanContinue => Result == Result.Lost && !_state.Continued;
    public Result Result => Left == 0 ? Result.Won : _state.Tray.Count >= _cfg.Slots ? Result.Lost : Result.Playing;
    internal Bits Gone => _gone;

    public int KindOf(int tile) => _state.Kinds[tile];
    public int PictureOf(int tile) => KindOf(tile) is var kind && kind == TileLevel.GoldKind ? _cfg.GoldPicture : kind < _state.Pictures.Length ? _state.Pictures[kind] : kind;
    public Place PlaceOf(int tile) => _state.Places[tile];

    // What still holds a tile in the pile, also if it is covered. An envelope stays one, see IsClosed.
    public Blocker BlockerOn(int tile)
    {
        if (_state.Places[tile] != Place.Pile || _open.Has(tile)) return Blocker.None;
        var blocker = Pile.Spots[tile].Blocker;
        return blocker == Blocker.String && _state.Places[Pile.Partner(tile)] != Place.Pile ? Blocker.None : blocker;
    }

    public bool IsWet(int tile) => BlockerOn(tile) == Blocker.Ink && Pile.Spots[tile].Wet != ((_state.Taps & 1) == 1);
    public bool IsClosed(int tile) => BlockerOn(tile) == Blocker.Envelope && !Pile.IsUncovered(tile, _gone);
    public bool OpensSeal(int tile) => !Pile.Beside(tile).And(Pile.Seals).Except(_open).Empty; // it carries a drop of wax
    public bool IsSeen(int tile) => _state.Places[tile] == Place.Out || (Pile.IsSeen(tile, _gone) && !IsClosed(tile));
    public bool IsFree(int tile) => _state.Places[tile] == Place.Out || (Pile.IsUncovered(tile, _gone) && BlockerOn(tile) switch
    {
        Blocker.Seal => false,
        Blocker.String => Pile.IsUncovered(Pile.Partner(tile), _gone),
        Blocker.Ink => !IsWet(tile),
        _ => true,
    });

    void Start(uint seed)
    {
        _state.Seed = _state.Random = seed == 0 ? 1 : seed;
        _state.Pile = Pile.Id;
        (_state.Kinds, _state.Order) = Dealer.Deal(_level, Pile, _cfg.Slots, ref _state.Random, _cfg.Couriers);
        _state.Places = new Place[Pile.Count];
        _state.Tray.Clear(); _state.Out.Clear(); _state.Opened.Clear(); _state.Takes.Clear();
        (_state.Taps, _state.Express, _state.SinceClear, _state.Score, _state.Boosters, _state.Continued) = (0, 0, 0, 0, 0, false);
        _changed();
    }

    // The tile of the pile under a finger, in half tiles, or -1. A free one within slack goes before a covered one that is hit.
    // waiting = beside the pile already, but still seen in it.
    public int TileAt(float x, float y, float slack, Bits waiting = default)
    {
        int hit = -1, near = -1;
        float nearest = slack;
        for (int i = Pile.Count - 1; i >= 0; i--)
        {
            int tile = Pile.DrawOrder[i];
            if (_state.Places[tile] != Place.Pile && !waiting.Has(tile)) continue;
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
            Refuse(tile);
            return false;
        }
        int other = BlockerOn(tile) == Blocker.String ? Pile.Partner(tile) : -1;
        _state.SinceClear++;
        if (other >= 0) Events.Add(new(TilesEventKind.StringCut, tile, other));
        MoveToTray(tile, true);
        if (other >= 0) MoveToTray(other, true);
        TurnInk(1);
        Settle();
        return true;
    }

    void Refuse(int tile)
    {
        bool covered = !Pile.IsUncovered(tile, _gone);
        var blocker = covered ? Blocker.None : BlockerOn(tile);
        Events.Add(new(TilesEventKind.Refused, tile, Value: (int)blocker));
        var holders = covered ? Pile.CoveredBy(tile) : blocker == Blocker.Seal ? Pile.Beside(tile) : blocker == Blocker.String ? default(Bits).With(Pile.Partner(tile)) : default;
        for (int i = 0; i < Pile.Count; i++)
            if (holders.Has(i) && (covered ? !_gone.Has(i) : _state.Places[i] != Place.Gone)) Events.Add(new(TilesEventKind.Holds, i, tile));
    }

    // Beside its own kind, and three of a kind clear: so a tile that fills the tray lives if it clears.
    void MoveToTray(int tile, bool byTap)
    {
        var tray = _state.Tray;
        _state.Takes.Add(new Take { Tile = tile, Tap = _state.Taps + 1, FromOut = _state.Out.Remove(tile) });
        (_state.Places[tile], _gone) = (Place.Tray, _gone.With(tile));
        Left--;
        int at = tray.Count;
        while (at > 0 && KindOf(tray[at - 1]) != KindOf(tile)) at--;
        if (at == 0) at = tray.Count;
        tray.Insert(at, tile);
        Events.Add(new(TilesEventKind.Took, tile, Value: tray.Count));

        int first = at - Triple + 1;
        if (first >= 0 && KindOf(tray[first]) == KindOf(tile)) Clear(first, byTap);
    }

    void Clear(int first, bool byTap)
    {
        if (byTap) (_state.Express, _state.SinceClear) = (_state.SinceClear <= _cfg.ExpressWindow ? _state.Express + 1 : 1, 0);
        int express = byTap ? _state.Express : 0;
        _state.Score += _cfg.Points(express);
        var tray = _state.Tray;
        Events.Add(new(TilesEventKind.Cleared, tray[first], tray[first + 1], tray[first + 2], express));
        int kind = KindOf(tray[first]);
        for (int i = first; i < first + Triple; i++)
        {
            _state.Places[tray[i]] = Place.Gone;
            Forget(tray[i]);
            for (int seal = 0; seal < Pile.Count; seal++)
                if (BlockerOn(seal) == Blocker.Seal && Pile.Beside(seal).Has(tray[i])) Release(seal, tray[i]);
        }
        tray.RemoveRange(first, Triple);
        if (kind == TileLevel.GoldKind) SendCouriers();
    }

    void Forget(int tile)
    {
        for (int i = _state.Takes.Count - 1; i >= 0; i--)
            if (_state.Takes[i].Tile == tile) _state.Takes.RemoveAt(i);
    }

    // Each brings a covered tile out: of the kind that the tray holds most of and that still lacks some,
    // or, if it lacks nothing, of the kind of the highest covered one.
    void SendCouriers()
    {
        int spare = -1;
        for (int n = 0; n < _cfg.Couriers; n++)
        {
            int best = -1, most = 0;
            for (int i = 0, held; i < _state.Tray.Count; i += held)
            {
                int kind = KindOf(_state.Tray[i]);
                held = Held(kind);
                if (held > most && held + CountFree(kind) < Triple && HighestCovered(kind) is >= 0 and var tile) (best, most) = (tile, held);
            }
            if (best < 0)
            {
                if (spare < 0 && HighestCovered(-1) is >= 0 and var top) spare = KindOf(top);
                if (spare >= 0 && CountFree(spare) < Triple) best = HighestCovered(spare);
            }
            if (best < 0) return;
            PutOut(best);
            Events.Add(new(TilesEventKind.Courier, best, Value: n));
        }
    }

    int Held(int kind)
    {
        int n = 0;
        foreach (int tile in _state.Tray) if (KindOf(tile) == kind) n++;
        return n;
    }

    int CountFree(int kind)
    {
        int n = 0;
        for (int i = 0; i < Pile.Count; i++) if (KindOf(i) == kind && IsFree(i)) n++;
        return n;
    }

    // Without a blocker or in an envelope. -1 = any kind.
    int HighestCovered(int kind)
    {
        int best = -1;
        for (int i = 0; i < Pile.Count; i++)
            if (_state.Places[i] == Place.Pile && (kind < 0 || KindOf(i) == kind) && !Pile.IsUncovered(i, _gone) && BlockerOn(i) is Blocker.None or Blocker.Envelope
                && (best < 0 || Pile.Spots[i].Layer > Pile.Spots[best].Layer)) best = i;
        return best;
    }

    void PutOut(int tile)
    {
        _state.Out.Add(tile);
        (_state.Places[tile], _gone) = (Place.Out, _gone.With(tile));
    }

    void TurnInk(int taps)
    {
        _state.Taps += taps;
        for (int i = 0; i < Pile.Count; i++)
            if (BlockerOn(i) == Blocker.Ink) Events.Add(new(IsWet(i) ? TilesEventKind.InkWetted : TilesEventKind.InkDried, i));
    }

    // Takes a blocker off for good.
    void Release(int tile, int by = -1)
    {
        var blocker = BlockerOn(tile);
        if (blocker == Blocker.None) return;
        if (blocker == Blocker.Seal) Events.Add(new(TilesEventKind.SealBroken, tile, by));
        if (blocker == Blocker.Ink) Events.Add(new(TilesEventKind.InkDried, tile));
        if (blocker == Blocker.String)
        {
            Events.Add(new(TilesEventKind.StringCut, tile, Pile.Partner(tile)));
            Open(Pile.Partner(tile));
        }
        Open(tile);
    }

    void Open(int tile)
    {
        _open = _open.With(tile);
        _state.Opened.Add(tile);
    }

    // There is never a pile that cannot be tapped.
    void FindWayOut()
    {
        if (Result != Result.Playing) return;
        for (int i = 0; i < Pile.Count; i++) if (IsFree(i)) return;
        Events.Add(new(TilesEventKind.WayOut));
        for (int i = 0; i < Pile.Count; i++) if (Pile.IsUncovered(i, _gone)) Release(i);
    }

    // The end of every action.
    void Settle()
    {
        FindWayOut();
        for (int i = 0; i < Pile.Count; i++)
        {
            bool closed = IsClosed(i);
            if (closed == _shut.Has(i)) continue;
            _shut = closed ? _shut.With(i) : _shut.Without(i);
            Events.Add(new(closed ? TilesEventKind.EnvelopeClosed : TilesEventKind.EnvelopeOpened, i));
        }
        if (Result != Result.Playing) Events.Add(new(Result == Result.Won ? TilesEventKind.Won : TilesEventKind.Lost));
        _changed();
    }
}
