namespace Gamebox.Tiles.Rules;

public enum Blocker { None, Seal, String, Envelope, Ink }
public enum Booster { Undo, TakeOut, Shuffle, Magnet }

[Serializable]
public struct BoosterRule
{
    public Booster Booster;
    public int OpensAfter, Gift; // the first win of this level opens it and brings some
    public BoosterRule(Booster booster, int opensAfter, int gift) => (Booster, OpensAfter, Gift) = (booster, opensAfter, gift);
}

[Serializable]
public struct AlbumPage
{
    public int OpensAt, Clears; // the first level with its pictures; what each of them needs
    public AlbumPage(int opensAt, int clears) => (OpensAt, Clears) = (opensAt, clears);
}

[Serializable]
public struct PicturePair
{
    public int A, B;
    public PicturePair(int a, int b) => (A, B) = (a, b);
    public bool Has(int picture) => picture == A || picture == B;
}

// The same for all levels. Levels are counted from 1 here.
[Serializable]
public class TilesConfig
{
    public int Slots = 7; // of the tray: full = lost
    public int TakeOut = 3; // tiles that leave the tray at once, also to go on after a loss
    public int ContinueKeeps = 5; // at most so many stay in the tray then
    public int ExpressWindow = 2; // taps from one clear to the next
    public int ExpressMost = 5; // the highest factor for points
    public int ClearPoints = 100;
    public int Couriers = 3;
    public int[] HelpAfter = [3, 6]; // losses of a level after which a try starts with one more free take out

    // Pictures in the order of the album, the gold one last.
    public string[] Pictures =
    [
        "tulip", "cactus", "watering can", "bee", "teapot", "bow",
        "umbrella", "suitcase", "locomotive", "pocket watch", "top hat", "mitten",
        "candy", "cherries", "pretzel", "butterfly", "pear", "rocket",
        "post horn", "post box", "robin", "bicycle", "key", "rubber stamp",
        "lighthouse", "cat", "sailing boat", "moon", "acorn", "gold",
    ];
    public PicturePair[] Apart = [new(3, 15), new(9, 27), new(9, 18), new(13, 28), new(4, 2)]; // too alike for one level
    public AlbumPage[] Pages = [new(1, 3), new(1, 6), new(6, 8), new(11, 8), new(16, 8)];
    public int GoldClears = 5;

    public BoosterRule[] Boosters = [new(Booster.Undo, 2, 3), new(Booster.TakeOut, 6, 2), new(Booster.Shuffle, 11, 2), new(Booster.Magnet, 16, 2)];
    public int WinCoins = 30, HardCoins = 60, StarCoins = 5;
    public int HardEvery = 5;
    public Booster[] HardGifts = [Booster.Undo, Booster.Undo, Booster.Shuffle, Booster.TakeOut, Booster.TakeOut, Booster.Magnet];
    public int PageCoins = 100, AlbumCoins = 200;
    public Booster PageGift = Booster.Magnet;
    public int LetterOpensAfter = 10, LetterCoins = 50, LetterGiftEvery = 7;
    public Booster[] LetterGifts = [Booster.TakeOut, Booster.Magnet];

    public int GoldPicture => Pictures.Length - 1;
    public int PageSize => Pictures.Length / Pages.Length;
    public int Points(int express) => ClearPoints * Math.Clamp(express, 1, ExpressMost);

    public void Validate()
    {
        if (Slots < TilesGame.Triple) throw new InvalidDataException("The tray must hold three tiles");
        if (TakeOut < 1) throw new InvalidDataException("At least one tile must leave the tray");
        if (ContinueKeeps < 0 || ContinueKeeps >= Slots) throw new InvalidDataException("Going on must make room in the tray");
        if (Pages.Length == 0 || Pictures.Length % Pages.Length != 0) throw new InvalidDataException($"{Pictures.Length} pictures do not fill {Pages.Length} pages");
        if (HardEvery < 1 || LetterGiftEvery < 1 || HardGifts.Length == 0) throw new InvalidDataException("Hard levels and letters need their gifts");
    }

    // The faces of a level: a page that is new in it comes first, then open pages mixed, never two that look alike.
    public int[] ChoosePictures(int level, int kinds, uint seed)
    {
        uint random = seed ^ 0x9E3779B9;
        if (random == 0) random = 1;
        List<int> old = [], fresh = [], chosen = [];
        for (int i = 0; i < GoldPicture; i++)
        {
            int opens = Pages[i / PageSize].OpensAt;
            if (opens <= level) (opens == level && level > 1 ? fresh : old).Add(i);
        }
        Dice.Mix(ref random, fresh);
        Dice.Mix(ref random, old);
        fresh.AddRange(old);
        foreach (int picture in fresh)
            if (chosen.Count < kinds && !Array.Exists(Apart, p => p.Has(picture) && chosen.Exists(p.Has))) chosen.Add(picture);
        if (chosen.Count < kinds) throw new InvalidDataException($"Level {level} has {kinds} kinds but only {chosen.Count} pictures");
        return [.. chosen];
    }
}

// Where a tile lies at the start. X and Y in half tiles, down and to the right; a tile is 2 x 2.
[Serializable]
public struct TileSpot
{
    public int X, Y, Layer;
    public Blocker Blocker;
    public int Pair; // the same for both ends of a string
    public bool Wet; // ink at the start
    public TileSpot(int x, int y, int layer, Blocker blocker = Blocker.None, int pair = 0, bool wet = false) => (X, Y, Layer, Blocker, Pair, Wet) = (x, y, layer, blocker, pair, wet);
}

[Serializable]
public class TileLevel
{
    public const int MostKinds = 32; // the robot counts them in one number
    public const int GoldKind = MostKinds - 1;
    public const int MostStars = 3;

    public TileSpot[] Spots = [];
    public int Kinds = 5; // different faces, without the gold one
    public bool Gold; // one triple calls the couriers
    public float Tangle; // 0..1: how many triples the winning order keeps open, and how deep it digs
    public uint[] Seeds = []; // deals that robots have tried, one after the other for each new try
    public int TwoStars, ThreeStars; // points

    public int StarsFor(int score) => score >= ThreeStars ? MostStars : score >= TwoStars ? 2 : 1;

    public void Validate()
    {
        int triples = new Pile(Spots).Count / TilesGame.Triple - (Gold ? 1 : 0);
        if (Kinds < 1 || Kinds > Math.Min(GoldKind, triples)) throw new InvalidDataException($"{Kinds} kinds do not fit {triples} triples");
        if (Tangle is not (>= 0 and <= 1)) throw new InvalidDataException("Tangle goes from 0 to 1");
        if (Seeds.Length == 0 || Array.IndexOf(Seeds, 0u) >= 0) throw new InvalidDataException("A level needs seeds, and none may be 0");
        if (TwoStars > ThreeStars) throw new InvalidDataException("The third star comes after the second");
    }
}

// A letter of the day: the pile of a level with other seals, settings and one deal.
[Serializable]
public class TileLetter
{
    public int Pile; // the level, from 1
    public int[] Seals = [];
    public int Kinds;
    public float Tangle;
    public uint Seed;
    public int TwoStars, ThreeStars;

    public TileLevel On(TileLevel[] route)
    {
        var spots = Array.ConvertAll(route[Pile - 1].Spots, s => new TileSpot(s.X, s.Y, s.Layer));
        foreach (int i in Seals) spots[i].Blocker = Blocker.Seal;
        return new() { Spots = spots, Kinds = Kinds, Gold = true, Tangle = Tangle, Seeds = [Seed], TwoStars = TwoStars, ThreeStars = ThreeStars };
    }
}
