using TMPro;
using UnityEngine;

namespace Gamebox.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public class ThemedText : Themed
    {
        [SerializeField] TextRole _role = TextRole.Body;

        public TextRole Role { get => _role; set { _role = value; Refresh(); } }

        public override void Show(ThemeAsset theme)
        {
            if (theme.Find(_role) is not { } style) return;
            var text = GetComponent<TMP_Text>();
            text.font = style.Font; // first: it brings its own material
            text.fontSharedMaterial = style.Material;
            text.color = style.Color;
        }
    }
}
