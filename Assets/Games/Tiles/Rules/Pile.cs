namespace Gamebox.Tiles.Rules;

// A set of tiles.
// shortcut: at most 128 tiles in a pile, add words when a layout needs more
public readonly struct Bits : IEquatable<Bits>
{
    public const int Most = 128;

    readonly ulong _a, _b;
    Bits(ulong a, ulong b) => (_a, _b) = (a, b);

    static Bits One(int i) => i < 64 ? new(1UL << i, 0) : new(0, 1UL << (i - 64));
    public bool Has(int i) => ((i < 64 ? _a >> i : _b >> (i - 64)) & 1) != 0;
    public bool Empty => (_a | _b) == 0;
    public Bits With(int i) { var one = One(i); return new(_a | one._a, _b | one._b); }
    public Bits Without(int i) => Except(One(i));
    public Bits Except(Bits o) => new(_a & ~o._a, _b & ~o._b);
    public Bits And(Bits o) => new(_a & o._a, _b & o._b);

    public int Count
    {
        get
        {
            int n = 0;
            for (ulong a = _a; a != 0; a &= a - 1) n++;
            for (ulong b = _b; b != 0; b &= b - 1) n++;
            return n;
        }
    }

    public bool Equals(Bits o) => _a == o._a && _b == o._b;
    public override bool Equals(object? o) => o is Bits b && Equals(b);
    public override int GetHashCode() => HashCode.Combine(_a, _b);
}

// How the tiles of a level lie on each other. Never changes: what is gone comes from outside.
public class Pile
{
    public const int TileSize = 2; // half tiles

    readonly Bits[] _coveredBy; // all higher tiles that overlap
    readonly Bits[,] _quarterBy; // the same, for each quarter of the face
    readonly Bits[] _beside; // share a part of an edge, on any layer
    readonly int[] _partner;

    public TileSpot[] Spots { get; }
    public int Count => Spots.Length;
    public int[] DrawOrder { get; } // lowest layer first, in a layer row by row
    public uint Id { get; } // another layout has another one
    public Bits Seals { get; }

    public Pile(TileSpot[] spots)
    {
        int n = spots.Length;
        if (n == 0 || n % TilesGame.Triple != 0 || n > Bits.Most) throw new InvalidDataException($"{n} tiles: it must be a multiple of {TilesGame.Triple}, at most {Bits.Most}");
        Spots = spots;
        (_coveredBy, _quarterBy, _beside, _partner, DrawOrder) = (new Bits[n], new Bits[n, 4], new Bits[n], new int[n], new int[n]);
        Id = 2166136261; // FNV
        for (int i = 0; i < n; i++)
        {
            DrawOrder[i] = i;
            _partner[i] = -1;
            var s = spots[i];
            foreach (int part in stackalloc[] { s.X, s.Y, s.Layer, (int)s.Blocker, s.Pair, s.Wet ? 1 : 0 }) Id = (Id ^ (uint)part) * 16777619;
            for (int j = 0; j < n; j++) if (i != j) Meet(i, j);
        }
        for (int i = 0; i < n; i++) CheckBlocker(i);
        for (int i = 0; i < n; i++) if (spots[i].Blocker == Blocker.Seal) Seals = Seals.With(i);
        Array.Sort(DrawOrder, (a, b) => (spots[a].Layer, spots[a].Y, spots[a].X).CompareTo((spots[b].Layer, spots[b].Y, spots[b].X)));
    }

    void Meet(int i, int by)
    {
        int dx = Spots[by].X - Spots[i].X, dy = Spots[by].Y - Spots[i].Y, far = Math.Max(Math.Abs(dx), Math.Abs(dy)), near = Math.Min(Math.Abs(dx), Math.Abs(dy));
        if (far == TileSize && near < TileSize) _beside[i] = _beside[i].With(by);
        if (Spots[i].Blocker == Blocker.String && Spots[by].Blocker == Blocker.String && Spots[i].Pair == Spots[by].Pair)
        {
            if (_partner[i] >= 0 || far != TileSize || near != 0 || Spots[i].Layer != Spots[by].Layer) throw new InvalidDataException($"String {Spots[i].Pair} must tie two tiles side by side on one layer");
            _partner[i] = by;
        }
        if (Math.Abs(dx) >= TileSize || Math.Abs(dy) >= TileSize || Spots[by].Layer < Spots[i].Layer) return;
        if (Spots[by].Layer == Spots[i].Layer) throw new InvalidDataException($"Tiles {i} and {by} overlap on one layer");
        _coveredBy[i] = _coveredBy[i].With(by);
        for (int q = 0; q < 4; q++)
        {
            int x = (q & 1) - dx, y = (q >> 1) - dy;
            if (x is >= 0 and < TileSize && y is >= 0 and < TileSize) _quarterBy[i, q] = _quarterBy[i, q].With(by);
        }
    }

    void CheckBlocker(int i)
    {
        string? wrong = Spots[i].Blocker switch
        {
            Blocker.Seal when _beside[i].Empty => "seal has no neighbour to break it",
            Blocker.String when _partner[i] < 0 => "string has one end",
            Blocker.Envelope when _coveredBy[i].Empty || !IsSeen(i, default) => "envelope must be covered and show a quarter",
            _ => null,
        };
        if (wrong != null) throw new InvalidDataException($"Tile {i}: its {wrong}");
    }

    public Bits CoveredBy(int tile) => _coveredBy[tile];
    public Bits Beside(int tile) => _beside[tile];
    public int Partner(int tile) => _partner[tile]; // the other end of its string, or -1
    public bool IsUncovered(int tile, Bits gone) => !gone.Has(tile) && _coveredBy[tile].Except(gone).Empty;

    // At least a quarter of its face shows.
    public bool IsSeen(int tile, Bits gone)
    {
        if (gone.Has(tile)) return false;
        for (int q = 0; q < 4; q++)
            if (_quarterBy[tile, q].Except(gone).Empty) return true;
        return false;
    }
}
