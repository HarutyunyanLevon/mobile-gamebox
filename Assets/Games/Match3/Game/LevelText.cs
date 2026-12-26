using System.Linq;
using Gamebox.Match3.Rules;

namespace Gamebox.Match3
{
    public static class LevelText
    {
        // "Break 12 ice, clear 8 jellies"
        public static string Goals(Level level)
        {
            string goals = string.Join(", ", level.Goals.Select(g => g.Wanted == Level.All ? $"clear all {Name(g.Type, 0)}" : $"{Verb(g.Type)} {g.Wanted} {Name(g.Type, g.Wanted)}"));
            return goals == "" ? "Best score" : char.ToUpperInvariant(goals[0]) + goals.Substring(1);
        }

        static string Verb(PieceType type) => type.Collect ? "collect" : type.FiresOnSwap ? "use" : type.Layer == Layer.Bottom ? "clear" : type.CanMatch ? "pop" : "break";

        static string Name(PieceType type, int count)
        {
            string name = type.Id.Replace('_', ' ').Replace("color", "colour");
            return count == 1 || name is "ice" or "slime" ? name : name[^1] == 'y' ? $"{name[..^1]}ies" : name[^1] == 'x' ? $"{name}es" : $"{name}s";
        }
    }
}
