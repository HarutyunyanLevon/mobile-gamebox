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

// Plays the pile first and gives the faces after: the order it plays is a winning order.
public static class Dealer
{
    // Kinds = the face of each tile, Order = the taps that win.
    public static (int[] Kinds, int[] Order) Deal(TileLevel level, Pile pile, int slots, ref uint random)
    {
        var bag = new List<int>();
        for (int i = 0; i < pile.Count / TilesGame.Triple; i++) bag.Add(i % level.Kinds);
        var kinds = new int[pile.Count];
        return (kinds, Play(pile, default, kinds, bag, new(), level.Tangle, slots, ref random));
    }

    // Changes the faces of the tiles that are left among themselves. tray = the kinds in it.
    // Null = no faces could win: one more tile fills the tray, and it holds no pair.
    public static int[]? DealAgain(Pile pile, Bits gone, int[] kinds, List<int> tray, float tangle, int slots, ref uint random)
    {
        var open = new List<(int Kind, int Taken)>(); // equal ones lie side by side
        foreach (int kind in tray)
            if (open.Count > 0 && open[^1].Kind == kind) open[^1] = (kind, 2);
            else open.Add((kind, 1));
        if (tray.Count >= slots - 1 && !open.Exists(o => o.Taken == 2)) return null;

        var left = new int[TileLevel.MostKinds];
        for (int i = 0; i < pile.Count; i++) if (!gone.Has(i)) left[kinds[i]]++;
        foreach (var (kind, taken) in open) left[kind] -= TilesGame.Triple - taken;
        var bag = new List<int>();
        for (int kind = 0; kind < left.Length; kind++)
            for (int i = 0; i < left[kind] / TilesGame.Triple; i++) bag.Add(kind);
        return Play(pile, gone, kinds, bag, open, tangle, slots, ref random);
    }

    // bag = the kinds of whole triples, open = the triples that the tray has a part of, oldest first.
    static int[] Play(Pile pile, Bits gone, int[] kinds, List<int> bag, List<(int Kind, int Taken)> open, float tangle, int slots, ref uint random)
    {
        Dice.Mix(ref random, bag);
        int hold = slots - 1; // the most tiles it keeps between two taps
        int next = 0, held = 0;
        foreach (var (_, taken) in open) held += taken;
        var free = new List<int>();
        var order = new int[pile.Count - gone.Count];
        for (int step = 0; step < order.Length; step++)
        {
            free.Clear();
            for (int i = 0; i < pile.Count; i++)
                if (pile.IsFree(i, gone)) free.Add(i);
            int tile = free[Dice.Below(ref random, free.Count)];
            if (Dice.Chance(ref random, tangle))
                foreach (int i in free) if (pile.Spots[i].Layer < pile.Spots[tile].Layer) tile = i;
            order[step] = tile;
            gone = gone.With(tile);

            int pair = open.FindIndex(o => o.Taken == 2);
            // a full tray without a pair in it could not go on
            bool canOpen = next < bag.Count && (held + 1 < hold || (held + 1 == hold && pair >= 0));
            if (open.Count == 0 || (canOpen && Dice.Chance(ref random, tangle)))
            {
                kinds[tile] = bag[next];
                open.Add((bag[next++], 1));
                held++;
                continue;
            }
            int at = held == hold ? pair : 0;
            var (kind, count) = open[at];
            kinds[tile] = kind;
            if (count == 2) { open.RemoveAt(at); held -= 2; }
            else { open[at] = (kind, 2); held++; }
        }
        return order;
    }
}
