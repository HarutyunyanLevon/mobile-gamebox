namespace Gamebox.Merge.Rules;

// The coins are shared with the other games.
public interface IPurse
{
    int Coins { get; }
    void Add(int coins);
    bool TrySpend(int coins);
    bool TryTakeBack(int coins); // what was given by mistake: does not count as spent
}

// The flower shop. Each action changes the state at once and adds what happened to Events.
// Time comes from outside: utcNow for everything that waits, today for the flower of the day.
public partial class MergeGame
{
    readonly MergeConfig _cfg;
    readonly MergeState _state;
    readonly IPurse _purse;
    readonly Func<DateTime> _utcNow;
    readonly Func<int> _today;
    readonly Action _changed;
    int _day;
    (Cell Cell, Piece Piece, int Coins)? _sale;

    public MergeGame(MergeConfig cfg, MergeState state, IPurse purse, Func<DateTime> utcNow, Func<int> today, uint seed, Action? changed = null)
    {
        (_cfg, _state, _purse, _utcNow, _today, _changed) = (cfg, state, purse, utcNow, today, changed ?? (() => { }));
        Cells = [.. Enumerable.Range(0, cfg.Columns * cfg.Rows).Select(i => new Cell(i / cfg.Columns, i % cfg.Columns))];
        if (!state.Started) Start(seed);
        foreach (var spot in state.Spots)
            if (spot.Piece is { Kind: "" } || (spot.Piece is { } p && p.Level > cfg.LevelsOf(p.Kind))) spot.Piece = null; // also what has left the game
        if (state.Spots.Length != Cells.Length) Refit();
        state.BagSlots = Math.Max(state.BagSlots, cfg.BagSlots);
        state.Bag.RemoveAll(p => p.Level > cfg.LevelsOf(p.Kind));
        state.Gifts.RemoveAll(p => p.Level > cfg.LevelsOf(p.Kind));
        while (state.Served.Count < cfg.Customers.Length) state.Served.Add(0);
        Energy = new Refill(state.Energy, cfg.MaxEnergy, TimeSpan.FromSeconds(cfg.SecondsPerEnergy), utcNow, _changed, cfg.StartEnergy);
        _day = today();
        if (state.Orders.RemoveAll(o => o.Wants.Any(w => w.Level > cfg.LevelsOf(w.Kind))) > 0 || state.Orders.Count != cfg.Orders.Length) NewOrders();
        for (int i = 0; i < state.Orders.Count; i++)
        {
            if (state.Orders[i] is not { ComesAt: 0 } order) continue;
            if (!cfg.Customers.Contains(order.Customer)) order.Customer = NewCustomer(i);
            if (order.Coins == 0) SetPrice(order); // from before orders kept their price
        }
    }

    public MergeConfig Config => _cfg;
    public List<MergeEvent> Events { get; } = []; // the reader clears it
    public Refill Energy { get; }
    public int Coins => _purse.Coins;
    public uint Seed => _state.Seed;

    public Cell[] Cells { get; }
    public bool InBounds(Cell c) => c.Row >= 0 && c.Col >= 0 && c.Row < _cfg.Rows && c.Col < _cfg.Columns;
    Spot At(Cell c) => _state.Spots[c.Row * _cfg.Columns + c.Col];
    public int WeedsAt(Cell c) => At(c).Weeds;
    public Piece? this[Cell c] => At(c).Weeds > 0 ? null : At(c).Piece; // what is under weeds stays a secret
    public bool IsFree(Cell c) => At(c) is { Weeds: 0, Piece: null };
    public int FreeCells => _state.Spots.Count(s => s is { Weeds: 0, Piece: null });

