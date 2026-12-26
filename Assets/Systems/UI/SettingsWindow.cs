using Gamebox.Core;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.UI
{
    public class SettingsWindow : Window
    {
        [SerializeField] Toggle _sound, _haptics;

        [Inject]
        public void Construct(Settings settings, Haptics haptics)
        {
            _sound.SetIsOnWithoutNotify(settings.Sound);
            _haptics.SetIsOnWithoutNotify(settings.Haptics);
            _sound.onValueChanged.AddListener(on => settings.Sound = on);
            _haptics.onValueChanged.AddListener(on => { settings.Haptics = on; haptics.Play(Haptic.Click); });
        }
    }
}
