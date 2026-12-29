using System.Xml.Serialization;

namespace Gamebox.Tiles.Rules.Tests;

// A level on a table, with faces that a test may choose.
class Table
{
    public TilesConfig Cfg = new();
    public TileLevel Level;
    public TilesState State = new();
    public uint Seed;
    public int Changes;
    TilesGame? _game;

    public Table(TileLevel level, uint seed = 12345) => (Level, Seed) = (level, seed);

    // Free tiles side by side with these faces.
    public static Table Row(params int[] kinds) => Of([.. kinds.Select((_, i) => new TileSpot(2 * i, 0, 0))], kinds);

    // Tiles that lie apart, but for the first ones. Three of a face are gold with GoldKind.
    public static Table Apart(TileSpot[] first, params int[] kinds) => Of([.. first, .. Enumerable.Range(first.Length, kinds.Length - first.Length).Select(i => new TileSpot(3 * i, 100, 0))], kinds);

    static Table Of(TileSpot[] spots, int[] kinds)
    {
        var table = new Table(new() { Spots = spots, Kinds = 1 });
        _ = table.Game;
        table.State.Kinds = kinds;
        return table;
    }

    public TilesGame Game => _game ??= new TilesGame(Cfg, Level, State, Seed, () => Changes++);
    public TilesEvent[] Told(TilesEventKind kind) => [.. Game.Events.Where(e => e.Kind == kind)];
    public int[] TrayKinds => [.. Game.Tray.Select(Game.KindOf)];

    public Table Tap(params int[] tiles)
    {
        foreach (int tile in tiles) Assert.That(Game.Tap(tile), $"tile {tile}");
        return this;
    }

    // The winning order of what was dealt.
    public int[] Solution()
    {
        uint random = Seed;
        return Dealer.Deal(Level, new Pile(Level.Spots), Cfg.Slots, ref random, Cfg.Couriers).Order;
    }

    // As after closing and opening the app: the game gets what a file would keep.
    public void Reopen()
    {
        var xml = new XmlSerializer(typeof(TilesState));
        var file = new StringWriter();
        xml.Serialize(file, State);
        State = (TilesState)xml.Deserialize(new StringReader(file.ToString()))!;
        _game = null;
    }

    public string Look => $"{string.Join(",", State.Kinds)}|{string.Join(",", State.Places)}|{string.Join(",", State.Tray)}|{string.Join(",", State.Out)}|{string.Join(",", State.Opened)}|{State.Random}|{State.Taps}|{Game.Express}|{Game.Score}|{Game.Boosters}|{string.Join(",", Enumerable.Range(0, Game.Pile.Count).Where(Game.IsFree))}|{Game.Left}|{Game.Result}";

    // Any blockers in any place where they are allowed.
    public static TileLevel Blocked(TileLevel level, int seed)
    {
        var random = new Random(seed);
        for (int n = 0; n < level.Spots.Length / 2; n++)
        {
            var was = (TileSpot[])level.Spots.Clone();
            int i = random.Next(was.Length), j = random.Next(was.Length);
            var blocker = (Blocker)random.Next(1, 5);
            if (blocker == Blocker.String) j = Array.FindIndex(was, s => s.Layer == was[i].Layer && s.Y == was[i].Y && s.X == was[i].X + 2);
            else j = i;
            if (j < 0 || was[i].Blocker != Blocker.None || was[j].Blocker != Blocker.None) continue;
            foreach (int t in new[] { i, j }) level.Spots[t] = new(was[t].X, was[t].Y, was[t].Layer, blocker, n, random.Next(2) == 0);
            try { _ = new Pile(level.Spots); }
            catch (InvalidDataException) { level.Spots = was; }
        }
        return level;
    }

    static TileSpot[] Make(params (int Layer, int X, int Y, int Columns, int Rows)[] blocks) =>
        [.. from b in blocks from y in Enumerable.Range(0, b.Rows) from x in Enumerable.Range(0, b.Columns) select new TileSpot(b.X + 2 * x, b.Y + 2 * y, b.Layer)];

    public static TileLevel Pyramid(int kinds = 5, float tangle = 0.5f) => new()
    {
        Spots = Make((0, 0, 0, 4, 4), (1, 1, 1, 3, 3), (2, 2, 2, 2, 2), (3, 3, 3, 1, 1)), Kinds = kinds, Tangle = tangle, Seeds = [1],
    };

    public static TileLevel Hill(int kinds = 22, float tangle = 0.4f) => new()
    {
        Spots = Make((0, 0, 0, 6, 6), (1, 1, 1, 5, 5), (2, 2, 2, 4, 4), (3, 3, 3, 3, 3), (4, 4, 4, 2, 2)), Kinds = kinds, Tangle = tangle, Seeds = [1],
    };
}
