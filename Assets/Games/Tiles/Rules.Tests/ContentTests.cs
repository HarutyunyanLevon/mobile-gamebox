using UnityEditor;

namespace Gamebox.Tiles.Rules.Tests;

// The shipped levels: they fit the pictures, and every seed can be won.
public class ContentTests
{
    [Test]
    public void EveryLevelCanBeWonAndHasItsPictures()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TilesAsset>("Assets/Games/Tiles/Content/Tiles.asset");
        asset.Config.Config.Validate();
        Assert.That(asset.Look.Faces, Has.All.Not.Null);
        Assert.That(asset.Look.Tray.Slots, Is.EqualTo(asset.Config.Config.Slots));
        foreach (var level in asset.Levels)
        {
            level.Level.Validate();
            Assert.That(level.Level.Kinds, Is.LessThanOrEqualTo(asset.Look.Faces.Length), level.name);
            foreach (uint seed in level.Level.Seeds)
            {
                var table = new Table(level.Level, seed) { Cfg = asset.Config.Config };
                table.Tap(table.Solution());
                Assert.That(table.Game.Result, Is.EqualTo(Result.Won), $"{level.name}, seed {seed}");
            }
        }
    }
}