    public IReadOnlyList<Piece> Bag => _state.Bag;
    public int BagSlots => _state.BagSlots;
    public int? BagPrice => _state.BagSlots >= _cfg.MaxBagSlots ? null : _cfg.BagPrice << (_state.BagSlots - _cfg.BagSlots);
    public IReadOnlyList<Piece> Gifts => _state.Gifts;
    public IReadOnlyList<Order> Orders => _state.Orders;
    public int ServedOf(string customer) => _state.Served[Array.IndexOf(_cfg.Customers, customer)];
    public int Restored => _state.Parts;
    public ShopPart? NextPart => _state.Parts < _cfg.Parts.Length ? _cfg.Parts[_state.Parts] : null;
    public bool HasSeen(string kind, int level) => _state.Seen.Contains(SeenKey(kind, level));
    public int DailyLevel => _cfg.DailyLevels.Length == 0 ? 0 : _cfg.DailyLevels[(int)((uint)_day * 2654435761u >> 8) % _cfg.DailyLevels.Length];
    public bool IsDaily(string kind, int level) => kind == _cfg.DailyChain && level == DailyLevel;

    // Costs one more energy for each tap and gives an item one level higher.
    public bool Double
    {
        get => _state.Double;
        set { _state.Double = value; _changed(); }
    }

    static string SeenKey(string kind, int level) => $"{kind}:{level}";
    long Now => _utcNow().Ticks;
    static long Seconds(float seconds) => (long)(seconds * TimeSpan.TicksPerSecond);

    void Start(uint seed)
    {
        _state.Started = true;
        _state.Seed = _state.Random = seed == 0 ? 1 : seed;
        (_state.BagSlots, _state.Parts, _state.BigServed, _state.DailyDone, _state.Double) = (_cfg.BagSlots, 0, 0, 0, false);
        _state.Energy = new RefillData();
        _state.Bag.Clear(); _state.Gifts.Clear(); _state.Orders.Clear(); _state.Served.Clear(); _state.Seen.Clear();
        _state.Spots = new Spot[_cfg.Columns * _cfg.Rows];
        int left = (_cfg.Columns - _cfg.OpenColumns) / 2, top = (_cfg.Rows - _cfg.OpenRows) / 2;
        var covered = new List<Spot>();
        for (int i = 0; i < _state.Spots.Length; i++)
        {
            int row = i / _cfg.Columns, col = i % _cfg.Columns;
            int away = Math.Max(Math.Max(left - col, col - (left + _cfg.OpenColumns - 1)), Math.Max(top - row, row - (top + _cfg.OpenRows - 1)));
            _state.Spots[i] = new Spot { Weeds = away <= 0 ? 0 : away < _cfg.ThickWeedsFrom ? 1 : 2 };
            if (away > 0) covered.Add(_state.Spots[i]);
        }
        foreach (var item in _cfg.Start) (At(new(item.Row, item.Col)).Piece, At(new(item.Row, item.Col)).Weeds) = (new Piece(item.Kind, item.Level), 0);
        foreach (var hidden in _cfg.Hidden)
            for (int i = 0; i < hidden.Count && covered.Count > 0; i++)
            {
                int n = Roll(covered.Count);
                covered[n].Piece ??= new Piece(hidden.Kind, hidden.Level);
                covered.RemoveAt(n);
            }
        foreach (var item in _cfg.Start) _state.Seen.Add(SeenKey(item.Kind, item.Level));
        _changed();
    }

    // The board has another size now: from the middle outwards come the generators, the best items, free cells and then weeds.
    // Weeds are left out first, and pieces that find no cell wait with the gifts.
    void Refit()
    {
        var old = _state.Spots.OrderBy(s => s.Weeds).ThenByDescending(s => s.Piece is { } p ? IsGenerator(p) ? 2 : 1 : 0).ThenByDescending(s => s.Piece?.Level).ToArray();
        _state.Spots = [.. Cells.Select(_ => new Spot())];
        var outwards = Cells.OrderBy(c => Math.Max(Math.Abs(2 * c.Row - _cfg.Rows + 1), Math.Abs(2 * c.Col - _cfg.Columns + 1))).ToArray();
        for (int i = 0; i < old.Length; i++)
            if (i < outwards.Length) _state.Spots[outwards[i].Row * _cfg.Columns + outwards[i].Col] = old[i];
            else if (old[i] is { Weeds: 0, Piece: { IsBubble: false } p }) _state.Gifts.Add(p);
        _changed();
    }

