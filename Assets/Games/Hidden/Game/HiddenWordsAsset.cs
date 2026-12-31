using System;
using Gamebox.Hidden.Rules;
using Gamebox.UI;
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

        [Header("Station")]
        public Message StartHere; // {0} = where the other visit waits
        public string ClosedPlace;
        public string Rank, NewRank; // {0} = the rank
        public string FirstDay, InTheEvening; // InTheEvening: {0} = the title of a kind
        public string Found; // {0} of {1}, also in a visit
        public string FirstNews, News, DoubleCoins, LastDouble; // DoubleCoins: {0} = visits left
        public string Start, GoOn;
        public string CoinsMissing; // {0} = how many
        public string RushClosed, RushFrom, RushPays, RushBest; // {0} = the rank, the rank, coins for a find, finds

        [Header("After a visit")]
        public string VisitDone;
        public string Points, RushDone, OneFound, ManyFound; // {0} = how many
        public string Next, Collect;

        public Passenger Of(string name) => Array.Find(Passengers, p => p.Name == name) ?? throw new InvalidOperationException($"{this.name} has no passenger '{name}'");
        public Kind Of(WishKind kind) => Array.Find(Kinds, k => k.Of == kind) ?? throw new InvalidOperationException($"{name} has no words for {kind}");
        public string Of(Lesson lesson) => Array.Find(Lessons, l => l.Of == lesson)?.Text;
        public static string AnyOf(string[] lines) => lines[UnityEngine.Random.Range(0, lines.Length)];
    }
}
