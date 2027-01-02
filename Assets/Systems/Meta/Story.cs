using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Meta
{
    // What the player is told: every dialog and every tutorial goes through here, each once.
    public class Story
    {
        [Serializable] class Data { public List<string> Seen = new(); public bool SkipsAll; }

        // Something that the open scene can tell. A tutorial has no dialog.
        public class Tale
        {
            public string Id, Text;
            public DialogAsset Dialog;

            public Tale(DialogAsset dialog) => (Id, Dialog) = (dialog.Id, dialog);
            public Tale(string id, string text) => (Id, Text) = (id, text);
        }

        readonly SaveFile _save;
        readonly Windows _windows;
        readonly TutorialOverlay _overlay;
        readonly CheatList _cheats;
        readonly Data _data;
        string _shown; // the tutorial that is on the screen

        public Story(SaveFile save, Windows windows, TutorialOverlay overlay, CheatList cheats) =>
            (_save, _windows, _overlay, _cheats, _data) = (save, windows, overlay, cheats, save.Part<Data>("story"));

        // For the cheats: a scene sets it when it opens and empties it when it closes.
        public IReadOnlyList<Tale> Tales { get; private set; } = Array.Empty<Tale>();

        // A cheat: nothing is new, so no dialog and no tutorial shows.
        public bool SkipsAll
        {
            get => _data.SkipsAll;
            set
            {
                _data.SkipsAll = value;
                _save.Changed();
                if (value) StopTeaching();
            }
        }

        public bool IsNew(string id) => !_data.SkipsAll && !_data.Seen.Contains(id);

        public void MarkSeen(string id)
        {
            if (!IsNew(id)) return;
            _data.Seen.Add(id);
            _save.Changed();
            Note($"{id} is told");
        }

        public async Task PlayOnce(DialogAsset dialog)
        {
            if (!IsNew(dialog.Id)) return;
            await Play(dialog);
            MarkSeen(dialog.Id);
        }

        // Also one that was told, and it does not count as told: for a cheat.
        public Task Play(DialogAsset dialog) => _windows.Queue<DialogWindow>(w =>
        {
            Note($"Dialog {dialog.Id}");
            w.Setup(dialog);
        });

        // A text and a hand from one place on the screen to another, until StopTeaching. Without a text only the hand. The game says when it is learnt: MarkSeen.
        // Call it again when a place has moved. textAt = where the text does not hide what it is about.
        public void Teach(string id, string text, Vector2 from, Vector2 to, Vector2? textAt = null)
        {
            if (_overlay == null) return; // the app closes
            if (_shown != id) Note($"Tutorial {id}");
            _shown = id;
            _overlay.Show(text, from, to, textAt);
        }

        // Also when the scene closes. The overlay may be gone first when the app does.
        public void StopTeaching()
        {
            if (_shown == null) return;
            _shown = null;
            if (_overlay != null) _overlay.Hide();
        }

        public void SetTales(params Tale[] tales)
        {
            Tales = tales;
            _cheats.Redraw();
        }

        // For cheats.
        public void Forget()
        {
            _data.Seen.Clear();
            SkipsAll = false;
        }

        void Note(string text) => _cheats.Note(CheatList.Story, text);
    }
}
