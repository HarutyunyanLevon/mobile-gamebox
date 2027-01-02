using System;
using Gamebox.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // One theme in the settings.
    public class ThemeButton : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _preview;
        [SerializeField] GameObject[] _chosen; // a ring behind it and a tick on it

        ThemeAsset _theme;

        public void Setup(ThemeAsset theme, Action<ThemeAsset> choose)
        {
            _theme = theme;
            name = $"Theme {theme.Title}";
            _preview.sprite = theme.Preview;
            _button.Bind(() => choose(theme));
            gameObject.SetActive(true);
        }

        public void Mark(ThemeAsset current)
        {
            foreach (var mark in _chosen) mark.SetActive(_theme == current);
        }
    }
}
