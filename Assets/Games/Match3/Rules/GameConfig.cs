namespace Gamebox.Match3.Rules;

// Everything the rules are set up with, a record for each asset in Content/Config. Edited in the Inspector: Unity needs public fields.
[Serializable]
public record GameConfig
{
    public GameRules Game = new();
    public ScoreRules Score = new();
    public BonusRules Bonuses = new();
    public ComboRules Combos = new();
    public MovementRules Movement = new();
    public BlockerRules Blockers = new();
    public FinaleRules Finale = new();

    public void Validate()
    {
        if (Game.Colors != Missing.Values<PieceColor>().Length) throw Bad(nameof(Game.Colors), "5", Game.Colors);
        if (Game.MinMoves is < 1 or > 8) throw Bad(nameof(Game.MinMoves), "1 to 8", Game.MinMoves);
        if (Game.StepsPerSecond < 1) throw Bad(nameof(Game.StepsPerSecond), "at least 1", Game.StepsPerSecond);
        if (!(Game.Duration > 0 && float.IsFinite(Game.Duration))) throw Bad(nameof(Game.Duration), "above 0", Game.Duration);
        if (Game.Moves < 1) throw Bad(nameof(Game.Moves), "at least 1", Game.Moves);
        Above0(nameof(Finale.SecondsPerBonus), Finale.SecondsPerBonus);
        // Without speed nothing arrives, and the board never comes to rest. The times are divided by.
        Above0(nameof(Bonuses.RocketSpeed), Bonuses.RocketSpeed);
        Above0(nameof(Bonuses.FlySpeed), Bonuses.FlySpeed);
        Above0(nameof(Movement.FallAcceleration), Movement.FallAcceleration);
        Above0(nameof(Movement.FallMaxSpeed), Movement.FallMaxSpeed);
        Above0(nameof(Movement.SwapTime), Movement.SwapTime);
        Above0(nameof(Movement.DeathTime), Movement.DeathTime);
        Above0(nameof(Movement.GrowTime), Movement.GrowTime);
        Above0(nameof(Movement.ReshuffleSlideTime), Movement.ReshuffleSlideTime);
        Above0(nameof(Blockers.CrackTime), Blockers.CrackTime);
    }

    static void Above0(string name, float value)
    {
        if (!(value > 0 && float.IsFinite(value))) throw Bad(name, "above 0", value);
    }

    static InvalidDataException Bad(string name, string wanted, object value) => new($"{name} must be {wanted}, not {value}");
}

[Serializable]
public record GameRules
{
    public int BoardSize = 8;
    public int Colors = 5;
    public int MinMoves = 5; // possible moves a new board has at least, 1-8
    public int StepsPerSecond = 240;
    public float Duration = 60f; // seconds; Duration and Moves are the base limits, the menu changes them
    public int Moves = 30;
}

[Serializable]
public record ScoreRules
{
    public int PointsPerPiece = 10;
    public int MaxMultiplier = 10; // cascade multiplier cap: swapping during cascades would grow it without end

    public int PointsOf(Killed k) => PointsPerPiece * k.Chain;
}

[Serializable]
public record BonusRules
{
    public int RocketRun = 4; // exactly this long -> rocket
    public int BallRun = 5; // this long or more -> colour ball
    public float RocketDelay = 0.08f; // seconds its halves pull back before they fly
    public float RocketSpeed = 20f; // cells/s
    public float BombDelay = 0.3f; // seconds of its fuse
    public int BombRadius = 2; // cells from centre: 2 = 5x5
    public int BombStrength = 4; // how hard its blast feels, for the view
    public float FlySpeed = 9f; // cells/s of a butterfly
    public int PaintRadius = 1; // cells from centre: 1 = 3x3
    // Colour ball, in seconds: it spins up, reaches its candies one after another, holds them, and then all go at once.
    public float ColorCharge = 0.4f, ColorTime = 0.4f, ColorHold = 0.12f;
    // What DropChance and a long cascade leave, by weight.
    public Amount[] Drops =
    [
        new() { Piece = "line_h", Count = 3 }, new() { Piece = "line_v", Count = 3 }, new() { Piece = "bomb", Count = 5 },
        new() { Piece = "butterfly", Count = 5 }, new() { Piece = "color_ball", Count = 1 },
    ];
    public int ChainBonus = 5; // a cascade this long turns a candy into a drop, 0 = never
}

// Two bonuses swapped with each other.
[Serializable]
public record ComboRules
{
    public float MergeTime = 0.28f; // seconds from ComboStarted to the effect: the two pieces melt together
    public int Strength = 5; // how hard a combo's blast feels, for the view
    public int RocketBombReach = 1; // rows and columns on each side: 1 = three of each
    public int BigBombRadius = 4; // cells from centre: 4 = 9x9
    public int Butterflies = 3; // of two
    // Colour ball with another bonus, in seconds: all candies turn, a rest, all go off.
    public float TurnTime = 0.6f, TurnPause = 0.2f, FireTime = 0.8f;
    public int BoardStrength = 6; // of two colour balls
}

[Serializable]
public record MovementRules
{
    public float SwapTime = 0.15f; // seconds
    public float DeathTime = 0.2f; // seconds a destroyed piece keeps its cell
    public float BlastDeathTime = 0.1f; // the same in a blast: less, or the board stands empty after a large one
    public float FallAcceleration = 60f; // cells/s^2: 1-cell fall ~0.18 s
    public float FallMaxSpeed = 15f; // cells/s
    public float GrowTime = 0.2f; // seconds a new piece grows in a gap nothing can fall into
    public float ReshuffleTextTime = 0.6f; // seconds the pieces stand still before they slide
    public float ReshuffleSlideTime = 0.9f; // seconds
}

[Serializable]
public record BlockerRules
{
    public float CrackTime = 0.2f; // seconds until the next match can hit a piece that survived one
}

// What is left when the goals are reached turns into bonuses.
[Serializable]
public record FinaleRules
{
    public float SecondsPerBonus = 5f; // with time as the limit; else each move is one
    public int MaxBonuses = 7;
    public float TurnGap = 0.1f, Pause = 0.3f, FireGap = 0.15f; // seconds between two candies that turn, before the first goes off, between two that go off
    public Amount[] Gives = [new() { Piece = "line_h" }, new() { Piece = "line_v" }, new() { Piece = "bomb" }]; // by weight
}
