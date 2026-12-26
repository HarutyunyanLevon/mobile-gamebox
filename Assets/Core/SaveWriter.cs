using UnityEngine;

namespace Gamebox.Core
{
    // Writes changes soon after they happen, and at once when the app goes to the background or closes.
    public class SaveWriter : MonoBehaviour
    {
        [SerializeField] float _delay = 1; // seconds, so that a burst of changes is one write

        SaveFile _save;
        float _dirtyFor;

        public void Use(SaveFile save) => _save = save;

        void Update()
        {
            if (_save is not { IsDirty: true }) { _dirtyFor = 0; return; }
            _dirtyFor += Time.unscaledDeltaTime;
            if (_dirtyFor >= _delay) _save.Write();
        }

        void OnApplicationPause(bool paused) { if (paused) _save?.Write(); }
        void OnApplicationQuit() => _save?.Write();
    }
}
