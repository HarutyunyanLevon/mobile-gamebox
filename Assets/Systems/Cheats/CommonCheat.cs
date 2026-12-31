using UnityEngine.InputSystem;

namespace Gamebox.Cheats
{
    // The ids of the common sheet: cheats that mean the same in every game, with one key and one icon. A game only says what they do there.
    public static class CommonCheat
    {
        public const string Sheet = "common";

        public const string NewSeed = "newseed", Restart = "restart", Win = "win", Lose = "lose", Next = "next", Hint = "hint", Autoplay = "autoplay",
            More = "more", Endless = "endless", NoWaiting = "nowaiting", Clear = "clear", Shuffle = "shuffle", Bonus = "bonus", Reveal = "reveal",
            Save = "save", Load = "load", Print = "print", ClearLog = "clearlog", SaveLog = "savelog", Mute = "mute", Level = "level", Window = "window";

        // Of the panel itself. The speeds are "speed1" and so on.
        public const string Again = "again", Stop = "stop", Step = "step", Keys = "keys", Open = "open", Speed = "speed", All = "all", None = "none", Search = "search", Close = "close", Log = "log", Filters = "filters", Other = "other", No = "no";

        public static string NameOf(Key key) => key == Key.LeftArrow ? "Left arrow" : key == Key.Escape ? "Esc" : key.ToString().Replace("Digit", "");
    }
}
