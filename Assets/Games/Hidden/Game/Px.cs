using UnityEngine;
using Numerics = System.Numerics;

namespace Gamebox.Hidden
{
    // Small conversions: between the rules' places (pixels of the scene and dp, y down) and Unity's (world units, y up).
    public static class Px
    {
        public static Vector2 ToUnity(this Numerics.Vector2 v) => new(v.X, v.Y);
        public static Numerics.Vector2 ToRules(this Vector2 v) => new(v.x, v.y);
        public static Vector3 ToWorld(this Numerics.Vector2 px) => new(px.X / SceneAsset.PixelsPerUnit, -px.Y / SceneAsset.PixelsPerUnit);

        // A bar that is empty hides: the light at its end would still show.
        public static void SetPart(this RectTransform fill, float part)
        {
            fill.anchorMax = new Vector2(part, 1);
            if (fill.gameObject.activeSelf != part > 0) fill.gameObject.SetActive(part > 0);
        }

        public static float DpInWorld(this Rules.PanZoom view) => view.PxPerDp / SceneAsset.PixelsPerUnit;
    }
}
