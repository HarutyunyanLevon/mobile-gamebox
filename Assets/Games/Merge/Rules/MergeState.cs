namespace Gamebox.Merge.Rules;

// An item or a generator. Times are UTC ticks, 0 = none.
[Serializable]
public class Piece
{
    public string Kind = ""; // a chain or a generator; empty = no piece, because Unity's JSON has no null
    public int Level = 1;
    public int Taps; // since the last rest
    public long RestsUntil, BubbleUntil;

    public Piece() { }
    public Piece(string kind, int level) => (Kind, Level) = (kind, level);

    public bool IsBubble => BubbleUntil > 0;
    public bool Is(Piece other) => Kind == other.Kind && Level == other.Level;
    public bool Is(string kind, int level) => Kind == kind && Level == level;
}

[Serializable]
public class Spot
{
    public int Weeds; // merges beside it until they are gone
    public Piece? Piece;
}

[Serializable]
public class Want
{
    public string Kind = "";
    public int Level = 1;
    public bool Daily; // the flower of the day when the order came: pays double
}

[Serializable]
public class Order
{
    public string Customer = "";
    public List<Want> Wants = [];
    public string Gift = ""; // a generator, may be empty
    public int Coins; // what it pays, fixed when it comes
    public long ComesAt; // UTC ticks, 0 = it is here
}

// Everything that is saved, but for the coins and the energy: the shared systems keep those. Unity turns it into JSON, so it has public fields.
[Serializable]
public class MergeState
{
    public bool Started;
    public uint Seed, Random; // Random = where the numbers from the seed are now
    public Spot[] Spots = []; // row by row
    public List<Piece> Bag = [], Gifts = []; // gifts wait until there is room
    public int BagSlots;
    public bool Double; // two energy for an item one level higher
    public List<Order> Orders = []; // one for each size
    public List<int> Served = []; // by customer
    public int BigServed, DailyDone; // DailyDone = the day its flower was last sold
    public int Parts; // restored ones
    public List<string> Seen = []; // items the player has had, for the book
}