    // Xorshift: its state is one number that can be saved.
    uint Roll()
    {
        uint x = _state.Random;
        x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        return _state.Random = x;
    }

    int Roll(int below) => (int)(Roll() % (uint)below);
    bool Chance(float chance) => Roll() / 4294967296.0 < chance;

    // Once per frame: what waits for real time.
    public void Tick()
    {
        long now = Now;
        foreach (var cell in Cells)
        {
            var spot = At(cell);
            if (spot.Piece is not { } p) continue;
            if (p.IsBubble)
            {
                p.BubbleUntil = Math.Min(p.BubbleUntil, now + Seconds(_cfg.BubbleSeconds)); // the clock may have been set back
                if (p.BubbleUntil > now) continue;
                int coins = Math.Max(1, (int)(_cfg.WorthOf(p.Level) * _cfg.BubbleRest));
                spot.Piece = null;
                _purse.Add(coins);
                Add(new BubbleGone(cell, p, coins));
            }
            else if (p.RestsUntil > 0 && WakesUp(p, now)) Add(new RestEnded(cell, p));
        }
        foreach (var p in _state.Bag)
            if (p.RestsUntil > 0) WakesUp(p, now);

        if (_today() != _day)
        {
            _day = _today();
            Add(new DayChanged(DailyLevel));
        }
        for (int i = 0; i < _state.Orders.Count; i++)
        {
            var order = _state.Orders[i];
            if (order.ComesAt == 0) continue;
            order.ComesAt = Math.Min(order.ComesAt, now + Seconds(_cfg.OrderPause));
            if (order.ComesAt <= now) NewOrder(i);
        }
    }

    bool WakesUp(Piece p, long now)
    {
        p.RestsUntil = Math.Min(p.RestsUntil, now + Seconds(LevelOf(p).RestSeconds));
        if (p.RestsUntil > now) return false;
        (p.RestsUntil, p.Taps) = (0, 0);
        _changed();
        return true;
    }

    GeneratorLevel LevelOf(Piece p) => _cfg.GeneratorOf(p.Kind)!.Levels[p.Level - 1];

    public bool IsGenerator(Piece p) => _cfg.GeneratorOf(p.Kind) != null;
    public int TapsLeft(Piece p) => p.RestsUntil > 0 ? 0 : LevelOf(p).Taps - p.Taps;
    public TimeSpan RestLeft(Piece p) => p.RestsUntil == 0 ? TimeSpan.Zero : TimeSpan.FromTicks(Math.Max(0, p.RestsUntil - Now));
    public TimeSpan BubbleLeft(Piece p) => p.BubbleUntil == 0 ? TimeSpan.Zero : TimeSpan.FromTicks(Math.Max(0, p.BubbleUntil - Now));
    public TimeSpan ComesIn(Order o) => o.ComesAt == 0 ? TimeSpan.Zero : TimeSpan.FromTicks(Math.Max(0, o.ComesAt - Now));
    public int EnergyFor(Piece generator) => _cfg.GeneratorOf(generator.Kind)!.Energy * (Double ? 2 : 1);

    void Add(MergeEvent e)
    {
        Events.Add(e);
        if (e is not Refused) _changed();
    }

    bool Refuse(Refusal why, Cell? cell = null)
    {
        Add(new Refused(why, cell));
        return false;
    }

    void See(Piece p)
    {
        if (HasSeen(p.Kind, p.Level)) return;
        _state.Seen.Add(SeenKey(p.Kind, p.Level));
        Add(new Discovered(p.Kind, p.Level));
    }

    // Null = it is under weeds, in the bag or gone.
    public Cell? Find(Piece piece)
    {
        foreach (var c in Cells)
            if (this[c] == piece) return c;
        return null;
    }

    // The free cell nearest to another, null = the board is full.
    public Cell? FreeNear(Cell to)
    {
        Cell? best = null;
        int distance = int.MaxValue;
        foreach (var c in Cells)
        {
            int d = (c.Row - to.Row) * (c.Row - to.Row) + (c.Col - to.Col) * (c.Col - to.Col);
            if (d < distance && IsFree(c)) (best, distance) = (c, d);
        }
        return best;
    }

