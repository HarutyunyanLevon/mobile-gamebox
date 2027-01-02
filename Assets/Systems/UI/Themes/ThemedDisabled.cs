using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // A button that can be off: the tint it has then.
    [RequireComponent(typeof(Selectable))]
    public class ThemedDisabled : Themed
    {
        public override void Show(ThemeAsset theme)
        {
            var button = GetComponent<Selectable>();
            var colors = button.colors;
            colors.disabledColor = theme.Disabled;
            button.colors = colors;
        }
    }
}
