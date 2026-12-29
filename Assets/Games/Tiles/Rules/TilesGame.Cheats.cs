namespace Gamebox.Tiles.Rules;

// What only cheats use.
public partial class TilesGame
{
    public void Win()
    {
        while (Result == Result.Playing) Magnet();
    }

    public void Lose() => Fill(Slots);

    // Covered tiles too, but never a third of a kind. A level with few kinds may not fill the tray.
    public void Fill(int count)
    {
        for (int i = 0; i < Pile.Count && Result == Result.Playing && _state.Tray.Count < count; i++)
        {
            if (_state.Places[i] is not (Place.Pile or Place.Out) || Held(KindOf(i)) == Triple - 1) continue;
            Release(i);
            MoveToTray(i, false);
        }
        Settle();
    }

    // The next tap of the winning order, or -1. A player who left the order may lose with it.
    public int Hint() => Array.Find(_state.Order, t => _state.Places[t] is Place.Pile or Place.Out) is var tile && Result == Result.Playing && IsFree(tile) ? tile : -1;

    public bool ClearGold()
    {
        if (Result != Result.Playing || !Array.Exists(Pile.DrawOrder, t => KindOf(t) == TileLevel.GoldKind && _state.Places[t] != Place.Gone)) return false;
        Pull(TileLevel.GoldKind);
        Settle();
        return true;
    }

    public void RaiseExpress()
    {
        (_state.Express, _state.SinceClear) = (Express + 1, 0);
        _changed();
    }

    // Changes faces with another tile of that kind, so kinds still come in threes.
    public bool SetKind(int tile, int kind)
    {
        int other = Array.FindIndex(_state.Kinds, k => k == kind);
        while (other >= 0 && _state.Places[other] is Place.Tray or Place.Gone) other = Array.FindIndex(_state.Kinds, other + 1, k => k == kind);
        if (other < 0 || _state.Places[tile] is Place.Tray or Place.Gone) return false;
        (_state.Kinds[tile], _state.Kinds[other]) = (kind, _state.Kinds[tile]);
        Events.Add(new(TilesEventKind.Shuffled));
        Settle();
        return true;
    }

    // Until the level is loaded again: the layout of a saved game is the level's. None takes it off.
    public bool SetBlocker(int tile, Blocker blocker)
    {
        if (_state.Places[tile] != Place.Pile) return false;
        Release(tile);
        if (BlockerOn(tile) != Blocker.None) Open(tile); // an envelope
        if (blocker != Blocker.None)
        {
            var spots = (TileSpot[])Pile.Spots.Clone();
            int other = blocker != Blocker.String ? tile : Array.FindIndex(spots, s => s.Layer == spots[tile].Layer && Math.Abs(s.X - spots[tile].X) + Math.Abs(s.Y - spots[tile].Y) == Pile.TileSize
                && Array.IndexOf(spots, s) is var i && _state.Places[i] == Place.Pile && BlockerOn(i) == Blocker.None);
            if (other < 0) return false;
            // a string that is cut keeps its two ends in the layout
            foreach (int t in new[] { tile, other })
                if (Pile.Partner(t) is >= 0 and var end) spots[end] = Bare(spots[end]);
            foreach (int t in new[] { tile, other }) spots[t] = new(spots[t].X, spots[t].Y, spots[t].Layer, blocker, Pile.Count + tile, true);
            try { Pile = new Pile(spots); }
            catch (InvalidDataException) { return false; }
            foreach (int t in new[] { tile, other })
            {
                _open = _open.Without(t);
                _state.Opened.Remove(t);
            }
            _level = new() { Spots = spots, Kinds = _level.Kinds, Gold = _level.Gold, Tangle = _level.Tangle, TwoStars = _level.TwoStars, ThreeStars = _level.ThreeStars };
        }
        Settle();
        return true;

        static TileSpot Bare(TileSpot s) => new(s.X, s.Y, s.Layer);
    }
}
