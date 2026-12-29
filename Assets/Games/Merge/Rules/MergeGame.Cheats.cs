namespace Gamebox.Merge.Rules;

// What only cheats use.
public partial class MergeGame
{
    public bool EndlessEnergy { get; set; }
    public bool NoPause { get; set; } // between two orders

    // Over whatever is there. Not on weeds.
    public bool Place(Cell cell, string kind, int level)
    {
        if (!InBounds(cell) || WeedsAt(cell) > 0 || level < 1 || level > _cfg.LevelsOf(kind)) return false;
        At(cell).Piece = new Piece(kind, level);
        See(At(cell).Piece!);
        _changed();
        return true;
    }

    public void ClearWeeds()
    {
        foreach (var c in Cells)
        {
            if (WeedsAt(c) == 0) continue;
            At(c).Weeds = 0;
            Add(new WeedsHit(c, 0));
        }
    }

    // Generators stay.
    public void ClearItems()
    {
        foreach (var spot in _state.Spots)
            if (spot is { Weeds: 0, Piece: { } p } && !IsGenerator(p)) spot.Piece = null;
        _changed();
    }

    public void FinishOrder(int slot) { if (_state.Orders[slot].ComesAt == 0) Finish(slot, []); }
    public void ReplaceOrder(int slot) => NewOrder(slot);

    // Those that are here. A slot that waits goes on waiting.
    public void ReplaceOrders()
    {
        for (int i = 0; i < _state.Orders.Count; i++)
            if (_state.Orders[i].ComesAt == 0) NewOrder(i);
    }

    public void EndRests()
    {
        foreach (var p in _state.Spots.Select(s => s.Piece).OfType<Piece>().Concat(_state.Bag)) (p.RestsUntil, p.Taps) = (0, 0);
        foreach (var o in _state.Orders)
            if (o.ComesAt > 0) o.ComesAt = Now;
        _changed();
    }

    public void RestoreFree() { if (NextPart is { } part) FinishPart(part); }
}
