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
    public static Table Row(params int[] kinds)
    {
        var table = new Table(new() { Spots = [.. kinds.Select((_, i) => new TileSpot(2 * i, 0, 0))], Kinds = 1 });
        _ = table.Game;
        table.State.Kinds = kinds;
        return table;
    }

    public TilesGame Game => _game ??= new TilesGame(Cfg, Level, State, Seed, () => Changes++);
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
        return Dealer.Deal(Level, new Pile(Level.Spots), Cfg.Slots, ref random).Order;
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

    public string Look => $"{string.Join(",", State.Kinds)}|{string.Join(",", State.Places)}|{string.Join(",", State.Tray)}|{string.Join(",", State.Out)}|{State.Random}|{Game.Left}|{Game.Result}";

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
