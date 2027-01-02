using UnityEngine;

namespace Gamebox.UI
{
    // The picture behind a whole screen, which FitCamera fits to it.
    [RequireComponent(typeof(SpriteRenderer))]
    public class ThemedBackdrop : Themed
    {
        public override void Show(ThemeAsset theme)
        {
            if (theme.Find(PictureRole.Backdrop) is not { } style) return;
            var picture = GetComponent<SpriteRenderer>();
            (picture.sprite, picture.color) = (style.Sprite, style.Color);
            var camera = GetComponentInParent<FitCamera>();
            camera.KeepsShape = theme.PictureBehind;
            camera.Fit(); // at once, also before a preview is taken back for saving
        }
    }
}
