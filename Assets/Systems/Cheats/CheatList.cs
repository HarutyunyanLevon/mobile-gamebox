using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Gamebox.Cheats
{
    // Every module adds its cheats here. In a release build the calls to Add are left out, with what they carry.
    public class CheatList
    {
        public readonly struct Cheat
        {
            public readonly string Group, Name;
            public readonly Action Run;
            public Cheat(string group, string name, Action run) => (Group, Name, Run) = (group, name, run);
        }

        readonly List<Cheat> _all = new();
        public IReadOnlyList<Cheat> All => _all;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Add(string group, string name, Action run) => _all.Add(new Cheat(group, name, run));

        // For a scene that closes.
        public void Remove(string group) => _all.RemoveAll(c => c.Group == group);
    }
}
