namespace Gamebox.Tiles.Rules;

// The same for all levels.
[Serializable]
public class TilesConfig
{
    public int Slots = 7; // of the tray: full = lost
    public int TakeOut = 3; // tiles that leave the tray at once, also to go on after a loss

    public void Validate()
    {
        if (Slots < TilesGame.Triple) throw new InvalidDataException("The tray must hold three tiles");
        if (TakeOut < 1) throw new InvalidDataException("At least one tile must leave the tray");
    }
}

// Where a tile lies at the start. X and Y in half tiles, down and to the right; a tile is 2 x 2.
[Serializable]
public struct TileSpot
{
    public int X, Y, Layer;
    public TileSpot(int x, int y, int layer) => (X, Y, Layer) = (x, y, layer);
}

[Serializable]
public class TileLevel
{
    public const int MostKinds = 32; // the robot counts them in one number

    public TileSpot[] Spots = [];
    public int Kinds = 5; // different faces
    public float Tangle; // 0..1: how many triples the winning order keeps open, and how deep it digs
    public uint[] Seeds = []; // deals that robots have tried, one after the other for each new try

    public void Validate()
    {
        int triples = new Pile(Spots).Count / TilesGame.Triple;
        if (Kinds < 1 || Kinds > Math.Min(MostKinds, triples)) throw new InvalidDataException($"{Kinds} kinds do not fit {triples} triples");
        if (Tangle is not (>= 0 and <= 1)) throw new InvalidDataException("Tangle goes from 0 to 1");
        if (Seeds.Length == 0 || Array.IndexOf(Seeds, 0u) >= 0) throw new InvalidDataException("A level needs seeds, and none may be 0");
    }
}
