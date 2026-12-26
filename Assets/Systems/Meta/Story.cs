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
        [Serializable] class Data { public List<string> Seen = new(); }

        readonly SaveFile _save;
        readonly Windows _windows;
        readonly Data _data;

        public Story(SaveFile save, Windows windows) => (_save, _windows, _data) = (save, windows, save.Part<Data>("story"));

        public bool IsNew(string id) => !_data.Seen.Contains(id);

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
            _save.Changed();
        }
    }
}
