using System.Linq;
using System.Text;
using Gamebox.Plain;

namespace Gamebox.Tiles.Rules;

// The kinds of entries in the tile game's log.
public static class LogFlag
{
    public const string Taps = "Taps", Clears = "Clears", Blockers = "Blockers", Boosters = "Boosters", Pile = Log.BoardFlag;
    public static readonly string[] All = [Taps, Clears, Blockers, Boosters, Pile];
}

// An entry has one cell for each tile that it is about, whose row is the number of the tile: a click on the line can frame them.
public class TilesLog : Log
{
    readonly TilesConfig _cfg;

    public TilesLog(TilesConfig cfg) => _cfg = cfg;

    // The next tap, which nobody has played yet.
    public void Hint(TilesGame game, int tile) => Info($"next tap: {tile} {_cfg.Pictures[game.PictureOf(tile)]}", "", new Cell(tile, 0));

    // Call before the events are cleared.
    public void Read(TilesGame game)
    {
        string Name(int tile) => _cfg.Pictures[game.PictureOf(tile)];
        for (int i = 0; i < game.Events.Count; i++)
        {
            var e = game.Events[i];
            switch (e.Kind)
            {
                case TilesEventKind.Took: Write($"tap {e.Tile} {Name(e.Tile)}, shelf {e.Value}", LogFlag.Taps, e.Tile); break;
                case TilesEventKind.Refused: Write($"refused {e.Tile}, {(e.Value == 0 ? "covered" : ((Blocker)e.Value).ToString().ToLowerInvariant())}", LogFlag.Taps, e.Tile); break;
                case TilesEventKind.Cleared: Write($"clear {Name(e.Tile)}, {(e.Value == 0 ? "magnet" : $"Express {e.Value}")}, +{_cfg.Points(e.Value)}", LogFlag.Clears, e.Tile, e.Second, e.Third); break;
                case TilesEventKind.Courier when e.Value == 0:
                    var brought = game.Events.Skip(i).TakeWhile(c => c.Kind == TilesEventKind.Courier && (c == e || c.Value > 0)).Select(c => c.Tile).ToArray();
                    Write($"couriers: {string.Join(", ", brought.Select(t => $"{t} {Name(t)}"))}", LogFlag.Clears, brought);
                    break;
                case TilesEventKind.SealBroken: Write($"seal {e.Tile} broken{(e.Second < 0 ? "" : $" by {e.Second}")}", LogFlag.Blockers, e.Tile); break;
                case TilesEventKind.StringCut: Write($"string {e.Tile} and {e.Second} cut", LogFlag.Blockers, e.Tile, e.Second); break;
                case TilesEventKind.EnvelopeOpened: Write($"envelope {e.Tile} open", LogFlag.Blockers, e.Tile); break;
                case TilesEventKind.EnvelopeClosed: Write($"envelope {e.Tile} closed", LogFlag.Blockers, e.Tile); break;
                case TilesEventKind.InkDried: Write($"ink {e.Tile} dry", LogFlag.Blockers, e.Tile); break;
                case TilesEventKind.InkWetted: Write($"ink {e.Tile} wet", LogFlag.Blockers, e.Tile); break;
                case TilesEventKind.WayOut: Warning("nothing is free: the blockers come off", LogFlag.Blockers); break;
                case TilesEventKind.Undone: Write($"undo {e.Tile} {Name(e.Tile)}", LogFlag.Boosters, e.Tile); break;
                case TilesEventKind.PutOut: Write($"take out {e.Tile} {Name(e.Tile)}", LogFlag.Boosters, e.Tile); break;
                case TilesEventKind.Shuffled: Write($"new faces", LogFlag.Boosters); break;
            }
        }
    }

    // Before the career ends the game.
    public void End(TilesGame game, int level, int tries) =>
        Info(FormattableString.Invariant($"level {level} seed {game.Seed} try {tries}: {(game.Result == Result.Won ? $"won, {game.Score} points, {game.Stars} stars" : $"lost, {game.Left} left")}, {Time:0} s, tap {game.Taps}, boosters {game.Boosters}"));

    void Write(string text, string flag, params int[] tiles) => Info(text, flag, [.. tiles.Select(t => new Cell(t, 0))]);

    public void Pile(TilesGame game) => Info(PileText(game), LogFlag.Pile, [.. Enumerable.Range(0, game.Pile.Count).Where(i => game.PlaceOf(i) == Place.Pile).Select(i => new Cell(i, 0))]);

    // Layer by layer from the top, two letters for each half tile: the kind, then the blocker (o seal, = string, e envelope, ~ wet, - dry), small if it is not free.
    string PileText(TilesGame game)
    {
        var text = new StringBuilder($"shelf: {string.Join(" ", game.Tray.Select(t => Letter(game, t)))}\nbeside: {string.Join(" ", game.Out.Select(t => Letter(game, t)))}");
        var here = Enumerable.Range(0, game.Pile.Count).Where(i => game.PlaceOf(i) == Place.Pile).ToArray();
        var spots = game.Pile.Spots;
        foreach (var layer in here.GroupBy(i => spots[i].Layer).OrderByDescending(g => g.Key))
        {
            text.Append($"\nlayer {layer.Key}");
            foreach (var row in layer.GroupBy(i => spots[i].Y).OrderBy(g => g.Key))
            {
                text.Append('\n');
                int x = spots.Min(s => s.X), start = text.Length;
                foreach (int tile in row.OrderBy(i => spots[i].X))
                {
                    text.Append(' ', 2 * (spots[tile].X - x) - (text.Length - start));
                    char mark = game.BlockerOn(tile) switch { Blocker.Seal => 'o', Blocker.String => '=', Blocker.Envelope => 'e', Blocker.Ink => game.IsWet(tile) ? '~' : '-', _ => ' ' };
                    string letter = Letter(game, tile);
                    text.Append(game.IsFree(tile) ? letter : letter.ToLowerInvariant()).Append(mark);
                }
            }
        }
        return text.ToString();
    }

    static string Letter(TilesGame game, int tile) => game.KindOf(tile) is var kind && kind == TileLevel.GoldKind ? "$" : ((char)('A' + kind)).ToString();

    public string Export(TilesGame game) => $"Seed: {game.Seed}\n{PileText(game)}\n\n{string.Join("\n", Lines)}\n";
}
