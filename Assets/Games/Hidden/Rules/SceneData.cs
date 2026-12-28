namespace Gamebox.Hidden.Rules;

// scene.json as it is, so its fields keep their small names. Pixels of the scene from its top left, y down.
[Serializable]
public class SceneData
{
    public string name = ""; // in saves: never change it
    public int[] size = [];
    public float dp = 720; // how wide it is at the widest zoom
    public string[] arrangements = [];
    public PartData[] parts = [];
    public string[] repairs = []; // in the order they are bought
    public LightData[] lights = [];
    public ThingData[] things = [];
    public LayerData[] layers = []; // back to front

    public Vector2 Size => new(size[0], size[1]);
    public float PxPerDp => size[0] / dp; // at the widest zoom

    // Loops, because a lesson asks each frame and a lambda would make garbage.
    public ThingData? ThingOf(string? thing)
    {
        foreach (var t in things)
            if (t.name == thing) return t;
        return null;
    }

    public PartData? PartOf(string? part)
    {
        foreach (var p in parts)
            if (p.name == part) return p;
        return null;
    }

    // Another number as soon as anything that can be found lies elsewhere.
    public int VersionOf(string arrangement)
    {
        uint hash = 2166136261;
        void Mix(string text) { foreach (char c in text) hash = (hash ^ c) * 16777619; }
        foreach (var l in layers)
            if (l.HasThing && l.IsIn(arrangement)) Mix(FormattableString.Invariant($"{l.thing}|{l.inside}|{l.needs}|{l.x}|{l.y}|{l.w}|{l.h};"));
        return (int)hash;
    }
}

[Serializable]
public class PartData
{
    public string name = "";
    public float x, y, w, h;
    public PartPlace[] at = []; // where it is in an arrangement, for a part that is not always in the same place

    public bool Contains(Vector2 px, string arrangement) => Array.Find(at ?? [], p => p.arrangement == arrangement) is { } place
        ? Contains(px, place.x, place.y, place.w, place.h) : Contains(px, x, y, w, h);
    static bool Contains(Vector2 px, float x, float y, float w, float h) => px.X >= x && px.Y >= y && px.X <= x + w && px.Y <= y + h;
    public Vector2 Middle => new(x + w / 2, y + h / 2);
}

[Serializable]
public class PartPlace
{
    public string arrangement = "";
    public float x, y, w, h;
}

[Serializable]
public class LightData
{
    public string name = "", repair = "";
    public float x, y, r;
}

[Serializable]
public class ThingData
{
    public string name = "", title = "", family = "", colour = "", clue = "";
    public string[] traits = []; // without the colour
    public bool oddity;

    public bool IsAlike(ThingData other) => !string.IsNullOrEmpty(family) && family == other.family;
    public bool SameWord(ThingData other) => title == other.title && (family ?? "") == (other.family ?? "");
}

// x y x y ..., because Unity saves neither lists of lists nor System.Numerics.
[Serializable]
public class Polygon
{
    public float[] points = [];
}

// Fields that the file leaves out may be null, which means the same as empty.
[Serializable]
public class LayerData
{
    public string file = "", thing = "", arrangement = "", inside = "", part = "", repair = "", needs = "";
    public bool open, done; // the state of part and of repair in which it shows
    public float x, y, w, h, px, py; // px py = the turning point of an anim_ layer
    public float visible, contrast, dp, alike; // how well the thing can be found
    public Polygon[] outlines = []; // of the picture, in pixels of the scene, holes too; the importer adds them. None = the whole rectangle

    public bool HasThing => !string.IsNullOrEmpty(thing);
    public bool IsIn(string inArrangement) => string.IsNullOrEmpty(arrangement) || arrangement == inArrangement;
    public Vector2 Middle => new(x + w / 2, y + h / 2);

    public bool Contains(Vector2 at)
    {
        if (at.X < x || at.Y < y || at.X > x + w || at.Y > y + h) return false;
        if (outlines is not { Length: > 0 }) return true;
        bool inside = false;
        foreach (var polygon in outlines)
            for (int i = 0, n = polygon.points.Length / 2; i < n; i++)
            {
                var (a, b) = Edge(polygon, i);
                if (a.Y > at.Y != b.Y > at.Y && at.X < a.X + (b.X - a.X) * (at.Y - a.Y) / (b.Y - a.Y)) inside = !inside;
            }
        return inside;
    }

    public float DistanceTo(Vector2 at)
    {
        if (Contains(at)) return 0;
        if (outlines is not { Length: > 0 }) return Vector2.Distance(at, Vector2.Clamp(at, new(x, y), new(x + w, y + h)));
        float best = float.MaxValue;
        foreach (var polygon in outlines)
            for (int i = 0, n = polygon.points.Length / 2; i < n; i++)
            {
                var (a, b) = Edge(polygon, i);
                float length = Vector2.DistanceSquared(a, b);
                float along = length == 0 ? 0 : Math.Clamp(Vector2.Dot(at - a, b - a) / length, 0, 1);
                best = Math.Min(best, Vector2.Distance(at, a + (b - a) * along));
            }
        return best;
    }

    static (Vector2 A, Vector2 B) Edge(Polygon polygon, int i)
    {
        var p = polygon.points;
        int next = (i + 1) % (p.Length / 2);
        return (new(p[2 * i], p[2 * i + 1]), new(p[2 * next], p[2 * next + 1]));
    }
}
