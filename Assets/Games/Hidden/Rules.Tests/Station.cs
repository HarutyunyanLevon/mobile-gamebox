using System.Runtime.Serialization.Json;

namespace Gamebox.Hidden.Rules.Tests;

// Two scenes with 36 things each on a grid, and a purse and a clock the test moves.
// Things 0..23 are 6 families of 4, the others single. By number they are easy, middle, hard, easy, ...
class Station : IPurse
{
    public const string Office = "office", Carriage = "carriage";
    public const float Wide = 4096 / 720f; // pixels for each dp at the widest zoom

    public HiddenConfig Cfg = new();
    public SceneData[] Scenes = [Scene(Office), Scene(Carriage)];
    public HiddenState State = new();
    public DateTime Time = new(2026, 1, 10, 12, 0, 0);
    public uint Seed = 7;
    public int Coins { get; set; } = 200;
    public int Changes;
    RefillData _sniffData = new();
    Refill? _sniffs;
    HiddenGame? _game;

    public Refill Sniffs => _sniffs ??= new(_sniffData, 2, TimeSpan.FromSeconds(45), utcNow: null, () => Changes++);
    public HiddenGame Game => _game ??= new HiddenGame(Cfg, Scenes, State, this, Sniffs, () => Time, Seed, () => Changes++);

    public void Add(int coins, string reason) => Coins += coins;

    public bool TryTakeBack(int coins, string reason) => TrySpend(coins, reason);
    public bool TrySpend(int coins, string reason)
    {
        if (Coins < coins) return false;
        Coins -= coins;
        return true;
    }

    static SceneData Scene(string name)
    {
        string[] arrangements = ["A", "B", "C"], patterns = ["white dots", "stripes", "a wooden handle", "a torn edge"], colours = ["red", "blue", "red", "green"];
        var things = Enumerable.Range(0, 36).Select(i => new ThingData
        {
            name = $"t{i}", title = i < 24 ? $"Family {i / 4}" : $"Single {i}", family = i < 24 ? $"f{i / 4}" : "", colour = colours[i % 4],
            traits = [patterns[i % 4], "a tag"], clue = $"{colours[i % 4]}, {patterns[i % 4]}",
        }).Append(new ThingData { name = "fish", title = "Fish", oddity = true }).ToArray();
        var layers = new List<LayerData> { new() { file = "back", w = 4096, h = 3072 } };
        for (int a = 0; a < 3; a++)
            for (int i = 0; i < 36; i++)
            {
                int at = (i + 5 * a) % 36;
                var layer = new LayerData
                {
                    file = $"{arrangements[a]}_t{i}", thing = $"t{i}", arrangement = arrangements[a], x = 100 + at % 12 * 330, y = 100 + at / 12 * 330, w = 100, h = 100,
                    visible = 0.8f, contrast = 0.3f, dp = (i % 3) switch { 0 => 60, 1 => 25, _ => 12.5f },
                };
                if (i is 32 or 33) (layer.inside, layer.x, layer.y) = ("drawer", 150 + 150 * (i - 32), 2050);
                if (i == 35) layer.needs = "wardrobe";
                layers.Add(layer);
            }
        layers.Add(new() { file = "fish", thing = "fish", arrangement = "A", x = 3000, y = 2500, w = 100, h = 100 });
        layers.Add(new() { file = "drawer_closed", part = "drawer", x = 100, y = 2000, w = 400, h = 200 });
        layers.Add(new() { file = "drawer_open", part = "drawer", open = true, x = 100, y = 2000, w = 400, h = 200 });
        layers.Add(new() { file = "wardrobe_done", repair = "wardrobe", done = true, x = 2000, y = 2000, w = 100, h = 100 });
        return new SceneData
        {
            name = name, size = [4096, 3072], dp = 720, arrangements = arrangements, things = things, layers = [.. layers], repairs = ["wardrobe", "lamps", "clock"],
            parts = [new() { name = "drawer", x = 100, y = 2000, w = 400, h = 200 }, new() { name = "trunk", x = 700, y = 2000, w = 300, h = 200 }, new() { name = "cat", x = 1500, y = 2500, w = 200, h = 150 }],
        };
    }

    public static readonly LessonWish[] Lessons =
    [
        new() { Thing = "t0", Lesson = Lesson.First }, new() { Thing = "t3", Lesson = Lesson.Look }, new() { Thing = "t6", Lesson = Lesson.Look }, new() { Thing = "t9", Lesson = Lesson.Drag },
        new() { Thing = "t12", Lesson = Lesson.Zoom }, new() { Thing = "t33", Lesson = Lesson.Part }, new() { Thing = "t15", Lesson = Lesson.Dog }, new() { Thing = "t18", Lesson = Lesson.Dog },
    ];

    // As after closing and opening the app: the game gets what a file would keep.
    public void Reopen()
    {
        State = FromJson<HiddenState>(ToJson(State));
        _sniffData = FromJson<RefillData>(ToJson(_sniffData));
        (_game, _sniffs) = (null, null);
    }

    public static string ToJson<T>(T data)
    {
        var file = new MemoryStream();
        new DataContractJsonSerializer(typeof(T)).WriteObject(file, data);
        return System.Text.Encoding.UTF8.GetString(file.ToArray());
    }

    public static T FromJson<T>(string text) => (T)new DataContractJsonSerializer(typeof(T)).ReadObject(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)))!;

    public void Wait(double seconds, float step = 0.05f)
    {
        for (int i = (int)Math.Round(seconds / step); i > 0; i--) Game.Tick(step);
    }

    public Visit Visit => Game.Visit!;
    public Wish[] Shown => [.. Enumerable.Range(0, Cfg.Slots).Select(Game.WishAt).OfType<Wish>()];
    public Wish[] Left => [.. Visit.Wishes.Where(w => !w.Found)];
    public LayerData LayerOf(string thing) => Game.SceneOf(Visit.Scene).layers.First(l => l.thing == thing && l.IsIn(Visit.Arrangement));
    public TapResult Tap(string thing) => TapAt(LayerOf(thing).Middle);
    public TapResult TapAt(Vector2 at, float pxPerDp = Wide) => Game.Tap(at, pxPerDp);
    public TapResult Miss() => TapAt(new(3900, 1500));

    // Finds the wish as a player does, with the drawer opened first.
    public void Find(Wish wish)
    {
        var layer = Game.TargetOf(wish)!;
        if (!Game.IsShown(layer)) Assert.That(TapAt(layer.Middle), Is.EqualTo(TapResult.Opened));
        Assert.That(TapAt(layer.Middle), Is.EqualTo(TapResult.Found));
    }

    public Visit PlayVisit(string scene = Office, double each = 1)
    {
        Assert.That(Game.Start(scene));
        var visit = Visit;
        while (Game.IsPlaying) { Wait(each); Find(Shown[0]); }
        return visit;
    }

    public Station WithRank(int rank, string scene = Office)
    {
        while (Game.RankOf(scene) < rank) Game.AddRank(scene);
        Game.Events.Clear();
        return this;
    }

    // A pictures visit by day in the first arrangement whose list is these things.
    public Station WithWishes(params string[] things)
    {
        Game.StartAs(Office, WishKind.Pictures, "A", evening: false);
        Assert.That(things.Length, Is.LessThanOrEqualTo(Visit.Wishes.Count));
        Visit.Wishes.RemoveRange(things.Length, Visit.Wishes.Count - things.Length);
        for (int i = 0; i < things.Length; i++) Visit.Wishes[i].Thing = things[i];
        Game.Events.Clear();
        return this;
    }

    public T[] Events<T>() => [.. Game.Events.OfType<T>()];
}
