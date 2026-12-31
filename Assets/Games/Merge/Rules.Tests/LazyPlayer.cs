namespace Gamebox.Merge.Rules.Tests;

// Plays like a person who is in no hurry: something every 2 to 4 seconds, sees half of the merges, and taps bags without counting.
class LazyPlayer : IPurse
{
    const double SeesMerge = 0.5, SeesOrder = 0.8, SeesRepair = 0.5, SeesGift = 0.5, SpoilsOrder = 0.2, LooksAtOrders = 0.7;
    const double RepairTime = 10; // seconds, with its talk

    readonly Random _random;
    DateTime _time = new(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc);

    public int Coins { get; private set; }
    public MergeGame Game { get; }
    public double Waited { get; private set; } // minutes with nothing to do

    public LazyPlayer(MergeConfig cfg, Func<Func<DateTime>, IRefill> energy, int seed, int coins)
    {
        (_random, Coins) = (new Random(seed), coins);
        Game = new MergeGame(cfg, new MergeState(), this, energy(() => _time), () => _time, () => 0, (uint)seed * 7919);
    }

    public void Add(int coins, string reason) => Coins += coins;
    public bool TrySpend(int coins, string reason) { if (Coins < coins) return false; Coins -= coins; return true; }
    public bool TryTakeBack(int coins, string reason) => TrySpend(coins, reason);

    public void Play(double minutes)
    {
        for (var end = _time.AddMinutes(minutes); _time < end;)
        {
            Game.Tick();
            double seconds = 2 + 2 * _random.NextDouble();
            int parts = Game.Restored;
            if (!Act()) Waited += seconds / 60;
            else if (Game.Restored > parts) seconds += RepairTime;
            Game.Events.Clear();
            _time = _time.AddSeconds(seconds);
        }
    }

    bool Happens(double chance) => _random.NextDouble() < chance;
    T Any<T>(IReadOnlyList<T> from) => from[_random.Next(from.Count)];

    // Does one thing. False = there is nothing to do.
    bool Act()
    {
        var wants = Game.Orders.Where(o => o.ComesAt == 0).SelectMany(o => o.Wants).ToArray();
        int Asked(Piece p) => wants.Count(w => p.Is(w.Kind, w.Level));
        var pieces = Game.Cells.Where(c => Game[c] is { IsBubble: false }).Select(c => (At: c, Piece: Game[c]!)).ToArray();
        int ready = Enumerable.Range(0, Game.Orders.Count).Where(Game.CanServe).DefaultIfEmpty(-1).First();
        bool canRepair = Game.NextPart is { } part && Coins >= part.Price, hasGift = Game.Gifts.Count > 0 && Game.FreeCells > 0;
        var pairs = pieces.Where(p => p.Piece.Level < Game.Config.LevelsOf(p.Piece.Kind)).GroupBy(p => (p.Piece.Kind, p.Piece.Level))
            .Where(g => g.Count() > 1 && (g.Count() >= 2 + Asked(g.First().Piece) || Happens(SpoilsOrder))).Select(g => g.ToArray()).ToArray();
        var awake = pieces.Where(p => Game.IsGenerator(p.Piece) && Game.TapsLeft(p.Piece) > 0 && Game.EnergyFor(p.Piece) <= Game.Energy.Count).ToArray();
        bool canTap = awake.Length > 0 && Game.FreeCells > 0;

        if (ready >= 0 && Happens(SeesOrder)) return Game.Serve(ready);
        if (canRepair && Happens(SeesRepair)) return Game.Restore();
        if (hasGift && Happens(SeesGift)) return Game.PlaceGift();
        if (pairs.Length > 0 && (!canTap || Happens(SeesMerge)))
        {
            var equal = Any(pairs);
            int from = _random.Next(equal.Length), to = (from + 1 + _random.Next(equal.Length - 1)) % equal.Length;
            return Game.Drop(equal[from].At, equal[to].At);
        }
        if (canTap)
        {
            var asked = awake.Where(p => wants.Any(w => w.Kind == Game.Config.GeneratorOf(p.Piece.Kind)!.Makes)).ToArray();
            return Game.Tap(Any(asked.Length > 0 && Happens(LooksAtOrders) ? asked : awake).At);
        }
        if (Game.FreeCells == 0 && awake.Length > 0 && pieces.Where(p => Game.CanSell(p.At) && Asked(p.Piece) == 0).OrderBy(p => p.Piece.Level).ToArray() is { Length: > 0 } spare)
            return Game.Sell(spare[0].At);
        return ready >= 0 || canRepair || hasGift; // sees it a moment later
    }
}
