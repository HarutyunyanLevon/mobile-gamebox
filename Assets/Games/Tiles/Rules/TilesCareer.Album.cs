namespace Gamebox.Tiles.Rules;

public partial class TilesCareer
{
    public int ClearsOf(int picture) => _progress.Clears[picture];
    public int ClearsNeeded(int picture) => picture == _cfg.GoldPicture ? _cfg.GoldClears : _cfg.Pages[picture / _cfg.PageSize].Clears;
    public bool IsFull(int picture) => ClearsOf(picture) >= ClearsNeeded(picture);
    public bool IsPageFull(int page) => FullOn(page) == _cfg.PageSize;

    public int FullOn(int page)
    {
        int n = 0;
        for (int i = 0; i < _cfg.PageSize; i++) if (IsFull(page * _cfg.PageSize + i)) n++;
        return n;
    }

    void CountClears(LevelEnd end)
    {
        var game = Game!;
        var gone = new int[_cfg.Pictures.Length];
        for (int i = 0; i < game.Pile.Count; i++) if (game.PlaceOf(i) == Place.Gone) gone[game.PictureOf(i)]++;
        for (int picture = 0; picture < gone.Length; picture++)
        {
            int clears = gone[picture] / TilesGame.Triple, before = ClearsOf(picture);
            if (clears == 0) continue;
            _progress.Clears[picture] = before + clears;
            end.Album.Add((picture, before, before + clears));
        }
    }

    void PayPages(LevelEnd end)
    {
        for (int page = 0; page < _cfg.Pages.Length; page++)
        {
            if (!IsPageFull(page) || _progress.PaidPages.Contains(page)) continue;
            _progress.PaidPages.Add(page);
            end.Pages.Add(page);
            end.Coins += _cfg.PageCoins;
            end.Items.Add(new(_cfg.PageGift, 1));
            if (_progress.PaidPages.Count < _cfg.Pages.Length) continue;
            end.AlbumFull = true;
            end.Coins += _cfg.AlbumCoins;
        }
    }
}
