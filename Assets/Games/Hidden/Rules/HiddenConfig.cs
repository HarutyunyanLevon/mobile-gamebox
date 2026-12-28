namespace Gamebox.Hidden.Rules;

public enum WishKind { Pictures, Words, Descriptions, Outlines } // saved as numbers: add at the end
public enum Difficulty { Easy, Middle, Hard, TooHard }
public enum Lesson { First, Look, Drag, Zoom, Part, Dog }

[Serializable]
public class KindRule
{
    public WishKind Kind;
    public int FromRank = 1;
    public float Slower = 1; // in the model of the time to find
}

// How many wishes of each difficulty a visit has.
[Serializable]
public class Mix
{
    public int FromRank = 1, Easy = 5, Middle = 5, Hard = 2;
    public int Count => Easy + Middle + Hard;
}

[Serializable]
public class ScenePrices
{
    public int[] Repairs = [];
}

[Serializable]
public class LessonWish
{
    public string Thing = "";
    public Lesson Lesson;
}

// Edited in the Inspector: Unity needs public fields. Seconds are play time, dp are on the screen.
[Serializable]
public class HiddenConfig
{
    // Fingers and view
    public float TapDp = 10, TapSeconds = 0.4f; // more than that is no tap
    public float ReachDp = 12; // beside a wanted thing still finds it
    public float MaxZoom = 2.5f, ButtonZoom = 2, ZoomSeconds = 0.3f; // 1 = the widest
    public float GlideBrake = 6, GlideStopDp = 8; // how fast a glide loses its speed, and the speed at which it ends
    public float GlideEdge = 14; // the speed left near an edge, for each dp to it
    public float GlideSmooth = 0.03f; // seconds of the drag that its speed is taken from

    // Wrong taps
    public int SpamMisses = 4;
    public float SpamSeconds = 6, SpamPause = 2, SpamPauseMore = 1, SpamPauseMost = 4;

    // The list
    public string[] Passengers = ["Rosa", "Theo", "Mina", "Mr. Finch"];
    public int PassengersPerVisit = 3, Slots = 4;
    public float SlotPause = 0.6f;
    public Mix[] Mixes = [new(), new() { FromRank = 3, Easy = 4, Middle = 5, Hard = 3 }];
    public int EasyEnds = 2; // so many wishes at the start and at the end are easy
    public KindRule[] Kinds =
    [
        new() { Kind = WishKind.Pictures },
        new() { Kind = WishKind.Words, FromRank = 2, Slower = 1.3f },
        new() { Kind = WishKind.Descriptions, FromRank = 3, Slower = 1.5f },
        new() { Kind = WishKind.Outlines, FromRank = 4, Slower = 1.4f },
    ];
    public int[] ArrangementRanks = [1, 2, 4];
    public int InsideFromRank = 2; // things lie in parts that open

    // Evening
    public string EveningRepair = "lamps";
    public int EveningEvery = 3; // visits
    public float LightDp = 130;

    // Hints
    public int Sniffs = 2;
    public float SniffSeconds = 45;
    public float CircleDp = 90, CircleOff = 0.5f; // its radius at the widest zoom, and how far off the thing it may be, in radii
    public float WagSeconds = 25, HelpSeconds = 40, HopSeconds = 60; // without a find

    // Points
    public int MaxCombo = 5, PointsPerCombo = 100, HelpedPoints = 100;
    public float ComboSeconds = 10;
    public int[] StarPoints = [0, 3000, 4500];

    // Progress and coins
    public int[] RankStars = [0, 3, 9, 18, 30]; // of a scene, for rank 1, 2, ...
    public int NextSceneRank = 3, RankCoins = 50;
    public int VisitCoins = 15, StarCoins = 5, DoubleVisits = 3; // a day
    public string CatPart = "cat";
    public int CatCoins = 5, OddityCoins = 25;
    public ScenePrices[] Prices = [new() { Repairs = [120, 300, 400] }, new() { Repairs = [150, 220, 300] }, new() { Repairs = [220, 300, 380] }]; // by scene

    // Rush hour
    public int RushFromRank = 4, RushCoins = 2;
    public float RushSeconds = 90;

    // The first visit, in the first arrangement of the first scene. Empty = there is none.
    public LessonWish[] Tutorial = [];
    public int TutorialStars = 3, TutorialCoins = 50;

    // The model of the time to find a thing
    public float EasySeconds = 8, MiddleSeconds = 18, HardSeconds = 35;
    public float ModelSeconds = 10, ModelDp = 30, ModelVisible = 0.8f, ModelContrast = 0.3f, ModelAlike = 0.2f;
    public float ModelEvening = 1.3f, ModelKnown = 0.9f, ModelKnownLeast = 0.6f; // Known = for each earlier visit to the arrangement

    // Looking for this thing alone, by picture, in daylight, for the first time.
    public float SecondsFor(LayerData l) => l.dp <= 0 || l.visible <= 0 || l.contrast <= 0 ? float.PositiveInfinity
        : ModelSeconds * (ModelDp / l.dp) * (ModelVisible / l.visible) * MathF.Sqrt(ModelContrast / l.contrast) * (1 + ModelAlike * l.alike);

    public Difficulty DifficultyOf(LayerData layer)
    {
        float seconds = SecondsFor(layer);
        return seconds < EasySeconds ? Difficulty.Easy : seconds <= MiddleSeconds ? Difficulty.Middle : seconds <= HardSeconds ? Difficulty.Hard : Difficulty.TooHard;
    }

    public KindRule? RuleOf(WishKind kind) => Array.Find(Kinds, k => k.Kind == kind);
    public Mix MixFor(int rank) => Array.FindLast(Mixes, m => m.FromRank <= rank) ?? Mixes[0];
    public int RankFor(int stars) => RankStars.Count(s => s <= stars);
    public int StarsFor(int points) => StarPoints.Count(p => p <= points);

    public void Validate()
    {
        static void Check(bool ok, string problem) { if (!ok) throw new InvalidDataException(problem); }
        Check(Slots > 0 && Mixes.Length > 0 && Mixes.All(m => m.Count > 0), "A visit needs wishes and places for them");
        Check(PassengersPerVisit > 0 && Passengers.Length >= PassengersPerVisit, "There are too few passengers");
        Check(Kinds.Any(k => k is { Kind: WishKind.Pictures, FromRank: <= 1 }), "Pictures must be there from the first rank");
        Check(ArrangementRanks.Length > 0 && ArrangementRanks[0] <= 1, "An arrangement must be open from the first rank");
        Check(RankStars.Length > 0 && RankStars[0] == 0 && RankStars.SequenceEqual(RankStars.OrderBy(s => s)), "Ranks start at 0 stars and go up");
        Check(StarPoints.Length > 0 && StarPoints[0] == 0 && StarPoints.SequenceEqual(StarPoints.OrderBy(p => p)), "The first star is for finishing, the others need more and more points");
        Check(ComboSeconds > 0 && SniffSeconds > 0 && EveningEvery > 0 && SpamMisses > 0, "Combo, sniffs, evenings and wrong taps need more than 0");
        Check(MaxZoom >= ButtonZoom && ButtonZoom > 1, "The zoom button must come closer, but not too close");
    }
}
