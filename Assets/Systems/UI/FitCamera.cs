using UnityEngine;

namespace Gamebox.UI
{
    // Always shows at least this many units each way, like the canvases, so the board and the HUD keep their places. The backdrop fills the rest.
    // A gradient is stretched, a picture keeps its shape and loses what is too much.
    [RequireComponent(typeof(Camera)), ExecuteAlways]
    public class FitCamera : MonoBehaviour
    {
        [SerializeField] Vector2 _atLeast = new(8.5f, 15.11f);
        [SerializeField] SpriteRenderer _backdrop;

        const float GradientWidth = 16; // pixels: less is no picture

        Camera _camera;
        Sprite _fitted;
        float _aspect;

        void Update() => Fit();

        public void Fit()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera.aspect == _aspect && _backdrop.sprite == _fitted) return;
            (_aspect, _fitted) = (_camera.aspect, _backdrop.sprite);
            float height = Mathf.Max(_atLeast.y, _atLeast.x / _aspect);
            _camera.orthographicSize = height / 2;
            var natural = _backdrop.sprite.bounds.size;
            var scale = new Vector2(height * _aspect / natural.x, height / natural.y);
            if (_fitted.rect.width >= GradientWidth) scale = Vector2.one * Mathf.Max(scale.x, scale.y);
            _backdrop.transform.localScale = new Vector3(scale.x, scale.y, 1);
        }
    }
}
