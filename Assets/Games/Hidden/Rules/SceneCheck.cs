namespace Gamebox.Hidden.Rules;

// What is wrong with a scene's file, one line for each problem. For the importer and the test of the content.
public static class SceneCheck
{
    public static List<string> Problems(SceneData scene, HiddenConfig cfg)
    {
        var problems = new List<string>();
        void Check(bool ok, string problem) { if (!ok) problems.Add($"{scene.name}: {problem}"); }
        bool Known(string? name, IEnumerable<string> names) => string.IsNullOrEmpty(name) || names.Contains(name);

        Check(scene.size.Length == 2 && scene.dp > 0, "it has no size");
        Check(scene.arrangements.Length > 0, "it has no arrangement");
        foreach (var twice in scene.things.GroupBy(t => t.name).Where(g => g.Count() > 1)) Check(false, $"two things are called {twice.Key}");
        foreach (var l in scene.layers)
        {
            Check(!l.HasThing || scene.ThingOf(l.thing) != null, $"{l.file} is no known thing");
            Check(Known(l.arrangement, scene.arrangements), $"{l.file} is in no known arrangement");
            Check(Known(l.inside, scene.parts.Select(p => p.name)) && Known(l.part, scene.parts.Select(p => p.name)), $"{l.file} belongs to no known part");
            Check(Known(l.repair, scene.repairs) && Known(l.needs, scene.repairs), $"{l.file} belongs to no known repair");
            if (l.HasThing && scene.ThingOf(l.thing) is { oddity: false }) Check(cfg.DifficultyOf(l) != Difficulty.TooHard, $"{l.file} is too hard to find");
        }
        foreach (var p in scene.parts)
            Check((p.at ?? []).All(a => scene.arrangements.Contains(a.arrangement)), $"{p.name} is in no known arrangement");
        foreach (var odd in scene.things.Where(t => t.oddity))
            Check(scene.arrangements.Count(a => scene.layers.Any(l => l.thing == odd.name && l.IsIn(a))) == 1, $"{odd.name} must lie in one arrangement");

        foreach (string a in scene.arrangements)
        {
            var here = scene.layers.Where(l => l.HasThing && l.IsIn(a)).Select(l => scene.ThingOf(l.thing)).OfType<ThingData>().ToList();
            foreach (var twice in here.GroupBy(t => t.name).Where(g => g.Count() > 1)) Check(false, $"{twice.Key} lies twice in {a}");
            foreach (var thing in here.Where(t => !string.IsNullOrEmpty(t.clue)))
            {
                var traits = thing.traits ?? [];
                foreach (var other in here.Where(o => o.name != thing.name && o.IsAlike(thing)))
                    Check(traits.Any(t => !(other.traits ?? []).Contains(t)), $"without its colour, the description of {thing.name} also fits {other.name} in {a}");
            }
        }
        return problems;
    }
}
