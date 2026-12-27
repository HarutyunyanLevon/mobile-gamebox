namespace Gamebox.Merge.Rules;

// Something that happened. The screen, sounds, quests and the log all read these.
public abstract record MergeEvent;

public enum Refusal { NoEnergy, NoRoom, Resting, Weeds, BagFull, NoCoins }

public record Made(Cell From, Cell To, Piece Piece) : MergeEvent; // by a generator
public record Moved(Cell From, Cell To) : MergeEvent;
public record Swapped(Cell A, Cell B) : MergeEvent;
public record Merged(Cell From, Cell At, Piece Piece) : MergeEvent; // Piece = the new one
public record WeedsHit(Cell Cell, int Left) : MergeEvent;
public record Uncovered(Cell Cell, Piece Piece) : MergeEvent;
public record Bubbled(Cell From, Cell At, Piece Piece) : MergeEvent;
public record BubblePopped(Cell Cell, Piece Piece, int Coins) : MergeEvent; // Coins = paid
public record BubbleGone(Cell Cell, Piece Piece, int Coins) : MergeEvent; // Coins = left behind
public record RestStarted(Cell Cell, Piece Piece) : MergeEvent;
public record RestEnded(Cell Cell, Piece Piece) : MergeEvent;
public record OrderCame(int Slot, Order Order) : MergeEvent;
public record Served(int Slot, Order Order, IReadOnlyList<Cell> Cells, int Coins) : MergeEvent;
public record Sold(Cell Cell, Piece Piece, int Coins) : MergeEvent;
public record Unsold(Cell Cell, Piece Piece, int Coins) : MergeEvent;
public record PutInBag(Cell Cell, Piece Piece) : MergeEvent;
public record TakenFromBag(Cell Cell, Piece Piece) : MergeEvent;
public record BagGrew(int Slots, int Coins) : MergeEvent;
public record EnergyBought(int Energy, int Coins) : MergeEvent;
public record GiftCame(string Kind) : MergeEvent;
public record GiftPlaced(Cell Cell, Piece Piece) : MergeEvent;
public record PartRestored(int Index, ShopPart Part) : MergeEvent;
public record Discovered(string Kind, int Level) : MergeEvent; // the first of its kind
public record DayChanged(int Level) : MergeEvent; // of the new flower of the day
public record Refused(Refusal Why, Cell? Cell) : MergeEvent;
