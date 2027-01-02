using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.UI
{
    // What looks different in each theme. It holds only its role; code that wants another look changes the role.
    public abstract class Themed : MonoBehaviour
    {
        static readonly HashSet<Themed> _enabled = new();
        static ThemeAsset _theme;

        // Static, so that copies need no injection. Null until the app has begun: until then everything looks as its prefab.
        public static ThemeAsset Theme
        {
            get => _theme;
            set
            {
                _theme = value;
                // No Show may switch anything on or off, or make or destroy a Themed: the set would change under the loop. Do that from Themes.Changed.
                foreach (var themed in _enabled) themed.Refresh();
            }
        }

        void OnEnable()
        {
            _enabled.Add(this);
            Refresh();
        }

        void OnDisable() => _enabled.Remove(this);

        protected void Refresh()
        {
            if (_theme != null) Show(_theme);
        }

        public abstract void Show(ThemeAsset theme);
    }
}
