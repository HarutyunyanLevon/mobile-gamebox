namespace Gamebox.Hidden.Rules;

// Something that happened. The screen, sounds, quests and the log all read these.
public abstract record HiddenEvent;

// Where a hint points, in pixels of the scene. Part = the closed part that the thing is in, or empty. Hop = the thing hops, or that part.
public record Hint(int Slot, string Thing, string Part, Vector2 Middle, float Radius, bool Hop);

public record WishShown(int Slot, Wish Wish) : HiddenEvent; // also for each wish when a visit is opened
public record LessonStarted(Lesson Lesson) : HiddenEvent;
public record Found(int Slot, Wish Wish, string Thing, Vector2 At, int Points, int Combo, float Seconds, float Model, float Zoom) : HiddenEvent; // Seconds = since the last find
public record PassengerDone(int Passenger, string Name) : HiddenEvent;
public record CloseMiss(string Thing, int Slot, string Name, string Trait, Vector2 At) : HiddenEvent; // Trait = what the wanted one has and this one not
public record Missed(Vector2 At) : HiddenEvent;
public record Calmed(string Name, float Seconds) : HiddenEvent; // too many wrong taps
public record ComboChanged(int Combo) : HiddenEvent;
public record Opened(string Part) : HiddenEvent;
public record CatFound(int Coins) : HiddenEvent; // 0 = it only purrs
public record OddityFound(string Thing, int Coins) : HiddenEvent;
public record DogWagged : HiddenEvent;
public record Hinted(Hint Hint, int SniffsLeft) : HiddenEvent; // by a sniff
public record HelpGiven(Hint Hint) : HiddenEvent; // by itself
public record SniffCame(int Sniffs) : HiddenEvent;
public record VisitFinished(Visit Visit, int Stars, int Coins, bool Double) : HiddenEvent;
public record RankUp(string Scene, int Rank, int Coins) : HiddenEvent;
public record Repaired(string Scene, string Repair, int Price) : HiddenEvent;
public record RushFinished(string Scene, int Finds, int Coins, bool Best) : HiddenEvent;
