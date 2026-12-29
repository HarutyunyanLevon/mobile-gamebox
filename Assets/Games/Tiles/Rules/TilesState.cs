namespace Gamebox.Tiles.Rules;

public enum Place { Pile, Tray, Out, Gone } // Out = beside the pile, free to take

[Serializable]
public struct Take
{
    public int Tile;
    public bool FromOut;
}

// One level that is being played: everything that is saved of it. Unity turns it into JSON, so it has public fields.
[Serializable]
public class TilesState
{
    public uint Seed, Random; // Random = where the numbers from the seed are now, 0 = nothing is dealt yet
    public uint Pile; // the layout it was dealt for
    public int[] Kinds = []; // the dealt faces, by tile
    public Place[] Places = []; // by tile
    public List<int> Tray = [], Out = []; // tiles
    public List<Take> Takes = []; // of the tiles in the tray, the last one at the end
}

[Serializable]
public class TilesProgress
{
    public int Level, Tries; // Tries = lost ones of this level
    public TilesState Game = new();
}
