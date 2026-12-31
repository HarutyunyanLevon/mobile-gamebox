using System;
using System.Linq;
using Gamebox.Match3.Rules;

namespace Gamebox.Match3
{
    public static class LevelText
    {
        // "Break 12 ice, clear 8 jellies"
        public static string Goals(Level level, Match3WordsAsset words)
        {
            string goals = string.Join(", ", level.Goals.Select(g => g.Wanted == Level.All
                ? string.Format(words.All, "", Name(g.Type, 0, words))
                : string.Format(Verb(g.Type, words), g.Wanted, Name(g.Type, g.Wanted, words))));
            return goals == "" ? words.NoGoals : char.ToUpperInvariant(goals[0]) + goals.Substring(1);
        }

        static string Verb(PieceType type, Match3WordsAsset words) =>
            type.Collect ? words.Collect : type.FiresOnSwap ? words.Use : type.Layer == Layer.Bottom ? words.Clear : type.CanMatch ? words.Pop : words.Break;

        static string Name(PieceType type, int count, Match3WordsAsset words)
        {
            var name = Array.Find(words.Names, n => n.Id == type.Id);
            return count == 1 ? name.One : name.Many;
        }
    }
}
