using Its = NUnit.Framework.Assert;

namespace Gamebox.Match3.Rules.Tests;

// The tests came from xUnit: its asserts on top of NUnit's.
static class Assert
{
    public static void Equal<T>(T expected, T actual) => Its.That(actual, Is.EqualTo(expected));
    public static void Equal<T>(IEnumerable<T> expected, IEnumerable<T> actual) => Its.That(actual, Is.EqualTo(expected));
    public static void Equal<T>(HashSet<T> expected, HashSet<T> actual) => Its.That(actual, Is.EquivalentTo(expected));
    public static void Equal(float expected, float actual, float tolerance) => Its.That(actual, Is.EqualTo(expected).Within(tolerance));
    public static void NotEqual<T>(T expected, T actual) => Its.That(actual, Is.Not.EqualTo(expected));
    public static void NotEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual) => Its.That(actual, Is.Not.EqualTo(expected));
    public static void Same(object? expected, object? actual) => Its.That(actual, Is.SameAs(expected));
    public static void True(bool condition, string? message = null) => Its.That(condition, Is.True, message ?? "");
    public static void False(bool condition, string? message = null) => Its.That(condition, Is.False, message ?? "");
    public static void Null(object? value) => Its.That(value, Is.Null);
    public static void NotNull(object? value) => Its.That(value, Is.Not.Null);
    public static void Empty<T>(IEnumerable<T> items) => Its.That(items, Is.Empty);
    public static void NotEmpty<T>(IEnumerable<T> items) => Its.That(items, Is.Not.Empty);
    public static void InRange<T>(T value, T low, T high) where T : IComparable => Its.That(value, Is.InRange(low, high));
    public static void StartsWith(string start, string text) => Its.That(text, Does.StartWith(start));
    public static void EndsWith(string end, string text) => Its.That(text, Does.EndWith(end));
    public static void Fail(string message) => Its.Fail(message);

    public static void Contains(string part, string text) => Its.That(text, Does.Contain(part));
    public static void DoesNotContain(string part, string text) => Its.That(text, Does.Not.Contain(part));
    public static void Contains<T>(T item, IEnumerable<T> items) => Its.That(items, Has.Member(item));
    public static void DoesNotContain<T>(T item, IEnumerable<T> items) => Its.That(items, Has.No.Member(item));
    public static void Contains<T>(IEnumerable<T> items, Predicate<T> match) => Its.That(items.Any(i => match(i)), "no item matches");
    public static void DoesNotContain<T>(IEnumerable<T> items, Predicate<T> match) => Its.That(!items.Any(i => match(i)), "an item matches");

    public static T Single<T>(IEnumerable<T> items) => Single(items, _ => true);

    public static void Single<T>(IEnumerable<T> items, T expected) => Single(items, i => Equals(i, expected));

    public static T Single<T>(IEnumerable<T> items, Predicate<T> match)
    {
        var found = items.Where(i => match(i)).ToList();
        Its.That(found, Has.Count.EqualTo(1));
        return found[0];
    }

    public static void All<T>(IEnumerable<T> items, Action<T> check)
    {
        foreach (var item in items) check(item);
    }

    public static T Throws<T>(Action act) where T : Exception => Its.Throws<T>(() => act())!;
    public static T ThrowsAny<T>(Action act) where T : Exception => Its.Catch<T>(() => act())!;

    public static T IsType<T>(object? value)
    {
        Its.That(value, Is.TypeOf<T>());
        return (T)value!;
    }
}
