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
        var seeds = IsLetter ? _letters[Slot.Number % _letters.Length].On(_route).Seeds : _route[Slot.Number - 1].Seeds;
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

    // A saved pile of the open level.
    public TilesGame Load(TilesState state)
    {
        Slot.Game = state;
        return Begin(IsLetter, Slot.Number);
    }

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
