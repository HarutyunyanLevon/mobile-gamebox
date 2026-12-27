namespace Gamebox.Merge.Rules;

// Plays by simple rules, like a player who looks at the orders. For the balance test and autoplay.
public class Robot
{
    const int Crowded = 8; // free cells: from here down pairs merge even if no order needs them
    const int Room = 2; // free cells a generator leaves

    readonly MergeGame _game;
    MergeConfig Cfg => _game.Config;

    public Robot(MergeGame game) => _game = game;

    // Does one thing. False = there is nothing to do until time goes on.
    public bool Step()
    {
        for (int i = 0; i < _game.Orders.Count; i++)
            if (_game.CanServe(i)) return _game.Serve(i);
        if (_game.NextPart is { } part && _game.Coins >= part.Price) return _game.Restore();
        if (_game.Gifts.Count > 0 && _game.FreeCells > 0) return _game.PlaceGift();
        return MergePair(needed: Wants.Any()) || (_game.FreeCells <= Crowded && MergePair(needed: false)) || Tap() || (_game.FreeCells <= Room && (MergePair(needed: false) || SellOne()));
    }

    IEnumerable<Want> Wants => _game.Orders.Where(o => o.ComesAt == 0).SelectMany(o => o.Wants);
    int Asked(Piece p) => Wants.Count(w => p.Is(w.Kind, w.Level));
    IEnumerable<(Cell At, Piece Piece)> Pieces => _game.Cells.Where(c => _game[c] is { IsBubble: false }).Select(c => (c, _game[c]!));
    int WeedsBeside(Cell c) => c.Neighbours().Count(n => _game.InBounds(n) && _game.WeedsAt(n) > 0);

    // Equal pieces, but not the ones that an order takes as they are.
    bool MergePair(bool needed)
    {
        foreach (var group in Pieces.GroupBy(p => (p.Piece.Kind, p.Piece.Level)).OrderByDescending(g => g.Key.Level))
        {
            var (kind, level) = group.Key;
            if (level >= Cfg.LevelsOf(kind) || group.Count() < 2 + Asked(group.First().Piece)) continue;
            if (needed && Cfg.ChainOf(kind) != null && !Wants.Any(w => w.Kind == kind && w.Level > level)) continue;
            var pair = group.Select(p => p.At).OrderByDescending(WeedsBeside).Take(2).ToArray();
            // Beside weeds a merge also clears them, so go there first.
            if (WeedsBeside(pair[0]) == 0 && _game.Cells.Where(c => _game.IsFree(c) && WeedsBeside(c) > 0).Select(c => (Cell?)c).FirstOrDefault() is { } edge) return _game.Drop(pair[0], edge);
            return _game.Drop(pair[1], pair[0]);
        }
        return false;
    }

    bool Tap()
    {
        if (_game.FreeCells <= Room) return false;
        var ready = Pieces.Where(p => _game.IsGenerator(p.Piece) && _game.TapsLeft(p.Piece) > 0 && (_game.EnergyFor(p.Piece) == 0 || _game.Energy.Count >= _game.EnergyFor(p.Piece))).ToArray();
        if (ready.Length == 0) return false;
        string Makes(Piece p) => Cfg.GeneratorOf(p.Kind)!.Makes;
        int Missing(string kind) => Wants.Where(w => w.Kind == kind).Sum(w => MergeConfig.TapsFor(w.Level)) - Pieces.Where(p => p.Piece.Kind == kind).Sum(p => MergeConfig.TapsFor(p.Piece.Level));
        var best = ready.OrderByDescending(p => Missing(Makes(p.Piece))).First();
        return (Missing(Makes(best.Piece)) > 0 || _game.FreeCells > Crowded) && _game.Tap(best.At);
    }

    bool SellOne()
    {
        var spare = Pieces.Where(p => _game.CanSell(p.At) && Asked(p.Piece) == 0).OrderBy(p => p.Piece.Level).ToArray();
        return spare.Length > 0 && _game.Sell(spare[0].At);
    }
}
