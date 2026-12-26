using UnityEngine;

namespace Gamebox.UI
{
    // Keeps its rectangle clear of the notch and the rounded corners.
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect _last;

        void Update()
        {
            var safe = Screen.safeArea;
            if (safe == _last || Screen.width == 0) return;
            _last = safe;
            var rect = (RectTransform)transform;
            var size = new Vector2(Screen.width, Screen.height);
            rect.anchorMin = safe.min / size;
            rect.anchorMax = safe.max / size;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
