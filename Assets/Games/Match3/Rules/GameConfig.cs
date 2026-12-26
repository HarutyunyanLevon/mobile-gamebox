namespace Gamebox.Match3.Rules;

// Edited in the Inspector: Unity needs public fields.
[Serializable]
public record GameConfig
{
    public int BoardSize = 8;
    public int Colors = 5;
    public int MinMoves = 5; // possible moves a new board has at least, 1-8
    public int StepsPerSecond = 240;
    public float Duration = 60f; // seconds; Duration and Moves are the base limits, the menu changes them
    public int Moves = 30;
    public int PointsPerPiece = 10;
    public int MaxMultiplier = 10; // cascade multiplier cap: swapping during cascades would grow it without end
    public float SwapTime = 0.15f; // seconds
    public float DeathTime = 0.2f; // seconds
    public float FallAcceleration = 60f; // cells/s^2: 1-cell fall ~0.18 s
    public float FallMaxSpeed = 15f; // cells/s
    public float GrowTime = 0.2f; // seconds a new piece grows in a gap nothing can fall into
    public int LineRun = 4; // exactly this long -> Line
    public int BombRun = 5; // this long or more -> Bomb
    public float DestroyerSpeed = 20f; // cells/s
    public float BombDelay = 0.25f; // seconds
    public int BombRadius = 1; // cells from centre: 1 = 3x3
    public float FlySpeed = 9f; // cells/s of a butterfly
    public int PaintRadius = 1; // cells from centre: 1 = 3x3
    public float ColorTime = 0.4f; // seconds a colour ball needs for all its candies
    public string[] Drops = ["color_ball", "butterfly", "paint"]; // what DropChance and a long cascade leave, each as likely
    public int ChainBonus = 5; // a cascade this long turns a candy into a drop, 0 = never
    public float ReshuffleTextTime = 0.6f; // seconds the pieces stand still before they slide
    public float ReshuffleSlideTime = 0.9f; // seconds

    public int PointsOf(Killed k) => PointsPerPiece * k.Chain;

    public void Validate()
    {
        if (Colors != Missing.Values<PieceColor>().Length) throw Bad(nameof(Colors), "5", Colors);
        if (MinMoves is < 1 or > 8) throw Bad(nameof(MinMoves), "1 to 8", MinMoves);
        if (StepsPerSecond < 1) throw Bad(nameof(StepsPerSecond), "at least 1", StepsPerSecond);
        if (!(Duration > 0 && float.IsFinite(Duration))) throw Bad(nameof(Duration), "above 0", Duration);
        if (Moves < 1) throw Bad(nameof(Moves), "at least 1", Moves);
    }

    static InvalidDataException Bad(string name, string wanted, object value) => new($"{name} must be {wanted}, not {value}");
}
