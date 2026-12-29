namespace Gamebox.Tiles.Rules;

// One player, three skills: how many taps it thinks ahead, how many lines it keeps in mind, how often it taps without thinking.
// For the choice of seeds, the balance and autoplay.
public class Robot
{
    public static readonly Robot Careless = new(1, 1, 0.15, 3), Average = new(3, 6, 0.05, 1), Careful = new(7, 24, 0, 0);

    readonly int _depth, _width;
    readonly double _slip, _noise;

    Robot(int depth, int width, double slip, double noise) => (_depth, _width, _slip, _noise) = (depth, width, slip, noise);

    // What the eye gets: nothing about the faces of hidden tiles, or that hidden tiles exist.
    class Sight
    {
        public readonly int Count, Held, Slots;
        public readonly int[] Kind; // -1 = not seen
        public readonly Blocker[] Blocker;
        public readonly bool[] Wet;
        public readonly int[] Partner;
        public readonly Bits[] CoveredBy; // only by tiles that are seen
        public readonly Bits Unseen; // gone or not seen
        public readonly ulong Tray; // 2 bits for each kind
        public readonly List<int> Free = new();

        public Sight(TilesGame game)
        {
            (Count, Held, Slots) = (game.Pile.Count, game.Tray.Count, game.Slots);
            (Kind, CoveredBy, Blocker, Wet, Partner) = (new int[Count], new Bits[Count], new Blocker[Count], new bool[Count], new int[Count]);
            foreach (int tile in game.Tray) Tray += 1UL << (2 * game.KindOf(tile));
            for (int i = 0; i < Count; i++)
            {
                Kind[i] = game.IsSeen(i) ? game.KindOf(i) : -1;
                (Blocker[i], Wet[i], Partner[i]) = (game.BlockerOn(i), game.IsWet(i), game.Pile.Partner(i));
                // a closed envelope hides its face, but covers what lies under it
                if (Kind[i] < 0 && !(game.IsClosed(i) && game.Pile.IsSeen(i, game.Gone))) Unseen = Unseen.With(i);
                if (game.IsFree(i)) Free.Add(i);
            }
            for (int i = 0; i < Count; i++)
                if (Kind[i] >= 0 && game.PlaceOf(i) == Place.Pile) CoveredBy[i] = game.Pile.CoveredBy(i).Except(Unseen);
        }

        // At the given number of taps from now, in a line where these are gone.
        public bool IsFree(int tile, Bits gone, int taps) => Kind[tile] >= 0 && !gone.Has(tile) && CoveredBy[tile].Except(gone).Empty && Blocker[tile] switch
        {
            Rules.Blocker.Seal => false,
            Rules.Blocker.Ink => Wet[tile] == ((taps & 1) == 1),
            Rules.Blocker.String => CoveredBy[Partner[tile]].Except(gone).Empty,
            _ => true,
        };
    }

    readonly record struct Line(Bits Gone, ulong Tray, int Held, int First, double Score);

    // The tile to tap, in a game that is not over.
    public int Choose(TilesGame game, Random random)
    {
        var v = new Sight(game);
        if (v.Free.Count == 1) return v.Free[0];
        if (_slip > 0 && random.NextDouble() < _slip) return v.Free[random.Next(v.Free.Count)];
        var lines = new List<Line> { new(v.Unseen, v.Tray, v.Held, -1, 0) };
        var met = new HashSet<Bits>();
        for (int d = 0; d < _depth; d++)
        {
            var next = new List<Line>();
            met.Clear();
            foreach (var line in lines)
                for (int i = 0; i < v.Count; i++)
                {
                    if (!v.IsFree(i, line.Gone, d)) continue;
                    int other = v.Blocker[i] == Blocker.String ? v.Partner[i] : -1;
                    var gone = other < 0 ? line.Gone.With(i) : line.Gone.With(i).With(other);
                    if (!met.Add(gone)) continue;
                    var (tray, held) = (line.Tray, line.Held);
                    Take(v.Kind[i], ref tray, ref held);
                    if (other >= 0) Take(v.Kind[other], ref tray, ref held);
                    if (held >= v.Slots) continue;
                    double score = Score(v, gone, tray, held) + (_noise > 0 ? random.NextDouble() * _noise : 0);
                    next.Add(new(gone, tray, held, line.First < 0 ? i : line.First, score));
                }
            if (next.Count == 0) break; // the picture ends here, or every line loses
            next.Sort((a, b) => b.Score.CompareTo(a.Score));
            if (next.Count > _width) next.RemoveRange(_width, next.Count - _width);
            lines = next;
        }
        return lines[0].First >= 0 ? lines[0].First : v.Free[random.Next(v.Free.Count)];
    }

    static void Take(int kind, ref ulong tray, ref int held)
    {
        int shift = 2 * kind;
        tray += 1UL << shift;
        held++;
        if ((tray >> shift & 3) != TilesGame.Triple) return;
        tray &= ~(3UL << shift);
        held -= TilesGame.Triple;
    }

    // Few tiles in the tray, partners in sight for those that are there, and many tiles to choose from.
    static double Score(Sight v, Bits gone, ulong tray, int held)
    {
        const int soon = 2; // tiles over one: deeper ones are no help
        Span<int> free = stackalloc int[TileLevel.MostKinds], dim = stackalloc int[TileLevel.MostKinds];
        free.Clear(); dim.Clear();
        int open = 0;
        for (int i = 0; i < v.Count; i++)
        {
            if (gone.Has(i) || v.Kind[i] < 0) continue;
            var over = v.CoveredBy[i].Except(gone);
            if (over.Empty) { free[v.Kind[i]]++; open++; }
            else if (over.Count <= soon) dim[v.Kind[i]]++;
        }
        double score = -0.5 * held * held + 0.25 * open;
        for (int k = 0; k < TileLevel.MostKinds; k++)
        {
            int have = (int)(tray >> (2 * k) & 3);
            if (have == 0) { if (free[k] >= TilesGame.Triple) score += 1; continue; }
            int lack = TilesGame.Triple - have, now = Math.Min(lack, free[k]), later = Math.Min(lack - now, dim[k]);
            score -= later * 0.5 + (lack - now - later) * 1.5; // never a plus: a robot that is paid for open triples hoards them
        }
        return score;
    }
}
