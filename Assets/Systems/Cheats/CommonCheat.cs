using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace Gamebox.Cheats
{
    // A cheat that several games have: one key, one icon and one place in the panel for all of them. A game only says what it does there.
    public class CommonCheat
    {
        public const string Seed = "Seed", Level = "Level", Runs = "What runs out", Board = "Board", State = "State", Log = "Log", App = "App";

        static readonly List<CommonCheat> _all = new();
        public static IReadOnlyList<CommonCheat> All => _all;

        // In the order of the panel.
        public static readonly CommonCheat
            NewSeed = new(Key.G, "generate", Seed, "New one from a new seed"),
            Restart = new(Key.R, "restart", Seed, "Again, with the seed in the field"),
            Win = new(Key.W, "win", Level, "Win or finish"),
            Lose = new(Key.E, "lose", Level, "Lose or break off"),
            Next = new(Key.N, "play", Level, "One step ahead"),
            Hint = new(Key.H, "hint", Level, "Show a move, never play it"),
            Autoplay = new(Key.A, "auto", Level, "Autoplay"),
            More = new(Key.Q, "more", Runs, "More of what runs out"),
            Endless = new(Key.T, "nolimit", Runs, "Nothing runs out"),
            NoWaiting = new(Key.Y, "clock", Runs, "Skip waiting"),
            Clear = new(Key.X, "destroy", Board, "Clear what is in the way"),
            Shuffle = new(Key.D, "reshuffle", Board, "Shuffle"),
            Bonus = new(Key.B, "star", Board, "Bonus"),
            Reveal = new(Key.O, "reveal", Board, "Show what is hidden"),
            Save = new(Key.S, "save", State, "Save the state"),
            Load = new(Key.L, "load", State, "Load the saved state"),
            Print = new(Key.P, "board", Log, "Print the board to the log"),
            ClearLog = new(Key.C, "clear", Log, "Clear the log"),
            Mute = new(Key.M, "mute", App, "Mute");

        // Keys of the panel itself; the speeds are on 1 to 8.
        public const Key Again = Key.Z, Stop = Key.Space, Step = Key.LeftArrow, Keys = Key.F2, Open = Key.F1;

        public readonly Key Key;
        public readonly string Icon, Group, Meaning;
        public readonly int Order;

        CommonCheat(Key key, string icon, string group, string meaning)
        {
            (Key, Icon, Group, Meaning, Order) = (key, icon, group, meaning, _all.Count);
            _all.Add(this);
        }

        // What the key means in every game, or null if a game may use it for a cheat that no other game has.
        public static string MeaningOf(Key key) => key switch
        {
            Again => "Repeat the last cheat",
            Stop => "Stop or go on",
            Step => "One frame",
            Keys => "Hotkeys",
            Open => "Show or hide the cheats",
            >= Key.Digit1 and <= Key.Digit8 => "Speed",
            _ => _all.FirstOrDefault(c => c.Key == key)?.Meaning,
        };
    }
}
