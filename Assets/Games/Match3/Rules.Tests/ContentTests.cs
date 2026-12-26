using Gamebox.Match3;
using UnityEditor;

namespace Gamebox.Match3.Rules.Tests;

// The assets in Content, as Unity loads them.
public class ContentTests
{
    const string Folder = "Assets/Games/Match3/Content/";
    static readonly GameConfig Config = AssetDatabase.LoadAssetAtPath<ConfigAsset>(Folder + "Config.asset").Config;
    static readonly Dictionary<string, PieceType> Types = PieceTypes.Table(AssetDatabase.LoadAssetAtPath<PiecesAsset>(Folder + "Pieces.asset").Types);

    static LevelData[] Levels() =>
        [.. AssetDatabase.FindAssets($"t:{nameof(LevelAsset)}", [Folder + "Levels"]).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).Select(p => AssetDatabase.LoadAssetAtPath<LevelAsset>(p).Level)];

    [Test]
    public void TheConfigIsValidAndHasItsDefaults()
    {
        Config.Validate();
        Assert.Equal(new GameConfig { Drops = Config.Drops }, Config);
        Assert.Equal(new GameConfig().Drops, Config.Drops);
    }

    [Test]
    public void ThePiecesAreTheOnesTheTestsUse() => Assert.Equal(TestBoards.Types, Types);

    [TestCaseSource(nameof(Levels))]
    public void ALevelLoadsAndBuilds(LevelData data)
    {
        var level = Level.Create(data, Config, Types);
        for (int seed = 0; seed < 200; seed++)
        {
            var b = new GameSession(Config, new Random(seed), Types, level).Sim.Board;
            Assert.All(b.Cells, c => Assert.NotNull(b[c]));
            Assert.Empty(Matcher.FindRuns(b));
            Assert.NotNull(Matcher.FindMove(b));
        }
    }

    [Test]
    public void TheFirstLevelIsTheClassicGame()
    {
        Assert.Equal(14, Levels().Length);
        var level = Level.Create(Levels()[0], Config, Types);
        Assert.Equal(("Classic", false), (level.Name, level.Squares));
        Assert.Equal([(Types["gem"], 1)], level.Spawn);
        Assert.Empty(level.Goals);
        Assert.Empty(level.Layout);
    }
}
