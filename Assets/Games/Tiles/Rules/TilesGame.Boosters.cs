namespace Gamebox.Tiles.Rules;

// Each says whether it worked: only then it is spent.
public partial class TilesGame
{
    // What is still in the tray of the last tap goes back to where it was, and ink turns back.
    public bool Undo()
    {
        if (Result != Result.Playing || _state.Takes.Count == 0) return false;
        for (int tap = _state.Takes[^1].Tap; _state.Takes.Count > 0 && _state.Takes[^1].Tap == tap;)
        {
            var (tile, fromOut) = (_state.Takes[^1].Tile, _state.Takes[^1].FromOut);
            _state.Takes.RemoveAt(_state.Takes.Count - 1);
            _state.Tray.Remove(tile);
            if (fromOut) PutOut(tile);
            else (_state.Places[tile], _gone) = (Place.Pile, _gone.Without(tile));
            Left++;
            Events.Add(new(TilesEventKind.Undone, tile));
        }
        _state.SinceClear = Math.Max(0, _state.SinceClear - 1);
        TurnInk(-1);
        return Used();
    }

    // The first tiles of the tray go beside the pile.
    public bool TakeOut()
    {
        if (Result != Result.Playing || _state.Tray.Count == 0) return false;
        PutAside(_cfg.TakeOut);
        return Used();
    }

    // Once after a loss: the same, and the rest gets new faces so that it can be won.
    public bool Continue()
    {
        if (!CanContinue) return false;
        _state.Continued = true;
        PutAside(Math.Max(_cfg.TakeOut, _state.Tray.Count - _cfg.ContinueKeeps));
        NewFaces();
        return Used();
    }

    void PutAside(int count)
    {
        if (_state.FreeTakeOuts > 0) _state.FreeTakeOuts--;
        for (; count > 0 && _state.Tray.Count > 0; count--)
        {
            int tile = _state.Tray[0];
            _state.Tray.RemoveAt(0);
            Forget(tile);
            PutOut(tile);
            Left++;
            Events.Add(new(TilesEventKind.PutOut, tile));
        }
    }

    // The tiles that are left change faces so that the level can be won from here.
    public bool Shuffle() => Result == Result.Playing && NewFaces() && Used();

    bool NewFaces()
    {
        if (Dealer.DealAgain(_level, Pile, _state, _cfg.Slots, _cfg.Couriers) is not { } deal) return false;
        (_state.Kinds, _state.Order) = deal;
        Events.Add(new(TilesEventKind.Shuffled));
        return true;
    }

    // Completes the triple that the tray holds most of, or the first free tile's, with tiles from anywhere in the pile.
    public bool Magnet()
    {
        if (Result != Result.Playing) return false;
        int kind = -1, most = 0;
        foreach (int tile in _state.Tray)
            if (Held(KindOf(tile)) is var held && held > most) (kind, most) = (KindOf(tile), held);
        for (int i = 0; kind < 0; i++) if (IsFree(i)) kind = KindOf(i);
        Pull(kind);
        return Used();
    }

    void Pull(int kind)
    {
        int lack = Triple - Held(kind);
        for (int i = Pile.Count - 1; i >= 0 && lack > 0; i--) // from the top
        {
            int tile = Pile.DrawOrder[i];
            if (KindOf(tile) != kind || _state.Places[tile] is Place.Tray or Place.Gone) continue;
            Release(tile);
            MoveToTray(tile, false);
            lack--;
        }
    }

    bool Used()
    {
        _state.Boosters++;
        Settle();
        return true;
    }
}
