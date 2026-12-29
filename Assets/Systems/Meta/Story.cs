using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.UI;

namespace Gamebox.Meta
{
    // What the player has already been told: dialogs and tutorials show once.
    public class Story
    {
        [Serializable] class Data { public List<string> Seen = new(); public bool SkipsAll; }

        readonly SaveFile _save;
        readonly Windows _windows;
        readonly Data _data;

        public Story(SaveFile save, Windows windows) => (_save, _windows, _data) = (save, windows, save.Part<Data>("story"));

        // A cheat: nothing is new, so no dialog and no tutorial shows.
        public bool SkipsAll { get => _data.SkipsAll; set { _data.SkipsAll = value; _save.Changed(); } }

        public bool IsNew(string id) => !_data.SkipsAll && !_data.Seen.Contains(id);

        public void MarkSeen(string id)
        {
            if (!IsNew(id)) return;
            _data.Seen.Add(id);
            _save.Changed();
        }

        public async Task PlayOnce(DialogAsset dialog)
        {
            if (!IsNew(dialog.Id)) return;
            await _windows.Queue<DialogWindow>(w => w.Setup(dialog));
            MarkSeen(dialog.Id);
        }

        // For cheats.
        public void Forget()
        {
            _data.Seen.Clear();
            SkipsAll = false;
        }
    }
}
