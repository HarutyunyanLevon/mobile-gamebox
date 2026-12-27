using System;

namespace Gamebox.Core
{
    public class Settings
    {
        [Serializable] class Data { public bool Sound = true, Haptics = true, ReduceMotion; }

        readonly SaveFile _save;
        readonly Data _data;

        public Settings(SaveFile save) => (_save, _data) = (save, save.Part<Data>("settings"));

        public bool Sound { get => _data.Sound; set { _data.Sound = value; _save.Changed(); } }
        public bool Haptics { get => _data.Haptics; set { _data.Haptics = value; _save.Changed(); } }
        public bool ReduceMotion { get => _data.ReduceMotion; set { _data.ReduceMotion = value; _save.Changed(); } } // no shake, wave, freeze or full screen flash
    }
}
