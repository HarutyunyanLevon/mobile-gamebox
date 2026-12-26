[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Gamebox.Match3.Rules.Tests")]

namespace Gamebox.Match3.Rules;

// What newer .NET has and Unity's profile lacks.
static class Missing
{
    public static T[] Values<T>() where T : Enum => (T[])Enum.GetValues(typeof(T));

    public static void Shuffle<T>(this Random rng, T[] items)
    {
        for (int i = 0; i < items.Length - 1; i++)
        {
            int j = rng.Next(i, items.Length);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    public static float NextSingle(this Random rng) => (float)rng.Next(1 << 24) / (1 << 24); // a double rounded to float could be 1

    public static long NextLong(this Random rng, long max) => (long)(rng.NextDouble() * max);

    public static IEnumerable<(TA First, TB Second)> Zip<TA, TB>(this IEnumerable<TA> a, IEnumerable<TB> b) => a.Zip(b, (x, y) => (x, y));
}
