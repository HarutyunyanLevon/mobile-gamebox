namespace Gamebox.Tiles.Rules;

public enum Place { Pile, Tray, Out, Gone } // Out = beside the pile, free to take

[Serializable]
public struct Take
{
    public int Tile, Tap; // the tap that took it: undo gives back a whole one
    public bool FromOut;
}

// One level that is being played: everything that is saved of it. Unity turns it into JSON, so it has public fields.
[Serializable]
public class TilesState
{
    public uint Seed, Random; // Random = where the numbers from the seed are now, 0 = nothing is dealt yet
    public uint Pile; // the layout it was dealt for
    public int[] Kinds = []; // the dealt faces, by tile
    public int[] Pictures = []; // by kind
    public int[] Order = []; // the taps that win from the last deal or shuffle
    public Place[] Places = []; // by tile
    public List<int> Tray = [], Out = []; // tiles
    public List<int> Opened = []; // tiles whose blocker is off for good
    public List<Take> Takes = []; // of the tiles in the tray, the last one at the end
    public int Taps; // less those undone: ink turns with it
    public int Express, SinceClear; // clears in a row, and taps since the last one
    public int Score, Boosters, FreeTakeOuts;
    public bool Continued;

    public bool IsDealt => Random != 0;
    public bool HasBegun => Taps > 0 || Boosters > 0; // leaving it costs
    public bool IsWon => IsDealt && Array.TrueForAll(Places, p => p is Place.Tray or Place.Gone);

    public TilesState Copy()
    {
        var copy = (TilesState)MemberwiseClone();
        (copy.Kinds, copy.Places) = ((int[])Kinds.Clone(), (Place[])Places.Clone());
        (copy.Tray, copy.Out, copy.Opened, copy.Takes) = ([.. Tray], [.. Out], [.. Opened], [.. Takes]);
        return copy;
    }
}

[Serializable]
public struct LevelRecord
{
    public int Stars, Wins, Losses; // Losses = since the last win
}

// A game that waits. An empty one has a state that is not dealt.
[Serializable]
public class TilesSlot
{
    public int Number; // the level from 1, or the day of the letter
    public TilesState Game = new();
}

[Serializable]
public class TilesProgress
{
    public List<LevelRecord> Levels = [];
    public List<int> Clears = []; // by picture
    public List<int> PaidPages = [];
    public TilesSlot Route = new(), Letter = new();
    public int LetterLosses; // of the letter in the slot
    public int LastLetter, LettersWon; // LastLetter = the latest day that has paid
}
