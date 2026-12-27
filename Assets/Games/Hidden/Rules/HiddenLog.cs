namespace Gamebox.Hidden.Rules;

// The kinds of entries in the hidden object game's log.
public static class LogFlag
{
    public const string Finds = "Finds", Misses = "Misses", Hints = "Hints", Coins = "Coins", List = Log.BoardFlag;
    public static readonly string[] All = [Finds, Misses, Hints, Coins, List];
}

// An entry about a thing has one cell, whose row is the thing's layer in the scene: a click on the line can frame it.
public class HiddenLog : Log
{
    public void List(HiddenGame game) => Info(ListText(game), LogFlag.List);

    // Call before the events are cleared.
    public void Read(HiddenGame game)
    {
        foreach (var e in game.Events)
            switch (e)
            {
                case Found f: Info(Text($"found {f.Thing} ({game.Visit?.Passengers[f.Wish.Owner]}) {f.Seconds:0.0} s, model {f.Model:0.0} s, zoom {f.Zoom:0.0}, combo {f.Combo}, +{f.Points}"), LogFlag.Finds, Layer(game, f.Thing)); break;
                case PassengerDone p: Info($"{p.Name} has everything", LogFlag.Finds); break;
                case Opened o: Info($"opened {o.Part}", LogFlag.Finds); break;
                case Missed m: Info(Text($"miss at {m.At.X:0},{m.At.Y:0}"), LogFlag.Misses); break;
                case CloseMiss c: Info(Text($"miss at {c.At.X:0},{c.At.Y:0}, close: {c.Thing} is not {c.Name}'s, no {c.Trait}"), LogFlag.Misses, Layer(game, c.Thing)); break;
                case Calmed c: Info(Text($"too many misses, {c.Seconds:0.#} s without taps"), LogFlag.Misses); break;
                case Hinted h: Info($"sniff for {Text(h.Hint)}, {h.SniffsLeft} left", LogFlag.Hints, Layer(game, h.Hint.Thing)); break;
                case HelpGiven h: Info($"help for {Text(h.Hint)}", LogFlag.Hints, Layer(game, h.Hint.Thing)); break;
                case VisitFinished f: Info(Text($"visit {Text(f.Visit)}: {f.Visit.Seconds:0} s, {f.Visit.Points}, {f.Stars} stars, +{f.Coins}{(f.Double ? " (double)" : "")}"), LogFlag.Coins); break;
                case RankUp r: Info($"{r.Scene} has rank {r.Rank}, +{r.Coins}", LogFlag.Coins); break;
                case Repaired r: Info($"repaired {r.Repair} in {r.Scene}, -{r.Price}", LogFlag.Coins); break;
                case CatFound c: Info($"the cat, +{c.Coins}", LogFlag.Coins); break;
                case OddityFound o: Info($"oddity {o.Thing}, +{o.Coins}", LogFlag.Coins, Layer(game, o.Thing)); break;
                case RushFinished r: Info($"rush hour {r.Scene}: {r.Finds} finds{(r.Best ? ", the best" : "")}, +{r.Coins}", LogFlag.Coins); break;
            }
    }

    static string Text(FormattableString text) => FormattableString.Invariant(text);
    static string Text(Hint hint) => $"{hint.Thing}{(hint.Part != "" ? $" in {hint.Part}" : "")}{(hint.Hop ? ", it hops" : "")}";
    static string Text(Visit v) => $"{v.Scene} {v.Arrangement} {v.Kind.ToString().ToLowerInvariant()} {(v.Rush ? "rush" : v.Evening ? "evening" : "day")} seed {v.Seed}";

    static Cell[] Layer(HiddenGame game, string thing)
    {
        if (game.Visit is not { } v) return [];
        int layer = Array.FindIndex(game.SceneOf(v.Scene).layers, l => l.thing == thing && l.IsIn(v.Arrangement));
        return layer < 0 ? [] : [new Cell(layer, 0)];
    }

    static string ListText(HiddenGame game) => game.Visit is not { } v ? "no visit" : Text(v) + "\n" + string.Join("\n", v.Wishes.Select(w =>
        Text($"{(w.Found ? "x" : w.Slot < 0 ? " " : (w.Slot + 1).ToString())} {w.Thing} ({v.Passengers[w.Owner]}){(w.Found ? "" : Text($" {game.ModelSeconds(w):0.0} s"))}{(w.Help > 0 ? ", helped" : "")}")));

    public string Export(HiddenGame game) => string.Join("\n", new[] { $"Coins: {game.Coins}", ListText(game), "" }.Concat(Lines)) + "\n";
}
