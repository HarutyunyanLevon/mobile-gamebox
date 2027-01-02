using TMPro;
using UnityEngine;

namespace Gamebox.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public class ThemedText : Themed
    {
        [SerializeField] TextRole _role = TextRole.Body;

        [SerializeField, Tooltip("The code gives it a colour that means something")] bool _ownColor;

        public TextRole Role { get => _role; set { _role = value; Refresh(); } }
        public bool OwnColor => _ownColor;

        public override void Show(ThemeAsset theme)
        {
            if (theme.Find(_role) is not { } style) return;
            var text = GetComponent<TMP_Text>();
            text.font = style.Font; // first: it brings its own material
            text.fontSharedMaterial = style.Material;
            if (!_ownColor) text.color = style.Color;
        }
    }
}
