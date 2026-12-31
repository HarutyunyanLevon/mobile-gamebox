namespace Gamebox.Merge.Rules.Tests;

// Plays a shop for days in no time: some visits a day, each until there is nothing to do.
class Balance : IPurse
{
    const double SecondsPerStep = 1.1, LongestVisit = 15 * 60;
    static readonly double[] Visits = [8, 13, 20]; // hours of the day

    readonly DateTime _start = new(2026, 1, 10, 8, 0, 0, DateTimeKind.Utc);
    DateTime _time;

    public int Coins { get; set; }
    public MergeGame Game { get; }
    public List<double> PartHours { get; } = []; // hours of real time from the start until each part was restored
    public List<double> PartMinutes { get; } = []; // minutes of playing until then
    public double Played { get; private set; } // minutes
    public int LeastFree { get; private set; } = int.MaxValue;
    public int SalesForRoom { get; private set; }
    public List<double> VisitMinutes { get; } = [];

    // energy = makes it with the clock of this run.
    public Balance(MergeConfig cfg, Func<Func<DateTime>, IRefill> energy, uint seed, int coins)
    {
        (_time, Coins) = (_start, coins);
        Game = new MergeGame(cfg, new MergeState(), this, energy(() => _time), () => _time, () => (int)(_time - _start).TotalDays, seed);
    }

    public void Add(int coins, string reason) => Coins += coins;
    public bool TrySpend(int coins, string reason) { if (Coins < coins) return false; Coins -= coins; return true; }
    public bool TryTakeBack(int coins, string reason) => TrySpend(coins, reason);

    public void Play(int days)
    {
        var robot = new Robot(Game);
        for (int day = 0; day < days; day++)
            foreach (double hour in Visits)
            {
                _time = _start.Date.AddDays(day).AddHours(hour);
                var came = _time;
                int idle = 0;
                while (idle < 40 && (_time - came).TotalSeconds < LongestVisit) // waits a little for the next order
                {
                    Game.Tick();
                    idle = robot.Step() ? 0 : idle + 1;
                    _time = _time.AddSeconds(SecondsPerStep);
                    foreach (var e in Game.Events)
                    {
                        if (e is Sold) SalesForRoom++;
                        if (e is not PartRestored) continue;
                        PartHours.Add((_time - _start).TotalHours);
                        PartMinutes.Add(Played + (_time - came).TotalMinutes);
                    }
                    Game.Events.Clear();
                    LeastFree = Math.Min(LeastFree, Game.FreeCells);
                }
                VisitMinutes.Add((_time - came).TotalMinutes);
                Played += VisitMinutes[^1];
            }
    }
}
