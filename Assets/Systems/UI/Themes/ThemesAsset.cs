using System;
using UnityEngine;

namespace Gamebox.UI
{
    [CreateAssetMenu(menuName = "Gamebox/Themes")]
    public class ThemesAsset : ScriptableObject
    {
        [Tooltip("In the order of the settings. The first is the one at the start, and the one that all prefabs hold")] public ThemeAsset[] Themes = Array.Empty<ThemeAsset>();
        [Tooltip("Of the row in the settings")] public string Label = "Theme";

        public ThemeAsset Default => Themes[0];
        public ThemeAsset Find(string id) => Array.Find(Themes, t => t.Id == id);
    }
}
