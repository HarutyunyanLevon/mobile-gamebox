namespace Gamebox.Merge.Rules;

// Items that merge into each other: two of one level make one of the next. Levels count from 1.
[Serializable]
public class Chain
{
    public string Id = ""; // in saves: never change it
    public string Title = "";
    public string Symbol = ""; // one letter for the log
    public string[] Items = []; // their names, first level first
}

[Serializable]
public class GeneratorLevel
{
    public int Taps = 25; // until it rests
    public float RestSeconds = 600;
    public float LuckyChance; // that an item comes one level higher
}

[Serializable]
public class Generator
{
    public string Id = ""; // in saves: never change it
    public string Title = "";
    public string Symbol = "";
    public string Makes = ""; // a chain
    public int Energy = 1; // per tap, 0 = free
    public GeneratorLevel[] Levels = [];
}

// One place for an order. Its size is the taps that its items take.
[Serializable]
public class OrderSize
{
    public int MinTaps = 2, MaxTaps = 8;
    public int MoreTapsPerPart; // the largest grows with each restored part
    public float PairChance = 0.4f; // that it asks for a second item
    public bool FreeItems; // may ask for what generators without energy make
    public bool AsksForDaily; // for the flower of the day
    public int GiftEvery; // each so many of them bring a generator, 0 = never
}

[Serializable]
public class ShopPart
{
    public string Id = "";
    public string Title = "";
    public int Price;
    public int Energy; // a gift
    public string Generator = ""; // a gift, may be empty
}

[Serializable]
public class PlacedItem
{
    public string Kind = "";
    public int Level = 1, Row, Col;
}

[Serializable]
public class HiddenItem
{
    public string Kind = "";
    public int Level = 1, Count = 1;
}

// Edited in the Inspector: Unity needs public fields. Seconds are real time.
[Serializable]
public class MergeConfig
{
    public int Columns = 7, Rows = 9;
    public int OpenColumns = 3, OpenRows = 4; // without weeds, in the middle
    public int ThickWeedsFrom = 2; // cells away from the open middle: from here on weeds need two merges
    public PlacedItem[] Start = [];
    public HiddenItem[] Hidden = []; // under weeds

    public Chain[] Chains = [];
    public Generator[] Generators = [];

    public int MaxEnergy = 100, StartEnergy = 300;
    public float SecondsPerEnergy = 120;
    public int EnergyPack = 50, EnergyPrice = 150; // coins for a pack: more than its taps earn

    public OrderSize[] Orders = []; // one order for each at a time
    public float OrderPause = 30;
    public string[] Customers = [];
    public int CoinsPerTap = 2;

    public string DailyChain = "";
    public int[] DailyLevels = []; // one of them each day
    public int DailyBonus = 2; // times the coins

    public int BubbleFrom = 4; // the level a merge must reach
    public float BubbleChance = 0.05f, BubbleSeconds = 60;
    public float BubblePrice = 0.5f, BubbleRest = 0.125f, SalePrice = 0.25f; // parts of what an item is worth

    public int BagSlots = 4, MaxBagSlots = 8, BagPrice = 150; // the price doubles with each slot

    public ShopPart[] Parts = [];

    // Loops, because both are asked for each piece in each frame and a lambda would make garbage.
    public Chain? ChainOf(string kind)
    {
        foreach (var chain in Chains)
            if (chain.Id == kind) return chain;
        return null;
    }

    public Generator? GeneratorOf(string kind)
    {
        foreach (var generator in Generators)
            if (generator.Id == kind) return generator;
        return null;
    }

    public int LevelsOf(string kind) => ChainOf(kind)?.Items.Length ?? GeneratorOf(kind)?.Levels.Length ?? 0;
    public string SymbolOf(string kind) => ChainOf(kind)?.Symbol ?? GeneratorOf(kind)?.Symbol ?? "?";
    public string TitleOf(string kind, int level) => ChainOf(kind)?.Items[level - 1] ?? GeneratorOf(kind)?.Title ?? kind;

    // Each level takes two of the one before.
    public static int TapsFor(int level) => 1 << (level - 1);
    public int WorthOf(int level) => TapsFor(level) * CoinsPerTap;

    public void Validate()
    {
        var kinds = Chains.Select(c => c.Id).Concat(Generators.Select(g => g.Id)).ToList();
        if (kinds.Distinct().Count() < kinds.Count) throw new InvalidDataException("Two chains or generators have the same id");
        foreach (var g in Generators)
        {
            if (ChainOf(g.Makes) == null) throw new InvalidDataException($"{g.Id} makes '{g.Makes}', which is no chain");
            if (g.Levels.Length == 0 || g.Levels.Any(l => l.Taps < 1)) throw new InvalidDataException($"{g.Id} needs levels with at least 1 tap");
        }
        foreach (var (kind, level) in Start.Select(s => (s.Kind, s.Level)).Concat(Hidden.Select(h => (h.Kind, h.Level))))
            if (level < 1 || level > LevelsOf(kind)) throw new InvalidDataException($"There is no {kind} of level {level}");
        foreach (var part in Parts)
            if (part.Generator != "" && GeneratorOf(part.Generator) == null) throw new InvalidDataException($"{part.Id} brings '{part.Generator}', which is no generator");
        if (DailyLevels.Any(l => l < 1 || l > LevelsOf(DailyChain))) throw new InvalidDataException("The flower of the day is not in its chain");
        if (Customers.Length == 0 || Orders.Length == 0) throw new InvalidDataException("There must be orders and customers");
        if (SecondsPerEnergy <= 0) throw new InvalidDataException("Energy must come back");
    }
}
