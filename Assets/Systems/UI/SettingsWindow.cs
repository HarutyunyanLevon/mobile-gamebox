using System.Collections.Generic;
using Gamebox.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.UI
{
    public class SettingsWindow : Window
    {
        const string Reason = "settings"; // why, for the log

        [SerializeField] Toggle _sound, _haptics, _reduceMotion;
        [SerializeField] TMP_Text _themeLabel;
        [SerializeField] ThemeButton _theme; // copied for each

        readonly List<ThemeButton> _choices = new();
        Themes _themes;

        [Inject]
        public void Construct(Settings settings, Haptics haptics, Themes themes)
        {
            _sound.SetIsOnWithoutNotify(settings.Sound);
            _haptics.SetIsOnWithoutNotify(settings.Haptics);
            _reduceMotion.SetIsOnWithoutNotify(settings.ReduceMotion);
            _sound.onValueChanged.AddListener(on => settings.Sound = on);
            _haptics.onValueChanged.AddListener(on => { settings.Haptics = on; haptics.Play(Haptic.Click); });
            _reduceMotion.onValueChanged.AddListener(on => settings.ReduceMotion = on);

            _themes = themes;
            _themeLabel.text = themes.Asset.Label;
            foreach (var theme in themes.Asset.Themes)
            {
                var choice = Instantiate(_theme, _theme.transform.parent);
                choice.Setup(theme, t => themes.Use(t, Reason));
                _choices.Add(choice);
            }
            themes.Changed += Mark; // a cheat may change it too
            Mark();
        }

        void Mark()
        {
            foreach (var choice in _choices) choice.Mark(_themes.Current);
        }

        protected override void OnDestroy()
        {
            if (_themes != null) _themes.Changed -= Mark;
            base.OnDestroy();
        }
    }
}
