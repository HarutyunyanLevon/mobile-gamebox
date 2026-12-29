namespace Gamebox.Tiles.Rules;

// What only cheats use.
public partial class TilesCareer
{
    // The open game from the start, with another deal.
    public TilesGame Restart(uint seed)
    {
        Slot.Game = new();
        return Begin(IsLetter, Slot.Number, seed);
    }

    public TilesGame RestartWithNextSeed()
    {
        var seeds = Layout(IsLetter, Slot.Number).Seeds;
        return Restart(seeds[(Array.IndexOf(seeds, Game!.Seed) + 1) % seeds.Length]);
    }

    // Any level, also a locked one. What waits is forgotten for free.
    public TilesGame Jump(int level)
    {
        _progress.Route.Game = new();
        return Begin(false, level);
    }

    public TilesGame JumpToLetter()
    {
        _progress.Letter.Game = new();
        return Begin(true, _today());
    }

    // A saved pile, also of another level or day than the open one. What waits there is forgotten for free.
    public TilesGame Load(bool letter, int number, TilesState state)
    {
        if (number < 1 || (!letter && number > Count)) throw new InvalidDataException($"there is no level {number}");
        if (!state.IsDealt || state.Pile != new Pile(Layout(letter, number).Spots).Id) throw new InvalidDataException($"level {number} has another layout now");
        var slot = letter ? _progress.Letter : _progress.Route;
        if (letter && slot.Number != number) _progress.LetterLosses = 0;
        (slot.Number, slot.Game) = (number, state);
        return Begin(letter, number);
    }

    TileLevel Layout(bool letter, int number) => letter ? _letters[number % _letters.Length].On(_route) : _route[number - 1];

    public void OpenAll(int stars = 1)
    {
        for (int i = 0; i < Count; i++)
        {
            var record = _progress.Levels[i];
            (record.Wins, record.Stars) = (Math.Max(1, record.Wins), Math.Max(stars, record.Stars));
            _progress.Levels[i] = record;
        }
        _changed();
    }

    // It pays at the end of the next level.
    public void FillPage(int page)
    {
        for (int i = page * _cfg.PageSize; i < (page + 1) * _cfg.PageSize; i++) _progress.Clears[i] = Math.Max(ClearsOf(i), ClearsNeeded(i));
        _changed();
    }

    public void ForgetAlbum()
    {
        for (int i = 0; i < _progress.Clears.Count; i++) _progress.Clears[i] = 0;
        _progress.PaidPages.Clear();
        _changed();
    }

    public void ForgetLetter()
    {
        _progress.LastLetter = 0;
        _changed();
    }
}
