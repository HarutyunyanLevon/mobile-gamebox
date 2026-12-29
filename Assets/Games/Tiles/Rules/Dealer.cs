namespace Gamebox.Tiles.Rules;

// Xorshift: its state is one number that can be saved.
static class Dice
{
    public static uint Roll(ref uint state)
    {
        state ^= state << 13; state ^= state >> 17; state ^= state << 5;
        return state;
    }

    public static int Below(ref uint state, int count) => (int)(Roll(ref state) % (uint)count);
    public static bool Chance(ref uint state, float chance) => Roll(ref state) / 4294967296.0 < chance;

    public static void Mix(ref uint state, List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Below(ref state, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

// Plays the pile first, by all its rules, and gives the faces after: the order it plays is a winning order.
public static class Dealer
{
    const int Tries = 50;

    // Kinds = the face of each tile, Order = the taps that win. A seed that finds none in all its tries gives the last one: level tool and tests refuse it.
    public static (int[] Kinds, int[] Order) Deal(TileLevel level, Pile pile, int slots, ref uint random, int couriers = 0)
    {
        var bag = new List<int>();
        for (int i = 0; i < pile.Count / TilesGame.Triple - (level.Gold ? 1 : 0); i++) bag.Add(i % level.Kinds);
        var start = new TilesState { Random = 1, Pile = pile.Id, Kinds = new int[pile.Count], Places = new Place[pile.Count] };
        Play(level, pile, start, bag, level.Gold, slots, couriers, ref random, out var deal);
        return deal;
    }

    // Changes the faces of the tiles that are left among themselves. Null = no way to win was found, as with six different tiles in the tray.
    internal static (int[] Kinds, int[] Order)? DealAgain(TileLevel level, Pile pile, TilesState state, int slots, int couriers)
    {
        var left = new int[TileLevel.MostKinds];
        for (int i = 0; i < pile.Count; i++) if (state.Places[i] is Place.Pile or Place.Out) left[state.Kinds[i]]++;
        bool pair = false;
        foreach (int tile in state.Tray)
        {
            int held = state.Tray.FindAll(t => state.Kinds[t] == state.Kinds[tile]).Count;
            pair |= held == 2;
            if (state.Tray.Find(t => state.Kinds[t] == state.Kinds[tile]) == tile) left[state.Kinds[tile]] -= TilesGame.Triple - held;
        }
        if (state.Tray.Count >= slots - 1 && !pair) return null;
        var bag = new List<int>();
        for (int kind = 0; kind < TileLevel.GoldKind; kind++)
            for (int i = 0; i < left[kind] / TilesGame.Triple; i++) bag.Add(kind);
        return Play(level, pile, state, bag, left[TileLevel.GoldKind] >= TilesGame.Triple, slots, couriers, ref state.Random, out var deal) ? deal : null;
    }

    // Couriers may change what is free, so an order counts only when it wins with them.
    static bool Play(TileLevel level, Pile pile, TilesState start, List<int> bag, bool gold, int slots, int couriers, ref uint random, out (int[] Kinds, int[] Order) deal)
    {
        deal = default;
        for (int i = 0; i < Tries; i++)
        {
            deal = Once(level, pile, start, [.. bag], gold, slots, ref random);
            var state = start.Copy();
            state.Kinds = (int[])deal.Kinds.Clone();
            var game = new TilesGame(new() { Slots = slots, Couriers = couriers }, level, state, pile);
            if (Array.TrueForAll(deal.Order, game.Tap) && game.Result == Result.Won) return true;
        }
        return false;
    }

    // bag = the kinds of whole triples.
    static (int[], int[]) Once(TileLevel level, Pile pile, TilesState start, List<int> bag, bool gold, int slots, ref uint random)
    {
        Dice.Mix(ref random, bag);
        if (gold) bag.Insert(bag.Count / 3, TileLevel.GoldKind); // not at once
        int hold = slots - 1; // the most tiles it keeps between two taps
        var state = start.Copy();
        var game = new TilesGame(new() { Slots = slots, Couriers = 0 }, level, state, pile);
        var (free, order) = (new List<int>(), new List<int>());
        while (game.Left > 0)
        {
            free.Clear();
            for (int i = 0; i < pile.Count; i++) if (game.IsFree(i)) free.Add(i);
            int tile = free[Dice.Below(ref random, free.Count)];
            if (Dice.Chance(ref random, level.Tangle))
                foreach (int i in free) if (pile.Spots[i].Layer < pile.Spots[tile].Layer) tile = i;
            var tray = state.Tray.ConvertAll(game.KindOf);
            state.Kinds[tile] = Next(bag, tray, hold, level.Tangle, ref random);
            if (game.BlockerOn(tile) == Blocker.String) state.Kinds[pile.Partner(tile)] = Next(bag, tray, hold, level.Tangle, ref random);
            order.Add(tile);
            if (!game.Tap(tile)) throw new InvalidOperationException("The dealer lost its own game");
        }
        return (state.Kinds, [.. order]);
    }

    // The kind for the next tile, which goes into tray. Never a second triple of a kind that lies in the tray: others would clear than it thinks.
    static int Next(List<int> bag, List<int> tray, int hold, float tangle, ref uint random)
    {
        int Count(int kind) => tray.FindAll(k => k == kind).Count;
        int next = bag.FindIndex(k => !tray.Contains(k)), pair = tray.FindIndex(k => Count(k) == 2), kind;
        // a full tray without a pair in it could not go on
        bool canOpen = next >= 0 && (tray.Count + 1 < hold || (tray.Count + 1 == hold && pair >= 0));
        if (tray.Count == 0 || (canOpen && Dice.Chance(ref random, tangle)))
        {
            kind = bag[next];
            bag.RemoveAt(next);
        }
        else kind = tray[tray.Count >= hold ? pair : 0];
        if (Count(kind) == 2) tray.RemoveAll(k => k == kind);
        else tray.Add(kind);
        return kind;
    }
}