    // A generator makes an item in the nearest free cell.
    public bool Tap(Cell cell)
    {
        if (this[cell] is not { IsBubble: false } p || !IsGenerator(p)) return false;
        if (p.RestsUntil > 0) return Refuse(Refusal.Resting, cell);
        if (FreeNear(cell) is not { } to) return Refuse(Refusal.NoRoom, cell);
        if (!EndlessEnergy && !Energy.TrySpend(EnergyFor(p))) return Refuse(Refusal.NoEnergy, cell);
        var (makes, stats) = (_cfg.GeneratorOf(p.Kind)!, LevelOf(p));
        int level = 1 + (Double && makes.Energy > 0 ? 1 : 0) + (Chance(stats.LuckyChance) ? 1 : 0);
        var made = At(to).Piece = new Piece(makes.Makes, Math.Min(level, _cfg.LevelsOf(makes.Makes)));
        Add(new Made(cell, to, made));
        See(made);
        if (++p.Taps < stats.Taps) return true;
        p.RestsUntil = Now + Seconds(stats.RestSeconds);
        Add(new RestStarted(cell, p));
        return true;
    }

    public bool Matches(Piece a, Piece b) => a != b && !a.IsBubble && !b.IsBubble && a.Is(b) && a.Level < _cfg.LevelsOf(a.Kind);
    public bool CanMerge(Cell from, Cell to) => this[from] is { } a && this[to] is { } b && Matches(a, b);

    // A dragged piece is let go over a cell: it moves there, merges with an equal one, or changes places with another.
    public bool Drop(Cell from, Cell to)
    {
        if (from == to || this[from] is not { IsBubble: false } p) return false;
        if (WeedsAt(to) > 0) return Refuse(Refusal.Weeds, to);
        if (CanMerge(from, to)) { Merge(from, to); return true; }
        if (this[to] is { IsBubble: true }) return false;
        var other = At(to).Piece;
        (At(from).Piece, At(to).Piece) = (other, p);
        Add(other == null ? new Moved(from, to) : new Swapped(from, to));
        return true;
    }

    void Merge(Cell from, Cell to)
    {
        var made = new Piece(At(to).Piece!.Kind, At(to).Piece!.Level + 1);
        (At(from).Piece, At(to).Piece) = (null, made);
        Add(new Merged(from, to, made));
        See(made);
        foreach (var beside in to.Neighbours())
        {
            if (!InBounds(beside) || WeedsAt(beside) == 0) continue;
            int left = --At(beside).Weeds;
            Add(new WeedsHit(beside, left));
            if (left > 0 || At(beside).Piece is not { } found) continue;
            Add(new Uncovered(beside, found));
            See(found);
        }
        if (IsGenerator(made) || made.Level < _cfg.BubbleFrom || !Chance(_cfg.BubbleChance) || FreeNear(to) is not { } free) return;
        var copy = At(free).Piece = new Piece(made.Kind, made.Level) { BubbleUntil = Now + Seconds(_cfg.BubbleSeconds) };
        Add(new Bubbled(to, free, copy));
    }

    public int BubblePrice(Piece p) => Math.Max(1, (int)(_cfg.WorthOf(p.Level) * _cfg.BubblePrice));

    public bool PopBubble(Cell cell)
    {
        if (this[cell] is not { IsBubble: true } p) return false;
        int price = BubblePrice(p);
        if (!_purse.TrySpend(price)) return Refuse(Refusal.NoCoins, cell);
        p.BubbleUntil = 0;
        Add(new BubblePopped(cell, p, price));
        return true;
    }

    public bool CanSell(Cell cell) => this[cell] is { IsBubble: false } p && !IsGenerator(p);
    public int SalePrice(Piece p) => (int)(_cfg.WorthOf(p.Level) * _cfg.SalePrice);

    public bool Sell(Cell cell)
    {
        if (!CanSell(cell)) return false;
        var p = this[cell]!;
        int coins = SalePrice(p);
        At(cell).Piece = null;
        _purse.Add(coins);
        _sale = (cell, p, coins);
        Add(new Sold(cell, p, coins));
        return true;
    }

