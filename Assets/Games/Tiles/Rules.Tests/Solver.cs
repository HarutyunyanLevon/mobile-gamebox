namespace Gamebox.Tiles.Rules.Tests;

// Sees every face and says whether a game can still be won: a second opinion on the dealer. Null = gave up.
class Solver
{
    const int Budget = 200_000;

    readonly TilesGame _game;
    readonly HashSet<Bits> _dead = [];
    readonly int[] _counts = new int[TileLevel.MostKinds];
    int _nodes;

    Solver(TilesGame game) => _game = game;

    public static bool? CanWin(TilesGame game)
    {
        var solver = new Solver(game);
        foreach (int tile in game.Tray) solver._counts[game.KindOf(tile)]++;
        var gone = default(Bits);
        for (int i = 0; i < game.Pile.Count; i++) if (game.PlaceOf(i) is Place.Tray or Place.Gone) gone = gone.With(i);
        return solver.Go(gone, game.Tray.Count, game.Left);
    }

    bool IsFree(int tile, Bits gone) => !gone.Has(tile) && Enumerable.Range(0, _game.Pile.Count).All(i => !_game.Pile.CoveredBy(tile).Has(i) || gone.Has(i) || _game.PlaceOf(i) == Place.Out || _game.PlaceOf(tile) == Place.Out);

    bool? Go(Bits gone, int held, int left)
    {
        if (left == 0) return true;
        if (_dead.Contains(gone)) return false;
        if (++_nodes > Budget) return null;
        var free = Enumerable.Range(0, _game.Pile.Count).Where(i => IsFree(i, gone)).ToArray();
        int Lack(int tile) => TilesGame.Triple - _counts[_game.KindOf(tile)];
        foreach (int tile in free.OrderBy(t => Math.Max(0, Lack(t) - free.Count(o => _game.KindOf(o) == _game.KindOf(t))) * 10 + Lack(t)).ToArray())
        {
            int kind = _game.KindOf(tile), was = _counts[kind], now = was == TilesGame.Triple - 1 ? held - was : held + 1;
            if (now >= _game.Slots) continue;
            _counts[kind] = (was + 1) % TilesGame.Triple;
            var answer = Go(gone.With(tile), now, left - 1);
            _counts[kind] = was;
            if (answer != false) return answer;
        }
        _dead.Add(gone);
        return false;
    }
}
