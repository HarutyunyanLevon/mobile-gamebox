using System;

namespace Gamebox.Core
{
    public class Settings
    {
        [Serializable] class Data { public bool Sound = true, Haptics = true, ReduceMotion; public string Theme = ""; }

        readonly SaveFile _save;
        readonly Data _data;

        public Settings(SaveFile save) => (_save, _data) = (save, save.Part<Data>("settings"));

        public event Action<string, bool> Changed; // which one

        public bool Sound { get => _data.Sound; set => Set(ref _data.Sound, value, nameof(Sound)); }
        public bool Haptics { get => _data.Haptics; set => Set(ref _data.Haptics, value, nameof(Haptics)); }
        public bool ReduceMotion { get => _data.ReduceMotion; set => Set(ref _data.ReduceMotion, value, nameof(ReduceMotion)); } // no shake, wave, freeze or full screen flash

        public string Theme { get => _data.Theme; set { _data.Theme = value; _save.Changed(); } } // its id, empty = never chosen

        void Set(ref bool field, bool value, string name)
        {
            field = value;
            _save.Changed();
            Changed?.Invoke(name, value);
        }
    }
}
