namespace Gamebox.Tiles.Rules;

public partial class TilesCareer
{
    public int LettersWon => _progress.LettersWon;

    // One that has begun waits, also when its day is over.
    public LetterState Letter =>
        !HasWon(_cfg.LetterOpensAfter) ? LetterState.Locked
        : _progress.Letter.Game is { IsDealt: true, HasBegun: true } ? LetterState.Waiting
        : _today() == _progress.LastLetter ? LetterState.Delivered
        : LetterState.New;

    // Not when the clock was set back to before the last one that has paid.
    public bool LetterPays => PaysFor(Letter == LetterState.Waiting ? _progress.Letter.Number : _today());
    bool PaysFor(int day) => day > _progress.LastLetter;

    // Costs no life. The same deal can be tried until it is won.
    public TilesGame PlayLetter() => Letter switch
    {
        LetterState.Waiting => Begin(true, _progress.Letter.Number),
        LetterState.New => Begin(true, _today()),
        var state => throw new InvalidOperationException($"The letter is {state}"),
    };

    // Pays once for each day, and never for a day before the last one that has paid.
    void EndLetter(LevelEnd end, bool begun)
    {
        if (!end.Won)
        {
            if (begun) _progress.LetterLosses++;
            return;
        }
        _progress.LetterLosses = 0;
        if (!PaysFor(end.Level)) return;
        _progress.LastLetter = end.Level;
        end.Coins += _cfg.LetterCoins;
        if (++_progress.LettersWon % _cfg.LetterGiftEvery == 0)
            foreach (var booster in _cfg.LetterGifts) end.Items.Add(new(booster, 1));
    }
}
