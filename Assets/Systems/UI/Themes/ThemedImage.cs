using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    [RequireComponent(typeof(Image))]
    public class ThemedImage : Themed
    {
        [SerializeField] PictureRole _role = PictureRole.Panel;
        [Header("Only for an icon")]
        [SerializeField, Tooltip("As in the default theme")] Sprite _own;
        [SerializeField, Tooltip("For the themes that tint it. Empty = its own")] Sprite _white;

        public PictureRole Role { get => _role; set { _role = value; Refresh(); } }

        public override void Show(ThemeAsset theme)
        {
            if (theme.Find(_role) is not { } style) return;
            var image = GetComponent<Image>();
            image.color = style.Color;
            if (_role == PictureRole.Unlit) return;
            if (_role == PictureRole.Icon)
            {
                image.sprite = theme.WhiteIcons && _white != null ? _white : _own;
                return;
            }
            image.sprite = style.Sprite;
            image.material = style.Material;
            image.type = style.Type;
            image.pixelsPerUnitMultiplier = style.PixelsPerUnit;
        }
    }
}
