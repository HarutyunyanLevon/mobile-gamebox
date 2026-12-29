using System.Threading.Tasks;
using Gamebox.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.UI
{
    public enum PauseChoice { GoOn, Leave, Games }

    // The same way out of a level or a visit in every game. Back = go on.
    public class PauseWindow : Window
    {
        [SerializeField] TMP_Text _cost, _leaveText;
        [SerializeField] Button _goOn, _settings, _leave, _games;

        Windows _windows;
        bool _taken; // by a choice, or by the settings over it

        public PauseChoice Choice { get; private set; }

        [Inject]
        public void Construct(Windows windows) => _windows = windows;

        // cost = what leaving costs. leave = the text of that button, null hides it.
        public void Setup(string cost, string leave)
        {
            (_cost.text, _leaveText.text) = (cost, leave);
            _leave.gameObject.SetActive(leave != null);
            _goOn.onClick.AddListener(() => Choose(PauseChoice.GoOn));
            _leave.onClick.AddListener(() => Choose(PauseChoice.Leave));
            _games.onClick.AddListener(() => Choose(PauseChoice.Games));
            _settings.onClick.AddListener(() => Background.Run(OpenSettings()));
        }

        void Choose(PauseChoice choice)
        {
            if (_taken) return;
            (_taken, Choice) = (true, choice);
            Close();
        }

        async Task OpenSettings()
        {
            if (_taken) return;
            _taken = true;
            try { await _windows.Show<SettingsWindow>(); }
            finally { _taken = false; }
        }
    }
}
