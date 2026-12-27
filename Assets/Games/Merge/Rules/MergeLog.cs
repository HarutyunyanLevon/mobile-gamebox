using System.Text;

namespace Gamebox.Merge.Rules;

// The kinds of entries in the flower shop's log.
public static class LogFlag
{
    public const string Merges = "Merges", Generators = "Generators", Orders = "Orders", Coins = "Coins", Board = Log.BoardFlag;
    public static readonly string[] All = [Merges, Generators, Orders, Coins, Board];
}

public class MergeLog : Log
{
    readonly MergeConfig _cfg;

    public MergeLog(MergeConfig cfg) => _cfg = cfg;

    public void Board(MergeGame game) => Info(BoardText(game), LogFlag.Board);

    string Name(Piece p) => Name(p.Kind, p.Level);
    string Name(string kind, int level) => $"{_cfg.TitleOf(kind, level)} ({level})";

    // Call before the events are cleared.
    public void Read(MergeGame game)
    {
        foreach (var e in game.Events)
            switch (e)
            {
                case Made m: Info($"Made {Name(m.Piece)} at {At(m.To)}, energy {game.Energy.Count}", LogFlag.Generators, m.From, m.To); break;
                case RestStarted r: Info($"{Name(r.Piece)} at {At(r.Cell)} rests for {game.RestLeft(r.Piece):mm\\:ss}", LogFlag.Generators, r.Cell); break;
                case RestEnded r: Info($"{Name(r.Piece)} at {At(r.Cell)} is ready", LogFlag.Generators, r.Cell); break;
                case GiftCame g: Info($"Gift: {_cfg.TitleOf(g.Kind, 1)}", LogFlag.Generators); break;
                case GiftPlaced g: Info($"{Name(g.Piece)} placed at {At(g.Cell)}", LogFlag.Generators, g.Cell); break;
                case Moved m: Info($"Moved {At(m.From)} to {At(m.To)}", LogFlag.Merges, m.From, m.To); break;
                case Swapped s: Info($"Swapped {At(s.A)} with {At(s.B)}", LogFlag.Merges, s.A, s.B); break;
                case Merged m: Info($"Merged into {Name(m.Piece)} at {At(m.At)}", LogFlag.Merges, m.At); break;
                case WeedsHit w: Info(w.Left > 0 ? $"Weeds at {At(w.Cell)} hit" : $"Weeds at {At(w.Cell)} gone", LogFlag.Merges, w.Cell); break;
                case Uncovered u: Info($"Found {Name(u.Piece)} at {At(u.Cell)}", LogFlag.Merges, u.Cell); break;
                case Bubbled b: Info($"Bubble with {Name(b.Piece)} at {At(b.At)}", LogFlag.Merges, b.At); break;
                case BubblePopped b: Info($"Popped the bubble at {At(b.Cell)} for {b.Coins} coins", LogFlag.Coins, b.Cell); break;
                case BubbleGone b: Info($"The bubble at {At(b.Cell)} left {b.Coins} coins", LogFlag.Coins, b.Cell); break;
                case OrderCame o: Info($"Order {o.Slot + 1}: {Text(o.Order)} for {game.CoinsFor(o.Order)} coins", LogFlag.Orders); break;
                case Served s: Info($"Served order {s.Slot + 1}, {s.Order.Customer}: {Text(s.Order)}, +{s.Coins} coins", LogFlag.Orders, [.. s.Cells]); break;
                case DayChanged d: Info($"Flower of the day: {_cfg.TitleOf(_cfg.DailyChain, d.Level)}", LogFlag.Orders); break;
                case Sold s: Info($"Sold {Name(s.Piece)} at {At(s.Cell)} for {s.Coins} coins", LogFlag.Coins, s.Cell); break;
                case Unsold s: Info($"Took {Name(s.Piece)} back for {s.Coins} coins", LogFlag.Coins, s.Cell); break;
                case PutInBag b: Info($"{Name(b.Piece)} from {At(b.Cell)} into the bag", LogFlag.Merges, b.Cell); break;
                case TakenFromBag b: Info($"{Name(b.Piece)} from the bag to {At(b.Cell)}", LogFlag.Merges, b.Cell); break;
                case BagGrew b: Info($"The bag has {b.Slots} slots, -{b.Coins} coins", LogFlag.Coins); break;
                case EnergyBought b: Info($"Bought {b.Energy} energy for {b.Coins} coins", LogFlag.Coins); break;
                case PartRestored p: Info($"Restored {p.Part.Title}, energy +{p.Part.Energy}", LogFlag.Coins); break;
                case Discovered d: Info($"New: {Name(d.Kind, d.Level)}", LogFlag.Merges); break;
                case Refused r: Warning($"Refused: {r.Why}{(r.Cell is { } c ? $" at {At(c)}" : "")}", LogFlag.Generators); break;
            }
    }

    string Text(Order order) => string.Join(" + ", order.Wants.Select(w => Name(w.Kind, w.Level)));

    public string Export(MergeGame game) => string.Join("\n", new[]
    {
        $"Seed: {game.Seed}", $"Coins: {game.Coins}", $"Energy: {game.Energy.Count}", $"Shop parts: {game.Restored}",
        "Orders:", string.Join("\n", game.Orders.Select(o => o.ComesAt > 0 ? "-" : Text(o))),
        "Board:", BoardText(game), "",
    }.Concat(Lines)) + "\n";

    // Weeds are # and ##, bubbles have a small o.
    string BoardText(MergeGame game)
    {
        var text = new StringBuilder();
        foreach (var c in game.Cells)
        {
            if (c.Col == 0 && c.Row > 0) text.Append('\n');
            else if (c.Col > 0) text.Append(' ');
            string cell = game.WeedsAt(c) > 0 ? new string('#', game.WeedsAt(c)) : game[c] is { } p ? $"{_cfg.SymbolOf(p.Kind)}{p.Level}{(p.IsBubble ? "o" : "")}" : ".";
            text.Append(cell.PadRight(3));
        }
        return text.ToString();
    }
}
