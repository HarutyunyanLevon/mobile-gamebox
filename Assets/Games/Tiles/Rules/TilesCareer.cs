namespace Gamebox.Tiles.Rules;

public enum LetterState { Locked, New, Waiting, Delivered }

[Serializable]
public struct BoosterCount
{
    public Booster Booster;
    public int Count;
    public BoosterCount(Booster booster, int count) => (Booster, Count) = (booster, count);
}

// What the end of a level brings. The rules know no coins and items: whoever reads it pays.
public class LevelEnd
{
    public bool Won, IsLetter;
    public int Level; // or the day of the letter
    public int Score, Stars, NewStars, Coins;
    public bool TakesLife;
    public List<BoosterCount> Items = [];
    public List<Booster> Opened = []; // boosters that can be used from now on
    public List<(int Picture, int Before, int Now)> Album = []; // clears
    public List<int> Pages = []; // that are full now, from 0
    public bool AlbumFull;
}

// Everything around a level: the route, the album and the letter of the day. Levels are counted from 1, pages and pictures from 0.
public partial class TilesCareer
{
    readonly TilesConfig _cfg;
    readonly TileLevel[] _route;
    readonly TileLetter[] _letters;
    readonly TilesProgress _progress;
    readonly ILevelRecords _records;
    readonly Func<int> _today;
    readonly Action _changed;

    public TilesCareer(TilesConfig cfg, TileLevel[] route, TileLetter[] letters, TilesProgress progress, ILevelRecords records, Func<int> today, Action? changed = null)
    {
        (_cfg, _route, _letters, _progress, _records, _today, _changed) = (cfg, route, letters, progress, records, today, changed ?? (() => { }));
        while (progress.Losses.Count < route.Length) progress.Losses.Add(0);
        while (progress.Clears.Count < cfg.Pictures.Length) progress.Clears.Add(0);
    }

    // The open game: of the route, or the letter.
    public TilesGame? Game { get; private set; }
    public bool IsLetter { get; private set; }
    public int Level => Slot.Number; // of it, or the day of the letter
    TilesSlot Slot => IsLetter ? _progress.Letter : _progress.Route;

    public int Count => _route.Length;
    public LevelRecord this[int level] => new(_records.Stars(level), _records.Wins(level), _progress.Losses[level - 1]);
    public bool HasWon(int level) => level >= 1 && level <= Count && _records.Wins(level) > 0;
    public bool IsHard(int level) => level % _cfg.HardEvery == 0;
    public int Next // the first level that is not won, 0 = the route is done
    {
        get
        {
            for (int level = 1; level <= Count; level++) if (_records.Wins(level) == 0) return level;
            return 0;
        }
    }
    public bool IsOpen(int level) => level >= 1 && level <= Count && (HasWon(level) || level == Next);
    public int Waiting => _progress.Route.Game.IsDealt && _progress.Route.Number is var n && n >= 1 && n <= Count ? n : 0; // the level that waits as it was left
    public bool WaitingCostsLife => Waiting > 0 && _progress.Route.Game is { HasBegun: true, IsWon: false }; // to start another one, or to give it up
    public bool IsOpen(Booster booster) => Array.Exists(_cfg.Boosters, b => b.Booster == booster && HasWon(b.OpensAfter));

    // Goes on with the level if it waits. Another one that waits and has begun must End first.
    public TilesGame Play(int level)
    {
        bool again = level > 0 && level == _progress.Route.Number; // a cheat may have gone to a closed one
        if (!IsOpen(level) && !again) throw new ArgumentException($"Level {level} is not open");
        if (Waiting > 0 && Waiting != level && _progress.Route.Game.HasBegun) throw new InvalidOperationException($"Level {Waiting} still waits");
        return Begin(false, level);
    }

    TilesGame Begin(bool letter, int number, uint seed = 0)
    {
        IsLetter = letter;
        var level = letter ? _letters[number % _letters.Length].On(_route) : _route[number - 1];
        int losses = letter ? (Slot.Number == number ? _progress.LetterLosses : 0) : _progress.Losses[number - 1];
        if (letter) _progress.LetterLosses = losses;
        if (seed == 0) seed = level.Seeds[Math.Min(losses, level.Seeds.Length - 1)];
        // a waiting game whose layout has changed starts again for free
        if (Slot.Number != number || !Slot.Game.IsDealt || Slot.Game.Pile != new Pile(level.Spots).Id)
            (Slot.Number, Slot.Game) = (number, new TilesState
            {
                Pictures = _cfg.ChoosePictures(letter ? Count : number, level.Kinds, seed),
                FreeTakeOuts = Array.FindAll(_cfg.HelpAfter, after => losses >= after).Length,
            });
        return Game = new TilesGame(_cfg, level, Slot.Game, seed, _changed);
    }

    // The open game is over, won or not: pays, counts it and forgets it. A lost one may go on with Continue instead.
    public LevelEnd End()
    {
        if (Game == null) throw new InvalidOperationException("No game is open");
        bool won = Game.Result == Result.Won, begun = Slot.Game.HasBegun;
        var end = new LevelEnd { Won = won, IsLetter = IsLetter, Level = Slot.Number, Score = Game.Score, Stars = won ? Game.Stars : 0, TakesLife = !won && !IsLetter && begun };
        CountClears(end);
        if (IsLetter) EndLetter(end, begun);
        else EndLevel(end, begun);
        PayPages(end);
        Slot.Game = new();
        Game = null;
        _changed();
        return end;
    }

    void EndLevel(LevelEnd end, bool begun)
    {
        int level = end.Level;
        if (end.Won)
        {
            end.NewStars = Math.Max(0, end.Stars - _records.Stars(level));
            end.Coins += end.NewStars * _cfg.StarCoins;
            if (!HasWon(level)) PayFirstWin(end);
            _progress.Losses[level - 1] = 0;
        }
        else if (begun) _progress.Losses[level - 1]++;
        if (end.Won || begun) _records.Add(level, end.Won, end.Score, end.Stars);
    }

    void PayFirstWin(LevelEnd end)
    {
        int level = end.Level;
        end.Coins += IsHard(level) ? _cfg.HardCoins : _cfg.WinCoins;
        if (IsHard(level)) end.Items.Add(new(_cfg.HardGifts[Math.Min(level / _cfg.HardEvery, _cfg.HardGifts.Length) - 1], 1));
        foreach (var b in _cfg.Boosters)
            if (b.OpensAfter == level)
            {
                end.Opened.Add(b.Booster);
                end.Items.Add(new(b.Booster, b.Gift));
            }
    }
}
