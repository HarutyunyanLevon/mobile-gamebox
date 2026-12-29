namespace Gamebox.Tiles.Rules;

// What only cheats use.
public partial class TilesGame
{
    public void Win()
    {
        while (Result == Result.Playing) Magnet();
    }

    // Covered tiles too, but never a third of a kind. A level with few kinds may not fill the tray.
    public void Lose()
    {
        for (int i = 0; i < Pile.Count && Result == Result.Playing; i++)
            if (_state.Places[i] is Place.Pile or Place.Out && _state.Tray.FindAll(t => KindOf(t) == KindOf(i)).Count < Triple - 1) MoveToTray(i);
        _changed();
    }
}
