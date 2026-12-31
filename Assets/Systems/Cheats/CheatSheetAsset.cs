using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gamebox.Cheats
{
    // One tab of the cheats: of a shared system or of a game. The code only says what an id does.
    [CreateAssetMenu(menuName = "Gamebox/Cheat sheet")]
    public class CheatSheetAsset : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string Id;
            [Tooltip("What it does")] public string Name;
            [Tooltip("The title above it. Empty = that of the common sheet, or none")] public string Group;
            [Tooltip("A picture in Systems/Cheats/Icons. Empty = that of the common sheet, or the name on the button")] public string Icon;
            [Tooltip("Only for what no other sheet has. One that is in the common sheet has its key there")] public Key Key;
            [Tooltip("One button for each. Any other number goes into the field")] public int[] Amounts = Array.Empty<int>();
            [Tooltip("The amount is what it becomes, not what it gets: no plus before it")] public bool Sets;
            [Tooltip("Closes the phone's list, because what it does is behind it. Ticked in the common sheet = in every game")] public bool Closes;
            [Tooltip("Beside a wide window the game draws something better")] public bool OnlyPhone;
            [TextArea, Tooltip("What it destroys: it asks first. Empty = it does not ask")] public string Ask;
        }

        [Serializable]
        public class Filter
        {
            public string Id;
            public string Title;
            [Tooltip("At first")] public bool Shown = true;
        }

        [Serializable]
        public class Hand
        {
            public string Keys;
            public string Does;
        }

        public string Id; // of a game: its module's id
        public string Title;
        public string Icon;
        [Tooltip("0 = a game, its tab comes first")] public int Order;
        public Entry[] Cheats = Array.Empty<Entry>();
        public Filter[] Filters = Array.Empty<Filter>(); // of the log
        [Tooltip("Only for the list of hotkeys: what the mouse and Escape do")] public Hand[] Hands = Array.Empty<Hand>();

        public Entry Find(string id) => Array.Find(Cheats, c => c.Id == id);
    }
}
