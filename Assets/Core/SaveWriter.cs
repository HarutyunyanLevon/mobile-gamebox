using System;
using UnityEngine;

namespace Gamebox.Core
{
    // Writes changes some time after they happen, and at once when the app goes to the background or closes.
    public class SaveWriter : MonoBehaviour
    {
        [SerializeField] float _delay = 10, _urgentDelay = 1; // seconds, so that a burst of changes is one write

        SaveFile _save;
        float _dirtyFor;
        bool _failed;

        public void Use(SaveFile save) => _save = save;

        void Update() => Step(Time.unscaledDeltaTime);

        public void Step(float seconds)
        {
            if (_save is not { IsDirty: true }) { _dirtyFor = 0; return; }
            _dirtyFor += seconds;
            if (_dirtyFor < (_save.IsUrgent && !_failed ? _urgentDelay : _delay)) return;
            _dirtyFor = 0;
            Write();
        }

        // A full disk is reported once and tried again after the delay.
        void Write()
        {
            try
            {
                _save?.Write();
                _failed = false;
            }
            catch (Exception e)
            {
                if (!_failed) Debug.LogException(e);
                _failed = true;
            }
        }

        void OnApplicationPause(bool paused) { if (paused) Write(); }
        void OnApplicationQuit() => Write();
    }
}
