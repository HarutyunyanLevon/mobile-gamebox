namespace Gamebox.Hidden.Rules;

[Serializable]
public class Wish
{
    public string Thing = ""; // that it shows; with words and outlines others count too
    public int Owner; // of the visit's passengers
    public int Slot = -1; // -1 = still waits
    public bool Found;
    public int Help; // hints it had: 1 = a circle, more = it hopped
    public Lesson Lesson;
}

[Serializable]
public class Visit
{
    public string Scene = ""; // empty = there is no visit, because Unity's JSON has no null
    public string Arrangement = "";
    public int Version; // of the arrangement when the visit began
    public WishKind Kind;
    public bool Evening, Tutorial, Rush;
    public uint Seed, Random;
    public List<string> Passengers = [];
    public List<Wish> Wishes = []; // in the order they are shown
    public List<string> Found = []; // things that have left the scene
    public List<string> Open = []; // parts
    public int Finds, Points, Combo, Calms;
    public float Seconds; // play time
    public float Pause; // seconds left without taps, after too many wrong ones
}

[Serializable]
public class Played
{
    public WishKind Kind;
    public string Arrangement = "";
    public int Count;
}

[Serializable]
public class SceneState
{
    public string Name = "";
    public int Stars, Repairs, RushBest;
    public int SinceLamps; // finished visits, for the evenings
    public WishKind LastKind; // means nothing before the first visit
    public List<Played> Played = [];
    public List<string> Asked = []; // things of the last finished visit
    public List<string> Oddities = [];
    public bool CatPaid; // until the next visit is finished
}

// Everything that is saved. Unity turns it into JSON, so it has public fields.
[Serializable]
public class HiddenState
{
    public const int Current = 1;
    public int Version = Current;
    public uint Random;
    public bool TutorialDone;
    public string LastScene = "";
    public List<SceneState> Scenes = [];
    public Visit Visit = new();
    public int KeptSniffs = -1; // of the saved visit, while a rush hour has the dog. -1 = none
    public float KeptWait; // seconds until its next one
    public int Day, VisitsToday; // Day = the latest one seen
    public bool RushPaid; // today
}