    // The last sale of this visit can be taken back.
    public Piece? LastSold => _sale?.Piece;

    public bool Unsell()
    {
        if (_sale is not var (cell, p, coins)) return false;
        if (FreeNear(cell) is not { } to) return Refuse(Refusal.NoRoom);
        if (!_purse.TryTakeBack(coins)) return Refuse(Refusal.NoCoins);
        At(to).Piece = p;
        _sale = null;
        Add(new Unsold(to, p, coins));
        return true;
    }

    public bool ToBag(Cell cell)
    {
        if (this[cell] is not { IsBubble: false } p) return false;
        if (_state.Bag.Count >= _state.BagSlots) return Refuse(Refusal.BagFull, cell);
        At(cell).Piece = null;
        _state.Bag.Add(p);
        Add(new PutInBag(cell, p));
        return true;
    }

    // To a free cell, or the one nearest to it.
    public bool FromBag(int index, Cell near)
    {
        if (index < 0 || index >= _state.Bag.Count) return false;
        if (FreeNear(near) is not { } to) return Refuse(Refusal.NoRoom);
        var p = At(to).Piece = _state.Bag[index];
        _state.Bag.RemoveAt(index);
        Add(new TakenFromBag(to, p));
        return true;
    }

    public bool GrowBag()
    {
        if (BagPrice is not { } price) return false;
        if (!_purse.TrySpend(price)) return Refuse(Refusal.NoCoins);
        Add(new BagGrew(++_state.BagSlots, price));
        return true;
    }

    public bool BuyEnergy()
    {
        if (!_purse.TrySpend(_cfg.EnergyPrice)) return Refuse(Refusal.NoCoins);
        Energy.Add(_cfg.EnergyPack);
        Add(new EnergyBought(_cfg.EnergyPack, _cfg.EnergyPrice));
        return true;
    }

    void Give(string generator)
    {
        _state.Gifts.Add(new Piece(generator, 1));
        Add(new GiftCame(generator));
    }

    public bool PlaceGift()
    {
        if (_state.Gifts.Count == 0) return false;
        if (FreeNear(new(_cfg.Rows / 2, _cfg.Columns / 2)) is not { } to) return Refuse(Refusal.NoRoom);
        var p = At(to).Piece = _state.Gifts[0];
        _state.Gifts.RemoveAt(0);
        Add(new GiftPlaced(to, p));
        See(p);
        return true;
    }

    public bool Restore()
    {
        if (NextPart is not { } part) return false;
        if (!_purse.TrySpend(part.Price)) return Refuse(Refusal.NoCoins);
        FinishPart(part);
        return true;
    }

    void FinishPart(ShopPart part)
    {
        Add(new PartRestored(_state.Parts++, part));
        if (part.Energy > 0) Energy.Add(part.Energy);
        if (part.Generator != "") Give(part.Generator);
    }

    // Two equal pieces that can merge, for the hint. Those that no open order takes come first; the others only if any will do.
    // Loops, because an idle screen asks in each frame.
    public (Cell A, Cell B)? FindPair(bool any = true)
    {
        (Cell, Cell)? needed = null;
        for (int b = Cells.Length - 1; b > 0; b--) // backwards: orders take the first of a kind
            for (int a = b - 1; a >= 0; a--)
            {
                if (!CanMerge(Cells[a], Cells[b])) continue;
                if (IsSpare(this[Cells[a]]!)) return (Cells[a], Cells[b]);
                needed ??= (Cells[a], Cells[b]);
                break;
            }
        return any ? needed : null;
    }

    // Whether two of them can go and the open orders still get theirs.
    bool IsSpare(Piece piece)
    {
        int left = -2;
        foreach (var c in Cells)
            if (this[c] is { IsBubble: false } p && p.Is(piece)) left++;
        foreach (var order in _state.Orders)
            if (order.ComesAt == 0)
                foreach (var w in order.Wants)
                    if (piece.Is(w.Kind, w.Level)) left--;
        return left >= 0;
    }
}
