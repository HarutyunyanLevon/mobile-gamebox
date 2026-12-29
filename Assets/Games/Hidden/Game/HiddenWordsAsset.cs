using System;
using Gamebox.Hidden.Rules;
using UnityEngine;

namespace Gamebox.Hidden
{
    // What people say and how things are called.
    [CreateAssetMenu(menuName = "Gamebox/Hidden/Words")]
    public class HiddenWordsAsset : ScriptableObject
    {
        public const string Dog = "Biscuit"; // talks like a passenger

        [Serializable]
        public class Passenger
        {
            public string Name; // as in the config
            public Sprite Portrait;
            [TextArea] public string[] Thanks, Close, Easy; // Close: {0} = what the wanted one has
        }

        [Serializable]
        public class Kind
        {
            public WishKind Of;
            public string Title;
            [TextArea] public string FirstTime; // said when the first list of this kind begins
        }

        [Serializable]
        public class LessonText
        {
            public Lesson Of;
            [TextArea] public string Text;
        }

        public Passenger[] Passengers = Array.Empty<Passenger>();
        public Kind[] Kinds = Array.Empty<Kind>();
        public LessonText[] Lessons = Array.Empty<LessonText>();
        [TextArea] public string FirstEvening, NoSniffs, LookAlike, CatFound, OddityFound, RushStart, Mended; // OddityFound, Mended: {0} = its name
        public string Pause, PauseRush, ToStation; // what leaving a visit costs, and the button
        public string[] RankOpens = Array.Empty<string>(); // for rank 2, 3, ...

        public Passenger Of(string name) => Array.Find(Passengers, p => p.Name == name) ?? throw new InvalidOperationException($"{this.name} has no passenger '{name}'");
        public Kind Of(WishKind kind) => Array.Find(Kinds, k => k.Of == kind) ?? throw new InvalidOperationException($"{name} has no words for {kind}");
        public string Of(Lesson lesson) => Array.Find(Lessons, l => l.Of == lesson)?.Text;
        public static string AnyOf(string[] lines) => lines[UnityEngine.Random.Range(0, lines.Length)];
    }
}
