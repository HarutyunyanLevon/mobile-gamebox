using System.Runtime.Serialization.Json;
using System.Xml.Linq;

namespace Gamebox.Hidden.Rules.Tests;

public class SceneTests
{
    readonly HiddenConfig _cfg = new();

    // The example of docs/gamedev/games/hidden-object.md, as it is.
    const string Example = """
        { "name": "office", "size": [4096, 3072], "dp": 720,
          "arrangements": ["A", "B", "C"],
          "parts":   [ { "name": "drawer", "x": 0, "y": 0, "w": 0, "h": 0 } ],
          "repairs": ["wardrobe", "lamps", "clock"],
          "lights":  [ { "name": "lamp1", "x": 0, "y": 0, "r": 0, "repair": "lamps" } ],
          "things":  [ { "name": "umbrella_red", "title": "Umbrella", "family": "umbrella", "colour": "red",
                         "traits": ["white dots", "wooden handle"], "clue": "Red, white dots, wooden handle", "oddity": false } ],
          "layers":  [ { "file": "back", "x": 0, "y": 0, "w": 4096, "h": 3072 },
                       { "file": "A_umbrella_red", "thing": "umbrella_red", "arrangement": "A", "inside": "drawer",
                         "x": 0, "y": 0, "w": 0, "h": 0, "visible": 0.8, "contrast": 0.3, "dp": 30, "alike": 2 },
                       { "file": "drawer_open", "part": "drawer", "open": true, "x": 0, "y": 0, "w": 0, "h": 0 },
                       { "file": "wardrobe_done", "repair": "wardrobe", "done": true, "x": 0, "y": 0, "w": 0, "h": 0 } ] }
        """;

    public static SceneData Parse(string json, bool strict = true) => (SceneData)Read(typeof(SceneData), XElement.Load(JsonReaderWriterFactory.CreateJsonReader(System.Text.Encoding.UTF8.GetBytes(json), new())), strict);

    // Like Unity's JSON: what the file leaves out keeps its default. But if strict, a name that the class lacks is an error.
    static object Read(Type type, XElement json, bool strict)
    {
        if (!type.IsArray && (type.IsPrimitive || type == typeof(string))) return Convert.ChangeType(json.Value, type, System.Globalization.CultureInfo.InvariantCulture);
        var parts = json.Elements().ToArray();
        if (type.IsArray)
        {
            var array = Array.CreateInstance(type.GetElementType()!, parts.Length);
            for (int i = 0; i < parts.Length; i++) array.SetValue(Read(type.GetElementType()!, parts[i], strict), i);
            return array;
        }
        object made = Activator.CreateInstance(type)!;
        foreach (var part in parts)
        {
            var field = type.GetField(part.Name.LocalName);
            Assert.That(field != null || !strict, $"{type.Name} has no {part.Name}");
            field?.SetValue(made, Read(field.FieldType, part, strict));
        }
        return made;
    }

    [Test]
    public void TheFileOfTheDesignCanBeRead()
    {
        var scene = Parse(Example);
        Assert.That((scene.PxPerDp, scene.lights[0].repair, scene.things[0].traits[1], scene.layers[1].alike), Is.EqualTo((4096 / 720f, "lamps", "wooden handle", 2f)));
        Assert.That((scene.layers[2].open, scene.layers[3].done, scene.layers[0].HasThing, scene.layers[0].IsIn("B")), Is.EqualTo((true, true, false, true)));
        Assert.That(SceneCheck.Problems(scene, _cfg), Is.Empty);
        var s = new Station { Scenes = [scene] };
        Assert.That(s.Game.Plan("office").Kind, Is.EqualTo(WishKind.Pictures));
        s.WithRank(2);
        s.Game.Start("office");
        Assert.That(s.Shown.Single().Thing, Is.EqualTo("umbrella_red"));
        Assert.That(scene.layers.Select(s.Game.IsShown), Is.EqualTo(new[] { true, false, false, false }));
    }

    [Test]
    public void DescriptionsFitOneThingEvenWithoutColour()
    {
        var scene = new Station().Scenes[0];
        Assert.That(SceneCheck.Problems(scene, _cfg), Is.Empty);
        scene.things[1].traits = ["a tag"]; // the others have that too, only the colour differs
        var problems = SceneCheck.Problems(scene, _cfg);
        Assert.That(problems, Has.Count.EqualTo(9).And.All.Contains("description of t1 also fits"));
    }

    [Test]
    public void ProblemsOfAFileAreFound()
    {
        List<string> After(Action<SceneData> change)
        {
            var scene = new Station().Scenes[0];
            change(scene);
            return SceneCheck.Problems(scene, _cfg);
        }
        LayerData Layer(SceneData s, string file) => s.layers.First(l => l.file == file);
        Assert.That(After(s => Layer(s, "A_t5").thing = "t99"), Has.Some.Contains("no known thing"));
        Assert.That(After(s => Layer(s, "A_t5").inside = "box"), Has.Some.Contains("no known part"));
        Assert.That(After(s => Layer(s, "A_t5").needs = "roof"), Has.Some.Contains("no known repair"));
        Assert.That(After(s => Layer(s, "A_t5").arrangement = "D"), Has.Some.Contains("no known arrangement"));
        Assert.That(After(s => Layer(s, "A_t5").arrangement = "B"), Has.Some.Contains("t5 lies twice in B"));
        Assert.That(After(s => Layer(s, "A_t5").dp = 3), Has.Some.Contains("too hard"));
        Assert.That(After(s => Layer(s, "fish").arrangement = ""), Has.Some.Contains("one arrangement"));
        Assert.That(After(s => s.things[5].name = "t4"), Has.Some.Contains("two things are called t4"));
    }

    [Test]
    public void AWrongConfigIsRefused()
    {
        void Refuses(Action<HiddenConfig> change)
        {
            var cfg = new HiddenConfig();
            change(cfg);
            Assert.Throws<InvalidDataException>(cfg.Validate);
        }
        Refuses(c => c.Slots = 0);
        Refuses(c => c.Passengers = ["Rosa"]);
        Refuses(c => c.RankStars = [0, 7, 3]);
        Refuses(c => c.Kinds = []);
        Refuses(c => c.ComboSeconds = 0);
    }
}
