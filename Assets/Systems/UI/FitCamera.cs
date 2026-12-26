using UnityEngine;

namespace Gamebox.UI
{
    // Always shows at least this many units each way, like the canvases, so the board and the HUD keep their places. The backdrop fills the rest.
    [RequireComponent(typeof(Camera)), ExecuteAlways]
    public class FitCamera : MonoBehaviour
    {
        [SerializeField] Vector2 _atLeast = new(8.5f, 15.11f);
        [SerializeField] SpriteRenderer _backdrop;

        Camera _camera;
        float _aspect;

        void Update()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera.aspect == _aspect) return;
            _aspect = _camera.aspect;
            float height = Mathf.Max(_atLeast.y, _atLeast.x / _aspect);
            _camera.orthographicSize = height / 2;
            var natural = _backdrop.sprite.bounds.size;
            _backdrop.transform.localScale = new Vector3(height * _aspect / natural.x, height / natural.y, 1);
        }
    }
}
