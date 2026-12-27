using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine.InputSystem;

namespace Gamebox.Cheats
{
    // Every module adds its cheats here. In a release build the calls to Add are left out, with what they carry.
    public class CheatList
    {
        public readonly struct Cheat
        {
            public readonly string Group, Name, Icon; // no icon = only in the phone's list
            public readonly Action Run;
            public readonly Key Key;
            public readonly Func<bool> IsOn; // for a switch
            public Cheat(string group, string name, Action run, string icon, Key key, Func<bool> isOn) => (Group, Name, Run, Icon, Key, IsOn) = (group, name, run, icon, key, isOn);
        }

        readonly List<Cheat> _all = new();

        // What was added last comes first: the open game, then the shared systems.
        public IEnumerable<IGrouping<string, Cheat>> Groups => _all.GroupBy(c => c.Group).Reverse();
        public int Version { get; private set; }
        public CheatSides Sides { get; set; } // null in a release build

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Add(string group, string name, Action run, string icon = null, Key key = Key.None, Func<bool> isOn = null)
        {
            _all.Add(new Cheat(group, name, run, icon, key, isOn));
            Version++;
        }

        // For a scene that closes.
        public void Remove(string group)
        {
            _all.RemoveAll(c => c.Group == group);
            Version++;
        }
    }
}
