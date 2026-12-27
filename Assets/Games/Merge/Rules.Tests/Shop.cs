namespace Gamebox.Merge.Rules.Tests;

// A small flower shop on an open 4x4 board, with a clock and a purse the test moves.
class Shop : IPurse
{
    public MergeConfig Cfg = new()
    {
        Columns = 4, Rows = 4, OpenColumns = 4, OpenRows = 4,
        Chains = [new() { Id = "flower", Symbol = "f", Items = ["Seeds", "Sprout", "Bud", "Daisy", "Tulip"] }, new() { Id = "honey", Symbol = "h", Items = ["Drop", "Comb", "Jar"] }],
        Generators =
        [
            new() { Id = "bag", Symbol = "S", Makes = "flower", Levels = [new() { Taps = 3, RestSeconds = 100 }, new() { Taps = 9, RestSeconds = 50 }] },
            new() { Id = "hive", Symbol = "B", Makes = "honey", Energy = 0, Levels = [new() { Taps = 2, RestSeconds = 60 }] },
        ],
        Start = [new() { Kind = "bag" }],
        MaxEnergy = 10, StartEnergy = 20, SecondsPerEnergy = 60,
        Orders = [new() { MinTaps = 2, MaxTaps = 8, PairChance = 0 }],
        Customers = ["Rosa", "Theo"],
        DailyChain = "flower", DailyLevels = [3], BubbleChance = 0,
        BagSlots = 2, MaxBagSlots = 3, BagPrice = 50,
        Parts = [new() { Id = "sign", Price = 100, Energy = 5, Generator = "hive" }, new() { Id = "door", Price = 200 }],
    };

    public MergeState State = new();
    public DateTime Time = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    public int Day = 1, Changes;
    public uint Seed = 7;
    public int Coins { get; set; } = 1000;
    MergeGame? _game;

    public MergeGame Game => _game ??= new MergeGame(Cfg, State, this, () => Time, () => Day, Seed, () => Changes++);

    public void Add(int coins) => Coins += coins;

    public bool TrySpend(int coins)
    {
        if (Coins < coins) return false;
        Coins -= coins;
        return true;
    }

    // As after closing and opening the app.
    public void Reopen() => _game = null;

    public void Wait(double seconds)
    {
        Time = Time.AddSeconds(seconds);
        Game.Tick();
    }

    public Shop Put(int row, int col, string kind, int level = 1)
    {
        Assert.That(Game.Place(new(row, col), kind, level));
        return this;
    }

    public void Want(string kind, int level) => Game.Orders[0].Wants = [new() { Kind = kind, Level = level }];

    public IEnumerable<T> Events<T>() => Game.Events.OfType<T>();
    public string Look(int row, int col) => Game[new(row, col)] is { } p ? $"{p.Kind}{p.Level}" : "";
}
